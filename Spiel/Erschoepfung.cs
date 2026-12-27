using System;
using UnityEngine;
namespace Aschflut {
// Relative game values, not physiology. Zero depletion is the backwards-compatible rested state.
public static class Erschoepfung {
 [Serializable] public sealed class Zustand { public float kurz,lang,atem; }
 static float Norm(float n)=>float.IsNaN(n)||float.IsInfinity(n)?0:Mathf.Clamp01(n);
 // Activity: 0 rest, .7 walking, 1 brisk movement, 1.4 sprint.
 // Last/capacity, signed grade (height/horizontal distance), wetness 0..1, air temperature °C.
 public static void Schritt(Zustand z,float dt,float aktivitaet,float lastVerhaeltnis,float steigung,float naesse,float temperatur,bool unterWasser,bool gefahr,bool atemFuehren=true){
   if(z==null||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
   float akt=Mathf.Clamp(float.IsNaN(aktivitaet)?0:aktivitaet,0,1.5f);
   float last=Mathf.Clamp(float.IsNaN(lastVerhaeltnis)?0:lastVerhaeltnis,0,2.5f);
   float hang=Mathf.Clamp(float.IsNaN(steigung)?0:steigung,-1,1);
   float nass=Norm(naesse),temp=float.IsNaN(temperatur)?18:Mathf.Clamp(temperatur,-40,60);
   float klima=1+.22f*nass*Mathf.Clamp01((8-temp)/18)+.22f*Mathf.Clamp01((temp-27)/18);
   float arbeit=(1+.55f*Mathf.Max(0,last-.65f)+.6f*Mathf.Max(0,hang))*klima;
   float kurzRate=akt>.8f?(akt-.8f)*.045f*arbeit:-(.8f-akt)*.045f;
   float langRate=akt>.65f?(akt-.65f)*.0018f*arbeit:-(.65f-akt)*.0012f;
   z.kurz=Mathf.Clamp01(Norm(z.kurz)+kurzRate*dt);
   z.lang=Mathf.Clamp01(Norm(z.lang)+langRate*dt);
   if(atemFuehren)z.atem=Mathf.Clamp01(Norm(z.atem)+(unterWasser?.085f:-.19f)*dt);
 }
 // A danger reserve is a floor, not an instant halt or an extra drain.
 public static float Tempo(Zustand z,bool gefahr){
   if(z==null)return 1;
   return Mathf.Clamp(1-.18f*Norm(z.kurz)-.32f*Norm(z.lang)-.12f*Norm(z.atem),gefahr?.78f:.56f,1);
 }
 public static bool PauseEmpfohlen(Zustand z)=>z!=null&&(Norm(z.kurz)>=.75f||Norm(z.lang)>=.7f||Norm(z.atem)>=.8f);
}
}
