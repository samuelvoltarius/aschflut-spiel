using System;
using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Nachlaufprobe(){
    Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
    versteckt=true;
    foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
       if(rolle!=q)Modell(q);
       var h=held;var r=h.rig;var f=h.nachlauf;var k=h.klima;
       h.wetter.Normal();h.pflege.Neu();k.Reset();h.pflege.automatik=false;
       for(int i=0;i<6;i++)h.lagen[i]=true;
       h.Anziehen();Ausschnitt(2,true);
       for(int i=0;i<8;i++)Bildgang(.04f);
       yield return null;
       var fps=new[]{30,60,120};float first=0;
       foreach(int hz in fps){
          r.Probe("laufen",0,.215f,true,0);h.lastpfad.Schritt(.215f);f.Schritt(.215f);
          float rms=0,seiten=0,hinten=0,oben=0;
          for(int i=1;i<=hz*3;i++){
             float dt=1f/hz;r.Probe("laufen",i*dt,dt,true,0);
             h.lastpfad.Schritt(dt);f.Schritt(dt);
             float x=r.formen[62],y=r.formen[63];
             if(i>hz)rms+=(x*x+y*y)/(4*hz);
             hinten=Max(hinten,Max(Abs(x),Abs(y)));seiten=Max(seiten,Abs(x-y));
             oben=Max(oben,Max(Abs(r.formen[60]),Abs(r.formen[61])));
          }
          rms=Sqrt(rms);if(first==0)first=rms;
          Log($"Nachlauf {q} · {hz} Hz · RMS {rms:F4} · Seiten {seiten:F3} · Spitzen {oben:F3}/{hinten:F3} · Stoffnetze {f.Verbindungen}");
          Check(f.Verbindungen>1&&seiten>.002f&&rms>.003f&&oben>.001f&&hinten<1.01f,"Keine differenzierte Bewegung");
          Check(Abs(first-rms)<.093f,"Bildtakt ändert Ausschlag");
          var wert=f.last[2];f.Schritt(0);
          Check(wert.weg==f.last[2].weg&&wert.speed==f.last[2].speed,"Pause Nachlauf");
          float ablauf=0;
          for(int j=0;j<hz;j++){
             h.lastpfad.Schritt(1f/hz);f.Schritt(1f/hz);
             if(j<hz/5)ablauf=Max(ablauf,Abs(f.last[2].speed));
          }
          Check(ablauf>.0002f&&Abs(f.last[2].speed)<.0008f,"Ausschwingen");
       }
       float vorher=f.last[0].daempfung;k.Reset(.88f);f.Schritt(.033f);
       Check(f.last[0].daempfung>vorher,"Nasser Stoff ohne Wirkung");k.Reset();
       h.Pose("ruhe",0,.215f,true,0);
       for(int j=0;j<4;j++)Check(Abs(f.last[j].speed)<1e-6f,"Sprung im Zeitschritt");
       float an=0,ab=0,hoch=0,land=0;int id=0;
       using(var test=new Proben(324,454,4,2)){
          for(int j=0;j<=120;j++){
             float dt=r.Clip("sprung").Laenge/120,t=j*dt;
             h.Pose("sprung",t,dt,false,.12f);
             if(Flag("--echt")||j%10==0)yield return null;
             for(int z=0;z<4;z++){
                int pos=Array.IndexOf(r.mass.skin,z+60);
                var w=r.haut.GetBlendShapeWeight(pos);
                Check(!float.IsNaN(w)&&Abs(w-f.last[z].anteil*100)<.01f,"Verformung nicht angewandt");
                if(z>=2){an=Max(an,w);ab=Min(ab,w);}
             }
             if(h.lastpfad.frei)hoch=Max(hoch,h.lastpfad.mitte.y-h.lastpfad.Bahn(Lastpfad.Ab).y);
             land=Max(land,h.lastpfad.verhaeltnis);
             if(j==0||j==17||j==23||j==39||j==53||j==62||j==72||j==114){
                if(!Flag("--echt")&&j%10!=0)yield return null;
                spiegel.Tick();
                PortraetBlick(h.ort.TransformPoint(new Vector3(0,1.483f,0)),.077f,.54f,2.165f);test.Bild(cam,id++);
             }
          }
          test.Sichern("Sprung"+q);
       }
       Log($"Sprung {q} · {Daten.Namen[h.id]} · +/- {an:F2}/{ab:F2} · Höhe über Absprung {hoch:F3} m · Kontakt {land:F2}");
       Check(hoch>1.065f&&hoch<1.3f,"Flughöhe");
       Check(an>3&&ab< -3,"Eine Bewegungsrichtung fehlt");
       h.Pose("ruhe",0,.28f,true,0);
    }
    ZumTitel();Log("Nachlaufprobe beendet");Application.Quit(0);
 }
}
}
