using UnityEngine;
namespace Aschflut {
// Rückkehr nach einer Niederlage (Z63, Vorgabe vom 22.12.2026): in der offenen Welt das nächste schon besuchte Gasthaus (das der Zuflucht oder die eigene Schankstube), im Verlies der Eingang des eigenen Durchlaufs.
// Fehlt das Gasthaus, ist es unbekannt, bedroht oder nicht erreichbar, gilt die Zuflucht. Es kostet nichts und nichts geht verloren.
public sealed partial class Kapitel {public bool gasthausBekannt;}
public partial class Fahrt {
 float gasthausTakt;
 void RueckkehrTick(float dt){
  if(!g.Bruch||probe||k.gasthausBekannt&&k.dorfgasthausBekannt||p.hp<=0||(gasthausTakt-=dt)>0)return;gasthausTakt=1;
  if(!k.dorfgasthausBekannt&&DorfdienstDa&&k.gefahr<=0&&Vector2.Distance(p.ort,HausTuer(Dorfdienste.Gasthaus))<4)DorfgasthausMerken(true);if(k.gasthausBekannt)return;
  var w=Wirt;if(w!=null&&Vector2.Distance(p.ort,w.Arbeitsort)<9){k.gasthausBekannt=true;geaendert=true;Sage("Dieses Gasthaus kennst du jetzt. Ruft dich die Glocke zurück, erwachst du hier.");}
 }
 // Das Haus muss noch stehen: Wer abreißt oder verliert, was einmal Gasthaus war, erwacht wieder in der Zuflucht.
 public bool GasthausSteht{get{if(!HerbergeMoeglich)return false;var o=Siedlungen.FuerGebiet(s,g.id);return o.bauten!=null&&o.bauten.Exists(b=>b!=null&&b.art==6&&b.id==Wirt.bau);}}
 // 0 Zuflucht oder Verlieseingang, 1 eigene Schankstube, 2 Gasthaus der Zuflucht; es zählt das nähere, in dem man wirklich liegen kann.
 int Erwachenswahl(out Vector2 ort){
  ort=g.altar.P;int wahl=0;float weit=float.MaxValue;
  if(k.gasthausBekannt&&GasthausSteht){var q=Gasthausplatz();if((q-g.altar.P).sqrMagnitude>.01f){wahl=1;ort=q;weit=(q-p.ort).sqrMagnitude;}}
  if(k.dorfgasthausBekannt&&DorfgasthausOffen){var q=Dorfgasthausplatz();if((q-g.altar.P).sqrMagnitude>.01f&&(q-p.ort).sqrMagnitude<weit){wahl=2;ort=q;}}
  return wahl;
 }
 public bool ErwachtImGasthaus=>Erwachenswahl(out _)>0;
 public Vector2 Erwachensort(){Erwachenswahl(out var ort);return ort;}
 public void Erwachen(){int wahl=Erwachenswahl(out var ort);Zurueck(ort);if(wahl>0&&ErwachenGruss(wahl==2) is string gruss)Sage(gruss);}
 // Wer liegend geladen wird, folgt der Glocke. Lag die Figur noch neben kämpfenden Gefährten, zählt die Niederlage erst jetzt.
 void ImLiegenGeladen(){
  if(!p.aufgegeben&&GruppeDa){s.tode++;HaltbarkeitNiederlage();}Erwachen();
 }
 public string ErwachenText=>probe?"Noch einmal":"Der Glocke folgen   ·   "+(g.Muehle?"Stollenmund":ErwachtImGasthaus?"Gasthaus":"Zuflucht");
}
}
