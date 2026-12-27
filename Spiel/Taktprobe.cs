using UnityEngine;
using System;
using System.Collections;
using System.IO;
using System.Globalization;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Taktprobe(){
   Application.runInBackground=true;Bereit();ZumTitel();yield return null;
   var d=CultureInfo.InvariantCulture;
   var paare=new FrameTiming[1];
   int n=int.TryParse(Arg("--dauer","108"),out var anzahl)?Clamp(anzahl,20,600):108;
   int w=Screen.width,h=Screen.height;
   float schritt=Flag("--echtzeit")?1f/30:1f/60;
   Log($"Taktprobe · Simulationsschritt {schritt*1000:F3} ms");
   Log($"Taktprobe · {w} × {h} · AA {QualitySettings.antiAliasing} · {SystemInfo.graphicsDeviceType} · DXR {strahlen} · Synchronisation {QualitySettings.vSyncCount}");
   var werte=new double[n];var gpu=new double[n];var cpu=new double[n];
   double Q(double[] a,float p){var kopie=(double[])a.Clone();Array.Sort(kopie);return kopie[RoundToInt((n-1)*p)];}
   using(var datei=new StreamWriter(Path.Combine(report,"Bildzeiten.csv"))){
    datei.WriteLine("Szene,Bild,Rahmen_ms,Bild_ms,GPU_ms,Haarzahl");
    foreach(int ort in new[]{0,1,2,3}){
      if(ort==3){ZumAtelier(0);Ausschnitt(0,true);versteckt=true;}
      else{
         var f=new Fahrt((ort+1)%3,0,Min(1,ort),duell:ort==2);
         f.s.stil=ort;
         Einschiffen(f);
      }
      yield return null;
      RenderTexture flaeche=null;
      if(Application.isBatchMode||Flag("--intern")){
         flaeche=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,Max(1,QualitySettings.antiAliasing));
         cam.targetTexture=flaeche;
      }
      int vor=0;
      for(int i=-24;i<n;i++){
         var a=Time.realtimeSinceStartupAsDouble;
         if(i==0)vor=film.ausgaben;
         FrameTimingManager.CaptureFrameTimings();
         if(ort==2){
            var f=fahrt;
            if(f.k.gegner[0].hp>0&&i%13==0)f.Wirke(0,f.k.gegner[0].ort,Vector2.zero);
         }
         Rahmen(schritt,w,h);
         var b=Time.realtimeSinceStartupAsDouble;
         if(flaeche)cam.Render();
         yield return null;
         var c=Time.realtimeSinceStartupAsDouble;
         if(i<0)continue;
         cpu[i]=(b-a)*1000;werte[i]=(c-a)*1000;
         gpu[i]=FrameTimingManager.GetLatestTimings(1,paare)>0?paare[0].gpuFrameTime:0;
         datei.WriteLine(ort+","+i+","+cpu[i].ToString("F4",d)+","+werte[i].ToString("F4",d)+","+gpu[i].ToString("F4",d)+","+held.haar.menge);
      }
      if(flaeche){cam.targetTexture=null;RenderTexture.ReleaseTemporary(flaeche);}
      double sum=0;foreach(var value in werte)sum+=value;
      Log($"Zeiten {ort} · {film.ausgaben-vor}/{n} Ausgaben · {1000*n/sum:F1} Bilder/s · Median {Q(werte,.5f):F2} ms · p95 {Q(werte,.95f):F2} ms · Update {Q(cpu,.5f):F2} · GPU {Q(gpu,.5f):F2}");
      datei.Flush();
      Check(film.ausgaben-vor==n,"Keine vollständige Bildausgabe");
      Foto("Takt"+ort,w,h);
      if(Flag("--schliessen")&&ort==0){
         Log("Taktprobe OK · direktes Schließen im Abenteuer");
         Application.Quit(0);yield break;
      }
      ZumTitel();yield return null;
    }
   }
   Log("Taktprobe OK");Application.Quit(0);
 }
}
}
