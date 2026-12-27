using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Foot correction in the unloaded foot frame. Converted from the authored
// pedis profile. Millimetres inside Profil, metres everywhere else.
public sealed class Fussform {
 public const float Winkel=.4475f;
 readonly Spielerin h;
 readonly SkinnedMeshRenderer[] teile;
 readonly int[] index;
 static readonly Dictionary<Mesh,Mesh> formen=new Dictionary<Mesh,Mesh>();
 public Fussform(Spielerin h){
   this.h=h;teile=new[]{h.rig.beine,(SkinnedMeshRenderer)h.typ["Nägel"],(SkinnedMeshRenderer)h.typ["Strumpf.l"],(SkinnedMeshRenderer)h.typ["Strumpf.r"]};
   index=new int[teile.Length];
   for(int i=0;i<teile.Length;i++){
     var r=teile[i];var quelle=r.sharedMesh;
     if(!formen.TryGetValue(quelle,out var m)){
        m=UnityEngine.Object.Instantiate(quelle);m.name=quelle.name+" · Längsgewölbe";
        ProfilAnlegen(r,m);formen[quelle]=m;
     }
     r.sharedMesh=m;index[i]=m.blendShapeCount-1;
   }
 }
 public void Setzen(){
   float last=h.lagen[5]?0:100;
   for(int j=0;j<teile.Length;j++)teile[j].SetBlendShapeWeight(index[j],last);
 }
 static float G(float x,float s)=>Exp(-(x*x)/(s*s));
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 static Vector3 Profil(float x,float y,float z){
    float heel=S(39,-12,z)*S(113,44,y);
    float sole=S(34,5,y),outside=S(-15,36,x),back=S(4,-34,z);
    float rear=G(z+8,43),ankle=G(y-68,24),side=Clamp((x-5)/25,-1,1);
    float u=-5.4f*heel+side*G(y-21,23)*rear*2.88f;
    float w=-(16.94f*G(y-23,32)+5.49f*G(y-6,29))*heel;
    w-=9.5f*G(z-1,24)*G(y-2,14);
    float v=-sole*(2.63f*G(z-5,26)+1.08f*G(z-12,31));
    v+=G(z+19,7)*sole*1.22f;
    float arch=G(z-68,43);
    v+=sole*arch*(6.26f-12.14f*outside);
    u+=arch*(1-outside)*3.42f;
    v-=sole*(2.62f*G(z-141,23)*G(x+13,26)+2.17f*G(z-125,22)*G(x-41,15));
    u+=side*G(z-136,23)*G(y-19,17)*2.22f;
    float outer=G(y-63,14)*G(z+5,16)*S(11,26,x);
    float inner=G(y-76,15)*G(z-6,15)*S(-6,-19,x);
    float head=G(y-27,12)*G(z-76,17)*outside;
    u+=6.95f*outer-6.02f*inner+3.06f*head;
    u+=side*rear*(1.68f*ankle-2.94f*G(y-96,26));
    float groove=G(Abs(x-3)-14,8.6f),achilles=G(y-85,43)*back;
    u-=side*back*G(y-78,42)*3.39f;
    w+=achilles*(4.17f*groove+2.32f-3.18f*G(x-3,9));
    w+=2.21f*G(z-28,19)*G(y-72,12);
    float top=S(14,32,y)*S(138,51,y)*S(12,43,z)*S(171,129,z);
    float fan=S(31,155,z);
    float Strang(float root,float tip,float width)=>G(x-(root+(tip-root)*fan),width);
    float ridge=1.38f*Strang(-6,-26,5.25f)+1.11f*Strang(2,-2.5f,4.14f)+.92f*Strang(7,13,4.14f)+.82f*Strang(10,27,3.98f)+.64f*Strang(13,40,4.1f);
    v+=top*(ridge-.22f+1.63f*G(x+10,29)*G(z-82,34));
    w+=top*(ridge-.17f)*.483f;
    u+=S(116,204,z)*(.069f*(x-6)-.84f);
    v+=S(130,167,z)*(-1.41f*G(z-169,12)*S(16,7,y)-.72f*G(z-179,12)*S(10,22,y));
    w+=S(148,205,z)*(1.12f-.021f*x);
    float boden=-.022f,b=y+v;
    if(b<5){
      float a=Clamp01((b-boden)/(5-boden));
      v+=boden+(5-boden)*a*a*(2-a)-b;
    }
    return new Vector3(u,v,w);
 }
 void ProfilAnlegen(SkinnedMeshRenderer r,Mesh m){
   var welt=r.transform.localToWorldMatrix;var inv=welt.inverse;
   var rest=m.vertices;var normal=m.normals;var bw=m.boneWeights;var knochen=r.bones;
   float co=Cos(Winkel),si=Sin(Winkel);
   int n=rest.Length;
   var pos=new Vector3[n];var dn=new Vector3[n];var delta=new Vector3[n];
   var typ=Array.ConvertAll(knochen,k=>k.name.StartsWith("foot_")?1:k.name.StartsWith("toe")||k.name.StartsWith("ball_")?2:0);
   Vector3 Ursprung(string name)=>Daten.V(h.rig.mass.rest,3*h.rig.mass.nr[name]);
   var l=Ursprung("foot_l");var rechts=Ursprung("foot_r");var bl=Ursprung("ball_l")-l;var br=Ursprung("ball_r")-rechts;
   int count=0;
   for(int j=0;j<n;j++){
     var p=welt.MultiplyPoint3x4(rest[j]);pos[j]=rest[j];
     if(p.y>.224f)continue;
     int s=p.x<0?-1:1;
     var a=s<0?l:rechts;var b=s<0?bl:br;
     var gewicht=bw[j];float foot=0,ball=0;
     void Plus(int nr,float f){if(f>0){if(typ[nr]==1)foot+=f;else if(typ[nr]==2)ball+=f;}}
     Plus(gewicht.boneIndex0,gewicht.weight0);Plus(gewicht.boneIndex1,gewicht.weight1);
     Plus(gewicht.boneIndex2,gewicht.weight2);Plus(gewicht.boneIndex3,gewicht.weight3);
     float c=1+(co-1)*foot,d=si*foot;
     Vector3 pf=p-a;
     float y=c*pf.y+d*pf.z+ball*(b.y*(co-1)+b.z*si);
     float z=c*pf.z-d*pf.y+ball*(b.z*(co-1)-b.y*si);
     var profile=Profil(pf.x*s*1000,y*1000+78.6f,z*1000);
     float w=.001f*S(.224f,.148f,p.y),det=c*c+d*d;
     delta[j]=inv.MultiplyVector(w*new Vector3(s*profile.x,(c*profile.y-d*profile.z)/det,(d*profile.y+c*profile.z)/det));
     pos[j]+=delta[j];count++;
   }
   m.vertices=pos;m.RecalculateNormals();
   var flat=m.normals;m.vertices=rest;m.normals=normal;
   for(int i=0;i<n;i++)if(delta[i].sqrMagnitude>1e-19&&flat[i].sqrMagnitude>.8f){
     float f=S(.227f,.157f,welt.MultiplyPoint3x4(rest[i]).y);dn[i]=(flat[i]-normal[i])*f;
   }
   m.AddBlendShapeFrame("Barfuß",100,delta,dn,null);
   if(Ablauf.Test)Ablauf.Log($"Fußprofil · {r.name} · {count} Punkte");
 }
}
}
