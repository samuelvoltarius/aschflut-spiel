using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Kurznetze: dieselbe Fernstufe wie in Figurstufen, aber nur mit den Ecken, die sie noch braucht. Eine kürzere Dreiecksliste allein
// spart wenig, weil Unity weiter alle 440.000 bis 700.000 Ecken einer Figur verformt. Form, Gelenke, Farben und Lage der Ecken bleiben gleich,
// deshalb sieht der Wechsel aus wie der Stufenwechsel, den es heute schon gibt.
public static partial class Figurstufen {
 static readonly Dictionary<Mesh,string> kennungen=new Dictionary<Mesh,string>();
 static readonly Dictionary<string,Mesh> kurz=new Dictionary<string,Mesh>(StringComparer.Ordinal);
 public static int Kurznetze=>kurz.Count;public static float KurzMs; // längster Bau, für Proben
 // Schon gebaut? Sonst kostet Kurz einmalig einige Millisekunden.
 public static bool KurzDa(Mesh m,int stufe)=>stufe<1||!Ruesten(m)||kurz.ContainsKey(kennungen[m]+"/"+stufe);
 public static Mesh Kurz(Mesh m,int stufe){
  if(stufe<1||!m||!Ruesten(m))return m;string k=kennungen[m]+"/"+stufe;if(kurz.TryGetValue(k,out var da)&&da)return da;
  var uhr=System.Diagnostics.Stopwatch.StartNew();var quelle=Resources.Load<TextAsset>("Stufen/"+kennungen[m]);if(!quelle)return m;
  try{
   using var b=new BinaryReader(new MemoryStream(quelle.bytes));int teile=b.ReadInt32(),stufen=b.ReadInt32();if(stufe>stufen)stufe=stufen;
   var neu=new int[m.vertexCount];var alt=new List<int>();var listen=new int[teile][];
   for(int j=0;j<teile;j++)for(int s=1;s<=stufen;s++){int n=b.ReadInt32();if(s!=stufe){b.BaseStream.Seek(4L*n,SeekOrigin.Current);continue;}var l=listen[j]=new int[n];for(int i=0;i<n;i++){int e=b.ReadInt32();if(neu[e]==0){alt.Add(e);neu[e]=alt.Count;}l[i]=neu[e]-1;}}
   int z=alt.Count;T[] Nur<T>(T[] v){if(v==null||v.Length==0)return null;var w=new T[z];for(int i=0;i<z;i++)w[i]=v[alt[i]];return w;}
   var x=new Mesh{name=m.name+" kurz "+stufe,indexFormat=z>65535?IndexFormat.UInt32:IndexFormat.UInt16,hideFlags=HideFlags.DontSave};
   x.vertices=Nur(m.vertices);var q=Nur(m.normals);if(q!=null)x.normals=q;var t=Nur(m.tangents);if(t!=null)x.tangents=t;
   if(m.HasVertexAttribute(VertexAttribute.Color)){if(m.GetVertexAttributeFormat(VertexAttribute.Color)==VertexAttributeFormat.UNorm8)x.colors32=Nur(m.colors32);else x.colors=Nur(m.colors);}
   for(int u=0;u<8;u++){var a=(VertexAttribute)((int)VertexAttribute.TexCoord0+u);if(!m.HasVertexAttribute(a))continue;var l=new List<Vector4>();m.GetUVs(u,l);var w=Nur(l.ToArray());int breit=m.GetVertexAttributeDimension(a);
    if(breit==2)x.SetUVs(u,Array.ConvertAll(w,v=>(Vector2)v));else if(breit==3)x.SetUVs(u,Array.ConvertAll(w,v=>(Vector3)v));else x.SetUVs(u,w);}
   var zahl=m.GetBonesPerVertex();var gewichte=m.GetAllBoneWeights();
   if(zahl.Length>0){var ab=new int[zahl.Length];int summe=0;for(int i=0;i<ab.Length;i++){ab[i]=summe;summe+=zahl[i];}
    var nz=new NativeArray<byte>(z,Allocator.Temp);var ng=new List<BoneWeight1>(z*4);for(int i=0;i<z;i++){int e=alt[i];nz[i]=zahl[e];for(int g=0;g<zahl[e];g++)ng.Add(gewichte[ab[e]+g]);}
    var gg=new NativeArray<BoneWeight1>(ng.ToArray(),Allocator.Temp);x.SetBoneWeights(nz,gg);nz.Dispose();gg.Dispose();x.bindposes=m.bindposes;}
   // Alle Formen behalten Namen und Nummer. Echte Werte nur für die Köpfe, die über eine Form entstehen; Mimik sieht man auf diese Entfernung nicht.
   Vector3[] dv=null,dn=null,dt=null,leer=null;
   for(int i=0;i<m.blendShapeCount;i++){string n=m.GetBlendShapeName(i);bool kopf=n.EndsWith("Jorin",StringComparison.Ordinal)||n.EndsWith("Bram",StringComparison.Ordinal);
    if(kopf){dv??=new Vector3[m.vertexCount];dn??=new Vector3[m.vertexCount];dt??=new Vector3[m.vertexCount];int f=m.GetBlendShapeFrameCount(i)-1;m.GetBlendShapeFrameVertices(i,f,dv,dn,dt);x.AddBlendShapeFrame(n,m.GetBlendShapeFrameWeight(i,f),Nur(dv),Nur(dn),Nur(dt));}
    else x.AddBlendShapeFrame(n,100,leer??=new Vector3[z],null,null);}
   x.subMeshCount=teile;for(int j=0;j<teile;j++)x.SetTriangles(listen[j],j,false);x.bounds=m.bounds;x.UploadMeshData(false);
   bekannt[x]=false;kurz[k]=x;KurzMs=Mathf.Max(KurzMs,(float)uhr.Elapsed.TotalMilliseconds);return x;
  }catch(Exception e){Ablauf.Log("Kurznetz "+m.name+" bleibt lang ("+e.Message+")");return m;}
  finally{Resources.UnloadAsset(quelle);}
 }
 // Stufe nach Entfernung bei gewöhnlichem Bildwinkel, passend zu den Grenzen oben.
 public static int KurzStufe(float meter,int alt){float d=meter;return d<(alt<1?3.4f:3.1f)?0:d<(alt<2?8.6f:8f)?1:d<(alt<3?30f:28f)?2:3;}
}
// Schaltet die dichten Netze einer Figur zwischen voll und kurz um und stellt sie vor der Rückgabe wieder her.
public sealed class Kurzkoerper {
 readonly List<SkinnedMeshRenderer> r=new List<SkinnedMeshRenderer>();readonly List<Mesh> voll=new List<Mesh>();public int Stufe{get;private set;}
 public Kurzkoerper(GameObject figur){foreach(var x in figur.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(x.sharedMesh&&x.sharedMesh.vertexCount>4000){r.Add(x);voll.Add(x.sharedMesh);}}
 // Baut höchstens ein fehlendes Kurznetz je Aufruf; wahr, sobald alles da ist.
 public bool Bereiten(int stufe){foreach(var m in voll)if(m&&!Figurstufen.KurzDa(m,stufe)){Figurstufen.Kurz(m,stufe);return false;}return true;}
 public void Setze(int stufe){
  if(stufe==Stufe)return;Stufe=stufe;
  for(int i=0;i<r.Count;i++){var x=r[i];if(!x||!voll[i])continue;var m=stufe<1?voll[i]:Figurstufen.Kurz(voll[i],stufe);if(x.sharedMesh==m)continue;
   int n=x.sharedMesh?x.sharedMesh.blendShapeCount:0;var w=new float[n];for(int j=0;j<n;j++)w[j]=x.GetBlendShapeWeight(j);x.forceMeshLod=0;x.sharedMesh=m;for(int j=0;j<n&&j<m.blendShapeCount;j++)if(w[j]!=0)x.SetBlendShapeWeight(j,w[j]);}
 }
}
}
