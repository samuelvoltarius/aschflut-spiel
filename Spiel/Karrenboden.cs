using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // Only collision surfaces near the terrain height count as pavement; a roof is not ground.
 bool KarrenFestboden(Fahrt f,Vector2 punkt){
   Vector3 grund=f.g.Szene(punkt);
   foreach(var hit in Physics.RaycastAll(grund+Vector3.up*2,Vector3.down,3,1<<27,QueryTriggerInteraction.Ignore)){
     if(Mathf.Abs(hit.point.y-grund.y)>.45f)continue;
     var renderer=hit.collider.GetComponent<Renderer>();var mat=renderer!=null?renderer.sharedMaterial:null;
     if(mat!=null&&(mat.name=="Pflaster"||mat.name=="Granit"||mat.name=="Quader"||mat.name=="Schiefer"))return true;
   }
   return false;
 }
}
}
