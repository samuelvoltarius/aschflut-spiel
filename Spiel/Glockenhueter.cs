using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using T=Aschflut.Talentpfade;
namespace Aschflut {
// Glockenhüter (K2): Hammer in der einen, Handglocke in der anderen Hand. Ein Handwerk der Glockenhirten, keine Gabe.
// Hier stehen nur Zahlen, Texte und Talentbäume; die Wirkung steht in GlockenhueterKuenste.cs, Ton und Licht in Glockenbild.cs.
//
// Klassenkraft Klang, 0 bis 100: Hammertreffer, Handglocke und Blocks versetzen die Glocke in Schwingung.
// Jede große Kunst (2 bis 5) schlägt sie an: ab 40 Klang folgt ein Nachhall, ab 80 folgen zwei. Der Klang ist danach verbraucht.
// Der Nachhall trifft dieselbe Stelle noch einmal und trägt die Eigenart des Weges: Schirm, Heilung oder Läuterung.
public static class Glockenlehre {
 public const string Kennung="glockenhueter",Name="Glockenhüter",Waffe="Glockenhammer",Kraftname="Klang";
 public const int Klasse=3,Bollwerk=1,Segen=2,Laeuterung=3,Farbe=0xd9a860,Hell=0xffe6ae;
 public const float Anklang=40,Vollklang=80,Verklingen=8;
 public static readonly string[] Lagename={"Stumm","Anklang","Vollklang"};
 public static int Lage(float klang)=>klang>=Vollklang?2:klang>=Anklang?1:0;
 public const float KlangTreffer=11,KlangDritter=19,KlangHandglocke=15,KlangBlock=5,KlangBlockBollwerk=9,KlangHeilung=7;
 // Kampfwerte. Vergleichswerte der vorhandenen Klassen stehen in Magie.cs.
 public const float Grundtakt=.66f,Grundkraft=2.35f,Drittkraft=3.45f,Grundweite=1.8f,Drittweite=2.05f,Grundbogen=1.05f,
  Handkraft=1.35f,Handweite=3.4f,Handbogen=1.1f,Handschirm=.1f,Handbremse=2.4f,
  Schlagkraft=2f,Hammerkraft=3.1f,Hammerweite=2.3f,Hammergriff=2.4f,Wand=.44f,Sturmkraft=1.05f,Sturmweite=3.1f,SturmTakt=.38f;
 public const int Sturmringe=3;
 public const float NachhallNach=.85f,NachhallKraft=.35f,NachhallWeite=1.12f,NachhallWand=.09f,
  BollwerkSchirm=.025f,BollwerkHoechst=.3f,BollwerkHass=1.5f,
  SegenHeilung=.04f,SegenWeite=9,SegenHeilkraft=.9f,SegenNachheilung=.35f,
  LaeuterungNachhall=1.3f,LaeuterungStufe=.04f,LaeuterungDauer=7,BegleiterKlang=6.5f,BegleiterSchirm=.12f,BegleiterHeilung=.05f;
 public const int LaeuterungHoechst=3;
 public static readonly string[] Wegtext={
  "Jeder Gegner, den dein Nachhall trifft, stärkt deinen Schild und wendet sich dir zu. Blocks bringen fast doppelt so viel Klang. Grundangriffe treffen 10 % schwächer.",
  "Dein Nachhall heilt dich und Gefährten im Umkreis von 9 m um 4 % deines Lebens. Heilen bringt Klang. Grundangriffe treffen 15 % schwächer.",
  "Dein Nachhall trifft 30 % härter und läutert: Der Gegner erleidet 7 s lang 4 % mehr von dir, bis zu dreimal. Grundangriffe treffen 17 % schwächer, Klangwand hält 15 % weniger aus."};
 public static readonly string[] Kunstname={"Hammerschlag","Handglocke","Glockenschlag","Hammerfall","Klangwand","Sturmgeläut"};
 public static readonly string[] Kunsttext={
  "Der Hammer trifft alle vor dir und bringt die Glocke zum Schwingen. Jeder dritte Schlag trifft schwerer.",
  "Ein heller Ton stößt Gegner vor dir an, bremst sie und gibt dir einen leichten Schild.",
  "Ein tiefer Schlag trifft alle um dich und unterbricht schwache Gegner.",
  "Der Hammer fällt schwer vor dir nieder, erschüttert den Boden und unterbricht.",
  "Eine Wand aus Klang fängt vier Sekunden lang Schaden ab.",
  "Drei Schläge rollen von dir aus, jeder weiter als der vorige."};
 // Lernweg in sieben Schritten, Reihenfolge wie Klassenlehre.Titel.
 public static readonly string[] Lernweg={
  "Triff Gegner mit dem Glockenhammer.",
  "Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.",
  "Unterbrich einen Angriff mit Glockenschlag oder Hammerfall.",
  "Fange Schaden mit der Klangwand ab.",
  "Hammertreffer sammeln Klang. Schlage dreimal eine große Kunst mit mindestens 40 Klang an.",
  "Besiege einen Elite-Gegner oder Boss.",
  "Wähle deinen Weg und vergib einen Talentpunkt."};
 const string hilf="Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.";
 // Rollenkünste je Weg, Regeln nach Rolle in Rollen.cs. Werte wie bei den übrigen Klassen derselben Rolle.
 static Rollenkunst[] Rollenkuenste(int weg)=>weg==Bollwerk?new[]{
   new Rollenkunst("Anläuten","Der Gegner greift 4 s lang nur dich an. Ein ahnungsloser Gegner kommt allein zu dir.",0,8,14),
   new Rollenkunst("Sturmglocke","Alle Gegner im Umkreis von 8 m greifen dich 4 s lang an.",18,18,8),
   new Rollenkunst("Schulterschluss","Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.",14,14,14,true),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)}
  :weg==Segen?new[]{
   new Rollenkunst("Heilklang","Heilt dich oder den gewählten Gefährten. Ab 40 Klang heilt der Nachhall dasselbe Ziel noch einmal.",20,1.8f,16,true),
   new Rollenkunst("Schutzläuten","Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.",22,8,16,true),
   new Rollenkunst("Klarer Ton","Entfernt Glutmal, Schlammgift und Bannfluch.",12,5,16,true),
   new Rollenkunst("Weckruf","Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.",35,40,12,true)}
  :new[]{
   new Rollenkunst("Stielstoß","Unterbricht den angesagten Angriff eines nahen Gegners.",8,11,3.2f),
   new Rollenkunst("Dröhnen","Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.",12,14,3.2f),
   new Rollenkunst("Abdämpfen","Senkt deine Bedrohung bei allen Gegnern um 60 %.",0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)};
 // Ein Talentbaum je Weg, gleicher Aufbau wie in Talentpfade (Aktionen an den Stellen 3 und 5). Eltern, nötiger Rang, Höchstrang und Stufe je Platz gleich.
 public static readonly string[] Baumnamen={"Torwacht","Abendläuten","Reiner Guss"};
 static T.Wirkung W(int zauber,T.Wirkart art,float pro)=>new T.Wirkung(zauber,art,pro);
 static T.Knoten K(string name,string text,int eltern,int rang,int max,int stufe,int aktion,params T.Wirkung[] w)=>new T.Knoten(name,text,eltern,rang,max,stufe,aktion,w);
 public static readonly T.Knoten[][] Baeume={
  new[]{
   K("Dicker Mantel","Klangwand hält +5 % mehr aus, je Rang.",-1,0,2,3,-1,W(4,T.Wirkart.Kraft,.05f)),
   K("Weiter Hall","Glockenschlag reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Radius,.07f)),
   K("Fester Riemen","Klangwand kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(4,T.Wirkart.Kosten,.08f)),
   K("Doppelschlag","Glockenschlag: ein zweiter Schlag folgt, +10 % Radius.",1,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Radius,.1f)),
   K("Kurzer Schwung","Glockenschlag kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(2,T.Wirkart.Abklingzeit,.08f),W(2,T.Wirkart.Kosten,.06f)),
   K("Berstende Wand","Klangwand: Beim ersten Treffer schlägt eine Welle hinaus, +15 % Radius, +8 % Kraft.",2,2,1,9,4,W(4,T.Wirkart.Nachtreffer,1),W(4,T.Wirkart.Radius,.15f),W(4,T.Wirkart.Kraft,.08f)),
   K("Stehender Ton","Klangwand hält +5 % mehr aus und kehrt -6 % schneller wieder, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Kraft,.05f),W(4,T.Wirkart.Abklingzeit,.06f)),
   K("Das Tor hält","Alle Spezialkünste: -10 % Abklingzeit, -6 % Fokus.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.1f),W(-1,T.Wirkart.Kosten,.06f))},
  new[]{
   K("Ruhige Hand","-3 % Abklingzeit aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Abklingzeit,.03f)),
   K("Weites Läuten","Sturmgeläut reicht +8 % weiter, je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Radius,.08f)),
   K("Leichte Glocke","Glockenschlag kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Kosten,.08f)),
   K("Vierter Schlag","Sturmgeläut: ein weiterer Schlag, +10 % Radius.",1,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Radius,.1f)),
   K("Langes Seil","Sturmgeläut kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(5,T.Wirkart.Abklingzeit,.08f),W(5,T.Wirkart.Kosten,.06f)),
   K("Zweites Läuten","Glockenschlag: ein zweiter Schlag folgt, -8 % Abklingzeit.",2,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Abklingzeit,.08f)),
   K("Warmer Guss","Klangwand hält +6 % mehr aus und kostet -5 % Fokus, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Kraft,.06f),W(4,T.Wirkart.Kosten,.05f)),
   K("Feierabend","Alle Spezialkünste: -9 % Abklingzeit, -7 % Fokus.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.09f),W(-1,T.Wirkart.Kosten,.07f))},
  new[]{
   K("Harter Klöppel","+4 % Kraft aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Kraft,.04f)),
   K("Breite Bahn","Hammerfall reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(3,T.Wirkart.Radius,.07f)),
   K("Voller Ausschlag","Sturmgeläut trifft +6 % härter, je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Kraft,.06f)),
   K("Bodenbeben","Hammerfall: zwei Nachbeben folgen, +10 % Radius.",1,2,1,9,3,W(3,T.Wirkart.Nachtreffer,2),W(3,T.Wirkart.Radius,.1f)),
   K("Rasche Hebung","Hammerfall kehrt -8 % schneller wieder und trifft +5 % härter, je Rang.",1,2,2,9,-1,W(3,T.Wirkart.Abklingzeit,.08f),W(3,T.Wirkart.Kraft,.05f)),
   K("Ganzes Geläut","Sturmgeläut: ein weiterer Schlag, +8 % Kraft.",2,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Kraft,.08f)),
   K("Schlanker Stiel","Hammerfall kostet -7 % Fokus und Glockenschlag trifft +5 % härter, je Rang.",2,1,2,11,-1,W(3,T.Wirkart.Kosten,.07f),W(2,T.Wirkart.Kraft,.05f)),
   K("Ohne Sprung","Alle Spezialkünste: +7 % Kraft, -8 % Abklingzeit.",6,2,1,15,-1,W(-1,T.Wirkart.Kraft,.07f),W(-1,T.Wirkart.Abklingzeit,.08f))}};
 // Ausbilder am Feuer der Zuflucht; Figur vorläufig aus den Dorfleuten.
 public const string Ausbilder="Glockenmeister Wieland";
 public static readonly string[] Schritt={
  "Der Hammer ist schwer, also lass ihn arbeiten. Triff erst einmal, der Klang kommt von allein.",
  "Wer eine Glocke läutet, weiß, wann sie zurückschwingt. Geh einen Schritt zur Seite, bevor es dich trifft.",
  "Holt einer aus, dann schlag die Glocke an. Kaum einer hält seinen Arm ruhig, wenn es neben ihm dröhnt.",
  "Stell dich hinter den Ton. Er trägt mehr, als man ihm ansieht.",
  "Hör auf deine Glocke. Schwingt sie, dann schlag groß zu, und der Schlag kommt ein zweites Mal. Dreimal will ich das hören.",
  "Unten am Weg steht etwas, dem alle ausweichen. Geh hin und komm wieder.",
  "Schirm, Trost oder Reinheit: Jede Glocke hat ihren eigenen Ton. Such dir deinen aus."};
 public static readonly string[] Danach={
  "Deine Glocke klingt sauber. Meine nicht mehr, seit der Flutnacht. Jemand hat daran gefeilt.",
  "Unsere Sippe hat die Glocken im Bruch gegossen. Ich erkenne jede am ersten Schlag."};
 public static readonly string[] Fremde={
  "Finger weg von der Glocke, bitte. Sie schlägt nur für den, der sie trägt.",
  "Läutet es dreimal kurz, dann lauf zum Feuer. Das gilt für jeden hier."};

 // Eintrag für Klassentafel. Steht am Ende, weil statische Felder in dieser Reihenfolge belegt werden.
 // Die Nummer eines Weges steht im Spielstand: nur anhängen, nie umsortieren.
 public static readonly Klassenart Art=new Klassenart(Kennung,Rolle.Nah,
  new Klassenweg(0,"Bollwerk",Rolle.Tank,Wegtext[0]){Kuenste=Rollenkuenste(Bollwerk),Grund=.9f,Schutz=1.15f},
  new Klassenweg(1,"Segen",Rolle.Heiler,Wegtext[1]){Kuenste=Rollenkuenste(Segen),Grund=.85f},
  new Klassenweg(2,"Läuterung",Rolle.Nah,Wegtext[2]){Kuenste=Rollenkuenste(Laeuterung),Grund=.83f,Schutz=.85f}){
  Name=Name,Wort=Name,Stil=2,Grundtakt=Grundtakt,Farbe=Farbe,Serie=0,Kraftname=Kraftname,Baumname=Baumnamen[0],Baum=Baeume[0],Baumnamen=Baumnamen,Baeume=Baeume,Waffe=Waffe,Haupt=Kunstname[0],Zusatz=Kunstname[1],
  Lerntext=Lernweg,Kunstnamen=new[]{Kunstname[2],Kunstname[3],Kunstname[4],Kunstname[5]},Kunsttexte=new[]{Kunsttext[2],Kunsttext[3],Kunsttext[4],Kunsttext[5]},Werk=new Glockenwerk(),
  Ausbilder=new Klassenausbilder(Ausbilder,"m","schmied"){Schritt=Schritt,Danach=Danach,Fremde=Fremde}};
}
public static partial class Klassentafel {static partial void Glockenhueter(ref Klassenart a){a=Glockenlehre.Art;}}
// Anschluss an das Klassengerüst; die Regeln stehen in GlockenhueterKuenste.cs.
public sealed class Glockenwerk : Klassenwerk {
 public override bool Senden(Fahrt f,int kunst,Wache m,Vector2 ziel,Vector2 hand,float hoehe){f.GlockSenden(kunst,ziel,hand,hoehe);return true;}
 public override bool Rolle(Fahrt f,int i,int wer,Wache m)=>f.GlockRolle(i,wer);
 public override void Block(Fahrt f,float menge)=>f.KlangDazu(f.Spielweise==Glockenlehre.Bollwerk?Glockenlehre.KlangBlockBollwerk:Glockenlehre.KlangBlock);
 public override void Tick(Fahrt f,float dt)=>f.GlockTick(dt);
 public override float Faktor(Fahrt f,Wache m,int kunst)=>1+Glockenlehre.LaeuterungStufe*f.Gelaeutert(m);
 public override void Bild(Ablauf a,float dt)=>a.GlockBild();
 public override bool EigeneKraft=>true;
 public override float Kraftstand(Fahrt f)=>f.Klang/100;
 public override string Krafttext=>"Hammertreffer, Handglocke und Blocks sammeln Klang. Eine große Kunst verbraucht ihn: Ab 40 folgt ein Nachhall, ab 80 folgen zwei.";
 public override string Kraftlage(Fahrt f)=>Glockenlehre.Lagename[Glockenlehre.Lage(f.Klang)];
 static readonly float[] marken={Glockenlehre.Anklang/100,Glockenlehre.Vollklang/100};
 public override float[] Kraftmarken=>marken;
 public override bool Lohnt(Fahrt f)=>f.Klang>=Glockenlehre.Vollklang;
 public override void Laden(Kapitel q)=>q.GlockBereinigen();
 public override void Entfernen(Fahrt f)=>f.GlockEntfernen();
 public override void GefaehrteTakt(Fahrt f,Gefaehrte c,float dt)=>f.GlockGefaehrte(c,dt);
}
// Ein Schlag, der erst nach kurzer Zeit ertönt. nachhall: aus gesammeltem Klang, trägt die Eigenart des Weges. mit: läuft mit der Figur.
// ziel ab 0: heilt diesen Gruppenplatz um "kraft" Lebenspunkte und trifft keine Gegner.
[Serializable] public sealed class Nachklang {public Vector2 ort;public float nach,r,kraft;public int kunst,ziel=-1;public bool mit,nachhall;}
public sealed partial class Kapitel {
 // Fehlt in alten Ständen: JsonUtility lässt dann die Vorgabe stehen. Der Klang selbst liegt in Wanderin.klassenstand.
 public List<Nachklang> nachklaenge=new List<Nachklang>();
 public void GlockBereinigen(){
  bool Gut(float x,float a,float b)=>x>=a&&x<=b; // NaN ergibt false
  nachklaenge??=new List<Nachklang>();
  nachklaenge.RemoveAll(w=>w==null||!Gut(w.ort.x,-1e4f,1e4f)||!Gut(w.ort.y,-1e4f,1e4f)||!Gut(w.nach,-1,5)||!Gut(w.r,.1f,20)||!Gut(w.kraft,0,w.ziel>=0?1e5f:60)||w.kunst<0||w.kunst>5||w.ziel<-1||w.ziel>=Fahrt.Gruppenplaetze);
  if(nachklaenge.Count>24)nachklaenge.RemoveRange(24,nachklaenge.Count-24);
 }
}
}
