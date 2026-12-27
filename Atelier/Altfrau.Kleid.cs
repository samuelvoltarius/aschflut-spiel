using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Kleidung der älteren Frau aus dem vorhandenen Gastgewand: Kleid, Schürze, Schultertuch, Kopftuch, Handschuhe.
// Rüstung, Kranz, Laterne und Umhang bleiben weg. Jedes Teil ist ein eigenes Netz mit eigenem Stoff und Wind.
internal sealed partial class Altfrau {
 readonly Windform wind=new Windform();
 static readonly Vector3 Schaedel=new Vector3(0,1.712f,.006f);
 // Die weite Kapuze legt sich an den Kopf. Von den Falten bleibt ein Rest stehen.
 static Vector3 Kopftuch(Vector3 q){
  var d=q-Schaedel;float w=SmoothStep(0,1,InverseLerp(1.545f,1.625f,q.y));
  
  // Der vordere Rand rutscht in die Stirn und an die Wangen.
  float rand=SmoothStep(0,1,InverseLerp(.02f,.10f,q.z))*w;d.y-=.040f*rand*Clamp01(d.y/.06f);d.x*=1-.10f*rand*Clamp01(1-Abs(d.y)/.09f);d.z+=.012f*rand;var e=d.normalized;float rx=.0835f,ry=d.y>0?.123f:.128f,rz=d.z>0?.112f:.104f;float r=1/Sqrt(e.x*e.x/(rx*rx)+e.y*e.y/(ry*ry)+e.z*e.z/(rz*rz))+.0085f;
  float eng=Lerp(d.magnitude,r,.86f);var p=Schaedel+e*eng;
  // Unter dem Kinn an den Hals, darunter läuft das Tuch auf die Schultern aus.
  var hals=new Vector3(q.x*.62f,q.y,(q.z+.01f)*.72f-.004f);return Vector3.Lerp(hals,p,w);
 }
 // Das Tuch dreht mit dem Kopf. Erst am Hals übernehmen die alten Gelenke.
 static BoneWeight AmKopf(BoneWeight b,float k,int kopf){
  var e=new[]{(b.boneIndex0,b.weight0),(b.boneIndex1,b.weight1),(b.boneIndex2,b.weight2),(b.boneIndex3,b.weight3)};float am=0,rest=0;
  for(int i=0;i<4;i++)if(e[i].Item1==kopf){am+=e[i].Item2;e[i].Item2=0;}Array.Sort(e,(x,y)=>y.Item2.CompareTo(x.Item2));for(int i=0;i<3;i++)rest+=e[i].Item2;
  am=Lerp(rest>0?am/(am+rest):1,1,k);float s=rest>0?(1-am)/rest:0;if(rest<=0)am=1;
  return new BoneWeight{boneIndex0=kopf,weight0=am,boneIndex1=e[0].Item1,weight1=e[0].Item2*s,boneIndex2=e[1].Item1,weight2=e[1].Item2*s,boneIndex3=e[2].Item1,weight3=e[2].Item2*s};
 }
 int Farbe(Func<Dorfperson,Color> von,int sonst){if(gast.person==null)return sonst;Color32 c=von(gast.person);return c.r<<16|c.g<<8|c.b;}
 partial void Kleiden(){
  string bild=Path.Combine(Application.streamingAssetsPath,"Menschen","Alte-Haut.jpg");
  if(File.Exists(bild)){var t=new Texture2D(2,2,TextureFormat.RGB24,true,false){name="Alte Haut",wrapMode=TextureWrapMode.Clamp};if(t.LoadImage(File.ReadAllBytes(bild),false)){gast.Teint(t);eigen.Add(t);}}
  if(gast.haar!=null)gast.haar.pruefmaske=0;
  var alt=hof.mantel;var m=alt.sharedMesh;var p=m.vertices;var n=m.normals;var uv=m.uv;var marke=m.uv3;var w=m.boneWeights;var tri=m.triangles;var bind=m.bindposes;
  int kopf=hof.r.mass.nr["head"];
  bool[] verdeckt=null;
  void Stueck(string name,int farbe,Func<int,bool> dazu,Func<Vector3,Vector3> form,Func<Vector3,float> weht,float hub,float welle,float ab=-9){
   var neu=new int[p.Length];Array.Fill(neu,-1);var ids=new List<int>();var t=new List<int>();
   for(int i=0;i<tri.Length;i+=3){
    int a=tri[i],b=tri[i+1],c=tri[i+2];if(!dazu(RoundToInt(marke[a].x)))continue;
    if(w[a].boneIndex0>=108||p[a].y<ab||name=="Kleid"&&verdeckt[a]&&verdeckt[b]&&verdeckt[c])continue;foreach(int k in new[]{a,b,c}){if(neu[k]<0){neu[k]=ids.Count;ids.Add(k);}t.Add(neu[k]);}
   }
   if(ids.Count==0)return;int z=ids.Count;var v=new Vector3[z];var nn=new Vector3[z];var u0=new Vector2[z];var u1=new Vector2[z];var u2=new Vector2[z];var g=new BoneWeight[z];
   for(int i=0;i<z;i++){int k=ids[i];v[i]=form!=null?form(p[k]):p[k];nn[i]=n[k];u0[i]=uv[k];u1[i]=new Vector2(p[k].x,p[k].y);u2[i]=new Vector2(p[k].z,0);g[i]=name=="Kopftuch"?AmKopf(w[k],SmoothStep(0,1,InverseLerp(1.50f,1.60f,p[k].y)),kopf):w[k];}
   var x=new Mesh{name="Alte · "+name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};x.vertices=v;x.normals=nn;if(name=="Kopftuch")Faden(v,out u1,out u2);x.uv=u0;x.uv2=u1;x.uv3=u2;x.boneWeights=g;x.bindposes=bind;x.SetTriangles(t,0);if(form!=null&&name!="Kleid")x.RecalculateNormals();x.RecalculateBounds();
   var o=new GameObject(x.name){layer=28};o.transform.SetParent(alt.transform.parent,false);var r=o.AddComponent<SkinnedMeshRenderer>();
   var s=new Material(Daten.Effekt("Figur")){name=x.name};s.SetInt("_Art",54);s.SetFloat("_EigenerHalt",1);s.SetColor("_Farbe",Daten.Farbe(farbe).linear);
   r.sharedMesh=x;r.sharedMaterial=s;r.bones=alt.bones;r.rootBone=alt.rootBone;r.quality=SkinQuality.Bone4;r.updateWhenOffscreen=true;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
   eigen.Add(o);eigen.Add(x);eigen.Add(s);if(weht!=null)wind.Dazu(r,Matrix4x4.identity,weht,hub,welle);if(name=="Kleid"||name=="Schürze")Raffbar(r);
  }
  float Unten(float y,float oben,float unten)=>SmoothStep(0,1,InverseLerp(oben,unten,y));
  verdeckt=Schultertuch(p,marke,w,tri,bind);
  Stueck("Kleid",Farbe(wer=>wer.stoff,0x3F4C5C),a=>a==0,Flach,q=>Abs(q.x)>.42f&&q.y>.8f?0:Unten(q.y,.95f,.05f),.050f,3);
  Stueck("Schürze",Farbe(wer=>wer.zweit,0xB9A98C),a=>a==12,null,q=>Unten(q.y,1.0f,.15f),.055f,2);
  Stueck("Kragen",0x8F8674,a=>a==3,null,null,0,0,1.42f);
  Haube();Schuhe();
  Stueck("Kopftuch",Tuchfarbe,a=>a==7||a==16,Kopftuch,q=>.5f*Unten(q.y,1.60f,1.46f),.03f,4);
  Stueck("Handschuhe",Farbe(wer=>wer.leder,0x4A3A30),a=>a==6,null,null,0,0);
  alt.enabled=false;
 }
 partial void Stoff(float dt){wind.Tick(t,Wind,gehen*(.35f+.65f*Regung.flucht),.5f);Raffen();}
}
}
