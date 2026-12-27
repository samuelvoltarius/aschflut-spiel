using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Muster: der neue Grundkörper von figurenbau an den Gelenken eines heutigen Darstellers. Bewegung, Werkzeug, Handgriffe und
// Formfeld bleiben, nur das Bild wird getauscht. Liest den Übergabesatz (stufe0 bis 3, karten, stoffe.txt) von der Platte.
// Noch nicht im Spiel eingeschaltet: Der Satz ist über 280 MB groß und gehört vor dem Einbau in die Unity-Ablage.
internal sealed class NeuerMann:IDisposable {
 sealed class Netz {public string name,stoff;public string[] gelenke;public Mesh m;}
 static readonly Dictionary<string,List<Netz>> saetze=new Dictionary<string,List<Netz>>();static readonly Dictionary<string,Material> stoffe=new Dictionary<string,Material>();static readonly Dictionary<string,Texture2D> karten=new Dictionary<string,Texture2D>();
 public static long Kartenspeicher{get{long n=0;foreach(var t in karten.Values)n+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);return n;}}
 sealed class Stufe {public GameObject wurzel;public FalkBlick blick;}
 readonly Stufe[] stufen=new Stufe[4];readonly List<Renderer> aus=new List<Renderer>();readonly Transform modell;
 public int Aktiv{get;private set;}=-1;
 // hut: der Filzhut des Nachbarn. Weitere Köpfe kommen mit den sechs Dorfleuten.
 public NeuerMann(string ordner,Transform figur,bool hut,int von=1,int bis=3){
  SkinnedMeshRenderer wams=null;foreach(var r in figur.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Wams_Hose_Stiefel")wams=r;
  if(!wams)throw new InvalidOperationException("Neuer Mann braucht das Rig der VierteFigur");modell=wams.transform.parent;
  var bein=new Dictionary<string,Transform>();foreach(var b in wams.bones)if(b)bein[b.name]=b;
  for(int s=von;s<=bis;s++){
   var o=new GameObject("Neuer Mann "+s);o.layer=wams.gameObject.layer;o.transform.SetParent(modell,false);o.SetActive(false);
   foreach(var n in Satz(ordner,s)){
    if(n.gelenke.Length<2||!hut&&n.name=="hut"||n.stoff=="Hornhaut"||n.stoff=="Traenenfilm")continue; // der Stab bleibt das Werkzeug der Tracht; klare Schichten des Auges fehlen im alten Licht
    var t=new GameObject(n.name);t.layer=o.layer;t.transform.SetParent(o.transform,false);var r=t.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=n.m;
    r.bones=Array.ConvertAll(n.gelenke,g=>bein.TryGetValue(g,out var b)?b:bein["pelvis"]);r.rootBone=bein["pelvis"];r.sharedMaterial=Eigen(ordner,n.stoff);r.quality=SkinQuality.Bone4;r.updateWhenOffscreen=true;
   }
   stufen[s]=new Stufe{wurzel=o,blick=Formen(o)?new FalkBlick(o):null};
  }
  foreach(var r in modell.GetComponentsInChildren<Renderer>(true))if(r.enabled&&!r.transform.parent.name.StartsWith("Neuer Mann")){r.enabled=false;aus.Add(r);}
 }
 // Formfeld schreibt die Platznummer der Person ins Material. Gemeinsame Materialien gäben allen den Körper des Letzten.
 readonly Dictionary<string,Material> eigene=new Dictionary<string,Material>();
 Material Eigen(string ordner,string name){if(!eigene.TryGetValue(name,out var m))eigene.Add(name,m=new Material(Stoff(ordner,name)){hideFlags=HideFlags.DontSave});return m;}
 // Stufe 3 ist für die Ferne und hat keine Mimik.
 static bool Formen(GameObject o){foreach(var r in o.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Gesicht_und_Haende"||r.name.StartsWith("Iris_"))if(r.sharedMesh.blendShapeCount==0)return false;return true;}
 // Nach der Pose aufrufen. weit: Abstand zur Kamera in m.
 public void Tick(float t,float weit){int s=weit<2.6f?1:weit<9?2:3;while(s<3&&stufen[s]==null)s++;while(s>0&&stufen[s]==null)s--;Zeige(s);stufen[s].blick?.Tick(t);}
 public void Zeige(int s){if(Aktiv==s)return;if(Aktiv>=0)stufen[Aktiv].wurzel.SetActive(false);Aktiv=s;stufen[s].wurzel.SetActive(true);}
 public void Dispose(){foreach(var s in stufen)if(s!=null&&s.wurzel){s.wurzel.SetActive(false);UnityEngine.Object.Destroy(s.wurzel);}foreach(var r in aus)if(r)r.enabled=true;aus.Clear();foreach(var m in eigene.Values)UnityEngine.Object.Destroy(m);eigene.Clear();}
 // ---- Einlesen, Aufbau wie Austausch-menschen/MenschAbspieler.cs ----
 static Vector3 V(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
 static Vector4 W(BinaryReader b)=>new Vector4(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
 static List<Netz> Satz(string ordner,int stufe){
  string d=Path.Combine(ordner,"stufe"+stufe);if(saetze.TryGetValue(d,out var l))return l;l=new List<Netz>();var gelenke=new List<string>();var uhr=System.Diagnostics.Stopwatch.StartNew();int dreiecke=0;
  foreach(var z in File.ReadAllLines(Path.Combine(d,"mensch.txt"))){
   var w=z.Split(' ');
   if(z.StartsWith("gelenk "))gelenke.Add(z.Substring(z.IndexOf(' ',7)+1));
   else if(z.StartsWith("teil "))l.Add(new Netz{name=z.Split(new[]{" | "},StringSplitOptions.None)[3]});
   else if(z.StartsWith("knochen "))l[int.Parse(w[1])].gelenke=Array.ConvertAll(w[2..],x=>int.TryParse(x,out int k)&&k>=0?gelenke[k]:"");
   else if(z.StartsWith("stoff "))l[int.Parse(w[1])].stoff??=z.Split(new[]{" | "},StringSplitOptions.None)[1];
  }
  for(int i=0;i<l.Count;i++){using(var b=new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(d,"netz-"+i.ToString("D2")+".bin")))))l[i].m=Lies(b,l[i].name);dreiecke+=l[i].m.triangles.Length/3;}
  saetze.Add(d,l);Ablauf.Log($"Neuer Mann Stufe {stufe}: {l.Count} Teile, {dreiecke} Dreiecke, gelesen in {uhr.ElapsedMilliseconds} ms");return l;
 }
 static Mesh Lies(BinaryReader b,string name){
  if(b.ReadInt32()!=0x31534e4d)throw new InvalidDataException("Netz "+name);int n=b.ReadInt32();var m=new Mesh{name="Neuer Mann "+name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,hideFlags=HideFlags.DontSave};
  var p=new Vector3[n];for(int i=0;i<n;i++)p[i]=V(b);m.vertices=p;bool normal=b.ReadBoolean();if(normal){for(int i=0;i<n;i++)p[i]=V(b);m.normals=p;}
  for(int k=0;k<4;k++)if(b.ReadBoolean()){var u=new List<Vector4>(n);for(int i=0;i<n;i++)u.Add(W(b));m.SetUVs(k,u);}
  if(b.ReadBoolean())for(int i=0;i<n;i++)W(b);
  if(b.ReadBoolean()){var w=new BoneWeight[n];for(int i=0;i<n;i++)w[i]=new BoneWeight{boneIndex0=b.ReadInt16(),boneIndex1=b.ReadInt16(),boneIndex2=b.ReadInt16(),boneIndex3=b.ReadInt16(),weight0=b.ReadSingle(),weight1=b.ReadSingle(),weight2=b.ReadSingle(),weight3=b.ReadSingle()};m.boneWeights=w;
   var bp=new Matrix4x4[b.ReadInt32()];for(int i=0;i<bp.Length;i++){bp[i]=Matrix4x4.identity;for(int j=0;j<3;j++)bp[i].SetRow(j,W(b));}m.bindposes=bp;}
  m.subMeshCount=b.ReadInt32();for(int s=0;s<m.subMeshCount;s++){var d=new int[b.ReadInt32()];for(int i=0;i<d.Length;i++)d[i]=b.ReadInt32();m.SetTriangles(d,s,false);}
  int formen=b.ReadInt32();for(int f=0;f<formen;f++){string form=b.ReadString();var dp=new Vector3[n];var dn=new Vector3[n];int z=b.ReadInt32();for(int i=0;i<z;i++){int k=b.ReadInt32();dp[k]=V(b);dn[k]=V(b);}m.AddBlendShapeFrame(form,100,dp,dn,null);}
  if(!normal)m.RecalculateNormals();m.RecalculateBounds();return m;
 }
 static Texture2D Karte(string ordner,string name,bool farbe){
  if(karten.TryGetValue(name,out var t))return t;string d=Path.Combine(ordner,"karten",name+".png");if(!File.Exists(d))return null;
  t=new Texture2D(2,2,TextureFormat.RGBA32,true,!farbe){name=name,anisoLevel=4,hideFlags=HideFlags.DontSave};t.LoadImage(File.ReadAllBytes(d),false);t.Compress(true);t.Apply(false,true);karten.Add(name,t);return t;
 }
 static Material Stoff(string ordner,string name){
  if(stoffe.TryGetValue(name,out var m))return m;
  // stoffe.txt: Stoffname | Karten | Feinkarte | Kachelung
  string karte=null,fein=null;float kachel=0;
  foreach(var z in File.ReadAllLines(Path.Combine(ordner,"stoffe.txt"))){var f=z.Split('|');if(f.Length<4||f[0].Trim()!=name)continue;karte=f[1].Trim().Split(' ',',')[0];fein=f[2].Trim();float.TryParse(f[3].Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out kachel);break;}
  if(karte==null)throw new InvalidDataException("Stoff "+name);bool haar=name=="Haar";m=new Material(Daten.Effekt(haar?"Menschhaar":"Mensch")){name="Neuer Mann · "+name,hideFlags=HideFlags.DontSave};
  int u=karte.LastIndexOf('_');string basis=u>0?karte.Substring(0,u):karte;
  void Setze(string wo,string art,bool farbe){var t=Karte(ordner,basis+"_"+art,farbe);if(t)m.SetTexture(wo,t);}
  Setze("_Karte","c",true);Setze("_Relief","n",false);
  if(!haar){Setze("_Maske","m",false);if(!m.GetTexture("_Maske"))m.SetFloat("_Glatt",name=="Auge"?.82f:.4f);if(kachel>0){m.SetTexture("_Fein",Karte(ordner,fein,false));m.SetFloat("_FeinKachel",kachel);}m.SetFloat("_Haut",name.StartsWith("Haut")?1:0);m.SetFloat("_Auge",name=="Auge"?1:0);}
  if(name=="Leinen Hemd")m.SetColor("_Farbe",new Color(.64f,.61f,.55f)); // das Licht im Dorf ist heller als im Studio: ungebleichtes Leinen
  stoffe.Add(name,m);return m;
 }
}
}
