using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Ersetzt die glatten Hausblöcke rund um den Hafen durch fünf Bauarten aus Modelle/hafenhaus.py.
// Nur Bild: Die Blöcke stehen außerhalb des begehbaren Platzes, ihre Kollision bleibt unverändert.
public static class Hafenzeile {
 // Knoten der neun alten Gruppen in Welt1.json (Kinder: Wand, Zierrat, Fenster, Metall, Dach).
 static readonly int[] gruppen={11,17,23,29,35,41,47,53,59};
 // Mitte x/z, Oberkante der Wand, Breite, Winkel der Seitenrichtung. Aus den alten Blöcken gemessen.
 static readonly float[,] bloecke={
  {0f,-53.49f,15.32f,10.42f,-90f},{7.66f,-50.95f,15.5f,6.63f,-96.67f},{14.32f,-46.63f,5.61f,9.7f,-103.33f},{21.5f,-45.5f,14.8f,7.43f,-110f},{31.08f,-47.87f,7.43f,6.85f,-116.67f},{35.9f,-41.76f,10.63f,5.71f,-123.33f},
  {44.47f,-40.42f,11.83f,8.83f,-130f},{43.48f,-30.38f,5.5f,9.46f,-136.67f},{52.76f,-28.92f,11.44f,9.82f,-143.33f},{57.24f,-23.7f,12.57f,9.43f,-150f},{62.79f,-18.7f,10.71f,6.73f,-156.67f},{62.9f,-11.78f,16.01f,7.98f,-163.33f},
  {63.06f,-5.32f,15.83f,9.13f,-170f},{69.47f,.61f,15.24f,9.57f,-176.67f},{65.3f,7.19f,13.11f,5.39f,176.67f},{59.17f,12.75f,7.57f,7.21f,170f},{59.07f,18.82f,14.34f,9.94f,163.33f},{58.4f,25.12f,12.43f,10.44f,156.67f},
  {58.16f,32.15f,10.93f,6.26f,150f},{50.25f,35.36f,8.57f,6.75f,143.33f},{50.57f,43.99f,11.82f,5.4f,136.67f},{43.37f,47.32f,9.11f,8.97f,130f},{36.5f,50.52f,7.69f,7.52f,123.33f},{26.84f,48.81f,6.12f,5.5f,116.67f},
  {21.32f,53.11f,15.58f,5.95f,110f},{14.15f,54.05f,15.36f,6.03f,103.33f},{7.76f,59.68f,10.68f,10.33f,96.67f},{0f,59.77f,9.7f,9.89f,90f},{-7.08f,54.8f,10.15f,5.17f,83.33f},{-15.63f,59.28f,6.65f,8.23f,76.67f},
  {-20.5f,51.21f,15.08f,10.29f,70f},{-31.11f,55.92f,12.29f,9.25f,63.33f},{-35.06f,48.68f,14.19f,8.81f,56.67f},{-38.35f,42.31f,6.56f,7.79f,50f},{-43.93f,38.74f,11.3f,5.47f,43.33f},{-49.07f,34.62f,7.54f,6.59f,36.67f},
  {-55.04f,30.63f,14.52f,5.2f,30f},{-56.04f,24.26f,14.21f,9.78f,23.33f},{-60.76f,19.25f,15.39f,7.39f,16.67f},{-66.67f,13.85f,13.42f,6.49f,10f},{-66.54f,7.25f,15.18f,7.68f,3.33f},{-61.52f,1f,10.88f,9.67f,-3.33f},
  {-60.4f,-4.93f,14.18f,7.17f,-10f},{-57.03f,-10.31f,6.07f,6.07f,-16.67f},{-56.4f,-16.39f,10.47f,9.37f,-23.33f},{-57.55f,-23.85f,14.05f,5.23f,-30f},{-50.29f,-27.38f,13.86f,5.35f,-36.67f},{-50.03f,-35.56f,7.61f,9.63f,-43.33f},
  {-43.45f,-39.4f,10.78f,5.22f,-50f},{-33.93f,-39.24f,14.04f,6.02f,-56.67f},{-29.25f,-44.82f,13.57f,6.6f,-63.33f},{-21.78f,-46.17f,11.01f,6.28f,-70f},{-13.73f,-44.55f,10.84f,9.48f,-76.67f},{-7.03f,-46.42f,5.34f,8.44f,-83.33f}};
 // Breite und Traufhöhe je Bauart, wie MASSE in Modelle/hafenhaus.py.
 static readonly float[,] art={{5.6f,13.4f},{7.3f,10.6f},{9.6f,13.6f},{6.4f,7.2f},{9.2f,11f}};
 public static int Haeuser{get;private set;}
 public static void Baue(Gestalt welt){
  Haeuser=0;if(welt==null||welt.daten.name!="Welt1")return;
  for(int i=1;i<=5;i++)if(!Dinge.Da("hafenhaus-"+i))return;
  foreach(int g in gruppen)if(g>=welt.knoten.Length||welt.knoten[g].childCount<4){Ablauf.Log("Hafenzeile: Gruppe "+g+" passt nicht, alte Häuser bleiben");return;}
  foreach(int g in gruppen)foreach(var r in welt.knoten[g].GetComponentsInChildren<MeshRenderer>(true))r.forceRenderingOff=true;
  var parent=Daten.Gruppe("Hafenzeile",welt.wurzel).transform;int davor=-1;
  for(int i=0;i<bloecke.GetLength(0);i++){
   float x=bloecke[i,0],z=bloecke[i,1],h=bloecke[i,2],b=bloecke[i,3];int nr=0;float best=float.MaxValue;
   for(int j=0;j<5;j++){float w=Mathf.Abs(Mathf.Log(b/art[j,0]))*1.6f+Mathf.Abs(Mathf.Log(h/art[j,1]))+(j==davor?.35f:0);if(w<best){best=w;nr=j;}}
   davor=nr;var d=Dinge.Setze("hafenhaus-"+(nr+1),parent,0);if(!d)continue;var t=d.transform;
   t.localPosition=new Vector3(x,0,z);
   // Schauseite ist −z; sie blickt zum Platz.
   float winkel=bloecke[i,4]+90;var vorn=Quaternion.Euler(0,winkel,0)*Vector3.back;if(vorn.x*x+vorn.z*z>0)winkel+=180;
   t.localRotation=Quaternion.Euler(0,winkel,0);
   float sb=Mathf.Clamp(b/art[nr,0],.86f,1.16f),sh=Mathf.Clamp(h/art[nr,1],.84f,1.16f);
   t.localScale=new Vector3(i%2==0?sb:-sb,sh,1);
   foreach(var r in d.bilder)r.shadowCastingMode=ShadowCastingMode.Off;
   Haeuser++;
  }
 }
}
}
