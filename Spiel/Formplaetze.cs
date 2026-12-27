using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Verteilt die knappen Plätze für geformte Figuren (Formfeld kennt höchstens 16) an die nächsten Dorfleute.
// Kennt weder Formfeld noch Figuren: je Bild Beginn, Melde für jede sichtbare Person, Schluss. Vorrang haben immer
// die eigene Figur und Netzspieler; ihre Plätze zählt der Aufrufer als fremd.
public sealed class Formplaetze {
 public const int Alle=16,Reserve=2;                 // Reserve bleibt frei, damit ein ankommender Netzspieler sofort einen Platz findet
 public const float Nah=26,Fern=30,Vorsprung=2.5f;   // Meter: Platz nehmen, Platz aufgeben, so viel näher muss jemand sein, um zu verdrängen
 public const float Mindest=1.5f;                    // Sekunden, bevor ein Platz wieder verdrängt werden darf
 sealed class Eintrag {public string id;public float weit,seit;public bool da,hat;public Action an,aus;}
 readonly Dictionary<string,Eintrag> leute=new Dictionary<string,Eintrag>(StringComparer.Ordinal);
 readonly List<Eintrag> liste=new List<Eintrag>();
 public int Belegt{get;private set;}
 public int Wechsel{get;private set;}
 public bool Hat(string id)=>leute.TryGetValue(id,out var e)&&e.hat;
 public void Beginn(){foreach(var e in liste)e.da=false;}
 // an legt die Gestalt an, aus gibt sie frei. Wer nicht gemeldet wird, gibt seinen Platz in diesem Bild zurück.
 public void Melde(string id,float weit,Action an,Action aus){
  if(!leute.TryGetValue(id,out var e)){leute.Add(id,e=new Eintrag{id=id});liste.Add(e);}
  e.weit=float.IsNaN(weit)?float.PositiveInfinity:weit;e.da=true;if(!e.hat)e.an=an;e.aus=aus;
 }
 public void Schluss(float zeit,int fremd){
  int grenze=Mathf.Clamp(Alle-Reserve-fremd,0,Alle);
  foreach(var e in liste)if(e.hat&&(!e.da||e.weit>Fern))Gib(e);
  // Kommen Spieler dazu, weichen die fernsten Dorfleute sofort.
  while(Belegt>grenze)Gib(Fernster(zeit,true));
  // Höchstens eine neue Gestalt je Bild, sonst ruckt es beim Betreten des Dorfs.
  Eintrag neu=null;foreach(var e in liste)if(e.da&&!e.hat&&e.weit<=Nah&&(neu==null||e.weit<neu.weit||e.weit==neu.weit&&string.CompareOrdinal(e.id,neu.id)<0))neu=e;
  if(neu==null||grenze==0)return;
  if(Belegt>=grenze){var alt=Fernster(zeit,false);if(alt==null||alt.weit-neu.weit<Vorsprung)return;Gib(alt);}
  neu.hat=true;neu.seit=zeit;Belegt++;Wechsel++;neu.an?.Invoke();
 }
 Eintrag Fernster(float zeit,bool jeder){Eintrag x=null;foreach(var e in liste)if(e.hat&&(jeder||zeit-e.seit>=Mindest||zeit<e.seit)&&(x==null||e.weit>x.weit))x=e;return x;}
 void Gib(Eintrag e){e.hat=false;Belegt--;Wechsel++;e.aus?.Invoke();}
 public void Weg(string id){if(!leute.TryGetValue(id,out var e))return;if(e.hat)Gib(e);leute.Remove(id);liste.Remove(e);}
 public void Leeren(){foreach(var e in liste)if(e.hat)Gib(e);leute.Clear();liste.Clear();}
}
}
