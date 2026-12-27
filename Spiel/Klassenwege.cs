using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Klassen und ihre Wege (K1). Alles, was eine Klasse von einer anderen unterscheidet, steht in dieser Tabelle:
// Rolle, Künste und Zahlen je Weg. Eine weitere Klasse oder ein weiterer Weg ist eine neue Zeile, kein Umbau.
// Die Nummer eines Weges (Stelle in "Wege" + 1) steht im Spielstand und darf sich nie ändern; "Reihe" sortiert nur die Anzeige.
public sealed class Klassenweg {
 public readonly string Name,Text;public readonly Rolle Rolle;public readonly int Reihe;
 public float Grund=1,Schutz=1,Frostkraft=1,Frostdauer=1,Ruf=1; // Faktoren auf Grundangriff, Schutzkunst, Frostkreis, Sternenfall
 public float Huellenheilung,Banner,Spur;                       // Heilung der Schutzhülle, Stärke des Banners, Verwundbarkeit durch eigene Treffer
 public bool Falle,Vorstoss,Fernblick;
 public Rollenkunst[] Kuenste;                                  // eigene Künste statt derer der Rolle
 public Klassenweg(int reihe,string name,Rolle rolle,string text){Reihe=reihe;Name=name;Rolle=rolle;Text=text;}
}
public sealed class Klassenart {
 public readonly string Kennung;public readonly Rolle Grundrolle;public readonly Klassenweg[] Wege;
 public int Nr{get;internal set;}                                // fester Platz in Klassentafel, steht über die Kennung in Spielständen
 public int Stil;                                               // Grundform 0 Stab, 1 Bogen, 2 Nahkampf, 3 freie Hand: Takt, Reichweite, vorläufige Waffendarstellung
 public float Grundtakt;                                        // Sekunden zwischen Grundangriffen; 0: Takt der Grundform
 public int Farbe,Serie;                                        // Farbe der Künste; Rüstungsserie der Jagdschmiede (0 Glut, 1 Nebel, 2 Hirsch)
 public string Name="",Wort="",Kraftname="",Baumname="";         // Name im Menü, Anrede, Klassenkraft, Talentbaum
 public string Waffe,Haupt,Zusatz;                              // null: Namen der Grundform aus Fahrt.Stile, Haupt, Zusatz
 public string[] Lerntext,Kunstnamen,Kunsttexte;                // sieben Lernschritte, Künste 2 bis 5
 public Talentpfade.Knoten[][] Baeume;public string[] Baumnamen; // ein Talentbaum je Weg (1 bis 3), alle gleich aufgebaut wie Baum; null: ein Baum für alle Wege
 public Klassenausbilder Ausbilder;                              // steht am Feuer der Zuflucht
 public Talentpfade.Knoten[] Baum;public Klassenwerk Werk=Klassenwerk.Ohne;
 public Klassenart(string kennung,Rolle grundrolle,params Klassenweg[] wege){Kennung=kennung;Grundrolle=grundrolle;Wege=wege;}
 public bool Fertig=>Wege.Length>0;                             // freigehaltene Plätze haben noch keine Wege und sind nirgends wählbar
}
public static partial class Klassentafel {
 public const float BannerWeite=12;
 // Ohne Klasse oder ohne gewählten Weg gelten überall die neutralen Werte.
 public static readonly Klassenweg Ohne=new Klassenweg(0,"",Rolle.Magie,"");
 // Feste Plätze: 0 Magie, 1 Bogen, 2 Krieger, 3 Glockenhüter, 4 Wildhüter, 5 Flutrufer, 6 Schattenklinge, 7 Spielmann.
 // Jede neue Klasse füllt ihren Platz aus der eigenen Datei: "public static partial class Klassentafel {static partial void Wildhueter(ref Klassenart a){a=...;}}".
 // Fehlt die Datei, bleibt der Platz leer. Kennung und Platz ändern sich nie.
 static partial void Glockenhueter(ref Klassenart a);
 static partial void Wildhueter(ref Klassenart a);
 static partial void Flutrufer(ref Klassenart a);
 static partial void Schattenklinge(ref Klassenart a);
 static partial void Spielmann(ref Klassenart a);
 static readonly Klassenart[] Grundklassen={
  new Klassenart("magie",Rolle.Magie,
   new Klassenweg(2,"Licht",Rolle.Heiler,"Die Schutzhülle heilt dich um 16 % deines Lebens. Der Frostkreis trifft 15 % schwächer."){Huellenheilung=.16f,Frostkraft=.85f},
   new Klassenweg(1,"Frost",Rolle.Magie,"Der Frostkreis hält Gegner doppelt so lange auf. Der Sternenfall trifft 10 % schwächer."){Frostdauer=2,Ruf=.9f},
   new Klassenweg(0,"Glut",Rolle.Magie,"Der Sternenfall trifft 20 % härter. Die Schutzhülle hält 20 % weniger aus."){Ruf=1.2f,Schutz=.8f}){Wort="Magier",Serie=1},
  new Klassenart("bogen",Rolle.Fern,
   new Klassenweg(0,"Präzision",Rolle.Fern,"Pfeile treffen ab 7 m Entfernung 20 % härter, unter 3 m 10 % schwächer."){Fernblick=true},
   new Klassenweg(1,"Fallen",Rolle.Fern,"Statt Fächerpfeilen legst du eine Dornfalle, die einen Gegner festhält. Höchstens drei Fallen."){Falle=true},
   new Klassenweg(2,"Späher",Rolle.Stuetze,"Wen du triffst, der erleidet 4 s lang 5 % mehr Schaden. Grundangriffe treffen 12 % schwächer."){Grund=.88f,Spur=.05f,Kuenste=new[]{
    new Rollenkunst("Zielmarke","Der Gegner erleidet 8 s lang 9 % mehr Schaden und trifft selbst 10 % schwächer.",12,13,18){Bloesse=.09f,Schwaeche=.1f,Dauer=8},
    new Rollenkunst("Rückenwind","Du und Gefährten im Umkreis von 18 m treffen 8 s lang 8 % härter.",18,20,18){Macht=.08f,Dauer=8},
    new Rollenkunst("Rauchschleier","Dich oder den gewählten Gefährten trifft 4 s lang ein Drittel weniger Schaden.",14,15,18,true){Beistand=.33f,Dauer=4}}}){Wort="Bogenschütze",Serie=2},
  new Klassenart("krieger",Rolle.Nah,
   new Klassenweg(0,"Schildwacht",Rolle.Tank,"Schutz hält 30 % mehr aus. Grundangriffe treffen 10 % schwächer."){Schutz=1.3f,Grund=.9f},
   new Klassenweg(1,"Vorstoß",Rolle.Nah,"Ausweichen stößt alle Gegner auf dem Weg. Schutz hält 20 % weniger aus."){Schutz=.8f,Vorstoss=true},
   new Klassenweg(2,"Bannerträger",Rolle.Stuetze,"Du und Gefährten im Umkreis von 12 m treffen 5 % härter. Eigene Grundangriffe treffen 12 % schwächer."){Grund=.88f,Banner=.05f}){Wort="Krieger",Serie=0}};
 public static readonly Klassenart[] Alle=Bauen();
 static Klassenart[] Bauen(){
  var alle=new Klassenart[8];Klassenart a;
  for(int i=0;i<3;i++){
   a=alle[i]=Grundklassen[i];a.Stil=i;a.Farbe=Fahrt.Tons[i];a.Name=Talentpfade.Klassen[i];a.Baumname=Talentpfade.Baumnamen[i];a.Baum=Talentpfade.Grundbaum(i);a.Ausbilder=Dorfdienste.Grundlehrer[i];a.Kraftname=Klassenlehre.Kraftname[i];
   a.Lerntext=Zeile(Klassenlehre.Text,i);a.Kunstnamen=Zeile(Fahrt.KlassenKunstNamen,i);a.Kunsttexte=Zeile(Fahrt.KlassenKunstTexte,i);
  }
  a=new Klassenart("glockenhueter",Rolle.Nah){Stil=2};Glockenhueter(ref a);alle[3]=a;
  a=new Klassenart("wildhueter",Rolle.Nah){Stil=2};Wildhueter(ref a);alle[4]=a;
  a=new Klassenart("flutrufer",Rolle.Magie){Stil=0};Flutrufer(ref a);alle[5]=a;
  a=new Klassenart("schattenklinge",Rolle.Nah){Stil=2};Schattenklinge(ref a);alle[6]=a;
  a=new Klassenart("spielmann",Rolle.Nah){Stil=2};Spielmann(ref a);alle[7]=a;
  for(int i=0;i<alle.Length;i++)alle[i].Nr=i;
  return alle;
 }
 static string[] Zeile(string[,] t,int i){var z=new string[t.GetLength(1)];for(int j=0;j<z.Length;j++)z[j]=t[i,j];return z;}
 // Alle Angaben, ohne die eine Klasse im Spiel eine Lücke hätte. null = stimmig.
 public static string Luecke(){
  string[] kennungen={"magie","bogen","krieger","glockenhueter","wildhueter","flutrufer","schattenklinge","spielmann"};
  for(int i=0;i<Alle.Length;i++){
   var a=Alle[i];if(a.Kennung!=kennungen[i])return "Kennung auf Platz "+i+" ist "+a.Kennung;if(!a.Fertig)continue;
   if(a.Wege.Length!=3||a.Stil<0||a.Stil>3||a.Grundtakt<0||a.Grundtakt>0&&a.Grundtakt<.25f||a.Serie<0||a.Serie>2||a.Farbe==0||a.Name==""||a.Wort==""||a.Kraftname==""||a.Baumname==""||a.Baum==null||a.Werk==null)return "Grundangaben für "+a.Kennung;
   if(a.Lerntext?.Length!=Klassenlehre.Schritte||a.Kunstnamen?.Length!=4||a.Kunsttexte?.Length!=4)return "Texte für "+a.Kennung;
   if(a.Baeume!=null){if(a.Baeume.Length!=3||a.Baumnamen?.Length!=3)return "Talentbäume je Weg für "+a.Kennung;foreach(var b in a.Baeume)if(!Talentpfade.GleicherAufbau(a.Baum,b))return "Aufbau der Talentbäume für "+a.Kennung;}
   if(a.Ausbilder!=null&&(string.IsNullOrEmpty(a.Ausbilder.Name)||a.Ausbilder.Schritt?.Length!=Klassenlehre.Schritte||!(a.Ausbilder.Danach?.Length>0)||!(a.Ausbilder.Fremde?.Length>0)))return "Ausbilder für "+a.Kennung;
   int reihen=0;foreach(var w in a.Wege){reihen|=1<<w.Reihe;if(w.Kuenste!=null&&w.Kuenste.Length<3)return "Rollenkünste für "+a.Kennung+" "+w.Name;}if(reihen!=7)return "Reihenfolge der Wege für "+a.Kennung;
  }
  return null;
 }
 public static int Anzahl=>Alle.Length;
 public static Klassenweg Weg(int klasse,int nr)=>klasse>=0&&klasse<Alle.Length&&nr>=1&&nr<=Alle[klasse].Wege.Length?Alle[klasse].Wege[nr-1]:null;
 public static int Wege(int klasse)=>klasse>=0&&klasse<Alle.Length?Alle[klasse].Wege.Length:0;
 public static string Name(int klasse,int nr)=>Weg(klasse,nr)?.Name??"";
 // Nummer des Weges, der in der Anzeige an Stelle "reihe" steht.
 public static int AnStelle(int klasse,int reihe){for(int i=1;i<=Wege(klasse);i++)if(Alle[klasse].Wege[i-1].Reihe==reihe)return i;return reihe+1;}
}
// Unterstützung: stärkt die Gruppe und schwächt Gegner. Alle Wirkungen laufen ab und stehen nicht im Spielstand;
// gleiche Wirkungen stapeln sich nicht, die stärkere gilt.
[Serializable] public struct Staerkung {public float macht,machtzeit,beistand,beistandzeit;
 public void Tick(float dt){machtzeit=Max(0,machtzeit-dt);beistandzeit=Max(0,beistandzeit-dt);if(machtzeit<=0)macht=0;if(beistandzeit<=0)beistand=0;}
 public void Staerke(Rollenkunst q){macht=Max(macht,q.Macht);machtzeit=Max(machtzeit,q.Dauer);}
 public void Decke(Rollenkunst q){beistand=Max(beistand,q.Beistand);beistandzeit=Max(beistandzeit,q.Dauer);}}
public partial class Fahrt {
 public Klassenart Klasse{get{int i=AktiveKampfklasse;return i<0?null:Klassentafel.Alle[i];}}
 public Klassenwerk Werk=>Klasse?.Werk??Klassenwerk.Ohne;
 float Grundtakt=>Klasse!=null&&Klasse.Grundtakt>0?Klasse.Grundtakt:dauer[s.stil];
 // Name der geführten Waffe und Anrede der Klasse; ohne eigene Angabe gilt die Grundform.
 public string Waffenname=>Klasse?.Waffe??Stile[s.stil];
 public Klassenweg Lehrweg=>Klassentafel.Weg(AktiveKampfklasse,Spielweise)??Klassentafel.Ohne;
 ref Staerkung Staerkevon(int wer){if(wer==0)return ref p.staerkung;return ref Mitglied(wer).staerkung;}
 public bool Gestaerkt(int wer)=>wer==0?p.staerkung.machtzeit>0:Mitglied(wer)?.staerkung.machtzeit>0;
 public bool Beschirmt(int wer)=>wer==0?p.staerkung.beistandzeit>0:Mitglied(wer)?.staerkung.beistandzeit>0;
 // Faktor auf jeden Schaden, den ein Gruppenplatz einem Gegner zufügt.
 float MachtFaktor(int wer,Wache m){
  float f=1+Staerkevon(wer).macht,banner=0;var hier=Ortvon(wer);
  if(p.hp>0&&Lehrweg.Banner>0&&Vector2.Distance(p.ort,hier)<=Klassentafel.BannerWeite)banner=Lehrweg.Banner;
  if(GruppeDa)foreach(var c in s.gruppe)if(c.hp>0&&c.Weg.Banner>banner&&Vector2.Distance(c.ort,hier)<=Klassentafel.BannerWeite)banner=c.Weg.Banner;
  f*=1+banner;
  if(m.bloesszeit>0)f*=1+m.bloesse;if(m.faehrtezeit>0)f*=1+m.faehrte;
  return f;
 }
 // Faktor auf Schaden, den ein Gruppenplatz erleidet.
 float LeidensFaktor(int wer,Wache m)=>(m!=null&&m.schwachzeit>0?1-m.schwaeche:1)*(1-Staerkevon(wer).beistand);
 void SpurLegen(Wache m,Klassenweg w){if(w.Spur<=0||m.hp<=0)return;m.faehrte=Max(m.faehrte,w.Spur);m.faehrtezeit=4;}
 void Entbloessen(Wache m,Rollenkunst q,int wer){
  m.bloesse=Max(m.bloesse,q.Bloesse);m.bloesszeit=q.Dauer;m.schwaeche=Max(m.schwaeche,q.Schwaeche);m.schwachzeit=q.Dauer;m.alarm=Max(m.alarm,5.8f);
  HassDazu(m,wer,fx.kraft*.5f);Anstoss("bloesse",m.ort,Rollenlehre.Farbe[(int)Rolle.Stuetze],m.id,r:m.r+.6f,ziel:Ortvon(wer));
 }
 // Nur für die Rollenkampfprobe: ein einzelner Treffer von und an einem Gefährten.
 public void ProbeTreffer(int wer,Wache m)=>GefaehrtenTreffer(Mitglied(wer),m,1,0);
 public void ProbeLeiden(int wer,float kraft,Wache m)=>LeidenAn(wer,kraft,m,"arc");
 int Anspornen(Rollenkunst q,int wer){
  int n=0;var hier=Ortvon(wer);for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Vector2.Distance(Ortvon(i),hier)<=q.Weite){Staerkevon(i).Staerke(q);n++;}
  Anstoss("ansporn",hier,Rollenlehre.Farbe[(int)Rolle.Stuetze],r:Min(8,q.Weite));HeilHassDazu(wer,fx.hp*.05f*n);return n;
 }
 void Beistehen(Rollenkunst q,int wer,int von){
  Staerkevon(wer).Decke(q);if(q.Fokus2>0){if(wer==0)p.fokus=Min(fx.fokus,p.fokus+q.Fokus2);else{var c=Mitglied(wer);c.fokus=Min(100,c.fokus+q.Fokus2);}}
  Anstoss("beistand",Ortvon(wer),Rollenlehre.Farbe[(int)Rolle.Stuetze],wer,r:1.2f,ziel:Ortvon(von));HeilHassDazu(von,fx.hp*.08f);
 }
 void SchwaecheTick(Wache m,float dt){
  if(m.bloesszeit>0&&(m.bloesszeit-=dt)<=0)m.bloesse=0;if(m.schwachzeit>0&&(m.schwachzeit-=dt)<=0)m.schwaeche=0;if(m.faehrtezeit>0&&(m.faehrtezeit-=dt)<=0)m.faehrte=0;
 }
 // Gefährte in der Rolle Unterstützung. true, wenn er in diesem Schritt etwas gewirkt hat.
 bool StuetzKuenste(Gefaehrte c,Wache ziel){
  Rollenkunst K(int i)=>c.Weg.Kuenste!=null?c.Weg.Kuenste[i]:Rollenlehre.Kunst[(int)Rolle.Stuetze,i];
  if(c.cd[2]<=0&&c.fokus>=K(2).Fokus)for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.5f&&!Beschirmt(i)&&Vector2.Distance(Ortvon(i),c.ort)<K(2).Weite&&Sicht(c.ort,Ortvon(i))){
   c.fokus-=K(2).Fokus;c.cd[2]=K(2).Pause;c.schlagzeit=.6f;Beistehen(K(2),i,c.platz);return true;}
  if(ziel==null)return false;
  if(c.cd[1]<=0&&c.fokus>=K(1).Fokus&&c.bereit>3){c.fokus-=K(1).Fokus;c.cd[1]=K(1).Pause;c.schlagzeit=.6f;Anspornen(K(1),c.platz);return true;}
  if(c.cd[0]<=0&&c.fokus>=K(0).Fokus&&TankVorn(c,ziel)&&Vector2.Distance(ziel.ort,c.ort)<K(0).Weite+ziel.r&&Sicht(c.ort,ziel.ort)){c.fokus-=K(0).Fokus;c.cd[0]=K(0).Pause;c.schlagzeit=.6f;Entbloessen(ziel,K(0),c.platz);return true;}
  return false;
 }
}
}
