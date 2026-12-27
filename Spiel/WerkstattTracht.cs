using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Der Anschluss im Vierfachverteiler bleibt gleich. Beide Berufe benutzen die
// tatsächlich gewichteten Körper, Gesichter, Hände und Finger des Reise-Rigs.
internal abstract class WerkstattTracht:G2Berufstracht {
 protected WerkstattTracht(Gestalt g):base(g){}
 public new static WerkstattTracht Versuche(Gestalt g,int beruf){
  if(g?.kopf?.hof==null||!g.kopf.hof.mantel||!g.kopf.haut||g.kopf.Berufspose!=null)return null;
  if(beruf!=Berufstracht.Baecker&&beruf!=Berufstracht.Lagermeister)return null;
  var quelle=Resources.Load<GameObject>("Besetzung/VierteFigur");
  if(!quelle)return null;
  WerkstattTracht art=beruf==Berufstracht.Baecker?(WerkstattTracht)new G2Baecker(g):new G2Lagerkraft(g);
  return Ankleiden(art,quelle);
 }
 protected void Kopfkleid(bool haube){
  // Höhe im Binderaum. Der Haaransatz bleibt unter dem unteren Stoffrand,
  // die Nähte laufen mit dem tatsächlichen Kopf statt mit der Kamerarichtung.
  const int n=64;
  var netz=new Netz();
  void Band(float y,float rx,float rz,float neigung,float falte,int gruppe,bool neu=false){
   netz.Ring(n,gruppe,a=>{
    float s=Sin(a),c=Cos(a);
    float w=Sin(10*a+.18f*neigung)*(.0064f+.0021f*c)+.0041f*Sin(5*a-.37f);
    float x=rx+falte*w;float z=rz+falte*w;
    float verschub=haube?.027f*neigung:-.034f*neigung;
    float h=(haube?.005f:-.013f)*s+(haube?-.002f:.009f)*c+.002f*Sin(a*3);
    return new Vector3(s*x+verschub,y+h*(1-neigung*.5f)+falte*w*.25f,
                       c*z+neigung*(haube?-.023f:.016f));
   },neu);
  }
  Band(-.005f,.068f,.083f,0,0,1,true);
  Band(-.006f,.107f,.132f,0,0,1);
  Band(-.003f,.114f,.137f,0,0,1);
  Band(.003f,.117f,.140f,0,0,1);Band(.008f,.117f,.140f,0,0,2);
  Band(.011f,.116f,.139f,0,0,1);Band(.028f,.115f,.138f,0,0,1);
  Band(.031f,.115f,.138f,0,0,2);Band(.036f,.115f,.138f,0,0,1);
  if(haube){
   Band(.040f,.117f,.140f,0,.24f,1);Band(.047f,.123f,.145f,.06f,.75f,0);
   Band(.061f,.134f,.154f,.17f,1,0);Band(.085f,.138f,.158f,.38f,1,0);
   Band(.105f,.134f,.155f,.55f,.88f,0);Band(.127f,.122f,.142f,.75f,.61f,0);
   Band(.142f,.094f,.115f,.9f,.46f,0);Band(.146f,.059f,.072f,1,.26f,0);
   Band(.144f,.025f,.032f,1,.1f,0);
   netz.Abschluss(n,0,new Vector3(.027f,.143f,-.023f));
  }else{
   Band(.039f,.114f,.137f,.04f,0,1);Band(.043f,.117f,.139f,.06f,.05f,0);
   Band(.052f,.128f,.151f,.22f,.13f,0);Band(.068f,.136f,.159f,.43f,.27f,0);
   Band(.083f,.137f,.161f,.6f,.37f,0);Band(.099f,.128f,.152f,.76f,.38f,0);
   Band(.114f,.109f,.131f,.88f,.30f,0);Band(.125f,.083f,.102f,.97f,.18f,0);
   Band(.132f,.052f,.072f,1,.08f,0);Band(.133f,.021f,.029f,1,0,0);
   netz.Abschluss(n,0,new Vector3(-.034f,.133f,.016f));
  }
  Hutsitz.Anpassen(netz.v,1.754f,.025f,.1155f,.1385f,0,Jorin,Bram);
  // Naturleinen, kein Weiß: hellerer Stoff läuft in der Sonne in den Leuchthof des Films (Haubenschein in Hutprobe.cs).
  var o=Teil(haube?"Backhaube":"Wollkappe",sk.kopf,netz,Stoff(haube?"Mehlleinen":"Wolle",haube?0xC6BCA3:0x5C3B32),
          Stoff("Stirnband",haube?0xB4A48A:0x3D2927),Stoff("Stickerei",haube?0x516B77:0xB4864C));
  var m=o.GetComponent<MeshFilter>().sharedMesh;
  m.SetUVs(1,netz.v.ConvertAll(p=>new Vector2(p.x,p.y+1.754f)));
  m.SetUVs(2,netz.v.ConvertAll(p=>new Vector2(p.z+.025f,0)));
  var q=Quaternion.Inverse(sk.achsen[sk.kopf]);
  o.SetLocalPositionAndRotation(q*(new Vector3(0,1.754f,.025f)-Daten.V(sk.mass.rest,sk.kopf*3)),q);
 }
}
internal sealed class G2Baecker:WerkstattTracht {
 public G2Baecker(Gestalt g):base(g){}
 protected override int Profil=>4;
 protected override int Hautton=>5;
 protected override int Augen=>3;
 protected override bool Reisegurt=>false;
 protected override float Jorin=>27;
 protected override float Massstab=>.961f;
 protected override float Breite=>1.06f;
 protected override float Ruecken=>1.2f;
 protected override float Takt=>4.6f;
 protected override string Name=>"Bäcker";
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0xBCA889;
  if(n.Contains("Wams_Moos"))return 0xB8A483;
  if(n.Contains("Wams_Krapp"))return 0x637986;
  if(n.Contains("Wams_Innen"))return 0x3A4658;
  if(n.Contains("Tunika_Gewebt"))return 0xC1AB8D;
  if(n.Contains("Eisen_Moosachat"))return 0x965A31;
  if(n.Contains("Hose"))return 0x505969;
  if(n.Contains("Stiefel"))return 0xA5825A;
  if(n.Contains("Sattelleder"))return 0x886141;
  if(n.Contains("Haar_Licht"))return 0xCB9751;
  if(n.Contains("Haar_Schatten"))return 0x6E452A;
  if(n.Contains("Haar")||n.Contains("Braue"))return 0x8B5936;
  return 0;
 }
 protected override float Griffneigung(float winkel)=>Clamp(.57f*winkel,0,16);
 protected override Vector3 Handort(float zeit,bool geht){
  float gang=geht?Sin(zeit*6.4f):0;
  float heben=geht?0:.5f+.5f*Cos(zeit*1.7f);
  return new Vector3(.367f-.046f*heben,1.251f+.045f*heben+.014f*gang,.229f+.051f*heben+.031f*gang);
 }
 protected override void Anlegen(){
  var rolle=new Netz();
  const int n=28;
  void Stufe(float y,float r,int k,bool neu=false){
   rolle.Ring(n,k,a=>new Vector3(Sin(a)*r,y,Cos(a)*r),neu);
  }
  // Ein einziger gedrechselter Stab mit hölzernen Griffen, Walze und
  // eingelassenen Zierstreifen. Die rechte Hand umschließt den oberen Griff.
  Stufe(-.491f,.006f,0,true);Stufe(-.488f,.011f,0);Stufe(-.482f,.0145f,0);
  Stufe(-.476f,.014f,1);Stufe(-.469f,.01125f,0);Stufe(-.383f,.01125f,0);
  Stufe(-.377f,.013f,1);Stufe(-.370f,.019f,0);Stufe(-.367f,.032f,1);
  Stufe(-.363f,.038f,0);Stufe(-.357f,.040f,0);Stufe(-.350f,.040f,2);
  Stufe(-.339f,.040f,0);Stufe(-.336f,.0395f,1);Stufe(-.334f,.040f,0);
  Stufe(-.116f,.040f,0);Stufe(-.114f,.0395f,1);Stufe(-.111f,.040f,0);
  Stufe(-.100f,.040f,0);Stufe(-.093f,.040f,2);Stufe(-.087f,.038f,0);
  Stufe(-.083f,.032f,0);Stufe(-.080f,.019f,1);Stufe(-.073f,.013f,0);
  Stufe(-.066f,.01125f,1);Stufe(.059f,.01125f,0);
  Stufe(.065f,.014f,0);Stufe(.071f,.015f,1);Stufe(.077f,.013f,0);
  Stufe(.081f,.009f,0);rolle.Abschluss(n,0,new Vector3(0,.082f,0));
  int k0=rolle.v.Count;rolle.Punkt(new Vector3(0,-.492f,0),.5f,.5f);
  for(int j=0;j<n;j++)rolle.Flaeche(0,(j+1)%n,j,k0);
  werkzeug=Teil("Teigrolle",Hand,rolle,Farbe("Buchenholz",0xCA8A54,.02f,.56f),
                 Farbe("Brandlinie",0x754727),Farbe("Buchenkern",0xA06539));
  Schurz(true);
  Kopfkleid(true);
 }
 protected override void Stoffbewegung(float zeit,bool geht)=>Saum(zeit);
}
internal sealed class G2Lagerkraft:WerkstattTracht {
 public G2Lagerkraft(Gestalt g):base(g){}
 protected override int Profil=>5;
 protected override float Bram=>69;
 protected override float Massstab=>1.054f;
 protected override float Breite=>1.045f;
 protected override float Ruecken=>-1.4f;
 protected override float Takt=>6.3f;
 protected override string Name=>"Lagermeister";
 protected override int Faerben(string n){
  if(n.Contains("Wams_Leinen"))return 0x36575E;
  if(n.Contains("Wams_Moos"))return 0x223D43;
  if(n.Contains("Wams_Krapp"))return 0x583D34;
  if(n.Contains("Wams_Innen"))return 0x3E2C2B;
  if(n.Contains("Tunika_Gewebt"))return 0xBE8747;
  if(n.Contains("Eisen_Moosachat"))return 0xA6B0A8;
  if(n.Contains("Hose"))return 0x282E37;
  if(n.Contains("Stiefel"))return 0x4A2B22;
  if(n.Contains("Sattelleder"))return 0x71492F;
  if(n.Contains("Haar_Licht"))return 0xBEB6A9;
  if(n.Contains("Haar_Schatten"))return 0x4F4846;
  if(n.Contains("Haar")||n.Contains("Braue"))return 0x898077;
  return 0;
 }
 protected override Vector3 Handort(float zeit,bool geht){
  float gang=geht?Sin(zeit*6.4f):0;
  float zeigen=geht?0:Pow(.5f+.5f*Sin(zeit*1.53f),2);
  return new Vector3(.336f-.045f*zeigen,1.27f+.067f*zeigen+.012f*gang,.209f+.063f*zeigen+.031f*gang);
 }
 Transform schluessel;
 protected override void Anlegen(){
  Kopfkleid(false);
  var messing=Farbe("Patiniertes Messing",0xC59854,.74f,.38f);
  var eisen=Farbe("Eisen",0x7C8585,.64f,.43f);
  var leder=Farbe("Leder",0x74452C,.01f,.69f);
  var buegel=new Netz();
  // Senkrechter Griff eines geschlossenen, lederbezogenen Bügels.
  void Halter(float x,float y,float a,float r,int k,bool neu=false){
   buegel.Ring(16,k,t=>new Vector3(x+r*Sin(t)*Cos(a),y-r*Sin(t)*Sin(a),r*Cos(t)),neu);
  }
  Halter(0,-.077f,0,.0056f,0,true);Halter(0,-.066f,0,.012f,0);
  Halter(0,-.058f,0,.01125f,0);Halter(0,.058f,0,.01125f,1);
  Halter(0,.066f,0,.012f,0);Halter(0,.077f,0,.0056f,0);
  for(int j=1;j<=16;j++){
   float t=PI*j/16;
   Halter(.042f*(1-Cos(t)),.077f+.042f*Sin(t),t,.0056f,0);
  }
  Halter(.084f,-.077f,PI,.0056f,0);
  for(int j=1;j<=16;j++){
   float t=PI+PI*j/16;
   Halter(.042f*(1-Cos(t)),-.077f+.042f*Sin(t),t,.0056f,0);
  }
  werkzeug=Teil("Schlüsselbügel",Hand,buegel,messing,leder);
  var bund=new Netz();
  // Die Bärte haben je ein anderes Profil. Der geschlossene Ring jedes
  // Schlüssels greift um die Unterkante des Bügels.
  void Schluessel(int gruppe,float x,float y,float winkel,float tiefe,float laenge,int zaehne){
   var mitte=new Vector3(x,y,tiefe);
   var q=Quaternion.Euler(0,winkel,0);
   Vector3 V(float a,float b,float c)=>mitte+q*new Vector3(a,b,c);
   for(int i=0;i<=24;i++){
    float a=2*PI*i/24;
    bund.Ring(10,gruppe,t=>{
     float r=.023f+.0042f*Cos(t);
     return V(r*Cos(a),r*Sin(a),.0042f*Sin(t));
    },i==0);
   }
   void Stufe(float h,float r,bool neu=false){
    bund.Ring(12,gruppe,t=>V(r*Sin(t),h,r*Cos(t)),neu);
   }
   Stufe(-laenge,.004f,true);Stufe(-laenge+.002f,.007f);
   Stufe(-laenge+.043f,.007f);Stufe(-laenge+.045f,.0095f);Stufe(-laenge+.052f,.0095f);
   Stufe(-laenge+.054f,.006f);Stufe(-.044f,.006f);Stufe(-.041f,.011f);
   Stufe(-.034f,.011f);Stufe(-.030f,.007f);Stufe(-.019f,.004f);
   for(int j=0;j<zaehne;j++){
    float u=.004f+j*.013f-laenge;
    float breite=.024f+.005f*(j%2);
    int s=bund.v.Count;
    foreach(float b in new[]{u,u+.009f}){
     bund.Punkt(V(.003f,b,.0045f),0,0);bund.Punkt(V(breite,b,.0045f),1,0);
     bund.Punkt(V(breite,b,-.0045f),1,1);bund.Punkt(V(.003f,b,-.0045f),0,1);
    }
    for(int k=0;k<4;k++)bund.Steg(gruppe,s+k,s+(k+1)%4,s+4+(k+1)%4,s+4+k);
    bund.Steg(gruppe,s,s+3,s+2,s+1);bund.Steg(gruppe,s+4,s+5,s+6,s+7);
   }
  }
  Schluessel(0,.016f,-.012f,67,.004f,.161f,3);
  Schluessel(1,.042f,-.020f,42,-.002f,.204f,2);
  Schluessel(0,.068f,-.012f,62,.004f,.139f,2);
  schluessel=Teil("Schlüssel",Hand,bund,messing,eisen);
  schluessel.SetParent(werkzeug,false);schluessel.localPosition=Vector3.down*.119f;
 }
 protected override void Stoffbewegung(float zeit,bool geht){
  float s=Ganganteil;
  float v=Lerp(2.4f*Sin(zeit*1.53f),10*Sin(zeit*6.4f-.35f),s);
  schluessel.localRotation=Quaternion.Euler(v,2.1f*Sin(zeit*1.21f),2.6f*Sin(zeit*2.15f));
 }
}
}
