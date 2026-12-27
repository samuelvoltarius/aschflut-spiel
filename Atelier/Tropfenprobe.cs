using UnityEngine;
using System.Collections;
using System;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 Niederschlag tropfen;
 void Abtrocknen(){tropfen?.Dispose();tropfen=null;}
 void Schauer(float dt){
   var g=gast?.kopf;
   if(held==null&&g==null){Abtrocknen();return;}
   var w=held?.wetter??g.wetter;var k=held?.klima??g.klima;
   if(tropfen==null&&w.hitze<=0&&w.regen<=0&&k.haar<.044f&&k.haut<.067f&&k.stoff<.11f)return;
   tropfen??=new Niederschlag();
   var figur=held?.ort??g.hof.figur;
   float a=w.winkel*Deg2Rad;
   var quelle=figur.TransformPoint(new Vector3(Sin(a)*w.abstand,w.hoehe,Cos(a)*w.abstand));
   tropfen.Glutort=quelle;
   tropfen.Beginn(cam,dt,boden,w,figur.position);
   tropfen.Figur(dt,held,g);
   tropfen.Ende(dt);
   Schaustelle(quelle,figur.lossyScale.y,w);
 }
 partial void Schaustelle(Vector3 wo,float mass,Wetter w);
 IEnumerator Tropfenprobe(){
    Bereit();ZumAtelier(1);
    foreach(int nr in Flag("--alle")?new[]{1,0,2,3,31}:Flag("--hof")?new[]{3,31}:new[]{1}){
       if(nr!=rolle)Modell(nr);
       var g=gast?.kopf;var k=held?.klima??g.klima;var w=held?.wetter??g.wetter;
       still=false;versteckt=true;Ausschnitt(2,true);
       for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
       yield return null;
       Check(tropfen==null,"Feuchte am trockenen Beginn");
       w.regen=1;w.wind=2.3f;
       k.Reset(.89f);
       int frames=Flag("--kurz")?58:138;
       for(int i=0;i<frames;i++){
          Rahmen(1/30f,1440,900);
          if(i%5==1)yield return null;
          if(i==32){
             Foto("Schauer"+nr,808,1024);still=true;
             ulong sum=tropfen.Zustand();float t=tropfen.Uhr;
             for(int j=0;j<3;j++)Rahmen(.031f,1440,900);
             yield return null;
             Foto("Halten"+nr,808,1024);
             Check(sum==tropfen.Zustand()&&t==tropfen.Uhr,"Tropfen in Pause");
             still=false;
          }
          if(i==41&&nr==1){
             leiste=3;labor=0;versteckt=false;Rahmen(.02f,1440,900);
             yield return null;Foto("Regen",1440,900);versteckt=true;
          }
       }
       var h=held?.haar??g.haar;
       Log($"Fluss {nr} · Haarabfragen {h.Abfragen} · Striche {tropfen.Striche} · aufgehalten {tropfen.Abgefangen} · Boden {tropfen.RegenBoden} · Quellen "+string.Join("/",tropfen.von)+" am Boden "+string.Join("/",tropfen.auf));
       Check(tropfen.Striche>1000&&tropfen.Abgefangen>0&&tropfen.RegenBoden>0,"Kein Regenkontakt");
       Check(!SystemInfo.supportsAsyncGPUReadback||h.Abfragen>0,"Keine Haarspitzen");
       float vorher=tropfen.Uhr;
       w.regen=0;Ausschnitt(1,true);
       for(int i=0;i<21;i++){Rahmen(.034f,1440,900);if(i%6==0)yield return null;}
       Foto("Abfluss"+nr,862,990);
       int aus=0;
       for(int j=0;j<6;j++){
          if(g!=null&&j==3)continue;
          if(tropfen.von[j]>0&&tropfen.auf[j]>0)aus++;
       }
       Log($"Nasse Ränder {nr} · {aus} · Fall {tropfen.Spanne:F3} · Fehler {tropfen.Fehler}");
       Check(aus>=(g==null?6:5)&&tropfen.Fehler==0&&tropfen.Spanne>.9f,"Fluss von der Figur");
       w.temperatur=-16;w.regen=1;k.Schritt(25f,w,.01f);k.Aktualisiere();
       Ausschnitt(2,true);
       int n=tropfen.Schnee;int b=tropfen.von[0],hh=tropfen.von[2];
       for(int i=0;i<72;i++){Rahmen(.038f,1440,900);if(i%9==0)yield return null;}
       yield return null;Foto("Schnee"+nr,802,966);
       Log($"Frost {nr} · {k.eis:P1} · Flocken {tropfen.Schnee-n} · Saum {tropfen.von[0]-b} · Haare {tropfen.von[2]-hh}");
       Check(k.eis>.44f&&tropfen.Schnee-n>500&&tropfen.von[2]==hh&&tropfen.von[0]==b,"Fehler bei Frost");
       w.Normal();k.Reset(.9f);w.hitze=.93f;w.abstand=.68f;w.hoehe=.97f;
       if(nr==1||Flag("--waerme")){
          for(int i=0;i<48;i++){Rahmen(.035f,1440,900);if(i%6==0)yield return null;}
          yield return null;Foto("Trocknen"+nr,1056,990);
          if(held!=null)Check(tropfen.Dunst>0,"Dunst");
          leiste=3;labor=2;versteckt=false;Rahmen(.025f,1440,900);
          yield return null;Foto("Waerme"+nr,1440,900);
       }
       w.Normal();k.Reset();
    }
    ZumTitel();Rahmen(.02f,1440,900);
    Check(tropfen==null,"Partikelsystem beim Verlassen");
    Log("Regen, Ablauf, Frost und Pause OK");Application.Quit(0);
 }
}
}
