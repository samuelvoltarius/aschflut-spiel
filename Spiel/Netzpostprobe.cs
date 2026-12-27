using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Aschflut {
// --netzpostprobe --weltport P --postordner ORDNER: das Postfenster gegen den echten Weltdienst auf diesem Rechner.
// Server und Testfiguren stellt Werkzeug/netzpost-server.py; Zeichen gehen als leere Dateien im Ordner hin und her.
public partial class Ablauf {
 IEnumerator Netzpostprobe(){
  Bereit();ton.stumm=true;u.merken=true;bQA=1600;hQA=900;WeltprobeFokus=()=>true;string ordner=Arg("--postordner");int geprueft=0,fehler=0;
  void Soll(bool gut,string name){geprueft++;if(!gut)fehler++;Log((gut?"ok":"ABWEICHUNG")+" | "+name+" · Hinweis: "+hilfeMeldung);}
  bool da=false;IEnumerator Warte(Func<bool> f,float sek){float ende=Time.realtimeSinceStartup+sek;while(!(da=f())&&Time.realtimeSinceStartup<ende){Bildgang(.016f);yield return null;}Bildgang(.016f);if(Time.realtimeSinceStartup-ende+sek>3)Log("gewartet "+(Time.realtimeSinceStartup-ende+sek).ToString("F1")+" s von "+sek+", ausstehend "+(hilfeOffen?.art??netzAusstehend)+", Frage "+netzPostFrage);}
  IEnumerator Zeichen(string name){File.WriteAllText(Path.Combine(ordner,name),"");yield return Warte(()=>File.Exists(Path.Combine(ordner,name+".fertig")),15);Soll(da,"Server: "+name);}
  // Der Server bestätigt zuerst und schickt die Daten danach.
  bool Ruhig()=>netzAusstehend==""&&HilfeFrei&&!netzPostFrage&&netzPost!=null&&netzPostSeit>=netzPostGefragt;
  NetzSendung Mit(string betreff){if(netzPost!=null)foreach(var s in netzPost.sendungen)if(s!=null&&s.betreff==betreff)return s;return null;}
  IEnumerator Waehle(string betreff){var s=Mit(betreff);Soll(s!=null,"Sendung da: "+betreff);if(s==null)yield break;netzPostWahl=s.id;Bildgang(.016f);Bildgang(.016f);yield return Warte(Ruhig,20);}
  IEnumerator Druecke(string knopf){hilfeMeldung="";Bildgang(.016f);Soll(ProbeKlick(knopf),"Knopf "+knopf);yield return Warte(()=>Ruhig()&&hilfeMeldung!=""&&!hilfeWartet,20);}
  string ticket="";foreach(var z in File.ReadAllLines(Path.Combine(ordner,"karte.txt")))if(z.StartsWith("Amelie="))ticket=z.Substring(7);
  for(int v=0;v<4;v++){WeltprobeVerbinden(int.Parse(Arg("--weltport")),"Amelie","magie","w",ticket,0);yield return Warte(()=>weltprobeLeitung==null||weltprobeLeitung.Bereit&&weltprobeLeitung.Figuren.Length>0&&netzStand!=null,30);if(weltprobeLeitung!=null&&da)break;ZumTitel();Bildgang(.016f);}
  Soll(da&&weltprobeLeitung!=null,"In der gemeinsamen Welt");if(weltprobeLeitung==null){Log("Ergebnis: "+geprueft+" geprüft, "+fehler+" Abweichungen");Application.Quit(1);yield break;}
  int Gold()=>netzStand?.gold??-1;int Holz(){if(netzStand?.bestand!=null)foreach(var w in netzStand.bestand)if(w!=null&&w.ware=="holz")return w.menge;return 0;}
  NetzPostOeffnen();Bildgang(.016f);yield return Warte(Ruhig,10);
  Soll(da&&netzPost.sendungen.Length>=4&&netzPost.jetzt>0,"Postfach geladen: "+netzPost?.sendungen?.Length);foreach(var s in netzPost.sendungen){var q=NetzPostKarte(s,NetzPostJetzt);Log("KARTE "+s.id+" "+s.art+" | "+q.von+" | "+q.betreff+" | "+q.stand+" | "+q.anhang+" | "+q.text.Replace("\n"," / "));}
  // Unterwegs: sichtbar, aber ohne Inhalt, und das Ansehen fragt den Server nicht im Kreis.
  yield return Waehle("Holz vom Ufer");var u1=Mit("Holz vom Ufer");Soll(u1!=null&&u1.zustellung>netzPost.jetzt&&string.IsNullOrEmpty(u1.text)&&(u1.waren==null||u1.waren.Length==0),"Paket unterwegs verrät den Inhalt nicht");
  int nr=weltprobeLeitung.LetzteNummer;for(int i=0;i<60;i++){Bildgang(.016f);yield return null;}Soll(HilfeFrei&&!hilfeSchlecht,"Kein Lesebefehl für Unterwegs");yield return Beleg("post_unterwegs");
  // Auktionserlös: fern vom Markt abgelehnt, am Markt genau einmal
  yield return Waehle("Verkauft: Holz");var k=Mit("Verkauft: Holz");Soll(k!=null&&k.gelesen&&NetzPostKarte(k,NetzPostJetzt).von=="Auktionshaus","Absender Auktionshaus, gelesen");
  int gold=Gold();yield return Druecke("Abholen");Soll(da&&hilfeMeldung.Contains("Marktstand")&&Gold()==gold,"Fern vom Markt abgelehnt");yield return Zeichen("markt");
  yield return Druecke("Abholen");yield return Warte(()=>Gold()==gold+25,6);Soll(da&&Mit("Verkauft: Holz").abgeholt,"25 Münzen, "+gold+" → "+Gold());yield return Beleg("post_abgeholt");
  Soll(NetzPostBefehl("postHolen",k.id),"Zweites Abholen gesendet");yield return Warte(Ruhig,20);Soll(hilfeSchlecht&&Gold()==gold+25,"Zweites Abholen bringt nichts");
  // Die Uhr läuft eine Stunde weiter: das Paket ist da
  yield return Zeichen("stunde");netzPostFrage=true;yield return Warte(Ruhig,20);Log("Serverzeit "+netzPost.jetzt+" Zustellung "+Mit("Holz vom Ufer")?.zustellung);yield return Waehle("Holz vom Ufer");u1=Mit("Holz vom Ufer");var ka=NetzPostKarte(u1,NetzPostJetzt);Soll(u1.zustellung<=netzPost.jetzt&&ka.anhang=="4 × Holz, 7 Münzen"&&ka.stand=="liegt noch 30 Tage, dann zurück","Angekommen: "+ka.anhang+" · "+ka.stand);yield return Beleg("post_da");
  int holz=Holz();gold=Gold();yield return Druecke("Abholen");yield return Warte(()=>Holz()==holz+4&&Gold()==gold+7,6);Soll(da,"Holz "+holz+" → "+Holz()+", Münzen "+gold+" → "+Gold());
  // Ablehnen
  yield return Waehle("Falsch verschickt");yield return Druecke("Zurückschicken");Soll(da&&Mit("Falsch verschickt")==null&&hilfeMeldung.Contains("Zurückgeschickt"),"Paket geht zurück");
  // Schreiben mit Anhang
  ProbeKlick("Schreiben");netzPostText[0]="Cassian";netzPostText[1]="Für dich „Lina“";netzPostText[2]="Zeile eins\nZeile zwei \"\\ äöü";netzPostMengen[0]=2;netzPostGold="10";yield return Beleg("post_schreiben");
  holz=Holz();gold=Gold();yield return Druecke("Paket abschicken");yield return Warte(()=>Holz()==holz-2&&Gold()==gold-11,6);Soll(da&&netzPostText[1]=="","Verschickt: Holz "+holz+" → "+Holz()+", Münzen "+gold+" → "+Gold()+" mit Porto");
  netzPostText[0]="Niemandsson";netzPostText[1]="x";netzPostText[2]="y";yield return Druecke("Brief abschicken");Soll(hilfeMeldung.Contains("keine Figur")&&netzPostText[2]=="y","Unbekannter Name: abgelehnt, Text bleibt");
  yield return Zeichen("bilanz");string b=File.ReadAllText(Path.Combine(ordner,"bilanz.fertig"));Soll(b.StartsWith("ok"),"Server: "+b.Replace("\n"," / "));
  // Beute aus voller Tasche: Der Server legt sie zur Post, voll beladen bleibt sie liegen, mit Platz kommt sie samt Einzelstück an.
  yield return Zeichen("beute");NetzSende("stand","{\"typ\":\"stand\"}");yield return Warte(()=>netzStand.last>netzStand.kapazitaet-6,10);Fenster("");NetzPostOeffnen();yield return Warte(Ruhig,20);
  yield return Waehle("Deine Beute");var bt=Mit("Deine Beute");
  if(bt!=null){
   var bk=NetzPostKarte(bt,NetzPostJetzt);Soll(bt.art=="beute"&&bt.stuecke?.Length==1&&bk.anhang.Contains("3 × Holz")&&bk.anhang.Contains(NetzText(bt.stuecke[0].name))&&bk.kannHolen&&bk.stand.Contains("ins Lager"),"Beute liegt bei der Post: "+bk.anhang+" · "+bk.stand);
   Soll(netzStand.last>netzStand.kapazitaet-6&&u.Steht("Deine Tasche ist mit"),"Fenster zeigt die volle Tasche: "+netzStand.last+" von "+netzStand.kapazitaet);yield return Beleg("post_beute");
   holz=Holz();yield return Druecke("Abholen");Soll(hilfeMeldung.Contains("zu voll")&&!Mit("Deine Beute").abgeholt&&Holz()==holz,"Volle Tasche: abgelehnt, nichts verloren");yield return Beleg("post_beute_voll");
   yield return Zeichen("platz");NetzSende("stand","{\"typ\":\"stand\"}");yield return Warte(()=>Holz()<holz,10);holz=Holz();yield return Druecke("Abholen");yield return Warte(()=>Holz()==holz+3,10);
   Soll(da&&Mit("Deine Beute").abgeholt,"Beute abgeholt: Holz "+holz+" → "+Holz());yield return Beleg("post_beute_da");
   yield return Zeichen("beuteda");string bd=File.ReadAllText(Path.Combine(ordner,"beuteda.fertig"));Soll(bd.StartsWith("ok"),"Server: Einzelstück liegt in der Tasche: "+bd);
   // Neuer Server: Leeres löschen, Einzelstück und mehrere Waren in einem Paket, Verschicktes sehen
   Log("Server mit Ausgang: "+netzPost.neu);
   if(netzPost.neu){
    yield return Waehle("Deine Beute");yield return Druecke("Löschen");Soll(hilfeMeldung.Contains("Gelöscht")&&Mit("Deine Beute")==null,"Leere Sendung gelöscht");
    ProbeKlick("Schreiben");Bildgang(.016f);Soll(ProbeKlick("Einzelstücke"),"Reiter Einzelstücke");int id=bt.stuecke[0].id;yield return Warte(()=>Ruhig()&&schmiedeStand!=null,20);Soll(schmiedeStand!=null&&Array.Exists(schmiedeStand.stuecke,q=>q.id==id),"Einzelstück steht zur Wahl");
    int Habe(string w)=>NetzPostHabe(w);int stein=Habe("stein"),korn=Habe("korn"),weg=netzPost.ausgang.Length;gold=Gold();
    netzPostStueck.Add(id);netzPostMengen[1]=1;netzPostMengen[2]=2;netzPostText[0]="Cassian";netzPostText[1]="Drei Dinge";netzPostText[2]="";yield return Beleg("post_drei_dinge");
    yield return Druecke("Paket abschicken");yield return Warte(()=>Habe("stein")==stein-1&&Habe("korn")==korn-2&&Gold()==gold-netzPost.porto,10);Soll(da&&!hilfeSchlecht&&netzPost.ausgang.Length==weg+1&&Array.Exists(netzPost.ausgang,s=>s.an=="Cassian"&&s.betreff=="Drei Dinge"),"Paket mit Stein, Korn und Einzelstück unterwegs, Porto "+netzPost.porto);
    SchmiedeHolen();yield return Warte(()=>Ruhig()&&schmiedeStand!=null,20);Soll(schmiedeStand!=null&&!Array.Exists(schmiedeStand.stuecke,q=>q.id==id),"Einzelstück ist aus der Tasche");
    netzPostArt=2;yield return Beleg("post_verschickt");
   }
  }
  WeltprobeEnde();Log("Ergebnis: "+geprueft+" geprüft, "+fehler+" Abweichungen");Application.Quit(fehler>0?1:0);
 }
}
}
