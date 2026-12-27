using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Tafel der Versunkenen Mühle (Z66): Gruppengröße, Gefahren, Voraussetzungen, Rettungsweg und Beute stehen vor dem Eintritt fest.
public partial class Ablauf {
 int muehlenWahl=-1;
 void Muehlenseite(){
  var f=fahrt;var s=f.s;bool drin=f.g.Muehle;var lauf=drin?f.k:f.MuehlenLauf;if(muehlenWahl<0||drin)muehlenWahl=lauf?.muehle.grad??0;
  float x=Platte(drin?"Versunkene Mühle   ·   "+Fahrt.MuehlenGrad[f.k.muehle.grad]:"Verlies für fünf","Versunkene Mühle",1080,drin?700:780,out var y);x+=34;y+=126;float b=1012,ende=y+(drin?430:480);
  var zeilen=new System.Collections.Generic.List<(string kopf,string text,int farbe)>();
  void Zeile(string kopf,string text,int farbe=Text)=>zeilen.Add((kopf,text,farbe));
  string luecke=f.GruppenLuecke();
  Zeile("Gruppe","Fünf: 1 Tank, 1 Heiler, 3 Schaden oder Unterstützung. "+(luecke==null||luecke==""?"Deine Gruppe ist vollständig.":f.GruppeDa?luecke:"Du bist allein. Gefährten rufst du im Gruppenfenster."),luecke==null||luecke==""?Wasser:Rot);
  Zeile("Gefahren","Der Vorposten ruft mit dem Horn Verstärkung. Das Wehrrad braucht eine Hand. Der Wächter wird mit dem Wasser stärker.");
  Zeile("Ohne Halten","Statt das Rad zu halten, setzt ein Keil für "+Fahrt.KeilPreis+" Splitter es fest. Du hast "+s.splitter+".");
  Zeile("Rettung","Gefallene hilft die Gruppe auf. Liegen alle, ruft die Glocke euch an den Stollenmund. Besiegte Gegner bleiben besiegt.");
  Zeile("Zugang",(drin?f.g.hochwasser:f.MuehleHochwasser)?"Heute Hochwasser: Der Hauptstollen ist gesperrt, der Seitenstollen im Westen ist frei.":"Der Hauptstollen ist trocken. Hochwasser herrscht an zwei von sieben Tagen.");
  Zeile("Beute",(muehlenWahl==0?"Zwei Fundstücke, 2 Gischtperlen und 14 Splitter.":muehlenWahl==1?"Drei Fundstücke, eines legendär, 3 Gischtperlen und 20 Splitter. Beim ersten Mal Glockenerz für die Schmiede.":"Drei bis vier Fundstücke, 4 Gischtperlen und 26 Splitter, beim ersten Mal Glockenerz; das vierte bei unter 15 Minuten Kampfzeit.")+(f.MuehleBeuteFrei?" Heute noch voll.":" Heute schon geholt, es bleiben 4 Splitter."));
  Zeile("Erinnerung",f.MuehlenErinnerung(muehlenWahl)??"Sie liegt in der Truhe. Jeder Grad bewahrt eine andere.",f.MuehlenErinnerung(muehlenWahl)!=null?Elfen:Grau);
  // Alle Angaben im selben Grad: der größte, mit dem sie bis zu den Knöpfen passen
  const string vorweg="Oben ist die Flut längst vorbei. Unten hört die Flutnacht nie auf: Wer hineingeht, erlebt sie von vorn.";
  int grad0=17;float Hoch(int g){float z=g*u.textSkala*1.3f,h=drin?0:u.Zeilen(vorweg,b,g)*z+10;foreach(var q in zeilen)h+=u.Zeilen(q.text,b-170,g)*z+12;return h;}
  while(grad0>13&&Hoch(grad0)>ende-y)grad0--;
  float hz=grad0*u.textSkala*1.3f,luft=Clamp((ende-y-Hoch(grad0))/8,0,10);
  if(!drin)y=u.Absatz(vorweg,x,y,b,grad0,Elfen,0,1.3f)+10+luft;
  foreach(var q in zeilen){
   u.Wort(q.kopf,x,y,Min(grad0,16),Gold,4,0,0,1,160);y=u.Absatz(q.text,x+170,y,b-170,grad0,q.farbe,0,1.3f);
   u.Grund(x,y-hz*.5f+5+luft*.5f,b,1,Linie,.35f);y+=12+luft;
  }
  y=ende;
  if(drin){
   u.Wort("Kampfzeit "+TimeSpan.FromSeconds(f.k.muehle.dauer).ToString(@"mm\:ss")+"    ·    "+f.MuehlenStandText(),x,y+16,16,Elfen);y+=52;
   if(u.Knopf("Zum Glockenbruch",x,y,b/2-8,46,false,f.k.gefahr<=0&&!f.Liegend))Plan(()=>{if(!Speichern()||!f.MuehleVerlassen())return;Einschiffen(f);});
   if(u.Knopf("Weiter",x+b/2+8,y,b/2-8,46,true))Fortfahren();
   u.Wort("Der Lauf bleibt stehen, bis du einen neuen beginnst.",x,y+66,14,Grau);return;
  }
  for(int i=0;i<3;i++){
   int siege=s.muehlenSiege[i];if(u.Knopf(Fahrt.MuehlenGrad[i]+(siege>0?"   ·   "+siege+"×":""),x+i*(b+10)/3,y+4,(b-20)/3,40,muehlenWahl==i))muehlenWahl=i;}
  y+=60;bool offen=lauf!=null&&!lauf.gewonnen&&lauf.muehle.grad==muehlenWahl;int grad=muehlenWahl;
  void Hinein(bool neu)=>Plan(()=>{if(!Speichern()||!f.MuehleBetreten(grad,neu))return;muehlenWahl=-1;Einschiffen(f);});
  if(u.Knopf(offen?"Lauf fortsetzen":"Eintreten",x,y,b/2-8,46,true,f.k.gefahr<=0))Hinein(false);
  if(offen){if(u.Knopf("Neu beginnen",x+b/2+8,y,b/2-8,46,false,f.k.gefahr<=0))Hinein(true);}
  else if(u.Knopf("Gruppe ansehen",x+b/2+8,y,b/2-8,46))Fenster("gruppe");
  u.Wort(lauf!=null&&!lauf.gewonnen&&!offen?"Der angefangene Lauf ("+Fahrt.MuehlenGrad[lauf.muehle.grad]+") endet, wenn du hier eintrittst.":s.muehlenBest[grad]>0?"Beste Kampfzeit: "+TimeSpan.FromSeconds(s.muehlenBest[grad]).ToString(@"mm\:ss"):"Noch nicht bezwungen.",x,y+66,14,Grau);
 }
}
public partial class Fahrt {
 public string MuehlenStandText()=>k.gewonnen?"Mühlwächter gefallen":k.muehle.offen?"Wehr offen":"Wehr "+RoundToInt(k.muehle.wehr*100)+" %"+(k.muehle.keil?" (Keil)":"");
}
}
