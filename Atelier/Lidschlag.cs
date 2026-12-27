using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Lidschlag und kleine Blicksprünge, je Person eigener Rhythmus (O118).
//   ruhig 2 bis 8 s unregelmäßig, ab und zu doppelt | bei Arbeit seltener | in Angst schneller | beim großen Blicksprung oft mit
//   Schließen dauert 60 bis 85 ms, Öffnen rund das Dreifache
public sealed class Lidschlag {
 public static bool Zu;                         // nur für Prüfbilder: alle Lider geschlossen
 public float Links{get;private set;} public float Rechts{get;private set;}
 public float X{get;private set;} public float Y{get;private set;}  // Grad; nur für Köpfe ohne eigene Blickführung (Leben)
 public int Zahl{get;private set;}
 static uint folge;uint wuerfel;
 readonly float mittel,flink,versatz;float rest,zeit=9,ab=.075f,auf=.2f,tiefe=1,fix,zielX,zielY;bool doppelt;
 public Lidschlag(){
  wuerfel=1597334677u^(++folge*2654435761u);for(int i=0;i<5;i++)Zufall();
  mittel=Spanne(3.1f,5.2f);flink=Spanne(.9f,1.15f);versatz=Spanne(-.012f,.012f);rest=Spanne(.3f,mittel);fix=Spanne(.2f,1.5f);
 }
 float Zufall(){wuerfel^=wuerfel<<13;wuerfel^=wuerfel>>17;wuerfel^=wuerfel<<5;return (wuerfel&0xFFFFFF)/16777216f;}
 float Spanne(float a,float b)=>Lerp(a,b,Zufall());
 void Los(){zeit=0;Zahl++;ab=Spanne(.060f,.085f)/flink;auf=ab*Spanne(2.4f,3.3f);tiefe=Zufall()<.12f?Spanne(.72f,.9f):1;}
 public void In(float s){rest=s;doppelt=false;}
 public void Blicksprung(){if(zeit>.6f&&Zufall()<.55f){Los();rest=Max(rest,1.2f);}}
 public void Tick(float dt,float angst,float arbeit){
  if(dt<=0)return;dt=Min(dt,.25f);zeit+=dt;rest-=dt;
  if(rest<=0){
   Los();if(doppelt){doppelt=false;rest=Pause(angst,arbeit);}else if(Zufall()<.13f){doppelt=true;rest=Spanne(.30f,.42f);}else rest=Pause(angst,arbeit);
  }
  Links=Zu?1:Form(zeit)*tiefe;Rechts=Zu?1:Form(zeit+versatz)*tiefe;
  // Fixieren, kurz springen, wieder fixieren.
  if((fix-=dt)<=0){
   float ax=zielX,ay=zielY;bool weit=Zufall()<.22f;zielX=weit?Spanne(-9,9):Clamp(zielX*.4f+Spanne(-2.2f,2.2f),-9,9);zielY=weit?Spanne(-6,3):Clamp(zielY*.4f+Spanne(-1.4f,1.2f),-7,4);
   fix=weit?Spanne(.5f,1.6f):Spanne(.35f,2.4f);if(Abs(zielX-ax)+Abs(zielY-ay)>7)Blicksprung();
  }
  float t=1-Exp(-dt*45);X=Lerp(X,zielX,t);Y=Lerp(Y,zielY,t);
 }
 float Pause(float angst,float arbeit){
  float p=mittel*(Zufall()<.18f?Spanne(1.35f,1.9f):Spanne(.55f,1.25f));p*=Lerp(1,1.7f,Clamp01(arbeit));p=Lerp(p,p*.38f,Clamp01(angst));
  return Clamp(p,Lerp(2,.7f,Clamp01(angst)),Lerp(8,12,Clamp01(arbeit)));
 }
 static float Weich(float x){x=Clamp01(x);return x*x*(3-2*x);}
 float Form(float t)=>t<=0?0:t<ab?Weich(t/ab):t<ab+.028f?1:t<ab+.028f+auf?1-Weich(Pow((t-ab-.028f)/auf,.8f)):0;
}
}
