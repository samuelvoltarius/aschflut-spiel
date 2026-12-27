using System;
namespace Aschflut {
// Jeder Gegner gehört genau einer Oberart an (G1). Beute, Fähigkeiten, Fangen und Anzeige fragen nur hier:
// Oberarten.Von(gebiet,k,elite), im Spiel Fahrt.OberartVon(m) und Fahrt.Fangbar(m).
// Die Zuordnung folgt Modell und Verhalten, nicht dem Namen (Belege: Doku/Wo-ist-was/kampf-schmiede.md).
// Nummern bleiben fest, neue Oberarten nur hinten anfügen.
public enum Oberart { Tier=0,Mensch=1,Flutwesen=2,Glutwesen=3,Geist=4,Konstrukt=5 }
public static class Oberarten {
 public static readonly string[] Name={"Tier","Mensch","Flutwesen","Glutwesen","Geist","Konstrukt"};
 public static readonly string[] Mehrzahl={"Tiere","Menschen","Flutwesen","Glutwesen","Geister","Konstrukte"};
 public static readonly int[] Farbe={0xb9d08a,0xe3c9a4,0x7fd6cf,0xff9d62,0xc9a6ff,0xb8c4d0};
 public const int Arten=12,Anfuehrer=3;
 public readonly struct Eintrag {
  public readonly Oberart Art;public readonly bool Fangbar;
  public Eintrag(Oberart art,bool fangbar=false){Art=art;Fangbar=fangbar;}
 }
 static Eintrag T=>new Eintrag(Oberart.Tier,true);            // Tier, fangbar
 static Eintrag W=>new Eintrag(Oberart.Tier);                 // Tier, nicht fangbar (Boss oder Dungeon)
 static Eintrag F=>new Eintrag(Oberart.Flutwesen);
 static Eintrag G=>new Eintrag(Oberart.Glutwesen);
 static Eintrag S=>new Eintrag(Oberart.Geist);
 static Eintrag K=>new Eintrag(Oberart.Konstrukt);
 // Je Gebiet: 0 bis 8 gewöhnliche Arten, 9 bis 11 Bosse.
 static readonly Eintrag[,] arten={
  // Gezeitenkloster: Glutläufer, Kesselrufer, Schlackenträger | Salzkriecher, Sirene, Korallenritter | Nachtfalter, Kantor, Sternwächter | Ofen, Salzbraut, Abt
  {G,G,G, F,F,F, S,S,K, G,F,S},
  // Meer: Münzkrabbe, Laternenfisch, Riffbrecher | Sturmrochen, Schirmqualle, Kämmerschnecke | Splitterfink, Glasauge, Kielwächter | Goldschere, Nerissa, Glaswyrm
  {T,T,T, T,T,T, T,K,K, W,F,W},
  // Glockenbruch: Funkenmolch, Glutspeier, Kammwache | Nebelgleiter, Regenfalk, Wogenreiher | Sichelbock, Glanzhorn, Gratwächter | Glutpanzer, Nebelflügel, Kronenhirsch
  {T,T,T, T,T,T, T,T,T, W,W,W},
  // Versunkene Mühle: Schlammkrabbe, Stollenlicht, Wehrbrecher | Strömling, Hornbläserin, Radwächter | Splitterfink, Tiefenauge, Schleusenwächter | Alte Schere, Wehrsängerin, Mühlwächter
  {W,W,W, W,F,F, W,K,K, W,F,F}};
 // Anführer (Elite) tragen in Kloster, Meer und Mühle ein eigenes Modell, im Glockenbruch das ihrer Art.
 static readonly Eintrag[,] anfuehrer={
  {G,F,K}, // Der blinde Läuter, Yllis, Archivar der Leere
  {T,T,K}, // Knarz, Der alte Kapitän, Die flüssige Linse
  {T,T,T}, // Schlackenfürst, Die weiße Flut, Hüter des Grats
  {F,F,K}};// Hornbläserin Quell, Radwächter Molk, Tiefenwacht
 public static int Gebiete=>arten.GetLength(0);
 public static Eintrag Von(int gebiet,int k,bool elite=false){
  if(gebiet<0||gebiet>=Gebiete||k<0||k>=Arten)throw new ArgumentOutOfRangeException(nameof(k),"Oberart fehlt: Gebiet "+gebiet+", Art "+k);
  return elite&&k<9?anfuehrer[gebiet,k/3]:arten[gebiet,k];
 }
 public static Eintrag Von(Gegnerart art,bool elite=false)=>Von((int)art/9,(int)art%9,elite);
}
public partial class Fahrt {
 public Oberart OberartVon(Wache m)=>Oberarten.Von(g.id,m.k,m.elite).Art;
 // Gerufene Helfer und Angreifer eines Überfalls gehören nicht zum Bestand und lassen sich nicht fangen.
 public bool Fangbar(Wache m)=>m!=null&&m.hp>0&&!m.ruf&&m.Boss<0&&Oberarten.Von(g.id,m.k,m.elite).Fangbar;
}
}
