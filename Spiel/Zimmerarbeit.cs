using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 // Z83: Die Baustelle führt ihre eigene, gespeicherte Arbeitszeit. Für die Darstellung wird daraus ein Vorgang
 // mit Werkzeug; gebucht und geprüft wird weiter nur in SiedlungsBauTick.
 Berufsvorgang bauBild;
 public Berufsvorgang BildAktion(string akteur){
  var b=AktuelleBaustelle;if(b==null||b.status!=2||b.arbeiter!=akteur||b.dauer<=0||!string.IsNullOrEmpty(b.grund))return AktuelleBerufsaktion;
  if(bauBild==null)bauBild=new Berufsvorgang{rolle="zimmerer",aktion="bauen",werkzeug="beil",phase=1};
  bauBild.id=-1-b.id;bauBild.akteur=akteur;bauBild.x=b.x;bauBild.z=b.z;bauBild.dauer=b.dauer;bauBild.fortschritt=Mathf.Min(b.arbeit,b.dauer);return bauBild;
 }
}
}
