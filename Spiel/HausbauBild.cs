using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Handgearbeitete Fachwerk-Baustelle fuer das Netzgebaeude-Wohnhaus (4.20 x 4.40 m).
// Lokaler Ursprung = Mitte des Fertigbodens, Tuer bei z=-2.2. Eigene Meshes (je Stoff ein Netz), keine Primitive, keine Collider.
// Acht Stufen (0..99 %), bei 100 ist die Baustelle leer und das fertige Haus uebernimmt.
public sealed class HausbauBild:IDisposable {
 public const int Stufen=8;
 const int MaxDreiecke=8400,MaxRenderer=11;
 const float HX=2.1f,HZ=2.2f,UntenMin=-.9f,ObenMax=4.2f,DachAb=2.65f,Ueberstand=.3f;
 const float TiefMax=-.8f,Sockel=.68f,Traufe=2.75f,TuerB=.58f,TuerH=2.1f;
 // Dachneigung 1:2 -- Sparrenmitte y=3.987-.5|x|, Unterkante liegt bei x=2.1 genau auf der Rahmoberkante (2.87).
 static readonly float DachWinkel=Mathf.Atan(.5f)*Mathf.Rad2Deg;
 static readonly Color32 W=new Color32(255,255,255,255);
 enum Stoff{Stein,Stein2,Rinde,Schnitt,Balken,Latten,Lehm,Schindel,Schnur}
 const int Kanaele=9;
 static readonly string[] Namen={"Feldstein","Feldstein hell","Rinde","Schnittfläche","Balken","Dachlatten","Lehm","Schindeln","Schnur"};
 static readonly Color[] Farben={new Color(.46f,.44f,.40f),new Color(.54f,.50f,.43f),new Color(.27f,.19f,.12f),new Color(.68f,.55f,.36f),new Color(.38f,.27f,.17f),new Color(.50f,.38f,.24f),new Color(.60f,.48f,.34f),new Color(.50f,.35f,.26f),new Color(.60f,.54f,.40f)};
 static readonly float[] Metall={.02f,.02f,0f,0f,0f,0f,0f,0f,0f};
 static readonly float[] Glaette={.12f,.12f,.05f,.10f,.10f,.08f,.04f,.10f,.05f};

 sealed class Teil{public Bounds box;public Stoff stoff;public string name;}
 // Sammelt Geometrie pro Stoff und merkt sich zu jedem Bauteil die tatsaechliche Huellbox fuer die Pruefung.
 sealed class Satz{
  public readonly NetzHausNetz[] netz=new NetzHausNetz[Kanaele];
  public readonly List<Teil> teile=new List<Teil>();
  public Satz(){for(int i=0;i<Kanaele;i++)netz[i]=new NetzHausNetz(.5f);}
  void Merke(Stoff k,string n,Vector3 mn,Vector3 mx){var b=new Bounds();b.SetMinMax(mn,mx);teile.Add(new Teil{box=b,stoff=k,name=n});}
  public void Kasten(Stoff k,string n,Vector3 m,Vector3 g){netz[(int)k].Kasten(m,g);Merke(k,n,m-g*.5f,m+g*.5f);}
  public void Rot(Stoff k,string n,Vector3 m,Vector3 g,Quaternion q){
   netz[(int)k].KastenRot(m,g,q);
   var mn=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);var mx=-mn;
   for(int i=0;i<8;i++){var c=m+q*Vector3.Scale(g*.5f,new Vector3((i&1)==0?-1f:1f,(i&2)==0?-1f:1f,(i&4)==0?-1f:1f));mn=Vector3.Min(mn,c);mx=Vector3.Max(mx,c);}
   Merke(k,n,mn,mx);
  }
  // Rahmen wie NetzHausNetz.Balken, damit die Huellbox exakt zum Mesh passt.
  public void Balken(Stoff k,string n,Vector3 a,Vector3 b,float breite,float hoehe,Vector3? up=null){
   Vector3 achse=b-a;float len=achse.magnitude;if(len<1e-5f)return;Vector3 dir=achse/len;
   Vector3 u=up??(Mathf.Abs(Vector3.Dot(dir,Vector3.forward))>.94f?Vector3.up:Vector3.forward);
   Vector3 r=Vector3.Cross(dir,u);if(r.sqrMagnitude<1e-8f)r=Vector3.Cross(dir,Vector3.up);r.Normalize();Vector3 o=Vector3.Cross(r,dir).normalized;
   Vector3 X=r*(breite*.5f),Y=o*(hoehe*.5f),Z=dir*(len*.5f),mid=(a+b)*.5f;
   var mn=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);var mx=-mn;
   for(int i=0;i<8;i++){var c=mid+((i&1)==0?-X:X)+((i&2)==0?-Y:Y)+((i&4)==0?-Z:Z);mn=Vector3.Min(mn,c);mx=Vector3.Max(mx,c);}
   netz[(int)k].Balken(a,b,breite,hoehe,W,up);Merke(k,n,mn,mx);
  }
  public void Zylinder(Stoff k,string n,Vector3 fuss,float r,float h,int seiten){netz[(int)k].Zylinder(fuss,r,h,seiten,W,true,false);Merke(k,n,fuss+new Vector3(-r,0,-r),fuss+new Vector3(r,h,r));}
  public void Kegel(Stoff k,string n,Vector3 fuss,float ru,float ro,float h,int seiten){netz[(int)k].Kegel(fuss,ru,ro,h,seiten,W,true);float r=Mathf.Max(ru,ro);Merke(k,n,fuss+new Vector3(-r,0,-r),fuss+new Vector3(r,h,r));}
  // Liegender Stamm entlang z: Mantel aus Rinde, beide Stirnseiten als helle Schnittflaeche.
  public void Stamm(string n,float cx,float cy,float r,float z0,float z1){
   var rin=netz[(int)Stoff.Rinde];var sch=netz[(int)Stoff.Schnitt];const int seiten=8;
   Vector3 m0=new Vector3(cx,cy,z0),m1=new Vector3(cx,cy,z1);
   for(int i=0;i<seiten;i++){
    float a0=i*Mathf.PI*2f/seiten,a1=(i+1)*Mathf.PI*2f/seiten,am=(a0+a1)*.5f;
    float x0=cx+Mathf.Cos(a0)*r,y0=cy+Mathf.Sin(a0)*r,x1=cx+Mathf.Cos(a1)*r,y1=cy+Mathf.Sin(a1)*r;
    rin.Quad(new Vector3(x0,y0,z0),new Vector3(x1,y1,z0),new Vector3(x1,y1,z1),new Vector3(x0,y0,z1),new Vector3(Mathf.Cos(am),Mathf.Sin(am),0),W);
    sch.Dreieck(m0,new Vector3(x0,y0,z0),new Vector3(x1,y1,z0),Vector3.back,W);
    sch.Dreieck(m1,new Vector3(x0,y0,z1),new Vector3(x1,y1,z1),Vector3.forward,W);
   }
   Vector3 mn=new Vector3(cx-r,cy-r,z0),mx=new Vector3(cx+r,cy+r,z1);
   Merke(Stoff.Rinde,n,mn,mx);Merke(Stoff.Schnitt,n+" Schnitt",mn,mx);
  }
  // Geschlossenes Giebeldreieck (Lehmausfachung) mit beiden Flaechen und drei Kanten.
  public void Giebel(Stoff k,string n,float zm,float dicke,float halb,float yu,float yo){
   float z0=zm-dicke*.5f,z1=zm+dicke*.5f;var nz=netz[(int)k];
   Vector3 a0=new Vector3(-halb,yu,z0),b0=new Vector3(halb,yu,z0),c0=new Vector3(0,yo,z0),a1=new Vector3(-halb,yu,z1),b1=new Vector3(halb,yu,z1),c1=new Vector3(0,yo,z1);
   nz.Dreieck(a0,b0,c0,Vector3.back,W);nz.Dreieck(a1,b1,c1,Vector3.forward,W);
   nz.Quad(a0,b0,b1,a1,Vector3.down,W);
   nz.Quad(a0,c0,c1,a1,new Vector3(-(yo-yu),halb,0),W);nz.Quad(b0,c0,c1,b1,new Vector3(yo-yu,halb,0),W);
   Merke(k,n,new Vector3(-halb,yu,z0),new Vector3(halb,yo,z1));
  }
 }
 // Wandplan: Pfostenmitten/-breiten entlang der Wand, Feldart je Gefach (0 voll, 1 Fenster, 2 Tuer), Strebenrichtung je Gefach.
 sealed class Wandplan{public bool alongX;public float achse,aus;public float[] pu,pw;public int[] art,streb;}
 static readonly Wandplan[] Waende={
  new Wandplan{alongX=true,achse=-2.12f,aus=-1f,pu=new[]{-2.02f,-1.61f,-.95f,-.66f,.66f,.95f,1.61f,2.02f},pw=new[]{.14f,.10f,.10f,.16f,.16f,.10f,.10f,.14f},art=new[]{0,1,0,2,0,1,0},streb=new[]{0,0,0,0,0,0,0}},
  new Wandplan{alongX=true,achse=2.12f,aus=1f,pu=new[]{-2.02f,-1f,0f,1f,2.02f},pw=new[]{.14f,.12f,.12f,.12f,.14f},art=new[]{0,0,0,0},streb=new[]{1,-1,1,-1}},
  new Wandplan{alongX=false,achse=-2.02f,aus=-1f,pu=new[]{-2.12f,-.82f,-.08f,.9f,2.12f},pw=new[]{.14f,.10f,.10f,.12f,.14f},art=new[]{0,1,0,0},streb=new[]{1,0,1,-1}},
  new Wandplan{alongX=false,achse=2.02f,aus=1f,pu=new[]{-2.12f,-.82f,-.08f,.9f,2.12f},pw=new[]{.14f,.10f,.10f,.12f,.14f},art=new[]{0,1,0,0},streb=new[]{1,0,1,-1}}
 };
 static readonly float[] SparrenZ={-2.12f,-1.4f,-.7f,0f,.7f,1.4f,2.12f};

 readonly Material[] stoffe=new Material[Kanaele];
 readonly List<Mesh> netze=new List<Mesh>();readonly List<int> netzStoffe=new List<int>();readonly List<Renderer> renderer=new List<Renderer>();
 GameObject wurzel;List<Teil> teile=new List<Teil>();
 int stufe=-1,dreiecke,aufbauten;bool fertig,entsorgt;
 // Y der Geometrieunterkante; Standard reicht bis zum Extremabstand von .75 m, Untergrund() passt es an.
 float tief=TiefMax;
 // 0..7 solange gebaut wird, -1 bei 100 (Baustelle weg).
 public int Stufe=>stufe;public bool Fertig=>fertig;public bool Entsorgt=>entsorgt;
 public int Renderzahl=>renderer.Count;public int Dreiecke=>dreiecke;
 // Zaehlt jede neu erzeugte Geometrie; bei wiederholtem oder stufengleichem Wert bleibt der Zaehler stehen.
 public int Aufbauten=>aufbauten;

 public HausbauBild(Transform parent,Material basis){
  if(!parent)throw new ArgumentNullException("parent");
  bool hatBasis=basis;Shader grund=hatBasis?null:Daten.Effekt("Jagdmetall");
  for(int i=0;i<Kanaele;i++){
   var m=hatBasis?new Material(basis):new Material(grund);
   m.name="Hausbau · "+Namen[i];
   if(m.HasProperty("_Stueck"))m.SetFloat("_Stueck",1f);
   if(m.HasProperty("_Dachschnee"))m.SetFloat("_Dachschnee",1f);
   if(m.HasProperty("_Color"))m.SetColor("_Color",Farben[i]);
   if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",Metall[i]);
   if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",Glaette[i]);
   if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",Color.black);
   stoffe[i]=m;
  }
  wurzel=Daten.Gruppe("Hausbau-Baustelle",parent);
  Aufbau(0);
 }
 public static int StufeFuer(int prozent)=>Mathf.Clamp(prozent,0,99)*Stufen/100;
 public void Fortschritt(int prozent){
  if(entsorgt)return;
  if(prozent>=100){if(!fertig){Leeren();fertig=true;stufe=-1;}return;}
  int st=StufeFuer(prozent);
  if(!fertig&&st==stufe)return;
  Aufbau(st);
 }
 // Abstand Fertigboden-Untergrund in Metern (0..0.75); Fundament, Pflöcke und Auflager enden 5 cm darunter.
 public void Untergrund(float meter){
  if(entsorgt)return;
  float t=-(Mathf.Clamp(float.IsNaN(meter)?.75f:meter,0f,.75f)+.05f);
  if(Mathf.Abs(t-tief)<1e-4f)return;
  tief=t;
  if(!fertig&&stufe>=0)Aufbau(stufe);
 }
 public void Dispose(){
  if(entsorgt)return;entsorgt=true;
  Leeren();
  if(wurzel){wurzel.transform.SetParent(null);Daten.Entferne(wurzel);}
  wurzel=null;
  for(int i=0;i<Kanaele;i++){Daten.Entferne(stoffe[i]);stoffe[i]=null;}
 }
 void Leeren(){
  for(int i=0;i<renderer.Count;i++){var r=renderer[i];if(!r)continue;var o=r.gameObject;o.SetActive(false);o.transform.SetParent(null);Daten.Entferne(o);}
  for(int i=0;i<netze.Count;i++)Daten.Entferne(netze[i]);
  renderer.Clear();netze.Clear();netzStoffe.Clear();teile=new List<Teil>();dreiecke=0;
 }
 void Aufbau(int st){
  Leeren();
  var s=new Satz();Bauen(s,st);teile=s.teile;
  for(int i=0;i<Kanaele;i++){
   if(s.netz[i].Leer)continue;
   string name="Hausbau · "+Namen[i];
   var mesh=s.netz[i].Fertig(name);
   var o=Daten.Gruppe(name,wurzel.transform);
   o.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=stoffe[i];
   r.shadowCastingMode=ShadowCastingMode.On;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   netze.Add(mesh);netzStoffe.Add(i);renderer.Add(r);dreiecke+=mesh.triangles.Length/3;
  }
  stufe=st;fertig=false;aufbauten++;
 }

 // ---- Stufen: 0 Absteckung, 1 Fundament halb, 2 Fundament+Schwellen, 3 Staenderwerk, 4 Riegel/Streben, 5 Dachstuhl, 6 Lattung+Lehm, 7 Lehm+Schindeln ----
 void Bauen(Satz s,int st){
  if(st==0)Absteckung(s);
  if(st<=2)Stapel(s,12);else if(st==3)Stapel(s,9);else if(st==4)Stapel(s,5);else if(st==5)Stapel(s,3);
  if(st<=2)Steinhaufen(s,st==0?5:st==1?3:1);
  if(st>=1)Fundament(s,st==1?4:6);
  if(st>=2)Schwellen(s);
  if(st>=6)Boden(s);
  if(st>=3){foreach(var w in Waende)Staender(s,w);Raehm(s);Sturz(s);}
  if(st>=4){foreach(var w in Waende){Riegel(s,w);Streben(s,w);}Deckenbalken(s);}
  if(st>=5)Dachstuhl(s);
  if(st>=6){Lattung(s);Lehmhaufen(s);}
  for(int i=0;i<Waende.Length;i++)if(i==0?st>=7:st>=6)Lehm(s,Waende[i]);
  if(st>=7){s.Giebel(Stoff.Lehm,"Lehmgiebel",-2.12f,.10f,2.1f,2.86f,3.945f);s.Giebel(Stoff.Lehm,"Lehmgiebel",2.12f,.10f,2.1f,2.86f,3.945f);Schindeln(s);Buendel(s);}
 }
 static float Zufall(int i){float v=Mathf.Sin(i*12.9898f+78.233f)*43758.547f;return v-Mathf.Floor(v);}
 static Vector3 P(Wandplan w,float u,float y,float q)=>w.alongX?new Vector3(u,y,q):new Vector3(q,y,u);
 static Vector3 G(Wandplan w,float lu,float ly,float lq)=>w.alongX?new Vector3(lu,ly,lq):new Vector3(lq,ly,lu);

 void Absteckung(Satz s){
  float[] px={-2.02f,2.02f,-2.02f,2.02f,-.66f,.66f},pz={-2.12f,-2.12f,2.12f,2.12f,-2.12f,-2.12f};
  for(int i=0;i<px.Length;i++)s.Zylinder(Stoff.Schnitt,"Absteckpflock",new Vector3(px[i],tief,pz[i]),.04f,1.10f,6);
  // Schnur laeuft nie ueber die Tuer: vorne zwei Stuecke bis zu den Tuerpflöcken.
  void Schnur(float x0,float z0,float x1,float z1)=>s.Balken(Stoff.Schnur,"Schnur",new Vector3(x0,.25f,z0),new Vector3(x1,.25f,z1),.012f,.012f);
  Schnur(-2.02f,-2.12f,-.66f,-2.12f);Schnur(.66f,-2.12f,2.02f,-2.12f);Schnur(-2.02f,2.12f,2.02f,2.12f);
  Schnur(-2.02f,-2.12f,-2.02f,2.12f);Schnur(2.02f,-2.12f,2.02f,2.12f);
 }
 // Zwei Auflagersteine reichen bis unter den Untergrund, damit nichts frei schwebt.
 void Auflager(Satz s){foreach(float z in new[]{.72f,1.62f})s.Kasten(Stoff.Stein2,"Auflagerstein",new Vector3(-1.16f,tief*.5f,z),new Vector3(1.16f,-tief,.26f));}
 // Gespaltene Staemme mit Rinde und Schnittflaechen, Pyramide 5-4-3 hinten links, abseits des Tuerwegs.
 void Stapel(Satz s,int anzahl){
  Auflager(s);int n=0;
  for(int reihe=0;reihe<3&&n<anzahl;reihe++){
   int zahl=5-reihe;
   for(int i=0;i<zahl&&n<anzahl;i++,n++){
    float r=.10f+.008f*(Zufall(n*5+1)-.5f);
    s.Stamm("Stamm",-1.58f+reihe*.105f+i*.21f,r+reihe*.173f,r,.55f+.07f*Zufall(n*5+2),1.76f-.07f*Zufall(n*5+3));
   }
  }
 }
 void Steinhaufen(Satz s,int anzahl){
  float[] x={1.20f,1.58f,1.05f,1.42f,.90f},z={1.20f,1.45f,1.62f,.95f,.98f},w={.55f,.40f,.38f,.36f,.34f},d={.45f,.35f,.40f,.30f,.32f},top={.30f,.18f,.22f,.40f,.14f};
  for(int i=0;i<anzahl&&i<x.Length;i++)s.Kasten(i%2==0?Stoff.Stein:Stoff.Stein2,"Feldstein",new Vector3(x[i],(tief+top[i])*.5f,z[i]),new Vector3(w[i],top[i]-tief,d[i]));
 }
 // Natursteinfundament in sechs Lagen von der Untergrundtiefe bis zum Sockel 0.68 m, Tuerluecke ab der Lage ueber dem Boden.
 void Fundament(Satz s,int reihen){
  float h=(Sockel-tief)/6f;
  for(int c=0;c<reihen;c++){
   float yb=tief+c*h,yt=c==5?Sockel:yb+h-.02f*Zufall(c*13+1),y0=c==0?tief:yb-.03f;
   if(c<3)Mauer(s,c,true,-HZ,1f,-HX,HX,y0,yt,false);
   else{Mauer(s,c,true,-HZ,1f,-HX,-.60f,y0,yt,c==5);Mauer(s,c,true,-HZ,1f,.60f,HX,y0,yt,c==5);}
   Mauer(s,c+10,true,HZ,-1f,-HX,HX,y0,yt,c==5);
   Mauer(s,c+20,false,-HX,1f,-1.9f,1.9f,y0,yt,c==5);
   Mauer(s,c+30,false,HX,-1f,-1.9f,1.9f,y0,yt,c==5);
   if(c==3)s.Kasten(Stoff.Stein2,"Türschwelle",new Vector3(0,Mathf.Max(tief,-.3f)*.5f,-2.02f),new Vector3(1.28f,-Mathf.Max(tief,-.3f),.34f));
  }
 }
 void Mauer(Satz s,int seed,bool alongX,float aussen,float ein,float u0,float u1,float y0,float y1,bool flach){
  float L=u1-u0;int n=Mathf.Max(1,Mathf.RoundToInt(L/.78f));
  var grenzen=new List<float>{u0};float versatz=(seed%2)*.5f;
  for(int i=0;i<=n;i++){float g=u0+L*(i+versatz)/n+.07f*(Zufall(seed*7+i)-.5f);if(g>u0+.2f&&g<u1-.2f&&g>grenzen[grenzen.Count-1]+.2f)grenzen.Add(g);}
  grenzen.Add(u1);
  for(int i=0;i+1<grenzen.Count;i++){
   float a=grenzen[i],b=grenzen[i+1];int sd=seed*37+i*11;bool innen=i>0&&i+2<grenzen.Count;
   float a2=i==0?a:a-.012f,b2=i+2==grenzen.Count?b:b+.012f;
   float aus=aussen+ein*(.045f+.02f*Zufall(sd+1)),inn=aussen+ein*(.34f+.02f*Zufall(sd+2));
   float oben=flach?y1:y1-.015f*Zufall(sd+3),wm=(aus+inn)*.5f,dt=Mathf.Abs(inn-aus),um=(a2+b2)*.5f,ym=(y0+oben)*.5f;
   Vector3 m=alongX?new Vector3(um,ym,wm):new Vector3(wm,ym,um),g3=alongX?new Vector3(b2-a2,oben-y0,dt):new Vector3(dt,oben-y0,b2-a2);
   var k=Zufall(sd+5)>.5f?Stoff.Stein:Stoff.Stein2;
   if(innen)s.Rot(k,"Fundamentstein",m,g3,Quaternion.Euler(0,(Zufall(sd+4)-.5f)*5f,0));
   else s.Kasten(k,"Fundamentstein",m,g3);
  }
 }
 // Fertigboden: neun Dielen (je 40 cm) zwischen den Fundamentinnenflaechen, Oberkante 1 cm unter dem Parent-Ursprung,
 // damit die Auflagersteine der Schindelbuendel nicht in der Flaeche flimmern. Tuerweg (y>0) bleibt frei.
 void Boden(Satz s){for(int i=0;i<9;i++)s.Kasten(Stoff.Balken,"Bodendiele",new Vector3(-1.6f+i*.4f,-.04f,0),new Vector3(.4f,.06f,3.6f));}
 void Schwellen(Satz s){
  float y=Sockel+.06f;
  s.Kasten(Stoff.Balken,"Schwelle",new Vector3(-1.40f,y,-2.12f),new Vector3(1.40f,.12f,.16f));
  s.Kasten(Stoff.Balken,"Schwelle",new Vector3(1.40f,y,-2.12f),new Vector3(1.40f,.12f,.16f));
  s.Kasten(Stoff.Balken,"Schwelle",new Vector3(0,y,2.12f),new Vector3(4.2f,.12f,.16f));
  foreach(float sx in new[]{-1f,1f})s.Kasten(Stoff.Balken,"Schwelle",new Vector3(sx*2.02f,y,0),new Vector3(.16f,.12f,4.12f));
 }
 // Holznagel sitzt auf der Aussenflaeche und steht hoechstens 1 cm ueber, bleibt also im Grundrisskasten.
 void Nagel(Satz s,Wandplan w,float u,float y)=>s.Kasten(Stoff.Schnitt,"Holznagel",P(w,u,y,w.achse+w.aus*.065f),G(w,.03f,.03f,.03f));
 void Staender(Satz s,Wandplan w){
  for(int i=0;i<w.pu.Length;i++){
   bool ecke=i==0||i==w.pu.Length-1;if(ecke&&!w.alongX)continue;
   bool pfosten=w.alongX&&!ecke&&Mathf.Abs(w.pu[i])<.7f&&w.pw[i]>.15f;
   float y0=pfosten?-.04f:.78f,y1=Traufe+.01f;
   s.Kasten(Stoff.Balken,pfosten?"Türpfosten":ecke?"Eckständer":"Ständer",P(w,w.pu[i],(y0+y1)*.5f,w.achse),G(w,w.pw[i],y1-y0,.14f));
   Nagel(s,w,w.pu[i],2.55f);
  }
 }
 void Raehm(Satz s){
  float y=Traufe+.06f;
  s.Kasten(Stoff.Balken,"Rähm",new Vector3(0,y,-2.12f),new Vector3(4.2f,.12f,.16f));
  s.Kasten(Stoff.Balken,"Rähm",new Vector3(0,y,2.12f),new Vector3(4.2f,.12f,.16f));
  foreach(float sx in new[]{-1f,1f})s.Kasten(Stoff.Balken,"Rähm",new Vector3(sx*2.02f,y,0),new Vector3(.16f,.12f,4.12f));
 }
 // Tuersturz beginnt bei 2.12 m, die 2.10 m hohe Oeffnung bleibt frei.
 void Sturz(Satz s)=>s.Kasten(Stoff.Balken,"Sturz",new Vector3(0,2.19f,-2.12f),new Vector3(1.48f,.14f,.14f));
 void Riegel(Satz s,Wandplan w){
  for(int i=0;i+1<w.pu.Length;i++){
   if(w.art[i]==2)continue;
   float a=w.pu[i],b=w.pu[i+1];
   foreach(float yc in new[]{1.06f,2.08f})s.Kasten(Stoff.Balken,"Riegel",P(w,(a+b)*.5f,yc,w.achse),G(w,b-a,.12f,.12f));
  }
 }
 // Streben laufen von Riegel zu Riegel und zapfen mit 3 cm in die Pfosten.
 void Streben(Satz s,Wandplan w){
  for(int i=0;i+1<w.pu.Length;i++){
   int r=w.streb[i];if(r==0)continue;
   float ua=w.pu[i]+w.pw[i]*.5f-.03f,ub=w.pu[i+1]-w.pw[i+1]*.5f+.03f;
   float ul=r>0?ua:ub,uo=r>0?ub:ua;
   s.Balken(Stoff.Balken,"Strebe",P(w,ul,1.10f,w.achse),P(w,uo,2.04f,w.achse),.09f,.12f,w.alongX?(Vector3?)null:Vector3.right);
   Nagel(s,w,ul,1.10f);Nagel(s,w,uo,2.04f);
  }
 }
 void Deckenbalken(Satz s){
  foreach(float z in new[]{-1.4f,0f,1.4f}){
   s.Kasten(Stoff.Balken,"Deckenbalken",new Vector3(0,2.69f,z),new Vector3(4.18f,.14f,.14f));
   foreach(float sx in new[]{-1f,1f})s.Kasten(Stoff.Schnitt,"Balkenkopf",new Vector3(sx*2.095f,2.69f,z),new Vector3(.01f,.12f,.12f));
  }
 }
 // Sparrenpaare liegen auf den Rahmen, treffen sich am First; Zangen und Giebelpfosten binden sie ein.
 void Dachstuhl(Satz s){
  foreach(float z in SparrenZ){
   foreach(float sg in new[]{-1f,1f})s.Balken(Stoff.Balken,"Sparren",new Vector3(0,3.987f,z),new Vector3(sg*2.26f,2.857f,z),.12f,.10f);
   s.Kasten(Stoff.Balken,"Zange",new Vector3(0,3.44f,z),new Vector3(2.2f,.12f,.10f));
  }
  s.Kasten(Stoff.Balken,"First",new Vector3(0,4.0f,0),new Vector3(.14f,.14f,4.6f));
  foreach(float z in new[]{-2.12f,2.12f})s.Kasten(Stoff.Balken,"Giebelpfosten",new Vector3(0,3.41f,z),new Vector3(.12f,1.08f,.12f));
 }
 void Lattung(Satz s){
  foreach(float sg in new[]{-1f,1f})for(int i=0;i<8;i++){
   float x=2.18f-.268f*i;
   s.Rot(Stoff.Latten,"Dachlatte",new Vector3(sg*x,3.987f-.5f*x+.0866f,0),new Vector3(.05f,.035f,4.6f),Quaternion.Euler(0,0,-sg*DachWinkel));
  }
 }
 void Schindeln(Satz s){
  foreach(float sg in new[]{-1f,1f})for(int r=0;r<3;r++){
   float xc=2.16f-.197f*r,y=3.987f-.5f*xc+(.106f+.012f*r)*1.118f,versatz=(r%2)*.0775f;
   int zahl=(int)((4.6f-versatz-.15f)/.155f)+1;
   for(int k=0;k<zahl;k++)s.Rot(Stoff.Schindel,"Schindel",new Vector3(sg*xc,y,-2.225f+versatz+k*.155f),new Vector3(.30f,.022f,.15f),Quaternion.Euler(0,0,-sg*DachWinkel));
  }
 }
 void Buendel(Satz s){
  Auflager(s);
  s.Kasten(Stoff.Schindel,"Schindelbündel",new Vector3(-1.16f,.07f,.95f),new Vector3(.95f,.14f,.46f));
  s.Kasten(Stoff.Schindel,"Schindelbündel",new Vector3(-1.16f,.21f,.97f),new Vector3(.90f,.14f,.44f));
  s.Kasten(Stoff.Schindel,"Schindelbündel",new Vector3(-1.16f,.07f,1.58f),new Vector3(.95f,.14f,.42f));
 }
 void Lehmhaufen(Satz s)=>s.Kegel(Stoff.Lehm,"Lehmhaufen",new Vector3(1.1f,tief,1.15f),.8f,.15f,-tief+.35f,10);
 // Lehmfaecher zwischen den Pfosten, 10 cm stark und damit hinter den Hoelzern; Fenster und Tuer bleiben offen.
 void Lehm(Satz s,Wandplan w){
  for(int i=0;i+1<w.pu.Length;i++){
   float ua=w.pu[i]+w.pw[i]*.5f-.01f,ub=w.pu[i+1]-w.pw[i+1]*.5f+.01f;if(ub-ua<.05f)continue;
   float um=(ua+ub)*.5f,l=ub-ua;int art=w.art[i];
   Action<float,float> feld=(y0,y1)=>s.Kasten(Stoff.Lehm,"Lehmfach",P(w,um,(y0+y1)*.5f,w.achse),G(w,l,y1-y0,.10f));
   if(art==2){feld(2.255f,2.755f);continue;}
   feld(.795f,1.005f);feld(2.135f,2.755f);
   if(art==0)feld(1.115f,2.025f);
  }
 }

 // ---- Pruefung ----
 static Bounds Volumen(float x0,float x1,float y0,float y1,float z0,float z1,float e){var b=new Bounds();b.SetMinMax(new Vector3(x0+e,y0+e,z0+e),new Vector3(x1-e,y1-e,z1-e));return b;}
 static bool Beruehrt(Bounds a,Bounds b,float eps){a.Expand(eps*2f);return a.Intersects(b);}
 static bool Innen(Vector3 v){
  const float E=.002f;
  if(v.y<UntenMin-E||v.y>ObenMax+E)return false;
  if(Mathf.Abs(v.x)<=HX+E&&Mathf.Abs(v.z)<=HZ+E)return true;
  return v.y>DachAb&&Mathf.Abs(v.x)<=HX+Ueberstand+E&&Mathf.Abs(v.z)<=HZ+Ueberstand+E;
 }
 // Wie viele Teile haengen nicht ueber Beruehrung an den Boden (Teile mit Unterkante bei -0.8)?
 static int Unverbunden(List<Teil> t,float grund,out string erstes){
  erstes=null;int n=t.Count;var ok=new bool[n];var q=new Queue<int>();
  for(int i=0;i<n;i++)if(t[i].box.min.y<=grund+.02f){ok[i]=true;q.Enqueue(i);}
  while(q.Count>0){int i=q.Dequeue();for(int j=0;j<n;j++)if(!ok[j]&&Beruehrt(t[i].box,t[j].box,.012f)){ok[j]=true;q.Enqueue(j);}}
  int schlecht=0;for(int j=0;j<n;j++)if(!ok[j]){schlecht++;if(erstes==null)erstes=t[j].name;}
  return schlecht;
 }
 int Anzahl(string name){int n=0;for(int i=0;i<teile.Count;i++)if(teile[i].name==name)n++;return n;}
 static readonly string[][] Pflicht={
  new[]{"Absteckpflock","Schnur","Stamm","Feldstein"},
  new[]{"Fundamentstein","Stamm","Feldstein"},
  new[]{"Fundamentstein","Türschwelle","Schwelle","Stamm"},
  new[]{"Ständer","Eckständer","Türpfosten","Rähm","Sturz","Holznagel","Stamm"},
  new[]{"Riegel","Strebe","Deckenbalken","Balkenkopf","Ständer"},
  new[]{"Sparren","First","Zange","Giebelpfosten","Rähm"},
  new[]{"Dachlatte","Lehmfach","Lehmhaufen","Sparren","Bodendiele"},
  new[]{"Schindel","Lehmgiebel","Lehmfach","Schindelbündel","Dachlatte","Bodendiele"}
 };
 public static string Pruefen(){
  var fehler=new List<string>();
  Action<bool,string> muss=(ok,text)=>{if(!ok&&fehler.Count<30)fehler.Add(text);};
  var szene=new GameObject("HausbauBild Prüfung");Material basis=null;HausbauBild h=null;
  int maxTri=0,maxRen=0,maxTeile=0;
  try{
   basis=new Material(Daten.Effekt("Jagdmetall"));basis.name="Prüfbasis";
   basis.SetFloat("_Stueck",0f);basis.SetColor("_Color",new Color(.2f,.4f,.6f,1f));
   h=new HausbauBild(szene.transform,basis);
   // Stufenabbildung: acht Stufen, monoton, jede mindestens zehn Prozentwerte breit.
   var erster=new int[Stufen];var breite=new int[Stufen];for(int i=0;i<Stufen;i++)erster[i]=-1;
   int letzte=0;
   for(int p=0;p<=99;p++){int st=StufeFuer(p);muss(st>=letzte&&st<Stufen,"Stufe fällt/ungültig bei "+p);letzte=st;if(st>=0&&st<Stufen){breite[st]++;if(erster[st]<0)erster[st]=p;}}
   for(int i=0;i<Stufen;i++)muss(breite[i]>=10,"Stufe "+i+" zu schmal: "+breite[i]);
   muss(StufeFuer(-7)==0&&StufeFuer(99)==Stufen-1&&StufeFuer(500)==Stufen-1,"Randwerte der Stufen");
   var fenster=new[]{Volumen(1f,1.56f,1.12f,2.02f,-HZ,-2.04f,.005f),Volumen(-1.56f,-1f,1.12f,2.02f,-HZ,-2.04f,.005f),Volumen(1.94f,HX,1.12f,2.02f,-.77f,-.13f,.005f),Volumen(-HX,-1.94f,1.12f,2.02f,-.77f,-.13f,.005f)};
   var tuer=Volumen(-TuerB,TuerB,0f,TuerH,-HZ,0f,.005f);
   var sig=new string[Stufen];
   for(int st=0;st<Stufen;st++){
    h.Fortschritt(erster[st]);
    muss(h.Stufe==st&&!h.Fertig,"Stufe "+st+": Zustand "+h.Stufe);
    muss(h.Renderzahl>0&&h.Renderzahl<=MaxRenderer,"Stufe "+st+": Renderer "+h.Renderzahl);
    muss(h.Dreiecke>0&&h.Dreiecke<=MaxDreiecke,"Stufe "+st+": Dreiecke "+h.Dreiecke);
    muss(h.wurzel.transform.childCount==h.Renderzahl,"Stufe "+st+": Kinder != Renderer");
    muss(h.wurzel.GetComponentsInChildren<Collider>(true).Length==0,"Stufe "+st+": Collider vorhanden");
    maxTri=Mathf.Max(maxTri,h.Dreiecke);maxRen=Mathf.Max(maxRen,h.Renderzahl);maxTeile=Mathf.Max(maxTeile,h.teile.Count);
    // Alle Scheitel im Grundrisskasten; nur das Dach (y>2.65) darf bis 0.3 m ueberstehen.
    for(int m=0;m<h.netze.Count;m++){
     var v=h.netze[m].vertices;int aussen=0;for(int i=0;i<v.Length;i++)if(!Innen(v[i]))aussen++;
     muss(aussen==0,"Stufe "+st+": "+h.netze[m].name+" hat "+aussen+" Scheitel ausserhalb");
     Vector3 mn=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue),mx=-mn;
     for(int t=0;t<h.teile.Count;t++)if((int)h.teile[t].stoff==h.netzStoffe[m]){mn=Vector3.Min(mn,h.teile[t].box.min);mx=Vector3.Max(mx,h.teile[t].box.max);}
     var bb=h.netze[m].bounds;
     muss(bb.min.x>=mn.x-.002f&&bb.min.y>=mn.y-.002f&&bb.min.z>=mn.z-.002f&&bb.max.x<=mx.x+.002f&&bb.max.y<=mx.y+.002f&&bb.max.z<=mx.z+.002f,"Stufe "+st+": Teilehülle deckt "+h.netze[m].name+" nicht");
    }
    // Tuerweg bis zur Mitte frei, Fensteroeffnungen offen.
    for(int t=0;t<h.teile.Count;t++){
     var b=h.teile[t].box;
     muss(!b.Intersects(tuer),"Stufe "+st+": "+h.teile[t].name+" versperrt den Tuerweg");
     for(int f=0;f<fenster.Length;f++)muss(!b.Intersects(fenster[f]),"Stufe "+st+": "+h.teile[t].name+" in Fensteröffnung");
    }
    // Nichts schwebt: alles haengt ueber Beruehrung am Untergrund, also auch der Dachstuhl.
    string lose;int unv=Unverbunden(h.teile,TiefMax,out lose);
    muss(unv==0,"Stufe "+st+": "+unv+" Teile lose, z. B. "+lose);
    for(int i=0;i<Pflicht[st].Length;i++)muss(h.Anzahl(Pflicht[st][i])>0,"Stufe "+st+": "+Pflicht[st][i]+" fehlt");
    muss((st>=1)==(h.Anzahl("Fundamentstein")>0),"Stufe "+st+": Fundament falsch");
    // Der Holzstapel wird mit dem Baufortschritt kleiner und ist ab Stufe 6 verbraucht.
    int stamm=h.Anzahl("Stamm");
    muss(st<=2?stamm==12:st==3?stamm==9:st==4?stamm==5:st==5?stamm==3:stamm==0,"Stufe "+st+": Holzstapel "+stamm+" passt nicht");
    muss((st>=6)==(h.Anzahl("Bodendiele")>0),"Stufe "+st+": Fertigboden falsch");
    muss((st==0)==(h.Anzahl("Absteckpflock")>0),"Stufe "+st+": Pflöcke nur in Stufe 0");
    if(st>=5){
     int sp=h.Anzahl("Sparren");muss(sp==14,"Stufe "+st+": Sparren "+sp);
     for(int t=0;t<h.teile.Count;t++)if(h.teile[t].name=="Sparren"){
      bool auf=false;for(int u=0;u<h.teile.Count&&!auf;u++)if(h.teile[u].name=="Rähm"&&Beruehrt(h.teile[t].box,h.teile[u].box,.012f))auf=true;
      muss(auf,"Stufe "+st+": Sparren ohne Rähm");
     }
     int amFirst=0;Bounds first=default(Bounds);for(int t=0;t<h.teile.Count;t++)if(h.teile[t].name=="First")first=h.teile[t].box;
     for(int t=0;t<h.teile.Count;t++)if(h.teile[t].name=="Sparren"&&Beruehrt(h.teile[t].box,first,.012f))amFirst++;
     muss(amFirst==14,"Stufe "+st+": nur "+amFirst+" Sparren am First");
    }
    sig[st]=h.Dreiecke+"/"+h.Renderzahl+"/"+h.teile.Count+"/"+h.Anzahl("Stamm")+"/"+h.Anzahl("Fundamentstein");
    for(int o=0;o<st;o++)muss(sig[o]!=sig[st],"Stufe "+st+" gleicht Stufe "+o);
   }
   // Wiederholter Wert und Werte derselben Stufe erzeugen nichts Neues.
   h.Fortschritt(erster[3]);int auf0=h.Aufbauten;Mesh id0=h.netze[0];
   h.Fortschritt(erster[3]);h.Fortschritt(erster[3]+breite[3]-1);
   muss(h.Aufbauten==auf0&&ReferenceEquals(h.netze[0],id0),"Wiederholter Wert baut neu");
   h.Fortschritt(erster[4]);muss(h.Aufbauten==auf0+1,"Stufenwechsel baut nicht genau einmal");
   h.Fortschritt(erster[2]);string sig2=h.Dreiecke+"/"+h.Renderzahl+"/"+h.teile.Count+"/"+h.Anzahl("Stamm")+"/"+h.Anzahl("Fundamentstein");
   muss(sig2==sig[2],"Rückwärts nicht reproduzierbar");
   // Untergrundtiefe: Geometrie endet 5 cm unter dem gemeldeten Abstand und bleibt am Untergrund verbunden.
   foreach(float abstand in new[]{0f,.3f,.75f}){
    h.Untergrund(abstand);float tiefste=float.MaxValue;
    for(int t=0;t<h.teile.Count;t++)tiefste=Mathf.Min(tiefste,h.teile[t].box.min.y);
    muss(Mathf.Abs(tiefste+abstand+.05f)<.003f,"Untergrund "+abstand+": tiefstes Teil bei "+tiefste);
    string lose2;muss(Unverbunden(h.teile,h.tief,out lose2)==0,"Untergrund "+abstand+": Teil lose: "+lose2);
    muss(h.Stufe==2&&h.Anzahl("Fundamentstein")>0,"Untergrund "+abstand+": Stufe verändert");
   }
   h.Untergrund(float.NaN);muss(Mathf.Abs(h.tief-TiefMax)<1e-4f,"Untergrund NaN nicht auf Maximum");
   // 100 ersetzt die Baustelle, danach darf sie wieder erscheinen.
   h.Fortschritt(100);int auf1=h.Aufbauten;
   muss(h.Fertig&&h.Renderzahl==0&&h.Dreiecke==0&&h.wurzel.transform.childCount==0,"100 räumt nicht ab");
   h.Fortschritt(100);h.Fortschritt(250);muss(h.Aufbauten==auf1&&h.Fertig,"Wiederholte 100 baut neu");
   h.Fortschritt(-5);muss(h.Stufe==0&&!h.Fertig,"Negativer Wert nicht auf 0 geklemmt");
   // Material: Kopien, _Stueck 1, Basis unberuehrt.
   for(int i=0;i<Kanaele;i++){
    muss(h.stoffe[i]!=null&&h.stoffe[i]!=basis,"Stoff "+i+" ist keine Kopie");
    muss(Mathf.Abs(h.stoffe[i].GetFloat("_Stueck")-1f)<1e-6f,"Stoff "+i+": _Stueck nicht 1");
    muss(h.stoffe[i].shader==basis.shader,"Stoff "+i+": anderer Shader");
   }
   muss(Mathf.Abs(basis.GetFloat("_Stueck"))<1e-6f&&Mathf.Abs(basis.GetColor("_Color").r-.2f)<1e-4f,"Basismaterial verändert");
   h.Fortschritt(60);var ersteWurzel=h.wurzel;
   h.Dispose();h.Dispose();
   muss(h.Entsorgt&&h.Renderzahl==0&&h.Dreiecke==0,"Dispose räumt nicht auf");
   int auf2=h.Aufbauten;h.Fortschritt(30);muss(h.Aufbauten==auf2,"Nach Dispose wird gebaut");
   muss(ersteWurzel==null||ersteWurzel.transform.parent==null,"Wurzel bleibt am Parent");
  }finally{
   if(h!=null)h.Dispose();
   Daten.Entferne(basis);Daten.Entferne(szene);
  }
  if(fehler.Count>0)throw new InvalidOperationException("HausbauBild: "+string.Join("; ",fehler.ToArray()));
  return "HausbauBild ok: "+Stufen+" Stufen, max "+maxTri+" Dreiecke (Grenze "+MaxDreiecke+"), max "+maxRen+" Renderer (Grenze "+MaxRenderer+"), bis "+maxTeile+" Teile ohne lose Teile, Türweg und Fenster frei, Dach über Rähm verbunden";
 }
}
}
