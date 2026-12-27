using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
namespace Aschflut {
// Fertig gealterte und geformte Köpfe der Dorffrauen aus StreamingAssets/Menschen/Kopf-<id>.bin.
// Das Rechnen dauert mehrere Sekunden je Kopf, das Lesen läuft auf einem Nebenkern. Passt die Kennung nicht
// zu den Personendaten, gilt die Datei als veraltet. Neu schreiben: --dorfgruppenprobe --koepfe-schreiben.
static class Kopfdatei {
 const int Stand=2;
 internal sealed class Netz {
  public string name;public Vector3[] p,n;public List<Vector3>[] uv=new List<Vector3>[8];public int[][] tri;
  public (string name,int[] nr,Vector3[] dp,Vector3[] dn)[] form;
 }
 static readonly Dictionary<string,Task<Netz[]>> lauf=new Dictionary<string,Task<Netz[]>>(StringComparer.Ordinal);
 static string Name(Dorfperson p)=>"Kopf-"+p.id.Replace(':','_').Replace('/','_')+".bin";
 static string Ort(Dorfperson p)=>Path.Combine(Application.streamingAssetsPath,"Menschen",Name(p));
 internal static ulong Kennung(Dorfperson p,int punkte){
  ulong h=14695981039346656037;foreach(char c in Stand+"|"+p.id+"|"+p.jahre+"|"+punkte+"|"+Gastkopf.Kraft.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+JsonUtility.ToJson(p.gestalt)+JsonUtility.ToJson(p.brauen))h=(h^c)*1099511628211;return h;}
 internal static void Vorladen(){foreach(var p in Dorfpersonen.Alle)if(!p.mann)Lies(p);}
 static Task<Netz[]> Lies(Dorfperson p){
  if(lauf.TryGetValue(p.id,out var t))return t;string ort=Ort(p);return lauf[p.id]=File.Exists(ort)?Task.Run(()=>Lesen(ort)):Task.FromResult<Netz[]>(null);}
 static ulong gelesen(Netz[] n)=>ulong.Parse(n[0].name.Substring(0,n[0].name.IndexOf(' ')));
 // Null, wenn es keine passende Datei gibt.
 internal static Mesh[] Hole(Dorfperson p,int punkte){
  Netz[] n;try{n=Lies(p).Result;}catch(Exception e){Ablauf.Log("Kopfdatei "+p.name+" unlesbar: "+e.GetBaseException().Message);return null;}
  lauf.Remove(p.id);if(n==null||gelesen(n)!=Kennung(p,punkte)){Ablauf.Log("Kopfdatei "+p.name+(n==null?" fehlt":" veraltet"));return null;}
  var m=new Mesh[n.Length];for(int i=0;i<m.Length;i++)m[i]=Bauen(n[i],p.name);return m;
 }
 static Mesh Bauen(Netz a,string wer){
  var m=new Mesh{name=wer+a.name.Substring(a.name.IndexOf(' ')),hideFlags=HideFlags.DontSave,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
  m.vertices=a.p;m.normals=a.n;for(int c=0;c<8;c++)if(a.uv[c]!=null){if(c==0||c==2||c==3)m.SetUVs(c,a.uv[c].ConvertAll(v=>(Vector2)v));else m.SetUVs(c,a.uv[c]);}
  var g=new BoneWeight[a.p.Length];Array.Fill(g,new BoneWeight{weight0=1});m.boneWeights=g;m.bindposes=new[]{Matrix4x4.identity};
  m.subMeshCount=a.tri.Length;for(int i=0;i<a.tri.Length;i++)m.SetTriangles(a.tri[i],i,false);
  var dp=new Vector3[a.p.Length];var dn=new Vector3[a.p.Length];
  foreach(var f in a.form){for(int i=0;i<f.nr.Length;i++){dp[f.nr[i]]=f.dp[i];dn[f.nr[i]]=f.dn[i];}m.AddBlendShapeFrame(f.name,100,dp,dn,null);foreach(int i in f.nr)dp[i]=dn[i]=default;}
  m.RecalculateBounds();return m;
 }
 // Punkte als 16-Bit-Raster ihres eigenen Bereichs (am Kopf rund 4/1000 mm), Unterschiede zum Nachbarn, Bytes getrennt: so packt es klein.
 static void U16(BinaryWriter w,ushort[] a){
  var b=new byte[2*a.Length];ushort v=0;for(int i=0;i<a.Length;i++){ushort d=(ushort)(a[i]-v);v=a[i];b[i]=(byte)d;b[a.Length+i]=(byte)(d>>8);}w.Write(b);}
 static ushort[] U16(BinaryReader r,int n){
  var b=r.ReadBytes(2*n);if(b.Length!=2*n)throw new EndOfStreamException();var a=new ushort[n];ushort v=0;for(int i=0;i<n;i++)a[i]=v=(ushort)(v+b[i]+(b[n+i]<<8));return a;}
 static void Raster(BinaryWriter w,Vector3[] a){
  for(int c=0;c<3;c++){float lo=float.MaxValue,hi=float.MinValue;foreach(var v in a){lo=Mathf.Min(lo,v[c]);hi=Mathf.Max(hi,v[c]);}if(a.Length==0)lo=hi=0;
   w.Write(lo);w.Write(hi);if(hi<=lo)continue;var u=new ushort[a.Length];for(int i=0;i<u.Length;i++)u[i]=(ushort)Mathf.RoundToInt((a[i][c]-lo)/(hi-lo)*65535);U16(w,u);}
 }
 static Vector3[] Raster(BinaryReader r,int n){
  var a=new Vector3[n];for(int c=0;c<3;c++){float lo=r.ReadSingle(),hi=r.ReadSingle();if(!(hi>=lo)||float.IsInfinity(hi-lo))throw new InvalidDataException("Kopfdatei");
   var u=hi>lo?U16(r,n):null;float s=(hi-lo)/65535;for(int i=0;i<n;i++)a[i][c]=u==null?lo:lo+s*u[i];}return a;}
 static void Ganz(BinaryWriter w,int[] a){
  var lo=new ushort[a.Length];var hi=new ushort[a.Length];int v=0;for(int i=0;i<a.Length;i++){int d=a[i]-v;d=(d<<1)^(d>>31);v=a[i];lo[i]=(ushort)d;hi[i]=(ushort)(d>>16);}w.Write(a.Length);U16(w,lo);U16(w,hi);}
 static int[] Ganz(BinaryReader r,int hoechst,int max){
  int n=Zahl(r,hoechst);var lo=U16(r,n);var hi=U16(r,n);var a=new int[n];int v=0;for(int i=0;i<n;i++){int d=lo[i]|(hi[i]<<16);d=(int)((uint)d>>1)^-(d&1);a[i]=v+=d;if(v<0||v>max)throw new InvalidDataException("Kopfdatei");}return a;}
 static int Zahl(BinaryReader r,int max){int n=r.ReadInt32();if(n<0||n>max)throw new InvalidDataException("Kopfdatei");return n;}
 static T[] Wahl<T>(T[] a,List<int> nr){var z=new T[nr.Count];for(int i=0;i<z.Length;i++)z[i]=a[nr[i]];return z;}
 internal static void Schreibe(string ordner,Dorfperson p,int punkte,Mesh[] netze){
  Directory.CreateDirectory(ordner);
  using var w=new BinaryWriter(new DeflateStream(File.Create(Path.Combine(ordner,Name(p))),System.IO.Compression.CompressionLevel.Optimal));
  ulong k=Kennung(p,punkte);w.Write(0x4b4f5046);w.Write(netze.Length);
  foreach(var m in netze){
   w.Write(k+m.name.Substring(p.name.Length));var v=m.vertices;w.Write(v.Length);Raster(w,v);Raster(w,m.normals);
   for(int c=0;c<8;c++){var l=new List<Vector3>();m.GetUVs(c,l);w.Write(l.Count==v.Length);if(l.Count==v.Length)Raster(w,l.ToArray());}
   w.Write(m.subMeshCount);for(int s=0;s<m.subMeshCount;s++)Ganz(w,m.GetTriangles(s));
   w.Write(m.blendShapeCount);var dp=new Vector3[v.Length];var dn=new Vector3[v.Length];
   for(int f=0;f<m.blendShapeCount;f++){
    m.GetBlendShapeFrameVertices(f,0,dp,dn,null);var nr=new List<int>();for(int i=0;i<v.Length;i++)if(dp[i].sqrMagnitude>4e-11f||dn[i].sqrMagnitude>4e-5f)nr.Add(i);
    w.Write(m.GetBlendShapeName(f));Ganz(w,nr.ToArray());Raster(w,Wahl(dp,nr));Raster(w,Wahl(dn,nr));
   }
  }
 }
 static Netz[] Lesen(string ort){
  using var mem=new MemoryStream();using(var d=new DeflateStream(File.OpenRead(ort),CompressionMode.Decompress))d.CopyTo(mem);mem.Position=0;using var r=new BinaryReader(mem);
  if(r.ReadInt32()!=0x4b4f5046)throw new InvalidDataException("Kopfdatei");
  var z=new Netz[Zahl(r,8)];
  for(int j=0;j<z.Length;j++){
   var a=z[j]=new Netz{name=r.ReadString()};int n=Zahl(r,1000000);a.p=Raster(r,n);a.n=Raster(r,n);for(int c=0;c<8;c++)if(r.ReadBoolean())a.uv[c]=new List<Vector3>(Raster(r,n));
   a.tri=new int[Zahl(r,16)][];for(int s=0;s<a.tri.Length;s++)a.tri[s]=Ganz(r,6000000,n-1);
   a.form=new (string,int[],Vector3[],Vector3[])[Zahl(r,64)];for(int f=0;f<a.form.Length;f++){string name=r.ReadString();var nr=Ganz(r,n,n-1);a.form[f]=(name,nr,Raster(r,nr.Length),Raster(r,nr.Length));}
  }
  return z;
 }
}
}
