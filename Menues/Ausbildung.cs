using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Seite "Ausbildung" (Z61): Lernweg der Klasse, Spielweisen, gespeicherte Belegungen und die vier getrennten Fortschritte.
// Geöffnet aus Talentbaum oder Ausrüstungsprofilen; geschlossen wie das Inventar.
public partial class Ablauf {
 bool ausbildungAnsicht;string ausbildungMeldung;int wegSicht;
 void Ausbildungsseite(){
  var f=fahrt;var s=f.s;int klasse=f.AktiveKampfklasse;var l=f.AktiveLehre;
  float x=Platte(klasse<0?"Noch keine Klasse gewählt":"Klasse "+f.Klasse.Name,"Ausbildung",1240,800,out float y);x+=33;
  float ty=y+122,lb=560,rx=x+590,rb=584;
  // Lernweg
  u.Mulde(x,ty,lb,430);
  u.Rubrik("Lernweg",x+18,ty+24);
  if(klasse<0)u.Absatz("Wähle zuerst unter „Profile“ eine Klasse. Ohne Klasse kämpfst du wie bisher weiter.",x+18,ty+56,lb-36,16,Text);
  else{
   // Sieben Schritte als Liste; der volle Text steht darunter: Schritt unter dem Zeiger, sonst der laufende, nach Abschluss die Klassenkraft.
   int zeige=Min(l.schritt,Klassenlehre.Schritte);if(zeige==Klassenlehre.Schritte)zeige=4;
   for(int i=0;i<Klassenlehre.Schritte;i++){
    float zy=ty+44+i*38;bool fertig=l.schritt>i,jetzt=l.schritt==i;
    if(u.Bereich(x+8,zy,lb-16,38))zeige=i;
    if(jetzt)u.Verlauf(x+8,zy+1,lb-16,36,Gold,.13f,.02f,true);
    u.Raute(x+26,zy+19,7,fertig?0x8befb2:jetzt?Gold:Linie,1,fertig);
    u.Wort(Klassenlehre.Titel[i],x+46,zy+19,17,fertig?Text:jetzt?Elfen:Grau,1,0,0,1,250);
    u.Wort(fertig?"gelernt":jetzt?f.LehrerNoetig?"Einweisung nötig":l.fortschritt+" / "+Klassenlehre.Ziel[i]:Klassenlehre.Quelle[i],x+lb-20,zy+19,14,fertig?0x8befb2:jetzt?Gold:Grau,1,2,0,1,230);
   }
   u.Grund(x+18,ty+318,lb-36,1,Linie,.6f);u.Wort(Klassenlehre.Titel[zeige],x+18,ty+337,15,Gold,1,0,0,1,lb-36);
   Textfeld(f.Klasse.Lerntext[zeige],x+18,ty+362+3*(u.textSkala-1),lb-36,64,15,Text,1.24f);
  }
  if(klasse>=0&&f.LehrerNoetig&&u.Knopf("Einweisung am Feuer holen",x+lb-250,ty+8,232,32,true,f.AmLehrplatz,1,13))ausbildungMeldung=f.Einweisen()?f.Klasse.Lerntext[l.schritt]:"Dafür musst du am Feuer sein.";
  // Spielweise
  u.Mulde(rx,ty,rb,196);
  u.Rubrik("Spielweise",rx+18,ty+24);
  if(klasse<0)u.Wort("Erst mit einer Klasse verfügbar.",rx+18,ty+60,15,Grau);
  else{
   // Drei Wege nebeneinander; darunter der Text des Weges unter dem Zeiger, sonst des gewählten.
   int wege=Klassentafel.Wege(klasse);float wb=(rb-36-(wege-1)*8)/wege;bool frei=l.schritt>=Klassenlehre.Schritte-1&&!f.LehrerNoetig&&f.AmLehrplatz;
   if(Klassentafel.Weg(klasse,wegSicht)==null)wegSicht=l.weise>0?l.weise:Klassentafel.AnStelle(klasse,0);
   for(int i=0;i<wege;i++){
    int nr=Klassentafel.AnStelle(klasse,i);var w=Klassentafel.Weg(klasse,nr);float wx=rx+18+i*(wb+8);bool an=l.weise==nr;
    if(u.Bereich(wx,ty+42,wb,38))wegSicht=nr;
    if(u.Knopf(w.Name,wx,ty+42,wb,38,an,frei&&!an,1,15))ausbildungMeldung=f.WeiseWaehlen(nr)?w.Name+" gewählt.":"Das ist gerade nicht möglich.";
    if(nr==wegSicht)u.Grund(wx+8,ty+83,wb-16,2,Rollenlehre.Farbe[(int)w.Rolle]);
   }
   var weg=Klassentafel.Weg(klasse,wegSicht);
   u.Wort(weg.Name+"   ·   "+Rollenlehre.Name[(int)weg.Rolle],rx+18,ty+100+2*(u.textSkala-1),14,Rollenlehre.Farbe[(int)weg.Rolle],1,0,0,1,rb-36);
   Textfeld(weg.Text,rx+18,ty+123+4*(u.textSkala-1),rb-36,68,14,l.weise==wegSicht?Elfen:Text,1.24f);
  }
  // Belegungen
  float by=ty+212;
  u.Mulde(rx,by,rb,218);
  u.Rubrik("Belegungen",rx+18,by+24);
  int anzahl=s.belegungen?.Count??0;
  for(int i=0;i<Klassenlehre.MaxBelegungen;i++){
   float zy=by+44+i*42;var b=i<anzahl?s.belegungen[i]:null;
   u.Wort(b?.name??"Platz "+(i+1)+" · leer",rx+18,zy+17,15,b!=null?Text:Grau,1,0,0,1,320);
   if(u.Knopf("Anlegen",rx+346,zy,104,34,false,b!=null&&f.k.gefahr<=0,1,13)){f.BelegungLaden(i,out ausbildungMeldung);ausgewaehlt=s.aktiv[0];}
   if(u.Knopf(b==null?"Sichern":"Ersetzen",rx+460,zy,106,34,false,i<=anzahl&&!f.probe&&!f.VersuchAktiv,1,13)){
    string name=(klasse<0?"Ohne Klasse":f.Klasse.Name)+(f.Spielweise>0?" · "+f.Lehrweg.Name:"")+" · "+f.Waffenname;
    ausbildungMeldung=f.BelegungSpeichern(i,name)?"Gesichert: "+name+".":"Sichern ist gerade nicht möglich.";
   }
  }
  // Vier getrennte Fortschritte
  float fy=ty+446,fb=(1174-36)/4f;
  for(int i=0;i<4;i++){
   float fx=x+i*(fb+12);u.Mulde(fx,fy,fb,100);
   u.Rubrik(new[]{"Erfahrung","Berufskenntnis","Waffenübung","Ausrüstung"}[i],fx+14,fy+20);
   string gross,klein;
   if(i==0){gross="Stufe "+s.level;klein=s.level>=f.w.maxLevel?"Höchste Stufe":s.xp+" / "+s.Grenze+" bis Stufe "+(s.level+1);}
   else if(i==1){int schmied=f.Berufsstufe("held","schmied"),heiler=f.Berufsstufe("held","heiler");gross="Schmied "+schmied+" · Heiler "+heiler;klein="Wächst nur durch Arbeit im Beruf";}
   else if(i==2){
    int n=f.Uebung,rang=Klassenlehre.Uebungsrang(n);
    gross="Rang "+rang+" · +"+2*rang+" %";klein=f.Waffenname+": "+n+(rang<3?" / "+Klassenlehre.RangGrenze[rang]:"")+" Treffer";
   }else{
    int hoch=0;foreach(int id in s.aktiv){var a=s.Finde(id);if(a!=null)hoch=Max(hoch,a.mindestStufe);}
    gross=hoch>0?"Verlangt Stufe "+hoch:"Keine Vorgabe";klein=klasse<0?"Stücke ohne Klassenbindung":"Auch Stücke für "+f.Klasse.Name;
   }
   u.Wort(gross,fx+14,fy+50,17,Elfen,1,0,0,1,fb-28);u.Wort(klein,fx+14,fy+77,13,Grau,0,0,0,1,fb-28);
  }
  u.Wort(ausbildungMeldung??(f.Daheim?"Du bist am Feuer: Einweisung und Spielweise sind hier möglich.":"Einweisung und Spielweise gibt es am Feuer in der Wacht."),x,y+712,15,ausbildungMeldung!=null?Elfen:Grau,1,0,0,1,640);
  if(u.Knopf("Klassen",x+344,y+734,150,40,false)){KlassenOeffnen();return;}
  if(u.Knopf("Tiere",x+504,y+734,150,40,false)){Fenster("tiere");return;}
  if(u.Knopf("Profile",x+664,y+734,150,40,false)){ausbildungAnsicht=false;rollenMenue=true;}
  if(u.Knopf("Talentbaum",x+824,y+734,150,40,false)){ausbildungAnsicht=false;TalenteOeffnen();}
  if(u.Knopf("Zurück",x+984,y+734,190,40,true)){ausbildungAnsicht=false;ausbildungMeldung=null;}
 }
 // Talente auf Probe: eigene Knöpfe in der Fußleiste des Talentbaums.
 void TalentVersuchLeiste(float x,float y){
  var f=fahrt;
  if(!f.VersuchAktiv){
   if(u.Knopf("Auf Probe ändern",x,y,186,30,false,f.AmLehrplatz&&!talentRueck,1,13))talentMeldung=f.VersuchStarten()?"Auf Probe: Änderungen wirken sofort und gelten erst nach „Übernehmen“.":"Nur am Feuer möglich.";
   return;
  }
  if(u.Knopf("Übernehmen",x,y,186,30,true,true,1,13)){f.VersuchUebernehmen();talentMeldung="Neue Verteilung übernommen.";}
  if(u.Knopf("Verwerfen",x+196,y,188,30,false,true,1,13)){f.VersuchVerwerfen();talentMeldung="Alte Verteilung gilt wieder.";}
 }
}
}
