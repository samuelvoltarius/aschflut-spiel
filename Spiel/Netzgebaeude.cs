using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {public partial class Ablauf {
 // World-space building geometry, shared by every server-confirmed plot.
 // Local front is Unity -Z = map +z. Server supplies the clockwise Y rotation.
 static Vector2 NetzGebaeudeMass(int art)=>art==1?new Vector2(1.70f,1.70f):art==4?new Vector2(3.60f,2.80f):new Vector2(4.20f,4.40f);
 Material NetzBaustoff(params string[] namen){if(welt?.stoff!=null){foreach(var n in namen)foreach(var m in welt.stoff)if(m&&m.name==n)return m;foreach(var m in welt.stoff)if(m)return m;}return null;}
 Transform NetzGebaeudeTeil(Transform parent,string name,PrimitiveType typ,Vector3 position,Vector3 groesse,Material material,Quaternion rotation){
  var o=GameObject.CreatePrimitive(typ);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localRotation=rotation;o.transform.localScale=groesse;var c=o.GetComponent<Collider>();if(c){c.enabled=false;UnityEngine.Object.Destroy(c);}var r=o.GetComponent<Renderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;return o.transform;
 }
 static Color32 NetzGrau(byte hell)=>new Color32(hell,hell,hell,255);
 static void NetzWegpunkt(Transform t,string name,Vector3 pos){var o=Daten.Gruppe(name,t);o.transform.localPosition=pos;}
 // Wall with real rectangular openings: the strips around every hole stay solid.
 void NetzHausWand(NetzHausNetz netz,bool entlangX,float achse,float dicke,float u0,float u1,float y0,float y1,Color32 col,params Vector4[] oeffnungen){
  var schnitte=new List<float>{u0,u1};
  if(oeffnungen!=null)foreach(var o in oeffnungen){
   float a=Mathf.Clamp(o.x-o.y*.5f,u0,u1),b=Mathf.Clamp(o.x+o.y*.5f,u0,u1);
   if(b-a>.002f){schnitte.Add(a);schnitte.Add(b);}
  }
  schnitte.Sort();
  for(int i=0;i<schnitte.Count-1;i++){
   float a=schnitte[i],b=schnitte[i+1];if(b-a<.002f)continue;float mitte=(a+b)*.5f,breite=b-a;
   bool offen=false;Vector4 treffer=default;
   if(oeffnungen!=null)foreach(var o in oeffnungen)if(mitte>o.x-o.y*.5f-.001f&&mitte<o.x+o.y*.5f+.001f){treffer=o;offen=true;break;}
   void Stueck(float ya,float yb){
    if(yb-ya<.002f)return;float hy=(yb-ya)*.5f,ym=(ya+yb)*.5f;
    if(entlangX)netz.Kasten(new Vector3(mitte,ym,achse),new Vector3(breite,yb-ya,dicke),col);
    else netz.Kasten(new Vector3(achse,ym,mitte),new Vector3(dicke,yb-ya,breite),col);
   }
   if(!offen)Stueck(y0,y1);
   else{Stueck(y0,Mathf.Min(treffer.z,y1));Stueck(Mathf.Max(treffer.w,y0),y1);}
  }
 }
 // Closed gable prism with both faces and sloped edges, so no hole remains under the roof.
 void NetzHausGiebel(NetzHausNetz netz,float wx,float wz,float yBase,float firstH,float dicke,Color32 col){
  float vorn=-wz,hinten=wz;
  netz.Dreieck(new Vector3(-wx,yBase,vorn),new Vector3(wx,yBase,vorn),new Vector3(0,yBase+firstH,vorn),Vector3.back,col);
  netz.Dreieck(new Vector3(-wx,yBase,vorn+dicke),new Vector3(wx,yBase,vorn+dicke),new Vector3(0,yBase+firstH,vorn+dicke),Vector3.forward,col);
  netz.Dreieck(new Vector3(-wx,yBase,hinten),new Vector3(wx,yBase,hinten),new Vector3(0,yBase+firstH,hinten),Vector3.forward,col);
  netz.Dreieck(new Vector3(-wx,yBase,hinten-dicke),new Vector3(wx,yBase,hinten-dicke),new Vector3(0,yBase+firstH,hinten-dicke),Vector3.back,col);
  Vector3 nl=new Vector3(-firstH,wx,0).normalized,nr=new Vector3(firstH,wx,0).normalized;
  foreach(float z0 in new[]{vorn,hinten}){
   float z1=z0==vorn?z0+dicke:z0-dicke;
   netz.Quad(new Vector3(-wx,yBase,z0),new Vector3(0,yBase+firstH,z0),new Vector3(0,yBase+firstH,z1),new Vector3(-wx,yBase,z1),nl,col);
   netz.Quad(new Vector3(wx,yBase,z0),new Vector3(0,yBase+firstH,z0),new Vector3(0,yBase+firstH,z1),new Vector3(wx,yBase,z1),nr,col);
  }
 }
 // Gabled roof: thick slabs, overlapping shingle rows, stepped gable edges, ridge cap and bargeboards.
 void NetzHausSatteldach(NetzHausNetz dach,NetzHausNetz schindel,NetzHausNetz holz,float xMitte,float firstY,float spann,float laenge,float winkel,float staerke,float zMitte,Color32 col,Color32 kante){
  float rad=winkel*Mathf.Deg2Rad,cos=Mathf.Cos(rad),sin=Mathf.Sin(rad),tan=sin/cos;
  float drop=spann*tan,slopeLen=spann/cos;Vector3 ridge=new Vector3(xMitte,firstY,zMitte);
  foreach(float s in new[]{-1f,1f}){
   Quaternion q=Quaternion.Euler(0,0,-s*winkel);Vector3 normal=q*Vector3.up;Vector3 down=new Vector3(s*cos,-sin,0);
   Vector3 slab=new Vector3(xMitte+s*spann*.5f,firstY-drop*.5f,zMitte)-normal*(staerke*.5f);
   dach.KastenRot(slab,new Vector3(slopeLen+.06f,staerke,laenge),q,col);
   int reihen=Mathf.Max(4,Mathf.RoundToInt(slopeLen/.32f));float step=slopeLen/reihen;
   for(int r=0;r<reihen;r++){
    float d0=r*step,dLen=step*1.18f;if(r==reihen-1)dLen+=.055f;
    float dM=d0+dLen*.5f,td=.045f;
    Vector3 c=ridge+down*dM+normal*(td*.5f+.004f);
    float zOver=laenge+(r%2==0?.06f:.015f);
    schindel.KastenRot(c,new Vector3(dLen,td,zOver),q,NetzGrau((byte)(r%2==0?240:220)));
   }
   foreach(float ez in new[]{-1f,1f}){
    float zk=zMitte+ez*(laenge*.5f-.025f);
    holz.Balken(new Vector3(xMitte,firstY-.045f,zk),new Vector3(xMitte+s*spann,firstY-drop-.045f,zk),.13f,.065f,kante);
   }
  }
  schindel.Kasten(new Vector3(xMitte,firstY+.055f,zMitte),new Vector3(.22f,.11f,laenge+.06f),NetzGrau(200));
 }
 // Deep window opening with timber lining, cross bars and open board shutters on the outer face.
 void NetzHausFenster(NetzHausNetz holz,NetzHausNetz dunkel,NetzHausNetz laden,NetzHausNetz metall,bool entlangX,float achse,float dicke,float uMitte,float breite,float unten,float oben,float seite){
  float aussen=achse+seite*dicke*.5f;
  void Quader(NetzHausNetz n,float u,float y,float quer,float su,float sy,float sq,Color32 col){
   if(entlangX)n.Kasten(new Vector3(u,y,quer),new Vector3(su,sy,sq),col);
   else n.Kasten(new Vector3(quer,y,u),new Vector3(sq,sy,su),col);
  }
  Quader(holz,uMitte,oben+.045f,achse,breite+.20f,.09f,dicke+.05f,NetzGrau(235));
  Quader(holz,uMitte,unten-.04f,aussen+seite*.045f,breite+.26f,.08f,.24f,NetzGrau(235));
  foreach(float s in new[]{-1f,1f})Quader(holz,uMitte+s*(breite*.5f+.04f),(unten+oben)*.5f,achse,.08f,oben-unten+.10f,dicke+.04f,NetzGrau(230));
  foreach(float s in new[]{-1f,1f})Quader(holz,uMitte+s*(breite*.5f-.013f),(unten+oben)*.5f,achse,.026f,oben-unten,dicke-.02f,NetzGrau(245));
  Quader(holz,uMitte,oben-.013f,achse,breite,.026f,dicke-.02f,NetzGrau(245));
  Quader(holz,uMitte,unten+.013f,achse,breite,.026f,dicke-.02f,NetzGrau(235));
  Quader(dunkel,uMitte,(unten+oben)*.5f,aussen-seite*.055f,.045f,oben-unten,.055f,NetzGrau(220));
  Quader(dunkel,uMitte,(unten+oben)*.5f,aussen-seite*.075f,breite,.045f,.045f,NetzGrau(220));
  float lb=breite*.47f,lh=oben-unten+.05f,ly=(unten+oben)*.5f;
  float quer=aussen+seite*(.0225f+.008f),q2=aussen+seite*.066f;
  foreach(float s in new[]{-1f,1f}){
   float lu=uMitte+s*(breite*.5f+lb*.5f+.045f);
   Quader(laden,lu,ly,quer,lb,lh,.045f,NetzGrau(240));
   Quader(dunkel,lu,unten+.09f,q2,lb*.92f,.055f,.026f,NetzGrau(215));
   Quader(dunkel,lu,oben-.09f,q2,lb*.92f,.055f,.026f,NetzGrau(215));
   if(entlangX)dunkel.Balken(new Vector3(lu-lb*.34f,unten+.12f,q2),new Vector3(lu+lb*.34f,oben-.12f,q2),.045f,.024f,NetzGrau(215));
   else dunkel.Balken(new Vector3(q2,unten+.12f,lu-lb*.34f),new Vector3(q2,oben-.12f,lu+lb*.34f),.045f,.024f,NetzGrau(215),Vector3.right);
   float hu=lu-s*(lb*.5f-.06f);
   Quader(metall,hu,unten+.13f,q2+seite*.012f,lb*.24f,.035f,.016f,NetzGrau(210));
   Quader(metall,hu,oben-.13f,q2+seite*.012f,lb*.24f,.035f,.016f,NetzGrau(210));
  }
 }
 void NetzHausLaterne(Transform t,NetzHausNetz metall,NetzHausNetz licht,Vector3 pos){
  metall.Kasten(pos+new Vector3(0,.17f,0),new Vector3(.20f,.035f,.20f),NetzGrau(215));
  metall.Kasten(pos+new Vector3(0,-.17f,0),new Vector3(.17f,.03f,.17f),NetzGrau(215));
  foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})metall.Kasten(pos+new Vector3(sx*.075f,0,sz*.075f),new Vector3(.018f,.30f,.018f),NetzGrau(210));
  licht.Kasten(pos,new Vector3(.12f,.26f,.12f),NetzGrau(250));
  metall.Kasten(pos+new Vector3(0,.225f,0),new Vector3(.03f,.08f,.03f),NetzGrau(215));
  var lo=Daten.Gruppe("Warme Lichtquelle",t);lo.transform.localPosition=pos;
  var l=lo.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1f,.66f,.36f);l.intensity=3.5f;l.range=4.5f;l.shadows=LightShadows.None;
  this.licht?.Ortlicht(l);Laternen.Melde(l);
 }
 void NetzHausTeller(NetzHausNetz n,float x,float y,float z,float r){
  n.Zylinder(new Vector3(x,y,z),r,.014f,12,NetzGrau(240),true);
  n.Zylinder(new Vector3(x,y+.014f,z),r*.60f,.006f,10,NetzGrau(205),true);
 }
 void NetzHausSchale(NetzHausNetz n,float x,float y,float z,float r){
  n.Kegel(new Vector3(x,y,z),r*.52f,r,.055f,12,NetzGrau(235),false);
  n.Kreis(new Vector3(x,y+.040f,z),r*.80f,12,NetzGrau(180),true);
 }
 void NetzHausBecher(NetzHausNetz n,float x,float y,float z,float r){
  n.Zylinder(new Vector3(x,y,z),r,.078f,9,NetzGrau(235),false);
  n.Kreis(new Vector3(x,y+.058f,z),r*.78f,9,NetzGrau(170),true);
  n.Kasten(new Vector3(x+r*.95f,y+.042f,z),new Vector3(r*.55f,.036f,.026f),NetzGrau(230));
 }
 void NetzHausKanne(NetzHausNetz n,float x,float y,float z){
  n.Kegel(new Vector3(x,y,z),.070f,.056f,.16f,12,NetzGrau(235),true);
  n.Kegel(new Vector3(x,y+.16f,z),.052f,.028f,.075f,10,NetzGrau(225),true);
  n.Kasten(new Vector3(x+.083f,y+.125f,z),new Vector3(.022f,.11f,.03f),NetzGrau(230));
  n.Kasten(new Vector3(x+.058f,y+.185f,z),new Vector3(.06f,.022f,.03f),NetzGrau(230));
 }
 void NetzHausBett(NetzHausNetz holz,NetzHausNetz dunkel,NetzHausNetz leinen,NetzHausNetz decke,NetzHausNetz zweit,bool rechts,float f,float z0,float z1){
  float x=rechts?.76f:-.76f,b=.82f,laenge=z1-z0,zm=(z0+z1)*.5f;
  foreach(float sx in new[]{-1f,1f}){
   holz.Kasten(new Vector3(x+sx*(b*.5f-.045f),f+.17f,z0+.055f),new Vector3(.06f,.34f,.06f),NetzGrau(225));
   dunkel.Kasten(new Vector3(x+sx*(b*.5f-.045f),f+.54f,z1-.055f),new Vector3(.07f,1.02f,.07f),NetzGrau(220));
   dunkel.Kasten(new Vector3(x+sx*(b*.5f-.010f),f+.31f,z0+.055f),new Vector3(.018f,.035f,.035f),NetzGrau(185));
  }
  holz.Kasten(new Vector3(x-b*.5f+.04f,f+.33f,zm),new Vector3(.06f,.12f,laenge-.06f),NetzGrau(235));
  holz.Kasten(new Vector3(x+b*.5f-.04f,f+.33f,zm),new Vector3(.06f,.12f,laenge-.06f),NetzGrau(235));
  holz.Kasten(new Vector3(x,f+.48f,z0+.04f),new Vector3(b-.04f,.34f,.055f),rechts?NetzGrau(235):NetzGrau(215));
  dunkel.Kasten(new Vector3(x,f+.675f,z0+.04f),new Vector3(b+.04f,.055f,.085f),NetzGrau(220));
  holz.Kasten(new Vector3(x,f+.64f,z1-.04f),new Vector3(b-.04f,.66f,.055f),rechts?NetzGrau(220):NetzGrau(240));
  dunkel.Kasten(new Vector3(x,f+.995f,z1-.04f),new Vector3(b+.06f,.065f,.09f),NetzGrau(220));
  dunkel.Kasten(new Vector3(x,f+.39f,zm),new Vector3(b-.10f,.035f,laenge-.12f),NetzGrau(205));
  leinen.Kasten(new Vector3(x,f+.485f,zm+.01f),new Vector3(b-.09f,.15f,laenge-.18f),rechts?NetzGrau(245):NetzGrau(225));
  // Geschwungene Decke über der Matratze, seitlich weich herabhängend.
  float anfang=z0+.08f,ende=Mathf.Min(z1-.40f,z0+1.23f),breit=b+.06f;
  NetzHausStoff(decke,new Vector3(x,f+.610f,anfang),breit,ende-anfang,rechts?1:0);
  NetzHausKissen(leinen,new Vector3(x,f+.605f,z1-.28f),new Vector3(.27f,.085f,.145f));
 }
 void NetzHausKissen(NetzHausNetz n,Vector3 m,Vector3 rad){
  const int ringe=8,segmente=16;
  for(int j=0;j<ringe;j++)for(int i=0;i<segmente;i++){
   float p0=-Mathf.PI*.5f+Mathf.PI*j/ringe,p1=-Mathf.PI*.5f+Mathf.PI*(j+1)/ringe,a0=2*Mathf.PI*i/segmente,a1=2*Mathf.PI*(i+1)/segmente;
   Func<float,float,Vector3> punkt=(p,a)=>m+new Vector3(rad.x*Mathf.Cos(p)*Mathf.Cos(a),rad.y*Mathf.Sin(p),rad.z*Mathf.Cos(p)*Mathf.Sin(a));
   var a=punkt(p0,a0);var b=punkt(p0,a1);var c=punkt(p1,a1);var d=punkt(p1,a0);var normal=Vector3.Cross(d-a,b-a).normalized;if(normal.sqrMagnitude<.01f)normal=Vector3.up;
   n.Quad(a,b,c,d,normal,NetzGrau(238));
  }
 }
 void NetzHausStoff(NetzHausNetz n,Vector3 m,float breite,float laenge,int variante){
  const int nx=12,nz=18;float halbe=breite*.5f;
  Func<float,float,Vector3> punkt=(x,z)=>{float rand=Mathf.Clamp01((Mathf.Abs(x)-.34f)/.10f);float falte=.006f*Mathf.Sin(z*19+x*7+variante)*Mathf.Sin(Mathf.PI*Mathf.Clamp01((z+.05f)/laenge));float drap=.075f*Mathf.SmoothStep(0,1,rand);return m+new Vector3(x,falte-drap,z);};
  for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
   float x0=Mathf.Lerp(-halbe,halbe,i/(float)nx),x1=Mathf.Lerp(-halbe,halbe,(i+1)/(float)nx),z0=laenge*j/nz,z1=laenge*(j+1)/nz;
   Vector3 a=punkt(x0,z0),b=punkt(x1,z0),c=punkt(x1,z1),d=punkt(x0,z1);Vector3 normal=Vector3.Cross(d-a,b-a).normalized;n.Quad(a,b,c,d,normal,NetzGrau(235));
  }
  foreach(float side in new[]{-1f,1f})for(int j=0;j<nz;j++){float z0=laenge*j/nz,z1=laenge*(j+1)/nz;var a=punkt(side*halbe,z0);var b=punkt(side*halbe,z1);n.Quad(a,b,b-Vector3.up*.10f,a-Vector3.up*.10f,Vector3.right*side,NetzGrau(220));}
  for(int i=0;i<nx;i++){float x0=Mathf.Lerp(-halbe,halbe,i/(float)nx),x1=Mathf.Lerp(-halbe,halbe,(i+1)/(float)nx);var a=punkt(x0,0);var b=punkt(x1,0);n.Quad(a,b,b-Vector3.up*.09f,a-Vector3.up*.09f,Vector3.back,NetzGrau(225));}

 }
 float NetzErde(Quaternion q,Vector2 punkt,float boden,float lx,float lz){Vector3 d=q*new Vector3(lx,0,lz);return fahrt.g.GrundHoehe(punkt+new Vector2(d.x,-d.z))-boden;}
 // Stacked split firewood on a stone plinth that reaches below the surrounding terrain.
 void NetzHausHolzstoss(NetzHausNetz stein,NetzHausNetz holz,NetzHausNetz dunkel,Quaternion q,Vector2 punkt,float boden,float f,float hx,float hz,float seite){
  float xc=seite*(hx+.23f),minE=0f;
  foreach(float x in new[]{seite*(hx+.03f),seite*(hx+.44f)})foreach(float z in new[]{.03f,.65f,1.27f})minE=Mathf.Min(minE,NetzErde(q,punkt,boden,x,z));
  float unten=Mathf.Min(0f,minE-.06f);
  stein.Kasten(new Vector3(xc,(f+unten)*.5f,.65f),new Vector3(.42f,f-unten,1.36f),NetzGrau(200));
  for(int r=0;r<6;r++)for(int i=0;i<10;i++){
   float z=.08f+(r%2)*.035f+i*.126f,y=f+.057f+r*.113f;
   holz.KastenRot(new Vector3(xc,y,z),new Vector3(.34f,.105f,.112f),Quaternion.Euler((r%2==0?3f:-3f)*((i%3)-1),0,0),NetzGrau((byte)(195+((r*7+i*11)%45))));
  }
  dunkel.Kasten(new Vector3(xc,f+.39f,.02f),new Vector3(.08f,.78f,.08f),NetzGrau(210));
  dunkel.Kasten(new Vector3(xc,f+.39f,1.32f),new Vector3(.08f,.78f,.08f),NetzGrau(210));
 }
 void NetzHausHofkiste(NetzHausNetz stein,NetzHausNetz holz,NetzHausNetz dunkel,NetzHausNetz metall,Quaternion q,Vector2 punkt,float boden,float f,float hx){
  float xc=-(hx+.23f),zc=-.20f,minE=0f;
  foreach(float x in new[]{-(hx+.02f),-(hx+.44f)})foreach(float z in new[]{-.62f,.22f})minE=Mathf.Min(minE,NetzErde(q,punkt,boden,x,z));
  float unten=Mathf.Min(0f,minE-.06f);
  stein.Kasten(new Vector3(xc,(f+unten)*.5f,zc),new Vector3(.42f,f-unten,.84f),NetzGrau(200));
  holz.Kasten(new Vector3(xc,f+.28f,zc),new Vector3(.36f,.52f,.74f),NetzGrau(225));
  dunkel.Kasten(new Vector3(xc,f+.57f,zc),new Vector3(.40f,.06f,.78f),NetzGrau(220));
  metall.Kasten(new Vector3(xc,f+.30f,zc-.20f),new Vector3(.385f,.04f,.05f),NetzGrau(210));
  metall.Kasten(new Vector3(xc,f+.30f,zc+.20f),new Vector3(.385f,.04f,.05f),NetzGrau(210));
  metall.Kasten(new Vector3(xc+.185f,f+.50f,zc),new Vector3(.025f,.09f,.07f),NetzGrau(220));
 }
 GameObject NetzGebaeude(int art,Vector2 punkt,int winkel,float geliefert,Transform parent,bool solo=false,bool stock=false){
  Vector2 mass=NetzGebaeudeMass(art);float hx=mass.x*.5f,hz=mass.y*.5f;Quaternion q=Quaternion.Euler(0,winkel,0);float min=float.PositiveInfinity,max=float.NegativeInfinity;
  for(int ix=-2;ix<=2;ix++)for(int iz=-2;iz<=2;iz++){
   Vector3 d=q*new Vector3(ix*hx*.5f,0,iz*hz*.5f);float h=solo?fahrt.g.GrundHoehe(punkt+new Vector2(d.x,-d.z)):fahrt.g.Hoehe(punkt+new Vector2(d.x,-d.z));
   min=Mathf.Min(min,h);max=Mathf.Max(max,h);
  }
  // Old messages lack a floor field (zero); reconstruct it from the same sampled terrain.
  float boden=geliefert==0?max+.08f:geliefert;
  // Floor and paving stay safely above the visible terrain even on uneven plots.
  float f=Mathf.Max(0f,max-boden+.05f);
  float fund=Mathf.Max(.15f,boden-min+.08f);
  var root=Daten.Gruppe("Netzgebäude",parent);var t=root.transform;t.SetPositionAndRotation(new Vector3(punkt.x,boden,-punkt.y),q);
  var bestand=root.AddComponent<NetzhausDetail>();var p=NetzHausFarben(bestand,art);
  var anker=Daten.Gruppe("Bodenanker",t);anker.transform.localPosition=Vector3.zero;
  if(art==1){
   var stein=new NetzHausNetz(.55f);var holz=new NetzHausNetz(.8f,true);var dunkel=new NetzHausNetz(.7f,true);var dach=new NetzHausNetz(.55f);var schindel=new NetzHausNetz(.6f);var metall=new NetzHausNetz(.5f);var leinen=new NetzHausNetz(.6f);var wasser=new NetzHausNetz(.4f);
   stein.Zylinder(new Vector3(0,-fund,0),.84f,fund+f,16,NetzGrau(205),true,false);
   stein.Ring(new Vector3(0,f,0),.82f,.56f,.80f,16,NetzGrau(232));
   stein.Ring(new Vector3(0,f+.80f,0),.845f,.52f,.10f,16,NetzGrau(248));
   wasser.Zylinder(new Vector3(0,f+.10f,0),.562f,.20f,14,NetzGrau(220),true,false);
   foreach(float sx in new[]{-1f,1f}){
    float px=sx*.72f;
    dunkel.Kasten(new Vector3(px,f+1.65f,0),new Vector3(.14f,1.50f,.14f),NetzGrau(225));
    foreach(float sz in new[]{-1f,1f})dunkel.Balken(new Vector3(px,f+2.12f,0),new Vector3(px,f+2.38f,sz*.34f),.07f,.07f,NetzGrau(215),Vector3.right);
    dunkel.Kasten(new Vector3(px,f+2.44f,0),new Vector3(.13f,.13f,1.35f),NetzGrau(220));
   }
   dunkel.Kasten(new Vector3(0,f+2.34f,0),new Vector3(1.60f,.13f,.13f),NetzGrau(220));
   var antrieb=Daten.Gruppe("Antrieb",t).transform;
   antrieb.localPosition=Vector3.up*f;
   var welle=Daten.Gruppe("Brunnenwelle",antrieb).transform;
   welle.localPosition=Vector3.up*1.78f;
   var achse=new NetzHausNetz(.58f,true);var kurbel=new NetzHausNetz(.69f);
   achse.Balken(new Vector3(-.46f,0,0),new Vector3(.46f,0,0),.17f,.17f,NetzGrau(225));
   kurbel.Kasten(new Vector3(-.30f,0,0),new Vector3(.04f,.19f,.19f),NetzGrau(215));
   kurbel.Kasten(new Vector3(.30f,0,0),new Vector3(.04f,.19f,.19f),NetzGrau(215));
   kurbel.Balken(new Vector3(-.80f,0,0),new Vector3(1.02f,0,0),.05f,.05f,NetzGrau(215));
   kurbel.Balken(new Vector3(1.02f,0,0),new Vector3(1.02f,-.24f,.12f),.045f,.045f,NetzGrau(225));
   achse.Balken(new Vector3(1.02f,-.24f,.12f),new Vector3(1.22f,-.24f,.12f),.047f,.047f,NetzGrau(238));
   NetzHausWurf(bestand,welle,"Wickelholz",achse,p.holzDunkel);
   NetzHausWurf(bestand,welle,"Kurbel",kurbel,p.metall);
   bestand.winde=new Wasserwinde(antrieb,p.holz,p.metall,p.leinen,p.wasser);bestand.welle=welle;
   float gwinkel=Mathf.Atan2(.52f,1.04f)*Mathf.Rad2Deg;
   NetzHausSatteldach(dach,schindel,dunkel,0f,f+2.92f,1.04f,1.84f,gwinkel,.10f,0f,NetzGrau(238),NetzGrau(210));
   NetzHausWurf(bestand,t,"Netzhaus · Brunnenstein",stein,p.stein);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnenholz",holz,p.holz);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnengerüst",dunkel,p.holzDunkel);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnendach",dach,p.dach);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnenschindeln",schindel,p.schindel);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnenmetall",metall,p.metall);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnenseil",leinen,p.leinen);
   NetzHausWurf(bestand,t,"Netzhaus · Brunnenwasser",wasser,p.wasser,false);
   return root;
  }
  if(art==4){
   var stein=new NetzHausNetz(.55f);var holz=new NetzHausNetz(.8f,true);var dunkel=new NetzHausNetz(.7f,true);var hell=new NetzHausNetz(.65f,true);var metall=new NetzHausNetz(.5f);var tuch=new NetzHausNetz(.35f);var tuchHell=new NetzHausNetz(.35f);var licht=new NetzHausNetz(1f);
   stein.Kasten(new Vector3(0,(f-fund)*.5f,0),new Vector3(2*(hx-.03f),fund+f,2*(hz-.03f)),NetzGrau(215));
   float[] px={-1.64f,1.64f,-1.64f,1.64f,-.55f,.55f},pz={-1.21f,-1.21f,1.21f,1.21f,1.21f,1.21f};
   for(int i=0;i<px.Length;i++){
    float x=px[i],z=pz[i];
    stein.Kasten(new Vector3(x,f+.09f,z),new Vector3(.29f,.18f,.29f),NetzGrau(235));
    holz.Kasten(new Vector3(x,f+1.21f,z),new Vector3(.15f,2.42f,.15f),NetzGrau(222));
   }
   dunkel.Kasten(new Vector3(0,f+2.455f,-1.21f),new Vector3(3.44f,.14f,.16f),NetzGrau(220));
   dunkel.Kasten(new Vector3(0,f+2.455f,1.21f),new Vector3(3.44f,.14f,.16f),NetzGrau(220));
   foreach(float sx in new[]{-1f,1f})dunkel.Kasten(new Vector3(sx*1.64f,f+2.455f,0),new Vector3(.16f,.14f,2.26f),NetzGrau(220));
   foreach(float sz in new[]{-1f,1f})foreach(float sx in new[]{-1f,1f}){
    dunkel.Balken(new Vector3(sx*1.60f,f+2.04f,sz*1.21f),new Vector3(sx*1.12f,f+2.40f,sz*1.21f),.075f,.075f,NetzGrau(215));
    dunkel.Balken(new Vector3(sx*1.64f,f+2.04f,sz*1.19f),new Vector3(sx*1.64f,f+2.40f,sz*.72f),.075f,.075f,NetzGrau(215),Vector3.right);
   }
   dunkel.Kasten(new Vector3(0,f+.48f,.42f),new Vector3(2.78f,.60f,.05f),NetzGrau(185));
   for(int i=0;i<6;i++){float bx=-1.16f+i*.46f;hell.Kasten(new Vector3(bx,f+.48f,.382f),new Vector3(.42f,.62f,.045f),NetzGrau((byte)(225+(i%2)*12)));}
   dunkel.Kasten(new Vector3(0,f+.80f,.385f),new Vector3(2.86f,.18f,.10f),NetzGrau(215));
   hell.Kasten(new Vector3(0,f+.875f,.65f),new Vector3(2.96f,.09f,.62f),NetzGrau(240));
   foreach(float sx in new[]{-1f,1f})dunkel.Kasten(new Vector3(sx*1.30f,f+.42f,.65f),new Vector3(.11f,.84f,.50f),NetzGrau(215));
   foreach(float sx in new[]{-1f,1f})dunkel.Kasten(new Vector3(sx*1.22f,f+1.01f,1.14f),new Vector3(.07f,2.02f,.26f),NetzGrau(215));
   foreach(float sy in new[]{.82f,1.32f,1.82f})hell.Kasten(new Vector3(0,f+sy,1.14f),new Vector3(2.44f,.05f,.28f),NetzGrau(232));
   float first=f+3.055f,traufe=f+2.50f,zRand=1.56f;
   Vector3 P(float x,float t,float seite){float z=seite*zRand*t;float y=first+(traufe-first)*t-4f*.045f*t*(1f-t);return new Vector3(x,y,z);}
   float xLinks=-1.94f,xBreite=.485f;
   for(int k=0;k<8;k++){
    var nz=(k%2==0)?tuch:tuchHell;float xa=xLinks+k*xBreite,xb=xa+xBreite;
    foreach(float s in new[]{-1f,1f}){
     for(int j=0;j<4;j++){
      float t0=j*.25f,t1=(j+1)*.25f;
      nz.Quad(P(xa,t0,s),P(xb,t0,s),P(xb,t1,s),P(xa,t1,s),new Vector3(0,1f,s*.35f).normalized,NetzGrau((byte)(j==0?250:232)));
     }
     nz.Quad(new Vector3(xa,traufe+.01f,s*zRand),new Vector3(xb,traufe+.01f,s*zRand),new Vector3(xb,traufe-.18f,s*zRand),new Vector3(xa,traufe-.18f,s*zRand),s*Vector3.forward,NetzGrau(225));
    }
   }
   dunkel.Kasten(new Vector3(0,f+3.045f,0),new Vector3(3.90f,.075f,.09f),NetzGrau(215));
   foreach(float s in new[]{-1f,1f})dunkel.Kasten(new Vector3(0,f+2.48f,s*1.50f),new Vector3(3.90f,.07f,.07f),NetzGrau(220));
   foreach(float rx in new[]{-1.86f,-.93f,0f,.93f,1.86f})foreach(float s in new[]{-1f,1f})
    dunkel.Balken(new Vector3(rx,f+3.00f,0),new Vector3(rx,f+2.445f,s*1.50f),.07f,.065f,NetzGrau(215),Vector3.up);
   metall.Kasten(new Vector3(.95f,f+2.985f,0),new Vector3(.025f,.13f,.025f),NetzGrau(215));
   NetzHausLaterne(t,metall,licht,new Vector3(.95f,f+2.78f,0));
   NetzHausWurf(bestand,t,"Netzhaus · Marktpflaster",stein,p.stein);
   NetzHausWurf(bestand,t,"Netzhaus · Marktholz",holz,p.holz);
   NetzHausWurf(bestand,t,"Netzhaus · Markttragwerk",dunkel,p.holzDunkel);
   NetzHausWurf(bestand,t,"Netzhaus · Markttheke",hell,p.holzHell);
   NetzHausWurf(bestand,t,"Netzhaus · Marktmetall",metall,p.metall);
   NetzHausWurf(bestand,t,"Netzhaus · Markttuch rot",tuch,p.tuch);
   NetzHausWurf(bestand,t,"Netzhaus · Markttuch hell",tuchHell,p.tuchHell);
   NetzHausWurf(bestand,t,"Netzhaus · Marktlicht",licht,p.licht,false);
   var auslage=Daten.Gruppe("Marktauslage",t).transform;
   auslage.localPosition=new Vector3(0,f+.92f,.65f);
   bestand.korb=new Marktkorb(auslage,fahrt.Auslagenstoff());
   return root;
  }
  {
  bool werk=art==3;float sockelH=werk?1.02f:.68f;const float traufeH=2.72f,firstH=1.38f;
  float wx=hx-.02f,wz=hz-.02f,yBase=f+sockelH,yTraufe=f+traufeH,hub=stock?NetzStockHoehe:0,yDach=yTraufe+hub,firstY=yDach+firstH;
  var stein=new NetzHausNetz(.55f);var putz=new NetzHausNetz(.5f);var holz=new NetzHausNetz(.8f,true);var dunkel=new NetzHausNetz(.7f,true);var hell=new NetzHausNetz(.65f,true);
  var dach=new NetzHausNetz(.55f);var schindel=new NetzHausNetz(.6f);var metall=new NetzHausNetz(.5f);var laden=new NetzHausNetz(.7f);var licht=new NetzHausNetz(1f);var glut=new NetzHausNetz(1f);
  var leinen=new NetzHausNetz(.6f);var deckeA=new NetzHausNetz(.6f);var deckeB=new NetzHausNetz(.6f);var geschirr=new NetzHausNetz(1f);var wasser=new NetzHausNetz(.4f);
  stein.Kasten(new Vector3(0,(-fund+f-.08f)*.5f,0),new Vector3(2*(hx-.03f),fund+f-.08f,2*(hz-.03f)),NetzGrau(200));
  if(werk)stein.Kasten(new Vector3(0,f-.05f,0),new Vector3(2*(hx-.02f),.10f,2*(hz-.02f)),NetzGrau(232));
  else hell.Kasten(new Vector3(0,f-.05f,0),new Vector3(2*(hx-.02f),.10f,2*(hz-.02f)),NetzGrau(235));
  // Eigenes Modell für die Hülle: Fundament, Boden, Zugang und Einrichtung baut weiter dieser Code.
  // Die alte Hülle bleibt ungezeichnet stehen, weil Sichtlinie.cs ihre Netze braucht.
  bool eigen=art==0&&Dinge.Da("wohnhaus");
  if(eigen){NetzHausWurf(bestand,t,"Netzhaus · Fundament",stein,p.stein);NetzHausWurf(bestand,t,"Netzhaus · Fußboden",hell,p.holzHell);stein=new NetzHausNetz(.55f);hell=new NetzHausNetz(.65f,true);}
  var tuerO=new Vector4(0f,1.0f,f,f+2.10f);
  var frontO=new[]{tuerO,new Vector4(-1.28f,.56f,f+1.12f,f+2.02f),new Vector4(1.28f,.56f,f+1.12f,f+2.02f)};
  var seiteO=new[]{new Vector4(-.45f,.64f,f+1.12f,f+2.02f)};
  NetzHausWand(stein,true,-hz+.095f,.19f,-hx,hx,f,f+sockelH,NetzGrau(232),tuerO);
  NetzHausWand(stein,true,hz-.095f,.19f,-hx,hx,f,f+sockelH,NetzGrau(232));
  foreach(float s in new[]{-1f,1f})NetzHausWand(stein,false,s*(hx-.095f),.19f,-hz+.19f,hz-.19f,f,f+sockelH,NetzGrau(232));
  var wandNetz=putz;Color32 wandCol=werk?NetzGrau(228):NetzGrau(246);
  NetzHausWand(wandNetz,true,-wz+.08f,.16f,-wx,wx,yBase,yTraufe,wandCol,frontO);
  NetzHausWand(wandNetz,true,wz-.08f,.16f,-wx,wx,yBase,yTraufe,wandCol);
  foreach(float s in new[]{-1f,1f})NetzHausWand(wandNetz,false,s*(wx-.08f),.16f,-wz+.16f,wz-.16f,yBase,yTraufe,wandCol,seiteO);
  if(stock)NetzHausStock(wandNetz,holz,dunkel,hell,laden,metall,wx,wz,yTraufe,wandCol);
  NetzHausGiebel(wandNetz,wx,wz,yDach,firstH,.16f,wandCol);
  // Timber frame: corner posts, sill and top plates, studs and gable braces.
  foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
   dunkel.Kasten(new Vector3(sx*(wx-.06f),(yBase+yTraufe)*.5f,sz*(wz-.06f)),new Vector3(.16f,yTraufe-yBase-.18f,.16f),NetzGrau(220));
  dunkel.Kasten(new Vector3(0,yBase+.05f,-wz-.025f),new Vector3(2*wx+.06f,.10f,.07f),NetzGrau(218));
  dunkel.Kasten(new Vector3(0,yBase+.05f,wz+.025f),new Vector3(2*wx+.06f,.10f,.07f),NetzGrau(218));
  dunkel.Kasten(new Vector3(0,yTraufe-.05f,-wz-.025f),new Vector3(2*wx+.06f,.10f,.07f),NetzGrau(218));
  dunkel.Kasten(new Vector3(0,yTraufe-.05f,wz+.025f),new Vector3(2*wx+.06f,.10f,.07f),NetzGrau(218));
  foreach(float sx in new[]{-1f,1f}){
   dunkel.Kasten(new Vector3(sx*(wx+.025f),yBase+.05f,0),new Vector3(.07f,.10f,2*(wz-.12f)),NetzGrau(218));
   dunkel.Kasten(new Vector3(sx*(wx+.025f),yTraufe-.05f,0),new Vector3(.07f,.10f,2*(wz-.12f)),NetzGrau(218));
   dunkel.Balken(new Vector3(sx*(wx+.035f),yBase+.18f,1.72f),new Vector3(sx*(wx+.035f),yTraufe-.18f,.55f),.11f,.06f,NetzGrau(212),Vector3.right);
  }
  foreach(float sx in new[]{-1f,1f}){
   dunkel.Kasten(new Vector3(sx*.625f,(yBase+yTraufe)*.5f,-wz-.02f),new Vector3(.07f,yTraufe-yBase-.22f,.07f),NetzGrau(220));
   dunkel.Kasten(new Vector3(sx*.72f,(yBase+yTraufe)*.5f,wz+.02f),new Vector3(.12f,yTraufe-yBase-.22f,.07f),NetzGrau(220));
  }
  dunkel.Kasten(new Vector3(0,(f+2.16f+yTraufe)*.5f,-wz-.02f),new Vector3(.12f,yTraufe-f-2.16f,.07f),NetzGrau(220));
  foreach(float sz in new[]{-1f,1f}){
   float zk=sz*(wz+.025f),half=wx*.55f;
   dunkel.Kasten(new Vector3(0,yDach+.05f,zk),new Vector3(2*wx+.10f,.12f,.07f),NetzGrau(215));
   // Getrennte Rahmenstücke stoßen aneinander statt deckungsgleich zu kreuzen.
   float quer=yDach+firstH*.45f,unten=yDach+.115f,oben=firstY-.10f;
   dunkel.Kasten(new Vector3(0,(unten+quer-.055f)*.5f,zk),new Vector3(.12f,quer-.055f-unten,.07f),NetzGrau(220));
   dunkel.Kasten(new Vector3(0,(quer+.055f+oben)*.5f,zk),new Vector3(.12f,oben-quer-.055f,.07f),NetzGrau(220));
   dunkel.Kasten(new Vector3(0,quer,zk),new Vector3(2*half,.10f,.065f),NetzGrau(220));
  }
  // Windows with true wall depth and shutters.
  NetzHausFenster(holz,dunkel,laden,metall,true,-wz+.08f,.16f,-1.28f,.56f,f+1.12f,f+2.02f,-1f);
  NetzHausFenster(holz,dunkel,laden,metall,true,-wz+.08f,.16f,1.28f,.56f,f+1.12f,f+2.02f,-1f);
  NetzHausFenster(holz,dunkel,laden,metall,false,-(wx-.08f),.16f,-.45f,.64f,f+1.12f,f+2.02f,-1f);
  NetzHausFenster(holz,dunkel,laden,metall,false,wx-.08f,.16f,-.45f,.64f,f+1.12f,f+2.02f,1f);
  // Door frame leaves the full 1 x 2.10 m opening walkable.
  foreach(float sx in new[]{-1f,1f})dunkel.Kasten(new Vector3(sx*.545f,f+1.09f,-hz+.08f),new Vector3(.09f,2.18f,.23f),NetzGrau(215));
  dunkel.Kasten(new Vector3(0,f+2.175f,-hz+.08f),new Vector3(1.30f,.15f,.25f),NetzGrau(215));
  // Geöffneter Türflügel liegt seitlich vor der Fassade; 1 m Durchgang bleibt frei.
  float tuerX=.585f,tuerZ=-hz-.48f;
  holz.Kasten(new Vector3(tuerX,f+1.04f,tuerZ),new Vector3(.055f,2.04f,.88f),NetzGrau(220));
  foreach(float yy in new[]{.30f,1.70f})dunkel.Kasten(new Vector3(tuerX-.035f,f+yy,tuerZ),new Vector3(.025f,.075f,.81f),NetzGrau(210));
  foreach(float yy in new[]{.26f,1.76f})metall.Kasten(new Vector3(tuerX-.052f,f+yy,-hz-.10f),new Vector3(.03f,.12f,.10f),NetzGrau(220));
  metall.Kasten(new Vector3(tuerX-.06f,f+1.03f,-hz-.78f),new Vector3(.035f,.09f,.055f),NetzGrau(235));
  metall.Kasten(new Vector3(tuerX-.085f,f+1.05f,-hz-.79f),new Vector3(.07f,.025f,.12f),NetzGrau(230));
  var marke=Daten.Gruppe("Türmitte",t);marke.transform.localPosition=new Vector3(0,2.10f*.5f,-hz);
  float dachwinkel=Mathf.Atan2(firstH,wx)*Mathf.Rad2Deg,dachSpanne=wx+.30f,dachLaenge=2*(wz+.34f);
  NetzHausSatteldach(dach,schindel,dunkel,0f,firstY,dachSpanne,dachLaenge,dachwinkel,.12f,0f,NetzGrau(238),NetzGrau(210));
  int nurSicht=t.childCount;
  if(eigen){
   NetzHausWurf(bestand,t,"Netzhaus · Stein",stein,p.stein);NetzHausWurf(bestand,t,"Netzhaus · Putz",putz,p.putz);NetzHausWurf(bestand,t,"Netzhaus · Holz",holz,p.holz);NetzHausWurf(bestand,t,"Netzhaus · Holztragwerk",dunkel,p.holzDunkel);
   NetzHausWurf(bestand,t,"Netzhaus · Dach",dach,p.dach);NetzHausWurf(bestand,t,"Netzhaus · Schindeln",schindel,p.schindel);NetzHausWurf(bestand,t,"Netzhaus · Läden",laden,p.laden);
   for(int i=nurSicht;i<t.childCount;i++)t.GetChild(i).GetComponent<Renderer>().forceRenderingOff=true;
   stein=new NetzHausNetz(.55f);putz=new NetzHausNetz(.5f);holz=new NetzHausNetz(.8f,true);dunkel=new NetzHausNetz(.7f,true);dach=new NetzHausNetz(.55f);schindel=new NetzHausNetz(.6f);laden=new NetzHausNetz(.7f);metall=new NetzHausNetz(.5f);
  }
  int abInnen=t.childCount;
  // Three tie beams span the room, one carries the warm lantern.
  foreach(float bz in new[]{-1.05f,0f,1.05f})dunkel.Kasten(new Vector3(0,f+traufeH-.12f,bz),new Vector3(2*(wx-.15f),.14f,.14f),NetzGrau(220));
  // Freitragende Tritte mit gerader Oberkante und seitlichen Wangen. Jede Stufe
  // ist am lokalen Boden abgestützt und die Vorderkante springt sichtbar vor.
  var rampNetz=new NetzHausNetz(.85f);int rampStufen=8;float zHinten=-hz+.02f,zVorn=-hz-2.22f;
  float aussenErde=float.NegativeInfinity;
  foreach(float xx in new[]{-.54f,0f,.54f})aussenErde=Mathf.Max(aussenErde,NetzErde(q,punkt,boden,xx,zVorn));
  var hoehe=new float[rampStufen+1];
  for(int i=0;i<=rampStufen;i++){
   float u=i/(float)rampStufen,z=Mathf.Lerp(zHinten,zVorn,u);float erde=float.NegativeInfinity;
   foreach(float xx in new[]{-.54f,0f,.54f})erde=Mathf.Max(erde,NetzErde(q,punkt,boden,xx,z)+.025f);
   hoehe[i]=i==0?f:Mathf.Max(Mathf.Lerp(f,aussenErde+.04f,u),erde);
  }
  for(int i=0;i<rampStufen;i++){
   float z0=Mathf.Lerp(zHinten,zVorn,i/(float)rampStufen),z1=Mathf.Lerp(zHinten,zVorn,(i+1)/(float)rampStufen),tiefe=z0-z1;
   for(int b=0;b<5;b++){float x=(b-2)*.22f;rampNetz.Kasten(new Vector3(x,hoehe[i]-.045f,(z0+z1)*.5f-.025f),new Vector3(.213f,.09f,tiefe+.05f),NetzGrau((byte)(215+(b%3)*7)));}
   float erde=NetzErde(q,punkt,boden,0f,z1);float bodenStufe=Mathf.Min(hoehe[i]-.09f,erde-.025f);
   if(hoehe[i]-.09f-bodenStufe>.015f)rampNetz.Kasten(new Vector3(0,(hoehe[i]-.09f+bodenStufe)*.5f,z1+.025f),new Vector3(1.08f,hoehe[i]-.09f-bodenStufe,.05f),NetzGrau(195));
  }
  foreach(float side in new[]{-1f,1f})rampNetz.Balken(new Vector3(side*.59f,hoehe[0]-.10f,zHinten),new Vector3(side*.59f,hoehe[rampStufen]-.10f,zVorn),.12f,.16f,NetzGrau(205),Vector3.up);
  if(werk){
   // Workshop: stone floor, side workbench, stump anvil and back forge; no beds.
   var wasserNetz=wasser;
   foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})dunkel.Kasten(new Vector3(-1.56f+sx*.25f,f+.45f,.62f+sz*.68f),new Vector3(.09f,.90f,.09f),NetzGrau(215));
   holz.Kasten(new Vector3(-1.56f,f+.855f,.62f),new Vector3(.64f,.09f,1.56f),NetzGrau(225));
   holz.Kasten(new Vector3(-1.56f,f+.32f,.62f),new Vector3(.52f,.045f,1.40f),NetzGrau(215));
   dunkel.Kasten(new Vector3(-1.84f,f+.52f,.62f),new Vector3(.06f,.60f,1.44f),NetzGrau(205));
   metall.Kasten(new Vector3(-1.19f,f+.86f,.12f),new Vector3(.12f,.10f,.18f),NetzGrau(220));
   metall.Kasten(new Vector3(-1.13f,f+.76f,.14f),new Vector3(.035f,.30f,.035f),NetzGrau(210));
   hell.Kasten(new Vector3(-1.56f,f+.925f,.25f),new Vector3(.045f,.045f,.32f),NetzGrau(230));
   metall.Kasten(new Vector3(-1.56f,f+.935f,.09f),new Vector3(.14f,.065f,.065f),NetzGrau(225));
   metall.KastenRot(new Vector3(-1.56f,f+.92f,.82f),new Vector3(.03f,.02f,.38f),Quaternion.Euler(0,12,0),NetzGrau(215));
   metall.KastenRot(new Vector3(-1.56f,f+.92f,.82f),new Vector3(.03f,.02f,.38f),Quaternion.Euler(0,-12,0),NetzGrau(225));
   metall.Kasten(new Vector3(-1.62f,f+.92f,1.14f),new Vector3(.10f,.035f,.40f),NetzGrau(220));
   metall.Kasten(new Vector3(-1.62f,f+.955f,1.14f),new Vector3(.09f,.03f,.36f),NetzGrau(210));
   var blank=new NetzHausNetz(1.7f);var russ=new NetzHausNetz(2.07f);
   var gescheuert=NetzHausKopie(bestand,p.putz,"Werk · blanker Stahl",new Color(.78f,.87f,.95f),metall:.71f,rauh:.28f);
   var schlacke=NetzHausKopie(bestand,p.stein,"Werk · Schlacke",new Color(.10f,.078f,.069f),metall:.14f,rauh:.95f);
   SchmiedeAmboss(holz,metall,blank,russ,f);
   NetzHausWurf(bestand,t,"Werk · geschliffene Bahn",blank,gescheuert);
   NetzHausWurf(bestand,t,"Werk · Zunder",russ,schlacke);
   stein.Kasten(new Vector3(1.56f,f+.43f,1.55f),new Vector3(.62f,.86f,.86f),NetzGrau(222));
   stein.Kasten(new Vector3(1.56f,f+.89f,1.55f),new Vector3(.68f,.08f,.92f),NetzGrau(242));
   metall.Ring(new Vector3(1.56f,f+.928f,1.55f),.216f,.188f,.021f,24,NetzGrau(147));
   // Schornstein über einer offenen Haube, Kohlen und Mundrohr bleiben frei.
   stein.Kasten(new Vector3(1.56f,f+2.79f+hub*.5f,1.58f),new Vector3(.40f,1.30f+hub,.50f),NetzGrau(220));
   metall.Kegel(new Vector3(1.56f,f+1.80f,1.55f),.39f,.245f,.39f,10,NetzGrau(200),false);
   metall.Ring(new Vector3(1.56f,f+1.79f,1.55f),.403f,.384f,.045f,10,NetzGrau(235));
   var esseAnker=Daten.Gruppe("Glutbett",t).transform;
   esseAnker.localPosition=new Vector3(1.56f,f+.93f,1.55f);
   bestand.esse=new Werkesse(esseAnker,p.holz,p.metall,p.glut);
   var lichtpunkt=Daten.Gruppe("Schmiedeglut",esseAnker).transform;lichtpunkt.localPosition=new Vector3(-.055f,.196f,-.11f);
   var lohe=lichtpunkt.gameObject.AddComponent<Light>();lohe.type=LightType.Point;lohe.range=2.65f;
   lohe.color=new Color(1,.288f,.048f);lohe.intensity=2.75f;lohe.shadows=LightShadows.None;
   bestand.glutlicht=lohe;this.licht?.Ortlicht(lohe);
   stein.Kasten(new Vector3(1.56f,f+3.48f+hub,1.58f),new Vector3(.54f,.10f,.64f),NetzGrau(245));
   dunkel.Kasten(new Vector3(1.56f,f+3.55f+hub,1.58f),new Vector3(.24f,.06f,.28f),NetzGrau(160));
   metall.Kasten(new Vector3(1.56f,f+.44f,1.108f),new Vector3(.36f,.28f,.03f),NetzGrau(150));
   for(int g=-4;g<=4;g++){
    glut.Kasten(new Vector3(1.56f+.03f*g,f+.404f,1.09f),new Vector3(.011f,.076f-.004f*Mathf.Abs(g),.008f),NetzGrau((byte)(141+(g*g*29)%87)));
   }
   metall.Kasten(new Vector3(1.56f,f+.354f,1.082f),new Vector3(.32f,.022f,.033f),NetzGrau(194));
   metall.Kasten(new Vector3(1.56f,f+.452f,1.082f),new Vector3(.32f,.022f,.033f),NetzGrau(194));
   holz.Kegel(new Vector3(1.62f,f,.80f),.145f,.17f,.40f,10,NetzGrau(220),false);
   metall.Ring(new Vector3(1.62f,f+.05f,.80f),.165f,.150f,.04f,10,NetzGrau(215));
   metall.Ring(new Vector3(1.62f,f+.29f,.80f),.178f,.163f,.04f,10,NetzGrau(215));
   wasserNetz.Kreis(new Vector3(1.62f,f+.402f,.80f),.158f,10,NetzGrau(215),true);
   dunkel.Kasten(new Vector3(1.885f,f+1.60f,-1.05f),new Vector3(.07f,.14f,.80f),NetzGrau(215));
   foreach(float hz2 in new[]{-1.35f,-1.05f,-.75f}){
    metall.Kasten(new Vector3(1.84f,f+1.60f,hz2),new Vector3(.03f,.11f,.035f),NetzGrau(210));
    metall.Kasten(new Vector3(1.79f,f+1.555f,hz2),new Vector3(.10f,.03f,.035f),NetzGrau(215));
    metall.Kasten(new Vector3(1.745f,f+1.58f,hz2),new Vector3(.028f,.06f,.035f),NetzGrau(220));
   }
   metall.Kasten(new Vector3(-.92f,f+2.455f,0),new Vector3(.025f,.17f,.025f),NetzGrau(215));
   NetzHausHolzstoss(stein,holz,dunkel,q,punkt,boden,f,hx,hz,-1f);
   NetzHausLaterne(t,metall,licht,new Vector3(-.92f,f+2.19f,0));
   NetzWegpunkt(t,"Raummitte",new Vector3(0,f,0));
   NetzWegpunkt(t,"Werkbank",new Vector3(-1.24f,f,.62f));
   NetzWegpunkt(t,"Amboss",new Vector3(1.18f,f,.55f));
   NetzWegpunkt(t,"Esse",new Vector3(1.56f,f,1.55f));
   NetzHausWurf(bestand,t,"Netzhaus · Stein",stein,p.stein);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattkalk",putz,p.putz);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattplanken",hell,p.holzHell);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattholz",holz,p.holz);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstatttragwerk",dunkel,p.holzDunkel);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattdach",dach,p.dach);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattschindeln",schindel,p.schindel);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattmetall",metall,p.metall);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattläden",laden,p.laden);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattlicht",licht,p.licht,false);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattglut",glut,p.glut,false);
   NetzHausWurf(bestand,t,"Netzhaus · Werkstattwasser",wasserNetz,p.wasser,false);
   NetzHausWurf(bestand,t,"Netzhaus · Türzugang",rampNetz,p.holzHell);
   return root;
  }
  // Dwelling (house and farmstead): beds at x = +/-0.76 m, free central aisle, table, chest and hearth.
  float zBett0=.12f,zBett1=wz-.16f;
  NetzHausBett(holz,dunkel,leinen,deckeB,leinen,false,f,zBett0,zBett1);
  if(!solo)NetzHausBett(holz,dunkel,leinen,deckeA,deckeB,true,f,zBett0,zBett1);
  // Rückwand: asymmetrische Hakenleiste mit Beutel und ein kleines Regal
  // vor einer begrenzten, unregelmäßigen freiliegenden Lehmziegelstelle.
  float rueck=wz-.18f;
  dunkel.Kasten(new Vector3(-1.07f,f+1.68f,rueck-.025f),new Vector3(.88f,.09f,.055f),NetzGrau(218));
  foreach(float xh in new[]{-1.37f,-1.07f,-.79f}){metall.Kasten(new Vector3(xh,f+1.59f,rueck-.065f),new Vector3(.035f,.15f,.045f),NetzGrau(220));metall.Kasten(new Vector3(xh,f+1.535f,rueck-.095f),new Vector3(.035f,.035f,.09f),NetzGrau(220));}
  holz.Kasten(new Vector3(-1.34f,f+1.39f,rueck-.10f),new Vector3(.18f,.27f,.08f),NetzGrau(205));
  for(int reihe=0;reihe<3;reihe++)for(int k=0;k<4;k++){float x=.35f+k*.245f+(reihe%2)*.10f;dach.Kasten(new Vector3(x,f+1.30f+reihe*.105f,rueck-.008f),new Vector3(.22f,.085f,.016f),NetzGrau((byte)(205+(k*7+reihe*9)%30)));}
  dunkel.Kasten(new Vector3(.80f,f+1.51f,rueck-.13f),new Vector3(1.05f,.07f,.26f),NetzGrau(220));
  dach.Kegel(new Vector3(.48f,f+1.55f,rueck-.13f),.085f,.07f,.16f,10,NetzGrau(220),true);
  dach.Kegel(new Vector3(1.04f,f+1.55f,rueck-.13f),.065f,.08f,.12f,10,NetzGrau(205),true);

  var weg=Daten.Gruppe("Fußweg",t);weg.transform.localPosition=Vector3.zero;
  NetzWegpunkt(weg.transform,"Tür",new Vector3(0,f,-hz+.10f));
  NetzWegpunkt(weg.transform,"Raummitte",new Vector3(0,f,0));
  NetzWegpunkt(weg.transform,"BettLinks",new Vector3(-.76f,f,zBett0));
  if(!solo)NetzWegpunkt(weg.transform,"BettRechts",new Vector3(.76f,f,zBett0));
  // Table with dishes and a stool beside the left wall, clear of the aisle.
  holz.Kasten(new Vector3(-1.58f,f+.735f,-1.0f),new Vector3(.62f,.07f,.95f),NetzGrau(238));
  foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})dunkel.Kasten(new Vector3(-1.58f+sx*.25f,f+.35f,-1.0f+sz*.40f),new Vector3(.07f,.70f,.07f),NetzGrau(215));
  dunkel.Kasten(new Vector3(-1.58f,f+.18f,-1.0f),new Vector3(.05f,.05f,.80f),NetzGrau(210));
  holz.Zylinder(new Vector3(-1.14f,f+.42f,-1.0f),.17f,.045f,10,NetzGrau(230),true,false);
  foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})dunkel.Kasten(new Vector3(-1.14f+sx*.11f,f+.21f,-1.0f+sz*.11f),new Vector3(.045f,.42f,.045f),NetzGrau(210));
  float tisch=f+.772f;
  NetzHausTeller(geschirr,-1.62f,tisch,-1.22f,.105f);NetzHausTeller(geschirr,-1.52f,tisch,-.82f,.10f);
  NetzHausSchale(geschirr,-1.44f,tisch,-1.22f,.075f);NetzHausSchale(geschirr,-1.66f,tisch,-.80f,.07f);
  NetzHausBecher(geschirr,-1.42f,tisch,-.96f,.042f);NetzHausBecher(geschirr,-1.70f,tisch,-1.02f,.04f);
  NetzHausKanne(geschirr,-1.76f,tisch,-1.38f);
  // Chest between right bed and right wall, with iron straps and lock.
  foreach(float sz in new[]{-1f,1f})dunkel.Kasten(new Vector3(1.56f+sz*.19f,f+.03f,.72f),new Vector3(.065f,.06f,.88f),NetzGrau(210));
  holz.Kasten(new Vector3(1.56f,f+.28f,.72f),new Vector3(.54f,.44f,.88f),NetzGrau(228));
  dunkel.Kasten(new Vector3(1.56f,f+.525f,.72f),new Vector3(.59f,.07f,.93f),NetzGrau(220));
  foreach(float bz in new[]{.44f,1.00f}){
   metall.Kasten(new Vector3(1.56f,f+.565f,bz),new Vector3(.61f,.022f,.055f),NetzGrau(210));
   metall.Kasten(new Vector3(1.285f,f+.30f,bz),new Vector3(.025f,.50f,.055f),NetzGrau(210));
  }
  metall.Kasten(new Vector3(1.272f,f+.47f,.72f),new Vector3(.03f,.10f,.075f),NetzGrau(220));
  NetzWegpunkt(t,"Kiste",new Vector3(1.56f,f,.72f));
  // Wall rail with three iron hooks.
  dunkel.Kasten(new Vector3(1.885f,f+1.60f,-.25f),new Vector3(.07f,.14f,.62f),NetzGrau(220));
  foreach(float hz2 in new[]{-.45f,-.25f,-.05f}){
   metall.Kasten(new Vector3(1.84f,f+1.60f,hz2),new Vector3(.03f,.11f,.035f),NetzGrau(210));
   metall.Kasten(new Vector3(1.79f,f+1.555f,hz2),new Vector3(.10f,.03f,.035f),NetzGrau(215));
   metall.Kasten(new Vector3(1.745f,f+1.58f,hz2),new Vector3(.028f,.06f,.035f),NetzGrau(220));
  }
  NetzWegpunkt(t,"Wandhaken",new Vector3(1.885f,f+1.60f,-.25f));
  // Stone hearth with glowing embers and a real warm point light in the hanging lantern.
  stein.Kasten(new Vector3(1.56f,f+.31f,-1.15f),new Vector3(.62f,.62f,.86f),NetzGrau(225));
  stein.Kasten(new Vector3(1.56f,f+.655f,-1.15f),new Vector3(.68f,.09f,.92f),NetzGrau(242));
  stein.Kasten(new Vector3(1.56f,f+2.03f+hub*.5f,-1.17f),new Vector3(.42f,2.76f+hub,.52f),NetzGrau(222));
  stein.Kasten(new Vector3(1.56f,f+3.45f+hub,-1.17f),new Vector3(.54f,.10f,.64f),NetzGrau(245));
  dunkel.Kasten(new Vector3(1.56f,f+3.52f+hub,-1.17f),new Vector3(.24f,.06f,.28f),NetzGrau(160));
  metall.Kasten(new Vector3(1.56f,f+.36f,-1.588f),new Vector3(.40f,.30f,.028f),NetzGrau(150));
  glut.Kasten(new Vector3(1.56f,f+.295f,-1.606f),new Vector3(.30f,.09f,.022f),NetzGrau(240));
  dunkel.KastenRot(new Vector3(1.56f,f+.365f,-1.62f),new Vector3(.30f,.055f,.06f),Quaternion.Euler(0,0,8),NetzGrau(170));
  dunkel.KastenRot(new Vector3(1.55f,f+.40f,-1.635f),new Vector3(.27f,.05f,.055f),Quaternion.Euler(0,0,-11),NetzGrau(150));
  metall.Kasten(new Vector3(.92f,f+2.455f,0),new Vector3(.025f,.17f,.025f),NetzGrau(215));
  NetzHausLaterne(t,metall,licht,new Vector3(.92f,f+2.19f,0));
  if(eigen){
   NetzHausWurf(bestand,t,"Netzhaus · Herd",stein,p.stein);NetzHausWurf(bestand,t,"Netzhaus · Holz",holz,p.holz);NetzHausWurf(bestand,t,"Netzhaus · Holztragwerk",dunkel,p.holzDunkel);NetzHausWurf(bestand,t,"Netzhaus · Innenziegel",dach,p.dach);
   NetzHausWurf(bestand,t,"Netzhaus · Metall",metall,p.metall);NetzHausWurf(bestand,t,"Netzhaus · Leinen",leinen,p.leinen);NetzHausWurf(bestand,t,"Netzhaus · Decke warm",deckeB,p.deckeB);NetzHausWurf(bestand,t,"Netzhaus · Decke blau",deckeA,p.deckeA);
   NetzHausWurf(bestand,t,"Netzhaus · Geschirr",geschirr,p.geschirr);NetzHausWurf(bestand,t,"Netzhaus · Licht",licht,p.licht,false);NetzHausWurf(bestand,t,"Netzhaus · Glut",glut,p.glut,false);
   var innen=new List<Renderer>();for(int i=abInnen;i<t.childCount;i++){var r=t.GetChild(i).GetComponent<Renderer>();if(r)innen.Add(r);}
   var haus=Dinge.Setze("wohnhaus",t,0,true,innen.ToArray());haus.transform.localPosition=Vector3.up*f;
   stein=new NetzHausNetz(.55f);holz=new NetzHausNetz(.8f,true);dunkel=new NetzHausNetz(.7f,true);dach=metall=leinen=deckeA=deckeB=geschirr=licht=glut=null;
  }
  // Outside woodpile, and for the farmstead an additional closed feed chest.
  NetzHausHolzstoss(stein,holz,dunkel,q,punkt,boden,f,hx,hz,1f);
  if(art==2)NetzHausHofkiste(stein,holz,dunkel,metall,q,punkt,boden,f,hx);
  NetzHausWurf(bestand,t,"Netzhaus · Stein",stein,p.stein);
  NetzHausWurf(bestand,t,"Netzhaus · Putz",putz,p.putz);
  NetzHausWurf(bestand,t,"Netzhaus · Holz",holz,p.holz);
  NetzHausWurf(bestand,t,"Netzhaus · Holztragwerk",dunkel,p.holzDunkel);
  NetzHausWurf(bestand,t,"Netzhaus · Dielen",hell,p.holzHell);
  NetzHausWurf(bestand,t,"Netzhaus · Dach",dach,p.dach);
  NetzHausWurf(bestand,t,"Netzhaus · Schindeln",schindel,p.schindel);
  NetzHausWurf(bestand,t,"Netzhaus · Metall",metall,p.metall);
  NetzHausWurf(bestand,t,"Netzhaus · Läden",laden,p.laden);
  NetzHausWurf(bestand,t,"Netzhaus · Leinen",leinen,p.leinen);
  NetzHausWurf(bestand,t,"Netzhaus · Decke warm",deckeB,p.deckeB);
  NetzHausWurf(bestand,t,"Netzhaus · Decke blau",deckeA,p.deckeA);
  NetzHausWurf(bestand,t,"Netzhaus · Geschirr",geschirr,p.geschirr);
  NetzHausWurf(bestand,t,"Netzhaus · Licht",licht,p.licht,false);
  NetzHausWurf(bestand,t,"Netzhaus · Glut",glut,p.glut,false);
  NetzHausWurf(bestand,t,"Netzhaus · Türzugang",rampNetz,p.holzHell);
  return root;
  }
 }
}}
