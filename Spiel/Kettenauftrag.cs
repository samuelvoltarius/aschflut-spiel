using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Aufträge der Dorfkette (Z68.3). Art 0: Ein Betrieb leidet seit einem Tag Mangel und bietet Lohn für eine Lieferung.
// Art 1: Der Spieler bestellt beim Schmied und stellt das Material. Lohn und Material liegen bis zum Ende auf einem
// Treuhandkonto im Wirtschaftsbuch, gehören also in jedem Augenblick genau einem Konto.
[Serializable] public sealed class KettenAuftrag {
 public int id,art,menge,lohn,frist,stand; // stand: 0 angeboten, 1 angenommen oder in Arbeit, 2 fertig zur Abholung, 3 erledigt, 4 verfallen, 5 abgebrochen
 public string geber,ware;
}
public partial class Fahrt {
 const string Treuhand="kette.treuhand";
 static readonly (string an,string ware,int min,int menge)[] KetteNot={(KettenRegel.Koehlerei,"holz",4,8),(KettenRegel.Schmiedehof,"holz",1,4),(KettenRegel.Schmiedehof,"holzkohle",1,2),(KettenRegel.Huette,"holzkohle",2,4),(KettenRegel.Huette,"eisenerz",3,6),(KettenRegel.Schmiedehof,"eisen",1,1),("dorf.muehle","getreide",3,3),("dorf.baecker","mehl",2,2),("dorf.baecker","holz",1,4),("dorf.hof","werkzeug",1,1),(KettenRegel.Wache,"waffe",1,1),(KettenRegel.Ackerhof,"saatgut",0,8),(SchneiderRegel.Konto,"hanf",1,2),(SchneiderRegel.Konto,"fell",1,1),(KettenRegel.Gerberei,"fell",1,2),(KettenRegel.Gerberei,"rinde",1,3),(KettenRegel.Erzgrube,"wachs",1,1),(KettenRegel.Haushalt,"honig",1,1)};
 public List<KettenAuftrag> KetteAuftraege=>Dorfkette?.auftraege;
 bool KetteTreuhand(){var a=KBuch.Akt(Treuhand);return a!=null?a.Betrieb=="personenkonto":KBuch.Akteur(Treuhand,0,0,1,"personenkonto",Treuhand);}
 // Letzter Ausweg nach verlorenen Ernten: Ist seit zwei Tagen kein Korn mehr da, kauft die Bäuerin acht Maß Saat im Nachbarort.
 // Die Saat ist als mitgebracht verbucht, das Geld liegt danach auf dem Konto des Nachbarorts. Vorher hat der Spieler Zeit für den Lieferauftrag.
 const string Nachbarort="kette.nachbarort";
 void KetteSaatkauf(){
  var w=KBuch;string hof=KettenRegel.Ackerhof;if(KetteFehlt(5)||KetteSaatmenge()>0||KetteStreifenOffen()==0||!KetteSaatzeit()||w.OrtDaten(0).Frost){dkette.saatNot=0;return;}
  if(++dkette.saatNot<48)return;dkette.saatNot=0;int preis=8*Ortswirtschaft.Grundpreis("saatgut");
  if(w.Akt(Nachbarort)==null&&!w.Akteur(Nachbarort,0,0,1,"personenkonto",Nachbarort)||w.Geld(hof)<preis&&!KetteDorfZahlt(hof,preis)||!w.Uebertragen(hof,Nachbarort,"",0,preis))return;
  if(!w.Mitbringen(hof,"saatgut",8))throw new InvalidOperationException("Bezahltes Saatgut fehlt");KetteMelde("Kein Korn mehr im Dorf. Die Bäuerin hat im Nachbarort 8 Saatgut für "+preis+" Münzen gekauft.");
 }
 // Liegt die Ware beim Erzeuger bereit, hilft kein Auftrag: Das hinterlegte Geld fehlte dem Betrieb nur beim Einkauf.
 bool KetteLieferbar(string ware){
  if(ware=="saatgut")return false;if(ware=="hanf")return KBuch.Bestand(SchneiderRegel.Konto,"garn")>1||KBuch.Frei(KettenRegel.Ackerhof,ware)>SchneiderRegel.NetzHanf;if(ware=="fell")return KBuch.Frei(KettenRegel.Forst,ware)>0||(KetteFehlt(KettenRegel.Gerber)?KBuch.Bestand(SchneiderRegel.Konto,"leder")>0:KBuch.Frei(KettenRegel.Gerberei,"leder")>ZeidelRegel.LederRest);if(ware=="rinde")return KBuch.Frei(KettenRegel.Forst,ware)>0;if(ware=="wachs")return KetteFehlt(KettenRegel.Imker)||KBuch.Frei(KettenRegel.Imkerei,ware)>0;if(ware=="honig")return KetteFehlt(KettenRegel.Imker)||KBuch.Frei(KettenRegel.Imkerei,ware)>0;if(ware=="mehl")return KBuch.Frei(Muehle,"mehl")>0;int i=Array.IndexOf(KettenRegel.Waren,ware);if(ware=="werkzeug"||ware=="waffe")i=4;return i>=0&&KBuch.Frei(KettenRegel.Betriebe[i],ware)>0;
 }
 // Einmal je Buchstunde.
 void KetteAuftragTakt(){
  var w=KBuch;var d=dkette;KetteSaatkauf();if(!KetteTreuhand())return;int offen=0;
  foreach(var x in d.auftraege){
   if(x.art==0&&x.stand==0&&KetteLieferbar(x.ware)){w.Uebertragen(Treuhand,x.geber,"",0,x.lohn);x.stand=4;} // Niemand hat angenommen und die Ware ist da: Das Geld geht in den Einkauf.
   if(x.art==0&&x.stand<=1&&w.Tag>x.frist){w.Uebertragen(Treuhand,x.geber,"",0,x.lohn);if(x.stand==1)KetteMelde("Die Frist ist verstrichen: "+x.menge+" "+KetteWort(x.ware)+" für "+KetteOrtsname(x.geber)+".");x.stand=4;}
   if(x.art==1&&x.stand==1&&w.Tag>x.frist&&!d.werkAuftrag.Equals(x.id))KetteBestellungZurueck(x,4);
   if(x.stand<=1&&x.art==0)offen++;
  }
  for(int i=d.auftraege.Count-1;i>=0;i--)if(d.auftraege[i].stand>=3&&d.auftraege.Count>12)d.auftraege.RemoveAt(i);
  if(d.notSeit==null||d.notSeit.Length!=KetteNot.Length){d.notSeit=new int[KetteNot.Length];for(int i=0;i<d.notSeit.Length;i++)d.notSeit[i]=-1;}
  for(int i=0;i<KetteNot.Length;i++){
   var n=KetteNot[i];if(w.Akt(n.an)==null||n.an==SchneiderRegel.Konto&&n.ware=="fell"&&!KetteFehlt(KettenRegel.Gerber))continue;bool genug=KetteLieferbar(n.ware)||n.ware=="saatgut"?w.Bestand(n.an,n.ware)+w.Bestand(n.an,"getreide")>=KettenRegel.StreifenSaat||KetteStreifenOffen()<KettenRegel.Streifen:w.Bestand(n.an,n.ware)>=n.min;if(genug){d.notSeit[i]=-1;continue;}if(d.notSeit[i]<0)d.notSeit[i]=w.Takt;
   if(offen>=3||w.Takt-d.notSeit[i]<24)continue;bool da=false;foreach(var x in d.auftraege)if(x.art==0&&x.stand<=1&&x.geber==n.an&&x.ware==n.ware)da=true;if(da)continue;
   int menge=n.menge,stueck=Mathf.CeilToInt(w.Werkpreis(n.ware)*1.2f);int rest=n.ware=="saatgut"?0:Mathf.Max(40,20+n.min*w.Werkpreis(n.ware));while(menge>=n.min&&w.Geld(n.an)<menge*stueck+rest)menge--;if(menge<Mathf.Max(1,n.min)||!w.Uebertragen(n.an,Treuhand,"",0,menge*stueck))continue;
   d.auftraege.Add(new KettenAuftrag{id=++d.auftragFolge,geber=n.an,ware=n.ware,menge=menge,lohn=menge*stueck,frist=w.Tag+3});offen++;d.notSeit[i]=w.Takt;
  }
 }
 KettenAuftrag KetteAuftrag(int id){if(Dorfkette!=null)foreach(var x in dkette.auftraege)if(x.id==id)return x;return null;}
 public bool KetteAuftragOrt(KettenAuftrag x)=>x!=null&&g.Bruch&&(p.ort-KetteLadeort(x.art==1?KettenRegel.Schmiedehof:x.geber)).sqrMagnitude<16;
 public Vector2 KetteAuftragZiel(KettenAuftrag x)=>KetteLadeort(x.art==1?KettenRegel.Schmiedehof:x.geber);
 public bool KetteAnnehmen(int id){var x=KetteAuftrag(id);if(x==null||x.art!=0||x.stand!=0||!KetteAuftragOrt(x))return KetteNein("Dieser Auftrag ist nicht mehr zu haben.");x.stand=1;geaendert=true;return true;}
 public bool KetteAbliefernSpieler(int id){
  var x=KetteAuftrag(id);var w=KBuch;if(x==null||x.art!=0||x.stand!=1||!KetteAuftragOrt(x))return KetteNein("Hier wartet niemand darauf.");if(w.Frei(Spieler,x.ware)<x.menge)return KetteNein("Es fehlen noch "+(x.menge-w.Frei(Spieler,x.ware))+" "+KetteWort(x.ware)+".");
  if(w.Geld(Treuhand)<x.lohn||!w.Uebertragen(Spieler,x.geber,x.ware,x.menge,0))return KetteNein("Übergabe nicht möglich: "+w.Grund);
  if(!w.SpielAuszahlung(Treuhand,x.lohn,ref Markt.muenzen))throw new InvalidOperationException("Hinterlegter Lohn fehlt");x.stand=3;AuftragEP();KetteMelde("Auftrag erfüllt: "+x.menge+" "+KetteWort(x.ware)+" für "+KetteOrtsname(x.geber)+".");geaendert=true;return true;
 }
 // ---- Bestellung beim Schmied mit eigenem Material
 public int KetteBestellLohn(string ware)=>Ortswirtschaft.RezeptStunden(ware)*6;
 public bool KetteBestellen(string ware){
  var w=KBuch;if(Dorfkette==null||KetteNahePlatz()!=4||k.gefahr>0||ware!="werkzeug"&&ware!="waffe"&&ware!="ruestung"&&ware!="meisterwaffe"||!KetteTreuhand())return KetteNein("Hier geht das nicht.");
  foreach(var x in dkette.auftraege)if(x.art==1&&x.stand<=2)return KetteNein("Der Schmied hat schon eine Bestellung von dir.");
  if(!BerufKann(SchmiedPerson.Id,"schmied",Ortswirtschaft.RezeptBerufsstufe(ware),out string warum))return KetteNein("Das kann der Schmied noch nicht: "+warum);
  Ortswirtschaft.RezeptBedarf(ware,out var a,out int n,out var b,out int m);if(w.Frei(Spieler,a)<n||w.Frei(Spieler,b)<m)return KetteNein("Bring "+n+" "+KetteWort(a)+" und "+m+" "+KetteWort(b)+" mit.");int lohn=KetteBestellLohn(ware);if(Markt.muenzen<lohn)return KetteNein("Der Lohn beträgt "+lohn+" Münzen.");
  if(!w.Uebertragen(Spieler,Treuhand,a,n,0))return KetteNein(w.Grund);if(!w.Uebertragen(Spieler,Treuhand,b,m,0)||!w.SpielLohn(Treuhand,lohn,ref Markt.muenzen)){string g0=w.Grund;w.Uebertragen(Treuhand,Spieler,a,n,0);if(w.Bestand(Treuhand,b)>=m)w.Uebertragen(Treuhand,Spieler,b,m,0);return KetteNein(g0);}
  dkette.auftraege.Add(new KettenAuftrag{id=++dkette.auftragFolge,art=1,stand=1,geber=Spieler,ware=ware,menge=1,lohn=lohn,frist=w.Tag+4});geaendert=true;return true;
 }
 // Vor dem ersten Hammerschlag geht alles zurück; begonnene Arbeit wird fertig.
 public bool KetteBestellungAbbrechen(int id){var x=KetteAuftrag(id);if(x==null||x.art!=1||x.stand!=1||dkette.werkAuftrag==id)return KetteNein("Der Schmied arbeitet schon daran.");KetteBestellungZurueck(x,5);return true;}
 void KetteBestellungZurueck(KettenAuftrag x,int stand){
  Ortswirtschaft.RezeptBedarf(x.ware,out var a,out int n,out var b,out int m);var w=KBuch;if(!w.Uebertragen(Treuhand,Spieler,a,n,0)||!w.Uebertragen(Treuhand,Spieler,b,m,0)||!w.SpielAuszahlung(Treuhand,x.lohn,ref Markt.muenzen))throw new InvalidOperationException("Beigestelltes Material fehlt");
  x.stand=stand;KetteMelde(stand==4?"Der Schmied hat es nicht rechtzeitig geschafft. Material und Lohn sind zurück.":"Bestellung zurückgezogen.");geaendert=true;
 }
 // Der Schmied nimmt die Bestellung vor eigener Arbeit an. Rückgabe: Rezept oder leer.
 string KetteWerkauftrag(KettenPerson a){
  dkette.werkAuftrag=0;foreach(var x in dkette.auftraege)if(x.art==1&&x.stand==1){
   if(KBuch.ArbeitFrei(a.betrieb)<Ortswirtschaft.RezeptStunden(x.ware))return "";Ortswirtschaft.RezeptBedarf(x.ware,out var r,out int n,out var b,out int m);
   if(!KBuch.Uebertragen(Treuhand,a.betrieb,r,n,0))return "";if(!KBuch.Uebertragen(Treuhand,a.betrieb,b,m,0)){KBuch.Uebertragen(a.betrieb,Treuhand,r,n,0);return "";}
   dkette.werkAuftrag=x.id;return x.ware;}
  return "";
 }
 void KetteWerkauftragFertig(KettenPerson a,bool gelungen){
  var x=KetteAuftrag(dkette.werkAuftrag);dkette.werkAuftrag=0;if(x==null)return;var w=KBuch;
  if(gelungen&&w.Uebertragen(a.betrieb,Treuhand,x.ware,1,0)){w.Uebertragen(Treuhand,a.betrieb,"",0,x.lohn);x.stand=2;KetteMelde("Der Schmied hat deine Bestellung fertig: "+KetteWort(x.ware)+".");return;}
  Ortswirtschaft.RezeptBedarf(x.ware,out var r,out int n,out var b,out int m);w.Uebertragen(a.betrieb,Treuhand,r,n,0);w.Uebertragen(a.betrieb,Treuhand,b,m,0);
 }
 public bool KetteAbholen(int id){var x=KetteAuftrag(id);if(x==null||x.art!=1||x.stand!=2||!KetteAuftragOrt(x)||!KBuch.Uebertragen(Treuhand,Spieler,x.ware,1,0))return KetteNein("Noch nicht fertig.");x.stand=3;geaendert=true;return true;}

 // ---- Überstunden: Wird die eigene Ware knapp, arbeiten satte Leute drei Stunden länger.
 void KetteUeberstunden(){
  var w=KBuch;for(int i=0;i<7;i++){var a=dkette.leute[i];if(KetteFehlt(i)||a.ueberTag>=w.Tag||a.hungerTage>0||w.ArbeitFrei(a.betrieb)>=2)continue;string ware=KettenRegel.Waren[i];if(!KetteKnapp(ware))continue;
   if(w.GastArbeit(a.betrieb,3)){a.ueberTag=w.Tag;dkette.ueberstunden+=3;KetteMelde(KetteName(a.id)+" arbeitet länger, "+KettenRegel.Ortsname[i]+": "+KetteWort(ware)+" ist knapp.");}}
 }
 public bool KetteKnapp(string ware)=>KBuch.Knappheit(0,ware)>=150;
 void KettenAuftragszeilen(List<AuftragsZeile> l){
  if(Dorfkette==null)return;MausAuftragszeilen(l);foreach(var x in dkette.auftraege){
   if(x.art==0&&(x.stand==1||x.stand==3))l.Add(Zeile(new AuftragsZeile{id="kette."+x.id,art=Auftragsart.Beruf,titel=x.menge+" "+KetteWort(x.ware)+" für: "+KetteOrtsname(x.geber),geber=KetteOrtsname(x.geber),voraussetzung="Der Betrieb hat seit einem Tag nichts mehr davon.",stand=x.stand,ort=KetteAuftragZiel(x),naechstes=x.stand==3?"Abgeschlossen.":"Bring die Ware bis zum Ende von Tag "+x.frist+" hin, heute ist Tag "+KBuch.Tag+".",lohn=x.lohn+" Münzen, schon hinterlegt",empfaenger="Du, bei der Übergabe",alternativen="Selbst herstellen oder kaufen."},new[]{"Auftrag annehmen","Ware übergeben"},new[]{true,x.stand==3},null,""));
   else if(x.art==1&&(x.stand==1||x.stand==2))l.Add(Zeile(new AuftragsZeile{id="kette."+x.id,art=Auftragsart.Beruf,titel="Bestellung beim Schmied: "+KetteWort(x.ware),geber="Du",voraussetzung="Eigenes Material und Lohn sind hinterlegt.",stand=1,ort=KetteAuftragZiel(x),naechstes=x.stand==2?"Hol das Stück beim Schmied ab.":dkette.werkAuftrag==x.id?"Der Schmied arbeitet daran.":"Der Schmied beginnt, sobald er Zeit hat.",lohn="1 "+KetteWort(x.ware),empfaenger="Du, beim Schmied",alternativen="Vor Arbeitsbeginn abbrechen und alles zurückbekommen."},new[]{"Material und Lohn hinterlegen","Fertigung","Abholen"},new[]{true,x.stand==2,false},null,""));}
 }
}
}
