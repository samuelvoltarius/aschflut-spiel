using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --tankmessung [--saaten 16] [--klasse 5] [--ohnemuehle] [--nurregeln]: Hält der begleitende Tank den Endgegner?
// Erst die Regel, dann ganze Gruppenkämpfe mit jeder heilenden Figur (Licht, Segen, Quell) und die Mühle je Grad.
// Fälle prüft nur die Regel; die Siegquoten sind Auskunft zum Vergleich zweier Fassungen mit denselben Saaten.
public partial class Ablauf {
 static readonly (int klasse,int weg)[] tmHeiler={(0,1),(3,2),(5,1)};
 IEnumerator Tankmessung(){
  Bereit();var m=new Kampfmessung(new Fahrt(0,0,2,6088227));int saaten=int.TryParse(Arg("--saaten"),out int sa)?sa:16,nur=int.TryParse(Arg("--klasse"),out int kl)?kl:-1;
  TmRegel(m);yield return null;
  if(!Flag("--nurregeln"))foreach(var (k,w) in tmHeiler){
   if(nur>=0&&nur!=k)continue;string name=Klassentafel.Alle[k].Name+" "+Klassentafel.Name(k,w);
   int siege=0;string t="";for(int i=0;i<saaten;i++){var a=RpKampf(k,w,"voll",61+i*7);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}
   Log("Tankmessung | Gruppe | "+name+" | Siege "+siege+"/"+saaten+" | "+t);
   if(!Flag("--ohnemuehle"))for(int grad=0;grad<3;grad++){
    int n=saaten/2;siege=0;t="";for(int i=0;i<n;i++){var a=MpKampf(k,w,"voll",61+i*7,grad);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}
    Log("Tankmessung | Mühle "+Fahrt.MuehlenGrad[grad]+" | "+name+" | Siege "+siege+"/"+n+" | "+t);
   }
  }
  Log("Tankmessung | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 // Spielfigur ist Heilerin. Der Tank steht bei einem kleinen Helfer, der Endgegner greift sie weiter weg an.
 static void TmRegel(Kampfmessung m){
  foreach(float fern in new[]{7f,18f}){
   var n=KpFertig(0,1);var f=n.f;RpGruppe(f,0);var tank=f.s.gruppe[0];
   var boss=n.Gegner(5,2,true);var helfer=n.Gegner(0,3,richtung:.6f);f.Gruppengegner(boss,25,.01f,2);f.Gruppengegner(helfer,25,.01f);
   Vector2 ort=f.p.ort,weg=ort;float best=1e9f;
   for(int i=0;i<24;i++){var o=f.g.Nahe(ort+Fahrt.Richtung(i*PI/12)*fern,.5f,f.Offen,ort);float d=Abs(Vector2.Distance(o,ort)-fern)+(f.Sicht(o,ort)?0:3);if(d<best){best=d;weg=o;}}
   tank.ort=weg;tank.route.Clear();tank.cd[0]=tank.cd[1]=0;helfer.ort=f.g.Nahe(weg+(weg-ort).normalized*1.6f,.4f,f.Offen,weg);
   int t=0;bool falsch=false;
   for(;t<720;t++){
    foreach(var q in f.k.gegner){q.alarm=6;q.kennt=true;if(q.hass==null)q.hass=new float[Fahrt.Gruppenplaetze];if(t==0){q.hass[0]=9000;q.opfer=0;}}
    f.p.hp=f.fx.hp;tank.hp=tank.max;f.Tick(Fahrt.Takt);f.ausgabe.Clear();
    if(boss.opfer==tank.platz)break;falsch|=helfer.zwangzeit>0;
   }
   m.Fall(t<720&&!falsch&&t<(fern>14?420:60),"Tank holt zuerst den Endgegner zurück, "+fern+" m entfernt, Helfer neben ihm","nach "+(t/60f).ToString("F1")+" s, vorher den Helfer gerufen "+falsch+", Abstand am Anfang "+Vector2.Distance(weg,ort).ToString("F1")+" m");
  }
 }
}
}
