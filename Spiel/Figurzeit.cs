using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
namespace Aschflut {
// Stoppuhren für alles, was Figuren je Bild kosten. Im Spiel aus: dann bleibt nur ein Vergleich je Messpunkt.
//   long z=Figurzeit.Los(); ... z=Figurzeit.Bis("Klima",z); ...
public static class Figurzeit {
 public static bool An;
 public sealed class Posten {public long ticks,bodenTicks;public int rufe,boden;}
 public static readonly Dictionary<string,Posten> Alle=new Dictionary<string,Posten>(StringComparer.Ordinal);
 // Bodenabfragen (Gebiet.Hoehe) zählen bei jedem Posten mit, in dessen Zeit sie fallen.
 static int fragen;static long frageTicks;static readonly Dictionary<long,(int,long)> marke=new Dictionary<long,(int,long)>();
 public static void Bodenfrage(long ab){fragen++;frageTicks+=Stopwatch.GetTimestamp()-ab;}
 static long Marke(){long t=Stopwatch.GetTimestamp();marke[t]=(fragen,frageTicks);return t;}
 public static long Los()=>An?Marke():0;
 public static long Bis(string was,long ab){
  if(!An)return 0;long t=Stopwatch.GetTimestamp();if(!Alle.TryGetValue(was,out var p))Alle[was]=p=new Posten();p.ticks+=t-ab;p.rufe++;if(marke.TryGetValue(ab,out var m)){p.boden+=fragen-m.Item1;p.bodenTicks+=frageTicks-m.Item2;}return Marke();
 }
 // Eine Figur nach Lage zur Kamera: im Bild, hinter der Kamera oder neben dem Bild, und über 20 m.
 public static void Figur(Transform ort,long ab){
  if(!An)return;var c=Leben.Kamera;string lage="ohne Kamera";
  if(c){var d=ort.position+Vector3.up-c.transform.position;float weit=d.magnitude;var v=c.WorldToViewportPoint(ort.position+Vector3.up);bool drin=v.z>0&&v.x>-.1f&&v.x<1.1f&&v.y>-.3f&&v.y<1.3f;lage=(drin?"im Bild":"nicht im Bild")+(weit<=20?" bis 20 m":" ueber 20 m");}
  Bis("Figur "+lage,ab);
 }
 public static void Leeren(){Alle.Clear();marke.Clear();}
}
}
