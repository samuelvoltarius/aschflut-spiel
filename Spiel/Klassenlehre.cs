using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ausbildung je Klasse (Z61): Lernweg in sieben Schritten, Klassenkraft, Spielweisen (Klassenwege.cs), Talente auf Probe
// und gespeicherte Belegungen. Ohne gewähltes Klassenprofil (alte Spielstände) bleibt alles wie bisher.
[Serializable] public sealed class KlassenStand {
 public string klasse;
 public int schritt,fortschritt,weise; // weise: 0 keine, sonst Nummer des Weges in Klassentafel
 public bool gelehrt;                  // Einweisung für den laufenden Schritt erhalten
}
[Serializable] public sealed class Belegung {
 public string name,rolle;
 public int stil;
 public int[] aktiv=new int[6],weisen=new int[Klassentafel.Anzahl];
 public List<TalentKonto> konten=new List<TalentKonto>();
}
[Serializable] public sealed class Klassenfalle {public Vector2 ort;public float rest,scharf;}
public sealed partial class Chronik {
 public List<KlassenStand> klassenlehre;
 public int[] waffenuebung=new int[4];
 public List<Belegung> belegungen;
 // Gesicherte Talente, solange die Talentseite "auf Probe" läuft; leer = kein Probelauf.
 public List<TalentKonto> talentVersuch;
}
public sealed partial class Kapitel {public List<Klassenfalle> fallen=new List<Klassenfalle>();}
public static class Klassenlehre {
 public const int Schritte=7,Kraftvoll=5,MaxBelegungen=4,MaxFallen=3;
 public static readonly string[] Titel={"Grundangriff","Ausweichen","Unterbrechen","Abwehr","Klassenkraft","Klassenauftrag","Spezialisierung"},
   Quelle={"Übung","Übung","Übung","Übung","Lehrer und Übung","Lehrer und Auftrag","Lehrer und Talentwahl"};
 public static readonly int[] Ziel={12,3,2,3,3,1,1};
 public static readonly string[] Kraftname={"Glut","Ruhe","Wucht"};
 public static readonly string[,] Text={
  {"Triff Gegner mit dem Sternstab.","Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.","Unterbrich einen Angriff mit Frostkreis oder einem kräftigen Zauber.","Fange Schaden mit der Schutzhülle ab.","Stabtreffer sammeln Glut. Fünf Glut verstärken den nächsten Zauber.","Besiege einen Elite-Gegner oder Boss.","Wähle deine Spielweise und vergib einen Talentpunkt."},
  {"Triff Gegner mit dem Mondbogen.","Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.","Unterbrich einen Angriff mit dem Durchschuss.","Fange Schaden mit dem Windschutz ab.","Fernschüsse sammeln Ruhe. Fünf Ruhe stärken die nächste Kunst.","Besiege einen Elite-Gegner oder Boss.","Wähle deine Spielweise und vergib einen Talentpunkt."},
  {"Triff Gegner mit dem Schwert.","Weiche einem angesagten Angriff aus, solange du in der Warnfläche stehst.","Unterbrich einen Angriff mit Brecherhieb oder drittem Schwertschlag.","Fange Schaden mit dem Schild ab.","Hiebe und Blocks sammeln Wucht. Fünf Wucht verstärken die nächste Kunst.","Besiege einen Elite-Gegner oder Boss.","Wähle deine Spielweise und vergib einen Talentpunkt."}};
 public static int Uebungsrang(int treffer)=>treffer>=600?3:treffer>=200?2:treffer>=50?1:0;
 public static readonly int[] RangGrenze={50,200,600};
}
public partial class Fahrt {
 [NonSerialized] int letzteKunst=-1;float gewalt=1;
 public KlassenStand Lehre(int klasse){
  if(klasse<0||klasse>=Klassentafel.Anzahl||!Klassentafel.Alle[klasse].Fertig)return null;
  if(s.klassenlehre==null)s.klassenlehre=new List<KlassenStand>();
  string id=Klassentafel.Alle[klasse].Kennung;
  foreach(var e in s.klassenlehre)if(e!=null&&e.klasse==id)return e;
  var neu=new KlassenStand{klasse=id};s.klassenlehre.Add(neu);return neu;
 }
 public KlassenStand AktiveLehre=>Lehre(AktiveKampfklasse);
 public int Spielweise{get{var l=AktiveLehre;return l==null||l.schritt<Klassenlehre.Schritte-1?0:l.weise;}}
 public bool KlassenkraftFrei{get{var l=AktiveLehre;return l!=null&&(l.schritt>4||l.schritt==4&&l.gelehrt);}}
 public bool AmLehrplatz=>Daheim&&!probe&&k.gefahr<=0&&p.hp>0;

 // Schritte 5 bis 7 beginnen mit einer Einweisung am Feuer; die übrigen sind reine Übung.
 public bool LehrerNoetig{get{var l=AktiveLehre;return l!=null&&l.schritt>=4&&l.schritt<Klassenlehre.Schritte&&!l.gelehrt;}}
 public bool Einweisen(){
  if(!LehrerNoetig||!AmLehrplatz)return false;
  AktiveLehre.gelehrt=true;geaendert=true;return Sage(Klasse.Lerntext[AktiveLehre.schritt])||true;
 }
 void Lerne(int schritt,int menge=1){
  var l=AktiveLehre;if(l==null||probe||l.schritt!=schritt||schritt>=4&&!l.gelehrt)return;
  l.fortschritt+=menge;geaendert=true;
  if(l.fortschritt<Klassenlehre.Ziel[schritt])return;
  l.schritt++;l.fortschritt=0;l.gelehrt=false;
  Sage(Klassenlehre.Titel[schritt]+" gelernt."+(l.schritt<Klassenlehre.Schritte?" Als Nächstes: "+Klassenlehre.Titel[l.schritt]+".":" Deine Ausbildung ist abgeschlossen."));
  Erfahrung(Stufentempo.Lehrschritt);
 }
 public bool WeiseWaehlen(int nr){
  var l=AktiveLehre;if(l==null||Klassentafel.Weg(AktiveKampfklasse,nr)==null||!AmLehrplatz||l.schritt<Klassenlehre.Schritte-1||LehrerNoetig||p.kunst>=0)return false;
  if(l.weise!=nr){l.weise=nr;AlteWirkungenEntfernen();Werte();}
  geaendert=true;LehrePruefen();return true;
 }
 // Abschluss der Spezialisierung: Spielweise gewählt und mindestens ein Rang im eigenen Baum (nicht nur auf Probe).
 void LehrePruefen(){
  var l=AktiveLehre;if(l==null||l.schritt!=6||!l.gelehrt||l.weise==0||VersuchAktiv)return;
  foreach(int r in s.AktiveTalentRaenge)if(r>0){Lerne(6);return;}
 }

 // Ereignisse aus dem echten Kampf.
 void LehreTreffer(Wache m){
  if(letzteKunst!=0)return;
  s.UebungBereinigen();if(s.waffenuebung[Uebungsplatz]<9999)s.waffenuebung[Uebungsplatz]++;
  if(AktiveKampfklasse<0)return;
  Lerne(0);Klassenkraft(AktiveKampfklasse==1&&Vector2.Distance(p.ort,m.ort)<6?.5f:1);
 }
 // Übung zählt je Waffe: 0 bis 3 wie bisher, jede weitere Klasse hat ihre eigene.
 public int Uebungsplatz=>AktiveKampfklasse>=3?AktiveKampfklasse+1:s.stil;
 public int Uebung=>s.waffenuebung!=null&&Uebungsplatz<s.waffenuebung.Length?s.waffenuebung[Uebungsplatz]:0;
 void LehreAusweichen(){foreach(var z in k.zeichen)if(z.Trifft(p.ort,.2f)){Lerne(1);return;}}
 void LehreBlock(float menge){HaltbarkeitWaffe("abwehr");Werk.Block(this,menge);Lerne(3);if(AktiveKampfklasse==2)Klassenkraft(1);}
 void LehreSieg(Wache m){if(m.elite||m.Boss>=0)Lerne(5);}
 void Klassenkraft(float menge){if(KlassenkraftFrei&&!Werk.EigeneKraft)p.klassenkraft=Min(Klassenlehre.Kraftvoll,p.klassenkraft+menge);}
 // Volle Klassenkraft verstärkt genau eine Kunst (2, 3 oder 5) und ist danach leer.
 void KraftNutzen(int kunst){
  letzteKunst=kunst;gewalt=1;if(Werk.EigeneKraft)return;
  if(kunst!=2&&kunst!=3&&kunst!=5||!KlassenkraftFrei||p.klassenkraft<Klassenlehre.Kraftvoll)return;
  p.klassenkraft=0;gewalt=1.25f;Anstoss("guard",p.ort,Farbe(kunst),r:1.6f);Lerne(4);
 }
 float LehrFaktor(Wache m,float faktor){
  if(letzteKunst==0)faktor*=1+.02f*Klassenlehre.Uebungsrang(Uebung);
  if(letzteKunst==0)faktor*=Lehrweg.Grund;
  faktor*=Werk.Faktor(this,m,letzteKunst);
  if(Lehrweg.Fernblick){float d=Vector2.Distance(p.ort,m.ort);return d>=7?faktor*1.2f:d<3?faktor*.9f:faktor;}
  return faktor;
 }
 float SchutzFaktor=>Lehrweg.Schutz;

 // Dornfalle: eigene Kunst der Spielweise Fallen, ersetzt dort die Fächerpfeile.
 void FalleLegen(){
  if(k.fallen==null)k.fallen=new List<Klassenfalle>();
  var q=g.Gehe(p.ort,Richtung(p.winkel)*1.3f,.3f,Offen);
  while(k.fallen.Count>=Klassenlehre.MaxFallen)k.fallen.RemoveAt(0);
  k.fallen.Add(new Klassenfalle{ort=q,rest=25,scharf=.5f});Anstoss("abwehr",q,0x9ad36a);
 }
 internal void LehreTick(float dt){
  Werk.Tick(this,dt);
  if(k.gefahr<=0&&p.klassenkraft>0)p.klassenkraft=Max(0,p.klassenkraft-dt*.4f);
  if(VersuchAktiv&&(k.gefahr>0||Vector2.Distance(p.ort,g.altar.P)>30)){VersuchVerwerfen();Sage("Talente auf Probe beendet. Deine alte Verteilung gilt wieder.");}
  LehrePruefen();
  if(k.fallen==null||k.fallen.Count==0)return;
  if(!Lehrweg.Falle){k.fallen.Clear();return;}
  for(int i=k.fallen.Count-1;i>=0;i--){
   var f=k.fallen[i];f.rest-=dt;f.scharf-=dt;if(f.rest<=0){k.fallen.RemoveAt(i);continue;}
   if(f.scharf>0)continue;
   foreach(var m in k.gegner){
    if(m.hp<=0||m.ergeben||m.verschont||Vector2.Distance(m.ort,f.ort)>m.r+.75f)continue;
    k.fallen.RemoveAt(i);letzteKunst=2;
    float kf=Talentpfade.Kraft(s.TalentBaum,s.level,Talente,2,1.89f);
    Treffer(m,kf*1.3f,0x9ad36a,0,f.ort);
    if(m.hp>0){m.verlangsamt=Max(m.verlangsamt,3);if(m.Boss<0){m.starr=Max(m.starr,m.elite?.7f:1.6f);m.gesang=m.ritt=0;m.brechbar=false;k.zeichen.RemoveAll(z=>z.wer==m.id);}}
    break;
   }
  }
 }
 // Nach jedem Wechsel von Klasse, Spielweise oder Belegung darf nichts Altes nachwirken.
 public void AlteWirkungenEntfernen(){
  p.schild=p.huelle=p.klassenkraft=0;p.talentSchildAnzahl=0;p.talentSchildRadius=p.talentSchildKraft=0;p.talentSchildArt=null;
  p.kunst=p.danach=-1;p.puffer=0;gewalt=1;letzteKunst=-1;
  p.deckt=0;p.decktzeit=0;p.rettet=-1;p.staerkung=default;for(int i=0;i<4;i++)RollenPausen[i]=Max(RollenPausen[i],3);
  k.warten.Clear();k.strahlen.RemoveAll(f=>!f.feind);k.fallen?.Clear();
  p.klassenstand=-1;foreach(var a in Klassentafel.Alle)a.Werk.Entfernen(this);
 }

 // Talente auf Probe: Ränge wirken sofort, gelten aber erst nach "Übernehmen".
 public bool VersuchAktiv=>s.talentVersuch!=null&&s.talentVersuch.Count>0;
 static List<TalentKonto> Kopie(List<TalentKonto> von){
  var l=new List<TalentKonto>();foreach(var t in von)l.Add(new TalentKonto{klasse=t.klasse,raenge=(int[])t.raenge.Clone()});return l;
 }
 public bool VersuchStarten(){
  if(VersuchAktiv||!AmLehrplatz)return false;
  s.TalentKontenAnlegen();s.talentVersuch=Kopie(s.talentKonten);geaendert=true;return true;
 }
 public bool VersuchUebernehmen(){if(!VersuchAktiv)return false;s.talentVersuch=null;geaendert=true;LehrePruefen();return true;}
 public bool VersuchVerwerfen(){
  if(!VersuchAktiv)return false;
  s.VersuchZuruecknehmen();AlteWirkungenEntfernen();Werte();return true;
 }

 // Belegungen: Klasse, Stil, Ausrüstung, Talente und Spielweisen unter einem Namen.
 public bool BelegungSpeichern(int platz,string name){
  if(platz<0||platz>=Klassenlehre.MaxBelegungen||probe||VersuchAktiv)return false;
  if(s.belegungen==null)s.belegungen=new List<Belegung>();
  if(platz>s.belegungen.Count)return false;
  s.TalentKontenAnlegen();
  var b=new Belegung{name=string.IsNullOrWhiteSpace(name)?"Belegung "+(platz+1):name.Trim(),rolle=s.ausruestungsRolle??"",stil=s.stil,aktiv=(int[])s.aktiv.Clone(),konten=Kopie(s.talentKonten)};
  if(b.name.Length>40)b.name=b.name.Substring(0,40);
  for(int i=0;i<Klassentafel.Anzahl;i++)b.weisen[i]=Lehre(i)?.weise??0;
  if(platz==s.belegungen.Count)s.belegungen.Add(b);else s.belegungen[platz]=b;
  geaendert=true;return true;
 }
 public bool BelegungLaden(int platz,out string meldung){
  meldung="";
  if(s.belegungen==null||platz<0||platz>=s.belegungen.Count){meldung="Keine Belegung gespeichert.";return false;}
  if(probe||p.hp<=0||k.gefahr>0||p.kunst>=0){meldung="Im Kampf nicht möglich.";return false;}
  if(VersuchAktiv){meldung="Beende zuerst die Talente auf Probe.";return false;}
  var b=s.belegungen[platz];
  // Erst alles prüfen, dann in einem Zug wechseln.
  var konten=Kopie(b.konten);int summe=0;
  foreach(var t in konten){
   int baum=Ausruestungsprofile.Klasse(t.klasse);if(Talentpfade.Vorhanden(baum))t.raenge=Talentpfade.Normalisiere(baum,s.level,t.raenge);foreach(int r in t.raenge)summe+=r;
  }
  if(summe>Talentpfade.Punkte(s.level)){meldung="Diese Belegung braucht mehr Talentpunkte, als du hast.";return false;}
  var neu=new int[6];int fehlt=0,getragen=0;string alteRolle=s.ausruestungsRolle;
  s.ausruestungsRolle=b.rolle;
  for(int i=0;i<6;i++){
   var a=s.Finde(b.aktiv[i]);if(b.aktiv[i]==0)continue;
   if(a==null||a.slot!=i||!Ausruestungsprofile.Passt(a.rollenMaske,b.rolle)||!FundAnforderung(a,"held",s.level,out _)){fehlt++;continue;}
   neu[i]=a.id;getragen++;
  }
  if(s.besitz.Count-getragen>s.TaschenKapazitaet){s.ausruestungsRolle=alteRolle;meldung="In der Tasche fehlt Platz für die abgelegten Stücke.";return false;}
  s.aktiv=neu;s.talentKonten=konten;s.stil=b.stil;p.wechsel=-1;
  for(int i=0;i<Klassentafel.Anzahl;i++){var l=Lehre(i);if(l!=null&&l.schritt>=Klassenlehre.Schritte-1&&b.weisen[i]>0)l.weise=b.weisen[i];}
  AlteWirkungenEntfernen();Werte();Anstoss("stil",p.ort,Tons[s.stil],s.stil,Waffenname);
  meldung=b.name+" angelegt."+(fehlt>0?" "+fehlt+(fehlt==1?" Stück fehlt":" Stücke fehlen")+" oder passt nicht mehr, der Platz bleibt leer.":"");
  geaendert=true;return true;
 }
}
public sealed partial class Chronik {
 public void VersuchZuruecknehmen(){if(talentVersuch!=null&&talentVersuch.Count>0){talentKonten=talentVersuch;talentVersuch=null;}}
 public void UebungBereinigen(){int n=Klassentafel.Anzahl+1;if(waffenuebung==null)waffenuebung=new int[n];else if(waffenuebung.Length!=n)Array.Resize(ref waffenuebung,n);}
 // Beim Laden: ein offener Probelauf gilt nie als bestätigt; beschädigte Angaben werden bereinigt statt den Stand abzulehnen.
 public void LehreBereinigen(){
  VersuchZuruecknehmen();
  UebungBereinigen();
  for(int i=0;i<waffenuebung.Length;i++)waffenuebung[i]=Clamp(waffenuebung[i],0,9999);
  if(klassenlehre==null)klassenlehre=new List<KlassenStand>();
  var gesehen=new HashSet<string>();
  klassenlehre.RemoveAll(e=>e==null||Ausruestungsprofile.Klasse(e.klasse)<0||!gesehen.Add(e.klasse));
  foreach(var e in klassenlehre){
   e.schritt=Clamp(e.schritt,0,Klassenlehre.Schritte);e.weise=e.schritt>=Klassenlehre.Schritte-1?Clamp(e.weise,0,Klassentafel.Alle[Ausruestungsprofile.Klasse(e.klasse)].Fertig?Klassentafel.Wege(Ausruestungsprofile.Klasse(e.klasse)):3):0;
   e.fortschritt=e.schritt<Klassenlehre.Schritte?Clamp(e.fortschritt,0,Klassenlehre.Ziel[e.schritt]-1):0;
  }
  if(belegungen==null)belegungen=new List<Belegung>();
  belegungen.RemoveAll(b=>b==null||b.aktiv==null||b.aktiv.Length!=6||b.weisen==null||b.stil<0||b.stil>3||!Ausruestungsprofile.GueltigOderLeer(b.rolle)
   ||!string.IsNullOrEmpty(b.rolle)&&Ausruestungsprofile.Stil(b.rolle)!=b.stil||b.konten==null||b.konten.Count<3||b.konten.Exists(t=>t==null||Ausruestungsprofile.Klasse(t.klasse)<0||t.raenge==null));
  if(belegungen.Count>Klassenlehre.MaxBelegungen)belegungen.RemoveRange(Klassenlehre.MaxBelegungen,belegungen.Count-Klassenlehre.MaxBelegungen);
  foreach(var b in belegungen){
   if(b.weisen.Length!=Klassentafel.Anzahl)Array.Resize(ref b.weisen,Klassentafel.Anzahl); // Stand vor einer neuen Klasse
   for(int i=0;i<b.weisen.Length;i++)b.weisen[i]=Clamp(b.weisen[i],0,Klassentafel.Alle[i].Fertig?Klassentafel.Wege(i):3);
  }
 }
}
}
