using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Skelett {
 // Lokaler Wasserstand und Tauchtiefe der Reisenden, vor dem Posen gesetzt.
 public float schwimmWasserstand,schwimmTauchtiefe;
 public System.Func<Vector2,float> schwimmBoden;
}
// Vertikale Stuetzung der Schwimmlage: Das tatsaechliche Beckengelenk wird
// nach der Drehung in die Schwimmlage auf die lokale Wasserlinie projiziert.
public static class Schwimmstuetze {
 static readonly string[] Seiten={"_l","_r"};
 public const float BeckenTiefeGlatt=.18f;
 public const float BeckenTiefeAtem=.14f;
 public const float BeckenTiefeMin=.14f;
 public const float BeckenTiefeMax=.20f;
 // Weicher Uebergang zwischen Land- und Schwimmlage.
 public static float Uebergang(float mischung){
   mischung=Clamp01(mischung);
   return mischung*mischung*(3f-2f*mischung);
 }
 // Beckentiefe unter der lokalen Wasserlinie: beim Atemzug etwas hoeher,
 // im ruhigen Gleiten etwas tiefer, stets innerhalb des geprueften Bandes.
 public static float BeckenTiefe(float atem){
   return Clamp(Lerp(BeckenTiefeGlatt,BeckenTiefeAtem,Clamp01(atem)),BeckenTiefeMin,BeckenTiefeMax);
 }
 public static float ZielHoehe(float wasserstand,float tauchtiefe,float atem){
   return wasserstand-BeckenTiefe(atem)-Max(0f,tauchtiefe);
 }
 // Relaxed legs remain below the pelvis, but bend at the real bottom if
 // hysteresis keeps swimming active in shallower water. The 12 cm ankle margin
 // is a conservative shoe approximation, not a baked sole measurement.
 public static void Fussfreiheit(Skelett rig,Transform ort,float mischung){
   if(rig==null||ort==null||rig.schwimmBoden==null||mischung<.5f)return;
   foreach(string seite in Seiten){
     if(!rig.mass.nr.TryGetValue("thigh"+seite,out int a)||!rig.mass.nr.TryGetValue("calf"+seite,out int b)||!rig.mass.nr.TryGetValue("foot"+seite,out int c))continue;
     Vector3 welt=ort.TransformPoint(rig.stelle[c]+Vector3.up*rig.hoehe);
     float grund=rig.schwimmBoden(new Vector2(welt.x,-welt.z))+.12f;
     if(welt.y>=grund||!float.IsFinite(grund))continue;
     // At shallow depth, a purely vertical ankle correction can fold the
     // knee almost shut. Keep a comfortable fraction of the real leg length
     // between hip and ankle by moving the ankle forward/outward as needed.
     float ausweichen=SmoothStep(0,1,Clamp01((grund-welt.y)/.12f));
     Vector3 huefte=ort.TransformPoint(rig.stelle[a]+Vector3.up*rig.hoehe);
     float bein=(rig.stelle[b]-rig.stelle[a]).magnitude+(rig.stelle[c]-rig.stelle[b]).magnitude;
     float mindest=bein*ort.lossyScale.x*.68f;
     Vector3 flach=Vector3.ProjectOnPlane(welt-huefte,Vector3.up);
     if(flach.sqrMagnitude<.000001f)flach=Vector3.ProjectOnPlane(ort.forward,Vector3.up);
     // Der neue Fussort kann auf einer anderen Gelaendehoehe liegen.
     // Zwei begrenzte Iterationen vermeiden einen weiteren Bodendurchtritt.
     for(int i=0;i<2;i++){
       float vertikal=grund-huefte.y;
       float radius=Sqrt(Max(0,mindest*mindest-vertikal*vertikal));
       if(flach.magnitude<radius)flach=flach.normalized*Lerp(flach.magnitude,radius,ausweichen);
       float neu=rig.schwimmBoden(new Vector2(huefte.x+flach.x,-huefte.z-flach.z))+.12f;
       if(float.IsFinite(neu))grund=neu;
     }
     welt=huefte+flach;welt.y=grund;
     Vector3 ziel=ort.InverseTransformPoint(welt)-Vector3.up*rig.hoehe;
     rig.Kette(a,b,c,ziel,rig.stelle[b],1f);
   }
 }
 // Die Haende paddeln nahe der Oberflaeche. Nur in ruhiger Oberflaechenlage;
 // die Zugbahn und den echten Armradius erhaelt der vorhandene IK-Loeser.
 public static void Paddelkontakt(Skelett rig,Transform ort,float mischung){
   if(rig==null||ort==null||mischung<=.001f)return;
   float ruhe=(1-SmoothStep(0,1,InverseLerp(.05f,.45f,rig.schwimmTempo))) *
              (1-SmoothStep(0,1,InverseLerp(.03f,.25f,rig.schwimmTauchtiefe)));
   if(ruhe<.001f)return;
   if(!rig.mass.nr.TryGetValue("upperarm_l",out int links)||!rig.mass.nr.TryGetValue("upperarm_r",out int rechts))return;
   Vector3 sl=ort.TransformPoint(rig.stelle[links]+Vector3.up*rig.hoehe);
   Vector3 sr=ort.TransformPoint(rig.stelle[rechts]+Vector3.up*rig.hoehe);
   Vector3 quer=Vector3.ProjectOnPlane(sr-sl,Vector3.up).normalized;
   if(quer.sqrMagnitude<.5f)return;
   Vector3 vor=Vector3.ProjectOnPlane(ort.rotation*(rig.drehung[rig.kopf]*Vector3.forward),Vector3.up).normalized;
   Vector3 mitte=(sl+sr)*.5f+vor*.08f;
   foreach(string seite in Seiten){
     if(!rig.mass.nr.TryGetValue("upperarm"+seite,out int a)||!rig.mass.nr.TryGetValue("lowerarm"+seite,out int b)||!rig.mass.nr.TryGetValue("hand"+seite,out int c))continue;
     float richtung=seite=="_l"?-1:1, gegen=seite=="_l"?0:PI;
     // Both hands sweep inward and outward together. Counter-motion in
     // height keeps the stroke soft without moving either hand to the face.
     float welle=Sin(rig.schwimmPhase), hoehe=Sin(rig.schwimmPhase+gegen);
     Vector3 welt=mitte+quer*richtung*(.44f+.08f*welle)+vor*(.04f-.04f*welle);
     welt.y=rig.schwimmWasserstand-.05f+.025f*hoehe;
     Vector3 ziel=ort.InverseTransformPoint(welt)-Vector3.up*rig.hoehe;
     float mix=ruhe*Uebergang(mischung);
     // Ellbogen an die Aussenseite und unter den Spiegel fuehren. Der Pol
     // bestimmt die Beugeseite, ohne Knochen zu verlaengern.
     Vector3 schulter=seite=="_l"?sl:sr;
     Vector3 ellbogen=(schulter+welt)*.5f-quer*richtung*.10f-vor*.04f;
     ellbogen.y=rig.schwimmWasserstand-.18f;
     Vector3 pol=ort.InverseTransformPoint(ellbogen)-Vector3.up*rig.hoehe;
     // Auch bei halber Eintauchtiefe bleibt die bisherige Beugeseite gewichtet.
     // Ein bloßes Mischen des Ziels setzt sonst schon im ersten Takt den vollen Pol.
     var oben=rig.drehung[a];var unten=rig.drehung[b];
     rig.Kette(a,b,c,ziel,pol,1);
     if(mix<1){
       var schulterQ=Quaternion.Slerp(oben,rig.drehung[a],mix);
       var armQ=Quaternion.Slerp(unten,rig.drehung[b],mix);
       rig.DreheUm(a,schulterQ*Quaternion.Inverse(rig.drehung[a]));
       rig.DreheUm(b,armQ*Quaternion.Inverse(rig.drehung[b]));
     }
     // Aus den echten Mittelhandpunkten die beidseitige Handflaeche lesen.
     // Die Flaeche zeigt beim Rudern leicht nach unten, nicht in den Himmel.
     if(rig.mass.nr.TryGetValue("middle_01"+seite,out int m)&&rig.mass.nr.TryGetValue("index_01"+seite,out int ix)&&rig.mass.nr.TryGetValue("pinky_01"+seite,out int kl)){
       Vector3 lang=rig.stelle[m]-rig.stelle[c], querHand=rig.stelle[ix]-rig.stelle[kl];
       Vector3 normal=Vector3.Cross(lang,querHand)*(seite=="_l"?-1:1);
       Vector3 zielNormal=Quaternion.Inverse(ort.rotation)*(quer*richtung*.80f-Vector3.up*.60f);
       if(normal.sqrMagnitude>1e-8f&&zielNormal.sqrMagnitude>1e-8f)
          rig.DreheUm(c,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(normal,zielNormal),mix));
     }
   }
 }
 // Setzt die Figur vertikal so, dass die Becken-Gelenkposition nach der
 // Drehung auf der Zielhoehe liegt. Horizontal bleibt alles unveraendert.
 public static float Ausrichten(Skelett rig,Transform ort,float wasserstand,float tauchtiefe,float atem,float mischung){
   if(rig==null||ort==null)return 0f;
   float w=Uebergang(mischung);
   if(w<=0f)return 0f;
   Vector3 becken=ort.TransformPoint(rig.stelle[rig.becken]+Vector3.up*rig.hoehe);
   float ziel=ZielHoehe(wasserstand,tauchtiefe,atem);
   // Beim senkrechten Wassertreten liegt der Schwerpunkt tiefer als beim
   // horizontalen Schwimmen. Die schon geglaettete Geschwindigkeit und
   // Tauchtiefe blenden den Auftrieb ohne Sprung zwischen beiden Lagen.
   float fahrt=SmoothStep(0,1,InverseLerp(.05f,.45f,rig.schwimmTempo));
   float tauch=SmoothStep(0,1,InverseLerp(.03f,.25f,tauchtiefe));
   ziel-=.335f*(1-Max(fahrt,tauch));
   float delta=(ziel-becken.y)*w;
   if(!float.IsFinite(delta))return 0f;
   Vector3 p=ort.position;p.y+=delta;ort.position=p;
   return delta;
 }
}
}
