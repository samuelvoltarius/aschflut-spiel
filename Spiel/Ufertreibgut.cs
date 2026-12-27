using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Kleine, flache Ufermotive fuer den Spülsaum: Wurzelgeflecht, Totholz, unterspuellte Rinde,
// abgelegter Ast, Zapfen, gestrandeter Zweig, Wurzelknoten und Astgabel.
// Alle Motive sind geschlossene, zusammenhaengende Netze mit lokalen Farben, Normalen, UV und Indizes.
// Lokale Achsen: X entlang des Ufers, Y nach oben, Z ins Land (negatives Z zeigt zum Wasser).
// Alle Motive bleiben unter 0,14 m Hoehe und sind damit Bodenstreu, kein Hindernis mit Kollisionsbedarf.
// Kein MonoBehaviour, kein Shader, keine fremden Aenderungen. Der Erzeuger ist rein deterministisch.
public static class Ufertreibgut {
 public const int MaxMotive = 8;
 public const int Varianten = 16;
 public const int MaxEcken = 420;
 public const int MaxDreiecke = 820;
 public const int MotivWurzelgeflecht = 0;
 public const int MotivTotholz = 1;
 public const int MotivUnterspuelteRinde = 2;
 public const int MotivAbgelegterAst = 3;
 public const int MotivZapfen = 4;
 public const int MotivGestrandeterZweig = 5;
 public const int MotivWurzelknoten = 6;
 public const int MotivAstgabel = 7;
 public const float MaxNeigung = .56f;
 public static readonly string[] MotivNamen = {
  "Wurzelgeflecht","Totholz","Unterspuelte Rinde","Abgelegter Ast",
  "Zapfen","Gestrandeter Zweig","Wurzelknoten","Astgabel"
 };
 // Grundmasse in Metern: Laenge entlang X, Tiefe von ZWasser bis ins Land. Alle Motive bleiben
 // unter 0,12 m sichtbarer Hoehe. ZWasser ist die wasserseitige Kante der Grundflaeche fuer Erden().
 static readonly float[] Laenge = { .56f,.62f,.44f,.58f,.12f,.46f,.44f,.52f };
 static readonly float[] Tiefe  = { .34f,.16f,.17f,.25f,.06f,.15f,.30f,.22f };
 static readonly float[] ZWasser= { -.10f,-.08f,-.065f,-.085f,-.028f,-.065f,-.10f,-.08f };

 static readonly Color Nassbraun=new Color(.21f,.155f,.105f,1f);
 static readonly Color Grauholz=new Color(.60f,.56f,.49f,1f);
 static readonly Color Wurzelbraun=new Color(.25f,.185f,.12f,1f);
 static readonly Color Wurzelhell=new Color(.44f,.35f,.235f,1f);
 static readonly Color RindeDunkel=new Color(.24f,.19f,.135f,1f);
 static readonly Color RindeHell=new Color(.58f,.41f,.25f,1f);
 static readonly Color ZapfenDunkel=new Color(.26f,.165f,.085f,1f);
 static readonly Color ZapfenHell=new Color(.56f,.40f,.20f,1f);
 static readonly Color BorkeAussen=new Color(.47f,.41f,.32f,1f);

 // Ein fertiges Netz. Die Arrays werden zwischengespeichert und nie pro Frame neu angelegt.
 public sealed class Netz {
  public readonly Vector3[] Ecken;
  public readonly Vector3[] Normalen;
  public readonly Color32[] Farben;
  public readonly Vector2[] Uv;
  public readonly int[] Indizes;
  public readonly Bounds Grenzen;
  public int EckenAnzahl => Ecken.Length;
  public int DreieckAnzahl => Indizes.Length/3;
  public Netz(Vector3[] ecken,Vector3[] normalen,Color32[] farben,Vector2[] uv,int[] indizes){
   Ecken=ecken;Normalen=normalen;Farben=farben;Uv=uv;Indizes=indizes;
   Vector3 lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
   Vector3 hi=new Vector3(float.MinValue,float.MinValue,float.MinValue);
   for(int i=0;i<ecken.Length;i++){lo=Vector3.Min(lo,ecken[i]);hi=Vector3.Max(hi,ecken[i]);}
   Grenzen=new Bounds((lo+hi)*.5f,hi-lo);
  }
 }

 // Ergebnis der ortsabhaengigen Auswahl. Gueltig=false bedeutet: an dieser Stelle nichts setzen.
 public struct Auswahl {
  public bool Gueltig;
  public int Motiv;
  public int Variante;
  public float Groesse;
  public float Einsinken;
  public Netz Netz(int saat){
   return Gueltig?Form(Motiv,saat*31+Variante):null;
  }
 }

 // ---------- Determinismus ----------
 static bool Endlich(float v){return !float.IsNaN(v)&&!float.IsInfinity(v);}
 static uint Mische(uint h){
  unchecked{h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;return h;}
 }
 static float Einheit(uint h){return (h&0xFFFFFFu)*(1f/16777216f);}
 static float Weich(float t){t=Clamp01(t);return t*t*(3f-2f*t);}
 static uint GitterHash(int ix,int iy,int saat,int salz){
  unchecked{
   uint h=(uint)ix*0x9e3779b1u^(uint)iy*0x85ebca77u^(uint)saat*0xc2b2ae3du^(uint)salz*0x27d4eb2fu;
   return Mische(h);
  }
 }
 static float GitterWert(int ix,int iy,int saat,int salz){return Einheit(GitterHash(ix,iy,saat,salz));}
 static float Rauschen(float x,float y,int saat,int salz){
  int ix=FloorToInt(x),iy=FloorToInt(y);
  float fx=x-ix,fy=y-iy;
  fx=fx*fx*(3f-2f*fx);fy=fy*fy*(3f-2f*fy);
  float a=GitterWert(ix,iy,saat,salz),b=GitterWert(ix+1,iy,saat,salz);
  float c=GitterWert(ix,iy+1,saat,salz),d=GitterWert(ix+1,iy+1,saat,salz);
  return Lerp(Lerp(a,b,fx),Lerp(c,d,fx),fy);
 }
 static uint OrtsHash(float x,float y,int saat,int salz){
  unchecked{
   int ix=FloorToInt(x*10f),iy=FloorToInt(y*10f);
   return GitterHash(ix,iy,saat,salz);
  }
 }
 struct Zufall {
  uint z;
  public Zufall(uint saat){
   unchecked{
    z=saat+0x9e3779b9u;z=(z^(z>>16))*0x7feb352du;z=(z^(z>>15))*0x846ca68bu;z^=z>>16;
    if(z==0)z=0x6d2b79f5u;
   }
  }
  public uint U(){unchecked{z^=z<<13;z^=z>>17;z^=z<<5;}return z;}
  public float F(){return (U()&0xFFFFFFu)*(1f/16777216f);}
  public float F(float a,float b){return a+(b-a)*F();}
  public float S(float a,float b){return a+(b-a)*(F()*2f-1f);}
 }

 // ---------- Oeffentliche Auswahl ----------
 // Ortsabhaengige Zusammenstellung aus Kartenkoordinaten (x,y), Saat, Hoehe ueber Wasser, Neigung,
 // Feuchte sowie Schlamm- und Felsanteil (jeweils 0..1). Keine Allocation, kein Zustand, kein Zufall pro Frame.
 // Die Gewichte haengen von Feuchte, Schlamm, Fels, Neigung, Wasserhoehe und mehreren Rauschfeldern mit
 // Saatversatz ab; damit entsteht fuer jede Karte und jedes Biom eine eigene organische Mischung.
 public static Auswahl WaehleMotiv(float x,float y,int saat,float hoeheUeberWasser,float neigung,float feuchte,float schlamm,float fels){
  Auswahl a=new Auswahl{Motiv=-1,Variante=0,Groesse=1f,Einsinken=0f};
  if(!Endlich(x)||!Endlich(y)||!Endlich(hoeheUeberWasser)||!Endlich(neigung)||!Endlich(feuchte)||!Endlich(schlamm)||!Endlich(fels))return a;
  float h=hoeheUeberWasser;
  float f0=Clamp01(feuchte),s0=Clamp01(schlamm),r0=Clamp01(fels);
  if(h<-.055f||h>.68f)return a;                 // nicht mitten im See, nicht auf trockener Hochuferbank
  if(neigung<0f||neigung>MaxNeigung)return a;   // kein Steilhang, kein Steilfels
  if(r0>.72f)return a;                          // kein blanker Fels
  if(r0>.45f&&s0<.25f+.20f*(r0-.45f))return a;  // Fels nur mit Mudauflage
  if(s0<.08f||f0<.20f)return a;                 // Schwemmgut liegt im feuchten Schlamm
  float n=Clamp01(neigung/MaxNeigung);
  float flach=1f-n;
  float ufer=1f-Weich((h-.02f)/.58f);
  float lage=Rauschen(x*.41f+13.7f,y*.41f+7.3f,saat,101);
  float dichte=(.26f+.78f*ufer)*(.30f+.70f*f0)*(.45f+.55f*s0)*(1f-.50f*r0)*(1f-.35f*n)*(.58f+.82f*lage);
  uint h0=OrtsHash(x,y,saat,7);
  if(Einheit(h0)>Clamp01(dichte))return a;
  // Mehrere langwellige Felder bilden natuerliche Nester: Totholz am Gehoelz, Zapfen in Nadelstreu,
  // Wurzeln an Abbruchkanten, Zweige im Spülsaum. Die Kartenbiase verschiebt die Mischung je Saat.
  float gehoelz=Rauschen(x*.27f+3.1f,y*.27f+19.7f,saat,211);
  float nadel=Rauschen(x*.37f+41.3f,y*.37f+5.9f,saat,307);
  float wurzel=Rauschen(x*.21f+71.9f,y*.21f+23.3f,saat,401);
  float schwemm=Rauschen(x*.33f+9.7f,y*.33f+57.1f,saat,503);
  float ufern=Rauschen(x*.53f+61.1f,y*.53f+33.9f,saat,601);
  float nah=Clamp01(1.10f-h/.30f);
  float hzone=Clamp01((h+.05f)/.25f);
  uint kw=GitterHash(saat,7919,0x41d1,911);
  float b0=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u)));
  float b1=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*2u)));
  float b2=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*3u)));
  float b3=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*4u)));
  float b4=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*5u)));
  float b5=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*6u)));
  float b6=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*7u)));
  float b7=.78f+.44f*Einheit(Mische(unchecked(kw+0x9e3779b1u*8u)));
  float w0=(.30f+.95f*wurzel)*(.45f+.55f*s0)*(.55f+.45f*n)*(.85f+.30f*r0)*(.75f+.35f*ufer)*b0;
  float w1=(.35f+.85f*gehoelz)*(.45f+.55f*f0)*(.60f+.55f*ufer)*(.55f+.45f*s0)*b1;
  float w2=(.35f+.85f*gehoelz)*(.35f+.65f*f0)*(.20f+.95f*nah)*(.55f+.45f*s0)*(.70f+.30f*flach)*b2;
  float w3=(.30f+.55f*gehoelz+.25f*schwemm)*(.60f+.40f*f0)*(.70f+.30f*flach)*(.75f+.25f*(1f-r0))*b3;
  float w4=(.10f+1.30f*nadel)*(.45f+.55f*flach)*(.55f+.45f*(1f-r0))*(.55f+.45f*f0)*(.70f+.30f*hzone)*b4;
  float w5=(.35f+.85f*schwemm)*(.50f+.50f*f0)*(.80f+.20f*flach)*(.70f+.30f*ufern)*b5;
  float w6=(.20f+.85f*wurzel)*(.45f+.55f*s0)*(.45f+.55f*n)*(.90f+.15f*r0)*b6;
  float w7=(.25f+.75f*gehoelz)*(.55f+.45f*f0)*(.65f+.35f*flach)*(.75f+.25f*(1f-r0))*b7;
  uint h1=Mische(unchecked(h0^0x68bc21ebu));
  float summe=w0+w1+w2+w3+w4+w5+w6+w7;
  float r2=Einheit(h1)*summe;
  int motiv;
  if((r2-=w0)<0f)motiv=0;
  else if((r2-=w1)<0f)motiv=1;
  else if((r2-=w2)<0f)motiv=2;
  else if((r2-=w3)<0f)motiv=3;
  else if((r2-=w4)<0f)motiv=4;
  else if((r2-=w5)<0f)motiv=5;
  else if((r2-=w6)<0f)motiv=6;
  else motiv=7;
  uint h2=Mische(unchecked(h1^0x02e5be93u));
  uint h3=Mische(unchecked(h2^0x9e3779b9u));
  a.Gueltig=true;a.Motiv=motiv;
  a.Variante=(int)(h2%(uint)Varianten);
  a.Groesse=Lerp(.82f,1.16f,Einheit(h3));
  a.Einsinken=Lerp(.006f,.018f,s0);
  return a;
 }

 // ---------- Erdung mit echter Gelaendehoehe ----------
 // Einbindung je Kachel: a=WaehleMotiv(...); wenn a.Gueltig, Form(a.Motiv,a.Variante) holen (zwischengespeichert),
 // Achsen achseX (Ufer) und achseZ (ins Land) setzen und den Ursprung mit Erden(...) bestimmen.
 // Das Netz hat Y=0 als Bodenbezug und ragt unten leicht darunter; Erden() nimmt den tiefsten echten
 // Gelaendewert unter der Grundflaeche (gelaendeHoehe(x,z), z.B. GrundHoehe/Streaming) minus Einsinken.
 // Damit schwebt auch auf geneigtem Ufer nichts; hoeherer Boden bedeckt die flachen Motive leicht.
 // Der tiefste Stuetzpunkt der Grundflaeche liegt danach auf der echten Gelaendehoehe (weniger Einsinken).
 public static Vector3 Erden(int motiv,float groesse,float einsinken,Vector3 fuss,Vector3 achseX,Vector3 achseZ,Func<float,float,float> gelaendeHoehe){
  if(gelaendeHoehe==null)throw new ArgumentNullException("gelaendeHoehe");
  if(motiv<0||motiv>=MaxMotive)throw new ArgumentOutOfRangeException("motiv");
  if(achseX.sqrMagnitude<1e-8f)achseX=Vector3.right;
  if(achseZ.sqrMagnitude<1e-8f)achseZ=Vector3.forward;
  achseX=achseX.normalized;achseZ=achseZ.normalized;
  if(!Endlich(groesse)||groesse<=0f)groesse=1f;
  float l=Laenge[motiv]*groesse,t=Tiefe[motiv]*groesse,z0=ZWasser[motiv]*groesse;
  float minH=float.MaxValue;
  for(int iz=0;iz<4;iz++){
   float lz=z0+t*iz/3f;
   for(int ix=0;ix<3;ix++){
    float lx=(ix-1)*.45f*l;
    Vector3 q=fuss+achseX*lx+achseZ*lz;
    float hh=gelaendeHoehe(q.x,q.z);
    if(Endlich(hh)&&hh<minH)minH=hh;
   }
  }
  if(minH==float.MaxValue)minH=fuss.y;
  float sink=Clamp(einsinken,0f,.06f);
  return new Vector3(fuss.x,minH-sink,fuss.z);
 }

 // ---------- Zwischenspeicher und Mesh-Ausgabe ----------
 static readonly Netz[] formen=new Netz[MaxMotive*Varianten];
 // Liefert das zwischengespeicherte Netz eines Motivs. saat wird auf Varianten abgebildet;
 // wiederholte Aufrufe im Streaming erzeugen keinen neuen Speicher und keinen Muell pro Frame.
 public static Netz Form(int motiv,int saat){
  if(motiv<0||motiv>=MaxMotive)throw new ArgumentOutOfRangeException("motiv");
  int v=(int)((uint)saat%(uint)Varianten);
  int i=motiv*Varianten+v;
  var n=formen[i];
  if(n==null){n=Baue(motiv,v);formen[i]=n;}
  return n;
 }
 // Erzeugt ein Unity-Mesh aus den zwischengespeicherten Arrays; der Aufrufer besitzt es und kann es
 // beim Entladen einer Kachel freigeben. Kein RecalculateNormals: die Normalen sind bereits gueltig.
 public static Mesh AlsMesh(Netz netz,string name=null){
  if(netz==null)throw new ArgumentNullException("netz");
  var m=new Mesh{name=name??"Ufertreibgut"};
  m.vertices=netz.Ecken;m.normals=netz.Normalen;m.colors32=netz.Farben;m.uv=netz.Uv;m.triangles=netz.Indizes;
  m.bounds=netz.Grenzen;
  return m;
 }
 // Nur beim Kachelaufbau aufrufen und das Ergebnis im Kachelspeicher halten, nicht pro Frame.
 public static Mesh FormMesh(int motiv,int saat,string name=null){
  return AlsMesh(Form(motiv,saat),name??(MotivNamen[motiv]+" "+((uint)saat%(uint)Varianten)));
 }

 static Netz Baue(int motiv,int variante){
  uint saat=Mische(unchecked((uint)variante*7919u+(uint)motiv*104729u+0x51ed270bu));
  var b=new Bau(saat^0xa511e9b3u);var r=new Zufall(saat);
  switch(motiv){
   case MotivWurzelgeflecht:BaueWurzelgeflecht(b,ref r);break;
   case MotivTotholz:BaueTotholz(b,ref r);break;
   case MotivUnterspuelteRinde:BaueUnterspuelteRinde(b,ref r);break;
   case MotivAbgelegterAst:BaueAbgelegterAst(b,ref r);break;
   case MotivZapfen:BaueZapfen(b,ref r);break;
   case MotivGestrandeterZweig:BaueGestrandeterZweig(b,ref r);break;
   case MotivWurzelknoten:BaueWurzelknoten(b,ref r);break;
   default:BaueAstgabel(b,ref r);break;
  }
  return b.Fertig(MotivNamen[motiv]+" "+(variante+1));
 }

 // ---------- kleiner Netzbauer ----------
 sealed class Griff {
  public int[][] Ringe;public Vector3[] Mitte,RadialU,RadialV,Tangente,Bahn;public float[] Rad;
  public int Anker(int station,Vector3 richtung){
   var ring=Ringe[station];int seg=ring.Length;float best=-2f;int bj=0;
   for(int j=0;j<seg;j++){
    float a=j*2f*PI/seg;
    Vector3 d=RadialU[station]*Cos(a)+RadialV[station]*Sin(a);
    float q=Vector3.Dot(d,richtung);
    if(q>best){best=q;bj=j;}
   }
   return ring[bj];
  }
 }
 sealed class Bau {
  public readonly List<Vector3> P=new List<Vector3>(256);
  public readonly List<Color> C=new List<Color>(256);
  public readonly List<Vector2> T=new List<Vector2>(256);
  public readonly List<int> I=new List<int>(768);
  Zufall streu;
  public Bau(uint saat){streu=new Zufall(saat);}
  public int Neu(Vector3 p,Color c,Vector2 uv){
   int i=P.Count;P.Add(p);C.Add(c);T.Add(uv);return i;
  }
  public void Dreieck(int a,int b,int c){I.Add(a);I.Add(b);I.Add(c);}
  public void DreieckSoll(int a,int b,int c,Vector3 soll){
   Vector3 n=Vector3.Cross(P[b]-P[a],P[c]-P[a]);
   if(Vector3.Dot(n,soll)<0f){int t=b;b=c;c=t;}
   Dreieck(a,b,c);
  }
  public void ViereckSoll(int a,int b,int c,int d,Vector3 soll){
   Vector3 n=Vector3.Cross(P[b]-P[a],P[c]-P[a]);
   if(Vector3.Dot(n,soll)<0f){int t=b;b=d;d=t;}
   Dreieck(a,b,c);Dreieck(a,c,d);
  }
  public Griff Zweig(Vector3[] bahn,float[] rad,int seg,Color nass,Color trocken,float abrieb,float hoch,float quer,int anschlus,float endVersatz=.55f,float welle=0f){
   int n=bahn.Length;
   Vector3[] tan=new Vector3[n],us=new Vector3[n],vs=new Vector3[n],mitte=new Vector3[n];
   for(int i=0;i<n;i++){
    Vector3 d;
    if(i==0)d=bahn[1]-bahn[0];
    else if(i==n-1)d=bahn[n-1]-bahn[n-2];
    else d=bahn[i+1]-bahn[i-1];
    if(d.sqrMagnitude<1e-10f)d=Vector3.right;
    tan[i]=d.normalized;mitte[i]=bahn[i];
   }
   Vector3 u0=Vector3.up-tan[0]*Vector3.Dot(Vector3.up,tan[0]);
   if(u0.sqrMagnitude<1e-5f)u0=Vector3.forward-tan[0]*Vector3.Dot(Vector3.forward,tan[0]);
   if(u0.sqrMagnitude<1e-5f)u0=Vector3.right-tan[0]*Vector3.Dot(Vector3.right,tan[0]);
   us[0]=u0.normalized;vs[0]=Vector3.Cross(tan[0],us[0]).normalized;
   for(int i=1;i<n;i++){
    Vector3 q=us[i-1]-tan[i]*Vector3.Dot(us[i-1],tan[i]);
    if(q.sqrMagnitude<1e-5f){
     q=Vector3.up-tan[i]*Vector3.Dot(Vector3.up,tan[i]);
     if(q.sqrMagnitude<1e-5f)q=Vector3.forward-tan[i]*Vector3.Dot(Vector3.forward,tan[i]);
    }
    us[i]=q.normalized;vs[i]=Vector3.Cross(tan[i],us[i]).normalized;
   }
   int[][] ringe=new int[n][];
   for(int i=0;i<n;i++){
    ringe[i]=new int[seg];
    float uf=n==1?0f:i/(float)(n-1);
    for(int j=0;j<seg;j++){
     float a=2f*PI*j/seg;
     float wob=welle!=0f?1f+welle*Sin(a*4f+uf*PI*4.6f):1f;
     Vector3 dir=us[i]*Cos(a)+vs[i]*Sin(a);
     Vector3 radial=us[i]*(Cos(a)*hoch)+vs[i]*(Sin(a)*quer);
     Vector3 pos=mitte[i]+radial*(rad[i]*wob);
     float oben=Clamp01(.5f+.5f*dir.y);
     float t=Clamp01(abrieb*(.24f+.52f*uf+.34f*oben)+.16f*(streu.F()-.5f));
     Color c=Color.Lerp(nass,trocken,t);
     float schatten=.74f+.26f*oben;
     c=new Color(c.r*schatten,c.g*schatten,c.b*schatten,1f);
     ringe[i][j]=Neu(pos,c,new Vector2(uf,j/(float)seg));
    }
   }
   for(int i=0;i<n-1;i++)for(int j=0;j<seg;j++){
    int j2=(j+1)%seg;
    int a=ringe[i][j],b=ringe[i][j2],c=ringe[i+1][j],d=ringe[i+1][j2];
    Dreieck(a,b,c);Dreieck(b,d,c);
   }
   int basis;
   if(anschlus>=0)basis=anschlus;
   else basis=Neu(bahn[0]-tan[0]*rad[0]*.18f,new Color(nass.r*.82f,nass.g*.82f,nass.b*.82f,1f),new Vector2(0f,.5f));
   for(int j=0;j<seg;j++){int j2=(j+1)%seg;Dreieck(basis,ringe[0][j2],ringe[0][j]);}
   Color endfarbe=Color.Lerp(trocken,new Color(.68f,.60f,.47f,1f),.35f);
   int spitze=Neu(bahn[n-1]+tan[n-1]*rad[n-1]*endVersatz,endfarbe,new Vector2(1f,.5f));
   for(int j=0;j<seg;j++){int j2=(j+1)%seg;Dreieck(spitze,ringe[n-1][j],ringe[n-1][j2]);}
   return new Griff{Ringe=ringe,Mitte=mitte,RadialU=us,RadialV=vs,Tangente=tan,Bahn=bahnenKopie(bahn),Rad=rad};
  }
  static Vector3[] bahnenKopie(Vector3[] b){var k=new Vector3[b.Length];Array.Copy(b,k,b.Length);return k;}
  public Netz Fertig(string name){
   int nv=P.Count;int[] idx=I.ToArray();
   Vector3[] nor=new Vector3[nv];
   for(int k=0;k+2<idx.Length;k+=3){
    int a=idx[k],b=idx[k+1],c=idx[k+2];
    Vector3 fn=Vector3.Cross(P[b]-P[a],P[c]-P[a]);
    nor[a]+=fn;nor[b]+=fn;nor[c]+=fn;
   }
   for(int i=0;i<nv;i++){
    Vector3 v=nor[i];float m=v.magnitude;
    if(!(m>1e-9f)||!Endlich(m))nor[i]=Vector3.up;else nor[i]=v/m;
   }
   Color32[] farb=new Color32[nv];
   for(int i=0;i<nv;i++)farb[i]=(Color32)C[i];
   return new Netz(P.ToArray(),nor,farb,T.ToArray(),idx);
  }
 }

 static Color Schattiere(Color c,float f){return new Color(c.r*f,c.g*f,c.b*f,1f);}
 static Vector3[] Bahn(int n,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
  var p=new Vector3[n];
  for(int i=0;i<n;i++){
   float t=i/(float)(n-1),u=1f-t;
   p[i]=a*(u*u*u)+b*(3f*u*u*t)+c*(3f*u*t*t)+d*(t*t*t);
  }
  return p;
 }
 static float[] Keil(int n,float start,float ende){
  var r=new float[n];
  for(int i=0;i<n;i++)r[i]=Lerp(start,ende,i/(float)(n-1));
  return r;
 }
 static Vector3 Begrenze(Vector3 p,float minX,float maxX,float minZ,float maxZ){
  return new Vector3(Clamp(p.x,minX,maxX),p.y,Clamp(p.z,minZ,maxZ));
 }

 // ---------- Motiv 0: flaches Wurzelgeflecht ----------
 static void BaueWurzelgeflecht(Bau b,ref Zufall r){
  float hoch=.64f,quer=1.05f;
  int n=8;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   rad[i]=.006f+.018f*Pow(Sin(u*PI),.55f)*r.F(.9f,1.08f);
   float x=Lerp(-.255f,.25f,u);
   float z=.02f*Sin(u*PI*1.7f+phase)+.012f*Sin(u*PI*3.1f);
   bahn[i]=new Vector3(x,rad[i]*hoch*.52f,z);
  }
  var haupt=b.Zweig(bahn,rad,5,Nassbraun,Wurzelhell,.78f,hoch,quer,-1,.45f);
  var griffe=new List<Griff>();
  int[] start={1,2,3,5,6};
  for(int k=0;k<5;k++){
   int st=start[k];
   Vector3 s=haupt.Mitte[st];
   float seite=(k%2==0?1f:-1f)*r.F(.25f,.95f);
   Vector3 dir=new Vector3(seite,0f,r.F(.45f,1f)).normalized;
   float len=r.F(.10f,.17f);
   Vector3 p0=s;
   Vector3 p1=s+dir*len*.4f+new Vector3(r.S(-.02f,.02f),0f,r.S(-.01f,.02f));
   Vector3 p2=s+dir*len*.78f+new Vector3(r.S(-.035f,.035f),0f,r.S(-.02f,.02f));
   Vector3 p3=s+dir*len+new Vector3(r.S(-.02f,.02f),0f,r.S(-.02f,.02f));
   p1=Begrenze(p1,-.265f,.265f,-.085f,.225f);
   p2=Begrenze(p2,-.265f,.265f,-.085f,.225f);
   p3=Begrenze(p3,-.265f,.265f,-.085f,.225f);
   if(p3.z<s.z+.045f)p3.z=Min(.225f,s.z+.06f);
   int m=6;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,r.F(.011f,.014f),.003f);
   for(int i=1;i<m;i++){bb[i].y=rb[i]*hoch*.52f;}
   int anker=haupt.Anker(st,dir);
   var g=b.Zweig(bb,rb,5,Wurzelbraun,Wurzelhell,.72f,hoch,quer,anker,.35f);
   griffe.Add(g);
  }
  for(int k=0;k<2;k++){
   var vater=griffe[k*2];
   int st=2;Vector3 s=vater.Mitte[st];
   float winkel=vater.Tangente[st].x>=0f?(k==0?.9f:-.9f):(k==0?-.9f:.9f);
   Vector3 dir=new Vector3(Sin(winkel)*.7f,0f,Cos(winkel)+.35f).normalized;
   float len=r.F(.055f,.085f);
   Vector3 p0=s;
   Vector3 p1=s+dir*len*.45f+new Vector3(r.S(-.01f,.01f),0f,r.S(-.01f,.01f));
   Vector3 p2=s+dir*len*.8f+new Vector3(r.S(-.015f,.015f),0f,r.S(-.015f,.015f));
   Vector3 p3=s+dir*len+new Vector3(r.S(-.012f,.012f),0f,r.S(-.012f,.012f));
   p1=Begrenze(p1,-.26f,.26f,-.085f,.225f);
   p2=Begrenze(p2,-.26f,.26f,-.085f,.225f);
   p3=Begrenze(p3,-.26f,.26f,-.085f,.225f);
   int m=4;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,.0058f,.0018f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.52f;
   b.Zweig(bb,rb,5,Wurzelbraun,Wurzelhell,.7f,hoch,quer,vater.Anker(st,dir),.3f);
  }
 }

 // ---------- Motiv 1: kleines Totholz ----------
 static void BaueTotholz(Bau b,ref Zufall r){
  float hoch=.82f,quer=1f;
  int n=9;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   float bauch=Sin(u*PI);
   rad[i]=Clamp(Lerp(.026f,.030f,u)+.010f*Pow(bauch,.8f),.024f,.042f)*r.F(.93f,1.05f);
   float x=Lerp(-.30f,.295f,u);
   float z=.016f*Sin(u*PI*1.6f+phase)+.008f*Sin(u*PI*3.4f+1.1f);
   bahn[i]=new Vector3(x,rad[i]*hoch*.58f,z);
  }
  var haupt=b.Zweig(bahn,rad,8,Nassbraun,Grauholz,.86f,hoch,quer,-1,-.55f);
  // Abgebrochener Seitenstummel ins Land.
  {
   int st=4;Vector3 s=haupt.Mitte[st];
   Vector3 dir=new Vector3(r.F(.15f,.55f),0f,1f).normalized;
   float len=r.F(.10f,.14f);
   Vector3 p0=s;
   Vector3 p1=s+dir*len*.4f+new Vector3(r.S(-.015f,.015f),0f,r.S(-.01f,.01f));
   Vector3 p2=s+dir*len*.8f+new Vector3(r.S(-.02f,.02f),0f,r.S(-.01f,.01f));
   Vector3 p3=s+dir*len+new Vector3(r.S(-.015f,.015f),0f,r.S(-.01f,.01f));
   p1=Begrenze(p1,-.29f,.29f,-.075f,.077f);
   p2=Begrenze(p2,-.29f,.29f,-.075f,.077f);
   p3=Begrenze(p3,-.29f,.29f,-.075f,.077f);
   int m=5;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,r.F(.013f,.015f),.005f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.58f;
   b.Zweig(bb,rb,6,Nassbraun,Grauholz,.85f,hoch,quer,haupt.Anker(st,dir),-.25f);
  }
  // Kleiner Splittstummel zur Wasserseite, bleibt innerhalb der Grundflaeche.
  {
   int st=2;Vector3 s=haupt.Mitte[st];
   Vector3 dir=new Vector3(r.F(.25f,.65f),0f,-1f).normalized;
   float len=r.F(.06f,.085f);
   Vector3 p0=s;
   Vector3 p1=s+dir*len*.5f+new Vector3(r.S(-.012f,.012f),0f,r.S(-.008f,.008f));
   Vector3 p2=s+dir*len*.85f+new Vector3(r.S(-.015f,.015f),0f,r.S(-.008f,.008f));
   Vector3 p3=s+dir*len+new Vector3(r.S(-.01f,.01f),0f,r.S(-.008f,.008f));
   p1=Begrenze(p1,-.29f,.29f,-.075f,.077f);
   p2=Begrenze(p2,-.29f,.29f,-.075f,.077f);
   p3=Begrenze(p3,-.29f,.29f,-.075f,.077f);
   int m=4;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,r.F(.009f,.011f),.0035f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.58f;
   b.Zweig(bb,rb,5,Nassbraun,Grauholz,.8f,hoch,quer,haupt.Anker(st,dir),-.2f);
  }
 }

 // ---------- Motiv 2: unterspuellte, aufgerollte Rinde ----------
 static void BaueUnterspuelteRinde(Bau b,ref Zufall r){
  const int nu=8,nv=6;
  float L=.44f;
  float R=r.F(.052f,.064f),d=.006f;
  float a0=Deg2Rad*r.F(-58f,-48f),a1=Deg2Rad*r.F(196f,212f);
  float yc=R*.78f-.004f,zc=.018f;
  float phase=r.F(0f,6.28f);
  float[] xA=new float[nv],xB=new float[nv];
  for(int j=0;j<nv;j++){
   float v=j/(float)(nv-1);
   xA[j]=-L*.5f+r.F(0f,.03f)+.012f*Sin(v*PI);
   xB[j]=L*.5f-r.F(0f,.04f)-.010f*Sin(v*PI*1.4f+phase);
  }
  int[,] aus=new int[nu,nv],inn=new int[nu,nv];
  for(int i=0;i<nu;i++){
   float u=i/(float)(nu-1);
   float zcU=zc+.016f*Sin(u*PI*1.4f+phase);
   float ycU=yc+.002f*Sin(u*PI*2f+phase*.5f);
   float rU=R*(1f+.07f*Sin(u*PI))*(1f-.09f*Abs(u-.5f)*2f);
   for(int j=0;j<nv;j++){
    float v=j/(float)(nv-1);
    float x=Lerp(xA[j],xB[j],u);
    float alpha=Lerp(a0,a1,v);
    float ca=Cos(alpha),sa=Sin(alpha);
    float oben=Clamp01(.5f+.5f*sa);
    Vector3 po=new Vector3(x,ycU+rU*sa,zcU+rU*ca);
    Vector3 pi=new Vector3(x,ycU+(rU-d)*sa,zcU+(rU-d)*ca);
    float tK=Clamp01(.18f+.45f*oben+.22f*Sin(u*PI*1.2f+phase)+.22f*(r.F()-.5f));
    Color co=Color.Lerp(RindeDunkel,BorkeAussen,tK);
    co=Schattiere(co,.76f+.24f*oben);
    float ti=Clamp01(.35f+.35f*(1f-oben)+.20f*(r.F()-.5f));
    Color ci=Color.Lerp(Schattiere(RindeHell,.78f),RindeHell,ti);
    aus[i,j]=b.Neu(po,co,new Vector2(u,v));
    inn[i,j]=b.Neu(pi,ci,new Vector2(u,v));
   }
  }
  for(int i=0;i<nu-1;i++)for(int j=0;j<nv-1;j++){
   float am=Lerp(a0,a1,(j+.5f)/(nv-1));
   Vector3 radial=new Vector3(0f,Sin(am),Cos(am));
   b.ViereckSoll(aus[i,j],aus[i+1,j],aus[i+1,j+1],aus[i,j+1],radial);
   b.ViereckSoll(inn[i,j],inn[i+1,j],inn[i+1,j+1],inn[i,j+1],-radial);
  }
  // Rand verbindet Aussen- und Innenflaeche zu einer geschlossenen Schale.
  var bi=new List<int>(2*(nu+nv));var bj=new List<int>(2*(nu+nv));
  for(int i=0;i<nu;i++){bi.Add(i);bj.Add(0);}
  for(int j=1;j<nv;j++){bi.Add(nu-1);bj.Add(j);}
  for(int i=nu-2;i>=0;i--){bi.Add(i);bj.Add(nv-1);}
  for(int j=nv-2;j>=1;j--){bi.Add(0);bj.Add(j);}
  int nb=bi.Count;
  for(int k=0;k<nb;k++){
   int k2=(k+1)%nb;
   int ip=bi[k],jp=bj[k],iq=bi[k2],jq=bj[k2];
   int op=aus[ip,jp],oq=aus[iq,jq],np=inn[ip,jp],nq=inn[iq,jq];
   Vector3 radialAussen=b.P[op]+b.P[oq]-b.P[np]-b.P[nq];
   Vector3 tang=b.P[oq]-b.P[op];
   Vector3 soll=Vector3.Cross(tang,radialAussen);
   if(soll.sqrMagnitude<1e-12f)continue;
   b.ViereckSoll(op,oq,nq,np,soll);
  }
 }

 // ---------- Motiv 3: abgelegter Ast ----------
 static void BaueAbgelegterAst(Bau b,ref Zufall r){
  float hoch=.80f,quer=1f;
  int n=9;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   rad[i]=Lerp(.017f,.0055f,Pow(u,.85f))*(1f+.08f*Sin(u*PI))*r.F(.92f,1.07f);
   float x=Lerp(-.28f,.27f,u);
   float z=-.02f+.045f*u+.026f*Sin(u*PI*1.5f+phase);
   bahn[i]=new Vector3(x,rad[i]*hoch*.55f,z);
  }
  var haupt=b.Zweig(bahn,rad,6,Nassbraun,Grauholz,.84f,hoch,quer,-1,-.35f);
  int[] start={2,5,4};
  Vector3[] roh={
   new Vector3(.45f,0f,.9f),
   new Vector3(.75f,0f,.45f),
   new Vector3(-.4f,0f,-.85f)
  };
  float[] len={.16f,.12f,.09f};
  float[] rstart={.008f,.0065f,.0055f};
  for(int k=0;k<3;k++){
   int st=start[k];Vector3 s=haupt.Mitte[st];
   Vector3 dir=new Vector3(roh[k].x+r.S(-.12f,.12f),0f,roh[k].z+r.S(-.12f,.12f)).normalized;
   float l=len[k]*r.F(.85f,1.12f);
   Vector3 p0=s;
   Vector3 p1=s+dir*l*.4f+new Vector3(r.S(-.02f,.02f),0f,r.S(-.02f,.02f));
   Vector3 p2=s+dir*l*.78f+new Vector3(r.S(-.03f,.03f),0f,r.S(-.02f,.02f));
   Vector3 p3=s+dir*l+new Vector3(r.S(-.02f,.02f),0f,r.S(-.015f,.015f));
   p1=Begrenze(p1,-.275f,.275f,-.075f,.155f);
   p2=Begrenze(p2,-.275f,.275f,-.075f,.155f);
   p3=Begrenze(p3,-.275f,.275f,-.075f,.155f);
   int m=k==2?4:5;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,rstart[k],.0022f);
   for(int i=1;i<m;i++){bb[i].y=rb[i]*hoch*.55f;}
   b.Zweig(bb,rb,5,Nassbraun,Grauholz,.82f,hoch,quer,haupt.Anker(st,dir),.35f);
  }
 }

 // ---------- Motiv 4: Zapfen mit Schuppen ----------
 static void BaueZapfen(Bau b,ref Zufall r){
  float hoch=.92f,quer=.92f;
  int n=8;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   rad[i]=.0055f+.0165f*Pow(Sin(PI*Pow(u,.8f)),.8f);
   float x=Lerp(-.052f,.056f,u);
   float z=.004f*Sin(u*PI*1.5f+phase);
   bahn[i]=new Vector3(x,rad[i]*hoch*.78f,z);
  }
  var koerper=b.Zweig(bahn,rad,7,ZapfenDunkel,ZapfenHell,.55f,hoch,quer,-1,.35f,.12f);
  int seg=7;
  for(int k=0;k<12;k++){
   int st=1+((k*5)/11);
   int j=(k*3+k/2)%seg;
   int anteil=koerper.Ringe[st][j];
   float a=2f*PI*j/seg;
   Vector3 radial=(koerper.RadialU[st]*Cos(a)+koerper.RadialV[st]*Sin(a)).normalized;
   Vector3 t=koerper.Tangente[st];
   Vector3 s=Vector3.Cross(t,radial);
   if(s.sqrMagnitude<1e-5f)s=Vector3.Cross(t,Vector3.up);
   s=s.normalized;
   Vector3 back=b.P[anteil];
   Vector3 c=back+radial*.0012f;
   float len=r.F(.015f,.019f),halfW=r.F(.0065f,.0085f),hoche=r.F(.0065f,.009f);
   Vector3 pl=c+s*halfW;
   Vector3 pf=c+t*len*.72f;
   Vector3 pr=c-s*halfW;
   Vector3 apex=c+radial*hoche-t*len*.18f+Vector3.up*.0015f;
   float oben=Clamp01(.5f+.5f*radial.y);
   Color cm=Color.Lerp(ZapfenDunkel,ZapfenHell,.35f+.25f*oben);
   Color ca=Color.Lerp(ZapfenHell,new Color(.68f,.52f,.28f,1f),.25f+.45f*oben);
   int il=b.Neu(pl,cm,new Vector2(.25f,.15f));
   int ifr=b.Neu(pf,cm,new Vector2(.95f,.5f));
   int ir=b.Neu(pr,cm,new Vector2(.25f,.85f));
   int ia=b.Neu(apex,ca,new Vector2(.55f,.5f));
   Vector3 zentrum=(back+pl+pf+pr)/4f+radial*(hoche*.35f);
   Vector3 nBase=-radial;
   b.DreieckSoll(anteil,il,ifr,nBase);
   b.DreieckSoll(anteil,ifr,ir,nBase);
   b.DreieckSoll(anteil,il,ia,((back+pl+apex)/3f-zentrum));
   b.DreieckSoll(il,ifr,ia,((pl+pf+apex)/3f-zentrum));
   b.DreieckSoll(ifr,ir,ia,((pf+pr+apex)/3f-zentrum));
   b.DreieckSoll(ir,anteil,ia,((pr+back+apex)/3f-zentrum));
  }
 }

 // ---------- Motiv 5: gestrandeter kleiner Zweig ----------
 static void BaueGestrandeterZweig(Bau b,ref Zufall r){
  float hoch=.80f,quer=1f;
  int n=9;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   rad[i]=Lerp(.0085f,.0032f,Pow(u,.9f))*(1f+.07f*Sin(u*PI*2f))*r.F(.93f,1.07f);
   float x=Lerp(-.23f,.23f,u);
   float z=.025f*Sin(u*PI*1.35f+phase)+.008f*Sin(u*PI*3.2f+phase*.5f);
   bahn[i]=new Vector3(x,rad[i]*hoch*.58f,z);
  }
  var haupt=b.Zweig(bahn,rad,5,Nassbraun,Grauholz,.86f,hoch,quer,-1,-.3f);
  int[] start={3,5};
  Vector3[] dirs={new Vector3(.55f,0f,.95f),new Vector3(-.5f,0f,-.8f)};
  float[] lens={.09f,.065f};
  for(int k=0;k<2;k++){
   int st=start[k];Vector3 s=haupt.Mitte[st];
   Vector3 dir=new Vector3(dirs[k].x+r.S(-.15f,.15f),0f,dirs[k].z+r.S(-.12f,.12f)).normalized;
   float l=lens[k]*r.F(.85f,1.12f);
   Vector3 p0=s;
   Vector3 p1=s+dir*l*.4f+new Vector3(r.S(-.012f,.012f),0f,r.S(-.01f,.01f));
   Vector3 p2=s+dir*l*.78f+new Vector3(r.S(-.018f,.018f),0f,r.S(-.012f,.012f));
   Vector3 p3=s+dir*l+new Vector3(r.S(-.012f,.012f),0f,r.S(-.01f,.01f));
   p1=Begrenze(p1,-.225f,.225f,-.06f,.082f);
   p2=Begrenze(p2,-.225f,.225f,-.06f,.082f);
   p3=Begrenze(p3,-.225f,.225f,-.06f,.082f);
   int m=4;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,k==0?.0038f:.0034f,.0016f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.58f;
   b.Zweig(bb,rb,5,Nassbraun,Grauholz,.84f,hoch,quer,haupt.Anker(st,dir),.3f);
  }
  for(int k=0;k<2;k++){
   int st=k==0?2:6;Vector3 s=haupt.Mitte[st];
   Vector3 dir=new Vector3(r.S(-.7f,.7f),r.F(.45f,.9f),r.S(-.6f,.6f)).normalized;
   float l=r.F(.011f,.016f);
   Vector3 p0=s;
   Vector3 p1=s+dir*(l*.55f);
   Vector3 p2=s+dir*(l*1.25f);
   int m=3;var bb=Bahn(m,p0,p1,p1,p2);var rb=Keil(m,.0031f,.0018f);
   bb[1].y=Max(bb[1].y,rb[1]*.6f);
   b.Zweig(bb,rb,5,Wurzelbraun,Wurzelhell,.7f,hoch,quer,haupt.Anker(st,dir),.45f);
  }
 }

 // ---------- Motiv 6: Wurzelknoten mit feinen Wurzeln ----------
 static void BaueWurzelknoten(Bau b,ref Zufall r){
  float hoch=.70f,quer=1.05f;
  int n=7;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   float bauch=Pow(Sin(u*PI),.65f);
   rad[i]=.016f+.029f*bauch*(1f+.10f*Sin(u*PI*4f+phase));
   rad[i]=Clamp(rad[i],.014f,.047f);
   float x=Lerp(-.105f,.105f,u);
   float z=.012f*Sin(u*PI*1.6f+phase);
   bahn[i]=new Vector3(x,rad[i]*hoch*.55f,z);
  }
  var haupt=b.Zweig(bahn,rad,7,Nassbraun,Wurzelbraun,.45f,hoch,quer,-1,.35f,.07f);
  var griffe=new List<Griff>();
  int[] start={1,2,3,4,5};
  for(int k=0;k<5;k++){
   int st=start[k];Vector3 s=haupt.Mitte[st];
   float winkel=r.F(-1.25f,1.25f)+(k==2?r.S(-.4f,.4f):0f);
   Vector3 dir=new Vector3(Sin(winkel),0f,Cos(winkel)).normalized;
   float len=r.F(.10f,.17f);
   Vector3 p0=s;
   Vector3 p1=s+dir*len*.4f+new Vector3(r.S(-.025f,.025f),0f,r.S(-.015f,.015f));
   Vector3 p2=s+dir*len*.78f+new Vector3(r.S(-.04f,.04f),0f,r.S(-.02f,.02f));
   Vector3 p3=s+dir*len+new Vector3(r.S(-.025f,.025f),0f,r.S(-.02f,.02f));
   p1=Begrenze(p1,-.21f,.21f,-.09f,.19f);
   p2=Begrenze(p2,-.21f,.21f,-.09f,.19f);
   p3=Begrenze(p3,-.21f,.21f,-.09f,.19f);
   int m=6;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,r.F(.011f,.014f),.0032f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.55f;
   var g=b.Zweig(bb,rb,5,Wurzelbraun,Wurzelhell,.72f,hoch,quer,haupt.Anker(st,dir),.32f);
   griffe.Add(g);
  }
  for(int k=0;k<2;k++){
   var vater=griffe[k==0?0:2];
   int st=2;Vector3 s=vater.Mitte[st];
   Vector3 bdir=new Vector3(vater.Tangente[st].x,vater.Tangente[st].y,vater.Tangente[st].z).normalized;
   Vector3 querDir=Vector3.Cross(Vector3.up,bdir);if(querDir.sqrMagnitude<1e-4f)querDir=Vector3.right;
   Vector3 dir=(bdir*.45f+(k==0?querDir:-querDir)*r.F(.6f,1f)+Vector3.forward*.35f).normalized;
   float len=r.F(.05f,.08f);
   Vector3 p0=s;
   Vector3 p1=s+dir*len*.45f+new Vector3(r.S(-.012f,.012f),0f,r.S(-.01f,.01f));
   Vector3 p2=s+dir*len*.8f+new Vector3(r.S(-.015f,.015f),0f,r.S(-.012f,.012f));
   Vector3 p3=s+dir*len+new Vector3(r.S(-.012f,.012f),0f,r.S(-.01f,.01f));
   p1=Begrenze(p1,-.205f,.205f,-.085f,.185f);
   p2=Begrenze(p2,-.205f,.205f,-.085f,.185f);
   p3=Begrenze(p3,-.205f,.205f,-.085f,.185f);
   int m=4;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,.0052f,.0018f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.55f;
   b.Zweig(bb,rb,5,Wurzelbraun,Wurzelhell,.7f,hoch,quer,vater.Anker(st,dir),.3f);
  }
 }

 // ---------- Motiv 7: Astgabel ----------
 static void BaueAstgabel(Bau b,ref Zufall r){
  float hoch=.80f,quer=1f;
  int n=5;var bahn=new Vector3[n];var rad=new float[n];
  float phase=r.F(0f,6.28f);
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   rad[i]=Lerp(.019f,.021f,u)*r.F(.94f,1.05f);
   float x=Lerp(-.255f,-.045f,u);
   float z=.018f*Sin(u*PI*1.3f+phase);
   bahn[i]=new Vector3(x,rad[i]*hoch*.58f,z);
  }
  var haupt=b.Zweig(bahn,rad,6,Nassbraun,Grauholz,.82f,hoch,quer,-1,-.4f);
  Vector3 s=haupt.Mitte[4];
  Vector3[] roh={
   new Vector3(.16f,0f,.105f),
   new Vector3(.24f,0f,-.035f)
  };
  for(int k=0;k<2;k++){
   Vector3 dir=new Vector3(roh[k].x,0f,roh[k].z).normalized;
   Vector3 ziel=s+dir*r.F(.27f,.30f);
   ziel=Begrenze(ziel,-.25f,.25f,-.07f,.13f);
   Vector3 p0=s;
   Vector3 p1=s+(ziel-s)*.36f+new Vector3(r.S(-.012f,.012f),0f,r.S(-.015f,.015f)*k);
   Vector3 p2=s+(ziel-s)*.72f+new Vector3(r.S(-.018f,.018f),0f,r.S(-.018f,.018f));
   Vector3 p3=ziel+new Vector3(r.S(-.012f,.012f),0f,r.S(-.012f,.012f));
   int m=7;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,k==0?.014f:.013f,.005f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.58f;
   b.Zweig(bb,rb,6,Nassbraun,Grauholz,.82f,hoch,quer,haupt.Anker(4,dir),.3f);
  }
  // Abgebrochener kurzer Seitenstummel an der Basis.
  {
   int st=1;Vector3 bs=haupt.Mitte[st];
   Vector3 dir=new Vector3(r.F(.25f,.6f),0f,-1f).normalized;
   float len=r.F(.055f,.075f);
   Vector3 p0=bs;
   Vector3 p1=bs+dir*len*.5f+new Vector3(r.S(-.01f,.01f),0f,r.S(-.006f,.006f));
   Vector3 p2=bs+dir*len*.85f+new Vector3(r.S(-.012f,.012f),0f,r.S(-.006f,.006f));
   Vector3 p3=bs+dir*len+new Vector3(r.S(-.008f,.008f),0f,r.S(-.006f,.006f));
   p1=Begrenze(p1,-.25f,.25f,-.075f,.135f);
   p2=Begrenze(p2,-.25f,.25f,-.075f,.135f);
   p3=Begrenze(p3,-.25f,.25f,-.075f,.135f);
   int m=4;var bb=Bahn(m,p0,p1,p2,p3);var rb=Keil(m,.007f,.003f);
   for(int i=1;i<m;i++)bb[i].y=rb[i]*hoch*.58f;
   b.Zweig(bb,rb,5,Nassbraun,Grauholz,.8f,hoch,quer,haupt.Anker(st,dir),.25f);
  }
 }

 // ---------- Statische Selbstpruefung (ohne Unity-Szene, ohne Fremdpaket) ----------
 // Prueft gleiche Saat (bitgleiche Arrays), gueltige Normalen, Grenzen, geschlossene zusammenhaengende
 // Netze, lange X-Achse, Erdung und die Auswahlgrenzen (kein Fels, kein See, kein Steilhang).
 public static bool Pruefe(out string fehler){
  fehler=null;
  for(int m=0;m<MaxMotive;m++){
   for(int v=0;v<Varianten;v++){
    var a=Baue(m,v);
    string f=PruefeNetz(a,m,v);
    if(f!=null){fehler=f;return false;}
    var b=Baue(m,v);
    if(!Gleich(a,b)){fehler="Gleiche Saat nicht deterministisch: "+m+" / "+v;return false;}
    var c=Form(m,v);
    if(!object.ReferenceEquals(c,Form(m,v+Varianten*5))){fehler="Formcacheschluessel: "+m+" / "+v;return false;}
    if(!Gleich(c,a)){fehler="Form ungleich direkter Erzeugung: "+m+" / "+v;return false;}
   }
  }
  // Auswahl: harte Ausschluesse.
  if(WaehleMotiv(0f,0f,7,.10f,.10f,.8f,.8f,.95f).Gueltig){fehler="Auswahl auf blankem Fels";return false;}
  if(WaehleMotiv(0f,0f,7,.10f,.90f,.8f,.8f,.10f).Gueltig){fehler="Auswahl auf Steilhang";return false;}
  if(WaehleMotiv(0f,0f,7,-.50f,.10f,.9f,.9f,.05f).Gueltig){fehler="Auswahl mitten im See";return false;}
  if(WaehleMotiv(0f,0f,7,.95f,.10f,.9f,.9f,.05f).Gueltig){fehler="Auswahl auf trockener Hochbank";return false;}
  if(WaehleMotiv(0f,0f,7,.10f,.10f,.05f,.9f,.05f).Gueltig){fehler="Auswahl bei Trockenheit";return false;}
  if(WaehleMotiv(0f,0f,7,.10f,.10f,.9f,.02f,.05f).Gueltig){fehler="Auswahl ohne Schlamm";return false;}
  if(WaehleMotiv(float.NaN,0f,7,.10f,.10f,.9f,.9f,.05f).Gueltig){fehler="Auswahl bei NaN";return false;}
  // Gleiche Eingabe liefert gleiche Auswahl.
  var p1=WaehleMotiv(12.34f,-56.78f,4711,.05f,.12f,.82f,.76f,.08f);
  var p2=WaehleMotiv(12.34f,-56.78f,4711,.05f,.12f,.82f,.76f,.08f);
  if(p1.Gueltig!=p2.Gueltig||p1.Motiv!=p2.Motiv||p1.Variante!=p2.Variante||p1.Groesse!=p2.Groesse||p1.Einsinken!=p2.Einsinken){
   fehler="Auswahl nicht deterministisch";return false;
  }
  // Gueltige Ufersituationen ueber mehrere Saaten und Biome: alle Motive kommen vor, Werte in Grenzen.
  int[] gefunden=new int[MaxMotive];int gueltig=0;
  for(int k=0;k<2048;k++){
   float x=(k%64)*1.37f+3.1f,y=((k/64)%32)*1.11f+2.7f;
   int saat=(k%5)*17+11;
   float h=.02f+.22f*((k*7)%13)/13f;
   float neig=.05f+.35f*((k*3)%11)/11f;
   float feuchte=.55f+.40f*((k*5)%7)/7f;
   float schlamm=.50f+.45f*((k*11)%9)/9f;
   float fels=.05f+.25f*((k*13)%5)/5f;
   var w=WaehleMotiv(x,y,saat,h,neig,feuchte,schlamm,fels);
   if(!w.Gueltig){if(w.Motiv!=-1){fehler="Ungueltige Auswahl mit Motiv";return false;}continue;}
   if(w.Motiv<0||w.Motiv>=MaxMotive||w.Variante<0||w.Variante>=Varianten||
      w.Groesse<.819f||w.Groesse>1.161f||w.Einsinken<.0059f||w.Einsinken>.0181f){
    fehler="Auswahlwerte ausserhalb der Grenzen";return false;
   }
   gefunden[w.Motiv]++;gueltig++;
  }
  if(gueltig<256){fehler="Auswahl zu selten gueltig: "+gueltig;return false;}
  for(int m=0;m<MaxMotive;m++)if(gefunden[m]==0){fehler="Motiv nie ausgewaehlt: "+m;return false;}
  // Erdung mit flacher und geneigter echter Gelaendehoehe.
  Vector3 fuss=new Vector3(5f,0f,-3f);
  var flach=Erden(MotivTotholz,1f,.01f,fuss,Vector3.right,Vector3.forward,(px,pz)=>2.5f);
  if(Abs(flach.y-2.49f)>1e-4f||flach.x!=5f||flach.z!=-3f){fehler="Erden flach";return false;}
  var schief=Erden(MotivTotholz,1f,.01f,fuss,Vector3.right,Vector3.forward,(px,pz)=>2f+.3f*pz);
  float erwartet=2f+.3f*(fuss.z+ZWasser[MotivTotholz])-.01f;
  if(Abs(schief.y-erwartet)>.001f){fehler="Erden geneigt";return false;}
  return true;
 }

 static string PruefeNetz(Netz n,int motiv,int saat){
  string p="Motiv "+motiv+" Saat "+saat+": ";
  if(n==null)return p+"null";
  int nv=n.EckenAnzahl;
  if(nv<8)return p+"zu wenige Ecken";
  if(nv>MaxEcken)return p+"zu viele Ecken "+nv;
  if(n.DreieckAnzahl>MaxDreiecke)return p+"zu viele Dreiecke "+n.DreieckAnzahl;
  if(n.Indizes.Length%3!=0)return p+"Indizes nicht durch drei";
  if(n.Normalen.Length!=nv||n.Farben.Length!=nv||n.Uv.Length!=nv)return p+"Arraylaengen";
  Vector3 lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
  Vector3 hi=new Vector3(float.MinValue,float.MinValue,float.MinValue);
  int naheBoden=0;
  for(int i=0;i<nv;i++){
   Vector3 e=n.Ecken[i],no=n.Normalen[i];Vector2 uv=n.Uv[i];
   if(!Endlich(e.x)||!Endlich(e.y)||!Endlich(e.z))return p+"Ecke nicht endlich";
   if(Abs(e.x)>.40f||e.z<-.30f||e.z>.30f||e.y<-.10f||e.y>.16f)return p+"Ecke ausserhalb der Grundmasse";
   if(!Endlich(no.x)||!Endlich(no.y)||!Endlich(no.z))return p+"Normale nicht endlich";
   float ml=no.magnitude;
   if(!(ml>.999f&&ml<1.001f))return p+"Normale nicht normiert";
   if(!Endlich(uv.x)||!Endlich(uv.y)||uv.x<0f||uv.x>1f||uv.y<0f||uv.y>1f)return p+"UV ausserhalb 0..1";
   if(n.Farben[i].a<200)return p+"Farbe zu transparent";
   lo=Vector3.Min(lo,e);hi=Vector3.Max(hi,e);
   if(e.y<=.012f)naheBoden++;
  }
  Vector3 groesse=hi-lo;
  if(!(groesse.x>groesse.y&&groesse.x>groesse.z))return p+"lange Achse nicht X";
  if(groesse.y>.14f)return p+"zu hoch";
  if(lo.y>.005f)return p+"Fuss nicht im Boden";
  if(naheBoden<4)return p+"zu wenig Bodenkontakt";
  if(!(n.Grenzen.size.x>0f&&n.Grenzen.size.y>0f&&n.Grenzen.size.z>0f))return p+"leere Grenzen";
  int[] eltern=new int[nv];
  for(int i=0;i<nv;i++)eltern[i]=i;
  int Wurzel(int a){while(eltern[a]!=a){eltern[a]=eltern[eltern[a]];a=eltern[a];}return a;}
  var kanten=new Dictionary<long,int>(n.Indizes.Length);
  bool[] benutzt=new bool[nv];
  float volumen=0f;
  for(int k=0;k<n.Indizes.Length;k+=3){
   int a=n.Indizes[k],b=n.Indizes[k+1],c=n.Indizes[k+2];
   if(a<0||b<0||c<0||a>=nv||b>=nv||c>=nv)return p+"Index ausserhalb";
   if(a==b||b==c||a==c)return p+"doppelter Index";
   benutzt[a]=benutzt[b]=benutzt[c]=true;
   Vector3 pa=n.Ecken[a],pb=n.Ecken[b],pc=n.Ecken[c];
   Vector3 fn=Vector3.Cross(pb-pa,pc-pa);
   float flaeche=fn.magnitude;
   if(!(flaeche>1e-10f)||!Endlich(flaeche))return p+"degeneriertes Dreieck";
   volumen+=Vector3.Dot(pa,Vector3.Cross(pb,pc))/6f;
   int ra=Wurzel(a),rb2=Wurzel(b),rc=Wurzel(c);
   if(ra!=rb2)eltern[rb2]=ra;
   if(ra!=rc)eltern[rc]=ra;
   long e1=Schluessel(a,b),e2=Schluessel(b,c),e3=Schluessel(c,a);
   kanten[e1]=kanten.TryGetValue(e1,out int z1)?z1+1:1;
   kanten[e2]=kanten.TryGetValue(e2,out int z2)?z2+1:1;
   kanten[e3]=kanten.TryGetValue(e3,out int z3)?z3+1:1;
  }
  for(int i=0;i<nv;i++)if(!benutzt[i])return p+"unbenutzte Ecke";
  foreach(var kv in kanten)if(kv.Value!=2)return p+"offene oder mehrfache Kante (Loch)";
  int r0=Wurzel(0);
  for(int i=1;i<nv;i++)if(Wurzel(i)!=r0)return p+"Netz nicht zusammenhaengend";
  if(!(volumen>1e-7f))return p+"Volumen nicht positiv";
  return null;
 }
 static long Schluessel(int a,int b){
  int lo=Min(a,b),hi=Max(a,b);
  unchecked{return ((long)lo<<32)|(uint)hi;}
 }
 static bool Gleich(Netz a,Netz b){
  if(a.Ecken.Length!=b.Ecken.Length||a.Normalen.Length!=b.Normalen.Length||
     a.Farben.Length!=b.Farben.Length||a.Uv.Length!=b.Uv.Length||a.Indizes.Length!=b.Indizes.Length)return false;
  for(int i=0;i<a.Ecken.Length;i++){
   if(a.Ecken[i].x!=b.Ecken[i].x||a.Ecken[i].y!=b.Ecken[i].y||a.Ecken[i].z!=b.Ecken[i].z)return false;
   if(a.Normalen[i].x!=b.Normalen[i].x||a.Normalen[i].y!=b.Normalen[i].y||a.Normalen[i].z!=b.Normalen[i].z)return false;
   if(a.Uv[i].x!=b.Uv[i].x||a.Uv[i].y!=b.Uv[i].y)return false;
   if(a.Farben[i].r!=b.Farben[i].r||a.Farben[i].g!=b.Farben[i].g||a.Farben[i].b!=b.Farben[i].b||a.Farben[i].a!=b.Farben[i].a)return false;
  }
  for(int i=0;i<a.Indizes.Length;i++)if(a.Indizes[i]!=b.Indizes[i])return false;
  return true;
 }
}
}
