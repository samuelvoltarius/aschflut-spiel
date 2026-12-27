using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Gestutzter Kinnbart für Dorfleute. Das gemeinsame Bartnetz führt vor dem Ohr
// einen schmalen Streifen bis zur Schläfe, der weder Kiefer noch Haaransatz trifft.
// Das importierte Netz ist im Spiel nicht lesbar. Deshalb wird es einmal in Ruhe mit
// den gesetzten Kopfformen gebacken und die Kopie am Kopfgelenk getragen. Der Bart
// hängt auch im Original nur am Kopf. Spielfiguren behalten ihr Netz.
internal static partial class Berufsbart {
 // Höhenanteil zwischen Kinn und Bartoberkante: darunter bleibt alles stehen,
 // darüber lichtet sich der Rand strähnenweise bis zur zweiten Grenze.
 const float Voll=.30f,Ende=.52f,Mitte=.034f;
 // Erst nach den Kopfformen und vor der ersten Pose aufrufen. Ohne Ergebnis bleibt der alte Bart sichtbar.
 public static Mesh Stutzen(SkinnedMeshRenderer r,Transform wurzel,Transform kopf,SkinnedMeshRenderer haut=null){
  if(!r||!r.sharedMesh||!wurzel||!kopf)return null;
  var netz=new Mesh();
  try{
   r.BakeMesh(netz,true);
   var p=netz.vertices;var welt=r.transform.localToWorldMatrix;var lage=wurzel.worldToLocalMatrix*welt;var ziel=kopf.worldToLocalMatrix*welt;
   if(p.Length==0)throw new InvalidOperationException("Bartnetz ist leer");
   var q=new Vector3[p.Length];float unten=float.PositiveInfinity,oben=float.NegativeInfinity;
   for(int i=0;i<p.Length;i++){q[i]=lage.MultiplyPoint3x4(p[i]);unten=Mathf.Min(unten,q[i].y);oben=Mathf.Max(oben,q[i].y);p[i]=ziel.MultiplyPoint3x4(p[i]);}
   // Zusammenhängende Strähnen über gemeinsame Dreiecke finden.
   var chef=new int[p.Length];for(int i=0;i<chef.Length;i++)chef[i]=i;
   int Chef(int i){while(chef[i]!=i)i=chef[i]=chef[chef[i]];return i;}
   var teile=new int[netz.subMeshCount][];
   for(int s=0;s<teile.Length;s++){
    var t=teile[s]=netz.GetTriangles(s);
    for(int i=0;i<t.Length;i+=3){chef[Chef(t[i+1])]=Chef(t[i]);chef[Chef(t[i+2])]=Chef(t[i]);}
   }
   var summe=new Vector3[p.Length];var zahl=new int[p.Length];var fort=new bool[p.Length];var kurz=new float[p.Length];int alle=0,weg=0;
   for(int i=0;i<p.Length;i++){int c=Chef(i);summe[c]+=q[i];zahl[c]++;}
   for(int i=0;i<p.Length;i++){
    if(Chef(i)!=i||zahl[i]<3)continue;alle++;
    var m=summe[i]/zahl[i];if(Mathf.Abs(m.x)<Mitte)continue;
    // Feste Streuung aus der Strähnennummer, damit jeder Aufbau gleich aussieht.
    // Neben dem Kinn fällt die Grenze sanft ab, sonst klafft dort eine Kerbe.
    float an=.20f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(Mitte,.056f,Mathf.Abs(m.x)))),h=Mathf.InverseLerp(unten,oben,m.y),grenze=Mathf.Lerp(Voll,Ende,Mathf.Repeat(i*.61803f,1))+an;
    if(h>grenze){fort[i]=true;weg++;}else kurz[i]=Mathf.Lerp(.65f,0,(Ende+an-h)/.24f);
   }
   // Zum Rand hin werden die Haare kürzer, zur Wurzel (oberes Ende) gezogen.
   var wurzelort=new Vector3[p.Length];var hoch=new float[p.Length];for(int i=0;i<p.Length;i++)hoch[i]=-9;
   for(int i=0;i<p.Length;i++){int c=Chef(i);if(kurz[c]>0&&q[i].y>hoch[c]){hoch[c]=q[i].y;wurzelort[c]=p[i];}}
   for(int i=0;i<p.Length;i++){int c=Chef(i);if(kurz[c]>0)p[i]=Vector3.Lerp(p[i],wurzelort[c],kurz[c]);}
   if(haut){
    for(int i=0;i<chef.Length;i++)chef[i]=Chef(i);
    var zurueck=ziel*lage.inverse;var hebt=Anheben(q,chef,haut,wurzel);for(int i=0;i<p.Length;i++)p[i]+=zurueck.MultiplyVector(hebt[i]);
   }
   var n=netz.normals;for(int i=0;i<n.Length;i++)n[i]=ziel.MultiplyVector(n[i]).normalized;
   var g=netz.tangents;for(int i=0;i<g.Length;i++){Vector3 v=ziel.MultiplyVector(g[i]).normalized;g[i]=new Vector4(v.x,v.y,v.z,g[i].w);}
   netz.vertices=p;if(n.Length>0)netz.normals=n;if(g.Length>0)netz.tangents=g;
   var rest=new List<int>();
   for(int s=0;s<teile.Length;s++){
    rest.Clear();var t=teile[s];
    for(int i=0;i<t.Length;i+=3)if(!fort[Chef(t[i])]){rest.Add(t[i]);rest.Add(t[i+1]);rest.Add(t[i+2]);}
    netz.SetTriangles(rest,s,false);
   }
   netz.RecalculateBounds();netz.name="Haar_Kinnbart · gestutzt";
   var o=new GameObject(r.name){layer=r.gameObject.layer};o.transform.SetParent(kopf,false);
   o.AddComponent<MeshFilter>().sharedMesh=netz;
   var bild=o.AddComponent<MeshRenderer>();bild.sharedMaterials=r.sharedMaterials;bild.shadowCastingMode=r.shadowCastingMode;bild.receiveShadows=r.receiveShadows;
   r.enabled=false;
   if(Ablauf.Test)Ablauf.Log("Berufsbart · "+weg+" von "+alle+" Strähnen gestutzt · Höhe "+unten.ToString("F3")+" bis "+oben.ToString("F3")+" m");
   return netz;
  }catch(Exception e){
   UnityEngine.Object.Destroy(netz);
   Debug.LogWarning("Berufsbart · Bart unverändert nach "+e.GetType().Name+" · "+e.Message);return null;
  }
 }
}
}
