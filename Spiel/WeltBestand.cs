using System;
using UnityEngine;
namespace Aschflut {
// Schmaler Adapter: bestehende Karte und Biotop bleiben Eigentümer ihrer Daten.
public sealed class WeltGebietBestand:IWeltBestand {
 readonly Gebiet gebiet;readonly Lebensraum biotop;
 public WeltGebietBestand(Gebiet gebiet,Lebensraum biotop=null){this.gebiet=gebiet??throw new ArgumentNullException(nameof(gebiet));this.biotop=biotop;}
 public double Hoehe(double x,double z)=>gebiet.GrundHoehe(new Vector2((float)x,(float)z));
 public bool Wasser(double x,double z,out double stand){stand=Wasserreise.Pegel;return gebiet.Bruch&&Wasserreise.Rand(new Vector2((float)x,(float)z))>=0;}
 public bool Biotop(double x,double z,out WeltBestandBiotop wert){
  if(biotop==null){wert=default;return false;}
  var b=biotop.Ort(new Vector2((float)x,(float)z));wert=new WeltBestandBiotop{Licht=b.Licht,Feuchte=b.Feuchte,Fels=b.Fels,Tritt=b.Tritt};return true;
 }
}
public sealed partial class Weltmodell {
 public Weltmodell(Gebiet bestand,int seed,Lebensraum biotop=null):this(new WeltGebietBestand(bestand,biotop),seed){}
}
}
