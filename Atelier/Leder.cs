using UnityEngine;
using System;
using System.Collections.Generic;
namespace Aschflut {
// A supple panel has one continuous broad reflection across the triangles.
// Keep the normals of the raised metal binding independent of its leather.
public static class Leder {
 public static void Glanz(SkinnedMeshRenderer smr){
   var mesh=smr.sharedMesh;
   int sub=Array.FindIndex(smr.sharedMaterials,m=>m.name=="leather");
   if(sub<0)return;
   int[] tri=mesh.GetTriangles(sub);int n=mesh.vertexCount;
   var adj=new List<int>[n];
   for(int k=0;k<tri.Length;k+=3)for(int j=0;j<3;j++){
    int a=tri[k+j],b=tri[k+(j+1)%3];
    if(adj[a]==null)adj[a]=new List<int>(8);
    if(adj[b]==null)adj[b]=new List<int>(8);
    if(!adj[a].Contains(b))adj[a].Add(b);
    if(!adj[b].Contains(a))adj[b].Add(a);
   }
   var tmp=new Vector3[n];
   void Weich(Vector3[] norm){
     for(int it=0;it<4;it++){
      for(int q=0;q<n;q++){
       if(adj[q]==null)continue;
       Vector3 sum=norm[q]*2;
       foreach(int j in adj[q])sum+=norm[j];
       tmp[q]=sum.normalized;
      }
      for(int q=0;q<n;q++)if(adj[q]!=null)norm[q]=tmp[q];
     }
   }
   var old=mesh.normals;
   var basis=(Vector3[])old.Clone();Weich(basis);
   var keys=new List<(string,Vector3[],Vector3[])>();
   for(int s=0;s<mesh.blendShapeCount;s++){
    var pos=new Vector3[n];var norm=new Vector3[n];
    mesh.GetBlendShapeFrameVertices(s,0,pos,norm,null);
    for(int q=0;q<n;q++)norm[q]+=old[q];
    Weich(norm);
    for(int q=0;q<n;q++)norm[q]-=basis[q];
    keys.Add((mesh.GetBlendShapeName(s),pos,norm));
   }
   mesh.ClearBlendShapes();
   mesh.normals=basis;
   foreach(var (name,pos,norm) in keys)mesh.AddBlendShapeFrame(name,100,pos,norm,null);
 }
}
}