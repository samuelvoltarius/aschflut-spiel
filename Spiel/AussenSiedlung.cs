using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Nutzt die vorhandenen Siedlungsformen; Bauteile besitzen echte Collider.
public sealed class AussenSiedlung:IDisposable {
 readonly GameObject root;readonly Dictionary<int,GameObject> bauten=new Dictionary<int,GameObject>();public int Anzahl {get;private set;}
 public AussenSiedlung(Fahrt f,Siedlungsansicht vorlage){
  if(f?.g==null||!f.g.Bruch||vorlage==null)return;
  root=Daten.Gruppe(StauVorort.Name);root.layer=27;
  foreach(var b in StauVorort.Bauten){
   var bau=vorlage.BaueAussen(b,root.transform);if(!bau)continue;Anzahl++;bauten[b.id]=bau;
   foreach(var filter in bau.GetComponentsInChildren<MeshFilter>(true)){
    if(!filter.sharedMesh)continue;var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;
   }
  }
 }
 public bool Messung(int id,out Vector3 ort,out Bounds huelle,out int collider){
  ort=default;huelle=default;collider=0;if(!bauten.TryGetValue(id,out var b)||!b)return false;
  ort=b.transform.position;var renderer=b.GetComponentsInChildren<Renderer>();if(renderer.Length==0)return false;
  huelle=renderer[0].bounds;for(int i=1;i<renderer.Length;i++)huelle.Encapsulate(renderer[i].bounds);
  collider=b.GetComponentsInChildren<Collider>().Length;return collider>0;
 }
 public void Dispose(){if(root)Daten.Entferne(root);bauten.Clear();}
}
}
