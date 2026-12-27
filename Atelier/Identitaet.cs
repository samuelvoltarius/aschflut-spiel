using UnityEngine;
using System;
using System.IO;
using System.Linq;
namespace Aschflut {
public partial class Ablauf {
 void Identitaet(int id){
  var sk=held.rig.haut;var m=new Mesh();sk.BakeMesh(m,true);
  var v=m.vertices;var rest=sk.sharedMesh.vertices;var uv=m.uv;
  var local=held.ort.worldToLocalMatrix*sk.transform.localToWorldMatrix;
  var view=held.ort.worldToLocalMatrix;
  var auge=view.MultiplyPoint3x4(cam.transform.position);
  var richtung=view.MultiplyVector(cam.transform.forward);
  cam.aspect=850f/1024;
  int n=0;
  using(var b=new BinaryWriter(File.Create(Path.Combine(report,"Kopf"+id+".bin")))){
   for(int i=0;i<rest.Length;i++){
    var s=local.MultiplyPoint3x4(rest[i]);if(s.y<1.513f)continue;
    var p=local.MultiplyPoint3x4(v[i]);
    var q=cam.WorldToViewportPoint(sk.transform.TransformPoint(v[i]));
    b.Write(-s.x);b.Write(s.y);b.Write(s.z);
    b.Write(-p.x);b.Write(p.y);b.Write(p.z);
    b.Write(uv[i].x);b.Write(uv[i].y);b.Write(q.x*850);b.Write((1-q.y)*1024);
    n++;
   }
  }
  cam.ResetAspect();Destroy(m);
  Log($"Messung {id} n={n} Kamera {auge.ToString("F7")} Blick {richtung.ToString("F7")} Linse {cam.fieldOfView}");
 }
}
}