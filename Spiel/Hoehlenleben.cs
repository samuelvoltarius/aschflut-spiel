using UnityEngine;
namespace Aschflut {
// Local, caller-supplied measurements, not inferred species or generated instances.
// EingangTageslicht is typical available daylight (0..1), NOT current time of day;
// Gangweg and Wandabstand are metres; Temperatur is degrees Celsius. Remaining
// factors are 0..1; Abschirmung 1 means no daylight path, Regenschutz 1 sheltered.
public struct HoehlenStandort {
 public bool Hoehle,Quartier,SuesswasserVerbunden;
 public float EingangTageslicht,Gangweg,Abschirmung,Fels,Kalk,Feuchte,Organik,Wandabstand,Temperatur,Regenschutz;
}
public static class Hoehlenleben {
 static bool Gueltig(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
 static float C(float x)=>Mathf.Clamp01(x);
 static bool Werte(HoehlenStandort o)=>Gueltig(o.EingangTageslicht)&&Gueltig(o.Gangweg)&&Gueltig(o.Abschirmung)&&Gueltig(o.Fels)&&Gueltig(o.Kalk)&&Gueltig(o.Feuchte)&&Gueltig(o.Organik)&&Gueltig(o.Wandabstand)&&Gueltig(o.Temperatur)&&Gueltig(o.Regenschutz)&&o.Gangweg>=0&&o.Wandabstand>=0;
 public static float Tageslicht(HoehlenStandort o){
   if(!o.Hoehle||!Werte(o))return 0;
   return C(o.EingangTageslicht)*(1-C(o.Abschirmung))*Mathf.Exp(-o.Gangweg/14f);
 }
 // Gameplay suitability 0..1. Hard gates prevent impossible habitats; values
 // and falloff distances are conservative design approximations, not surveys.
 public static float Eignung(string artId,HoehlenStandort o){
   if(!o.Hoehle||!Werte(o)||!Artenbuch.Suche(artId,out _))return 0;
   float l=Tageslicht(o),f=C(o.Feuchte),k=C(o.Kalk),fels=C(o.Fels),org=C(o.Organik),schutz=C(o.Regenschutz);
   float wand=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,2f,o.Wandabstand));
   switch(artId){
    case "pflanze.asplenium_scolopendrium":
      if(l<.015f||l>.8f||f<.45f||k<.55f||fels<.25f||o.Temperatur<=0)return 0;
      return C(f*k*fels*wand*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.12f,l)));
    case "pflanze.schistostega_pennata":
      if(l<.015f||l>.25f||f<.55f||k>.35f||schutz<.65f||o.Temperatur<=0)return 0;
      return C(f*(1-k)*schutz*wand*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.25f,l))));
    case "pilz.holzmyzel":
      if(org<.2f||f<.45f||o.Temperatur<=-2)return 0;
      return C(org*f*(.4f+.6f*schutz));
    case "tier.meta_menardi":
      if(f<.45f||fels<.2f||o.Wandabstand>2f||o.Temperatur<=-1||o.Temperatur>25)return 0;
      return C(f*fels*wand*(1-.5f*l));
    case "tier.myotis_myotis":
      if(!o.Quartier||fels<.2f||l>.2f||o.Temperatur<=0||o.Temperatur>16)return 0;
      return C(fels*(.4f+.6f*f)*(1-l));
    case "tier.niphargus":
      if(!o.SuesswasserVerbunden||f<.55f||l>.2f||o.Temperatur<=0||o.Temperatur>18)return 0;
      return C(f*(.25f+.75f*org)*(1-l));
    default:return 0;
   }
 }
}
}
