#ifndef ASCHFLUT_BODENWETTER
#define ASCHFLUT_BODENWETTER

// One fixed coordinate frame for all terrain patches, grass and foliage.
// The lower and upper halves contain consecutive fixed simulation steps.
// Channels store snow, soil moisture, surface water and frozen film.
UNITY_DECLARE_TEX2D(_BruchBodenFeld);
UNITY_DECLARE_TEX2D(_BruchBodenAbdruck);
float4 _BruchBodenKarte;  // lower left edge, inverse side length, active
float4 _BruchBodenLauf;   // interpolation, rain, simulation seconds, wind
float4 _BruchBodenWall;   // x Steilheit des Rands um Fußspuren
float4 _BruchBodenSpur;   // centre xz, inverse side length, inverse resolution

float4 BruchSpeicher(float3 welt){
   float2 uv=(welt.xz-_BruchBodenKarte.xy)*_BruchBodenKarte.z;
   if(_BruchBodenKarte.w<.5 || any(uv<0.) || any(uv>1.))return 0.;
   // The map includes its boundary samples. Do not mix the opposite ends.
   uv=clamp(uv,.25*_BruchBodenKarte.z,1.-.25*_BruchBodenKarte.z);
   uv.y*=.5;
   float4 a=UNITY_SAMPLE_TEX2D_LOD(_BruchBodenFeld,uv,0.);
   float4 b=UNITY_SAMPLE_TEX2D_LOD(_BruchBodenFeld,uv+float2(0.,.5),0.);
   return lerp(a,b,_BruchBodenLauf.x);
}
float2 BruchNiederschlag(float3 welt){
   return BruchSpeicher(welt).xy;
}
float BruchKorn(float2 i){
   float3 q=frac(i.xyx*float3(.1031,.103,.0973));
   q+=dot(q,q.yzx+33.33);
   return frac((q.x+q.y)*q.z);
}
float BruchPulver(float2 p){
   float2 i=floor(p),u=frac(p);
   u=u*u*(3.-2.*u);
   return lerp(lerp(BruchKorn(i),BruchKorn(i+float2(1.,0.)),u.x),
               lerp(BruchKorn(i+float2(0.,1.)),BruchKorn(i+1.),u.x),u.y);
}
// Every expanding wave dies before reaching a cell boundary. A rotated
// second field breaks up the pattern without a search through neighbours.
float2 BruchKreis(float2 p,float zeit,float regen){
   float zufall=BruchKorn(floor(p));
   float2 d=frac(p)-.5-.298*(frac(zufall*float2(71.3,219.7))-.5);
   float alter=frac(zeit+zufall*13.23);
   float r=length(d);
   float ab=r-.308*alter;
   float k=saturate(1.-abs(ab)*14.9);
   float energie=smoothstep(.02,.18,alter)*(1.-alter*alter);
   energie*=saturate((regen-frac(zufall*21.59))/.19+.39);
   return d*rsqrt(.000024+r*r)*(sin(ab*68.)*k*k*energie);
}
float BruchTritt(float2 uv){
   return UNITY_SAMPLE_TEX2D_LOD(_BruchBodenAbdruck,uv,0.).r;
}
void BruchBoden(float3 P,float3 N,inout float3 pigment,inout float3 n,inout float r,
                inout float ao,inout float wet,inout float puddle){
   float4 feld=BruchSpeicher(P);
   wet=0.;puddle=0.;
   float2 p=P.xz;
   float2 dx=ddx(p),dy=ddy(p);
   float dist=max(length(dx),length(dy));
   [branch] if(dot(feld,1.)<.001)return;
   float hang=smoothstep(.39,.91,N.y);
   float uneben=BruchPulver(float2(p.x*3.47-p.y*1.72,p.y*3.47+p.x*1.72))-.5;
   float fein=1.-smoothstep(.013,.079,dist);
   float kristall=(BruchKorn(floor(137.*p))-.5)*(1.-smoothstep(.002,.011,dist));
   float flocke=(BruchPulver(p*23.4+uneben)-.5)*fein;
   float form=.68*uneben+.43*flocke+.16*(n.x-.63*n.z);
   float eis=feld.w;
   float schnee=saturate(feld.x*hang);
   float weiss=smoothstep(.037,.968,schnee*1.33+form*.51);
   weiss*=smoothstep(.002,.14,schnee);
   float see=saturate(feld.z+.204*form);
   see=smoothstep(.057,.684,see)*smoothstep(.92,.997,N.y)*saturate(feld.z*13.);
   wet=feld.y*(1.-weiss);
   puddle=see*(1.-weiss);
   float3 erde=pigment*lerp(1.,float3(.439,.514,.603),feld.y);
   erde=lerp(erde,erde*float3(.38,.57,.67)+float3(.009,.021,.029),see);
   erde=lerp(erde,erde*.744+float3(.068,.114,.139),eis);
   r=lerp(r,.384+.108*form,wet);
   r=lerp(r,lerp(.139,.246,eis),see);
   float2 ring=0.;
   [branch] if(puddle>.02&&_BruchBodenLauf.y>.001&&dist<.041){
      float t=_BruchBodenLauf.z,regen=_BruchBodenLauf.y;
      float2 q=float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
      float2 b=BruchKreis(q*2.35+13.2,t*1.71,regen);
      ring=BruchKreis(p*1.73,t*1.39,regen)+float2(.8*b.x+.6*b.y,.8*b.y-.6*b.x);
      ring*=.335*(1.-eis)*(1.-smoothstep(.009,.041,dist))*saturate(regen*6.);
   }
   float2 kraeuseln=float2(sin(29.*p.x+12.*p.y+_BruchBodenLauf.z*2.8),
                           cos(11.*p.x-35.*p.y-_BruchBodenLauf.z*1.8));
   float2 wellen=ring+kraeuseln*(.0012*_BruchBodenLauf.w*(1.-eis)*fein);
   float3 oben=normalize(float3(wellen.x,1.,wellen.y));
   float3 grund=normalize(lerp(n,oben,.962*see));
   float3 reif=normalize(lerp(N,n,.18)+float3(flocke,0.,uneben)*.059);
   // Smooth-packed snow has a blue shadow and keeps some of the path's
   // relief at the edge. The original ground remains visible in patches.
   float3 pulver=float3(.636,.711,.806)*(.986+.138*uneben+.14*flocke+.15*kristall);
   pigment=lerp(erde,pulver,weiss);
   ao=lerp(ao,.92+.058*form,weiss);
   r=lerp(r,.809+.117*flocke,weiss);
   n=normalize(lerp(grund,reif,weiss));

   float2 versatz=(p-_BruchBodenSpur.xy)*_BruchBodenSpur.z;
   float rand=max(abs(versatz.x),abs(versatz.y));
   [branch] if(_BruchBodenSpur.z>0. && rand<.493){
      float2 uv=versatz+.5;
      float2 e=float2(_BruchBodenSpur.w,0.);
      float mitte=BruchTritt(uv);
      float links=BruchTritt(uv-e),rechts=BruchTritt(uv+e);
      float unten=BruchTritt(uv-e.yx),obenZ=BruchTritt(uv+e.yx);
      float gew=1.-smoothstep(.409,.492,rand);
      float tiefe=(.63*mitte+.0925*(links+rechts+unten+obenZ))*gew;
      float saum=max(0.,max(max(links,rechts),max(unten,obenZ))-mitte)*gew;
      float2 slope=float2(rechts-links,obenZ-unten)*gew;
      float matsch=wet*(1.-eis)*(1.-see);
      float druck=saturate(weiss+.65*matsch);
      pigment=lerp(pigment,erde*lerp(.34,.05,weiss)+float3(.40,.485,.60)*weiss,tiefe*druck);
      pigment+=float3(.167,.188,.207)*(saum*weiss);
      // Wet rim: damp mud darkens at the lip of a print; water pools inside.
      pigment*=1.-.22*saturate(saum*4.)*matsch*(1.-weiss);
      ao*=1.-lerp(.361,.20,weiss)*druck*tiefe;
      r=lerp(r,.363,tiefe*druck);
      r=lerp(r,.21,saturate(tiefe*2.)*matsch*saturate(_BruchBodenLauf.y*3.)*(1.-weiss));
      n=normalize(n+float3(slope.x,0.,slope.y)*druck*(.32+.259*weiss));
      // Aufgeworfener Rand: verdrängter Schnee und Schlamm liegt als kleiner Wall um den Abdruck.
      // b ist der weich verbreiterte Abdruck; 4b(1-b) hat seinen Kamm genau am Übergang.
      [branch] if(_BruchBodenWall.x>0.){
         float2 w=e*4.2,s=w*.72;
         float r1=BruchTritt(uv+w),l1=BruchTritt(uv-w),o1=BruchTritt(uv+w.yx),u1=BruchTritt(uv-w.yx);
         float ro=BruchTritt(uv+s.xx),lu=BruchTritt(uv-s.xx),ru=BruchTritt(uv+float2(s.x,-s.x)),lo=BruchTritt(uv+float2(-s.x,s.x));
         float b=saturate((2.*mitte+r1+l1+o1+u1+ro+lu+ru+lo)*.1);
         float2 gb=float2(r1-l1+.7*(ro+ru-lo-lu),o1-u1+.7*(ro+lo-ru-lu))*.29;
         float klumpen=.72+.56*BruchPulver(p*47.);
         float wall=4.*b*(1.-b)*saturate(1.-1.25*mitte)*klumpen*druck*gew;
         n=normalize(n-float3(gb.x,0.,gb.y)*(1.-2.*b)*_BruchBodenWall.x*druck*gew*klumpen);
         pigment*=1.+wall*lerp(.28,.24,weiss);
         pigment+=float3(.13,.12,.10)*wall*weiss;
         ao*=1.-.16*wall*(1.-weiss);
         r=lerp(r,.90,wall*.5);
      }
   }
}
#endif
