using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Lahmes Tier im Stand (O150): vorn links nur auf der Hufspitze, Hals und Kopf tiefer. Mit tiere abgestimmt.
// Wirkt nur, wenn das Tier steht; bei Lahm=0 wird nichts davon gerechnet.
sealed partial class Wildgang {
 public float Lahm;
 float lahm;
 void LahmKopf(ref Ausholen pose,float dt,bool neu,float t){
    lahm=neu?Lahm:MoveTowards(lahm,Lahm,dt/1.1f);float a=LahmAnteil;
    pose.hals-=(15+1.5f*Sin(1.1f*t))*a;pose.kopf-=9*a;pose.hoehe-=.012f*a;
 }
 float LahmAnteil=>SmoothStep(0,1,lahm)*(1-bewegung);
 void LahmBein(float t){
    float a=LahmAnteil;if(a<.001f)return;
    foreach(var l in beine){
       if(!l.vorn||l.seite>=0)continue;if(a>.3f)SohlenStuetze[2]=false;
       // Alle paar Sekunden zieht es den Huf kurz ganz hoch, als träte es sich wieder auf den Stein.
       float zucken=Pow(Max(0,Sin(1.3f*t)),12);
       var spitze=p[l.fuss]+q[l.fuss]*(new Vector3(0,-basis[l.fuss].y,-.10f));
       spitze+=new Vector3(0,.012f+.10f*zucken,.07f+.04f*zucken)*a;
       q[l.fuss]=q[l.fuss]*Dreh(-(34+8*zucken)*a,0,0);p[l.fuss]=spitze+q[l.fuss]*new Vector3(0,basis[l.fuss].y,.10f);
       q[l.unten]=Dreh(-(17+9*zucken)*a,0,0)*q[l.unten];p[l.unten]=p[l.fuss]+q[l.unten]*(basis[l.unten]-basis[l.fuss]);
       var start=p[l.oben];var ziel=p[l.unten];var achse=ziel-start;float laenge=Max(.001f,achse.magnitude);achse/=laenge;
       var ruhe=basis[l.mitte]-basis[l.oben];var grund=(basis[l.unten]-basis[l.oben]).normalized;
       var pol=ruhe-grund*Vector3.Dot(ruhe,grund);var knick=(pol-achse*Vector3.Dot(pol,achse)).normalized;
       float reich=Clamp(laenge,Abs(l.a-l.b)+.022f,l.a+l.b-.006f);float x=(l.a*l.a-l.b*l.b+reich*reich)/(2*reich);
       var mitte=start+achse*(x+(laenge-reich)*.5f)+knick*Sqrt(Max(.0001f,l.a*l.a-x*x));
       p[l.mitte]=mitte;q[l.oben]=Ausrichten(ruhe,mitte-start);q[l.mitte]=Ausrichten(basis[l.unten]-basis[l.mitte],ziel-mitte);
    }
 }
}
}
