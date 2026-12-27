using System;using System.Collections;using UnityEngine;
namespace Aschflut {
// --geschichtsprobe --weltport P --weltname N --weltrolle R --weltform F: die Geschichte gegen den Prüfstand tools/dorf/geschichtsprobe.py.
// Alle Handlungen laufen über E, J und die Tasten des Fensters. Der Prüfstand stellt die Figur an den nächsten Platz und lässt die Leittiere fallen.
public partial class Ablauf {
 IEnumerator Geschichtsprobe(){
  Bereit();ton.stumm=true;u.merken=true;WeltprobeFokus=()=>true;int fehl=0;bool da=false;void Soll(bool ok,string s){Log((ok?"ok | ":"ABWEICHUNG | ")+"GESCHICHTE | "+s);if(!ok)fehl++;}
  IEnumerator Warte(Func<bool> f,float sek){float ende=Time.realtimeSinceStartup+sek;while(!(da=f())&&Time.realtimeSinceStartup<ende){Bildgang(.016f);yield return null;}Bildgang(.016f);}
  bool Ruhig()=>hilfeOffen==null&&hilfeAus.Count==0;
  NetzGeschichtsschritt S(string id)=>netzGeschichte==null?null:Array.Find(netzGeschichte.schritte,s=>s.id==id);
  bool Fertig(string id)=>S(id)!=null&&!S(id).Offen;bool Offen(string id)=>S(id)!=null&&S(id).Offen;
  bool Stelle(string id)=>GeschichteStelle(out var s,out _)&&s.id==id;
  IEnumerator Ansicht(string name){Bildgang(.016f);yield return null;Bildgang(.016f);Foto(name,bQA,hQA);}
  IEnumerator Mit(string id){ // ein Schritt mit E
   yield return Warte(()=>Stelle(id)&&Ruhig(),120);Soll(da,"Am Platz von „"+id+"“: "+GeschichteHinweis());
   Prueftaste(KeyCode.E);yield return Warte(()=>Fertig(id),30);Soll(da&&fenster=="","„"+id+"“ mit E getan: "+hilfeMeldung);
  }
  WeltprobeStart();yield return Warte(()=>weltprobeLeitung!=null&&weltprobeLeitung.Bereit&&netzStand!=null,180);Soll(da,"Mit dem Dienst verbunden");
  yield return Warte(()=>netzGeschichte!=null,60);Soll(da&&Offen("ufer")&&!netzGeschichte.tor,"Stand kommt beim Beitritt, erster Schritt offen, Tor zu");
  if(!da){Log("GESCHICHTE | Ende, abgebrochen");WeltprobeEnde();Application.Quit(1);yield break;}
  int volk=NetzSelbst()?.herkunft??0;string v=volk==1?"asche":volk==2?"gezeiten":"hirten";Soll(volk>=1&&volk<=3&&Offen(v+".ort"),"Herkunft "+volk+" hat ihren ersten Schritt");
  Fenster("");yield return Ansicht("hud-anfang");Prueftaste(TasteFuer(Bel.Buch));Soll(fenster=="netzgeschichte",TN(Bel.Buch)+" öffnet die Geschichte");yield return Warte(Ruhig,20);yield return Ansicht("fenster-anfang");
  Soll(ProbeKlick("Anzeigen")&&GeschichteZiel()?.id==v+".ort","„Anzeigen“ wechselt das Ziel");yield return Ansicht("fenster-ziel");Prueftaste(KeyCode.Escape);Soll(fenster=="","Esc schließt");
  yield return Ansicht("hud-herkunft");geschichteFolge="";
  yield return Warte(()=>Stelle("ufer"),60);yield return Ansicht("hud-am-ort");
  yield return Mit("ufer");yield return Ansicht("hud-getan");Soll(Offen("glutpanzer")&&Offen("nebelfluegel"),"Beide Leittiere sind offen");
  Fenster("netz");netzRegister=4;yield return Ansicht("karte");Soll(ProbeKlick("Deine Geschichte  "+TN(Bel.Buch))&&fenster=="netzgeschichte","Die Karte führt zur Geschichte");yield return Warte(Ruhig,20);yield return Ansicht("fenster-leittiere");Fenster("");
  // Herkunft: der zweite Schritt hat zwei Wege und öffnet deshalb das Fenster. Beim Gezeitenvolk gilt der erste, bei den anderen der zweite.
  yield return Mit(v+".ort");
  {
   yield return Warte(()=>Stelle(v+".spur")&&Ruhig(),120);Soll(da,"Am zweiten Platz: "+GeschichteHinweis());Prueftaste(KeyCode.E);Soll(fenster=="netzgeschichte"&&!Fertig(v+".spur"),"Bei zwei Wegen öffnet E das Fenster");
   yield return Warte(Ruhig,20);yield return Ansicht("fenster-wahl");int vor=NetzBestand("trank");
   Soll(ProbeKlick(volk!=3?"Hier tun":"1 "+Klartext.Ware("trank")+" geben",volk==2),"Taste für den Weg an diesem Platz");yield return Warte(()=>Fertig(v+".spur"),30);Soll(da,"Weg im Fenster getan: "+hilfeMeldung);
   if(volk==3){yield return Warte(()=>NetzBestand("trank")==vor-1,15);Soll(da,"Ein Heiltrank abgegeben, "+vor+" auf "+NetzBestand("trank"));}Fenster("");
  }
  yield return Mit(v+".ende");
  // Das stumme Tor
  yield return Warte(()=>AmTor(out bool n)&&!n&&Ruhig(),120);Soll(da&&GeschichteHinweis()=="E · Das stumme Tor","Am Tor: "+GeschichteHinweis());yield return Ansicht("tor-zu");
  Prueftaste(KeyCode.E);yield return Warte(()=>Ruhig()&&hilfeSchlecht,30);Soll(da&&hilfeMeldung.StartsWith("Das Tor bleibt stumm"),"Noch zu: "+hilfeMeldung);yield return Ansicht("tor-absage");
  yield return Warte(()=>Fertig("glutpanzer")&&Fertig("nebelfluegel")&&netzGeschichte.tor,120);Soll(da&&Offen("kronenhirsch"),"Beide Leittiere gefallen, Tor frei");
  yield return Warte(()=>GeschichteHinweis()=="E · Durch das stumme Tor",30);Soll(da,"Am Tor: "+GeschichteHinweis());Prueftaste(KeyCode.E);
  yield return Warte(()=>AmTor(out bool n)&&n&&Ruhig(),30);Soll(da,"Nördlich des Tors: "+hilfeMeldung);yield return Warte(()=>false,2);Soll(AmTor(out bool bleibt)&&bleibt,"Die Figur bleibt dort");yield return Ansicht("tor-nord");
  yield return Warte(()=>Offen("flutglocke")&&Ruhig(),120);Soll(da,"Kronenhirsch besiegt, Flutglocke offen");
  Prueftaste(KeyCode.E);yield return Warte(()=>AmTor(out bool n)&&!n&&Ruhig(),30);Soll(da,"Zurück: "+hilfeMeldung);
  yield return Mit("flutglocke");yield return Ansicht("glocke-toast");
  Prueftaste(TasteFuer(Bel.Buch));yield return Warte(Ruhig,20);Soll(!Array.Exists(netzGeschichte.schritte,s=>s.Offen)&&netzGeschichte.schritte.Length==8,"Alles geschafft, "+netzGeschichte.schritte.Length+" Schritte");yield return Ansicht("fenster-ende");Fenster("");
  Log("GESCHICHTE | Ende, Abweichungen "+fehl);WeltprobeEnde();Application.Quit(fehl==0?0:1);
 }
}}
