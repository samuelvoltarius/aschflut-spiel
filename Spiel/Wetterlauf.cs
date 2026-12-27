using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Automatisches Wetter im Glockenbruch über das ganze Jahr. Reine Funktion der Spielzeit: Neustart,
// Gebietswechsel und Zeitsprung treffen immer dieselbe Front. Runde 0 (die ersten 1200 s) bleibt die
// feste Einstiegsfolge aus Automatikfenster; danach wählt jede Runde zwei Fronten passend zur Jahreszeit.
public enum Wetterart { Klar, Wolken, Niesel, Regen, Gewitterregen, Schnee }
public struct Wetterfront {
 public Wetterart art;public float beginn,dauer; // Beginn des Niederschlags (oder der dichten Decke) in der Runde
}
public static class Wetterlauf {
 public const float Runde=1200,Anlauf=60,Ausklang=130;
 static float Los(int runde,int fach){unchecked{
  uint v=(uint)runde*2654435761u^(uint)(fach+1)*2246822519u;v^=v>>15;v*=2246822519u;v^=v>>13;v*=3266489917u;v^=v>>16;return (v&0xffffff)/16777216f;}}
 // Gewichte: Klar, Wolken, Niesel, Regen, Gewitterregen, Schnee
 static readonly float[][] gewicht={
  new[]{.20f,.20f,.25f,.23f,.07f,.05f},   // Frühling
  new[]{.38f,.18f,.08f,.13f,.23f,0f},     // Sommer
  new[]{.16f,.24f,.25f,.28f,.05f,.02f},   // Herbst
  new[]{.20f,.24f,.04f,.05f,0f,.47f}};    // Winter
 public static Wetterfront Front(int runde,int nr){
  float beginn=nr*600+100+170*Los(runde,nr*4);
  var g=gewicht[(int)Weltzeit.Zeit(runde*Runde+beginn)];
  float x=Los(runde,nr*4+1);int a=0;while(a<g.Length-1&&x>=g[a]){x-=g[a];a++;}
  if(g[a]<=0)a=0;
  var art=(Wetterart)a;float l=Los(runde,nr*4+2);
  float dauer=art==Wetterart.Gewitterregen?24+26*l:art==Wetterart.Niesel?60+90*l:art==Wetterart.Schnee?50+80*l:40+70*l;
  return new Wetterfront{art=art,beginn=beginn,dauer=dauer};
 }
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 // Werte wie Automatikfenster, jedoch aus der fortlaufenden Spielzeit t
 public static void Bei(float t,out float wolke,out float regen,out float kaelte,out float fall){
  wolke=regen=kaelte=fall=0;
  int r=FloorToInt(t/Runde);float a=t-r*Runde;
  for(int i=0;i<2;i++){
   var f=Front(r,i);if(f.art==Wetterart.Klar)continue;
   float ende=f.beginn+f.dauer;if(a<f.beginn-Anlauf||a>ende+Ausklang)continue;
   bool schauer=f.art==Wetterart.Gewitterregen;
   // Wolken ziehen vor dem Niederschlag zu und lösen sich danach langsam auf.
   float decke=S(f.beginn-(schauer?32:Anlauf),f.beginn-2,a)*(1-S(ende+(schauer?6:25),ende+(schauer?70:Ausklang),a));
   float band=S(f.beginn,f.beginn+(schauer?6:16),a)*(1-S(ende-(schauer?12:20),ende,a));
   float hoch=f.art==Wetterart.Wolken?.62f:f.art==Wetterart.Niesel?.7f:1;
   wolke=Max(wolke,decke*hoch);
   if(f.art==Wetterart.Niesel)regen=Max(regen,band*.26f);
   else if(f.art==Wetterart.Regen)regen=Max(regen,band*.85f);
   else if(schauer)regen=Max(regen,band*1.5f);
   else if(f.art==Wetterart.Schnee){fall=Max(fall,band);kaelte=Max(kaelte,.45f*decke);}
  }
 }
}
public partial class Ablauf {
 // Gemeinsame Quelle für Aussenlicht und die Rückkehr aus der F6-Wahl
 static void Automatikwetter(float t,bool pass,bool meer,out float wolke,out float regen,out float kaelte,out float fall){
  if(pass&&t>=Wetterlauf.Runde)Wetterlauf.Bei(t,out wolke,out regen,out kaelte,out fall);
  else Automatikfenster(Repeat(t,pass?1200:900),pass,meer,out wolke,out regen,out kaelte,out fall);
 }
 // Ein von Hand gewähltes Wetter soll im Winter wie im Sommer wirken: Dann tritt die Jahreszeit über rund
 // 40 s Spielzeit zurück und kehrt mit der Automatik ebenso langsam wieder. Gleiche Zeit ändert nichts.
 float saisonAnteil=1,saisonZeit;Fahrt saisonFahrt;
 float Saisonanteil(float t){
  float ziel=wetterModus==0?1:0,dt=t-saisonZeit;
  if(saisonFahrt!=fahrt||Abs(dt)>WetterNachholen)saisonAnteil=ziel;
  else if(dt>0)saisonAnteil=MoveTowards(saisonAnteil,ziel,dt/40);
  saisonFahrt=fahrt;saisonZeit=t;return saisonAnteil;
 }
 // Vorzeichen: höchster Niederschlag der nächsten sek Sekunden, 0..1. Eine F6-Wahl gilt als Vorhersage.
 internal float Wettervorzeichen(float sek){
  if(fahrt==null||fahrt.probe)return 0;
  if(fahrt.g.Bruch&&wetterModus!=0){var z=wetterZiel[wetterModus];return Clamp01(Max(z[0],z[4]*.66f));}
  float m=0;
  for(int i=1;i<=6;i++){Automatikwetter(fahrt.k.zeit+sek*i/6f,fahrt.g.Bruch,fahrt.g.Meer,out _,out float r,out _,out float s);m=Max(m,Max(r,s*.66f));}
  return Clamp01(m);
 }
}
}
