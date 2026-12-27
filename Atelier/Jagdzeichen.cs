using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Aschflut {
internal sealed partial class Jagdform {
 // Separate visible marks follow the already fitted breastplate. Keep the
 // underlying plate, body, cloth and the rank strokes unchanged.
 internal void FundzeichenBrust(int muster){
  V Pkt(float u,float t)=>Brust(true,u,t,9.5f);
  void Linie(float u0,float t0,float u1,float t1){Draht(Gold,x=>Pkt(Lerp(u0,u1,x),Lerp(t0,t1,x)),2.8f,-1,12,6);}
  switch(muster&3){
   case 0:Linie(-.25f,.53f,.25f,.53f);Linie(-.25f,.57f,.25f,.57f);break;
   case 1:Linie(-.26f,.57f,0,.47f);Linie(0,.47f,.26f,.57f);break;
   case 2:Linie(0,.61f,.22f,.53f);Linie(.22f,.53f,0,.45f);Linie(0,.45f,-.22f,.53f);Linie(-.22f,.53f,0,.61f);break;
   default:Linie(-.16f,.46f,-.16f,.60f);Linie(0,.46f,0,.60f);Linie(.16f,.46f,.16f,.60f);break;
  }
 }
}
}
