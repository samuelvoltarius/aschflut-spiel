using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using T=Aschflut.Talentpfade;
namespace Aschflut {
// Flutrufer (K4, Arbeitsname): bewegt das schwarze Wasser, das jede Flut in Pfützen und Brunnen zurücklässt.
// Ein Handwerk mit Lehrern, keine Gabe. Hier stehen nur Zahlen, Texte und Talentbäume; die Wirkung steht in FlutruferKuenste.cs.
//
// Klassenkraft Flutstand, 0 bis 100, Ruhelage 50:
//  - Steigende Künste (Grundangriff, Unterströmung) heben das Wasser, bei Ebbe treffen sie härter.
//  - Fallende Künste (Strudel, Sturzwelle, Wassermantel, Springflut, Heilung) senken es, bei Flut wirken sie stärker.
// So pendelt der Stand im Kampf von selbst; wer nur eine Seite benutzt, verliert den Zuschlag der anderen.
public static class Flutlehre {
 public const string Kennung="flutrufer",Name="Flutrufer",Waffe="Schöpfstab",Kraftname="Flutstand";
 public const int Klasse=5,Quell=1,Sturzflut=2,Gezeiten=3,Farbe=0x3f8fa8,Tief=0x17424f,Schaum=0xa9e6e4;
 public const float Ruhe=50,Ebbe=30,Flut=80,Ruecklauf=6;
 // Hub je Kunst: positiv hebt, negativ senkt. Künste 0 bis 5 wie in Magie.cs.
 public static readonly float[] Hub={9,15,-30,-35,-12,-45};
 public const float HeilHub=-12,SchutzHub=-12,GruppenHub=-20;
 public const float EbbeKraft=1.2f,FlutKraft=1.25f,FlutKraftSturz=1.35f,FlutWeite=1.1f;
 // Strudel, Sturzwelle und Springflut belohnen gezieltes Warten: ohne Flut schwächer, bei Flut noch einmal stärker. Heilung und Mantel nicht.
 public const float Trocken=.65f,Brandung=1.06f;
 public static float Angriff(int kunst,bool hoch)=>kunst==2||kunst==3||kunst==5?hoch?Brandung:Trocken:1;
 public static bool Fallend(int kunst)=>kunst>=2&&kunst<=5;
 public static int Lage(float stand)=>stand<=Ebbe?-1:stand>=Flut?1:0;
 public static readonly string[] Lagename={"Ebbe","Stillwasser","Flut"};
 // Faktor einer Kunst beim gegebenen Stand; der Stand danach folgt aus Hub.
 public static float Faktor(float stand,bool fallend,int weg)=>fallend?Lage(stand)>0?weg==Sturzflut?FlutKraftSturz:FlutKraft:1:Lage(stand)<0?EbbeKraft:1;
 public static float Nach(float stand,float hub)=>Clamp(stand+hub,0,100);
 // Kampfwerte. Vergleichswerte der vorhandenen Klassen stehen in Magie.cs.
 public const float Grundtakt=.46f,Grundkraft=1.1f,Schwallkraft=2.08f,GrundFokus=1.5f,Stroemung=2.2f,StroemungBreite=.3f,StroemungBremse=1.6f,
  Strudelkraft=2.3f,StrudelBremse=2.6f,Wellenkraft=4.4f,Rueckkraft=2.4f,Wellenweite=2.5f,WelleNach=.55f,RueckNach=.42f,
  Mantel=.37f,Springkraft=2.6f,Springweite=5.6f,SpringTakt=.36f;
 public const int Springwellen=4;
 // Quell: Becken heilt je Sekunde einen Anteil des Lebens. Sturzflut: Durchnässte leiden mehr. Gezeiten: Wechsel stärkt oder schwächt.
 public const float Beckenweite=4,Beckendauer=6,Beckenheilung=.008f,QuellSchaden=.85f,QuellHeilung=.88f,Ueberlauf=.15f,UeberlaufWeite=9,
  Naesse=.08f,Nassdauer=6,WechselMacht=.05f,WechselSchwaeche=.08f,WechselDauer=6,WechselWeite=12,BegleiterLauf=5,BegleiterHeilung=.06f;
 public static readonly string[] Wegtext={
  "Der Strudel hinterlässt ein Quellbecken, das dich und Gefährten heilt. Bei Flut läuft deine Heilung auf einen zweiten Verletzten über. Eigener Schaden 15 % schwächer.",
  "Bei Flut brechen deine großen Künste noch 8 % härter. Die Sturzwelle durchnässt Gegner: Sie erleiden 6 s lang 8 % mehr von dir.",
  "Kippt das Wasser zur Flut, trifft die Gruppe 6 s lang 5 % härter. Kippt es zur Ebbe, treffen nahe Gegner 8 % schwächer. Eigene Grundangriffe treffen 22 % schwächer."};
 public static readonly string[] Kunstname={"Schwarzwasser","Unterströmung","Strudel","Sturzwelle","Wassermantel","Springflut"};
 public static readonly string[] Kunsttext={
  "Schwarzes Wasser trifft den Gegner und hebt deinen Flutstand. Jeder dritte Schwall trifft schwerer.",
  "Eine flache Strömung läuft durch mehrere Gegner, bremst sie und hebt den Flutstand deutlich.",
  "Ein Strudel zieht Gegner zu dir, bremst sie und unterbricht schwache.",
  "Eine Welle bricht über dem Ziel und zieht sich dann zurück. Beides trifft.",
  "Ein Mantel aus Wasser fängt vier Sekunden lang Schaden ab.",
  "Vier Wellen laufen von dir aus, jede weiter als die vorige."};
 // Lernweg in sieben Schritten, Reihenfolge wie Klassenlehre.Titel.
 public static readonly string[] Lernweg={
  "Triff Gegner mit Schwarzwasser.",
  "Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.",
  "Unterbrich einen Angriff mit Strudel oder Sturzwelle.",
  "Fange Schaden mit dem Wassermantel ab.",
  "Dein Wasser steigt mit Schwarzwasser und fällt mit den großen Künsten. Wirke drei große Künste bei Flut.",
  "Besiege einen Elite-Gegner oder Boss.",
  "Wähle deinen Weg und vergib einen Talentpunkt."};
 const string hilf="Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.";
 // Rollenkünste je Weg, Regeln nach Rolle in Rollen.cs. Werte wie bei den übrigen Klassen derselben Rolle.
 public static Rollenkunst[] Rollenkuenste(int weg)=>weg==Quell?new[]{
   new Rollenkunst("Klares Wasser","Heilt dich oder den gewählten Gefährten und senkt den Flutstand.",20,1.8f,16,true),
   new Rollenkunst("Wasserhaut","Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.",22,8,16,true),
   new Rollenkunst("Auswaschen","Entfernt Glutmal, Schlammgift und Bannfluch.",12,5,16,true),
   new Rollenkunst("Ans Ufer holen","Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.",35,40,12,true)}
  :weg==Sturzflut?new[]{
   new Rollenkunst("Wasser im Atem","Unterbricht den angesagten Angriff eines Gegners.",12,11,12),
   new Rollenkunst("Tümpel","Hält einen Gegner 6 s lang fest. Jeder Treffer löst ihn. Wirkt nicht auf Bosse.",18,18,12),
   new Rollenkunst("Untertauchen","Senkt deine Bedrohung bei allen Gegnern um 60 %.",0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)}
  :new[]{
   new Rollenkunst("Unterspülen","Der Gegner erleidet 8 s lang 8 % mehr Schaden und trifft selbst 12 % schwächer.",12,14,12){Bloesse=.08f,Schwaeche=.12f,Dauer=8},
   new Rollenkunst("Auflaufendes Wasser","Du und Gefährten im Umkreis von 14 m treffen 8 s lang 9 % härter.",20,24,14){Macht=.09f,Dauer=8},
   new Rollenkunst("Ablaufendes Wasser","Du oder der gewählte Gefährte erleidet 5 s lang 20 % weniger Schaden und erhält 25 Fokus.",12,12,16,true){Beistand=.2f,Fokus2=25,Dauer=5},
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)};
 // Ein Talentbaum je Weg, gleicher Aufbau wie in Talentpfade (Aktionen an den Stellen 3 und 5). Eltern, nötiger Rang, Höchstrang und Stufe je Platz gleich.
 public static readonly string[] Baumnamen={"Quellgrund","Wogenpfad","Mondlauf"};
 static T.Wirkung W(int zauber,T.Wirkart art,float pro)=>new T.Wirkung(zauber,art,pro);
 static T.Knoten K(string name,string text,int eltern,int rang,int max,int stufe,int aktion,params T.Wirkung[] w)=>new T.Knoten(name,text,eltern,rang,max,stufe,aktion,w);
 public static readonly T.Knoten[][] Baeume={
  new[]{
   K("Tiefer Brunnen","Strudel und Quellbecken: +5 % Kraft je Rang.",-1,0,2,3,-1,W(2,T.Wirkart.Kraft,.05f)),
   K("Breites Becken","Strudel und Quellbecken reichen +7 % weiter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Radius,.07f)),
   K("Weiches Wasser","Wassermantel kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(4,T.Wirkart.Kosten,.08f)),
   K("Zweiter Quell","Strudel: ein zweiter Strudel folgt, +12 % Radius.",1,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Radius,.12f)),
   K("Stetiger Zulauf","Strudel kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(2,T.Wirkart.Abklingzeit,.08f),W(2,T.Wirkart.Kosten,.06f)),
   K("Überlaufender Mantel","Wassermantel: Beim ersten Treffer schlägt eine Welle hinaus, +15 % Radius, +8 % Kraft.",2,2,1,9,4,W(4,T.Wirkart.Nachtreffer,1),W(4,T.Wirkart.Radius,.15f),W(4,T.Wirkart.Kraft,.08f)),
   K("Dichte Haut","Wassermantel hält +6 % mehr aus und kehrt -5 % schneller wieder, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Kraft,.06f),W(4,T.Wirkart.Abklingzeit,.05f)),
   K("Grundwasser","Alle Spezialkünste: -10 % Abklingzeit, -6 % Fokus.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.1f),W(-1,T.Wirkart.Kosten,.06f))},
  new[]{
   K("Schwerer Schwall","+4 % Kraft aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Kraft,.04f)),
   K("Breiter Kamm","Sturzwelle reicht +7 % weiter, je Rang.",0,1,2,5,-1,W(3,T.Wirkart.Radius,.07f)),
   K("Langer Anlauf","Springflut trifft +6 % härter, je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Kraft,.06f)),
   K("Kreuzsee","Sturzwelle: eine Nachwelle bricht neben dem Ziel, +10 % Radius.",1,2,1,9,3,W(3,T.Wirkart.Nachtreffer,1),W(3,T.Wirkart.Radius,.1f)),
   K("Kurze Dünung","Sturzwelle kehrt -8 % schneller wieder und trifft +5 % härter, je Rang.",1,2,2,9,-1,W(3,T.Wirkart.Abklingzeit,.08f),W(3,T.Wirkart.Kraft,.05f)),
   K("Siebte Welle","Springflut: eine weitere Welle, +10 % Radius.",2,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Radius,.1f)),
   K("Sog der Tiefe","Strudel kostet -8 % Fokus und trifft +4 % härter, je Rang.",2,1,2,11,-1,W(2,T.Wirkart.Kosten,.08f),W(2,T.Wirkart.Kraft,.04f)),
   K("Schwarzer Kamm","Alle Spezialkünste: +5 % Kraft, -5 % Abklingzeit.",6,2,1,15,-1,W(-1,T.Wirkart.Kraft,.05f),W(-1,T.Wirkart.Abklingzeit,.05f))},
  new[]{
   K("Ruhiger Pegel","-3 % Abklingzeit aller Spezialkünste je Rang.",-1,0,2,3,-1,W(-1,T.Wirkart.Abklingzeit,.03f)),
   K("Weite Strömung","Strudel reicht +8 % weiter, je Rang.",0,1,2,5,-1,W(2,T.Wirkart.Radius,.08f)),
   K("Flaches Ufer","Springflut kostet -8 % Fokus je Rang.",0,1,2,5,-1,W(5,T.Wirkart.Kosten,.08f)),
   K("Doppelter Sog","Strudel: ein zweiter Strudel folgt, -8 % Abklingzeit.",1,2,1,9,2,W(2,T.Wirkart.Nachtreffer,1),W(2,T.Wirkart.Radius,.1f),W(2,T.Wirkart.Abklingzeit,.08f)),
   K("Tiefer Zug","Strudel trifft +8 % härter und kostet -5 % Fokus, je Rang.",1,2,2,9,-1,W(2,T.Wirkart.Kraft,.08f),W(2,T.Wirkart.Kosten,.05f)),
   K("Lange Tide","Springflut: eine weitere Welle, +15 % Radius.",2,2,1,9,5,W(5,T.Wirkart.Nachtreffer,1),W(5,T.Wirkart.Radius,.15f)),
   K("Deichwache","Wassermantel hält +7 % mehr aus und kostet -5 % Fokus, je Rang.",2,1,2,11,-1,W(4,T.Wirkart.Kraft,.07f),W(4,T.Wirkart.Kosten,.05f)),
   K("Springtide","Alle Spezialkünste: -9 % Abklingzeit, +5 % Kraft.",6,2,1,15,-1,W(-1,T.Wirkart.Abklingzeit,.09f),W(-1,T.Wirkart.Kraft,.05f))}};

 // Eintrag für Klassentafel. Steht am Ende, weil statische Felder in dieser Reihenfolge belegt werden.
 // Die Nummer eines Weges steht im Spielstand: nur anhängen, nie umsortieren.
 public static readonly Klassenart Art=new Klassenart(Kennung,Rolle.Magie,
  new Klassenweg(0,"Quell",Rolle.Heiler,Wegtext[0]){Kuenste=Rollenkuenste(Quell)},
  new Klassenweg(1,"Sturzflut",Rolle.Magie,Wegtext[1]){Kuenste=Rollenkuenste(Sturzflut)},
  new Klassenweg(2,"Gezeiten",Rolle.Stuetze,Wegtext[2]){Kuenste=Rollenkuenste(Gezeiten),Grund=.78f}){
  Name=Name,Wort=Name,Stil=0,Grundtakt=Grundtakt,Farbe=Farbe,Serie=1,Kraftname=Kraftname,Baumname=Baumnamen[0],Baum=Baeume[0],Baumnamen=Baumnamen,Baeume=Baeume,Waffe=Waffe,Haupt=Kunstname[0],Zusatz=Kunstname[1],
  Lerntext=Lernweg,Kunstnamen=new[]{Kunstname[2],Kunstname[3],Kunstname[4],Kunstname[5]},Kunsttexte=new[]{Kunsttext[2],Kunsttext[3],Kunsttext[4],Kunsttext[5]},Werk=new Flutwerk(),
  Ausbilder=new Klassenausbilder(Flutausbilder.Name,"w","feld"){Schritt=Flutausbilder.Schritt,Danach=Flutausbilder.Danach,Fremde=Flutausbilder.Fremde}};
}
public static partial class Klassentafel {static partial void Flutrufer(ref Klassenart a){a=Flutlehre.Art;}}
// Anschluss an das Klassengerüst; die Regeln stehen in FlutruferKuenste.cs.
public sealed class Flutwerk : Klassenwerk {
 public override bool Senden(Fahrt f,int kunst,Wache m,Vector2 ziel,Vector2 hand,float hoehe){f.FlutSenden(kunst,m,hand,hoehe);return true;}
 public override bool Rolle(Fahrt f,int i,int wer,Wache m)=>f.FlutRolle(i,wer,m);
 public override void Treffer(Fahrt f,Wache m,int schaden,int kunst)=>f.FlutTreffer(m);
 public override void Tick(Fahrt f,float dt)=>f.FlutTick(dt);
 public override float Faktor(Fahrt f,Wache m,int kunst)=>f.FlutSchadensfaktor(m);
 public override void Bild(Ablauf a,float dt)=>a.FlutBild(dt);
 public override bool EigeneKraft=>true;
 public override float Kraftstand(Fahrt f)=>f.Flutstand/100;
 public override string Krafttext=>"Schwarzwasser und Unterströmung heben das Wasser, alle anderen Künste und deine Heilung senken es. Bei Ebbe treffen die hebenden Künste härter. Strudel, Sturzwelle und Springflut brauchen Flut: Ohne sie treffen sie ein Drittel schwächer.";
 public override string Kraftlage(Fahrt f)=>Flutlehre.Lagename[Flutlehre.Lage(f.Flutstand)+1];
 static readonly float[] marken={Flutlehre.Ebbe/100f,Flutlehre.Flut/100f};
 public override float[] Kraftmarken=>marken;
 public override bool Lohnt(Fahrt f)=>f.Flutstand>=Flutlehre.Flut;
 public override void Laden(Kapitel q)=>q.FlutBereinigen();
 public override void Entfernen(Fahrt f)=>f.FlutEntfernen();
 public override void GefaehrteTakt(Fahrt f,Gefaehrte c,float dt)=>f.FlutGefaehrte(c,dt); // jeder Takt: Ein Heiler wirkt fast immer
}
// Eine Welle, die erst nach kurzer Zeit bricht. art 0 bricht nach außen, 1 zieht zur Mitte. mit = läuft mit der Figur.
[Serializable] public sealed class Flutwelle {public Vector2 ort;public float nach,r,kraft;public int art,kunst;public bool mit,naesst;}
[Serializable] public sealed class Quellbecken {public Vector2 ort;public float rest,r,kraft,takt;public int von;}
public sealed partial class Kapitel {
 // Fehlen in alten Ständen: JsonUtility lässt dann die Vorgaben stehen. Der Flutstand selbst liegt in Wanderin.klassenstand.
 public List<Flutwelle> flutwellen=new List<Flutwelle>();public List<Quellbecken> quellbecken=new List<Quellbecken>();
 public void FlutBereinigen(){
  bool Gut(float x,float a,float b)=>x>=a&&x<=b; // NaN ergibt false
  bool Ort(Vector2 o)=>Gut(o.x,-1e4f,1e4f)&&Gut(o.y,-1e4f,1e4f);
  flutwellen??=new List<Flutwelle>();quellbecken??=new List<Quellbecken>();
  flutwellen.RemoveAll(w=>w==null||!Ort(w.ort)||!Gut(w.nach,-1,5)||!Gut(w.r,.1f,20)||!Gut(w.kraft,0,60)||w.art<0||w.art>1||w.kunst<2||w.kunst>5);
  quellbecken.RemoveAll(b=>b==null||!Ort(b.ort)||!Gut(b.rest,0,30)||!Gut(b.r,.1f,20)||!Gut(b.kraft,0,5)||!Gut(b.takt,-1,2)||b.von<0||b.von>=Fahrt.Gruppenplaetze);
  if(flutwellen.Count>24)flutwellen.RemoveRange(24,flutwellen.Count-24);if(quellbecken.Count>5)quellbecken.RemoveRange(5,quellbecken.Count-5);
 }
}
}
