using UnityEngine;
namespace Aschflut {
public sealed partial class Spielerin {
 // Farbbeize aus dem Glockenbruch (RGB 0xrrggbb) oder -1. Wirkt nur auf opaken Oberstoff.
 public int beize=-1;
 public void Beize(int rgb){beize=rgb<0?-1:rgb&0xffffff;}
 // Zieht den Grundton zur Beize; Alpha bleibt unverändert, der Stoff bleibt blickdicht.
 public static Color Beizton(Color basis,int rgb){
  var ziel=Daten.Farbe(rgb).linear;
  var c=Color.Lerp(basis,ziel,.7f);c.a=basis.a;
  return c;
 }
}
}
