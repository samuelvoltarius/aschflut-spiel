using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// Eigene Körper- und Gesichtsform. Bewegung, Stoff, Haar und Kontakte rechnen unverändert an der Grundfigur;
// erst vor dem Zeichnen legt dieses Feld fest, wohin jeder Punkt wandert (Resources/Shader/Formfeld.cginc).
// Weil Haut, Kleidung, Rüstung und Haar durch dasselbe stetige Feld gehen, bleiben ihre Abstände erhalten.
// Mehrere Figuren können geformt sein: die eigene, andere Spieler (Netzbild) und Dorfleute (Hofstaat). Jede belegt einen Platz
// im gemeinsamen Puffer; Grundfiguren haben _Form 0 und zeichnen wie bisher. Ferne Figuren sparen das Gesicht.
public sealed class Formfeld:IDisposable {
 public const int Teile=19,Punkte=32;
 // Maße als Faktor zur Grundfigur.
 public struct Masse{
  public float bein,rumpf,hals,arm,schulter,brust,taille,huefte,halsdick,armdick,unterarm,hand,schenkel,wade,fuss,kopf;
  public static Masse Eins=>new Masse{bein=1,rumpf=1,hals=1,arm=1,schulter=1,brust=1,taille=1,huefte=1,halsdick=1,armdick=1,unterarm=1,hand=1,schenkel=1,wade=1,fuss=1,kopf=1};
 }
 // Die drei Völker haben eigene Verhältnisse, nicht nur eine andere Höhe.
 public static Masse Volk(int volk,bool mann){
  if(volk==1)return new Masse{bein=.70f,rumpf=.90f,hals=.78f,arm=.82f,schulter=mann?1.17f:1.05f,brust=mann?1.21f:1.07f,taille=mann?1.26f:1.17f,huefte=mann?1.19f:1.15f,halsdick=1.24f,armdick=mann?1.27f:1.09f,unterarm=mann?1.30f:1.13f,hand=1.14f,schenkel=1.17f,wade=1.20f,fuss=1.13f,kopf=mann?1.14f:1.12f};
  if(volk==2)return new Masse{bein=1.075f,rumpf=1.01f,hals=1.17f,arm=1.06f,schulter=.95f,brust=.915f,taille=.89f,huefte=.925f,halsdick=.87f,armdick=.87f,unterarm=.88f,hand=.97f,schenkel=.90f,wade=.89f,fuss=.96f,kopf=.955f};
  return Masse.Eins;
 }
 public static Masse Von(Eigenfigur g,bool mann){
  var m=Volk(g==null?0:g.volk,mann);if(g==null)return m;
  float W(F f)=>g.Wert((int)f);
  float s=W(F.Statur),k=W(F.Muskeln);
  m.brust*=1+.085f*s+.05f*k+.075f*W(F.Brustkorb);m.taille*=1+.125f*s-.025f*k+.095f*W(F.Taille);m.huefte*=1+.095f*s+.08f*W(F.Huefte);
  m.schulter*=1+.025f*s+.04f*k+.075f*W(F.Schultern);m.halsdick*=1+.07f*s+.07f*k+.12f*W(F.Halsdicke);
  float arm=1+.09f*s+.10f*k+.12f*W(F.Armumfang),bein=1+.09f*s+.065f*k+.10f*W(F.Beinumfang);
  m.armdick*=arm;m.unterarm*=1+(arm-1)*.8f;m.schenkel*=bein;m.wade*=1+(bein-1)*.8f;
  m.kopf*=1+.06f*W(F.Kopf);float hl=W(F.Halslaenge);m.hals*=1+.16f*hl*(g.volk==1&&hl<0?.35f:1); // Zwerge haben schon einen kurzen Hals, sonst staucht sich der Kragen
  m.rumpf*=1+.055f*W(F.Rumpf);m.arm*=1+.055f*W(F.Armlaenge);m.bein*=1+.065f*W(F.Beinlaenge);
  m.hand*=1+.09f*W(F.Haende)+.02f*s;m.fuss*=1+.085f*W(F.Fuesse);
  return m;
 }
 // Aufbau eines Platzes, muss zu Formfeld.cginc passen.
 public const int Plaetze=16;const int Platz=240,PA=57,PB=76,PG=95,PRaum=223,PWelt=226,PKopf=229,PKopfInv=232,POhr=235,POhr2=236,PBoden=237,PZahl=238;
 // Ab diesem Abstand zur Kamera sieht man die Gesichtsform nicht mehr.
 public const float GesichtBis=16;
 static GraphicsBuffer puffer;static readonly Vector4[] daten=new Vector4[Platz];static readonly Formfeld[] belegt=new Formfeld[Plaetze];static bool haengt;
 int platz=-1;
 readonly Skelett r;readonly Transform ort;readonly Func<int> stil;readonly Func<Frisur> haar;readonly Func<Flaum> flaum;readonly float grund;
 readonly int[] nr;
 readonly Matrix4x4[] teil=new Matrix4x4[Teile];
 readonly Vector4[] A=new Vector4[Teile],B=new Vector4[Teile],G=new Vector4[Punkte*4];
 readonly Vector3[] ziel=new Vector3[18];
 readonly Vector3[] hz=new Vector3[2],oz=new Vector3[2],ez=new Vector3[2];
 int gn,gh;Vector4 ohr,ohr2;float boden=1;
 Matrix4x4 kopf,kopfInv,raum,welt;
 public Masse mass{get;private set;}=Masse.Eins;
 public bool aktiv{get;private set;}
 public bool mann{get;private set;}
 // 1: Das Becken bleibt, wo die Bewegung es hinsetzt (Sattel, Bank, Wasser). 0: Es sinkt mit der Beinlänge.
 public float sitz;
 // 1: Die Hände bleiben am Ziel der Bewegung (Amboss, Zügel, Seil), die Arme gleichen aus.
 public float werk;
 // Dorfleute (Atelier/Dorfgestalt.cs): mehr Leibesfülle oder Hagerkeit, als die Regler der Spieler erlauben. Vor Setze belegen.
 public float fuelle;
 // Standhöhe gegenüber der Grundfigur, für Kameras.
 public float Hoehe=>aktiv?HoeheVon(mass):1;
 public static float HoeheVon(Masse m)=>(.148f*m.fuss+.949f*m.bein+.523f*m.rumpf+.123f*m.hals+.09f*m.kopf)/1.833f;
 // Freies Arbeitsgerät außerhalb der Figur; beide Hände bleiben daran.
 public Transform geraet;
 // Schrittfolge: kurze Beine machen bei gleichem Tempo mehr Schritte.
 public float Takt=>aktiv?1/Clamp(mass.bein,.6f,1.3f):1;
 static readonly string[] gelenk={"pelvis","spine_01","spine_02","neck_01","head","clavicle_l","clavicle_r","upperarm_l","upperarm_r","lowerarm_l","lowerarm_r","hand_l","hand_r","thigh_l","thigh_r","calf_l","calf_r","foot_l","foot_r","ball_l","ball_r","middle_02_l","middle_02_r"};
 const int P=0,S1=1,S2=2,N=3,K=4,C=5,O=7,U=9,H=11,T=13,W=15,Fu=17,Ba=19,Mi=21;
 readonly Vector3[] p=new Vector3[23];
 // Der Strahlenspiegel sieht nur die Grundfigur; er lässt geformte Figuren aus und nimmt Rasterschatten.
 // Stand zählt jede Änderung an der Belegung.
 public static int Stand{get;private set;}
 public static void Traeger(List<Transform> liste){liste.Clear();foreach(var f in belegt)if(f!=null&&f.aktiv&&f.ort)liste.Add(f.ort);}
 public static int Aktive{get{int n=0;foreach(var f in belegt)if(f!=null)n++;return n;}}
 // Der Puffer muss gebunden sein, bevor irgendeine Figur zeichnet, auch wenn keine geformt ist.
 public static void Bereit(){
  if(puffer!=null&&puffer.IsValid())return;
  puffer=new GraphicsBuffer(GraphicsBuffer.Target.Structured,Platz*Plaetze,16);puffer.SetData(new Vector4[Platz*Plaetze]);Shader.SetGlobalBuffer("_FormDaten",puffer);
  if(haengt)return;haengt=true;Camera.onPreCull+=VorAlle;Camera.onPostRender+=NachAlle;Application.quitting+=()=>{puffer?.Release();puffer=null;};
 }
 static void VorAlle(Camera cam){foreach(var f in belegt)f?.Vor(cam);}
 static void NachAlle(Camera cam){foreach(var f in belegt)f?.Nach();}
 readonly List<Renderer> netze=new List<Renderer>();readonly List<Material> stoffe=new List<Material>();
 readonly HashSet<Material> gesetzt=new HashSet<Material>();
 readonly List<(Transform t,Vector3 weg)> geschoben=new List<(Transform,Vector3)>();
 public Formfeld(Spielerin person):this(person.rig,person.ort,Auftritt.Grund,()=>person.stil,()=>person.haar,()=>person.flaum){}
 // Für Figuren ohne Spielerin, etwa Dorfleute: Gelenke, Wurzel der Figur und Höhe der Sohle in deren eigenem Raum.
 public Formfeld(Skelett rig,Transform wurzel,float sohle=0,Func<int> haltung=null,Func<Frisur> fasern=null,Func<Flaum> flaumhaar=null){
  r=rig;ort=wurzel;grund=sohle;stil=haltung;haar=fasern;flaum=flaumhaar;nr=Array.ConvertAll(gelenk,n=>r.mass.nr[n]);Bereit();
 }
 bool Nimm(){
  if(platz>=0)return true;for(int i=0;i<Plaetze;i++)if(belegt[i]==null){belegt[i]=this;platz=i;Stand++;return true;}
  Ablauf.Log("Formfeld · alle Plätze belegt, Figur bleibt in der Grundform");return false;
 }
 void Gib(){if(platz<0)return;Nach();Aus();belegt[platz]=null;platz=-1;Stand++;}
 public void Setze(Eigenfigur g,bool m){
  mann=m;var w=Von(g,m);if(g!=null&&fuelle!=0){float v=Clamp(fuelle,-1,1);w.taille*=1+.17f*v;w.huefte*=1+.09f*v;w.brust*=1+.08f*v;w.halsdick*=1+.06f*v;w.schenkel*=1+.07f*v;w.armdick*=1+.08f*v;}mass=w;
  bool neu=false;foreach(var f in new[]{mass.bein,mass.rumpf,mass.hals,mass.arm,mass.schulter,mass.brust,mass.taille,mass.huefte,mass.halsdick,mass.armdick,mass.unterarm,mass.hand,mass.schenkel,mass.wade,mass.fuss,mass.kopf})neu|=Abs(f-1)>.0005f;
  Gesicht(g);
  aktiv=neu||gn>0||Abs(ohr.w)>.0001f;
  if(aktiv)aktiv=Nimm();if(!aktiv)Gib();
 }
 // ---- Gesicht: spiegelgleiche weiche Verschiebungen im Kopfraum, Lage je Kopfart in Millimetern gemessen (tools/charakter/kopfpunkte.py) ----
 void Punkt(Vector3 c,Vector3 breite,Vector3 weg,Vector3 dehnen=default,float neigung=0,bool lid=false,float drall=0){
  if(gn>=Punkte)throw new InvalidOperationException("Zu viele Gesichtspunkte");
  if(weg.sqrMagnitude<1e-5f&&dehnen.sqrMagnitude<1e-7f&&Abs(neigung)<1e-4f&&Abs(drall)<1e-4f)return;
  c*=.001f;weg*=.001f;
  G[gn*4]=new Vector4(c.x,c.y,c.z,lid?1:0);G[gn*4+1]=new Vector4(1000/breite.x,1000/breite.y,1000/breite.z,0);
  G[gn*4+2]=new Vector4(weg.x,weg.y,weg.z,neigung);G[gn*4+3]=new Vector4(dehnen.x,dehnen.y,dehnen.z,drall);gn++;
 }
 void Gesicht(Eigenfigur g){
  gn=0;ohr=ohr2=default;if(g==null)return;
  Vector3 V(float a,float b,float c)=>new Vector3(a,b,c);
  float w(F f)=>g.Wert((int)f);
  bool zwerg=g.volk==1,elf=g.volk==2;float z=zwerg?mann?1:.6f:0,e=elf?1:0;
  // Messpunkte der beiden Kopfarten.
  Vector3 stirn=mann?V(0,88,118):V(0,98,98),seite=mann?V(58,72,85):V(52,80,68),auge=mann?V(35,19,98):V(31,32,82),braue=mann?V(34,35,118):V(31,49,97),
   jochbein=mann?V(62,-6,88):V(54,12,76),wange=mann?V(50,-42,96):V(43,-16,80),kiefer=mann?V(62,-70,48):V(50,-46,40),kinn=mann?V(0,-90,120):V(0,-63,95),
   ruecken=mann?V(0,4,130):V(0,19,108),spitze=mann?V(0,-17,144):V(0,-1,120),fluegel=mann?V(17,-22,126):V(12,-6,106),mund=mann?V(0,-52,132):V(0,-28,107),winkel=mann?V(33,-52,115):V(23,-28,96),ohrM=mann?V(92,0,17):V(76,18,-1);
  float k=mann?1.13f:1;
  Punkt(new Vector3(0,10,50),V(120,150,130)*k,default,V(.055f*z-.065f*e,-.025f*z+.035f*e,0));
  // Große Formen zuerst: diese nimmt auch das Haar mit.
  Punkt(stirn,V(75,38,60)*k,V(0,(6*w(F.Stirnhoehe)+3*e)*k,0));
  Punkt(seite,V(30,42,60)*k,V((4*w(F.Stirnbreite)+2.5f*z-1.5f*e)*k,0,0));
  Punkt(jochbein,V(20,17,26)*k,V((3.6f*w(F.Wangenknochen)+2.2f*z+1.2f*e)*k,1.2f*(w(F.Wangenknochen)+e)*k,(2.2f*w(F.Wangenknochen)+1.6f*e)*k));
  Punkt(wange,V(20,22,30)*k,V((4*w(F.Wangen)+2.2f*z-2.6f*e)*k,0,(2.4f*w(F.Wangen)+1.2f*z-1.2f*e)*k));
  Punkt(kiefer,V(26,26,46)*k,V((6*w(F.Kiefer)+5*z-4.6f*e)*k,0,0));
  Punkt(kinn,V(34,24,34)*k,V(0,(-6*w(F.Kinnlaenge)-1.5f*z-3*e)*k,(1.2f*w(F.Kinnlaenge)+2.5f*z)*k),V(.17f*w(F.Kinnbreite)+.15f*z-.16f*e,0,0));
  gh=gn;
  Punkt(braue,V(22,9,20)*k,V(0,(3.2f*w(F.Brauen)-.3f*z+1.4f*e)*k,(1.5f*z-.6f*e)*k),default,.05f*e);
  Punkt(auge,V(18,15,24)*k,V((2.3f*w(F.Augenabstand)+.4f*z+.6f*e)*k,0,(-2.3f*w(F.Augentiefe)-.6f*z+.4f*e)*k),Vector3.one*(.13f*w(F.Augengroesse)-.01f*z+.06f*e),.13f*w(F.Augenneigung)-.03f*z+.10f*e);
  Punkt(auge+V(0,7*k,14*k),V(17,5.5f,14)*k,V(0,(1.7f*w(F.Lider)+.3f*e+1.1f*z)*k,0),default,0,true);
  Punkt(ruecken,V(11,17,15)*k,V(0,0,(3.2f*w(F.Nasenruecken)+2.6f*z-.6f*e)*k),V(.14f*z-.10f*e,0,0));
  Punkt(spitze+V(0,4,-8)*k,V(19,20,22)*k,V(0,0,1.2f*z*k),V(.22f*w(F.Nasenbreite)+.20f*z-.12f*e,0,0));
  Punkt(spitze+V(0,-2,-4)*k,V(17,17,19)*k,V(0,(-3.6f*w(F.Nasenlaenge)-1*z)*k,(1.6f*w(F.Nasenlaenge)+1.5f*z)*k));
  Punkt(spitze,V(9,8,10)*k,V(0,(2.4f*w(F.Nasenspitze)+.7f*e-.5f*z)*k,(1.3f*w(F.Nasenspitze)+.5f*e)*k));
  Punkt(fluegel,V(8,8,12)*k,V((2.2f*w(F.Nasenfluegel)+1.3f*z-.7f*e)*k,0,0));
  Punkt(mund+V(0,0,-6)*k,V(32,14,24)*k,default,V(.17f*w(F.Mundbreite)+.05f*z-.04f*e,0,0));
  Punkt(mund+V(0,6,2)*k,V(10,5.5f,12)*k,V(0,1.5f*w(F.Lippenform)*k,.5f*w(F.Lippenform)*k));
  Punkt(mund,V(27,10,16)*k,V(0,0,(1.7f*w(F.Lippen)+.4f*e)*k),V(0,.24f*w(F.Lippen)+.05f*e,0));
  Punkt(winkel,V(10,9,16)*k,V(0,2.4f*w(F.Mundwinkel)*k,0));
  Punkt(ohrM,V(20,38,28)*k,default,Vector3.one*(.17f*w(F.Ohren)+.10f*z));
  float spitz=elf?Lerp(.022f,.052f,(w(F.Ohrspitzen)+1)*.5f):0;
  ohr=mann?new Vector4(.0855f,.006f,.014f,spitz):new Vector4(.0675f,.024f,-.004f,spitz);ohr2=mann?new Vector4(.021f,.019f,.34f,.55f):new Vector4(.021f,.017f,.40f,.62f);
 }
 // ---- Körper ----
 static Matrix4x4 Strecke(Vector3 a,Vector3 b,Vector3 a2,Vector3 b2,float dick){
  Vector3 d=b-a,e=b2-a2;float l=e.magnitude/Max(1e-5f,d.magnitude);d.Normalize();
  var dreh=Quaternion.FromToRotation(d,e);
  var s=Matrix4x4.identity;for(int i=0;i<3;i++)for(int j=0;j<3;j++)s[i,j]=(i==j?dick:0)+(l-dick)*d[i]*d[j];
  return Matrix4x4.Translate(a2)*Matrix4x4.Rotate(dreh)*s*Matrix4x4.Translate(-a);
 }
 static Matrix4x4 Rahmen(Vector3 a,Vector3 hoch,Vector3 rechts,Vector3 a2,Vector3 mass){
  var q=Quaternion.LookRotation(Vector3.Cross(rechts,hoch),hoch);
  return Matrix4x4.Translate(a2)*Matrix4x4.Rotate(q)*Matrix4x4.Scale(mass)*Matrix4x4.Rotate(Quaternion.Inverse(q))*Matrix4x4.Translate(-a);
 }
 void Lege(int i,Matrix4x4 m,Vector3 a,Vector3 b,float weite){
  teil[i]=m;
  A[i]=new Vector4(a.x,a.y,a.z,weite*weite);B[i]=new Vector4(b.x,b.y,b.z,1/Max(1e-6f,(b-a).sqrMagnitude));
 }
 static Vector3 Ellbogen(Vector3 a,Vector3 mitte,Vector3 c,float l1,float l2){
  var d=c-a;float n=Clamp(d.magnitude,Abs(l1-l2)+.001f,l1+l2-.0005f);d.Normalize();
  float x=(l1*l1-l2*l2+n*n)/(2*n),y=Sqrt(Max(0,l1*l1-x*x));
  var q=Vector3.ProjectOnPlane(mitte-a,d);if(q.sqrMagnitude<1e-8f)q=Vector3.ProjectOnPlane(Vector3.back,d);
  return a+d*x+q.normalized*y;
 }
 public void Berechne(){
  raum=ort.worldToLocalMatrix;welt=ort.localToWorldMatrix;
  for(int i=0;i<p.Length;i++)p[i]=raum.MultiplyPoint3x4(r.gelenke[nr[i]].position);
  var m=mass;const float k0=.148f;float knoechel=grund+k0,sohle=grund+k0*m.fuss,hoehe=p[P].y;
  // Becken: im Stand trägt die neue Beinlänge, im Sattel oder Wasser bleibt es am Ort.
  float s=Clamp01(Max(sitz,r.schwimmAnteil));
  var p0=p[P];p0.y=Lerp(sohle+(hoehe-knoechel)*m.bein,hoehe,s);boden=1-s;
  Vector3 hueft=(p[T+1]-p[T]).normalized,rueck=(p[S2]-p[P]).normalized;hueft=Vector3.ProjectOnPlane(hueft,rueck).normalized;
  var becken=Rahmen(p[P],rueck,hueft,p0,new Vector3(m.huefte,m.rumpf,m.huefte));
  Vector3 s1=becken.MultiplyPoint3x4(p[S1]);
  Vector3 achseB=(p[S2]-p[S1]).normalized;var bauch=Rahmen(p[S1],achseB,Vector3.ProjectOnPlane(hueft,achseB).normalized,s1,new Vector3(m.taille,m.rumpf,m.taille));
  Vector3 s2=bauch.MultiplyPoint3x4(p[S2]),achseC=(p[N]-p[S2]).normalized,quer=Vector3.ProjectOnPlane(p[O+1]-p[O],achseC).normalized;
  var brust=Rahmen(p[S2],achseC,quer,s2,new Vector3(m.brust,m.rumpf,m.brust));
  var schultern=Rahmen(p[S2],achseC,quer,s2,new Vector3(m.schulter,m.rumpf,1));
  Vector3 hals=brust.MultiplyPoint3x4(p[N]),kopfZ=hals+(p[K]-p[N])*m.hals;
  var kq=raum.rotation*r.KopfQ;
  Vector3 scheitel=p[K]+kq*new Vector3(0,.09f,.02f);
  Lege(0,Matrix4x4.Translate(kopfZ)*Matrix4x4.Scale(Vector3.one*m.kopf)*Matrix4x4.Translate(-p[K]),p[K]+kq*new Vector3(0,.01f,.02f),scheitel,.125f);
  Lege(1,Strecke(p[N],p[K],hals,kopfZ,m.halsdick),p[N],p[K],.062f);
  Lege(2,brust,p[S2],Vector3.Lerp(p[S2],p[N],.8f),.135f);
  Lege(3,bauch,p[S1],p[S2],.13f);
  Lege(4,becken,p[P]-rueck*.03f,p[S1],.14f);
  kopf=Matrix4x4.TRS(p[K],kq,Vector3.one);kopfInv=kopf.inverse;
  // Arme: erst aus der Schulter heraus, dann Hände an Waffe oder Werkstück.
  for(int i=0;i<2;i++){
   var cz=schultern.MultiplyPoint3x4(p[C+i]);oz[i]=schultern.MultiplyPoint3x4(p[O+i]);
   Lege(5+i,Strecke(p[C+i],p[O+i],cz,oz[i],Lerp(m.brust,m.armdick,.5f)),p[C+i],p[O+i],.075f);
   ez[i]=oz[i]+(p[U+i]-p[O+i])*m.arm;hz[i]=ez[i]+(p[H+i]-p[U+i])*m.arm;
   // Neben breiten Hüften hängen die Arme weiter außen, sonst drückten sie in Rock und Gürtel.
   float quer0=Vector3.Dot(p[H+i]-p[P],hueft),nah=(1-SmoothStep(0,1,InverseLerp(.28f,.42f,Abs(quer0))))*SmoothStep(0,1,InverseLerp(.10f,.18f,Abs(quer0)))*(1-SmoothStep(0,1,InverseLerp(.05f,.30f,p[H+i].y-p[P].y)))*(1-Clamp01(werk));
   var aus=hueft*(Sign(quer0)*nah*Max(0,(Max(m.huefte,m.taille)-1)*.17f+(m.unterarm-1)*.05f+(m.hand-1)*.06f));hz[i]+=aus;ez[i]+=aus*.45f;
  }
  // Beidhändige Waffen: beide Hände wandern um dasselbe Stück, sonst rutschte eine vom Schaft.
  bool geht=geraet&&geraet.gameObject.activeInHierarchy;int st=stil?.Invoke()??-1;bool beid=st==0||st==1;float paar=geht?1:beid?1-SmoothStep(0,1,InverseLerp(.75f,1.05f,(p[H]-p[H+1]).magnitude)):0;
  if(paar>0){Vector3 d=(hz[0]-p[H]+hz[1]-p[H+1])*.5f;for(int i=0;i<2;i++)hz[i]=Vector3.Lerp(hz[i],p[H+i]+d,paar);}
  for(int i=0;i<2;i++){
   if(werk>0)hz[i]=Vector3.Lerp(hz[i],p[H+i],Clamp01(werk));
   float l1=(p[U+i]-p[O+i]).magnitude*m.arm,l2=(p[H+i]-p[U+i]).magnitude*m.arm;
   var d=hz[i]-oz[i];if(d.magnitude>l1+l2-.002f)hz[i]=oz[i]+d.normalized*(l1+l2-.002f);
   ez[i]=Ellbogen(oz[i],oz[i]+(p[U+i]-p[O+i]),hz[i],l1,l2);
   Lege(7+i,Strecke(p[O+i],p[U+i],oz[i],ez[i],m.armdick),p[O+i],p[U+i],.056f);
   Lege(9+i,Strecke(p[U+i],p[H+i],ez[i],hz[i],m.unterarm),p[U+i],p[H+i],.046f);
   Lege(11+i,Matrix4x4.Translate(hz[i])*Matrix4x4.Scale(Vector3.one*m.hand)*Matrix4x4.Translate(-p[H+i]),p[H+i]+(p[Mi+i]-p[H+i])*.25f,p[Mi+i],.05f);
   ziel[i]=hz[i];
  }
  for(int i=0;i<2;i++){
   var t0=becken.MultiplyPoint3x4(p[T+i]);
   Vector3 kn=t0+(p[W+i]-p[T+i])*m.bein,fu=kn+(p[Fu+i]-p[W+i])*m.bein;
   // Das Hüftgelenk liegt nicht genau auf der Beckenhöhe; den Rest gleicht das Knie aus, damit die Sohle auf dem Boden bleibt.
   if(s<1){float soll=sohle+(p[Fu+i].y-knoechel)*m.bein;fu.y=Lerp(soll,fu.y,s);
    float a=(p[W+i]-p[T+i]).magnitude*m.bein,b=(p[Fu+i]-p[W+i]).magnitude*m.bein;var d=fu-t0;if(d.magnitude>a+b-.0005f){a*=(d.magnitude+.0005f)/(a+b);b*=(d.magnitude+.0005f)/(a+b);}
    kn=Ellbogen(t0,t0+(p[W+i]-p[T+i]),fu,a,b);}
   Lege(13+i,Strecke(p[T+i],p[W+i],t0,kn,m.schenkel),p[T+i],p[W+i],.088f);
   Lege(15+i,Strecke(p[W+i],p[Fu+i],kn,fu,m.wade),p[W+i],p[Fu+i],.06f);
   Lege(17+i,Matrix4x4.Translate(fu)*Matrix4x4.Scale(Vector3.one*m.fuss)*Matrix4x4.Translate(-p[Fu+i]),p[Fu+i],p[Ba+i],.055f);
  }
 }
 // Beinlänge gegenüber der Grundfigur, für Steigbügel.
 public float Bein=>aktiv?mass.bein:1;
 // Wohin die Grundfigur im Sattel den Fuß setzen muss, damit der gezeigte Fuß bei ziel ankommt (Umkehrung von Berechne bei sitz=1).
 public Vector3 Fussziel(Vector3 ziel,Vector3 huefte,Vector3 becken,Vector3 ruecken){
  if(!aktiv)return ziel;ruecken.Normalize();var o=huefte-becken;var t=becken+o*mass.huefte+ruecken*(Vector3.Dot(o,ruecken)*(mass.rumpf-mass.huefte));
  return huefte+(ziel-t)/mass.bein;
 }
 // Dieselbe Abbildung für Kamera, Blick und Effekte (ohne Gesicht).
 public Vector3 Punkt(Vector3 w){
  if(!aktiv)return w;Berechne();return Roh(w);
 }
 // Spitze oder Klinge der Waffe, wie sie zu sehen ist: starr mit der näheren Hand verschoben. Nur fürs Bild;
 // die Flugbahn der Geschosse beginnt für alle Gestalten am selben Ort.
 public Vector3 Waffe(Vector3 w){
  if(!aktiv)return w;Berechne();
  Vector3 a=welt.MultiplyPoint3x4(p[H]),b=welt.MultiplyPoint3x4(p[H+1]);if((b-w).sqrMagnitude<(a-w).sqrMagnitude)a=b;
  return w+Roh(a)-a;
 }
 Vector3 Roh(Vector3 w){
  var q=raum.MultiplyPoint3x4(w);return welt.MultiplyPoint3x4(Lokal(q));
 }
 public Vector3 Lokal(Vector3 q){
  Vector3 sum=default;float ges=0;
  for(int i=0;i<Teile;i++){
   Vector3 a=A[i],ab=(Vector3)B[i]-a,d=q-a;d-=ab*Clamp01(Vector3.Dot(d,ab)*B[i].w);
   float k=A[i].w/(d.sqrMagnitude+.00002f);k=k*k*k;sum+=k*teil[i].MultiplyPoint3x4(q);ges+=k;
  }
  sum/=ges;sum.y=Lerp(sum.y,q.y,boden*(1-SmoothStep(0,1,(q.y-grund)/.05f)));return sum;
 }
 // shader.name legt jedes Mal eine Zeichenkette an, deshalb je Shader gemerkt.
 static readonly Dictionary<Shader,bool> formbar=new Dictionary<Shader,bool>();
 static bool Geformt(Shader s){if(!formbar.TryGetValue(s,out bool ja))formbar[s]=ja=Geformt(s.name);return ja;}
 internal static bool GeformteArt(Shader s)=>Geformt(s);
 // Feste Kopie der jetzigen Form, mit der auch ein Nebenfaden rechnen darf (Sammelnetz).
 internal Formkopie Abdruck(){Berechne();return new Formkopie(teil,A,B,boden,grund);}
 static bool Geformt(string shader)=>shader=="Aschflut/Figur"||shader=="Aschflut/Jagdmetall"||shader=="Aschflut/Haar"||shader=="Aschflut/Flaum"||shader=="Aschflut/Mensch"||shader=="Aschflut/Menschhaar";
 void Stelle(Material m){if(m&&gesetzt.Add(m))m.SetFloat("_Form",platz+1);}
 static void Zeilen(int n,Matrix4x4 m){daten[n]=m.GetRow(0);daten[n+1]=m.GetRow(1);daten[n+2]=m.GetRow(2);}
 void Lade(bool gesicht){
  for(int i=0;i<Teile;i++){Zeilen(i*3,teil[i]);daten[PA+i]=A[i];daten[PB+i]=B[i];}
  Array.Copy(G,0,daten,PG,Punkte*4);Zeilen(PRaum,raum);Zeilen(PWelt,welt);Zeilen(PKopf,kopf);Zeilen(PKopfInv,kopfInv);
  daten[POhr]=ohr;daten[POhr2]=ohr2;daten[PBoden]=new Vector4(boden,grund,0,0);daten[PZahl]=gesicht?new Vector4(gn,Min(gh,gn),0,0):default;
  puffer.SetData(daten,0,platz*Platz,Platz);
 }
 // Kosten je Figur für die Messung: Zeit auf dem Prozessor seit dem letzten Nullen, Zahl der Aufrufe.
 public static readonly System.Diagnostics.Stopwatch Uhr=new System.Diagnostics.Stopwatch();public static int Aufrufe;
 void Vor(Camera cam){
  if(!aktiv||platz<0||!ort||!ort.gameObject.activeInHierarchy)return;
  Uhr.Start();Aufrufe++;Nach();Berechne();
  float weite=cam?(cam.transform.position-r.Kopf).magnitude*Tan(cam.fieldOfView*.5f*Deg2Rad)/.26f:0;
  Lade(weite<GesichtBis);
  haar?.Invoke()?.Form(platz+1);flaum?.Invoke()?.Form(platz+1);
  ort.GetComponentsInChildren(true,netze);
  foreach(var n in netze){
   if(!n.enabled||!n.gameObject.activeInHierarchy)continue;
   n.GetSharedMaterials(stoffe);bool starr=false;
   foreach(var m in stoffe)if(m)if(Geformt(m.shader))Stelle(m);else starr=true;
   if(starr)Schiebe(n);
   else{var b=n.bounds;var c=Roh(b.center);if(!float.IsNaN(c.x)){n.bounds=new Bounds(c,b.size*1.3f+Vector3.one*.06f);begrenzt.Add(n);}}
  }
  if(geraet&&geraet.gameObject.activeInHierarchy){var w=welt.MultiplyPoint3x4(p[H]);var weg=Roh(w)-w;geschoben.Add((geraet,geraet.position));geraet.position+=weg;}
  Uhr.Stop();
 }
 // Waffen, Gurte und Werkzeug behalten ihre Größe und wandern mit der Hand oder dem Rücken, an dem sie hängen.
 void Schiebe(Renderer n){
  var t=n.transform;while(t.parent&&t.parent!=ort&&(t.parent.name.StartsWith("Zeichen-",StringComparison.Ordinal)||!Knochen(t.parent)&&!t.parent.TryGetComponent<SkinnedMeshRenderer>(out _)))t=t.parent;
  foreach(var g in geschoben)if(g.t==t)return;
  Vector3 mitte=n.bounds.center,sitz0=t.position;
  // Punkt am Gegenstand, der einer Hand am nächsten liegt.
  Vector3 griff=sitz0;float best=.32f;
  for(int i=0;i<2;i++){var w=welt.MultiplyPoint3x4(p[H+i]);float d=Min((w-sitz0).magnitude,Sqrt(n.bounds.SqrDistance(w)));if(d<best){best=d;griff=w;}}
  if(best>=.32f)griff=(sitz0-ort.position).magnitude<.05f?mitte:sitz0;
  var weg=Roh(griff)-griff;geschoben.Add((t,t.position));t.position+=weg;
 }
 readonly HashSet<Transform> knochen=new HashSet<Transform>();
 bool Knochen(Transform t){if(knochen.Count==0)foreach(var g in r.gelenke)knochen.Add(g);return knochen.Contains(t);}
 // Die Sichtprüfung von Unity kennt nur die Grundfigur. Ohne verschobene Grenzen fehlten in der Nahaufnahme Augen und Halsband.
 readonly List<Renderer> begrenzt=new List<Renderer>();
 void Nach(){
  foreach(var n in begrenzt)if(n)n.ResetBounds();begrenzt.Clear();
  if(geschoben.Count==0)return;
  foreach(var g in geschoben)if(g.t)g.t.position=g.weg;geschoben.Clear();
 }
 void Aus(){
  foreach(var m in gesetzt)if(m)m.SetFloat("_Form",0);gesetzt.Clear();haar?.Invoke()?.Form(0);flaum?.Invoke()?.Form(0);
 }
 public void Dispose(){aktiv=false;Gib();}
}
}
