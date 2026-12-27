using System;
using UnityEngine;
using System.IO;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Brillenprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(0);
   foreach(int i in new[]{0,1,2}){
     if(rolle!=i)Modell(i);
     var r=held.rig;var f=held.fassung;
     versteckt=true;
     Ausschnitt(1,true);SpielerPose("brille");
     int z=0;float max=0,weg=0,ruhe=0;
     int[] marken={5,23,33,45,57,66,79,90,116,132,147,173};
     using(var b=new Proben(365,384,4,3)){
      for(int k=0;k<=180;k++){
       if(k==91)SpielerPose("brille");
       Rahmen(1/30f,1440,900);
       if(f.anteil>.9999f){max=Max(max,f.abstand);weg=Max(weg,f.rest);}
       if(k==88){
         still=true;var halt=f.punkt;
         for(int j=0;j<4;j++)Rahmen(.032f,1440,900);
         ruhe=(f.punkt-halt).magnitude;
         still=false;
       }
       if(k%2==0||Array.IndexOf(marken,k)>=0)yield return null;
       if(Array.IndexOf(marken,k)>=0){
         film.druck=null;
         b.Bild(cam,z++);
         film.druck=u;
       }
       if(Flag("--messen")&&(k==33||k==42||k==67||k==88))MesseNetz("Hand"+i+"_"+k);
       if(i==0&&(k==33||k==76)){
         film.druck=null;
         PortraetBlick(Vector3.Lerp(r.Welt("index_03_l"),r.Welt("thumb_03_l"),.5f),.048f,.646f,.162f,11.4f);
         Foto("Griff"+k,800,724);film.druck=u;
       }
      }
      b.Sichern("Brille"+i);
     }
     Log($"Griff {held.id} maximale Differenz {max*1000:F4} mm, Weg {weg*1000:F2} mm, Pause {ruhe*1000:F5} mm, Sitz {(f.punkt-r.Kopf).magnitude*1000:F4} mm, Pose {folge}");
     Check(weg>.192f&&ruhe<.00001f&&(f.punkt-r.Kopf).magnitude<.00001f&&folge=="atelier","Fassung folgt nicht");
     SpielerPose("brille");
     for(int k=0;k<23;k++){Rahmen(.075f,1440,900);if(k%4==0)yield return null;}
     SpielerPose("laufen");
     for(int k=0;k<32;k++){Rahmen(.075f,1440,900);if(k%4==0)yield return null;}
     Check(folge=="laufen"&&f.anteil==0,"Wechsel aus dem Brillengriff");
     SpielerPose("brille");
     Rahmen(.025f,1440,900);Referenz(true,false);Rahmen(.025f,1440,900);
     Check(f.anteil==0&&referenz&&(f.punkt-r.Kopf).magnitude<.00001f,"Vergleich nach Brillengriff");
     Referenz(false,false);
     yield return null;
   }
   ZumTitel();Log("Brillengriff und Rückkehr OK");Application.Quit(0);
 }
}
}
