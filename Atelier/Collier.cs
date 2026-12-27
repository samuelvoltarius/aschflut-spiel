using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// The neck and hip chains use the same constraint solver. The collar has
// actual eyelets and a heavier, rigid pendant instead of a sewn-on charm.
public sealed partial class Gliederkette {
 readonly bool hals;
 int indexL,indexR;
 Stoffanker kragen;
 Mesh medaillon;
 MeshRenderer anhaenger;
 internal Renderer KetteBild=>ausgabe;
 internal Renderer SteinBild=>anhaenger;
 internal bool Sichtbar=>hals?h.amulet&&!h.KragenDefekt:h.ruecken&&!h.lagen[1]&&(h.schaden==null||h.schaden.Kettenhalt);
 internal static bool Alt(string name)=>name=="Medaillon"||name.StartsWith("Halskette.");
 internal Vector3 Aufhaengung(int s)=>kragen.Punkt(s==0?indexL:indexR);
 internal Vector3 Oese=>p[Last];
 internal float Laenge=>restLaenge;
 internal Bounds Aussen=>ausgabe.bounds;
 internal Mesh Schmuck=>medaillon;
 static readonly int eigenerHalt=Shader.PropertyToID("_EigenerHalt");
 internal static void Separat(Renderer rd){
    var block=new MaterialPropertyBlock();
    rd.GetPropertyBlock(block);block.SetFloat(eigenerHalt,1);rd.SetPropertyBlock(block);
 }
 void Fassung(){
    kragen=new Stoffanker(h,(SkinnedMeshRenderer)h.typ["Stehkragen"]);
    int Stift(float x){
        int best=0;float kosten=1e6f;
        for(int i=0;i<kragen.Muster.Count;i++){
           var v=kragen.Muster[i];
           float f=(v-new Vector3(x,1.53372f,.0517f)).sqrMagnitude;
           if(f<kosten){best=i;kosten=f;}
        }
        return best;
    }
    indexL=Stift(-.02143f);indexR=Stift(.02143f);
    var alt=(SkinnedMeshRenderer)h.typ["Medaillon"];
    var vorlage=alt.sharedMesh;
    var pos=new List<Vector3>();vorlage.GetUVs(1,pos);
    var vertices=pos.ToArray();
    int top=0;
    for(int i=0;i<vertices.Length;i++){
       var v=vertices[i];v.x*=-1;vertices[i]=v;
       if(v.y>vertices[top].y)top=i;
    }
    var auf=vertices[top]-new Vector3(0,.00186f,0);
    for(int i=0;i<vertices.Length;i++)vertices[i]-=auf;
    var o=Daten.Gruppe("Anhänger · "+h.ort.name,h.ort);
    medaillon=new Mesh{name="Fassung · beweglich"};
    medaillon.vertices=vertices;medaillon.uv=vorlage.uv;
    medaillon.SetUVs(1,pos);
    medaillon.subMeshCount=vorlage.subMeshCount;
    for(int i=0;i<vorlage.subMeshCount;i++)medaillon.SetTriangles(vorlage.GetTriangles(i),i,false);
    medaillon.RecalculateNormals();medaillon.RecalculateBounds();
    o.AddComponent<MeshFilter>().sharedMesh=medaillon;
    anhaenger=o.AddComponent<MeshRenderer>();
    anhaenger.sharedMaterials=alt.sharedMaterials;anhaenger.enabled=false;
    Separat(ausgabe);Separat(anhaenger);
 }
 void Stein(Vector3 achse,Vector3 n){
    var up=-achse;var v=Vector3.ProjectOnPlane(n,up).normalized;
    if(v.sqrMagnitude<.5f)v=h.rig.drehung[h.rig.mass.nr["spine_03"]]*Vector3.forward;
    anhaenger.transform.SetLocalPositionAndRotation(p[Last],Quaternion.LookRotation(v,up));
    anhaenger.enabled=ausgabe.enabled=true;
 }
 public void Schatten(Spiegel spiegel){
   spiegel.Objekt(ausgabe,new Color(.63f,.343f,.116f),true);
   if(anhaenger)spiegel.Objekt(anhaenger,h.akzent,false);
 }
}
}
