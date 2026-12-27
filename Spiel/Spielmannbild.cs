using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Licht und Ton des Spielmanns. Die Ringe laufen über das vorhandene Lichtbild "wave"; die Lautentöne werden beim ersten Gebrauch berechnet, es gibt keine Dateien.
public partial class Fahrt {
 public struct Spielzeichen {public string art;public Vector2 ort;public float r;public int nr;}
 [NonSerialized] public readonly List<Spielzeichen> spielzeichen=new List<Spielzeichen>();
 void SpielMelden(string art,Vector2 ort,float r,int nr=0){
  if(spielzeichen.Count<32)spielzeichen.Add(new Spielzeichen{art=art,ort=ort,r=r,nr=nr});
  if(art=="klinge"||art=="schwer"||art=="weise"||art=="lage")return;
  Anstoss("wave",ort,art=="schlag"||art=="drauf"||art=="schrill"?Spielmannslehre.Hell:Spielmannslehre.Farbe,art=="schlag"||art=="drauf"?0:nr,r:r);
 }
}
public partial class Ablauf {
 static readonly Dictionary<string,AudioClip> spielKlang=new Dictionary<string,AudioClip>();
 readonly AudioSource[] spielQuellen=new AudioSource[8];int spielStimme,spielNote;Fahrt spielFahrt;public int SpielToene{get;private set;} // kein öffentliches Feld: Unity speichert es in der Szene mit
 // Begleitung in a-Moll, eine Note je Schlag; Halbtöne über dem Grundton
 static readonly int[] spielMelodie={0,7,12,10,7,3,5,7,0,7,15,12,10,7,5,3};
 internal void SpielBild(){
  var f=fahrt;if(f==null)return;if(spielFahrt!=f){spielFahrt=f;f.spielzeichen.Clear();}
  if(f.spielzeichen.Count==0)return;foreach(var z in f.spielzeichen)SpielTon(z,f);f.spielzeichen.Clear();
 }
 void SpielTon(Fahrt.Spielzeichen z,Fahrt f){
  if(ton==null||ton.geraeusch<=0||ton.Pausiert)return;
  string art=z.art=="klinge"||z.art=="schwer"||z.art=="schrill"||z.art=="weise"||z.art=="akkord"||z.art=="stoss"||z.art=="kreis"?z.art:z.art=="tanz"?"klinge":"saite";
  var d=z.ort-f.p.ort;float laut=(z.art=="schlag"?z.nr>0?.2f:.07f:z.art=="tanz"?.12f:z.art=="drauf"?.2f:z.art=="lage"?.24f:z.art=="akkord"?.42f:z.art=="klinge"?.24f:.36f)/(1+.08f*d.magnitude);
  if(!spielQuellen[0])for(int i=0;i<spielQuellen.Length;i++){var o=new GameObject("Lautenton");o.transform.SetParent(transform,false);var a=spielQuellen[i]=o.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;}
  int halb=z.art=="schlag"?spielMelodie[spielNote++%spielMelodie.Length]:z.art=="drauf"?12:z.art=="lage"?7+5*z.nr:0;
  var q=spielQuellen[spielStimme++%spielQuellen.Length];q.Stop();q.clip=SpielKlang(art);q.volume=ton.stumm?0:Clamp01(laut*ton.geraeusch);q.pitch=art=="saite"?Pow(2,halb/12f):1+.02f*Sin(41.3f*f.k.Bild);
  q.panStereo=Clamp((Cos(spielWinkel)*d.x-Sin(spielWinkel)*d.y)*.091f,-.86f,.86f);q.Play();SpielToene++;
 }
 public static AudioClip SpielKlang(string art){
  if(spielKlang.TryGetValue(art,out var da)&&da)return da;
  var x=SpielWelle(art);var c=AudioClip.Create("Laute."+art,x.Length,1,44100,false);c.SetData(x,0);spielKlang[art]=c;return c;
 }
 // Gezupfte Saiten nach Karplus und Strong: ein Rauschen läuft im Kreis und wird bei jedem Umlauf weicher. Klingen sind kurzes, helles Zischen.
 public static float[] SpielWelle(string art){
  const int rate=44100;float dauer=art=="klinge"?.22f:art=="schwer"?.34f:art=="stoss"?.7f:art=="schrill"?.8f:art=="saite"?1.3f:2f;var x=new float[(int)(rate*dauer)];
  float[] hoehe=art=="saite"?new[]{220f}:art=="akkord"?new[]{110f,164.8f,220f,261.6f,329.6f}:art=="weise"?new[]{130.8f,196f,261.6f,329.6f}:art=="schrill"?new[]{880f,932.3f}:art=="kreis"?new[]{146.8f,220f,293.7f}:art=="stoss"?new[]{98f,146.8f}:new float[0];
  uint w=2166136261;foreach(char c in art)w=(w^c)*16777619;float Los(){w^=w<<13;w^=w>>17;w^=w<<5;return w/2147483648f-1;}
  float versatz=art=="weise"?.09f:art=="akkord"?.018f:.012f;
  for(int s=0;s<hoehe.Length;s++){
   int n=Max(2,RoundToInt(rate/hoehe[s])),start=(int)(s*versatz*rate);var ring=new float[n];float weich=0;for(int i=0;i<n;i++){weich+=.5f*(Los()-weich);ring[i]=weich;}
   for(int i=start,j=0;i<x.Length;i++){float y=ring[j];int j2=(j+1)%n;ring[j]=.4985f*(y+ring[j2])*(art=="schrill"?1:.9995f);x[i]+=y;j=j2;}
  }
  if(art=="klinge"||art=="schwer"||art=="stoss"||art=="kreis"){
   float tief=0,alt=0;float lang=art=="klinge"?.12f:.2f;for(int i=0;i<x.Length;i++){float t=i/(float)rate,r=Los();tief+=.35f*(r-tief);float hell=tief-alt;alt+=.12f*(tief-alt);x[i]+=.9f*hell*Sin(PI*Clamp01(t/lang))+(art=="schwer"||art=="stoss"?.35f*Sin(2*PI*90*t)*Exp(-t*22):0);}
  }
  float spitze=.0001f;foreach(float a in x)spitze=Max(spitze,Abs(a));for(int i=0;i<x.Length;i++)x[i]*=.8f/spitze*Min(1,i/40f)*Min(1,(x.Length-i)/2200f);return x;
 }
}
}
