using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// D42: Getrennte Fangschicht-Pruefung fuer die Berufserfahrung am Fischfang.
// Prueft Spieler und Fischer-NPC im echten Ablauf von Fahrt, Netz, Landung,
// Entladen, Lager, Speichern/Laden, Abbruch, Warten und Ueberlauf.
public partial class Fahrt {
 public static string FangschichtSelbstpruefung(){
  void Muss(bool ok,string was){if(!ok)throw new InvalidOperationException("Fangschicht: "+was);}
  int Xp(Fahrt f,string akteur){var e=f.BerufEintrag(akteur,"fischer");return e==null?0:e.xp;}
  int Buchungen(Fahrt f,string akteur){var e=f.BerufEintrag(akteur,"fischer");return e==null||e.buchungen==null?0:e.buchungen.Count;}
  void Schritt(Fahrt f,float dt){f.k.zeit+=dt;f.FischTick(dt);}
  Fahrt Neu(float npcPause){
   var f=new Fahrt(0,0,2);
   f.k.gefahr=0;f.p.hp=100000f;f.p.schub=0;f.k.gegner.Clear();f.Wasser.Reset();f.Sprung.Beenden("Fangschicht",true);
   f.k.zeit=22f;f.p.ort=Wasserreise.Becken;
   Muss(f.FischBereitstellen(),"Fischereistelle am Wehrbecken");
   var d=f.s.fischdienst;Muss(d!=null&&d.bereit&&FischPruefenZustand(d)==null,"Fischzustand");
   d.npcPause=npcPause;
   f.p.ort=d.Land;
   Muss(d.buch.Bilanz()==null,"Bilanz zu Beginn");
   return f;
  }
  void LagerFuellen(Fahrt f,int ziel){
   var b=f.s.fischdienst.buch;int ist=b.Bestand(FischSpieler,"fisch");int delta=ziel-ist;
   if(delta<=0)return;
   var a=b.Akt(FischSpieler);OwPosten p=null;
   for(int i=0;i<a.Lager.Count;i++)if(a.Lager[i].Ware=="fisch"){p=a.Lager[i];break;}
   if(p==null){p=new OwPosten{Ware="fisch",Herkunft="probe",Tag=b.Tag,Menge=0};a.Lager.Add(p);}
   p.Menge+=delta;
   OwBilanzzeile z=null;for(int i=0;i<b.Waagebuch.Count;i++)if(b.Waagebuch[i].Ware=="fisch"){z=b.Waagebuch[i];break;}
   if(z==null){z=new OwBilanzzeile{Ware="fisch"};b.Waagebuch.Add(z);}
   z.Zugang+=delta;
   Muss(b.Bilanz()==null,"Bilanz nach Lagervorbereitung");
  }
  int SpielerBisAnlanden(Fahrt f,bool mitWarten,out int ticket){
   var d=f.s.fischdienst;int xp0=Xp(f,"held");
   Muss(f.FischAktionText(out string text)&&text.Contains("Einsteigen"),"Beschriftung Einsteigen");
   Muss(f.FischAktion()&&f.FischSpielerImBoot,"Einsteigen");
   ticket=d.spielerTour;
   Muss(Xp(f,"held")==xp0,"keine Erfahrung beim Einsteigen");
   Muss(f.FischAktionText(out text)&&text.Contains("Ablegen"),"Beschriftung Ablegen");
   Muss(f.FischAktion(),"Ablegen");
   Muss(f.FischAktionText(out text)&&text.Contains("ausfahren"),"Beschriftung Ausfahren");
   Muss(f.FischAktion()&&f.fischBoot.Autofahrt,"Ausfahren");
   for(int i=0;i<2400&&f.fischBoot.Autofahrt;i++)Schritt(f,.1f);
   Muss(!f.fischBoot.Autofahrt,"Fangstelle erreicht");
   var fs=f.FischFangstelleInReichweite();Muss(fs!=null,"Boot an einer Fangstelle");
   int stockVor=d.fangBestand[fs.id-1];
   Muss(f.FischAktionText(out text)&&text.Contains("Netz ausbringen"),"Beschriftung Netz ausbringen");
   Muss(f.FischAktion()&&f.fischBoot.NetzImWasser,"Netz ausgebracht");
   if(mitWarten){
    int fang0=f.fischBoot.NetzFang;
    Muss(f.fischBoot.Abwarten(0),"Abwarten moeglich");
    Muss(f.fischBoot.Abwarten(0,0f)&&f.fischBoot.NetzFang==fang0,"Abwarten ohne dt faengt nichts");
    Muss(Xp(f,"held")==xp0,"Warten gibt keine Erfahrung");
   }
   for(int i=0;i<3200&&f.fischBoot.NetzFang<=0;i++)Schritt(f,.25f);
   Muss(f.fischBoot.NetzFang>0,"echter Fang im Netz");
   Muss(d.fangBestand[fs.id-1]==stockVor-f.fischBoot.NetzFang,"Fangbestand genau einmal entnommen");
   Muss(Xp(f,"held")==xp0,"Fang im Netz gibt noch keine Erfahrung");
   Muss(f.FischAktionText(out text)&&text.Contains("Netz einholen"),"Beschriftung Netz einholen");
   Muss(f.FischAktion()&&!f.fischBoot.NetzImWasser&&f.fischBoot.Korb>0,"Netz eingeholt");
   int korbVor=f.fischBoot.Korb;
   Muss(f.FischAktionText(out text)&&text.Contains("Heimfahrt"),"Beschriftung Heimfahrt");
   Muss(f.FischAktion()&&f.fischBoot.Autofahrt&&f.fischBoot.Zustand.heimfahrt,"Heimfahrt");
   for(int i=0;i<3200&&f.fischBoot.Autofahrt;i++)Schritt(f,.1f);
   Muss(!f.fischBoot.Autofahrt&&Vector2.Distance(f.fischBoot.Ort,f.fischBoot.Anlegestelle)<=f.fischBoot.AnlegeRadius+.2f,"zurueck am Steg");
   Muss(f.FischAktionText(out text)&&text.Contains("anlegen"),"Beschriftung Anlegen");
   Muss(f.FischAktion()&&f.fischBoot.Angelegt,"Anlegen");
   Muss(f.FischAktionText(out text)&&text.Contains("Korb anlanden"),"Beschriftung Anlanden");
   Muss(f.FischAktion()&&f.fischBoot.Fracht==korbVor&&f.fischBoot.Korb==0,"Korb angelandet");
   Muss(!f.fischBoot.Anlanden(0)&&f.fischBoot.Fracht==korbVor,"wiederholte Landung aendert nichts");
   Muss(!f.FischAktionText(out text)||!text.Contains("Korb anlanden"),"keine zweite Anlandung");
   Muss(Xp(f,"held")==xp0,"Landung gibt keine Erfahrung");
   Muss(d.spielerTour==ticket,"Vorgang bleibt bis zum Entladen");
   return korbVor;
  }
  int SpielerEntladen(Fahrt f,int korbVor,int erwarteteXp){
   var d=f.s.fischdienst;
   int lagerVor=f.FischLagerMenge(),spielerVor=d.buch.Bestand(FischSpieler,"fisch"),geliefertVor=d.geliefert,fahrtenVor=d.spielerFahrten;
   int muenzenVor=f.Markt.muenzen;
   Muss(f.FischAktionText(out string text)&&text.Contains("entladen"),"Beschriftung Entladen");
   Muss(f.FischAktion()&&f.fischBoot.Fracht==0,"Entladen");
   Muss(f.FischLagerMenge()==lagerVor+korbVor,"Lager nimmt genau einmal an");
   Muss(d.buch.Bestand(FischSpieler,"fisch")==spielerVor+korbVor,"Spielerlager genau einmal");
   Muss(d.geliefert==geliefertVor+korbVor,"Lieferung genau einmal");
   Muss(d.spielerFahrten==fahrtenVor+1,"Spielerfahrt genau einmal");
   Muss(f.Markt.muenzen==muenzenVor,"Entladen zahlt nichts doppelt");
   Muss(Xp(f,"held")==erwarteteXp,"Erfahrung Spieler nach Uebergabe");
   Muss(d.spielerTour==0,"Spielvorgang abgeschlossen");
   Muss(Buchungen(f,"held")>=1,"Buchung Spieler vorhanden");
   Muss(d.buch.Bilanz()==null,"Bilanz nach Entladen");
   int lagerNach=f.FischLagerMenge(),xpNach=Xp(f,"held"),bestandNach=d.buch.Bestand(FischSpieler,"fisch");
   Muss(!f.fischBoot.Entladen(0)&&f.FischLagerMenge()==lagerNach&&Xp(f,"held")==xpNach,"kein Doppelentladen");
   Muss(!f.fischBoot.Anlanden(0)&&d.buch.Bestand(FischSpieler,"fisch")==bestandNach,"keine Doppelanlandung");
   Muss(f.FischAktionText(out text)&&text.Contains("aussteigen"),"Beschriftung Aussteigen");
   Muss(f.FischAktion()&&!f.FischSpielerImBoot&&f.fischBoot.AktiverAkteur<0,"Aussteigen");
   Muss(Xp(f,"held")==xpNach&&d.spielerTour==0&&f.fischBoot.Fracht==0,"kein Nachtrag beim Aussteigen");
   return xpNach;
  }
  int NpcFahrtBeenden(Fahrt f,int zielFahrten,int maxSchritte){
   int vor=f.s.fischdienst.npcFahrten;
   for(int i=0;i<maxSchritte&&f.s.fischdienst.npcFahrten==vor;i++)Schritt(f,.1f);
   Muss(f.s.fischdienst.npcFahrten==vor+1,"NPC beendet genau eine Fahrt");
   Muss(f.s.fischdienst.npcFahrten==zielFahrten,"NPC Fahrtenzaehler");
   Muss(f.fischBoot.AktiverAkteur<0,"NPC ausgestiegen");
   Muss(f.s.fischdienst.buch.Bilanz()==null,"Bilanz nach NPC Fahrt");
   return f.s.fischdienst.geliefert;
  }
  Muss(BerufIdBekannt("fischer"),"Beruf fischer aus dem Berufsbuch");
  Muss(Berufsbuch.Zeilen!=null,"Berufsbuch vorhanden");

  // 1. Spieler: echter Fang, Warten, Landung, Entladen, zweite Fahrt und Laden.
  var f1=Neu(999999f);
  Muss(Xp(f1,"held")==0&&Buchungen(f1,"held")==0,"Spieler startet ohne Fischererfahrung");
  int korb1=SpielerBisAnlanden(f1,true,out int t1);
  Muss(t1>0,"Spieler hat Vorgangsnummer");
  int xp1=SpielerEntladen(f1,korb1,10);
  int korb2=SpielerBisAnlanden(f1,false,out int t2);
  Muss(t2>t1,"jede neue Fahrt hat einen neuen Vorgang");
  int xp2=SpielerEntladen(f1,korb2,xp1+10);
  Muss(xp2==20&&Buchungen(f1,"held")==2,"Fortschritt mit erneuter Landung genau einmal");
  var e1=f1.BerufEintrag("held","fischer");
  Muss(e1!=null&&!f1.BerufLernenEinmal("held","fischer",10,t1)&&!f1.BerufLernenEinmal("held","fischer",10,t2),"alte Vorgaenge buchen nicht erneut");
  Muss(Xp(f1,"held")==20,"keine Doppelbuchung alter Vorgaenge");
  string jsonSpieler=JsonUtility.ToJson(f1.s);var kopieSpieler=JsonUtility.FromJson<Chronik>(jsonSpieler);
  Spielstand.Teste(kopieSpieler,0);
  Muss(kopieSpieler.fischdienst!=null&&FischPruefenZustand(kopieSpieler.fischdienst)==null,"Laden erhaelt Fischzustand");
  var geladen=new Fahrt(0,0,2,63533777,kopieSpieler);
  Muss(geladen.BerufEintrag("held","fischer")!=null&&geladen.BerufEintrag("held","fischer").xp==20,"Laden erhaelt Spielererfahrung");
  Muss(Buchungen(geladen,"held")==2&&!geladen.BerufLernenEinmal("held","fischer",10,t2),"Laden bucht nicht erneut");
  Muss(geladen.FischBereitstellen()&&geladen.fischBoot!=null&&!geladen.fischBoot.Entladen(0)&&!geladen.fischBoot.Anlanden(0),"Laden erzeugt keine zweite Landung");
  Muss(geladen.BerufEintrag("held","fischer").xp==20,"Laden erhoeht Erfahrung nicht");

  // 2. Spieler: Abbruch ohne Fang erzeugt keine Erfahrung.
  var fA=Neu(999999f);
  Muss(fA.FischAktion()&&fA.FischSpielerImBoot,"Abbruch Einsteigen");
  int tA=fA.s.fischdienst.spielerTour;Muss(tA>0,"Abbruch Vorgang reserviert");
  Muss(fA.FischAktion(),"Abbruch Ablegen");
  Muss(fA.FischAktion()&&fA.fischBoot.Autofahrt,"Abbruch Ausfahren");
  Muss(fA.FischAktion()&&fA.fischBoot.Autofahrt&&fA.fischBoot.Zustand.heimfahrt,"Abbruch Heimfahrt");
  for(int i=0;i<3200&&fA.fischBoot.Autofahrt;i++)Schritt(fA,.1f);
  Muss(fA.FischAktion()&&fA.fischBoot.Angelegt,"Abbruch Anlegen");
  Muss(fA.FischAktionText(out string textA)&&textA.Contains("aussteigen"),"Abbruch Aussteigen");
  Muss(fA.FischAktion()&&fA.fischBoot.AktiverAkteur<0,"Abbruch beendet");
  Muss(Xp(fA,"held")==0&&Buchungen(fA,"held")==0&&fA.s.fischdienst.spielerTour==0,"Abbruch ohne Erfahrung");
  Muss(!fA.BerufLernenEinmal("held","fischer",10,tA)&&Xp(fA,"held")==0,"Abbruch Vorgang nicht nachbuchbar");

  // 3. Fischer-NPC: Wetterabbruch ohne Fang, dann zwei echte Fahrten.
  var fN=Neu(0f);var dN=fN.s.fischdienst;fN.p.ort=dN.Land+new Vector2(1000f,1000f);
  bool sturmJetzt=false;
  fN.FischWetterQuelle=q=>new FischerbootWetter{regen=0f,sturm=sturmJetzt?1f:0f,temperatur=16f,wind=Vector2.zero};
  int npcFahrten0=dN.npcFahrten,geliefertN0=dN.geliefert;
  for(int i=0;i<800&&dN.npcFahrten==npcFahrten0&&fN.fischBoot.AktiverAkteur!=1;i++)Schritt(fN,.1f);
  Muss(fN.fischBoot.AktiverAkteur==1&&dN.npcTour>0,"NPC startet Fahrt");
  sturmJetzt=true;
  for(int i=0;i<12000&&dN.npcFahrten==npcFahrten0;i++)Schritt(fN,.1f);
  Muss(dN.npcFahrten==npcFahrten0+1&&fN.fischBoot.AktiverAkteur<0,"NPC Wetterabbruch beendet");
  Muss(dN.geliefert==geliefertN0&&Xp(fN,FischNpc)==0&&Buchungen(fN,FischNpc)==0,"NPC Abbruch ohne Fang und Erfahrung");
  Muss(dN.npcTour==0&&dN.buch.Bilanz()==null,"NPC Abbruch sauber");
  sturmJetzt=false;fN.FischWetterQuelle=null;
  Muss(dN.npcPause>0f,"NPC Pause nach Abbruch");
  for(int i=0;i<20;i++)Schritt(fN,.1f);
  Muss(Xp(fN,FischNpc)==0&&dN.geliefert==geliefertN0,"NPC Warten in Pause ohne Erfahrung");
  dN.npcPause=0f;
  int lagerN0=fN.FischLagerMenge();
  int gelN1=NpcFahrtBeenden(fN,npcFahrten0+2,12000);
  int npcFang1=gelN1-geliefertN0;
  Muss(npcFang1>0&&fN.FischLagerMenge()==lagerN0+npcFang1,"NPC Lager genau einmal");
  Muss(Xp(fN,FischNpc)==10&&Buchungen(fN,FischNpc)==1,"NPC Erfahrung einmal nach Uebergabe");
  dN.npcPause=0f;
  int lagerN1=fN.FischLagerMenge();
  int gelN2=NpcFahrtBeenden(fN,npcFahrten0+3,12000);
  int npcFang2=gelN2-gelN1;
  Muss(npcFang2>0&&fN.FischLagerMenge()==lagerN1+npcFang2,"NPC Lager mit erneuter Fahrt genau einmal");
  Muss(Xp(fN,FischNpc)==20&&Buchungen(fN,FischNpc)==2,"NPC Fortschritt mit erneuter Fahrt genau einmal");
  string jsonNpc=JsonUtility.ToJson(fN.s);var kopieNpc=JsonUtility.FromJson<Chronik>(jsonNpc);
  Spielstand.Teste(kopieNpc,0);
  Muss(kopieNpc.fischdienst!=null&&FischPruefenZustand(kopieNpc.fischdienst)==null,"NPC Laden erhaelt Zustand");
  var en=fN.BerufEintrag(FischNpc,"fischer");
  Muss(en!=null&&en.xp==20&&en.buchungen!=null&&en.buchungen.Count==2,"NPC Buchungen erhalten");
  Muss(!fN.BerufLernenEinmal(FischNpc,"fischer",10,en.buchungen[0])&&!fN.BerufLernenEinmal(FischNpc,"fischer",10,en.buchungen[1])&&Xp(fN,FischNpc)==20,"NPC alte Vorgaenge nicht erneut");

  // 4. Spieler: volles Lager blockiert Entladen und Erfahrung, bis Platz ist.
  var fO=Neu(999999f);var dO=fO.s.fischdienst;
  int korbO=SpielerBisAnlanden(fO,false,out int tO);Muss(tO>0,"Overflow Spieler Vorgang");
  LagerFuellen(fO,Ortswirtschaft.MaxMenge);
  int postenVorO=dO.buch.Bestand(FischPosten,"fisch"),spielerVollO=dO.buch.Bestand(FischSpieler,"fisch"),lagerVollO=fO.FischLagerMenge();
  for(int i=0;i<2;i++){
   Muss(fO.FischAktionText(out string textO)&&textO.Contains("entladen"),"Overflow Entladen Text");
   Muss(fO.FischAktion(),"Overflow Entladen Aufruf");
   Muss(fO.fischBoot.Fracht==korbO&&Xp(fO,"held")==0&&dO.spielerTour==tO,"Overflow keine Erfahrung und Fracht bleibt");
   Muss(dO.geliefert==0&&dO.buch.Bestand(FischPosten,"fisch")==postenVorO,"Overflow kein Postenzugang");
   Muss(dO.buch.Bestand(FischSpieler,"fisch")==spielerVollO&&fO.FischLagerMenge()==lagerVollO,"Overflow kein Lagerzuwachs");
   Muss(dO.buch.Bilanz()==null,"Overflow Bilanz");
  }
  Muss(fO.FischVerkaufen(korbO),"Overflow Platz schaffen");
  int xpO=SpielerEntladen(fO,korbO,10);
  Muss(xpO==10&&Buchungen(fO,"held")==1,"Overflow Erfahrung erst nach Uebergabe");

  // 5. Fischer-NPC: volles Lager stoppt Entladen und Erfahrung, bis Platz ist.
  var fNO=Neu(0f);var dNO=fNO.s.fischdienst;fNO.p.ort=dNO.Land+new Vector2(1000f,1000f);
  LagerFuellen(fNO,Ortswirtschaft.MaxMenge);
  int postenVorNO=dNO.buch.Bestand(FischPosten,"fisch"),spielerVollNO=dNO.buch.Bestand(FischSpieler,"fisch"),geliefertVorNO=dNO.geliefert;
  for(int i=0;i<16000;i++){
   Schritt(fNO,.1f);
   if(fNO.fischBoot.AktiverAkteur==1&&fNO.fischBoot.Angelegt&&fNO.fischBoot.Korb==0&&fNO.fischBoot.Fracht>0)break;
  }
  Muss(fNO.fischBoot.AktiverAkteur==1&&fNO.fischBoot.Angelegt&&fNO.fischBoot.Korb==0&&fNO.fischBoot.Fracht>0,"NPC wartet mit Fracht am Steg");
  int frachtNO=fNO.fischBoot.Fracht;
  for(int i=0;i<40;i++)Schritt(fNO,.1f);
  Muss(fNO.fischBoot.Fracht==frachtNO&&dNO.npcFahrten==0&&dNO.geliefert==geliefertVorNO,"NPC Overflow kein Entladen");
  Muss(Xp(fNO,FischNpc)==0&&Buchungen(fNO,FischNpc)==0,"NPC Overflow keine Erfahrung");
  Muss(dNO.buch.Bestand(FischPosten,"fisch")==postenVorNO&&dNO.buch.Bestand(FischSpieler,"fisch")==spielerVollNO,"NPC Overflow kein Lagerzuwachs");
  Muss(dNO.buch.Bilanz()==null,"NPC Overflow Bilanz");
  Muss(fNO.FischVerkaufen(frachtNO),"NPC Overflow Platz schaffen");
  int spielerFreiNO=dNO.buch.Bestand(FischSpieler,"fisch");
  int gelNOf=NpcFahrtBeenden(fNO,1,4000);
  Muss(gelNOf==geliefertVorNO+frachtNO,"NPC Overflow liefert genau einmal");
  Muss(dNO.buch.Bestand(FischSpieler,"fisch")==spielerFreiNO+frachtNO,"NPC Overflow Spielerlager genau einmal");
  Muss(dNO.buch.Bestand(FischPosten,"fisch")==postenVorNO,"NPC Overflow Posten leer");
  Muss(Xp(fNO,FischNpc)==10&&Buchungen(fNO,FischNpc)==1,"NPC Overflow Erfahrung erst nach Uebergabe");

  // 6. Ueberlauf: Erfahrung deckelt am Maximum, erschoepfte Vorgangsnummer bucht nicht.
  var fC=Neu(999999f);
  Muss(fC.BerufLernen("held","fischer",BerufMaxXp-5),"Ausgangserfahrung nahe Maximum");
  int korbC=SpielerBisAnlanden(fC,false,out int tC);Muss(tC>0,"Deckel Vorgang");
  int xpC=SpielerEntladen(fC,korbC,BerufMaxXp);
  Muss(xpC==BerufMaxXp&&Buchungen(fC,"held")==1,"Erfahrung gedeckelt und einmal gebucht");
  fC.s.berufsfolge=int.MaxValue;
  Muss(fC.BerufVorgangReservieren()==0&&fC.s.berufsfolge==int.MaxValue,"Vorgangsnummer laeuft nicht ueber");
  int korbC2=SpielerBisAnlanden(fC,false,out int tC2);Muss(tC2==0,"ohne freie Vorgangsnummer kein Vorgang");
  int xpC2=SpielerEntladen(fC,korbC2,BerufMaxXp);
  Muss(xpC2==BerufMaxXp&&Buchungen(fC,"held")==1,"Ueberlauf bucht keine Erfahrung");
  return "Fangschicht OK · Spieler 2 echte Fahrten (10->20) · NPC Wetterabbruch 0, 2 echte Fahrten (10->20) · Laden, Abbruch, Warten, Doppelanlandung und volles Lager ohne Doppelbuchung · Erfahrung gedeckelt ("+BerufMaxXp+")";
 }
}
public partial class Ablauf {
 public IEnumerator FangschichtProbe(){
  yield return null;
  string bericht=Fahrt.FangschichtSelbstpruefung();
  Log(bericht);
  yield return null;
  Application.Quit(0);
 }
}
}
