using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Die Stoffbahn hängt am Gürtel. Oberer Bund, Leib und Saum erhalten
// verschiedene Gewichte, gemessen an den Netzen von Wams und Reisegurt.
internal abstract partial class G2Berufstracht {
 Mesh leinen;
 Vector3[] bahn,ausgabe;
 int ruecken1,ruecken2,ruecken3,knieL,knieR,beinL,beinR;
 const int Spalten=33;
 bool mehl;
 protected Material Stoff(string name,int farbe){
  var m=new Material(Daten.Effekt("Figur")){name=Name+" · "+name};farben.Add(m);
  m.SetInt("_Art",54);m.SetFloat("_EigenerHalt",1);m.SetColor("_Farbe",Daten.Farbe(farbe).linear);
  return m;
 }
 protected void Schurz(bool lang,int stoff=-1,int rand=-1,int naht=-1){
  mehl=lang;
  var netz=new Netz();
  var reihen=lang?
   new float[]{1.372f,1.35f,1.341f,1.335f,1.301f,1.265f,1.217f,1.168f,1.122f,1.089f,1.082f,1.058f,1.048f,1.02f,.995f,.98f,.95f,.907f,.86f,.819f,.764f,.704f,.637f,.563f,.542f,.534f,.524f,.515f,.488f,.478f}:
   new float[]{1.024f,1.009f,.999f,.993f,.986f,.979f,.973f,.967f,.948f,.917f,.895f,.877f,.851f,.824f,.79f,.75f,.709f,.688f,.68f,.673f,.661f,.651f,.618f,.608f};
  for(int j=0;j<reihen.Length;j++){
   var y=reihen[j];
   float s=Clamp01((1.04f-y)/(1.04f-reihen[reihen.Length-1]));
   float oben=SmoothStep(0,1,(y-1.07f)/.30f);
   for(int i=0;i<Spalten;i++){
    float u=2f*i/(Spalten-1)-1;
    float x=(lang?.183f-.085f*oben+.027f*s:.155f+.041f*s)*u;
    float hoehe=y-.0055f*Cos(u*4.8f)*s*s;
    // Der Wirtsbund sitzt hinter der Gürtelschnalle. Darunter folgt das
    // Leinen dem ausgestellten Saum der Tunika und den kniewärts offenen Falten.
    float z=lang?
      .188f+.022f*SmoothStep(0,1,(y-1.08f)/.12f)-.025f*s-.063f*u*u*(1-.63f*oben):
      .179f+.060f*SmoothStep(0,1,(1.004f-y)/.036f)-.060f*s-.046f*u*u;
    z+=(.0043f+.007f*s)*Sin(u*14.5f+.42f*s)+.004f*Sin(u*8.9f-.5f);
    netz.Punkt(new Vector3(x,hoehe,z),u,s);
    if(i==0||j==0)continue;
    int a=netz.v.Count-1;
    int farbe=(j==reihen.Length-3||j==reihen.Length-5||lang&&(j==3||j==10||j==12))?2:
              (j==reihen.Length-1||i==1||i==Spalten-1||lang&&j==11)?1:0;
    netz.Steg(farbe,a-Spalten-1,a-1,a,a-Spalten);
   }
  }
  var teil=Teil("Schürze",sk.becken,netz,Stoff("Leinen",stoff>=0?stoff:lang?0xC6BCA3:0xD7BD8D),Stoff("Saum",rand>=0?rand:lang?0xBCA886:0xBD9566),Stoff("Webkante",naht>=0?naht:lang?0x516B77:0x863F34));
  teil.localRotation=Quaternion.Inverse(sk.achsen[sk.becken]);
  leinen=teil.GetComponent<MeshFilter>().sharedMesh;leinen.MarkDynamic();
  leinen.SetUVs(1,netz.v.ConvertAll(p=>new Vector2(p.x,p.y)));
  leinen.SetUVs(2,netz.v.ConvertAll(p=>new Vector2(p.z,0)));
  bahn=netz.v.ToArray();ausgabe=new Vector3[bahn.Length];
  var nr=sk.mass.nr;
  ruecken1=nr["spine_01"];ruecken2=nr["spine_02"];ruecken3=nr["spine_03"];
  knieL=nr["calf_l"];knieR=nr["calf_r"];beinL=nr["thigh_l"];beinR=nr["thigh_r"];
  Saum(0);
 }
 // Umhüllung der Hose im bewegten Beckenraum. Die Vorderkante wird
 // in derselben Höhe wie der betreffende Stoffpunkt abgetastet. Der
 // Abstand nimmt am Knie ab, die schräg stehende Hose wirkt breiter.
 static float Abheben(Vector3 p,Vector3 oben,Vector3 knie,float anteil,float falte){
  float dy=Max(.16f,oben.y-knie.y);
  float u=Clamp01((oben.y-p.y)/dy);
  var mitte=Vector3.LerpUnclamped(oben,knie,u);
  float x=p.x-mitte.x;
  float r=.138f-.050f*SmoothStep(0,1,(u-.39f)/.63f);
  float d=(knie.z-oben.z)/dy;
  float diff=mitte.z+r*Sqrt(1+d*d)-x*x/(3.5f*r)+falte-p.z;
  return anteil*.5f*(diff+Sqrt(.016f*.016f+diff*diff));
 }
 protected void Saum(float zeit){
  var q=Quaternion.Inverse(sk.drehung[sk.becken]);
  var pe=sk.stelle[sk.becken];
  Matrix4x4 Aus(int n){
   var d=q*sk.drehung[n];var nullpunkt=q*(sk.stelle[n]-pe)-d*Daten.V(sk.mass.rest,3*n);
   return Matrix4x4.TRS(nullpunkt,d,Vector3.one);
  }
  var becken=Aus(sk.becken);var a=Aus(ruecken1);var b=Aus(ruecken2);var c=Aus(ruecken3);
  var links=Aus(beinL);var rechts=Aus(beinR);
  var kniel=q*(sk.stelle[knieL]-pe);var knier=q*(sk.stelle[knieR]-pe);
  var hueftl=q*(sk.stelle[beinL]-pe);var hueftr=q*(sk.stelle[beinR]-pe);
  float l=Max(0,kniel.z-.058f);float r=Max(0,knier.z-.058f);
  float wind=Lerp(.0025f,.006f,Ganganteil)*Sin(zeit*2.43f);
  for(int i=0;i<bahn.Length;i++){
   var v=bahn[i];
   float t=SmoothStep(0,1,.5f+v.x*3.1f);
   float lift=Lerp(l,r,t);
   // Der Gürtel teilt die Bewegung zwischen Becken und erstem Rückenwirbel.
   float bund=SmoothStep(0,1,(v.y-.86f)/.18f);
   float brust=SmoothStep(0,1,(v.y-1.036f)/.24f);
   float hoch=SmoothStep(0,1,(v.y-1.114f)/.195f);
   var p=Vector3.Lerp(becken.MultiplyPoint3x4(v),a.MultiplyPoint3x4(v),.62f*bund);
   p=Vector3.Lerp(p,Vector3.Lerp(b.MultiplyPoint3x4(v),c.MultiplyPoint3x4(v),hoch),brust);
   float s=Clamp01((.999f-v.y)/(mehl?.521f:.391f));
   if(s>0){
    var lOrt=links.MultiplyPoint3x4(v);var rOrt=rechts.MultiplyPoint3x4(v);
    var vor=Vector3.Lerp(lOrt,rOrt,t);
    p.x=Lerp(p.x,vor.x,.35f*s);p.y=Lerp(p.y,vor.y,.32f*s);
    p.z=Max(p.z,Lerp(p.z,vor.z,.91f*SmoothStep(0,1,s/.32f)));
    p.z+=s*s*wind;
    p.y+=.38f*s*s*lift*lift;
    // Bei jedem Schritt muss der Stoff BEIDE Schenkel überbrücken.
    // Eine bloß gemischte Stellung fällt in der Mitte ins vorausgehende Bein.
    float auflage=SmoothStep(0,1,(.998f-v.y)/.082f);
    float falte=.006f+.005f*Sin(v.x*92+1.5f*s)+.002f*Cos(v.x*40.5f+s);
    p.z+=Abheben(p,hueftl,kniel,auflage,falte);
    p.z+=Abheben(p,hueftr,knier,auflage,falte);
    // Zwei Millimeter Spiel des Bäckerleinens über der oberen Hose.
    if(mehl)p.z+=.002f*SmoothStep(0,1,(.999f-v.y)/.024f);
   }
   ausgabe[i]=p;
  }
  leinen.vertices=ausgabe;leinen.RecalculateNormals();leinen.RecalculateBounds();
 }
}
}
