using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A moving support envelope around all five toe rays including the nails.
// Stitch a single continuous surface to the open contour below the ball.
public sealed class Fusskappe {
 readonly Gestrick g;readonly int gelenk,seite;
 readonly int[] kante,haut,nagel;
 public readonly int beginn;
 readonly Vector3[] strahl,punkte,orte,richtung,randNeu;
 readonly float[] abstand;
 readonly static Vector3[] ebene=Normalen();
 Matrix4x4 blick,raum,flaeche,rueck;
 float dicke;
 static Vector3[] Normalen(){
   const int N=36,H=12;
   var d=new Vector3[N*H+4];
   for(int z=0;z<H;z++)for(int x=0;x<N;x++){
      float a=PI*2/N*(x+.5f*(z&1));
      float b=-.28f+z*.153f;
      d[z*N+x]=new Vector3(Cos(a)*Cos(b),Sin(a)*Cos(b),Sin(b));
   }
   d[N*H]=Vector3.down;d[N*H+1]=Vector3.forward;d[N*H+2]=Vector3.left;d[N*H+3]=Vector3.right;
   return d;
 }
 public Fusskappe(Gestrick g,int s,Renderer r,Mesh m,List<Vector3> rv,Mesh form){
    this.g=g;seite=s;var h=g.person;int sign=seite==0?1:-1;
    gelenk=h.rig.mass.nr[seite==0?"ball_l":"ball_r"];
    var mat=r.sharedMaterials;
    int cap=Array.FindIndex(mat,k=>k.name=="sockcap");
    int knit=Array.FindIndex(mat,k=>k.name=="silk");
    if(cap<0||knit<0||cap==knit||mat.Length!=2)throw new System.IO.InvalidDataException("Stirnnaht: Unterteilung");
    // Discard the hidden toe sleeves. The cut is a single closed contour.
    // UV duplicates on the back of the knit share their seam vertices.
    const float cut=.1115f;
    var pts=new List<Vector3>();var indices=new Dictionary<Vector3,int>();
    var rand=new Dictionary<long,(int a,int b)>();
    var sock=new List<int>();var box=new List<int>();
    int Neu(int idx){
      var v=rv[idx];
      if(!indices.TryGetValue(v,out var j)){j=pts.Count;indices.Add(v,j);pts.Add(v);}
      return j;
    }
    void Seite(int j,int k){
       long e=((long)Min(j,k)<<32)|(uint)Max(j,k);
       if(pts[j].y<.036f&&pts[j].z>.086f&&pts[k].z>.086f&&!rand.Remove(e))rand[e]=(j,k);
    }
    var idx=m.GetIndices(knit);
    for(int k=0;k<idx.Length;k+=3){
      int a=idx[k],b=idx[k+1],c=idx[k+2];
      if(rv[a].y<.036f&&(rv[a].z>cut||rv[b].z>cut||rv[c].z>cut))continue;
      int x=Neu(a),y=Neu(b),w=Neu(c);
      sock.Add(x);sock.Add(y);sock.Add(w);
      Seite(x,y);Seite(y,w);Seite(w,x);
    }
    var folge=new Dictionary<int,int>();
    int start=-1;
    foreach(var (a,b) in rand.Values){
       folge.Add(a,b);if(start<0||pts[start].y<pts[a].y)start=a;
    }
    var list=new List<int>();int j0=start;
    do{
       list.Add(j0);j0=folge[j0];
       if(list.Count>folge.Count)throw new System.IO.InvalidDataException("Offener Strumpf");
    }while(j0!=start);
    kante=list.ToArray();int n=kante.Length;randNeu=new Vector3[n];
    if(n!=folge.Count||n<68||n>250)throw new System.IO.InvalidDataException("Stirnnaht: "+n+" von "+folge.Count);
    int first=pts.Count;
    var orient=Vector3.zero;
    for(int j=0;j<n;j++)
       orient+=Vector3.Cross(pts[kante[j]],pts[kante[(j+1)%n]]);
    const int H=46;
    float lauf=Sign(orient.z)*2*PI;
    var dirs=new List<Vector3>(H*n);
    var a0=pts[start];
    float st=Atan2((a0.y+.0435f)/.021f,(a0.x-sign*.191f)/.048f);
    var zs=new float[n];
    for(int j=0;j<n;j++){
      var v=pts[kante[j]];
      float winkel=Atan2((v.y+.0435f)/.021f,(v.x-sign*.191f)/.048f);
      float erwartet=st+lauf*j/n;
      zs[j]=erwartet+Atan2(Sin(winkel-erwartet),Cos(winkel-erwartet));
    }
    for(int i=1;i<5;i++){
      var alt=(float[])zs.Clone();
      for(int j=0;j<n;j++){
        float l=j==0?alt[n-1]-lauf:alt[j-1];float rr=j+1==n?alt[0]+lauf:alt[j+1];
        zs[j]=(l+rr+2*alt[j])*.25f;
      }
    }
    int Spitze(int i,int j)=>i<0?kante[j%n]:first+Min(i*n+(j%n),(H-1)*n);
    for(int i=0;i<H;i++){
      float t=i/(H-1f),phi=Lerp(.081f,PI*.5f,t);
      for(int j=0;j<n;j++){
         if(i+1!=H||j==0){
           float u=Lerp(zs[j],st+lauf*j/n,SmoothStep(0,1,t*1.78f));
           var d=new Vector3(.048f*Cos(u)*Cos(phi),.020f*Sin(u)*Cos(phi),.069f*Sin(phi));
           if(i+1==H)d=new Vector3(0,0,.069f);
           pts.Add(new Vector3(sign*.191f,-.0435f,cut)+d);
           d.x*=sign;dirs.Add(d.normalized);
         }
         int a=Spitze(i-1,j),b=Spitze(i-1,j+1),c=Spitze(i,j),d1=Spitze(i,j+1);
         box.Add(b);box.Add(a);box.Add(c);
         if(c!=d1){box.Add(b);box.Add(c);box.Add(d1);}
      }
    }
    rv.Clear();rv.AddRange(pts);beginn=first;
    form.SetVertices(pts);form.SetUVs(1,pts);form.subMeshCount=2;
    form.SetTriangles(box,cap,false);form.SetTriangles(sock,knit,false);
    strahl=dirs.ToArray();orte=new Vector3[strahl.Length];richtung=new Vector3[strahl.Length];abstand=new float[ebene.Length];
    list.Clear();
    var rest=g.atlas.rest;
    for(int i=0;i<rest.Length;i++)if(rest[i].x*sign>.091f&&rest[i].z>.079f&&rest[i].y<.047f)list.Add(i);
    haut=list.ToArray();
    list.Clear();
    var ng=new List<Vector3>();g.naegel.sharedMesh.GetUVs(1,ng);
    for(int i=0;i<ng.Count;i++)if(ng[i].y<.11f&&ng[i].x*sign>.03f)list.Add(i);
    nagel=list.ToArray();punkte=new Vector3[haut.Length+nagel.Length];
    if(strahl.Length<1000||haut.Length<1000||nagel.Length<100)throw new System.IO.InvalidDataException("Stirnnaht unvollständig");
    if(Ablauf.Test)Ablauf.Log($"Fußspitze {seite} · {strahl.Length} Maschen · {haut.Length} Hautpunkte · {nagel.Length} Nagelpunkte");
 }
 public void Bereit(Matrix4x4 nach,float staerke){
   var r=g.person.rig;
   float sign=seite==0?-1:1;
   var origin=r.stelle[gelenk]+r.hoehe*Vector3.up;
   var offset=new Vector3(-.0014f,.0075f,0);
   var m=Matrix4x4.TRS(origin,r.drehung[gelenk],new Vector3(sign,1,1))*Matrix4x4.Translate(offset);
   blick=m.inverse;raum=nach*m;rueck=raum.inverse;flaeche=rueck.transpose;
   dicke=.00106f*(.81f+.19f*staerke);
 }
 void Referenz(){
   for(int i=0;i<ebene.Length;i++){
      var n=ebene[i];float f=.005f;
      foreach(var p in punkte)if(p.z>=-.0045f)f=Max(f,Vector3.Dot(p,n));
      abstand[i]=f+dicke*(1-.52f*SmoothStep(0,1,InverseLerp(.71f,.99f,-n.y)));
   }
   for(int i=0;i<strahl.Length;i++){
      var q=strahl[i];
      float hi=9;
      for(int j=0;j<ebene.Length;j++)hi=Max(hi,Vector3.Dot(q,ebene[j])/abstand[j]);
      Vector3 a=Vector3.zero;
      for(int j=0;j<ebene.Length;j++){
        float f=Max(0,Vector3.Dot(q,ebene[j])/abstand[j]-hi*.979f);
        a+=ebene[j]*(f*f);
      }
      orte[i]=q/hi;richtung[i]=a.normalized;
   }
 }
 // This function runs on the pool with frozen animation matrices.
 public void Spannen(Vector3[] p,Vector3[] n){
    var pos=Vector3.zero;var n0=Vector3.zero;
    foreach(var j in kante)pos+=rueck.MultiplyPoint3x4(p[j]);
    pos*=1f/kante.Length;
    Vector3 letztes=rueck.MultiplyPoint3x4(p[kante[kante.Length-1]])-pos;
    foreach(var j in kante){
        var pt=rueck.MultiplyPoint3x4(p[j])-pos;
        n0+=Vector3.Cross(letztes,pt);letztes=pt;
    }
    if(n0.z<0)n0=-n0;
    var q=Quaternion.FromToRotation(Vector3.forward,n0.normalized);
    var mv=Matrix4x4.TRS(pos,q,Vector3.one);
    var lokal=mv.inverse*blick;
    var aus=raum*mv;var norm=flaeche*Matrix4x4.Rotate(q);
    int i=0;
    foreach(int k in haut)punkte[i++]=lokal.MultiplyPoint3x4(g.atlas.ort[k]);
    foreach(int k in nagel)punkte[i++]=lokal.MultiplyPoint3x4(g.zehen[k]);
    if(StoffKern.an)StoffKern.Kappe(punkte,ebene,strahl,orte,richtung,dicke);
    else Referenz();
    for(i=0;i<strahl.Length;i++){
       var j=beginn+i;
       p[j]=aus.MultiplyPoint3x4(orte[i]);n[j]=norm.MultiplyVector(richtung[i]).normalized;
    }
    // Ease the jagged cut into the first circular row. Work in metres at
    // the foot rather than using the actor's current display scale. Apply
    // all updates together so the last stitch cannot pull on the first.
    int count=kante.Length;
    for(i=0;i<count;i++){
       var j=kante[i];var old=p[j];
       var move=.25f*(p[kante[(i+count-1)%count]]+p[kante[(i+1)%count]]-2*old)+.138f*(p[beginn+i]-old);
       var r=rueck.MultiplyVector(move);
       var nn=raum.transpose.MultiplyVector(n[j]).normalized;
       r+=nn*Max(0,.00026f-Vector3.Dot(r,nn));
       randNeu[i]=old+raum.MultiplyVector(r);
    }
    for(i=0;i<count;i++)p[kante[i]]=randNeu[i];
 }
}
}
