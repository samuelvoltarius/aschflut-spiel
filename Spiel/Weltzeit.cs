using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gemeinsame Uhr und gemeinsamer Kalender. Alles wird nur aus Kapitel.zeit berechnet: kein eigenes
// Speicherfeld, alte Spielstände haben sofort ein Datum, Pause hält Uhr und Kalender zusammen an.
// Tagphase wie TalfaunaTal: 0 = 4:48 Uhr, .3 = 12 Uhr, .8 = 24 Uhr. Der Tag wechselt um Mitternacht.
// Jahreslänge und Tageslänge sind vorläufige Spielwerte und stehen nur hier bzw. in TalfaunaTal.TagLaenge.
public enum Jahreszeit { Fruehling, Sommer, Herbst, Winter }
public static class Weltzeit {
 public const int JahrTage=48,ZeitTage=JahrTage/4,MondTage=12;
 // Neues Spiel: 5. Herbsttag, 10:48 Uhr, Vollmond in der ersten Nacht.
 public const int StartTag=2*ZeitTage+4;
 const double StartStunde=10.8;
 static readonly string[] namen={"Frühling","Sommer","Herbst","Winter"};
 static readonly string[] tagnamen={"Frühlingstag","Sommertag","Herbsttag","Wintertag"};
 static readonly string[] mondnamen={"Neumond","zunehmender Mond","Vollmond","abnehmender Mond"};
 // Stunden seit Mitternacht des ersten Spieltags
 static double Stunden(float zeit)=>(float.IsFinite(zeit)?Max(0,zeit):0)/(double)TalfaunaTal.TagLaenge*24+StartStunde;
 // Fortlaufender Tag; 0 ist der erste Spieltag.
 public static int Spieltag(float zeit)=>(int)System.Math.Floor(Stunden(zeit)/24);
 public static float Stunde(float zeit){double h=Stunden(zeit);return (float)(h-24*System.Math.Floor(h/24));}
 public static float Tagphase(float zeit)=>Repeat(zeit/TalfaunaTal.TagLaenge+.25f,1);
 static int Kalendertag(float zeit)=>StartTag+Spieltag(zeit);
 public static int Jahr(float zeit)=>1+Kalendertag(zeit)/JahrTage;
 public static int TagImJahr(float zeit)=>Kalendertag(zeit)%JahrTage;
 public static Jahreszeit Zeit(float zeit)=>(Jahreszeit)(TagImJahr(zeit)/ZeitTage);
 public static int TagDerZeit(float zeit)=>1+TagImJahr(zeit)%ZeitTage;
 public static string Name(Jahreszeit z)=>namen[(int)z];
 // Stetige Lage im Jahr, 0..1 ab Frühlingsbeginn
 public static float Jahreslage(float zeit)=>(float)(((StartTag+Stunden(zeit)/24)/JahrTage)%1.0);
 // Helle Stunden: 11,6 im Winter bis 16,4 im Sommer, absichtlich milder als in der Natur.
 public static float HelleStunden(float zeit)=>14+2.4f*Sin(2*PI*(TagImJahr(zeit)+.5f)/JahrTage);
 public static float Aufgang(float zeit)=>12-.5f*HelleStunden(zeit);
 public static float Untergang(float zeit)=>12+.5f*HelleStunden(zeit);
 // 1 heller Tag, 0 Nacht; Dämmerung je rund eine Stunde vor und nach dem Horizont
 // Nur während eines Szenenbildes gesetzt (Spiel/Szenenlauf.cs): Lichtphase der Einstellung, sonst -1. Die Uhr bleibt unberührt.
 public static float Szenenphase=-1;
 public static float Helligkeit(float zeit){
  if(Szenenphase>=0){float ab=Abs(Repeat(Szenenphase-.3f+.5f,1)-.5f);return 1-SmoothStep(0,1,InverseLerp(.285f,.37f,ab));}
  float rand=.5f*HelleStunden(zeit)-Abs(Stunde(zeit)-12);
  return SmoothStep(0,1,InverseLerp(-.9f,1.1f,rand));
 }
 public static bool IstNacht(float zeit)=>Helligkeit(zeit)<.12f;
 public static bool Daemmerung(float zeit){float h=Helligkeit(zeit);return h>=.12f&&h<.88f;}
 // 0 Neumond, .5 Vollmond
 public static float Mond(float zeit)=>(float)((Stunden(zeit)/24/MondTage+.5-1.0/MondTage)%1.0);
 public static float Mondlicht(float zeit)=>.5f-.5f*Cos(2*PI*Mond(zeit));
 public static string Mondname(float zeit)=>mondnamen[(int)(Mond(zeit)*4+.5f)%4];
 // Tagesphase für das Licht: Untergang liegt immer auf .625, Aufgang auf .965 (feste Werte in
 // Buehne/Tageslicht.cs). Mittag und Mitternacht bleiben fest, die Ränder wandern mit der Jahreszeit.
 public static float Lichtphase(float zeit){
  if(Szenenphase>=0)return Szenenphase;
  float von=Stunde(zeit)-12,halb=.5f*HelleStunden(zeit),a=Abs(von);
  const float abend=.325f,morgen=.335f; // Abstand Mittag bis Unter- bzw. Aufgang in Phasen
  float rand=von<0?morgen:abend;
  float x=a<halb?rand*a/halb:rand+(.5f-rand)*(a-halb)/(12-halb);
  return Repeat(.3f+Sign(von)*x,1);
 }
 public static string Uhr(float zeit){
  int m=(int)(Stunde(zeit)*60);m-=m%10; // Zehnerschritte: eine Spielminute dauert nur 0,2 s
  return (m/60).ToString("00")+":"+(m%60).ToString("00");
 }
 public static string Datum(float zeit)=>TagDerZeit(zeit)+". "+tagnamen[(int)Zeit(zeit)]+(Jahr(zeit)>1?", Jahr "+Jahr(zeit):"");
 // Abweichung der Lufttemperatur vom bisherigen festen Grundwert (Start im Herbst = 0).
 // Stützwerte je 5. Tag der Jahreszeit, dazwischen weich.
 static readonly float[] waerme={-2,6,0,-14};
 public static float Saisonwaerme(float zeit){
  float x=Repeat(Jahreslage(zeit)*4-4f/ZeitTage,4);int i=Min(3,(int)x);
  return Lerp(waerme[i],waerme[(i+1)%4],SmoothStep(0,1,x-i));
 }
}
}
