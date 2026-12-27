using System;
using UnityEngine;
using static Aschflut.Talentpfade;
namespace Aschflut {
// K3 Wildhüter: Tiergefährte und Kräuter. Hier stehen nur Daten: Wege, Künste, Talente und Lernweg.
// Das gemeinsame Klassengerüst (Klassenwege.cs, Talentpfade.cs, Klassenlehre.cs) liest sie über diese eine Klasse.
// Wie Tier und Künste im Kampf wirken, steht in WildhueterKampf.cs.
public static class Wildhueterlehre {
 public const string Kennung="wildhueter",Name="Wildhüter",Kraftname="Bindung",Baumname="Pfad der Wildnis";
 public const int WegBaer=1,WegKraeuter=2,WegWolf=3; // Nummern stehen in Spielständen
 public const int Farbe=0x9fd074;
 // Begleiter (Birk): Vorrat je Sekunde, Schild für den Schwächsten und Heilung für alle in Reichweite, als Anteil des Lebens.
 public const float BegleiterLauf=6.5f,BegleiterRinde=.10f,BegleiterHeilung=.035f,BegleiterWeite=12;
 // Künste 2 bis 5
 public static readonly string[] Kunstnamen={"Dornenranke","Hetze","Rindenhaut","Wildruf"},
  Kunsttexte={"Ranken brechen um dich hervor, unterbrechen und verlangsamen Gegner.","Dein Tier springt das Ziel an und trifft hart. Ohne Tier wirfst du selbst.","Eine Rindenhaut fängt Schaden für dich und dein Tier ab.","Dein Tier ruft die Wildnis: vier Wellen treffen Gegner um das Tier."},
  Lerntext={"Triff Gegner mit deiner Waffe.","Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.","Unterbrich einen Angriff mit der Dornenranke oder einem kräftigen Treffer.","Fange Schaden mit der Rindenhaut ab.","Deine Treffer und die deines Tieres sammeln Bindung. Fünf Bindung verstärken die nächste Kunst und dein Tier.","Besiege einen Elite-Gegner oder Boss.","Wähle deine Spielweise und vergib einen Talentpunkt."};
 static Talentpfade.Wirkung W(int kunst,Wirkart art,float pro)=>new Talentpfade.Wirkung(kunst,art,pro);
 static Knoten K(string name,string text,int eltern,int elternRang,int max,int stufe,int aktion,params Talentpfade.Wirkung[] w)=>new Knoten(name,text,eltern,elternRang,max,stufe,aktion,w);
 // Ein Baum je Weg, je acht Knoten nach den gemeinsamen Regeln (Talentpfade.Pruefen).
 // Eltern, nötiger Rang, Höchstrang und Stufe je Platz sind in allen drei gleich, damit Ränge beim Wegwechsel gültig bleiben.
 public static readonly string[] Baumnamen={"Bärenpfad","Kräuterpfad","Rudelpfad"};
 public static readonly Knoten[][] Baeume={
  new[]{
   K("Witterung","+4 % Kraft aller Künste je Rang.",-1,0,2,3,-1,W(-1,Wirkart.Kraft,.04f)),
   K("Tiefe Wurzeln","Dornenranke reicht weiter: +7 % Radius je Rang.",0,1,2,5,-1,W(2,Wirkart.Radius,.07f)),
   K("Feste Borke","Rindenhaut kostet weniger: -8 % Fokus je Rang.",0,1,2,5,-1,W(4,Wirkart.Kosten,.08f)),
   K("Wuchernde Ranken","Dornenranke: Zwei weitere Wellen folgen, +12 % Radius.",1,2,1,9,2,W(2,Wirkart.Nachtreffer,2),W(2,Wirkart.Radius,.12f)),
   K("Schwere Tatze","Hetze kehrt schneller wieder und trifft härter: -8 % Abklingzeit, +6 % Kraft je Rang.",1,2,2,9,-1,W(3,Wirkart.Abklingzeit,.08f),W(3,Wirkart.Kraft,.06f)),
   K("Dornenrinde","Rindenhaut: Der erste abgefangene Treffer löst eine Dornenwelle aus, +15 % Radius, -10 % Abklingzeit.",2,2,1,9,4,W(4,Wirkart.Nachtreffer,1),W(4,Wirkart.Radius,.15f),W(4,Wirkart.Abklingzeit,.1f)),
   K("Langer Atem","Rindenhaut hält +5 % mehr aus und kehrt -6 % schneller wieder, je Rang.",2,1,2,11,-1,W(4,Wirkart.Kraft,.05f),W(4,Wirkart.Abklingzeit,.06f)),
   K("Eins mit der Wildnis","Alle Künste: +7 % Kraft, -8 % Abklingzeit.",6,2,1,15,-1,W(-1,Wirkart.Kraft,.07f),W(-1,Wirkart.Abklingzeit,.08f))},
  new[]{
   K("Grüner Daumen","-3 % Abklingzeit aller Künste je Rang.",-1,0,2,3,-1,W(-1,Wirkart.Abklingzeit,.03f)),
   K("Weites Blätterdach","Rindenhaut heilt Gefährten in größerem Umkreis: +8 % je Rang.",0,1,2,5,-1,W(4,Wirkart.Radius,.08f)),
   K("Sparsame Hand","Rindenhaut kostet weniger: -8 % Fokus je Rang.",0,1,2,5,-1,W(4,Wirkart.Kosten,.08f)),
   K("Blühende Rinde","Rindenhaut: Der erste abgefangene Treffer löst eine Blütenwelle aus, +20 % Radius.",1,2,1,9,4,W(4,Wirkart.Nachtreffer,1),W(4,Wirkart.Radius,.2f)),
   K("Ruf des Waldes","Wildruf heilt auf diesem Weg. Er kehrt -8 % schneller wieder und kostet -6 % Fokus, je Rang.",1,2,2,9,-1,W(5,Wirkart.Abklingzeit,.08f),W(5,Wirkart.Kosten,.06f)),
   K("Rankengarten","Dornenranke: Zwei weitere Wellen folgen, +12 % Radius, -8 % Abklingzeit.",2,2,1,9,2,W(2,Wirkart.Nachtreffer,2),W(2,Wirkart.Radius,.12f),W(2,Wirkart.Abklingzeit,.08f)),
   K("Morgentau","Rindenhaut kehrt -6 % schneller wieder, Dornenranke kostet -8 % Fokus, je Rang.",2,1,2,11,-1,W(4,Wirkart.Abklingzeit,.06f),W(2,Wirkart.Kosten,.08f)),
   K("Herz des Waldes","Alle Künste: -10 % Abklingzeit, +5 % Kraft.",6,2,1,15,-1,W(-1,Wirkart.Abklingzeit,.1f),W(-1,Wirkart.Kraft,.05f))},
  new[]{
   K("Scharfe Sinne","+4 % Kraft aller Künste je Rang.",-1,0,2,3,-1,W(-1,Wirkart.Kraft,.04f)),
   K("Weiter Ruf","Wildruf reicht weiter: +7 % Radius je Rang.",0,1,2,5,-1,W(5,Wirkart.Radius,.07f)),
   K("Zähe Jagd","Hetze kostet weniger: -8 % Fokus je Rang.",0,1,2,5,-1,W(3,Wirkart.Kosten,.08f)),
   K("Rudelruf","Wildruf: Zwei weitere Wellen folgen, +10 % Radius.",1,2,1,9,5,W(5,Wirkart.Nachtreffer,2),W(5,Wirkart.Radius,.1f)),
   K("Blutspur","Hetze kehrt schneller wieder und trifft härter: -8 % Abklingzeit, +6 % Kraft je Rang.",1,2,2,9,-1,W(3,Wirkart.Abklingzeit,.08f),W(3,Wirkart.Kraft,.06f)),
   K("Reißende Dornen","Dornenranke: Eine weitere Welle folgt, +10 % Kraft, -8 % Abklingzeit.",2,2,1,9,2,W(2,Wirkart.Nachtreffer,1),W(2,Wirkart.Kraft,.1f),W(2,Wirkart.Abklingzeit,.08f)),
   K("Nachsetzen","Hetze kehrt -6 % schneller wieder, Dornenranke kostet -6 % Fokus, je Rang.",2,1,2,11,-1,W(3,Wirkart.Abklingzeit,.06f),W(2,Wirkart.Kosten,.06f)),
   K("Herz des Rudels","Alle Künste: +8 % Kraft, -8 % Abklingzeit.",6,2,1,15,-1,W(-1,Wirkart.Kraft,.08f),W(-1,Wirkart.Abklingzeit,.08f))}};
 public static readonly Klassenausbilder Ausbilder=new Klassenausbilder("Hadwig","w"){
  Schritt=new[]{
   "Du riechst nach Rauch und Angst. Das legt sich. Zeig mir zuerst, dass du triffst.",
   "Ein Tier wartet nicht, bis es getroffen wird. Achte auf den Boden und geh zur Seite, bevor der Hieb fällt.",
   "Wer ausholt, steht fest. Lass die Dornen wachsen, dann bricht der Angriff ab.",
   "Rinde ist langsam und zäh. Zieh sie dir über und lass den nächsten Hieb darin stecken.",
   "Ein Wolf folgt keinem Befehl. Er folgt dir, wenn ihr zusammen jagt. Sammle Bindung und nutze sie dann in einem Zug.",
   "Es gibt da draußen etwas, das größer ist als du. Geh hin. Ob ein Tier dich begleitet, entscheidet es selbst.",
   "Bär, Kraut oder Wolf. Ich habe alle drei versucht und bin beim Bären geblieben. Entscheide du für dich."},
  Danach=new[]{
   "Fang nie das letzte Tier einer Gegend. Ich habe es einmal getan. Der Wald dort ist heute noch still.",
   "Mein Bär hieß Mull. In der Flutnacht lief er vom Feuer weg und ich zum Feuer hin. Ich suche ihn noch.",
   "Futter, Ruhe, Geduld. Wer davon eins vergisst, hat bald nur noch eine Leine in der Hand.",
   "Wenn dein Tier umkehrt, geh mit. Es hat früher gemerkt als du, dass es genug ist."},
  Fremde=new[]{
   "Tritt leise. Neben mir schläft vielleicht etwas.",
   "Einen Hasen oder Raben darfst du auch zähmen. Aber schick ihn nicht in deine Kämpfe.",
   "Du hast deinen Weg. Meiner geht auf vier Pfoten."}};
 // Steht zuletzt: Die Felder darüber müssen beim Anlegen schon gefüllt sein.
 public static readonly Klassenart Klasse=new Klassenart(Kennung,Rolle.Nah,
  new Klassenweg(0,"Bär",Rolle.Tank,"Dein Tier stellt sich vor dich und zieht Gegner auf sich. Es erleidet 45 % weniger Schaden. Eigene Grundangriffe treffen 25 % schwächer."){Schutz=1.2f,Kuenste=new[]{
   new Rollenkunst("Bärenruf","Der Gegner greift 4 s lang dich und dein Tier an. Ein ahnungsloser Gegner kommt allein.",0,8,14),
   new Rollenkunst("Grollen","Alle Gegner im Umkreis von 8 m greifen 4 s lang dich und dein Tier an.",18,18,8),
   new Rollenkunst("Breiter Rücken","Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.",14,14,14,true),
   new Rollenkunst("Aufhelfen","Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.",0,1,2.6f,true)}},
  new Klassenweg(1,"Kräuter",Rolle.Heiler,"Die Rindenhaut heilt dich, dein Tier und Gefährten im Umkreis von 12 m um 10 % des Lebens. Eigene Grundangriffe treffen 25 % schwächer."){Kuenste=new[]{
   new Rollenkunst("Kräuterumschlag","Heilt dich oder den gewählten Gefährten.",20,1.8f,16,true),
   new Rollenkunst("Schutzrinde","Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.",22,8,16,true),
   new Rollenkunst("Bittertrank","Entfernt Glutmal, Schlammgift und Bannfluch.",12,5,16,true),
   new Rollenkunst("Lebenswurzel","Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.",35,40,12,true)}},
  new Klassenweg(2,"Wolf",Rolle.Nah,"Dein Tier jagt, was du angreifst, und trifft 50 % härter als vor der Spezialisierung. Eigene Grundangriffe treffen 28 % schwächer."){Schutz=.9f,Kuenste=new[]{
   new Rollenkunst("Kehlbiss","Unterbricht den angesagten Angriff eines nahen Gegners.",8,11,3.2f),
   new Rollenkunst("Fährtenschlinge","Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.",12,14,3.2f),
   new Rollenkunst("Untertauchen","Senkt deine Bedrohung bei allen Gegnern um 60 %.",0,20,99),
   new Rollenkunst("Aufhelfen","Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.",0,1,2.6f,true)}}){
  Name=Name,Wort=Name,Stil=2,Waffe="Speer & Kräutertasche",Farbe=Farbe,Serie=2,Kraftname=Kraftname,Baumname=Baumname,Baum=Baeume[0],Baeume=Baeume,Baumnamen=Baumnamen,Ausbilder=Ausbilder,Lerntext=Lerntext,Kunstnamen=Kunstnamen,Kunsttexte=Kunsttexte,Werk=new Wildhueterwerk()};
}
public static partial class Klassentafel {static partial void Wildhueter(ref Klassenart a){a=Wildhueterlehre.Klasse;}}
// Verbindet das gemeinsame Klassengerüst mit den Regeln in WildhueterKampf.cs. Hat selbst keinen Zustand.
public sealed class Wildhueterwerk:Klassenwerk {
 public override bool Senden(Fahrt f,int kunst,Wache m,Vector2 ziel,Vector2 hand,float hoehe)=>kunst>=2&&f.WildhueterKunst(kunst,m,ziel);
 public override bool Rolle(Fahrt f,int i,int wer,Wache m){f.WildhueterRuf(i,wer,m);return false;}
 public override void Tick(Fahrt f,float dt)=>f.WildhueterTick(dt);
 public override void GefaehrteTakt(Fahrt f,Gefaehrte c,float dt)=>f.WildhueterGefaehrte(c,dt);
 public override void Bild(Ablauf a,float dt)=>a.WildhueterToene();
 public override float Faktor(Fahrt f,Wache m,int kunst)=>kunst==0?f.WildhueterGrund:1;
 public override float Leid(Fahrt f,Wache m)=>f.WildhueterSchutz;
 public override void Entfernen(Fahrt f)=>f.WhLeeren();
 public override Vector2 Opferort(Fahrt f,Wache m)=>f.HauptOrt(m);
 public override void Flaeche(Fahrt f,Zeichen a,Wache m)=>f.WildtierFlaeche(a,m);
 public override bool Pfuetze(Fahrt f,Zeichen a)=>f.WildtierPfuetze(a);
 public override bool Faengt(Fahrt f,Vector2 von,Funke schuss)=>f.WildtierFaengt(von,schuss.ort,schuss.r,schuss.kraft,f.k.Wacht(schuss.wer));
 public override bool Haelt(Fahrt f,Wache m,float kraft){if(!f.WildtierHaelt(m))return false;f.WildtierLeiden(kraft,m);return true;}
}
}
