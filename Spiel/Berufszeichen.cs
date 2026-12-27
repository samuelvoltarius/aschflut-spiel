using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Wirt, Koch, Wache, Alchemist, Imker und Gerber: Gürtelwerkzeug und Schürze der sechs Berufe, die mit den Bienen und der Gerberei
// ins Netzdorf gekommen sind. Tabellen und Prüfung stehen in Werkzeichen.cs und Werkschurz.cs, die Kopfbedeckungen in Muetzenform.cs.
public sealed partial class Werkzeichen {
 // Wirt: Zinnkrug mit Deckel am Riemen, daneben ein Ring mit drei Schlüsseln.
 static void Wirt(Form f){
  Halter(f,.062f);
  Riemen(f,-.040f,-.03f,-.092f,.0155f);
  f.Dreh(METALL,new V(-.044f,-.205f,.040f),new V(-.044f,-.100f,.040f),t=>t<.08f?.034f:Lerp(.031f,.025f,t)+.0016f*Sin(t*PI*5f),18,12);
  f.Torus(METALL,new V(-.044f,-.196f,.040f),V.up,.0325f,.0024f,18,5);
  f.Dreh(METALL,new V(-.044f,-.100f,.040f),new V(-.044f,-.088f,.040f),t=>Lerp(.027f,.009f,t*t),18,4);
  f.Ellipsoid(MESSING,new V(-.044f,-.084f,.040f),.006f,.006f,.006f,Quaternion.identity,8,6);
  f.Ring(METALL,new V(-.078f,-.148f,.040f),V.right,V.up,.016f,.032f,V.forward,.0036f,16,6);
  f.Torus(MESSING,new V(-.044f,-.150f,.040f),V.up,.0290f,.0018f,18,4);
  Riemen(f,.050f,-.03f,-.056f,.0155f);
  f.Torus(METALL,new V(.050f,-.076f,.020f),V.forward,.0215f,.0020f,18,5);
  float[] neig={-15f,2f,17f},lang={.098f,.122f,.088f};
  for(int i=0;i<3;i++){
   var rot=Quaternion.Euler(0f,0f,neig[i]);var o=new V(.050f+.009f*(i-1),-.096f,.018f+.007f*i);
   int s=i==1?MESSING:METALL;V p(float x,float y)=>o+rot*new V(x,y,0f);
   f.Ring(s,p(0f,-.011f),rot*V.right,rot*V.up,.0085f,.0105f,V.forward,.0021f,12,5);
   f.Faden(s,p(0f,-.021f),p(0f,-lang[i]),.0024f,6);
   f.Quader(s,p(.0065f,-lang[i]+.006f),new V(.0055f,.0032f,.0014f),rot);
   f.Quader(s,p(.0055f,-lang[i]+.016f),new V(.0045f,.0026f,.0014f),rot);
  }
 }

 // Koch: Schöpfkelle, Messer in der Scheide, ein Küchentuch und ein Knoblauchzopf.
 static void Koch(Form f){
  Halter(f,.074f);
  Riemen(f,-.066f,-.03f,-.052f,.0155f);
  f.Torus(METALL,new V(-.066f,-.058f,.020f),V.forward,.0075f,.0018f,10,4);
  f.Dreh(METALL,new V(-.066f,-.200f,.024f),new V(-.066f,-.065f,.020f),t=>Lerp(.0040f,.0030f,t),8,3);
  f.Dreh(METALL,new V(-.066f,-.232f,.032f),new V(-.066f,-.200f,.032f),t=>.027f*Sqrt(Clamp01(1f-(1f-t)*(1f-t)))+.004f,16,7);
  f.Torus(METALL,new V(-.066f,-.201f,.032f),V.up,.0300f,.0018f,16,4);
  Riemen(f,-.018f,-.03f,-.080f,.0155f);
  f.Dreh(LEDER,new V(-.018f,-.112f,.026f),new V(-.018f,-.062f,.026f),t=>.0080f+.0022f*Sin(t*PI),10,5);
  f.Quader(METALL,new V(-.018f,-.114f,.026f),new V(.0100f,.0022f,.0052f),Quaternion.identity);
  f.Platte(LEDER,new[]{new Vector2(-.029f,-.116f),new Vector2(-.007f,-.116f),new Vector2(-.007f,-.196f),new Vector2(-.013f,-.215f),new Vector2(-.027f,-.200f)},.0205f,.0315f);
  Func<float,float,V> tuch=(u,w)=>new V(.034f+(u*2f-1f)*Lerp(.013f,.020f,w),Lerp(-.030f,-.182f+.006f*Sin(u*5f),w),.0175f+.006f*w+.0035f*Sin(u*3f*PI+w*2f));
  f.Gitter(STOFF,8,8,tuch,false,false,false,V.forward);
  f.Gitter(STOFF,8,8,(u,w)=>tuch(u,w)-new V(0f,0f,.0035f),false,false,false,V.back);
  f.Faden(GARN,new V(.070f,-.026f,.0155f),new V(.070f,-.158f,.026f),.0030f,6);
  for(int i=0;i<5;i++){
   float y=-.066f-.022f*i,x=.070f+(i%2==0?-.0085f:.0085f);
   f.Ellipsoid(GARN,new V(x,y,.031f),.0120f,.0105f,.0110f,Quaternion.Euler(0f,0f,i%2==0?24f:-24f),10,6);
   f.Faden(GARN,new V(x,y+.009f,.031f),new V(.070f,y+.018f,.026f),.0024f,5);
  }
 }

 // Wache: Rufhorn am Riemen und ein kurzer, lederumwickelter Knüppel mit Eisenkappe.
 static void Wache(Form f){
  Halter(f,.066f);
  // Horn: Bogen von links oben nach rechts unten, zum Mundstück hin dünn.
  f.Bogenrohr(GARN,new Vector2(.004f,-.082f),.074f,-1.62f,.50f,t=>Lerp(.0052f,.0225f,t*t*.6f+t*.4f),t=>Lerp(.0052f,.0225f,t*t*.6f+t*.4f),.034f,16,20);
  V Ort(float a)=>new V(.004f+.074f*Sin(a),-.082f-.074f*Cos(a),.034f);V Vor(float a)=>new V(Cos(a),Sin(a),0f);
  f.Torus(METALL,Ort(.48f),Vor(.48f),.0225f,.0026f,18,5);
  f.Torus(METALL,Ort(-.45f),Vor(-.45f),.0150f,.0022f,14,5);
  f.Torus(METALL,Ort(-1.35f),Vor(-1.35f),.0070f,.0018f,12,5);
  f.Dreh(METALL,Ort(-1.58f),Ort(-1.80f),t=>Lerp(.0052f,.0078f,t),10,3);
  f.Quader(LEDER,new V(-.034f,-.074f,.0190f),new V(.0045f,.046f,.0022f),Quaternion.Euler(0f,0f,-24f));
  f.Quader(LEDER,new V(.014f,-.080f,.0190f),new V(.0045f,.052f,.0022f),Quaternion.Euler(0f,0f,8f));
  // Knüppel rechts in einer Schlaufe.
  Riemen(f,.074f,-.028f,-.066f,.0155f);f.Quader(LEDER,new V(.066f,-.028f,.0110f),new V(.014f,.0045f,.0030f),Quaternion.identity);
  f.Torus(LEDER,new V(.076f,-.074f,.026f),V.up,.0135f,.0028f,12,5);
  f.Dreh(LEDER,new V(.076f,-.176f,.026f),new V(.076f,-.046f,.026f),t=>.0092f+.0030f*(1f-t)+.0008f*Sin(t*PI*22f),12,24);
  f.Dreh(METALL,new V(.076f,-.212f,.026f),new V(.076f,-.176f,.026f),t=>Lerp(.0105f,.0145f,Sin(t*PI*.5f)),12,4);
  f.Ellipsoid(METALL,new V(.076f,-.044f,.026f),.0098f,.0065f,.0098f,Quaternion.identity,10,6);
 }

 // Alchemist: bauchige Flasche und zwei Phiolen im Lederhalter, dazu ein kleiner Stößel.
 static void Alchemist(Form f){
  Halter(f,.074f);
  Riemen(f,-.045f,-.03f,-.096f,.0155f);
  f.Dreh(STOFF,new V(-.045f,-.215f,.036f),new V(-.045f,-.096f,.036f),t=>t<.62f?.031f*Sqrt(Clamp01(1f-Pow(t/.31f-1f,2f)))+.004f:Lerp(.0095f,.0085f,(t-.62f)/.38f),18,16);
  f.Torus(MESSING,new V(-.045f,-.104f,.036f),V.up,.0100f,.0022f,14,5);
  f.Dreh(MESSING,new V(-.045f,-.096f,.036f),new V(-.045f,-.082f,.036f),t=>Lerp(.0088f,.0062f,t),12,3);
  for(int s=-1;s<=1;s+=2)f.Ring(LEDER,new V(-.045f,-.178f,.036f),(V.right+V.forward*s).normalized,V.up,.0350f,.0400f,(V.right-V.forward*s).normalized,.0020f,18,4);
  // Halter mit zwei Phiolen.
  f.Quader(LEDER,new V(.034f,-.052f,.0165f),new V(.028f,.024f,.0025f),Quaternion.identity);
  f.Quader(LEDER,new V(.034f,-.112f,.0165f),new V(.028f,.042f,.0025f),Quaternion.identity);
  for(int i=0;i<2;i++){
   float x=.020f+.027f*i,tief=i==0?-.172f:-.150f;
   f.Dreh(STOFF,new V(x,tief,.029f),new V(x,-.066f,.029f),t=>t<.1f?Lerp(.004f,.0088f,t/.1f):.0088f,12,8);
   f.Dreh(MESSING,new V(x,-.066f,.029f),new V(x,-.052f,.029f),t=>Lerp(.0098f,.0075f,t),12,2);
   f.Torus(LEDER,new V(x,-.088f,.029f),V.up,.0105f,.0022f,12,4);
   f.Torus(LEDER,new V(x,-.132f,.029f),V.up,.0105f,.0022f,12,4);
  }
  // Stößel aus Messing.
  Riemen(f,.082f,-.028f,-.070f,.0155f);f.Quader(LEDER,new V(.075f,-.028f,.0110f),new V(.012f,.0045f,.0030f),Quaternion.identity);
  f.Dreh(MESSING,new V(.082f,-.186f,.024f),new V(.082f,-.070f,.024f),t=>t<.24f?Lerp(.0085f,.0100f,t/.24f):t>.9f?.0072f:.0046f,12,12);
 }

 // Imker: Rauchkanne mit Tülle und Blasebalg, daneben das breite Entdeckelungsmesser in der Lederscheide.
 static void Imker(Form f){
  Halter(f,.070f);
  Riemen(f,-.036f,-.03f,-.098f,.0155f);
  f.Dreh(METALL,new V(-.036f,-.222f,.042f),new V(-.036f,-.130f,.042f),t=>.0290f+.0012f*(t<.06f||t>.94f?1f:0f),20,10);
  f.Torus(METALL,new V(-.036f,-.162f,.042f),V.up,.0292f,.0018f,20,4);
  // Der Deckel läuft schräg in die Tülle aus.
  f.Gitter(METALL,18,8,(u,w)=>{float al=u*2f*PI,r=Lerp(.0298f,.0080f,Sin(w*PI*.5f));return new V(-.036f-.044f*w*w+r*Cos(al),-.130f+.044f*w+r*.45f*w*Cos(al),.042f+r*Sin(al));},true,false,false,V.up);
  f.Torus(METALL,new V(-.080f,-.0855f,.042f),new V(-.75f,.66f,0f).normalized,.0082f,.0016f,12,4);
  f.Ring(METALL,new V(-.036f,-.104f,.042f),V.right,V.up,.0130f,.0160f,V.forward,.0018f,14,4);
  // Balg rechts an der Kanne, nach unten offen gefächert.
  f.Quader(LEDER,new V(.0015f,-.176f,.042f),new V(.0028f,.040f,.0240f),Quaternion.identity);
  for(int i=0;i<4;i++)f.Quader(LEDER,new V(.0075f+.0052f*i,-.180f-.001f*i,.042f),new V(.0016f,.030f+.002f*i,.0205f-.0025f*(i%2)),Quaternion.Euler(0f,0f,2.5f*i));
  f.Quader(LEDER,new V(.0290f,-.180f,.042f),new V(.0028f,.041f,.0240f),Quaternion.Euler(0f,0f,10f));
  Riemen(f,.066f,-.028f,-.070f,.0155f);
  f.Dreh(LEDER,new V(.066f,-.118f,.024f),new V(.066f,-.058f,.024f),t=>.0085f+.0020f*Sin(t*PI),10,6);
  f.Dreh(METALL,new V(.066f,-.124f,.024f),new V(.066f,-.118f,.024f),t=>.0110f,10,1);
  f.Platte(METALL,new[]{new Vector2(.053f,-.124f),new Vector2(.079f,-.124f),new Vector2(.081f,-.160f),new Vector2(.051f,-.160f)},.0225f,.0255f);
  f.Platte(LEDER,new[]{new Vector2(.049f,-.146f),new Vector2(.083f,-.146f),new Vector2(.084f,-.206f),new Vector2(.075f,-.224f),new Vector2(.057f,-.224f),new Vector2(.048f,-.206f)},.0190f,.0290f);
 }

 // Gerber: gebogenes Schabeisen mit zwei Griffen, darunter ein Stück Haut und eine Rolle Riemenleder.
 static void Gerber(Form f){
  Halter(f,.060f);
  for(int s=-1;s<=1;s+=2)Riemen(f,s*.046f,-.03f,-.066f,.0155f);
  var m=new Vector2(0f,.052f);
  f.Bogenrohr(METALL,m,.140f,-.50f,.50f,t=>.0125f,t=>.0018f,.024f,8,16);
  for(int s=-1;s<=1;s+=2){
   float a0=.50f,a1=.70f;V p(float a)=>new V(m.x+s*.140f*Sin(a),m.y-.140f*Cos(a),.024f);
   f.Dreh(LEDER,p(a0),p(a1)+(p(a1)-p(a0))*.15f,t=>.0088f+.0016f*Sin(t*PI*5f),12,10);
   f.Torus(LEDER,new V(s*.046f,-.076f,.024f),new V(1f,s*.35f,0f).normalized,.0150f,.0026f,12,4);
  }
  // Haut: unregelmäßiger Rand, leicht eingerollt.
  Func<float,float,V> haut=(u,w)=>{float q=u*2f-1f,rand=.030f+.012f*Sin(w*7f+.6f)+.010f*w;
   return new V(-.030f+q*rand,Lerp(-.030f,-.236f+.016f*Abs(q)+.007f*Sin(q*6f),w),.0165f+.0085f*w+.0100f*q*q*w-.0015f*Cos(w*9f));};
  f.Gitter(STOFF,10,12,haut,false,false,false,V.forward);
  f.Gitter(STOFF,10,12,(u,w)=>haut(u,w)-new V(0f,0f,.0035f),false,false,false,V.back);
  // Riemenrolle mit losem Ende.
  f.Quader(LEDER,new V(.048f,-.106f,.0165f),new V(.0045f,.022f,.0020f),Quaternion.identity);
  for(int i=0;i<4;i++)f.Torus(LEDER,new V(.048f,-.150f,.028f),V.forward,.0085f+.0062f*i,.0034f,18,4);
  f.Quader(LEDER,new V(.072f,-.186f,.028f),new V(.0032f,.034f,.0030f),Quaternion.Euler(0f,0f,5f));
 }
}

public sealed partial class Werkschurz {
 // Händler, Schreiber und Wache tragen nur Taschen am Gurt.
 static bool Schuerze(int idx)=>idx!=8&&idx!=9&&idx!=12;

 sealed partial class Bauer {
  // Wirt: breite Geldtasche mit Lederklappe rechts, Zapftasche links, zwei Tuchschlaufen.
  public void Wirt(){
   Rumpf(.085f,BORTEN[10]);Baender();
   Tasche(LEDER,.14f,.72f,.28f,.60f,.4f,.018f,.0025f,0,.5f,LEDER,2,0);
   Tasche(UMSCHLAG,-.56f,-.14f,.34f,.66f,.25f,.010f,.0025f,0,0f,UMSCHLAG,0,OPT_BESATZ);
   Schlaufe(UMSCHLAG,-.80f,.26f,.62f,.034f,.022f,.0025f,false);
   Schlaufe(LEDER,.88f,.30f,.58f,.020f,.014f,.0025f,true);
  }
  // Koch: eine große Mitteltasche, zwei Schlaufen für Tuch und Löffel.
  public void Koch(){
   Rumpf(.10f,BORTEN[11]);Baender();
   Tasche(UMSCHLAG,-.36f,.44f,.36f,.70f,.45f,.012f,.0025f,0,0f,UMSCHLAG,0,OPT_BESATZ);
   Schlaufe(UMSCHLAG,-.68f,.24f,.62f,.040f,.022f,.0025f,false);
   Schlaufe(LEDER,.74f,.26f,.50f,.018f,.012f,.0025f,true);
  }
  // Wache (keine Schürze): Gürteltasche mit Klappe und rotem Streifen, Schlaufe für die Schlüssel.
  public void Wache(){
   Tasche(LEDER,-.74f,-.10f,.14f,1f,.3f,.018f,.0021f,0,.55f,LEDER,2,OPT_RUECKEN);
   Lasche(LEDER,Lerp(-.74f,-.10f,.25f),.16f,.020f,.0021f);
   Lasche(LEDER,Lerp(-.74f,-.10f,.75f),.16f,.020f,.0021f);
   var fb=Fach(-.74f,-.10f,.14f,1f,.3f,.018f,.0021f+.0012f);
   float ab=BORTEN[12][0],br=BORTEN[12][1],hm=(1f-.14f)*k.L;
   f.Gitter(BORTE,8,1,(u,w)=>fb(u,1f-(ab+br*w)/hm),false,false,false,V.forward);
   streifen++;
   Schlaufe(LEDER,.52f,.10f,.78f,.022f,.012f,.0021f,true);
  }
  // Alchemist: vier enge Fächer für Gläser quer über die Mitte, zwei Lederschlaufen.
  public void Alchemist(){
   Rumpf(.07f,BORTEN[13]);Baender();
   Tasche(UMSCHLAG,-.62f,.34f,.30f,.52f,.12f,.011f,.0025f,3,0f,UMSCHLAG,0,OPT_BESATZ);
   Schlaufe(LEDER,.56f,.26f,.52f,.018f,.014f,.0025f,true);
   Schlaufe(LEDER,.78f,.26f,.60f,.018f,.014f,.0025f,true);
  }
  // Imker: zweigeteilte Wabentasche links, kleine Klappentasche rechts, Messerschlaufe.
  public void Imker(){
   Rumpf(.075f,BORTEN[14]);Baender();
   Tasche(UMSCHLAG,-.90f,-.16f,.38f,.76f,.18f,.013f,.0025f,1,0f,UMSCHLAG,0,OPT_BESATZ);
   Tasche(UMSCHLAG,.42f,.84f,.44f,.70f,.35f,.009f,.0025f,0,.5f,LEDER,1,0);
   Schlaufe(LEDER,.16f,.28f,.62f,.022f,.014f,.0025f,true);
  }
  // Gerber: schwere Lederschürze, zwei Taschen übereinander, drei Schlaufen für die Eisen.
  public void Gerber(){
   Rumpf(.055f,BORTEN[15]);Baender();
   Tasche(LEDER,-.74f,-.26f,.22f,.42f,.2f,.008f,.0025f,0,.5f,LEDER,1,0);
   Tasche(LEDER,-.80f,-.20f,.50f,.80f,.3f,.012f,.0025f,0,0f,LEDER,0,OPT_BESATZ);
   Schlaufe(LEDER,.24f,.20f,.34f,.024f,.015f,.0025f,true);
   Schlaufe(LEDER,.48f,.20f,.34f,.024f,.015f,.0025f,true);
   Schlaufe(LEDER,.72f,.20f,.34f,.024f,.015f,.0025f,true);
  }
 }
}
}
