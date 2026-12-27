using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wegmacher: staubiger Kittel, Filzhut mit Krempe, Schaufel als Stütze in der Hand.
internal sealed class G2Wegmacher:G2Berufstracht {
 public G2Wegmacher(Gestalt g):base(g){}
 protected override int Profil=>5;
 protected override float Bram=>38;
 protected override float Massstab=>1.012f;
 protected override float Breite=>1.03f;
 protected override float Ruecken=>4.2f;
 protected override float Takt=>8.7f;
 protected override string Name=>"Wegmacher";
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0x8F7F66;
  if(n.Contains("Wams_Moos"))return 0x75664F;
  if(n.Contains("Wams_Krapp"))return 0x5B4B3A;
  if(n.Contains("Wams_Innen"))return 0x3B3129;
  if(n.Contains("Tunika_Gewebt"))return 0xA3957A;
  if(n.Contains("Eisen_Moosachat"))return 0x7C7D78;
  if(n.Contains("Hose"))return 0x4A4238;
  if(n.Contains("Sattelleder"))return 0x59402C;
  if(n.Contains("Haar_Licht"))return 0x8A6A4C;
  if(n.Contains("Haar_Schatten"))return 0x33261D;
  if(n.Contains("Haar")||n.Contains("Braue"))return 0x5E4732;
  return 0;
 }
 protected override Vector3 Handort(float zeit,bool geht){
  float schritt=geht?Sin(zeit*6.4f):0;
  return new Vector3(.372f,1.205f+.006f*Sin(1.7f*zeit)+.012f*schritt,.226f+.035f*schritt);
 }
 protected override void Anlegen(){
  werkzeug=Teil("Schaufel",Hand,Schaufel(.27f,-.77f,-1.02f),Farbe("Esche",0x8E6038),Farbe("Schmiedeeisen",0x5C6164,.62f,.52f));
  Hut();
 }
 // Stiel und leicht gewölbtes Blatt, beidseitig geschlossen. Auch das Arbeitsbild benutzt diese Maße.
 static Netz Schaufel(float oben,float schulter,float spitze){
  var netz=new Netz();const int n=14;
  void Stiel(float y,float r,int k,bool neu=false)=>netz.Ring(n,k,a=>new Vector3(r*Sin(a),y,r*Cos(a)),neu);
  // Von unten nach oben: Spitze, Blatt, Tülle, Stiel, Knauf.
  void Blatt(float y,float breite,float dicke,float bogen,bool neu=false)=>netz.Ring(n,1,a=>{float s=Sin(a),c=Cos(a),x=breite*Sign(s)*Pow(Abs(s),.55f);return new Vector3(x,y,dicke*c-bogen*(1-x*x/Max(1e-6f,breite*breite)));},neu);
  Blatt(spitze,.012f,.0025f,.002f,true);Blatt(spitze+.02f,.058f,.003f,.006f);Blatt(spitze+.05f,.086f,.0035f,.010f);Blatt(spitze+.10f,.099f,.004f,.013f);
  Blatt(schulter-.05f,.103f,.004f,.013f);Blatt(schulter-.015f,.100f,.0045f,.012f);Blatt(schulter,.070f,.007f,.009f);Blatt(schulter+.02f,.026f,.014f,.004f);
  Stiel(schulter+.05f,.019f,1);Stiel(schulter+.14f,.0165f,1);Stiel(schulter+.142f,.0125f,0);Stiel(-.3f,.0128f,0);Stiel(.06f,.01175f,0);Stiel(oben-.03f,.0125f,0);Stiel(oben-.01f,.016f,0);Stiel(oben,.010f,0);netz.Abschluss(n,0,new Vector3(0,oben+.002f,0));
  return netz;
 }
 void Hut(){
  const int n=64;var hut=new Netz();
  void Band(float x,float z,float y,float rand,int k,bool neu=false){
   hut.Ring(n,k,a=>{float s=Sin(a),c=Cos(a);float h=.017f*s*s-.014f*c+.005f*Sin(a*2+.8f)+.003f*Sin(a*5);return new Vector3(s*x,y+h*rand,c*z);},neu);
  }
  // Unterseite, Krempe, Band, eingedrückte Krone aus Filz.
  Band(.067f,.080f,-.002f,0,0,true);Band(.111f,.132f,-.002f,.08f,0);Band(.150f,.166f,-.008f,.5f,0);Band(.183f,.198f,-.014f,1,0);
  Band(.187f,.202f,-.011f,1,0);Band(.183f,.198f,-.006f,1,0);Band(.150f,.167f,0,.5f,0);Band(.116f,.137f,.007f,.07f,0);
  Band(.115f,.136f,.009f,.05f,1);Band(.115f,.136f,.033f,.05f,1);Band(.113f,.134f,.035f,.05f,0);
  Band(.112f,.133f,.062f,.05f,0);Band(.107f,.127f,.090f,.05f,0);Band(.098f,.117f,.109f,.06f,0);Band(.082f,.100f,.120f,.05f,0);
  Band(.058f,.074f,.121f,.03f,0);Band(.032f,.046f,.113f,.02f,0);Band(.012f,.02f,.108f,0,0);hut.Abschluss(n,0,new Vector3(0,.107f,0));
  Hutsitz.Anpassen(hut.v,1.752f,.025f,.115f,.136f,.014f,Jorin,Bram);
  var o=Teil("Filzhut",sk.kopf,hut,Farbe("Filz",0x544A3D,0,.93f),Farbe("Hutband",0x2F2720));
  var q=Quaternion.Inverse(sk.achsen[sk.kopf]);o.SetLocalPositionAndRotation(q*(new Vector3(0,1.752f,.025f)-Daten.V(sk.mass.rest,sk.kopf*3)),q);
 }
}
// Brückenbauer: dunkler Kittel, Lederschürze, Wollkappe, Zimmermannsaxt mit dem Kopf nach unten.
internal sealed class G2Brueckenbauer:WerkstattTracht {
 public G2Brueckenbauer(Gestalt g):base(g){}
 protected override int Profil=>3;
 protected override float Bram=>12;
 protected override float Massstab=>1.038f;
 protected override float Breite=>1.02f;
 protected override float Ruecken=>.6f;
 protected override float Takt=>5.4f;
 protected override string Name=>"Brückenbauer";
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0x4C5F66;
  if(n.Contains("Wams_Moos"))return 0x37474D;
  if(n.Contains("Wams_Krapp"))return 0x5E4A38;
  if(n.Contains("Wams_Innen"))return 0x2B3033;
  if(n.Contains("Tunika_Gewebt"))return 0x9A8F7C;
  if(n.Contains("Eisen_Moosachat"))return 0x8F8A7C;
  if(n.Contains("Hose"))return 0x37332F;
  if(n.Contains("Sattelleder"))return 0x3F2F25;
  if(n.Contains("Haar_Licht"))return 0x6B6157;
  if(n.Contains("Haar_Schatten"))return 0x1F1B19;
  if(n.Contains("Haar")||n.Contains("Braue"))return 0x3C342E;
  return 0;
 }
 protected override Vector3 Handort(float zeit,bool geht){
  float schritt=geht?Sin(zeit*6.4f):0;
  return new Vector3(.366f,1.10f+.007f*Sin(1.5f*zeit)+.010f*schritt,.195f+.036f*schritt);
 }
 protected override void Anlegen(){
  Kopfkleid(false);
  var axt=new Netz();const int n=14;
  void Stiel(float y,float r,int k,bool neu=false)=>axt.Ring(n,k,a=>new Vector3(r*Sin(a),y,1.35f*r*Cos(a)),neu);
  Stiel(-.505f,.006f,0,true);Stiel(-.50f,.0125f,0);Stiel(-.40f,.0125f,0);Stiel(-.05f,.0105f,0);Stiel(.07f,.011f,0);Stiel(.10f,.015f,0);Stiel(.115f,.009f,0);axt.Abschluss(n,0,new Vector3(0,.117f,0));
  // Kopf entlang +Z: Nacken, Auge, auslaufende Schneide. Querschnitt mit gebrochenen Kanten.
  void Kopf(float z,float dicke,float hoch,float mitte,int k,bool neu=false)=>axt.Ring(16,k,a=>new Vector3(dicke*Sign(Cos(a))*Pow(Abs(Cos(a)),.35f),mitte+hoch*Sign(Sin(a))*Pow(Abs(Sin(a)),.35f),z),neu);
  Kopf(-.045f,.004f,.010f,-.452f,1,true);Kopf(-.045f,.016f,.026f,-.452f,1);Kopf(-.02f,.021f,.029f,-.452f,1);Kopf(.02f,.021f,.029f,-.452f,1);Kopf(.055f,.012f,.032f,-.455f,1);Kopf(.095f,.007f,.047f,-.462f,1);Kopf(.112f,.0045f,.057f,-.466f,2);Kopf(.128f,.0008f,.063f,-.468f,2);axt.Abschluss(16,2,new Vector3(0,-.468f,.129f));
  werkzeug=Teil("Zimmermannsaxt",Hand,axt,Farbe("Esche",0x91633B),Farbe("Schmiedeeisen",0x4F5557,.66f,.5f),Farbe("Schneide",0xC5C9BF,.78f,.26f));
  Schurz(false,0x6A4428,0x4A2E1B,0x8A6540);
 }
 protected override void Stoffbewegung(float zeit,bool geht)=>Saum(zeit);
}
}
