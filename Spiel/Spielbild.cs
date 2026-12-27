using UnityEngine;
using System;
using System.Collections;
using System.Diagnostics;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Spielbild(){
   Bereit();ZumTitel();Rahmen(.01f,1440,900);
   yield return null;
   Foto("Hauptmenu",1440,900);
   Taufe(false);Rahmen(.016f,1440,900);
   yield return null;Foto("Schwestern",1440,900);
   foreach(int nr in new[]{0,1,2}){
     if(nr!=0){Taufe(nr==2);Rahmen(.016f,1440,900);yield return null;}
     Waehle((nr+1)%3);kapitelWahl=Min(1,nr);stilwahl=nr;
     Eintritt(false);if(fenster=="intro")Fortfahren();
     var f=fahrt;
     for(int i=0;i<5;i++){Rahmen(.016f,1440,900);yield return null;}
     Foto("Beginn"+nr,1440,900);
     var uhr=Stopwatch.StartNew();
     int anzahl=Flag("--profiling")?73:24;
     for(int i=0;i<anzahl;i++){
       var ziel=f.p.ort+Fahrt.Richtung(f.p.winkel)*5;
       if(nr==2)ziel=f.k.gegner[0].ort;
       f.Tick(Fahrt.Takt,default,false,true,false,ziel);
       foreach(var a in f.ausgabe)Folgeimpuls(a);f.ausgabe.Clear();
       InsBild(Fahrt.Takt);Effekte(Fahrt.Takt);
     }
     Log($"Spieldarstellung {nr} CPU {uhr.Elapsed.TotalMilliseconds/anzahl:N2} ms je Schritt");
     Rahmen(0,1440,900);yield return null; Foto("Aktion"+nr,1440,900);
     if(!f.probe){
       var ort=f.g.shrines[8].P;
       f.p.ort=ort+new Vector2(1.11f,1.47f);
       for(int i=0;i<42;i++)f.Tick(Fahrt.Takt);
       spielZoom=9.7f;spielNeigung=.364f;spielWinkel=-.18f;
       funkeln.Leeren();InsBild(.106f,true);Effekte(.106f);Rahmen(0,1280,800);Check((held.ort.position-f.g.Szene(f.p.ort,-Auftritt.Grund*groesse)).sqrMagnitude<.00001f,"Ankunft");yield return null;Foto("Hilfe"+nr,1280,800);
       Check(Speichern(),"Speichern");
     }
     ZumTitel();Rahmen(.016f,1440,900);yield return null;
   }
   Log("Spielbild OK");Application.Quit(0);
 }
}
}
