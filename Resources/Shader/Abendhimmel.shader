Shader "Aschflut/Abendhimmel" {
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "Abend.cginc"
 float _Clock,_Port;float3 _FogWater;
 float R(float3 p){p=frac(p*float3(.1031,.1030,.0973));p+=dot(p,p.yxz+33.33);return frac((p.x+p.y)*p.z);}
 float N(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3.-2.*f);
   return lerp(lerp(R(a.xyx),R((a+float2(1,0)).xyx),f.x),lerp(R((a+float2(0,1)).xyx),R((a+1.).xyx),f.x),f.y);}
 float W(float2 p){return N(p)*.5+N(p*2.03+3.1)*.27+N(p*4.1+7.7)*.15+N(p*8.3+1.9)*.08;}
 struct Out {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 Out vs(float4 p:POSITION){Out o;o.pos=UnityObjectToClipPos(p);o.ray=p.xyz;return o;}
 float4 ps(Out i):SV_Target {
   float3 d=normalize(i.ray);
   float3 col=AbendTon(d,_FogWater,_Port);
   // Sterne in Würfelzellen, höchstens einer je Zelle
   float3 q=d*92.,z=floor(q);float a=R(z);
   float px=max(.05,length(fwidth(d))*92.);
   if(a>.955){
     float3 m=z+.5+.5*(float3(R(z+3.1),R(z+7.7),R(z+13.3))-.5);
     float s=pow((a-.955)/.045,3.)*1.3+.08;
     col+=lerp(float3(.72,.83,1.),float3(1.,.86,.7),R(z+21.))*s*(.82+.18*sin(_Clock*2.+a*911.))
       *saturate(1.2-length(cross(normalize(m),d))*92./px)*min(1.,.11/px)*smoothstep(.10,.5,d.y)*lerp(1.,.55,_Port);
   }
   // Wolkenbänke, von unten in der Farbe des Horizonts beleuchtet
   float2 w=d.xz/max(.12,d.y+.10);
   float n=W(w*.62+float2(_Clock*.004,0.));float n2=W(w*.62+float2(_Clock*.004+.12,.09));
   float decke=smoothstep(.46,.74,n)*smoothstep(.02,.20,d.y);
   float hin=pow(saturate(dot(d,normalize(_HimmelRichtung.xyz))),3.);
   float3 wolke=_FogWater*lerp(.95,1.15,_Port)+saturate((n-n2)*5.)*lerp(float3(.030,.022,.045),float3(.21,.12,.075),_Port)+hin*lerp(float3(.05,.06,.09),float3(.20,.125,.07),_Port);
   col=lerp(col,wolke,decke*.78);
   return float4(col,1.);
 }
 ENDCG
 }
 }
}
