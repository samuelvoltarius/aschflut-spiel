using System;
using System.Collections.Generic;
namespace Aschflut {
// O71: Rechnet alle neuen Klänge selbst. Keine Aufnahme, keine fremde Quelle, kein Unity-Bezug: Die Datei läuft auch
// ausserhalb des Spiels (Werkzeug/klangausgabe.sh) und darf in einem Nebenfaden rechnen.
// Schleifen sind nahtlos: Langsame Verläufe haben ganze Umläufe je Schleife, das Rauschen wird am Ende über den Anfang geblendet.
public static class Tonwerk {
 public const int Rate=32000;
 public sealed class Stueck {public float[] d;public int kanaele=1;public float Dauer=>d.Length/(float)(kanaele*Rate);}
 public static readonly string[] Schleifen={"wald","grillen","dorf","glut","mahlstein","brandung","stollen","regen","flutgrollen","flutwasser","flutpuls","kampftrommel"};
 public static readonly string[] Einzelne={"flutglocke","amsel0","amsel1","amsel2","meise0","meise1","fink0","fink1","kauz0","kauz1","frosch0","frosch1","tropfen0","tropfen1","tropfen2"};
 const double Zwei=Math.PI*2;
 sealed class Los {uint w;public Los(string s,int n=0){w=2166136261;foreach(char c in s)w=(w^c)*16777619;w^=(uint)(n+1)*2654435761u;if(w==0)w=1;for(int i=0;i<8;i++)B();}
  public float B(){w^=w<<13;w^=w>>17;w^=w<<5;return w/2147483648f-1;}
  public float U()=>.5f+.5f*B();public float Z(float a,float b)=>a+(b-a)*U();}
 // Zustandsfilter: tief, band und hoch aus einem Schritt.
 struct Filter {public float tief,band,hoch;public void Rein(float x,float hz,float daempf=.9f){float k=2*(float)Math.Sin(Math.PI*Math.Min(hz,Rate*.16f)/Rate);tief+=k*band;hoch=x-tief-daempf*band;band+=k*hoch;}}
 static float Sin(double x)=>(float)Math.Sin(x);static float Exp(double x)=>(float)Math.Exp(x);static float Min(float a,float b)=>Math.Min(a,b);static float Max(float a,float b)=>Math.Max(a,b);
 static float Klamm(float x)=>x<0?0:x>1?1:x;static float Weich(float a,float b,float x){float t=Klamm((x-a)/(b-a));return t*t*(3-2*t);}
 // Langsamer Verlauf 0..1 aus wenigen Schwingungen mit ganzen Umläufen je Schleife
 static Func<float,float> Verlauf(Los z,float dauer,int von,int bis,int zahl=5){
  var n=new int[zahl];var p=new float[zahl];var a=new float[zahl];float s=0;for(int i=0;i<zahl;i++){n[i]=von+(int)(z.U()*(bis-von+.999f));p[i]=z.U()*6.283f;a[i]=z.Z(.5f,1);s+=a[i];}
  return t=>{float y=0;for(int i=0;i<zahl;i++)y+=a[i]*Sin(Zwei*n[i]*t/dauer+p[i]);return Klamm(.5f+.85f*y/s);};
 }
 // Rechnet dauer+Naht Sekunden und blendet das überstehende Ende gleich laut über den Anfang.
 static float[] Naht(float dauer,Func<int,float,float> f,float naht=.6f){
  int n=(int)Math.Round(dauer*Rate),u=(int)(naht*Rate);var x=new float[n+u];for(int i=0;i<x.Length;i++)x[i]=f(i,i/(float)Rate);
  var d=new float[n];Array.Copy(x,d,n);for(int i=0;i<u;i++){float a=i/(float)u;d[i]=x[i]*Sin(a*Math.PI/2)+x[n+i]*Sin((1-a)*Math.PI/2);}return d;
 }
 static void Dazu(float[] d,float ab,float[] x,float laut){int n=d.Length,a=(int)(ab*Rate);for(int i=0;i<x.Length;i++)d[((a+i)%n+n)%n]+=x[i]*laut;}
 static Stueck Paar(float[] l,float[] r,float spitze=.8f){var d=new float[l.Length*2];float m=1e-6f;for(int i=0;i<l.Length;i++){d[2*i]=l[i];d[2*i+1]=r[i];m=Max(m,Max(Math.Abs(l[i]),Math.Abs(r[i])));}for(int i=0;i<d.Length;i++)d[i]*=spitze/m;return new Stueck{d=d,kanaele=2};}
 // Einzelklang: ohne Gleichanteil, ohne Knacken an den Enden
 static Stueck Einzel(float[] x,float spitze=.8f,float ausklang=.02f){float m=1e-6f;int e=Math.Max(1,(int)(ausklang*Rate));float g=0;for(int i=0;i<x.Length;i++){g+=.004f*(x[i]-g);x[i]-=g;x[i]*=Min(1,i/24f)*Min(1,(x.Length-1-i)/(float)e);m=Max(m,Math.Abs(x[i]));}for(int i=0;i<x.Length;i++)x[i]*=spitze/m;return new Stueck{d=x};}
 static float[] Leer(float s)=>new float[(int)(s*Rate)];
 // Hall aus wenigen Echos: gibt Einzelklängen Entfernung
 static void Weite(float[] x,Los z,float staerke,float lang){var o=(float[])x.Clone();var f=new Filter();for(int k=0;k<9;k++){int v=(int)(Rate*lang*(.12f+.88f*(k+z.U()*.7f)/9));float a=staerke*Exp(-2.4f*k/9f);f=new Filter();for(int i=v;i<x.Length;i++){f.Rein(o[i-v],2600-190*k,1.2f);x[i]+=a*f.tief;}}}

 public static Stueck Rechne(string name){
  switch(name){
   case "wald":return Wald();case "grillen":return Grillen();case "dorf":return Dorf();case "glut":return Glut();case "mahlstein":return Mahlstein();
   case "brandung":return Brandung();case "stollen":return Stollen();case "regen":return Regen();
   case "flutgrollen":return FlutGrollen();case "flutwasser":return FlutWasser();case "flutglocke":return FlutGlocke();
   case "flutpuls":return FlutPuls();case "kampftrommel":return KampfTrommel();
  }
  int nr=name[name.Length-1]-'0';string art=name.Substring(0,name.Length-1);
  return art=="amsel"?Amsel(nr):art=="meise"?Meise(nr):art=="fink"?Fink(nr):art=="kauz"?Kauz(nr):art=="frosch"?Frosch(nr):art=="tropfen"?Tropfen(nr):throw new ArgumentException("Tonwerk: "+name);
 }
 // ------------------------------------------------ Orte
 static Stueck Wald(){
  float D=24;var gz=new Los("boe");var boe=Verlauf(gz,D,1,5);var fein=Verlauf(gz,D,14,40);
  float[] Seite(int s){var z=new Los("wald",s);var blatt=new Filter();var zahm=new Filter();var luft=new Filter();var eigen=Verlauf(z,D,2,9);float knister=0;
   return Naht(D,(i,t)=>{float b=.25f+.75f*boe(t)*(.55f+.45f*eigen(t)),x=z.B();blatt.Rein(x,1500+1300*b,1.1f);zahm.Rein(blatt.band,2600+1900*b,1.2f);luft.Rein(z.B(),240+230*b,.8f);if(z.U()>.99965f)knister=z.Z(.3f,1);knister*=.988f;
    return zahm.tief*b*b*(.75f+.25f*fein(t))+luft.tief*.5f*b+knister*zahm.band*.9f*b;});}
  return Paar(Seite(0),Seite(1),.7f);
 }
 static Stueck Grillen(){
  float D=16;var l=Leer(D);var r=Leer(D);var z=new Los("grillen");
  for(int k=0;k<7;k++){
   int zahl=(int)z.Z(22,36);float hz=z.Z(3850,4750),puls=z.Z(26,34),laut=k<2?.8f:z.Z(.18f,.45f),pan=z.Z(-.9f,.9f);int teile=3+(int)(z.U()*2);float versatz=z.U()*D/zahl;var pause=Verlauf(z,D,1,3,3);
   for(int c=0;c<zahl;c++){float ab=versatz+c*D/zahl;if(pause(ab%D)<.22f)continue;int n=(int)(Rate*(teile+.2f)/puls);var x=new float[n];
    for(int i=0;i<n;i++){float t=i/(float)Rate,p=t*puls%1;float h=(int)(t*puls)<teile?Sin(Math.PI*Klamm(p/.62f)):0;x[i]=h*h*(Sin(Zwei*hz*t)+.18f*Sin(Zwei*2*hz*t))*(.7f+.3f*t*puls/teile);}
    Dazu(l,ab,x,laut*(1-pan)*.5f);Dazu(r,ab+.0004f*pan,x,laut*(1+pan)*.5f);}
  }
  return Paar(l,r,.6f);
 }
 // Fernes Gemurmel ohne Worte, Holzklopfen, Eimer und eine knarrende Tür
 static Stueck Dorf(){
  float D=24;var l=Leer(D);var r=Leer(D);
  for(int k=0;k<6;k++){
   var z=new Los("mund",k);float grund=k%2==0?z.Z(98,132):z.Z(178,226),pan=z.Z(-.8f,.8f);var satz=Verlauf(z,D,2,6,4);var melodie=Verlauf(z,D,9,26,4);var silbe=Verlauf(z,D,70,105,5);var mund=Verlauf(z,D,40,90,5);double ph=0;var f1=new Filter();var f2=new Filter();var fern=new Filter();
   var x=Naht(D,(i,t)=>{float hz=grund*(.8f+.45f*melodie(t));ph+=hz/Rate;ph-=Math.Floor(ph);float q=(float)(2*ph-1)+.12f*z.B();f1.Rein(q,330+390*mund(t),.32f);f2.Rein(q,950+700*mund((t*1.0f+3)%D),.4f);
    float h=Weich(.52f,.68f,satz(t))*Weich(.38f,.66f,silbe(t));fern.Rein((f1.band+.4f*f2.band)*h,1500,1.1f);return fern.tief;});
   Dazu(l,0,x,.55f-.4f*pan);Dazu(r,.006f,x,.55f+.4f*pan);
  }
  var w=new Los("handgriff");
  for(int k=0;k<9;k++){float ab=w.Z(0,D),pan=w.Z(-.8f,.8f);int schlaege=2+(int)(w.U()*3);float hz=w.Z(260,520),takt=w.Z(.42f,.7f);bool eimer=k%4==3;
   for(int s=0;s<schlaege;s++){var x=Leer(.32f);for(int i=0;i<x.Length;i++){float t=i/(float)Rate;x[i]=(Sin(Zwei*hz*t)*Exp(-t*(eimer?16:38))+.6f*Sin(Zwei*hz*2.63*t)*Exp(-t*(eimer?26:60))+.5f*w.B()*Exp(-t*160))*Min(1,t*1500);}
    float laut=.42f*w.Z(.7f,1);Dazu(l,ab+s*takt,x,laut*(.5f-.45f*pan));Dazu(r,ab+s*takt,x,laut*(.5f+.45f*pan));}}
  for(int k=0;k<2;k++){var x=Leer(1.1f);float ph=0;var f=new Filter();for(int i=0;i<x.Length;i++){float t=i/(float)Rate,u=t/1.1f;ph+=(38+55*Sin(Math.PI*u)+6*w.B())/Rate;float ruck=ph%1<.18f?1:0;f.Rein(ruck-.18f,620+260*Sin(3*u),.16f);x[i]=f.band*Sin(Math.PI*u);}
   Dazu(k==0?l:r,5+k*11.3f,x,.3f);Dazu(k==0?r:l,5+k*11.3f,x,.11f);}
  return Paar(l,r,.7f);
 }
 // Glutbett mit Blasebalg. Hammer und Abschrecken bleiben BruchAmboss und BruchAbschrecken.
 static Stueck Glut(){
  float D=12;float[] Seite(int s){var z=new Los("glut",s);var tief=new Filter();var luft=new Filter();var zug=new Filter();var flackern=Verlauf(z,D,30,80,6);float knack=0,abkling=.99f;
   return Naht(D,(i,t)=>{float balg=t%3f,h=Weich(0,.5f,balg)*(1-Weich(1.05f,1.6f,balg));tief.Rein(z.B(),150+60*flackern(t),.7f);luft.Rein(z.B(),420+350*h,.9f);zug.Rein(z.B(),900,1);
    if(z.U()>.99985f-.0002f*h){knack=z.Z(.3f,1);abkling=z.Z(.955f,.99f);}knack*=abkling;return tief.tief*(1.6f+h)*(.6f+.4f*flackern(t))+luft.band*h*.55f+zug.band*.05f+knack*z.B()*.8f;});}
  return Paar(Seite(0),Seite(1),.7f);
 }
 // Handmühle: Stein auf Stein, ein Umlauf je 1,2 s, leichter Schlag je Umlauf
 static Stueck Mahlstein(){
  float D=9.6f;var z=new Los("stein");var a=new Filter();var b=new Filter();var c=new Filter();float korn=0;
  var x=Naht(D,(i,t)=>{float u=t/1.2f%1,druck=.55f+.45f*Sin(Zwei*u);if(z.U()>.985f)korn=z.Z(.2f,1);korn*=.93f;float q=z.B()*(.35f+korn);a.Rein(q,420+160*druck,.55f);b.Rein(q,1500+350*druck,.7f);c.Rein(z.B(),110,.5f);
   float s=t%1.2f;return (a.band+.42f*b.band)*(.35f+.65f*druck)+c.tief*.9f*Exp(-s*13)*Min(1,s*90);});
  return Einschleife(x);
 }
 static Stueck Einschleife(float[] x,float spitze=.7f){float m=1e-6f;foreach(float v in x)m=Max(m,Math.Abs(v));for(int i=0;i<x.Length;i++)x[i]*=spitze/m;return new Stueck{d=x};}
 static Stueck Brandung(){
  float D=26;float[] wann={0,6.1f,12.9f,19.2f},gross={1,.72f,.9f,.62f};
  float[] Seite(int s){var z=new Los("brandung",s);var roll=new Filter();var gischt=new Filter();var kies=new Filter();
   return Naht(D,(i,t)=>{float brech=0,lauf=0,sog=0;for(int k=0;k<4;k++){float v=(t-wann[k]-s*.13f+2*D)%D;float g=gross[k];lauf+=g*Weich(0,2.6f,v)*(1-Weich(2.6f,4.6f,v));brech+=g*Weich(2.2f,2.7f,v)*Exp(-Max(0,v-2.7f)*.85f)*(v<9?1:0);sog+=g*Weich(4.2f,5.2f,v)*(1-Weich(5.4f,7.4f,v));}
    roll.Rein(z.B(),190+160*brech,.8f);gischt.Rein(z.B(),1200+2600*brech,1.2f);kies.Rein(z.B()*(z.U()>.8f?1:.25f),2700,.6f);return roll.tief*(.35f+1.5f*lauf+1.6f*brech)+gischt.band*(.05f+.8f*brech)+kies.band*.22f*sog;},1);}
  return Paar(Seite(0),Seite(1));
 }
 // Unter Tage: tiefer Raumton und Wasser weit hinten. Die Tropfen kommen einzeln aus Klangwelt.
 static Stueck Stollen(){
  float D=18;float[] Seite(int s){var z=new Los("stollen",s);var a=new Filter();var b=new Filter();var c=new Filter();var zug=Verlauf(z,D,1,4);
   return Naht(D,(i,t)=>{a.Rein(z.B(),74,.07f);b.Rein(z.B(),139,.05f);c.Rein(z.B(),640+240*zug(t),.8f);float v=zug(t);return a.band*(.4f+.4f*v)+b.band*.22f*(1.2f-v)+c.band*.09f*(.3f+v);},1);}
  return Paar(Seite(0),Seite(1),.6f);
 }
 static Stueck Regen(){
  float D=12;float[] Seite(int s){var z=new Los("regen",s);var a=new Filter();var c=new Filter();var b=new Filter();float t0=0,t1=0,hz=1500;var schwall=Verlauf(z,D,2,7);double ph=0;
   return Naht(D,(i,t)=>{a.Rein(z.B()+t0*z.B()*2.2f,2200,1.3f);c.Rein(a.band,4200,1.2f);b.Rein(z.B(),620,1);if(z.U()>.9972f){t0=z.Z(.2f,1);}t0*=.90f;if(z.U()>.9994f){t1=z.Z(.2f,.7f);hz=z.Z(900,2400);}t1*=.992f;ph+=hz/Rate;return (c.tief*.8f+b.band*.42f)*(.75f+.25f*schwall(t))+t1*Sin(Zwei*ph)*.2f;});}
  return Paar(Seite(0),Seite(1),.7f);
 }
 // ------------------------------------------------ Flut
 // Das Grollen trägt bis 180 Hz hinauf, damit es auch auf kleinen Lautsprechern zu hören ist.
 static Stueck FlutGrollen(){
  float D=20;var gz=new Los("tal");var schub=Verlauf(gz,D,2,7);var beben=Verlauf(gz,D,60,130,6);
  float[] Seite(int s){var z=new Los("grollen",s);float braun=0;var a=new Filter();var b=new Filter();var c=new Filter();var e=new Filter();
   return Naht(D,(i,t)=>{braun=braun*.997f+z.B()*.06f;a.Rein(braun,46,.18f);b.Rein(braun,82,.16f);c.Rein(braun+.02f*z.B(),131,.2f);e.Rein(z.B(),205,.7f);float g=.45f+.55f*schub(t);return (a.band*.8f+b.band+c.band*1.15f)*g*(.72f+.28f*beben(t))+e.tief*.10f*g+e.band*.16f*g*(.5f+.5f*beben(t));},1.2f);}
  var l=Seite(0);var r=Seite(1);var w=new Los("fels");
  for(int k=0;k<11;k++){float ab=w.Z(0,D),hz=w.Z(58,105),pan=w.Z(-.7f,.7f);var x=Leer(1.3f);for(int i=0;i<x.Length;i++){float t=i/(float)Rate;x[i]=(Sin(Zwei*(hz*t+5*Exp(-t*9)/9))+.5f*Sin(Zwei*hz*1.62f*t))*Exp(-t*4.2f)*Min(1,t*60);}float laut=.05f*w.Z(.5f,1);Dazu(l,ab,x,laut*(1-pan));Dazu(r,ab+.004f,x,laut*(1+pan));}
  return Paar(l,r);
 }
 // Die Flut selbst: breites Tosen, Gurgeln und Holz, das darin bricht
 static Stueck FlutWasser(){
  float D=20;var gz=new Los("strom");var schwall=Verlauf(gz,D,3,11);
  float[] Seite(int s){var z=new Los("wasser",s);float braun=0;var a=new Filter();var b=new Filter();var c=new Filter();var eigen=Verlauf(z,D,8,30);var wirbel=Verlauf(z,D,50,110,6);
   return Naht(D,(i,t)=>{float g=.55f+.45f*schwall(t);braun=braun*.985f+z.B()*.12f;a.Rein(braun,170+90*g,.7f);b.Rein(z.B(),620+520*eigen(t),.6f);c.Rein(z.B(),2300+1500*g,1.2f);return a.tief*1.35f*g+b.band*.5f*(.5f+.5f*wirbel(t))*g+c.band*.34f*g*g;},1);}
  var l=Seite(0);var r=Seite(1);var w=new Los("treibgut");float laut0=.16f;
  for(int k=0;k<70;k++){float ab=w.Z(0,D),hz=w.Z(170,520),pan=w.Z(-.9f,.9f),lang=w.Z(.05f,.14f);var x=Leer(lang*2);double ph=0;for(int i=0;i<x.Length;i++){float t=i/(float)Rate;ph+=hz*(1+4.5f*t)/Rate;x[i]=Sin(Zwei*ph)*Exp(-t/lang*2.6f)*Min(1,t*500);}Dazu(l,ab,x,laut0*(.5f-.5f*pan));Dazu(r,ab,x,laut0*(.5f+.5f*pan));}
  for(int k=0;k<6;k++){float ab=w.Z(0,D),hz=w.Z(150,300),pan=w.Z(-.7f,.7f);var x=Leer(.5f);for(int i=0;i<x.Length;i++){float t=i/(float)Rate;float splitter=w.U()>.996f-.01f*Exp(-t*9)?w.B():0;x[i]=(Sin(Zwei*hz*t)+.6f*Sin(Zwei*hz*2.31*t))*Exp(-t*17)+.9f*splitter*Exp(-t*7)+.5f*w.B()*Exp(-t*90);}Dazu(l,ab,x,.24f*(1-pan));Dazu(r,ab,x,.24f*(1+pan));}
  return Paar(l,r);
 }
 // Sturmglocke in D wie BruchGlocke und Musik, mit Nachhall aus dem Tal
 static Stueck FlutGlocke(){
  float[] teil={.5f,1,1.189f,1.5f,2,2.51f,3.01f,4.16f,5.43f,6.8f},stark={.34f,.5f,.55f,.34f,1,.5f,.55f,.42f,.28f,.16f};float grund=146.83f;var z=new Los("sturmglocke");var x=Leer(6.5f);var f=new Filter();
  for(int i=0;i<x.Length;i++){float t=i/(float)Rate,y=0;for(int k=0;k<teil.Length;k++)y+=stark[k]*Exp(-t*(.42f+.27f*k))*(Sin(Zwei*grund*teil[k]*t)+.55f*Sin(Zwei*grund*teil[k]*1.0031*t+k));f.Rein(z.B(),1700,.8f);x[i]=y*Min(1,t*420)*.4f+f.band*Exp(-t*85)*.55f;}
  Weite(x,z,.2f,.85f);return Einzel(x,.8f,1.2f);
 }
 // ------------------------------------------------ Tiere
 static void Pfiff(float[] d,float ab,float lang,Func<float,float> hz,float laut,float rauh=0,Los z=null){int a=(int)(ab*Rate),n=(int)(lang*Rate);double ph=0;for(int i=0;i<n&&a+i<d.Length;i++){float u=i/(float)n;ph+=hz(u)/Rate;float h=Weich(0,.16f,u)*(1-Weich(.62f,1,u));float y=Sin(Zwei*ph)+.12f*Sin(Zwei*2*ph)+.04f*Sin(Zwei*3*ph);if(rauh>0)y*=1-rauh+rauh*z.B();d[a+i]+=laut*h*y;}}
 static Stueck Amsel(int nr){var z=new Los("amsel",nr);var d=Leer(2.9f);float t=.02f,grund=z.Z(1750,2050);float[] stufe={1,1.125f,1.26f,1.335f,1.5f,.89f};int n=5+nr;
  for(int k=0;k<n;k++){float a=grund*stufe[(int)(z.U()*5.99f)],b=a*z.Z(.88f,1.14f),l=z.Z(.13f,.3f),v=z.Z(.0f,.03f);Pfiff(d,t,l,u=>a+(b-a)*u*u+a*v*Sin(Zwei*3*u),z.Z(.7f,1));t+=l+z.Z(.02f,.08f);if(t>2)break;}
  for(int k=0;k<4;k++){float a=z.Z(3300,5200);Pfiff(d,t+k*.055f,.045f,u=>a*(1+.35f*Sin(Zwei*u)),.28f);}Weite(d,z,.13f,.32f);return Einzel(d,.8f,.2f);}
 static Stueck Meise(int nr){var z=new Los("meise",nr);var d=Leer(1.9f);float hoch=nr==0?4700:4350,tief=nr==0?3650:3500;for(int k=0;k<4+nr;k++){float t=.02f+k*.3f;Pfiff(d,t,.09f,u=>hoch*(1-.02f*u),1);Pfiff(d,t+.12f,.13f,u=>tief*(1-.03f*u),.8f);}Weite(d,z,.12f,.28f);return Einzel(d,.8f,.15f);}
 static Stueck Fink(int nr){var z=new Los("fink",nr);var d=Leer(2.3f);float t=.02f;for(int k=0;k<13+nr*2;k++){float a=5100-190*k*(1-.25f*nr),l=.055f+.0016f*k;Pfiff(d,t,l,u=>a*(1.1f-.32f*u),.5f+.035f*k);t+=l+.022f+.002f*k;}Pfiff(d,t+.02f,.12f,u=>2500+1500*u,1);Pfiff(d,t+.15f,.16f,u=>4000-1900*u,.9f);Weite(d,z,.12f,.28f);return Einzel(d,.8f,.15f);}
 static Stueck Kauz(int nr){var z=new Los("kauz",nr);var d=Leer(4.4f);float g=nr==0?402:368;Pfiff(d,.03f,.75f,u=>g*(1+.05f*Sin(Math.PI*u)),1);Pfiff(d,1.75f,.14f,u=>g*.97f,.4f);for(int k=0;k<5;k++)Pfiff(d,2.0f+k*.105f,.09f,u=>g*(1+.012f*k),.5f+.08f*k);Pfiff(d,2.55f,1.05f,u=>g*(1.05f-.09f*u)*(1+.014f*Sin(Zwei*7*u)),1);Weite(d,z,.24f,.6f);return Einzel(d,.8f,.4f);}
 static Stueck Frosch(int nr){var z=new Los("frosch",nr);var d=Leer(1.5f);var a=new Filter();var b=new Filter();for(int k=0;k<2+nr;k++){int s=(int)((.03f+k*.42f)*Rate),n=(int)(.29f*Rate);double ph=0;for(int i=0;i<n;i++){float u=i/(float)n;ph+=(46+16*u)/Rate;float p=(float)(ph%1);float q=Exp(-p*11);a.Rein(q-.09f,520+240*u,.2f);b.Rein(q-.09f,1450,.3f);d[s+i]+=(a.band+.5f*b.band)*Sin(Math.PI*u);}}Weite(d,z,.12f,.25f);return Einzel(d,.8f,.1f);}
 static Stueck Tropfen(int nr){var z=new Los("tropfen",nr);var d=Leer(1.7f);float hz=nr==0?1180:nr==1?860:1490;double ph=0;for(int i=0;i<(int)(.12f*Rate);i++){float t=i/(float)Rate;ph+=hz*(1+3.2f*t)/Rate;d[i+40]=Sin(Zwei*ph)*Exp(-t*38)*Min(1,t*900);}Weite(d,z,.42f,.95f);return Einzel(d,.8f,.5f);}
 // ------------------------------------------------ Musikschichten, 80 Schläge je Minute, 32 Schläge, Grundton D
 public const float Schlag=.75f;
 static float[] Fell(float hz,float lang,float hell,Los z){var x=Leer(lang*2.2f);var f=new Filter();for(int i=0;i<x.Length;i++){float t=i/(float)Rate;f.Rein(z.B(),700+1700*hell,1);x[i]=(Sin(Zwei*(hz*t+hz*.055f*(1-Exp(-t*24))))+.42f*Sin(Zwei*hz*1.59*t)*Exp(-t*7)+.2f*Sin(Zwei*hz*2.14*t)*Exp(-t*11))*Exp(-t*2.6f/lang)*Min(1,t*700)+f.band*hell*1.7f*Exp(-t*42);x[i]*=Min(1,(x.Length-i)/900f);}return x;}
 static Stueck FlutPuls(){
  float D=32*Schlag;var l=Leer(D);var r=Leer(D);var z=new Los("puls");
  // Liegende Töne D, A und kleine Sekunde Es, die zweimal unruhig aufkommt. Alle Frequenzen haben ganze Umläufe je Schleife.
  float Ganz(float hz)=>(float)Math.Round(hz*D)/D;(float hz,float laut,int an)[] ton={(36.71f,.5f,0),(73.42f,.62f,0),(110f,.34f,1),(146.83f,.22f,1),(155.56f,.17f,2),(174.61f,.12f,3)};
  foreach(var (hz0,laut,an) in ton)for(int s=0;s<2;s++){float hz=Ganz(hz0+(s==0?-.09f:.09f)*(1+an));var ziel=s==0?l:r;float ph=z.U()*6.28f;for(int i=0;i<ziel.Length;i++){float t=i/(float)Rate,u=t/D;float h=an==0?.85f+.15f*Sin(Zwei*4*u):an==1?.45f+.55f*Sin(Math.PI*u)*Sin(Math.PI*u):an==2?(float)Math.Pow(.5f-.5f*Math.Cos(Zwei*2*u),3):.5f-.5f*(float)Math.Cos(Zwei*u);
    ziel[i]+=laut*h*(Sin(Zwei*hz*t+ph)+.35f*Sin(Zwei*2*hz*t+ph*2)+.16f*Sin(Zwei*3*hz*t));}}
  for(int takt=0;takt<8;takt++){var gross=Fell(49,.62f,.12f,z);float a=takt*4*Schlag;Dazu(l,a,gross,.95f);Dazu(r,a,gross,.95f);Dazu(l,a+.31f,gross,.5f);Dazu(r,a+.31f,gross,.5f);if(takt%2==1){var zwei=Fell(65,.45f,.18f,z);Dazu(l,a+2.5f*Schlag,zwei,.36f);Dazu(r,a+2.5f*Schlag,zwei,.5f);}}
  return Paar(l,r);
 }
 static Stueck KampfTrommel(){
  float D=32*Schlag;var l=Leer(D);var r=Leer(D);var z=new Los("trommel");
  // Achtelmuster über zwei Takte: g grosse, m mittlere, k kleine Trommel, r Rahmen
  string[] muster={"g..mg.k.g.mkg.kk","g..mg.k.g.mmkkmm"};
  for(int block=0;block<4;block++){string m=muster[block%2];for(int k=0;k<16;k++){char c=m[k];float a=(block*8+k*.5f)*Schlag+z.Z(-.006f,.006f);if(c!='.'){var x=Fell(c=='g'?55:c=='m'?88:132,c=='g'?.5f:c=='m'?.34f:.2f,c=='g'?.2f:c=='m'?.35f:.6f,z);float laut=(c=='g'?1:c=='m'?.62f:.42f)*z.Z(.88f,1),pan=c=='g'?0:c=='m'?-.3f:.38f;Dazu(l,a,x,laut*(1-pan));Dazu(r,a,x,laut*(1+pan));}
    if(k%2==1){var s=Leer(.09f);var f=new Filter();for(int i=0;i<s.Length;i++){float t=i/(float)Rate;f.Rein(z.B(),4300,.9f);s[i]=f.hoch*Exp(-t*52);}Dazu(l,a,s,.05f);Dazu(r,a,s,.09f);}}}
  return Paar(l,r);
 }
 // ------------------------------------------------ Treffer: Waffe trifft Stoff
 public enum Waffe { Klinge,Hammer,Pfeil,Zauber,Wasser,Faust }
 public enum Stoff { Fell,Panzer,Schlick,Stein,Glut,Geist }
 public const int Fassungen=3;
 public static Stueck Treffer(Waffe w,Stoff s,int nr){
  var z=new Los("treffer"+(int)w+"."+(int)s,nr);var x=Leer(s==Stoff.Panzer||s==Stoff.Geist?.55f:s==Stoff.Stein?.42f:.34f);
  float zug=1+.09f*(nr-1),wucht=w==Waffe.Hammer?1.5f:w==Waffe.Klinge?.85f:w==Waffe.Faust?1:w==Waffe.Pfeil?.55f:w==Waffe.Wasser?.7f:.6f,hart=w==Waffe.Hammer||w==Waffe.Klinge?1:w==Waffe.Pfeil?.8f:w==Waffe.Faust?.45f:.35f;
  var a=new Filter();var b=new Filter();var c=new Filter();var e=new Filter();double p1=0,p2=0;float schmatz=0;
  for(int i=0;i<x.Length;i++){
   float t=i/(float)Rate,n=z.B(),y=0,an=Min(1,t*1800);
   // Was die Waffe mitbringt
   if(w==Waffe.Klinge){a.Rein(n,4200*zug,.35f);y+=a.band*.75f*Exp(-t*46);y+=.13f*(Sin(Zwei*2790*zug*t)+.7f*Sin(Zwei*4130*zug*t))*Exp(-t*24);}
   else if(w==Waffe.Hammer){a.Rein(n,900,.9f);y+=a.tief*.9f*Exp(-t*38);p1+=(58+95*Exp(-t*34))/Rate;y+=1.15f*Sin(Zwei*p1)*Exp(-t*13);}
   else if(w==Waffe.Pfeil){a.Rein(n,2600*zug,.5f);y+=a.band*.95f*Exp(-t*120);float schwirr=Exp(-t*17)*Min(1,t*70);y+=.3f*schwirr*Sin(Zwei*188*zug*t)*(.6f+.4f*Sin(Zwei*41*t));}
   else if(w==Waffe.Zauber){a.Rein(n,3000-2300*Klamm(t*7),.3f);y+=a.band*.62f*Exp(-t*15);p1+=(1250*Exp(-t*11)+240)*zug/Rate;y+=.34f*Sin(Zwei*p1)*Exp(-t*13);}
   else if(w==Waffe.Wasser){a.Rein(n,2300*Exp(-t*8)+300,.6f);y+=(a.band+.7f*a.tief)*.95f*Exp(-t*13)*Min(1,t*260);p1+=(300+900*t)*zug/Rate;y+=.32f*Sin(Zwei*p1)*Exp(-t*22);}
   else {a.Rein(n,650,.9f);y+=a.tief*Exp(-t*46);}
   // Was der Getroffene antwortet
   if(s==Stoff.Fell){p2+=(72+70*Exp(-t*40))/Rate;b.Rein(n,380,.8f);y+=wucht*(.85f*Sin(Zwei*p2)*Exp(-t*21)+.8f*b.tief*Exp(-t*36));}
   else if(s==Stoff.Panzer){float h=640*zug;y+=hart*.55f*(Sin(Zwei*h*t)*Exp(-t*17)+.72f*Sin(Zwei*h*1.83*t+1)*Exp(-t*23)+.5f*Sin(Zwei*h*3.07*t+2)*Exp(-t*31)+.3f*Sin(Zwei*h*4.61*t)*Exp(-t*42));b.Rein(n,1500,.5f);y+=wucht*.65f*b.band*Exp(-t*60);p2+=135.0/Rate;y+=wucht*.4f*Sin(Zwei*p2)*Exp(-t*30);}
   else if(s==Stoff.Schlick){if(z.U()>.9955f)schmatz=z.Z(.3f,1);schmatz*=.985f;b.Rein(n*(.35f+schmatz),760*Exp(-t*4)+180,.3f);y+=wucht*1.05f*b.band*Exp(-t*13);p2+=(118+60*Exp(-t*25))/Rate;y+=wucht*.5f*Sin(Zwei*p2)*Exp(-t*26);}
   else if(s==Stoff.Stein){b.Rein(n,1150,.7f);c.Rein(n,3100,.8f);y+=wucht*b.band*.9f*Exp(-t*48)+hart*.5f*c.band*Exp(-t*85);if(z.U()>.9982f-.004f*Exp(-t*18)&&t>.03f)schmatz=z.Z(.2f,.8f);schmatz*=.93f;y+=schmatz*n*.55f*Exp(-t*7);p2+=(92+50*Exp(-t*60))/Rate;y+=wucht*.65f*Sin(Zwei*p2)*Exp(-t*32);}
   else if(s==Stoff.Glut){b.Rein(n,240,.6f);c.Rein(n,5200,.8f);y+=wucht*b.tief*1.1f*Exp(-t*17);if(z.U()>.9965f)schmatz=z.Z(.3f,1);schmatz*=.94f;y+=schmatz*n*.6f*Exp(-t*8)+c.band*.16f*Exp(-t*9)*Min(1,t*30);}
   else {e.Rein(n,1650*zug,.06f);y+=.17f*e.band*Exp(-t*8)*Min(1,t*45);y+=.2f*(Sin(Zwei*587*zug*t)+.8f*Sin(Zwei*622*zug*t+1))*Exp(-t*8)*Min(1,t*70);}
   x[i]=y*an;
  }
  return Einzel(x,.8f,.05f);
 }
}
}
