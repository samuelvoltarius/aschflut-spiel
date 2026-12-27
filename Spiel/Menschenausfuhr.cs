using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gibt eine lebende Person samt Ablauf an ein anderes Unity-Projekt weiter (HDRP-Dorfplatz, Session grafik).
// Netze mit Gewichten und Gesichtsformen einmal, danach je Bild: Lage aller Gelenke, Formgewichte, Punkte bewegter Stoffe.
// Gegenstück: MenschAbspieler.cs im Austauschordner. Nur für Proben, im Spiel nie aktiv.
//   mensch.txt     Kopf und Liste der Teile          netz-NN.bin   Netz        bilder.bin  Ablauf
sealed class Menschenausfuhr:IDisposable {
 sealed class Teil {public Renderer r;public SkinnedMeshRenderer s;public Mesh m;public int[] knochen;public bool folge;public int form;public Vector3[] alt;public Vector3 min,max;}
 readonly List<Teil> teile=new List<Teil>();readonly List<Transform> gelenke=new List<Transform>();readonly Dictionary<Transform,int> nummer=new Dictionary<Transform,int>();
 readonly string ordner;readonly BinaryWriter aus;readonly Transform wurzel;readonly Dictionary<Texture,string> bilder=new Dictionary<Texture,string>();
 readonly StringBuilder text=new StringBuilder();int zahl;readonly float takt;readonly Func<Matrix4x4> haar;static readonly CultureInfo de=CultureInfo.InvariantCulture;
 int Nummer(Transform t){if(!t)return -1;if(!nummer.TryGetValue(t,out int n)){n=gelenke.Count;nummer[t]=n;gelenke.Add(t);}return n;}
 static Mesh Netz(Renderer r)=>r is SkinnedMeshRenderer s?s.sharedMesh:r.TryGetComponent<MeshFilter>(out var f)?f.sharedMesh:null;
 // bewegt nennt Netze, deren Punkte der Prozessor je Bild neu schreibt (Stoff, Tücher).
 public Menschenausfuhr(string ziel,Transform wurzel,IEnumerable<Renderer> alle,Func<Mesh,bool> bewegt,float takt,Func<Matrix4x4> haar=null){
  this.haar=haar;
  ordner=ziel;this.wurzel=wurzel;this.takt=takt;Directory.CreateDirectory(ziel);
  foreach(var r in alle){
   var m=Netz(r);if(!r||!r.enabled||!r.gameObject.activeInHierarchy||!m||m.vertexCount==0)continue;if(!m.isReadable){try{m=Lesbar(m);}catch(Exception e){Ablauf.Log("ABWEICHUNG | Ausfuhr | "+m.name+" | "+e.Message);continue;}}
   var t=new Teil{r=r,s=r as SkinnedMeshRenderer,m=m,folge=bewegt(m)};
   if(t.s&&t.s.bones.Length>0){t.knochen=new int[t.s.bones.Length];for(int i=0;i<t.knochen.Length;i++)t.knochen[i]=Nummer(t.s.bones[i]);}else t.knochen=new[]{Nummer(r.transform)};
   t.form=t.s?m.blendShapeCount:0;Schreibe(t,teile.Count);teile.Add(t);
  }
  aus=new BinaryWriter(File.Create(Path.Combine(ziel,"bilder.bin")));
 }
 // Netze aus Dateien (Waffen) liegen nur im Grafikspeicher. Für die Ausfuhr eine lesbare Kopie holen.
 static Mesh Lesbar(Mesh m){
  var k=new Mesh{name=m.name,indexFormat=m.indexFormat};k.SetVertexBufferParams(m.vertexCount,m.GetVertexAttributes());
  for(int s=0;s<m.vertexBufferCount;s++)using(var b=m.GetVertexBuffer(s)){var d=new byte[b.count*b.stride];b.GetData(d);k.SetVertexBufferData(d,0,0,d.Length,s);}
  using(var b=m.GetIndexBuffer()){var d=new byte[b.count*b.stride];b.GetData(d);int n=d.Length/(m.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16?2:4);k.SetIndexBufferParams(n,m.indexFormat);k.SetIndexBufferData(d,0,0,d.Length);}
  k.subMeshCount=m.subMeshCount;for(int s=0;s<m.subMeshCount;s++)k.SetSubMesh(s,m.GetSubMesh(s));k.bounds=m.bounds;return k;
 }
 static void V(BinaryWriter b,Vector3 v){b.Write(v.x);b.Write(v.y);b.Write(v.z);}
 static void M(BinaryWriter b,Matrix4x4 m){for(int i=0;i<3;i++)for(int j=0;j<4;j++)b.Write(m[i,j]);}
 void Schreibe(Teil t,int nr){
  var m=t.m;using var b=new BinaryWriter(File.Create(Path.Combine(ordner,"netz-"+nr.ToString("D2")+".bin")));var p=m.vertices;var n=m.normals;var w=m.boneWeights;var c=m.colors;
  b.Write(0x31534e4d);b.Write(p.Length);foreach(var v in p)V(b,v);b.Write(n.Length==p.Length);if(n.Length==p.Length)foreach(var v in n)V(b,v);
  for(int k=0;k<4;k++){var l=new List<Vector4>();m.GetUVs(k,l);b.Write(l.Count==p.Length);if(l.Count==p.Length)foreach(var v in l){b.Write(v.x);b.Write(v.y);b.Write(v.z);b.Write(v.w);}}
  b.Write(c.Length==p.Length);if(c.Length==p.Length)foreach(var v in c){b.Write(v.r);b.Write(v.g);b.Write(v.b);b.Write(v.a);}
  bool haut=w.Length==p.Length&&t.s;b.Write(haut);if(haut){foreach(var g in w){b.Write((short)g.boneIndex0);b.Write((short)g.boneIndex1);b.Write((short)g.boneIndex2);b.Write((short)g.boneIndex3);b.Write(g.weight0);b.Write(g.weight1);b.Write(g.weight2);b.Write(g.weight3);}var bp=m.bindposes;b.Write(bp.Length);foreach(var x in bp)M(b,x);}
  b.Write(m.subMeshCount);for(int s=0;s<m.subMeshCount;s++){var d=m.GetTriangles(s);b.Write(d.Length);foreach(int i in d)b.Write(i);}
  // Formen dünn besetzt: nur bewegte Punkte.
  b.Write(t.form);var dp=new Vector3[p.Length];var dn=new Vector3[p.Length];
  for(int f=0;f<t.form;f++){m.GetBlendShapeFrameVertices(f,m.GetBlendShapeFrameCount(f)-1,dp,dn,null);b.Write(m.GetBlendShapeName(f));var ids=new List<int>();for(int i=0;i<dp.Length;i++)if(dp[i].sqrMagnitude>1e-12f||dn[i].sqrMagnitude>1e-6f)ids.Add(i);b.Write(ids.Count);foreach(int i in ids){b.Write(i);V(b,dp[i]);V(b,dn[i]);}}
  text.Append($"teil {nr} | {(haut?"haut":"fest")} | {(t.folge?"folge":"-")} | {t.r.name} | {m.name} | {p.Length}\nknochen {nr} {string.Join(" ",t.knochen)}\n");
  var stoffe=t.r.sharedMaterials;for(int i=0;i<stoffe.Length;i++)if(stoffe[i])Stoff(nr,i,stoffe[i]);
 }
 void Stoff(int nr,int i,Material s){
  text.Append($"stoff {nr} {i} | {s.name} | {s.shader.name}\n");var sh=s.shader;
  for(int k=0;k<sh.GetPropertyCount();k++){
   string n=sh.GetPropertyName(k);switch(sh.GetPropertyType(k)){
    case UnityEngine.Rendering.ShaderPropertyType.Texture:var x=s.GetTexture(n);if(x is Texture2D d)text.Append($" karte {n} {Bild(d)}\n");break;
    case UnityEngine.Rendering.ShaderPropertyType.Color:case UnityEngine.Rendering.ShaderPropertyType.Vector:var v=s.GetVector(n);text.Append(string.Format(de," werte {0} {1} {2} {3} {4}\n",n,v.x,v.y,v.z,v.w));break;
    case UnityEngine.Rendering.ShaderPropertyType.Int:text.Append($" zahl {n} {s.GetInteger(n)}\n");break;
    default:text.Append(string.Format(de," zahl {0} {1}\n",n,s.GetFloat(n)));break;
   }
  }
 }
 string Bild(Texture2D t){
  if(bilder.TryGetValue(t,out var name))return name;name="karte-"+bilder.Count.ToString("D2")+".png";bilder[t]=name;bool farbe=UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat);
  var z=RenderTexture.GetTemporary(t.width,t.height,0,RenderTextureFormat.ARGB32,farbe?RenderTextureReadWrite.sRGB:RenderTextureReadWrite.Linear);var war=RenderTexture.active;Graphics.Blit(t,z);RenderTexture.active=z;
  var k=new Texture2D(t.width,t.height,TextureFormat.RGBA32,false,!farbe);k.ReadPixels(new Rect(0,0,t.width,t.height),0,0);k.Apply();RenderTexture.active=war;RenderTexture.ReleaseTemporary(z);File.WriteAllBytes(Path.Combine(ordner,name),k.EncodeToPNG());UnityEngine.Object.Destroy(k);return name;
 }
 // ort und kurs der Person kommen über die Wurzel, alle Gelenke stehen relativ zum Startplatz.
 public void Bildschritt(Matrix4x4 start,float wasser,float angst){
  aus.Write(wasser);aus.Write(angst);foreach(var g in gelenke)M(aus,g?start*g.localToWorldMatrix:Matrix4x4.zero);if(haar!=null)M(aus,start*haar());
  foreach(var t in teile){
   aus.Write(t.r&&t.r.enabled&&t.r.gameObject.activeInHierarchy);for(int f=0;f<t.form;f++)aus.Write(t.s.GetBlendShapeWeight(f));
   if(!t.folge)continue;var p=t.m.vertices;var a=p[0];var z=p[0];foreach(var v in p){a=Vector3.Min(a,v);z=Vector3.Max(z,v);}V(aus,a);V(aus,z);var d=z-a;
   foreach(var v in p)for(int i=0;i<3;i++)aus.Write((ushort)RoundToInt(65535*(d[i]>0?(v[i]-a[i])/d[i]:0)));
  }
  zahl++;
 }
 public void Dispose(){
  aus.Dispose();var kopf=new StringBuilder();kopf.Append(string.Format(de,"mensch 1\ntakt {0}\nbilder {1}\ngelenke {2}\nteile {3}\n",takt,zahl,gelenke.Count+(haar!=null?1:0),teile.Count));for(int i=0;i<gelenke.Count;i++)kopf.Append($"gelenk {i} {gelenke[i]?.name}\n");
  // Rahmen der Haarsträhnen: haar.bin liegt in Metern der Ruhelage und hängt an diesem Gelenk.
  if(haar!=null)kopf.Append($"gelenk {gelenke.Count} haarrahmen\n");
  File.WriteAllText(Path.Combine(ordner,"mensch.txt"),kopf.ToString()+text);
 }
}
}
