using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Recessed insert on the rigid shoe last. Rasterize the underside of
// the moving foot or the stocking into each shoe's own tangent frame.
public sealed class Fussbett:IDisposable {
 const int U=32,R=U+1;
 static float[] tabelle;
 static float[] profil=>tabelle??=Mass.Roh("Bett");
 readonly Spielerin h;
 readonly int id,seite;
 readonly float vorzeichen;
 readonly MeshRenderer ausgabe;
 readonly Mesh netz;
 readonly Vector3[] sitz,polster;
 readonly float[] leer,abstand,feder;
 readonly int n;
 readonly float z0,dz;
 readonly Vector3 ursprung;
 float last;
 bool an;
 public float hinten,vorn,kontakt,druck;
 public Fussbett(Spielerin h,int seite){
   this.h=h;this.seite=seite;
   var r=h.rig;id=r.mass.nr[seite==0?"foot_l":"foot_r"];
   ursprung=Daten.V(r.mass.rest,3*id);vorzeichen=seite==0?-1:1;
   var obj=Daten.Gruppe(seite==0?"Fußbett.l":"Fußbett.r",h.ort);
   netz=new Mesh{name="Leder · Innensohle"};netz.MarkDynamic();
   obj.AddComponent<MeshFilter>().sharedMesh=netz;ausgabe=obj.AddComponent<MeshRenderer>();
   ausgabe.sharedMaterial=h.MaterialFuer("footbed");ausgabe.enabled=false;
   ausgabe.shadowCastingMode=ShadowCastingMode.Off;ausgabe.lightProbeUsage=LightProbeUsage.Off;
   ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
   n=profil.Length/4;z0=profil[0];dz=(profil[(n-1)*4]-z0)/(n-1);
   sitz=new Vector3[n*R];polster=new Vector3[n*R];
   var uv=new Vector2[n*R];var referenz=new Vector3[n*R];
   abstand=new float[n*R];feder=new float[n*R];leer=new float[n*R];
   var indices=new int[(n-1)*U*6];
   int k=0;
   for(int a=0;a<n;a++){
     int p=4*a;float z=profil[p],up=profil[p+3];float rand=Min(a,n-1-a);
     for(int b=0;b<=U;b++){
       int i=a*R+b;float x=b/(float)U;
       float xx=Lerp(profil[p+1]+.00034f,profil[p+2]-.00034f,x);
       var point=new Vector3(vorzeichen*xx,up,z);
       sitz[i]=polster[i]=point-ursprung;uv[i]=new Vector2(x,(float)a/(n-1));
       referenz[i]=new Vector3(-point.x,up,z);
       float w=SmoothStep(0,1,InverseLerp(0,3.8f,Min(Min(b,U-b),rand)));
       float heel=Exp(-Pow((z+.004f)/.035f,2));
       float pad=SmoothStep(0,1,InverseLerp(.116f,.063f,z));
       float spring=SmoothStep(0,1,InverseLerp(.15f,.183f,z));
       float high=.00568f+.00146f*pad-.0034f*heel-.00146f*spring;
       leer[i]=Lerp(-.0007f,high,w);
       if(b==U||a==n-1)continue;
       int v=seite==0?1:R,u=seite==0?R:1;
       indices[k++]=i;indices[k++]=i+v;indices[k++]=i+u;
       indices[k++]=i+u;indices[k++]=i+v;indices[k++]=i+R+1;
     }
   }
   netz.vertices=sitz;netz.uv=uv;netz.SetUVs(1,referenz);netz.triangles=indices;
 }
 public void Probe(System.IO.BinaryWriter w){
   var m=h.ort.worldToLocalMatrix*ausgabe.transform.localToWorldMatrix;
   foreach(var v in polster){var a=m.MultiplyPoint3x4(v);w.Write(a.x);w.Write(a.y);w.Write(a.z);}
 }
 public void Sicht(){if(!h.lagen[5]){an=false;ausgabe.enabled=false;}}
 public void Anfang(float anteil){
    var r=h.rig;var t=ausgabe.transform;
    t.SetLocalPositionAndRotation(r.stelle[id]+Vector3.up*r.hoehe,r.drehung[id]);
    last=Clamp01(anteil);hinten=vorn=.1f;
    Array.Copy(leer,abstand,leer.Length);
 }
 public Matrix4x4 LokaleForm(Transform ziel)=>ausgabe.transform.worldToLocalMatrix*ziel.localToWorldMatrix;
 internal void Erfasse(Vector3[] p,Matrix4x4 mat){
   var f=new StoffKern.Bett{n=n,dz=dz,z0=z0,s=vorzeichen,hinten=hinten,vorn=vorn,offset=ursprung,mat=mat};
   StoffKern.Auflage(ref f,p,profil,abstand);
   hinten=f.hinten;vorn=f.vorn;
 }
 public void Erfasse(Vector3 p){
    float z=p.z+ursprung.z,y=p.y+ursprung.y;
    if(z<z0||z>z0+(n-1)*dz||y>.018f)return;
    int a=Clamp(RoundToInt((z-z0)/dz),0,n-1),k=4*a;
    float diff=y-profil[k+3];if(diff>.011f)return;
    float x=vorzeichen*(p.x+ursprung.x);
    float w=(profil[k+2]-profil[k+1]-.00068f)/U;
    int b=RoundToInt((x-profil[k+1]-.00034f)/w);
    if(b<0||b>U)return;
    if(z<.024f)hinten=Min(hinten,diff);
    if(z>.098f&&z<.161f)vorn=Min(vorn,diff);
    float kante=w*w*79;
    for(int i=Max(0,a-2);i<=Min(n-1,a+2);i++){
      float d=diff+.00011f*Abs(a-i);
      for(int j=Max(0,b-2);j<=Min(U,b+2);j++){
        int idx=i*R+j;
        float g=d+kante*(b-j)*(b-j);
        if(g<abstand[idx])abstand[idx]=g;
      }
    }
 }
 public void Kontakt(float dt){Rechne(dt);Zeige();}
 // Nur Zahlen, darf neben dem anderen Fuß laufen; Zeige() lädt danach auf dem Hauptfaden hoch.
 internal void Rechne(float dt){
   float f=an?1-Exp(-Max(0,dt)*27):1;
   float kraft=0;int zahl=0;
   for(int i=0;i<abstand.Length;i++){
      float dist=Clamp(abstand[i]-.000081f,-.00068f,leer[i]);
      float s=Min(leer[i]-.00021f*last,dist);
      float komp=Max(0,leer[i]-s);
      kraft+=komp;
      if(komp>.000173f)zahl++;
      // The material rebounds only into free space.
      feder[i]=Min(s,Lerp(feder[i],s,f));
   }
   for(int y=1;y<n-1;y++)for(int x=1;x<U;x++){
      int i=y*R+x;
      float glatt=feder[i]*.39f+.1525f*(feder[i-1]+feder[i+1]+feder[i-R]+feder[i+R]);
      polster[i].y=sitz[i].y+Min(glatt,feder[i]+.000215f);
   }
   kontakt=(float)zahl/abstand.Length;druck=last*kraft/Max(1,zahl);
 }
 internal void Zeige(){
   netz.vertices=polster;netz.RecalculateNormals();
   ausgabe.enabled=true;an=true;
 }
 public void Dispose(){
   if(ausgabe)Daten.Entferne(ausgabe.gameObject);
   Daten.Entferne(netz);
 }
}
}
