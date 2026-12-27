using UnityEngine;
namespace Aschflut {
// Wenn der Wagen quer am Hang steht, versetzen sich beide Griffe gemeinsam.
// Der Ziehende folgt ihrer Mitte nur so weit, wie der Weg für seinen Körper frei ist.
internal static class Karrenfuss {
 internal static Vector2 Standort(Gebiet g,bool offen,Vector2 mitte,Vector2 vor,Vector2 griff){
   var seite=new Vector2(vor.y,-vor.x);
   float quer=Mathf.Clamp(Vector2.Dot(griff-mitte,seite)*.76f,-.38f,.38f);
   float dicht=Mathf.Clamp01((Mathf.Abs(quer)-.03f)*3.1f)*.08f;
   var d=seite*quer-vor*dicht;
   if(d.sqrMagnitude<.000001f)return mitte;
   int n=Mathf.CeilToInt(d.magnitude/.04f);
   var p=mitte;
   for(int i=1;i<=n;i++){
     var q=mitte+d*(i/(float)n);
     if(!g.Frei(q,.34f,offen)||Mathf.Abs(g.Hoehe(q)-g.Hoehe(p))>.08f)break;
     p=q;
   }
   return p;
 }
 // Gemeinsamer Punkt von Holzlänge und tatsächlicher Armreichweite.
 // Die freie Drehung ist um den Ansatz am Wagen möglich. Die Seite mit dem
 // kleinsten Winkel zum Sollgriff soll erhalten bleiben.
 internal static Vector3 Schwenke(Vector3 basis,Vector3 ziel,Vector3 handraum,float reichweite){
   var d=ziel-basis;
   if((ziel-handraum).sqrMagnitude<=reichweite*reichweite)return ziel;
   var achse=handraum-basis;float ab=achse.magnitude;
   float lang=d.magnitude;
   if(ab<.00001f||ab>=lang+reichweite||lang>=ab+reichweite){
     // Bei einer Störung außerhalb des begehbaren Streifens darf der
     // Arm niemals gestreckt werden. Bisherige Reichweitengrenze bewahren.
     return handraum+Vector3.ClampMagnitude(ziel-handraum,reichweite);
   }
   achse/=ab;
   float vor=(ab*ab+lang*lang-reichweite*reichweite)/(2*ab);
   float quer=Mathf.Sqrt(Mathf.Max(0,lang*lang-vor*vor));
   var seite=d-achse*Vector3.Dot(d,achse);
   if(seite.sqrMagnitude<.0000001f)seite=Vector3.Cross(achse,Mathf.Abs(achse.y)<.9f?Vector3.up:Vector3.right);
   return basis+achse*vor+seite.normalized*quer;
 }
}
}
