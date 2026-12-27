using System.Collections;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Hofprobe(int nr){
    var hf=gast.kopf.hof;
    var blick=hf.r;
    var schnitt=hf.mantel.sharedMesh;
    var codes=schnitt.uv3;
    var w=schnitt.boneWeights;
    var back=new Mesh();
    int count=0;
    float minPin=10,maxPin=0;
    using(var probes=new Proben(377,585,4,2)){
     var ansichtAlt=ansicht;Ausschnitt(2,true);
     for(int j=0;j<8;j++){
       folge=nr==3?j<3?"greet":j<6?"signal":"idle":j<3?"action":j<5?"react":j==5?"move":"idle";
       abschnitt=(j%3)*.614f+.283f;
       visier=zielWinkel=j==2?-1.251f:j==5?.845f:j>=6?3.019f-j*.289f*(j-6):.061f;
       if(j==6)visier=zielWinkel=3.10f;
       if(j==7)visier=zielWinkel=-1.512f;
       glatt=false;
       for(int i=1;i<=13;i++)Rahmen(.017f,1280,800);
       yield return null;
       probes.Bild(cam,j);
       if(nr==3){
          var lamp=hf.Laterne;
          Vector3 pin=lamp.position;
          Vector3 tr=lamp.InverseTransformPoint(hf.figur.TransformPoint(blick.stelle[10]+blick.drehung[10]*Hofstaat.Punkt+Vector3.up*blick.hoehe));
          Check(tr.sqrMagnitude<1e-10f,"Pin drift");
          int start=System.Array.FindIndex(w,b=>b.boneIndex0==109);
          float best=10;
          for(int i=0;i<2;i++){
           bool skala=i==1;
           hf.mantel.BakeMesh(back,skala);
           var pt=back.vertices;
           var trafo=lamp.worldToLocalMatrix*hf.mantel.transform.localToWorldMatrix;
           Vector3 Ende(int id){
              return .5f*(pt[id]+pt[id+9]);
           }
           var o=Ende(start);var x=Ende(start+29*19)-o;
           var mitte=o+.5f*x;
           float lokal=x.magnitude/.146f;
           float ab=Vector3.Distance(trafo.MultiplyPoint3x4(mitte),Vector3.zero);
           float nah=10;
           for(int k=0;k<pt.Length;k++){
              if(codes[k].x!=6||w[k].boneIndex0==109)continue;
              var v=(pt[k]-mitte)/lokal;
              if(Mathf.Abs(Vector3.Dot(v,x.normalized))>.068f)continue;
              nah=Mathf.Min(nah,Vector3.ProjectOnPlane(v,x).magnitude);
           }
           Log($"Hof {j}/{i} · Breite {lokal:F6} · Abweichung {1000*ab:F4} · Griff {1000*nah-10.68f:F4}");
           if(skala){Check(ab<.00001f&&Mathf.Abs(lokal-1)<.00001f,"Maß am Griff");best=nah;}
           else Check(Mathf.Abs(lokal-hf.figur.lossyScale.x)<.00001f,"Skala im Diagnosebild");
          }
          best=best*1000-10.68f;
          minPin=Mathf.Min(minPin,best);maxPin=Mathf.Max(maxPin,best);count++;
          if(j<3){
             PortraetBlick(pin,.31f-.39f*j,-.45f+j*1.04f,.144f,14);
             Foto("Hand"+j,806,744);
          }
       }
     }
     if(nr==3)Log($"Bügel · {count} Proben · Oberfläche in mm {minPin:F4} bis {maxPin:F4}");
     if(nr==3)Check(minPin>=0&&maxPin<.16f,"Laternenkontakt");
     probes.Sichern("Hof"+nr);
     Ausschnitt(ansichtAlt,true);
    }
    Daten.Entferne(back);
 }
 void Skalenprobe(){
    var kopie=new Mesh();
    var start=held.ort.localScale;
    foreach(var r in new[]{held.rig.beine,held.rig.haut,held.rig.kleid[0]}){
      var m=r.sharedMesh;
      var orig=m.vertices;var w=m.boneWeights;var b=m.bindposes;var d=r.bones;
      var frame=new Matrix4x4[b.Length];
      foreach(float k in new[]{1,1.326f,.738f}){
       held.ort.localScale=Vector3.one*k;
       for(int j=0;j<b.Length;j++)frame[j]=held.ort.worldToLocalMatrix*d[j].localToWorldMatrix*b[j];
       for(int i=0;i<2;i++){
         r.BakeMesh(kopie,i==1);
         var pos=kopie.vertices;
         var t=held.ort.worldToLocalMatrix*r.transform.localToWorldMatrix;
         float error=0;int n=0;
         for(int j=0;j<w.Length;j+=79){
           var v=w[j];
           var p=orig[j];
           var q=frame[v.boneIndex0].MultiplyPoint3x4(p)*v.weight0+frame[v.boneIndex1].MultiplyPoint3x4(p)*v.weight1+frame[v.boneIndex2].MultiplyPoint3x4(p)*v.weight2+frame[v.boneIndex3].MultiplyPoint3x4(p)*v.weight3;
           error+=Vector3.Distance(q,t.MultiplyPoint3x4(pos[j]));n++;
         }
         Log($"Skala {r.name} {k} · {i} · {error*1000/n:F5} mm zwischen Grundform und Mesh");
       }
      }
      held.ort.localScale=start;
    }
    Daten.Entferne(kopie);
 }
 IEnumerator Gastprobe(){
    Bereit();if(Flag("--nachlicht"))strahlen=false;ZumAtelier(3);versteckt=true;
    if(Flag("--nachlicht")&&Spiegel.Moeglich){
      Check(!spiegel.aktiv&&spiegel.Registriert(gast.kopf.haut)&&spiegel.Registriert(gast.kopf.hof.mantel),"Erststart mit Rasterlicht");
      Prueftaste(KeyCode.F9);Check(spiegel.aktiv,"Raytracing im Atelier nach Start ohne Strahlen");
    }
    foreach(int r in new[]{3,31}){
       if(rolle!=r)Modell(r);
       var k=gast.kopf;
       Check(k!=null&&k.Formen>=12,"Mimik fehlt bei "+r);
       for(int i=1;i<=gast.daten.satz.clips.Length;i++){
          Haltung(1);
          Check(folge==gast.daten.satz.clips[i%gast.daten.satz.clips.Length].name,"Rollensteuerung "+r);
       }
       Ausschnitt(0,true);
       for(int i=0;i<6;i++)Rahmen(.033333f,1280,800);
       yield return null;
       Foto("Gastkopf"+r,884,927);
       using(var probes=new Proben(326,403,4,1)){
          int j=0;
          foreach(float t in new[]{.36f,1.11f,1.91f,2.4f}){
             folge=r==3?"greet":"action";
             abschnitt=t-1/60f;
             visier=zielWinkel=j<2?-.032f:j==2?.859f:-1.115f;
             glatt=false;Rahmen(1/60f,1440,900);
             yield return null;
             probes.Bild(cam,j);
             Check(j==1?k.schluss>.93f:k.schluss<.31f,"Augenschluss "+r+" "+j);
             j++;
          }
          probes.Sichern("Antwort"+r);
       }
       Ausschnitt(1,true);Rahmen(1/60f,1280,800);yield return null;Foto("Blick"+r,1012,821);
       Ausschnitt(2,true);versteckt=false;Rahmen(1/60f,1440,900);yield return null;Foto("Ganz"+r,1440,900);versteckt=true;
       if(Flag("--hof"))yield return Hofprobe(r);
       if(Flag("--regen")){
          leiste=3;versteckt=false;labor=0;
          var regen=k.wetter;regen.regen=1;zeitstufe=12;
          Ausschnitt(1,true);
          for(int i=1;i<=27;i++)Rahmen(.033f,1440,900);
          yield return null;
          Foto("Gastwetter"+r,1440,900);
          Check(k.klima.haar>.561f&&k.klima.stoff>.428f,"Gast im Regen");
          still=true;int rev=k.klima.revision;
          for(int i=0;i<6;i++){
             labor=i;Rahmen(.033f,1440,900);yield return null;
             Check(k.klima.revision==rev,"Klima während Pause");
          }
          still=false;regen.regen=0;regen.winkel=-90;regen.hitze=1;
          regen.hoehe=1.36f;regen.abstand=.68f;labor=2;
          for(int i=1;i<=31;i++)Rahmen(.033f,1440,900);
          yield return null;
          Check(k.klima.links+.033f<k.klima.rechts,"Gast trocknet seitlich");
          Check(k.klima.teile[9*12+1].stoff.voll+.16f<k.klima.teile[9*12+10].stoff.voll,"Falscher Arm");
          Foto("Gastfeuer"+r,1440,900);
          Log($"Gast {r} · Links {k.klima.links:P1} / Rechts {k.klima.rechts:P1} · Regen, Wärme und Pause OK");
          zeitstufe=1;leiste=0;versteckt=true;
       }
    }
    Modell(1);Ausschnitt(0,true);Rahmen(.031f,1280,800);yield return null;
    Foto("Rueckweg",800,872);if(Flag("--hof"))Skalenprobe();ZumTitel();Log("Gastprobe OK");Application.Quit(0);
 }
}
}
