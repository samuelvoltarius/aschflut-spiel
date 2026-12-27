using System;
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Aschflut;
// Blender shape keys store vertex positions. The sculpt also has hand smoothed
// resting normals and an independent normal delta for every expression.
public static class Formlicht {
 public static string Pfad(int id)=>Path.GetFullPath("Werkdaten/Form"+id+".bin");
 const string Basis="Assets/Aschflut/Formen";
 public static void Ruesten(GameObject inst,int id){
   if(!AssetDatabase.IsValidFolder(Basis))AssetDatabase.CreateFolder("Assets/Aschflut","Formen");
   using(var rd=new BinaryReader(File.OpenRead(Pfad(id)))){
    var m=Mass.Lade(id);
    var all=inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    Bake(rd,all.Single(r=>r.sharedMesh.blendShapeCount==m.skin.Length),m.skin,m,Daten.Namen[id]+"-Haut");
    Bake(rd,all.Single(r=>r.name.Contains("Unterschenkel")),m.legs,m,Daten.Namen[id]+"-Beine");
    if(rd.BaseStream.Position!=rd.BaseStream.Length)throw new InvalidDataException("Formdaten unvollständig");
   }
 }
 static Vector3 Richt(float x,float y,float z)=>new Vector3(-x,y,z);
 static Vector3 Lies(BinaryReader r)=>Richt(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 static Vector3 Ganz(BinaryReader r)=>Richt(r.ReadInt16(),r.ReadInt16(),r.ReadInt16());
 static Vector3Int Raster(Vector3 v)=>Vector3Int.RoundToInt(v*100000f);
 static void Bake(BinaryReader rd,SkinnedMeshRenderer r,int[] slots,Mass mass,string key){
   int n=rd.ReadInt32(),num=rd.ReadInt32();
   var src=r.sharedMesh;
   if(num!=src.blendShapeCount)throw new InvalidDataException(key+" Formzahl");
   var m=UnityEngine.Object.Instantiate(src);m.name=key;
   var pos=m.vertices;
   var basis=r.transform.localToWorldMatrix;
   var nm=basis.transpose;var inv=basis.inverse;
   var map=new Dictionary<Vector3Int,int>(n);
   var p=new Vector3[n];var normal=new Vector3[n];var mapping=new int[pos.Length];
   for(int i=0;i<n;i++){
     p[i]=Lies(rd);map.Add(Raster(p[i]),i);normal[i]=nm.MultiplyVector(Lies(rd)).normalized;
   }
   var normals=new Vector3[pos.Length];float error=0;
   for(int i=0;i<pos.Length;i++){
    var welt=basis.MultiplyPoint3x4(pos[i]);
    var at=Raster(welt);
    if(!map.TryGetValue(at,out var k)){
      float dist=.00003f;k=-1;
      for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++){
       if(map.TryGetValue(at+new Vector3Int(x,y,z),out int f)){
        float d=(p[f]-welt).magnitude;
        if(d<dist){dist=d;k=f;}
       }
      }
      if(k<0)throw new InvalidDataException(key+" Netzpunkt "+i+" bei "+welt.ToString("F6"));
    }
    error=Mathf.Max(error,(p[k]-welt).magnitude);mapping[i]=k;normals[i]=normal[k];
   }
   m.ClearBlendShapes();m.normals=normals;
   var a=new Vector3[n];var b=new Vector3[n];var v=new Vector3[pos.Length];var dn=new Vector3[pos.Length];
   var oldV=new Vector3[pos.Length];var oldN=new Vector3[pos.Length];
   float deltaPos=0;double sum=0;int samples=0;
   for(int j=0;j<num;j++){
     int slot=rd.ReadInt32(),count=rd.ReadInt32();
     if(slot!=slots[j])throw new InvalidDataException(key+" Slot "+slot);
     var ids=new int[count];Buffer.BlockCopy(rd.ReadBytes(count*4),0,ids,0,count*4);
     Array.Clear(a,0,n);Array.Clear(b,0,n);
     foreach(int i in ids){
      a[i]=inv.MultiplyVector(Ganz(rd)*.000001f);
      b[i]=nm.MultiplyVector(Ganz(rd)/16000f)/nm.MultiplyVector(Vector3.right).magnitude;
     }
     src.GetBlendShapeFrameVertices(j,0,oldV,oldN,null);
     for(int i=0;i<v.Length;i++){
      v[i]=a[mapping[i]];dn[i]=b[mapping[i]];
      deltaPos=Mathf.Max(deltaPos,(oldV[i]-v[i]).magnitude);
      if(dn[i].sqrMagnitude>.000001f){sum+=(dn[i]-oldN[i]).sqrMagnitude;samples++;}
     }
     m.AddBlendShapeFrame(src.GetBlendShapeName(j),100f,v,dn,null);
   }
   Debug.Log($"[Aschflut] {key} {n} → {pos.Length}. Zuordnung {error*1000:F5} mm. Vorherige Differenz {deltaPos*1000:F4} mm / Normale {Math.Sqrt(sum/Math.Max(1,samples)):F4}");
   string pfad=Basis+"/"+key+".asset";
   var alt=AssetDatabase.LoadAssetAtPath<Mesh>(pfad);
   if(alt){EditorUtility.CopySerialized(m,alt);EditorUtility.SetDirty(alt);UnityEngine.Object.DestroyImmediate(m);}
   else{AssetDatabase.CreateAsset(m,pfad);alt=m;}
   r.sharedMesh=alt;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
 }
}
