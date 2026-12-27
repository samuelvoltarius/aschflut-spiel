using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Dorfschneider: Leinenhemd, langer Kittel und Leinenschürze, barhäuptig, unterwegs mit dem Ellenstab.
// Übergang aus vorhandenen Teilen, bis die eigene Tracht auf dem neuen Mann kommt (O141).
internal sealed class G2Schneider:WerkstattTracht {
 public G2Schneider(Gestalt g):base(g){}
 protected override int Profil=>5;
 protected override int Hautton=>6;
 protected override int Augen=>1;
 protected override float Bram=>18;
 protected override float Massstab=>.968f;
 protected override float Breite=>1.02f;
 protected override float Ruecken=>4.6f;
 protected override float Takt=>9.7f;
 protected override string Name=>"Schneider";
 // Kragen und Borten im Ton des Hemdes, Beschläge matt statt golden.
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0x9A8E78;
  if(n.Contains("Wams_Moos"))return 0x83775F;
  if(n.Contains("Wams_Krapp"))return 0x7A6E58;
  if(n.Contains("Wams_Innen"))return 0x3B342B;
  if(n.Contains("Tunika_Gewebt"))return 0x8C8069;
  if(n.Contains("Hose"))return 0x463C32;
  if(n.Contains("Stiefel"))return 0x5E4A38;
  if(n.Contains("Sattelleder"))return 0x54402F;
  if(n.Contains("Gold")||n.Contains("Messing")||n.Contains("Bronze")||n.Contains("Eisen"))return 0x5C4A38;
  if(n.Contains("Haar_Licht"))return 0xA49E95;
  if(n.Contains("Haar_Schatten"))return 0x7D7870;
  if(n.Contains("Braue"))return 0x5F574E;
  if(n.Contains("Haar"))return 0x918B83;
  return 0;
 }
 protected override Vector3 Handort(float zeit,bool geht){
  float schritt=geht?Sin(zeit*6.4f):0;
  return new Vector3(.366f,1.02f+.005f*Sin(1.5f*zeit)+.010f*schritt,.185f+.036f*schritt);
 }
 protected override void Anlegen(){
  // Ellenstab: flache Holzleiste mit eingelegten Teilstrichen.
  var stab=new Netz();const int n=12;
  void Leiste(float y,float r,int k,bool neu=false)=>stab.Ring(n,k,a=>new Vector3(r*Sin(a),y,.6f*r*Cos(a)),neu);
  Leiste(-.46f,.009f,0,true);Leiste(-.455f,.012f,0);
  for(int i=0;i<5;i++){float y=-.38f+i*.075f;Leiste(y,.012f,0);Leiste(y+.001f,.0121f,1);Leiste(y+.005f,.0121f,1);Leiste(y+.006f,.012f,0);}
  Leiste(.14f,.012f,0);Leiste(.145f,.009f,0);stab.Abschluss(n,0,new Vector3(0,.146f,0));
  werkzeug=Teil("Ellenstab",Hand,stab,Farbe("Ahorn",0xA98A5E),Farbe("Teilstrich",0x3B2C20));
  Schurz(false,0x6F6552,0x4E4638,0x857A64);
 }
 protected override void Stoffbewegung(float zeit,bool geht)=>Saum(zeit);
}
}
