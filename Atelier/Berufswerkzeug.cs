using System;
using UnityEngine;
namespace Aschflut {
public enum BerufsWerkzeugArt { Rechen, Sichel, Muellerschaufel, Backschaufel, Hammer, Zange, Melkeimer, Wassereimer, Beil }
// Explicitly owned, procedural models: no collider, inventory or asset mutation.
// Local +Y is the handle axis. Work systems place and release the root.
public sealed partial class BerufsWerkzeug : IDisposable {
 public readonly GameObject objekt;
 public Transform Ort=>objekt.transform;
 public readonly Vector3 GriffLinks,GriffRechts;
 public Vector3 LinksWelt=>Ort.TransformPoint(GriffLinks);
 public Vector3 RechtsWelt=>Ort.TransformPoint(GriffRechts);
 readonly Material holz,metall;Material wasser,laib;GameObject ware;
 // Teigling hinein, leerer Schieber während des Backens, fertiges Brot heraus. Nur aus dem gespeicherten Fortschritt.
 public void Backgut(float anteil){if(!ware)return;ware.SetActive(anteil<.34f||anteil>.72f);laib.color=anteil<.5f?new Color(.78f,.66f,.46f):new Color(.52f,.27f,.10f);}
 public BerufsWerkzeug(BerufsWerkzeugArt art,Transform parent){
  objekt=new GameObject("Berufswerkzeug_"+art);objekt.layer=28;objekt.transform.SetParent(parent,false);
  holz=Stoff("Werkzeugholz",new Color(.31f,.16f,.07f));metall=Stoff("Werkzeugmetall",new Color(.32f,.34f,.35f));
  switch(art){
   case BerufsWerkzeugArt.Melkeimer:
   case BerufsWerkzeugArt.Wassereimer:
    Teil(PrimitiveType.Cylinder,new Vector3(0,.15f,0),new Vector3(.31f,.15f,.31f),Quaternion.identity,holz);Teil(PrimitiveType.Cylinder,new Vector3(0,.295f,0),new Vector3(.32f,.012f,.32f),Quaternion.identity,metall);
    if(art==BerufsWerkzeugArt.Wassereimer){wasser=Stoff("Eimerwasser",new Color(.12f,.33f,.39f));Teil(PrimitiveType.Cylinder,new Vector3(0,.309f,0),new Vector3(.285f,.003f,.285f),Quaternion.identity,wasser);}
    for(int i=0;i<8;i++){float a=(i+.5f)*Mathf.PI/8;var punkt=new Vector3(.155f*Mathf.Cos(a),.30f+.155f*Mathf.Sin(a),0);Wuerfel(punkt,new Vector3(.066f,.014f,.014f),Quaternion.Euler(0,0,(a+Mathf.PI*.5f)*Mathf.Rad2Deg),metall);}GriffLinks=GriffRechts=new Vector3(0,.455f,0);break;
   case BerufsWerkzeugArt.Rechen:
    Stab(Vector3.zero,1.15f,.022f,holz);Wuerfel(new Vector3(0,.58f,0),new Vector3(.43f,.045f,.055f),Quaternion.identity,holz);
    for(int i=-3;i<=3;i++)Wuerfel(new Vector3(i*.06f,.58f,.075f),new Vector3(.022f,.028f,.12f),Quaternion.identity,holz);
    GriffLinks=new Vector3(0,-.17f,0);GriffRechts=new Vector3(0,.16f,0);break;
   case BerufsWerkzeugArt.Sichel:
    Erntesichel();
    GriffLinks=new Vector3(0,-.12f,0);GriffRechts=new Vector3(0,-.04f,0);break;
   case BerufsWerkzeugArt.Muellerschaufel:
    Stab(Vector3.zero,.86f,.023f,holz);Wuerfel(new Vector3(0,.52f,0),new Vector3(.24f,.28f,.045f),Quaternion.identity,holz);
    GriffLinks=new Vector3(0,-.14f,0);GriffRechts=new Vector3(0,.16f,0);break;
   case BerufsWerkzeugArt.Backschaufel:
    // Ofenschieber: beide Hände am hinteren Stiel, flaches rundes Blatt mit zulaufendem Hals, Ware auf der Oberseite.
    Stab(Vector3.zero,1.35f,.017f,holz);Teil(PrimitiveType.Cylinder,new Vector3(0,.80f,0),new Vector3(.30f,.007f,.36f),Quaternion.Euler(90,0,0),holz);
    Wuerfel(new Vector3(0,.62f,0),new Vector3(.085f,.13f,.013f),Quaternion.identity,holz);
    laib=Stoff("Backware",new Color(.78f,.66f,.46f));Teil(PrimitiveType.Sphere,new Vector3(0,.81f,-.034f),new Vector3(.19f,.22f,.10f),Quaternion.identity,laib);ware=Ort.GetChild(Ort.childCount-1).gameObject;
    GriffLinks=new Vector3(0,-.61f,0);GriffRechts=new Vector3(0,-.40f,0);break;
   case BerufsWerkzeugArt.Beil:
    Beil();GriffLinks=new Vector3(0,-.27f,0);GriffRechts=new Vector3(0,-.06f,0);break;
   case BerufsWerkzeugArt.Hammer:
    Stab(new Vector3(0,-.04f,0),.42f,.025f,holz);Wuerfel(new Vector3(0,.18f,0),new Vector3(.18f,.09f,.09f),Quaternion.identity,metall);
    GriffLinks=new Vector3(0,-.12f,0);GriffRechts=new Vector3(0,-.06f,0);break;
   default:
    Wuerfel(new Vector3(-.035f,-.05f,0),new Vector3(.025f,.38f,.025f),Quaternion.Euler(0,0,-8),metall);
    Wuerfel(new Vector3(.035f,-.05f,0),new Vector3(.025f,.38f,.025f),Quaternion.Euler(0,0,8),metall);
    Wuerfel(new Vector3(0,.15f,0),new Vector3(.10f,.025f,.035f),Quaternion.identity,metall);
    GriffLinks=new Vector3(-.035f,-.12f,0);GriffRechts=new Vector3(.035f,-.12f,0);break;
  }
 }
 // Ein geschlossenes, durchgehendes Netz vom Holz bis zur Spitze.
 // Die vorhandenen Greifpunkte und der Radius beider Griffe bleiben erhalten.
 Mesh sichel;
 Material schneide;
 void Erntesichel(){
  const int n=16,segmente=36;
  var v=new System.Collections.Generic.List<Vector3>();
  var t=new[]{new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>()};
  void Ring(Func<float,Vector3> punkt,int stoff,bool fase=false){
   int anfang=v.Count;
   for(int i=0;i<n;i++)v.Add(punkt(i*(2*Mathf.PI/n)));
   if(anfang==0)return;
   for(int i=0;i<n;i++){
    int a=anfang+i,b=anfang+(i+1)%n;
    var tri=t[fase&&Mathf.Sin((i+.5f)*2*Mathf.PI/n)>.64f?2:stoff];
    tri.Add(a-n);tri.Add(b-n);tri.Add(b);
    tri.Add(b);tri.Add(a);tri.Add(a-n);
   }
  }
  void Stufe(float y,float r,int k)=>Ring(phi=>new Vector3(Mathf.Sin(phi)*r,y,Mathf.Cos(phi)*r),k);
  Stufe(-.230f,.013f,0);Stufe(-.226f,.020f,0);
  Stufe(-.218f,.024f,0);Stufe(-.211f,.024f,1);Stufe(-.206f,.023f,0);
  Stufe(-.191f,.022f,0);Stufe(.028f,.022f,0);Stufe(.036f,.0215f,0);
  Stufe(.038f,.022f,1);Stufe(.048f,.022f,1);Stufe(.051f,.019f,1);
  Stufe(.062f,.014f,1);Stufe(.066f,.012f,1);
  for(int j=0;j<=segmente;j++){
   float s=j/(float)segmente,a=s*Mathf.PI*1.065f;
   float x=.120f*(1-Mathf.Cos(a)),y=.077f+.137f*Mathf.Sin(a);
   float mass=1-.96f*Mathf.SmoothStep(0,1,(s-.72f)/.28f);
   float w=(.008f+.015f*Mathf.SmoothStep(0,1,s/.39f))*mass;
   float d=.0054f*mass;
   Ring(phi=>{
    float r=Mathf.Sin(phi);
    return new Vector3(x+Mathf.Cos(a)*w*r,y-Mathf.Sin(a)*w*r,Mathf.Cos(phi)*d*(.66f-.49f*r));
   },1,j>3);
  }
  int ende=v.Count-n,mitte=v.Count;
  Vector3 spitze=Vector3.zero;for(int i=0;i<n;i++)spitze+=v[ende+i];
  v.Add(new Vector3(0,-.230f,0));v.Add(spitze/n);
  for(int i=0;i<n;i++){
   int j=(i+1)%n;
   t[0].Add(j);t[0].Add(i);t[0].Add(mitte);
   t[2].Add(ende+i);t[2].Add(ende+j);t[2].Add(mitte+1);
  }
  sichel=new Mesh{name="Erntesichel · durchlaufendes Blatt"};
  sichel.SetVertices(v);
  sichel.SetUVs(0,v.ConvertAll(p=>new Vector2(p.x,p.y)));
  sichel.subMeshCount=3;for(int k=0;k<3;k++)sichel.SetTriangles(t[k],k,false);
  sichel.RecalculateNormals();sichel.RecalculateBounds();
  schneide=Stoff("Geschliffene Fase",new Color(.72f,.76f,.75f));
  schneide.SetVector("_Param",new Vector4(.77f,.25f,0,0));
  holz.SetVector("_Param",new Vector4(0,.68f,0,0));
  var o=new GameObject("Erntesichel"){layer=28};o.transform.SetParent(Ort,false);
  o.AddComponent<MeshFilter>().sharedMesh=sichel;
  o.AddComponent<MeshRenderer>().sharedMaterials=new[]{holz,metall,schneide};
 }
 static Material Stoff(string name,Color farbe){var m=new Material(Daten.Effekt("Kammer")){name=name};m.SetVector("_Dye",new Vector4(farbe.r,farbe.g,farbe.b,1));m.SetVector("_Param",new Vector4(.6f,.5f,0,0));return m;}
 void Stab(Vector3 p,float laenge,float radius,Material stoff){Teil(PrimitiveType.Cylinder,p,new Vector3(radius*2,laenge*.5f,radius*2),Quaternion.identity,stoff);}
 void Wuerfel(Vector3 p,Vector3 groesse,Quaternion q,Material stoff){Teil(PrimitiveType.Cube,p,groesse,q,stoff);}
 void Teil(PrimitiveType typ,Vector3 p,Vector3 groesse,Quaternion q,Material stoff){
  var o=GameObject.CreatePrimitive(typ);o.name="Teil";o.layer=28;o.transform.SetParent(Ort,false);o.transform.localPosition=p;o.transform.localRotation=q;o.transform.localScale=groesse;
  var k=o.GetComponent<Collider>();if(k)UnityEngine.Object.Destroy(k);o.GetComponent<Renderer>().sharedMaterial=stoff;
 }
 public void Dispose(){EigenesWeg();if(objekt)UnityEngine.Object.Destroy(objekt);if(holz)UnityEngine.Object.Destroy(holz);if(metall)UnityEngine.Object.Destroy(metall);if(wasser)UnityEngine.Object.Destroy(wasser);if(laib)UnityEngine.Object.Destroy(laib);if(sichel)UnityEngine.Object.Destroy(sichel);if(schneide)UnityEngine.Object.Destroy(schneide);}
}
}
