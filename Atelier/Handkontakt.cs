using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Pflege {
 // A palm frame comes from the live metacarpals. Left and right have
 // different handedness. The quaternion is transported by the arm solver.
 public Vector3 Ballen(int s){
    string e=s==0?"_l":"_r";
    var a=r.stelle[hand[s]];var vor=(r.Lokal("middle_01"+e)-a).normalized;
    var quer=r.Lokal("index_01"+e)-r.Lokal("pinky_01"+e);
    var palm=Vector3.Cross(vor,quer).normalized*(s==0?-1:1);
    return a+Vector3.up*r.hoehe+vor*.058f+palm*.014f;
 }
 public void Flaeche(int s,Vector3 auf,Vector3 normal,Vector3 richtung,Vector3 pol,float anteil){
    if(anteil<=0)return;
    string e=s==0?"_l":"_r";
    int j=hand[s];
    var a=r.stelle[j];var vor=(r.Lokal("middle_01"+e)-a).normalized;
    var quer=r.Lokal("index_01"+e)-r.Lokal("pinky_01"+e);
    var palm=Vector3.Cross(vor,quer).normalized*(s==0?-1:1);
    var dir=Vector3.ProjectOnPlane(richtung,normal).normalized;
    if(dir.sqrMagnitude<.81f||palm.sqrMagnitude<.81f)return;
    var q=Quaternion.LookRotation(dir,-normal)*Quaternion.Inverse(Quaternion.LookRotation(vor,palm));
    var ziel=auf+normal*.014f-dir*.058f-Vector3.up*r.hoehe;
    var wrist=r.drehung[j];
    var neu=Quaternion.Slerp(wrist,q*wrist,anteil);
    var elle=Vector3.Lerp(r.stelle[ellenbogen[s]],pol,anteil);
    r.Kette(oben[s],ellenbogen[s],j,ziel,elle,anteil);
    r.DreheUm(j,neu*Quaternion.Inverse(r.drehung[j]));
 }
}
}
