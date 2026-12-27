using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Store only the lip margins of each shape, once per base mesh. No CPU
// BakeMesh or readback of a full animated face in the rendering loop.
internal sealed class Zahnlicht {
   sealed class Rand {
      public readonly Vector2[] neutral=new Vector2[14];
      public readonly int[] kan;
      public readonly Vector2[] offset;
      public Rand(Mesh m,int[] spuren,Matrix4x4 mat){
         var xy=m.vertices;var uv=m.uv;
         var rest=new List<Vector3>(xy.Length);m.GetUVs(4,rest);
         var dp=new Vector3[xy.Length];
         int a=Array.IndexOf(spuren,7);
         m.GetBlendShapeFrameVertices(a,0,dp,null,null);
         var idx=new int[14];var best=new float[14];Array.Fill(best,float.MaxValue);Array.Fill(idx,-1);
         for(int j=0;j<xy.Length;j++){
            Vector3 p=rest[j]*1000;
            if(Abs(p.x)>27||Abs(p.y-1649)>6.42f||p.z<116)continue;
            bool unten=mat.MultiplyVector(dp[j]).y<-.004f;
            float b=(1-uv[j].y)*1254-929-(unten?.92f:-.91f);
            for(int k=unten?1:0;k<14;k+=2){
               float x=p.x-7.15f*(k/2-3);
               if(Abs(x)>5.22f)continue;
               float preis=.397f*x*x+.21f*b*b+.69f*(135-.013f*p.x*p.x-p.z);
               if(preis<best[k]){best[k]=preis;idx[k]=j;}
            }
         }
         kan=spuren;offset=new Vector2[14*kan.Length];
         for(int j=0;j<14;j++){
            if(idx[j]<0)throw new System.IO.InvalidDataException("Lippensaum fehlt "+j+" / "+m.name);
            Vector3 q=mat.MultiplyPoint3x4(xy[idx[j]]);
            neutral[j]=new Vector2(-q.x,q.y);
         }
         for(int k=0;k<kan.Length;k++){
            if(kan[k]>19)continue;
            m.GetBlendShapeFrameVertices(k,0,dp,null,null);
            for(int j=0;j<14;j++){
               var q=mat.MultiplyVector(dp[idx[j]]);
               offset[k*14+j]=new Vector2(-q.x,q.y);
            }
         }
      }
   }
   static readonly Dictionary<Mesh,Rand> randsaum=new Dictionary<Mesh,Rand>();
   readonly Rand rand;
   public readonly Vector4[] randwerte=new Vector4[7];
   readonly Vector2[] v=new Vector2[14];
   Vector4 phasen;
   static readonly int Band=Shader.PropertyToID("_Mundspalt"),Zahn=Shader.PropertyToID("_Zahnwert");
   public Zahnlicht(Mesh m,int[] spa,Matrix4x4 mat){
      if(!randsaum.TryGetValue(m,out rand)){rand=new Rand(m,spa,mat);randsaum.Add(m,rand);}
   }
   public void Stelle(float[] f){
      Array.Copy(rand.neutral,v,14);
      for(int k=0;k<rand.kan.Length;k++){
         int key=rand.kan[k];if(key>19)continue;
         float w=f[key];if(Abs(w)<.00001f)continue;
         for(int j=0;j<14;j++)v[j]+=rand.offset[k*14+j]*w;
      }
      for(int j=0;j<7;j++){
         var oben=v[j*2];var unten=v[j*2+1];
         randwerte[j]=new Vector4(oben.x,oben.y,unten.x,unten.y);
      }
      float licht=SmoothStep(0,1,InverseLerp(.027f,.372f,f[7]+.174f*(f[1]+f[12])+.22f*f[14]-.126f*f[13]));
      phasen=new Vector4(licht,f[7]*.114f,0,0);
   }
   public void Setze(Material m){
      phasen.z=m.name=="mandible"?1:0;m.SetVectorArray(Band,randwerte);m.SetVector(Zahn,phasen);
   }
 }
}
