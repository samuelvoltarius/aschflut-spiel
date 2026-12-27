using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Mimikprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   versteckt=true;
   foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
     if(rolle!=q)Modell(q);
     var h=held;h.brille=false;h.Anziehen();
     for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
     var r=h.rig;
     yield return null;
     film.druck=null;
     using(var t=new Proben(382,420,3,2))
     using(var b=new Proben(346,382,3,2)){
       if(!Flag("--starr")){r.neigung=.545f;r.schau=.315f;}
       var moment=new[]{0f,.293f,.596f,1.02f,1.547f,2.38f};int j=0;
       for(int i=0;i<=150&&j<6;i++){
         float sec=i/60f;
         h.Pose(i==0?(Flag("--atelierblick")?"atelier":"ruhe"):"lachen",i==0?1.542f:sec,1f/60,false,i==0?0:.15f);
         if(i%12==1)yield return null;
         if(sec<moment[j])continue;
         spiegel.Tick();yield return null;
         var mitte=r.Kopf+r.KopfQ*(new Vector3(0,1.707f,.043f)-Daten.V(r.mass.rest,r.kopf*3))*r.KopfMass;
         if(j==0||j==3){
           for(int w=0;w<3;w++){
              float roll=w==0?.045f:w==1?-.675f:1.482f;
              PortraetBlick(mitte,w==1?.156f:.022f,roll,.166f);
              t.Bild(cam,(j==0?0:3)+w);
           }
         }
         PortraetBlick(mitte,.545f,.315f,.158f);
         b.Bild(cam,j);
         Log($"Mimik {Daten.Namen[h.id]} · {sec:F2} · Augen {r.formen[0]:F3}/{r.formen[6]:F3} Wange {r.formen[2]:F3}/{r.formen[11]:F3} Mund {r.formen[1]:F3}/{r.formen[12]:F3} Kiefer {r.formen[7]:F3} Blick {1000*r.werte[3]:F2}/{1000*r.werte[4]:F2} mm");
         j++;
       }
       Check(j==6,"Mimik unvollständig");
       t.Sichern("Form"+h.id);b.Sichern("Lachen"+h.id);
     }
     film.druck=u;
   }
   ZumTitel();Log("Mimikprobe OK");Application.Quit(0);
 }
}
}
