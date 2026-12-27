using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Dorfbewohner ohne eigene Werkstatt: die Person, die auf eine Lieferung wartet, und der Bote.
// Beide waren früher Kopien von Vesper. Barhäuptig, mit Wanderstab statt Werkzeug.
internal sealed class G2Nachbar:G2Berufstracht {
 readonly bool bote;
 readonly bool selbst;
 public G2Nachbar(Gestalt g,bool bote,bool selbst=true):base(g){this.bote=bote;this.selbst=selbst;}
 protected override int Profil=>bote?4:5;
 protected override int Hautton=>bote?3:6;
 protected override int Augen=>bote?3:1;
 protected override float Sprossen=>bote?.8f:0;
 protected override bool Bart=>!bote;
 protected override float Jorin=>bote?62:0;
 protected override float Bram=>bote?0:18;
 protected override bool Reisegurt=>bote;
 protected override float Massstab=>bote?1.036f:.968f;
 protected override float Breite=>bote?.955f:1.03f;
 protected override float Ruecken=>bote?.4f:4.6f;
 protected override bool Lebendig=>!bote;
 protected override float Schwere=>1.25f;
 protected override float Alter=>0; // sein Alter formt schon die Dorfgestalt (jahre 74); beides zusammen drückt den Kiefer unter dem Bart hervor
 protected override bool Hut=>selbst;
 protected override float Takt=>bote?8.2f:9.7f;
 protected override string Name=>bote?"Bote":"Nachbar";
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return bote?0x7A3B34:0x8D8494;
  if(n.Contains("Wams_Moos"))return bote?0x54282A:0x5E5468;
  if(n.Contains("Wams_Krapp"))return bote?0xB58A3C:0x3F3A4A;
  if(n.Contains("Wams_Innen"))return bote?0x2A1C1D:0x2B2833;
  if(n.Contains("Tunika_Gewebt"))return bote?0xC9B27C:0xA69B8E;
  if(n.Contains("Eisen_Moosachat"))return bote?0xB08D4A:0x77706A;
  if(n.Contains("Hose"))return bote?0x3B3D35:0x463C36;
  if(n.Contains("Stiefel"))return bote?0x8A4E28:0x5E554D;
  if(n.Contains("Sattelleder"))return bote?0x5B3420:0x4C382B;
  if(n.Contains("Haar_Licht"))return bote?0xA5562C:0xA49E95;
  if(n.Contains("Haar_Schatten"))return bote?0x3E1B10:0x7D7870;
  if(n.Contains("Braue"))return bote?0x71351C:0x5F574E;
  if(n.Contains("Haar"))return bote?0x71351C:0x918B83;
  return 0;
 }
 // Die Stabspitze bleibt am Boden: Die Hand hebt sich beim Gehen nur mit dem Schritt.
 protected override Vector3 Handort(float zeit,bool geht){
  float schritt=geht?Sin(zeit*6.4f):0;
  return new Vector3(.372f,1.172f+.018f*Max(0,schritt),.232f+.052f*schritt);
 }
 protected override void Anlegen(){
  var stab=new Netz();const int n=14;float laenge=(bote?1.12f:1.16f);
  void Ring(float y,float r,int k,bool neu=false){
   float knorrig=Abs(y)<.09f?0:.0016f*Sin(y*23)+.0011f*Sin(y*51+.7f);
   stab.Ring(n,k,a=>new Vector3((r+knorrig)*Sin(a),y,(r+knorrig)*Cos(a)),neu);
  }
  Ring(-laenge,.004f,1,true);Ring(-laenge+.004f,.010f,1);Ring(-laenge+.05f,.0125f,1);Ring(-laenge+.052f,.0115f,0);
  for(int i=1;i<16;i++)Ring(Lerp(-laenge+.052f,-.09f,i/16f),.0113f+.0012f*Sin(i*1.9f),0);
  Ring(-.075f,.012f,2);Ring(-.059f,.01125f,2);Ring(.059f,.01125f,2);Ring(.075f,.012f,2);
  Ring(.09f,.0125f,0);Ring(.18f,.0135f,0);Ring(.25f,.015f,0);Ring(.285f,.019f,0);Ring(.31f,.020f,0);Ring(.33f,.014f,0);
  stab.Abschluss(n,0,new Vector3(0,.336f,0));
  werkzeug=Teil("Wanderstab",Hand,stab,Farbe(bote?"Hasel":"Esche alt",bote?0x7C5330:0x8A7A62),
                Farbe("Eisenschuh",0x5C6266,.7f,.45f),Farbe("Lederwicklung",bote?0x3E2618:0x513D2C));
  if(!bote&&selbst)Filzhut();
 }
}
}
