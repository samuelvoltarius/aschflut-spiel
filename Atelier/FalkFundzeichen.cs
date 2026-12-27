using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// An item-specific, small metal mark follows an actual armor vertex. The
// existing armor, its skin weights and materials are never changed.
public sealed class FalkFundzeichen:IDisposable {
 readonly Spielerin person;readonly FalkBild bild;GameObject objekt;Mesh netz;int serie=-2,muster=-1;
 public int Muster=>muster;public int AnkerIndex {get;private set;}=-1;public bool Sichtbar=>objekt&&objekt.activeSelf;
 public FalkFundzeichen(Spielerin person,FalkBild bild){this.person=person;this.bild=bild;}
 public void Anlegen(Fund a){
  int code=a?.schmuck??0;int neu=code>=1&&code<=9&&(code-1)%3==0?(code-1)/3:-1;int form=neu<0?-1:Ruestungsmuster.Von(a);
  if(neu==serie&&form==muster)return;Loeschen();serie=neu;muster=form;if(neu>=0)Bauen(neu,form);
 }
 void Bauen(int familie,int form){
  SkinnedMeshRenderer teil=null;foreach(var r in bild.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name.StartsWith("Satz_"+familie+"_0_",StringComparison.Ordinal)&&r.enabled){teil=r;break;}
  if(!teil||!teil.sharedMesh)return;Material material=null;foreach(var m in teil.sharedMaterials)if(m&&m.name.Contains("Eisen_")){material=m;break;}if(!material)return;
  var spine=bild.Gelenk("spine_03");if(!spine)return;var temp=new Mesh();
  try{
   teil.BakeMesh(temp);var v=temp.vertices;var normal=temp.normals;var gewichte=teil.sharedMesh.boneWeights;var bind=teil.sharedMesh.bindposes;var knochen=teil.bones;
   if(v.Length==0||normal.Length!=v.Length||gewichte.Length!=v.Length||bind.Length!=knochen.Length)return;
   var mat=Matrix4x4.TRS(teil.transform.position,teil.transform.rotation,Vector3.one);var vor=person.ort.TransformDirection(Vector3.forward).normalized;var rechts=person.ort.TransformDirection(Vector3.right).normalized;
   int index=-1;float beste=float.NegativeInfinity;for(int i=0;i<v.Length;i++){
    var pos=mat.MultiplyPoint3x4(v[i]);var d=pos-spine.position;float x=Vector3.Dot(d,rechts),y=d.y,z=Vector3.Dot(d,vor);
    if(Mathf.Abs(x-.05f)>.012f||Mathf.Abs(y)>.012f||z<.05f||z>.35f||Vector3.Dot(mat.MultiplyVector(normal[i]).normalized,vor)<.15f)continue;
    var w=gewichte[i];if(Mathf.Max(Mathf.Max(w.weight0,w.weight1),Mathf.Max(w.weight2,w.weight3))<.7f)continue;
    if(z>beste){beste=z;index=i;}
   }
   if(index<0)return;var bw=gewichte[index];var skin=new Matrix4x4();
   void Add(int bone,float w){if(w<=0||bone<0||bone>=knochen.Length||!knochen[bone])return;var x=knochen[bone].localToWorldMatrix*bind[bone];for(int i=0;i<4;i++)for(int j=0;j<4;j++)skin[i,j]+=x[i,j]*w;}
   Add(bw.boneIndex0,bw.weight0);Add(bw.boneIndex1,bw.weight1);Add(bw.boneIndex2,bw.weight2);Add(bw.boneIndex3,bw.weight3);
   if(Mathf.Abs(skin.determinant)<1e-12f)return;var inv=skin.inverse;var normalWelt=mat.MultiplyVector(normal[index]).normalized;var quer=Vector3.ProjectOnPlane(rechts,normalWelt).normalized;if(quer.sqrMagnitude<.5f)return;
   var hoch=Vector3.Cross(normalWelt,quer).normalized;if(Vector3.Dot(hoch,Vector3.up)<0)hoch=-hoch;var mitte=mat.MultiplyPoint3x4(v[index])+normalWelt*.006f;
   var vv=new List<Vector3>();var ix=new List<int>();var uv=new List<Vector2>();var farben=new List<Color>();var ww=new List<BoneWeight>();
   void Linie(float x0,float y0,float x1,float y1){var a=new Vector2(x0,y0);var b=new Vector2(x1,y1);var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*.002f;var ps=new[]{a-n,b-n,b+n,a+n};int start=vv.Count;
    foreach(var p in ps){vv.Add(inv.MultiplyPoint3x4(mitte+quer*p.x+hoch*p.y));uv.Add(p);farben.Add(Color.white);ww.Add(bw);}ix.Add(start);ix.Add(start+1);ix.Add(start+2);ix.Add(start);ix.Add(start+2);ix.Add(start+3);
   }
   switch(form){case 0:Linie(-.03f,-.007f,.03f,-.007f);Linie(-.03f,.007f,.03f,.007f);break;
    case 1:Linie(-.03f,.018f,0,-.018f);Linie(0,-.018f,.03f,.018f);break;
    case 2:Linie(0,.022f,.027f,0);Linie(.027f,0,0,-.022f);Linie(0,-.022f,-.027f,0);Linie(-.027f,0,0,.022f);break;
    default:Linie(-.018f,-.02f,-.018f,.02f);Linie(0,-.02f,0,.02f);Linie(.018f,-.02f,.018f,.02f);break;}
   netz=new Mesh{name="Fundzeichen Falk "+form};netz.SetVertices(vv);netz.SetTriangles(ix,0);netz.SetUVs(0,uv);netz.SetColors(farben);netz.boneWeights=ww.ToArray();netz.bindposes=bind;netz.RecalculateNormals();netz.RecalculateBounds();
   objekt=new GameObject("Fundzeichen Falk "+form);objekt.layer=teil.gameObject.layer;objekt.transform.SetParent(teil.transform,false);var ausgabe=objekt.AddComponent<SkinnedMeshRenderer>();ausgabe.sharedMesh=netz;ausgabe.bones=knochen;ausgabe.rootBone=teil.rootBone;ausgabe.sharedMaterial=material;var block=new MaterialPropertyBlock();block.SetColor("_Farbe",Daten.Farbe(0xD4A64A).linear);ausgabe.SetPropertyBlock(block);ausgabe.quality=SkinQuality.Bone4;ausgabe.localBounds=teil.localBounds;AnkerIndex=index;
  }finally{UnityEngine.Object.Destroy(temp);}
 }
 void Loeschen(){if(objekt){objekt.SetActive(false);UnityEngine.Object.Destroy(objekt);}if(netz)UnityEngine.Object.Destroy(netz);objekt=null;netz=null;AnkerIndex=-1;}
 public void Dispose(){Loeschen();serie=-2;muster=-1;}
}
}
