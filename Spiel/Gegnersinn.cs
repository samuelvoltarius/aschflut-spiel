using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Was ein Gegner tut, solange er nicht kämpft, und woran er die Spielfigur bemerkt.
// Eigene Zufallsfolge je Gegner (Wache.los): s.Los und s.Wurf bleiben für Beute und Schaden unverändert.
public enum Tat { Keine,Ruhen,Fressen,Streifen,Wachen }
public partial class Fahrt {
 public const float RevierNormal=3.6f,RevierElite=5f,RevierBoss=7f,AlltagWeite=70f;
 struct Schall { public Vector2 ort; public float weite; }
 readonly List<Schall> schall=new List<Schall>(8);
 // Hörweite der Bewegung in Metern: stehen, schleichen, laufen, reiten.
 public float Laut=>Reitet?8.5f:p.schub>0?5.2f:!p.unterwegs?.35f:p.langsam?1.3f:5.2f;
 public void Geraeusch(Vector2 ort,float weite){if(schall.Count<32)schall.Add(new Schall{ort=ort,weite=weite});}
 public static float Revier(Wache m)=>m.Boss>=0?RevierBoss:m.elite?RevierElite:RevierNormal;
 static float Eigenlos(Wache m){
   if(m.los==0)m.los=(uint)(m.id*7919+m.k*104729+17);
   m.los^=m.los<<13;m.los^=m.los>>17;m.los^=m.los<<5;return (m.los&0xffffff)/16777216f;
 }
 // Häuser, dicke Stämme und Felsen (im Freiraumfeld tiefer als 30 cm) verdecken. Ein Ziel, das selbst im Hindernis
 // liegt (Haus als Angriffsziel), bleibt sichtbar: verdeckt ist nur, wer hinter dem Hindernis wieder im Freien steht.
 public bool Verdeckt(Vector2 a,Vector2 b){
   if(g.feld==null||g.karst!=null&&(g.karst.Drin(a)||g.karst.Drin(b)))return false;
   int n=CeilToInt(Vector2.Distance(a,b)/.16f);bool drin=false;
   for(int i=1;i<n;i++){
     var q=Vector2.Lerp(a,b,i/(float)n);if(!g.feld.Enthaelt(q))continue;
     float l=g.feld.Luft(q);
     if(l<-.3f)drin=true;else if(drin&&l>0)return true;
   }
   return false;
 }
 public bool Wand(Vector2 q)=>g.feld!=null&&g.feld.Enthaelt(q)&&!(g.karst!=null&&g.karst.Drin(q))&&!g.FeuerBegehbar(q,0)&&g.feld.Luft(q)<-.3f;
 // Pfeile legen je Takt über 40 cm zurück; deshalb die ganze Strecke prüfen.
 bool WandZwischen(Vector2 a,Vector2 b){
   int n=Max(1,CeilToInt(Vector2.Distance(a,b)/.12f));for(int i=1;i<=n;i++)if(Wand(Vector2.Lerp(a,b,i/(float)n)))return true;return false;
 }
 public float Sichtweite(Wache m){
   float w=m.Boss>=0?10.73f:m.elite?7.51f:6.64f;
   if(m.alarm>0)return w;
   if(p.langsam&&!Reitet)w*=.62f;
   w*=WetterSicht(m);
   if(m.tat==Tat.Ruhen)w*=.55f;else if(m.tat==Tat.Wachen)w*=1.15f;
   return w;
 }
 // Blickfeld: 100 Grad nach jeder Seite, im Alarm 150 Grad.
 public static bool ImBlick(Wache m,Vector2 q)=>Vector2.Distance(m.ort,q)<.9f||Abs(Abstand(m.winkel,Winkel(q-m.ort)))<(m.alarm>0?2.62f:1.75f);
 // Setzt sieht/hoert für den sicheren Kontakt. Ein fernes Geräusch macht nur aufmerksam: der Gegner geht nachsehen.
 void Wahrnehmen(Wache m,float d,bool revier,out bool nah,out bool sieht,out bool hoert){
   float weite=Sichtweite(m);bool still=m.verschont||m.ergeben;
   nah=!still&&d<weite&&revier;
   sieht=!still&&(nah||m.alarm>0)&&ImBlick(m,Zort(m))&&Sicht(m.ort,Zort(m));
   hoert=!still&&revier&&(d<1.1f||d<Laut*.5f);
   if(still||m.alarm>0||sieht||hoert)return;
   float ohr=(m.tat==Tat.Ruhen?.75f:1)*WetterGehoer;
   if(revier&&d<Laut*ohr)Verdacht(m,p.ort,3.4f);
   foreach(var x in schall)if(Vector2.Distance(x.ort,m.ort)<x.weite*ohr&&Vector2.Distance(x.ort,m.heim)<12)Verdacht(m,x.ort,5);
 }
 void Verdacht(Wache m,Vector2 ort,float dauer){
   if(m.verdacht<=0&&m.alarm<=0)Anstoss("horch",m.ort,m.farbe,m.id);
   m.verdacht=Max(m.verdacht,dauer);m.reizort=ort;m.tatzeit=0;
 }
 // Untersucht ein Geräusch: hingehen, dort umsehen, danach zurück in den Alltag.
 void Nachsehen(Wache m,float dt){
   m.verdacht-=dt;
   var weg=m.reizort-m.ort;
   if(weg.magnitude>1.1f&&Vector2.Distance(m.reizort,m.heim)<13)Schreite(m,Winkel(weg),m.tempo*.72f,dt);
   else{m.bewegt=false;m.winkel+=dt*1.5f*Sin(k.Bild*1.9f+m.id);}
 }
 // Ein Schritt in Blickrichtung mit Ausweichen am Hindernis. Falsch, wenn der Gegner feststeckt.
 bool Schreite(Wache m,float richtung,float tempo,float dt){
   m.winkel+=Abstand(m.winkel,richtung)*Min(1,dt*6.5f);
   float l=dt*tempo*Erschoepfung.Tempo(m.ausdauer,m.alarm>0)*(m.verlangsamt>0?.442f:1);
   var alt=m.ort;m.ort=g.Gehe(alt,Richtung(richtung)*l,m.r,Offen);
   if(Vector2.Distance(alt,m.ort)<l*.42f)m.ort=g.Gehe(m.ort,Richtung(richtung+(m.id%2==1?1:-1)*PI*.48f)*l,m.r,Offen);
   float weit=Vector2.Distance(alt,m.ort);m.bewegt=weit>.0005f;return weit>l*.3f;
 }
 void Alltag(Wache m,float dt){
   m.tatzeit-=dt;
   if(m.tatzeit<=0)TatWaehlen(m);
   m.bewegt=false;
   m.droht=Max(0,m.droht-dt);m.weicht=Max(0,m.weicht-dt);
   var weg=m.tatziel-m.ort;
   if(m.tat!=Tat.Wachen&&m.tat!=Tat.Keine&&weg.magnitude>.25f){
     if(!Schreite(m,Winkel(weg),m.tempo*(m.weicht>0?.85f:m.tat==Tat.Fressen?.3f:.44f),dt))m.tatziel=m.ort;
   }else if(m.tat==Tat.Wachen)m.winkel+=dt*.55f*Sin(k.Bild*.6f+m.id*1.7f);
 }
 void TatWaehlen(Wache m){
   float w=Eigenlos(m);bool waechter=m.k<9&&m.k%3==2||m.elite;
   // Träge Verbände (Nacht, Regen) ruhen öfter; die übrigen Tätigkeiten behalten ihr Verhältnis.
   float ruhe=waechter?.12f:.2f,traege=Lerp(.74f,ruhe,Regsam(m));
   if(w>=traege)w=ruhe+(w-traege)/(1-traege)*(1-ruhe);else w=0;
   m.tat=w<ruhe?Tat.Ruhen:w<(waechter?.3f:.5f)?Tat.Fressen:w<(waechter?.6f:.82f)?Tat.Streifen:Tat.Wachen;
   // Hunger und Müdigkeit: Bleibt eines von beiden acht Tätigkeiten lang aus, ist es als Nächstes dran.
   m.ohneFutter++;m.ohneRast++;if(m.ohneFutter>8)m.tat=Tat.Fressen;else if(m.ohneRast>8)m.tat=Tat.Ruhen;
   if(m.tat==Tat.Fressen)m.ohneFutter=0;else if(m.tat==Tat.Ruhen)m.ohneRast=0;
   m.tatzeit=m.tat==Tat.Ruhen?9+7*Eigenlos(m):m.tat==Tat.Fressen?6+6*Eigenlos(m):5+5*Eigenlos(m);
   m.tatziel=m.ort;
   if(!m.gast&&(m.tat==Tat.Ruhen||m.tat==Tat.Fressen)){
     Plaetze(m);var platz=m.tat==Tat.Ruhen?m.ruheort:m.futterort;
     if(g.Direkt(m.ort,platz,m.r+.02f,Offen)){m.tatziel=platz;return;}
   }
   if(m.tat!=Tat.Streifen&&m.tat!=Tat.Fressen)return;
   for(int i=0;i<6;i++){
     var q=m.heim+Richtung(Eigenlos(m)*2*PI)*(Revier(m)*Sqrt(Eigenlos(m)));
     if(g.Bezirk(q)==m.zone&&g.Direkt(m.ort,q,m.r+.02f,Offen)){m.tatziel=q;return;}
   }
 }
}
}
