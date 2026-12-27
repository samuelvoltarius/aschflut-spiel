using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Räume der Versunkenen Mühle für die Sicht: 0 Stollenmund, 1 Vorposten, 2 Radkammer, 3 Unterer Gang und Mahlsaal.
// Sie grenzen in den Gängen aneinander. Ein entfernter Raum wird nur gezeichnet, wenn der Blick durch alle Gänge dazwischen reicht.
public static class Muehlensicht {
 public const int Raeume=4;const float Halb=2.8f;
 static readonly float[] tuer={13,-9,-30.5f};
 public static int Raum(float z)=>z>tuer[0]?0:z>tuer[1]?1:z>tuer[2]?2:3;
 // auge und z in Kartenkoordinaten.
 public static bool Sichtbar(Vector2 auge,int raum){
  int hier=Raum(auge.y);if(Abs(hier-raum)<2)return true;
  // Der Seitenstollen mündet schräg in den Vorposten; an seinem Ende bleibt die Radkammer sicherheitshalber stehen.
  if(hier==0&&auge.x<-10&&auge.y<18)return true;
  int s=raum>hier?1:-1,i=raum>hier?hier:hier-1;float lo=-Halb,hi=Halb,z=tuer[i];
  if(Abs(z-auge.y)<.6f)return true;
  for(int t=i+s;raum>hier?t<raum:t>=raum;t+=s){
   float f=(tuer[t]-auge.y)/(z-auge.y);lo=Max(-Halb,auge.x+(lo-auge.x)*f);hi=Min(Halb,auge.x+(hi-auge.x)*f);z=tuer[t];if(lo>hi)return false;
  }
  return true;
 }
}
public partial class Ablauf {
 readonly List<(Renderer[] netze,int raum)> muehlenraum=new List<(Renderer[],int)>();
 int muehlenVerdeckt;
 // Von oben sieht man in alle Räume, unter der Decke nur so weit wie die Gänge.
 void Muehlenraeume(){
  var o=cam.transform.position;var auge=new Vector2(o.x,-o.z);muehlenVerdeckt=0;
  foreach(var (netze,raum) in muehlenraum){bool da=!Schulter||Muehlensicht.Sichtbar(auge,raum);if(!da)muehlenVerdeckt++;foreach(var r in netze)if(r.enabled!=da)r.enabled=da;}
 }
}
}
