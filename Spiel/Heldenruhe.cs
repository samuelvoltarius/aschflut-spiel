using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Die Spielfigur außerhalb des Kampfs (O44): Waffe auf dem Rücken, entspannter Stand, Arme schwingen beim Gehen mit.
// Bisher stand und lief sie immer in der Kampfhaltung. Sobald Gefahr, Kunst, Arbeit, Sprung, Ritt oder Wasser
// dazukommt, gilt sofort wieder die alte Haltung. Regeln, Reichweiten und Trefferzeiten bleiben unberührt.
public partial class Ablauf {
 const float RuheNach=2.2f;      // Sekunden ohne Gefahr bis zum Wegstecken
 float gelassen=RuheNach,laufSanft;
 bool ruheAktiv;
 bool stabInHand;                // Flucht: der Stab bleibt in der Hand statt auf dem Rücken
 // Der Nachbar bemerkt, wer auf ihn zukommt, sieht ihn an und hört zu, sobald man bei ihm steht.
 void NachbarBlick(Vector2 ort){
  RegungFuehren(nachbarTracht?.Regung,null,ort,null,0,Time.deltaTime);
 }
 bool RuheFuehren(float dt,bool marke,bool arbeit){
  var f=fahrt;var p=f.p;if(marke)return false;
  bool darf=Leben.An&&falkBild==null; // gilt für alle drei Heldinnen
  if(!darf){held.rig.leben=null;return ruheAktiv=false;}
  if(held.rig.leben==null)held.rig.leben=new Leben{selbst=true};
  if(cam)Leben.Kamera=cam;
  bool frei=!arbeit&&f.k.gefahr<=0&&p.kunst<0&&p.schub<=0&&p.hp>0&&!f.Reitet&&!f.SturzSichtbar&&!Springt(f)&&f.Wasser.Mischung<.05f&&!(held.pflege?.Beschaeftigt??false);
  gelassen=frei?gelassen+Max(0,dt):0;
  // Kurze Unterbrechungen ohne Gefahr (Sprung, Arbeit) brauchen keine neue Wartezeit.
  if(!frei&&f.k.gefahr<=0&&p.kunst<0)gelassen=RuheNach-.35f;
  ruheAktiv=gelassen>=RuheNach;
  var l=held.rig.leben;bool leer=held.zeichen.verwahrt>.9f;bool stab=stabInHand&&held.stil==0;l.stab=stab&&ruheAktiv?held.zeichen.Stabachse:(Quaternion?)null;l.linksFrei=(leer||l.stab.HasValue)&&!l.greiftLinks;l.rechtsFrei=leer&&!l.greiftRechts;
  laufSanft=ruheAktiv?Lerp(laufSanft,p.tempo,1-Exp(-dt*(p.tempo>laufSanft?9:6.5f))):p.tempo;
  return ruheAktiv;
 }
}
}
