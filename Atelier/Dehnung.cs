using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gelenke und Ziele liegen im lokalen, metrischen Raum der Figur.
// Erst die Stütze lösen, dann die Hände auf die korrigierten Füße setzen.
public sealed class Dehnung {
 public const float Dauer=5.86f,Ankunft=2.27f;
 public int bein;
 public float richtung=90,neigung=.87f;
 public float grad,anteil;
 public readonly float[] abstand={0,0};
 public static bool Ist(string k)=>k=="beugen"||k=="strecken";
 readonly Spielerin h;
 readonly Skelett r;
 readonly int b1,b2,b3,hals;
 readonly Seite[] seiten=new Seite[2];
 sealed class Seite {
   public int a,b,c,kl,o,e,w,f,zeh;
   public float s;
   public Vector3 schuh,knie,arm,elle,spitze;
   public Quaternion fuss,ober,hand;
   public Seite(Skelett r,int i){
     var m=r.mass.nr;var k=i==0?"_l":"_r";s=i==0?-1:1;
     a=m["thigh"+k];b=m["calf"+k];c=m["foot"+k];
     kl=m["clavicle"+k];o=m["upperarm"+k];e=m["lowerarm"+k];w=m["hand"+k];
     f=m["middle_03"+k];zeh=m["toe2_03"+k];
   }
 }
 public Dehnung(Spielerin x){
   h=x;r=x.rig;var m=r.mass.nr;
   b1=m["spine_01"];b2=m["spine_02"];b3=m["spine_03"];hals=m["neck_01"];
   for(int i=0;i<2;i++)seiten[i]=new Seite(r,i);
 }
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 float spann,stellung,richtungJetzt,neigungJetzt,zeit;
 bool beugen;
 Quaternion lehne;
 public void Stellen(string key,float seconds,float dt){
   zeit=Repeat(seconds,Dauer);
   beugen=key=="beugen";
   float w=r.Uebergang;
   float t=zeit;
   float u=S(.21f,2.18f,t)*(1-S(3.21f,5.51f,t))*w;
   float last=S(.025f,1.175f,t)*(1-S(4.348f,5.79f,t))*w;
   if(t<.12f||dt>.21f){stellung=bein;richtungJetzt=richtung;neigungJetzt=neigung;}
   else{
     stellung=MoveTowards(stellung,bein,dt*1.14f);
     richtungJetzt=MoveTowardsAngle(richtungJetzt,richtung,dt*132f);
     neigungJetzt=MoveTowards(neigungJetzt,neigung,dt*1.45f);
   }
   anteil=u;
   var p=r.stelle;var q=r.drehung;
   foreach(var f in seiten){
      f.schuh=p[f.c];f.knie=p[f.b];f.fuss=q[f.c];
      f.arm=p[f.w]-p[f.o];f.elle=p[f.e]-p[f.o];f.spitze=p[f.f]-p[f.w];
      f.ober=q[f.o];f.hand=q[f.w];
   }
   var hub=h.lagen[5]?1f:0f;
   var theta=richtungJetzt*Deg2Rad;
   var anlehnen=new Vector3(Sin(theta),0,Cos(theta));
   spann=S(.14f,1.953f,t)*(1-S(3.63f,5.573f,t))*w;
   float seite=beugen?0:stellung*last;
   float auf=beugen?0:S(.832f,1.94f,t)*(1-S(3.7f,4.978f,t))*w;
   var stand=seiten[stellung<0?0:1];
   var folge=new Vector3(.016f*last,0,0);
   float ab=S(.19f,1,t)*(1-S(4.88f,5.61f,t))*w;
   if(beugen){
     folge+=new Vector3(.004f*u,-(.23f+.009f*hub)*Pow(u,1.19f),-.139f*Sin(u*1.68f)+.065f*u*u);
     grad=131*u;
   }else{
     float len=Abs(seite);
     float winkel=neigungJetzt*u*(1-.2f*len);
     grad=winkel*Lerp(26,16,Max(-anlehnen.z,0));
     folge+=new Vector3(stand.schuh.x*len*1.13f,-.0205f*len-.009f*ab,stand.schuh.z*len+.018f*ab)
         -anlehnen*(.092f*winkel);
   }
   for(int i=0;i<p.Length;i++)p[i]+=folge;
   if(beugen){
      r.DreheUm(r.becken,Quaternion.AngleAxis(79*u,Vector3.right));
      r.DreheUm(b1,Quaternion.AngleAxis(17*u,Vector3.right));
      r.DreheUm(b2,Quaternion.AngleAxis(19*u,Vector3.right));
      r.DreheUm(b3,Quaternion.AngleAxis(16*u,Vector3.right));
      r.DreheUm(hals,Quaternion.AngleAxis(6.5f*u,Vector3.right));
   }else{
      var achse=Vector3.Cross(Vector3.up,anlehnen);
      lehne=Quaternion.AngleAxis(grad,achse);
      r.DreheUm(r.becken,Quaternion.AngleAxis(.164f*grad,achse)*Quaternion.AngleAxis(-3.64f*seite,Vector3.forward));
      r.DreheUm(b1,Quaternion.AngleAxis(.303f*grad,achse)*Quaternion.AngleAxis(3.79f*seite,Vector3.forward));
      r.DreheUm(b2,Quaternion.AngleAxis(.281f*grad,achse));
      r.DreheUm(b3,Quaternion.AngleAxis(.252f*grad,achse));
      r.DreheUm(hals,Quaternion.AngleAxis(-5*spann,Vector3.right)*Quaternion.AngleAxis(-.43f*grad,achse));
   }
   foreach(var f in seiten){
      float s=f.s;
      float frei=auf*S(.26f,1,-s*stellung);
      Vector3 fuss=f.schuh,pol=f.knie;
      Quaternion rot=f.fuss;
      if(beugen){
         pol+=new Vector3(s*.493f,.006f,.404f)*u;
         r.DreheUm(f.kl,Quaternion.AngleAxis(-s*19*u,Vector3.forward)*Quaternion.AngleAxis(s*6*u,Vector3.up));
      }else{
         fuss+=frei*new Vector3(.086f*s,.235f,-.147f);
         pol+=new Vector3(s*.113f*frei,0,.37f*frei+.067f*last);
         rot=Quaternion.AngleAxis(frei*(hub>0?13:24),Vector3.right)*rot;
         r.DreheUm(f.kl,Quaternion.AngleAxis(s*18.6f*spann,lehne*Vector3.forward));
      }
      r.Kette(f.a,f.b,f.c,fuss,pol,1);
      r.DreheUm(f.c,rot*Quaternion.Inverse(q[f.c]));
   }
 }
 public void Haende(){
   var p=r.stelle;var q=r.drehung;
   for(int i=0;i<2;i++){
      var f=seiten[i];var s=f.s;var o=p[f.o];
      var basisFuss=p[f.zeh]+new Vector3(-s*.008f,h.lagen[5]?.026f:.0185f,.006f);
      var lang=f.spitze.magnitude+.0168f;
      r.DreheUm(f.o,f.ober*Quaternion.Inverse(q[f.o]));
      if(beugen){
         var lauf=(basisFuss-o).normalized;
         var weg=Vector3.Slerp(f.spitze.normalized,lauf,anteil);
         float bogen=Sin(PI*anteil);
         var ziel=Vector3.Lerp(o+f.arm,basisFuss-weg*lang,anteil)+
            new Vector3(s*.089f,.045f,.141f)*bogen;
         var pol=Vector3.Lerp(o+f.elle,ziel+new Vector3(.173f*s,.263f,.135f),anteil);
         r.Kette(f.o,f.e,f.w,ziel,pol,1);
         var dreh=Quaternion.AngleAxis(-s*12f*anteil,weg)*Quaternion.FromToRotation(f.spitze,weg);
         r.DreheUm(f.w,dreh*f.hand*Quaternion.Inverse(q[f.w]));
      }else{
         float winkel=154.5f*spann;
         var dreh=lehne*Quaternion.AngleAxis(s*winkel,Vector3.forward);
         r.DreheUm(f.o,dreh);
         var ziel=o+dreh*f.arm+lehne*new Vector3(-s*.009f,-.004f,.103f)*spann;
         var pol=Vector3.Lerp(p[f.e],o+lehne*new Vector3(s*.179f,.19f,-.115f),spann);
         r.Kette(f.o,f.e,f.w,ziel,pol,1);
         var spitze=Vector3.Slerp(dreh*f.spitze.normalized,lehne*new Vector3(.103f*s,1,.05f),spann);
         var hand=Quaternion.FromToRotation(dreh*f.spitze,spitze)*dreh*f.hand;
         r.DreheUm(f.w,hand*Quaternion.Inverse(q[f.w]));
      }
      var tip=p[f.f]+(p[f.f]-p[f.w]).normalized*.0168f;
      abstand[i]=Vector3.Distance(tip,basisFuss);
   }
   if(beugen)h.tritt.Zehenkontakt(anteil,abstand);
 }
}
}
