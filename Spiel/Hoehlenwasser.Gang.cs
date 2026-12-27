using UnityEngine;
namespace Aschflut {
// Read access to the real graph and fields for the cave water model (Hoehlenwasser); no state, no changes to the geometry.
public sealed partial class Hoehlengang{
 // node in local coordinates; muend = daylight mouth (node 0) or second opening
 internal void WKnoten(int i,out Vector2 p,out float r,out bool muend){
   var n=kn[i];p=n.p;r=n.r;muend=i==0||n.oeff;
 }
 internal void WKante(int i,out int a,out int b,out int ast){
   var k=ka[i];a=k.a;b=k.b;ast=k.ast;
 }
 // same fields as Abfrage/Netz, local point; innen = void under the surface (y>=0), wand = distance to rock
 internal void WZelle(Vector2 q,out bool innen,out bool offen,out float boden,out float decke,out float wand){
   Punkt(q,out float feld,out boden,out decke,out offen);
   innen=q.y>=0&&feld<0;wand=-feld;
 }
}
}
