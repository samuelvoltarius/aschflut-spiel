#ifndef ASCHFLUT_KURVEN
#define ASCHFLUT_KURVEN
StructuredBuffer<uint> _Kurven;
float3 bindMM(uint k,uint j){
 uint a=_Kurven[k+5+j*2],b=_Kurven[k+6+j*2];
 return float3(f16tof32(a),f16tof32(a>>16),f16tof32(b));
}
float3 lokal(float3 x){return float3(-x.x,x.y+1700.,x.z)*.001;}
float4 signatur(uint k){return asfloat(uint4(_Kurven[k],_Kurven[k+1],_Kurven[k+2],_Kurven[k+3]));}
// Hair displacement is expressed in millimetres of the unscaled head frame.
// The vertex stage and the ray query must agree about position AND tangent.
uint _Gebunden;
StructuredBuffer<float4> _Ketten;
uint wurzel(uint id){
 return id*9u+8u*(id-min(id,_Gebunden));
}
float3 bogen(uint id,uint j){
 uint sh=id<_Gebunden?3u:2u;
 uint z=min(j>>sh,(64u>>sh)-1u);
 uint i=wurzel(id)+z;
 float a=(float)j/(1u<<sh)-(float)z;
 return lerp(_Ketten[i].xyz,_Ketten[i+1].xyz,a);
}
float3 haarMM(uint id,uint j){return bindMM(id*135,j)+bogen(id,j);}
#endif
