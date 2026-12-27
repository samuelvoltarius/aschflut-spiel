using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Platzvergabe der Spielanzeige: linke und rechte Spalte, Handlungen, Meldungen. Beschreibung: Doku/Oberflaeche.md.
// Alle Spaltenwerte stehen im Grundmaß (ohne Lupe); jeder Bereich zeichnet in seiner eigenen Vergrößerung.
public partial class Ablauf {
 float hudLinks,hudLinksUnten,hudRechts,hudRechtsUnten,hudKartenrand;bool hudNeben;
 readonly List<Rect> hudAlt=new List<Rect>(16);
 float hudStapel,hudStapelAlt; // Höhe der Handlungen aus dem letzten Bild, damit Tafeln ihnen Platz lassen
 float hudRoh,hudRohAlt,hudStapelZ; // dieselbe Höhe ohne Vergrößerung und die gemeinsame Vergrößerung des Stapels
 // Der ganze Stapel bekommt eine Vergrößerung, die zwischen Aufgabe und Zauberleiste passt
 float StapelLupe(){
   if(hudStapelZ==0)hudStapelZ=hudRohAlt<1?HudLupe:Clamp((hudLinksUnten-hudLinks)/hudRohAlt,Min(.85f,HudLupe),HudLupe);
   return hudStapelZ;
 }
 float HudLupe=>Min(textGroesse,1.35f);
 float LeistenLupe=>Min(textGroesse,1.15f);
 void HudBeginn(){
   u.Lupe(1);hudLinks=16;hudRechts=16;hudLinksUnten=u.h-22;if(332*HudLupe+16>u.w*.5f-380*LeistenLupe)hudLinksUnten=u.h-150*LeistenLupe;hudStapelAlt=hudStapel;hudStapel=0;hudRohAlt=hudRoh;hudRoh=0;hudStapelZ=0;hudRechtsUnten=u.h-46;hudKartenrand=u.w;hudNeben=false;
 }
 void HudEnde(){u.Lupe(1,textGroesse);}
 // Fläche mit Eisengrund für Anzeigen über der Welt. Weltschilder weichen ihr aus.
 void HudKarte(float x,float y,float b,float h,float alpha=.97f,int kante=Gold){
   u.Schatten(x,y,b,h,12,.4f);
   u.NeunTeil("KnopfFlaeche",x,y,b,h,6,.25f,0x1b1518,alpha,alpha,0x0c0a0d);
   u.Korn(x+3,y+3,b-6,h-6,.2f);
   u.NeunTeil("KnopfRahmen",x,y,b,h,6,.25f,Stil.Bronze,.55f);
   u.Grund(x+1.5f,y+8,2.5f,h-16,kante,.95f);
   u.Belegt(x,y,b,h);
 }
 // Reserviert Platz in einer Spalte und stellt die Lupe ein. Passt es nicht, wird erst die andere Spalte versucht, dann verkleinert.
 void Platz(bool rechts,float b,float h,out float x,out float y){
   u.Lupe(1);float z=HudLupe;
   float FreiL()=>hudLinksUnten-hudLinks-Max(0,hudStapelAlt-hudStapel);float FreiR()=>hudRechtsUnten-hudRechts;
   if(rechts&&FreiR()<h*Min(z,.9f)&&FreiL()>FreiR())rechts=false;
   else if(!rechts&&FreiL()<h*Min(z,.9f)&&FreiR()>FreiL())rechts=true;
   if(!hudNeben&&hudKartenrand<u.w&&Max(FreiR(),FreiL())<h*.85f){
     // Keine Spalte hat genug Platz: links neben die Karte, unter Meldungen und Ortsbanner
     hudNeben=true;float kopf=202*HudLupe;z=Max(.85f,Min(z,Min((hudRechtsUnten-kopf)/h,(hudKartenrand-u.w*.5f-140)/b)));
     u.Lupe(z);x=(hudKartenrand-10)/z-b;y=kopf/z;u.Belegt(x,y,b,h);return;
   }
   z=Clamp((rechts?FreiR():FreiL())/h,.85f,z);
   // Reicht die Tafel neben die Zauberleiste, darf sie nicht in die Kugel ragen
   if(rechts&&hudRechts+h*z>u.h-150*LeistenLupe)z=Max(.85f,Min(z,(u.w*.5f-384*LeistenLupe)/(b+16)));
   float weite=u.w,oben=rechts?hudRechts:hudLinks;
   if(rechts)hudRechts+=h*z+10;else hudLinks+=h*z+10;
   if(rechts)oben=Min(oben,Max(16,hudRechtsUnten-h*z));else oben=Min(oben,Max(16,hudLinksUnten-Max(0,hudStapelAlt-hudStapel)-h*z));
   u.Lupe(z);x=rechts?weite/z-b-16:16;y=oben/z;
   u.Belegt(x,y,b,h);
 }
 // Tafel für Ort und Person in der Spalte; Rückgabe ist die Ecke für den Inhalt (12 Einheiten Rand).
 void Ortstafel(float b,float h,out float x,out float y,string titel=null,bool rechts=true){
   u.FokusMerken(); // die Auswahl vor Ort beginnt auf der Tafel, nicht im Knopfstapel
   float kopf=titel==null?0:32;if(!GrosseTafel(b,h+kopf,out x,out y))Platz(rechts,b,h+kopf,out x,out y);
   u.Tafel(x,y,b,h+kopf,.97f);
   if(titel!=null){u.Wort(titel,x+14,y+19,17,Gold,3,0,0,1,b-28);u.Trenner(x+12,y+33,b-24,.7f);y+=kopf;}
 }
 // Einzelne Handlung in der Welt: gleiche Knöpfe, links unten gestapelt
 // Im Schulterblick ist die Maus gefangen: Die Knöpfe ließen sich ohnehin erst nach „Vor Ort auswählen“ drücken. Bis dahin genügt eine Zeile.
 bool HandlungenKlein=>nachLage&&Schulter&&!vorOrt;
 readonly List<string> hudHandlungen=new List<string>();
 bool Handlung(string text,bool aktiv=true,bool wichtig=false){
   if(HandlungenKlein){if(aktiv)hudHandlungen.Add(text);return false;}
   u.Lupe(1);float z=StapelLupe(),b=316,h=42;hudRoh+=h+8;
   if(hudLinksUnten-h*z<hudLinks)z=Min(z,1);
   hudLinksUnten-=h*z;u.Lupe(z);float x=16,y=hudLinksUnten/z;hudLinksUnten-=8*z;hudStapel+=(h+8)*z;
   u.Belegt(x,y,b,h);
   if(!u.Knopf(text,x,y,b,h,wichtig,aktiv))return false;
   vorOrt=false;return true; // die Handlung läuft in der Welt weiter
 }
 // Zustand ohne Bedienung im selben Stapel
 void Lage(string text,int farbe=Gold){
   u.Lupe(1);float z=StapelLupe(),b=316;u.Lupe(z);
   int n=u.Zeilen(text,b-34,14,1);float h=14+n*19;hudRoh+=h+8;
   hudLinksUnten-=h*z;float y=hudLinksUnten/z;hudLinksUnten-=8*z;hudStapel+=(h+8)*z;
   HudKarte(16,y,b,h,.97f,farbe);u.Absatz(text,34,y+17,b-34,14,farbe==Rot?Rot:Elfen,1,19f/14);
 }
 // Kurze Statuszeile unter der Aufgabe. Brauchen die Handlungen den Platz, fällt sie weg, statt verdeckt zu werden.
 bool Statuszeile(string taste,string text,int farbe=Gold,bool klickbar=true){
   if(hudRohAlt>0&&hudLinks+40*HudLupe>hudLinksUnten-Max(0,hudRohAlt-hudRoh)*HudLupe)return false;
   u.Lupe(1);u.Lupe(HudLupe);float z=u.lupe,y=hudLinks/z,b=330;
   HudKarte(16,y,b,32,.95f,farbe);hudLinks+=40*z;
   float x=30;if(!string.IsNullOrEmpty(taste))x+=u.Kappe(taste,x,y+16)+10;
   u.Wort(text,x,y+16,14,farbe==Gold?Elfen:farbe,1,0,0,1,b+8-x);
   return klickbar&&u.Taste(16,y,b,32);
 }
 // Meldungen brechen um, statt zu schrumpfen, und liegen auf eigenem Grund unter dem Kopf des Hauptgegners; bei offenem Fenster im Streifen darunter.
 void Meldungsband(){
   HoeheZurueck();
   if(uiZeit>=meldungBis||meldung==null||HudBanner)return;
   bool reise=ort==Ort.Reise,offen=reise&&fenster!="",unten=offen&&fensterUnten>0;
   float a=Clamp01((meldungBis-uiZeit)*3);
   u.Lupe(1);u.Lupe(unten?MeldungsLupe:HudLupe);
   float b=Min(unten?1400:offen?760:560,offen||!reise?u.w-40:u.w-2*360),grad=15;int n=u.Zeilen(meldung,b-32,15,1);
   if(n==1)b=Min(b,u.Breite(meldung,15,1)+76);
   float h=18+n*21,y=reise?unten?Min(fensterUnten/u.lupe+6,u.h-h-4):offen?6:fahrt.k.Boss!=null?fahrt.k.Boss.ansage>0?162/u.lupe*1.05f:98:20:74;
   float x=u.w*.5f-b*.5f;
   if(reise&&!offen&&nachLage)Saum(x-30,y,b+60,h,.8f*a); // unterwegs ein ruhiger Schatten statt einer Tafel
   else{
   u.Schatten(x,y,b,h,14,.5f*a);u.NeunTeil("KnopfFlaeche",x,y,b,h,6,.25f,0x231a1a,.95f*a,.95f*a,0x0f0c0f);
   u.NeunTeil("KnopfRahmen",x,y,b,h,6,.25f,Gold,.8f*a);
   }
   int i=0;foreach(var zeile in u.Umgebrochen(meldung,b-32,15,1))u.Wort(zeile,u.w*.5f,y+h*.5f+(i++-(n-1)*.5f)*21,grad,Elfen,1,1,0,a,b-24);
   u.Lupe(1,textGroesse);
 }
 // Ort, Zeit und Wetter unter der Karte
 string Wetterzeile(){
   if(fahrt==null||!fahrt.g.Bruch||fahrt.probe||bodenfeld==null)return null;
   var de=System.Globalization.CultureInfo.GetCultureInfo("de-DE");
   string s=wetterModus==0?"":"F6  "+Wettername;
   var strom=bodenfeld.Strom(fahrt.g.Szene(fahrt.p.ort));
   float tiefe=strom.x,geschw=Sqrt(strom.y*strom.y+strom.z*strom.z);
   void Dazu(string t){s+=(s==""?"":"  ·  ")+t;}
   if(tiefe>=.0005f)Dazu("Wasser "+(tiefe<.01f?(tiefe*1000).ToString("0.#",de)+" mm":(tiefe*100).ToString("0.#",de)+" cm"));
   if(tiefe>=.0005f&&geschw>=.1f)Dazu("Strömung "+geschw.ToString("0.0",de)+" m/s");
   float decke=bodenfeld.Schneedecke;if(decke>.05f)Dazu("Schnee "+(decke<.35f?"leicht":decke<.7f?"mäßig":"stark"));
   return s==""?null:s;
 }
}
}
