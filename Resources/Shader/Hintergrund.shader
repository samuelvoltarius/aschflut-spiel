Shader "Aschflut/Hintergrund"{
 Properties{_MainTex("Bild",2D)="black"{} _Kreis("Bokeh",Float)=3.1}
 SubShader{Pass{
 ZWrite Off ZTest Always Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment ps
 #pragma target 4.5
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Kreis;
 float4 ps(v2f_img i):SV_Target{
  float3 color=0;
  float2 dir=float2(.96,.28);
  [unroll]for(int k=0;k<8;k++){
   color+=tex2Dlod(_MainTex,float4(i.uv+dir*float2(.0021,.00336)*(_Kreis-1.),0.,_Kreis-.73)).rgb;
   dir=float2(dir.x-dir.y,dir.x+dir.y)*.7071068;
  }
  float3 hdr=color*.125;
  float v=dot(hdr,float3(.21,.72,.07));
  float column=1.-smoothstep(.017,.060,abs(i.uv.x-.722));
  float s=pow(saturate(1.-i.uv.y),3.);
  hdr=hdr*lerp(2.69,1.15,smoothstep(.04,.286,v))+float3(.011,.008,.006)+float3(.015,.009,.005)*i.uv.y;
  hdr+=float3(1.,.628,.271)*(.071*column*s+.281*max(.0,v-.12));
  return float4(hdr,1);
 }
 ENDCG
 }}
}