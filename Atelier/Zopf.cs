using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Frisur {
 readonly Vector3[] leitachsen=new Vector3[16],bogen=new Vector3[16],tempoBogen=new Vector3[16];
 readonly Vector4[] flechte=new Vector4[16];
 bool zeigen,hatZopf;
 int pendel=-1;
 public float Neigung {get;private set;}
 public float Schwanz {get;private set;}
 public float Seitneigung {get;private set;}
 internal GraphicsBuffer Anzeige=>zeigen?vorschlag:ketten;
 void Leitlinie(uint[] roh){
    if(gast!=null&&!gast.meer)return;
    for(int k=0;k<roh.Length;k+=135*11){
       if(roh[k+4]!=3)continue;
       hatZopf=true;
       Vector3 P(int j){
         uint a=roh[k+5+j*8],b=roh[k+6+j*8];
         return new Vector3(HalfToFloat((ushort)a),HalfToFloat((ushort)(a>>16)),HalfToFloat((ushort)b));
       }
       var vor=P(0);
       for(int j=0;j<16;j++){
         var p=P(j+1);leitachsen[j]+=p-vor;vor=p;
       }
    }
    for(int j=0;j<16;j++)leitachsen[j].Normalize();
 }
 void Geflecht(Quaternion inv,float dt,bool init){
   zeigen=false;
   if(!hatZopf)return;
   var g=Umkehr(inv,Vector3.down);
   // The scalp blocks a direct swing through the head. Route the tie
   // along one flank of the head, then progressively align to gravity.
   Neigung=Atan2(g.z,-g.y)*Rad2Deg;
   float ab=SmoothStep(0,1,InverseLerp(24,92,Neigung));
   float seitlich=SmoothStep(0,1,InverseLerp(.12f,.606f,Abs(g.x)))*.728f*g.x;
   float eis=Feuchte.eis*Feuchte.haar;
   float daempfung=1.48f+.43f*Feuchte.haar+.36f*eis;
   float steif=1-.27f*eis;
   // Wet braid weighs more: hangs further toward gravity and swings slower.
   float nassZug=.22f*Feuchte.haar*(1-ab);
   int n=Clamp(CeilToInt(dt*187),1,24);
   float h=dt/n;
   float maxW=0;
   var weg=new Vector3(wahl==2?1:-1,.246f*g.y,-.24f);
   for(int j=0;j<16;j++){
      float k=j/15f;
      float offen=SmoothStep(0,1,InverseLerp(.063f,.45f,k));
      var ziel=Vector3.Lerp(weg,g,offen).normalized;
      var inRuhe=(leitachsen[j]+Vector3.right*(seitlich*Lerp(.236f,1,k))).normalized;
      var soll=Vector3.Lerp(inRuhe,ziel,(ab+nassZug)*steif).normalized;
      float w=Lerp(26.1f,13.8f,k)*(1-.12f*Feuchte.haar);
      if(init){bogen[j]=soll;tempoBogen[j]=Vector3.zero;}
      else for(int it=0;it<n;it++){
          tempoBogen[j]+=h*w*(w*(soll-bogen[j])-daempfung*tempoBogen[j]);
          bogen[j]+=h*tempoBogen[j];
      }
      var q=Quaternion.FromToRotation(leitachsen[j],bogen[j].normalized);
      flechte[j]=new Vector4(q.x,q.y,q.z,q.w);
      maxW=Max(maxW,q.x*q.x+q.y*q.y+q.z*q.z);
   }
   Schwanz=Vector3.Angle(leitachsen[15],bogen[15]);Seitneigung=Vector3.Angle(g,bogen[15]);
   if(maxW<.00000016f)return;
   if(pendel<0){
      pendel=sim.FindKernel("Geflecht");
      sim.SetBuffer(pendel,"_Kurven",punkte);
      sim.SetBuffer(pendel,"_Probe",vorschlag);
   }
   sim.SetVectorArray("_Geflecht",flechte);
   sim.SetBuffer(pendel,"_Ketten",ketten);
   // The predictor scratch array is free after the last constraint pass.
   // Render, RT and water all consume the same resulting knot positions.
   sim.Dispatch(pendel,(this.n+63)/64,1,1);
   zeigen=true;
 }
}
}
