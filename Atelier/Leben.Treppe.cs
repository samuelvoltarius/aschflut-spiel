using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Stufen unter den Füßen und der Unterarm vor dem Gesicht gegen die Gischt.
//   tritt     Höhe der Trittfläche über dem Boden an einem Weltort (y des Orts zählt nicht); null = ebener Boden
//   Tritthub  so weit hebt der Rufer die ganze Person; die Füße setzt diese Datei auf ihre eigene Stufe
//   gischt    0..1: der Arm auf der Seite der Gefahr schützt das Gesicht
public sealed partial class Leben {
 public Func<Vector3,float> tritt;public float gischt;
 public float Tritthub{get;private set;}
 readonly float[] fussHub=new float[2];float hubV,schirm,schirmV;int schirmHand=1;
 void Treppe(Skelett r,float dt){
  if(tritt==null){Tritthub=0;return;}
  float mass=Max(.2f,r.pivot.lossyScale.y);bool neu=dt>=.25f;var ruhe=Min(r.stelle[footL].y,r.stelle[footR].y);
  for(int b=0;b<2;b++){
   var p=r.stelle[b==0?footL:footR];float frei=Weich((p.y-ruhe-.015f)/.05f)*(1-Weich(stand)),soll=0;
   // Der schwingende Fuß sucht schon die nächste Stufe, der stehende bleibt auf seiner.
   for(int i=0;i<4;i++)soll=Max(soll,tritt(r.pivot.TransformPoint(p+Vector3.forward*Lerp(-.03f+.04f*i,.04f+.10f*i,frei))));
   fussHub[b]=neu?soll:MoveTowards(fussHub[b],soll,dt*(soll>fussHub[b]?2.8f:2f));
  }
  // Der Körper steigt gleichmäßig und nie weiter, als das untere Bein reicht.
  // Unter dem Rock eilt das Becken vor, sonst sticht das hohe Schienbein durch die Schürze.
  float ziel=Min(rock?Max(fussHub[0],fussHub[1])-.07f*Clamp01(Abs(fussHub[0]-fussHub[1])/.1f):(fussHub[0]+fussHub[1])*.5f,Min(fussHub[0],fussHub[1])+(rock?.17f:.13f));
  if(neu){Tritthub=ziel;hubV=0;}else{float h=Tritthub;Feder(ref h,ref hubV,ziel,9,dt);Tritthub=h;}
  for(int b=0;b<2;b++){
   int a=b==0?thighL:thighR,c=b==0?calfL:calfR,f=b==0?footL:footR;float d=(fussHub[b]-Tritthub)/mass;if(Abs(d)<.0005f)continue;
   var q=r.drehung[f];var knie=r.stelle[c]+Vector3.forward*.16f;r.Kette(a,c,f,r.stelle[f]+new Vector3(0,d,rock?-.45f*Max(0,d):0),knie,1);r.DreheUm(f,q*Quaternion.Inverse(r.drehung[f]));
  }
 }
 void Gischtarm(Skelett r,float w){
  Feder(ref schirm,ref schirmV,gischt,6.5f,Max(.001f,augDt));float k=Clamp01(schirm)*w;if(k<.004f)return;
  if(gefahr.HasValue&&schirm<.12f)schirmHand=r.pivot.InverseTransformPoint(gefahr.Value).x>=0?1:0;
  int h=schirmHand;if(!Frei(h)||Traegt(h))return;float z=h==0?-1:1;var kopf=r.stelle[r.kopf];var vor=r.drehung[r.kopf]*Vector3.forward;vor.y=0;vor.Normalize();
  // Unterarm quer vor Stirn und Augen, Ellbogen auf Schulterhöhe nach außen, die Augen sehen darunter durch.
  var quer=Vector3.Cross(Vector3.up,vor);var hand=kopf+vor*.265f-quer*(z*.085f)+Vector3.up*(.045f+.012f*Rausch(1.3f,80));
  var e=r.stelle[h==0?oaL:oaR]+vor*.22f+quer*(z*.17f)-Vector3.up*.07f;
  Handziel(r,h,hand,e,k);Handlage(r,h,-70,12,k);Faust(r,h,.35f*k);
 }
}
}
