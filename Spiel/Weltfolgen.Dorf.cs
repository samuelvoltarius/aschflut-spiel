using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Schmale Einhängepunkte für Dungeons, Raids und Geschichte. Jede Folge hat eine feste id und wirkt je Spielstand genau einmal,
// auch nach Wiederholung und Laden. Die Grundversorgung (Korn, Brot, Holz, Eisen, Werkzeug) hängt an keiner davon.
[Serializable] public sealed class KettenFachkraft {public string id,name,beruf,betrieb;public int seit,essenTag,hunger;}
public partial class Fahrt {
 public bool WeltfolgeErledigt(string id)=>Dorfkette!=null&&dkette.folgen.Contains(id);
 // Beute für das Dorf, etwa seltenes Erz, Bauplan oder Flutstein. false: schon gebucht oder das Dorf wirtschaftet noch nicht.
 public bool WeltfolgeWare(string id,string betrieb,string ware,int menge,string text){
  if(Dorfkette==null||!KetteSpeicherOk||string.IsNullOrEmpty(id)||dkette.folgen.Contains(id)||dkette.folgen.Count>=400||!KBuch.Fund(betrieb,ware,menge,text))return false;
  dkette.folgen.Add(id);if(!string.IsNullOrEmpty(text))KetteMelde(text);geaendert=true;return true;
 }
 // Ein zurückgeholter Verschollener arbeitet im Betrieb mit: acht Stunden mehr am Tag und die Hälfte mehr Tempo.
 // Er bekommt Lohn und kauft Brot, sonst Fisch oder Milch, wie alle. Hungert er drei Tage, hilft er nicht mehr, bis er wieder isst.
 public bool WeltfolgeFachkraft(string id,string name,string beruf,string betrieb){
  if(Dorfkette==null||!KetteSpeicherOk||string.IsNullOrEmpty(id)||string.IsNullOrEmpty(name)||dkette.folgen.Contains(id)||dkette.folgen.Count>=400||dkette.fachkraefte.Count>=24||!BerufIdBekannt(beruf)||KBuch.Akt(betrieb)==null||KetteFachkraft(betrieb)!=null)return false;
  string konto="kraft."+id;if(KBuch.Akt(konto)==null&&!KBuch.Akteur(konto,0,0,1,"personenkonto",konto))return false;
  dkette.folgen.Add(id);dkette.fachkraefte.Add(new KettenFachkraft{id=konto,name=name,beruf=beruf,betrieb=betrieb,seit=KBuch.Tag,essenTag=KBuch.Tag});
  if(betrieb==KettenRegel.Schmiedehof)BerufLernen(SchmiedPerson.Id,"schmied",2*BerufXpProStufe); // Der Meister lehrt den Schmied zwei Stufen.
  KetteMelde(name+" ist zurück und arbeitet jetzt hier: "+KetteOrtsname(betrieb)+".");geaendert=true;return true;
 }
 public KettenFachkraft KetteFachkraft(string betrieb){if(Dorfkette!=null)foreach(var x in dkette.fachkraefte)if(x.betrieb==betrieb)return x;return null;}
 float KetteHilfe(string betrieb){var x=KetteFachkraft(betrieb);return (x!=null&&x.hunger<3?1.5f:1)+KetteLehrhilfe(betrieb);}
 // Einmal je Tag, nach dem Zurücksetzen der Arbeitsstunden.
 void KetteFachkraefte(){
  var w=KBuch;foreach(var x in dkette.fachkraefte){
   if(w.Geld(x.betrieb)>=30)w.Uebertragen(x.betrieb,x.id,"",0,6);
   for(;x.essenTag<w.Tag;x.essenTag++){if(x.essenTag%2==0&&x.hunger==0)continue;bool satt=false;foreach(var essen in KetteSpeisen){string bei=KetteSpeiseBei(essen);if(w.Frei(x.id,essen)<1&&w.Frei(bei,essen)>0)w.Kaufen(x.id,bei,essen,1);if(w.Verbrauchen(x.id,essen,1)){satt=true;break;}}x.hunger=satt?0:Mathf.Min(99,x.hunger+1);}
   if(x.hunger<3)w.GastArbeit(x.betrieb,8);}
 }
}
}
