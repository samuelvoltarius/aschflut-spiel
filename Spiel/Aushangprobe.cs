using System;using System.Collections;using UnityEngine;
namespace Aschflut {
// --aushangprobe --weltport P --weltname N --weltrolle R --weltform F: der Aushang gegen den Prüfstand tools/dorf/aushangprobe.py.
// Alle Handlungen laufen über E und die Tasten des Fensters, der Prüfstand stellt die Figur an den nächsten Platz.
public partial class Ablauf {
 IEnumerator Aushangprobe(){
  Bereit();ton.stumm=true;u.merken=true;WeltprobeFokus=()=>true;int fehl=0;bool da=false;void Soll(bool ok,string s){Log((ok?"ok | ":"ABWEICHUNG | ")+"AUSHANG | "+s);if(!ok)fehl++;}
  IEnumerator Warte(Func<bool> f,float sek){float ende=Time.realtimeSinceStartup+sek;while(!(da=f())&&Time.realtimeSinceStartup<ende){Bildgang(.016f);yield return null;}Bildgang(.016f);}
  bool Ruhig()=>hilfeOffen==null&&hilfeAus.Count==0;
  NetzSchaden Baum()=>netzAushang==null?null:Array.Find(netzAushang.stoerungen,s=>s.art=="baum");
  NetzGesuch Schmiede()=>netzAushang==null?null:Array.Find(netzAushang.auftraege,a=>a.betrieb=="schmiede");
  IEnumerator Ansicht(string name){Bildgang(.016f);yield return null;Bildgang(.016f);Foto(name,bQA,hQA);}
  WeltprobeStart();yield return Warte(()=>weltprobeLeitung!=null&&weltprobeLeitung.Bereit&&netzStand!=null,180);Soll(da,"Mit dem Dienst verbunden");
  yield return Warte(()=>netzAushang?.betriebe!=null,60);Soll(da&&netzAushang.betriebe.Length==10,"Zehn Betriebe gelesen");
  Soll(netzAushang!=null&&AushangZahl==0&&netzHinweis!="Aushang","Anfangs braucht niemand Hilfe");
  AushangOeffnen();aushangSeite=0;yield return Ansicht("aushang-leer");Prueftaste(KeyCode.Escape);Soll(fenster=="","Esc schließt den Aushang");
  bool gemeldet=false;yield return Warte(()=>{gemeldet|=netzHinweis.StartsWith("Aushang: Baum");return Baum()!=null&&Schmiede()!=null;},120);Soll(da,"Baum und Gesuch kommen vom Server");Soll(gemeldet,"Der neue Schaden meldet sich");
  Soll(Schmiede()!=null&&!Schmiede().nurDorf&&Schmiede().grund!="","Gesuch: "+Schmiede()?.menge+" "+Schmiede()?.ware+", "+Schmiede()?.grund);
  // Holzplatz
  yield return Warte(()=>AushangHinweis()?.StartsWith("E · Kaufen")==true,60);Soll(da,"Am Holzplatz: "+AushangHinweis());yield return Ansicht("hud-holzplatz");
  Prueftaste(KeyCode.E);Soll(fenster=="netzaushang"&&aushangSeite==1,"E öffnet die Betriebe");yield return Warte(Ruhig,20);yield return Ansicht("aushang-betriebe");
  Soll(NetzBestand("holz")==0,"Kein Holz in der Tasche");if(Baum()==null||Schmiede()==null){Log("AUSHANG | Ende, abgebrochen");WeltprobeEnde();Application.Quit(1);yield break;}
  int noetig=(Baum()?.menge??0)+(Schmiede()?.menge??0),gold0=netzStand.gold;var forst=Array.Find(netzAushang.betriebe,b=>b.id=="forst");
  while(aushangMenge<noetig&&ProbeKlick("+")){}while(aushangMenge>noetig&&ProbeKlick("−")){}
  int preis=forst.preis;Soll(ProbeKlick(noetig+" Holz kaufen · "+noetig*preis+" Münzen"),"Taste für "+noetig+" Holz");
  yield return Warte(()=>Ruhig()&&NetzBestand("holz")>=noetig,30);Soll(da&&netzStand.gold==gold0-noetig*preis,"Gekauft, Münzen "+gold0+" auf "+netzStand.gold+": "+hilfeMeldung);Fenster("");
  // Schmiede
  yield return Warte(()=>AushangHinweis()?.StartsWith("E · Gesucht")==true,90);Soll(da,"An der Schmiede: "+AushangHinweis());
  Fenster("netz");netzRegister=4;yield return Ansicht("karte");Soll(ProbeKlick("Aushang der Zuflucht · "+AushangZahl)&&fenster=="netzaushang","Die Karte führt zum Aushang");
  yield return Warte(Ruhig,20);yield return Ansicht("aushang-gesuch");int gibt=Schmiede()?.menge??0,gold1=netzStand.gold,lohn=gibt*(Schmiede()?.preis??0);
  Soll(ProbeKlick(gibt+" Holz abgeben"),"Gesuch beliefern");yield return Warte(()=>Ruhig()&&Schmiede()==null&&netzStand.gold!=gold1,30);Soll(da&&netzStand.gold==gold1+lohn,"Geliefert, Münzen "+gold1+" auf "+netzStand.gold+", versprochen "+lohn+": "+hilfeMeldung);
  yield return Ansicht("aushang-geliefert");Fenster("");
  // Baum
  yield return Warte(()=>AushangHinweis()?.StartsWith("E · Helfen")==true,90);Soll(da,"Am Westweg: "+AushangHinweis());yield return Ansicht("hud-baum");
  Prueftaste(KeyCode.E);Soll(fenster=="netzaushang"&&aushangSeite==0,"E öffnet die Gesuche");yield return Warte(Ruhig,20);yield return Ansicht("aushang-hilfe");
  yield return Warte(()=>aushangBaum,10);Soll(aushangBaum&&aushangBaum.activeInHierarchy,"Der Baum liegt auf dem Weg");Soll(fahrt.g.Frei(new Vector2(Baum().x,Baum().z),.3f,fahrt.Offen,true),"Der Baum sperrt im Spiel nicht");{var ui=fenster;Fenster("");versteckt=true;Bildgang(.016f);var m=fahrt.g.Szene(new Vector2(Baum().x,Baum().z),.4f);cam.fieldOfView=50;cam.transform.position=m+new Vector3(6,3.2f,2.5f);cam.transform.LookAt(m);spiegel.Tick();Foto("baum-liegt",bQA,hQA);versteckt=false;Fenster(ui);AushangHolen();Bildgang(.016f);yield return Warte(Ruhig,20);Bildgang(.016f);}
  int holz=Baum().menge;Soll(ProbeKlick(holz+" Holz geben"),"Material geben");yield return Warte(()=>Ruhig()&&Baum()?.geliefert==holz,30);Soll(da,"Material liegt da: "+hilfeMeldung);
  int griffe=0,absagen=0;while(Baum()!=null&&griffe<20){
   yield return Warte(()=>Ruhig()&&aushangGriff<=Time.unscaledTime,20);if(Baum()==null)break;int vor=Baum().geleistet;if(!ProbeKlick("Mit anpacken")){Soll(false,"Taste „Mit anpacken“ fehlt");break;}griffe++;
   if(griffe==2)yield return Ansicht("aushang-anpacken");
   yield return Warte(()=>Ruhig()&&(Baum()==null||Baum().geleistet>vor||hilfeSchlecht),30);if(hilfeSchlecht&&++absagen<4){griffe--;Log("AUSHANG | Absage: "+hilfeMeldung);continue;}if(!da){Soll(false,"Handgriff "+griffe+": "+hilfeMeldung);break;}
  }
  Soll(Baum()==null&&griffe==6,"Nach "+griffe+" Handgriffen verschwindet der Baum: "+hilfeMeldung+", Absagen "+absagen);yield return Warte(()=>!aushangBaum,10);Soll(!aushangBaum,"Der Weg ist wieder frei");yield return Ansicht("aushang-fertig");Fenster("");
  // Imkerei: Hauptware und Nebenware, sie steht als nächster Betrieb zuoberst
  NetzBetrieb Imker()=>netzAushang?.betriebe==null?null:Array.Find(netzAushang.betriebe,o=>o.id=="imkerei");
  yield return Warte(()=>AushangHinweis()?.StartsWith("E · Kaufen")==true&&Imker()!=null&&AushangHier(Imker().x,Imker().z),120);Soll(da,"An der Imkerei: "+AushangHinweis());
  Prueftaste(KeyCode.E);yield return Warte(()=>Ruhig()&&Imker().dazu!=null&&Imker().dazu.Length==1&&Imker().dazu[0].abzugeben>0&&Imker().abzugeben>0,60);Soll(da,"Honig und Wachs im Angebot");u.RolleZurueck("aushang");
  for(int i=0;i<25&&aushangMenge>1;i++)ProbeKlick("−");yield return Ansicht("aushang-imkerei");
  foreach(var ware in new[]{"honig","wachs"}){
   int gold=netzStand.gold,je=ware=="honig"?Imker().preis:Imker().dazu[0].preis;string name=ware=="honig"?"Honig":"Wachs";
   Soll(ProbeKlick("1 "+name+" kaufen · "+je+" Münzen"),"Taste für "+name);yield return Warte(()=>Ruhig()&&NetzBestand(ware)==1,30);Soll(da&&netzStand.gold==gold-je,name+" gekauft, Münzen "+gold+" auf "+netzStand.gold+": "+hilfeMeldung);
  }
  yield return Ansicht("aushang-imkerei-gekauft");Fenster("");
  Log("AUSHANG | Ende, Abweichungen "+fehl);WeltprobeEnde();Application.Quit(fehl==0?0:1);
 }
}}
