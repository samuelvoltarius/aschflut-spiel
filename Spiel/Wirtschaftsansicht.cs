using System;
using UnityEngine;
namespace Aschflut {
// Schlichte Gegenstände am gespeicherten Arbeitsanker. Alle Mengen werden aus
// dem Wirtschaftsbuch gelesen; die Ansicht besitzt und erzeugt keine Ware.
public sealed class Wirtschaftsansicht:IDisposable {
 readonly Fahrt f;readonly GameObject root;readonly GameObject[] korn=new GameObject[4],mehl=new GameObject[4],brot=new GameObject[4],halme=new GameObject[5];
 readonly Material holz,stein,sack,kornfarbe,brotfarbe;
 readonly Mesh trichter,laeufer,schuettung;
 readonly Transform steinOben,einlauf;
 static Material Mat(string n,Color c,float art=0){var m=new Material(Daten.Effekt("WegHolz")){name=n};m.SetVector("_Dye",QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c);m.SetFloat("_Art",art);return m;}
 static GameObject Teil(string name,PrimitiveType typ,Transform parent,Vector3 position,Vector3 mass,Material stoff){
  var o=GameObject.CreatePrimitive(typ);o.name=name;o.layer=28;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=mass;
  o.GetComponent<Renderer>().sharedMaterial=stoff;var c=o.GetComponent<Collider>();if(c){c.enabled=false;UnityEngine.Object.Destroy(c);}return o;
 }
 public Wirtschaftsansicht(Fahrt fahrt,Transform parent){
  f=fahrt;holz=Mat("Hofholz",new Color(.31f,.17f,.07f));stein=Mat("Mühlstein",new Color(.35f,.34f,.31f),3);sack=Mat("Leinensack",new Color(.60f,.51f,.35f),2);kornfarbe=Mat("Getreide",new Color(.62f,.43f,.16f),2);brotfarbe=Mat("Brot",new Color(.52f,.28f,.09f),2);
  root=new GameObject("Dorfwirtschaft · Arbeitsplätze");root.layer=28;root.transform.SetParent(parent,false);
  for(int station=0;station<3;station++){
   var o=new GameObject(station==0?"Feld":station==1?"Mühle":"Backplatz");o.layer=28;o.transform.SetParent(root.transform,false);o.transform.position=f.g.Szene(f.Wirtschaft.Platz(station));
   if(station==0){
    Teil("Ackerboden",PrimitiveType.Cube,o.transform,new Vector3(0,.035f,0),new Vector3(2.2f,.07f,1.35f),holz);
    for(int i=0;i<5;i++)halme[i]=Teil("Kornreihe",PrimitiveType.Cube,o.transform,new Vector3(-.84f+i*.42f,.20f,0),new Vector3(.10f,.31f,1.1f),kornfarbe);
   }else if(station==1){
    Teil("Mühlstein unten",PrimitiveType.Cylinder,o.transform,new Vector3(0,.22f,0),new Vector3(1,.22f,1),stein);
    var fach=f.WirtschaftFach(Fahrt.MuellerPerson);
    if(fach!=null){
     var blick=f.Wirtschaft.Platz(1)-fach.Arbeitsort;
     if(blick.sqrMagnitude>.04f)o.transform.rotation=Quaternion.LookRotation(new Vector3(blick.x,0,-blick.y),Vector3.up);
    }
    trichter=Mahlbau.Trichter();laeufer=Mahlbau.Stein();schuettung=Mahlbau.Schuettung();
    Mahlbau.Teil("Mühltrichter",o.transform,trichter,holz);
    steinOben=Mahlbau.Teil("Mühlstein oben",o.transform,laeufer,stein);
    einlauf=Mahlbau.Teil("Korn am Einlauf",o.transform,schuettung,kornfarbe);
   }else{
    Teil("Backofen",PrimitiveType.Cube,o.transform,new Vector3(0,.48f,0),new Vector3(1.45f,.96f,1.0f),stein);
    Teil("Ofenöffnung",PrimitiveType.Cube,o.transform,new Vector3(0,.48f,-.51f),new Vector3(.56f,.34f,.035f),holz);
   }
   for(int i=0;i<4;i++){
    var a=Teil(station==0?"Getreidesack":station==1?"Mehlsack":"Brotlaib",station==2?PrimitiveType.Sphere:PrimitiveType.Capsule,o.transform,new Vector3(-.72f+i*.42f,.18f,-.88f),station==2?new Vector3(.34f,.20f,.22f):new Vector3(.30f,.20f,.30f),station==0?kornfarbe:station==1?sack:brotfarbe);
    if(station==0)korn[i]=a;
    else if(station==1){mehl[i]=a;a.transform.localPosition=new Vector3(.685f,.18f,-.435f+i*.32f);}
    else brot[i]=a;
   }
  }
  Tick();
 }
 public void Tick(){if(f.Wirtschaft?.buch==null)return;var w=f.Wirtschaft.buch;
  var v=f.KornVorgang(Fahrt.MuellerPerson)??f.AktuelleBerufsaktion;
  bool mahlt=v!=null&&v.aktion=="mahlen"&&v.phase==1&&v.dauer>0;
  float t=mahlt?Mathf.Clamp01(v.fortschritt/v.dauer):0;
  if(mahlt)steinOben.localRotation=Quaternion.AngleAxis(1440*t,Vector3.up);
  einlauf.gameObject.SetActive(mahlt||w.Bestand("dorf.muehle","getreide")>0);
  einlauf.localPosition=Vector3.up*(Mahlbau.Rand-.007f*t);
  einlauf.localScale=new Vector3(1-.055f*t,1,1-.055f*t);
  bool wachsend=false;foreach(var feld in w.Felder)if(feld.Id==f.Wirtschaft.feld&&feld.Zustand==0)wachsend=true;foreach(var h in halme)h.SetActive(wachsend);
  int[] n={w.Bestand("dorf.hof","getreide"),w.Bestand("dorf.muehle","mehl"),w.Bestand("dorf.baecker","brot")};
  for(int i=0;i<4;i++){korn[i].SetActive(i<n[0]);mehl[i].SetActive(i<n[1]);brot[i].SetActive(i<n[2]);}
 }
 public void Dispose(){if(root)UnityEngine.Object.Destroy(root);
  foreach(var m in new[]{trichter,laeufer,schuettung})if(m)UnityEngine.Object.Destroy(m);
  foreach(var m in new[]{holz,stein,sack,kornfarbe,brotfarbe})if(m)UnityEngine.Object.Destroy(m);}
}
}
