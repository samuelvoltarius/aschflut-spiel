using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Reusable motion only. The caller owns time, feet, tool, gameplay and contacts.
public enum Berufsbewegung { Ruder, Netz, Axt, Bergbau, Wagen, Schmieden, Feldarbeit, Hof, Backen, Melken }
public struct Berufszyklus {
 public Vector3 werkzeugWeg; // metres in caller's work frame
 public Vector3 werkzeugWinkel; // degrees in caller's work frame; no accumulated turns
 public float rumpfVor, rumpfDreh, last; // degrees, degrees, 0..1
}
public static class Berufsgesten {
 // Continuous, periodic cycle. A zero phase always denotes the start of reach.
 // Work frame: +Z towards the work, +Y up, +X to worker's right.
 public static Berufszyklus Zyklus(Berufsbewegung art,float phase){
   float u=Repeat(phase,1f), a=2*PI*u;
   float zug=.5f-.5f*Cos(a), seite=Sin(a), last=zug*zug*(3-2*zug);
   switch(art){
    case Berufsbewegung.Melken: return new Berufszyklus{rumpfVor=27+4*zug,rumpfDreh=2*seite,last=last};
    case Berufsbewegung.Backen: return new Berufszyklus{werkzeugWeg=new Vector3(.025f*seite,.025f*seite,.24f*zug),werkzeugWinkel=new Vector3(4*seite,0,2*seite),rumpfVor=8+8*zug,last=last};
    case Berufsbewegung.Hof: return new Berufszyklus{werkzeugWeg=new Vector3(.06f*seite,.05f*zug,-.20f*zug),werkzeugWinkel=new Vector3(-12+22*zug,0,6*seite),rumpfVor=10+8*zug,rumpfDreh=4*seite,last=last};
    case Berufsbewegung.Ruder: return new Berufszyklus{werkzeugWeg=new Vector3(0,.05f*seite,-.28f*zug),werkzeugWinkel=new Vector3(14*seite,0,8*seite),rumpfVor=12-20*zug,last=last};
    case Berufsbewegung.Netz: return new Berufszyklus{werkzeugWeg=new Vector3(.10f*seite,.12f*zug,-.20f*zug),werkzeugWinkel=new Vector3(-15*zug,0,10*seite),rumpfVor=9-13*zug,rumpfDreh=6*seite,last=last};
    case Berufsbewegung.Axt: return new Berufszyklus{werkzeugWeg=new Vector3(.04f*seite,.25f*(1-zug),.16f*zug),werkzeugWinkel=new Vector3(-65+90*zug,12*seite,8*seite),rumpfVor=5+15*zug,rumpfDreh=8*seite,last=last};
    case Berufsbewegung.Bergbau: return new Berufszyklus{werkzeugWeg=new Vector3(.03f*seite,.15f*(1-zug),.20f*zug),werkzeugWinkel=new Vector3(-45+65*zug,8*seite,5*seite),rumpfVor=9+11*zug,rumpfDreh=6*seite,last=last};
    case Berufsbewegung.Wagen: return new Berufszyklus{werkzeugWeg=new Vector3(.012f*seite,.014f*seite,.015f*zug),werkzeugWinkel=Vector3.zero,rumpfVor=12+3*zug,rumpfDreh=2*seite,last=.55f+.2f*zug};
    case Berufsbewegung.Schmieden: return new Berufszyklus{werkzeugWeg=new Vector3(.015f*seite,.16f*(1-zug),.04f*zug),werkzeugWinkel=new Vector3(-45+65*zug,0,3*seite),rumpfVor=7+5*zug,last=last};
    default: return new Berufszyklus{werkzeugWeg=new Vector3(.04f*seite,.12f*(1-zug),-.19f*zug),werkzeugWinkel=new Vector3(-25+38*zug,8*seite,4*seite),rumpfVor=16+9*zug,rumpfDreh=5*seite,last=last};
   }
 }
 // Call immediately after the base animation, before rig.Anwenden(). Both
 // hand targets are actual world-space handle anchors supplied by the caller.
 // Returns maximum residual in metres; unreachable handles never stretch bones.
 // Weight must be eased by caller when starting, stopping or changing a tool.
 public static float Haltung(Skelett r,Vector3 links,Vector3 rechts,Berufszyklus z,float gewicht,bool linksAktiv=true,bool rechtsAktiv=true){
   if(r==null||r.pivot==null)return float.PositiveInfinity;
   float w=Clamp01(gewicht);if(w<=0)return 0;
   if(r.mass.nr.TryGetValue("spine_01",out int spine))
     r.DreheUm(spine,Quaternion.Euler(z.rumpfVor*w,z.rumpfDreh*w,0));
   return Max(linksAktiv?Arm(r,"_l",links,w):0,rechtsAktiv?Arm(r,"_r",rechts,w):0);
 }
 static float Arm(Skelett r,string seite,Vector3 welt,float w){
   if(!r.mass.nr.TryGetValue("upperarm"+seite,out int a)||!r.mass.nr.TryGetValue("lowerarm"+seite,out int b)||!r.mass.nr.TryGetValue("hand"+seite,out int c))return float.PositiveInfinity;
   Vector3 ziel=r.pivot.InverseTransformPoint(welt)-Vector3.up*r.hoehe;
   return r.Kette(a,b,c,ziel,r.stelle[b],w)*r.pivot.lossyScale.x;
 }
}
}
