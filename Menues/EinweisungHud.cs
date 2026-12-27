using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Anzeige und Tasten der Einweisung (Z57.1). Regeln und Fortschritt stehen in Spiel/Einweisung.cs.
public partial class Ablauf {
 bool EinweisungMoeglich=>fahrt!=null&&fahrt.g.Bruch&&!fahrt.probe&&!weltprobeTemporaer;
 // Zwei Teilziele je Lektion; ist das zweite leer, zählt nur das erste.
 string[] EinweisungText(int nr){
   if(padAnzeige)switch(nr){
     case 0:return new[]{"Rechter Stick: umsehen",PN(PB.Perspektive)+" drücken: Übersicht oder Schulterblick"};
     case 1:return new[]{"Mit dem linken Stick ein Stück laufen","Mit "+PN(PB.Springen)+" springen"};
     case 3:return new[]{PN(PB.Angriff)+" oder "+PadZauber()+": angreifen",PN(PB.Ausweichen)+": ausweichen"};
     case 6:return new[]{"Menütaste, dann „Steuerung“: alle Tasten",""};
   }
   switch(nr){
     case 0:return new[]{Schulter?"Bewege die Maus, um dich umzusehen":"Halte die mittlere Maustaste und ziehe","V drücken: Übersicht oder Schulterblick"};
     case 1:return new[]{"Mit W A S D ein Stück laufen","Springen mit "+TN(Bel.Springen)};
     case 2:return new[]{"Zu Vesper gehen und "+TN(Bel.Ansprechen)+" drücken",""};
     case 3:return new[]{"Linksklick oder 1 bis 4: angreifen",TN(Bel.Ausweichen)+": ausweichen"};
     case 4:return new[]{"Jägertasche oder Fund mit "+TN(Bel.Ansprechen)+" nehmen",""};
     case 5:return new[]{TN(Bel.Karte)+" öffnet die Karte","Auf der Karte einen Ort wählen"};
     default:return new[]{"F1 zeigt alle Tasten und diese Lektionen",""};
   }
 }
 void EinweisungTakt(float dt){
   if(!EinweisungMoeglich)return;
   var f=fahrt;var e=f.Einweisung;
   Einweisung.Altstand(f.s);
   if(Frei&&!u.benutzt){
     bool ja=Gedrueckt(KeyCode.Return)||Gedrueckt(KeyCode.KeypadEnter),nein=Gedrueckt(KeyCode.Backspace);
     if(!e.Laeuft&&Einweisung.Angebot(f.s)){
       if(ja)e.Beginne(f,0,false,spielWinkel);else if(nein)e.Ablehnen(f);
     }else if(e.Laeuft&&nein)e.Weiter(f,spielWinkel);
   }
   e.Takt(f,dt,spielWinkel,einweisungSicht!=f.s.uebersicht,fenster=="karte",kartenFokus>=0||kartenName=="Eigene Wegmarke",hilfe);
   einweisungSicht=f.s.uebersicht;
 }
 bool einweisungSicht;
 void EinweisungHud(){
   if(!EinweisungMoeglich||fahrt.k.gefahr>0||fahrt.k.Boss!=null)return;
   var f=fahrt;var e=f.Einweisung;bool angebot=!e.Laeuft&&Einweisung.Angebot(f.s);
   if(!angebot&&!e.Laeuft||angebot&&HudAngebotWartet)return;
   const float b=344;float x,y;
   if(angebot){
     string frage="Neu im Bruch? Ich zeige dir in sieben kurzen Schritten, worauf es ankommt.";
     u.Lupe(1);int n0=u.Zeilen(frage,b-32,15);float h=n0*20+80;
     Ortstafel(b,h,out x,out y,"Vesper");
     float t=u.Absatz(frage,x+16,y+22,b-32,15,Elfen,0,1.35f);
     EinweisungZeile(padAnzeige?"A":"Eingabe","Einweisung beginnen",x+16,t+8,b);
     EinweisungZeile(padAnzeige?"B":"Rücktaste",padAnzeige?"Überspringen":"Überspringen, F1 holt sie nach",x+16,t+36,b);
     u.Lupe(1);return;
   }
   var ziele=EinweisungText(e.lektion);int n=ziele[1].Length>0?2:1;
   Ortstafel(b,n*27+76,out x,out y);
   y+=22;int ton1=e.fertigSeit>=0?Wasser:Gold;string stand=e.fertigSeit>=0?"Geschafft":e.einzeln?"Wiederholung":(e.lektion+1)+" / "+Einweisung.Anzahl;
   u.Wort(Einweisung.Namen[e.lektion],x+16,y,17,ton1,3,0,0,1,b-44-u.Breite(stand,14,1));
   u.Wort(stand,x+b-16,y,14,Grau,1,2);
   for(int i=0;i<n;i++){
     bool fertig=i==0?e.Erstes:e.Zweites;float t=y+28+i*27;
     if(fertig)u.Symbol("haken",x+23,t,7,Wasser);else u.Raute(x+23,t,5,Gold,1);
     u.Wort(ziele[i],x+40,t,15,fertig?Wasser:Elfen,0,0,0,1,b-54);
   }
   EinweisungZeile("Rücktaste","Lektion überspringen",x+16,y+32+n*27,b);
   u.Lupe(1);
 }
 void EinweisungZeile(string taste,string wort,float x,float y,float b){
   float t=u.Kappe(taste,x,y)+10;u.Wort(wort,x+t,y,14,Text,0,0,0,1,b-t-30);
 }
 // Zeile in der Spielhilfe: jede Lektion einzeln nachholen.
 void EinweisungAuswahl(float x,float y,float b){
   if(!EinweisungMoeglich)return;
   var f=fahrt;u.Wort("Einweisung nachholen",x,y+17,14,Gold,1);
   float links=u.Breite("Einweisung nachholen",14,1)+18,teil=(b-links)/Einweisung.Anzahl;
   for(int i=0;i<Einweisung.Anzahl;i++){
     if(!u.Knopf(Einweisung.Namen[i],x+links+i*teil,y,teil-6,34,Einweisung.Erledigt(f.s,i),true,1,13))continue;
     hilfe=false;if(fenster!="")Fortfahren();
     f.Einweisung.Beginne(f,i,true,spielWinkel);
   }
 }
}
}
