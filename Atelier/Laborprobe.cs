using UnityEngine;
using System.Collections;
using System;
using System.Linq;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Laborprobe(){
   Bereit();ZumAtelier(1);
   foreach(int nr in new[]{1,0,2}){
    if(nr!=rolle)Modell(nr);
    var m=held.muskeln;
    leiste=5;Ausschnitt(2,true);
    Rahmen(.03f,1440,900);
    yield return null;
    int seen=LesePunkt(0,0,true);
    Log("Muskeln "+nr+" · "+seen+" verschiedene Kennungen im Stand");
    if(nr==1)Foto("Zug",1440,900);
    Check(seen>10,"Zu wenige auswählbare Fasern");
    m.markiert=7;Ausschnitt(1,true);
    SpielerPose("arm");
    for(int i=0;i<38;i++)Rahmen(.033333f,1440,900);
    yield return null;
    Foto("Arm"+nr,1440,900);
    float fehler=m.paare.Where(t=>t!=null).Max(e=>Mathf.Abs(e.fehler));
    Check(fehler<.012,"Sehnenlösung "+fehler);
    float f=m.paare[20].kraft;
    still=true;Rahmen(.06f,1440,900);
    Check(f==m.paare[20].kraft,"Zug in Pause");
    still=false;Log($"Muskeltest {nr} / Bizeps links {f:F4} / rechts {m.paare[21].kraft:F4} / Fehler {fehler:F6}");
    SpielerPose("atelier");
    Ausschnitt(0,true);
    leiste=3;labor=3;
    held.klima.Reset(.81f);held.wetter.winkel=-90;held.wetter.hitze=.93f;
    held.klima.Schritt(15,held.wetter,0);
    Rahmen(.017f,1440,900);yield return null;Foto("Labor"+nr,1440,900);
    Check(held.klima.links+.045f<held.klima.rechts,"Trocknung links");
    Check(held.klima.teile[9*12+1].stoff.voll<held.klima.teile[9*12+10].stoff.voll,"Richtungsfeld widerspricht den Schulterbändern");
    if(nr==1){
     labor=4;held.stoffTest=4;Rahmen(.033f,1440,900);yield return null;Foto("Lagen",1440,900);
     leiste=0;held.klima.Reset();held.wetter.Normal();Ausschnitt(0,true);
     Rahmen(.033f,1440,900);yield return null;Foto("Wieder",1440,900);
    }
   }
   Log("Laborprobe OK");Application.Quit(0);
 }
}
}
