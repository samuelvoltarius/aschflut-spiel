using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Eigene Töne für Horchen, Flucht und Aufgeben (O23). Vollständig gerechnet, keine Aufnahme, keine fremde Quelle.
// Je Anlass zwei Klangkörper: Kehle (Tier, Mensch, Flutwesen, Geist) und Gehäuse (Glutwesen, Konstrukt).
public static class Gegnerrufe {
 public const int Rate=32000;
 public static readonly string[] Anlass={"horch","flucht","aufgabe"};
 static readonly Dictionary<string,AudioClip> fertig=new Dictionary<string,AudioClip>();
 static readonly float[] dauer={.42f,.62f,1.05f};
 public static bool Gehaeuse(Oberart a)=>a==Oberart.Glutwesen||a==Oberart.Konstrukt;
 public static AudioClip Clip(int anlass,bool gehaeuse){
  string key=Anlass[anlass]+(gehaeuse?"Gehaeuse":"Kehle");
  if(fertig.TryGetValue(key,out var c)&&c)return c;
  var d=Rechne(anlass,gehaeuse);c=AudioClip.Create("Gegner_"+key,d.Length,1,Rate,false);c.SetData(d,0);fertig[key]=c;return c;
 }
 // Tonhöhe über den Verlauf u=0..1 in Hz: fragend steigend, zwei fallende Rufe, langer Abfall.
 static float Hoehe(int anlass,float u)=>anlass==0?Lerp(205,330,u*u):anlass==1?Lerp(560,300,Repeat(u*2,1)):Lerp(300,118,Sqrt(u))*(1+.03f*Sin(u*38));
 static float Huelle(int anlass,float u){
  float v=anlass==1?Repeat(u*2,1):u;
  return SmoothStep(0,1,v/(anlass==2?.12f:.08f))*SmoothStep(0,1,(1-v)/(anlass==2?.55f:.35f))*(anlass==1&&u>=.5f?.7f:1);
 }
 public static float[] Rechne(int anlass,bool gehaeuse){
  int n=(int)(dauer[anlass]*Rate);var d=new float[n];uint z=(uint)(977+anlass*131+(gehaeuse?7:0));double phase=0;float rausch=0,spitze=0;
  float[] teil=gehaeuse?new[]{1f,2.76f,5.4f,8.93f}:new[]{1f,2f,3f,4f,5f,6f};
  for(int i=0;i<n;i++){
   float u=i/(float)n,h=Hoehe(anlass,u)*(gehaeuse?.62f:1);phase+=h/Rate;
   z^=z<<13;z^=z>>17;z^=z<<5;rausch+=((z&0xffff)/32768f-1-rausch)*(gehaeuse?.5f:.16f);
   float s=0;for(int j=0;j<teil.Length;j++){
    // Kehle: zwei Resonanzen um 700 und 1500 Hz; Gehäuse: Teiltöne klingen unterschiedlich schnell ab.
    float f=h*teil[j],a=gehaeuse?Exp(-j*.55f-u*j*1.6f):(.25f+Exp(-Pow((f-700)/330,2))+.55f*Exp(-Pow((f-1500)/420,2)))/(1+j*.35f);
    s+=a*(float)Math.Sin(2*Math.PI*((phase*teil[j])%1.0));
   }
   d[i]=(s*(1+(gehaeuse?0:.22f*Sin(2*PI*31*u*dauer[anlass])))+rausch*(gehaeuse?.5f:.9f))*Huelle(anlass,u);spitze=Max(spitze,Abs(d[i]));
  }
  for(int i=0;i<n;i++)d[i]*=.8f/spitze;return d;
 }
}
public sealed partial class Klang {
 readonly double[] gegnerFrei=new double[3];
 // Höchstens ein Ruf je Anlass in 0,25 s: Ein ganzes Rudel horcht nicht als Lärmteppich.
 public bool Gegnerruf(int anlass,bool gehaeuse,float laut,float pitch,float panorama){
  double jetzt=AudioSettings.dspTime;if(stumm||geraeusch<=0||laut<=.004f||jetzt<gegnerFrei[anlass])return false;
  gegnerFrei[anlass]=jetzt+.25;var e=Kanal(Gegnerrufe.Clip(anlass,gehaeuse),laut,Clamp(pitch,.5f,1.8f),panorama);e.timeSamples=0;e.PlayScheduled(jetzt+.016);return true;
 }
}
public partial class Ablauf {
 int gegnerrufe;
 void Gegnerton(Fahrt.Impuls a,float seite,float weit){
  int anlass=a.art=="horch"?0:a.art=="flieht"?1:a.art=="ergibt"?2:-1;var m=anlass<0?null:fahrt.k.Wacht(a.id);if(m==null)return;
  // Große Körper klingen tiefer.
  float pitch=Clamp(1.32f-.17f*m.hoch,.62f,1.25f)*(1+.05f*Sin(m.id*2.7f));
  if(ton.Gegnerruf(anlass,Gegnerrufe.Gehaeuse(fahrt.OberartVon(m)),(anlass==0?.24f:.36f)/(1+.08f*weit),pitch,seite))gegnerrufe++;
 }
}
}
