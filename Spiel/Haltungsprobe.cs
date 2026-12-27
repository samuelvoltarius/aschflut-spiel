using System.Collections;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Prüft Waffenwechsel (Ziehbewegung) und ruhige Griffhaltung von Stab, Bogen, Schwert und Schild.
 IEnumerator Haltungsprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    var z=held.zeichen;
    for(int von=0;von<4;von++){
       int nach=(von+1)%4;
       held.Pose(Fahrt.Stellungen[von],.2f,.016f);z.Tick(Fahrt.Stellungen[von],.2f,von,0,.016f);
       z.Tick(Fahrt.Stellungen[nach],.2f,nach,0,.016f);
       Check(z.form==nach,"Waffenwechsel nicht übernommen");
       Check(z.ziehen>.9f,"Waffe erscheint ohne Ziehbewegung");
       for(int i=0;i<20;i++)z.Tick(Fahrt.Stellungen[nach],.2f,nach,0,.016f);
       Check(z.ziehen<=0,"Ziehbewegung endet nicht");
       Check((z.griff-z.Handpunkt(nach==3?1:-1)).magnitude<.5f||nach!=3,"Schild sitzt nicht an der Hand");
       yield return null;
    }
    Log("Haltungsprobe OK");
 }
}
}
