using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Überfälle und Begleitschutz auf Handelsrouten (C18). Eigener Adapter mit primitiven Eingängen:
// kompiliert ohne Handelsroute aus C15 und hält keine Marktwirtschaft. Aufrufer übernehmen Start, Ziel,
// Art, Menge und Fortschritt aus ihrer Route, setzen bei angehaltener Route Angehalten und f.geaendert.
public static class Geleit {
 public enum Gefahr {Keine,Bande,Monster}
 public enum Stand {Reise,Warnung,Ueberfall,Geschuetzt,Ausfall,Ankunft}
 public const float Schutzgrenze=1f;
 // Routen des Glockenbruchs: 0–15–1 und 1–9–2, je in beide Richtungen.
 static readonly int[] Kette={0,15,1,9,2};
 public struct Ergebnis {
   public Stand stand;
   public bool gueltig,haelt,gestartet;
   public int verlust,rest;
   public string text;
 }
 public static bool Route(int start,int ziel){
   for(int i=0;i+1<Kette.Length;i++){
     if(Kette[i]==start&&Kette[i+1]==ziel||Kette[i]==ziel&&Kette[i+1]==start)return true;
   }
   return false;
 }
 // Keine zweite Fahrt, solange die Route angehalten ist.
 public static bool Startfrei(int start,int ziel,int art,int menge,bool angehalten)
   =>!angehalten&&Route(start,ziel)&&art>=0&&art<=5&&menge>0;
 // Anteil der Fracht, den eine Gefahr ohne Schutz nimmt.
 public static float Anteil(Gefahr g)=>g==Gefahr.Bande?.5f:g==Gefahr.Monster?.75f:0;
 // schutz: Kampfkraft der Begleitung (0 = keine). Ab Schutzgrenze bleibt die Fracht ganz, darunter anteilig.
 public static Ergebnis Auswerten(int start,int ziel,int art,int menge,float fortschritt,Gefahr gefahr,bool begleitet,float schutz,bool angehalten){
   var e=new Ergebnis{stand=Stand.Reise,rest=Max(0,menge),text=""};
   if(!Route(start,ziel)||art<0||art>5||menge<=0){e.text="Keine gültige Handelsroute";return e;}
   e.gueltig=true;
   float t=float.IsNaN(fortschritt)?0:Clamp01(fortschritt);
   string was=gefahr==Gefahr.Monster?"Monster":"Banditen";
   if(gefahr==Gefahr.Keine){
     if(t>=1){e.stand=Stand.Ankunft;e.text="Händler angekommen";}
     return e;
   }
   if(t>=1&&!angehalten){e.stand=Stand.Ankunft;e.text="Händler angekommen";return e;}
   if(t<=0){e.text="Reise beginnt";return e;}
   if(!angehalten){
     e.stand=Stand.Warnung;e.text=was+" lauern an der Route";
     return e;
   }
   // Angehalten: der Überfall läuft. Geleit mit genug Schutz hält ihn ab, sonst nimmt er Fracht.
   e.haelt=true;
   float wirkung=begleitet?Clamp01(schutz/Schutzgrenze):0;
   int nimm=CeilToInt(menge*Anteil(gefahr)*(1-wirkung));
   e.verlust=Clamp(nimm,0,menge);e.rest=menge-e.verlust;
   if(e.verlust==0){e.stand=Stand.Geschuetzt;e.text="Geleit schlägt "+was+" zurück";}
   else{e.stand=Stand.Ueberfall;e.text=was+" rauben "+e.verlust+" von "+menge;}
   if(e.rest==0)e.stand=Stand.Ausfall;
   return e;
 }
 // Nach Rückkehr oder erneutem Laden: ein bereits verbuchter Verlust wird nicht doppelt abgezogen.
 public static int Verbuchen(int menge,int verlust,bool schonVerbucht)
   =>schonVerbucht?Max(0,menge):Max(0,menge-Clamp(verlust,0,Max(0,menge)));
}
}
