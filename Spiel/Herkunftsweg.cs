using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Aschflut {
// Drei kleine Herkunftsauftraege fuer den Glockenbruch. Sie haengen nur an Herkunft, Kampfstil,
// Ort, Vorrat und echten Aktionen; Koerperform und Alter werden nicht ausgewertet.
// Jeder Auftrag hat einen Beginn am Ort und zwei getrennte Loesungswege mit eigenem Haken.
//
// Eingebunden an den echten Aktionen: Buch.cs Fahrt.Interaktion und Fahrt.Trank, Magie.cs
// Fahrt.Besiegt, Funde.cs Fahrt.Schmiede und Fahrt.Nehme. Der Zustand liegt im Profil (Chronik.herkunftsweg)
// und wird mit dem normalen, geprueften Spielstand gespeichert; es gibt keine zweite Datei.
// Altprofile (volk -1) bleiben dauerhaft leer; nur ein gewaehltes Volk (0..2) bekommt einen Auftrag.
//
// Die Quellstein-Probe des Gezeitenvolks nutzt den vorhandenen Quellstein: Interagiere setzt
// dafuer nur die Spur und gibt false zurueck, damit die normale Auffuellung unveraendert laeuft.
// Die sichtbare Folge ist ein vorhandenes "well"-Signal am Ort plus dauerhafter Zustand/Dialog.
[Serializable]
public sealed class Herkunftszustand {
 public int volk=-1; // eingefrorenes Herkunftsvolk; -1 = Altprofil ohne Herkunft
 public int stufe;   // 0 = unbegonnen, 1 = offen, 2 = erfuellt
 public int weg;     // 0 = offen, 1 = Weg A, 2 = Weg B
 public int spur;    // Bit 1 = Weg A vorbereitet, Bit 2 = Weg B vorbereitet
 public bool lohn;   // Ertrag wurde bereits ausgezahlt
 public bool Begonnen=>stufe==1;
 public bool Erfuellt=>stufe==2&&lohn;
}

public sealed partial class Chronik {
 // Altstaende ohne Feld bekommen beim Laden den leeren Zustand (volk -1).
 public Herkunftszustand herkunftsweg=new Herkunftszustand();
}

public partial class Fahrt {
 // Sicht auf den Profilzustand, damit Speichern und Laden den einen geprueften Stand benutzen.
 public Herkunftszustand herkunftsweg{
  get{return s==null?null:s.herkunftsweg;}
  set{if(s!=null)s.herkunftsweg=value;}
 }
}

public static class Herkunftsweg {
 public const int Anzahl=3;
 // Orte im vorhandenen Glockenbruch (Weg2): Kohlenmeiler, Moosstufen, Die alten Pfaehle.
 static readonly int[] Zone={22,14,16};
 static readonly int[] LohnArt={0,3,4};
 static readonly int[] LohnFarbe={0xf49c42,0x43fceb,0xffcd86};
 static readonly string[] LohnName={"Glutschuppe","Gischtperle","Sichelhorn"};
 static readonly string[] Titel={"Wachglut am Kohlenmeiler","Klares Wasser an den Moosstufen","Herdenzeichen an den alten Pfählen"};
 static readonly string[] Stilwort={"Sternstab","Mondbogen","Schwert","Hand"};
 const float Naehe=4.2f;
 const float QuellNaehe=2.695f;

 // Direkt verfasste, kurze Dialoge; pro Kampfstil eigene Geste, kein Generator.
 static readonly string[][] StartText={
  new[]{
   "Am Kohlenmeiler liegt kalte Asche. Du senkst den Sternstab in den Ruß: 'Aschenvolk, zeig mir die Wachglut.' Der Meiler wartet auf einen Funken.",
   "Am Kohlenmeiler liegt kalte Asche. Du spannst den Mondbogen zur Probe: 'Aschenvolk, zeig mir die Wachglut.' Der Meiler wartet auf einen Funken.",
   "Am Kohlenmeiler liegt kalte Asche. Du stützt Schwert und Schild an den Meilerstein: 'Aschenvolk, zeig mir die Wachglut.' Der Meiler wartet auf einen Funken.",
   "Am Kohlenmeiler liegt kalte Asche. Du öffnest die freie Hand über den Steinen: 'Aschenvolk, zeig mir die Wachglut.' Der Meiler wartet auf einen Funken."},
  new[]{
   "Die Moosstufen führen trübes Wasser. Du lässt den Sternstab über dem Quellgrund kreisen: 'Gezeitenvolk, lies den Lauf.' Der Quell wartet auf klares Wasser.",
   "Die Moosstufen führen trübes Wasser. Du legst einen Pfeil des Mondbogens in die Strömung: 'Gezeitenvolk, lies den Lauf.' Der Quell wartet auf klares Wasser.",
   "Die Moosstufen führen trübes Wasser. Du lässt Schwert und Schild die Strömung teilen: 'Gezeitenvolk, lies den Lauf.' Der Quell wartet auf klares Wasser.",
   "Die Moosstufen führen trübes Wasser. Du tauchst die freie Hand in den Lauf: 'Gezeitenvolk, lies den Lauf.' Der Quell wartet auf klares Wasser."},
  new[]{
   "An den alten Pfählen fehlt das Herdenzeichen. Du schlägst mit dem Sternstab an den Pfahl: 'Glockenhirten, sammelt die Herde.' Der Zug wartet am Gatter.",
   "An den alten Pfählen fehlt das Herdenzeichen. Du spannst die Sehne des Mondbogens um den Pfahl: 'Glockenhirten, sammelt die Herde.' Der Zug wartet am Gatter.",
   "An den alten Pfählen fehlt das Herdenzeichen. Du stützt Schwert und Schild gegen den Pfahl: 'Glockenhirten, sammelt die Herde.' Der Zug wartet am Gatter.",
   "An den alten Pfählen fehlt das Herdenzeichen. Du klopfst mit der freien Hand an den Pfahl: 'Glockenhirten, sammelt die Herde.' Der Zug wartet am Gatter."}
 };

 static readonly string[][] OffenHinweis={
  new[]{
   "Die Asche ist noch kalt. Schlage mit dem Sternstab eine Glut aus einem Glutwesen oder am Funkenamboss und kehre mit ihr zurück.",
   "Die Asche ist noch kalt. Schieße mit dem Mondbogen eine Glut aus einem Glutwesen oder schlage am Funkenamboss einen Funken und kehre zurück.",
   "Die Asche ist noch kalt. Ringe mit Schwert und Schild eine Glut aus einem Glutwesen nieder oder schlage am Funkenamboss einen Funken und kehre zurück.",
   "Die Asche ist noch kalt. Hol mit freier Hand eine Glut aus einem Glutwesen oder am Funkenamboss einen Funken und kehre zurück."},
  new[]{
   "Die Quelle ist noch trüb. Schöpfe mit dem Sternstab am Quellstein oder zeige an den Moosstufen ein gefundenes Stück von Rang zwei oder höher.",
   "Die Quelle ist noch trüb. Schöpfe mit dem Mondbogen am Quellstein oder zeige an den Moosstufen ein gefundenes Stück von Rang zwei oder höher.",
   "Die Quelle ist noch trüb. Schöpfe mit Schwert und Schild am Quellstein oder zeige an den Moosstufen ein gefundenes Stück von Rang zwei oder höher.",
   "Die Quelle ist noch trüb. Schöpfe mit freier Hand am Quellstein oder zeige an den Moosstufen ein gefundenes Stück von Rang zwei oder höher."},
  new[]{
   "Das Gatter ist noch ohne Zeichen. Erlege mit dem Sternstab ein Tier der Herde oder nimm eine Wegzehrung zu dir und kehre zurück.",
   "Das Gatter ist noch ohne Zeichen. Erlege mit dem Mondbogen ein Tier der Herde oder nimm eine Wegzehrung zu dir und kehre zurück.",
   "Das Gatter ist noch ohne Zeichen. Erlege mit Schwert und Schild ein Tier der Herde oder nimm eine Wegzehrung zu dir und kehre zurück.",
   "Das Gatter ist noch ohne Zeichen. Erlege mit freier Hand ein Tier der Herde oder nimm eine Wegzehrung zu dir und kehre zurück."}
 };

 static readonly string[][] WegAText={
  new[]{
   "Du schlägst den Sternstab in die Glut und der Kohlenmeiler fängt Feuer. Die Wachglut des Aschenvolks brennt wieder. +1 Glutschuppe",
   "Du legst die Glut aus dem Kampf in den Meiler; ein Pfeil des Mondbogens weist ihr die Bahn. Die Wachglut brennt wieder. +1 Glutschuppe",
   "Du drückst die Glut mit dem Schildrand in die Asche; Schwert und Schild halten die Flamme. Die Wachglut brennt wieder. +1 Glutschuppe",
   "Du trägst die Glut in der freien Hand in den Meiler. Die Wachglut des Aschenvolks brennt wieder. +1 Glutschuppe"},
  new[]{
   "Du gießt das Wasser vom Quellstein über deinen Sternstab in die Moosstufen. Die Quelle läuft klar. +1 Gischtperle",
   "Du lässt das Wasser vom Quellstein über deinen Mondbogen in die Moosstufen laufen. Die Quelle läuft klar. +1 Gischtperle",
   "Du schöpfst das Wasser vom Quellstein mit Schwert und Schild in die Moosstufen. Die Quelle läuft klar. +1 Gischtperle",
   "Du trägst das Wasser vom Quellstein in der freien Hand zu den Moosstufen. Die Quelle läuft klar. +1 Gischtperle"},
  new[]{
   "Du hängst das Herdenzeichen an den Pfahl und stützt den Sternstab daneben. Die Glockenhirten finden den Weg. +1 Sichelhorn",
   "Du hängst das Herdenzeichen an den Pfahl und legst den Mondbogen daneben. Die Glockenhirten finden den Weg. +1 Sichelhorn",
   "Du hängst das Herdenzeichen an den Pfahl und lehnst Schwert und Schild daneben. Die Glockenhirten finden den Weg. +1 Sichelhorn",
   "Du hängst das Herdenzeichen an den Pfahl und fasst mit freier Hand nach vorn. Die Glockenhirten finden den Weg. +1 Sichelhorn"}
 };

 static readonly string[][] WegBText={
  new[]{
   "Der Funke vom Funkenamboss springt an deinen Sternstab. Der Kohlenmeiler brennt wieder. +1 Glutschuppe",
   "Der Funke vom Funkenamboss folgt deinem Mondbogen in den Meiler. Die Wachglut brennt wieder. +1 Glutschuppe",
   "Der Funke vom Funkenamboss schlägt an Schwert und Schild und springt in den Meiler. Die Wachglut brennt wieder. +1 Glutschuppe",
   "Der Funke vom Funkenamboss läuft über deine freie Hand in den Meiler. Die Wachglut brennt wieder. +1 Glutschuppe"},
  new[]{
   "Du hältst das gefundene Stück an den Sternstab; es trägt ein Flutzeichen. Die Moosstufen laufen klar. +1 Gischtperle",
   "Du hältst das gefundene Stück an die Sehne des Mondbogens; es trägt ein Flutzeichen. Die Moosstufen laufen klar. +1 Gischtperle",
   "Du hältst das gefundene Stück an Schwert und Schild; es trägt ein Flutzeichen. Die Moosstufen laufen klar. +1 Gischtperle",
   "Du hältst das gefundene Stück in der freien Hand; es trägt ein Flutzeichen. Die Moosstufen laufen klar. +1 Gischtperle"},
  new[]{
   "Gestärkt durch die Wegzehrung triffst du mit dem Sternstab den rechten Ton am Pfahl. Die Glockenhirten finden den Weg. +1 Sichelhorn",
   "Gestärkt durch die Wegzehrung lässt du den Mondbogen über den Pfahl klingen. Die Glockenhirten finden den Weg. +1 Sichelhorn",
   "Gestärkt durch die Wegzehrung schlägst du mit Schwert und Schild den Ton an den Pfahl. Die Glockenhirten finden den Weg. +1 Sichelhorn",
   "Gestärkt durch die Wegzehrung klopfst du mit freier Hand den Ton an den Pfahl. Die Glockenhirten finden den Weg. +1 Sichelhorn"}
 };

 static readonly string[][] FertigText={
  new[]{
   "Der Kohlenmeiler brennt. Dein Sternstab deutet auf die Glut, die du dem Aschenvolk zurückgegeben hast.",
   "Der Kohlenmeiler brennt. Dein Mondbogen zeigt auf die Glut, die du dem Aschenvolk zurückgegeben hast.",
   "Der Kohlenmeiler brennt. Schwert und Schild ruhen an der Glut, die du dem Aschenvolk zurückgegeben hast.",
   "Der Kohlenmeiler brennt. Deine freie Hand spürt die Glut, die du dem Aschenvolk zurückgegeben hast."},
  new[]{
   "Die Moosstufen laufen klar. Dein Sternstab zeigt dem Gezeitenvolk den neuen Lauf.",
   "Die Moosstufen laufen klar. Dein Mondbogen zeigt dem Gezeitenvolk den neuen Lauf.",
   "Die Moosstufen laufen klar. Schwert und Schild stehen still am neuen Lauf des Gezeitenvolks.",
   "Die Moosstufen laufen klar. Deine freie Hand spürt den neuen Lauf des Gezeitenvolks."},
  new[]{
   "Die alten Pfähle tragen das Herdenzeichen. Dein Sternstab weist den Glockenhirten den Weg.",
   "Die alten Pfähle tragen das Herdenzeichen. Dein Mondbogen weist den Glockenhirten den Weg.",
   "Die alten Pfähle tragen das Herdenzeichen. Schwert und Schild stehen am Weg der Glockenhirten.",
   "Die alten Pfähle tragen das Herdenzeichen. Deine freie Hand weist den Glockenhirten den Weg."}
 };

 static readonly string[] VorA={
  "Die Glut aus dem Kampf hält. Kehre zum Kohlenmeiler zurück.",
  "Das Wasser vom Quellstein ist geschöpft. Kehre zu den Moosstufen zurück.",
  "Das Herdenzeichen ist gewonnen. Kehre zu den alten Pfählen zurück."};
 static readonly string[] VorB={
  "Der Funke vom Funkenamboss ist bereit. Kehre zum Kohlenmeiler zurück.",
  "Das gefundene Stück trägt ein Flutzeichen. Kehre zu den Moosstufen zurück.",
  "Die Wegzehrung wirkt. Kehre zu den alten Pfählen zurück."};

 static void Leere(Herkunftszustand z){
  z.volk=-1;z.stufe=0;z.weg=0;z.spur=0;z.lohn=false;
 }

 static void Bereinige(int h,Herkunftszustand z){
  if(z==null)return;
  if(h<0||h>=Herkunft.Anzahl){Leere(z);return;}
  if(z.volk!=h){Leere(z);z.volk=h;return;}
  z.spur&=3;
  if(z.stufe<0||z.stufe>2){Leere(z);z.volk=h;return;}
  if(z.stufe==0){z.weg=0;z.spur=0;z.lohn=false;return;}
  if(z.stufe==2){z.lohn=true;if(z.weg<1||z.weg>2)z.weg=0;return;}
  // stufe 1: ein gesetztes Lohnfeld darf weder sperren noch einen zweiten Lohn oeffnen.
  z.lohn=false;
  if(z.weg!=0)z.weg=0;
 }

 // Liefert den normalisierten, kleinen Zustand. Bei Altprofil -1 bleibt er dauerhaft leer.
 public static Herkunftszustand Zustand(Fahrt f){
  if(f==null||f.s==null)return new Herkunftszustand();
  if(f.herkunftsweg==null)f.herkunftsweg=new Herkunftszustand();
  Bereinige(f.s.herkunft,f.herkunftsweg);
  return f.herkunftsweg;
 }

 static int Stil(Fahrt f){
  int s=f.s.stil;
  return s<0?0:s>3?3:s;
 }

 static bool ZoneDa(Fahrt f,int h){
  return h>=0&&h<Zone.Length&&f!=null&&f.g!=null&&f.g.zones!=null&&Zone[h]>=0&&Zone[h]<f.g.zones.Length&&f.g.zones[Zone[h]]!=null;
 }

 static Vector2 Ort(Fahrt f,int h)=>f.g.zones[Zone[h]].P;

 static bool Aktiv(Fahrt f){
  return f!=null&&f.s!=null&&f.k!=null&&f.g!=null&&!f.probe&&f.g.Bruch&&f.p!=null&&f.p.hp>0&&
         f.s.herkunft>=0&&f.s.herkunft<Herkunft.Anzahl&&ZoneDa(f,f.s.herkunft);
 }

 static bool AmEigenenOrt(Fahrt f,int h,int id){
  if(id>=0||!ZoneDa(f,h))return false;
  return Vector2.Distance(f.p.ort,Ort(f,h))<=Naehe;
 }

 static bool Quelle(Fahrt f,int id){
  if(f.g.shrines==null||f.g.shrines.Length<=1)return false;
  int nr=id<0?f.Nah():id;
  if(nr!=1)return false;
  if(f.k.offen!=null&&f.k.offen.Length>1&&f.k.offen[1])return false;
  return Vector2.Distance(f.p.ort,f.g.shrines[1].P)<=QuellNaehe;
 }

 // Kraeuter haben Vorrang, solange E am Ort nichts Auftragswichtiges tut: laufende Ernte (E bricht ab),
 // offener Auftrag ohne Voraussetzung und erledigter Auftrag. Beginn und Abschluss gehen vor.
 static bool KraeuterVorab(Fahrt f,Herkunftszustand z){
  if(f.KraeuterAktiv)return true;
  bool wichtig=z.stufe==0||(z.stufe==1&&(z.spur&3)!=0);
  return !wichtig&&f.KraeuterVorrang();
 }

 static bool KannLohnen(Fahrt f,int h){
  return f.s.vorrat!=null&&h>=0&&h<LohnArt.Length&&LohnArt[h]>=0&&LohnArt[h]<f.s.vorrat.Length;
 }

 static void GibLohn(Fahrt f,int h){
  f.s.vorrat[LohnArt[h]]+=1;
 }

 // Einmalig beim Abschluss: Lohntext plus die Begegnung am Ort, die zu Art und Herkunft passt; ohne gewählte Art nur der Lohntext.
 static string AbschlussText(Fahrt f,int h,int stil,int weg){
  string text=weg==1?WegAText[h][stil]:WegBText[h][stil];
  string begegnung=Herkunft.Begegnung(f.s.art,h);
  return begegnung.Length>0?text+" "+begegnung:text;
 }

 static void Melde(Fahrt f,string text){
  if(f==null||f.k==null||f.p==null||string.IsNullOrEmpty(text))return;
  f.Anstoss("info",f.p.ort,text:text);
  f.letzteMeldung=f.k.zeit;
 }

 // Haken 1: in Fahrt.Interaktion(this,id) als erste Zeile aufrufen.
 public static bool Interagiere(Fahrt f,int id=-1){
  if(!Aktiv(f))return false;
  int h=f.s.herkunft;
  var z=Zustand(f);
  // Gezeitenvolk, Weg A: die echte, normale Quellstein-Auffuellung bleibt erhalten.
  if(h==1&&z.stufe==1&&Quelle(f,id)){
   if((z.spur&1)==0&&f.k.gefahr<=0){
    z.spur|=1;f.geaendert=true;Melde(f,VorA[1]);
   }
   return false;
  }
  if(!AmEigenenOrt(f,h,id))return false;
  if(KraeuterVorab(f,z))return false;
  if(f.k.gefahr>0){Melde(f,"Der Ort wartet, bis der Kampf vorüber ist.");return true;}
  int stil=Stil(f);
  if(z.stufe==0){
   z.volk=h;z.stufe=1;z.weg=0;z.spur=0;z.lohn=false;f.geaendert=true;
   Melde(f,StartText[h][stil]);
   f.Anstoss("well",Ort(f,h),LohnFarbe[h],r:.9f);
   return true;
  }
  if(z.stufe==2){
   Melde(f,FertigText[h][stil]);
   return true;
  }
  bool a=(z.spur&1)!=0;
  bool b=!a&&(z.spur&2)!=0;
  if(!a&&!b){Melde(f,OffenHinweis[h][stil]);return true;}
  if(!KannLohnen(f,h)){Melde(f,"Dein Vorrat ist voll. Schaffe Platz für den Lohn und komm wieder.");return true;}
  z.lohn=true;z.weg=a?1:2;z.stufe=2;
  GibLohn(f,h);f.AuftragEP(true);
  f.geaendert=true;
  Melde(f,AbschlussText(f,h,stil,a?1:2));
  f.Anstoss("well",Ort(f,h),LohnFarbe[h],r:1.35f);
  return true;
 }

 // Haken 2: in Fahrt.Besiegt(Wache m) nach dem tatsaechlichen Tod aufrufen.
 public static void BeiSieg(Fahrt f,Wache m){
  if(!Aktiv(f))return;
  if(m==null||m.hp>0||m.ruf||m.Boss>=0)return;
  int h=f.s.herkunft;
  if(h!=0&&h!=2)return;
  var z=Zustand(f);
  if(z.stufe!=1||z.lohn||(z.spur&1)!=0)return;
  int art=m.k/3;
  if(h==0&&art==0){z.spur|=1;f.geaendert=true;Melde(f,VorA[0]);}
  else if(h==2&&art==2){z.spur|=1;f.geaendert=true;Melde(f,VorA[2]);}
 }

 // Haken 3: in Fahrt.Schmiede(Fund a) nach erfolgreicher Aufwertung aufrufen.
 // Kauf im Sinne der bestehenden Schmiede: kostet Splitter, gibt aber nie allein Auftragslohn.
 public static void BeiSchmiede(Fahrt f,Fund a){
  if(!Aktiv(f)||f.s.herkunft!=0)return;
  if(a==null||a.id<=0||a.up<=0||f.s.Finde(a.id)!=a)return;
  var z=Zustand(f);
  if(z.stufe!=1||z.lohn||(z.spur&2)!=0)return;
  z.spur|=2;f.geaendert=true;Melde(f,VorB[0]);
 }

 // Haken 4: in Fahrt.Trank() nach dem tatsaechlichen Verbrauch eines Flaeschchens aufrufen.
 public static void BeiTrank(Fahrt f){
  if(!Aktiv(f)||f.s.herkunft!=2)return;
  var z=Zustand(f);
  if(z.stufe!=1||z.lohn||(z.spur&2)!=0)return;
  z.spur|=2;f.geaendert=true;Melde(f,VorB[2]);
 }

 // Haken 5: in Fahrt.Nehme(Lose l) nach s.besitz.Add(l.teil) aufrufen.
 public static void BeiFund(Fahrt f,Fund a){
  if(!Aktiv(f)||f.s.herkunft!=1)return;
  if(a==null||a.id<=0||a.rank<2||f.s.Finde(a.id)!=a)return;
  var z=Zustand(f);
  if(z.stufe!=1||z.lohn||(z.spur&2)!=0)return;
  z.spur|=2;f.geaendert=true;Melde(f,VorB[1]);
 }

 static readonly string[] OrtWo={"am Kohlenmeiler","an den Moosstufen","an den alten Pfählen"};
 static readonly string[] BedingungA={
  "besiege ein Glutwild (Funkenmolch, Glutspeier, Kammwache)",
  "schöpfe im Lager am Quellstein, wenn kein Kampf läuft",
  "erlege ein Sichelwild (Sichelbock, Glanzhorn, Gratwächter)"};
 static readonly string[] BedingungB={
  "werte am Funkenamboss ein eigenes Stück auf",
  "nimm ein gefundenes Stück von Rang zwei oder höher auf",
  "trinke ein Fläschchen, wenn dein Leben nicht voll ist"};

 // Echte Beziehung zu Vesper am Wegstein und ihren vorhandenen Auftraegen (Auftrag.cs): gleiche Stoffe, gleiche Preise.
 static readonly string[] Bezug={
  "Vesper am Wegstein schmiedet 3 Glutschuppen zum Köhlerglut-Armreif.",
  "Gischtperlen belohnen auch die geschiente Schwinge, von der Vesper weiß.",
  "Vesper am Wegstein richtet gegen 2 Sichelhorn den Klöppel des stummen Tors."};

 public static Vector2? Zielort(Fahrt f)=>ZoneDa(f,f.s.herkunft)?(Vector2?)Ort(f,f.s.herkunft):null;
 public static string Lohn(int h)=>h>=0&&h<LohnName.Length?LohnName[h]:"";

 // Menue-Zeile fuer das Auftragsbuch: Ort, Voraussetzung und Abschluss; null ohne Herkunft (Altprofil) oder ausserhalb des Bruchs.
 // Echte Klassen (Magie, Bogen, Krieger) stehen im Kopf; die Freie Hand bekommt kein Klassenwort.
 public static string Hinweis(Fahrt f){
  if(f==null||f.s==null||f.g==null||!f.g.Bruch||f.probe)return null;
  int h=f.s.herkunft;
  if(h<0||h>=Anzahl)return null;
  var z=Zustand(f);
  string klasse=Herkunft.Klasse(f.s.stil);
  string kopf=Herkunft.Namen[h]+(klasse.Length>0?" · "+klasse:"")+" · "+Titel[h]+": ";
  if(z.stufe==0)return kopf+"Geh "+OrtWo[h]+" hin und drücke "+Fahrt.TasteAnsprechen+", um den Auftrag zu beginnen.";
  if(z.stufe==2)return kopf+"Erledigt ("+(z.weg==2?"zweiter":"erster")+" Weg), 1 "+LohnName[h]+" erhalten. "+Bezug[h];
  if((z.spur&1)!=0)return kopf+VorA[h]+" Drücke dort "+Fahrt.TasteAnsprechen+".";
  if((z.spur&2)!=0)return kopf+VorB[h]+" Drücke dort "+Fahrt.TasteAnsprechen+".";
  return kopf+"Weg 1: "+BedingungA[h]+". Weg 2: "+BedingungB[h]+". Danach "+OrtWo[h]+" "+Fahrt.TasteAnsprechen+" drücken.";
 }

 // Anzeige "E" am Ort, solange der Auftrag noch nicht erfuellt ist und kein anderes Leuchten naeher liegt.
 public static bool AktionText(Fahrt f,out string text){
  text=null;
  if(!Aktiv(f)||f.k.gefahr>0||f.Nah()>=0)return false;
  int h=f.s.herkunft;
  if(!AmEigenenOrt(f,h,-1))return false;
  var z=Zustand(f);
  if(z.stufe>=2||KraeuterVorab(f,z))return false;
  text=(z.stufe==0?"Ansprechen":"Prüfen")+"   ·   "+Titel[h];
  return true;
 }

 static void Muss(bool ok,string was){
  if(!ok)throw new InvalidDataException("Herkunftsweg: "+was);
 }

 static Fahrt Frisch(int volk,int stil,int seed,int hero){
  var f=new Fahrt(hero,0,2,seed);
  f.s.herkunft=volk;f.s.stil=stil;f.Werte(true);
  f.herkunftsweg=new Herkunftszustand();f.ausgabe.Clear();
  return f;
 }

 static void Hin(Fahrt f,int zone){
  f.p.ort=f.g.zones[zone].P;f.k.gefahr=0;f.k.heimkehr=0;
  f.p.hp=f.fx.hp;f.p.trankzeit=0;f.ausgabe.Clear();
 }

 // Echtes, bereits gefallenes Tier der Art aus den Spawnstellen des Bruchs (nicht elite, kein Boss).
 static Wache Tier(Fahrt f,int art,bool ruf=false){
  foreach(var st in f.g.spawn)if(st.k<9&&st.k/3==art&&!st.elite){
   var m=f.Stelle(st.k,st.P,st.zone,ruf:ruf);m.hp=0;return m;
  }
  Muss(false,"Zieltier der Art "+art);
  return null;
 }

 static int[] Beutel(Fahrt f)=>(int[])f.s.vorrat.Clone();

 static bool Gleich(int[] a,int[] b){
  if(a==null||b==null||a.Length!=b.Length)return false;
  for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
  return true;
 }

 static void Unveraendert(Fahrt f,int[] vorrat,int saat,int folge,int anz,int splitter,string was){
  Muss(Gleich(vorrat,f.s.vorrat)&&f.s.seed==saat&&f.s.folge==folge&&f.s.besitz.Count==anz&&f.s.splitter==splitter,was);
 }

 static void PruefeReihe(string[] r,string was){
  Muss(r!=null&&r.Length==4,"Vier Stile: "+was);
  var gesehen=new HashSet<string>();
  foreach(string s in r){
   Muss(!string.IsNullOrEmpty(s)&&s.Length>=20&&s.Length<=240,"Textlaenge: "+was);
   Muss(gesehen.Add(s),"Text doppelt: "+was);
  }
 }

 static void PruefeTexte(){
  for(int v=0;v<3;v++){
   PruefeReihe(StartText[v],"Start "+v);
   PruefeReihe(OffenHinweis[v],"Hinweis "+v);
   PruefeReihe(WegAText[v],"Weg A "+v);
   PruefeReihe(WegBText[v],"Weg B "+v);
   PruefeReihe(FertigText[v],"Fertig "+v);
   for(int s=0;s<4;s++){
    Muss(StartText[v][s].Contains(Stilwort[s]),"Stilgeste "+v+"/"+s);
    Muss(WegAText[v][s].Contains(LohnName[v])&&WegBText[v][s].Contains(LohnName[v]),"Lohn im Text "+v+"/"+s);
   }
   Muss(WegAText[v][0]!=WegBText[v][0],"Wege unterscheidbar "+v);
  }
 }

 static void PruefeWeg(int volk,int weg,int stil){
  var f=Frisch(volk,stil,730100+volk*100+weg*10+stil,volk);
  int zone=Zone[volk],lohn=LohnArt[volk];
  var z=Zustand(f);
  int[] vb=Beutel(f);int saat=f.s.seed,folge=f.s.folge,anz=f.s.besitz.Count,sp=f.s.splitter;
  // Ferne darf weder starten noch Werte anfassen.
  Hin(f,0);
  Muss(!Interagiere(f,-1),"Auftrag darf nicht aus der Ferne starten");
  Muss(z.stufe==0&&z.volk==volk&&z.spur==0&&!z.lohn,"Ferndialog veraendert Zustand");
  Unveraendert(f,vb,saat,folge,anz,sp,"Ferndialog veraendert Werte");
  // Start am eigenen Ort, ohne Kosten.
  Hin(f,zone);
  Muss(Interagiere(f,-1),"Start am "+Titel[volk]);
  Muss(z.stufe==1&&z.volk==volk&&z.weg==0&&z.spur==0&&!z.lohn,"Startzustand");
  Muss(f.ausgabe.Exists(a=>a.art=="info"&&a.text==StartText[volk][stil]),"Startdialog");
  Unveraendert(f,vb,saat,folge,anz,sp,"Start kostet nichts");
  // Ohne echte Bedingung nur Hinweis, keine Wirkung.
  f.ausgabe.Clear();
  bool krautVorn=f.KraeuterVorrang();
  Muss(Interagiere(f,-1)==!krautVorn,"Hinweis bei fehlender Bedingung");
  Muss(z.stufe==1&&z.spur==0&&!z.lohn,"Hinweis veraendert Zustand");
  Muss(krautVorn||f.ausgabe.Exists(a=>a.art=="info"&&a.text==OffenHinweis[volk][stil]),"Hinweistext");
  Unveraendert(f,vb,saat,folge,anz,sp,"Hinweis veraendert Werte");
  // Vorbereitung des gewaehlten Weges ueber vorhandene Aktionen und Haken.
  if(weg==1){
   if(volk==0||volk==2){
    int art=volk==0?0:2,fremd=volk==0?2:0;
    f.Besiegt(Tier(f,fremd));Muss(z.spur==0,"Falsche Tierart zaehlt nicht");
    f.Besiegt(Tier(f,art,true));Muss(z.spur==0,"Rufgegner zaehlt nicht");
    var boss=f.Stelle(9,f.g.zones[zone].P,zone);boss.hp=0;
    BeiSieg(f,boss);Muss(z.spur==0,"Boss zaehlt nicht");
    var lebend=Tier(f,art);lebend.hp=12;
    BeiSieg(f,lebend);Muss(z.spur==0,"Lebender Gegner zaehlt nicht");
    f.geaendert=false;f.ausgabe.Clear();
    var ziel=Tier(f,art);
    f.Besiegt(ziel);
    Muss((z.spur&1)!=0&&(z.spur&2)==0,"Echter Sieg setzt Voraussetzung");
    Muss(f.ausgabe.Exists(a=>a.art=="info"&&a.text==VorA[volk]),"Voraussetzung wird gemeldet");
    // Genau einmal: weitere echte Siege aendern Zustand und Meldung nicht.
    f.ausgabe.Clear();
    f.Besiegt(Tier(f,art));
    Muss(z.spur==1&&!f.ausgabe.Exists(a=>a.art=="info"&&a.text==VorA[volk]),"Zweiter Sieg meldet nichts neu");
   }else if(volk==1){
    Hin(f,zone);
    Muss(!Interagiere(f,1)&&z.spur==0,"Quellstein aus der Ferne zaehlt nicht");
    f.p.ort=f.g.shrines[1].P;f.k.gefahr=0;f.p.traenke=0;f.ausgabe.Clear();
    Muss(f.Interaktion()&&f.p.traenke==3&&(z.spur&1)!=0&&(z.spur&2)==0,"Echte Quellprobe fuellt und zaehlt");
    Muss(f.ausgabe.Exists(a=>a.art=="info"&&a.text==VorA[1]),"Quellprobe wird gemeldet");
    f.ausgabe.Clear();f.p.traenke=0;
    Muss(f.Interaktion()&&f.p.traenke==3&&z.spur==1&&!f.ausgabe.Exists(a=>a.art=="info"&&a.text==VorA[1]),"Zweite Quellprobe meldet nichts neu");
   }
  }else{
   if(volk==0){
    f.p.ort=f.g.altar.P;f.k.gefahr=0;
    var a=f.Wuerfle();f.s.besitz.Add(a);f.s.splitter=40;
    int preis=a.Preis,spvor=f.s.splitter;
    Muss(f.Schmiede(a)&&a.up==1&&f.s.splitter==spvor-preis,"Echter Ambosskauf");
    Muss((z.spur&2)!=0&&(z.spur&1)==0,"Echter Kauf setzt Ambossfunke");
    f.ausgabe.Clear();
    var b=f.Wuerfle();f.s.besitz.Add(b);f.s.splitter=40;
    Muss(f.Schmiede(b)&&z.spur==2&&!f.ausgabe.Exists(x=>x.art=="info"&&x.text==VorB[0]),"Zweiter Kauf meldet nichts neu");
   }else if(volk==1){
    var schlecht=f.Fall(f.p.ort,slot:-1,rank:1);
    Muss(f.Nehme(schlecht)&&z.spur==0,"Rang 1 ist kein Flutzeichen");
    var gut=f.Fall(f.p.ort,slot:-1,rank:2);
    Muss(f.Nehme(gut)&&(z.spur&2)!=0&&(z.spur&1)==0,"Echter Fund setzt Fundzeichen");
    f.ausgabe.Clear();
    var noch=f.Fall(f.p.ort,slot:-1,rank:3);
    Muss(f.Nehme(noch)&&z.spur==2&&!f.ausgabe.Exists(x=>x.art=="info"&&x.text==VorB[1]),"Zweiter Fund meldet nichts neu");
   }else{
    f.p.hp=f.fx.hp*.5f;f.p.trankzeit=0;f.p.traenke=2;
    int truhe=f.p.traenke;
    Muss(f.Trank()&&f.p.traenke==truhe-1&&(z.spur&2)!=0&&(z.spur&1)==0,"Echter Trank setzt Wegzehrung");
    f.p.hp=f.fx.hp*.5f;f.p.trankzeit=0;f.ausgabe.Clear();
    Muss(f.Trank()&&z.spur==2&&!f.ausgabe.Exists(x=>x.art=="info"&&x.text==VorB[2]),"Zweiter Trank meldet nichts neu");
   }
  }
  // Abschluss ist nur am Ort und genau einmal moeglich.
  f.p.ort=f.g.altar.P;f.k.gefahr=0;f.ausgabe.Clear();
  Muss(!Interagiere(f,-1),"Abschluss aus der Ferne verboten");
  Muss(z.stufe==1&&z.weg==0&&!z.lohn,"Ferne schliesst nicht ab");
  Hin(f,zone);
  // Gewählte Art: der Abschluss hängt die Ortsbegegnung an; jede Art/Herkunft-Paarung hat einen eigenen Text.
  f.s.art=(volk+weg+stil)%Herkunft.ArtAnzahl;
  Muss(Herkunft.Begegnung(f.s.art,volk).Length>20&&Herkunft.Begegnung(-1,volk).Length==0,"Ortsbegegnung "+volk+"/"+f.s.art);
  int[] vorLohn=Beutel(f);int saatVor=f.s.seed,folgeVor=f.s.folge,anzVor=f.s.besitz.Count,spVor=f.s.splitter;
  f.ausgabe.Clear();
  Muss(Interagiere(f,-1),"Abschluss Weg "+weg);
  Muss(z.stufe==2&&z.weg==weg&&z.lohn,"Abschlusszustand Weg "+weg);
  Muss(f.s.vorrat[lohn]==vorLohn[lohn]+1,"Lohn "+LohnName[volk]+" genau einmal");
  for(int i=0;i<6;i++)if(i!=lohn)Muss(f.s.vorrat[i]==vorLohn[i],"Nebenlohn Vorrat "+i);
  Muss(f.s.seed==saatVor&&f.s.folge==folgeVor&&f.s.besitz.Count==anzVor&&f.s.splitter==spVor,"Lohn ohne Nebenwirkung");
  string erwartet=(weg==1?WegAText[volk][stil]:WegBText[volk][stil])+" "+Herkunft.Begegnung(f.s.art,volk);
  Muss(f.ausgabe.Exists(a=>a.art=="info"&&a.text==erwartet),"Abschlusstext Weg "+weg);
  Muss(f.ausgabe.Exists(a=>a.art=="well"&&(a.p-Ort(f,volk)).sqrMagnitude<.0001f&&a.c==LohnFarbe[volk]),"Sichtbare Folge am Ort");
  // Missbrauchssichere Wiederholung: kein zweiter Lohn, keine Zustandsaenderung.
  f.geaendert=false;f.ausgabe.Clear();
  int[] nachLohn=Beutel(f);int saatNach=f.s.seed,folgeNach=f.s.folge,anzNach=f.s.besitz.Count,spNach=f.s.splitter;
  for(int i=0;i<4;i++){
   f.ausgabe.Clear();
   bool kraut=f.KraeuterVorrang();
   Muss(Interagiere(f,-1)==!kraut,"Wiederholung "+i);
   Muss(z.stufe==2&&z.weg==weg&&z.lohn,"Wiederholung veraendert Zustand");
   Muss(!f.geaendert,"Wiederholung markiert Aenderung");
   Muss(Gleich(nachLohn,f.s.vorrat)&&f.s.seed==saatNach&&f.s.folge==folgeNach&&f.s.besitz.Count==anzNach&&f.s.splitter==spNach,"Wiederholung zahlt nicht");
   Muss(kraut||f.ausgabe.Exists(a=>a.art=="info"&&a.text==FertigText[volk][stil]),"Fertigungsdialog");
  }
  BeiSieg(f,new Wache{k=0,hp=0});
  BeiTrank(f);
  BeiFund(f,new Fund{id=1,rank=4});
  BeiSchmiede(f,new Fund{id=1,up=1});
  Muss(z.stufe==2&&z.weg==weg&&z.lohn&&Gleich(nachLohn,f.s.vorrat),"Haken nach Abschluss wirkungslos");
 }

 static void PruefeAltprofil(){
  var f=Frisch(-1,2,731000,0);
  var z=Zustand(f);
  Muss(z.volk==-1&&z.stufe==0&&z.weg==0&&z.spur==0&&!z.lohn,"Altprofil Zustand");
  int[] vb=Beutel(f);int saat=f.s.seed,folge=f.s.folge,anz=f.s.besitz.Count,sp=f.s.splitter;
  for(int v=0;v<3;v++){
   Hin(f,Zone[v]);
   Muss(!Interagiere(f,-1),"Altprofil darf nicht starten");
  }
  Hin(f,0);
  Muss(!Interagiere(f,1),"Altprofil Quellstein");
  BeiSieg(f,new Wache{k=0,hp=0});
  BeiSieg(f,new Wache{k=6,hp=0});
  BeiSchmiede(f,new Fund{id=1,up=1,rank=2});
  BeiTrank(f);
  BeiFund(f,new Fund{id=1,rank=4});
  Muss(z.volk==-1&&z.stufe==0&&z.weg==0&&z.spur==0&&!z.lohn,"Altprofil unveraendert");
  Unveraendert(f,vb,saat,folge,anz,sp,"Altprofil keine Werte");
  var g=Geladen(f);
  Muss(Gleich(vb,g.s.vorrat)&&Zustand(g).volk==-1&&Zustand(g).stufe==0&&!Zustand(g).lohn,"Altprofil Laden ohne Wirkung");
 }

 // Derselbe Weg wie beim echten Speichern und Laden: die ganze Chronik als JSON.
 static Fahrt Geladen(Fahrt f){
  var g=new Fahrt(f.s.hero,f.s.modus,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));
  g.ausgabe.Clear();return g;
 }

 static void PruefeSichern(){
  var f=Frisch(0,1,732000,0);
  Hin(f,Zone[0]);
  Muss(Interagiere(f,-1),"Start vor Sichern");
  f.p.ort=f.g.altar.P;f.k.gefahr=0;
  var a=f.Wuerfle();f.s.besitz.Add(a);f.s.splitter=40;
  Muss(f.Schmiede(a),"Kauf vor Sichern");
  Muss(Zustand(f).stufe==1&&Zustand(f).spur==2,"Vorbereitet vor Sichern");
  int[] vorG=Beutel(f);int anzG=f.s.besitz.Count;
  var g=Geladen(f);
  var gz=Zustand(g);
  Muss(gz.stufe==1&&gz.weg==0&&gz.spur==2&&!gz.lohn&&gz.volk==0,"Offener Zustand geladen");
  Muss(Gleich(vorG,g.s.vorrat)&&g.s.besitz.Count==anzG,"Laden zahlt keinen Lohn");
  Hin(g,Zone[0]);
  int[] vorAbschluss=Beutel(g);
  Muss(Interagiere(g,-1),"Abschluss nach Laden");
  Muss(gz.stufe==2&&gz.weg==2&&gz.lohn&&g.s.vorrat[0]==vorAbschluss[0]+1,"Lohn nach Laden genau einmal");
  int[] vorF=Beutel(g);
  var h=Geladen(g);
  var hz=Zustand(h);
  Muss(hz.stufe==2&&hz.weg==2&&hz.lohn&&hz.volk==0,"Fertiger Zustand geladen");
  Muss(Gleich(vorF,h.s.vorrat)&&Gleich(vorF,g.s.vorrat),"Laden zahlt nicht doppelt");
  Hin(h,Zone[0]);h.geaendert=false;h.ausgabe.Clear();
  int[] vorH2=Beutel(h);
  bool krautH=h.KraeuterVorrang();
  Muss(Interagiere(h,-1)==!krautH,"Fertigdialog nach Laden");
  Muss(!h.geaendert&&Gleich(vorH2,h.s.vorrat)&&Zustand(h).stufe==2,"Fertig nach Laden wiederholbar ohne Lohn");
  Muss(krautH||h.ausgabe.Exists(x=>x.art=="info"&&x.text==FertigText[0][1]),"Fertigdialog Text nach Laden");
  // Ein alter Stand ohne das Feld beginnt leer und bekommt nichts nachgezahlt.
  var alt=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(g.s));alt.herkunftsweg=null;
  var a2=new Fahrt(alt.hero,alt.modus,2,stand:alt);
  Muss(Zustand(a2).stufe==0&&!Zustand(a2).lohn&&Gleich(vorF,a2.s.vorrat),"Alter Stand ohne Feld");
  // Widerspruechliche Zustände: kein nachtraeglicher Lohn, Normalisierung.
  var f3=Frisch(0,2,732002,0);
  f3.herkunftsweg=new Herkunftszustand{volk=0,stufe=2,weg=1,spur=1,lohn=false};
  Hin(f3,Zone[0]);int[] v3=Beutel(f3);
  bool krautF3=f3.KraeuterVorrang();
  Muss(Interagiere(f3,-1)==!krautF3,"Widerspruch fertig");
  Muss(Zustand(f3).stufe==2&&Zustand(f3).lohn&&Gleich(v3,f3.s.vorrat),"Fertig ohne Lohnfeld zahlt nicht");
  var f4=Frisch(0,2,732003,0);
  f4.herkunftsweg=new Herkunftszustand{volk=0,stufe=1,weg=1,spur=1,lohn=true};
  Hin(f4,Zone[0]);int[] v4=Beutel(f4);
  Muss(Interagiere(f4,-1),"Widerspruch offen");
  Muss(Zustand(f4).stufe==2&&Zustand(f4).lohn&&f4.s.vorrat[0]==v4[0]+1,"Offen mit Lohnfeld zahlt einmal");
  var f5=Frisch(1,0,732004,0);
  f5.herkunftsweg=new Herkunftszustand{volk=0,stufe=2,weg=1,spur=1,lohn=true};
  Hin(f5,Zone[1]);
  Muss(Interagiere(f5,-1)&&Zustand(f5).stufe==1&&Zustand(f5).volk==1&&!Zustand(f5).lohn,"Fremder alter Zustand wird verworfen");
 }

 static void PruefeKauf(){
  // Kauf vor dem Auftrag: echter Schmiedekauf mit Splitterpreis, aber keine Auftragswirkung.
  var f=Frisch(0,1,733000,0);
  f.p.ort=f.g.altar.P;f.k.gefahr=0;
  var a=f.Wuerfle();f.s.besitz.Add(a);f.s.splitter=40;
  int preis=a.Preis;int[] vb=Beutel(f);int saat=f.s.seed,folge=f.s.folge,sp=f.s.splitter;
  var z=Zustand(f);
  Muss(f.Schmiede(a)&&a.up==1&&f.s.splitter==sp-preis,"Kauf vor Auftrag");
  Muss(z.stufe==0&&z.spur==0&&!z.lohn&&f.s.vorrat[0]==vb[0]&&f.s.seed==saat&&f.s.folge==folge,"Kauf vor Auftrag ohne Auftragswirkung");
  // Kauf im offenen Auftrag: setzt nur Weg B, Lohn kommt am Ort genau einmal.
  Hin(f,Zone[0]);
  Muss(Interagiere(f,-1),"Start");
  f.p.ort=f.g.altar.P;f.k.gefahr=0;
  var b=f.Wuerfle();f.s.besitz.Add(b);f.s.splitter=40;
  int preisB=b.Preis,spB=f.s.splitter;
  Muss(f.Schmiede(b)&&b.up==1&&f.s.splitter==spB-preisB,"Kauf nach Start");
  Muss(z.stufe==1&&z.spur==2&&!z.lohn,"Kauf setzt nur Weg B");
  Hin(f,Zone[0]);
  int[] vorLohn=Beutel(f);
  Muss(Interagiere(f,-1)&&z.stufe==2&&z.weg==2&&z.lohn&&f.s.vorrat[0]==vorLohn[0]+1,"Kaufweg zahlt einmal");
  // Weiterer Kauf nach Abschluss wird bezahlt, aendert aber Auftrag und Lohn nicht.
  f.p.ort=f.g.altar.P;f.k.gefahr=0;
  var c=f.Wuerfle();f.s.besitz.Add(c);f.s.splitter=40;
  int preisC=c.Preis,spC=f.s.splitter;
  int[] nachLohn=Beutel(f);int saatN=f.s.seed,folgeN=f.s.folge,anzN=f.s.besitz.Count;
  Muss(f.Schmiede(c)&&c.up==1&&f.s.splitter==spC-preisC,"Kauf nach Abschluss");
  int spNachKauf=f.s.splitter;
  Muss(Gleich(nachLohn,f.s.vorrat)&&z.stufe==2&&z.weg==2&&z.lohn&&f.s.seed==saatN&&f.s.folge==folgeN&&f.s.besitz.Count==anzN&&f.s.splitter==spNachKauf,"Kauf nach Abschluss ohne Auftragslohn");
  // Rohes Teil, fremdes Teil oder nur Splitter sind kein Kauf und zaehlen nicht.
  var d=Frisch(0,1,733001,0);
  Hin(d,Zone[0]);
  Muss(Interagiere(d,-1),"Start ohne Kauf");
  var dz=Zustand(d);int[] dv=Beutel(d);
  d.s.splitter=999;
  var roh=d.Wuerfle();d.s.besitz.Add(roh);
  BeiSchmiede(d,roh);
  BeiSchmiede(d,new Fund{id=999999,up=1,rank=2,slot=0,name="Fremd"});
  Muss(dz.spur==0&&dz.stufe==1&&!dz.lohn&&Gleich(dv,d.s.vorrat),"Rohteil, Fremdteil oder Splitter allein zaehlt nicht");
 }

 // Reproduzierbare, reine Speicherpruefung ohne Dateischreiben und ohne Zufallsgenerator.
 public static void Pruefen(){
  Muss(Herkunft.Anzahl==Anzahl&&Herkunft.Gueltig(-1)&&Herkunft.Gueltig(0)&&Herkunft.Gueltig(2)&&!Herkunft.Gueltig(3),"Herkunftstabelle");
  Muss(Titel.Length==3&&Zone.Length==3&&LohnArt.Length==3&&LohnName.Length==3&&LohnFarbe.Length==3,"Auftragstabellen");
  PruefeTexte();
  for(int v=0;v<3;v++)for(int w=1;w<=2;w++)PruefeWeg(v,w,(v*2+w-1)%4);
  PruefeAltprofil();
  PruefeSichern();
  PruefeKauf();
  Debug.Log("[Aschflut] Herkunftsweg OK");
 }
}
}
