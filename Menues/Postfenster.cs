using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Poststelle am Markt (Einzelspiel) und dasselbe Blatt für die gemeinsame Welt (Spiel/Netzpost.cs).
public sealed class PostKarte {public int id;public string von="",betreff="",text="",anhang="",stand="",holen="";public bool neu,kannHolen,kannWeg,zurueck;}
public partial class Ablauf {
 int postOrt,postReiter,postWahl,postZiel=-1,postWare,postMenge=1,postArt;string postMeldung="";
 static readonly string[] PostReiter={"Eingang","Aufgeben","Unterwegs"},PostArten={"An mich, postlagernd","An den Markt verkaufen","Beim Markt bestellen"};
 void PostZeile(){int ort=fahrt.PostStelle();if(ort<0)return;int n=fahrt.PostUngelesen(ort);if(Handlung("Post"+(n>0?" · "+n+(n==1?" Sendung":" Sendungen"):""))){postOrt=ort;postReiter=n>0?0:1;postWahl=0;postMeldung="";Fenster("post");}}
 static string PostDauer(float sek,bool vor=false){float tage=sek/TalfaunaTal.TagLaenge;return tage>=1.5f?Mathf.CeilToInt(tage)+(vor?" Tagen":" Tage"):Mathf.Max(1,Mathf.CeilToInt(tage*24))+" Std.";}
 PostKarte PostKarteVon(PostSendung x){
  var f=fahrt;var a=new PostKarte{id=x.id,von=x.vonName,betreff=x.betreff,text=x.text,neu=!x.gelesen};
  if(x.ware>=0)a.anhang=x.menge+" × "+Fahrt.Jagdstoffe[x.ware];if(x.gold>0)a.anhang+=(a.anhang==""?"":" und ")+x.gold+" Münzen";
  a.kannHolen=x.Anhang&&x.stand==1;a.holen=x.nachnahme>0?"Bezahlen und abholen · "+x.nachnahme:"Abholen";a.zurueck=a.kannHolen&&x.Paket&&x.bezug==0&&!x.vonSpieler;
  a.stand=x.stand==2?(x.abgeholt?"abgeholt":"gelesen"):x.frist>0?"liegt noch "+PostDauer(x.frist-f.FolgenZeitpunkt):"liegt bereit";return a;
 }
 // Links die Liste, rechts die gewählte Sendung. 1 abholen, 2 zurückschicken, 3 neu gewählt, 4 löschen. Lange Texte rollen.
 int PostBlatt(string rolle,float x,float y,float b,float h,List<PostKarte> l,ref int wahl,bool frei=true){
  if(l.Count==0){u.Wort("Für dich liegt hier keine Sendung.",x+4,y+24,16,Grau);return 0;}
  int tat=0;const float links=356,zh=58;int id=wahl;if(!l.Exists(q=>q.id==id)){wahl=l[0].id;tat=3;}
  float yy=u.Rolle(rolle,x,y,links,h);
  foreach(var q in l){
   if(u.Zeile(x,yy,links-14,zh-6,q.id==wahl)){wahl=q.id;tat=3;}
   u.Raute(x+16,yy+26,5,q.neu?Gold:Grau,1,q.neu);u.Wort(q.betreff,x+32,yy+17,16,q.neu?Elfen:Text,q.neu?1:0,0,0,1,links-60);string kurz=q.von+"  ·  "+q.stand.Split(',')[0];u.Wort(u.Breite(kurz,13)>links-60?q.von:kurz,x+32,yy+38,13,Grau,0,0,0,1,links-60);yy+=zh;
  }
  u.RollEnde(yy);id=wahl;var w=l.Find(q=>q.id==id);if(w==null)return tat;
  float rx=x+links+18,rb=b-links-18;u.Mulde(rx,y,rb,h,.6f,Stil.Bronze,.3f);
  u.Wort(w.betreff,rx+20,y+30,21,Elfen,3,0,0,1,rb-40);u.Wort("Von "+w.von+"  ·  "+w.stand,rx+20,y+58,14,Grau,0,0,0,1,rb-40);u.Trenner(rx+20,y+76,rb-40,.5f);
  if(tat==3)u.RolleZurueck("posttext");float ende=w.anhang!=""?126:w.kannHolen||w.kannWeg||w.zurueck?80:16;float ty=u.Rolle("posttext",rx+14,y+84,rb-34,h-84-ende);u.RollEnde(u.Absatz(w.text==""?"Ohne Begleittext.":w.text,rx+20,ty+16,rb-52,16,Text));
  if(w.anhang!=""){u.Wort("Anhang",rx+20,y+h-104,14,Gold,1);u.Wort(w.anhang,rx+96,y+h-104,16,Elfen,1,0,0,1,rb-116);}
  if(w.kannHolen&&u.Knopf(w.holen,rx+20,y+h-70,250,44,false,frei))tat=1;
  if(w.zurueck&&u.Knopf("Zurückschicken",rx+284,y+h-70,180,44,false,frei))tat=2;
  if(w.kannWeg&&u.Knopf("Löschen",rx+20,y+h-60,150,40,false,frei,1,14))tat=4;
  return tat;
 }
 void Postseite(){
  var f=fahrt;int ort=f.PostStelle();if(ort<0){Fenster("");return;}postOrt=ort;const float b=960,h=660;
  float x=Platte("Post",f.MarktName(ort),b,h,out float y)+32,br=b-64;if(fenster!="post")return;
  int reiter=u.Reiter(PostReiter,postReiter,x,y+116,460,38);if(reiter!=postReiter){postReiter=reiter;postMeldung="";}
  u.Symbol("muenze",x+br-150,y+135,9,Gold);u.Wort(f.Markt.muenzen+" Münzen",x+br,y+135,17,Elfen,1,2);float yy=y+172,hh=h-230;
  if(postReiter==0){
   var l=new List<PostKarte>();foreach(var q in f.PostHier(ort))l.Add(PostKarteVon(q));int tat=PostBlatt("post",x,yy,br,hh,l,ref postWahl);
   if(postWahl>0&&tat!=1&&tat!=2){var q=f.PostVon(postWahl);if(q!=null&&!q.gelesen&&q.stand==1)f.PostLesen(postWahl);}
   if(tat==1&&f.PostHolen(postWahl,out postMeldung)||tat==2&&f.PostZurueck(postWahl,out postMeldung)){ton.Effekt("tap",.36f);Speichern();}
  }else if(postReiter==1)PostAufgabe(f,ort,x,yy,br);
  else{
   var l=f.PostAufgegeben();if(l.Count==0)u.Wort("Von dir ist gerade nichts unterwegs.",x+4,yy+24,16,Grau);
   float zy=u.Rolle("postweg",x,yy,br,hh);
   foreach(var q in l){u.Mulde(x,zy,br-14,48,.55f,Stil.Bronze,.28f);u.Wort(q.betreff,x+16,zy+24,16,Elfen,1,0,0,1,330);u.Wort(f.MarktName(q.von)+" → "+f.MarktName(q.nach),x+366,zy+24,15,Text,0,0,0,1,330);u.Wort("vor "+PostDauer(f.FolgenZeitpunkt-q.gesendet,true)+" aufgegeben",x+br-30,zy+24,14,Grau,0,2);zy+=54;}
   u.RollEnde(zy);
  }
  u.Wort(postMeldung==""?"Pakete fahren mit dem Handelswagen. Briefe sind schneller.":postMeldung,x,y+h-30,15,postMeldung==""?Grau:Gold,postMeldung==""?0:1,0,0,1,br);
 }
 void PostAufgabe(Fahrt f,int ort,float x,float y,float b){
  var ziele=new List<int>();for(int i=0;i<5;i++)if(i!=ort&&f.MarktOrt(i))ziele.Add(i);if(ziele.Count==0)return;if(!ziele.Contains(postZiel))postZiel=ziele[0];
  u.Wort("Was möchtest du tun?",x,y+12,15,Gold,1);for(int i=0;i<3;i++)if(u.Knopf(PostArten[i],x+i*(b/3),y+28,b/3-10,42,postArt==i)){postArt=i;postMeldung="";}
  u.Wort("Wohin?",x,y+98,15,Gold,1);float zb=b/ziele.Count;for(int i=0;i<ziele.Count;i++)if(u.Knopf(f.MarktName(ziele[i]),x+i*zb,y+114,zb-10,42,postZiel==ziele[i],true,1,14))postZiel=ziele[i];
  u.Wort("Welche Ware?",x,y+184,15,Gold,1);for(int i=0;i<6;i++){float kx=x+i%3*(b/3),ky=y+200+i/3*50;if(u.Knopf(Fahrt.Jagdstoffe[i]+"  ·  "+f.s.vorrat[i]+" bei dir",kx,ky,b/3-10,42,postWare==i,true,1,14))postWare=i;}
  int grenze=postArt==2?Fahrt.PostMenge:Mathf.Clamp(f.s.vorrat[postWare],1,Fahrt.PostMenge);postMenge=Mathf.Clamp(postMenge,1,grenze);
  u.Wort("Menge",x,y+330,15,Gold,1);if(u.Knopf("−",x+80,y+310,44,40,false,postMenge>1))postMenge--;u.Wort(""+postMenge,x+152,y+330,20,Elfen,1,1);if(u.Knopf("+",x+180,y+310,44,40,false,postMenge<grenze))postMenge++;
  u.Wort("Porto "+Fahrt.PostPorto+" Münze  ·  höchstens "+Fahrt.PostMenge+" Stück je Paket",x+250,y+330,15,Text,0,0,0,1,b-250);
  bool geht=postArt==2||f.s.vorrat[postWare]>=postMenge;
  if(u.Knopf(postArt==2?"Bestellung abschicken":"Paket aufgeben",x,y+372,270,46,false,geht)){
   bool ok=postArt==2?f.PostBestellen(postZiel,postWare,postMenge,out postMeldung):f.PostPaket(postZiel,postWare,postMenge,postArt==1,out postMeldung);if(ok){ton.Effekt("tap",.36f);Speichern();}
  }
  if(!geht)u.Wort("Davon hast du nichts bei dir.",x+290,y+396,15,Grau);
 }
}
}
