using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Nur der vorhandene Berufsdarsteller der Schmiedewacht. Der Bewegungsplan,
// die Wegsuche und der Zeitgeber für die acht Schläge bleiben beim Original.
public sealed partial class Schmiedewacht {
 const float Stielmass=.43f,Bahnmitte=.082f,Bahndicke=.014f;
 bool werkAktiv;
 Vector3 werkFuss;
 int rumpf,nacken;
 Schmiedin schnitt;
 struct Bein {
  public int oberschenkel,knie,fuss;
  public float seite;
 }
 Bein beinL,beinR;
 Bein BeinLesen(string seite,float x){
  var nr=sk.mass.nr;
  return new Bein{oberschenkel=nr["thigh"+seite],knie=nr["calf"+seite],fuss=nr["foot"+seite],seite=x};
 }
 void WerkhaltungAnlegen(){
  rumpf=sk.mass.nr["spine_01"];nacken=sk.mass.nr["neck_01"];
  beinL=BeinLesen("_l",-1);beinR=BeinLesen("_r",1);
  // Ausschließlich die zweite Instanz aus SchmiedAufbau erhält diesen Schnitt.
  schmied.kopf.Persoenlich(Dorfpersonen.Von(SchmiedPerson.Id));schnitt=new Schmiedin(schmied.kopf);
  hof.Werkhaltung=Schmiedepose;
 }
 void WerkhaltungPause(){werkAktiv=false;}
 void Schmiedepose(){
  // Auch auf dem Heimweg weder Leuchtpunkt noch Lampengeometrie.
  hof.Laterne.localScale=Vector3.one*.0001f;
  hof.mat.SetVector("_Laterne",new Vector4(0,-500,0,0));
  if(!werkAktiv){schnitt?.Tick(0,0,schAnteil);return;}
  Arme(zustand,zeitImZustand,werkFuss);
 }
 static Quaternion Hammerhand(Vector3 haftLokal){
  var stange=Lampenhand*(Fassung*Achse);
  var zumStiel=Quaternion.FromToRotation(stange,Vector3.Dot(haftLokal,stange)>=0?haftLokal:-haftLokal);
  return zumStiel*Lampenhand*Fassung;
 }
 void Arbeitshaltung(float anteil,float hub,Vector3 griffUnten,Vector3 haftUnten){
  // Fester Fußstand, die Schulter nähert sich der Arbeit aus dem Rumpf.
  // Das Gesicht wird anschließend vom normalen Gastkopf mitgeführt.
  sk.DreheUm(rumpf,Quaternion.Euler((39f-7f*hub)*anteil,0,0));
  sk.DreheUm(nacken,Quaternion.Euler((5f-3f*hub)*anteil,0,0));
  // Mit dem echten Arm und dem tatsächlich gefundenen Standplatz rechnen.
  // Zu große Abstände verbleiben als Reichweitengrenze, kein Strecken der Knochen.
  var h=hof.figur.InverseTransformDirection(haftUnten).normalized;
  var ziel=Lokal(griffUnten)-Hammerhand(h)*Hofstaat.Punkt;
  var a=sk.stelle[oberR];var b=sk.stelle[unterR];var c=sk.stelle[handR];
  float laenge=Vector3.Distance(a,b)+Vector3.Distance(b,c)-.012f;
  float vor=.091f*anteil;
  var d=a+Vector3.forward*vor-ziel;
  float tief=d.y-Sqrt(Max(.01f,laenge*laenge-d.x*d.x-d.z*d.z));
  float kniebeuge=Clamp(tief,.026f,.27f)*anteil*(1f-.23f*hub);
  var versatz=new Vector3(0,-kniebeuge,vor);
  for(int i=1;i<sk.stelle.Length;i++)sk.stelle[i]+=versatz;
  Stand(beinL,versatz);Stand(beinR,versatz);
 }
 void Stand(Bein bein,Vector3 versatz){
  int i=bein.fuss;
  var p=sk.stelle[i]-versatz;var q=sk.drehung[i];
  var pol=sk.stelle[bein.knie]+new Vector3(bein.seite*.21f,0,.42f);
  sk.Kette(bein.oberschenkel,bein.knie,i,p,pol,1);
  sk.DreheUm(i,q*Quaternion.Inverse(sk.drehung[i]));
 }
 void WerkhaltungAblegen(){
  if(hof!=null)hof.Werkhaltung=null;
  schnitt?.Dispose();schnitt=null;
 }
}
}
