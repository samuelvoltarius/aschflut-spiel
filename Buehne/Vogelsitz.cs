using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Contact is solved in perch coordinates after sampling and crossfading.
// Keep uncorrected animation transforms for interpolation on the next step.
public sealed class Vogelsitz {
 readonly Gestalt gast;
 readonly int a,b;
 readonly Vector3[][] h=new Vector3[3][];
 Quaternion la,lb;Vector3 unten;
 bool zurueck;
 public Vogelsitz(Gestalt g){
    gast=g;a=g.daten.name=="Wappen4"?8:6;b=a==8?11:8;
    var index=new[]{1,a,b};
    for(int q=0;q<3;q++){
       var v=g.daten.satz.objects[index[q]].cut;
       h[q]=new Vector3[v.Length/3];
       for(int j=0;j<h[q].Length;j++)h[q][j]=Daten.V(v,3*j);
    }
 }
 public void Roh(){
    if(!zurueck)return;
    zurueck=false;
    gast.knoten[0].localPosition=unten;
    gast.knoten[a].localRotation=la;gast.knoten[b].localRotation=lb;
 }
 float Tief(int q,int i,Matrix4x4 zu){
    var row=(zu*gast.knoten[i].localToWorldMatrix).GetRow(1);
    float m=float.PositiveInfinity;
    foreach(var v in h[q])m=Min(m,v.x*row.x+v.y*row.y+v.z*row.z+row.w);
    return m;
 }
 public float Fuss()=>Tief(0,1,Matrix4x4.identity);
 public float Fluegel()=>Min(Tief(1,a,Matrix4x4.identity),Tief(2,b,Matrix4x4.identity));
 public void Lage(string verb,float time){
   var p=gast.knoten[0];var ua=gast.knoten[a];var ub=gast.knoten[b];
   la=ua.localRotation;lb=ub.localRotation;unten=p.localPosition;zurueck=true;
   var zu=gast.ort.worldToLocalMatrix;
   float fuss=Tief(0,1,zu);
   float abflug=SmoothStep(0,1,InverseLerp(.012f,.114f,gast.knoten[1].localPosition.y));
   float hub=verb=="idle"?0:abflug*(.241f+.032f*Sin(time*12.08f));
   if(verb=="flug")hub+=.091f;
   p.localPosition=unten+Vector3.up*(hub-fuss);
   void Falte(int q,int i,float seite,Quaternion start){
      var w=gast.knoten[i];
      Quaternion bei(float grad)=>Quaternion.AngleAxis(grad,new Vector3(-1,0,seite*.806f))*start;
      // Find the lowest admissible feather angle for this pose. Bias a few
      // millimetres off the stone so the transition stays continuous.
      float luft=Tief(q,i,zu);
      if(luft>=.017f)return;
      float min=0,max=38;
      for(int j=0;j<10;j++){
          float winkel=(min+max)*.5f;
          w.localRotation=bei(winkel);
          if(Tief(q,i,zu)<.017f)min=winkel;else max=winkel;
      }
      w.localRotation=bei(max);
   }
   Falte(1,a,1,la);Falte(2,b,-1,lb);
 }
}
}
