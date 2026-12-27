using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Störungen am Wagen selbst: gebrochenes Rad, lahmes Zugtier und Wasser auf dem Weg. Der Wagen steht dann wirklich,
// die Fracht kommt später oder gar nicht, und gelöst wird es über die gemeinsame Störungsstelle.
public partial class Fahrt {
 public const string StoerungRad="wagenrad",StoerungZugtier="zugtier",StoerungWasser="hochwasser";
 const float RadStrecke=700,ZugStrecke=900,PannenGeduld=240;
 void StoerungWagenRegeln(){
  Vector2 Wagen(Stoerung x)=>PannenRoute(x)!=null?Handelsposition(PannenRoute(x)):x.Ort;
  // Gemessen wird ab dem Umriss des Wagens: Wer daneben steht, kann anpacken, egal auf welcher Seite.
  float AmWagen(Stoerung x,Vector2 q)=>PannenRoute(x)!=null&&KarrenUmriss(out _,out _,out _,out _)?Mathf.Max(0,-KarrenTiefe(q,0))+.9f:Vector2.Distance(q,Wagen(x));
  stoerungsRegeln[StoerungRad]=new StoerungsRegel{art=StoerungRad,titel="Am Wagen ist ein Rad gebrochen",reichweite=2.8f,ort=Wagen,abstand=AmWagen,
   beschreibung=x=>"Dem Händler ist unterwegs ein Rad gebrochen. Ohne neue Speichen steht der Wagen.",behoben=x=>PanneEnde(x,1)};
  stoerungsRegeln[StoerungZugtier]=new StoerungsRegel{art=StoerungZugtier,titel="Das Zugtier lahmt",reichweite=2.8f,ort=Wagen,abstand=AmWagen,
   beschreibung=x=>"Das Zugtier hat sich einen Stein eingetreten und lahmt. Der Wagen steht.",behoben=x=>PanneEnde(x,2)};
  stoerungsRegeln[StoerungWasser]=new StoerungsRegel{art=StoerungWasser,titel="Der Weg steht unter Wasser",abwarten=true,
   beschreibung=x=>"Der Weg ist überflutet. Kein Wagen kommt durch, bis das Wasser sinkt.",arbeiten=(x,wer,dt)=>false,geloest=x=>WagenTiefe!=null&&WagenTiefe(x.Ort)<150};
 }
 Handelsroute PannenRoute(Stoerung x)=>Markt.routen.Count==1&&x.gegenstand==Markt.routen[0].HandelsNr.ToString()?Markt.routen[0]:null;
 void PanneEnde(Stoerung x,int art){var m=Markt;if(art==1)m.radWeg=0;else m.zugWeg=0;var r=PannenRoute(x);if(r!=null&&r.Panne==art){r.Panne=0;r.PanneZeit=0;}geaendert=true;}
 // Schwelle je Verschleißrunde verschieden, aber aus dem Stand berechnet, damit Laden nichts auswürfelt.
 // Die Weltsaat bleibt fest (s.seed wechselt bei jedem Wurf, die Grenze sprang mitten in der Fahrt). Hoch 1,5 hält die alte Häufigkeit:
 // Durch das ständige Neuwürfeln waren niedrige Grenzen bisher wahrscheinlicher.
 internal float PannenSchwelle(float basis,int nr)=>basis*(1+Mathf.Pow(Mathf.Repeat(Mathf.Sin((nr+s.weltsaat%911)*12.9898f)*43758.55f,1),1.5f));
 public bool WagenPanne(int art){
  if(Markt.routen.Count!=1||art<1||art>2)return false;var m=Markt;var r=m.routen[0];if(r.Panne!=0||r.UeberfallPhase==2||r.Angehalten||r.KarrenBergung>0||art==2&&!m.zugtier)return false;
  var o=Handelsposition(r);var x=StoerungMelden(new Stoerung{id=(art==1?"rad.":"zugtier.")+m.pannenNr+"."+r.HandelsNr,art=art==1?StoerungRad:StoerungZugtier,gegenstand=r.HandelsNr.ToString(),x=o.x,z=o.y,beruf=art==1?"stellmacher":"stallknecht",werkzeug=art==1?"hammer":"seil",material=art==1?"holz":"",materialMenge=art==1?1:0,arbeit=art==1?20:25,lohn=15,marktort=r.Ziel,
   ware=r.AgrarFracht>0?Wirtschaft?.buch?.FrachtDaten(r.AgrarFracht)?.Ware??"":Jagdstoffe[r.Art],ursache=art==1?"Rad gebrochen":"Zugtier lahmt"});
  if(x==null)return false;m.pannenNr++;r.Panne=art;r.PanneZeit=0;r.Tempo=0;StoerungBemerkt(x.id,HaendlerPerson);GeleitMeldeNah(r,StoerungTitel(x));geaendert=true;return true;
 }
 // Wahr, solange der Wagen wegen einer Panne steht.
 bool PannenSchritt(Handelsroute r,float dt){
  if(Folgen==null||Stoerungen==null||!StoerungSpeicherOk)return false;var m=Markt;SchlammPruefen(r);
  if(r.Panne==0){
   float weg=r.Tempo*dt*(1+.08f*r.Menge);m.radWeg+=weg;if(m.zugtier)m.zugWeg+=weg;
   if(r.Fortschritt<.12f||r.Fortschritt>.88f)return false;
   return m.radWeg>PannenSchwelle(RadStrecke,m.pannenNr)&&WagenPanne(1)||m.zugtier&&m.zugWeg>PannenSchwelle(ZugStrecke,m.pannenNr+7)&&WagenPanne(2);
  }
  r.Tempo=0;Stoerung x=null;foreach(var q in stoerungen.liste)if(q.stand==1&&(q.art==StoerungRad||q.art==StoerungZugtier)&&q.gegenstand==r.HandelsNr.ToString())x=q;
  if(x==null){r.Panne=0;r.PanneZeit=0;geaendert=true;return false;}
  if(r.UeberfallPhase==2)return true;r.PanneZeit=Mathf.Min(86400,r.PanneZeit+dt);geaendert=true;
  bool hilfe=stoerungArbeit==x.id;foreach(var a in Dorf?.leute??new List<DorfPerson>())if(a.zweck==Dorfzweck.Richten&&a.partner==x.id&&a.stufe==2)hilfe=true;
  // Allein flickt er erst, wenn lange niemand kommt, und viel langsamer als eine Fachkraft.
  if(hilfe||r.PanneZeit>=PannenGeduld){HaendlerTut=r.Panne==1?"Flickt das Rad":"Versorgt das Zugtier";StoerungArbeiten(x.id,HaendlerPerson,dt*(hilfe?.4f:.15f));}else HaendlerTut="Steht mit einer Panne";
  return true;
 }
 // Wasser vor dem Wagen: niemand kann es wegschaffen, aber der Händler weiß davon und kehrt nach einer Weile um.
 Stoerung WasserVor(Handelsroute r){
  if(WagenTiefe==null)return null;foreach(var x in stoerungen.liste)if(x.stand==1&&x.art==StoerungWasser&&(x.Ort-Handelsposition(r)).sqrMagnitude<30)return x;if(!r.WegGesperrt)return null;
  float lang=HandelswegLaenge(r);for(float d=0;d<3.5f;d+=.3f){var q=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+d/lang));if(WagenTiefe(q)<150)continue;
   return StoerungMelden(new Stoerung{id="wasser."+Mathf.RoundToInt(q.x)+"."+Mathf.RoundToInt(q.y)+"."+r.HandelsNr,art=StoerungWasser,x=q.x,z=q.y,arbeit=0,lohn=0,ursache="Hochwasser",marktort=r.Ziel});}
  return null;
 }
}
}
