using System;using UnityEngine;
namespace Aschflut {
// Visual attachment only; the saved bucket contents remain in WirtschaftsDorf.
public sealed class WeideEimerAnsicht:IDisposable {
 BerufsWerkzeug ding;public bool Sichtbar=>ding!=null&&ding.objekt.activeSelf;public Vector3 Griff=>ding==null?Vector3.zero:ding.RechtsWelt;
 public void Zeige(Skelett rig,bool tragen){if(!tragen||rig==null||!rig.mass.nr.TryGetValue("hand_l",out int hand)||!rig.gelenke[hand]){if(ding!=null)ding.objekt.SetActive(false);return;}if(ding==null)ding=new BerufsWerkzeug(BerufsWerkzeugArt.Wassereimer,null);ding.objekt.SetActive(true);Vector3 ziel=rig.gelenke[hand].TransformPoint(Hofstaat.Punkt);ding.Ort.SetPositionAndRotation(ziel-Vector3.up*.455f,Quaternion.identity);}
 public void Dispose(){ding?.Dispose();ding=null;}
}
}
