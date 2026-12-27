using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Visual bridge only. Construction is transactional: no existing renderer is
// touched unless the independent model and its reference rig validate.
public sealed class FalkBild:IDisposable {
 readonly Spielerin quelle;readonly GameObject root;readonly VierteFigurRig rig;readonly FalkMaterial material;
 public FalkBlick Augen {get; private set;}
 readonly List<Renderer> altansicht=new List<Renderer>();
 static bool IstWaffe(Transform t,Transform spieler){
  while(t&&t!=spieler){string n=t.name;if(n.StartsWith("Zeichen-",StringComparison.Ordinal)||n.StartsWith("Haltegurt ",StringComparison.Ordinal)||n.StartsWith("Schlaufe ",StringComparison.Ordinal))return true;t=t.parent;}return false;
 }
 // Only renderers already belonging to the original performer are captured;
 // later Falk armor may be attached anywhere under the shared movement root.
 public void VerbergeAltansicht(){quelle.Verborgen(true);foreach(var r in altansicht)if(r)r.enabled=false;}
 public float ReferenzAbweichung=>rig.MaxBindAbweichung;
 public Transform Gelenk(string name)=>rig.Gelenk(name);
 public bool Vorhanden=>root!=null;
 public GameObject Darstellung=>root;
 public SkinnedMeshRenderer Gewand {get; private set;}
 public static bool Verfuegbar(out string grund){
  grund=null;var prefab=Resources.Load<GameObject>("Besetzung/VierteFigur");
  if(!prefab){grund="Die vierte Figur ist in diesem Bau noch nicht verfügbar.";return false;}
  var test=new GameObject("VierteFigur_Importtest");
  try {
   var model=UnityEngine.Object.Instantiate(prefab,test.transform);
   foreach(var a in model.GetComponentsInChildren<Animator>(true))a.enabled=false;
   new VierteFigurRig(test.transform,Mass.Lade(1));
   SkinnedMeshRenderer gewand=null;foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Wams_Hose_Stiefel")gewand=r;
   if(!gewand)throw new InvalidOperationException("Gewandnetz fehlt");
   var m=new Mesh();try{gewand.BakeMesh(m);if(m.vertexCount==0||m.uv2.Length!=m.vertexCount||m.uv3.Length!=m.vertexCount||m.triangles.Length==0)throw new InvalidOperationException("Gewand-Ruhekoordinaten fehlen");}finally{UnityEngine.Object.Destroy(m);}
   return true;
  }catch(Exception e){grund="Das Figurenrig ist noch nicht freigegeben: "+e.Message;return false;}
  finally{UnityEngine.Object.Destroy(test);}
 }

 public FalkBild(Spielerin held){
  quelle=held??throw new ArgumentNullException(nameof(held));held.formMann=true;
  var prefab=Resources.Load<GameObject>("Besetzung/VierteFigur");
  if(!prefab)throw new InvalidOperationException("Vierte Figur fehlt im Prüfbau");
  foreach(var r in held.ort.GetComponentsInChildren<Renderer>(true))if(r&&!IstWaffe(r.transform,held.ort))altansicht.Add(r);
  root=new GameObject("Falk · eigene Gestalt");root.transform.SetParent(held.ort,false);
  try {
   var model=UnityEngine.Object.Instantiate(prefab,root.transform);
   foreach(var a in model.GetComponentsInChildren<Animator>(true))a.enabled=false;
   rig=new VierteFigurRig(root.transform,Mass.Lade(1));
   material=new FalkMaterial(model);
   Augen=new FalkBlick(model);
   foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Wams_Hose_Stiefel")Gewand=r;
   if(!Gewand)throw new InvalidOperationException("Gewichtetes Falk-Gewand fehlt");
   foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){r.updateWhenOffscreen=true;r.quality=SkinQuality.Bone4;}
   if(held.zeichen!=null)held.zeichen.gurtAuftrag=.016f;
  }catch{UnityEngine.Object.Destroy(root);throw;}
 }
 public int Kopf{get;private set;}=3;
 public void Profil(int nr){
  if(nr<3||nr>5)throw new ArgumentOutOfRangeException(nameof(nr));
  int j=0,b=0;
  foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   if(r.name=="Haar_Kinnbart")r.enabled=nr!=4;
   var m=r.sharedMesh;if(!m)continue;
   for(int i=0;i<m.blendShapeCount;i++){
    string n=m.GetBlendShapeName(i);
    if(n=="Jorin"||n.EndsWith(".Jorin",StringComparison.Ordinal)){r.SetBlendShapeWeight(i,nr==4?100f:0);j++;}
    if(n=="Bram"||n.EndsWith(".Bram",StringComparison.Ordinal)){r.SetBlendShapeWeight(i,nr==5?100f:0);b++;}
   }
  }
  if(nr!=3&&(j!=7||b!=7))throw new InvalidOperationException("Profil fehlt im Modell "+j+" / "+b);
  Augen.Laechle(0f);material.Profil(nr);Kopf=nr;root.name=Reisegesicht.Name(nr)+" · eigene Gestalt";
 }
 public void Zunft(Zunftstand z)=>material.Zunft(z);
 public void Gestalten(Eigenfigur g){quelle.form?.Setze(g,true);material.Profil(Kopf);rig.Folge(quelle.rig);quelle.Zierde(rig.Gelenk("head"));
  if(g==null||g.Leer){if(eigen){material.Eigen(new Eigenfigur());material.Bartansatz(false);if(langbart)langbart.SetActive(false);foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Haar_Kinnbart")r.enabled=Kopf!=4;eigen=false;}return;}
  eigen=true;
  if(g.haar>0)material.Haar(g.Haarfarbe(default));material.Eigen(g);
  // Vorlage: Zwerge tragen den langen Bart, die anderen den ihres Kopfes.
  int bart=g.bart==0?g.volk==1?3:Kopf!=4?2:1:g.bart;material.Bartansatz(bart>1&&g.haar>0);
  foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name=="Haar_Kinnbart"){
   r.enabled=bart==2;if(bart!=3){if(langbart)langbart.SetActive(false);continue;}
   if(!langbart||langbartKopf!=Kopf){
    LangbartWeg();rig.Folge(quelle.rig);langbartKopf=Kopf;
    langbart=Langbart.Baue(r,Matrix4x4.TRS(quelle.rig.Kopf,quelle.rig.KopfQ,Vector3.one*quelle.ort.lossyScale.y),rig.Gelenk("head"),out langbartNetz);
   }
   langbart.SetActive(true);
  }
 }
 int muster;bool eigen;GameObject langbart;Mesh langbartNetz;int langbartKopf;
 internal void LangbartWeg(){if(langbart)UnityEngine.Object.Destroy(langbart);if(langbartNetz)UnityEngine.Object.Destroy(langbartNetz);langbart=null;langbartNetz=null;}
 public void Tick(){
  rig.Folge(quelle.rig);Augen.Tick(Time.time);if(muster!=quelle.startmuster)material.Startstoff(muster=quelle.startmuster);
  Augen.Laechle(root&&root.activeInHierarchy?quelle.rig.formen[1]:0f);
  VerbergeAltansicht();
 }
 public void Dispose(){quelle.Verborgen(false);quelle.formMann=false;LangbartWeg();Augen?.Laechle(0f);material?.Dispose();if(root)UnityEngine.Object.Destroy(root);}
}
}
