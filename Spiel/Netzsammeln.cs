using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
namespace Aschflut {
// O168: Wer keinen vollen Körper bekommt, steht als Sammelfigur da: sein eigenes Gesicht, seine eigene Kleidung, aber ein Netz und ein Stoff.
// Die Vorlage entsteht nebenher, einmal je Aussehen: Ein voller Körper aus dem Vorrat wird unter dem Boden angezogen, aufgenommen und zurückgegeben.
public partial class Fahrt {
 sealed class SammelEintrag {public Sammelnetz netz;public Vector3 mass;public int benutzer;public bool fehl;public float zuletzt;}
 const float SammelWeite=NetzWeite;const int SammelMax=40;const long SammelBytes=230L<<20; // feste Obergrenze aller Vorlagen zusammen, die am längsten ungenutzte weicht zuerst
 // Je Körperart ein eigener Anprobekörper, der schon beim Laden der gemeinsamen Welt entsteht. Sonst stockte das Spiel beim ersten fremden Menschen.
 readonly NetzPaket[] anprobe=new NetzPaket[4];bool sammelHolt;
 void SammelVorrat(){
  if(SammelAus||!NetzAuge||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;Sammelnetz.Vorwaermen();
  // Der lange Bart kostet beim ersten Mal rund 300 ms, deshalb entsteht er hier.
  for(int i=0;i<4;i++)if(anprobe[i]==null&&!netzFehler[i])try{var p=anprobe[i]=NetzPaketNeu(i);p.anprobe=true;if(i!=3)p.person.Frisieren(NetzAuge,i);else{p.falk.Gestalten(new Eigenfigur{version=Eigenfigur.Version,volk=1,bart=3});NetzGestaltAnlegen(p,null);}}catch(System.Exception ex){Ablauf.Log("Anprobekörper "+i+": "+ex.Message);}
 }
 // Derselbe Anprobekörper dient jedem Beruf: Hemdfarbe und Schnitt wechseln, statt einen ganzen Körper neu zu bauen.
 static void SammelBeruf(NetzPaket p,string job){
  if(p.arbeit==job)return;p.arbeit=job;if(p.ruestung!=null){p.ruestung.Anlegen(null,null,null);p.ruestung.beruf=job;return;}
  if(job!=null){Zunftstoff.Hemd(p.falk,job);return;}
  foreach(var r in p.falk.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>(true)){var l=r.sharedMaterials;for(int k=0;k<l.Length;k++)if(l[k]&&l[k].HasProperty("_Farbe")&&l[k].name.Contains("Wams_")){var b=new MaterialPropertyBlock();r.GetPropertyBlock(b,k);b.SetColor("_Farbe",l[k].GetColor("_Farbe"));r.SetPropertyBlock(b,k);}}
 }
 long SammelGroesse(){long n=0;foreach(var e in sammlung.Values)if(e.netz!=null)n+=e.netz.bytes;return n;}
 float sammelLeer;internal static string SammelSchritt="",SammelRuckArt=""; // welcher Schritt am längsten hielt
 readonly Dictionary<string,SammelEintrag> sammlung=new Dictionary<string,SammelEintrag>(System.StringComparer.Ordinal);
 bool sammelEilig; // steht nah und hat noch kein Gesicht
 IEnumerator sammelBau;NetzBildEintrag sammelKoerper;string sammelName;int sammelMaske;List<Renderer> sammelNetze;
 internal static bool SammelAus;                      // Proben: alte Fernfigur zeigen
 internal static float SammelRuck,SammelAnziehen;     // längster Schritt auf dem Hauptfaden in ms
 internal int SammelFertig{get{int n=0;foreach(var e in sammlung.Values)if(e.netz!=null)n++;return n;}}
 internal int SammelFiguren{get{int n=0;foreach(var e in netzBilder.Values)if(e.sammel!=null)n++;return n;}}
 readonly Dictionary<int,(NetzFigur von,string name,string wer,string beruf,string form,string s0,string s1,string s2,string waffe,Eigenfigur gestalt)> sammelNamen=new Dictionary<int,(NetzFigur,string,string,string,string,string,string,string,string,Eigenfigur)>();
 string SammelName(NetzFigur n){
  string a=NetzSatzId(n,0),b=NetzSatzId(n,1),c=NetzSatzId(n,2);
  if(sammelNamen.TryGetValue(n.id,out var x)&&ReferenceEquals(x.von,n)&&x.wer==n.name&&x.beruf==n.beruf&&x.form==n.form&&x.s0==a&&x.s1==b&&x.s2==c&&x.waffe==n.waffe&&ReferenceEquals(x.gestalt,n.gestalt))return x.name;
  var g=NetzGestalt(n);string name=(Feuerleute.Von(n)?.Kennung??"")+"|"+n.art+"|"+n.form+"|"+n.beruf+"|"+n.figurenId+"|"+n.herkunft+"|"+n.zeug+"|"+a+"|"+b+"|"+c+"|"+n.waffe+"|"+n.klasse+"|"+n.klassenstufe+"|"+(g==null?"":JsonUtility.ToJson(g));
  if(sammelNamen.Count>400)sammelNamen.Clear();sammelNamen[n.id]=(n,name,n.name,n.beruf,n.form,a,b,c,n.waffe,n.gestalt);return name;
 }
 static bool SammelArt(NetzFigur n)=>(n.art=="held"||n.art=="bewohner")&&NetzModell(n)>=0;
 SammelEintrag NetzSammelBereit(NetzFigur n){
  if(SammelAus||sammlung.Count==0||!SammelArt(n))return null;if(!sammlung.TryGetValue(SammelName(n),out var e))return null;e.zuletzt=Time.unscaledTime;return e.netz!=null?e:null;
 }
 // Je Bild ein Schritt am laufenden Bau, winzige Schritte beim Lesen und Laden zusammen bis 2 ms (sonst wartet ein Mensch 150 Bilder auf sein Aussehen), sonst den nächsten Menschen ohne Vorlage beginnen.
 void NetzSammeln(int count){
  if(SammelAus||!NetzAuge||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
  if(sammelBau!=null){
   // Bei langsamem Bild ein fester Anteil der Bildzeit (ein Viertel, höchstens 40 ms): Sonst wartet ein naher Mensch bei 5 Bildern je Sekunde 20 s auf sein Gesicht.
   float schonMs=0,grenze=sammelEilig?Mathf.Clamp(Time.unscaledDeltaTime*250,8,40):2;
  nochmal:var u=Stopwatch.StartNew();bool weiter=false;if(Ablauf.Test)SammelAnteil("zwischen den Schritten");SammelSchritt="Sammelnetz";try{weiter=sammelBau.MoveNext();}catch(System.Exception ex){Ablauf.Log("Sammelfigur bleibt einfach: "+ex);SammelAblegen(null);}
   float ms=(float)u.Elapsed.TotalMilliseconds;if(Ablauf.Test)SammelAnteil(SammelSchritt=="Sammelnetz"?Sammelnetz.zuletzt.StartsWith("Netz ")&&Sammelnetz.zuletzt!="Netz laden"?"Netz lesen":Sammelnetz.zuletzt:SammelSchritt);if(Ablauf.Test){string art=SammelSchritt=="Sammelnetz"?Sammelnetz.zuletzt:SammelSchritt;if(art.StartsWith("Netz ")&&art!="Netz laden"&&art!="Netz anlegen"&&art!="Netz Gewichte"&&art!="Netz hochladen")art="Netz lesen";else if(art.StartsWith("Form "))art="Form";if(!sammelZeiten.TryGetValue(art,out var zl))sammelZeiten[art]=zl=new List<float>();zl.Add(ms);}if(ms>SammelRuck){SammelRuck=ms;SammelRuckArt=SammelSchritt;}if(Ablauf.Test&&ms>12)Ablauf.Log("Sammelschritt "+SammelSchritt+(SammelSchritt=="Sammelnetz"?" · "+Sammelnetz.zuletzt:"")+" "+ms.ToString("F0")+" ms");if(!weiter){if(sammelKoerper!=null)SammelAblegen(null);sammelBau=null;}
   schonMs+=ms;if(weiter&&sammelBau!=null&&schonMs<grenze&&ms>.03f&&(sammelEilig&&SammelSchritt=="Rüstung"&&ms<grenze*.5f||SammelSchritt=="Sammelnetz"&&(Sammelnetz.zuletzt.StartsWith("Netz ")||Sammelnetz.zuletzt=="Bild laden"||sammelEilig&&ms<grenze*.5f&&(Sammelnetz.zuletzt=="Aufnahme"||Sammelnetz.zuletzt.StartsWith("Form ")))))goto nochmal;
   return;
  }
  // Zuerst, wer sonst ohne Gesicht dastünde; Leute mit vollem Körper haben Zeit.
  NetzFigur wer=null;float best=float.MaxValue;
  for(int i=0;i<count;i++){var k=netzKandidaten[i];float rang=k.abstand+(netzEchtSoll.Contains(k.figur.id)||netzBilder.TryGetValue(k.figur.id,out var da)&&(da.original||da.sammel!=null)?1e6f:0);if(k.abstand>=SammelWeite*SammelWeite||rang>=best||!SammelArt(k.figur)||netzFehler[NetzModell(k.figur)]||sammlung.ContainsKey(SammelName(k.figur)))continue;best=rang;wer=k.figur;}
  if(wer==null){if(Sammelnetz.Belegt&&(sammelLeer+=Time.unscaledDeltaTime)>4){sammelLeer=0;Sammelnetz.Aufraeumen();}return;}sammelLeer=0;
  while(sammlung.Count>=SammelMax||SammelGroesse()>SammelBytes-(6L<<20)){string alt=null;float t=Time.unscaledTime-5;foreach(var p in sammlung)if(p.Value.benutzer<=0&&p.Value.zuletzt<t){t=p.Value.zuletzt;alt=p.Key;}if(alt==null){if(best<25*25)break;return;}sammlung[alt].netz?.Dispose();sammlung.Remove(alt);}
  sammelEilig=best<14*14;sammelName=SammelName(wer);sammelBau=Sammelspeicher.Hat(sammelName)?SammelLesen(sammelName):SammelBauen(wer);
 }
 // Anziehen und Aufnehmen, ein kleiner Schritt je Bild.
 IEnumerator SammelBauen(NetzFigur n){
  var uhr=Stopwatch.StartNew();SammelSchritt="Körper";var e=sammelKoerper=NetzNeu(n);e.root.name="Sammelnetz · Anprobe";e.root.transform.SetPositionAndRotation(g.Szene(e.ort)+Vector3.down*60,Quaternion.identity);
  sammelHolt=true;try{NetzDarstellen(e,n,true);}finally{sammelHolt=false;}if(!e.original){SammelAblegen(null);yield break;}
  if(e.gast!=null){
   var hof=e.gast.g.kopf.hof;e.gast.g.Spiele("idle",0,1);yield return null;e.gast.alte.Aufnahme();yield return null;sammelNetze=new List<Renderer>();foreach(var x in e.inhalt.GetComponentsInChildren<Renderer>(false))if(x.enabled&&!x.forceRenderingOff){sammelNetze.Add(x);x.forceRenderingOff=true;}
   SammelSchritt="Sammelnetz";var gb=Sammelnetz.Bauen(sammelNetze,hof.figur,hof.r,null,null,n==null?default:e.feuer.p.gestalt.Haarfarbe(default),true,new Dictionary<Renderer,(int,Matrix4x4)>(),SammelAblegen);while(gb.MoveNext())yield return null;yield break;
  }
  var person=e.spielfigur;var r=person.rig;sammelMaske=person.haar!=null?person.haar.pruefmaske:0;if(person.haar!=null)person.haar.pruefmaske=0;yield return null;
  SammelSchritt="Rüstung";var f=NetzFunde(e,n);
  if(f!=null){if(e.ruestung!=null){var l=e.ruestung.AnlegenLauf(f);try{while(l.MoveNext())yield return null;}finally{(l as System.IDisposable)?.Dispose();}}e.falkSatz?.Anlegen(f[0],f[1],f[2]);yield return null;}
  if(!sammelNamen.ContainsKey(n.id)||SammelName(n)!=sammelName){sammelKoerper=null;SammelFrei(e);yield break;} // hat sich inzwischen umgezogen
  SammelSchritt="Haltung";int variante=NetzWaffenIndex(n.waffe);string pose=variante<3?Stellungen[variante]:"ruhe";bool ruecken=n.art=="bewohner";
  // Erst die echte Haltung: So liegt die Waffe in der Hand. Danach Arme und Beine für die Aufnahme auseinander.
  person.zeichen.arbeitVerwahrt=ruecken?1:0;person.zeichen.klasse.Setze(n.klasse,n.klassenstufe);r.Probe(pose,0,1,true,0);r.Anwenden();person.zeichen.Tick(pose,r.t,variante,0,0);var griffe=SammelGriffe(e,r,ruecken);yield return null;
  r.Probe(pose,0,1,true,0);Sammelnetz.Aufstellen(r);r.Anwenden();yield return null;
  SammelSchritt="Haltung Kleid";e.falk?.Tick();e.ruestung?.Tick(0);e.falkSatz?.Tick();yield return null;
  SammelSchritt="Waffe";person.zeichen.Tick(pose,0,variante,0,0);
  sammelNetze=new List<Renderer>();foreach(var x in e.inhalt.GetComponentsInChildren<Renderer>(false))if(x.enabled&&!x.forceRenderingOff){sammelNetze.Add(x);x.forceRenderingOff=true;}
  SammelAnziehen=Mathf.Max(SammelAnziehen,(float)uhr.Elapsed.TotalMilliseconds);if(Ablauf.Test)Ablauf.Log("Sammelfigur "+n.name+" angezogen nach "+uhr.ElapsedMilliseconds+" ms");yield return null;
  SammelSchritt="Sammelnetz";var bau=Sammelnetz.Bauen(sammelNetze,person.ort,r,person.form,e.modell!=3?person.haar:null,person.Haarton,ruecken,griffe,SammelAblegen);while(bau.MoveNext())yield return null;
 }
 // Waffen und Schild im Raum der Hand (oder des Brustkorbs, wenn sie auf dem Rücken liegen), wie sie in der echten Haltung sitzen.
 static Dictionary<Renderer,(int gelenk,Matrix4x4 lage)> SammelGriffe(NetzBildEintrag e,Skelett r,bool ruecken){
  var d=new Dictionary<Renderer,(int,Matrix4x4)>();var ort=e.spielfigur.ort;var zu=ort.worldToLocalMatrix;int hl=r.mass.nr["hand_l"],hr=r.mass.nr["hand_r"],brust=r.mass.nr["spine_03"];Vector3 O(int j)=>r.stelle[j]+Vector3.up*r.hoehe;
  foreach(var x in e.inhalt.GetComponentsInChildren<MeshRenderer>(true)){bool waffe=false;for(var t=x.transform;t&&t!=ort;t=t.parent)waffe|=t.name.StartsWith("Zeichen-",System.StringComparison.Ordinal);if(!waffe)continue;
   var m=zu*x.transform.localToWorldMatrix;Vector3 p=m.GetColumn(3);float a=(p-O(hl)).magnitude,b=(p-O(hr)).magnitude;int j=ruecken||Mathf.Min(a,b)>.45f?brust:b<a?hr:hl;d[x]=(j,Matrix4x4.TRS(O(j),r.drehung[j],Vector3.one).inverse*m);}
  return d;
 }
 internal readonly Dictionary<string,long> sammelAnteil=new Dictionary<string,long>();long sammelStand; // Proben: bei welchem Schritt der Speicher wächst
 void SammelAnteil(string k){long x=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();if(sammelStand!=0){sammelAnteil.TryGetValue(k,out long a);sammelAnteil[k]=a+x-sammelStand;}sammelStand=x;}
 internal readonly Dictionary<string,List<float>> sammelZeiten=new Dictionary<string,List<float>>(); // Proben: alle Schritte, auch die kurzen
 void SammelFrei(NetzBildEintrag e){
  if(sammelNetze!=null)foreach(var x in sammelNetze)if(x)x.forceRenderingOff=false;sammelNetze=null;
  if(e.spielfigur?.haar!=null)e.spielfigur.haar.pruefmaske=sammelMaske;NetzWeg(e);
 }
 void SammelAblegen(Sammelnetz netz){
  var e=sammelKoerper;sammelKoerper=null;if(e==null){netz?.Dispose();return;}
  sammlung[sammelName]=new SammelEintrag{netz=netz,fehl=netz==null,zuletzt=Time.unscaledTime,mass=e.gast!=null?e.gast.g.kopf.hof.figur.localScale:e.spielfigur!=null&&e.spielfigur.ort?e.spielfigur.ort.localScale:Vector3.one};netz?.Ablegen(sammelName,sammlung[sammelName].mass);
  SammelFrei(e);
 }
 void NetzSammelnEnde(){
  (sammelBau as System.IDisposable)?.Dispose();sammelBau=null;if(sammelKoerper!=null)SammelAblegen(null);foreach(var e in netzBilder.Values){e.sammel?.Dispose();e.sammel=null;}
  foreach(var e in sammlung.Values)e.netz?.Dispose();sammlung.Clear();sammelNamen.Clear();if(Sammelnetz.Belegt)Sammelnetz.Aufraeumen();
 }
 void NetzSammelTick(NetzBildEintrag e,NetzFigur n,float dt){
  int variante=NetzWaffenIndex(n.waffe);bool schlag=e.aktionZeit>0;string pose=schlag?Stellungen[variante]:n.aktion=="lauf"?"gehen":n.aktion=="bau"?"richten":variante<3?Stellungen[variante]:"ruhe";
  float phase=schlag?NetzZeit(e.sammel.Rig,pose,variante,e.aktionZeit):n.aktion=="lauf"?e.laufZeit:n.aktion=="bau"?e.arbeitZeit:0;
  float weit=NetzAuge?Vector3.Distance(NetzAuge.transform.position,e.root.transform.position):0;
  e.sammel.Tick(pose,phase,dt,!schlag,schlag?.072f:.17f,weit);
 }
}
}
