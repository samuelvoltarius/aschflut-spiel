using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Rutschprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    versteckt=true;
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var pf=h.pflege;var sitz=pf.sitz;
       h.schnitt=1;h.farbe=1;h.amulet=false;h.ruecken=false;
       Faserprobe(!Flag("--kleid"));Ausschnitt(1,true);
       pf.automatik=true;h.wetter.Normal();h.klima.Reset();
       if(Flag("--regen")){h.wetter.regen=1;h.klima.Reset(.96f,.9f);}
       for(int i=0;i<9;i++)Rahmen(.032f,1440,900);
       yield return null;
       using(var fotos=new Proben(332,397,4,2)){
          int id=0;float weg=0,fehler=0,licht=0,sprung=0,fang=0;int kontakt=0;
          // A wet grip needs more time. Also exercise an intentional
          // interruption while reaching, independently of the complete cycle.
          int sprungBild=Flag("--abbruch")?44:Flag("--regen")?123:92;
          for(int k=0;k<=sprungBild+108;k++){
             if(k==2)Check(pf.BandAb(Pflege.Typ.Schulter,0,.36f),"Links trennen");
             if(k==15)Check(pf.BandAb(Pflege.Typ.Schulter,1,.65f),"Rechts trennen");
             if(k==sprungBild){
                if(Flag("--abbruch"))Check(sitz.richtet,"Abbruch im laufenden Griff");
                else Check(sitz.erfolge>=1&&!sitz.richtet,"Richten vor der Landung abgeschlossen");
                Aktion(3);
             }
             if(k==sprungBild+7&&Flag("--abbruch"))Check(!sitz.richtet&&sitz.erfolge==0,"Kein Erfolg bei Abbruch");
             Rahmen(1/24f,1440,900);
             Check(float.IsFinite(sitz.versatz),"Lage endlich");
             if(k<15)Check(!sitz.beide,"Rechtes Band intakt");
             if(k<sprungBild)weg=Max(weg,sitz.versatz);
             else sprung=Max(sprung,sitz.versatz);
             if(k<sprungBild&&sitz.griff>.98f)fang=Max(fang,sitz.abstand);
             if(sitz.griff>.97f){fehler=Max(fehler,sitz.abstand);kontakt++;}
             licht=Max(licht,sitz.seite[0].licht);
             if(k==30||k==132){
                var zustand=sitz.seite[0].weg;
                still=true;Rahmen(.036f,1440,900);still=false;
                Check(zustand==sitz.seite[0].weg,"Stoff in Pause");
             }
             if(k==0||k==13||k==25||k==42||k==59||k==sprungBild-7||k==sprungBild+19||k==sprungBild+51){
                yield return null;
                var r=h.rig;
                PortraetBlick(r.Welt("spine_03")+new Vector3(0,.084f,-.076f),.084f,id==2||id==4?-.716f:.079f,.525f,18);
                fotos.Bild(cam,id++);
             }else if(k%12==0)yield return null;
             if(k%6==0)Log($"Versatz {q} {k} · {folge} · {sitz.versatz*1000:F1} mm · Hand {sitz.griff:F2} · {sitz.abstand*1000:F2} mm · Glanz {sitz.seite[0].licht:F2} · Last {h.lastpfad.verhaeltnis:F2}");
          }
          fotos.Sichern("Richten"+q);
          Log($"Richten {q} · Ruhe {weg*1000:F1} mm · Sprung {sprung*1000:F1} mm · Licht {licht:F2} · Hände {kontakt} · Abstand {fehler*1000:F2} mm, Stand {fang*1000:F2} mm · {sitz.erfolge} mal gerichtet");
          if(!Flag("--abbruch"))Check(weg>.03f&&kontakt>4&&sitz.erfolge>=1&&sitz.beide,"Noch offen nach Richten");
          else Check(sitz.beide&&sitz.erfolge==0,"Bei Abbruch ungelöst");
          Check(sprung>weg+.03f&&licht>.6f,"Zusatzlast und Licht");
       }
       pf.Teststueck();Rahmen(.04f,1440,900);
       Check(!sitz.aktiv,"Neues Teststück ohne Versatz");
    }
    ZumTitel();Log("Rutschprobe bestanden");Application.Quit(0);
 }
}
}
