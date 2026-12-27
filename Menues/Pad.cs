using System;
using System.Runtime.InteropServices;
using UnityEngine;
namespace Aschflut {
// Controller über XInput: Unitys alte Achsen kennen hier weder Steuerkreuz noch rechten Stick.
// Flanken und Wiederholung werden je Bild einmal berechnet; ohne Controller bleibt alles still.
public static class Pad {
 [StructLayout(LayoutKind.Sequential)]struct Lage{public uint nr;public ushort knopf;public byte lt,rt;public short lx,ly,rx,ry;}
 [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")]static extern uint Lies(uint nr,out Lage l);
 public const int Hoch=1,Runter=2,Links=4,Rechts=8,Start=0x10,Zurueck=0x20,LB=0x100,RB=0x200,A=0x1000,B=0x2000,X=0x4000,Y=0x8000;
 static int alt,neu,bild=-1;static float wieder,naechste;static bool fehlt;static int nr=-1;
 public static Vector2 Rechter{get;private set;}
 public static bool Verbunden=>nr>=0;
 public static bool Unten(int k)=>(neu&~alt&k)!=0;
 public static void Tick(float zeit){
  if(bild==Time.frameCount||fehlt)return;bild=Time.frameCount;alt=neu;neu=0;Rechter=Vector2.zero;
  if(!Application.isFocused||nr<0&&zeit<naechste)return;
  try{
   Lage l=default;
   if(nr<0||Lies((uint)nr,out l)!=0){nr=-1;for(uint i=0;i<4&&nr<0;i++)if(Lies(i,out l)==0)nr=(int)i;}
   if(nr<0){naechste=zeit+2;return;} // die Suche nach leeren Anschlüssen ist teuer
   neu=l.knopf;const int T=16000;
   if(l.lx<-T)neu|=Links;else if(l.lx>T)neu|=Rechts;
   if(l.ly>T)neu|=Hoch;else if(l.ly<-T)neu|=Runter;
   float F(short a)=>Mathf.Abs(a)<7800?0:a/32768f;Rechter=new Vector2(F(l.rx),F(l.ry));
   int r=neu&15;if(r==0||r!=(alt&15))wieder=zeit+.38f;else if(zeit>wieder){alt&=~15;wieder=zeit+.09f;}
  }catch(Exception e){fehlt=true;Debug.Log("[Aschflut] Controller · "+e.GetType().Name);}
 }
}
}
