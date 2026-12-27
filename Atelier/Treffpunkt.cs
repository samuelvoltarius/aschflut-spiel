using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
namespace Aschflut {
public sealed partial class Auftritt {
   // A hit in the two-dimensional encounter has a direction and a height.
   // Select the facing patch of the posed surface at that height. Record
   // the material-space anchor so it moves and survives a wardrobe change.
   readonly List<Vector3> koerper=new List<Vector3>();
   public Vector3 Treffpunkt(Vector3 richtung,float hoch,out bool links){
      if(koerper.Count==0)r.haut.sharedMesh.GetUVs(4,koerper);
      richtung.y=0;richtung=richtung.sqrMagnitude>.000001f?richtung.normalized:Vector3.forward;
      var quer=Vector3.Cross(Vector3.up,richtung);
      float best=float.PositiveInfinity;
      Vector3 bind=default,welt=default;
      hoch=Clamp(hoch+Grund,.072f,1.709f);
      void Pruefe(SkinnedMeshRenderer netz,List<Vector3> rest){
         netz.BakeMesh(last,true);last.GetVertices(punkte);
         var m=h.ort.worldToLocalMatrix*netz.transform.localToWorldMatrix;
         for(int j=0;j<punkte.Count;j++){
            var p=m.MultiplyPoint3x4(punkte[j]);
            float dy=p.y-hoch;if(Abs(dy)>.28f)continue;
            var q=rest[j];
            if(q.y<0||q.y>1.82f)continue;
            float v=Vector3.Dot(p,richtung);
            float seit=Vector3.Dot(p,quer);
            float kosten=dy*dy*1.74f+seit*seit*.34f-.164f*v;
            if(kosten<best){best=kosten;bind=q;welt=p;}
         }
      }
      if(hoch>.55f)Pruefe(r.haut,koerper);
      if(hoch<1.17f||float.IsInfinity(best))Pruefe(r.beine,ruhelage);
      links=Abs(richtung.x)>.082f?richtung.x<0:welt.x<0;
      return bind;
   }
}
}
