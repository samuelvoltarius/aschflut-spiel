using System;
namespace Aschflut {
// Die Mühlenräume der gemeinsamen Welt liegen am Nordrand der Karte. Ihre Punkte werden schon beim Lesen auf den Raumplan aus
// Muehlenwelt.cs verschoben, deshalb rechnet der Rest des Spiels im Raum mit denselben Zahlen wie im Einzelspiel. Test: test_muehle.Plan.
public static class Netzraum {
 public const float Rand=-9900,Ab=-9700,Abstand=200,Grenze=-9750;
 // Platz des Raums oder -1 für die Welt draußen
 public static int Nr(float x,float z)=>z<Grenze?(int)Math.Round((x-Ab)/Abstand):-1;
 public static int Verlege(ref float x,ref float z){int nr=Nr(x,z);if(nr>=0){x-=Ab+Abstand*nr;z-=Rand;}return nr;}
 public static void Verlege(NetzFigur f){f.raum=Verlege(ref f.x,ref f.z);}
}
}
