#ifndef ASCHFLUT_TRAGEFALTEN
#define ASCHFLUT_TRAGEFALTEN
// Falten durch Bewegung, Anlegerand beim An- und Ausziehen, eigene Haut- und Augenfarbe.
// Alle Werte sind ohne Zuweisung 0 und ändern dann nichts.
float4 _Falten;             // Beugung vorn, Neigung zur Seite (-1..1), Drehung (-1..1), Streckung
float4 _Anzug;              // Randhöhe in Schneiderkoordinaten, Richtung, aktiv
float4 _Hautton,_Augenton;  // rgb Faktor, a Stärke
float _Sprossen;
float _Alter;               // 0 jung bis 1 alt, nur Kopfart Mann (Atelier/Dorfgestalt.cs)
float4 _NarbeA,_NarbeB;     // Anfang und halbe Breite, Ende und Stärke; Bindehaltung in Metern
float4 _Zeichen,_Zeichenton; // Muster, Volksmerkmal, Mundhöhe, Abstand Mund bis Auge; Farbe und Stärke (Spiel/Merkmale.cs)
float Faltenhoehe(float3 p,float breit){
 float taille=smoothstep(1.075,1.135,p.y)*(1.-smoothstep(1.185,1.255,p.y));
 float vorn=smoothstep(-.03,.07,p.z),fein=lerp(150.,285.,saturate(breit));
 float weich=.7+.3*sin(p.x*31.+p.y*9.);
 float beuge=saturate(_Falten.x)*vorn;
 float seite=saturate(_Falten.y*sign(p.x))*smoothstep(.03,.10,abs(p.x));
 float h=(beuge+seite)*weich*sin(p.y*fein+1.4*sin(p.x*17.)+.6*sin(p.x*43.));
 h+=_Falten.z*.8*sin((p.y+.62*sign(_Falten.z)*p.x)*fein*.72+.8*sin(p.x*23.+p.z*19.));
 return h*taille;
}
float3 Tragefalten(float3 p,float breit){
 if(dot(abs(_Falten.xyz),1.)<.02||p.y<1.06||p.y>1.27)return 0.;
 const float e=.0009;float h=Faltenhoehe(p,breit);
 float3 g=float3(Faltenhoehe(p+float3(e,0.,0.),breit)-h,Faltenhoehe(p+float3(0.,e,0.),breit)-h,Faltenhoehe(p+float3(0.,0.,e),breit)-h)/e;
 return g*lerp(.0008,.00165,saturate(breit));
}
void Anzugrand(float3 p,inout float rand){
 float s=(p.y-_Anzug.x)*_Anzug.y+.007*sin(p.x*47.+p.z*29.)+.004*sin(p.x*113.-p.z*71.);
 clip(s);rand=min(rand,s*3.);
}
// Verheilte Narbe: schmale, leicht unruhige Linie, heller und glatter als die Haut ringsum.
void Narbe(float3 p,inout float3 c,inout float r){
 if(_NarbeB.w<.01)return;
 float3 d=_NarbeB.xyz-_NarbeA.xyz,q=p-_NarbeA.xyz;float t=saturate(dot(q,d)/max(1e-7,dot(d,d)));
 float unruhe=.0006*sin(t*23.+1.3)+.00035*sin(t*61.);
 float weit=length(q-t*d+float3(unruhe,unruhe*.6,0.)),breit=_NarbeA.w*(.45+.55*sin(3.14159*saturate(t*.92+.04)));
 float kern=1.-smoothstep(breit*.35,breit,weit),rand=(1.-smoothstep(breit,breit*2.6,weit))*(1.-kern);
 c=lerp(c,c*float3(1.42,1.22,1.18)+float3(.030,.012,.010),kern*_NarbeB.w);
 c*=lerp(1.,float3(.86,.70,.68),rand*.6*_NarbeB.w);r=lerp(r,r*.80,kern*_NarbeB.w);
}
float _Startmuster; // Startkleidung: 1 Sterne, 2 Blätter, 3 Steppung, 4 Streifen (Spiel/Startausruestung.cs)
bool Startfeld(float2 q,float px,out float m,out float dunkel,out float fern){ // q in Feldern, px: Bildpunkt in Feldern
 m=dunkel=fern=0.;if(_Startmuster<.5)return false;
 int nr=(int)(_Startmuster+.5);
 px=clamp(px,.01,1.);
 fern=1.-smoothstep(.25,.8,px);if(fern<=0.)return false;
 float2 z=q;z.x+=.5*fmod(abs(floor(z.y)),2.);float2 e=frac(z)-.5;
 if(nr==1){float a=atan2(e.y,e.x),l=length(e);m=1.-smoothstep(-px,px,l-.13*(1.+.75*cos(4.*a)));m=max(m,1.-smoothstep(.03,.03+px,length(e-float2(.34,.30))));}
 else if(nr==2){float2 d=float2(e.x*.8+e.y*.6,e.y*.8-e.x*.6);float w=.11*saturate(1.-d.x*d.x/.09);m=(1.-smoothstep(w-px*.5,w+px*.5,abs(d.y)))*step(abs(d.x),.3);dunkel=m*(1.-smoothstep(.012,.012+px,abs(d.y)));}
 else if(nr==3){float2 d=abs(frac(float2(q.x+q.y,q.x-q.y)*.5)-.5);float k=min(d.x,d.y);dunkel=1.-smoothstep(.025,.03+px,k);m=.45*smoothstep(.05,.25,k);}
 else{float s=abs(frac(q.x*.5)-.5);m=1.-smoothstep(.09,.09+px,s);dunkel=.6*(1.-smoothstep(.015,.015+px,abs(s-.16)));}
 return true;
}
bool Startmuster(float3 p,out float m,out float dunkel,out float fern){ // 20 Felder rund um den Körper, rund 4,5 cm hoch
 return Startfeld(float2(atan2(p.x,p.z)*3.1830989,p.y*22.),max(length(ddx(p)),length(ddy(p)))*22.,m,dunkel,fern);
}
// Auf dem dunklen Mieder als farbige Stickerei: je Klasse eigener Faden, sonst sähen alle vier Startkleider gleich aus.
void Startfaden(float m,float dunkel,float fern,inout float3 c,inout float r,inout float metal){
 float3 faden=_Startmuster<1.5?float3(.20,.25,.42):_Startmuster<2.5?float3(.13,.24,.09):_Startmuster<3.5?float3(.42,.35,.24):float3(.33,.07,.07);
 float s=saturate(_Startmuster>2.5&&_Startmuster<3.5?dunkel:m*(1.-.6*dunkel))*fern;
 c=lerp(c,faden,s*.62);r=lerp(r,.62,s*.8);metal=lerp(metal,.05,s);
}
void Startstickerei(float3 p,inout float3 c,inout float r,inout float metal){
 float m,dunkel,fern;if(p.y<1.02||p.y>1.42||abs(p.x)>.24||!Startmuster(p,m,dunkel,fern))return;
 Startfaden(m,dunkel,fern,c,r,metal);
}
// Seidenbahn: ihre Körperkoordinaten springen von Netzpunkt zu Netzpunkt, die Stoffkoordinaten sind glatt (Bahn 18 x 25 cm).
void Startseide(float2 uv,inout float3 c,inout float r,inout float metal){
 float2 q=float2((uv.x-.5)*4.5,-uv.y*5.5);float m,dunkel,fern;
 if(Startfeld(q,max(length(ddx(q)),length(ddy(q))),m,dunkel,fern))Startfaden(m,dunkel,fern,c,r,metal);
}
void Startstoff(float3 p,inout float3 c,inout float r){
 float m,dunkel,fern;if(!Startmuster(p,m,dunkel,fern))return;
 float hell=dot(c,float3(.3,.5,.2));
 c=lerp(c,c*1.55+float3(.050,.036,.016)*(.35+hell),m*.62*fern);c*=1.-.45*dunkel*fern;r=saturate(r-.05*m*fern);
}
float ZStrich(float2 q,float2 a,float2 b,float w,float px){
 float2 d=b-a,e=q-a;float t=saturate(dot(e,d)/dot(d,d));float s=w*(.45+.55*sin(3.14159*saturate(.08+.84*t)));
 return 1.-smoothstep(s-px,s+px,length(e-t*d));
}
// Zeichen und Volksmerkmale. q: Mund = 0, Augenhöhe = 1, in beide Richtungen gleich lang; Augen bei |x| = .51.
void Gesichtszeichen(float3 p,inout float3 c,inout float r){
 if(_Zeichen.x+_Zeichen.y<.5||p.z<.045||p.y<_Zeichen.z-1.2*_Zeichen.w||p.y>_Zeichen.z+2.3*_Zeichen.w)return;
 float vorn=smoothstep(.048,.072,p.z);
 float2 q=float2(abs(p.x),p.y-_Zeichen.z)/_Zeichen.w;float seite=p.x;
 float px=clamp(length(fwidth(q))*.7,.004,.08);
 float rau=sin(q.x*61.+q.y*37.)*sin(q.y*83.-q.x*29.);
 int m=(int)(_Zeichen.y+.5);
 if(m==1){float d=length(float2(seite/_Zeichen.w,q.y)-float2(.43,.27));c=lerp(c,c*float3(.30,.20,.17),(1.-smoothstep(.016-px*.5,.024+px,d))*vorn);}
 else if(m==2){float2 d=(q-float2(.62,.52))/float2(.27,.20);c*=lerp(1.,float3(1.13,.80,.78),exp(-dot(d,d))*vorn);}
 else if(m==3){float2 d=(q-float2(0.,.66))/float2(.80,.24);float2 e=(q-float2(0.,1.66))/float2(.7,.26);c*=lerp(1.,float3(.84,.70,.60),saturate(exp(-dot(d,d))+.6*exp(-dot(e,e)))*vorn);}
 else if(m==5){
  // Helle, kantig verzweigte Adern von den Schläfen zu den Wangen
  float2 z=q*4.2+.35*float2(sin(q.y*9.),sin(q.x*11.));float a=abs(sin(z.x*1.7+2.1*floor(z.y)+z.y*.9)),b=abs(sin(z.y*1.9+1.3*floor(z.x*.8)));
  float ader=1.-smoothstep(.02,.07+px,min(a,b*1.2));ader*=smoothstep(.62,.86,q.x)*smoothstep(.1,.45,q.y);
  c=lerp(c,c*.55+float3(.115,.12,.125),ader*.62*vorn);r=lerp(r,.42,ader*.5*vorn);
 }else if(m==6){float2 d=(q-float2(.51,1.01))/float2(.30,.17);c*=lerp(1.,float3(.30,.27,.27),.86*exp(-dot(d,d)*1.1)*(.9+.1*rau)*vorn);}
 else if(m==7){
  float2 o=float2(0.,1.62);float z=ZStrich(q,o-float2(0.,.20),o+float2(0.,.20),.017,px);z=max(z,ZStrich(q,o+float2(0.,.02),o+float2(.13,.19),.015,px));z=max(z,ZStrich(q,o-float2(0.,.09),o+float2(.09,-.20),.013,px));
  c=lerp(c,c*float3(.42,.33,.30),z*.8*vorn);r=lerp(r,.55,z*vorn);
 }else if(m==9){
  // Blattrippe von der Schläfe zur Wange mit kurzen Seitenadern
  float2 a=float2(.98,1.18),b=float2(.60,.42),d=b-a;float t=saturate(dot(q-a,d)/dot(d,d));float2 n=normalize(float2(-d.y,d.x));
  float quer=dot(q-a-d*t,n)-.05*sin(t*3.14);float rippe=1.-smoothstep(.007,.012+px,abs(quer)),neben=1.-smoothstep(.10,.18+px*3.,abs(frac(t*7.-abs(quer)*4.)-.5)*2.);
  neben*=1.-smoothstep(.10*sin(t*3.14)+.01,.13*sin(t*3.14)+.02,abs(quer));
  c=lerp(c,c*float3(.55,.74,.58)+float3(0.,.018,.008),max(rippe,neben*.7)*.75*vorn*step(.001,t)*step(t,.999));
 }else if(m==10){
  float2 g=q*13.,z=floor(g);float f=0.;
  [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){float2 k=z+float2(x,y);float a=frac(sin(dot(k,float2(127.1,311.7)))*43758.5453),b=frac(a*157.31),h=frac(a*71.7);f=max(f,step(.58,h)*(1.-smoothstep(.05+.08*b,.12+.08*b+px*6.,length(g-k-float2(a,b)))));}
  float2 d=(q-float2(.62,.72))/float2(.36,.30);f*=smoothstep(.35,.75,exp(-dot(d,d)));c=lerp(c,float3(.86,.78,.56),f*.72*vorn);r=lerp(r,.34,f*vorn);
 }else if(m==11){float2 d=(q-float2(.68,.70))/float2(.26,.16),e=q/float2(.09,1.)-float2(0.,.75);float s=saturate(exp(-dot(d,d))+.5*exp(-dot(e,e)*2.))*vorn;c=lerp(c,c*float3(.96,1.06,1.20)+float3(.012,.02,.034),s*.8);r=lerp(r,r*.72,s);}
 int k=(int)(_Zeichen.x+.5);float z=0.;
 if(k==1){float b=.155+.018*rau;z=(1.-smoothstep(b-.03,b+.03,abs(q.y-1.-.10*q.x)))*(1.-smoothstep(.84,.98+.05*rau,q.x));}
 else if(k==2){for(int i=0;i<3;i++){float2 o=float2(.03,-.115)*i;z=max(z,ZStrich(q,float2(.50,.60)+o,float2(.93,.76)+o,.026,px));}}
 else if(k==3){z=max(ZStrich(q,float2(0.,-.19),float2(0.,-.56),.022,px),ZStrich(q,float2(.13,-.21),float2(.115,-.52),.018,px));}
 else if(k==4){float2 o=q-float2(0.,1.62);z=(1.-smoothstep(.125-px,.125+px,length(o)))*smoothstep(.108-px,.108+px,length(o-float2(0.,.052)));z=max(z,1.-smoothstep(.022-px,.022+px,length(o-float2(0.,.045))));}
 else if(k==5){for(int i=0;i<2;i++)z=max(z,1.-smoothstep(.015-px*.5,.015+px,abs(q.y-(.66-.13*i)-.034*sin(q.x*34.+i*1.6))*.75));z*=smoothstep(.36,.42,q.x)*(1.-smoothstep(.86,.96,q.x));}
 else if(k==6){for(int i=0;i<6;i++){float t=i/5.;float2 o=float2(.30+.60*t,.72-.10*sin(t*3.14)+.14*t);z=max(z,1.-smoothstep(.024-px,.024+px,length(q-o)));}}
 z*=vorn*_Zeichenton.a*(.90+.10*rau);
 c=lerp(c,_Zeichenton.rgb*(.8+.4*saturate(dot(c,2.))),z);r=lerp(r,.66,z);
}
void Eigenton(float3 p,inout float3 c,inout float r){
 c*=lerp(1.,_Hautton.rgb,_Hautton.a);Narbe(p,c,r);Gesichtszeichen(p,c,r);
 if(_Sprossen<.01)return;
 float wo=max(smoothstep(1.575,1.60,p.y)*(1.-smoothstep(1.695,1.72,p.y))*smoothstep(.03,.09,p.z),
              .6*smoothstep(1.36,1.42,p.y)*(1.-smoothstep(1.47,1.50,p.y))*smoothstep(.10,.16,abs(p.x)));
 // Um den Kopf herum abgewickelt, sonst ziehen sich die Punkte an der Schläfe zu Strichen.
 float2 q=(p.y>1.54?float2(atan2(p.x,p.z+.015)*.088,p.y):p.xy+float2(.31,-.27)*p.z)*330.,z=floor(q);float f=0.;
 [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){
  float2 k=z+float2(x,y);float a=frac(sin(dot(k,float2(127.1,311.7)))*43758.5453),b=frac(a*157.31),g=frac(a*71.7);
  f=max(f,step(.62,g)*(1.-smoothstep(.12+.22*b,.30+.26*b,length(q-k-float2(a,b)))));
 }
 c*=lerp(1.,float3(.70,.53,.43),f*wo*saturate(_Sprossen)*(1.-smoothstep(.0012,.0032,max(length(ddx(p)),length(ddy(p))))));
}
// Altersfalten in Bindehaltung: Stirn, Zornesfalte, Augenwinkel, Tränensack, Nase zum Mund, Mundwinkel. Wert = Tiefe 0..1.
float AFurche(float2 q,float2 a,float2 b,float breit,float bogen){
 float2 d=b-a;float t=saturate(dot(q-a,d)/dot(d,d));float2 n=normalize(float2(d.y,-d.x));
 float w=length(q-a-t*d-n*bogen*4.*t*(1.-t));return exp(-w*w/(breit*breit))*smoothstep(0.,.18,t)*(1.-smoothstep(.72,1.,t));
}
float _Haarschnitt;         // 0 voll, 1 Geheimratsecken, 2 Haarkranz, 3 kahl; Bindehaltung, nur Kopfhaar der Männer
void Haarschnitt(float3 p){
 if(_Haarschnitt<.5||p.y<1.735)return;
 float ax=abs(p.x),streu=.010*(frac(sin(dot(floor(p.xz*620.),float2(12.99,78.23)))*43758.5)-.5);
 if(_Haarschnitt>2.5)clip(-1.);
 if(_Haarschnitt>1.5)clip(1.776-.022*smoothstep(.02,-.05,p.z)-.10*smoothstep(.015,.06,p.z)*(1.-smoothstep(.07,.082,ax))+streu*.8-p.y);
 else clip(.066+.044*(1.-smoothstep(.014,.050,ax))+.05*smoothstep(.050,.088,ax)+.007*sin(p.x*140.+p.y*90.)+.005*sin(p.y*260.-p.z*170.)+streu*3.4-p.z);
}
// Die Hautkarte der Männer hat braune Stoppeln unter dem Haar. Wo eigene Haare gewählt sind, nehmen sie deren Farbe an;
// auf kahlen Stellen bleibt nur glatte Haut.
float _Stoppeln;
void Kopfhaut(float3 p,float hell,float3 glatt,float3 haar,inout float3 c){
 if(_Stoppeln<.5||p.y<1.70)return;
 float ax=abs(p.x),kopf=max(smoothstep(1.744,1.760,p.y),smoothstep(1.700,1.725,p.y)*max(smoothstep(.050,.062,ax)*(1.-smoothstep(.055,.085,p.z)),1.-smoothstep(-.02,.0,p.z)));
 float dunkel=kopf*saturate((.082-hell)/.040),kahl=0.;
 if(_Haarschnitt>2.5)kahl=1.;
 else if(_Haarschnitt>1.5)kahl=smoothstep(1.762,1.790,p.y+.022*smoothstep(.02,-.05,p.z)+.10*smoothstep(.015,.06,p.z)*(1.-smoothstep(.07,.082,ax)));
 else if(_Haarschnitt>.5)kahl=smoothstep(.050,.100,p.z-.044*(1.-smoothstep(.014,.050,ax))-.05*smoothstep(.050,.088,ax));
 c=lerp(c,glatt,saturate(dunkel*1.4));c=lerp(c,haar*.55+glatt*.18,dunkel*.75*(1.-kahl));
}
// Bartansatz: Unter und knapp über dem Bart scheint die Haarfarbe durch, damit er nicht wie aufgeklebt endet.
float _Bartansatz;
void Bartansatz(float3 p,float3 haar,inout float3 c){
 if(_Bartansatz<.01||p.y>1.69||p.y<1.52)return;
 float ax=abs(p.x),korn=frac(sin(dot(floor(float2(atan2(p.x,p.z+.015)*.088,p.y)*1100.),float2(12.99,78.23)))*43758.5);
 float fern=smoothstep(.0004,.0014,max(length(ddx(p)),length(ddy(p))));korn=lerp(korn,.5,fern);
 float kante=1.604+.62*max(0.,.100-p.z);
 float wange=(1.-smoothstep(-.012,.013,p.y-kante+.010*(korn-.5)))*smoothstep(.000,.022,p.z)*smoothstep(1.535,1.565,p.y);
 float2 lippe=float2(p.x,p.y-1.6255)/float2(.027,.0085);float ober=exp(-dot(float2(ax/.027,(p.y-1.6405)/.0055),float2(ax/.027,(p.y-1.6405)/.0055)))*smoothstep(.07,.10,p.z);
 float w=saturate(max(wange,.8*ober))*(1.-exp(-dot(lippe,lippe))*smoothstep(.07,.10,p.z));
 c=lerp(c,c*.45+haar*.42,w*_Bartansatz*(.42+.36*korn));
}
float Altersfalten(float3 p){
 float vorn=smoothstep(.055,.10,p.z),ax=abs(p.x);float2 q=float2(ax,p.y);
 float y=p.y+.0016*sin(p.x*95.+.8)+.0009*sin(p.x*210.);
 float stirn=pow(.5+.5*cos((y-1.7430)*6.28318/.0112),7.)*smoothstep(1.733,1.741,y)*(1.-smoothstep(1.772,1.782,y))*(1.-smoothstep(.030,.052,ax));
 float h=.75*stirn+.7*AFurche(q,float2(.0075,1.7050),float2(.0095,1.7290),.0014,.0008);
 float2 e=q-float2(.0535,1.6965);float l=length(e),w=atan2(e.y,e.x);
 h+=.8*pow(.5+.5*cos(w*8.6+.5),5.)*smoothstep(.002,.006,l)*(1.-smoothstep(.013,.022,l))*step(abs(w),1.15);
 h+=.65*AFurche(q,float2(.0190,1.6835),float2(.0520,1.6865),.0017,.0062);
 h+=.95*AFurche(q,float2(.0205,1.6600),float2(.0430,1.6200),.0024,-.0035);
 h+=.6*AFurche(q,float2(.0370,1.6190),float2(.0400,1.5960),.0018,.0010);
 return saturate(h)*lerp(vorn,1.,smoothstep(.045,.055,ax)*step(.02,p.z));
}
void Altern(float3 p,float3 welt,inout float3 N,inout float3 c,inout float r){
 if(_Alter<.01||p.y<1.56)return;
 float fein=1.-smoothstep(.0007,.0030,max(length(ddx(p)),length(ddy(p))));
 float h=Altersfalten(p)*_Alter;
 // Neigung aus der Tiefe, gleiche Rechnung wie bei den übrigen Reliefs: Ableitung im Bild.
 float3 dx=ddx(welt),dy=ddy(welt),r1=cross(dy,N),r2=cross(N,dx);float det=dot(dx,r1);float t=-.00125*h;
 float3 g=sign(det)*(ddx(t)*r1+ddy(t)*r2);N=normalize(lerp(N,normalize(abs(det)*N-g+N*1e-12),fein));
 c*=1.-.42*h*(.35+.65*fein);c=lerp(c,c*float3(1.03,.93,.90),.30*h);
 // Flecken und mattere, ungleichmäßigere Haut
 float3 fq=p*74.-.5,fz=floor(fq);float f2=0.;
 [unroll]for(int fi=0;fi<8;fi++){float3 k=fz+float3(fi&1,(fi>>1)&1,fi>>2);float a=frac(sin(dot(k,float3(127.1,311.7,74.7)))*43758.5453),b=frac(a*157.31),g=frac(a*71.7),d=frac(a*39.1);
  f2=max(f2,step(.70,g)*(1.-smoothstep(.06+.14*d,.16+.24*d,length(fq-k-(float3(a,b,d)-.5)*.5))));}
 c*=1.-.20*_Alter*f2;c=lerp(c,dot(c,float3(.35,.45,.2)).xxx*float3(1.18,.96,.84),.16*_Alter);r=saturate(r+.05*_Alter);
}
void Augenton(inout float3 c,inout float3 emit){
 float hoch=max(c.r,max(c.g,c.b)),tief=min(c.r,min(c.g,c.b));
 float iris=smoothstep(.12,.42,(hoch-tief)/max(.004,hoch))*_Augenton.a;
 c=lerp(c,dot(c,float3(.35,.45,.2))*_Augenton.rgb*2.2,iris);
}
#endif
