namespace Aschflut {
// Tagesablauf des Schmieds: Pausen bei Gefahr, Regen und Besuch dürfen keine Gehbewegung auf der Stelle erzeugen.
public sealed partial class Schmiedewacht {
 // Die Arbeitszeit steht beim Warten still; das Wegprofil läge dann mitten im Schritt. Wartend ist das Tempo 0.
 float HaltTempo(float tempo)=>schHalt?0:tempo;
}
}
