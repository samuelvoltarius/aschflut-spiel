namespace Aschflut {
// Ketten und Bänder rechnen in festen kleinen Schritten. Bei langsamen Bildern wurden das bis zu zehnmal so viele Schritte je Bild,
// das Bild wurde dadurch noch langsamer. Jetzt holt Zierrat je Bild höchstens 1/24 s nach. Ab 24 Bildern je Sekunde ändert sich nichts.
// Der Stoff (Gewebe) holt weiter alles nach: Mit der Grenze stand die Schleppe bei 10 bis 20 Bildern waagrecht ab (--langsambildprobe).
static class Teilschritt {
 public static bool alle; // nur für Messproben: wie früher alles nachholen
 // Höchstzahl der Schritte bei diesem Takt je Sekunde.
 public static int Hoechst(int takt,int frueher)=>alle?frueher:System.Math.Min(frueher,(takt+23)/24);
}
}
