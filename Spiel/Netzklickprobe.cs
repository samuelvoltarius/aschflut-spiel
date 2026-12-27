using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Freunde und Gilde mit Klicks in den Fenstern gegen den echten Server: --muehlennetzprobe --teil freunde --klick, Gegenüber Server/miteinanderprobe.py.
// Jeder eigene Befehl geht über Knopf und Textfeld, was die anderen tun, bestellt Tat("amelie-ja") über Dateien.
public partial class Ablauf {
 IEnumerator Netzklicklauf(Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll,Action<string> Datei){
  string ordner=System.IO.Path.GetDirectoryName(Arg("--hilfekarte"));int klicks=0;
  bool Ruhe()=>hilfeOffen==null&&hilfeAus.Count==0&&!ChatWartet;
  NetzBekannter In(NetzBekannter[] l,string n)=>l==null?null:Array.Find(l,p=>p.name==n);
  NetzBekannter Freund(string n)=>In(Freundesliste?.freunde,n);NetzBekannter Glied(string n)=>In(Gildenliste?.mitglieder,n);
  // Klickt, wartet auf die Antwort und das Ergebnis und hält auf Wunsch das Bild fest.
  IEnumerator Klick(string knopf,Func<bool> dann,string was,string bild=null){
   yield return Warte(Ruhe,15);bool ok=ProbeKlick(knopf);klicks++;yield return Warte(()=>Ruhe()&&dann(),20);
   Soll(ok&&dann(),"Klick „"+knopf+"“: "+was+(ok?"":" · Knopf fehlt")+(hilfeMeldung!=""?" · "+hilfeMeldung:""));if(bild!=null)yield return Beleg("klick_"+bild);
  }
  IEnumerator Tat(string name,Func<bool> dann=null,string was=""){
   Datei(name);string fertig=System.IO.Path.Combine(ordner,name+".fertig"),satz="";yield return Warte(()=>System.IO.File.Exists(fertig),25);
   if(System.IO.File.Exists(fertig))satz=System.IO.File.ReadAllText(fertig);Soll(satz.StartsWith("ok"),"Gegenüber "+name+": "+(satz==""?"keine Antwort":satz));
   if(dann!=null){yield return Warte(dann,15);Soll(dann(),was);}
  }
  void Schreib(string platzhalter,Func<string> stand,string text){Bildgang(.016f);bool ok=ProbeKlick(platzhalter);if(ok)ProbeTippe(text);Bildgang(.016f);Soll(ok&&stand()==text,"getippt in „"+platzhalter+"“: "+stand());}
  string Gaeste(){int n=Gildenliste.eingeladen.Length;return "Einladen"+(n>0?" · "+n+" offen":"");}
  string Anfragen(){int n=FreundeOffen;return "Anfragen"+(n>0?" · "+n:"");}

  // ---- Freunde
  yield return Warte(()=>Freundesliste!=null&&Gildenliste!=null&&!Gildenliste.Drin,40);
  yield return Tat("amelie-fragt",()=>FreundeOffen==1,"Amelies Anfrage ist da");yield return Tat("dario-fragt",()=>FreundeOffen==2,"Darios Anfrage ist da");
  Fenster("netz");netzRegister=5;yield return Klick("Freunde · 2",()=>fenster=="freunde"&&freundeReiter==1,"das Fenster zeigt gleich die Anfragen","anfragen");
  // Die Knöpfe stehen in jeder Zeile gleich; getroffen wird die letzte, also Reihenfolge des Servers beachten.
  bool darioUnten=Freundesliste.anfragen[1].name=="Dario";string erst=darioUnten?"Ablehnen":"Annehmen",dann2=darioUnten?"Annehmen":"Ablehnen";
  yield return Klick(erst,()=>FreundeOffen==1,"erste Anfrage beantwortet");yield return Klick(dann2,()=>FreundeOffen==0,"zweite Anfrage beantwortet");
  Soll(Freund("Amelie")!=null&&Freund("Dario")==null,"Amelie angenommen, Dario abgelehnt");
  yield return Klick("Freunde",()=>freundeReiter==0,"zurück zur Liste");
  Schreib("Name der Figur",()=>freundName,"Amelie");yield return Klick("Freundschaft anbieten",()=>hilfeSchlecht,"zweimal geht nicht","doppelt");
  freundName="";Schreib("Name der Figur",()=>freundName,"Gerda");yield return Klick("Freundschaft anbieten",()=>In(Freundesliste.gefragt,"Gerda")!=null&&freundName=="","auch an Abgemeldete, das Feld ist wieder leer");
  yield return Klick(Anfragen(),()=>freundeReiter==1,"Reiter Anfragen","gefragt");yield return Klick("Zurückziehen",()=>Freundesliste.gefragt.Length==0,"Anfrage zurückgezogen");

  // „Befreunden“ im Chat: Zeile anwählen, klicken, Zusage abwarten.
  int cora=0,amelie=Freund("Amelie")?.id??0;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.name=="Cora")cora=n.id;Soll(cora>0&&ChatDa,"Cora steht in der Nähe, der Chat ist an");
  yield return Tat("cora-redet",()=>chatZeilen.Exists(z=>z.von==cora),"Coras Zeile ist da");int zeile=chatZeilen.Find(z=>z.von==cora)?.id??0;
  ChatHinweisGelesen=true;Fenster("");ChatOeffnen();FeldEnde();chatKanal=0;chatWahl=zeile;Bildgang(.016f);yield return Beleg("klick_befreunden");
  yield return Klick("Befreunden",()=>!chatSchlecht&&NetzFreundGefragt(cora),"Anfrage ist beim Server");Soll(chatMeldung!="","Antwort steht im Chat: "+chatMeldung);
  chatWahl=zeile;Bildgang(.016f);int nr=weltprobeLeitung.LetzteNummer;ProbeKlick("Befreunden");Soll(!ChatWartet&&weltprobeLeitung.LetzteNummer==nr,"solange gefragt ist, bleibt der Knopf stumm");
  yield return Tat("cora-ja",()=>NetzIstFreund(cora),"Cora sagt zu");nr=weltprobeLeitung.LetzteNummer;chatWahl=zeile;Bildgang(.016f);ProbeKlick("Befreunden");Soll(!ChatWartet&&weltprobeLeitung.LetzteNummer==nr,"bei Freunden auch");Fenster("");
  yield return Tat("cora-geht",()=>Freund("Cora")?.da==false,"Cora ist abgemeldet");
  NetzFreundeOeffnen();Bildgang(.016f);yield return Beleg("klick_freunde");Soll(Freundesliste.freunde[Freundesliste.freunde.Length-1].name=="Cora","Abgemeldete stehen unten");
  yield return Klick("Entfernen",()=>sicherFrage=="freund"+cora,"fragt erst nach","entfernen");yield return Klick("Ja, entfernen",()=>Freund("Cora")==null&&Freund("Amelie")!=null,"nur diese Freundschaft ist beendet");
  yield return Tat("cora-kommt");

  // ---- Eigene Gilde
  Fenster("netz");netzRegister=5;yield return Klick("Gilde",()=>fenster=="gilde"&&!Gildenliste.Drin,"noch keine Gilde");
  Schreib("Name der Gilde",()=>gildenName,"Abendwacht");yield return Warte(()=>NamePruefen("Abendwacht","gilde")=="",15);yield return Beleg("klick_gilde_name");
  yield return Klick("Gründen",()=>Gildenliste.Leitet&&Gildenliste.name=="Abendwacht","gegründet");
  yield return Klick("Einladen",()=>gildenReiter==1,"Reiter Einladen");
  yield return Klick("Amelie",()=>gildenGast=="Amelie","Freund mit einem Klick gewählt","gilde_einladen");yield return Klick("Einladen",()=>In(Gildenliste.eingeladen,"Amelie")!=null,"Amelie eingeladen");
  foreach(string gast in new[]{"Dario","Cora"}){gildenGast="";string g=gast;Schreib("Name der Figur",()=>gildenGast,g);yield return Klick("Einladen",()=>In(Gildenliste.eingeladen,g)!=null,g+" eingeladen");}
  yield return Beleg("klick_gilde_gaeste");
  yield return Tat("amelie-beitritt",()=>Glied("Amelie")!=null,"Amelie ist dabei");yield return Tat("dario-beitritt",()=>Glied("Dario")!=null,"Dario ist dabei");
  yield return Tat("cora-lehntab");Soll(In(Gildenliste.eingeladen,"Cora")!=null,"von Coras Absage erfährt die Gilde nichts");
  yield return Klick("Mitglieder",()=>gildenReiter==0,"Reiter Mitglieder");
  yield return Klick("Dario",()=>gildenWahl==Glied("Dario").id,"Zeile gewählt","gilde_mitglied");yield return Klick("Entlassen",()=>sicherFrage=="entlassen","fragt erst nach");yield return Klick("Ja, entlassen",()=>Glied("Dario")==null&&Glied("Amelie")!=null,"nur Dario ist entlassen");
  yield return Klick("Amelie",()=>gildenWahl==amelie,"Zeile gewählt");yield return Klick("Zur Vertretung machen",()=>Glied("Amelie")?.rang=="vertretung","befördert");yield return Klick("Zum Mitglied machen",()=>Glied("Amelie")?.rang=="mitglied","zurückgestuft");
  // Der Name am Schild, wie ihn andere sehen
  Fenster("");StartKamera();for(int i=0;i<120;i++){Bildgang(.016f);yield return null;}NetzFigur sie=null;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.id==amelie)sie=n;Soll(sie!=null&&NetzGildenschild(sie)=="Abendwacht","Amelies Schild trägt die Gilde: "+sie?.gilde);yield return Beleg("klick_schild");
  NetzGildeOeffnen();gildenWahl=amelie;Bildgang(.016f);yield return Klick("Leitung übergeben",()=>sicherFrage=="leitung","fragt erst nach","gilde_uebergeben");yield return Klick("Ja, übergeben",()=>Glied("Amelie")?.rang=="leitung"&&Gildenliste.rang=="vertretung","Amelie leitet, Bela vertritt");
  yield return Tat("amelie-stuftzurueck",()=>Gildenliste.rang=="mitglied","Bela ist einfaches Mitglied");Bildgang(.016f);Bildgang(.016f);Soll(!u.Steht("Einladen")&&!u.Steht("Entlassen")&&!u.Steht("Leitung übergeben"),"die Knöpfe der Leitung sind weg");yield return Beleg("klick_gilde_einfach");
  yield return Klick("Verlassen",()=>gildenReiter==1,"Reiter Verlassen");yield return Klick("Gilde verlassen",()=>sicherFrage=="austritt","fragt erst nach");yield return Klick("Ja, austreten",()=>!Gildenliste.Drin,"ausgetreten");

  // ---- Von anderen eingeladen und entlassen
  yield return Tat("cora-gruendet");yield return Tat("cora-laedt",()=>GildenOffen==1,"Coras Einladung ist da");yield return Beleg("klick_gilde_ruf");
  yield return Klick("Beitreten",()=>Gildenliste.Drin&&Gildenliste.name=="Uferbund"&&Gildenliste.rang=="mitglied","beigetreten","gilde_neu");
  yield return Tat("cora-entlaesst",()=>!Gildenliste.Drin,"entlassen, das Fenster zeigt wieder die Gründung");Bildgang(.016f);Bildgang(.016f);Soll(u.Steht("Eine Gilde gründen"),"Ansicht ohne Gilde");
  yield return Tat("cora-laedt.2",()=>GildenOffen==1,"zweite Einladung");yield return Klick("Ablehnen",()=>GildenOffen==0&&!Gildenliste.Drin,"abgelehnt");

  // ---- Gründen geht einmal am Tag, Auflösen verlangt den Namen
  gildenName="";Schreib("Name der Gilde",()=>gildenName,"Nebelhorn");yield return Warte(()=>NamePruefen("Nebelhorn","gilde")=="",15);
  yield return Klick("Gründen",()=>hilfeSchlecht&&!Gildenliste.Drin,"am selben Tag geht es nicht","gilde_zu_frueh");yield return Tat("tag");
  yield return Klick("Gründen",()=>Gildenliste.Leitet&&Gildenliste.name=="Nebelhorn","am nächsten Tag schon");yield return Klick("Verlassen",()=>gildenReiter==2,"Reiter Verlassen");
  Schreib("Name der Gilde",()=>gildenEnde,"Nebelhor");nr=weltprobeLeitung.LetzteNummer;ProbeKlick("Endgültig auflösen");Soll(Ruhe()&&Gildenliste.Drin,"falsch geschrieben bleibt der Knopf stumm");
  gildenEnde="";Schreib("Name der Gilde",()=>gildenEnde,"Nebelhorn");yield return Beleg("klick_gilde_ende");yield return Klick("Endgültig auflösen",()=>!Gildenliste.Drin,"aufgelöst");
  yield return Tat("lage");Fenster("");Log("Klicks in den Fenstern: "+klicks);
 }
}
}
