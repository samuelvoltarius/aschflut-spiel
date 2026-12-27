using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A narrow band of signed tangent planes around the skinned leg surface.
// The previous substep already resolves broad, high-speed capsule contacts.
// This pass works on the details those capsules cannot represent, including
// the undersides of independent veils as they move around a bent knee.
public sealed class BeinKontakt {
 const int U=48,V=60,D=64;
 const float d=40;
 readonly int[] feld=new int[U*V*D];
 readonly Vector3[] punkt,norm;
 readonly int[] next,besetzt;
 int nummer;
 readonly BeinAtlas atlas;
 public BeinKontakt(BeinAtlas a){
    atlas=a;punkt=a.ort;norm=a.normal;
    besetzt=new int[punkt.Length];next=new int[punkt.Length];
 }
 static int Index(Vector3 q){
    int i=(int)(q.x*d+24),j=(int)(q.y*d+7),k=(int)(q.z*d+31);
    if(i<1||i>=U-1||j<1||j>=V-1||k<1||k>=D-1)return -1;
    return (k*V+j)*U+i;
 }
 public void Tick(){
   for(int i=0;i<nummer;i++)feld[besetzt[i]]=0;
   nummer=0;
   for(int i=0;i<punkt.Length;i++){
     if(atlas.rest[i].y>1.117f||atlas.rest[i].y<.048f)continue;
     int k=Index(punkt[i]);if(k<0)continue;
     if(feld[k]==0)besetzt[nummer++]=k;
     next[i]=feld[k];feld[k]=1+i;
   }
 }
 public void Beruehre(int start,Vector3[] p,float distanz,float[] inv=null){
    if(StoffKern.an){StoffKern.Beinkontakt(start,p,distanz,feld,next,punkt,norm,inv);return;}
    for(int j=start;j<p.Length;j++)if(p[j].y<1.002f&&(inv==null||inv[j]!=0))Beruehre(ref p[j],distanz);
 }
 public void Beruehre(ref Vector3 q,float distanz){
   if(q.y>1.224f||q.y<.024f)return;
   int t=Index(q);if(t<0)return;
   float best=.000625f;int nearest=-1;
   for(int a=-U*V;a<=U*V;a+=U*V)
    for(int b=-U;b<=U;b+=U)
     for(int c=t+a+b-1;c<=t+a+b+1;c++)
      for(int k=feld[c]-1;k>=0;k=next[k]-1){
        ref var p=ref punkt[k];
        float x=p.x-q.x,y=p.y-q.y,z=p.z-q.z;
        float d2=x*x+y*y+z*z;
        if(d2<best){best=d2;nearest=k;}
      }
   if(nearest<0)return;
   var n=norm[nearest];var dx=q-punkt[nearest];
   float gap=Vector3.Dot(n,dx);
   if(gap<distanz)q+=n*(distanz-gap);
 }
}
}
