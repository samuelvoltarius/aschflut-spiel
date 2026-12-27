using UnityEngine;
namespace Aschflut {
// Class is an equipment profile, independent of the selected body and person.
// A missing legacy profile retains its original special actions and text.
public partial class Fahrt {
 public int AktiveKampfklasse{get{int i=Ausruestungsprofile.Klasse(s.ausruestungsRolle);return i>=0&&Klassentafel.Alle[i].Fertig?i:-1;}}
 internal static readonly string[,] KlassenKunstNamen={
  {"Frostkreis","Sternenfall","Schutzhülle","Nachtzeichen"},
  {"Fächerpfeile","Durchschuss","Windschutz","Pfeilregen"},
  {"Rundhieb","Brecherhieb","Schildwall","Sturmkreis"}
 };
 internal static readonly string[,] KlassenKunstTexte={
  {"Ein Frostkreis trifft Gegner um dich.","Lässt mehrere Sternsplitter am Ziel einschlagen.","Eine Schutzhülle fängt Schaden ab.","Entfesselt mehrere Wellen um dich."},
  {"Drei Pfeile fliegen in einem schmalen Fächer.","Ein kräftiger Pfeil durchdringt sein Ziel.","Ein kurzes Ausweichfenster und ein leichter Schutz bewahren dich.","Fünf Pfeile bestreichen einen weiten Fächer."},
  {"Ein Rundhieb trifft Gegner in deiner Nähe.","Ein kräftiger Hieb erschüttert Gegner um dich.","Ein verstärkter Schildwall fängt Schaden ab.","Ein schwerer Rundschlag drängt nahe Gegner zurück."}
 };
 public string KlassenBasisTitel(int slot){int klasse=AktiveKampfklasse;if(slot==2&&Lehrweg.Falle)return "Dornfalle";return klasse>=0&&slot>=2&&slot<=5?Werk.Titel(this,slot)??Klasse.Kunstnamen[slot-2]:w.spells[slot].title;}
 public string KlassenHinweis(int slot){int klasse=AktiveKampfklasse;if(slot==2&&Lehrweg.Falle)return "Eine Dornfalle hält den ersten Gegner fest, der sie berührt.";return klasse>=0&&slot>=2&&slot<=5?Werk.Hinweis(this,slot)??Klasse.Kunsttexte[slot-2]:w.spells[slot].note;}
}
}
