using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Wer mit anderen zusammensteht, dreht sich ihnen ein Stück zu. Nur für das Bild: Ort, Weg und gemerkter Blick bleiben unberührt.
public partial class Fahrt {
 internal const float RundeNah=2.8f,RundeGrad=42; // m, höchstens so weit weg vom eigenen Blick
 sealed class Zuwendung{public float grad,zeit;}
 readonly Dictionary<string,Zuwendung> dorfZuwendung=new Dictionary<string,Zuwendung>(System.StringComparer.Ordinal);
 Vector2 DorfZueinander(DorfPerson a,Vector2 ort,Vector2 blick){
  float soll=0;
  if(DorfGesellig(a)&&!DorfSchlaeft(a.id)){
   Vector2 hin=default;foreach(var b in Dorf.leute){if(b==a||b.stufe!=0&&b.stufe!=2||DorfSchlaeft(b.id))continue;var o=DorfOrt(b.id);if(!o.HasValue)continue;var d=o.Value-ort;float l=d.magnitude;if(l<RundeNah&&l>.05f)hin+=d/l*(RundeNah-l+.4f);}
   if(hin.sqrMagnitude>.01f&&blick.sqrMagnitude>.0001f)soll=Mathf.Clamp(Vector2.SignedAngle(blick,hin)*.75f,-RundeGrad,RundeGrad);
  }
  // Mit 60 Grad je Sekunde, damit niemand ruckt, wenn jemand dazukommt.
  if(!dorfZuwendung.TryGetValue(a.id,out var z))dorfZuwendung[a.id]=z=new Zuwendung{grad=soll,zeit=k.zeit};
  float dt=k.zeit-z.zeit;z.grad=dt<0||dt>1?soll:Mathf.MoveTowards(z.grad,soll,60*dt);z.zeit=k.zeit;
  if(z.grad==0)return blick;float w=z.grad*Mathf.Deg2Rad,c=Mathf.Cos(w),s=Mathf.Sin(w);return new Vector2(blick.x*c-blick.y*s,blick.x*s+blick.y*c);
 }
}
}
