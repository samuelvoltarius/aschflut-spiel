using System;
using System.Collections.Generic;
namespace Aschflut {
// Ein Mensch als Daten: gemeinsame Regler für Spielfiguren und Dorfleute auf einem Grundkörper je Geschlecht.
// Nur Aussehen. Noch nicht im Spiel angeschlossen: gespeichert wird weiter Eigenfigur (Fassung 3), Aus() übersetzt sie.
// Beschreibung und Absprachen: Doku/Wo-ist-was/menschbild.md. Reihenfolge ist Teil des Spielstands, Neues nur hinten anhängen.
[Serializable]public sealed class Menschbild {
 public const int Fassung=4;
 // Feld: Atelier/Formfeld.cs verschiebt beim Zeichnen nach dem Ort, Kleidung, Haar und Schmuck gehen mit. Form: eigene Form im Netz.
 public enum Weg {Feld,Form,Laenge,Haut,Teil,Haltung,Ton}
 public enum Wahl {Geschlecht,Volk,Vorlage,Haut,Haar,Auge,Frisur,Schnitt,Bart,Narbe,Tracht,Stimme,Zeichen,Zeichenton,Merkmal,Ohr,Stirn,Metall,Haltung,ArmLinks,ArmRechts,LeereHand}
 // Die ersten 40 Werte sind die Regler aus Figurform.F, Nummer für Nummer.
 public enum Wert {
  Statur,Muskeln,Kopf,Halslaenge,Halsdicke,Schultern,Brustkorb,Rumpf,Taille,Huefte,Armlaenge,Beinlaenge,Haende,Fuesse,Armumfang,Beinumfang,
  Stirnhoehe,Stirnbreite,Wangenknochen,Wangen,Kiefer,Kinnlaenge,Kinnbreite,Ohren,Augengroesse,Augentiefe,Augenabstand,Augenneigung,Lider,Brauen,
  Nasenruecken,Nasenbreite,Nasenlaenge,Nasenspitze,Nasenfluegel,Mundbreite,Lippenform,Lippen,Mundwinkel,Ohrspitzen,
  Groesse,Sprossen,Stimmlage,Jahre,Fuelle,Miene,BraueInnen,BraueMitte,BraueAussen,BraueSchief,Ruecken,Kopfvor,Stand,Standbein,Schritt,Kopfneigung,Schulterfall}
 public struct WahlArt {public string name;public Weg weg;public string[] werte;}
 public struct WertArt {public string name,einheit,voll;public float von,bis,ruhe;public Weg weg;}
 public const int Wahlen=22,Werte=57,Neutral=3;
 public const float GlattBis=28,AltAb=72; // Jahre: bis dahin glatte Haut, ab dort volles Alter (wie Dorfperson.Alter)
 public static readonly string[] VorlagenFrau={"Seraphine","Lyra","Aurelia","Grundkörper"},VorlagenMann={"Falk","Jorin","Bram","Grundkörper"};

 static WahlArt A(string n,Weg w,params string[] v)=>new WahlArt{name=n,weg=w,werte=v};
 public static readonly WahlArt[] WahlListe={
  A("Geschlecht",Weg.Teil,"Frau","Mann"),A("Volk",Weg.Feld,Figurform.VolkNamen),A("Vorlage",Weg.Form,"Kopf 1","Kopf 2","Kopf 3","Grundkörper"),
  A("Hautton",Weg.Haut,Eigenfigur.HautNamen),A("Haarfarbe",Weg.Haut,Eigenfigur.HaarNamen),A("Augenfarbe",Weg.Haut,Eigenfigur.AugenNamen),
  A("Frisur",Weg.Teil,Eigenfigur.FrisurNamen),A("Haarschnitt",Weg.Teil,"Volles Haar","Geheimratsecken","Haarkranz","Kahl"),A("Bart",Weg.Teil,Eigenfigur.BartNamen),
  A("Narbe",Weg.Haut,Eigenfigur.NarbenNamen),A("Tracht",Weg.Teil,Eigenfigur.TrachtNamen),A("Stimme",Weg.Ton,"Stimme 1","Stimme 2","Stimme 3"),
  A("Gesichtszeichen",Weg.Haut,Merkmale.ZeichenNamen),A("Farbe des Zeichens",Weg.Haut,Merkmale.ZeichentonNamen),A("Merkmal des Volkes",Weg.Haut,"Keines","Merkmal 1","Merkmal 2","Merkmal 3"),
  A("Ohrschmuck",Weg.Teil,Merkmale.OhrNamen),A("Stirnschmuck",Weg.Teil,Merkmale.StirnNamen),A("Metall",Weg.Teil,Merkmale.MetallNamen),A("Haltung",Weg.Haltung,Merkmale.HaltungNamen),
  A("Linker Arm in Ruhe",Weg.Haltung,"Hängt","Gürtel","Hüfte","Rücken","Bauch"),A("Rechter Arm in Ruhe",Weg.Haltung,"Hängt","Gürtel","Hüfte","Rücken","Bauch"),A("Leere Hand",Weg.Haltung,"Nein","Ja")};

 static WertArt F(string voll)=>new WertArt{einheit="Anteil",voll=voll,von=-1,bis=1,weg=Weg.Feld};
 static WertArt L(string voll)=>new WertArt{einheit="Anteil",voll=voll,von=-1,bis=1,weg=Weg.Laenge};
 static WertArt W(string n,string e,float von,float bis,float ruhe,Weg w,string voll)=>new WertArt{name=n,einheit=e,von=von,bis=bis,ruhe=ruhe,weg=w,voll=voll};
 public static readonly WertArt[] WertListe=Benannt(
  F("Brust 8,5 %, Taille 12,5 %, Hüfte 9,5 %, Glieder 9 %, Hals 7 %, Schulter 2,5 %, Hände 2 %"),F("Brust 5 %, Schulter 4 %, Oberarm 10 %, Schenkel 6,5 %, Hals 7 %, Taille -2,5 %"),
  L("Kopf 6 %"),L("Hals 16 % Länge, Zwerg nach unten 5,6 %"),F("Hals 12 % Umfang"),F("Schulterbreite 7,5 %"),F("Brust 7,5 %"),L("Rumpf 5,5 %"),F("Taille 9,5 %"),F("Hüfte 8 %"),
  L("Arm 5,5 %"),L("Bein 6,5 %"),L("Hände 9 %"),L("Füße 8,5 %"),F("Oberarm 12 %, Unterarm 9,6 %"),F("Schenkel 10 %, Wade 8 %"),
  F("Stirn 6 mm hoch"),F("Schläfe 4 mm nach außen je Seite"),F("Wangenknochen 3,6 mm außen, 1,2 mm hoch, 2,2 mm vor"),F("Wange 4 mm außen, 2,4 mm vor"),F("Kieferwinkel 6 mm nach außen je Seite"),
  F("Kinn 6 mm nach unten, 1,2 mm vor"),F("Kinn 17 % breiter"),F("Ohr 17 % größer"),F("Auge 13 % größer"),F("Auge 2,3 mm zurück"),F("Auge 2,3 mm nach außen je Seite"),F("Auge 0,13 rad gedreht, außen hoch"),
  F("Oberlid 1,7 mm hoch"),F("Braue 3,2 mm hoch"),F("Nasenrücken 3,2 mm vor"),F("Nase 22 % breiter"),F("Nase 3,6 mm nach unten, 1,6 mm vor"),F("Nasenspitze 2,4 mm hoch, 1,3 mm vor"),F("Nasenflügel 2,2 mm nach außen je Seite"),
  F("Mund 17 % breiter"),F("Oberlippenbogen 1,5 mm hoch, 0,5 mm vor"),F("Lippen 24 % höher, 1,7 mm vor"),F("Mundwinkel 2,4 mm hoch"),F("nur Elf: Ohrspitze 22 bis 52 mm"),
  W("Körpergröße","Anteil",-1,1,0,Weg.Laenge,"ganze Figur 4,5 %"),W("Sommersprossen","Anteil",0,1,0,Weg.Haut,"volle Dichte"),W("Stimmlage","Anteil",-1,1,0,Weg.Ton,"12 % höher"),
  W("Alter","Jahre",20,80,28,Weg.Form,"bis 28 glatt, ab 72 volle Falten, Flecken und matte Haut"),W("Leibesfülle","Anteil",-1,1,0,Weg.Feld,"Taille 17 %, Hüfte 9 %, Brust 8 %, Oberarm 8 %, Schenkel 7 %, Hals 6 %"),
  W("Ruhegesicht","Anteil",-1,1,0,Weg.Form,"Mundwinkel in Ruhe gehoben, unter 0 gesenkt"),W("Braue innen","mm",-4,4,0,Weg.Form,"innen gehoben"),W("Braue Mitte","mm",-4,4,0,Weg.Form,"Mitte gehoben"),
  W("Braue außen","mm",-4,4,0,Weg.Form,"außen gehoben"),W("Braue ungleich","mm",-3,3,0,Weg.Form,"links höher als rechts"),
  W("Rücken","Grad",-5,25,0,Weg.Haltung,"vorgebeugt"),W("Kopf vor","cm",0,8,0,Weg.Haltung,"vor den Schultern"),W("Fußabstand","Faktor",.5f,1.4f,1,Weg.Haltung,"mal Grundfigur"),
  W("Standbein","Anteil",-1,1,0,Weg.Haltung,"Gewicht rechts, unter 0 links; Becken schiebt und kippt mit"),W("Schritt","Anteil",-1,1,0,Weg.Haltung,"rechter Fuß vor dem linken, unter 0 dahinter"),
  W("Kopfneigung","Grad",-10,10,0,Weg.Haltung,"zur rechten Schulter, unter 0 zur linken"),W("Hängende Schultern","Anteil",-1,1,0,Weg.Haltung,"hängend, unter 0 hochgezogen"));
 static WertArt[] Benannt(params WertArt[] a){for(int i=0;i<Figurform.Anzahl;i++)a[i].name=Figurform.Namen[i];return a;}
 // Namen der Formen im Netz, nur für Weg.Form. Beide Richtungen sind eigene Formen, volle Auslenkung = 100.
 public static string Form(Wert w,bool mehr)=>WertListe[(int)w].weg!=Weg.Form?null:w==Wert.Jahre?"Alter":"R_"+w+(mehr?"_mehr":"_weniger");
 public static string VorlagenForm(bool mann,int v)=>v>=Neutral?null:"V_"+(mann?VorlagenMann:VorlagenFrau)[v];

 public int fassung=Fassung;public string name;
 public int[] wahl=new int[Wahlen];public float[] wert=Ruhewerte();
 public static float[] Ruhewerte(){var a=new float[Werte];for(int i=0;i<Werte;i++)a[i]=WertListe[i].ruhe;return a;}
 // Kürzere Listen aus älteren Ständen: was fehlt, steht in Ruhe.
 public int this[Wahl w]{get=>wahl!=null&&(int)w<wahl.Length?wahl[(int)w]:0;set{if(wahl==null||wahl.Length<Wahlen)Array.Resize(ref wahl,Wahlen);wahl[(int)w]=value;}}
 public float this[Wert w]{get=>wert!=null&&(int)w<wert.Length?wert[(int)w]:WertListe[(int)w].ruhe;
  set{if(wert==null||wert.Length<Werte){var a=Ruhewerte();if(wert!=null)Array.Copy(wert,a,wert.Length);wert=a;}var g=WertListe[(int)w];wert[(int)w]=value<g.von?g.von:value>g.bis?g.bis:value;}}
 public bool Mann=>this[Wahl.Geschlecht]==1;
 public string VorlagenName=>(Mann?VorlagenMann:VorlagenFrau)[this[Wahl.Vorlage]];
 // 0 glatt bis 1 alt, dieselbe Rechnung wie bei den Dorfleuten.
 public float Alter{get{float a=(this[Wert.Jahre]-GlattBis)/(AltAb-GlattBis);return a<0?0:a>1?1:a;}}
 // Bart 0 = wie die Vorlage: Zwerge tragen ihn lang, Jorin keinen, die anderen kurz (FalkBild.Gestalten).
 public int BartSichtbar=>!Mann?0:this[Wahl.Bart]!=0?this[Wahl.Bart]:this[Wahl.Volk]==1?3:this[Wahl.Vorlage]==1?1:2;
 public Menschbild Kopie(){var k=(Menschbild)MemberwiseClone();k.wahl=(int[])wahl?.Clone();k.wert=(float[])wert?.Clone();return k;}
 public bool Gleich(Menschbild b){
  if(b==null||(name??"")!=(b.name??""))return false;
  for(int i=0;i<Wahlen;i++)if(this[(Wahl)i]!=b[(Wahl)i])return false;
  for(int i=0;i<Werte;i++)if(Math.Abs(this[(Wert)i]-b[(Wert)i])>=.0005f)return false;return true;
 }
 public string Fehler(){
  if(fassung!=Fassung)return "Fassung "+fassung;
  if(wahl!=null&&wahl.Length>Wahlen||wert!=null&&wert.Length>Werte)return "Zu viele Angaben";
  for(int i=0;i<Wahlen;i++){int w=this[(Wahl)i];if(w<0||w>=WahlListe[i].werte.Length)return WahlListe[i].name;}
  for(int i=0;i<Werte;i++){float w=this[(Wert)i];if(!(w>=WertListe[i].von&&w<=WertListe[i].bis))return WertListe[i].name;}
  return string.IsNullOrEmpty(name)?null:Eigenfigur.NameFehler(name,false);
 }

 // ---- Alte Spielstände ----
 // hero und figurenId stehen neben der Gestalt im Spielstand. hero trägt bei Frauen auch Talentpfad und Starttruhe und bleibt dort stehen.
 static readonly (Wahl w,Func<Eigenfigur,int> lies,Action<Eigenfigur,int> setze)[] paare={
  (Wahl.Volk,g=>g.volk,(g,i)=>g.volk=i),(Wahl.Haut,g=>g.haut,(g,i)=>g.haut=i),(Wahl.Haar,g=>g.haar,(g,i)=>g.haar=i),(Wahl.Auge,g=>g.auge,(g,i)=>g.auge=i),
  (Wahl.Frisur,g=>g.frisur,(g,i)=>g.frisur=i),(Wahl.Bart,g=>g.bart,(g,i)=>g.bart=i),(Wahl.Narbe,g=>g.narbe,(g,i)=>g.narbe=i),(Wahl.Tracht,g=>g.tracht,(g,i)=>g.tracht=i),
  (Wahl.Stimme,g=>g.stimme,(g,i)=>g.stimme=i),(Wahl.Zeichen,g=>g.zeichen,(g,i)=>g.zeichen=i),(Wahl.Zeichenton,g=>g.zeichenton,(g,i)=>g.zeichenton=i),
  (Wahl.Merkmal,g=>g.merkmal,(g,i)=>g.merkmal=i),(Wahl.Ohr,g=>g.ohr,(g,i)=>g.ohr=i),(Wahl.Stirn,g=>g.stirn,(g,i)=>g.stirn=i),(Wahl.Metall,g=>g.metall,(g,i)=>g.metall=i),(Wahl.Haltung,g=>g.haltung,(g,i)=>g.haltung=i)};
 public static Menschbild Aus(Eigenfigur g,int hero,string figurenId){
  int p=string.IsNullOrEmpty(figurenId)?-1:Reisegesicht.Profil(figurenId);
  if(!string.IsNullOrEmpty(figurenId)&&p<0)throw new ArgumentException("Unbekannte Figur "+figurenId);
  if(p<0&&(hero<0||hero>2))throw new ArgumentException("Unbekannte Vorlage "+hero);
  var b=new Menschbild();b[Wahl.Geschlecht]=p>=3?1:0;b[Wahl.Vorlage]=p>=3?p-3:hero;
  if(g==null||g.Leer)return b;
  string f=g.Fehler();if(f!=null)throw new ArgumentException("Gestalt "+f);
  b.name=g.name;foreach(var (w,lies,_) in paare)b[w]=lies(g);
  for(int i=0;i<Figurform.Anzahl;i++)b[(Wert)i]=g.Wert(i);
  b[Wert.Groesse]=g.groesse;b[Wert.Sprossen]=g.sprossen;b[Wert.Stimmlage]=g.stimmlage;return b;
 }
 // Was Fassung 3 nicht ausdrücken kann. Leer heißt: AlsEigenfigur verliert nichts.
 public List<string> NurNeu(){
  var a=new List<string>();if(this[Wahl.Vorlage]>=Neutral)a.Add(WahlListe[(int)Wahl.Vorlage].name);foreach(var w in new[]{Wahl.Schnitt,Wahl.ArmLinks,Wahl.ArmRechts,Wahl.LeereHand})if(this[w]!=0)a.Add(WahlListe[(int)w].name);
  for(int i=(int)Wert.Jahre;i<Werte;i++)if(Math.Abs(this[(Wert)i]-WertListe[i].ruhe)>=.0005f)a.Add(WertListe[i].name);return a;
 }
 public Eigenfigur AlsEigenfigur(out string figurenId){
  figurenId=Mann?Reisegesicht.Id(3+Math.Min(2,this[Wahl.Vorlage])):null;
  var g=new Eigenfigur{version=3,name=name,groesse=this[Wert.Groesse],sprossen=this[Wert.Sprossen],stimmlage=this[Wert.Stimmlage]};
  foreach(var (w,_,setze) in paare)setze(g,this[w]);
  for(int i=0;i<Figurform.Anzahl;i++)if(this[(Wert)i]!=0)g.Setze(i,this[(Wert)i]);return g;
 }
}
}
