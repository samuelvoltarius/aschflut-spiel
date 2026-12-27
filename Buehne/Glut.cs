using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
namespace Aschflut {
// A single static draw. Drifting sparks and flames are evaluated against
// the game clock, so single stepping, slow motion and pause also affect them.
public sealed class Glut:System.IDisposable {
 Mesh quellen;Material rauch;
 readonly Gestalt welt;
 readonly Satz.Feuer[] quellenliste;
 readonly Vector4[] zeige=new Vector4[32];
 public int verdeckt;
 public void Sicht(){
   if(!rauch)return;
   verdeckt=0;bool anders=false;
   for(int j=0;j<quellenliste.Length;j++){
     int h=quellenliste[j].halter-1;
     float f=h<0||welt.knoten[h].gameObject.activeInHierarchy?1:0;
     if(f==0)verdeckt++;
     int nr=j>>2,i=j&3;
     if(zeige[nr][i]!=f){zeige[nr][i]=f;anders=true;}
   }
   if(anders)rauch.SetVectorArray("_Dochte",zeige);
 }
 public Glut(Gestalt gruppe,Satz.Feuer[] punkte){
  welt=gruppe;quellenliste=punkte;
  gruppe.glut=this;
  if(punkte==null||punkte.Length==0)return;
  if(punkte.Length>128)throw new System.ArgumentException("Zu viele Flammen je Leuchtgruppe");
  var ort=gruppe.ort;
  var obj=Daten.Gruppe("Asche und Kohlen",ort);
  rauch=new Material(Daten.Effekt("Funken"));
  quellen=new Mesh{name="Dochte"};
  var p=new List<Vector3>();var c=new List<Color>();var uv=new List<Vector4>();var typ=new List<Vector3>();var ix=new List<int>();
  var r=new System.Random(1033);float w()=>(float)r.NextDouble();
  int docht=-1;
  void glanz(Vector3 at,Color tint,float size,int kind,float seed){
    int i=p.Count;
    for(int k=0;k<4;k++){
     p.Add(at);c.Add(tint);
     uv.Add(new Vector4(k==1||k==2?1:0,k>=2?1:0,size,seed));typ.Add(new Vector3(kind,wave(seed),docht));
    }
    ix.Add(i);ix.Add(i+1);ix.Add(i+2);ix.Add(i);ix.Add(i+2);ix.Add(i+3);
  }
  float wave(float seed)=>.55f+Mathf.Abs(Mathf.Cos(seed))*.43f;
  foreach(var f in punkte){
    ++docht;
    var farbe=new Color(f.c[0],f.c[1],f.c[2],1);
    glanz(f.Ort,farbe,f.size,0,w()*74f);
    if(f.size>.34f){
     glanz(f.Ort+Vector3.up*f.size*.41f,farbe,f.size,2,w()*47f);
     for(int n=0;n<21;n++)glanz(f.Ort,farbe,f.size,1,w()*136f);
     for(int n=0;n<4;n++)glanz(f.Ort,farbe,f.size,4,w()*97f);
    }
  }
  docht=-1;
  for(int n=0;n<1700;n++)glanz(new Vector3(99*w()-49.5f,w()*6f,99*w()-49.5f),new Color(.83f,.49f,.142f),.42f+w()*.58f,3,121*w());
  quellen.SetVertices(p);quellen.SetColors(c);quellen.SetUVs(0,uv);quellen.SetUVs(1,typ);
  quellen.SetTriangles(ix,0);quellen.bounds=new Bounds(Vector3.zero,Vector3.one*300);quellen.UploadMeshData(true);
  obj.AddComponent<MeshFilter>().sharedMesh=quellen;
  var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=rauch;
  Sicht();
  mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;mr.lightProbeUsage=LightProbeUsage.Off;
 }
 public void Dispose(){Daten.Entferne(quellen);Daten.Entferne(rauch);}
}
}
