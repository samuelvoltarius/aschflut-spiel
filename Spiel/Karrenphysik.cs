using UnityEngine;
namespace Aschflut {
// Relative game model. kg, m, seconds, N; signed grade = height / horizontal distance.
public static class Karrenphysik {
 public static float Bremsen(float tempo,float dt,float masse,float steigung,float haft){
   float norm=1f/Mathf.Sqrt(1f+steigung*steigung);
   float bremse=Mathf.Min(1800f,Mathf.Max(0,haft)*masf(masse)*9.81f*norm);
   return Mathf.Clamp(tempo-(bremse/masf(masse)+9.81f*steigung*norm)*Mathf.Max(0,dt),0,2.2f);
 }
 static float masf(float m)=>Mathf.Max(1f,m);
 // A route owns this state, so it remains valid while the cart is offscreen.
 public static bool Schritt(Handelsroute r,float dt,float querhang,float kruemmung,float haft,Erschoepfung.Zustand zieher=null){
   if(r==null||dt<=0||r.KarrenBergung>0)return false;
   r.KippSperre=Mathf.Max(0,r.KippSperre-dt);
   float last=Mathf.Max(0,r.Menge)*35f,masse=280f+last;
   float schwerpunkt=.48f+.45f*last/masse;
   float seit=9.81f*Mathf.Clamp(querhang,-1,1)+r.Tempo*r.Tempo*Mathf.Clamp(kruemmung,-2,2);
   float reserve=9.81f*.78f/schwerpunkt;
   float risiko=Mathf.Abs(seit)/reserve;
   r.KarrenNeigung=Mathf.Clamp(querhang+seit*.018f,-.5f,.5f);
   float altKipp=r.KippZeit;
   r.KippZeit=risiko>1?r.KippZeit+dt:Mathf.Max(0,r.KippZeit-dt*2);
   if(r.Menge>0){
     float frei=Mathf.Max(0,Mathf.Abs(seit)-Mathf.Max(.08f,haft)*9.81f);
     r.FrachtTempo=Mathf.Clamp(r.FrachtTempo+Mathf.Sign(seit)*frei*dt-r.FrachtTempo*Mathf.Min(1,dt*1.5f),-1f,1f);
     r.FrachtVersatz=Mathf.Clamp(r.FrachtVersatz+r.FrachtTempo*dt,-.55f,.55f);
     if(Mathf.Abs(r.FrachtVersatz)>.48f){r.Menge--;r.FrachtVerloren++;r.FrachtVersatz=Mathf.Sign(r.FrachtVersatz)*.12f;r.FrachtTempo=0;}
   }else{r.FrachtVersatz=0;r.FrachtTempo=0;}
   if(r.KippSperre>0)r.KippZeit=0;
   if(r.KippZeit>=.65f&&r.KippSperre<=0){
     r.KippSeite=seit>=0?1:-1;r.KarrenBergung=25;r.KippZeit=0;r.Tempo=0;r.Festgefahren=true;
     if(r.Menge>0){r.Menge--;r.FrachtVerloren++;}r.FrachtVersatz=r.FrachtTempo=0;
     float rest=Mathf.Max(0,dt-Mathf.Max(0,.65f-altKipp));
     if(rest>0)Bergen(r,rest,zieher);
     return true;
   }
   return false;
 }
 public static void Bergen(Handelsroute r,float dt,Erschoepfung.Zustand zieher){
   if(r==null||dt<=0||r.KarrenBergung<=0)return;
   float vorher=r.KarrenBergung;r.KarrenBergung=Mathf.Max(0,vorher-dt);r.Tempo=0;
   if(zieher!=null)Erschoepfung.Schritt(zieher,Mathf.Min(dt,vorher),.8f,0,0,0,18,false,false);
   if(r.KarrenBergung<=0){r.KippSeite=0;r.KarrenNeigung=0;r.Festgefahren=false;r.Festzeit=0;r.PannenGrund=0;r.Bergung=false;r.KippSperre=12;}
 }
}
}
