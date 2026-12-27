using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Stimmung der Charaktererstellung: Die Figur ist am Ufer erwacht und erinnert sich Schritt für Schritt.
// Dichter Nebel über Wasser und Land wird mit jedem Schritt dünner. Er beginnt erst hinter der Figur
// (Dunst.cginc rechnet ab sechs Metern), das Licht auf Gesicht und Körper bleibt also immer gleich gut.
public partial class Ablauf {
 float erKlar=-1;GameObject erFlocken;static Mesh erFlockenNetz;static Material erFlockenStoff;int erFlockenVolk=-1;
 // 0 = eben erwacht, 1 = alles wieder klar. Zählt, wie weit man schon war: Zurückblättern vernebelt nichts.
 float ErKlarheit=>er==null?1:Clamp01(er.weit/(float)(ErSchritte-1));
 // Nach licht.Tick, das den Dunst der Tageszeit setzt.
 void ErNebel(float dt){
  float ziel=ErKlarheit;erKlar=erKlar<0||erSpringt?ziel:MoveTowards(erKlar,ziel,dt*.12f);
  var d=Shader.GetGlobalVector("_DunstSonne");float s=1-erKlar;s=s*s*(3-2*s);d.w=d.w*(1+1.6f*erKlar)+s*26f;Shader.SetGlobalVector("_DunstSonne",d);
  int volk=er?.g.volk??0;
  if(!erFlocken||erFlockenVolk!=volk)ErFlocken(volk);
  erFlocken.transform.position=held.ort.position;
 }
 // Glut der verbrannten Dörfer treibt über das Ufer. Gleicher Stoff wie die Funken der Feuerstellen.
 void ErFlocken(int volk){
  if(!erFlockenNetz){
   var p=new List<Vector3>();var uv=new List<Vector4>();var art=new List<Vector3>();var ix=new List<int>();var r=new System.Random(77);float w()=>(float)r.NextDouble();
   for(int n=0;n<420;n++){
    var o=new Vector3(w()*26-13,.1f+w()*4.2f,w()*26-13);if(new Vector2(o.x,o.z).magnitude<1.3f)continue; // nichts treibt durch die Figur
    int i=p.Count;float gross=.35f+w()*.7f,keim=121*w();
    for(int k=0;k<4;k++){p.Add(o);uv.Add(new Vector4(k==1||k==2?1:0,k>=2?1:0,gross,keim));art.Add(new Vector3(3,1,-1));}
    ix.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
   }
   erFlockenNetz=new Mesh{name="Ufer · Glutflocken"};erFlockenNetz.SetVertices(p);erFlockenNetz.SetUVs(0,uv);erFlockenNetz.SetUVs(1,art);erFlockenNetz.SetTriangles(ix,0);erFlockenNetz.bounds=new Bounds(Vector3.zero,Vector3.one*40);
   erFlockenStoff=new Material(Daten.Effekt("Funken")){name="Ufer · Glutflocken"};
  }
  if(!erFlocken){
   erFlocken=Daten.Gruppe("Ufer · Glutflocken",bau.ort);erFlocken.AddComponent<MeshFilter>().sharedMesh=erFlockenNetz;var b=erFlocken.AddComponent<MeshRenderer>();
   b.sharedMaterial=erFlockenStoff;b.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;b.receiveShadows=false;
  }
  erFlockenVolk=volk;var c=new Color[erFlockenNetz.vertexCount];var ton=Erstellwahl.Volk(volk).glut;for(int i=0;i<c.Length;i++)c[i]=ton;erFlockenNetz.colors=c;
 }
}
}
