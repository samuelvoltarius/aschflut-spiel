using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Der Hofarbeiter trägt einen flach geflochtenen Erntehut. Bei der
// Feldarbeit bleiben Werkzeug und Armführung des eigentlichen Berufsbilds aktiv.
internal sealed class G2Ackerbauer:G2Berufstracht {
 public G2Ackerbauer(Gestalt g):base(g){}
 protected override int Profil=>4;
 protected override int Hautton=>3;
 protected override int Augen=>1;
 protected override float Massstab=>1.024f;
 protected override float Breite=>.965f;
 protected override float Ruecken=>3.4f;
 protected override float Takt=>1.7f;
 protected override string Name=>"Ackerbauer";
 protected override float Griffneigung(float winkel)=>Clamp(.81f*winkel,0,29);
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0xA79B64;
  if(n.Contains("Wams_Moos"))return 0x617042;
  if(n.Contains("Wams_Krapp"))return 0x485033;
  if(n.Contains("Wams_Innen"))return 0x2F392B;
  if(n.Contains("Tunika_Gewebt"))return 0xB49B68;
  if(n.Contains("Eisen_Moosachat"))return 0x996E3C;
  if(n.Contains("Hose"))return 0x514638;
  if(n.Contains("Stiefel"))return 0x7A6142;
  if(n.Contains("Sattelleder"))return 0x6E452A;
  if(n.Contains("Haar_Licht"))return 0x765633;
  if(n.Contains("Haar_Schatten"))return 0x2F211A;
  if(n.Contains("Haar")||n.Contains("Braue"))return 0x4B3122;
  return 0;
 }
 protected override Vector3 Handort(float zeit,bool geht){
  float schritt=geht?Sin(zeit*6.4f):0;
  float anheben=geht?0:Pow(.5f+.5f*Cos(zeit*1.25f),3);
  return new Vector3(.379f+.017f*anheben,1.176f+.042f*anheben+.009f*Sin(2.03f*zeit)+.011f*schritt,
                     .206f+.037f*schritt+.036f*anheben);
 }
 protected override void Anlegen(){
  var sichel=new Netz();
  const int n=16;
  void Stiel(float y,float r,int k,bool neu=false){
   sichel.Ring(n,k,a=>new Vector3(r*Sin(a),y,r*Cos(a)),neu);
  }
  Stiel(-.143f,.007f,1,true);Stiel(-.139f,.010f,1);Stiel(-.123f,.011f,1);
  Stiel(-.121f,.013f,1);Stiel(-.116f,.013f,1);Stiel(-.115f,.0128f,0);
  Stiel(-.083f,.015f,0);Stiel(-.079f,.015f,3);Stiel(-.073f,.0145f,3);
  Stiel(-.068f,.012f,0);Stiel(-.059f,.01125f,0);Stiel(.059f,.01125f,0);
  Stiel(.066f,.013f,0);Stiel(.069f,.014f,3);Stiel(.075f,.014f,3);
  Stiel(.080f,.016f,0);Stiel(.086f,.014f,0);Stiel(.090f,.010f,0);
  sichel.Abschluss(n,0,new Vector3(0,.091f,0));
  int mitte=sichel.v.Count;sichel.Punkt(new Vector3(0,-.143f,0),.5f,.5f);
  for(int i=0;i<n;i++)sichel.Flaeche(1,(i+1)%n,i,mitte);
  // Ein fortlaufender Querschnitt aus Rücken, Fase und heller Schneide.
  // Kleine Angel im eisernen Schuh, zum Ende hin auslaufende Schneide.
  var seite=new Vector3(.81f,0,.59f).normalized;
  var tiefe=Vector3.Cross(seite,Vector3.up);
  for(int i=0;i<=36;i++){
   float t=i/36f;
   float b=t*PI*1.08f;
   var k=seite*(.112f*(1-Cos(b)))+Vector3.down*(.135f+.121f*Sin(b));
   var r=seite*(-Cos(b))+Vector3.down*Sin(b);
   float mass=1-.97f*SmoothStep(0,1,(t-.73f)/.27f);
   float w=(.0057f+.015f*SmoothStep(0,1,t/.42f))*mass;
   float d=.0035f*mass;
   void Ecke(float a,float z){
    sichel.Punkt(k+r*(w*a)+tiefe*(d*z),t,a);
   }
   int j=sichel.v.Count;
   Ecke(1,-.77f);Ecke(.82f,-1);Ecke(-.56f,-.5f);Ecke(-1,0);Ecke(-.56f,.5f);Ecke(.82f,1);Ecke(1,.77f);
   if(i>0)for(int e=0;e<7;e++){
    int a=j+e,c=j+(e+1)%7;
    sichel.Steg(e==2||e==3?2:1,a-7,c-7,c,a);
   }
   if(i==36)for(int e=1;e<6;e++)sichel.Flaeche(2,j,j+e,j+e+1);
  }
  werkzeug=Teil("Sichel",Hand,sichel,Farbe("Esche",0x9E683A),Farbe("Schmiedestahl",0x647078,.72f,.42f),
                Farbe("Schneide",0xCFD2C7,.78f,.24f),Farbe("Wicklung",0x493122));
  Erntehut();
 }
 void Erntehut(){
  const int n=64;
  var hut=new Netz();
  void Band(float x,float z,float y,float rand,int k,bool neu=false){
   hut.Ring(n,k,a=>{
    float s=Sin(a),c=Cos(a);
    float flechte=.0007f*Sin(a*16+.25f);
    float hoehe=.010f*s*s-.012f*c+.004f*Sin(a*3+1.1f)+.005f*s;
    return new Vector3(s*(x+flechte),y+hoehe*rand,c*(z+flechte));
   },neu);
  }
  Band(.067f,.080f,-.002f,0,1,true);Band(.111f,.132f,-.002f,.08f,1);
  Band(.173f,.189f,-.013f,.46f,1);Band(.218f,.234f,-.025f,.97f,1);
  Band(.223f,.239f,-.024f,1,3);Band(.225f,.241f,-.021f,1,3);
  Band(.224f,.240f,-.017f,1,3);Band(.220f,.236f,-.016f,.98f,3);
  for(int i=1;i<=12;i++){
   float t=i/12f;
   Band(.220f-.107f*t,.236f-.102f*t,-.016f+.023f*t+(i%2)*.001f,.98f-.92f*t,i%3==0?1:0);
  }
  Band(.114f,.135f,.009f,.056f,2);Band(.115f,.136f,.012f,.056f,2);
  Band(.115f,.136f,.014f,.056f,3);Band(.113f,.134f,.031f,.056f,2);
  Band(.113f,.134f,.033f,.056f,3);Band(.112f,.133f,.036f,.056f,2);
  Band(.111f,.132f,.039f,.046f,0);Band(.110f,.132f,.064f,.044f,0);
  Band(.106f,.128f,.082f,.04f,1);Band(.101f,.123f,.096f,.04f,0);
  Band(.092f,.113f,.109f,.03f,0);Band(.079f,.097f,.120f,.02f,1);
  Band(.064f,.080f,.125f,.01f,0);Band(.045f,.058f,.128f,0,0);
  Band(.027f,.035f,.128f,0,1);Band(.014f,.019f,.127f,0,0);
  hut.Abschluss(n,0,new Vector3(0,.126f,0));
  Hutsitz.Anpassen(hut.v,1.752f,.025f,.114f,.135f,.022f,Jorin,Bram);
  var hutort=Teil("Erntehut",sk.kopf,hut,Farbe("Roggenstroh",0xC59851),Farbe("Flechtnaht",0xAE8046),
                  Farbe("Leinenband",0x364B34),Farbe("Rand",0x83592D));
  var q=Quaternion.Inverse(sk.achsen[sk.kopf]);
  hutort.SetLocalPositionAndRotation(q*(new Vector3(0,1.752f,.025f)-Daten.V(sk.mass.rest,sk.kopf*3)),q);
 }
}
}
