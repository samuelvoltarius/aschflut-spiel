using System;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace Aschflut {
// A fresh engine bake of skin and nails, plus the actual displayed
// stocking. Reuse connectivity across frames, never renderer bounds.
sealed class Gangnetz:IDisposable {
 sealed class Probe{
   readonly int[] ids;
   readonly Renderer r;
   readonly Mesh form;
   readonly Mesh tmp;
   readonly List<Vector3> punkte=new List<Vector3>();
   readonly float[] p;
   readonly byte[] raw;
   public Probe(BinaryWriter bw,Renderer r,Mesh mesh,Mesh tmp,int uv,float sign){
     this.r=r;this.tmp=tmp;form=mesh;
     var rest=new List<Vector3>();mesh.GetUVs(uv,rest);var t=mesh.triangles;
     var id=new List<int>();var liste=new List<int>();
     var map=new int[rest.Count];
     for(int k=0;k<rest.Count;k++){
       map[k]=-1;var a=rest[k];
       if(a.x*sign<=0||a.y>(tmp ? .164f : .142f))continue;
       map[k]=id.Count;id.Add(k);
     }
     for(int k=0;k<t.Length;k+=3){
       int a=map[t[k]],b=map[t[k+1]],c=map[t[k+2]];
       if(a<0||b<0||c<0)continue;
       liste.Add(a);liste.Add(b);liste.Add(c);
     }
     ids=id.ToArray();p=new float[3*id.Count];raw=new byte[p.Length*4];
     bw.Write(id.Count);bw.Write(liste.Count/3);
     foreach(var i in liste)bw.Write(i);
     foreach(var j in ids){var pt=rest[j];bw.Write(pt.x);bw.Write(pt.y);bw.Write(pt.z);}
   }
   public void Frame(BinaryWriter bw,Transform actor){
     if(tmp)((SkinnedMeshRenderer)r).BakeMesh(tmp,true);
     (tmp?tmp:form).GetVertices(punkte);
     var mat=actor.worldToLocalMatrix*r.localToWorldMatrix;
     for(int j=0;j<ids.Length;j++){
       var xyz=mat.MultiplyPoint3x4(punkte[ids[j]]);
       p[j*3]=xyz.x;p[j*3+1]=xyz.y;p[j*3+2]=xyz.z;
     }
     Buffer.BlockCopy(p,0,raw,0,raw.Length);bw.Write(raw);
   }
 }
 readonly BinaryWriter bw;
 readonly Mesh tmp=new Mesh();
 readonly Probe[] liste=new Probe[6];
 readonly Transform ort;
 public Gangnetz(string path,Spielerin h){
    bw=new BinaryWriter(File.Create(path));ort=h.ort;
    for(int s=0;s<2;s++){
      int j=3*s;float sign=s==0?1:-1;var sock=h.strick.seiten[s].strumpf;
      var skin=h.rig.beine;var n=h.strick.naegel;
      liste[j]=new Probe(bw,sock.ausgabe,sock.form,null,1,sign);
      liste[j+1]=new Probe(bw,skin,skin.sharedMesh,tmp,4,sign);
      liste[j+2]=new Probe(bw,n,n.sharedMesh,tmp,1,sign);
    }
 }
 public void Frame(int kind,string clip,int i){
    bw.Write(kind);bw.Write(clip);bw.Write(i);
    foreach(var p in liste)p.Frame(bw,ort);
 }
 public void Dispose(){bw.Dispose();Daten.Entferne(tmp);}
}
}
