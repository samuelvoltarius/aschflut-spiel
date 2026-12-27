Shader "Aschflut/Ufergrund" {
 SubShader {
 Tags {"Queue"="Geometry+41" "RenderType"="Opaque" "DisableBatching"="True"}
 Pass {
  Tags {"LightMode"="ForwardBase"}
  Cull Off
  CGPROGRAM
  #pragma target 4.5
  #pragma vertex vs
  #pragma fragment ps
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  #include "UnityCG.cginc"
  #include "Lighting.cginc"
  #include "AutoLight.cginc"
  float3 _BottomLight,_TopLight,_FogWater;
  float4 _Point[24],_Power[24];int _Amount;
  float4 _Schauer,_Schwimmlinie,_Uferkontakt;
  float _Clock;
  struct Vert {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;};
  struct Out {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float4 C:COLOR;float2 uv:TEXCOORD2;SHADOW_COORDS(3) };;
  Out vs(Vert v){
    Out o;
    float3 pos=mul(unity_ObjectToWorld,v.vertex).xyz;
    float w=v.uv.y;
    if(w>0.){
       float2 r=pos.xz-_Uferkontakt.xy;
       float h=w*w;
       float nah=saturate(1.-length(r)*1.5)*_Uferkontakt.w*saturate(1.7-abs(pos.y-_Uferkontakt.z));
       float schub=sin(.91*_Clock+pos.x*1.1+pos.z*.83)+.39*sin(_Clock*2.35+pos.z*2.2);
       float strom=step(7.5,v.uv.x);
       pos.xz+=h*(float2(.022,.012)*schub+float2(.016,-.027)*strom+.29*nah*r/(length(r)+.16));
       pos.y-=h*(.145*nah+.009*schub);
    }
    o.P=pos;o.C=v.color;o.uv=v.uv;
    o.N=UnityObjectToWorldNormal(v.normal);
    o.pos=mul(UNITY_MATRIX_VP,float4(pos,1.));
    TRANSFER_SHADOW(o);
    return o;
  }
  float korn(float2 p){
     float3 a=frac(float3(p.xyx)*float3(.1099,.1031,.1271));
     a+=dot(a,a.yzx+17.73);return frac((a.x+a.y)*a.z);
  }
  float fleck(float2 p){
     float2 a=floor(p),u=frac(p);
     u=u*u*(3.-2.*u);
     return lerp(lerp(korn(a),korn(a+float2(1,0)),u.x),lerp(korn(a+float2(0,1)),korn(a+1.),u.x),u.y);
  }
  float4 ps(Out i,float seite:VFACE):SV_Target {
    float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
    float3 N=normalize(i.N)*(seite>=0.?1.:-1.);
    N=dot(N,V)<-.04?-N:N;
    float a=i.uv.x;
    float blatt=step(3.5,a)*(1.-step(5.5,a))+step(7.5,a);
    float stein=step(.5,a)*(1.-step(1.5,a));
    float feucht=max(saturate(_Schauer.y),a<.5?.92:(a<1.5?.44:(a<2.5?.22:(a<3.5?.89:.14))));
    float2 xy=P.xz+P.y*float2(.69,1.47);
    float breite=max(length(ddx(xy)),length(ddy(xy)));
    float moos=fleck(xy*6.4+fleck(xy*1.82));
    float rauh=fleck(xy*31.)-.5;
    float fein=(fleck(xy*192.)-.5)*(1.-smoothstep(.004,.023,breite));
    float linie=fleck(float2(P.x*.36+P.z*.64,2.1*P.y+.12*(P.x-P.z))*6.8+rauh*.35);
    float relief=(.38*rauh+.18*fein+.49*(moos-.5)+.28*stein*(linie-.5))*(1.-blatt*.8);
    float3 pigment=i.C.rgb*i.C.rgb*max(.24,1.+relief);
    N=normalize(N+float3(rauh,fein,moos-.5)*(.09+.26*stein)*(1.-blatt*.72));
    float ao=.21+.79*i.C.a;
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float vis=SHADOW_ATTENUATION(i);
    float nl=saturate(dot(L,N));
    float streu=saturate(.23+.77*dot(N,L))+blatt*.39*saturate(dot(-N,L));
    float3 hemis=lerp(_BottomLight,_TopLight,saturate(.58+.42*N.y));
    float3 col=pigment*ao*(hemis*(.88+.20*blatt)+float3(.045,.044,.036));
    col+=pigment*ao*streu*_LightColor0.rgb*lerp(.065,1.,vis);
    float glanz=pow(saturate(dot(normalize(L+V),N)),lerp(11.,66.,feucht));
    col+=_LightColor0.rgb*glanz*vis*nl*lerp(.008,.139,feucht);
    col+=hemis*feucht*(.006+.135*pow(1.-saturate(dot(V,N)),4.))*ao;
    [loop] for(int j=0;j<_Amount;j++){
       float3 l=_Point[j].xyz-P;
       float r=dot(l,l),cut=saturate(1.-r*_Point[j].w);
       if(cut>0.)col+=pigment*_Power[j].rgb*ao*(cut*cut/(.45+r))*saturate(.22+.78*dot(l*rsqrt(max(r,.0001)),N));
    }
    float d=distance(_WorldSpaceCameraPos,P);
    col=lerp(col,_FogWater,smoothstep(29.,178.,d)*.5);
    return float4(max(col,0.),1.);
  }
  ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}