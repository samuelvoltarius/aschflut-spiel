using UnityEngine;
using System.Collections;
namespace Aschflut {
public partial class Ablauf {
 // O82: kurzer Weg durch die Reise und beenden, für viele Starts hintereinander.
 // --endart titel: über das Hauptmenü beenden; reise: mitten in der Reise (Fenster schließen); kurz: gleich vom Titel.
 IEnumerator Endprobe(){
   string art=Arg("--endart","titel");Bereit();ZumTitel();Bildgang();yield return null;
   if(art!="kurz"){
     Prueftaste(KeyCode.DownArrow);Prueftaste(KeyCode.Return);Bildgang();Waehle(1);Eintritt(false);
     for(int i=0;i<40;i++){Bildgang(.03f);yield return null;}
     if(art=="titel"){ZumTitel();Bildgang();yield return null;}
   }
   Log("Endprobe OK "+art);Application.Quit(0);
 }
}
}
