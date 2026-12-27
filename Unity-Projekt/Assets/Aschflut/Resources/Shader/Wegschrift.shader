Shader "Aschflut/Wegschrift" {
 Properties { _MainTex("Schriftatlas",2D)="white"{} }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct V {float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
   struct O {float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
   O vs(V v){O o;o.p=UnityObjectToClipPos(v.p);o.c=v.c;o.uv=v.uv;return o;}
   float4 ps(O i):SV_Target {float a=tex2D(_MainTex,i.uv).a;return float4(i.c.rgb,i.c.a*a);}
   ENDCG
  }
 }
 Fallback Off
}
