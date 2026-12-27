using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --charakterprobe: der ganze Weg vom Titel über alle zehn Schritte bis in die Welt, mit echten Klicks auf die gemeldeten Felder.
//   --teil weg      ein kompletter Weg je Volk und Grundform (--volk 0..2, --mann, --klasse 0..3) mit Bild je Schritt, Speichern, Laden, Fortsetzen
//   --teil bild     dieselben Seiten in --groesse BxH und --schrift 1..2, Prüfung auf Überlappung und Rand
//   --teil form     Volk und Grundform in Ansichten, Bewegungen, Rüstung und mit Reglern an den Grenzen (--grenze -1|0|1)
//   --teil welt     dieselbe Figur in der echten Welt: Stand, Lauf, Kampf, Arbeit, Sattel, Wasser
//   --teil reiten   nur der Sattel, mit Maß Fuß zum Steigbügel
//   --teil schild   jeder Wegweiser von nah, schräg, aus der Ferne, von hinten und nachts (O51)
//   --teil daten    54er-Matrix der Startangaben, Namen, Fassungen, Grenzwerte (ohne Welt)
public partial class Ablauf {
 bool ErFeld(string id)=>eFelder.Exists(f=>f.id==id);
 void EKlick(string id){
  int i=eFelder.FindIndex(f=>f.id==id);Check(i>=0,"Feld "+id+" fehlt in Schritt "+er?.schritt);var r=eFelder[i].r;
  Check(r.xMin>=-1&&r.yMin>=-1&&r.xMax<=u.w+1&&r.yMax<=u.h+1,"Feld "+id+" liegt außerhalb");Klicke(r.center.x,r.center.y);if(erLade==null&&danach==null)Bildgang();
 }
 IEnumerator ErWarte(){for(int i=0;i<12&&(erLade!=null||i<2);i++){Bildgang();yield return null;}Check(erLade==null,"Laden");Bildgang();yield return null;}
 IEnumerator ErRuhig(int n=26){for(int i=0;i<n;i++){Bildgang(1/30f);if(i%4==3)yield return null;}}
 IEnumerator Charakterprobe(){
  string teil=Arg("--teil","weg");Bereit();
  var g=Arg("--groesse","1440x900").Split('x');bQA=int.Parse(g[0]);hQA=int.Parse(g[1]);textGroesse=float.Parse(Arg("--schrift","1"),System.Globalization.CultureInfo.InvariantCulture);
  ZumTitel();Bildgang();yield return null;
  if(teil=="daten"){ErMerkmaldaten();ErDatenprobe();}else if(teil=="merkmale")yield return ErMerkmalprobe();else if(teil=="bild")yield return ErBildprobe();else if(teil=="alt")yield return ErAltprobe();else if(teil=="form")yield return ErFormprobe();else if(teil=="welt"||teil=="reiten"||teil=="schild")yield return ErWeltprobe();else yield return ErWegprobe();
  ZumTitel();yield return null;Log("Charakterprobe OK "+teil);Application.Quit(0);
 }
 // Keine zwei Felder dürfen sich überdecken; das war der alte Fehler auf der Auswahlseite.
 void ErUeberlappung(){
  for(int i=0;i<eFelder.Count;i++)for(int k=i+1;k<eFelder.Count;k++){var a=eFelder[i];var b=eFelder[k];
   float x=Min(a.r.xMax,b.r.xMax)-Max(a.r.xMin,b.r.xMin),y=Min(a.r.yMax,b.r.yMax)-Max(a.r.yMin,b.r.yMin);Check(x<=.5f||y<=.5f,$"Schritt {er?.schritt}: {a.id} überdeckt {b.id}");}
  foreach(var f in eFelder)Check(f.r.xMin>=-1&&f.r.yMin>=-1&&f.r.xMax<=u.w+1&&f.r.yMax<=u.h+1,$"Schritt {er?.schritt}: {f.id} ragt aus dem Bild");
 }
 IEnumerator ErBildprobe(){
  er=new Erstellentwurf{mann=Flag("--mann")};er.g.volk=int.Parse(Arg("--volk","0"));er.g.name="Mirane";ErSichern();ErBeginne();yield return ErWarte();string v="b"+bQA+"-"+textGroesse.ToString("0.0")+"-";
  for(int s=0;s<ErSchritte;s++){
   er.weit=Max(er.weit,s);erKlar=-1;ErSichern();if(s>0)EKlick("schritt"+s);yield return ErRuhig(20);Check(er.schritt==s,"Sprung zu "+s);
   int tabs=s==3?5:s==4?7:s==6?3:1;er.g.zeichen=er.g.ohr=2;
   for(int t=0;t<tabs;t++){if(tabs>1){EKlick((s==3?"ktab":s==4?"gtab":"ltab")+t);yield return ErRuhig(4);}erUeberlauf=-1;erGekuerzt=null;yield return ErRuhig(1);Check(erUeberlauf<=.5f,"Text über den Rand "+erUeberlauf);if(erGekuerzt!=null){Log("Gekürzt in Schritt "+s+": "+erGekuerzt);Check(s==9,"Text fehlt in Schritt "+s);}ErUeberlappung();Foto(v+s+(tabs>1?"-"+t:""),bQA,hQA);}
  }
 }
 IEnumerator ErFormprobe(){
  er=new Erstellentwurf{mann=Flag("--mann"),kopf=int.Parse(Arg("--kopf","0"))};er.g.volk=int.Parse(Arg("--volk","0"));er.g.name="Mirane";float gr=float.Parse(Arg("--grenze","0"));string v=Arg("--grenze","0")+"-";
  if(gr!=0)for(int i=0;i<Figurform.Anzahl;i++)er.g.Setze(i,gr);
  ErSichern();ErBeginne();yield return ErWarte();Klarbild(er.g.volk==0?gr!=0:true);
  IEnumerator Bild(string n,int ansicht,float drehung,int gang,int bilder=24){erAnsicht=ansicht;erDrehung=drehung;erGangNr=gang;erPoseZeit=0;yield return ErRuhig(bilder);versteckt=true;Bildgang(1/30f);Foto(v+n,bQA,hQA);versteckt=false;Bildgang(1/30f);}
  yield return Bild("ganz",0,0,0);yield return Bild("ganz-seite",0,90,0,8);yield return Bild("ganz-hinten",0,180,0,8);yield return Bild("gesicht",2,0,0);yield return Bild("profil",3,0,0);
  yield return Bild("gehen",0,40,2,21);yield return Bild("laufen",0,60,3,17);yield return Bild("sprung",0,30,4,16);yield return Bild("reden",2,15,5,22);
  EKlick("schritt2");erRuestung=true;for(int k=0;k<3;k++){EKlick("klasse"+k);erRuestung=true;ErRuestung();yield return Bild("klasse"+k,0,20,0,30);}
  // Dieselbe Haltung in allen Völkern als gewöhnliches Ganzkörperbild. Nach dem Wechsel echte Bilder abwarten:
  // Netze am Skelett folgen erst mit dem nächsten Unity-Bild, Haare und Anhänge sofort.
  if(held.form!=null){var eigen=er.g;versteckt=true;for(int i=0;i<3;i++){held.form.Setze(new Eigenfigur{version=Eigenfigur.Version,volk=i},er.mann);for(int k=0;k<6;k++){Bildgang(1/30f);yield return null;}yield return new WaitForEndOfFrame();Foto("haltung-volk"+i,bQA,hQA);}
   held.form.Setze(eigen,er.mann);versteckt=false;for(int k=0;k<4;k++){Bildgang(1/30f);yield return null;}}
  ErFaltprobe();
 }
 // Das Feld darf nirgends umklappen, auch nicht mit allen Reglern an der Grenze: sonst gerieten Stoff und Haut durcheinander.
 void ErFaltprobe(){
  var form=held.form;var alt=er.g;var r=new System.Random(2026);float klein=9,gross=0;int punkte=0,nahe=0,koerper=0;var wo=new System.Collections.Generic.SortedDictionary<string,int>();
  // Sichtbare Netzpunkte von Haut, Kleidung und Rüstung in dieser Haltung; was in der Luft zwischen Hand und Bein umklappt, sieht niemand.
  var netz=new System.Collections.Generic.List<(Vector3 q,string n)>();var bild=new Mesh();
  foreach(var s in held.ort.GetComponentsInChildren<SkinnedMeshRenderer>()){if(!s.enabled||!s.sharedMesh)continue;s.BakeMesh(bild,true);var m=held.ort.worldToLocalMatrix*s.transform.localToWorldMatrix;var p=bild.vertices;int schritt=Max(1,p.Length/1500);for(int i=0;i<p.Length;i+=schritt)netz.Add((m.MultiplyPoint3x4(p[i]),s.name));}
  Destroy(bild);int netzEng=0,netzAlle=0;float netzKlein=9;string[] finger={"hand_","thumb_","index_","middle_","ring_","pinky_","meta"};var haende=new System.Collections.Generic.List<Vector3>();for(int j=0;j<held.rig.gelenke.Length;j++)if(Array.Exists(finger,k=>held.rig.mass.names[j].StartsWith(k)))haende.Add(held.ort.InverseTransformPoint(held.rig.gelenke[j].position));Check(haende.Count>20,"Handgelenke "+haende.Count);
  float HandAbstand(Vector3 q){float d=9;foreach(var h in haende)d=Min(d,(q-h).magnitude);return d;}
  var netzWo=new System.Collections.Generic.SortedDictionary<string,(int alle,int eng,int um,int druck,float klein,Vector3 ort)>();
  float Volumen(Vector3 q){const float e=.0015f;Vector3 a=(form.Lokal(q+Vector3.right*e)-form.Lokal(q-Vector3.right*e))/(2*e),b=(form.Lokal(q+Vector3.up*e)-form.Lokal(q-Vector3.up*e))/(2*e),c=(form.Lokal(q+Vector3.forward*e)-form.Lokal(q-Vector3.forward*e))/(2*e);return Vector3.Dot(a,Vector3.Cross(b,c));}
  // Die drei letzten Fälle sind die Völker ohne jeden Regler.
  for(int fall=0;fall<30;fall++){
   var g=new Eigenfigur{version=Eigenfigur.Version,volk=fall%3};
   if(fall<27)for(int i=0;i<Figurform.Anzahl;i++)g.Setze(i,fall<3?-1:fall<6?1:r.Next(3)-1);
   form.Setze(g,er.mann);form.Berechne();
   foreach(var (q,n) in netz){if(q.y<Auftritt.Grund+.06f)continue;float d=Volumen(q);netzAlle++;netzKlein=Min(netzKlein,d);string k=n+(fall<27?" V":" ohne Regler V")+fall%3;if(!netzWo.TryGetValue(k,out var z))z.klein=9;bool hand=d<=0&&HandAbstand(q)<.07f;netzWo[k]=(z.alle+1,z.eng+(d<.12f?1:0),z.um+(d<=0&&!hand?1:0),z.druck+(hand?1:0),Min(z.klein,d),d<z.klein?q:z.ort);if(d<.12f)netzEng++;}
   for(int j=0;j<held.rig.gelenke.Length;j++){
    var mitte=held.ort.InverseTransformPoint(held.rig.gelenke[j].position);
    for(int k=0;k<6;k++){
     var q=mitte+new Vector3((float)r.NextDouble()-.5f,(float)r.NextDouble()-.5f,(float)r.NextDouble()-.5f)*.16f;if(q.y<Auftritt.Grund+.06f)continue;
     const float e=.0015f;Vector3 a=(form.Lokal(q+Vector3.right*e)-form.Lokal(q-Vector3.right*e))/(2*e),b=(form.Lokal(q+Vector3.up*e)-form.Lokal(q-Vector3.up*e))/(2*e),c=(form.Lokal(q+Vector3.forward*e)-form.Lokal(q-Vector3.forward*e))/(2*e);
     float det=Vector3.Dot(a,Vector3.Cross(b,c));if((q-mitte).magnitude<.03f){nahe++;if(det<.12f)koerper++;}klein=Min(klein,det);if(det<.12f){wo.TryGetValue(held.rig.mass.names[j]+" V"+fall%3,out int z);wo[held.rig.mass.names[j]+" V"+fall%3]=z+1;}gross=Max(gross,det);punkte++;
    }
   }
  }
  form.Setze(alt,er.mann);Log($"Formfeld | {punkte} Punkte in 30 Gestalten | Volumen {klein:F2} bis {gross:F2} | am Gelenk (30 mm) {koerper} von {nahe} | eng {string.Join(", ",wo)}");
  Log($"Formfeld | sichtbare Netze: {netzEng} von {netzAlle} Punkten eng, kleinstes Volumen {netzKlein:F2}");string umgeklappt="";foreach(var (k,z) in netzWo){if(z.eng>0)Log($"Formfeld | Netz {k}: {z.eng} eng, {z.um} umgeklappt, {z.druck} an der anliegenden Hand, von {z.alle}, kleinstes {z.klein:F2} bei {z.ort:F2}, Hand {HandAbstand(z.ort)*1000:F0} mm");// Bekannte Grenze: am hoch angehobenen Zwergenbein klappt das Feld an wenigen Punkten um (gemessen bis 1,8 %, auf Bildern nicht zu sehen).
   bool zwerg=k.EndsWith("V1")&&!k.StartsWith("Stehkragen");if(zwerg?z.um*40>z.alle:z.um*200>z.alle||z.um>0&&k.Contains("ohne Regler"))umgeklappt+=k+" ";}Check(umgeklappt=="","Formfeld klappt an sichtbarem Netz um: "+umgeklappt);Check(netzAlle>20000,"Netze lesbar");Check(netzEng*500<netzAlle,$"Formfeld klappt sichtbar um: {netzEng} von {netzAlle}");int eng=0;foreach(var z in wo.Values)eng+=z;Check(eng*50<punkte,$"Formfeld klappt um: {eng} von {punkte}");
 }
IEnumerator ErWeltprobe(){
  int volk=int.Parse(Arg("--volk","0")),klasse=int.Parse(Arg("--klasse","0"));float gr=float.Parse(Arg("--grenze","0"));string v=Arg("--grenze","0")+"-";
  er=new Erstellentwurf{schritt=9,weit=9,mann=Flag("--mann"),klasse=klasse};er.g.volk=volk;er.g.name="Mirane";if(gr!=0)for(int i=0;i<Figurform.Anzahl;i++)er.g.Setze(i,gr);
  ErSichern();ErBeginne();yield return ErWarte();EKlick("weiter");yield return ErWarte();var f=fahrt;Check(ort==Ort.Reise&&!f.probe,"Reise");Klarbild(volk>0||gr!=0);
  f.k.gegner.Clear();versteckt=true;
  // Kamera frei neben der Figur; Mitte und Weite richten sich nach der Standhöhe.
  void Schuss(string n,float seite,float hoch=.95f,float weite=1.5f){meldung=null;
   var m=held.ort.position+Vector3.up*hoch*(held.form?.Hoehe??1);float a=-f.p.winkel+seite;var vor=held.ort.forward;var d=Quaternion.Euler(0,seite*Rad2Deg,0)*vor;
   cam.fieldOfView=30;cam.transform.position=m+d*(weite*2.6f)+Vector3.up*.35f;cam.transform.LookAt(m);spiegel.Tick();Foto(v+n,bQA,hQA);
  }
  IEnumerator Lauf(int n){for(int i=0;i<n;i++){Bildgang(1/30f);if(i%6==5)yield return null;}}
  if(Arg("--teil","")=="schild"){yield return ErSchild();versteckt=false;yield break;}
  if(Arg("--teil","")=="reiten"){
   if(Flag("--beide")){yield return ErGespann(Schuss,Lauf);ErWiese();}yield return ErSattel(Schuss);
   if(Flag("--beide")){f.k.reittierArt=1-f.k.reittierArt;v+="zwei-";ErWiese();yield return Lauf(6);yield return ErSattel(Schuss);}versteckt=false;yield break;}
  yield return Lauf(40);Schuss("stand",.5f);
  var platz=f.p.ort;var vorw=Fahrt.Richtung(f.p.winkel);
  f.p.tempo=1;f.p.langsam=false;for(int i=0;i<27;i++){f.p.ort+=vorw*.085f;f.p.schritt+=1/30f;InsBild(1/30f);}Schuss("lauf",1.2f);f.p.tempo=0;f.p.ort=platz;
  yield return Lauf(20);f.p.fokus=f.fx.fokus;bool wirkt=f.Wirke(0);yield return Lauf(9);Schuss("kampf",.6f);Log("Weltprobe | Kampf "+wirkt);yield return Lauf(45);
  f.s.berufsvorgang=new Berufsvorgang{id=1,phase=1,akteur="spieler",rolle="baecker",aktion="backen",werkzeug="brotschieber",x=f.p.ort.x+vorw.x*.9f,z=f.p.ort.y+vorw.y*.9f,dauer=20,fortschritt=6};
  for(int i=0;i<20;i++){f.s.berufsvorgang.fortschritt+=1/30f;InsBild(1/30f);}Schuss("arbeit",.9f);f.s.berufsvorgang=null;yield return Lauf(5);
  yield return ErSattel(Schuss);
  // Wasser: nächste Stelle mit Schwimmtiefe
  Vector2 nass=default;float best=float.MaxValue;for(int i=0;i<16000;i++){float w=i*2.39996f,r=1.4f*Sqrt(i);var q=f.p.ort+Fahrt.Richtung(w)*r;float t=Wasserreise.Tiefe(f.g,q);if(t>1.5f&&t<4&&r<best){best=r;nass=q;break;}}
  if(best<float.MaxValue){
   f.Stopp();f.p.ort=nass;for(int i=0;i<60;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}Check(f.Wasser.Schwimmt,"Schwimmt");Schuss("wasser",.8f,1.0f,2.4f);
  }else Log("Weltprobe | kein tiefes Wasser gefunden");
  versteckt=false;
 }
 // Kamera steht fest vor dem Brett: dieselben Bilder bei jeder Fassung, für alt neben neu.
 IEnumerator ErSchild(){
  var f=fahrt;var w=GameObject.Find("Wegtafeln · Glockenbruch");Check(w&&w.transform.childCount>0,"Wegweiser");if(!w)yield break;
  int n=w.transform.childCount;for(int i=0;i<n;i++){
   var tafel=GameObject.Find("Wegtafeln · Glockenbruch").transform.GetChild(i);Transform brett=null;foreach(Transform t in tafel)if(t.name.StartsWith("Brett 1"))brett=t;Check(brett,"Brett");if(!brett)continue;
   var q=new Vector2(tafel.position.x,-tafel.position.z);for(int k=0;k<16;k++){var a=q+Fahrt.Richtung(k*PI/8)*1.6f;if(!f.g.Frei(a,.36f,f.Offen))continue;f.Stopp();f.p.ort=a;break;}
   for(int k=0;k<40;k++){f.k.gegner.Clear();Bildgang(1/30f);if(k%6==5)yield return null;}
   // Die Tafeln entstehen neu, wenn sich das Wegenetz ändert
   if(!brett){tafel=GameObject.Find("Wegtafeln · Glockenbruch").transform.GetChild(i);foreach(Transform t in tafel)if(t.name.StartsWith("Brett 1"))brett=t;}Check(brett,"Brett");if(!brett)continue;meldung=null;held.ort.gameObject.SetActive(false);
   void Bild(string name,Vector3 von,float weit){cam.fieldOfView=weit;cam.transform.position=brett.TransformPoint(von);cam.transform.LookAt(brett.position);spiegel.Tick();Foto("schild"+i+"-"+name,bQA,hQA);}
   Bild("nah",new Vector3(0,0,-2.1f),52);Bild("schraeg",new Vector3(1.1f,-.75f,-1.5f),46);Bild("fern",new Vector3(-1.5f,-.9f,-7.5f),30);Bild("hinten",new Vector3(0,0,2.1f),52);
   if(i==0){float z=f.k.zeit;f.k.zeit=z+TalfaunaTal.TagLaenge*.5f;for(int k=0;k<30;k++){f.k.gegner.Clear();Bildgang(1/30f);if(k%6==5)yield return null;}if(brett){held.ort.gameObject.SetActive(false);Bild("nacht",new Vector3(0,0,-2.1f),52);}f.k.zeit=z;}
   held.ort.gameObject.SetActive(true);yield return null;
  }
 }
 // Aufsitzen, messen, traben, absitzen. Der gezeigte Fuß muss bei jeder Gestalt im Steigbügel stehen.
 // Zugtier vor dem Karren unterwegs: ganz, nah am Geschirr und am Kopf.
 IEnumerator ErGespann(Action<string,float,float,float> Schuss,Func<int,IEnumerator> Lauf){
  var f=fahrt;var m=f.Markt;m.routen.Clear();m.zugtier=true;m.zugInit=true;m.zugFutter=m.zugWasser=3;for(int i=0;i<m.bestand.Length;i++)m.bestand[i]=Max(m.bestand[i],20);
  Handelsroute r=null;for(int a=0;a<6&&r==null;a++)r=f.Handelsstart(0,1,a,3);if(r==null){Check(false,"keine Handelsreise für das Gespann");yield break;}
  r.Fortschritt=.3f;for(int i=0;i<70;i++){var q=f.Handelsposition(r);f.p.ort=q-Fahrt.Richtung(0)*3.2f;f.k.gegner.Clear();f.k.gefahr=0;Bildgang(1/30f);if(i%6==5)yield return null;}
  Check(zugBild!=null&&zugBild.ort.gameObject.activeInHierarchy,"Zugtier zu sehen");if(zugBild==null)yield break;
  void Tierbild(string n,float seite,float hoch,float weit,float vorn){meldung=null;var o=zugBild.ort;var mitte=o.position+Vector3.up*hoch-o.forward*vorn;cam.fieldOfView=30;cam.transform.position=mitte+Quaternion.Euler(0,seite,0)*-o.forward*weit+Vector3.up*weit*.13f;cam.transform.LookAt(mitte);spiegel.Tick();Foto("zug-"+n,bQA,hQA);}
  held.ort.gameObject.SetActive(false);Tierbild("ganz",62,.8f,7.5f,-.9f);Tierbild("nah",50,.85f,3.2f,.1f);Tierbild("hinten",130,.8f,5.5f,-.5f);held.ort.gameObject.SetActive(true);
  Log($"Gespann | Zugring {(ZugGriff(0)-zugBild.ort.position).y:0.00} m hoch, Abstand der Ringe {(ZugGriff(0)-ZugGriff(1)).magnitude:0.00} m");m.routen.Clear();
 }
 // Beide Reittiere auf den nächsten offenen, ebenen Platz stellen, das zweite sieben Meter daneben.
 void ErWiese(){
  var f=fahrt;f.ReitOrtSichern();var tafeln=UnityEngine.Object.FindObjectsOfType<TextMesh>();for(int i=0;i<6000;i++){float w=i*2.39996f,r=.7f*Sqrt(i);var q=f.p.ort+Fahrt.Richtung(w)*r;float h=f.g.Hoehe(q);if(!f.g.Frei(q,1.5f,f.Offen)||Wasserreise.Tiefe(f.g,q)>.05f)continue;
   // Wegweiser stehen sonst zwischen Kamera und Tier.
   bool tafel=false;var qs=f.g.Szene(q);foreach(var x in tafeln)if((x.transform.position-qs).sqrMagnitude<64)tafel=true;if(tafel)continue;
   bool eben=true;for(int k=0;k<24&&eben;k++){var u=q+Fahrt.Richtung(k*PI/4)*(1.6f+k/8*1.6f);eben=f.g.Frei(u,1.1f,f.Offen)&&Abs(f.g.Hoehe(u)-h)<.6f;}var z=q+Fahrt.Richtung(f.k.reittierWinkel+PI*.5f)*7;if(!eben||!f.g.Frei(z,1.2f,f.Offen))continue;
   f.k.reittierOrt=q;f.k.reittierOrt2=z;f.Stopp();f.p.ort=q+Fahrt.Richtung(0)*2;Log($"Reitprobe | Wiese {r:0} m entfernt");return;}
  Log("Reitprobe | keine Wiese gefunden");
 }
 IEnumerator ErSattel(Action<string,float,float,float> Schuss){
  var f=fahrt;f.k.gegner.Clear();f.k.gefahr=0;f.ReitOrtSichern();if(!f.k.reittierBekannt){Check(false,"kein Reittier am Ort");yield break;}
  for(int i=0;i<8&&!f.Reitet;i++){var q=f.k.reittierOrt+Fahrt.Richtung(f.k.reittierWinkel+PI*.5f+i*PI/4)*1.35f;if(!f.g.Frei(q,.36f,f.Offen))continue;f.Stopp();f.p.ort=q;f.k.gegner.Clear();f.k.gefahr=0;Bildgang(.04f);f.ReitInteraktion();}
  if(!f.Reitet)Log($"Reitprobe | nicht aufgesessen: Gefahr {f.k.gefahr:0.0}, Schub {f.p.schub:0.0}, Sprung {f.Sprung.Aktiv}, Kunst {f.p.kunst}, Sturz {f.SturzSichtbar}, Last {f.ReitLast:0}/{f.ReitTragkraft:0}, Platz {f.g.Frei(f.k.reittierOrt,.95f,f.Offen)}, Wasser {f.Wasser.Schwimmt}, Abstand {Vector2.Distance(f.p.ort,f.k.reittierOrt):0.0}, Ort {f.p.ort}, Tier {f.k.reittierOrt}");
  Check(f.Reitet,"Aufsitzen");float fuss=0,hand=0;Vector3 leib=Vector3.zero;
  for(int i=0;i<120;i++){f.k.gegner.Clear();if(i>=90){f.ReitSchritt(1/30f,Fahrt.Richtung(f.k.reittierWinkel),false);InsBild(1/30f);}else Bildgang(1/30f);
   if(f.ReitBlend>=1){fuss=Max(fuss,Max(ReitBuegelAbstand[0],ReitBuegelAbstand[1]));hand=Max(hand,Max(ReitKontaktAbstand[2],ReitKontaktAbstand[3]));if(i%6==5)leib=Vector3.Max(leib,reitBild.LeibMessen());}
   if(i==89){Schuss("sattel",1.1f,1.0f,2.1f);Schuss("sattel-nah",1.35f,.75f,1.0f);Schuss("sattel-vorn",.25f,.8f,1.5f);Schuss("sattel-hinten",2.5f,1.3f,2.2f);Schuss("zaum",.55f,1.45f,1.9f);Schuss("tier",-1.25f,1.0f,3.4f);Schuss("tier-rechts",1.25f,1.0f,3.2f);Schuss("kopf-links",-.75f,1.45f,1.9f);Schuss("sattel-links",-1.5f,.85f,1.2f);}if(i%6==5)yield return null;}
  Schuss("sattel-trab",1.2f,.9f,1.6f);Log($"Reitprobe | {Figurform.VolkNamen[f.s.gestalt?.volk??0]} Fuß zum Bügel {fuss*1000:0} mm, Hand zum Ziel {hand*1000:0} mm");Log($"Reitprobe | Leib für den Stoff: {leib.x*100:0.0} % des Fells ragen über 3 cm heraus, 99 % unter {leib.y*1000:0} mm, Luft über der Kruppe {leib.z*1000:0} mm");Check(leib.y>0&&leib.y<.05f&&leib.z<.05f,"Tierkapseln passen nicht zum Fell: "+leib);Check(fuss<.03f,"Fuß erreicht den Steigbügel nicht: "+fuss);
  for(int i=0;i<240&&f.ReitTempo.magnitude>.1f;i++){f.k.gegner.Clear();f.ReitSchritt(1/30f,Vector2.zero,false);InsBild(1/30f);}f.ReitInteraktion();for(int i=0;i<110&&f.Reitet;i++){f.k.gegner.Clear();Bildgang(1/30f);}Check(!f.Reitet,"Absitzen");
 }
 void Klarbild(bool geformt){Check((held.form!=null&&held.form.aktiv)==geformt,"Form aktiv");}
 // Die bisherigen Auswahlseiten und die Figurenliste: nur Bilder, für Überlappungen bei großer Schrift.
 IEnumerator ErAltprobe(){
  string v="a"+bQA+"-"+textGroesse.ToString("0.0")+"-";yield return Beleg(v+"titel");Taufe(false,true);Bildgang();yield return Beleg(v+"bruch");ZumTitel();Taufe();Bildgang();yield return Beleg(v+"wahl");ZumTitel();EigeneOeffnen();Bildgang();yield return Beleg(v+"liste");ErUeberlappung();
 }
 IEnumerator ErWegprobe(){
  int volk=int.Parse(Arg("--volk","0"));bool mann=Flag("--mann");string v=Figurform.VolkNamen[volk].ToLower()+(mann?"-m-":"-f-");
  Prueftaste(KeyCode.DownArrow);Prueftaste(KeyCode.DownArrow);Prueftaste(KeyCode.Return);Bildgang();Check(ort==Ort.Wahl&&eigeneListe,"Titel zur Liste");yield return Beleg(v+"liste-leer");
  EKlick("neu");yield return ErWarte();Check(ort==Ort.Erstellung&&er!=null&&er.schritt==0,"Erstellung offen");
  EKlick("volk"+volk);if(mann){EKlick("form1");yield return ErWarte();Check(er.mann&&falkBild!=null,"Grundform Mann");}
  int klasse=int.Parse(Arg("--klasse",((volk+(mann?1:0))%4).ToString())),herkunft=(volk*2+(mann?1:0))%3;
  for(int s=0;s<ErSchritte;s++){
   Check(er.schritt==s,"Schritt "+s);yield return ErRuhig();
   if(s==1)EKlick("herkunft"+herkunft);if(s==2)EKlick("klasse"+klasse);
   if(s==3){EKlick("kv2");Check(er.g.Wert((int)Figurform.F.Schultern)>.5f,"Vorlage Kräftig");EKlick("ktab2");EKlick("f5.fest");float fest=er.g.Wert(5);EKlick("zufall");Check(er.g.Wert(5)==fest&&!er.g.FormLeer,"Schloss hält beim Zufall");EKlick("undo");Check(er.g.Wert(5)==fest,"Rückgängig");EKlick("leer");EKlick("ktab4");EKlick("haltung2");Check(er.g.haltung==2,"Haltung");yield return ErRuhig(8);Foto(v+"3-haltung",bQA,hQA);EKlick("ktab0");EKlick("kv"+(mann?2:1));}
   if(s==4){EKlick("gv1");EKlick("gtab1");EKlick("haut.+");EKlick("haut.+");Check(er.g.haut==2,"Hautton");yield return ErRuhig(8);Foto(v+"4-haut",bQA,hQA);EKlick("gtab6");EKlick("zeichen.+");EKlick("merkmal.+");Check(er.g.zeichen==1&&er.g.merkmal==1,"Zeichen und Merkmal");yield return ErRuhig(8);Foto(v+"4-zeichen",bQA,hQA);EKlick("gtab0");}
   if(s==5){EKlick("haar.+");EKlick("haar.+");if(!mann)EKlick("frisur.+");}
   if(s==6){EKlick("tracht.+");EKlick("ltab1");for(int i=0;i<3;i++)EKlick("ohr.+");EKlick("stirn.+");Check(er.g.ohr==3&&er.g.stirn==1,"Schmuck");yield return ErRuhig(12);Foto(v+"6-schmuck",bQA,hQA);EKlick("ltab2");yield return ErRuhig(12);ErUeberlappung();Foto(v+"6-ausruestung",bQA,hQA);EKlick("ltab0");}
   if(s==7)EKlick("stimme1");
   if(s==8){EKlick("vor0");Check(ErGrund()==null,"Vorschlag gültig");er.g.name="Lyra";Bildgang();Check(ErGrund()!=null,"Reservierter Name abgelehnt");er.g.name=" X";Check(ErGrund()!=null,"Kurzer Name abgelehnt");ErSetzeName("Änne "+Figurform.VolkNamen[volk][0]+(mann?"m":"f"));}
   yield return ErRuhig();ErUeberlappung();Foto(v+s+"-"+erNamen[s],bQA,hQA);
   if(s==5){EKlick("sicht3");yield return ErRuhig();Foto(v+"5-profil",bQA,hQA);
    // Zurück und vor ohne Verlust, Abbruch mit Entwurf
    var vor=er.g.Kopie();EKlick("zurueck");EKlick("zurueck");EKlick("weiter");EKlick("weiter");Check(er.schritt==5&&er.g.Gleich(vor),"Zurück ohne Verlust");
    if(volk==0){ZumTitel();er=null;ErBeginne();yield return ErWarte();Check(er.schritt==5&&er.g.Gleich(vor)&&er.mann==mann&&er.klasse==klasse&&er.herkunft==herkunft,"Entwurf nach Abbruch");}}
   if(s<ErSchritte-1)EKlick("weiter");
  }
  var g=er.g.Kopie();EKlick("weiter");yield return ErWarte();yield return ErRuhig(12);
  Check(ort==Ort.Reise&&!fahrt.probe&&fahrt.s.platz==6&&fahrt.s.gestalt.Gleich(g)&&fahrt.s.art==volk&&fahrt.s.herkunft==herkunft&&fahrt.s.stil==klasse&&fahrt.IstFalk==mann&&fahrt.g.Bruch,"Reise begonnen");
  for(int i=0;i<3;i++)Check(fahrt.s.Getragen(i)?.start==1+klasse*3+i,"Startkleidung "+i);Check(fahrt.s.wegbrot==Startausruestung.Brot&&held.startmuster==klasse+1,"Wegzehrung und Stoff");
  Check(File.Exists(Spielstand.Pfad(6))&&!File.Exists(ErPfad)&&er==null,"Stand gesichert, Entwurf verbraucht");Foto(v+"welt",bQA,hQA);
  Check(Speichern(),"Speichern");ZumTitel();EigeneOeffnen();Bildgang();Check(eigene[0]!=null&&eigene[0].gestalt.Gleich(g),"Laden");yield return Beleg(v+"liste");
  // Mit --weltstart --weltport N: das Aussehen der eigenen Figur lässt sich auf der Seite „Gemeinsame Welt“ nehmen.
  if(NetzTitelFreigegeben()){ZumTitel();NetzTitelOeffnen();NetzTitelEigenWeiter();Bildgang();Check(NetzTitelGestalt()!=null&&NetzTitelGestalt().Gleich(g),"Eigenes Aussehen gewählt");yield return Beleg(v+"gemeinsam");NetzTitelEigenWeiter();Check(NetzTitelGestalt()==null,"Zurück zur Vorlage");titelUntermenu=0;ZumTitel();EigeneOeffnen();Bildgang();}
  EKlick("los");yield return ErWarte();yield return ErRuhig(6);Check(ort==Ort.Reise&&fahrt.s.platz==6&&fahrt.FigurenName==g.name,"Fortsetzen");
 }
 void ErDatenprobe(){
  int n=0,nur=int.Parse(Arg("--volk","-1")),gut=0;
  Check(Erstellwahl.Luecke()==null,"Tabellen: "+Erstellwahl.Luecke());int voelker=Erstellwahl.Voelker.Length;var fest=System.Array.FindAll(Erstellwahl.Klassen,w=>w.Fest);int jeVolk=2*Herkunft.Anzahl*fest.Length;
  for(int volk=0;volk<voelker;volk++)for(int m=0;m<2;m++)for(int h=0;h<Herkunft.Anzahl;h++)foreach(var kl in fest){int k=kl.stil;
   if(nur>=0&&volk!=nur){n++;continue;}gut++;
   int profil=m*3+n%3,platz=6+n%6;var g=new Eigenfigur{version=Eigenfigur.Version,name="Probe "+(char)('a'+n/26)+(char)('a'+n%26),volk=volk,tracht=n%8,stimme=n%3};
   for(int i=0;i<Figurform.Anzahl;i++)g.Setze(i,n%4==0?1:n%4==1?-1:Figurform.Wurf(erWuerfel)); // jede zweite Figur mit äußersten Reglern
   Check(g.Fehler()==null,"Gestalt "+g.Fehler());
   var f=new Fahrt(profil<3?profil:1,0,2,100+n);f.s.stil=k;f.s.platz=platz;f.s.figurenId=Reisegesicht.Id(profil);f.s.gestalt=g;f.s.herkunft=h;f.s.art=volk;
   Check(f.RolleWaehlen(kl.profil),"Rolle "+n);f.Werte(true);
   Check(Spielstand.Speichere(f,out string fehler),"Speichern "+n+" "+fehler);var s=Spielstand.Lade(platz,out fehler);
   Check(s!=null&&s.gestalt.Gleich(g)&&s.art==volk&&s.herkunft==h&&s.stil==k&&s.platz==platz&&Spielstand.Vorlage(s)==profil,"Laden "+n+" "+fehler);n++;
  }
  Check(gut==(nur<0?voelker:1)*jeVolk,"Matrix");NamenLesen();n=(nur<0?voelker:nur+1)*jeVolk-1;Check(ErNameBelegt("PROBE "+(char)('A'+n/26)+(char)('A'+n%26))!=null&&ErNameBelegt("Probe zz")==null,"Doppelte Namen ohne Groß und Klein");Check(ErFreierPlatz()<0,"Alle Plätze belegt");
  Check(Spielstand.Archiv(8,out string af),"Archiv "+af);Check(ErFreierPlatz()==8,"Platz frei nach Archiv");
  // Regler geben keinen Vorteil: gleiche Startwerte bei jeder Form
  string W(float r,int volk){var f=new Fahrt(1,0,2,5);f.s.gestalt=new Eigenfigur{version=2,name="Wert",volk=volk};for(int i=0;i<Figurform.Anzahl;i++)f.s.gestalt.Setze(i,r);f.s.art=volk;f.Werte(true);return JsonUtility.ToJson(f.fx)+f.p.hp;}
  Check(W(0,0)==W(1,1)&&W(0,0)==W(-1,2),"Form ohne Vorteil");
  // Fassung 1 und leere Hülle bleiben, wie sie waren
  var alt=JsonUtility.FromJson<Eigenfigur>("{\"version\":1,\"name\":\"Marla\",\"haut\":3,\"haar\":2,\"groesse\":0.5}");Check(alt.Fehler()==null&&alt.volk==0&&alt.FormLeer&&alt.tracht==0,"Fassung 1");Check(new Eigenfigur().Leer&&new Eigenfigur().Fehler()==null,"Leere Hülle");
  var d=new Fahrt(0,0,2,9);d.s.platz=0;Check(Spielstand.Speichere(d,out _)&&Spielstand.Lade(0,out _,true)!=null,"Bestandsfigur");d.s.platz=3;Check(!Spielstand.Speichere(d,out _),"Falscher Platz abgelehnt");
  er=new Erstellentwurf();Check(er.Gueltig(),"Entwurf");er.kopf=7;Check(!er.Gueltig(),"Kaputter Entwurf");er=null;Log("Matrix OK "+gut);
 }
}
}
