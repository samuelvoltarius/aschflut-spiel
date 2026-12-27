using System;
using UnityEngine;
using System.IO;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Randprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   foreach(int nr in new[]{1,2,0}){
     if(rolle!=nr)Modell(nr);
     versteckt=true;Ausschnitt(0,true);
     int zz=nr==2?11:107;
     for(int k=0;k<=zz;k++){
       float s=(float)k/180;
       float at=s<.19f?0:s<.65f?SmoothStep(0,1,(s-.19f)/.46f):1-SmoothStep(0,1,(s-.65f)/.35f);
       zielWinkel=visier=Lerp(-.17f,-1.32f,at);
       zielNeigung=neig=Lerp(-.05f,.009f,at);
       zoomZiel=zoom=Lerp(.234f,.259f,at);
       Rahmen(1f/30,900,1080);
       if(k%3==0)yield return null;
     }
     yield return null;
     film.druck=null;
     Foto("Film"+nr,900,1080);
     if(Flag("--messen"))MesseNetz("Film"+nr);
     var r=held.rig;
     Vector3 p=nr==2?r.Welt("neck_01"):r.Kopf;
     var blick= r.KopfQ;
     if(nr==2)p=Vector3.Lerp(r.Welt("clavicle_l"),r.Welt("clavicle_r"),.5f)+new Vector3(0,.026f,-.062f);
     else p+=blick*new Vector3(0,-.071f,.086f);
     PortraetBlick(p,nr==2?.021f:-.108f,nr==2?.072f:-1.062f,nr==2?.161f:.103f,11.4f);
     using(var b=new Proben(600,384,2,2)){
       b.Bild(cam,0);
       held.flaum.aktiv=false;
       b.Bild(cam,1);
       held.flaum.aktiv=true;
       Shader.SetGlobalFloat("_Diagnose",1);b.Bild(cam,2);
       Shader.SetGlobalFloat("_Diagnose",7);b.Bild(cam,3);
       Shader.SetGlobalFloat("_Diagnose",0);b.Sichern("Rand"+nr);
     }
     film.druck=u;
     yield return null;
   }
   Log("Randprobe OK");Application.Quit(0);
 }
}
}
