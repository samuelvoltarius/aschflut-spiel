using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using System.Globalization;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Trittprobe(){
   Bereit();ZumAtelier(1);
   Lichtprobe();
   using(var outp=new StreamWriter(Path.Combine(report,"Stand.csv"))){
   outp.WriteLine("figur;schuh;clip;frame;sek;boden;hoehe;seite;ferse;ballen;spitze;auflage;fuss;huefte;keil;vorn;flaeche;druck");
   foreach(int nr in Flag("--alle")?new[]{1,0,2}:new[]{1}){
    if(nr!=rolle)Modell(nr);
    var h=held;var r=h.rig;
    var leg=r.beine;
    var mat=new List<Vector3>();leg.sharedMesh.GetUVs(4,mat);
    var probe=new Mesh();var v=new List<Vector3>();
    versteckt=true;
    Gangnetz netz=null;
    using(var blatt=new Proben(435,336,3,2)){
     for(int art=0;art<2;art++){
      for(int i=1;i<5;i++)h.lagen[i]=false;
      h.lagen[4]=Flag("--socken");h.lagen[5]=art==0;
      h.Anziehen();folge="atelier";abschnitt=.25f;
      Ausschnitt(4,true);
      for(int j=0;j<8;j++)Rahmen(.032f,1440,900);
      boden=Sohlen();saal.Tick(boden);
      for(int j=0;j<3;j++){
       visier=zielWinkel=new[]{.211f,1.486f,2.896f}[j];
       zoom=zoomZiel=j==1?.259f:.313f;
       neig=zielNeigung=j==1?.038f:.273f;
       glatt=false;Rahmen(.019f,1440,900);yield return null;
       blatt.Bild(cam,art*3+j);
       if(nr==1&&j==1)Foto("Fuss"+art,776,632);
      }
      if(Flag("--messen")){
        MesseNetz($"Stand{nr}_{art}");
        if(art==0)using(var bw=new BinaryWriter(File.Create(Path.Combine(report,$"Einlage{nr}.bin"))))
          foreach(var e in h.tritt.bett)e.Probe(bw);
      }
      var clips=Flag("--schritte")?new[]{"atelier","gehen","laufen","sprung","mond","tango"}:new[]{"atelier"};
      foreach(string name in clips){
        int count=name=="atelier"?3:name=="sprung"?56:name=="mond"||name=="tango"?54:28;
        for(int i=0;i<count;i++){
         float zeit=name=="atelier"?.12f+i*.71f:r.Clip(name).duration*i/count;
         h.Pose(name,zeit,1/30f,false,0);
         if(Flag("--gangnetz")&&Flag("--socken")&&(i%Mathf.Max(1,count/4)==0||(name=="sprung"&&Flag("--dicht")))){
           netz??=new Gangnetz(Path.Combine(report,$"Gang{nr}.geo"),h);netz.Frame(art,name,i);
         }
         for(int s=0;s<2;s++){
           var side=s==0?"l":"r";
           var target=art==1?leg:(SkinnedMeshRenderer)h.typ["Sandale."+side];
           target.BakeMesh(probe,true);probe.GetVertices(v);
           var tp=h.ort.worldToLocalMatrix*target.localToWorldMatrix;
           float a=9000,b=9000,c=9000;
           int contacts=0;
           for(int j=0;j<v.Count;j++){
             if(art==1&&(mat[j].y>.2f||s==0!=(mat[j].x>0)))continue;
             var p=tp.MultiplyPoint3x4(v[j]);
             float gap=1000*(p.y-boden);
             if(gap<1.2f)contacts++;
             float z=(Quaternion.Inverse(r.drehung[r.mass.nr["foot_"+side]])*(p-r.Lokal("foot_"+side)-Vector3.up*r.hoehe)).z;
             if(art==1)z=mat[j].z-.00604f;
             if(z<.036f)a=Min(a,gap);else if(z<.136f)b=Min(b,gap);else c=Min(c,gap);
           }
           var line=FormattableString.Invariant($"{nr};{art};{name};{i};{zeit:F4};{boden*1000:F3};{r.hoehe*1000:F2};{side};{a:F3};{b:F3};{c:F3};{contacts};{(r.Lokal("foot_"+side).y+r.hoehe)*1000:F3};{(r.Lokal("pelvis").y+r.hoehe)*1000:F3};{h.tritt.bett[s].hinten*1000:F3};{h.tritt.bett[s].vorn*1000:F3};{h.tritt.bett[s].kontakt:F4};{h.tritt.bett[s].druck*1000:F3}");
           outp.WriteLine(line);
           if(name=="atelier"&&i==0)Log("Sohle "+line);
         }
         if(i%20==10)yield return null;
        }
      }
     }
     blatt.Sichern("Stand"+nr);
    }
    netz?.Dispose();Destroy(probe);
   }
   }
   Log("Trittprobe · Ende");Application.Quit(0);
 }
}
}
