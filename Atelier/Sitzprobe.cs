using UnityEngine;
using System.Collections;
using System.Linq;
using static UnityEngine.Mathf;
using System;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Sitzprobe(){
   Bereit();ZumAtelier(1);
   int pos=0;
   var timer=new System.Diagnostics.Stopwatch();double schritt=0;
   foreach(int who in new[]{1,0,2}){
    if(rolle!=who)Modell(who);
    var g=held.gewebe;var rig=held.rig;
    held.wetter.wind=0;Ausschnitt(0,true);
    bool grob=Flag("--kurz");versteckt=true;
    Rahmen(.016667f,1440,900);
    yield return null;
    if(!grob||who==1)Foto("Atelier"+who,850,1024);
    if(!grob){
     using(var b=new Proben(280,338,4,2)){
      foreach(float yaw in new[]{-.17f,.154f,.674f,1.321f,-.89f,-1.36f,-.51f,-.17f}){
       visier=zielWinkel=yaw;glatt=false;Rahmen(.033f,1440,900);yield return null;
       b.Bild(cam,pos++%8);
      }
      b.Sichern("Drehung"+who);
     }
    }
    Ausschnitt(2,true);
    float dry=0;int frame=0;
    using(var b=new Proben(240,360,5,2)){
     for(int q=0;q<10;q++){
      if(q==2)held.wetter.wind=7.6f;if(q==3){held.wetter.wind=0;SpielerPose("tango");}
      if(q==5)SpielerPose("sprung");if(q==9)SpielerPose("atelier");
      int n=q==0?1:q==1?31:q==2?42:q==9?45:18;
      for(int j=0;j<n;j++){
       timer.Restart();Rahmen(1/24f,1440,900);timer.Stop();schritt+=timer.Elapsed.TotalMilliseconds;frame++;
       if((j+1)%7==0)yield return null;
      }
      float min=5,max=-5;
      foreach(var p in g.bahnen){
        foreach(var v in p.p){
          min=Min(min,v.y);max=Max(max,v.y);
          Check(float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)&&v.magnitude<5.4f,"Falte instabil "+p.name+" "+v);
        }
      }
      if(q==0)dry=g.masse;
      Log($"Stoff {who} / {q} / {folge} · Boden {g.niveau:F4}, unten {min:F4}, oben {max:F4}, Sprung {rig.hoehe:F3}, {g.masse*1000:F1} g");
      yield return null;b.Bild(cam,q);
     }
     b.Sichern("Fall"+who);
    }
    Log($"Simulation {who} · {frame} Bilder · {schritt/frame:F3} ms pro 1/24 s ohne GPU");
    schritt=0;
    var vorher=g.bahnen.SelectMany(b=>b.p).ToArray();
    still=true;Rahmen(.051f,1440,900);Rahmen(.034f,1440,900);
    Check(vorher.SequenceEqual(g.bahnen.SelectMany(b=>b.p)),"Stoff bewegt sich in Pause");
    still=false;held.klima.Reset(.81f);Rahmen(.02f,1440,900);
    Check(g.masse>dry*1.35f,"Aufnahme unplausibel");
    Log($"Pausentest {who} · Trocken {dry*1000:F1} g, nass {g.masse*1000:F1} g");
    if(grob)break;
   }
   Log("Sitzprobe OK");Application.Quit(0);
 }
}
}
