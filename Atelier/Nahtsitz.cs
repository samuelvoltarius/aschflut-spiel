using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 // Mittelnaht am Saum vorn: durchgehend, deckend, ohne Lücke und Sprung,
 // bei allen drei Figuren, mehreren Posen und beim Lagenwechsel.
 IEnumerator Nahtsitz(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   int geprueft=0;
   foreach(int nr in new[]{1,2,0}){
     if(rolle!=nr)Modell(nr);
     held.wetter.wind=0;Ausschnitt(0,true);versteckt=true;
     foreach(string pose in new[]{"atelier","tango","sprung","atelier"}){
       SpielerPose(pose);
       for(int j=0;j<2;j++){
         // Zweiter Durchlauf mit abgelegter Schärpe: gleiche Naht, gleiche Deckung.
         held.lagen[0]=j==1;held.lagen[1]=false;
         for(int k=0;k<14;k++){Rahmen(1/24f,1440,900);if(k%7==6)yield return null;}
         string wo=$"{nr}/{pose}/{j}";
         var f=held.futter;var z=f.mitte;
         Check(f.unten&&z.ausgabe.enabled&&f.netz.enabled,"Naht fehlt "+wo);
         var m=z.Messung;var v=m.vertices;var nm=m.normals;
         const int R=11,V=54,PU=12,PV=24;
         Check(v.Length==R*(V+1)+(PU+1)*(PV+1),"Nahtgitter verändert "+wo);
          for(int a=R*(V+1);a<v.Length;a++)Check(float.IsFinite(v[a].x)&&float.IsFinite(v[a].y)&&float.IsFinite(v[a].z),"Platte nicht endlich "+wo);
         Vector3 vor=Vector3.zero;Vector3 nvor=Vector3.zero;
         for(int i=0;i<=V;i++){
           Vector3 mitte=Vector3.zero,n=Vector3.zero;
           for(int u=0;u<R;u++){
             var p=v[i*R+u];
             Check(float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z),"Naht nicht endlich "+wo);
             mitte+=p/R;n+=nm[i*R+u];
           }
           float breite=(v[i*R]-v[i*R+R-1]).magnitude;
           Check(breite>.008f&&breite<.07f,$"Nahtbreite {breite:F4} bei Reihe {i} {wo}");
           n.Normalize();
           if(i>0){
             Check((mitte-vor).magnitude<.04f,$"Naht unterbrochen bei Reihe {i} {wo}");
             Check(Vector3.Dot(n,nvor)>.2f,$"Naht knickt bei Reihe {i} {wo}");
           }
           vor=mitte;nvor=n;
         }
         geprueft++;
       }
     }
     held.lagen[0]=false;
     // Lagenwechsel: nach jedem Schnitt bleibt die Naht sichtbar und deckend.
     int alt=held.schnitt;
     for(int s=0;s<Futter.Namen.Length;s++){
       held.schnitt=s;held.Anziehen();Rahmen(1/24f,1440,900);yield return null;
       Check(held.futter.unten&&held.futter.mitte.ausgabe.enabled,"Naht fehlt nach Schnittwechsel "+nr+"/"+s);
       Check(held.futter.mitte.Messung.bounds.size.sqrMagnitude>1e-6f,"Naht ohne Fläche "+nr+"/"+s);
     }
     held.schnitt=alt;held.Anziehen();Rahmen(1/24f,1440,900);yield return null;
   }
   Log($"Nahtsitz OK · {geprueft} Messungen");Application.Quit(0);
 }
}
}
