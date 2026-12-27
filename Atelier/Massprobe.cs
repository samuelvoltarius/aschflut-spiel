using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Massprobe(){
    Bereit();ZumAtelier(0);versteckt=true;
    int posen=0;float global=0;
    var back=new Mesh();
    foreach(int nr in new[]{0,1,2}){
       if(nr!=rolle)Modell(nr);
       var h=held;
       var netze=h.teile.OfType<SkinnedMeshRenderer>().Where(x=>x==h.rig.beine||x.name.Contains("Halter")||x.name.Contains("Sandale")||x.name.Contains("Strumpf")||x.name.Contains("Spitzenband")).ToArray();
       string[] id=netze.Select(x=>x.name).ToArray();
       var werte=new List<string>{"Aktion;Zeit;Faktor;Schuhe;Skalierung;"+string.Join(";",id)};
       var vorlage=new Vector3[netze.Length][];
       var punkte=new List<Vector3>();
       foreach(var name in new[]{"ruhe","laufen","sprung","tango"}){
         float len=h.rig.Clip(name).duration;
         h.rig.Wechsel(name,0);
         for(int j=0;j<4;j++){
           float sec=(.09f+.25f*j)*len;
           bool high=j%2==0;h.lagen[4]=true;h.lagen[5]=high;
           h.ort.localScale=Vector3.one;h.Anziehen();
           h.Pose(name,sec,.033f,true,0);
           foreach(float k in new[]{1f,groesse,.708f}){
             h.ort.localScale=Vector3.one*k;
             h.Pose(name,sec,0,true,0);
             var line=new List<string>{name,sec.ToString("F4"),k.ToString("F3"),high?"hoch":"flach",h.ort.lossyScale.x.ToString("F4")};
             for(int z=0;z<netze.Length;z++){
                var r=netze[z];
                if(!r.enabled&&!h.strick.stoff.ContainsKey(r)){line.Add("");continue;}
                var mat=h.ort.worldToLocalMatrix*r.transform.localToWorldMatrix;
                if(h.strick.stoff.TryGetValue(r,out var stoff)){
                    if(!stoff.ausgabe.enabled){line.Add("");continue;}
                    mat=h.ort.worldToLocalMatrix*stoff.ausgabe.transform.localToWorldMatrix;
                    stoff.form.GetVertices(punkte);
                }else{r.BakeMesh(back,true);back.GetVertices(punkte);}
                if(k==1)vorlage[z]=new Vector3[punkte.Count];
                var alt=vorlage[z];float worst=0;
                for(int l=0;l<punkte.Count;l++){
                   var p=mat.MultiplyPoint3x4(punkte[l]);
                   if(k==1)alt[l]=p;
                   else worst=Max(worst,(alt[l]-p).sqrMagnitude);
                }
                line.Add((1000*Sqrt(worst)).ToString("F6"));
                global=Max(global,1000*Sqrt(worst));
             }
             werte.Add(string.Join(";",line));posen++;
           }
           h.ort.localScale=Vector3.one;
           yield return null;
         }
       }
       File.WriteAllLines(Path.Combine(report,"Mass"+nr+".csv"),werte);
    }
    Daten.Entferne(back);ZumTitel();Log($"Maßprüfung {posen} Stellungen · größte Abweichung {global:F5} mm");
    if(Flag("--streng"))Check(global<.06f,"Lokaler Sitz ist maßstabsabhängig");
    Application.Quit(0);
 }
}
}
