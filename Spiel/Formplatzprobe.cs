using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// --formplatzprobe: Verteilung der Plätze für geformte Figuren, ohne Bild. 24 Leute laufen, Spieler kommen und gehen.
public partial class Ablauf {
 void Formplatzprobe(){
  var v=new Formplaetze();var hat=new HashSet<string>();int doppelt=0,jeBild=0,meist=0;float zeit=0;
  var ort=new Dictionary<string,float>();
  void Bild(int fremd){v.Beginn();jeBild=0;foreach(var p in ort){string id=p.Key;v.Melde(id,p.Value,()=>{if(!hat.Add(id))doppelt++;jeBild++;},()=>{if(!hat.Remove(id))doppelt++;});}zeit+=1/30f;v.Schluss(zeit,fremd);
   meist=Mathf.Max(meist,v.Belegt);Check(hat.Count==v.Belegt,"Zählung "+hat.Count+"/"+v.Belegt);Check(v.Belegt+fremd<=Formplaetze.Alle||v.Belegt==0,"Über der Grenze");Check(jeBild<=1,"Mehr als eine neue Gestalt je Bild");foreach(var id in hat)Check(ort.ContainsKey(id)&&ort[id]<=Formplaetze.Fern,"Ferne Person hält Platz "+id);}
  for(int i=0;i<24;i++)ort["p"+i.ToString("00")]=1+i;
  for(int i=0;i<60;i++)Bild(1);
  Check(v.Belegt==13,"13 Plätze neben der eigenen Figur, sind "+v.Belegt);for(int i=0;i<13;i++)Check(v.Hat("p"+i.ToString("00")),"Nahe Person "+i+" ohne Platz");
  // Stehen alle still, wechselt nichts; auch nicht, wenn zwei knapp gleich weit weg sind.
  int w=v.Wechsel;for(int i=0;i<200;i++){ort["p12"]=13+(i%2)*.8f;ort["p13"]=13+((i+1)%2)*.8f;Bild(1);}Check(v.Wechsel==w,"Flackern: "+(v.Wechsel-w)+" Wechsel");
  // Eine ferne Person kommt nah und verdrängt die fernste.
  ort["p23"]=2;for(int i=0;i<60;i++)Bild(1);Check(v.Hat("p23")&&v.Belegt==13,"Nahe Person verdrängt die fernste");
  // Netzspieler kommen: sofort Platz, und die nächsten Dorfleute bleiben.
  Bild(10);Check(v.Belegt==4,"Vier Plätze bei zehn Spielern, sind "+v.Belegt);Check(v.Hat("p00")&&v.Hat("p23"),"Die Nächsten bleiben");
  Bild(16);Check(v.Belegt==0,"Kein Platz bei 16 Spielern");Bild(20);
  for(int i=0;i<60;i++)Bild(1);Check(v.Belegt==13,"Plätze kommen zurück");
  // Nicht mehr gemeldet oder zu weit weg: Platz frei.
  ort.Remove("p00");ort["p01"]=40;Bild(1);Check(!v.Hat("p00")&&!v.Hat("p01"),"Verschwundene geben frei");
  // Langer Lauf mit bewegten Leuten.
  var r=new System.Random(52);int vor=v.Wechsel;for(int i=0;i<9000;i++){for(int j=2;j<24;j++){string id="p"+j.ToString("00");ort[id]=Mathf.Clamp(ort[id]+((float)r.NextDouble()-.5f)*.12f,.5f,45);}Bild(i/900%2==0?1:6);}
  int lauf=v.Wechsel-vor;Check(lauf<900,"Zu viele Wechsel: "+lauf);
  v.Leeren();Check(hat.Count==0&&v.Belegt==0&&doppelt==0,"Nach dem Leeren alles frei, doppelt "+doppelt);
  Log($"Formplatz | höchstens {meist} Dorfleute, {lauf} Wechsel in 300 s mit wechselnder Spielerzahl, doppelte Vergaben {doppelt}");Log("Formplatzprobe OK");Application.Quit(0);
 }
}
}
