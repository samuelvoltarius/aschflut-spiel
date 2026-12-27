using System;
using UnityEngine;
namespace Aschflut {
// Three small raised marks follow the exact skin weights of a real armor vertex.
// This owns only its overlays and never edits the imported armor or its materials.
public sealed class FalkRangzeichen:IDisposable {
 readonly Spielerin person;readonly FalkBild bild;readonly FalkFundzeichen fundzeichen;public FalkFundzeichen Fundzeichen=>fundzeichen;readonly GameObject[] zeichen=new GameObject[3];readonly Mesh[] netze=new Mesh[3];
 int serie=-2,rang=-1;bool versucht;public int AnkerIndex {get;private set;}=-1;public int Sichtbar {get{int n=0;foreach(var o in zeichen)if(o&&o.activeSelf)n++;return n;}}
 public FalkRangzeichen(Spielerin person,FalkBild bild){this.person=person??throw new ArgumentNullException(nameof(person));this.bild=bild??throw new ArgumentNullException(nameof(bild));fundzeichen=new FalkFundzeichen(person,bild);}
 public void Anlegen(Fund a){
  // Weltprobe 0.9.2 · Fundmotiv pausiert, bis die Flächenbindung in Bewegung stimmt.
  int code=a?.schmuck??0;int neu=code>=1&&code<=9&&(code-1)%3==0?(code-1)/3:-1;int stufe=neu<0?0:Mathf.Clamp(a.up,0,3);
  if(neu!=serie){Loeschen();serie=neu;rang=-1;versucht=false;}
  if(neu>=0&&stufe>0&&!versucht){versucht=true;Aufbauen(neu);}
  rang=stufe;for(int i=0;i<3;i++)if(zeichen[i]&&zeichen[i].activeSelf!=(i<stufe))zeichen[i].SetActive(i<stufe);
 }
 void Aufbauen(int familie){
  SkinnedMeshRenderer teil=null;foreach(var r in bild.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name.StartsWith("Satz_"+familie+"_0_",StringComparison.Ordinal)&&r.enabled){teil=r;break;}
  if(!teil||!teil.sharedMesh)return;var materialien=teil.sharedMaterials;Material material=null;foreach(var m in materialien)if(m&&m.name.Contains("Eisen_")){material=m;break;}if(!material)return;
  var spine=bild.Gelenk("spine_03");if(!spine)return;var mesh=new Mesh();
  try{
   teil.BakeMesh(mesh);var v=mesh.vertices;var normal=mesh.normals;var gewicht=teil.sharedMesh.boneWeights;var bind=teil.sharedMesh.bindposes;var knochen=teil.bones;
   if(v.Length==0||normal.Length!=v.Length||gewicht.Length!=v.Length||bind.Length!=knochen.Length)return;
   var mat=Matrix4x4.TRS(teil.transform.position,teil.transform.rotation,Vector3.one);var vor=person.ort.TransformDirection(Vector3.forward).normalized;var rechts=person.ort.TransformDirection(Vector3.right).normalized;
   int index=-1;float beste=float.NegativeInfinity;for(int i=0;i<v.Length;i++){
    var pos=mat.MultiplyPoint3x4(v[i]);var d=pos-spine.position;float x=Vector3.Dot(d,rechts),y=d.y,z=Vector3.Dot(d,vor);
    if(Mathf.Abs(x+.1f)>.012f||Mathf.Abs(y)>.012f||z<.05f||z>.35f)continue;var n=mat.MultiplyVector(normal[i]).normalized;if(Vector3.Dot(n,vor)<.15f)continue;
    var w=gewicht[i];float max=Mathf.Max(Mathf.Max(w.weight0,w.weight1),Mathf.Max(w.weight2,w.weight3));if(max<.7f)continue;
    if(z>beste){beste=z;index=i;}
   }
   if(index<0)return;var bw=gewicht[index];var skin=new Matrix4x4();
   void Add(int bone,float gewicht0){if(gewicht0<=0||bone<0||bone>=knochen.Length||!knochen[bone])return;var x=knochen[bone].localToWorldMatrix*bind[bone];for(int rr=0;rr<4;rr++)for(int cc=0;cc<4;cc++)skin[rr,cc]+=x[rr,cc]*gewicht0;}
   Add(bw.boneIndex0,bw.weight0);Add(bw.boneIndex1,bw.weight1);Add(bw.boneIndex2,bw.weight2);Add(bw.boneIndex3,bw.weight3);
   if(Mathf.Abs(skin.determinant)<1e-12f)return;var inv=skin.inverse;var mitte=mat.MultiplyPoint3x4(v[index]);var nrm=mat.MultiplyVector(normal[index]).normalized;
   var quer=Vector3.ProjectOnPlane(rechts,nrm).normalized;if(quer.sqrMagnitude<.5f)return;var hoch=Vector3.Cross(nrm,quer).normalized;if(Vector3.Dot(hoch,Vector3.up)<0)hoch=-hoch;
   for(int i=0;i<3;i++){
    var z=new GameObject("Rangzeichen Falk "+(i+1));z.layer=teil.gameObject.layer;z.transform.SetParent(teil.transform,false);zeichen[i]=z;
    var netz=new Mesh{name="Rangzeichen "+(i+1)};netze[i]=netz;var center=mitte+nrm*.003f+hoch*((i-1)*.012f);
    var vv=new Vector3[4];vv[0]=inv.MultiplyPoint3x4(center-quer*.017f-hoch*.003f);vv[1]=inv.MultiplyPoint3x4(center+quer*.017f-hoch*.003f);vv[2]=inv.MultiplyPoint3x4(center+quer*.017f+hoch*.003f);vv[3]=inv.MultiplyPoint3x4(center-quer*.017f+hoch*.003f);
    netz.vertices=vv;netz.triangles=new[]{0,1,2,0,2,3};netz.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};netz.colors=new[]{Color.white,Color.white,Color.white,Color.white};netz.boneWeights=new[]{bw,bw,bw,bw};netz.bindposes=bind;netz.RecalculateNormals();netz.RecalculateBounds();
    var ausgabe=z.AddComponent<SkinnedMeshRenderer>();ausgabe.sharedMesh=netz;ausgabe.bones=knochen;ausgabe.rootBone=teil.rootBone;ausgabe.sharedMaterial=material;var farbe=new MaterialPropertyBlock();farbe.SetColor("_Farbe",Daten.Farbe(0xD4A64A).linear);ausgabe.SetPropertyBlock(farbe);ausgabe.quality=SkinQuality.Bone4;ausgabe.updateWhenOffscreen=false;ausgabe.localBounds=teil.localBounds;
   }
   AnkerIndex=index;
  }finally{UnityEngine.Object.Destroy(mesh);}
 }
 void Loeschen(){for(int i=0;i<3;i++){if(zeichen[i]){zeichen[i].SetActive(false);UnityEngine.Object.Destroy(zeichen[i]);}if(netze[i])UnityEngine.Object.Destroy(netze[i]);zeichen[i]=null;netze[i]=null;}AnkerIndex=-1;}
 public void Dispose(){fundzeichen.Dispose();Loeschen();serie=-2;rang=-1;}
}
}
