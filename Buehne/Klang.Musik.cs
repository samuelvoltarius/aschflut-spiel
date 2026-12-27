using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O71: Musik nach Lage. Die vorhandenen Spuren bleiben der Kern, zwei gerechnete Schichten kommen auf demselben Schlag dazu:
// kampftrommel wächst mit der Bedrängnis, flutpuls löst bei nahender Flut die Wandermusik ab.
public sealed partial class Klang {
 public float Spannung{get;set;} public float Flut{get;set;} // je 0..1, jedes Bild neu gesetzt
 readonly AudioSource[] schicht=new AudioSource[2];static readonly string[] schichtName={"kampftrommel","flutpuls"};
 float wanderzeit;public float Wanderpegel{get;private set;}=1;
 public float Schichtpegel(int i)=>schicht[i]?schicht[i].volume:0;
 // Beim Wandern atmet die Musik: rund drei Minuten Lied, dann gut eine Minute fast nur Wind und Vögel.
 public static float Wanderatem(float t){const float lied=192,pause=78,blende=12;t=Repeat(t,lied+pause);return t<lied?1:1-.88f*Min(1,Min(t-lied,lied+pause-t)/blende);}
 float Kernpegel(int k)=>k==Wind?1:k==4||k==5?1:(art==0?Wanderpegel:1)*(1-.82f*SmoothStep(0,1,Flut*1.5f));
 public bool Spricht{get;private set;}
 void SchichtTick(float dt,bool halt,bool spricht){Spricht=spricht;
  if(art==0&&kai==2){if(!halt)wanderzeit+=dt;}else wanderzeit=0;Wanderpegel=Wanderatem(wanderzeit);
  bool musikAn=!stumm&&musik>0&&art<=2;
  for(int i=0;i<2;i++){
   float will=!musikAn?0:i==0?(art==0?0:1.5f*Spannung*(1-.5f*Flut)):.66f*SmoothStep(0,1,InverseLerp(.05f,.6f,Flut));
   var a=schicht[i];
   if(!a){if(will<=0)continue;a=schicht[i]=Quelle();a.loop=true;}
   if(!a.isPlaying&&will>0){
    if(!a.clip)a.clip=Tonlager.Clip(schichtName[i]);if(!a.clip)continue;
    // Einsatz auf dem nächsten vollen Takt derselben Uhr wie die Spuren
    double grund=ImBruch&&bruchStart>=0?bruchStart:start,jetzt=AudioSettings.dspTime+.03;double takt=Math.Max(grund,grund+Math.Ceiling((jetzt-grund)/3)*3);
    a.timeSamples=0;a.volume=0;a.PlayScheduled(takt);
   }
   float mix=will*musik*.619f*(spricht?.44f:1);
   a.volume=Lerp(a.volume,Min(1,mix),1-Exp(-dt*(stumm?19:mix>a.volume?1.3f:.7f)));
   if(will<=0&&a.volume<.0005f&&a.isPlaying)a.Stop();
  }
 }
}
public partial class Ablauf {
 // Bedrängnis im Kampf: Zahl und Stärke der Gegner, eigenes Leben
 internal static float Kampfspannung(Fahrt f){
  if(f.k.gefahr<1)return 0;int n=0;bool anfuehrer=false,boss=false;foreach(var m in f.k.gegner)if(m.hp>0&&m.alarm>0){n++;anfuehrer|=m.elite;boss|=m.Boss>=0;}
  if(n==0)return .25f;float not=f.fx.hp>0?1-InverseLerp(.15f,.55f,f.p.hp/f.fx.hp):0;
  return Clamp01(.30f+.10f*(n-1)+(anfuehrer?.22f:0)+(boss?.45f:0)+.25f*not);
 }
}
}
