using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Prüfbild der ganzen Heldin ohne Nachbarfigur oder Wand davor: gewünschte Richtung, sonst die nächste freie, höchstens 50 Grad daneben.
 void ProbenBlick(Fahrt f,Vector3 ziel,float neigung,float drehung,float abstand,System.Action<string> info=null){
  var fremd=new List<Bounds>();
  foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
   if(!r.enabled||!r.gameObject.activeInHierarchy||r.transform.IsChildOf(held.ort))continue;var b=r.bounds;
   // Nur mannsgroße Dinge; Gelände und Häuser prüft die Begehbarkeit, Kraut stört nicht.
   if(b.size.y<.9f||b.size.y>3||b.size.x>3||b.size.z>3||(b.center-held.ort.position).magnitude<.5f)continue;fremd.Add(b);
  }
  float Stoerung(float w){
   var d=new Vector3(Mathf.Sin(w)*Mathf.Cos(neigung),Mathf.Sin(neigung),-Mathf.Cos(w)*Mathf.Cos(neigung));float s=0;
   for(float t=.9f;t<=abstand+.31f;t+=.2f){
    var p=ziel+d*t;if(!f.g.Frei(new Vector2(p.x,-p.z),.3f,true,true))s++;
    foreach(var b in fremd){var e=b;e.Expand(.5f);if(e.Contains(p))s+=2;}
   }
   return s;
  }
  float best=drehung,wert=float.MaxValue;
  foreach(int k in new[]{0,1,-1,2,-2,3,-3,4,-4,5,-5}){float w=drehung+k*.17f,s=Stoerung(w);if(s<wert){wert=s;best=w;}if(s==0)break;}
  if(wert>0)info?.Invoke("Blick nicht ganz frei, Störung "+wert.ToString("F0"));
  Blick(ziel,neigung,best,abstand);
 }
}
}
