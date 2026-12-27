#ifndef ASCHFLUT_ABNUTZUNG
#define ASCHFLUT_ABNUTZUNG
// Sichtbarer Zustand von Waffen und Schild (O141): Schrammen, stumpfer Glanz, Scharten in der Schneide.
// Alles hängt an der Lage im Gegenstand, wandert also nicht. Gesetzt je Renderer (Atelier/Waffenzustand.cs); 0 = heil, dann kostet es nur den Vergleich.
float _Verschleiss;            // 0 heil bis 1 unbrauchbar
float4 _Schneide;              // z=1: unteres und oberes Ende der Schneide in Metern; z=2: Mitte des Schilds, w Drehung seiner Ebene um die Hochachse; z=0: keine Kante
float _Schneidenbreite[96];    // z=1: halbe Breite an 24 Stellen der Schneide; z=2: Abstand des Rands von der Mitte in 96 Richtungen
float3 AbZufall(float3 p){p=frac(p*float3(.1031,.1030,.0973));p+=dot(p,p.yxz+33.33);return frac((p.xxy+p.yxx)*p.zyx);}
float AbRausch(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);
 return lerp(lerp(AbZufall(float3(i,1)).x,AbZufall(float3(i+float2(1,0),1)).x,f.x),lerp(AbZufall(float3(i+float2(0,1),1)).x,AbZufall(float3(i+1.,1)).x,f.x),f.y);}
// Eine Lage kurzer, gerader Kratzer: je Kästchen höchstens einer. q in Metern, zelle und breit in Metern, pix = Meter je Bildpunkt.
float AbSchrammen(float2 q,float zelle,float breit,float dichte,float saat,float pix){
 float2 g=q/zelle+saat*float2(3.17,7.31),id=floor(g),f=frac(g)-.5;float3 z=AbZufall(float3(id,saat));if(z.x>dichte)return 0.;
 float3 y=AbZufall(float3(id.yx,saat+5.));float a=(y.x-.5)*2.4+(y.z>.72?1.2:0.);float s,c;sincos(a,s,c);f-=(z.yz-.5)*.26;
 float2 d=float2(c*f.x+s*f.y,c*f.y-s*f.x);float lang=.16+.2*y.y,b=max(breit,pix*.6);
 float t=saturate(1.-abs(d.y+.05*sin(d.x*9.+z.y*6.))*zelle/b)*smoothstep(lang,lang*.55,abs(d.x));return t*(breit/b)*(.55+.45*z.z);
}
// P Welt, N Flächennormale, n Normale mit Relief.
void Abnutzung(float3 P,float3 N,inout float3 n,inout float3 base,inout float rau,float metal){
 [branch] if(_Verschleiss>.004){
  float v=_Verschleiss;float3 p=mul(unity_WorldToObject,float4(P,1)).xyz,m=abs(mul((float3x3)unity_WorldToObject,N));
  float2 q=m.z>=m.x&&m.z>=m.y?p.xy:m.x>=m.y?p.zy+.37:p.xz+.71;float pix=max(length(ddx(p)),length(ddy(p)));
  float hell=0.;
  // Scharten: kleine, ungleiche Kerben von der Schneide her, am Schild vom Rand her. Dahinter bleibt ein schmaler heller Grat.
  // ab = Abstand zur Kante, lang = Weg an ihr entlang, beides in Metern.
  float ab=1.,lang=0.,seite=0.,kerben=0.,bruch=1.;bool rand=_Schneide.z>1.5;
  [branch] if(rand){
   float2 d=float2(p.x*cos(_Schneide.w)+p.z*sin(_Schneide.w),p.y)-_Schneide.xy;float w=(atan2(d.y,d.x)/6.2831853+.5)*96.;int i0=((int)w)%96;ab=lerp(_Schneidenbreite[i0],_Schneidenbreite[(i0+1)%96],frac(w))-length(d);lang=w*.023;seite=37.;
   // Nur von vorn oder hinten ist eine Scharte ein Ausbruch im Umriss. Schräg sähe man durch sie in den hohlen Wulst, dort wird sie nur gemalt.
   float3 blick=normalize(mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz-p);bruch=.45*smoothstep(.78,.93,abs(dot(blick,float3(-sin(_Schneide.w),0,cos(_Schneide.w)))));
  }else if(_Schneide.z>.5&&p.y>_Schneide.x&&p.y<_Schneide.y){
   float t=saturate((p.y-_Schneide.x)/(_Schneide.y-_Schneide.x))*23.;int i0=min(22,(int)t);ab=lerp(_Schneidenbreite[i0],_Schneidenbreite[i0+1],t-i0)-abs(p.x);lang=p.y;seite=p.x>0.?11.:23.;
  }
  [branch] if(ab<.03){
   float grat=0.;
   [unroll] for(int k=0;k<2;k++){
    float zelle=(k==0?.043:.017)*(rand?2.1:1.),g=lang/zelle+k*.37,id=floor(g);float3 z=AbZufall(float3(id,seite,k+2.));
    float tief=(k==0?.0052:.0022)*(rand?3.:1.)*(.45+.55*z.y)*smoothstep(0.,.75,v),halb=tief*(.7+.9*z.z);
    if(z.x<v*(k==0?.62:rand?.5:.8)){float d=abs((frac(g)-.5-(z.z-.5)*.5)*zelle)/max(halb,1e-4),kerbe=tief*(1.-d*(.55+.45*d));
     // Der Schildrand ist ein hohler Wulst: nur die äußere Hälfte ausbrechen, der Rest ist eingedrückt und dunkel.
     // ab liegt an seiner Außenwand oft unter null, ohne die Abfrage schnitte auch eine Tiefe von null aus.
     if(!rand||kerbe*bruch>.0004)clip(ab-kerbe*bruch);grat=max(grat,smoothstep(.0014,.0002,ab-max(kerbe,0.))*step(d,1.25));if(rand)kerben=max(kerben,saturate((kerbe-ab)/max(tief,1e-4)*2.));}
   }
   float stumpf=smoothstep(.0035,.0004,ab)*v;hell=max(grat*.9,rand?0.:stumpf*(.35+.4*AbRausch(float2(lang*210.,seite))));
  }
  float s=AbSchrammen(q,.062,.0011,v*.85,1.,pix)+AbSchrammen(q,.031,.0006,v*.8,2.,pix)+.7*AbSchrammen(q,.017,.00035,v*.75,3.,pix);s=saturate(s);
  float fleck=AbRausch(q*38.)*.6+AbRausch(q*117.)*.4,matt=v*smoothstep(.22,.72,fleck+.28*v);
  // Metall: blanke Kratzer auf angelaufenem Grund, spät etwas Rost. Holz und Leder: helles, raues Inneres.
  float3 alt=lerp(base*lerp(1.,.62,matt),base*float3(.80,.52,.34)+float3(.030,.013,.005),metal*smoothstep(.62,.80,fleck)*smoothstep(.45,1.,v)*.7);
  // Spät verliert Metall seinen Ton: stumpf, bräunlich, ohne Spiegel. Dazu wenige flache Dellen, nicht auf Klingen.
  float an=metal*smoothstep(.4,1.,v);alt=lerp(alt,dot(alt,float3(.3,.59,.11))*float3(.98,.82,.62),an*(.4+.4*fleck));rau=saturate(rau+.24*an);
  float delle=0.;
  [branch] if(v>.45&&metal>.3&&(_Schneide.z<.5||rand)){
   float3 g=p/.15+.31,id=floor(g),z=AbZufall(id+9.);if(z.x<.55*smoothstep(.45,1.,v)){float d=length((frac(g)-.5-(z.yzx-.5)*.4)*.15)/(.026+.02*z.y);delle=saturate(1.-d*d);delle*=delle;}
  }
  alt*=1.-.55*kerben-.22*delle;
  float3 blank=lerp(base*1.35+float3(.085,.062,.040),min(base*1.55+.10,.92),metal);
  base=lerp(alt,blank,saturate(max(s*.8,hell)));rau=saturate(lerp(rau+.26*matt,lerp(.78,.34,metal),max(s,hell)*.7));
  // Tiefe der Kratzer aus der Bildableitung, wie bei der Maserung im Shader Ding.
  float h=-s*.0006*saturate(1.-pix*420.)-delle*.006*smoothstep(.45,1.,v)-kerben*.003;float3 p1=ddx(P),p2=ddy(P),a=cross(p2,N),b=cross(N,p1);float det=dot(p1,a);
  n=normalize(n-clamp((a*ddx(h)+b*ddy(h))*sign(det)/max(1e-10,abs(det)),-.6,.6));
 }
}
#endif
