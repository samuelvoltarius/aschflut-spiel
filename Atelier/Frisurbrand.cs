using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Frisurbrand(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var d=h.schaden;
       h.pflege.automatik=false;d.reaktion=false;h.wetter.Normal();h.klima.Reset();
       Faserprobe(false);
       stoffSeiteTab=leiste=2;brandAuswahl=9;stoffSeite=0;
       Brandkamera(9,0);
       for(int i=0;i<32;i++)Rahmen(.047f,1440,900);
       yield return null;
       Foto("Haarmenue"+q,1440,900);
       versteckt=true;Rahmen(.001f,1440,900);yield return null;
       for(int s=0;s<2;s++){
          int j=8+s;
          using(var b=new Proben(430,476,3,1)){
             d.FrisurNeu();h.klima.Reset();
             void Bild(int z){
                bool lang=h.frisur!=1;
                PortraetBlick(h.rig.Kopf-Vector3.up*(lang?.108f:.024f),.131f,s==0?-2.638f:2.638f,lang?.575f:.351f);
                b.Bild(cam,z);
             }
             Bild(0);
             Check(d.Start(j),"Haar nicht erreichbar");
             for(int k=0;k<110;k++){
                Rahmen(.04f,1440,900);if(k%15==0)yield return null;
                if(k==21){yield return null;Bild(1);}
                if(k==41){
                   var alt=d.Haarstand;
                   still=true;Rahmen(.071f,1440,900);still=false;
                   Check(alt==d.Haarstand,"Haare trotz Pause");
                }
             }
             yield return null;Bild(2);
             b.Sichern("Glut"+q+"_"+s);
          }
          Check(d.teile[j].Grad==1&&d.teile[9-s].Grad==0&&h.licht==Vector4.zero,"Haare nicht getrennt");
          h.pflege.Teststueck();Check(d.teile[j].Grad>0,"Teststück repariert Frisur");
          d.FrisurNeu();Check(d.Haarstand==Vector4.zero,"Frisur neu ohne Wirkung");
          h.klima.Reset(.96f);Check(d.Start(j),"Nass nicht erreichbar");
          for(int k=0;k<66;k++)d.Tick(.038f);
          Check(d.teile[j].Grad==0,"Nasses Haar brennt sofort");
          d.FrisurNeu();
       }
       versteckt=false;
    }
    ZumTitel();Log("Haarprobe OK");Application.Quit(0);
 }
}
}
