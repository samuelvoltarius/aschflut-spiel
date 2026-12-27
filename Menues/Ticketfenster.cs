using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Hilfe und Tickets für alle Spieler. Erreichbar über Pause, in der gemeinsamen Welt über F7.
public partial class Ablauf {
 bool ticketNeuAn,ticketMitBild;int ticketArt=-1;string ticketText="",ticketBezug="",ticketAntwort="";bool bildGross;
 string HilfeSeite=>fenster=="tickets"?"T"+ticketNeuAn+bildGross+(ticketOffen?.id??0):fenster=="nachschmieden"?"N"+(schmiedeWeg>0):fenster=="gruppensuche"?"G"+suchReiter+(suchLage?.meins!=null):fenster=="freunde"?"F"+freundeReiter+sicherFrage:fenster=="gilde"?"I"+(Gildenliste?.id??0)+gildenReiter+sicherFrage:fenster=="netzpost"?"P"+netzPostArt+netzPostStuecke:fenster=="chat"?"C"+chatEinstellung+chatTafel+ChatHinweisGelesen:fenster=="leitung"?"L"+leitReiter+leitWas+leitFigur+bildGross+(leitTicket?.id??0):"";
 static readonly string[] TicketArten={"Feststecken","Fehler","Gegenstand verloren","Spieler melden","Konto","Sonstiges"};
 string[] ArtenVomServer=>ticketListe?.arten!=null&&ticketListe.arten.Length>0&&ticketListe.arten.Length<=9?ticketListe.arten:TicketArten;
 // Zwei Knöpfe in der Kopfzeile der gemeinsamen Welt; Verwaltung nur, wenn der Server den Dienst gemeldet hat
 void NetzHilfeKnoepfe(float rechts,float y){
   if(u.Knopf("Hilfe und Tickets",rechts-172,y,172,32,false,true,1,14))TicketsOeffnen();
   if(ChatDa&&u.Knopf("Chat",rechts-252,y,72,32,false,true,1,14))ChatOeffnen();
   if(ImDienst&&u.Knopf("Verwaltung",rechts-388,y,128,32,true,true,1,14))LeitungOeffnen();
 }
 void TicketsOeffnen(){Fenster("tickets");hilfeMeldung="";bildGross=false;if(WeltprobeAktiv&&weltprobeLeitung.Bereit)TicketsLaden();}
 void HilfeZurueck(){
   if(hilfe){hilfe=false;return;}
   if(fenster=="muehlenkunde"||fenster=="netzaushang"||fenster=="netzgeschichte"||fenster=="netztier"||fenster=="klassenweg"&&wegVomLehrer){Fenster("");return;}
   if(sicherFrage!=""&&(fenster=="freunde"||fenster=="gilde")){sicherFrage="";return;}
   if(bildGross){bildGross=false;return;}
   if(fenster=="leitung"&&leitWas!=""){leitWas="";return;}
   if(fenster=="nachschmieden"&&schmiedeWeg>0){schmiedeWeg=0;return;}
   Fenster(WeltprobeAktiv?"netz":"pause");
 }
 // In diesen Fenstern gelten nur Esc und F7; sonst liefe Geschriebenes in die Kurztasten.
 bool HilfeEingaenge(){
   if(fenster!="tickets"&&fenster!="leitung"&&fenster!="webcode"&&fenster!="chat"&&fenster!="nachschmieden"&&fenster!="muehlenkunde"&&fenster!="gruppensuche"&&fenster!="klassenweg"&&fenster!="netzaushang"&&fenster!="netzgeschichte"&&fenster!="netztier"&&fenster!="freunde"&&fenster!="gilde"&&fenster!="netzpost")return false;
   if(WeltprobeAktiv&&!NetzFokus())return true;
   if(Gedrueckt(KeyCode.Escape)){if(fenster=="chat")ChatZurueck();else if(FeldAktiv)FeldEnde();else HilfeZurueck();}
   else if(!FeldAktiv&&WeltprobeAktiv&&Gedrueckt(KeyCode.F7))Fenster("");
   return true;
 }
 static string Wann(long zeit,long jetzt){
   if(zeit<=0)return "";
   long her=jetzt-zeit;if(jetzt>0&&her<60)return "gerade eben";if(jetzt>0&&her<3600)return "vor "+her/60+" min";
   return DateTimeOffset.FromUnixTimeSeconds(zeit).LocalDateTime.ToString("dd.MM. HH:mm");
 }
 static int StandFarbe(string s)=>s=="erledigt"?Grau:s=="in Arbeit"?Wasser:Gold;
 void HilfeFuss(float x,float y,float b){
   string t=ticketBildAn>0?"Bild wird gesendet · "+ticketBildStueck+" von "+ticketBildVon:hilfeMeldung!=""?hilfeMeldung:hilfeOffen!=null?"Einen Augenblick …":"";
   if(t!="")u.Absatz((hilfeSchlecht&&ticketBildAn==0&&hilfeMeldung!=""?"! ":"")+t.Replace('\n',' '),x,y,b,14,hilfeSchlecht&&ticketBildAn==0&&hilfeMeldung!=""?Stil.Schlecht:Stil.Gut,1,1.3f);
 }
 void RolleMitStick(string name){
   float w=pad.da&&pad.rechts!=default?-pad.rechts.y*900*Min(Time.unscaledDeltaTime,.05f):0;
   if(!FeldAktiv){if(Gedrueckt(KeyCode.PageDown))w+=160;if(Gedrueckt(KeyCode.PageUp))w-=160;}
   u.RolleSchieben(name,w);
 }
 // Verlauf eines Tickets; das Team sieht zusätzlich interne Notizen
 void TicketVerlauf(string name,TicketGanz t,float x,float y,float b,float h){
   u.Mulde(x,y,b,h);RolleMitStick(name);
   float yy=u.Rolle(name,x+4,y+4,b-14,h-8)+8,zeile=15*u.textSkala*1.42f;
   for(int i=0;i<t.verlauf.Length;i++){
     var v=t.verlauf[i];if(v==null)continue;string text=HilfeText(v.text,3000);int n=u.Zeilen(text,b-52,15);
     string wer=v.intern?"Interne Notiz · nur für das Team":v.team?"Spielleitung":t.team?NetzText(string.IsNullOrEmpty(t.name)?"Spieler":t.name):"Du";
     int farbe=v.intern?Stil.Warnung:v.team?Wasser:Gold;float hoch=28+n*zeile+10;
     u.Grund(x+14,yy,3,hoch-8,farbe,.8f);u.Wort(wer,x+26,yy+10,14,farbe,1,0,0,1,b-190);u.Wort(Wann(v.zeit,ServerJetzt),x+b-26,yy+10,13,Grau,0,2);
     u.Absatz(text,x+26,yy+28+zeile*.4f,b-52,15,Elfen,0,1.42f);yy+=hoch+6;
   }
   u.RollEnde(yy);
 }
 bool TicketZeileZeichnen(TicketKurz t,float x,float y,float b,bool wahl,bool team){
   bool an=u.Zeile(x,y,b,58,wahl);
   u.Wort(NetzMeldungsText(t.art),x+14,y+19,16,Elfen,1,0,0,1,b-118);u.Wort(t.stand,x+b-12,y+19,13,StandFarbe(t.stand),1,2);
   string zwei=team?(string.IsNullOrEmpty(t.name)?"Website":NetzText(t.name))+(string.IsNullOrEmpty(t.anfang)?"":" · "+NetzMeldungsText(t.anfang)):"Nr. "+t.id+(string.IsNullOrEmpty(t.bezug)?"":" · "+NetzMeldungsText(t.bezug));
   string wann=Wann(t.geaendert,ServerJetzt);float lang=b-46-(t.neu&&!team?u.Breite("Antwort",13,1)+20:u.Breite(wann,13));string kurz=zwei;while(kurz.Length>8&&u.Breite(kurz,13)>lang)kurz=kurz.Substring(0,kurz.Length-2);if(kurz!=zwei)kurz=kurz.TrimEnd()+"…";
   u.Wort(kurz,x+14,y+41,13,Text);
   if(t.neu&&!team){u.Raute(x+b-22-u.Breite("Antwort",13,1),y+41,4,Gold,1,true);u.Wort("Antwort",x+b-12,y+41,13,Gold,1,2);}
   else u.Wort(wann,x+b-12,y+41,13,Grau,0,2);
   return an;
 }
 void BildGross(float x,float y,float b,float h){
   if(bildFremd){float m=Min(b/bildFremd.width,(h-52)/bildFremd.height),bb=bildFremd.width*m,hh=bildFremd.height*m;u.Ausschnitt(bildFremd,x+(b-bb)*.5f,y,bb,hh,new Rect(0,0,1,1));u.Rahmen(x+(b-bb)*.5f,y,bb,hh,Stil.Bronze);}
   else u.Wort(bildTicket>0?"Bild wird geladen …":"Kein Bild vorhanden.",x+b*.5f,y+h*.4f,16,Text,0,1);
   if(u.Knopf("Zurück zum Ticket",x+b*.5f-110,y+h-40,220,40,true))bildGross=false;
 }
 void TicketSeite(){
   bool netz=WeltprobeAktiv&&weltprobeLeitung.Bereit;const float B=980;float H=netz?690:400;float x=Platte("Gemeinsame Welt","Hilfe und Tickets",B,H,out var y)+32;y+=122;float b=B-64,h=H-122-70;
   if(!netz){TicketOhneNetz(x,y,b);return;}
   if(bildGross){BildGross(x,y,b,h+40);return;}
   const float L=300;
   if(u.Knopf("Neues Ticket",x,y,L,42,ticketNeuAn||ticketListe?.tickets!=null&&ticketListe.tickets.Length==0)){ticketNeuAn=true;ticketOffen=null;hilfeMeldung="";}
   var liste=ticketListe?.tickets;
   if(liste==null)u.Wort("Deine Tickets werden geladen …",x,y+72,14,Grau,0,0,0,1,L);
   else if(liste.Length==0)u.Absatz("Du hast noch kein Ticket geschrieben.",x,y+72,L,14,Grau);
   else{
     float yy=u.Rolle("tickets",x,y+52,L-8,h-52)+1;
     foreach(var t in liste){if(TicketZeileZeichnen(t,x+1,yy,L-12,!ticketNeuAn&&ticketOffen?.id==t.id,false)&&HilfeFrei){ticketNeuAn=false;hilfeMeldung="";ticketAntwort="";FremdbildWeg();TicketLaden(t.id,false);if(t.neu)TicketsLaden();}yy+=64;}
     u.RollEnde(yy);
   }
   float rx=x+L+24,rb=b-L-24;
   if(ticketNeuAn)TicketFormular(rx,y,rb,h);
   else if(ticketOffen!=null)TicketOffen(rx,y,rb,h);
   else{
     u.Wort("Wir helfen dir weiter",rx,y+16,21,Gold,3);u.Trenner(rx,y+36,rb);
     u.Absatz("Hängst du fest, ist etwas kaputt oder fehlt dir ein Gegenstand? Schreib ein Ticket. Figur, Ort und Spielversion schickt das Spiel mit, ein Bild nur, wenn du es einschaltest.\n\nDie Antwort steht hier und auf der Website. Du bekommst dann auch einen Brief.",rx,y+62,rb,16,Text);
   }
   HilfeFuss(x,y+h+16,b);
 }
 void TicketOhneNetz(float x,float y,float b){
   u.Wort("Du spielst gerade allein",x,y+16,21,Gold,3);u.Trenner(x,y+36,b);
   float yy=u.Absatz("Tickets gehören zur gemeinsamen Welt. Dort schreibst du sie hier im Spiel oder auf der Website, und die Antworten stehen an beiden Stellen.\n\nDein Spielstand der Einzelreise liegt nur auf diesem Rechner. Die Spielleitung kann ihn weder sehen noch ändern.",x,y+62,b,16,Text)+16;
   if(u.Knopf("Steuerung ansehen",x,yy,280,46))hilfe=true;
   if(u.Knopf("Zurück",x+296,yy,200,46,true))HilfeZurueck();
 }
 void TicketFormular(float x,float y,float b,float h){
   var arten=ArtenVomServer;u.Wort("Worum geht es?",x,y+10,16,Gold,1);
   float g=(b-16)/3;
   for(int i=0;i<arten.Length;i++)if(u.Knopf(NetzMeldungsText(arten[i]),x+i%3*(g+8),y+26+i/3*42,g,36,ticketArt==i,true,1,14))ticketArt=i;
   float yy=y+26+(arten.Length+2)/3*42+4;string art=ticketArt>=0&&ticketArt<arten.Length?arten[ticketArt]:"";
   Textfeld("ticketbezug",ref ticketBezug,x,yy,b,36,120,art=="Spieler melden"?"Name der Person":art=="Gegenstand verloren"?"Welcher Gegenstand?":"Stichwort, darf leer bleiben");yy+=44;
   float th=h-(yy-y)-150;
   Textfeld("tickettext",ref ticketText,x,yy,b,th,1000,"Was ist passiert? Beschreib es in ein, zwei Sätzen.",true);yy+=th+14;
   int lang=ticketText.Trim().Length;u.Wort(lang<20?"Noch mindestens "+(20-lang)+" Zeichen":ticketText.Length+" von 1000 Zeichen",x+b,yy,13,Grau,0,2);
   yy+=14;bool mit=u.Schalter("Bild dieser Stelle mitschicken",x+6,yy,b-(ticketBildSchau?150:12),ticketMitBild);
   if(mit!=ticketMitBild){ticketMitBild=mit;if(!mit)TicketBildWeg();else if(!TicketBildAufnehmen()){ticketMitBild=false;HilfeSage("Das Bild ließ sich nicht aufnehmen.",true);}}
   if(ticketBildSchau){u.Ausschnitt(ticketBildSchau,x+b-128,yy,128,72,new Rect(0,0,1,1));u.Rahmen(x+b-128,yy,128,72,Stil.Bronze);}
   u.Wort(ticketMitBild?"So sieht es die Spielleitung, ohne Anzeige und Fenster.":"Ohne Bild gehen nur Figur, Ort und Version mit.",x,yy+52,13,Grau,0,0,0,1,b-150);
   bool gut=art!=""&&lang>=20&&HilfeFrei&&ticketBildAn==0;
   if(u.Knopf(art==""?"Erst wählen, worum es geht":"Ticket abschicken",x,yy+78,b,44,true,gut))TicketAbschicken(art,ticketBezug,ticketText);
 }
 void TicketKopf(TicketGanz t,float x,float y,float b){
   u.Wort("Ticket "+t.id+" · "+NetzMeldungsText(t.art),x,y+12,19,Gold,3,0,0,1,b-110);u.Wort(t.stand,x+b,y+12,15,StandFarbe(t.stand),1,2);
   string wo=(string.IsNullOrEmpty(t.bezug)?"":NetzMeldungsText(t.bezug)+"  ·  ")+(string.IsNullOrEmpty(t.ort)?"":NetzMeldungsText(t.ort)+"  ·  ")+Wann(t.zeit,ServerJetzt)+(t.team&&!string.IsNullOrEmpty(t.version)?"  ·  Version "+NetzText(t.version):"");
   u.Wort(wo,x,y+36,14,Text,0,0,0,1,b-(t.bild?150:0));
   if(t.bild&&u.Knopf("Bild ansehen",x+b-138,y+26,138,30,false,true,1,14)){bildGross=true;if(bildTicket!=t.id||!bildFremd)FremdbildLaden(t.id);}
 }
 void TicketOffen(float x,float y,float b,float h){
   var t=ticketOffen;TicketKopf(t,x,y,b);
   TicketVerlauf("ticketverlauf",t,x,y+64,b,h-64-150);float yy=y+h-138;
   Textfeld("ticketantwort",ref ticketAntwort,x,yy,b,86,1000,t.stand=="erledigt"?"Doch noch nicht gelöst? Deine Nachricht öffnet das Ticket wieder.":"Etwas ergänzen oder antworten",true);
   if(u.Knopf("Nachricht senden",x+b-220,yy+96,220,42,true,HilfeFrei&&ticketAntwort.Trim()!=""))TicketAntworten(t.id,ticketAntwort);
 }
}
}
