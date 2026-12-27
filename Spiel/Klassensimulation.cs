using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Vergleich aller fertigen Klassen und Wege mit den echten Kampfregeln: dieselben Aufgaben, dieselbe Spielweise. Nur Zahlen, kein Bestanden.
// --klassensimulation [--teil werte|gruppe|nutzen] [--klasse 3] [--stufe 10] [--saaten 3]
public partial class Ablauf {
 // Punkte in fester Reihenfolge vergeben, damit jede Klasse gleich viele hat.
 static Kampfmessung KsFertig(int klasse,int weise,int stufe){
  var n=KpFertig(klasse,weise,stufe);var f=n.f;for(int runde=0;runde<4;runde++)foreach(int i in new[]{0,1,2,3,5,4,6,7})while(f.TalenteFrei>0&&f.Talent(i,1)){}n.Frisch(f.s.stil);return n;
 }
 // Schaden je Sekunde und Schlagkraft an stillen Zielen. "kundig" hebt große Künste auf, bis sie sich lohnen (Klassenwerk.Lohnt).
 static float KsSchaden(int klasse,int weise,int stufe,int ziele,bool kundig){
  var n=KsFertig(klasse,weise,stufe);var f=n.f;bool nah=f.s.stil==2;var l=new List<Wache>();float summe=0;const int dauer=3600;
  float weit=nah?1.7f:klasse==1&&weise==1?7.5f:3.2f; // Fernkämpfer so, dass auch die Künste um die Figur treffen; Präzision auf 7,5 m
  for(int i=0;i<ziele;i++)l.Add(n.Gegner(2,weit,ruhig:true,richtung:(i-(ziele-1)*.5f)*(nah?.55f:.3f)));
  var orte=l.ConvertAll(z=>z.ort);var a=l[ziele/2];
  for(int t=0;t<dauer;t++){
   for(int i=0;i<l.Count;i++){var z=l[i];z.ort=orte[i];z.hp=z.max=1e6f;z.starr=9;z.stoss=0;z.alarm=6;z.gesang=0;}
   f.p.hp=f.fx.hp;f.k.gefahr=1;
   if(!kundig||f.Werk.Lohnt(f)||f.p.fokus>f.fx.fokus*.97f){f.Wirke(5,a.ort,null,true,a.id);f.Wirke(3,a.ort,null,true,a.id);if(!(klasse==1&&weise==2&&f.k.fallen?.Count>2))f.Wirke(2,a.ort,null,true,a.id);}
   if(f.p.fokus>f.fx.fokus*.6f)f.Wirke(1,a.ort,null,true,a.id);
   f.Tick(Fahrt.Takt,default,false,true,false,a.ort,a.id);f.ausgabe.Clear();foreach(var z in l)summe+=1e6f-z.hp;
  }
  return summe/(dauer*Fahrt.Takt)/f.fx.kraft;
 }
 // x Heilung je Sekunde in Anteilen des Lebens, y Schaden dabei. Ruhende Gefährten verlieren dauernd Leben.
 static Vector2 KsHeilung(int klasse,int weise,int stufe,int verletzte){
  var n=KsFertig(klasse,weise,stufe);var f=n.f;RpGruppe(f,0,4,5,6);f.s.gruppeRuht=true;bool nah=f.s.stil==2;var z=n.Gegner(2,nah?1.7f:6,ruhig:true);var ort=z.ort;float gesamt=0,schaden=0;const int dauer=3600;
  for(int t=0;t<dauer;t++){
   z.ort=ort;z.hp=z.max=1e6f;z.starr=9;z.alarm=6;z.stoss=0;f.k.gefahr=1;f.p.hueter=0;f.p.schild=0;
   foreach(var c in f.s.gruppe){c.ort=f.p.ort+Fahrt.Richtung(c.platz*1.5f)*2;c.schild=0;c.leid.Clear();if(t%60==0)c.hp=Max(c.max*.12f,c.hp-(c.platz<=verletzte?c.max*.2f:0));}
   int arm=0;float l=1;for(int i=0;i<=4;i++)if(f.Lebenvon(i)<l){l=f.Lebenvon(i);arm=i;}
   float vor=0;foreach(var c in f.s.gruppe)vor+=c.hp;
   if(l<.9f){f.Anvisieren(arm);f.RolleWirken(0,0,true);if(f.p.fokus>f.fx.fokus*.5f)f.Wirke(2,z.ort,null,true,z.id);}
   f.Tick(Fahrt.Takt,default,false,true,false,z.ort,z.id);f.ausgabe.Clear();schaden+=1e6f-z.hp;
   foreach(var c in f.s.gruppe)vor-=c.hp;gesamt-=vor;
  }
  return new Vector2(gesamt/(dauer*Fahrt.Takt*f.fx.hp),schaden/(dauer*Fahrt.Takt*f.fx.kraft));
 }
 // Standhaftigkeit: Sekunden, bis vier Gegner die Figur ohne Tränke und Ausweichen fällen; höchstens 120.
 static float KsHalten(int klasse,int weise,int stufe){
  var n=KsFertig(klasse,weise,stufe);var f=n.f;var l=new List<Wache>();for(int i=0;i<4;i++)l.Add(n.Gegner(2,1.8f,richtung:i*1.57f));int t=0;
  for(;t<7200&&f.p.hp>0;t++){
   foreach(var z in l){z.hp=z.max=1e6f;z.alarm=6;z.kennt=true;}f.k.gefahr=1;var a=l[0];
   f.Wirke(4,null,null,true);f.Wirke(5,a.ort,null,true,a.id);f.Wirke(3,a.ort,null,true,a.id);f.Wirke(2,a.ort,null,true,a.id);
   f.Tick(Fahrt.Takt,default,false,true,false,a.ort,a.id);f.ausgabe.Clear();
  }
  return t/60f;
 }
 // Nutzen für die Gruppe: dieselben Gefährten am selben stillen Ziel, nur die Spielfigur wechselt. x Schaden der Figur, y der Gefährten, je Sekunde.
 static Vector2 KsNutzen(int klasse,int weise,int stufe,params int[] wer){
  var n=KsFertig(klasse,weise,stufe);var f=n.f;f.s.gruppe.Clear();RpGruppe(f,wer);bool nah=f.s.stil==2;var z=n.Gegner(2,nah?1.7f:6,ruhig:true);var ort=z.ort;float ich=0,alle=0;const int dauer=7200;
  for(int t=0;t<dauer;t++){
   z.ort=ort;z.hp=z.max=1e6f;z.starr=9;z.alarm=6;z.stoss=0;f.k.gefahr=1;f.p.hp=f.fx.hp;foreach(var c in f.s.gruppe){c.hp=c.max;c.leid.Clear();}
   if(f.MeineRolle==Rolle.Stuetze){f.RolleWirken(1,0,true);f.RolleWirken(0,z.id,true);}
   f.Wirke(5,z.ort,null,true,z.id);f.Wirke(3,z.ort,null,true,z.id);f.Wirke(2,z.ort,null,true,z.id);float vor=f.Bericht.getan[0];
   f.Tick(Fahrt.Takt,default,false,true,false,z.ort,z.id);f.ausgabe.Clear();alle+=1e6f-z.hp;ich+=Max(0,f.Bericht.getan[0]-vor);
  }
  return new Vector2(ich,alle-ich)/(dauer*Fahrt.Takt);
 }
 static int KsWer(string name)=>Array.FindIndex(Anwaerter.Alle,a=>a.Name==name);
 IEnumerator KsNutzenAlle(){
  int[] rest={KsWer("Hartwin"),KsWer("Ilse"),KsWer("Jorun"),KsWer("Kerrin")};
  foreach(int stufe in new[]{5,10,20}){
   Vector2 basis=default;foreach(var (k,w) in new[]{(2,2),(2,3),(1,3),(5,3),(7,1),(7,3)}){
    if(Klassentafel.Weg(k,w)==null)continue;Debug.unityLogger.logEnabled=false;Vector2 a;try{a=KsNutzen(k,w,stufe,rest);}finally{Debug.unityLogger.logEnabled=true;}if(k==2&&w==2)basis=a;
    Log("Klassensimulation | Nutzen Stufe "+stufe+" | Spielfigur "+Klassentafel.Alle[k].Name+" "+Klassentafel.Name(k,w)+" | eigen "+a.x.ToString("F1")+", Gefährten "+a.y.ToString("F1")+" ("+(100*(a.y/basis.y-1)).ToString("+0.0;-0.0")+" %), Gruppe "+(a.x+a.y).ToString("F1")+" ("+(100*((a.x+a.y)/(basis.x+basis.y)-1)).ToString("+0.0;-0.0")+" %)");yield return null;}
   foreach(var name in new[]{"Lorenz","Thea","Arvid","Tjark","Jannis"}){int i=KsWer(name);if(i<0||!Anwaerter.Alle[i].Da)continue;
    Debug.unityLogger.logEnabled=false;Vector2 a;try{a=KsNutzen(2,2,stufe,rest[0],rest[1],rest[2],i);}finally{Debug.unityLogger.logEnabled=true;}
    Log("Klassensimulation | Nutzen Stufe "+stufe+" | Krieger mit "+name+" statt Kerrin | Gruppe "+(a.x+a.y).ToString("F1")+" ("+(100*((a.x+a.y)/(basis.x+basis.y)-1)).ToString("+0.0;-0.0")+" %)");yield return null;}
  }
 }
 IEnumerator Klassensimulation(){
  Bereit();string teil=Arg("--teil")??"";int nur=int.TryParse(Arg("--stufe"),out int st)?st:0,eine=int.TryParse(Arg("--klasse"),out int kl)?kl:-1,saaten=int.TryParse(Arg("--saaten"),out int sa)?sa:3;
  if(teil=="nutzen"){yield return KsNutzenAlle();Log("Klassensimulation | Ergebnis | fertig");Application.Quit(0);yield break;}
  if(teil!="gruppe")foreach(int stufe in new[]{5,10,15,20})for(int k=0;k<Klassentafel.Anzahl;k++)for(int w=1;w<=Klassentafel.Wege(k);w++){
   if(nur>0&&nur!=stufe||eine>=0&&eine!=k||Flag("--neu")&&k!=3&&k!=7)continue;string t;Debug.unityLogger.logEnabled=false; // ohne die Zeile je Kunst läuft es schneller
   try{
    t="Schaden 1 Ziel "+KsSchaden(k,w,stufe,1,false).ToString("F2")+" | 4 Ziele "+KsSchaden(k,w,stufe,4,false).ToString("F2");
    if(Klassentafel.Alle[k].Werk.EigeneKraft)t+=" | kundig "+KsSchaden(k,w,stufe,1,true).ToString("F2")+" / "+KsSchaden(k,w,stufe,4,true).ToString("F2");
    t+=" | hält "+KsHalten(k,w,stufe).ToString("F0")+" s";
    if(Klassentafel.Weg(k,w).Rolle==Rolle.Heiler){Vector2 a=KsHeilung(k,w,stufe,1),b=KsHeilung(k,w,stufe,4);t+=" | Heilung 1 "+(100*a.x).ToString("F1")+" %, 4 "+(100*b.x).ToString("F1")+" % je s, Schaden dabei "+a.y.ToString("F2")+" / "+b.y.ToString("F2");}
   }finally{Debug.unityLogger.logEnabled=true;}
   Log("Klassensimulation | Stufe "+stufe+" | "+Klassentafel.Alle[k].Name+" "+Klassentafel.Name(k,w)+" | "+t);yield return null;
  }
  if(teil!="werte")for(int k=0;k<Klassentafel.Anzahl;k++)for(int w=1;w<=Klassentafel.Wege(k);w++){
   if(eine>=0&&eine!=k)continue;string t="";int siege=0;for(int i=0;i<saaten;i++){var a=RpKampf(k,w,"voll",61+i*7);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}
   Log("Klassensimulation | Gruppe | "+Klassentafel.Alle[k].Name+" "+Klassentafel.Name(k,w)+" | Siege "+siege+"/"+saaten+" | "+t);
  }
  Log("Klassensimulation | Ergebnis | fertig");Application.Quit(0);
 }
}
}
