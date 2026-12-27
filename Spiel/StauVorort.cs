using UnityEngine;
namespace Aschflut {
// Fester, vorhandener Außenort; das gesonderte Wirtschaftssystem erhält eine
// eigene persistente Marktidentität und verwaltet den Bestand.
public static class StauVorort {
 public const string Id="welt.glockenbruch.stauweg.vorort",Name="Stauweg-Vorort";
 public static readonly Vector2 Markt=new Vector2(19,254),Wagen=new Vector2(15,250);
 public static readonly Siedlungsbau[] Bauten={
  new Siedlungsbau{id=1,art=4,x=19,z=254},
  new Siedlungsbau{id=2,art=0,x=25,z=240},
  new Siedlungsbau{id=3,art=2,x=31,z=240}
 };
 public static bool Baufrei(Vector2 p,float radius){
  foreach(var b in Bauten){float grenze=radius+Siedlungen.BauRadius(b.art);if((p-b.P).sqrMagnitude<grenze*grenze)return false;}
  return true;
 }
}
}
