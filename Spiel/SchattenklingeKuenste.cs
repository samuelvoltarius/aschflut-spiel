using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wirkung der Schattenklinge. Die Einhängepunkte ruft das gemeinsame Klassengerüst; ohne diese Klasse ist hier nichts aktiv.
public partial class Fahrt {
 sealed class Vergiftung {public int stufen;public float rest,takt,schub;}
 [NonSerialized] readonly Dictionary<int,Vergiftung> vergiftet=new Dictionary<int,Vergiftung>(); // je Gegnernummer
 [NonSerialized] float skSchub,skNebel,skMesser;[NonSerialized] bool skFenster;
 [NonSerialized] readonly float[] skTakt=new float[Gruppenplaetze];
 [NonSerialized] public int skFensterzahl,skVerflogen,skVorbei; // für Proben
 public float Schatten{get=>p.klassenstand>=0&&p.klassenstand<=100?p.klassenstand:0;set=>p.klassenstand=value;}
 public float SkNebel=>skNebel;
 public int Giftstufen(Wache m)=>m!=null&&vergiftet.TryGetValue(m.id,out var v)?v.stufen:0;
 // Vor der Einweisung gibt es keinen Schatten, dann treffen alle Künste gleich. "deckel": Ausweichen verrät nie.
 internal void SchattenDazu(float menge,bool deckel=false){
  if(!KlassenkraftFrei)return;float vor=Schatten,neu=vor+menge;
  if(neu>=Schattenlehre.Voll){if(deckel)neu=Max(vor,Schattenlehre.Voll-10);else{neu=Schattenlehre.Rest;skVerflogen++;SkMelden("gesehen",p.ort,1.3f);}}
  Schatten=neu;if(vor<Schattenlehre.Fenster&&neu>=Schattenlehre.Fenster)SkMelden("offen",p.ort,1.1f);
 }
 // Faktor der großen Kunst; aus dem Schatten verbraucht sie ihn.
 float SchattenNutzen(){
  skFenster=false;if(!KlassenkraftFrei)return 1;float f=Schattenlehre.Faktor(Schatten,Spielweise);
  if(Schatten>=Schattenlehre.Fenster){Schatten-=Schattenlehre.Verbrauch;skFenster=true;skFensterzahl++;Lerne(4);}
  return f;
 }
 void Nebel(float dauer){if(Spielweise!=Schattenlehre.Nebeltanz)return;if(skNebel<=0)SkMelden("nebel",p.ort,1.4f);skNebel=Max(skNebel,dauer);}
 // Künste 0 bis 5 im Augenblick des Schnitts. "hand" und "h" sind Ort und Höhe der führenden Dolchspitze.
 internal void SkSenden(int i,Wache m,Vector2 ziel,Vector2 hand,float h){
  skFenster=false;
  if(i==0){SkStich(hand,h);return;}
  if(i==1){
   if(m!=null&&Vector2.Distance(p.ort,m.ort)>m.r+.9f)p.ort=g.Gehe(p.ort,(m.ort-p.ort).normalized*Min(Schattenlehre.Nachschritt,Vector2.Distance(p.ort,m.ort)-m.r-.8f),.3f,Offen);
   var t=m!=null&&ImBogen(m,Schattenlehre.Nachweite,Schattenlehre.Nachbogen)?m:null;
   if(t==null)foreach(var q in k.gegner)if(ImBogen(q,Schattenlehre.Nachweite,Schattenlehre.Nachbogen)&&(t==null||Vector2.Distance(q.ort,p.ort)<Vector2.Distance(t.ort,p.ort)))t=q;
   Anstoss("cleave",p.ort,Schattenlehre.Farbe,i,r:Schattenlehre.Nachweite,ziel:new Vector2(p.winkel,.35f),hoehe:h);SkMelden("stich",p.ort,1.6f,i);
   if(t==null)return;Treffer(t,Schattenlehre.Nachkraft,Schattenlehre.Farbe,.08f);if(t.hp>0)t.verlangsamt=Max(t.verlangsamt,Schattenlehre.Nachbremse);SchattenDazu(Schattenlehre.Nachsatz);return;
  }
  if(i==4){
   if(fx.gabe[5])Heile(fx.hp*.18f);
   p.huelle=4;p.schild=Round((fx.hp*Schattenlehre.Huelle+fx.kraft*.32f)*TK(4)*SchutzFaktor);
   p.talentSchildAnzahl=TN(4);p.talentSchildRadius=2.7f*TR(4);p.talentSchildKraft=.95f*TK(4);p.talentSchildArt=TalentRufArt("talentwelle");
   Anstoss("guard",p.ort,Schattenlehre.Farbe,r:1.39f*TR(4));SkMelden("rauch",p.ort,3.4f*TR(4),i);Nebel(Schattenlehre.NebelHuelle);
   foreach(var q in k.gegner)if(q.hp>0&&Vector2.Distance(q.ort,p.ort)<3.4f*TR(4)+q.r)q.verlangsamt=Max(q.verlangsamt,Schattenlehre.Huellenbremse);
   return;
  }
  float f=SchattenNutzen();bool fenster=skFenster;
  if(i==2){
   float r=TR(2)*fx.radius*.8f,kraft=TK(2)*Schattenlehre.Faecherkraft*f;
   SkSchnitt(p.ort,r,kraft,2,fenster);for(int j=1;j<=TN(2);j++)SkFolgen(p.ort,.3f*j,r,kraft*.45f,2,true,fenster);
  }else if(i==3){
   float kraft=TK(3)*Schattenlehre.Stosskraft*Lehrweg.Ruf*f;var von=p.ort;SkSprung(m,ziel);
   SkMelden("weg",von,1.2f,i);Anstoss("step",von,Schattenlehre.Farbe,r:1.2f);SkStoss(m,kraft,fenster);
   var ort=m?.ort??p.ort+Richtung(p.winkel)*1.2f;for(int j=1;j<=TN(3);j++)SkFolgen(ort,.34f*j,Schattenlehre.Stossweite*TR(3),kraft*.22f,3,false,fenster);
  }else if(i==5){
   int n=Schattenlehre.Sturmschnitte+TN(5);float r=TR(5)*Schattenlehre.Sturmweite,kraft=TK(5)*Schattenlehre.Sturmkraft*f;
   for(int j=0;j<n;j++)SkFolgen(p.ort,.01f+Schattenlehre.SturmTakt*j,r,kraft,5,true,fenster);
  }
  skFenster=false;
 }
 void SkFolgen(Vector2 ort,float nach,float r,float kraft,int kunst,bool mit,bool fenster){
  if(k.klingenschnitte.Count>=16)k.klingenschnitte.RemoveAt(0);
  k.klingenschnitte.Add(new Klingenschnitt{ort=ort,nach=nach,r=r,kraft=kraft,kunst=kunst,mit=mit,fenster=fenster});
 }
 void SkStich(Vector2 hand,float h){
  bool dritte=p.stufe==0;float r=dritte?Schattenlehre.Drittweite:Schattenlehre.Grundweite,kraft=dritte?Schattenlehre.Drittkraft:Schattenlehre.Grundkraft,vorn=9;int n=0;
  // Der nächste Gegner bekommt den vollen Stich, die übrigen im Bogen werden nur gestreift.
  var l=new List<Wache>();foreach(var m in k.gegner)if(ImBogen(m,r,Schattenlehre.Grundbogen))l.Add(m);
  l.Sort((a,b)=>(a.id==p.zielId?-9:Vector2.Distance(a.ort,p.ort)-a.r).CompareTo(b.id==p.zielId?-9:Vector2.Distance(b.ort,p.ort)-b.r));
  foreach(var m in l){vorn=Min(vorn,Vector2.Distance(m.ort,p.ort)-m.r);Aufprall(m,n>0?kraft*Schattenlehre.Nebenziel:kraft,Schattenlehre.Farbe,dritte,n>0,hand,h);n++;}
  Anstoss("cleave",p.ort,Schattenlehre.Farbe,0,r:r,ziel:new Vector2(p.winkel,Schattenlehre.Grundbogen),hoehe:h);SkMelden(dritte?"doppel":"stich",p.ort,r);
  Hausstoss(p.ort,p.ort+Richtung(p.winkel)*Max(0,Min(vorn,r+.7f)),kraft,false);Klingenprall(r,Schattenlehre.Grundbogen,vorn);
  if(n>0){SchattenDazu(dritte?Schattenlehre.Doppelstich:Schattenlehre.Stich);if(fx.relikt==0)Welle(p.ort,2.391f,.53f,Schattenlehre.Farbe,.047f);}
 }
 // Hinter das Ziel, wenn dort Platz ist, sonst davor. Nie durch Tore, Wände oder ins Wasser.
 void SkSprung(Wache m,Vector2 ziel){
  var weg=(m?.ort??ziel)-p.ort;float d=weg.magnitude;if(d<.05f)return;weg/=d;Stopp();
  if(m==null){p.ort=g.Gehe(p.ort,weg*Min(4,d),.3f,Offen);return;}
  bool Platz(Vector2 o)=>g.Frei(o,.35f,Offen)&&Sicht(p.ort,o)&&Abs(g.Hoehe(o)-g.Hoehe(p.ort))<1.6f&&Wasserreise.Tiefe(g,o)<.3f;
  float ab=m.r+.85f;var hinten=m.ort+weg*ab;var vorne=m.ort-weg*ab;
  if(Platz(hinten))p.ort=hinten;else if(d>ab+.4f&&Platz(vorne))p.ort=vorne;
  p.winkel=Winkel(m.ort-p.ort);p.blick=Max(p.blick,.35f);
 }
 void SkStoss(Wache m,float kraft,bool fenster){
  int alt=letzteKunst;letzteKunst=3;skFenster=fenster;var ort=m?.ort??p.ort+Richtung(p.winkel)*1.2f;
  SkMelden(fenster?"schattenstoss":"stoss",ort,1.7f,3);
  for(int j=k.gegner.Count-1;j>=0;j--){
   var q=k.gegner[j];if(q.hp<=0||q!=m&&(Vector2.Distance(q.ort,ort)>Schattenlehre.Stossweite*TR(3)+.5f*q.r||!Sicht(ort,q.ort)))continue;
   if(q==m&&Vector2.Distance(q.ort,p.ort)>q.r+2.6f)continue; // kein Platz neben dem Ziel: der Stoß geht ins Leere
   Treffer(q,q==m||m==null?kraft:kraft*Schattenlehre.StossNeben,Schattenlehre.Farbe,.12f);SkUnterbrechen(q,.9f);
  }
  Hausrad(ort,Schattenlehre.Stossweite*TR(3),kraft*.4f,false);letzteKunst=alt;skFenster=false;if(fenster)Nebel(Schattenlehre.NebelFenster);
 }
 void SkSchnitt(Vector2 ort,float r,float kraft,int kunst,bool fenster){
  int alt=letzteKunst,n=0;letzteKunst=kunst;skFenster=fenster;SkMelden("rund",ort,r,kunst);
  for(int j=k.gegner.Count-1;j>=0;j--){
   var m=k.gegner[j];if(m.hp<=0||Vector2.Distance(m.ort,ort)>r+.5f*m.r||!Sicht(ort,m.ort))continue;
   n++;Treffer(m,kraft,Schattenlehre.Farbe,kunst==5?.05f:.12f,ort);if(kunst!=5)SkUnterbrechen(m,.7f);
  }
  Hausrad(ort,r,kraft,false);letzteKunst=alt;skFenster=false;if(fenster&&n>0)Nebel(Schattenlehre.NebelFenster);
 }
 void SkUnterbrechen(Wache m,float starr){if(m.hp<=0||m.Boss>=0||m.elite)return;m.ritt=0;if(m.gesang>0)Unterbrich(m);m.starr=Max(m.starr,starr);}
 // Jeder Treffer der Klingen vergiftet; das Gift selbst (Kunst 7) nicht.
 internal void SkTreffer(Wache m,int kunst){
  if(Spielweise!=Schattenlehre.Gift||kunst<0||kunst>5||m.hp<=0)return;
  if(!vergiftet.TryGetValue(m.id,out var v))vergiftet[m.id]=v=new Vergiftung{takt=1};
  v.stufen=Min(Schattenlehre.Giftstufen,v.stufen+1);v.rest=Schattenlehre.Giftdauer;if(skFenster)v.schub=Schattenlehre.Schubdauer;
 }
 // Nebeltanz: Ein Zähler statt Würfel, damit Pech nie eine Gruppe tötet. 0 = der Schlag geht ins Leere.
 internal float SkLeid(Wache m){
  if(Spielweise!=Schattenlehre.Nebeltanz)return 1;
  skMesser+=skNebel>0?Schattenlehre.VorbeiNebel:Schattenlehre.Vorbei;if(skMesser<1)return 1;
  skMesser-=1;skVorbei++;Heile(fx.hp*Schattenlehre.VorbeiHeilung);SchattenDazu(Schattenlehre.VorbeiSchatten,true);if(m!=null)HassDazu(m,0,fx.kraft*Schattenlehre.VorbeiHass);
  Anstoss("step",p.ort,Schattenlehre.Hell,r:.9f);SkMelden("vorbei",p.ort,1);return 0;
 }
 // Ein gerade begonnener Schritt aus einer Warnfläche. Je knapper, desto mehr Schatten.
 void SkAusgewichen(){
  float knapp=99;foreach(var z in k.zeichen)if(z.Trifft(p.ort,.35f))knapp=Min(knapp,z.dauer-z.zeit);if(knapp>90)return;
  if(knapp<=Schattenlehre.Knapp){SchattenDazu(Max(Schattenlehre.Ausweichen,Schattenlehre.Fenster-Schatten),true);Nebel(Schattenlehre.NebelKnapp);}
  else{SchattenDazu(Schattenlehre.Ausweichen,true);Nebel(Schattenlehre.NebelSonst);}
 }
 internal void SkTick(float dt){
  if(p.schub>skSchub+.1f)SkAusgewichen();skSchub=p.schub;skNebel=Max(0,skNebel-dt);
  if(k.gefahr<=0)Schatten=MoveTowards(Schatten,0,Schattenlehre.Verfliegen*dt);
  for(int i=k.klingenschnitte.Count-1;i>=0;i--){
   var w=k.klingenschnitte[i];w.nach-=dt;if(w.nach>0)continue;k.klingenschnitte.RemoveAt(i);if(p.hp>0)SkSchnitt(w.mit?p.ort:w.ort,w.r,w.kraft,w.kunst,w.fenster);
  }
  if(vergiftet.Count==0)return;
  foreach(int id in new List<int>(vergiftet.Keys)){
   var v=vergiftet[id];var m=k.Wacht(id);if(m==null||m.hp<=0||m.ergeben||m.verschont||(v.rest-=dt)<=0){vergiftet.Remove(id);continue;}
   v.schub=Max(0,v.schub-dt);v.takt-=dt*(v.schub>0?Schattenlehre.Giftschub:1);if(v.takt>0)continue;v.takt+=1;
   int alt=letzteKunst;letzteKunst=7;Treffer(m,Schattenlehre.Giftkraft*v.stufen,Schattenlehre.Giftfarbe);letzteKunst=alt;SkMelden("gift",m.ort,m.r,v.stufen);
  }
 }
 internal void SkEntfernen(){k.klingenschnitte?.Clear();vergiftet.Clear();skNebel=skMesser=0;skFenster=false;}
 // Begleiter: Der Tank geht in den Nebel, sobald es eng wird; der Giftmischer lässt seinen Gegner bluten.
 internal void SkGefaehrte(Gefaehrte c,float dt){
  if(c.Rolle==Rolle.Tank){
   c.klassenstand=Min(100,Max(0,c.klassenstand)+Schattenlehre.BegleiterLauf*dt);if(c.klassenstand<100||c.hp>c.max*.85f)return;
   ref var s1=ref Staerkevon(c.platz);s1.beistand=Max(s1.beistand,Schattenlehre.BegleiterDeckung);s1.beistandzeit=Max(s1.beistandzeit,Schattenlehre.BegleiterDauer);
   foreach(var m in k.gegner)if(Kaempft(m)&&Vector2.Distance(m.ort,c.ort)<5+m.r)HassDazu(m,c.platz,fx.kraft*Schattenlehre.VorbeiHass);
   c.klassenstand=0;SkMelden("nebel",c.ort,1.4f);return;
  }
  if((skTakt[c.platz]-=dt)>0)return;skTakt[c.platz]=Schattenlehre.BegleiterTakt;
  var z=k.Wacht(c.gegner);if(z==null||!Kaempft(z)||z.fessel>0||Vector2.Distance(z.ort,c.ort)>9)return;
  GefaehrtenTreffer(c,z,Schattenlehre.BegleiterGift,Schattenlehre.Giftfarbe);SkMelden("gift",z.ort,z.r,3);
 }
}
}
