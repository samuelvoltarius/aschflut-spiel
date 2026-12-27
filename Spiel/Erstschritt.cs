namespace Aschflut {
// O57: Was der erste Schritt sonst am Stück nachholt, entsteht beim Laden. Der Ablauf bleibt derselbe, nur der Zeitpunkt ist ein anderer.
public partial class Fahrt {
 public void ErstschrittVorbereiten(){
  if(probe)return;
  if(grosswildGebiet!=g){GrosswildAnlegen();tierVorOrt=p.ort;}
 }
}
}
