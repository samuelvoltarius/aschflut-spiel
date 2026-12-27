using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Reine Sichtdekoration: je Beruf eine Arbeitsschuerze (bzw. bei handel/schreiber nur Buch- und Geldtasche) als selbst
// erzeugte Meshes (kein Primitiv, kein Collider). Lokal: obere Mitte am Gurt = Ursprung, +Y oben, +Z nach vorn zum Bauch.
// Breite/Tiefe = Halbachsen der Taille ueber der Kleidung, Auslauf = zusaetzliche Tiefe am Saum. Falten wirken nur nach aussen.
// Anschluss: new Werkschurz(eltern,"schmied",stoff,metall,.19f,.13f,.05f); jeden Frame Tick(dt,arbeit,laufen); am Ende Dispose().
// Fremde Materialien werden nie veraendert: je Slot ein MaterialPropertyBlock mit _Stueck=1 und _Color.
public sealed partial class Werkschurz : IDisposable {
 public const int MaxDreiecke=2700,MaxRenderer=3,MaxSlots=6;
 public const float MinBreite=.08f,MaxBreite=.5f,MinTiefe=.05f,MaxTiefe=.4f,MaxAuslauf=.3f;
 public const float Dicke=.0042f,ObereDicke=.0077f,MaxSchwung=.02f;   // ObereDicke: Gurtradius muss >= Tiefe+ObereDicke sein

 const int STOFF=0,UMSCHLAG=1,BORTE=2,NAHT=3,LEDER=4,METALL=5,SLOTS=6;
 const int OPT_RUECKEN=1,OPT_BESATZ=2;
 const float FEDER=180f,DAEMPF=21.5f,SCHWELLE=.0007f;
 static readonly string[] SCHLUESSEL={"mueller","baecker","feld","schmied","heiler","fischer","bau","tischler","handel","schreiber","wirt","koch","wache","alchemist","imker","gerber"};
 static readonly float[] LAENGE={.56f,.56f,.56f,.48f,.39f,.39f,.34f,.34f,.13f,.17f,.44f,.50f,.15f,.52f,.42f,.54f};
 static readonly float[] SCHWUNG={1f,.9f,1f,.55f,.85f,.8f,.75f,.75f,.3f,.3f,.9f,.85f,.3f,.8f,.85f,.5f};
 static readonly float[] AMP={.010f,.008f,.011f,.006f,.009f,.008f,.007f,.007f,0f,0f,.009f,.008f,0f,.008f,.009f,.006f};
 // Erwartete Merkmale Faecher*100+Streifen*10+Schlaufen (C48.01), von Pruefen gegen den echten Aufbau geprueft.
 static readonly int[] MERKMAL={231,222,210,112,521,431,311,420,211,201,212,122,111,412,321,213};
 // Websaeume: Paare (Abstand vom Saum, Breite) in Metern
 static readonly float[][] BORTEN={
  new[]{.034f,.012f,.052f,.006f,.064f,.006f},new[]{.034f,.008f,.050f,.008f},new[]{.040f,.016f},new[]{.026f,.008f},
  new[]{.032f,.007f,.048f,.007f},new[]{.030f,.006f,.042f,.010f,.058f,.006f},new[]{.030f,.020f},
  new[]{.030f,.006f,.044f,.006f},new[]{.012f,.008f},new float[0],
  new[]{.036f,.010f},new[]{.028f,.005f,.040f,.005f},new[]{.020f,.006f},new[]{.034f,.026f},new[]{.030f,.012f,.050f,.004f},new[]{.022f,.012f}
 };
 // Stoff, Umschlag/Taschen, Webkante, Leder (gedaempft, kein Gold)
 static readonly Color[][] FARBE={
  new[]{new Color(.76f,.73f,.64f),new Color(.66f,.62f,.52f),new Color(.45f,.38f,.30f),new Color(.30f,.21f,.14f)},
  new[]{new Color(.85f,.83f,.76f),new Color(.76f,.73f,.65f),new Color(.40f,.49f,.62f),new Color(.36f,.25f,.16f)},
  new[]{new Color(.54f,.52f,.38f),new Color(.47f,.44f,.31f),new Color(.47f,.29f,.19f),new Color(.27f,.18f,.11f)},
  new[]{new Color(.29f,.26f,.23f),new Color(.24f,.21f,.18f),new Color(.40f,.33f,.27f),new Color(.21f,.14f,.09f)},
  new[]{new Color(.58f,.64f,.52f),new Color(.50f,.56f,.44f),new Color(.78f,.74f,.62f),new Color(.34f,.25f,.16f)},
  new[]{new Color(.43f,.50f,.52f),new Color(.36f,.43f,.45f),new Color(.66f,.60f,.46f),new Color(.24f,.19f,.14f)},
  new[]{new Color(.60f,.50f,.36f),new Color(.51f,.42f,.30f),new Color(.31f,.35f,.26f),new Color(.40f,.27f,.15f)},
  new[]{new Color(.71f,.64f,.51f),new Color(.62f,.55f,.43f),new Color(.47f,.25f,.21f),new Color(.47f,.31f,.18f)},
  new[]{new Color(.35f,.30f,.27f),new Color(.30f,.25f,.22f),new Color(.50f,.22f,.19f),new Color(.24f,.15f,.12f)},
  new[]{new Color(.30f,.32f,.27f),new Color(.25f,.27f,.22f),new Color(.43f,.34f,.21f),new Color(.17f,.14f,.12f)},
  new[]{new Color(.50f,.33f,.28f),new Color(.42f,.27f,.23f),new Color(.74f,.67f,.52f),new Color(.30f,.20f,.13f)},
  new[]{new Color(.78f,.79f,.77f),new Color(.69f,.70f,.68f),new Color(.56f,.24f,.20f),new Color(.33f,.22f,.15f)},
  new[]{new Color(.27f,.22f,.20f),new Color(.32f,.24f,.20f),new Color(.46f,.18f,.16f),new Color(.19f,.13f,.10f)},
  new[]{new Color(.36f,.33f,.41f),new Color(.30f,.27f,.35f),new Color(.62f,.52f,.30f),new Color(.26f,.18f,.15f)},
  new[]{new Color(.72f,.62f,.38f),new Color(.63f,.54f,.33f),new Color(.40f,.32f,.20f),new Color(.41f,.28f,.16f)},
  new[]{new Color(.42f,.28f,.18f),new Color(.35f,.23f,.15f),new Color(.22f,.15f,.10f),new Color(.31f,.19f,.11f)}
 };
 static readonly float[] METALLWERT={.02f,.02f,.02f,0f,.04f,.72f},GLATTWERT={.06f,.07f,.06f,.08f,.26f,.42f};
 static readonly int ID_STUECK=Shader.PropertyToID("_Stueck"),ID_FARBE=Shader.PropertyToID("_Color"),
  ID_METALL=Shader.PropertyToID("_Metallic"),ID_GLATT=Shader.PropertyToID("_Glossiness"),ID_GLUT=Shader.PropertyToID("_EmissionColor");

 // Zaehlt lebende, von Werkschurz besessene Unity-Objekte (Mesh, Ersatzmaterial, GameObject).
 public static int Lebend{get;private set;}

 sealed class Netz {
  public Mesh mesh;
  public List<V> pos;
  public V[] ruhe;
  public float[] gew,lat;
  public int[] slotVon;
 }

 readonly List<UnityEngine.Object> besitz=new List<UnityEngine.Object>();
 readonly List<Netz> netze=new List<Netz>();
 readonly MaterialPropertyBlock[] bloecke=new MaterialPropertyBlock[SLOTS];
 Transform elternT;
 GameObject wurzel;
 bool entsorgt;
 float schwung,tempo,phA,phL,gesetztS,gesetztQ,schwungFaktor,hebung;

 public string Beruf{get;private set;}
 public GameObject Wurzel=>wurzel;
 public bool Entsorgt=>entsorgt;
 public float Breite{get;private set;}
 public float Tiefe{get;private set;}
 public float Auslauf{get;private set;}
 public float Laenge{get;private set;}
 public float SaumBreite{get;private set;}
 public float SaumTiefe{get;private set;}
 public int Falten{get;private set;}
 public int Faecher{get;private set;}
 public int Streifen{get;private set;}
 public int Schlaufen{get;private set;}
 public int Merkmal=>Faecher*100+Streifen*10+Schlaufen;
 public int DreieckeAnzahl{get;private set;}
 public int RendererAnzahl{get;private set;}
 public int MaterialSlots{get;private set;}
 public int Stoffmaske{get;private set;}
 public int Formupdates{get;private set;}
 public Bounds Huelle{get;private set;}
 public float Schwung=>schwung;
 public bool Weltfremd=>!entsorgt&&ElternUngeeignet();

 public Werkschurz(Transform eltern,string beruf,Material stoff,Material metall,float breite,float tiefe,float auslauf){
  if(beruf==null)throw new ArgumentNullException("beruf");
  int idx=Array.IndexOf(SCHLUESSEL,beruf.Trim().ToLowerInvariant());
  if(idx<0)throw new ArgumentException("Werkschurz: unbekannter Beruf '"+beruf+"', erlaubt: "+string.Join(", ",SCHLUESSEL),"beruf");
  if(!Endlich(breite))throw new ArgumentException("Werkschurz: breite ist keine endliche Zahl","breite");
  if(!Endlich(tiefe))throw new ArgumentException("Werkschurz: tiefe ist keine endliche Zahl","tiefe");
  if(!Endlich(auslauf))throw new ArgumentException("Werkschurz: auslauf ist keine endliche Zahl","auslauf");
  elternT=eltern;
  Beruf=SCHLUESSEL[idx];
  Breite=Clamp(breite,MinBreite,MaxBreite);
  Tiefe=Clamp(tiefe,MinTiefe,MaxTiefe);
  Auslauf=Clamp(auslauf,0f,MaxAuslauf);
  try{Aufbauen(idx,eltern,stoff,metall);}
  catch(Exception){Dispose();throw;}
 }

 // Sekundaere Bewegung: arbeit/laufen 0..1. Nur Auslenkung nach aussen (+Z), gedaempfte Feder, Mesh nur bei
 // spuerbarer Aenderung. Bei weltfremden Eltern (null, Skalierung 0/NaN) nur neutrale Neigung der Wurzel.
 public void Tick(float dt,float arbeit,float laufen){
  if(entsorgt||wurzel==null)return;
  if(!Endlich(dt)||dt<0f)dt=0f;
  dt=Min(dt,.05f);
  arbeit=Endlich(arbeit)?Clamp01(arbeit):0f;
  laufen=Endlich(laufen)?Clamp01(laufen):0f;
  phA+=dt*8.2f;if(phA>2f*PI)phA-=2f*PI;
  phL+=dt*(10f+5.5f*laufen);if(phL>2f*PI)phL-=2f*PI;
  float ziel=schwungFaktor*(arbeit*.006f*(.5f+.5f*Sin(phA))+laufen*.014f*(.5f+.5f*Sin(phL)));
  int n=Min(3,CeilToInt(dt*60f));
  float h=n>0?dt/n:0f;
  for(int i=0;i<n;i++){
   float acc=FEDER*(ziel-schwung)-DAEMPF*tempo;
   tempo+=acc*h;schwung+=tempo*h;
   if(schwung<0f){schwung=0f;if(tempo<0f)tempo=0f;}
   else if(schwung>MaxSchwung){schwung=MaxSchwung;if(tempo>0f)tempo=0f;}
  }
  if(ziel<=0f&&schwung<.0002f&&Abs(tempo)<.01f){schwung=0f;tempo=0f;}
  Transform wt=wurzel.transform;
  if(ElternUngeeignet()){
   wt.localRotation=Quaternion.Euler(-Atan2(schwung,Laenge)*Rad2Deg,0f,0f);
   return;
  }
  if(wt.localRotation!=Quaternion.identity)wt.localRotation=Quaternion.identity;
  float q=Sin(phL*.5f+phA*1.3f);
  if(Abs(schwung-gesetztS)>SCHWELLE||(schwung>0f&&Abs(q-gesetztQ)*schwung>SCHWELLE)||(schwung==0f&&gesetztS!=0f))Formen(schwung,q);
 }

 void Formen(float s,float q){
  for(int n=0;n<netze.Count;n++){
   Netz nz=netze[n];
   if(nz.mesh==null)continue;
   for(int i=0;i<nz.ruhe.Length;i++){
    V r=nz.ruhe[i];
    float g=nz.gew[i];
    if(g>0f)r.z+=s*g*(1f+.3f*q*nz.lat[i]);
    nz.pos[i]=r;
   }
   nz.mesh.SetVertices(nz.pos);
  }
  gesetztS=s;gesetztQ=q;Formupdates++;
 }

 bool ElternUngeeignet(){
  if(elternT==null)return true;
  V sc=elternT.lossyScale,p=elternT.position;
  if(!Endlich(sc.x)||!Endlich(sc.y)||!Endlich(sc.z)||!Endlich(p.x)||!Endlich(p.y)||!Endlich(p.z))return true;
  return Abs(sc.x)<1e-3f||Abs(sc.y)<1e-3f||Abs(sc.z)<1e-3f||Abs(sc.x)>1e3f||Abs(sc.y)>1e3f||Abs(sc.z)>1e3f;
 }

 public void Dispose(){
  if(entsorgt)return;
  entsorgt=true;
  for(int i=besitz.Count-1;i>=0;i--)Weg(besitz[i]);
  besitz.Clear();netze.Clear();
  wurzel=null;elternT=null;
 }

 static bool Endlich(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 static float Bog(float x){return Max(0f,Sin(PI*Clamp01(x)));}

 static void Weg(UnityEngine.Object o){
  Lebend--;
  if(o==null)return;
  if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }

 T Neu<T>(T o) where T:UnityEngine.Object{
  besitz.Add(o);Lebend++;
  return o;
 }

 Material Ersatz(string name){
  Shader sh=Shader.Find("Standard");
  if(sh==null)sh=Shader.Find("Unlit/Color");
  if(sh==null)sh=Shader.Find("Sprites/Default");
  if(sh==null)throw new InvalidOperationException("Werkschurz: kein Shader fuer Ersatzmaterial gefunden");
  var m=Neu(new Material(sh));m.name=name;
  return m;
 }

 static Color Faden(Color c){
  float lum=c.r*.3f+c.g*.59f+c.b*.11f;
  if(lum>.5f)return new Color(c.r*.7f,c.g*.7f,c.b*.7f,1f);
  return new Color(Lerp(c.r,.82f,.5f),Lerp(c.g,.78f,.5f),Lerp(c.b,.68f,.5f),1f);
 }

 void Aufbauen(int idx,Transform eltern,Material stoff,Material metall){
  bool schuerze=Schuerze(idx);
  var k=new Schnitt();
  k.b=Breite;k.t=Tiefe;k.a=Auslauf;k.L=LAENGE[idx];
  k.rise=schuerze?.065f*k.L:0f;
  k.amp=schuerze?AMP[idx]:0f;
  k.dick=schuerze?Dicke:.0015f;
  k.nF=schuerze?Clamp(RoundToInt(Breite*.88f*2f/.085f),3,6):0;
  k.p1=idx*.9f;k.p2=idx*1.7f+.5f;
  var bau=new Bauer(k);
  switch(idx){
   case 0:bau.Mueller();break;
   case 1:bau.Baecker();break;
   case 2:bau.Feld();break;
   case 3:bau.Schmied();break;
   case 4:bau.Heiler();break;
   case 5:bau.Fischer();break;
   case 6:bau.Bau();break;
   case 7:bau.Tischler();break;
   case 8:bau.Handel();break;
   case 9:bau.Schreiber();break;
   case 10:bau.Wirt();break;
   case 11:bau.Koch();break;
   case 12:bau.Wache();break;
   case 13:bau.Alchemist();break;
   case 14:bau.Imker();break;
   default:bau.Gerber();break;
  }
  Laenge=k.L;Falten=k.nF;Faecher=bau.faecher;Streifen=bau.streifen;Schlaufen=bau.schlaufen;
  SaumBreite=schuerze?(k.b+.6f*k.a)*Sin(k.Phi(1f)):0f;
  SaumTiefe=schuerze?k.t+k.a:0f;
  hebung=k.rise;schwungFaktor=SCHWUNG[idx];
  var f=bau.f;

  var w=Neu(new GameObject("Werkschurz · "+Beruf));
  wurzel=w;
  if(eltern!=null){w.transform.SetParent(eltern,false);w.layer=eltern.gameObject.layer;}
  w.transform.localPosition=V.zero;
  w.transform.localRotation=Quaternion.identity;
  Material mS=stoff!=null?stoff:Ersatz("Werkschurz · Stoff");
  Material mM=metall!=null?metall:Ersatz("Werkschurz · Metall");

  Color[] fb=FARBE[idx];
  var farbe=new Color[SLOTS];
  farbe[STOFF]=fb[0];farbe[UMSCHLAG]=fb[1];farbe[BORTE]=fb[2];farbe[LEDER]=fb[3];farbe[NAHT]=Faden(fb[0]);
  farbe[METALL]=idx==3?new Color(.22f,.22f,.23f,1f):new Color(.36f,.35f,.33f,1f);
  for(int i=0;i<SLOTS;i++){
   var pb=new MaterialPropertyBlock();
   pb.SetFloat(ID_STUECK,1f);pb.SetColor(ID_FARBE,farbe[i]);
   pb.SetFloat(ID_METALL,METALLWERT[i]);pb.SetFloat(ID_GLATT,GLATTWERT[i]);pb.SetColor(ID_GLUT,Color.black);
   bloecke[i]=pb;
  }

  int[][] gruppen={new[]{STOFF,UMSCHLAG,BORTE,NAHT},new[]{LEDER},new[]{METALL}};
  string[] namen={"Stoff","Leder","Metall"};
  int dreiecke=0,renderer=0,slots=0,maske=0;
  bool erstes=true;V mn=V.zero,mx=V.zero;
  for(int g=0;g<gruppen.Length;g++){
   var verts=new List<V>();var subs=new List<List<int>>();var belegt=new List<int>();
   foreach(int sl in gruppen[g]){
    if(f.t[sl].Count==0)continue;
    int off=verts.Count;
    verts.AddRange(f.v[sl]);
    var ixl=new List<int>(f.t[sl].Count);
    foreach(int ix in f.t[sl])ixl.Add(ix+off);
    subs.Add(ixl);belegt.Add(sl);maske|=1<<sl;
   }
   if(subs.Count==0)continue;
   var mesh=Neu(new Mesh());mesh.name="Werkschurz · "+Beruf+" · "+namen[g];
   mesh.MarkDynamic();
   var uv=new List<Vector2>(verts.Count);
   V lo=verts[0],hi=verts[0];
   foreach(V p in verts){uv.Add(new Vector2(p.x*3f+.5f,p.y*3f));lo=V.Min(lo,p);hi=V.Max(hi,p);}
   mesh.SetVertices(verts);
   mesh.subMeshCount=subs.Count;
   for(int sm=0;sm<subs.Count;sm++){mesh.SetTriangles(subs[sm],sm);dreiecke+=subs[sm].Count/3;}
   mesh.SetUVs(0,uv);
   mesh.RecalculateNormals();mesh.RecalculateBounds();
   if(erstes){mn=lo;mx=hi;erstes=false;}else{mn=V.Min(mn,lo);mx=V.Max(mx,hi);}

   var nz=new Netz();
   nz.mesh=mesh;nz.pos=new List<V>(verts);nz.ruhe=verts.ToArray();nz.slotVon=belegt.ToArray();
   nz.gew=new float[verts.Count];nz.lat=new float[verts.Count];
   for(int i=0;i<verts.Count;i++){
    V q=verts[i];
    float wy=Clamp01((-q.y-.45f*k.L)/(.55f*k.L));wy*=wy;
    nz.gew[i]=wy*Clamp01((q.z+.004f)/.02f);
    nz.lat[i]=Clamp(q.x/k.b,-1f,1f);
   }
   netze.Add(nz);

   var go=Neu(new GameObject(namen[g]));
   go.layer=w.layer;
   go.transform.SetParent(w.transform,false);
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var mr=go.AddComponent<MeshRenderer>();
   var ms=new Material[belegt.Count];
   for(int kk=0;kk<ms.Length;kk++)ms[kk]=belegt[kk]==METALL?mM:mS;
   mr.sharedMaterials=ms;
   for(int kk=0;kk<ms.Length;kk++)mr.SetPropertyBlock(bloecke[belegt[kk]],kk);
   renderer++;slots+=ms.Length;
  }
  if(dreiecke>MaxDreiecke)throw new InvalidOperationException("Werkschurz: "+Beruf+" hat "+dreiecke+" Dreiecke, erlaubt "+MaxDreiecke);
  DreieckeAnzahl=dreiecke;RendererAnzahl=renderer;MaterialSlots=slots;Stoffmaske=maske;
  Huelle=new Bounds((mn+mx)*.5f,mx-mn);
 }

 // ---------------------------------------------------------------- Schnittflaeche
 // Vordere Bahn um die Taillen-Ellipse: s -1..1 quer, v 0..1 vom Gurt zum Saum. Basis liegt auf/ausserhalb der Ellipse,
 // Falten (Hub) und Dicke gehen nur nach aussen.
 sealed class Schnitt {
  public float b,t,a,L,rise,amp,dick,p1,p2;
  public int nF;
  static float Ease(float v){return v*v*(3f-2f*v);}
  public float Phi(float v){return Lerp(1.02f,1.16f,v);}
  public float Rx(float v){return b+.6f*a*Ease(v);}
  public float Rz(float v){return t+a*Ease(v);}
  public float Lokal(float s){return L-rise*s*s;}
  public V Basis(float s,float v){
   float phi=s*Phi(v);
   return new V(Rx(v)*Sin(phi),-v*Lokal(s),Rz(v)*Cos(phi));
  }
  public V Radial(float s,float v){
   float phi=s*Phi(v);
   float nx=Sin(phi)/Rx(v),nz=Cos(phi)/Rz(v),l=Sqrt(nx*nx+nz*nz);
   return new V(nx/l,0f,nz/l);
  }
  public float Hub(float s,float v){
   if(amp<=0f)return 0f;
   float g=Clamp01((v-.03f)/.55f);g=g*g*(3f-2f*g);
   float rand=1f-.5f*s*s;
   float w1=.5f+.5f*Sin(nF*PI*s+p1+1.2f*v);
   float w2=.5f+.5f*Sin((2*nF+1)*PI*s*.5f+p2+2.6f*v);
   return amp*g*rand*(.75f*w1+.25f*w2);
  }
  public V Auf(float s,float v,float d){return Basis(s,v)+Radial(s,v)*(Hub(s,v)+dick+d);}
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
  public void Flaeche(int s,V a,V b,V c,V d,V aussen){
   if(V.Dot(V.Cross(b-a,c-a),aussen)<0f){V x=b;b=d;d=x;}
   Tri(s,a,b,c);Tri(s,a,c,d);
  }
  // Parametrisches Gitter mit gemeinsamen Ecken. solid: Ausrichtung ueber das Volumen, sonst ueber soll.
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
  // Umdrehungskoerper um die Achse p0->p1, Radius r(t), an beiden Enden geschlossen.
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
  public void Ellipsoid(int s,V c,float rx,float ry,float rz,Quaternion rot,int nu,int nv){
   Gitter(s,nu,nv,(a,b)=>{
    float ph=a*2f*PI,th=b*PI;
    return c+rot*new V(rx*Sin(th)*Cos(ph),ry*Cos(th),rz*Sin(th)*Sin(ph));
   },true,false,true,V.zero);
  }
  public void Torus(int s,V c,V n,float R,float r,int nu,int nv){
   V ex=V.Cross(n,Abs(n.y)<.9f?V.up:V.right).normalized;
   V ey=V.Cross(n,ex);
   Gitter(s,nu,nv,(a,b)=>{
    float al=a*2f*PI,be=b*2f*PI,ca=Cos(al),sa=Sin(al);
    V pfad=c+ex*(R*ca)+ey*(R*sa);
    V aussen=(ex*ca+ey*sa).normalized;
    return pfad+(aussen*Cos(be)+n*Sin(be))*r;
   },true,true,true,V.zero);
  }
 }

 // ---------------------------------------------------------------- Bauteile
 sealed partial class Bauer {
  public readonly Form f=new Form();
  readonly Schnitt k;
  public int faecher,streifen,schlaufen;
  public Bauer(Schnitt k){this.k=k;}
  float HalbBreite{get{return k.b*.88f;}}

  V Aussen(V p){return new V(p.x/(k.b*k.b),0f,p.z/(k.t*k.t)).normalized;}

  void Niete(V p){
   V n=Aussen(p);
   f.Dreh(METALL,p,p+n*.0035f,q=>.0042f,6,1);
  }

  // Rueckseite, gefaltete Vorderseite, Saumkanten, abgesetzter Umschlag, Doppelnaehte, Webkante
  public void Rumpf(float umschlagH,float[] borten){
   const int NU=24,NV=10;
   float L=k.L;
   f.Gitter(STOFF,NU,2,(u,w)=>k.Basis(u*2f-1f,w),false,false,false,V.back);
   f.Gitter(STOFF,NU,NV,(u,w)=>k.Auf(u*2f-1f,w,0f),false,false,false,V.forward);
   for(int i=0;i<NU;i++){
    float s0=(float)i/NU*2f-1f,s1=(float)(i+1)/NU*2f-1f;
    f.Flaeche(STOFF,k.Basis(s0,1f),k.Basis(s1,1f),k.Auf(s1,1f,0f),k.Auf(s0,1f,0f),V.down);
   }
   for(int sg=-1;sg<=1;sg+=2)
    for(int j=0;j<NV;j++){
     float v0=(float)j/NV,v1=(float)(j+1)/NV;
     f.Flaeche(STOFF,k.Basis(sg,v0),k.Basis(sg,v1),k.Auf(sg,v1,0f),k.Auf(sg,v0,0f),new V(sg,0f,0f));
    }
   // Umschlag mit gebogenem Rand
   Func<float,float> vu=sv=>Min(.42f,umschlagH/L*(1f+.35f*sv*sv));
   f.Gitter(UMSCHLAG,NU,3,(u,w)=>{float s=u*2f-1f;return k.Auf(s,w*vu(s),.0035f);},false,false,false,V.forward);
   for(int i=0;i<NU;i++){
    float s0=(float)i/NU*2f-1f,s1=(float)(i+1)/NU*2f-1f;
    f.Flaeche(UMSCHLAG,k.Auf(s0,vu(s0),0f),k.Auf(s1,vu(s1),0f),k.Auf(s1,vu(s1),.0035f),k.Auf(s0,vu(s0),.0035f),V.down);
   }
   for(int q=0;q<2;q++){
    float off=.007f+.007f*q;
    f.Gitter(NAHT,16,1,(u,w)=>{
     float s=u*2f-1f,m=off+(w*2f-1f)*.0012f;
     return k.Auf(s,Max(0f,vu(s)-m/L),.0044f);},false,false,false,V.forward);
   }
   // Saum: Doppelnaht
   for(int q=0;q<2;q++){
    float off=.010f+.008f*q;
    f.Gitter(NAHT,16,1,(u,w)=>{
     float s=u*2f-1f,m=off+(w*2f-1f)*.0013f;
     return k.Auf(s,1f-m/k.Lokal(s),.0009f);},false,false,false,V.forward);
   }
   // Seitennaht je Seite
   for(int sg=-1;sg<=1;sg+=2){
    float sx=sg;
    f.Gitter(NAHT,8,1,(u,w)=>{
     float s=sx*(1f-(.012f+(w*2f-1f)*.0012f)/HalbBreite);
     return k.Auf(s,Lerp(vu(sx)+.015f,.965f,u),.0009f);},false,false,false,V.forward);
   }
   // Websaum: farbige Streifen parallel zur Saumkante, folgen Weite und Auslauf
   for(int q=0;q+1<borten.Length;q+=2){
    float ab=borten[q],br=borten[q+1];
    f.Gitter(BORTE,NU,1,(u,w)=>{
     float s=u*2f-1f;
     return k.Auf(s,1f-(ab+br*w)/k.Lokal(s),.0012f);},false,false,false,V.forward);
    streifen++;
   }
  }

  // Seitliche Bindung: Baender um die Taille zum Knoten am Ruecken mit Schleife und zwei ungleichen Enden
  public void Baender(){
   float yc=-.022f;
   for(int sg=-1;sg<=1;sg+=2){
    float sx=sg,p0=k.Phi(.05f),p1=PI-.07f;
    Func<float,float,float,V> pos=(u,off,dy)=>{
     float ph=Lerp(p0,p1,u);
     return new V(sx*(k.b+off)*Sin(ph),yc+dy,(k.t+off)*Cos(ph));};
    f.Gitter(UMSCHLAG,10,1,(u,w)=>pos(u,.0047f,(w*2f-1f)*.011f),false,false,false,new V(sx,0f,0f));
    f.Gitter(UMSCHLAG,10,1,(u,w)=>pos(u,.0017f,(w*2f-1f)*.011f),false,false,false,new V(-sx,0f,0f));
   }
   f.Ellipsoid(UMSCHLAG,new V(0f,yc,-(k.t+.010f)),.013f,.012f,.009f,Quaternion.identity,6,4);
   for(int sg=-1;sg<=1;sg+=2)
    f.Ellipsoid(UMSCHLAG,new V(sg*.028f,yc+.007f,-(k.t+.009f)),.019f,.008f,.005f,Quaternion.Euler(0f,0f,sg*28f),6,4);
   float[] lang={.15f,.115f};
   for(int e=0;e<2;e++){
    float xm=e==0?-.014f:.016f,len=lang[e],nei=e==0?-1f:1f;
    Func<float,float,float,V> pe=(al,qu,dz)=>new V(xm+nei*.02f*al*al+(qu*2f-1f)*.011f,yc-.012f-len*al,-(k.t+.0125f)+dz-.005f*al);
    f.Gitter(UMSCHLAG,2,5,(a,b)=>pe(b,a,0f),false,false,false,V.back);
    f.Gitter(UMSCHLAG,2,5,(a,b)=>pe(b,a,.003f),false,false,false,V.forward);
   }
  }

  // Flaechenfunktion einer aufgesetzten Tasche: a quer 0..1, b von oben 0..1; Raender liegen flach, Mitte baucht aus.
  public Func<float,float,V> Fach(float s0,float s1,float v0,float v1,float rund,float bauch,float d){
   return (a,b)=>{
    float e=Abs(2f*a-1f);
    float vb=v1-rund*(v1-v0)*e*e*e;
    float g=.2f*(1f-b)+.8f*Pow(Bog(b),.6f);
    return k.Auf(Lerp(s0,s1,a),Lerp(v0,vb,b),d+bauch*g*Pow(Bog(a),.7f));
   };
  }

  // Tasche mit optionalen Trennnaehten (teiler), Klappe (Anteil der Hoehe, 0 = ohne), Nieten, Rueckenplatte, Besatz
  public Func<float,float,V> Tasche(int slot,float s0,float s1,float v0,float v1,float rund,float bauch,float d,int teiler,float klappe,int klappenSlot,int nieten,int opt){
   int na=Clamp(RoundToInt((s1-s0)*5f)/2*2,4,8);
   float hm=(v1-v0)*k.L,wm=(s1-s0)*HalbBreite;
   var fp=Fach(s0,s1,v0,v1,rund,bauch,d);
   var fs=Fach(s0,s1,v0,v1,rund,bauch,d+.0009f);
   f.Gitter(slot,na,5,fp,false,false,false,V.forward);
   if((opt&OPT_RUECKEN)!=0)f.Gitter(slot,na,2,Fach(s0,s1,v0,v1,rund,0f,d-.0006f),false,false,false,V.back);
   for(int q=0;q<2;q++){
    float m=.0055f+.0045f*q;
    float ia=m/wm,ib=m/hm,ha=.0012f/wm,hb=.0012f/hm;
    f.Gitter(NAHT,10,1,(u,w)=>{
     float r=w*2f-1f,ja=ia+r*ha,jb=ib+r*hb,aa,bb;
     if(u<.3f){aa=ja;bb=Lerp(jb,1f-jb,u/.3f);}
     else if(u<.7f){aa=Lerp(ja,1f-ja,(u-.3f)/.4f);bb=1f-jb;}
     else{aa=1f-ja;bb=Lerp(1f-jb,jb,(u-.7f)/.3f);}
     return fs(aa,bb);},false,false,false,V.forward);
   }
   for(int i=1;i<=teiler;i++){
    float ai=(float)i/(teiler+1);
    f.Gitter(NAHT,4,1,(u,w)=>fs(ai+(w*2f-1f)*.0012f/wm,Lerp(.05f,.95f,u)),false,false,false,V.forward);
   }
   faecher+=teiler+1;
   if((opt&OPT_BESATZ)!=0){
    int bs=slot==UMSCHLAG?STOFF:slot;
    float bh=Min(.2f,.012f/hm);
    var fb=Fach(s0,s1,v0,v1,rund,bauch,d+.0025f);
    var fbs=Fach(s0,s1,v0,v1,rund,bauch,d+.0034f);
    f.Gitter(bs,na,1,(u,w)=>fb(u,Lerp(-.03f,bh,w)),false,false,false,V.forward);
    f.Gitter(NAHT,na,1,(u,w)=>fbs(u,bh-.005f/hm+(w*2f-1f)*.0012f/hm),false,false,false,V.forward);
   }
   if(klappe>0f){
    var ff=Fach(s0,s1,v0,v1,rund,bauch,d+.0035f);
    var ffs=Fach(s0,s1,v0,v1,rund,bauch,d+.0044f);
    Func<float,float> bl=ax=>{float e=Abs(2f*ax-1f);return klappe*(1f-.45f*e*e);};
    f.Gitter(klappenSlot,na,3,(u,w)=>ff(u,Lerp(-.04f,bl(u),w)),false,false,false,V.forward);
    for(int i=0;i<na;i++){
     float a0=(float)i/na,a1=(float)(i+1)/na;
     f.Flaeche(klappenSlot,fp(a0,bl(a0)),fp(a1,bl(a1)),ff(a1,bl(a1)),ff(a0,bl(a0)),V.down);
    }
    f.Gitter(NAHT,na,1,(u,w)=>ffs(u,bl(u)-.0065f/hm+(w*2f-1f)*.0012f/hm),false,false,false,V.forward);
    for(int i=0;i<nieten;i++){
     float an=nieten==1?.5f:(i==0?.28f:.72f);
     Niete(ff(an,bl(an)-.0045f/hm));
    }
   }
   return fp;
  }

  // Lasche vom Gurt (y=0) bis vEnd, doppelt (aussen/innen)
  void Lasche(int slot,float s,float vEnd,float breite,float d){
   float hs=breite*.5f/HalbBreite;
   f.Gitter(slot,1,2,(u,w)=>k.Auf(s+(u*2f-1f)*hs,w*vEnd,d+.0006f),false,false,false,V.forward);
   f.Gitter(slot,1,2,(u,w)=>k.Auf(s+(u*2f-1f)*hs,w*vEnd,d-.0006f),false,false,false,V.back);
  }

  // Aufgenaehte Schlaufe (z. B. Hammer, Tuch), in der Mitte abgehoben
  public void Schlaufe(int slot,float s,float v0,float v1,float breite,float hub,float d,bool nieten){
   float hs=breite*.5f/HalbBreite;
   Func<float,float,float,V> p=(u,w,o)=>k.Auf(s+(w*2f-1f)*hs,Lerp(v0,v1,u),d+o+hub*Bog(u));
   f.Gitter(slot,6,1,(u,w)=>p(u,w,.0022f),false,false,false,V.forward);
   f.Gitter(slot,6,1,(u,w)=>p(u,w,0f),false,false,false,V.back);
   if(nieten){Niete(p(0f,.5f,.0022f));Niete(p(1f,.5f,.0022f));}
   schlaufen++;
  }

  // ------------------------------------------------ Berufe (Lage in s/v der Schnittflaeche)
  // Mueller: tiefe Mehltasche links mit Besatz, kleine Klappentasche rechts, Tuchschlaufe.
  public void Mueller(){
   Rumpf(.075f,BORTEN[0]);Baender();
   Tasche(UMSCHLAG,-.92f,-.18f,.45f,.82f,.5f,.022f,.0025f,0,0f,UMSCHLAG,0,OPT_BESATZ);
   Tasche(UMSCHLAG,.30f,.66f,.30f,.46f,.3f,.008f,.0025f,0,.5f,LEDER,1,0);
   Schlaufe(UMSCHLAG,.84f,.22f,.52f,.03f,.02f,.0025f,false);
  }

  // Baecker: breite zweigeteilte Tasche rechts, Teigschaber- und Tuchschlaufe links.
  public void Baecker(){
   Rumpf(.07f,BORTEN[1]);Baender();
   Tasche(UMSCHLAG,.05f,.88f,.42f,.74f,.35f,.012f,.0025f,1,0f,UMSCHLAG,0,OPT_BESATZ);
   Schlaufe(LEDER,-.80f,.24f,.54f,.02f,.014f,.0025f,true);
   Schlaufe(UMSCHLAG,-.48f,.22f,.60f,.032f,.02f,.0025f,false);
  }

  // Feld: stark ausgebauchter Samenbeutel mit Lederzug rechts, kleine Ledertasche links.
  public void Feld(){
   Rumpf(.08f,BORTEN[2]);Baender();
   Tasche(UMSCHLAG,.20f,.90f,.44f,.86f,.7f,.028f,.0025f,0,0f,UMSCHLAG,0,0);
   float hm=(.86f-.44f)*k.L;
   var fs=Fach(.20f,.90f,.44f,.86f,.7f,.028f,.0025f+.0012f);
   f.Gitter(LEDER,8,1,(u,w)=>fs(u,.07f+(w*2f-1f)*.0025f/hm),false,false,false,V.forward);
   f.Ellipsoid(LEDER,fs(.86f,.07f),.006f,.006f,.005f,Quaternion.identity,6,4);
   Tasche(UMSCHLAG,-.84f,-.40f,.34f,.54f,.3f,.008f,.0025f,0,.55f,LEDER,1,0);
  }

  // Schmied: Lederverstaerkung auf der unteren Bahn mit Nieten, Hammer- und Zangenschlaufe, kleine Ledertasche.
  public void Schmied(){
   Rumpf(.06f,BORTEN[3]);Baender();
   const float SM=.80f,VU=.915f;
   const int NL=14;
   Func<float,float> vo=sq=>Lerp(.27f,.22f,Min(1f,sq*sq/(SM*SM)));
   f.Gitter(LEDER,NL,8,(u,w)=>{float sa=Lerp(-SM,SM,u);return k.Auf(sa,Lerp(vo(sa),VU,w),.0035f);},false,false,false,V.forward);
   for(int i=0;i<NL;i++){
    float s0=Lerp(-SM,SM,(float)i/NL),s1=Lerp(-SM,SM,(float)(i+1)/NL);
    f.Flaeche(LEDER,k.Auf(s0,vo(s0),0f),k.Auf(s1,vo(s1),0f),k.Auf(s1,vo(s1),.0035f),k.Auf(s0,vo(s0),.0035f),V.up);
    f.Flaeche(LEDER,k.Auf(s0,VU,0f),k.Auf(s1,VU,0f),k.Auf(s1,VU,.0035f),k.Auf(s0,VU,.0035f),V.down);
   }
   for(int sg=-1;sg<=1;sg+=2)
    for(int j=0;j<8;j++){
     float se=sg*SM,va=Lerp(vo(se),VU,j/8f),vb=Lerp(vo(se),VU,(j+1)/8f);
     f.Flaeche(LEDER,k.Auf(se,va,0f),k.Auf(se,vb,0f),k.Auf(se,vb,.0035f),k.Auf(se,va,.0035f),new V(sg,0f,0f));
    }
   for(int q=0;q<2;q++){
    float off=.007f+.006f*q;
    f.Gitter(NAHT,14,1,(u,w)=>{float sa=Lerp(-SM,SM,u);return k.Auf(sa,vo(sa)+(off+(w*2f-1f)*.0012f)/k.L,.0047f);},false,false,false,V.forward);
   }
   f.Gitter(NAHT,14,1,(u,w)=>{float sa=Lerp(-SM,SM,u);return k.Auf(sa,VU-(.007f+(w*2f-1f)*.0012f)/k.L,.0047f);},false,false,false,V.forward);
   for(int sg=-1;sg<=1;sg+=2){
    float sx=sg;
    f.Gitter(NAHT,8,1,(u,w)=>{
     float sa=sx*(SM-(.007f+(w*2f-1f)*.0012f)/HalbBreite);
     return k.Auf(sa,Lerp(vo(sa)+.02f,VU-.02f,u),.0047f);},false,false,false,V.forward);
   }
   float[] rs={-.62f,-.31f,0f,.31f,.62f};
   foreach(float rv in rs)Niete(k.Auf(rv,vo(rv)+.018f/k.L,.0035f));
   Niete(k.Auf(-.72f,VU-.018f/k.L,.0035f));Niete(k.Auf(.72f,VU-.018f/k.L,.0035f));
   Tasche(LEDER,-.64f,-.22f,.40f,.62f,.3f,.008f,.0047f,0,.5f,LEDER,1,0);
   Schlaufe(LEDER,.50f,.36f,.70f,.024f,.016f,.0035f,true);
   Schlaufe(LEDER,.73f,.36f,.60f,.022f,.014f,.0035f,true);
  }

  // Heiler: Kraeuterreihe mit vier schmalen Faechern rechts, Klappentasche links, Flaschenschlaufe.
  public void Heiler(){
   Rumpf(.07f,BORTEN[4]);Baender();
   Tasche(UMSCHLAG,.12f,.86f,.40f,.78f,.2f,.009f,.0025f,3,0f,UMSCHLAG,0,OPT_BESATZ);
   Tasche(UMSCHLAG,-.82f,-.44f,.46f,.62f,.3f,.008f,.0025f,0,.45f,LEDER,1,0);
   Schlaufe(LEDER,-.20f,.30f,.52f,.018f,.016f,.0025f,true);
  }

  // Fischer: breite Beuteltasche links, Nadelfaecher aus Leder rechts, Messerschlaufe dazwischen.
  public void Fischer(){
   Rumpf(.065f,BORTEN[5]);Baender();
   Tasche(UMSCHLAG,-.80f,-.02f,.55f,.88f,.6f,.016f,.0025f,0,0f,UMSCHLAG,0,OPT_BESATZ);
   Tasche(LEDER,.34f,.88f,.30f,.52f,.15f,.008f,.0025f,2,0f,LEDER,0,0);
   Schlaufe(LEDER,.14f,.52f,.82f,.02f,.012f,.0025f,true);
  }

  // Bau: grosse Klappentasche links, zweigeteilte Tasche rechts, Hammerschlaufe.
  public void Bau(){
   Rumpf(.075f,BORTEN[6]);Baender();
   Tasche(UMSCHLAG,-.92f,-.30f,.40f,.86f,.22f,.014f,.0025f,0,.45f,LEDER,2,0);
   Tasche(UMSCHLAG,.30f,.66f,.36f,.60f,.2f,.007f,.0025f,1,0f,UMSCHLAG,0,OPT_BESATZ);
   Schlaufe(LEDER,.84f,.34f,.72f,.022f,.016f,.0025f,true);
  }

  // Tischler: hohe Regeltasche mit drei Faechern rechts, kleine Klappentasche links.
  public void Tischler(){
   Rumpf(.08f,BORTEN[7]);Baender();
   var r=Tasche(UMSCHLAG,.28f,.70f,.34f,.93f,.15f,.007f,.0025f,2,0f,UMSCHLAG,0,OPT_BESATZ);
   Niete(r(.08f,.1f));Niete(r(.92f,.1f));
   Tasche(UMSCHLAG,-.86f,-.42f,.42f,.66f,.3f,.008f,.0025f,0,.42f,UMSCHLAG,1,0);
  }

  // Handel (keine Schuerze): breite Ledergeldtasche links, flache Tuch-Buchtasche mit Webkante rechts.
  public void Handel(){
   Tasche(LEDER,-.98f,-.18f,.16f,1f,.6f,.022f,.0021f,0,.55f,LEDER,2,OPT_RUECKEN);
   Lasche(LEDER,Lerp(-.98f,-.18f,.22f),.18f,.018f,.0021f);
   Lasche(LEDER,Lerp(-.98f,-.18f,.78f),.18f,.018f,.0021f);
   Tasche(STOFF,.22f,.90f,.14f,.80f,.15f,.010f,.0021f,0,0f,STOFF,0,OPT_RUECKEN|OPT_BESATZ);
   Lasche(LEDER,Lerp(.22f,.90f,.25f),.16f,.018f,.0021f);
   Lasche(LEDER,Lerp(.22f,.90f,.75f),.16f,.018f,.0021f);
   var fb=Fach(.22f,.90f,.14f,.80f,.15f,.010f,.0021f+.0012f);
   float ab=BORTEN[8][0],br=BORTEN[8][1],hm=(.80f-.14f)*k.L;
   f.Gitter(BORTE,8,1,(u,w)=>fb(u,1f-(ab+br*w)/hm),false,false,false,V.forward);
   streifen++;
   Schlaufe(LEDER,.95f,.16f,.50f,.014f,.010f,.0021f,false);
  }

  // Schreiber (keine Schuerze): Buchtasche mit Riemen und Schnalle links, kleine Geldtasche, Griffelschlaufe.
  public void Schreiber(){
   Tasche(LEDER,-1f,-.16f,.16f,1f,.25f,.016f,.0021f,0,.6f,LEDER,0,OPT_RUECKEN);
   Lasche(LEDER,Lerp(-1f,-.16f,.22f),.18f,.018f,.0021f);
   Lasche(LEDER,Lerp(-1f,-.16f,.78f),.18f,.018f,.0021f);
   float wm=.84f*HalbBreite;
   var ff=Fach(-1f,-.16f,.16f,1f,.25f,.016f,.0021f+.0035f+.001f);
   var fq=Fach(-1f,-.16f,.16f,1f,.25f,.016f,.0021f+.001f);
   f.Gitter(LEDER,4,1,(u,w)=>ff(.5f+(w*2f-1f)*.008f/wm,Lerp(.28f,.60f,u)),false,false,false,V.forward);
   f.Gitter(LEDER,3,1,(u,w)=>fq(.5f+(w*2f-1f)*.008f/wm,Lerp(.60f,.80f,u)),false,false,false,V.forward);
   V sp=ff(.5f,.45f);
   f.Torus(METALL,sp,Aussen(sp),.0105f,.0016f,8,4);
   Tasche(LEDER,.30f,.72f,.20f,.58f,.45f,.014f,.0021f,0,.5f,LEDER,1,OPT_RUECKEN);
   Lasche(LEDER,Lerp(.30f,.72f,.5f),.22f,.016f,.0021f);
   Schlaufe(LEDER,.88f,.12f,.70f,.014f,.008f,.0021f,true);
  }
 }

 // ---------------------------------------------------------------- Pruefung
 static void Muss(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Werkschurz: "+was);
 }
 static string F3(float x){return x.ToString("F3",CultureInfo.InvariantCulture);}

 static Material PruefStoff(string name,Color farbe){
  Shader sh=Shader.Find("Standard");
  if(sh==null)sh=Shader.Find("Unlit/Color");
  if(sh==null)sh=Shader.Find("Sprites/Default");
  if(sh==null)return null;
  var m=new Material(sh);m.name=name;
  if(m.HasProperty("_Color"))m.color=farbe;
  return m;
 }

 // Vorderansicht 60 x 60 Zellen zu 1 cm (x -.3..+.3, y 0..-.6); jede Zelle merkt sich die belegten Stoffslots.
 static int[] Raster(Werkschurz w){
  var z=new int[3600];
  foreach(Netz nz in w.netze){
   V[] vs=nz.mesh.vertices;
   for(int sm=0;sm<nz.mesh.subMeshCount;sm++){
    int[] ix=nz.mesh.GetTriangles(sm);
    int bit=1<<nz.slotVon[sm];
    for(int k=0;k<ix.Length;k+=3){
     V a=vs[ix[k]],b=vs[ix[k+1]],c=vs[ix[k+2]];
     if(a.z+b.z+c.z<=0f)continue;
     for(int i=0;i<=10;i++)for(int j=0;j<=10-i;j++){
      V q=a+(b-a)*(i/10f)+(c-a)*(j/10f);
      int cx=Clamp(FloorToInt((q.x+.3f)/.01f),0,59),cy=Clamp(FloorToInt(-q.y/.01f),0,59);
      z[cy*60+cx]|=bit;
     }
    }
   }
  }
  return z;
 }

 static void Saum(Werkschurz w,out float breite,out float tiefe){
  breite=0f;tiefe=0f;
  foreach(Netz nz in w.netze)foreach(V p in nz.mesh.vertices){
   if(p.y<-(w.Laenge-w.hebung)+5e-5f)breite=Max(breite,Abs(p.x));
   if(p.y<-w.Laenge+5e-5f)tiefe=Max(tiefe,p.z);
  }
 }

 // Maximale Abweichung der Netze von der Ruhelage; dz darf nie negativ werden, x/y bleiben unveraendert.
 static float Abweichung(Werkschurz w,string key){
  float mx=0f;
  foreach(Netz nz in w.netze){
   V[] vs=nz.mesh.vertices;
   for(int i=0;i<vs.Length;i++){
    V d=vs[i]-nz.ruhe[i];
    Muss(Endlich(vs[i].x)&&Endlich(vs[i].y)&&Endlich(vs[i].z),key+": ungueltiger Eckpunkt nach Tick");
    Muss(Abs(d.x)<1e-6f&&Abs(d.y)<1e-6f&&d.z>=-1e-6f,key+": Bewegung nicht rein nach aussen");
    mx=Max(mx,d.z);
   }
  }
  return mx;
 }

 // Reproduzierbare Pruefung ohne Szene und Dateien (nur Unity-Laufzeit fuer Mesh/GameObject noetig).
 // Wirft InvalidOperationException mit der verletzten Regel, sonst knappe Zusammenfassung.
 public static string Pruefen(){
  int lebend0=Lebend;
  var eltern=new GameObject("Werkschurz-Pruefung");
  var leer=new GameObject("Werkschurz-Nullskala");
  leer.transform.localScale=V.zero;
  Material stoff=PruefStoff("Pruefstoff",new Color(.5f,.5f,.5f)),metall=PruefStoff("Pruefmetall",new Color(.4f,.4f,.42f));
  var ws=new Werkschurz[SCHLUESSEL.Length];
  string bericht;
  try{
   Muss(stoff!=null&&metall!=null,"kein Shader fuer Pruefmaterial");
   Color stoff0=stoff.color,metall0=metall.color;Shader sh0=stoff.shader;
   int n=SCHLUESSEL.Length;
   Muss(n==16&&LAENGE.Length==n&&SCHWUNG.Length==n&&AMP.Length==n&&FARBE.Length==n&&BORTEN.Length==n&&MERKMAL.Length==n,"sechzehn Berufe mit vollstaendigen Tabellen erwartet");
   for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
    Muss(SCHLUESSEL[i]!=SCHLUESSEL[j],"doppelter Schluessel "+SCHLUESSEL[i]);
    Muss(MERKMAL[i]!=MERKMAL[j],SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": gleiches Faecher-/Websaum-Merkmal");
    Color a=FARBE[i][0],b=FARBE[j][0];
    Muss(new V(a.r-b.r,a.g-b.g,a.b-b.b).magnitude>=.04f,SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": gleiche Stofffarbe");
    bool gleich=BORTEN[i].Length==BORTEN[j].Length;
    for(int k=0;gleich&&k<BORTEN[i].Length;k++)if(Abs(BORTEN[i][k]-BORTEN[j][k])>1e-6f)gleich=false;
    Muss(!gleich,SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": gleicher Websaum");
   }
   foreach(string key in new[]{"tischler","bau"})Muss(Abs(LAENGE[Array.IndexOf(SCHLUESSEL,key)]-.34f)<1e-6f,key+": Laenge 34 cm");
   Muss(Abs(LAENGE[Array.IndexOf(SCHLUESSEL,"schmied")]-.48f)<1e-6f,"schmied: Laenge 48 cm");
   foreach(string key in new[]{"mueller","baecker","feld"})Muss(Abs(LAENGE[Array.IndexOf(SCHLUESSEL,key)]-.56f)<1e-6f,key+": Laenge 56 cm");
   foreach(string key in new[]{"heiler","fischer"})Muss(Abs(LAENGE[Array.IndexOf(SCHLUESSEL,key)]-.39f)<1e-6f,key+": Laenge 39 cm");
   foreach(string key in new[]{"handel","schreiber","wache"})Muss(LAENGE[Array.IndexOf(SCHLUESSEL,key)]<=.2f,key+": nur kleine Tasche");
   foreach(float sf in SCHWUNG)Muss(sf>.2f&&sf<=1f,"Schwungfaktor ausserhalb");

   // Argumente
   bool fehlerOk=false;
   try{new Werkschurz(eltern.transform,"zauberer",stoff,metall,.19f,.13f,.05f).Dispose();}catch(ArgumentException){fehlerOk=true;}
   Muss(fehlerOk,"unbekannter Beruf muss ArgumentException werfen");
   fehlerOk=false;
   try{new Werkschurz(eltern.transform,null,stoff,metall,.19f,.13f,.05f).Dispose();}catch(ArgumentNullException){fehlerOk=true;}
   Muss(fehlerOk,"fehlender Beruf muss ArgumentNullException werfen");
   float[][] schlecht={new[]{float.NaN,.13f,.05f},new[]{.19f,float.PositiveInfinity,.05f},new[]{.19f,.13f,float.NegativeInfinity}};
   foreach(float[] sb in schlecht){
    fehlerOk=false;
    try{new Werkschurz(eltern.transform,"bau",stoff,metall,sb[0],sb[1],sb[2]).Dispose();}catch(ArgumentException){fehlerOk=true;}
    Muss(fehlerOk,"NaN/Unendlich in Mass muss ArgumentException werfen");
   }
   Muss(Lebend==lebend0,"fehlgeschlagener Aufbau darf nichts zurueckhalten");
   using(var ex=new Werkschurz(eltern.transform,"schmied",stoff,metall,100f,-5f,99f)){
    Muss(ex.Breite==MaxBreite&&ex.Tiefe==MinTiefe&&ex.Auslauf==MaxAuslauf,"Masse nicht begrenzt");
    Muss(ex.DreieckeAnzahl>0&&ex.DreieckeAnzahl<=MaxDreiecke&&Endlich(ex.Huelle.size.x),"Grenzmasse: Aufbau ungueltig");
   }
   using(var ex=new Werkschurz(eltern.transform,"mueller",stoff,metall,.0f,.0f,.0f)){
    Muss(ex.Breite==MinBreite&&ex.Tiefe==MinTiefe&&ex.Auslauf==0f&&ex.DreieckeAnzahl<=MaxDreiecke,"Untergrenzen");
   }

   var rast=new int[n][];
   int maxD=0;float minDiff=0;
   for(int i=0;i<n;i++){
    string key=SCHLUESSEL[i];
    ws[i]=new Werkschurz(eltern.transform,i%2==0?key:key.ToUpperInvariant()+" ",stoff,metall,.19f,.13f,.05f);
    var w=ws[i];
    Muss(w.Beruf==key,key+": Schluessel nicht zugeordnet");
    Muss(w.Wurzel.transform.parent==eltern.transform&&w.Wurzel.transform.localPosition==V.zero,key+": Anbindung");
    Muss(!w.Weltfremd,key+": gueltige Eltern als weltfremd erkannt");
    var rs=w.Wurzel.GetComponentsInChildren<Renderer>(true);
    Muss(rs.Length>=1&&rs.Length<=MaxRenderer&&rs.Length==w.RendererAnzahl,key+": Rendererzahl "+rs.Length);
    Muss(w.Wurzel.GetComponentsInChildren<Collider>(true).Length==0&&w.Wurzel.GetComponentsInChildren<Rigidbody>(true).Length==0,key+": Collider/Rigidbody");
    int slots=0;var pb=new MaterialPropertyBlock();
    foreach(Renderer r in rs){
     var mf=r.GetComponent<MeshFilter>();
     var ms=r.sharedMaterials;
     Muss(mf!=null&&mf.sharedMesh!=null&&mf.sharedMesh.subMeshCount==ms.Length,key+": Submeshes und Materialien passen nicht");
     for(int m=0;m<ms.Length;m++){
      Muss(ms[m]==stoff||ms[m]==metall,key+": fremdes Material nicht unveraendert durchgereicht");
      r.GetPropertyBlock(pb,m);
      Muss(Abs(pb.GetFloat(ID_STUECK)-1f)<1e-6f,key+": _Stueck=1 fehlt");
      Color c=pb.GetColor(ID_FARBE);
      Muss(Endlich(c.r)&&c.a>.99f&&c.r+c.g+c.b>.1f&&c.r<.95f&&c.g<.95f&&c.b<.95f,key+": Farbe nicht gedaempft");
     }
     slots+=ms.Length;
    }
    Muss(slots==w.MaterialSlots&&slots>=3&&slots<=MaxSlots,key+": Materialslots "+slots);
    Muss(stoff.color==stoff0&&metall.color==metall0&&stoff.shader==sh0,key+": fremdes Material veraendert");
    Muss((w.Stoffmaske&(1<<NAHT))!=0&&(w.Stoffmaske&(1<<METALL))!=0,key+": Naht oder Beschlag fehlt");
    Muss(((w.Stoffmaske&(1<<BORTE))!=0)==(w.Streifen>0),key+": Websaum-Zaehlung");
    Muss(w.Merkmal==MERKMAL[i],key+": Merkmal "+w.Merkmal+" statt "+MERKMAL[i]);

    int tris=0;V mn=new V(9f,9f,9f),mx=new V(-9f,-9f,-9f);bool mitte=false;
    float ox=w.Breite,oz=w.Tiefe;
    foreach(Netz nz in w.netze){
     V[] vs=nz.mesh.vertices;
     foreach(V p in vs){
      Muss(Endlich(p.x)&&Endlich(p.y)&&Endlich(p.z),key+": ungueltiger Eckpunkt");
      mn=V.Min(mn,p);mx=V.Max(mx,p);
      Muss((p.x/ox)*(p.x/ox)+(p.z/oz)*(p.z/oz)>=.997f,key+": Eckpunkt in der Kleidung (Taillen-Ellipse)");
      if(Abs(p.x)<1e-4f&&Abs(p.y)<1e-4f)mitte=true;
     }
     for(int sm=0;sm<nz.mesh.subMeshCount;sm++){
      int[] ix=nz.mesh.GetTriangles(sm);
      Muss(ix.Length>0,key+": leerer Submesh");
      for(int k=0;k<ix.Length;k+=3){
       Muss(V.Cross(vs[ix[k+1]]-vs[ix[k]],vs[ix[k+2]]-vs[ix[k]]).sqrMagnitude>1e-14f,key+": entartetes Dreieck");
       tris++;
      }
     }
    }
    Muss(tris==w.DreieckeAnzahl&&tris>=250&&tris<=MaxDreiecke,key+": Dreiecke "+tris);
    Muss(Abs(mn.y+w.Laenge)<1e-3f,key+": tiefster Punkt "+F3(mn.y)+" statt -"+F3(w.Laenge));
    Muss(Abs(mx.y)<1e-4f,key+": Oberkante nicht am Gurt, y="+F3(mx.y));
    if(Schuerze(i))Muss(mitte,key+": obere Mitte am Gurt fehlt");
    Muss(mn.z>=-(w.Tiefe+.03f)&&mx.z<=w.Tiefe+w.Auslauf+.06f&&mx.x<=w.Breite+w.Auslauf+.08f&&mn.x>=-(w.Breite+w.Auslauf+.08f),key+": Huelle "+F3(mn.z)+".."+F3(mx.z));
    Muss(Abs(w.Huelle.max.z-mx.z)<1e-4f&&Abs(w.Huelle.min.y-mn.y)<1e-4f,key+": Huelle stimmt nicht");
    maxD=Max(maxD,tris);
    rast[i]=Raster(w);

    // Bewegung: Ruhe, Last, Muellwerte, Abklingen
    int u0=w.Formupdates;
    w.Tick(.016f,0f,0f);
    Muss(w.Formupdates==u0&&w.Schwung==0f,key+": Ruhe bewegt sich");
    float ms2=0f;
    for(int k=0;k<600;k++){w.Tick(1f/60f,.7f,1f);ms2=Max(ms2,w.Schwung);}
    Muss(ms2>.003f&&ms2<=MaxSchwung*SCHWUNG[i]+1e-4f,key+": Schwung "+F3(ms2));
    Muss(w.Formupdates>u0&&w.Formupdates-u0<=600,key+": Formupdates "+(w.Formupdates-u0));
    float dz=Abweichung(w,key);
    Muss(dz<=MaxSchwung*1.3f+1e-4f,key+": Auslenkung "+F3(dz));
    Muss(w.Wurzel.transform.localRotation==Quaternion.identity,key+": Wurzel bewegt sich bei gueltigen Eltern");
    int u1=w.Formupdates;
    for(int k=0;k<300;k++)w.Tick(1f/60f,0f,0f);
    Muss(w.Schwung==0f&&Abweichung(w,key)<1e-6f,key+": Schuerze kommt nicht zur Ruhe");
    Muss(w.Formupdates-u1<=60,key+": zu viele Formupdates beim Abklingen");
    w.Tick(float.NaN,float.NaN,float.PositiveInfinity);
    w.Tick(-5f,7f,float.NaN);
    w.Tick(100f,1f,1f);
    Muss(Endlich(w.Schwung)&&w.Schwung<=MaxSchwung,key+": Tick mit Muellwerten");
    Abweichung(w,key);
    for(int k=0;k<300;k++)w.Tick(1f/60f,0f,0f);
   }

   // C48.01: Werkzeugfaecher und Websaeume je Beruf sichtbar verschieden (Slot-Raster der Vorderansicht)
   minDiff=int.MaxValue;
   for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
    int diff=0;
    for(int k=0;k<3600;k++)if(rast[i][k]!=rast[j][k])diff++;
    Muss(diff>=60,SCHLUESSEL[i]+"/"+SCHLUESSEL[j]+": Vorderansicht zu aehnlich ("+diff+" Zellen)");
    minDiff=Min(minDiff,diff);
   }

   // C48.02: Saumkante folgt Grundweite und Auslauf
   foreach(string key in new[]{"mueller","schmied","tischler"}){
    int ix=Array.IndexOf(SCHLUESSEL,key);
    float sb0,sz0,sb1,sz1;
    using(var enge=new Werkschurz(eltern.transform,key,stoff,metall,.15f,.11f,.02f))
    using(var weit=new Werkschurz(eltern.transform,key,stoff,metall,.24f,.15f,.12f)){
     Muss(weit.SaumBreite>enge.SaumBreite+.05f&&weit.SaumTiefe>enge.SaumTiefe+.08f,key+": Saum waechst nicht mit Weite/Auslauf");
     Muss(enge.Falten>=3&&weit.Falten>=enge.Falten&&weit.Falten<=6,key+": Faltenzahl passt sich der Weite nicht an");
     Saum(enge,out sb0,out sz0);Saum(weit,out sb1,out sz1);
     Muss(sb0>=enge.SaumBreite-.002f&&sb0<=enge.SaumBreite+Dicke+AMP[ix]+.004f,key+": gemessene Saumbreite eng "+F3(sb0));
     Muss(sb1>=weit.SaumBreite-.002f&&sb1<=weit.SaumBreite+Dicke+AMP[ix]+.004f,key+": gemessene Saumbreite weit "+F3(sb1));
     Muss(sz0>=enge.SaumTiefe+Dicke-.001f&&sz0<=enge.SaumTiefe+Dicke+AMP[ix]+.002f,key+": gemessene Saumtiefe eng "+F3(sz0));
     Muss(sz1>=weit.SaumTiefe+Dicke-.001f&&sz1<=weit.SaumTiefe+Dicke+AMP[ix]+.002f,key+": gemessene Saumtiefe weit "+F3(sz1));
     Muss(sb1>sb0+.04f&&sz1>sz0+.08f,key+": Stoffkante passt sich nicht an");
    }
   }

   // Weltfremde Eltern: nur neutrale Neigung, kein Meshumbau, nie nach innen
   foreach(Transform fremd in new[]{(Transform)null,leer.transform}){
    var w=new Werkschurz(fremd,"mueller",stoff,metall,.19f,.13f,.05f);
    try{
     Muss(w.Weltfremd,"weltfremde Eltern nicht erkannt");
     for(int k=0;k<200;k++)w.Tick(1f/60f,1f,1f);
     Muss(w.Formupdates==0&&Abweichung(w,"weltfremd")==0f,"weltfremde Eltern: Meshumbau");
     Quaternion rot=w.Wurzel.transform.localRotation;
     float ang=Quaternion.Angle(rot,Quaternion.identity);
     Muss(ang>.05f&&ang<=5f,"weltfremde Eltern: Neigung "+F3(ang));
     Muss((rot*new V(0f,-w.Laenge,0f)).z>0f,"weltfremde Eltern: Neigung nach innen");
    }finally{w.Dispose();}
   }

   // Ressourcen: Dispose gibt alles frei, wiederholbar; fremde Materialien bleiben
   Muss(Lebend>lebend0,"keine eigenen Ressourcen gezaehlt");
   foreach(Werkschurz w in ws){w.Dispose();w.Dispose();w.Tick(.016f,1f,1f);Muss(w.Entsorgt&&w.Wurzel==null,w.Beruf+": nicht entsorgt");}
   Muss(Lebend==lebend0,"Ressourcenleck: "+(Lebend-lebend0)+" Objekte");
   Muss(stoff!=null&&metall!=null&&stoff.color==stoff0,"fremde Materialien nach Dispose zerstoert");
   for(int r=0;r<3;r++)foreach(string key in SCHLUESSEL){new Werkschurz(null,key,stoff,metall,.19f,.13f,.05f).Dispose();}
   Muss(Lebend==lebend0,"Ressourcenleck nach Wiederholung: "+(Lebend-lebend0));
   foreach(string key in SCHLUESSEL){
    using(var ers=new Werkschurz(eltern.transform,key,null,null,.19f,.13f,.05f)){
     foreach(Renderer rr in ers.Wurzel.GetComponentsInChildren<Renderer>(true))foreach(Material mm in rr.sharedMaterials)Muss(mm!=null,key+": Ersatzmaterial fehlt");
    }
   }
   Muss(Lebend==lebend0,"Ressourcenleck mit Ersatzmaterial: "+(Lebend-lebend0));

   bericht="Werkschurz ok: "+n+" Berufe, Dreiecke max "+maxD+"/"+MaxDreiecke+", Laengen "+F3(LAENGE[6])+".."+F3(LAENGE[0])
    +" m (Schuerzen), kleinste Slot-Differenz der Vorderansicht "+minDiff+" Zellen, Saum folgt Weite und Auslauf";
  }
  finally{
   foreach(Werkschurz w in ws)if(w!=null)w.Dispose();
   if(stoff!=null)UnityEngine.Object.DestroyImmediate(stoff);
   if(metall!=null)UnityEngine.Object.DestroyImmediate(metall);
   if(Application.isPlaying){UnityEngine.Object.Destroy(eltern);UnityEngine.Object.Destroy(leer);}
   else{UnityEngine.Object.DestroyImmediate(eltern);UnityEngine.Object.DestroyImmediate(leer);}
  }
  return bericht;
 }
}
}
