using System.Collections;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // O11: Anlässe, Reichweite und Pausen der Rufe, ohne Ton. Mit vorhandenen Aufnahmen zählt sie auch die fehlenden Dateien.
 IEnumerator Rufprobe(){
  int fehler=0;void Soll(bool ok,string t){if(ok)Log("RUF | ok | "+t);else{fehler++;Log("ABWEICHUNG | RUF | "+t);}}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.DorfWetter=()=>new Vector4(0,16,0,1);f.Tick(.02f);f.DorfProbeUhr(9);f.Tick(.05f);
  string id=Fahrt.MuellerPerson;f.p.ort=f.DorfProbePlatz(id);f.DorfRufe.Clear();
  f.DorfAnsprechen();Soll(f.DorfRufe.Exists(r=>r.stimme=="mueller"&&r.rang==1),"Ansprechen löst eine Begrüßung aus");
  f.DorfRufe.Clear();f.DorfRufen(id,"gefahr");f.DorfRufen(id,"gefahr");Soll(f.DorfRufe.Count==1,"Derselbe Ruf wiederholt sich nicht sofort");
  f.DorfRufe.Clear();f.k.zeit+=8;f.DorfRufen(id,"gefahr");Soll(f.DorfRufe.Count==1,"Nach der Pause ist er wieder möglich");
  f.DorfRufe.Clear();var hier=f.p.ort;f.p.ort=f.DorfOrt(id).Value+new Vector2(40,0);f.k.zeit+=8;f.DorfRufen(id,"gefahr");Soll(f.DorfRufe.Count==0,"Außer Reichweite bleibt es still");f.p.ort=hier;
  var x=f.DorfBindungVon(id,"spieler",true);x.gespraeche=3;x.wert=-30;Soll(f.DorfGruss(id)=="kuehl","Wer dich nicht mag, grüßt kühl");
  x.wert=0;f.DorfProbeUhr(8);bool gut=true;for(int i=0;i<40;i++){var g=f.DorfGruss(id);gut&=g=="morgen"||g=="beruf";}Soll(gut,"Morgens grüßt man mit Morgen oder Beruf");
  f.DorfProbeUhr(20);gut=true;for(int i=0;i<40;i++)gut&=f.DorfGruss(id)=="abend";Soll(gut,"Abends mit Abend");
  f.DorfWetter=()=>new Vector4(.8f,12,0,4);int nass=0;for(int i=0;i<60;i++)if(f.DorfGruss(id)=="regen")nass++;Soll(nass>20,"Bei Regen kommt das Wetter vor ("+nass+" von 60)");
  Soll(Dorfstimmen.Pegel(3,16)==1&&Dorfstimmen.Pegel(10,16)<.8f&&Dorfstimmen.Pegel(16,16)==0,"Leiser mit der Entfernung");
  int da=0;foreach(var s in new[]{"mueller","baecker","feldkraft","schmiedin","wirt","lagermeister","vesper","bote","haendler","nachbar","holzfaeller","koehler","hauer","schmelzer","baeuerin","fischer"})if(Resources.Load<AudioClip>("Audio/Dorf/"+s+"-tag-0"))da++;
  Log("RUF | Stimmen mit Aufnahmen: "+da+" von 16");Log(fehler==0?"RUFPROBE OK":"RUFPROBE FEHLER "+fehler);yield return null;Application.Quit(fehler==0?0:1);
 }
}
}
