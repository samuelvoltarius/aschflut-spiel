using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
namespace Aschflut {
internal sealed partial class Jagdform {
 // Add only ornaments above the existing armor; the fitted breastplate is untouched.
 // One, two or three short raised marks identify the smithing upgrade, independent of body.
 internal void RangzeichenBrust(){
  for(int j=0;j<rang;j++){
   float t=.47f+j*.085f;
   V Bahn(float u)=>Brust(true,Lerp(-.73f,-.46f,u),t,11);
   Draht(j==2?Licht:Gold,Bahn,3.2f,-1,12);
   Niete(Bahn(.5f),4.4f,j==2?Licht:Email);
  }
 }
}
}
