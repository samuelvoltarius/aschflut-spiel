using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace Aschflut {
// Derselbe gelöste Griff wie im Kampf, für Werkzeug, Holme und Kurbeln der Handwerker: Handfläche am Stiel, Finger darum, Daumen von der anderen Seite.
public sealed partial class Hammerkampf {
 static readonly ConditionalWeakTable<Skelett,Hammerkampf> greifer=new ConditionalWeakTable<Skelett,Hammerkampf>();
 public const float GriffNah=30; // weiter weg genügt der einfache Griff
 public static bool GriffLohnt(Skelett s)=>Leben.Kamera&&(s.pivot.position-Leben.Kamera.transform.position).sqrMagnitude<GriffNah*GriffNah;
 // Wie viele Meter fehlen dieser Hand bis zum Ort? 0 = erreichbar (die Schulter gibt noch etwas nach).
 public static float Fernhand(Skelett s,int hand,V ort){
  var g=greifer.GetValue(s,_=>new Hammerkampf());g.Binde(s);var a=g.arm[hand];var p=s.pivot.InverseTransformPoint(ort)-V.up*s.hoehe;
  return Max(0,(p-s.stelle[a[1]]).magnitude-((s.stelle[a[2]]-s.stelle[a[1]]).magnitude+(s.stelle[a[3]]-s.stelle[a[2]]).magnitude)*.98f-.06f)*s.pivot.lossyScale.x;
 }
 // Liegt der Griff (Mitte zwischen beiden Händen, Weltkoordinaten) außer Reichweite, lehnt sich der Rumpf hin. Vor Fasse aufrufen.
 public static void Hinlehnen(Skelett s,V ort,float gewicht){
  if(gewicht<.003f)return;var g=greifer.GetValue(s,_=>new Hammerkampf());g.Binde(s);var p=s.pivot.InverseTransformPoint(ort)-V.up*s.hoehe;var o=(s.stelle[g.arm[0][1]]+s.stelle[g.arm[1][1]])*.5f;
  int a=g.arm[1][1],b=g.arm[1][2],h=g.arm[1][3];float weit=(s.stelle[b]-s.stelle[a]).magnitude+(s.stelle[h]-s.stelle[b]).magnitude,halb=(s.stelle[a]-o).magnitude,reicht=Sqrt(Max(.01f,weit*weit-halb*halb))*.98f+.05f,fehlt=(p-o).magnitude-reicht;if(fehlt<=0)return;
  var hebel=o-s.stelle[g.s1];float grad=Min(26,fehlt/Max(.2f,hebel.magnitude)*Rad2Deg*1.5f)*gewicht;var achse=V.Cross(hebel,p-o);if(achse.sqrMagnitude<1e-6f)return;s.DreheUm(g.s1,Q.AngleAxis(grad*.6f,achse));s.DreheUm(g.s2,Q.AngleAxis(grad*.6f,achse));
 }
 // hand 0 links, 1 rechts; ort und achse in Weltkoordinaten, achse zeigt zur Daumenseite. Gibt zurück, wie weit die Hand den Griff verfehlt (m).
 public static float Fasse(Skelett s,int hand,V ort,V achse,float gewicht){
  if(gewicht<.003f)return 0;var g=greifer.GetValue(s,_=>new Hammerkampf());g.Binde(s);
  float bein=(s.stelle[g.bein[1][1]]-s.stelle[g.bein[1][0]]).magnitude+(s.stelle[g.bein[1][2]]-s.stelle[g.bein[1][1]]).magnitude;g.mass=bein/Beinlaenge;g.Fehlt=0;
  Array.Copy(s.stelle,g.altP,g.altP.Length);Array.Copy(s.drehung,g.altQ,g.altQ.Length);
  var p=s.pivot.InverseTransformPoint(ort)-V.up*s.hoehe;var a=s.pivot.InverseTransformDirection(achse).normalized;var arm=g.arm[hand];
  // Der Ellbogen bleibt neben dem Körper; über der Schulter zeigt er nach vorn außen. Die Schulter kommt der Hand entgegen.
  var quer=(s.stelle[g.arm[1][1]]-s.stelle[g.arm[0][1]]).normalized;var vorn=V.Cross(quer,V.up).normalized;float z=hand==1?1:-1,ueber=SmoothStep(0,1,(p.y-s.stelle[arm[1]].y+.05f)/.3f);
  var hin=p-s.stelle[arm[0]];var ist=s.stelle[arm[1]]-s.stelle[arm[0]];s.DreheUm(arm[0],Q.AngleAxis(Min(16,.28f*V.Angle(ist,hin)),V.Cross(ist,hin)));
  g.Hand(hand,p,a,V.Lerp(quer*(z*.38f)-V.up*.32f-vorn*.10f,quer*(z*.36f)-V.up*.05f+vorn*.28f,ueber));
  if(gewicht<1)for(int i=0;i<g.altP.Length;i++){s.stelle[i]=V.LerpUnclamped(g.altP[i],s.stelle[i],gewicht);s.drehung[i]=Q.SlerpUnclamped(g.altQ[i],s.drehung[i],gewicht);}
  return g.Fehlt*s.pivot.lossyScale.x;
 }
}
}
