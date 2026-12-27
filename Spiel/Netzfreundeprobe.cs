using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Freunde, Gilde und Post prüfen: Ansichten und Klicks mit nachgestellten Antworten (Teil von --oberflaechenprobe --teil netzwelt).
public partial class Ablauf {
 IEnumerable Miteinanderseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll,Weltleitung netz){
  string letzte="";int Raus(string soll){int n=0;letzte="";while(netz.Pruefausgang(out var s))if(s.Contains(soll)){n++;letzte=s;}return n;}
  void Frei(){hilfeAus.Clear();hilfeOffen=null;hilfeTakt=0;hilfeMeldung="";netzPostAb=schmiedeFrage=Time.unscaledTime+99;netzPostFrage=false;}
  void Klick(string knopf,string soll){Raus("");Bildgang(.016f);bool ok=ProbeKlick(knopf);int n=Raus(soll);Soll(ok&&n==1,knopf+" schickt "+soll);Frei();}
  string P(int id,string name,string rolle,int stufe,bool da,string rang="")=>"{\"id\":"+id+",\"name\":\""+name+"\",\"rolle\":\""+rolle+"\",\"stufe\":"+stufe+(rang==""?"":",\"rang\":\""+rang+"\"")+",\"da\":"+(da?"true":"false")+"}";
  string F(string freunde,string anfragen,string gefragt)=>"{\"typ\":\"freunde\",\"hoechstens\":100,\"freunde\":["+freunde+"],\"anfragen\":["+anfragen+"],\"gefragt\":["+gefragt+"]}";
  string viele=string.Join(",",P(31,"Odilie","magie",3,false),P(32,"Bertram","glockenhueter",9,true),P(33,"Mirabella Schattenfels","schattenklinge",14,true),P(34,"Jorin","bogen",20,false),P(35,"Corvin Aschenwald","spielmann",11,false),P(36,"Hedda","wildhueter",7,false),P(37,"Falk","krieger",16,false),P(38,"Ilva","flutrufer",5,false));

  // ---- Freunde
  Fenster("");Frei();netzHinweis="";NetzMiteinanderLoeschen();NetzFreundeLoeschen();NetzGildeLoeschen();NetzPostLoeschen();NetzMeldung("{\"typ\":\"gruppe\",\"online\":14,\"leiter\":0,\"einladung\":0,\"von\":0,\"rest\":0,\"mitglieder\":[]}");
  Fenster("netz");netzRegister=5;Bildgang(.016f);ProbeKlick("Freunde");Bildgang(.016f);Soll(fenster=="freunde","Knopf im Register Gruppe öffnet die Freunde");
  yield return Seite("freunde_leer",()=>{NetzMeldung(F("","",""));Frei();},null);
  yield return Seite("freunde_liste",()=>{NetzMeldung(F(viele,"",""));Frei();},null);
  Soll(Freundesliste.freunde.Length==8&&Freundesliste.freunde[0].name=="Bertram"&&Freundesliste.freunde[1].da&&!Freundesliste.freunde[2].da,"wer spielt, steht oben");
  freundName="Runhild";Klick("Freundschaft anbieten","\"typ\":\"freundAnfragen\",\"name\":\"Runhild\"");
  Freundesliste.freunde=Array.FindAll(Freundesliste.freunde,p=>p.id==32);Raus("");Bildgang(.016f);Soll(ProbeKlick("Entfernen")&&Raus("freundEnde")==0&&sicherFrage=="freund32","Entfernen fragt erst nach");
  NetzMeldung(F(viele,"",""));yield return Seite("freunde_nachfrage",()=>{sicherFrage="freund32";},null);
  Prueftaste(KeyCode.Escape);Soll(fenster=="freunde"&&sicherFrage=="","Esc nimmt nur die Nachfrage zurück");sicherFrage="freund32";Klick("Ja, entfernen","\"typ\":\"freundEnde\",\"figur\":32");
  yield return Seite("freunde_anfragen",()=>{freundeReiter=1;NetzMeldung(F(viele,P(41,"Runhild","krieger",6,true)+","+P(42,"Wendelin vom Hohen Tal","flutrufer",18,false),"{\"id\":43,\"name\":\"Tamsin\"},{\"id\":44,\"name\":\"Aurelio\"}"));Frei();},null);
  Klick("Annehmen","\"figur\":42,\"ja\":true");Klick("Ablehnen","\"figur\":42,\"ja\":false");Klick("Zurückziehen","\"typ\":\"freundZurueck\",\"figur\":44");
  Fenster("");netzHinweis="";NetzMeldung("{\"typ\":\"freund\",\"id\":34,\"name\":\"Jorin\",\"da\":true}");Soll(netzHinweis.Contains("Jorin ist jetzt da"),"Freund kommt: "+netzHinweis);
  netzHinweis="";NetzMeldung(F(viele,P(45,"Sixta","magie",2,true),""));Soll(netzHinweis.Contains("Sixta möchte mit dir befreundet sein"),"neue Anfrage wird gemeldet: "+netzHinweis);netzHinweis="";NetzMeldung(F(viele,P(45,"Sixta","magie",2,true),""));Soll(netzHinweis=="","aber nur einmal");NetzMeldung(F(viele,"",""));

  // „Befreunden“ an einer Zeile im Chat: einmal schicken, bei Freunden, Gefragten und der Spielleitung ist der Knopf stumm
  NetzMeldung("{\"typ\":\"chatlage\",\"an\":true,\"fluestern\":\"alle\",\"ausgeblendet\":[],\"stumm\":false,\"tage\":30,\"laenge\":200,\"reichweite\":25.0,\"gruende\":[\"Beleidigung\",\"Werbung\"],\"jetzt\":1000}");ChatHinweisGelesen=true;
  foreach(var (id,von,wer,amt) in new[]{(701,71,"Runhild","false"),(702,32,"Bertram","false"),(703,43,"Tamsin","false"),(704,30,"Tavi","true")})NetzMeldung("{\"typ\":\"chat\",\"id\":"+id+",\"kanal\":\"umgebung\",\"von\":"+von+",\"name\":\""+wer+"\",\"an\":0,\"anName\":\"\",\"leitung\":"+amt+",\"text\":\"Kommst du mit zur Mühle?\",\"zeit\":1000}");
  NetzMeldung(F(viele,"","{\"id\":43,\"name\":\"Tamsin\"}"));
  yield return Seite("chat_befreunden",()=>{Fenster("");ChatOeffnen();FeldEnde();chatKanal=0;chatMeldung="";chatWahl=701;},null);
  Raus("");Soll(ProbeKlick("Befreunden")&&Raus("\"typ\":\"freundAnfragen\",\"name\":\"Runhild\"")==1&&ChatWartet,"Befreunden schickt genau eine Anfrage");ProbeKlick("Befreunden");Soll(Raus("freundAnfragen")==0,"und bis zur Antwort keine zweite");
  NetzMeldung("{\"typ\":\"ok\",\"nr\":"+netz.LetzteNummer+",\"text\":\"Anfrage an Runhild verschickt.\"}");Bildgang(.016f);Soll(!ChatWartet&&chatMeldung.Contains("Runhild")&&!chatSchlecht,"Antwort steht im Chat: "+chatMeldung);
  foreach(int id in new[]{702,703,704}){chatWahl=id;chatMeldung="";Bildgang(.016f);Raus("");ProbeKlick("Befreunden");Soll(Raus("freundAnfragen")==0,"Knopf stumm bei Zeile "+id);}
  Fenster("");ChatLoeschen();chatZeilen.Clear();chatWahl=0;NetzMeldung(F(viele,"",""));

  // ---- Gilde
  string G(int id,string name,string rang,string mitglieder,string eingeladen,string rufe)=>"{\"typ\":\"gilde\",\"id\":"+id+",\"name\":\""+name+"\",\"rang\":\""+rang+"\",\"hoechstens\":100,\"mitglieder\":["+mitglieder+"],\"eingeladen\":["+eingeladen+"],\"einladungen\":["+rufe+"],\"raenge\":[\"mitglied\",\"vertretung\",\"leitung\"]}";
  int ich=netz.Selbst;string Leute(string meiner)=>string.Join(",",P(ich,"Runa","flutrufer",5,true,meiner),P(32,"Bertram","glockenhueter",9,true,meiner=="leitung"?"vertretung":"leitung"),P(33,"Mirabella Schattenfels","schattenklinge",14,false,"mitglied"),P(51,"Anselm","krieger",4,true,"mitglied"),P(52,"Quirina","magie",12,false,"mitglied"),P(53,"Leberecht","bogen",8,false,"mitglied"),P(54,"Ottokar","spielmann",10,true,"mitglied"));
  Fenster("netz");netzRegister=5;Bildgang(.016f);ProbeKlick("Gilde");Bildgang(.016f);Soll(fenster=="gilde","Knopf öffnet die Gilde");
  yield return Seite("gilde_ohne",()=>{NetzMeldung(G(0,"","","","","{\"gilde\":3,\"name\":\"Die Glockenwacht\",\"von\":32,\"vonName\":\"Bertram\"},{\"gilde\":4,\"name\":\"Funkenzunft\",\"von\":33,\"vonName\":\"Mirabella Schattenfels\"}"));gildenName="Aschenrose";nameText="Aschenrose";nameAntwort=new NameAntwort{name="Aschenrose",frei=true};Frei();},null);
  Klick("Gründen","\"typ\":\"gildeGruenden\",\"name\":\"Aschenrose\"");Klick("Beitreten","\"gilde\":4,\"ja\":true");
  yield return Seite("gilde_name_vergeben",()=>{NetzMeldung(G(0,"","","","",""));gildenName="Glockenwacht";nameText="Glockenwacht";nameAntwort=new NameAntwort{name="Glockenwacht",frei=false,grund="Eine Gilde mit diesem oder einem sehr ähnlichen Namen besteht schon."};Frei();},null);
  Raus("");ProbeKlick("Gründen");Soll(Raus("gildeGruenden")==0,"vergebener Name geht nicht hinaus");
  yield return Seite("gilde_mitglied",()=>{NetzMeldung(G(3,"Die Glockenwacht","mitglied",Leute("mitglied"),"",""));gildenWahl=51;Frei();},null);
  Bildgang(.016f);Soll(!u.Steht("Entlassen")&&!u.Steht("Einladen"),"Mitglieder sehen keine Knöpfe der Leitung");
  yield return Seite("gilde_leitung",()=>{NetzMeldung(G(3,"Die Glockenwacht","leitung",Leute("leitung"),"{\"id\":61,\"name\":\"Tamsin\"},{\"id\":62,\"name\":\"Aurelio\"}",""));gildenWahl=33;Frei();},null);
  Klick("Zur Vertretung machen","\"figur\":33,\"rang\":\"vertretung\"");gildenWahl=33;Bildgang(.016f);ProbeKlick("Leitung übergeben");yield return Seite("gilde_uebergeben",null,null);Klick("Ja, übergeben","\"figur\":33,\"rang\":\"leitung\"");
  gildenWahl=33;Bildgang(.016f);ProbeKlick("Entlassen");Klick("Ja, entlassen","\"typ\":\"gildeEntlassen\",\"figur\":33");
  yield return Seite("gilde_einladen",()=>{gildenReiter=1;Frei();},null);ProbeKlick("Odilie");Soll(gildenGast=="Odilie","Freund mit einem Klick gewählt");Klick("Einladen","\"typ\":\"gildeEinladen\",\"name\":\"Odilie\"");
  yield return Seite("gilde_austritt",()=>{gildenReiter=2;Frei();},null);Raus("");ProbeKlick("Gilde verlassen");Soll(sicherFrage=="","die Leitung kann nicht einfach gehen");
  Raus("");ProbeKlick("Endgültig auflösen");Soll(Raus("gildeAufloesen")==0,"Auflösen verlangt den Namen");gildenEnde="Die Glockenwacht";Klick("Endgültig auflösen","\"typ\":\"gildeAufloesen\",\"name\":\"Die Glockenwacht\"");

  // ---- Post
  string S(int id,string art,string von,string betreff,string text,string waren,string stuecke,int gold,long an,long frist,bool gelesen,bool geholt)=>"{\"id\":"+id+",\"art\":\""+art+"\",\"von\":3,\"vonName\":\""+von+"\",\"an\":7,\"betreff\":\""+betreff+"\",\"text\":\""+text+"\",\"waren\":["+waren+"],\"stuecke\":["+stuecke+"],\"gold\":"+gold+",\"zustellung\":"+an+",\"frist\":"+frist+",\"danach\":\""+(art=="paket"?"zurueck":"")+"\",\"gelesen\":"+(gelesen?"true":"false")+",\"abgeholt\":"+(geholt?"true":"false")+"}";
  string lang="Ich war gestern am Stauwerk und habe dir das Holz mitgebracht, das dir noch fehlt.\\n\\nDer Steg ist wieder frei, aber hinter der Mühle steht das Wasser hoch. Geh lieber außen herum.\\n\\nWenn du am Abend Zeit hast, komm ans Feuer. Bertram will vom Glockenturm erzählen, und Mirabella bringt Brot mit. Sag auch Hedda Bescheid, ich habe sie nicht erreicht.\\n\\nPass auf dich auf.";
  string sendungen=string.Join(",",S(9,"paket","Mirabella Schattenfels","Holz vom Stauwerk",lang,"{\"ware\":\"holz\",\"name\":\"Holz\",\"menge\":4}","{\"id\":71,\"name\":\"Glutreif\",\"gegenstandsstufe\":62}",7,999000,3500000,true,false),S(8,"brief","Bertram","Treffen am Feuer","Heute Abend?","","",0,998000,0,true,false),S(7,"auktion","Auktionshaus","Verkauft: Holz","","","",25,997000,0,false,false),S(10,"paket","Jorin","Korn für den Winter","","","",0,1002400,0,false,false));
  string Fach(bool stelle,string ausgang)=>"{\"typ\":\"post\",\"jetzt\":1000000,\"ungelesen\":1,\"porto\":1,\"stelle\":"+(stelle?"true":"false")+",\"ausgang\":["+ausgang+"],\"sendungen\":["+sendungen+"]}";
  NetzMeldung("{\"typ\":\"stand\",\"id\":"+ich+",\"ort\":1,\"gold\":40,\"stufe\":5,\"last\":31,\"kapazitaet\":72,\"bestand\":[{\"ware\":\"holz\",\"menge\":12},{\"ware\":\"stein\",\"menge\":3},{\"ware\":\"korn\",\"menge\":8},{\"ware\":\"trank\",\"menge\":2}]}");
  Fenster("netz");netzRegister=0;Bildgang(.016f);ProbeKlick("Post");Bildgang(.016f);Bildgang(.016f);Soll(fenster=="netzpost"&&Raus("\"typ\":\"post\"")==1,"Register Post öffnet das Fenster und fragt einmal");Frei();
  yield return Seite("netzpost_eingang",()=>{NetzMeldung(Fach(true,""));netzPostWahl=9;Frei();},null);Klick("Abholen","\"typ\":\"postHolen\",\"sendung\":9");Klick("Zurückschicken","\"typ\":\"postZurueck\",\"sendung\":9");
  yield return Seite("netzpost_brief",()=>{netzPostWahl=8;Frei();},null);Klick("Löschen","\"typ\":\"postLoeschen\",\"sendung\":8");
  yield return Seite("netzpost_leer_schreiben",()=>{netzPostArt=1;Frei();},null);
  yield return Seite("netzpost_paket",()=>{netzPostText[0]="Bertram";netzPostText[1]="Für die Schmiede";netzPostText[2]="Damit du weitermachen kannst.\nBring mir den Rest zurück.";netzPostMengen[0]=4;netzPostMengen[2]=2;netzPostGold="10";Frei();},null);
  schmiedeStand=new SchmiedeStand{stuecke=new[]{new SchmiedeStueck{id=71,name="Glutreif",guete=2,gegenstandsstufe=62,stufe=3,bild=new Fund{id=71,set=1,slot=1,rank=2,level=3}},new SchmiedeStueck{id=72,name="Nachtseide",guete=3,gegenstandsstufe=74,stufe=4,gesperrt=true,bild=new Fund{id=72,set=2,slot=0,rank=3,level=4}}}};
  yield return Seite("netzpost_stuecke",()=>{netzPostStuecke=true;netzPostStueck.Add(71);Frei();},null);
  Klick("Paket abschicken","\"typ\":\"postSenden\"");NetzPostSenden();Raus("postSenden");Soll(letzte.Contains("\"waren\":[\"holz\",\"korn\"],\"mengen\":[4,2],\"stuecke\":[71]")&&letzte.Contains("\"gold\":10"),"Paket wie gewählt: "+letzte);Frei();
  yield return Seite("netzpost_kein_markt",()=>{NetzMeldung(Fach(false,""));netzPostStuecke=false;Frei();},null);Raus("");ProbeKlick("Paket abschicken");Soll(Raus("postSenden")==0,"fern vom Markt geht kein Paket");
  yield return Seite("netzpost_ausgang",()=>{netzPostArt=2;NetzMeldung(Fach(true,"{\"id\":12,\"an\":\"Bertram\",\"betreff\":\"Für die Schmiede\",\"zustellung\":1002000,\"frist\":3600000},{\"id\":11,\"an\":\"Hedda\",\"betreff\":\"Dein Seil\",\"zustellung\":999000,\"frist\":3500000}"));Frei();},null);
  // Alter Server: keine Felder für Ausgang und Anhanglisten
  NetzPostVerschickt();netzPostArt=1;NetzMeldung(Fach(true,"").Replace(",\"ausgang\":[]",""));netzPostText[1]="x";netzPostMengen[0]=2;netzPostText[0]="Bertram";Bildgang(.016f);Raus("");NetzPostSenden();Raus("postSenden");Soll(letzte.Contains("\"ware\":\"holz\",\"menge\":2")&&!letzte.Contains("mengen")&&!u.Steht("Verschickt"),"ohne neue Felder das alte Format: "+letzte);Frei();
  Fenster("freunde");NetzMeldung(F(P(32,"Bertram","glockenhueter",9,true),"",""));freundeReiter=0;Bildgang(.016f);ProbeKlick("Brief");Soll(fenster=="netzpost"&&netzPostArt==1&&netzPostText[0]=="Bertram","Brief an einen Freund: Name steht schon da");
  Fenster("");NetzMiteinanderLoeschen();NetzFreundeLoeschen();NetzGildeLoeschen();NetzPostLoeschen();NetzGruppeLoeschen();schmiedeStand=null;nameAntwort=null;nameText="";Frei();netzHinweis="";netzPostFrage=false;netzRegister=0;Raus("");
 }
}
}
