using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// O168: ein ganzer Mensch als ein einziges Netz mit einem einzigen Stoff. Form und Kleidung stammen vom echten, vollen Körper dieser Person:
// Er wird einmal unsichtbar aufgestellt, von allen Seiten unter flachem Licht aufgenommen, und jedes Dreieck bekommt das Bild, das es am besten zeigt.
// Dreiecke, die von keiner Seite zu sehen sind (Haut unter dem Hemd), fallen weg. Gerechnet wird neben dem Hauptfaden.
public sealed partial class Sammelnetz {
 public Mesh netz;public Texture2D bild;public Material stoff;public Matrix4x4[] bind;
 // Netze, die nur auf der Karte liegen (Waffen, Schilde): Sie bleiben eigene Teile und hängen starr an ihrem Gelenk.
 internal sealed class Beiwerk {public Mesh netz;public Material[] stoff;public MaterialPropertyBlock werte;public int gelenk;public Matrix4x4 lage;public bool eigen;}
 internal readonly List<Beiwerk> beiwerk=new List<Beiwerk>();
 public Vector3[] versatz;public int dreiecke;public long bytes;public float bein=1,becken0,becken1;public Mass mass;
 public void Dispose(){if(netz)Daten.Entferne(netz);if(bild)Daten.Entferne(bild);if(stoff)Daten.Entferne(stoff);foreach(var b in beiwerk){if(b.eigen&&b.netz)Daten.Entferne(b.netz);foreach(var m in b.stoff)if(m)Daten.Entferne(m);}beiwerk.Clear();}
 // Nichts mehr zu bauen: Zwischenlager und Aufnahmefläche freigeben.
 internal static bool Belegt=>film||fasern.Count>0;
 internal static void Aufraeumen(){quellen=new ConditionalWeakTable<Mesh,Quelle>();lock(fasern)fasern.Clear();if(laufend==null||laufend.IsCompleted){pixel=null;klein=null;feldTief=feldKahl=null;feldOrt=null;feldSicht=null;}if(film){film.Release();UnityEngine.Object.Destroy(film);film=null;}}
 // ---------------------------------------------------------------- Quelle: das Netz eines Kleidungsstücks, nur mit den Ecken der Fernstufe
 internal sealed class Quelle {
  public Vector3[] v,n;public byte[] zahl;public int[] ab;public BoneWeight1[] w;public Matrix4x4[] bind;public int[][] teile;public int[] alt;
  readonly Dictionary<int,(Vector3[],Vector3[])> formen=new Dictionary<int,(Vector3[],Vector3[])>();readonly Mesh m;
  // Auf dem Hauptfaden wird nur geöffnet, gelesen und gerechnet wird in Lesen() nebenan.
  readonly byte[] stufenliste;readonly int stufe;readonly bool haarig;readonly HashSet<int> kopfKnochen;readonly int ecken;readonly float gross;internal readonly bool langbart;
  internal static string zeiten="";
  public Quelle(Mesh m,byte[] listen,int stufe,bool haar,HashSet<int> kopf){
   this.m=m;this.stufe=stufe;haarig=haar;kopfKnochen=kopf;ecken=m.vertexCount;langbart=m.name=="Langbart";stufenliste=listen;var gr=m.bounds.size;gross=Max(gr.x,Max(gr.y,gr.z));
   // Kopien statt MeshData: MeshData wartet auf den Zeichenfaden und hielt das Bild um dessen ganzen Rückstand an.
   var u=System.Diagnostics.Stopwatch.StartNew();punkte=m.vertices;richtung=m.normals;double a=u.Elapsed.TotalMilliseconds;var zn=m.GetBonesPerVertex();if(zn.Length==ecken){bind=m.bindposes;zg=zn.ToArray();gw=m.GetAllBoneWeights().ToArray();}double b=u.Elapsed.TotalMilliseconds;
   if(stufenliste==null){teile=new int[m.subMeshCount][];for(int j=0;j<teile.Length;j++)teile[j]=m.GetTopology(j)==MeshTopology.Triangles?m.GetIndices(j,true):new int[0];}
   zeiten=$"Ecken {a:F0}, Gewichte {b-a:F0}, Dreiecke {u.Elapsed.TotalMilliseconds-b:F0}";
  }
  Vector3[] punkte,richtung;byte[] zg;BoneWeight1[] gw;
  public void Lesen(){
   if(richtung.Length!=ecken){richtung=new Vector3[ecken];Array.Fill(richtung,Vector3.up);}
   bool da=stufenliste!=null;if(da){teile=Figurstufen.Stufenliste(stufenliste,haarig?1:stufe);if(haarig)Lichten();else if(kopfKnochen!=null&&kopfKnochen.Count>0)Kopf(Figurstufen.Stufenliste(stufenliste,1));}
   else if(haarig)Lichten();else Vergroebern();
   var neu=new int[ecken];var l=new List<int>();
   for(int j=0;j<teile.Length;j++){var t=teile[j];for(int i=0;i<t.Length;i++){int e=t[i];if(neu[e]==0){l.Add(e);neu[e]=l.Count;}t[i]=neu[e]-1;}}
   alt=l.ToArray();v=Nur(punkte);n=Nur(richtung);
   if(zg!=null){var start=new int[ecken];int s=0;for(int i=0;i<ecken;i++){start[i]=s;s+=zg[i];}
    zahl=new byte[alt.Length];ab=new int[alt.Length];var lw=new List<BoneWeight1>(alt.Length*4);for(int i=0;i<alt.Length;i++){int e=alt[i];ab[i]=lw.Count;zahl[i]=zg[e];for(int k=0;k<zg[e];k++)lw.Add(gw[start[e]+k]);}w=lw.ToArray();}
   punkte=richtung=null;zg=null;gw=null;
  }
  // Netze ohne Fernstufe: Ecken im selben kleinen Würfel (ab 4,5 mm, bis höchstens 5000 Dreiecke übrig sind) und mit ähnlicher Richtung fallen zusammen.
  void Vergroebern(){
   for(float weite=.0045f;weite<.0125f;weite*=1.4f){int n=0;foreach(var t in teile)n+=t.Length/3;if(n<(weite<.0046f?1200:4000))return;Runde(weite);}}
  void Runde(float weite){
   var v=punkte;var no=richtung;var erste=new Dictionary<(int,int,int,int),int>();var zu=new int[v.Length];float s=1/weite;if(gross>4)s*=.01f;
   for(int i=0;i<v.Length;i++){var a=no[i];int r=(a.x>0?1:0)|(a.y>0?2:0)|(a.z>0?4:0);var k=(FloorToInt(v[i].x*s),FloorToInt(v[i].y*s),FloorToInt(v[i].z*s),r);if(!erste.TryGetValue(k,out int e))erste.Add(k,e=i);zu[i]=e;}
   for(int j=0;j<teile.Length;j++){var l=new List<int>();var t=teile[j];for(int i=0;i<t.Length;i+=3){int a=zu[t[i]],b=zu[t[i+1]],c=zu[t[i+2]];if(a!=b&&b!=c&&a!=c){l.Add(a);l.Add(b);l.Add(c);}}teile[j]=l.ToArray();}
  }
  // Dichtes Haar: wenige Strähnen genügen, darunter liegt die angehobene Haut mit dem aufgenommenen Haarbild.
  void Lichten(){
   int n=0;foreach(var t in teile)n+=t.Length/3;int jede=n/(langbart?26000:8000)+1;if(jede<2)return;var w=new int[ecken];for(int i=0;i<ecken;i++)w[i]=i;int Wurzel(int i){while(w[i]!=i)i=w[i]=w[w[i]];return i;}
   foreach(var t in teile)for(int i=0;i<t.Length;i+=3){int a=Wurzel(t[i]);w[Wurzel(t[i+1])]=a;w[Wurzel(t[i+2])]=a;}
   var nr=new Dictionary<int,int>();for(int j=0;j<teile.Length;j++){var l=new List<int>();var t=teile[j];for(int i=0;i<t.Length;i+=3){int a=Wurzel(t[i]);if(!nr.TryGetValue(a,out int z))nr.Add(a,z=nr.Count);if(z%jede==0){l.Add(t[i]);l.Add(t[i+1]);l.Add(t[i+2]);}}teile[j]=l.ToArray();}
  }
  // Das Gesicht behält die nächstfeinere Stufe; am Hals überlappen beide um eine Dreiecksreihe, damit kein Spalt entsteht.
  void Kopf(int[][] fein){
   var kopf=kopfKnochen;var z=zg;var g=gw;if(z==null)return;
   var oben=new bool[z.Length];int s=0;for(int i=0;i<oben.Length;i++){float w=0;for(int k=0;k<z[i];k++)if(kopf.Contains(g[s+k].boneIndex))w+=g[s+k].weight;oben[i]=w>.5f;s+=z[i];}
   for(int j=0;j<teile.Length;j++){var l=new List<int>();var t=teile[j];for(int i=0;i<t.Length;i+=3)if(!(oben[t[i]]&&oben[t[i+1]]&&oben[t[i+2]])){l.Add(t[i]);l.Add(t[i+1]);l.Add(t[i+2]);}
    if(l.Count==t.Length)continue;t=fein[j];for(int i=0;i<t.Length;i+=3)if(oben[t[i]]||oben[t[i+1]]||oben[t[i+2]]){l.Add(t[i]);l.Add(t[i+1]);l.Add(t[i+2]);}teile[j]=l.ToArray();}
  }
  Vector3[] Nur(Vector3[] a){var r=new Vector3[alt.Length];for(int i=0;i<r.Length;i++)r[i]=a[alt[i]];return r;}
  public (Vector3[] v,Vector3[] n) Form(int i){
   if(formen.TryGetValue(i,out var f))return f;var dv=new Vector3[m.vertexCount];var dn=new Vector3[m.vertexCount];m.GetBlendShapeFrameVertices(i,m.GetBlendShapeFrameCount(i)-1,dv,dn,null);
   return formen[i]=(Nur(dv),Nur(dn));
  }
 }
 static ConditionalWeakTable<Mesh,Quelle> quellen=new ConditionalWeakTable<Mesh,Quelle>();
 sealed class Stueck {
  public Quelle q;public bool geformt,haar,durch,frei,waffe,karte;public string name;public Matrix4x4[] m;public int[] gelenk;public Matrix4x4 starr;public int starrGelenk;public readonly List<(Vector3[] v,Vector3[] n,float w)> formen=new List<(Vector3[],Vector3[],float)>();
  public Renderer r;public bool da;
  // Ergebnis, im Raum der Figur
  public Vector3[] p,no;public BoneWeight[] weich;public int[][] eigenTeile;public int[] herkunft;public bool[] gehoben;public int[][] Teile=>eigenTeile??q.teile;
 }
 struct Ansicht {public int x,y,w,h;public Vector3 mitte,rechts,hoch,vor;public float hw,hh;public bool kopf;public Quaternion q;}
 const int Feld=384,Breite=4*Feld,Hoehe=6*Feld,Lage=25,HaarX=3*Feld,HaarY=5*Feld,HaarW=Feld,HaarH=Feld,Hellab=300;
 static readonly Dictionary<int,Haarlese> fasern=new Dictionary<int,Haarlese>();
 // Aus rund 50 MB Einzelsträhnen je Frisur nur das, was die Bänder und die Kopfhaut brauchen.
 sealed class Haarlese {
  public const int P=6;public readonly List<Vector3> wurzeln=new List<Vector3>(),baender=new List<Vector3>();public readonly List<bool> hell=new List<bool>();
  public Haarlese(int typ){
   var lagen=JsonUtility.FromJson<Frisur.Datenblatt>(File.ReadAllText(Mass.Pfad("Frisur"+typ+".json"))).layers;int dicht=0;foreach(var x in lagen)if(x.id!=2)dicht+=x.n;
   using var f=new FileStream(pfadFasern[typ],FileMode.Open,FileAccess.Read,FileShare.Read,1<<18);var b=new byte[540];
   Vector3 Punkt(int j){int o=20+j*8;return new Vector3(-HalfToFloat(BitConverter.ToUInt16(b,o)),HalfToFloat(BitConverter.ToUInt16(b,o+2))+1700,HalfToFloat(BitConverter.ToUInt16(b,o+4)))*.001f;}
   foreach(var x in lagen){bool lose=x.id==2;int schritt=Max(1,lose?x.n/70:dicht/1400);
    for(int i=0;i<x.n;i++){for(int da=0;da<540;){int z=f.Read(b,da,540-da);if(z<=0)return;da+=z;}bool band=i%schritt==0;if(!band&&(lose||i%5!=0))continue;
     var a=Punkt(0);var e=Punkt(64);if(!lose&&i%5==0&&(e-a).sqrMagnitude>=.0016f)wurzeln.Add(a);
     if(band&&(e-a).sqrMagnitude>=.0004f){for(int j=0;j<P;j++)baender.Add(Punkt(Min(64,j*13)));hell.Add(lose);}}}
  }
 }
 static Camera linse;static RenderTexture film;static Stueck[] jetzt;static bool gelesen;static Transform wurzel;
 internal static string Bildablage;static int ablage; // Proben legen hier die Aufnahmen ab
 // Große Felder nur einmal: Sonst fielen je Mensch über 100 MB Abfall an, und das Aufräumen hielte das Spiel an.
 static Task laufend;static Color32[] pixel;static Color32[][] klein;static float[][] feldTief,feldKahl;static Vector3[][] feldOrt;static bool[][] feldSicht;
 static T[] Platz<T>(ref T[] a,int n){if(a==null||a.Length<n)a=new T[n+n/4];return a;}
 public static float langMs;internal static string zuletzt="";public static string bericht="";
 // Die Suche über alle Lichter dauert in der großen Welt bis zu einer Sekunde, deshalb nur einmal beim Laden.
 // Nur gerichtete Lichter reichen bis zum Anprobekörper 60 m unter dem Boden.
 static Light[] alleLichter;internal static void Vorwaermen()=>alleLichter=Array.FindAll(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include),x=>x.type==LightType.Directional);
 static bool Transparent(Renderer r){foreach(var m in r.sharedMaterials)if(m&&m.renderQueue>=2900)return true;return false;}
 // Haltung für die Aufnahme: Arme ein Stück ab, Beine leicht auseinander, damit auch Achseln und Schenkel zu sehen sind.
 internal static void Aufstellen(Skelett r){
  var k=r.mass.nr;void D(string n,Quaternion q){if(k.TryGetValue(n,out int j))r.DreheUm(j,q);}
  Vector3 a=r.stelle[k["upperarm_l"]],b=r.stelle[k["hand_l"]];float s=a.x>r.stelle[k["upperarm_r"]].x?1:-1;
  Vector3 Ziel(float x)=>new Vector3(x*.62f,-.78f,.02f);
  D("upperarm_l",Quaternion.FromToRotation((b-a).normalized,Ziel(s).normalized));a=r.stelle[k["upperarm_r"]];b=r.stelle[k["hand_r"]];D("upperarm_r",Quaternion.FromToRotation((b-a).normalized,Ziel(-s).normalized));
  D("thigh_l",Quaternion.AngleAxis(7*s,Vector3.forward));D("thigh_r",Quaternion.AngleAxis(-7*s,Vector3.forward));
 }
 // Schrittweise auf dem Hauptfaden; fertig(null) heißt, es ging nicht. ort ist die Wurzel der Figur, inhalt alles, was zu ihr gehört.
 internal static IEnumerator Bauen(List<Renderer> sichtbar,Transform ort,Skelett rig,Formfeld form,Frisur haar,Color haarton,bool amRuecken,Dictionary<Renderer,(int gelenk,Matrix4x4 lage)> griffe,Action<Sammelnetz> fertig){
  var uhr=new System.Diagnostics.Stopwatch();void Ab(){uhr.Restart();}void An(string was){float ms=(float)uhr.Elapsed.TotalMilliseconds;zuletzt=was;if(ms>langMs){langMs=ms;bericht=was;}}
  var l=new List<Stueck>();
  foreach(var r in sichtbar){
   if(!r||!r.enabled||!r.gameObject.activeInHierarchy)continue;Mesh m=null;if(r is SkinnedMeshRenderer s)m=s.sharedMesh;else if(r is MeshRenderer&&r.TryGetComponent<MeshFilter>(out var mf))m=mf.sharedMesh;
   if(!m||m.vertexCount==0||Grobbild(r)||r.name.Contains("Zähne")||r.name.Contains("Zahn")||r.name.Contains("Zunge")||r.name.Contains("Mundraum"))continue;l.Add(new Stueck{r=r,name=r.name});
  }
  foreach(var s in l){var r=s.r;var m=r is SkinnedMeshRenderer sk?sk.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;for(var t=r.transform;t&&t!=ort;t=t.parent)if(t.name.StartsWith("Zeichen-",StringComparison.Ordinal))s.waffe=true;
   if(!m.isReadable||s.waffe&&!(r is SkinnedMeshRenderer)){if(!(r is SkinnedMeshRenderer))s.karte=true;continue;}
   s.haar=r.name.Contains("Haar")||r.name.Contains("Langbart");foreach(var t in r.sharedMaterials)if(t)s.haar|=t.shader.name=="Aschflut/Menschhaar";
   bool neu=!quellen.TryGetValue(m,out s.q);if(neu){Ab();var stufen=Figurstufen.Stufenanfrage(m);if(stufen!=null){while(!stufen.isDone)yield return null;if(!r)goto weg;Ab();}var listen=Figurstufen.Stufenbytes(m,stufen);double tl=uhr.Elapsed.TotalMilliseconds;HashSet<int> kn=null;if(r is SkinnedMeshRenderer ks){kn=new HashSet<int>();var bs=ks.bones;for(int i=0;i<bs.Length;i++)if(bs[i]&&(bs[i].name=="head"||bs[i].name=="neck_01"||bs[i].parent&&bs[i].parent.name=="head"))kn.Add(i);}var qu=new Quelle(m,listen,2,s.haar,kn);if(Ablauf.Test&&uhr.Elapsed.TotalMilliseconds>12)Ablauf.Log($"Sammelnetz, Öffnen {m.name}: Liste {tl:F0}, {Quelle.zeiten}");An("Netz "+m.name);var auf=Task.Run(qu.Lesen);while(!auf.IsCompleted)yield return null;if(auf.IsFaulted){Ablauf.Log("Sammelnetz, Netz "+m.name+": "+auf.Exception.InnerException);continue;}s.q=qu;quellen.Add(m,qu);if(!r)goto weg;}
   if(r is SkinnedMeshRenderer x)for(int i=0;i<m.blendShapeCount;i++){float w=x.GetBlendShapeWeight(i)*.01f;if(Abs(w)<.004f)continue;Ab();int vor=s.q.alt.Length;var f=s.q.Form(i);s.formen.Add((f.v,f.n,w));if(uhr.Elapsed.TotalMilliseconds>2){An("Form "+m.name);yield return null;if(!r)goto weg;}}
   s.geformt=true;s.durch=Transparent(r);foreach(var t in r.sharedMaterials)if(t&&!Formfeld.GeformteArt(t.shader))s.geformt=false;
   s.da=s.q.v.Length>0;}
  var karten=l.FindAll(s=>s.karte);l.RemoveAll(s=>!s.da);if(l.Count==0){fertig(null);yield break;}
  // Aufnahme
  if(!linse){var o=new GameObject("Sammelnetz · Kamera");UnityEngine.Object.DontDestroyOnLoad(o);linse=o.AddComponent<Camera>();linse.enabled=false;linse.orthographic=true;linse.cullingMask=1<<Lage;linse.clearFlags=CameraClearFlags.SolidColor;linse.backgroundColor=new Color(0,0,0,0);linse.allowHDR=false;linse.allowMSAA=false;linse.renderingPath=RenderingPath.Forward;linse.nearClipPlane=.05f;linse.farClipPlane=8;Camera.onPreRender+=Lesen;}
  if(!film)film=new RenderTexture(Breite,Hoehe,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Sammelnetz"};
  var k=rig.mass.nr;var formt=form!=null&&form.aktiv?form.Abdruck():null;Vector3 hub=Vector3.up*rig.hoehe;int n0=rig.stelle.Length;
  var gp=new Vector3[n0];for(int i=0;i<n0;i++){gp[i]=rig.stelle[i]+hub;if(formt!=null)gp[i]=formt.Punkt(gp[i]);}
  var kopf=gp[k["head"]]+rig.drehung[k["head"]]*new Vector3(0,.09f,.02f);var ans=new List<Ansicht>();float groesse=kopf.y+.30f;
  for(int i=0;i<8;i++){float w=i*45;var q=Quaternion.Euler(i%2==0?0:i%4==1?24:-14,180+w,0);ans.Add(new Ansicht{x=i%4*Feld,y=i/4*2*Feld,w=Feld,h=2*Feld,q=q,mitte=new Vector3(0,groesse*.5f,0),hh=groesse*.56f,hw=groesse*.28f});}
  for(int i=0;i<7;i++){var q=Quaternion.Euler(i==6?75:i==5?0:8,180+new[]{0,48,-48,100,-100,180,180}[i],0);ans.Add(new Ansicht{x=i%4*Feld,y=(4+i/4)*Feld,w=Feld,h=Feld,q=q,mitte=kopf,hh=.19f,hw=.19f,kopf=true});}
  for(int i=0;i<ans.Count;i++){var a=ans[i];a.rechts=a.q*Vector3.right;a.hoch=a.q*Vector3.up;a.vor=a.q*Vector3.forward;ans[i]=a;}
  var lagen=new int[l.Count];var licht=new List<Light>();if(alleLichter==null)Vorwaermen();
  // Je Bild nur so viele Teile einer Ansicht, wie in wenige Millisekunden passen.
  int wenig=Max(5,l.Count/8),teilAb=0,happen=wenig+6;bool erstes=true;
  for(int i=0;i<ans.Count;){
   Ab();licht.Clear();int teilBis=Min(l.Count,teilAb+happen);
   Vector4 oben=Shader.GetGlobalVector("_TopLight"),unten=Shader.GetGlobalVector("_BottomLight"),nebel=Shader.GetGlobalVector("_FogWater");int punkte=Shader.GetGlobalInt("_Amount");var weit=QualitySettings.shadowDistance;
   Shader.SetGlobalVector("_TopLight",new Vector4(.92f,.92f,.92f,1));Shader.SetGlobalVector("_BottomLight",new Vector4(.86f,.86f,.86f,1));Shader.SetGlobalInt("_Amount",0);
   var sonne=RenderSettings.sun;if(sonne&&sonne.enabled){sonne.enabled=false;licht.Add(sonne);}foreach(var x in alleLichter)if(x&&x.enabled){x.enabled=false;licht.Add(x);}
   for(int j=teilAb;j<teilBis;j++)if(l[j].r){lagen[j]=l[j].r.gameObject.layer;l[j].r.gameObject.layer=Lage;l[j].r.forceRenderingOff=false;if(l[j].r is SkinnedMeshRenderer s)s.updateWhenOffscreen=true;}
   try{
    if(!ort)yield break;float g=ort.lossyScale.y;{var beide=new List<Stueck>(l);beide.AddRange(karten);jetzt=beide.ToArray();}wurzel=ort;gelesen=!erstes;erstes=false;linse.targetTexture=film;linse.clearFlags=teilAb==0?CameraClearFlags.SolidColor:CameraClearFlags.Nothing;
    {var a=ans[i];linse.pixelRect=new Rect(a.x,a.y,a.w,a.h);linse.orthographicSize=a.hh*g;linse.aspect=a.hw/a.hh;linse.transform.SetPositionAndRotation(ort.TransformPoint(a.mitte-a.vor*3),ort.rotation*a.q);linse.Render();}
   }finally{
    jetzt=null;linse.targetTexture=null;for(int j=teilAb;j<teilBis;j++)if(l[j].r){l[j].r.gameObject.layer=lagen[j];l[j].r.forceRenderingOff=true;}
    foreach(var x in licht)if(x)x.enabled=true;Shader.SetGlobalVector("_TopLight",oben);Shader.SetGlobalVector("_BottomLight",unten);Shader.SetGlobalVector("_FogWater",nebel);Shader.SetGlobalInt("_Amount",punkte);
   }
   float dauer=(float)uhr.Elapsed.TotalMilliseconds;An("Aufnahme");teilAb=teilBis;if(teilAb>=l.Count){teilAb=0;i++;}happen=dauer>7?Max(wenig,happen/2):dauer<4?Min(48,happen+6):happen;yield return null;
  }
  if(l.Exists(s=>s.m==null&&s.starr==default)){fertig(null);yield break;}
  // Zuordnung zu Gelenken
  var gelenk=new Dictionary<string,int>(StringComparer.Ordinal);for(int i=0;i<n0;i++)gelenk[rig.mass.names[i]]=i;int hl=k["hand_l"],hr=k["hand_r"],brust=k["spine_03"];
  int Von(Transform t){for(;t&&t!=ort;t=t.parent)if(gelenk.TryGetValue(t.name,out int j))return j;return -1;}
  // Waffe: die Hand, die dem Griff näher ist; auf dem Rücken getragen der Brustkorb.
  int Halt(Vector3 griff)=>amRuecken||Min((griff-gp[hr]).magnitude,(griff-gp[hl]).magnitude)>.45f?brust:(griff-gp[hr]).sqrMagnitude<(griff-gp[hl]).sqrMagnitude?hr:hl;
  foreach(var s in l){if(!s.r)goto weg;if(s.r is SkinnedMeshRenderer x&&s.q.w!=null)s.gelenk=Array.ConvertAll(x.bones,b=>Von(b));else{s.starrGelenk=Von(s.r.transform);if(s.waffe)s.starrGelenk=Halt(s.starr.GetColumn(3));}
   if(s.haar&&haar==null)foreach(var m in s.r.sharedMaterials)if(m&&m.HasProperty("_Farbe")&&!m.name.Contains("Schatten")&&!m.name.Contains("Braue")){haarton=m.GetColor("_Farbe");break;}}
  var teil=new List<Beiwerk>();foreach(var s in karten){if(!s.r||s.starr==default)continue;int j=Halt(s.starr.GetColumn(3));int vonG=Von(s.r.transform);if(vonG>=0)j=vonG;var lage=Matrix4x4.TRS(gp[j],rig.drehung[j],Vector3.one).inverse*s.starr;if(griffe.TryGetValue(s.r,out var gr)){j=gr.gelenk;lage=gr.lage;}var bn=s.r.GetComponent<MeshFilter>().sharedMesh;bool eigen=bn.isReadable;var b=new Beiwerk{eigen=eigen,netz=eigen?UnityEngine.Object.Instantiate(bn):bn,stoff=Array.ConvertAll(s.r.sharedMaterials,m=>{if(!m)return null;var c=new Material(m);if(c.HasProperty("_Form"))c.SetFloat("_Form",0);return c;}),gelenk=j,lage=lage};if(s.r.HasPropertyBlock()){b.werte=new MaterialPropertyBlock();s.r.GetPropertyBlock(b.werte);}teil.Add(b);}
  var lesen=AsyncGPUReadback.Request(film,0,TextureFormat.RGBA32);while(!lesen.done)yield return null;if(lesen.hasError){fertig(null);yield break;}
  while(laufend!=null&&!laufend.IsCompleted)yield return null;if(lesen.hasError||!film){fertig(null);yield break;}
  Ab();pixel??=new Color32[Breite*Hoehe];var pix=pixel;lesen.GetData<Color32>().CopyTo(pix);An("Bild lesen");yield return null;
  if(Bildablage!=null){var roh=(Color32[])pix.Clone();string ziel=Path.Combine(Bildablage,"aufnahme-"+ablage+++".rgba");_=Task.Run(()=>{var b=new byte[roh.Length*4];for(int i=0;i<roh.Length;i++){b[4*i]=roh[i].r;b[4*i+1]=roh[i].g;b[4*i+2]=roh[i].b;b[4*i+3]=roh[i].a;}File.WriteAllBytes(ziel,b);});}
  Haarlese haare=null;Matrix4x4 hm=default;int typ=haar!=null?haar.wahl:-1;
  if(typ>=0){var ms=Mass.Lade(typ);hm=ort.worldToLocalMatrix*haar.Rahmen;}
  var ton=haarton.gamma;var dreh=(Quaternion[])rig.drehung.Clone();Ergebnis erg=null;
  // Körperstrecken, an die sich Teile ohne eigenes Gelenk hängen
  var strecken=new List<(int j,Vector3 a,Vector3 b)>();void Str(string a,string b){int j=k[a];strecken.Add((j,gp[j],gp[k[b]]));}
  Str("pelvis","spine_01");Str("spine_01","spine_02");Str("spine_02","spine_03");Str("spine_03","neck_01");Str("neck_01","head");strecken.Add((k["head"],gp[k["head"]],kopf));
  foreach(string se in new[]{"_l","_r"}){Str("upperarm"+se,"lowerarm"+se);Str("lowerarm"+se,"hand"+se);Str("hand"+se,"middle_02"+se);Str("thigh"+se,"calf"+se);Str("calf"+se,"foot"+se);Str("foot"+se,"ball"+se);}
  var arbeit=laufend=Task.Run(()=>{
   if(typ>=0)lock(fasern)if(!fasern.TryGetValue(typ,out haare))fasern[typ]=haare=new Haarlese(typ);
   erg=Rechne(l,ans.ToArray(),pix,formt,haare,hm,ton,gp,k["head"],strecken,dreh[k["head"]]);
  });
  while(!arbeit.IsCompleted)yield return null;
  if(arbeit.IsFaulted){Ablauf.Log("Sammelnetz: "+arbeit.Exception.InnerException);fertig(null);yield break;}
  if(erg.notiz!=null)Ablauf.Log(erg.notiz);
  Ab();var e=new Sammelnetz{mass=rig.mass,bind=new Matrix4x4[n0],versatz=new Vector3[n0],dreiecke=erg.t.Length/3,bytes=erg.v.Count*48L+erg.t.Length*(erg.v.Count>65000?4L:2L)+erg.dxt.Length};
  for(int i=0;i<n0;i++){e.bind[i]=Matrix4x4.TRS(gp[i],dreh[i],Vector3.one).inverse;int v=rig.mass.parent[i];e.versatz[i]=v<0?gp[i]:Quaternion.Inverse(dreh[v])*(gp[i]-gp[v]);}
  e.beiwerk.AddRange(teil);e.becken0=rig.stelle[rig.becken].y+rig.hoehe;e.becken1=gp[rig.becken].y;if(form!=null&&form.aktiv)e.bein=form.mass.bein;
  var me=e.netz=new Mesh{name="Sammelnetz"};var felder=Mesh.AllocateWritableMeshData(1);var fuellen=Task.Run(()=>erg.Fuellen(felder[0]));An("Netz anlegen");while(!fuellen.IsCompleted)yield return null;if(fuellen.IsFaulted){felder.Dispose();Ablauf.Log("Sammelnetz: "+fuellen.Exception.InnerException);e.Dispose();fertig(null);yield break;}
  Ab();e.Merken(felder[0],erg);Mesh.ApplyAndDisposeWritableMeshData(felder,me,MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices);me.bounds=erg.huelle;An("Netz laden");yield return null;Ab();using(var wz=new NativeArray<byte>(erg.wz,Allocator.Temp))using(var wg=new NativeArray<BoneWeight1>(erg.wg,Allocator.Temp))me.SetBoneWeights(wz,wg);me.bindposes=e.bind;An("Netz Gewichte");yield return null;Ab();me.UploadMeshData(true);An("Netz hochladen");yield return null;
  Ab();e.Kleiden(erg.dxt);An("Bild laden");
  fertig(e);yield break;
  weg:fertig(null);
 }
 void Kleiden(byte[] dxt){
  var e=this;e.bild=new Texture2D(Breite,Hoehe,TextureFormat.DXT1,8,false){name="Sammelbild",wrapMode=TextureWrapMode.Clamp,anisoLevel=2};e.bild.LoadRawTextureData(dxt);e.bild.Apply(false,true);
  var st=e.stoff=new Material(Daten.Effekt("Kammer")){name="Sammelstoff",mainTexture=e.bild};st.SetVector("_Dye",new Vector4(1.2f,1.2f,1.2f,1));st.SetVector("_Fire",Vector4.zero);st.SetVector("_Param",new Vector4(0,.93f,0,1));st.SetVector("_Maps",Vector4.zero); // w über .5 brächte warmes Randlicht: helle Linien an Lippe und Kiefer, graue Rüstung
  st.SetVector("_Cloth",new Vector4(1,1,0,0));
 }
 static readonly string[] pfadFasern={Mass.Pfad("Fasern0.bin"),Mass.Pfad("Fasern1.bin"),Mass.Pfad("Fasern2.bin")};
 // Im ersten Bild der Aufnahme: Hier stehen auch Waffen und Gurte dort, wohin das Formfeld sie schiebt.
 static void Lesen(Camera c){
  if(c!=linse||jetzt==null||gelesen)return;gelesen=true;var zu=wurzel.worldToLocalMatrix;
  foreach(var s in jetzt){if(!s.r)continue;
   if(s.q!=null&&s.r is SkinnedMeshRenderer x&&s.q.w!=null){var b=x.bones;s.m=new Matrix4x4[b.Length];for(int i=0;i<b.Length;i++)s.m[i]=b[i]?zu*b[i].localToWorldMatrix*s.q.bind[i]:Matrix4x4.zero;}
   else s.starr=zu*s.r.transform.localToWorldMatrix;}
 }
 static void Aufbau(Mesh.MeshData d,int z,int zahl,bool gross,Bounds huelle){d.SetVertexBufferParams(z,new VertexAttributeDescriptor(VertexAttribute.Position),new VertexAttributeDescriptor(VertexAttribute.Normal),new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.UNorm16,2,1)); d.SetIndexBufferParams(zahl,gross?IndexFormat.UInt32:IndexFormat.UInt16);}
 static void Teil(Mesh.MeshData d,int z,int zahl,Bounds huelle){d.subMeshCount=1;d.SetSubMesh(0,new SubMeshDescriptor(0,zahl){bounds=huelle,firstVertex=0,vertexCount=z},MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices);}
 sealed class Ergebnis {public List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<Color32> c=new List<Color32>();public byte[] wz;public BoneWeight1[] wg;public int[] t;public byte[] dxt;public string notiz;public Bounds huelle;
  struct Farbbild {public Color32 c;public ushort u,v;}
  public void Fuellen(Mesh.MeshData d){
   int z=v.Count;Aufbau(d,z,t.Length,z>65000,default);var a=d.GetVertexData<Vector3>(0);var b=d.GetVertexData<Farbbild>(1);Vector3 lo=v[0],hi=lo;
   for(int i=0;i<z;i++){a[2*i]=v[i];a[2*i+1]=n[i];lo=Vector3.Min(lo,v[i]);hi=Vector3.Max(hi,v[i]);b[i]=new Farbbild{c=c[i],u=(ushort)(Clamp01(uv[i].x)*65535+.5f),v=(ushort)(Clamp01(uv[i].y)*65535+.5f)};}
   huelle=new Bounds((lo+hi)*.5f,hi-lo);bool gross=z>65000;if(gross)d.GetIndexData<int>().CopyFrom(t);else{var x=d.GetIndexData<ushort>();for(int i=0;i<t.Length;i++)x[i]=(ushort)t[i];}
   Teil(d,z,t.Length,huelle);
  }}
 static Ergebnis Rechne(List<Stueck> l,Ansicht[] ans,Color32[] pix,Formkopie form,Haarlese haare,Matrix4x4 hm,Color ton,Vector3[] gp,int kopf,List<(int j,Vector3 a,Vector3 b)> strecken,Quaternion kopfQ){
  // 1. Alle Ecken in die Haltung der Aufnahme
  Parallel.ForEach(l,s=>{int z=s.q.v.Length;s.p=new Vector3[z];s.no=new Vector3[z];
   var v=s.q.v;var n=s.q.n;if(s.formen.Count>0){v=(Vector3[])v.Clone();n=(Vector3[])n.Clone();foreach(var f in s.formen)for(int i=0;i<z;i++){v[i]+=f.v[i]*f.w;n[i]+=f.n[i]*f.w;}}
   for(int i=0;i<z;i++){Vector3 p=default,q=default;
    if(s.m!=null){int a=s.q.ab[i];for(int g=0;g<s.q.zahl[i];g++){var b=s.q.w[a+g];ref var m=ref s.m[b.boneIndex];p+=m.MultiplyPoint3x4(v[i])*b.weight;q+=m.MultiplyVector(n[i])*b.weight;}}
    else{p=s.starr.MultiplyPoint3x4(v[i]);q=s.starr.MultiplyVector(n[i]);}
    s.p[i]=form!=null&&s.geformt?form.Punkt(p):p;s.no[i]=q.normalized;}
   Zuordnen(s,strecken);});
  Anheben(l,kopf,gp[kopf],Quaternion.Inverse(kopfQ));
  // 2. Tiefenbild je Ansicht, für die Kopfhaut auch ohne Haar: Dort zeigt die Haut das aufgenommene Haarbild.
  var tief=feldTief??=new float[ans.Length][];var tiefKahl=feldKahl??=new float[ans.Length][];var orte=feldOrt??=new Vector3[ans.Length][];var sehen=feldSicht??=new bool[ans.Length][];bool mannHaar=l.Exists(s=>s.haar),bartig=l.Exists(s=>s.haar&&s.q.langbart);
  Parallel.For(0,ans.Length,k=>{var a=ans[k];var d=tief[k]??=new float[a.w*a.h];Array.Fill(d,1e9f);
   if(mannHaar)Array.Fill(tiefKahl[k]??=new float[a.w*a.h],1e9f);
   foreach(var s in l){if(s.durch)continue;var q=Platz(ref orte[k],s.p.Length);for(int i=0;i<s.p.Length;i++)q[i]=Auf(a,s.p[i]);
    foreach(var t in s.q.teile)for(int i=0;i<t.Length;i+=3){Male(d,a.w,a.h,q[t[i]],q[t[i+1]],q[t[i+2]]);if(mannHaar&&!s.haar)Male(tiefKahl[k],a.w,a.h,q[t[i]],q[t[i+1]],q[t[i+2]]);}}});
  // 3. Je Dreieck die beste Ansicht
  var e=new Ergebnis();var gew=new List<BoneWeight>();var dreiecke=new List<int>();var karte=new Dictionary<(long,int),int>();
  // Haarwurzeln färben die Kopfhaut darunter, damit zwischen den Strähnen nichts Helles durchscheint.
  HashSet<Vector3Int> wurzeln=null;const float Rast=.011f;Vector3Int Zelle(Vector3 p)=>new Vector3Int(FloorToInt(p.x/Rast),FloorToInt(p.y/Rast),FloorToInt(p.z/Rast));
  Vector3 Faser(Vector3 x){x=hm.MultiplyPoint3x4(x);return form!=null?form.Punkt(x):x;}
  // Nur die Kopfhaut, nie das Gesicht: hinter der Stirn oder oberhalb davon.
  bool Scheitel(Vector3 p){var q=Quaternion.Inverse(kopfQ)*(p-gp[kopf]);return q.z<.035f||q.y>.135f;}
  if(haare!=null){wurzeln=new HashSet<Vector3Int>();foreach(var f in haare.wurzeln){var z=Zelle(Faser(f));for(int x=-1;x<2;x++)for(int y=-1;y<2;y++)for(int w=-1;w<2;w++)wurzeln.Add(z+new Vector3Int(x,y,w));}}
  var behalten=new List<(string name,int n)>();
  for(int nr=0;nr<l.Count;nr++){var s=l[nr];if(s.durch)continue;if(!s.haar)Teilen(s,ans,tief,kopf);int z=s.p.Length,vorher=dreiecke.Count;var sicht=sehen;var bp=orte;
   // Benachbarte Dreiecke sollen dieselbe Ansicht nehmen, sonst zerfällt feiner Zierrat in Flicken: Es zählt die mittlere Richtung ihrer Umgebung.
   var gegend=new Dictionary<Vector3Int,Vector3>();Vector3Int Feldlage(Vector3 p)=>Vector3Int.RoundToInt(p/.05f);
   if(!s.haar)foreach(var t in s.Teile)for(int i=0;i<t.Length;i+=3){int A=t[i],B=t[i+1],C=t[i+2];var fl=Vector3.Cross(s.p[B]-s.p[A],s.p[C]-s.p[A]).magnitude;var ri=(s.no[A]+s.no[B]+s.no[C]).normalized*fl;var c=Feldlage((s.p[A]+s.p[B]+s.p[C])/3);gegend.TryGetValue(c,out var alt);gegend[c]=alt+ri;}
   Parallel.For(0,ans.Length,k=>{var a=ans[k];var si=Platz(ref sicht[k],z);var b=Platz(ref bp[k],z);for(int i=0;i<z;i++){var q=b[i]=Auf(a,s.p[i]);si[i]=Sichtbar(mannHaar&&!s.haar&&HautAn(s,i,kopf)?tiefKahl[k]:tief[k],a.w,a.h,q,a.kopf?.003f:.008f);if(bartig&&!s.haar&&si[i]&&!HautAn(s,i,kopf)&&BartDavor(tief[k],tiefKahl[k],a.w,a.h,q))si[i]=false;}});
   karte.Clear();var hatBild=new Vector2[z];var hat=new bool[z];var spaeter=new List<int>();var amRand=new List<int>();var sicherBild=new Vector2[z];var quelle=new int[z];Array.Fill(quelle,-1);
   foreach(var t in s.Teile)for(int i=0;i<t.Length;i+=3){int A=t[i],B=t[i+1],C=t[i+2];var fn=Vector3.Cross(s.p[B]-s.p[A],s.p[C]-s.p[A]);if(fn.sqrMagnitude<1e-16f)continue;fn.Normalize();
    int best=-1;float wert=.05f;bool amKopf=HautAn(s,A,kopf);var vn=s.no[A]+s.no[B]+s.no[C];if(vn.sqrMagnitude>.5f)fn=vn.normalized;if(!amKopf&&!s.haar&&gegend.TryGetValue(Feldlage((s.p[A]+s.p[B]+s.p[C])/3),out var um)&&um.sqrMagnitude>1e-14f){var u=um.normalized;if(Vector3.Dot(u,fn)<0)u=-u;fn=(fn*.35f+u).normalized;}
    for(int runde=amKopf?0:1;runde<2&&best<0;runde++)for(int k=0;k<ans.Length;k++){if(runde==0&&!ans[k].kopf)continue;int da=(sicht[k][A]?1:0)+(sicht[k][B]?1:0)+(sicht[k][C]?1:0);if(da==0)continue;float w=Abs(Vector3.Dot(fn,ans[k].vor))*(da==3?1:da==2?.3f:.1f)*(ans[k].kopf?1.7f:1);if(w>wert){wert=w;best=k;}}
    if(best<0&&!s.haar){if(amKopf){spaeter.Add(A);spaeter.Add(B);spaeter.Add(C);}continue;}
    bool haut=wurzeln!=null&&s.m!=null&&Scheitel(s.p[A])&&wurzeln.Contains(Zelle(s.p[A]))&&wurzeln.Contains(Zelle(s.p[B]))&&wurzeln.Contains(Zelle(s.p[C]));if(haut||s.haar)best=ans.Length;
    // Nur zum Teil zu sehen (Harnisch am Kragenrand): später mit der Farbe der nächsten frei liegenden Stelle, sonst färbte der Kragen ab.
    if(best<ans.Length&&!amKopf&&!(sicht[best][A]&&sicht[best][B]&&sicht[best][C])){amRand.Add(A);amRand.Add(B);amRand.Add(C);amRand.Add(best);continue;}
    // Eine verdeckte Ecke zeigte das Bild dessen, was davor liegt. Sie bekommt die Farbe der nächsten sichtbaren.
    int ersatz=-1;if(best<ans.Length){var si=sicht[best];ersatz=si[A]?A:si[B]?B:C;}
    foreach(int ecke in new[]{A,B,C}){int von=best<ans.Length&&!sicht[best][ecke]?ersatz:ecke;var key=((long)ecke*32+best,von);if(!karte.TryGetValue(key,out int id)){id=e.v.Count;karte.Add(key,id);e.v.Add(s.p[ecke]);e.n.Add(s.no[ecke]);byte hell=(byte)(s.haar?215:s.gehoben!=null&&s.gehoben[s.herkunft!=null?s.herkunft[ecke]:ecke]?200:HautAn(s,ecke,kopf)?255:225);e.c.Add(new Color32(hell,hell,hell,0));
      if(s.haar)e.uv.Add(new Vector2((HaarX+8+(uint)(ecke/40)*2654435761u%(Hellab-16))/(float)Breite,(HaarY+60+ecke*13%150)/(float)Hoehe));else if(haut)e.uv.Add(new Vector2((HaarX+20+(ecke*37)%210)/(float)Breite,(HaarY+30)/(float)Hoehe));else{var a=ans[best];var q=bp[best][von];e.uv.Add(new Vector2((a.x+Clamp(q.x,.6f,a.w-.6f))/Breite,(a.y+Clamp(q.y,.6f,a.h-.6f))/Hoehe));}
      gew.Add(Gewicht(s,ecke));}
     if(best<ans.Length){hat[ecke]=true;hatBild[ecke]=e.uv[id];if(quelle[ecke]<0&&Frei(tief[best],ans[best].w,ans[best].h,bp[best][ecke])){quelle[ecke]=ecke;sicherBild[ecke]=e.uv[id];}}dreiecke.Add(id);}}
   for(int runde=0;runde<10;runde++){bool neu=false;for(int i=0;i<amRand.Count;i+=4){int f=-1;for(int j=0;j<3;j++)if(quelle[amRand[i+j]]>=0)f=amRand[i+j];if(f<0)continue;for(int j=0;j<3;j++){int x=amRand[i+j];if(quelle[x]<0){quelle[x]=quelle[f];sicherBild[x]=sicherBild[f];neu=true;}}}if(!neu)break;}
   for(int i=0;i<amRand.Count;i+=4){int best=amRand[i+3],f=-1;for(int j=0;j<3;j++)if(quelle[amRand[i+j]]>=0){f=amRand[i+j];break;}int offen=sicht[best][amRand[i]]?amRand[i]:sicht[best][amRand[i+1]]?amRand[i+1]:amRand[i+2];
    for(int j=0;j<3;j++){int ecke=amRand[i+j],von=f>=0?quelle[f]:offen;var key=((long)ecke*32+(f>=0?30:best),von);if(!karte.TryGetValue(key,out int id)){id=e.v.Count;karte.Add(key,id);e.v.Add(s.p[ecke]);e.n.Add(s.no[ecke]);e.c.Add(new Color32(225,225,225,0));if(f>=0)e.uv.Add(sicherBild[f]);else{var a=ans[best];var q=bp[best][von];e.uv.Add(new Vector2((a.x+Clamp(q.x,.6f,a.w-.6f))/Breite,(a.y+Clamp(q.y,.6f,a.h-.6f))/Hoehe));}gew.Add(Gewicht(s,ecke));}dreiecke.Add(id);}}
   // Von keiner Seite zu sehen, aber am Rand einer sichtbaren Stelle (Kieferunterseite, Lippeninneres): dunkler schließen statt Loch.
   for(int i=0;i<spaeter.Count;i+=3){int f=hat[spaeter[i]]?0:hat[spaeter[i+1]]?1:hat[spaeter[i+2]]?2:-1;if(f<0)continue;
    for(int j=0;j<3;j++){int ecke=spaeter[i+j],von=hat[ecke]?ecke:spaeter[i+f];var key=((long)ecke*32+31,von);if(!karte.TryGetValue(key,out int id)){id=e.v.Count;karte.Add(key,id);e.v.Add(s.p[ecke]);e.n.Add(s.no[ecke]);byte hell=(byte)(hat[ecke]?230:165);e.c.Add(new Color32(hell,hell,hell,0));e.uv.Add(hatBild[von]);gew.Add(Gewicht(s,ecke));}dreiecke.Add(id);}}
   behalten.Add((s.name,(dreiecke.Count-vorher)/3));}
  if(Ablauf.Test){behalten.Sort((a,b)=>b.n.CompareTo(a.n));var z=new System.Text.StringBuilder("Sammelnetz · "+dreiecke.Count/3000+"k ohne Strähnen: ");for(int i=0;i<behalten.Count&&i<16;i++)z.Append(behalten[i].name+" "+behalten[i].n+", ");e.notiz=z.ToString();}
  // 4. Haar als schmale Bänder
  if(haare!=null){const int P=Haarlese.P;var mitte=gp[kopf]+Vector3.up*.08f;var p=new Vector3[P];
   for(int i=0;i<haare.hell.Count;i++){for(int j=0;j<P;j++)p[j]=Faser(haare.baender[i*P+j]);bool lose=haare.hell[i];int start=e.v.Count;uint los=(uint)i*2654435761u;float u=(HaarX+(lose?Hellab+6+los%(HaarW-Hellab-12):6+los%(Hellab-12)))/(float)Breite;
    for(int j=0;j<P;j++){var t=(p[Min(P-1,j+1)]-p[Max(0,j-1)]).normalized;var aus=Vector3.ProjectOnPlane(p[j]-mitte,t).normalized;var quer=Vector3.Cross(t,aus);float br=(lose?.0016f:.0034f)*(j==P-1?.4f:1.15f);
     for(int h=0;h<2;h++){e.v.Add(p[j]+quer*(h==0?-br:br));e.n.Add(aus);e.c.Add(new Color32(255,255,255,0));e.uv.Add(new Vector2(u,(HaarY+8+(HaarH-16)*j/(P-1f))/Hoehe));gew.Add(new BoneWeight{boneIndex0=kopf,weight0=1});}
     if(j<P-1){int a=start+2*j;dreiecke.Add(a);dreiecke.Add(a+1);dreiecke.Add(a+2);dreiecke.Add(a+1);dreiecke.Add(a+3);dreiecke.Add(a+2);}}}}
  // 5. Bild: Haarfeld malen (rechts die hellen losen Schläfensträhnen) und Ränder nach außen ziehen
  var zuf=new System.Random(7);var tl=ton.linear;float grau=.8f*Clamp01(1-(tl.r+tl.g+tl.b)*1.5f); // blondes Haar hat keine grauen Strähnen
  for(int x=0;x<HaarW;x++){bool lose=x>=Hellab;float f=.6f+.85f*(float)zuf.NextDouble();for(int y=0;y<HaarH;y++){float g=f*(.72f+.36f*y/HaarH);
    // Pigment und der helle Glanz der Schuppenschicht, der dunkles Haar erst braun statt schwarz zeigt
    var c=lose?new Color(Lerp(tl.r*1.4f,.125f,grau),Lerp(tl.g*1.4f,.125f,grau),Lerp(tl.b*1.4f,.13f,grau)):new Color(tl.r*1.15f+.028f,tl.g*1.15f+.022f,tl.b*1.15f+.019f);c=new Color(Clamp01(c.r*g),Clamp01(c.g*g),Clamp01(c.b*g)).gamma;c.a=1;pix[(HaarY+y)*Breite+HaarX+x]=c;}}
  Parallel.For(0,ans.Length,k=>Rand(pix,ans[k]));
  e.dxt=Packen(pix);Gewichte(gew,e);e.t=dreiecke.ToArray();return e;
 }
 // Zwei stärkste Gelenke je Ecke: halb so viel Speicher und Rechenzeit wie vier.
 static void Gewichte(List<BoneWeight> g,Ergebnis e){
  e.wz=new byte[g.Count];var l=new List<BoneWeight1>(g.Count*2);
  for(int i=0;i<g.Count;i++){var b=g[i];int i0=0,i1=0;float w0=-1,w1=-1;void Nimm(int j,float w){if(w<=0)return;if(j==i0&&w0>0){w0+=w;return;}if(j==i1&&w1>0){w1+=w;if(w1>w0){float f=w0;w0=w1;w1=f;int k=i0;i0=i1;i1=k;}return;}if(w>w0){i1=i0;w1=w0;i0=j;w0=w;}else if(w>w1){i1=j;w1=w;}}
   Nimm(b.boneIndex0,b.weight0);Nimm(b.boneIndex1,b.weight1);Nimm(b.boneIndex2,b.weight2);Nimm(b.boneIndex3,b.weight3);
   if(w0<=0){w0=1;i0=0;}if(w1<w0*.02f){e.wz[i]=1;l.Add(new BoneWeight1{boneIndex=i0,weight=1});continue;}
   e.wz[i]=2;float s=w0+w1;l.Add(new BoneWeight1{boneIndex=i0,weight=w0/s});l.Add(new BoneWeight1{boneIndex=i1,weight=w1/s});}
  e.wg=l.ToArray();
 }
 // Kurzes Haar und Bart der Männer: Die Haut darunter rückt bis fast an die Haarspitzen heraus und trägt das aufgenommene Haarbild.
 // So schwebt keine einzelne Strähne über dem Kopf.
 static void Anheben(List<Stueck> l,int kopf,Vector3 mitte,Quaternion zuKopf){
  const float Z=.01f,Hoch=.042f;Vector3Int C(Vector3 p)=>new Vector3Int(FloorToInt(p.x/Z),FloorToInt(p.y/Z),FloorToInt(p.z/Z));
  var haar=new Dictionary<Vector3Int,List<Vector3>>();foreach(var s in l)if(s.haar&&!s.durch)foreach(var p in s.p){var c=C(p);if(!haar.TryGetValue(c,out var x))haar.Add(c,x=new List<Vector3>());x.Add(p);}if(haar.Count==0)return;
  Parallel.ForEach(l,s=>{
   if(s.haar||s.durch||s.m==null)return;int n=s.p.Length;var kn=new int[n];var orte=new Dictionary<Vector3Int,int>();var erste=new List<int>();
   for(int i=0;i<n;i++){kn[i]=-1;if(!HautAn(s,i,kopf))continue;var k=Vector3Int.RoundToInt(s.p[i]*20000);if(!orte.TryGetValue(k,out int o)){orte.Add(k,o=erste.Count);erste.Add(i);}kn[i]=o;}
   if(erste.Count==0)return;var hoch=new float[erste.Count];var richt=new Vector3[erste.Count];for(int i=0;i<n;i++)if(kn[i]>=0)richt[kn[i]]+=s.no[i];var h=new List<float>();var zellen=new HashSet<Vector3Int>();
   for(int o=0;o<hoch.Length;o++){var p=s.p[erste[o]];var d=richt[o]=richt[o].normalized;if(d.sqrMagnitude<.5f)continue;h.Clear();zellen.Clear();
    for(float t=0;t<Hoch;t+=Z){var c=C(p+d*t);for(int x=-1;x<2;x++)for(int y=-1;y<2;y++)for(int z=-1;z<2;z++)zellen.Add(c+new Vector3Int(x,y,z));}
    foreach(var c in zellen)if(haar.TryGetValue(c,out var x))foreach(var q in x){float t=Vector3.Dot(q-p,d);if(t>.0005f&&t<Hoch&&(q-p-d*t).sqrMagnitude<.000064f)h.Add(t);}
    if(h.Count<8)continue;h.Sort();var q0=zuKopf*(p-mitte);hoch[o]=h[(int)(h.Count*.8f)]*(q0.z<.035f||q0.y>.135f?1:.3f);} // im Gesicht nur wenig, sonst quellen die Lippen auf
   for(int runde=0;runde<2;runde++){var su=new float[hoch.Length];var za=new int[hoch.Length];foreach(var t in s.q.teile)for(int i=0;i<t.Length;i++){int a=kn[t[i]],b=kn[t[i%3==2?i-2:i+1]];if(a<0||b<0)continue;su[a]+=hoch[b];za[a]++;su[b]+=hoch[a];za[b]++;}for(int o=0;o<hoch.Length;o++)if(za[o]>0)hoch[o]=.5f*hoch[o]+.5f*su[o]/za[o];}
   s.gehoben=new bool[n];for(int i=0;i<n;i++)if(kn[i]>=0){s.p[i]+=richt[kn[i]]*hoch[kn[i]];s.gehoben[i]=hoch[kn[i]]>.005f;}});
 }
 // Große Dreiecke, die nur zum Teil zu sehen sind (Harnisch unter dem Kragen), in kleinere teilen: Dann endet das Bild an der Kante des Kragens.
 static void Teilen(Stueck s,Ansicht[] ans,float[][] tief,int kopf){
  List<Vector3> p=null,no=null;List<int> her=null;int runde=0;
  for(;runde<2;runde++){
   var P=s.p;var viel=false;var kante=new Dictionary<long,int>();var neu=new int[s.q.teile.Length][];var geteilt=s.eigenTeile??s.q.teile;bool Sicht(int e,int k){var q=Auf(ans[k],P[e]);return Sichtbar(tief[k],ans[k].w,ans[k].h,q,.008f);}
   p=new List<Vector3>(s.p);no=new List<Vector3>(s.no);her=new List<int>(s.herkunft??Reihe(s.p.Length));
   int Mitte(int a,int b){long key=a<b?(long)a<<32|(uint)b:(long)b<<32|(uint)a;if(kante.TryGetValue(key,out int id))return id;id=p.Count;kante.Add(key,id);p.Add((p[a]+p[b])*.5f);no.Add((no[a]+no[b]).normalized);her.Add(her[a]);mitten.Add((a,b));return id;}
   var l=new List<int>();mitten.Clear();int vor=s.p.Length;var marke=new HashSet<long>();long K(int a,int b)=>a<b?(long)a<<32|(uint)b:(long)b<<32|(uint)a;
   foreach(var t in geteilt)for(int i=0;i<t.Length;i+=3){int A=t[i],B=t[i+1],C=t[i+2];float lang=Max((P[A]-P[B]).sqrMagnitude,Max((P[B]-P[C]).sqrMagnitude,(P[C]-P[A]).sqrMagnitude));if(lang<.0012f)continue;
    int ja=0,nein=0;var fn=Vector3.Cross(P[B]-P[A],P[C]-P[A]).normalized;int best=0;float w=-1;for(int k=0;k<8;k++){float d=Vector3.Dot(s.no[A],-ans[k].vor);if(d>w){w=d;best=k;}}
    foreach(int e in new[]{A,B,C})if(Sicht(e,best))ja++;else nein++;if(ja>0&&nein>0){marke.Add(K(A,B));marke.Add(K(B,C));marke.Add(K(C,A));viel=true;}}
   if(!viel)break;
   // Jede markierte Kante bekommt eine Mitte; auch der Nachbar wird entsprechend zerlegt, damit kein Spalt entsteht.
   for(int j=0;j<geteilt.Length;j++){l.Clear();var t=geteilt[j];for(int i=0;i<t.Length;i+=3){int A=t[i],B=t[i+1],C=t[i+2];int ab=marke.Contains(K(A,B))?Mitte(A,B):-1,bc=marke.Contains(K(B,C))?Mitte(B,C):-1,ca=marke.Contains(K(C,A))?Mitte(C,A):-1;void D(int a,int b,int c){l.Add(a);l.Add(b);l.Add(c);}
     int zahl=(ab>=0?1:0)+(bc>=0?1:0)+(ca>=0?1:0);
     if(zahl==0)D(A,B,C);else if(zahl==3){D(A,ab,ca);D(ab,B,bc);D(ca,bc,C);D(ab,bc,ca);}
     else if(zahl==1){if(ab>=0){D(A,ab,C);D(ab,B,C);}else if(bc>=0){D(B,bc,A);D(bc,C,A);}else{D(C,ca,B);D(ca,A,B);}}
     else if(ab<0){D(C,ca,bc);D(A,B,bc);D(A,bc,ca);}else if(bc<0){D(A,ab,ca);D(B,C,ca);D(B,ca,ab);}else{D(B,bc,ab);D(C,A,ab);D(C,ab,bc);}}
    neu[j]=l.ToArray();}
   s.eigenTeile=neu;var alteW=s.weich;if(s.weich==null&&s.m!=null||s.weich!=null){var g=new List<BoneWeight>(vor+mitten.Count);for(int i=0;i<vor;i++)g.Add(Gewicht(s,i));foreach(var (a,b) in mitten)g.Add(Mischen(g[a],g[b]));s.weich=g.ToArray();}
   s.p=p.ToArray();s.no=no.ToArray();s.herkunft=her.ToArray();
  }
 }
 [ThreadStatic] static List<(int,int)> mittenFeld;static List<(int,int)> mitten=>mittenFeld??=new List<(int,int)>();
 static int[] Reihe(int n){var r=new int[n];for(int i=0;i<n;i++)r[i]=i;return r;}
 static BoneWeight Mischen(BoneWeight a,BoneWeight b){
  var d=new Dictionary<int,float>();void N(int j,float w){if(w>0){d.TryGetValue(j,out float x);d[j]=x+w*.5f;}}
  N(a.boneIndex0,a.weight0);N(a.boneIndex1,a.weight1);N(a.boneIndex2,a.weight2);N(a.boneIndex3,a.weight3);N(b.boneIndex0,b.weight0);N(b.boneIndex1,b.weight1);N(b.boneIndex2,b.weight2);N(b.boneIndex3,b.weight3);
  var l=new List<KeyValuePair<int,float>>(d);l.Sort((x,y)=>y.Value.CompareTo(x.Value));var r=new BoneWeight();if(l.Count>0){r.boneIndex0=l[0].Key;r.weight0=l[0].Value;}if(l.Count>1){r.boneIndex1=l[1].Key;r.weight1=l[1].Value;}if(l.Count>2){r.boneIndex2=l[2].Key;r.weight2=l[2].Value;}if(l.Count>3){r.boneIndex3=l[3].Key;r.weight3=l[3].Value;}return r;
 }
 static bool HautAn(Stueck s,int e,int kopf){if(s.m==null)return false;if(s.herkunft!=null)e=s.herkunft[e];int a=s.q.ab[e];for(int i=0;i<s.q.zahl[e];i++)if(s.q.w[a+i].weight>.5f&&s.gelenk[s.q.w[a+i].boneIndex]==kopf)return true;return false;}
 static float Weg(Vector3 p,Vector3 a,Vector3 b){var ab=b-a;return (p-a-ab*Clamp01(Vector3.Dot(p-a,ab)/Max(1e-8f,ab.sqrMagnitude))).magnitude;}
 // Teile ohne eigenes Gelenk (Beinschienen, Schulterstücke, Röcke): das nächste Körperteil. Große Tücher verteilen sich weich.
 static void Zuordnen(Stueck s,List<(int j,Vector3 a,Vector3 b)> st){
  int Nah(Vector3 p){int b=st[0].j;float w=1e9f;foreach(var x in st){float d=Weg(p,x.a,x.b);if(d<w){w=d;b=x.j;}}return b;}
  if(s.m!=null){for(int i=0;i<s.gelenk.Length;i++){if(s.gelenk[i]>=0)continue;Vector3 sum=default;float g=0;for(int e=0;e<s.p.Length;e++){int a=s.q.ab[e];for(int k=0;k<s.q.zahl[e];k++){var w=s.q.w[a+k];if(w.boneIndex==i){sum+=s.p[e]*w.weight;g+=w.weight;}}}s.gelenk[i]=g>0?Nah(sum/g):st[0].j;}return;}
  if(s.starrGelenk>=0)return;Vector3 lo=s.p[0],hi=lo,m=default;foreach(var p in s.p){lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);m+=p;}
  float huefte=st[0].a.y;if((hi-lo).y>.30f&&(hi-lo).x>.30f&&lo.y<huefte-.15f)s.frei=true;s.starrGelenk=Nah(m/s.p.Length);if(!s.frei)return;
  s.weich=new BoneWeight[s.p.Length];
  for(int e=0;e<s.p.Length;e++){int i0=0,i1=0;float w0=0,w1=0;for(int q=0;q<st.Count;q++){var x=st[q];if(q>5&&(q-6)%6<3)continue;float d=Weg(s.p[e],x.a,x.b);float w=1/(d*d*d*d+1e-6f);if(w>w0){i1=i0;w1=w0;i0=x.j;w0=w;}else if(w>w1){i1=x.j;w1=w;}}s.weich[e]=new BoneWeight{boneIndex0=i0,weight0=w0/(w0+w1),boneIndex1=i1,weight1=w1/(w0+w1)};}
 }
 // Fernfassungen, die neben der Nahfassung liegen (LODGroup), nicht doppelt aufnehmen.
 static bool Grobbild(Renderer r){var g=r.GetComponentInParent<LODGroup>();if(!g)return false;var l=g.GetLODs();int soll=Min(1,l.Length-1);foreach(var x in l[soll].renderers)if(x==r)return false;return true;}
 // Blocktextur DXT1 samt Verkleinerungen: ein Achtel des Speichers, gerechnet neben dem Hauptfaden.
 static byte[] Packen(Color32[] p){
  klein??=new Color32[8][];int w=Breite,h=Hoehe,ges=0;for(int i=0;i<8;i++)ges+=(Max(1,w>>i)+3)/4*((Max(1,h>>i)+3)/4)*8;var aus=new byte[ges];int start=0;
  for(int mip=0;mip<8;mip++){int bw=(w+3)/4,bh=(h+3)/4,ab=start,W=w,H=h;var q=p;
   Parallel.For(0,bh,by=>{var c=new Color32[16];for(int bx=0;bx<bw;bx++){int r0=255,g0=255,b0=255,r1=0,g1=0,b1=0;
     for(int i=0;i<16;i++){var x=c[i]=q[Min(H-1,by*4+i/4)*W+Min(W-1,bx*4+i%4)];r0=Min(r0,x.r);g0=Min(g0,x.g);b0=Min(b0,x.b);r1=Max(r1,x.r);g1=Max(g1,x.g);b1=Max(b1,x.b);}
     // Diagonale des Farbquaders, die zum Verlauf passt
     int mr=(r0+r1)/2,mg=(g0+g1)/2,mb=(b0+b1)/2,cr=0,cb=0;foreach(var x in c){cr+=(x.r-mr)*(x.g-mg);cb+=(x.b-mb)*(x.g-mg);}if(cr<0){int t=r0;r0=r1;r1=t;}if(cb<0){int t=b0;b0=b1;b1=t;}
     int A=(r1*31+127)/255<<11|(g1*63+127)/255<<5|(b1*31+127)/255,B=(r0*31+127)/255<<11|(g0*63+127)/255<<5|(b0*31+127)/255;if(A<B){int t=A;A=B;B=t;t=r0;r0=r1;r1=t;t=g0;g0=g1;g1=t;t=b0;b0=b1;b1=t;}
     uint bits=0;if(A!=B){int dr=r1-r0,dg=g1-g0,db=b1-b0;float l=1f/Max(1,dr*dr+dg*dg+db*db);for(int i=0;i<16;i++){float t=((c[i].r-r0)*dr+(c[i].g-g0)*dg+(c[i].b-b0)*db)*l;bits|=(t>.833f?0u:t>.5f?2u:t>.167f?3u:1u)<<(2*i);}}
     int o=ab+(by*bw+bx)*8;aus[o]=(byte)A;aus[o+1]=(byte)(A>>8);aus[o+2]=(byte)B;aus[o+3]=(byte)(B>>8);aus[o+4]=(byte)bits;aus[o+5]=(byte)(bits>>8);aus[o+6]=(byte)(bits>>16);aus[o+7]=(byte)(bits>>24);}});
   start+=bw*bh*8;int nw=Max(1,w/2),nh=Max(1,h/2);var n=klein[mip]??=new Color32[nw*nh];for(int y=0;y<nh;y++)for(int x=0;x<nw;x++){var a=q[2*y*W+2*x];var b=q[2*y*W+2*x+1];var d=q[(2*y+1)*W+2*x];var f=q[(2*y+1)*W+2*x+1];n[y*nw+x]=new Color32((byte)((a.r+b.r+d.r+f.r)/4),(byte)((a.g+b.g+d.g+f.g)/4),(byte)((a.b+b.b+d.b+f.b)/4),255);}p=n;w=nw;h=nh;}
  return aus;
 }
 static Vector3 Auf(Ansicht a,Vector3 p){p-=a.mitte;return new Vector3((Vector3.Dot(p,a.rechts)/a.hw*.5f+.5f)*a.w,(Vector3.Dot(p,a.hoch)/a.hh*.5f+.5f)*a.h,Vector3.Dot(p,a.vor));}
 static bool Sichtbar(float[] d,int w,int h,Vector3 q,float spiel){int x=(int)q.x,y=(int)q.y;if(q.x<1||q.y<1||x>=w-1||y>=h-1)return false;
  // Der nächste Nachbar entscheidet, sonst verlöre jede Kante ihr eigenes Bild.
  float m=Max(d[y*w+x],Max(Max(d[y*w+x-1],d[y*w+x+1]),Max(d[y*w-w+x],d[y*w+w+x])));return q.z<=(m>1e8f?d[y*w+x]>1e8f?1e9f:d[y*w+x]+spiel*2:d[y*w+x]+spiel);}
 // Zwischen den Strähnen eines langen Barts blickt Stoff durch, das Bild daneben zeigt aber Haar. Solcher Stoff nimmt die Farbe der nächsten freien Stelle, sonst trüge das Hemd den Bart aufgedruckt.
 static bool BartDavor(float[] mit,float[] ohne,int w,int h,Vector3 q){int x=(int)q.x,y=(int)q.y;for(int v=-6;v<7;v+=2)for(int u=-6;u<7;u+=2){int i=x+u,j=y+v;if(i<0||j<0||i>=w||j>=h)continue;if(mit[j*w+i]<ohne[j*w+i]-.004f)return true;}return false;}
 // Im Umkreis von zwei Bildpunkten liegt nichts davor.
 static bool Frei(float[] d,int w,int h,Vector3 q){int x=(int)q.x,y=(int)q.y;if(x<2||y<2||x>=w-2||y>=h-2)return false;for(int v=-2;v<3;v+=2)for(int u=-2;u<3;u+=2)if(d[(y+v)*w+x+u]<q.z-.009f)return false;return true;}
 static void Male(float[] d,int w,int h,Vector3 a,Vector3 b,Vector3 c){
  int x0=Max(0,FloorToInt(Min(a.x,Min(b.x,c.x)))),x1=Min(w-1,CeilToInt(Max(a.x,Max(b.x,c.x)))),y0=Max(0,FloorToInt(Min(a.y,Min(b.y,c.y)))),y1=Min(h-1,CeilToInt(Max(a.y,Max(b.y,c.y))));if(x0>x1||y0>y1)return;
  float det=(b.x-a.x)*(c.y-a.y)-(c.x-a.x)*(b.y-a.y);if(Abs(det)<1e-9f)return;det=1/det;
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){float px=x+.5f-a.x,py=y+.5f-a.y;float u=(px*(c.y-a.y)-(c.x-a.x)*py)*det,v=((b.x-a.x)*py-px*(b.y-a.y))*det;if(u<0||v<0||u+v>1)continue;float z=a.z+u*(b.z-a.z)+v*(c.z-a.z);int i=y*w+x;if(z<d[i])d[i]=z;}
 }
 static BoneWeight Gewicht(Stueck s,int e){
  if(s.weich!=null)return s.weich[e];if(s.m==null)return new BoneWeight{boneIndex0=s.starrGelenk,weight0=1};var b=new BoneWeight();int a=s.q.ab[e],n=Min(4,(int)s.q.zahl[e]);float sum=0;for(int i=0;i<n;i++)sum+=s.q.w[a+i].weight;if(sum<=0){b.weight0=1;return b;}
  for(int i=0;i<n;i++){int g=s.gelenk[s.q.w[a+i].boneIndex];float w=s.q.w[a+i].weight/sum;if(i==0){b.boneIndex0=g;b.weight0=w;}else if(i==1){b.boneIndex1=g;b.weight1=w;}else if(i==2){b.boneIndex2=g;b.weight2=w;}else{b.boneIndex3=g;b.weight3=w;}}return b;
 }
 static void Rand(Color32[] p,Ansicht a){
  var da=new byte[a.w*a.h];for(int y=0;y<a.h;y++)for(int x=0;x<a.w;x++){ref var c=ref p[(a.y+y)*Breite+a.x+x];if(c.r+c.g+c.b+c.a>0){da[y*a.w+x]=1;c.a=255;}}
  for(int r=2;r<14;r++)for(int y=0;y<a.h;y++)for(int x=0;x<a.w;x++){if(da[y*a.w+x]!=0)continue;int R=0,G=0,B=0,n=0;
   for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int u=x+dx,v=y+dy;if(u<0||v<0||u>=a.w||v>=a.h)continue;byte q=da[v*a.w+u];if(q==0||q>=r)continue;var c=p[(a.y+v)*Breite+a.x+u];R+=c.r;G+=c.g;B+=c.b;n++;}
   if(n==0)continue;da[y*a.w+x]=(byte)r;p[(a.y+y)*Breite+a.x+x]=new Color32((byte)(R/n),(byte)(G/n),(byte)(B/n),(byte)(r<5?255:0));}
 }
}
// Lage aller Körperteile einer geformten Figur in einem Augenblick; rechnet wie Formfeld.Lokal, aber ohne Unity.
public sealed class Formkopie {
 readonly Matrix4x4[] teil;readonly Vector4[] A,B;readonly float boden,grund;
 internal Formkopie(Matrix4x4[] t,Vector4[] a,Vector4[] b,float bo,float g){teil=(Matrix4x4[])t.Clone();A=(Vector4[])a.Clone();B=(Vector4[])b.Clone();boden=bo;grund=g;}
 public Vector3 Punkt(Vector3 q){
  Vector3 sum=default;float ges=0;
  for(int i=0;i<teil.Length;i++){Vector3 a=A[i],ab=(Vector3)B[i]-a,d=q-a;d-=ab*Clamp01(Vector3.Dot(d,ab)*B[i].w);float k=A[i].w/(d.sqrMagnitude+.00002f);k=k*k*k;sum+=k*teil[i].MultiplyPoint3x4(q);ges+=k;}
  sum/=ges;sum.y=Lerp(sum.y,q.y,boden*(1-SmoothStep(0,1,(q.y-grund)/.05f)));return sum;
 }
}
public sealed partial class Skelett {
 // Haltung und laufender Übergang eines anderen Körpers derselben Person, damit beim Tauschen nichts springt.
 internal void Uebernehmen(Skelett a){
  if(a==this||a.stelle.Length!=stelle.Length)return;Array.Copy(a.stelle,stelle,stelle.Length);Array.Copy(a.drehung,drehung,drehung.Length);Array.Copy(a.vorher,vorher,vorher.Length);Array.Copy(a.vorherQ,vorherQ,vorherQ.Length);
  Array.Copy(a.formen,formen,formen.Length);Array.Copy(a.vorherF,vorherF,vorherF.Length);name=a.name;nachlauf=a.nachlauf;blend=a.blend;vorherY=a.vorherY;hoehe=a.hoehe;t=a.t;
 }
 // Nur die Bewegung, ohne eigene Gelenke im Bild (Sammelfigur).
 internal Skelett(Mass m){
  mass=m;int n=m.names.Length;kopf=m.nr["head"];becken=m.nr["pelvis"];gelenke=new Transform[n];drehung=new Quaternion[n];achsen=new Quaternion[n];stelle=new Vector3[n];vorher=new Vector3[n];vorherQ=new Quaternion[n];
  for(int j=0;j<n;j++){stelle[j]=Daten.V(m.rest,j*3);achsen[j]=drehung[j]=Quaternion.identity;}kleid=Array.Empty<SkinnedMeshRenderer>();
 }
}
// Steht statt des vollen Körpers im Bild: dieselben Bewegungen, ein Netz, ein Stoff.
public sealed class Sammelfigur:IDisposable {
 internal static bool immer; // Proben zeichnen selbst, dort gilt keine Figur als sichtbar
 public readonly Sammelnetz form;readonly GameObject o;readonly Transform[] g;readonly Skelett r;readonly SkinnedMeshRenderer bild;float rest;readonly int versatz;static int zahl;
 public Sammelfigur(Transform eltern,Sammelnetz n){
  form=n;versatz=zahl++;r=new Skelett(n.mass);o=new GameObject("Sammelfigur");o.transform.SetParent(eltern,false);o.layer=eltern.gameObject.layer;g=new Transform[n.bind.Length];
  for(int i=0;i<g.Length;i++){g[i]=new GameObject(n.mass.names[i]).transform;g[i].SetParent(o.transform,false);}
  bild=o.AddComponent<SkinnedMeshRenderer>();bild.sharedMesh=n.netz;bild.sharedMaterial=n.stoff;bild.bones=g;bild.rootBone=g[r.becken];bild.localBounds=new Bounds(Vector3.zero,Vector3.one*2.6f);bild.updateWhenOffscreen=false;bild.quality=SkinQuality.Bone2;
  bild.lightProbeUsage=LightProbeUsage.Off;bild.reflectionProbeUsage=ReflectionProbeUsage.Off;bild.shadowCastingMode=ShadowCastingMode.On;
  foreach(var b in n.beiwerk){var t=new GameObject("Waffe"){layer=o.layer};t.transform.SetParent(g[b.gelenk],false);t.transform.localPosition=b.lage.GetColumn(3);t.transform.localRotation=b.lage.rotation;t.transform.localScale=b.lage.lossyScale;t.AddComponent<MeshFilter>().sharedMesh=b.netz;var w=t.AddComponent<MeshRenderer>();w.sharedMaterials=b.stoff;if(b.werte!=null)w.SetPropertyBlock(b.werte);w.lightProbeUsage=LightProbeUsage.Off;w.reflectionProbeUsage=ReflectionProbeUsage.Off;}
 }
 internal Skelett Rig=>r;
 internal Action<Skelett,float,float> Haltung;float steht=1,uhr; // eigene Ruhehaltung der Person
 // Weit weg oder außer Sicht seltener: Die Zeit läuft weiter, nur die Gelenke werden seltener gesetzt.
 public void Tick(string pose,float zeit,float dt,bool schleife,float dauer,float abstand){
  rest+=dt;int takt=immer?1:!bild.isVisible?6:abstand>30?3:abstand>16?2:1;if(takt>1&&(Time.frameCount+versatz)%takt!=0&&rest<.2f)return;
  r.Probe(pose,zeit,rest,schleife,dauer);if(Haltung!=null){steht=MoveTowards(steht,pose=="ruhe"?1:0,rest/.35f);uhr+=rest;Haltung(r,SmoothStep(0,1,steht),uhr);}rest=0;var v=form.versatz;var s=r.stelle;var d=r.drehung;var p=ort;
  foreach(int i in r.mass.folge){int e=r.mass.parent[i];Vector3 x;
   if(e<0){x=s[i]+Vector3.up*r.hoehe;if(i!=r.becken)x=v[i]+(x-x);}
   else x=p[e]+d[e]*v[i];
   if(i==r.becken){x=s[i]+Vector3.up*r.hoehe;x.y=form.becken1+(x.y-form.becken0)*form.bein;}
   p[i]=x;g[i].SetLocalPositionAndRotation(x,d[i]);}
 }
 Vector3[] ort=>orte??=new Vector3[g.Length];Vector3[] orte;
 public void Dispose(){if(o)UnityEngine.Object.Destroy(o);}
}
}
