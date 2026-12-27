Shader "Aschflut/Wipfel" {
 Properties {
  [NoScaleOffset] _Nadel("Zweige",2D)="white"{}
  [NoScaleOffset] _NadelN("Relief",2D)="white"{}
  [NoScaleOffset] _NadelAO("Abschattung",2D)="white"{}
  [NoScaleOffset] _Cut("Nadeln",2D)="white"{}
 }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True" }
 Cull Off
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Brise.cginc"
 #include "Dunst.cginc"
 float _ReitKameraFrei;
 sampler2D _Cut;
 float _Clock,_Gewitter;
 struct In {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 float3 Wind(float3 p,float w){
    p.xz+=BruchKrone(p,w);
    if(dot(p.xz-_WorldSpaceCameraPos.xz,p.xz-_WorldSpaceCameraPos.xz)<266.)p.xz+=BruchAst(p)*w;
    return p;
 }
 ENDCG
 Pass {
 Tags {"LightMode"="ForwardBase"}
 AlphaToMask On
 CGPROGRAM
 #pragma vertex vs
 #pragma multi_compile_instancing
 #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
 #pragma fragment ps
 #pragma target 4.5
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 sampler2D _Nadel,_NadelN,_NadelAO;
 float3 _BottomLight,_TopLight,_FogWater;
 float4 _Point[24],_Power[24];int _Amount;
 struct Out {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float2 uv:TEXCOORD2;float3 c:TEXCOORD3;SHADOW_COORDS(4) float2 lod:TEXCOORD5;};
 Out vs(In v){
    UNITY_SETUP_INSTANCE_ID(v);
    Out o;
    o.P=Wind(mul(unity_ObjectToWorld,v.vertex).xyz,v.color.a);
    o.pos=mul(UNITY_MATRIX_VP,float4(o.P,1));
    o.N=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;o.c=v.color.rgb*v.color.rgb;
    o.lod=BruchSpanne(BruchGewichte(),_LodStufe);
    TRANSFER_SHADOW(o);return o;
 }
 float4 ps(Out i):SV_Target {
    clip(BruchDither(i.lod,i.pos.xy));
    // Fade geometry immediately around the riding lens only in the colour pass;
    // instanced trees still cast their ordinary shadows and remain solid.
    if(_ReitKameraFrei>.5){
       float sichtbar=smoothstep(.55,1.25,distance(i.P,_WorldSpaceCameraPos));
       float muster=frac(52.9829189*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
       clip(sichtbar-muster);
    }
    float a=tex2Dbias(_Cut,float4(i.uv,0,-.52)).r;
    clip(a-.237);
    float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
    float3 b=tex2D(_NadelN,i.uv).xyz*2.-1.;
    float3 n=normalize(i.N+.321*float3(b.x,.4,b.y));
    float ao=.51+.49*tex2D(_NadelAO,i.uv).x;
    float3 albedo=tex2D(_Nadel,i.uv).rgb*i.c;
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float s=SHADOW_ATTENUATION(i);
    float nl=saturate(dot(n,L));
    float glint=pow(saturate(dot(-V,L)),4.);
    float3 sun=_LightColor0.rgb*(s*.87+.13)*(.382+.56*nl+.588*glint);
    float3 amb=lerp(_BottomLight,_TopLight,.58+.42*n.y);
    float3 light=amb+sun;
    float d=distance(P,_WorldSpaceCameraPos);
    if(d<27.){
       [loop] for(int j=0;j<min(16,_Amount);j++){
         float3 dir=_Point[j].xyz-P;
         float sq=dot(dir,dir);
         float v=saturate(1.-sq*_Point[j].w);
         light+=_Power[j].rgb*v*v/(.65+sq)*.31;
       }
    }
    float3 col=light*albedo*ao*1.22;
    col=lerp(col,BruchSchleier(_FogWater,L,V,d,_Gewitter),BruchLuft(d,P.y,_Gewitter));
    return float4(col,saturate((a-.199)*2.71));
 }
 ENDCG
 }
 Pass {
 Tags{"LightMode"="ShadowCaster"}
 CGPROGRAM
 #pragma vertex vs
 #pragma multi_compile_instancing
 #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
 #pragma fragment ps
 #pragma target 3.5
 #pragma multi_compile_shadowcaster
 struct shadowOut{ V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; float2 lod:TEXCOORD2; };
 shadowOut vs(In v){
    UNITY_SETUP_INSTANCE_ID(v);
    shadowOut o;
    float3 p=Wind(mul(unity_ObjectToWorld,v.vertex).xyz,v.color.a);
    v.vertex=mul(unity_WorldToObject,float4(p,1));
    o.uv=v.uv;o.lod=BruchSpanne(BruchGewichte(),_LodStufe);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 ps(shadowOut i):SV_Target {
    clip(BruchDither(i.lod,i.pos.xy));
    clip(tex2D(_Cut,i.uv).r-.386);
    SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 }
}
