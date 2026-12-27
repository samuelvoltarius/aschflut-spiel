// Neuer Grundkörper (figurenbau): Farbe, Relief, Maske und Feinkarte je Stoff, im selben Licht wie Figur.shader.
// Maske: R Metall, G Verdeckung, B Fein, A Glätte. Feinkarte wie HDRP Detail Map: R Ton, G Relief y, B Glätte, A Relief x.
#include "UnityCG.cginc"
#include "Lighting.cginc"
float4 _Point[24],_Power[24];int _Amount;
float _Katalog,_Port;float3 _BottomLight,_TopLight;
#include "Strahlen.cginc"
#include "Formfeld.cginc"
sampler2D _Karte,_Relief,_Maske,_Fein,_Salon;
float4 _Farbe;float _FeinKachel,_Haut,_Glatt,_Leicht,_Ton,_Auge;
struct Punkt {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float2 strang:TEXCOORD1;};
float3 MGlanz(float3 n,float3 V,float3 L,float3 c,float r,float metal,float haut){
 float3 H=normalize(V+L);float nl=dot(n,L),nh=saturate(dot(n,H)),vh=saturate(dot(V,H)),nv=max(.066,dot(V,n));
 float a=max(.003,r*r),a2=a*a,b=nh*nh*(a2-1.)+1.,d=a2/(3.141593*b*b+.000001),k=a*.5;
 float vis=.25/((nv*(1.-k)+k)*(saturate(nl)*(1.-k)+k)+.0001);
 float3 f0=lerp(lerp(.036,.0207,haut),c,metal),f=f0+(1.-f0)*pow(1.-vh,5.);
 float3 diff=lerp(saturate(nl).xxx,saturate((nl+float3(.234,.177,.153))/float3(1.234,1.177,1.153)),haut);
 return c*.312*(1.-metal*.926)*diff+min(5.,d*vis*f)*saturate(nl);
}
float3 MUmgebung(float3 d,float r){
 float2 u=float2(.5+atan2(d.x,d.z)*.15915494,.5+asin(clamp(d.y,-1.,1.))*.31830989);
 float3 c=tex2Dlod(_Salon,float4(u,0,2.9+r*6.28)).rgb;c=c/(.76+c);return min(c*.813,1.53);
}
// Relief ohne gespeicherte Tangenten: Der Rahmen entsteht aus Ort und Kartenlage des Bildpunkts.
float3 MRelief(float3 N,float3 P,float2 uv,float2 t){
 float3 dx=ddx(P),dy=ddy(P);float2 ux=ddx(uv),uy=ddy(uv);float3 a=cross(dy,N),b=cross(N,dx);
 float3 T=a*ux.x+b*uy.x,B=a*ux.y+b*uy.y;float m=rsqrt(max(1e-20,max(dot(T,T),dot(B,B))));
 return normalize(N+(T*t.x+B*t.y)*m);
}
float3 MLicht(float3 P,float3 N,float3 n,float3 V,float3 c,float r,float metal,float haut,float ao,float schatten){
 float3 R=reflect(-V,n),main=normalize(_WorldSpaceLightPos0.xyz),o=P+N*.003;float rim=pow(1.-saturate(dot(n,V)),3.);
 #ifdef ASCH_DXR
  schatten=min(schatten,.096+.904*frei(o,main,46.));
 #endif
 float3 col=c*lerp(_BottomLight,_TopLight,saturate(n.y*.49+.51))*(1.-.817*metal)*ao;
 col+=MGlanz(n,V,main,c,r,metal,haut)*_LightColor0.rgb*lerp(.127+.079*haut,1.,schatten)*lerp(1.,ao,.35);
 [loop]for(int j=0;j<_Amount;j++){
  float3 l=_Point[j].xyz-P;float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);if(cut<=.001)continue;
  float3 L=normalize(l);float vis=cut*cut/(.154+d2);
  #ifdef ASCH_DXR
   if(j<5&&dot(l,N)>0.)vis*=lerp(.256+.267*haut,1.,frei(o,L,max(.02,sqrt(d2)-.08)));
  #endif
  col+=_Power[j].rgb*vis*MGlanz(n,V,L,c,r,metal,haut);
 }
 float3 f0=lerp(.023,c,metal);col+=MUmgebung(R,r)*(f0+(1.-f0)*rim*.426)*(1.-.812*r)*.526*ao;
 if(_Katalog<.5){
  float nah=1.-smoothstep(6.7,17.,distance(_WorldSpaceCameraPos,P));
  float3 wand=normalize(mul(float3(-.562,.361,.744),(float3x3)UNITY_MATRIX_V)),kante=normalize(mul(float3(.82,.36,-.58),(float3x3)UNITY_MATRIX_V));
  float3 fill=lerp(float3(1.,.823,.731),float3(1.02,.918,.811),_Port);
  col+=(MGlanz(n,V,wand,c,max(.347,r),metal,haut)*fill*(.481+.772*nah)+MGlanz(n,V,kante,c,max(.271,r),metal,haut)*float3(.88,.7,.56)*(.12+.46*nah)+c*fill*(.034+.058*nah)*(1.-metal*.9))*ao;
 }
 return col+rim*.004*float3(1.08,.793,.57);
}
