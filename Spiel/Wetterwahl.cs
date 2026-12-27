using UnityEngine;
using System;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
// Spielerwahl des Wetters im Glockenbruch (F6). Die gewählten Zielwerte laufen
// durch dieselbe Quelle wie der automatische Ablauf (Aussenlicht), daher folgen
// Partikel, Ton, Boden und Kleidung gemeinsam. Der Übergang rechnet mit
// Spielzeit: in Pause, Hilfe und Foto steht er still.
public partial class Ablauf {
 static readonly string[] wetterNamen={"Automatisch","Trocken","Niesel","Regen","Wolkenbruch","Schnee","Tauwetter"};
 // Ziele je Modus: Regen, Wolke, Trübung, Kälte, Schnee, Tau
 static readonly float[][] wetterZiel={
   null,
   new float[]{0,0,0,0,0,0},
   new float[]{.22f,.35f,.5f,0,0,0},
   new float[]{.9f,.7f,.8f,0,0,0},
   new float[]{1.45f,1,1,0,0,0},
   new float[]{0,0,.8f,1,1,0},
   new float[]{0,0,.12f,0,0,1}};
 int wetterModus;
 bool wetterAktiv;
 float wetterZeit;
 readonly float[] wetterWert=new float[6];
 Fahrt wetterFahrt;
 Bodenwetter wetterBoden;
 internal int Wettermodus=>wetterModus;
 internal string Wettername=>wetterNamen[wetterModus];
 float wTau;
 // Übergang in kleinen festen Spielzeitschritten: Ein großer Zeitsprung (Laden,
 // Zeitraffer) durchläuft bis WetterNachholen dieselbe Folge wie viele kleine
 // Takte; ein noch größerer Sprung gilt als abgesetzt. dt=0 (Pause, wiederholter
 // Aufruf zur selben Zeit) ändert keinen Wert.
 const float WetterTakt=.01f,WetterNachholen=120f,WetterRuhe=.0001f;
 void WetterZuruecksetzen(){
   wetterModus=0;wetterAktiv=false;wTau=0;wetterZeit=0;
   Array.Clear(wetterWert,0,wetterWert.Length);
 }
 // F6 schaltet weiter. Der Boden wird nie zurückgesetzt, nur die Zielwerte ändern sich.
 void WetterTaste(){
   if(fahrt==null||!fahrt.g.Bruch||fahrt.probe)return;
   if(fenster==""&&!hilfe&&!standbild&&Gedrueckt(KeyCode.F6)){
      wetterModus=(wetterModus+1)%wetterNamen.Length;
   }
 }
 // Überschreibt die automatischen Werte, sobald der Spieler ein Wetter wählt.
 // Der Übergang rechnet in Spielzeit: Wolken und Trübung kündigen den Wechsel
  // über rund zehn Sekunden an, Niederschlag folgt erst bei dichterer Decke.
  // Kälte und Tau laufen langsamer, damit kein Umschlag in Sekunden entsteht.
  void WetterWaehlen(ref float regen,ref float wolke,ref float truebe,ref float kaelte,ref float fall){
   if(wetterFahrt!=fahrt||wetterBoden!=bodenfeld){
      WetterZuruecksetzen();wetterFahrt=fahrt;wetterBoden=bodenfeld;
   }
   float t=fahrt.k.zeit,von=wetterZeit;
   wetterZeit=t;
   float dt=t-von;
   if(!(dt>0f))dt=0f;
   float[] ziel=wetterZiel[wetterModus];
   bool automatik=ziel==null;
   if(automatik){
      if(!wetterAktiv){wTau=0;return;}
   }else if(!wetterAktiv){
      // Start beim aktuellen Automatikwert, kein Sprung.
      wetterAktiv=true;
      wetterWert[0]=regen;wetterWert[1]=wolke;wetterWert[2]=truebe;wetterWert[3]=kaelte;wetterWert[4]=fall;wetterWert[5]=0;
   }
   if(dt>WetterNachholen){
      // Nach langer Spielzeit gilt der Übergang als abgesetzt: das manuelle
      // Ziel steht, die Automatik übernimmt wieder. Kein schrittweises Nacheilen.
      if(automatik){wetterAktiv=false;wTau=0;return;}
      for(int i=0;i<6;i++)wetterWert[i]=ziel[i];
      regen=wetterWert[0];wolke=wetterWert[1];truebe=wetterWert[2];kaelte=wetterWert[3];fall=wetterWert[4];wTau=wetterWert[5];
      return;
   }
   bool pass=fahrt.g.Bruch,meer=fahrt.g.Meer;
   int n=dt>0f?Max(1,CeilToInt(dt/WetterTakt)):0;
   float h=n>0?dt/n:0f;
   for(int s=0;s<n;s++){
      float z0,z1,z2,z3,z4,z5;
      if(automatik){
         float aw,ar,ak,af;
         Automatikwetter(von+(s+1)*h,pass,meer,out aw,out ar,out ak,out af);
         z0=ar;z1=aw;z2=aw;z3=ak;z4=af;z5=0f;
      }else{z0=ziel[0];z1=ziel[1];z2=ziel[2];z3=ziel[3];z4=ziel[4];z5=ziel[5];}
      wetterWert[1]+=(z1-wetterWert[1])*(1-Exp(-h/(z1>wetterWert[1]?9f:14f)));
      wetterWert[2]+=(z2-wetterWert[2])*(1-Exp(-h/(z2>wetterWert[2]?9f:14f)));
      float decke=Max(wetterWert[1],wetterWert[2]),sollDecke=Max(z1,z2);
      float schranke=sollDecke>.001f?Clamp01(decke/sollDecke):1f;
      wetterWert[3]+=(z3-wetterWert[3])*(1-Exp(-h/(z3>wetterWert[3]?10f:12f)));
      wetterWert[5]+=(z5-wetterWert[5])*(1-Exp(-h/(z5>wetterWert[5]?12f:10f)));
      wetterWert[4]+=(z4*schranke-wetterWert[4])*(1-Exp(-h/(z4>wetterWert[4]?6f:4f)));
      wetterWert[0]+=(z0*schranke-wetterWert[0])*(1-Exp(-h/(z0>wetterWert[0]?6f:4f)));
   }
   if(automatik&&dt>0f){
      // Erst wenn alle sechs Werte den Automatikstand praktisch erreicht haben,
      // gibt die Übersteuerung ab; der Übergabefehler bleibt unter WetterRuhe.
      float diff=Abs(wetterWert[5]);
      diff=Max(diff,Abs(regen-wetterWert[0]));
      diff=Max(diff,Abs(wolke-wetterWert[1]));
      diff=Max(diff,Abs(truebe-wetterWert[2]));
      diff=Max(diff,Abs(kaelte-wetterWert[3]));
      diff=Max(diff,Abs(fall-wetterWert[4]));
      
      if(diff<WetterRuhe){wetterAktiv=false;wTau=0;return;}
   }
   regen=wetterWert[0];wolke=wetterWert[1];truebe=wetterWert[2];kaelte=wetterWert[3];fall=wetterWert[4];wTau=wetterWert[5];
 }
 // QA: echte Taste, Modusfolge, Anzeige und Pause.
 IEnumerator Wetterwahlprobe(){
   Bereit();ZumTitel();Bildgang();
   yield return Beleg("Titel");
   Prueftaste(KeyCode.Return);Bildgang();
   Check(ort==Ort.Wahl&&bruchDemo,"Demoeintrag");
   Prueftaste(KeyCode.Alpha1);Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("Start");
   var f=fahrt;
   Check(f!=null&&f.g.Bruch&&bodenfeld!=null,"Glockenbruch");
   Check(Wettermodus==0,"Start automatisch");
   f.k.zeit=20;InsBild(.1f,true);
   float zeit0=f.k.zeit;
   for(int m=1;m<=wetterNamen.Length;m++){
      Prueftaste(KeyCode.F6);Bildgang();
      int soll=m%wetterNamen.Length;
      Check(Wettermodus==soll,"Modus "+soll+" nach F6");
      for(int i=0;i<80;i++){f.k.zeit+=.25f;InsBild(.25f);if(i%11==0)yield return null;}
      Log($"Modus {Wettername} · Regen {draussen.regen:F2} · Boden {bodenRegen:F2}/{bodenSchnee:F2} · {draussen.temperatur:F1} °C · Pfütze {bodenfeld.Wasser:F2} · Schnee {bodenfeld.Schneedecke:F2}");
      if(soll==3)Check(draussen.regen>.5f&&bodenRegen>.5f,"Regen wirkt");
      if(soll==4)Check(draussen.regen>1,"Wolkenbruch stärker");
      if(soll==5)Check(bodenSchnee>.3f&&bodenRegen==0,"Schnee wirkt");
      if(soll==6)Check(draussen.regen<.05f&&draussen.temperatur>5,"Tauwetter wirkt");
      if(soll==1)Check(draussen.regen<.05f,"Trocken wirkt");
      yield return Beleg("Wetter"+soll);
   }
   Check(Wettermodus==0,"Zyklus geschlossen");
   // Kein Wasser-Reset beim Wechsel, kein Fortschritt in der Pause.
   Prueftaste(KeyCode.F6);Prueftaste(KeyCode.F6);Prueftaste(KeyCode.F6);Bildgang();
   for(int i=0;i<60;i++){f.k.zeit+=.25f;InsBild(.25f);}
   double eintrag=bodenfeld.EintragLiter;
   Prueftaste(KeyCode.F6);
   Check(bodenfeld.EintragLiter>=eintrag,"Kein Wasser-Reset beim Wechsel");
   Prueftaste(KeyCode.Escape);
   Check(fenster=="pause","Pause");
   int vor=Wettermodus;
   Prueftaste(KeyCode.F6);
   Check(Wettermodus==vor,"Keine Wahl in der Pause");
   float stand=f.k.zeit;
   for(int i=0;i<10;i++)Bildgang(.12f);
   Check(f.k.zeit==stand,"Pause steht");
   Prueftaste(KeyCode.Escape);
   Check(fenster=="","Pause beendet");
   Heimseite();Bildgang();yield return null;Bildgang();
   Check(ort==Ort.Titel,"Titel");
   Prueftaste(KeyCode.Return);Bildgang();Prueftaste(KeyCode.Alpha1);Bildgang();
   Prueftaste(KeyCode.Return);yield return Beleg("Neustart");
   f=fahrt;
   f.k.zeit=20;InsBild(.1f,true);InsBild(.25f);
   Check(f.g.Bruch&&Wettermodus==0&&!wetterAktiv,"Zurückgesetzt nach Titel");
   Log("Wetterwahlprobe OK");Application.Quit(0);
 }
}
}
