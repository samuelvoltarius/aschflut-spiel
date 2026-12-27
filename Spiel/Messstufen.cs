using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// O178, Ursachensuche: Nach dem Laden ist alles aus, dann kommt alle paar Sekunden ein Teil des Bildes dazu und steht vorher im Protokoll.
// Bleibt die Grafikkarte hängen, nennt der letzte Eintrag den Teil. Nur mit --startweg-stufen, sonst ohne Wirkung.
// --startweg-ohne TEIL,TEIL lässt Teile dauerhaft weg. Teile sind die Namen unten und die Namen der Shader.
static class Messstufen {
 public static readonly bool Stufen=Ablauf.Flag("--startweg-stufen");
 static readonly HashSet<string> ohne=new HashSet<string>((Ablauf.Arg("--startweg-ohne")??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries));
 static readonly HashSet<string> frei=new HashSet<string>();
 static readonly bool aktiv=Stufen||ohne.Count>0;
 static bool alles,leer;static readonly HashSet<string> gesehen=new HashSet<string>();static readonly List<string> neu=new List<string>();
 public static bool An(string teil)=>!aktiv||!ohne.Contains(teil)&&(!Stufen||alles||frei.Contains(teil));
 static readonly string[] eigene={"himmel","netze","haarrechnung","haar","flaum","wiese","waldrand","hain","ufer","bodenlicht","film"};
 // Direkt nach dem Laden, noch vor dem ersten Bild
 public static void Beginn(){
  if(!aktiv||Ablauf.Startweg==null)return;
  leer=Stufen;Camera.onPreCull-=Vor;Camera.onPreCull+=Vor;
 }
 static void Vor(Camera cam){
  if(alles&&ohne.Count==0)return;
  if(leer){cam.cullingMask=0;cam.clearFlags=CameraClearFlags.SolidColor;}
  foreach(var m in Resources.FindObjectsOfTypeAll<Material>()){
   var s=m.shader;if(!s)continue;string n=s.name;bool an=An(n);
   if(gesehen.Add(n))neu.Add(n);
   for(int i=0;i<s.passCount;i++){
    string art=s.FindPassTagValue(i,new ShaderTagId("LightMode")).name;if(string.IsNullOrEmpty(art))art="Always";
    if(m.GetShaderPassEnabled(art)!=an)m.SetShaderPassEnabled(art,an);
   }
  }
 }
 static IEnumerator Warte(float s){for(float t=0;t<s;t+=Mathf.Min(Time.unscaledDeltaTime,.5f))yield return null;}
 public static IEnumerator Lauf(Camera cam,MonoBehaviour film){
  if(!Stufen)yield break;
  int maske=cam.cullingMask;var loeschen=cam.clearFlags;if(maske==0){maske=MaskeVorher;loeschen=LoeschenVorher;}
  film.enabled=false;
  Ablauf.Log("Stufe leer · nichts wird gezeichnet");yield return Warte(5);
  leer=false;cam.cullingMask=maske;
  Ablauf.Log("Stufe netze · alle Netze, alle Shader aus");yield return Warte(3);
  cam.clearFlags=loeschen;Ablauf.Log("Stufe himmel");yield return Warte(3);
  for(int i=2;i<eigene.Length;i++){
   if(eigene[i]=="film")continue;
   Ablauf.Log("Stufe "+eigene[i]+" · Rechnung frei, Shader noch aus");frei.Add(eigene[i]);yield return Warte(3);
  }
  for(int i=0;i<neu.Count;i++){Ablauf.Log("Stufe Shader "+neu[i]);frei.Add(neu[i]);yield return Warte(2.6f);}
  Ablauf.Log("Stufe film");film.enabled=true;frei.Add("film");yield return Warte(4);
  alles=true;Ablauf.Log("Stufe alles");yield return Warte(4);
 }
 public static int MaskeVorher;public static CameraClearFlags LoeschenVorher;
}
}
