using UnityEngine;

namespace Aschflut {
public partial class Fahrt {
 // Eine Figur mit festem Weg darf den Fußgänger weder versetzen noch durchqueren.
 // Dieselbe Stützgerade wie beim Fußschritt in Platz.cs, mit umgekehrter Bewegung.
 internal bool PlatzVorFuss(Vector2 von,Vector2 ziel,float radius,float hoch,Vector2 achse=default,float halb=0,float hub=0){
   if(probe||Reitet||FaehrtMit||k.sturzAktiv||Wasser.Schwimmt||FischSpielerImBoot)return false;
   var relativ=von-ziel;
   float reichweite=radius+.341f+halb+relativ.magnitude;
   if((von-p.ort).sqrMagnitude>reichweite*reichweite)return false;
   float unten=g.Hoehe(ziel)+hub;
   var koerper=new PlatzKoerper{mitte=von,radius=radius+.341f,unten=unten,oben=unten+hoch,
      achse=achse,halb=halb};
   var frei=koerper.Begrenze(p.ort,relativ,g.HoeheSpieler(p.ort)+Sprung.hub);
   return (frei-relativ).sqrMagnitude>1e-12f;
 }
}
}
