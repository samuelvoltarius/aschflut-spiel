using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace Aschflut {
// Rechenzeit des eigenen Threads in ms. Anders als eine Stoppuhr zählt sie nicht mit, wenn Windows
// den Thread anhält, weil nebenher andere Spiele laufen. Nur für Messungen, nie für den Spielablauf.
public static class Rechenzeit {
 [DllImport("kernel32.dll")]static extern bool QueryThreadCycleTime(IntPtr thread,out ulong takte);
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentThread();
 static double jeMs;
 static ulong Takte(){QueryThreadCycleTime(GetCurrentThread(),out ulong t);return t;}
 // Takte je ms: das Beste aus zwanzig kurzen Stücken, denn ein angehaltenes Stück zählt zu wenige.
 static void Eichen(){
  for(int i=0;i<20;i++){var u=Stopwatch.StartNew();ulong a=Takte();while(u.Elapsed.TotalMilliseconds<.5){}double ms=u.Elapsed.TotalMilliseconds;jeMs=Math.Max(jeMs,(Takte()-a)/ms);}
  if(jeMs<=0)jeMs=1;
 }
 public static double Ms{get{if(jeMs==0)Eichen();return Takte()/jeMs;}}
}
}
