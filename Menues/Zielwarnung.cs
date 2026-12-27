using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Warnung, bevor ein Gegner von einem Gefährten auf die eigene Figur wechselt. Reine Anzeige.
// Stufe 1 „achtet auf dich“ (ab 80 % der Bedrohung des Angegriffenen): kleine offene Raute. Stufe 2 „gleich auf dich“ (ab 95 %): Dreieck mit Ausrufezeichen.
// Stufe 3 „greift dich an“: gefüllte Raute, einige Sekunden nach dem Wechsel. Form, Größe und Wort unterscheiden sich, nicht nur die Farbe; nichts blinkt.
// Dazu färbt sich der Rand der eigenen Leiste, ab Stufe 2 kräftiger und doppelt so breit.
// Allein und in der Gruppe rechnet Fahrt.ZielNaehe, in der gemeinsamen Welt meldet der Server „zielwarnung“ {quelle, stufe}: Seine 1 ist hier Stufe 2, seine 2 ist Stufe 3. Die frühe Stufe 1 kommt als stufe 1 mit „frueh“: true. Die Grenzen stehen dort noch einmal (Server/zielwarnung.py).
// Tanks sehen nichts: Bei ihnen soll der Gegner stehen.
public partial class Ablauf {
 const float ZielwarnAb=.8f,ZielwarnAus=.75f,ZielwarnStark=.95f,ZielwarnSchwach=.9f,ZielwarnMindest=1,ZielwechselDauer=2.5f;
 sealed class Zielstand{public int stufe,opfer;public float seit;public bool gesehen;}
 [Serializable] sealed class NetzZielwarnung{public int quelle,stufe;public bool frueh;}
 readonly Dictionary<int,Zielstand> zielstaende=new Dictionary<int,Zielstand>(),netzZielstaende=new Dictionary<int,Zielstand>();
 readonly List<int> zielWeg=new List<int>();
 Fahrt zielFahrt;

 static void ZielSetzen(Zielstand z,int stufe,float t){if(z.stufe!=stufe){z.stufe=stufe;z.seit=t;}}
 void ZielwarnungTick(){
  var f=fahrt;float t=f.k.zeit;if(zielFahrt!=f){zielFahrt=f;zielstaende.Clear();}
  if(!f.GruppeDa||f.MeineRolle==Rolle.Tank||f.p.hp<=0){zielstaende.Clear();return;}
  foreach(var z in zielstaende.Values)z.gesehen=false;
  foreach(var m in f.k.gegner){
   if(m.hp<=0||m.alarm<=0)continue;
   if(!zielstaende.TryGetValue(m.id,out var z))zielstaende[m.id]=z=new Zielstand{opfer=m.opfer,seit=t};
   z.gesehen=true;bool gewechselt=m.opfer==0&&z.opfer!=0;z.opfer=m.opfer;
   if(gewechselt){ZielSetzen(z,3,t);continue;}
   if(m.opfer==0){if(z.stufe<3||t-z.seit>ZielwechselDauer)ZielSetzen(z,0,t);continue;}
   float nah=f.ZielNaehe(m);bool ruf=Fahrt.RufHaelt(m);
   int neu=nah>=ZielwarnStark&&!ruf?2:nah>=ZielwarnAb?1:0;
   if(neu>=z.stufe||z.stufe==3||ruf&&neu==1)ZielSetzen(z,neu,t);
   else if(t-z.seit>ZielwarnMindest){if(nah<ZielwarnAus)ZielSetzen(z,0,t);else if(z.stufe==2&&nah<ZielwarnSchwach)ZielSetzen(z,1,t);}
  }
  zielWeg.Clear();foreach(var p in zielstaende)if(!p.Value.gesehen)zielWeg.Add(p.Key);foreach(int id in zielWeg)zielstaende.Remove(id);
 }
 int Zielstufe(int id,out float alter){alter=0;if(!zielstaende.TryGetValue(id,out var z))return 0;alter=fahrt.k.zeit-z.seit;return z.stufe;}
 // Die dringendste Warnung über alle Gegner, für den eigenen Lebensbalken
 int ZielstufeHoechste(out float alter){int h=0;alter=0;foreach(var p in zielstaende)if(p.Value.stufe>0){float a=fahrt.k.zeit-p.Value.seit;if(p.Value.stufe>h||p.Value.stufe==h&&a>alter){h=p.Value.stufe;alter=a;}}return h;}

 // ---- Gemeinsame Welt: Seine 2 gilt am Server, solange die Figur Ziel ist; gezeigt wird nur der Wechsel. Seine 1 bleibt, bis der Server sie ändert.
 void NetzZielwarnungLoeschen()=>netzZielstaende.Clear();
 bool NetzZielwarnungMeldung(string typ,string json){
  if(typ!="zielwarnung")return false;
  var w=JsonUtility.FromJson<NetzZielwarnung>(json);if(w==null||w.quelle<=0||w.stufe<0||w.stufe>2)return true;
  if(w.stufe==0){netzZielstaende.Remove(w.quelle);return true;}
  if(!netzZielstaende.TryGetValue(w.quelle,out var z)){if(netzZielstaende.Count>=64)netzZielstaende.Clear();netzZielstaende[w.quelle]=z=new Zielstand();}
  ZielSetzen(z,w.stufe==1&&w.frueh?1:w.stufe+1,Time.unscaledTime);return true;
 }
 int NetzZielstufe(int id,out float alter){
  alter=0;if(!netzZielstaende.TryGetValue(id,out var z))return 0;alter=Time.unscaledTime-z.seit;
  var n=NetzZielFigur(id);if(n!=null&&n.hp>0&&(z.stufe<3||alter<=ZielwechselDauer))return z.stufe;
  return 0;
 }
 int NetzZielstufeHoechste(out float alter){int h=0;alter=0;foreach(var p in netzZielstaende){int s=NetzZielstufe(p.Key,out float a);if(s>h||s>0&&s==h&&a>alter){h=s;alter=a;}}return h;}

 // ---- Zeichen
 static string Zielwort(int stufe)=>stufe==3?"greift dich an":stufe==2?"gleich auf dich":"achtet auf dich";
 static int Zielfarbe(int stufe)=>stufe==3?Stil.Schlecht:stufe==2?Stil.Warnung:0xe8cf9a;
 // Setzt beim Erscheinen einmal groß an und ruht dann.
 void Zielzeichen(float x,float y,float g,int stufe,float alter){
  if(stufe<=0)return;g*=1+.45f*Clamp01(1-alter/.25f);
  if(stufe==1){g*=.72f;u.Raute(x,y,g*1.5f,0x0b090f,.8f,true);u.Raute(x,y,g*1.25f,Zielfarbe(1),1);u.Raute(x,y,g*.35f,Zielfarbe(1),1,true);return;}
  if(stufe==2){u.Scheibe(x,y+g*.1f,g*1.25f,0x0b090f,.8f);u.Symbol("warnung",x,y,g,Stil.Warnung);return;}
  u.Raute(x,y,g*1.55f,0x0b090f,.9f,true);u.Raute(x,y,g*1.45f,Stil.Schlecht,1);u.Raute(x,y,g*1.1f,Stil.Schlecht,1,true);
  float d=Max(1.6f,g*.24f);u.Grund(x-d*.5f,y-g*.6f,d,g*.72f,0x1a0906);u.Grund(x-d*.5f,y+g*.3f,d,d,0x1a0906);
 }
 // Randtönung am eigenen Rahmen: Stufe 1 ein schmaler Hauch, ab Stufe 2 kräftig und breiter. Blendet einmal auf und ruht dann.
 void Zielrand(float x,float y,float b,float h,int stufe,float alter){
  if(stufe<=0)return;float an=SmoothStep(0,1,Clamp01(alter/.35f)),kraft=stufe==1?.42f:.62f,tief=Min(h*.5f,stufe==1?12:19);int c=Zielfarbe(stufe);
  u.Verlauf(x,y,b,tief,c,kraft*an,0,true);u.Verlauf(x,y+h-tief,b,tief,c,0,kraft*an,true);
  u.Rahmen(x,y,b,h,c,(stufe==1?.75f:.95f)*an,stufe==1?1.5f:2.5f);
 }
}
}
