using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Z82: Die Spielfigur sitzt auf der Ruderbank, stützt beide Füße ab und führt beide Riemen.
// Läuft als letzte Haltung vor Stoff, Bändern und Haar, damit die Kleidung den Sitz mitrechnet.
internal sealed class Rudersitz {
 readonly Skelett r;readonly Arm[] arme=new Arm[2];readonly int ruecken,brust,hals;
 // Prüfwerte in Metern: Becken über Bank, größter Abstand Hand zu Griff, Fuß zu Fußbrett
 public float SitzFehler{get;private set;}public float HandFehler{get;private set;}public float FussFehler{get;private set;}
 const float Vorne=.02f,Gesaess=.112f;
 sealed class Arm{
  public int schulter,ober,unter,hand,drall,bein,knie,fuss,ballen;public int[] finger;public Vector3[] ort;public Quaternion[] winkel;public Vector3 griff;public Quaternion fassung;
 }
 Vector3[] sitzOrt;Quaternion[] sitzDreh;
 public Rudersitz(Skelett rig){
  r=rig;ruecken=r.mass.nr["spine_01"];hals=r.mass.nr["neck_01"];brust=r.mass.nr["spine_03"];arme[0]=Seite(1);arme[1]=Seite(-1);
 }
 Arm Seite(int s){
  string e=s>0?"_r":"_l";int Id(string n)=>r.mass.nr.TryGetValue(n+e,out int i)?i:-1;
  var a=new Arm{schulter=Id("clavicle"),ober=Id("upperarm"),unter=Id("lowerarm"),hand=Id("hand"),drall=Id("fore_twist"),bein=Id("thigh"),knie=Id("calf"),fuss=Id("foot"),ballen=Id("ball")};
  // Der aufgezeichnete Stabgriff ist rechts; links gespiegelt, relativ zum Elternknochen.
  var liste=new List<int>();
  foreach(int i in r.mass.folge){int p=r.mass.parent[i];while(p>=0&&p!=a.hand)p=r.mass.parent[p];if(p==a.hand)liste.Add(i);}
  a.finger=liste.ToArray();a.ort=new Vector3[liste.Count];a.winkel=new Quaternion[liste.Count];
  var clip=r.Clip("stab");
  for(int j=0;j<a.finger.Length;j++){
   var name=r.mass.names[a.finger[j]];int i=r.mass.nr[name.Substring(0,name.Length-2)+"_r"],n=clip.offset+7*i;
   var p=Daten.V(r.mass.daten,n);var q=Daten.Q(r.mass.daten,n+3);a.ort[j]=new Vector3(s*p.x,p.y,p.z);a.winkel[j]=new Quaternion(q.x,s*q.y,s*q.z,q.w);
  }
  var achse=new Vector3(-s*.36015f,.37583f,1f).normalized;a.griff=Hofstaat.Punkt;a.griff.x*=s;
  var auf=-Vector3.ProjectOnPlane(a.griff,achse).normalized;a.fassung=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(achse,auf),auf));
  return a;
 }
 public void Setze(Transform ort,FischerbootDarstellung boot,float zeit){
  float mass=ort.lossyScale.y,k=boot.Schlaganteil,phase=boot.Schlagphase,netz=SmoothStep(0,1,boot.Netzanteil);
  Vector3 Lokal(Vector3 welt)=>ort.InverseTransformPoint(welt)-Vector3.up*r.hoehe;
  // Fußstellung des aufrechten Standes behalten: Absatz und Sohle liegen auf dem Fußbrett wie am Boden.
  var stand0=r.drehung[arme[0].fuss];var stand1=r.drehung[arme[1].fuss];float knoechel=(r.stelle[arme[0].fuss].y+r.stelle[arme[1].fuss].y)*.5f+r.hoehe-Auftritt.Grund;
  var bank=boot.Ruderbank;var sitz=bank.TransformPoint(Vector3.up*.5f)+bank.forward*Vorne+bank.up*(Gesaess*mass);
  ort.position+=sitz-ort.TransformPoint(r.stelle[r.becken]+Vector3.up*r.hoehe);
  // Vorholen aus der Hüfte, Zug mit nachfolgender Armbeugung; am Netz dreht der Rumpf zur Bordwand.
  float vor=11f-18f*k*Sin(phase+.13f)+.5f*(1-k)*Sin(1.7f*zeit)+boot.Netzneigung,dreh=boot.Netzdrehung;
  FussFehler=HandFehler=0;
  // Verstellbares Fußbrett: Es rückt so weit zur Bank, dass beide Beine es leicht gebeugt erreichen.
  var spant=boot.FussSpant;spant.localPosition=boot.FussSpantRuhe;var laengs=ort.InverseTransformDirection(spant.forward);float rueck=0;
  Vector3 Fussziel(int s)=>Lokal(spant.TransformPoint(Vector3.up*.5f)+spant.right*(s*.165f)+spant.up*(knoechel*mass)+spant.forward*.03f);
  for(int i=0;i<2;i++){
   var a=arme[i];float reich=.965f*((r.stelle[a.knie]-r.stelle[a.bein]).magnitude+(r.stelle[a.fuss]-r.stelle[a.knie]).magnitude);
   var d=Fussziel(i==0?1:-1)-r.stelle[a.bein];if(d.sqrMagnitude<=reich*reich)continue;
   // Schnitt der Schiene mit der Reichweite: |d - x·laengs| = reich
   float m=Vector3.Dot(d,laengs),w=m*m-d.sqrMagnitude+reich*reich;rueck=Max(rueck,w<0?m:m-Sqrt(w));
  }
  if(rueck>0)spant.position-=spant.forward*(rueck*mass);
  for(int i=0;i<2;i++){
   int s=i==0?1:-1;var a=arme[i];var ziel=Fussziel(s);
   r.Kette(a.bein,a.knie,a.fuss,ziel,r.stelle[a.bein]+new Vector3(s*.05f,1f,.3f),1f);
   r.DreheUm(a.fuss,(i==0?stand0:stand1)*Quaternion.Inverse(r.drehung[a.fuss]));
   FussFehler=Max(FussFehler,(r.stelle[a.fuss]-ziel).magnitude*mass);
  }
  if(sitzOrt==null){sitzOrt=new Vector3[r.stelle.Length];sitzDreh=new Quaternion[r.stelle.Length];}
  System.Array.Copy(r.stelle,sitzOrt,sitzOrt.Length);System.Array.Copy(r.drehung,sitzDreh,sitzDreh.Length);
  // Reicht der Arm nicht bis zum Griff, geht der Rumpf mit: gerade so weit, wie es nötig ist.
  void Oben(float mehr){
   System.Array.Copy(sitzOrt,r.stelle,sitzOrt.Length);System.Array.Copy(sitzDreh,r.drehung,sitzDreh.Length);HandFehler=0;
   float v=vor+mehr*Lerp(26,20,netz),g=dreh+mehr*24*netz;
   r.DreheUm(ruecken,Quaternion.Euler(v*.62f,g*.5f,0));r.DreheUm(brust,Quaternion.Euler(v*.38f,g*.5f,0));
   r.DreheUm(hals,Quaternion.Euler(-.72f*v+3f,3.5f*Sin(.86f*zeit)*(1-netz)+g*.35f,0));
   for(int i=0;i<2;i++)Hand(ort,arme[i],i==0?1:-1,boot.Griff(1-i),boot.NetzHand(1-i),netz,k,phase,mass);
  }
  Oben(0);
  if(HandFehler>.006f){
   float lo=0,hi=1;for(int i=0;i<6;i++){float m=(lo+hi)*.5f;Oben(m);if(HandFehler>.006f)lo=m;else hi=m;}
   Oben(hi);
  }
  r.Anwenden();
  SitzFehler=Abs(Vector3.Dot(r.Welt("pelvis")-sitz,bank.up));
 }
 void Hand(Transform ort,Arm a,int s,Transform griff,Vector3 amNetz,float netz,float k,float phase,float mass){
  Vector3 Lokal(Vector3 welt)=>ort.InverseTransformPoint(welt)-Vector3.up*r.hoehe;
  var punkt=Vector3.Lerp(Lokal(griff.position),Lokal(amNetz),netz);
  var achse=ort.InverseTransformDirection(griff.position-griff.parent.position).normalized;
  achse=Vector3.Slerp(achse,new Vector3(s*-.35f,.25f,.9f).normalized,netz).normalized;
  var auf=Vector3.ProjectOnPlane(new Vector3(0,.27f,-1f),achse).normalized;
  var hand=Quaternion.LookRotation(Vector3.Cross(achse,auf),auf)*a.fassung;var ziel=punkt-hand*a.griff;
  if(a.schulter>=0)r.DreheUm(a.schulter,Quaternion.Euler(0,-s*(4f-4f*k*Sin(phase)),0));
  r.Kette(a.ober,a.unter,a.hand,ziel,r.stelle[a.ober]+new Vector3(s*.53f,-.68f,-.46f),1f);
  if(a.drall>=0){
   var arm=(r.stelle[a.hand]-r.stelle[a.unter]).normalized;var d=hand*Quaternion.Inverse(r.drehung[a.unter]);
   float w=2f*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),arm),d.w)*Rad2Deg;r.DreheUm(a.drall,Quaternion.AngleAxis(.62f*DeltaAngle(0,w),arm));
  }
  r.DreheUm(a.hand,hand*Quaternion.Inverse(r.drehung[a.hand]));
  for(int j=0;j<a.finger.Length;j++){int i=a.finger[j],p=r.mass.parent[i];r.stelle[i]=r.stelle[p]+r.drehung[p]*a.ort[j];r.drehung[i]=r.drehung[p]*a.winkel[j];}
  HandFehler=Max(HandFehler,(r.stelle[a.hand]+r.drehung[a.hand]*a.griff-punkt).magnitude*mass);
 }
}
}
