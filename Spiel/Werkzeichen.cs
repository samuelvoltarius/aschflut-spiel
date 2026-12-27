using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Reine Sichtdekoration: je Beruf eine Gruppe tragbarer Guertelwerkzeuge als selbst erzeugte, zusammengefasste
// Meshes (kein Primitiv, kein Collider, keine Mechanik, kein Inventar). Lokale Aufhaengung: oberer Mittelpunkt
// bei y=0, +Z Sichtseite nach aussen, +Y oben. Die Gruppe haengt nach -Y (max .27 m) und ragt hoechstens .08 m nach +Z.
// Anschluss: new Werkzeichen(eltern,"schmied",holz,metall); jeden Frame Tick(dt,gang,zeit); am Ende Dispose().
public sealed partial class Werkzeichen : IDisposable {
 public const float MinBreite=.1f,MaxBreite=.2f,MinHoehe=.2f,MaxHoehe=.27f,MaxTiefe=.08f;
 public const int MaxDreiecke=2600,MaxRenderer=2,MaxSlots=6;
 public const float MaxRoll=5f,MaxNick=3.5f;   // Grad, vor Berufsfaktor (hoechstens 1.15)

 const int HOLZ=0,LEDER=1,STOFF=2,GARN=3,METALL=4,MESSING=5,SLOTS=6;
 static readonly string[] SCHLUESSEL={"mueller","baecker","feld","schmied","heiler","fischer","bau","tischler","handel","schreiber","wirt","koch","wache","alchemist","imker","gerber"};
 // Gewichtung des Wippens: Schwere Rolle schwingt wenig, loses Tuch und Garn mehr.
 static readonly float[] TRAEGE={1.1f,.85f,.9f,.6f,1f,1.15f,1f,.8f,.7f,.95f,.75f,.9f,.65f,.7f,.8f,.85f};
 // Farben der abgeleiteten Stoffe je Beruf: Leder, Tuch, Garn/Kraut, Messing.
 static readonly Color[][] FARBE={
  new[]{new Color(.30f,.20f,.12f),new Color(.86f,.84f,.76f),new Color(.72f,.62f,.42f),new Color(.74f,.58f,.24f)},
  new[]{new Color(.38f,.24f,.13f),new Color(.93f,.90f,.82f),new Color(.80f,.70f,.50f),new Color(.76f,.60f,.26f)},
  new[]{new Color(.28f,.19f,.10f),new Color(.55f,.50f,.38f),new Color(.62f,.55f,.32f),new Color(.72f,.56f,.22f)},
  new[]{new Color(.17f,.11f,.07f),new Color(.20f,.18f,.17f),new Color(.30f,.26f,.22f),new Color(.80f,.60f,.20f)},
  new[]{new Color(.35f,.26f,.15f),new Color(.62f,.70f,.55f),new Color(.30f,.42f,.18f),new Color(.82f,.67f,.30f)},
  new[]{new Color(.22f,.17f,.12f),new Color(.36f,.44f,.46f),new Color(.40f,.33f,.16f),new Color(.70f,.52f,.22f)},
  new[]{new Color(.52f,.36f,.20f),new Color(.72f,.22f,.16f),new Color(.86f,.82f,.62f),new Color(.78f,.62f,.28f)},
  new[]{new Color(.46f,.21f,.11f),new Color(.74f,.70f,.60f),new Color(.50f,.38f,.26f),new Color(.74f,.58f,.26f)},
  new[]{new Color(.14f,.09f,.12f),new Color(.16f,.24f,.48f),new Color(.55f,.10f,.10f),new Color(.86f,.72f,.30f)},
  new[]{new Color(.25f,.28f,.20f),new Color(.62f,.18f,.20f),new Color(.46f,.46f,.34f),new Color(.80f,.66f,.32f)},
  new[]{new Color(.33f,.22f,.13f),new Color(.58f,.30f,.22f),new Color(.66f,.58f,.44f),new Color(.79f,.62f,.27f)},
  new[]{new Color(.27f,.17f,.10f),new Color(.80f,.77f,.70f),new Color(.78f,.73f,.60f),new Color(.75f,.59f,.25f)},
  new[]{new Color(.19f,.14f,.10f),new Color(.30f,.22f,.20f),new Color(.70f,.62f,.47f),new Color(.73f,.57f,.23f)},
  new[]{new Color(.24f,.16f,.14f),new Color(.24f,.46f,.44f),new Color(.45f,.28f,.42f),new Color(.81f,.64f,.29f)},
  new[]{new Color(.43f,.29f,.16f),new Color(.70f,.66f,.54f),new Color(.80f,.60f,.22f),new Color(.77f,.55f,.24f)},
  new[]{new Color(.31f,.19f,.11f),new Color(.60f,.42f,.27f),new Color(.52f,.36f,.22f),new Color(.71f,.55f,.24f)}
 };

 // Zaehlt lebende, von Werkzeichen besessene Unity-Objekte (Mesh, Material, GameObject).
 public static int Lebend{get;private set;}

 readonly List<UnityEngine.Object> besitz=new List<UnityEngine.Object>();
 readonly List<Mesh> netze=new List<Mesh>();
 readonly float traege;
 GameObject wurzel;
 bool entsorgt;
 float roll,nick;

 public string Beruf{get;private set;}
 public GameObject Wurzel=>wurzel;
 public bool Entsorgt=>entsorgt;
 public int DreieckeAnzahl{get;private set;}
 public int RendererAnzahl{get;private set;}
 public int MaterialSlots{get;private set;}
 public int Stoffmaske{get;private set;}
 public Bounds Huelle{get;private set;}
 public float Roll=>roll;
 public float Nick=>nick;

 public Werkzeichen(Transform eltern,string beruf,Material holz,Material metall){
  if(beruf==null)throw new ArgumentNullException("beruf");
  int idx=Array.IndexOf(SCHLUESSEL,beruf.Trim().ToLowerInvariant());
  if(idx<0)throw new ArgumentException("Werkzeichen: unbekannter Beruf '"+beruf+"', erlaubt: "+string.Join(", ",SCHLUESSEL),"beruf");
  Beruf=SCHLUESSEL[idx];
  traege=TRAEGE[idx];
  var f=new Form();
  switch(idx){
   case 0:Mueller(f);break;
   case 1:Baecker(f);break;
   case 2:Feld(f);break;
   case 3:Schmied(f);break;
   case 4:Heiler(f);break;
   case 5:Fischer(f);break;
   case 6:Bau(f);break;
   case 7:Tischler(f);break;
   case 8:Handel(f);break;
   case 9:Schreiber(f);break;
   case 10:Wirt(f);break;
   case 11:Koch(f);break;
   case 12:Wache(f);break;
   case 13:Alchemist(f);break;
   case 14:Imker(f);break;
   default:Gerber(f);break;
  }
  try{Aufbauen(f,idx,eltern,holz,metall);}
  catch(Exception){Dispose();throw;}
 }

 // Wippen gedaempft: gang 0..1 (0 = Ruhe), zeit in Sekunden. Nur die Wurzel dreht um den Aufhaengepunkt.
 // Roll (seitlich) bis MaxRoll, Nick nur nach aussen (nie in den Koerper) bis MaxNick.
 public void Tick(float dt,float gang,float zeit){
  if(entsorgt||wurzel==null)return;
  if(!Endlich(dt)||dt<0f)dt=0f;
  dt=Min(dt,.1f);
  gang=Endlich(gang)?Clamp01(gang):0f;
  if(!Endlich(zeit))zeit=0f;
  float s=Sin(zeit*2f*PI*.9f),s2=Sin(zeit*2f*PI*1.8f+.6f);
  float zielRoll=gang*MaxRoll*traege*s;
  float zielNick=-gang*MaxNick*traege*(.5f+.5f*s2);
  float k=1f-Exp(-dt*9f);
  roll+=(zielRoll-roll)*k;
  nick+=(zielNick-nick)*k;
  wurzel.transform.localRotation=Quaternion.Euler(nick,0f,roll);
 }

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  for(int i=besitz.Count-1;i>=0;i--)Weg(besitz[i]);
  besitz.Clear();netze.Clear();
  wurzel=null;
 }

 static bool Endlich(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}

 static void Weg(UnityEngine.Object o){
  if(o==null)return;
  Lebend--;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 T Neu<T>(T o) where T:UnityEngine.Object{
  besitz.Add(o);Lebend++;
  return o;
 }

 static Shader Schatten(){
  Shader sh=Shader.Find("Standard");
  if(sh==null)sh=Shader.Find("Unlit/Color");
  if(sh==null)sh=Shader.Find("Sprites/Default");
  return sh;
 }

 Material Stoff(string name,Material vorlage,Color farbe,bool ohneTextur){
  Material m=null;
  if(vorlage!=null)m=new Material(vorlage);
  else{Shader sh=Schatten();if(sh!=null)m=new Material(sh);}
  if(m==null)return null;
  Neu(m);
  m.name=name;
  if(m.HasProperty("_Color"))m.color=farbe;
  if(ohneTextur)m.mainTexture=null;
  return m;
 }

 void Aufbauen(Form f,int idx,Transform eltern,Material holz,Material metall){
  var w=Neu(new GameObject("Werkzeichen · "+Beruf));
  wurzel=w;
  if(eltern!=null){w.transform.SetParent(eltern,false);w.layer=eltern.gameObject.layer;}
  w.transform.localPosition=V.zero;
  w.transform.localRotation=Quaternion.identity;

  Color[] fb=FARBE[idx];
  var mat=new Material[SLOTS];
  mat[HOLZ]=holz!=null?holz:Stoff("Werkzeichen · Holz",null,new Color(.40f,.26f,.13f),false);
  mat[METALL]=metall!=null?metall:Stoff("Werkzeichen · Metall",null,new Color(.40f,.40f,.42f),false);
  mat[LEDER]=Stoff("Werkzeichen · Leder",mat[HOLZ],fb[0],true);
  mat[STOFF]=Stoff("Werkzeichen · Tuch",mat[HOLZ],fb[1],true);
  mat[GARN]=Stoff("Werkzeichen · Garn",mat[HOLZ],fb[2],true);
  mat[MESSING]=Stoff("Werkzeichen · Messing",mat[METALL],fb[3],true);

  int dreiecke=0,renderer=0,slots=0,maske=0;
  bool erstes=true;Bounds huelle=new Bounds();
  int[][] gruppen={new[]{HOLZ,LEDER,STOFF,GARN},new[]{METALL,MESSING}};
  string[] namen={"Stoff","Metall"};
  for(int g=0;g<gruppen.Length;g++){
   var verts=new List<V>();var subs=new List<List<int>>();var belegt=new List<int>();
   foreach(int s in gruppen[g]){
    if(f.t[s].Count==0)continue;
    int off=verts.Count;
    verts.AddRange(f.v[s]);
    var idxListe=new List<int>(f.t[s].Count);
    foreach(int i in f.t[s])idxListe.Add(i+off);
    subs.Add(idxListe);belegt.Add(s);maske|=1<<s;
   }
   if(subs.Count==0)continue;
   var mesh=Neu(new Mesh());mesh.name="Werkzeichen · "+Beruf+" · "+namen[g];
   var uv=new List<Vector2>(verts.Count);
   foreach(V p in verts)uv.Add(new Vector2(p.x*6f+.5f,p.y*6f));
   mesh.SetVertices(verts);
   mesh.subMeshCount=subs.Count;
   for(int k=0;k<subs.Count;k++){mesh.SetTriangles(subs[k],k);dreiecke+=subs[k].Count/3;}
   mesh.SetUVs(0,uv);
   mesh.RecalculateNormals();mesh.RecalculateBounds();
   netze.Add(mesh);
   var go=Neu(new GameObject(namen[g]));
   go.layer=w.layer;
   go.transform.SetParent(w.transform,false);
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var mr=go.AddComponent<MeshRenderer>();
   var ms=new Material[belegt.Count];
   for(int k=0;k<ms.Length;k++)ms[k]=mat[belegt[k]];
   mr.sharedMaterials=ms;
   renderer++;slots+=ms.Length;
   if(erstes){huelle=mesh.bounds;erstes=false;}else huelle.Encapsulate(mesh.bounds);
  }
  DreieckeAnzahl=dreiecke;RendererAnzahl=renderer;MaterialSlots=slots;Stoffmaske=maske;Huelle=huelle;
 }

 // ---------------------------------------------------------------- Meshbau
 sealed class Form {
  public readonly List<V>[] v=new List<V>[SLOTS];
  public readonly List<int>[] t=new List<int>[SLOTS];
  public Form(){for(int i=0;i<SLOTS;i++){v[i]=new List<V>();t[i]=new List<int>();}}

  static bool Echt(V a,V b,V c){return V.Cross(b-a,c-a).sqrMagnitude>1e-13f;}

  public void Tri(int s,V a,V b,V c){
   if(!Echt(a,b,c))return;
   int i=v[s].Count;
   v[s].Add(a);v[s].Add(b);v[s].Add(c);
   t[s].Add(i);t[s].Add(i+1);t[s].Add(i+2);
  }
  public void TriAus(int s,V a,V b,V c,V aussen){
   if(V.Dot(V.Cross(b-a,c-a),aussen)<0f){V x=b;b=c;c=x;}
   Tri(s,a,b,c);
  }
  public void Flaeche(int s,V a,V b,V c,V d,V aussen){
   if(V.Dot(V.Cross(b-a,c-a),aussen)<0f){V x=b;b=d;d=x;}
   Tri(s,a,b,c);Tri(s,a,c,d);
  }

  // Parametrisches Gitter mit gemeinsamen Ecken (weiche Normalen). solid: Ausrichtung ueber das Volumen,
  // sonst ueber die gewuenschte Blickrichtung soll.
  public void Gitter(int s,int nu,int nv,Func<float,float,V> fn,bool wu,bool wv,bool solid,V soll){
   int cu=wu?nu:nu+1,cv=wv?nv:nv+1,b=v[s].Count;
   for(int j=0;j<cv;j++)for(int i=0;i<cu;i++)v[s].Add(fn((float)i/nu,(float)j/nv));
   var tri=new List<int>();
   for(int j=0;j<nv;j++)for(int i=0;i<nu;i++){
    int i1=(i+1)%cu,j1=(j+1)%cv;
    int a=b+j*cu+i,bb=b+j*cu+i1,c=b+j1*cu+i1,d=b+j1*cu+i;
    tri.Add(a);tri.Add(bb);tri.Add(c);tri.Add(a);tri.Add(c);tri.Add(d);
   }
   float wert=0f;
   for(int k=0;k<tri.Count;k+=3){
    V p=v[s][tri[k]],q=v[s][tri[k+1]],r=v[s][tri[k+2]];
    wert+=solid?V.Dot(p,V.Cross(q,r)):V.Dot(V.Cross(q-p,r-p),soll);
   }
   bool dreh=wert<0f;
   for(int k=0;k<tri.Count;k+=3){
    int a=tri[k],bb=dreh?tri[k+2]:tri[k+1],c=dreh?tri[k+1]:tri[k+2];
    if(Echt(v[s][a],v[s][bb],v[s][c])){t[s].Add(a);t[s].Add(bb);t[s].Add(c);}
   }
  }

  // Umdrehungskoerper um die Achse p0->p1, Radius r(t) mit t 0..1, an beiden Enden geschlossen.
  public void Dreh(int s,V p0,V p1,Func<float,float> r,int nu,int nv){
   V d=p1-p0;float len=d.magnitude;d/=len;
   V u=V.Cross(d,Abs(d.y)<.9f?V.up:V.right).normalized;
   V w=V.Cross(d,u);
   Gitter(s,nu,nv+2,(a,k)=>{
    int j=RoundToInt(k*(nv+2));
    float tt=j<=0?0f:j>=nv+2?1f:(j-1f)/nv;
    float rad=j<=0||j>=nv+2?0f:r(tt);
    float al=a*2f*PI;
    return p0+d*(len*tt)+(u*Cos(al)+w*Sin(al))*rad;
   },true,false,true,V.zero);
  }
  public void Faden(int s,V a,V b,float r,int nu){Dreh(s,a,b,tt=>r,nu,1);}

  public void Ellipsoid(int s,V c,float rx,float ry,float rz,Quaternion rot,int nu,int nv){
   Gitter(s,nu,nv,(a,b)=>{
    float ph=a*2f*PI,th=b*PI;
    return c+rot*new V(rx*Sin(th)*Cos(ph),ry*Cos(th),rz*Sin(th)*Sin(ph));
   },true,false,true,V.zero);
  }

  // Elliptischer Ring mit rundem Querschnitt: Pfad in der Ebene ex/ey, Rohr bewegt sich um axis.
  public void Ring(int s,V c,V ex,V ey,float rx,float ry,V axis,float r,int nu,int nv){
   Gitter(s,nu,nv,(a,b)=>{
    float al=a*2f*PI,be=b*2f*PI,ca=Cos(al),sa=Sin(al);
    V pfad=c+ex*(rx*ca)+ey*(ry*sa);
    V aussen=(ex*(ca*ry)+ey*(sa*rx)).normalized;
    return pfad+(aussen*Cos(be)+axis*Sin(be))*r;
   },true,true,true,V.zero);
  }
  public void Torus(int s,V c,V n,float R,float r,int nu,int nv){
   V ex=V.Cross(n,Abs(n.y)<.9f?V.up:V.right).normalized;
   V ey=V.Cross(n,ex);
   Ring(s,c,ex,ey,R,R,n,r,nu,nv);
  }

  // Rohr entlang eines Kreisbogens in der XY-Ebene (Mitte c, Radius R, Winkel a0..a1, 0 = nach unten).
  public void Bogenrohr(int s,Vector2 c,float R,float a0,float a1,Func<float,float> br,Func<float,float> ti,float zc,int nu,int nv){
   Gitter(s,nu,nv,(a,tt)=>{
    float ang=Lerp(a0,a1,tt),ca=Cos(ang),sa=Sin(ang),al=a*2f*PI;
    V p=new V(c.x+R*sa,c.y-R*ca,zc);
    V n=new V(sa,-ca,0f);
    return p+n*(Cos(al)*br(tt))+V.forward*(Sin(al)*ti(tt));
   },true,false,true,V.zero);
  }

  public void Quader(int s,V c,V h,Quaternion rot){
   for(int ax=0;ax<3;ax++)for(int sg=-1;sg<=1;sg+=2){
    int j=(ax+1)%3,k=(ax+2)%3;
    V basis=c+rot*Achse(ax,sg*h[ax]);
    V eu=rot*Achse(j,h[j]),ev=rot*Achse(k,h[k]);
    Flaeche(s,basis-eu-ev,basis+eu-ev,basis+eu+ev,basis-eu+ev,rot*Achse(ax,sg));
   }
  }
  static V Achse(int i,float x){return i==0?new V(x,0f,0f):i==1?new V(0f,x,0f):new V(0f,0f,x);}

  // Gerade Platte mit konvexer Kontur in XY, Dicke z0..z1.
  public void Platte(int s,Vector2[] p,float z0,float z1){
   Vector2 m=Vector2.zero;
   for(int i=0;i<p.Length;i++)m+=p[i];
   m/=p.Length;
   for(int k=1;k<p.Length-1;k++){
    TriAus(s,new V(p[0].x,p[0].y,z1),new V(p[k].x,p[k].y,z1),new V(p[k+1].x,p[k+1].y,z1),V.forward);
    TriAus(s,new V(p[0].x,p[0].y,z0),new V(p[k].x,p[k].y,z0),new V(p[k+1].x,p[k+1].y,z0),V.back);
   }
   for(int k=0;k<p.Length;k++){
    Vector2 a=p[k],b=p[(k+1)%p.Length],o=(a+b)*.5f-m;
    Flaeche(s,new V(a.x,a.y,z0),new V(b.x,b.y,z0),new V(b.x,b.y,z1),new V(a.x,a.y,z1),new V(o.x,o.y,0f));
   }
  }
 }

 // ---------------------------------------------------------------- Gemeinsames
 // Lederschlaufe am Guertel, oberer Rand exakt y=0, flach hinten (z 0..0.014).
 static void Halter(Form f,float halb){
  // In zwei Haelften gebaut, damit am oberen Rand ein Eckpunkt in der Mitte (x=0, y=0) liegt.
  f.Quader(LEDER,new V(-halb*.5f,-.016f,.007f),new V(halb*.5f,.016f,.007f),Quaternion.identity);
  f.Quader(LEDER,new V(halb*.5f,-.016f,.007f),new V(halb*.5f,.016f,.007f),Quaternion.identity);
  for(int s=-1;s<=1;s+=2)
   f.Ellipsoid(METALL,new V(s*(halb-.009f),-.012f,.0145f),.0035f,.0035f,.0025f,Quaternion.identity,6,4);
 }
 static void Riemen(Form f,float x,float yOben,float yUnten,float z){
  f.Quader(LEDER,new V(x,(yOben+yUnten)*.5f,z),new V(.006f,(yOben-yUnten)*.5f,.003f),Quaternion.identity);
 }

 // Mueller: Tuch mit Messbecher und aufgewickeltem Bindfaden.
 static void Mueller(Form f){
  Halter(f,.03f);
  Func<float,float,V> tuch=(u,w)=>{
   float hb=Lerp(.045f,.075f,w);
   float z=.017f+.007f*w+.004f*w*Sin(u*4f*PI+w*3f);
   return new V((u*2f-1f)*hb,Lerp(-.03f,-.2f,w),z);
  };
  f.Gitter(STOFF,10,10,tuch,false,false,false,V.forward);
  f.Gitter(STOFF,10,10,(u,w)=>tuch(u,w)-new V(0f,0f,.005f),false,false,false,V.back);
  // Messbecher: Holz mit Metallrand und Lederoese.
  f.Dreh(HOLZ,new V(.045f,-.245f,.046f),new V(.045f,-.2f,.046f),t=>Lerp(.021f,.027f,t)+.0015f*Sin(t*PI),12,4);
  f.Torus(METALL,new V(.045f,-.2f,.046f),V.up,.0272f,.0026f,12,5);
  f.Torus(METALL,new V(.045f,-.228f,.046f),V.up,.0252f,.002f,12,4);
  f.Torus(LEDER,new V(.0735f,-.222f,.046f),V.forward,.0105f,.0024f,10,4);
  // Bindfaden: gerillte Wicklung zwischen zwei Holzscheiben, Ende mit Knoten.
  f.Dreh(GARN,new V(-.045f,-.09f,.024f),new V(-.045f,-.09f,.054f),t=>.022f+.003f*(.5f+.5f*Sin(t*PI*18f)),12,18);
  f.Dreh(HOLZ,new V(-.045f,-.09f,.021f),new V(-.045f,-.09f,.024f),t=>.028f,12,1);
  f.Dreh(HOLZ,new V(-.045f,-.09f,.054f),new V(-.045f,-.09f,.057f),t=>.028f,12,1);
  f.Faden(GARN,new V(-.045f,-.115f,.04f),new V(-.04f,-.15f,.044f),.0024f,4);
  f.Faden(GARN,new V(-.04f,-.15f,.044f),new V(-.022f,-.19f,.046f),.0024f,4);
  f.Ellipsoid(GARN,new V(-.022f,-.193f,.046f),.005f,.006f,.005f,Quaternion.identity,6,4);
 }

 // Baecker: Teigroller in Lederschlaufen, darunter Teigschaber, seitlich ein Mehltuch.
 static void Baecker(Form f){
  Halter(f,.05f);
  f.Dreh(HOLZ,new V(-.085f,-.075f,.03f),new V(.085f,-.075f,.03f),t=>{
   float e=Min(t,1f-t);
   if(e<.1f)return Lerp(.007f,.011f,e/.1f);
   if(e<.15f)return Lerp(.011f,.0215f,(e-.1f)/.05f);
   return .0215f;
  },16,12);
  for(int s=-1;s<=1;s+=2){
   Riemen(f,s*.04f,-.026f,-.078f,.0155f);
   f.Torus(LEDER,new V(s*.04f,-.075f,.03f),V.right,.0235f,.0035f,12,5);
  }
  f.Quader(LEDER,new V(0f,-.11f,.03f),new V(.005f,.025f,.0015f),Quaternion.identity);
  f.Dreh(HOLZ,new V(0f,-.135f,.033f),new V(0f,-.188f,.033f),t=>.0085f+.003f*Sin(t*PI),10,5);
  f.Torus(LEDER,new V(0f,-.14f,.033f),V.up,.0105f,.002f,10,4);
  f.Platte(METALL,new[]{
   new Vector2(-.03f,-.185f),new Vector2(.03f,-.185f),new Vector2(.045f,-.215f),new Vector2(.04f,-.238f),
   new Vector2(.02f,-.245f),new Vector2(-.02f,-.245f),new Vector2(-.04f,-.238f),new Vector2(-.045f,-.215f)},.031f,.035f);
  Func<float,float,V> tuch=(u,w)=>new V(-.07f+(u*2f-1f)*.017f,
   Lerp(-.105f,-.235f+.008f*Sin(u*4f*PI),w),.026f+.004f*Sin(w*5f));
  f.Gitter(STOFF,4,8,tuch,false,false,false,V.forward);
  f.Gitter(STOFF,4,8,(u,w)=>tuch(u,w)-new V(0f,0f,.004f),false,false,false,V.back);
 }

 // Feldarbeiter: sichelfoermiges Werkzeug in Holzetui mit Garnbindung, Griff und Lederriemen.
 static void Feld(Form f){
  Halter(f,.052f);
  var c=new Vector2(-.045f,-.085f);
  const float R=.115f,a0=-.26f,a1=1.36f;
  Func<float,float> tap=t=>Sqrt(Clamp01(1f-Pow(2f*t-1f,8f)));
  f.Bogenrohr(HOLZ,c,R,a0,a1,t=>Lerp(.014f,.009f,t)*tap(t),t=>.016f*tap(t),.03f,10,18);
  f.Bogenrohr(METALL,c,R,1.2f,1.5f,t=>Lerp(.0085f,.0012f,t),t=>.002f,.03f,8,10);
  Action<float> band=phi=>{
   float t=(phi-a0)/(a1-a0),ca=Cos(phi),sa=Sin(phi);
   V p=new V(c.x+R*sa,c.y-R*ca,.03f);
   f.Ring(GARN,p,new V(sa,-ca,0f),V.forward,Lerp(.014f,.009f,t)*tap(t)+.003f,.016f*tap(t)+.003f,new V(ca,sa,0f),.0028f,10,5);
  };
  band(.1f);band(.55f);band(.95f);
  f.Dreh(HOLZ,new V(-.0746f,-.1961f,.03f),new V(-.097f,-.1905f,.03f),t=>Lerp(.0115f,.0095f,t)+.002f*Sin(t*PI),10,4);
  Riemen(f,-.045f,-.03f,-.185f,.0125f);
  f.Ring(LEDER,new V(-.045f,-.2f,.03f),new V(0f,-1f,0f),V.forward,.017f,.019f,V.right,.003f,12,5);
 }

 // Schmied: Lederwickel mit Messingdeckeln, Schnallen, Schabeisen und Ahle.
 static void Schmied(Form f){
  Halter(f,.056f);
  f.Dreh(LEDER,new V(-.075f,-.11f,.035f),new V(.075f,-.11f,.035f),t=>.0275f+.0012f*Sin(t*PI*14f),16,14);
  f.Dreh(MESSING,new V(.075f,-.11f,.035f),new V(.0775f,-.11f,.035f),t=>.026f,16,1);
  f.Dreh(MESSING,new V(-.0775f,-.11f,.035f),new V(-.075f,-.11f,.035f),t=>.026f,16,1);
  for(int s=-1;s<=1;s+=2){
   f.Torus(LEDER,new V(s*.05f,-.11f,.035f),V.right,.0295f,.0025f,16,5);
   Riemen(f,s*.05f,-.026f,-.088f,.016f);
   f.Quader(MESSING,new V(s*.05f,-.11f,.0665f),new V(.006f,.008f,.0015f),Quaternion.identity);
  }
  // Schabeisen links, Ahle rechts, aus der Rolle haengend.
  f.Dreh(HOLZ,new V(-.025f,-.125f,.035f),new V(-.025f,-.19f,.035f),t=>.0085f+.0025f*Sin(t*PI),10,5);
  f.Platte(METALL,new[]{
   new Vector2(-.034f,-.19f),new Vector2(-.016f,-.19f),new Vector2(-.0075f,-.248f),
   new Vector2(-.0125f,-.262f),new Vector2(-.0375f,-.262f),new Vector2(-.0425f,-.248f)},.033f,.037f);
  f.Dreh(HOLZ,new V(.025f,-.125f,.035f),new V(.025f,-.185f,.035f),t=>.0075f+.0035f*Sin(t*PI),10,5);
  f.Dreh(MESSING,new V(.025f,-.1855f,.035f),new V(.025f,-.1955f,.035f),t=>.0055f,10,1);
  f.Dreh(METALL,new V(.025f,-.185f,.035f),new V(.025f,-.262f,.035f),t=>Lerp(.0035f,.0003f,t),8,5);
 }

 // Heiler: trocknendes Kraeuterbuendel und Messingwaage an Lederschlaufen.
 static void Heiler(Form f){
  Halter(f,.06f);
  float[] dx={-.03f,-.02f,-.008f,.004f,.015f,.025f,.033f};
  float[] ty={-.185f,-.2f,-.21f,-.215f,-.205f,-.195f,-.18f};
  float[] tz={.03f,.04f,.025f,.045f,.033f,.04f,.028f};
  var t0=new V(-.045f,-.07f,.024f);
  for(int i=0;i<dx.Length;i++){
   var tip=new V(-.045f+dx[i],ty[i],tz[i]);
   f.Faden(GARN,t0,tip,.0022f,4);
   f.Ellipsoid(GARN,V.Lerp(t0,tip,.62f),.0105f,.021f,.0048f,Quaternion.FromToRotation(V.up,(tip-t0).normalized),8,5);
   f.Ellipsoid(GARN,tip,.0065f,.0065f,.0065f,Quaternion.identity,8,5);
  }
  f.Torus(LEDER,new V(-.045f,-.08f,.024f),V.up,.0085f,.0035f,10,4);
  f.Quader(LEDER,new V(-.045f,-.05f,.014f),new V(.005f,.019f,.003f),Quaternion.identity);
  // Waage
  const float wx=.052f;
  f.Quader(LEDER,new V(wx,-.05f,.014f),new V(.005f,.019f,.003f),Quaternion.identity);
  f.Torus(METALL,new V(wx,-.075f,.017f),V.forward,.006f,.0018f,10,4);
  f.Faden(METALL,new V(wx,-.081f,.017f),new V(wx,-.085f,.026f),.0016f,4);
  f.Dreh(MESSING,new V(wx-.03f,-.085f,.026f),new V(wx+.03f,-.085f,.026f),t=>.0025f+.0018f*Sin(t*PI),8,8);
  f.Ellipsoid(MESSING,new V(wx,-.085f,.026f),.007f,.007f,.007f,Quaternion.identity,8,5);
  f.Faden(MESSING,new V(wx,-.085f,.026f),new V(wx,-.125f,.026f),.0013f,4);
  for(int s=-1;s<=1;s+=2){
   float ex=wx+s*.03f;
   f.Ellipsoid(MESSING,new V(ex,-.085f,.026f),.004f,.004f,.004f,Quaternion.identity,6,4);
   f.Dreh(MESSING,new V(ex,-.19f,.03f),new V(ex,-.176f,.03f),t=>Lerp(.006f,.017f,Pow(t,.7f)),12,5);
   f.Torus(MESSING,new V(ex,-.176f,.03f),V.up,.017f,.0014f,12,4);
   for(int k=-1;k<=1;k+=2)
    f.Faden(METALL,new V(ex,-.087f,.026f),new V(ex+k*.0165f,-.176f,.03f),.0013f,4);
  }
 }

 // Fischer: Netznadel mit geoeltem Garn, hangendes Netzstueck mit Bleien, Garnstraehne, Maschenlehre.
 static void Fischer(Form f){
  Halter(f,.056f);
  f.Platte(HOLZ,new[]{
   new Vector2(-.075f,-.064f),new Vector2(-.06f,-.052f),new Vector2(.06f,-.052f),
   new Vector2(.075f,-.064f),new Vector2(.06f,-.076f),new Vector2(-.06f,-.076f)},.013f,.027f);
  for(int s=-1;s<=1;s+=2)Riemen(f,s*.04f,-.03f,-.056f,.0125f);
  for(int k=-1;k<=1;k++)
   f.Ring(GARN,new V(k*.03f,-.064f,.02f),V.up,V.forward,.0135f,.0085f,V.right,.0022f,10,4);
  var p=new V[5][];
  for(int j=0;j<5;j++){
   int n=j%2==0?5:4;
   p[j]=new V[n];
   for(int i=0;i<n;i++){
    float x=(i-(n-1)*.5f)*.024f;
    p[j][i]=new V(x,-.074f-.03f*j,.02f+.008f*(1f-x*x/.0036f));
   }
  }
  for(int j=0;j<4;j++)
   for(int i=0;i<p[j].Length;i++)for(int k=0;k<p[j+1].Length;k++)
    if(Abs(p[j][i].x-p[j+1][k].x)<.0125f)f.Faden(GARN,p[j][i],p[j+1][k],.0022f,4);
  foreach(V q in p[0])f.Faden(GARN,new V(q.x,-.068f,q.z),q,.0022f,4);
  foreach(V q in p[4]){
   f.Faden(GARN,q,new V(q.x,-.2f,q.z),.0022f,4);
   f.Ellipsoid(METALL,new V(q.x,-.205f,q.z),.0045f,.008f,.0045f,Quaternion.identity,6,4);
  }
  // Garnstraehne am rechten Nadelende, mit Lederband gebunden.
  f.Faden(GARN,new V(.072f,-.064f,.02f),new V(.072f,-.084f,.032f),.0025f,4);
  for(int k=0;k<3;k++)
   f.Ring(GARN,new V(.072f,-.13f,.026f+.007f*k),V.right,V.up,.013f,.05f,V.forward,.0042f,12,5);
  f.Ring(LEDER,new V(.072f,-.09f,.033f),V.right,V.forward,.011f,.012f,V.up,.0025f,10,4);
  // Maschenlehre aus Messing am linken Nadelende.
  f.Quader(LEDER,new V(-.075f,-.0845f,.02f),new V(.0025f,.0145f,.0015f),Quaternion.identity);
  f.Platte(MESSING,new[]{new Vector2(-.083f,-.13f),new Vector2(-.067f,-.13f),new Vector2(-.067f,-.1f),new Vector2(-.083f,-.1f)},.019f,.022f);
  f.Platte(MESSING,new[]{new Vector2(-.081f,-.16f),new Vector2(-.069f,-.16f),new Vector2(-.069f,-.13f),new Vector2(-.081f,-.13f)},.019f,.022f);
 }

 // Baumeisterin: Reisszirkel mit Lederkappen auf den Spitzen, Messschnur mit Knoten und Markierungstuch, Holzlot am Riemen.
 static void Bau(Form f){
  Halter(f,.07f);
  const float zz=.0225f;
  Riemen(f,-.057f,-.03f,-.064f,.0155f);
  var gelenk=new V(-.057f,-.07f,zz);
  var spitzen=new[]{new V(-.078f,-.19f,zz),new V(-.036f,-.19f,zz)};
  f.Ellipsoid(MESSING,gelenk,.0065f,.0065f,.0065f,Quaternion.identity,8,5);
  foreach(V sp in spitzen){
   f.Faden(METALL,gelenk,sp,.0022f,8);
   f.Dreh(LEDER,new V(sp.x,-.205f,zz),new V(sp.x,-.176f,zz),q=>.0052f+.0008f*Sin(q*PI),10,3);
  }
  f.Faden(METALL,new V(-.0666f,-.125f,zz),new V(-.0474f,-.125f,zz),.0018f,6);
  // Messschnur: lange Schlaufe mit sechs Knoten, unten ein Markierungstuch.
  f.Faden(GARN,new V(.012f,-.028f,.0155f),new V(.012f,-.056f,.03f),.0018f,5);
  f.Ring(GARN,new V(.012f,-.125f,.03f),V.right,V.up,.018f,.07f,V.forward,.0022f,28,4);
  for(int k=0;k<6;k++){
   float al=(k+.5f)*PI/3f;
   f.Ellipsoid(GARN,new V(.012f+.018f*Cos(al),-.125f+.07f*Sin(al),.03f),.0048f,.0048f,.0048f,Quaternion.identity,6,4);
  }
  Func<float,float,V> tag=(a,b)=>new V(.012f+(a*2f-1f)*Lerp(.0085f,.002f,b),Lerp(-.19f,-.235f,b),.03f+.003f*Sin(b*3f));
  f.Gitter(STOFF,2,6,tag,false,false,false,V.forward);
  f.Gitter(STOFF,2,6,(a,b)=>tag(a,b)-new V(0f,0f,.003f),false,false,false,V.back);
  // Holzlot: Schnur am Lederriemen, Messingband ueber dem stumpfen Holzkegel.
  Riemen(f,.062f,-.03f,-.048f,.0155f);
  f.Faden(GARN,new V(.062f,-.048f,.0155f),new V(.062f,-.152f,.03f),.0018f,5);
  f.Dreh(HOLZ,new V(.062f,-.225f,.03f),new V(.062f,-.155f,.03f),q=>q<.55f?Lerp(.004f,.0135f,q/.55f):Lerp(.0135f,.0095f,(q-.55f)/.45f),12,6);
  f.Torus(MESSING,new V(.062f,-.158f,.03f),V.up,.0105f,.0018f,12,4);
 }

 // Tischler: Stechbeitel unter Lederschutz im Riemenring, hoelzerner Winkel in gebogener Lederschlinge.
 static void Tischler(Form f){
  Halter(f,.07f);
  Riemen(f,-.04f,-.03f,-.056f,.0155f);
  f.Torus(LEDER,new V(-.04f,-.06f,.025f),V.up,.0125f,.0028f,12,4);
  f.Dreh(HOLZ,new V(-.04f,-.115f,.025f),new V(-.04f,-.045f,.025f),q=>.0092f+.0036f*Sin(q*PI),12,5);
  f.Torus(METALL,new V(-.04f,-.1155f,.025f),V.up,.0096f,.0022f,12,4);
  f.Platte(METALL,new[]{new Vector2(-.0475f,-.115f),new Vector2(-.0325f,-.115f),new Vector2(-.0305f,-.19f),new Vector2(-.0495f,-.19f)},.0229f,.0271f);
  // Schneidenschutz: Ledertasche ueber der ganzen Schneide, mit Band.
  f.Platte(LEDER,new[]{
   new Vector2(-.0555f,-.165f),new Vector2(-.0245f,-.165f),new Vector2(-.0265f,-.2f),
   new Vector2(-.04f,-.212f),new Vector2(-.0535f,-.2f)},.0185f,.0315f);
  f.Ring(LEDER,new V(-.04f,-.1665f,.025f),V.right,V.forward,.0155f,.0075f,V.up,.0022f,12,4);
  // Winkel: Zunge und Anschlag aus Holz, Schlinge unter dem Anschlag, Ring um die Zunge.
  f.Platte(HOLZ,new[]{
   new Vector2(.015f,-.19f),new Vector2(.02f,-.185f),new Vector2(.07f,-.185f),
   new Vector2(.07f,-.2f),new Vector2(.02f,-.2f),new Vector2(.015f,-.195f)},.024f,.036f);
  f.Platte(HOLZ,new[]{
   new Vector2(.058f,-.185f),new Vector2(.07f,-.185f),new Vector2(.07f,-.075f),
   new Vector2(.064f,-.069f),new Vector2(.058f,-.075f)},.027f,.033f);
  f.Quader(LEDER,new V(.064f,-.058f,.0175f),new V(.006f,.028f,.0045f),Quaternion.identity);
  f.Ring(LEDER,new V(.064f,-.09f,.03f),V.right,V.forward,.0105f,.0075f,V.up,.0022f,12,4);
  f.Bogenrohr(LEDER,new Vector2(.0425f,-.17f),.03f,-1.45f,1.45f,q=>.0035f,q=>.0018f,.0385f,12,14);
  for(int s=-1;s<=1;s+=2)
   f.Ellipsoid(METALL,new V(.0425f+s*.0298f,-.1736f,.0385f),.004f,.004f,.004f,Quaternion.identity,6,4);
 }

 // Haendlerin: verschnuerter Tuchbeutel, Lederueberschlag mit drei Muenzpraegungen, Wachssiegel am Lederband.
 static void Handel(Form f){
  Halter(f,.075f);
  Riemen(f,0f,-.03f,-.064f,.0155f);
  f.Ellipsoid(STOFF,new V(0f,-.145f,.033f),.052f,.06f,.03f,Quaternion.identity,16,10);
  f.Dreh(STOFF,new V(0f,-.088f,.033f),new V(0f,-.058f,.033f),q=>Lerp(.016f,.028f,q)+.002f*Sin(q*PI*6f),14,6);
  f.Torus(GARN,new V(0f,-.074f,.033f),V.up,.0215f,.0027f,14,5);
  var knoten=new V(.0168f,-.076f,.0464f);
  f.Ellipsoid(GARN,knoten,.005f,.005f,.005f,Quaternion.identity,6,4);
  var enden=new[]{new V(.042f,-.115f,.054f),new V(.045f,-.138f,.0575f)};
  foreach(V e in enden){
   f.Faden(GARN,knoten,e,.0017f,5);
   f.Ellipsoid(GARN,e,.0045f,.0065f,.0045f,Quaternion.identity,6,4);
  }
  f.Platte(LEDER,new[]{
   new Vector2(-.032f,-.1f),new Vector2(.032f,-.1f),new Vector2(.042f,-.125f),
   new Vector2(.022f,-.168f),new Vector2(-.022f,-.168f),new Vector2(-.042f,-.125f)},.054f,.067f);
  var muenzen=new[]{new Vector2(-.015f,-.118f),new Vector2(.015f,-.118f),new Vector2(0f,-.146f)};
  foreach(Vector2 m in muenzen){
   f.Dreh(MESSING,new V(m.x,m.y,.066f),new V(m.x,m.y,.0695f),q=>.011f,14,1);
   f.Torus(MESSING,new V(m.x,m.y,.0695f),V.forward,.0065f,.0012f,12,4);
  }
  // Siegel: rotes Wachs in Messingrand, am Lederriemen links.
  Riemen(f,-.068f,-.03f,-.11f,.0155f);
  f.Dreh(GARN,new V(-.068f,-.12f,.0165f),new V(-.068f,-.12f,.0235f),q=>.0165f,14,1);
  f.Torus(MESSING,new V(-.068f,-.12f,.0235f),V.forward,.0165f,.0016f,14,4);
  f.Ellipsoid(GARN,new V(-.068f,-.12f,.0245f),.008f,.008f,.0022f,Quaternion.identity,8,5);
 }

 // Buchhalter: flaches, zugeklapptes Wachstafelbuch mit Scharnieren links und Leinenband, Griffel in Lederoesen.
 static void Schreiber(Form f){
  Halter(f,.07f);
  f.Quader(LEDER,new V(-.03f,-.05f,.0175f),new V(.006f,.02f,.0045f),Quaternion.identity);
  f.Platte(HOLZ,new[]{
   new Vector2(-.038f,-.07f),new Vector2(.038f,-.07f),new Vector2(.048f,-.08f),new Vector2(.048f,-.19f),
   new Vector2(.038f,-.2f),new Vector2(-.038f,-.2f),new Vector2(-.048f,-.19f),new Vector2(-.048f,-.08f)},.018f,.04f);
  f.Platte(LEDER,new[]{
   new Vector2(-.03f,-.09f),new Vector2(.03f,-.09f),new Vector2(.038f,-.098f),new Vector2(.038f,-.172f),
   new Vector2(.03f,-.18f),new Vector2(-.03f,-.18f),new Vector2(-.038f,-.172f),new Vector2(-.038f,-.098f)},.04f,.0425f);
  // Scharniere: je Walze und zwei Beschlagblaetter (vorn und hinten) mit Messingnieten.
  float[][] paare={new[]{-.09f,-.12f},new[]{-.15f,-.18f}};
  foreach(float[] pa in paare){
   float yo=pa[0],yu=pa[1];
   f.Dreh(METALL,new V(-.0505f,yu,.029f),new V(-.0505f,yo,.029f),q=>.0052f,10,1);
   f.Platte(METALL,new[]{new Vector2(-.0505f,yu),new Vector2(-.032f,yu),new Vector2(-.032f,yo),new Vector2(-.0505f,yo)},.04f,.0425f);
   f.Platte(METALL,new[]{new Vector2(-.0505f,yu),new Vector2(-.032f,yu),new Vector2(-.032f,yo),new Vector2(-.0505f,yo)},.0155f,.018f);
   f.Ellipsoid(MESSING,new V(-.04f,yo-.005f,.0425f),.0038f,.0038f,.0022f,Quaternion.identity,6,4);
   f.Ellipsoid(MESSING,new V(-.04f,yu+.005f,.0425f),.0038f,.0038f,.0022f,Quaternion.identity,6,4);
  }
  // Leinenband quer ueber dem Deckel mit Schleife und zwei Enden.
  Func<float,float,V> band=(a,b)=>new V((a*2f-1f)*.048f,-.134f+(b*2f-1f)*.006f,.0443f);
  f.Gitter(STOFF,8,1,band,false,false,false,V.forward);
  f.Gitter(STOFF,8,1,(a,b)=>band(a,b)-new V(0f,0f,.0012f),false,false,false,V.back);
  for(int s=-1;s<=1;s+=2){
   Func<float,float,V> ende=(a,b)=>new V(Lerp(s*.004f,s*.016f,b)+(a*2f-1f)*.0042f,Lerp(-.138f,-.19f,b),.0448f+.002f*Sin(b*3f));
   f.Gitter(STOFF,2,6,ende,false,false,false,V.forward);
   f.Gitter(STOFF,2,6,(a,b)=>ende(a,b)-new V(0f,0f,.0015f),false,false,false,V.back);
   f.Ellipsoid(STOFF,new V(s*.0115f,-.134f,.0455f),.0115f,.0065f,.0028f,Quaternion.Euler(0f,0f,s*20f),8,5);
  }
  f.Ellipsoid(STOFF,new V(0f,-.134f,.0455f),.006f,.006f,.0035f,Quaternion.identity,6,4);
  // Griffel: Messingspatel oben, Metallspitze unten komplett in der Lederkappe, zwei Lederoesen mit Haltelasche.
  f.Dreh(METALL,new V(.067f,-.215f,.03f),new V(.067f,-.085f,.03f),q=>.0032f,8,1);
  f.Ellipsoid(MESSING,new V(.067f,-.078f,.03f),.0085f,.0125f,.0028f,Quaternion.identity,8,5);
  f.Dreh(LEDER,new V(.067f,-.235f,.03f),new V(.067f,-.195f,.03f),q=>.0056f+.0006f*Sin(q*PI),10,3);
  foreach(float yl in new[]{-.118f,-.165f}){
   f.Torus(LEDER,new V(.067f,yl,.03f),V.up,.0065f,.0024f,10,4);
   f.Platte(LEDER,new[]{new Vector2(.044f,yl-.0065f),new Vector2(.0665f,yl-.0065f),new Vector2(.0665f,yl+.0065f),new Vector2(.044f,yl+.0065f)},.0275f,.0325f);
  }
 }

 // ---------------------------------------------------------------- Pruefung
 static void Muss(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Werkzeichen: "+was);
 }

 static Material PruefStoff(string name,Color farbe){
  Shader sh=Schatten();
  if(sh==null)return null;
  var m=new Material(sh);m.name=name;
  if(m.HasProperty("_Color"))m.color=farbe;
  return m;
 }

 // Silhouette in der Ansicht von vorn: 20 x 27 Zellen zu 1 cm (x -.1..+.1, y 0..-.27).
 static bool[] Raster(Werkzeichen w){
  var z=new bool[20*27];
  foreach(Mesh m in w.netze){
   V[] vs=m.vertices;
   for(int sm=0;sm<m.subMeshCount;sm++){
    int[] ix=m.GetTriangles(sm);
    for(int k=0;k<ix.Length;k+=3){
     V a=vs[ix[k]],b=vs[ix[k+1]],c=vs[ix[k+2]];
     for(int i=0;i<=16;i++)for(int j=0;j<=16-i;j++){
      V q=a+(b-a)*(i/16f)+(c-a)*(j/16f);
      int cx=Clamp(FloorToInt((q.x+.1f)/.01f),0,19),cy=Clamp(FloorToInt(-q.y/.01f),0,26);
      z[cy*20+cx]=true;
     }
    }
   }
  }
  return z;
 }

 // Reproduzierbare Pruefung ohne Szene und Dateien (nur Unity-Laufzeit fuer Mesh/GameObject noetig).
 // Wirft InvalidOperationException mit der verletzten Regel, sonst knappe Zusammenfassung.
 public static string Pruefen(){
  int lebend0=Lebend;
  var eltern=new GameObject("Werkzeichen-Pruefung");
  Material holz=PruefStoff("Pruefholz",new Color(.4f,.26f,.13f)),metall=PruefStoff("Pruefmetall",new Color(.4f,.4f,.42f));
  var ws=new Werkzeichen[SCHLUESSEL.Length];
  string bericht;
  try{
   // alle Berufe, je mit Traegheit und Farbsatz, Schluessel eindeutig
   Muss(SCHLUESSEL.Length==16&&TRAEGE.Length==16&&FARBE.Length==16,"sechzehn Berufe mit Traegheit und Farbsatz erwartet");
   for(int i=0;i<SCHLUESSEL.Length;i++)for(int j=i+1;j<SCHLUESSEL.Length;j++)
    Muss(SCHLUESSEL[i]!=SCHLUESSEL[j],"doppelter Schluessel "+SCHLUESSEL[i]);
   foreach(float tr in TRAEGE)Muss(tr>.5f&&tr<=1.15f,"Traegheit ausserhalb 0.5..1.15");
   // Schluessel und Argumente
   bool fehlerOk=false;
   try{new Werkzeichen(eltern.transform,"zauberer",holz,metall).Dispose();}catch(ArgumentException){fehlerOk=true;}
   Muss(fehlerOk,"unbekannter Beruf muss ArgumentException werfen");
   fehlerOk=false;
   try{new Werkzeichen(eltern.transform,null,holz,metall).Dispose();}catch(ArgumentNullException){fehlerOk=true;}
   Muss(fehlerOk,"fehlender Beruf muss ArgumentNullException werfen");
   Muss(Lebend==lebend0,"fehlgeschlagener Aufbau darf nichts zurueckhalten");

   float maxB=0f,minB=1f,maxH=0f,minH=1f,maxT=0f;int maxD=0;
   for(int i=0;i<ws.Length;i++){
    string key=SCHLUESSEL[i];
    ws[i]=new Werkzeichen(eltern.transform,i%2==0?key:key.ToUpperInvariant()+" ",holz,metall);
    var w=ws[i];
    Muss(w.Beruf==key,key+": Schluessel nicht eindeutig zugeordnet");
    Muss(w.Wurzel.transform.parent==eltern.transform&&w.Wurzel.transform.localPosition==V.zero,key+": Aufhaengung");
    var rs=w.Wurzel.GetComponentsInChildren<Renderer>(true);
    Muss(rs.Length>=1&&rs.Length<=MaxRenderer&&rs.Length==w.RendererAnzahl,key+": Rendererzahl "+rs.Length);
    Muss(w.Wurzel.GetComponentsInChildren<Collider>(true).Length==0,key+": Collider vorhanden");
    Muss(w.Wurzel.GetComponentsInChildren<Rigidbody>(true).Length==0,key+": Rigidbody vorhanden");
    int slots=0;
    foreach(Renderer r in rs){
     var mf=r.GetComponent<MeshFilter>();
     Muss(mf!=null&&mf.sharedMesh!=null&&mf.sharedMesh.subMeshCount==r.sharedMaterials.Length,key+": Submeshes und Materialien passen nicht");
     slots+=r.sharedMaterials.Length;
    }
    Muss(slots==w.MaterialSlots&&slots>=2&&slots<=MaxSlots,key+": Materialslots "+slots);
    // Schutz: bei Zirkel, Stechbeitel und Griffel liegt die tiefste Metallspitze klar ueber dem Lederschutz
    float metTief=0f,ledTief=0f;
    foreach(Renderer rr in rs){
     Mesh nm=rr.GetComponent<MeshFilter>().sharedMesh;
     V[] nv=nm.vertices;
     bool metallGruppe=rr.gameObject.name=="Metall";
     for(int sm=0;sm<nm.subMeshCount;sm++){
      bool leder=rr.sharedMaterials[sm]!=null&&rr.sharedMaterials[sm].name.EndsWith("Leder");
      if(!metallGruppe&&!leder)continue;
      foreach(int ii in nm.GetTriangles(sm)){
       if(metallGruppe)metTief=Min(metTief,nv[ii].y);else ledTief=Min(ledTief,nv[ii].y);
      }
     }
    }
    if(key=="bau"||key=="tischler"||key=="schreiber")
     Muss(ledTief<metTief-.004f,key+": Metallspitze nicht unter Lederschutz verborgen (Metall "+metTief.ToString("F3",CultureInfo.InvariantCulture)+", Leder "+ledTief.ToString("F3",CultureInfo.InvariantCulture)+")");
    // echte Dreiecke, Mass der Huelle, Aufhaengepunkt
    int tris=0;V mn=new V(9f,9f,9f),mx=new V(-9f,-9f,-9f);bool oben=false;
    foreach(Mesh m in w.netze){
     V[] vs=m.vertices;
     foreach(V p in vs){
      Muss(Endlich(p.x)&&Endlich(p.y)&&Endlich(p.z),key+": ungueltiger Eckpunkt");
      mn=V.Min(mn,p);mx=V.Max(mx,p);

     }
     for(int sm=0;sm<m.subMeshCount;sm++){
      int[] ix=m.GetTriangles(sm);
      Muss(ix.Length>0,key+": leerer Submesh");
      for(int k=0;k<ix.Length;k+=3){
       // Der Aufhängepunkt darf in einer Kante liegen. Ein Hilfsvertex
       // in der Mitte wäre hier kein Nachweis für eine zusammenhängende Schlaufe.
       for(int e=0;e<3;e++){
        V obenA=vs[ix[k+e]],obenB=vs[ix[k+(e+1)%3]];
        if(Abs(obenA.y)<1e-4f&&Abs(obenB.y)<1e-4f&&obenA.x*obenB.x<=0&&Abs(obenA.x-obenB.x)>.025f)oben=true;
       }
       Muss(V.Cross(vs[ix[k+1]]-vs[ix[k]],vs[ix[k+2]]-vs[ix[k]]).sqrMagnitude>1e-14f,key+": entartetes Dreieck");
       tris++;
      }
     }
    }
    Muss(tris==w.DreieckeAnzahl&&tris>=300&&tris<=MaxDreiecke,key+": Dreiecke "+tris);
    float br=mx.x-mn.x,ho=-mn.y,tf=mx.z;
    Muss(br>=MinBreite&&br<=MaxBreite,key+": Breite "+br.ToString("F3",CultureInfo.InvariantCulture));
    Muss(ho>=MinHoehe&&ho<=MaxHoehe,key+": Hoehe "+ho.ToString("F3",CultureInfo.InvariantCulture));
    Muss(Abs(mx.y)<1e-4f&&oben,key+": oberer Mittelpunkt nicht bei y=0");
    Muss(mn.z>=-1e-4f&&tf<=MaxTiefe+1e-4f,key+": Tiefe z "+mn.z.ToString("F3",CultureInfo.InvariantCulture)+".."+tf.ToString("F3",CultureInfo.InvariantCulture));
    Muss(Abs(w.Huelle.max.z-tf)<1e-4f&&Abs(w.Huelle.min.y-mn.y)<1e-4f,key+": Huelle stimmt nicht");
    maxB=Max(maxB,br);minB=Min(minB,br);maxH=Max(maxH,ho);minH=Min(minH,ho);maxT=Max(maxT,tf);maxD=Max(maxD,tris);

    // Bewegung: begrenzt, nur nach aussen, kommt zur Ruhe, robust gegen Muellwerte
    w.Tick(.016f,0f,3f);
    Muss(w.Roll==0f&&w.Nick==0f,key+": Ruhe bewegt sich");
    float mr=0f,nmin=0f,nmax=0f;
    for(int k=0;k<400;k++){
     w.Tick(1f/60f,1f,k/60f);
     mr=Max(mr,Abs(w.Roll));nmin=Min(nmin,w.Nick);nmax=Max(nmax,w.Nick);
     Muss(Quaternion.Angle(w.Wurzel.transform.localRotation,Quaternion.Euler(w.Nick,0f,w.Roll))<.01f,key+": Rotation passt nicht zum Zustand");
    }
    Muss(mr>.5f&&mr<=MaxRoll*1.15f+.001f,key+": Roll "+mr.ToString("F2",CultureInfo.InvariantCulture));
    Muss(nmax<=1e-5f&&nmin>=-MaxNick*1.15f-.001f&&nmin<-.2f,key+": Nick "+nmin.ToString("F2",CultureInfo.InvariantCulture));
    for(int k=0;k<240;k++)w.Tick(1f/60f,0f,7f+k/60f);
    Muss(Abs(w.Roll)<.05f&&Abs(w.Nick)<.05f,key+": Wippen klingt nicht ab");
    w.Tick(float.NaN,float.NaN,float.PositiveInfinity);
    w.Tick(-5f,7f,float.NaN);
    w.Tick(100f,1f,1f);
    Muss(Endlich(w.Roll)&&Endlich(w.Nick)&&Abs(w.Roll)<=MaxRoll*1.15f+.001f,key+": Tick mit Muellwerten");
    w.Tick(1f/60f,0f,0f);
   }

   // alle Berufe: eigene Silhouette und eigener Stoffsatz
   var rast=new bool[ws.Length][];
   for(int i=0;i<ws.Length;i++)rast[i]=Raster(ws[i]);
   int minDiff=int.MaxValue;
   for(int i=0;i<ws.Length;i++)for(int j=i+1;j<ws.Length;j++){
    int diff=0;
    for(int k=0;k<rast[i].Length;k++)if(rast[i][k]!=rast[j][k])diff++;
    Muss(diff>=30,SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": Silhouetten zu aehnlich ("+diff+" Zellen)");
    minDiff=Min(minDiff,diff);
    Muss(ws[i].Stoffmaske!=ws[j].Stoffmaske,SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": gleicher Stoffsatz");
   }
   for(int i=0;i<FARBE.Length;i++)for(int j=i+1;j<FARBE.Length;j++)
    Muss(FARBE[i][0]!=FARBE[j][0]&&FARBE[i][2]!=FARBE[j][2],SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": gleiche Arbeitsfarben");

   // Ressourcen: Dispose gibt alles frei, wiederholbar, Tick danach ohne Wirkung
   int vorher=Lebend;
   Muss(vorher>lebend0,"keine eigenen Ressourcen gezaehlt");
   foreach(Werkzeichen w in ws){w.Dispose();w.Dispose();w.Tick(.016f,1f,1f);Muss(w.Entsorgt&&w.Wurzel==null,w.Beruf+": nicht entsorgt");}
   Muss(Lebend==lebend0,"Ressourcenleck: "+(Lebend-lebend0)+" Objekte");
   for(int n=0;n<3;n++)
    foreach(string key in SCHLUESSEL)new Werkzeichen(null,key,holz,metall).Dispose();
   Muss(Lebend==lebend0,"Ressourcenleck nach Wiederholung: "+(Lebend-lebend0));
   Muss(Application.isPlaying||eltern.transform.childCount==0,"Kinder nach Dispose");

   bericht="Werkzeichen ok: "+ws.Length+" Berufe, Dreiecke max "+maxD+"/"+MaxDreiecke+", Breite "
    +minB.ToString("F3",CultureInfo.InvariantCulture)+".."+maxB.ToString("F3",CultureInfo.InvariantCulture)
    +" m, Hoehe "+minH.ToString("F3",CultureInfo.InvariantCulture)+".."+maxH.ToString("F3",CultureInfo.InvariantCulture)
    +" m, Tiefe max "+maxT.ToString("F3",CultureInfo.InvariantCulture)+" m, kleinste Silhouettendifferenz "+minDiff+" Zellen";
  }
  finally{
   foreach(Werkzeichen w in ws)if(w!=null)w.Dispose();
   if(holz!=null)UnityEngine.Object.DestroyImmediate(holz);
   if(metall!=null)UnityEngine.Object.DestroyImmediate(metall);
   if(Application.isPlaying)UnityEngine.Object.Destroy(eltern);else UnityEngine.Object.DestroyImmediate(eltern);
  }
  return bericht;
 }
}
}
