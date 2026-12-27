using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Boote einer Einstellung: der Kahn des Fischerdienstes (FischerbootDarstellung) mit jemandem an den Riemen und einer Laterne am Heck.
// Reine Darstellung mit eigenem Fischerboot; der Fischerdienst und sein Spielstand bleiben unberührt.
public struct Vorspannboot { // im Rahmen der Figur, x rechts, z nach vorn; liegt bis `ab` am Ufer und fährt dann nach `nach`
 public Vector2 von,nach;public float ab;
 public static Vorspannboot Faehrt(float x,float z,float nx,float nz,float ab)=>new Vorspannboot{von=new Vector2(x,z),nach=new Vector2(nx,nz),ab=ab};
}
public sealed class Szenenboot { public Vector2 von,nach;public float ab; } // Kartenkoordinaten
public partial class Ablauf {
 const float BootTempo=.80f,BootAnlauf=2.2f; // m/s und Sekunden bis zur vollen Fahrt
 sealed class Bootsbild:IDisposable {
  public readonly Fischerboot boot;public readonly FischerbootDarstellung bild;public Gestalt gast;public Fischerhaltung haltung;
  readonly List<UnityEngine.Object> besitz=new List<UnityEngine.Object>();public Vector3 Licht=>bild.Wurzel.transform.TransformPoint(new Vector3(0,.86f,1.86f));
  public Bootsbild(){
   boot=new Fischerboot(p=>new FischerbootGewaesser{stand=Wasserreise.Pegel,tiefe=2,wellen=1});var z=boot.Zustand;z.angelegt=z.gesichert=false;z.aktiverAkteur=1;
   bild=new FischerbootDarstellung(boot){FischerBesetzt=true};
   // Laterne am Heck: Stange, Boden, vier Stäbe und Dach; das Licht selbst zeichnen die Funken der Szene.
   var holz=new Material(Daten.Effekt("WegHolz")){name="Szenenboot · Laterne"};holz.SetVector("_Dye",new Vector4(.05f,.035f,.025f,1));besitz.Add(holz);
   void Teil(Vector3 ort,Vector3 mass){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name="Hecklaterne";o.layer=28;Daten.Entferne(o.GetComponent<Collider>());o.transform.SetParent(bild.Wurzel.transform,false);o.transform.localPosition=ort;o.transform.localScale=mass;o.GetComponent<Renderer>().sharedMaterial=holz;}
   Teil(new Vector3(0,.49f,1.96f),new Vector3(.035f,.56f,.035f));Teil(new Vector3(0,.755f,1.90f),new Vector3(.15f,.018f,.19f));Teil(new Vector3(0,.975f,1.88f),new Vector3(.17f,.025f,.17f));
   foreach(float x in new[]{-.065f,.065f})foreach(float y in new[]{-.065f,.065f})Teil(new Vector3(x,.865f,1.86f+y),new Vector3(.012f,.21f,.012f));
  }
  public void Dispose(){haltung?.Dispose();gast?.Dispose();bild.Dispose();foreach(var o in besitz)Daten.Entferne(o);}
 }
 readonly List<Bootsbild> szenenboote=new List<Bootsbild>();
 void SzenenbooteLaden(Szene s){
  int n=0;foreach(var e in s.bilder)n=Max(n,e.boote.Count);
  for(int i=0;i<n;i++){
   var b=new Bootsbild();b.gast=GastImSpiel(3);b.gast.ort.name="Im Boot "+i;b.gast.kopf.Persoenlich(Dorfpersonen.Von(i==1?SchmiedPerson.Id:Dorfpersonen.Fischerin));b.haltung=new Fischerhaltung(b.gast.kopf);
   b.gast.Zeige(false);b.bild.Wurzel.SetActive(false);szenenboote.Add(b);
  }
 }
 // Strecke seit dem Losschneiden: erst treibt das Boot, dann greifen die Riemen.
 static float Bootsweg(float t)=>t<=0?0:t<BootAnlauf?BootTempo*t*t/(2*BootAnlauf):BootTempo*(t-BootAnlauf*.5f);
 void SzenenbooteStellen(Einstellung e,float dt,bool direkt){
  for(int i=0;i<szenenboote.Count;i++){
   var b=szenenboote[i];bool an=i<e.boote.Count;b.gast.Zeige(an);if(!an){b.bild.Wurzel.SetActive(false);continue;}
   var w=e.boote[i];float t=szenenZeit-w.ab;var weg=w.nach-w.von;var ort=w.von+weg.normalized*Min(weg.magnitude,Bootsweg(t));var z=b.boot.Zustand;
   z.x=ort.x;z.z=ort.y;z.kurs=Fahrt.Winkel(weg);z.zeit=szenenUhr+i*2.3f;z.autofahrt=t>.5f;z.ruderPhase=Max(0,t-.5f)*2.3f+i*1.1f;
   b.bild.Aktualisieren();var r=b.bild.Wurzel.transform;b.haltung.Boot(b.bild);
   b.gast.ort.SetPositionAndRotation(r.position,r.rotation*Quaternion.Euler(0,180,0));b.haltung.Ausrichten();
   Gastwetter(b.gast);b.gast.Spiele("action",fahrt.k.Bild+i*1.7f,direkt?1:dt);b.haltung.Nachgang();
  }
 }
 void SzenenbooteWeg(){foreach(var b in szenenboote)b.Dispose();szenenboote.Clear();}
 // Die Laute vor dem Körper; nach allen anderen Schichten der Figur, vor Stoff und Haar.
 Hammerkampf lautengriff;
 bool Spielt(Einstellung e)=>e!=null&&e.waffe==5&&held.zeichen.klasse.Ruht(3)&&held.zeichen.klasse.Zweitstueck;
 void LauteSpielen(){
  var e=Szenenbild;if(!Spielt(e))return;lautengriff??=new Hammerkampf();
  lautengriff.Laute(held.rig,szenenZeit,1,held.formMann?.125f:0);held.rig.Anwenden();held.zeichen.klasse.Zweitstueck.SetLocalPositionAndRotation(lautengriff.Ort,lautengriff.Lage);
 }
}
}
