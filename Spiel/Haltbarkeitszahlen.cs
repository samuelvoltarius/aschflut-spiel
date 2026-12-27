namespace Aschflut {
// Alle Zahlen der Haltbarkeit (O139) an einer Stelle, für Spiel und Server gleich. Belegt in Doku/Wo-ist-was/fortschritt.md.
// Gerechnet wird in Tausendsteln: 1000 = heil, 0 = zerschlissen. Bruchteile sammelt das Spiel im Stück, der Server im Speicher bis zum nächsten ganzen Tausendstel.
public static class Haltbarkeitszahlen {
 public const int Voll=1000;
 public const int VollAb=300;             // ab hier gelten die vollen Werte, darunter fallen sie
 public const int Warnung=400;            // ab hier lohnt ein Hinweis, bevor Werte verloren gehen
 public const int Behelf=200;             // so weit flickt jede Figur selbst, ohne Münzen und Material
 // Rüstung und Kleidung
 public const int JeLeben=6;              // ein Treffer über das ganze eigene Leben; ein kleinerer anteilig: 6 * Schaden / Leben
 public const int JeNiederlage=20;        // je getragenem Stück, nicht an der Waffe
 public const float TankAnteil=.5f;       // wer als Tank spielt, bekommt rund dreimal so viel ab und verliert deshalb je Treffer nur die Hälfte
 public const int Schritte=20;            // unter VollAb fallen die Werte in Zwanzigsteln
 public static readonly int[] Folge={0,0,1,0,2}; // welches Stück ein Treffer trifft, reihum: 0 Gewand, 1 Arme, 2 Stiefel. Im Spiel gehen tiefe Treffer immer auf die Stiefel.
 // Waffe und Schild sind ein Stück. Bezahlt wird Kampfzeit, nicht jeder Schlag: Jeder Treffer und jeder abgewehrte Schlag kostet die Zeit
 // seit dem vorigen, höchstens Luecke. So verliert jede Klasse je Kampfstunde gleich viel, ein Flächentreffer zählt wie einer, ein Fehlschlag nichts.
 public const float WaffeLuecke=3;        // Sekunden
 public const float WaffeSekunden=15;     // so viele Sekunden Kampf kosten ein Tausendstel
 public const int WaffeLeer=700;          // Schaden einer Waffe bei Zustand 0, in Tausendsteln
 // Volle Kosten eines ganz zerschlissenen Stücks; der Lohn sinkt mit dem Schaden, Material fällt erst ab halbem Schaden an.
 public const float LohnGrund=3,LohnJeRang=2,LohnJeStufe=.4f; // Münzen; Waffe: Rang 0 und Stufe der Figur
 public const int WaffeFreiBis=4;         // bis zu dieser Stufe flickt der Schmied die Waffe umsonst
 public const float StundenGrund=.5f,StundenVoll=1.5f; // Arbeitszeit in Spielstunden: Grund + Voll * Schaden
 // Nach Machart: Stoff, Leder, Metall, Holz
 public static readonly string[] Beruf={"schneider","schneider","schmied","schmied"},
  Ware={"garn","leder","eisen","holz"},
  Zweitware={null,null,null,"sehne"}, // nur im Spiel; der Server kennt keine Sehne
  Serverware={"fell","fell","erz","holz"}; // der Server kennt nur holz, stein, korn, erz, trank, fell
 public static readonly int[] Menge={2,1,1,1},Zweitmenge={0,0,0,1};
 // Anteil der Werte eines Rüstungsstücks, in Zwanzigsteln: aufgerundet, damit nur 0 wirklich nichts zählt.
 public static int Zwanzigstel(int zustand)=>zustand>=VollAb?Schritte:zustand<=0?0:(zustand*Schritte+VollAb-1)/VollAb;
 // Schadensanteil der Waffe in Tausendsteln: gerade Linie von WaffeLeer bei 0 bis 1000 ab VollAb.
 public static int Waffenkraft(int zustand)=>zustand>=VollAb?Voll:zustand<=0?WaffeLeer:WaffeLeer+(Voll-WaffeLeer)*zustand/VollAb;
}
}
