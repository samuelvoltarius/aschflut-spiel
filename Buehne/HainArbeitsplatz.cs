using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Arbeitsplätze im Freien: Gras, Kräuter und Büsche weichen, Bäume bleiben stehen (sie sind auch Hindernis).
public sealed partial class Hain {
 readonly List<Vector3> arbeitsplaetze=new List<Vector3>(); // x, z, Halbmesser
 bool ArbeitsplatzFrei(Vector2 q,float rand){foreach(var a in arbeitsplaetze){float r=a.z+rand;if((q-new Vector2(a.x,a.y)).sqrMagnitude<r*r)return true;}return false;}
 bool ArbeitsplatzFrei(Baum b)=>b.art.typ!=0&&b.art.typ!=1&&ArbeitsplatzFrei(new Vector2(b.p.x,-b.p.z),.2f);
 public void ArbeitsplatzFreistellen(Vector2 mitte,float radius){
  if(radius<=0||radius>8||felder==null)return;arbeitsplaetze.Add(new Vector3(mitte.x,mitte.y,radius));var r=Vector2.one*(radius+.5f);FreiNeubewerten(mitte-r,mitte+r);
 }
}
}
