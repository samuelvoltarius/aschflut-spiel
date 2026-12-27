using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Aschflut {
// O57: Was läuft in einer Rechenspitze? Jede Marke bekommt die reine Rechenzeit seit der vorigen. Ohne Probe kostet sie einen Vergleich.
public static class Zeitmarke {
 public static bool An;static double letzt;public static readonly Dictionary<string,double> Schritt=new Dictionary<string,double>();
 public static void Beginn(){if(!An)return;Schritt.Clear();letzt=Rechenzeit.Ms;}
 public static void M(string was){if(!An)return;double t=Rechenzeit.Ms;Schritt.TryGetValue(was,out double v);Schritt[was]=v+t-letzt;letzt=t;}
}
public partial class Ablauf {
 static uint SpSumme(string t){uint h=2166136261;foreach(char c in t){h^=c;h*=16777619;}return h;}
 // --spitzenprobe [--bildtakt] [--tage N] [--zweimal]: Dorf in der Szene, trocken und Regen im Wechsel. Nennt die teuersten Schritte mit ihren Teilen und den Endstand als Prüfsumme.
 IEnumerator Spitzenprobe(){
  bool zweimal=Flag("--zweimal");nochmal:var de=CultureInfo.InvariantCulture;float takt=KpTakt("SPITZE");int tage=1;var arg=Environment.GetCommandLineArgs();int ai=Array.IndexOf(arg,"--tage");if(ai>0)tage=int.Parse(arg[ai+1],de);
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
  f.DorfWetter=()=>Mathf.Repeat(f.k.zeit,600)<420?new Vector4(0,16,0,1):new Vector4(.8f,12,.2f,5);
  var teile=new Dictionary<string,double[]>();var top=new List<(double ms,string text)>();int schritte=0,u4=0,u8=0,u16=0;double summe=0;
  Log("SPITZE | Vorübersetzt "+Vorwaermen.Methoden+" Methoden, "+Vorwaermen.Fehler+" Fehler, "+(Vorwaermen.Fertig?"fertig nach "+Vorwaermen.Dauer.ToString("F0",de)+" ms":"noch nicht fertig"));if(Vorwaermen.Fertig){string aus="";foreach(var t in Vorwaermen.Ausgelassen)aus+=t.FullName+" ";Log("SPITZE | Nicht vorübersetzt: "+aus);}Zeitmarke.An=true;double _=Rechenzeit.Ms;int zahl=Mathf.RoundToInt(tage*TalfaunaTal.TagLaenge/takt);
  for(int i=0;i<zahl;i++){
   f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;int gc=GC.CollectionCount(0);Zeitmarke.Beginn();double t0=Rechenzeit.Ms;f.Tick(takt);double ms=Rechenzeit.Ms-t0;Zeitmarke.M("Rest");gc=GC.CollectionCount(0)-gc;
   schritte++;summe+=ms;if(ms>4)u4++;if(ms>8)u8++;if(ms>16)u16++;
   foreach(var x in Zeitmarke.Schritt){if(!teile.TryGetValue(x.Key,out var v))teile[x.Key]=v=new double[4];v[0]+=x.Value;v[1]=Math.Max(v[1],x.Value);if(x.Value>4)v[2]++;if(x.Value>8)v[3]++;}
   if(top.Count<40||ms>top[top.Count-1].ms){var l=new List<KeyValuePair<string,double>>(Zeitmarke.Schritt);l.Sort((a,b)=>b.Value.CompareTo(a.Value));string t="";for(int j=0;j<Math.Min(5,l.Count);j++)if(l[j].Value>.3)t+=l[j].Key+" "+l[j].Value.ToString("F1",de)+" · ";
    top.Add((ms,"Schritt "+i+", Zeit "+f.k.zeit.ToString("F1",de)+(gc>0?", Speicherbereinigung":"")+" | "+t));top.Sort((a,b)=>b.ms.CompareTo(a.ms));if(top.Count>40)top.RemoveAt(40);}
   if(i%600==599)yield return null;
  }
  Zeitmarke.An=false;
  Log("SPITZE | "+schritte+" Schritte, Mittel "+(summe/schritte).ToString("F2",de)+" ms, über 4 ms "+u4+", über 8 ms "+u8+", über 16 ms "+u16);
  foreach(var x in top)Log("SPITZE | "+x.ms.ToString("F1",de)+" ms | "+x.text);
  var liste=new List<KeyValuePair<string,double[]>>(teile);liste.Sort((a,b)=>b.Value[1].CompareTo(a.Value[1]));foreach(var x in liste)if(x.Value[1]>.5)Log("SPITZE | Teil "+x.Key+" | höchstens "+x.Value[1].ToString("F1",de)+" ms, Mittel "+(x.Value[0]/schritte).ToString("F3",de)+" ms, über 4 ms "+x.Value[2]+", über 8 ms "+x.Value[3]);
  var w=f.Wirtschaft.buch;f.KetteSichern();Log("SPITZE | Stand nach "+tage+" Tagen | "+KpBuch(w)+(w.Bilanz()??"Buch stimmt"));Log("SPITZE | Prüfsumme Buch "+SpSumme(KpBuch(w)+KpGeld(w))+", Kette "+SpSumme(f.s.kette??""));
  if(zweimal){zweimal=false;Log("SPITZE | Zweiter Durchlauf im selben Programm: Was jetzt fehlt, war nur der erste Aufruf.");goto nochmal;}
  Log("SPITZE | Ende");Application.Quit(0);
 }
}
}
