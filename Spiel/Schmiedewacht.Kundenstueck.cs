using UnityEngine;
namespace Aschflut {
// Bessert die Schmiedin Sachen des Spielers aus (O141), hält sie statt des Flacheisens deren Teil in der Zange: eine Klinge oder ein Rüstblech.
// Bewegung, Glut, Hammer, Funken und Töne bleiben dieselben. Gleiche Länge wie das Flacheisen und nirgends breiter, die geprüfte Ambossbahn gilt also weiter.
public sealed partial class Schmiedewacht {
 readonly Mesh[] kundenNetz=new Mesh[3];int werkArt;
 public int WerkArt=>werkArt; // 0 eigene Ware, 1 Klinge, 2 Blech
 public Vector3 Werkort=>rohling?rohling.TransformPoint(0,0,laengeEisen*.6f):SchmiedOrt.position; // Mitte des Stücks, für die Probe
 static readonly string[] WerkName={"Flacheisen","Klinge des Kunden","Rüstblech des Kunden"};
 // Gewechselt wird nur, wenn sie das Stück gerade nicht oder noch kalt in die Esse hält.
 void KundenstueckWaehlen(int z,float u){
  int soll=f.SchmiedWerkArt;if(soll==werkArt||zange.gameObject.activeSelf&&!(z==0&&u<.3f))return;
  werkArt=soll;if(!kundenNetz[soll])kundenNetz[soll]=soll==0?eisenNetz:soll==1?BaueKlinge():BaueRuestblech();
  rohling.GetComponent<MeshFilter>().sharedMesh=kundenNetz[soll];rohling.name=WerkName[soll];bahnHoehe=kundenNetz[soll].bounds.max.y;
 }
 Mesh BaueKlinge(){
  var f=new Eisenform();
  f.Keil(0,0,.0075f,.0080f,.045f,.0105f,.0080f,true,false); // Angel, daran greift die Zange
  f.Keil(1,.045f,.0105f,.0080f,.060f,.0220f,.0080f,false,false);f.Keil(1,.060f,.0220f,.0080f,.089f,.0218f,.0078f,false,false);
  f.Keil(2,.089f,.0218f,.0078f,.226f,.0205f,.0078f,false,false);f.Keil(2,.226f,.0205f,.0078f,.272f,.0140f,.0066f,false,false);f.Keil(2,.272f,.0140f,.0066f,laengeEisen,.0012f,.0030f,false,true);
  return f.Fertig(WerkName[1]);
 }
 Mesh BaueRuestblech(){
  var f=new Eisenform();
  f.Keil(0,0,.0150f,.0050f,.045f,.0215f,.0050f,true,false);f.Keil(1,.045f,.0215f,.0050f,.089f,.0236f,.0050f,false,false);
  f.Keil(2,.089f,.0236f,.0050f,.232f,.0236f,.0050f,false,false);f.Keil(2,.232f,.0236f,.0050f,.280f,.0200f,.0050f,false,false);f.Keil(2,.280f,.0200f,.0050f,laengeEisen,.0110f,.0050f,false,true);
  foreach(float x in new[]{-.0165f,.0165f})f.Rohr(2,new Vector3(x,.004f,.262f),new Vector3(x,.0063f,.262f),.0024f,.0016f); // Niete an der Kante, außerhalb der Schlagbahn
  return f.Fertig(WerkName[2]);
 }
 void KundenstueckAblegen(){for(int i=1;i<3;i++)if(kundenNetz[i])Daten.Entferne(kundenNetz[i]);System.Array.Clear(kundenNetz,0,3);werkArt=0;}
}
}
