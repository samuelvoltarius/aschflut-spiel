using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Skelett {
 // Keep the two axes of the elbow from each original bent arm. An angle
 // about the model's X axis alone would also rotate the forearm twist.
 sealed class Armzug {
    readonly int oben,unten,schluessel;
    readonly Quaternion oberarm,unterarm;
    readonly float seite;
    public Armzug(Skelett r,bool links){
       string s=links?"_l":"_r";seite=links?-1:1;
       var m=r.mass;var c=r.Clip("sprung");var d=m.daten;
       oben=m.nr["upperarm"+s];unten=m.nr["lowerarm"+s];schluessel=m.nr["clavicle"+s];
       int a=c.offset+c.length*RoundToInt((c.count-1)*.434f/c.duration);
       var l=Daten.V(d,a+7*unten);
       var q=Daten.Q(d,a+7*unten+3);
       var b=q*Daten.V(d,a+7*m.nr["hand"+s]);
       oberarm=Quaternion.Inverse(Quaternion.LookRotation(l,b));
       unterarm=Quaternion.Inverse(Quaternion.LookRotation(b,-l))*q;
    }
    public void Stelle(Skelett r,float zeit,float mix,int id){
       bool fuehrt=seite>0;
       float t=zeit+(fuehrt?0:-.021f)+(id==0?.009f:id==2?-.009f:0);
       float S(float begin,float ende)=>SmoothStep(0,1,InverseLerp(begin,ende,t));
       float ausholen=S(.126f,.402f);
       float zug=S(.416f,fuehrt?.748f:.729f);
       float teilen=S(.719f,1.074f);
       float sinken=S(1.047f,1.432f);
       float locker=1-S(1.165f,1.444f);
       float gewicht=mix*S(.124f,.318f)*locker;
       if(gewicht<=0)return;
       // Shoulder elevation and outside arc keep the returning hand clear
       // of the head, waist and upper leg.
       float akzent=id==0?1:id==1?.882f:1.074f;
       float winkel=Lerp(4,-49*akzent,ausholen);
       winkel=Lerp(winkel,fuehrt?113:63,zug);
       winkel=Lerp(winkel,fuehrt?136:-54,teilen);
       winkel=Lerp(winkel,fuehrt?18:-79,sinken);
       float beuge=Lerp(33,18,ausholen)+30*Sin(PI*zug);
       beuge=Lerp(beuge,fuehrt?30:37,teilen);
       float breit=14+7*Sin(PI*zug)+
           (fuehrt?9*teilen+14*sinken:41*S(.683f,.941f)-18*S(1.013f,1.226f));
       float hoch=SmoothStep(0,1,InverseLerp(6,134,winkel));
       r.DreheUm(schluessel,Quaternion.AngleAxis(gewicht*seite*hoch*16,Vector3.forward)
               *Quaternion.AngleAxis(-gewicht*seite*(5*zug-3*ausholen),Vector3.up));
       float rot=winkel*Deg2Rad;
       var d=new Vector3(seite*Sin(breit*Deg2Rad),-Cos(rot)*Cos(breit*Deg2Rad),Sin(rot)*Cos(breit*Deg2Rad));
       var achse=new Vector3(0,Sin(rot),Cos(rot));
       // The elbow bends toward the midline during the upward drive.
       achse=Quaternion.AngleAxis(seite*(8+9*zug)*akzent,d)*achse;
       var b=Cos(beuge*Deg2Rad)*d+Sin(beuge*Deg2Rad)*achse;
       void Drehen(int j,Quaternion ziel){
          r.DreheUm(j,Quaternion.Slerp(Quaternion.identity,ziel*Quaternion.Inverse(r.drehung[j]),gewicht));
       }
       Drehen(oben,Quaternion.LookRotation(d,achse)*oberarm);
       Drehen(unten,Quaternion.LookRotation(b,-d)*unterarm);
    }
 }
 Armzug linksSprung,rechtsSprung;
 public float Ablaufzeit=>name=="sprung"?Lastpfad.Quellzeit(t):t;
 public void Schwung(int id){
    float zeit=Ablaufzeit;
    if(zeit<.055f||zeit>1.514f)return;
    float S(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,zeit));
    float ein=S(.082f,.431f)*(1-S(.418f,.682f));
    float zug=S(.469f,.739f)*(1-S(.871f,1.176f));
    float blick=S(.942f,1.266f)*(1-S(1.332f,1.51f));
    float dreh=S(.587f,.975f)*(1-S(1.122f,1.498f));
    float mix=Uebergang;
    float vor=(ein*(id==2?25:22)-zug*5+blick*6)*mix;
    float quer=((id==0?14:id==1?10:17)*dreh-3.1f*ein)*mix;
    DreheUm(mass.nr["spine_01"],Quaternion.Euler(.62f*vor,-.39f*quer,0));
    DreheUm(mass.nr["spine_02"],Quaternion.Euler(.26f*vor,-.44f*quer,1.8f*dreh*mix));
    DreheUm(mass.nr["spine_03"],Quaternion.Euler(.12f*vor,-.17f*quer,1.9f*dreh*mix));
    DreheUm(mass.nr["neck_01"],Quaternion.Euler(-14*ein*mix-4*zug*mix+8*blick*mix,.65f*quer,0));
    (linksSprung??=new Armzug(this,true)).Stelle(this,zeit,mix,id);
    (rechtsSprung??=new Armzug(this,false)).Stelle(this,zeit,mix,id);
 }
}
}
