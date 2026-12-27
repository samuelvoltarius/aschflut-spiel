using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Pick against the moving geometry, including the current hole topology.
// Distances use the character's local space regardless of stage scale.
public sealed class Nahtsuche:IDisposable {
 public struct Treffer {
    public float weg;public Vector3 punkt,bindung,normal;
    public Vector2 uv;public string name;public int bahn;
 }
 readonly Spielerin h;
 readonly Ray local;
 readonly Mesh moment;
 readonly List<Vector3> punkte=new List<Vector3>(),vorlage=new List<Vector3>();
 readonly List<Vector2> uv=new List<Vector2>();
 readonly List<int> flaeche=new List<int>();
 public Treffer vorn;
 public Nahtsuche(Spielerin person,Ray ray){
    h=person;var a=h.ort;
    local=new Ray(a.InverseTransformPoint(ray.origin),a.InverseTransformDirection(ray.direction));
    vorn.weg=100000;vorn.bahn=-1;
    moment=new Mesh();
 }
 void Flaeche(Mesh netz,Matrix4x4 mat,string name,int id=-1){
    var inv=mat.inverse;
    var o=inv.MultiplyPoint3x4(local.origin);var d=inv.MultiplyVector(local.direction);
    if(!netz.bounds.IntersectRay(new Ray(o,d)))return;
    netz.GetVertices(punkte);
    if(id>=0||name.StartsWith("Band "))netz.GetUVs(0,uv);else netz.GetUVs(1,vorlage);
    for(int sub=0;sub<netz.subMeshCount;sub++){
      netz.GetTriangles(flaeche,sub);
      for(int k=0;k<flaeche.Count;k+=3){
         int a=flaeche[k],b=flaeche[k+1],c=flaeche[k+2];
         Vector3 x=punkte[a],u=punkte[b]-x,v=punkte[c]-x;
         var pv=Vector3.Cross(d,v);
         float det=Vector3.Dot(u,pv);if(Abs(det)<1e-12f)continue;
         var t=o-x;float w=Vector3.Dot(t,pv)/det;
         if(w<-.00001f||w>1.00001f)continue;
         var q=Vector3.Cross(t,u);
         float z=Vector3.Dot(d,q)/det;if(z<-.00001f||w+z>1.00001f)continue;
         float r=Vector3.Dot(v,q)/det;
         if(r<=0||r>=vorn.weg)continue;
         vorn=new Treffer{weg=r,name=name,bahn=id,punkt=local.GetPoint(r)};
         if(id>=0||name.StartsWith("Band "))vorn.uv=uv[a]*(1-w-z)+uv[b]*w+uv[c]*z;
         else if(vorlage.Count==punkte.Count)vorn.bindung=vorlage[a]*(1-w-z)+vorlage[b]*w+vorlage[c]*z;
      }
    }
 }
 public Treffer Finde(){
    foreach(var b in h.gewebe.bahnen){
      if(b.ausgabe.enabled&&b.aktiv)Flaeche(b.mesh,Matrix4x4.identity,b.name,b.nr);
    }
    foreach(var rd in h.teile){
      if(!rd.enabled||!(rd is SkinnedMeshRenderer r)||Gewebe.Frei(r.name))continue;
      if(r==h.rig.wimpern||r.name=="Augen")continue;
      Mesh m;
      if(h.strick.stoff.TryGetValue(r,out var s)){if(!s.ausgabe.enabled)continue;m=s.form;}
      else {r.BakeMesh(moment,true);m=moment;}
      Flaeche(m,h.ort.worldToLocalMatrix*r.transform.localToWorldMatrix,r.name);
    }
    for(int j=0;j<h.pflege.baender.Length;j++){
       var b=h.pflege.baender[j];
       if(!b.Sichtbar)continue;
       if(b.offen&&!b.ZweitschnittMoeglich&&!b.Zweifach)continue;
       int enden=b.Zweifach?3:2;
       for(int k=0;k<enden;k++){
         var st=b.enden[k];float alt=vorn.weg;
         if(!st.An)continue;
         Flaeche(st.mesh,Matrix4x4.identity,"Band "+j);
         if(vorn.weg<alt)vorn.uv.x=b.Bandanteil(k,vorn.uv.x);
       }
    }
    return vorn;
 }
 public void Dispose(){Daten.Entferne(moment);}
}
}
