using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Prüfhilfe --beinprobe (O126): 24 s Ruhestand der Spielfigur bei fester Kamera.
// Misst seitlichen Fuß-, Knie- und Hüftabstand sowie die Breite der Netze auf Höhe der Hosenbeine, alles im Maß der Figur.
// Einmal mit und einmal mit --ohne-leben laufen lassen: gleicher Bau, gleiche Kamera, alte Haltung gegen neue.
public partial class Ablauf {
 IEnumerator Beinprobe(){
  Bereit();var de=System.Globalization.CultureInfo.InvariantCulture;
  foreach(var (name,klasse) in new[]{("stab",0),("flut",Flutlehre.Klasse)}){if(klasse!=0&&Flag("--nurstab"))continue;
   int nr=Clamp(int.Parse(Arg("--person","0")),0,2);Fahrt f;if(nr>0){f=new Fahrt(nr,0,2,6088227);f.s.level=7;f.k.anfang=6;f.p.ort=f.g.altar.P;f.RolleWaehlen(KpRollen[klasse]);}else f=klasse==0?KpNeu(0,7).f:KpFertig(klasse,2,9).f;Einschiffen(f);yield return null;versteckt=true;
   f.k.gegner.Clear();f.k.strahlen.Clear();for(int i=0;i<240;i++){f.k.gegner.Clear();f.k.gefahr=0;Bildgang(Fahrt.Takt);}
   var r=held.rig;int a=GlNr("foot_l"),b=GlNr("foot_r"),k=GlNr("calf_l"),m=GlNr("calf_r"),o=GlNr("thigh_l"),p=GlNr("thigh_r");
   var kipp=new List<float>();var kvor=new List<float>();var fuss=new List<float>();var knie=new List<float>();var breit=new Dictionary<string,List<float>>();float huefte=Abs(r.stelle[o].x-r.stelle[p].x);var netz=new Mesh();var punkte=new List<Vector3>();
   var fest=held.ort.position;var vorn=held.ort.forward;float g=held.ort.lossyScale.y;
   for(int i=0;i<1440;i++){
    f.k.gegner.Clear();f.k.gefahr=0;versteckt=true;Bildgang(Fahrt.Takt);fuss.Add(Abs(r.stelle[a].x-r.stelle[b].x));knie.Add(Abs(r.stelle[k].x-r.stelle[m].x));kipp.Add(Abs(Atan2(r.stelle[p].y-r.stelle[o].y,r.stelle[p].x-r.stelle[o].x))*Rad2Deg);kvor.Add(Abs(r.stelle[k].z-r.stelle[m].z));
    if(i%60==30){
     float mitte=(r.stelle[o].y+r.stelle[p].y)*.5f;
     foreach(var s in held.ort.GetComponentsInChildren<SkinnedMeshRenderer>()){
      if(!s.enabled||!s.sharedMesh)continue;s.BakeMesh(netz,true);netz.GetVertices(punkte);float min=9,max=-9;int n=0;var w=held.ort.worldToLocalMatrix*s.transform.localToWorldMatrix;
      for(int j=0;j<punkte.Count;j++){var q=w.MultiplyPoint3x4(punkte[j]);if(q.y<mitte-.10f||q.y>mitte+.02f)continue;min=Min(min,q.x);max=Max(max,q.x);n++;}
      if(n<12)continue;if(!breit.TryGetValue(s.name,out var l))breit[s.name]=l=new List<float>();l.Add(max-min);
     }
    }
    if(i%240==120){
     foreach(bool nah in new[]{false,true}){var ziel=fest+Vector3.up*(nah?.62f:.95f)*g;cam.transform.position=ziel+Quaternion.Euler(0,-10,0)*vorn*(nah?3.6f:5.4f)*g;cam.transform.LookAt(ziel);cam.fieldOfView=nah?24:30;yield return null;Foto($"Bein-{name}-{(nah?"nah":"ganz")}-{i/240}",900,1125);}
    }
   }
   float Wert(List<float> l,float t){l.Sort();return l[Min(l.Count-1,(int)(l.Count*t))];}
   Log(string.Format(de,"BEINE | {0} | leben {1} | Becken gekippt {7:F1} Grad | ein Knie vor {8:F3} m | Fuß kleinster {9:F3} | Hüftgelenke {2:F3} | Fuß Mitte {3:F3} größter {4:F3} | Knie Mitte {5:F3} größter {6:F3} m",name,held.rig.leben!=null,huefte,Wert(fuss,.5f),Wert(fuss,.99f),Wert(knie,.5f),Wert(knie,.99f),Wert(kipp,.5f),Wert(kvor,.5f),Wert(fuss,.01f)));
   foreach(var x in breit)Log(string.Format(de,"BEINE | {0} | Netz {1} | Breite Mitte {2:F3} größte {3:F3} m",name,x.Key,Wert(x.Value,.5f),Wert(x.Value,.99f)));
  }
  Log("BEINE | fertig");Application.Quit(0);
 }
}
}
