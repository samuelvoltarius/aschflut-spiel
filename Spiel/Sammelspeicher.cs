using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Fertig berechnete Sammelfiguren der festen Leute aus StreamingAssets/Menschen/Sammel (O52, O168). Der Bau einer Vorlage dauert
// im Spiel mehrere Sekunden, das Lesen läuft nebenan. Fehlt eine Datei oder passt sie nicht, entsteht die Vorlage wie bisher im Spiel.
// Neu schreiben: --sammelablage, Ergebnis im Prüfordner unter Sammel. Nach jeder Änderung an Kleidung, Körpern oder Köpfen dieser Leute.
internal static class Sammelspeicher {
 const int Kennzahl=0x4D415341,Stand=1;
 internal static string Schreiben;internal static bool Aus;internal static int Gelesen;
 static readonly HashSet<string> kaputt=new HashSet<string>(StringComparer.Ordinal);static readonly Dictionary<string,bool> da=new Dictionary<string,bool>(StringComparer.Ordinal);static string ordner;
 internal sealed class Roh {
  public string name;public int mass;public Vector3 gross;public Matrix4x4[] bind;public Vector3[] versatz;public float becken0,becken1,bein;public int dreiecke,ecken,zahl;public long bytes;public bool lang;public Bounds huelle;
  public byte[] a,b,index,wz,wg,bild;
 }
 static string Datei(string name){ulong h=14695981039346656037;foreach(char c in Stand+"|"+name)h=(h^c)*1099511628211;return h.ToString("x16")+".bin";}
 static string Ort(string name)=>Path.Combine(ordner??=Path.Combine(Application.streamingAssetsPath,"Menschen","Sammel"),Datei(name));
 internal static bool Hat(string name){if(Aus||Schreiben!=null||kaputt.Contains(name))return false;if(!da.TryGetValue(name,out bool x))da[name]=x=File.Exists(Ort(name));return x;}
 internal static void Verwerfen(string name,string grund){if(kaputt.Add(name))Ablauf.Log("Sammelspeicher "+grund+": "+name);}
 internal static Task<Roh> Lies(string name){string ort=Ort(name);return Task.Run(()=>Lesen(ort,name));}
 static byte[] Bytes<T>(T[] x) where T:unmanaged=>MemoryMarshal.AsBytes(x.AsSpan()).ToArray();
 static T[] Feld<T>(byte[] x) where T:unmanaged=>MemoryMarshal.Cast<byte,T>(x).ToArray();
 internal static void Schreibe(Roh r){
  Directory.CreateDirectory(Schreiben);using var w=new BinaryWriter(new GZipStream(File.Create(Path.Combine(Schreiben,Datei(r.name))),System.IO.Compression.CompressionLevel.Optimal));
  void B(byte[] x){w.Write(x.Length);w.Write(x);}void V(Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
  w.Write(Kennzahl);w.Write(Stand);w.Write(r.name);w.Write(r.mass);V(r.gross);B(Bytes(r.bind));B(Bytes(r.versatz));w.Write(r.becken0);w.Write(r.becken1);w.Write(r.bein);w.Write(r.dreiecke);w.Write(r.ecken);w.Write(r.zahl);w.Write(r.bytes);w.Write(r.lang);V(r.huelle.center);V(r.huelle.size);
  B(r.a);B(r.b);B(r.index);B(r.wz);B(r.wg);B(r.bild);
 }
 static Roh Lesen(string ort,string name){
  using var e=new BinaryReader(new GZipStream(File.OpenRead(ort),CompressionMode.Decompress));
  byte[] B(){int n=e.ReadInt32();if(n<0||n>64<<20)throw new InvalidDataException("Länge");var x=e.ReadBytes(n);if(x.Length!=n)throw new EndOfStreamException();return x;}Vector3 V()=>new Vector3(e.ReadSingle(),e.ReadSingle(),e.ReadSingle());
  if(e.ReadInt32()!=Kennzahl||e.ReadInt32()!=Stand||e.ReadString()!=name)throw new InvalidDataException("anderer Stand");
  var r=new Roh{name=name,mass=e.ReadInt32(),gross=V(),bind=Feld<Matrix4x4>(B()),versatz=Feld<Vector3>(B()),becken0=e.ReadSingle(),becken1=e.ReadSingle(),bein=e.ReadSingle(),dreiecke=e.ReadInt32(),ecken=e.ReadInt32(),zahl=e.ReadInt32(),bytes=e.ReadInt64(),lang=e.ReadBoolean(),huelle=new Bounds(V(),V())};
  r.a=B();r.b=B();r.index=B();r.wz=B();r.wg=B();r.bild=B();
  if(r.mass<0||r.mass>2||r.a.Length!=r.ecken*24||r.b.Length!=r.ecken*8||r.index.Length!=r.zahl*(r.lang?4:2)||r.wz.Length!=r.ecken||r.bind.Length!=r.versatz.Length)throw new InvalidDataException("Maße");return r;
 }
}
public sealed partial class Sammelnetz {
 internal Sammelspeicher.Roh roh; // nur beim Schreiben der Ablage
 void Merken(Mesh.MeshData d,Ergebnis e){
  if(Sammelspeicher.Schreiben==null)return;
  roh=new Sammelspeicher.Roh{a=d.GetVertexData<byte>(0).ToArray(),b=d.GetVertexData<byte>(1).ToArray(),index=d.GetIndexData<byte>().ToArray(),ecken=e.v.Count,zahl=e.t.Length,lang=e.v.Count>65000,huelle=e.huelle,wz=e.wz,wg=MemoryMarshal.AsBytes(e.wg.AsSpan()).ToArray(),bild=(byte[])e.dxt.Clone()};
 }
 // Schreibt die Vorlage, sobald sie fertig ist. Teile mit eigenem Stoff (Waffen) kann die Ablage nicht halten.
 internal void Ablegen(string name,Vector3 gross){
  if(roh==null)return;int m=-1;for(int i=0;i<3;i++)if(Mass.Lade(i)==mass)m=i;if(m<0||beiwerk.Count>0){Ablauf.Log($"SAMMELABLAGE | nicht geschrieben, Maße {m}, eigene Teile {beiwerk.Count}: {name}");roh=null;return;}
  roh.name=name;roh.mass=m;roh.gross=gross;roh.bind=bind;roh.versatz=versatz;roh.becken0=becken0;roh.becken1=becken1;roh.bein=bein;roh.dreiecke=dreiecke;roh.bytes=bytes;Sammelspeicher.Schreibe(roh);roh=null;
 }
 // Aus gelesenen Feldern, in Schritten auf dem Hauptfaden.
 internal static IEnumerator Aus(Sammelspeicher.Roh r,Action<Sammelnetz> fertig){
  zuletzt="Netz laden";var e=new Sammelnetz{mass=Mass.Lade(r.mass),bind=r.bind,versatz=r.versatz,becken0=r.becken0,becken1=r.becken1,bein=r.bein,dreiecke=r.dreiecke,bytes=r.bytes};bool gut=false;
  try{
   var me=e.netz=new Mesh{name="Sammelnetz"};var felder=Mesh.AllocateWritableMeshData(1);var d=felder[0];Aufbau(d,r.ecken,r.zahl,r.lang,r.huelle);
   d.GetVertexData<byte>(0).CopyFrom(r.a);d.GetVertexData<byte>(1).CopyFrom(r.b);d.GetIndexData<byte>().CopyFrom(r.index);Teil(d,r.ecken,r.zahl,r.huelle);
   Mesh.ApplyAndDisposeWritableMeshData(felder,me,MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices);me.bounds=r.huelle;
   using(var wz=new NativeArray<byte>(r.wz,Allocator.Temp))using(var wg=new NativeArray<BoneWeight1>(MemoryMarshal.Cast<byte,BoneWeight1>(r.wg).ToArray(),Allocator.Temp))me.SetBoneWeights(wz,wg);me.bindposes=e.bind;yield return null;
   me.UploadMeshData(true);yield return null;zuletzt="Bild laden";e.Kleiden(r.bild);gut=true;
  }finally{if(!gut)e.Dispose();}
  Sammelspeicher.Gelesen++;fertig(e);
 }
}
public partial class Fahrt {
 void SammelGelesen(string name,Sammelnetz netz,Vector3 gross)=>sammlung[name]=new SammelEintrag{netz=netz,mass=gross,zuletzt=Time.unscaledTime};
 IEnumerator SammelLesen(string name){
  SammelSchritt="Datei";var t=Sammelspeicher.Lies(name);while(!t.IsCompleted)yield return null;
  if(t.IsFaulted){Sammelspeicher.Verwerfen(name,t.Exception.InnerException.Message);yield break;}
  SammelSchritt="Sammelnetz";var l=Sammelnetz.Aus(t.Result,x=>SammelGelesen(name,x,t.Result.gross));while(l.MoveNext())yield return null;
 }
 // Beim Laden, hinter dem Ladebild: alle Vorlagen dieser Leute auf einmal, gelesen auf mehreren Kernen.
 internal int SammelVorladen(NetzFigur[] leute){
  if(SammelAus||!NetzAuge||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return 0;var l=new List<(string name,Task<Sammelspeicher.Roh> t)>();
  foreach(var n in leute){if(n==null||!SammelArt(n))continue;string s=SammelName(n);if(!sammlung.ContainsKey(s)&&!l.Exists(x=>x.name==s)&&Sammelspeicher.Hat(s))l.Add((s,Sammelspeicher.Lies(s)));}
  int z=0;foreach(var (s,t) in l)try{var r=t.Result;var e=Sammelnetz.Aus(r,x=>SammelGelesen(s,x,r.gross));while(e.MoveNext()){}z++;}catch(Exception ex){Sammelspeicher.Verwerfen(s,ex.GetBaseException().Message);}
  return z;
 }
}
public partial class Ablauf {
 // Am Ende des Ladebilds stehen alle da, die man am Feuer sieht: Vorlagen lesen, Figuren aufstellen, die nächsten mit vollem Körper.
 internal static float FeuerLadezeit;
 void FeuerleuteVorladen(){
  Fahrt.NetzGast=()=>GastImSpiel(3);var f=fahrt;if(weltprobeTemporaer||netzkoerperAn||f==null||!f.g.Bruch||f.probe||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
  var uhr=System.Diagnostics.Stopwatch.StartNew();GefaehrtenBild(0);if(gefaehrtenFiguren.Length==0)return;int z=f.SammelVorladen(gefaehrtenFiguren);double lesen=uhr.Elapsed.TotalMilliseconds;
  int i=0;for(;i<16&&(f.NetzbildAnzahl<gefaehrtenFiguren.Length||f.NetzWartende>0||f.NetzbildEchte<Mathf.Min(Fahrt.NetzVoll,gefaehrtenFiguren.Length)&&i<8);i++)GefaehrtenBild(0);
  double bis=uhr.Elapsed.TotalMilliseconds;int vor=f.NetzVorbauen(gefaehrtenFiguren);Log($"Leute am Feuer: {vor} eigene Körper vorgebaut in {uhr.Elapsed.TotalMilliseconds-bis:F0} ms");
  FeuerLadezeit=(float)uhr.Elapsed.TotalMilliseconds;Log($"Leute am Feuer: {z} Vorlagen gelesen in {lesen:F0} ms, {f.NetzbildAnzahl} stehen da, {f.NetzWartende} fehlen, zusammen {FeuerLadezeit:F0} ms");
 }
}
}
