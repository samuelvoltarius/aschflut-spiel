using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
namespace Aschflut {
// O82: Unity räumt beim Beenden die Barrierefreiheit ab (CleanupModule_Accessibility, UiaDisconnectAllProviders)
// und wartet dort ohne Zeitgrenze auf fremde Programme, die das Fenster gerade abfragen (Vorlesehilfen, Fensterhelfer).
// Dann bliebe das Spiel unsichtbar stehen und hielte rund 2 GB. Unser Speichern und Aufräumen ist vorher fertig,
// darum bekommt der Rest eine Frist. Läuft sie ab, beendet sich der Prozess selbst.
static class Schlussfrist {
 [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr p,uint code);
 public const int Hinweis=82; // Rückgabe nur im Prüfmodus: Der eigentliche Code des Laufs ist hier nicht bekannt.
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string name);
 [DllImport("kernel32.dll",CharSet=CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr modul,string name);
 [DllImport("kernel32.dll")] static extern bool CreateTimerQueueTimer(out IntPtr uhr,IntPtr reihe,IntPtr ruf,IntPtr wert,uint ms,uint takt,uint art);
 static bool ende;static int gestellt;
 // Aus Ablauf.Awake: RuntimeInitializeOnLoadMethod trägt Unity nur beim vollen Bau ein, beim DLL-Tausch bliebe die Frist wirkungslos.
 public static void Anmelden(){ende=false;gestellt=0;Application.quitting-=Merken;Application.quitting+=Merken;}
 static void Merken()=>ende=true;
 // Als letzte Handlung in Ablauf.OnDestroy. Ein bloßer Szenenwechsel stellt keine Frist.
 public static void Stellen(){
   if(!ende||Application.isEditor||Ablauf.Flag("--ohne-schlussfrist")||Interlocked.Exchange(ref gestellt,1)!=0)return;
   // Im Prüfmodus länger: Auf einem vollen Rechner braucht schon das normale Abräumen über 8 s, und 82 soll wirklich „hing“ heißen.
   bool test=Ablauf.Test;if(!int.TryParse(Ablauf.Arg("--schlussfrist"),out int sekunden)||sekunden<1)sekunden=test?40:10;if(!test)PlayerPrefs.Save();
   var ich=GetCurrentProcess();
   // Rückfall ohne C#: Ein Zeitgeber von Windows ruft 5 s später unmittelbar TerminateProcess auf, auch wenn Mono schon abgebaut ist.
   // Der Endcode ist dann zufällig. Anlass: k4/einstiegprobe blieb am 23.12.2026 trotz der Frist über 60 s stehen.
   var ruf=GetProcAddress(GetModuleHandleW("kernel32.dll"),"TerminateProcess");
   if(ruf!=IntPtr.Zero)CreateTimerQueueTimer(out _,IntPtr.Zero,ruf,ich,(uint)(sekunden+5)*1000,0,8);
   new Thread(()=>{Thread.Sleep(sekunden*1000);TerminateProcess(ich,test?(uint)Hinweis:0u);}){IsBackground=true,Name="Schlussfrist"}.Start();
 }
}
}
