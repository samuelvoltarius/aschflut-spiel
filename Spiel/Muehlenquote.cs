using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Siegquote der Mühle über viele Saaten, nur Regeln. Aufruf: --muehlenprobe --quote [--saaten 24] [--stufen 5] [--grade 0] [--leben 1,0.9] [--wucht 1,0.9] [--zeug RANG[,VERSTÄRKUNG]]
// Jede Figur bekommt dieselben Saaten; "leben" und "wucht" stellen nur den Mühlwächter für Vergleiche um.
public partial class Ablauf {
 static readonly string[] MqRolle={"Tank","Heiler","Schaden"};
 static Action<Fahrt,bool> mqBlick;static int mqStufe=5;
 // Fünf Stücke eines Rangs auf Stufe der Figur, je Saat andere. Gefährten ziehen über Leben und Kraft der Spielfigur mit. Ohne --zeug trägt sie nur die beiden Anfangsstücke.
 static int mqRang=-1,mqUp,mqSaat;
 static void MqZeug(Fahrt f){
  if(mqRang<0)return;for(int i=0;i<mqSaat*13;i++)f.s.Wurf();
  for(int slot=0;slot<5;slot++){var a=f.Wuerfle(slot,mqRang,slot%4,-1,f.s.level);a.rollenMaske=0;a.up=mqUp;f.s.besitz.Add(a);f.s.aktiv[slot]=a.id;}
  f.Werte(true);f.p.hp=f.fx.hp;f.ausgabe.Clear();
 }
 static float[] MqZahlen(string name,string sonst)=>Array.ConvertAll(Arg(name,sonst).Split(','),x=>float.Parse(x,CultureInfo.InvariantCulture));
 static string MqStand(Fahrt f){string t="Stufe "+f.s.level+" Leben "+f.fx.hp+" Kraft "+f.fx.kraft.ToString("F1")+" Gefährten";foreach(var c in f.s.gruppe)t+=" "+c.max;return t;}
 // Pflichtteil der Muehlenprobe. Ein einzelner Lauf ist ein Würfelwurf, geprüft wird deshalb eine Quote über 12 Saaten je Figur.
 // Schwellen aus dem Stand e9cc1ce (24 Saaten: Tank 14, Heiler 15, Schaden 21 Siege): Erwartung bei 12 Saaten minus zwei Standardabweichungen.
 // Schluss ist, sobald das Urteil feststeht. Aufstiege vor dem Boss stehen nur als Auskunft dabei.
 static readonly int[] MqMindest={3,4,8};const int MqSaaten=12,MqGesamt=19;
 IEnumerator MqPruefung(Kampfmessung m){
  var siege=new int[3];var laeufe=new int[3];int summe=0,alle=0,auf=0;var text=new[]{"","",""};bool klar=false;
  mqBlick=(f,boss)=>{if(boss&&f.s.level>f.k.anfang+1)auf++;};
  for(int i=0;i<MqSaaten&&!klar;i++)for(int r=0;r<3&&!klar;r++){
   var a=MpKampf(r==0?2:0,r==2?2:1,"voll",11+i);laeufe[r]++;alle++;if(a.sieg){siege[r]++;summe++;}text[r]+=" | "+(11+i)+": "+a.text;yield return null;
   bool gut=summe>=MqGesamt,aus=summe+3*MqSaaten-alle<MqGesamt;
   for(int j=0;j<3;j++){gut&=siege[j]>=MqMindest[j];aus|=siege[j]+MqSaaten-laeufe[j]<MqMindest[j];}
   klar=gut||aus;
  }
  mqBlick=null;
  for(int r=0;r<3;r++)m.Fall(siege[r]>=MqMindest[r],"Ganze Läufe, Spielfigur "+MqRolle[r]+": mindestens "+MqMindest[r]+" Siege in 12 Saaten",siege[r]+" in "+laeufe[r]+" Läufen"+text[r]);
  m.Fall(summe>=MqGesamt,"Ganze Läufe, alle Figuren: mindestens "+MqGesamt+" Siege in 36",summe+" in "+alle+" Läufen, Aufstiege vor dem Boss "+auf);
 }
 IEnumerator Muehlenquote(){
  int n=int.Parse(Arg("--saaten","24"));var stufen=MqZahlen("--stufen","5");var grade=MqZahlen("--grade","0");var leben=MqZahlen("--leben","1");var wucht=MqZahlen("--wucht","1");var zeug=MqZahlen("--zeug","-1");mqRang=(int)zeug[0];mqUp=zeug.Length>1?(int)zeug[1]:0;Log("Muehlenquote | Zeug | Rang "+mqRang+" Verstärkung "+mqUp);
  foreach(int stufe in stufen)foreach(int grad in grade)for(int v=0;v<leben.Length;v++){
   float l0=Fahrt.waechterLeben,w0=Fahrt.waechterWucht;mqStufe=stufe;string alle="";Fahrt.waechterLeben=l0*leben[v];Fahrt.waechterWucht=w0*wucht[v];
   for(int r=0;r<3;r++){
    var hv=(double[])Haltbarkeit.Bilanz.Clone();float kampf=0;int siege=0;float start=Time.realtimeSinceStartup,rest=0,dauer=0;string verlust="";var auf=new int[21];
    for(int i=0;i<n;i++){
     mqSaat=11+i;
     string an="",boss="";int stand=0;mqBlick=(f,b)=>{if(b){boss=MqStand(f);stand=f.s.level;}else an=MqStand(f);};
     var a=MpKampf(r==0?2:0,r==2?2:1,"voll",11+i,grad);kampf+=a.zeit;if(a.sieg){siege++;dauer+=a.zeit;}else{rest+=a.rest;verlust+=" "+(11+i);}auf[Clamp(stand,0,20)]++;
     if(i==0)Log("Muehlenquote | Stand | "+MqRolle[r]+" | Anfang: "+an+" | Boss: "+boss);
     yield return null;
    }
    string st="";for(int i=0;i<21;i++)if(auf[i]>0)st+=" "+(i==0?"nie":i.ToString())+"x"+auf[i];
    var hb=Haltbarkeit.Bilanz;Log("Muehlenquote | Haltbarkeit | "+MqRolle[r]+" | Rüstung "+(hb[0]-hv[0]).ToString("F1")+" ("+(hb[3]-hv[3]).ToString("F0")+"/"+(hb[4]-hv[4]).ToString("F0")+"/"+(hb[5]-hv[5]).ToString("F0")+") Niederlagen "+(hb[1]-hv[1]).ToString("F1")+" Waffe "+(hb[2]-hv[2]).ToString("F1")+" Tausendstel in "+kampf.ToString("F0")+" s und "+n+" Läufen");
    alle+=" "+MqRolle[r]+" "+siege+"/"+n;
    Log("Muehlenquote | Stufe "+stufe+" Grad "+grad+" Leben "+leben[v]+" Wucht "+wucht[v]+" | "+MqRolle[r]+" | Siege "+siege+"/"+n+", Siegzeit "+(siege>0?RoundToInt(dauer/siege):0)+" s, Wächter bei Verlust "+(siege<n?RoundToInt(100*rest/(n-siege)):0)+" %, Stufe beim Boss"+st+", verlorene Saaten"+verlust+", gerechnet in "+(Time.realtimeSinceStartup-start).ToString("F0")+" s");
   }
   Log("Muehlenquote | Summe | Stufe "+stufe+" Grad "+grad+" Leben "+leben[v]+" Wucht "+wucht[v]+" |"+alle);
   Fahrt.waechterLeben=l0;Fahrt.waechterWucht=w0;
  }
  mqBlick=null;mqStufe=5;mqRang=-1;
 }
}
}
