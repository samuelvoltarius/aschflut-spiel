using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Messung für --miederprobe: gezeichnete Seide gegen den Leib, ohne Arme.
public sealed partial class Seidenbahn {
 // Größter Abstand in Metern: Saum über die vorderen vier Fünftel, äußere Ecke, unteres Drittel; dazu tiefste und höchste Saumstelle.
 internal void Saummass(Gewebe g,ref float saum,ref float ecke,ref float drittel,ref float hoch,ref float tief){
  if(!aktiv||!oben)return;int b=NX*SX+1,h=ny*SY+1;
  for(int y=h*2/3;y<h;y++)for(int x=0;x<b;x++){var q=fein[y*b+x];float d=g.rumpf.Weite(q);drittel=Max(drittel,d);
   if(y==h-1){if(x<b*4/5)saum=Max(saum,d);else ecke=Max(ecke,d);hoch=Max(hoch,q.y);tief=Min(tief,q.y);}}
 }
}
public sealed partial class Rumpfkontakt {
 // Abstand zur nächsten Stelle des Rumpfs. Die Auswahl hat rund 11 mm Abstand, daher zählt nahebei die Fläche statt des Punkts.
 internal float Weite(Vector3 q){
  float best=9;int nah=-1;for(int i=0;i<ort.Length;i++)if(!arm[i]){float d=(ort[i]-q).sqrMagnitude;if(d<best){best=d;nah=i;}}
  if(nah<0)return 9;var ab=q-ort[nah];float v=Vector3.Dot(ab,normal[nah]);return (ab-normal[nah]*v).magnitude<.012f?Abs(v):ab.magnitude;
 }
}
}
