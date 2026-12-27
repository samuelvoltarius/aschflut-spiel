using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wo ein freier Arm im Stehen ruht. Ruecken nur ohne Umhang und Mantel, sonst greift die Hand durch den Stoff.
public enum Armruhe {Haengt,Guertel,Huefte,Ruecken,Bauch,Tasche}
// Eigene Ruhehaltung einer Dorfperson: Standbein, Schrittstellung, Kopfneigung, Schultern, freie Arme. Nur im ruhigen Stand,
// beim Gehen und Arbeiten blendet der Aufrufer sie aus. Rechnet an der Grundfigur, gilt für jeden Körper mit diesen Gelenken.
internal static class Ruhehaltung {
 // Gewicht mit Vorzeichen, mindestens gut die Hälfte: Niemand steht ganz gerade. Ohne Angabe entscheidet der Takt über die Seite.
 internal static float Last(Dorfperson p){float s=p.standbein;return s==0?(FloorToInt(p.takt*10)%2==0?.6f:-.6f):Sign(s)*(.6f+.4f*Min(1,Abs(s)));}
 // Abstand eines Knöchels von der Körpermitte in m, wenn beide Beine gleich tragen. Beleibte stehen etwas weiter, weil sich die Schenkel berühren.
 internal static float Halbstand(Dorfperson p)=>.046f+.032f*p.stand+.012f*Max(0,p.fuelle);
 public static void Beine(Skelett sk,Dorfperson p,float w,float t){
  if(p==null||w<=.001f)return;var nr=sk.mass.nr;int[] f={nr["foot_l"],nr["foot_r"]};var ort=new[]{sk.stelle[f[0]],sk.stelle[f[1]]};var dreh=new[]{sk.drehung[f[0]],sk.drehung[f[1]]};
  // Das Gewicht wandert alle paar Sekunden ein wenig, bleibt aber auf dem Standbein.
  float last=Last(p)*(1+.10f*Sin(t*.37f)),viel=Min(1,Abs(last)),mitte=sk.stelle[sk.becken].x,halb=Halbstand(p),tief=(ort[0].z+ort[1].z)*.5f;
  // Becken über den Standfuß, seine Seite höher; Rumpf und Schultern kippen und drehen dagegen, der Kopf gleicht aus.
  var schub=new Vector3(.62f*halb*last*w,0,0);for(int i=0;i<sk.stelle.Length;i++)sk.stelle[i]+=schub;
  // Die Grundfigur neigt sich im Leerlauf selbst. Deshalb gelten Zielwinkel: Hüfte 6,5 Grad zum Standbein hoch, Schultern 4,5 Grad dagegen.
  float Neigung(string n){var d=sk.stelle[nr[n+"_r"]]-sk.stelle[nr[n+"_l"]];return Atan2(d.y,Abs(d.x))*Rad2Deg;}
  float huefte=(6.5f*last-Neigung("thigh"))*w,oben=(-4.5f*last-Neigung("upperarm"))*w,rumpf=oben-huefte;
  sk.DreheUm(sk.becken,Quaternion.Euler(0,(2.5f*p.schritt+5f*last)*w,huefte));sk.DreheUm(nr["spine_01"],Quaternion.Euler(0,(-1.5f*p.schritt-3f*last)*w,rumpf*.5f));sk.DreheUm(nr["spine_03"],Quaternion.Euler(0,(-p.schritt-5f*last)*w,rumpf*.5f));
  sk.DreheUm(nr["clavicle_r"],Quaternion.Euler(0,0,-7*p.schultern*w));sk.DreheUm(nr["clavicle_l"],Quaternion.Euler(0,0,7*p.schultern*w));
  sk.DreheUm(sk.kopf,Quaternion.Euler(0,(3f*last+p.kopfdreh+5f*Sin(t*.23f+p.takt))*w,-.8f*oben-p.kopfneigung*w));
  var ziel=new Vector3[2];var los=new float[2];
  for(int i=0;i<2;i++){
   int s=i==0?-1:1;los[i]=Max(0,-s*last); // unbelastetes Bein: Fuß etwas vor, weiter außen und nach außen gedreht
   var z=ort[i];z.x=mitte+s*halb*(1+.30f*los[i]);z.z=tief+(ort[i].z-tief)*.35f+s*.075f*p.schritt+.075f*los[i];ziel[i]=Vector3.Lerp(ort[i],z,w);
  }
  // Mit engerem Stand reicht das Bein höher: Becken heben, bis das Standbein fast gestreckt ist.
  int tr=last>0?1:0;string te=tr==0?"_l":"_r";int to=nr["thigh"+te],tk=nr["calf"+te];var ab=sk.stelle[to]-ziel[tr];float lang=((sk.stelle[tk]-sk.stelle[to]).magnitude+(sk.stelle[f[tr]]-sk.stelle[tk]).magnitude)*Lerp(.992f,.997f,viel);
  float hoch=Sqrt(Max(.01f,lang*lang-ab.x*ab.x-ab.z*ab.z))-ab.y;hoch=Clamp(hoch,-.06f,.10f)*w;for(int i=0;i<sk.stelle.Length;i++)sk.stelle[i].y+=hoch;
  for(int i=0;i<2;i++){
   int s=i==0?-1:1;string e=i==0?"_l":"_r";int o=nr["thigh"+e],k=nr["calf"+e];
   sk.Kette(o,k,f[i],ziel[i],(sk.stelle[o]+ziel[i])*.5f+new Vector3(s*.05f*los[i],0,.5f),1);
   // Fußspitzen: Standfuß 6 Grad nach außen, der andere bis 18.
   var zeh=sk.stelle[nr["ball"+e]]-sk.stelle[f[i]];var jetzt=dreh[i]*Quaternion.Inverse(sk.drehung[f[i]])*zeh;float aussen=Atan2(s*jetzt.x,jetzt.z)*Rad2Deg;
   sk.DreheUm(f[i],Quaternion.Euler(0,s*(6+12*los[i]+3*Abs(p.schritt)-aussen)*w,0)*dreh[i]*Quaternion.Inverse(sk.drehung[f[i]]));
  }
 }
 // seite 1 rechts, -1 links. Ziele in der Bindelage, bezogen auf das Becken.
 public static void Arm(Skelett sk,int seite,Armruhe art,float w,float t,Dorfperson p=null){
  if(w<=.001f)return;var nr=sk.mass.nr;string e=seite>0?"_r":"_l";int o=nr["upperarm"+e],u=nr["lowerarm"+e],h=nr["hand"+e];
  Vector3 Ruhe(int j)=>Daten.V(sk.mass.rest,3*j);
  if(art==Armruhe.Haengt){
   // Der Arm am Standbein hängt gerader, der andere lockerer: nie zwei gleiche Arme.
   float eigen=p==null?0:Clamp(p.armlage+(seite*Last(p)>0?-.35f:.35f),-1,1.2f);
   float pendel=.025f*Sin(t*1.13f+(seite>0?.8f:0));
   void Richte(int i,int j,Vector3 ziel,float frei){
    var ist=(sk.stelle[j]-sk.stelle[i]).normalized;ziel.Normalize();float a=Vector3.Angle(ist,ziel);if(a<=frei)return;
    sk.DreheUm(i,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(ist,ziel),w*(1-frei/a)));
   }
   Richte(o,u,new Vector3(seite*(.21f+.07f*eigen),-1,-.03f-.10f*eigen+pendel),3);Richte(u,h,new Vector3(seite*(.05f-.10f*Max(0,eigen)),-1,.24f+.26f*eigen+pendel),4);return;
  }
  Vector3 ort,finger,flach,pol;float atem=.004f*Sin(t*1.9f);
  switch(art){
   case Armruhe.Guertel:ort=new Vector3(.185f,1.115f,.205f);finger=new Vector3(-.62f,-.70f,.10f);flach=new Vector3(-.25f,-.15f,-1);pol=new Vector3(.55f,1.15f,-.10f);break;
   case Armruhe.Huefte:ort=new Vector3(.268f,1.095f,.015f);finger=new Vector3(-.12f,-.42f,.88f);flach=new Vector3(-1,-.1f,-.1f);pol=new Vector3(.75f,1.22f,-.28f);break;
   case Armruhe.Ruecken:ort=new Vector3(.115f,1.055f,-.205f);finger=new Vector3(-.95f,-.22f,-.02f);flach=new Vector3(0,.1f,-1);pol=new Vector3(.52f,1.20f,-.32f);break;
   case Armruhe.Tasche:ort=new Vector3(.232f,1.105f,.165f);finger=new Vector3(-.16f,-.97f,.14f);flach=new Vector3(-.62f,-.05f,-.78f);pol=new Vector3(.60f,1.20f,-.22f);break; // Hand auf der Gürteltasche
   default:ort=new Vector3(.135f,1.175f+.03f*seite,.245f);finger=new Vector3(-.95f,-.22f,.08f);flach=new Vector3(-.05f,-.25f,-1);pol=new Vector3(.50f,1.08f,-.05f);break;
  }
  ort.x*=seite;finger.x*=seite;flach.x*=seite;pol.x*=seite;ort.y+=atem;
  // Ziel am Rumpf festmachen: So bleibt die Hand am Gürtel, wenn sich die Person vorbeugt.
  int rumpf=nr["spine_01"];Vector3 Am(Vector3 q)=>sk.stelle[rumpf]+sk.drehung[rumpf]*(q-Ruhe(rumpf));var r=sk.drehung[rumpf];
  sk.Kette(o,u,h,Am(ort),Am(pol),w);
  var f0=(Ruhe(nr["middle_01"+e])-Ruhe(h)).normalized;var n0=Vector3.Cross(f0,Ruhe(nr["index_01"+e])-Ruhe(nr["pinky_01"+e])).normalized*seite; // Handfläche nach innen
  var hand=Quaternion.Slerp(sk.drehung[h],r*Quaternion.LookRotation(finger,flach)*Quaternion.Inverse(Quaternion.LookRotation(f0,n0)),w);
  var a=(sk.stelle[h]-sk.stelle[u]).normalized;var d=hand*Quaternion.Inverse(sk.drehung[u]);float twist=2*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),a),d.w)*Rad2Deg;
  sk.DreheUm(nr["fore_twist"+e],Quaternion.AngleAxis(.56f*w*DeltaAngle(0,twist),a));sk.DreheUm(h,hand*Quaternion.Inverse(sk.drehung[h]));
 }
}
}
