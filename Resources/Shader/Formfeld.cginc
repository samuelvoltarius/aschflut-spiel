#ifndef ASCH_FORMFELD
#define ASCH_FORMFELD
// Eigene Körper- und Gesichtsform (Atelier/Formfeld.cs). Bewegung, Kleidung und Haar rechnen an der Grundfigur;
// erst beim Zeichnen wandert jeder Punkt durch dasselbe stetige Feld. Deshalb kann nichts auseinanderreißen.
// Mehrere Figuren zugleich: Jede geformte Figur hat einen Platz im gemeinsamen Puffer, ihre Stoffe kennen nur die Nummer.
// _Form 0 = aus (alle Grundfiguren), sonst Platz+1. Waffen und Werkzeug schiebt Formfeld.cs starr mit.
// Aufbau eines Platzes muss zu Formfeld.cs (Lade) passen.
#define FORM_TEILE 19
#define FORM_GESICHT 32
#define FORM_PLATZ 240
#define FORM_A 57
#define FORM_B 76
#define FORM_G 95
#define FORM_RAUM 223
#define FORM_WELT 226
#define FORM_KOPF 229
#define FORM_KOPFINV 232
#define FORM_OHR 235
#define FORM_OHR2 236
#define FORM_BODEN 237
#define FORM_ZAHL 238
float _Form;
int _FormGn; // Gruppe im Formfeld, ungesetzt 0 wie bisher; gesetzt wird sie erst mit dem Stand von dorfleute
StructuredBuffer<float4> _FormDaten;
float3 FormMal(uint i,float4 p){return float3(dot(_FormDaten[i],p),dot(_FormDaten[i+1],p),dot(_FormDaten[i+2],p));}
// n = Zahl der Gesichtspunkte (Haare rechnen nur die großen), auge: Augäpfel folgen den Lidern nicht.
void FormGesicht(uint o,inout float3 p,inout float3 n,int zahl,bool ohr,bool auge){
 float3 q=FormMal(o+FORM_KOPFINV,float4(p,1));
 float nah=1.-smoothstep(.20,.27,length(q-float3(0,.02,.03)));
 if(nah<=0.)return;
 float3 m=FormMal(o+FORM_KOPFINV,float4(n,0));
 float s=q.x<0.?-1.:1.;q.x*=s;m.x*=s;
 float3 weg=0,dn=0;float mitte=saturate(q.x*166.);
 [loop]for(int i=0;i<zahl;i++){
  uint k=o+FORM_G+i*4;float4 c=_FormDaten[k];
  if(auge&&c.w>.5)continue;
  float4 r=_FormDaten[k+1];float3 d=q-c.xyz,e=d*r.xyz;
  float g=exp(-dot(e,e));
  if(g<.0006)continue;
  float4 v=_FormDaten[k+2],a=_FormDaten[k+3];
  float3 t=v.xyz+a.xyz*d;t.y+=v.w*d.x;t.x-=a.w*d.y;
  t.x*=mitte;
  weg+=g*t;
  float mt=dot(m,t);
  dn+=-2.*g*mt*e*r.xyz+g*(a.xyz*m+float3(v.w*m.y,-a.w*m.x,0));
 }
 // Spitzes Ohr: alles über der Ohrmitte wird stetig nach oben gezogen und läuft schmal zu.
 float4 ohrA=_FormDaten[o+FORM_OHR],ohrB=_FormDaten[o+FORM_OHR2];
 if(ohr&&abs(ohrA.w)>.0001){
  float h=saturate((q.y-ohrA.y)/ohrB.x)*smoothstep(ohrA.x-.007,ohrA.x+.004,q.x)*(1.-smoothstep(ohrB.y,ohrB.y+.02,abs(q.z-ohrA.z)));
  float k=h*h;
  weg.y+=k*ohrA.w;weg.z+=-k*ohrA.w*ohrB.w-(q.z-ohrA.z)*k*saturate(ohrA.w*26.)*.66;weg.x+=k*ohrA.w*ohrB.z;
 }
 q+=weg*nah;m-=dn*nah;
 q.x*=s;m.x*=s;
 p=FormMal(o+FORM_KOPF,float4(q,1));n=FormMal(o+FORM_KOPF,float4(m,0));
}
void FormKoerper(uint o,inout float3 p,inout float3 n,int teile){
 float4 x=0,y=0,z=0;float w=0;
 [loop]for(int i=0;i<teile;i++){
  float4 A=_FormDaten[o+FORM_A+i],B=_FormDaten[o+FORM_B+i];
  float3 a=A.xyz,ab=B.xyz-a,d=p-a;
  float t=saturate(dot(d,ab)*B.w);d-=ab*t;
  float k=A.w/(dot(d,d)+.00002);k=k*k*k;
  x+=k*_FormDaten[o+i*3];y+=k*_FormDaten[o+i*3+1];z+=k*_FormDaten[o+i*3+2];w+=k;
 }
 x/=w;y/=w;z/=w;
 float4 q=float4(p,1);
 float3 r=float3(dot(x,q),dot(y,q),dot(z,q));
 float4 boden=_FormDaten[o+FORM_BODEN];
 // Knapp über dem Boden bleibt der Boden der Boden (Säume, Sohlen).
 r.y=lerp(r.y,p.y,boden.x*(1.-smoothstep(0.,.05,p.y-boden.y)));
 n=dot(n,n)<1e-12?n:normalize(n.x*cross(y.xyz,z.xyz)+n.y*cross(z.xyz,x.xyz)+n.z*cross(x.xyz,y.xyz));
 p=r;
}
// art: 0 alle Gesichtspunkte, 1 nur die großen (Haar). Ferne Figuren haben die Zahl 0 und sparen das Gesicht ganz.
void Formfeld(inout float3 P,inout float3 N,int art,bool ohr,bool auge,int teile){
 if(_Form<.5)return;
 uint o=(uint)(_Form-.5)*FORM_PLATZ;float4 z=_FormDaten[o+FORM_ZAHL];
 float3 p=FormMal(o+FORM_RAUM,float4(P,1)),n=FormMal(o+FORM_RAUM,float4(N,0));
 if(z.x>.5)FormGesicht(o,p,n,(int)(art==0?z.x:z.y),ohr,auge);
 FormKoerper(o,p,n,teile);
 P=FormMal(o+FORM_WELT,float4(p,1));
 n=FormMal(o+FORM_WELT,float4(n,0));N=n*rsqrt(max(1e-12,dot(n,n)));
}
void Formfeld(inout float3 P,inout float3 N){Formfeld(P,N,0,true,false,FORM_TEILE);}
#endif
