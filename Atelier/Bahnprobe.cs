using UnityEngine;
using System.Collections;
using System.Collections.Generic;
namespace Aschflut {
public partial class Ablauf {
 // Seitenschluss der Satinbahnen: je Seite und je Höhenband (an den Ankerkanten
 // der Bahn) muss die gebackene Satinkante die Rumpfhaut auf derselben Seite
 // erreichen (kein Spalt) und darf sie nicht übermäßig überragen.
 // Haut = gebackenes Hautnetz, ohne Arm-/Schulter-/Handknochen (Gewichte),
 // nur Vorderseite (verdeckte Rückseite ausgeschlossen).
 static bool ArmKnochen(string n){
   if(n==null)return false;
   return n.Contains("arm")||n.Contains("clavicle")||n.Contains("shoulder")||n.StartsWith("hand")
     ||n.StartsWith("index")||n.StartsWith("pinky")||n.StartsWith("middle")||n.StartsWith("ring")||n.StartsWith("thumb");
 }
 IEnumerator Bahnprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);versteckt=true;
   // Höhenbänder (Spielerraum y) mit halber Breite: unterer Anker, Mitte, oberer Anker.
   float[] band={1.27f,1.33f,1.39f,1.44f};const float halb=.012f;
   const float spalt=.001f,ueber=.02f;
   for(int q=0;q<3;q++){
     if(rolle!=q)Modell(q);
     var h=held;h.schaden.reaktion=false;h.pflege.automatik=false;
     h.lagen[0]=true;h.Anziehen();h.futter.Tick();
     for(int i=0;i<3;i++)Rahmen(.032f,1440,900);
     yield return null;
     var hr=h.rig.haut;
     var knochen=hr.bones;var gew=hr.sharedMesh.boneWeights;
     var arm=new bool[knochen.Length];
     for(int k=0;k<knochen.Length;k++)arm[k]=knochen[k]!=null&&ArmKnochen(knochen[k].name);
     var hn=new Mesh();hr.BakeMesh(hn);
     var hm=hr.transform.localToWorldMatrix;
     var hv=hn.vertices;
     float zm=h.rig.Lokal("spine_03").z;
     var haut=new List<Vector3>();
     for(int j=0;j<hv.Length&&j<gew.Length;j++){
       var g=gew[j];
       float a=(arm[g.boneIndex0]?g.weight0:0)+(arm[g.boneIndex1]?g.weight1:0)+(arm[g.boneIndex2]?g.weight2:0)+(arm[g.boneIndex3]?g.weight3:0);
       if(a>.2f)continue;
       var w=h.ort.InverseTransformPoint(hm.MultiplyPoint3x4(hv[j]));
       if(w.z<zm)continue;
       haut.Add(w);
     }
     Log($"Bahnprobe · Figur {q} · Hautpunkte Rumpf vorn {haut.Count} / {hv.Length}");
     Check(haut.Count>50,"Bahnprobe Rumpfhaut vorhanden · "+q);
     for(int s=0;s<2;s++){
       string nm=s==0?"l":"r";
       var r=(SkinnedMeshRenderer)h.typ[s==0?"Satinbahn.l":"Satinbahn.r"];
       Check(r.enabled,"Satinbahn sichtbar · "+q);
       var netz=new Mesh();r.BakeMesh(netz);
       var m=r.transform.localToWorldMatrix;
       var sv=new List<Vector3>();float mitte=0;
       foreach(var v in netz.vertices){
         var w=h.ort.InverseTransformPoint(m.MultiplyPoint3x4(v));
         if(w.z<zm||w.y<1.2f||w.y>1.5f)continue;
         sv.Add(w);mitte+=w.x;
       }
       Check(sv.Count>0,$"Satinbahn Punkte vorn · Figur {q} · {nm}");
       if(sv.Count==0){Daten.Entferne(netz);continue;}
       float seite=Mathf.Sign(mitte);
       int gueltig=0;
       for(int b=0;b<band.Length;b++){
         float aussen=0,hautx=0;bool sa=false,ha=false;
         foreach(var w in sv){
           if(Mathf.Abs(w.y-band[b])>halb)continue;
           float x=w.x*seite;if(x<=0)continue;
           if(x>aussen){aussen=x;sa=true;}
         }
         if(!sa)continue;
         foreach(var w in haut){
           if(Mathf.Abs(w.y-band[b])>halb)continue;
           float x=w.x*seite;if(x<=0)continue;
           if(x>hautx){hautx=x;ha=true;}
         }
         if(!ha)continue;
         gueltig++;
         float diff=aussen-hautx;
         string t=$"Satinbahn seitlich · Figur {q} · {nm} · y {band[b]:F2} · Satin {aussen:F4} / Haut {hautx:F4} / Diff {diff*1000:F1} mm";
         Log(t);
         Check(diff>=-spalt,"Spalt: "+t);
         Check(diff<=ueber,"Überhang: "+t);
       }
       Check(gueltig>=3,$"Satinbahn Bänder ausgewertet · Figur {q} · {nm} · {gueltig}/{band.Length}");
       Daten.Entferne(netz);
     }
     Daten.Entferne(hn);
   }
   Log("Bahnprobe bestanden");
   Application.Quit(0);
 }
}
}
