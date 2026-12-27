using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wirkung der Spielmann-Künste. Die Einhängepunkte ruft das gemeinsame Klassengerüst; ohne diese Klasse ist hier nichts aktiv.
public partial class Fahrt {
 [NonSerialized] public int taktschlaege,imTakt; // für Proben: Schläge mit Wirkung, Künste genau auf den Schlag
 public float Takthoehe{get=>p.klassenstand>=0&&p.klassenstand<=100?p.klassenstand:0;set=>p.klassenstand=value;}
 // Vor der Einweisung trägt der Takt nicht.
 internal void TaktDazu(float menge){
  if(!KlassenkraftFrei)return;int vor=Spielmannslehre.Lage(Takthoehe);Takthoehe=Min(100,Takthoehe+menge);
  int nun=Spielmannslehre.Lage(Takthoehe);if(nun>vor)SpielMelden("lage",p.ort,1.2f,nun);
 }
 // Künste 0 bis 5 im Augenblick der Wirkung. Für den Schlag zählt, wann die Kunst ausgelöst wurde, nicht wann sie trifft.
 internal void SpielSenden(int i,Vector2 ziel,Vector2 hand,float h){
  if(i==0){SpielKlinge(hand,h);return;}
  bool drauf=KlassenkraftFrei&&Spielmannslehre.ImTakt(k.Bild-p.aktion);float mal=drauf?Spielmannslehre.ImTaktKraft:1;
  if(i>1&&KlassenkraftFrei&&Spielmannslehre.Lage(Takthoehe)>0)Lerne(4);
  if(drauf){imTakt++;SpielMelden("drauf",p.ort,.9f,i);}
  TaktDazu(drauf?Spielmannslehre.TaktGetroffen:Spielmannslehre.TaktKunst);
  if(i==1){
   SpielMelden("schrill",p.ort,Spielmannslehre.Tonweite,i);p.schild=Max(p.schild,Round(fx.hp*Spielmannslehre.Tonschild+fx.kraft*.3f));p.huelle=Max(p.huelle,1.67f);
   for(int j=k.gegner.Count-1;j>=0;j--){
    var m=k.gegner[j];if(!ImBogen(m,Spielmannslehre.Tonweite,Spielmannslehre.Tonbogen))continue;
    Treffer(m,Spielmannslehre.Tonkraft*mal,Spielmannslehre.Farbe,.2f);if(m.hp>0)m.verlangsamt=Max(m.verlangsamt,Spielmannslehre.Tonbremse);
   }
  }else if(i==2){
   float r=TR(2)*fx.radius*.95f,kraft=TK(2)*Spielmannslehre.Wirbelkraft*mal;
   SpielSchlag(p.ort,r,kraft,2,true);
   for(int j=1;j<=TN(2);j++)Nachklingen(p.ort,.34f*j,r,kraft*.6f,2,false,true);
  }else if(i==3){
   var weg=ziel-p.ort;var ort=p.ort+(weg.sqrMagnitude>.01f?weg.normalized:Richtung(p.winkel))*Min(Spielmannslehre.Stossgriff,weg.magnitude);if(!Sicht(p.ort,ort))ort=p.ort;
   float r=TR(3)*Spielmannslehre.Stossweite,kraft=TK(3)*Spielmannslehre.Stosskraft*Lehrweg.Ruf*mal;
   Anstoss("cleave",p.ort,Spielmannslehre.Farbe,3,r:r,ziel:new Vector2(p.winkel,.6f),hoehe:h);SpielSchlag(ort,r,kraft,3,true);
   for(int j=1;j<=TN(3);j++)Nachklingen(ort,.28f*j,r,kraft*.3f,3,false);
  }else if(i==4){
   SpielMelden("weise",p.ort,1.39f*TR(4),4);if(fx.gabe[5])Heile(fx.hp*.18f);
   p.huelle=4;p.schild=Round((fx.hp*Spielmannslehre.Weise+fx.kraft*.32f)*TK(4)*SchutzFaktor*mal);
   p.talentSchildAnzahl=TN(4);p.talentSchildRadius=2.7f*TR(4);p.talentSchildKraft=.95f*TK(4);p.talentSchildArt=TalentRufArt("talentwelle");
   Anstoss("guard",p.ort,Spielmannslehre.Farbe,r:1.39f*TR(4));
  }else if(i==5){
   int n=Spielmannslehre.Finalringe+TN(5);float r=TR(5)*Spielmannslehre.Finalweite,kraft=TK(5)*Spielmannslehre.Finalkraft*mal;
   for(int j=0;j<n;j++)Nachklingen(p.ort,.02f+Spielmannslehre.Schlag/3*j,r*(1+.3f*Min(j,3)),kraft,5,false,true);
  }
 }
 void SpielKlinge(Vector2 hand,float h){
  bool dritte=p.stufe==0;float r=dritte?Spielmannslehre.Drittweite:Spielmannslehre.Grundweite,kraft=dritte?Spielmannslehre.Drittkraft:Spielmannslehre.Grundkraft;int n=0;float vorn=9;
  for(int j=k.gegner.Count-1;j>=0;j--){
   var m=k.gegner[j];if(!ImBogen(m,r,Spielmannslehre.Grundbogen))continue;vorn=Min(vorn,Vector2.Distance(m.ort,p.ort)-m.r);
   Aufprall(m,kraft,Spielmannslehre.Farbe,dritte,n>0,hand,h);n++;
  }
  Anstoss("cleave",p.ort,Spielmannslehre.Farbe,0,r:r,ziel:new Vector2(p.winkel,Spielmannslehre.Grundbogen),hoehe:h);SpielMelden(dritte?"schwer":"klinge",p.ort,r);
  Hausstoss(p.ort,p.ort+Richtung(p.winkel)*Max(0,Min(vorn,r+.7f)),kraft,false);Klingenprall(r,Spielmannslehre.Grundbogen,vorn);
  if(n>0){TaktDazu(dritte?Spielmannslehre.TaktDritter:Spielmannslehre.TaktTreffer);if(fx.relikt==0)Welle(p.ort,2.391f,.53f,Spielmannslehre.Farbe,.047f);}
 }
 // Trifft alle im Umkreis; "erster" unterbricht bei Kreistanz und Ausfallschritt schwache Gegner.
 void SpielSchlag(Vector2 ort,float r,float kraft,int kunst,bool erster){
  int alt=letzteKunst;letzteKunst=kunst;SpielMelden(kunst==0?"tanz":kunst==5?"akkord":kunst==3?"stoss":"kreis",ort,r,kunst);
  for(int j=k.gegner.Count-1;j>=0;j--){
   var m=k.gegner[j];if(m.hp<=0||Vector2.Distance(m.ort,ort)>r+.5f*m.r||!Sicht(ort,m.ort))continue;
   Treffer(m,kraft,Spielmannslehre.Farbe,kunst==0?.03f:kunst==3?.2f:.1f,ort);
   if(m.hp>0&&erster&&m.Boss<0&&!m.elite){m.ritt=0;if(m.gesang>0)Unterbrich(m);m.starr=Max(m.starr,kunst==3?.8f:.6f);}
  }
  if(kunst>0)Hausrad(ort,r,kraft,false);letzteKunst=alt;
 }
 // Nur das Trostlied heilt selbst; die anderen Wege nutzen die Wirkung ihrer Rolle.
 internal bool SpielRolle(int i,int wer){
  if(Spielweise!=Spielmannslehre.Trostlied||wer<0||i>1)return false;
  if(i==1){SchildAn(wer,fx.hp*.16f+fx.kraft*.7f,0);TaktDazu(Spielmannslehre.TaktHeilung);return true;}
  if(Lebenvon(wer)>.995f)return false; // die gemeinsame Regel nennt den Grund
  HeileAn(wer,(fx.hp*.2f+fx.kraft*1.1f)*Spielmannslehre.TrostHeilkraft,0);TaktDazu(Spielmannslehre.TaktHeilung);return true;
 }
 internal void SpielTick(float dt){
  // Beim Üben der Klassenkraft sinkt der Takt langsamer: Auch wer erst eine Kunst nutzt, muss den Refrain erreichen.
  bool kampf=k.gefahr>0,uebt=kampf&&AktiveLehre?.schritt==4;Takthoehe=MoveTowards(Takthoehe,0,(uebt?Spielmannslehre.SinkenUeben:!kampf?Spielmannslehre.SinkenRuhe:Takthoehe>Spielmannslehre.Refrain?Spielmannslehre.SinkenOben:Spielmannslehre.Sinken)*dt);
  for(int i=k.nachklaenge.Count-1;i>=0;i--){
   var w=k.nachklaenge[i];w.nach-=dt;if(w.nach>0)continue;k.nachklaenge.RemoveAt(i);if(p.hp>0&&w.ziel<0)SpielSchlag(w.mit?p.ort:w.ort,w.r,w.kraft,w.kunst,false);
  }
  if(kampf&&p.hp>0&&KlassenkraftFrei&&k.Schlag(Spielmannslehre.Schlag))Taktschlag();
 }
 void Taktschlag(){
  int lage=Spielmannslehre.Lage(Takthoehe);SpielMelden("schlag",p.ort,lage>0?1.1f:.7f,lage);if(lage==0)return;
  bool voll=lage==2;taktschlaege++;
  if(Spielweise==Spielmannslehre.Taktgeber)SpielMacht(p.ort,voll?Spielmannslehre.GeberTusch:Spielmannslehre.GeberMacht,Spielmannslehre.GeberDauer);
  else if(Spielweise==Spielmannslehre.Trostlied)SpielTrost(p.ort,fx.hp*(voll?Spielmannslehre.TrostTusch:Spielmannslehre.TrostHeilung),0);
  else if(Spielweise==Spielmannslehre.Klingentanz)SpielSchlag(p.ort,Spielmannslehre.TanzWeite,voll?Spielmannslehre.TanzTusch:Spielmannslehre.TanzKraft,0,false);
 }
 // Stärkungen stapeln sich nicht: Eine stärkere, die noch läuft, bleibt unverändert.
 void SpielMacht(Vector2 ort,float macht,float dauer){
  for(int i=0;i<Gruppenplaetze;i++){
   if(i>0&&Mitglied(i)==null||!Lebt(i)||Vector2.Distance(Ortvon(i),ort)>Spielmannslehre.GeberWeite)continue;
   ref var s1=ref Staerkevon(i);if(s1.machtzeit>.4f&&s1.macht>macht)continue;
   s1.machtzeit=s1.macht==macht?Max(s1.machtzeit,dauer):dauer;s1.macht=macht;
  }
 }
 void SpielTrost(Vector2 ort,float menge,int von){
  for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.995f&&Vector2.Distance(Ortvon(i),ort)<=Spielmannslehre.TrostWeite)HeileAn(i,menge,von);
 }
 internal void SpielEntfernen(){k.nachklaenge?.Clear();}
 // Begleiter: Alle acht Sekunden im Kampf ist ein Lied fertig. Jannis treibt die Gruppe an, Wiebke tröstet, sobald jemand verletzt ist.
 internal void SpielGefaehrte(Gefaehrte c,float dt){
  c.klassenstand=Min(100,Max(0,c.klassenstand)+Spielmannslehre.BegleiterTakt*dt);if(c.klassenstand<100)return;
  if(c.Rolle==Rolle.Stuetze)SpielMacht(c.ort,Spielmannslehre.BegleiterMacht,Spielmannslehre.BegleiterMachtDauer);
  else if(c.Rolle==Rolle.Heiler){
   bool noetig=false;for(int i=0;i<Gruppenplaetze;i++)noetig|=(i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.9f&&Vector2.Distance(Ortvon(i),c.ort)<=Spielmannslehre.TrostWeite;
   if(!noetig)return;SpielTrost(c.ort,fx.hp*Spielmannslehre.BegleiterHeilung,c.platz);
  }else return;
  c.klassenstand=0;SpielMelden("akkord",c.ort,3);
 }
}
}
