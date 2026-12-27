using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aschflut {
// D35: Sichtbares Hoehlenleben an echten Waenden, Boeden und im echten Hoehlenwasser.
// Alle Lebensraeume werden aus Hoehlengang.Abfrage, Hoehlenwasser und Hoehlenleben.Eignung
// mit den echten Katalog-IDs bestimmt. Die Objekte sind reine Darstellung ohne Collider,
// veraendern weder Gang noch Wasser und koennen nicht entnommen werden.
//
// Anschluss durch den Aufrufer:
//   var tiere = new Karsttiere(eltern, gang, wasser, eingangTageslicht, saat);
//   wasser.Voran(dt, regenMmH);                 // Wasserhoheit bleibt beim Aufrufer
//   tiere.Wetter(regenMmH, temperatur);         // optionales Wetter, ohne Wasser zu veraendern
//   tiere.Tick(dt);                             // oder tiere.Tick(dt, beobachterWelt, licht)
//   tiere.Aktualisieren();                      // nach jedem Pegelwechsel (Tick ruft es ebenfalls)
//   int n = tiere.Stoeren(weltposition, radius, staerke); // nur Flucht/Deckung, keine Entnahme
//   tiere.Dispose();                            // idempotent, entfernt Netze, Stoffe und Wurzel
//   string bericht = Karsttiere.Pruefen();       // eigener statischer Pruefeinstieg
public sealed class Karsttiere : IDisposable {
 public const string Hirschzungenfarn="pflanze.asplenium_scolopendrium";
 public const string Holzmyzel="pilz.holzmyzel";
 public const string Hoehlenspinne="tier.meta_menardi";
 public const string KleineFledermaus="tier.myotis_myotis";
 public const string Hoehlenflohkrebs="tier.niphargus";

 const int ArtFarn=0,ArtMyzel=1,ArtSpinne=2,ArtFlatter=3,ArtNipho=4;
 static readonly string[] ArtIds={Hirschzungenfarn,Holzmyzel,Hoehlenspinne,KleineFledermaus,Hoehlenflohkrebs};
 static readonly string[] ArtKurz={"farn","myzel","spinne","fledermaus","flohkrebs"};
 const int KatalogArten=5;

 // Oeffentliche Beschreibung eines tatsaechlich gebauten Lebensraums.
 public sealed class Lebensraum {
  public string Kennung,ArtId;
  public string Id{get{return Kennung;}}
  public int Art,Kante,Ast,WasserKnoten;
  public bool Tier,Wandgebunden,Sichtbar,Niphargus;
  public Vector2 Ort;          // Kartenkoordinate (x, y) wie Hoehlengang.Abfrage
  public Vector3 Welt;         // Szenenanker am Fels/Gewoelbe/Boden (x, Hoehe, -y)
  public float Eignung,PotenzialEignung;
  public HoehlenStandort Standort;
 }

 sealed class Anlage {
  public Lebensraum Raum;
  public Transform Ort;
  public GameObject Go;
  public Transform[] Gelenke;
  public Quaternion[] Ruhe;
  public float[] BasisSkala;
  public Vector3 RuheWelt;
  public Quaternion RuheDreh;
  public Vector3[] Bahn;
  public float Phase,Reiz,FlugZeit,FlugDauer,BasisRadius;
  public int Variante;
  public bool Quartier,Sichtbar;
 }

 sealed class Kandidat {
  public Vector2 Q,Aus,Mitte;
  public int Kante,Ast;
  public HoehlenOrt O;
  public bool Quartier;
 }

 sealed class Bewerber {
  public Kandidat K;
  public HoehlenStandort S;
  public float E,X;
  public int Index;
 }

 // ---- Zustand ----
 Transform eltern;
 Hoehlengang gang;
 Hoehlenwasser wasser;
 GameObject wurzel;
 Shader shader;
 List<Anlage> anlagen=new List<Anlage>();
 List<Lebensraum> raeume=new List<Lebensraum>();
 List<Mesh> alleNetze=new List<Mesh>();
 Material stoffFarn,stoffMyzel,stoffSpinne,stoffSpinneBein,stoffSeide,stoffFleder,stoffFluegel,stoffKrebs;
 Material[] stoffe;
 Mesh[] farnNetze,myzelNetze,krebsNetze;
 Mesh spinneKoerperNetz,spinneBeinNetz,flatterKoerperNetz,flatterFluegelR,flatterFluegelL;
 float eingangslicht,zeit,feuchteAnregung=.5f,wetterRegen,wetterTemperatur=9f;
 int saat;
 bool entsorgt;
 int sichtbarePflanzen,sichtbareTiere,niphargusSichtbar;

 // ---- oeffentliche API ----
 public Transform Eltern{get{return eltern;}}
 public Hoehlengang Gang{get{return gang;}}
 public Hoehlenwasser Wasser{get{return wasser;}}
 public GameObject Wurzel{get{return wurzel;}}
 public bool Entsorgt{get{return entsorgt;}}
 public int AnlagenAnzahl{get{return anlagen==null?0:anlagen.Count;}}
 public int SichtbarePflanzen{get{return sichtbarePflanzen;}}
 public int SichtbareTiere{get{return sichtbareTiere;}}
 public int NiphargusSichtbar{get{return niphargusSichtbar;}}
 public float Zeit{get{return zeit;}}
 public float FeuchteAnregung{get{return feuchteAnregung;}}
 public IReadOnlyList<Lebensraum> Lebensraeume{get{return raeume;}}

 public Karsttiere(Transform eltern,Hoehlengang gang):this(eltern,gang,new Hoehlenwasser(gang)){}
 public Karsttiere(Transform eltern,Hoehlengang gang,Hoehlenwasser wasser):this(eltern,gang,wasser,.85f,35){}
 public Karsttiere(Transform eltern,Hoehlengang gang,Hoehlenwasser wasser,float eingangTageslicht,int saat=35){
  if(eltern==null)throw new ArgumentNullException("eltern");
  if(gang==null)throw new ArgumentNullException("gang");
  if(wasser==null)throw new ArgumentNullException("wasser");
  if(!object.ReferenceEquals(wasser.Gang,gang))throw new ArgumentException("Wasser gehoert nicht zu diesem Gang","wasser");
  this.eltern=eltern;this.gang=gang;this.wasser=wasser;
  this.eingangslicht=Mathf.Clamp01(eingangTageslicht);this.saat=saat;
  bool fertig=false;
  try{
   Shader s=SucheShader("Standard","Universal Render Pipeline/Lit","Legacy Shaders/Diffuse","Diffuse","Legacy Shaders/VertexLit","VertexLit");
   if(s==null){shader=Resources.Load<Shader>("Shader/Kammer");if(shader!=null&&!shader.isSupported)shader=null;}
   else shader=s;
   if(shader==null)shader=SucheShader("Sprites/Default","Unlit/Color","Unlit/Texture");
   if(shader==null)throw new InvalidOperationException("Karsttiere: kein beleuchtbarer Shader verfuegbar");
   StoffeBauen();
   NetzeBauen();
   wurzel=new GameObject("Karsttiere D35 "+gang.Kennung);
   wurzel.transform.SetParent(eltern,false);
   wurzel.transform.localPosition=Vector3.zero;wurzel.transform.localRotation=Quaternion.identity;wurzel.transform.localScale=Vector3.one;
   var waende=new List<Kandidat>();var mitten=new List<Kandidat>();
   KandidatenSammeln(waende,mitten);
   WaehleArt(waende,Hirschzungenfarn,101,ArtFarn,maxFarn(),.62f);
   WaehleArt(waende,Holzmyzel,202,ArtMyzel,maxMyzel(),.82f);
   WaehleArt(waende,Hoehlenspinne,303,ArtSpinne,maxSpinne(),2.0f);
   WaehleArt(mitten,KleineFledermaus,404,ArtFlatter,maxFlatter(),3.0f);
   NiphargusKandidaten();
   Aktualisieren();
   fertig=true;
  }finally{if(!fertig)Dispose();}
 }

 int maxFarn(){return gang.Typ==HoehlenTyp.Tiefste?10:12;}
 int maxMyzel(){return gang.Typ==HoehlenTyp.Block?10:13;}
 int maxSpinne(){return gang.Typ==HoehlenTyp.Block?6:gang.Typ==HoehlenTyp.Tief?8:9;}
 int maxFlatter(){return gang.Typ==HoehlenTyp.Block?2:gang.Typ==HoehlenTyp.Tief?4:5;}

 // Wetter wird nur fuer die sichtbare Reaktion gespeichert; Hoehlenwasser bleibt unberuehrt.
 public void Wetter(float regenMmH,float temperatur){
  PruefeLebendig();
  if(float.IsNaN(regenMmH)||float.IsInfinity(regenMmH))regenMmH=0f;
  if(float.IsNaN(temperatur)||float.IsInfinity(temperatur))temperatur=9f;
  wetterRegen=Mathf.Clamp(regenMmH,0f,500f);wetterTemperatur=Mathf.Clamp(temperatur,-30f,45f);
 }

 public int Anzahl(string artId){
  PruefeLebendig();int n=0;for(int i=0;i<anlagen.Count;i++)if(anlagen[i].Raum.ArtId==artId)n++;return n;
 }
 public int Sichtbar(string artId){
  PruefeLebendig();int n=0;for(int i=0;i<anlagen.Count;i++)if(anlagen[i].Sichtbar&&anlagen[i].Raum.ArtId==artId)n++;return n;
 }

 // Liest ausschliesslich den aktuellen Gang- und Wasserzustand. Keine neuen Materialien oder Netze.
 public void Aktualisieren(){
  PruefeLebendig();
  int pflanzen=0,tiere=0,nipho=0;
  for(int i=0;i<anlagen.Count;i++){
   Anlage a=anlagen[i];Lebensraum r=a.Raum;
   HoehlenOrt o=gang.Abfrage(r.Ort);
   bool nass=false,suess=false;
   if(a.Raum.Art==ArtNipho&&a.Raum.WasserKnoten>=0&&a.Raum.WasserKnoten<wasser.Knoten){
    HoehlenWasserKnoten ki=wasser.Knoteninfo(a.Raum.WasserKnoten);
    nass=ki.Volumen>1e-6&&ki.Tiefe>0.005f;suess=nass;
   }else suess=IstSuesswasser(r.Ort);
   HoehlenStandort s=StandortBauen(r.Ort,o,a.Quartier,suess);
   float e=Hoehlenleben.Eignung(r.ArtId,s);
   r.Standort=s;r.Eignung=e;
   bool sicht=false;
   if(a.Raum.Art==ArtNipho){
    sicht=nass&&e>0.0001f&&wasser.Tauchtiefe(r.Ort)>=.035f;
   }else if(e>0.0001f){
    bool ueberflutet=false;
    int n=wasser.KnotenAn(r.Ort);
    if(n>=0){
     float pegel=wasser.Pegel(r.Ort),tiefe=wasser.Tauchtiefe(r.Ort);
     if(tiefe>.03f&&pegel>a.RuheWelt.y+.03f)ueberflutet=true;
    }
    sicht=!ueberflutet;
   }
   a.Sichtbar=sicht;r.Sichtbar=sicht;
   if(a.Ort.gameObject.activeSelf!=sicht)a.Ort.gameObject.SetActive(sicht);
   if(sicht){
    if(r.Tier)tiere++;else pflanzen++;
    if(a.Raum.Art==ArtNipho)nipho++;
   }
  }
  sichtbarePflanzen=pflanzen;sichtbareTiere=tiere;niphargusSichtbar=nipho;
 }

 // Ortlich reagierende Stoerung: Tiere weichen aus oder fliehen kurz, Pflanzen bleiben unberuehrt.
 // Es gibt bewusst keine Entnahme- oder Erntefunktion fuer empfindliche Hoehlentiere.
 public int Stoeren(Vector3 weltOrt,float radius,float staerke=1f){
  PruefeLebendig();
  if(!(radius>0f)||float.IsNaN(radius)||float.IsInfinity(radius)||!(staerke>0f)||float.IsNaN(staerke)||float.IsInfinity(staerke))return 0;
  staerke=Mathf.Clamp01(staerke);int getroffen=0;
  for(int i=0;i<anlagen.Count;i++){
   Anlage a=anlagen[i];
   if(!a.Sichtbar||a.Raum.Art<ArtSpinne)continue;
   float d=Vector3.Distance(weltOrt,a.Ort.position);
   if(d>radius)continue;
   float f=1f-d/Mathf.Max(radius,.001f);
   a.Reiz=Mathf.Max(a.Reiz,staerke*f);
   if(a.Raum.Art==ArtFlatter&&a.Bahn!=null&&a.FlugZeit<=0f)a.FlugZeit=a.FlugDauer;
   getroffen++;
  }
  return getroffen;
 }

 public void Tick(float dt){TickIntern(dt,false,default(Vector3),0f);}
 public void Tick(float dt,Vector3 beobachter,float licht){TickIntern(dt,true,beobachter,Mathf.Clamp01(licht));}

 void TickIntern(float dt,bool hatBeobachter,Vector3 beobachter,float licht){
  PruefeLebendig();
  // dt<=0, NaN und Unendlich sind Pause: kein Zustand, keine Zeit, keine Sichtbarkeitsaenderung.
  if(!(dt>0f)||float.IsInfinity(dt))return;
  Aktualisieren();
  zeit+=dt;
  float regenZiel=Mathf.Clamp01(wetterRegen/60f);
  float tempZiel=Mathf.Clamp01((wetterTemperatur-4f)/24f);
  float ziel=Mathf.Clamp01(.40f+.45f*regenZiel+.15f*(1f-tempZiel));
  feuchteAnregung=Mathf.MoveTowards(feuchteAnregung,ziel,dt*.08f);
  for(int i=0;i<anlagen.Count;i++){
   Anlage a=anlagen[i];
   if(!a.Sichtbar)continue;
   float reiz=0f;
   if(hatBeobachter&&a.Raum.Art>=ArtSpinne){
    float radius=a.Raum.Art==ArtSpinne?2.6f:a.Raum.Art==ArtFlatter?4.2f:1.4f;
    float d=Vector3.Distance(beobachter,a.Ort.position);
    if(d<radius){float f=1f-d/radius;reiz=f*(.5f+.5f*licht);}
    if(a.Raum.Art==ArtSpinne&&licht>.35f)reiz=Mathf.Max(reiz,(licht-.35f)*.6f);
   }
   if(reiz>0f)a.Reiz=Mathf.Max(a.Reiz,reiz);
   else a.Reiz=Mathf.MoveTowards(a.Reiz,0f,dt*.35f);
   switch(a.Raum.Art){
    case ArtFarn:AnimFarn(a);break;
    case ArtMyzel:AnimMyzel(a);break;
    case ArtSpinne:AnimSpinne(a,dt);break;
    case ArtFlatter:AnimFlatter(a,dt);break;
    case ArtNipho:AnimNipho(a);break;
   }
  }
 }

 // ---- Naturzustand aus den echten Feldern ----
 bool IstSuesswasser(Vector2 q){
  int n=wasser.KnotenAn(q);if(n<0||n>=wasser.Knoten)return false;
  HoehlenWasserKnoten ki=wasser.Knoteninfo(n);
  return ki.Volumen>1e-6f&&ki.Tiefe>0.005f;
 }

 HoehlenStandort StandortBauen(Vector2 q,HoehlenOrt o,bool quartier,bool suess){
  float naesse=Mathf.Clamp01(wasser.Naesse(q));
  float wandNahe=1f-Mathf.Clamp01((o.Wandabstand-.08f)/1.9f);
  float fels=Mathf.Clamp01(.45f+.40f*wandNahe+.15f*Mathf.Clamp01(o.Gefaelle));
  float kalkBasis=gang.Typ==HoehlenTyp.Block?.90f:gang.Typ==HoehlenTyp.Tief?.80f:.71f;
  int hx=Mathf.RoundToInt(q.x*3.1f),hy=Mathf.RoundToInt(q.y*3.7f);
  float kalk=Mathf.Clamp01(kalkBasis+(Zufall(saat,77,unchecked(hx*73856093^hy*19349663))-.5f)*.06f);
  float feuchte=Mathf.Clamp01(.50f+.12f*(1f-Mathf.Clamp01(o.Licht))+.10f*wandNahe+.26f*naesse-.10f*(o.Offen?1f:0f));
  float organik=Mathf.Clamp01(.13f+.24f*Mathf.Exp(-o.Lichtweg/18f)+.36f*naesse+.08f*wandNahe);
  float tempBasis=gang.Typ==HoehlenTyp.Block?10.2f:gang.Typ==HoehlenTyp.Tief?9.0f:8.0f;
  float temperatur=tempBasis+1.2f*Mathf.Clamp01(o.Licht);
  float schutz=o.Offen?.72f:Mathf.Clamp01(.88f+.12f*Mathf.Clamp01(o.Lichtraum/2f));
  return new HoehlenStandort{
   Hoehle=o.Innen,Quartier=quartier,SuesswasserVerbunden=suess,
   EingangTageslicht=eingangslicht,Abschirmung=0f,Gangweg=Mathf.Max(0f,o.Lichtweg),
   Fels=fels,Kalk=kalk,Feuchte=feuchte,Organik=organik,Wandabstand=o.Wandabstand,
   Temperatur=temperatur,Regenschutz=schutz
  };
 }

 bool Wandstreifen(Vector2 start,Vector2 dir,out Vector2 q,out HoehlenOrt o){
  q=start;o=default(HoehlenOrt);
  for(float s=.05f;s<=9f;s+=.04f){
   Vector2 p=start+dir*s;HoehlenOrt a=gang.Abfrage(p);
   if(!a.Innen||a.Lichtraum<=.08f)break;
   if(a.Wandabstand>=.10f&&a.Wandabstand<=.38f&&a.Decke-a.Boden>=.45f){q=p;o=a;return true;}
  }
  return false;
 }

 void KandidatenSammeln(List<Kandidat> waende,List<Kandidat> mitten){
  for(int e=0;e<gang.Kantenzahl;e++){
   int a,b;gang.KanteVonBis(e,out a,out b);
   int ast;gang.WKante(e,out _,out _,out ast);
   Vector2 pa=gang.Knotenpunkt(a),pb=gang.Knotenpunkt(b);Vector2 ab=pb-pa;float l=ab.magnitude;
   if(l<.45f)continue;
   Vector2 tan=ab/l,perp=new Vector2(-tan.y,tan.x);
   int n=Mathf.Max(2,Mathf.CeilToInt((l-.35f)/.68f));
   for(int i=0;i<n;i++){
    float t=(i+.5f)/n;Vector2 c=pa+ab*t;
    HoehlenOrt oc=gang.Abfrage(c);
    if(oc.Innen)mitten.Add(new Kandidat{Q=c,Aus=perp,Mitte=c,Kante=e,Ast=ast,O=oc,Quartier=oc.Kammer||oc.Seitengang});
    for(int seite=-1;seite<=1;seite+=2){
     Vector2 dir=perp*(seite>0?1f:-1f);Vector2 q;HoehlenOrt oq;
     if(Wandstreifen(c,dir,out q,out oq))waende.Add(new Kandidat{Q=q,Aus=dir,Mitte=c,Kante=e,Ast=ast,O=oq,Quartier=oq.Kammer||oq.Seitengang});
    }
   }
  }
 }

 void WaehleArt(List<Kandidat> quelle,string artId,int salz,int art,int max,float minAbstand){
  var liste=new List<Bewerber>();
  bool quartierNoetig=art==ArtFlatter;
  for(int i=0;i<quelle.Count;i++){
   Kandidat k=quelle[i];if(!k.O.Innen)continue;
   bool quartier=quartierNoetig&&k.Quartier;
   HoehlenStandort s=StandortBauen(k.Q,k.O,quartier,false);
   float e=Hoehlenleben.Eignung(artId,s);if(!(e>0f))continue;
   float r=Zufall(saat,salz,unchecked(i*37+k.Kante*11+k.Ast*5));
   liste.Add(new Bewerber{K=k,S=s,E=e,X=e*(.30f+.70f*r),Index=i});
  }
  liste.Sort((x,y)=>{int c=y.X.CompareTo(x.X);return c!=0?c:x.Index.CompareTo(y.Index);});
  var gewaehlt=new List<Vector2>();
  var verbraucht=new bool[liste.Count];
  var astBest=new Dictionary<int,int>();
  for(int i=0;i<liste.Count;i++){
   int ast=liste[i].K.Ast;
   if(ast>0&&!astBest.ContainsKey(ast))astBest.Add(ast,i);
  }
  var astKeys=new List<int>(astBest.Keys);astKeys.Sort();
  int anzahl=0;
  // Jeder geeignete Seitenzweig erhaelt seinen besten realen Lebensraum, bevor die
  // Gesamtdichte nach Eignung und deterministischem Hash aufgefuellt wird.
  for(int z=0;z<astKeys.Count&&anzahl<max;z++){
   int idx=astBest[astKeys[z]];if(verbraucht[idx])continue;
   Bewerber b=liste[idx];verbraucht[idx]=true;gewaehlt.Add(b.K.Q);
   BaueAnlage(art,artId,b.K,b.S,b.E,false,-1);anzahl++;
  }
  for(int i=0;i<liste.Count&&anzahl<max;i++){
   if(verbraucht[i])continue;
   Bewerber b=liste[i];bool nah=false;
   for(int j=0;j<gewaehlt.Count;j++)if((gewaehlt[j]-b.K.Q).sqrMagnitude<minAbstand*minAbstand){nah=true;break;}
   if(nah)continue;
   gewaehlt.Add(b.K.Q);verbraucht[i]=true;
   BaueAnlage(art,artId,b.K,b.S,b.E,false,-1);
   anzahl++;
  }
  // Auch bei unguenstiger Hashfolge muss eine geeignete Art sichtbar vertreten sein.
  if(anzahl==0&&liste.Count>0){
   Bewerber b=liste[0];BaueAnlage(art,artId,b.K,b.S,b.E,false,-1);
  }
 }

 void NiphargusKandidaten(){
  if(wasser.Knoten<=0)return;
  for(int i=0;i<wasser.Knoten;i++){
   Vector2 p;float rad;bool muend;gang.WKnoten(i,out p,out rad,out muend);p+=gang.Ursprung;
   HoehlenWasserKnoten ki=wasser.Knoteninfo(i);
   var orte=new List<Vector2>();
   VersucheNipho(i,p,orte);VersucheNipho(i,ki.Lage,orte);
   for(int ring=1;ring<=8&&orte.Count<3;ring++){
    float rr=ring*.38f;
    for(int a=0;a<8&&orte.Count<3;a++){
     float w=a*Mathf.PI*.25f;
     VersucheNipho(i,p+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*rr,orte);
    }
   }
   int genommen=0;
   for(int j=0;j<orte.Count&&genommen<2;j++){
    HoehlenOrt o=gang.Abfrage(orte[j]);if(!o.Innen)continue;
    HoehlenStandort s=StandortBauen(orte[j],o,false,true);
    float e=Hoehlenleben.Eignung(Hoehlenflohkrebs,s);if(!(e>0f))continue;
    if(genommen==1&&!(e>=.18f||Zufall(saat,505,i*7+j)<.55f))continue;
    var k=new Kandidat{Q=orte[j],Aus=Vector2.up,Mitte=orte[j],Kante=-1,Ast=-1,O=o,Quartier=false};
    BaueAnlage(ArtNipho,Hoehlenflohkrebs,k,s,e,true,i);
    genommen++;
   }
  }
 }

 void VersucheNipho(int knoten,Vector2 q,List<Vector2> orte){
  if(!gang.InGebiet(q)||q.y<0f)return;
  if(wasser.KnotenAn(q)!=knoten)return;
  HoehlenOrt o=gang.Abfrage(q);
  if(!o.Innen||o.Lichtraum<.4f)return;
  for(int i=0;i<orte.Count;i++)if((orte[i]-q).sqrMagnitude<.36f)return;
  orte.Add(q);
 }

 // ---- Bau der Darstellung ----
 void StoffeBauen(){
  stoffFarn=ErzeugeStoff("Karsttiere Hirschzungenfarn",new Color(.16f,.40f,.13f,1f),.22f,true);
  stoffMyzel=ErzeugeStoff("Karsttiere Holzmyzel",new Color(.86f,.79f,.58f,1f),.12f,false);
  stoffSpinne=ErzeugeStoff("Karsttiere Hoehlenspinne",new Color(.34f,.23f,.14f,1f),.36f,false);
  stoffSpinneBein=ErzeugeStoff("Karsttiere Spinnenbein",new Color(.46f,.34f,.21f,1f),.32f,false);
  stoffSeide=ErzeugeStoff("Karsttiere Spinnenseide",new Color(.80f,.82f,.86f,1f),.52f,true);
  stoffFleder=ErzeugeStoff("Karsttiere Fledermausfell",new Color(.34f,.25f,.18f,1f),.18f,false);
  stoffFluegel=ErzeugeStoff("Karsttiere Fledermausfluegel",new Color(.43f,.30f,.24f,1f),.28f,true);
  stoffKrebs=ErzeugeStoff("Karsttiere Hoehlenflohkrebs",new Color(.86f,.89f,.92f,1f),.42f,false);
  stoffe=new Material[]{stoffFarn,stoffMyzel,stoffSpinne,stoffSpinneBein,stoffSeide,stoffFleder,stoffFluegel,stoffKrebs};
 }

 Material ErzeugeStoff(string name,Color farbe,float glanz,bool beidseitig){
  Material m=new Material(shader);m.name=name;
  if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
  if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",farbe);
  if(m.HasProperty("_Dye"))m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,farbe.a));
  if(m.HasProperty("_Param"))m.SetVector("_Param",new Vector4(0f,Mathf.Clamp01(1f-glanz*.5f),0f,1f));
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",Mathf.Clamp01(glanz));
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",Mathf.Clamp01(glanz));
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0f);
  if(beidseitig&&m.HasProperty("_Cull"))m.SetFloat("_Cull",0f);
  return m;
 }

 static Shader SucheShader(params string[] namen){
  for(int i=0;i<namen.Length;i++){Shader s=Shader.Find(namen[i]);if(s!=null&&s.isSupported)return s;}
  return null;
 }

 void NetzeBauen(){
  farnNetze=new Mesh[]{Merk(BaueFarn(0)),Merk(BaueFarn(1)),Merk(BaueFarn(2))};
  myzelNetze=new Mesh[]{Merk(BaueMyzel(0)),Merk(BaueMyzel(1))};
  krebsNetze=new Mesh[]{Merk(BaueKrebs(0)),Merk(BaueKrebs(1))};
  spinneKoerperNetz=Merk(BaueSpinnenKoerper());
  spinneBeinNetz=Merk(BaueSpinnenBein());
  flatterKoerperNetz=Merk(BaueFlatterKoerper());
  flatterFluegelR=Merk(BaueFluegel(1));
  flatterFluegelL=Merk(BaueFluegel(-1));
 }

 Mesh Merk(Mesh m){alleNetze.Add(m);return m;}

 GameObject Kind(string name,Transform elternT,Mesh mesh,Material stoff,bool schatten){
  var go=new GameObject(name);go.transform.SetParent(elternT,false);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=stoff;r.receiveShadows=true;
  r.shadowCastingMode=schatten?ShadowCastingMode.On:ShadowCastingMode.Off;
  return go;
 }

 void BaueAnlage(int art,string artId,Kandidat k,HoehlenStandort s,float e,bool potenzial,int wasserKnoten){
  int nr=anlagen.Count;
  var r=new Lebensraum{
   Kennung=gang.Kennung+"|"+ArtKurz[art]+"|k"+k.Kante+"|a"+k.Ast+"|n"+nr,
   ArtId=artId,Art=art,Kante=art==ArtNipho?-1:k.Kante,Ast=art==ArtNipho?-1:k.Ast,
   WasserKnoten=wasserKnoten,Tier=art>=ArtSpinne,Wandgebunden=art!=ArtNipho,
   Niphargus=art==ArtNipho,Ort=k.Q,Eignung=e,PotenzialEignung=potenzial?e:e,Standort=s
  };
  var a=new Anlage{Raum=r,Quartier=k.Quartier,Phase=Zufall(saat,900+nr,art*17+3)*6.2831853f,Variante=nr%3};
  if(art==ArtFarn)BaueFarn(a,k);
  else if(art==ArtMyzel)BaueMyzel(a,k);
  else if(art==ArtSpinne)BaueSpinne(a,k);
  else if(art==ArtFlatter)BaueFlatter(a,k);
  else BaueNipho(a,k);
  anlagen.Add(a);raeume.Add(r);
 }

 Vector3 BodenNormale(Vector2 q){
  const float e=.22f;float gx=(gang.Boden(q+new Vector2(e,0))-gang.Boden(q-new Vector2(e,0)))/(2*e);
  float gy=(gang.Boden(q+new Vector2(0,e))-gang.Boden(q-new Vector2(0,e)))/(2*e);
  Vector3 n=new Vector3(-gx,1f,gy);return n.sqrMagnitude<1e-6f?Vector3.up:n.normalized;
 }

 Vector3 WandNormale(Vector2 q){
  const float e=.12f;float dx=(gang.Decke(q+new Vector2(e,0))-gang.Decke(q-new Vector2(e,0)))/(2*e);
  float dy=(gang.Decke(q+new Vector2(0,e))-gang.Decke(q-new Vector2(0,e)))/(2*e);
  Vector3 n=new Vector3(dx,-1f,-dy);return n.sqrMagnitude<1e-6f?Vector3.down:n.normalized;
 }

 void BaueFarn(Anlage a,Kandidat k){
  HoehlenOrt o=k.O;float boden=gang.Boden(k.Q);
  Vector3 n=BodenNormale(k.Q);
  Vector3 inScene=new Vector3(-k.Aus.x,0f,k.Aus.y);
  Vector3 fwd=inScene-n*Vector3.Dot(inScene,n);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.forward,n);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.right,n);fwd.Normalize();
  Quaternion dreh=Quaternion.LookRotation(fwd,n);
  Vector3 pos=Hoehlengang.Szene(k.Q,boden+.002f);
  var go=new GameObject("Hirschzungenfarn "+a.Raum.Kennung);
  go.transform.SetParent(wurzel.transform,false);go.transform.localPosition=pos;go.transform.localRotation=dreh;
  int anzahl=4+(int)(Zufall(saat,17,anlagen.Count*13+5)*4f);if(anzahl>7)anzahl=7;
  a.Ort=go.transform;a.Go=go;var gelenke=new Transform[anzahl];var ruhe=new Quaternion[anzahl];var skala=new float[anzahl];
  for(int j=0;j<anzahl;j++){
   float h1=Zufall(saat,23,anlagen.Count*31+j*7+1),h2=Zufall(saat,29,anlagen.Count*31+j*7+2),h3=Zufall(saat,31,anlagen.Count*31+j*7+3);
   int variante=Mathf.Min(farnNetze.Length-1,(int)(h2*farnNetze.Length));
   var frond=Kind("Wedel "+(j+1),go.transform,farnNetze[variante],stoffFarn,true);
   float yaw=Mathf.Lerp(-72f,72f,anzahl==1?0f:j/(float)(anzahl-1))+(h1-.5f)*16f;
   var q=Quaternion.Euler(Mathf.Lerp(-9f,9f,h3),yaw,Mathf.Lerp(-14f,14f,h1));
   frond.transform.localPosition=new Vector3((h1-.5f)*.028f,0f,(h2-.5f)*.02f);
   frond.transform.localRotation=q;
   float sc=.72f+.38f*h3;frond.transform.localScale=new Vector3(sc,sc,sc);
   gelenke[j]=frond.transform;ruhe[j]=q;skala[j]=sc;
  }
  a.Gelenke=gelenke;a.Ruhe=ruhe;a.BasisSkala=skala;a.RuheWelt=pos;a.RuheDreh=dreh;
  a.Raum.Welt=pos;
  a.Raum.Ort=k.Q;
 }

 void BaueMyzel(Anlage a,Kandidat k){
  float boden=gang.Boden(k.Q);Vector3 n=BodenNormale(k.Q);
  Vector3 inScene=new Vector3(-k.Aus.x,0f,k.Aus.y);
  Vector3 fwd=inScene-n*Vector3.Dot(inScene,n);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.forward,n);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.right,n);fwd.Normalize();
  Quaternion dreh=Quaternion.LookRotation(fwd,n);
  Vector3 pos=Hoehlengang.Szene(k.Q,boden+.002f);
  var go=new GameObject("Holzmyzel "+a.Raum.Kennung);
  go.transform.SetParent(wurzel.transform,false);go.transform.localPosition=pos;go.transform.localRotation=dreh;
  Mesh m=myzelNetze[anlagen.Count%myzelNetze.Length];
  Kind("Myzelmatte",go.transform,m,stoffMyzel,true);
  a.Ort=go.transform;a.Go=go;a.RuheWelt=pos;a.RuheDreh=dreh;a.Raum.Welt=pos;
  a.Raum.Ort=k.Q;
 }

 bool WandAnker(Vector2 q,Vector2 aus,float rel,out Vector2 qA,out float yA){
  qA=q;yA=0f;float b=gang.Boden(q),c=gang.Decke(q);if(!(c>b+.25f))return false;
  float ziel=b+Mathf.Clamp(rel,.15f,.85f)*(c-b);
  float prev=0f;bool treffer=false;float s=0f;
  for(s=.04f;s<=2.2f;s+=.04f){
   float d=gang.Decke(q+aus*s);
   if(d<=ziel){
    float lo=prev,hi=s;
    for(int it=0;it<18;it++){float m=(lo+hi)*.5f;if(gang.Decke(q+aus*m)>ziel)lo=m;else hi=m;}
    s=(lo+hi)*.5f;treffer=true;break;
   }
   prev=s;
  }
  if(!treffer)return false;
  qA=q+aus*s;yA=ziel;
  return gang.Boden(qA)<yA-.02f;
 }

 bool WandPunkt(Vector2 qA,Vector2 aus,float yA,Vector3 pWall,Vector3 ax,Vector3 az,Vector3 norm,float u,float v,out Vector3 lokal){
  lokal=default(Vector3);
  Vector3 ziel=pWall+ax*u+az*v;Vector2 qT=new Vector2(ziel.x,-ziel.z);float yT=ziel.y;
  if(qT.y<.05f||!gang.InGebiet(qT))return false;
  float f0=gang.Decke(qT)-yT;float lo,hi;
  if(f0>=0f){
   lo=0f;hi=float.NaN;
   for(float s=.03f;s<=1.2f;s+=.03f){if(gang.Decke(qT+aus*s)<=yT){hi=s;lo=Mathf.Max(0f,s-.03f);break;}}
   if(float.IsNaN(hi))return false;
  }else{
   hi=0f;lo=float.NaN;
   for(float s=-.03f;s>=-1.5f;s-=.03f){if(gang.Decke(qT+aus*s)>=yT){lo=s;hi=Mathf.Min(0f,s+.03f);break;}}
   if(float.IsNaN(lo))return false;
  }
  for(int it=0;it<20;it++){
   float m=(lo+hi)*.5f;float fm=gang.Decke(qT+aus*m)-yT;
   if(fm>0f)lo=m;else hi=m;
  }
  Vector2 qW=qT+aus*((lo+hi)*.5f);
  if(qW.y<.05f||!gang.InGebiet(qW))return false;
  float boden=gang.Boden(qW);if(boden>yT-.012f)return false;
  Vector3 welt=Hoehlengang.Szene(qW,yT);Vector3 rel=welt-pWall;
  lokal=new Vector3(Vector3.Dot(rel,ax),Vector3.Dot(rel,norm)+.006f,Vector3.Dot(rel,az));
  return true;
 }

 Mesh BaueNetz(Vector2 qA,Vector2 aus,float yA,Vector3 pWall,Vector3 ax,Vector3 az,Vector3 norm,float radius,int saatNetz){
  var b=new Netzbau();int spokes=7;
  for(int k=0;k<spokes;k++){
   float wink=(k+Zufall(saat,701,saatNetz*17+k)*.35f)*Mathf.PI*2f/spokes;
   Vector3? letzter=null;
   for(int s=0;s<=4;s++){
    float r=radius*s/4f;
    Vector3 lokal;
    if(WandPunkt(qA,aus,yA,pWall,ax,az,norm,Mathf.Cos(wink)*r,Mathf.Sin(wink)*r,out lokal)){
     if(letzter.HasValue)b.Zylinder(letzter.Value,lokal,.0016f,.0016f,4,false);
     letzter=lokal;
    }else letzter=null;
   }
  }
  for(int ring=1;ring<=3;ring++){
   float r=radius*ring/3.2f;Vector3? erster=null,letzter=null;
   for(int k=0;k<=spokes;k++){
    float wink=k*Mathf.PI*2f/spokes;
    Vector3 lokal;
    if(WandPunkt(qA,aus,yA,pWall,ax,az,norm,Mathf.Cos(wink)*r,Mathf.Sin(wink)*r,out lokal)){
     if(letzter.HasValue)b.Zylinder(letzter.Value,lokal,.0013f,.0013f,4,false);
     letzter=lokal;if(!erster.HasValue)erster=lokal;
    }else letzter=null;
   }
   if(letzter.HasValue&&erster.HasValue)b.Zylinder(letzter.Value,erster.Value,.0013f,.0013f,4,false);
  }
  if(b.T.Count==0){
   for(int k=0;k<4;k++){float a=k*Mathf.PI*.5f;b.Zylinder(new Vector3(0,0,0),new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius),.0014f,.0014f,4,false);}
  }
  return Merk(b.Fertig("Karsttiere Spinnennetz "+saatNetz));
 }

 void BaueSpinne(Anlage a,Kandidat k){
  float rel=.42f+Zufall(saat,311,anlagen.Count*7+1)*.22f;
  Vector2 qA;float yA;
  if(!WandAnker(k.Q,k.Aus,rel,out qA,out yA)){
   qA=k.Q;yA=gang.Boden(k.Q)+Mathf.Min(1.1f,(gang.Decke(k.Q)-gang.Boden(k.Q))*.45f);
  }
  Vector3 norm=WandNormale(qA);
  Vector3 achseH=new Vector3(-k.Aus.y,0f,-k.Aus.x); // horizontale Tangente quer zur Wand
  Vector3 fwd=Vector3.ProjectOnPlane(achseH,norm);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.forward,norm);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.right,norm);fwd.Normalize();
  Quaternion dreh=Quaternion.LookRotation(fwd,norm);
  Vector3 pWall=Hoehlengang.Szene(qA,yA);
  Vector3 pos=pWall+norm*.0015f;
  var go=new GameObject("Hoehlenspinne "+a.Raum.Kennung);
  go.transform.SetParent(wurzel.transform,false);go.transform.localPosition=pos;go.transform.localRotation=dreh;
  Kind("Koerper",go.transform,spinneKoerperNetz,stoffSpinne,true);
  var gelenke=new Transform[8];var ruhe=new Quaternion[8];
  float[] winkel={55f,22f,-18f,-55f};
  for(int seite=-1;seite<=1;seite+=2){
   for(int l=0;l<4;l++){
    int idx=(seite<0?0:4)+l;float aGrad=winkel[l]*Mathf.Deg2Rad;
    Vector3 dir=new Vector3(seite*Mathf.Sin(aGrad),0f,Mathf.Cos(aGrad)).normalized;
    Quaternion rest=Quaternion.FromToRotation(Vector3.right,dir);
    var bein=Kind("Bein "+(idx+1),go.transform,spinneBeinNetz,stoffSpinneBein,true);
    bein.transform.localPosition=new Vector3(seite*.010f,.010f,.012f-(l*.010f));
    bein.transform.localRotation=rest;
    gelenke[idx]=bein.transform;ruhe[idx]=rest;
   }
  }
  Vector3 ax=dreh*Vector3.right,ay=dreh*Vector3.up,az=dreh*Vector3.forward;
  Mesh netz=BaueNetz(qA,k.Aus,yA,pWall,ax,az,norm,.26f+Zufall(saat,313,anlagen.Count)*.10f,anlagen.Count);
  Kind("Netz",go.transform,netz,stoffSeide,false);
  a.Ort=go.transform;a.Go=go;a.Gelenke=gelenke;a.Ruhe=ruhe;
  a.RuheWelt=pos;a.RuheDreh=dreh;a.Raum.Welt=pos;a.Raum.Ort=qA;
 }

 void BaueFlatter(Anlage a,Kandidat k){
  Vector2 q=k.Q;HoehlenOrt o=k.O;float c=gang.Decke(q),b=gang.Boden(q);
  Vector3 norm=WandNormale(q);
  Vector3 achse=new Vector3(-k.Aus.y,0f,-k.Aus.x);
  Vector3 fwd=Vector3.ProjectOnPlane(achse,norm);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.forward,norm);
  if(fwd.sqrMagnitude<1e-4f)fwd=Vector3.ProjectOnPlane(Vector3.right,norm);fwd.Normalize();
  Quaternion dreh=Quaternion.LookRotation(fwd,norm);
  Vector3 pos=Hoehlengang.Szene(q,c-.004f);
  var go=new GameObject("Kleine Fledermaus "+a.Raum.Kennung);
  go.transform.SetParent(wurzel.transform,false);go.transform.localPosition=pos;go.transform.localRotation=dreh;
  Kind("Koerper",go.transform,flatterKoerperNetz,stoffFleder,true);
  var flR=Kind("Fluegel rechts",go.transform,flatterFluegelR,stoffFluegel,true);
  var flL=Kind("Fluegel links",go.transform,flatterFluegelL,stoffFluegel,true);
  flR.transform.localPosition=new Vector3(.019f,.060f,.002f);flL.transform.localPosition=new Vector3(-.019f,.060f,.002f);
  flR.transform.localRotation=Quaternion.Euler(0f,74f,0f);flL.transform.localRotation=Quaternion.Euler(0f,-74f,0f);
  a.Ort=go.transform;a.Go=go;a.Gelenke=new Transform[]{flR.transform,flL.transform};
  a.Ruhe=new Quaternion[]{flR.transform.localRotation,flL.transform.localRotation};
  a.RuheWelt=pos;a.RuheDreh=dreh;a.Raum.Welt=pos;a.Raum.Ort=q;
  a.FlugDauer=2.2f+Zufall(saat,433,anlagen.Count*5+1)*.8f;
  // Sichere Flugschleife nur in nachweislich freiem Hohlraum um den Schlafplatz.
  float mitte=(b+c)*.5f;
  if(c-b>.8f){
   float[] radien={.42f,.28f,.16f};
   for(int v=0;v<radien.Length&&a.Bahn==null;v++){
    var punkte=new Vector3[16];bool gut=true;
    for(int i=0;i<16;i++){
     float w=2f*Mathf.PI*i/16f;Vector2 pq=q+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*radien[v];
     HoehlenOrt op=gang.Abfrage(pq);
     if(!op.Innen||op.Wandabstand<.22f||op.Lichtraum<.55f){gut=false;break;}
     float y=Mathf.Clamp(mitte,op.Boden+.32f,op.Decke-.32f);
     if(y<op.Boden+.22f||y>op.Decke-.22f){gut=false;break;}
     punkte[i]=Hoehlengang.Szene(pq,y);
    }
    if(gut)a.Bahn=punkte;
   }
  }
 }

 void BaueNipho(Anlage a,Kandidat k){
  Vector2 q=k.Q;float y=gang.Boden(q)+.02f;Vector3 pos=Hoehlengang.Szene(q,y);
  var go=new GameObject("Hoehlenflohkrebs "+a.Raum.Kennung);
  go.transform.SetParent(wurzel.transform,false);go.transform.localPosition=pos;
  Mesh m=krebsNetze[anlagen.Count%krebsNetze.Length];
  Kind("Krebskoerper",go.transform,m,stoffKrebs,false);
  a.Ort=go.transform;a.Go=go;a.RuheWelt=pos;a.RuheDreh=Quaternion.identity;a.Raum.Welt=pos;a.Raum.Ort=q;
  a.BasisRadius=.036f+Zufall(saat,515,anlagen.Count*3+1)*.022f;
  a.Phase=Zufall(saat,517,anlagen.Count*3+2)*6.2831853f;
  if(a.Raum.WasserKnoten<0)a.Raum.WasserKnoten=wasser.KnotenAn(q);
 }

 // ---- Animationen: keine Material- oder Netzerzeugung, keine Zustandsaenderung bei Pause ----
 void AnimFarn(Anlage a){
  float trocken=1f-feuchteAnregung;
  for(int j=0;j<a.Gelenke.Length;j++){
   float ph=a.Phase+j*1.31f;
   float swayX=(.035f+.020f*trocken)*Mathf.Sin(zeit*.85f+ph);
   float swayZ=(.050f+.020f*trocken)*Mathf.Sin(zeit*.63f+ph*1.3f);
   float droop=(.10f+.08f*trocken)*(.5f+.5f*Mathf.Sin(zeit*.37f+ph*.7f));
   a.Gelenke[j].localRotation=a.Ruhe[j]*Quaternion.Euler(swayX*Mathf.Rad2Deg+droop*7f,0f,swayZ*Mathf.Rad2Deg);
   float sc=a.BasisSkala[j]*(.93f+.09f*feuchteAnregung);
   a.Gelenke[j].localScale=new Vector3(sc,sc,sc);
  }
 }

 void AnimMyzel(Anlage a){
  float w=.86f+.16f*feuchteAnregung+.035f*Mathf.Sin(zeit*.8f+a.Phase);
  a.Ort.localScale=new Vector3(w,w,w);
 }

 void AnimSpinne(Anlage a,float dt){
  float tuck=Mathf.Clamp01(a.Reiz);
  a.Ort.localPosition=a.RuheWelt+a.RuheDreh*new Vector3(0f,-.006f*tuck,-.018f*tuck);
  for(int j=0;j<a.Gelenke.Length;j++){
   float tw=Mathf.Sin(zeit*(2.1f+((j*7)%5)*.23f)+a.Phase+j*1.7f);
   float zuck=(1f-tuck)*2.2f*Mathf.Sin(zeit*4.7f+a.Phase+j*.9f)+1.2f*Mathf.Sin(zeit*6.1f+a.Phase);
   a.Gelenke[j].localRotation=a.Ruhe[j]*Quaternion.Euler(0f,10f*tuck+3f*tuck*tw,18f*tuck+zuck+2f*(1f-tuck)*tw);
  }
 }

 void AnimFlatter(Anlage a,float dt){
  a.Reiz=Mathf.MoveTowards(a.Reiz,0f,dt*.25f);
  if(a.FlugZeit>0f){a.FlugZeit-=dt;if(a.FlugZeit<0f)a.FlugZeit=0f;}
  else if(a.Reiz>.45f&&a.Bahn!=null)a.FlugZeit=a.FlugDauer;
  float w=0f;
  if(a.FlugZeit>0f&&a.FlugDauer>1e-4f){
   float t=1f-a.FlugZeit/a.FlugDauer;
   w=S(0f,.16f,t)*(1f-S(.82f,1f,t));
  }
  float phase=a.Phase;
  if(w>.0001f&&a.Bahn!=null){
   float ft=(1f-a.FlugZeit/a.FlugDauer)*a.Bahn.Length;
   int i0=Mathf.FloorToInt(ft)%a.Bahn.Length;int i1=(i0+1)%a.Bahn.Length;float frac=ft-Mathf.Floor(ft);
   Vector3 ziel=Vector3.Lerp(a.Bahn[i0],a.Bahn[i1],frac);
   Vector3 tan=a.Bahn[i1]-a.Bahn[i0];
   if(tan.sqrMagnitude<1e-5f)tan=Vector3.forward;
   Quaternion flugDreh=Quaternion.LookRotation(tan.normalized,Vector3.up);
   Vector3 flugPos=ziel-Vector3.up*.06f;
   a.Ort.localPosition=Vector3.Lerp(a.RuheWelt,flugPos,w);
   a.Ort.localRotation=Quaternion.Slerp(a.RuheDreh,flugDreh,w);
   float schlag=Mathf.Lerp(12f*Mathf.Sin(zeit*3.1f+phase),55f*Mathf.Sin(zeit*2f*Mathf.PI*8.2f+phase),w);
   float fold=Mathf.Lerp(72f+8f*Mathf.Sin(zeit*1.6f+phase),10f,w);
   a.Gelenke[0].localRotation=Quaternion.Euler(0f,fold,schlag);
   a.Gelenke[1].localRotation=Quaternion.Euler(0f,-fold,-schlag);
  }else{
   a.Ort.localPosition=a.RuheWelt;a.Ort.localRotation=a.RuheDreh;
   bool aufgeregt=a.FlugZeit>0f||a.Reiz>.45f;
   float pulse=S(0f,1f,Mathf.Sin(Mathf.PI*Mathf.Repeat((zeit+a.Phase*3.1f)/6.5f,1f)));
   float schlag=9f*Mathf.Sin(zeit*3.2f+phase)+(aufgeregt?45f*Mathf.Sin(zeit*2f*Mathf.PI*8f+phase):26f*pulse*Mathf.Sin(zeit*2f*Mathf.PI*2.6f+phase));
   float fold=aufgeregt?24f:74f-12f*pulse;
   a.Gelenke[0].localRotation=Quaternion.Euler(0f,fold,schlag);
   a.Gelenke[1].localRotation=Quaternion.Euler(0f,-fold,-schlag);
  }
 }

 void AnimNipho(Anlage a){
  if(a.Raum.WasserKnoten<0||a.Raum.WasserKnoten>=wasser.Knoten)return;
  float pegel=wasser.Pegel(a.Raum.WasserKnoten);
  HoehlenOrt oq=gang.Abfrage(a.Raum.Ort);float grund=oq.Boden;
  if(pegel<=grund+.035f)return;
  float reiz=Mathf.Clamp01(a.Reiz);
  float rad=a.BasisRadius*(1f-.72f*reiz);
  float tempo=(.55f+a.Variante*.13f)*(1f+2.2f*reiz);
  float winkel=a.Phase+zeit*tempo;
  Vector2 q=a.Raum.Ort+new Vector2(Mathf.Cos(winkel)*rad,Mathf.Sin(winkel)*rad*.7f);
  HoehlenOrt o2=gang.Abfrage(q);
  if(!o2.Innen||wasser.KnotenAn(q)!=a.Raum.WasserKnoten)q=a.Raum.Ort;
  float bo=gang.Boden(q);
  float anteil=.22f+.12f*Mathf.Sin(zeit*(.8f+a.Variante*.17f)+a.Phase)+.10f*(1f-reiz);
  float oben=Mathf.Max(bo+.012f,pegel-.03f);
  float y=Mathf.Clamp(Mathf.Lerp(bo+.018f,pegel-.03f,Mathf.Clamp01(anteil)),bo+.012f,oben);
  if(y>pegel-.018f)y=Mathf.Max(bo+.012f,pegel-.018f);
  a.Ort.localPosition=Hoehlengang.Szene(q,y);
  Vector2 tanMap=new Vector2(-Mathf.Sin(winkel),Mathf.Cos(winkel)*.7f);
  if(tanMap.sqrMagnitude<1e-4f)tanMap=Vector2.right;
  Vector3 tanScene=new Vector3(tanMap.x,0f,-tanMap.y).normalized;
  a.Ort.localRotation=Quaternion.LookRotation(tanScene,Vector3.up)*Quaternion.Euler(6f*Mathf.Sin(zeit*2.3f+a.Phase),0f,18f*Mathf.Sin(zeit*1.7f+a.Phase));
 }

 // ---- Modellgeometrie (einmalig, deterministisch, ohne externe Assets) ----
 sealed class Netzbau {
  public readonly List<Vector3> V=new List<Vector3>(),N=new List<Vector3>();
  public readonly List<Vector2> UV=new List<Vector2>();
  public readonly List<int> T=new List<int>();
  public int Ecke(Vector3 p,Vector3 n){V.Add(p);N.Add(n.sqrMagnitude<1e-10f?Vector3.up:n.normalized);UV.Add(new Vector2(p.x+p.z,p.y));return V.Count-1;}
  public void Tri(int a,int b,int c){
   if(a==b||b==c||a==c)return;
   Vector3 cr=Vector3.Cross(V[b]-V[a],V[c]-V[a]);
   if(cr.sqrMagnitude<1e-14f)return;
   T.Add(a);T.Add(b);T.Add(c);
  }
  public void Ellipsoid(Vector3 c,Vector3 r,int seg,int ring){
   int start=V.Count;
   for(int i=0;i<=ring;i++){
    float ph=Mathf.PI*i/ring,cy=Mathf.Cos(ph),sy=Mathf.Sin(ph);
    for(int j=0;j<seg;j++){
     float th=2f*Mathf.PI*j/seg;
     Vector3 d=new Vector3(sy*Mathf.Cos(th),cy,sy*Mathf.Sin(th));
     Vector3 p=c+new Vector3(d.x*r.x,d.y*r.y,d.z*r.z);
     Vector3 n=new Vector3(d.x/Mathf.Max(r.x,1e-5f),d.y/Mathf.Max(r.y,1e-5f),d.z/Mathf.Max(r.z,1e-5f));
     Ecke(p,n);
    }
   }
   for(int i=0;i<ring;i++)for(int j=0;j<seg;j++){
    int j2=(j+1)%seg;
    int a=start+i*seg+j,b=start+i*seg+j2,c2=start+(i+1)*seg+j,d=start+(i+1)*seg+j2;
    Tri(a,b,d);Tri(a,d,c2);
   }
  }
  public void Zylinder(Vector3 a,Vector3 b,float ra,float rb,int seiten,bool kappen){
   Vector3 achse=b-a;float l=achse.magnitude;if(l<1e-6f)return;
   Vector3 az=achse/l;Vector3 hilf=Mathf.Abs(az.y)<.9f?Vector3.up:Vector3.right;
   Vector3 x=Vector3.Cross(az,hilf).normalized,y=Vector3.Cross(az,x).normalized;
   int start=V.Count;
   for(int k=0;k<seiten;k++){
    float w=2f*Mathf.PI*k/seiten;Vector3 rad=x*Mathf.Cos(w)+y*Mathf.Sin(w);
    Ecke(a+rad*ra,rad);Ecke(b+rad*rb,rad);
   }
   for(int k=0;k<seiten;k++){
    int k2=(k+1)%seiten;
    int a0=start+2*k,b0=a0+1,a1=start+2*k2,b1=a1+1;
    Tri(a0,a1,b0);Tri(a1,b1,b0);
   }
   if(kappen){
    int ca=Ecke(a,-az);int cb=Ecke(b,az);
    for(int k=0;k<seiten;k++){
     int k2=(k+1)%seiten;float w=2f*Mathf.PI*k/seiten,w2=2f*Mathf.PI*k2/seiten;
     Vector3 r=x*Mathf.Cos(w)+y*Mathf.Sin(w),r2=x*Mathf.Cos(w2)+y*Mathf.Sin(w2);
     int pa=Ecke(a+r*ra,-az),pb=Ecke(a+r2*ra,-az),qa=Ecke(b+r*rb,az),qb=Ecke(b+r2*rb,az);
     Tri(ca,pb,pa);Tri(cb,qa,qb);
    }
   }
  }
  public void Band(List<Vector3> p,float w0,float w1){
   int n=p.Count;if(n<2)return;
   var li=new int[n];var ri=new int[n];var lb=new int[n];var rb=new int[n];
   for(int i=0;i<n;i++){
    Vector3 vor=p[Mathf.Min(n-1,i+1)]-p[Mathf.Max(0,i-1)];
    vor.y=0f;if(vor.sqrMagnitude<1e-8f)vor=Vector3.forward;vor.Normalize();
    Vector3 seite=Vector3.Cross(Vector3.up,vor).normalized;
    float w=Mathf.Lerp(w0,w1,n<=1?0f:i/(float)(n-1));
    Vector3 l=p[i]+seite*w*.5f,r=p[i]-seite*w*.5f;
    li[i]=Ecke(l,Vector3.up);ri[i]=Ecke(r,Vector3.up);lb[i]=Ecke(l,Vector3.down);rb[i]=Ecke(r,Vector3.down);
   }
   for(int i=0;i<n-1;i++){
    Tri(li[i],ri[i],ri[i+1]);Tri(li[i],ri[i+1],li[i+1]);
    Tri(lb[i],rb[i+1],rb[i]);Tri(lb[i],lb[i+1],rb[i+1]);
   }
  }
  public Mesh Fertig(string name){
   var m=new Mesh();m.name=name;
   if(V.Count>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   m.SetVertices(V);m.SetNormals(N);m.SetUVs(0,UV);m.SetTriangles(T,0);m.RecalculateBounds();return m;
  }
 }

 static float S(float a,float b,float x){float t=Mathf.Clamp01((x-a)/(b-a));return t*t*(3f-2f*t);}
 static float Zufall(int a,int b,int c){
  unchecked{
   uint h=(uint)a*374761393u+(uint)b*668265263u+(uint)c*2246822519u;
   h=(h^(h>>13))*1274126177u;h^=h>>16;
   return (h&0xFFFFFF)/16777216f;
  }
 }

 Mesh BaueFarn(int variante){
  float L=.43f+variante*.055f;float W=.030f+variante*.006f;float phase=variante*1.7f;
  int ns=12,nv=4;
  var pos=new Vector3[ns+1,nv+1];
  for(int i=0;i<=ns;i++){
   float s=i/(float)ns;
   for(int j=0;j<=nv;j++){
    float v=-1f+2f*j/nv;
    float w=W*(.28f+.58f*S(0f,.14f,s)-.12f*S(.2f,.5f,s))*(1f-.78f*S(.78f,1f,s));
    float twist=.28f*Mathf.Sin(s*5.1f+phase)*s;
    float x=v*w*Mathf.Cos(twist)+.004f*Mathf.Sin(s*26f+phase)*v*v;
    float y=L*(.52f*Mathf.Sin(Mathf.PI*s*.90f)+.015f*s-.16f*s*s*s)+v*w*Mathf.Sin(twist)*.6f+.006f*(1f-v*v)+.003f*Mathf.Sin(s*19f+v*2f+phase)*Mathf.Abs(v);
    float z=L*(s*.92f)+.003f*Mathf.Sin(s*13f+phase);
    pos[i,j]=new Vector3(x,y,z);
   }
  }
  var b=new Netzbau();var vf=new int[ns+1,nv+1];var vb=new int[ns+1,nv+1];
  for(int i=0;i<=ns;i++)for(int j=0;j<=nv;j++){
   Vector3 dS=pos[Mathf.Min(ns,i+1),j]-pos[Mathf.Max(0,i-1),j];
   Vector3 dV=pos[i,Mathf.Min(nv,j+1)]-pos[i,Mathf.Max(0,j-1)];
   Vector3 nrm=Vector3.Cross(dS,dV);
   if(nrm.sqrMagnitude<1e-12f)nrm=Vector3.up;else nrm.Normalize();
   vf[i,j]=b.Ecke(pos[i,j],nrm);vb[i,j]=b.Ecke(pos[i,j],-nrm);
  }
  for(int i=0;i<ns;i++)for(int j=0;j<nv;j++){
   int a0=vf[i,j],b0=vf[i+1,j],c0=vf[i,j+1],d0=vf[i+1,j+1];
   b.Tri(a0,b0,c0);b.Tri(c0,b0,d0);
   int a1=vb[i,j],b1=vb[i+1,j],c1=vb[i,j+1],d1=vb[i+1,j+1];
   b.Tri(a1,c1,b1);b.Tri(c1,d1,b1);
  }
  return b.Fertig("Karsttiere Hirschzungenfarn "+variante);
 }

 Mesh BaueMyzel(int variante){
  var b=new Netzbau();int haupt=6+variante;
  for(int h=0;h<haupt;h++){
   float r1=Zufall(77,variante,h*13+1),r2=Zufall(77,variante,h*13+2),r3=Zufall(77,variante,h*13+3);
   float wink=Mathf.Lerp(-1.15f,1.15f,haupt<=1?0f:h/(float)(haupt-1))+(r1-.5f)*.22f;
   float len=.16f+.15f*r2;var pts=new List<Vector3>();int n=6;
   for(int k=0;k<n;k++){
    float t=k/(float)(n-1);float r=.012f+len*t;float w=wink+(r3-.5f)*.42f*t;
    pts.Add(new Vector3(Mathf.Sin(w)*r,.003f+.002f*t+.0015f*Mathf.Sin(t*8f+h),Mathf.Cos(w)*r));
   }
   b.Band(pts,.008f+.005f*r1,.024f+.022f*r3);
   for(int f=0;f<2;f++){
    float st=.38f+.25f*f+.1f*r2;if(st>.88f)st=.7f;
    Vector3 basis=pts[(int)(st*(n-1))];float rf=Zufall(77,variante,h*29+f+7);
    float wf=Mathf.Atan2(basis.x,basis.z)+(f==0?-1f:1f)*(.45f+.45f*rf);
    float lf=.045f+.055f*r1;var fp=new List<Vector3>();
    for(int k=0;k<4;k++){
     float t=k/3f;float r=t*lf;
     fp.Add(new Vector3(basis.x+Mathf.Sin(wf)*r,.004f+.002f*t+.001f*Mathf.Sin(t*5f),basis.z+Mathf.Cos(wf)*r));
    }
    b.Band(fp,.006f,.012f+.008f*rf);
   }
  }
  int kn=5+variante;
  for(int k=0;k<kn;k++){
   float r1=Zufall(88,variante,k*11+1),r2=Zufall(88,variante,k*11+2),r3=Zufall(88,variante,k*11+3);
   float w=Mathf.Lerp(-2.25f,2.25f,kn<=1?0f:k/(float)(kn-1))+(r1-.5f)*.25f;
   float r=.04f+.15f*r2;float rad=.009f+.010f*r3;
   Vector3 c=new Vector3(Mathf.Sin(w)*r,rad*.42f,Mathf.Cos(w)*r);
   b.Ellipsoid(c,new Vector3(rad,rad*.82f,rad),8,5);
  }
  return b.Fertig("Karsttiere Holzmyzel "+variante);
 }

 Mesh BaueSpinnenKoerper(){
  var b=new Netzbau();
  b.Ellipsoid(new Vector3(0f,.016f,-.010f),new Vector3(.015f,.011f,.021f),12,7);
  b.Ellipsoid(new Vector3(0f,.019f,.026f),new Vector3(.021f,.017f,.030f),14,8);
  for(int s=-1;s<=1;s+=2){
   b.Zylinder(new Vector3(s*.006f,.013f,.010f),new Vector3(s*.0045f,.006f,.030f),.0038f,.0022f,6,true);
   b.Zylinder(new Vector3(s*.009f,.014f,.008f),new Vector3(s*.018f,.008f,.034f),.0030f,.0015f,5,true);
   b.Ellipsoid(new Vector3(s*.006f,.026f,-.016f),new Vector3(.003f,.0025f,.003f),6,4);
   b.Ellipsoid(new Vector3(s*.010f,.025f,-.006f),new Vector3(.0025f,.002f,.0025f),6,4);
  }
  return b.Fertig("Karsttiere Spinnenkoerper");
 }

 Mesh BaueSpinnenBein(){
  var b=new Netzbau();
  Vector3 p0=Vector3.zero,p1=new Vector3(.034f,.025f,0f),p2=new Vector3(.077f,.017f,0f),p3=new Vector3(.105f,.002f,0f);
  b.Zylinder(p0,p1,.0050f,.0042f,6,true);
  b.Zylinder(p1,p2,.0042f,.0032f,6,true);
  b.Zylinder(p2,p3,.0032f,.0011f,6,true);
  b.Ellipsoid(p1,new Vector3(.005f,.005f,.005f),7,4);
  b.Ellipsoid(p2,new Vector3(.0038f,.0038f,.0038f),7,4);
  return b.Fertig("Karsttiere Spinnenbein");
 }

 Mesh BaueFlatterKoerper(){
  var b=new Netzbau();
  b.Ellipsoid(new Vector3(0f,.056f,0f),new Vector3(.023f,.038f,.020f),12,8);
  b.Ellipsoid(new Vector3(0f,.099f,.003f),new Vector3(.018f,.018f,.018f),12,7);
  for(int s=-1;s<=1;s+=2){
   b.Zylinder(new Vector3(s*.010f,.108f,0f),new Vector3(s*.016f,.137f,-.002f),.0075f,.0014f,6,true);
   b.Zylinder(new Vector3(s*.0075f,.025f,0f),new Vector3(s*.009f,.004f,0f),.0026f,.0020f,5,true);
   b.Zylinder(new Vector3(s*.009f,.004f,0f),new Vector3(s*.012f,.0015f,.004f),.0020f,.0008f,5,true);
  }
  b.Ellipsoid(new Vector3(0f,.112f,.014f),new Vector3(.008f,.007f,.008f),8,5);
  return b.Fertig("Karsttiere Fledermauskoerper");
 }

 Mesh BaueFluegel(int seite){
  var b=new Netzbau();float s=seite>=0?1f:-1f;
  Vector3 shoulder=Vector3.zero;
  Vector3 wrist=new Vector3(s*.060f,.005f,.004f);
  Vector3[] finger={
   shoulder, wrist, new Vector3(s*.150f,.012f,-.008f), new Vector3(s*.148f,-.004f,-.050f),
   new Vector3(s*.120f,-.008f,-.078f), new Vector3(s*.075f,-.006f,-.090f)
  };
  // Membran als doppelseitige Faechel zwischen Arm und Fingern.
  Vector3[] rootP={wrist,finger[2],finger[3],finger[4],finger[5]};
  Vector3[] mittel={wrist,finger[2],finger[3],finger[4],finger[5]};
  var front=new int[5];var back=new int[5];
  for(int i=0;i<5;i++){
   Vector3 p=mittel[i];Vector3 nrm=Vector3.Cross(new Vector3(s*.01f,.035f,0f),p-wrist);
   if(nrm.sqrMagnitude<1e-9f)nrm=Vector3.up;else nrm.Normalize();
   front[i]=b.Ecke(p,nrm);back[i]=b.Ecke(p,-nrm);
  }
  for(int i=0;i<4;i++){
   // Faechel vom Handgelenk zu den Fingerenden, mit etwas Camber.
   b.Tri(front[0],front[i],front[i+1]);b.Tri(back[0],back[i+1],back[i]);
  }
  // Koerpernahe Membran zwischen Schulter und erstem Finger.
  Vector3 near0=shoulder+new Vector3(s*.010f,.018f,-.028f);
  Vector3 near1=wrist+new Vector3(0f,.004f,-.032f);
  Vector3 nrmN=new Vector3(s*.25f,.65f,-.7f).normalized;
  int f0=b.Ecke(shoulder,nrmN),f1=b.Ecke(wrist,nrmN),f2=b.Ecke(near1,nrmN),f3=b.Ecke(near0,nrmN);
  b.Tri(f0,f1,f2);b.Tri(f0,f2,f3);
  int b0=b.Ecke(shoulder,-nrmN),b1=b.Ecke(wrist,-nrmN),b2=b.Ecke(near1,-nrmN),b3=b.Ecke(near0,-nrmN);
  b.Tri(b0,b2,b1);b.Tri(b0,b3,b2);
  // Arm- und Fingerknoepfel als duenne Roehren.
  b.Zylinder(shoulder,wrist,.0036f,.0028f,5,true);
  for(int i=2;i<=5;i++)b.Zylinder(wrist,finger[i],.0024f,.0010f,5,true);
  b.Zylinder(wrist,finger[2],.0026f,.0011f,5,true);
  b.Zylinder(shoulder,near0,.0022f,.0012f,4,true);
  b.Zylinder(near0,near1,.0014f,.0010f,4,true);
  return b.Fertig("Karsttiere Fledermausfluegel "+(seite<0?"L":"R"));
 }

 Mesh BaueKrebs(int variante){
  var b=new Netzbau();float L=.052f;int seg=8;
  for(int i=0;i<seg;i++){
   float s=i/(float)(seg-1);float z=(s-.5f)*L;
   float y=.003f*Mathf.Sin(s*Mathf.PI)+(variante==0?.007f:-.006f)*Mathf.Sin(s*Mathf.PI*1.25f);
   float rr=.0052f+.0020f*Mathf.Sin(s*Mathf.PI);
   b.Ellipsoid(new Vector3(0f,y,z),new Vector3(rr*.72f,rr*1.22f,L*.086f),8,5);
  }
  b.Ellipsoid(new Vector3(0f,0f,-L*.54f),new Vector3(.0048f,.0072f,.0066f),8,5);
  for(int s=-1;s<=1;s+=2){
   b.Zylinder(new Vector3(s*.0022f,.0035f,-L*.57f),new Vector3(s*.010f,.009f,-L*.97f),.0008f,.00035f,4,false);
   b.Zylinder(new Vector3(s*.0022f,-.001f,-L*.57f),new Vector3(s*.007f,-.002f,-L*1.06f),.0008f,.00035f,4,false);
   for(int l=0;l<7;l++){
    float t=.12f+l*.095f;float z=(t-.5f)*L;float y=.003f*Mathf.Sin(t*Mathf.PI);
    b.Zylinder(new Vector3(s*.0028f,y-.0035f,z),new Vector3(s*.0105f,y-.0105f,z+.0025f),.00085f,.00035f,4,false);
   }
   b.Zylinder(new Vector3(s*.0020f,.0035f,L*.43f),new Vector3(s*.012f,.004f,L*.62f),.0008f,.00035f,4,false);
   b.Zylinder(new Vector3(s*.0018f,.0010f,L*.43f),new Vector3(s*.008f,-.004f,L*.66f),.0008f,.00035f,4,false);
   b.Zylinder(new Vector3(s*.0015f,-.0015f,L*.43f),new Vector3(s*.004f,-.010f,L*.60f),.0007f,.00035f,4,false);
  }
  return b.Fertig("Karsttiere Hoehlenflohkrebs "+variante);
 }

 // ---- Aufraeumen ----
 static void Zerstoere(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 void PruefeLebendig(){
  if(entsorgt||anlagen==null)throw new ObjectDisposedException("Karsttiere");
 }

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  Zerstoere(wurzel);wurzel=null;
  if(alleNetze!=null){for(int i=0;i<alleNetze.Count;i++)Zerstoere(alleNetze[i]);alleNetze.Clear();alleNetze=null;}
  farnNetze=null;myzelNetze=null;krebsNetze=null;spinneKoerperNetz=null;spinneBeinNetz=null;
  flatterKoerperNetz=null;flatterFluegelR=null;flatterFluegelL=null;
  if(stoffe!=null){for(int i=0;i<stoffe.Length;i++)Zerstoere(stoffe[i]);stoffe=null;}
  stoffFarn=null;stoffMyzel=null;stoffSpinne=null;stoffSpinneBein=null;stoffSeide=null;stoffFleder=null;stoffFluegel=null;stoffKrebs=null;
  if(anlagen!=null){for(int i=0;i<anlagen.Count;i++){anlagen[i].Ort=null;anlagen[i].Go=null;anlagen[i].Gelenke=null;anlagen[i].Ruhe=null;anlagen[i].BasisSkala=null;anlagen[i].Bahn=null;}anlagen=null;}
  if(raeume!=null){raeume.Clear();raeume=null;}
  eltern=null;gang=null;wasser=null;shader=null;
  sichtbarePflanzen=0;sichtbareTiere=0;niphargusSichtbar=0;
 }

 // ---- eigener statischer Pruefeinstieg ----
 static void Erwarte(bool bedingung,string grund){
  if(!bedingung)throw new InvalidOperationException("Karsttiere D35: "+grund);
 }

 static Anlage Erste(Karsttiere k,string artId){
  for(int i=0;i<k.anlagen.Count;i++)if(k.anlagen[i].Raum.ArtId==artId)return k.anlagen[i];
  return null;
 }

 static string Signatur(Karsttiere k){
  var sb=new StringBuilder();
  for(int i=0;i<k.anlagen.Count;i++){
   Anlage a=k.anlagen[i];Vector3 p=a.Ort.localPosition;Quaternion q=a.Ort.localRotation;
   sb.Append(a.Raum.Kennung).Append('@').Append(p.x.ToString("F4",CultureInfo.InvariantCulture)).Append(',')
     .Append(p.y.ToString("F4",CultureInfo.InvariantCulture)).Append(',').Append(p.z.ToString("F4",CultureInfo.InvariantCulture)).Append('/')
     .Append(q.x.ToString("F3",CultureInfo.InvariantCulture)).Append(',').Append(q.y.ToString("F3",CultureInfo.InvariantCulture)).Append(',')
     .Append(q.z.ToString("F3",CultureInfo.InvariantCulture)).Append(',').Append(q.w.ToString("F3",CultureInfo.InvariantCulture)).Append(';');
  }
  return sb.ToString();
 }

 static string Zustand(Karsttiere k){
  var sb=new StringBuilder();
  sb.Append(k.zeit.ToString("R",CultureInfo.InvariantCulture)).Append('|').Append(k.feuchteAnregung.ToString("R",CultureInfo.InvariantCulture));
  for(int i=0;i<k.anlagen.Count;i++){
   Anlage a=k.anlagen[i];Vector3 p=a.Ort.localPosition;Quaternion q=a.Ort.localRotation;Vector3 s=a.Ort.localScale;
   sb.Append('|').Append(a.Sichtbar?1:0).Append(',').Append(p.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(p.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(p.z.ToString("R",CultureInfo.InvariantCulture))
     .Append(',').Append(q.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(q.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(q.z.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(q.w.ToString("R",CultureInfo.InvariantCulture))
     .Append(',').Append(s.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(s.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(s.z.ToString("R",CultureInfo.InvariantCulture))
     .Append(',').Append(a.Reiz.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(a.FlugZeit.ToString("R",CultureInfo.InvariantCulture));
   if(a.Gelenke!=null)for(int j=0;j<a.Gelenke.Length;j++){
    Quaternion gq=a.Gelenke[j].localRotation;Vector3 gs=a.Gelenke[j].localScale;
    sb.Append('{').Append(gq.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(gq.y.ToString("R",CultureInfo.InvariantCulture)).Append(',')
      .Append(gq.z.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(gq.w.ToString("R",CultureInfo.InvariantCulture)).Append(',')
      .Append(gs.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(gs.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(gs.z.ToString("R",CultureInfo.InvariantCulture)).Append('}');
   }
  }
  return sb.ToString();
 }

 static void PruefeBau(Karsttiere k,HoehlenTyp typ){
  string was=typ.ToString();
  Erwarte(k.Wurzel!=null&&k.Wurzel.transform.parent==k.Eltern,was+": Wurzel nicht am Eltern-Transform");
  Erwarte(k.anlagen!=null&&k.anlagen.Count>0,was+": keine Lebensraeume");
  for(int i=0;i<k.anlagen.Count;i++){
   Anlage a=k.anlagen[i];Lebensraum r=a.Raum;
   ArtenEintrag eintrag;
   Erwarte(Artenbuch.Suche(r.ArtId,out eintrag)&&!eintrag.Fiktiv,was+": unbekannte oder fiktive Art "+r.ArtId);
   Erwarte(r.Kennung.StartsWith(k.Gang.Kennung,StringComparison.Ordinal),was+": Kennung ohne echte Gang-ID");
   Erwarte(a.Ort!=null&&a.Ort.parent==k.Wurzel.transform,was+": Anlage nicht unter Wurzel");
   Erwarte(a.Ort.gameObject.activeSelf==a.Sichtbar,was+": Sichtbarkeit nicht am Objekt");
   if(r.Art==ArtNipho){
    Erwarte(r.WasserKnoten>=0&&r.WasserKnoten<k.Wasser.Knoten,was+": ungueltiger Wasserknoten");
    Erwarte(r.PotenzialEignung>0f,was+": Flohkrebs ohne Eignungspotenzial");
    Erwarte(!r.Wandgebunden&&r.Tier,was+": Flohkrebs falsch klassifiziert");
   }else{
    Erwarte(r.Kante>=0&&r.Kante<k.Gang.Kantenzahl&&r.Ast>=0,was+": ungueltige echte Kante");
    Erwarte(r.Eignung>0f&&Mathf.Abs(r.Eignung-Hoehlenleben.Eignung(r.ArtId,r.Standort))<1e-4f,was+": Eignung stimmt nicht mit Hoehlenleben ueberein");
   }
   HoehlenOrt o=k.Gang.Abfrage(r.Ort);
   Erwarte(o.Innen,was+": Anker ausserhalb des Hohlraums");
   if(r.Art==ArtFarn||r.Art==ArtMyzel){
    Erwarte(r.Wandgebunden&&o.Wandabstand<=.40f&&!k.Gang.Begehbar(r.Ort),was+": Bewuchs nicht an der Wand ausserhalb der Gehlinie");
    Erwarte(r.Welt.y>=o.Boden-.02f&&r.Welt.y<=o.Boden+.08f,was+": Bewuchs nicht bodenverankert");
   }else if(r.Art==ArtSpinne){
    Erwarte(r.Wandgebunden&&o.Wandabstand<=2.05f,was+": Spinne nicht wandgebunden");
    Erwarte(r.Welt.y>o.Boden+.12f&&r.Welt.y<=o.Decke+.02f,was+": Spinne nicht an der Wandflaeche");
    Erwarte(a.Gelenke!=null&&a.Gelenke.Length==8,was+": Spinne nicht achtbeinig");
   }else if(r.Art==ArtFlatter){
    Erwarte(r.Wandgebunden&&o.Decke-r.Welt.y>=0f&&o.Decke-r.Welt.y<=.10f,was+": Fledermaus nicht am Gewoelbe verankert");
    Erwarte(r.Welt.y>o.Boden+.25f,was+": Fledermaus zu bodennah");
    Erwarte(a.Gelenke!=null&&a.Gelenke.Length==2,was+": Fledermaus ohne zwei Fluegel");
   }
  }
  var filter=k.Wurzel.GetComponentsInChildren<MeshFilter>(true);
  var renderer=k.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
  Erwarte(filter.Length>0&&renderer.Length>0,was+": keine sichtbaren Netze");
  for(int i=0;i<renderer.Length;i++){
   var rr=renderer[i];Erwarte(rr.sharedMaterial!=null&&Array.IndexOf(k.stoffe,rr.sharedMaterial)>=0,was+": fremdes oder erzeugtes Material");
   var mf=rr.GetComponent<MeshFilter>();Erwarte(mf!=null&&mf.sharedMesh!=null&&mf.sharedMesh.vertexCount>0&&mf.sharedMesh.triangles.Length>0,was+": leeres Netz");
  }
  Erwarte(k.Wurzel.GetComponentsInChildren<Collider>(true).Length==0,was+": unerwarteter Collider");
 }

 public static string Pruefen(){
  GameObject pruef=new GameObject("Karsttiere D35 Pruefung");
  int gesamtFarn=0,gesamtMyzel=0,gesamtSpinne=0,gesamtFlatter=0,gesamtNipho=0,gesamtZweig=0;
  try{
   HoehlenTyp[] typen={HoehlenTyp.Block,HoehlenTyp.Tief,HoehlenTyp.Tiefste};
   Vector2 ursprung=new Vector2(50f,40f);float eingang=120f;int saat=35;
   for(int ti=0;ti<typen.Length;ti++){
    HoehlenTyp typ=typen[ti];string was=typ.ToString();
    var g1=new Hoehlengang("karst-d35-"+was,typ,31,eingang,ursprung);
    var g2=new Hoehlengang("karst-d35-"+was,typ,31,eingang,ursprung);
    var w1=new Hoehlenwasser(g1);var w2=new Hoehlenwasser(g2);
    Karsttiere a=null,b=null;
    try{
     a=new Karsttiere(pruef.transform,g1,w1,.85f,saat);
     b=new Karsttiere(pruef.transform,g2,w2,.85f,saat);
     PruefeBau(a,typ);PruefeBau(b,typ);
     Erwarte(Signatur(a)==Signatur(b),was+": Aufbau nicht deterministisch");
     Erwarte(a.Anzahl(Hirschzungenfarn)>0,was+": Hirschzungenfarn fehlt");
     Erwarte(a.Anzahl(Holzmyzel)>0,was+": Holzmyzel fehlt");
     Erwarte(a.Anzahl(Hoehlenspinne)>0,was+": Hoehlenspinne fehlt");
     Erwarte(a.Anzahl(KleineFledermaus)>0,was+": Kleine Fledermaus fehlt");
     Erwarte(a.Anzahl(Hoehlenflohkrebs)>0,was+": kein Flohkrebs-Potenzial");
     Erwarte(a.Sichtbar(Hoehlenflohkrebs)==0,was+": Flohkrebs im trockenen Gang sichtbar");
     for(int i=0;i<a.anlagen.Count;i++){
      if(a.anlagen[i].Raum.Ast>0)gesamtZweig++;
      if(a.anlagen[i].Raum.Art==ArtFarn)gesamtFarn++;
      else if(a.anlagen[i].Raum.Art==ArtMyzel)gesamtMyzel++;
      else if(a.anlagen[i].Raum.Art==ArtSpinne)gesamtSpinne++;
      else if(a.anlagen[i].Raum.Art==ArtFlatter)gesamtFlatter++;
      else if(a.anlagen[i].Raum.Art==ArtNipho)gesamtNipho++;
     }
     Erwarte(a.Anzahl(Hoehlenspinne)<12&&a.Anzahl(Hirschzungenfarn)<16,was+": ungewoehnlich gleichfoermige Dichte");
     Erwarte(gesamtZweig>0,was+": kein Lebensraum in einem Seitenzweig");

     // Materialien bleiben ueber alle Aktionen dieselben Instanzen.
     Material[] stoffKopie=(Material[])a.stoffe.Clone();
     var rendVor=a.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
     string zustandVor=Zustand(a);
     a.Tick(0f);a.Tick(-1f);a.Tick(float.NaN);
     Erwarte(Zustand(a)==zustandVor,was+": Pause veraendert den Zustand");
     a.Aktualisieren();Erwarte(Zustand(a)==zustandVor,was+": Aktualisieren veraendert Darstellungszustand");

     // Fluegelanimation der Fledermaus.
     Anlage flat=Erste(a,KleineFledermaus);
     Quaternion fluegelVor=flat.Gelenke[0].localRotation;float fluegelMax=0f;
     for(int i=0;i<14;i++){a.Tick(.06f);fluegelMax=Mathf.Max(fluegelMax,Quaternion.Angle(fluegelVor,flat.Gelenke[0].localRotation));}
     Erwarte(fluegelMax>1.5f,was+": Fledermausfluegel bewegen sich nicht");
     Erwarte(Zustand(a)!=zustandVor,was+": Animation ohne Wirkung");

     // Ortlich reagierendes Tier: Spinne zieht sich bei Stoerung zurueck und kommt danach zur Ruhe.
     Anlage spinne=Erste(a,Hoehlenspinne);Vector3 spPos=spinne.Ort.position;
     string spinneRuhe=Zustand(a);
     int getroffen=a.Stoeren(spPos,1.2f,.9f);
     Erwarte(getroffen>0&&spinne.Reiz>.5f,was+": Spinne reagiert nicht auf Stoerung");
     a.Tick(.05f);
     Erwarte(spinne.Reiz>.3f&&spinne.Ort.localPosition!=spinne.RuheWelt,was+": Spinne zieht sich nicht zurueck");
     for(int i=0;i<40;i++)a.Tick(.25f);
     Erwarte(spinne.Reiz<.05f,was+": Spinne beruhigt sich nicht");
     Erwarte(Zustand(a)!=spinneRuhe,was+": Spinne ohne Ortsreaktion");

     // Wetterreaktion ohne Eingriff in Hoehlenwasser.
     float fVor=a.FeuchteAnregung;a.Wetter(90f,6f);
     for(int i=0;i<40;i++)a.Tick(.25f);
     Erwarte(a.FeuchteAnregung>fVor+.05f,was+": Wetterreaktion der Feuchte fehlt");
     a.Wetter(0f,12f);

     // Echte Materialwiederbenutzung nach allen Laeufen.
     var rendNach=a.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
     Erwarte(rendVor.Length==rendNach.Length,was+": Rendereranzahl veraendert");
     for(int i=0;i<rendNach.Length;i++)Erwarte(Array.IndexOf(stoffKopie,rendNach[i].sharedMaterial)>=0,was+": Material nach Lauf ersetzt");
     for(int i=0;i<stoffKopie.Length;i++)Erwarte(Array.IndexOf(a.stoffe,stoffKopie[i])>=0,was+": Stoffliste veraendert");

     // Pegelwechsel: niedrigsten echten Wasserknoten fluten, Flohkrebs erscheint nur im Suesswasser.
     int tief=0;float tiefBoden=float.PositiveInfinity;
     for(int i=0;i<w1.Knoten;i++){float bo=w1.Knoteninfo(i).Boden;if(bo<tiefBoden){tiefBoden=bo;tief=i;}}
     double menge=.30*w1.Knoteninfo(tief).Kapazitaet;
     double acc=w1.Einspeisen(tief,menge);Erwarte(acc>0,was+": Flutung nicht annehmbar");
     w1.Voran(.25f,0f);
     string wasserVor=w1.Speichern();a.Aktualisieren();
     Erwarte(w1.Speichern()==wasserVor,was+": Aktualisieren veraendert das Wasser");
     Erwarte(a.AnzahlSichtbarNipho()>0,was+": Flohkrebs erscheint nach Flutung nicht");
     for(int i=0;i<a.anlagen.Count;i++){
      Anlage aa=a.anlagen[i];
      if(aa.Raum.Art!=ArtNipho||!aa.Sichtbar)continue;
      Erwarte(aa.Raum.Standort.SuesswasserVerbunden&&aa.Raum.Eignung>0f,was+": sichtbarer Flohkrebs ohne Suesswasser-Eignung");
     }
     a.Tick(.08f);
     for(int i=0;i<a.anlagen.Count;i++){
      Anlage aa=a.anlagen[i];
      if(aa.Raum.Art!=ArtNipho||!aa.Sichtbar)continue;
      float pegel=w1.Pegel(aa.Raum.Ort);HoehlenOrt oq=g1.Abfrage(aa.Raum.Ort);
      Erwarte(aa.Ort.position.y<pegel-.005f&&aa.Ort.position.y>oq.Boden-.02f,was+": Flohkrebs nicht im gefluteten Hohlraum");
     }
     a.Aktualisieren();Erwarte(a.AnzahlSichtbarNipho()>0,was+": Flohkrebs nach Pegelanstieg verschwunden");
     w1.Zuruecksetzen();a.Aktualisieren();
     Erwarte(a.AnzahlSichtbarNipho()==0,was+": Flohkrebs bleibt nach Trockenfall sichtbar");

     // Dispose: b zuerst, dann a; danach keine Ressourcen und keine Benutzung mehr.
     b.Dispose();
     Erwarte(b.Entsorgt&&b.Wurzel==null&&b.stoffe==null&&b.farnNetze==null,was+": Dispose b unvollstaendig");
     b.Dispose();
     bool bWarf=false;try{b.Aktualisieren();}catch(ObjectDisposedException){bWarf=true;}
     Erwarte(bWarf,was+": Aktualisieren nach Dispose b ohne Ausnahme");
     b=null;
     a.Dispose();
     Erwarte(a.Entsorgt&&a.Wurzel==null&&a.stoffe==null&&a.farnNetze==null&&a.myzelNetze==null&&a.krebsNetze==null&&a.spinneKoerperNetz==null&&a.flatterFluegelR==null&&a.stoffFarn==null&&a.stoffKrebs==null,was+": Dispose haelt Ressourcen");
     Erwarte(a.anlagen==null&&a.raeume==null,was+": Dispose haelt Anlagen");
     a.Dispose();
     bool aWarf=false;try{a.Aktualisieren();}catch(ObjectDisposedException){aWarf=true;}
     Erwarte(aWarf,was+": Aktualisieren nach Dispose ohne Ausnahme");
     bool tWarf=false;try{a.Tick(.1f);}catch(ObjectDisposedException){tWarf=true;}
     Erwarte(tWarf,was+": Tick nach Dispose ohne Ausnahme");
     a=null;
    }finally{
     if(a!=null)a.Dispose();if(b!=null)b.Dispose();
    }
   }
   Erwarte(gesamtFarn>0&&gesamtMyzel>0&&gesamtSpinne>0&&gesamtFlatter>0&&gesamtNipho>0, "Karsttiere: bevorzugte Arten fehlen");
   if(!Application.isPlaying)Erwarte(pruef.transform.childCount==0,"Karsttiere: Pruefwurzel nicht leer");
   return "Karsttiere D35 ok: 3 Tiefen, Farn/Myzel/Spinne/Fledermaus/Flohkrebs, echte Kanten und Zweige, Wandanbindung, Licht/Feuchte/Wasser, Fluegelschlag, Ortsreaktion, Pegelwechsel, Pause, Wetter, Dispose sauber";
  }finally{
   if(pruef!=null)Zerstoere(pruef);
  }
 }

 int AnzahlSichtbarNipho(){
  int n=0;for(int i=0;i<anlagen.Count;i++)if(anlagen[i].Sichtbar&&anlagen[i].Raum.Art==ArtNipho)n++;return n;
 }
}
}
