using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Bindeprobe(){
   Bereit();ZumAtelier(1);
   bool kurz=Flag("--kurz"),frost=Flag("--frost");
   foreach(int nr in new[]{1,0,2}){
    if(rolle!=nr)Modell(nr);
    var h=held;var p=h.pflege;var r=h.rig;
    var vorher=p.automatik;p.automatik=false;
    h.schnitt=1;
    leiste=2;stoffSeiteTab=1;versteckt=false;Ausschnitt(1,true);
    for(int k=0;k<6;k++)Rahmen(.036f,1440,900);
    yield return null;
    if(nr==1)Foto("Baender",1440,900);
    versteckt=true;
    foreach(int w in (kurz?new[]{0}:Flag("--komplett")?new[]{0,1,2,3,4,5,6,7}:new[]{0,3,4,7})){
     int s=w%2;var b=p.baender[w];
     p.Neu();if(b.typ==Pflege.Typ.Zier)b.zierGewaehlt=true;Faserprobe(b.innen);p.warmreiben=!frost;
     for(int k=0;k<5;k++)Rahmen(1/24f,1440,900);yield return null;
     h.wetter.Normal();h.klima.Reset();
     if(frost&&b.schulter){h.wetter.temperatur=-16;h.klima.Reset(.96f,.9f);foreach(var z in h.klima.teile)z.eis=.904f;}
     string code=nr+"_"+w;
     if(b.schulter&&!frost){
       AmBand(Pflege.Typ.Ziehen,s);
       int n=0,id=0;float weg=0,versatz=0,spitze=0;
       using(var fotos=new Proben(306,376,4,1)){
         float[] stellen={.49f,1.103f,2.351f,3.519f};
         while(p.Beschaeftigt&&n++<152){
           Rahmen(1/24f,1440,900);
           if(p.druck>=.999f)versatz=Max(versatz,p.abstand);
           weg=Max(weg,b.reaktion.y);spitze=Max(spitze,p.spitze);
           if(id<stellen.Length&&p.t>=stellen[id]){
              yield return null;
              PortraetBlick(r.Welt("spine_03")+new Vector3(0,.134f,-.076f),.087f,s==0?-.134f:.134f,.326f,18);
              fotos.Bild(cam,id++);
           }else if(n%14==0)yield return null;
         }
         fotos.Sichern("Zug"+code);
       }
       Log($"Zug {code} · Hub {weg*1000:F2} · Hand {spitze*1000:F2} · Versatz {versatz*1000:F2} mm · verbleiben {b.reaktion.y*1000:F2} mm");
       Check(!p.Beschaeftigt&&weg>.016f&&spitze>.023f,"Zug im Leeren");
     }
     bool ok=p.BandAb(b.typ,s,.511f);
     Check(ok&&b.offen,"Kein Riss");
     if(b.schulter){
       Faserprobe(!b.innen);Rahmen(1/24f,1440,900);
       Check(p.Auswahl(b.typ,s)!=b&&!p.Auswahl(b.typ,s).offen,"Riss in falscher Lage");
       Faserprobe(b.innen);Check(b.offen,"Riss verschwunden");
     }
     for(int k=0;k<12;k++)Rahmen(1/24f,1440,900);
     float spalt=Vector3.Distance(b.p[b.riss],b.p[b.riss+1]);
     yield return null;
     AmBand(b.typ,s);
     float[] stellen2={.003f,.731f,1.231f,1.901f,2.392f,3.174f,4.302f,5.727f};
     int j=0,bild=0,beide=0,eis=0;float gross=0;
     using(var fotos=new Proben(324,392,4,2)){
       while(p.Beschaeftigt&&bild++<458){
          Rahmen(1/24f,1440,900);
          if(p.heizen){
             ++eis;if(eis==16)p.warmreiben=true;
          }
          if(b.packt>.99f)++beide;
          gross=Max(gross,b.ortsfehler);
          if(j<stellen2.Length&&p.t>=stellen2[j]){
             yield return null;
             var delta=b.typ==Pflege.Typ.Zier?-.209f:b.typ==Pflege.Typ.Arm?.034f:.139f;
             PortraetBlick(r.Welt("spine_03")+new Vector3(0,delta,-.102f),.088f,s==0?-.134f:.134f,b.typ==Pflege.Typ.Arm?.497f:.363f,18);
             fotos.Bild(cam,j);
             if(j==7&&nr==1){
               Foto("Knoten"+code,744,832);
             }
             ++j;
          }else if(bild%13==0)yield return null;
       }
       fotos.Sichern("Binden"+code);
     }
     Log($"Naht {code} · Spalt {spalt*1000:F2} mm · {bild} Bilder · beide Hände {beide} · Abstand {gross*1000:F2} mm · Kälte {eis} Bilder · {b.Zustand}");
     Check(b.offen&&b.knoten&&j==8&&!p.Beschaeftigt&&beide>28&&gross<.001f&&(!frost||eis>16||!b.schulter),"Knoten nicht gehalten");
     Vector3 ruhend=b.enden[0].bahn[54];
     still=true;Rahmen(.063f,1440,900);still=false;
     Check(Vector3.Distance(ruhend,b.enden[0].bahn[54])<.0002f,"Knoten läuft in Pause weiter");
     Check(!p.Beginne(b.typ,s),"Zweiter Knoten");
     p.Neu();Check(!b.offen&&!b.knoten,"Neues Teststück");
    }
    p.automatik=vorher;if(kurz)break;
   }
   Log("Bänder · Getrennte Enden, Zug, Lagen, Binden und Pause geprüft");
   Application.Quit(0);
 }
}
}
