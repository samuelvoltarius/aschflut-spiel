using System;
using UnityEngine;
namespace Aschflut {
// Abnutzung und Rang der Berufskleidung (O12). Beides folgt aus dem, was die Person wirklich tut:
// Arbeit und Nässe zehren am Stoff, der Schneider flickt (O141), nach drei Flicken gibt es ein neues Gewand.
// Der Rang kommt aus der gespeicherten Berufsstufe. Nichts davon hängt davon ab, ob jemand hinsieht.
public partial class Fahrt {
 // Ein Gewand hält rund zwölf Arbeitstage bis zum ersten Flicken.
 public const float TuchJeArbeitstag=.075f,TuchFlickenAb=.82f;
 public const int TuchFlickenMax=3;
 struct ZunftBasis{public int beruf,rang;public string buch;public float start;}
 static ZunftBasis ZunftGrund(string id){
  ZunftBasis B(int b,int r,string buch,float s)=>new ZunftBasis{beruf=b,rang=r,buch=buch,start=s};
  if(id==FeldPerson)return B(Zunfttuch.Feld,1,"ackerbauer",.34f);
  if(id==MuellerPerson)return B(Zunfttuch.Mueller,2,"mueller",.26f);
  if(id==BaeckerPerson)return B(Zunfttuch.Baecker,2,"baecker",.20f);
  if(id==SchmiedPerson.Id)return B(Zunfttuch.Schmied,2,"schmied",.30f);
  if(id==WirtPerson.Id)return B(Zunfttuch.Wirt,2,"wirt",.16f);
  if(id==Vorortkraft.Id)return B(Zunfttuch.Lager,1,"lagermeister",.24f);
  if(id==ZunftHaendler)return B(Zunfttuch.Handel,3,"haendler",.18f);
  if(id==ZunftBote)return B(Zunfttuch.Bote,1,"bote",.30f);
  if(id==ZunftNachbar)return B(Zunfttuch.Nachbar,0,null,.46f);
  return default;
 }
 // Personen ohne eigenen Eintrag im Dorfleben
 public const string ZunftHaendler="zunft.haendler",ZunftBote="zunft.bote",ZunftNachbar="zunft.nachbar";
 public static string ZunftPerson(int tracht)=>tracht==Berufstracht.Ackerbauer?FeldPerson:tracht==Berufstracht.Baecker?BaeckerPerson:tracht==Berufstracht.Lagermeister?Vorortkraft.Id:
  tracht==Berufstracht.Wirt?WirtPerson.Id:tracht==Berufstracht.Nachbar?ZunftNachbar:ZunftBote;
 // Berufsstufe 1 bis 20: ab 4 Geselle, ab 9 Meister, ab 16 Altmeister. Wer schon Meister war, bleibt es.
 public static int ZunftRang(int stufe,int grund=0)=>Mathf.Clamp(Mathf.Max(grund,stufe>=16?3:stufe>=9?2:stufe>=4?1:0),0,3);
 public Zunftstand Zunft(string id){
  var b=ZunftGrund(id);if(b.beruf==0)return default;
  var a=DorfPersonVon(id);float ab=b.start;int fl=0;
  if(a!=null){ab=a.tuchNeu?a.tuch:Mathf.Min(1,b.start+a.tuch);fl=a.flicken;}
  else{
   // Unterwegs lebende Personen: derselbe Verschleiß, aus der Weltzeit gerechnet.
   float tage=k.zeit/TalfaunaTal.TagLaenge*TuchJeArbeitstag*.8f+b.start,runde=TuchFlickenAb-.24f;
   if(tage>=TuchFlickenAb){float x=tage-TuchFlickenAb;int n=1+Mathf.FloorToInt(x/runde);fl=n%(TuchFlickenMax+1);ab=(fl==0?.04f:.24f)+x%runde;}else ab=tage;
  }
  return new Zunftstand{beruf=b.beruf,rang=ZunftRang(b.buch==null?0:Berufsstufe(id,b.buch),b.rang),abnutzung=Mathf.Clamp01(ab),flicken=fl,saat=(Mathf.Abs(id.Length*37+id[id.Length-1]*13+id[id.Length-2]*7)%97)/9.7f};
 }
 // Aufruf aus DorfBeduerfnisse, dt in Spielsekunden.
 void ZunftTick(DorfPerson a,float dt,bool arbeitet,bool schlaeft,float naesse){
  var b=ZunftGrund(a.id);if(b.beruf==0||!(dt>0))return;
  float tag=dt/TalfaunaTal.TagLaenge,grund=a.tuchNeu?0:b.start;
  // Ein Arbeitstag umfasst etwa ein Drittel des Tages, der Rest reibt kaum.
  float last=schlaeft?0:arbeitet?2.2f:.55f;last*=1+.6f*Mathf.Clamp01(naesse);
  a.tuch=Mathf.Clamp(a.tuch+TuchJeArbeitstag*tag*last,0,1);
  if(grund+a.tuch<TuchFlickenAb||SchneiderBestellen(a.id)||!schlaeft)return;ZunftGeflickt(a);
 }
 // Ohne Schneider flickt jeder nachts selbst. Der Aufruf steht für das fertige Stück, Material und Lohn bucht der Schneider (Schneider.cs).
 void ZunftBehelf(DorfPerson a){a.tuch=.5f;a.tuchNeu=true;geaendert=true;}
 void ZunftGeflickt(DorfPerson a){
  if(a.flicken>=TuchFlickenMax){a.flicken=0;a.tuch=.04f;}else{a.flicken++;a.tuch=.24f;}
  a.tuchNeu=true;geaendert=true;
 }
 static bool ZunftGueltig(DorfPerson a)=>DorfZahl(a.tuch,0,1)&&a.flicken>=0&&a.flicken<=TuchFlickenMax;
}
}
