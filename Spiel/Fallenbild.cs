using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sichtbare Dornfallen der Spielweise "Fallen": ein Ring aus Holzdornen je Eintrag in Kapitel.fallen.
public partial class Ablauf {
 readonly List<GameObject> fallenBilder=new List<GameObject>();
 Mesh fallenNetz;Material fallenStoff;
 void Fallenbilder(){
  var liste=fahrt?.k?.fallen;int n=liste?.Count??0;
  for(int i=0;i<Max(n,fallenBilder.Count);i++){
   if(i>=n){if(fallenBilder[i])fallenBilder[i].SetActive(false);continue;}
   if(i>=fallenBilder.Count||!fallenBilder[i]){
    var o=new GameObject("Dornfalle"){layer=28};o.AddComponent<MeshFilter>().sharedMesh=fallenNetz??=Dornenring();
    if(!fallenStoff)fallenStoff=Fallenstoff();
    o.AddComponent<MeshRenderer>().sharedMaterial=fallenStoff;
    if(i<fallenBilder.Count)fallenBilder[i]=o;else fallenBilder.Add(o);
   }
   var f=liste[i];fallenBilder[i].SetActive(true);
   // Klappt beim Legen auf und sinkt am Ende der Laufzeit ein.
   float auf=Clamp01(1-f.scharf*2)*Clamp01(f.rest);
   fallenBilder[i].transform.position=fahrt.g.Szene(f.ort,-.12f*(1-auf));fallenBilder[i].transform.localScale=new Vector3(1,.15f+.85f*auf,1);
  }
 }
 // Beleuchteter Balkenstoff der Häuser; nur wenn er fehlt, der einfache Wegholzstoff.
 Material Fallenstoff(){
  if(bau!=null&&bau.ort)foreach(var r in bau.ort.GetComponentsInChildren<MeshRenderer>(true))
   if(r.sharedMaterial&&r.sharedMaterial.name=="Balken")return new Material(r.sharedMaterial){name="Dornfalle"};
  var m=new Material(Daten.Effekt("WegHolz")){name="Dornfalle"};m.SetVector("_Dye",new Vector4(.17f,.095f,.045f,1));return m;
 }
 static Mesh Dornenring(){
  var p=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
  void Dorn(Vector3 fuss,Vector3 spitze,float r){
   var achse=(spitze-fuss).normalized;var a=Vector3.Cross(achse,Vector3.right);if(a.sqrMagnitude<.01f)a=Vector3.Cross(achse,Vector3.forward);a.Normalize();var b=Vector3.Cross(achse,a);
   for(int j=0;j<5;j++){
    float w0=j*2*PI/5,w1=(j+1)*2*PI/5;int k=p.Count;
    p.Add(fuss+(a*Cos(w0)+b*Sin(w0))*r);p.Add(spitze);p.Add(fuss+(a*Cos(w1)+b*Sin(w1))*r);
    uv.Add(new Vector2(0,j*.06f));uv.Add(new Vector2(.4f,j*.06f+.03f));uv.Add(new Vector2(0,j*.06f+.06f));
    t.Add(k);t.Add(k+2);t.Add(k+1);
   }
  }
  for(int i=0;i<12;i++){
   float w=i*PI/6;var aussen=new Vector3(Cos(w),0,Sin(w));
   Dorn(aussen*.62f,aussen*.34f+Vector3.up*.34f,.045f);          // schräg nach innen
   if(i%2==0)Dorn(aussen*.3f,aussen*.36f+Vector3.up*.26f,.04f);
   var naechst=new Vector3(Cos(w+PI/6),0,Sin(w+PI/6));Dorn(aussen*.63f+Vector3.up*.03f,naechst*.63f+Vector3.up*.03f,.035f); // Reif
  }
  var m=new Mesh{name="Dornfalle"};m.SetVertices(p);m.SetUVs(0,uv);var farben=new Color32[p.Count];for(int i=0;i<farben.Length;i++)farben[i]=new Color32(255,255,255,255);m.colors32=farben;m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
 }
}
}
