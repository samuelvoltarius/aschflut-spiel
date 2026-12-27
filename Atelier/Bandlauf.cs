using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Getrennte Träger bei Bewegung: Endstücke bleiben außerhalb der Kontur und kreuzen sich nicht.
 IEnumerator Bandlauf(){
   Bereit();ZumAtelier(1);
   var h=held;var p=h.pflege;var r=h.rig;
   var vorher=p.automatik;p.automatik=false;
   h.schnitt=1;leiste=2;stoffSeiteTab=1;versteckt=true;
   p.Neu();
   for(int k=0;k<5;k++)Rahmen(1/24f,1440,900);
   yield return null;
   foreach(int w in new[]{0,1}){
     var b=p.baender[w];int s=w%2;
     Check(p.BandAb(b.typ,s,.511f)&&b.offen,"Bandlauf: kein Riss");
     float tief=0,nah=1;int n=0;
     for(int k=0;k<96;k++){
       r.DreheUm(r.mass.nr["spine_03"],Quaternion.Euler(0,Sin(k*.31f)*14f,Sin(k*.23f)*8f));
       Rahmen(1/24f,1440,900);
       if(k%12==0)yield return null;
       if(!p.kontur.bereit)continue;
       foreach(var e in b.enden){
         if(!e.An)continue;
         for(int i=Seidenband.Gerade+Seidenband.Rund+2;i<=Seidenband.N;i++){
           var q=e.bahn[i];var z=q;p.kontur.Stuetze(ref z,.0072f);
           tief=Max(tief,Vector3.Distance(q,z));n++;
         }
       }
       if(b.enden[0].An&&b.enden[1].An)for(int i=Seidenband.N-6;i<=Seidenband.N;i++)
         nah=Min(nah,Vector3.Distance(b.enden[0].bahn[i],b.enden[1].bahn[i]));
     }
     Log($"Bandlauf {w} · Eindringen {tief*1000:F2} mm · Proben {n} · Mindestabstand {nah*1000:F2} mm");
     Check(tief<.004f,"Bandlauf: Ende im Körper");
     Check(nah>.0005f,"Bandlauf: Enden durchkreuzen sich");
     p.Neu();
   }
   p.automatik=vorher;
   Log("Bandlauf · Endstücke bei Bewegung geprüft");
   Application.Quit(0);
 }
}
}
