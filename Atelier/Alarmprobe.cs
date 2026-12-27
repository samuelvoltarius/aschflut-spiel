using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Alarmprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var d=h.schaden;var pf=h.pflege;
       pf.Neu();pf.automatik=false;d.reaktion=true;
       h.wetter.Normal();h.klima.Reset();h.schnitt=1;
       Faserprobe(Flag("--innen"));Ausschnitt(1,true);
       leiste=2;stoffSeiteTab=2;brandAuswahl=1;stoffSeite=0;
       SpielerPose("atelier");
       for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
       yield return null;
       versteckt=true;
       foreach(int s in new[]{0,1}){
          pf.Teststueck();int idx=BrandIndex(1,s);float staerke=s==0?1:1.6f;
          Check(d.Start(idx,staerke),"Brand nicht verfügbar");
          int zuvor=d.erfolge,anzahl=d.versuche,ber=d.beruehrt;
          int bild=0;
          using(var b=new Proben(357,397,4,2)){
             for(int j=0;j<68;j++){
                Rahmen(1/30f,1440,900);
                if(j%9==0||j==4||j==10||j==17||j==25||j==31||j==37||j==51||j==67)yield return null;
                if(j==17){
                   float t=d.Reaktionszeit,grad=d.teile[idx].Grad;
                   int v=d.versuche;for(int z=0;z<3;z++)d.Tick(0);
                   Check(d.Reaktionszeit==t&&d.teile[idx].Grad==grad&&v==d.versuche,"Pause verändert Aktion");
                }
                if(j==4||j==10||j==17||j==25||j==31||j==37||j==51||j==67){
                   PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.37f,0)),.033f,s==0?.152f:-.36f,.59f);
                   b.Bild(cam,bild++);
                }
             }
             b.Sichern("Schreck"+q+"_"+s);
          }
          Log($"Alarm {q}/{s} · {d.versuche-anzahl} Versuche · {d.beruehrt-ber} Kontakte · {d.erfolge-zuvor} Erfolge · Glut {d.teile[idx].glut:F3} · Restschaden {d.teile[idx].Grad:P1}");
          if(!Flag("--beobachten")){
             Check(d.versuche>anzahl&&d.beruehrt>ber,"Kein Kontakt");
             Check((d.erfolge>zuvor)==(s==0)&&d.teile[idx].Glimmt==(s==1),"Erfolg passt nicht zum Testfall");
             Check(d.teile[idx].Grad>.002f&&d.teile[BrandIndex(1,1-s)].Grad==0,"Falscher Stoffzustand");
          }
          d.Loeschen();pf.Teststueck();for(int k=0;k<8;k++)Rahmen(.04f,1440,900);
          yield return null;
       }
       d.reaktion=false;int count=d.versuche;
       Check(d.Start(8),"Haar nicht erreichbar");
       for(int i=0;i<45;i++)Rahmen(.038f,1440,900);
       Check(d.versuche==count&&d.teile[8].Grad>0&&d.teile[9].Grad==0,"Schalter Ausklopfen oder Haar");
       d.FrisurNeu();d.reaktion=true;
    }
    ZumTitel();Log("Reaktionsprüfung beendet");Application.Quit(0);
 }
}
}
