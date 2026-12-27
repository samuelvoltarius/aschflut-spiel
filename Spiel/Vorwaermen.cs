using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading;
namespace Aschflut {
// O57: Mono übersetzt jede Methode erst beim ersten Aufruf. Bei den langen Taktmethoden stand dafür ein Bild 5 bis 17 ms.
// Ein Nebenstrang übersetzt sie gleich nach dem Start im Voraus, samt den Methoden, die sie aufrufen. Er ruft nichts auf und ändert keinen Zustand.
public static class Vorwaermen {
 static int begonnen;public static int Methoden,Fehler;public static volatile bool Fertig;public static double Dauer;
 static readonly OpCode[] kurz=new OpCode[256],lang=new OpCode[256];static readonly HashSet<IntPtr> gesehen=new HashSet<IntPtr>();static readonly Queue<MethodBase> warten=new Queue<MethodBase>();
 // Reine Tabellen ohne Zufall und ohne Unity-Aufrufe. Ihr Aufbau läuft vorher im Hauptstrang.
 static readonly Type[] tabellen={typeof(KettenRegel),typeof(LehrRegel),typeof(Warenbuch),typeof(Siedlungen),typeof(StauVorort),typeof(Strassenbau),typeof(Wasserreise),typeof(Dorfzweck),typeof(Weltzeit),typeof(Gebietswechsel),typeof(Wetterlauf),typeof(Weidewirtschaft),typeof(Ortsbild)};
 public static void Starten(){
  if(Interlocked.Exchange(ref begonnen,1)!=0)return;
  foreach(var t in tabellen)RuntimeHelpers.RunClassConstructor(t.TypeHandle);
  new Thread(Lauf){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="Vorwaermen"}.Start();
 }
 static void Lauf(){
  var uhr=System.Diagnostics.Stopwatch.StartNew();
  try{
   foreach(var f in typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static))if(f.GetValue(null) is OpCode o){int v=(ushort)o.Value;if(v<256)kurz[v]=o;else if(v>>8==0xFE)lang[v&255]=o;}
   foreach(var t in new[]{typeof(Fahrt),typeof(Ortswirtschaft),typeof(Wege),typeof(Gebiet)})Typ(t,true);
   while(warten.Count>0)Uebersetzen(warten.Dequeue());
  }catch(Exception){Fehler++;}
  Dauer=uhr.Elapsed.TotalMilliseconds;Fertig=true;
 }
 // Das Übersetzen kann den statischen Aufbau eines Typs auslösen. Die vier oben sind beim Start schon aufgebaut;
 // von allen anderen eigenen Typen kommen nur solche ohne eigenen Aufbau und die Tabellen dran, sonst liefe er im falschen Strang.
 public static readonly HashSet<Type> Ausgelassen=new HashSet<Type>();
 static bool Darf(Type t){if(t==null||t.TypeInitializer==null||t.Name=="<>c"||t.Assembly==typeof(List<>).Assembly||Array.IndexOf(tabellen,t)>=0)return true;Ausgelassen.Add(t);return false;}
 static void Typ(Type t,bool aufgebaut){
  if(t.ContainsGenericParameters)return;
  if(aufgebaut||Darf(t))foreach(var m in t.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly))Merken(m);
  foreach(var x in t.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic))Typ(x,false);
 }
 static void Merken(MethodBase m){
  if(m.IsAbstract||m.ContainsGenericParameters||m.DeclaringType!=null&&m.DeclaringType.ContainsGenericParameters||(m.Attributes&MethodAttributes.PinvokeImpl)!=0||(m.GetMethodImplementationFlags()&(MethodImplAttributes.InternalCall|MethodImplAttributes.Runtime))!=0)return;
  if(gesehen.Add(m.MethodHandle.Value))warten.Enqueue(m);
 }
 static void Uebersetzen(MethodBase m){
  try{
   m.MethodHandle.GetFunctionPointer();Methoden++; // RuntimeHelpers.PrepareMethod wäre der übliche Weg, bewirkt in Unitys Mono aber nichts.
  }catch(Exception){Fehler++;return;}
  Aufrufe(m);
 }
 // Weiter geht es nur zu eigenen Methoden und zu generischen Fassungen (Listen, Tabellen, Sortieren); fertige Systemmethoden kosten kaum etwas.
 static void Aufrufe(MethodBase m){
  byte[] il=null;try{il=m.GetMethodBody()?.GetILAsByteArray();}catch(Exception){}if(il==null)return;
  var tt=m.DeclaringType!=null&&m.DeclaringType.IsGenericType?m.DeclaringType.GetGenericArguments():null;var mt=m.IsGenericMethod?m.GetGenericArguments():null;
  for(int i=0;i<il.Length;){
   OpCode o=il[i]==0xFE&&i+1<il.Length?lang[il[++i]]:kurz[il[i]];i++;
   switch(o.OperandType){
    case OperandType.InlineNone:break;
    case OperandType.ShortInlineBrTarget:case OperandType.ShortInlineI:case OperandType.ShortInlineVar:i++;break;
    case OperandType.InlineVar:i+=2;break;
    case OperandType.InlineI8:case OperandType.InlineR:i+=8;break;
    case OperandType.InlineSwitch:i+=4+4*BitConverter.ToInt32(il,i);break;
    case OperandType.InlineMethod:
     try{var z=m.Module.ResolveMethod(BitConverter.ToInt32(il,i),tt,mt);var d=z.DeclaringType;
      if((z.IsGenericMethod||d!=null&&d.IsGenericType||d!=null&&d.Assembly==typeof(Vorwaermen).Assembly)&&!typeof(Delegate).IsAssignableFrom(d)&&(gesehen.Contains(z.MethodHandle.Value)||Darf(d)))Merken(z);}catch(Exception){}
     i+=4;break;
    default:i+=4;break;
   }
  }
 }
}
}
