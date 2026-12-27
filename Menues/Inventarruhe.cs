using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Im Inventar steht nur die eigene Figur im Bild. Bewohner, Gefährten und Mitspieler in der Nähe wechseln solange auf die Ebene 28,
// die Inventarlicht ausblendet, und danach zurück. Läuft je Bild, weil Figuren auch bei offenem Inventar dazukommen.
public sealed partial class Fahrt {
 internal IEnumerable<GameObject> NetzKoerper(){foreach(var e in netzBilder.Values)if(e.root)yield return e.root;}
}
public partial class Ablauf {
 const int StilleEbene=28;
 readonly Dictionary<GameObject,int> stilleEbenen=new Dictionary<GameObject,int>();
 readonly List<Renderer> stilleSuche=new List<Renderer>();
 void InventarStille(){
  if(fahrt==null)return;
  foreach(var k in fahrt.NetzKoerper()){
   k.GetComponentsInChildren(true,stilleSuche);
   foreach(var r in stilleSuche){var o=r.gameObject;if(o.layer==StilleEbene||o.layer==27)continue;stilleEbenen[o]=o.layer;o.layer=StilleEbene;}
  }
  stilleSuche.Clear();
 }
 void InventarStilleEnde(){foreach(var x in stilleEbenen)if(x.Key&&x.Key.layer==StilleEbene)x.Key.layer=x.Value;stilleEbenen.Clear();}
}
}
