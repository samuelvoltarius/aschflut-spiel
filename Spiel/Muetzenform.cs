using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// O63: Formen der sechzehn Arbeitsmützen. Jede Mütze wächst aus dem gemessenen Kopf samt Haar (Kopftafel) nach außen,
// hat Tuchstärke mit umgeschlagenem Rand, Falten, Nähte und eine schiefe Randlinie: vorn hoch, im Nacken tief.
// Raum: Ursprung Stirnmitte in Schädelachse, +Y oben, +Z Nase, Meter.
internal sealed class Muetzenform {
 public const int STOFF=0,BESATZ=1,METALL=2;
 // Gewebe für Jagdmetall.shader (_Stueck 2).
 const int LEINEN=1,STRICK=2,FILZ=3,STROH=4,LEDER=5;
 const int RUND=132,HOCH=40;
 public static readonly string[] Namen={"Muellerhaube","Backbarett","Strohhut","Schmiedekappe","Kraeuterhut","Suedwester","Strickmuetze","Filzbarett","Samtbarett","Schreiberkappe","Wirtskappe","Kochhaube","Eisenhut","Gelehrtenkappe","Imkerhut","Gerberhaube"};

 // ------------------------------------------------------------ Kopf
 // Größter Abstand der Haut und des Haars von der Achse, je Höhe und 15 Grad, geglättet als Strahl aus der Kopfmitte.
 static readonly V Mitte=new V(0,.022f,-.012f);
 const int KW=48,KH=33;const float KU=-.9f;
 static readonly float[][] strahl=new float[3][];
 static float[] Strahl(int kopf){
  int n=Clamp(kopf-3,0,2);if(strahl[n]!=null)return strahl[n];
  var tab=Kopftafel.Werte[n];int zeilen=tab.Length;float oben=Kopftafel.Oben[n];
  float Wand(float th,float y){
   if(y>oben)return 0;float a=Repeat(th/(2*PI),1)*24,h=(y-Kopftafel.Y0)/Kopftafel.DY-.5f;int i=(int)a,j=Clamp(FloorToInt(h),0,zeilen-2);float u=a-i,t=Clamp01(h-j);
   float W(int z)=>Lerp(tab[z][i%24],tab[z][(i+1)%24],u)*1e-4f;return Lerp(W(j),W(j+1),t);
  }
  var r=new float[KW*KH];
  for(int j=0;j<KH;j++)for(int i=0;i<KW;i++){
   float th=2*PI*i/KW,ph=Lerp(KU,PI/2,j/(KH-1f));float best=.05f;
   for(float t=.05f;t<.21f;t+=.001f){var p=Mitte+Richtung(th,ph)*t;float q=new Vector2(p.x,p.z).magnitude;if(p.y<=oben&&q<=Wand(Atan2(p.x,p.z),p.y))best=t;}
   r[j*KW+i]=best;
  }
  // Hülle: erst örtliches Größtmaß, dann weich. So bleibt die Fläche außen und trotzdem ruhig.
  var g=new float[r.Length];
  float An(float[] f,int i,int j)=>f[Clamp(j,0,KH-1)*KW+(i%KW+KW)%KW];
  for(int j=0;j<KH;j++)for(int i=0;i<KW;i++){float m=0;for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++)m=Max(m,An(r,i+a,j+b));g[j*KW+i]=m;}
  for(int mal=0;mal<4;mal++){var z=(float[])g.Clone();for(int j=0;j<KH;j++)for(int i=0;i<KW;i++)g[j*KW+i]=.4f*z[j*KW+i]+.15f*(An(z,i-1,j)+An(z,i+1,j)+An(z,i,j-1)+An(z,i,j+1));}
  // Am Scheitel laufen alle Winkel zusammen.
  float s=0;for(int i=0;i<KW;i++)s=Max(s,g[(KH-1)*KW+i]);for(int i=0;i<KW;i++)g[(KH-1)*KW+i]=s;
  return strahl[n]=g;
 }
 // Auch die Hüte der Dorfleute sitzen auf dieser Hülle (Hutsitz.cs).
 internal static V Kopfmitte=>Mitte;
 internal static float Huelle(int kopf,float th,float ph)=>Weit(Strahl(kopf),th,ph);
 static V Richtung(float th,float ph)=>new V(Sin(th)*Cos(ph),Sin(ph),Cos(th)*Cos(ph));
 static float Weit(float[] g,float th,float ph){
  float a=Repeat(th/(2*PI),1)*KW,b=Clamp01((ph-KU)/(PI/2-KU))*(KH-1);int i=(int)a%KW,j=Min((int)b,KH-2);float u=a-(int)a,t=b-j;int i1=(i+1)%KW;
  return Lerp(Lerp(g[j*KW+i],g[j*KW+i1],u),Lerp(g[(j+1)*KW+i],g[(j+1)*KW+i1],u),t);
 }

 // ------------------------------------------------------------ Hilfen
 static float S(float a,float b,float x){x=Clamp01((x-a)/(b-a));return x*x*(3-2*x);}
 static float Glocke(float x,float breit)=>Exp(-x*x/(breit*breit));
 static float Bogen(float a,float b)=>DeltaAngle(a*Rad2Deg,b*Rad2Deg)*Deg2Rad;
 static float Rausch(float x,float y)=>PerlinNoise(x+37.3f,y+11.7f)*2-1;
 // Rauschen, das um den Kopf ohne Naht schließt.
 static float Um(float th,float fein,float hoch,float saat)=>Rausch(Sin(th)*fein+saat,Cos(th)*fein+hoch);
 // Ungleich breite Stehfalten: schmale Kerben zwischen weichen Rücken.
 static float Falten(float th,int zahl,float saat){float x=th*zahl+1.7f*Sin(2*th+saat)+1.1f*Sin(5*th+2.3f*saat);float s=Abs(Sin(x*.5f));return Pow(s,.55f)-.62f;}

 public sealed class Netz {
  public readonly List<V> p=new List<V>(),n=new List<V>();public readonly List<Vector4> uv=new List<Vector4>();public readonly List<int> t=new List<int>();
 }
 public readonly Netz[] teile={new Netz(),new Netz(),new Netz()};
 // Gitter mit offener Naht hinten; Normalen aus den Flächen, Schatten aus der Wölbung.
 static void Gitter(Netz z,int nu,int nv,Func<int,int,V> f,int gewebe,bool rund,float mass=1,float dunkel=1,V? innen=null){
  int b=z.p.Count,s=nu+1;var p=new V[s*(nv+1)];
  for(int j=0;j<=nv;j++)for(int i=0;i<=nu;i++)p[j*s+i]=f(rund&&i==nu?0:i,j);
  // Webmaße in Metern: entlang der Reihe von der Mitte vorn aus, quer dazu die Länge der mittleren Bahn.
  var lang=new float[nv+1];for(int j=1;j<=nv;j++)lang[j]=lang[j-1]+V.Distance(p[j*s+nu/2],p[(j-1)*s+nu/2]);
  var n=new V[p.Length];var tri=new List<int>(nu*nv*6);
  void D(int i,int j,int k){var q=V.Cross(p[j]-p[i],p[k]-p[i]);if(q.sqrMagnitude<1e-20f)return;n[i]+=q;n[j]+=q;n[k]+=q;tri.Add(i);tri.Add(j);tri.Add(k);}
  for(int j=0;j<nv;j++)for(int i=0;i<nu;i++){int a=j*s+i;D(a,a+s,a+1);D(a+1,a+s,a+s+1);}
  if(rund)for(int j=0;j<=nv;j++){var q=n[j*s]+n[j*s+nu];n[j*s]=n[j*s+nu]=q;}
  for(int j=0;j<=nv;j++){bool punkt=true;for(int i=1;i<=nu;i++)if((p[j*s+i]-p[j*s]).sqrMagnitude>1e-10f){punkt=false;break;}if(!punkt)continue;var q=V.zero;for(int i=0;i<nu;i++)q+=n[j*s+i];for(int i=0;i<=nu;i++)n[j*s+i]=q;}
  float seite=0;var mitte=innen??Mitte;for(int i=0;i<p.Length;i++)seite+=V.Dot(n[i],p[i]-mitte);bool um=seite<0;
  // Vector3.normalized liefert unter 1e-5 Null; die Flächen hier sind kleiner.
  for(int i=0;i<n.Length;i++){var q=n[i]*(um?-1e7f:1e7f);n[i]=q.sqrMagnitude>1e-6f?q.normalized:(p[i]-mitte).normalized;}
  var ao=new float[p.Length];
  for(int j=0;j<=nv;j++)for(int i=0;i<=nu;i++){
   int a=j*s+i;int l=i>0?a-1:rund?a+nu-1:a,r=i<nu?a+1:rund?a-nu+1:a,o=j>0?a-s:a,u=j<nv?a+s:a;
   var m=.25f*(p[l]+p[r]+p[o]+p[u])-p[a];float weit=.25f*(V.Distance(p[l],p[r])+V.Distance(p[o],p[u]))+1e-5f;
   ao[a]=Clamp(1-1.9f*V.Dot(m,n[a])/weit,.42f,1.14f);
  }
  for(int j=0;j<=nv;j++){float weg=0;var zeile=new float[nu+1];for(int i=1;i<=nu;i++){weg+=V.Distance(p[j*s+i],p[j*s+i-1]);zeile[i]=weg;}
   for(int i=0;i<=nu;i++){int a=j*s+i;z.p.Add(p[a]);z.n.Add(n[a]);z.uv.Add(new Vector4((zeile[i]-.5f*weg)*mass,lang[j]*mass,gewebe,Clamp(ao[a]*dunkel,.3f,1.2f)));}}
  for(int i=0;i<tri.Count;i+=3){z.t.Add(b+tri[i]);z.t.Add(b+(um?tri[i+2]:tri[i+1]));z.t.Add(b+(um?tri[i+1]:tri[i+2]));}
 }
 // Kordel, Naht oder Steg entlang eines Wegs.
 static void Schnur(Netz z,V[] w,float dick,int gewebe,bool ring,int ecken=6,bool gedreht=false){
  int n=w.Length;
  Gitter(z,ring?n:n-1,ecken,(i,j)=>{
   i%=n;var vor=w[ring?(i+1)%n:Min(n-1,i+1)]-w[ring?(i+n-1)%n:Max(0,i-1)];vor.Normalize();var hoch=(w[i]-Mitte).normalized;var quer=V.Cross(vor,hoch).normalized;hoch=V.Cross(quer,vor);
   float a=2*PI*j/ecken,d=dick*(gedreht?1+.22f*Sin(i*1.9f+a*2):1);if(!ring)d*=Sqrt(Clamp01(Min(i,n-1-i)/2f+.05f));
   return w[i]+d*(Cos(a)*hoch+Sin(a)*quer);
  },gewebe,ring,1,1,w[0]);
 }
 static void Knopf(Netz z,V ort,V aus,float r,float dick,int gewebe){
  aus.Normalize();var x=V.Cross(Abs(aus.y)<.9f?V.up:V.right,aus).normalized;var y=V.Cross(aus,x);
  Gitter(z,14,7,(i,j)=>{float a=2*PI*i/14,b=PI*.5f*j/7;return ort+r*Cos(b)*(Cos(a)*x+Sin(a)*y)+aus*(dick*Sin(b)-.001f);},gewebe,true,1,1,ort-aus*.01f);
 }

 // ------------------------------------------------------------ Bau
 // form: v 0 am Rand, 1 am Scheitel. Der Aufschlag zählt ab der Kopfhülle; negative Werte werden auf die Luft begrenzt.
 delegate V Form(float th,float v);
 public Muetzenform(int art,int kopf){
  var g=Strahl(kopf);var stoff=teile[STOFF];var besatz=teile[BESATZ];var metall=teile[METALL];
  const float LUFT=.0032f;float saat=art*1.37f+kopf*.41f;
  // Randlinie: über der Stirn knapp unter dem Haaransatz, über den Ohren, im Nacken tiefer. Von Hand aufgesetzt, also schief.
  float tief=art==3?.004f:art==6?-.030f:art==1||art==9?-.012f:-.020f;
  float schief=(art%2==0?1:-1)*.006f;
  float RandY(float th){float h=.5f-.5f*Cos(th);return Lerp(.004f,tief,S(.12f,.85f,h))+schief*Sin(th)+.0016f*Um(th,1.6f,0,saat);}
  float RandPhi(float th){float ph=-.1f;for(int k=0;k<6;k++){float r=Weit(g,th,ph)+LUFT;ph=Asin(Clamp((RandY(th)-Mitte.y)/r,-.75f,.9f));}return ph;}
  var rand=new float[RUND];for(int i=0;i<RUND;i++)rand[i]=RandPhi(Winkel(i));
  float Winkel(int i)=>2*PI*i/RUND-PI;
  float Phi(float th,float v){float a=Repeat((th+PI)/(2*PI),1)*RUND;int i=(int)a%RUND;return Lerp(Lerp(rand[i],rand[(i+1)%RUND],a-(int)a),PI/2,v);}
  V Haut(float th,float v,float auf){float ph=Phi(th,v);return Mitte+Richtung(th,ph)*(Weit(g,th,ph)+Max(LUFT,LUFT+auf));}

  Form form;int gewebe;float dicke;
  switch(art){
   case 0: // Müller: weite Leinenhaube, über dem Zugband gekräuselt, nach hinten links zusammengesunken
    gewebe=LEINEN;dicke=.0016f;
    form=(th,v)=>{
     float band=Glocke(v-.13f,.035f),ueber=S(.13f,.34f,v);
     float bausch=.021f*ueber*(1-.55f*S(.62f,1,v))*(1+.35f*Um(th,1.1f,v*2,saat));
     float kraus=Falten(th,27,saat)*.0048f*(ueber*Exp(-4.2f*Max(0,v-.2f))+.55f*(1-S(.05f,.13f,v)));
     float knick=-.010f*Glocke(Bogen(th,2.5f)*.5f+(v-.66f)*1.3f,.10f)*S(.35f,.6f,v)-.007f*Glocke(Bogen(th,-1.1f)*.45f-(v-.72f),.08f)*S(.4f,.6f,v);
     var p=Haut(th,v,.002f+bausch+kraus+knick+.004f*(1-S(0,.1f,v))-.001f*band);
     float sack=S(.3f,.95f,v);return p+new V(-.010f,-.004f,-.020f)*sack;};break;
   case 1: // Bäcker: steifer Bund, darüber ein flacher, in Falten gelegter Teller
    gewebe=LEINEN;dicke=.0018f;
    form=(th,v)=>{
     float ueber=S(.24f,.36f,v),flach=S(.45f,1,v);
     float teller=.029f*ueber*(1-flach)+.007f*flach;
     float falte=Falten(th,19,saat)*.0052f*ueber*(1-S(.86f,1,v));
     var p=Haut(th,v,.0015f+teller+falte+.006f*Sin(th-.6f)*ueber*(1-flach)+.003f*Um(th,1.4f,v*3,saat)*ueber);
     p.y-=.013f*ueber*Max(0,Sin(th))*(1-flach);return p;};break;
   case 2: // Feld: Strohhut mit flachem Kopf und welliger Krempe
    gewebe=STROH;dicke=.0030f;
    form=(th,v)=>{float flach=S(.62f,.95f,v);
     return Haut(th,v,.004f+.010f*S(.35f,.68f,v)*(1-flach)-.0f+.0022f*Um(th,1.7f,v*3,saat)+.0003f*Um(th,2.3f,v*41,saat));};break;
   case 3: // Schmied: enge Lederkappe aus sechs Bahnen
    gewebe=LEDER;dicke=.0024f;
    form=(th,v)=>{float naht=Abs(Repeat(th/(PI/3)+.5f,1)-.5f)*(PI/3)*Cos(Min(1.45f,Phi(th,v)));
     float w=.0024f*S(0,.05f,naht)-.0016f*Glocke(naht,.012f)+.0012f*Glocke(naht-.028f,.012f);
     
     // Weich gewordenes Leder: Knitter über dem Rand, eingesunkener Scheitel, nach hinten gerutscht.
     float knitter=.0042f*Um(th,3.4f,v*5,saat)*S(.12f,.3f,v)-.0050f*Glocke(v-.33f-.05f*Sin(2*th+saat),.035f)-.0038f*Glocke(v-.50f-.06f*Sin(3*th),.03f);
     var p=Haut(th,v,.0050f+w+knitter+.007f*S(.2f,.45f,v)*(1-S(.6f,.95f,v)));p.z-=.007f*S(.4f,1,v);p.y+=.004f*S(.3f,.6f,v)*(1-S(.7f,1,v))*(1+Um(th,1.6f,5,saat));return p;};break;
   case 4: // Heiler: weicher Filzhut mit umgesunkener Spitze
    gewebe=FILZ;dicke=.0032f;
    form=(th,v)=>{float hoch=S(.45f,1,v);var p=Haut(th,v,.003f+.0028f*Um(th,1.5f,v*3,saat)-.0045f*Glocke(v-.62f+.05f*Sin(2*th+1),.05f));
     p.y+=.030f*hoch*hoch;p.x=Lerp(p.x,p.x*.62f,hoch*(1-hoch)*1.6f)-.024f*hoch*hoch;p.z=Lerp(p.z,p.z*.62f-.004f,hoch*(1-hoch)*1.6f)-.034f*hoch*hoch;
     p.y-=.020f*S(.80f,1,v);return p;};break;
   case 5: // Fischer: geöltes Tuch in sechs Bahnen, langer Nackenschutz
    gewebe=LEDER;dicke=.0018f;
    form=(th,v)=>{float naht=Abs(Repeat(th/(PI/3),1)-.5f)*(PI/3)*Cos(Min(1.45f,Phi(th,v)));
     return Haut(th,v,.0035f+.0052f*S(0,.30f,naht)*S(.1f,.4f,v)-.0016f*Glocke(naht,.010f)+.0026f*Um(th,1.9f,v*4,saat)-.0040f*Glocke(v-.42f-.06f*Sin(3*th),.045f));};break;
   case 6: // Bau: gestrickte Mütze, oben lose nach hinten gefallen
    gewebe=STRICK;dicke=.0034f;
    form=(th,v)=>{float lose=S(.42f,.85f,v);
     var p=Haut(th,v,.0025f+.013f*lose+.0030f*Um(th,1.6f,v*3,saat)*S(.2f,.5f,v)+Falten(th,9,saat)*.0055f*S(.62f,.95f,v)-.0085f*Glocke(v-.60f-.07f*Cos(th),.05f)*(.6f-.4f*Cos(th)));
     return p+new V(.006f,.016f*S(.75f,1,v),-.026f)*lose;};break;
   case 7: // Tischler: großes Filzbarett, nach rechts gezogen
    gewebe=FILZ;dicke=.0030f;
    form=(th,v)=>{float weit=S(.10f,.42f,v)*(1-S(.55f,1,v)),zug=.5f+.5f*Sin(th+.35f);
     var p=Haut(th,v,.002f+weit*(.012f+.034f*zug)+.004f*S(.6f,1,v)+.0036f*Um(th,1.5f,v*3,saat)*S(.15f,.4f,v)-.007f*Glocke(v-.55f-.10f*Sin(2*th+.7f),.06f)*(1-.5f*zug));
     p.y-=.030f*weit*zug;return p;};break;
   case 8: // Händler: Samtbarett, gefaltet, mit hochgeschlagenem und geschlitztem Rand
    gewebe=FILZ;dicke=.0022f;
    form=(th,v)=>{float ueber=S(.22f,.42f,v),oben=S(.55f,1,v);
     var p=Haut(th,v,.002f+.022f*ueber*(1-oben)+.005f*oben+Falten(th,13,saat)*.0062f*ueber*(1-S(.8f,1,v))+.0025f*Um(th,1.3f,v*3,saat)*ueber);
     p.y-=.012f*ueber*(1-oben)*Max(0,-Sin(th));return p;};break;
   case 10: // Wirt: rundes Hausmützchen aus festem Tuch, oben leicht eingedrückt und nach vorn geneigt
    gewebe=FILZ;dicke=.0026f;
    form=(th,v)=>{float seite=S(.06f,.22f,v)*(1-S(.50f,.72f,v));
     var p=Haut(th,v,.0035f+.013f*seite+.0022f*Um(th,1.5f,v*3,saat));p.y+=.014f*S(.25f,.5f,v)*(1-S(.72f,1,v))+.004f*S(.7f,1,v);p.z+=.005f*S(.4f,1,v);return p;};break;
   case 11: // Koch: hohe Leinenhaube mit breitem Umschlag, oben weich in sich gefallen
    gewebe=LEINEN;dicke=.0018f;
    form=(th,v)=>{float ueber=S(.20f,.34f,v),oben=S(.62f,1,v);
     var p=Haut(th,v,.002f+.012f*ueber*(1-.6f*oben)+Falten(th,23,saat)*.0040f*ueber*(1-S(.85f,1,v))+.0030f*Um(th,1.4f,v*4,saat)*ueber);
     p.y+=.040f*S(.22f,.72f,v)-.016f*S(.84f,1,v);p.x+=.012f*S(.55f,1,v);return p;};break;
   case 12: // Wache: getriebener Eisenhut mit Mittelgrat
    gewebe=0;dicke=.0020f;
    form=(th,v)=>{float grat=Glocke(Sin(th)*Cos(Min(1.5f,Phi(th,v))),.09f)*S(.12f,.4f,v);
     var p=Haut(th,v,.0085f+.0060f*S(.1f,.5f,v)*(1-S(.8f,1,v))+.0032f*grat);p.y+=.006f*S(.5f,1,v);return p;};break;
   case 13: // Alchemist: lange Tuchkappe, deren Ende nach hinten rechts herabhängt
    gewebe=FILZ;dicke=.0024f;
    form=(th,v)=>{float ab=S(.46f,1,v);var p=Haut(th,v,.0030f+.004f*S(.1f,.3f,v)*(1-ab)+Falten(th,11,saat)*.0042f*S(.35f,.6f,v)*(1-S(.9f,1,v))+.0024f*Um(th,1.6f,v*3,saat));
     p.x+=.030f*ab*ab;p.z-=.052f*ab*ab;p.y+=.018f*Sin(PI*ab)-.026f*ab*ab*ab;return p;};break;
   case 14: // Imker: Strohhut mit hohem Kopf, der Schleier ist hochgerollt
    gewebe=STROH;dicke=.0030f;
    form=(th,v)=>{float flach=S(.70f,.97f,v);var p=Haut(th,v,.0045f+.008f*S(.30f,.60f,v)*(1-flach)+.0020f*Um(th,1.7f,v*3,saat));p.y+=.014f*S(.3f,.65f,v)*(1-.4f*flach);return p;};break;
   case 15: // Gerber: weiche Lederhaube aus vier Bahnen mit Nackenleder
    gewebe=LEDER;dicke=.0022f;
    form=(th,v)=>{float naht=Abs(Repeat(th/(PI/2)+.5f,1)-.5f)*(PI/2)*Cos(Min(1.45f,Phi(th,v)));
     return Haut(th,v,.0040f+.0026f*S(0,.06f,naht)-.0014f*Glocke(naht,.012f)+.0036f*Um(th,2.6f,v*4,saat)*S(.1f,.3f,v)-.0040f*Glocke(v-.38f-.05f*Sin(2*th+saat),.04f)+.004f*S(.2f,.5f,v)*(1-S(.6f,.95f,v)));};break;
   default: // Schreiber: weiche Kappe mit vier Ecken
    gewebe=FILZ;dicke=.0024f;
    form=(th,v)=>{float ecke=Pow(Abs(Cos(2*(th-PI/4))),3)*Sign(Cos(4*(th-PI/4))+1),hoch=S(.30f,.62f,v)*(1-S(.72f,1,v));
     var p=Haut(th,v,.0025f+hoch*(.007f+.012f*ecke)+.0028f*Um(th,1.6f,v*3,saat)-.0030f*Glocke(v-.80f,.07f)*(1-ecke));
     p.y+=.003f*hoch*ecke;return p;};break;
  }
  // Außenfläche, runde Kante und eingeschlagene Innenseite in einem Zug.
  const int KANTE=4,INNEN=5;
  Gitter(stoff,RUND,HOCH+KANTE+INNEN,(i,j)=>{
   float th=Winkel(i);
   if(j>=KANTE+INNEN){float v=(j-KANTE-INNEN)/(float)HOCH;v=v<.5f?v*(.75f+.5f*v):v;return form(th,v);}
   var a=form(th,0);var hin=new V(Mitte.x-a.x,0,Mitte.z-a.z).normalized;
   if(j>=INNEN){float w=PI*(j-INNEN)/(float)KANTE;return a+hin*(dicke*.5f*(1+Cos(w)))+V.down*(dicke*.6f*Sin(w));}
   var q=form(th,.12f*(INNEN-j)/INNEN);return q+hin*dicke;
  },gewebe,true);

  // Umlaufendes Band knapp über der Fläche.
  V Aussen(float th,float v,float auf){var p=form(th,v);var q=p-Mitte;return p+q.normalized*auf;}
  void Bund(float v0,float v1,float dick,int web,float wulst=0,Func<float,float,float> mehr=null,Netz ziel=null){
   Gitter(ziel??besatz,RUND,9,(i,j)=>{float th=Winkel(i),t=j<1?0:j>8?1:(j-1)/7f;float auf=j==0||j==9?-.0006f:dick+wulst*Sin(PI*t)+(mehr?.Invoke(th,t)??0);
    // Das Band folgt dem Kopf, nicht jeder Falte.
    float v=Lerp(v0,v1,t);var p=Haut(th,v,.004f);var f=form(th,v);float r=Max((p-Mitte).magnitude,(f-Mitte).magnitude);return Mitte+(f-Mitte).normalized*(r+auf);},web,true);
  }
  V[] Ring(float v,float auf,int n=RUND,float welle=0){var w=new V[n];for(int i=0;i<n;i++){float th=2*PI*i/n-PI;w[i]=Aussen(th,v+welle*Sin(3*th+saat),auf);}return w;}
  void Bahnnaht(float th0,float dick,float von,float bis){const int n=26;var w=new V[n];for(int k=0;k<n;k++)w[k]=Aussen(th0,Lerp(von,bis,k/(n-1f)),dick*.35f);Schnur(besatz,w,dick,LEDER,false,5);}
  void Enden(float th,float v,float lang,float dick){for(int s=0;s<2;s++){var a=Aussen(th,v,.004f);var aus=(a-Mitte);aus.y=0;aus.Normalize();var quer=V.Cross(V.up,aus);const int n=12;var w=new V[n];
    for(int k=0;k<n;k++){float t=k/(n-1f);w[k]=a+V.down*(lang*(s==0?1:.8f)*t)+aus*(.006f*Sin(PI*Min(1,t*1.6f))+.002f)+quer*((s==0?1:-1)*(.004f+.012f*t)+.003f*Sin(5*t+s));}Schnur(besatz,w,dick,LEINEN,false,6,true);}}
  // Krempe mit Ober- und Unterseite: breit(th) in Metern, hoch(th,t) Höhe über dem Ansatz.
  void Krempe(float v0,Func<float,float> breit,Func<float,float,float> hoch,float dick,float faser){
   const int R=14;
   V Platte(float th,float t){var a=form(th,v0);var aus=new V(a.x-Mitte.x,0,a.z-Mitte.z).normalized;return a+aus*(breit(th)*t-.002f)+V.up*hoch(th,t);}
   Gitter(stoff,RUND,2*R+3,(i,j)=>{float th=Winkel(i);bool auf=j<=R+1;float t=auf?Min(1,j/(float)R):Min(1,(2*R+3-j)/(float)R);
     float fr=t>.93f?faser*Um(th,19,t,saat):0;var p=Platte(th,t);var aus=new V(p.x-Mitte.x,0,p.z-Mitte.z).normalized;float d=dick*.5f*(j==R+1||j==R+2?.35f:1);
     return p+aus*(fr+(j==R+1||j==R+2?dick*.4f:0))+V.up*(auf?d:-d);},gewebe,true,1,1,Mitte+V.down*.5f);
  }
  switch(art){
   case 0:Schnur(besatz,Ring(.13f,.0012f,RUND,.004f),.0021f,LEINEN,true,6,true);Enden(PI*.93f,.13f,.055f,.0017f);break;
   case 1:Bund(.02f,.235f,.0016f,LEINEN,0,(th,t)=>.0009f*Um(th,2.4f,t*2,saat),stoff);Schnur(besatz,Ring(.25f,.0008f),.0011f,LEINEN,true,5);Knopf(stoff,Aussen(0,1,-.001f),V.up,.009f,.005f,LEINEN);break;
   case 2:
    Krempe(.035f,th=>.074f+.010f*Um(th,1.1f,0,saat)+.012f*(.5f-.5f*Cos(th)),(th,t)=>-.016f*t*t-.012f*t*t*(.5f-.5f*Cos(th))+.0075f*t*Sin(2*th+.8f)+.006f*t*Um(th,1.8f,2,saat),.0030f,.0045f);
    Bund(.06f,.24f,.0012f,LEINEN,.0010f,(th,t)=>.0010f*Sin(7*t+2*th));Enden(PI*.82f,.14f,.070f,.0022f);break;
   case 3:
    for(int k=0;k<6;k++)Bahnnaht(k*PI/3,.0012f,.12f,.97f);Bund(0,.14f,.0020f,LEDER,.0006f);
    for(int k=0;k<12;k++){float th=k*PI/6+.12f;var o=Aussen(th,.075f,.0058f);Knopf(metall,o,o-Mitte,.0032f,.0018f,0);}
    Knopf(besatz,Aussen(0,1,-.001f),V.up,.0085f,.0045f,LEDER);break;
   case 4:
    Krempe(.03f,th=>.052f+.006f*Um(th,1.3f,0,saat),(th,t)=>{float auf=S(.2f,.95f,Sin(th-.25f));return -.013f*t*t*(1-auf)+.040f*Pow(t,1.7f)*auf+.005f*t*Um(th,1.7f,3,saat);},.0034f,.0012f);
    Schnur(besatz,Ring(.13f,.0024f),.0026f,LEINEN,true,6,true);Schnur(besatz,Ring(.165f,.0024f),.0022f,LEINEN,true,6,true);Enden(-1.9f,.14f,.060f,.0021f);
    {var o=Aussen(1.25f,.15f,.006f);Knopf(metall,o,o-Mitte,.010f,.0035f,0);}break;
   case 5:
    for(int k=0;k<6;k++)Bahnnaht(k*PI/3+PI/6,.0011f,.06f,.97f);
    Krempe(.02f,th=>Lerp(.026f,.094f,S(.35f,1,.5f-.5f*Cos(th)))+.003f*Um(th,1.5f,0,saat),(th,t)=>{float h=S(.35f,1,.5f-.5f*Cos(th));return Lerp(.006f*t,-.058f*Pow(t,1.35f),h)+.004f*t*Um(th,1.9f,1,saat);},.0022f,.0008f);
    Bund(.02f,.12f,.0010f,LEDER);Knopf(besatz,Aussen(0,1,-.001f),V.up,.0075f,.0035f,LEDER);break;
   case 6:
    // Umgeschlagener Bund aus demselben Strick, ungleich hoch.
    Gitter(besatz,RUND,12,(i,j)=>{float th=Winkel(i);float ob=.27f+.03f*Sin(th+.8f)+.012f*Um(th,1.4f,0,saat);float t=Clamp01((j-1)/9f);float v=Lerp(-.005f,ob,t);
      float auf=j==0?.0005f:j>=11?.0008f:.0058f+.0016f*Sin(PI*t)+.0012f*Um(th,1.8f,t*2,saat);var f=form(th,Max(0,v));f.y+=Min(0,v)*.1f;return f+(f-Mitte).normalized*auf;},STRICK,true,1.25f);
    break;
   case 7:Bund(-.0f,.095f,.0012f,LEDER,.0008f);{var a=Aussen(0,1,-.002f);var w=new V[7];for(int k=0;k<7;k++)w[k]=a+new V(.0009f*k,.0026f*k,-.0004f*k*k);Schnur(besatz,w,.0024f,FILZ,false,7);}break;
   case 8:
    // Hochgeschlagener Rand, über der linken Schläfe geschlitzt und mit einer Nadel gehalten.
    Gitter(besatz,RUND,12,(i,j)=>{float th=Winkel(i);float schlitz=Glocke(Bogen(th,-.75f),.09f);float t=j<=9?j/9f:(12-j)/3f*.35f+.65f;float hoch=(.036f+.004f*Um(th,1.6f,0,saat))*(1-.62f*schlitz);
      var a=form(th,.01f);var aus=new V(a.x-Mitte.x,0,a.z-Mitte.z).normalized;float ab=.0025f+.010f*t+.006f*t*t+.0025f*t*Um(th,2.3f,1,saat);if(j>9)ab-=.0032f;return a+aus*ab+V.up*(hoch*t);},FILZ,true);
    Schnur(besatz,Ring(.27f,.0012f),.0017f,LEINEN,true,6,true);{var o=Aussen(-.75f,.15f,.0165f);Knopf(metall,o,o-Mitte,.0105f,.0040f,0);}break;
   case 10:Bund(0,.125f,.0016f,LEINEN,.0010f);Schnur(besatz,Ring(.135f,.0016f),.0016f,LEINEN,true,6,true);{var o=Aussen(.62f,.065f,.0050f);Knopf(metall,o,o-Mitte,.0072f,.0028f,0);}break;
   case 11:Bund(.0f,.215f,.0022f,LEINEN,.0008f,(th,t)=>.0012f*Um(th,2.2f,t*2,saat),stoff);Schnur(besatz,Ring(.225f,.0010f),.0012f,LEINEN,true,5);Enden(PI*.96f,.10f,.045f,.0017f);break;
   case 12:
    Krempe(.02f,th=>.053f+.005f*Abs(Cos(th)),(th,t)=>-.020f*t*t-.002f*t,.0026f,0);
    Bund(.035f,.10f,.0011f,LEDER);for(int k=0;k<10;k++){float th=k*PI/5+.16f;var o=Aussen(th,.068f,.0034f);Knopf(metall,o,o-Mitte,.0030f,.0018f,0);}
    Enden(PI*.55f,.03f,.050f,.0019f);break;
   case 13:Bund(0,.105f,.0030f,FILZ,.0030f,(th,t)=>.0012f*Um(th,2.0f,t*2,saat));{var o=Aussen(1,.99f,0);Knopf(besatz,o,new V(.3f,.4f,-.8f),.0085f,.0065f,FILZ);var q=Aussen(-.45f,.055f,.0075f);Knopf(metall,q,q-Mitte,.0085f,.0030f,0);}break;
   case 14:
    Krempe(.035f,th=>.088f+.006f*Um(th,1.1f,0,saat),(th,t)=>-.022f*t*t+.004f*t*Sin(2*th+.4f)+.004f*t*Um(th,1.8f,2,saat),.0030f,.0035f);
    // Der hochgerollte Schleier liegt als loser Wulst um den Kopf, hinten hängt ein Zipfel.
    Schnur(besatz,Ring(.150f,.0090f,RUND,.012f),.0088f,LEINEN,true,10,true);Schnur(besatz,Ring(.235f,.0050f,96,-.010f),.0058f,LEINEN,true,8,true);Enden(PI*.88f,.16f,.085f,.0036f);break;
   case 15:
    for(int k=0;k<4;k++)Bahnnaht(k*PI/2,.0012f,.12f,.96f);
    Krempe(.02f,th=>Lerp(.006f,.070f,S(.45f,1,.5f-.5f*Cos(th))),(th,t)=>-.050f*Pow(t,1.25f)*S(.45f,1,.5f-.5f*Cos(th))+.003f*t*Um(th,1.9f,1,saat),.0024f,.0012f);
    Bund(.015f,.10f,.0014f,LEDER,.0005f);Enden(PI*.98f,.07f,.050f,.0021f);break;
   default:
    Bund(0,.115f,.0014f,FILZ,.0006f);for(int k=0;k<4;k++)Bahnnaht(PI/4+k*PI/2,.0010f,.13f,.96f);Knopf(besatz,Aussen(0,1,-.001f),V.up,.007f,.0045f,FILZ);break;
  }
 }
}
}
