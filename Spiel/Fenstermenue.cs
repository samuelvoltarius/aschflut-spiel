using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
namespace Aschflut {
// O185: Alt links ist „langsam gehen“, die Leertaste „springen“. Im Fenstermodus macht Windows aus Alt + Leertaste das
// Fenstermenü und aus Alt allein den Menümodus; beides hielte das Spiel an. Beide kommen als WM_SYSCOMMAND mit SC_KEYMENU an
// und werden hier verschluckt. Alt+F4, Alt+Tab, das Schließkreuz und der Rechtsklick auf die Titelleiste bleiben unberührt.
static class Fenstermenue {
 delegate IntPtr Fensterruf(IntPtr h,uint m,IntPtr w,IntPtr l);
 delegate bool Fensterliste(IntPtr h,IntPtr l);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] static extern IntPtr Setze(IntPtr h,int i,IntPtr wert);
 [DllImport("user32.dll",EntryPoint="CallWindowProcW")] static extern IntPtr Weiter(IntPtr alt,IntPtr h,uint m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint faden,Fensterliste ruf,IntPtr l);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassNameW(IntPtr h,StringBuilder s,int n);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 const int Ruf=-4;const uint SysCommand=0x112;const long Tastenmenue=0xF100;
 static readonly Fensterruf eigener=Eigener; // muss am Leben bleiben, solange das Fenster ihn kennt
 static IntPtr fenster,vorher;
 public static int Abgefangen{get;private set;}
 // Aus Ablauf.Awake, im Faden des Fensters. Nur mit --fenstermenue-sperren: Im Test (OV204) ging das Menü auch ohne Sperre nie auf, und der Eingriff ins Fenster ist ohne belegten Nutzen ein Risiko.
 public static void Sperren(){
  if(Application.isEditor||Application.platform!=RuntimePlatform.WindowsPlayer||fenster!=IntPtr.Zero||!Ablauf.Flag("--fenstermenue-sperren"))return;
  try{
   IntPtr gefunden=IntPtr.Zero;
   EnumThreadWindows(GetCurrentThreadId(),(h,_)=>{var s=new StringBuilder(64);GetClassNameW(h,s,64);if(s.ToString()!="UnityWndClass")return true;gefunden=h;return false;},IntPtr.Zero);
   if(gefunden==IntPtr.Zero){Ablauf.Log("Fenstermenü · Spielfenster nicht gefunden");return;}
   vorher=Setze(gefunden,Ruf,Marshal.GetFunctionPointerForDelegate(eigener));
   if(vorher==IntPtr.Zero){Ablauf.Log("Fenstermenü · nicht gesperrt");return;}
   fenster=gefunden;Application.quitting-=Loesen;Application.quitting+=Loesen;
  }catch(Exception e){Ablauf.Log("Fenstermenü · "+e.Message);}
 }
 static IntPtr Eigener(IntPtr h,uint m,IntPtr w,IntPtr l){
  if(m==SysCommand&&(w.ToInt64()&0xFFF0)==Tastenmenue){Abgefangen++;return IntPtr.Zero;}
  return Weiter(vorher,h,m,w,l);
 }
 // Vor dem Abbau von Mono zurückstellen. vorher bleibt stehen, falls noch ein Ruf unterwegs ist.
 static void Loesen(){if(fenster==IntPtr.Zero)return;Setze(fenster,Ruf,vorher);fenster=IntPtr.Zero;}
}
}
