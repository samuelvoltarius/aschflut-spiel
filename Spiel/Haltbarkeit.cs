using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Z=Aschflut.Haltbarkeitszahlen;
namespace Aschflut {
// Haltbarkeit von Rüstung, Kleidung und Waffen (O139, Vorgabe 24.12.2026). Alle Zahlen: Haltbarkeitszahlen.cs.
// Rüstung nutzt durch Treffer und Niederlagen ab, die Waffe durch eigene Treffer und abgewehrte Schläge. Laufen, Fehlschläge und Duell kosten nichts.
// Nichts geht verloren: Bei Zustand 0 zählen die Werte eines Rüstungsstücks nicht, eine Waffe schlägt nur schwächer, bis geflickt ist.
// Andere Bereiche nehmen nur das hier: Zustand, Machart, Flickpreis, Flicken, ZustandEreignis. Bezahlt wird beim Aufrufer (O141).
public enum Machart {Stoff,Leder,Metall,Holz}
// Was Zustand hat und geflickt werden kann: Fund (Rüstung) und Waffenstand.
public interface IHaltbar {
 float Zustand{get;}      // 0 bis 1
 int Tausendstel{get;}    // 0 bis 1000, die Zahl für Regeln und Server
 int Flicknaehte{get;}    // wie oft ausgebessert
 Machart Machart{get;}
}
public struct Flickpreis {
 public Machart art;
 public string beruf,ware;   // wer es macht (Berufsbuch) und welche Ware er dafür braucht
 public int menge,lohn;      // lohn in Münzen, menge in Stück der Ware
 public string zweitware;public int zweitmenge; // Holz braucht dazu Sehne; sonst null und 0
 public float stunden;       // Arbeitszeit in Spielstunden
 public bool Umsonst=>menge==0&&lohn==0;
}
public struct Zustandswechsel {
 public IHaltbar was;public Fund stueck;public Waffenstand waffe; // genau eins von stueck und waffe ist gesetzt
 public float vorher,nachher;
 public string grund;        // "treffer", "niederlage", "schlag", "abwehr", "geflickt"
}
// Waffen sind keine Funde, jede Klasse hat ihre. Deshalb steht ihr Zustand je Waffe im Spielstand; „Schwert und Schild“ ist ein Stück.
[Serializable] public sealed class Waffenstand:IHaltbar {
 public string kennung;      // Klassentafel.Kennung, ohne Klasse die der Grundform
 public float verschleiss;public int flicken;
 public float Zustand=>1-Clamp01(verschleiss);
 public int Tausendstel=>RoundToInt(Zustand*Z.Voll);
 public int Flicknaehte=>flicken;
 public Machart Machart=>kennung=="krieger"||kennung=="glockenhueter"||kennung=="schattenklinge"?Machart.Metall:Machart.Holz; // Stab, Bogen, Speerstiel, Laute
 public float Kraft=>Z.Waffenkraft(Tausendstel)/(float)Z.Voll;
}
public sealed partial class Chronik {public List<Waffenstand> waffen;} // fehlt in alten Ständen: alle Waffen heil
public static class Haltbarkeit {
 public const float VollAb=Z.VollAb/(float)Z.Voll,Warnung=Z.Warnung/(float)Z.Voll,Behelf=Z.Behelf/(float)Z.Voll;
 // Nur für Messungen: Verlust seit Programmstart in Tausendsteln. 0 Treffer, 1 Niederlagen, 2 Waffe, 3 bis 5 Treffer je Platz
 public static readonly double[] Bilanz=new double[6];
 public const int Plaetze=3;               // Gewand, Armreif, Stiefel. Schmuck und Relikt nutzen sich nicht ab.
 static readonly Machart[] satz={
  Machart.Metall,Machart.Metall,Machart.Leder,   // Hof der Asche
  Machart.Stoff,Machart.Metall,Machart.Leder,    // Mitternachtsloge
  Machart.Stoff,Machart.Metall,Machart.Leder,    // Elfenbeinhof
  Machart.Stoff,Machart.Metall,Machart.Leder},   // Schwarze Krone
  jagd={Machart.Metall,Machart.Metall,Machart.Metall,Machart.Stoff,Machart.Leder,Machart.Leder,Machart.Leder,Machart.Leder,Machart.Leder},
  start={Machart.Stoff,Machart.Stoff,Machart.Leder,Machart.Stoff,Machart.Leder,Machart.Leder,Machart.Stoff,Machart.Leder,Machart.Leder,Machart.Stoff,Machart.Stoff,Machart.Leder};
 public static bool Betrifft(Fund a)=>a!=null&&a.slot>=0&&a.slot<Plaetze;
 public static Machart Art(Fund a)=>!Betrifft(a)?Machart.Metall:!string.IsNullOrEmpty(a.arbeitsBeruf)?Machart.Stoff:
  a.start>0&&a.start<=start.Length?start[a.start-1]:a.schmuck>0&&a.schmuck<=jagd.Length?jagd[a.schmuck-1]:satz[Clamp(a.set,0,3)*3+a.slot];
 static Flickpreis Preis(IHaltbar a,bool umsonst,int rang,int stufe){
  int i=(int)a.Machart;float v=1-a.Zustand;var p=new Flickpreis{art=a.Machart,beruf=Z.Beruf[i],ware=Z.Ware[i],zweitware=Z.Zweitware[i]};
  if(a.Tausendstel>=Z.Voll)return p;
  p.stunden=Z.StundenGrund+Z.StundenVoll*v;if(umsonst)return p;
  p.lohn=Max(1,RoundToInt(v*(Z.LohnGrund+Z.LohnJeRang*rang+Z.LohnJeStufe*stufe)));if(v>=.5f){p.menge=Z.Menge[i];p.zweitmenge=Z.Zweitmenge[i];}return p;
 }
 // Startstücke kosten nichts, solange sie nicht nachgeschmiedet oder aufgewertet sind.
 public static Flickpreis Preis(Fund a)=>Betrifft(a)?Preis(a,a.start>0&&a.gehoben==0&&a.up==0,a.rank,a.Teilestufe):default;
 public static Flickpreis Preis(Waffenstand a,int stufe)=>a==null?default:Preis(a,stufe<=Z.WaffeFreiBis,0,stufe);
}
public sealed partial class Fund:IHaltbar {
 // 0 = heil. Fehlt das Feld in alten Ständen, ist das Stück deshalb voll.
 public float verschleiss;
 public int flicken; // wie oft es ausgebessert wurde, für sichtbare Nähte (O142)
 public float Zustand=>1-Clamp01(verschleiss);
 public int Tausendstel=>RoundToInt(Zustand*Z.Voll);
 public int Flicknaehte=>flicken;
 public Machart Machart=>Haltbarkeit.Art(this);
 public float Zustandsanteil=>Z.Zwanzigstel(Tausendstel)/(float)Z.Schritte;
 public bool Unbrauchbar=>Tausendstel<=0;
 // Was getragen wirklich zählt. Wert(i) bleibt der Wert des heilen Stücks. Ganzzahlig, damit der Server dasselbe rechnet.
 public int WertJetzt(int i)=>(Wert(i)*Z.Zwanzigstel(Tausendstel)*2+Z.Schritte)/(2*Z.Schritte);
}
public partial class Fahrt {
 // Nach jeder merklichen Änderung (mindestens ein Tausendstel). Hängt an dieser Fahrt; nach dem Laden eines Standes neu anmelden.
 public Action<Zustandswechsel> ZustandEreignis;
 int trefferzahl;float waffeZuletzt=float.MinValue;
 static readonly string[] grundwaffe={"magie","bogen","krieger"};
 // Die geführte Waffe; null bei bloßen Händen.
 public Waffenstand Waffe{get{
  string id=Klasse?.Kennung??(s.stil>=0&&s.stil<grundwaffe.Length?grundwaffe[s.stil]:null);if(id==null)return null;
  if(s.waffen==null)s.waffen=new List<Waffenstand>();
  foreach(var a in s.waffen)if(a.kennung==id)return a;
  var neu=new Waffenstand{kennung=id};s.waffen.Add(neu);return neu;}}
 public float WaffenFaktor=>Waffe?.Kraft??1; // auf eigenen Schaden, nicht auf Heilung und Schilde
 // Die eine Stelle, die abnutzt.
 public void Abnutzen(IHaltbar a,float menge,string grund){
  if(probe||a==null||a is Fund f&&!Haltbarkeit.Betrifft(f)||!(menge>0)||a.Zustand<=0)return;
  if(grund=="treffer"&&a is Fund b)Haltbarkeit.Bilanz[3+b.slot]+=menge*Z.Voll;
  Haltbarkeit.Bilanz[a is Waffenstand?2:grund=="niederlage"?1:0]+=menge*Z.Voll;ZustandSetzen(a,a.Zustand-menge,grund);
 }
 // Die eine Stelle, die flickt. guete 0 bis 1: 1 macht wieder heil, .5 die Hälfte des Schadens gut. Verschlechtert nie. Bucht weder Münzen noch Material.
 public bool Flicken(IHaltbar a,float guete){
  if(probe||!Eigen(a)||!(guete>0)||a.Zustand>=1)return false;
  if(a is Fund f)f.flicken=Min(999,f.flicken+1);else if(a is Waffenstand w)w.flicken=Min(999,w.flicken+1);
  ZustandSetzen(a,1-(1-a.Zustand)*(1-Clamp01(guete)),"geflickt");return true;
 }
 bool Eigen(IHaltbar a)=>a is Fund f?Haltbarkeit.Betrifft(f)&&s.Finde(f.id)==f:a is Waffenstand w&&s.waffen!=null&&s.waffen.Contains(w);
 public Flickpreis FlickpreisVon(IHaltbar a)=>a is Fund f?Haltbarkeit.Preis(f):Haltbarkeit.Preis(a as Waffenstand,s.level);
 // Notbehelf überall außerhalb des Kampfes, damit niemand ohne Münzen festsitzt.
 public bool BehelfMoeglich(IHaltbar a)=>!probe&&p.hp>0&&k.gefahr<=0&&Eigen(a)&&a.Tausendstel<Z.Behelf;
 public bool BehelfFlicken(IHaltbar a)=>BehelfMoeglich(a)&&Flicken(a,1-(1-Haltbarkeit.Behelf)/(1-a.Zustand));
 void ZustandSetzen(IHaltbar a,float neu,string grund){
  float vor=a.Zustand;int zahl=a.Tausendstel;var f=a as Fund;var w=a as Waffenstand;float anteil=f?.Zustandsanteil??1;
  if(f!=null)f.verschleiss=1-Clamp01(neu);else w.verschleiss=1-Clamp01(neu);geaendert=true;
  if(f!=null&&f.Zustandsanteil!=anteil&&s.aktiv[f.slot]==f.id)Werte();
  if(a.Tausendstel!=zahl)ZustandEreignis?.Invoke(new Zustandswechsel{was=a,stueck=f,waffe=w,vorher=vor,nachher=a.Zustand,grund=grund});
 }
 // Einhängepunkt in Leiden: was wirklich durchkam, trifft ein Stück. Tiefe Treffer die Stiefel, sonst reihum nach Folge.
 // Kein Wurf aus s.Wurf(), sonst liefen alle Messungen mit festem Startwert anders.
 void HaltbarkeitTreffer(float schaden,float hoehe){
  if(probe||schaden<=0)return;
  int slot=hoehe<.55f?2:Z.Folge[trefferzahl++%Z.Folge.Length];
  Abnutzen(s.Getragen(slot),Z.JeLeben/(float)Z.Voll*(Lehrweg.Rolle==Rolle.Tank?Z.TankAnteil:1)*Min(1,schaden/Max(1,fx.hp)),"treffer");
 }
 void HaltbarkeitNiederlage(){for(int i=0;i<Haltbarkeit.Plaetze;i++)Abnutzen(s.Getragen(i),Z.JeNiederlage/(float)Z.Voll,"niederlage");}
 // Einhängepunkte in Treffer ("schlag") und LehreBlock ("abwehr"). Beide teilen sich eine Uhr, siehe WaffeLuecke.
 void HaltbarkeitWaffe(string grund){
  if(probe)return;
  float zeit=s.spielzeit-waffeZuletzt;if(!(zeit>0&&zeit<Z.WaffeLuecke))zeit=s.spielzeit==waffeZuletzt?0:Z.WaffeLuecke;
  waffeZuletzt=s.spielzeit;if(zeit>0)Abnutzen(Waffe,zeit/(Z.WaffeSekunden*Z.Voll),grund);
 }
 // Kaputte Einträge verwerfen, nie den Spielstand.
 public static void WaffenPruefen(Chronik s){
  if(s.waffen==null){s.waffen=new List<Waffenstand>();return;}
  var da=new HashSet<string>();
  s.waffen.RemoveAll(a=>a==null||Ausruestungsprofile.Klasse(a.kennung)<0||!da.Add(a.kennung));
  foreach(var a in s.waffen){if(!(a.verschleiss>=0&&a.verschleiss<=1))a.verschleiss=0;a.flicken=Clamp(a.flicken,0,999);}
 }
}
}
