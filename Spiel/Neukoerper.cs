using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Aschflut {
// Prüfhilfe --neukoerper ORDNER (z. B. Austausch-menschen/nachbar-neu/stufe1): hängt ein Netz von figurenbau an das lebende Skelett der Person
// und blendet das alte Netz aus. So zeigen Haltung, Mimik und Kampfbewegung sofort, ob der neue Körper dazu passt.
// Nur für Prüfbilder: Farbe und Relief ohne die feinen Stoffe. Haar, Bart und Wimpern erscheinen nur mit --haarbuendel DATEI (Paket mit Haarkarte.shader).
sealed class Neukoerper:IDisposable {
 readonly List<UnityEngine.Object> meins=new List<UnityEngine.Object>();readonly List<Renderer> alte=new List<Renderer>();
 readonly List<(SkinnedMeshRenderer neu,int a,SkinnedMeshRenderer alt,int b)> formen=new List<(SkinnedMeshRenderer,int,SkinnedMeshRenderer,int)>();
 public string Fehlend="",Masse="";public int Formen=>formen.Count;public readonly Muskelspiel muskeln=new Muskelspiel();public int Dreiecke;
 static readonly Dictionary<string,(string karte,float glatt)> Stoffe=new Dictionary<string,(string,float)>{{"Haut Kopf",("kopf",.45f)},{"Haut Hand",("hand",.4f)},{"Auge",("auge",.6f)},{"Zaehne",("zahn",.5f)},{"Filz Hut",("hut",.15f)},{"Wolle Kragen",("tuch",.12f)},{"Leinen Hemd",("hemd",.15f)},{"Leder Guertel",("guertel",.4f)},{"Wolle Hose",("hose",.12f)},{"Leder Stiefel",("stiefel",.35f)}};
 // Knochen und Bindelage je Gelenk: Daran hängt die Kleidung der Klassen (Klassenkleid). Kleid: was sie ersetzt.
 public readonly Dictionary<string,Klassenkleid.Bindung> bindung=new Dictionary<string,Klassenkleid.Bindung>();readonly List<Renderer> kleid=new List<Renderer>();
 static readonly HashSet<string> Kleidstoffe=new HashSet<string>{"Filz Hut","Wolle Kragen","Leinen Hemd","Leder Guertel","Wolle Hose","Leder Stiefel"};
 public void Kleid(bool an){foreach(var x in kleid)x.enabled=an;}
 static Vector3 V(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
 public Neukoerper(Skelett r,Transform person,string ordner){
  var alt=new List<SkinnedMeshRenderer>();foreach(var x in person.GetComponentsInChildren<Renderer>(true)){alte.Add(x);if(x is SkinnedMeshRenderer s&&s.sharedMesh)alt.Add(s);}
  // Es gibt zwei Gelenksätze gleichen Namens mit verschiedenem Maßstab. Richtig sind die, an denen das alte Gesicht hängt.
  var satz=new Dictionary<string,Transform>();foreach(bool gesicht in new[]{true,false})foreach(var x in alt)if(x.name=="Gesicht_und_Haende"==gesicht)foreach(var k in x.bones)if(k&&!satz.ContainsKey(k.name))satz.Add(k.name,k);
  var gelenke=new List<Transform>();var teile=new List<(string name,int nr,bool haut,int[] knochen,string stoff)>();var knochen=new Dictionary<int,int[]>();var stoff=new Dictionary<int,string>();var kopf=new List<string[]>();
  foreach(var z in File.ReadAllLines(Path.Combine(ordner,"mensch.txt"))){
   var w=z.Split(' ');var f=z.Split(new[]{" | "},StringSplitOptions.None);
   if(z.StartsWith("gelenk ")){string name=z.Substring(z.IndexOf(' ',7)+1);gelenke.Add(satz.TryGetValue(name,out var k)?k:Finde(person,name));}
   else if(z.StartsWith("teil "))kopf.Add(f);
   else if(z.StartsWith("knochen ")){var k=new int[w.Length-2];for(int i=0;i<k.Length;i++)k[i]=int.Parse(w[i+2]);knochen[int.Parse(w[1])]=k;}
   else if(z.StartsWith("stoff "))stoff[int.Parse(w[1])]=f[1];
  }
  var mat=new Dictionary<string,Material>();string karten=Path.Combine(Path.GetDirectoryName(ordner.TrimEnd('/','\\')),"karten");
  for(int t=0;t<kopf.Count;t++){
   if(!stoff.TryGetValue(t,out var st))continue;bool haar=st=="Haar"||st=="Wimpern";if(haar&&!Haarshader())continue;(string karte,float glatt) was=("haar",.3f);if(!haar&&!Stoffe.TryGetValue(st,out was))continue;
   if(!mat.TryGetValue(st,out var m)){
    m=new Material(haar?Haarshader():Daten.Effekt("Kammer")){name="Neu · "+st};meins.Add(m);mat[st]=m;if(haar)Haarstoff(m,st=="Haar",karten);else m.SetVector("_Param",new Vector4(0,1-was.glatt,0,1));
    foreach(var (endung,feld) in new[]{("_c","_MainTex"),("_n","_Bump")}){string p=Path.Combine(karten,was.karte+endung+".png");if(!File.Exists(p))continue;var x=new Texture2D(2,2,TextureFormat.RGBA32,true,endung=="_n");x.LoadImage(File.ReadAllBytes(p));x.anisoLevel=8;m.SetTexture(feld,x);meins.Add(x);}
   }
   using var b=new BinaryReader(File.OpenRead(Path.Combine(ordner,"netz-"+t.ToString("D2")+".bin")));b.ReadInt32();int n=b.ReadInt32();
   var netz=new Mesh{name="Neu · "+kopf[t][3],indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};meins.Add(netz);Vector3[] Reihe(){var q=new Vector3[n];for(int i=0;i<n;i++)q[i]=V(b);return q;}
   netz.vertices=Reihe();if(b.ReadBoolean())netz.normals=Reihe();
   for(int k=0;k<4;k++)if(b.ReadBoolean()){var l=new List<Vector4>(n);for(int i=0;i<n;i++)l.Add(new Vector4(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle()));netz.SetUVs(k,l);}
   if(b.ReadBoolean())b.ReadBytes(n*16);if(!b.ReadBoolean())continue;
   var g=new BoneWeight[n];for(int i=0;i<n;i++)g[i]=new BoneWeight{boneIndex0=b.ReadInt16(),boneIndex1=b.ReadInt16(),boneIndex2=b.ReadInt16(),boneIndex3=b.ReadInt16(),weight0=b.ReadSingle(),weight1=b.ReadSingle(),weight2=b.ReadSingle(),weight3=b.ReadSingle()};netz.boneWeights=g;
   var bind=new Matrix4x4[b.ReadInt32()];for(int i=0;i<bind.Length;i++){bind[i]=Matrix4x4.identity;for(int y=0;y<3;y++)for(int x=0;x<4;x++)bind[i][y,x]=b.ReadSingle();}netz.bindposes=bind;
   netz.subMeshCount=b.ReadInt32();for(int s=0;s<netz.subMeshCount;s++){var d=new int[b.ReadInt32()];for(int i=0;i<d.Length;i++)d[i]=b.ReadInt32();netz.SetTriangles(d,s,false);Dreiecke+=d.Length/3;}
   int zahl=b.ReadInt32();for(int f=0;f<zahl;f++){string name=b.ReadString();var dp=new Vector3[n];var dn=new Vector3[n];int z=b.ReadInt32();for(int i=0;i<z;i++){int k=b.ReadInt32();dp[k]=V(b);dn[k]=V(b);}netz.AddBlendShapeFrame(name,100,dp,dn,null);}
   netz.RecalculateBounds();netz.RecalculateTangents();
   var o=new GameObject(netz.name){layer=r.pivot.gameObject.layer};o.transform.SetParent(person,false);meins.Add(o);var neu=o.AddComponent<SkinnedMeshRenderer>();neu.sharedMesh=netz;neu.updateWhenOffscreen=true;neu.sharedMaterial=m;muskeln.Binde(neu);
   var kn=knochen[t];var bones=new Transform[kn.Length];for(int i=0;i<bones.Length;i++){bones[i]=kn[i]<0?null:gelenke[kn[i]];if(!bones[i])Fehlend+=kopf[t][3]+":"+i+" ";}neu.bones=bones;if(t==0)Masse="Kopfgelenk "+satz["head"].lossyScale.x.ToString("F2")+" gegen "+r.gelenke[r.kopf].lossyScale.x.ToString("F2");
   for(int i=0;i<bones.Length;i++)if(bones[i])bindung[bones[i].name]=new Klassenkleid.Bindung{knochen=bones[i],bind=bind[i]*Klassenkleid.Entwurf};if(Kleidstoffe.Contains(st))kleid.Add(neu);
   for(int f=0;f<zahl;f++){
    string name=netz.GetBlendShapeName(f);bool da=false;
    foreach(bool gleich in new[]{true,false}){foreach(var a in alt){if(gleich&&a.name!=kopf[t][3])continue;int k=Form(a.sharedMesh,name);if(k>=0){formen.Add((neu,f,a,k));da=true;break;}}if(da)break;}
    if(!da)Fehlend+="Form "+kopf[t][3]+"."+name+" ";
   }
  }
  skelett=r;foreach(var x in alte){x.forceRenderingOff=true;if(x.name.Contains("Wanderstab"))stab=x;}Tick();
 }
 static Shader haarshader;static bool gesucht;
 static Shader Haarshader(){if(gesucht)return haarshader;gesucht=true;string p=Arg("--haarbuendel");if(p!=""&&File.Exists(p)){var b=AssetBundle.LoadFromFile(p);haarshader=b?b.LoadAsset<Shader>("Assets/Haarkarte.shader"):null;}Ablauf.Log($"NEUKOERPER | Haarshader {(haarshader?haarshader.isSupported?"geladen":"NICHT UNTERSTÜTZT":"fehlt")}");return haarshader;}
 static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i>=0&&i+1<a.Length?a[i+1]:"";}
 // haarton: geklemmter Rand, keine Mips. Wimpern: fast schwarz, ohne Ton und Glanz.
 void Haarstoff(Material m,bool haar,string karten){string p=Path.Combine(karten,"haarton.png");m.SetFloat("_MitTon",haar&&File.Exists(p)?1:0);m.SetFloat("_Glanz",haar?1:0);if(!haar)m.SetVector("_Dye",new Vector4(.03f,.025f,.02f,1));else if(File.Exists(p)){var x=new Texture2D(2,2,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp};x.LoadImage(File.ReadAllBytes(p));m.SetTexture("_Ton",x);meins.Add(x);}}
 static int Form(Mesh m,string name){for(int i=0;i<m.blendShapeCount;i++){string n=m.GetBlendShapeName(i);if(n==name||n.EndsWith("."+name,StringComparison.Ordinal))return i;}return -1;}
 static Transform Finde(Transform person,string name){foreach(var x in person.GetComponentsInChildren<Transform>(true))if(x.name==name)return x;return null;}
 // Nach jeder Pose rufen: Lider, Mund und Blick folgen dem alten Gesicht.
 Skelett skelett;Renderer stab; // Den Wanderstab hält die Hand weiter, außer sie führt eine Waffe
 public void Tick(float dt=0){muskeln.Fuehre(skelett,dt);if(stab)stab.forceRenderingOff=skelett.schlag!=null;foreach(var (neu,a,alt,b) in formen)neu.SetBlendShapeWeight(a,alt.GetBlendShapeWeight(b));}
 public void Dispose(){foreach(var x in alte)if(x)x.forceRenderingOff=false;foreach(var x in meins)if(x)UnityEngine.Object.Destroy(x);}
}
}
