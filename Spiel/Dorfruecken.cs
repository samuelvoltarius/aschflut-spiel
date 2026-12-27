using UnityEngine;
namespace Aschflut {
// Wer unter einem Dach im Eingang steht, rückt auf, wenn jemand aus dem Regen nicht an ihm vorbeikommt.
// Ohne das pendelte der Bäcker minutenlang vor der Feldkraft, seit auch Wegmacher und Brückenbauer dort Schutz suchen.
public partial class Fahrt {
 bool DorfRueckeAuf(string wer,Vector2 von,Vector2 nach,Vector2 sperre){
  if(DorfHimmel==null||dorfSuchen!=0)return false;
  foreach(var a in Dorf.leute){
   if(a.id==wer||a.stufe!=2||a.zweck!=Dorfzweck.Schutz)continue;var o=DorfOrt(a.id);if(!o.HasValue||(o.Value-sperre).sqrMagnitude>.04f||!DorfTaktFrei(a.id+".ruecken",4))continue;
   var ort=o.Value;var weiter=(nach-von).normalized;
   for(int ring=1;ring<=3;ring++)for(int i=0;i<12;i++){
    var q=ort+Richtung(i*Mathf.PI/6)*ring*.8f;var ab=q-von;float vorn=Mathf.Clamp(Vector2.Dot(ab,weiter),0,(nach-von).magnitude);
    // Neben dem Weg des anderen, frei, erreichbar und trocken. Die Himmelsfrage kostet Strahlen und kommt zuletzt.
    if((ab-weiter*vorn).sqrMagnitude<.72f||!BotPunkt(q)||DorfBesetzt(q,.75f,a.id)||!BotDirekt(ort,q)||DorfHimmel(q)>=.35f)continue;
    if(DorfGehe(a,ort,q,Dorfzweck.Schutz,"","Rückt unter dem Dach auf"))return true;if(dorfRechnet)return false;
   }
  }
  return false;
 }
}
}
