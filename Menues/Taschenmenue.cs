using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Taschen, Lager, Markt und Tränke in vier Reitern. Regeln und Preise stehen in Spiel/Taschenwerk.cs.
public partial class Ablauf {
 int lagerReiter=1;
 static readonly string[] lagerReiterNamen={"Taschen","Lager","Markt","Tränke und Nähen"};
 void TaschenVerwaltung(){
  var f=fahrt;var s=f.s;float x=Platte("Ausrüstung","Taschen, Lager und Tränke",1080,750,out float y);
  const float b=1016;x+=32;
  u.Symbol("sack",x+7,y+130,9,Gold);u.Wort("Tasche   "+s.Tasche+" / "+s.TaschenKapazitaet,x+24,y+130,16,Elfen,1);
  u.Symbol("lager",x+203,y+130,9,Gold);u.Wort("Lager   "+f.Lager.Count+" / 96",x+220,y+130,16,Elfen,1);
  u.Symbol("muenze",x+387,y+130,9,Gold);u.Wort(f.Markt.muenzen+" Münzen",x+404,y+130,16,Elfen,1);
  u.Symbol("splitter",x+567,y+130,9,Gold);u.Wort(s.splitter+" Splitter",x+584,y+130,16,Elfen,1);
  int neu=u.Reiter(lagerReiterNamen,lagerReiter,x,y+152,b,42,16);
  if(neu!=lagerReiter){lagerReiter=neu;taschenMeldung=null;}
  float yy=y+212;const float h=436;
  if(lagerReiter==0)TaschenReiter(x,yy,b);
  else if(lagerReiter==1){
   bool hier=f.Daheim&&!f.probe&&f.k.gefahr<=0,platz=s.Tasche<s.TaschenKapazitaet;
   var frei=TascheFrei();float sp=(b-36)/2;
   int id=Fundliste("lager.tasche","In der Tasche",frei,x,yy,sp,h,"Einlagern",hier&&f.Lager.Count<96,"Die Tasche enthält keine freien Funde.",null);
   if(id>=0)taschenMeldung=f.Einlagern(s.Finde(id))?"Fund eingelagert.":"Fund konnte nicht eingelagert werden.";
   id=Fundliste("lager.lager","Lager in der Zuflucht",f.Lager,x+sp+36,yy,sp,h,"Holen",hier&&platz,"Das Lager ist leer. Klicke links auf einen Fund, um ihn hierher zu legen.",null);
   if(id>=0)taschenMeldung=f.Auslagern(id)?"Fund zurück in der Tasche.":"Auslagern nicht möglich.";
   if(taschenMeldung==null&&!hier)taschenMeldung="Ein- und auslagern geht in der Zuflucht, außerhalb eines Kampfes.";
  }else if(lagerReiter==2){
   bool hier=f.MarktNah();float sp=(b-36)/2;
   int id=Fundliste("markt.tasche","Verkaufen",TascheFrei(true),x,yy,sp,h,"Verkaufen",hier,"Die Tasche enthält keine freien Funde.",a=>Fahrt.FundVerkaufspreis(a));
   if(id>=0)taschenMeldung=f.FundVerkaufen(s.Finde(id))?"Fund verkauft; Rückkauf am Markt möglich.":"Verkauf nicht möglich.";
   id=Fundliste("markt.markt","Rückkauf",f.MarktFunde,x+sp+36,yy,sp,h,"Zurückkaufen",hier&&s.Tasche<s.TaschenKapazitaet,"Verkaufte Funde kannst du hier zurückkaufen.",a=>Fahrt.FundVerkaufspreis(a)+2);
   if(id>=0)taschenMeldung=f.FundZurueckkaufen(id)?"Fund zurückgekauft.":"Rückkauf nicht möglich.";
   if(taschenMeldung==null&&!hier)taschenMeldung="Kaufen und verkaufen geht an einem Marktstand.";
  }else TraenkeReiter(x,yy,b);
  u.Absatz(taschenMeldung??"Funde bleiben beim Taschenwechsel erhalten.",x,y+684,540,15,taschenMeldung!=null?Gold:Grau,0,1.3f);
  if(u.Knopf("Ausrüstungsprofile",x+b-452,y+672,216,44))rollenMenue=true;
  if(u.Knopf("Zurück zum Inventar",x+b-224,y+672,224,44,true)){taschenVerwaltung=false;taschenMeldung=null;}
 }
 // Nicht angelegte, nicht geschützte Funde der Tasche, neueste zuerst
 readonly List<Fund> tascheFrei=new List<Fund>(96);
 List<Fund> TascheFrei(bool verkauf=false){
  var s=fahrt.s;tascheFrei.Clear();
  foreach(var q in s.besitz)if(s.aktiv[q.slot]!=q.id&&!q.fest&&!(verkauf&&q.start>0))tascheFrei.Add(q);
  tascheFrei.Sort((a,b)=>b.id.CompareTo(a.id));return tascheFrei;
 }
 // Liste mit Bild, Name, Art, Wert und Vergleich; Rückgabe = Nummer des angeklickten Fundes oder -1
 int Fundliste(string schluessel,string titel,List<Fund> funde,float x,float y,float b,float h,string tat,bool aktiv,string leer,System.Func<Fund,int> preis){
  u.Wort(titel,x,y+10,18,Gold,3,0,0,1,b-90);u.Wort(funde.Count+(funde.Count==1?" Fund":" Funde"),x+b,y+11,14,Grau,0,2);
  y+=30;h-=30;u.Mulde(x-8,y-2,b+22,h+4);
  float hoch=50+26*Max(0,u.textSkala-1),lauf=u.Rolle(schluessel,x,y+4,b-4,h-8);int wahl=-1;
  var f=fahrt;
  for(int i=0;i<funde.Count;i++){
   float yy=lauf+i*(hoch+6);if(yy>y+h||yy+hoch<y)continue;
   var a=funde[i];int farbe=f.w.Farbe(a.rank);bool over=aktiv&&u.Bereich(x,yy,b-4,hoch);
   if(u.Zeile(x,yy,b-4,hoch,false,aktiv,farbe))wahl=a.id;
   Fundbild(a,x+6,yy+5,hoch-10);u.Rahmen(x+6,yy+5,hoch-10,hoch-10,farbe,.8f);
   float tx=x+hoch+4,rechts=x+b-16;
   string wert=over?tat:preis!=null?preis(a)+" Münzen":"Wert "+a.Guete;float wb=u.Breite(wert,14,1);
   u.Wort(wert,rechts,yy+hoch*.31f,14,over?Gold:Elfen,1,2);
   int d=a.Guete-(f.s.Getragen(a.slot)?.Guete??0);
   u.Wort((d>0?"+":"")+d,rechts,yy+hoch*.7f,14,d>0?Stil.Gut:d==0?Grau:Stil.Schlecht,1,2);
   u.Wort(a.name+(a.up>0?"  +"+a.up:""),tx,yy+hoch*.31f,16,farbe,4,0,0,1,rechts-tx-wb-14);
   u.Wort(f.w.slotNames[a.slot]+"  ·  Stufe "+a.level+"  ·  "+f.w.rarity[a.rank],tx,yy+hoch*.7f,13,Text,0,0,0,1,rechts-tx-54);
  }
  u.RollEnde(lauf+Max(0,funde.Count*(hoch+6)-6));
  if(funde.Count==0)u.Absatz(leer,x+20,y+h*.42f,b-40,16,Grau,4,1.3f);
  return wahl;
 }
 void TaschenReiter(float x,float y,float b){
  var f=fahrt;var s=f.s;float sp=(b-40)/3;bool hier=f.Daheim&&!f.probe&&f.k.gefahr<=0;
  string[] namen={"Reisetasche","Wegtasche","Handelstasche"};int[] plaetze={72,80,96};
  for(int i=0;i<3;i++){int j=i;float tx=x+i*(sp+20);bool besitzt=f.TaschenBesitzt(i),an=s.tascheAktiv==i;
   u.Mulde(tx,y,sp,212,.72f,an?0xf0c07c:Stil.Bronze,an?.95f:.42f);
   Gegenstandsbild("tasche_"+i,tx+12,y+16,42,besitzt?1:.55f);
   u.Wort(namen[i],tx+62,y+27,19,Elfen,3,0,0,1,sp-76);u.Wort(plaetze[i]+" Plätze",tx+62,y+50,14,Text);
   if(u.Knopf(an?"Angelegt":besitzt?"Anlegen":"Nicht erworben",tx+16,y+76,sp-32,40,an,besitzt&&!an))
    taschenMeldung=f.TascheWechseln(j)?"Tasche gewechselt.":"Wechsel nicht möglich: Besitz, Gefahr oder Überfüllung prüfen.";
   if(i>0&&!besitzt){
    if(u.Knopf("Kaufen   ·   "+(i==1?35:80)+" Münzen",tx+16,y+122,sp-32,38,false,f.MarktNah(),1,14))taschenMeldung=f.TascheErwerben(j,false)?"Tasche gekauft.":"Kauf nicht möglich.";
    if(u.Knopf("Fertigen   ·   "+(i==1?12:28)+" Splitter",tx+16,y+164,sp-32,38,false,hier,1,14))taschenMeldung=f.TascheErwerben(j,true)?"Tasche gefertigt. +20 Schneider-Erfahrung.":"Fertigung: Schneider "+(i==1?1:2)+", Zuflucht und Splitter benötigt.";
   }else u.Absatz(i==0?"Deine erste Tasche.":"Gehört dir.",tx+16,y+142,sp-32,14,Grau,0,1.35f);
  }
  float yy=y+240;string npc=f.NaechsterKleidungsNpc();var fnd=s.Finde(ausgewaehlt);
  u.Wort("Verschenken und tauschen",x,yy,18,Gold,3);u.Trenner(x,yy+18,b,.6f);
  if(fnd!=null){Fundbild(fnd,x,yy+34,48);u.Rahmen(x,yy+34,48,48,f.w.Farbe(fnd.rank));u.Wort(fnd.name,x+62,yy+45,17,f.w.Farbe(fnd.rank),4,0,0,1,420);}
  u.Wort("Im Inventar gewählter Fund",x+62,yy+72,14,Grau);
  if(u.Knopf(npc==null?"Niemand in der Nähe":"An "+Fahrt.NpcKleidungsName(npc)+" geben",x+b-420,yy+38,420,42,false,npc!=null&&fnd!=null,1,14))
   taschenMeldung=f.NpcKleidungGeben(npc,fnd)?"Fund übergeben.":"Übergabe nicht möglich: Fund, Schutz oder Stufe prüfen.";
  yy+=112;u.Wort("Arbeitskleidung nähen",x,yy,18,Gold,3);u.Trenner(x,yy+18,b,.6f);BerufskleidZeile(x,yy+34,b);
 }
 void TraenkeReiter(float x,float y,float b){
  var f=fahrt;var s=f.s;bool brauen=f.Daheim&&!f.probe&&f.k.gefahr<=0;float sp=(b-20)/2;
  for(int i=0;i<2;i++){bool kraft=i==1;float tx=x+i*(sp+20);int da=kraft?s.staerkeflaschen:s.fokusflaschen;
   u.Mulde(tx,y,sp,178);Gegenstandsbild(kraft?"trank_kraft":"trank_fokus",tx+14,y+18,46);
   u.Wort(kraft?"Krafttrank":"Fokustrank",tx+70,y+30,20,Elfen,3);u.Wort(da+" im Gürtel",tx+70,y+54,14,Text);
   u.Kappe(TN(kraft?Bel.Krafttrank:Bel.Fokustrank),tx+sp-50,y+34,15);
   u.Wort(kraft?"1 Schmelzherz + 2 Splitter   ·   Heiler 2":"1 Glutschuppe + 2 Splitter   ·   Heiler 1",tx+78,y+92,15,Text,0,0,0,1,sp-94);Warenbild(kraft?"Schmelzherz":"Glutschuppe",tx+14,y+78,28);Gegenstandsbild("splitter",tx+44,y+78,28);
   if(u.Knopf("Brauen",tx+16,y+120,sp-32,42,false,brauen))
    taschenMeldung=f.TrankBrauen(kraft)?(kraft?"Krafttrank gebraut. +10 Heiler-Erfahrung.":"Fokustrank gebraut. +10 Heiler-Erfahrung."):kraft?"Kraft: Heiler 2, Zutaten und freier Trankplatz benötigt; Fokusbrauen übt.":"Fokus: Heiler 1, Zutaten und freier Trankplatz benötigt.";
  }
  u.Wort("Deine Heilerstufe: "+f.Berufsstufe("held","heiler")+"   ·   Abklingzeit 1,58 s"+(s.staerkung>0?"   ·   Kraft wirkt noch "+s.staerkung.ToString("0")+" s":""),x,y+202,15,Text,0,0,0,1,b);
  float yy=y+250;u.Wort("Wegtaschen nähen und handeln",x,yy,18,Gold,3);u.Trenner(x,yy+18,b,.6f);
  Gegenstandsbild("tasche_1",x,yy+26,28);u.Wort("Deine Ware "+s.wegTaschenWare+" / 9   ·   Am Markt "+s.wegTaschenMarkt+" / 9",x+38,yy+40,15,Text);
  float k=(b-36)/4;yy+=62;
  if(u.Knopf("Nähen   ·   12 Splitter",x,yy,k,42,false,brauen,1,14))taschenMeldung=f.WegtascheNaeharbeit()?"Genäht: +20 Schneider-Erfahrung.":"Näharbeit braucht Zuflucht, 12 Splitter und freien Warenplatz.";
  if(u.Knopf("Verkaufen   ·   25 Münzen",x+k+12,yy,k,42,false,f.MarktNah(),1,14))taschenMeldung=f.WegtascheVerkaufen()?"Wegtasche verkauft.":"Markt, Ware oder Münzplatz fehlt.";
  if(u.Knopf("Rückkauf   ·   25 Münzen",x+2*(k+12),yy,k,42,false,f.MarktNah(),1,14))taschenMeldung=f.WegtascheZurueckkaufen()?"Wegtasche zurückgekauft.":"Markt, Ware, Geld oder Platz fehlt.";
  if(u.Knopf("Selbst übernehmen",x+3*(k+12),yy,k,42,false,!f.TaschenBesitzt(1)&&s.wegTaschenWare>0,1,14))taschenMeldung=f.WegtascheUebernehmen()?"Wegtasche übernommen; jetzt anlegen.":"Übernahme nicht möglich.";
  WegzehrungZeile(x,yy+66,b);
 }
}
}
