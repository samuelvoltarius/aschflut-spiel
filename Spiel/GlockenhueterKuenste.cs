using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wirkung der Glockenhüter-Künste. Die Einhängepunkte ruft das gemeinsame Klassengerüst; ohne diese Klasse ist hier nichts aktiv.
public partial class Fahrt {
 [NonSerialized] readonly Dictionary<int,Vector2> gelaeutert=new Dictionary<int,Vector2>(); // Gegnernummer: x Stufen, y Restzeit
 [NonSerialized] public int nachhalle; // für Proben
 public float Klang{get=>p.klassenstand>=0&&p.klassenstand<=100?p.klassenstand:0;set=>p.klassenstand=value;}
 public int Gelaeutert(Wache m)=>m!=null&&Spielweise==Glockenlehre.Laeuterung&&gelaeutert.TryGetValue(m.id,out var v)?(int)v.x:0;
 // Vor der Einweisung schwingt die Glocke nicht mit.
 internal void KlangDazu(float menge){
  if(!KlassenkraftFrei)return;int vor=Glockenlehre.Lage(Klang);Klang=Min(100,Klang+menge);
  if(Glockenlehre.Lage(Klang)>vor)GlockMelden("klang",p.ort,1.1f,Glockenlehre.Lage(Klang));
 }
 // Schlägt die Glocke an: verbraucht den Klang bis zur erreichten Marke und nennt die Zahl der Nachhalle.
 int Anschlagen(){
  int n=KlassenkraftFrei?Glockenlehre.Lage(Klang):0;if(n==0)return 0;
  Klang-=n==2?Glockenlehre.Vollklang:Glockenlehre.Anklang;Lerne(4);return n;
 }
 void Nachklingen(Vector2 ort,float nach,float r,float kraft,int kunst,bool nachhall,bool mit=false,int ziel=-1){
  if(k.nachklaenge.Count>=24)k.nachklaenge.RemoveAt(0);
  k.nachklaenge.Add(new Nachklang{ort=ort,nach=nach,r=r,kraft=kraft,kunst=kunst,nachhall=nachhall,mit=mit,ziel=ziel});
 }
 // Künste 0 bis 5 im Augenblick des Schlags. "hand" und "h" sind Ort und Höhe des Hammerkopfs.
 internal void GlockSenden(int i,Vector2 ziel,Vector2 hand,float h){
  if(i==0){GlockHammer(hand,h);return;}
  if(i==1){
   GlockMelden("hell",p.ort,Glockenlehre.Handweite,i);int n=0;p.schild=Max(p.schild,Round(fx.hp*Glockenlehre.Handschirm+fx.kraft*.3f));p.huelle=Max(p.huelle,1.67f);
   for(int j=k.gegner.Count-1;j>=0;j--){
    var m=k.gegner[j];if(!ImBogen(m,Glockenlehre.Handweite,Glockenlehre.Handbogen))continue;
    n++;Treffer(m,Glockenlehre.Handkraft,Glockenlehre.Farbe,.3f);if(m.hp<=0)continue;
    m.verlangsamt=Max(m.verlangsamt,Glockenlehre.Handbremse);if(m.Boss<0)m.starr=Max(m.starr,.6f);
   }
   if(n>0)KlangDazu(Glockenlehre.KlangHandglocke);return;
  }
  int hall=Anschlagen();float nh=Glockenlehre.NachhallKraft*(Spielweise==Glockenlehre.Laeuterung?Glockenlehre.LaeuterungNachhall:1);
  if(i==2){
   float r=TR(2)*fx.radius*.95f,kraft=TK(2)*Glockenlehre.Schlagkraft;
   GlockSchlag(p.ort,r,kraft,2,false);
   for(int j=1;j<=TN(2);j++)Nachklingen(p.ort,.38f*j,r,kraft*.6f,2,false,true);
   for(int j=1;j<=hall;j++)Nachklingen(p.ort,Glockenlehre.NachhallNach*j,r*Glockenlehre.NachhallWeite,kraft*nh,2,true,true);
  }else if(i==3){
   var weg=ziel-p.ort;var ort=p.ort+(weg.sqrMagnitude>.01f?weg.normalized:Richtung(p.winkel))*Min(Glockenlehre.Hammergriff,weg.magnitude);if(!Sicht(p.ort,ort))ort=p.ort;
   float r=TR(3)*Glockenlehre.Hammerweite,kraft=TK(3)*Glockenlehre.Hammerkraft*Lehrweg.Ruf;
   Anstoss("cleave",p.ort,Glockenlehre.Farbe,3,r:r,ziel:new Vector2(p.winkel,.7f),hoehe:h);GlockSchlag(ort,r,kraft,3,false);
   for(int j=1;j<=TN(3);j++)Nachklingen(ort,.32f*j,r*1.1f,kraft*.3f,3,false);
   for(int j=1;j<=hall;j++)Nachklingen(ort,Glockenlehre.NachhallNach*j,r*Glockenlehre.NachhallWeite,kraft*nh,3,true);
  }else if(i==4){
   GlockMelden("wand",p.ort,1.39f*TR(4),4);if(fx.gabe[5])Heile(fx.hp*.18f);
   p.huelle=4;p.schild=Round((fx.hp*Glockenlehre.Wand+fx.kraft*.32f)*TK(4)*SchutzFaktor);
   p.talentSchildAnzahl=TN(4);p.talentSchildRadius=2.7f*TR(4);p.talentSchildKraft=.95f*TK(4);p.talentSchildArt=TalentRufArt("talentwelle");
   Anstoss("guard",p.ort,Glockenlehre.Farbe,r:1.39f*TR(4));
   for(int j=1;j<=hall;j++)Nachklingen(p.ort,Glockenlehre.NachhallNach*j,2.8f,nh*1.6f,4,true,true);
  }else if(i==5){
   int n=Glockenlehre.Sturmringe+TN(5);float r=TR(5)*Glockenlehre.Sturmweite,kraft=TK(5)*Glockenlehre.Sturmkraft;
   for(int j=0;j<n;j++)Nachklingen(p.ort,.02f+Glockenlehre.SturmTakt*j,r*(1+.3f*Min(j,3)),kraft,5,false,true);
   for(int j=1;j<=hall;j++)Nachklingen(p.ort,Glockenlehre.SturmTakt*(n-1)+Glockenlehre.NachhallNach*j,r*1.6f,kraft*1.9f*nh,5,true,true);
  }
 }
 bool ImBogen(Wache m,float weite,float bogen){
  float d=Vector2.Distance(m.ort,p.ort);
  return m.hp>0&&d<=weite+m.r&&Sicht(p.ort,m.ort)&&(d<=.72f||Abs(Abstand(p.winkel,Winkel(m.ort-p.ort)))<=bogen+.12f*m.r);
 }
 void GlockHammer(Vector2 hand,float h){
  bool dritte=p.stufe==0;float r=dritte?Glockenlehre.Drittweite:Glockenlehre.Grundweite,kraft=dritte?Glockenlehre.Drittkraft:Glockenlehre.Grundkraft;int n=0;float vorn=9;
  for(int j=k.gegner.Count-1;j>=0;j--){
   var m=k.gegner[j];if(!ImBogen(m,r,Glockenlehre.Grundbogen))continue;vorn=Min(vorn,Vector2.Distance(m.ort,p.ort)-m.r);
   Aufprall(m,kraft,Glockenlehre.Farbe,dritte,n>0,hand,h);n++;
  }
  Anstoss("cleave",p.ort,Glockenlehre.Farbe,0,r:r,ziel:new Vector2(p.winkel,Glockenlehre.Grundbogen),hoehe:h);GlockMelden(dritte?"schwer":"hammer",p.ort,r);
  Hausstoss(p.ort,p.ort+Richtung(p.winkel)*Max(0,Min(vorn,r+.7f)),kraft,false);Klingenprall(r,Glockenlehre.Grundbogen,vorn);
  if(n>0){KlangDazu(dritte?Glockenlehre.KlangDritter:Glockenlehre.KlangTreffer);if(fx.relikt==0)Welle(p.ort,2.391f,.53f,Glockenlehre.Farbe,.047f);}
 }
 // Ein Ring aus Klang. Der erste Schlag einer Kunst unterbricht schwache Gegner, der Nachhall trägt die Eigenart des Weges.
 void GlockSchlag(Vector2 ort,float r,float kraft,int kunst,bool nachhall){
  int alt=letzteKunst;letzteKunst=kunst;GlockMelden(nachhall?"nachhall":kunst==3?"fall":"glocke",ort,r,kunst);int n=0;
  for(int j=k.gegner.Count-1;j>=0;j--){
   var m=k.gegner[j];if(m.hp<=0||Vector2.Distance(m.ort,ort)>r+.5f*m.r||!Sicht(ort,m.ort))continue;
   n++;Treffer(m,kraft,Glockenlehre.Farbe,nachhall?.06f:kunst==3?.24f:.12f,ort);if(m.hp<=0)continue;
   if(nachhall){
    if(Spielweise==Glockenlehre.Bollwerk){HassDazu(m,0,fx.kraft*Glockenlehre.BollwerkHass);m.alarm=Max(m.alarm,5.8f);}
    else if(Spielweise==Glockenlehre.Laeuterung){gelaeutert.TryGetValue(m.id,out var v);gelaeutert[m.id]=new Vector2(Min(Glockenlehre.LaeuterungHoechst,v.x+1),Glockenlehre.LaeuterungDauer);}
   }else if(kunst<=3&&m.Boss<0&&!m.elite){m.ritt=0;if(m.gesang>0)Unterbrich(m);m.starr=Max(m.starr,kunst==3?.9f:.7f);}
  }
  Hausrad(ort,r,kraft,false);letzteKunst=alt;if(!nachhall)return;
  nachhalle++;
  if(kunst==4)GlockSchirm(Glockenlehre.NachhallWand,.62f);
  if(Spielweise==Glockenlehre.Bollwerk&&n>0)GlockSchirm(Glockenlehre.BollwerkSchirm*Min(5,n),Glockenlehre.BollwerkHoechst);
  if(Spielweise==Glockenlehre.Segen)GlockSegen(p.ort,fx.hp*Glockenlehre.SegenHeilung,0);
 }
 // Legt auf den eigenen Schild nach, höchstens bis zum Anteil "bis" des Lebens; ein stärkerer Schild bleibt, wie er ist.
 void GlockSchirm(float anteil,float bis){
  float grenze=fx.hp*bis;if(p.schild<grenze)p.schild=Round(Min(grenze,p.schild+fx.hp*anteil));p.huelle=Max(p.huelle,3);
 }
 void GlockSegen(Vector2 ort,float menge,int von){
  for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.995f&&Vector2.Distance(Ortvon(i),ort)<=Glockenlehre.SegenWeite)HeileAn(i,menge,von);
 }
 // Nur der Segen heilt und schirmt selbst; Bollwerk und Läuterung nutzen die Wirkung ihrer Rolle.
 internal bool GlockRolle(int i,int wer){
  if(Spielweise!=Glockenlehre.Segen||wer<0||i>1)return false;
  if(i==1){SchildAn(wer,fx.hp*.16f+fx.kraft*.7f,0);KlangDazu(Glockenlehre.KlangHeilung);return true;}
  if(Lebenvon(wer)>.995f)return false; // die gemeinsame Regel nennt den Grund
  float menge=(fx.hp*.2f+fx.kraft*1.1f)*Glockenlehre.SegenHeilkraft;HeileAn(wer,menge,0);int hall=Klang>=Glockenlehre.Anklang?1:0;
  if(hall>0){Klang-=Glockenlehre.Anklang;Lerne(4);Nachklingen(Ortvon(wer),Glockenlehre.NachhallNach,1,menge*Glockenlehre.SegenNachheilung,0,true,false,wer);}
  else KlangDazu(Glockenlehre.KlangHeilung);
  return true;
 }
 internal void GlockTick(float dt){
  if(k.gefahr<=0)Klang=MoveTowards(Klang,0,Glockenlehre.Verklingen*dt);
  if(gelaeutert.Count>0)foreach(int id in new List<int>(gelaeutert.Keys)){var v=gelaeutert[id];v.y-=dt;if(v.y<=0||k.Wacht(id)==null)gelaeutert.Remove(id);else gelaeutert[id]=v;}
  for(int i=k.nachklaenge.Count-1;i>=0;i--){
   var w=k.nachklaenge[i];w.nach-=dt;if(w.nach>0)continue;k.nachklaenge.RemoveAt(i);if(p.hp<=0)continue;
   if(w.ziel>=0){nachhalle++;if(Lebt(w.ziel)){HeileAn(w.ziel,w.kraft,0);GlockMelden("nachhall",Ortvon(w.ziel),1.4f);}continue;}
   GlockSchlag(w.mit?p.ort:w.ort,w.r,w.kraft,w.kunst,w.nachhall);
  }
 }
 internal void GlockEntfernen(){k.nachklaenge?.Clear();gelaeutert.Clear();}
 // Begleiter: Die Glocke schwingt im Kampf von selbst auf. Voll angeschlagen schirmt der Tank sich, der Heiler tröstet alle um sich.
 internal void GlockGefaehrte(Gefaehrte c,float dt){
  c.klassenstand=Min(100,Max(0,c.klassenstand)+Glockenlehre.BegleiterKlang*dt);if(c.klassenstand<100)return;
  if(c.Rolle==Rolle.Tank){
   if(c.hp>c.max*.85f)return;SchildAn(c.platz,c.max*Glockenlehre.BegleiterSchirm,c.platz);
   foreach(var m in k.gegner)if(Kaempft(m)&&Vector2.Distance(m.ort,c.ort)<5+m.r)HassDazu(m,c.platz,fx.kraft*Glockenlehre.BollwerkHass);
  }else if(c.Rolle==Rolle.Heiler){
   int n=0;for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.85f&&Vector2.Distance(Ortvon(i),c.ort)<=Glockenlehre.SegenWeite)n++;
   if(n<2)return; // der Klang bleibt stehen, bis er gebraucht wird
   GlockSegen(c.ort,fx.hp*Glockenlehre.BegleiterHeilung,c.platz);
  }else return;
  c.klassenstand=0;GlockMelden("nachhall",c.ort,3);
 }
}
}
