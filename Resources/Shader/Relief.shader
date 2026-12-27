Shader "Aschflut/Relief" {
 Properties {
 _MainTex("Papier",2D)="white"{}
 _Cloth("Kacheln",Vector)=(1,1,0,0)
 _Maps("Textur",Vector)=(0,0,0,0)
 _Marine("Wasser",Float)=0
 }
 SubShader {
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Marine;
 float4 _Cloth,_Maps;
 struct Data {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
 Data vs(appdata_base v){
   Data a;
   a.pos=UnityObjectToClipPos(v.vertex);
   a.w=mul(unity_ObjectToWorld,v.vertex).xyz;
   a.n=UnityObjectToWorldNormal(v.normal);
   a.uv=v.texcoord.xy*_Cloth.xy+_Cloth.zw;
   a.uv.y=lerp(a.uv.y,1.-a.uv.y,_Maps.x);
   return a;
 }
 float4 ps(Data i):SV_Target {
   float4 s=tex2D(_MainTex,i.uv);
   clip(s.a-.21);
   clip(.5-_Marine);
   float3 n=normalize(i.n);n*=n.y<0?-1.:1.;
   return float4(n.xz*.5+.5,clamp(i.w.y,-8.,18.),saturate(.6+dot(s.rgb,float3(.12,.19,.09))));
 }
 ENDCG
 }
 }
 Fallback Off
}