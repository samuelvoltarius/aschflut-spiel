using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using System.Text;
using System.IO;
using System.Globalization;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Zeichenprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   int n=0;
   var tabelle=new StringBuilder("id;stil;zeit;anker;px;py;pz;abstand;fehler\n");
   foreach(int nr in Flag("--alle")?new[]{1,0,2}:new[]{1}){
    if(rolle!=nr)Modell(nr);
    var r=held.rig;var a=held.zeichen;
    for(int s=0;s<4;s++){
     stil=(s+1)%4;string key=Fahrt.Stellungen[s];SpielerPose(key);Ausschnitt(2,true);
     var clip=r.Clip(key);
     foreach(var m in clip.marks){
       var sample=Array.Find(clip.sample,x=>x.stamp==m.stamp);
       abschnitt=sample.at;held.Pose(key,abschnitt,.1f,false,0);
       var ende=held.ort.InverseTransformPoint(a.punkt);
       float abweichung=Vector3.Distance(sample.P,ende)*1000;
       Check(abweichung<.02f,"Abweichung Anschluss "+key+" bei "+m.t+" · "+abweichung+" mm");
       abschnitt=m.t+m.start;held.Pose(key,abschnitt,0,false,0);
       Check(a.name==m.mark&&a.form==s,"Falscher Anker "+a.name+" statt "+m.mark);
       float dist=(ende-r.Lokal("spine_03")-Vector3.up*r.hoehe).magnitude;
       Check(dist>.115f&&dist<2.31f,"Abstand "+dist);
       if(s==1&&m.key<=1){
         Check(Vector3.Distance(a.kerbe,Vector3.Lerp(r.Welt("index_03_r"),r.Welt("middle_02_r"),.318f))<.0001f,"Sehne verfehlt die Hand");
       }
       tabelle.AppendLine(FormattableString.Invariant($"{held.id};{s};{m.t:F4};{a.name};{ende.x:F5};{ende.y:F5};{ende.z:F5};{dist:F5};{abweichung:F2}"));
       n++;
       if(m==clip.marks[0]||m.key==1&&s==2){
          abschnitt=m.t+m.start-(s==1?.053f:0);still=true;
          // A still made from a discontinuous scrub must settle its free ends.
          held.gewebe.Reset();held.Pose(key,abschnitt,.025f,false,0);
          for(int k=0;k<8;k++)held.gewebe.Tick(.042f);
          if(s==1){visier=zielWinkel=1.28f;}else visier=zielWinkel=-.48f;
          zoom=zoomZiel=s==3?1.63f:1.885f;
          glatt=false;
          Rahmen(0,1440,900);
          yield return null;
          Foto("Zeichen"+held.id+"_"+s+"_"+m.key,1440,900);
       }
     }
     SpielerPose("atelier");still=false;Rahmen(.017f,1440,900);
     Check(a.form<0,"Ausrüstung bleibt aktiv");
     yield return null;
    }
    ZumTitel();if(Flag("--alle")&&nr!=2)ZumAtelier(0);
   }
   File.WriteAllText(Path.Combine(report,"Quellen.csv"),tabelle.ToString());
   Log(n+" Handanker geprüft");Application.Quit(0);
 }
}
}
