using UnityEngine;
namespace Aschflut {
// Stellt das Dorfgerät aus tools/haeuser/dorfgeraet.py an die Stelle alter Formen. Nur Bild: Orte, Auslöser,
// Ring und Auftrag bleiben. Fehlt ein Modell, bleibt überall die bisherige Darstellung.
public static class Dorfgeraet {
 // Maße aus Modelle/dorfgeraet/teile.json; bei Änderungen am Modell hier nachziehen.
 public const float FassDeckel=.746f,FassAbstand=.08f,KistenHoehe=.456f,KistenDeckel=.439f; // Höhe bis Oberkante der Deckelleisten, Deckel dazwischen
 // Knoten der alten Jägertasche in Welt2.json: Leder, Messing, Kupfer und das leuchtende Zeichen darüber.
 const int Taschenknoten=2546;
 // Zeichnet ein Ding statt des Netzes an o. Das alte Netz bleibt für Maße und Wasserlinie erhalten.
 public static bool Statt(GameObject o,string id,float hoehe,float winkel){
  var d=Dinge.Setze(id,o.transform,o.layer);if(!d)return false;
  d.transform.localPosition=Vector3.up*hoehe;d.transform.localRotation=Quaternion.Euler(0,winkel,0);
  var r=o.GetComponent<Renderer>();if(r)r.forceRenderingOff=true;
  return true;
 }
 public static void Baue(Gestalt welt,Gebiet g){
  if(welt==null||g==null||welt.daten.name!="Welt2"||g.shrines==null||g.shrines.Length<6||!Dinge.Da("jaegertasche")||!Dinge.Da("hackklotz"))return;
  if(welt.knoten.Length<=Taschenknoten||welt.knoten[Taschenknoten].name!="Jägertasche"){Ablauf.Log("Dorfgerät: alte Jägertasche nicht gefunden, sie bleibt");return;}
  foreach(var r in welt.knoten[Taschenknoten].GetComponentsInChildren<MeshRenderer>(true))r.forceRenderingOff=true;
  // Die Tasche hängt am alten Knoten und verschwindet mit ihm beim Nehmen (Raum.Sicht, Art 8). Klotz und Pfosten bleiben.
  var p=g.Szene(g.shrines[5].P);var lage=Quaternion.identity;
  // Schauseite ist −z; sie blickt zur Hofmitte vor der Schmiede.
  var hin=g.Szene(g.shrines[0].P)-p;hin.y=0;
  if(hin.sqrMagnitude>.01f)lage=Quaternion.LookRotation(-hin.normalized);
  Dinge.Setze("hackklotz",welt.wurzel,0).transform.SetPositionAndRotation(p,lage);
  Dinge.Setze("jaegertasche",welt.knoten[Taschenknoten],0).transform.SetPositionAndRotation(p,lage);
  Ablauf.Log("Dorfgerät: Jägertasche steht bei "+p);
 }
}
}
