using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Verwaltung im Spiel für Support, Moderation und Administration. Das Fenster gibt es nur, solange der Server einen Dienst meldet,
// und es zeigt nur Knöpfe, deren Recht in dieser Meldung steht. Prüfen und protokollieren tut allein der Server.
public partial class Ablauf {
 int leitReiter,leitFigur,leitDauer=1,leitOrt=-1,leitSache;bool leitAlle,leitIntern,leitNehmen;
 string leitWas="",leitText="",leitGrund="",leitAntwort="",leitDurchsage="",leitName="",leitMenge="",leitStand="in Arbeit";
 static readonly string[] LeitReiter={"Figuren","Tickets","Durchsage","Orte"};
 static readonly int[] LeitDauern={10,60,1440,10080,43200,0};
 static readonly string[] LeitDauerNamen={"10 Minuten","1 Stunde","1 Tag","7 Tage","30 Tage","Unbefristet"};
 sealed class Eingriff{public string was,name,folge;public bool brisant;}
 static readonly Eingriff[] LeitEingriffe={
   new Eingriff{was="hinreisen",name="Hinreisen",folge="Du stehst danach neben der Figur. Geht nur mit leerer Tasche, ohne Tier und Wagen."},
   new Eingriff{was="herholen",name="Herholen",folge="Die Figur steht danach neben dir. Geht nicht aus Kampf, Duell oder Tausch und nicht mit Tier oder Wagen."},
   new Eingriff{was="heimholen",name="Befreien",folge="Die Figur kommt zum Altar. Sie verliert nichts."},
   new Eingriff{was="beobachten",name="Beobachten",folge="Du reist unsichtbar hin und kannst nur laufen, lesen und eingreifen. Am Ende kommst du an deinen alten Ort zurück."},
   new Eingriff{was="versetzen",name="Versetzen",folge="Die Figur kommt in die gewählte Siedlung."},
   new Eingriff{was="umbenennen",name="Umbenennen",folge="Die Figur muss abgemeldet sein. Der alte Name ruht 30 Tage."},
   new Eingriff{was="stumm",name="Stummschalten",folge="Die Figur kann keine Briefe und Pakete schicken. Tickets gehen immer."},
   new Eingriff{was="stummEnde",name="Stummschaltung aufheben",folge="Die Figur kann wieder Briefe und Pakete schicken."},
   new Eingriff{was="figurSperren",name="Sperren",folge="Die Figur wird sofort getrennt und kann die Welt so lange nicht betreten."},
   new Eingriff{was="figurEntsperren",name="Sperre aufheben",folge="Die Figur kann die Welt wieder betreten."},
   new Eingriff{was="korrektur",name="Korrektur",folge="Gutschriften kommen als Paket. Abzüge gehen aus Tasche und Lager.",brisant=true},
   new Eingriff{was="entfernen",name="Entfernen",folge="Die Figur verschwindet aus dem Spiel. Besitz und Belege bleiben, die Administration kann sie wiederherstellen.",brisant=true},
   new Eingriff{was="wiederherstellen",name="Wiederherstellen",folge="Eine entfernte Figur kommt mit ihrem Besitz zurück.",brisant=true}};
 static string RollenName(string r)=>r=="administration"?"Administration":r=="moderation"?"Moderation":"Support";
 bool LeitDarf(int reiter)=>reiter==0||reiter==1&&Recht("tickets")||reiter==2&&Recht("durchsage")||reiter==3&&Recht("ortUmbenennen");
 void LeitungOeffnen(){
   if(!ImDienst)return;Fenster("leitung");hilfeMeldung="";bildGross=false;leitWas="";
   if(!LeitDarf(leitReiter))leitReiter=0;
   var ziel=NetzZielFigur(netzZiel);if(leitText==""&&ziel!=null&&ziel.art=="held")leitText=ziel.name; // wen man gerade ausgewählt hat
   if(leitReiter==1)LeitTicketsLaden();else if(suchListe==null)LeitSuchen(leitText);
 }
 SuchFigur LeitZiel(){if(suchListe?.figuren!=null)foreach(var f in suchListe.figuren)if(f!=null&&f.id==leitFigur)return f;return null;}
 static bool Gilt(SuchSperre s)=>s!=null&&!string.IsNullOrEmpty(s.grund);
 void LeitungSeite(){
   if(!ImDienst){Fenster("");return;}
   const float B=1080,H=700;string ende=DateTimeOffset.FromUnixTimeSeconds(dienst.bis).LocalDateTime.ToString("HH:mm");
   float x=Platte("Dienst als "+RollenName(dienst.rolle)+" bis "+ende+" Uhr","Verwaltung",B,H,out var y)+32;y+=118;float b=B-64,h=H-118-66;
   if(!WeltprobeAktiv||!weltprobeLeitung.Bereit){u.Wort("Verbindung beendet.",x,y+20,16,Text);return;}
   if(bildGross){BildGross(x,y,b,h+36);return;}
   int neu=u.Reiter(LeitReiter,leitReiter,x,y,b,36,15,new[]{true,LeitDarf(1),LeitDarf(2),LeitDarf(3)});
   if(neu!=leitReiter&&HilfeFrei){leitReiter=neu;leitWas="";hilfeMeldung="";if(neu==1)LeitTicketsLaden();}
   y+=48;h-=48;
   if(dienst.unsichtbar){
     u.Mulde(x,y,b,46,.8f,Wasser,.8f);u.Symbol("person",x+24,y+23,9,Wasser);u.Wort("Du beobachtest unsichtbar. Andere sehen dich nicht.",x+44,y+23,15,Elfen,1,0,0,1,b-300);
     if(u.Knopf("Beobachtung beenden",x+b-222,y+5,214,36,true,HilfeFrei&&Recht("beobachtenEnde")))LeitTun("beobachtenEnde","Beobachtung beendet",0);
     y+=54;h-=54;
   }
   if(leitReiter==0)LeitFiguren(x,y,b,h);else if(leitReiter==1)LeitTickets(x,y,b,h);else if(leitReiter==3)LeitOrte(x,y,b,h);else LeitAnsage(x,y,b,h);
   HilfeFuss(x,y+h+12,b);
 }
 void LeitFiguren(float x,float y,float b,float h){
   const float L=366;
   bool los=Textfeld("leitsuche",ref leitText,x,y,L-108,38,23,"Name oder Nummer");
   if((u.Knopf("Suchen",x+L-100,y,100,38,false,HilfeFrei)||los&&HilfeFrei)){leitWas="";hilfeMeldung="";LeitSuchen(leitText);}
   var l=suchListe;float unten=y+h;
   if(l!=null){
     bool seiten=l.gesamt>30;float lh=h-48-(seiten?44:0);
     if(l.figuren.Length==0)u.Wort("Niemand gefunden.",x,y+66,15,Grau);
     float yy=u.Rolle("leitfiguren",x,y+48,L-8,lh)+1;
     foreach(var f in l.figuren){
       if(f==null)continue;
       if(u.Zeile(x+1,yy,L-12,54,leitFigur==f.id)){if(leitFigur!=f.id)leitWas="";leitFigur=f.id;}
       u.Wort(NetzText(f.name),x+14,yy+18,16,Elfen,1,0,0,1,L-160);u.Wort(NetzText(f.zustand),x+L-24,yy+18,13,f.zustand=="abgemeldet"?Grau:Stil.Gut,1,2);
       bool zu=Gilt(f.sperre),st=Gilt(f.stumm);
       u.Wort(Klartext.Klasse(NetzText(f.klasse))+" · Stufe "+f.stufe+" · Nr. "+f.id,x+14,yy+38,13,Text,0,0,0,1,L-140);
       if(zu||st)u.Wort(zu?"gesperrt":"stumm",x+L-24,yy+38,13,zu?Stil.Schlecht:Stil.Warnung,1,2);
       yy+=60;
     }
     u.RollEnde(yy);
     if(seiten){
       if(u.Knopf("Zurück",x,unten-36,100,36,false,HilfeFrei&&l.ab>0))LeitSuchen(leitText,Max(0,l.ab-30));
       u.Wort(l.ab+1+" bis "+Min(l.gesamt,l.ab+30)+" von "+l.gesamt,x+(L-8)*.5f,unten-18,14,Text,0,1);
       if(u.Knopf("Weiter",x+L-108,unten-36,100,36,false,HilfeFrei&&l.ab+30<l.gesamt))LeitSuchen(leitText,l.ab+30);
     }
   }
   float rx=x+L+24,rb=b-L-24;var z=LeitZiel();
   if(z==null){u.Absatz("Such eine Figur und wähle sie aus. Jeder Eingriff braucht einen Grund und steht mit deinem Namen im Protokoll.",rx,y+20,rb,16,Text);return;}
   u.Wort(NetzText(z.name),rx,y+14,22,Gold,3,0,0,1,rb-130);u.Wort(NetzText(z.zustand),rx+rb,y+14,15,z.zustand=="abgemeldet"?Grau:Stil.Gut,1,2);
   u.Wort(Klartext.Klasse(NetzText(z.klasse))+" · Stufe "+z.stufe+" · "+NetzMeldungsText(z.wo),rx,y+42,15,Text,0,0,0,1,rb);u.Trenner(rx,y+60,rb);
   float yr=y+80;
   if(Gilt(z.sperre))yr=u.Absatz("Gesperrt "+Bis(z.sperre.bis)+": "+HilfeText(z.sperre.grund,300),rx,yr,rb,14,Stil.Schlecht)+4;
   if(Gilt(z.stumm))yr=u.Absatz("Stumm "+Bis(z.stumm.bis)+": "+HilfeText(z.stumm.grund,300),rx,yr,rb,14,Stil.Warnung)+4;
   if(leitWas!=""){LeitFormular(z,rx,yr-6,rb,y+h-yr+6);return;}
   float g=(rb-16)/3;int n=0;bool alt=false;
   foreach(var e in LeitEingriffe){
     if(!Recht(e.was)||e.was=="stumm"&&Gilt(z.stumm)||e.was=="stummEnde"&&!Gilt(z.stumm)||e.was=="figurSperren"&&Gilt(z.sperre)||e.was=="figurEntsperren"&&!Gilt(z.sperre))continue;
     bool frei=!e.brisant||DienstFrisch;alt|=!frei;
     bool da=e.was!="hinreisen"&&e.was!="herholen"&&e.was!="beobachten"||z.zustand!="abgemeldet";
     if(u.Knopf(e.name,rx+n%3*(g+8),yr+n/3*48,g,40,false,frei&&da,1,14)){leitWas=e.was;hilfeMeldung="";leitName=leitMenge="";leitOrt=-1;leitNehmen=false;leitSache=0;}
     n++;
   }
   float yn=yr+(n+2)/3*48+12;
   if(z.zustand=="abgemeldet"&&Recht("hinreisen"))yn=u.Absatz("Hinreisen, Herholen und Beobachten gehen nur bei Figuren im Spiel.",rx,yn,rb,14,Grau)+4;
   if(alt)u.Absatz("Korrektur, Entfernen und Wiederherstellen brauchen einen frischen Code: Tritt den Dienst auf der Website noch einmal an. Danach hast du zehn Minuten.",rx,yn,rb,14,Stil.Warnung);
 }
 string Bis(long zeit)=>zeit<=0?"unbefristet":"bis "+DateTimeOffset.FromUnixTimeSeconds(zeit).LocalDateTime.ToString("dd.MM.yyyy HH:mm");
 void LeitFormular(SuchFigur z,float x,float y,float b,float h){
   Eingriff e=null;foreach(var k in LeitEingriffe)if(k.was==leitWas)e=k;if(e==null){leitWas="";return;}
   u.Wort(e.name,x,y+10,18,Elfen,1);float yy=u.Absatz(e.folge,x,y+36,b,14,Text)+8;
   bool gut=true;var mehr=new List<object>();
   if(e.was=="stumm"||e.was=="figurSperren"){
     float g=(b-16)/3;for(int i=0;i<6;i++)if(u.Knopf(LeitDauerNamen[i],x+i%3*(g+8),yy+i/3*42,g,36,leitDauer==i,true,1,14))leitDauer=i;
     yy+=92;mehr.Add("dauer");mehr.Add(LeitDauern[leitDauer]);
   }else if(e.was=="umbenennen"){
     Textfeld("leitname",ref leitName,x,yy,b,38,23,"Neuer Name, 2 bis 23 Zeichen");yy+=48;gut=leitName.Trim().Length>=2;mehr.Add("name");mehr.Add(leitName.Trim());
   }else if(e.was=="versetzen"){
     var orte=dienst.orte??new DienstOrt[0];float lh=Min(150,h-(yy-y)-128);
     if(orte.Length==0){u.Wort("Es gibt noch keine Siedlung als Ziel. „Befreien“ bringt zum Altar.",x,yy+14,15,Grau);yy+=40;}
     else{
       u.Mulde(x,yy,b,lh);float yo=u.Rolle("leitorte",x+6,yy+6,b-20,lh-12);float g=(b-36)/2;
       for(int i=0;i<orte.Length;i++)if(orte[i]!=null&&u.Knopf(NetzMeldungsText(orte[i].name),x+8+i%2*(g+8),yo+2+i/2*40,g,34,leitOrt==orte[i].id,true,1,14))leitOrt=orte[i].id;
       u.RollEnde(yo+(orte.Length+1)/2*40+4);yy+=lh+12;
     }
     gut=leitOrt>=0;mehr.Add("ort");mehr.Add(leitOrt);
   }else if(e.was=="korrektur"){
     const int Reihe=5;float g=(b-(Reihe-1)*6)/Reihe;for(int i=0;i<=NetzWaren.Length;i++)if(u.Knopf(i==0?"Münzen":NetzWarenName[i-1],x+i%Reihe*(g+6),yy+i/Reihe*38,g,34,leitSache==i,true,1,13))leitSache=i;
     yy+=(NetzWaren.Length/Reihe+1)*38+6;if(u.Knopf("Gutschreiben",x,yy,140,36,!leitNehmen,true,1,14))leitNehmen=false;if(u.Knopf("Abziehen",x+148,yy,110,36,leitNehmen,true,1,14))leitNehmen=true;
     Textfeld("leitmenge",ref leitMenge,x+270,yy,b-270,36,7,"Menge",false,true,true);yy+=46;
     int.TryParse(leitMenge,out int m);m=Min(m,leitSache==0?1000000:10000);gut=m>0;if(leitNehmen)m=-m;
     if(leitSache==0){mehr.Add("gold");mehr.Add(m);}else{mehr.Add("ware");mehr.Add(NetzWaren[leitSache-1]);mehr.Add("menge");mehr.Add(m);}
     u.Wort("Einzelne Ausrüstungsstücke korrigierst du auf der Website.",x,yy+6,13,Grau,0,0,0,1,b);yy+=22;
   }
   float gh=Clamp(h-(yy-y)-58,56,110);
   Textfeld("leitgrund",ref leitGrund,x,yy,b,gh,300,"Grund, den später auch andere verstehen",true);yy+=gh+10;
   if(u.Knopf("Abbrechen",x,yy,150,42))leitWas="";
   int lang=leitGrund.Trim().Length;gut&=lang>=8&&HilfeFrei&&(!e.brisant||DienstFrisch);
   if(u.Knopf(lang<8?"Erst den Grund angeben":e.name+" · "+NetzText(z.name),x+160,yy,b-160,42,true,gut))LeitTun(e.was,leitGrund,z.id,mehr.ToArray());
 }
 void LeitTickets(float x,float y,float b,float h){
   const float L=366;bool alle=u.Schalter("Erledigte zeigen",x+6,y,L-20,leitAlle);if(alle!=leitAlle&&HilfeFrei){leitAlle=alle;LeitTicketsLaden();}
   var l=leitListe?.tickets;
   if(l==null)u.Wort("Tickets werden geladen …",x,y+66,15,Grau);
   else if(l.Length==0)u.Wort("Gerade ist kein Ticket offen.",x,y+66,15,Grau);
   else{
     float yy=u.Rolle("leittickets",x,y+48,L-8,h-48)+1;
     foreach(var t in l){
       if(TicketZeileZeichnen(t,x+1,yy,L-12,leitTicket?.id==t.id,true)&&HilfeFrei){hilfeMeldung="";leitAntwort="";leitIntern=false;leitStand=t.stand=="neu"?"in Arbeit":t.stand;FremdbildWeg();TicketLaden(t.id,true);}
       yy+=64;
     }
     u.RollEnde(yy);
   }
   float rx=x+L+24,rb=b-L-24;var k=leitTicket;
   if(k==null){u.Absatz("Wähle ein Ticket. Antworten sieht die Person hier im Spiel und auf der Website, interne Notizen nur das Team.",rx,y+20,rb,16,Text);return;}
   TicketKopf(k,rx,y,rb);TicketVerlauf("leitverlauf",k,rx,y+64,rb,h-64-206);
   float yr=y+h-196;
   Textfeld("leitantwort",ref leitAntwort,rx,yr,rb,84,1000,leitIntern?"Notiz, die nur das Team sieht":"Antwort an die Person",true);yr+=92;
   leitIntern=u.Schalter("Nur interne Notiz",rx+6,yr,240,leitIntern,36);
   string[] st={"neu","in Arbeit","erledigt"};float g=(rb-268-12)/3;
   for(int i=0;i<3;i++)if(u.Knopf(st[i],rx+268+i*(g+6),yr,g,36,leitStand==st[i],true,1,14))leitStand=st[i];
   yr+=46;bool text=leitAntwort.Trim()!="";
   if(u.Knopf("Figur zeigen",rx,yr,150,42,false,HilfeFrei&&k.figur>0)){leitReiter=0;leitWas="";leitFigur=k.figur;leitText=k.figur.ToString();leitGrund="Ticket "+k.id+": ";hilfeMeldung="";LeitSuchen(leitText);}
   if(u.Knopf(text?leitIntern?"Notiz speichern":"Antwort senden":"Stand auf „"+leitStand+"“ setzen",rx+160,yr,rb-160,42,true,HilfeFrei&&(text||leitStand!=k.stand)))LeitAntworten(k.id,leitAntwort,leitIntern,leitStand);
 }
 // Orte umbenennen: dieselbe Namensregel wie beim Gründen und bei Figuren, bestehende Orte ändert nur ein Mensch mit Grund.
 int leitOrtNr=-1;string leitOrtName="",leitOrtGrund="";
 void LeitOrte(float x,float y,float b,float h){
   const float L=366;var orte=dienst.orte??new DienstOrt[0];DienstOrt o=null;foreach(var k in orte)if(k!=null&&k.id==leitOrtNr)o=k;
   if(orte.Length==0)u.Wort("Es gibt noch keine gegründeten Orte.",x,y+20,15,Grau);
   float zy=u.Rolle("leitortsnamen",x,y,L-8,h)+1;
   foreach(var k in orte){if(k==null)continue;if(u.Zeile(x+1,zy,L-12,44,leitOrtNr==k.id)&&leitOrtNr!=k.id){leitOrtNr=k.id;leitOrtName="";hilfeMeldung="";}u.Wort(NetzMeldungsText(k.name),x+14,zy+22,16,Elfen,1,0,0,1,L-110);u.Wort("Ort "+k.id,x+L-24,zy+22,13,Grau,0,2);zy+=50;}
   u.RollEnde(zy);
   float rx=x+L+24,rb=b-L-24;
   if(o==null){u.Absatz("Wähle einen Ort. Für Ortsnamen gelten dieselben Regeln wie für Figurennamen. Umbenannt wird nur, was gegen sie verstößt.",rx,y+20,rb,16,Text);return;}
   u.Wort(NetzMeldungsText(o.name),rx,y+14,22,Gold,3,0,0,1,rb);
   float yy=u.Absatz("Es ändert sich nur der Name. Die Leitung des Ortes bekommt einen Brief mit deinem Grund.",rx,y+48,rb,15,Text)+8;
   Textfeld("leitortname",ref leitOrtName,rx,yy,rb,40,23,"Neuer Name, 2 bis 23 Zeichen");yy+=54;
   string name=leitOrtName.Trim(),urteil=NamePruefen(name,"ort");
   if(name.Length>=2)yy=u.Absatz(urteil==null?"Name wird geprüft …":urteil==""?"Der Name ist frei.":urteil,rx,yy,rb,14,urteil==null?Grau:urteil==""?Stil.Gut:Stil.Schlecht,1,1.3f)+4;else yy+=4;
   float gh=Clamp(y+h-yy-58,56,120);Textfeld("leitortgrund",ref leitOrtGrund,rx,yy,rb,gh,300,"Grund, den später auch andere verstehen",true);yy+=gh+10;
   int lang=leitOrtGrund.Trim().Length;
   if(u.Knopf(lang<8?"Erst den Grund angeben":"Ort umbenennen",rx,yy,rb,42,true,lang>=8&&name.Length>=2&&urteil==""&&HilfeFrei))LeitTun("ortUmbenennen",leitOrtGrund,0,"ort",o.id,"name",name);
 }
 bool leitSicher;
 void LeitAnsage(float x,float y,float b,float h){
   u.Wort("Durchsage an alle im Spiel",x,y+14,21,Gold,3);
   float yy=u.Absatz("Der Text erscheint sofort bei allen, die gerade im Spiel sind, und steht im Protokoll.",x,y+44,b,15,Text)+8;
   string vor=leitDurchsage;Textfeld("leitdurchsage",ref leitDurchsage,x,yy,b,130,300,"Zum Beispiel: In zehn Minuten startet der Server neu.",true);if(vor!=leitDurchsage)leitSicher=false;
   yy+=144;int lang=leitDurchsage.Trim().Length;u.Wort(lang<8?"Noch mindestens "+(8-lang)+" Zeichen":leitDurchsage.Length+" von 300 Zeichen",x+b,yy,13,Grau,0,2);
   yy+=18;if(leitSicher&&u.Knopf("Doch nicht",x,yy,160,44))leitSicher=false;
   if(u.Knopf(leitSicher?"Ja, jetzt an alle senden":"An alle senden",x+b-300,yy,300,44,true,lang>=8&&HilfeFrei)){if(leitSicher){leitSicher=false;LeitTun("durchsage",leitDurchsage.Replace('\n',' '),0);}else leitSicher=true;}
 }
 // Anzeige im Spiel, solange die Dienstfigur unsichtbar ist
 void LeitHud(){
   if(!ImDienst||!dienst.unsichtbar)return;float b=470,x=u.w*.5f-b*.5f,y=82;if(uiZeit<meldungBis&&meldung!=null)y=Max(y,46+u.Zeilen(meldung,Min(560,u.w-2*360)-32,15,1)*21);u.Band(x,y,b,34,.9f);u.Wort("Unsichtbar · F7, Verwaltung beendet die Beobachtung",u.w*.5f,y+17,15,Wasser,1,1,0,1,b-20);
 }
}
}
