using System;
using UnityEngine;
using System.IO;
using System.Collections;
using System.Runtime.InteropServices;
using static UnityEngine.Mathf;

namespace Aschflut {
public partial class Ablauf {
 IEnumerator Bogenprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    foreach(int i in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=i)Modell(i);
       var h=held;h.pflege.automatik=false;
       var r=h.rig;var hair=h.haar;
       h.brille=true;h.Anziehen();h.wetter.Normal();h.klima.Reset();
       Ausschnitt(1,true);versteckt=true;
       var pose=new Vector4[hair.Knoten];
       var dest=new byte[pose.Length*16];
       int q=hair.wahl;float maxSpitze=0;
       void Messen(string name){
           hair.Ausgabe.GetData(pose);
           double sum=0;float maxAbweichung=0;
           for(int j=0;j<hair.Knoten;j++){
              var a=pose[j];float d=a.x*a.x+a.y*a.y+a.z*a.z;
              sum+=d;maxAbweichung=Max(maxAbweichung,d);
           }
           float rms=(float)Math.Sqrt(sum/hair.Knoten);
           maxSpitze=Max(maxSpitze,Sqrt(maxAbweichung));
           Check(rms>0&&rms<45&&maxSpitze<50,"Entgleiste Haarkurve");
           if(Flag("--messen")){
              var pin=GCHandle.Alloc(pose,GCHandleType.Pinned);
              try{Marshal.Copy(pin.AddrOfPinnedObject(),dest,0,dest.Length);}
              finally{pin.Free();}
              File.WriteAllBytes(Path.Combine(report,"Faser"+q+name+".bin"),dest);
           }
           Log($"Knoten {q}{name} · {hair.Schritte} Schritte · RMS {rms:F4} · Spitze {Sqrt(maxAbweichung):F4} mm · nass {h.klima.haar:F3}");
       }
       using(var b=new Proben(425,458,3,2)){
          for(int k=0;k<6;k++){
             string key=new[]{"atelier","laufen","sprung","brille","brille","mond"}[k];
             float goal=new[]{.63f,.83f,1.08f,.95f,1.79f,1.95f}[k];
             if(k!=4)SpielerPose(key);
             if(k==5){h.klima.Reset(.89f);h.wetter.regen=.72f;}
             h.wetter.wind=k==0?.45f:k==2?7.1f:k==5?12:2.8f;
             int fps=Flag("--schnell")?120:Flag("--langsam")?30:60;
             int n=RoundToInt((k==4?goal-.95f:goal)*fps);
             for(int j=0;j<n;j++){
                Rahmen(1f/fps,1440,900);
                if((j+1)%5==0)yield return null;
             }
             yield return null;
             Messen(k.ToString());
             if(k==1){
                var vor=(Vector4[])pose.Clone();int at=hair.Schritte;
                still=true;for(int z=0;z<4;z++)Rahmen(.032f,1440,900);
                still=false;hair.Ausgabe.GetData(pose);
                Check(at==hair.Schritte,"Haar läuft in Pause weiter");
                for(int l=0;l<pose.Length;l++)if(!pose[l].Equals(vor[l]))throw new Exception("Abweichung in Pause");
                Log("Haarpause exakt "+pose.Length);
             }
             film.druck=null;
             PortraetBlick(r.Kopf-Vector3.up*(k==2?.021f:0),.0f,k==0?.489f:k==1?-1.608f:k==2?-.975f:k==3?1.29f:k==4?.957f:-2.383f,k==5&&q!=1?.547f:.312f);
             b.Bild(cam,k);
             if((k==0||k==3||k==5)&&Flag("--messen"))Foto("Haar"+q+k,830,910);
             film.druck=u;
          }
          b.Sichern("Haare"+q);
       }
       Check(maxSpitze>.37f,"Keine sichtbare Haarbewegung");
    }
    ZumTitel();Log("Kammprobe OK");Application.Quit(0);
 }
}
}
