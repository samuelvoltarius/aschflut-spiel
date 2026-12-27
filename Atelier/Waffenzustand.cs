using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Zustand an der Waffe sehen (O141): setzt je Renderer, wie abgenutzt das Stück ist. Gezeichnet wird in Abnutzung.cginc.
// Heil (0) heißt: Bild wie ohne diese Datei. Nach dem Schmied ist alles wieder sauber.
public static class Waffenzustand {
 // Schneide: unteres und oberes Ende in Metern und halbe Breite an 24 Stellen dazwischen.
 // Gemessen aus den Netzen mit tools/waffen/schneide.py. Waffen ohne Eintrag bekommen nur Schrammen.
 public sealed class Schneide {public float von,bis,dreh;public float[] breite;public bool rand;}
 public static readonly Dictionary<string,Schneide> Schneiden=new Dictionary<string,Schneide>{
  {"schwert-krieger",new Schneide{von=.200f,bis=.9110f,breite=new[]{.0415f,.0395f,.0379f,.0364f,.0349f,.0344f,.0338f,.0333f,.0327f,.0322f,.0316f,.0311f,.0305f,.0299f,.0294f,.0288f,.0280f,.0271f,.0261f,.0251f,.0220f,.0186f,.0124f,.0022f}}},
  {"spielmann-klinge-1",new Schneide{von=.115f,bis=.8360f,breite=new[]{.0113f,.0111f,.0109f,.0107f,.0105f,.0103f,.0101f,.0099f,.0098f,.0096f,.0094f,.0092f,.0090f,.0088f,.0086f,.0084f,.0082f,.0080f,.0079f,.0077f,.0075f,.0072f,.0040f,.0006f}}},
  {"spielmann-klinge-2",new Schneide{von=.115f,bis=.8760f,breite=new[]{.0109f,.0107f,.0105f,.0103f,.0101f,.0099f,.0097f,.0095f,.0093f,.0091f,.0089f,.0087f,.0085f,.0083f,.0081f,.0079f,.0077f,.0075f,.0073f,.0071f,.0069f,.0066f,.0037f,.0005f}}},
  {"spielmann-klinge-3",new Schneide{von=.125f,bis=.9160f,breite=new[]{.0107f,.0105f,.0103f,.0101f,.0099f,.0097f,.0095f,.0093f,.0091f,.0089f,.0087f,.0085f,.0083f,.0081f,.0079f,.0077f,.0075f,.0073f,.0071f,.0069f,.0067f,.0058f,.0028f,.0005f}}},
 };
 static readonly int Wert=Shader.PropertyToID("_Verschleiss"),Kante=Shader.PropertyToID("_Schneide"),Breite=Shader.PropertyToID("_Schneidenbreite");
 static readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 static readonly float[] werte=new float[96]; // immer gleich lang, die Größe des Felds steht nach dem ersten Setzen fest
 // Rand des Schilds, geschrieben von tools/waffen/schildrand.py: Mitte (von, bis), Abstand des Rands in 96 Richtungen, dreh = Drehung der Schildebene um die Hochachse.
 // Im Spiel nicht messbar, die Netze aus Buehne/Raum.cs sind dort nicht lesbar.
 public static readonly Schneide Schildrand=new Schneide{rand=true,von=-.0001f,bis=-.0277f,dreh=.6804f,breite=new[]{.2477f,.2488f,.2508f,.2530f,.2552f,.2573f,.2587f,.2588f,.2581f,.2568f,.2541f,.2511f,.2484f,.2461f,.2453f,.2468f,.2512f,.2590f,.2706f,.2858f,.3036f,.3225f,.3396f,.3512f,.3558f,.3512f,.3396f,.3225f,.3036f,.2858f,.2706f,.2590f,.2512f,.2468f,.2453f,.2461f,.2484f,.2511f,.2541f,.2568f,.2581f,.2588f,.2587f,.2573f,.2552f,.2530f,.2508f,.2488f,.2477f,.2478f,.2492f,.2522f,.2567f,.2623f,.2688f,.2755f,.2818f,.2866f,.2899f,.2914f,.2914f,.2898f,.2871f,.2843f,.2832f,.2853f,.2917f,.3026f,.3166f,.3314f,.3441f,.3527f,.3505f,.3527f,.3441f,.3314f,.3166f,.3026f,.2917f,.2853f,.2832f,.2843f,.2871f,.2898f,.2914f,.2914f,.2899f,.2866f,.2818f,.2755f,.2688f,.2623f,.2567f,.2522f,.2492f,.2478f}};
 // Bis 85 % Zustand sieht man nichts, ein paar Treffer sollen eine Waffe nicht gleich schäbig machen.
 public static float Sichtbar(float zustand)=>Mathf.Clamp01((.85f-zustand)/.85f);
 public static void Setze(Renderer r,float grad,string modell=null,Schneide umriss=null){
  if(!r)return;r.GetPropertyBlock(block);block.SetFloat(Wert,grad);
  Schneide s=umriss;if(s!=null||modell!=null&&Schneiden.TryGetValue(modell,out s)){block.SetVector(Kante,new Vector4(s.von,s.bis,s.rand?2:1,s.dreh));System.Array.Copy(s.breite,werte,s.breite.Length);block.SetFloatArray(Breite,werte);}else block.SetVector(Kante,Vector4.zero);
  r.SetPropertyBlock(block);
 }
}
}
