using UnityEngine;
namespace Aschflut { public partial class Ablauf {
 // Die Schneide des Horns wird aus enger werdenden Querschnitten ausgeschmiedet.
 // Der Lochdorn sitzt auf der flachen, durchbrochenen Gegenseite.
 static void SchmiedeAmboss(NetzHausNetz holz,NetzHausNetz eisen,NetzHausNetz blank,NetzHausNetz russ,float f){
  Vector3 o=new Vector3(1.18f,f,.55f);
  void Q(NetzHausNetz n,Vector3 a,Vector3 b,Vector3 c,Vector3 d,byte ton){
   Vector3 dir=Vector3.Cross(b-a,d-a);
   if(dir.sqrMagnitude>1e-16f)n.Quad(o+a,o+b,o+c,o+d,dir.normalized,NetzGrau(ton));
  }
  Vector3 S(float r,float h,float a)=>new Vector3(Mathf.Cos(a)*r,h,Mathf.Sin(a)*r);
  // Ausgekerbter Holzstock, zwei Bandeisen und einzelne Niete.
  const int ecken=28;
  Vector3 Sockel(int i,float h){
   float a=2*Mathf.PI*i/ecken;
   return S(.228f+.007f*Mathf.Cos(5*a)-.003f*Mathf.Sin(3*a)+.019f*Mathf.Exp(-16*h),h,a);
  }
  for(int i=0;i<ecken;i++){
   Q(holz,Sockel(i,0),Sockel(i,.496f),Sockel(i+1,.496f),Sockel(i+1,0),(byte)(198+35*i%51));
   holz.Dreieck(o+Vector3.up*.496f,o+Sockel(i+1,.496f),o+Sockel(i,.496f),Vector3.up,NetzGrau(219));
  }
  foreach(float he in new[]{.068f,.401f}){
   eisen.Ring(o+Vector3.up*he,.242f,.21f,.043f,24,NetzGrau(192));
   for(int i=0;i<14;i++){
    float a=2*Mathf.PI*i/14;
    blank.KastenRot(o+S(.242f,he+.021f,a),new Vector3(.009f,.013f,.014f),Quaternion.Euler(0,-a*Mathf.Rad2Deg,0),NetzGrau(200));
   }
  }
  // Nichtlineare Taille mit vier auslaufenden, angefasten Füßen.
  Vector3[] Schnitt(float y,float a,float b,float k){
   return new[]{new Vector3(-a+k,y,-b),new Vector3(a-k,y,-b),new Vector3(a,y,-b+k),new Vector3(a,y,b-k),
                new Vector3(a-k,y,b),new Vector3(-a+k,y,b),new Vector3(-a,y,b-k),new Vector3(-a,y,-b+k)};
  }
  void Band(Vector3[] unten,Vector3[] oben,byte ton){
   for(int j=0;j<8;j++){int k=(j+1)%8;Q(eisen,unten[j],oben[j],oben[k],unten[k],(byte)(ton-(j%2)*19));}
  }
  var a0=Schnitt(.494f,.154f,.137f,.022f);
  float[] ys={.505f,.533f,.541f,.558f,.584f,.615f,.651f,.684f,.708f,.734f,.758f,.786f,.804f,.817f,.824f,.861f};
  float[] xs={.161f,.160f,.152f,.136f,.113f,.095f,.087f,.087f,.093f,.108f,.136f,.174f,.200f,.224f,.228f,.228f};
  float[] zs={.141f,.141f,.134f,.108f,.084f,.067f,.059f,.056f,.059f,.064f,.068f,.073f,.078f,.080f,.080f,.080f};
  for(int i=0;i<ys.Length;i++){
   var a1=Schnitt(ys[i],xs[i],zs[i],Mathf.Min(.031f,zs[i]*.32f));
   Band(a0,a1,(byte)(177+Mathf.Abs(8-i)*7));a0=a1;
  }
  for(int j=0;j<8;j++){
    int k=(j+1)%8;eisen.Dreieck(o+a0[j],o+a0[k],o+Vector3.up*.861f,Vector3.up,NetzGrau(215));
  }
  foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1}){
    var d=new Vector3(sx*.138f,.515f,sz*.105f);
    eisen.Kasten(o+d,new Vector3(.069f,.044f,.058f),NetzGrau(190));
    eisen.Kasten(o+new Vector3(sx*.13f,.529f,sz*.148f),new Vector3(.033f,.02f,.091f),NetzGrau(160));
    blank.Zylinder(o+new Vector3(sx*.13f,.494f,sz*.171f),.009f,.051f,8,NetzGrau(234),true);
  }
  // Bahn mit offenem Vierkantloch über einem dunklen Schacht.
  void Platte(float x0,float x1,float z0,float z1){
   blank.Kasten(o+new Vector3((x0+x1)*.5f,.873f,(z0+z1)*.5f),new Vector3(x1-x0,.026f,z1-z0),NetzGrau(233));
  }
  Platte(-.164f,.225f,-.076f,.076f);Platte(-.225f,-.200f,-.076f,.076f);
  Platte(-.200f,-.164f,.018f,.076f);Platte(-.200f,-.164f,-.076f,-.018f);
  russ.Kasten(o+new Vector3(-.182f,.862f,0),new Vector3(.036f,.002f,.036f),NetzGrau(84));
  foreach(int sz in new[]{-1,1})blank.KastenRot(o+new Vector3(0,.881f,.076f*sz),new Vector3(.449f,.008f,.009f),Quaternion.Euler(45,0,0),NetzGrau(211));
  // Konisches Horn, flache Spitze, vierundzwanzig Facetten am Ansatz.
  Vector3 Horn(int i,int j){
   float t=i/12f,a=Mathf.PI*j/12f,r=.0045f+.068f*Mathf.Pow(1-t,1.14f);
   float y=.817f+.040f*t;
   return new Vector3(.172f+.299f*t,y+r*.71f*Mathf.Cos(a),r*Mathf.Sin(a));
  }
  for(int i=0;i<12;i++)for(int j=0;j<24;j++){
    Q(i>5||Mathf.Cos(Mathf.PI*j/12f)>.45f?blank:eisen,Horn(i,j),Horn(i,j+1),Horn(i+1,j+1),Horn(i+1,j),(byte)(198+i*4));
    if(i==11)blank.Dreieck(o+Horn(12,j),o+Horn(12,j+1),o+new Vector3(.471f,.857f,0),Vector3.right,NetzGrau(245));
  }
  // Abgelegtes unverformtes Flacheisen, Zunder und Schlacke am Herd.
  eisen.KastenRot(o+new Vector3(-.066f,.897f,.058f),new Vector3(.037f,.021f,.43f),Quaternion.Euler(0,23,0),NetzGrau(157));
  for(int i=0;i<39;i++){
    float a=2.399963f*i;float r=.189f+.087f*Mathf.Abs(Mathf.Sin(i*.749f));
    var p=S(r,.933f,a)+new Vector3(1.56f,f,1.55f);
    russ.KastenRot(p,new Vector3(.033f,.013f,.025f)*(.25f+Mathf.Abs(Mathf.Sin(i*2.7f))),Quaternion.Euler(8,a*Mathf.Rad2Deg,17),NetzGrau((byte)(80+4*i)));
  }
 }
}}
