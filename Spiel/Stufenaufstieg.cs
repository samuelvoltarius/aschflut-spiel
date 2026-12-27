using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Stufenaufstieg der Spielfigur (O126): sammeln, aufrichten, Blick hoch, ausatmen; dazu Lichtsäule und Wind im Umhang.
// Bei Stufe 10, 20, 30 … länger, höher und mit gehobenen Armen. Nichts davon sperrt die Steuerung:
// Wer handelt, läuft, schwimmt, reitet oder kämpft, verliert nur die Geste; das Licht läuft weiter und folgt der Figur.
// Der Höhepunkt liegt bei AufstiegHoehepunkt(gross) Sekunden nach dem Impuls „level“, danach richtet sich der Klang.
public partial class Ablauf {
 float aufZeit=99,aufKoerper,aufArme;bool aufGross;float windVorher,windGesetzt=-1;Vector3? aufBlick; // Blickrichtung des Prüffilms, sonst gilt die Spielkamera
 public static float AufstiegHoehepunkt(bool gross)=>gross?1.55f:1.05f;
 static float AufstiegDauer(bool gross)=>gross?4.2f:2.7f;
 static bool AufstiegGross(int stufe)=>stufe%10==0;
 void AufstiegBeginn(int stufe){bool g=AufstiegGross(stufe);if(aufZeit<.4f&&aufGross&&!g)return;aufGross=g;aufZeit=0;} // mehrere Stufen auf einmal: eine Geste, die größere gewinnt
 static float Welle(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 // Vor der Pose: Uhr, Freigabe und Wind. Der Wind gehört dem Wetter; der alte Wert kommt zurück, falls ihn niemand neu setzt.
 void AufstiegFuehren(float dt){
  foreach(var m in mitAufstieg)m.zeit+=dt;if(fahrt.NetzAufstieg==null){fahrt.NetzAufstieg=MitspielerAufstieg;fahrt.NetzHaltung=MitspielerHaltung;}
  var w=held.wetter;if(windGesetzt>=0&&w.wind==windGesetzt)w.wind=windVorher;windGesetzt=-1;
  if(aufZeit>AufstiegDauer(aufGross)){aufKoerper=aufArme=0;return;}
  float war=aufZeit;aufZeit+=dt;var f=fahrt;var p=f.p;
  bool frei=p.kunst<0&&p.schub<=0&&p.hp>0&&!f.Reitet&&!f.SturzSichtbar&&!Springt(f)&&f.Wasser.Mischung<.05f&&held.rig.schwimmAnteil<.01f&&p.tempo<.15f&&!(held.pflege?.Beschaeftigt??false)&&stuetz<.05f&&f.AktuelleBerufsaktion?.akteur!="spieler";
  aufKoerper=MoveTowards(aufKoerper,frei?1:0,dt*(frei?4:7));
  // Mit der Waffe in der Hand oder bei Gefahr richtet sie sich nur auf, die Arme bleiben in Bereitschaft.
  aufArme=MoveTowards(aufArme,frei&&held.zeichen.verwahrt>.9f&&f.k.gefahr<=0?1:0,dt*(frei?4:7));
  float h=AufstiegHoehepunkt(aufGross),b=Welle(h*.55f,h,aufZeit)*(1-Welle(h+.5f,AufstiegDauer(aufGross),aufZeit));
  // Gewicht: beim Sammeln auf das eine Bein, beim Aufrichten auf das andere, dort bleibt es bis zum Ende.
  if(aufKoerper>.01f&&held.rig.leben!=null&&(war<=0||war<h*.5f&&aufZeit>=h*.5f))held.rig.leben.Verlagern(war<=0?h:AufstiegDauer(aufGross));
  if(b>.01f){windVorher=w.wind;w.wind=windGesetzt=Max(w.wind,(aufGross?7.5f:5f)*b);}
 }
 // Oberkörper, Kopf und Arme als Zuschlag auf die Haltung, vor dem Fußaufsatz.
 void AufstiegHaltung(float dt)=>AufstiegPose(held.rig,aufZeit,aufGross,aufKoerper,aufArme);
 // Dieselbe Geste für jede Figur mit diesem Skelett, auch für Mitspieler.
 static void AufstiegPose(Skelett r,float t,bool gross,float koerper,float arme){
  if(koerper<.003f)return;float h=AufstiegHoehepunkt(gross),ende=AufstiegDauer(gross),g=gross?1:.72f,k=SmoothStep(0,1,koerper);
  int GlNr(string n)=>r.mass.nr[n];void Dreh(string n,float x,float y,float z,float w){if(Abs(w)>.001f)r.DreheUm(GlNr(n),Quaternion.Euler(x*w,y*w,z*w));}
  float ab=h+(gross?1.1f:.55f);float Hoch(float von,float bis,float spaeter)=>Welle(von,bis,t)*(1-Welle(ab+spaeter,ende-.12f+spaeter*.3f,t));
  float sammeln=Welle(0,h*.42f,t)*(1-Welle(h*.42f,h*.85f,t)),atem=Welle(h,h+.35f,t)*(1-Welle(h+.5f,h+1.3f,t));
  // Die Bewegung läuft von unten durch den Körper: Lende, Brustkorb, Schultern, Kopf. Die rechte Seite führt, der Rumpf dreht sich ihr nach.
  float u1=Hoch(h*.36f,h*.86f,0),u2=Hoch(h*.44f,h*.96f,.06f),u3=Hoch(h*.52f,h+.06f,.12f),leb=Sin(t*1.9f)*.5f+Sin(t*3.1f+1)*.3f;
  Dreh("spine_01",5*sammeln-3*u1*g,-3*sammeln+4*u1*g,1.5f*sammeln-2.5f*u1*g,k);Dreh("spine_02",6*sammeln-4.5f*u2*g+1.5f*atem,-3*sammeln+5*u2*g,2*sammeln-3*u2*g+.6f*leb*u2,k);Dreh("spine_03",6*sammeln-6.5f*u3*g+2*atem,-4*sammeln+6*u3*g,2*sammeln-3.5f*u3*g,k);
  // Schultern: beim Sammeln nach vorn, dann öffnen sie sich ungleich und sinken mit dem Ausatmen.
  Dreh("clavicle_r",0,-5*sammeln+9*u3*g,(gross?7:3)*u3-3*atem,k);Dreh("clavicle_l",0,5*sammeln-6*u3*g,-(gross?3:1.5f)*u3+3*atem,k);
  float kopf=Welle(h*.72f,h+.24f,t)*(1-Welle(ab+.18f,ende,t));
  Dreh("neck_01",8*sammeln-6*kopf*g,2*sammeln-4*kopf*g,3*kopf*g,k);Dreh("head",10*sammeln-10*kopf*g,3*sammeln-5*kopf*g,4*kopf*g+.8f*leb*kopf,k);
  float a=SmoothStep(0,1,arme);if(a<.003f)return;var brust=r.stelle[GlNr("spine_03")];
  for(int s=0;s<2;s++){
   string e=s==0?"_l":"_r";int o=GlNr("upperarm"+e),u=GlNr("lowerarm"+e),d=GlNr("hand"+e);float z=Sign(r.stelle[o].x-brust.x);var sch=r.stelle[o];bool vorn=s==1;
   float lang=(r.stelle[u]-sch).magnitude+(r.stelle[d]-r.stelle[u]).magnitude,versatz=vorn?0:.17f; // die Rechte führt, die Linke folgt tiefer und später
   float offen=Welle(h*(vorn?.46f:.52f)+versatz,h+.08f+versatz,t)*(1-Welle(ab+versatz,ende-.1f+(vorn?.0f:.08f),t))*a;if(offen<.003f)continue;
   // klein: Arme öffnen sich tief nach außen; groß: die rechte Hand steigt bis Schulterhöhe, die linke bleibt offen vor der Hüfte
   Vector3 richtung=gross?vorn?new Vector3(z*.58f,.10f,.52f):new Vector3(z*.60f,-.52f,.42f):vorn?new Vector3(z*.50f,-.66f,.36f):new Vector3(z*.40f,-.86f,.18f);
   var ziel=sch+richtung.normalized*lang*(gross?vorn?.80f:.86f:vorn?.90f:.955f)+new Vector3(.006f*leb,.012f*Sin(t*1.7f+s*1.3f)+.018f*atem,0);var ist=r.stelle[d];
   // Beim Sammeln ziehen die Hände erst leicht zur Mitte, bevor sie sich öffnen.
   var weg=Vector3.Lerp(ist,ziel,offen)+new Vector3(z*.08f,0,.04f)*(4*offen*(1-offen));
   r.Kette(o,u,d,weg,Vector3.Lerp(r.stelle[u],sch+new Vector3(z*(vorn?.34f:.30f),gross?vorn?-.40f:-.34f:-.28f,gross&&vorn?.02f:-.12f),offen),1);
   // Handflächen halb nach vorn oben, die linke weniger
   var l=(r.stelle[GlNr("middle_01"+e)]-r.stelle[d]).normalized;var q=r.stelle[GlNr("index_01"+e)]-r.stelle[GlNr("pinky_01"+e)];var innen=Vector3.Cross(l,q).normalized*(s==0?-1:1);
   var arm=(r.stelle[d]-r.stelle[u]).normalized;var soll=Vector3.ProjectOnPlane(new Vector3(0,gross&&vorn?.75f:.25f,1),arm).normalized;float w=Vector3.SignedAngle(Vector3.ProjectOnPlane(innen,arm),soll,arm);
   w=Clamp(w,-75,75)*(vorn?.9f:.6f);r.DreheUm(u,Quaternion.AngleAxis(w*.55f*offen,arm));r.DreheUm(d,Quaternion.AngleAxis(w*.45f*offen,arm));
   // Finger bleiben locker: halb geöffnet, jeder anders, der kleine am rundesten; sie kommen nach der Hand.
   float finger=Welle(h*.75f+versatz,h+.35f+versatz,t)*offen;int nf=0;foreach(var fi in new[]{"index_0","middle_0","ring_0","pinky_0"}){
    var hq=(r.stelle[GlNr("middle_01"+e)]-r.stelle[d]).normalized;
    for(int j=1;j<3;j++){int m=GlNr(fi+j+e);var jetzt=(r.stelle[GlNr(fi+(j+1)+e)]-r.stelle[m]).normalized;r.DreheUm(m,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(jetzt,hq),finger*((vorn?.58f:.42f)-.10f*nf-.10f*(j-1)+.04f*Sin(t*2.1f+nf))));}
    nf++;}
  }
 }
 // Lichtsäule: steigt aus dem Boden, ist am Höhepunkt am hellsten und zieht sich nach oben zusammen.
 void AufstiegLicht(){
  AufstiegLicht(fahrt.p.ort,aufZeit,aufGross);
  for(int i=mitAufstieg.Count-1;i>=0;i--){var m=mitAufstieg[i];if(m.zeit>=AufstiegDauer(m.gross)||m.f!=fahrt){mitAufstieg.RemoveAt(i);continue;}if(fahrt.NetzOrt(m.id,out var ort))AufstiegLicht(ort,m.zeit,m.gross);}
 }
 void AufstiegLicht(Vector2 ort,float t,bool gross){
  float ende=AufstiegDauer(gross);if(t>=ende)return;var f=fahrt;float h=AufstiegHoehepunkt(gross),g=gross?1.45f:1;
  float an=Welle(h*.30f,h,t),aus=1-Welle(h+.35f,ende,t),k=an*aus;var fuss=f.g.Szene(ort,.09f);const int gold=0xffd385,hell=0xfff0cf;
  // Die Säule steht aus Sicht der Kamera hinter der Figur, damit Gesicht und Haltung frei bleiben.
  var hinten=Vector3.ProjectOnPlane(aufBlick??cam.transform.forward,Vector3.up).normalized*1.05f; // weit genug weg, dass Schleppe und Umhang nicht hineinragen
  float hoch=5.2f*g*an+2.5f*g*(1-aus);var spitze=fuss+Vector3.up*hoch;var unten=fuss+Vector3.up*(1.6f*g*(1-aus));
  unten+=hinten;spitze+=hinten;
  // Kein gerader Balken: mehrere breite, schwache Schleier, jeder anders lang, leicht geneigt und langsam wandernd.
  // Unten beginnen sie erst über den Knien und laufen überall weich aus. So schneidet kein Licht durch Rock oder Boden, und der Stoff brennt nicht aus.
  var seit=cam.transform.right;for(int i=0;i<9;i++){float z=Repeat(i*.6180f,1),weit=Lerp(.30f,.95f,z)*g*(.6f+.4f*aus),zieht=Sin(t*(.5f+.3f*z)+i*2.1f)*.20f*g,neigt=(z-.5f)*.7f*g+zieht*.5f;
   funkeln.Schleier(unten+seit*zieht+Vector3.up*.45f,Vector3.Lerp(unten,spitze,.62f+.38f*Repeat(i*.7549f,1))+seit*(zieht+neigt),i%3==0?hell:gold,.082f*k*(1.15f-.5f*z)*(.85f+.15f*Sin(t*2.1f+i*2.4f)),weit,x=>SmoothStep(0,1,x*2.2f)*SmoothStep(0,1,(1-x)*1.8f));}
  // Ein einziger weicher Hof hinter Kopf und Schultern, er endet über dem Boden.
  funkeln.Punkt(unten+Vector3.up*1.65f,1.25f,gold,.27f*k);
  // Staub schwebt langsam durch das Licht.
  for(int i=0;i<(gross?46:26);i++){float z=Repeat(i*.6180f,1),y=Repeat(z+t*(.05f+.05f*Repeat(i*.37f,1)),1),w=i*2.399f+t*.35f,rad=(.15f+.75f*Repeat(i*.7549f,1))*g;var p=unten+Vector3.up*(y*hoch*.8f)+new Vector3(Cos(w)*rad,0,Sin(w)*rad);funkeln.Punkt(p,.012f+.012f*z,hell,.9f*k*Sin(PI*y)*(.5f+.5f*Sin(t*3+i)));}
  // Zwei Ringe laufen am Boden nach außen, bei runden Stufen ein dritter.
  for(int i=0;i<(gross?3:2);i++){float s=(t-h*.55f-i*.28f)/1.25f;if(s>0&&s<1)funkeln.Ring(ort,(.35f+2.6f*g*(1-(1-s)*(1-s))),i==0?hell:gold,1.5f*(1-s)*(1-s),.088f,.05f);}
  // Funken steigen in Spiralen; jeder hat eigene Höhe und eigenes Tempo.
  int n=gross?46:24;for(int i=0;i<n;i++){
   float zufall=Repeat(i*.6180f,1),start=h*.25f+zufall*h*1.1f,s=(t-start)/(1.1f+.7f*Repeat(i*.3719f,1));if(s<=0||s>=1)continue;
   float w=i*2.399f+s*(2.2f+zufall),rad=(.75f-.38f*s)*(.7f+.5f*zufall);var p=fuss+new Vector3(Cos(w)*rad,(.1f+2.9f*g*s),Sin(w)*rad);funkeln.Punkt(p,.040f+.034f*zufall,i%3==0?hell:gold,2.8f*Sin(PI*s));
  }
  if(k>.02f&&funkeln.leuchten.Count<6){var c=Daten.Farbe(gold).linear;var ton=new Vector3(c.r,c.g,c.b);
   // Lichtkante: ein enges Licht hoch hinter der Figur streift Haar, Schultern und Arme und reicht kaum bis zum Boden.
   funkeln.leuchten.Add(new Lichtschrift.Leuchte{ort=fuss+hinten*.75f+Vector3.up*2.15f,weit=2.7f*g,kraft=ton*(5.6f*k)});
   // Nur ein Hauch von vorn, damit das Gesicht nicht im Schatten steht.
   if(funkeln.leuchten.Count<6)funkeln.leuchten.Add(new Lichtschrift.Leuchte{ort=fuss-hinten*1.2f+Vector3.up*2.1f,weit=3.2f,kraft=ton*(.30f*k)});}
 }
 // Mitspieler: Steigt die Stufe einer Netzfigur, sieht man bei ihr dasselbe Licht und dieselbe Geste. Der Server schickt dafür nichts Neues.
 sealed class MitAufstieg{public int id;public float zeit,koerper;public bool gross;public Fahrt f;}
 readonly System.Collections.Generic.List<MitAufstieg> mitAufstieg=new System.Collections.Generic.List<MitAufstieg>();
 void MitspielerAufstieg(int id,int stufe,float abstand2){
  if(id==fahrt.NetzEigeneId&&aufZeit<AufstiegDauer(aufGross)||abstand2>45*45)return;var alt=mitAufstieg.Find(m=>m.id==id);if(alt!=null)mitAufstieg.Remove(alt);
  if(mitAufstieg.Count<4)mitAufstieg.Add(new MitAufstieg{id=id,gross=AufstiegGross(stufe),f=fahrt}); // vier Säulen zugleich genügen
 }
 void MitspielerHaltung(int id,Skelett r,bool ruht,bool frei,float dt){
  foreach(var m in mitAufstieg)if(m.id==id){m.koerper=MoveTowards(m.koerper,ruht?1:0,dt*(ruht?4:7));AufstiegPose(r,m.zeit,m.gross,m.koerper,frei?m.koerper:0);return;}
 }
 // Die besten freien Plätze: eben, Kamerakorridor leer, hinter der Figur weit nichts im Weg (Zelt, Wand). Jeder mindestens 7 m vom anderen.
 static System.Collections.Generic.List<(Vector2 ort,float kurs)> AufstiegPlaetze(Fahrt f){
  var alle=new System.Collections.Generic.List<(float wert,Vector2 ort,float kurs)>();var a=f.g.altar.P;
  for(int i=0;i<1600;i++){
   float r=3+1.1f*Sqrt(i),w=i*2.39996f;var q=a+Fahrt.Richtung(w)*r;if(!f.g.Frei(q,1.4f,f.Offen))continue;float h=f.g.Hoehe(q);
   for(int k=0;k<8;k++){
    float yaw=k*PI/4,schief=0,voll=0;bool gut=true;
    for(int s=-3;s<=2&&gut;s++){var v=Fahrt.Richtung(yaw+s*.14f);for(int j=1;j<=7&&gut;j++){gut=f.g.Frei(q+v*j,.6f,f.Offen);schief=Max(schief,Abs(f.g.Hoehe(q+v*j)-h)*.5f);}}
    if(!gut)continue;
    for(int s=-4;s<=4;s++){var v=Fahrt.Richtung(yaw+PI+s*.13f);for(int j=2;j<=16;j+=2)if(!f.g.Frei(q+v*j,.3f,f.Offen)){voll+=(18-j)*.01f;break;}}
    alle.Add((schief+voll+r*.002f,q,yaw));
   }
  }
  alle.Sort((x,y)=>x.wert.CompareTo(y.wert));var gewaehlt=new System.Collections.Generic.List<(Vector2 ort,float kurs)>();
  foreach(var x in alle){if(gewaehlt.Count>=8)break;if(gewaehlt.TrueForAll(o=>(o.ort-x.ort).sqrMagnitude>49))gewaehlt.Add((x.ort,x.kurs));}
  return gewaehlt;
 }
 // Prüffilm --aufstiegfilm: Stufe 7 in Ruhe, Stufe 10 in Ruhe, Stufe 8 im Lauf, Stufe 9 im Kampf. Misst Schritte je Bild und ob die Steuerung frei bleibt.
 IEnumerator Aufstiegfilm(){
  Bereit();var f=KpFertig(Flutlehre.Klasse,2,9).f;Einschiffen(f);f.DorfWetter=()=>new Vector4(0,16,0,1);versteckt=true;InsBild(.016f,true);for(int i=0;i<4;i++)yield return null;
  // Heller, freier Platz im Dorf, die Figur schaut zur Kamera; die Kamera zieht langsam herum und kommt etwas näher.
  var plaetze=AufstiegPlaetze(f);bool platzDa=plaetze.Count>0;int wahl=Clamp(int.Parse(Arg("--platz","0")),0,Max(0,plaetze.Count-1));var mitte=platzDa?plaetze[wahl].ort:f.p.ort;float kurs=platzDa?plaetze[wahl].kurs:0;if(!platzDa)Log("ABWEICHUNG | Aufstiegfilm | kein freier Platz");string nur=Arg("--szenen","klein,gross,lauf,kampf,mitspieler");Leben.Kamera=cam;var n=new Kampfmessung(f);n.Frisch(0);string text="";int fehler=0;
  void Nah(float seite,float weit){var r=held.ort;float g=r.lossyScale.y;var ziel=r.position+Vector3.up*1.12f*g;cam.transform.position=ziel+Quaternion.Euler(0,seite,0)*r.forward*weit*g+Vector3.up*.05f*g;cam.transform.LookAt(ziel);cam.fieldOfView=30;}
  void Leise(){versteckt=true;meldung=null;meldungBis=0;}
  // --szenen platz: je ein Bild von jedem freien Platz, danach mit --platz N filmen
  if(Array.IndexOf(nur.Split(','),"platz")>=0)for(int q=0;q<plaetze.Count;q++){f.route.Clear();f.Stopp();f.p.ort=plaetze[q].ort;f.p.winkel=plaetze[q].kurs;for(int i=0;i<150;i++){Leise();Bildgang(Fahrt.Takt);if(i%30==0)yield return null;}Nah(-24,5.2f);yield return null;Leise();Foto("Platz-"+q+"-a",960,540);Nah(8,4.5f);yield return null;Foto("Platz-"+q+"-b",960,540);}
  foreach(var (name,stufe,lage) in new[]{("klein",7,0),("gross",10,0),("hinten",10,3),("lauf",8,1),("kampf",9,2)}){
   if(Array.IndexOf(nur.Split(','),name)<0)continue;f.route.Clear();f.Stopp();if(platzDa){f.p.ort=mitte;f.p.winkel=kurs;}
   f.k.gegner.Clear();f.k.strahlen.Clear();f.k.flutwellen.Clear();f.p.kunst=-1;f.k.gefahr=0;var z=lage==2?n.Gegner(2,6,ruhig:true):null;if(z!=null)z.hp=z.max=1e6f;
   for(int i=0;i<270;i++){if(lage==2)f.k.gefahr=1;Leise();Bildgang(Fahrt.Takt);if(i%60==0)yield return null;}
   f.Anstoss("level",f.p.ort,id:stufe);float ruck=0,geste=0,arme=0,weg=0;bool wirkt=false;int hand=GlNr("hand_l"),kopf=held.rig.kopf;Vector3 alt=held.rig.stelle[hand],altK=held.rig.stelle[kopf];var ort=f.p.ort;
   for(int i=0;i<276;i++){
    if(lage==2){f.k.gefahr=1;f.p.fokus=f.fx.fokus;if(i==25){f.p.cd[0]=0;wirkt=f.Wirke(0,z.ort,null,true,z.id);}}
    if(lage==1&&i==3)for(int a=0;a<16&&f.route.Count==0;a++)f.Weg(ort+Fahrt.Richtung(a*PI/8)*7.5f); // gehaltene Tasten zählen im Prüflauf nicht
    Leise();aufBlick=-(Quaternion.Euler(0,lage==3?165:-10,0)*held.ort.forward);Bildgang(Fahrt.Takt);
    if(lage==0||lage==3){ruck=Max(ruck,Max((held.rig.stelle[hand]-alt).magnitude,(held.rig.stelle[kopf]-altK).magnitude));}alt=held.rig.stelle[hand];altK=held.rig.stelle[kopf];geste=Max(geste,aufKoerper);arme=Max(arme,aufArme);
    if(i%2==0){float zug=SmoothStep(0,1,i/275f);Nah(lage==2?Lerp(-78,-62,zug):Lerp(-24,8,zug)+(lage==3?175:0),lage==1?6.5f:Lerp(5.2f,4.5f,zug));yield return null;Leise();Foto("Aufstieg-"+name+"-"+(i/2).ToString("D3"),1920,1080);}
   }
   weg=(f.p.ort-ort).magnitude;bool gut=lage==0||lage==3?geste>.95f&&arme>.95f&&ruck<.09f:lage==1?weg>1&&aufKoerper<.05f:wirkt&&arme<.05f;if(!gut)fehler++;
   text+=$"{name} {(gut?"gut":"ABWEICHUNG")} Geste {geste:F2} Arme {arme:F2} größter Schritt {ruck*100:F1} cm Weg {weg:F1} m; ";
  }
  // Ein Mitspieler steigt neben der Spielfigur auf Stufe 10: Das Bild kommt allein aus seiner höheren Stufe.
  if(Array.IndexOf(nur.Split(','),"mitspieler")>=0){f.k.gegner.Clear();f.k.strahlen.Clear();f.k.gefahr=0;f.route.Clear();for(int i=0;i<60;i++)Bildgang(Fahrt.Takt);
   f.NetzAuge=cam;f.NetzbildVorbereiten();var platz=f.g.Nahe(f.p.ort+new Vector2(3,1),.6f,true,f.p.ort);var er=new NetzFigur{id=4711,name="Mitspieler",form="m",figurenId=3,art="held",rolle="",aktion="ruhe",waffe="",hp=100,maxhp=100,stufe=9,x=platz.x,z=platz.y,blick=held.ort.eulerAngles.y+180};var alle=new[]{er};
   void Mit(){versteckt=true;Bildgang(Fahrt.Takt);f.NetzbildAktualisieren(alle,int.MinValue,Fahrt.Takt);}
   for(int i=0;i<60;i++){Mit();if(i%10==9)yield return null;}
   aufZeit=99;er.stufe=10;float koerper=0;bool licht=false;
   for(int i=0;i<276;i++){
    aufBlick=-(Quaternion.Euler(0,-15,0)*held.ort.forward);Mit();foreach(var m in mitAufstieg){koerper=Max(koerper,m.koerper);licht=true;}
    if(i%3==0){var o=f.g.Szene(platz)+Vector3.up*1.2f;cam.transform.position=o+Quaternion.Euler(0,-15,0)*held.ort.forward*5.4f+Vector3.up*.1f;cam.transform.LookAt(o);cam.fieldOfView=34;yield return null;Foto("Aufstieg-mitspieler-"+(i/3).ToString("D3"),720,900);}
   }
   bool gut=licht&&koerper>.95f&&aufZeit>90&&mitAufstieg.Count==0;if(!gut)fehler++;text+=$"mitspieler {(gut?"gut":"ABWEICHUNG")} Licht {licht} Geste {koerper:F2} Reste {mitAufstieg.Count}; ";f.NetzbildLoeschen();}
  for(int i=0;i<30;i++)Bildgang(Fahrt.Takt);bool wind=windGesetzt<0;if(!wind)fehler++;
  Log($"Aufstiegfilm | {text}Wind zurück {wind} | {fehler} Abweichungen");Application.Quit(fehler>0?1:0);
 }
}
}
