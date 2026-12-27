Shader "Aschflut/Ausgangsstrahl" {
 // Tageslicht, das durch den Mühlenausgang in den Raum fällt (Buehne/Muehlenausgang.cs), auf einem Kasten um den Lichtschacht.
 // Durchgang 1 hellt Boden, Wände und Figuren im Lichtfeld auf, Durchgang 2 ist der Dunst in der Luft.
 // _Tor: Mitte x, Boden y, Ebene z, halbe Breite; _Mass: Höhe, Länge, Aufhellung, Dunst; _Richtung: Lichtweg je Meter in den Raum (x, y)
 Properties { _Tor("Tor",Vector)=(0,0,-33.05,1.3) _Mass("Maß",Vector)=(2.6,8.5,11,.085) _Richtung("Richtung",Vector)=(.12,-.30,0,0) _Licht("Licht",Vector)=(1,1,1,1) }
 CGINCLUDE
 #pragma target 4.5
 #include "Weltlicht.cginc"
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _Tor,_Mass,_Richtung,_Licht;
 struct Bild {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 s:TEXCOORD1;float3 a:TEXCOORD2;float3 b:TEXCOORD3;};
 Bild vs(float4 v:POSITION){Bild o;o.w=mul(unity_ObjectToWorld,v).xyz;o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1.));o.s=ComputeScreenPos(o.pos);
  o.a=mul(unity_ObjectToWorld,float4(-.5,-.5,-.5,1.)).xyz;o.b=mul(unity_ObjectToWorld,float4(.5,.5,.5,1.)).xyz;return o;}
 float3 dahinter(Bild i){float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(i.s.xy/i.s.w,0,0)));return _WorldSpaceCameraPos+(i.w-_WorldSpaceCameraPos)*z/i.s.w;}
 // Lichtstärke an einem Ort: zurück zur Öffnung verfolgt, die Kante wird mit dem Weg weicher
 float schacht(float3 q){
  float s=q.z-_Tor.z;float2 a=float2(q.x-_Tor.x-_Richtung.x*s,q.y-_Tor.y-_Richtung.y*s);float w=.07+.075*max(s,0.);
  return smoothstep(_Tor.w+w,_Tor.w-w,abs(a.x))*smoothstep(_Mass.x+w,_Mass.x-w,a.y)*smoothstep(-.05-w,w,a.y+.05)*saturate(s*6.)*exp(-max(s,0.)*.16)*saturate((_Mass.y-s)/3.5);}
 ENDCG
 SubShader {
 Tags { "Queue"="Transparent-230" "RenderType"="Transparent" "DisableBatching"="True" }
 Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Front ZTest Always ZWrite Off Blend DstColor One
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   float4 ps(Bild i):SV_Target{
     float3 P=dahinter(i);float m=schacht(P);if(m<.002)return 0.;
     float3 n=normalize(cross(ddy(P),ddx(P)));if(dot(n,_WorldSpaceCameraPos-P)<0.)n=-n;
     float3 L=normalize(float3(-_Richtung.x,-_Richtung.y,-1.));
     return float4(_Licht.rgb*(m*_Mass.z*(.10+.90*saturate(dot(n,L)))),0.);
   }
   ENDCG
 }
 Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Front ZTest Always ZWrite Off Blend One One
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   float4 ps(Bild i):SV_Target{
     float3 o=_WorldSpaceCameraPos,r=dahinter(i)-o;float ende=length(r);r/=max(ende,1e-4);r+=1e-5*(r>=0.?1.:-1.);
     float3 t0=(i.a-o)/r,t1=(i.b-o)/r,lo=min(t0,t1),hi=max(t0,t1);float von=max(0.,max(lo.x,max(lo.y,lo.z))),bis=min(ende,min(hi.x,min(hi.y,hi.z)));
     if(bis<=von)return 0.;
     float dt=(bis-von)/14.,t=von+dt*WeltHash(i.pos.xy),summe=0.;
     [loop] for(int k=0;k<14;k++){float3 q=o+r*t;
       float staub=.55+.9*WeltRausch(q.xy*1.7+float2(q.z*.9-_Clock*.05,_Clock*.035))*WeltRausch(q.zy*2.6+float2(_Clock*.04,3.));
       summe+=schacht(q)*staub;t+=dt;}
     return float4(_Licht.rgb*float3(1.,.97,.87)*(1.-exp(-summe*dt*_Mass.w)),0.);
   }
   ENDCG
 }
 }
 Fallback Off
}
