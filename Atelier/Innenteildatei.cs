using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Fertig berechnetes Innenteil je Frauenkörper aus StreamingAssets/Kleider/Innenteil-<nr>.bin. Das Rechnen dauert rund 3,7 s je Körper
// und lief bei jedem Start. Die Datei enthält genau die gerechneten Zahlen. Passt die Haut nicht mehr dazu, wird wie bisher gerechnet.
// Neu schreiben: --innenteil-schreiben, Ergebnis im Prüfordner unter innenteil. Nach Änderungen an Abdeckung.Rechne Stand erhöhen.
static class Innenteildatei {
 const int Stand=1;
 internal static bool Schreiben=>Ablauf.Flag("--innenteil-schreiben");
 static string Name(int nr)=>"Innenteil-"+nr+".bin";
 static string Ort(int nr)=>Path.Combine(Application.streamingAssetsPath,"Kleider",Name(nr));
 internal static ulong Kennung(Mesh haut,float mass){
  ulong h=14695981039346656037;void B(ReadOnlySpan<byte> b){var l=MemoryMarshal.Cast<byte,ulong>(b);foreach(ulong x in l)h=((h^x)*1099511628211)^(h>>29);for(int i=l.Length*8;i<b.Length;i++)h=(h^b[i])*1099511628211;}
  var u=new List<Vector3>();B(MemoryMarshal.AsBytes(haut.vertices.AsSpan()));B(MemoryMarshal.AsBytes(haut.normals.AsSpan()));B(MemoryMarshal.AsBytes(haut.boneWeights.AsSpan()));B(MemoryMarshal.AsBytes(haut.triangles.AsSpan()));
  haut.GetUVs(1,u);B(MemoryMarshal.AsBytes(u.ToArray().AsSpan()));haut.GetUVs(4,u);B(MemoryMarshal.AsBytes(u.ToArray().AsSpan()));
  h=(h^(ulong)haut.blendShapeCount)*1099511628211;h=(h^(ulong)Mathf.RoundToInt(mass*10000))*1099511628211;return (h^Stand)*1099511628211;
 }
 static void W<T>(BinaryWriter w,T[] x) where T:unmanaged{w.Write(x.Length);w.Write(MemoryMarshal.AsBytes(x.AsSpan()).ToArray());}
 static T[] R<T>(BinaryReader r) where T:unmanaged{int n=r.ReadInt32(),g=Marshal.SizeOf<T>();if(n<0||(long)n*g>1<<28)throw new InvalidDataException("Länge");var b=r.ReadBytes(n*g);if(b.Length!=n*g)throw new EndOfStreamException();return MemoryMarshal.Cast<byte,T>(b).ToArray();}
 internal static void Schreibe(int nr,ulong kennung,Mesh m,int[] kanaele){
  string ordner=Path.Combine(Ablauf.report,"innenteil");Directory.CreateDirectory(ordner);
  using var w=new BinaryWriter(new GZipStream(File.Create(Path.Combine(ordner,Name(nr))),System.IO.Compression.CompressionLevel.Optimal));
  w.Write(kennung);W(w,kanaele);W(w,m.vertices);W(w,m.normals);W(w,m.boneWeights);W(w,m.uv3);var u=new List<Vector3>();m.GetUVs(1,u);W(w,u.ToArray());m.GetUVs(4,u);W(w,u.ToArray());W(w,m.triangles);
  w.Write(m.blendShapeCount);for(int i=0;i<m.blendShapeCount;i++){var d=new Vector3[m.vertexCount];m.GetBlendShapeFrameVertices(i,0,d,null,null);w.Write(m.GetBlendShapeName(i));w.Write(m.GetBlendShapeFrameWeight(i,0));W(w,d);}
 }
 // Null, wenn es keine passende Datei gibt.
 internal static Mesh Lies(int nr,ulong kennung,Matrix4x4[] bind,out int[] kanaele,out Vector3[] ruhe){
  kanaele=null;ruhe=null;string ort=Ort(nr);if(Schreiben||!File.Exists(ort))return null;Mesh m=null;
  try{
   using var r=new BinaryReader(new GZipStream(File.OpenRead(ort),CompressionMode.Decompress));if(r.ReadUInt64()!=kennung){Ablauf.Log("Innenteil "+nr+" veraltet");return null;}
   kanaele=R<int>(r);var v=R<Vector3>(r);var n=R<Vector3>(r);var w=R<BoneWeight>(r);var ab=R<Vector2>(r);ruhe=R<Vector3>(r);var u4=R<Vector3>(r);var f=R<int>(r);
   m=new Mesh{name="Abdeckung · Innenteil",indexFormat=v.Length<65535?IndexFormat.UInt16:IndexFormat.UInt32};
   m.vertices=v;m.normals=n;m.boneWeights=w;m.bindposes=bind;m.uv3=ab;m.uv4=new Vector2[v.Length];m.uv=new Vector2[v.Length];m.SetUVs(1,ruhe);m.SetUVs(4,u4);m.SetTriangles(f,0,true);
   int z=r.ReadInt32();if(z!=kanaele.Length)throw new InvalidDataException("Formen");for(int i=0;i<z;i++){string name=r.ReadString();float g=r.ReadSingle();m.AddBlendShapeFrame(name,g,R<Vector3>(r),null,null);}
   return m;
  }catch(Exception e){if(m)UnityEngine.Object.Destroy(m);Ablauf.Log("Innenteil "+nr+" unlesbar: "+e.Message);return null;}
 }
}
}
