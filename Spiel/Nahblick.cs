using UnityEngine;
using System.Collections.Generic;
namespace Aschflut {
// O188: Drückt eine Wand die Kamera bis an die Spielfigur, füllte deren Rücken oder Schild das ganze Bild. Dann wird die Figur für
// dieses Bild nicht gezeichnet, ihr Schatten bleibt. Banner vor der Linse löst der Shader Kammer selbst auf. Umgeschaltet wird nur während des Zeichnens, damit niemand sonst die Änderung sieht.
public partial class Ablauf {
 internal const float NahWeite=.95f;
 internal bool NahVerborgen{get;private set;}
 readonly List<(Renderer r,UnityEngine.Rendering.ShadowCastingMode alt)> nahAus=new List<(Renderer,UnityEngine.Rendering.ShadowCastingMode)>();
 readonly List<Renderer> nahSuche=new List<Renderer>();bool nahAngemeldet;
 void NahblickAnmelden(){if(nahAngemeldet)return;nahAngemeldet=true;Camera.onPreCull+=NahVor;Camera.onPostRender+=NahNach;}
 void NahblickAbmelden(){if(!nahAngemeldet)return;nahAngemeldet=false;Camera.onPreCull-=NahVor;Camera.onPostRender-=NahNach;NahZurueck();}
 void NahVor(Camera c){
  NahZurueck();if(c!=cam||fahrt==null||!Schulter||ort!=Ort.Reise||szene!=null||standbild||taschenBlick||blickMisch<1){if(c==cam)NahVerborgen=false;return;}
  var auge=c.transform.position;float weit=(auge-spielMitte).magnitude,grenze=NahWeite*groesse;
  // Kleine Spanne zwischen Aus und Ein, sonst flackert die Figur an der Grenze.
  NahVerborgen=held?.ort&&weit<grenze*(NahVerborgen?1.12f:1);
  if(NahVerborgen){held.ort.GetComponentsInChildren(false,nahSuche);foreach(var r in nahSuche)NahAus(r);}
 }
 void NahAus(Renderer r){if(!r||!r.enabled||r.forceRenderingOff||r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)return;nahAus.Add((r,r.shadowCastingMode));if(r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off)r.forceRenderingOff=true;else r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;}
 void NahNach(Camera c){if(c==cam)NahZurueck();}
 void NahZurueck(){foreach(var x in nahAus)if(x.r){if(x.alt==UnityEngine.Rendering.ShadowCastingMode.Off)x.r.forceRenderingOff=false;else x.r.shadowCastingMode=x.alt;}nahAus.Clear();}
}
}
