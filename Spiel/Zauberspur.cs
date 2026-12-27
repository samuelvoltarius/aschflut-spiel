using UnityEngine;
namespace Aschflut {
// Trennt beim Zaubern Auslöser, Auslösepunkt und tatsächlich gespielte Clipzeit (D00.05).
// Kein Spielstand, keine Eingabe: nur Messwerte der letzten Fähigkeit.
static class Zauberspur {
 public static int signal=-1,kunst=-1,stil=-1,clipSignal=-1,clipMarke=-1,sendeSignal=-1;
 public static float ausgeloest,sendeAktion,clipZeit;
 public static Vector3 hand;
 // Auslöser kam an: Fähigkeit läuft in Vorbereitung.
 public static void Ausloeser(int sig,int i,int st,float zeit){
   signal=sig;kunst=i;stil=st;ausgeloest=zeit;
   Debug.Log("[Aschflut] Zauber Auslöser #"+sig+" Fähigkeit "+i+" Stil "+st+" t="+zeit.ToString("F3"));
 }
 // Wirkung wurde an Hand oder Stab abgeschickt.
 public static void Senden(int sig,float aktion,Vector3 ort){
   sendeSignal=sig;sendeAktion=aktion;hand=ort;
   Debug.Log("[Aschflut] Zauber Wirkung #"+sig+" nach "+aktion.ToString("F3")+" s an "+ort.ToString("F2"));
 }
 // Clip der Figur wurde zu diesem Auslöser tatsächlich gesampelt (Marke n, Clipzeit genau).
 public static void Clip(int sig,int marke,float genau){
   if(clipSignal!=sig)Debug.Log("[Aschflut] Zauber Clip #"+sig+" Marke "+marke+" ab "+genau.ToString("F3"));
   clipSignal=sig;clipMarke=marke;clipZeit=genau;
 }
 // Wahr, wenn zum letzten Auslöser ein Clip lief; sonst wurde die Animation nicht abgespielt.
 public static bool Abgespielt=>signal>=0&&clipSignal==signal;
}
}
