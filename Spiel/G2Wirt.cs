using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Braune Steinzeugkanne mit offenem Henkel und Zinnrand. Die Schürze
// folgt dem Beckengelenk und hebt sich über das vordere Knie.
internal sealed class G2Wirt:G2Berufstracht {
 public G2Wirt(Gestalt g):base(g){}
 protected override int Profil=>3;
 protected override int Hautton=>4;
 protected override int Augen=>2;
 protected override float Massstab=>.986f;
 protected override float Breite=>1.075f;
 protected override float Ruecken=>-.6f;
 protected override float Takt=>3.1f;
 protected override string Name=>"Wirt";
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0x924637;
  if(n.Contains("Wams_Moos"))return 0x73352C;
  if(n.Contains("Wams_Krapp"))return 0x4C2924;
  if(n.Contains("Wams_Innen"))return 0x3B211E;
  if(n.Contains("Tunika_Gewebt"))return 0xCAA677;
  if(n.Contains("Eisen_Moosachat"))return 0xCEA055;
  if(n.Contains("Hose"))return 0x343840;
  if(n.Contains("Stiefel"))return 0x2B2422;
  if(n.Contains("Sattelleder"))return 0x643F2A;
  if(n.Contains("Haar_Licht"))return 0x775039;
  if(n.Contains("Haar_Schatten"))return 0x231A14;
  if(n.Contains("Haar")||n.Contains("Braue"))return 0x493122;
  return 0;
 }
 protected override Vector3 Handort(float zeit,bool geht){
  float reichen=geht?0:Pow(.5f+.5f*Sin(1.43f*zeit-.7f),3);
  float schritt=geht?Sin(zeit*6.4f):0;
  return new Vector3(.321f-.028f*reichen,1.274f+.050f*reichen+.009f*Sin(zeit*2.03f)+.014f*schritt,
                     .249f+.077f*reichen+.022f*schritt);
 }
 protected override void Anlegen(){
  var krug=new Netz();
  const int n=40;
  const float z=.140f;
  void Topf(float y,float r,int k,bool neu=false){
   krug.Ring(n,k,a=>new Vector3(r*Sin(a),y,z+r*Cos(a)),neu);
  }
  Topf(-.097f,.005f,0,true);Topf(-.097f,.044f,0);Topf(-.100f,.050f,0);
  Topf(-.100f,.056f,1);Topf(-.098f,.060f,1);Topf(-.093f,.060f,1);
  Topf(-.091f,.059f,1);Topf(-.090f,.057f,0);Topf(-.077f,.061f,0);
  Topf(-.059f,.064f,0);Topf(-.052f,.065f,1);Topf(-.050f,.065f,1);
  Topf(-.048f,.0645f,0);Topf(-.015f,.066f,0);Topf(.028f,.065f,0);
  Topf(.054f,.062f,0);Topf(.056f,.063f,1);Topf(.060f,.063f,1);
  Topf(.062f,.061f,0);Topf(.080f,.057f,0);Topf(.093f,.057f,0);
  Topf(.096f,.060f,1);Topf(.101f,.060f,1);Topf(.104f,.057f,1);
  Topf(.104f,.052f,1);Topf(.102f,.050f,1);Topf(.094f,.050f,2);
  Topf(.056f,.055f,2);Topf(.019f,.058f,2);Topf(-.074f,.052f,2);
  Topf(-.083f,.047f,2);krug.Abschluss(n,2,new Vector3(0,-.083f,z));
  int mitte=krug.v.Count;krug.Punkt(new Vector3(0,-.097f,z),.5f,.5f);
  for(int i=0;i<n;i++)krug.Flaeche(0,(i+1)%n,i,mitte);
  // Gerader Handgriff im neutralen Greifraum, zwei Viertelbögen bis in die Wand.
  void Griff(float y,float vorne,float winkel,float r,int k,bool neu=false){
   krug.Ring(16,k,a=>new Vector3(r*Sin(a),y-r*Cos(a)*Sin(winkel),vorne+r*Cos(a)*Cos(winkel)),neu);
  }
  Griff(-.078f,.087f,-PI/2,.016f,0,true);Griff(-.078f,.071f,-PI/2,.015f,0);
  Griff(-.078f,.064f,-PI/2,.012f,1);
  for(int i=-7;i<=0;i++){
   float b=PI*i/14;Griff(-.060f+.018f*Sin(b),.018f*(1-Cos(b)),b,.01125f,0);
  }
  for(int i=0;i<=7;i++){
   float b=PI*i/14;Griff(.060f+.018f*Sin(b),.018f*(1-Cos(b)),b,.01125f,0);
  }
  Griff(.078f,.064f,PI/2,.012f,0);Griff(.078f,.071f,PI/2,.015f,1);
  Griff(.078f,.088f,PI/2,.016f,0);
  werkzeug=Teil("Krug",Hand,krug,Farbe("Salzglasur",0x984D2C,.08f,.32f),
                Farbe("Zinnrand",0xC0B29B,.72f,.33f),Farbe("Scherben innen",0x482519,.02f,.55f));
  Schurz(false);
 }
 protected override void Stoffbewegung(float zeit,bool geht)=>Saum(zeit);
}
}
