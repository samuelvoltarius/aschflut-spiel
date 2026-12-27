using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Vergleich des Flutrufers mit den vorhandenen Klassen (K4): dieselben Aufgaben, dieselbe Spielweise, mehrere Stufen.
// Gemessen wird mit den echten Kampfregeln. Kein Bestanden oder Durchgefallen, nur Zahlen; die Grenzen prüft flutruferprobe.
public partial class Ablauf {
 struct FrWert {public float eins,vier,heil,heilEins;}
 // Punkte in fester Reihenfolge vergeben, damit jede Klasse gleich viele hat.
 static void FrTalente(Fahrt f){for(int runde=0;runde<4;runde++)foreach(int i in new[]{0,1,2,3,5,4,6,7})while(f.TalenteFrei>0&&f.Talent(i,1)){}}
 static Kampfmessung FrFertig(int klasse,int weise,int stufe){var n=KpFertig(klasse,weise,stufe);FrTalente(n.f);n.Frisch(n.f.s.stil);return n;}
 // Schaden je Sekunde und Schlagkraft an stillen Zielen. "kundig" spart die großen Künste für die Flut auf.
 static Func<float> FrSchaden(int klasse,int weise,int stufe,int ziele,bool kundig){
  var n=FrFertig(klasse,weise,stufe);var f=n.f;bool nah=f.s.stil==2;var l=new List<Wache>();
  // Fernkämpfer stehen so, dass auch die Künste um die Figur treffen; Präzision auf 7,5 m.
  float weit=nah?1.7f:klasse==1&&weise==1?7.5f:3.2f;
  for(int i=0;i<ziele;i++)l.Add(n.Gegner(2,weit,ruhig:true,richtung:(i-(ziele-1)*.5f)*(nah?.55f:.3f)));
  var orte=l.ConvertAll(z=>z.ort);return()=>{float summe=0;const int dauer=3600;
  for(int t=0;t<dauer;t++){
   for(int i=0;i<l.Count;i++){var z=l[i];z.ort=orte[i];z.hp=z.max=1e6f;z.starr=9;z.stoss=0;z.alarm=6;z.gesang=0;z.id=l[i].id;}
   f.p.hp=f.fx.hp;f.k.gefahr=1;
   var a=l[ziele/2];bool spart=kundig&&klasse==Flutlehre.Klasse&&f.Flutstand<Flutlehre.Flut&&f.p.fokus<f.fx.fokus*.97f;
   if(!spart){f.Wirke(5,a.ort,null,true,a.id);f.Wirke(3,a.ort,null,true,a.id);if(!(klasse==1&&weise==2&&f.k.fallen?.Count>2))f.Wirke(2,a.ort,null,true,a.id);}
   if(f.p.fokus>f.fx.fokus*.6f)f.Wirke(1,a.ort,null,true,a.id);
   if(l.Count<1)break;
   f.Tick(Fahrt.Takt,default,false,true,false,a.ort,a.id);f.ausgabe.Clear();foreach(var z in l)summe+=1e6f-z.hp;
  }
  return summe/(dauer*Fahrt.Takt)/f.fx.kraft;};
 }
 // Heilung je Sekunde in Anteilen des Lebens: vier ruhende Gefährten und die Figur verlieren dauernd Leben.
 static Func<Vector2> FrHeilung(int klasse,int weise,int stufe,int verletzte){
  var n=FrFertig(klasse,weise,stufe);var f=n.f;RpGruppe(f,0,4,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,6,ruhig:true);return()=>{float gesamt=0,schaden=0;const int dauer=3600;
  for(int t=0;t<dauer;t++){
   z.hp=z.max=1e6f;z.starr=9;z.alarm=6;z.stoss=0;f.k.gefahr=1;f.p.hueter=0;f.p.schild=0;
   foreach(var c in f.s.gruppe){c.ort=f.p.ort+Fahrt.Richtung(c.platz*1.5f)*2;c.schild=0;c.leid.Clear();if(t%60==0)c.hp=Max(c.max*.12f,c.hp-(c.platz<=verletzte?c.max*.2f:0));}
   int arm=0;float l=1;for(int i=0;i<=4;i++)if(f.Lebenvon(i)<l){l=f.Lebenvon(i);arm=i;}
   float vor=0;foreach(var c in f.s.gruppe)vor+=c.hp;
   if(l<.9f){f.Anvisieren(arm);f.RolleWirken(0,0,true);}
   if(l<.9f&&f.p.fokus>f.fx.fokus*.5f)f.Wirke(2,z.ort,null,true,z.id);
   f.Tick(Fahrt.Takt,default,false,true,false,z.ort,z.id);f.ausgabe.Clear();schaden+=1e6f-z.hp;
   foreach(var c in f.s.gruppe)vor-=c.hp;gesamt-=vor;
  }
  gesamt/=dauer*Fahrt.Takt*f.fx.hp;schaden/=dauer*Fahrt.Takt*f.fx.kraft;return new Vector2(gesamt,schaden);};
 }
 IEnumerator Flutrufersimulation(){
  Bereit();string teil=Arg("--teil")??"";int nur=int.TryParse(Arg("--stufe"),out int st)?st:0;
  var namen=new List<string>();var werke=new List<Func<string>>();
  if(teil==""||teil=="werte")foreach(int stufe in new[]{5,10,15,20})for(int k=0;k<Klassentafel.Anzahl;k++)for(int w=1;w<=Klassentafel.Wege(k);w++){
   if(nur>0&&nur!=stufe||Flag("--eigen")&&k!=Flutlehre.Klasse)continue;bool eigen=k==Flutlehre.Klasse,heiler=Klassentafel.Weg(k,w).Rolle==Rolle.Heiler;
   namen.Add("Stufe "+stufe+" | "+Klassentafel.Name(k,w));
   Func<float> e=FrSchaden(k,w,stufe,1,false),v=FrSchaden(k,w,stufe,4,false),e2=eigen?FrSchaden(k,w,stufe,1,true):null,v2=eigen?FrSchaden(k,w,stufe,4,true):null;
   Func<Vector2> h=heiler?FrHeilung(k,w,stufe,1):null,h4=heiler?FrHeilung(k,w,stufe,4):null;
   werke.Add(()=>{string t="Schaden 1 Ziel "+e().ToString("F2")+" | 4 Ziele "+v().ToString("F2");if(eigen)t+=" | kundig "+e2().ToString("F2")+" / "+v2().ToString("F2");
    if(heiler){Vector2 a=h(),b=h4();t+=" | Heilung 1 "+(100*a.x).ToString("F1")+" %, 4 "+(100*b.x).ToString("F1")+" % je s, Schaden dabei "+a.y.ToString("F2")+" / "+b.y.ToString("F2");}return t;});
  }
  if(werke.Count>0){
   // Ohne die Zeile je Zauber im Protokoll läuft es schneller.
   for(int i=0;i<werke.Count;i++){float t0=Time.realtimeSinceStartup;Debug.unityLogger.logEnabled=false;string t;try{t=werke[i]();}finally{Debug.unityLogger.logEnabled=true;}Log("Flutrufersimulation | "+namen[i]+" | "+t+" | "+(Time.realtimeSinceStartup-t0).ToString("F1")+" s");yield return null;}
  }
  int saaten=int.TryParse(Arg("--saaten"),out int sa)?sa:3;
  if(teil==""||teil=="gruppe")for(int k=0;k<Klassentafel.Anzahl;k++)for(int w=1;w<=Klassentafel.Wege(k);w++){
   if(Flag("--eigen")&&k!=Flutlehre.Klasse)continue;string t="";int siege=0;for(int i=0;i<saaten;i++){var a=RpKampf(k,w,"voll",61+i*7);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}
   Log("Flutrufersimulation | Gruppe | "+Klassentafel.Name(k,w)+" | Siege "+siege+"/"+saaten+" | "+t);
  }
  Log("Flutrufersimulation | Ergebnis | fertig");Application.Quit(0);
 }
}
}
