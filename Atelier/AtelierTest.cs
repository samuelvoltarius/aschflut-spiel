using UnityEngine;
using System.Collections;
using System;
using System.IO;
using System.Linq;
namespace Aschflut {
public partial class Ablauf {
 Spielerin held;Saal saal;
 float Sohlen()=>Auftritt.Grund;
 void Besetze(int i,bool studio){
  if(held!=null){spiegel?.Vergiss(held);held.Dispose();held=null;}
  held=new Spielerin(i,studio);
  if(Test)Log($"Modell {Daten.Namen[held.id]} · ID {held.id} · {(studio?"Atelier":"Abenteuer")}");
  held.Frisieren(cam,i);spiegel?.Person(held);
 }
 void StudioLicht(float t){
  UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity=true;
  Shader.SetGlobalFloat("_Clock",t);Shader.SetGlobalFloat("_Port",0);
  Shader.SetGlobalVector("_TopLight",new Vector3(.145f,.14f,.155f));
  Shader.SetGlobalVector("_BottomLight",new Vector3(.092f,.046f,.037f));
  licht.sonne.color=new Color(1f,.93f,.859f);licht.sonne.intensity=2.851f;
  licht.sonne.transform.rotation=Quaternion.LookRotation(new Vector3(-.731f,-.649f,.683f));
  var pos=studioOrt;var col=studioKraft;WaermeAus();
  pos[0]=new Vector4(-1.68f,1.77f,-1.34f,.038f);col[0]=new Vector4(.686f,.814f,1.123f,0);
  pos[1]=new Vector4(1.19f,2.345f,.927f,.037f);col[1]=new Vector4(2.46f,1.943f,1.568f,0);
  pos[2]=new Vector4(-1.45f,2.15f,1.23f,.039f);col[2]=new Vector4(9.46f,6.32f,3.64f,0);
  pos[3]=new Vector4(.48f,1.075f,-1.7f,.044f);col[3]=new Vector4(.338f,.265f,.21f,0);
  Shader.SetGlobalVectorArray("_Point",pos);Shader.SetGlobalVectorArray("_Power",col);Shader.SetGlobalInt("_Amount",4);
  cam.backgroundColor=new Color(.104f,.079f,.077f);cam.fieldOfView=29;cam.nearClipPlane=.029f;
  film.atelier=true;film.belichtung=1.094f;
 }
 void PortraetBlick(Vector3 aim,float pitch,float yaw,float radius,float winkel=11.4f){
  cam.fieldOfView=winkel;
  float dist=radius/Mathf.Tan(winkel*Mathf.Deg2Rad*.5f);
  cam.nearClipPlane=Mathf.Clamp(dist*.168f,.023f,2.4f);
  Blick(aim,pitch,yaw,dist);
 }
 void Lichtprobe(){
  var w=new Wetter();
  using(var k=new Klima()){
   foreach(string typ in new[]{"Ruhe","Sprint","Pause","Regen","Feuer links"}){
    w.anstrengung=typ=="Sprint"?1:0;w.regen=typ=="Regen"?1:0;
    w.hitze=typ=="Feuer links"?1:0;
    int seconds=typ=="Ruhe"?60:typ=="Sprint"?75:typ=="Pause"?80:typ=="Regen"?9:15;
    for(int s=0;s<seconds;s++){
     k.Schritt(1,w,0);
     if(typ=="Sprint"&&(s==5||s==14||s==29))Log($"Sprint {s+1}s / Last {k.last:F1} / Rate {k.rate:P1}");
    }
    k.Aktualisiere();
    Log($"{typ} / Last {k.last:F1} / Rate {k.rate:P1} / Haut {k.haut:P1} / Futter {k.futter:P1} / Stoff {k.stoff:P1} / Regen {k.regen:P1} / Schweiß {k.schweiss:P1} / links {k.links:P1} / rechts {k.rechts:P1}");
    if(typ=="Ruhe")Check(k.rate<.01&&k.haut<.01,"Ruhe");
    if(typ=="Sprint")Check(k.schweiss>.02&&Mathf.Abs(k.regen)<.000001f&&k.last>75,"Sprint");
    if(typ=="Pause")Check(k.rate<.02,"Erholung");
    if(typ=="Regen")Check(k.regen>.28f,"Wasser von außen");
    if(typ=="Feuer links")Check(k.links<k.rechts-.05f,"Trocknung links");
   }
  }
 }
 IEnumerator ModelTest(){
  Lichtprobe();
  saal=new Saal(cam,strahlen);spiegel=saal.spiegel;
  StudioLicht(1.542f);
  for(int id=0;id<3;id++){
   if(!Flag("--alle")&&id!=1)continue;
   cam.fieldOfView=29;cam.nearClipPlane=.029f;
   Besetze(id,true);
   held.ort.rotation=Quaternion.Euler(0,180,0);
   held.Pose("ruhe",1.542f,.01f,true,0);
   held.zeit=1.542f;saal.Tick(Sohlen());
   Blick(new Vector3(0,.91f,0),.02f,.06f,4.236f);
   spiegel.Tick();
   yield return null;
   Foto("Stand"+id,784,1000);
   var ziel=held.rig.Kopf+Vector3.up*.016f-Vector3.forward*.061f;
   Blick(ziel,.039f,.197f,.755f);
   Foto("Kopf"+id,786,852);
   if(Flag("--rahmen")){
    for(int sn=0;sn<3;sn++){
     var r=held.rig;r.Original(sn);r.Anwenden();held.Stoffdaten();held.haar.Tick(1);
     float yaw=sn==0?-.17f:sn==1?.297f:-1.301f;
     float zoom=sn==0?.234f:sn==1?.668f:.252f;
     var forward=r.KopfQ*Vector3.forward;
     float side=Mathf.Abs(forward.x*Mathf.Cos(yaw)+forward.z*Mathf.Sin(yaw));
     float lateral=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.278f,.936f,side))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.165f,.26f,zoom));
     Vector3 hinge=new Vector3(0,1.71f,.062f-.059f*lateral);
     var aim=r.Kopf+r.KopfQ*(hinge-Daten.V(r.mass.rest,r.kopf*3))*r.KopfMass;
     float f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.944f,.215f,zoom));
     var axis=new Vector3(.031f,2.304f-.103f,-.029f)/1.326f;
     aim=Vector3.Lerp(axis,aim,f)-Vector3.up*(f*.07f*(aim.y-axis.y)+(sn==1?.339f:.004f)/1.326f);
     PortraetBlick(aim,sn==1?.032f:-.05f,yaw,zoom/1.326f);
     spiegel.Tick();yield return null;
     if(Flag("--glanz")&&sn==0&&id==0){
      int nr=0;
      foreach(var v in new[]{new Vector4(1,0,0,1),new Vector4(0,1,0,1),new Vector4(0,0,1,1),new Vector4(1,1,1,1)}){
        Shader.SetGlobalVector("_Fotometrie",v);
        Foto("Glanz"+nr++,442,532);
      }
      Shader.SetGlobalVector("_Fotometrie",Vector4.zero);
     }
     if(Flag("--fein")&&sn==0){
      held.flaum.aktiv=false;Foto("Ohne"+id,850,1024);held.flaum.aktiv=true;
      var zielauge=r.Kopf+r.KopfQ*(new Vector3(-.031f,1.719f,.11f)-Daten.V(r.mass.rest,r.kopf*3))*r.KopfMass;
      PortraetBlick(zielauge,-.06f,.034f,.037f);
      using(var b=new Proben(524,366,2,2)){
       held.flaum.aktiv=false;b.Bild(cam,0);held.flaum.aktiv=true;b.Bild(cam,1);
       r.formen[4]=.96f;r.formen[0]=r.formen[6]=1;r.Anwenden();held.Stoffdaten();spiegel.Tick();yield return null;
       held.flaum.aktiv=false;b.Bild(cam,2);held.flaum.aktiv=true;b.Bild(cam,3);
       b.Sichern("Flaum"+id);
      }
      r.Original(sn);r.Anwenden();held.Stoffdaten();
      PortraetBlick(aim,-.05f,yaw,zoom/1.326f);spiegel.Tick();yield return null;
     }
     if(Flag("--messen")&&sn==0)Identitaet(id);
     if(Flag("--linsen")&&sn==0&&id==0){
      int nr=0;
      foreach(float winkel in new[]{29f,17f,11.4f,8f}){
       PortraetBlick(aim,-.05f,yaw,zoom/1.326f,winkel);
       Foto("Linse"+nr++,650,784);
      }
      PortraetBlick(aim,-.05f,yaw,zoom/1.326f);
     }
     if(Flag("--stufen")&&sn==0){
      int nr=0;
      foreach(float kraft in new[]{1.85f,2.4f,2.851f,3.54f}){
       licht.sonne.intensity=kraft;
       Foto("Licht"+nr++,650,784);
      }
      licht.sonne.intensity=2.851f;
     }
     Foto(new[]{"Gesicht","Portraet","Profil"}[sn]+id,850,1024);
     if(Flag("--vergleich")){
      using(var b=new Proben(850,1024,2,1)){
       string quelle=System.IO.Path.Combine(Arg("--vergleich"),new[]{"face","bust","profile"}[sn]+id+".png");
       b.Referenz(quelle,0);b.Bild(cam,1);
       b.Sichern(new[]{"Paar","Haltung","Seite"}[sn]+id);
      }
     }
     if(Flag("--leben")&&sn==0){
      using(var b=new Proben(272,328,4,2)){
       int j=0;
       foreach(float u in new[]{0f,1f,2.4f,2.779f,2.817f,2.866f,3.257f,4.862f}){
        held.Pose("atelier",u,.03f,false,0);
        spiegel.Tick();yield return null;
        b.Bild(cam,j++);
       }
       b.Sichern("Atem"+id);
      }
     }
     if(Flag("--kragen")&&id==0&&sn==0){
      var pivot=held.rig.Welt("neck_01");
      PortraetBlick(new Vector3(aim.x-.032f,pivot.y-.0005f,pivot.z-.027f),.134f,-.21f,.094f);
      using(var b=new Proben(380,320,3,2)){
       for(int k=0;k<6;k++){Shader.SetGlobalFloat("_Diagnose",k);b.Bild(cam,k);}
       b.Sichern("Kragen");
      }
      Shader.SetGlobalFloat("_Diagnose",0);
     }
    }
    continue;
   }
   if(Flag("--material")){
    Blick(held.rig.Kopf-Vector3.up*.032f-Vector3.forward*.071f,.01f,-.5f,.382f);
    held.haar.pruefmaske=0;
    using(var b=new Proben(390,432,3,2)){
     for(int k=0;k<6;k++){
      Shader.SetGlobalFloat("_Diagnose",k+1);
      b.Bild(cam,k);
     }
     b.Sichern("Material"+id);
    }
    Shader.SetGlobalFloat("_Diagnose",0);held.haar.pruefmaske=-1;continue;
   }
   if(Flag("--kopf")){
    foreach(float yaw in new[]{-.511f,-1.43f,2.38f}){
     Blick(held.rig.Kopf+Vector3.up*.016f-Vector3.forward*.032f,.024f,yaw,.668f);
     spiegel.Tick();Foto((yaw>0?"Hinten":yaw<-1?"Seite":"Wange")+id,850,1024);
    }
    continue;
   }
   if(id==1){
    held.klima.Reset(.91f);held.Stoffdaten();
    Foto("Regen",786,852);
    if(spiegel.aktiv){spiegel.Schalte(false);Foto("RegenOhne",786,852);spiegel.Schalte(true);}
    held.klima.Reset();held.klima.Schritt(45,new Wetter{anstrengung=1},1);held.klima.Aktualisiere();held.Stoffdaten();
    Foto("Training",786,852);
    held.klima.Reset();
    held.Pose("gehen",.372f,.01f,true,0);spiegel.Tick();
    Blick(new Vector3(0,.91f,0),.02f,.59f,4.11f);
    yield return null;
    Foto("Schritt",788,960);
   }
  }
  Log("Atelierprüfung OK");Application.Quit(0);
 }
}
}
