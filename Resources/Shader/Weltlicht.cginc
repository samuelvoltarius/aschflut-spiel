#ifndef ASCHFLUT_WELTLICHT
#define ASCHFLUT_WELTLICHT
// Gemeinsames Licht für einfache Gegenstände und Höhlenfels: Himmel, Sonne mit Schatten, Feuer, Dunst.
// Gleiche Größen wie in Kammer, damit Karren oder Säcke neben Häusern nicht herausfallen.
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "AutoLight.cginc"
#include "Dunst.cginc"
float4 _Point[24],_Power[24];int _Amount;
float3 _BottomLight,_TopLight,_FogWater;
float _Bruch,_Gewitter,_Clock;float4 _Schauer;
float WeltHash(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
float WeltRausch(float2 p){
   float2 a=floor(p),f=frac(p);f=f*f*(3.-2.*f);
   return lerp(lerp(WeltHash(a),WeltHash(a+float2(1,0)),f.x),lerp(WeltHash(a+float2(0,1)),WeltHash(a+1.),f.x),f.y);
}
float3 WeltBrdf(float3 V,float3 N,float3 L,float3 base,float metal,float a){
   float3 H=normalize(V+L);
   float nv=max(.02,dot(V,N)),nl=saturate(dot(L,N)),nh=saturate(dot(H,N)),vh=saturate(dot(V,H));
   float3 f0=lerp(float3(.036,.038,.041),base,metal),f=f0+(1.-f0)*pow(1.-vh,5.);
   float a2=a*a*a*a,b=(a2-1.)*nh*nh+1.,D=a2/(3.14159265*b*b+.00001),k=.5*a*a;
   float vis=.25/((nv*(1.-k)+k)*(nl*(1.-k)+k)+.0001);
   return (base*(1.-metal*.92)*.305+min(5.,f*vis*D))*nl;
}
// offen: 1 unter freiem Himmel, 0 tief im Fels
float3 WeltLicht(float3 base,float3 P,float3 N,float3 n,float3 V,float rau,float metal,float ao,float schatten,float offen){
   // Tief im Berg gilt statt des Himmels ein schwacher, immer gleicher Schein; Fackel und Stab tragen weiter.
   float3 dach=lerp(float3(.120,.101,.090),float3(.185,.172,.172),saturate(.5+.5*n.y))*(1.-offen);
   float3 L=normalize(_WorldSpaceLightPos0.xyz);
   float3 hemi=lerp(_BottomLight,_TopLight,saturate(.5+.5*n.y))*offen+dach;
   float3 col=base*ao*hemi*(1.-.5*metal);
   float rand=pow(1.-saturate(dot(n,V)),4.);
   float3 r=reflect(-V,n);
   float3 f0=lerp(float3(.036,.038,.041),base,metal);
   col+=lerp(_BottomLight,_TopLight,saturate(.5+.5*r.y))*offen*ao*(f0+rand*(1.-f0))*(1.-.85*rau);
   col+=WeltBrdf(V,n,L,base,metal,rau)*_LightColor0.rgb*lerp(.06,1.,schatten)*lerp(.6,1.,ao);
   [loop] for(int j=0;j<_Amount;j++){
      float3 l=_Point[j].xyz-P;
      float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);
      if(cut>0.)col+=_Power[j].rgb*(cut*cut/(.45+d2))*(j==0?1.+8.*(1.-offen):1.)*WeltBrdf(V,n,l*rsqrt(max(d2,.00001)),base,metal,rau)*lerp(.44,1.,ao);
   }
   return col;
}
float3 WeltDunst(float3 col,float3 P,float3 V,float offen){
   float d=length(P-_WorldSpaceCameraPos);
   if(_Bruch>.5)return lerp(col,BruchSchleier(_FogWater,normalize(_WorldSpaceLightPos0.xyz),V,d,_Gewitter),BruchLuft(d,P.y,_Gewitter)*offen);
   float h=max(0.,d-19.4);
   return lerp(col,_FogWater,1.-exp2(-h*h*.00068));
}
#endif
