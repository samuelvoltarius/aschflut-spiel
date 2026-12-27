using UnityEngine;
namespace Aschflut {
// Nur zum Ablesen (O173): eigene Bedrohung im Verhältnis zu dem, den der Gegner gerade angreift. 1 heißt gleichauf; er dreht erst bei WechselNah oder WechselFern um. Die Wahl selbst steht in Zielwahl.cs.
public partial class Fahrt {
 const float ZwangVorlauf=2;
 public float ZielNaehe(Wache m){
  if(!GruppeDa||m.hp<=0||m.alarm<=0||m.hass==null||m.opfer==0||!Lebt(0)||!Lebt(m.opfer))return 0;
  float ich=m.hass[0],sein=m.hass[m.opfer];if(ich<=0||sein<=0)return 0;
  return ich/sein;
 }
 // Ein Ruf hält den Gegner noch länger fest: Es kann knapp sein, aber nicht gleich so weit.
 public static bool RufHaelt(Wache m)=>m.zwangzeit>ZwangVorlauf;
}
}
