using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
public sealed class WegstammBild:IDisposable {
 readonly Dictionary<string,GameObject> objekte=new Dictionary<string,GameObject>();readonly Transform parent;readonly Material material;
 // Von der Szene geliefert: gewachsenes Baumnetz in Weltlage und sein Holz. Ohne Anschluss bleibt die einfache Form.
 public Func<Wegstamm,Mesh> Netz;public Material Holz;
 public WegstammBild(Transform parent){this.parent=parent;material=new Material(Daten.Effekt("WegHolz")){name="Gefallener Stamm"};material.SetVector("_Dye",new Color(.25f,.16f,.09f,1));}
 public void Tick(Fahrt f){if(f?.s.wegstaemme==null)return;var aktiv=new HashSet<string>();foreach(var s in f.s.wegstaemme){if(s==null||!s.aktiv)continue;aktiv.Add(s.id);if(objekte.ContainsKey(s.id))continue;var netz=Netz?.Invoke(s);if(netz){var baum=new GameObject("Wegsperre "+s.id){layer=27};baum.transform.SetParent(parent,false);baum.AddComponent<MeshFilter>().sharedMesh=netz;baum.AddComponent<MeshRenderer>().sharedMaterial=Holz?Holz:material;objekte.Add(s.id,baum);continue;}Vector3 a=f.g.Szene(s.a,s.radius),b=f.g.Szene(s.b,s.radius);var o=GameObject.CreatePrimitive(PrimitiveType.Capsule);o.name="Wegsperre "+s.id;o.layer=27;o.transform.SetParent(parent,false);o.transform.position=(a+b)*.5f;o.transform.rotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);o.transform.localScale=new Vector3(s.radius*2,(Vector3.Distance(a,b)+2*s.radius)*.5f,s.radius*2);o.GetComponent<Renderer>().sharedMaterial=material;objekte.Add(s.id,o);}var weg=new List<string>();foreach(var o in objekte)if(!aktiv.Contains(o.Key))weg.Add(o.Key);foreach(var id in weg){objekte[id].SetActive(false);NetzWeg(objekte[id]);Daten.Entferne(objekte[id]);objekte.Remove(id);}}
 static void NetzWeg(GameObject o){var m=o?o.GetComponent<MeshFilter>():null;if(m&&m.sharedMesh&&m.sharedMesh.name=="Gestürzter Baum")Daten.Entferne(m.sharedMesh);}
 public void Dispose(){foreach(var o in objekte.Values){if(o)o.SetActive(false);NetzWeg(o);Daten.Entferne(o);}objekte.Clear();Daten.Entferne(material);}
}
}
