using UnityEngine;
namespace Aschflut {
// Punktmassenmodell: kg, N, m/s, s; Steigung = Höhenänderung / Horizontalweg
// in Fahrtrichtung. Haftung ist der dimensionslose Reibungskoeffizient.
public static class Traktion {
 public static Vector2 Schritt(Vector2 v,Vector2 ziel,float dt,float eigenmasse,float last,float haftung,float steigung,float kraft,float bremse,Vector2 richtung=default){
   if(dt<=0)return v;
   float masse=Mathf.Max(1,eigenmasse+Mathf.Max(0,last));
   float hang=Mathf.Clamp(steigung,-2f,2f);
   float norm=1f/Mathf.Sqrt(1+hang*hang);
   float grip=Mathf.Max(0,haftung)*masse*9.81f*norm;
   Vector2 achse=ziel.sqrMagnitude>.0001f?ziel.normalized:v.sqrMagnitude>.0001f?v.normalized:richtung.sqrMagnitude>.0001f?richtung.normalized:Vector2.zero;
   Vector2 grav=-achse*(9.81f*hang*norm);
   Vector2 soll=(ziel-v)/dt-grav;
   bool bremsen=ziel.sqrMagnitude<v.sqrMagnitude||Vector2.Dot(ziel,v)<0;
   float limit=Mathf.Min(grip,Mathf.Max(0,bremsen?bremse:kraft))/masse;
   Vector2 neu=v+(Vector2.ClampMagnitude(soll,limit)+grav)*dt;
   // Standbremse hält nur, wenn Reibung und Bremse die Hanglast tragen.
   if(ziel.sqrMagnitude<.0001f&&v.sqrMagnitude<.01f&&masse*grav.magnitude<=Mathf.Min(grip,Mathf.Max(0,bremse)))return Vector2.zero;
   if(ziel.sqrMagnitude<.0001f&&Vector2.Dot(v,neu)<0&&masse*grav.magnitude<=Mathf.Min(grip,Mathf.Max(0,bremse)))return Vector2.zero;
   return neu;
 }
}
}
