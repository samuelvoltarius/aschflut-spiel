using System;
using UnityEngine;
namespace Aschflut {
// Visual adjuncts for the real Hofstaat skeleton. These are deliberately
// labelled overlays, not a claim that the player's cloth mesh was retargeted.
public sealed class NpcKleidSicht:IDisposable {
 readonly Hofstaat hof;
 readonly GameObject[] root=new GameObject[3];
 readonly Material[] stoff=new Material[3];
 readonly int[] ids=new int[3];
 public NpcKleidSicht(Hofstaat hof){this.hof=hof??throw new ArgumentNullException(nameof(hof));}
 public int SichtId(int slot)=>slot>=0&&slot<3?ids[slot]:0;
 public void Aktualisiere(NpcKleidung n){
  for(int slot=0;slot<3;slot++){
   Fund a=n?.Stueck(slot);int id=a?.id??0;
   if(ids[slot]==id)continue;Loesche(slot);ids[slot]=id;if(a==null)continue;
   var m=new Material(Daten.Effekt("Kammer")){name="Feldkraft · "+a.name};
   int farb=a.schmuck>0?((a.schmuck-1)/3==0?0x654643:(a.schmuck-1)/3==1?0x6097ab:0x916a3e):(a.set==0?0x654643:a.set==1?0x48677f:a.set==2?0x6097ab:0x916a3e);
   m.SetVector("_Dye",Daten.Farbe(farb).linear);m.SetVector("_Param",new Vector4(.6f,.5f,0,0));stoff[slot]=m;
   var g=new GameObject("Feldkraft · "+a.name);g.layer=28;root[slot]=g;
   if(slot==0)Teil(g.transform,"spine_03",PrimitiveType.Cube,new Vector3(0,0,.12f),new Vector3(.30f,.13f,.06f),m);
   if(slot==1){Teil(g.transform,"lowerarm_l",PrimitiveType.Cylinder,new Vector3(0,-.12f,0),new Vector3(.10f,.045f,.10f),m);Teil(g.transform,"lowerarm_r",PrimitiveType.Cylinder,new Vector3(0,-.12f,0),new Vector3(.10f,.045f,.10f),m);}
   if(slot==2){Teil(g.transform,"foot_l",PrimitiveType.Cube,new Vector3(0,0,.04f),new Vector3(.09f,.07f,.17f),m);Teil(g.transform,"foot_r",PrimitiveType.Cube,new Vector3(0,0,.04f),new Vector3(.09f,.07f,.17f),m);}
  }
 }
 void Teil(Transform sammler,string knochen,PrimitiveType typ,Vector3 position,Vector3 groesse,Material mat){
  if(!hof.r.mass.nr.TryGetValue(knochen,out int id))return;
  var o=GameObject.CreatePrimitive(typ);o.name="Getragen · "+knochen;o.layer=28;
  o.transform.SetParent(hof.r.gelenke[id],false);o.transform.localPosition=position;o.transform.localScale=groesse;
  var collider=o.GetComponent<Collider>();if(collider){collider.enabled=false;UnityEngine.Object.Destroy(collider);}
  o.GetComponent<Renderer>().sharedMaterial=mat;
  // Ownership anchor used only to dispose the separately bone-parented part.
  var link=sammler.gameObject.AddComponent<NpcKleidTeil>();link.teil=o;
 }
 void Loesche(int i){if(root[i])UnityEngine.Object.Destroy(root[i]);if(stoff[i])UnityEngine.Object.Destroy(stoff[i]);root[i]=null;stoff[i]=null;ids[i]=0;}
 public void Dispose(){for(int i=0;i<3;i++)Loesche(i);}
}
public sealed class NpcKleidTeil:MonoBehaviour {
 public GameObject teil;
 void OnDestroy(){if(teil)UnityEngine.Object.Destroy(teil);}
}
}
