using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// D34: Eigenstaendige Pruefung im neuen Modul auf einer echten Fahrt mit
// echtem Gebiet, echtem Terrain und echtem Fischerboot. Aufruf: --fischprobe
public partial class Fahrt {
 public string FischSelbstpruefung(){
  void Muss(bool ok,string was){if(!ok)throw new InvalidOperationException("Fischdienst: "+was);}
  int takte=0;
  void Schritt(float dt){k.zeit+=dt;FischTick(dt);takte++;}
  k.gefahr=0;p.hp=100000f;p.schub=0;k.gegner.Clear();Wasser.Reset();Sprung.Beenden("Probe",true);
  k.zeit=22f;p.ort=Wasserreise.Becken;
  Muss(FischBereitstellen(),"Fischereistelle am Wehrbecken nicht gefunden");
  var d=s.fischdienst;Muss(d!=null&&d.bereit,"Zustand bereit");
  Muss(FischPruefenZustand(d)==null,"Zustand gueltig");
  Muss(d.Land.x>=d.See.x-.6f||d.Land.y>=d.See.y-.6f,"Ufer im Osten oder Sueden");
  Muss(FischTiefe(d.Land)<=.001f&&g.Frei(d.Land,.34f,Offen),"Ufer begehbar und trocken");
  Muss(FischTiefe(d.Anker)>=fischBoot.Mindesttiefe&&FischTiefe(d.Anker)>0f,"Anleger im Wasser tief genug");
  Muss(Vector2.Distance(d.Land,d.Anker)<=fischBoot.EinsteigReichweite,"Einstieg in Reichweite");
  Muss(d.fangAnfang.Length>=1&&d.fangAnfang.Length<=FischMaxFang,"Fangstellen");
  for(int i=0;i<d.FangAnzahl;i++){
   Muss(FischTiefe(d.FangPunkt(i))>=FischReiseBedarf,"Fangstelle tief genug");
   Muss(FischLinieTief(d.Anker,d.FangPunkt(i),FischReiseBedarf),"Fahrrinne ueber Wasser");
   Muss(d.fangBestand[i]==d.fangAnfang[i]&&d.fangBestand[i]>0,"endlicher Anfangsbestand");
  }
  p.ort=d.Land;
  Muss(FischAktionText(out string text)&&text.Contains("Einsteigen"),"Beschriftung Einsteigen");
  Muss(FischAktion(),"Einsteigen ueber vorhandene Aktion");
  Muss(fischBoot.AktiverAkteur==0&&fischBoot.Angelegt,"Spieler reserviert das Boot");
  Muss(Vector2.Distance(p.ort,d.Land)<.01f,"Einsteigen teleportiert nicht");
  Muss(FischAktionText(out text)&&text.Contains("Ablegen"),"Beschriftung Ablegen");
  Muss(FischAktion()&&!fischBoot.Angelegt,"Ablegen");
  Muss(FischAktionText(out text)&&text.Contains("ausfahren"),"Beschriftung Ausfahren");
  Muss(FischAktion()&&fischBoot.Autofahrt,"Ausfahren startet");
  var start=fischBoot.Ort;var vor=start;string zielName="";var fs=FischFangstelleInReichweite();
  if(fs!=null)zielName=fs.name;
  for(int i=0;i<1500&&fischBoot.Autofahrt;i++){
   Schritt(.1f);
   Muss(FischTiefe(fischBoot.Ort)>=fischBoot.Mindesttiefe-.002f,"Fahrt bleibt ueber Wasser");
   float schritt=Vector2.Distance(vor,fischBoot.Ort);
   Muss(schritt<=.5f,"keine Teleportation auf der Hinfahrt");
   Muss(schritt>.00001f,"Fahrt bewegt das Boot");
   vor=fischBoot.Ort;
  }
  Muss(!fischBoot.Autofahrt,"Fangstelle erreicht");
  Muss(Vector2.Distance(start,fischBoot.Ort)>2f,"echte Strecke zurueckgelegt");
  fs=FischFangstelleInReichweite();Muss(fs!=null,"Boot liegt an einer Fangstelle");
  int fi=fs.id-1;int stockVor=d.fangBestand[fi];
  Muss(FischAktionText(out text)&&text.Contains("Netz ausbringen"),"Beschriftung Netz ausbringen");
  Muss(FischAktion()&&fischBoot.NetzImWasser,"Netz ausgebracht");
  for(int i=0;i<240&&fischBoot.NetzFang<=0;i++){
   Schritt(.25f);
   Muss(FischTiefe(fischBoot.NetzOrt)>=.25f,"Netz nie an Land");
   if(i%20==0)Muss(Vector2.Distance(vor,fischBoot.Ort)<4f,"Boot bleibt am Netz");
  }
  Muss(fischBoot.NetzFang>0,"endlicher Fang im Netz");
  Muss(d.fangBestand[fi]==stockVor-fischBoot.NetzFang,"Bestand genau einmal entnommen");
  Muss(FischAktionText(out text)&&text.Contains("Netz einholen"),"Beschriftung Netz einholen");
  Muss(FischAktion()&&!fischBoot.NetzImWasser&&fischBoot.Korb>0,"Netz eingeholt");
  int korbVor=fischBoot.Korb;
  Muss(FischAktionText(out text)&&text.Contains("Heimfahrt"),"Beschriftung Heimfahrt");
  Muss(FischAktion()&&fischBoot.Autofahrt&&fischBoot.Zustand.heimfahrt,"Heimfahrt startet");
  vor=fischBoot.Ort;
  for(int i=0;i<1800&&fischBoot.Autofahrt;i++){
   Schritt(.1f);
   Muss(FischTiefe(fischBoot.Ort)>=fischBoot.Mindesttiefe-.002f,"Heimfahrt bleibt ueber Wasser");
   Muss(Vector2.Distance(vor,fischBoot.Ort)<=.5f,"keine Teleportation auf der Heimfahrt");
   vor=fischBoot.Ort;
  }
  Muss(!fischBoot.Autofahrt&&Vector2.Distance(fischBoot.Ort,fischBoot.Anlegestelle)<=fischBoot.AnlegeRadius+.2f,"zurueck am Steg");
  Muss(FischAktionText(out text)&&text.Contains("anlegen"),"Beschriftung Anlegen");
  Muss(FischAktion()&&fischBoot.Angelegt,"Anlegen");
  Muss(FischAktionText(out text)&&text.Contains("Korb anlanden"),"Beschriftung Anlanden");
  Muss(FischAktion()&&fischBoot.Fracht==korbVor&&fischBoot.Korb==0,"Anlanden genau einmal");
  int lagerVor=FischLagerMenge();
  Muss(FischAktionText(out text)&&text.Contains("entladen"),"Beschriftung Entladen");
  Muss(FischAktion()&&fischBoot.Fracht==0,"Entladen");
  Muss(FischLagerMenge()==lagerVor+korbVor,"Lager nimmt die Fracht genau einmal an");
  Muss(d.buch.Bilanz()==null,"Postenbilanz nach Entladen");
  var e=BerufEintrag("held","fischer");Muss(e!=null&&e.xp==10,"einmalige Erfahrung Spieler");
  Muss(FischAktionText(out text)&&text.Contains("aussteigen"),"Beschriftung Aussteigen");
  Muss(FischAktion()&&!FischSpielerImBoot&&fischBoot.AktiverAkteur<0,"Aussteigen");
  Muss(Vector2.Distance(p.ort,d.Land)<.01f,"Ausstieg am Ufer");
  Muss(BerufEintrag("held","fischer").xp==10,"keine doppelte Erfahrung Spieler");
  d.npcPause=0f;int geliefertVor=d.geliefert;bool npcImBoot=false;
  for(int i=0;i<7000&&d.npcFahrten<1;i++){
   Schritt(.1f);
   if(fischBoot.AktiverAkteur==1){npcImBoot=true;Muss(FischTiefe(fischBoot.Ort)>=fischBoot.Mindesttiefe-.002f,"NPC ueber Wasser");}
  }
  Muss(npcImBoot,"Fischer nutzt dasselbe Boot");
  Muss(d.npcFahrten>=1&&fischBoot.AktiverAkteur<0,"Fischer beendet Fahrt und steigt aus");
  Muss(d.geliefert>geliefertVor,"Fischer liefert am selben Posten ab");
  Muss(d.npcPause>0f,"echte Pause nach der Fahrt");
  var en=BerufEintrag(FischNpc,"fischer");Muss(en!=null&&en.xp==10,"einmalige Erfahrung Fischer");
  Muss(d.buch.Bilanz()==null,"Postenbilanz nach Fischerfahrt");
  float pause=d.npcPause;var pOrt=p.ort;var bOrt=fischBoot.Ort;
  k.zeit+=0f;FischTick(0f);
  Muss(d.npcPause==pause&&fischBoot.Ort==bOrt,"Pause mit dt=0 friert ein");
  if(pause>0f){
   Schritt(.5f);
   Muss(d.npcPause==Max(0f,pause-.5f)&&fischBoot.Ort==bOrt,"Pause wird fortgesetzt");
  }
  int npcFahrten=d.npcFahrten,geliefert=d.geliefert;
  string json=JsonUtility.ToJson(s);var kopie=JsonUtility.FromJson<Chronik>(json);
  Spielstand.Teste(kopie,0);
  Muss(kopie.fischdienst!=null&&FischPruefenZustand(kopie.fischdienst)==null,"Laden erhaelt Fischdienst");
  Muss(kopie.fischdienst.npcFahrten==npcFahrten&&kopie.fischdienst.geliefert==geliefert,"Ladevergleich Fahrten und Lieferung");
  Muss(kopie.fischdienst.fangBestand.Length==d.fangBestand.Length&&kopie.fischdienst.fangBestand[0]==d.fangBestand[0],"Ladevergleich Bestand");
  Muss(kopie.fischdienst.buch.Bestand(FischPosten,"fisch")+kopie.fischdienst.buch.Bestand(FischSpieler,"fisch")+kopie.fischdienst.buch.Bestand(FischAbnehmer,"fisch")==FischLagerMenge(),"Ladevergleich Lager");
  return "Fischdienst OK · Ufer("+d.Land.x.ToString("F1")+","+d.Land.y.ToString("F1")+") · Anleger("+d.Anker.x.ToString("F1")+","+d.Anker.y.ToString("F1")+") · "+d.FangAnzahl+" Fangstellen · Spieler und Fischer fuhren ueber Wasser · Beute begrenzt und genau einmal entladen · Lager "+FischLagerMenge()+" · Bilanz ok · "+takte+" Takte";
 }
}
public partial class Ablauf {
 IEnumerator FischProbe(){
  yield return null;
  var f=new Fahrt(0,0,2);
  string bericht=f.FischSelbstpruefung();
  Log(bericht);
  yield return null;
  Application.Quit(0);
 }
}
}
