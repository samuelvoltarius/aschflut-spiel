using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Haube und Schultertuch der älteren Frau. Beide werden aus der Fläche darunter abgenommen, geglättet und angehoben.
// So folgen sie Kopf und Kleid genau und haben einen sauberen Rand.
internal sealed partial class Altfrau {
 const int Tuchfarbe=0x54463C;
 // Haaransatz an Stirn und Schläfen. Positiv = unter der Haube.
 static float Haubenrand(Vector3 q)=>q.y-Lerp(1.700f,1.7625f-7f*q.x*q.x,SmoothStep(0,1,InverseLerp(-.02f,.03f,q.z)));
 // Der Faden im Stoff ist für Entfernung ausgelegt. Hier größer, in einem Bereich ohne Borten.
 static void Faden(Vector3[] p,out Vector2[] a,out Vector2[] b){a=new Vector2[p.Length];b=new Vector2[p.Length];for(int i=0;i<p.Length;i++){a[i]=new Vector2(p[i].x*.20f,.62f+p[i].y*.20f);b[i]=new Vector2(p[i].z*.20f,0);}}
 static Vector3 AnRand(Vector3 q,Func<Vector3,float> f){
  for(int i=0;i<5;i++){float w=f(q);const float e=.0004f;var g=new Vector3(f(q+Vector3.right*e)-w,f(q+Vector3.up*e)-w,0)/e;if(g.sqrMagnitude<.01f)break;q-=Vector3.ClampMagnitude(g*(w/g.sqrMagnitude),.02f);}return q;
 }
 // Schneidet rand>0 aus, verschweißt, glättet, hebt um hub an.
 static Mesh Abnehmen(string name,Vector3[] p,Vector3[] n,Vector2[] uv,BoneWeight[] w,int[] tri,Matrix4x4[] bind,Func<Vector3,float> rand,int glatt,Func<Vector3,Vector3,float> hub,float abstand){
  var karte=new Dictionary<Vector3Int,int>();var quelle=new List<int>();var t=new List<int>();var wert=new float[p.Length];for(int i=0;i<p.Length;i++)wert[i]=rand(p[i]);
  int Hol(int i){var k=Vector3Int.RoundToInt(p[i]*20000);if(!karte.TryGetValue(k,out int z)){z=quelle.Count;karte[k]=z;quelle.Add(i);}return z;}
  for(int i=0;i<tri.Length;i+=3){int a=tri[i],b=tri[i+1],c=tri[i+2];if(wert[a]<=0&&wert[b]<=0&&wert[c]<=0)continue;int x=Hol(a),y=Hol(b),z=Hol(c);if(x==y||y==z||z==x)continue;t.Add(x);t.Add(y);t.Add(z);}
  int m=quelle.Count;if(m==0)return null;var v=new Vector3[m];var n0=new Vector3[m];var v0=new Vector3[m];var fest=new bool[m];
  var summe=new Vector3[m];for(int i=0;i<tri.Length;i+=3)for(int j=0;j<3;j++){int k=tri[i+j];if(karte.TryGetValue(Vector3Int.RoundToInt(p[k]*20000),out int z))summe[z]+=n[k];}
  for(int i=0;i<m;i++){int k=quelle[i];v[i]=p[k];if(wert[k]<0){v[i]=AnRand(p[k],rand);fest[i]=true;}n0[i]=summe[i].normalized;v0[i]=v[i];}
  var nach=new HashSet<int>[m];for(int i=0;i<m;i++)nach[i]=new HashSet<int>();for(int i=0;i<t.Count;i+=3)for(int j=0;j<3;j++){nach[t[i+j]].Add(t[i+(j+1)%3]);nach[t[i+j]].Add(t[i+(j+2)%3]);}
  var hoch=new float[m];for(int i=0;i<m;i++){hoch[i]=hub(v0[i],n0[i]);v[i]+=n0[i]*hoch[i];}
  var h=new Vector3[m];
  for(int g=0;g<glatt;g++){
   for(int i=0;i<m;i++){var s=Vector3.zero;int c=0;foreach(int k in nach[i])if(!fest[i]||fest[k]){s+=v[k];c++;}h[i]=c>1?Vector3.Lerp(v[i],s/c,.6f):v[i];}
   for(int i=0;i<m;i++){float d=Vector3.Dot(h[i]-v0[i],n0[i]);if(d<abstand)h[i]+=n0[i]*(abstand-d);v[i]=h[i];}
  }
  var x1=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};x1.vertices=v;var u=new Vector2[m];var g1=new BoneWeight[m];for(int i=0;i<m;i++){u[i]=uv.Length==p.Length?uv[quelle[i]]:default;g1[i]=w[quelle[i]];}
  Faden(v0,out var a1,out var a2);x1.uv=u;x1.uv2=a1;x1.uv3=a2;x1.boneWeights=g1;x1.bindposes=bind;x1.SetTriangles(t,0);x1.RecalculateNormals();x1.RecalculateBounds();
  if(Ablauf.Test)Ablauf.Log("Tuch · "+name+" · "+m+" Punkte");return x1;
 }
 SkinnedMeshRenderer Tuch(Mesh x,int farbe,SkinnedMeshRenderer wie){
  var o=new GameObject(x.name){layer=28};o.transform.SetParent(wie.transform.parent,false);o.transform.SetLocalPositionAndRotation(wie.transform.localPosition,wie.transform.localRotation);o.transform.localScale=wie.transform.localScale;
  var r=o.AddComponent<SkinnedMeshRenderer>();var s=new Material(Daten.Effekt("Figur")){name=x.name};s.SetInt("_Art",54);s.SetFloat("_EigenerHalt",1);s.SetColor("_Farbe",Daten.Farbe(farbe).linear);
  r.sharedMesh=x;r.sharedMaterial=s;r.bones=wie.bones;r.rootBone=wie.rootBone;r.quality=SkinQuality.Bone4;r.updateWhenOffscreen=true;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
  eigen.Add(o);eigen.Add(x);eigen.Add(s);return r;
 }
 void Haube(){
  SkinnedMeshRenderer haut=null;foreach(var r in gast.hals.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.sharedMesh&&r.sharedMesh.name.Contains("skin"))haut=r;
  if(!haut){Ablauf.Log("Haube · keine Kopfhaut gefunden");return;}
  var m=haut.sharedMesh;var x=Abnehmen("Alte · Haube",m.vertices,m.normals,m.uv,m.boneWeights,m.GetTriangles(0),m.bindposes,Haubenrand,40,(q,n)=>.0030f+.0022f*Clamp01(Haubenrand(q)/.02f),.0016f);if(x)Tuch(x,0xC9BFAA,haut);
  // Das Kopftuch darüber lässt vorn nur einen schmalen weißen Rand frei.
  float Oben(Vector3 q)=>Haubenrand(q)-.013f;
  x=Abnehmen("Alte · Stirntuch",m.vertices,m.normals,m.uv,m.boneWeights,m.GetTriangles(0),m.bindposes,Oben,40,(q,n)=>.0062f+.0030f*Clamp01(Oben(q)/.02f)+.0020f*(1-SmoothStep(0,.007f,Oben(q))),.0050f);if(x)Tuch(x,Tuchfarbe,haut);
 }
}
}
