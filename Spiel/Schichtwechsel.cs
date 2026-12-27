using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O181 · Um 6 und um 21 Uhr gehen alle Ausbilder und Dienste durch dieselbe Haustür. Damit niemand in einem anderen steckt,
// kommen sie im Abstand an der Tür an und gehen auf der rechten Seite des Weges. Alles folgt weiter allein aus der Spielzeit.
public partial class Fahrt {
 const float SchichtAbstand=1.1f,SchichtSeite=.36f;
 // Hier hält der Händler am Markt mit seinem Karren; dort stellt sich niemand auf.
 static readonly Vector2 MarktWagenplatz=new Vector2(1.9f,52.8f);
 bool AmWagenplatz(Vector2 q)=>g.Bruch&&(q-MarktWagenplatz).sqrMagnitude<2.6f*2.6f;
 [NonSerialized] readonly Dictionary<int,float> dienstVersatz=new Dictionary<int,float>();
 float DienstVersatz(int nr){
  if(dienstVersatz.TryGetValue(nr,out float v))return v;
  var l=new List<(int nr,float dauer)>();void Dazu(int n,Vector2 platz){var w=DienstWeg(n,platz);if(w.Count>1)l.Add((n,Weglaenge(w)/Dorfdienste.Gang));}
  for(int i=0;i<lehrerOrt.Length;i++)if(AusbilderDa(i))Dazu(i,AusbilderOrt(i,out _));if(DorfdienstDa)for(int i=0;i<Dorfdienste.Alle.Length;i++)Dazu(Dorfdienste.Ab+i,DienstPlatz(i));
  // Der kürzeste Weg zuerst; jeder erreicht die Tür eine Schrittfolge nach dem vorigen.
  l.Sort((a,b)=>a.dauer!=b.dauer?a.dauer.CompareTo(b.dauer):a.nr.CompareTo(b.nr));float an=0;
  foreach(var x in l){an=Max(x.dauer,an+SchichtAbstand);dienstVersatz[x.nr]=an-x.dauer;}
  return dienstVersatz.TryGetValue(nr,out v)?v:dienstVersatz[nr]=0;
 }
 // Für Proben: Die Leute selbst gehören nicht zu dem, was gemessen wird.
 internal List<GameObject> LeuteWeg(){var l=new List<GameObject>();foreach(var e in netzBilder.Values)if(e.root&&e.root.gameObject.activeSelf){l.Add(e.root.gameObject);e.root.gameObject.SetActive(false);}return l;}
 // Arbeitsstände der Dorfleute, aus FestSetzen. Dort stellt sich kein Ausbilder hin.
 readonly List<Vector2> arbeitsOrte=new List<Vector2>();
 bool AmArbeitsplatz(Vector2 q){foreach(var o in arbeitsOrte)if((o-q).sqrMagnitude<1.1f)return true;return false;}
 // Um die festen Plätze der Ausbilder und Dienste gehen die Dorfleute herum, Tag und Nacht.
 bool AmAusbilder(Vector2 q){
  if(EngeOhne.Contains("ausbilder"))return false;
  if(lehrerGebiet==g)for(int i=0;i<lehrerOrt.Length;i++)if((lehrerOrt[i]-q).sqrMagnitude<.3f&&AusbilderDa(i))return true;
  if(dienstGebiet==g&&DorfdienstDa)foreach(var o in dienstPlatz)if((o-q).sqrMagnitude<.3f)return true;
  return false;
 }
 // Rechts in Gehrichtung und mit Abstand an allen vorbei, die auf ihrem Platz stehen; am Anfang und Ende des Weges sanft zurück auf die Mitte.
 Vector2 Wegseite(Vector2 q,Vector2 richtung,int nr,float rand){
  float teil=Clamp01(rand/.7f);var quer=new Vector2(-richtung.y,richtung.x);var s=q+quer*(SchichtSeite*teil);
  void Aus(Vector2 o,float weit=.8f){var d=s-o;float l=d.magnitude,soll=weit*teil;if(l<soll)s=o+(l>.02f?d/l:quer)*soll;}
  for(int i=0;i<lehrerOrt.Length;i++)if(i!=nr&&AusbilderDa(i))Aus(lehrerOrt[i]);
  for(int i=0;i<dienstPlatz.Length;i++)if(Dorfdienste.Ab+i!=nr)Aus(dienstPlatz[i]);
  foreach(var id in dorfIds){var o=PersonSicht?.Invoke(id)??DorfOrt(id);if(o.HasValue&&(o.Value-s).sqrMagnitude<.64f)Aus(o.Value);}
  Aus(MarktWagenplatz,1.5f);
  return g.Frei(s,.3f,true,true)&&!FestGezeichnet(s)?s:q;
 }
}
}
