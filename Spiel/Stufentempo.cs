using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Stufentempo (O60): eine Tabelle für Einzelspiel und Server (Server/stufen.py), gerechnet in tools/fortschritt/stufentempo.py.
// Wer hier eine Zahl ändert, ändert sie an allen drei Stellen und lässt "stufentempo.py --abgleich" laufen.
public static class Stufentempo {
 public const int Fassung=1,Hoechst=20;
 // Erfahrung von Stufe L nach L+1.
 public static readonly int[] Bedarf={600,1300,2200,4700,5200,5700,6300,6800,7400,8000,8600,9300,10000,10700,11500,12300,13200,14000,15000};
 public const int Gegner=32,Schuetze=52,Elite=102,Boss=155,Auftrag=550,Hauptauftrag=1100,Arbeit=75,Ort=150,Verlies=1100,VerliesNochmal=150;
 // Einmalige Funde der Reise und Schritte der Klassenlehre (nur Einzelspiel): bis O60 feste Beträge 67, 18 und 20 zur alten Tabelle.
 public const int Truhe=300,Fundort=75,Lehrschritt=75;
 // Verlies je Grad in Prozent (O86): normal, heroisch, Herausforderung.
 public static readonly int[] VerliesGrad={100,130,170};
 public const float ArbeitTakt=60,WiederkehrNach=600,EliteNach=1800,WiederkehrFern=45;
 public static int Grenze(int stufe)=>Bedarf[Clamp(stufe,1,Hoechst-1)-1];
 public static int AltGrenze(int stufe)=>85+stufe*42;
 // Erfahrung nach Abstand der Stufen: deutlich Schwächere lohnen kaum, Stärkere höchstens ein Drittel mehr.
 public static float Faktor(int gegner,int spieler)=>Clamp(1+.06f*(gegner-spieler),.2f,1.3f);
 public static float Leben(int stufe)=>1+.168f*(stufe-1);
 public static float Kraft(int stufe)=>1+.106f*(stufe-1);
 // Einmalige Umrechnung alter Stände: Die Stufe bleibt, der Weg zur nächsten Stufe behält seinen Anteil. Mehrfach rufen schadet nicht.
 public static void Anpassen(Chronik s){
  s.entdeckt??=new List<int>();
  if(s.stufenplan>=Fassung)return;
  if(s.level>=Hoechst)s.xp=0;
  else s.xp=Clamp(CeilToInt(Clamp01(s.xp/(float)AltGrenze(s.level))*Grenze(s.level)),0,Grenze(s.level)-1);
  // Schon besuchte Orte gelten als entdeckt, sonst gäbe es für sie nachträglich Erfahrung.
  if(s.reisen!=null)foreach(var k in s.reisen)if(k?.gesehen!=null)for(int i=0;i<k.gesehen.Length;i++)if(k.gesehen[i])Merke(s,k.id,i);
  s.stufenplan=Fassung;
 }
 public static bool Merke(Chronik s,int gebiet,int zone){int n=gebiet*1000+zone;if(s.entdeckt.Contains(n))return false;s.entdeckt.Add(n);return true;}
}
public sealed partial class Chronik {
 public int stufenplan;            // 0 = Stand von vor O60
 public List<int> entdeckt=new List<int>();
 public float arbeitZuletzt;       // Spielzeit der letzten vergüteten Berufsarbeit
}
public partial class Fahrt {
 // Erfahrung aus allem, was kein Kampf ist.
 public void Erfahrung(int n){if(n<=0||s.level>=w.maxLevel)return;Punkte(n);Anstoss("gain",p.ort,id:n);}
 public void AuftragEP(bool haupt=false)=>Erfahrung(haupt?Stufentempo.Hauptauftrag:Stufentempo.Auftrag);
 // Verlies geschafft: voller Betrag beim ersten Sieg des Spieltags.
 public void VerliesEP(bool ersterSiegHeute,int grad=0)=>Erfahrung((ersterSiegHeute?Stufentempo.Verlies:Stufentempo.VerliesNochmal)*Stufentempo.VerliesGrad[Clamp(grad,0,2)]/100);
 // Eigene Berufsarbeit. Sehr kurze Handgriffe geben anteilig weniger, damit schnelles Wiederholen nichts bringt.
 void ArbeitEP(string akteur){
  if(akteur!="held"&&akteur!="spieler")return;
  float seit=s.spielzeit-s.arbeitZuletzt;if(seit<0||s.arbeitZuletzt<=0)seit=Stufentempo.ArbeitTakt;s.arbeitZuletzt=Max(s.spielzeit,.001f);
  Erfahrung(RoundToInt(Stufentempo.Arbeit*Clamp01(seit/Stufentempo.ArbeitTakt)));
 }
 void Entdeckt(int zone){if(Stufentempo.Merke(s,g.id,zone))Erfahrung(Stufentempo.Ort);}
 // Stufe eines Gegners: die der Reise oder, nach der Wiederkehr, die der Figur. Eine Flut wiegt rund drei Stufen.
 int Grundstufe(Wache m)=>m.stufe>0?m.stufe:k.anfang+1;
 public int Gegnerstufe(Wache m)=>Grundstufe(m)+3*k.flut;
 int KampfEP(Wache m)=>Max(1,Fund.Rund((m.Boss>=0?Stufentempo.Boss:m.elite?Stufentempo.Elite:m.k%3==2?Stufentempo.Schuetze:Stufentempo.Gegner)*Stufentempo.Faktor(Gegnerstufe(m),s.level)));
 [NonSerialized]float wiederkehrTakt;
 // Gewöhnliche Gegner und Eliten kehren zurück, wenn die Figur weit weg und nicht im Kampf ist. Bosse, Gerufene, Gruppengegner und alle in der Mühle bleiben tot.
 void WiederkehrTick(float dt){
  if(probe||g.Muehle||(wiederkehrTakt-=dt)>0)return;wiederkehrTakt=5;if(k.gefahr>0||p.hp<=0)return;
  foreach(var m in k.gegner){
   if(m.hp>0||m.ruf||m.Boss>=0||m.gruppe>0||m.tot<(m.elite?Stufentempo.EliteNach:Stufentempo.WiederkehrNach))continue;
   var ziel=m.gast?m.urheim:m.heim;if((ziel-p.ort).sqrMagnitude<Stufentempo.WiederkehrFern*Stufentempo.WiederkehrFern)continue;
   Wiederkehr(m,ziel);
  }
 }
 void Wiederkehr(Wache m,Vector2 ziel){
  int alt=Grundstufe(m),neu=Max(alt,s.level);
  m.max=Fund.Rund(m.max*Stufentempo.Leben(neu)/Stufentempo.Leben(alt));m.kraft*=Stufentempo.Kraft(neu)/Stufentempo.Kraft(alt);m.stufe=neu;
  m.id=k.nummer++;m.hp=m.max;m.heim=m.urheim=ziel;m.ort=g.Nahe(ziel,m.r,true,ziel);m.gast=m.gebucht=m.ergeben=m.verschont=m.kennt=m.geflohen=m.angeschlagen=m.reiz=false;m.zug=null;m.heimzug=false;
  m.tot=m.alarm=m.starr=m.verlangsamt=m.stoss=m.treffer=m.ritt=m.gesang=m.schwung=m.kerbe=0;m.combo=m.phase=m.bruch=0;m.warten=.5f;m.ausdauer=null;geaendert=true;
 }
}
}
