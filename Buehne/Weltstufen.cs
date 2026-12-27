using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Fernstufen für dichte Fremdnetze der Welt (O164): Felsen, Statue und Fässer am Hafen. Gebaut mit tools/haeuser/weltstufen.py.
// Die volle Form, ihre Kollision und die Spiegelwelt bleiben, wie sie sind; nur die Kamera wechselt nach Bildhöhe auf ein leichteres Netz.
// Die letzte Stufe blendet nie aus, weil diese Teile auch bisher nie verschwanden.
public static class Weltstufen {
 [Serializable] sealed class Kopf {public Teil[] teile;}
 [Serializable] sealed class Teil {public int netz,punkte;public string name;public Stufe[] stufen;}
 [Serializable] sealed class Stufe {public int ecken,dreiecke,versatz;}
 static readonly float[] grenzen={.30f,.12f,.04f,0};
 public static int Gestellt{get;private set;}
 static readonly List<Mesh> netze=new List<Mesh>();
 public static void Baue(Gestalt welt){
  foreach(var m in netze)Daten.Entferne(m);netze.Clear();Gestellt=0;if(welt==null)return;
  var quelle=Resources.Load<TextAsset>("Weltstufen/"+welt.daten.name);if(quelle==null)return;
  var roh=quelle.bytes;Resources.UnloadAsset(quelle);int n=BitConverter.ToInt32(roh,0),start=4+n;var kopf=JsonUtility.FromJson<Kopf>(Encoding.UTF8.GetString(roh,4,n));
  var satz=welt.daten.satz;var fertig=new Dictionary<int,Mesh[]>();
  foreach(var t in kopf.teile){
   // Passt die Welt nicht mehr zur Datei, bleibt das volle Netz allein stehen.
   if(t.netz>=satz.geos.Length||satz.geos[t.netz].count!=t.punkte){Ablauf.Log("Weltstufen: "+t.name+" passt nicht zur Welt");continue;}
   fertig[t.netz]=Array.ConvertAll(t.stufen,s=>Netz(roh,start+s.versatz,s,t.name));
  }
  float bias=Mathf.Max(.01f,QualitySettings.lodBias);
  for(int i=0;i<satz.objects.Length;i++){
   var o=satz.objects[i];if(o.mesh<0||!fertig.TryGetValue(o.mesh,out var m))continue;
   var voll=welt.knoten[i].GetComponent<MeshRenderer>();if(!voll||voll.forceRenderingOff)continue; // z. B. von der Hafenzeile ersetzt
   var stufen=new LOD[m.Length+1];stufen[0]=new LOD(Mathf.Min(.99f,grenzen[0]*bias),new Renderer[]{voll});
   for(int j=0;j<m.Length;j++){
    var k=Daten.Gruppe(voll.name+" Stufe "+(j+1),voll.transform);k.layer=voll.gameObject.layer;k.AddComponent<MeshFilter>().sharedMesh=m[j];
    var r=k.AddComponent<MeshRenderer>();r.sharedMaterial=voll.sharedMaterial;r.shadowCastingMode=voll.shadowCastingMode;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    stufen[j+1]=new LOD(grenzen[Mathf.Min(j+1,grenzen.Length-1)]*bias,new Renderer[]{r});
   }
   var g=voll.gameObject.AddComponent<LODGroup>();g.fadeMode=LODFadeMode.None;g.SetLODs(stufen);
   var b=voll.localBounds;g.localReferencePoint=b.center;g.size=Mathf.Max(b.size.x,b.size.y,b.size.z);Gestellt++;
  }
  Ablauf.Log("Weltstufen · "+Gestellt+" Teile aus "+fertig.Count+" Netzen");
 }
 static Mesh Netz(byte[] roh,int ort,Stufe s,string name){
  var m=new Mesh{name=name+" "+s.dreiecke,indexFormat=s.ecken>65534?IndexFormat.UInt32:IndexFormat.UInt16};
  m.SetVertexBufferParams(s.ecken,new VertexAttributeDescriptor(VertexAttribute.Position),new VertexAttributeDescriptor(VertexAttribute.Normal),
   new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
  m.SetVertexBufferData(roh,ort,0,s.ecken*36,0,MeshUpdateFlags.DontRecalculateBounds);
  var ix=new int[s.dreiecke*3];Buffer.BlockCopy(roh,ort+s.ecken*36,ix,0,ix.Length*4);m.SetIndices(ix,MeshTopology.Triangles,0,true);m.UploadMeshData(true);netze.Add(m);return m;
 }
}
}
