using System;
using System.Collections.Generic;
namespace Aschflut {
// Was vom Weltserver kam und noch auf das Spiel wartet (O166). Das Netz legt hinein, der Hauptstrang nimmt heraus.
// Steht das Spiel, zum Beispiel beim Laden, verfallen nur alte Bewegungen: Was danach kommt, überholt sie.
// Alles andere (wer kommt, wer geht, ganze Bilder, Meldungen) bleibt vollständig und in seiner Reihenfolge.
sealed class Netzeingang {
 // Der Server verteilt viele Figuren auf bis zu fünf Bewegungen in Folge (dienst.py, welle). Deshalb bleibt mehr als nur die letzte.
 internal const int MaxBewegung=16;
 internal static int MaxZeichen=8388608,MaxNachrichten=20000; // zusammen höchstens rund 20 MB; veränderlich nur für Proben
 const string Bewegung="{\"typ\":\"takt\"";
 readonly object schloss=new object();
 readonly LinkedList<string> reihe=new LinkedList<string>();
 readonly Queue<LinkedListNode<string>> bewegungen=new Queue<LinkedListNode<string>>();
 long zeichen;
 internal bool Leer{get{lock(schloss)return reihe.Count==0;}}
 internal int Anzahl{get{lock(schloss)return reihe.Count;}}
 // Falsch: Die Grenze ist erreicht und alles verworfen. Der Aufrufer muss neu verbinden.
 internal bool Dazu(string s){
  lock(schloss){
   bool lauf=s.StartsWith(Bewegung,StringComparison.Ordinal);
   if(lauf&&bewegungen.Count>=MaxBewegung){var alt=bewegungen.Dequeue();zeichen-=alt.Value.Length;reihe.Remove(alt);}
   if(zeichen+s.Length>MaxZeichen||reihe.Count>=MaxNachrichten){reihe.Clear();bewegungen.Clear();zeichen=0;return false;}
   var neu=reihe.AddLast(s);zeichen+=s.Length;if(lauf)bewegungen.Enqueue(neu);return true;
  }
 }
 internal bool Nimm(out string s){
  lock(schloss){
   var erste=reihe.First;s=erste?.Value;if(erste==null)return false;
   if(bewegungen.Count>0&&bewegungen.Peek()==erste)bewegungen.Dequeue();
   reihe.RemoveFirst();zeichen-=s.Length;return true;
  }
 }
}
}
