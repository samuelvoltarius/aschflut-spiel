using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Beschreibung einer Szene in Spielgrafik. Reine Daten und kleine Funktionen, kein Spielzustand:
// Eine Szene besteht aus Einstellungen, jede mit Kamerafahrt, Licht, Wetter, Figuren, Klang und Untertiteln.
// Abgespielt wird sie in Spiel/Szenenlauf.cs, die Oberfläche liegt in Menues/Szenenhud.cs.
public struct Kamerastand {
 // Auge und Blick in Metern im Rahmen des Ankers: x rechts, y oben, z in Blickrichtung des Ankers.
 public Vector3 auge,blick;
 public float fov,iris; // iris 0 = alles scharf
 public Kamerastand(Vector3 auge,Vector3 blick,float fov=38,float iris=0){this.auge=auge;this.blick=blick;this.fov=fov;this.iris=iris;}
 public static Kamerastand Mische(Kamerastand a,Kamerastand b,float t)=>new Kamerastand(Vector3.LerpUnclamped(a.auge,b.auge,t),Vector3.LerpUnclamped(a.blick,b.blick,t),LerpUnclamped(a.fov,b.fov,t),LerpUnclamped(a.iris,b.iris,t));
}
public struct Rahmenlage { // Bezugspunkt einer Kamera in Weltkoordinaten
 public Vector3 ort;public Quaternion drehung;
 public Rahmenlage(Vector3 ort,Quaternion drehung){this.ort=ort;this.drehung=drehung;}
 public Vector3 Welt(Vector3 p)=>ort+drehung*p;
}
public sealed class Untertitel {public float von,dauer;public string text,sprecher;}
public sealed class Szenenton {public float bei;public string art,name;public float laut=1,hoehe=1;} // art: effekt, bruch, stimme
public sealed class Statist { // Nebenfigur, nur für diese Einstellung sichtbar
 public Vector2 von,nach;public float tempo;public string pose="idle";public int tracht=-1;public float versatz;
}
public sealed class Einstellung {
 public string name="",teil=""; // teil: zusammengehörige Einstellungen, einzeln überspringbar
 public float dauer=6;
 // Bühne: Hier steht die eigene Figur, und um diesen Punkt lädt die Welt. gehtNach = Weg während der Einstellung.
 public Vector2 buehne;public Vector2? gehtNach;public float winkel,tempo=1.25f;
 public Func<Rahmenlage> anker;public Kamerastand von,bis;
 public Func<Vector3> schaerfe; // Punkt, auf dem die Schärfe liegt; ohne Angabe der Blickpunkt
 public bool gleichmaessig,zurReise; // zurReise: Die Fahrt endet genau in der Kamera der freien Reise
 public float lichtVon=.3f,lichtBis=.3f; // Tagesphase wie Buehne/Tageslicht.cs
 public float regen,wolken,schnee;
 public float belichtungVon=1,belichtungBis=1;
 public string clip;public float clipVon,clipTempo=1,clipBis=float.MaxValue; // eigener Bewegungsclip statt Stand oder Gang
 public int waffe=-1; // -1 = eigener Stil, 3 = Hände frei, 4 = eigene Waffe weggesteckt am Körper, 5 = ebenso, aber die Laute wird gespielt
 public float kopfVon,kopfBis,nickVon,nickBis;public float gesteAb=0,gesteDauer=1.4f; // Kopfdrehung und Verneigung in Grad
 public float blendeEin,blendeAus,ueberblenden=.9f; // Sekunden aus Schwarz, nach Schwarz, weiche Blende aus dem vorigen Bild
 public bool ohneFigur;
 // Schwarzes Wasser: Höhe der Fläche in Weltmetern am Anfang und Ende, NaN = keine Flut. ortslicht dämpft Laternen und Feuer.
 public float flutVon=float.NaN,flutBis=float.NaN,asche=.5f,glut=1;public float ortslichtVon=1,ortslichtBis=1;
 public bool leer; // Die Bewohner sind geflohen: feste Dorffiguren fehlen im Bild, Statisten bleiben
 public float rollVon,rollBis; // Neigung der Kamera um die Blickachse in Grad, für den Blick aus eigenen Augen
 public int musik;
 public readonly List<Untertitel> texte=new List<Untertitel>();
 public readonly List<Szenenton> toene=new List<Szenenton>();
 public readonly List<Statist> statisten=new List<Statist>();
 public readonly List<Szenenlicht> lichter=new List<Szenenlicht>();
 public readonly List<Szenenboot> boote=new List<Szenenboot>();
 public Func<float,Wache> tier; // Tier nur für diese Einstellung, Zeit in Sekunden
 public string titel,untertitelTitel;public float titelAb;
 public Einstellung Text(float von,float dauer,string text,string sprecher=""){texte.Add(new Untertitel{von=von,dauer=dauer,text=text,sprecher=sprecher});return this;}
 public Einstellung Ton(float bei,string art,string name,float laut=1,float hoehe=1){toene.Add(new Szenenton{bei=bei,art=art,name=name,laut=laut,hoehe=hoehe});return this;}
}
public sealed class Szene {
 public string id,name;
 public readonly List<Einstellung> bilder=new List<Einstellung>();
 public float Laenge{get{float s=0;foreach(var e in bilder)s+=e.dauer;return s;}}
 public string teil="";
 public Einstellung Neu(string name,float dauer){var e=new Einstellung{name=name,dauer=dauer,teil=teil};bilder.Add(e);return e;}
}
}
