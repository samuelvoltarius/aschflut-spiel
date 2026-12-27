using System.Collections;
using UnityEngine;
namespace Aschflut {
// Regressionstest des Tageslebens der Talfauna: Lagen je Art, Lagerruhe,
// Budget, Bodenhaftung und Unabhängigkeit von der Bildrate.
// Läuft auf einer eigenen Fahrt und schreibt nicht in Spielstände.
public partial class Ablauf {
 IEnumerator Wildprobe(){
   // 1. Tagesplan je Art (rein rechnerisch).
   Check(TalfaunaTal.Wunschlage(0,.3f,.5f)==0,"Vogel soll tagsüber Futter suchen");
   Check(TalfaunaTal.Wunschlage(0,.8f,.5f)==2,"Vogel soll nachts schlafen");
   Check(TalfaunaTal.Wunschlage(1,.4f,.5f)==3,"Hase soll mittags rasten");
   Check(TalfaunaTal.Wunschlage(1,.7f,.5f)==0,"Hase soll abends äsen");
   Check(TalfaunaTal.Wunschlage(1,.05f,.5f)==1,"Hase soll im Morgengrauen trinken");
   yield return null;

   // 2. Bestand: Budget und ruhiges Lager.
   var f=new Fahrt(0,0,2);
   var g=f.g;
   Check(g.Bruch,"Wildprobe braucht den Glockenbruch");
   var tal=new TalfaunaTal(f,(a,b,r)=>false);
   Check(tal.tiere.Count>=90&&tal.tiere.Count<=TalfaunaTal.MaxTiere+10,"Tierbestand außerhalb des Budgets: "+tal.tiere.Count);
   int amLager=0;
   foreach(var t in tal.tiere)if((t.ort-g.altar.P).sqrMagnitude<12*12)amLager++;
   Check(amLager<=3,"Zu viele Tiere am Lager: "+amLager);
   Log($"Wildprobe · {tal.tiere.Count} Tiere · am Lager {amLager}");
   yield return null;

   // 3. Tag und Nacht, mit grober und feiner Zeitschritt-Teilung.
   int[] tagVogel=new int[2],nachtVogel=new int[2],tagHase=new int[2],schutz=new int[2];
   float[] dts={.02f,.1f};
   for(int v=0;v<2;v++){
      var t2=new TalfaunaTal(f,(a,b,r)=>false);
      f.k.zeit=0;
      for(int s=0;s<(int)(40/dts[v]);s++){t2.Schritt(f,dts[v]);f.k.zeit+=dts[v];}
      foreach(var t in t2.tiere){
         if(t.art==0&&t.lage==0)tagVogel[v]++;
         if(t.art==1&&t.lage!=2)tagHase[v]++;
      }
      f.k.zeit=.5f*TalfaunaTal.TagLaenge; // Phase .75 = Nacht
      for(int s=0;s<(int)(90/dts[v]);s++){t2.Schritt(f,dts[v]);f.k.zeit+=dts[v];}
      foreach(var t in t2.tiere){
         if(t.art==0&&t.lage==2)nachtVogel[v]++;
         if(t.hatSchutz)schutz[v]++;
         Check(t.ort.x>g.min.x-1&&t.ort.x<g.max.x+1&&t.ort.y>g.min.y-1&&t.ort.y<g.max.y+1,"Tier außerhalb des Geländes");
         Check(!float.IsNaN(t.ort.x+t.ort.y+t.hoch),"Tier mit ungültiger Position");
         if(!t.unterwegs&&t.art<2)Check(g.Frei(t.ort,.2f,true),"Tier steht im Hindernis");
      }
      f.k.zeit=0;
   }
   Check(tagVogel[0]>0&&tagVogel[1]>0,"Keine Vögel auf Futtersuche am Tag");
   Check(nachtVogel[0]>0&&nachtVogel[1]>0,"Keine Vögel im Nachtlager");
   Check(Mathf.Abs(nachtVogel[0]-nachtVogel[1])<=Mathf.Max(3,nachtVogel[0]/3),"Nachtlager hängt von der Bildrate ab: "+nachtVogel[0]+"/"+nachtVogel[1]);
   Log($"Wildprobe · Vögel Tag {tagVogel[0]}/{tagVogel[1]} · Nacht {nachtVogel[0]}/{nachtVogel[1]} · Hasen aktiv/rastend {tagHase[0]}/{tagHase[1]} · Unterschlupf {schutz[0]}/{schutz[1]}");
   yield return null;

   // 4. Fluchtreiz bleibt auch im Schlaf: Annäherung weckt einen Vogel.
   var tal3=new TalfaunaTal(f,(a,b,r)=>false);
   f.k.zeit=.5f*TalfaunaTal.TagLaenge;
   for(int s=0;s<600;s++){tal3.Schritt(f,.1f);f.k.zeit+=.1f;}
   bool gewarnt=false;
   var alt=f.p.ort;
   foreach(var t in tal3.tiere){
      if(t.art!=0||t.unterwegs||t.lage!=2)continue;
      f.p.ort=t.ort+Fahrt.Richtung(t.winkel+.3f)*.4f;
      for(int s=0;s<60&&!gewarnt;s++){tal3.Schritt(f,.05f);gewarnt=t.unterwegs&&t.flieht||t.aufmerksam>0;}
      break;
   }
   f.p.ort=alt;
   Check(gewarnt,"Schlafender Vogel reagiert nicht auf Annäherung");
   Log("Wildprobe OK · Grenzen: Wasser/Unterschlupf aus Gelände abgeleitet, Tageslänge 300 s eigene Uhr, keine NPC-Liste (Altar/Schreine als Meidepunkte)");
   yield break;
 }
}
}
