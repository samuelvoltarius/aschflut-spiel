using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Prüfszene --menschenprobe --szenen stab,stabseite --stab ORDNER und speer,speerseite --speer ORDNER (O70, wie Hammermuster).
// Alle Bewegungen einer Klasse nacheinander, mit den Zeiten des Kampfes. Der Speerwurf steht am Ende, danach kehrt der Speer in die Hand zurück.
sealed class Stangenmuster:IDisposable {
 static readonly (float ab,string art)[] Stab={(.7f,"schoepfen1"),(1.167f,"schoepfen2"),(1.634f,"schoepfen3"),(2.8f,"unterstroemung"),(4.1f,"strudel"),(5.4f,"sturzwelle"),(7f,"wassermantel"),(8.2f,"springflut")},
  Speer={(.7f,"speerstoss1"),(1.29f,"speerstoss2"),(2.5f,"tierzeichen"),(4.2f,"speerstoss1"),(5.4f,"speerwurf")};
 readonly (float ab,string art)[] folge;readonly Skelett r;readonly Hammermuster.Ding ding;readonly bool speer;Vector3 ort;Quaternion lage;float flug;
 public float Dauer=>speer?7f:9.8f;public float Abweichung;
 public float Bild(int i,float u){var (frei,ende)=Hammerkampf.Zeiten(folge[i].art);return folge[i].ab+(u<1?u*frei:frei+(u-1)*(ende-frei));}
 public Stangenmuster(Skelett r,string ordner,bool speer){
  this.r=r;this.speer=speer;folge=speer?Speer:Stab;if(ordner!="")ding=new Hammermuster.Ding(ordner,r.pivot);
  r.schlag=new Hammerkampf{gewicht=1,art=folge[0].art,u=0};r.schlag.vorBild=Stelle;
 }
 void Stelle(){
  if(ding==null)return;var s=r.schlag;var hoch=s.Lage*Vector3.up*(speer?Hammerkampf.SpeerVersatz:0);if(flug<=0){ort=s.Ort+hoch;lage=s.Lage;ding.o.transform.SetLocalPositionAndRotation(ort,lage);}
  else if(s.u>=1.5f){float w=Mathf.SmoothStep(0,1,(s.u-1.5f)/.35f);ding.o.transform.SetLocalPositionAndRotation(s.Ort+hoch+(1-w)*(Vector3.forward*2.2f+Vector3.up*.25f),s.Lage);} // Der Speer kehrt zurück, die Hand schließt sich bis u 1,9
  else ding.o.transform.SetLocalPositionAndRotation(ort+lage*Vector3.up*(15*flug)+Vector3.down*(4.9f*flug*flug),lage);
 }
 public void Tick(float t){
  var s=r.schlag;if(ding!=null&&t>.1f&&flug<=0&&s.art!="speerwurf"){var d=r.Welt("middle_01_r")-ding.o.transform.position;Abweichung=Max(Abweichung,Vector3.Cross(d,ding.o.transform.up).magnitude);}
  s.art=folge[0].art;s.u=0;s.gewicht=1;flug=0;
  for(int i=0;i<folge.Length;i++){
   var (frei,ende)=Hammerkampf.Zeiten(folge[i].art);if(t<folge[i].ab||t>=folge[i].ab+ende)continue;
   s.art=folge[i].art;s.u=Hammerkampf.U(t-folge[i].ab,frei,ende);
   if(s.art=="speerwurf"){flug=Max(0,t-folge[i].ab-frei);}
  }
 }
 public void Dispose(){r.schlag=null;ding?.Weg();}
}
}
