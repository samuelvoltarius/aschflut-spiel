using System;
using UnityEngine;
namespace Aschflut {
// Langer Bart, vor allem für Zwerge: das vorhandene Bartnetz wird einmal mit den gesetzten Kopfformen gebacken
// und unterhalb des Mundes in drei Zöpfe ausgezogen. Er hängt wie das Original nur am Kopfgelenk.
internal static class Langbart {
 const int Lagen=3;
 // Zwei weitere Lagen dahinter geben dem Bart Fülle; oben am Mund liegen alle Lagen aufeinander.
 static void Fuelle(Mesh netz,SkinnedMeshRenderer r,Matrix4x4 rahmen,Transform kopf){
  var hin=rahmen.inverse*kopf.localToWorldMatrix;var her=hin.inverse;var teile=new CombineInstance[Lagen*netz.subMeshCount];var kopien=new Mesh[Lagen];
  for(int l=0;l<Lagen;l++){
   var m=kopien[l]=UnityEngine.Object.Instantiate(netz);var p=m.vertices;
   if(l>0)for(int i=0;i<p.Length;i++){var a=hin.MultiplyPoint3x4(p[i]);float s=Mathf.InverseLerp(-.075f,-.12f,a.y);a.x=a.x*(1-.10f*l*s)+(l==1?.0035f:-.0035f)*s;a.y+=.012f*l*s;a.z-=.009f*l*s;p[i]=her.MultiplyPoint3x4(a);}
   m.vertices=p;for(int j=0;j<netz.subMeshCount;j++)teile[l*netz.subMeshCount+j]=new CombineInstance{mesh=m,subMeshIndex=j,transform=Matrix4x4.identity};
  }
  netz.Clear();netz.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;netz.CombineMeshes(teile,false,false);foreach(var m in kopien)UnityEngine.Object.Destroy(m);
 }
 // rahmen: Kopfgelenk in der Welt (Skelett.Kopf und KopfQ), Maße wie in tools/charakter/kopfpunkte.py.
 public static GameObject Baue(SkinnedMeshRenderer r,Matrix4x4 rahmen,Transform kopf,out Mesh netz){
  netz=new Mesh();r.BakeMesh(netz,true);
  var welt=r.transform.localToWorldMatrix;var hin=rahmen.inverse*welt;var ziel=kopf.worldToLocalMatrix*rahmen;
  var p=netz.vertices;if(p.Length==0)throw new InvalidOperationException("Bartnetz ist leer");
  const float ab=-.068f,lang=.135f;float unten=0;var q=new Vector3[p.Length];
  for(int i=0;i<p.Length;i++){q[i]=hin.MultiplyPoint3x4(p[i]);unten=Mathf.Min(unten,q[i].y);}
  for(int i=0;i<p.Length;i++){
   var a=q[i];float t=Mathf.InverseLerp(ab,unten,a.y);
   if(t>0){
    float s=t*t*(3-2*t),x=Mathf.Abs(a.x);
    // Mitte am längsten, Seiten kürzer; nach unten schmal und leicht nach vorn, damit er vor der Brust liegt.
    float laenge=lang*(1-.38f*Mathf.InverseLerp(.012f,.06f,x));
    a.y-=laenge*Mathf.Pow(t,1.25f);a.x*=Mathf.Lerp(1,.86f+.06f*Mathf.Sin(t*9.5f),s);a.z+=.050f*s*Mathf.InverseLerp(.03f,.10f,a.z)+.004f*Mathf.Sin(t*8);
   }
   p[i]=ziel.MultiplyPoint3x4(a);
  }
  netz.vertices=p;Fuelle(netz,r,rahmen,kopf);netz.RecalculateNormals();netz.RecalculateTangents();netz.RecalculateBounds();netz.name="Langbart";
  var o=new GameObject("Langbart"){layer=r.gameObject.layer};o.transform.SetParent(kopf,false);
  o.AddComponent<MeshFilter>().sharedMesh=netz;var bild=o.AddComponent<MeshRenderer>();
  var stoffe=new Material[r.sharedMaterials.Length*Lagen];for(int i=0;i<stoffe.Length;i++)stoffe[i]=r.sharedMaterials[i%r.sharedMaterials.Length];
  bild.sharedMaterials=stoffe;bild.shadowCastingMode=r.shadowCastingMode;bild.receiveShadows=r.receiveShadows;return o;
 }
}
}
