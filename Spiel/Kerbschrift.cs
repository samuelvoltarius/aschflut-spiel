using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
namespace Aschflut {
// Geschnitzte Schrift für Holz in der Welt. Setzt Kerbbuchstaben (tools/charakter/kerbschrift.py) zu einem Tiefenbild
// für ein ganzes Brett zusammen; WegHolz schneidet es ins Holz, die Maserung läuft durch. Keine Schrift aus der Oberfläche.
public static class Kerbschrift {
 static int zelle,em,links,grund,fassungen,anfang;static byte[] daten;
 static readonly Dictionary<char,(int nr,float weite)> zeichen=new Dictionary<char,(int,float)>();
 static void Laden(){
  if(daten!=null)return;
  var quelle=Resources.Load<TextAsset>("Schrift/kerbschrift");if(!quelle)throw new InvalidOperationException("Kerbschrift fehlt");
  using(var ein=new GZipStream(new MemoryStream(quelle.bytes),CompressionMode.Decompress))using(var aus=new MemoryStream()){ein.CopyTo(aus);daten=aus.ToArray();}
  Resources.UnloadAsset(quelle);
  int I(int o)=>BitConverter.ToInt32(daten,o);
  zelle=I(4);em=I(8);links=I(12);grund=I(16);fassungen=I(20);int n=I(24);
  for(int i=0;i<n;i++)zeichen[(char)I(28+i*8)]=(i,BitConverter.ToSingle(daten,32+i*8));
  anfang=28+n*8;
 }
 // Laufweite in Geviert, mit etwas Luft: der Schnitzer setzt die Buchstaben einzeln.
 static float Weite(char c)=>c==' '?.30f:zeichen.TryGetValue(c,out var z)?z.weite/em+.075f:.30f;
 static float Zufall(ref uint s){s^=s<<13;s^=s>>17;s^=s<<5;return (s&0xffff)/65535f*2-1;}
 // feld: Schriftfeld auf dem Brett, Anteile 0..1 von links unten. mass: Brettgröße in Metern. hoechstens: Geviert in Metern.
 public static Texture2D Brett(IReadOnlyList<string> zeilen,Vector2 mass,Rect feld,float hoechstens,int breite=1024){
  Laden();int hoehe=Mathf.RoundToInt(breite*mass.y/mass.x);var px=new byte[breite*hoehe];float jeMeter=breite/mass.x;
  float lang=.01f;foreach(var z in zeilen){float w=0;foreach(char c in z)w+=Weite(c);lang=Mathf.Max(lang,w);}
  float g=Mathf.Min(hoechstens,Mathf.Min(feld.width*mass.x/lang,feld.height*mass.y/(zeilen.Count*1.02f)))*jeMeter;
  float mitteX=feld.center.x*breite,mitteY=feld.center.y*hoehe;
  for(int zi=0;zi<zeilen.Count;zi++){
   string text=zeilen[zi];uint saat=2166136261;foreach(char c in text)saat=(saat^c)*16777619;if(saat==0)saat=1;Zufall(ref saat);
   float w=0;foreach(char c in text)w+=Weite(c);
   float x=mitteX-w*g*.5f,y=mitteY+((zeilen.Count-1)*.5f-zi)*g*1.02f-g*.22f,neigung=Zufall(ref saat)*.012f,x0=x;
   for(int i=0;i<text.Length;i++){
    char c=text[i];float weite=Weite(c)*g;
    if(zeichen.TryGetValue(c,out var z)){
     float gross=g/em*(1+Zufall(ref saat)*.03f),winkel=Zufall(ref saat)*.030f,hoch=Zufall(ref saat)*g*.018f+(x-x0)*neigung;
     Setze(px,breite,hoehe,z.nr*fassungen+(i+(int)(saat&1))%fassungen,x+.0375f*g,y+hoch,gross,winkel);
    }
    x+=weite;
   }
  }
  var t=new Texture2D(breite,hoehe,TextureFormat.R8,true,true){name="Kerbschrift · "+string.Join(", ",zeilen),wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=8};
  t.SetPixelData(px,0);t.Apply(true,true);return t;
 }
 // Buchstabe mit Grundlinie bei (x,y), y nach oben; die Zellen liegen mit der obersten Zeile zuerst.
 static void Setze(byte[] px,int breite,int hoehe,int nr,float x,float y,float gross,float winkel){
  int o=anfang+nr*zelle*zelle;float c=Mathf.Cos(winkel)/gross,s=Mathf.Sin(winkel)/gross;
  int x0=Mathf.Max(0,Mathf.FloorToInt(x-links*gross-4)),x1=Mathf.Min(breite-1,Mathf.CeilToInt(x+(zelle-links)*gross+4));
  int y0=Mathf.Max(0,Mathf.FloorToInt(y-(zelle-grund)*gross-4)),y1=Mathf.Min(hoehe-1,Mathf.CeilToInt(y+grund*gross+4));
  for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++){
   float dx=i+.5f-x,dy=j+.5f-y,u=links+dx*c+dy*s-.5f,v=grund-(dy*c-dx*s)-.5f;int a=(int)u,b=(int)v;
   if(u<0||v<0||a>=zelle-1||b>=zelle-1)continue;
   float fu=u-a,fv=v-b;int q=o+b*zelle+a;
   float t=Mathf.Lerp(Mathf.Lerp(daten[q],daten[q+1],fu),Mathf.Lerp(daten[q+zelle],daten[q+zelle+1],fu),fv);
   int k=j*breite+i;if(t>px[k])px[k]=(byte)t;
  }
 }
}
}
