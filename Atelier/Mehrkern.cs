using System;
using System.Threading.Tasks;
namespace Aschflut {
// Verteilt voneinander unabhängige Rechenschritte einer Figur auf mehrere Kerne; der Hauptfaden rechnet mit und wartet das Ende ab.
// Die Schritte dürfen keine Unity-Objekte anfassen (Transform, Mesh, Material), nur Felder und Zahlen.
static class Mehrkern {
 public static readonly bool Moeglich=Environment.ProcessorCount>=4&&!Ablauf.Flag("--seriell");
 public static bool aus; // nur für Messproben: wie früher alles nacheinander
 public static void Jeder(int n,Action<int> tun){
  if(!Moeglich||aus||n<2){for(int i=0;i<n;i++)tun(i);return;}
  try{Parallel.For(0,n,tun);}catch(AggregateException e){System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException??e).Throw();}
 }
}
}
