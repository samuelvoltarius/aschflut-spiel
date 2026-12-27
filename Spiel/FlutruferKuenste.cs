using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wirkung der Flutrufer-Künste. Die Einhängepunkte ruft das gemeinsame Klassengerüst; ohne diese Klasse ist hier nichts aktiv.
public partial class Fahrt {
 [NonSerialized] readonly Dictionary<int,float> durchnaesst=new Dictionary<int,float>(); // Gegnernummer, Restzeit
 [NonSerialized] readonly bool[] gefaehrtenEbbe=new bool[Gruppenplaetze]; // Begleiter: das Wasser fällt gerade
 [NonSerialized] public int flutwechsel; // für Probe und Anzeige
 public float Flutstand{get=>p.klassenstand>=0&&p.klassenstand<=100?p.klassenstand:Flutlehre.Ruhe;set=>p.klassenstand=value;}
 int FlutWeg=>Spielweise;
 // Hebt oder senkt das Wasser und gibt den Faktor für die auslösende Kunst zurück. Vor der Einweisung ruht das Wasser.
 float FlutBewegen(float hub){
  if(!KlassenkraftFrei)return 1;
  bool fallend=hub<0;int vor=Flutlehre.Lage(Flutstand);float faktor=Flutlehre.Faktor(Flutstand,fallend,FlutWeg);
  if(fallend&&vor>0)Lerne(4);
  Flutstand=Flutlehre.Nach(Flutstand,hub);int nach=Flutlehre.Lage(Flutstand);
  if(nach!=vor&&nach!=0)FlutGekippt(nach);
  return faktor;
 }
 void FlutGekippt(int lage){
  flutwechsel++;FlutMelden(lage>0?"flutHoch":"flutTief",p.ort,1.6f);
  if(FlutWeg==Flutlehre.Gezeiten&&k.gefahr>0)GezeitenWechsel(lage,0);
 }
 void GezeitenWechsel(int lage,int wer){
  var hier=Ortvon(wer);
  if(lage>0){for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Vector2.Distance(Ortvon(i),hier)<=Flutlehre.WechselWeite){
    ref var s1=ref Staerkevon(i);s1.macht=Max(s1.macht,Flutlehre.WechselMacht);s1.machtzeit=Max(s1.machtzeit,Flutlehre.WechselDauer);}}
  else foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0&&Vector2.Distance(m.ort,hier)<=Flutlehre.WechselWeite){
    m.schwaeche=Max(m.schwaeche,Flutlehre.WechselSchwaeche);m.schwachzeit=Max(m.schwachzeit,Flutlehre.WechselDauer);}
 }
 // Künste 0 bis 5 im Augenblick des Sendens. "hand" und "h" sind Ort und Höhe der Stabspitze.
 internal void FlutSenden(int i,Wache m,Vector2 hand,float h){
  float f=FlutBewegen(Flutlehre.Hub[i]);bool hoch=f>1&&Flutlehre.Fallend(i);float weit=hoch?Flutlehre.FlutWeite:1;
  if(KlassenkraftFrei)f*=Flutlehre.Angriff(i,hoch);
  if(FlutWeg==Flutlehre.Quell&&i!=4)f*=Flutlehre.QuellSchaden;
  var ziel=m?.ort??p.ziel;
  if(i<2){
   FlutMelden("sprung",hand,.5f,i);
   float a=Vector2.Distance(hand,ziel)>.26f&&Vector2.Distance(p.ort,ziel)>.59f?Winkel(ziel-hand):p.winkel;
   var s1=Strahl(hand,a,(i==1?Flutlehre.Stroemung:p.stufe==0?Flutlehre.Schwallkraft:Flutlehre.Grundkraft)*f,Flutlehre.Farbe,i==0?17.5f:15,false,h);
   s1.flug=Max(.4f,Vector2.Distance(hand,ziel));s1.ziel=i==1?.45f:m==null?1.07f:Clamp(m.hoch*.559f,.641f,2.15f);
   if(m==null)s1.getroffen.Add(Freischuss);
   if(i==1){s1.durch=true;s1.r=Flutlehre.StroemungBreite;s1.ende=.8f;}
  }else if(i==2){
   float r=TR(2)*fx.radius*weit,kraft=TK(2)*Flutlehre.Strudelkraft*f;
   FlutBrechen(new Flutwelle{ort=p.ort,r=r,kraft=kraft,art=1,kunst=2});
   for(int j=1;j<=TN(2);j++)Woge(p.ort,.4f*j,r,kraft*.6f,1,2);
   if(FlutWeg==Flutlehre.Quell)BeckenLegen(p.ort,Flutlehre.Beckenweite*TR(2),TK(2)*(hoch?Flutlehre.FlutKraft:1),0);
  }else if(i==3){
   float r=TR(3)*Flutlehre.Wellenweite*weit,kraft=TK(3)*f*Lehrweg.Ruf;bool nass=FlutWeg==Flutlehre.Sturzflut;
   Woge(p.ziel,Flutlehre.WelleNach,r,Flutlehre.Wellenkraft*kraft,0,3,nass);
   Woge(p.ziel,Flutlehre.WelleNach+Flutlehre.RueckNach,r,Flutlehre.Rueckkraft*kraft,1,3,nass);
   for(int j=0;j<TN(3);j++)Woge(p.ziel+Richtung(p.winkel+(j%2==0?1:-1)*PI*.5f)*1.3f,Flutlehre.WelleNach+.3f+.25f*j,r*.8f,1.5f*kraft,0,3);
  }else if(i==4){
   p.huelle=4;p.schild=Round((fx.hp*Flutlehre.Mantel+fx.kraft*.32f)*TK(4)*SchutzFaktor*f);if(fx.gabe[5])Heile(fx.hp*.18f);
   p.talentSchildAnzahl=TN(4);p.talentSchildRadius=2.7f*TR(4);p.talentSchildKraft=.95f*TK(4);p.talentSchildArt="talentwelle";
   Anstoss("guard",p.ort,Flutlehre.Farbe,r:1.39f*TR(4));
  }else if(i==5){
   int n=Flutlehre.Springwellen+TN(5);float r=TR(5)*Flutlehre.Springweite*weit,kraft=TK(5)*Flutlehre.Springkraft*f;
   for(int j=0;j<n;j++){Woge(p.ort,.06f+Flutlehre.SpringTakt*j,r*Lerp(.55f,1,Min(1,j/3f)),kraft,0,5);k.flutwellen[k.flutwellen.Count-1].mit=true;}
  }
 }
 void Woge(Vector2 ort,float nach,float r,float kraft,int art,int kunst,bool naesst=false){
  if(k.flutwellen.Count>=24)k.flutwellen.RemoveAt(0);
  k.flutwellen.Add(new Flutwelle{ort=ort,nach=nach,r=r,kraft=kraft,art=art,kunst=kunst,naesst=naesst});
 }
 void FlutBrechen(Flutwelle w){
  if(w.mit)w.ort=p.ort;
  letzteKunst=w.kunst;FlutMelden(w.art==1?"strudel":"woge",w.ort,w.r,w.kunst);
  for(int j=k.gegner.Count-1;j>=0;j--){
   var m=k.gegner[j];if(m.hp<=0||Vector2.Distance(m.ort,w.ort)>w.r+.5f*m.r||!Sicht(w.ort,m.ort))continue;
   // Der Sog stößt aus der Gegenrichtung, damit der Gegner zur Mitte rutscht.
   Treffer(m,w.kraft,Flutlehre.Farbe,w.art==1?.17f:w.kunst==3?.2f:.06f,w.art==1?m.ort+(m.ort-w.ort):w.ort);
   if(m.hp<=0)continue;
   if(w.naesst)durchnaesst[m.id]=Flutlehre.Nassdauer;
   if(w.art==1)m.verlangsamt=Max(m.verlangsamt,Flutlehre.StrudelBremse);
   if(w.kunst<=3&&m.Boss<0&&!m.elite){m.ritt=0;if(m.gesang>0)Unterbrich(m);if(w.kunst==2)m.starr=Max(m.starr,.7f);}
  }
  Hausrad(w.ort,w.r,w.kraft,false);
 }
 void BeckenLegen(Vector2 ort,float r,float kraft,int von){
  k.quellbecken.RemoveAll(b=>b.von==von);
  k.quellbecken.Add(new Quellbecken{ort=ort,r=r,kraft=kraft,rest=Flutlehre.Beckendauer,takt=1,von=von});
 }
 // Nach einem Treffer der Spielfigur: Grundangriff bringt etwas mehr Fokus, die Unterströmung bremst.
 internal void FlutTreffer(Wache m){
  if(letzteKunst==0)Fokus(Flutlehre.GrundFokus);
  else if(letzteKunst==1&&m.hp>0)m.verlangsamt=Max(m.verlangsamt,Flutlehre.StroemungBremse);
 }
 internal float FlutSchadensfaktor(Wache m)=>FlutWeg==Flutlehre.Sturzflut&&durchnaesst.ContainsKey(m.id)?1+Flutlehre.Naesse:1;
 // Rollenkünste. Der Quell heilt und schirmt nach dem Flutstand; Gezeiten bewegt nur das Wasser, die Wirkung ist die allgemeine.
 internal bool FlutRolle(int i,int wer,Wache m){
  if(FlutWeg==Flutlehre.Quell&&wer>=0){
   if(i==0&&Lebenvon(wer)<=.995f){float f=FlutBewegen(Flutlehre.HeilHub),menge=(fx.hp*.2f+fx.kraft*1.1f)*Flutlehre.QuellHeilung*f;HeileAn(wer,menge,0);if(f>1)FlutUeberlauf(wer,menge,0);return true;}
   if(i==1){SchildAn(wer,(fx.hp*.16f+fx.kraft*.7f)*FlutBewegen(Flutlehre.SchutzHub),0);return true;}
  }
  if(FlutWeg==Flutlehre.Gezeiten&&(m!=null||i>0))FlutBewegen(i==0?-Flutlehre.GruppenHub:Flutlehre.GruppenHub);
  return false;
 }
 // Bei Flut läuft Heilung auf den am schwersten Verletzten in der Nähe des Ziels über.
 void FlutUeberlauf(int wer,float menge,int von){
  int zweiter=-1;float l=.97f;
  for(int i=0;i<Gruppenplaetze;i++)if(i!=wer&&(i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<l&&Vector2.Distance(Ortvon(i),Ortvon(wer))<=Flutlehre.UeberlaufWeite){l=Lebenvon(i);zweiter=i;}
  if(zweiter>=0)HeileAn(zweiter,menge*Flutlehre.Ueberlauf,von);
 }
 // Becken und Wellen laufen auch nach einem Klassenwechsel sauber aus oder werden von FlutEntfernen gelöscht.
 internal void FlutTick(float dt){
  if(k.gefahr<=0)Flutstand=MoveTowards(Flutstand,Flutlehre.Ruhe,Flutlehre.Ruecklauf*dt);
  if(durchnaesst.Count>0)foreach(int id in new List<int>(durchnaesst.Keys)){float r=durchnaesst[id]-dt;if(r<=0||k.Wacht(id)==null)durchnaesst.Remove(id);else durchnaesst[id]=r;}
  for(int i=k.flutwellen.Count-1;i>=0;i--){var w=k.flutwellen[i];w.nach-=dt;if(w.nach>0)continue;k.flutwellen.RemoveAt(i);if(p.hp>0)FlutBrechen(w);}
  for(int i=k.quellbecken.Count-1;i>=0;i--){
   var b=k.quellbecken[i];b.rest-=dt;b.takt-=dt;
   if(b.takt<=0){b.takt+=1;for(int j=0;j<Gruppenplaetze;j++)if((j==0||Mitglied(j)!=null)&&Lebt(j)&&Lebenvon(j)<.999f&&Vector2.Distance(Ortvon(j),b.ort)<=b.r)HeileAn(j,fx.hp*Flutlehre.Beckenheilung*b.kraft,b.von);}
   if(b.rest<=0)k.quellbecken.RemoveAt(i);
  }
 }
 internal void FlutEntfernen(){k.flutwellen?.Clear();k.quellbecken?.Clear();durchnaesst.Clear();}
 // Begleiter: Das Wasser steigt und fällt von selbst. Kippt es, heilt ein Heiler alle Verletzten um sich, eine Stütze löst den Gezeitenwechsel aus.
 internal void FlutGefaehrte(Gefaehrte c,float dt){
  float stand=c.klassenstand>=0?c.klassenstand:Flutlehre.Ruhe;bool faellt=gefaehrtenEbbe[c.platz];
  stand=MoveTowards(stand,faellt?Flutlehre.Ebbe:Flutlehre.Flut,Flutlehre.BegleiterLauf*dt);c.klassenstand=stand;
  if(stand>Flutlehre.Ebbe&&stand<Flutlehre.Flut)return;
  int lage=stand>=Flutlehre.Flut?1:-1;
  if(c.Rolle==Rolle.Heiler&&lage>0){
   int n=0;for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.85f&&Vector2.Distance(Ortvon(i),c.ort)<=Flutlehre.UeberlaufWeite)n++;
   if(n<2)return; // das Wasser bleibt oben, bis es gebraucht wird
   for(int i=0;i<Gruppenplaetze;i++)if((i==0||Mitglied(i)!=null)&&Lebt(i)&&Lebenvon(i)<.995f&&Vector2.Distance(Ortvon(i),c.ort)<=Flutlehre.UeberlaufWeite)HeileAn(i,fx.hp*Flutlehre.BegleiterHeilung,c.platz);
   FlutMelden("strudel",c.ort,3,2);
  }else if(c.Rolle==Rolle.Stuetze){GezeitenWechsel(lage,c.platz);FlutMelden(lage>0?"flutHoch":"flutTief",c.ort,1.6f);}
  gefaehrtenEbbe[c.platz]=lage>0;
 }
}
}
