using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Werkzeug und Hände dieser einen Fachperson. Kein eigener Takt, kein Bestand.
internal sealed class Mahlhand:IDisposable {
 const float vorne=.552f,links=-.083f,rechts=.080f,halb=.214f;
 readonly Skelett r;
 readonly Arm l,h;
 readonly GameObject werk;
 readonly Mesh blatt,band;
 readonly float reichweite;
 readonly Material esche,eisen;
 readonly int ruecken,hals;
 public Transform Ort=>werk.transform;
 public V Links=>Ort.TransformPoint(V.up*links);
 public V Rechts=>Ort.TransformPoint(V.up*rechts);
 public bool Sichtbar=>werk&&werk.activeSelf;
 public void Aus(){if(werk)werk.SetActive(false);}
 internal Mahlhand(Skelett rig,V anker){
  r=rig;l=new Arm(r,-1);h=new Arm(r,1);
  ruecken=r.mass.nr["spine_01"];hals=r.mass.nr["neck_01"];
  werk=new GameObject("Berufswerkzeug_Muellerschaufel"){layer=28};
  esche=Stoff("Müller · Eschenholz",new Color(.47f,.285f,.125f));
  eisen=Stoff("Müller · Blechkante",new Color(.23f,.22f,.19f));
  var stiel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stiel.name="Stiel";stiel.layer=28;
  stiel.transform.SetParent(Ort,false);
  float mass=Abs(r.pivot.lossyScale.x);
  // Einmalig beim Aufnehmen einen zur Standweite passenden Stiel wählen.
  // Nur der Holm vor der vorderen Hand ist bei einem entfernten Stand
  // länger. Der Abstand der Hände ändert sich dabei nicht.
  float abstand=V.ProjectOnPlane(anker-r.pivot.position,V.up).magnitude;
  float zusatz=.86f*Clamp(abstand-1.026f,0,.33f);
  reichweite=vorne+zusatz;
  stiel.transform.localPosition=V.up*(.056f+.5f*zusatz);
  // Die 22,5 mm des vermessenen Falk-Griffs gelten in seiner Modellgröße.
  stiel.transform.localScale=new V(.0225f*mass,halb+.5f*zusatz,.0225f*mass);
  var c=stiel.GetComponent<Collider>();if(c){c.enabled=false;UnityEngine.Object.Destroy(c);}
  stiel.GetComponent<Renderer>().sharedMaterial=esche;
  blatt=Schaufel(false);band=Schaufel(true);
  Mahlbau.Teil("Schaufel",Ort,blatt,esche).localPosition=V.up*zusatz;
  Mahlbau.Teil("Schneide",Ort,band,eisen).localPosition=V.up*zusatz;
 }
 static Material Stoff(string name,Color farbe){
  var m=new Material(Daten.Effekt("WegHolz")){name=name};
  m.SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?farbe.linear:farbe);return m;
 }
 static Mesh Schaufel(bool rand){
  // +Y längs des Stiels, +Z in die offene Mulde. Kurze Seitenwangen
  // laufen zur abgeflachten Schaufelkante aus.
  var b=new Mahlbau();
  float[] y=rand?new[]{vorne-.019f,vorne-.001f}:new[]{.229f,.274f,.326f,.475f,vorne};
  float[] breit=rand?new[]{.091f,.091f}:new[]{.016f,.036f,.085f,.096f,.090f};
  float[] hoch=rand?new[]{.005f,.002f}:new[]{.002f,.014f,.037f,.023f,.002f};
  V P(int i,int j,int k){
   float t=(j-4)*.25f;
   float wand=t*t*t*t*hoch[i];
   float tief=Lerp(-.001f,-.017f,InverseLerp(.229f,.315f,y[i]));
   return new V(t*breit[i],y[i],tief+wand+(k==0?-1:1)*(rand?.0055f:.004f));
  }
  for(int i=1;i<y.Length;i++){
   for(int j=1;j<=8;j++){
    b.Feld(P(i-1,j-1,1),P(i-1,j,1),P(i,j,1),P(i,j-1,1));
    b.Feld(P(i-1,j,0),P(i-1,j-1,0),P(i,j-1,0),P(i,j,0));
    if(i==1)b.Feld(P(0,j-1,0),P(0,j,0),P(0,j,1),P(0,j-1,1));
    if(i==y.Length-1)b.Feld(P(i,j,0),P(i,j-1,0),P(i,j-1,1),P(i,j,1));
   }
   b.Feld(P(i-1,0,0),P(i-1,0,1),P(i,0,1),P(i,0,0));
   b.Feld(P(i-1,8,1),P(i-1,8,0),P(i,8,0),P(i,8,1));
  }
  return b.Netz(rand?"Schaufelkante":"Getreideschaufel");
 }
 sealed class Arm {
  readonly int oben,unten,hand,drall;
  readonly float seite;
  readonly int[] finger;
  readonly V[] ort;
  readonly Quaternion[] winkel;
  readonly V punkt,armachse;
  readonly Quaternion fassung;
  public Arm(Skelett r,int s){
   seite=s;
   string ende=s>0?"_r":"_l";
   int Id(string name)=>r.mass.nr[name+ende];
   oben=Id("upperarm");unten=Id("lowerarm");hand=Id("hand");drall=Id("fore_twist");
   // Dieselbe gemessene Handbindung wie am Karrengriff in Haendlerbild.
   // Die Finger aus dem Stabclip sind nach GelenkKurven.Binde relativ.
   var liste=new List<int>();
   foreach(int i in r.mass.folge){
    int p=r.mass.parent[i];while(p>=0&&p!=hand)p=r.mass.parent[p];
    if(p==hand)liste.Add(i);
   }
   finger=liste.ToArray();ort=new V[finger.Length];winkel=new Quaternion[finger.Length];
   var clip=r.Clip("stab");
   for(int j=0;j<finger.Length;j++){
    string name=r.mass.names[finger[j]];int i=r.mass.nr[name.Substring(0,name.Length-2)+"_r"];
    int n=clip.offset+7*i;
    var p=Daten.V(r.mass.daten,n);var q=Daten.Q(r.mass.daten,n+3);
    ort[j]=new V(s*p.x,p.y,p.z);winkel[j]=new Quaternion(q.x,s*q.y,s*q.z,q.w);
   }
   V achse=new V(-s*.36015f,.37583f,1).normalized;
   V pin=Hofstaat.Punkt;pin.x*=s;
   V auf=-V.ProjectOnPlane(pin,achse).normalized;
   V aus=s*V.Cross(auf,achse);
   punkt=pin-.0042f*aus+.008f*auf;
   achse=(achse+.05f*aus+.025f*auf).normalized;
   auf=V.ProjectOnPlane(auf,achse).normalized;
   fassung=Quaternion.Inverse(Quaternion.LookRotation(V.Cross(achse,auf),auf));
   armachse=(Daten.V(r.mass.rest,3*hand)-Daten.V(r.mass.rest,3*unten)).normalized;
  }
  public Quaternion Lage(V achse,V auf)=>Quaternion.AngleAxis(seite>0?-123:161,achse)*
    Quaternion.LookRotation(V.Cross(achse,auf),auf)*fassung;
  public V Korrektur(Skelett r,V ziel,Quaternion q){
   var a=r.stelle[oben];
   float reich=V.Distance(a,r.stelle[unten])+V.Distance(r.stelle[unten],r.stelle[hand])-.014f;
   V v=ziel-q*punkt-a;
   return V.ClampMagnitude(v,reich)-v;
  }
  public float Halten(Skelett r,V ziel,Quaternion q,float last){
   V a=r.stelle[oben],g=V.Lerp(r.stelle[hand],ziel-q*punkt,last),u=g-a;
   V alt=V.ProjectOnPlane(r.stelle[unten]-a,u).normalized;
   V seit=V.ProjectOnPlane(new V(seite*.62f,-.62f,-.48f),u).normalized;
   V pol=seit-.7f*V.ProjectOnPlane(q*armachse,u);
   var handAlt=r.drehung[hand];
   r.Kette(oben,unten,hand,g,a+V.Slerp(alt,pol.normalized,last),1);
   V achse=(r.stelle[hand]-r.stelle[unten]).normalized;
   var d=q*Quaternion.Inverse(r.drehung[unten]);
   float twist=2*Atan2(V.Dot(new V(d.x,d.y,d.z),achse),d.w)*Rad2Deg;
   r.DreheUm(drall,Quaternion.AngleAxis(.56f*DeltaAngle(0,twist)*last,achse));
   r.DreheUm(hand,Quaternion.Slerp(handAlt,q,last)*Quaternion.Inverse(r.drehung[hand]));
   float fest=SmoothStep(0,1,InverseLerp(.44f,1,last));
   for(int i=0;i<finger.Length;i++){
    int j=finger[i],p=r.mass.parent[j];
    r.stelle[j]=V.Lerp(r.stelle[j],r.stelle[p]+r.drehung[p]*ort[i],fest);
    r.drehung[j]=Quaternion.Slerp(r.drehung[j],r.drehung[p]*winkel[i],fest);
   }
   return V.Distance(r.stelle[hand]+r.drehung[hand]*punkt,ziel)*r.pivot.lossyScale.x;
  }
 }

 void Stand(string seite,V schritt){
  int i=r.mass.nr["thigh"+seite],j=r.mass.nr["calf"+seite],k=r.mass.nr["foot"+seite];
  V z=r.stelle[k]-schritt;var d=r.drehung[k];
  r.Kette(i,j,k,z,r.stelle[j]+V.forward*.38f,1);
  r.DreheUm(k,d*Quaternion.Inverse(r.drehung[k]));
 }
 public float Zeige(Berufsvorgang v,V anker,float last){
  werk.SetActive(true);
  V a=r.pivot.InverseTransformPoint(anker+V.up*Mahlbau.Rand)-V.up*r.hoehe;
  float mass=Abs(r.pivot.lossyScale.x);
  float abstand=V.ProjectOnPlane(a,V.up).magnitude;
  V vor=V.ProjectOnPlane(a,V.up).normalized;
  if(vor.sqrMagnitude<.25f)vor=V.forward;
  V quer=V.Cross(V.up,vor);
  // Vier kurze Vorschübe vom Rand zum Einlauf. Beim Rückholen hebt
  // sich das Blatt aus dem Korn. Es entsteht keine zweite Arbeitsuhr.
  float p=8*PI*Clamp01(v.fortschritt/v.dauer);
  float sin=Sin(p),cos=Cos(p),schub=(1-cos)*.5f;
  float anheben=.11f*Pow(Max(0,-sin),2);
  float nick=(23f+5f*schub+3f*sin)*Deg2Rad;
  V achse=(quer*.192f-V.up*Sin(nick)+vor*Cos(nick)).normalized;
  V queranteil=V.ProjectOnPlane(achse,vor)*(vorne/reichweite);
  achse=queranteil+vor*Sqrt(Max(.001f,1-queranteil.sqrMagnitude));
  V auf=V.ProjectOnPlane(V.up,achse).normalized;
  float tiefe=Clamp(.062f+(.873f-a.y)*.45f,.008f,.13f);
  float vorschub=Clamp(abstand-1.0f,0,.24f)*.21f;
  r.DreheUm(ruecken,Quaternion.Euler((31+4*schub)*last,-19*last,0));
  r.DreheUm(hals,Quaternion.Euler(6*last,15*last,0));
  V versatz=(V.forward*vorschub-V.up*tiefe)*last;
  for(int i=1;i<r.stelle.Length;i++)r.stelle[i]+=versatz;
  Stand("_l",versatz);Stand("_r",versatz);
  // Der Öffnungsrand gehört zum tatsächlich geladenen Arbeitsplatz.
  // Auf steileren Wegen reichen beide Hände zusammen nur so weit, wie
  // der kürzere Arm zulässt. Die Stange behält ihre Länge und Richtung.
  float vorOrt=Clamp(abstand-.056f,.94f,1.30f)-.064f*cos;
  V kante=vor*vorOrt+quer*(.045f*cos)+V.up*(a.y+.013f-.042f*sin+anheben);
  V mitte=kante-achse*(reichweite/mass);
  V lz=achse*(links/mass),rz=achse*(rechts/mass);
  var ql=l.Lage(achse,auf);var qr=h.Lage(achse,auf);
  for(int j=0;j<3;j++){
   mitte+=l.Korrektur(r,mitte+lz,ql);
   mitte+=h.Korrektur(r,mitte+rz,qr);
  }
  Ort.SetPositionAndRotation(r.pivot.TransformPoint(mitte+V.up*r.hoehe),r.pivot.rotation*Quaternion.LookRotation(auf,achse));
  return Max(l.Halten(r,mitte+lz,ql,last),h.Halten(r,mitte+rz,qr,last));
 }
 public void Dispose(){
  if(werk)UnityEngine.Object.Destroy(werk);
  if(blatt)UnityEngine.Object.Destroy(blatt);if(band)UnityEngine.Object.Destroy(band);
  if(esche)UnityEngine.Object.Destroy(esche);if(eisen)UnityEngine.Object.Destroy(eisen);
 }
}

// Die aus vier Wänden gebildete Mühle und die Schaufel teilen sich nur
// das Höhenmaß. Jedes erzeugte Netz gehört genau einer Ansicht.
internal sealed class Mahlbau {
 internal const float Rand=1.16f;
 readonly List<V> punkte=new List<V>();
 readonly List<Vector2> uv=new List<Vector2>();
 readonly List<int> dreiecke=new List<int>();
 public void Feld(V a,V b,V c,V d){
  int k=punkte.Count;
  punkte.Add(a);punkte.Add(b);punkte.Add(c);punkte.Add(d);
  float x=V.Distance(a,b)*2.5f,y=V.Distance(b,c)*2.5f;
  uv.Add(Vector2.zero);uv.Add(new Vector2(x,0));uv.Add(new Vector2(x,y));uv.Add(new Vector2(0,y));
  dreiecke.Add(k);dreiecke.Add(k+1);dreiecke.Add(k+2);
  dreiecke.Add(k+2);dreiecke.Add(k+3);dreiecke.Add(k);
 }
 internal Mesh Netz(string name){
  var m=new Mesh{name=name};m.SetVertices(punkte);m.SetUVs(0,uv);m.SetTriangles(dreiecke,0);
  m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
 }
 internal static Transform Teil(string name,Transform ort,Mesh netz,Material stoff){
  var o=new GameObject(name){layer=28};o.transform.SetParent(ort,false);
  o.AddComponent<MeshFilter>().sharedMesh=netz;o.AddComponent<MeshRenderer>().sharedMaterial=stoff;
  return o.transform;
 }
 void Balken(V mitte,V x,V y,V z){
  V P(float a,float b,float c)=>mitte+a*x+b*y+c*z;
  var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,-1,1);var d=P(-1,-1,1);
  var e=P(-1,1,-1);var f=P(1,1,-1);var g=P(1,1,1);var h=P(-1,1,1);
  Feld(a,b,c,d);Feld(e,h,g,f);Feld(a,e,f,b);Feld(b,f,g,c);Feld(c,g,h,d);Feld(d,h,e,a);
 }
 static V Eck(int i,float r,float y){
  int k=i&3;
  return new V(k==1||k==2?r:-r,y,k>=2?r:-r);
 }
 void Kasten(float unten,float oben,float a,float b,float dicke){
  for(int i=0;i<4;i++){
   int j=(i+1)&3;
   V x=Eck(i,a,unten),y=Eck(j,a,unten),z=Eck(j,b,oben),w=Eck(i,b,oben);
   V xi=Eck(i,a-dicke,unten),yi=Eck(j,a-dicke,unten),zi=Eck(j,b-dicke,oben),wi=Eck(i,b-dicke,oben);
   Feld(x,w,z,y);Feld(xi,yi,zi,wi);Feld(w,wi,zi,z);Feld(x,y,yi,xi);
  }
 }
 internal static Mesh Trichter(){
  var b=new Mahlbau();
  b.Kasten(.625f,.775f,.086f,.086f,.020f);
  for(int j=0;j<5;j++){
   float unten=.775f+j*.071f;
   b.Kasten(unten,unten+.071f,.086f+j*.042f,.086f+(j+1)*.042f,.020f);
  }
  b.Kasten(1.13f,Rand,.304f,.304f,.028f);
  for(int i=0;i<4;i++){
   var ort=Eck(i,.363f,.40f);
   b.Balken(ort,V.right*.026f,V.up*.399f,V.forward*.026f);
   int s=i==1||i==2?1:-1;int t=i>=2?1:-1;
   var d=new V(-s*.14f,.326f,-t*.14f);
   var x=V.Cross(d,V.forward).normalized;
   b.Balken(Eck(i,.301f,.953f),x*.018f,d*.5f,V.Cross(x,d.normalized)*.018f);
  }
  foreach(int s in new[]{-1,1}){
   b.Balken(new V(0,.749f,s*.342f),V.right*.385f,V.up*.023f,V.forward*.019f);
   b.Balken(new V(s*.342f,.702f,0),V.right*.019f,V.up*.023f,V.forward*.385f);
  }
  return b.Netz("Mühltrichter · Holz und Gerüst");
 }

 internal static Mesh Stein(){
  var b=new Mahlbau();
  // Zwölf flache Furchen, freies Auge unter dem Einlauf. Der untere Stein
  // steht still und bleibt durch die Mitte des Läufers sichtbar.
  V P(int i,float r,float y){
   float a=2*PI*i/72f;
   return new V(Cos(a)*r,y,Sin(a)*r);
  }
  for(int i=0;i<72;i++){
   int j=(i+1)%72;
   float h=i%6==0?.590f:.604f,k=j%6==0?.590f:.604f;
   V a=P(i,.44f,.442f),c=P(j,.44f,.442f),d=P(i,.078f,.442f),e=P(j,.078f,.442f);
   V f=P(i,.44f,h),g=P(j,.44f,k),m=P(i,.078f,h),n=P(j,.078f,k);
   b.Feld(a,f,g,c);b.Feld(d,e,n,m);b.Feld(m,n,g,f);b.Feld(a,c,e,d);
  }
  return b.Netz("Läufer · gefurchter Mühlstein");
 }
 internal static Mesh Schuettung(){
  var b=new Mahlbau();
  // Die Schüttung endet am Rand des Einlaufs. Keine physikalischen
  // Einzelobjekte oder unabhängigen Waren unter dem Mahlwerk.
  for(int i=0;i<4;i++){
   int j=(i+1)&3;
   b.Feld(Eck(i,.252f,-.044f),Eck(i,.092f,-.017f),Eck(j,.092f,-.017f),Eck(j,.252f,-.044f));
   b.Feld(Eck(i,.092f,-.017f),Eck(i,.024f,-.057f),Eck(j,.024f,-.057f),Eck(j,.092f,-.017f));
  }
  for(int j=0;j<125;j++){
   float x=Repeat(.61913f*j,1)*.464f-.232f,z=Repeat(.43933f*j,1)*.464f-.232f;
   float r=Max(Abs(x),Abs(z));if(r<.033f)continue;
   float y=r>.092f?Lerp(-.017f,-.044f,(r-.092f)/.16f):Lerp(-.057f,-.017f,(r-.024f)/.068f);
   var a=Quaternion.AngleAxis(j*157,V.up);
   b.Balken(new V(x,y+.0003f,z),a*V.right*.006f,V.up*.0024f,a*V.forward*.0028f);
  }
  return b.Netz("Korn am Einlauf");
 }
}
}
