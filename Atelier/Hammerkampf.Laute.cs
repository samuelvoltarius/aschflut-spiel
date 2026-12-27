using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace Aschflut {
// Spielhaltung mit der Laute vor dem Körper, bisher nur für den Vorspann. Nutzt Arme und Griff aus Hammerkampf.cs, aber eine eigene Instanz:
// Die Linke umfasst den Hals, die Rechte streicht über die Saiten. Beine und Becken bleiben bei der Grundbewegung.
// Lautenmodell: Ursprung = Griff am Hals, +y zum Wirbelkasten, Decke nach +z, Saiten für die Rechte bei y -0,363 m.
public sealed partial class Hammerkampf {
 static readonly V LautenGriff=new V(-.285f,.070f,.328f);        // vom unteren Brustwirbel (spine_03) aus, im Entwurfsmaß
 static readonly V LautenHals=new V(-.80f,.50f,.24f),LautenDecke=new V(.18f,.10f,1);
 const float Saiten=-.335f,Anschlag=.026f;
 // zeit in Sekunden, eifer 0 = Hand ruht auf der Decke, 1 = spielt. Danach stehen Ort und Lage der Laute im Figurenraum.
 // vor: Meter weiter weg vom Körper, für breitere Brust und dickeres Gewand.
 public void Laute(Skelett s,float zeit,float eifer,float vor=0){
  Binde(s);float lb=(s.stelle[bein[1][1]]-s.stelle[bein[1][0]]).magnitude+(s.stelle[bein[1][2]]-s.stelle[bein[1][1]]).magnitude;mass=lb/Beinlaenge;Fehlt=0;
  // Der Oberkörper wiegt sich im Takt, der Kopf neigt sich zur Laute.
  float takt=zeit*2*PI/1.44f,wiegen=Sin(takt*.5f)*eifer;
  s.DreheUm(s1,Q.Euler(1.5f,1.2f*wiegen,1.1f*wiegen));s.DreheUm(s3,Q.Euler(1.5f,1.6f*wiegen,.8f*wiegen));
  s.DreheUm(hals,Q.Euler(3,-5,0));s.DreheUm(kopf,Q.Euler(4+1.2f*Sin(takt)*eifer,-6,1.5f*wiegen));
  var b=s.drehung[s3]*Q.Inverse(Daten.Q(s.mass.refPose,s3*7+3));
  var a=(b*LautenHals).normalized;var decke=V.ProjectOnPlane(b*LautenDecke,a).normalized;var griff=s.stelle[s3]+b*(LautenGriff*mass+V.forward*vor);
  Ort=griff+V.up*s.hoehe;Lage=Q.LookRotation(decke,a);
  for(int h=0;h<2;h++){int sb=arm[h][0];var hin=(h==0?griff:griff+a*Saiten)-s.stelle[sb];var ist=s.stelle[arm[h][1]]-s.stelle[sb];s.DreheUm(sb,Q.AngleAxis(Min(9,.18f*V.Angle(ist,hin)),V.Cross(ist,hin)));}
  // Die Linke wandert zwischen zwei Lagen am Hals und greift dort um.
  float lage=.030f*SmoothStep(0,1,.5f+.5f*Sin(takt*.25f)*eifer)-.015f;
  Hand(0,griff+a*lage-decke*.008f,a,b*new V(-.30f,-.42f,-.02f),.7f,.12f+.10f*Max(0,Sin(takt))*eifer);
  // Die Rechte: Finger quer zu den Saiten, Handfläche zur Decke, Auf- und Abschlag aus Unterarm und Handgelenk.
  float strich=Sin(takt*2)*(.75f+.25f*Sin(takt*.5f+.7f))*eifer;var quer=V.Cross(a,decke).normalized;if(quer.y>0)quer=-quer;
  var ziel=griff+a*(Saiten+.012f*Sin(takt*.5f)*eifer)+quer*(Anschlag*strich)+decke*(.030f+.006f*Cos(takt*2)*eifer);
  Zupfe(ziel,a,quer,decke,b*new V(.34f,-.30f,-.16f),strich);
 }
 void Zupfe(V ziel,V a,V quer,V decke,V pol,float strich){
  int o=arm[1][1],e=arm[1][2],h=arm[1][3];var f=finger[1];
  // Fingerspitzen am Ziel, die Hand kommt vom unteren Rand der Laute schräg darüber.
  var l=(a*.78f+quer*(.52f+.16f*strich)-decke*.22f).normalized;var innen=V.ProjectOnPlane(-decke,l).normalized;var oben=V.Cross(l,innen).normalized;
  if(V.Dot(oben,-quer)<0)oben=-oben;
  Glieder(o,e,h,ziel-l*.135f*mass-innen*.018f*mass,r.stelle[o]+pol);
  V L=r.stelle[f[3]]-r.stelle[h],K=r.stelle[f[0]]-r.stelle[f[9]];
  var D=Q.LookRotation(l,oben)*Q.Inverse(Q.LookRotation(L,K));var af=(r.stelle[h]-r.stelle[e]).normalized;float dr=DeltaAngle(0,2*Atan2(V.Dot(new V(D.x,D.y,D.z),af),D.w)*Rad2Deg);r.DreheUm(e,Q.AngleAxis(dr*.7f,af));
  L=r.stelle[f[3]]-r.stelle[h];K=r.stelle[f[0]]-r.stelle[f[9]];r.DreheUm(h,Q.LookRotation(l,oben)*Q.Inverse(Q.LookRotation(L,K)));
  L=(r.stelle[f[3]]-r.stelle[h]).normalized;var ach=(r.stelle[f[0]]-r.stelle[f[9]]).normalized;if(V.Dot(V.Cross(ach,L),innen)<0)ach=-ach;
  for(int i=0;i<12;i+=3){
   var ende=Q.Inverse(r.drehung[f[i+1]])*(r.stelle[f[i+2]]-r.stelle[f[i+1]]).normalized;float g=0;
   for(int j=0;j<3;j++){int n=f[i+j];g+=(j==0?20:j==1?26:14)+i*1.3f+5*strich;r.DreheUm(n,Q.FromToRotation(j<2?r.stelle[f[i+j+1]]-r.stelle[n]:r.drehung[n]*ende,Q.AngleAxis(g,ach)*L));}
  }
 }
}
}
