namespace Aschflut {
// Volk, gewählt bei der Reise; der Kampfstil bleibt die Klasse. Beide zusammen ergeben die Vorgeschichte.
// -1 = ohne Herkunft (Altstände, Proben): diese Profile behalten ihre bisherigen Werte.
public static class Herkunft {
 public const int Anzahl=3;
 public static readonly string[] Namen={"Aschenvolk","Gezeitenvolk","Glockenhirten"};
 static readonly string[] Wurzel={
   "Die Aschenleute vom Salzgrat hüten die Wachfeuer über dem Gezeitenkloster.",
   "Das Gezeitenvolk des Sonnenhafens liest Strom und Flut von den Molen.",
   "Die Glockenhirten treiben ihre Herden zwischen den Glocken des Bruchs."};
 static readonly string[] Rolle={
   "Mit dem Sternstab weist du der Gruppe den Weg.",
   "Mit dem Mondbogen deckst du die Gruppe von weitem.",
   "Mit Schwert und Schild hältst du die Gruppe zusammen.",
   "Mit freier Hand springst du ein, wo etwas fehlt."};
 static readonly string[] Gabe={"Wachglut: +12 Fokus","Flutsinn: stärkere Heilung","Herdenschritt: 4 % mehr Tempo"};
 static readonly string[] Gruss={
   "Die Wachen am Altar erkennen das Feuerzeichen deines Volkes.",
   "Die Fischer am Ufer nicken dir als Gezeitenkind zu.",
   "Ein Hirte pfeift dir den alten Gruß der Glockenhirten."};
 // Art (Mensch, Zwerg, Elf) ist eine eigene Achse neben Herkunft und Kampfstil; -1 = Altstand ohne Art.
 public const int ArtAnzahl=3;
 public static readonly string[] Arten={"Mensch","Zwerg","Elf"};
 // Ein Satz je Art und Herkunft (Index art*Anzahl+h): jede der neun Paarungen hat ihre eigene Geschichte, nur Text.
 static readonly string[] ArtHerkunft={
   "Menschen kamen spät zum Salzgrat; das Aschenvolk nahm dich dennoch ans Feuer.",
   "Menschen vom Festland kamen an die Molen; das Gezeitenvolk lehrte dich die Flut.",
   "Menschen zogen den Herden nach; die Glockenhirten lehrten dich ihre Töne.",
   "Deine Zwergensippe schürt am Salzgrat die Wachfeuer und hält am Meiler Stand.",
   "Deine Zwergensippe setzte die Molen; das Gezeitenvolk vertraut ihrem Stein.",
   "Deine Zwergensippe goss Glocken des Bruchs; die Hirten kennen jeden Klang.",
   "Elfen sehen Wachfeuer weit; das Aschenvolk hört auf deinen Rat.",
   "Elfen hören die Flut vor dem Anstieg; das Gezeitenvolk achtet deine Warnung.",
   "Elfen hören die Glocken früher als alle; die Glockenhirten folgen deinem Ohr."};
 static readonly string[] Genitiv={"des Aschenvolks","des Gezeitenvolks","der Glockenhirten"};
 // Einmalige Begegnung am Herkunftsort (Kohlenmeiler, Moosstufen, alte Pfähle), Index h*ArtAnzahl+art; Altstand ohne Art bekommt nichts.
 static readonly string[] Ortsbegegnung={
   "Ein Köhler grüßt den Menschen am Meiler: Die Glut des Kronenhirschs wärmt den Weg zur Schmiedewacht.",
   "Ein Köhler klopft dem Zwerg auf den Meilerstein: Die Kohle zieht zur Schmiedewacht, der Hirsch hält sie heiß.",
   "Ein Köhler fragt den Elfen nach dem Funken: Der Kronenhirsch trägt die Glut vom Kohlenwald zur Schmiedewacht.",
   "Eine Fischerin warnt den Menschen: Der Kronenhirsch floh vor der Flut, sein Weg zum roten Kessel führt hier vorbei.",
   "Eine Fischerin prüft mit dem Zwerg die Stufen: Hier führt der Weg vom Kohlenwald zum roten Kessel vorbei.",
   "Eine Fischerin lauscht mit dem Elfen: Der Hirsch floh vor der Flut, sein Weg zum roten Kessel führt hier vorbei.",
   "Ein alter Hirte erzählt dem Menschen: Der Kronenhirsch war Leithirsch, die Pfähle halten den Weg zur Schmiedewacht offen.",
   "Ein alter Hirte lobt vor dem Zwerg die festen Pfähle: Sie halten den Weg Kohlenwald–Schmiedewacht offen.",
   "Ein alter Hirte lauscht mit dem Elfen dem Ton: Der Kronenhirsch war ihr Leithirsch, die Pfähle halten den Weg offen."};
 public static string Begegnung(int art,int h)=>!ArtGewaehlt(art)||h<0||h>=Anzahl?"":Ortsbegegnung[h*ArtAnzahl+art];
 public static bool ArtGueltig(int a)=>a>=-1&&a<ArtAnzahl;
 // Eine neue Reise braucht eine ausdrücklich gewählte Art (0..2); -1 bleibt nur für Altstände und die Übung.
 public static bool ArtGewaehlt(int a)=>a>=0&&a<ArtAnzahl;
 // Vorgeschichte aus allen drei Achsen: Art, Herkunft und Kampfstil werden namentlich genannt. Die Art gibt nur Text, keinen Wert.
 public static string Geschichte(int art,int h,int stil){
   string basis=Geschichte(h,stil);
   if(art<0||art>=ArtAnzahl||basis.Length==0)return basis;
   return "Als "+Arten[art]+" "+Genitiv[h]+" gehst du den Weg mit "+Fahrt.Stile[stil]+". "+ArtHerkunft[art*Anzahl+h]+" "+basis;
 }
 public static bool Gueltig(int h)=>h>=-1&&h<Anzahl;
 public static string Geschichte(int h,int stil)=>
   h<0||h>=Anzahl||stil<0||stil>=Rolle.Length?"":Wurzel[h]+" "+Rolle[stil]+" "+Gabe[h]+".";
 public static string Begruessung(int h)=>h<0||h>=Anzahl?"":Gruss[h];
 // Kurze Anrede durch NPCs (Vesper am Wegstein); Altstand ohne Herkunft (-1) bekommt keine und bleibt unverändert.
 static readonly string[] Anrede={"Wachfeuer-Hüter","Gezeitenkind","Glockenhirt"};
 // Echte Klassen (Stil 0..2) werden beim Namen genannt; die Freie Hand (3) und unbekannte Stile bleiben ohne Klassenwort.
 static readonly string[] Klassenwort={"Magier","Bogenschütze","Krieger"};
 public static string Klasse(int stil)=>stil>=0&&stil<Klassenwort.Length?Klassenwort[stil]:"";
 public static string Ansprache(int art,int h,int stil=-1)=>h<0||h>=Anzahl?"":(ArtGewaehlt(art)?Arten[art]+" und ":"")+Anrede[h]+(Klasse(stil).Length>0?", "+Klasse(stil):"")+": ";
 // Herkunft von Monster, Handelsweg und Mission je Volk, von Vesper am Wegstein erzählt; Altstand (-1) bekommt nichts.
 static readonly string[] Ueberlieferung={
   "Der Kronenhirsch trägt Glut durch die Krone des Bruchs. Kohle zieht vom Kohlenwald zur Schmiedewacht; der Kohlenmeiler wartet.",
   "Der Kronenhirsch floh vor der Flut ins Bruchland. Der Weg vom Kohlenwald zum roten Kessel führt an den Moosstufen vorbei.",
   "Der Kronenhirsch war Leithirsch der Glockenhirten. Die alten Pfähle halten den Weg Kohlenwald–Schmiedewacht offen."};
 // Ein Satzpaar je Volk; bewusst kurz, damit Vespers Sprechblase (722 Pixel breit, schrumpft über die Breite) lesbar bleibt.
 public static string Herkunftsgeschichte(int h)=>h<0||h>=Anzahl?"":Ueberlieferung[h];
 public static string Beiwert(int h)=>h<0||h>=Anzahl?"":Gabe[h];
 // Kleine, sofort nutzbare Gabe des Volkes; ohne Herkunft ändert sich nichts.
 public static void Anwenden(Wirkung w,int h){
   if(h==0)w.fokus+=12;
   else if(h==1)w.heilung+=.35f;
   else if(h==2)w.tempo*=1.04f;
 }
}
}
