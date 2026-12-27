using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Hebt Barthaare auf die Haut. Gealterte Wangen (Altersform) wölben sich sonst über den Bart, und neben dem Kinn klafft eine Lücke.
internal static partial class Berufsbart {
 const float Zelle=.004f;
 static Vector3Int Fach(Vector3 q)=>Vector3Int.FloorToInt(q/Zelle);
 // q = Bartpunkte in Wurzelkoordinaten, chef = Strähne je Punkt. Liefert den Versatz je Punkt.
 static Vector3[] Anheben(Vector3[] q,int[] chef,SkinnedMeshRenderer haut,Transform wurzel){
  var b=new Mesh();haut.BakeMesh(b,true);var lage=wurzel.worldToLocalMatrix*haut.transform.localToWorldMatrix;var p=b.vertices;var n=b.normals;Object.Destroy(b);
  var raum=new Bounds(q[0],Vector3.zero);foreach(var x in q)raum.Encapsulate(x);raum.Expand(.02f);
  var karte=new Dictionary<Vector3Int,List<int>>();
  for(int i=0;i<p.Length;i++){p[i]=lage.MultiplyPoint3x4(p[i]);if(!raum.Contains(p[i]))continue;n[i]=lage.MultiplyVector(n[i]).normalized;var f=Fach(p[i]);if(!karte.TryGetValue(f,out var l))karte[f]=l=new List<int>();l.Add(i);}
  var hub=new float[q.Length];var weg=new Vector3[q.Length];var oben=new float[q.Length];var unten=new float[q.Length];
  for(int i=0;i<q.Length;i++){oben[i]=-9;unten[i]=9;}
  for(int i=0;i<q.Length;i++){int c=chef[i];oben[c]=Mathf.Max(oben[c],q[i].y);unten[c]=Mathf.Min(unten[c],q[i].y);}
  int gehoben=0;
  for(int i=0;i<q.Length;i++){
   var f=Fach(q[i]);int best=-1;float d=9;
   for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)for(int z=-2;z<=2;z++)if(karte.TryGetValue(f+new Vector3Int(x,y,z),out var l))foreach(int k in l){float e=(p[k]-q[i]).sqrMagnitude;if(e<d){d=e;best=k;}}
   if(best<0)continue;int c=chef[i];float lang=oben[c]-unten[c],spitze=lang>1e-5f?(oben[c]-q[i].y)/lang:0;
   float fehlt=Mathf.Lerp(-.0002f,.0012f,spitze)-Vector3.Dot(q[i]-p[best],n[best]);if(fehlt<=0||fehlt>.008f)continue;
   if(hub[c]<=0)gehoben++;if(fehlt>hub[c]){hub[c]=fehlt;weg[c]=n[best]*fehlt;}
  }
  var v=new Vector3[q.Length];for(int i=0;i<v.Length;i++)v[i]=weg[chef[i]];
  if(Ablauf.Test)Ablauf.Log("Berufsbart · "+gehoben+" Strähnen auf die Haut gehoben");return v;
 }
}
}
