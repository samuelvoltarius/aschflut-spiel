using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O162: Reden mit beiden Händen und verschränkte Arme für die Dorfleute, aus den freien Bewegungen (Atelier/Freibewegung.cs).
// Jede Person beginnt versetzt und bewegt sich in eigenem Tempo. Solange die Bewegung läuft, stehen die Füße fest.
// Wer Stab oder Werkzeug hält, redet nur mit der linken Hand und verschränkt die Arme nicht.
internal sealed class Freiruhe {
 public const string Reden="frei_idle-talking",Arme="frei_idle-foldarms";
 public static bool Aus;             // Proben: heutige Fassung zeigen
 public static string Zeige;         // Proben: "arme" oder "reden" sofort und dauernd
 float rede,arme,redeV,uhr,warten=-1,zeitR,zeitA,tempo;bool zu;uint saat;
 public bool Redet; // für Leute ohne eigene Regung (Leben), gesetzt von DorfmannBild
 public float Gewicht=>Max(rede,arme);public float ArmeGewicht=>arme;
 float Zufall(){saat^=saat<<13;saat^=saat>>17;saat^=saat<<5;return (saat&0xffffff)/16777216f;}
 public void Tick(Skelett r,Dorfperson p,float versatz,bool ruht,bool leer,float dt){
  if(tempo==0){saat=2166136261;foreach(char c in p?.id??"")saat=(saat^c)*16777619;saat^=(uint)(versatz*977)+1;for(int i=0;i<4;i++)Zufall();tempo=.90f+.20f*Zufall();zeitR=9*Zufall();zeitA=7*Zufall();warten=5+32*Zufall();}
  bool sprung=dt>.25f;var l=r.leben;ruht&=!Aus&&(l==null||l.Angst<.12f&&l.Stufe<2)&&r.Frei(Reden)&&r.Frei(Arme)&&r.pivot.up.y>.8f;
  bool redet=ruht&&(Zeige==null?l!=null?l.rede==1:Redet:Zeige=="reden");
  uhr+=Min(dt,.25f);
  if(!ruht||redet||!leer){zu=false;if(warten<4)warten=4+9*Zufall();}
  else if(Zeige!=null)zu=Zeige=="arme";
  else if((warten-=Min(dt,.25f))<=0){zu=!zu;warten=zu?9+14*Zufall():24+38*Zufall();}
  // Zum Reden heben sich die Hände erst nach einem Augenblick, in Gefahr fallen sie sofort.
  redeV=redet?redeV+Min(dt,.25f):0;float schnell=ruht?1:3.5f;
  rede=sprung?(redet?1:0):MoveTowards(rede,redet&&redeV>.15f&&arme<.35f?1:0,dt*schnell/.7f);arme=sprung?(zu?1:0):MoveTowards(arme,zu&&rede<.35f?1:0,dt*schnell/1.1f);
  zeitR+=Min(dt,.25f)*tempo;zeitA+=Min(dt,.25f)*tempo;
  if(Gewicht>0||schritt[0]<1||schritt[1]<1)Fuesse(r,ruht&&Gewicht>0,sprung,dt);else fest=false;
  if(rede>0)r.FreiMische(Reden,zeitR,SmoothStep(0,1,rede),leer?SmoothStep(0,1,rede):0);
  // Erst legt sich der rechte Arm an, dann der linke darüber.
  if(arme>0)r.FreiMische(Arme,zeitA,SmoothStep(0,1,arme*1.45f-.45f),SmoothStep(0,1,arme*1.45f));
 }
 // ---- Füße: Anker in der Welt. Zieht der Stand zu weit weg (Drehung, Ende der Bewegung), setzt die Person einen Fuß nach dem anderen um.
 bool fest;readonly Vector3[] anker=new Vector3[2],von=new Vector3[2];readonly Quaternion[] lage=new Quaternion[2],vonLage=new Quaternion[2];readonly float[] schritt={1,1};
 public float Zug{get;private set;}
 void Fuesse(Skelett r,bool halten,bool sprung,float dt){
  var nr=r.mass.nr;Vector3 H=Vector3.up*r.hoehe;var dreh=r.pivot.rotation;
  int F(int i)=>nr[i==0?"foot_l":"foot_r"];
  if(!fest||sprung){for(int i=0;i<2;i++){anker[i]=r.pivot.TransformPoint(r.stelle[F(i)]+H);lage[i]=dreh*r.drehung[F(i)];schritt[i]=1;}fest=true;}
  var ziel=new Vector3[2];var zd=new Quaternion[2];
  for(int i=0;i<2;i++){
   var soll=r.pivot.TransformPoint(r.stelle[F(i)]+H);var sollD=dreh*r.drehung[F(i)];
   if(schritt[i]>=1&&schritt[1-i]>=1){float weg=(soll-anker[i]).magnitude,grad=Quaternion.Angle(sollD,lage[i]);if(weg>(halten?.11f:.004f)||grad>(halten?22:1.5f)){schritt[i]=0;von[i]=anker[i];vonLage[i]=lage[i];}}
   if(schritt[i]<1){schritt[i]=Min(1,schritt[i]+dt/.42f);float s=SmoothStep(0,1,schritt[i]);anker[i]=Vector3.Lerp(von[i],soll,s);lage[i]=Quaternion.Slerp(vonLage[i],sollD,s);ziel[i]=anker[i]+Vector3.up*(.035f*Sin(PI*s)*Clamp01((von[i]-soll).magnitude/.05f));}
   else ziel[i]=anker[i];
   ziel[i]=r.pivot.InverseTransformPoint(ziel[i])-H;zd[i]=Quaternion.Inverse(dreh)*lage[i];
  }
  // Reicht ein Bein nicht bis zum Anker, sinkt das Becken das fehlende Stück.
  float tief=0;for(int i=0;i<2;i++){string e=i==0?"_l":"_r";var a=r.stelle[nr["thigh"+e]];var k=r.stelle[nr["calf"+e]];float lang=((k-a).magnitude+(r.stelle[F(i)]-k).magnitude)*.996f;var q=a-ziel[i];tief=Max(tief,q.y-Sqrt(Max(.01f,lang*lang-q.x*q.x-q.z*q.z)));}
  if(tief>0){tief=Min(tief,.05f);for(int j=0;j<r.stelle.Length;j++)r.stelle[j].y-=tief;}
  Zug=0;for(int i=0;i<2;i++){string e=i==0?"_l":"_r";int o=nr["thigh"+e],k=nr["calf"+e],f=F(i);r.Kette(o,k,f,ziel[i],r.stelle[k]+(ziel[i]-r.stelle[f])*.5f+Vector3.forward*.2f,1);r.DreheUm(f,zd[i]*Quaternion.Inverse(r.drehung[f]));Zug=Max(Zug,(r.stelle[f]-ziel[i]).magnitude);}
  if(!halten&&schritt[0]>=1&&schritt[1]>=1){bool da=true;for(int i=0;i<2;i++)if((r.pivot.TransformPoint(r.stelle[F(i)]+H)-anker[i]).magnitude>.004f)da=false;if(da&&Gewicht<=0)fest=false;}
 }
}
}
