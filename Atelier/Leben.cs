using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Skelett {
 // Ohne Leben bleibt jede Pose genau wie bisher.
 internal Leben leben;
}
// Haltung, Atem, Blick und Mimik einer Person über der abgetasteten Grundpose (O44).
// Jede Person hat eigenen Zufall und eigene Zeit, nichts läuft in einer festen Schleife.
// Reihenfolge je Bild: Becken und Beine, Rumpf, Kopf und Augen, Finger, Gesicht.
// Winkel in Grad, riglokal: +x rechte Seite der Person, +y oben, +z vorn.
public sealed partial class Leben {
 public static readonly bool An=!Ablauf.Flag("--ohne-leben");
 // Weltort der Kamera. Nahe Personen vollständig, mittlere ohne Gesicht und Finger, ferne nur Grundpose.
 public static Camera Kamera;
 public bool selbst;           // Gesten gleich mit der Pose setzen (Spielfigur)
 const float Nah=11,Mittel=23; // Meter bei 60 Grad Bildwinkel: Es zählt, wie groß die Figur im Bild ist
 static uint folge;
 uint wuerfel;
 public int rede{get=>stimme?1:redeSoll;set=>redeSoll=value;}int redeSoll;public bool stimme; // stimme: eine Aufnahme läuft, der Mund folgt ihr
 //              // 0 frei, 1 redet, 2 hört zu, 3 ruft
 public Vector3? partner;      // Weltort des Gegenübers (Augenhöhe)
 public bool linksFrei=true,rechtsFrei=true; // Hände ohne Griff
 public bool greiftLinks,greiftRechts;   // von außen gesetzt, solange eine Hand etwas anderes fasst (Geländer, Fels, Boden)
 public float kinn;            // Grad, um die der Kopf höher ruht (unter einer Krempe)
 public float stuetze;         // -1..1: bevorzugte Seite für das Gewicht (Stab, Tresen)
 public float freundlich=.26f; // Grundstimmung der Mundwinkel
 public float schulter=3;      // Grad, um die die Schultern gegenüber der Aufnahme sinken
 public float schwere=1;       // größer = älter, müder: tiefer, langsamer
 public readonly Lidschlag Lider=new Lidschlag();public float konzentration; // 0..1: Arbeit mit den Händen, der Blick bleibt länger offen
 public float Schluss,SchlussR,BlickX,BlickY,Kiefer,Breit,Rund,Brauen,Sorge,Laecheln,Eng;
 public float Ruhezeit{get;private set;} // langsame eigene Zeit für die Grundpose im Stand
 public float Gangzeit{get;private set;} // Weg geteilt durch Schrittlänge: Füße rutschen nicht
 public float Laufzeit{get;private set;} // dasselbe für das Rennen
 public static float Laufschritt=2.32f;   // m/s, bei denen der Laufclip mit eigener Zeit passt
 public int Stufe{get;private set;}
 float zeit,anteil,stand=1,seite,seiteV,seiteZiel,seiteRest=2,atem,atemDauer=4,atemTiefe=1;
 float zielG,zielN,blickRest,wartG,wartN,wartRest,kopfG,kopfGV,kopfN,kopfNV,rumpfG,rumpfGV,augeG,augeN;
 float nickRest=3,nickZeit=9,neig,neigV,tempo,tempoV,nick,nickV,schub,schubV,geste,gesteV,schlag,schlagV;
 float silbeZeit,silbeDauer=.2f,silbeOffen,silbeBreit,silbeRund,phrase,pause=.3f,betont,mitGeste;bool lippenZu;int silbeNr;
 Vector3 ortAlt;bool ortDa;
 readonly float n0,ruheMitte;
 int thighL,thighR,calfL,calfR,footL,footR,s1,s2,s3,neck,clavL,clavR,oaL,oaR,uaL,uaR,haL,haR,mand;int[] fing;float[] fingW;bool gebunden;
 public Leben(){wuerfel=2463534242u^(++folge*2654435761u);for(int i=0;i<4;i++)Zufall();n0=Zufall()*100;ruheMitte=Zufall()*5;seite=seiteZiel=Zufall()<.5f?-.8f:.8f;seiteRest=Spanne(2,6);atem=Zufall();blickRest=Spanne(.3f,2);nickRest=Spanne(1,3);zeit=Zufall()*50;Ruhezeit=ruheMitte;}
 float Zufall(){wuerfel^=wuerfel<<13;wuerfel^=wuerfel>>17;wuerfel^=wuerfel<<5;return (wuerfel&0xFFFFFF)/16777216f;}
 float Spanne(float a,float b)=>a+(b-a)*Zufall();
 float Rausch(float tempo,int spur)=>2*PerlinNoise(n0+zeit*tempo,spur*7.31f+n0*.37f)-1;
 // Kritisch gedämpfte Feder, bildratenunabhängig.
 static void Feder(ref float x,ref float v,float ziel,float w,float dt){float e=Exp(-w*dt),a=x-ziel,b=v+w*a;x=ziel+(a+b*dt)*e;v=(v-w*b*dt)*e;}
 static float Weich(float x){x=Clamp01(x);return x*x*(3-2*x);}
 void Binde(Skelett r){
  var n=r.mass.nr;thighL=n["thigh_l"];thighR=n["thigh_r"];calfL=n["calf_l"];calfR=n["calf_r"];footL=n["foot_l"];footR=n["foot_r"];s1=n["spine_01"];s2=n["spine_02"];s3=n["spine_03"];neck=n["neck_01"];
  clavL=n["clavicle_l"];clavR=n["clavicle_r"];oaL=n["upperarm_l"];oaR=n["upperarm_r"];uaL=n["lowerarm_l"];uaR=n["lowerarm_r"];haL=n["hand_l"];haR=n["hand_r"];mand=n["mandible"];
  fing=new int[24];fingW=new float[24];string[] f={"index","middle","ring","pinky"};
  for(int h=0;h<2;h++)for(int i=0;i<4;i++)for(int k=0;k<3;k++){fing[h*12+i*3+k]=n[f[i]+"_0"+(k+1)+(h==0?"_l":"_r")];fingW[h*12+i*3+k]=(k==0?7:k==1?13:7)+i*(k==1?3.5f:2.5f);}
  gebunden=true;
 }
 // ---- Zeit: genau einmal je Bild
 void Schritt(Skelett r,float dt,bool geht){
  zeit+=dt;var o=r.pivot.position;float v=0;
  if(ortDa){var d=o-ortAlt;d.y=0;v=d.magnitude/dt;if(v>9)v=tempo;}
  ortAlt=o;ortDa=true;float skala=Max(.2f,r.pivot.lossyScale.y);
  Feder(ref tempo,ref tempoV,v,9,dt);float vor=schub;Feder(ref schub,ref schubV,v,18,dt);Gangzeit+=dt*Clamp(tempo/skala/1.18f,.35f,1.8f);Laufzeit+=dt*Clamp(tempo/skala/Laufschritt,.45f,1.65f);
  // Anlaufen lehnt kurz vor, Anhalten zurück. Dauert es länger, verdeckt es die Haltung am Hang (gangprobe).
  Feder(ref nick,ref nickV,Clamp((schub-vor)/dt*.9f,-4,4),12,dt);
  stand=MoveTowards(stand,geht?0:1,dt/(geht?.28f:.55f));
  Ruhezeit=ruheMitte+.45f*Rausch(.09f,1);
  // Gewicht: lange auf einem Bein, unregelmäßig wechseln, manchmal kurz mittig.
  if(stand>.5f&&(seiteRest-=dt)<=0){
   float w=Zufall();seiteZiel=w<.14f?Spanne(-.25f,.25f):-Sign(seiteZiel==0?1:seiteZiel)*Spanne(.72f,1);
   if(stuetze!=0&&Zufall()<Abs(stuetze)*.5f)seiteZiel=Sign(stuetze)*Spanne(.7f,1);
   if(rede>0)seiteZiel*=.6f; // im Gespräch ruhiger stehen
   seiteRest=w<.14f?Spanne(1,2.2f):Spanne(4.5f,12)*Lerp(1,1.25f,schwere-1);
  }
  Feder(ref seite,ref seiteV,stand>.3f?seiteZiel:0,3.3f/schwere,dt);
  // Jeder Atemzug hat eigene Länge und Tiefe, ab und zu ein Seufzer.
  atem+=dt/atemDauer;
  if(atem>=1){atem-=1;bool tief=Zufall()<.07f;atemDauer=(tief?5.6f:Spanne(3.3f,4.7f))*Lerp(.62f,1,stand)*(1-.45f*Max(Schwerarbeit,1.25f*atemlos));atemTiefe=(tief?1.7f:Spanne(.75f,1.15f))*(1+.5f*Max(Schwerarbeit,atemlos));}
  FlutSchritt(dt);BlickSchritt(r,dt);LidSchritt(dt);RedeSchritt(dt);GesangSchritt(dt);AusdruckSchritt(dt);
  if(rede==2&&(nickRest-=dt)<=0){nickZeit=0;nickRest=Spanne(2.6f,6.5f);}
  nickZeit+=dt;
 }
 void BlickSchritt(Skelett r,float dt){
  float g=0,n=0;bool hat=false;
  var wer=gefahr.HasValue&&angst>.02f?gefahr:partner;bool bang=gefahr.HasValue;
  if(wer.HasValue){
   var p=r.pivot.InverseTransformPoint(wer.Value)-(r.stelle[r.kopf]+Vector3.up*(r.hoehe+.07f));g=Atan2(p.x,p.z)*Rad2Deg;n=-Asin(Clamp(p.normalized.y,-1,1))*Rad2Deg;hat=bang||Abs(g)<80&&p.sqrMagnitude<64;if(bang)g=Clamp(g,-98,98);
  }
  if((blickRest-=dt)<=0){
   float altG=zielG,altN=zielN;
   float bleibt=rede==2?.86f:rede==1?.66f:.42f;
   if(bang)bleibt=fliehen>.4f?(aufPartner?0:.75f):.93f; // auf der Flucht nur kurze Blicke zurück
   if(hat&&Zufall()<bleibt){aufPartner=true;zielG=Spanne(-1.6f,1.6f);zielN=Spanne(-1.2f,1.8f);blickRest=bang&&fliehen>.4f?Spanne(.6f,1.05f):rede>0?Spanne(.7f,2.6f):Spanne(1,3);}
   else if(bang){aufPartner=false;zielG=Spanne(-9,9);zielN=Spanne(3,9);blickRest=Spanne(.9f,1.9f);}
   else{
    aufPartner=false;float weit=stand>.5f?1:.45f;zielG=(Zufall()<.5f?-1:1)*Spanne(5,hat?22:34)*weit+(hat?g:0);zielN=Spanne(-7,hat&&rede==1?9:7);
    blickRest=hat?Spanne(.5f,1.5f):Spanne(.9f,4.2f);
   }
   wartRest=schreckZeit<.3f?.05f:.13f;
   if(Abs(zielG-altG)+Abs(zielN-altN)>13)Lider.Blicksprung(); // großer Blicksprung nimmt oft einen Lidschlag mit
  }
  float zg=zielG+(aufPartner?g:0),zn=zielN+(aufPartner?n:0);
  if((wartRest-=dt)<=0){wartG=zg;wartN=zn;}          // der Kopf reagiert später als die Augen
  float flink=1+1.1f*angst;Feder(ref kopfG,ref kopfGV,Clamp(wartG*.74f,-68,68),6.2f*flink,dt);Feder(ref kopfN,ref kopfNV,Clamp(wartN*.62f,-18,20),5.4f*flink,dt);
  Feder(ref rumpfG,ref rumpfGV,Clamp(wartG*(.24f+.14f*angst),-32,32),2.5f*flink,dt);
  Feder(ref neig,ref neigV,(rede==2?3.6f*Sign(Rausch(.05f,9)+.2f):0)+1.7f*Rausch(.17f,2),2.4f,dt);
  sollG=zg;sollN=zn;
 }
 bool aufPartner;float sollG,sollN;
 void LidSchritt(float dt){
  Lider.Tick(dt,Max(angst,.6f*Clamp01(schreck)),Max(Max(konzentration,Muehe),Schwerarbeit));Schluss=Lider.Links;SchlussR=Lider.Rechts;
 }
 // Silben mit wechselnder Öffnung, Form und Dauer, dazwischen Atempausen.
 void RedeSchritt(float dt){
  float offen=0,breit=0,rund=0,zu=0;bool spricht=false;
  if(rede==1||rede==3){bool laut=rede==3;
   if(phrase>0){
    phrase-=dt;silbeZeit+=dt;spricht=true;
    if(silbeZeit>=silbeDauer){
     silbeZeit-=silbeDauer;silbeNr++;silbeDauer=laut?Spanne(.26f,.46f):Spanne(.13f,.25f);betont=silbeNr%3==0?Spanne(.6f,1):Spanne(0,.25f);
     silbeOffen=laut?Spanne(.85f,1.1f):Spanne(.22f,.58f)+.36f*betont;float w=Zufall();silbeRund=w<.3f?Spanne(.5f,1):0;silbeBreit=w>.62f?Spanne(.4f,1):0;lippenZu=Zufall()<.3f;
     if(betont>.55f){schlagV+=30*betont;if(!laut&&mitGeste>0)NeueGeste();}
    }
    float p=silbeZeit/silbeDauer,h=Sin(PI*p);offen=silbeOffen*Pow(Max(0,h),.8f)+.05f;breit=silbeBreit*h;rund=silbeRund*h;zu=lippenZu?1-Weich(p/.28f):0;
    if(phrase<=0){pause=Spanne(.35f,1);mitGeste=0;}
   }else if((pause-=dt)<=0){phrase=laut?Spanne(.7f,1.3f):Spanne(1.1f,3.1f);silbeZeit=0;mitGeste=laut?0:Zufall()<.85f?Spanne(.75f,1.15f):0;if(!laut)NeueGeste();}
  }
  float k=1-Exp(-dt*26);Kiefer=Lerp(Kiefer,offen*(1-zu),k);Breit=Lerp(Breit,breit,k);Rund=Lerp(Rund,rund,k);Lippenschluss=Lerp(Lippenschluss,zu,k);
  if(rede!=1&&rede!=3){mitGeste=0;phrase=0;}           // mitten im Satz verstummt: die Hand sinkt wieder
  Feder(ref geste,ref gesteV,mitGeste,4.6f,dt);Feder(ref schlag,ref schlagV,0,11,dt);GesteSchritt(dt);
  // Brauen und Mundwinkel wandern langsam, Betonungen heben die Brauen mit.
  float w2=1-Exp(-dt*5);
  // Ruhe: glatte Stirn. Freundlich: Mund und Wangen. Angst: Brauen hoch und zusammen, Augen weit, Mund offen.
  float bangt=Clamp01(angst*.75f+.5f*Clamp01(schreck));if(angst>.02f)w2=1-Exp(-dt*(5+13*angst));
  Brauen=Lerp(Brauen,Clamp01(Lerp(.04f+.12f*Rausch(.23f,3)+(spricht?.42f*betont:0)+(rede==2?.10f:0),.92f,bangt)),w2);
  Sorge=Lerp(Sorge,Clamp01(Lerp(.10f*Rausch(.13f,4),.75f,bangt)),w2);
  Laecheln=Lerp(Laecheln,Clamp01(Lerp(freundlich+.22f*Rausch(.11f,5)+(rede>0?.20f:0),0,bangt)),w2*(angst>.02f?1:.6f));
  Eng=Lerp(Eng,Clamp01(Lerp(.06f+.16f*Rausch(.19f,6)+.3f*Laecheln,0,bangt)),w2);Bang=Lerp(Bang,bangt,w2);
 }
 public float Lippenschluss,Bang;
 public float Muehe,Stoss,ZielX,ZielY,Zielblick; // Kampf: Anstrengung, Atemstoß im Treffer, Blick aufs Ziel (Atelier/Hammerkampf.cs)
 internal float Atem{get{float p=atem;return atemTiefe*(p<.42f?Weich(p/.42f):1-Weich((p-.42f)/.58f));}}
 // ---- Pose: nach dem Abtasten der Grundpose, vor der Bodenstützung
 public static long Ticks,Aufrufe;public static bool Pause; // Messung in der Menschenprobe
 public void Nach(Skelett r,string key,float dt){
  if(!Ablauf.Test){Pose(r,key,dt);return;}
  if(Pause)return;long a=System.Diagnostics.Stopwatch.GetTimestamp();Pose(r,key,dt);Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-a;Aufrufe++;
 }
 void Pose(Skelett r,string key,float dt){
  bool geht=key=="gehen"||key=="laufen",ruhig=geht||key=="ruhe";
  if(!gebunden)Binde(r);
  float fern=Kamera?(Kamera.transform.position-r.pivot.position).magnitude*Tan(Kamera.fieldOfView*.5f*Deg2Rad)*1.732f:0;Stufe=fern<Nah?0:fern<Mittel||selbst?1:2;
  if(dt>0&&dt<.25f){anteil=MoveTowards(anteil,ruhig&&Stufe<2?1:0,dt/(ruhig?.6f:.16f));Schritt(r,dt,geht);}
  else if(dt>=.25f){anteil=ruhig&&Stufe<2?1:0;stand=geht?0:1;ortDa=false;kopfGV=kopfNV=rumpfGV=seiteV=nickV=0;}
  augDt=Clamp(dt,0,1);
  float w=Weich(anteil);if(w<=.001f)return;
  float st=w*Weich(stand);
  if(geht||stand<.999f)Gang(r,w*(1-Weich(stand)));
  if(geht)tempoNeigung=dt>=.25f?(key=="laufen"?1:0):MoveTowards(tempoNeigung,key=="laufen"?1:0,dt*3);
  if(geht||stand<.999f)Vorlage(r,w*(1-Weich(stand)));
  if(st>.001f)Stand(r,st);
  if(geht||stand<.999f)Waten(r,w*(1-Weich(stand)));else zDa=false;Treppe(r,dt);
  Rumpf(r,w,st);GesangRumpf(r,w);SchreckRumpf(r,w);FluchtRumpf(r,w);if(geht||stand<.999f)Aufrecht(r,w*(1-Weich(stand)));
  if(Stufe==0){if(linksFrei)Finger(r,0,w);if(rechtsFrei)Finger(r,1,w);}
  if(selbst){Geste(r,0);Geste(r,1);Flutarme(r);}
  Kopf(r,w);
  if(Stufe==0&&r.haut)Gesicht(r,w);
 }
 // Bei Dorfleuten nach ihrer eigenen Armhaltung rufen.
 public void Flutarme(Skelett r){float w=Weich(anteil);if(w<.01f||Stufe>1)return;Ruhearm(r,w);WatArme(r,w*(1-Weich(stand)*.4f));SchreckArme(r,w);FluchtArme(r,w);Stabarm(r,w);Gischtarm(r,w);}
 // Der aufgenommene Gang läuft mit tiefem Becken und gebeugten Knien. Das Becken steigt, soweit beide Füße an ihrem Platz bleiben.
 void Gang(Skelett r,float w){
  if(w<=.001f)return;Vector3 fl=r.stelle[footL],fr=r.stelle[footR];var ql=r.drehung[footL];var qr=r.drehung[footR];Vector3 kl=r.stelle[calfL],kr=r.stelle[calfR];
  float Platz(int a,int b,int c,Vector3 fuss){float l=((r.stelle[b]-r.stelle[a]).magnitude+(r.stelle[c]-r.stelle[b]).magnitude)*.988f;var h=r.stelle[a];return fuss.y+Sqrt(Max(.01f,l*l-(h.x-fuss.x)*(h.x-fuss.x)-(h.z-fuss.z)*(h.z-fuss.z)))-h.y;}
  float hoch=Clamp(Min(Platz(thighL,calfL,footL,fl),Platz(thighR,calfR,footR,fr)),0,.06f)*.85f*w;if(hoch<.0005f)return;
  for(int j=0;j<r.stelle.Length;j++)r.stelle[j].y+=hoch;
  r.Kette(thighL,calfL,footL,fl,kl+Vector3.forward*.1f,1);r.Kette(thighR,calfR,footR,fr,kr+Vector3.forward*.1f,1);
  r.DreheUm(footL,ql*Quaternion.Inverse(r.drehung[footL]));r.DreheUm(footR,qr*Quaternion.Inverse(r.drehung[footR]));
 }
 // Der Oberkörper der Aufnahme nickt beim Laufen stark und überdeckt so Hang und Müdigkeit.
 // Hier bleibt ein Drittel davon, die Neigung aus dem Gelände (oberkoerperNick) gilt voll.
 float tempoNeigung;
 void Vorlage(Skelett r,float w){
  if(w<=.001f)return;var v=r.stelle[r.kopf]-r.stelle[r.becken];float ist=Atan2(v.z,v.y)*Rad2Deg;
  float soll=Lerp(2.5f,5.5f,tempoNeigung)+1.5f*fliehen*tempoNeigung+r.oberkoerperNick;
  r.DreheUm(s1,Quaternion.Euler(Clamp(soll-ist,-16,16)*.68f*w,0,0));
 }
 // Alle Neigungen zusammen (Aufnahme, Flucht, Schreck, Wasser) bleiben unter einer Grenze, sonst läuft die Figur mit rundem Rücken. Der Hang gilt weiter voll.
 void Aufrecht(Skelett r,float w){
  if(w<=.003f)return;var v=r.stelle[neck]-r.stelle[r.becken];float ist=Atan2(v.z,v.y)*Rad2Deg,grenze=Lerp(7,10,tempoNeigung)+4*Weich(tiefe/.6f)+Max(0,r.oberkoerperNick);
  float zuviel=ist-grenze;zuviel=zuviel<=-2?0:zuviel<2?(zuviel+2)*(zuviel+2)/8:zuviel;if(zuviel<.01f)return;zuviel=Min(zuviel,24)*w;
  r.DreheUm(s1,Quaternion.Euler(-.25f*zuviel,0,0));r.DreheUm(s2,Quaternion.Euler(-.70f*zuviel,0,0));r.DreheUm(s3,Quaternion.Euler(-.40f*zuviel,0,0));
 }
 void Stand(Skelett r,float w){
  Vector3 fl=r.stelle[footL],fr=r.stelle[footR];var ql=r.drehung[footL];var qr=r.drehung[footR];
  Vector3 kl=r.stelle[calfL],kr=r.stelle[calfR];float s=seite;
  // Das freie Bein steht lockerer: ein Stück vor und ausgestellt. Es wird umgesetzt, bevor es wieder trägt.
  float al=Weich((s-.12f)/.6f),ar=Weich((-s-.12f)/.6f);
  // Frauen stehen in Ruhe schmal: Knöchel rund 11 cm auseinander, ein Standbein, die Hüfte darüber hinausgeschoben, das freie Knie locker vorn.
  // Hüftbreit (19 cm) sah immer noch breitbeinig aus und spreizte die Hose (O126).
  bool schmal=(selbst||rock)&&Schmalstand,ferse=schmal&&!rock; // ferse: das freie Bein ruht auf dem Ballen
  void Setze(ref Vector3 f,ref Quaternion q,float a,float z){f+=new Vector3(schmal?0:z*.03f,.13f*a*(1-a)+(ferse?.024f*a:0),(ferse?.075f:.095f)*a*(rock?.42f:1))*w;q=Quaternion.Euler((16f*a*(1-a)+(ferse?11*a:0))*w,z*19*a*(rock||schmal?.6f:1)*w,0)*q;} // langes Kleid: kürzer, sonst sticht das Schienbein durch die Schürze
  float ruht=1-Clamp01(zurueck);Setze(ref fl,ref ql,al*ruht,-1);Setze(ref fr,ref qr,ar*ruht,1);fl+=Ausweichen(0)*w;fr+=Ausweichen(1)*w;
  // Männer locker hüftbreit, 16 bis 22 cm, jeder etwas anders.
  if(Schmalstand){float zuviel=Max(0,fr.x-fl.x-Standbreite)*ruht*w*.5f;fl.x+=zuviel;fr.x-=zuviel;}
  float wog=.0045f*Rausch(.31f,10)+.0022f*Rausch(.9f,11);
  // Das Becken steht über dem tragenden Fuß, die freie Hüfte sinkt und kommt vor.
  float mitte=(fl.x+fr.x)*.5f,weite=Abs(fr.x-fl.x)*.5f;
  float ziel=mitte+s*ruht*(Min(weite*.92f,.098f)+(ferse?.022f:0))+wog;
  // Die Aufnahme steht mit dem Gesäß weit hinter den Füßen und gebeugten Knien. Im ruhigen Stand gehört die Hüfte knapp vor den tragenden Knöchel.
  float halt=Lerp((fl.z+fr.z)*.5f,s>0?fr.z:fl.z,Abs(s)),huefte=(r.stelle[thighL].z+r.stelle[thighR].z)*.5f,vor=Clamp(halt+HuefteVor-huefte,-.05f,.16f)*ruht;
  var weg=new Vector3((ziel-r.stelle[r.becken].x)*w,0,(vor+.006f*Rausch(.27f,12)-.004f*Abs(s))*w)+SchreckBecken*w;
  for(int j=0;j<r.stelle.Length;j++)r.stelle[j]+=weg;
  r.DreheUm(r.becken,Quaternion.Euler(0,(5.5f*s*ruht+1.2f*Rausch(.21f,13))*w,(ferse?12:9.2f)*s*ruht*w));
  // Nur so weit senken, dass beide Beine reichen: das tragende Knie bleibt fast gestreckt.
  float tief=-.05f*ruht*(1-Clamp01(schreck));               // darf auch steigen: vorher standen beide Knie gebeugt
  void Reiche(int a,int b,int c,Vector3 fuss,float streck){float l=((r.stelle[b]-r.stelle[a]).magnitude+(r.stelle[c]-r.stelle[b]).magnitude)*streck;var h=r.stelle[a];float q=l*l-(h.x-fuss.x)*(h.x-fuss.x)-(h.z-fuss.z)*(h.z-fuss.z);tief=Max(tief,h.y-fuss.y-Sqrt(Max(.01f,q)));}
  Reiche(thighL,calfL,footL,fl,s<0?.9975f:.9985f);Reiche(thighR,calfR,footR,fr,s>0?.9975f:.9985f);
  for(int j=0;j<r.stelle.Length;j++)r.stelle[j].y-=tief*w;
  // Schmal: die Knie folgen der neuen Linie von Hüfte zu Fuß, nicht der breiten Aufnahme (sonst O-Beine). Das freie Knie zeigt zum Standbein.
  float knieAus=schmal?-1:.35f;if(Schmalstand){Vector3 Knie(int h,Vector3 fuss,float ein)=>(r.stelle[h]+fuss)*.5f+new Vector3(ein,0,.32f);kl=Vector3.Lerp(kl,Knie(thighL,fl,(schmal?.02f:-.02f)-knieAus*.09f*Max(0,s)),w);kr=Vector3.Lerp(kr,Knie(thighR,fr,(schmal?-.02f:.02f)+knieAus*.09f*Max(0,-s)),w);}
  float frei=.075f*w,innen=Schmalstand?0:.4f;
  r.Kette(thighL,calfL,footL,fl,kl+new Vector3(-frei*innen*Max(0,s),0,.12f+frei*Max(0,s)),1);
  r.Kette(thighR,calfR,footR,fr,kr+new Vector3(frei*innen*Max(0,-s),0,.12f+frei*Max(0,-s)),1);
  r.DreheUm(footL,ql*Quaternion.Inverse(r.drehung[footL]));r.DreheUm(footR,qr*Quaternion.Inverse(r.drehung[footR]));
  // Aufrecht über dem Becken, nur eine Spur nach vorn. Die Neigung am Hang bleibt.
  var auf=r.stelle[r.kopf]-r.stelle[r.becken];float neigt=Atan2(auf.z,auf.y)*Rad2Deg;
  r.DreheUm(s1,Quaternion.Euler(Clamp(1.5f+r.oberkoerperNick-neigt,-10,6)*.7f*w*ruht*(1-Clamp01(schreck)),0,0));
 }
 static readonly bool Schmalstand=!Ablauf.Flag("--breitstand"); // Prüfschalter zum Vergleich
 internal float Standbreite=>rock?.12f:selbst?.11f:Lerp(.16f,.22f,Repeat(n0*.6180f,1)); // seitlicher Abstand der Knöchel in Ruhe
 const float HuefteVor=.022f;
 void Rumpf(Skelett r,float w,float st){
  float s=seite*st*(1-Clamp01(zurueck)),b=(Atem-.45f)*(1+.8f*angst)*w,g=rumpfG*w,n=nick*w;
  // Schultern gegen das Becken: die Seite über dem tragenden Bein sinkt, die Wirbelsäule schwingt als Bogen.
  r.DreheUm(s1,Quaternion.Euler(n*.5f+.35f*b,-2.6f*s+g*.25f,-5.0f*s));
  r.DreheUm(s2,Quaternion.Euler(n*.3f-.5f*b,-3.2f*s+g*.35f,-5.4f*s));
  r.DreheUm(s3,Quaternion.Euler(n*.2f-1.15f*b,-3.8f*s+g*.4f+1.6f*Rausch(.24f,14)*st,-6.2f*s+.7f*Rausch(.2f,15)*st));
  float heb=1.9f*b-schulter*w;
  // Gesenkte Schultern dürfen die Arme nicht in den Körper drücken.
  void Lot(int o,float z){r.DreheUm(o,Quaternion.Euler(0,0,z*schulter*w));}
  r.DreheUm(clavL,Quaternion.Euler(0,0,-heb-.9f*Rausch(.13f,16)*st));r.DreheUm(clavR,Quaternion.Euler(0,0,heb+.9f*Rausch(.12f,17)*st));Lot(oaL,-1);Lot(oaR,1);
  // Arme hängen lose: sie bleiben hinter der Verlagerung zurück und stehen nie ganz still.
  if(st>0){
   float zug=-seiteV*2.6f*st;
   if(linksFrei){r.DreheUm(oaL,Quaternion.Euler(1.6f*Rausch(.33f,18)*st+1.2f*b,0,zug-s*1.6f-2.5f*st));r.DreheUm(uaL,Quaternion.Euler(-(9+4*Rausch(.19f,19))*st,0,zug*.5f+1.5f*st));}
   if(rechtsFrei){r.DreheUm(oaR,Quaternion.Euler(1.6f*Rausch(.29f,20)*st+1.2f*b,0,zug-s*1.6f+2.5f*st));r.DreheUm(uaR,Quaternion.Euler(-(7+4*Rausch(.17f,21))*st,0,zug*.5f-1.5f*st));}
  }
 }
 void Kopf(Skelett r,float w){
  // Der Kopf hält sein eigenes Ziel im Raum, egal was Hüfte und Rumpf darunter tun.
  var vor=r.drehung[r.kopf]*Vector3.forward;var oben=r.drehung[r.kopf]*Vector3.up;
  float istG=Atan2(vor.x,vor.z)*Rad2Deg,istN=-Asin(Clamp(vor.y,-1,1))*Rad2Deg;
  float nicken=rede==2&&nickZeit<1.05f?3.4f*Sin(PI*nickZeit/1.05f)*Max(0,Sin(2*PI*1.9f*nickZeit)):0;
  float zg=kopfG+r.kopfVorlauf+1.1f*Rausch(.42f,22),zn=2.2f-kinn+kopfN+nicken+.9f*Rausch(.5f,23)+schlag*1.6f+.4f*nick+AusdruckNick+GesangNick;
  var ziel=Quaternion.Euler(zn+3*schreck,zg,neig-2.2f*seite*stand+GesangNeig);var ist=Quaternion.LookRotation(vor,oben);
  var d=ziel*Quaternion.Inverse(ist);
  r.DreheUm(neck,Quaternion.Slerp(Quaternion.identity,d,.42f*w));
  vor=r.drehung[r.kopf]*Vector3.forward;oben=r.drehung[r.kopf]*Vector3.up;d=ziel*Quaternion.Inverse(Quaternion.LookRotation(vor,oben));
  r.DreheUm(r.kopf,Quaternion.Slerp(Quaternion.identity,d,w));
  vor=r.drehung[r.kopf]*Vector3.forward;istG=Atan2(vor.x,vor.z)*Rad2Deg;istN=-Asin(Clamp(vor.y,-1,1))*Rad2Deg;
  // Augen laufen voraus und halten danach gegen die Kopfdrehung.
  float t=1-Exp(-augDt*42);
  augeG=Lerp(augeG,Clamp(sollG-istG,-24,24),t);augeN=Lerp(augeN,Clamp(sollN-istN+2,-13,15),t);
  BlickX=augeG+.35f*Rausch(2.3f,24);BlickY=-augeN+.25f*Rausch(2.1f,25);
 }
 float augDt=1/30f;
 internal float Takt=>augDt;internal float Uhr=>zeit;
 void Finger(Skelett r,int hand,float w){
  int h=hand==0?haL:haR;var q=r.mass.nr;int m=fing[hand*12+3],a=fing[hand*12],p=fing[hand*12+9];
  var lang=(r.stelle[m]-r.stelle[h]).normalized;var quer=r.stelle[a]-r.stelle[p];var innen=Vector3.Cross(lang,quer).normalized*(hand==0?-1:1);var achse=Vector3.Cross(lang,innen).normalized;
  for(int i=0;i<12;i++){int k=i%3;float ruehr=1+.22f*Rausch(.16f,30+hand*4+i/3);r.DreheUm(fing[hand*12+i],Quaternion.AngleAxis(fingW[hand*12+i]*ruehr*Lerp(1.55f,-.35f,Clamp01(schreck))*w,achse));}
 }
 // Freie Hand begleitet die Rede: vier Grundformen, bei jeder Betonung eine neue Stelle im Raum.
 // Beim Dorfbewohner erst nach seiner Armhaltung rufen.
 Vector3 gestOrt=new Vector3(.24f,-.30f,.33f),gestV,gestZiel=new Vector3(.24f,-.30f,.33f);float gestRoll=70,gestRollV,gestRollZiel=70,zweite,zweiteV,zweiteZiel;
 void NeueGeste(){
  float a=Zufall();
  // seitlich, Höhe unter der Schulter, nach vorn; Handfläche in Grad um den Unterarm
  if(a<.34f){gestZiel=new Vector3(Spanne(.19f,.26f),Spanne(-.35f,-.29f),Spanne(.27f,.33f));gestRollZiel=Spanne(80,105);}      // offen hinhalten
  else if(a<.62f){gestZiel=new Vector3(Spanne(.09f,.15f),Spanne(-.30f,-.22f),Spanne(.28f,.34f));gestRollZiel=Spanne(15,40);} // betonen
  else if(a<.82f){gestZiel=new Vector3(Spanne(.27f,.33f),Spanne(-.29f,-.20f),Spanne(.22f,.29f));gestRollZiel=Spanne(45,75);} // ausholen, zeigen
  else{gestZiel=new Vector3(Spanne(.04f,.10f),Spanne(-.20f,-.14f),Spanne(.18f,.22f));gestRollZiel=Spanne(0,15);}              // an die Brust
  zweiteZiel=Zufall()<.45f?Spanne(.55f,.85f):0;
 }
 void GesteSchritt(float dt){
  Feder(ref gestOrt.x,ref gestV.x,gestZiel.x,8.5f,dt);Feder(ref gestOrt.y,ref gestV.y,gestZiel.y,8.5f,dt);Feder(ref gestOrt.z,ref gestV.z,gestZiel.z,7.5f,dt);
  Feder(ref gestRoll,ref gestRollV,gestRollZiel,7,dt);Feder(ref zweite,ref zweiteV,geste>.3f?zweiteZiel:0,5,dt);
 }
 public void Geste(Skelett r,int hand){
  float g=Clamp01(geste)*Weich(anteil)*stand*(hand==0?1:zweite)*(1-Clamp01(schreck*1.5f))*(1-ruf);if(g<.004f||Stufe>0)return;
  g=Weich(g);float z=hand==0?-1:1;int o=hand==0?oaL:oaR;var b=r.stelle[s3];float y=r.stelle[o].y,s=schlag;
  var q=Quaternion.Euler(0,rumpfG*.6f,0);
  var ziel=new Vector3(z*(gestOrt.x+.02f*Rausch(.9f,40)),gestOrt.y+.03f*Rausch(.8f,41)-.055f*s,gestOrt.z+.03f*s);if(hand==1)ziel+=new Vector3(.03f,-.05f,-.03f);
  Handziel(r,hand,new Vector3(b.x,y,b.z)+q*ziel,new Vector3(b.x,y,b.z)+q*new Vector3(z*.19f,-.40f,-.12f),g);
  Handlage(r,hand,gestRoll-40+10*Rausch(.6f,43),-6+16*s,g);
 }
 public float Gestik=>geste*stand;

 void Gesicht(Skelett r,float w){
  float alt=r.formen[7];Miene(r.formen,w);
  r.DreheUm(mand,Quaternion.AngleAxis((r.formen[7]-alt)*.114f*Rad2Deg,r.drehung[r.kopf]*Vector3.right));
  r.werte[3]=Lerp(r.werte[3],Clamp(-BlickX*.0002f,-.0052f,.0052f),w);r.werte[4]=Lerp(r.werte[4],Clamp(BlickY*.0002f,-.0032f,.0032f),w);
 }
 // Die zwanzig Gesichtskanäle der Frauenköpfe (Spielfiguren und Gäste).
 public void Miene(float[] f,float w){if(Kanalprobe>-2){for(int i=0;i<20;i++)f[i]=i==Kanalprobe?1:0;return;}
  float tief=Clamp01(-BlickY/16),hoch=Clamp01(BlickY/13);
  float lid=Clamp01(.05f+.3f*tief-.07f*hoch+.10f*Eng+.16f*Muehe+.34f*Lidschwere-.2f*Bang);lid-=.30f*Bang;float l=Lerp(lid,1,Schluss),rr=Lerp(lid+.015f,1,SchlussR);
  float asym=.86f+.2f*Rausch(.07f,50);
  void Setze(int i,float v,float a=1)=>f[i]=Lerp(f[i],v,w*a);
  Setze(0,l);Setze(6,rr);
  // Das Netz hat in Nulllage hängende Mundwinkel und innen hochgezogene Brauen, es wirkt besorgt. Die Ruhe gleicht das aus.
  float ruhe=1-Bang;Setze(1,.12f*ruhe+.72f*Laecheln+.2f*Breit);Setze(12,.12f*ruhe+(.72f*Laecheln+.2f*Breit)*asym);Setze(2,.05f*ruhe+.85f*Laecheln);Setze(11,.05f*ruhe+.80f*Laecheln);
  Setze(3,.12f+.74f*Clamp01(Atem*.8f));Setze(4,.95f*Brauen+.45f*Bang);Setze(5,.75f*Bang);Setze(8,.32f*ruhe+.35f*Sorge*ruhe);
  float spricht=Clamp01(Kiefer*4+Breit+Rund+Lippenschluss);
  Setze(7,.74f*Kiefer+.03f*Atem*Bang+.42f*Bang*(1-Kiefer));Setze(14,.55f*Bang,Bang*(1-spricht));Setze(13,Lerp(.55f*ruhe,Lippenschluss*.8f,spricht));Setze(14,.6f*Breit,spricht);if(Muehe>.001f){Setze(7,.30f*Stoss,Muehe);Setze(13,.9f*(1-Stoss),Muehe);Setze(14,.55f*Muehe,Muehe);Setze(4,0,Muehe);Setze(8,.75f*Muehe,Muehe);}Setze(15,.75f*Rund,spricht);
  f[18]=f[0]*f[2];f[19]=f[6]*f[11];
 }
}
}
