using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using T=Aschflut.Talentpfade;
namespace Aschflut {
// Schattenklinge (K5, Arbeitsname): zwei Dolche. Dachläufer, die in der Flutnacht die Boote losschnitten; ein Handwerk, keine Gabe.
// Hier stehen nur Zahlen, Texte und Talentbäume; die Wirkung steht in SchattenklingeKuenste.cs, Bild und Ton in Schattenbild.cs.
//
// Klassenkraft Schatten, 0 bis 100: Dolchtreffer und Ausweichen sammeln ihn. Zwischen 70 und 100 steht das Fenster offen:
// Fächerschnitt, Schattenstoß und Klingensturm treffen dann viel härter und verbrauchen 40. Außerhalb treffen sie schwächer.
// Wer weiter zuschlägt, ohne das Fenster zu nutzen, wird gesehen: Bei 100 fällt der Schatten auf 30 zurück.
public static class Schattenlehre {
 public const string Kennung="schattenklinge",Name="Schattenklinge",Waffe="Zwillingsdolche",Kraftname="Schatten";
 public const int Klasse=6,Hinterhalt=1,Gift=2,Nebeltanz=3,Farbe=0x8a7fb0,Tief=0x2a2438,Hell=0xd8d0f0,Giftfarbe=0x8fbf4a;
 public const float Zwielicht=35,Fenster=70,Voll=100,Rest=30,Verbrauch=40,Verfliegen=10;
 public static readonly string[] Lagename={"Im Licht","Zwielicht","Im Schatten"};
 public static int Lage(float s)=>s>=Fenster?2:s>=Zwielicht?1:0;
 public const float Stich=8,Doppelstich=14,Nachsatz=10,Ausweichen=20,Knapp=.45f; // Knapp: Sekunden, die der Schlag noch entfernt war
 public const float FensterKraft=1.5f,FensterHinterhalt=1.65f,Ohne=.8f;
 public static float Faktor(float stand,int weg)=>stand>=Fenster?weg==Hinterhalt?FensterHinterhalt:FensterKraft:Ohne;
 public static bool Gross(int kunst)=>kunst==2||kunst==3||kunst==5;
 // Kampfwerte. Vergleichswerte der vorhandenen Klassen stehen in Magie.cs.
 public const float Grundtakt=.4f,Grundkraft=1.2f,Drittkraft=2.1f,Grundweite=1.65f,Drittweite=1.8f,Grundbogen=.95f,Nebenziel=.6f,
  Nachkraft=1.5f,Nachweite=2.6f,Nachbogen=.7f,Nachschritt=1.1f,Nachbremse=1.4f,
  Faecherkraft=2.6f,Stosskraft=8f,Stossweite=1.5f,StossNeben=.4f,Sturmkraft=1.35f,Sturmweite=2.9f,SturmTakt=.26f,Huelle=.3f,Huellenbremse=2;
 public const int Sturmschnitte=5;
 public const float Giftkraft=.095f,Giftdauer=8,Giftschub=2,Schubdauer=4;public const int Giftstufen=5;
 // Nebeltanz: Anteil der Schläge, die ins Leere gehen; im Nebel mehr.
 public const float Vorbei=.1f,VorbeiNebel=.25f,VorbeiHeilung=.01f,NebelKnapp=3,NebelSonst=1.5f,NebelFenster=2.5f,NebelHuelle=4,VorbeiHass=2.5f,VorbeiSchatten=6;
 public const float BegleiterLauf=9,BegleiterDeckung=.35f,BegleiterDauer=4,BegleiterGift=.22f,BegleiterTakt=1.5f;
 public static readonly string[] Wegtext={
  "Aus dem Schatten treffen deine großen Künste 65 % statt 50 % härter.",
  "Deine Dolche vergiften, bis zu fünfmal. Trifft eine große Kunst aus dem Schatten, wirkt das Gift 4 s lang doppelt so schnell. Grundangriffe treffen 30 % schwächer.",
  "Jeder zehnte Schlag geht ins Leere, im Nebel jeder vierte. Jeder davon bringt dir 1 % deines Lebens zurück. Nebel entsteht, wenn du einem Schlag ausweichst, eine große Kunst aus dem Schatten triffst oder die Rauchhülle wirkst. Grundangriffe treffen 26 % schwächer."};
 public static readonly string[] Kunstname={"Dolchstich","Nachsetzen","Fächerschnitt","Schattenstoß","Rauchhülle","Klingensturm"};
 public static readonly string[] Kunsttext={
  "Zwei Dolche im schnellen Wechsel. Jeder dritte Stich sitzt doppelt.",
  "Ein kurzer Satz nach vorn, ein Stich, der den Gegner bremst.",
  "Beide Klingen schneiden einmal rundum und unterbrechen schwache Gegner.",
  "Du verschwindest und stichst dem Ziel in den Rücken. Unterbricht schwache Gegner.",
  "Rauch fängt vier Sekunden lang Schaden ab und bremst nahe Gegner.",
  "Fünf Schnitte rundum, während du dich weiterbewegst."};
 // Lernweg in sieben Schritten, Reihenfolge wie Klassenlehre.Titel.
 public static readonly string[] Lernweg={
  "Triff Gegner mit den Dolchen.",
  "Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.",
  "Unterbrich einen Angriff mit Fächerschnitt oder Schattenstoß.",
  "Fange Schaden mit der Rauchhülle ab.",
  "Treffer sammeln Schatten. Wirke dreimal eine große Kunst, solange er über 70 steht, und warte nicht bis 100.",
  "Besiege einen Elite-Gegner oder Boss.",
  "Wähle deinen Weg und vergib einen Talentpunkt."};
 const string hilf="Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.";
 // Rollenkünste je Weg, Regeln nach Rolle in Rollen.cs. Werte wie bei den übrigen Klassen derselben Rolle.
 static Rollenkunst[] Rollenkuenste(int weg)=>weg==Nebeltanz?new[]{
   new Rollenkunst("Anlocken","Der Gegner greift 4 s lang nur dich an. Ein ahnungsloser Gegner kommt allein zu dir.",0,8,14),
   new Rollenkunst("Pfiff vom Dach","Alle Gegner im Umkreis von 8 m greifen dich 4 s lang an.",18,18,8),
   new Rollenkunst("Dazwischengehen","Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.",14,14,14,true),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)}
  :new[]{
   new Rollenkunst("Knaufschlag","Unterbricht den angesagten Angriff eines nahen Gegners.",8,11,3.2f),
   new Rollenkunst("Kniekehle","Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.",12,14,3.2f),
   new Rollenkunst("Abtauchen","Senkt deine Bedrohung bei allen Gegnern um 60 %.",0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)};
 // Ein Talentbaum je Weg, gleicher Aufbau wie in Talentpfade (Aktionen an den Stellen 3 und 5). Eltern, nötiger Rang, Höchstrang und Stufe je Platz gleich.
 public static readonly string[] Baumnamen={"Dachkante","Giftküche","Morgennebel"};
 static T.Wirkung W(int zauber,T.Wirkart art,float pro)=>new T.Wirkung(zauber,art,pro);
 static T.Knoten K(string name,string text,int eltern,int rang,int max,int stufe,int aktion,params T.Wirkung[] w)=>new T.Knoten(name,text,eltern,rang,max,stufe,aktion,w);
 public static readonly T.Knoten[][] Baeume={
  new[]{
   K("Leises Eisen","+4 % Kraft aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Kraft,.04f)),
   K("Langer Arm","Schattenstoß trifft +6 % härter, je Rang.",0,1,2,5,-1,W(3,T.Wirkart.Kraft,.06f)),
   K("Weiter Schwung","Klingensturm reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Radius,.07f)),
   K("Zweite Klinge","Schattenstoß: ein zweiter Stich folgt, +15 % Radius.",1,2,1,9,3,W(3,T.Wirkart.Nachtreffer,1),W(3,T.Wirkart.Radius,.15f)),
   K("Leichter Fuß","Schattenstoß kehrt -7 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(3,T.Wirkart.Abklingzeit,.07f),W(3,T.Wirkart.Kosten,.06f)),
   K("Sechster Schnitt","Klingensturm: ein weiterer Schnitt, +6 % Kraft.",2,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Kraft,.06f)),
   K("Enger Fächer","Fächerschnitt trifft +5 % härter und kostet -6 % Fokus, je Rang.",2,1,2,11,-1,W(2,T.Wirkart.Kraft,.05f),W(2,T.Wirkart.Kosten,.06f)),
   K("Ungesehen","Alle Spezialkünste: +6 % Kraft, -6 % Abklingzeit.",6,2,1,15,-1,W(-1,T.Wirkart.Kraft,.06f),W(-1,T.Wirkart.Abklingzeit,.06f))},
  new[]{
   K("Ruhiges Gemisch","-3 % Abklingzeit aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Abklingzeit,.03f)),
   K("Breite Klinge","Fächerschnitt reicht +8 % weiter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Radius,.08f)),
   K("Sparsame Dosis","Klingensturm kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Kosten,.08f)),
   K("Rückhand","Fächerschnitt: ein zweiter Schnitt folgt.",1,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1)),
   K("Frische Klinge","Fächerschnitt kehrt -8 % schneller wieder und trifft +5 % härter, je Rang.",1,2,2,9,-1,W(2,T.Wirkart.Abklingzeit,.08f),W(2,T.Wirkart.Kraft,.05f)),
   K("Lange Runde","Klingensturm: ein weiterer Schnitt, +10 % Radius.",2,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Radius,.1f)),
   K("Beizender Rauch","Rauchhülle hält +6 % mehr aus und kostet -5 % Fokus, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Kraft,.06f),W(4,T.Wirkart.Kosten,.05f)),
   K("Bitterer Rest","Alle Spezialkünste: -8 % Abklingzeit, +4 % Kraft.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.08f),W(-1,T.Wirkart.Kraft,.04f))},
  new[]{
   K("Dichter Rauch","Rauchhülle hält +5 % mehr aus, je Rang.",-1,0,2,3,-1,W(4,T.Wirkart.Kraft,.05f)),
   K("Weiter Kreis","Fächerschnitt reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Radius,.07f)),
   K("Voller Beutel","Rauchhülle kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(4,T.Wirkart.Kosten,.08f)),
   K("Kehrtwende","Fächerschnitt: ein zweiter Schnitt folgt, +8 % Radius.",1,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Radius,.08f)),
   K("Schneller Tritt","Fächerschnitt kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(2,T.Wirkart.Abklingzeit,.08f),W(2,T.Wirkart.Kosten,.06f)),
   K("Stiebende Hülle","Rauchhülle: Beim ersten Treffer schlägt eine Welle hinaus, +15 % Radius, +8 % Kraft.",2,2,1,9,4,W(4,T.Wirkart.Nachtreffer,1),W(4,T.Wirkart.Radius,.15f),W(4,T.Wirkart.Kraft,.08f)),
   K("Zweiter Beutel","Rauchhülle kehrt -7 % schneller wieder und hält +4 % mehr aus, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Abklingzeit,.07f),W(4,T.Wirkart.Kraft,.04f)),
   K("Nicht zu fassen","Alle Spezialkünste: -10 % Abklingzeit, -6 % Fokus.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.1f),W(-1,T.Wirkart.Kosten,.06f))}};
 // Ausbilderin am Feuer der Zuflucht; Figur vorläufig aus den Dorfleuten.
 public const string Ausbilder="Dachläuferin Hedda";
 public static readonly string[] Schritt={
  "Zwei Klingen, eine Bewegung. Fang klein an und bleib dran.",
  "Auf dem Dach weichst du nicht aus, wenn der Ziegel fällt, sondern kurz davor. Hier unten ist es genauso.",
  "Wer ausholt, sieht nur seinen eigenen Arm. Das ist dein Augenblick.",
  "Wirf den Rauch, bevor du ihn brauchst. Er hält nicht lange, aber du musst ja nur hindurch.",
  "Jeder Stich bringt dich näher an den Schatten. Stehst du darin, dann schlag groß zu. Wartest du zu lange, sieht dich jeder. Dreimal will ich das sehen.",
  "Such dir einen, um den alle einen Bogen machen. Und komm auf deinen eigenen Füßen zurück.",
  "Aus dem Rücken, mit Geduld oder mitten im Nebel. Nimm, was zu deinem Atem passt."};
 public static readonly string[] Danach={
  "In der Flutnacht hingen die Boote noch an ihren Ketten. Wir sind über die Dächer und haben die Leinen gekappt. Nicht alle.",
  "Die Leute reden leiser, wenn ich ans Feuer komme. Dabei schneide ich am liebsten Seile."};
 public static readonly string[] Fremde={
  "Fass die Dolche nicht an. Einer von beiden ist nicht sauber.",
  "Falls du nachts jemanden auf dem Dach hörst: Das bin ich. Schlaf weiter."};

 // Eintrag für Klassentafel. Steht am Ende, weil statische Felder in dieser Reihenfolge belegt werden.
 // Die Nummer eines Weges steht im Spielstand: nur anhängen, nie umsortieren.
 public static readonly Klassenart Art=new Klassenart(Kennung,Rolle.Nah,
  new Klassenweg(0,"Hinterhalt",Rolle.Nah,Wegtext[0]){Kuenste=Rollenkuenste(Hinterhalt)},
  new Klassenweg(1,"Gift",Rolle.Nah,Wegtext[1]){Kuenste=Rollenkuenste(Gift),Grund=.7f},
  new Klassenweg(2,"Nebeltanz",Rolle.Tank,Wegtext[2]){Kuenste=Rollenkuenste(Nebeltanz),Grund=.74f,Schutz=1.15f}){
  Name=Name,Wort=Name,Stil=2,Grundtakt=Grundtakt,Farbe=Farbe,Serie=1,Kraftname=Kraftname,Baumname=Baumnamen[0],Baum=Baeume[0],Baumnamen=Baumnamen,Baeume=Baeume,Waffe=Waffe,Haupt=Kunstname[0],Zusatz=Kunstname[1],
  Lerntext=Lernweg,Kunstnamen=new[]{Kunstname[2],Kunstname[3],Kunstname[4],Kunstname[5]},Kunsttexte=new[]{Kunsttext[2],Kunsttext[3],Kunsttext[4],Kunsttext[5]},Werk=new Schattenwerk(),
  Ausbilder=new Klassenausbilder(Ausbilder,"w","feld"){Schritt=Schritt,Danach=Danach,Fremde=Fremde}};
}
public static partial class Klassentafel {static partial void Schattenklinge(ref Klassenart a){a=Schattenlehre.Art;}}
// Anschluss an das Klassengerüst; die Regeln stehen in SchattenklingeKuenste.cs.
public sealed class Schattenwerk : Klassenwerk {
 public override bool Senden(Fahrt f,int kunst,Wache m,Vector2 ziel,Vector2 hand,float hoehe){f.SkSenden(kunst,m,ziel,hand,hoehe);return true;}
 public override void Treffer(Fahrt f,Wache m,int schaden,int kunst)=>f.SkTreffer(m,kunst);
 public override void Tick(Fahrt f,float dt)=>f.SkTick(dt);
 public override float Leid(Fahrt f,Wache m)=>f.SkLeid(m);
 public override void Bild(Ablauf a,float dt)=>a.SkBild(dt);
 public override bool EigeneKraft=>true;
 public override float Kraftstand(Fahrt f)=>f.Schatten/100;
 public override string Krafttext=>"Dolchtreffer und Ausweichen sammeln Schatten. Zwischen 70 und 100 treffen Fächerschnitt, Schattenstoß und Klingensturm viel härter und verbrauchen 40. Bei 100 wirst du gesehen und fällst auf 30 zurück.";
 public override string Kraftlage(Fahrt f)=>Schattenlehre.Lagename[Schattenlehre.Lage(f.Schatten)];
 static readonly float[] marken={Schattenlehre.Zwielicht/100,Schattenlehre.Fenster/100};
 public override float[] Kraftmarken=>marken;
 public override bool Lohnt(Fahrt f)=>f.Schatten>=Schattenlehre.Fenster;
 public override void Laden(Kapitel q)=>q.SkBereinigen();
 public override void Entfernen(Fahrt f)=>f.SkEntfernen();
 public override void GefaehrteTakt(Fahrt f,Gefaehrte c,float dt)=>f.SkGefaehrte(c,dt);
}
// Ein Schnitt, der kurz nach dem Auslösen folgt. mit: läuft mit der Figur. fenster: kam aus dem Schatten.
[Serializable] public sealed class Klingenschnitt {public Vector2 ort;public float nach,r,kraft;public int kunst;public bool mit,fenster;}
public sealed partial class Kapitel {
 // Fehlt in alten Ständen: JsonUtility lässt dann die Vorgabe stehen. Der Schatten selbst liegt in Wanderin.klassenstand.
 public List<Klingenschnitt> klingenschnitte=new List<Klingenschnitt>();
 public void SkBereinigen(){
  bool Gut(float x,float a,float b)=>x>=a&&x<=b; // NaN ergibt false
  klingenschnitte??=new List<Klingenschnitt>();
  klingenschnitte.RemoveAll(w=>w==null||!Gut(w.ort.x,-1e4f,1e4f)||!Gut(w.ort.y,-1e4f,1e4f)||!Gut(w.nach,-1,5)||!Gut(w.r,.1f,20)||!Gut(w.kraft,0,60)||!Schattenlehre.Gross(w.kunst));
  if(klingenschnitte.Count>16)klingenschnitte.RemoveRange(16,klingenschnitte.Count-16);
 }
}
}
