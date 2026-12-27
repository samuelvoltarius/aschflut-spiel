Shader "Aschflut/Abdruck" {
 SubShader {
 Pass {
 Cull Off ZTest Always ZWrite Off
 Blend One One
 BlendOp Max
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #include "UnityCG.cginc"
 float _Niveau;
 struct outp {float4 pos:SV_POSITION;float h:TEXCOORD0;};
 outp vs(float4 v:POSITION){
    float3 p=mul(unity_ObjectToWorld,v).xyz;
    outp o;
    o.pos=float4(p.xz/1.44,.5,1.);
    #if UNITY_UV_STARTS_AT_TOP
       o.pos.y=-o.pos.y;
    #endif
    o.h=p.y-_Niveau;
    return o;
 }
 float4 ps(outp i):SV_TARGET{
    return exp2(-max(0.,i.h)*float4(75.,21.,7.6,3.8));
 }
 ENDCG
 }
 }
 Fallback Off
}
