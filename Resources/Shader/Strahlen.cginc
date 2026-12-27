#ifdef ASCH_DXR
#include "UnityRayQuery.cginc"
RaytracingAccelerationStructure _Saal;
StructuredBuffer<uint2> _Oberflaechen;
float3 unpackAsch(uint v){return float3(v&255,(v>>8)&255,(v>>16)&255)*(1./255.);}
float frei(float3 p,float3 direction,float T){
 RayDesc ray;ray.Origin=p;ray.Direction=direction;ray.TMin=.008;ray.TMax=T;
 const uint flags=RAY_FLAG_FORCE_OPAQUE|RAY_FLAG_ACCEPT_FIRST_HIT_AND_END_SEARCH;
 UnityRayQuery<flags> q;
 q.TraceRayInline(_Saal,RAY_FLAG_NONE,255,ray);
 while(q.Proceed()){}
 return q.CommittedStatus()==COMMITTED_TRIANGLE_HIT?0.:1.;
}
float4 spiegelBild(float3 p,float3 direction,float3 key){
 RayDesc ray;ray.Origin=p;ray.Direction=direction;ray.TMin=.018;ray.TMax=33.;
 UnityRayQuery<RAY_FLAG_FORCE_OPAQUE> q;
 q.TraceRayInline(_Saal,RAY_FLAG_NONE,255,ray);
 while(q.Proceed()){}
 float3 env=lerp(_BottomLight,_TopLight,saturate(direction.y*.625+.375))*.47;
 if(q.CommittedStatus()==COMMITTED_TRIANGLE_HIT){
   float t=q.CommittedRayT();
   uint inst=q.CommittedInstanceID();
   if((inst&0x800000u)!=0u){
      float3 dynamicTint=float3((inst>>14)&127,(inst>>7)&127,inst&127)/127.;
      float3 hit=p+t*direction;
      float3 dynLit=_TopLight*.61+_LightColor0.rgb*.106;
      [loop] for(int j=0;j<min(5,_Amount);j++){
       float3 l=_Point[j].xyz-hit;
       float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);
       dynLit+=_Power[j].rgb*(.153*cut*cut/(.38+d2));
      }
      return float4(dynamicTint*dynamicTint*dynLit,t);
   }
   uint2 w=_Oberflaechen[inst+q.CommittedPrimitiveIndex()];
   float3 pigment=unpackAsch(w.x);
   float emission=float((w.x>>24)&1);
   uint tag=w.x>>25;
   float3 base=pigment*pigment*lerp(1.1,20.,emission);
   float3 N=normalize(mul((float3x3)q.CommittedObjectToWorld3x4(),unpackAsch(w.y)*2.-1.));
   if(dot(N,direction)>0.) N=-N;
   float3 P=p+t*direction;
   float3 incoming=lerp(_BottomLight,_TopLight,.48+.49*N.y)+_LightColor0.rgb*max(0.,dot(N,key))*.32;
   [loop]for(int k=0;k<min(_Amount,10);k++){
     float3 l=_Point[k].xyz-P;
     float d2=dot(l,l),a=saturate(1.-d2*_Point[k].w);
     incoming+=_Power[k].rgb*(a*a/(.61+d2))*(.016+.29*saturate(dot(N,l)*rsqrt(d2+.0001)));
   }
   float3 result=base*lerp(incoming,.26,emission);
   return float4(lerp(result,env,smoothstep(17.,36.,t)),t);
 }
 return float4(env,40.);
}
#endif
