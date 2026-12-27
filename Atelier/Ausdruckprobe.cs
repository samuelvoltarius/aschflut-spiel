using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Ausdruckprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   versteckt=true;
   var h=held;h.brille=false;h.Anziehen();
   for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
   var r=h.rig;
   yield return null;
   film.druck=null;
   const int n=360;
   float minAuge=1,maxAuge=0,maxSprung=0,maxLachen=0,kopfWeg=0;
   int zu=0;bool war=false;
   float[] vor=new float[r.formen.Length];
   Vector3 kopf0=Vector3.zero;
   using(var b=new Proben(346,382,3,2)){
     int nb=0;
     for(int i=0;i<=n;i++){
       float sec=i/60f;
       bool lach=sec>2.5f;
       h.Pose(lach?"lachen":"ruhe",lach?sec-2.5f:sec,1f/60,false,.15f);
       if(i%12==1)yield return null;
       float auge=.5f*(r.formen[0]+r.formen[6]);
       minAuge=Min(minAuge,auge);maxAuge=Max(maxAuge,auge);
       bool geschlossen=auge>.85f;
       if(geschlossen&&!war)zu++;
       war=geschlossen;
       if(i>0&&i!=150&&i!=151){
         for(int k=0;k<r.formen.Length;k++)maxSprung=Max(maxSprung,Abs(r.formen[k]-vor[k]));
       }
       Array.Copy(r.formen,vor,vor.Length);
       if(lach)maxLachen=Max(maxLachen,r.formen[1]);
       var mitte=r.Kopf+r.KopfQ*(new Vector3(0,1.707f,.043f)-Daten.V(r.mass.rest,r.kopf*3))*r.KopfMass;
       if(i==0)kopf0=mitte;else kopfWeg=Max(kopfWeg,(mitte-kopf0).magnitude);
       if(i%60==0&&nb<6){
         spiegel.Tick();yield return null;
         PortraetBlick(mitte,.545f,.315f,.158f);
         b.Bild(cam,nb++);
       }
     }
     b.Sichern("Ausdruck"+h.id);
   }
   film.druck=u;
   Log($"Ausdruck {Daten.Namen[h.id]} · Lidschläge {zu} · Auge {minAuge:F3}..{maxAuge:F3} · Lachen {maxLachen:F3} · Sprung {maxSprung:F3} · Kopfweg {1000*kopfWeg:F1} mm");
   Check(zu>=1,"Ausdruck: kein Lidschlag");
   Check(maxLachen>.2f,"Ausdruck: Lachen fehlt");
   Check(maxSprung<.6f,"Ausdruck: Mimik springt");
   ZumTitel();Log("Ausdruckprobe OK");Application.Quit(0);
 }
}
}
