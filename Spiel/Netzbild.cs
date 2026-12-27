using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
// Visual-only consumer of a complete main-thread snapshot. The server owns
// position, identity and health; no colliders, combat or persistence here.
public partial class Fahrt {
 const int NetzMax=64;internal const int NetzEchteMax=4;const float NetzWeite=100f,NetzNah=24f,NetzFern=34f;
 sealed class NetzBildEintrag {public int id,modell,stufe;public SammelEintrag sammelEintrag;public float stufenZeit=-9,bereitSeit=-1,wartetSeit;public bool wartet;
   public int zauberRolle,zauberArt;public Vector2 zauberZiel;public float zauberStart;public bool vonServer,ausloesen;public string form,art,zeug,beruf;public int stammt;public Transform abzeichen;public Werkzeichen werk;public Werkmuetze hut;public Werkschurz schuerze;public Transform kopfsitz,hueftgurt;public Herkunftszeichen siegel;public GameObject root,inhalt;public Gestalt person;public VierteFigurRig rig;public Mass mass;public FalkMaterial material;public NetzPaket paket;public Feuerperson feuer;public Feuergast gast;public float steht;public Spielerin spielfigur;public Jagdruestung ruestung;public FalkBild falk;public FalkSatz falkSatz;public string ausruestungsSignatur,fernSignatur,fern0,fern1,fern2,fernWaffe,aus0,aus1,aus2;public bool original;public Reisefernfigur fern;public Sammelfigur sammel;public Schlackenwacht wache;public string labelName,anzeige;public Vector2 ort;public float winkel,zeit,laufZeit,aktionZeit,arbeitZeit,lodWarten,sichtBis;public string letzteAktion;public Vector3 sichtKamera,sichtPunkt;public bool sichtbar;public float ansageAb,ansage,lage;}
 struct NetzKandidat {public NetzFigur figur;public float abstand,wahl;public bool selbst;}
 readonly Dictionary<int,NetzBildEintrag> netzBilder=new Dictionary<int,NetzBildEintrag>();readonly List<NetzKandidat> netzKandidaten=new List<NetzKandidat>(320);
 readonly HashSet<int> netzIds=new HashSet<int>(),netzEchtSoll=new HashSet<int>();readonly List<int> netzFort=new List<int>();
 readonly GameObject[] netzPrefabs=new GameObject[4];readonly Mass[] netzMassen=new Mass[4];readonly bool[] netzFehler=new bool[4];bool netzVorbereitet;
 readonly HashSet<int> netzGruppeIds=new HashSet<int>();
 public void NetzgruppeSetzen(IEnumerable<int> ids){netzGruppeIds.Clear();if(ids!=null)foreach(int id in ids)if(id>0)netzGruppeIds.Add(id);}
 public Action<int,int,float> NetzAufstieg;public Action<int,Skelett,bool,bool,float> NetzHaltung; // O126: Stufe gestiegen (id, Stufe, Abstand²); Zuschlag auf die Pose (id, Rig, ruht, Hände frei, dt)
 public Func<Vector3,bool> NetzSichtlinie;public int NetzEigeneId;[NonSerialized]public int NetzRaum=-1;
 Material netzStoff,netzMetall;public Camera NetzAuge;
 public int NetzbildAnzahl=>netzBilder.Count;
 public int NetzbildEchte {get{int n=0;foreach(var e in netzBilder.Values)if(e.original)n++;return n;}}
 static bool NetzZahl(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
 static string NetzName(string name){if(string.IsNullOrEmpty(name))return "?";var s=new System.Text.StringBuilder();foreach(char c in name){if(s.Length>=24)break;if(!char.IsControl(c)&&c!='<'&&c!='>')s.Append(c);}return s.Length==0?"?":s.ToString();}
 // Form is authoritative when an old payload has no figurenId (JsonUtility gives zero).
 static int NetzModell(NetzFigur n){
  if(Feuerleute.Von(n) is Feuerperson a)return a.modell;
  if(n.form=="m")return 3;
  if(n.form!="w")return -1;
  if(n.art=="bewohner")return n.beruf=="schmied"?1:n.beruf=="feld"?2:n.beruf=="handel"?1:0;
  return n.figurenId>=0&&n.figurenId<=2?n.figurenId:0;
 }
 public void NetzbildVorbereiten(bool sammeln=false){if(sammeln)SammelVorrat();for(int i=0;i<4;i++){try{string name=i==3?"VierteFigur":Daten.Namen[i];netzPrefabs[i]=Resources.Load<GameObject>("Besetzung/"+name);if(netzPrefabs[i]!=null)netzMassen[i]=Mass.Lade(i==3?1:i);}catch(Exception){netzFehler[i]=true;}}if(!netzVorbereitet){netzVorbereitet=true;NetzPoolVorbereiten();}}
 internal Material Auslagenstoff()=>NetzMaterial(false);
 internal Material Auslagenmetall()=>NetzMaterial(true);
 Material NetzMaterial(bool metall){var m=metall?netzMetall:netzStoff;if(m!=null)return m;var shader=Daten.Effekt("Jagdmetall");m=new Material(shader){name=metall?"Netz · Metall":"Netz · Stoff",color=metall?new Color(.25f,.28f,.29f):new Color(.22f,.19f,.15f)};m.SetFloat("_Stueck",1);m.SetFloat("_Metallic",metall?.64f:.04f);m.SetFloat("_Glossiness",metall?.61f:.12f);if(metall)netzMetall=m;else netzStoff=m;return m;}

 NetzBildEintrag NetzNeu(NetzFigur n){var e=new NetzBildEintrag{id=n.id,modell=-1,ort=new Vector2(n.x,n.z),winkel=n.blick};e.root=new GameObject("Netzfigur "+n.id);e.root.transform.position=g.Szene(e.ort);e.root.transform.rotation=Quaternion.Euler(0,n.blick,0);return e;}
 void NetzInhaltWeg(NetzBildEintrag e){if(e.sammelEintrag!=null){e.sammelEintrag.benutzer--;e.sammelEintrag=null;}NetzZeichenWeg(e);NetzPaketZurueck(e.paket);e.paket=null;e.ruestung=null;e.falkSatz=null;e.falk=null;e.spielfigur=null;e.ausruestungsSignatur=null;e.aus0=e.aus1=e.aus2=null;if(e.gast!=null){FeuergastZurueck(e.gast);e.gast=null;e.person=null;}e.feuer=null;e.person?.Dispose();e.person=null;e.material?.Dispose();e.material=null;e.rig=null;e.mass=null;e.fern?.Dispose();e.fern=null;e.sammel?.Dispose();e.sammel=null;e.wache?.Dispose();e.wache=null;e.original=false;if(e.inhalt){e.inhalt.SetActive(false);UnityEngine.Object.Destroy(e.inhalt);}e.inhalt=null;}
 void NetzDarstellen(NetzBildEintrag e,NetzFigur n,bool original){
  var uhr=System.Diagnostics.Stopwatch.StartNew();NetzDarstellenJetzt(e,n,original);
  if(uhr.ElapsedMilliseconds>=(Ablauf.Test?100:250))Ablauf.Log($"Netzfigur {n.name} {(original?"voller Körper":"Fernstufe")}{(sammelHolt?" zur Anprobe":"")} in einem Bild gebaut: {uhr.ElapsedMilliseconds} ms");
 }
 // Leute mit eigenem Körper schon hinter dem Ladebild einmal ganz bauen und in den Vorrat legen. Sonst steht das Spiel beim Näherkommen Sekunden lang still.
 internal int NetzVorbauen(NetzFigur[] leute){
  int z=0;foreach(var n in leute){if(Feuerleute.Von(n)==null||netzBilder.TryGetValue(n.id,out var da)&&da.original)continue;
   var e=NetzNeu(n);try{NetzDarstellen(e,n,true);if(e.original)z++;}finally{NetzWeg(e);}}
  return z;
 }
 void NetzDarstellenJetzt(NetzBildEintrag e,NetzFigur n,bool original){
  // Der neue Körper macht genau dort weiter, wo der alte gerade steht (O168).
  var haltung=e.spielfigur?.rig??e.sammel?.Rig;bool stufe=e.inhalt!=null&&e.original!=original;if(stufe&&!NetzNurFern)e.stufenZeit=Time.unscaledTime; // erzwungene Ferne zählt nicht als Wechsel, sonst nimmt ein Fernerer den Platz

  NetzInhaltWeg(e);e.wartet=false;e.bereitSeit=-1;e.inhalt=new GameObject("Körper");e.inhalt.transform.SetParent(e.root.transform,false);
  // Helden senden den Drehwinkel um die Karten-Südachse. Ihr Rig blickt bei null nach Unity +Z.
  if(n.art=="held")e.inhalt.transform.localRotation=Quaternion.Euler(0,180,0);
  e.form=n.form;e.art=n.art;e.zeug=n.zeug;e.beruf=n.beruf;e.stammt=n.herkunft;e.modell=NetzModell(n);
  var feuer=e.feuer=Feuerleute.Von(n);
  try{
   if(original&&feuer!=null&&feuer.alte){
    var gast=e.gast=FeuergastHolen(feuer);e.person=gast.g;gast.g.ort.SetParent(e.inhalt.transform,false);gast.g.ort.localPosition=Vector3.zero;gast.g.ort.localRotation=Quaternion.Euler(0,180,0);
    if(haltung!=null&&!sammelHolt)gast.g.kopf.hof.r.Uebernehmen(haltung);gast.g.Spiele("idle",e.zeit,0);e.original=true;
   }
   else if(original&&(n.art=="held"||n.art=="bewohner")&&e.modell>=0&&!netzFehler[e.modell]){
    int id=e.modell;var paket=NetzPaketHolen(id,n.art=="bewohner"?feuer?.Arbeit??n.beruf??"":null);e.paket=paket;var person=e.spielfigur=paket.person;e.ruestung=paket.ruestung;e.falk=paket.falk;e.falkSatz=paket.falkSatz;e.falk?.Profil(n.art=="held"?(n.figurenId>=3?n.figurenId:3):feuer?.kopf??Reisegesicht.Beruf(n.beruf));person.ort.SetParent(e.inhalt.transform,false);person.ort.localPosition=Vector3.zero;person.ort.localScale=Vector3.one*(n.art!="bewohner"||feuer!=null?1f:n.form=="m"?n.beruf=="mueller"?1.024f:n.beruf=="tischler"?1.012f:.966f:n.beruf=="feld"?.965f:n.beruf=="schmied"?1.014f:.983f);var gestalt=NetzGestalt(n);if(gestalt!=null)person.ort.localScale*=gestalt.Mass;person.ort.localRotation=Quaternion.identity;person.ort.gameObject.SetActive(true);
    if(id!=3&&NetzAuge&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null&&person.haar==null)person.Frisieren(NetzAuge,id);
    NetzGestaltAnlegen(paket,gestalt);if(feuer!=null){if(paket.falk!=null)FeuerMann(paket,feuer);else FeuerFrau(paket,feuer);}
    foreach(var renderer in e.inhalt.GetComponentsInChildren<SkinnedMeshRenderer>(true))renderer.updateWhenOffscreen=false;
    e.original=true;NetzAusstattung(e,n);if(haltung!=null&&!sammelHolt)person.rig.Uebernehmen(haltung);
   }
   if(e.original)NetzZeichenAnlegen(e,n);
  }catch(Exception ex){Ablauf.Log("Netzfigur "+e.modell+" vereinfacht: "+ex.GetType().Name+" "+ex.Message);if(e.modell>=0&&e.modell<4)netzFehler[e.modell]=true;NetzInhaltWeg(e);e.inhalt=new GameObject("Körper");e.inhalt.transform.SetParent(e.root.transform,false);}
  e.fern0=NetzSatzId(n,0);e.fern1=NetzSatzId(n,1);e.fern2=NetzSatzId(n,2);e.fernWaffe=n.waffe;
  if(!e.original){
    var unter=e.inhalt.transform;
    if(n.art=="gegner"&&g.Muehle&&NetzGegnerbild!=null){e.person=NetzGegnerbild(n);e.person.ort.SetParent(unter,false);e.person.ort.localPosition=Vector3.zero;e.person.ort.localRotation=Quaternion.identity;}
    else if(n.art=="gegner")
       e.wache=new Schlackenwacht(unter,n,NetzMaterial(false),NetzMaterial(true));
    else if(NetzSammelBereit(n) is SammelEintrag da){unter.localScale=da.mass;e.sammel=new Sammelfigur(unter,da.netz);if(feuer!=null)e.sammel.Haltung=(r,w,t)=>Feuerleute.Haltung(r,feuer,w,t);if(haltung!=null)e.sammel.Rig.Uebernehmen(haltung);da.benutzer++;e.sammelEintrag=da;}
    else if(!NetzPuppe(n)){e.wartet=true;e.wartetSeit=Time.unscaledTime;}
    else
       {e.fern=new Reisefernfigur(unter,n,NetzMaterial(false),NetzMaterial(true));unter.localScale=NetzFernmass(NetzGestalt(n),n.form=="m");}
  }


 }
 void NetzWeg(NetzBildEintrag e){NetzInhaltWeg(e);if(e.root)UnityEngine.Object.Destroy(e.root);}
 void NetzbildEintraegeLeeren(){NetzFallLeeren();foreach(var e in netzBilder.Values)NetzWeg(e);netzBilder.Clear();netzKandidaten.Clear();netzIds.Clear();netzEchtSoll.Clear();}
 public void NetzbildLoeschen(){netzFunken?.Dispose();netzFunken=null;NetzSammelnEnde();NetzbildEintraegeLeeren();NetzPoolLeeren();if(netzStoff)UnityEngine.Object.Destroy(netzStoff);if(netzMetall)UnityEngine.Object.Destroy(netzMetall);netzStoff=netzMetall=null;NetzAuge=null;}
 bool NetzEchtMoeglich(NetzKandidat c){var n=c.figur;int id=NetzModell(n);return (n.art=="held"||n.art=="bewohner")&&id>=0&&!netzFehler[id];}
 void NetzOriginaleWaehlen(int count){
  netzEchtSoll.Clear();if(NetzNurFern)return;
  // Die eigene Figur bleibt im Bild. Nahe Figuren verdrängen fernere,
  // erst ab etwa 2 m Abstandsvorteil wechselt das teure Modell.
  for(int slot=0;slot<NetzVoll;slot++){
     float beste=float.PositiveInfinity;int index=-1;
     for(int i=0;i<count;i++){
       var c=netzKandidaten[i];var n=c.figur;
       if(netzEchtSoll.Contains(n.id)||!NetzEchtMoeglich(c))continue;
       bool warNah=netzBilder.TryGetValue(n.id,out var e)&&e.original;
       float grenze=warNah?NetzFern:NetzNah;
       if(!c.selbst&&c.abstand>grenze*grenze)continue;
       bool frisch=e!=null&&Time.unscaledTime-e.stufenZeit<2.5f; // gerade erst gewechselt: noch nicht zurück
       float wert=c.selbst?-1000f:Mathf.Sqrt(c.abstand)-(warNah?frisch?4f:2f:frisch?-2f:0)-(netzGruppeIds.Contains(n.id)?.7f:0);
       if(wert<beste){beste=wert;index=i;}
     }
     if(index<0)break;
     netzEchtSoll.Add(netzKandidaten[index].figur.id);
  }
 }
 internal bool NetzOrt(int id,out Vector2 ort){bool da=netzBilder.TryGetValue(id,out var e);ort=da?e.ort:default;return da;}
 internal int NetzZahlFiguren=>Mathf.Min(NetzMax,netzKandidaten.Count);
 internal bool NetzPlakette(int idx,out NetzFigur figur,out Vector3 ort,out string name,out bool gruppe){
    figur=netzKandidaten[idx].figur;ort=default;name=null;gruppe=false;
    if(figur.id==NetzEigeneId||!netzBilder.TryGetValue(figur.id,out var e)||!e.sichtbar||e.inhalt==null)return false;
    bool freund=netzGruppeIds.Contains(figur.id);
    if(!freund&&netzKandidaten[idx].abstand>225)return false;
    ort=e.root.transform.position+Vector3.up*(e.art=="gegner"?2.24f:1.99f*NetzHoehe(figur));name=e.anzeige;gruppe=freund;
    return true;
 }
 public void NetzbildAktualisieren(NetzFigur[] figuren,int selbst,float dt){
  if(figuren==null||figuren.Length==0||g==null||p==null){NetzbildEintraegeLeeren();return;}
  dt=NetzZahl(dt)?Mathf.Clamp(dt,0,.25f):0;netzFunken?.Tick(Mathf.Clamp(Time.unscaledDeltaTime,0,.12f));netzKandidaten.Clear();netzIds.Clear();foreach(var n in figuren){if(n==null||n.id==selbst||n.raum!=NetzRaum||!NetzZahl(n.x)||!NetzZahl(n.z)||!NetzZahl(n.blick)||!netzIds.Add(n.id))continue;float dx=n.x-p.ort.x,dz=n.z-p.ort.y,ab=dx*dx+dz*dz;float grenze=netzBilder.ContainsKey(n.id)?NetzWeite+4f:NetzWeite-4f;if(ab<=grenze*grenze)netzKandidaten.Add(new NetzKandidat{figur=n,abstand=ab,wahl=n.art=="gegner"&&ab<=225?-1f:Mathf.Max(0,Mathf.Sqrt(ab)-(netzBilder.ContainsKey(n.id)?1.5f:0f)),selbst=n.id>0&&n.id==NetzEigeneId});}
  netzKandidaten.Sort((a,b)=>{if(a.selbst!=b.selbst)return a.selbst?-1:1;int v=a.wahl.CompareTo(b.wahl);return v!=0?v:a.figur.id.CompareTo(b.figur.id);});netzIds.Clear();int count=Mathf.Min(NetzMax,netzKandidaten.Count);for(int i=0;i<count;i++)netzIds.Add(netzKandidaten[i].figur.id);
  netzFort.Clear();foreach(var id in netzBilder.Keys)if(!netzIds.Contains(id))netzFort.Add(id);NetzFallTick(dt);foreach(var id in netzFort){if(!NetzSinkt(netzBilder[id]))NetzWeg(netzBilder[id]);netzBilder.Remove(id);}NetzOriginaleWaehlen(count);NetzSammeln(count);
  Camera kamera=Camera.main;int neu=0,originalNeu=0;for(int i=0;i<count;i++){
   var n=netzKandidaten[i].figur;bool original=netzEchtSoll.Contains(n.id);if(!netzBilder.TryGetValue(n.id,out var e)){if(neu>=2)continue;e=NetzNeu(n);netzBilder.Add(n.id,e);neu++;}
   int modell=NetzModell(n);bool neuDarstellen=e.inhalt==null||e.original!=original||e.form!=n.form||e.art!=n.art||e.beruf!=n.beruf||e.stammt!=n.herkunft||e.zeug!=n.zeug||e.modell!=modell||!original&&(e.fern!=null||e.wartet)&&NetzSammelBereit(n)!=null||!original&&(e.fern0!=NetzSatzId(n,0)||e.fern1!=NetzSatzId(n,1)||e.fern2!=NetzSatzId(n,2)||e.fernWaffe!=n.waffe);
   // Upgrade bevorzugt in neutraler Schrittphase; die Gangzeit bleibt im Eintrag.
   bool warten=false;if(neuDarstellen&&original&&!e.original&&e.fern!=null&&n.aktion=="lauf"){e.lodWarten+=dt;float schritt=Mathf.Abs(Mathf.Sin(e.laufZeit*2*Mathf.PI/2.166667f));warten=schritt>.24f&&e.lodWarten<.35f;}else if(!neuDarstellen||!original)e.lodWarten=0;
   if(neuDarstellen&&e.inhalt!=null&&e.original!=original&&e.aktionZeit>0&&(e.sammel!=null||e.spielfigur!=null))warten=true; // nie mitten im Schlag
   if(neuDarstellen&&!warten&&NetzNochNicht(e,n,original,kamera))warten=true;
   if(neuDarstellen&&!warten&&(!original||originalNeu<1)){NetzDarstellen(e,n,original);e.lodWarten=0;if(original)originalNeu++;}
   var ziel=new Vector2(n.x,n.z);var vorher=e.ort;float mix=1-Mathf.Exp(-8*dt);if((e.ort-ziel).sqrMagnitude>900)e.ort=ziel;else e.ort=Vector2.Lerp(e.ort,ziel,mix);if(n.aktion=="lauf")e.laufZeit+=Vector2.Distance(vorher,e.ort)/1.4f;if(e.vonServer){
      e.aktionZeit=Mathf.Clamp(Time.unscaledTime-e.zauberStart,.0001f,.71f);
      if(e.aktionZeit>.7f&&!e.ausloesen){e.vonServer=false;e.aktionZeit=0;}
   }else{
      if(n.aktion=="schlag"&&e.letzteAktion!="schlag")e.aktionZeit=.0001f;
      if(e.aktionZeit>0){e.aktionZeit+=dt;if(e.aktionZeit>(e.wache!=null?Schlackenwacht.AngriffDauer:.7f))e.aktionZeit=0;}
   }if(n.aktion=="bau")e.arbeitZeit+=dt;e.letzteAktion=n.aktion;if(e.vonServer&&e.aktionZeit<=.51f&&(e.zauberZiel-e.ort).sqrMagnitude>.0001f){
     e.winkel=Mathf.LerpAngle(e.winkel,-Fahrt.Winkel(e.zauberZiel-e.ort)*Mathf.Rad2Deg,1-Mathf.Exp(-28*dt));
   }else e.winkel=Mathf.LerpAngle(e.winkel,n.blick,mix);e.root.transform.SetPositionAndRotation(g.Szene(e.ort),Quaternion.Euler(0,e.winkel,0));
   e.zeit+=dt;if(n.art=="held"){if(e.stufe>0&&n.stufe>e.stufe&&n.hp>0)NetzAufstieg?.Invoke(n.id,n.stufe,netzKandidaten[i].abstand);e.stufe=n.stufe;}
   if(e.labelName!=n.name||e.anzeige==null){e.labelName=n.name;e.anzeige=NetzName(n.name);}
   if(n.id==NetzEigeneId||e.wartet||netzKandidaten[i].abstand>900)e.sichtbar=false;
   else if(NetzSichtlinie==null)e.sichtbar=true;
   else {
    Vector3 punkt=e.root.transform.position+Vector3.up*1.95f,auge=kamera?kamera.transform.position:Vector3.zero;
    if(Time.unscaledTime>=e.sichtBis||(punkt-e.sichtPunkt).sqrMagnitude>.04f||(auge-e.sichtKamera).sqrMagnitude>.04f){
     e.sichtbar=NetzSichtlinie(punkt);e.sichtBis=Time.unscaledTime+.12f;e.sichtPunkt=punkt;e.sichtKamera=auge;
    }
   }
   if(e.person!=null&&n.art=="gegner")NetzGegnerPose(e,n,dt);
   else if(e.person!=null){string pose=n.aktion=="lauf"?"move":n.aktion=="schlag"||n.aktion=="bau"?"action":"idle";e.person.Spiele(pose,e.zeit,dt);}
   else if(e.spielfigur!=null){NetzAusstattung(e,n);var person=e.spielfigur;int variante=NetzWaffenIndex(n.waffe);bool schlag=e.aktionZeit>0;string pose=schlag?Fahrt.Stellungen[variante]:n.aktion=="lauf"?"gehen":n.aktion=="bau"?"richten":variante<3?Fahrt.Stellungen[variante]:"ruhe";float phase=schlag?NetzZeit(person,pose,variante,e.aktionZeit):n.aktion=="lauf"?e.laufZeit:n.aktion=="bau"?e.arbeitZeit:0;long z=Figurzeit.Los();person.rig.Probe(pose,phase,dt,!schlag,schlag?.072f:.17f);if(e.feuer!=null){e.steht=Mathf.MoveTowards(e.steht,pose=="ruhe"?1:0,dt/.35f);Feuerleute.Haltung(person.rig,e.feuer,Mathf.SmoothStep(0,1,e.steht),e.zeit);}NetzHaltung?.Invoke(e.id,person.rig,!schlag&&n.aktion!="lauf"&&n.aktion!="bau",variante>=3,dt);person.rig.Anwenden();z=Figurzeit.Bis("N Haltung",z);person.haar?.Tick(dt);z=Figurzeit.Bis("N Haar",z);e.falk?.Tick();z=Figurzeit.Bis("N Mann",z);e.ruestung?.Tick(e.zeit);Figurzeit.Bis("N Ruestung",z);e.falkSatz?.Tick();person.zeichen.arbeitVerwahrt=n.art=="bewohner"||!schlag&&n.aktion=="bau"?1:0;person.zeichen.klasse.Setze(n.klasse,n.klassenstufe);person.zeichen.Tick(pose,person.rig.t,variante,0,dt);}
   else if(e.sammel!=null)NetzSammelTick(e,n,dt);
   else if(e.fern!=null)e.fern.Tick(n.aktion,e.laufZeit,e.zeit,e.aktionZeit,dt);
   else if(e.wache!=null)e.wache.Tick(n.hp<=0?"tod":e.aktionZeit>0?"schlag":n.aktion,e.laufZeit,e.zeit,e.aktionZeit,dt);
   if(e.ausloesen)NetzAbschuss(e);
   if(e.werk!=null)e.werk.Tick(dt,n.aktion=="lauf"?1f:0f,e.zeit);
   if(n.art=="held"&&(n.hp<=0||e.lage>0)){e.lage=Mathf.MoveTowards(e.lage,n.hp<=0?1:0,dt*(n.hp<=0?1.9f:1.3f));NetzLiegen(n.id,e.lage);}
   e.schuerze?.Tick(dt,n.aktion=="bau"?1f:0f,n.aktion=="lauf"?1f:0f);
  }
  NetzPuppenZaehlen();
 }
}
}
