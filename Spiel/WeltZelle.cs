using System;
namespace Aschflut {
// Kartenmeter, positive z wie in Gebiet. Index gilt auch für negative Werte.
public readonly struct WeltZelle {
 public const int Kantenlaenge=256;
 public readonly int X,Z;
 public WeltZelle(int x,int z){X=x;Z=z;}
 public static WeltZelle Aus(double x,double z)=>new WeltZelle((int)Math.Floor(x/Kantenlaenge),(int)Math.Floor(z/Kantenlaenge));
}
}
