using System;
using UnityEngine;
namespace Aschflut {
// Visualizes only what the single player inventory actually contains.
// A sack represents the amount of that kind; it owns no items.
public sealed class Warensack:IDisposable {
 readonly GameObject wurzel,korn,mehl;readonly Material kornStoff,mehlStoff,bandStoff;
 public bool KornSichtbar=>korn&&korn.activeSelf;public bool MehlSichtbar=>mehl&&mehl.activeSelf;
 static Material Mat(string n,Color c){var m=new Material(Daten.Effekt("WegHolz")){name=n};m.SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c);m.SetFloat("_Art",2);return m;}
 static GameObject Teil(string n,PrimitiveType typ,Transform p,Vector3 pos,Vector3 groesse,Material stoff){
  var o=GameObject.CreatePrimitive(typ);o.name=n;o.layer=28;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=groesse;o.GetComponent<Renderer>().sharedMaterial=stoff;
  var c=o.GetComponent<Collider>();if(c){c.enabled=false;UnityEngine.Object.Destroy(c);}return o;
 }
 GameObject Sack(string name,Transform p,float x,Material stoff){
  var o=new GameObject(name);o.layer=28;o.transform.SetParent(p,false);o.transform.localPosition=new Vector3(x,1.00f,-.27f);o.transform.localRotation=Quaternion.Euler(0,0,x<0?-12:12);
  if(name=="Kornsack"&&Dinge.Setze("kornsack",o.transform,28))return o;
  Teil("Leinensack",PrimitiveType.Capsule,o.transform,Vector3.zero,new Vector3(.27f,.25f,.23f),stoff);
  Teil("Verschnürung",PrimitiveType.Cylinder,o.transform,new Vector3(0,.19f,0),new Vector3(.11f,.018f,.11f),bandStoff);return o;
 }
 public Warensack(Transform person){
  kornStoff=Mat("Kornsack Leinen",new Color(.51f,.40f,.24f));mehlStoff=Mat("Mehlsack Leinen",new Color(.68f,.61f,.48f));bandStoff=Mat("Sackschnur",new Color(.24f,.13f,.06f));
  wurzel=new GameObject("Getragene Warensäcke");wurzel.layer=28;wurzel.transform.SetParent(person,false);
  korn=Sack("Kornsack",wurzel.transform,-.29f,kornStoff);mehl=Sack("Mehlsack",wurzel.transform,.29f,mehlStoff);korn.SetActive(false);mehl.SetActive(false);
 }
 public void Tick(Fahrt f){var w=f?.Wirtschaft?.buch;korn.SetActive(w!=null&&w.Bestand("spieler","getreide")>0);mehl.SetActive(w!=null&&w.Bestand("spieler","mehl")>0);}
 public void Dispose(){if(wurzel)UnityEngine.Object.Destroy(wurzel);if(kornStoff)UnityEngine.Object.Destroy(kornStoff);if(mehlStoff)UnityEngine.Object.Destroy(mehlStoff);if(bandStoff)UnityEngine.Object.Destroy(bandStoff);}
}
}
