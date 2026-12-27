using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// D49: Eigener beweglicher Schmiedeblasebalg mit Faltleder, Holzwangen, Nieten,
// Mundrohr, Hebel, Holzstaender und Kohlen auf der vorhandenen Esse.
// Lokaler Ursprung = Oberseite der Esse mittig; +Y oben. Keine Collider, keine Lichter,
// keine eigenen Materialkopien (ausser einem Notfallersatz bei null-Vorlagen), keine Allokation in Tick.
public sealed class Werkesse : IDisposable {
 public const int MaxDreiecke=5800,MaxRenderer=8,MaxSlots=3;
 public const float MinX=-1.24f,MaxX=.24f,MinY=-.93f,MaxY=.87f,MinZ=-.34f,MaxZ=.32f;
 public const float KohleRadius=.185f,KohleHoehe=.09f;
 public const float RestSpalt=.155f,HubSpalt=.105f,MinSpalt=.05f,MaxSpalt=.26f;
 public const float PumpHz=.42f,HebelRuhe=10f,HebelHub=6f;

 const int HOLZ=0,EISEN=1,GLUT=2,SLOTS=3;
 const float Unterkante=.30f,WangenMitteX=-.75f;
 const float WangenHalba=.35f,WangenHalbB=.02f,WangenHalbT=.225f;
 const float PivotX=-.45f,PivotY=.665f,HebelArmX=-.40f,HebelArmY=.018f;
 const float ObenKnotenX=-.84f,ObenKnotenHoehe=.032f;
 const float ZweiPi=6.2831853f;

 static readonly string[] ShaderNamen={"Standard","Sprites/Default","Unlit/Color","Aschflut/Kammer"};

 readonly List<Mesh> netze=new List<Mesh>();
 readonly List<UnityEngine.Object> besitz=new List<UnityEngine.Object>();
 Transform wurzel,oberwange,faltleder,hebel,zugstange,kohlen,glut,mundrohr;
 MeshRenderer glutRenderer;
 Material holzStoff,eisenStoff,glutStoff;
 MaterialPropertyBlock block;
 bool hatFeuer,hatEmission,entsorgt;
 Vector4 basisFeuer;
 Color basisEmission;
 float phase,luftstoss,glutpuls,spalt,hebelwinkel;
 int dreiecke,renderer,slots,stoffmaske;
 Bounds huelle;

 public static int Lebend{get;private set;}
 public Transform Wurzel{get{return wurzel;}}
 public bool Entsorgt{get{return entsorgt;}}
 public float Luftstoss{get{return luftstoss;}}
 public float Glutpuls{get{return glutpuls;}}
 public float Spalt{get{return spalt;}}
 public float Hebelwinkel{get{return hebelwinkel;}}
 public int DreieckeAnzahl{get{return dreiecke;}}
 public int RendererAnzahl{get{return renderer;}}
 public int MaterialSlots{get{return slots;}}
 public int Stoffmaske{get{return stoffmaske;}}
 public Bounds Huelle{get{return huelle;}}

 public Werkesse(Transform parent,Material holz,Material eisen,Material glut){
  try{
   holzStoff=holz;eisenStoff=eisen;glutStoff=glut;
   if(holzStoff==null||eisenStoff==null||glutStoff==null){
    Material ersatz=ErsatzStoff("Werkesse · Ersatz",new Color(.40f,.27f,.15f,1f));
    if(holzStoff==null)holzStoff=ersatz;
    if(eisenStoff==null)eisenStoff=ersatz;
    if(glutStoff==null)glutStoff=ersatz;
   }
   var go=Neu(new GameObject("Werkesse"));
   wurzel=go.transform;
   if(parent!=null){wurzel.SetParent(parent,false);go.layer=parent.gameObject.layer;}
   wurzel.localPosition=Vector3.zero;wurzel.localRotation=Quaternion.identity;wurzel.localScale=Vector3.one;
   block=new MaterialPropertyBlock();
   if(glutStoff!=null&&glutStoff.HasProperty("_Fire")){hatFeuer=true;basisFeuer=glutStoff.GetVector("_Fire");}
   if(glutStoff!=null&&glutStoff.HasProperty("_EmissionColor")){hatEmission=true;basisEmission=glutStoff.GetColor("_EmissionColor");}
   var farben=new Material[]{holzStoff,eisenStoff,glutStoff};
   MeshRenderer mr;
   oberwange=Erzeuge("Werkesse · Oberwange",BaueOberwange(),farben,true,out mr);
   faltleder=Erzeuge("Werkesse · Faltleder",BaueFaltleder(),farben,true,out mr);
   hebel=Erzeuge("Werkesse · Hebel",BaueHebel(),farben,true,out mr);
   zugstange=Erzeuge("Werkesse · Zugstange",BaueZugstange(),farben,true,out mr);
   kohlen=Erzeuge("Werkesse · Kohlen",BaueKohlen(),farben,true,out mr);
   this.glut=Erzeuge("Werkesse · Glut",BaueGlut(),farben,false,out mr);glutRenderer=mr;
   mundrohr=Erzeuge("Werkesse · Mundrohr",BaueMundrohr(),farben,true,out mr);
   Erzeuge("Werkesse · Gestell",BaueGestell(),farben,true,out mr);
   Tick(0f,0f);
   HuelleBerechnen();
  }catch(Exception){Dispose();throw;}
 }

 // arbeit 0..1: 0 = Leerlauf ohne Pumpen (Ruhepose), 1 = voller langsamer Pumpenhub.
 // Phasenintegriert und damit amplitudenstabil fuer dt 1/30 und 1/120. Keine Allokation.
 public void Tick(float dt,float arbeit){
  if(entsorgt||wurzel==null)return;
  if(!Endlich(dt)||dt<0f)dt=0f;
  if(dt>.1f)dt=.1f;
  float a=Endlich(arbeit)?Clamp01(arbeit):0f;
  if(a>0f&&dt>0f){
   phase+=dt*ZweiPi*PumpHz;
   if(phase>=ZweiPi)phase-=ZweiPi;
   if(phase<0f)phase=0f;
  }
  float w=Sin(phase);
  float sp=RestSpalt+HubSpalt*a*w;
  if(sp<MinSpalt)sp=MinSpalt;else if(sp>MaxSpalt)sp=MaxSpalt;
  float luft=a*Max(0f,-Cos(phase));
  if(luft<0f)luft=0f;else if(luft>1f)luft=1f;
  float gl=luft;
  spalt=sp;luftstoss=luft;glutpuls=gl;

  oberwange.localPosition=new Vector3(WangenMitteX,Unterkante+WangenHalbB+sp,0f);
  faltleder.localPosition=new Vector3(0f,Unterkante,0f);
  faltleder.localScale=new Vector3(1f,sp,1f);

  float heb=HebelRuhe+HebelHub*a*w;
  hebelwinkel=heb;
  hebel.localRotation=Quaternion.Euler(0f,0f,-heb);

  float th=heb*Deg2Rad,ct=Cos(th),st=Sin(th);
  float ax=ObenKnotenX;
  float ay=Unterkante+WangenHalbB*2f+sp+ObenKnotenHoehe;
  float bx=PivotX+(HebelArmX*ct+HebelArmY*st);
  float by=PivotY+(-HebelArmX*st+HebelArmY*ct);
  float dx=bx-ax,dy=by-ay;
  float len=Sqrt(dx*dx+dy*dy);
  if(len<.001f)len=.001f;
  zugstange.localPosition=new Vector3((ax+bx)*.5f,(ay+by)*.5f,0f);
  zugstange.localRotation=Quaternion.Euler(0f,0f,Atan2(-dx,dy)*Rad2Deg);
  zugstange.localScale=new Vector3(1f,len,1f);

  float sxz=1f+.06f*gl,sy=1f+.18f*gl;
  glut.localScale=new Vector3(sxz,sy,sxz);

  if(glutRenderer!=null&&(hatFeuer||hatEmission)){
   float f=.35f+1.15f*gl;
   if(hatFeuer)block.SetVector("_Fire",new Vector4(basisFeuer.x*f,basisFeuer.y*f,basisFeuer.z*f,basisFeuer.w));
   if(hatEmission)block.SetColor("_EmissionColor",new Color(basisEmission.r*f,basisEmission.g*f,basisEmission.b*f,basisEmission.a));
   glutRenderer.SetPropertyBlock(block);
  }
 }

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  for(int i=besitz.Count-1;i>=0;i--){
   UnityEngine.Object o=besitz[i];
   if(o==null)continue;
   GameObject go=o as GameObject;
   if(go!=null&&go.transform.parent!=null)go.transform.SetParent(null,false);
   Weg(o);
  }
  besitz.Clear();netze.Clear();
  wurzel=null;oberwange=null;faltleder=null;hebel=null;zugstange=null;kohlen=null;glut=null;mundrohr=null;
  glutRenderer=null;block=null;holzStoff=null;eisenStoff=null;glutStoff=null;
  luftstoss=0f;glutpuls=0f;spalt=RestSpalt;hebelwinkel=HebelRuhe;phase=0f;
  dreiecke=0;renderer=0;slots=0;stoffmaske=0;huelle=new Bounds();
 }

 // ---------------------------------------------------------------- Verwaltung
 static bool Endlich(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}

 static Shader Schatten(){
  for(int i=0;i<ShaderNamen.Length;i++){
   Shader s=Shader.Find(ShaderNamen[i]);
   if(s!=null)return s;
  }
  return null;
 }

 Material ErsatzStoff(string name,Color farbe){
  Shader sh=Schatten();
  if(sh==null)return null;
  var m=new Material(sh);m.name=name;
  if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
  return Neu(m);
 }

 T Neu<T>(T o) where T:UnityEngine.Object{
  besitz.Add(o);Lebend++;
  return o;
 }

 static void Weg(UnityEngine.Object o){
  if(o==null)return;
  Lebend--;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 Transform Erzeuge(string name,Bau bau,Material[] farben,bool schatten,out MeshRenderer mr){
  Material[] mats;
  Mesh mesh=Neu(bau.Fertig(name,farben,out mats));
  netze.Add(mesh);
  var go=Neu(new GameObject(name));
  go.layer=wurzel.gameObject.layer;
  Transform t=go.transform;
  t.SetParent(wurzel,false);
  t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  mr=go.AddComponent<MeshRenderer>();
  mr.sharedMaterials=mats;
  mr.lightProbeUsage=LightProbeUsage.Off;
  mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
  mr.shadowCastingMode=schatten?ShadowCastingMode.On:ShadowCastingMode.Off;
  mr.receiveShadows=true;
  renderer++;slots+=mats.Length;dreiecke+=bau.Anzahl;stoffmaske|=bau.Maske();
  return t;
 }

 void HuelleBerechnen(){
  bool erst=true;Bounds h=new Bounds();
  for(int i=0;i<wurzel.childCount;i++){
   Transform t=wurzel.GetChild(i);
   MeshFilter mf=t.GetComponent<MeshFilter>();
   if(mf==null||mf.sharedMesh==null)continue;
   Vector3[] vs=mf.sharedMesh.vertices;
   for(int k=0;k<vs.Length;k++){
    Vector3 p=t.localPosition+t.localRotation*Vector3.Scale(t.localScale,vs[k]);
    if(erst){h=new Bounds(p,Vector3.zero);erst=false;}else h.Encapsulate(p);
   }
  }
  huelle=h;
 }

 // ---------------------------------------------------------------- Meshbau
 sealed class Bau {
  public readonly List<Vector3> V=new List<Vector3>();
  public readonly List<Vector3> N=new List<Vector3>();
  public readonly List<Vector2> UV=new List<Vector2>();
  public readonly List<Color32> C=new List<Color32>();
  readonly List<int>[] T;
  public int Slot;
  public Color32 Farbe=new Color32(255,255,255,255);

  public Bau(){T=new List<int>[SLOTS];for(int i=0;i<SLOTS;i++)T[i]=new List<int>();}
  public int Anzahl{get{int n=0;for(int i=0;i<SLOTS;i++)n+=T[i].Count/3;return n;}}
  public int Maske(){int m=0;for(int i=0;i<SLOTS;i++)if(T[i].Count>0)m|=1<<i;return m;}

  static Vector2 Uv(Vector3 p,Vector3 n){
   float ax=Abs(n.x),ay=Abs(n.y),az=Abs(n.z);
   if(ay>=ax&&ay>=az)return new Vector2(p.x*.72f,.229f+p.z*.22f);
   if(ax>=az)return new Vector2(p.y*.72f,.229f+p.z*.22f);
   return new Vector2(p.y*.72f,.54f+.12f*(p.x+.65f));
  }

  int Ecke(Vector3 p,Vector3 n,Color32 col){
   Vector3 nn=n.sqrMagnitude<1e-12f?Vector3.up:n.normalized;
   V.Add(p);N.Add(nn);UV.Add(Uv(p,nn));C.Add(col);
   return V.Count-1;
  }

  void FlachDreieck(Vector3 a,Vector3 b,Vector3 c,Vector3 soll){
   Vector3 cr=Vector3.Cross(b-a,c-a);
   if(cr.sqrMagnitude<1e-14f)return;
   Vector3 n=cr.normalized;
   if(Vector3.Dot(n,soll)<0f){Vector3 t=b;b=c;c=t;n=-n;}
   int i0=Ecke(a,n,Farbe),i1=Ecke(b,n,Farbe),i2=Ecke(c,n,Farbe);
   T[Slot].Add(i0);T[Slot].Add(i1);T[Slot].Add(i2);
  }

  public void Dreieck(Vector3 a,Vector3 b,Vector3 c,Vector3 aussen){
   Vector3 hint=aussen.sqrMagnitude<1e-12f?Vector3.up:aussen;
   FlachDreieck(a,b,c,hint);
  }

  public void Flaeche(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 aussen){
   Vector3 hint=aussen.sqrMagnitude<1e-12f?Vector3.up:aussen;
   Vector3 cr=Vector3.Cross(b-a,c-a);
   if(cr.sqrMagnitude<1e-14f)cr=Vector3.Cross(c-a,d-a);
   if(cr.sqrMagnitude<1e-14f)return;
   Vector3 nn=cr.normalized;
   if(Vector3.Dot(nn,hint)<0f)nn=-nn;
   FlachDreieck(a,b,c,nn);
   FlachDreieck(a,c,d,nn);
  }

  void WeichDreieck(Vector3 a,Vector3 na,Vector3 b,Vector3 nb,Vector3 c,Vector3 nc){
   Vector3 cr=Vector3.Cross(b-a,c-a);
   if(cr.sqrMagnitude<1e-14f)return;
   Vector3 ns=na+nb+nc;
   if(Vector3.Dot(cr,ns)<0f){
    Vector3 t=b;b=c;c=t;
    Vector3 tn=nb;nb=nc;nc=tn;
    cr=-cr;
   }
   if(Vector3.Dot(cr,na)<=0f||Vector3.Dot(cr,nb)<=0f||Vector3.Dot(cr,nc)<=0f){
    Vector3 n=cr.normalized;
    int j0=Ecke(a,n,Farbe),j1=Ecke(b,n,Farbe),j2=Ecke(c,n,Farbe);
    T[Slot].Add(j0);T[Slot].Add(j1);T[Slot].Add(j2);
    return;
   }
   int i0=Ecke(a,na,Farbe),i1=Ecke(b,nb,Farbe),i2=Ecke(c,nc,Farbe);
   T[Slot].Add(i0);T[Slot].Add(i1);T[Slot].Add(i2);
  }

  public void Quader(Vector3 c,Vector3 h,Quaternion q){
   for(int ax=0;ax<3;ax++)for(int sg=-1;sg<=1;sg+=2){
    int j=(ax+1)%3,k=(ax+2)%3;
    Vector3 basis=c+q*Achse(ax,sg*h[ax]);
    Vector3 eu=q*Achse(j,h[j]),ev=q*Achse(k,h[k]);
    Flaeche(basis-eu-ev,basis+eu-ev,basis+eu+ev,basis-eu+ev,q*Achse(ax,sg));
   }
  }

  static Vector3 Achse(int i,float x){
   return i==0?new Vector3(x,0f,0f):i==1?new Vector3(0f,x,0f):new Vector3(0f,0f,x);
  }

  public void Balken(Vector3 a,Vector3 b,float breite,float hoehe,Vector3 obenHinweis){
   Vector3 achse=b-a;float len=achse.magnitude;if(len<1e-5f)return;
   Vector3 dir=achse/len;
   Vector3 up=obenHinweis;
   if(Abs(Vector3.Dot(dir,up))>.96f)up=Abs(dir.y)<.9f?Vector3.up:Vector3.forward;
   up=up-dir*Vector3.Dot(up,dir);
   if(up.sqrMagnitude<1e-8f)up=Vector3.up;
   up=up.normalized;
   Vector3 rechts=Vector3.Cross(dir,up).normalized;
   up=Vector3.Cross(rechts,dir).normalized;
   Vector3 X=rechts*(breite*.5f),Y=up*(hoehe*.5f),Z=dir*(len*.5f),m=(a+b)*.5f;
   Flaeche(m+X-Y-Z,m+X+Y-Z,m+X+Y+Z,m+X-Y+Z,rechts);
   Flaeche(m-X-Y-Z,m-X+Y-Z,m-X+Y+Z,m-X-Y+Z,-rechts);
   Flaeche(m+Y-X-Z,m+Y+X-Z,m+Y+X+Z,m+Y-X+Z,up);
   Flaeche(m-Y-X-Z,m-Y+X-Z,m-Y+X+Z,m-Y-X+Z,-up);
   Flaeche(m+Z-X-Y,m+Z+X-Y,m+Z+X+Y,m+Z-X+Y,dir);
   Flaeche(m-Z-X-Y,m-Z+X-Y,m-Z+X+Y,m-Z-X+Y,-dir);
  }

  public void Rohr(Vector3 a,Vector3 b,float ra,float rb,int seiten,bool kappen){
   Vector3 achse=b-a;float l=achse.magnitude;if(l<1e-6f||seiten<3)return;
   Vector3 dir=achse/l;
   Vector3 hilf=Abs(dir.y)<.9f?Vector3.up:Vector3.right;
   Vector3 x=Vector3.Cross(dir,hilf).normalized;
   Vector3 y=Vector3.Cross(dir,x).normalized;
   Vector3[] pa=new Vector3[seiten],pb=new Vector3[seiten],na=new Vector3[seiten],nb=new Vector3[seiten];
   for(int k=0;k<seiten;k++){
    float w=ZweiPi*k/seiten;Vector3 rad=x*Cos(w)+y*Sin(w);
    pa[k]=a+rad*ra;pb[k]=b+rad*rb;na[k]=rad;nb[k]=rad;
   }
   for(int k=0;k<seiten;k++){
    int k2=(k+1)%seiten;
    WeichDreieck(pa[k],na[k],pa[k2],na[k2],pb[k2],nb[k2]);
    WeichDreieck(pa[k],na[k],pb[k2],nb[k2],pb[k],nb[k]);
   }
   if(kappen){
    Vector3 nA=-dir,nB=dir;
    for(int k=0;k<seiten;k++){
     int k2=(k+1)%seiten;
     WeichDreieck(a,nA,pa[k2],nA,pa[k],nA);
     WeichDreieck(b,nB,pb[k],nB,pb[k2],nB);
    }
   }
  }

  public void Ellipsoid(Vector3 c,Vector3 r,Quaternion q,int seg,int ring){
   if(seg<3)seg=3;if(ring<2)ring=2;
   Vector3 pOben=c+q*new Vector3(0f,r.y,0f);
   Vector3 nOben=(q*Vector3.up).normalized;
   Vector3 pUnten=c+q*new Vector3(0f,-r.y,0f);
   Vector3 nUnten=(q*Vector3.down).normalized;
   Vector3[] prevP=null,prevN=null;
   for(int i=1;i<ring;i++){
    float th=PI*i/ring,cy=Cos(th),sy=Sin(th);
    Vector3[] curP=new Vector3[seg],curN=new Vector3[seg];
    for(int j=0;j<seg;j++){
     float ph=ZweiPi*j/seg;
     Vector3 d=new Vector3(sy*Cos(ph),cy,sy*Sin(ph));
     Vector3 p=new Vector3(d.x*r.x,d.y*r.y,d.z*r.z);
     Vector3 n=new Vector3(d.x/Max(r.x,1e-5f),d.y/Max(r.y,1e-5f),d.z/Max(r.z,1e-5f));
     curP[j]=c+q*p;curN[j]=(q*n).normalized;
    }
    if(prevP==null){
     for(int j=0;j<seg;j++){int j2=(j+1)%seg;WeichDreieck(pOben,nOben,curP[j],curN[j],curP[j2],curN[j2]);}
    }else{
     for(int j=0;j<seg;j++){
      int j2=(j+1)%seg;
      WeichDreieck(prevP[j],prevN[j],prevP[j2],prevN[j2],curP[j2],curN[j2]);
      WeichDreieck(prevP[j],prevN[j],curP[j2],curN[j2],curP[j],curN[j]);
     }
    }
    prevP=curP;prevN=curN;
   }
   if(prevP!=null){
    for(int j=0;j<seg;j++){int j2=(j+1)%seg;WeichDreieck(prevP[j],prevN[j],pUnten,nUnten,prevP[j2],prevN[j2]);}
   }
  }

  public Mesh Fertig(string name,Material[] farben,out Material[] mats){
   var m=new Mesh();m.name=name;
   m.SetVertices(V);m.SetNormals(N);m.SetUVs(0,UV);m.SetColors(C);
   var used=new List<int>();
   for(int i=0;i<SLOTS;i++)if(T[i].Count>0)used.Add(i);
   m.subMeshCount=used.Count;
   for(int i=0;i<used.Count;i++)m.SetTriangles(T[used[i]],i);
   m.RecalculateBounds();
   mats=new Material[used.Count];
   for(int i=0;i<used.Count;i++)mats[i]=farben[used[i]];
   return m;
  }
 }

 // ---------------------------------------------------------------- Bauteile
 // Holzstaender, Streben, untere Wange und Eisenbaender (statisch).
 static Bau BaueGestell(){
  var b=new Bau();
  Quaternion id=Quaternion.identity;
  float xL=-1.085f,xR=-.425f,zP=.279f,zN=-.279f;
  float unten=-.9295f,oben=.652f;
  float hy=(oben-unten)*.5f,cy=(oben+unten)*.5f;

  b.Slot=HOLZ;b.Farbe=new Color32(202,176,145,255);
  b.Quader(new Vector3(xL,cy,zP),new Vector3(.032f,hy,.031f),id);
  b.Quader(new Vector3(xL,cy,zN),new Vector3(.032f,hy,.031f),id);
  b.Quader(new Vector3(xR,cy,zP),new Vector3(.032f,hy,.031f),id);
  b.Quader(new Vector3(xR,cy,zN),new Vector3(.032f,hy,.031f),id);

  b.Farbe=new Color32(210,184,152,255);
  b.Quader(new Vector3(-.755f,.635f,zP),new Vector3(.362f,.018f,.031f),id);
  b.Quader(new Vector3(-.755f,.635f,zN),new Vector3(.362f,.018f,.031f),id);

  b.Farbe=new Color32(188,160,130,255);
  b.Quader(new Vector3(xL,-.9110f,0f),new Vector3(.042f,.0185f,.305f),id);
  b.Quader(new Vector3(xR,-.9110f,0f),new Vector3(.042f,.0185f,.305f),id);

  b.Farbe=new Color32(198,172,142,255);
  b.Quader(new Vector3(-.755f,-.50f,zP),new Vector3(.298f,.024f,.018f),id);
  b.Quader(new Vector3(-.755f,-.50f,zN),new Vector3(.298f,.024f,.018f),id);

  b.Farbe=new Color32(194,168,138,255);
  for(int s=-1;s<=1;s+=2){
   float z=s*.279f;
   b.Balken(new Vector3(-1.060f,-.75f,z),new Vector3(-.630f,.24f,z),.046f,.038f,Vector3.forward);
   b.Balken(new Vector3(-.450f,-.75f,z),new Vector3(-.880f,.24f,z),.046f,.038f,Vector3.forward);
  }

  // Untere Holzwange.
  b.Farbe=new Color32(220,195,165,255);
  b.Quader(new Vector3(WangenMitteX,.28f,0f),new Vector3(WangenHalba,WangenHalbB,.235f),id);

  b.Slot=EISEN;b.Farbe=new Color32(200,190,175,255);
  // Eisenbaender der unteren Wange ausserhalb des Leders.
  b.Quader(new Vector3(-1.075f,.300f,0f),new Vector3(.016f,.004f,.238f),id);
  b.Quader(new Vector3(-.425f,.300f,0f),new Vector3(.016f,.004f,.238f),id);
  for(int s=-1;s<=1;s+=2){
   b.Ellipsoid(new Vector3(-1.075f,.304f,s*.170f),new Vector3(.009f,.007f,.009f),id,6,3);
   b.Ellipsoid(new Vector3(-.425f,.304f,s*.170f),new Vector3(.009f,.007f,.009f),id,6,3);
  }
  return b;
 }

 // Auslassflansch am Balg und sichtbares Mundrohr bis an den linken Kohlenrand (statisch, Eisen).
 static Bau BaueMundrohr(){
  var b=new Bau();Quaternion id=Quaternion.identity;
  b.Slot=EISEN;b.Farbe=new Color32(170,160,150,255);
  b.Quader(new Vector3(-.392f,.285f,0f),new Vector3(.012f,.065f,.075f),id);
  for(int s=-1;s<=1;s+=2){
   b.Ellipsoid(new Vector3(-.392f,.320f,s*.079f),new Vector3(.007f,.007f,.005f),id,6,3);
   b.Ellipsoid(new Vector3(-.392f,.250f,s*.079f),new Vector3(.007f,.007f,.005f),id,6,3);
  }
  b.Farbe=new Color32(158,150,142,255);
  b.Rohr(new Vector3(-.386f,.285f,0f),new Vector3(-.348f,.285f,0f),.040f,.040f,10,true);
  b.Rohr(new Vector3(-.348f,.285f,0f),new Vector3(-.280f,.172f,0f),.032f,.032f,10,true);
  b.Rohr(new Vector3(-.280f,.172f,0f),new Vector3(-.252f,.078f,0f),.028f,.028f,10,true);
  b.Rohr(new Vector3(-.252f,.078f,0f),new Vector3(-.208f,.066f,0f),.025f,.025f,10,true);
  b.Rohr(new Vector3(-.208f,.066f,0f),new Vector3(-.184f,.058f,0f),.027f,.032f,12,true);
  b.Ellipsoid(new Vector3(-.348f,.285f,0f),new Vector3(.042f,.042f,.042f),id,10,3);
  b.Ellipsoid(new Vector3(-.280f,.172f,0f),new Vector3(.036f,.036f,.036f),id,8,3);
  b.Ellipsoid(new Vector3(-.252f,.078f,0f),new Vector3(.031f,.031f,.031f),id,8,3);
  b.Ellipsoid(new Vector3(-.208f,.066f,0f),new Vector3(.028f,.028f,.028f),id,8,3);
  // Zwei erhabene Ringe am Rohr.
  b.Rohr(new Vector3(-.335f,.262f,0f),new Vector3(-.323f,.242f,0f),.036f,.036f,10,true);
  b.Rohr(new Vector3(-.226f,.071f,0f),new Vector3(-.214f,.067f,0f),.029f,.029f,10,true);
  return b;
 }

 // Obere bewegliche Holzwange mit Eisenbaendern, Eckblechen und Nieten.
 static Bau BaueOberwange(){
  var b=new Bau();
  Quaternion id=Quaternion.identity;
  b.Slot=HOLZ;b.Farbe=new Color32(222,196,164,255);
  b.Quader(Vector3.zero,new Vector3(WangenHalba,WangenHalbB,WangenHalbT),id);

  b.Slot=EISEN;b.Farbe=new Color32(198,188,172,255);
  float[] sx={-.32f,0f,.32f};
  for(int i=0;i<sx.Length;i++)b.Quader(new Vector3(sx[i],.024f,0f),new Vector3(.014f,.004f,.226f),id);
  for(int s1=-1;s1<=1;s1+=2)for(int s2=-1;s2<=1;s2+=2)
   b.Quader(new Vector3(s1*.30f,0f,s2*.227f),new Vector3(.055f,.013f,.004f),id);
  for(int i=0;i<sx.Length;i++)for(int s=-1;s<=1;s+=2)
   b.Ellipsoid(new Vector3(sx[i],.031f,s*.155f),new Vector3(.010f,.006f,.010f),id,6,3);
  float[] rx={-.25f,.25f};
  for(int i=0;i<rx.Length;i++)for(int s=-1;s<=1;s+=2)
   b.Ellipsoid(new Vector3(rx[i],0f,s*.228f),new Vector3(.011f,.011f,.006f),id,6,3);
  // Kugelkopf fuer die Zugstange.
  b.Ellipsoid(new Vector3(-.09f,.028f,0f),new Vector3(.019f,.014f,.019f),id,8,3);
  return b;
 }

 static Vector3[] LederRing(float y,float xa,float xb,float w,float c){
  return new Vector3[]{
   new Vector3(xb-c,y,w),new Vector3(xb,y,w-c),new Vector3(xb,y,-w+c),new Vector3(xb-c,y,-w),
   new Vector3(xa+c,y,-w),new Vector3(xa,y,-w+c),new Vector3(xa,y,w-c),new Vector3(xa+c,y,w)
  };
 }

 // Faltenbalg aus Leder: 13 Ringe, 6 Berge und Taeler; lokale Hoehe 0..1 wird in Y gestreckt.
 static Bau BaueFaltleder(){
  var b=new Bau();b.Slot=HOLZ;
  const int ringe=13;
  Vector3[][] r=new Vector3[ringe][];
  for(int k=0;k<ringe;k++){
   bool berg=(k%2)==1;
   float w=berg ? .222f : .203f;
   float xa=-1.045f-(berg ? .007f : 0f);
   float xb=-.455f+(berg ? .007f : 0f);
   r[k]=LederRing(k/(float)(ringe-1),xa,xb,w,.018f);
  }
  for(int k=0;k<ringe-1;k++){
   b.Farbe=(k%2==0)?new Color32(176,154,132,255):new Color32(198,174,148,255);
   for(int j=0;j<8;j++){
    int j2=(j+1)%8;
    Vector3 a=r[k][j],bb=r[k][j2],c=r[k+1][j2],d=r[k+1][j];
    float mx=(a.x+bb.x+c.x+d.x)*.25f-WangenMitteX;
    float mz=(a.z+bb.z+c.z+d.z)*.25f;
    if(mx*mx+mz*mz<1e-8f)mz=1f;
    b.Flaeche(a,bb,c,d,new Vector3(mx,0f,mz));
   }
  }
  b.Farbe=new Color32(150,130,112,255);
  for(int j=1;j<7;j++)b.Dreieck(r[0][0],r[0][j],r[0][j+1],Vector3.down);
  for(int j=1;j<7;j++)b.Dreieck(r[ringe-1][0],r[ringe-1][j],r[ringe-1][j+1],Vector3.up);
  return b;
 }

 // Hebel im lokalen Drehpunkt; Arm zeigt nach -X, Drehung erfolgt um Z.
 static Bau BaueHebel(){
  var b=new Bau();Quaternion id=Quaternion.identity;
  b.Slot=HOLZ;b.Farbe=new Color32(214,188,156,255);
  b.Balken(Vector3.zero,new Vector3(-.60f,0f,0f),.034f,.030f,Vector3.up);
  b.Rohr(new Vector3(-.59f,0f,-.085f),new Vector3(-.59f,0f,.085f),.021f,.021f,8,true);

  b.Slot=EISEN;b.Farbe=new Color32(200,190,176,255);
  float[] bx={-.10f,-.30f,-.52f};
  for(int i=0;i<bx.Length;i++)b.Quader(new Vector3(bx[i],0f,0f),new Vector3(.012f,.018f,.019f),id);
  b.Ellipsoid(Vector3.zero,new Vector3(.045f,.040f,.030f),id,8,3);
  b.Rohr(new Vector3(-.59f,0f,.062f),new Vector3(-.59f,0f,.078f),.024f,.024f,8,true);
  b.Rohr(new Vector3(-.59f,0f,-.078f),new Vector3(-.59f,0f,-.062f),.024f,.024f,8,true);
  b.Ellipsoid(new Vector3(-.59f,0f,.086f),new Vector3(.024f,.024f,.012f),id,6,3);
  b.Ellipsoid(new Vector3(-.59f,0f,-.086f),new Vector3(.024f,.024f,.012f),id,6,3);
  b.Ellipsoid(new Vector3(HebelArmX,HebelArmY,0f),new Vector3(.014f,.012f,.014f),id,6,3);
  return b;
 }

 // Zugstange zwischen oberer Wange und Hebel; lokale Einheitshoehe -0.5..+0.5.
 static Bau BaueZugstange(){
  var b=new Bau();b.Slot=EISEN;b.Farbe=new Color32(190,182,170,255);
  b.Rohr(new Vector3(0f,-.5f,0f),new Vector3(0f,.5f,0f),.009f,.009f,8,true);
  b.Rohr(new Vector3(0f,-.49f,0f),new Vector3(0f,-.47f,0f),.013f,.013f,8,true);
  b.Rohr(new Vector3(0f,.47f,0f),new Vector3(0f,.49f,0f),.013f,.013f,8,true);
  return b;
 }

 // Kleine eiserne Aschenschale mit Rand und unregelmaessigen dunklen Kohlenstuecken.
 static Bau BaueKohlen(){
  var b=new Bau();b.Slot=EISEN;
  b.Farbe=new Color32(178,162,145,255);
  float rA=.166f,rI=.150f,h=.022f;int seg=18;
  for(int k=0;k<seg;k++){
   float a0=k*ZweiPi/seg,a1=(k+1)*ZweiPi/seg,am=(a0+a1)*.5f;
   float c0=Cos(a0),s0=Sin(a0),c1=Cos(a1),s1=Sin(a1);
   Vector3 o0=new Vector3(c0*rA,0f,s0*rA),o1=new Vector3(c1*rA,0f,s1*rA);
   Vector3 q0=new Vector3(c0*rA,h,s0*rA),q1=new Vector3(c1*rA,h,s1*rA);
   Vector3 i0=new Vector3(c0*rI,0f,s0*rI),i1=new Vector3(c1*rI,0f,s1*rI);
   Vector3 j0=new Vector3(c0*rI,h,s0*rI),j1=new Vector3(c1*rI,h,s1*rI);
   Vector3 radial=new Vector3(Cos(am),0f,Sin(am));
   b.Flaeche(o0,o1,q1,q0,radial);
   b.Flaeche(q0,q1,j1,j0,Vector3.up);
   b.Flaeche(j0,j1,i1,i0,-radial);
   b.Flaeche(i0,i1,o1,o0,Vector3.down);
  }
  for(int i=0;i<14;i++){
   float a=i*ZweiPi/14f+.19f*Sin(i*2.37f+.4f);
   float rad=.028f+.100f*((i*5+2)%7)/6f;
   float rx=.020f+.014f*((i*3+1)%4)/3f;
   float rz=.018f+.013f*((i*5+4)%4)/3f;
   float ry=.020f+.016f*((i*7+1)%5)/4f;
   float basis=.008f+.004f*((i*11+3)%5)/4f;
   float cx=Cos(a)*rad,cz=Sin(a)*rad,cy=basis+ry;
   int sSeg=(i%2==0)?7:8;int sRing=(i%3==0)?4:3;
   Quaternion q=Quaternion.Euler(5f*Sin(i*1.9f),i*33.7f,4f*Cos(i*2.3f));
   int hell=112+((i*17+9)%42);
   b.Farbe=new Color32((byte)hell,(byte)(hell*.95f),(byte)(hell*.86f),255);
   b.Ellipsoid(new Vector3(cx,cy,cz),new Vector3(rx,ry,rz),q,sSeg,sRing);
  }
  return b;
 }

 // Gluehende Kerne zwischen den Kohlen; wird ueber MaterialPropertyBlock und Skalierung gepulst.
 static Bau BaueGlut(){
  var b=new Bau();b.Slot=GLUT;b.Farbe=new Color32(255,170,90,255);
  b.Ellipsoid(new Vector3(0f,.033f,0f),new Vector3(.070f,.028f,.062f),Quaternion.identity,10,4);
  for(int j=0;j<8;j++){
   float w=j*ZweiPi/8f+.35f;
   float rad=.050f+.038f*((j*3+1)%4)/3f;
   float rx=.018f+.008f*((j*2)%3)/2f;
   float rz=.015f+.008f*((j*5)%3)/2f;
   float ry=.014f+.004f*(j%2);
   float cy=.044f+.004f*(j%3);
   float cx=Cos(w)*rad,cz=Sin(w)*rad;
   b.Farbe=new Color32(255,(byte)(150+((j*13)%40)),(byte)(70+((j*17)%35)),255);
   b.Ellipsoid(new Vector3(cx,cy,cz),new Vector3(rx,ry,rz),Quaternion.Euler(0f,j*41f,0f),7,3);
  }
  return b;
 }

 // ---------------------------------------------------------------- Pruefung
 static void Muss(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Werkesse: "+was);
 }

 static string F(float x){return x.ToString("F3",CultureInfo.InvariantCulture);}

 sealed class StoffStand {
  public Material stoff;
  public bool hatFarbe,hatDye,hatFeuer,hatEmission;
  public Color farbe,emission;
  public Vector4 dye,feuer;
  public static StoffStand Lies(Material m){
   var s=new StoffStand();s.stoff=m;
   if(m==null)return s;
   s.hatFarbe=m.HasProperty("_Color");if(s.hatFarbe)s.farbe=m.GetColor("_Color");
   s.hatDye=m.HasProperty("_Dye");if(s.hatDye)s.dye=m.GetVector("_Dye");
   s.hatFeuer=m.HasProperty("_Fire");if(s.hatFeuer)s.feuer=m.GetVector("_Fire");
   s.hatEmission=m.HasProperty("_EmissionColor");if(s.hatEmission)s.emission=m.GetColor("_EmissionColor");
   return s;
  }
  public bool Gleich(StoffStand a){
   if(stoff!=a.stoff)return false;
   if(hatFarbe!=a.hatFarbe||hatDye!=a.hatDye||hatFeuer!=a.hatFeuer||hatEmission!=a.hatEmission)return false;
   if(hatFarbe&&farbe!=a.farbe)return false;
   if(hatDye&&dye!=a.dye)return false;
   if(hatFeuer&&feuer!=a.feuer)return false;
   if(hatEmission&&emission!=a.emission)return false;
   return true;
  }
 }

 static Material PruefStoff(string name,Color farbe){
  Shader sh=Schatten();
  if(sh==null)return null;
  var m=new Material(sh);m.name=name;
  if(m.HasProperty("_Color"))m.SetColor("_Color",farbe);
  if(m.HasProperty("_Dye"))m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,1f));
  if(m.HasProperty("_Fire"))m.SetVector("_Fire",new Vector4(2.4f,.55f,.10f,0f));
  if(m.HasProperty("_Param"))m.SetVector("_Param",new Vector4(.2f,.6f,0f,1f));
  return m;
 }

 static void WegAussen(UnityEngine.Object o){
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 static Vector3 TeilPunkt(Transform t,Vector3 v){
  return t.localPosition+t.localRotation*Vector3.Scale(t.localScale,v);
 }

 static void TeilGrenzen(Transform t,out Vector3 mn,out Vector3 mx){
  mn=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
  mx=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
  MeshFilter mf=t.GetComponent<MeshFilter>();
  if(mf==null||mf.sharedMesh==null)return;
  Vector3[] vs=mf.sharedMesh.vertices;
  for(int i=0;i<vs.Length;i++){
   Vector3 p=TeilPunkt(t,vs[i]);
   mn=Vector3.Min(mn,p);mx=Vector3.Max(mx,p);
  }
 }

 static void Grenzen(Werkesse w,out Vector3 mn,out Vector3 mx){
  mn=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
  mx=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
  for(int i=0;i<w.wurzel.childCount;i++){
   Transform t=w.wurzel.GetChild(i);
   Vector3 a,b;TeilGrenzen(t,out a,out b);
   if(a.x<float.PositiveInfinity){mn=Vector3.Min(mn,a);mx=Vector3.Max(mx,b);}
  }
 }

 static void PruefeBox(Vector3 mn,Vector3 mx,string wo){
  const float e=1e-4f;
  Muss(mn.x>=MinX-e&&mx.x<=MaxX+e&&mn.y>=MinY-e&&mx.y<=MaxY+e&&mn.z>=MinZ-e&&mx.z<=MaxZ+e,
   wo+": ausserhalb der Box x "+F(mn.x)+".."+F(mx.x)+", y "+F(mn.y)+".."+F(mx.y)+", z "+F(mn.z)+".."+F(mx.z));
 }

 static void PruefeKohlenTeil(Transform t,string wo,float minR,float minY){
  MeshFilter mf=t.GetComponent<MeshFilter>();
  Muss(mf!=null&&mf.sharedMesh!=null,wo+": Kohlenmesh fehlt");
  Vector3[] vs=mf.sharedMesh.vertices;
  float maxR=0f,maxY=0f,minYGe=float.PositiveInfinity;
  for(int i=0;i<vs.Length;i++){
   Vector3 p=TeilPunkt(t,vs[i]);
   float r=Sqrt(p.x*p.x+p.z*p.z);
   if(r>maxR)maxR=r;
   if(p.y>maxY)maxY=p.y;
   if(p.y<minYGe)minYGe=p.y;
   Muss(r<=KohleRadius+2e-4f,wo+": Kohlenradius "+F(r)+" ueber "+F(KohleRadius));
   Muss(p.y>=-2e-4f&&p.y<=KohleHoehe+2e-4f,wo+": Kohlenhoehe "+F(p.y)+" ausserhalb 0.."+F(KohleHoehe));
  }
  Muss(maxR>minR&&maxY>minY,wo+": Kohlen zu klein (r "+F(maxR)+", y "+F(maxY)+")");
 }

 static void MessLauf(Werkesse w,float dt,int schritte,out float minSp,out float maxSp,out float maxLu,out float maxGl){
  minSp=float.PositiveInfinity;maxSp=float.NegativeInfinity;maxLu=0f;maxGl=0f;
  for(int i=0;i<schritte;i++){
   w.Tick(dt,1f);
   float sp=w.Spalt;
   if(sp<minSp)minSp=sp;if(sp>maxSp)maxSp=sp;
   if(w.Luftstoss>maxLu)maxLu=w.Luftstoss;
   if(w.Glutpuls>maxGl)maxGl=w.Glutpuls;
  }
 }

 // Reproduzierbare Regelpruefung ohne Szene/Dateien; nur Unity-Laufzeit fuer Mesh/GameObject noetig.
 public static string Pruefen(){
  int lebend0=Lebend;
  var eltern=new GameObject("Werkesse-Pruefung");
  var elternZ=new GameObject("Werkesse-Pruefung-Dispose");
  Material holz=PruefStoff("Werkesse Pruefholz",new Color(.40f,.27f,.15f,1f));
  Material eisen=PruefStoff("Werkesse Pruefeisen",new Color(.46f,.46f,.48f,1f));
  Material glut=PruefStoff("Werkesse Pruefglut",new Color(.96f,.30f,.08f,1f));
  var alle=new List<Werkesse>();
  string bericht="";
  try{
   Muss(holz!=null&&eisen!=null&&glut!=null,"kein Pruefshader verfuegbar");
   var stoffe=new StoffStand[]{StoffStand.Lies(holz),StoffStand.Lies(eisen),StoffStand.Lies(glut)};

   var w=new Werkesse(eltern.transform,holz,eisen,glut);alle.Add(w);
   Muss(w.Wurzel!=null&&w.Wurzel.parent==eltern.transform,"Wurzel nicht angehaengt");
   Muss(w.Wurzel.localPosition==Vector3.zero&&w.Wurzel.localRotation==Quaternion.identity&&w.Wurzel.localScale==Vector3.one,"Wurzel nicht neutral");
   Muss(eltern.transform.childCount==1,"genau ein Wurzelobjekt erwartet");
   Muss(w.RendererAnzahl==8&&w.RendererAnzahl<=MaxRenderer,"Rendererzahl "+w.RendererAnzahl);
   Muss(w.Stoffmaske==7,"Stoffmaske "+w.Stoffmaske);
   var rs=w.Wurzel.GetComponentsInChildren<MeshRenderer>(true);
   Muss(rs.Length==w.RendererAnzahl&&rs.Length<=MaxRenderer,"Rendererzahl in Szene "+rs.Length);
   Muss(w.Wurzel.GetComponentsInChildren<Collider>(true).Length==0,"Collider vorhanden");
   Muss(w.Wurzel.GetComponentsInChildren<Rigidbody>(true).Length==0,"Rigidbody vorhanden");
   Muss(w.Wurzel.GetComponentsInChildren<Light>(true).Length==0,"zusaetzliches Licht vorhanden");
   Muss(w.Wurzel.GetComponentsInChildren<MeshFilter>(true).Length==rs.Length,"MeshFilterzahl");

   int trisSumme=0,slotSumme=0;int[] gesehen=new int[3];
   for(int ri=0;ri<rs.Length;ri++){
    MeshRenderer r=rs[ri];
    MeshFilter mf=r.GetComponent<MeshFilter>();
    Muss(mf!=null&&mf.sharedMesh!=null,"MeshFilter oder Mesh fehlt");
    Mesh m=mf.sharedMesh;
    Muss(!string.IsNullOrEmpty(m.name)&&m.name.StartsWith("Werkesse",StringComparison.Ordinal),"Meshname fehlt");
    Muss(m.subMeshCount>=1&&m.subMeshCount<=MaxSlots&&r.sharedMaterials.Length==m.subMeshCount,"Submeshes und Materialien passen nicht");
    slotSumme+=r.sharedMaterials.Length;
    for(int sm=0;sm<r.sharedMaterials.Length;sm++){
     Material st=r.sharedMaterials[sm];
     Muss(st!=null,"Material fehlt");
     int si=st==holz?0:st==eisen?1:st==glut?2:-1;
     Muss(si>=0,"fremdes Material");
     gesehen[si]=1;
    }
    Vector3[] vs=m.vertices;Vector3[] ns=m.normals;
    Muss(vs.Length==ns.Length&&vs.Length>0,"Eckpunkte oder Normalen fehlen");
    for(int k=0;k<vs.Length;k++){
     Muss(Endlich(vs[k].x)&&Endlich(vs[k].y)&&Endlich(vs[k].z),"ungueltiger Eckpunkt");
     Muss(Endlich(ns[k].x)&&Endlich(ns[k].y)&&Endlich(ns[k].z)&&ns[k].sqrMagnitude>.9f&&ns[k].sqrMagnitude<1.1f,"Normale ungueltig");
    }
    for(int sm=0;sm<m.subMeshCount;sm++){
     int[] ix=m.GetTriangles(sm);
     Muss(ix.Length>0&&ix.Length%3==0,"leeres Submesh");
     for(int k=0;k<ix.Length;k+=3){
      int ia=ix[k],ib=ix[k+1],ic=ix[k+2];
      Vector3 cr=Vector3.Cross(vs[ib]-vs[ia],vs[ic]-vs[ia]);
      Muss(cr.sqrMagnitude>1e-12f,"entartetes Dreieck");
      Muss(Vector3.Dot(cr,ns[ia])>0f&&Vector3.Dot(cr,ns[ib])>0f&&Vector3.Dot(cr,ns[ic])>0f,"Normale nicht positiv");
      trisSumme++;
     }
    }
   }
   Muss(trisSumme==w.DreieckeAnzahl&&trisSumme>=1500&&trisSumme<=MaxDreiecke,"Dreiecke "+trisSumme+" ausserhalb 1500.."+MaxDreiecke);
   Muss(slotSumme==w.MaterialSlots&&slotSumme>=3,"Materialslots "+slotSumme);
   Muss(gesehen[0]==1&&gesehen[1]==1&&gesehen[2]==1,"nicht alle Materialien genutzt");

   Vector3 mn,mx;Grenzen(w,out mn,out mx);
   PruefeBox(mn,mx,"Ruhe");
   Muss(mn.y<=-.925f,"Holzstaender reicht nicht zum Boden: "+F(mn.y));
   Vector3 wmn,wmx;TeilGrenzen(w.oberwange,out wmn,out wmx);
   Muss(wmx.x<=-.34f,"Bewegliche Wange ragt in die Esse: "+F(wmx.x));
   PruefeKohlenTeil(w.kohlen,"Kohlen Ruhe",KohleRadius*.75f,KohleHoehe*.7f);
   PruefeKohlenTeil(w.glut,"Glut Ruhe",.09f,.05f);
   bool mund=false;
   Vector3[] rohrVs=w.mundrohr.GetComponent<MeshFilter>().sharedMesh.vertices;
   for(int i=0;i<rohrVs.Length;i++){
    Vector3 p=TeilPunkt(w.mundrohr,rohrVs[i]);
    if(p.x>=-.192f&&p.x<=-.174f&&Abs(p.z)<=.036f&&p.y>=.02f&&p.y<=.10f)mund=true;
   }
   Muss(mund,"Mundrohr endet nicht am linken Kohlenrand");
   Muss(w.Huelle.size.x>.9f&&w.Huelle.min.y<=-.925f,"Huelle unvollstaendig");

   PropertyInfo pi=typeof(Werkesse).GetProperty("Luftstoss",BindingFlags.Public|BindingFlags.Instance);
   Muss(pi!=null&&pi.PropertyType==typeof(float)&&pi.GetGetMethod()!=null&&pi.GetSetMethod(true)==null,"Luftstoss nicht nur lesbar");

   // Ruhezustand: Leerlauf pumpt nicht und bleibt exakt stehen.
   Vector3 ruheOber=w.oberwange.localPosition,ruheLeder=w.faltleder.localScale,ruheGlut=w.glut.localScale;
   Quaternion ruheHebel=w.hebel.localRotation;Vector3 ruheStab=w.zugstange.localPosition;
   Muss(w.Luftstoss==0f&&w.Glutpuls==0f&&Abs(w.Spalt-RestSpalt)<1e-6f,"Ruhezustand am Anfang nicht still");
   for(int i=0;i<180;i++)w.Tick((i%2==0)?1f/60f:1f/120f,0f);
   w.Tick(1f/30f,0f);w.Tick(1f/120f,0f);
   Muss(w.Luftstoss==0f&&w.Glutpuls==0f&&Abs(w.Spalt-RestSpalt)<1e-6f,"Leerlauf pumpt");
   Muss((w.oberwange.localPosition-ruheOber).sqrMagnitude<1e-10f&&(w.faltleder.localScale-ruheLeder).sqrMagnitude<1e-10f&&Quaternion.Angle(w.hebel.localRotation,ruheHebel)<1e-4f&&(w.glut.localScale-ruheGlut).sqrMagnitude<1e-10f&&(w.zugstange.localPosition-ruheStab).sqrMagnitude<1e-10f,"Ruhe bewegt sich");

   // Arbeit bei dt 1/30: sichtbarer Hub, Luftstoss, Glutpuls, Box und Kohlen in jedem Schritt.
   float minSp=float.PositiveInfinity,maxSp=float.NegativeInfinity,minHeb=999f,maxHeb=-999f,maxLuft=0f,minLuft=9f,maxGlutY=0f,minGlutY=9f;
   for(int i=0;i<180;i++){
    w.Tick(1f/30f,1f);
    float sp=w.Spalt;if(sp<minSp)minSp=sp;if(sp>maxSp)maxSp=sp;
    if(w.Hebelwinkel<minHeb)minHeb=w.Hebelwinkel;if(w.Hebelwinkel>maxHeb)maxHeb=w.Hebelwinkel;
    if(w.Luftstoss<minLuft)minLuft=w.Luftstoss;if(w.Luftstoss>maxLuft)maxLuft=w.Luftstoss;
    float gy=w.glut.localScale.y;if(gy<minGlutY)minGlutY=gy;if(gy>maxGlutY)maxGlutY=gy;
    Vector3 fmn,fmx;Grenzen(w,out fmn,out fmx);PruefeBox(fmn,fmx,"Arbeit");
    PruefeKohlenTeil(w.glut,"Glut Arbeit",.09f,.05f);
   }
   Muss(maxSp-minSp>=.18f&&Abs((maxSp-minSp)*.5f-HubSpalt)<.003f,"Pumphub "+F(maxSp-minSp));
   Muss(maxHeb-minHeb>=11f,"Hebelweg zu klein: "+F(maxHeb-minHeb)+" Grad");
   Muss(minLuft>=-1e-5f&&maxLuft<=1f+1e-5f&&maxLuft>=.95f,"Luftstoss max "+F(maxLuft)+", min "+F(minLuft));
   Muss(maxGlutY-minGlutY>=.12f,"Glutpuls zu schwach: "+F(minGlutY)+".."+F(maxGlutY));
   Muss(stoffe[0].Gleich(StoffStand.Lies(holz))&&stoffe[1].Gleich(StoffStand.Lies(eisen))&&stoffe[2].Gleich(StoffStand.Lies(glut)),"Material wurde veraendert");

   // Leerlauf nach der Arbeit: sofort Ruhepose, kein Nachpumpen.
   w.Tick(1f/60f,0f);
   Muss(w.Luftstoss==0f&&w.Glutpuls==0f&&Abs(w.Spalt-RestSpalt)<1e-6f,"Leerlauf nach Arbeit pumpt");
   Vector3 nOber=w.oberwange.localPosition,nLeder=w.faltleder.localScale,nGlut=w.glut.localScale;
   for(int i=0;i<30;i++)w.Tick(1f/60f,0f);
   Muss((w.oberwange.localPosition-nOber).sqrMagnitude<1e-10f&&(w.faltleder.localScale-nLeder).sqrMagnitude<1e-10f&&(w.glut.localScale-nGlut).sqrMagnitude<1e-10f&&w.Luftstoss==0f,"Nachlauf im Leerlauf");

   // Amplituden bei dt 1/30 und dt 1/120 ueber dieselbe Dauer (6 s).
   var d30=new Werkesse(eltern.transform,holz,eisen,glut);alle.Add(d30);
   var d120=new Werkesse(eltern.transform,holz,eisen,glut);alle.Add(d120);
   float aMin30,aMax30,aLu30,aGl30,aMin120,aMax120,aLu120,aGl120;
   MessLauf(d30,1f/30f,180,out aMin30,out aMax30,out aLu30,out aGl30);
   MessLauf(d120,1f/120f,720,out aMin120,out aMax120,out aLu120,out aGl120);
   Muss(Abs((aMax30-aMin30)*.5f-HubSpalt)<.003f&&Abs((aMax120-aMin120)*.5f-HubSpalt)<.003f,"Amplituden ausserhalb Sollhub");
   Muss(Abs(aMax30-aMax120)<.004f&&Abs(aMin30-aMin120)<.004f,"Spalt extrema dt-abhaengig: "+F(aMax30)+"/"+F(aMax120)+" "+F(aMin30)+"/"+F(aMin120));
   Muss(Abs(aLu30-aLu120)<.02f&&LuftstossOk(d30)&&LuftstossOk(d120),"Luftstoss dt-abhaengig");
   Muss(Abs(aGl30-aGl120)<.02f,"Glutpuls dt-abhaengig");

   // Muellwerte duerfen den Zustand nicht sprengen.
   w.Tick(float.NaN,float.NaN);w.Tick(-1f,2f);w.Tick(1000f,-3f);w.Tick(float.PositiveInfinity,float.PositiveInfinity);
   Muss(Endlich(w.Spalt)&&w.Spalt>=MinSpalt-1e-5f&&w.Spalt<=MaxSpalt+1e-5f,"Spalt nach Muellwerten "+F(w.Spalt));
   Muss(Endlich(w.Luftstoss)&&w.Luftstoss>=0f&&w.Luftstoss<=1f,"Luftstoss nach Muellwerten");
   Muss(Endlich(w.Hebelwinkel)&&Endlich(w.Glutpuls)&&w.Glutpuls>=0f&&w.Glutpuls<=1f,"Zustand nach Muellwerten");
   Vector3 zmin,zmax;Grenzen(w,out zmin,out zmax);PruefeBox(zmin,zmax,"Muellwerte");

   // Dispose: vollstaendig, wiederholbar, danach wirkungslos.
   int vorZ=Lebend;
   var z=new Werkesse(elternZ.transform,holz,eisen,glut);
   Muss(Lebend>vorZ,"keine eigenen Ressourcen gezaehlt");
   z.Dispose();z.Dispose();
   Muss(z.Entsorgt&&z.Wurzel==null&&z.RendererAnzahl==0&&z.DreieckeAnzahl==0&&z.Luftstoss==0f&&z.Glutpuls==0f,"Dispose unvollstaendig");
   Muss(Lebend==vorZ,"Ressourcenleck nach Dispose: "+(Lebend-vorZ));
   Muss(elternZ.transform.childCount==0,"Kinder nach Dispose");
   z.Tick(1f/60f,1f);
   Muss(Lebend==vorZ&&z.Wurzel==null&&z.Luftstoss==0f,"Tick nach Dispose veraendert Zustand");
   var frei=new Werkesse(null,holz,eisen,glut);
   frei.Tick(1f/60f,1f);frei.Dispose();
   Muss(frei.Entsorgt&&frei.Wurzel==null,"Dispose ohne Elternteil");

   bericht="Werkesse ok: "+w.RendererAnzahl+" Renderer, "+trisSumme+"/"+MaxDreiecke+" Dreiecke, Huelle x "+F(mn.x)+".."+F(mx.x)+", y "+F(mn.y)+".."+F(mx.y)+", z "+F(mn.z)+".."+F(mx.z)+", Spalt "+F(minSp)+".."+F(maxSp)+", Luftstoss max "+F(maxLuft)+", Glutpuls max "+F(maxGlutY);

   for(int i=0;i<alle.Count;i++)alle[i].Dispose();
   alle.Clear();
   Muss(Lebend==lebend0,"Ressourcenleck: "+(Lebend-lebend0)+" Objekte");
   Muss(eltern.transform.childCount==0,"Kinder nach Dispose");
  }
  finally{
   for(int i=0;i<alle.Count;i++)if(alle[i]!=null)alle[i].Dispose();
   WegAussen(holz);WegAussen(eisen);WegAussen(glut);
   WegAussen(eltern);WegAussen(elternZ);
  }
  Muss(Lebend==lebend0,"Ressourcenleck nach Pruefung: "+(Lebend-lebend0));
  return bericht;
 }

 static bool LuftstossOk(Werkesse w){
  return w.Luftstoss>=0f&&w.Luftstoss<=1f;
 }
}
}
