using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Prüfung der Fenster „Hilfe und Tickets“ und „Verwaltung“.
// --oberflaechenprobe --teil hilfe: jede Ansicht mit vorgegebenen Servernachrichten, dazu die gesendeten Nachrichten Zeichen für Zeichen.
// --hilfeprobe --weltport P --weltname N --hilfekarte DATEI: derselbe Weg gegen einen echten Prüfserver auf diesem Rechner.
public partial class Ablauf {
 void ProbeTippe(string text){feldProbe=text;Bildgang(.016f);Bildgang(.016f);}
 // Klick auf das Feld mit dieser Beschriftung im zuletzt gezeichneten Bild
 bool ProbeKlick(string text,bool erste=false){
   if(!u.PruefOrt(text,out var ort,erste))return false;
   klickOrt=ort;pruefKlick=true;Bildgang(.016f);pruefKlick=false;Bildgang(.016f);klickOrt=new Vector2(-50,-50);return true;
 }
 // Wie ProbeKlick, bricht aber ab, wenn die Taste fehlt. Für Proben statt fester Koordinaten: folgt dem Fenster, wenn sich die Gestaltung ändert
 void KlickAuf(string text){u.merken=true;Bildgang(.016f);Check(ProbeKlick(text),"Taste „"+text+"“ fehlt in "+(fenster==""?ort.ToString():fenster));}
 // Echter Weg gegen Werkzeug/netzhilfe-server.py. --hilfekarte: Zeilen Name=Weltkonto; --hilfestop: Datei, auf die hin der Server den Dienst beendet.
 IEnumerator Hilfeprobe(){
   Bereit();ton.stumm=true;u.merken=true;bQA=1600;hQA=900;WeltprobeFokus=()=>true;
   int port=int.Parse(Arg("--weltport"));var konten=new Dictionary<string,string>();foreach(var z in System.IO.File.ReadAllLines(Arg("--hilfekarte"))){int i=z.IndexOf('=');if(i>0)konten[z.Substring(0,i)]=z.Substring(i+1);}
   bool da=false;IEnumerator Warte(Func<bool> f,float sek){float ende=Time.realtimeSinceStartup+sek*4;while(!(da=f())&&Time.realtimeSinceStartup<ende){Bildgang(.016f);yield return null;}Bildgang(.016f);}
   void Soll(bool gut,string name){Log((gut?"ok":"ABWEICHUNG")+" | "+name+(gut?"":" · Meldung: "+hilfeMeldung));Check(gut,name);}
   IEnumerator Rein(string name,string rolle,string form){ZumTitel();Bildgang(.016f);yield return null;
     for(int v=0;v<4;v++){if(v>0)Log("Verbindung kam nicht zustande, Versuch "+(v+1));WeltprobeVerbinden(port,name,rolle,form,konten[name],form=="m"?3:0);yield return Warte(()=>weltprobeLeitung==null||weltprobeLeitung.Bereit&&weltprobeLeitung.Figuren.Length>0,30);da&=weltprobeLeitung!=null;if(da)break;ZumTitel();Bildgang(.016f);}
     if(!da)Log("Verbindung: "+(weltprobeLeitung==null?"beendet · "+meldung:"bereit "+weltprobeLeitung.Bereit+" Fehler "+weltprobeLeitung.Fehler+" Figuren "+weltprobeLeitung.Figuren.Length));Soll(da,name+" ist in der gemeinsamen Welt");for(int i=0;i<30;i++){Bildgang(.016f);yield return null;}}
   void Schreib(string leer,string text){Soll(ProbeKlick(leer)&&FeldAktiv,"Feld „"+leer+"“");ProbeTippe(text);FeldEnde();Bildgang(.016f);}
   bool Ruhig()=>hilfeOffen==null&&hilfeAus.Count==0;
   if(Flag("--nurwelt")){yield return NetzweltEcht(Rein,Warte,Soll);WeltprobeEnde();Log("BESTANDEN hilfeprobe");Application.Quit(0);yield break;}
   // --nurchat: nur Kopplungscode und Chat
   bool alles=!Flag("--nurchat")&&!Flag("--nurschmiede");if(alles){
   // Spielerin schreibt ein Ticket mit Bild
   yield return Rein("Amelie","magie","w");Soll(!ImDienst,"Spielerin hat keinen Dienst");
   TicketsOeffnen();yield return Warte(()=>ticketListe!=null&&Ruhig(),45);Soll(da&&ticketListe.arten.Length==6,"Liste und Arten vom Server");
   ProbeKlick("Neues Ticket");ProbeKlick("Feststecken");Schreib("Stichwort, darf leer bleiben","Steg \"Nord\"");Schreib("Was ist passiert? Beschreib es in ein, zwei Sätzen.","Ich stecke zwischen Steg und Fels fest.\nSpringen hilft nicht, Pfad C:\\x {1}.");
   ProbeKlick("Bild dieser Stelle mitschicken");Soll(ticketBild!=null,"Bild aufgenommen");yield return Beleg("echt_formular");int bytes=ticketBild.Length;
   int ab0=Time.frameCount;float zeit0=Time.realtimeSinceStartup;ProbeKlick("Ticket abschicken");yield return Warte(()=>ticketAngelegt>0&&ticketBildAn>0&&ticketBildStueck>5,60);Log("Bildteile "+ticketBildStueck+" von "+ticketBildVon+" an "+ticketBildAn+" · "+(Time.frameCount-ab0)+" Bilder in "+(Time.realtimeSinceStartup-zeit0).ToString("0.0")+" s · Schlange "+hilfeAus.Count);Soll(da,"Ticket angelegt, Bild unterwegs");yield return Beleg("echt_bild_unterwegs");
   yield return Warte(()=>ticketBildAn==0&&Ruhig()&&ticketOffen!=null&&ticketOffen.bild,240);int nr=ticketAngelegt;Soll(da&&!hilfeSchlecht&&ticketOffen.id==nr&&ticketOffen.bild,"Bild vollständig angekommen: "+bytes+" Byte");
   Soll(ticketOffen.bezug=="Steg \"Nord\""&&ticketOffen.verlauf.Length==1&&ticketOffen.verlauf[0].text=="Ich stecke zwischen Steg und Fels fest.\nSpringen hilft nicht, Pfad C:\\x {1}.","Text kommt unverändert zurück");
   ProbeKlick("Bild ansehen");yield return Warte(()=>bildFremd,20);Soll(da&&bildFremd.width==1280,"eigenes Bild ansehen");yield return Beleg("echt_bild");bildGross=false;
   LeitSuchen("");yield return Warte(Ruhig,45);Soll(hilfeSchlecht&&suchListe==null,"Server lehnt die Suche ohne Dienst ab: "+hilfeMeldung);
   LeitTun("figurSperren","Versuch ohne Recht",1,"dauer",0);yield return Warte(Ruhig,45);Soll(hilfeSchlecht,"Server lehnt den Eingriff ohne Dienst ab: "+hilfeMeldung);
   // Dienstfigur
   yield return Rein("Marlen","magie","w");yield return Warte(()=>ImDienst,45);Soll(da&&DienstFrisch&&dienst.orte!=null,"Dienst kommt beim Beitritt: "+(dienst?.rolle)+", "+dienst?.rechte.Length+" Rechte, "+dienst?.orte.Length+" Orte");
   Fenster("netz");Bildgang(.016f);ProbeKlick("Verwaltung");yield return Warte(()=>suchListe!=null&&Ruhig(),45);Soll(da&&suchListe.gesamt>=5,"Suche liefert Figuren: "+suchListe?.gesamt);
   Schreib("Name oder Nummer","Cass");ProbeKlick("Suchen");yield return Warte(()=>Ruhig()&&suchListe.gesamt==1,45);Log("Suche „"+leitText+"“: "+suchListe.gesamt+", "+string.Join(" / ",Array.ConvertAll(suchListe.figuren,f=>f.name+" "+f.zustand+" sperre="+f.sperre?.grund+" stumm="+f.stumm?.grund)));Soll(da&&suchListe.figuren[0].zustand=="im Spiel"&&!Gilt(suchListe.figuren[0].sperre)&&!Gilt(suchListe.figuren[0].stumm),"Suche nach Namen, Zustand und keine Sperre");ProbeKlick("Cassian");yield return Beleg("echt_figur");
   int ziel=suchListe.figuren[0].id;Vector2 Zu(){foreach(var n in weltprobeLeitung.Figuren)if(n.id==ziel)return new Vector2(n.x,n.z)-fahrt.p.ort;return new Vector2(999,999);}
   IEnumerator Tu(string knopf,string grund,Action davor=null){hilfeMeldung="";Bildgang(.016f);ProbeKlick(knopf);davor?.Invoke();ProbeKlick("Grund, den später auch andere verstehen");ProbeTippe(grund);FeldEnde();Bildgang(.016f);ProbeKlick(knopf+" · "+NetzText(LeitZiel().name));yield return Warte(()=>Ruhig()&&hilfeMeldung!="",10);}
   yield return Tu("Hinreisen","Prüfung hinreisen");Soll(!hilfeSchlecht,"Hinreisen: "+hilfeMeldung);yield return Warte(()=>Zu().magnitude<8,6);Soll(da,"steht neben der Figur, Abstand "+Zu().magnitude.ToString("0.0"));
   yield return Tu("Beobachten","Prüfung beobachten");yield return Warte(()=>dienst.unsichtbar,6);Soll(da,"unsichtbar: "+hilfeMeldung);yield return Beleg("echt_unsichtbar");
   ProbeKlick("Beobachtung beenden");yield return Warte(()=>!dienst.unsichtbar&&Ruhig(),45);Soll(da,"wieder sichtbar");
   yield return Tu("Stummschalten","Werbung in Briefen",()=>ProbeKlick("1 Tag"));yield return Warte(()=>LeitZiel()!=null&&Gilt(LeitZiel().stumm),6);Soll(!hilfeSchlecht&&LeitZiel()!=null&&Gilt(LeitZiel().stumm)&&LeitZiel().stumm.bis-ServerJetzt>86000,"stumm für einen Tag, steht sofort in der Liste");yield return Beleg("echt_stumm");
   yield return Tu("Stummschaltung aufheben","Irrtum der Prüfung");yield return Warte(()=>LeitZiel()!=null&&!Gilt(LeitZiel().stumm),6);Soll(!hilfeSchlecht&&!Gilt(LeitZiel().stumm),"Stummschaltung aufgehoben");
   yield return Tu("Korrektur","Prüfung der Gutschrift",()=>{ProbeKlick("Menge");ProbeTippe("5");FeldEnde();});Soll(!hilfeSchlecht,"Korrektur: "+hilfeMeldung);
   yield return Tu("Umbenennen","Prüfung des Namens",()=>{ProbeKlick("Neuer Name, 2 bis 23 Zeichen");ProbeTippe("Dorin");FeldEnde();});Soll(hilfeSchlecht&&leitWas=="umbenennen"&&leitGrund!="","Ablehnung steht da, Eingabe bleibt: "+hilfeMeldung);yield return Beleg("echt_abgelehnt");leitWas=leitGrund="";
   // Entfernen und Wiederherstellen zuerst: beide brauchen den frischen Code
   IEnumerator Suche(string name){leitWas=leitGrund="";leitText=name;suchListe=null;LeitSuchen(name);yield return Warte(()=>Ruhig()&&suchListe!=null&&Array.Exists(suchListe.figuren,f=>f.name==name),45);leitFigur=0;foreach(var f in suchListe.figuren)if(f.name==name)leitFigur=f.id;Soll(leitFigur>0,"Suche findet "+name);Bildgang(.016f);}
   yield return Suche("Dorin");yield return Tu("Entfernen","Prüfung des Entfernens");Soll(!hilfeSchlecht,"Entfernen: "+hilfeMeldung);yield return Beleg("echt_entfernt");
   yield return Suche("Dorin");yield return Tu("Entfernen","Zweites Mal muss scheitern");Soll(hilfeSchlecht,"zweites Entfernen lehnt der Server ab: "+hilfeMeldung);
   yield return Suche("Dorin");yield return Tu("Wiederherstellen","Prüfung der Rückkehr");Soll(!hilfeSchlecht,"Wiederherstellen: "+hilfeMeldung);
   yield return Suche("Cassian");ziel=leitFigur;SuchFigur Neu()=>LeitZiel();
   yield return Tu("Versetzen","Prüfung des Versetzens",()=>ProbeKlick("Birkenau"));Soll(!hilfeSchlecht,"Versetzen: "+hilfeMeldung);yield return Warte(()=>Neu()!=null&&Neu().wo=="Birkenau",45);Soll(da,"steht laut Suche in "+Neu()?.wo);
   yield return Tu("Herholen","Prüfung des Herholens");Soll(!hilfeSchlecht,"Herholen: "+hilfeMeldung);yield return Warte(()=>Zu().magnitude<8,45);Soll(da,"steht neben der Dienstfigur, Abstand "+Zu().magnitude.ToString("0.0"));yield return Beleg("echt_herholen");
   yield return Suche("Cassian");yield return Tu("Befreien","Zurück zum Altar");Soll(!hilfeSchlecht,"Befreien: "+hilfeMeldung);
   yield return Tu("Sperren","Prüfung der Sperre",()=>ProbeKlick("1 Stunde"));Soll(!hilfeSchlecht,"Sperren: "+hilfeMeldung);yield return Warte(()=>Neu()!=null&&Gilt(Neu().sperre)&&!Array.Exists(weltprobeLeitung.Figuren,n=>n.id==ziel),10);Soll(da&&Neu().sperre.bis-ServerJetzt>3400,"gesperrt und sofort getrennt");
   yield return Suche("Cassian");Soll(Neu().zustand=="abgemeldet","Suche: "+Neu().zustand);yield return Beleg("echt_gesperrt");
   yield return Tu("Sperre aufheben","Prüfung beendet");yield return Warte(()=>Neu()!=null&&!Gilt(Neu().sperre),45);Soll(!hilfeSchlecht&&da,"Sperre aufgehoben");
   // Ort umbenennen, mit Prüfung beim Tippen
   ProbeKlick("Orte");yield return Warte(Ruhig,45);ProbeKlick("Birkenau");Schreib("Neuer Name, 2 bis 23 Zeichen","Hurensohn");yield return Warte(()=>nameAntwort?.name=="Hurensohn"&&Ruhig(),45);Soll(da&&!nameAntwort.frei&&u.Steht(nameAntwort.grund),"unzulässiger Ortsname, Grund steht da: "+nameAntwort?.grund);yield return Beleg("echt_ort_abgelehnt");
   leitOrtName="Buchenau";yield return Warte(()=>nameAntwort?.name=="Buchenau"&&Ruhig(),45);Soll(da&&nameAntwort.frei,"zulässiger Ortsname ist frei");
   Schreib("Grund, den später auch andere verstehen","Prüfung des Ortsnamens");yield return Beleg("echt_ort");hilfeMeldung="";ProbeKlick("Ort umbenennen");yield return Warte(()=>Ruhig()&&dienst.orte.Length==1&&dienst.orte[0].name=="Buchenau",10);Soll(da&&!hilfeSchlecht&&leitOrtName=="","Ort umbenannt, Liste zeigt "+dienst.orte[0].name+": "+hilfeMeldung);
   // Ticket bearbeiten
   ProbeKlick("Tickets");yield return Warte(()=>leitListe!=null&&Ruhig(),45);Soll(da&&Array.Exists(leitListe.tickets,t=>t.id==nr),"Ticket steht beim Team");
   ProbeKlick("Feststecken");yield return Warte(()=>leitTicket!=null&&Ruhig(),45);Soll(da&&leitTicket.team&&leitTicket.id==nr&&leitTicket.ort!="","Ticket geöffnet, Ort: "+leitTicket?.ort);yield return Beleg("echt_teamticket");
   ProbeKlick("Bild ansehen");yield return Warte(()=>bildFremd,20);Soll(da,"Team sieht das Bild");bildGross=false;Bildgang(.016f);
   ProbeKlick("Nur interne Notiz");Schreib("Notiz, die nur das Team sieht","Steg nachbauen lassen.");ProbeKlick("Notiz speichern");yield return Warte(()=>Ruhig()&&leitTicket.verlauf.Length==2,45);Soll(da&&leitTicket.verlauf[1].intern,"interne Notiz gespeichert");
   ProbeKlick("Nur interne Notiz");Schreib("Antwort an die Person","Du bist frei, der Steg wird repariert.");ProbeKlick("erledigt");ProbeKlick("Antwort senden");yield return Warte(()=>Ruhig()&&leitTicket.verlauf.Length==3,45);Soll(da&&leitTicket.stand=="erledigt","Antwort gesendet, Stand erledigt");
   ProbeKlick("Durchsage");Schreib("Zum Beispiel: In zehn Minuten startet der Server neu.","Prüfung der Durchsage, bitte weiterspielen.");ProbeKlick("An alle senden");ProbeKlick("Ja, jetzt an alle senden");yield return Warte(()=>durchsage!=null&&Ruhig(),45);Soll(da&&meldung.Contains("bitte weiterspielen"),"Durchsage kommt an");yield return Beleg("echt_durchsage");
   System.IO.File.WriteAllText(Arg("--hilfestop"),"1");yield return Warte(()=>!ImDienst,12);Soll(da&&fenster=="","Dienst beendet: Fenster schließt sich");
   // Spielerin liest die Antwort
   yield return Rein("Amelie","magie","w");TicketsOeffnen();yield return Warte(()=>ticketListe!=null&&Ruhig(),45);Soll(da&&ticketListe.tickets.Length==1&&ticketListe.tickets[0].neu&&ticketListe.tickets[0].stand=="erledigt","Antwort ist als neu markiert");
   for(int v=0;v<4&&ticketOffen==null;v++){if(v>0)Log("Klick auf das Ticket kam nicht an, Versuch "+(v+1));yield return Warte(Ruhig,45);ProbeKlick("Feststecken");yield return Warte(()=>ticketOffen!=null&&Ruhig(),3);}Log("Ticket offen "+(ticketOffen!=null)+", Einträge "+ticketOffen?.verlauf.Length);Soll(da&&ticketOffen.verlauf.Length==2&&!Array.Exists(ticketOffen.verlauf,v=>v.intern),"Antwort lesbar, interne Notiz nicht dabei");yield return Beleg("echt_antwort");
   Schreib("Doch noch nicht gelöst? Deine Nachricht öffnet das Ticket wieder.","Danke, es geht wieder.");ProbeKlick("Nachricht senden");yield return Warte(()=>Ruhig()&&ticketOffen.verlauf.Length==3,45);Soll(da,"Spielerin antwortet, Stand jetzt: "+ticketOffen.stand);
   }else yield return Rein("Amelie","magie","w");
   // Nachschmieden: Neela hat vom Prüfserver Stücke, Werkstoffe und Erz
   yield return Rein("Neela","magie","w");yield return Warte(()=>netzStand!=null,10);Fenster("netz");Bildgang(.016f);ProbeKlick("Ausrüstung");ProbeKlick("Zur Schmiede");yield return Warte(()=>schmiedeStand!=null&&Ruhig(),10);Soll(da&&schmiedeStand.stuecke.Length==3,"Schmiede: "+schmiedeStand?.stuecke.Length+" Stücke");yield return Beleg("echt_schmiede");
   {var st=schmiedeStand.stuecke[0];int vor=st.stufe,staub=schmiedeStand.staub,preis=st.staub;ProbeKlick("Um eine Stufe heben");yield return Warte(()=>Ruhig()&&schmiedeStand.stuecke[0].stufe==vor+1,10);Soll(da&&!hilfeSchlecht&&schmiedeStand.staub==staub-preis,"gehoben: "+hilfeMeldung);yield return Beleg("echt_schmiede_gehoben");
    staub=schmiedeStand.staub;ProbeKlick("+");ProbeKlick("Erz zerstoßen");yield return Warte(()=>Ruhig()&&schmiedeStand.staub==staub+2*schmiedeStand.staubJeErz,10);Soll(da&&!hilfeSchlecht,"Erz zerstoßen: "+hilfeMeldung);
    ProbeKlick("Glockenkern gießen");yield return Warte(()=>Ruhig()&&schmiedeStand.kern==1,10);Soll(da&&!hilfeSchlecht,"Kern gegossen: "+hilfeMeldung);
    ProbeKlick(schmiedeStand.stuecke[2].name);ProbeKlick("Zerlegen");yield return Beleg("echt_schmiede_frage");ProbeKlick("Ja, zerlegen");yield return Warte(()=>Ruhig()&&schmiedeStand.stuecke.Length==2,10);Soll(da&&!hilfeSchlecht,"zerlegt: "+hilfeMeldung);
    HilfeSende("schmiedeHeben",NetzJson("schmiedeHeben","stueck",schmiedeStand.stuecke[0].id,"stufe",1));hilfeMeldung="";yield return Warte(()=>Ruhig()&&hilfeMeldung!="",10);Soll(da&&hilfeSchlecht,"veraltete Stufe lehnt der Server ab: "+hilfeMeldung);}
   if(Flag("--nurschmiede")){WeltprobeEnde();Log("BESTANDEN hilfeprobe");Application.Quit(0);yield break;}
   yield return Rein("Amelie","magie","w");
   // Kopplungscode: Amelie hat schon ein Konto, Neela noch nicht
   Fenster("netz");Bildgang(.016f);ProbeKlick("Mit der Website verbinden");yield return Warte(()=>Ruhig()&&hilfeMeldung!="",45);Soll(da&&hilfeSchlecht&&webcode=="","schon verbunden: "+hilfeMeldung);yield return Beleg("echt_code_vergeben");
   // Chat mit Cassian
   Fenster("");yield return Warte(()=>ChatDa&&Array.Exists(weltprobeLeitung.Figuren,n=>n.name=="Cassian"),20);Soll(da,"Chatlage vom Server, Cassian ist in der Nähe");
   Prueftaste(KeyCode.Return);Bildgang(.016f);Soll(fenster=="chat"&&!FeldAktiv,"Enter öffnet das Gespräch, zuerst mit Hinweis");yield return Beleg("echt_chathinweis");
   ProbeKlick("Verstanden");Soll(feld=="chattext","danach steht die Schreibmarke im Feld");ProbeTippe("Ist hier \"jemand\"? Grüße!\n");yield return Warte(()=>chatZeilen.Count>=2&&chatOffen.Count==0,10);
   Soll(da&&chatText==""&&chatZeilen.Exists(z=>z.von==weltprobeLeitung.Selbst&&z.text=="Ist hier \"jemand\"? Grüße!")&&chatZeilen.Exists(z=>z.name=="Cassian"&&z.kanal=="umgebung"),"eigene Zeile und Antwort kommen über den Server");
   ProbeTippe("Schau auf www.beispiel.de vorbei\n");yield return Warte(()=>chatSchlecht&&chatOffen.Count==0,45);Soll(da&&chatText.StartsWith("Schau"),"Ablehnung steht am Feld, Text bleibt: "+chatMeldung);yield return Beleg("echt_chatablehnung");chatText="";
   FeldEnde();chatKanal=3;chatAn="Cassian";Bildgang(.016f);ProbeKlick("Nachricht");ProbeTippe("Nur für dich.\n");yield return Warte(()=>chatZeilen.Exists(z=>z.name=="Cassian"&&z.kanal=="fluestern"),10);Soll(da&&chatZeilen.Exists(z=>z.anName=="Cassian"&&z.text=="Nur für dich."),"Flüstern hin und zurück");yield return Beleg("echt_chat");
   FeldEnde();Fenster("");Bildgang(.016f);yield return Beleg("echt_chathud");ChatOeffnen();FeldEnde();
   var fremd=chatZeilen.Find(z=>z.name=="Cassian"&&z.kanal=="umgebung");chatWahl=fremd.id;Bildgang(.016f);ProbeKlick("Melden");Bildgang(.016f);yield return Beleg("echt_chatmelden");int vorher=ticketAngelegt;ProbeKlick("Werbung");yield return Warte(()=>chatOffen.Count==0&&!chatTicket,10);Soll(da&&!chatSchlecht&&chatMeldung.StartsWith("Gemeldet")&&ticketAngelegt==vorher,"Melden mit zwei Klicks: "+chatMeldung);
   chatWahl=fremd.id;chatMelden=false;Bildgang(.016f);ProbeKlick("Ausblenden");yield return Warte(()=>chatOffen.Count==0&&chatLage.ausgeblendet.Length==1,10);Soll(da&&!chatZeilen.Exists(z=>z.name=="Cassian"),"Ausgeblendet: seine Zeilen sind weg");
   ProbeKlick("Regeln");ProbeKlick("Bekannte");yield return Warte(()=>chatOffen.Count==0&&chatLage.fluestern=="bekannte",45);Soll(da,"Flüstern nur für Bekannte");yield return Beleg("echt_chatregeln");
   ProbeKlick("Wieder zeigen");yield return Warte(()=>chatOffen.Count==0&&chatLage.ausgeblendet.Length==0,45);Soll(da,"Wieder zeigen");
   yield return Rein("Neela","magie","w");Fenster("netz");Bildgang(.016f);ProbeKlick("Mit der Website verbinden");yield return Warte(()=>Ruhig()&&webcode!="",45);Soll(da&&System.Text.RegularExpressions.Regex.IsMatch(webcode,"^[A-Z2-9]{5}-[A-Z2-9]{5}$")&&u.Steht(webcode),"Kopplungscode steht groß im Fenster");yield return Beleg("echt_code");
   WeltprobeEnde();Log("BESTANDEN hilfeprobe");Application.Quit(0);
 }
 IEnumerator Hilfeseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll){
   const long T=1782139200;
   yield return Seite("hilfe_allein",()=>{Fenster("");TicketsOeffnen();},null);
   Fenster("");weltprobeTemporaer=true;weltprobeName="Lina";weltprobeRolle="magie";var netz=weltprobeLeitung=new Weltleitung();netz.Pruefstand(7);
   string Aus(){for(int i=0;i<12;i++){hilfeTakt=0;Bildgang(.016f);if(netz.Pruefausgang(out var s))return s;}return "";}
   void Leer(){hilfeAus.Clear();hilfeOffen=null;hilfeTakt=0;while(netz.Pruefausgang(out _)){}}
   void Ok(string text="Gespeichert."){NetzMeldung("{\"typ\":\"ok\",\"nr\":"+hilfeNr+",\"text\":\""+text+"\"}");Bildgang(.016f);}
   string Nr(string s)=>s.Replace("\"nr\":"+netz.LetzteNummer+"}","\"nr\":#}");
   const string A="\"arten\":[\"Feststecken\",\"Fehler\",\"Gegenstand verloren\",\"Spieler melden\",\"Konto\",\"Sonstiges\"]";
   string Kurz(int id,string art,string stand,bool neu,string mehr)=>"{\"id\":"+id+",\"art\":\""+art+"\",\"stand\":\""+stand+"\",\"zeit\":"+(T-86400*id)+",\"geaendert\":"+(T-id*900)+",\"neu\":"+(neu?"true":"false")+","+mehr+"}";
   string liste="{\"typ\":\"tickets\",\"jetzt\":"+T+","+A+",\"tickets\":["+Kurz(14,"Gegenstand verloren","in Arbeit",true,"\"bezug\":\"Glutmantel der Schmiedewacht\",\"figur\":7,\"name\":\"Lina\"")+","+Kurz(9,"Feststecken","erledigt",false,"\"bezug\":\"\",\"figur\":7,\"name\":\"Lina\"")+","+Kurz(3,"Fehler","neu",false,"\"bezug\":\"Brücke am versunkenen Wehr trägt nicht\",\"figur\":7,\"name\":\"Lina\"")+"]}";
   string verlauf="\"verlauf\":[{\"team\":false,\"intern\":false,\"name\":\"\",\"text\":\"Nach dem Kampf an der Brücke war mein Glutmantel nicht mehr in der Tasche. Vorher hatte ich ihn an.\\nIch habe schon im Lager gesucht.\",\"zeit\":"+(T-7200)+"},{\"team\":true,\"intern\":false,\"name\":\"Spielleitung\",\"text\":\"Danke für die genaue Beschreibung. Wir sehen in den Belegen nach und melden uns heute noch.\",\"zeit\":"+(T-1500)+"}";
   string ticket="{\"typ\":\"ticket\",\"id\":14,\"art\":\"Gegenstand verloren\",\"bezug\":\"Glutmantel der Schmiedewacht\",\"stand\":\"in Arbeit\",\"zeit\":"+(T-7200)+",\"geaendert\":"+(T-1500)+",\"figur\":7,\"name\":\"Lina\",\"neu\":false,\"ort\":\"Im Glockenbruch\",\"x\":null,\"z\":null,\"version\":\"0.94\",\"bild\":true,\"team\":";
   // Spielerseite
   yield return Seite("tickets_laden",()=>TicketsOeffnen(),null);
   Leer();TicketsLaden();Soll(Nr(Aus())=="{\"typ\":\"tickets\",\"nr\":#}","Liste anfordern");
   yield return Seite("tickets_leer",()=>{NetzMeldung("{\"typ\":\"tickets\",\"jetzt\":"+T+","+A+",\"tickets\":[]}");Ok();},null);
   yield return Seite("tickets",()=>NetzMeldung(liste),null);
   yield return Seite("tickets_neu",()=>{hilfeMeldung="";ProbeKlick("Neues Ticket");},null);
   Soll(ticketNeuAn,"„Neues Ticket“ öffnet das Formular");
   ProbeKlick("Fehler");ProbeKlick("Stichwort, darf leer bleiben");Soll(feld=="ticketbezug","Klick öffnet das Stichwort");ProbeTippe("Brücke \"Ost\"");
   ProbeKlick("Was ist passiert? Beschreib es in ein, zwei Sätzen.");ProbeTippe("Zu kurz\n");Soll(!ProbeKlick("Ticket abschicken")||hilfeOffen==null,"zu kurzer Text geht nicht hinaus");
   ProbeKlick("Zu kurz");ProbeTippe("\b\b\b\b\b\b\b\b\b\bIch stehe auf der Brücke\tund falle durch.\u0007\nPfad C:\\Tor {Test} [1]");
   Soll(ticketText=="Ich stehe auf der Brücke und falle durch.\nPfad C:\\Tor {Test} [1]","Eingabe mit Rücktaste, ohne Steuerzeichen: "+ticketText.Replace("\n","|"));
   Prueftaste(KeyCode.Home);ProbeTippe("Der ");Prueftaste(KeyCode.UpArrow);Prueftaste(KeyCode.Home);ProbeTippe("Hallo! ");Prueftaste(KeyCode.Delete);
   Soll(ticketText=="Hallo! ch stehe auf der Brücke und falle durch.\nDer Pfad C:\\Tor {Test} [1]","Schreibmarke mit Pfeil, Pos1 und Entf: "+ticketText.Replace("\n","|"));
   Prueftaste(KeyCode.M);Prueftaste(KeyCode.F1);Soll(!hilfe&&fenster=="tickets","Kurztasten ruhen beim Schreiben");
   Prueftaste(KeyCode.Escape);Soll(!FeldAktiv&&fenster=="tickets","Esc beendet nur die Eingabe");
   ProbeKlick("Bild dieser Stelle mitschicken");Soll(ticketBild!=null&&ticketBild.Length<=TicketBildMax&&ticketBild[0]==0xff&&ticketBild[1]==0xd8,"Bild als JPEG: "+(ticketBild?.Length??0)+" Byte");
   yield return Seite("tickets_formular",null,null);
   Leer();ProbeKlick("Ticket abschicken");string neu=Nr(Aus());
   Soll(neu=="{\"typ\":\"ticketNeu\",\"art\":\"Fehler\",\"bezug\":\"Brücke \\\"Ost\\\"\",\"text\":\"Hallo! ch stehe auf der Brücke und falle durch.\\nDer Pfad C:\\\\Tor {Test} [1]\",\"version\":\""+Application.version+"\",\"nr\":#}","Ticket abschicken: "+neu);
   NetzMeldung("{\"typ\":\"fehler\",\"nr\":"+hilfeNr+",\"text\":\"Fünf Tickets in einer Stunde reichen erst einmal. Schreib neue Einzelheiten in ein offenes Ticket.\"}");
   yield return Seite("tickets_abgelehnt",()=>Leer(),null);
   Soll(ticketText!=""&&hilfeSchlecht,"abgelehnt: Text bleibt stehen");
   int bytes=ticketBild.Length;Leer();ProbeKlick("Ticket abschicken");Aus();Ok("Ticket 15 ist angelegt.");Soll(Aus().StartsWith("{\"typ\":\"tickets\""),"danach Liste neu laden");NetzMeldung("{\"typ\":\"ticketNeu\",\"id\":15}");Ok("Liste");
   int teile=0;bool reihe=true;var b64=new System.Text.StringBuilder();
   for(int i=0;i<200;i++){var s=Aus();if(!s.StartsWith("{\"typ\":\"ticketBild\""))break;var teil=JsonUtility.FromJson<TicketTeil>(s);reihe&=teil.teil==teile&&teil.ticket==15&&s.Length<=2048;b64.Append(teil.daten);teile++;Ok("Bildteil");}
   Soll(reihe&&teile>0&&Convert.FromBase64String(b64.ToString()).Length==bytes&&ticketBildAn==0,"Bild kommt der Reihe nach und vollständig: "+teile+" Teile");
   Soll(ticketText==""&&!ticketNeuAn,"nach dem Absenden ist das Formular leer");
   ticketText=new string('ä',2000);Leer();ticketNeuAn=true;ticketArt=0;ProbeKlick("Neues Ticket");ticketText="";Bildgang(.016f);ProbeKlick("Was ist passiert? Beschreib es in ein, zwei Sätzen.");ProbeTippe(new string('ä',1200));
   Leer();TicketAbschicken("Feststecken",new string('ü',120),ticketText);var gross=Aus();Soll(ticketText.Length==780&&gross!=""&&System.Text.Encoding.UTF8.GetByteCount(gross)<=2048,"längster Text passt in eine Nachricht: "+ticketText.Length+" Umlaute, "+System.Text.Encoding.UTF8.GetByteCount(gross)+" Byte");
   FeldEnde();Leer();ticketText="";ticketNeuAn=false;
   yield return Seite("ticket_offen",()=>{hilfeMeldung="";NetzMeldung(ticket+"false,"+verlauf+"]}");},null);
   ProbeKlick("Etwas ergänzen oder antworten");ProbeTippe("Danke, ich warte.");Leer();ProbeKlick("Nachricht senden");Soll(Nr(Aus())=="{\"typ\":\"ticketAntwort\",\"ticket\":14,\"text\":\"Danke, ich warte.\",\"nr\":#}","Nachricht senden");Leer();ticketAntwort="";
   ProbeKlick("Bild ansehen");Soll(Nr(Aus())=="{\"typ\":\"ticketBildLesen\",\"ticket\":14,\"teil\":0,\"nr\":#}","Bild anfordern");
   TicketBildAufnehmen();string ganz=Convert.ToBase64String(ticketBild);TicketBildWeg();int halb=ganz.Length/2;
   NetzMeldung("{\"typ\":\"ticketBild\",\"ticket\":14,\"teil\":0,\"teile\":2,\"daten\":\""+ganz.Substring(0,halb)+"\"}");Ok();Soll(Nr(Aus())=="{\"typ\":\"ticketBildLesen\",\"ticket\":14,\"teil\":1,\"nr\":#}","zweites Bildteil anfordern");
   NetzMeldung("{\"typ\":\"ticketBild\",\"ticket\":14,\"teil\":1,\"teile\":2,\"daten\":\""+ganz.Substring(halb)+"\"}");Ok();Soll(bildFremd&&bildFremd.width==1280,"Bild ist zusammengesetzt");
   yield return Seite("ticket_bild",()=>{hilfeMeldung="";},()=>bildGross=false);
   // Ohne Dienst gibt es keine Verwaltung
   Leer();yield return Seite("netz_spieler",()=>{Fenster("");Fenster("netz");},null);Soll(!u.PruefOrt("Verwaltung",out _),"ohne Dienst kein Knopf Verwaltung");
   LeitungOeffnen();Soll(fenster!="leitung","ohne Dienst öffnet sich die Verwaltung nicht");
   string Dienst(string rolle,string rechte,bool unsichtbar,long frisch)=>"{\"typ\":\"dienst\",\"rolle\":\""+rolle+"\",\"bis\":"+(T+28800)+",\"frischBis\":"+frisch+",\"rechte\":["+rechte+"],\"unsichtbar\":"+(unsichtbar?"true":"false")+",\"orte\":[{\"id\":0,\"name\":\"Hof Ährenfeld\"},{\"id\":3,\"name\":\"Schmiedewacht\"},{\"id\":4,\"name\":\"Hafen am versunkenen Wehr\"}],\"jetzt\":"+T+"}";
   const string Su="\"hinreisen\",\"herholen\",\"heimholen\",\"beobachtenEnde\",\"tickets\"",Mo=Su+",\"beobachten\",\"stumm\",\"stummEnde\",\"figurSperren\",\"figurEntsperren\",\"umbenennen\",\"versetzen\",\"ortUmbenennen\",\"durchsage\"",Ad=Mo+",\"korrektur\",\"entfernen\",\"wiederherstellen\"";
   string suche="{\"typ\":\"leitSuche\",\"gesamt\":64,\"ab\":0,\"figuren\":[{\"id\":21,\"name\":\"Bela\",\"klasse\":\"Bogenschütze\",\"stufe\":9,\"wo\":\"Am Altar im Glockenbruch\",\"zustand\":\"im Spiel\",\"sperre\":null,\"stumm\":null},{\"id\":22,\"name\":\"Corvin Aschenbrenner\",\"klasse\":\"Krieger\",\"stufe\":12,\"wo\":\"Im weiten Land\",\"zustand\":\"abgemeldet\",\"sperre\":{\"bis\":null,\"grund\":\"Hat andere trotz Verwarnung wiederholt beleidigt und bedroht.\"},\"stumm\":{\"bis\":"+(T+86400)+",\"grund\":\"Werbung in Briefen an viele Figuren.\"}},{\"id\":23,\"name\":\"Dorin\",\"klasse\":\"Magier\",\"stufe\":3,\"wo\":\"Im Glockenbruch\",\"zustand\":\"beschäftigt\",\"sperre\":null,\"stumm\":null}]}";
   NetzMeldung(Dienst("support",Su,false,0));yield return Seite("netz_dienst",()=>{Fenster("");Fenster("netz");},null);
   ProbeKlick("Verwaltung");Soll(fenster=="leitung","Knopf öffnet die Verwaltung");Soll(Nr(Aus())=="{\"typ\":\"leitSuche\",\"text\":\"\",\"ab\":0,\"nr\":#}","Suche beim Öffnen");NetzMeldung(suche);Ok();
   yield return Seite("leitung",()=>{hilfeMeldung="";meldungBis=0;},null);
   yield return Seite("leitung_support",()=>{hilfeMeldung="";ProbeKlick("Bela");},null);
   foreach(var w in new[]{"Sperren","Stummschalten","Korrektur","Entfernen","Versetzen"})Soll(!u.PruefOrt(w,out _),"Support sieht „"+w+"“ nicht");
   Soll(u.PruefOrt("Befreien",out _)&&u.PruefOrt("Hinreisen",out _),"Support sieht Befreien und Hinreisen");
   NetzMeldung(Dienst("administration",Ad,false,T-5));yield return Seite("leitung_admin",()=>{hilfeMeldung="";},null);
   ProbeKlick("Korrektur");Soll(leitWas=="","Korrektur ohne frischen Code bleibt zu");
   NetzMeldung(Dienst("administration",Ad,false,T+600));
   yield return Seite("leitung_gesperrt",()=>ProbeKlick("Corvin Aschenbrenner"),null);Soll(!u.PruefOrt("Sperren",out _)&&u.PruefOrt("Sperre aufheben",out _),"gesperrte Figur: nur Aufheben");
   ProbeKlick("Bela");
   void Grund(string g){ProbeKlick("Grund, den später auch andere verstehen");ProbeTippe(g);FeldEnde();Bildgang(.016f);}
   yield return Seite("leitung_sperren",()=>ProbeKlick("Sperren"),null);
   ProbeKlick("7 Tage");Grund("Kurz");Leer();ProbeKlick("Erst den Grund angeben");Soll(Aus()=="","ohne ausreichenden Grund geht nichts hinaus");
   leitGrund="";Bildgang(.016f);Grund("Beleidigungen trotz Verwarnung");ProbeKlick("Sperren · Bela");string t0=Nr(Aus());Soll(t0=="{\"typ\":\"leitung\",\"was\":\"figurSperren\",\"grund\":\"Beleidigungen trotz Verwarnung\",\"ziel\":21,\"dauer\":10080,\"nr\":#}","Sperren: "+t0);Ok("Erledigt.");Leer();Soll(leitWas==""&&leitGrund=="","danach ist das Formular zu");
   yield return Seite("leitung_versetzen",()=>{hilfeMeldung="";ProbeKlick("Versetzen");},null);
   ProbeKlick("Schmiedewacht");leitGrund="Hängt im Fels fest";Bildgang(.016f);ProbeKlick("Versetzen · Bela");t0=Nr(Aus());Soll(t0=="{\"typ\":\"leitung\",\"was\":\"versetzen\",\"grund\":\"Hängt im Fels fest\",\"ziel\":21,\"ort\":3,\"nr\":#}","Versetzen: "+t0);Ok();Leer();
   yield return Seite("leitung_korrektur",()=>{hilfeMeldung="";ProbeKlick("Korrektur");},null);
   ProbeKlick("Holz");ProbeKlick("Abziehen");ProbeKlick("Menge");ProbeTippe("1a2");FeldEnde();leitGrund="Doppelt gutgeschrieben";Bildgang(.016f);ProbeKlick("Korrektur · Bela");t0=Nr(Aus());
   Soll(t0=="{\"typ\":\"leitung\",\"was\":\"korrektur\",\"grund\":\"Doppelt gutgeschrieben\",\"ziel\":21,\"ware\":\"holz\",\"menge\":-12,\"nr\":#}","Korrektur: "+t0);Ok();Leer();
   ProbeKlick("Umbenennen");ProbeKlick("Neuer Name, 2 bis 23 Zeichen");ProbeTippe("Bélá");FeldEnde();leitGrund="Wunsch der Spielerin";Bildgang(.016f);ProbeKlick("Umbenennen · Bela");t0=Nr(Aus());Soll(t0=="{\"typ\":\"leitung\",\"was\":\"umbenennen\",\"grund\":\"Wunsch der Spielerin\",\"ziel\":21,\"name\":\"Bélá\",\"nr\":#}","Umbenennen: "+t0);Ok();Leer();
   string teamliste="{\"typ\":\"leitTickets\",\"jetzt\":"+T+",\"tickets\":["+Kurz(14,"Gegenstand verloren","neu",true,"\"bezug\":\"Glutmantel\",\"figur\":21,\"name\":\"Bela\",\"anfang\":\"Nach dem Kampf an der Brücke war mein Glutmantel nicht mehr in der Tasche. Vorher hatte ich\"")+","+Kurz(11,"Konto","in Arbeit",false,"\"bezug\":\"\",\"figur\":0,\"name\":\"\",\"anfang\":\"Ich kann mein Kennwort nicht ändern.\"")+"]}";
   ProbeKlick("Tickets");Soll(leitReiter==1&&Nr(Aus())=="{\"typ\":\"leitTickets\",\"alle\":false,\"nr\":#}","Reiter Tickets lädt die Liste");NetzMeldung(teamliste);Ok();
   yield return Seite("leitung_tickets",()=>{hilfeMeldung="";},null);
   yield return Seite("leitung_ticket",()=>{NetzMeldung(ticket+"true,"+verlauf+",{\"team\":true,\"intern\":true,\"name\":\"Spielleitung\",\"text\":\"Im Beleg 812 steht der Mantel beim Tausch mit Dorin.\",\"zeit\":"+(T-600)+"}]}");leitStand="in Arbeit";},null);
   ProbeKlick("Antwort an die Person");ProbeTippe("Der Mantel ist gefunden.");FeldEnde();Bildgang(.016f);ProbeKlick("erledigt");Leer();ProbeKlick("Antwort senden");t0=Nr(Aus());
   Soll(t0=="{\"typ\":\"leitAntwort\",\"ticket\":14,\"text\":\"Der Mantel ist gefunden.\",\"intern\":false,\"stand\":\"erledigt\",\"nr\":#}","Antwort: "+t0);Ok();Leer();
   yield return Seite("leitung_durchsage",()=>{hilfeMeldung="";ProbeKlick("Durchsage");},null);
   ProbeKlick("Zum Beispiel: In zehn Minuten startet der Server neu.");ProbeTippe("Gleich startet der Server neu.");FeldEnde();Bildgang(.016f);Leer();ProbeKlick("An alle senden");Soll(Aus()=="","Durchsage fragt einmal nach");
   ProbeKlick("Ja, jetzt an alle senden");t0=Nr(Aus());Soll(t0=="{\"typ\":\"leitung\",\"was\":\"durchsage\",\"grund\":\"Gleich startet der Server neu.\",\"nr\":#}","Durchsage: "+t0);Ok();Leer();
   NetzMeldung(Dienst("moderation",Mo,true,0));leitReiter=0;yield return Seite("leitung_unsichtbar",()=>{hilfeMeldung="";},null);
   ProbeKlick("Beobachtung beenden");t0=Nr(Aus());Soll(t0=="{\"typ\":\"leitung\",\"was\":\"beobachtenEnde\",\"grund\":\"Beobachtung beendet\",\"nr\":#}","Beobachtung beenden: "+t0);Ok();Leer();
   yield return Seite("hud_unsichtbar",()=>{Fenster("");NetzMeldung("{\"typ\":\"durchsage\",\"text\":\"In zehn Minuten startet der Server neu. Bitte bringt eure Wagen in Sicherheit und verlasst die Verliese.\",\"zeit\":"+T+"}");},null);
   Fenster("tickets");Bildgang(.016f);Soll(uiZeit<meldungBis&&meldung.StartsWith("Durchsage"),"Durchsage bleibt beim Fensterwechsel stehen");
   // Controller: Fokus findet die Felder, B verlässt erst das Feld, dann das Fenster
   Fenster("leitung");padProbe=fokusProbe=true;pad.da=pad.zuletzt=true;void Druck1(int t){pad.Pruefe(t);Bildgang(.022f);pad.Pruefe(0);Bildgang(.022f);}
   pad.Pruefe(0);Bildgang(.022f);Bildgang(.022f);bool traf=false;for(int i=0;i<10&&!traf;i++){Druck1(Steuergeraet.A);traf=FeldAktiv;if(!traf)Druck1(i<3?Steuergeraet.Runter:Steuergeraet.Links);}
   Soll(traf,"A öffnet ein Textfeld");Druck1(Steuergeraet.B);Soll(!FeldAktiv&&fenster=="leitung"&&u.fokusAn,"B beendet die Eingabe, Fokus steht wieder");Druck1(Steuergeraet.B);Soll(fenster=="netz","B geht zurück zur gemeinsamen Welt");
   padProbe=fokusProbe=false;pad.da=pad.zuletzt=false;
   Fenster("");Fenster("leitung");NetzMeldung("{\"typ\":\"dienst\",\"rolle\":\"\",\"bis\":0,\"frischBis\":0,\"unsichtbar\":false,\"jetzt\":"+T+",\"rechte\":[],\"orte\":[]}");Bildgang(.016f);Soll(fenster==""&&!ImDienst,"Dienst vorbei schließt das Fenster");
   // Keine Antwort: Entwurf bleibt, Hinweis steht da
   TicketsOeffnen();Leer();ticketText="Dieser Text darf nicht verloren gehen.";TicketAbschicken("Fehler","",ticketText);hilfeFrist=Time.unscaledTime-1;Bildgang(.016f);Soll(hilfeSchlecht&&ticketText!="","ohne Antwort bleibt der Text stehen");
   // Orte umbenennen, Name beim Tippen geprüft
   Leer();ticketText="";hilfeMeldung="";durchsage=null;meldungBis=0;NetzMeldung(Dienst("moderation",Mo,false,0));Fenster("");Fenster("leitung");leitReiter=3;
   void Name(string n,bool gut,string grund){Bildgang(.016f);nameSeit=Time.unscaledTime-1;Leer();Bildgang(.016f);string a=Nr(Aus());Soll(a=="{\"typ\":\"namefrei\",\"name\":\""+n+"\",\"art\":\"ort\",\"nr\":#}","Name beim Tippen prüfen: "+a);NetzMeldung("{\"typ\":\"namefrei\",\"name\":\""+n+"\",\"frei\":"+(gut?"true":"false")+",\"grund\":\""+grund+"\"}");Ok("Name geprüft.");}
   yield return Seite("leitung_orte",()=>{},null);
   yield return Seite("leitung_ort",()=>ProbeKlick("Hafen am versunkenen Wehr"),null);Soll(leitOrtNr==4,"Klick wählt den Ort");
   ProbeKlick("Neuer Name, 2 bis 23 Zeichen");ProbeTippe("Schmiedewacht");FeldEnde();Name("Schmiedewacht",false,"Ein Ort mit diesem oder einem sehr ähnlichen Namen besteht schon.");
   leitOrtGrund="Der Name führt andere in die Irre";yield return Seite("leitung_ort_vergeben",()=>{hilfeMeldung="";},null);
   Leer();ProbeKlick("Ort umbenennen");Soll(Aus()=="","vergebener Name geht nicht hinaus");
   leitOrtName="Buchenau";Name("Buchenau",true,"");yield return Seite("leitung_ort_frei",()=>{hilfeMeldung="";},null);
   Leer();ProbeKlick("Ort umbenennen");t0=Nr(Aus());Soll(t0=="{\"typ\":\"leitung\",\"was\":\"ortUmbenennen\",\"grund\":\"Der Name führt andere in die Irre\",\"ort\":4,\"name\":\"Buchenau\",\"nr\":#}","Ort umbenennen: "+t0);Ok("Erledigt.");Leer();Soll(leitOrtName==""&&leitOrtGrund=="","danach ist das Formular leer");
   NetzMeldung(Dienst("support",Su,false,0));Bildgang(.016f);Soll(!LeitDarf(3),"Support darf keine Orte umbenennen");leitReiter=0;
   netzRegister=1;netzOrtName="Schmiedewacht";netzSiedlung=null;Fenster("");Fenster("netz");Name("Schmiedewacht",false,"Ein Ort mit diesem oder einem sehr ähnlichen Namen besteht schon.");yield return Seite("netz_gruenden",()=>{hilfeMeldung="";},null);netzRegister=0;
   // Kopplungscode
   Leer();Fenster("");Fenster("netz");Bildgang(.016f);ProbeKlick("Mit der Website verbinden");t0=Nr(Aus());Soll(fenster=="webcode"&&t0=="{\"typ\":\"webcode\",\"nr\":#}","Kopplungscode anfordern: "+t0);
   yield return Seite("webcode",()=>Ok("Dein Code für die Website: K7QMX-4RTBP"),null);Soll(webcode=="K7QMX-4RTBP","Code gelesen");
   yield return Seite("webcode_abgelaufen",()=>{webcodeBis=0;},null);ProbeKlick("Zurück");Soll(fenster=="netz","Zurück führt zur gemeinsamen Welt");webcode="";
   // Nachschmieden: nur Anzeige, der Server rechnet
   string Stk(int id,int satz,int platz,string name,string fach,int guete,string selten,int stufe,int wert,int staub,int stahl,int kern,int weg,bool zu=false)=>"{\"id\":"+id+",\"vorlage\":\"satz"+satz+"_platz"+platz+"\",\"name\":\""+name+"\",\"fach\":\""+fach+"\",\"satz\":\"\",\"guete\":"+guete+",\"seltenheit\":\""+selten+"\",\"stufe\":"+stufe+",\"gegenstandsstufe\":"+wert+",\"ort\":\"tasche\",\"gesperrt\":"+(zu?"true":"false")+",\"hebbar\":"+(staub>0?"true":"false")+",\"staub\":"+staub+",\"stahl\":"+stahl+",\"kern\":"+kern+",\"zerlegt\":"+weg+"}";
   string Schmiede(int staub,int stahl,int kern,params string[] st)=>"{\"typ\":\"schmiede\",\"staub\":"+staub+",\"stahl\":"+stahl+",\"kern\":"+kern+",\"grenze\":26,\"rueckstand\":false,\"staubJeErz\":8,\"kernStahl\":2,\"kernMuenzen\":60,\"erreicht\":[21,20,20,18,20],\"stuecke\":["+string.Join(",",st)+"]}";
   string[] stk={Stk(31,1,0,"Nachtseide","Gewand",4,"Legendär",21,122,30,2,0,3),Stk(32,3,4,"Ring der Finsternis","Ring",3,"Episch",25,133,30,4,1,3,true),Stk(33,0,1,"Schmiedegold","Armreif",2,"Selten",20,107,30,2,0,2),Stk(34,2,2,"Gischtstiefel","Stiefel",1,"Magisch",12,68,4,0,0,1),Stk(35,2,3,"Träne der Flut","Amulett",0,"Schlicht",7,42,2,0,0,0),Stk(36,3,3,"Dunkles Auge","Amulett",4,"Legendär",26,143,0,0,0,4),Stk(37,0,2,"Schwarzleder","Stiefel",2,"Selten",18,99,5,0,0,2),Stk(38,1,4,"Ring der Loge","Ring",1,"Magisch",20,102,30,0,0,1)};
   Leer();Fenster("");netzStand=new NetzStand{typ="stand",id=7,gold=214,stufe=20,waffe="stab",satz=new[]{"a","a","a"},bestand=new[]{new NetzWare{ware="erz",menge=12}}};
   NetzMeldung(Schmiede(130,3,0,stk));Bildgang(.016f);Soll(fenster==""&&schmiedeStand!=null,"Stand der Schmiede öffnet kein Fenster");schmiedeStand=null;
   netzRegister=6;yield return Seite("netz_ausruestung",()=>Fenster("netz"),null);Leer();ProbeKlick("Zur Schmiede");t0=Nr(Aus());Soll(fenster=="nachschmieden"&&t0=="{\"typ\":\"schmiede\",\"nr\":#}","Stand holen: "+t0);
   yield return Seite("netzschmiede_laden",null,null);
   yield return Seite("netzschmiede_leer",()=>{NetzMeldung(Schmiede(0,0,0));Ok("Schmiede gelesen.");},null);
   yield return Seite("netzschmiede",()=>{NetzMeldung(Schmiede(130,3,0,stk));},null);
   Leer();ProbeKlick("Um eine Stufe heben");t0=Nr(Aus());Soll(t0=="{\"typ\":\"schmiedeHeben\",\"stueck\":31,\"stufe\":21,\"nr\":#}","Heben mit angezeigter Stufe: "+t0);
   ProbeKlick("Um eine Stufe heben");Soll(hilfeAus.Count==0,"zweiter Klick wartet auf die Antwort");Ok("Nachtseide ist jetzt Stufe 22.");Soll(u.Steht("Nachtseide ist jetzt Stufe 22."),"Antwort steht im Fenster");
   yield return Seite("netzschmiede_fehlt",()=>{hilfeMeldung="";ProbeKlick("Ring der Finsternis");},null);Leer();ProbeKlick("Um eine Stufe heben");Soll(Aus()=="","ohne Werkstoff geht nichts hinaus");ProbeKlick("Zerlegen");Soll(schmiedeWeg==0,"Gesperrtes lässt sich nicht zerlegen");
   ProbeKlick("Gischtstiefel");ProbeKlick("Zerlegen");Soll(schmiedeWeg==34&&Aus()=="","Zerlegen fragt erst nach");yield return Seite("netzschmiede_zerlegen",null,null);
   Prueftaste(KeyCode.Escape);Soll(fenster=="nachschmieden"&&schmiedeWeg==0,"Esc behält das Stück");ProbeKlick("Zerlegen");Leer();ProbeKlick("Ja, zerlegen");t0=Nr(Aus());Soll(t0=="{\"typ\":\"schmiedeZerlegen\",\"stueck\":34,\"nr\":#}","Zerlegen bestätigt: "+t0);
   NetzMeldung("{\"typ\":\"fehler\",\"nr\":"+hilfeNr+",\"text\":\"Lina ist gerade im Kampf. Gleich noch einmal versuchen.\"}");t0=Nr(Aus());Soll(t0=="{\"typ\":\"schmiede\",\"nr\":#}","nach einer Ablehnung neu holen: "+t0);yield return Seite("netzschmiede_abgelehnt",()=>Ok("Schmiede gelesen."),null);Soll(hilfeSchlecht&&hilfeMeldung!="","Ablehnung bleibt stehen");
   Leer();ProbeKlick("+");ProbeKlick("+");ProbeKlick("Erz zerstoßen");t0=Nr(Aus());Soll(t0=="{\"typ\":\"schmiedeStaub\",\"menge\":3,\"nr\":#}","Erz zu Staub: "+t0);Ok("3 Erz zu 24 Schmiedestaub zerstoßen.");
   Leer();ProbeKlick("Glockenkern gießen");t0=Nr(Aus());Soll(t0=="{\"typ\":\"schmiedeKern\",\"nr\":#}","Glockenkern: "+t0);Ok("Ein Glockenkern ist gegossen.");
   ProbeKlick("Zurück");Soll(fenster=="netz","Zurück führt zur gemeinsamen Welt");netzRegister=0;netzStand=null;schmiedeStand=null;hilfeMeldung="";
   // Chat
   string Aus1()=>netz.Pruefausgang(out var s)?Nr(s):"";void ChatOk(string typ,string text)=>NetzMeldung("{\"typ\":\""+typ+"\",\"nr\":"+netz.LetzteNummer+",\"text\":\""+text+"\"}");
   void Zeile(int id,string kanal,int von,string name,string text,bool amt=false,int an=0,string anName="")=>NetzMeldung("{\"typ\":\"chat\",\"id\":"+id+",\"kanal\":\""+kanal+"\",\"von\":"+von+",\"name\":\""+name+"\",\"an\":"+an+",\"anName\":\""+anName+"\",\"leitung\":"+(amt?"true":"false")+",\"text\":\""+text+"\",\"zeit\":"+T+"}");
   string Lage(bool an,bool stumm,string weg="")=>"{\"typ\":\"chatlage\",\"an\":"+(an?"true":"false")+",\"fluestern\":\"alle\",\"ausgeblendet\":["+weg+"],\"stumm\":"+(stumm?"true":"false")+",\"stummBis\":"+(stumm?T+7200:0)+",\"stummGrund\":\""+(stumm?"Werbung trotz Hinweis":"")+"\",\"tage\":30,\"laenge\":200,\"reichweite\":25.0,\"gruende\":[\"Beleidigung\",\"Belästigung\",\"Werbung\",\"Betrug\",\"Anderes\"],\"jetzt\":"+T+"}";
   Leer();Fenster("");Soll(!ChatDa,"ohne Lage vom Server kein Chat");NetzMeldung(Lage(true,false));ChatHinweisGelesen=false;
   yield return Seite("chat_hinweis",()=>ChatOeffnen(),null);ProbeKlick("Verstanden");Soll(ChatHinweisGelesen&&feld=="chattext","Hinweis gelesen, Feld ist offen");
   yield return Seite("chat_leer",()=>FeldEnde(),null);
   Zeile(1,"umgebung",21,"Bela","Ist der Weg über den Steg frei?");Zeile(2,"umgebung",7,"Lina","Ja, aber am Ende steht ein <b>Gezeichneter</b>.");Zeile(3,"gruppe",22,"Corvin Aschenbrenner","Ich nehme den linken, ihr wartet bitte, bis er sich dreht, sonst laufen uns beide in den Rücken.");Zeile(4,"gilde",23,"Marlen","Heute Abend Mühle?");Zeile(5,"fluestern",21,"Bela","Hast du noch Rubintränke?",false,7,"Lina");Zeile(6,"fluestern",7,"Lina","Zwei. Komm zum Altar.",false,21,"Bela");Zeile(7,"fluestern",30,"Tavi","Wir sehen uns deinen Hinweis an.",true,7,"Lina");Zeile(7,"fluestern",30,"Tavi","doppelt",true,7,"Lina");
   Soll(chatZeilen.Count==7,"dieselbe Nachricht erscheint nur einmal");
   yield return Seite("chat",()=>FeldEnde(),null);
   Leer();ProbeKlick("Nachricht");ProbeTippe("Bin \"gleich\" da.\n");t0=Aus1();Soll(t0=="{\"typ\":\"chat\",\"kanal\":\"umgebung\",\"text\":\"Bin \\\"gleich\\\" da.\",\"nr\":#}"&&chatZeilen.Count==7,"Enter sendet, eigene Zeile erst nach dem Server: "+t0);
   Soll(HilfeFrei&&netzAusstehend=="","Chat hält keinen anderen Befehl auf");ChatOk("fehler","Einen Augenblick. Das waren gerade viele Nachrichten.");
   yield return Seite("chat_abgelehnt",null,null);Soll(chatText=="Bin \"gleich\" da."&&chatSchlecht,"abgelehnt: Text bleibt stehen");
   ProbeTippe("\n");Aus1();ChatOk("ok","Gesendet.");Bildgang(.016f);Soll(chatText=="","gesendet: Feld ist leer");FeldEnde();chatMeldung="";
   yield return Seite("chat_zeile",()=>{chatWahl=1;},null);Soll(u.PruefOrt("Ausblenden",out _),"an fremder Zeile gibt es Ausblenden und Melden");
   yield return Seite("chat_melden",()=>ProbeKlick("Melden"),null);Leer();ProbeKlick("Beleidigung");t0=Aus1();Soll(t0=="{\"typ\":\"chatMelden\",\"nachricht\":1,\"grund\":\"Beleidigung\",\"text\":\"\",\"nr\":#}","Melden mit zwei Klicks: "+t0);int alt=ticketAngelegt;ChatOk("ok","Gemeldet. Ticket 16 ist angelegt.");NetzMeldung("{\"typ\":\"ticketNeu\",\"id\":16}");Soll(ticketAngelegt==alt&&!chatTicket,"Chatmeldung berührt das Ticketformular nicht");
   chatWahl=1;chatMelden=false;Bildgang(.016f);ProbeKlick("Ausblenden");t0=Aus1();Soll(t0=="{\"typ\":\"chatAusblenden\",\"figur\":21,\"an\":true,\"nr\":#}","Ausblenden: "+t0);ChatOk("ok","Du liest von dieser Person nichts mehr.");NetzMeldung(Lage(true,false,"{\"id\":21,\"name\":\"Bela\"}"));Soll(!chatZeilen.Exists(z=>z.von==21),"seine Zeilen sind weg");
   chatMeldung="";chatKanal=3;yield return Seite("chat_fluestern",()=>{chatAn="Marlen";},null);
   yield return Seite("chat_regeln",()=>{chatMeldung="";ProbeKlick("Regeln");},null);Leer();ProbeKlick("Niemand");t0=Aus1();Soll(t0=="{\"typ\":\"chatWahl\",\"fluestern\":\"niemand\",\"nr\":#}","Flüstern einstellen: "+t0);ChatOk("ok","Gespeichert.");
   chatEinstellung=false;chatKanal=0;chatMeldung="";yield return Seite("chat_tastenfeld",()=>{chatText="";chatTafel=true;},null);ProbeKlick("Groß");ProbeKlick("J");ProbeKlick("a");ProbeKlick("Leerzeichen");ProbeKlick("Danke!");Soll(chatText=="Ja Danke!","Schreiben ohne Tastatur: "+chatText);chatText="";chatTafel=false;
   yield return Seite("chat_stumm",()=>NetzMeldung(Lage(true,true)),()=>NetzMeldung(Lage(true,false)));
   yield return Seite("hud_chat",()=>{Fenster("");foreach(var z in chatZeilen)z.da=Time.unscaledTime;},null);
   Prueftaste(KeyCode.Return);Soll(fenster=="chat"&&feld=="chattext","Enter öffnet und schreibt");ProbeTippe("\n");Soll(fenster=="","leeres Enter schließt");Prueftaste(KeyCode.Return);Prueftaste(KeyCode.Escape);Soll(fenster=="","Esc schließt sofort");
   padProbe=fokusProbe=true;pad.da=pad.zuletzt=true;pad.Pruefe(0);Bildgang(.022f);pad.Pruefe(Steuergeraet.LB);Bildgang(.022f);pad.Pruefe(Steuergeraet.LB|Steuergeraet.Ansicht);Bildgang(.022f);pad.Pruefe(0);Bildgang(.022f);Bildgang(.022f);Soll(fenster=="chat"&&chatTafel&&u.fokusAn,"LB und Ansicht öffnen das Gespräch mit Tastenfeld, Fokus steht");
   yield return Seite("chat_controller",null,null);Druck1(Steuergeraet.B);Soll(fenster=="","B schließt");padProbe=fokusProbe=false;pad.da=pad.zuletzt=false;
   Leer();netz.Dispose();weltprobeLeitung=null;NetzZustandLoeschen();weltprobeTemporaer=false;Fenster("");
 }
}
}
