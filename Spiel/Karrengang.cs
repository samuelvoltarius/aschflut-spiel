using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O116: Ein Mensch schiebt die Schubkarre. Reine Darstellung an der Grundfigur, gilt für jeden Körper mit diesen Gelenken.
// Reihenfolge je Bild: Rumpf, Füße, Schultern, daraus die Höhe der Fäuste, daraus die Karre, zuletzt Beine und Arme.
// Die Karre folgt den Händen und nicht umgekehrt: So bleiben die Arme bei jeder Körpergröße fast gestreckt.
public sealed class Karrengang {
 // Maße aus tools/wirtschaft/werkstatt.py, angehobene Lage; Spielachsen: x rechts, y oben, z vorn.
 static readonly Vector3 Achse=new Vector3(0,.28f,.62f),Griff=new Vector3(.30f,.755f,-.90f),Stuetze=new Vector3(0,.145f,-.43f),Holm=new Vector3(0,-.094f,.9956f);
 const float Rad=.28f;
 public const float Lang=1.52f;
 public readonly Transform Karre,Radort;readonly Transform[] griff=new Transform[2];
 public float Hub{get;private set;} public bool Steht{get;private set;} public float Phase{get;private set;}
 // Messwerte des letzten Bildes für die Probe.
 public float HandFehler{get;private set;} public float Handgelenk{get;private set;} public float Ellbogen{get;private set;} public float Kasten{get;private set;} public float RadFehler{get;private set;} public float Rumpf{get;private set;} public float Fussrutsch{get;private set;} public float Schulterschief{get;private set;}
 float tief,gang,hoch=-1,vorne,steig,rollen,last;readonly Vector3[] fussAlt=new Vector3[2];readonly bool[] fussFest=new bool[2];
 public Karrengang(Transform karre,Transform rad){
  Karre=karre;Radort=rad;rad.localPosition=Achse;
  for(int i=0;i<2;i++){griff[i]=new GameObject(i==0?"Griff links":"Griff rechts").transform;griff[i].SetParent(karre,false);griff[i].localPosition=new Vector3(i==0?-Griff.x:Griff.x,Griff.y,Griff.z);griff[i].localRotation=Quaternion.FromToRotation(Vector3.up,Holm);}
 }
 public void Neu(){Hub=0;gang=0;hoch=-1;Steht=false;fussFest[0]=fussFest[1]=false;}
 static float Winkel(float a)=>Asin(Clamp(a,-1,1))*Rad2Deg;
 // Achshöhe über dem Boden darunter, am Hang steht der Radumfang schräg an.
 static float Achshoehe(Vector3 p,Vector3 vorn,Func<Vector3,float> boden){float a=boden(p+vorn*.12f),b=boden(p-vorn*.12f),s=(a-b)/.24f;return Max(boden(p),(a+b)*.5f)+Rad*Sqrt(1+s*s);}
 // Karre so legen, dass ihre Griffe über mitte liegen und das Rad den Boden berührt.
 void Lege(Vector3 mitte,Vector3 vorn,Func<Vector3,float> boden){
  var arm=Achse-new Vector3(0,Griff.y,Griff.z);float lang=arm.magnitude,ruhe=Winkel(-arm.y/lang),w=ruhe;Vector3 achse=mitte;
  for(int i=0;i<4;i++){achse=mitte+vorn*(lang*Cos(w*Deg2Rad));achse.y=Achshoehe(achse,vorn,boden);w=Winkel((mitte.y-achse.y)/lang);}
  var q=Quaternion.LookRotation(vorn,Vector3.up)*Quaternion.Euler(w-ruhe,0,0);Karre.SetPositionAndRotation(achse-q*Achse,q);
 }
 // Griffhöhe der abgestellten Karre an dieser Stelle.
 static float Abgestellt(Vector3 mitte,Vector3 vorn,Func<Vector3,float> boden){
  var a=mitte+vorn*Lang;a.y=Achshoehe(a,vorn,boden);var s=Stuetze-Achse;s.x=0;float ls=s.magnitude;var p=a-vorn*1.05f;
  float neig=Winkel(s.y/ls)-Winkel((boden(p)-a.y)/ls);var g=new Vector3(0,Griff.y,Griff.z)-Achse;return a.y+(Quaternion.Euler(-neig,0,0)*g).y;
 }
 // ziel: 1 anheben und halten, 0 absetzen. weg: Strecke seit dem letzten Bild. beladen 0..1. w: Gewicht der ganzen Haltung.
 public void Pose(Skelett r,Vector3 fuss,Vector3 vorn,float weg,float dt,float beladen,float ziel,float w,Func<Vector3,float> boden){
  if(r==null||w<=.001f)return;var nr=r.mass.nr;vorn.y=0;vorn.Normalize();var mass=r.pivot.lossyScale;float sy=mass.y,sz=mass.z,sx=mass.x;
  Vector3 Lokal(Vector3 welt)=>r.pivot.InverseTransformPoint(welt)-Vector3.up*r.hoehe;Vector3 Welt(Vector3 lokal)=>r.pivot.TransformPoint(lokal+Vector3.up*r.hoehe);
  last=MoveTowards(last,beladen,dt/.5f);Hub=MoveTowards(Hub,ziel,dt/.7f);float h=SmoothStep(0,1,Hub);
  gang=MoveTowards(gang,weg>.0005f?1:0,dt*4);float g=SmoothStep(0,1,gang);
  float hang=(boden(fuss+vorn*.6f)-boden(fuss-vorn*.6f))/1.2f;steig=Lerp(steig,hang,1-Exp(-6*dt));float grad=Atan(steig)*Rad2Deg;
  bool erst=hoch<0;
  // Zwei Schritte je Umlauf. Die Füße laufen mit der Strecke, nicht mit der Zeit, darum rutschen sie nicht.
  float umlauf=Lerp(1.14f,.98f,last)*sy*(1-.18f*Clamp01(Abs(grad)/14));Phase=Repeat(Phase+weg/umlauf,1);float a=2*PI*Phase;
  // 1. Rumpf aus der Hüfte vor, bergauf mehr; der Kopf sieht auf den Weg.
  float neig=Lerp(27,Lerp(6,13,last)+Clamp(grad*.5f,-6,8),h);Rumpf=neig;
  int[] f={nr["foot_l"],nr["foot_r"]},o={nr["thigh_l"],nr["thigh_r"]},k={nr["calf_l"],nr["calf_r"]};var ort=new[]{r.stelle[f[0]],r.stelle[f[1]]};var dreh=new[]{r.drehung[f[0]],r.drehung[f[1]]};float mitteX=(ort[0].x+ort[1].x)*.5f;
  void Schiebe(Vector3 d){for(int i=0;i<r.stelle.Length;i++)r.stelle[i]+=d;}
  // Die Grundhaltung steht auf einem Bein und schief. An der Karre stehen Becken und Schultern quer zur Fahrt und waagrecht.
  void Gerade(int gelenk,int links,int rechts){var d=r.stelle[rechts]-r.stelle[links];r.DreheUm(gelenk,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(d,Vector3.right),w));}
  Gerade(r.becken,o[0],o[1]);for(int n=0;n<2;n++)Gerade(nr["spine_01"],nr["upperarm_l"],nr["upperarm_r"]);Schiebe(new Vector3((mitteX-r.stelle[r.becken].x)*w,0,0));
  r.DreheUm(r.becken,Quaternion.Euler(neig*.42f*w,2.6f*Sin(a)*g*w,-1.6f*Sin(a)*g*w));r.DreheUm(nr["spine_01"],Quaternion.Euler(neig*.58f*w,-2.2f*Sin(a)*g*w,1.5f*Sin(a)*g*w));
  float auf=Max(0,neig-7)*Lerp(.45f,1,h);r.DreheUm(nr["neck_01"],Quaternion.Euler(-auf*.45f*w,0,0));r.DreheUm(r.kopf,Quaternion.Euler(-auf*.55f*w,0,0));
  r.DreheUm(nr["clavicle_r"],Quaternion.Euler(0,0,-3.5f*w));r.DreheUm(nr["clavicle_l"],Quaternion.Euler(0,0,3.5f*w));
  Schiebe(new Vector3(-.014f*Sin(a)*g,-(Lerp(.012f,.024f,last)+.007f*Cos(2*a)*g),-.11f*(1-h)+.01f*h)*w);
  // 2. Füße: 62 % des Umlaufs am Boden.
  const float auflage=.62f;float halb=auflage*umlauf*.5f/sz;var zielFuss=new Vector3[2];var fussDreh=new Quaternion[2];
  for(int i=0;i<2;i++){
   float s=i==0?-1:1,p=Repeat(Phase+(i==0?0:.5f),1),z,heb=0,kipp;
   if(p<auflage){float u=p/auflage;z=Lerp(halb,-halb,u);kipp=u<.16f?Lerp(-15,0,u/.16f):u>.66f?34*Pow((u-.66f)/.34f,1.5f):0;}
   else{float u=(p-auflage)/(1-auflage),v=-2*halb/auflage*(1-auflage),u2=u*u,u3=u2*u;z=(2*u3-3*u2+1)*-halb+(u3-2*u2+u)*v+(-2*u3+3*u2)*halb+(u3-u2)*v;heb=.052f*Sin(PI*u);kipp=u<.45f?Lerp(34,0,SmoothStep(0,1,u/.45f)):Lerp(0,-15,SmoothStep(0,1,(u-.45f)/.55f));}
   kipp*=g;var q=Quaternion.Euler(kipp,0,0);var ballen=kipp>0?new Vector3(0,.075f,-.12f):new Vector3(0,.08f,.045f);
   var ruhe=new Vector3(mitteX+(ort[i].x-mitteX)*.8f,ort[i].y,ort[i].z+(i==0?.09f:-.09f)*(1-h));var geh=new Vector3(ruhe.x,ort[i].y,z+.02f);
   var t=Vector3.Lerp(ruhe,geh,g);t+=q*ballen-ballen;t.y+=heb*g;
   // Boden unter diesem Fuß, damit er am Hang weder schwebt noch einsinkt.
   var unter=Welt(t);t.y+=(boden(unter)-fuss.y)/sy;float quer=(boden(unter+vorn*.13f)-boden(unter-vorn*.1f))/.23f;q=Quaternion.Euler(-Atan(quer)*Rad2Deg,0,0)*q;
   zielFuss[i]=Vector3.Lerp(ort[i],t,w);fussDreh[i]=Quaternion.Slerp(Quaternion.identity,q,w);
   bool fest=g>.98f&&w>.98f&&p>auflage*.2f&&p<auflage*.6f;var jetzt=Welt(zielFuss[i]);if(fest&&fussFest[i]&&dt>0){var d=jetzt-fussAlt[i];d.y=0;Fussrutsch=d.magnitude;}fussFest[i]=fest;fussAlt[i]=jetzt;
  }
  // Becken so tief, dass beide Beine reichen und das Knie weich bleibt.
  float noetig=0;for(int i=0;i<2;i++){float lang=((r.stelle[k[i]]-r.stelle[o[i]]).magnitude+(r.stelle[f[i]]-r.stelle[k[i]]).magnitude)*.996f;var d=r.stelle[o[i]]-zielFuss[i];float flach=d.x*d.x+d.z*d.z,darf=Sqrt(Max(.01f,lang*lang-flach));noetig=Max(noetig,d.y-darf);}
  // Gleichmäßig tief statt bei jedem Schritt auf und ab: So bleiben Schultern, Arme und Last ruhig.
  tief=erst?noetig:Lerp(tief,noetig,1-Exp((noetig>tief?-14:-.7f)*dt));Schiebe(Vector3.down*Max(noetig,tief)*w);
  // 3. Schultern und Fäuste
  var arm=new int[2,3];float reich=0;for(int i=0;i<2;i++){string e=i==0?"_l":"_r";arm[i,0]=nr["upperarm"+e];arm[i,1]=nr["lowerarm"+e];arm[i,2]=nr["hand"+e];reich+=.5f*((r.stelle[arm[i,1]]-r.stelle[arm[i,0]]).magnitude+(r.stelle[arm[i,2]]-r.stelle[arm[i,1]]).magnitude);}reich*=.9885f;
  var schulter=(r.stelle[arm[0,0]]+r.stelle[arm[1,0]])*.5f;var hand=new Quaternion[2];var punkt=new Vector3[2];
  Vector3 Ruhe(int j)=>Daten.V(r.mass.rest,3*j);
  Vector3 Holmweg()=>(Lokal(Welt(Vector3.zero)+Karre.rotation*Holm)-Lokal(Welt(Vector3.zero))).normalized;
  void Handlage(int i,Vector3 holm,Vector3 zug){
   holm=Vector3.RotateTowards(holm,Vector3.ProjectOnPlane(holm,zug).normalized,14*Deg2Rad,0); // die Faust liegt etwas schräg am Holm, damit das Handgelenk gerade bleibt
   string e=i==0?"_l":"_r";int c=arm[i,2];var f0=Ruhe(nr["middle_01"+e])-Ruhe(c);float weit=f0.magnitude;f0.Normalize();var k0=Vector3.ProjectOnPlane(Ruhe(nr["index_01"+e])-Ruhe(nr["pinky_01"+e]),f0).normalized;var n0=Vector3.Cross(f0,k0)*(i==0?-1:1);
   hand[i]=Quaternion.LookRotation(Vector3.ProjectOnPlane(zug,holm).normalized,holm)*Quaternion.Inverse(Quaternion.LookRotation(f0,k0));punkt[i]=f0*(weit+.006f)+n0*.029f;
  }
  float zv=Lerp(schulter.z,schulter.z-.085f,h);
  Vector3 Zug(int i,float z)=>new Vector3((i==0?-Griff.x:Griff.x)/sx+(i==0?-.03f:.03f)-r.stelle[arm[i,0]].x,-reich,z-r.stelle[arm[i,0]].z);
  for(int i=0;i<2;i++)Handlage(i,Vector3.forward,Zug(i,zv));
  // Griffhöhe, bei der der Arm fast gestreckt ist (Ellbogen um 160 Grad)
  float Hoehe(float z){float y=0;for(int i=0;i<2;i++){var s=r.stelle[arm[i,0]];var off=hand[i]*punkt[i];float dx=(i==0?-Griff.x:Griff.x)/sx-off.x-s.x,dz=z-off.z-s.z;y+=.5f*(s.y-Sqrt(Max(.01f,reich*reich-dx*dx-dz*dz))+off.y);}return y;}
  if(!Steht||hoch<0){vorne=(schulter.z-.085f+.11f)*sz;vorne=Clamp(vorne,-.06f,.10f);}
  else if(Hub>0)vorne=Lerp(vorne,Clamp(zv*sz,-.06f,.10f),(1-Exp(-5*dt))*h);
  var mitte=fuss+vorn*vorne;float trag=Clamp(Welt(new Vector3(0,Hoehe(vorne/sz),vorne/sz)).y-fuss.y,.56f*sy,.94f*sy);
  if(hoch<0)hoch=trag;else hoch=Lerp(hoch,trag,1-Exp(-18*dt));
  if(!Steht||Hub>0){mitte.y=Lerp(Abgestellt(mitte,vorn,boden),fuss.y+hoch,h);Lege(mitte,vorn,boden);Steht=true;}
  // Reicht der Arm nicht hinunter, geht der Mann in die Knie statt den Arm zu strecken.
  var holmL=Holmweg();for(int i=0;i<2;i++)Handlage(i,holmL,Zug(i,Lokal(griff[i].position).z));
  float tiefer=0;for(int i=0;i<2;i++){var s=r.stelle[arm[i,0]];var ho=Lokal(griff[i].position)-hand[i]*punkt[i]-s;float darf=Sqrt(Max(.01f,reich*reich*1.012f-ho.x*ho.x-ho.z*ho.z));tiefer=Max(tiefer,-ho.y-darf);}
  if(tiefer>0)Schiebe(Vector3.down*Min(tiefer,.42f)*w);
  // 4. Beine
  for(int i=0;i<2;i++){float s=i==0?-1:1;r.Kette(o[i],k[i],f[i],zielFuss[i],r.stelle[k[i]]+new Vector3(s*.03f,0,.45f),1);r.DreheUm(f[i],fussDreh[i]*dreh[i]*Quaternion.Inverse(r.drehung[f[i]]));}
  // 5. Arme: Faust am Holm, Handrücken in Verlängerung des Unterarms
  HandFehler=0;Ellbogen=180;Handgelenk=0;
  for(int i=0;i<2;i++){
   float s=i==0?-1:1;string e=i==0?"_l":"_r";int A=arm[i,0],B=arm[i,1],C=arm[i,2];var gl=Lokal(griff[i].position);
   for(int n=0;n<4;n++){var z=gl-hand[i]*punkt[i];r.Kette(A,B,C,z,r.stelle[A]+new Vector3(s*.16f,-.25f,-.6f),w);Handlage(i,holmL,r.stelle[C]-r.stelle[B]);}
   var soll=Quaternion.Slerp(r.drehung[C],hand[i],w);var ax=(r.stelle[C]-r.stelle[B]).normalized;var d=soll*Quaternion.Inverse(r.drehung[B]);float twist=2*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),ax),d.w)*Rad2Deg;
   r.DreheUm(nr["fore_twist"+e],Quaternion.AngleAxis(.56f*w*DeltaAngle(0,twist),ax));r.DreheUm(C,soll*Quaternion.Inverse(r.drehung[C]));
   HandFehler=Max(HandFehler,Vector3.ProjectOnPlane(Welt(r.stelle[C]+r.drehung[C]*punkt[i])-griff[i].position,griff[i].up).magnitude);
   Ellbogen=Min(Ellbogen,Vector3.Angle(r.stelle[A]-r.stelle[B],r.stelle[C]-r.stelle[B]));Handgelenk=Max(Handgelenk,Vector3.Angle(ax,r.drehung[C]*(Ruhe(nr["middle_01"+e])-Ruhe(C))));
   Faust(r,e,i,hand[i],w);
  }
  // Finger um den Holm schließen, der Daumen von der anderen Seite.
  void Faust(Skelett q,string e,int i,Quaternion lage,float wie){
   int c=nr["hand"+e];var f0=(Ruhe(nr["middle_01"+e])-Ruhe(c)).normalized;var k0=Vector3.ProjectOnPlane(Ruhe(nr["index_01"+e])-Ruhe(nr["pinky_01"+e]),f0).normalized;var n0=Vector3.Cross(f0,k0)*(i==0?-1:1);
   var beuge=lage*Vector3.Cross(f0,n0);
   foreach(var finger in new[]{"index","middle","ring","pinky"}){
    int a1=nr[finger+"_01"+e],b1=nr[finger+"_02"+e],c1=nr[finger+"_03"+e];
    // Winkel gegen die gestreckte Hand, gleich welche Fingerhaltung die Grundpose hatte
    void Stelle(int von,int nach,float grad){var ist=(q.stelle[nach]-q.stelle[von]).normalized;var soll=Quaternion.AngleAxis(grad,beuge)*(lage*f0);q.DreheUm(von,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(ist,soll),wie));}
    Stelle(a1,b1,48);Stelle(b1,c1,138);q.DreheUm(c1,Quaternion.AngleAxis(38*wie,beuge));}
   int d1=nr["thumb_01"+e],d2=nr["thumb_02"+e],d3=nr["thumb_03"+e];var quer=lage*k0;var innen=lage*n0;var spitze=lage*f0;
   void Daumen(int von,int nach,Vector3 soll){var ist=(q.stelle[nach]-q.stelle[von]).normalized;q.DreheUm(von,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(ist,soll.normalized),wie));}
   Daumen(d1,d2,quer*.35f+innen*.62f+spitze*.70f);Daumen(d2,d3,innen*.55f+spitze*.80f-quer*.25f);q.DreheUm(d3,Quaternion.AngleAxis(-25*wie,beuge));
  }
  Schulterschief=Welt(r.stelle[arm[0,0]]).y-Welt(r.stelle[arm[1,0]]).y;
  if(Hub>0){rollen+=weg/Rad*Rad2Deg;Radort.localRotation=Quaternion.Euler(rollen,0,0);}
  var pr=Karre.TransformPoint(Achse);RadFehler=pr.y-Achshoehe(pr,vorn,boden);Kasten=DeltaAngle(0,Karre.eulerAngles.x);
 }
}
}
