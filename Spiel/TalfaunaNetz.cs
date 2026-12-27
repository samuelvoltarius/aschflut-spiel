using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aschflut {
// AFV1 enthält je eine Nah- und Fernausführung mit identischer Bindung.
// Die beiden Zwischenstellungen bilden die sich überlagernden Handschwingen ab.
sealed class TalfaunaNetz {
 public readonly int art;
 public readonly bool fern;
 public readonly Mesh mesh;
 public readonly Vector3[] bind;
 public readonly Dictionary<string,int> nr=new Dictionary<string,int>();
 public readonly string[] namen;
 static void Block(BinaryReader f,Array a){
    int n=Buffer.ByteLength(a);
    var b=f.ReadBytes(n);
    if(b.Length!=n)throw new EndOfStreamException("Talfauna");
    Buffer.BlockCopy(b,0,a,0,n);
 }
 static Vector3 V(short[] a,int i,float q)=>new Vector3(a[i*3]*q,a[i*3+1]*q,a[i*3+2]*q);
 public TalfaunaNetz(BinaryReader f){
    art=f.ReadInt32();fern=f.ReadInt32()!=0;
    int count=f.ReadInt32(),formen=f.ReadInt32(),n=f.ReadInt32(),ind=f.ReadInt32();
    if(art<0||art>2||count<=0||count>32||n<=0||n>65000||ind<=0||ind>600000||ind%3!=0||
       formen!=(art==0?2:0))throw new InvalidDataException("Talfauna · Header");
    bind=new Vector3[count];namen=new string[count];
    var inverse=new Matrix4x4[count];
    for(int i=0;i<count;i++){
       var name=namen[i]=f.ReadString();nr.Add(name,i);
       bind[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
       inverse[i]=Matrix4x4.Translate(-bind[i]);
    }
    var p=new float[n*3];var normal=new short[n*3];var u=new float[2*n];
    Block(f,p);Block(f,normal);var farb=f.ReadBytes(4*n);Block(f,u);
    var stoff=f.ReadBytes(4*n);var g=f.ReadBytes(3*n);var ix=new ushort[ind];Block(f,ix);
    var pos=new Vector3[n];var norm=new Vector3[n];var col=new Color32[n];var uv=new Vector2[n];
    var feld=new Vector4[n];var gew=new BoneWeight[n];
    for(int i=0;i<n;i++){
       int a=3*i,b=4*i;
       pos[i]=new Vector3(p[a],p[a+1],p[a+2]);norm[i]=V(normal,i,1f/32767);
       uv[i]=new Vector2(u[i*2],u[i*2+1]);
       col[i]=new Color32(farb[b],farb[b+1],farb[b+2],farb[b+3]);
       feld[i]=new Vector4(stoff[b],stoff[b+1]/255f,stoff[b+2]/255f,stoff[b+3]/255f);
       int j=g[a],k=g[a+1];float w=g[a+2]/255f;
       if(j>=count||k>=count)throw new InvalidDataException("Talfauna · Gelenk");
       if(w>.5f){int z=j;j=k;k=z;w=1-w;}
       gew[i]=new BoneWeight{boneIndex0=j,boneIndex1=k,weight0=1-w,weight1=w};
    }
    foreach(int i in ix)if(i>=n)throw new InvalidDataException("Talfauna · Fläche");
    mesh=new Mesh{name=(art==0?"Kolkrabe":art==1?"Feldhase":"Hochlandfalter")+(fern?" · Fern":"")};
    mesh.vertices=pos;mesh.normals=norm;mesh.colors32=col;mesh.uv=uv;mesh.SetUVs(1,feld);
    mesh.bindposes=inverse;mesh.boneWeights=gew;
    mesh.SetIndices(ix,MeshTopology.Triangles,0,false);
    if(formen>0){
       var dp=new short[3*n];var dn=new short[3*n];
       for(int j=0;j<formen;j++){
          Block(f,dp);Block(f,dn);
          for(int i=0;i<n;i++){
             pos[i]=V(dp,i,1f/32767);norm[i]=V(dn,i,1f/16383);
          }
          mesh.AddBlendShapeFrame("Schwingen",j==0?51:100,pos,norm,null);
       }
    }
    mesh.bounds=art==0?new Bounds(new Vector3(0,.204f,0),new Vector3(1.86f,1.89f,1.55f)):
          art==1?new Bounds(new Vector3(0,.22f,0),new Vector3(.66f,.86f,1.13f)):
                 new Bounds(Vector3.zero,Vector3.one*.124f);
 }
 public static TalfaunaNetz[] Lade(){
    using var f=new BinaryReader(new MemoryStream(File.ReadAllBytes(Daten.Pfad("Talfauna.bin"))));
    if(f.ReadInt32()!=0x31564641||f.ReadInt32()!=5)throw new InvalidDataException("Talfauna · Format");
    var satz=new TalfaunaNetz[5];
    for(int i=0;i<satz.Length;i++){
       var m=satz[i]=new TalfaunaNetz(f);
       if(2*m.art+(m.fern?1:0)!=i)throw new InvalidDataException("Talfauna · Reihenfolge");
       if(!m.fern)continue;
       var a=satz[i-1];
       if(m.bind.Length!=a.bind.Length)throw new InvalidDataException("Talfauna · Rig");
       for(int j=0;j<m.bind.Length;j++)if(m.bind[j]!=a.bind[j]||m.namen[j]!=a.namen[j])
             throw new InvalidDataException("Talfauna · Bindung");
    }
    if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Talfauna · Dateiende");
    return satz;
 }
}
}

