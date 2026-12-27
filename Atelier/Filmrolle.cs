using System.IO;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Filmrolle(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   int bild=0;
   int dauer=int.TryParse(Arg("--dauer"),out int val)?Clamp(val,2,12):6;
   int rate=int.TryParse(Arg("--rate"),out val)?Clamp(val,12,60):30;
   int breite=int.TryParse(Arg("--breite"),out val)?Clamp(val,450,1920):900;
   int hoch=breite*6/5;
   var field=RenderTexture.GetTemporary(breite,hoch,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,2);
   var frame=new Texture2D(breite,hoch,TextureFormat.RGB24,false,false);
   var vorher=RenderTexture.active;var alt=cam.targetTexture;
   try{
    foreach(int nr in Flag("--alle")?new[]{1,0,2}:new[]{rolle}){
      if(nr!=rolle)Modell(nr);
      versteckt=true;Ausschnitt(0,true);
      bool brille=Flag("--griff");
      if(brille){Ausschnitt(1,true);SpielerPose("brille");}
      for(int k=0;k<rate*dauer;k++){
       float s=(float)k/(rate*dauer);
       float at=s<.19f?0:s<.65f?SmoothStep(0,1,(s-.19f)/.46f):1-SmoothStep(0,1,(s-.65f)/.35f);
       zielWinkel=visier=Lerp(-.17f,-1.32f,at);
       zielNeigung=neig=Lerp(-.05f,.009f,at);
       zoomZiel=zoom=Lerp(.234f,.259f,at);
       if(brille){
        if(k==rate*dauer/2)SpielerPose("brille");
        zielWinkel=visier=.322f+.254f*Sin(2*PI*s);
        zielNeigung=neig=.013f;
        zoomZiel=zoom=.405f+.21f*SmoothStep(0,1,InverseLerp(.21f,.4f,Min(s,1-s)));
        versatz.y=.096f+Max(0,.614f-zoom)*1.32f;
       }
       if(Flag("--naht")){
         if(k==0){Ausschnitt(1,true);held.pflege.automatik=false;held.wetter.Normal();}
         if(k==RoundToInt(rate*.48f))AmBand(Pflege.Typ.Ziehen,0);
         if(k==RoundToInt(rate*4.93f))held.pflege.BandAb(Pflege.Typ.Schulter,0,.454f);
         if(k==RoundToInt(rate*5.44f))AmBand(Pflege.Typ.Schulter,0);
         zielWinkel=visier=.051f-.315f*Sin(PI*s);
         zielNeigung=neig=-.042f;
         zoomZiel=zoom=.619f+.132f*Sin(PI*s);
         versatz.y=-.011f;
       }
       if(Flag("--strumpffilm")){
          if(k==0){Ausschnitt(11,true);held.pflege.automatik=false;held.wetter.Normal();}
          if(k==RoundToInt(rate*.47f))StartPflege(Pflege.Typ.Bund,0);
          zielWinkel=visier=-.427f+.179f*Sin(PI*s);
          zielNeigung=neig=-.072f;
          zoomZiel=zoom=.692f;
          versatz.y=.171f;
       }
       if(Flag("--lichtfilm")){
          if(k==0){
             Ausschnitt(1,true);held.pflege.automatik=false;held.schaden.reaktion=false;
             held.wetter.Normal();held.klima.Reset();held.pflege.Teststueck();
          }
          if(k==RoundToInt(rate*.75f))held.schaden.Start(0,1);
          if(k==RoundToInt(rate*2.35f))held.schaden.Start(1,.907f);
          zielWinkel=visier=-.4f+.734f*SmoothStep(0,1,s);
          zielNeigung=neig=-.014f;
          zoomZiel=zoom=.928f+.025f*Sin(PI*s);
          versatz.y=-.014f;
       }
       if(Flag("--anprobefilm")){
          if(k==0){
             Faserprobe(true);Ausschnitt(2,true);held.pflege.automatik=false;
             held.schnitt=held.id==0?1:held.id==1?5:3;held.tuell=.285f;
             held.farbe=held.id==0?1:held.id==1?4:2;
             held.ruecken=true;held.Anziehen();
          }
          zielWinkel=visier=-.072f+2*PI*(s-.068f*Sin(2*PI*s));
          zielNeigung=neig=.008f;
          zoomZiel=zoom=1.419f;
          versatz.y=.035f;
       }
       if(Flag("--sprungfilm")){
          if(k==0){
             Ausschnitt(2,true);held.pflege.automatik=false;
             if(held.id==0){held.lagen[4]=held.lagen[5]=false;held.Anziehen();}
          }
          if(k==RoundToInt(rate*.48f))SpielerPose("sprung");
          float zeit=folge=="sprung"?abschnitt:0;
          float ab=SmoothStep(0,1,InverseLerp(.264f,.783f,zeit))*(1-SmoothStep(0,1,InverseLerp(1.218f,1.768f,zeit)));
          float tief=SmoothStep(0,1,InverseLerp(1.466f,1.858f,zeit))*(1-SmoothStep(0,1,InverseLerp(2.11f,2.788f,zeit)));
          zielWinkel=visier=(held.id==1?.418f:held.id==2?-1.018f:-.472f)+.14f*Sin(2*PI*s);
          zielNeigung=neig=.058f+.122f*tief;
          zoomZiel=zoom=1.511f+.264f*ab-.163f*tief;
          versatz=Vector2.zero;
       }
       if(Flag("--regenfilm")){
          if(k==0){
             Ausschnitt(2,true);leiste=3;labor=0;
             held.pflege.automatik=false;held.wetter.Normal();held.klima.Reset();
          }
          float sec=k/(float)rate;
          var w=held.wetter;
          float wetter=SmoothStep(0,1,InverseLerp(.37f,1.53f,sec))*(1-SmoothStep(0,1,InverseLerp(4.79f,6.1f,sec)));
          float glut=SmoothStep(0,1,InverseLerp(6.32f,7.77f,sec));
          w.regen=wetter;w.wind=.62f+1.79f*wetter;w.feuchte=.27f+.571f*wetter;
          w.hitze=.82f*glut;w.abstand=.784f;w.hoehe=1.046f;w.winkel=-92f;
          w.temperatur=15+8*glut;w.schweiss=0;
          zeitstufe=sec<6.12f?2.45f:6;
          zielWinkel=visier=.315f-.67f*SmoothStep(0,1,InverseLerp(1.49f,6.95f,sec));
          zielNeigung=neig=-.01f+.056f*Sin(PI*s);
          float full=SmoothStep(0,1,InverseLerp(1.8f,6.82f,sec));
          zoomZiel=zoom=.84f+.649f*full;
          versatz=new Vector2(glut*.229f,.401f*(1-full)+.014f);
          if(k%rate==0)Log($"Schauerfilm {sec:F1} · Regen {w.regen:F2} · Nässe {held.klima.stoff:P1} · links {held.klima.links:P1} · rechts {held.klima.rechts:P1}");
       }
       if(Flag("--mimik"))held.rig.ausdruck=k>rate*3?1:0;
       Rahmen(1f/rate,breite,hoch);
       yield return null;
       cam.targetTexture=field;cam.Render();
       RenderTexture.active=field;
       frame.ReadPixels(new Rect(0,0,breite,hoch),0,0,false);
       RenderTexture.active=vorher;cam.targetTexture=alt;
       File.WriteAllBytes(Path.Combine(report,"F"+bild.ToString("D5")+".jpg"),frame.EncodeToJPG(98));
       bild++;
       if(k%rate==0)Log("Drehprobe "+held.id+" "+bild);
      }
    }
   }finally{
     cam.targetTexture=alt;RenderTexture.active=vorher;
     RenderTexture.ReleaseTemporary(field);Destroy(frame);
   }
   Log("Drehprobe erfolgreich · "+bild);Application.Quit(0);
 }
}
}
