using static UnityEngine.Mathf;
namespace Aschflut {
// Eigener Stand je Waffe, solange nicht geschlagen wird (O70). Liegt als Zuschlag über der gemeinsamen Bereitschaft,
// die Schlagtafeln bleiben unberührt. Im Schlag ist er nach 0,16 s weg.
public sealed partial class Hammerkampf {
 // Becken xyz | Gier Nick | Rumpf Gier Nick Roll | Fuß links x z Gier Hub | Fuß rechts | Hand xyz | Stiel xyz | Schlagseite
 static readonly float[] StabStand={.075f,.010f,-.030f, -9,-1, -8,-1,3, .115f,-.135f,8,0, -.065f,.120f,4,0, .02f,.03f,.06f, .07f,.23f,-.24f, 0,0,0};
 static readonly float[] SpeerStand={.035f,-.016f,-.060f, 13,1, -5,4,-2, .095f,-.020f,6,0, -.060f,.045f,8,0, -.01f,-.07f,.01f, .04f,-.11f,.02f, 0,0,0};
 float ruht;
 void Waffenstand(Skelett s,Waffe was){
  if(was==Waffe.Hammer||s.leben==null){ruht=0;return;}
  float dt=s.leben.Takt;bool still=u<=.001f||u>=1.999f;ruht=MoveTowards(ruht,still?1:0,dt/(still?.55f:.16f));if(ruht<=0)return;
  float k=SmoothStep(0,1,ruht),t=s.leben.Uhr;var d=was==Waffe.Stab?StabStand:SpeerStand;for(int i=0;i<25;i++){c[i]+=k*d[i];be[i]+=k*d[i];ru[i]+=k*d[i];}
  // Das Gewicht wandert langsam, die Waffe atmet mit.
  float w=Sin(t*.83f)+.5f*Sin(t*1.37f+1),a=Sin(t*1.7f);be[0]+=k*.010f*w;be[1]-=k*.004f*Abs(w);be[3]+=k*1.2f*w;ru[6]+=k*.9f*a;c[17]+=k*.007f*a;c[20]+=k*.012f*w;
 }
}
}
