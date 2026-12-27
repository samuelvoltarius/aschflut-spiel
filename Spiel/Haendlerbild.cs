using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Nur der reisende Händler. Die Instanz benutzt das vorhandene Bewegungsrig und
// eine eigene Kopie des gewichteten Falk-Netzes, ohne Spieler, Inventar oder Waffen.
internal sealed class Haendlerbild:IDisposable {
 const float Greifzeit=.35f;
 readonly Gastkopf gast;
 readonly Hofstaat hof;
 readonly Skelett sk;
 readonly GameObject wurzel;
 readonly VierteFigurRig bild;
 readonly FalkMaterial stoff;
 readonly FalkBlick blick;
 readonly Mesh hut;
 Mesh kurzbart;
 readonly Material[] filz=new Material[4];
 readonly Arm[] arme=new Arm[2];
 readonly Vector3[] enden=new Vector3[2];
 float greif,geht;
 bool sitzt;
 public float Greifanteil=>greif;
 internal Action<Skelett> Zusatz; // letzte Schicht über der Haltung, siehe Pannenhaltung.cs
 public Vector3 Griff(int i)=>enden[i];
 public static float Greifen(float g,bool ziel,float dt,bool sofort)=>sofort||dt>.25f?(ziel?1:0):MoveTowards(g,ziel?1:0,Max(0,dt)/Greifzeit);
 sealed class Arm {
  public int schulter,oben,unten,hand,drall;
  public int[] finger;
  public Vector3[] ort;
  public Quaternion[] winkel;
  public Quaternion fassung;
  public Vector3 punkt,armachse;
 }
 public static Haendlerbild Versuche(Gestalt g){
  if(g?.kopf?.hof==null||!g.kopf.hof.mantel||g.kopf.Berufspose!=null)return null;
  var quelle=Resources.Load<GameObject>("Besetzung/VierteFigur");
  if(!quelle)return null;
  return new Haendlerbild(g,quelle);
 }
 Haendlerbild(Gestalt g,GameObject quelle){
  gast=g.kopf;hof=gast.hof;sk=hof.r;
  wurzel=Daten.Gruppe("Händler · Reisekleidung",g.ort);
  try{
   var modell=UnityEngine.Object.Instantiate(quelle,wurzel.transform);
   foreach(var a in modell.GetComponentsInChildren<Animator>(true))a.enabled=false;
   bild=new VierteFigurRig(wurzel.transform,Mass.Lade(1));
   stoff=new FalkMaterial(modell);
   blick=new FalkBlick(modell);
   stoff.Profil(5);stoff.Eigen(new Eigenfigur{haut=5,auge=2}); // Hautton wie bei den anderen Männern je Person
   bool wams=false,haut=false,bart=false;
   foreach(var r in modell.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    r.gameObject.layer=28;
    if(!r.enabled)continue;
    wams|=r.name=="Wams_Hose_Stiefel";haut|=r.name=="Gesicht_und_Haende";bart|=r.name=="Haar_Kinnbart";
    r.updateWhenOffscreen=true;r.quality=SkinQuality.Bone4;
    var m=r.sharedMesh;
    for(int i=0;i<m.blendShapeCount;i++){
     var n=m.GetBlendShapeName(i);
     if(n=="Bram"||n.EndsWith(".Bram",StringComparison.Ordinal))r.SetBlendShapeWeight(i,82f);
    }
    // Nur die von FalkMaterial für diesen Darsteller angelegten Stoffe.
    foreach(var farbe in r.sharedMaterials){
     string n=farbe.name;
     int ton=n.Contains("Wams_Leinen")?0x2F5160:n.Contains("Wams_Moos")?0x284652:
       n.Contains("Wams_Krapp")?0x85482B:n.Contains("Wams_Innen")?0x352625:
       n.Contains("Tunika_Gewebt")?0xA67A48:n.Contains("Eisen_Moosachat")?0x2E7873:n.Contains("Stiefel")?0x6B3F24:0;
     if(ton!=0)farbe.SetColor("_Farbe",Daten.Farbe(ton).linear);
    }
   }
   stoff.Stiefel(modell,0x6B3F24);
   foreach(var r in modell.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Haar_Kinnbart")kurzbart=Berufsbart.Stutzen(r,wurzel.transform,bild.Gelenk("head"));
  if(!wams||!haut||!bart)throw new InvalidOperationException("Reisekleidung, Gesicht oder Bart fehlt");
   arme[0]=Seite(1);arme[1]=Seite(-1);
   hut=Reisehut();
   // An der Bewegungswurzel steht das Zielrig exakt wie der Hofstaat, um
   // keinen zusätzlichen Versatz oder zweiten Maßstab am Kopf einzuführen.
   wurzel.transform.SetParent(hof.figur,false);
   wurzel.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
   wurzel.transform.localScale=Vector3.one;
   hof.figur.localScale=Vector3.one;
   hof.figur.localPosition=Vector3.down*.013f;
   hof.mantel.enabled=false;hof.NetzGang=true;hof.Laterne.localScale=Vector3.one*.0001f;
   hof.mat.SetVector("_Laterne",new Vector4(0,-100000,0,0));
   foreach(var r in gast.hals.GetComponentsInChildren<Renderer>(true))r.enabled=false;
   if(gast.haar!=null)gast.haar.pruefmaske=0;
   gast.Berufspose=Pose;sitzt=true;
  }catch{Dispose();throw;}
 }
 Arm Seite(int s){
  string ende=s>0?"_r":"_l";
  int Id(string name)=>sk.mass.nr[name+ende];
  var a=new Arm{schulter=Id("clavicle"),oben=Id("upperarm"),unten=Id("lowerarm"),hand=Id("hand"),drall=Id("fore_twist")};
  // Der Stabgriff ist rechts aufgezeichnet. Auch die Mittelhandknochen
  // relativ zu ihren Eltern spiegeln, wie beim zweihändigen Rudergriff.
  var liste=new List<int>();
  foreach(int i in sk.mass.folge){
   int p=sk.mass.parent[i];while(p>=0&&p!=a.hand)p=sk.mass.parent[p];
   if(p==a.hand)liste.Add(i);
  }
  a.finger=liste.ToArray();a.ort=new Vector3[liste.Count];a.winkel=new Quaternion[liste.Count];
  var clip=sk.Clip("stab");
  for(int j=0;j<a.finger.Length;j++){
   var name=sk.mass.names[a.finger[j]];int i=sk.mass.nr[name.Substring(0,name.Length-2)+"_r"];
   int n=clip.offset+7*i;
   var p=Daten.V(sk.mass.daten,n);var q=Daten.Q(sk.mass.daten,n+3);
   a.ort[j]=new Vector3(s*p.x,p.y,p.z);a.winkel[j]=new Quaternion(q.x,s*q.y,s*q.z,q.w);
  }
  var achse=new Vector3(-s*.36015f,.37583f,1).normalized;
  a.armachse=(Daten.V(sk.mass.rest,3*a.hand)-Daten.V(sk.mass.rest,3*a.unten)).normalized;
  a.punkt=Hofstaat.Punkt;a.punkt.x*=s;
  var auf=-Vector3.ProjectOnPlane(a.punkt,achse).normalized;
  // Zwei gemessene Vollgriffe am Falk-Netz. Die Holzachse liegt weiter
  // im Handteller als beim Stab. Beidseits denselben Abstand zu den
  // belasteten Fingergliedern herstellen, ohne deren Längen zu verändern.
  var aus=s*Vector3.Cross(auf,achse);
  a.punkt+=-.0042f*aus+.008f*auf;
  achse=(achse+.05f*aus+.025f*auf).normalized;
  auf=Vector3.ProjectOnPlane(auf,achse).normalized;
  a.fassung=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(achse,auf),auf));
  return a;
 }
 void Pose(string verb,float t,float dt){
  // Keine Laternenpose vor der Arbeit. Hände und Finger kommen unverändert
  // aus dem Geh- oder Ruheclip und schließen sich erst beim tatsächlichen Griff.
  // Beim Anrollen wechselt der Gang erst oberhalb der Temposchwelle.
  // Den Übergang innerhalb der Greifzeit über die Gelenke ausführen.
  sk.Probe(verb=="move"?"gehen":"ruhe",t,dt,true,dt>.25f?0:.245f);
  sk.DreheUm(sk.mass.nr["spine_01"],Quaternion.Euler(verb=="react"?-7:greif*3.2f,0,0));
  geht=MoveTowards(geht,verb=="move"||verb=="react"?1:0,dt>.25f?1:Max(0,dt)/.3f);float ruhe=(1-SmoothStep(0,1,geht))*(1-SmoothStep(0,1,greif*3));var person=Dorfpersonen.Von(Dorfpersonen.Haendler);
  Ruhehaltung.Beine(sk,person,ruhe,t);Ruhehaltung.Arm(sk,-1,person.links,ruhe,t,person);Ruhehaltung.Arm(sk,1,person.rechts,ruhe,t,person);
  sk.DreheUm(sk.mass.nr["neck_01"],Quaternion.Euler(-2*greif,3.8f*Sin(t*1.1f),.86f*Cos(t*1.6f)));
  blick.Tick(t);
 }
 public void Nachpose(Handelskarren karren,bool zieht,bool sofort,float dt){
  if(Zunfttuch.Stand(Fahrt.ZunftHaendler,out var stand))stoff.Zunft(stand);
  greif=Greifen(greif,zieht&&karren!=null,dt,sofort);
  // Die offene Hand fährt im Bogen über das abgerundete freie Ende,
  // der Griff schließt sich beim Aufnehmen entlang der Deichselachse.
  // Beim Abstellen läuft dieselbe Bewegung rückwärts.
  float last=SmoothStep(0,1,InverseLerp(0,.63f,greif));
  float finger=SmoothStep(0,1,InverseLerp(.30f,.74f,greif));
  float weg=1-SmoothStep(0,1,InverseLerp(.575f,1,greif));
  for(int i=0;i<2;i++){
   if(karren==null)continue;
   var a=arme[i];int s=i==0?1:-1;
   var start=karren.Ansatz(i);
   var ziel=karren.Griffhalt(i);enden[i]=ziel;
   if(last<=0)continue;
   sk.DreheUm(a.schulter,Quaternion.Euler(0,8*s*last,-9*s*last));
   var basis=hof.figur.InverseTransformPoint(start)-Vector3.up*sk.hoehe;
   var punkt=hof.figur.InverseTransformPoint(ziel)-Vector3.up*sk.hoehe;
   float reichweite=Vector3.Distance(sk.stelle[a.oben],sk.stelle[a.unten])+Vector3.Distance(sk.stelle[a.unten],sk.stelle[a.hand])-.007f;
   Quaternion Fassung(Vector3 p){
    var achse=(p-basis).normalized;
    var auf=Vector3.ProjectOnPlane(Vector3.up,achse).normalized;
    return Quaternion.LookRotation(Vector3.Cross(achse,auf),auf)*a.fassung;
   }
   // Bei Unebenheiten um den Wagenanschluss schwenken. Die Arme behalten
   // ihre echte Länge. Während des Loslassens bleibt das Holz am Wagen.
   var soll=punkt;
   for(int j=0;j<5;j++){
    var griff=Fassung(punkt)*a.punkt;
    var wieder=Karrenfuss.Schwenke(basis,soll,sk.stelle[a.oben]+griff,reichweite);
    if((wieder-punkt).sqrMagnitude<.0000000001f){punkt=wieder;break;}
    punkt=wieder;
   }
   var hand=Fassung(punkt);
   enden[i]=hof.figur.TransformPoint(Vector3.Lerp(hof.figur.InverseTransformPoint(ziel),punkt+Vector3.up*sk.hoehe,last));
   // In der Beugeebene die gemessene Unterarmrichtung in der Handbindung
   // fortsetzen. So rollt das Handgelenk mit dem Griff, ohne einen Knick zur Seite.
   var winkelAlt=sk.drehung[a.hand];
   var zug=punkt-basis;
   float vorlauf=Min(.18f,.08f*zug.magnitude+.070f);
   var aufnahme=punkt+zug.normalized*(vorlauf*weg);
   var gelenk=Vector3.Lerp(sk.stelle[a.hand],aufnahme-hand*a.punkt,last);
   gelenk+=Vector3.up*(.15f*last*(1-last));
   var zielachse=gelenk-sk.stelle[a.oben];
   var bisher=Vector3.ProjectOnPlane(sk.stelle[a.unten]-sk.stelle[a.oben],zielachse);
   var lastpol=Vector3.ProjectOnPlane(-(hand*a.armachse)-Vector3.forward*.12f,zielachse);
   // Der Löser setzt die Polrichtung auch bei winzigem Gewicht vollständig.
   // Daher den Pol gemeinsam mit dem Handziel in die neue Beugeebene drehen.
   var pol=last<1&&bisher.sqrMagnitude>1e-8f?Vector3.Slerp(bisher.normalized,lastpol.normalized,last):lastpol;
   sk.Kette(a.oben,a.unten,a.hand,gelenk,sk.stelle[a.oben]+pol,1);
   var d=hand*Quaternion.Inverse(sk.drehung[a.unten]);
   var achseArm=(sk.stelle[a.hand]-sk.stelle[a.unten]).normalized;
   float winkel=2*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),achseArm),d.w)*Rad2Deg;
   sk.DreheUm(a.drall,Quaternion.AngleAxis(.56f*DeltaAngle(0,winkel)*last,achseArm));
   sk.DreheUm(a.hand,Quaternion.Slerp(winkelAlt,hand,last)*Quaternion.Inverse(sk.drehung[a.hand]));
   for(int j=0;j<a.finger.Length;j++){
    int z=a.finger[j],p=sk.mass.parent[z];
    var alt=sk.drehung[z];
    var dreh=Quaternion.Slerp(alt,sk.drehung[p]*a.winkel[j],finger);
    sk.DreheUm(z,dreh*Quaternion.Inverse(alt));
    sk.stelle[z]=Vector3.Lerp(sk.stelle[z],sk.stelle[p]+sk.drehung[p]*a.ort[j],finger);
   }
  }
  Zusatz?.Invoke(sk);sk.Anwenden();
  var q=sk.drehung[sk.kopf];
  gast.hals.SetLocalPositionAndRotation(sk.stelle[sk.kopf]+Vector3.up*sk.hoehe-q*Daten.V(sk.mass.rest,3*sk.kopf),q);
  bild.Folge(sk);
 }
 Mesh Reisehut(){
  // Durchgehendes Profil von der inneren Öffnung über die Unterseite und
  // die leicht aufgebogene Filzkante bis zum eingedrückten, schrägen Scheitel.
  // Die Bänder haben eigene Flächen im selben Profil, keine überlagerten Netze.
  var o=Daten.Gruppe("Hutkrempe",sk.gelenke[sk.kopf]);o.layer=28;
  o.transform.localPosition=new Vector3(0,1.753f,.025f)-Daten.V(sk.mass.rest,sk.kopf*3);
  const int n=64;
  var v=new List<Vector3>();var uv=new List<Vector2>();
  var ix=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
  void Ring(float x,float z,float y,float biege,float einfall,int gruppe){
   int start=v.Count;var t=ix[gruppe];
   for(int i=0;i<n;i++){
    float a=2*PI*i/n;float h=Sin(a);float f=Cos(a);
    float rand=.011f*h*h+.004f*h-.005f*f+.0022f*Sin(3*a+.26f);
    float kniff=.013f*Exp(-65*Pow(Abs(h)-.52f,2))*Max(0,f);
    float hoch=y+biege*rand-einfall*(.012f*h*h-.004f*f+.0035f*Sin(a));
    v.Add(new Vector3(h*(x-einfall*kniff)-einfall*.008f,hoch,f*(z-.64f*einfall*kniff)-.007f*einfall));
    uv.Add(new Vector2(h*x+.21f,f*z+.23f));
    if(start==0)continue;
    int a0=start-n+i,a1=start-n+(i+1)%n;
    t.Add(a0);t.Add(a1);t.Add(a0+n);t.Add(a0+n);t.Add(a1);t.Add(a1+n);
   }
  }
  Ring(.069f,.078f,-.004f,0,0,0);Ring(.111f,.132f,-.004f,.18f,0,0);
  Ring(.166f,.181f,-.009f,.73f,0,0);Ring(.179f,.195f,-.010f,.97f,0,0);
  Ring(.183f,.199f,-.008f,1,0,1);Ring(.184f,.200f,-.004f,1,0,1);
  Ring(.181f,.197f,-.001f,1,0,1);Ring(.176f,.192f,0,.95f,0,1);
  Ring(.155f,.172f,.001f,.61f,0,0);Ring(.120f,.140f,.005f,.25f,0,0);
  Ring(.114f,.135f,.008f,.12f,0,0);Ring(.113f,.134f,.011f,.10f,0,2);
  Ring(.114f,.135f,.013f,.10f,0,3);Ring(.114f,.135f,.015f,.10f,0,3);
  Ring(.113f,.134f,.017f,.10f,0,2);Ring(.109f,.131f,.033f,.10f,0,2);
  Ring(.110f,.132f,.035f,.10f,0,3);Ring(.110f,.132f,.037f,.10f,0,3);
  Ring(.107f,.129f,.039f,.10f,0,2);Ring(.105f,.127f,.041f,.08f,0,0);
  Ring(.103f,.125f,.065f,0,.12f,0);Ring(.099f,.121f,.095f,0,.50f,0);
  Ring(.093f,.114f,.111f,0,.83f,0);Ring(.084f,.105f,.121f,0,1,0);
  Ring(.070f,.091f,.123f,0,.93f,0);Ring(.056f,.074f,.112f,0,.67f,0);
  Ring(.032f,.053f,.108f,0,.36f,0);Ring(.014f,.026f,.107f,0,.11f,0);
  int k=v.Count;v.Add(new Vector3(0,.106f,0));uv.Add(new Vector2(.21f,.23f));
  for(int i=0;i<n;i++){ix[0].Add(k-n+i);ix[0].Add(k-n+(i+1)%n);ix[0].Add(k);}
  Hutsitz.Anpassen(v,1.753f,.025f,.1135f,.1345f,.006f,0,82);
  int[] farbe={0x4B3B30,0x684D35,0x724229,0xB4894F};
  for(int j=0;j<4;j++){
   var m=filz[j]=new Material(Daten.Effekt("Figur")){name="Händler · Filzhut "+j};
   m.SetInt("_Art",j==3?58:j==2?57:54);m.SetFloat("_EigenerHalt",1);
   m.SetColor("_Farbe",Daten.Farbe(farbe[j]).linear);
  }
  var mesh=new Mesh{name="Händler · Filzhut mit gerollter Krempe"};
  mesh.SetVertices(v);mesh.SetUVs(0,uv);
  mesh.SetUVs(1,v.ConvertAll(p=>new Vector2(p.x,p.y+1.753f)));
  mesh.SetUVs(2,v.ConvertAll(p=>new Vector2(p.z+.025f,0)));
  mesh.subMeshCount=4;
  for(int j=0;j<ix.Length;j++)mesh.SetTriangles(ix[j],j,false);
  mesh.RecalculateNormals();mesh.RecalculateBounds();
  o.AddComponent<MeshFilter>().sharedMesh=mesh;
  o.AddComponent<MeshRenderer>().sharedMaterials=filz;
  return mesh;
 }
 public void Dispose(){
  if(sitzt){gast.Berufspose=null;sitzt=false;}
  stoff?.Dispose();
  if(wurzel)UnityEngine.Object.Destroy(wurzel);
  var kopf=sk.gelenke[sk.kopf];
  var k=kopf?kopf.Find("Hutkrempe"):null;
  if(k)UnityEngine.Object.Destroy(k.gameObject);
  if(hut)UnityEngine.Object.Destroy(hut);
  if(kurzbart)UnityEngine.Object.Destroy(kurzbart);
  foreach(var m in filz)if(m)UnityEngine.Object.Destroy(m);
 }
}
}
