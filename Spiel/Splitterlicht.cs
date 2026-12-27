using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Splitterlicht (O79): Auf Höchststufe brennen überzählige Splitter in den Laternen der Heimatsiedlung.
// Freiwillig und nur sichtbar: keine Kampfkraft, keine Ware, keine Münzen. Bild und Probe in Splitterlichtbild.cs.
// Dieselben Zahlen stehen als LICHT in tools/fortschritt/spirale.py.
public static class Splitterlicht {
 public const int Preis=40,AbStufe=20;
 public const float Dauer=1800,Voll=2*Dauer; // Sekunden Spielzeit; eine Füllung brennt, höchstens eine liegt im Voraus
 public const float Reichweite=1.3f;
 public static float Pruefe(float rest)=>float.IsNaN(rest)||float.IsInfinity(rest)?0:Clamp(rest,0,Voll);
 public static int Minuten(float rest)=>CeilToInt(rest/60);
}
// Gespeichert ist die Restzeit, nicht das Ende: spielzeit ist nach vielen Stunden zu grob zum Vergleichen.
public sealed partial class Chronik {public float splitterlicht;}
public partial class Fahrt {
 public bool SplitterlichtBrennt=>s.splitterlicht>0;
 // Läuft mit der Spielzeit überall weiter, auch fern der Siedlung. Niemand muss hinsehen.
 void SplitterlichtTick(float dt){
  if(s.splitterlicht==0)return;s.splitterlicht=Max(0,Splitterlicht.Pruefe(s.splitterlicht)-dt);if(s.splitterlicht==0)geaendert=true;
 }
 // Laternenhaken zwischen Fenster und Eckpfosten einer Türseite, fern vom Nachbarhaus und möglichst niemand Dienst tut: Wer dort steht, wird zuerst angesprochen
 // und verdeckte die Laterne sonst (wirt-197, Stall). boden ist der Platz darunter. Gerechnet wird nur, wenn sich am Dorf etwas ändert.
 readonly (Vector2 wand,Vector2 ab)[] laternenHaken=new (Vector2,Vector2)[HausAnzahl];int laternenStand=-1;
 public void LaternenHaken(int haus,out Vector2 wand,out Vector2 ab){
  int stand=1+(DorfdienstDa?1:0)+(SchneiderFach!=null?2:0);for(int i=0;i<lehrerOrt.Length;i++)if(AusbilderDa(i))stand+=4<<i;
  if(stand!=laternenStand){laternenStand=stand;for(int i=0;i<HausAnzahl;i++)laternenHaken[i]=LaternenSeite(i);}
  wand=laternenHaken[haus].wand;ab=laternenHaken[haus].ab;
 }
 // Unter dem Haken kann etwas stehen, dann reicht der Platz zur Tür hin.
 public static Vector2 LaternenPlatz(int haus,Vector2 wand,Vector2 ab){var u=HausRechts(haus);return wand+ab*.9f+u*(Vector2.Dot(HausOrt[haus]-wand,u)>0?.7f:-.7f);}
 (Vector2,Vector2) LaternenSeite(int haus){
  var vorn=HausVorn(haus);if(Vector2.Dot(vorn,g.altar.P-HausOrt[haus])<0)vorn=-vorn;var u=HausRechts(haus);var tisch=SchneiderFach;(Vector2,Vector2) gut=default;float beste=-1e9f;
  for(int i=0;i<2;i++){
   var wand=HausOrt[haus]+vorn*HausHalbe.y+u*(i==0?1.95f:-1.95f);var q=wand+vorn*.9f;float frei=DienstAbstand(q);if(tisch!=null)frei=Min(frei,Vector2.Distance(q,tisch.Arbeitsort));
   float weit=3;for(int j=0;j<HausAnzahl;j++)if(j!=haus){HausPunkt(j,q,out float d);weit=Min(weit,d);} // im Winkel zwischen zwei Häusern sieht sie keiner, dort steht auch ein Baum
   float wert=2*weit+Min(frei,1.5f)-(g.Frei(q,.4f,Offen)||g.Frei(LaternenPlatz(haus,wand,vorn),.4f,Offen)?0:8);if(wert>beste+.01f){beste=wert;gut=(wand,vorn);}
  }
  return gut;
 }
 int LaterneNah(){
  if(!g.Bruch||probe||s.level<Splitterlicht.AbStufe||k==null||k.gefahr>0||p.hp<=0)return -1;
  for(int i=0;i<HausAnzahl;i++)if(HausBewohnbar(i)){LaternenHaken(i,out var wand,out var ab);if(Vector2.Distance(p.ort,wand+ab*.9f)<Splitterlicht.Reichweite)return i;}
  return -1;
 }
 // Wer unter der Laterne steht, meint sie und nicht den Menschen daneben.
 bool SplitterlichtZuerst(){int i=LaterneNah();if(i<0)return false;LaternenHaken(i,out var wand,out var ab);return Vector2.Distance(p.ort,wand+ab*.9f)<DienstAbstand(p.ort);}
 // Ist schon eine Füllung im Voraus da, bietet die Laterne nichts an und verdeckt keine andere Handlung.
 bool SplitterlichtText(out string text){
  text=null;if(LaterneNah()<0||s.splitterlicht>Splitterlicht.Dauer)return false;
  text=(SplitterlichtBrennt?"Splitterlicht nachfüllen":"Splitterlicht entzünden")+"   ·   "+Splitterlicht.Preis+" Splitter für "+Splitterlicht.Minuten(Splitterlicht.Dauer)+" Minuten"+(SplitterlichtBrennt?", brennt noch "+Splitterlicht.Minuten(s.splitterlicht):"");return true;
 }
 bool SplitterlichtTat(){
  if(LaterneNah()<0||s.splitterlicht>Splitterlicht.Dauer)return false;Stopp();
  if(s.splitter<Splitterlicht.Preis){Sage("Es fehlen "+(Splitterlicht.Preis-s.splitter)+" Splitter für das Licht.");return true;}
  bool brannte=SplitterlichtBrennt;s.splitter-=Splitterlicht.Preis;s.splitterlicht=Splitterlicht.Pruefe(s.splitterlicht+Splitterlicht.Dauer);geaendert=true;
  Sage(brannte?"Die Laternen haben Vorrat für weitere "+Splitterlicht.Minuten(Splitterlicht.Dauer)+" Minuten.":"Die Splitter glimmen auf. Im ganzen Dorf brennen die Laternen.");return true;
 }
}
}
