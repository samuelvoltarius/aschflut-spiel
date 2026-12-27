Shader "Aschflut/KaskadeSpruehen" {
 Properties {
    _Wirbel("Luftblasen",2D)="gray"{}
    _Strom("Zufluss",Vector)=(0,0,0,0)
    _Fallwind("Höhenwind",Vector)=(0,0,0,0)
    _Abfluss("Abfluss",Vector)=(0,1,1,0)
 }
 SubShader {
 Tags {"Queue"="Transparent-21" "RenderType"="Transparent" "DisableBatching"="True"}
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Blend One OneMinusSrcAlpha
 Cull Off ZWrite Off ZTest LEqual
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #include "Kaskade.cginc"
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 struct Bild {
    float4 pos:SV_POSITION;
    float3 P:TEXCOORD0;
    float4 uv:TEXCOORD1;
    float3 art:TEXCOORD2;
    float4 screen:TEXCOORD3;
 };
 Bild vs(Zulauf v){
    Bild o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float2 quad=v.uv.xy;
    float seed=v.q.w;
    float dauer=v.uv.z;
    float nebel=1.-step(.25,abs(v.q.x-1.));
    float zyklus=lerp(1.13+.56*seed,1.,nebel);
    float t=_Strom.x;
    float phase=frac(v.uv.w+.767*t/(dauer*zyklus))*zyklus;
    float f=saturate(phase);
    float age=f*dauer;
    float3 geschw=mul((float3x3)unity_ObjectToWorld,v.normal)*lerp(1.,_Abfluss.y,.5);
    float2 wind=_Fallwind.xy*min(6.,_Fallwind.z);
    float sicht=smoothstep(.002,.117,f)*(1.-smoothstep(.774,.999,f));
    float r=v.q.y;
    float2 delta;
    if(nebel>.5){
       p+=geschw*age;
       float e=6.28*seed+f*3.86+t*.31;
       p.xz+=wind*(.067*age*age)+float2(cos(e),sin(e))*.193*f;
       p.y+=.179*f*sin(1.31*e);
       float sn,cs;
       sincos(2.87*seed+f*(.67-.92*seed),sn,cs);
       delta=float2(cs*quad.x-sn*quad.y,cs*quad.y+sn*quad.x);
       delta*=r*(.72+f*1.471+.21*_Strom.y);
       sicht*=smoothstep(.03,.397,f)*(1.-smoothstep(.531,.989,f));
    }else{
       // Project instantaneous velocity onto the camera plane for elongated drops.
       float vx=seed*19.62+floor(v.uv.w+.767*t/(dauer*zyklus))*4.219;
       geschw.xz+=float2(sin(vx),cos(1.19*vx))*.271;
       p+=geschw*age;
       p.y-=4.905*age*age;
       p.xz+=wind*.036*age*age;
       geschw.y-=9.81*age;
       float2 vel=float2(dot(UNITY_MATRIX_V[0].xyz,geschw),dot(UNITY_MATRIX_V[1].xyz,geschw));
       float speed=length(vel);
       float2 d=speed<.01?float2(0,1):vel/max(.01,speed);
       float z=distance(p,_WorldSpaceCameraPos);
       float size=max(r,.000831*z);
       delta=d*quad.y*(size+.0043*speed)+float2(-d.y,d.x)*quad.x*size;
       sicht*=r/size*(1.-smoothstep(27.,62.,z));
    }
    p+=UNITY_MATRIX_V[0].xyz*delta.x+UNITY_MATRIX_V[1].xyz*delta.y;
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    o.screen=ComputeScreenPos(o.pos);
    o.screen.z=-mul(UNITY_MATRIX_V,float4(p,1)).z;
    o.P=p;
    o.uv=float4(quad,seed,f);
    o.art=float3(nebel,sicht*v.q.z,seed);
    return o;
 }
 float4 ps(Bild i):SV_Target {
    float ext=dot(i.uv.xy,i.uv.xy);
    clip(1.-ext);
    float3 V=normalize(_WorldSpaceCameraPos-i.P);
    float hell=pow(saturate(dot(-V,normalize(_WorldSpaceLightPos0.xyz))),4.);
    float3 licht=Felslicht(.51+.31*hell,.81);
    float a=i.art.y*(1.+.283*_Strom.y-.213*_Strom.z)*(1.+.7*_Abfluss.w+.2*(_Abfluss.z-1.));
    if(i.art.x>.5){
       float2 q=i.uv.xy*.183+i.uv.z+float2(.091,-.064)*i.uv.w;
       float4 p=tex2D(_Wirbel,q);
       float4 s=tex2D(_Wirbel,2.634*q+.092*p.xy+float2(-.063,.15)*i.uv.w);
       float n=saturate(.51+.913*(p.r-.5)+.466*(s.r-.5)+.27*(p.g-.5));
       float abstand=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen)));
       float weich=saturate((abstand-i.screen.z)*3.81);
       a*=weich*smoothstep(.05,.46,n)*n*(1.-ext)*(1.-ext);
       licht*=float3(.852,.941,1.)*(.92+.19*s.g+.231*hell);
    }else{
       a*=1.-smoothstep(.115,.987,ext);
       licht*=float3(.961,1.05,1.16)*(.96+.49*i.art.z+.611*hell);
    }
    return ImDunst(licht,a,i.P,V);
 }
 ENDCG
 }
 }
}
