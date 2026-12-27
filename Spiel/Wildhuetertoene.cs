using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// K3: Stimmen des Tiergefährten. Vollständig gerechnet wie die Gegnerrufe, keine Aufnahme, keine fremde Quelle.
public enum Tierruf {Knurren,Biss,Ruf,Winseln,Freude}
public static class Tierstimmen {
 public const int Rate=32000;
 static readonly Dictionary<int,AudioClip> fertig=new Dictionary<int,AudioClip>();
 static readonly float[] wolfDauer={.95f,.2f,2.3f,.72f,.3f},baerDauer={1.25f,.4f,1.5f,.85f,.5f};
 public static float Dauer(bool baer,Tierruf r)=>(baer?baerDauer:wolfDauer)[(int)r];
 public static AudioClip Clip(bool baer,Tierruf r){
  int key=(int)r+(baer?10:0);if(fertig.TryGetValue(key,out var c)&&c)return c;
  var d=Rechne(baer,r);c=AudioClip.Create("Tier_"+(baer?"Baer_":"Wolf_")+r,d.Length,1,Rate,false);c.SetData(d,0);fertig[key]=c;return c;
 }
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 // Tonhöhe in Hz über den Verlauf u = 0..1.
 static float Hoehe(bool baer,Tierruf r,float u){
  switch(r){
   case Tierruf.Knurren:return baer?58+9*Sin(u*5):84+16*Sin(u*4+.5f);
   case Tierruf.Biss:return baer?Lerp(120,62,u):Lerp(260,140,u);
   case Tierruf.Ruf:return baer?Lerp(88,142,S(0,.25f,u))-62*S(.55f,1,u):Lerp(290,505,S(0,.24f,u))+26*S(.3f,.42f,u)-190*S(.68f,1,u)+7*Sin(u*66)*S(.3f,.5f,u);
   case Tierruf.Winseln:return baer?Lerp(250,150,u):Lerp(760,1240,Sin(PI*Repeat(u*2,1)))*(u<.5f?1:.86f);
   default:return baer?Lerp(92,128,Sin(PI*u)):Lerp(330,470,Sin(PI*u));
  }
 }
 static float Huelle(Tierruf r,float u){
  if(r==Tierruf.Biss)return S(0,.05f,u)*Pow(1-u,2.4f);
  float v=r==Tierruf.Winseln?Repeat(u*2,1):u;return S(0,r==Tierruf.Ruf?.14f:.1f,v)*S(0,r==Tierruf.Ruf?.32f:.3f,1-v);
 }
 public static float[] Rechne(bool baer,Tierruf r){
  float dauer=Dauer(baer,r);int n=(int)(dauer*Rate);var d=new float[n];uint z=(uint)(4211+(int)r*173+(baer?61:0));double phase=0;float rausch=0,hell=0,spitze=0,zitter=0,jitter=0;
  // Rau: Anteil des Flatterns im Kehlkopf. Klar: Heulen und Winseln tragen fast nur den Grundton.
  bool klar=!baer&&(r==Tierruf.Ruf||r==Tierruf.Winseln);float rau=klar?.05f:r==Tierruf.Knurren?.75f:r==Tierruf.Ruf?.5f:.35f,luft=klar?.05f:r==Tierruf.Biss?1.5f:.5f;
  float f1=baer?340:560,f2=baer?860:1350,b1=baer?190:260,b2=baer?300:420,flattern=baer?19:27;int teile=klar?5:baer?22:16;
  for(int i=0;i<n;i++){
   float u=i/(float)n;z^=z<<13;z^=z>>17;z^=z<<5;float w=(z&0xffff)/32768f-1;rausch+=(w-rausch)*(baer?.07f:.13f);hell+=(w-hell)*.45f;
   if(i%160==0)zitter=w;jitter+=(zitter-jitter)*.01f;
   float h=Hoehe(baer,r,u)*(1+(klar?.006f:.09f)*jitter);phase+=h/Rate;
   float s=0;for(int j=1;j<=teile;j++){
    float f=h*j;if(f>9000)break;
    float a=klar?j==1?1:j==2?.3f:.11f/j:(.12f+Exp(-Pow((f-f1)/b1,2))+.6f*Exp(-Pow((f-f2)/b2,2)))/Sqrt(j);
    s+=a*(float)Math.Sin(2*Math.PI*((phase*j)%1.0)+j*j*.7);
   }
   float schlag=Sin(2*PI*flattern*(u*dauer)+2*jitter);s*=1-rau+rau*schlag*schlag*1.5f;
   s+=luft*(rausch*2.2f*(.6f+.4f*schlag)+(r==Tierruf.Biss?hell*Exp(-u*(baer?9:16)):0));
   d[i]=s*Huelle(r,u);spitze=Max(spitze,Abs(d[i]));
  }
  for(int i=0;i<n;i++)d[i]*=.8f/spitze;return d;
 }
}
public sealed partial class Klang {
 readonly double[] tierFrei=new double[5];
 public bool Tierstimme(bool baer,Tierruf r,float laut,float pitch,float panorama){
  double jetzt=AudioSettings.dspTime;if(stumm||geraeusch<=0||laut<=.004f||jetzt<tierFrei[(int)r])return false;
  tierFrei[(int)r]=jetzt+(r==Tierruf.Biss?.12:.4);var e=Kanal(Tierstimmen.Clip(baer,r),laut,Clamp(pitch,.6f,1.5f),panorama);e.timeSamples=0;e.PlayScheduled(jetzt+.016);return true;
 }
}
public partial class Ablauf {
 static readonly float[] tierLaut={.3f,.3f,.42f,.32f,.24f};
 // Gerufen aus Wildhueterwerk.Bild; spielt, was das Tier seit dem letzten Bild gerufen hat.
 internal void WildhueterToene(){
  var f=fahrt;if(f==null||f.Tierrufe.Count==0)return;
  foreach(var x in f.Tierrufe){
   var d=x.ort-f.p.ort;float seite=(Cos(spielWinkel)*d.x-Sin(spielWinkel)*d.y)*.091f;
   ton.Tierstimme(x.baer,x.ruf,tierLaut[(int)x.ruf]/(1+.06f*d.magnitude),(1.12f-.12f*x.mass)*(1+.04f*Sin(x.nr*2.7f)),seite);
  }
  f.Tierrufe.Clear();
 }
}
public partial class Fahrt {
 public struct Tierlaut {public bool baer;public Tierruf ruf;public Vector2 ort;public float mass;public int nr;}
 [NonSerialized]public readonly List<Tierlaut> Tierrufe=new List<Tierlaut>();[NonSerialized]public int TierrufZahl;
 // Ohne Bild (Proben) leert niemand die Liste, deshalb höchstens acht.
 void WhRufen(Tierruf r){
  var b=beiMir;if(b==null||!b.Werte.Gross||b.art==Tierart.Hirsch)return;bool baer=b.art==Tierart.Baer;if(Tierrufe.Count>=8)Tierrufe.RemoveAt(0);
  Tierrufe.Add(new Tierlaut{baer=baer,ruf=r,ort=b.ort,mass=b.mass,nr=++TierrufZahl});if(r==Tierruf.Ruf)b.rufZeit=b.rufDauer=Tierstimmen.Dauer(baer,r);
 }
}
}
