using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Z83: Beil des Zimmerers und der Balken, an dem er arbeitet. Eigene Netze, Schneide zeigt nach +Z, Stiel entlang +Y.
public sealed partial class BerufsWerkzeug {
 readonly List<Object> eigen=new List<Object>();
 const int BeilRand=18;
 void Beil(){
  holz.SetVector("_Dye",new Vector4(.36f,.21f,.10f,1));holz.SetVector("_Param",new Vector4(0,.62f,0,0));metall.SetVector("_Param",new Vector4(.72f,.46f,0,0));
  var blank=Stoff("Geschliffene Beilschneide",new Color(.70f,.73f,.73f));blank.SetVector("_Param",new Vector4(.80f,.22f,0,0));eigen.Add(blank);
  var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>(),new List<int>()};
  void Ring(System.Func<float,Vector3> f,int stoff,bool neu){
   int a=v.Count;for(int i=0;i<BeilRand;i++)v.Add(f(i*2*Mathf.PI/BeilRand));if(neu)return;
   for(int i=0;i<BeilRand;i++){int p=a+i,q=a+(i+1)%BeilRand;var l=t[stoff];l.Add(p-BeilRand);l.Add(p);l.Add(q-BeilRand);l.Add(q-BeilRand);l.Add(p);l.Add(q);}
  }
  void Deckel(int stoff,bool unten){int a=v.Count-BeilRand;Vector3 m=Vector3.zero;for(int i=0;i<BeilRand;i++)m+=v[a+i];v.Add(m/BeilRand);int c=v.Count-1;for(int i=0;i<BeilRand;i++){int q=a+(i+1)%BeilRand;t[stoff].Add(c);t[stoff].Add(unten?q:a+i);t[stoff].Add(unten?a+i:q);}}
  // Leicht geschwungener ovaler Stiel mit Knauf.
  float Bug(float y)=>.014f*Mathf.Sin((y+.36f)*4.1f);
  void Stiel(float y,float rx,float rz,bool neu=false)=>Ring(w=>new Vector3(rx*Mathf.Cos(w),y,Bug(y)+rz*Mathf.Sin(w)),0,neu);
  Stiel(-.372f,.010f,.012f,true);Deckel(0,true);
  Stiel(-.372f,.010f,.012f,true);Stiel(-.366f,.019f,.027f);Stiel(-.345f,.020f,.029f);Stiel(-.312f,.016f,.022f);
  for(int i=0;i<=9;i++)Stiel(-.28f+.062f*i,.0155f,.0205f);
  Stiel(.372f,.0135f,.0195f);Deckel(0,false);
  // Kopf: Ringe entlang +Z vom Nacken über die Wangen zur breiten Schneide. h = halbe Höhe, d = halbe Dicke.
  void Kopf(float z,float y,float h,float d,int stoff,bool neu=false,float bogen=0)=>Ring(w=>{
   float c=Mathf.Cos(w),s=Mathf.Sin(w);float px=Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.55f)*d,py=Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.55f)*h;
   return new Vector3(px,y+py,z-bogen*(py/h)*(py/h));},stoff,neu);
  float zs=Bug(.31f);
  Kopf(zs-.040f,.31f,.026f,.019f,1,true);Deckel(1,false);Kopf(zs-.040f,.31f,.026f,.019f,1,true);
  Kopf(zs-.034f,.31f,.030f,.023f,1);Kopf(zs-.012f,.31f,.031f,.027f,1);Kopf(zs+.014f,.31f,.030f,.026f,1);Kopf(zs+.036f,.308f,.029f,.017f,1);
  Kopf(zs+.066f,.302f,.040f,.0105f,1);Kopf(zs+.096f,.290f,.062f,.0072f,1);Kopf(zs+.122f,.281f,.079f,.0052f,1,false,.008f);
  Kopf(zs+.124f,.281f,.080f,.0050f,2,false,.009f);Kopf(zs+.142f,.279f,.086f,.0007f,2,false,.013f);
  Netz("Zimmererbeil",v,t,new[]{holz,metall,blank},Ort);
  // Eisenkeil im Auge
  Wuerfel(new Vector3(0,.374f,zs),new Vector3(.006f,.006f,.030f),Quaternion.identity,metall);
 }
 Transform Netz(string name,List<Vector3> v,List<int>[] t,Material[] stoffe,Transform eltern){
  var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,v.ConvertAll(p=>new Vector2(p.x+p.z,p.y)));m.subMeshCount=t.Length;for(int i=0;i<t.Length;i++)m.SetTriangles(t[i],i,false);
  m.RecalculateNormals();m.RecalculateBounds();eigen.Add(m);var o=new GameObject(name){layer=28};o.transform.SetParent(eltern,false);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterials=stoffe;return o.transform;
 }
 // ---- Balken auf zwei Böcken. Links schon behauen, rechts noch rund; die Grenze wandert mit dem Baufortschritt.
 GameObject balken;Transform rund,kantig,span;
 public void Werkstueck(Vector3 ort,Quaternion q,float anteil){
  if(!balken){
   balken=new GameObject("Zimmererbalken"){layer=28};eigen.Add(balken);
   var rinde=Stoff("Rundholz",new Color(.20f,.125f,.075f));var hell=Stoff("Behauenes Holz",new Color(.55f,.37f,.20f));foreach(var m in new[]{rinde,hell}){m.SetVector("_Param",new Vector4(0,.78f,0,0));eigen.Add(m);}
   Transform Stueck(string name,PrimitiveType typ,Vector3 p,Vector3 g,Quaternion d,Material s,Transform e){var o=GameObject.CreatePrimitive(typ);o.name=name;o.layer=28;o.transform.SetParent(e,false);o.transform.localPosition=p;o.transform.localRotation=d;o.transform.localScale=g;var k=o.GetComponent<Collider>();if(k)Object.Destroy(k);o.GetComponent<Renderer>().sharedMaterial=s;return o.transform;}
   for(int s=-1;s<=1;s+=2){
    for(int k=-1;k<=1;k+=2)Stueck("Bockbein",PrimitiveType.Cube,new Vector3(s*.58f,.29f,k*.13f),new Vector3(.055f,.66f,.055f),Quaternion.Euler(k*-22,0,0),hell,balken.transform);
    Stueck("Bockholm",PrimitiveType.Cube,new Vector3(s*.58f,.56f,0),new Vector3(.07f,.06f,.30f),Quaternion.identity,hell,balken.transform);
   }
   rund=Stueck("Rundholz",PrimitiveType.Cylinder,Vector3.zero,Vector3.one,Quaternion.Euler(0,0,90),rinde,balken.transform);
   kantig=Stueck("Kantholz",PrimitiveType.Cube,Vector3.zero,Vector3.one,Quaternion.identity,hell,balken.transform);
   span=new GameObject("Späne"){layer=28}.transform;span.SetParent(balken.transform,false);
   for(int i=0;i<22;i++){float a=i*2.4f,r=.12f+.023f*i;Stueck("Span",PrimitiveType.Cube,new Vector3(r*Mathf.Cos(a),.012f,.10f+r*.6f*Mathf.Sin(a)),new Vector3(.05f+.02f*Mathf.Sin(i*5f),.006f,.022f),Quaternion.Euler(9*Mathf.Sin(i*3f),i*47,0),hell,span);}
  }
  const float lang=1.7f;float x=Mathf.Clamp(anteil,.03f,.97f)*lang;
  balken.SetActive(true);balken.transform.SetPositionAndRotation(ort,q);
  kantig.localPosition=new Vector3(-lang*.5f+x*.5f,.685f,0);kantig.localScale=new Vector3(x,.17f,.17f);
  rund.localPosition=new Vector3(-lang*.5f+x+(lang-x)*.5f,.70f,0);rund.localScale=new Vector3(.225f,(lang-x)*.5f,.225f);
  for(int i=0;i<span.childCount;i++)span.GetChild(i).gameObject.SetActive(i<anteil*span.childCount+1);
 }
 public void Sichtbar(bool an){objekt.SetActive(an);if(balken&&!an)balken.SetActive(false);}
 void EigenesWeg(){foreach(var o in eigen)if(o)Object.Destroy(o);eigen.Clear();}
}
}
