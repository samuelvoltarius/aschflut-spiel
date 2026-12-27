using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Maschenprobe(){
  Bereit();ZumAtelier(1);versteckt=true;
  foreach(int nr in new[]{1,0,2}){
    if(rolle!=nr)Modell(nr);
    var h=held;h.lagen[2]=h.lagen[3]=h.lagen[1]=false;h.Anziehen();
    var b=h.strick.seiten[0];var gegen=h.strick.seiten[1];
    var r=h.rig;var sw=new System.Diagnostics.Stopwatch();
    Ausschnitt(2,true);Rahmen(1/30f,1440,900);
    yield return null;
    int fehler=0;
    using(var bilder=new Proben(390,375,3,2)){
     int j=0;
     foreach(string k in new[]{"gehen","laufen","sprung","mond","tango","richten"}){
       float t=r.Clip(k).duration*(k=="sprung"?.64f:k=="mond"?.23f:.44f);
       h.Pose(k,t,.017f,false,0);
       fehler+=b.luecken+gegen.luecken;
       spiegel.Tick();yield return null;
       var ziel=r.Welt("calf_l");var q=r.Welt("thigh_l");
       PortraetBlick(.918f*ziel+.082f*q,.161f,k=="sprung"?2.170f:k=="mond"?2.833f:1.659f,.336f,19);
       bilder.Bild(cam,j++);
       if(Flag("--messen")){
         MesseNetz("Bein"+nr+k+(k=="sprung"?1:0));
         if(Flag("--bar")&&(k=="sprung"||k=="mond")){
           // Isolate visibility from time, muscle and posture history.
           h.lagen[4]=false;h.Anziehen();h.strick.Tick(0,0);
           MesseNetz("Ohne"+nr+k);
           h.lagen[4]=true;h.Anziehen();h.strick.Tick(0,0);
         }
       }
     }
     bilder.Sichern("Knie"+nr);
    }
    if(Flag("--bar")){
      h.lagen[4]=false;h.Anziehen();
      using(var fotos=new Proben(390,375,3,2)){
        int j=0;
        foreach(string k in new[]{"gehen","laufen","sprung","mond","tango","richten"}){
          float t=r.Clip(k).duration*(k=="sprung"?.64f:k=="mond"?.23f:.44f);
          h.Pose(k,t,.017f,false,0);
          spiegel.Tick();yield return null;
          var ziel=r.Welt("calf_l");var q=r.Welt("thigh_l");
          PortraetBlick(.918f*ziel+.082f*q,.161f,k=="sprung"?2.170f:k=="mond"?2.833f:1.659f,.336f,19);
          fotos.Bild(cam,j++);
          Check(!b.strumpf.ausgabe.enabled&&!gegen.spitze.ausgabe.enabled,"Reststück am Bein");
        }
        fotos.Sichern("Ohne"+nr);
      }
      if(Flag("--hautcheck")){
        h.Pose("ruhe",.2f,.017f,true,0);spiegel.Tick();yield return null;
        var q=r.Welt("thigh_l");
        PortraetBlick(q+Vector3.down*.161f,.063f,.384f,.34f,17);
        var m=r.beine.sharedMesh;
        using(var feld=new Proben(318,298,4,2)){
          var ao=m.uv3;var wa=m.uv4;
          for(int i=0;i<2;i++){
            if(i==0){m.uv3=null;m.uv4=null;}
            else {m.uv3=ao;m.uv4=wa;}
            // Changing the stream layout invalidates the skinned buffer.
            spiegel.Tick();yield return null;
            int k=0;
            foreach(int f in new[]{0,1,3,7}){
              Shader.SetGlobalFloat("_Diagnose",f);feld.Bild(cam,4*i+k++);
            }
            Shader.SetGlobalFloat("_Diagnose",0);
          }
          feld.Sichern("Hautton"+nr);
        }
      }
      h.lagen[4]=true;h.Anziehen();
    }
    h.Pose("ruhe",.2f,.017f,true,0);
    h.strick.Tick(0,0);b.Reset();gegen.Reset();b.Rutschen();
    using(var test=new Proben(296,380,4,1)){
      int index=0;
      for(int k=0;k<96;k++){
        if(k>39){b.griff=1;b.zug=(k-39)/56f;}
        sw.Start();h.strick.Tick(1/30f,0);sw.Stop();
        fehler+=b.luecken+gegen.luecken;
        if(k==0||k==15||k==39||k==95){
          spiegel.Tick();yield return null;
          var ziel=Vector3.Lerp(r.Welt("calf_l"),r.Welt("thigh_l"),.383f);
          PortraetBlick(ziel,.035f,.887f,.297f,16);
          test.Bild(cam,index++);
          Log($"Bundprobe {nr} {k} · {b.gleiten*1000:F3} / {gegen.gleiten*1000:F3} · {b.spitzeFalte*1000:F3} · fehlend {b.luecken} / {gegen.luecken}");
        }
        if(k==39&&Flag("--messen"))MesseNetz("Bein"+nr+"bund0");
        if(k%12==1)yield return null;
      }
      test.Sichern("Bund"+nr);
    }
    Log($"Bund Zeit {nr} · {sw.Elapsed.TotalMilliseconds/96:F3} ms · {fehler} verfehlte Bindungen");
    Check(gegen.gleiten<.001f&&b.hoehe>.013f&&b.gleiten<.009f,"Bund hängt");
    Check(b.spitzeFalte>.0006f,"Zusammenschub fehlt");
    Check(fehler==0,"Offene Maschen "+fehler);
  }
  Log("Maschen und Seiten OK");Application.Quit(0);
 }
}
}
