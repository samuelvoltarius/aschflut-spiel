using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Liegender Schnee auf schmalen Oberkanten (Wegtafeln). Ein eigenes, rundes Polster, das mit der gemeinsamen
// Schneehöhe wächst; ohne Schnee ist es abgeschaltet und kostet nichts.
public static class Schneehaube {
 static readonly int Hoehe=Shader.PropertyToID("_BruchDachSchnee");
 static readonly List<Transform> alle=new List<Transform>();
 static Mesh brett,pfosten;static Material stoff;static float stand=-1;
 public static Mesh Brett=>brett?brett:brett=BaueBrett();
 public static Mesh Pfosten=>pfosten?pfosten:pfosten=BauePfosten();
 public static void Setze(Transform parent,Mesh netz,float y){
  if(!stoff){stoff=new Material(Daten.Effekt("WegHolz")){name="Schneehaube"};stoff.SetVector("_Dye",new Vector4(.90f,.95f,1f,1));stoff.SetFloat("_Art",3);}
  var o=Daten.Gruppe("Schneehaube",parent);o.layer=27;o.transform.localPosition=new Vector3(0,y,0);
  o.AddComponent<MeshFilter>().sharedMesh=netz;o.AddComponent<MeshRenderer>().sharedMaterial=stoff;
  o.SetActive(false);alle.Add(o.transform);stand=-1;
 }
 public static void Tick(){
  float h=Mathf.Clamp01(Shader.GetGlobalFloat(Hoehe));
  if(Mathf.Abs(h-stand)<.01f&&!(h<.03f&&stand>=.03f))return;stand=h;
  for(int i=alle.Count-1;i>=0;i--){
   var t=alle[i];if(!t){alle.RemoveAt(i);continue;}
   bool da=h>=.03f;if(t.gameObject.activeSelf!=da)t.gameObject.SetActive(da);
   if(da)t.localScale=new Vector3(1,Mathf.Lerp(.15f,1f,Mathf.Sqrt(h)),1);
  }
 }
 static float Welle(float x)=>.5f+.27f*Mathf.Sin(x*7.3f+1.1f)+.17f*Mathf.Sin(x*17.9f+.4f)+.06f*Mathf.Sin(x*41f);
 // Polster entlang der Brettoberkante. Höhe null liegt auf der Kante; die Pfeilspitze bleibt frei, dort rutscht der Schnee ab.
 static Mesh BaueBrett(){
  const int laengs=44,quer=8;float kante=WegtafelHolz.BrettHoehe*.5f,x0=-WegtafelHolz.BrettLaenge*.5f+.012f,x1=WegtafelHolz.BrettLaenge*.5f-WegtafelHolz.KopfLaenge-.01f;
  var v=new List<Vector3>();var tri=new List<int>();
  for(int i=0;i<=laengs;i++){
   float t=i/(float)laengs,x=Mathf.Lerp(x0,x1,t),ende=Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(t,1-t)*14f));
   float hoch=(.056f+.050f*Welle(x))*ende,breit=WegtafelHolz.BrettStaerke*.5f+.010f+.012f*Welle(x+3)*ende;
   for(int j=0;j<=quer;j++){float a=Mathf.PI*j/quer;v.Add(new Vector3(x,kante-.004f+hoch*Mathf.Pow(Mathf.Max(0,Mathf.Sin(a)),.7f),-breit*Mathf.Cos(a)));}
  }
  Gitter(tri,laengs,quer);return Netz("Schneehaube · Brett",v,tri);
 }
 static Mesh BauePfosten(){
  const int um=18,auf=6;var v=new List<Vector3>();var tri=new List<int>();
  for(int i=0;i<=um;i++)for(int j=0;j<=auf;j++){
   float a=-i*2*Mathf.PI/um,b=j*Mathf.PI*.5f/auf,r=.118f*Mathf.Cos(b);
   v.Add(new Vector3(r*Mathf.Cos(a),.135f*Mathf.Sin(b)+.012f*Mathf.Sin(a*3)*Mathf.Cos(b)-.004f,r*Mathf.Sin(a)));
  }
  Gitter(tri,um,auf);return Netz("Schneehaube · Pfosten",v,tri);
 }
 static void Gitter(List<int> tri,int a,int b){for(int i=0;i<a;i++)for(int j=0;j<b;j++){int p=i*(b+1)+j,q=p+b+1;tri.Add(p);tri.Add(p+1);tri.Add(q+1);tri.Add(p);tri.Add(q+1);tri.Add(q);}}
 static Mesh Netz(string name,List<Vector3> v,List<int> tri){
  var m=new Mesh{name=name};m.SetVertices(v);var uv=new Vector2[v.Count];m.uv=uv;var c=new Color32[v.Count];for(int i=0;i<c.Length;i++)c[i]=new Color32(255,255,255,255);m.colors32=c;
  m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();
  // Zeigt das Polster nach unten, ist die Wicklung verkehrt herum.
  float y=0;foreach(var n in m.normals)y+=n.y;if(y<0){tri.Reverse();m.SetTriangles(tri,0);m.RecalculateNormals();}
  return m;
 }
}
}
