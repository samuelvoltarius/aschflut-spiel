using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
namespace Aschflut {
// Vorrat der gerechneten Klänge (O71). Gerechnet wird im Nebenfaden, in Unity geschrieben wird stückweise im Hauptfaden.
// Was noch nicht fertig ist, bleibt stumm; niemand wartet darauf.
public static class Tonlager {
 static readonly Dictionary<string,AudioClip> fertig=new Dictionary<string,AudioClip>();
 static readonly ConcurrentDictionary<string,Tonwerk.Stueck> gerechnet=new ConcurrentDictionary<string,Tonwerk.Stueck>();
 static readonly List<string> will=new List<string>();
 static Task faden;static string bauName;static AudioClip bauClip;static float[] teil;static int bauPos;static bool gemeldet;
 const int Happen=32000; // Werte je Kanal und Bild, rund 1 s Klang
 public static bool Fertiggerechnet=>faden!=null&&faden.IsCompleted;
 public static int Zahl=>fertig.Count;
 static string Name(Tonwerk.Waffe w,Tonwerk.Stoff s,int nr)=>"treffer."+(int)w+"."+(int)s+"."+nr;
 public static void Beginne(){
  if(faden!=null)return;
  faden=Task.Run(()=>{
   // Die Flut zuerst, sie darf nie zu spät kommen.
   foreach(string n in new[]{"flutgrollen","flutglocke","flutwasser","wald"})gerechnet[n]=Tonwerk.Rechne(n);
   foreach(Tonwerk.Waffe w in Enum.GetValues(typeof(Tonwerk.Waffe)))foreach(Tonwerk.Stoff s in Enum.GetValues(typeof(Tonwerk.Stoff)))for(int i=0;i<Tonwerk.Fassungen;i++)gerechnet[Name(w,s,i)]=Tonwerk.Treffer(w,s,i);
   foreach(var l in new[]{Tonwerk.Einzelne,Tonwerk.Schleifen})foreach(string n in l)if(!gerechnet.ContainsKey(n))gerechnet[n]=Tonwerk.Rechne(n);
  });
 }
 // Ein Schritt je Bild: schreibt höchstens einen Happen des vordersten gewünschten Klangs.
 public static void Schritt(){
  if(faden!=null&&faden.IsFaulted&&!gemeldet){gemeldet=true;Ablauf.Log("FEHLER | Tonwerk · "+faden.Exception?.GetBaseException().Message);}
  if(bauName==null){for(int i=0;i<will.Count;i++)if(gerechnet.TryGetValue(will[i],out var neu)){bauName=will[i];will.RemoveAt(i);bauPos=0;bauClip=AudioClip.Create("Ton."+bauName,neu.d.Length/neu.kanaele,neu.kanaele,Tonwerk.Rate,false);break;}if(bauName==null)return;}
  var s=gerechnet[bauName];int rest=s.d.Length/s.kanaele-bauPos,n=Math.Min(Happen,rest);
  if(teil==null||teil.Length!=n*s.kanaele)teil=new float[n*s.kanaele];Array.Copy(s.d,bauPos*s.kanaele,teil,0,teil.Length);bauClip.SetData(teil,bauPos);bauPos+=n;
  if(n==rest){fertig[bauName]=bauClip;gerechnet.TryRemove(bauName,out _);bauName=null;bauClip=null;}
 }
 // Liefert den Klang oder merkt ihn vor. Kurze Klänge entstehen sofort in einem Zug.
 public static AudioClip Clip(string name){
  if(fertig.TryGetValue(name,out var c)&&c)return c;if(name==bauName)return null;
  if(!gerechnet.TryGetValue(name,out var s)){if(!will.Contains(name))will.Add(name);return null;}
  if(s.d.Length>Happen*3){if(!will.Contains(name))will.Add(name);return null;}
  c=AudioClip.Create("Ton."+name,s.d.Length/s.kanaele,s.kanaele,Tonwerk.Rate,false);c.SetData(s.d,0);fertig[name]=c;gerechnet.TryRemove(name,out _);will.Remove(name);return c;
 }
 public static AudioClip Treffer(Tonwerk.Waffe w,Tonwerk.Stoff s,int nr)=>Clip(Name(w,s,nr));
}
}
