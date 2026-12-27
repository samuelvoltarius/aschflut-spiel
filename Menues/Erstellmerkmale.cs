using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Reiter „Haltung“, „Zeichen“ und „Schmuck“ der Charaktererstellung (O34). Namen und Grenzen stehen in Spiel/Merkmale.cs.
public partial class Ablauf {
 int erKleidTab;
 void ErHaltung(float x,float y,float b,float ende){
  float t=u.textSkala,h=44+8*(t-1);var g=er.g;var n=Merkmale.HaltungNamen;
  for(int i=0;i<n.Length;i++){if(ErKarte("haltung"+i,n[i],null,x,y,b,h,g.haltung==i)&&g.haltung!=i){g.haltung=i;ErGeaendert();}y+=h+7;}
  if(EKnopf("haltungfest",erFest[ErX+17]?"Haltung bleibt beim Zufall":"Zufall darf die Haltung ändern",x,y+4,b,34+7*(t-1),erFest[ErX+17],true,14))erFest[ErX+17]=!erFest[ErX+17];y+=48+7*(t-1);
  ErAbsatz(Merkmale.HaltungText[g.haltung]+" Sie zeigt sich im Stehen, Gehen und Reden. Im Kampf gilt die Kampfstellung.",x,y,b,ende);
 }
 // Eine Wahlzeile; ändert sich der Wert, geht er in Verlauf, Datei und Figur.
 void ErZeile(string id,string name,string[] liste,ref int wert,float x,ref float y,float b,int fest,Func<int,Color> farbe=null){
  int w=EWahl(id,name,liste,wert,x,y,b,ref erFest[ErX+fest],true,farbe);y+=EWahlHoehe;if(w!=wert){wert=w;ErGeaendert();}
 }
 void ErZeichen(float x,float y,float b,float ende){
  var g=er.g;ErZeile("zeichen","Bemalung",Merkmale.ZeichenNamen,ref g.zeichen,x,ref y,b,11);
  if(g.zeichen>0)ErZeile("zeichenton","Farbe der Bemalung",Merkmale.ZeichentonNamen,ref g.zeichenton,x,ref y,b,12,i=>Merkmale.Ton(i));
  ErZeile("merkmal","Merkmal des Volkes: "+Erstellwahl.Volk(g.volk).name,Merkmale.VomVolk(g.volk),ref g.merkmal,x,ref y,b,13);
  if(g.volk==2){ErFormregler((int)Figurform.F.Ohrspitzen,x,ref y,b);}
  ErAbsatz("Beides ist nur Aussehen und gibt keinen Vorteil.",x,y,b,ende,Grau,14);
 }
 void ErSchmuck(float x,float y,float b,float ende){
  var g=er.g;var ohr=(string[])Merkmale.OhrNamen.Clone();if(er.mann)ohr[0]="Ohne Schmuck";
  ErZeile("ohr","Ohren",ohr,ref g.ohr,x,ref y,b,14);ErZeile("stirn","Stirn",Merkmale.StirnNamen,ref g.stirn,x,ref y,b,15);
  if(g.ohr>1||g.stirn>0)ErZeile("metall","Metall und Stein",Merkmale.MetallNamen,ref g.metall,x,ref y,b,16,i=>Merkmale.Metall(i));
  ErAbsatz("Dieser Schmuck gehört zu deinem Gesicht. Ringe und Ketten mit Wirkung findest du später.",x,y,b,ende,Grau,14);
 }
 void ErZufallZeichen(System.Random r){
  var g=er.g;if(!erFest[ErX+11])g.zeichen=r.Next(2)==0?0:r.Next(Merkmale.ZeichenNamen.Length);if(!erFest[ErX+12])g.zeichenton=r.Next(Merkmale.ZeichentonNamen.Length);if(!erFest[ErX+13])g.merkmal=r.Next(2)==0?0:r.Next(Merkmale.JeVolk);
 }
 void ErZufallSchmuck(System.Random r){
  var g=er.g;if(!erFest[ErX+14])g.ohr=r.Next(Merkmale.OhrNamen.Length);if(!erFest[ErX+15])g.stirn=r.Next(2)==0?0:r.Next(Merkmale.StirnNamen.Length);if(!erFest[ErX+16])g.metall=r.Next(Merkmale.MetallNamen.Length);
 }
}
}
