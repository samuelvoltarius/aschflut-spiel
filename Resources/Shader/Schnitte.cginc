#ifndef ASCHFLUT_RISS
#define ASCHFLUT_RISS
float _Nahtzahl;
float4 _Rissort[24],_Rissweg[24];
// The same rejection is used in the visible and material-ID passes. The
// radii are measured in metres in the rest chart, independent of the zoom.
void Fadenbruch(float3 p,inout float3 c,inout float r,inout float metal,inout float alpha){
 float kante=1.;
 [loop]for(int j=0;j<(int)_Nahtzahl;j++){
   float4 x=_Rissort[j];float3 rel=p-x.xyz;
   if(dot(rel,rel)>x.w*x.w+.000108)continue;
   float4 dir=_Rissweg[j];
   float entlang=dot(rel,dir.xyz);
   float winkel=entlang*722.+j*3.86;
   float3 quer=rel-entlang*dir.xyz;
   float weich=saturate(1.-abs(entlang)/x.w);
   float ausfransen=.00032*sin(winkel)+.00031*sin(winkel*2.7)+.00013*cos(winkel*5.2);
   float d=max(abs(entlang)-x.w,length(quer)-dir.w*sqrt(weich)-ausfransen);
   kante=min(kante,d);
 }
 if(kante<0.)discard;
 float saum=1.-smoothstep(.0,.00161,kante);
 float garn=1.-smoothstep(.00017,.00039,abs(kante-.00044));
 c=lerp(c,c*1.41+float3(.058,.046,.039)*garn,saum);
 alpha=max(alpha,.724*saum);metal*=1.-saum;r=lerp(r,.81,saum);
}
#endif
