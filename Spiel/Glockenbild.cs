using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Licht und Ton des Glockenhüters. Die Ringe laufen über das vorhandene Lichtbild "wave"; die Töne werden beim ersten Gebrauch berechnet, es gibt keine Dateien.
public partial class Fahrt {
 public struct Glockzeichen {public string art;public Vector2 ort;public float r;public int kunst;}
 [NonSerialized] public readonly List<Glockzeichen> glockzeichen=new List<Glockzeichen>();
 void GlockMelden(string art,Vector2 ort,float r,int kunst=0){
  if(glockzeichen.Count<32)glockzeichen.Add(new Glockzeichen{art=art,ort=ort,r=r,kunst=kunst});
  if(art=="hammer"||art=="schwer"||art=="wand")return;
  Anstoss("wave",ort,art=="nachhall"||art=="hell"?Glockenlehre.Hell:Glockenlehre.Farbe,kunst,r:r);
  if(art=="glocke"||art=="fall")Anstoss("wave",ort,Glockenlehre.Hell,kunst,r:r*.6f);
 }
}
public partial class Ablauf {
 static readonly Dictionary<string,AudioClip> glockKlang=new Dictionary<string,AudioClip>();
 readonly AudioSource[] glockQuellen=new AudioSource[6];int glockStimme;Fahrt glockFahrt;public int GlockToene{get;private set;} // kein öffentliches Feld: Unity speichert es in der Szene mit
 internal void GlockBild(){
  var f=fahrt;if(f==null)return;if(glockFahrt!=f){glockFahrt=f;f.glockzeichen.Clear();}
  if(f.glockzeichen.Count==0)return;foreach(var z in f.glockzeichen)GlockTon(z,f);f.glockzeichen.Clear();
 }
 void GlockTon(Fahrt.Glockzeichen z,Fahrt f){
  if(ton==null||ton.geraeusch<=0||ton.Pausiert)return;
  var d=z.ort-f.p.ort;float laut=(z.art=="fall"?.62f:z.art=="glocke"?.5f:z.art=="nachhall"?.34f:z.art=="wand"?.42f:z.art=="klang"?.16f:.36f)/(1+.08f*d.magnitude);
  if(!glockQuellen[0])for(int i=0;i<glockQuellen.Length;i++){var o=new GameObject("Glockenton");o.transform.SetParent(transform,false);var a=glockQuellen[i]=o.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;}
  var q=glockQuellen[glockStimme++%glockQuellen.Length];q.Stop();q.clip=GlockKlang(z.art);q.volume=ton.stumm?0:Clamp01(laut*ton.geraeusch);q.pitch=z.art=="klang"&&z.kunst==2?1.335f:1+.012f*Sin(65.81f*f.k.Bild);
  q.panStereo=Clamp((Cos(spielWinkel)*d.x-Sin(spielWinkel)*d.y)*.091f,-.86f,.86f);q.Play();GlockToene++;
 }
 public static AudioClip GlockKlang(string art){
  if(glockKlang.TryGetValue(art,out var da)&&da)return da;
  var x=GlockWelle(art);var c=AudioClip.Create("Glocke."+art,x.Length,1,44100,false);c.SetData(x,0);glockKlang[art]=c;return c;
 }
 // Teiltöne einer gegossenen Glocke: Unterton, Prime, Mollterz, Quinte, Oktave und höhere. Hohe Teiltöne verklingen schneller.
 static readonly float[] teilton={.5f,1,1.19f,1.5f,2,2.52f,3.01f,4.17f,5.43f},teilstaerke={.55f,.6f,.5f,.28f,1,.34f,.3f,.2f,.12f};
 public static float[] GlockWelle(string art){
  const int rate=44100;bool hammer=art=="hammer"||art=="schwer"||art=="fall";
  float dauer=art=="hammer"?.45f:art=="schwer"?.7f:art=="hell"?1:art=="klang"?.8f:art=="wand"?1.5f:2.3f,grund=art=="hell"?587:art=="klang"?494:art=="wand"?220:art=="fall"?131:art=="hammer"?330:art=="schwer"?247:165;
  float metall=art=="hammer"?.16f:art=="schwer"?.3f:art=="fall"?.6f:1,anschlag=art=="nachhall"?.09f:art=="wand"?.05f:.002f;
  var x=new float[(int)(rate*dauer)];uint w=2166136261;foreach(char c in art)w=(w^c)*16777619;float tief=0,spitze=0;
  float Los(){w^=w<<13;w^=w>>17;w^=w<<5;return w/2147483648f-1;}
  for(int i=0;i<x.Length;i++){
   float t=i/(float)rate,y=0;
   // Jeder Teilton ist ein leicht verstimmtes Paar, daraus kommt das Schweben.
   for(int j=0;j<teilton.Length;j++){float hz=grund*teilton[j];if(hz>9000)break;y+=teilstaerke[j]*Exp(-t*(1.1f+.75f*j)*2.1f/dauer)*(Sin(2*PI*hz*t)+.6f*Sin(2*PI*hz*1.0035f*t+j));}
   y*=metall*Min(1,t/anschlag)*.4f;
   tief+=.09f*(Los()-tief);
   if(hammer)y+=(1.5f*tief+.8f*Sin(2*PI*(62+70*Exp(-t*28))*t))*Exp(-t*(art=="fall"?9:17))*Min(1,t*700);
   else if(art!="nachhall"&&art!="wand")y+=.8f*tief*Exp(-t*70);
   x[i]=y;
  }
  foreach(float a in x)spitze=Max(spitze,Abs(a));for(int i=0;i<x.Length;i++)x[i]*=.8f/spitze*Min(1,(x.Length-i)/2200f);return x;
 }
}
}
