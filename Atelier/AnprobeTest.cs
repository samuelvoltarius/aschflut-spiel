using System;
using UnityEngine;
using System.IO;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator AnprobeTest(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   foreach(int q in new[]{1,0,2}){
     if(rolle!=q)Modell(q);
     Ausschnitt(2,true);versteckt=false;leiste=1;
     Rahmen(.034f,1440,900);
     yield return null;
     Check(held.futter.oben==!held.lagen[0]&&held.futter.unten==!held.lagen[1]&&held.futter.netz.enabled==(held.futter.oben||held.futter.unten),"Unterwäsche unter getragenem Kleid");
     Check(held.futter.unten||!held.futter.mitte.ausgabe.enabled,"Steg unter getragener Schärpe");
     Check(held.licht==Vector4.zero,"Licht am intakten Kleid");
     Umschalten(1);Rahmen(.034f,1440,900);
     foreach(var pair in held.gruppe){
        string n=pair.Key.name;
        if(n.StartsWith("Seitenriemen")||n.StartsWith("Taillen")||n.StartsWith("Seitenkette")||n.Contains("Halter")||n.Contains(" Riemen")||n=="Rückenspange")
          Check(!pair.Key.enabled,"Band ohne Schärpe "+n);
     }
     Check(held.futter.unten==!held.lagen[1]&&(held.futter.unten||!held.futter.mitte.ausgabe.enabled),"Steg bei Schärpe falsch");
     Umschalten(1);Rahmen(.034f,1440,900);
     Foto("Schnitt"+q,1440,900);
     var mat=held.stoff["lining"];
     Check(mat.GetInt("_Art")==1&&mat.GetFloat("_ZWrite")>.99f&&held.rig.haut.enabled,"Grundschicht fehlt");
     // Retain a continuous opaque base and show each complete costume.
     for(int j=0;j<4;j++)Umschalten(j);
     foreach(var pair in held.gruppe){
       if(pair.Key.name.Contains("Halter")||pair.Key.name.Contains(" Riemen")||pair.Key.name=="Rückenspange")
         Check(!pair.Key.enabled,"Einzelstück ohne Gürtel "+pair.Key.name);
     }
     held.ruecken=true;versteckt=true;leiste=0;
     int k=0;
     using(var b=new Proben(272,458,7,2)){
       foreach(float yaw in new[]{.12f,2.973f}){
        for(int i=0;i<7;i++){
          held.schnitt=i;held.farbe=(i+q)%7;held.Anziehen();
          visier=zielWinkel=yaw;glatt=false;
          Rahmen(.032f,1440,900);yield return null;
          Check(held.futter.netz.enabled==(held.futter.oben||held.futter.unten)&&held.stoff["skin"].GetVector("_Lagen").z==i,"Schnitt fehlt");
          Check(held.rig.haut.enabled&&held.rig.haut.sharedMesh.subMeshCount>=3,"Futter beim Umschalten");
          b.Bild(cam,k++);
        }
       }
       b.Sichern("Kollektion"+q);
     }
     held.schnitt=1;held.farbe=1;held.Anziehen();
     visier=zielWinkel=.12f;glatt=false;Rahmen(.032f,1440,900);
     yield return null;
     if(System.Array.IndexOf(Environment.GetCommandLineArgs(),"--messen")>=0)MesseNetz("Bein"+q);
     using(var b=new Proben(386,346,3,1)){
       int j=0;
       foreach(float yaw in new[]{.08f,1.52f,3.055f}){
         PortraetBlick(held.ort.TransformPoint(new Vector3(0,.95f,0)),.033f,yaw,.327f);
         b.Bild(cam,j++);
       }
       b.Sichern("Passform"+q);
     }
     if(Flag("--stichbild")){
       using(var b=new Proben(536,480,3,2)){
          try{
            int j=0;
            for(int i=0;i<2;i++){
              Shader.SetGlobalFloat("_Nahtprobe",i);
              foreach(float yaw in new[]{3.055f,PI,3.54f}){
                PortraetBlick(held.ort.TransformPoint(new Vector3(0,.945f,0)),.033f,yaw,.318f);
                b.Bild(cam,j++);
              }
            }
          }finally{Shader.SetGlobalFloat("_Nahtprobe",0);}
          b.Sichern("Rand"+q);
       }
     }
     if(Flag("--sitze")){
       using(var b=new Proben(318,482,4,2)){
         int j=0;
         foreach(var move in new[]{"gehen","laufen","sprung","mond"}){
            float len=held.rig.Clip(move).duration;
            held.schnitt=new[]{0,6,2,5}[j/2];
            SpielerPose(move);
            Ausschnitt(2,true);
            for(int frame=0;frame<2;frame++){
              float t=len*(frame==0?.23f:.64f);
              if(frame==0)held.rig.Wechsel(move,0);
              abschnitt=t-.034f;visier=zielWinkel=frame==0?.63f:2.537f;glatt=false;
              Rahmen(.034f,1440,900);
              held.Pose(move,t,.018f,false,0);
              spiegel.Tick();yield return null;
              if(Flag("--beinmessung")&&(move=="gehen"||move=="sprung"||move=="mond"))MesseNetz("Bein"+q+move+frame);
              Log("Bund "+q+" "+move+frame+" "+held.strick.seiten[0].luecken+"/"+held.strick.seiten[1].luecken);
              var r=held.rig;
              var p=r.Welt("pelvis");
              PortraetBlick(p+new Vector3(0,.039f,0),.074f,visier,.969f,17);
              b.Bild(cam,j++);
            }
         }
         b.Sichern("Bewegung"+q);
       }
       SpielerPose("atelier");Ausschnitt(2,true);visier=zielWinkel=.12f;glatt=false;
       for(int j=0;j<20;j++)Rahmen(.032f,1440,900);
     }
     if(q==1){
       held.schnitt=6;held.farbe=1;held.Anziehen();
       Ausschnitt(1,true);
       for(int j=0;j<12;j++)Rahmen(.032f,1440,900);
       yield return null;Foto("Stoff",760,892);
     }
     if(q==1){
       using(var probes=new Proben(332,545,3,1)){
         int pos=0;held.schnitt=3;held.farbe=4;held.Anziehen();
         Rahmen(.017f,1440,900);
         foreach(float d in new[]{.08f,.56f,1f}){
           held.tuell=d;held.futter.Tick();
           yield return null;
           PortraetBlick(held.ort.TransformPoint(new Vector3(0,1.235f,0)),.033f,.06f,.605f);
           probes.Bild(cam,pos++);
         }
         probes.Sichern("Dichte");
       }
     }
     held.tuell=(q+2)*.13f;
     held.schnitt=q+2;held.Anziehen();Rahmen(.017f,1440,900);yield return null;
   }
   foreach(int q in new[]{0,2,1}){
     Modell(q);Ausschnitt(2,true);
     Rahmen(.017f,1440,900);yield return null;
     Check(Abs(held.tuell-(q+2)*.13f)<.0001f&&held.schnitt==q+2&&held.ruecken&&held.futter.netz.enabled==(held.futter.oben||held.futter.unten),"Rückkehr zur Anprobe");
     for(int j=0;j<4;j++)Umschalten(j);held.farbe=held.id;held.Anziehen();
     Rahmen(.034f,1440,900);yield return null;
     Check(held.futter.oben==!held.lagen[0]&&held.futter.unten==!held.lagen[1]&&held.futter.netz.enabled==(held.futter.oben||held.futter.unten)&&(held.futter.unten||!held.futter.mitte.ausgabe.enabled),"Falsche Lagen beim Wiederanlegen");
     var lagen=held.stoff["skin"].GetVector("_Lagen");
     Check(lagen.x==(held.lagen[0]?0:1)&&lagen.y==(held.lagen[1]?0:1)&&held.licht==Vector4.zero,"Falsche Materiallage nach Rückkehr");
   }
   ZumTitel();Log("21 Schnitte, Rückkehr und Neuaufbau OK");Application.Quit(0);
 }
}
}
