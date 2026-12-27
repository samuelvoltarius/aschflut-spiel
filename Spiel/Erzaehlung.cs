using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace Aschflut {
// Erzählerin des Vorspanns: jeder Untertitel ohne Sprecher hat eine Aufnahme unter Resources/Audio.
// Der Dateiname entsteht aus dem Satz. Wird ein Text geändert, passt die alte Aufnahme nicht mehr und bleibt stumm;
// die Vorspannprobe nennt den Satz, Werkzeug/erzaehler.py nimmt nur die fehlenden neu auf.
public static class Erzaehlung {
 public static string Klang(string text){uint h=2166136261;foreach(byte b in Encoding.UTF8.GetBytes(text))h=unchecked((h^b)*16777619);return "erz-"+h.ToString("x8");}
 public static AudioClip Aufnahme(Untertitel t)=>string.IsNullOrEmpty(t.sprecher)?Resources.Load<AudioClip>("Audio/"+Klang(t.text)):null;
 // Fehlende Aufnahmen und solche, die in den nächsten Satz oder über das Ende der Einstellung reichen.
 public static void Pruefen(Szene s,HashSet<string> mangel){
  foreach(var e in s.bilder)for(int i=0;i<e.texte.Count;i++){var t=e.texte[i];if(!string.IsNullOrEmpty(t.sprecher))continue;var c=Aufnahme(t);
   float platz=(i+1<e.texte.Count?e.texte[i+1].von:e.dauer)-t.von;
   if(!c)mangel.Add("fehlt: "+t.text);else if(c.length>platz)mangel.Add($"zu lang, {c.length:F1} von {platz:F1} s: {t.text}");else if(c.length>t.dauer+.05f)mangel.Add($"Untertitel endet vor der Stimme, {t.dauer:F1} von {c.length:F1} s: {t.text}");}
 }
}
public partial class Ablauf {
 void ErzaehlerTakt(Einstellung e,float vor,float bis){
  foreach(var t in e.texte)if(t.von>=vor&&t.von<bis&&Erzaehlung.Aufnahme(t))ton.Spreche(Erzaehlung.Klang(t.text),t.text);
 }
}
}
