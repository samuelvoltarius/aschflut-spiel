using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// D44 Schlackenwaechter: reines Sichtmodell fuer den privaten PvE-Test.
// Aufruf:
//   var w=new Schlackenwacht(eltern,n,stoff,metall);
//   w.Tick(aktion,laufZeit,zeit,schlagZeit,dt);
//   w.Dispose();
//   string bericht=Schlackenwacht.Pruefen();
// Keine Collider, keine Mechanik, keine Netzaenderung, keine Materialien im Tick.
public sealed class Schlackenwacht : IDisposable {
 public const float SollHoehe=2.10f;
 public const float AngriffDauer=1.35f;
 public const float VorbereitungEnde=.55f;
 public const float KontaktZeit=.80f;
 public const float TodDauer=1.45f;
 public const int MaxRenderer=14;
 public const int MaxDreiecke=6500;

 const float ArmOber=.34f,ArmUnter=.32f;
 const float BeinOber=.44f,BeinUnter=.42f;
 const float HueftHoehe=.98f,HueftBreite=.15f,FussHoehe=.12f;
 const float GaitDauer=1.08f,SchrittWeite=.27f,Stance=.62f,Hub=.11f;
 const float FallEnde=.45f,FallDauer=.80f,FallWinkel=-82f,BodenZiel=.0005f;
 const int FigurEbene=28;

 static readonly string[] LaufNamen={"lauf","gehen","move","rennen"};
 static readonly string[] SchlagNamen={"schlag","angriff","attacke","hieb"};
 static readonly string[] TodNamen={"tot","tod","sterben"};

 // Materialslots: 0 dunkles Eisen, 1 Eisenkante, 2 Glut, 3 Schlacke, 4 Stoff/Leder.
 Material[] palette;
 Material eisenDunkel,eisenKante,glut,schlacke,kleid;
 readonly List<Material> eigeneStoffe=new List<Material>();
 readonly List<Mesh> netze=new List<Mesh>();
 readonly List<Vector3[]> eckpunkte=new List<Vector3[]>();
 readonly List<MeshRenderer> alleRenderer=new List<MeshRenderer>();
 Transform wurzel,koerper,becken,rumpf,kopf,oberR,unterR,oberL,unterL,hammer,osR,usR,fussR,osL,usL,fussL;
 int figurId,dreiecke;
 float todZeit;
 bool warTot,entsorgt;
 string phase="ruhe";

 public Schlackenwacht(Transform eltern,NetzFigur n,Material stoff,Material metall){
  figurId=n!=null?n.id:0;
  eisenDunkel=Klon(metall,"Schlackenwacht · Dunkles Eisen",new Color(.115f,.11f,.12f,1f),.34f,.82f,false,Color.black);
  eisenKante=Klon(metall,"Schlackenwacht · Eisenkante",new Color(.32f,.30f,.265f,1f),.42f,.88f,false,Color.black);
  glut=Klon(metall,"Schlackenwacht · Glut",new Color(1f,.34f,.06f,1f),.16f,.10f,true,new Color(2.8f,.62f,.08f,1f));
  schlacke=Klon(stoff,"Schlackenwacht · Schlacke",new Color(.075f,.068f,.06f,1f),.30f,.15f,false,Color.black);
  kleid=Klon(stoff,"Schlackenwacht · Stoff",new Color(.05f,.045f,.04f,1f),.08f,0f,false,Color.black);
  palette=new Material[]{eisenDunkel,eisenKante,glut,schlacke,kleid};

  var go=new GameObject("Schlackenwacht "+(n!=null&&!string.IsNullOrEmpty(n.name)?n.name:figurId.ToString(CultureInfo.InvariantCulture)));
  go.layer=FigurEbene;
  wurzel=go.transform;
  if(eltern!=null)wurzel.SetParent(eltern,false);
  wurzel.localPosition=Vector3.zero;wurzel.localRotation=Quaternion.identity;wurzel.localScale=Vector3.one;
  koerper=Leer("Koerper",wurzel);

  becken=Teil("Becken",koerper,new Vector3(0f,HueftHoehe,0f),BaueBecken());
  rumpf=Teil("Rumpf",becken,new Vector3(0f,.14f,0f),BaueRumpf());
  kopf=Teil("Kopf",rumpf,new Vector3(0f,.655f,0f),BaueKopf());
  oberR=Teil("OberarmR",rumpf,new Vector3(.36f,.54f,0f),BaueOberarm(true));
  unterR=Teil("UnterarmR",oberR,new Vector3(0f,-ArmOber,0f),BaueUnterarm(true));
  oberL=Teil("OberarmL",rumpf,new Vector3(-.36f,.54f,0f),BaueOberarm(false));
  unterL=Teil("UnterarmL",oberL,new Vector3(0f,-ArmOber,0f),BaueUnterarm(false));
  hammer=Teil("Hammer",koerper,Vector3.zero,BaueHammer());
  osR=Teil("OberschenkelR",becken,new Vector3(HueftBreite,-.02f,0f),BaueOberschenkel(true));
  usR=Teil("UnterschenkelR",osR,new Vector3(0f,-BeinOber,0f),BaueUnterschenkel(true));
  fussR=Teil("FussR",usR,new Vector3(0f,-BeinUnter,0f),BaueFuss(true));
  osL=Teil("OberschenkelL",becken,new Vector3(-HueftBreite,-.02f,0f),BaueOberschenkel(false));
  usL=Teil("UnterschenkelL",osL,new Vector3(0f,-BeinOber,0f),BaueUnterschenkel(false));
  fussL=Teil("FussL",usL,new Vector3(0f,-BeinUnter,0f),BaueFuss(false));

  Tick("ruhe",0f,0f,0f,0f);
 }

 // ---------------------------------------------------------------- oeffentliche API
 public Transform Wurzel{get{return wurzel;}}
 public bool Entsorgt{get{return entsorgt;}}
 public bool Bereit{get{return !entsorgt&&wurzel!=null;}}
 public int FigurId{get{return figurId;}}
 public int RendererAnzahl{get{return alleRenderer!=null?alleRenderer.Count:0;}}
 public int Dreiecke{get{return dreiecke;}}
 public string Phase{get{return phase;}}

 // ---------------------------------------------------------------- Material und Meshes
 static Shader FindeShader(){
  string[] namen={"Standard","Universal Render Pipeline/Lit","Legacy Shaders/Diffuse","Sprites/Default","Unlit/Color","Unlit/Texture"};
  for(int i=0;i<namen.Length;i++){
   Shader s=Shader.Find(namen[i]);
   if(s!=null&&s.isSupported)return s;
  }
  return null;
 }

 Material Klon(Material vorlage,string name,Color farbe,float glanz,float metall,bool leuchten,Color emission){
  Material m;
  if(vorlage!=null)m=new Material(vorlage);
  else{
   Shader sh=FindeShader();
   if(sh==null)throw new InvalidOperationException("Schlackenwacht: kein Shader fuer Materialvorlage verfuegbar");
   m=new Material(sh);
  }
  m.name=name;
  if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
  if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",farbe);
  if(m.HasProperty("_Dye"))m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,1f));
  if(m.HasProperty("_Param")){
   Vector4 p=m.GetVector("_Param");p.x=Mathf.Clamp01(metall);p.y=Mathf.Clamp01(1f-glanz*.5f);m.SetVector("_Param",p);
  }
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",Mathf.Clamp01(glanz));
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",Mathf.Clamp01(glanz));
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",Mathf.Clamp01(metall));
  if(leuchten&&m.HasProperty("_EmissionColor")){m.SetColor("_EmissionColor",emission);m.EnableKeyword("_EMISSION");}
  eigeneStoffe.Add(m);
  return m;
 }

 static Transform Leer(string name,Transform parent){
  var go=new GameObject(name);go.layer=FigurEbene;go.transform.SetParent(parent,false);return go.transform;
 }

 Transform Teil(string name,Transform parent,Vector3 pos,Bau bau){
  var go=new GameObject(name);go.layer=FigurEbene;
  var t=go.transform;t.SetParent(parent,false);t.localPosition=pos;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;
  Material[] mats;
  Mesh mesh=bau.Fertig("Schlackenwacht "+name,palette,out mats);
  netze.Add(mesh);
  eckpunkte.Add(mesh.vertices);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  var mr=go.AddComponent<MeshRenderer>();
  mr.sharedMaterials=mats;
  mr.lightProbeUsage=LightProbeUsage.Off;
  mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
  mr.shadowCastingMode=ShadowCastingMode.On;
  mr.receiveShadows=true;
  alleRenderer.Add(mr);
  dreiecke+=bau.Anzahl;
  return t;
 }

 sealed class Bau {
  public readonly List<Vector3> V=new List<Vector3>();
  public readonly List<Vector3> N=new List<Vector3>();
  public readonly List<Vector2> UV=new List<Vector2>();
  readonly List<int>[] T;
  public int Slot;
  public Bau(){T=new List<int>[5];for(int i=0;i<5;i++)T[i]=new List<int>();}
  public int Anzahl{get{int n=0;for(int i=0;i<T.Length;i++)n+=T[i].Count/3;return n;}}
  int Ecke(Vector3 p,Vector3 n){
   V.Add(p);N.Add(n.sqrMagnitude<1e-10f?Vector3.up:n.normalized);UV.Add(new Vector2(p.x+p.z,p.y));return V.Count-1;
  }
  void Tri(int a,int b,int c,Vector3 nn){
   if(a==b||b==c||a==c)return;
   Vector3 cr=Vector3.Cross(V[b]-V[a],V[c]-V[a]);
   if(cr.sqrMagnitude<1e-12f)return;
   if(Vector3.Dot(cr,nn)<0f){int t=b;b=c;c=t;}
   T[Slot].Add(a);T[Slot].Add(b);T[Slot].Add(c);
  }
  void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 nn){
   int i0=Ecke(a,nn),i1=Ecke(b,nn),i2=Ecke(c,nn),i3=Ecke(d,nn);
   Tri(i0,i1,i2,nn);Tri(i0,i2,i3,nn);
  }
  public void Ellipsoid(Vector3 c,Vector3 r,int seg,int ring){Ellipsoid(c,r,seg,ring,Quaternion.identity);}
  public void Ellipsoid(Vector3 c,Vector3 r,int seg,int ring,Quaternion q){
   int start=V.Count;
   for(int i=0;i<=ring;i++){
    float ph=PI*i/ring,cy=Cos(ph),sy=Sin(ph);
    for(int j=0;j<seg;j++){
     float th=2f*PI*j/seg;
     Vector3 d=new Vector3(sy*Cos(th),cy,sy*Sin(th));
     Vector3 p=new Vector3(d.x*r.x,d.y*r.y,d.z*r.z);
     Vector3 n=new Vector3(d.x/Max(r.x,1e-5f),d.y/Max(r.y,1e-5f),d.z/Max(r.z,1e-5f));
     Ecke(c+q*p,q*n);
    }
   }
   for(int i=0;i<ring;i++)for(int j=0;j<seg;j++){
    int j2=(j+1)%seg;
    int a=start+i*seg+j,b=start+i*seg+j2,c2=start+(i+1)*seg+j,d=start+(i+1)*seg+j2;
    Tri(a,b,d,N[a]+N[b]+N[d]);Tri(a,d,c2,N[a]+N[d]+N[c2]);
   }
  }
  public void Rohr(Vector3 a,Vector3 b,float ra,float rb,int seiten,bool kappen){
   Vector3 achse=b-a;float l=achse.magnitude;if(l<1e-6f)return;
   Vector3 az=achse/l;Vector3 hilf=Abs(az.y)<.9f?Vector3.up:Vector3.right;
   Vector3 x=Vector3.Cross(az,hilf).normalized,y=Vector3.Cross(az,x).normalized;
   int start=V.Count;
   for(int k=0;k<seiten;k++){
    float w=2f*PI*k/seiten;Vector3 rad=x*Cos(w)+y*Sin(w);
    Ecke(a+rad*ra,rad);Ecke(b+rad*rb,rad);
   }
   for(int k=0;k<seiten;k++){
    int k2=(k+1)%seiten;
    int a0=start+2*k,b0=a0+1,a1=start+2*k2,b1=a1+1;
    Vector3 nn=N[a0]+N[b0]+N[a1]+N[b1];
    Tri(a0,a1,b0,nn);Tri(a1,b1,b0,nn);
   }
   if(kappen){
    int ca=Ecke(a,-az);
    for(int k=0;k<seiten;k++){
     int k2=(k+1)%seiten;
     float w=2f*PI*k/seiten,w2=2f*PI*k2/seiten;
     int pa=Ecke(a+(x*Cos(w)+y*Sin(w))*ra,-az);
     int pb=Ecke(a+(x*Cos(w2)+y*Sin(w2))*ra,-az);
     Tri(ca,pb,pa,-az);
    }
    int cb=Ecke(b,az);
    for(int k=0;k<seiten;k++){
     int k2=(k+1)%seiten;
     float w=2f*PI*k/seiten,w2=2f*PI*k2/seiten;
     int qa=Ecke(b+(x*Cos(w)+y*Sin(w))*rb,az);
     int qb=Ecke(b+(x*Cos(w2)+y*Sin(w2))*rb,az);
     Tri(cb,qa,qb,az);
    }
   }
  }
  public void Balken(Vector3 c,Vector3 h,float b,Quaternion q){
   b=Min(b,Min(h.x,h.z)*.45f);b=Min(b,h.y*.45f);if(b<.001f)b=.001f;
   float[] ys={-h.y,-h.y+b,h.y-b,h.y};
   Vector3[][] ring=new Vector3[4][];
   for(int lvl=0;lvl<4;lvl++){
    bool ende=lvl==0||lvl==3;
    float ax=Max(.002f,h.x-(ende?b:0f)),az=Max(.002f,h.z-(ende?b:0f));
    float cut=Min(b,ende?b*.5f:b);cut=Min(cut,Min(ax,az)*.6f);
    float y=ys[lvl];
    ring[lvl]=new Vector3[]{
     new Vector3(ax,y,az-cut),new Vector3(ax-cut,y,az),new Vector3(-ax+cut,y,az),new Vector3(-ax,y,az-cut),
     new Vector3(-ax,y,-az+cut),new Vector3(-ax+cut,y,-az),new Vector3(ax-cut,y,-az),new Vector3(ax,y,-az+cut)
    };
   }
   for(int lvl=0;lvl<3;lvl++)for(int k=0;k<8;k++){
    int k2=(k+1)%8;
    Vector3 a=ring[lvl][k],b2=ring[lvl][k2],c3=ring[lvl+1][k2],d3=ring[lvl+1][k];
    Vector3 fc=(a+b2+c3+d3)*.25f;
    Vector3 cr=Vector3.Cross(b2-a,d3-a);
    if(Vector3.Dot(cr,fc)<0f)cr=-cr;
    if(cr.sqrMagnitude<1e-12f)continue;
    Vector3 nn=q*cr.normalized;
    Quad(c+q*a,c+q*b2,c+q*c3,c+q*d3,nn);
   }
   Vector3[] bot=ring[0],top=ring[3];
   Vector3 nUnten=q*Vector3.down,nOben=q*Vector3.up;
   int ib=Ecke(c+q*bot[0],nUnten);
   for(int k=1;k<7;k++){
    int ia=Ecke(c+q*bot[k],nUnten),ib2=Ecke(c+q*bot[k+1],nUnten);
    Tri(ib,ia,ib2,nUnten);
   }
   int it=Ecke(c+q*top[0],nOben);
   for(int k=1;k<7;k++){
    int ia=Ecke(c+q*top[k],nOben),ib2=Ecke(c+q*top[k+1],nOben);
    Tri(it,ia,ib2,nOben);
   }
  }
  public Mesh Fertig(string name,Material[] farben,out Material[] mats){
   var m=new Mesh();m.name=name;
   m.SetVertices(V);m.SetNormals(N);m.SetUVs(0,UV);
   var used=new List<int>();
   for(int i=0;i<T.Length;i++)if(T[i].Count>0)used.Add(i);
   m.subMeshCount=used.Count;
   for(int i=0;i<used.Count;i++)m.SetTriangles(T[used[i]],i);
   m.RecalculateBounds();
   mats=new Material[used.Count];
   for(int i=0;i<used.Count;i++)mats[i]=farben[used[i]];
   return m;
  }
 }

 static void Kugel(Bau b,int slot,float x,float y,float z,float rx,float ry,float rz,int seg,int ring){
  b.Slot=slot;b.Ellipsoid(new Vector3(x,y,z),new Vector3(rx,ry,rz),seg,ring);
 }
 static void KugelDreh(Bau b,int slot,Vector3 c,Vector3 r,int seg,int ring,Quaternion q){
  b.Slot=slot;b.Ellipsoid(c,r,seg,ring,q);
 }
 static void Stab(Bau b,int slot,Vector3 a,Vector3 c,float ra,float rb,int seiten,bool kappen){
  b.Slot=slot;b.Rohr(a,c,ra,rb,seiten,kappen);
 }
 static void Klotz(Bau b,int slot,Vector3 c,Vector3 h,float bevel){
  b.Slot=slot;b.Balken(c,h,bevel,Quaternion.identity);
 }

 // ---------------------------------------------------------------- eigene Meshes
 static Bau BaueBecken(){
  var b=new Bau();
  Kugel(b,4,0f,.0f,0f,.24f,.17f,.19f,10,5);            // gepolstertes Becken
  Kugel(b,1,0f,.095f,0f,.265f,.042f,.208f,10,4);       // Eisengurt
  Kugel(b,1,0f,.095f,.205f,.058f,.055f,.03f,8,3);      // Schnalle
  Kugel(b,2,0f,.095f,.232f,.026f,.028f,.016f,6,3);     // Glutkern der Schnalle
  Kugel(b,0,0f,-.09f,.185f,.105f,.215f,.045f,8,4);     // langer Fronttafeln
  Kugel(b,0,.155f,-.08f,.155f,.095f,.195f,.05f,8,4);
  Kugel(b,0,-.16f,-.105f,.15f,.095f,.225f,.05f,8,4);
  Kugel(b,0,.245f,-.03f,.02f,.06f,.15f,.135f,8,4);     // rechte Hueftplatte
  Kugel(b,0,-.255f,-.06f,.015f,.065f,.215f,.145f,8,4); // lange linke Hueftplatte
  Kugel(b,4,0f,-.09f,-.185f,.145f,.19f,.05f,8,4);      // Rueckenschurz
  Kugel(b,2,0f,-.05f,.232f,.011f,.10f,.012f,6,3);      // Glutriss vorn
  Kugel(b,3,-.25f,-.22f,.09f,.05f,.07f,.05f,6,3);      // Schlackenkruste links
  Kugel(b,3,-.20f,-.18f,.15f,.03f,.05f,.035f,6,3);
  return b;
 }

 static Bau BaueRumpf(){
  var b=new Bau();
  Kugel(b,4,0f,.29f,0f,.285f,.35f,.195f,10,5);          // Unterkleid
  Kugel(b,0,0f,.365f,.035f,.345f,.30f,.255f,12,6);     // Brustpanzer
  Kugel(b,0,0f,.50f,.02f,.30f,.17f,.225f,10,4);        // obere Brustplatte
  Kugel(b,1,0f,.36f,.265f,.055f,.285f,.065f,8,4);      // Mittelgrat
  Kugel(b,0,0f,.20f,.03f,.285f,.078f,.215f,10,4);      // geschichtete Bauchlamellen
  Kugel(b,1,0f,.125f,.025f,.27f,.07f,.205f,10,4);
  Kugel(b,0,0f,.055f,.02f,.255f,.065f,.195f,10,4);
  Kugel(b,0,0f,.42f,-.115f,.295f,.25f,.165f,10,4);     // Rueckenplatte
  Kugel(b,2,0f,.43f,-.275f,.032f,.16f,.022f,6,3);      // Glutriss am Ruecken
  Kugel(b,1,0f,.585f,.005f,.255f,.08f,.205f,10,4);     // Kragen
  KugelDreh(b,2,new Vector3(.08f,.37f,.28f),new Vector3(.013f,.13f,.012f),6,3,Quaternion.Euler(0f,0f,12f));
  Kugel(b,2,.13f,.24f,.235f,.012f,.065f,.012f,6,3);
  Kugel(b,2,-.10f,.335f,.255f,.011f,.10f,.012f,6,3);
  Kugel(b,2,-.17f,.21f,.215f,.010f,.055f,.011f,6,3);
  Kugel(b,2,.02f,.50f,.24f,.05f,.012f,.012f,6,3);
  Kugel(b,3,-.265f,.455f,.11f,.07f,.075f,.07f,6,3);    // Schlacke auf linker Schulter
  Kugel(b,3,-.30f,.36f,.09f,.05f,.06f,.05f,6,3);
  Kugel(b,3,-.22f,.53f,.02f,.06f,.05f,.06f,6,3);
  return b;
 }

 static Bau BaueKopf(){
  var b=new Bau();
  Kugel(b,4,0f,.035f,0f,.115f,.085f,.115f,8,4);        // Hals
  Kugel(b,0,0f,.155f,.005f,.165f,.155f,.185f,12,6);    // Helmdom
  Kugel(b,1,0f,.115f,.135f,.14f,.115f,.095f,10,4);     // Visierplatte
  Kugel(b,2,0f,.155f,.218f,.105f,.016f,.026f,8,3);     // Glutspalt des Visiers
  Kugel(b,0,0f,.192f,.203f,.132f,.036f,.05f,8,3);      // Brauenrand
  Kugel(b,0,.112f,.085f,.152f,.05f,.075f,.075f,6,3);   // Wangenplatten
  Kugel(b,0,-.112f,.085f,.152f,.05f,.075f,.075f,6,3);
  Kugel(b,1,0f,.298f,-.02f,.032f,.022f,.15f,8,3);      // niedriger Kamm
  Kugel(b,0,-.055f,.105f,.225f,.012f,.04f,.02f,6,3);   // Atemgitter
  Kugel(b,0,0f,.105f,.225f,.012f,.04f,.02f,6,3);
  Kugel(b,0,.055f,.105f,.225f,.012f,.04f,.02f,6,3);
  Kugel(b,1,-.15f,.20f,0f,.05f,.055f,.055f,6,3);       // Hornsockel links
  Stab(b,1,new Vector3(-.15f,.21f,0f),new Vector3(-.27f,.235f,.025f),.042f,.034f,5,false);
  Stab(b,1,new Vector3(-.27f,.235f,.025f),new Vector3(-.35f,.265f,.065f),.034f,.022f,5,false);
  Stab(b,1,new Vector3(-.35f,.265f,.065f),new Vector3(-.39f,.285f,.10f),.022f,.007f,5,false);
  Kugel(b,1,.15f,.20f,0f,.052f,.055f,.055f,6,3);       // kuerzerer rechter Hornstumpf
  Stab(b,1,new Vector3(.14f,.205f,0f),new Vector3(.245f,.225f,.035f),.044f,.032f,5,false);
  Stab(b,1,new Vector3(.245f,.225f,.035f),new Vector3(.295f,.24f,.10f),.032f,.012f,5,false);
  Kugel(b,3,.13f,.06f,.11f,.065f,.06f,.075f,6,3);      // Schlacke an rechter Schlaefe
  Kugel(b,3,.16f,.0f,.09f,.04f,.065f,.045f,6,3);
  return b;
 }

 static Bau BaueOberarm(bool rechts){
  var b=new Bau();
  if(rechts){
   Kugel(b,4,0f,0f,0f,.115f,.11f,.12f,8,4);           // Schulterpolster
   Kugel(b,0,.025f,.025f,0f,.165f,.12f,.175f,10,5);   // Hauptschulterplatte
   Kugel(b,0,.065f,-.075f,0f,.135f,.085f,.155f,8,4);// zweite Lamelle
   Kugel(b,1,.16f,.01f,0f,.04f,.115f,.145f,6,3);      // Aussenkante
   Kugel(b,2,.10f,.03f,.12f,.012f,.06f,.012f,6,3);    // Glutriss
   Kugel(b,0,0f,-.185f,0f,.105f,.155f,.115f,8,4);     // Oberarmschiene
   Kugel(b,2,.04f,-.23f,.095f,.011f,.055f,.02f,6,3);
   Kugel(b,1,.02f,-.08f,.10f,.09f,.08f,.06f,6,3);
  }else{
   Kugel(b,4,0f,0f,0f,.115f,.11f,.12f,8,4);
   Kugel(b,0,-.035f,.03f,0f,.19f,.13f,.19f,10,5);     // ueberbaute linke Schulter
   Kugel(b,1,-.07f,.095f,0f,.15f,.07f,.165f,8,4);     // Deckplatte
   Kugel(b,0,-.075f,-.085f,0f,.14f,.085f,.16f,8,4);
   Kugel(b,0,-.205f,-.02f,0f,.05f,.155f,.165f,8,4);   // Aussenplatte
   Kugel(b,1,-.225f,.01f,.03f,.062f,.062f,.062f,6,4); // Hornbosse
   Stab(b,1,new Vector3(-.22f,.02f,.02f),new Vector3(-.285f,.10f,.045f),.045f,.036f,5,false);
   Stab(b,1,new Vector3(-.285f,.10f,.045f),new Vector3(-.32f,.19f,.08f),.036f,.024f,5,false);
   Stab(b,1,new Vector3(-.32f,.19f,.08f),new Vector3(-.315f,.255f,.13f),.024f,.008f,5,false);
   Kugel(b,2,-.25f,.04f,.08f,.022f,.065f,.022f,6,3);  // Glut unter dem Horn
   Kugel(b,0,0f,-.185f,0f,.11f,.16f,.12f,8,4);
   Kugel(b,3,-.10f,-.09f,.09f,.055f,.07f,.05f,6,3);   // Schlacke
   Kugel(b,3,-.055f,-.21f,.10f,.04f,.05f,.035f,6,3);
  }
  return b;
 }

 static Bau BaueUnterarm(bool rechts){
  var b=new Bau();
  if(rechts){
   Kugel(b,1,0f,0f,0f,.105f,.095f,.115f,8,4);          // Ellenbogen
   Kugel(b,0,0f,-.155f,0f,.10f,.155f,.11f,8,4);       // Unterarmschiene
   Kugel(b,1,.055f,-.16f,0f,.055f,.13f,.10f,6,4);     // Aussenkante
   Kugel(b,0,0f,-.32f,0f,.078f,.075f,.085f,8,4);      // Panzerhandschuh
   Kugel(b,0,0f,-.335f,.055f,.07f,.042f,.035f,6,3);   // Finger ueber dem Griff
   Kugel(b,0,-.05f,-.30f,.045f,.03f,.055f,.032f,6,3); // Daumen innen
   Kugel(b,2,.075f,-.12f,.06f,.01f,.07f,.018f,6,3);
  }else{
   Kugel(b,0,0f,0f,0f,.11f,.095f,.115f,8,4);
   Kugel(b,1,-.075f,0f,0f,.05f,.075f,.075f,6,3);
   Kugel(b,0,0f,-.155f,0f,.105f,.155f,.115f,8,4);
   Kugel(b,1,-.055f,-.16f,0f,.055f,.13f,.10f,6,4);
   Kugel(b,0,0f,-.32f,0f,.08f,.075f,.085f,8,4);
   Kugel(b,0,0f,-.335f,.055f,.072f,.042f,.035f,6,3);
   Kugel(b,0,.052f,-.30f,.045f,.03f,.055f,.032f,6,3);
   Kugel(b,2,-.075f,-.12f,.06f,.01f,.07f,.018f,6,3);
   Kugel(b,3,-.06f,-.10f,-.04f,.045f,.06f,.05f,6,3);
  }
  return b;
 }

 static Bau BaueHammer(){
  var b=new Bau();
  Stab(b,4,new Vector3(0f,-.24f,0f),new Vector3(0f,.80f,0f),.028f,.028f,8,true); // Schaft
  Kugel(b,4,0f,-.02f,0f,.045f,.105f,.045f,8,4);        // Griffwicklung
  Kugel(b,1,0f,-.265f,0f,.055f,.05f,.055f,6,4);        // Knauf
  Kugel(b,1,0f,.73f,0f,.052f,.035f,.052f,8,3);         // Zwinge unter dem Kopf
  Klotz(b,0,new Vector3(0f,.86f,0f),new Vector3(.215f,.082f,.09f),.035f); // schwerer Kopf
  Kugel(b,1,.22f,.86f,0f,.038f,.092f,.098f,6,3);       // Schlagflaechen
  Kugel(b,1,-.22f,.86f,0f,.038f,.092f,.098f,6,3);
  Kugel(b,2,0f,.86f,.095f,.10f,.02f,.018f,6,3);        // Glutrisse im Kopf
  Kugel(b,2,.10f,.862f,-.095f,.085f,.018f,.018f,6,3);
  Kugel(b,3,-.11f,.925f,.02f,.055f,.035f,.05f,6,3);    // angeschmolzene Schlacke
  Kugel(b,3,.06f,.815f,-.085f,.06f,.04f,.04f,6,3);
  return b;
 }

 static Bau BaueOberschenkel(bool rechts){
  var b=new Bau();
  Kugel(b,4,0f,-.21f,0f,.135f,.25f,.15f,8,4);          // Beinkleid
  Kugel(b,0,.02f,-.205f,.03f,.137f,.215f,.148f,8,4);   // Diechling
  if(rechts){
   Kugel(b,1,.085f,-.10f,0f,.085f,.16f,.13f,6,4);
   Kugel(b,1,0f,-.42f,.085f,.10f,.10f,.092f,8,4);      // Kniekappe
   Kugel(b,1,.09f,-.42f,.03f,.035f,.07f,.07f,6,3);     // Kniefluegel aussen
   Kugel(b,2,.105f,-.23f,.095f,.012f,.08f,.02f,6,3);
   Kugel(b,0,0f,-.15f,.145f,.09f,.13f,.06f,6,3);
  }else{
   Kugel(b,1,-.085f,-.10f,0f,.085f,.16f,.13f,6,4);
   Kugel(b,1,0f,-.42f,.085f,.10f,.10f,.092f,8,4);
   Kugel(b,1,-.09f,-.42f,.03f,.035f,.07f,.07f,6,3);
   Kugel(b,2,-.105f,-.23f,.095f,.012f,.08f,.02f,6,3);
   Kugel(b,0,0f,-.15f,.145f,.09f,.13f,.06f,6,3);
   Kugel(b,3,-.09f,-.12f,.07f,.05f,.08f,.055f,6,3);    // Schlacke am linken Oberschenkel
  }
  return b;
 }

 static Bau BaueUnterschenkel(bool rechts){
  var b=new Bau();
  Kugel(b,4,0f,-.205f,0f,.11f,.22f,.125f,8,4);         // Beinkleid
  Kugel(b,0,0f,-.21f,.02f,.12f,.21f,.135f,8,4);        // Beinschiene
  Kugel(b,1,0f,-.20f,.115f,.042f,.185f,.038f,6,4);     // Schienengrat
  Kugel(b,0,0f,-.16f,-.055f,.095f,.16f,.09f,6,4);      // Wadenplatte
  Kugel(b,1,0f,-.38f,0f,.105f,.04f,.115f,8,3);         // Knöchelring
  if(rechts){
   Kugel(b,2,.07f,-.23f,.07f,.01f,.09f,.018f,6,3);
   Kugel(b,3,.085f,-.10f,-.03f,.05f,.08f,.06f,6,3);
  }else{
   Kugel(b,2,-.07f,-.23f,.07f,.01f,.09f,.018f,6,3);
   Kugel(b,1,-.075f,-.15f,.02f,.05f,.12f,.09f,6,3);
  }
  return b;
 }

 static Bau BaueFuss(bool rechts){
  var b=new Bau();
  Klotz(b,0,new Vector3(0f,-.105f,.075f),new Vector3(.105f,.015f,.195f),.012f); // flache Sohle, unten y=-.12
  Kugel(b,0,0f,-.06f,.075f,.10f,.06f,.175f,10,4);      // Spann
  Kugel(b,1,0f,-.065f,.205f,.10f,.055f,.078f,8,4);     // Zehenkappe
  Kugel(b,0,0f,-.055f,-.055f,.085f,.065f,.065f,6,4);   // Ferse
  Kugel(b,2,rechts?.07f:-.07f,-.02f,.06f,.012f,.04f,.018f,6,3);
  return b;
 }

 // ---------------------------------------------------------------- Pose und IK
 struct Pose {
  public Vector3 bPos,hamPos;
  public Quaternion bRot,tLocal,hLocal,hamRot,armLO,armLU;
 }
 struct IKErgebnis {
  public Vector3 ellbogen,hand;
  public Quaternion ober,unter;
 }

 static bool Ist(string aktion,string[] namen){
  if(string.IsNullOrEmpty(aktion)||namen==null)return false;
  for(int i=0;i<namen.Length;i++)if(string.Equals(aktion,namen[i],StringComparison.OrdinalIgnoreCase))return true;
  return false;
 }
 static bool Zahl(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 static float Glatt(float x){x=Clamp01(x);return x*x*(3f-2f*x);}

 static Pose Ruhepose(float zeit){
  Pose p;
  float atem=Sin(zeit*1.5f);
  p.bPos=new Vector3(0f,.98f+.004f*atem,0f);
  p.bRot=Quaternion.Euler(0f,0f,1f*Sin(zeit*.7f));
  p.tLocal=Quaternion.Euler(2f+.7f*Sin(zeit*1.25f),2.5f*Sin(zeit*.42f),.8f*Sin(zeit*.9f));
  p.hLocal=Quaternion.Euler(.8f*Sin(zeit*1.1f),-3.5f*Sin(zeit*.42f)+3f*Sin(zeit*.31f+1f),.6f*Sin(zeit*.8f));
  p.hamPos=new Vector3(.455f+.003f*Sin(zeit*.8f),1.095f+.006f*atem,.175f);
  p.hamRot=Quaternion.Euler(.8f*Sin(zeit*.9f),0f,-9f+1f*Sin(zeit*.7f));
  p.armLO=Quaternion.Euler(-3f+.8f*atem,0f,-8f);
  p.armLU=Quaternion.Euler(-14f,0f,0f);
  return p;
 }

 static Pose Gehpose(float laufZeit,float zeit){
  Pose p;
  float ph=Repeat(laufZeit/GaitDauer,1f);
  float w=2f*PI*ph;
  float bob=.018f*Cos(2f*w-.62f*PI);
  p.bPos=new Vector3(.022f*Cos(w-.6f*PI),.925f+bob,0f);
  p.bRot=Quaternion.Euler(4f+1.2f*Sin(2f*w),-5f*Cos(w),-2.2f*Sin(w));
  p.tLocal=Quaternion.Euler(4.5f+.8f*Sin(2f*w+.6f),7f*Cos(w),2.2f*Sin(w));
  p.hLocal=Quaternion.Euler(-3f+.6f*Sin(2f*w),-2.5f*Cos(w),.8f*Sin(w));
  p.hamPos=new Vector3(.455f+.010f*Sin(w),1.055f+.35f*bob+.008f*Sin(2f*w),.175f+.028f*Sin(w));
  p.hamRot=Quaternion.Euler(1.5f*Sin(2f*w),0f,-9f+1.8f*Sin(w));
  float sw=-20f*Cos(w);
  p.armLO=Quaternion.Euler(sw,0f,-7f);
  p.armLU=Quaternion.Euler(-16f-12f*Clamp01(-sw/20f),0f,0f);
  return p;
 }

 static Pose WindupPose(){
  Pose p;
  p.bPos=new Vector3(.025f,.925f,-.055f);
  p.bRot=Quaternion.Euler(-2f,6f,-2f);
  p.tLocal=Quaternion.Euler(-13f,16f,5f);
  p.hLocal=Quaternion.Euler(4f,-6f,0f);
  p.hamPos=new Vector3(.18f,1.78f,-.10f);
  p.hamRot=Quaternion.Euler(-55f,0f,-22f);
  p.armLO=Quaternion.Euler(-14f,0f,-20f);
  p.armLU=Quaternion.Euler(-30f,0f,0f);
  return p;
 }

 static Pose SchlagPose(){
  Pose p;
  p.bPos=new Vector3(0f,.86f,.10f);
  p.bRot=Quaternion.Euler(8f,-4f,-2f);
  p.tLocal=Quaternion.Euler(34f,-10f,-4f);
  p.hLocal=Quaternion.Euler(10f,6f,0f);
  p.hamPos=new Vector3(.14f,.98f,.60f);
  p.hamRot=Quaternion.Euler(131f,0f,-4f);
  p.armLO=Quaternion.Euler(-20f,0f,-18f);
  p.armLU=Quaternion.Euler(-35f,0f,0f);
  return p;
 }

 static Pose KnienPose(){
  Pose p;
  p.bPos=new Vector3(0f,.55f,-.02f);
  p.bRot=Quaternion.Euler(6f,0f,2f);
  p.tLocal=Quaternion.Euler(28f,4f,3f);
  p.hLocal=Quaternion.Euler(20f,-5f,4f);
  p.hamPos=new Vector3(.47f,.44f,.34f);
  p.hamRot=Quaternion.Euler(100f,0f,-24f);
  p.armLO=Quaternion.Euler(-12f,0f,-14f);
  p.armLU=Quaternion.Euler(-24f,0f,0f);
  return p;
 }

 static Pose LiegendPose(){
  Pose p;
  p.bPos=new Vector3(0f,.95f,0f);
  p.bRot=Quaternion.Euler(-2f,0f,2f);
  p.tLocal=Quaternion.Euler(2f,6f,3f);
  p.hLocal=Quaternion.Euler(-8f,-16f,12f);
  p.hamPos=new Vector3(.44f,1.02f,-.05f);
  p.hamRot=Quaternion.identity;
  p.armLO=Quaternion.Euler(0f,0f,-34f);
  p.armLU=Quaternion.Euler(-18f,0f,0f);
  return p;
 }

 static Pose Mische(Pose a,Pose b,float w){
  Pose p;
  p.bPos=Vector3.Lerp(a.bPos,b.bPos,w);
  p.bRot=Quaternion.Slerp(a.bRot,b.bRot,w);
  p.tLocal=Quaternion.Slerp(a.tLocal,b.tLocal,w);
  p.hLocal=Quaternion.Slerp(a.hLocal,b.hLocal,w);
  p.hamPos=Vector3.Lerp(a.hamPos,b.hamPos,w);
  p.hamRot=Quaternion.Slerp(a.hamRot,b.hamRot,w);
  p.armLO=Quaternion.Slerp(a.armLO,b.armLO,w);
  p.armLU=Quaternion.Slerp(a.armLU,b.armLU,w);
  return p;
 }

 static void StandFuss(int seite,out Vector3 ziel,out Quaternion rot){
  ziel=new Vector3(seite*.17f,FussHoehe,seite>0?.05f:-.04f);
  rot=Quaternion.Euler(0f,seite*7f,0f);
 }
 static void StandFuesse(out Vector3 zR,out Quaternion rR,out Vector3 zL,out Quaternion rL){
  StandFuss(1,out zR,out rR);StandFuss(-1,out zL,out rL);
 }
 static void FussPhase(float fp,int seite,out Vector3 ziel,out Quaternion rot){
  float x=seite*.17f;
  if(fp<Stance){
   float u=fp/Stance;
   ziel=new Vector3(x,FussHoehe,Lerp(SchrittWeite,-SchrittWeite,u));
   rot=Quaternion.Euler(0f,seite*7f,0f);
  }else{
   float u=(fp-Stance)/(1f-Stance);
   float lift=Hub*Sin(PI*u);
   float pitch=10f*Sin(PI*u)*Sin(PI*u);
   ziel=new Vector3(x,FussHoehe+lift,Lerp(-SchrittWeite,SchrittWeite,Glatt(u)));
   rot=Quaternion.Euler(pitch,seite*7f,0f);
  }
 }
 static void GehFuesse(float laufZeit,out Vector3 zR,out Quaternion rR,out Vector3 zL,out Quaternion rL){
  float ph=Repeat(laufZeit/GaitDauer,1f);
  FussPhase(ph,1,out zR,out rR);
  FussPhase(Repeat(ph+.5f,1f),-1,out zL,out rL);
 }

 static IKErgebnis LoeseIK(Vector3 schulter,Vector3 ziel,Vector3 pol,float l1,float l2){
  IKErgebnis e=new IKErgebnis();
  Vector3 d=ziel-schulter;float len=d.magnitude;
  float maxl=l1+l2-.002f,minl=Abs(l1-l2)+.002f;
  if(len<1e-5f){d=Vector3.down;len=1f;}
  if(len>maxl){ziel=schulter+d/len*maxl;len=maxl;}
  else if(len<minl){ziel=schulter+d/len*minl;len=minl;}
  Vector3 achse=(ziel-schulter)/len;
  Vector3 p=pol-Vector3.Dot(pol,achse)*achse;
  if(p.sqrMagnitude<1e-6f){p=Vector3.Cross(achse,Vector3.right);if(p.sqrMagnitude<1e-6f)p=Vector3.Cross(achse,Vector3.forward);}
  p.Normalize();
  float x=(l1*l1-l2*l2+len*len)/(2f*len);
  float h=Sqrt(Max(0f,l1*l1-x*x));
  e.ellbogen=schulter+achse*x+p*h;
  e.hand=ziel;
  e.ober=Quaternion.FromToRotation(Vector3.down,(e.ellbogen-schulter).normalized);
  e.unter=Quaternion.FromToRotation(Vector3.down,(ziel-e.ellbogen).normalized);
  return e;
 }

 void BeinLoesen(Vector3 huefte,Vector3 ziel,Vector3 pol,Quaternion fussRot,Quaternion bRot,Transform os,Transform us,Transform fuss){
  float l1=BeinOber,l2=BeinUnter;
  Vector3 d=ziel-huefte;float len=d.magnitude;
  float maxl=l1+l2-.002f,minl=Abs(l1-l2)+.002f;
  if(len<1e-5f){d=Vector3.down;len=1f;}
  if(len>maxl){ziel=huefte+d/len*maxl;len=maxl;}
  else if(len<minl){ziel=huefte+d/len*minl;len=minl;}
  Vector3 achse=(ziel-huefte)/len;
  Vector3 p=pol-Vector3.Dot(pol,achse)*achse;
  if(p.sqrMagnitude<1e-6f)p=Vector3.Cross(achse,Vector3.right);
  p.Normalize();
  float x=(l1*l1-l2*l2+len*len)/(2f*len);
  float h=Sqrt(Max(0f,l1*l1-x*x));
  Vector3 knie=huefte+achse*x+p*h;
  Quaternion qO=Quaternion.FromToRotation(Vector3.down,(knie-huefte).normalized);
  Quaternion qU=Quaternion.FromToRotation(Vector3.down,(ziel-knie).normalized);
  os.localRotation=Quaternion.Inverse(bRot)*qO;
  us.localRotation=Quaternion.Inverse(qO)*qU;
  fuss.localRotation=Quaternion.Inverse(qU)*fussRot;
 }

 static bool GriffAufStange(Vector3 schulter,Vector3 griff,Quaternion hamRot,float wunsch,float sMin,float sMax,out Vector3 ziel,out float s){
  Vector3 dir=hamRot*Vector3.up;
  Vector3 v=griff-schulter;
  float b=Vector3.Dot(v,dir);
  float len2=v.sqrMagnitude;
  float r=ArmOber+ArmUnter-.004f;
  float disc=r*r-(len2-b*b);
  if(disc<0f){ziel=griff;s=wunsch;return false;}
  float w=Sqrt(disc);
  float lo=Max(sMin,-b-w),hi=Min(sMax,-b+w);
  if(lo>hi){ziel=griff;s=wunsch;return false;}
  s=Clamp(wunsch,lo,hi);
  ziel=griff+dir*s;
  return true;
 }

 // Tiefste echte Ecke aller Posenmeshes in Koerperlage; hebt die Figur nur so weit,
 // dass waehrend des gesamten Todesverlaufs kein Vertex unter BodenZiel faellt.
 float BodenAusgleich(Quaternion qK){
  koerper.localPosition=Vector3.zero;koerper.localRotation=Quaternion.identity;
  float minY=float.MaxValue;
  Matrix4x4 zuW=wurzel.worldToLocalMatrix;
  for(int i=0;i<alleRenderer.Count;i++){
   MeshRenderer mr=alleRenderer[i];
   if(mr==null)continue;
   Matrix4x4 m=zuW*mr.transform.localToWorldMatrix;
   Vector3[] vs=i<eckpunkte.Count?eckpunkte[i]:null;
   if(vs!=null&&vs.Length>0){
    for(int k=0;k<vs.Length;k++){
     Vector3 pr=qK*m.MultiplyPoint3x4(vs[k]);
     if(pr.y<minY)minY=pr.y;
    }
   }else{
    MeshFilter mf=mr.GetComponent<MeshFilter>();
    if(mf==null||mf.sharedMesh==null)continue;
    Bounds b=mf.sharedMesh.bounds;
    for(int k=0;k<8;k++){
     Vector3 corner=new Vector3((k&1)==0?b.min.x:b.max.x,(k&2)==0?b.min.y:b.max.y,(k&4)==0?b.min.z:b.max.z);
     Vector3 pr=qK*m.MultiplyPoint3x4(corner);
     if(pr.y<minY)minY=pr.y;
    }
   }
  }
  return minY<BodenZiel?BodenZiel-minY:0f;
 }

 // ---------------------------------------------------------------- Animation
 public void Tick(string aktion,float laufZeit,float zeit,float schlagZeit,float dt){
  if(entsorgt||wurzel==null)return;
  if(!Zahl(laufZeit))laufZeit=0f;
  if(!Zahl(zeit))zeit=0f;
  if(!Zahl(schlagZeit))schlagZeit=0f;
  if(!Zahl(dt)||dt<0f)dt=0f;

  bool geht=Ist(aktion,LaufNamen),schlag=Ist(aktion,SchlagNamen),tot=Ist(aktion,TodNamen);
  if(tot){
   if(!warTot){todZeit=0f;warTot=true;}
   if(dt>0f)todZeit=Min(TodDauer,todZeit+dt);
  }else{todZeit=0f;warTot=false;}

  Pose p=new Pose();
  Vector3 fZR,fZL;Quaternion fRR,fRL;
  Quaternion kRot=Quaternion.identity;
  float linksW=0f;
  bool linksBereit=false;

  if(tot){
   StandFuesse(out fZR,out fRR,out fZL,out fRL);
   Pose rp=Ruhepose(zeit);
   if(todZeit<FallEnde){
    p=Mische(rp,KnienPose(),Glatt(todZeit/FallEnde));
   }else{
    float a=Clamp01((todZeit-FallEnde)/FallDauer);
    p=Mische(KnienPose(),LiegendPose(),Glatt(a));
    float fall=a*a;
    kRot=Quaternion.Euler(FallWinkel*fall,7f*fall,-5f*fall);
   }
   phase="tod";
  }else{
   StandFuesse(out fZR,out fRR,out fZL,out fRL);
   if(schlag){
    float t=Clamp(schlagZeit,0f,AngriffDauer);
    Pose rp=Ruhepose(zeit),wp=WindupPose(),sp=SchlagPose();
    if(t<VorbereitungEnde)p=Mische(rp,wp,Glatt(t/VorbereitungEnde));
    else if(t<KontaktZeit){float a=(t-VorbereitungEnde)/(KontaktZeit-VorbereitungEnde);p=Mische(wp,sp,a*a);}
    else p=Mische(sp,rp,Glatt((t-KontaktZeit)/(AngriffDauer-KontaktZeit)));
    phase=t<VorbereitungEnde?"vorbereitung":t<KontaktZeit?"schwung":"erholung";
    if(t<=.10f)linksW=0f;
    else if(t<.32f)linksW=Glatt((t-.10f)/.22f);
    else if(t<=.84f)linksW=1f;
    else linksW=1f-Glatt((t-.84f)/.09f);
    linksBereit=true;
   }else if(geht){
    p=Gehpose(laufZeit,zeit);
    GehFuesse(laufZeit,out fZR,out fRR,out fZL,out fRL);
    phase="lauf";
   }else{
    p=Ruhepose(zeit);
    phase="ruhe";
   }
  }

  becken.localPosition=p.bPos;becken.localRotation=p.bRot;
  rumpf.localRotation=p.tLocal;kopf.localRotation=p.hLocal;
  Vector3 taille=p.bPos+p.bRot*rumpf.localPosition;
  Quaternion tRoot=p.bRot*p.tLocal;
  Vector3 schR=taille+tRoot*oberR.localPosition;
  Vector3 schL=taille+tRoot*oberL.localPosition;

  Vector3 huefteR=p.bPos+p.bRot*osR.localPosition;
  Vector3 huefteL=p.bPos+p.bRot*osL.localPosition;
  BeinLoesen(huefteR,fZR,new Vector3(.15f,0f,1f),fRR,p.bRot,osR,usR,fussR);
  BeinLoesen(huefteL,fZL,new Vector3(-.15f,0f,1f),fRL,p.bRot,osL,usL,fussL);

  IKErgebnis ikR=LoeseIK(schR,p.hamPos,new Vector3(.75f,-.25f,-.55f),ArmOber,ArmUnter);
  oberR.localRotation=Quaternion.Inverse(tRoot)*ikR.ober;
  unterR.localRotation=Quaternion.Inverse(ikR.ober)*ikR.unter;
  Vector3 handR=ikR.hand;
  hammer.localPosition=handR;hammer.localRotation=p.hamRot;

  if(linksBereit&&linksW>0f){
   Vector3 zielL;float sL;
   if(GriffAufStange(schL,handR,p.hamRot,-.14f,-.21f,.02f,out zielL,out sL)){
    IKErgebnis ikL=LoeseIK(schL,zielL,new Vector3(-.75f,-.25f,-.55f),ArmOber,ArmUnter);
    Quaternion qUfk=tRoot*p.armLO;
    Quaternion qFfk=tRoot*p.armLO*p.armLU;
    Quaternion qU=Quaternion.Slerp(qUfk,ikL.ober,linksW);
    Quaternion qF=Quaternion.Slerp(qFfk,ikL.unter,linksW);
    oberL.localRotation=Quaternion.Inverse(tRoot)*qU;
    unterL.localRotation=Quaternion.Inverse(qU)*qF;
   }else{
    oberL.localRotation=p.armLO;unterL.localRotation=p.armLU;
   }
  }else{
   oberL.localRotation=p.armLO;unterL.localRotation=p.armLU;
  }

  if(tot){
   float lift=BodenAusgleich(kRot);
   koerper.localRotation=kRot;koerper.localPosition=new Vector3(0f,lift,0f);
  }else{
   koerper.localPosition=Vector3.zero;koerper.localRotation=Quaternion.identity;
  }
 }

 // ---------------------------------------------------------------- Aufraeumen
 static void Zerstoere(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  if(wurzel!=null){wurzel.gameObject.SetActive(false);wurzel.SetParent(null,false);Zerstoere(wurzel.gameObject);}
  wurzel=null;koerper=null;becken=null;rumpf=null;kopf=null;oberR=null;unterR=null;oberL=null;unterL=null;
  hammer=null;osR=null;usR=null;fussR=null;osL=null;usL=null;fussL=null;
  for(int i=0;i<netze.Count;i++)Zerstoere(netze[i]);netze.Clear();eckpunkte.Clear();
  for(int i=0;i<eigeneStoffe.Count;i++)Zerstoere(eigeneStoffe[i]);eigeneStoffe.Clear();
  alleRenderer.Clear();
  palette=null;eisenDunkel=null;eisenKante=null;glut=null;schlacke=null;kleid=null;
  dreiecke=0;todZeit=0f;warTot=false;phase="aus";
 }

 // ---------------------------------------------------------------- eigener Pruefeinstieg
 static void Erwarte(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Schlackenwacht D44: "+was);
 }

 static string Zustand(Schlackenwacht w){
  var sb=new StringBuilder();
  Transform[] ts={w.koerper,w.becken,w.rumpf,w.kopf,w.oberR,w.unterR,w.oberL,w.unterL,w.hammer,w.osR,w.usR,w.fussR,w.osL,w.usL,w.fussL};
  for(int i=0;i<ts.Length;i++){
   Transform t=ts[i];if(t==null)continue;
   Vector3 p=t.localPosition;Quaternion q=t.localRotation;
   sb.Append(p.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(p.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(p.z.ToString("R",CultureInfo.InvariantCulture)).Append(';');
   sb.Append(q.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(q.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(q.z.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(q.w.ToString("R",CultureInfo.InvariantCulture)).Append('|');
  }
  return sb.ToString();
 }

 // Nur für die Messung. Gedrehte Renderer-Hüllen können leere Ecken unter dem
 // Boden haben. Hier messen wir alle Punkte des tatsächlich sichtbaren Netzes.
 static Bounds NetzGrenzen(Schlackenwacht w){
  var meshes=w.wurzel.GetComponentsInChildren<MeshFilter>(false);
  bool erste=true;Bounds b=new Bounds();
  foreach(var mf in meshes){
    var r=mf.GetComponent<MeshRenderer>();if(!r||!r.enabled||r.forceRenderingOff||!mf.sharedMesh)continue;
    var m=mf.transform.localToWorldMatrix;
    foreach(var v in mf.sharedMesh.vertices){
       var p=m.MultiplyPoint3x4(v);
       if(erste){b=new Bounds(p,Vector3.zero);erste=false;}else b.Encapsulate(p);
    }
  }
  Erwarte(!erste,"Kein sichtbares Netz in der Prüfszene");
  return b;
 }
 static Bounds GesamtBounds(Schlackenwacht w){
  bool erste=true;Bounds b=new Bounds();
  for(int i=0;i<w.alleRenderer.Count;i++){
   MeshRenderer r=w.alleRenderer[i];if(r==null)continue;
   if(erste){b=r.bounds;erste=false;}else b.Encapsulate(r.bounds);
  }
  return b;
 }

 static Vector3 HandWelt(Transform unter){return unter.TransformPoint(new Vector3(0f,-ArmUnter,0f));}
 static Vector3 HammerKopfWelt(Schlackenwacht w){return w.hammer.TransformPoint(new Vector3(0f,.86f,0f));}

 static bool MaterialienStabil(Schlackenwacht w,Material[][] snap){
  if(snap==null||w.alleRenderer.Count!=snap.Length)return false;
  for(int i=0;i<snap.Length;i++){
   Material[] ms=w.alleRenderer[i].sharedMaterials;
   if(ms==null||ms.Length!=snap[i].Length)return false;
   for(int k=0;k<ms.Length;k++)if(!object.ReferenceEquals(ms[k],snap[i][k]))return false;
  }
  return true;
 }

 public static string Pruefen(){
  GameObject buehne=new GameObject("Schlackenwacht D44 Pruefung");
  Schlackenwacht w=null,z=null;
  Material stoff=null,metall=null;
  var meshRefs=new List<Mesh>();
  var matRefs=new List<Material>();
  try{
   Shader sh=FindeShader();
   Erwarte(sh!=null,"kein Shader fuer die Pruefvorlagen");
   stoff=new Material(sh);stoff.name="D44 Vorlage Stoff";
   if(stoff.HasProperty("_Color"))stoff.SetColor("_Color",new Color(.33f,.29f,.22f,1f));
   if(stoff.HasProperty("_BaseColor"))stoff.SetColor("_BaseColor",new Color(.33f,.29f,.22f,1f));
   if(stoff.HasProperty("_Dye"))stoff.SetVector("_Dye",new Vector4(.33f,.29f,.22f,1f));
   metall=new Material(sh);metall.name="D44 Vorlage Metall";
   if(metall.HasProperty("_Color"))metall.SetColor("_Color",new Color(.48f,.50f,.55f,1f));
   if(metall.HasProperty("_BaseColor"))metall.SetColor("_BaseColor",new Color(.48f,.50f,.55f,1f));
   if(metall.HasProperty("_Dye"))metall.SetVector("_Dye",new Vector4(.48f,.50f,.55f,1f));
   string sName=stoff.name,mName=metall.name;Shader sSh=stoff.shader,mSh=metall.shader;
   Color sFarbe=stoff.HasProperty("_Color")?stoff.GetColor("_Color"):Color.black;
   Color mFarbe=metall.HasProperty("_Color")?metall.GetColor("_Color"):Color.black;
   Vector4 sDye=stoff.HasProperty("_Dye")?stoff.GetVector("_Dye"):Vector4.zero;

   Transform eltern=new GameObject("D44 Eltern").transform;eltern.SetParent(buehne.transform,false);
   var figur=new NetzFigur{id=44,name="Schlackenwacht",art="gegner",rolle="gegner",form="m"};
   w=new Schlackenwacht(eltern,figur,stoff,metall);

   // Aufbau, Budgets, Materialherkunft
   Erwarte(w.Wurzel!=null&&w.Wurzel.parent==eltern,"Wurzel nicht am uebergebenen Eltern-Transform");
   Erwarte(w.Wurzel.localPosition==Vector3.zero&&w.Wurzel.localRotation==Quaternion.identity,"Wurzel nicht neutral");
   Erwarte(w.koerper!=null&&w.koerper.localPosition==Vector3.zero&&w.koerper.localRotation==Quaternion.identity,"Koerperanker nicht neutral");
   MeshRenderer[] rs=w.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
   Erwarte(rs.Length==MaxRenderer&&rs.Length==w.RendererAnzahl,"Rendereranzahl");
   Erwarte(w.Wurzel.GetComponentsInChildren<Renderer>(true).Length==MaxRenderer,"Fremde Renderer");
   Erwarte(w.Wurzel.GetComponentsInChildren<Collider>(true).Length==0,"Collider im Sichtmodell");
   Erwarte(w.Wurzel.GetComponentsInChildren<Collider2D>(true).Length==0,"2D-Kollisionskoerper im Sichtmodell");
   int tris=0;Material[][] snap=new Material[rs.Length][];
   for(int i=0;i<rs.Length;i++){
    MeshFilter mf=rs[i].GetComponent<MeshFilter>();
    Erwarte(mf!=null&&mf.sharedMesh!=null,"MeshFilter fehlt");
    Mesh m=mf.sharedMesh;
    Erwarte(m.vertexCount>0&&m.subMeshCount>0,"Leeres Netz");
    int t=0;for(int s=0;s<m.subMeshCount;s++)t+=m.GetTriangles(s).Length/3;
    Erwarte(t>0,"Subnetz ohne Dreiecke");
    tris+=t;meshRefs.Add(m);
    Material[] ms=rs[i].sharedMaterials;
    Erwarte(ms!=null&&ms.Length>0,"Material fehlt");
    int slot=w.alleRenderer.IndexOf(rs[i]);
    Erwarte(slot>=0&&snap[slot]==null,"Eindeutiger Renderer");
    snap[slot]=(Material[])ms.Clone();
    for(int k=0;k<ms.Length;k++){
     Erwarte(ms[k]!=null,"Materialeintrag null");
     Erwarte(ms[k]!=stoff&&ms[k]!=metall,"Vorlagenmaterial direkt verwendet");
     Erwarte(ms[k].name.StartsWith("Schlackenwacht",StringComparison.Ordinal),"Material nicht figurrein");
     Erwarte(ms[k].shader==sSh||ms[k].shader==mSh,"Shader der Vorlage veraendert");
     if(!matRefs.Contains(ms[k]))matRefs.Add(ms[k]);
    }
   }
   Erwarte(tris<=MaxDreiecke,"Dreiecksbudget ueberschritten: "+tris);
   Erwarte(w.Dreiecke==tris,"Dreieckszaehler weicht ab: "+w.Dreiecke+" statt "+tris);
   Erwarte(matRefs.Count>=4&&matRefs.Count<=6,"Materialpalette");
   Erwarte(stoff.name==sName&&metall.name==mName&&stoff.shader==sSh&&metall.shader==mSh,"Vorlagenname oder Shader veraendert");
   if(stoff.HasProperty("_Color"))Erwarte(stoff.GetColor("_Color")==sFarbe,"Stoffvorlage veraendert");
   if(metall.HasProperty("_Color"))Erwarte(metall.GetColor("_Color")==mFarbe,"Metallvorlage veraendert");
   if(stoff.HasProperty("_Dye"))Erwarte(stoff.GetVector("_Dye")==sDye,"Stoff-Dye veraendert");
   Erwarte(figur.id==44&&figur.name=="Schlackenwacht"&&figur.art=="gegner","NetzFigur veraendert");

   // Silhouette, Gesicht +Z, Fusskontakt und echte Gelenke im Ruhebild
   Bounds b0=GesamtBounds(w);
   Erwarte(b0.min.y>=-.01f&&b0.min.y<=.02f,"Fuss steht nicht auf y=0: "+b0.min.y.ToString("F3",CultureInfo.InvariantCulture));
   Erwarte(b0.max.y>=2.00f&&b0.max.y<=2.20f&&Abs(b0.size.y-SollHoehe)<.08f,"Figurhoehe ausserhalb 2,10 m: "+b0.max.y.ToString("F3",CultureInfo.InvariantCulture));
   Mesh hm=w.kopf.GetComponent<MeshFilter>().sharedMesh;
   Bounds hb=hm.bounds;
   Erwarte(hb.max.z>.22f&&hb.center.z>0f,"Gesicht nicht nach +Z");
   Erwarte(w.fussR.parent==w.usR&&w.usR.parent==w.osR&&w.osR.parent==w.becken,"Beingelenk rechts");
   Erwarte(w.fussL.parent==w.usL&&w.usL.parent==w.osL&&w.osL.parent==w.becken,"Beingelenk links");
   Erwarte(w.unterR.parent==w.oberR&&w.oberR.parent==w.rumpf&&w.unterL.parent==w.oberL&&w.oberL.parent==w.rumpf,"Armgelenke");
   float hKnie=w.wurzel.InverseTransformPoint(w.usR.position).y,hFuss=w.wurzel.InverseTransformPoint(w.fussR.position).y;
   Erwarte(hKnie>.48f&&hKnie<.56f&&hFuss>.10f&&hFuss<.14f,"Beingelenke nicht auf Knie- oder Knoechelhoehe");
   Erwarte(Vector3.Distance(HandWelt(w.unterR),w.hammer.position)<.012f,"Rechte Hand haelt den Hammer im Ruhebild nicht");

   // Pause und Materialkonstanz
   string ruhe=Zustand(w);
   w.Tick("ruhe",0f,0f,0f,0f);
   Erwarte(Zustand(w)==ruhe,"Pause mit dt=0 veraendert die Pose");
   w.Tick(null,0f,0f,0f,0f);
   Erwarte(Zustand(w)==ruhe,"Unbekannte Aktion faellt nicht auf Ruhe");
   Erwarte(MaterialienStabil(w,snap),"Material im Leerlauf ersetzt");

   // Gang: Bodenkontakt, Schrittweite, Knie- und Armschwung, Hand am Hammer
   Quaternion osR0=w.osR.localRotation,usR0=w.usR.localRotation,oberL0=w.oberL.localRotation;
   float fussMin=999f,fussMinMax=-999f,hubMax=-1f,zMin=999f,zMax=-999f,knieMax=0f,armMax=0f;
   for(int i=0;i<=48;i++){
    float t=i*.05f;
    w.Tick("lauf",t,t,0f,.05f);
    Bounds bw=GesamtBounds(w);
    Erwarte(bw.min.y>=-.02f,"Gang unter Boden: "+bw.min.y.ToString("F3",CultureInfo.InvariantCulture));
    float fm=Min(w.fussR.GetComponent<Renderer>().bounds.min.y,w.fussL.GetComponent<Renderer>().bounds.min.y);
    if(fm<fussMin)fussMin=fm;
    if(fm>fussMinMax)fussMinMax=fm;
    Erwarte(fm>=-.008f,"Fuss unter Boden im Gang: "+fm.ToString("F3",CultureInfo.InvariantCulture));
    Vector3 fpR=w.wurzel.InverseTransformPoint(w.fussR.position),fpL=w.wurzel.InverseTransformPoint(w.fussL.position);
    float hub=Max(fpR.y,fpL.y)-FussHoehe;
    if(hub>hubMax)hubMax=hub;
    float zr=fpR.z;if(zr<zMin)zMin=zr;if(zr>zMax)zMax=zr;
    float kn=Quaternion.Angle(osR0,w.osR.localRotation)+Quaternion.Angle(usR0,w.usR.localRotation);
    if(kn>knieMax)knieMax=kn;
    float arm=Quaternion.Angle(oberL0,w.oberL.localRotation);if(arm>armMax)armMax=arm;
    Erwarte(Vector3.Distance(HandWelt(w.unterR),w.hammer.position)<.012f,"Rechte Hand verlaesst den Hammer im Gang");
    Erwarte(MaterialienStabil(w,snap),"Material im Gang ersetzt");
   }
   Erwarte(fussMin>=-.01f&&fussMinMax<=.012f,"Kein durchgehender Bodenkontakt beim Gehen: "+fussMin.ToString("F3",CultureInfo.InvariantCulture)+" / "+fussMinMax.ToString("F3",CultureInfo.InvariantCulture));
   Erwarte(hubMax>.06f&&hubMax<.20f,"Kein klarer Schwungfuss: "+hubMax.ToString("F3",CultureInfo.InvariantCulture));
   Erwarte(zMax-zMin>.40f,"Schrittweite zu klein: "+(zMax-zMin).ToString("F3",CultureInfo.InvariantCulture));
   Erwarte(knieMax>12f&&armMax>12f,"Knie oder Gegenarm bewegen sich beim Gehen nicht");
   // zweite Schrittphase
   for(int i=0;i<24;i++){
    float t=i*.06f+.137f;
    w.Tick("lauf",t,t,0f,.06f);
    float fm=Min(w.fussR.GetComponent<Renderer>().bounds.min.y,w.fussL.GetComponent<Renderer>().bounds.min.y);
    Erwarte(fm>=-.008f&&fm<=.012f,"Bodenkontakt in zweiter Schrittphase: "+fm.ToString("F3",CultureInfo.InvariantCulture));
    Erwarte(GesamtBounds(w).min.y>=-.02f,"Zweite Schrittphase unter Boden");
   }

   // Schlag: Vorbereitung, Schwung, Kontakt, Erholung; beidhaendiger Griff
   w.Tick("ruhe",0f,1.25f,0f,.02f);
   Vector3 idleKopf=HammerKopfWelt(w),idleHamPos=w.hammer.position,idleBeckenPos=w.becken.localPosition;
   Quaternion idleHamRot=w.hammer.localRotation,idleBeckenRot=w.becken.localRotation,idleRumpfRot=w.rumpf.localRotation,idleKopfRot=w.kopf.localRotation,idleOberLRot=w.oberL.localRotation,idleUnterLRot=w.unterL.localRotation;
   float prepMaxY=-999f;Vector3 prepPos=Vector3.zero;float stossZ=-999f,stossY=999f,stossT=0f;
   for(int i=0;i<=135;i++){
    float t=i*.01f;
    w.Tick("schlag",0f,1.25f,t,.01f);
    Erwarte(MaterialienStabil(w,snap),"Material im Schlag ersetzt");
    Vector3 kopfW=HammerKopfWelt(w),hp=w.hammer.position;
    Vector3 hr=HandWelt(w.unterR);
    Erwarte(Vector3.Distance(hr,hp)<.010f,"Rechte Hand loest sich im Schlag vom Griff: "+Vector3.Distance(hr,hp).ToString("F3",CultureInfo.InvariantCulture));
    Erwarte(Vector3.Distance(w.oberR.position,hr)<=ArmOber+ArmUnter+.01f,"Rechter Arm ueberdehnt");
   Erwarte(GesamtBounds(w).min.y>=-.02f,"Schlag unter Boden");
    if(i==25)Erwarte(w.Phase=="vorbereitung","Phase Vorbereitung bei 0,25 s: "+w.Phase);
    if(i==65)Erwarte(w.Phase=="schwung","Phase Schwung bei 0,65 s: "+w.Phase);
    if(i==100)Erwarte(w.Phase=="erholung","Phase Erholung bei 1,00 s: "+w.Phase);
    if(t<=.56f&&kopfW.y>prepMaxY){prepMaxY=kopfW.y;prepPos=w.wurzel.InverseTransformPoint(kopfW);}
    if(t>=.55f&&t<=.84f&&kopfW.z>stossZ){stossZ=kopfW.z;stossY=kopfW.y;stossT=t;}
    if(t>=.40f&&t<=.82f){
     Vector3 hl=HandWelt(w.unterL);
     Vector3 dir=w.hammer.up.normalized;
     Vector3 rel=hl-hp;
     float s=Vector3.Dot(rel,dir);
     float perp=(rel-dir*s).magnitude;
     Erwarte(perp<=.02f,"Linke Hand nicht am Schaft bei "+t.ToString("F2",CultureInfo.InvariantCulture)+": "+perp.ToString("F3",CultureInfo.InvariantCulture));
     Erwarte(s>=-.23f&&s<=.05f,"Linker Griff ausserhalb des Schafts bei "+t.ToString("F2",CultureInfo.InvariantCulture)+": "+s.ToString("F3",CultureInfo.InvariantCulture));
     Erwarte(Vector3.Distance(w.oberL.position,hl)<=ArmOber+ArmUnter+.01f,"Linker Arm ueberdehnt");
    }
   }
   Erwarte(prepMaxY>idleKopf.y+.18f,"Vorbereitung hebt den Hammer nicht: "+prepMaxY.ToString("F3",CultureInfo.InvariantCulture));
   Erwarte(prepPos.z<-.20f,"Vorbereitung fuehrt den Hammer nicht zurueck");
   Erwarte(stossZ>idleKopf.z+.75f&&stossY<idleKopf.y-.90f&&stossY<.75f,"Schwung trifft nicht deutlich vor der Figur: z="+stossZ.ToString("F2",CultureInfo.InvariantCulture)+" y="+stossY.ToString("F2",CultureInfo.InvariantCulture));
   Erwarte(stossT>=.75f&&stossT<=.84f,"Kontaktzeit ausserhalb des Schwungs: "+stossT.ToString("F2",CultureInfo.InvariantCulture));
   Erwarte(Vector3.Distance(w.becken.localPosition,idleBeckenPos)<.003f&&Quaternion.Angle(w.becken.localRotation,idleBeckenRot)<.5f&&Quaternion.Angle(w.rumpf.localRotation,idleRumpfRot)<.5f&&Quaternion.Angle(w.kopf.localRotation,idleKopfRot)<.5f&&Quaternion.Angle(w.oberL.localRotation,idleOberLRot)<.8f&&Quaternion.Angle(w.unterL.localRotation,idleUnterLRot)<.8f,"Erholung endet nicht in der Ruhepose");
   Erwarte(Vector3.Distance(w.hammer.position,idleHamPos)<.003f&&Quaternion.Angle(w.hammer.localRotation,idleHamRot)<.5f,"Hammer nicht in Ruhelage zurueck");
   // Pause mitten im Schlag
   w.Tick("schlag",0f,1.25f,.70f,0f);
   string pauseSchlag=Zustand(w);
   w.Tick("schlag",0f,1.25f,.70f,0f);
   Erwarte(Zustand(w)==pauseSchlag,"Pause mit dt=0 veraendert den Schlag");

   // Tod: Absinken, Bodenkontakt, Halten im Endzustand
   w.Tick("ruhe",0f,2f,0f,.05f);
   float standTop=NetzGrenzen(w).max.y;
   bool todBewegt=false;
   for(int i=0;i<30;i++){
    w.Tick("tot",0f,2f,0f,.05f);
    Erwarte(MaterialienStabil(w,snap),"Material im Tod ersetzt");
    Bounds bw=NetzGrenzen(w);
    Erwarte(bw.min.y>=-.001f,"Tod unter Boden: "+bw.min.y.ToString("F3",CultureInfo.InvariantCulture));
    if(Mathf.Abs(bw.max.y-standTop)>.20f)todBewegt=true;
   }
   Erwarte(w.Phase=="tod","Phase Tod nicht aktiv");
   Bounds bt=NetzGrenzen(w);
   Erwarte(todBewegt&&bt.max.y<=standTop*.62f,"Tod nicht klar abgesunken: "+bt.max.y.ToString("F3",CultureInfo.InvariantCulture)+" von "+standTop.ToString("F3",CultureInfo.InvariantCulture));
   Erwarte(bt.size.z>1.40f,"Liegende Figur nicht lang genug: "+bt.size.z.ToString("F3",CultureInfo.InvariantCulture));
   string todEnde=Zustand(w);
   w.Tick("tot",0f,2f,0f,0f);
   Erwarte(Zustand(w)==todEnde,"Tod haelt im Endzustand nicht");
   w.Tick("tot",0f,2f,0f,0f);
   Erwarte(Zustand(w)==todEnde,"Tod mit dt=0 veraendert die Pose");
   w.Tick("ruhe",0f,2f,0f,.05f);
   Erwarte(Zustand(w)!=todEnde&&w.Phase=="ruhe"&&NetzGrenzen(w).max.y>1.95f,"Rueckkehr aus Tod nicht moeglich");
   // Feine Todabtastung im 10-ms-Raster: jede Zwischenpose bleibt ueber dem Boden
   float todFeinMin=999f,untereBox=999f;
   for(int i=0;i<150;i++){
    w.Tick("tot",0f,2f,0f,.01f);
    Bounds bf=NetzGrenzen(w);untereBox=Min(untereBox,GesamtBounds(w).min.y);
    if(bf.min.y<todFeinMin)todFeinMin=bf.min.y;
    Erwarte(bf.min.y>=-.001f,"Tod unter Boden fein: "+bf.min.y.ToString("F3",CultureInfo.InvariantCulture));
   }
   Erwarte(todFeinMin>=-.001f,"Tod unter Boden fein");
   Debug.Log("Wacht Tod · Netzpunkte "+todFeinMin+" Hüllbox "+untereBox);
   w.Tick("ruhe",0f,2f,0f,.05f);
   Erwarte(w.Phase=="ruhe"&&NetzGrenzen(w).max.y>1.95f,"Rueckkehr aus feiner Todabtastung nicht moeglich");

   // Zweite Figur, getrennte Ressourcen, vollstaendige Freigabe
   w.Tick("ruhe",0f,1.25f,0f,.02f);
   z=new Schlackenwacht(eltern,new NetzFigur{id=45,name="Schlackenwacht Zweit",art="gegner"},stoff,metall);
   Erwarte(z.Wurzel!=null&&z.Wurzel!=w.Wurzel&&z.Dreiecke==w.Dreiecke&&z.RendererAnzahl==MaxRenderer,"Zweite Figur nicht eigenstaendig");
   MeshRenderer[] zrs=z.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
   Erwarte(zrs[0].GetComponent<MeshFilter>().sharedMesh!=rs[0].GetComponent<MeshFilter>().sharedMesh,"Meshes geteilt");
   Erwarte(zrs[0].sharedMaterials[0]!=rs[0].sharedMaterials[0],"Materialien geteilt");
   z.Tick("lauf",.31f,1f,0f,.05f);
   Bounds zb=GesamtBounds(z);
   Erwarte(zb.min.y>=-.02f&&zb.max.y>1.95f,"Zweite Figur nicht lauffaehig");

   w.Dispose();
   Erwarte(w.Entsorgt&&!w.Bereit&&w.Wurzel==null&&w.RendererAnzahl==0&&w.Dreiecke==0,"Dispose unvollstaendig");
   w.Dispose();w.Tick("lauf",0f,0f,0f,.1f);w.Tick("tot",0f,0f,0f,.1f);
   Erwarte(stoff.name==sName&&metall.name==mName&&stoff!=null&&metall!=null,"Vorlagen nach Dispose beschaedigt");
   if(!Application.isPlaying){
    for(int i=0;i<meshRefs.Count;i++)Erwarte(meshRefs[i]==null,"Mesh nicht freigegeben");
    for(int i=0;i<matRefs.Count;i++)Erwarte(matRefs[i]==null,"Material nicht freigegeben");
   }
   z.Tick("ruhe",0f,2f,0f,.05f);
   Bounds z2=GesamtBounds(z);
   Erwarte(z2.min.y>=-.02f&&z2.max.y>1.95f,"Zweite Figur nach Dispose der ersten beschaedigt");
   z.Dispose();
   Erwarte(z.Entsorgt&&z.Wurzel==null&&z.RendererAnzahl==0,"Dispose zweite Figur unvollstaendig");

   return "Schlackenwacht D44: "+rs.Length+" Renderer, "+tris+" Dreiecke, "+b0.max.y.ToString("F2",CultureInfo.InvariantCulture)+" m, Gang/Schlag/Tod/Dispose OK";
  }finally{
   if(w!=null)w.Dispose();
   if(z!=null)z.Dispose();
   if(buehne!=null)Zerstoere(buehne);
   if(stoff!=null)Zerstoere(stoff);
   if(metall!=null)Zerstoere(metall);
  }
 }
}
}
