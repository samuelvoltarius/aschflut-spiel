using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
using Waffe=Tonwerk.Waffe;using Stoff=Tonwerk.Stoff;
// O71: Treffertöne nach Waffe und getroffenem Stoff. Vorher klang jeder Treffer gleich ("impact" aus der Bank).
public static class Treffertoene {
 const Stoff F=Stoff.Fell,P=Stoff.Panzer,S=Stoff.Schlick,T=Stoff.Stein,G=Stoff.Glut,H=Stoff.Geist;
 // Reihenfolge der Arten wie in Spiel/Oberarten.cs: 0 bis 8 gewöhnliche, 9 bis 11 Bosse
 static readonly Stoff[,] stoff={
  {G,G,T, T,S,T, H,H,P, G,S,H},   // Gezeitenkloster
  {P,S,T, S,S,P, T,T,P, P,S,T},   // Meer
  {G,G,P, F,F,F, F,F,T, P,F,F},   // Glockenbruch
  {P,H,P, S,S,P, T,S,P, P,S,P}};  // Versunkene Mühle
 public static Stoff Von(int gebiet,int k)=>gebiet>=0&&gebiet<4&&k>=0&&k<12?stoff[gebiet,k]:F;
 // Die Klasse entscheidet, wenn sie eine eigene Waffe führt; sonst die Grundform der Waffe.
 public static Waffe Fuer(string rolle,int stil){
  int k=Ausruestungsprofile.Klasse(rolle);
  return k==3?Waffe.Hammer:k==5?Waffe.Wasser:stil==0?Waffe.Zauber:stil==1?Waffe.Pfeil:stil==2?Waffe.Klinge:Waffe.Faust;
 }
}
public sealed partial class Klang {
 double trefferBild;int trefferZahl,trefferNr;public int Treffertoene{get;private set;}
 // Ein Rundschlag trifft viele zugleich: höchstens drei Töne auf einmal, jeder weitere leiser.
 public bool Treffer(Waffe w,Stoff s,float laut,float pitch,float panorama){
  if(stumm||geraeusch<=0)return true;double jetzt=AudioSettings.dspTime;if(jetzt-trefferBild>.045){trefferBild=jetzt;trefferZahl=0;}
  if(trefferZahl>=3)return true;var c=Tonlager.Treffer(w,s,trefferNr++%Tonwerk.Fassungen);if(!c)return false;
  var e=Kanal(c,laut*Pow(.72f,trefferZahl++),Clamp(pitch,.6f,1.6f),panorama);e.timeSamples=0;e.PlayScheduled(jetzt+.012);Treffertoene++;return true;
 }
}
public partial class Ablauf {
 Vector2? kritischOrt;
 // false: Der Ton ist noch nicht gerechnet, dann spielt der alte.
 bool Trefferton(Fahrt.Impuls a,float seite,float weit){
  var m=fahrt.k.Wacht(a.id);if(m==null)return false;bool voll=kritischOrt.HasValue&&(kritischOrt.Value-a.p).sqrMagnitude<.01f;kritischOrt=null;
  // Große Körper klingen tiefer, volle Treffer tiefer und kräftiger.
  float pitch=Clamp(1.16f-.09f*m.hoch,.74f,1.12f)*(voll?.86f:1)*(1+.045f*Sin(65.81f*fahrt.k.Bild+a.id));
  return ton.Treffer(global::Aschflut.Treffertoene.Fuer(fahrt.s.ausruestungsRolle,fahrt.s.stil),global::Aschflut.Treffertoene.Von(fahrt.g.id,m.k),(voll?.52f:.36f)/(1+.08f*weit),pitch,seite);
 }
}
}
