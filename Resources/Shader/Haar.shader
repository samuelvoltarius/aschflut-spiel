Shader "Aschflut/Haar" {
 SubShader {
 Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
 Cull Off ZTest LEqual
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Formfeld.cginc"
 #include "Lighting.cginc"
 #include "Kurven.cginc"
 StructuredBuffer<float4> _Reflexe;
 float4x4 _Matrix;
 sampler3D _Dichtefeld;
 float4 _Farbe,_Senge;float4 _Eigenpigment; // eigene Haarfarbe (Z55); a=0: Vorlage
 float _FindeNaht;
 float _Dichte,_Gross,_Feucht,_Atelier,_Reif;
 sampler2D _Niederschlag;
 int _Segmente,_Id,_RTAn;float _Erster,_Lage;
 struct Out {
  float4 clip:SV_POSITION;
  float4 c:COLOR0;
  float3 edge:TEXCOORD0;
  float2 life:TEXCOORD1;
  float2 probe:TEXCOORD2;
 };
 float highlight(float s,float beta){
 return exp2(-s*s*beta);
}
// Silhouette, glints and transport are evaluated separately. The longitudinal
// half angle of a cylinder is independent of the azimuth of the two rays.
// Using a normalised 3D bisector also for transmission makes the highlights
// collapse into bright, sharply cut bands as the source passes behind the head.
float3 fibreScatter(float3 T, float3 V, float3 L, float3 pigment, float grain, float seed, float shift,float4 fibre){
 float2 sine=float2(dot(T,V),dot(T,L));
 float2 normal=sqrt(max((.00003).xx,(1.).xx-sine*sine));
 float lateral=normal.x*normal.y;
 float phi=clamp((dot(V,L)-sine.x*sine.y)/max(lateral,.0001),-1.,1.);
 float forward=.5-.5*phi;
 float halfLong=(sine.x+sine.y)*rsqrt(max(.002,2.+2.*(sine.x*sine.y+lateral)));
 float fresnel=1.-sqrt(max(.0,.5+.5*phi));
 float bias=shift+.02*(fibre.z-.5);
 float fall=halfLong+bias;
 float shine=highlight(fall+.058,95.+127.*seed);
 float gloss=highlight(fall-.146,34.+30.*seed);
 float warm=highlight(fall-.043,53.+55.*seed);
 float dry=lerp(.75,1.11,seed)*(.74+.29*grain);
 // A neutral cuticle, tinted broad interior and softer colour in
 // transmission. The rarer, bright fibres should not flatten the others.
 float spec=shine*(.127+.068*fresnel*fresnel)*(.54+.46*sqrt(max(.0,1.-forward)));
 float3 reflected=(spec).xxx*dry*grain;
 float3 inside=pigment*(.39+1.24*forward*(1.-forward))*(.21+gloss*2.7)*dry;
 float3 through=(pigment*2.23+sqrt(pigment)*.25)*warm*forward*forward;
 return (reflected+inside+through)*sqrt(max(lateral,.004));
}

 float3 licht(float3 T,float3 V,float3 N,float4 fibre,float4 optical,float along,float shadowDepth,bool fine,float2 rays){
  float3 L=normalize(_WorldSpaceLightPos0.xyz);
  float3 B=normalize(float3(-.773,.38,.674));
  float3 pigment=_Id==0?float3(1.016,.36,.225):_Id==1?float3(1.,1.,1.):float3(6.06,6.52,5.23);
  if(_Id==3)pigment=float3(.43,.358,.39);
  if(_Id==4)pigment=float3(.154,.538,1.53);
  pigment=lerp(pigment,_Eigenpigment.rgb,_Eigenpigment.a);
  float3 keyTone=lerp(float3(1.,.839,.712),_LightColor0.rgb*.576,1.-_Atelier)*(.691+.309*rays.x);
  float3 rimTone=lerp(float3(1.,.657,.369),float3(.741,.889,1.),(1.-_Atelier)*.853)*(.76+.24*rays.y);
  float radiance=lerp(.781,1.048,_Atelier);
  float hairWater=_Feucht;
   float root=smoothstep(.0,.158,along);
 float seed=fibre.x,tone=fibre.z;
 float direct=clamp(.156+.927*dot(N,L),.063,1.);
 float rim=clamp(.265+.97*dot(N,B),.117,1.);
 float j=dot(T,normalize(V+B));
 float grain=frac(seed*49.781);
 float shift=(seed-.483)*.127+sin(along*28.6+seed*9.)*.021+sin(along*70.51+seed*26.7)*.009;
 shift+=.031*(grain-.5)+.013*sin(along*100.7+grain*35.2);
 
 float back=highlight(j+.053-shift,112.+seed*84.);
 float cuticle=(.81+.21*sin(seed*16.43+along*86.)+.142*sin(seed*51.+along*211.))*(.731+.471*grain);
  // Attenuate opposed lobes and introduce a desaturated reflection from
  // the top of the hall. Light does not disappear in the shadow of a roll.
  float ceiling=dot(T,normalize(V+float3(.091,.969,.233)));
 float scatter=pow(clamp(-dot(V,B),0.,1.),1.4)*(.096+.904*rim);
 float grazing=pow(max(0.,1.-abs(dot(N,V))),3.1);
 float3 melanin=lerp(float3(.0109,.0066,.0051),float3(.063,.033,.021),tone*tone);
  melanin*=(1.-hairWater*.456)*pigment*lerp(float3(.84,.774,.787),float3(1.11,1.04,1.08),smoothstep(.0,.68,along));
 float faded=.767+.233*root;
 float ao=clamp(optical.a,0.,1.);
 float occlusion=clamp(1.083-.58*shadowDepth,.31,1.)*(.621+.554*ao);
 float keyTrans=clamp(ao+dot(optical.rgb,L)*.795,.142,1.);
 float rimTrans=clamp(ao+dot(optical.rgb,B)*.895,.157,1.);
 direct*=.11+1.33*keyTrans;
 rim*=.14+1.47*rimTrans;
 float3 body=melanin*(.671+direct*.694+.189*rim)*(.752+seed*.49);
 float3 primary=keyTone*direct*fibreScatter(T,V,L,melanin,cuticle,seed,shift,fibre)*1.17;
 float3 secondary=rimTone*rim*fibreScatter(T,V,B,melanin,cuticle,seed,-shift,fibre)*1.26;
 float3 transmission=rimTone*(.15+melanin*3.86)*scatter*max(.12,grazing);
 float3 col=(body+primary+secondary+transmission)*occlusion*faded*radiance;
 if(_Atelier<.5){
   float3 sunWindow=normalize(mul(float3(-.701,.467,.537),(float3x3)UNITY_MATRIX_V));
   float3 kick=fibreScatter(T,V,sunWindow,melanin,cuticle,seed,shift,fibre);
   col+=float3(1.,.737,.47)*kick*occlusion*(.66+.77*ao)*saturate(dot(N,sunWindow)+.325);
   col+=float3(1.,.784,.61)*melanin*(.47+.61*ao)*faded;
 }
 float3 panelDir=normalize(float3(-.813,.43,-.319));
 float panel=dot(T,normalize(V+panelDir));
 float accent=highlight(panel-.124+shift,57.)*.021+highlight(panel+.073+shift,117.)*.062;
 col+=accent*float3(1.,.823,.647)*cuticle*saturate(dot(N,panelDir)+.22)*(.127+.82*ao)*_Atelier;
 col+=rimTone*(.019+.087*back)*rim*grazing*(_Atelier*.77+.23);

 float soft=highlight(ceiling+.017+shift,18.3);
  col+=float3(.036,.033,.035)*soft*ao*(.46+.53*N.y)*cuticle;
  col+=grazing*(.013+.033*seed)*direct*keyTone;
  // Forward scattering is strongest on the outermost fibres. Break the
  // highlight into hair-sized glints and preserve the hue of the source.
  float edge=smoothstep(.633,.958,ao)*smoothstep(.36,.88,dot(B,N));
  col+=rimTone*edge*(.012+seed*seed*.096)*(.37+.62*grazing);
 if(fine){
  col+=rimTone*(scatter*(.128+back*.34)*(.2+seed)+.131*pow(max(dot(N,B),0.),4.))*root*lerp(.61,1.,ao);
   col+=edge*rimTone*root*(.453+1.41*back)*(.37+.62*seed)*(.186+.631*grazing);
   col+=keyTone*.056*direct*root*ao*pow(seed,3.);
 }

  float3 warmTone=(_Id==0?float3(.908,.847,.801):_Id==2?float3(.794,.846,.837):float3(.919,.943,.964));
  float rootShadow=1.-.263*(1.-smoothstep(.0,.223,along))*(1.-.32*seed);
  float shade=1.-.382*smoothstep(.54,.989,along)*(1.-smoothstep(-.85,.29,N.z));
  return col*shade*warmTone*rootShadow*lerp(.808,1.001,smoothstep(.057,.893,ao));
 }
 Out vs(uint vertex:SV_VertexID,uint instance:SV_InstanceID){
  Out o;
  uint id=instance+(uint)_Erster;
  uint k=id*135;
  uint j=(vertex>>1)*(64u/(uint)_Segmente);
  float signEdge=vertex%2==0?-1.:1.;
  float4 sig=signatur(k);
  float u=j*.015625;
  float layer=_Lage,seed=sig.x;
  bool fine=_Lage==1||_Lage==2;
  float3 x=bindMM(k,j);
  float3 along=haarMM(id,min(j+1,64u))-haarMM(id,max((int)j-1,0));
  float3 local=lokal(x+bogen(id,j));
  // Inside Vesper's cowl, the pinned bun flattens against the lining.
  if(_Id==3){
    float fold=1.-smoothstep(-.095,-.024,local.z);
    local.z+=fold*max(0.,-.052-local.z)*.76;
    local.x*=1.-.132*fold;
    local.y-=max(.0,local.y-1.773)*.228;
  }
  float3 world=mul(_Matrix,float4(local,1.)).xyz;
  float3 formN=0;Formfeld(world,formN,1,false,false,7);
  float3 d=mul((float3x3)_Matrix,float3(-along.x,along.yz));
  float3 v=normalize(_WorldSpaceCameraPos-world);
  float3 T=normalize(d+float3(1e-8,0.,0.));
  float3 r=float3(x.x,(x.y-31.)*.82,(x.z-26.)*.684);
  float bun=(1.-smoothstep(-133.,-78.,x.z))*(1.-smoothstep(68.,96.,x.y));
  r=lerp(r,float3(x.x+7.,x.y+16.,x.z+91.)*1.168,bun);
  if(_Lage==3)r=lerp(r,float3(x.x,x.y*.18,x.z+119.),smoothstep(.17,.39,u));
  float3 N=normalize(mul((float3x3)_Matrix,float3(-r.x,r.yz)));
  float4 p=mul(UNITY_MATRIX_VP,float4(world,1));
  float2 tangent=mul((float3x3)UNITY_MATRIX_V,normalize(cross(v,T)+float3(1.e-9,0.,0.))).xy;
  float2 side=tangent*float2(1.,_ProjectionParams.x);
  float taper=(.28+.72*smoothstep(0.,.062,u))*(1.-.94*smoothstep(.767,1.,u));
  float pitch=2.*max(.0001,p.w)/(_ScreenParams.y*max(abs(UNITY_MATRIX_P[1][1]),.0001));
  float radius=sig.y*.000001*taper*_Gross*min(2.41,rsqrt(_Dichte));
  float pixelSpan=fine?max(.703,radius/pitch+.304):max(.511,radius/pitch+.193);
  p.xy+=side*signEdge*pixelSpan*2.*p.w/_ScreenParams.xy;
  o.clip=p;
  float coverage=clamp((radius/pitch+.046*taper)/pixelSpan,.012,1.);
  float temple=smoothstep(98.,113.,x.z)*(1.-smoothstep(127.,142.,x.z))*smoothstep(13.,31.,abs(x.x))*smoothstep(26.,44.,x.y);
  float arc=90.32-.922*abs(x.x)-2.89*sin(.16*x.x+.97);
  float density=smoothstep(-6.43,6.37,x.y-arc+5.61*(seed-.5));
  float emergence=lerp(1.,.026+.974*density,temple);
  float nape=(1.-smoothstep(-8.,16.,x.z))*smoothstep(-69.,-31.,x.z)*(1.-smoothstep(8.,29.,x.y))*smoothstep(24.,41.,abs(x.x))*(1.-smoothstep(.15,.43,u));
  float contact=x.y+108.-1.69*abs(x.x)+5.71*(seed-.5)-.227*(x.z+21.);
  if(fine)coverage*=lerp(1.,lerp(.23,.883,smoothstep(-21.,13.,contact)),nape);
  else emergence*=lerp(1.,.179+.821*smoothstep(-16.,12.,contact),nape);
  float4 optical=tex3Dlod(_Dichtefeld,float4(x/384.+.5,0));
  optical.rgb=mul((float3x3)_Matrix,(optical.xyz-.502)*float3(-1.51,1.51,1.51))/_Gross;
  if(_Lage==3)optical=lerp(optical,float4(.0,.0,.0,.57+.31*smoothstep(8.,51.,length(r))),smoothstep(.17,.39,u));
  float2 rays=1.;
  if(_RTAn!=0)rays=_Reflexe[id].xy;
  float3 col=licht(T,v,N,sig,optical,u,saturate(1.34-length(r)/110.),fine,rays);
  if(_Reif>.001){
    float2 axis=float2(atan2(x.x,x.z+.001)*.15915494,.928+local.y/1.86);
    float ice=tex2Dlod(_Niederschlag,float4(axis,0,0)).a;
    float sparkle=frac(37.35*seed+.0073*x.x+.024*x.z+u*3.1);
    float grain=smoothstep(.56,1.,sparkle)*(.235+.765*seed);
    float spots=.196+.804*grain;
    float tips=lerp(.23,1.,smoothstep(.194,.906,u));
    float layerIce=ice*_Feucht*tips*(.41+.59*smoothstep(-.44,.95,N.y));
    col=lerp(col,float3(.614,.763,.966)*(.417+.51*optical.w),saturate(spots*layerIce));
  }
  // A persistent loss of length on individual fibres, softer at the
  // outside of the affected lock. Roots and scalp are never cut out.
  if(dot(_Senge,_Senge)>1.e-6){
     float3 start=bindMM(k,0);
     float3 ende=bindMM(k,57);
     float seite=smoothstep(-6.,6.,_Lage==3?ende.x+3.:start.x);
     float damage=lerp(_Senge.y,_Senge.x,seite);
     float hot=lerp(_Senge.w,_Senge.z,seite);
     float hit=smoothstep(.011,.231,damage+.073*(seed-.5));
     float impact=_Lage==3?.94:(_Lage==2?.647:.353)*smoothstep(-57.,63.,-start.z+.344*abs(start.x));
     float strength=hit*impact*(.32+.68*smoothstep(.0,.841,damage));
     float endAt=1.-strength*(.303+.381*frac(15.15*seed));
     float singe=smoothstep(endAt-.197,endAt,u)*smoothstep(.0,.063,strength);
     col=lerp(col,col*float3(.261,.108,.056)+float3(.016,.006,.003),singe);
     col+=float3(2.07,.364,.051)*singe*hot*smoothstep(endAt-.041,endAt,u)*(1.-smoothstep(endAt,endAt+.013,u));
     float bleibt=1.-smoothstep(endAt-.011,endAt+.005,u);
     coverage*=bleibt;emergence*=bleibt;
  }
  float below=(1.-smoothstep(-139.,-64.,x.y))*(1.-smoothstep(-12.,28.,x.z));
  col*=lerp(float3(1.,1.,1.),float3(.432,.502,.59),below*_Atelier);
  o.c=float4(col,coverage);
  o.edge=float3(signEdge,emergence,u);
  o.life=float2(seed,sig.w);o.probe=x.xy*.001;
  return o;
 }
 float4 kern(Out i):SV_Target {
   float u=i.edge.z;
   float seed=i.life.x;
   float alpha=1.;
   if(_Lage==3){
    clip(.921+.073*sqrt(frac(seed*51.41))-u);
    alpha*=1.-smoothstep(.956,1.,u);
   }
   clip(u-.003-seed*seed*.078);clip(.997-u);clip(i.edge.y-.008);
   alpha*=clamp(.131+smoothstep(.0,.158,u)*.791+i.c.a*.729-.134*abs(i.edge.x),.068,1.)*i.edge.y;
   clip(alpha-.125);
   if(_FindeNaht>.5)return float4(104.,i.probe,1.);
   return float4(i.c.rgb,alpha);
 }
 float4 fein(Out i):SV_Target {
   float u=i.edge.z;
   float a=i.c.a*(1.-smoothstep(.276,.994,abs(i.edge.x))*.945);
   a*=i.life.y*(.012+.988*smoothstep(.0,.087,u))*(1.-smoothstep(.892,1.,u));
   if(_Lage==2){a*=1.33+.36*smoothstep(.04,.51,u);i.c.rgb*=.79+.16*i.life.x;}
   clip(a-.006);
   if(_FindeNaht>.5){clip(a-.21);return float4(104.,i.probe,1.);}
   return float4(i.c.rgb,clamp(a,0.,.966));
 }
 ENDCG
 Pass {
  AlphaToMask On Blend Off ZWrite On
  CGPROGRAM
  #pragma target 5.0
  #pragma vertex vs
  #pragma fragment kern
  ENDCG
 }
 Pass {
  AlphaToMask Off Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
  CGPROGRAM
  #pragma target 5.0
  #pragma vertex vs
  #pragma fragment fein
  ENDCG
 }
 }
}