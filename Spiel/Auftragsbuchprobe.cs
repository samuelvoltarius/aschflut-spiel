using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Z65 und Z71: Arten, Tagebuch, zwei Lösungswege, fehlender Zeuge, Ausfall, Fehlschlag, erneuter Beitritt,
 // Ansehen je Ort, reisende Berichte, Einspruch, Ersatz und alte Spielstände.
 IEnumerator Auftragsbuchprobe(){
  int fehler=0,geprueft=0;void Info(string t)=>Log("BUCH | "+t);void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | BUCH | "+t);}}
  Bereit();ton.stumm=true;string schmied=SchmiedPerson.Id;
  Fahrt Neu(Chronik stand=null){var x=new Fahrt(0,0,2,stand:stand);x.k.gegner.Clear();x.k.gefahr=0;x.p.ort=x.MarktPosition(0);if(x.Wirtschaft==null)Check(x.WirtschaftAktivieren(),"Dorfwirtschaft");if(x.Schmied==null)x.SchmiedArbeitsortFestlegen(x.g.Nahe(x.g.altar.P+new Vector2(-6,3),.4f,true,x.g.altar.P));x.p.ort=x.g.altar.P;x.DorfWetter=()=>new Vector4(0,16,0,1);x.Tick(.02f);x.DorfProbeUhr(9);for(int i=0;i<40;i++)x.Tick(.05f);return x;}
  void Zu(Fahrt x,string id){x.p.ort=x.DorfProbePlatz(id);x.k.gefahr=0;}
  string Rede(Fahrt x,string id){Zu(x,id);x.DorfAnsprechen();return x.DorfRedeText;}
  void Tick(Fahrt x,float t){for(float a=0;a<t;a+=.05f)x.Tick(.05f);}
  // Annehmen über das echte Ansprechen: Angebot nennen lassen, dann zusagen.
  bool Annehmen(Fahrt x,string id,string wort){for(int i=0;i<5;i++){string t=Rede(x,id);if(t.Contains("Noch einmal")&&t.Contains(wort)){Info("Angebot: "+t);t=Rede(x,id);Info("Zusage: "+t);return true;}}return false;}
  void Sieg(Fahrt x,string bei){if(bei==null)x.p.ort=x.MarktPosition(1);else Zu(x,bei);x.s.siege++;for(int i=0;i<24;i++){x.k.gefahr=0;x.Tick(.05f);}}
  AuftragsZeile Zeile(Fahrt x,string id)=>x.Auftragszeilen().Find(z=>z.id==id);
  AuftragsFall Klasse(Fahrt x)=>x.Auftragsbuch.faelle.FindLast(q=>q.thema.StartsWith("klasse."));

  // 1. Arten und Tagebuch
  var f=Neu();f.p.ort=f.g.shrines[5].P;f.Interaktion(5);f.p.ort=f.g.shrines[9].P;f.k.gefahr=0;f.Interaktion(9);f.p.hp=f.fx.hp;
  Soll(Annehmen(f,schmied,"Siege"),"Schmied bietet die Probe der Kampfart an");var fall=Klasse(f);Soll(fall!=null&&fall.soll==3&&fall.lohn==12,"Angenommen: "+fall?.id);
  var arten=new HashSet<Auftragsart>();foreach(var z in f.Auftragszeilen()){arten.Add(z.art);Info("Zeile | "+Fahrt.AuftragsartNamen[(int)z.art]+" | "+z.titel+" | "+Fahrt.AuftragsstandNamen[z.stand]+" | von "+z.geber+" | Voraussetzung: "+z.voraussetzung+" | Nachricht: "+(z.nachricht==null?"keine":z.nachricht.text+" ["+z.nachricht.quelle+"]")+" | Lohn: "+z.lohn+" → "+z.empfaenger+" | Alternative: "+z.alternativen);
   Soll(z.ziele.Count==z.fertig.Count&&z.ziele.Count>0&&!string.IsNullOrEmpty(z.voraussetzung)&&!string.IsNullOrEmpty(z.lohn)&&!string.IsNullOrEmpty(z.empfaenger)&&!string.IsNullOrEmpty(z.alternativen),"Vollständig: "+z.titel);}
  Soll(arten.Contains(Auftragsart.Haupt)&&arten.Contains(Auftragsart.Neben)&&arten.Contains(Auftragsart.Klasse),"Arten getrennt: "+arten.Count);

  // 2. Weg A: drei Siege vor Zeugen, Lohn genau einmal, aus einer wirklichen Kasse
  Zu(f,schmied);Info("Lage | Schmied "+f.DorfOrt(schmied)+" Held "+f.p.ort+" schläft "+f.DorfSchlaeft(schmied)+" Gelände "+f.g.Hoehe(f.p.ort)+"/"+f.g.Hoehe(f.DorfOrt(schmied).Value));Sieg(f,schmied);Soll(fall.zahl==1,"Bezeugter Sieg zählt");Sieg(f,null);Soll(fall.zahl==1,"Sieg ohne Zeugen zählt nicht");Sieg(f,schmied);Sieg(f,schmied);Soll(fall.zahl==3,"Drei bezeugte Siege");
  int geld=f.Markt.muenzen,kasse=f.Wirtschaft.buch.Geld(schmied);Info(Rede(f,schmied));Soll(fall.stand==3&&f.Markt.muenzen==geld+12&&f.Wirtschaft.buch.Geld(schmied)==kasse-12,"Lohn 12 aus der Kasse des Schmieds, "+kasse+" → "+f.Wirtschaft.buch.Geld(schmied)+", Empfänger: "+fall.empfaenger);
  geld=f.Markt.muenzen;for(int i=0;i<4;i++)Rede(f,schmied);Soll(f.Markt.muenzen==geld&&f.Auftragsbuch.faelle.FindAll(q=>q.thema==fall.thema).Count==1,"Kein zweiter Lohn, kein zweites Angebot");

  // 3. Weg B bei fehlendem Zeugen, Pause und Wiederaufnahme, geteilte Einladung
  var h=Neu();Soll(Annehmen(h,schmied,"Siege"),"Zweites Profil nimmt an");var fh=Klasse(h);string brief=h.AuftragsbuchTeilen(fh.id,"Mila");Soll(!string.IsNullOrEmpty(brief),"Einladung: "+brief);
  Soll(h.AuftragsbuchPause(fh.id)&&Zeile(h,fh.id).stand==2,"Zurückgestellt");Sieg(h,schmied);Soll(fh.zahl==0,"Im Ruhezustand kein Fortschritt");Soll(h.AuftragsbuchWeiter(fh.id,out string text)&&fh.stand==1,text);
  for(int i=0;i<4;i++)Sieg(h,null);h.s.vorrat[0]=2;bool beleg=false;for(int i=0;i<4&&fh.stand==1;i++){string t=Rede(h,schmied);beleg|=t.Contains("Beleg");Info(t);}
  Soll(beleg&&fh.stand==3&&fh.weg==2&&fh.zahl==0&&h.s.vorrat[0]==0,"Ohne Zeugen mit Beleg gelöst");
  Soll(!h.AuftragsbuchBeitreten(brief,out text),"Erneuter Beitritt: "+text);var m=Neu();geld=m.Markt.muenzen;Soll(m.AuftragsbuchBeitreten(brief,out text)&&Klasse(m).zahl==0&&Klasse(m).geteiltVon=="Mila"&&m.Markt.muenzen==geld,"Mitspieler tritt mit eigenem Fortschritt bei: "+text);
  Soll(!m.AuftragsbuchBeitreten(brief,out text),"Zweimal beitreten: "+text);Soll(!m.AuftragsbuchBeitreten("{kaputt",out text)&&!m.AuftragsbuchBeitreten("{\"version\":1,\"id\":\"klasse.0.1\",\"thema\":\"klasse.0\",\"geber\":\"person.dorf.schmied\",\"soll\":1,\"lohn\":9999}",out text),"Unlesbare und überhöhte Einladung abgelehnt");

  // 4. Fehlschlag mit erreichbarer Folge, Ausfall des Auftraggebers, leere Kasse
  var fm=Klasse(m);m.p.hp=0;for(int i=0;i<30;i++)m.Tick(.05f);Soll(fm.stand==4,"Gefallen: "+fm.grund);m.p.hp=m.fx.hp;Soll(Annehmen(m,Fahrt.BaeckerPerson,"Siege"),"Folgeaufgabe bei einer anderen Person");var folge=Klasse(m);Soll(folge!=fm&&folge.vorgaenger==fm.id&&folge.soll==2&&folge.lohn==6,"Zweiter Anlauf: "+folge.id);
  Sieg(m,Fahrt.BaeckerPerson);Sieg(m,Fahrt.BaeckerPerson);m.WirtschaftFach(Fahrt.BaeckerPerson).hp=0;var zeile=Zeile(m,folge.id);Info("Ausfall | "+zeile.naechstes);Soll(zeile.naechstes.Contains("fällt gerade aus"),"Vertretung benannt");
  int vorher=m.Markt.muenzen;string bei=null;foreach(var id in new[]{Fahrt.MuellerPerson,schmied,"dorf.feldkraft"}){if(folge.stand!=1)break;if(!m.DorfOrt(id).HasValue)continue;Rede(m,id);string t=folge.stand==1?Rede(m,id):m.DorfRedeText;if(folge.stand==3){bei=id;Info(t);}}
  Soll(folge.stand==3&&bei!=null&&(folge.lohnOffen||m.Markt.muenzen==vorher+6),"Abgeschlossen bei "+Fahrt.DorfName(bei)+", Lohn "+(folge.lohnOffen?"offen":"gezahlt")+": "+folge.empfaenger);

  // 5. Welt und persönliche Geschichte: gelöst ohne eigenes Zutun, Brot als wiederholbare Hilfe
  var w=Neu();w.DorfPersonVon(schmied).hunger=80;Soll(Annehmen(w,schmied,"Brot")||Annehmen(w,schmied,"Magen"),"Hungriger bittet um Hilfe");var brot=w.Auftragsbuch.faelle.Find(q=>q.thema=="brot");Soll(brot!=null,"Bitte notiert");
  if(brot!=null){w.DorfPersonVon(schmied).hunger=10;for(int i=0;i<30;i++)w.Tick(.05f);Soll(brot.stand==5&&Zeile(w,brot.id).stand==5,"Ohne dich gelöst: "+brot.grund);w.DorfPersonVon(schmied).hunger=80;Soll(Annehmen(w,schmied,"Magen"),"Wiederholbar");brot=w.Auftragsbuch.faelle.FindLast(q=>q.thema=="brot");w.Markt.muenzen=Mathf.Max(w.Markt.muenzen,20);geld=w.Markt.muenzen;for(int i=0;i<3&&brot.stand==1;i++)Info(Rede(w,schmied));Soll(brot.stand==3&&brot.weg==2&&w.Markt.muenzen<geld,"Mit Münzen geholfen, "+(geld-w.Markt.muenzen)+" M");}

  // 6. Ansehen: nur mit Zeugen, je Ort, Berichte reisen mit dem Wagen
  var r=Neu();r.RufSichern();var zeugen=new List<string>{schmied};
  var still=r.TatMelden("probe.still",Tatart.Schaden,Tatabsicht.Absicht,0,2,"dorf.haushalt","Zaun beschädigt",new List<string>(),10);Soll(still!=null&&r.RufWert("wache",0)==0,"Tat ohne Zeugen bleibt unbekannt");
  Zu(r,schmied);Soll(r.TatBerichten(still.id,schmied)&&r.RufWert("wache",0)==-12,"Selbst berichtet, halbe Schwere: "+r.RufWert("wache",0));
  var tat=r.TatMelden("probe.haus",Tatart.Schaden,Tatabsicht.Absicht,0,3,"dorf.haushalt","Ein Haus zum Einsturz gebracht",zeugen,30);Soll(r.TatMelden("probe.haus",Tatart.Schaden,Tatabsicht.Absicht,0,3,"","doppelt",zeugen,30)==null,"Eine Tat wird nur einmal gebucht");
  int hier=r.RufWert("wache",0);Soll(hier==-48&&r.RufWert("wache",1)==0,"Ansehen je Ort: "+hier+" / "+r.RufWert("wache",1));Soll(!r.RufRecht("handel",0,out string grund)&&r.RufRecht("handel",1,out _),"Gegensätzliche Rechte an zwei Orten: "+grund);
  foreach(var recht in new[]{"durchgang","quelle","rast","haupthandlung"})Soll(r.RufRecht(recht,0,out _),"Trotz Ächtung frei: "+recht);Soll(r.Wegweiser(true).titel.Length>0&&Zeile(r,"haupt").stand==1,"Hauptgeschichte bleibt offen");
  r.p.ort=r.MarktPosition(0);r.Markt.muenzen=500;r.Markt.bestand[0]=5;Soll(!r.MarktKauf(0,0),"Kauf am ächtenden Ort verweigert");r.p.ort=r.MarktPosition(1);r.Markt.bestand[6]=5;r.k.gegner.Clear();r.k.gefahr=0;Soll(r.MarktKauf(1,0),"Kauf am anderen Ort möglich");
  // Rufwechsel während einer Reise: Der Wagen trägt nur mit, was bei der Abfahrt bekannt war.
  var wagen=new AnsehenTraeger{reise=901,von=0,nach=1,ab=r.FolgenZeitpunkt};Tick(r,4);var spaet=r.TatMelden("probe.spaet",Tatart.Schaden,Tatabsicht.Absicht,0,1,"dorf.haushalt","Fenster eingeworfen",zeugen,5);
  int neu=r.RufAnkunft(wagen);Soll(neu==2&&r.TatBekanntIn(tat,1)&&!r.TatBekanntIn(spaet,1),"Bericht am Ziel: "+neu+" Taten, spätere fehlt");Soll(r.RufWert("wache",1)==-48,"Ansehen am Zielort jetzt "+r.RufWert("wache",1));Soll(r.RufAnkunft(wagen)==0,"Zweite Ankunft ändert nichts");
  // Einspruch und Wiedergutmachung
  r.DorfErinnere(schmied,"spieler","hast geholfen",30,"probe.freund");Soll(r.TatEinspruch(spaet.id,Tatabsicht.Unfall,out text),text);Soll(!r.TatEinspruch(spaet.id,Tatabsicht.Auftrag,out _),"Einspruch nur einmal");Soll(!r.TatEinspruch(tat.id,Tatabsicht.Auftrag,out text),text);
  r.p.ort=r.MarktPosition(0);r.k.gegner.Clear();r.k.gefahr=0;geld=r.Markt.muenzen;int haushalt=r.Wirtschaft.buch.Geld("dorf.haushalt");Soll(r.TatErsetzen(tat.id,out text)&&r.Markt.muenzen==geld-30&&r.Wirtschaft.buch.Geld("dorf.haushalt")==haushalt+30,text);Soll(!r.TatErsetzen(tat.id,out _),"Ersatz nur einmal");Soll(r.RufRecht("handel",0,out _),"Nach Ersatz wieder Handel, Ansehen "+r.RufWert("wache",0));
  Soll(r.TatErsetzen(still.id,out text),text);
  // Hilfe, Gilde, Lehre, Bürgerrecht
  Soll(!r.GildeWaehlen("faehre",0,out text),text);for(int i=0;i<6;i++)r.TatMelden("probe.hilfe."+i,i%2==0?Tatart.Hilfe:Tatart.Verteidigung,0,0,3,"","Boten versorgt",zeugen);r.TatErsetzen(spaet.id,out _);foreach(var x in Fahrt.Gruppen)Info("Ansehen | "+x.name+" | "+r.RufWert(x.id,0)+" "+r.RufTitel(x.id,0)+" | Ort 1: "+r.RufWert(x.id,1)+" "+r.RufTitel(x.id,1));
  Soll(r.RufWert("faehre",0)!=r.RufWert("zunft",0),"Gruppen werten verschieden");Soll(r.GildeWaehlen("faehre",0,out text),text);Soll(r.BuergerWerden(0,out text)&&r.RufRecht("buerger",0,out _)&&!r.RufRecht("buerger",1,out _),text);
  int stufe=r.Berufsstufe("spieler","faehrmann");Soll(r.GruppeLehre("faehre",0,out text),text);Soll(!r.GruppeLehre("faehre",0,out text),text);Info("Fährmann Stufe "+stufe+" → "+r.Berufsstufe("spieler","faehrmann"));
  Info("Getrennt | Volk "+r.RufVolk+" | Herkunft "+r.RufHerkunft+" | Gilde "+r.Ruf.gilde+" | bekannt bei "+r.RufBekanntheit());
  // Ein wirklicher Hausschaden über den vorhandenen Weg
  Zu(r,schmied);Tick(r,1.5f);int taten=r.Ruf.taten.Count;r.k.gefahr=0;float d=1e9f;int haus=0;for(int i=0;i<Fahrt.HausAnzahl;i++){float x=(Fahrt.HausOrt[i]-r.p.ort).sqrMagnitude;if(x<d){d=x;haus=i;}}r.DorfStossquelle="spieler";for(int n=0;n<40&&r.Hauslast(haus)<.3f;n++)r.Hausstoss(Fahrt.HausOrt[haus]+Fahrt.HausVorn(haus)*9,Fahrt.HausOrt[haus],2.4f,false);Tick(r,1.5f);Soll(r.Ruf.taten.Count==taten+1&&r.Ruf.taten[taten].art==Tatart.Schaden,"Hausschaden wird zur Tat: "+r.Ruf.taten[r.Ruf.taten.Count-1].was+", Zeugen "+r.Ruf.taten[r.Ruf.taten.Count-1].zeugen.Count);

  // 7. Speichern, Laden, alte und beschädigte Stände
  h.k.gegner.Clear();Soll(Spielstand.Speichere(h,out string fehlt),"Gesichert "+fehlt);var c=Spielstand.Lade(0,out fehlt,true);Soll(c!=null,"Geladen "+fehlt);if(c!=null){var h2=new Fahrt(0,0,2,stand:c);h2.Tick(.02f);Soll(h2.Auftragszeilen().Count>0&&Klasse(h2)?.stand==3&&!h2.AuftragsbuchBeitreten(brief,out text),"Nach dem Laden kein zweiter Lohn: "+text);}
  Soll(Spielstand.Speichere(r,out fehlt),"Ansehen gesichert "+fehlt);c=Spielstand.Lade(0,out fehlt,true);if(c!=null){var r2=new Fahrt(0,0,2,stand:c);r2.Tick(.02f);Soll(r2.RufWert("wache",0)==r.RufWert("wache",0)&&r2.RufWert("wache",1)==r.RufWert("wache",1)&&r2.Ruf.gilde=="faehre"&&r2.TatMelden("probe.haus",2,0,0,1,"","",zeugen)==null,"Ansehen geladen, alte Tat nicht neu");
   c.ansehen=null;c.auftragsbuch=null;c.dorfleben=null;var alt=new Fahrt(0,0,2,stand:c);alt.Tick(.02f);Soll(alt.RufWert("wache",0)==0&&alt.Auftragszeilen().Count>0&&Spielstand.Speichere(alt,out fehlt),"Alter Stand lädt und sichert "+fehlt);
   c.ansehen="{x";c.auftragsbuch="{x";var krumm=new Fahrt(0,0,2,stand:c);krumm.Tick(.02f);krumm.RufSichern();krumm.AuftragsbuchSichern();Soll(!krumm.RufSpeicherOk&&krumm.s.ansehen=="{x"&&krumm.s.auftragsbuch=="{x","Unlesbare Texte bleiben unangetastet");}

  // 8. Anzeige
  void Zeige(Fahrt x){Einschiffen(x);InsBild(.016f,true);Mitspieler(.016f);Fenster("karte");}
  f.p.ort=f.g.altar.P;f.k.gegner.Clear();Zeige(f);auftragsAnsicht=true;auftragsWahl="neben.0";yield return Beleg("Buch_Nebenauftrag");auftragsWahl=fall.id;yield return Beleg("Buch_Klasse");
  Zeige(r);auftragsAnsicht=true;rufBlatt=true;yield return Beleg("Buch_Ansehen");rufBlatt=false;
  Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
