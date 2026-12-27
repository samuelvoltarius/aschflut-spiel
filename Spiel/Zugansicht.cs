using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Zugtiergröße: Schulter 1,2 m, Rumpf 1,2 m breit. ZugVoraus ist der Abstand vom Deichselpunkt zur Mitte des Tiers.
 const float ZugMass=.60f,ZugVoraus=1.6f;
 // Geschirr und Zaumzeug gehören zum Netz des Tieres (tools/reittiere/reittiere.py); hier nur die Zugringe.
 Vector3 ZugGriff(int i)=>zugBild!=null?zugBild.ZugOrt(i):Vector3.zero;
 Jagdtier zugBild;Wache zugWache;
 void ZugEnde(){zugBild?.Dispose();zugBild=null;zugWache=null;}
 // Test-only baked mesh measurement; no normal-game mesh baking.
 void ZugSohlenMessen(Fahrt f,float[] result){
   for(int h=0;h<4;h++)result[h]=float.PositiveInfinity;
   if(zugBild==null)return;var temp=new Mesh();
   foreach(var renderer in zugBild.ort.GetComponentsInChildren<SkinnedMeshRenderer>()){
     if(!renderer||!renderer.enabled||!renderer.sharedMesh)continue;
     var bones=renderer.bones;var weights=renderer.sharedMesh.boneWeights;renderer.BakeMesh(temp);var vertices=temp.vertices;
     for(int h=0;h<4;h++){
       string name=(h<2?"hinter":"vor")+(h%2==0?"L":"R")+"3";int id=-1;
       for(int j=0;j<bones.Length;j++)if(bones[j]&&bones[j].name==name){id=j;break;}
       if(id<0)continue;
       for(int i=0;i<weights.Length&&i<vertices.Length;i++){var w=weights[i];
         float anteil=(w.boneIndex0==id?w.weight0:0)+(w.boneIndex1==id?w.weight1:0)+(w.boneIndex2==id?w.weight2:0)+(w.boneIndex3==id?w.weight3:0);
         if(anteil<.5f)continue;Vector3 v=renderer.transform.TransformPoint(vertices[i]);
         result[h]=Mathf.Min(result[h],v.y-f.g.Hoehe(new Vector2(v.x,-v.z)));
       }
     }
   }
   Daten.Entferne(temp);
 }
 void ZugZeige(Fahrt f,Handelsroute r,Vector2 pos,float richtung,float t,float dt,bool sichtbar){
   bool aktiv=sichtbar&&r!=null&&f.Markt.zugtier;
   if(zugBild==null&&aktiv){
     zugWache=new Wache{k=0,hp=100,max=100,hoch=2.7f*ZugMass,name="Zugtier"};
     zugBild=new Jagdtier(zugWache,Zahm.Zugtier){boden=f.g.Hoehe};zugBild.Schatten(spiegel);
   }
   if(zugBild==null)return;bool neu=!zugBild.ort.gameObject.activeSelf;zugBild.Zeige(aktiv);if(!aktiv)return;
   if(cam)Jagdtier.Auge=cam.transform.position;zugWache.ort=pos;zugWache.winkel=richtung;zugWache.tempo=r.Tempo;zugWache.spur=r.Radweg;zugWache.bewegt=r.Tempo>.05f;zugBild.Lahm=r.Panne==2?1:0;
   zugBild.ort.SetPositionAndRotation(f.g.Szene(pos),Quaternion.Euler(0,-richtung*Mathf.Rad2Deg,0));zugBild.Tick(t,dt,neu);
 }
}
}
