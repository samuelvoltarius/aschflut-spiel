using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// G3: fangbare Tierarten mit ihren Startwerten. Bosse und Gegner gehören nicht hierher (Oberart je Gegner: G1).
public enum Tierart {Wolf=0,Baer=1,Hase=2,Rabe=3,Hirsch=4}
public enum Tierrolle {Keine=0,Tank=1,Schaden=2}
public sealed class Tierwerte {
 public Tierart art;public string name,artikel,kennung,futter;public Tierrolle rolle;
 // r Körperradius, geh/lauf m/s, sicht: hebt den Kopf, scheu: weicht aus, abstand: so weit muss man vom Futter weg.
 public float r,geh,lauf,sicht,scheu,abstand,beobachten,greifen,tempoSchritt;
 // schritte der Geduldsprobe, mindest: so viele bleiben immer frei, angriff: Anteil des höchsten Lebens.
 public int schritte,mindest;public float angriff;
 public bool Gross=>art==Tierart.Wolf||art==Tierart.Baer||art==Tierart.Hirsch;
}
public static class Tierarten {
 public const int Anzahl=5;
 public static readonly Tierwerte[] Alle={
  new Tierwerte{art=Tierart.Wolf,name="Wolf",artikel="der Wolf",kennung="tier.canis_lupus",futter="Fisch",rolle=Tierrolle.Schaden,r=.42f,geh=1.35f,lauf=7.4f,sicht=19,scheu=9.5f,abstand=5,beobachten=8,greifen=2.7f,schritte=4,mindest=2,angriff=.14f},
  new Tierwerte{art=Tierart.Baer,name="Braunbär",artikel="der Bär",kennung="tier.ursus_arctos",futter="Fisch oder Beerensaft",rolle=Tierrolle.Tank,r=.62f,geh=1.15f,lauf=6.2f,sicht=17,scheu=7,abstand=5.5f,beobachten=8,greifen=3f,schritte=5,mindest=1,angriff=.24f},
  new Tierwerte{art=Tierart.Hase,name="Feldhase",artikel="der Hase",kennung="tier.lepus_europaeus",futter="Blattgrün oder Getreide",r=.2f,geh=1.5f,lauf=5.6f,sicht=9,scheu=3.5f,abstand=4.8f,beobachten=5,greifen=2.4f,schritte=3,mindest=6},
  new Tierwerte{art=Tierart.Rabe,name="Kolkrabe",artikel="der Rabe",kennung="tier.corvus_corax",futter="Brot oder Fisch",r=.23f,geh=1.2f,lauf=5.6f,sicht=9,scheu=1.7f,abstand=3.6f,beobachten=5,greifen=2.4f,schritte=3,mindest=6},
  new Tierwerte{art=Tierart.Hirsch,name="Aschhirsch",artikel="der Hirsch",kennung="tier.cervus_elaphus",futter="Blattgrün oder Getreide",r=.7f,geh=1.3f,lauf=7.6f,sicht=21,scheu=9,abstand=5.5f,beobachten=7,greifen=3f,schritte=4,mindest=1}
 };
 public static Tierwerte Von(Tierart a)=>Alle[(int)a];
}
// Ein gefangenes Tier. Alles, was es ausmacht, bleibt beim Speichern erhalten; bewusstlos heißt nie gelöscht.
[Serializable]public sealed class Tierling {
 public int id,art,saat;public string name,kennung,stall="";
 public float mass=1,ton=.5f,satt=1,ruhe=1,vertrauen=.4f,leben=1,ohnmacht,seit;
 public Tierart Art=>(Tierart)art;public Tierwerte Werte=>Tierarten.Von((Tierart)art);
}
// Der Bestand der Wildnis: bis wann ein Platz leer bleibt und das wievielte Tier dort lebt.
[Serializable]public sealed class Tierlucke {public string kennung;public int art,folge;public float bis;}
[Serializable]public sealed class Tierbestand {
 public int version=1,folge=1,begleiter;public List<Tierling> tiere=new List<Tierling>();public List<Tierlucke> luecken=new List<Tierlucke>();
 public const int Hoechstens=8,MaxLuecken=128;
 public static bool Gueltig(Tierbestand b){
  if(b==null||b.version!=1||b.folge<1||b.tiere==null||b.luecken==null||b.tiere.Count>Hoechstens||b.luecken.Count>MaxLuecken)return false;
  bool Teil(float x)=>float.IsFinite(x)&&x>=0&&x<=1;var ids=new HashSet<int>();var orte=new HashSet<string>();
  foreach(var t in b.tiere){
   if(t==null||t.id<=0||t.id>=b.folge||!ids.Add(t.id)||t.art<0||t.art>=Tierarten.Anzahl||string.IsNullOrEmpty(t.name)||t.name.Length>23||string.IsNullOrEmpty(t.kennung))return false;
   if(!Teil(t.satt)||!Teil(t.ruhe)||!Teil(t.vertrauen)||!Teil(t.leben)||!Teil(t.ton)||!float.IsFinite(t.mass)||t.mass<.5f||t.mass>1.6f||!float.IsFinite(t.ohnmacht)||t.ohnmacht<0||!float.IsFinite(t.seit))return false;
   if(t.stall==null)t.stall="";
  }
  foreach(var l in b.luecken)if(l==null||string.IsNullOrEmpty(l.kennung)||!orte.Add(l.kennung)||l.art<0||l.art>=Tierarten.Anzahl||l.folge<0||!float.IsFinite(l.bis))return false;
  return b.begleiter==0||ids.Contains(b.begleiter);
 }
}
// Optionales Profilfeld. Fehlt es in alten Spielständen, ist der Bestand leer; unlesbarer Text bleibt unberührt.
public sealed partial class Chronik {public string tierbestand;}
}
