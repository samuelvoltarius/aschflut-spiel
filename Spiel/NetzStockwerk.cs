using UnityEngine;
namespace Aschflut {
// Zweites Stockwerk für Wohnhaus, Hof und Werkstatt der gemeinsamen Welt (Feld stufe ab 2, Server/ortsregeln.py).
// Gilt, bis die Hausmodelle in drei Stufen im Spiel sind.
public partial class Ablauf {
 const float NetzStockHoehe=2.45f;
 static bool NetzZweistoeckig(NetzPlatz p)=>p.stufe>1&&(p.bau=="haus"||p.bau=="hof"||p.bau=="werkstatt"||p.bau=="heim");
 // y: Oberkante des Erdgeschosses. Dach, Giebel und Schornstein setzt NetzGebaeude um NetzStockHoehe höher.
 void NetzHausStock(NetzHausNetz wand,NetzHausNetz holz,NetzHausNetz dunkel,NetzHausNetz hell,NetzHausNetz laden,NetzHausNetz metall,float wx,float wz,float y,Color32 col){
  float oben=y+NetzStockHoehe,f0=y+.95f,f1=y+1.85f;
  // Decke zwischen den Stockwerken, oben Dielen, unten schließt sie den Raum.
  hell.Kasten(new Vector3(0,y+.04f,0),new Vector3(2*(wx-.15f),.08f,2*(wz-.15f)),NetzGrau(228));
  var vorn=new[]{new Vector4(-1.1f,.62f,f0,f1),new Vector4(1.1f,.62f,f0,f1)};var seite=new[]{new Vector4(-.45f,.64f,f0,f1)};
  NetzHausWand(wand,true,-wz+.08f,.16f,-wx,wx,y,oben,col,vorn);
  NetzHausWand(wand,true,wz-.08f,.16f,-wx,wx,y,oben,col,new Vector4(0,.62f,f0,f1));
  foreach(float s in new[]{-1f,1f})NetzHausWand(wand,false,s*(wx-.08f),.16f,-wz+.16f,wz-.16f,y,oben,col,seite);
  foreach(float x in new[]{-1.1f,1.1f})NetzHausFenster(holz,dunkel,laden,metall,true,-wz+.08f,.16f,x,.62f,f0,f1,-1f);
  NetzHausFenster(holz,dunkel,laden,metall,true,wz-.08f,.16f,0,.62f,f0,f1,1f);
  NetzHausFenster(holz,dunkel,laden,metall,false,-(wx-.08f),.16f,-.45f,.64f,f0,f1,-1f);
  NetzHausFenster(holz,dunkel,laden,metall,false,wx-.08f,.16f,-.45f,.64f,f0,f1,1f);
  // Vorstehende Balkenköpfe tragen den Schwellenbalken rundum.
  foreach(float sz in new[]{-1f,1f}){
   for(int i=-3;i<=3;i++)dunkel.Kasten(new Vector3(i*.62f,y+.03f,sz*(wz+.07f)),new Vector3(.12f,.13f,.22f),NetzGrau(205));
   dunkel.Kasten(new Vector3(0,y+.155f,sz*(wz+.045f)),new Vector3(2*wx+.18f,.12f,.11f),NetzGrau(222));
   dunkel.Kasten(new Vector3(0,oben-.05f,sz*(wz+.025f)),new Vector3(2*wx+.06f,.10f,.07f),NetzGrau(218));
   dunkel.Kasten(new Vector3(sz<0?0:-1.05f,(y+.215f+oben-.10f)*.5f,sz*(wz+.02f)),new Vector3(.12f,NetzStockHoehe-.315f,.07f),NetzGrau(220));
   foreach(float sx in new[]{-1f,1f})dunkel.Balken(new Vector3(sx*(wx-.12f),y+.24f,sz*(wz+.03f)),new Vector3(sx*(wx-.45f),y+.88f,sz*(wz+.03f)),.10f,.06f,NetzGrau(212),Vector3.forward);
  }
  foreach(float sx in new[]{-1f,1f}){
   dunkel.Kasten(new Vector3(sx*(wx+.045f),y+.155f,0),new Vector3(.11f,.12f,2*(wz-.02f)),NetzGrau(222));
   dunkel.Kasten(new Vector3(sx*(wx+.025f),oben-.05f,0),new Vector3(.07f,.10f,2*(wz-.12f)),NetzGrau(218));
   dunkel.Balken(new Vector3(sx*(wx+.035f),y+.24f,1.72f),new Vector3(sx*(wx+.035f),oben-.14f,.55f),.11f,.06f,NetzGrau(212),Vector3.right);
   foreach(float sz in new[]{-1f,1f})dunkel.Kasten(new Vector3(sx*(wx-.06f),(y+oben)*.5f,sz*(wz-.06f)),new Vector3(.16f,NetzStockHoehe-.02f,.16f),NetzGrau(220));
  }
 }
}}
