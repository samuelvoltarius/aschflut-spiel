using System.Collections;using System.IO;using System.Linq;using UnityEngine;
namespace Aschflut {
// Misst die sechs Köpfe im Kopfraum und listet, welche Zeichenstoffe an einer Figur hängen. Grundlage für tools/charakter/kopfpunkte.py.
public partial class Ablauf {
 IEnumerator Formmassprobe(){
  Bereit();ZumTitel();Taufe(false,true);Rahmen(1/30f,1440,900);
  for(int p=0;p<6;p++){
   GestaltOeffnen(p);for(int i=0;i<4;i++){Rahmen(1/30f,1440,900);yield return null;}
   var r=held.rig;held.Pose("ruhe",0,1/30f);gestaltFalk?.Tick();
   Matrix4x4 kopf=Matrix4x4.TRS(held.ort.TransformPoint(r.stelle[r.kopf]),held.ort.rotation*r.drehung[r.kopf],Vector3.one*held.ort.localScale.x).inverse;
   Log("Gelenke "+p+" "+string.Join(" ",r.mass.names.Select((n,i)=>n+":"+r.stelle[i].x.ToString("F4")+","+r.stelle[i].y.ToString("F4")+","+r.stelle[i].z.ToString("F4"))));
   using var w=new BinaryWriter(File.Create(Path.Combine(report,"kopf"+p+".bin")));
   foreach(var o in held.ort.GetComponentsInChildren<Renderer>(true)){
    if(!o.enabled||!o.gameObject.activeInHierarchy)continue;
    foreach(var m in o.sharedMaterials)if(m)Log("Stoff "+p+" | "+o.name+" | "+o.transform.parent?.name+" | "+m.name+" | "+m.shader.name+" | Art "+(m.HasProperty("_Art")?m.GetInt("_Art"):-1));
    Mesh netz=null;bool eigen=false;if(o is SkinnedMeshRenderer s){netz=new Mesh();s.BakeMesh(netz,true);eigen=true;}else if(o.TryGetComponent<MeshFilter>(out var f))netz=f.sharedMesh;
    if(!netz||!netz.isReadable)continue;
    var M=kopf*o.localToWorldMatrix;
    for(int u=0;u<netz.subMeshCount;u++){
     var mat=o.sharedMaterials[Mathf.Min(u,o.sharedMaterials.Length-1)];var ix=netz.GetIndices(u);var v=netz.vertices;var q=ix.Select(i=>M.MultiplyPoint3x4(v[i])).ToArray();
     int nah=q.Count(a=>a.magnitude<.32f);if(nah<30)continue;
     w.Write(o.name+"|"+(mat?mat.name:"")+"|"+(mat&&mat.HasProperty("_Art")?mat.GetInt("_Art"):-1));w.Write(q.Length);foreach(var a in q){w.Write(a.x);w.Write(a.y);w.Write(a.z);}
    }
    if(eigen)Destroy(netz);
   }
   GestaltSchliessen();yield return null;
  }
  Log("Formmassprobe OK");Application.Quit(0);
 }
}
}
