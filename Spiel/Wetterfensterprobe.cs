using System;
using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using Wasserfeld=Aschflut.BodenwetterFeld;
using Wasserwetter=Aschflut.BodenwetterFeld.Wetter;
namespace Aschflut {
// Numerische Prüfung der automatischen Wetterfronten, des _Gewitter-Schwanzes
// und der Regel, dass Wolken oder ein Zeitsprung mit dt=0 den Boden nicht vorwässern.
public partial class Ablauf {
 IEnumerator Wetterfensterprobe(){
   void Fenster(float a,bool pass,bool meer,out float wolke,out float regen,out float kaelte,out float fall){
      Automatikfenster(a,pass,meer,out wolke,out regen,out kaelte,out fall);
   }
   bool Nah(float x,float y)=>Abs(x-y)<.0001f;
   // Nicht-Pass zu Land: 900-s-Zyklus, klarer Himmel bei 0, Decke bei 30 s
   // geschlossen, Regen beginnt erst bei 30 s (vorher nie, also kein Vornässen).
   Fenster(0,false,false,out float w,out float r,out _,out _);
   Check(w==0&&r==0,"Land Anfang klar und trocken");
   Fenster(15,false,false,out w,out r,out _,out _);
   Check(w>.4f&&w<.9f&&r==0,"Land Wolke baut auf, kein Regen");
   Fenster(29.99f,false,false,out w,out r,out _,out _);
   Check(w>.999f&&r==0,"Land geschlossene Decke vor Regen");
   Fenster(30,false,false,out w,out r,out _,out _);
   Check(Nah(w,1)&&r==0,"Land Regenbeginn bei 30 s");
   Fenster(35,false,false,out w,out r,out _,out _);
   Check(Nah(w,1)&&r>.3f&&r<.6f,"Land Regen rampt an");
   Fenster(66,false,false,out w,out r,out _,out _);
   Check(Nah(w,1)&&r==0,"Land Regen vorbei, Decke bleibt");
   Fenster(140,false,false,out w,out r,out _,out _);
   Check(w==0&&r==0,"Land Decke 110 s nach Regenbeginn aufgelöst");
   // Meer: 50 s Wolkenanlauf, Regen ab 50 s (Wolkenprobe simuliert ab 56 s).
   Fenster(49.99f,false,true,out w,out r,out _,out _);
   Check(w>.999f&&r==0,"Meer Decke vor Regen");
   Fenster(50,false,true,out w,out r,out _,out _);
   Check(Nah(w,1)&&r==0,"Meer Regenbeginn bei 50 s");
   Fenster(60,false,true,out w,out r,out _,out _);
   Check(r>.9f&&r<1f,"Meer Regen nach 10 s");
   // Pass: unveränderte Front, Decke ab 82 s, Regen ab 84 s.
   Fenster(24,true,false,out w,out r,out _,out _);
   Check(w==0&&r==0,"Pass Anfang klar");
   Fenster(53,true,false,out w,out r,out _,out _);
   Check(w>.4f&&w<.6f&&r==0,"Pass Wolke halb");
   Fenster(82,true,false,out w,out r,out _,out _);
   Check(Nah(w,1)&&r==0,"Pass Decke vor Regen");
   Fenster(90,true,false,out w,out r,out _,out _);
   Check(Nah(w,1)&&r>.5f,"Pass Regen läuft");
   Fenster(120,true,false,out w,out r,out _,out _);
   Check(Nah(w,1)&&r==0,"Pass Regen vorbei, Decke hält");
   // Pass-Wolkenschwanz und _Gewitter: 200 s bedeckt, Abfall bis 0 bei 340 s,
   // Kälte endet vor 360 s, alles Null weit vor dem 1200-s-Umlauf.
   Fenster(200,true,false,out w,out r,out float k,out float f);
   Check(Nah(w,1)&&r==0&&k>0&&f==0,"Pass 200 s");
   Fenster(270,true,false,out w,out r,out k,out f);
   Check(w>.4f&&w<.6f&&r==0,"Pass Wolke halb im Schwanz");
   float vor=1;
   for(float a=200;a<=340;a+=5){
      Fenster(a,true,false,out w,out r,out _,out _);
      Check(w<=vor+.0001f&&w>=0,"Pass Schwanz fällt monoton");
      vor=w;
   }
   Fenster(340,true,false,out w,out r,out k,out f);
   Check(w==0&&r==0&&f==0,"Pass Schwanz und _Gewitter 0 bei 340 s");
   Fenster(359.99f,true,false,out w,out r,out k,out f);
   Check(w==0&&k<.001f,"Pass Kälte endet vor 360 s");
   Fenster(360,true,false,out w,out r,out k,out f);
   Check(w==0&&r==0&&k==0&&f==0,"Pass 360 s vollständig klar");
   foreach(float periode in new[]{900f,1200f}){
      bool pass=periode>1000f;
      Fenster(Repeat(periode-.001f,periode),pass,false,out w,out r,out k,out f);
      Check(w==0&&r==0&&k==0&&f==0,"Zyklusrand "+(pass?"Pass":"Nicht-Pass"));
      Fenster(Repeat(periode,periode),pass,false,out w,out r,out k,out f);
      Check(w==0&&r==0&&k==0&&f==0,"Zyklusstart "+(pass?"Pass":"Nicht-Pass"));
   }
   // Wolkenphase hat regen==0; ein Regensprung mit dt=0 oder reine Wolken
   // können das synthetische Feld nicht nässen, ein echter Takt zählt genau einmal.
   var feld=new Wasserfeld((x,z)=>0f,null);
   var trocken=new Wasserwetter(0,0,12,1,.2f);
   for(int i=0;i<40;i++)feld.Tick(Wasserfeld.Takt,trocken);
   Check(feld.Vorrat==0,"Wolke ohne Regen nässt nicht vor");
   var regen=new Wasserwetter(.9f,0,12,1,.2f);
   feld.Tick(0f,regen);feld.Tick(-1f,regen);feld.Tick(float.NaN,regen);
   Check(feld.Vorrat==0&&feld.Eintrag==0,"Zeitsprung mit dt=0 nässt nicht vor");
   feld.Tick(Wasserfeld.Takt,regen);
   double soll=.9*Wasserfeld.Takt*.292*Wasserfeld.Anzahl;
   Check(feld.Vorrat>0&&Math.Abs(feld.Eintrag-soll)<1,"Ein Takt Regen "+feld.Eintrag.ToString("F1"));
   feld.Abschliessen();
   yield return null;
   Log("Wetterfensterprobe OK");Application.Quit(0);
 }
}
}
