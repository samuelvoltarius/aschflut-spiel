using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 int stoffSeite,stoffSeiteTab;
 Vector2 klickStart;
 bool vorgemerkt;
 static readonly string[] bahnname={"Schärpe","Schleppe rechts","Schleppe links","Ärmel rechts","Ärmel links"};
 void BlickStoff(int nr){
   if(referenz)Referenz(false,false);
   Ausschnitt(nr);
   if(nr==10)zoomZiel=.605f;
   else if(nr==11){zoomZiel=.578f;versatz.y=.153f;}
 }
 void StartPflege(Pflege.Typ welche,int seite){
   var p=held.pflege;
   stoffSeite=seite;rissKlick=false;
   if(p.Beginne(welche,seite)){
     BlickStoff(welche==Pflege.Typ.Bund?11:welche==Pflege.Typ.Schleppe?8:1);
     if(welche==Pflege.Typ.Schleppe){zoomZiel=1.356f;versatz.y=-.373f;}
     if(welche==Pflege.Typ.Bund){zielWinkel=seite==0?-.291f:.291f;}
   }else Hinweis(p.hinweis??"Hände belegt");
 }
 void Faserprobe(bool innen){
   if(held.pflege.Beschaeftigt)held.pflege.Abbruch();
   for(int i=0;i<4;i++)held.lagen[i]=!innen;
   held.Anziehen();BlickStoff(2);rissKlick=false;
 }
 bool Schneiden(int id,float x,float y){
   var item=held.gewebe.bahnen[id];
   if(!held.lagen[item.lage]||item.verbrannt>=1){Hinweis("Diese Stofflage ist abgelegt");return false;}
   // Presets try adjacent, intact rows. Direct hits still use the
   // exact clicked point and never move to a neighbouring panel.
   bool ok=false;
   for(int i=0;i<item.nx&&!ok;i++){
      float u=x+((i%2==0?1:-1)*((i+1)/2))/(float)item.nx;
      if(u>.02f&&u<.98f)ok=item.RissHier(u,y);
   }
   if(!ok){Hinweis("An dieser Stelle ist kein Stoff übrig");return false;}
   held.pflege.hinweis=bahnname[id]+" · Riss "+item.kerben.Count;
   return true;
 }
 partial void Bandtreffer(Nahtsuche.Treffer hit,ref bool erkannt);
 partial void Schnitt(Ray r){
   Nahtsuche.Treffer hit;
   if(!Textilpunkt(r,out hit))using(var suche=new Nahtsuche(held,r))hit=suche.Finde();
   if(stoffSeiteTab==2){
      if(Brandklick(hit))rissKlick=false;
      else Hinweis("Hier ist kein unversehrter Stoff erreichbar");
      return;
   }
   bool ok=false;
   if(hit.bahn>=0){
      var b=held.gewebe.bahnen[hit.bahn];
      ok=b.RissHier(hit.uv.x,hit.uv.y);
      if(ok)held.pflege.hinweis=bahnname[hit.bahn]+" · Riss "+b.kerben.Count;
      else Hinweis("Hier ist bereits ein Riss");
   }else{
      Bandtreffer(hit,ref ok);
      if(!ok)ok=held.kerben.Schnitt(hit);
      if(!ok)Hinweis(hit.name=="Haare"?"Für den Haarbrand unter Schaden eine Stelle wählen":hit.name!=null?"Hier ist keine freie Naht sichtbar":"Kein Stoff getroffen");
   }
   if(ok)held.schaden.Tick(0,true);
   if(Test)Log($"Anklicken · {hit.name} · {hit.uv} · {hit.bindung} · {ok}");
 }
 partial void AndereTests(float x,float y,float a,int seite,ref int seiten);
 partial void Stoffversuch(float x,float y,float a){
   int seiten=1;
   var p=held.pflege;var g=held.gewebe;
   float b=(a-8)/2;
   bool innen=!held.lagen[0];
   u.Wort(p.Ablauftext(),x,y+3,23,Elfen,4,0,0,1,a);
   if(p.Beschaeftigt){
    u.Grund(x,y+26,a,2,Linie,.65f);
    u.Grund(x,y+26,a*Clamp01(p.t/p.dauer),2,Gold);
   }
   AndereTests(x,y,a,stoffSeite,ref seiten);
   if(stoffSeiteTab>=seiten)stoffSeiteTab=0;
   if(stoffSeiteTab==0){
     u.Rubrik("Sitz der Strümpfe",x,y+96);
     for(int s=0;s<2;s++){
       var band=held.strick.seiten[s];float l=x+s*(b+8);
       string se=s==0?"Links":"Rechts";
       if(u.Knopf("Strumpf "+se.ToLower(),l,y+115,b,39,p.job==Pflege.Typ.Bund&&p.seite==s,!p.Beschaeftigt&&held.lagen[4],1,14))StartPflege(Pflege.Typ.Bund,s);
       u.Wort(held.lagen[4]?(band.gleiten*1000).ToString("F1")+" mm tiefer":"Abgelegt",l+b/2,y+174,14,held.lagen[4]?Text:Grau,0,1);
     }
     if(u.Knopf(held.lagen[4]?"Strümpfe ablegen":"Strümpfe anlegen",x,y+197,a,35,false,!p.Beschaeftigt,1,14))Umschalten(4);
     u.Rubrik("Stoffbahnen",x,y+268);
     if(u.Knopf("Links",x+153,y+251,78,34,stoffSeite==0,true,1,13))stoffSeite=0;
     if(u.Knopf("Rechts",x+236,y+251,a-236,34,stoffSeite==1,true,1,13))stoffSeite=1;
     if(u.Knopf("Schleppe verhaken",x,y+302,a,37,p.job==Pflege.Typ.Schleppe,held.lagen[2]&&!p.Beschaeftigt))StartPflege(Pflege.Typ.Schleppe,stoffSeite);
     if(u.Knopf("Ärmelriss",x,y+348,b,37,false,held.lagen[3])){Schneiden(stoffSeite==0?4:3,.525f,.281f);BlickStoff(2);}
     if(u.Knopf("Saumriss",x+b+8,y+348,b,37,false,held.lagen[2])){Schneiden(stoffSeite==0?2:1,.662f,.546f);BlickStoff(8);zoomZiel=1.33f;versatz.y=-.347f;}
     if(u.Knopf(rissKlick?"Klickmodus beenden":"Riss per Klick setzen",x,y+394,a,38,rissKlick))rissKlick=!rissKlick;
     string t=rissKlick?"Auf eine sichtbare Stoffbahn oder ein Band klicken. Ziehen dreht die Figur.":p.belegt?"Wechsle zu Entspannt. Die Figur richtet die Kleidung bei freien Händen.":!held.lagen[4]?"Für den Rutschtest zuerst die Strümpfe anlegen.":"Die Seite ist aus der Sicht der Figur angegeben. Z schaltet die Zeitlupe ein.";
     u.Absatz(t,x+1,y+456,a-2,14,Text,0,1.36f);
   }
   if(u.Knopf(innen?"Ensemble anlegen":"Dessous testen",x,y+518,b,39,innen,true,1,13))Faserprobe(!innen);
   if(u.Knopf("Neues Teststück",x+b+8,y+518,b,39,false,true,1,13)){
     p.Teststueck();rissKlick=false;
   }
   if(u.Knopf("Entspannt",x,y+566,b,34,folge=="atelier",true,1,13)){
     if(referenz)Referenz(false,false);SpielerPose("atelier");
   }
   if(u.Knopf("Stoffwerte   F4",x+b+8,y+566,b,34,false,true,1,13)){leiste=3;labor=3;}
 }
}
}