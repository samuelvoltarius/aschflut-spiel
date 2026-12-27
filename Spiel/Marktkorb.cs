using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Marktauslage fuer eine Netzmarkthuette (nur Sicht). Sechs Waren, je ein Warenplatz von .45 m auf dem Tisch; Reihenfolge
// Holz, Stein, Korn, Erz, Trank, Fell von -X nach +X. Der Eltern-Transform liegt lokal mittig auf der Tischoberflaeche
// (+Y oben, X Tischbreite, Kunde auf -Z); alles bleibt innerhalb 2,7 m x .56 m und .56 m Hoehe. Je Ware gibt es einen Behaelter
// (Holzrost, Steinkiste, Weidenkorb, Erzschale, Flaschenkiste, Fellbrett), der auch ohne Ware steht, und 1..6 Einheiten Inhalt
// (Stufe = ausstehende Angebote 0..6): Scheitbuendel mit Schnur, Bruchstein, Korn im Korb, Erznuggets, Flaschen mit Wachssiegel,
// gefaltete Felle. Basis ist das Material Jagdmetall mit _Stueck=1; dann zaehlt je Renderer nur _Color/_Metallic/_Glossiness aus
// dem MaterialPropertyBlock, deshalb ein Renderer je Farbe (14 Renderer, ein Mesh je Renderer). Eigene Meshes ohne Collider,
// Inhalt wird nur bei geaenderter Stufe der betroffenen Ware neu gebaut. Dispose gibt Meshes und Wurzel frei, nie Basis/parent.
// Spielannahme: 0..6 Angebote sind eine Anzeigestufe, keine Bilanz; Werte ausserhalb werden geklemmt.
public sealed class Marktkorb : IDisposable {
 public const int MaxStufe=6, MaxRenderer=14, MaxDreiecke=14400;
 public const float Breite=2.7f, Tiefe=.56f, Hoehe=.56f;
 const int Waren=6;
 const float Platz=.45f;
 static readonly int[] Start={0,3,5,7,9,12,14};   // erster Renderer je Ware = Behaelter, Rest = Inhalt
 static readonly string[] Name={"Holz","Stein","Korn","Erz","Trank","Fell"};
 static readonly string[] Teilname={"Holzrost","Scheite","Schnur","Steinkiste","Bruchstein","Weidenkorb","Korn","Erzschale",
  "Erznuggets","Flaschenkiste","Flaschen","Wachssiegel","Fellbrett","Felle"};
 static readonly Color[] Farbe={
  new Color(.27f,.20f,.13f), new Color(.43f,.30f,.17f), new Color(.62f,.22f,.14f),
  new Color(.24f,.19f,.14f), new Color(.47f,.47f,.44f),
  new Color(.52f,.40f,.22f), new Color(.82f,.64f,.22f),
  new Color(.15f,.14f,.14f), new Color(.58f,.40f,.27f),
  new Color(.30f,.22f,.14f), new Color(.17f,.40f,.32f), new Color(.66f,.13f,.10f),
  new Color(.28f,.23f,.19f), new Color(.56f,.37f,.24f) };
 static readonly float[] Metall={ 0f,0f,0f, 0f,0f, 0f,0f, .35f,.85f, 0f,0f,0f, 0f,0f };
 static readonly float[] Glanz={ .15f,.18f,.12f, .12f,.10f, .10f,.30f, .40f,.55f, .15f,.85f,.40f, .12f,.08f };
 static readonly int[] KastenEcke={0,2,6,4, 1,5,7,3, 0,4,5,1, 2,3,7,6, 0,1,3,2, 4,6,7,5};
 static readonly int[] KastenTri=KastenDreiecke();
 static readonly Vector3[] IkoEcke=IkoEcken();
 static readonly int[] IkoFlaeche={0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
  3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1};
 static readonly float[] FlaschePr={ 0f,0f, .034f,0f, .046f,.018f, .055f,.055f, .056f,.085f, .047f,.12f, .03f,.155f, .0195f,.18f,
  .018f,.2f, .022f,.212f, .0235f,.222f, 0f,.222f };
 static readonly float[] WachsPr={ .027f,.19f, .029f,.205f, .031f,.225f, .028f,.245f, .016f,.255f, 0f,.257f };

 static int lebendMesh;
 public static int LebendeMeshes{ get{ return lebendMesh; } }

 struct Teil { public Bounds b; public int stuetze; public float y; }   // stuetze -1 = Tisch (y 0), sonst Teil der Ware, auf dem es bei Hoehe y ruht

 readonly Netz[] netz=new Netz[MaxRenderer];
 readonly Mesh[] mesh=new Mesh[MaxRenderer];
 readonly MeshRenderer[] rend=new MeshRenderer[MaxRenderer];
 readonly int[] stufe=new int[Waren], fest=new int[Waren];
 readonly List<Teil>[] teile=new List<Teil>[Waren];
 readonly List<Vector3> profil=new List<Vector3>();
 Transform wurzel; bool entsorgt; int neubauten;

 public Marktkorb(Transform parent,Material basis){
  if(parent==null) throw new ArgumentNullException("parent");
  if(basis==null) throw new ArgumentNullException("basis");
  try{ Aufbau(parent,basis); } catch{ Dispose(); throw; }
 }

 // ---------- oeffentliche Abfragen ----------
 public Transform Wurzel{ get{ return wurzel; } }
 public int Neubauten{ get{ return neubauten; } }                // Zahl der Warenneubauten seit Start
 public int RendererAnzahl{ get{ return wurzel==null?0:wurzel.GetComponentsInChildren<MeshRenderer>(true).Length; } }
 public int Dreiecke{ get{ int s=0; for(int i=0;i<MaxRenderer;i++) if(netz[i]!=null) s+=netz[i].Dreiecke; return s; } }
 public int Stufe(int ware){ return ware<0||ware>=Waren?0:stufe[ware]; }
 public bool Sichtbar{ get{ return wurzel!=null&&wurzel.gameObject.activeSelf; } set{ if(wurzel!=null) wurzel.gameObject.SetActive(value); } }

 // Ausstehende Angebote je Warenart (0..6, sonst geklemmt). Unveraenderte Waren kosten nur einen Vergleich.
 public void Bestand(int holz,int stein,int korn,int erz,int trank,int fell){
  if(entsorgt) return;
  Setze(0,holz); Setze(1,stein); Setze(2,korn); Setze(3,erz); Setze(4,trank); Setze(5,fell);
 }

 public void Dispose(){
  if(entsorgt) return;
  entsorgt=true;foreach(var d in flaschen)if(d)Daten.Entferne(d.gameObject);flaschen.Clear();
  for(int i=0;i<MaxRenderer;i++) if(mesh[i]!=null){ Daten.Entferne(mesh[i]); mesh[i]=null; lebendMesh--; }
  if(wurzel!=null){ Daten.Entferne(wurzel.gameObject); wurzel=null; }
  Array.Clear(rend,0,rend.Length);
 }

 // ---------- Aufbau ----------
 void Aufbau(Transform parent,Material basis){
  GameObject go=new GameObject("Marktkorb"); wurzel=go.transform;
  wurzel.SetParent(parent,false); go.layer=parent.gameObject.layer;
  for(int i=0;i<MaxRenderer;i++){
   netz[i]=new Netz();
   Mesh m=new Mesh(); m.name="Marktkorb "+Teilname[i]; m.MarkDynamic(); mesh[i]=m; lebendMesh++;
   GameObject kind=new GameObject(Teilname[i]); kind.transform.SetParent(wurzel,false); kind.layer=go.layer;
   kind.AddComponent<MeshFilter>().sharedMesh=m;
   MeshRenderer r=kind.AddComponent<MeshRenderer>(); r.sharedMaterial=basis;
   r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   MaterialPropertyBlock pb=new MaterialPropertyBlock();
   pb.SetFloat("_Marktware",(float)i+1);pb.SetColor("_Color",Farbe[i]); pb.SetFloat("_Metallic",Metall[i]); pb.SetFloat("_Glossiness",Glanz[i]);
   r.SetPropertyBlock(pb); r.enabled=false; rend[i]=r;
  }
  for(int w=0;w<Waren;w++){ teile[w]=new List<Teil>(); Behaelter(w); fest[w]=teile[w].Count; Absetzen(Start[w]); }
 }
 void Absetzen(int i){
  Netz n=netz[i]; Mesh m=mesh[i]; m.Clear();
  bool da=n.tri.Count>0;
  if(da){ m.SetVertices(n.pos); m.SetNormals(n.nor); m.SetTriangles(n.tri,0,true); }
  rend[i].enabled=da;
 }
 void Setze(int w,int angebote){
  int n=angebote<0?0:(angebote>MaxStufe?MaxStufe:angebote);
  if(n==stufe[w]) return;
  stufe[w]=n; Bau(w);
 }
 void Bau(int w){
  neubauten++;
  for(int i=Start[w]+1;i<Start[w+1];i++) netz[i].Leer();
  teile[w].RemoveRange(fest[w],teile[w].Count-fest[w]);
  int n=stufe[w];if(w==4&&n==0){foreach(var d in flaschen)if(d)Daten.Entferne(d.gameObject);flaschen.Clear();}
  if(n>0){
   switch(w){
    case 0: Scheite(n); break;
    case 1: Steine(n); break;
    case 2: Korn(n); break;
    case 3: Nuggets(n); break;
    case 4: Flaschen(n); break;
    default: Felle(n); break;
   }
  }
  for(int i=Start[w]+1;i<Start[w+1];i++) Absetzen(i);
 }
 int Reg(int w,Bounds b,int stuetze,float y){ teile[w].Add(new Teil{ b=b, stuetze=stuetze, y=y }); return teile[w].Count-1; }
 static float Mitte(int w){ return -1.125f+Platz*w; }

 // ---------- Behaelter (stehen auch ohne Ware) ----------
 void Behaelter(int w){
  float cx=Mitte(w); Netz m=netz[Start[w]];
  switch(w){
   case 0:   // Holzrost mit zwei Seitenleisten; die Scheite liegen quer dazwischen
    Reg(w,Kasten(m,new Vector3(cx,.015f,0f),new Vector3(.2f,.015f,.25f),0f),-1,0f);
    for(int s=-1;s<=1;s+=2) Reg(w,Kasten(m,new Vector3(cx+s*.19f,.05f,0f),new Vector3(.012f,.05f,.25f),0f),-1,0f);
    break;
   case 1:   // flache Steinkiste
    Wanne(w,m,cx,.04f);
    break;
   case 2: Korb(); break;
   case 3: Schale(); break;
   case 4:   // Flaschenkiste
    Wanne(w,m,cx,.045f);
    break;
   default:  // Fellbrett mit Anschlagleiste hinten
    Reg(w,Kasten(m,new Vector3(cx,.01f,0f),new Vector3(.215f,.01f,.25f),0f),-1,0f);
    Reg(w,Kasten(m,new Vector3(cx,.035f,.24f),new Vector3(.215f,.035f,.01f),0f),-1,0f);
    break;
  }
 }
 // Boden .03 hoch (Index 0 des Teils) und vier Waende der halben Hoehe wh.
 void Wanne(int w,Netz m,float cx,float wh){
  Reg(w,Kasten(m,new Vector3(cx,.015f,0f),new Vector3(.2f,.015f,.25f),0f),-1,0f);
  for(int s=-1;s<=1;s+=2){
   Reg(w,Kasten(m,new Vector3(cx+s*.19f,wh,0f),new Vector3(.01f,wh,.25f),0f),-1,0f);
   Reg(w,Kasten(m,new Vector3(cx,wh,s*.24f),new Vector3(.18f,wh,.01f),0f),-1,0f);
  }
 }
 static float KorbRadius(float y){ return .125f+.065f*Mathf.Sqrt(Mathf.Max(0f,y)/.22f); }
 // Weidenkorb: Flechtmuster als wechselnder Radius (Schachbrett), Rand, Innenwand, Boden.
 void Korb(){
  List<Vector3> p=profil; p.Clear();
  p.Add(new Vector3(0f,0f,0f));
  for(int j=0;j<=11;j++){ float y=.22f*j/11f; p.Add(new Vector3(KorbRadius(y),y,.007f)); }
  p.Add(new Vector3(KorbRadius(.22f)-.015f,.22f,0f));
  for(int j=10;j>=0;j--){ float y=.03f+.19f*j/11f; p.Add(new Vector3(KorbRadius(y)-.015f,y,0f)); }
  p.Add(new Vector3(0f,.03f,0f));
  Reg(2,Dreh(netz[5],Mitte(2),0f,0f,p,20),-1,0f);
 }
 void Schale(){
  List<Vector3> p=profil; p.Clear();
  float[] pt={ 0f,0f, .08f,0f, .12f,.018f, .155f,.048f, .175f,.08f, .162f,.08f, .14f,.05f, .11f,.034f, .07f,.03f, 0f,.03f };
  for(int i=0;i<pt.Length;i+=2) p.Add(new Vector3(pt[i],pt[i+1],0f));
  Reg(3,Dreh(netz[7],Mitte(3),0f,0f,p,20),-1,0f);
 }

 // ---------- Holz: kleine Scheitbuendel mit Schnur ----------
 // 0..2 unten (Mitte, links, rechts), 3..4 in den Fugen darueber, 5 ganz oben; jedes Buendel ruht auf Boden bzw. zwei Buendeln.
 void Scheite(int n){
  const int w=0; float cx=Mitte(0);
  int[] idx=new int[6];
  for(int k=0;k<n;k++){
   float z; float y0; int st; float sy;
   if(k<3){ z=k==0?0f:(k==1?-.13f:.13f); y0=.03f; st=0; sy=.03f; }
   else if(k<5){
    int a=0, b=k==3?1:2; z=k==3?-.065f:.065f;
    sy=Mathf.Min(teile[w][idx[a]].b.max.y,teile[w][idx[b]].b.max.y); y0=sy-.02f; st=idx[a];
   }
   else { z=0f; sy=Mathf.Min(teile[w][idx[3]].b.max.y,teile[w][idx[4]].b.max.y); y0=sy-.02f; st=idx[3]; }
   Bounds bb=Buendel(netz[1],netz[2],cx,z,y0,Ha(k,w,2,5151u));
   idx[k]=Reg(w,bb,st,sy);
  }
 }
 Bounds Buendel(Netz holz,Netz schnur,float cx,float z,float y0,uint seed){
  const float r=.032f, dz=.033f;
  int von=holz.pos.Count;
  for(int j=0;j<3;j++){
   float lz=z+(j==0?-dz:(j==1?dz:0f)), ly=y0+r+(j==2?.0575f:0f);
   float len=.155f+.012f*F(Ha(j,1,0,seed)), vx=(F(Ha(j,2,0,seed))-.5f)*.012f;
   Prisma(holz,new Vector3(cx+vx-len,ly,lz),new Vector3(cx+vx+len,ly,lz),r*.97f,r,6,F(Ha(j,3,0,seed))*6.28f);
  }
  Bounds bb=holz.Grenzen(von);
  float hh=bb.max.y-y0;
  for(int s=-1;s<=1;s+=2){
   float x=cx+s*.075f;
   Kasten(schnur,new Vector3(x,y0,z),new Vector3(.011f,.004f,.069f),0f);
   Kasten(schnur,new Vector3(x,y0+hh,z),new Vector3(.011f,.004f,.069f),0f);
   Kasten(schnur,new Vector3(x,y0+hh*.5f,z-.065f),new Vector3(.011f,hh*.5f,.004f),0f);
   Kasten(schnur,new Vector3(x,y0+hh*.5f,z+.065f),new Vector3(.011f,hh*.5f,.004f),0f);
  }
  return bb;
 }

 // ---------- Stein: unregelmaessiger Bruchstein in der Kiste ----------
 // 0..3 am Boden, 4 und 5 liegen in den Fugen darueber.
 void Steine(int n){
  const int w=1; float cx=Mitte(1);
  int[] idx=new int[6];
  for(int k=0;k<n;k++){
   uint seed=Ha(k,w,1,4711u);
   float x,z,y0,sy; int st; Vector3 h;
   float yaw=(F(Ha(4,k,0,seed))-.5f)*24f;
   if(k<4){
    x=(k==0||k==2)?.09f:-.09f; z=(k==0||k==3)?.12f:-.12f; st=0; sy=.03f; y0=.03f;
    h=new Vector3(.058f+.006f*F(Ha(1,k,0,seed)),.05f+.012f*F(Ha(2,k,0,seed)),.062f+.006f*F(Ha(3,k,0,seed)));
   }
   else {
    int a=k==4?0:1, b=k==4?3:2; x=0f; z=k==4?.12f:-.12f;
    sy=Mathf.Min(teile[w][idx[a]].b.max.y,teile[w][idx[b]].b.max.y); y0=sy-.015f; st=idx[a];
    h=new Vector3(.05f,.04f,.05f);
   }
   idx[k]=Reg(w,Brocken(netz[4],cx+x,z,y0,h,yaw,seed),st,sy);
  }
 }

 // ---------- Korn: Koernerhaufen im Weidenkorb ----------
 // Die Koernerflaeche folgt der Korbinnenwand und steigt mit der Stufe; ab Stufe 6 ist der Korb bis zum Rand gehaeuft.
 void Korn(int n){
  List<Vector3> p=profil; p.Clear();
  float fill=.04f+.03f*n, peak=fill+.03f+.004f*n;
  for(int j=0;j<=3;j++){ float y=.03f+(fill-.03f)*j/3f; p.Add(new Vector3(KorbRadius(y)-.02f,y,0f)); }
  for(int s=1;s<=5;s++){
   float f=s/5f, y=fill+(peak-fill)*(1f-(1f-f)*(1f-f));
   p.Add(new Vector3((KorbRadius(fill)-.02f)*(1f-f),y,s<5?.004f:0f));
  }
  Reg(2,Dreh(netz[6],Mitte(2),0f,0f,p,20),0,.03f);
 }

 // ---------- Erz: metallische Nuggets in der Schale ----------
 // Je Stufe zwei Nuggets: 6 im Ring auf dem Schalenboden, 4 daruber, 2 oben; Obere ruhen auf Nuggets darunter.
 void Nuggets(int n){
  const int w=3; float cx=Mitte(3);
  int[] ring={0,3,1,4,2,5}, stuetzRing={2,4,3,5};   // Ringwinkel 60/120/240/300 Grad liegen an den Plaetzen 2/4/3/5
  int[] idx=new int[12];
  for(int k=0;k<n*2;k++){
   uint seed=Ha(k,w,3,9091u);
   float s=.036f+.008f*F(Ha(1,k,0,seed)), x,z,y,sy; int st;
   if(k<6){ float an=ring[k]*1.0471976f; x=Mathf.Cos(an)*.07f; z=Mathf.Sin(an)*.07f; y=.03f; sy=.03f; st=0; }
   else if(k<10){
    int m=k-6; float an=(45f+90f*m)*Mathf.Deg2Rad; x=Mathf.Cos(an)*.035f; z=Mathf.Sin(an)*.035f;
    st=idx[stuetzRing[m]]; sy=teile[w][st].b.max.y; y=sy-.02f;
   }
   else {
    int m=k-10; x=m==0?-.02f:.02f; z=0f; st=idx[6+m]; sy=teile[w][st].b.max.y; y=sy-.02f;
   }
   idx[k]=Reg(w,Nugget(netz[8],new Vector3(cx+x,0f,z),s,seed,y),st,sy);
  }
 }

 // ---------- Trank: bauchige Flaschen mit Wachssiegel in der Kiste ----------
 readonly List<Ding> flaschen=new List<Ding>();
 void Flaschen(int n){
  bool eigen=Dinge.Da("rubintrank");rend[10].forceRenderingOff=rend[11].forceRenderingOff=eigen;
  foreach(var d in flaschen)if(d)Daten.Entferne(d.gameObject);flaschen.Clear();
  const int w=4; float cx=Mitte(4);
  float[] fx={-.085f,.085f,-.085f,.085f,.085f,-.085f}, fz={0f,0f,-.15f,.15f,-.15f,.15f};
  List<Vector3> p=profil;
  for(int k=0;k<n;k++){
   p.Clear(); for(int i=0;i<FlaschePr.Length;i+=2) p.Add(new Vector3(FlaschePr[i],FlaschePr[i+1],0f));
   int fl=Reg(w,Dreh(netz[10],cx+fx[k],fz[k],.03f,p,14),0,.03f);
   p.Clear(); for(int i=0;i<WachsPr.Length;i+=2) p.Add(new Vector3(WachsPr[i],WachsPr[i+1],0f));
   Reg(w,Dreh(netz[11],cx+fx[k],fz[k],.03f,p,14),fl,.03f+.19f);
   if(eigen){var d=Dinge.Setze("rubintrank",wurzel.parent,wurzel.gameObject.layer);d.transform.localPosition=new Vector3(cx+fx[k],.03f,fz[k]);d.transform.localRotation=Quaternion.Euler(0,k*67+11,0);flaschen.Add(d);}
  }
 }

 // ---------- Fell: gefaltete Felle in zwei Stapeln auf dem Brett ----------
 // Fell k liegt in Stapel k%2 auf Lage k/2; die Faltrolle zeigt zur Aussenseite des Stapels.
 void Felle(int n){
  const int w=5; float cx=Mitte(5);
  int[] idx=new int[6];
  for(int k=0;k<n;k++){
   uint seed=Ha(k,w,5,2718u);
   int s=k%2; float sy,y0; int st;
   if(k<2){ sy=.02f; y0=.02f; st=0; }
   else { st=idx[k-2]; sy=teile[w][st].b.max.y; y0=sy-.005f; }
   float x=cx+(s==0?-.10f:.10f)+(F(Ha(1,k,0,seed))-.5f)*.012f, z=(F(Ha(2,k,0,seed))-.5f)*.012f;
   float yaw=(F(Ha(3,k,0,seed))-.5f)*10f;
   idx[k]=Reg(w,Fell(netz[13],x,z,y0,yaw,s==0?-1f:1f),st,sy);
  }
 }
 // Gestauchtes Rechteck (Boden, leicht ausgestellte Mitte, abgeschraegte Oberseite) plus Faltrolle an der Seitenkante.
 static Bounds Fell(Netz m,float cx,float cz,float y0,float yaw,float seite){
  int von=m.pos.Count; Quaternion q=Quaternion.Euler(0f,yaw,0f); Vector3 o=new Vector3(cx,y0,cz);
  float[] hy={0f,.03f,.045f}, hx={.07f,.074f,.058f}, hz={.14f,.144f,.128f};
  var v=new Vector3[12];
  for(int r=0;r<3;r++){
   v[r*4]=o+q*new Vector3(-hx[r],hy[r],-hz[r]); v[r*4+1]=o+q*new Vector3(hx[r],hy[r],-hz[r]);
   v[r*4+2]=o+q*new Vector3(hx[r],hy[r],hz[r]); v[r*4+3]=o+q*new Vector3(-hx[r],hy[r],hz[r]);
  }
  var f=new int[60]; int t=0;
  f[t++]=0; f[t++]=1; f[t++]=2; f[t++]=0; f[t++]=2; f[t++]=3;
  f[t++]=8; f[t++]=9; f[t++]=10; f[t++]=8; f[t++]=10; f[t++]=11;
  for(int r=0;r<2;r++) for(int c=0;c<4;c++){
   int c2=(c+1)%4, a=r*4+c, b=r*4+c2, d=(r+1)*4+c2, e=(r+1)*4+c;
   f[t++]=a; f[t++]=b; f[t++]=d; f[t++]=a; f[t++]=d; f[t++]=e;
  }
  Huelle(m,v,f);
  Prisma(m,o+q*new Vector3(seite*.07f,.0225f,-.125f),o+q*new Vector3(seite*.07f,.0225f,.125f),.0225f,.0225f,6,0f);
  return m.Grenzen(von);
 }

 // ---------- Netzpuffer und Grundformen ----------
 sealed class Netz {
  public readonly List<Vector3> pos=new List<Vector3>(), nor=new List<Vector3>();
  public readonly List<int> tri=new List<int>();
  public int Dreiecke{ get{ return tri.Count/3; } }
  public void Leer(){ pos.Clear(); nor.Clear(); tri.Clear(); }
  // Ebenes Dreieck mit eigener Normale; Vorderseite zeigt vom Mittelpunkt der konvexen Form weg (Unity: Cross(b-a,c-a)).
  public void Flach(Vector3 a,Vector3 b,Vector3 c,Vector3 mitte){
   Vector3 n=Vector3.Cross(b-a,c-a); if(n.sqrMagnitude<1e-10f) return;
   if(Vector3.Dot(n,(a+b+c)/3f-mitte)<0f){ Vector3 t=b; b=c; c=t; n=-n; }
   n.Normalize(); int i=pos.Count;
   pos.Add(a); pos.Add(b); pos.Add(c); nor.Add(n); nor.Add(n); nor.Add(n);
   tri.Add(i); tri.Add(i+1); tri.Add(i+2);
  }
  public int Glatt(Vector3 p,Vector3 n){ pos.Add(p); nor.Add(n); return pos.Count-1; }
  public void Tri(int a,int b,int c,Vector3 vorn){
   Vector3 g=Vector3.Cross(pos[b]-pos[a],pos[c]-pos[a]); if(g.sqrMagnitude<1e-12f) return;
   if(Vector3.Dot(g,vorn)>=0f){ tri.Add(a); tri.Add(b); tri.Add(c); } else { tri.Add(a); tri.Add(c); tri.Add(b); }
  }
  public Bounds Grenzen(int von){
   if(von>=pos.Count) return new Bounds(Vector3.zero,Vector3.zero);
   Vector3 mn=pos[von], mx=pos[von];
   for(int i=von+1;i<pos.Count;i++){ mn=Vector3.Min(mn,pos[i]); mx=Vector3.Max(mx,pos[i]); }
   Bounds b=new Bounds(); b.SetMinMax(mn,mx); return b;
  }
 }
 static int[] KastenDreiecke(){
  var t=new int[36];
  for(int q=0;q<6;q++){
   int o=q*4, u=q*6;
   t[u]=KastenEcke[o]; t[u+1]=KastenEcke[o+1]; t[u+2]=KastenEcke[o+2];
   t[u+3]=KastenEcke[o]; t[u+4]=KastenEcke[o+2]; t[u+5]=KastenEcke[o+3];
  }
  return t;
 }
 static Vector3[] IkoEcken(){
  float t=(1f+Mathf.Sqrt(5f))*.5f;
  var v=new Vector3[]{ new Vector3(-1f,t,0f), new Vector3(1f,t,0f), new Vector3(-1f,-t,0f), new Vector3(1f,-t,0f),
   new Vector3(0f,-1f,t), new Vector3(0f,1f,t), new Vector3(0f,-1f,-t), new Vector3(0f,1f,-t),
   new Vector3(t,0f,-1f), new Vector3(t,0f,1f), new Vector3(-t,0f,-1f), new Vector3(-t,0f,1f) };
  for(int i=0;i<v.Length;i++) v[i]=v[i].normalized;
  return v;
 }
 // Konvexe Huelle aus Dreiecksliste f ueber den Ecken v, flach schattiert.
 static void Huelle(Netz m,Vector3[] v,int[] f){
  Vector3 c=Vector3.zero; for(int i=0;i<v.Length;i++) c+=v[i]; c/=v.Length;
  for(int i=0;i+2<f.Length;i+=3) m.Flach(v[f[i]],v[f[i+1]],v[f[i+2]],c);
 }
 // Quader mit halben Kanten h, um Y gedreht.
 static Bounds Kasten(Netz m,Vector3 c,Vector3 h,float yaw){
  int von=m.pos.Count; Quaternion q=Quaternion.Euler(0f,yaw,0f); var v=new Vector3[8];
  for(int i=0;i<8;i++) v[i]=c+q*new Vector3((i&1)!=0?h.x:-h.x,(i&2)!=0?h.y:-h.y,(i&4)!=0?h.z:-h.z);
  Huelle(m,v,KastenTri);
  return m.Grenzen(von);
 }
 // Unregelmaessiger Brocken: ebener Boden bei y0, Oberseite und Flanken verzogen.
 static Bounds Brocken(Netz m,float cx,float cz,float y0,Vector3 h,float yaw,uint seed){
  int von=m.pos.Count; Quaternion q=Quaternion.Euler(0f,yaw,0f); var v=new Vector3[8];
  for(int i=0;i<8;i++){
   float sx=(i&1)!=0?1f:-1f, sz=(i&4)!=0?1f:-1f; bool oben=(i&2)!=0;
   float jx=1f+.22f*(F(Ha(i,2,0,seed))-.5f), jz=1f+.22f*(F(Ha(i,3,0,seed))-.5f);
   float hh=oben?2f*h.y*(.8f+.3f*F(Ha(i,4,0,seed))):0f;
   v[i]=new Vector3(cx,y0,cz)+q*new Vector3(sx*h.x*jx,hh,sz*h.z*jz);
  }
  Huelle(m,v,KastenTri);
  return m.Grenzen(von);
 }
 // Nugget: verzerrtes Ikosaeder, tiefster Punkt liegt bei yBoden.
 static Bounds Nugget(Netz m,Vector3 c,float s,uint seed,float yBoden){
  int von=m.pos.Count; var v=new Vector3[12]; float mn=float.MaxValue;
  for(int i=0;i<12;i++){
   float k=s*(.8f+.4f*F(Ha(i,1,0,seed)));
   v[i]=new Vector3(IkoEcke[i].x*k*1.05f,IkoEcke[i].y*k*.78f,IkoEcke[i].z*k); mn=Mathf.Min(mn,v[i].y);
  }
  Vector3 vs=new Vector3(c.x,yBoden-mn,c.z);
  for(int i=0;i<12;i++) v[i]+=vs;
  Huelle(m,v,IkoFlaeche);
  return m.Grenzen(von);
 }
 // Sechs- oder mehrseitiger, nach b verjuengter Stab mit flachen Kappen.
 static Bounds Prisma(Netz m,Vector3 a,Vector3 b,float ra,float rb,int n,float rot){
  int von=m.pos.Count; Vector3 ax=b-a; float len=ax.magnitude;
  if(len<1e-4f) return m.Grenzen(von);
  ax/=len;
  Vector3 hilf=Mathf.Abs(ax.y)<.9f?Vector3.up:Vector3.right;
  Vector3 e1=Vector3.Cross(ax,hilf).normalized, e2=Vector3.Cross(ax,e1), mitte=(a+b)*.5f;
  float dw=6.2831853f/n;
  for(int i=0;i<n;i++){
   float w0=rot+i*dw, w1=rot+(i+1)*dw;
   Vector3 d0=e1*Mathf.Cos(w0)+e2*Mathf.Sin(w0), d1=e1*Mathf.Cos(w1)+e2*Mathf.Sin(w1);
   Vector3 q0=a+d0*ra, q1=a+d1*ra, q2=b+d1*rb, q3=b+d0*rb;
   m.Flach(q0,q1,q2,mitte); m.Flach(q0,q2,q3,mitte); m.Flach(a,q1,q0,mitte); m.Flach(b,q2,q3,mitte);
  }
  return m.Grenzen(von);
 }
 // Drehkoerper um die senkrechte Achse bei (cx,cz). Profil: x Radius, y Hoehe, z Flechtamplitude (Radius wechselt im Schachbrett).
 // Die Punkte laufen so, dass die Aussenseite zur Normalen (dy,-dr) zeigt: aussen hoch, Rand nach innen, innen runter, Boden zur Mitte.
 static Bounds Dreh(Netz m,float cx,float cz,float y0,List<Vector3> pr,int seg){
  int von=m.pos.Count, nr=pr.Count;
  for(int k=0;k<nr;k++){
   Vector3 a=pr[Mathf.Max(k-1,0)], b=pr[Mathf.Min(k+1,nr-1)];
   float dr=b.x-a.x, dy=b.y-a.y, l=Mathf.Sqrt(dr*dr+dy*dy);
   if(l<1e-6f){ dr=0f; dy=1f; l=1f; }
   float nrad=dy/l, ny=-dr/l;
   for(int i=0;i<seg;i++){
    float w=i*6.2831853f/seg, co=Mathf.Cos(w), si=Mathf.Sin(w), r=pr[k].x;
    if(r>.01f&&pr[k].z!=0f) r+=pr[k].z*((((i+k)&1)==0)?1f:-1f);
    m.Glatt(new Vector3(cx+co*r,y0+pr[k].y,cz+si*r),new Vector3(co*nrad,ny,si*nrad));
   }
  }
  for(int k=0;k<nr-1;k++) for(int i=0;i<seg;i++){
   int i2=(i+1)%seg, a=von+k*seg+i, b=von+k*seg+i2, c=von+(k+1)*seg+i2, d=von+(k+1)*seg+i;
   Vector3 vorn=m.nor[a]+m.nor[c];
   m.Tri(a,b,c,vorn); m.Tri(a,c,d,vorn);
  }
  return m.Grenzen(von);
 }

 // ---------- Rauschen ----------
 static uint Mix(uint h){ unchecked{ h^=h>>16; h*=0x7feb352du; h^=h>>15; h*=0x846ca68bu; h^=h>>16; return h; } }
 static uint Ha(int a,int b,int c,uint s){ unchecked{ return Mix((uint)a*73856093u^(uint)b*19349663u^(uint)c*83492791u^s*2654435761u); } }
 static float F(uint h){ return (h&0xFFFFFFu)/16777216f; }

 // ---------- Pruefung ----------
 static void Muss(bool ok,string was){ if(!ok) throw new InvalidOperationException("Marktkorb: "+was); }
 static int WareVon(int renderer){ int w=0; while(w<Waren-1&&renderer>=Start[w+1]) w++; return w; }
 int InhaltDreiecke(int w){ int s=0; for(int i=Start[w]+1;i<Start[w+1];i++) s+=netz[i].Dreiecke; return s; }
 float InhaltVolumen(int w){
  bool da=false; Bounds u=new Bounds();
  for(int i=Start[w]+1;i<Start[w+1];i++){
   if(!rend[i].enabled) continue;
   if(!da){ u=mesh[i].bounds; da=true; } else u.Encapsulate(mesh[i].bounds);
  }
  return da?u.size.x*u.size.y*u.size.z:0f;
 }
 // Regel: Nichts schwebt. Jedes Teil steht auf dem Tisch (y 0) oder ruht auf einem frueheren Teil, das seine Auflagehoehe
 // enthaelt und sich waagerecht mit ihm ueberdeckt.
 string StuetzenFehler(){
  for(int w=0;w<Waren;w++) for(int j=0;j<teile[w].Count;j++){
   Teil t=teile[w][j]; string id=Name[w]+" Teil "+j;
   if(t.stuetze<0){ if(Mathf.Abs(t.b.min.y)>.002f) return id+" steht nicht auf dem Tisch (y="+t.b.min.y+")"; continue; }
   if(t.stuetze>=j) return id+" stuetzt sich auf ein spaeteres Teil";
   Teil s=teile[w][t.stuetze];
   if(t.y<s.b.min.y-.004f||t.y>s.b.max.y+.004f) return id+" liegt ausserhalb der Hoehe seiner Stuetze";
   if(t.b.min.y>t.y+.008f||t.b.min.y<t.y-.045f) return id+" schwebt ueber der Auflage (y="+t.b.min.y+" statt "+t.y+")";
   if(t.b.max.x<s.b.min.x||t.b.min.x>s.b.max.x||t.b.max.z<s.b.min.z||t.b.min.z>s.b.max.z) return id+" liegt neben seiner Stuetze";
  }
  return null;
 }
 // Regel: Alles innerhalb 2,7 m x .56 m, Hoehe .56 m und im eigenen Warenplatz.
 string RaumFehler(){
  for(int i=0;i<MaxRenderer;i++){
   if(!rend[i].enabled) continue;
   Bounds b=mesh[i].bounds; int w=WareVon(i);
   if(b.min.x<-Breite*.5f||b.max.x>Breite*.5f||b.min.z<-Tiefe*.5f||b.max.z>Tiefe*.5f||b.min.y<-.001f||b.max.y>Hoehe)
    return Teilname[i]+" ragt aus dem Marktraum ("+b.min+" bis "+b.max+")";
   if(b.min.x<Mitte(w)-Platz*.5f||b.max.x>Mitte(w)+Platz*.5f) return Teilname[i]+" ragt aus dem Warenplatz";
  }
  return null;
 }

 // Werft bei jedem verletzten Test InvalidOperationException; liefert sonst eine knappe Ergebniszeile.
 public static string Pruefen(){
  Shader sh=Daten.Effekt("Jagdmetall");
  Material basis=new Material(sh); basis.name="Marktkorb Pruefbasis"; basis.SetFloat("_Stueck",1f);
  GameObject host=new GameObject("Marktkorb Pruefung");
  int lebend0=lebendMesh, dreiLeer=0, dreiVoll=0;
  try{
   Transform t=host.transform;
   bool wirft=false;
   try{ Marktkorb x=new Marktkorb(null,basis); x.Dispose(); } catch(ArgumentNullException){ wirft=true; }
   Muss(wirft,"parent null wird nicht abgewiesen");
   wirft=false;
   try{ Marktkorb x=new Marktkorb(t,null); x.Dispose(); } catch(ArgumentNullException){ wirft=true; }
   Muss(wirft&&lebendMesh==lebend0,"basis null wird nicht abgewiesen");

   using(Marktkorb k=new Marktkorb(t,basis)){
    // Leerer Tisch: nur Behaelter, nichts gebaut, Eigenschaften je Renderer gesetzt.
    k.Bestand(0,0,0,0,0,0);
    Muss(k.Neubauten==0,"leerer Anfangsstand baut Inhalt");
    Muss(k.Wurzel.parent==t&&k.Wurzel.localPosition==Vector3.zero,"Wurzel liegt nicht mittig unter parent");
    Muss(k.RendererAnzahl==MaxRenderer&&k.RendererAnzahl<=14,"Rendererzahl "+k.RendererAnzahl);
    Muss(k.GetComponentsOhne(),"Collider oder fremde Komponenten vorhanden");
    for(int i=0;i<MaxRenderer;i++){
     bool behaelter=false; for(int w=0;w<Waren;w++) if(Start[w]==i) behaelter=true;
     Muss(k.rend[i].enabled==behaelter,Teilname[i]+(behaelter?" fehlt am leeren Tisch":" zeigt Ware am leeren Tisch"));
     Muss(!behaelter||k.netz[i].Dreiecke>0,Teilname[i]+" ohne Dreiecke");
     MaterialPropertyBlock pb=new MaterialPropertyBlock(); k.rend[i].GetPropertyBlock(pb);
     Color c=pb.GetColor("_Color");
     Muss(Mathf.Abs(c.r-Farbe[i].r)+Mathf.Abs(c.g-Farbe[i].g)+Mathf.Abs(c.b-Farbe[i].b)<.001f,Teilname[i]+" Farbe nicht gesetzt");
     Muss(Mathf.Abs(pb.GetFloat("_Metallic")-Metall[i])<.001f&&Mathf.Abs(pb.GetFloat("_Glossiness")-Glanz[i])<.001f,Teilname[i]+" Metall/Glaette nicht gesetzt");
     Muss(k.rend[i].sharedMaterial==basis,Teilname[i]+" nutzt nicht die Basis");
    }
    for(int w=0;w<Waren;w++){
     Color a=Farbe[Start[w]], b=Farbe[Start[w]+1];
     Muss(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>.08f,Name[w]+": Ware ohne Akzent gegen Behaelter");
    }
    dreiLeer=k.Dreiecke;
    string s=k.StuetzenFehler(); Muss(s==null,s); s=k.RaumFehler(); Muss(s==null,s);

    // Voll: Budget, Raum, Auflage.
    k.Bestand(6,6,6,6,6,6);
    dreiVoll=k.Dreiecke;
    Muss(dreiVoll<=MaxDreiecke&&dreiVoll>dreiLeer,"Dreiecke voll "+dreiVoll);
    for(int i=0;i<MaxRenderer;i++) Muss(k.rend[i].enabled&&k.mesh[i].vertexCount>0,Teilname[i]+" fehlt im vollen Stand");
    s=k.StuetzenFehler(); Muss(s==null,s); s=k.RaumFehler(); Muss(s==null,s);
    Muss(k.Neubauten==Waren,"voller Stand baut "+k.Neubauten+" statt "+Waren+" Waren");

    // Billig: gleicher Stand baut nichts, jede geaenderte Ware genau einmal.
    int nb=k.Neubauten;
    k.Bestand(6,6,6,6,6,6); Muss(k.Neubauten==nb,"unveraenderter Bestand baut neu");
    k.Bestand(5,6,6,6,6,6); Muss(k.Neubauten==nb+1,"eine Aenderung baut nicht genau eine Ware");
    k.Bestand(5,4,6,6,6,3); Muss(k.Neubauten==nb+3,"zwei weitere Aenderungen bauen nicht genau zwei Waren");
    k.Bestand(-4,99,7,6,0,1);
    Muss(k.Stufe(0)==0&&k.Stufe(1)==6&&k.Stufe(2)==6&&k.Stufe(3)==6&&k.Stufe(4)==0&&k.Stufe(5)==1,"Klemmung 0..6 falsch");
    Muss(k.Stufe(-1)==0&&k.Stufe(Waren)==0,"Stufe ausserhalb der Waren");
    s=k.StuetzenFehler(); Muss(s==null,s); s=k.RaumFehler(); Muss(s==null,s);
    k.Bestand(0,0,0,0,0,0);
    for(int i=0;i<MaxRenderer;i++){ bool behaelter=false; for(int w=0;w<Waren;w++) if(Start[w]==i) behaelter=true; Muss(k.rend[i].enabled==behaelter&&(behaelter||k.mesh[i].vertexCount==0),Teilname[i]+" bleibt nach Totalverkauf"); }
   }

   // Einzelsorten: nur die gewaehlte Ware zeigt Inhalt.
   using(Marktkorb k=new Marktkorb(t,basis)){
    for(int w=0;w<Waren;w++){
     int[] a=new int[Waren]; a[w]=3; k.Bestand(a[0],a[1],a[2],a[3],a[4],a[5]);
     for(int v=0;v<Waren;v++) for(int i=Start[v]+1;i<Start[v+1];i++)
      Muss(k.rend[i].enabled==(v==w),Name[w]+" einzeln: "+Teilname[i]+(v==w?" fehlt":" erscheint ohne Bestand"));
     string s=k.StuetzenFehler(); Muss(s==null,s); s=k.RaumFehler(); Muss(s==null,s);
     a[w]=0; k.Bestand(a[0],a[1],a[2],a[3],a[4],a[5]);
    }
   }

   // Stufen 0..6 je Ware: waechst, ruht auf Auflage, bleibt im Raum; Teilverkauf gibt exakt die kleinere Stufe zurueck.
   using(Marktkorb k=new Marktkorb(t,basis)){
    for(int w=0;w<Waren;w++){
     int[] a=new int[Waren]; int[] dr=new int[MaxStufe+1]; float[] vo=new float[MaxStufe+1]; int vd=0; float vv=0f;
     for(int n=0;n<=MaxStufe;n++){
      a[w]=n; k.Bestand(a[0],a[1],a[2],a[3],a[4],a[5]);
      int d=k.InhaltDreiecke(w); float v=k.InhaltVolumen(w); dr[n]=d; vo[n]=v;
      Muss(k.Stufe(w)==n,Name[w]+" Stufe "+n+" nicht uebernommen");
      if(n==0) Muss(d==0&&v==0f,Name[w]+" zeigt Ware bei Stufe 0");
      else Muss(d>=vd&&v>=vv-1e-7f&&(d>vd||v>vv+1e-7f),Name[w]+" waechst nicht bei Stufe "+n);
      string s=k.StuetzenFehler(); Muss(s==null,s); s=k.RaumFehler(); Muss(s==null,s);
      vd=d; vv=v;
     }
     for(int n=MaxStufe-1;n>=0;n--){
      a[w]=n; k.Bestand(a[0],a[1],a[2],a[3],a[4],a[5]);
      Muss(k.InhaltDreiecke(w)==dr[n]&&Mathf.Abs(k.InhaltVolumen(w)-vo[n])<1e-6f,Name[w]+" Teilverkauf auf "+n+" ergibt nicht die kleinere Stufe");
      Muss(k.InhaltDreiecke(w)<=dr[n+1]&&k.InhaltVolumen(w)<=vo[n+1]+1e-7f,Name[w]+" Stufe "+n+" ist groesser als "+(n+1));
      string s=k.StuetzenFehler(); Muss(s==null,s);
     }
    }
   }

   // Dispose: Meshes frei, zweiter Aufruf und spaeteres Bestand harmlos, Basis und parent bleiben.
   Marktkorb d0=new Marktkorb(t,basis);
   Muss(lebendMesh==lebend0+MaxRenderer,"Meshzaehler nach Aufbau "+(lebendMesh-lebend0));
   d0.Bestand(1,2,3,4,5,6); d0.Dispose(); d0.Dispose(); d0.Bestand(6,5,4,3,2,1);
   Muss(lebendMesh==lebend0&&d0.Wurzel==null&&d0.RendererAnzahl==0,"Dispose gibt nicht alles frei");
   Muss(host!=null&&basis!=null,"Dispose zerstoert Basis oder parent");
  }
  finally{ Daten.Entferne(host); Daten.Entferne(basis); }
  Muss(lebendMesh==lebend0,"Meshzaehler nach Pruefung "+(lebendMesh-lebend0));
  return "Marktkorb ok: "+MaxRenderer+" Renderer, leer "+dreiLeer+" / voll "+dreiVoll+" von "+MaxDreiecke+" Dreiecken, 6 Waren x Stufe 0..6, Auflage/Raum/Teilverkauf/Dispose geprueft";
 }
 bool GetComponentsOhne(){
  if(wurzel==null) return false;
  if(wurzel.GetComponentsInChildren<Collider>(true).Length>0) return false;
  return wurzel.GetComponentsInChildren<MeshFilter>(true).Length==MaxRenderer;
 }
}
}
