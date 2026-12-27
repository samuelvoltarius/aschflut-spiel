using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Interior mesh from the same fields the queries use: floor and ceiling share one grid, so walls are
// closed (ceiling meets floor where the field reaches 0) and neighbouring windows share edge vertices.
public sealed class HoehlenNetz{
 public Vector3[] Ecken,Normalen;
 public int[] Dreiecke;
 public int BodenIndizes;
 public Mesh ToMesh(string name="Hoehlengang"){
   var m=new Mesh{name=name};
   if(Ecken.Length>65000)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   m.vertices=Ecken;m.normals=Normalen;m.triangles=Dreiecke;m.RecalculateBounds();
   return m;
 }
}
public sealed partial class Hoehlengang{
 // window of cells around mitte (world); the grid is anchored to Grenze so windows join seamlessly.
 // Floor triangles face up, ceiling triangles face down (into the void). The mouth row y=0 stays open.
 public HoehlenNetz Netz(Vector2 mitte,float radius,float zelle=.5f){
   var m=mitte-Ursprung;float x0=Grenze.xMin;
   int nx=Mathf.CeilToInt(Grenze.width/zelle),ny=Mathf.CeilToInt(Grenze.yMax/zelle);
   int i0=Mathf.Clamp(Mathf.FloorToInt((m.x-radius-x0)/zelle),0,nx-1),i1=Mathf.Clamp(Mathf.CeilToInt((m.x+radius-x0)/zelle),i0+1,nx);
   int j0=Mathf.Clamp(Mathf.FloorToInt((m.y-radius)/zelle),0,ny-1),j1=Mathf.Clamp(Mathf.CeilToInt((m.y+radius)/zelle),j0+1,ny);
   return Gitter(i0,i1,j0,j1,zelle);
 }
 public HoehlenNetz NetzGanz(float zelle=1f){
   return Gitter(0,Mathf.CeilToInt(Grenze.width/zelle),0,Mathf.CeilToInt(Grenze.yMax/zelle),zelle);
 }
 HoehlenNetz Gitter(int i0,int i1,int j0,int j1,float zelle){
   float x0=Grenze.xMin;
   int w=i1-i0+1,h=j1-j0+1;
   var fe=new float[w*h];var bo=new float[w*h];var de=new float[w*h];var of=new bool[w*h];
   for(int jj=0;jj<h;jj++)for(int ii=0;ii<w;ii++){
     int k=ii+jj*w;
     Punkt(new Vector2(x0+(i0+ii)*zelle,(j0+jj)*zelle),out fe[k],out bo[k],out de[k],out of[k]);
   }
   var ev=new List<Vector3>();var nv=new List<Vector3>();
   var fmap=new int[w*h];var cmap=new int[w*h];
   for(int k=0;k<fmap.Length;k++){fmap[k]=-1;cmap[k]=-1;}
   var tf=new List<int>();var tc=new List<int>();
   int Ecke(int[] map,int ii,int jj,bool decke){
     int k=ii+jj*w;
     if(map[k]>=0)return map[k];
     var q=new Vector2(x0+(i0+ii)*zelle,(j0+jj)*zelle);
     ev.Add(Szene(q+Ursprung,decke?de[k]:bo[k]));nv.Add(Normale(q,decke));
     return map[k]=ev.Count-1;
   }
   for(int jj=0;jj<h-1;jj++)for(int ii=0;ii<w-1;ii++){
     int k=ii+jj*w;
     if(fe[k]>=0&&fe[k+1]>=0&&fe[k+w]>=0&&fe[k+w+1]>=0)continue;
     int a=Ecke(fmap,ii,jj,false),b=Ecke(fmap,ii+1,jj,false),c=Ecke(fmap,ii,jj+1,false),d=Ecke(fmap,ii+1,jj+1,false);
     tf.Add(a);tf.Add(b);tf.Add(d);tf.Add(a);tf.Add(d);tf.Add(c);
     if(of[k]&&of[k+1]&&of[k+w]&&of[k+w+1])continue;
     a=Ecke(cmap,ii,jj,true);b=Ecke(cmap,ii+1,jj,true);c=Ecke(cmap,ii,jj+1,true);d=Ecke(cmap,ii+1,jj+1,true);
     tc.Add(a);tc.Add(d);tc.Add(b);tc.Add(a);tc.Add(c);tc.Add(d);
   }
   var tri=new List<int>(tf);tri.AddRange(tc);
   return new HoehlenNetz{Ecken=ev.ToArray(),Normalen=nv.ToArray(),Dreiecke=tri.ToArray(),BodenIndizes=tf.Count};
 }
 float HoeheQ(Vector2 q,bool decke){
   Punkt(q,out _,out float b,out float d,out _);
   return decke?d:b;
 }
 // analytic-ish normal from central differences of the same height functions (identical in every window)
 Vector3 Normale(Vector2 q,bool decke){
   const float e=.25f;
   float gx=(HoeheQ(q+new Vector2(e,0),decke)-HoeheQ(q-new Vector2(e,0),decke))/(2*e);
   float gy=(HoeheQ(q+new Vector2(0,e),decke)-HoeheQ(q-new Vector2(0,e),decke))/(2*e);
   return(decke?new Vector3(gx,-1,-gy):new Vector3(-gx,1,gy)).normalized;
 }
}
}
