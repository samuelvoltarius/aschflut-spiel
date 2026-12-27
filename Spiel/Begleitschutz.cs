using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Nach einem verlorenen Überfall sucht der Händler Begleitung für die nächste Fahrt. Eine wehrhafte Person oder die
// Spielfigur geht wirklich neben dem Wagen her und kämpft dort. Der Lohn ist einer und wird nach Weg geteilt.
public partial class Fahrt {
 public const string StoerungGeleit="geleit";const float GeleitArbeit=100000;
 void StoerungGeleitRegeln(){
  stoerungsRegeln[StoerungGeleit]=new StoerungsRegel{art=StoerungGeleit,titel="Der Händler sucht Begleitschutz",reichweite=9,ort=x=>StoerungPersonOrt(HaendlerPerson)??x.Ort,
   beschreibung=x=>"Der Händler wurde überfallen und hat Fracht verloren. Für die nächste Fahrt sucht er Begleitung.",hinweis="Begleite den Wagen bis zum nächsten Markt.",
   arbeiten=(x,wer,dt)=>{if(wer==HaendlerPerson)return false;if(Markt.routen.Count==1&&Markt.routen[0].Tempo>.05f)GeleitMitgehen(x,wer,dt);return true;}};
 }
 void GeleitMitgehen(Stoerung x,string wer,float dt){x.gegenstand=Markt.routen[0].HandelsNr.ToString();x.geleistet=Mathf.Min(GeleitArbeit-1,x.geleistet+dt);StoerungAnteil(x,wer,dt);geaendert=true;}
 // Über Stoerungen, nicht über das Feld: Gleich nach dem Laden ist es noch leer, und der Händler führe trotz offenem Gesuch allein los.
 Stoerung GeleitGesuch(){foreach(var x in Stoerungen.liste)if(x.stand==1&&x.art==StoerungGeleit)return x;return null;}
 void GeleitVerloren(Handelsroute r){
  if(Folgen==null||Stoerungen==null||!StoerungSpeicherOk)return;var x=GeleitGesuch();if(x!=null){x.gegenstand="";return;}var o=Handelsposition(r);
  x=StoerungMelden(new Stoerung{id="geleit."+r.HandelsNr,art=StoerungGeleit,x=o.x,z=o.y,beruf="holzfaeller",werkzeug="axt",arbeit=GeleitArbeit,lohn=25,ursache="Überfall auf den Wagen",marktort=r.Ziel});if(x!=null)StoerungBemerkt(x.id,HaendlerPerson);
 }
 // Wahr, wenn das Gesuch den Lohn regelt; der alte feste Betrag entfällt dann.
 bool GeleitAngekommen(Handelsroute r){
  var x=GeleitGesuch();if(x==null||x.gegenstand!=r.HandelsNr.ToString()||r.Umkehr!=0||r.UeberfallPhase==2)return false;bool spieler=r.GeleitStatus==1;
  // Nur wer bis zuletzt dabei war, hat begleitet. Sonst sucht der Händler weiter.
  bool dabei=spieler&&(p.ort-Handelsposition(r)).sqrMagnitude<=144;foreach(var a in GeleitLeute)if(GeleitPflicht(a)&&(DorfOrt(a.id).GetValueOrDefault()-Handelsposition(r)).sqrMagnitude<=144)dabei=true;if(!dabei){x.gegenstand="";return true;}
  geleitRastOrt=-1;GeleitSpur(r);x.geleistet=x.arbeit;StoerungPruefen(x);if(spieler){r.GeleitStatus=3;Anstoss("geleit",p.ort,text:"Geleit erfüllt · Lohn beim Auftraggeber");}return true;
 }
 // Wagen und Angreifer sind im Schritt vor dem Dorf dran. Gleich nach dem Laden gibt es das Dorf deshalb noch nicht;
 // ohne dieses Nachladen bräche jeder Schritt hier ab, und das Dorf käme nie an die Reihe (O146).
 List<DorfPerson> GeleitLeute{get{if(Dorf==null)DorfLaden();return Dorf.leute;}}
 Vector2? GeleitDeckung(Wache m){foreach(var a in GeleitLeute)if(GeleitPflicht(a)){var o=DorfOrt(a.id);if(o.HasValue&&(o.Value-m.ort).sqrMagnitude<36)return o;}return null;}
 // Wer mitgegangen ist, geht auf der Wagenspur zurück: sie ist befahren, die Luftlinie führt durch Fels und Wasser.
 readonly List<Vector2> geleitSpur=new List<Vector2>();
 void GeleitSpur(Handelsroute r){geleitSpur.Clear();float lang=HandelswegLaenge(r);for(float d=r.Fortschritt*lang;d>0;d-=1.5f)geleitSpur.Add(HandelspositionBei(r,d/lang));geleitSpur.Add(HandelspositionBei(r,0));}
 bool GeleitRueckweg(Vector2 ort,Vector2 heim,List<Vector2> weg){
  if((ort-heim).sqrMagnitude<1600)return false;if(Markt.routen.Count==1&&(Handelsposition(Markt.routen[0])-ort).sqrMagnitude<400&&GeleitGesuch()!=null)GeleitSpur(Markt.routen[0]);
  int nah=-1,ende=-1;float best=36;for(int i=0;i<geleitSpur.Count;i++){float d=(geleitSpur[i]-ort).sqrMagnitude;if(d<best){best=d;nah=i;}}if(nah<0)return false;
  // Abzweigen, wo wirklich ein Weg nach Hause führt, nicht wo die Luftlinie am kürzesten ist.
  best=1e9f;var rest=new List<Vector2>();int schritt=Mathf.Max(6,(geleitSpur.Count-nah)/10);for(int i=nah+schritt;i<geleitSpur.Count+schritt;i+=schritt){int j=Mathf.Min(i,geleitSpur.Count-1);rest.Clear();
   if(!g.suche.Finde(geleitSpur[j],heim,Offen,rest)||rest.Count==0||(rest[rest.Count-1]-heim).sqrMagnitude>.25f)continue;float l=(j-nah)*1.5f;var vor=geleitSpur[j];foreach(var q in rest){l+=Vector2.Distance(vor,q)*(BotDirekt(vor,q)?1:3);vor=q;}if(l<best){best=l;ende=j;}if(j==geleitSpur.Count-1)break;}
  if(ende<0)ende=geleitSpur.Count-1;if(ende<=nah)return false;weg.Clear();weg.AddRange(geleitSpur.GetRange(nah,ende-nah+1));return true;}
 bool GeleitPflicht(DorfPerson a)=>a.zweck==Dorfzweck.Richten&&a.stufe==2&&StoerungVon(a.partner)?.art==StoerungGeleit;
 float geleitRast;int geleitRastOrt=-1;
 // Der Händler wartet mit der Abfahrt, solange jemand zu ihm unterwegs ist, höchstens vier Minuten.
 // Weiß schon jemand davon, der mitgehen könnte, gibt er an jedem Markt 45 s dafür zu.
 bool GeleitWartet(){var x=GeleitGesuch();if(x==null||x.bekanntSeit<0||FolgenZeit-x.bekanntSeit>StoerungBedenkzeit+240)return false;foreach(var a in GeleitLeute)if(a.zweck==Dorfzweck.Richten&&a.partner==x.id&&a.stufe==1)return true;
  if(geleitRastOrt!=Markt.standort){geleitRastOrt=Markt.standort;geleitRast=0;}if(geleitRast>=45||!GeleitMoeglich(x))return false;geleitRast++;return true;}
 bool GeleitMoeglich(Stoerung x){foreach(var a in GeleitLeute){var o=DorfOrt(a.id);if(o.HasValue&&(o.Value-HaendlerStandort()).sqrMagnitude<22500&&StoerungKann(a.id,x)&&StoerungWeiss(a.id,x)&&!DorfSchlaeft(a.id))return true;}return false;}
 bool GeleitSchritt(DorfPerson a,float dt){
  var x=StoerungVon(a.partner);var o=DorfOrt(a.id);if(x==null||x.stand!=1||!o.HasValue)return false;a.bis=k.zeit+2;
  if(Markt.routen.Count!=1)return (o.Value-HaendlerStandort()).sqrMagnitude<200;
  var r=Markt.routen[0];var wagen=Handelsposition(r);if((o.Value-wagen).sqrMagnitude>400)return false;// Auf der Wagenspur bleiben: nächster Punkt der Spur, dann ein Stück weiter bis hinter den Wagen.
  float lang=HandelswegLaenge(r),hier=0,dNah=1e9f;for(float d=0;d<=24;d+=.6f){float t=r.Fortschritt-d/lang;if(t<0)break;float e=(HandelspositionBei(r,t)-o.Value).sqrMagnitude;if(e<dNah){dNah=e;hier=d;}}
  Vector2 ziel=HandelspositionBei(r,Mathf.Max(0,r.Fortschritt-Mathf.Max(3.6f,hier-1.5f)/lang));float nah=.5f;var m=r.UeberfallPhase==2?k.Wacht(r.Angreifer):null;
  if(m!=null&&m.hp>0){ziel=m.ort;nah=m.r+1.4f;if((m.ort-o.Value).sqrMagnitude<=(m.r+1.6f)*(m.r+1.6f)&&DorfTaktFrei(a.id+".hieb",1.5f))DorfSchlag(a,m);}
  var weg=ziel-o.Value;a.blickX=ziel.x;a.blickZ=ziel.y;if(weg.magnitude>nah)DorfSetze(a.id,DorfSchritt(a.id,o.Value,weg,(hier>5||weg.magnitude>2.5f?DorfLauf:DorfTempo*1.15f)*dt));
  StoerungArbeiten(x.id,a.id,dt);return StoerungOffen(x.id);
 }
 // Ohne Trank erholt sich der Händler langsam, etwa 18 von 100 je Tag. Sonst bliebe er in einer Welt ohne Spieler für immer verletzt.
 void HaendlerErholung(float dt){if(Markt==null||Markt.verletzung<=0)return;foreach(var r in Markt.routen)if(r.UeberfallPhase==2)return;Markt.verletzung=Mathf.Max(0,Markt.verletzung-dt*.06f);foreach(var r in Markt.routen)r.HaendlerSchaden=Mathf.Min(r.HaendlerSchaden,Markt.verletzung);geaendert=true;}
 void GeleitSpielerSchritt(float dt){HaendlerErholung(dt);var x=GeleitGesuch();if(x==null||Markt.routen.Count!=1)return;var r=Markt.routen[0];if(r.GeleitStatus==1&&p.hp>0&&r.Tempo>.05f&&(p.ort-Handelsposition(r)).sqrMagnitude<=144)GeleitMitgehen(x,"spieler",dt);}
}
}
