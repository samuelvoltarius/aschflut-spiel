using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// D43: Anbindung der Weideanzeige an die Reiseszene. Die Weidewirtschaft bleibt
// alleinige Quelle fuer Bestand, Takt, Wuchs und Wetter; hier wird nur gelesen
// und mit dem echten Szenen-dt sowie der globalen Zeit dargestellt.
public partial class Ablauf {
 Weideanzeige weiden;

 void WeidenBild(float dt){
  var f=fahrt;
  if(f==null||f.g==null||!f.g.Bruch){WeidenSchliessen();return;}
  var w=f.WirtschaftWeide;
  if(w==null||string.IsNullOrEmpty(w.Name)){
   if(weiden!=null){
    Vector2 beob=cam!=null?new Vector2(cam.transform.position.x,-cam.transform.position.z):(f.p!=null?f.p.ort:Vector2.zero);
    weiden.Tick(0f,f.k!=null?f.k.Bild:0f,beob,0f,float.NaN);
   }
   return;
  }
  if(weiden==null)weiden=new Weideanzeige(f,bau!=null?bau.ort:null);
  Vector2 beobachtung=cam!=null?new Vector2(cam.transform.position.x,-cam.transform.position.z):(f.p!=null?f.p.ort:new Vector2(w.X,w.Z));
  float nass=Clamp01(bodenRegen+(bodenfeld!=null?bodenfeld.Wasser:0f));
  float temperatur=draussen!=null?draussen.temperatur:float.NaN;
  weiden.Tick(dt,f.k!=null?f.k.Bild:0f,beobachtung,nass,temperatur);
 }

 bool WeideEuterZiele(Berufsvorgang v,out Vector3 links,out Vector3 rechts){links=rechts=default;return v!=null&&v.aktion=="melken"&&v.zielTier>0&&weiden!=null&&weiden.IstSichtbar(v.zielTier)&&weiden.Darstellung!=null&&weiden.Darstellung.EuterPunkte(v.zielTier,out links,out rechts);}

 WeideEimerAnsicht spielEimer,npcEimer;
 void WeideEimerBilder(){var f=fahrt;bool bereit=f!=null&&f.g!=null&&f.g.Bruch&&!f.probe&&f.Wirtschaft!=null;if(bereit&&f.WeideEimer("spieler")>0&&held?.rig!=null){if(spielEimer==null)spielEimer=new WeideEimerAnsicht();spielEimer.Zeige(held.rig,true);}else spielEimer?.Zeige(null,false);if(bereit&&f.WeideEimer("dorf.feldkraft")>0&&feldkraft!=null&&feldkraft.ort.gameObject.activeInHierarchy&&feldkraft.kopf?.hof?.r!=null){if(npcEimer==null)npcEimer=new WeideEimerAnsicht();npcEimer.Zeige(feldkraft.kopf.hof.r,true);}else npcEimer?.Zeige(null,false);}
 void WeideEimerSchliessen(){spielEimer?.Dispose();spielEimer=null;npcEimer?.Dispose();npcEimer=null;}

 void WeidenSchliessen(){
  if(weiden!=null){weiden.Dispose();weiden=null;}
 }
}
}
