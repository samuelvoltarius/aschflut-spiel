using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Fernstufen für die dichten Netze der Figuren (bis 1,5 Mio. Dreiecke im Bild der Schmiede).
// Eine Stufe ist nur eine kürzere Dreiecksliste über dieselben Ecken: Knochen, Mimik, Stoff und Farben bleiben, wie sie sind.
// Die Listen erzeugt Unity im Editor (Modelle/Figurstufen.cs.txt) und liegen in Resources/Stufen.
public static partial class Figurstufen {
 public const int AbDreiecken=4000;
 // Höhe der Figur im Bild (Anteil), ab der die Stufe gilt: 0 voll, 1 ein Viertel, 2 ein Sechzehntel, 3 ein Vierundsechzigstel.
 static readonly float[] grenzen={.62f,.24f,.07f};
 const float FigurHoehe=1.8f;
 public static bool aus;            // Vergleichsproben
 public static int mindestens;      // Vergleichsproben: nie feiner als diese Stufe
 public static int Netze,Bilder;    // Bericht
 static readonly Dictionary<Mesh,bool> bekannt=new Dictionary<Mesh,bool>();
 static readonly List<SkinnedMeshRenderer> figuren=new List<SkinnedMeshRenderer>();
 static float naechsteSuche;
 public static string Kennung(Mesh m){
  uint h=2166136261;foreach(char c in m.name.Replace("(Clone)","").Trim()){h^=c;h*=16777619;}
  long n=0;for(int j=0;j<m.subMeshCount;j++)n+=m.GetIndexCount(j);
  return h.ToString("x8")+"-"+m.vertexCount+"-"+n;
 }
 static bool Ruesten(Mesh m){
  if(bekannt.TryGetValue(m,out bool ja))return ja;
  bekannt[m]=false;if(m.lodCount>1)return bekannt[m]=kennungen.ContainsKey(m);
  if(!m.isReadable)return false;long n=0;for(int j=0;j<m.subMeshCount;j++)n+=m.GetIndexCount(j)/3;
  if(n<AbDreiecken)return false;
  string kennung=Kennung(m);var quelle=Resources.Load<TextAsset>("Stufen/"+kennung);if(!quelle)return false;
  try{
   using var b=new BinaryReader(new MemoryStream(quelle.bytes));int teile=b.ReadInt32(),stufen=b.ReadInt32();
   if(teile!=m.subMeshCount||stufen<1||stufen>8)return false;
   var alles=new List<int>();var form=new SubMeshDescriptor[teile];var lagen=new MeshLodRange[teile][];int ecken=m.vertexCount;
   for(int j=0;j<teile;j++){
    int start=alles.Count;var voll=m.GetTriangles(j);var alt=m.GetSubMesh(j);alles.AddRange(voll);
    lagen[j]=new MeshLodRange[stufen+1];lagen[j][0]=new MeshLodRange(0,(uint)voll.Length);
    for(int s=1;s<=stufen;s++){
     int k=b.ReadInt32();lagen[j][s]=new MeshLodRange((uint)(alles.Count-start),(uint)k);
     for(int i=0;i<k;i++){int e=b.ReadInt32();if((uint)e>=(uint)ecken)throw new InvalidDataException("Ecke "+e);alles.Add(e);}
    }
    form[j]=new SubMeshDescriptor(start,alles.Count-start){bounds=alt.bounds,firstVertex=0,vertexCount=ecken};
   }
   var still=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;var mass=m.bounds;
   m.SetIndexBufferParams(alles.Count,IndexFormat.UInt32);m.SetIndexBufferData(alles,0,0,alles.Count,still);
   m.subMeshCount=teile;for(int j=0;j<teile;j++)m.SetSubMesh(j,form[j],still);
   m.lodCount=stufen+1;for(int j=0;j<teile;j++)m.SetLods(lagen[j],j,still);
   m.bounds=mass;Netze++;kennungen[m]=kennung;return bekannt[m]=true;
  }catch(Exception e){Ablauf.Log("Figurstufen: "+m.name+" bleibt voll ("+e.Message+")");return false;}
  finally{Resources.UnloadAsset(quelle);}
 }
 // Nur die Dreiecke einer Stufe, ohne ein Netz anzulegen. Falsch, wenn es für dieses Netz keine Fernstufen gibt.
 // Lädt nebenher: Resources.Load hielte das Bild an, bis die ganze Ladeschlange leer ist.
 internal static ResourceRequest Stufenanfrage(Mesh m){
  if(kennungen.TryGetValue(m,out string k))return Resources.LoadAsync<TextAsset>("Stufen/"+k);if(!m.isReadable||m.lodCount>1)return null;
  long n=0;for(int j=0;j<m.subMeshCount;j++)n+=m.GetIndexCount(j)/3;return n<AbDreiecken?null:Resources.LoadAsync<TextAsset>("Stufen/"+Kennung(m));
 }
 internal static byte[] Stufenbytes(Mesh m,ResourceRequest r){var quelle=r?.asset as TextAsset;if(!quelle)return null;var b=quelle.bytes;Resources.UnloadAsset(quelle);if(b.Length<8)return null;int stufen=BitConverter.ToInt32(b,4);return BitConverter.ToInt32(b,0)==m.subMeshCount&&stufen>=1&&stufen<=8?b:null;}
 internal static int[][] Stufenliste(byte[] roh,int stufe){
  using var b=new BinaryReader(new MemoryStream(roh));int teile=b.ReadInt32(),stufen=b.ReadInt32();stufe=Mathf.Clamp(stufe,1,stufen);var listen=new int[teile][];
  for(int j=0;j<teile;j++)for(int s=1;s<=stufen;s++){int n=b.ReadInt32();if(s!=stufe){b.BaseStream.Seek(4L*n,SeekOrigin.Current);continue;}var l=listen[j]=new int[n];Buffer.BlockCopy(b.ReadBytes(4*n),0,l,0,4*n);}
  return listen;
 }
 // Kopien, deren Dreiecke danach neu gesetzt werden, brauchen wieder eine einzige Liste.
 public static void Einfach(Mesh m){
  if(m.lodCount<2)return;int n=m.subMeshCount;var t=new int[n][];for(int j=0;j<n;j++)t[j]=m.GetTriangles(j);
  m.lodCount=1;m.subMeshCount=n;for(int j=0;j<n;j++)m.SetTriangles(t[j],j,false);
 }
 static float Anteil(Camera c,Vector3 p){
  if(c.orthographic)return FigurHoehe/Mathf.Max(.01f,2*c.orthographicSize);
  float d=Vector3.Distance(c.transform.position,p);return FigurHoehe/(2*Mathf.Max(.05f,d)*Mathf.Tan(c.fieldOfView*.5f*Mathf.Deg2Rad));
 }
 // Läuft vor jedem Bild jeder Kamera: Nahansicht, Spiegelkamera und Probe wählen jeweils ihre eigene Stufe.
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Start(){Camera.onPreCull-=Waehle;Camera.onPreCull+=Waehle;}
 static void Waehle(Camera cam){
  float t=Time.realtimeSinceStartup;
  if(t>=naechsteSuche){
   naechsteSuche=t+.5f;figuren.Clear();
   foreach(var r in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))if(r.sharedMesh&&Ruesten(r.sharedMesh))figuren.Add(r);
  }
  Bilder=0;
  foreach(var r in figuren){
   if(!r||!r.sharedMesh)continue;int stufen=r.sharedMesh.lodCount;if(stufen<2)continue;
   int neu=0,alt=r.forceMeshLod;
   if(!aus){
    float h=Anteil(cam,r.bounds.center);
    // Hin und zurück gelten leicht verschiedene Grenzen, sonst springt die Stufe an der Schwelle hin und her.
    while(neu<grenzen.Length&&h<grenzen[neu]*(neu<alt?1.06f:.94f))neu++;
    neu=Mathf.Min(Mathf.Max(neu,mindestens),stufen-1);
   }
   if(alt!=neu)r.forceMeshLod=(short)neu;if(neu>0)Bilder++;
  }
 }
 // Schreibt die Netze der Figuren im Bild für den Editor: Name, Ecken, Normalen, UV und Dreiecke je Teil.
 public static int Schreiben(string ordner){
  Directory.CreateDirectory(ordner);int zahl=0;
  foreach(var r in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include)){
   var m=r.sharedMesh;if(!m||!m.isReadable||m.lodCount>1)continue;long n=0;for(int j=0;j<m.subMeshCount;j++)n+=m.GetIndexCount(j)/3;
   if(n<AbDreiecken)continue;string pfad=Path.Combine(ordner,Kennung(m)+".netz");if(File.Exists(pfad))continue;
   var v=m.vertices;var q=m.normals;var uv=m.uv;
   using var b=new BinaryWriter(File.Create(pfad));b.Write(m.name);b.Write(v.Length);b.Write(m.subMeshCount);
   for(int i=0;i<v.Length;i++){
    var a=q.Length==v.Length?q[i]:Vector3.up;var c=uv.Length==v.Length?uv[i]:Vector2.zero;
    b.Write(v[i].x);b.Write(v[i].y);b.Write(v[i].z);b.Write(a.x);b.Write(a.y);b.Write(a.z);b.Write(c.x);b.Write(c.y);
   }
   for(int j=0;j<m.subMeshCount;j++){var t=m.GetTriangles(j);b.Write(t.Length);foreach(int e in t)b.Write(e);}
   Ablauf.Log("Figurnetz "+Kennung(m)+" · "+m.name+" · "+n+" Dreiecke · "+r.transform.root.name);zahl++;
  }
  return zahl;
 }
}
}
