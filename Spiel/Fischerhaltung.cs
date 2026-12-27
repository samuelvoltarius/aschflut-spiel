using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Nur die von Fischdienst.Sicht erzeugte Gast3-Instanz. Die normale Gastpose
// greift nicht nachträglich in die Arme ein. Nach Binde und Persoenlich anlegen. Blick und Haare sehen das Endrig.
internal sealed class Fischerhaltung : IDisposable {
 readonly Gastkopf kopf;
 readonly Hofstaat hof;
 readonly Skelett r;
 readonly Transform[] band;
 readonly Vector3[] rest;
 readonly bool[] oberkoerper;
 readonly Arm[] arme=new Arm[2];
 readonly Schmiedin kleid;
 readonly int ruecken,hals;
 readonly Dorfperson person=Dorfpersonen.Von(Dorfpersonen.Fischerin);readonly Vector3 vorherMass;float steht=1;
 FischerbootDarstellung boot;
 const float Vorne=.049f;
 static readonly Vector3 Griffachse=new Vector3(-.36015f,.37583f,1f).normalized;
 sealed class Arm {
  public int schulter,ober,unter,hand,drall,bein,knie,fuss,ballen;
  public int[] finger;
  public Vector3[] ort;
  public Quaternion[] winkel;
  public Vector3 griff;
  public Quaternion fassung;
 }
 public Fischerhaltung(Gastkopf k){
  kopf=k;hof=k.hof;r=hof.r;
  band=hof.mantel.bones;
  var bind=hof.mantel.sharedMesh.bindposes;
  rest=new Vector3[band.Length];
  // Hof3 besitzt reine Verschiebungen als inverse Bindematrizen.
  for(int j=0;j<rest.Length;j++)rest[j]=bind[j].inverse.MultiplyPoint3x4(Vector3.zero);
  ruecken=r.mass.nr["spine_01"];hals=r.mass.nr["neck_01"];
  oberkoerper=new bool[r.stelle.Length];
  foreach(int i in r.mass.folge)
   oberkoerper[i]=i==ruecken||(r.mass.parent[i]>=0&&oberkoerper[r.mass.parent[i]]);
  arme[0]=Seite(1);arme[1]=Seite(-1);
  kleid=new Schmiedin(kopf,true);
  // Die Vorlage ist die hohe Dochtwache. Die Fischerin hat das Maß der übrigen Dorfleute.
  vorherMass=hof.figur.localScale;hof.figur.localScale=Vector3.one*person.gestalt.Mass;
  kopf.Berufspose=Pose;
 }
 Arm Seite(int s){
  string ende=s>0?"_r":"_l";
  int Id(string name)=>r.mass.nr[name+ende];
  var a=new Arm{schulter=Id("clavicle"),ober=Id("upperarm"),unter=Id("lowerarm"),
   hand=Id("hand"),drall=Id("fore_twist"),bein=Id("thigh"),knie=Id("calf"),
   fuss=Id("foot"),ballen=Id("ball")};
  // Der bestehende Stabgriff ist rechts aufgezeichnet. Relativ zum
  // Elternknochen spiegeln, einschließlich aller vier Mittelhandknochen.
  var liste=new System.Collections.Generic.List<int>();
  foreach(int i in r.mass.folge){
   int p=r.mass.parent[i];
   while(p>=0&&p!=a.hand)p=r.mass.parent[p];
   if(p==a.hand)liste.Add(i);
  }
  a.finger=liste.ToArray();a.ort=new Vector3[liste.Count];a.winkel=new Quaternion[liste.Count];
  var clip=r.Clip("stab");
  for(int j=0;j<a.finger.Length;j++){
   var name=r.mass.names[a.finger[j]];
   int i=r.mass.nr[name.Substring(0,name.Length-2)+"_r"];
   int n=clip.offset+7*i;
   var p=Daten.V(r.mass.daten,n);var q=Daten.Q(r.mass.daten,n+3);
   a.ort[j]=new Vector3(s*p.x,p.y,p.z);
   a.winkel[j]=new Quaternion(q.x,s*q.y,s*q.z,q.w);
  }
  var achse=Griffachse;achse.x*=s;
  a.griff=Hofstaat.Punkt;a.griff.x*=s;
  var auf=-Vector3.ProjectOnPlane(a.griff,achse).normalized;
  a.fassung=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(achse,auf),auf));
  return a;
 }
 // sitz 0 = steht oder geht, 1 = sitzt auf der Bank. Ohne Boot immer 0.
 float sitz=1;bool geht;Vector3[] standOrt;Quaternion[] standDreh;
 public void Boot(FischerbootDarstellung bild,float anteil=1,bool laeuft=false){boot=bild;sitz=bild==null?0:Clamp01(anteil);geht=laeuft;}
 public void Nachgang(){kleid.Tick(0,0,0);}
 public void Ausrichten(){
  hof.figur.localPosition=Vector3.down*.013f;if(boot==null)return;var stehend=hof.figur.position;
  // Oberseite der gezeichneten Bank in deren eigenem Rahmen. Die Schulter-
  // und Beinlöser rechnen danach durch den echten Maßstab des Hofstaates.
  var bank=boot.Ruderbank;
  var auflage=bank.TransformPoint(Vector3.up*.5f)+bank.forward*Vorne;
  var h=hof.figur;
  h.position=auflage+h.up*(kleid.Sitzhoehe*h.lossyScale.y)-h.TransformVector(rest[r.becken]);
  h.position=Vector3.Lerp(stehend,h.position,SmoothStep(0,1,sitz));
 }
 void Pose(string verb,float t,float dt){
  // Der Fischer erhält weder die Geometrie noch die Punktbeleuchtung der
  // Dochtwache, auch am Ufer. Hofstaat.mat ist pro Figur angelegt.
  hof.mat.SetVector("_Laterne",new Vector4(0,-100000,0,0));
  hof.mat.SetFloat("_Puls",t);hof.mat.SetFloat("_Gischt",0);
  if(boot==null){
   r.Probe(geht?"gehen":"ruhe",t,dt,true,geht==ging?0:.22f);ging=geht;
   r.DreheUm(hals,Quaternion.Euler(2f,geht?0:4f*Sin(.86f*t),0));
   steht=MoveTowards(steht,geht?0:1,dt>.25f?1:Max(0,dt)/.35f);float w=SmoothStep(0,1,steht);Ruhehaltung.Beine(r,person,w,t);Ruhehaltung.Arm(r,-1,person.links,w,t,person);
   if(Last>.001f)Tragen(arme[0],1);
  }else{
   bool halb=sitz<.999f;
   if(halb){
    r.Probe(geht?"gehen":"ruhe",t,dt,true,geht==ging?0:.22f);ging=geht;
    if(standOrt==null){standOrt=new Vector3[r.stelle.Length];standDreh=new Quaternion[r.stelle.Length];}
    for(int i=0;i<standOrt.Length;i++){standOrt[i]=r.stelle[i]+Vector3.up*r.hoehe;standDreh[i]=r.drehung[i];}
   }
   r.hoehe=0;
   for(int i=0;i<r.stelle.Length;i++){r.stelle[i]=rest[i];r.drehung[i]=Quaternion.identity;}
   float k=boot.Schlaganteil;
   float phase=boot.Schlagphase;
   // Vorholen aus der Hüfte, Zug mit nachfolgender Armbeugung. Der
   // Sitzpunkt und beide Fersen bleiben im rollenden Bootsrahmen fest.
   float netz=SmoothStep(0,1,boot.Netzanteil),dreh=boot.Netzdrehung;
   float vor=12f-19f*k*Sin(phase+.13f)+.52f*(1-k)*Sin(1.7f*t)+boot.Netzneigung;
   var neigung=Quaternion.Euler(vor,dreh,0);
   var achse=rest[ruecken]-rest[r.becken];
   var weg=neigung*achse-achse;
   r.DreheUm(ruecken,neigung);
   foreach(int j in r.mass.folge)if(oberkoerper[j])r.stelle[j]+=weg;
   r.DreheUm(hals,Quaternion.Euler(-.78f*vor+3f,3.8f*Sin(.86f*t)*(1-netz)+dreh*.3f,0));
   for(int i=0;i<2;i++){
    int s=i==0?1:-1;var a=arme[i];
    // Beim Blick achtern liegt Steuerbord an der rechten Hand.
    Beine(a,s);Greifen(a,s,boot.Griff(1-i),k,phase,boot.NetzHand(1-i),netz);
   }
   if(halb){
    float m=SmoothStep(0,1,sitz);
    for(int i=0;i<standOrt.Length;i++){r.stelle[i]=Vector3.Lerp(standOrt[i],r.stelle[i],m);r.drehung[i]=Quaternion.Slerp(standDreh[i],r.drehung[i],m);}
   }
  }
  r.Anwenden();
  var q=r.drehung[r.kopf];
  kopf.hals.SetLocalPositionAndRotation(r.stelle[r.kopf]+Vector3.up*r.hoehe-q*rest[r.kopf],q);
  for(int j=102;j<=108;j++){
   int eltern=j==108?r.kopf:j==102?r.mass.nr["spine_03"]:j==103?ruecken:r.becken;
   var d=r.drehung[eltern];
   var ort=r.stelle[eltern]+d*(rest[j]-rest[eltern])+Vector3.up*r.hoehe;
   if((boot==null||sitz<=.5f)&&j>=104&&j<=107){
    float m=(j-103)*.23f;
    ort=Vector3.Lerp(ort,rest[j],m);d=Quaternion.Slerp(d,Quaternion.identity,m);
   }
   band[j].SetLocalPositionAndRotation(ort,d);
  }
 }
 void Beine(Arm a,int s){
  var spant=boot.FussSpant;
  var ziel=spant.TransformPoint(Vector3.up*.5f)+spant.right*(s*.195f)
           +spant.up*.083f+spant.forward*.077f;
  Vector3 fuss=hof.figur.InverseTransformPoint(ziel);
  var pol=r.stelle[a.bein]+new Vector3(s*.045f,1f,.25f);
  r.Kette(a.bein,a.knie,a.fuss,fuss,pol,1f);
  var nachVorn=Quaternion.FromToRotation(rest[a.ballen]-rest[a.fuss],new Vector3(s*.012f,-.032f,.158f));
  r.DreheUm(a.fuss,nachVorn*Quaternion.Inverse(r.drehung[a.fuss]));
  r.DreheUm(a.ballen,Quaternion.Inverse(r.drehung[a.ballen]));
 }
 // Z82.4: Fangkorb am Bügel in der rechten Hand. 0 = freie Hand, 1 = trägt.
 internal float Last;
 internal Vector3 Tragepunkt{get;private set;}
 void Tragen(Arm a,int s){
  var weg=r.stelle[a.hand]+new Vector3(s*.13f,.03f,0);
  r.Kette(a.ober,a.unter,a.hand,weg,r.stelle[a.unter]+new Vector3(s*.12f,0,0),Last);
  for(int j=0;j<a.finger.Length;j++){
   int i=a.finger[j],p=r.mass.parent[i];
   r.stelle[i]=Vector3.Lerp(r.stelle[i],r.stelle[p]+r.drehung[p]*a.ort[j],Last);
   r.drehung[i]=Quaternion.Slerp(r.drehung[i],r.drehung[p]*a.winkel[j],Last);
  }
  Tragepunkt=hof.figur.TransformPoint(r.stelle[a.hand]+r.drehung[a.hand]*a.griff+Vector3.up*r.hoehe);
 }
 internal Quaternion Tragerichtung=>Quaternion.Euler(0,hof.figur.eulerAngles.y+90,0);
 bool ging;
 void Greifen(Arm a,int s,Transform griff,float k,float phase,Vector3 amNetz,float netz){
  var punkt=hof.figur.InverseTransformPoint(Vector3.Lerp(griff.position,amNetz,netz));
  var achse=hof.figur.InverseTransformDirection(griff.position-griff.parent.position).normalized;
  achse=Vector3.Slerp(achse,new Vector3(s*-.35f,.25f,.9f).normalized,netz).normalized;
  var auf=Vector3.ProjectOnPlane(new Vector3(0,.27f,-1f),achse).normalized;
  var hand=Quaternion.LookRotation(Vector3.Cross(achse,auf),auf)*a.fassung;
  var ziel=punkt-hand*a.griff;
  // Schlüsselbein begleitet die Reichweite. Ellenbogen bleiben seitlich
  // vom Rumpf, die Unterarme drehen sich anteilig bis zum Handgelenk.
  r.DreheUm(a.schulter,Quaternion.Euler(0,-s*(4f-4f*k*Sin(phase)),0));
  var pol=r.stelle[a.ober]+new Vector3(s*.53f,-.68f,-.46f);
  r.Kette(a.ober,a.unter,a.hand,ziel,pol,1f);
  var achseArm=(r.stelle[a.hand]-r.stelle[a.unter]).normalized;
  var d=hand*Quaternion.Inverse(r.drehung[a.unter]);
  float winkel=2f*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),achseArm),d.w)*Rad2Deg;
  r.DreheUm(a.drall,Quaternion.AngleAxis(.62f*DeltaAngle(0,winkel),achseArm));
  r.DreheUm(a.hand,hand*Quaternion.Inverse(r.drehung[a.hand]));
  for(int j=0;j<a.finger.Length;j++){
   int i=a.finger[j],p=r.mass.parent[i];
   r.stelle[i]=r.stelle[p]+r.drehung[p]*a.ort[j];
   r.drehung[i]=r.drehung[p]*a.winkel[j];
  }
 }
 public void Dispose(){
  kopf.Berufspose=null;if(hof.figur)hof.figur.localScale=vorherMass;
  kleid.Dispose();
 }
}
}
