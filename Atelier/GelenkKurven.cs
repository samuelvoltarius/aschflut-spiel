using UnityEngine;
using System;
namespace Aschflut {
// Store rotations relative to each joint's parent. Interpolating two global
// hand positions cuts the corner and makes the arm shrink halfway through.
public static class GelenkKurven {
 static void Setze(float[] d,int i,Vector3 p,Quaternion q){
  d[i]=p.x;d[i+1]=p.y;d[i+2]=p.z;
  d[i+3]=q.x;d[i+4]=q.y;d[i+5]=q.z;d[i+6]=q.w;
 }
 public static void Binde(Mass m){
   m.parent=Array.ConvertAll(m.parents,n=>string.IsNullOrEmpty(n)?-1:m.nr[n]);
   float[] d=m.daten;int len=m.names.Length;
   var q=new Quaternion[1024];
   foreach(var c in m.clips){
     if(c.count>q.Length)Array.Resize(ref q,c.count);
     for(int frame=0;frame<c.count;frame++){
       int offset=c.offset+c.length*frame;
       for(int j=len-1;j>=0;j--){
         int id=m.folge[j],parent=m.parent[id];if(parent<0)continue;
         int start=offset+7*id,p=offset+7*parent;
         var inv=Quaternion.Inverse(Daten.Q(d,p+3));
         Setze(d,start,inv*(Daten.V(d,start)-Daten.V(d,p)),(inv*Daten.Q(d,start+3)).normalized);
       }
     }
     // A release can be snapped to the next recorded frame. Do not let a
     // temporal smoothing window move that physical pose off its key.
     float[] glaetten=null;
     if(c.sample!=null&&c.sample.Length>0){
       if(c.sample.Length!=8||c.sample.Length!=c.marks.Length)throw new System.IO.InvalidDataException("Unvollständige Folge "+c.name);
       glaetten=new float[c.count];
       for(int n=0;n<c.sample.Length;n++){
         var a=c.sample[n];var marke=c.marks[n];
         if(a.stamp!=marke.stamp||a.at<marke.t||a.at>marke.t+marke.end||marke.t+marke.end>c.duration)throw new System.IO.InvalidDataException("Falsche Reihenfolge "+c.name);
         marke.start=a.at-marke.t;
       }
       for(int frame=0;frame<c.count;frame++){
         float t=c.duration*frame/(c.count-1),dist=10;
         foreach(var a in c.sample)dist=Mathf.Min(dist,Mathf.Abs(t-a.at));
         glaetten[frame]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.021f,.139f,dist));
       }
     }
     float width=0;
     switch(c.name){
       case "brille":width=.049f;break;
       case "hand":case "stab":case "klinge":case "bogen":width=.037f;break;
       case "studie":width=.036f;break;
       case "mond":case "tango":width=.028f;break;
       case "faust":width=.033f;break;
     }
     if(width==0)continue;
     float beta=width*(c.count-1)/c.duration;
     int radius=Mathf.CeilToInt(2.55f*beta);
     var weight=new float[radius+1];
     for(int k=0;k<=radius;k++)weight[k]=Mathf.Exp(-k*k/(2*beta*beta));
     for(int j=0;j<len;j++){
       string name=m.names[j];
       if(name.StartsWith("toe")||name.StartsWith("ball")||name.StartsWith("foot")||name.StartsWith("calf")||name.StartsWith("thigh")||name=="pelvis"||name=="Root")continue;
       int start=c.offset+7*j;
       for(int frame=0;frame<c.count;frame++)q[frame]=Daten.Q(d,start+frame*c.length+3);
       for(int frame=0;frame<c.count;frame++){
         int p=start+frame*c.length;
         var mid=q[frame];Vector4 sum=default;
         for(int k=-radius;k<=radius;k++){
           var v=q[Mathf.Clamp(frame+k,0,c.count-1)];
           float w=weight[Mathf.Abs(k)]*(Quaternion.Dot(mid,v)<0?-1:1);
           sum+=new Vector4(v.x*w,v.y*w,v.z*w,v.w*w);
         }
         var neu=new Quaternion(sum.x,sum.y,sum.z,sum.w).normalized;
         Setze(d,p,Daten.V(d,p),glaetten==null?neu:Quaternion.SlerpUnclamped(mid,neu,glaetten[frame]));
       }
     }
   }
 }
 public static void Zerlege(Mass m,Vector3[] pos,Quaternion[] rot){
   for(int j=m.folge.Length-1;j>=0;j--){
    int id=m.folge[j],parent=m.parent[id];if(parent<0)continue;
    var q=Quaternion.Inverse(rot[parent]);
    pos[id]=q*(pos[id]-pos[parent]);rot[id]=q*rot[id];
   }
 }
 public static void Verbinde(Mass m,Vector3[] pos,Quaternion[] rot){
   foreach(int id in m.folge){
    int parent=m.parent[id];if(parent<0)continue;
    pos[id]=pos[parent]+rot[parent]*pos[id];rot[id]=rot[parent]*rot[id];
   }
 }
}
}
