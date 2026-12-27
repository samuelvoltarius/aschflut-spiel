using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Geraffter Rock auf der Flucht: Kleid und Schürze heben sich vorn zu den Händen. Darunter Schuhe und Strümpfe.
internal sealed partial class Altfrau {
 readonly List<(SkinnedMeshRenderer r,int form)> raffbar=new List<(SkinnedMeshRenderer,int)>();
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 void Raffbar(SkinnedMeshRenderer r){
  var m=r.sharedMesh;var p=m.vertices;var d=new Vector3[p.Length];
  for(int i=0;i<p.Length;i++){
   var q=p[i];if(Abs(q.x)>.41f)continue;float tief=S(.90f,.10f,q.y),vorn=Lerp(.45f,1,S(-.16f,.12f,q.z)),griff=Exp(-Pow((q.y-.80f)/.13f,2))*S(0,.12f,q.z);
   // Der Saum steigt, der Stoff staut sich unter den Händen in Falten und fällt etwas zusammen.
   float falte=Sin(q.x*58+q.y*9);d[i]=new Vector3(-q.x*.16f*tief+(Sign(q.x)*.20f-q.x)*.30f*griff,.225f*tief*vorn+.05f*griff,.030f*griff+.075f*S(.75f,.35f,q.y)*S(.0f,.14f,q.z)+.012f*falte*S(.95f,.70f,q.y)*vorn);
  }
  int k=m.blendShapeCount;m.AddBlendShapeFrame("Raffen",100,d,null,null);r.sharedMesh=null;r.sharedMesh=m;raffbar.Add((r,k));
 }
 void Raffen(){foreach(var x in raffbar)if(x.r)x.r.SetBlendShapeWeight(x.form,100*Regung.Raffung);}
 // Einfache Lederschuhe und Wollstrümpfe, aus Querschnitten gezogen.
 void Schuhe(){
  var nr=sk.mass.nr;Vector3 Ort(string n)=>Daten.V(sk.mass.rest,3*nr[n]);const int rund=18;
  foreach(string e in new[]{"_l","_r"}){
   int fuss=nr["foot"+e],wade=nr["calf"+e];var f=Ort("foot"+e);var knie=Ort("calf"+e);var zeh=nr.TryGetValue("ball"+e,out int bn)?Daten.V(sk.mass.rest,3*bn):f+Vector3.forward*.12f;
   var vor=new Vector3(zeh.x-f.x,0,zeh.z-f.z).normalized;var quer=Vector3.Cross(Vector3.up,vor);
   var v=new List<Vector3>();var g=new List<BoneWeight>();var t=new List<int>();
   void Netz(int ringe){int a=v.Count-ringe*rund;for(int i=0;i<ringe-1;i++)for(int k=0;k<rund;k++){int x=a+i*rund+k,y=a+i*rund+(k+1)%rund;t.Add(x);t.Add(x+rund);t.Add(y);t.Add(y);t.Add(x+rund);t.Add(y+rund);}}
   // Länge vor dem Knöchel, halbe Breite, Höhe
   var form=new[]{(-.078f,.004f,.030f),(-.072f,.024f,.062f),(-.050f,.034f,.092f),(-.010f,.037f,.104f),(.030f,.039f,.092f),(.070f,.044f,.070f),(.110f,.047f,.055f),(.145f,.043f,.046f),(.170f,.030f,.036f),(.182f,.006f,.022f)};
   foreach(var (l,b,h) in form)for(int k=0;k<rund;k++){float w=2*PI*k/rund,c=Cos(w),s=Sin(w);var q=new Vector3(f.x,0,f.z)+vor*l+quer*(b*Sign(c)*Pow(Abs(c),.8f));q.y=.004f+h*.5f+h*.5f*(s<0?-Pow(-s,.45f):Pow(s,.85f));v.Add(q);g.Add(new BoneWeight{boneIndex0=fuss,weight0=1});}
   Netz(form.Length);int schuh=t.Count;
   var hoch=new[]{(.055f,.040f),(.10f,.039f),(.16f,.039f),(.24f,.046f),(.30f,.050f)};
   foreach(var (y,rad) in hoch){var m=Vector3.Lerp(f,knie,InverseLerp(f.y,knie.y,y));m.y=y;float w0=S(.05f,.13f,y);for(int k=0;k<rund;k++){float w=2*PI*k/rund;v.Add(m+quer*(rad*Cos(w))+vor*(rad*1.06f*Sin(w)-.004f));g.Add(new BoneWeight{boneIndex0=wade,weight0=w0,boneIndex1=fuss,weight1=1-w0});}}
   Netz(hoch.Length);
   void Teil(string name,int farbe,List<int> tri){
    var x=new Mesh{name="Alte · "+name+e};var p=v.ToArray();x.vertices=p;Faden(p,out var a,out var b);x.uv=new Vector2[p.Length];x.uv2=a;x.uv3=b;x.boneWeights=g.ToArray();x.bindposes=hof.mantel.sharedMesh.bindposes;x.SetTriangles(tri,0);x.RecalculateNormals();
    // Flächen nach außen drehen, falls die Knochenlage gespiegelt ist.
    var n=x.normals;float aus=0;foreach(int i in tri){var mitte=i<form.Length*rund?new Vector3(f.x,.045f,f.z)+vor*Vector3.Dot(p[i]-f,vor):Vector3.Lerp(f,knie,InverseLerp(f.y,knie.y,p[i].y));aus+=Vector3.Dot(n[i],p[i]-mitte);}
    if(aus<0){for(int i=0;i<tri.Count;i+=3)(tri[i],tri[i+1])=(tri[i+1],tri[i]);x.SetTriangles(tri,0);x.RecalculateNormals();}x.RecalculateBounds();Tuch(x,farbe,hof.mantel);
   }
   Teil("Schuh",0x3A2A20,t.GetRange(0,schuh));Teil("Strumpf",0x6E665A,t.GetRange(schuh,t.Count-schuh));
  }
 }
}
}
