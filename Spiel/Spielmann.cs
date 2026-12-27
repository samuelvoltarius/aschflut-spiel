using System;
using UnityEngine;
using static UnityEngine.Mathf;
using T=Aschflut.Talentpfade;
namespace Aschflut {
// Spielmann (K6): Laute und Klinge. Ein Handwerk, keine Gabe: Wer im Takt bleibt, reißt die anderen mit.
// Hier stehen nur Zahlen, Texte und Talentbäume; die Wirkung steht in SpielmannKuenste.cs, Ton und Licht in Spielmannbild.cs.
//
// Klassenkraft Takt, 0 bis 100: Jeder Treffer und jede Kunst hebt ihn, er sinkt ständig, oben schneller.
// Alle 1,2 s fällt ein Schlag. Wer eine Kunst auf den Schlag auslöst, gewinnt mehr Takt und trifft härter; daneben geht nichts verloren.
// Ab 60 Takt läuft der Refrain, ab 90 der Tusch: Jeder Schlag trägt dann die Eigenart des Weges. Verbraucht wird der Takt nie.
public static class Spielmannslehre {
 public const string Kennung="spielmann",Name="Spielmann",Waffe="Laute und Klinge",Kraftname="Takt";
 public const int Klasse=7,Taktgeber=1,Trostlied=2,Klingentanz=3,Farbe=0xe0829a,Hell=0xffd9e2;
 public const float Schlag=1.2f,Fenster=.2f,Refrain=60,Tusch=90;
 public static readonly string[] Lagename={"Auftakt","Refrain","Tusch"};
 public static int Lage(float takt)=>takt>=Tusch?2:takt>=Refrain?1:0;
 // Abstand eines Zeitpunkts zum nächsten Schlag in Sekunden
 public static float Abstand(float zeit){float r=Mathf.Repeat(zeit,Schlag);return Min(r,Schlag-r);}
 public static bool ImTakt(float zeit)=>Abstand(zeit)<=Fenster;
 public const float TaktTreffer=4.5f,TaktDritter=7.5f,TaktKunst=12,TaktGetroffen=26,TaktHeilung=8,Sinken=5,SinkenOben=14,SinkenUeben=2,SinkenRuhe=14;
 // Kampfwerte. Vergleichswerte der vorhandenen Klassen stehen in Magie.cs.
 public const float Grundtakt=.6f,Grundkraft=2.05f,Drittkraft=3f,Grundweite=1.75f,Drittweite=1.95f,Grundbogen=.95f,
  Tonkraft=1.3f,Tonweite=4.2f,Tonbogen=.8f,Tonbremse=2,Tonschild=.08f,
  Wirbelkraft=1.95f,Stosskraft=3f,Stossweite=2f,Stossgriff=2.6f,Weise=.44f,Finalkraft=1.05f,Finalweite=3f,ImTaktKraft=1.15f;
 public const int Finalringe=3;
 public const float GeberWeite=14,GeberMacht=.05f,GeberTusch=.08f,GeberDauer=1.5f,
  TrostWeite=9,TrostHeilung=.008f,TrostTusch=.012f,TrostHeilkraft=.9f,
  TanzWeite=2.7f,TanzKraft=.42f,TanzTusch=.68f,BegleiterTakt=12.5f,BegleiterMacht=.04f,BegleiterMachtDauer=5,BegleiterHeilung=.03f;
 public static readonly string[] Wegtext={
  "Im Refrain treffen du und Gefährten im Umkreis von 14 m 5 % härter, beim Tusch 8 %. Eigene Grundangriffe treffen 8 % schwächer.",
  "Im Refrain heilt jeder Schlag dich und Gefährten im Umkreis von 9 m, beim Tusch stärker. Heilen hebt den Takt. Grundangriffe treffen 15 % schwächer.",
  "Im Refrain schneidet deine Klinge bei jedem Schlag alle Gegner dicht um dich, beim Tusch tiefer. Die Schutzweise hält 10 % weniger aus."};
 public static readonly string[] Kunstname={"Klingenstreich","Schriller Ton","Kreistanz","Ausfallschritt","Schutzweise","Großes Finale"};
 public static readonly string[] Kunsttext={
  "Die Klinge trifft alle vor dir. Jeder dritte Streich trifft schwerer.",
  "Ein schriller Ton trifft und bremst Gegner vor dir und gibt dir einen leichten Schild.",
  "Du drehst dich einmal im Kreis, triffst alle um dich und unterbrichst schwache Gegner.",
  "Ein tiefer Stoß trifft Gegner vor dir hart und unterbricht schwache.",
  "Eine ruhige Weise fängt vier Sekunden lang Schaden ab.",
  "Drei Akkorde laufen von dir aus, jeder weiter als der vorige."};
 // Lernweg in sieben Schritten, Reihenfolge wie Klassenlehre.Titel.
 public static readonly string[] Lernweg={
  "Triff Gegner mit der Klinge.",
  "Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.",
  "Unterbrich einen Angriff mit Kreistanz oder Ausfallschritt.",
  "Fange Schaden mit der Schutzweise ab.",
  "Treffer und Künste heben den Takt. Löse dreimal eine große Kunst aus, während der Refrain läuft.",
  "Besiege einen Elite-Gegner oder Boss.",
  "Wähle deinen Weg und vergib einen Talentpunkt."};
 const string hilf="Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.";
 // Rollenkünste je Weg, Regeln nach Rolle in Rollen.cs. Werte wie bei den übrigen Klassen derselben Rolle.
 static Rollenkunst[] Rollenkuenste(int weg)=>weg==Taktgeber?new[]{
   new Rollenkunst("Spottvers","Der Gegner erleidet 8 s lang 8 % mehr Schaden und trifft selbst 12 % schwächer.",12,14,12){Bloesse=.08f,Schwaeche=.12f,Dauer=8},
   new Rollenkunst("Marschlied","Du und Gefährten im Umkreis von 14 m treffen 8 s lang 9 % härter.",20,24,14){Macht=.09f,Dauer=8},
   new Rollenkunst("Zuruf","Du oder der gewählte Gefährte erleidet 5 s lang 20 % weniger Schaden und erhält 25 Fokus.",12,12,14,true){Beistand=.2f,Fokus2=25,Dauer=5},
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)}
  :weg==Trostlied?new[]{
   new Rollenkunst("Trostweise","Heilt dich oder den gewählten Gefährten und hebt den Takt.",20,1.8f,16,true),
   new Rollenkunst("Schutzlied","Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.",22,8,16,true),
   new Rollenkunst("Reine Stimme","Entfernt Glutmal, Schlammgift und Bannfluch.",12,5,16,true),
   new Rollenkunst("Weckruf","Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.",35,40,12,true)}
  :new[]{
   new Rollenkunst("Dazwischenfahren","Unterbricht den angesagten Angriff eines nahen Gegners.",8,11,3.2f),
   new Rollenkunst("Stolperschritt","Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.",12,14,3.2f),
   new Rollenkunst("Pause","Senkt deine Bedrohung bei allen Gegnern um 60 %.",0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)};
 // Ein Talentbaum je Weg, gleicher Aufbau wie in Talentpfade (Aktionen an den Stellen 3 und 5).
 public static readonly string[] Baumnamen={"Marsch","Wiegenlied","Kehraus"};
 static T.Wirkung W(int zauber,T.Wirkart art,float pro)=>new T.Wirkung(zauber,art,pro);
 static T.Knoten K(string name,string text,int eltern,int rang,int max,int stufe,int aktion,params T.Wirkung[] w)=>new T.Knoten(name,text,eltern,rang,max,stufe,aktion,w);
 public static readonly T.Knoten[][] Baeume={
  new[]{
   K("Fester Tritt","-3 % Abklingzeit aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Abklingzeit,.03f)),
   K("Volle Saiten","Großes Finale reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Radius,.07f)),
   K("Leichtes Gepäck","Kreistanz kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Kosten,.08f)),
   K("Zugabe","Großes Finale: ein weiterer Akkord, +10 % Radius.",1,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Radius,.1f)),
   K("Kurzer Atem","Großes Finale kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(5,T.Wirkart.Abklingzeit,.08f),W(5,T.Wirkart.Kosten,.06f)),
   K("Zweite Runde","Kreistanz: eine zweite Drehung folgt, -8 % Abklingzeit.",2,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Abklingzeit,.08f)),
   K("Dicke Haut","Schutzweise hält +6 % mehr aus und kostet -5 % Fokus, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Kraft,.06f),W(4,T.Wirkart.Kosten,.05f)),
   K("Alle im Schritt","Alle Spezialkünste: -10 % Abklingzeit, -6 % Fokus.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.1f),W(-1,T.Wirkart.Kosten,.06f))},
  new[]{
   K("Weiche Saiten","-4 % Fokus für alle Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Kosten,.04f)),
   K("Offene Runde","Kreistanz reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Radius,.07f)),
   K("Warme Stube","Schutzweise hält +5 % mehr aus, je Rang.",0,1,2,5,-1,W(4,T.Wirkart.Kraft,.05f)),
   K("Noch ein Reigen","Kreistanz: eine zweite Drehung folgt, +10 % Radius.",1,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Radius,.1f)),
   K("Leichte Füße","Kreistanz kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(2,T.Wirkart.Abklingzeit,.08f),W(2,T.Wirkart.Kosten,.06f)),
   K("Gerissene Saite","Schutzweise: Beim ersten Treffer schlägt eine Welle hinaus, +15 % Radius, -8 % Abklingzeit.",2,2,1,9,4,W(4,T.Wirkart.Nachtreffer,1),W(4,T.Wirkart.Radius,.15f),W(4,T.Wirkart.Abklingzeit,.08f)),
   K("Langer Abend","Schutzweise kehrt -6 % schneller wieder und Großes Finale kostet -7 % Fokus, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Abklingzeit,.06f),W(5,T.Wirkart.Kosten,.07f)),
   K("Letztes Licht","Alle Spezialkünste: -9 % Abklingzeit, -7 % Fokus.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.09f),W(-1,T.Wirkart.Kosten,.07f))},
  new[]{
   K("Scharfer Schliff","+4 % Kraft aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Kraft,.04f)),
   K("Weiter Ausfall","Ausfallschritt trifft +7 % breiter, je Rang.",0,1,2,5,-1,W(3,T.Wirkart.Radius,.07f)),
   K("Enger Kreis","Kreistanz trifft +6 % härter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Kraft,.06f)),
   K("Dreischritt","Ausfallschritt: zwei weitere Stöße folgen, +10 % Radius.",1,2,1,9,3,W(3,T.Wirkart.Nachtreffer,2),W(3,T.Wirkart.Radius,.1f)),
   K("Rasche Fersen","Ausfallschritt kehrt -8 % schneller wieder und trifft +5 % härter, je Rang.",1,2,2,9,-1,W(3,T.Wirkart.Abklingzeit,.08f),W(3,T.Wirkart.Kraft,.05f)),
   K("Doppelte Drehung","Kreistanz: eine zweite Drehung folgt, +8 % Kraft.",2,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Kraft,.08f)),
   K("Ohne Schuhe","Ausfallschritt kostet -7 % Fokus und Großes Finale trifft +5 % härter, je Rang.",2,1,2,11,-1,W(3,T.Wirkart.Kosten,.07f),W(5,T.Wirkart.Kraft,.05f)),
   K("Bis zum Morgen","Alle Spezialkünste: +7 % Kraft, -8 % Abklingzeit.",6,2,1,15,-1,W(-1,T.Wirkart.Kraft,.07f),W(-1,T.Wirkart.Abklingzeit,.08f))}};
 // Ausbilderin am Feuer der Zuflucht; Figur vorläufig aus den Dorfleuten.
 public const string Ausbilder="Fiedlerin Ottilie";
 public static readonly string[] Schritt={
  "Die Laute kommt auf den Rücken, erst die Klinge. Triff etwas, dann reden wir über Musik.",
  "Tanzen heißt vor allem, nicht dort zu stehen, wo gleich ein Fuß hinkommt. Geh aus der Fläche, bevor es kracht.",
  "Wer ausholt, zählt im Kopf mit. Fahr ihm dazwischen, dann kommt er aus dem Tritt.",
  "Spiel etwas Ruhiges und lass sie dagegenschlagen. Es hält, frag mich nicht warum.",
  "Hörst du den Schlag? Bleib dran. Wenn der Refrain läuft, bring deine großen Künste. Dreimal will ich das hören.",
  "Irgendwo da draußen hört dir einer nicht zu. Der Größte von allen. Überzeug ihn.",
  "Du kannst die Leute antreiben, trösten oder selbst tanzen. Alles auf einmal kann keiner. Such dir etwas aus."};
 public static readonly string[] Danach={
  "In der Flutnacht habe ich gespielt, bis mir die Finger geblutet haben. Ein paar haben am Klang den Weg gefunden. Ein paar nicht.",
  "Mir fehlt seit der Flut eine Strophe. Ich kenne die davor und die danach. Falls du sie irgendwo hörst, sag Bescheid."};
 public static readonly string[] Fremde={
  "Setz dich ruhig dazu. Mitklatschen kostet nichts.",
  "Ein Lied kannst du haben. Die Klinge bleibt bei mir."};

 // Eintrag für Klassentafel. Steht am Ende, weil statische Felder in dieser Reihenfolge belegt werden.
 // Die Nummer eines Weges steht im Spielstand: nur anhängen, nie umsortieren.
 public static readonly Klassenart Art=new Klassenart(Kennung,Rolle.Nah,
  new Klassenweg(0,"Taktgeber",Rolle.Stuetze,Wegtext[0]){Kuenste=Rollenkuenste(Taktgeber),Grund=.92f},
  new Klassenweg(1,"Trostlied",Rolle.Heiler,Wegtext[1]){Kuenste=Rollenkuenste(Trostlied),Grund=.85f},
  new Klassenweg(2,"Klingentanz",Rolle.Nah,Wegtext[2]){Kuenste=Rollenkuenste(Klingentanz),Schutz=.9f}){
  Name=Name,Wort=Name,Stil=2,Grundtakt=Grundtakt,Farbe=Farbe,Serie=2,Kraftname=Kraftname,Baumname=Baumnamen[0],Baum=Baeume[0],Baumnamen=Baumnamen,Baeume=Baeume,Waffe=Waffe,Haupt=Kunstname[0],Zusatz=Kunstname[1],
  Lerntext=Lernweg,Kunstnamen=new[]{Kunstname[2],Kunstname[3],Kunstname[4],Kunstname[5]},Kunsttexte=new[]{Kunsttext[2],Kunsttext[3],Kunsttext[4],Kunsttext[5]},Werk=new Spielmannswerk(),
  Ausbilder=new Klassenausbilder(Ausbilder,"w"){Schritt=Schritt,Danach=Danach,Fremde=Fremde}};
}
public static partial class Klassentafel {static partial void Spielmann(ref Klassenart a){a=Spielmannslehre.Art;}}
// Anschluss an das Klassengerüst; die Regeln stehen in SpielmannKuenste.cs.
public sealed class Spielmannswerk : Klassenwerk {
 public override bool Senden(Fahrt f,int kunst,Wache m,Vector2 ziel,Vector2 hand,float hoehe){f.SpielSenden(kunst,ziel,hand,hoehe);return true;}
 public override bool Rolle(Fahrt f,int i,int wer,Wache m)=>f.SpielRolle(i,wer);
 public override void Tick(Fahrt f,float dt)=>f.SpielTick(dt);
 public override void Bild(Ablauf a,float dt)=>a.SpielBild();
 public override bool EigeneKraft=>true;
 public override float Kraftstand(Fahrt f)=>f.Takthoehe/100;
 public override string Krafttext=>"Treffer und Künste heben den Takt, er sinkt ständig. Auf den Schlag ausgelöst hebt eine Kunst ihn doppelt und trifft härter. Ab 60 läuft der Refrain, ab 90 der Tusch.";
 public override string Kraftlage(Fahrt f)=>Spielmannslehre.Lagename[Spielmannslehre.Lage(f.Takthoehe)];
 static readonly float[] marken={Spielmannslehre.Refrain/100,Spielmannslehre.Tusch/100};
 public override float[] Kraftmarken=>marken;
 public override bool Lohnt(Fahrt f)=>Spielmannslehre.ImTakt(f.k.Bild);
 public override void Laden(Kapitel q)=>q.GlockBereinigen(); // verspätete Schläge liegen in derselben Liste
 public override void Entfernen(Fahrt f)=>f.SpielEntfernen();
 public override void GefaehrteTakt(Fahrt f,Gefaehrte c,float dt)=>f.SpielGefaehrte(c,dt);
}
}
