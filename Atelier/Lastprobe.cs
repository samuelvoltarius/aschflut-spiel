using System;
using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 void NaheTest(int nr){
    var map=saal.kontakt.abstand;
    int w=map.width;
    var vor=RenderTexture.active;var ausgabe=new Texture2D(w,w,TextureFormat.RGBA32,false,true);
    try{
       RenderTexture.active=map;
       ausgabe.ReadPixels(new Rect(0,0,w,w),0,0,false);ausgabe.Apply(false);
       var pixels=ausgabe.GetPixels32();int hits=0;
       foreach(var px in pixels)if(px.r>89)hits++;
       int Anzahl(Vector3 p,float radius,bool invert){
          int x=RoundToInt(w*(.5f+p.x/2.88f)),y=RoundToInt(w*(.5f+(invert?-1:1)*p.z/2.88f)),d=CeilToInt(w*radius/2.88f),n=0;
          for(int u=Max(0,x-d);u<=Min(w-1,x+d);u++)
            for(int v=Max(0,y-d);v<=Min(w-1,y+d);v++)if(pixels[v*w+u].r>89)n++;
          return n;
       }
       var hand=held.rig.Welt("middle_01_r");
       int a=Anzahl(hand,.073f,false),b=Anzahl(hand,.073f,true);
       Log($"Näherung {nr} · 14 mm {hits} · unter Hand {a} gegen {b} · Welt {hand:F3}");
       if(nr==1)Check(hits==0,"Kontakt im Flug");
       if(nr==3)Check(Max(a,b)>32&&hits>400,"Leere Bodenebene");
    }finally{RenderTexture.active=vor;Destroy(ausgabe);}
 }
 IEnumerator KraftTest(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   leiste=3;labor=Kraefte;versteckt=false;Ausschnitt(2,true);
   var h=held;
   for(int j=0;j<20;j++)Rahmen(.033333f,1440,900);
   yield return null;
   Foto("Gewicht",1440,900);
   var l=h.lastpfad;
   var r=h.rig;
   int n=0;
   foreach(float ende in marken){
      LastStart(ende);
      for(int k=0;k<98&&!still;k++){Rahmen(.03333f,1440,900);if(k%7==0)yield return null;}
      var fokus=l.mitte;float last=l.kraft;
      Check(still&&Abs(ende-r.t)<.00001f,"Phasenstopp "+ende+" s");
      for(int j=0;j<9;j++)Rahmen(.033333f,1440,900);
      Check(last==l.kraft&&Vector3.Distance(fokus,l.mitte)<.00001f,"Last in Pause "+ende);
      if(n==1)Check(l.frei&&l.kraft==0,"Kontakt am Scheitel");
      if(n==2)Check(l.verhaeltnis>=3,"Abfangen");
      if(n==3)Check(l.hand>30&&l.knie>30,"Hand und Knie");
      yield return null;Foto("Stopp"+n,1440,900);NaheTest(n);
      if(n==3){
         var camZiel=r.Welt("middle_01_r")+Vector3.up*.015f;
         film.druck=null;
         PortraetBlick(camZiel,.415f,-.41f,.169f);Foto("Auflage",896,604);
         saal.kontakt.sichtbar=false;saal.Tick(boden,held);
         Foto("OhneAuflage",896,604);saal.kontakt.sichtbar=true;
         film.druck=u;
      }
      n++;
   }
   Einzel=true;float t0=r.t;Rahmen(.015f,1440,900);
   Check(Abs(r.t-t0-1f/60f)<.0001f,"Einzelschritt");
   var vorher=l.gesamt;
   Umschalten(5);Rahmen(.016f,1440,900);
   Check(Abs(vorher-l.gesamt-.494f)<.0002f,"Sandalengewicht");
   LastStart(marken[1]);for(int k=0;k<65&&!still;k++){Rahmen(.0222f,1440,900);if(k%10==0)yield return null;}
   Check(still&&l.frei&&l.kraft==0,"Neue Runde");
   Log("Phasentest OK");Application.Quit(0);
 }
 IEnumerator Lastprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   var m=new Mesh();var v=new List<Vector3>();
   try{
    foreach(int i in Flag("--alle")?new[]{1,0,2}:new[]{1}){
     if(rolle!=i)Modell(i);
     var h=held;h.pflege.automatik=false;
     var r=h.rig;var last=h.lastpfad;
     versteckt=true;Ausschnitt(2,true);
     var rg=Auftritt.Grund;
     var bod=new float[6];
     var namen=new List<byte>();
     byte[] Kennung(SkinnedMeshRenderer netz){
       var weights=netz.sharedMesh.boneWeights;var bones=netz.bones;
       var keys=new byte[weights.Length];
       for(int a=0;a<keys.Length;a++){
          string name=bones[weights[a].boneIndex0].name;
          bool left=name.EndsWith("_l");
          var code=name.StartsWith("foot")||name.StartsWith("ball")||name.StartsWith("toe")?0:
           name.StartsWith("calf")||name.StartsWith("thigh")?2:
           name.StartsWith("hand")||name.StartsWith("index")||name.StartsWith("thumb")||name.StartsWith("pinky")||name.StartsWith("middle")||name.StartsWith("ring")?4:6;
          keys[a]=(byte)(code+(left?0:1));
       }
       return keys;
     }
     var haut=Kennung(r.haut);var beine=Kennung(r.beine);
     void Tiefe(SkinnedMeshRenderer netz,byte[] wer,int id=-1){
        netz.BakeMesh(m,true);m.GetVertices(v);
        var mat=h.ort.worldToLocalMatrix*netz.transform.localToWorldMatrix;
        for(int a=0;a<v.Count;a++){
           int b=id<0?wer[a]:id;if(b>5)continue;
           var p=v[a];float y=mat.m10*p.x+mat.m11*p.y+mat.m12*p.z+mat.m13-rg;
           if(bod[b]>y)bod[b]=y;
        }
     }
     foreach(bool schuh in Flag("--nurabsatz")?new[]{true}:new[]{true,false}){
      h.lagen[4]=false;h.lagen[5]=schuh;h.Anziehen();boden=Sohlen();
      last.aktiv=!Flag("--vorher");
      h.klima.Reset();h.wetter.Normal();last.bereit=false;
      if(Flag("--nass"))h.klima.Reset(.998f);
      SpielerPose("atelier");
      for(int a=0;a<14;a++)Rahmen(.034f,1440,900);
      yield return null;
      var id=h.id+(schuh?"H":"F");
      int rate=Flag("--schnell")?120:Flag("--langsam")?30:60;
      string fn=Path.Combine(report,"Sprung"+id+".csv");
      SpielerPose("sprung");
      int mark=0,steps=RoundToInt((3.21f+Lastpfad.Zugabe)*rate);
      int[] gelenke=Array.ConvertAll(new[]{"upperarm_l","upperarm_r","lowerarm_l","lowerarm_r","hand_l","hand_r","head","spine_03","thigh_l","thigh_r"},name=>r.mass.nr[name]);
      var vorherige=new Quaternion[gelenke.Length];
      float vMax=0,tMax=0,vArm=0,hGipfel=-1;int vKnochen=0;
      float drift=0;float[] zeit={.37f,.54f,.65f,.821f,1.073f,1.332f,1.54f,1.672f,1.83f,2.13f,2.445f,2.99f};
      for(int ii=0;ii<zeit.Length;ii++)zeit[ii]=Lastpfad.Echtzeit(zeit[ii]);
      using(var b=new Proben(299,364,4,3))
      using(var f=new StreamWriter(fn)){
       f.WriteLine("t;x;y;z;cx;cy;cz;kg;F;FL;FR;K;H;dL;dR;kL;kR;hL;hR;moment;druck;oben;obenR;rohY;last;palm;Daumen;Zeige;Mittel;Ring;Klein");
       for(int j=0;j<steps;j++){
          Rahmen(1f/rate,1440,900);
          Check(last.sprung,"Unterbrochen "+r.t);
          if(j%5==0)yield return null;
          Array.Fill(bod,2f);
          if(!Flag("--kurz")||r.t>.391f&&r.Ablaufzeit<2.98f||j==steps-1){
             Tiefe(r.haut,haut);Tiefe(r.beine,beine);
             if(schuh){Tiefe((SkinnedMeshRenderer)h.typ["Sandale.l"],null,0);Tiefe((SkinnedMeshRenderer)h.typ["Sandale.r"],null,1);}
          }
          var c=last.Zentrum();var q=last.Bahn(r.t);
          float t=r.t;
          for(int k=0;k<gelenke.Length;k++){
             int bone=gelenke[k];var qo=r.drehung[bone];
             if(j>0){
                float speed=Quaternion.Angle(vorherige[k],qo)*rate;
                if(speed>vMax){vMax=speed;tMax=t;vKnochen=bone;}
                if(k<6&&t>.08f&&t<Lastpfad.An)vArm=Max(vArm,speed);
             }
             vorherige[k]=qo;
          }
          if(last.frei)hGipfel=Max(hGipfel,c.y-last.Bahn(Lastpfad.Ab).y);
          var arr=new float[]{t,c.x,c.y,c.z,q.x,q.y,q.z,last.gesamt,last.kraft,last.links,last.rechts,last.knie,last.hand,bod[0],bod[1],bod[2],bod[3],bod[4],bod[5],last.moment[0,4],last.stoss,r.hoehe,last.versatz.y,last.roh.y,last.zubehoer,h.tritt.kuppen[0],h.tritt.kuppen[1],h.tritt.kuppen[2],h.tritt.kuppen[3],h.tritt.kuppen[4],h.tritt.kuppen[5]};
          f.WriteLine(string.Join(";",Array.ConvertAll(arr,val=>val.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));
          Check(Abs(last.kraft-last.links-last.rechts-last.hand-last.knie)<.004f&&last.kraft>=0&&last.gesamt>last.plan.kg,"Lastsumme");
          if(last.frei){
             drift=Max(drift,(c-q).magnitude);
             Check(last.kraft==0,"Bodenkraft im Flug");
          }
          if(mark<zeit.Length&&t>=zeit[mark]){
             var handL=r.Lokal("hand_l")-r.Lokal("upperarm_l");
             var handR=r.Lokal("hand_r")-r.Lokal("upperarm_r");
             Log($"Armbogen {Daten.Namen[h.id]} {id} · {t:F3} · Links {handL:F3} · Rechts {handR:F3} · Last {last.verhaeltnis:F3}");
             yield return null;
             film.druck=null;
             float height=t<Lastpfad.Ab?1f:t<Lastpfad.An?1.45f:.86f;
             PortraetBlick(new Vector3(0,height,0),.108f,Flag("--seite")?-1.31f:-.49f,t>=Lastpfad.Ab&&t<Lastpfad.An?2.978f:2.26f);
             b.Bild(cam,mark);
             if(Flag("--messen")&&(mark==3||mark==8)){
               PortraetBlick(new Vector3(0,mark==8?.384f:1.817f,.077f),.03f,Flag("--seite")?-1.411f:-.476f,mark==8?1.156f:2.12f);
               Foto("Landung"+id+mark,912,970);
               if(mark==8){
                  PortraetBlick(r.Welt("middle_01_r")+Vector3.up*.032f,.53f,Flag("--seite")?-1.21f:-.378f,.266f);
                  Foto("Ballen"+id,778,658);
                  if(Flag("--netz"))MesseNetz("Halt"+id);
               }
             }
             mark++;film.druck=u;
          }
       }
       Check(mark==12,"Zeitmarken "+mark);
       b.Sichern("Sprung"+id);
      }
      Log($"Bewegung {Daten.Namen[h.id]} {id} · Hub {hGipfel:F4} m · Spitzenwert {vMax:F1} °/s in {r.mass.names[vKnochen]} bei {tMax:F3} s · Arm {vArm:F1} °/s");
      Log($"Schwerpunkt {Daten.Namen[h.id]} {id} · {rate} Hz · {last.gesamt:F3} kg · Flugfehler {1000*drift:F4} mm");
      if(last.aktiv)Check(drift<.0001f,"Flugbahnausgleich "+drift);
     }
    }
   }finally{Daten.Entferne(m);}
   ZumTitel();Log("Lastprobe OK");Application.Quit(0);
 }
}
}
