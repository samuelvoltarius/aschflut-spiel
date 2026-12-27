using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Eigene Haltung (O34): wenige Grad in Wirbelsäule und Kopf, nur im Stehen, Gehen und Reden. Kampf, Arbeit, Reiten und
// Schwimmen bleiben unberührt, damit Hände und Waffen an ihrem Ort bleiben. mix blendet wie die Bewegung selbst.
public sealed partial class Skelett {
 public int haltung;
 // Grad je Haltung: Rumpf vor, Brust vor, Kopf vor, Rumpf zur Seite, Brust zurück zur Seite, Kopf zur Seite
 static readonly float[,] haltungGrad={{0,0,0,0,0,0},{-1.2f,-2.2f,1.6f,0,0,0},{-1.6f,-3.6f,-1.8f,0,0,0},{1.2f,1.4f,-1f,2.4f,-3.6f,-2.2f},{2.6f,5.2f,-2.6f,0,0,0}};
 void Haltung(string key,float mix){
  if(haltung<=0||haltung>=haltungGrad.GetLength(0)||mix<=0)return;
  float k=key=="ruhe"||key=="atelier"||key=="reden"?1:key=="gehen"?.8f:0;if(k<=0)return;k*=Clamp01(mix);
  void Dreh(string n,float vor,float seite){if((vor!=0||seite!=0)&&mass.nr.TryGetValue(n,out int j))DreheUm(j,Quaternion.Euler(vor*k,0,seite*k));}
  int h=haltung;Dreh("spine_01",haltungGrad[h,0],haltungGrad[h,3]);Dreh("spine_03",haltungGrad[h,1],haltungGrad[h,4]);Dreh("head",haltungGrad[h,2],haltungGrad[h,5]);
 }
}
}
