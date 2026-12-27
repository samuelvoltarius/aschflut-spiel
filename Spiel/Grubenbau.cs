using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace Aschflut {
// Spielbarer Minenausbau (fiktive Aschflut-Regeln). Bergleute und Spieler nutzen dieselbe
// Akteur-ID-API. Welt x/z als Vector2, Unity-Raum Vector3(x,h,-z). Gespeichert wird in
// Weltkoordinaten Vector3(x,h,z). Material entsteht nur einmal aus endlichen Adern; Verbrauch
// und Lieferung werden erst beim Abschluss eines Arbeitsschritts gebucht (Abbruch ist folgenlos).
public enum GrubenStoff { Abraum=0, Eisenerz=1, Kupfererz=2, Silbererz=3, Quarz=4, Bergkristall=5 }
public enum GrubenAktion { Keine=0, Erkunden=1, Vortrieb=2, Stuetzen=3, Freilegen=4, Abbauen=5, Aufnehmen=6, Abtransportieren=7, Pumpen=8, Abzweigen=9 }
public enum GrubenGrund {
 Ok=0, Pausiert, UnbekannterAkteur, UnbekannteFront, FrontBelegt, AkteurBelegt, KeineGenehmigung, ZuWeit, Planende,
 StuetzungFehlt, NichtGestuetzt, KeinHolz, KeinWerkzeug, Erschoepft, Ueberlast, HaldeVoll, Naesse, Ueberflutet,
 AderImWeg, NichtErkundet, NichtFreigelegt, Leer, Flaechenkonflikt, Sperrflaeche, Ueberdeckung, ZuSteil, Winkel,
 KnotenAbstand, NichtAmMundloch, NichtsZuTun, UngueltigesZiel }

[Serializable] public class GrubenRegeln {
 public float grundwasserY=-1000f; public float gelaendeHoehe; public float zufluss=0.25f; public float abfluss=0.6f;
 public float naesseGrenze=4f; public float ueberflutung=9f; public float wasserMax=12f;
 public int haldeMax=12; public int tragMax=6; public float ermuedungMax=0.9f; public float ueberdeckung=2f;
}
[Serializable] public class GrubenKnoten { public int id; public Vector3 pos; public int ast; public int index; }
[Serializable] public class GrubenAst { public int id; public int von; public int nach; public List<Vector3> punkte=new List<Vector3>(); public int gestuetzt; public float wasser; }
[Serializable] public class GrubenFront {
 public int id; public int ast; public Vector2 richtung=Vector2.right; public float neigung; public int akteur=-1;
 public bool genehmigt; public int plan; public int[] halde=new int[6];
}
[Serializable] public class GrubenAder {
 public int id; public int stoff; public Vector3 pos; public int menge; public int start; public bool kluft; public int strang;
 public bool erkundet; public bool freigelegt;
 public GrubenAder Kopie(){ return (GrubenAder)MemberwiseClone(); }
}
[Serializable] public class GrubenAkteur {
 public int id; public Vector2 pos; public int front=-1; public float ermuedung; public int holz; public int werkzeug; public int schlag;
 public int[] trage=new int[6]; public int arbeit; public int arbeitZiel; public float arbeitZeit;
 public GrubenAkteur Kopie(){ var c=(GrubenAkteur)MemberwiseClone(); c.trage=(int[])trage.Clone(); return c; }
}
[Serializable] public class GrubenSave {
 public int version; public int saat; public Vector3 mundloch; public bool pause; public float regen; public float zeit;
 public int abraumErzeugt; public int[] geliefert=new int[6]; public int[] entnommen=new int[6];
 public GrubenRegeln regeln; public List<GrubenKnoten> knoten=new List<GrubenKnoten>(); public List<GrubenAst> aeste=new List<GrubenAst>();
 public List<GrubenFront> fronten=new List<GrubenFront>(); public List<GrubenAder> adern=new List<GrubenAder>();
 public List<GrubenAkteur> akteure=new List<GrubenAkteur>();
}
public sealed class GrubenAuftrag {
 public GrubenAktion aktion; public int front=-1; public int ziel=-1; public float grad;
 public static GrubenAuftrag Neu(GrubenAktion aktion,int front,int ziel,float grad){
  var a=new GrubenAuftrag(); a.aktion=aktion; a.front=front; a.ziel=ziel; a.grad=grad; return a;
 }
}
public sealed class GrubenErgebnis {
 public bool ok; public GrubenGrund grund; public string text=""; public bool fertig; public float fortschritt;
 public int stoff; public int menge; public int id=-1; public float flaeche; public int konflikt=-1; public float rest;
}
public sealed class GrubenSicht { public string art; public Vector3 pos; public int stoff; public int menge; }
public sealed class GrubenFortschritt {
 public float laenge; public int segmente; public int gestuetzt; public int fronten; public int genehmigt;
 public int abraumGeliefert; public int erzGeliefert; public int haldeGesamt; public float wasserMax; public int adernStart; public int adernRest;
}

public sealed class Grubenbau {
 public const int Version=1;
 public const float Breite=1.0f;      // halbe Gangbreite
 public const float Hoehe=2.2f;
 public const int MaxFrei=2;          // ungestuetzte Meter an der Front
 public const float Reichweite=4f;
 public const float MundlochNaehe=3f;
 public const float MaxSteil=0.15f;
 public const float MinAbstand=2.4f;
 public const float MinWinkel=50f;
 public const float MaxWinkel=130f;
 public const float MaxBogen=15f;
 public const int PlanMax=24;
 public const int WerkzeugSchlaege=40;
 public const float MaxTick=600f;

 GrubenSave s;
 // Von aussen gesetzt: Gelaendehoehe (Welt x/z) und belegte Flaechen (Mitte, Radius) wie Gebaeude oder Gewaesser.
 public Func<Vector2,float> Gelaende;
 public Func<Vector2,float,bool> Sperrflaeche;

 public Grubenbau(){ Neu(1,Vector2.zero,0f,Vector2.right,null); }

 sealed class GRng {
  uint z; public GRng(uint z0){ z=z0==0?2463534242u:z0; }
  public uint U(){ z^=z<<13; z^=z>>17; z^=z<<5; return z; }
  public float F(){ return (U()&0xFFFFFFu)/16777216f; }
  public float R(float a,float b){ return a+(b-a)*F(); }
  public int I(int a,int b){ return a+(int)(U()%(uint)(b-a+1)); }
 }
 static uint Hash(int saat,Vector2 m){
  unchecked {
   uint h=2166136261u;
   h=(h^(uint)saat)*16777619u; h=(h^(uint)Mathf.RoundToInt(m.x*10f))*16777619u; h=(h^(uint)Mathf.RoundToInt(m.y*10f))*16777619u;
   return h;
  }
 }

 // ---------- Aufbau ----------
 public void Neu(int saat,Vector2 mundloch,float hoehe,Vector2 richtung,GrubenRegeln regeln){
  if(richtung.sqrMagnitude<1e-6f) richtung=Vector2.right;
  richtung.Normalize();
  var R=new GRng(Hash(saat,mundloch));
  s=new GrubenSave(); s.version=Version; s.saat=saat; s.mundloch=new Vector3(mundloch.x,hoehe,mundloch.y);
  bool eigene=regeln==null;
  s.regeln=eigene?new GrubenRegeln():regeln;
  if(eigene) s.regeln.grundwasserY=hoehe-R.R(5f,8f);
  if(s.regeln.gelaendeHoehe<=hoehe) s.regeln.gelaendeHoehe=hoehe+6f;
  NeuerAst(s.mundloch,-1,0,0,richtung);
  float qa=R.R(4f,5.5f);
  Strang(R,mundloch,hoehe,richtung,(int)GrubenStoff.Eisenerz,R.R(5f,7.5f),R.R(2.3f,2.9f),7,2,4,false,0);
  Strang(R,mundloch,hoehe,richtung,(int)GrubenStoff.Quarz,qa,-R.R(2.9f,3.4f),5,1,3,true,1);
  Strang(R,mundloch,hoehe,richtung,(int)GrubenStoff.Bergkristall,qa+7f,-R.R(2.9f,3.4f),3,1,2,true,2);
  Strang(R,mundloch,hoehe,richtung,(int)GrubenStoff.Kupfererz,R.R(17f,20f),R.R(2.6f,3f),6,2,3,false,3);
  Strang(R,mundloch,hoehe,richtung,(int)GrubenStoff.Silbererz,R.R(28f,32f),-R.R(2.6f,3f),4,1,2,false,4);
 }
 void Strang(GRng R,Vector2 m,float y,Vector2 ax,int stoff,float an,float lat,int n,int mMin,int mMax,bool kluft,int strang){
  Vector2 q=new Vector2(-ax.y,ax.x); float w=0f;
  for(int i=0;i<n;i++){
   w=Mathf.Clamp(w+R.R(-0.4f,0.4f),-0.4f,0.4f);
   Vector2 p=m+ax*(an+i*1.4f)+q*(lat+w);
   var a=new GrubenAder(); a.id=s.adern.Count; a.stoff=stoff; a.pos=new Vector3(p.x,y+R.R(-0.4f,0.4f),p.y);
   a.menge=R.I(mMin,mMax); a.start=a.menge; a.kluft=kluft; a.strang=strang; s.adern.Add(a);
  }
 }
 // Legt Ast, Front und Endknoten gemeinsam an (gleiche Id). von<0: Mundloch-Knoten wird angelegt.
 int NeuerAst(Vector3 start,int von,int host,int index,Vector2 richtung){
  if(von<0){ var m=new GrubenKnoten(); m.id=s.knoten.Count; m.pos=start; m.ast=-1; m.index=0; s.knoten.Add(m); von=m.id; }
  var e=new GrubenKnoten(); e.id=s.knoten.Count; e.pos=start; e.ast=s.aeste.Count; e.index=-1; s.knoten.Add(e);
  var a=new GrubenAst(); a.id=s.aeste.Count; a.von=von; a.nach=e.id; a.punkte.Add(start); s.aeste.Add(a);
  var f=new GrubenFront(); f.id=a.id; f.ast=a.id; f.richtung=richtung; s.fronten.Add(f);
  return a.id;
 }

 // ---------- Speichern / Laden ----------
 public GrubenSave Speichern(){ return JsonUtility.FromJson<GrubenSave>(JsonUtility.ToJson(s)); }
 static int[] Arr(int[] a){ var r=new int[6]; if(a!=null) for(int i=0;i<r.Length&&i<a.Length;i++) r[i]=a[i]; return r; }
 // false = Stand unbrauchbar, der laufende Zustand bleibt unveraendert. Altstaende ohne neue Felder werden ergaenzt.
 public bool Laden(GrubenSave save){
  if(save==null||save.aeste==null||save.aeste.Count==0) return false;
  if(save.fronten==null||save.fronten.Count!=save.aeste.Count) return false;
  if(save.version>Version) return false;
  GrubenSave c=JsonUtility.FromJson<GrubenSave>(JsonUtility.ToJson(save));
  if(c==null) return false;
  if(c.knoten==null) c.knoten=new List<GrubenKnoten>();
  if(c.adern==null) c.adern=new List<GrubenAder>();
  if(c.akteure==null) c.akteure=new List<GrubenAkteur>();
  if(c.regeln==null){ c.regeln=new GrubenRegeln(); c.regeln.grundwasserY=c.mundloch.y-6f; }
  if(c.regeln.gelaendeHoehe<=c.mundloch.y) c.regeln.gelaendeHoehe=c.mundloch.y+6f;
  c.geliefert=Arr(c.geliefert); c.entnommen=Arr(c.entnommen);
  for(int i=0;i<c.aeste.Count;i++){
   var a=c.aeste[i]; var f=c.fronten[i];
   if(a.punkte==null) a.punkte=new List<Vector3>();
   if(a.punkte.Count==0) a.punkte.Add(c.mundloch);
   a.id=i; f.id=i; f.ast=i; f.halde=Arr(f.halde);
   if(f.richtung.sqrMagnitude<1e-6f) f.richtung=Vector2.right; else f.richtung.Normalize();
   if(a.gestuetzt<0) a.gestuetzt=0; if(a.gestuetzt>a.punkte.Count-1) a.gestuetzt=a.punkte.Count-1;
   if(a.nach<0||a.nach>=c.knoten.Count) return false;
  }
  for(int i=0;i<c.adern.Count;i++){ var d=c.adern[i]; d.id=i; if(d.stoff<1||d.stoff>5) return false; if(d.start<d.menge) d.start=d.menge; }
  for(int i=0;i<c.akteure.Count;i++){ var k=c.akteure[i]; k.trage=Arr(k.trage); if(k.front>=c.fronten.Count) k.front=-1; }
  // In Speicherformat 0 fehlt der Abgangszähler. Der Restbestand gilt als bereits ausgegeben.
  if(c.version==0 && (save.entnommen==null || save.entnommen.Length==0)){
   long[] rest=new long[6]; rest[0]=c.abraumErzeugt;
   foreach(var d in c.adern)rest[d.stoff]+=(long)d.start-d.menge;
   for(int m=0;m<6;m++){
    foreach(var f in c.fronten)rest[m]-=f.halde[m];
    foreach(var a in c.akteure)rest[m]-=a.trage[m];
    rest[m]-=c.geliefert[m];
    if(rest[m]<0||rest[m]>int.MaxValue)return false;
    c.entnommen[m]=(int)rest[m];
   }
  }
  var vorher=s; s=c;
  if(BilanzFehler()!=""){s=vorher;return false;}
  c.version=Version; return true;
 }

 // ---------- Zeit ----------
 public bool IstPausiert{ get{ return s.pause; } }
 public void Pause(bool an){ s.pause=an; }
 public void SetzeRegen(float v){ s.regen=Mathf.Clamp01(float.IsNaN(v)?0f:v); }
 public void Tick(float dt){
  if(s.pause||!(dt>0f)) return;
  if(dt>MaxTick) dt=MaxTick;
  int n=Mathf.Max(1,Mathf.CeilToInt(dt)); float h=dt/n;
  for(int i=0;i<n;i++) Schritt(h);
 }
 void Schritt(float h){
  var R=s.regeln; s.zeit+=h;
  for(int i=0;i<s.aeste.Count;i++){
   var a=s.aeste[i]; Vector3 e=Ende(a); float tief=R.grundwasserY-e.y;
   float zu=tief>0f?R.zufluss*Mathf.Min(1f,tief/2f)*(1f+s.regen):0f;
   int segs=a.punkte.Count-1; float steig=segs>0?(e.y-a.punkte[0].y)/segs:0f;
   float w=a.wasser+zu*h;
   if(steig>=0.02f) w-=R.abfluss*h;   // Gefaelle zum Mundloch: Wasser laeuft ab
   a.wasser=Mathf.Clamp(w,0f,R.wasserMax);
  }
  for(int i=0;i<s.akteure.Count;i++){ var k=s.akteure[i]; if(k.arbeit==0) k.ermuedung=Mathf.Max(0f,k.ermuedung-0.002f*h); }
 }

 // ---------- Akteure ----------
 GrubenAkteur Akt(int id){ for(int i=0;i<s.akteure.Count;i++) if(s.akteure[i].id==id) return s.akteure[i]; return null; }
 GrubenFront Fr(int id){ return id>=0&&id<s.fronten.Count?s.fronten[id]:null; }
 static Vector3 Ende(GrubenAst a){ return a.punkte[a.punkte.Count-1]; }
 static Vector2 XZ(Vector3 p){ return new Vector2(p.x,p.z); }
 public static Vector3 ZuUnity(Vector3 w){ return new Vector3(w.x,w.y,-w.z); }
 public bool Registriere(int id,Vector2 pos){ if(Akt(id)!=null) return false; var k=new GrubenAkteur(); k.id=id; k.pos=pos; s.akteure.Add(k); return true; }
 public bool SetzePosition(int id,Vector2 pos){ var k=Akt(id); if(k==null) return false; k.pos=pos; return true; }
 // Extern bereits aus dem Lager abgebucht; hier nur aufgenommen.
 public bool Gib(int id,int holz,int werkzeug){ var k=Akt(id); if(k==null||holz<0||werkzeug<0) return false; k.holz+=holz; k.werkzeug+=werkzeug; return true; }
 public GrubenAkteur Akteur(int id){ var k=Akt(id); return k==null?null:k.Kopie(); }
 public float Ermuedung(int id){ var k=Akt(id); return k==null?-1f:k.ermuedung; }
 public int Traglast(int id){ var k=Akt(id); return k==null?-1:Last(k); }
 static int Last(GrubenAkteur k){ int n=0; for(int i=0;i<k.trage.Length;i++) n+=k.trage[i]; return n; }
 public float Rast(int id,float dt){
  var k=Akt(id); if(k==null) return -1f;
  if(s.pause||!(dt>0f)) return k.ermuedung;
  k.arbeit=0; k.arbeitZiel=0; k.arbeitZeit=0f; k.ermuedung=Mathf.Max(0f,k.ermuedung-0.02f*dt); return k.ermuedung;
 }
 public void Abbruch(int id){ var k=Akt(id); if(k==null) return; k.arbeit=0; k.arbeitZiel=0; k.arbeitZeit=0f; }
 public bool Freigabe(int id){
  var k=Akt(id); if(k==null) return false;
  var f=Fr(k.front); if(f!=null&&f.akteur==id){ f.akteur=-1; f.genehmigt=false; }
  k.front=-1; Abbruch(id); return true;
 }
 // Rollenwechsel (NPC <-> Spieler): alles wandert, nichts wird kopiert. Der Zielakteur muss frei sein.
 public GrubenErgebnis Uebergabe(int von,int zu){
  var a=Akt(von); if(a==null) return E(GrubenGrund.UnbekannterAkteur,"Akteur "+von+" unbekannt");
  if(von==zu) return E(GrubenGrund.UngueltigesZiel,"gleicher Akteur");
  var b=Akt(zu);
  if(b==null){ Registriere(zu,a.pos); b=Akt(zu); }
  else if(b.front>=0||Last(b)>0) return E(GrubenGrund.AkteurBelegt,"Zielakteur "+zu+" ist nicht frei");
  Abbruch(von); Abbruch(zu);
  b.holz+=a.holz; b.werkzeug+=a.werkzeug; b.schlag+=a.schlag; b.ermuedung=Mathf.Max(a.ermuedung,b.ermuedung);
  for(int i=0;i<6;i++){ b.trage[i]+=a.trage[i]; a.trage[i]=0; }
  a.holz=0; a.werkzeug=0; a.schlag=0;
  var f=Fr(a.front); if(f!=null&&f.akteur==von){ f.akteur=zu; b.front=a.front; }
  a.front=-1;
  var e=E(GrubenGrund.Ok,"uebergeben"); e.id=zu; return e;
 }
 // Externe Lagerbuchung: liefert und zaehlt die am Mundloch abgelieferte Menge einmalig aus.
 public int NimmGeliefert(GrubenStoff stoff,int max){
  int i=(int)stoff; if(i<0||i>5||max<=0) return 0;
  int n=Mathf.Min(max,s.geliefert[i]); s.geliefert[i]-=n; s.entnommen[i]+=n; return n;
 }

 static GrubenErgebnis E(GrubenGrund g,string t){ var e=new GrubenErgebnis(); e.grund=g; e.ok=g==GrubenGrund.Ok; e.text=t; return e; }
 static bool Nah(GrubenAkteur k,Vector3 p){ return (k.pos-XZ(p)).sqrMagnitude<=Reichweite*Reichweite; }
 static int HaldeSumme(GrubenFront f){ int n=0; for(int i=0;i<f.halde.Length;i++) n+=f.halde[i]; return n; }
 public int HaldeSumme(int front){ var f=Fr(front); return f==null?0:HaldeSumme(f); }
 static bool HatSchlag(GrubenAkteur k,int n){ return k.schlag+k.werkzeug*WerkzeugSchlaege>=n; }
 static void Verbrauche(GrubenAkteur k,int n){
  while(n>0){
   if(k.schlag<=0){ if(k.werkzeug<=0) return; k.werkzeug--; k.schlag=WerkzeugSchlaege; }
   int t=Mathf.Min(k.schlag,n); k.schlag-=t; n-=t;
  }
 }

 // ---------- Abfragen ----------
 public int FrontAnzahl{ get{ return s.fronten.Count; } }
 public int AderAnzahl{ get{ return s.adern.Count; } }
 public GrubenAder Ader(int i){ return s.adern[i].Kopie(); }
 public Vector3 MundlochWelt{ get{ return s.mundloch; } }
 public Vector2 FrontPosition(int front){ var f=Fr(front); return f==null?Vector2.zero:XZ(Ende(s.aeste[f.ast])); }
 public Vector3 PunktWelt(int ast,int index){ return s.aeste[ast].punkte[index]; }
 public int PunktAnzahl(int ast){ return s.aeste[ast].punkte.Count; }
 public int Gestuetzt(int ast){ return s.aeste[ast].gestuetzt; }
 public float Wasser(int ast){ return s.aeste[ast].wasser; }
 public int FrontHalter(int front){ var f=Fr(front); return f==null?-1:f.akteur; }
 // Nur lesen: Boden im gebauten Gang an Welt x/z. Hoehe = Gangboden (Welt-h).
 public bool Boden(Vector2 xz,out float h){ int a; return Suche(xz,out h,out a); }
 bool Suche(Vector2 xz,out float h,out int ast){
  h=0f; ast=-1; float best=Breite-0.1f+1e-4f;
  for(int j=0;j<s.aeste.Count;j++){
   var p=s.aeste[j].punkte;
   for(int i=0;i<p.Count-1;i++){
    float t; float d=AbstandSeg(xz,XZ(p[i]),XZ(p[i+1]),out t);
    if(d<=best){ best=d; h=Mathf.Lerp(p[i].y,p[i+1].y,t); ast=j; }
   }
  }
  return ast>=0;
 }
 static float AbstandSeg(Vector2 p,Vector2 a,Vector2 b,out float t){
  Vector2 ab=b-a; float l=ab.sqrMagnitude; t=l<1e-8f?0f:Mathf.Clamp01(Vector2.Dot(p-a,ab)/l);
  return (p-(a+ab*t)).magnitude;
 }
 // Zulaessig: im Gang, nicht ueberflutet, nicht in einer gesperrten Flaeche.
 public bool ZulaessigePosition(Vector2 xz,out float boden){
  int a; if(!Suche(xz,out boden,out a)) return false;
  if(s.aeste[a].wasser>=s.regeln.ueberflutung) return false;
  if(Sperrflaeche!=null&&Sperrflaeche(xz,0.5f)) return false;
  return true;
 }
 float Gel(Vector2 p){ return Gelaende!=null?Gelaende(p):s.regeln.gelaendeHoehe; }
 public GrubenFortschritt Fortschritt(){
  var f=new GrubenFortschritt();
  for(int i=0;i<s.aeste.Count;i++){
   var a=s.aeste[i]; f.segmente+=a.punkte.Count-1; f.gestuetzt+=a.gestuetzt; f.wasserMax=Mathf.Max(f.wasserMax,a.wasser);
   if(s.fronten[i].genehmigt) f.genehmigt++; f.haldeGesamt+=HaldeSumme(s.fronten[i]);
  }
  f.laenge=f.segmente; f.fronten=s.fronten.Count; f.abraumGeliefert=s.geliefert[0];
  for(int i=1;i<6;i++) f.erzGeliefert+=s.geliefert[i];
  for(int i=0;i<s.adern.Count;i++){ f.adernStart+=s.adern[i].start; f.adernRest+=s.adern[i].menge; }
  return f;
 }
 // Sichtbare Objekte in Unity-Koordinaten: Stuetzen, Halden an der Front, Wasser, erkundete Adern, Lager am Mundloch.
 public void Sicht(List<GrubenSicht> ziel){
  ziel.Clear();
  for(int j=0;j<s.aeste.Count;j++){
   var a=s.aeste[j]; var f=s.fronten[j]; var e=Ende(a);
   for(int i=1;i<=a.gestuetzt&&i<a.punkte.Count;i++) Add(ziel,"Stuetze",a.punkte[i],0,1);
   Vector3 hp=new Vector3(e.x-f.richtung.x*0.7f,e.y,e.z-f.richtung.y*0.7f);
   for(int st=0;st<6;st++) if(f.halde[st]>0) Add(ziel,"Halde",hp,st,f.halde[st]);
   if(a.wasser>0.3f) Add(ziel,"Wasser",new Vector3(e.x,e.y+Mathf.Min(a.wasser,s.regeln.ueberflutung)*0.05f,e.z),0,Mathf.RoundToInt(a.wasser));
  }
  for(int i=0;i<s.adern.Count;i++){
   var d=s.adern[i]; if(!d.erkundet&&!d.freigelegt) continue;
   Add(ziel,d.freigelegt?(d.menge>0?"AderFrei":"AderLeer"):"AderErkundet",d.pos,d.stoff,d.menge);
  }
  for(int st=0;st<6;st++) if(s.geliefert[st]>0) Add(ziel,st==0?"Abraumhalde":"Erzlager",s.mundloch,st,s.geliefert[st]);
 }
 static void Add(List<GrubenSicht> l,string art,Vector3 w,int stoff,int menge){
  var x=new GrubenSicht(); x.art=art; x.pos=ZuUnity(w); x.stoff=stoff; x.menge=menge; l.Add(x);
 }

 // ---------- Geometrie ----------
 // Rahmen am Abzweig mit den realen Randpunkten des Hauptganges verbinden.
 static Vector3 Rand(List<Vector3> p,int i,int seite){
  var d=ZuUnity(p[Mathf.Min(p.Count-1,i+1)])-ZuUnity(p[Mathf.Max(0,i-1)]);
  return ZuUnity(p[i])+new Vector3(d.z,0,-d.x).normalized*Breite*seite;
 }
 static int Abseite(GrubenAst stamm,int i,GrubenAst ab){
  Vector3 quer=Rand(stamm.punkte,i,1)-Rand(stamm.punkte,i,-1);
  return Vector3.Dot(quer,ZuUnity(ab.punkte[1])-ZuUnity(ab.punkte[0]))>0?1:-1;
 }
 public void BauGeometrie(List<Vector3> v,List<int> t){
  v.Clear(); t.Clear();
  for(int j=0;j<s.aeste.Count;j++){
   var p=s.aeste[j].punkte; int n=p.Count; if(n<2) continue;
   var c=new Vector3[n][]; var mitte=new Vector3[n]; Vector3 fe=Vector3.forward;
   for(int i=0;i<n;i++){
    Vector3 d=i==0?p[1]-p[0]:(i==n-1?p[n-1]-p[n-2]:p[i+1]-p[i-1]);
    Vector3 fw=new Vector3(d.x,0f,-d.z); if(fw.sqrMagnitude<1e-8f) fw=Vector3.forward; fw.Normalize();
    if(i==n-1) fe=fw;
    Vector3 r=new Vector3(fw.z,0f,-fw.x); Vector3 P=ZuUnity(p[i]); mitte[i]=P;
    c[i]=new Vector3[]{ P-r*Breite, P-r*Breite+Vector3.up*Hoehe, P+r*Breite+Vector3.up*Hoehe, P+r*Breite };
   }
   var aussparung=new int[n];
   for(int aj=1;aj<s.aeste.Count;aj++){
    var neu=s.aeste[aj]; if(neu.punkte.Count<2)continue;
    var kn=s.knoten[neu.von];
    if(kn.ast!=j||kn.index<1||kn.index>=n-1)continue;
    var seite=Abseite(s.aeste[j],kn.index,neu);
    aussparung[kn.index-1]=aussparung[kn.index]=seite;
   }
   int beginn=0;
   if(j>0){
    var kn=s.knoten[s.aeste[j].von];var stamm=s.aeste[kn.ast];
    if(kn.index>=1&&kn.index<stamm.punkte.Count-1){
     int seite=Abseite(stamm,kn.index,s.aeste[j]);
     Vector3 l=Rand(stamm.punkte,kn.index-1,seite),r=Rand(stamm.punkte,kn.index+1,seite);
     if(Vector3.Dot(r-l,c[1][3]-c[1][0])<0){Vector3 sw=l;l=r;r=sw;}
     c[1]=new[]{l,l+Vector3.up*Hoehe,r+Vector3.up*Hoehe,r};
     mitte[1]=(l+r)*.5f;beginn=1;
    }
   }
   for(int i=beginn;i<n-1;i++){
    Vector3 ein=(mitte[i]+mitte[i+1])*0.5f+Vector3.up;
    Quad(v,t,c[i][0],c[i+1][0],c[i+1][3],c[i][3],ein);
    if(aussparung[i]!=-1)Quad(v,t,c[i][0],c[i+1][0],c[i+1][1],c[i][1],ein);
    Quad(v,t,c[i][1],c[i+1][1],c[i+1][2],c[i][2],ein);
    if(aussparung[i]!=1)Quad(v,t,c[i][3],c[i+1][3],c[i+1][2],c[i][2],ein);
   }
   Quad(v,t,c[n-1][0],c[n-1][1],c[n-1][2],c[n-1][3],mitte[n-1]-fe+Vector3.up);   // Ortsbrust
  }
 }
 // Vier eigene Ecken je Flaeche (harte Kanten); Windung zeigt zur Gangmitte "ein".
 static void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 ein){
  int o=v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
  Vector3 nrm=Vector3.Cross(b-a,c-a);
  if(Vector3.Dot(nrm,ein-a)>=0f){ t.Add(o); t.Add(o+1); t.Add(o+2); t.Add(o); t.Add(o+2); t.Add(o+3); }
  else { t.Add(o); t.Add(o+2); t.Add(o+1); t.Add(o); t.Add(o+3); t.Add(o+2); }
 }
 public Mesh BauMesh(){
  var v=new List<Vector3>(); var t=new List<int>(); BauGeometrie(v,t);
  var m=new Mesh(); m.name="Grubenbau";
  if(v.Count>60000) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
  m.SetVertices(v); m.SetTriangles(t,0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
 }

 // ---------- Genehmigung, Richtung ----------
 // Prueft Korridor ab Frontende: Sperrflaechen, Ueberdeckung, Abstand zu fremden Gaengen und fremden reservierten Flaechen.
 GrubenGrund Korridor(GrubenFront fr,Vector2 dir,float neig,int n,out int konflikt){
  konflikt=-1; var ast=s.aeste[fr.ast]; Vector3 p=Ende(ast); Vector2 start=XZ(ast.punkte[0]); int segs=ast.punkte.Count-1;
  if(Mathf.Abs(neig)>MaxSteil+1e-4f) return GrubenGrund.ZuSteil;
  for(int i=1;i<=n;i++){
   p=new Vector3(p.x+dir.x,p.y+neig,p.z+dir.y); Vector2 q=XZ(p);
   if(Sperrflaeche!=null&&Sperrflaeche(q,1.2f)) return GrubenGrund.Sperrflaeche;
   if(segs+i>3&&Gel(q)-(p.y+Hoehe)<s.regeln.ueberdeckung) return GrubenGrund.Ueberdeckung;
   if((q-start).magnitude<=3f) continue;
   for(int j=0;j<s.aeste.Count;j++){
    if(j==fr.ast) continue;
    var o=s.aeste[j]; Vector2 os=XZ(o.punkte[0]);
    for(int m=0;m<o.punkte.Count;m++) if(Nahe(p,o.punkte[m],os)){ konflikt=j; return GrubenGrund.Flaechenkonflikt; }
    var fo=s.fronten[j];
    if(fo.genehmigt){
     Vector3 r=Ende(o); int rest=fo.plan-(o.punkte.Count-1);
     for(int m=1;m<=rest;m++){ r=new Vector3(r.x+fo.richtung.x,r.y+fo.neigung,r.z+fo.richtung.y); if(Nahe(p,r,os)){ konflikt=j; return GrubenGrund.Flaechenkonflikt; } }
    }
   }
  }
  return GrubenGrund.Ok;
 }
 static bool Nahe(Vector3 p,Vector3 q,Vector2 qStart){
  if(Mathf.Abs(p.y-q.y)>=3f) return false;
  if((XZ(q)-qStart).magnitude<=3f) return false;
  return (XZ(p)-XZ(q)).magnitude<MinAbstand;
 }
 // Je Abbaufront ein Akteur: reserviert die naechsten 'meter' Meter als Flaeche.
 public GrubenErgebnis Genehmige(int akteur,int front,int meter){
  var k=Akt(akteur); if(k==null) return E(GrubenGrund.UnbekannterAkteur,"Akteur "+akteur+" unbekannt");
  if(s.pause) return E(GrubenGrund.Pausiert,"Pause");
  var fr=Fr(front); if(fr==null) return E(GrubenGrund.UnbekannteFront,"Front "+front+" unbekannt");
  if(fr.akteur>=0&&fr.akteur!=akteur) return E(GrubenGrund.FrontBelegt,"Front "+front+" gehoert Akteur "+fr.akteur);
  if(k.front>=0&&k.front!=front) return E(GrubenGrund.AkteurBelegt,"Akteur arbeitet schon an Front "+k.front);
  var ast=s.aeste[fr.ast];
  if(ast.wasser>=s.regeln.ueberflutung) return E(GrubenGrund.Ueberflutet,"Zutritt gesperrt: ueberflutet");
  if(!Nah(k,Ende(ast))) return E(GrubenGrund.ZuWeit,"Akteur ist nicht an der Front");
  meter=Mathf.Clamp(meter,1,PlanMax);
  int konflikt; GrubenGrund g=Korridor(fr,fr.richtung,fr.neigung,meter,out konflikt);
  if(g!=GrubenGrund.Ok){ var x=E(g,"Flaeche nicht freigegeben: "+g+(konflikt>=0?" mit Front "+konflikt:"")); x.konflikt=konflikt; return x; }
  fr.akteur=akteur; fr.genehmigt=true; fr.plan=ast.punkte.Count-1+meter; k.front=front;
  var e=E(GrubenGrund.Ok,"genehmigt"); e.id=front; e.menge=meter; e.flaeche=meter*2f*Breite; return e;
 }
 // Bogen bis 15 Grad je Aufruf, Neigung bis MaxSteil (flacher Abstieg: negativ).
 public GrubenErgebnis Lenke(int akteur,int front,float grad,float neigung){
  var k=Akt(akteur); if(k==null) return E(GrubenGrund.UnbekannterAkteur,"Akteur "+akteur+" unbekannt");
  if(s.pause) return E(GrubenGrund.Pausiert,"Pause");
  var fr=Fr(front); if(fr==null) return E(GrubenGrund.UnbekannteFront,"Front "+front+" unbekannt");
  if(fr.akteur>=0&&fr.akteur!=akteur) return E(GrubenGrund.FrontBelegt,"Front "+front+" gehoert Akteur "+fr.akteur);
  var ast=s.aeste[fr.ast];
  if(!Nah(k,Ende(ast))) return E(GrubenGrund.ZuWeit,"Akteur ist nicht an der Front");
  if(float.IsNaN(grad)||float.IsNaN(neigung)||Mathf.Abs(grad)>MaxBogen) return E(GrubenGrund.Winkel,"Bogen hoechstens "+MaxBogen+" Grad");
  if(Mathf.Abs(neigung)>MaxSteil) return E(GrubenGrund.ZuSteil,"Neigung hoechstens "+MaxSteil);
  Vector2 d=Drehe(fr.richtung,grad);
  int n=fr.genehmigt?Mathf.Max(1,fr.plan-(ast.punkte.Count-1)):4;
  int konflikt; GrubenGrund g=Korridor(fr,d,neigung,n,out konflikt);
  if(g!=GrubenGrund.Ok){ var x=E(g,"Richtung nicht frei: "+g); x.konflikt=konflikt; return x; }
  fr.richtung=d; fr.neigung=neigung; return E(GrubenGrund.Ok,"Richtung gesetzt");
 }
 static Vector2 Drehe(Vector2 v,float grad){
  float r=grad*Mathf.Deg2Rad; float c=Mathf.Cos(r),sn=Mathf.Sin(r);
  return new Vector2(v.x*c-v.y*sn,v.x*sn+v.y*c).normalized;
 }

 // ---------- Arbeit ----------
 static float Dauer(GrubenAktion a){
  switch(a){
   case GrubenAktion.Erkunden: return 5f; case GrubenAktion.Vortrieb: return 10f; case GrubenAktion.Stuetzen: return 4f;
   case GrubenAktion.Freilegen: return 5f; case GrubenAktion.Abbauen: return 4f; case GrubenAktion.Aufnehmen: return 1.5f;
   case GrubenAktion.Abtransportieren: return 3f; case GrubenAktion.Pumpen: return 4f; case GrubenAktion.Abzweigen: return 4f;
  }
  return 1f;
 }
 static float Rate(GrubenAktion a){
  switch(a){
   case GrubenAktion.Vortrieb: case GrubenAktion.Abbauen: return 0.006f;
   case GrubenAktion.Freilegen: case GrubenAktion.Pumpen: return 0.005f;
   case GrubenAktion.Stuetzen: case GrubenAktion.Abzweigen: return 0.004f;
   case GrubenAktion.Aufnehmen: case GrubenAktion.Abtransportieren: return 0.003f;
  }
  return 0.002f;
 }
 static int Kosten(GrubenAktion a){
  switch(a){
   case GrubenAktion.Vortrieb: return 4; case GrubenAktion.Freilegen: return 2;
   case GrubenAktion.Stuetzen: case GrubenAktion.Abbauen: case GrubenAktion.Pumpen: case GrubenAktion.Abzweigen: return 1;
  }
  return 0;
 }
 static int Schluessel(GrubenAuftrag a){ return a.front*4096+(a.ziel+1); }
 Vector3 Naechster(GrubenFront fr,GrubenAst ast){ Vector3 e=Ende(ast); return new Vector3(e.x+fr.richtung.x,e.y+fr.neigung,e.z+fr.richtung.y); }

 // dt<=0: reine Vorpruefung ohne Zustandsaenderung. dt>0: Arbeit bis hoechstens Abschluss dieses einen Schritts,
 // ungenutzte Zeit steht in rest. Wechselt der Auftrag, verfaellt der Zwischenstand.
 public GrubenErgebnis Arbeite(int akteur,GrubenAuftrag a,float dt){
  var k=Akt(akteur); if(k==null) return E(GrubenGrund.UnbekannterAkteur,"Akteur "+akteur+" unbekannt");
  if(s.pause) return E(GrubenGrund.Pausiert,"Pause");
  if(a==null||a.aktion==GrubenAktion.Keine) return E(GrubenGrund.UngueltigesZiel,"kein Auftrag");
  GrubenErgebnis e=Pruefe(k,a);
  bool gleich=k.arbeit==(int)a.aktion&&k.arbeitZiel==Schluessel(a);
  float dauer=Dauer(a.aktion);
  if(!e.ok){ return e; }
  if(!(dt>0f)){ e.fortschritt=gleich?k.arbeitZeit/dauer:0f; return e; }
  if(!gleich){ k.arbeit=(int)a.aktion; k.arbeitZiel=Schluessel(a); k.arbeitZeit=0f; }
  // Begrenzt auch lange Zeitschritte auf dieselbe verbleibende Kraft.
  float rate=Rate(a.aktion),restKraft=Mathf.Max(0f,s.regeln.ermuedungMax-k.ermuedung);
  float limit=rate>0f?restKraft/rate:float.MaxValue;
  float t=Mathf.Min(Mathf.Min(dt,dauer-k.arbeitZeit),limit);
  k.arbeitZeit+=t; k.ermuedung=t>=limit?s.regeln.ermuedungMax:Mathf.Min(1f,k.ermuedung+t*rate); e.rest=dt-t;
  if(k.arbeitZeit<dauer-1e-4f&&k.ermuedung>=s.regeln.ermuedungMax){
   var ab=E(GrubenGrund.Erschoepft,"Rast nötig");ab.fortschritt=k.arbeitZeit/dauer;ab.rest=e.rest;return ab;
  }
  if(k.arbeitZeit<dauer-1e-4f){ e.fortschritt=k.arbeitZeit/dauer; return e; }
  Vollende(k,a,e);
  k.arbeit=0; k.arbeitZiel=0; k.arbeitZeit=0f; e.fertig=true; e.fortschritt=1f; return e;
 }

 GrubenErgebnis Halter(GrubenFront fr,GrubenAkteur k){
  if(fr.genehmigt&&fr.akteur==k.id) return null;
  if(fr.akteur>=0&&fr.akteur!=k.id) return E(GrubenGrund.FrontBelegt,"Front "+fr.id+" gehoert Akteur "+fr.akteur);
  return E(GrubenGrund.KeineGenehmigung,"Front "+fr.id+" ist nicht genehmigt");
 }
 bool Erreichbar(GrubenAst ast,GrubenAder d){
  int n=ast.punkte.Count;
  for(int i=Mathf.Max(0,n-3);i<n;i++) if((ast.punkte[i]-d.pos).magnitude<=Reichweite) return true;
  return false;
 }

 // Alle Voraussetzungen, ohne etwas zu veraendern. Gleiche Regeln fuer Spieler und Bergleute.
 GrubenErgebnis Pruefe(GrubenAkteur k,GrubenAuftrag a){
  var R=s.regeln;
  if(a.aktion==GrubenAktion.Abtransportieren){
   if((k.pos-XZ(s.mundloch)).magnitude>MundlochNaehe) return E(GrubenGrund.NichtAmMundloch,"nur am Mundloch");
   if(Last(k)<=0) return E(GrubenGrund.NichtsZuTun,"nichts getragen");
   return E(GrubenGrund.Ok,"bereit");
  }
  if(Last(k)>=R.tragMax)return E(GrubenGrund.Ueberlast,"Erst abladen, dann weiterarbeiten");
  var fr=Fr(a.front); if(fr==null) return E(GrubenGrund.UnbekannteFront,"Front "+a.front+" unbekannt");
  var ast=s.aeste[fr.ast]; Vector3 end=Ende(ast); int segs=ast.punkte.Count-1;
  if(k.ermuedung>=R.ermuedungMax) return E(GrubenGrund.Erschoepft,"Akteur ist erschoepft");
  if(a.aktion!=GrubenAktion.Pumpen&&ast.wasser>=R.ueberflutung) return E(GrubenGrund.Ueberflutet,"ueberflutet, nur Pumpen");
  if(a.aktion!=GrubenAktion.Abzweigen&&!Nah(k,end)) return E(GrubenGrund.ZuWeit,"Akteur ist nicht an der Front");
  bool nass=ast.wasser>=R.naesseGrenze; GrubenErgebnis h;
  int kosten=Kosten(a.aktion);
  if(kosten>0&&!HatSchlag(k,kosten)) return E(GrubenGrund.KeinWerkzeug,"Werkzeug fehlt oder ist verbraucht");
  switch(a.aktion){
   case GrubenAktion.Erkunden: {
    int neu=0; for(int i=0;i<s.adern.Count;i++) if(!s.adern[i].erkundet&&(s.adern[i].pos-end).magnitude<=9f) neu++;
    if(neu==0) return E(GrubenGrund.NichtsZuTun,"nichts Neues in Reichweite");
    return E(GrubenGrund.Ok,"bereit");
   }
   case GrubenAktion.Vortrieb: {
    h=Halter(fr,k); if(h!=null) return h;
    if(nass) return E(GrubenGrund.Naesse,"Naessegefahr: erst abpumpen");
    if(segs>=fr.plan) return E(GrubenGrund.Planende,"reservierte Strecke ist aufgebraucht");
    if(segs-ast.gestuetzt>=MaxFrei) return E(GrubenGrund.StuetzungFehlt,"Stuetzen fehlen");
    if(HaldeSumme(fr)+2>R.haldeMax) return E(GrubenGrund.HaldeVoll,"Halde voll: erst abtransportieren");
    Vector3 np=Naechster(fr,ast); Vector3 mid=(end+np)*0.5f;
    if(Mathf.Abs(fr.neigung)>MaxSteil+1e-4f) return E(GrubenGrund.ZuSteil,"zu steil");
    if(Sperrflaeche!=null&&Sperrflaeche(XZ(np),1.2f)) return E(GrubenGrund.Sperrflaeche,"Flaeche belegt");
    if(segs+1>3&&Gel(XZ(np))-(np.y+Hoehe)<R.ueberdeckung) return E(GrubenGrund.Ueberdeckung,"zu wenig Ueberdeckung");
    for(int i=0;i<s.adern.Count;i++){
     var d=s.adern[i];
     if(d.menge>0&&(XZ(d.pos)-XZ(mid)).magnitude<1.3f&&Mathf.Abs(d.pos.y-mid.y)<1.8f) return E(GrubenGrund.AderImWeg,"Ader im Weg: erst abbauen");
    }
    return E(GrubenGrund.Ok,"bereit");
   }
   case GrubenAktion.Stuetzen: {
    h=Halter(fr,k); if(h!=null) return h;
    if(segs<=ast.gestuetzt) return E(GrubenGrund.NichtsZuTun,"alles gestuetzt");
    if(k.holz<1) return E(GrubenGrund.KeinHolz,"Stuetzholz fehlt");
    return E(GrubenGrund.Ok,"bereit");
   }
   case GrubenAktion.Freilegen: case GrubenAktion.Abbauen: {
    h=Halter(fr,k); if(h!=null) return h;
    if(a.ziel<0||a.ziel>=s.adern.Count) return E(GrubenGrund.UngueltigesZiel,"Ader unbekannt");
    var d=s.adern[a.ziel];
    if(!d.erkundet) return E(GrubenGrund.NichtErkundet,"Ader ist nicht erkundet");
    if(d.menge<=0) return E(GrubenGrund.Leer,"Abschnitt ist erschoepft");
    if(nass) return E(GrubenGrund.Naesse,"Naessegefahr: erst abpumpen");
    if(!Erreichbar(ast,d)) return E(GrubenGrund.ZuWeit,"Ader ausser Reichweite");
    if(a.aktion==GrubenAktion.Freilegen){ if(d.freigelegt) return E(GrubenGrund.NichtsZuTun,"schon freigelegt"); }
    else {
     if(!d.freigelegt) return E(GrubenGrund.NichtFreigelegt,"Ader ist nicht freigelegt");
     if(HaldeSumme(fr)+1>R.haldeMax) return E(GrubenGrund.HaldeVoll,"Halde voll: erst abtransportieren");
    }
    return E(GrubenGrund.Ok,"bereit");
   }
   case GrubenAktion.Aufnehmen: {
    if(HaldeSumme(fr)<=0) return E(GrubenGrund.NichtsZuTun,"Halde leer");
    
    return E(GrubenGrund.Ok,"bereit");
   }
   case GrubenAktion.Pumpen: {
    if(ast.wasser<=0.05f) return E(GrubenGrund.NichtsZuTun,"kein Wasser");
    return E(GrubenGrund.Ok,"bereit");
   }
   case GrubenAktion.Abzweigen: {
    int idx=a.ziel;
    if(idx<1||idx>=segs) return E(GrubenGrund.UngueltigesZiel,"Abzweigpunkt ausserhalb des Gangs");
    if(idx>ast.gestuetzt) return E(GrubenGrund.NichtGestuetzt,"Abzweigpunkt ist nicht gestuetzt");
    float w=Mathf.Abs(a.grad);
    if(float.IsNaN(w)||w<MinWinkel||w>MaxWinkel) return E(GrubenGrund.Winkel,"Winkel "+MinWinkel+" bis "+MaxWinkel+" Grad");
    if(nass) return E(GrubenGrund.Naesse,"Naessegefahr: erst abpumpen");
    Vector3 pt=ast.punkte[idx];
    if((k.pos-XZ(pt)).magnitude>Reichweite) return E(GrubenGrund.ZuWeit,"Akteur ist nicht am Abzweigpunkt");
    for(int i=0;i<s.knoten.Count;i++){
     var kn=s.knoten[i]; if(kn.index<0) continue;
     bool zunah;
     if(kn.ast==ast.id) zunah=Mathf.Abs(kn.index-idx)<3;
     else zunah=(XZ(kn.pos)-XZ(pt)).magnitude<3f&&Mathf.Abs(kn.pos.y-pt.y)<3f;
     if(zunah) return E(GrubenGrund.KnotenAbstand,"zu nah an Knoten "+kn.id);
    }
    return E(GrubenGrund.Ok,"bereit");
   }
  }
  return E(GrubenGrund.UngueltigesZiel,"unbekannte Aktion");
 }

 void Vollende(GrubenAkteur k,GrubenAuftrag a,GrubenErgebnis e){
  var fr=a.front>=0&&a.front<s.fronten.Count?s.fronten[a.front]:null;
  GrubenAst ast=fr!=null?s.aeste[fr.ast]:null;
  Verbrauche(k,Kosten(a.aktion));
  switch(a.aktion){
   case GrubenAktion.Erkunden: {
    Vector3 end=Ende(ast); int n=0;
    for(int i=0;i<s.adern.Count;i++) if(!s.adern[i].erkundet&&(s.adern[i].pos-end).magnitude<=9f){ s.adern[i].erkundet=true; n++; }
    e.menge=n; e.text="erkundet: "+n+" Abschnitte"; break;
   }
   case GrubenAktion.Vortrieb: {
    Vector3 np=Naechster(fr,ast); ast.punkte.Add(np); s.knoten[ast.nach].pos=np;
    fr.halde[0]+=2; s.abraumErzeugt+=2; e.stoff=0; e.menge=2; e.text="Meter "+(ast.punkte.Count-1)+" aufgefahren"; break;
   }
   case GrubenAktion.Stuetzen: {
    k.holz--; ast.gestuetzt++; e.menge=1; e.text="gestuetzt bis Meter "+ast.gestuetzt; break;
   }
   case GrubenAktion.Freilegen: { s.adern[a.ziel].freigelegt=true; e.stoff=s.adern[a.ziel].stoff; e.text="Ader freigelegt"; break; }
   case GrubenAktion.Abbauen: {
    var d=s.adern[a.ziel]; d.menge--; fr.halde[d.stoff]++; e.stoff=d.stoff; e.menge=1; e.text="Erz geloest, Rest "+d.menge; break;
   }
   case GrubenAktion.Aufnehmen: {
    int nimm=Mathf.Min(2,s.regeln.tragMax-Last(k)); int got=0;
    for(int st=5;st>=0&&nimm>0;st--) while(fr.halde[st]>0&&nimm>0){ fr.halde[st]--; k.trage[st]++; nimm--; got++; e.stoff=st; }
    e.menge=got; e.text="aufgenommen: "+got; break;
   }
   case GrubenAktion.Abtransportieren: {
    int n=0; for(int st=0;st<6;st++){ s.geliefert[st]+=k.trage[st]; n+=k.trage[st]; k.trage[st]=0; }
    e.menge=n; e.text="abgeliefert: "+n; break;
   }
   case GrubenAktion.Pumpen: { ast.wasser=Mathf.Max(0f,ast.wasser-2f); e.text="abgepumpt, Rest "+ast.wasser; break; }
   case GrubenAktion.Abzweigen: {
    Vector3 pt=ast.punkte[a.ziel]; Vector3 vor=ast.punkte[a.ziel-1];
    Vector2 head=new Vector2(pt.x-vor.x,pt.z-vor.z); head=head.sqrMagnitude<1e-8f?fr.richtung:head.normalized;
    var kn=new GrubenKnoten(); kn.id=s.knoten.Count; kn.pos=pt; kn.ast=ast.id; kn.index=a.ziel; s.knoten.Add(kn);
    int neu=NeuerAst(pt,kn.id,ast.id,a.ziel,Drehe(head,a.grad));
    e.id=neu; e.text="Abzweig, neue Front "+neu; break;
   }
  }
 }

 // ---------- Pruefung ----------
 // Summenkontrolle: ausgegebenes Erz = Halden + Traglast + Lager; nie mehr entnommen als vorhanden.
 public string BilanzFehler(){
  var da=new int[6]; var st=new int[6]; var rest=new int[6];
  for(int i=0;i<s.adern.Count;i++){
   var a=s.adern[i]; if(a.menge<0||a.menge>a.start) return "Ader "+i+" ausserhalb 0.."+a.start;
   st[a.stoff]+=a.start; rest[a.stoff]+=a.menge;
  }
  for(int i=0;i<s.fronten.Count;i++) for(int m=0;m<6;m++){ if(s.fronten[i].halde[m]<0) return "Halde negativ"; da[m]+=s.fronten[i].halde[m]; }
  for(int i=0;i<s.akteure.Count;i++) for(int m=0;m<6;m++){ if(s.akteure[i].trage[m]<0) return "Trage negativ"; da[m]+=s.akteure[i].trage[m]; }
  for(int m=0;m<6;m++){
   if(s.geliefert[m]<0) return "Lager negativ";
   da[m]+=s.geliefert[m]+s.entnommen[m];
   if(m>0&&st[m]-rest[m]!=da[m]) return "Stoff "+m+": gewonnen "+(st[m]-rest[m])+" aber verbucht "+da[m];
  }
  if(da[0]!=s.abraumErzeugt) return "Abraum "+da[0]+" statt "+s.abraumErzeugt;
  return "";
 }

 static void Pf(bool ok,string was){ if(!ok) throw new InvalidOperationException("Grubenbau.Pruefen: "+was); }
 static GrubenErgebnis Tu(Grubenbau g,int id,GrubenAktion a,int front,int ziel,float grad){
  if(g.Ermuedung(id)>0.7f) g.Rast(id,30f);
  var au=GrubenAuftrag.Neu(a,front,ziel,grad); GrubenErgebnis e=null;
  for(int i=0;i<40;i++){ e=g.Arbeite(id,au,2f); if(!e.ok||e.fertig) break; }
  return e;
 }
 static void An(Grubenbau g,int id,int front){ g.SetzePosition(id,g.FrontPosition(front)); }
 static void Abfuhr(Grubenbau g,int id,int front){
  for(int guard=0;guard<60&&(g.HaldeSumme(front)>0||g.Traglast(id)>0);guard++){
   An(g,id,front);
   var e=g.HaldeSumme(front)>0?Tu(g,id,GrubenAktion.Aufnehmen,front,-1,0f):null;
   if(e==null||e.grund==GrubenGrund.Ueberlast){
    g.SetzePosition(id,XZ(g.MundlochWelt));
    Pf(Tu(g,id,GrubenAktion.Abtransportieren,-1,-1,0f).ok,"Abtransport");
    continue;
   }
   Pf(e.ok,"Aufnehmen "+e.grund);
  }
  g.SetzePosition(id,XZ(g.MundlochWelt)); if(g.Traglast(id)>0) Pf(Tu(g,id,GrubenAktion.Abtransportieren,-1,-1,0f).ok,"Abtransport Rest");
  An(g,id,front);
 }
 static void Meter(Grubenbau g,int id,int front){
  An(g,id,front);
  var e=Tu(g,id,GrubenAktion.Vortrieb,front,-1,0f);
  if(e.grund==GrubenGrund.HaldeVoll){ Abfuhr(g,id,front); e=Tu(g,id,GrubenAktion.Vortrieb,front,-1,0f); }
  Pf(e.ok&&e.fertig,"Vortrieb "+e.grund);
  e=Tu(g,id,GrubenAktion.Stuetzen,front,-1,0f); Pf(e.ok&&e.fertig,"Stuetzen "+e.grund);
 }

 // Kleine numerische Selbstpruefung: Welt, Genehmigung, Vortrieb, Erz, Wasser, Abbruch, Speichern, Rollenwechsel, Mesh.
 public static string Pruefen(){
  int n=0; Vector2 mu=new Vector2(100f,50f);
  var g=new Grubenbau(); g.Neu(7,mu,12f,new Vector2(1f,0f),null);
  var g2=new Grubenbau(); g2.Neu(7,mu,12f,new Vector2(1f,0f),null);
  var g3=new Grubenbau(); g3.Neu(7,new Vector2(300f,-40f),9f,new Vector2(0f,1f),null);
  // Welt: stabil je Saat, endlich, zusammenhaengend, Silber seltener als Eisen, Kluefte
  Pf(g.AderAnzahl==25&&g2.AderAnzahl==25,"Aderzahl"); n++;
  bool gleich=true; for(int i=0;i<g.AderAnzahl;i++) if((g.Ader(i).pos-g2.Ader(i).pos).sqrMagnitude>1e-8f||g.Ader(i).menge!=g2.Ader(i).menge) gleich=false;
  Pf(gleich,"Saat nicht stabil"); n++;
  Pf((g.Ader(0).pos-g.MundlochWelt-(g3.Ader(0).pos-g3.MundlochWelt)).magnitude>0.01f,"Startpunkt aendert Lage nicht"); n++;
  int[] sum=new int[6]; bool zus=true, kl=true;
  for(int i=0;i<g.AderAnzahl;i++){
   var a=g.Ader(i); sum[a.stoff]+=a.start;
   if(i>0&&g.Ader(i-1).strang==a.strang&&(g.Ader(i-1).pos-a.pos).magnitude>2f) zus=false;
   bool soll=a.stoff==(int)GrubenStoff.Quarz||a.stoff==(int)GrubenStoff.Bergkristall; if(a.kluft!=soll) kl=false;
  }
  Pf(zus,"Ader nicht zusammenhaengend"); Pf(kl,"Kluftmaterial"); Pf(sum[3]>0&&sum[3]<sum[1],"Silber nicht seltener"); n+=3;
  Pf(g.BilanzFehler()=="","Bilanz Start: "+g.BilanzFehler()); n++;
  // Akteure beider Rollen
  Pf(g.Registriere(1,XZ(g.MundlochWelt))&&g.Registriere(1001,XZ(g.MundlochWelt))&&g.Registriere(3,XZ(g.MundlochWelt)),"Registrierung");
  Pf(!g.Registriere(1,Vector2.zero),"Doppelte ID"); n++;
  g.Gib(1,30,4); g.Gib(1001,12,2); g.Gib(3,6,1);
  var e=Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f);
  Pf(e.grund==GrubenGrund.KeineGenehmigung,"Vortrieb ohne Genehmigung: "+e.grund); n++;
  e=g.Genehmige(1,0,16); Pf(e.ok&&e.flaeche>31f&&e.flaeche<33f,"Genehmigung "+e.grund); n++;
  e=g.Genehmige(1001,0,5); Pf(e.grund==GrubenGrund.FrontBelegt,"zweiter Akteur an Front: "+e.grund); n++;
  e=Tu(g,1001,GrubenAktion.Vortrieb,0,-1,0f); Pf(e.grund==GrubenGrund.FrontBelegt,"fremder Vortrieb: "+e.grund); n++;
  // dt0 aendert nichts
  string vor=JsonUtility.ToJson(g.Speichern());
  e=g.Arbeite(1,GrubenAuftrag.Neu(GrubenAktion.Vortrieb,0,-1,0f),0f); Pf(e.ok&&!e.fertig,"dt0"); g.Tick(0f); g.Tick(-3f); g.Tick(float.NaN);
  Pf(JsonUtility.ToJson(g.Speichern())==vor,"dt0 hat Zustand veraendert"); n++;
  // Vortrieb mit Stuetzenpflicht und Verbrauch
  Pf(Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f).fertig,"Meter 1");
  Pf(Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f).fertig,"Meter 2");
  e=Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f); Pf(e.grund==GrubenGrund.StuetzungFehlt,"Stuetzung: "+e.grund); n++;
  GrubenAkteur k0=g.Akteur(1); int h0=k0.holz, w0=k0.schlag+k0.werkzeug*WerkzeugSchlaege;
  Pf(Tu(g,1,GrubenAktion.Stuetzen,0,-1,0f).fertig,"Stuetzen");
  GrubenAkteur k1=g.Akteur(1); Pf(k1.holz==h0-1&&k1.schlag+k1.werkzeug*WerkzeugSchlaege==w0-1,"Verbrauch Stuetzen"); n++;
  Pf(Tu(g,1,GrubenAktion.Stuetzen,0,-1,0f).fertig,"Stuetzen 2");
  Pf(g.HaldeSumme(0)==4&&g.BilanzFehler()=="","Abraumhalde"); n++;
  for(int i=0;i<10;i++){ Meter(g,1,0); if(i==4) Pf(g.BilanzFehler()=="","Bilanz im Vortrieb"); }
  Pf(g.PunktAnzahl(0)-1==12&&g.Gestuetzt(0)==12,"Laenge/Stuetzung"); n++;
  // Halde voll sperrt, Ueberlast beim Tragen
  An(g,1,0); Abfuhr(g,1,0); Pf(g.HaldeSumme(0)==0&&g.Traglast(1)==0,"Abfuhr"); n++;
  Pf(g.Fortschritt().abraumGeliefert==24&&g.NimmGeliefert(GrubenStoff.Abraum,100)==24&&g.NimmGeliefert(GrubenStoff.Abraum,100)==0,"Abraum einmal entnommen"); n++;
  // Erz: erkunden, freilegen, abbauen, abtransportieren
  GrubenAder best=null; float bd=1e9f; Vector3 fe=g.PunktWelt(0,g.PunktAnzahl(0)-1);
  for(int i=0;i<g.AderAnzahl;i++){ var a=g.Ader(i); if(a.stoff!=1) continue; float d=(a.pos-fe).magnitude; if(d<bd&&d<=9f){ bd=d; best=a; } }
  Pf(best!=null,"keine Eisenader in Reichweite");
  e=Tu(g,1,GrubenAktion.Freilegen,0,best.id,0f); Pf(e.grund==GrubenGrund.NichtErkundet,"vor Erkunden: "+e.grund); n++;
  An(g,1,0); e=Tu(g,1,GrubenAktion.Erkunden,0,-1,0f); Pf(e.ok&&e.menge>0,"Erkunden"); n++;
  e=Tu(g,1,GrubenAktion.Abbauen,0,best.id,0f); Pf(e.grund==GrubenGrund.NichtFreigelegt||e.grund==GrubenGrund.ZuWeit,"vor Freilegen: "+e.grund);
  // eine in Reichweite liegende Eisenader waehlen
  best=null; bd=1e9f;
  for(int i=0;i<g.AderAnzahl;i++){ var a=g.Ader(i); if(a.stoff!=1||!a.erkundet) continue; float d=(a.pos-fe).magnitude; if(d<bd){ bd=d; best=a; } }
  Pf(best!=null&&bd<Reichweite,"Eisenader nicht erreichbar "+bd);
  e=Tu(g,1,GrubenAktion.Freilegen,0,best.id,0f); Pf(e.ok&&e.fertig,"Freilegen "+e.grund);
  int units=best.start;
  for(int guard=0;guard<30&&g.Ader(best.id).menge>0;guard++){
   An(g,1,0); e=Tu(g,1,GrubenAktion.Abbauen,0,best.id,0f);
   if(e.grund==GrubenGrund.HaldeVoll){ Abfuhr(g,1,0); continue; }
   Pf(e.ok&&e.fertig&&e.stoff==1,"Abbauen "+e.grund);
  }
  Pf(g.Ader(best.id).menge==0&&g.BilanzFehler()=="","Ader leer/Bilanz"); n++;
  Abfuhr(g,1,0);
  Pf(g.NimmGeliefert(GrubenStoff.Eisenerz,99)==units&&g.NimmGeliefert(GrubenStoff.Eisenerz,99)==0,"Erz genau einmal"); n++;
  e=Tu(g,1,GrubenAktion.Abbauen,0,best.id,0f); Pf(e.grund==GrubenGrund.Leer,"Neufuellung: "+e.grund);
  int restVor=g.Fortschritt().adernRest; g.Tick(5000f); Pf(g.Fortschritt().adernRest==restVor&&g.Ader(best.id).menge==0,"Ader fuellt sich auf"); n++;
  Pf(g.BilanzFehler()=="","Bilanz nach Erz: "+g.BilanzFehler());
  // Ueberlast beim Tragen
  g.Gib(1,0,0); An(g,1,0);
  for(int i=0;i<4;i++) Meter(g,1,0);
  int tg=0; for(int i=0;i<10;i++){ An(g,1,0); var t=Tu(g,1,GrubenAktion.Aufnehmen,0,-1,0f); if(!t.ok){ Pf(t.grund==GrubenGrund.Ueberlast&&g.Traglast(1)==6,"Ueberlast "+t.grund); tg=1; break; } }
  Pf(tg==1,"Ueberlast nie erreicht");
  Pf(g.Arbeite(1,GrubenAuftrag.Neu(GrubenAktion.Vortrieb,0,-1,0f),.2f).grund==GrubenGrund.Ueberlast,"Vortrieb mit voller Traglast"); n++;
  Abfuhr(g,1,0);
  // Holz und Werkzeug wirklich verbraucht: ohne Holz keine Stuetzung
  g.Gib(3,0,0); var plan0=g.Genehmige(1,0,6); Pf(plan0.ok,"Verlaengerung "+plan0.grund);
  GrubenAkteur kh=g.Akteur(1);
  Pf(kh.holz+g.Gestuetzt(0)==30,"Holz nicht erhalten: "+kh.holz+"+"+g.Gestuetzt(0)); n++;
  // Abbruch: kein Verbrauch, kein Meter, Zwischenstand verfaellt
  An(g,1,0); Meter(g,1,0);
  GrubenAkteur kb=g.Akteur(1); int segB=g.PunktAnzahl(0); int tool=kb.schlag+kb.werkzeug*WerkzeugSchlaege;
  e=g.Arbeite(1,GrubenAuftrag.Neu(GrubenAktion.Vortrieb,0,-1,0f),3f); Pf(e.ok&&!e.fertig&&e.fortschritt>0.29f&&e.fortschritt<0.31f,"Teilfortschritt");
  g.Abbruch(1); GrubenAkteur ka=g.Akteur(1);
  Pf(g.PunktAnzahl(0)==segB&&ka.schlag+ka.werkzeug*WerkzeugSchlaege==tool&&ka.arbeitZeit==0f,"Abbruch nicht folgenlos");
  e=g.Arbeite(1,GrubenAuftrag.Neu(GrubenAktion.Vortrieb,0,-1,0f),9f); Pf(e.ok&&!e.fertig,"Abbruch setzt nicht zurueck"); n++;
  // Speichern mitten im Schritt, Altstand
  GrubenSave sv=g.Speichern(); var gl=new Grubenbau(); Pf(gl.Laden(sv),"Laden");
  var vorl=GrubenAuftrag.Neu(GrubenAktion.Vortrieb,0,-1,0f);
  var ea=g.Arbeite(1,vorl,2f); var eb=gl.Arbeite(1,vorl,2f);
  Pf(ea.fertig&&eb.fertig&&g.PunktAnzahl(0)==gl.PunktAnzahl(0),"Stand nach Laden weicht ab"); n++;
  string j1=JsonUtility.ToJson(gl.Speichern()); var gl2=new Grubenbau(); Pf(gl2.Laden(JsonUtility.FromJson<GrubenSave>(j1)),"Laden 2");
  Pf(JsonUtility.ToJson(gl2.Speichern())==j1&&gl2.BilanzFehler()=="","Speichern nicht stabil"); n++;
  Pf(!gl2.Laden(null)&&!gl2.Laden(new GrubenSave()),"Leerstand angenommen"); Pf(JsonUtility.ToJson(gl2.Speichern())==j1,"Laden(leer) veraendert"); n++;
  GrubenSave alt=g.Speichern(); alt.version=0; alt.regeln=null; alt.entnommen=null; alt.fronten[0].halde=null; alt.akteure[0].trage=null;
  var galt=new Grubenbau(); Pf(galt.Laden(alt)&&galt.BilanzFehler()==""&&galt.PunktAnzahl(0)==g.PunktAnzahl(0),"Altstand"); n++;
  // Pause
  g.Pause(true); string pv=JsonUtility.ToJson(g.Speichern());
  Pf(g.Arbeite(1,vorl,5f).grund==GrubenGrund.Pausiert&&g.Genehmige(1,0,3).grund==GrubenGrund.Pausiert,"Pause Arbeit"); g.Tick(100f);
  Pf(JsonUtility.ToJson(g.Speichern())==pv,"Pause aendert Zustand"); g.Pause(false); n++;
  // Rollenwechsel: alles wandert, nichts verdoppelt sich
  An(g,1,0); Tu(g,1,GrubenAktion.Aufnehmen,0,-1,0f);
  GrubenAkteur pa=g.Akteur(1); int vh=pa.holz, vw=pa.werkzeug, vs=pa.schlag, vt=g.Traglast(1);
  Pf(vt>0&&g.Uebergabe(1,1).grund==GrubenGrund.UngueltigesZiel,"Uebergabe an sich selbst");
  e=g.Uebergabe(1,5000); Pf(e.ok,"Uebergabe "+e.grund);
  GrubenAkteur pb=g.Akteur(5000), pc=g.Akteur(1);
  Pf(pb.holz==vh&&pb.werkzeug==vw&&pb.schlag==vs&&g.Traglast(5000)==vt&&pc.holz==0&&pc.werkzeug==0&&g.Traglast(1)==0,"Uebergabe verdoppelt/verliert"); n++;
  Pf(g.FrontHalter(0)==5000&&g.BilanzFehler()=="","Front-Halter"); An(g,5000,0);
  e=Tu(g,1,GrubenAktion.Vortrieb,0,-1,0f); Pf(!e.ok,"alter Halter arbeitet weiter");
  An(g,5000,0); e=Tu(g,5000,GrubenAktion.Vortrieb,0,-1,0f); Pf(e.grund==GrubenGrund.Ok||e.grund==GrubenGrund.HaldeVoll||e.grund==GrubenGrund.Planende||e.grund==GrubenGrund.Ueberdeckung,"neuer Halter: "+e.grund); n++;
  // Abzweigen, Knotenabstand, Winkel, Bogen, Flaechenkonflikt
  g.Freigabe(5000); int pts=g.PunktAnzahl(0); Pf(pts>=11,"Gang zu kurz fuer Abzweig");
  g.Registriere(2000,Vector2.zero); g.Gib(2000,10,2);
  g.SetzePosition(2000,XZ(g.PunktWelt(0,5)));
  e=Tu(g,2000,GrubenAktion.Abzweigen,0,5,90f); Pf(e.ok&&e.fertig&&e.id==1,"Abzweigen "+e.grund); n++;
  e=Tu(g,2000,GrubenAktion.Abzweigen,0,6,90f); Pf(e.grund==GrubenGrund.KnotenAbstand,"Knotenabstand "+e.grund);
  e=Tu(g,2000,GrubenAktion.Abzweigen,0,9,20f); Pf(e.grund==GrubenGrund.Winkel,"Winkel "+e.grund); n++;
  Pf(g.FrontAnzahl==2,"Frontzahl");
  g.SetzePosition(2000,XZ(g.PunktWelt(0,8)));
  e=Tu(g,2000,GrubenAktion.Abzweigen,0,8,90f); Pf(e.ok&&e.id==2,"zweiter Abzweig "+e.grund);
  g.SetzePosition(3,g.FrontPosition(1)); Pf(g.Genehmige(3,1,6).ok,"Genehmigung Abzweig A");
  g.SetzePosition(1001,g.FrontPosition(2)); Pf(g.Genehmige(1001,2,6).ok,"Genehmigung Abzweig B");
  g.SetzePosition(3,g.FrontPosition(1));
  var kurs=g.s.fronten[1].richtung; var l1=g.Lenke(3,1,15f,0f); g.s.fronten[1].richtung=kurs;
  var l2=g.Lenke(3,1,-15f,0f); g.s.fronten[1].richtung=kurs;
  Pf(l1.grund==GrubenGrund.Flaechenkonflikt||l2.grund==GrubenGrund.Flaechenkonflikt,"Flaechenkonflikt nicht erkannt "+l1.grund+"/"+l2.grund);
  Pf((l1.grund==GrubenGrund.Flaechenkonflikt&&l1.konflikt==2)||(l2.grund==GrubenGrund.Flaechenkonflikt&&l2.konflikt==2),"Konfliktfront"); n++;
  Pf(g.Lenke(3,1,0f,-0.3f).grund==GrubenGrund.ZuSteil&&g.Lenke(3,1,40f,0f).grund==GrubenGrund.Winkel,"Lenkgrenzen"); n++;
  var ls=g.Lenke(3,1,0f,-0.1f); Pf(ls.ok,"flacher Abstieg "+ls.grund);
  g.Gib(3,10,1); Meter(g,3,1); Pf(g.PunktWelt(1,g.PunktAnzahl(1)-1).y<g.PunktWelt(1,0).y-0.09f,"Abstieg ohne Hoehenverlust"); n++;
  g.Freigabe(1001); g.SetzePosition(1001,g.FrontPosition(2));
  g.Sperrflaeche=(p,r)=>true;
  var sp=g.Genehmige(1001,2,6); g.Sperrflaeche=null;
  Pf(sp.grund==GrubenGrund.Sperrflaeche&&g.FrontHalter(2)==-1,"Sperrflaeche"); n++;
  Pf(g.Genehmige(1001,2,6).ok,"Genehmigung nach Sperre");
  Pf(g.BilanzFehler()=="","Bilanz nach Netz: "+g.BilanzFehler());
  // Geometrie, Boden, Zutritt
  var v=new List<Vector3>(); var tr=new List<int>(); g.BauGeometrie(v,tr);
  Pf(v.Count>=40&&v.Count%4==0&&tr.Count%3==0&&tr.Count==v.Count/4*6,"Mesh Groesse"); n++;
  bool innen=true, gueltig=true;
  for(int i=0;i<tr.Count;i+=3){
   if(tr[i]<0||tr[i]>=v.Count||tr[i+1]>=v.Count||tr[i+2]>=v.Count) gueltig=false;
   Vector3 a0=v[tr[i]],b0=v[tr[i+1]],c0=v[tr[i+2]]; Vector3 cen=(a0+b0+c0)/3f; Vector3 nr=Vector3.Cross(b0-a0,c0-a0).normalized;
   float bdx=1e9f; Vector3 bp=Vector3.zero;
   for(int j=0;j<g.FrontAnzahl;j++) for(int m=0;m<g.PunktAnzahl(j);m++){ Vector3 q=ZuUnity(g.PunktWelt(j,m)); float dd=(q-cen).magnitude; if(dd<bdx){ bdx=dd; bp=q; } }
   if(Vector3.Dot(nr,bp+Vector3.up-cen)<-1e-4f) innen=false;
  }
  Pf(gueltig&&innen,"Mesh Windung/Indizes"); n++;
  float bh; Vector3 pw=g.PunktWelt(0,4);
  Pf(g.ZulaessigePosition(XZ(pw),out bh)&&Mathf.Abs(bh-pw.y)<1e-3f,"Boden im Gang"); n++;
  Pf(!g.ZulaessigePosition(XZ(pw)+new Vector2(0f,30f),out bh),"Position ausserhalb zulaessig");
  Pf(Mathf.Abs(ZuUnity(pw).z+pw.z)<1e-5f,"Vector3(x,h,-z)");
  Mesh me=null; try { me=g.BauMesh(); Pf(me.vertexCount==v.Count,"Mesh Vertexzahl"); } finally { if(me!=null) UnityEngine.Object.DestroyImmediate(me); }
  var sicht=new List<GrubenSicht>(); g.Sicht(sicht); Pf(sicht.Count>10,"Sichtobjekte"); n++;
  // Wasser: ohne Gefaelle Pumpen, mit Gefaelle Abfluss
  var rw=new GrubenRegeln(); rw.grundwasserY=13f; rw.gelaendeHoehe=20f;
  var w=new Grubenbau(); w.Neu(3,mu,12f,new Vector2(1f,0f),rw); w.Registriere(1,mu); w.Gib(1,10,2);
  Pf(w.Genehmige(1,0,8).ok,"Genehmigung Wasserwelt");
  Meter(w,1,0); w.Tick(60f); Pf(w.Wasser(0)>4f&&w.Wasser(0)<9f,"Wasseranstieg "+w.Wasser(0));
  e=Tu(w,1,GrubenAktion.Vortrieb,0,-1,0f); Pf(e.grund==GrubenGrund.Naesse,"Vortrieb bei Naesse: "+e.grund); n++;
  for(int i=0;i<2;i++){ An(w,1,0); Pf(Tu(w,1,GrubenAktion.Pumpen,0,-1,0f).ok,"Pumpen"); }
  Pf(w.Wasser(0)<4f,"Pumpen senkt nicht"); e=Tu(w,1,GrubenAktion.Vortrieb,0,-1,0f); Pf(e.ok,"Vortrieb nach Pumpen: "+e.grund); n++;
  w.Tick(1e7f); Pf(w.Wasser(0)>=9f&&w.Wasser(0)<=12f,"Wasser unbegrenzt/NaN");
  Pf(Tu(w,1,GrubenAktion.Stuetzen,0,-1,0f).grund==GrubenGrund.Ueberflutet&&w.Genehmige(1,0,3).grund==GrubenGrund.Ueberflutet,"Ueberflutung");
  float wh; Pf(!w.ZulaessigePosition(XZ(w.PunktWelt(0,1)),out wh),"Zutritt bei Ueberflutung"); n++;
  var w2=new Grubenbau(); w2.Neu(3,mu,12f,new Vector2(1f,0f),rw); w2.Registriere(1,mu); w2.Gib(1,10,2); w2.Genehmige(1,0,8);
  Pf(w2.Lenke(1,0,0f,0.05f).ok,"Anstieg");
  for(int i=0;i<3;i++) Meter(w2,1,0);
  w2.Tick(300f); Pf(w2.Wasser(0)<0.01f,"Abfluss bei Gefaelle: "+w2.Wasser(0)); n++;
  // Werkzeug leer, Holz leer
  var rz=new GrubenRegeln(); rz.gelaendeHoehe=20f; rz.ermuedungMax=0.1f;
  var z=new Grubenbau(); z.Neu(5,mu,12f,new Vector2(1f,0f),rz); z.Registriere(1,mu); z.Gib(1,0,0);
  Pf(z.Genehmige(1,0,4).ok,"Genehmigung ohne Material");
  Pf(Tu(z,1,GrubenAktion.Vortrieb,0,-1,0f).grund==GrubenGrund.KeinWerkzeug,"Vortrieb ohne Werkzeug"); n++;
  z.Gib(1,0,1); Pf(Tu(z,1,GrubenAktion.Vortrieb,0,-1,0f).ok,"Vortrieb"); Pf(z.Akteur(1).schlag==WerkzeugSchlaege-4&&z.Akteur(1).werkzeug==0,"Werkzeug nicht verbraucht");
  Pf(Tu(z,1,GrubenAktion.Stuetzen,0,-1,0f).grund==GrubenGrund.KeinHolz,"Stuetzen ohne Holz"); n++;
  // Erschoepfung
  z.Gib(1,3,0);
  Pf(Tu(z,1,GrubenAktion.Stuetzen,0,-1,0f).ok,"Stuetzen mit Holz");
  An(z,1,0); var vorOrtB=z.FrontPosition(0);int schlaege=z.Akteur(1).schlag;
  var zweiter=Tu(z,1,GrubenAktion.Vortrieb,0,-1,0f);
  Pf(zweiter.grund==GrubenGrund.Erschoepft&&zweiter.fortschritt>0&&zweiter.fortschritt<1&&z.FrontPosition(0)==vorOrtB&&z.Akteur(1).schlag==schlaege,"Erschoepfung im zweiten Vortrieb ohne Ertrag "+zweiter.grund+" "+zweiter.text);
  e=z.Arbeite(1,GrubenAuftrag.Neu(GrubenAktion.Stuetzen,0,-1,0f),1f); Pf(e.grund==GrubenGrund.Erschoepft,"Erschoepfung "+e.grund);
  Pf(z.Rast(1,10f)<0.01f&&Tu(z,1,GrubenAktion.Vortrieb,0,-1,0f).fertig&&z.FrontPosition(0)!=vorOrtB,"Rast mit Vortrieb");
  An(z,1,0);Pf(Tu(z,1,GrubenAktion.Stuetzen,0,-1,0f).fertig,"Stuetzen nach Rast"); n++;
  Pf(g.BilanzFehler()==""&&w.BilanzFehler()==""&&z.BilanzFehler()=="","Schlussbilanz");
  var f=g.Fortschritt();
  return "Grubenbau ok: "+n+" Pruefgruppen, "+f.segmente+" m Gang, "+f.gestuetzt+" m gestuetzt, "+f.adernRest+"/"+f.adernStart+" Erz im Berg";
 }
}
}
