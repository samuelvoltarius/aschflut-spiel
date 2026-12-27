using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Wetterprobe(){
   Bereit();ZumAtelier(1);
   Lichtprobe();
   foreach(int nr in Flag("--alle")?new[]{1,0,2}:new[]{1}){
    if(nr!=rolle)Modell(nr);
    var h=held;var k=h.klima;
    versteckt=true;Ausschnitt(0,true);
    for(int j=0;j<12;j++)Rahmen(.022f,1440,900);
    still=true;
    using(var blatt=new Proben(381,454,4,2)){
     for(int j=0;j<8;j++){
       h.wetter=new Wetter();
       var w=h.wetter;w.wind=.35f;w.anstrengung=0;
       k.Reset();
       if(j==1||j==2||j==3){
          w.anstrengung=1;
          k.Schritt(j==1?10:j==2?19:56,w,1);
          Check(k.schweissMenge>0&&k.regen<.00001f,"Fremde Feuchte");
       }else if(j>=4){
          w.regen=1;k.Schritt(j==4?2:11,w,0);
          Check(k.schweissMenge<.00001f,"Schweiß bei Schauer in Ruhe");
          if(j==6){w.temperatur=-16;k.Schritt(15,w,0);Check(k.eis>.43f,"Eis fehlt");}
          if(j==7){w.regen=0;w.winkel=-90;w.hitze=1;w.hoehe=1.61f;k.Schritt(13,w,0);}
       }
       k.Aktualisiere();
       Log($"Wasser {nr}_{j} · Last {k.last:F1} · Haut {k.haut:F2} · innen {k.futter:F2} · außen {k.stoff:F2} · Eis {k.eis:F2}");
       float zeit=h.zeit;int rev=k.revision;
       for(int a=0;a<3;a++)Rahmen(.03f,1440,900);
       Check(Abs(h.zeit-zeit)<.00001f&&k.revision==rev,"Klima bei Pause");
       yield return null;
       blatt.Bild(cam,j);
       if(nr==1&&(j==0||j==2||j==5||j==6))Foto("Poren"+j,806,944);
       if(j==5&&nr==1){
          Foto("Halten",806,944);
          Ausschnitt(1,true);
          Rahmen(.042f,1440,900);yield return null;
          Foto("Nass",872,968);
          Ausschnitt(0,true);
       }
     }
     blatt.Sichern("Klima"+nr);
    }
    still=false;h.wetter.Normal();k.Reset();
   }
   Log("Wasserprobe OK");Application.Quit(0);
 }
}
}
