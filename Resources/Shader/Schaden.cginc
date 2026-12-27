#ifndef ASCHFLUT_SCHADEN
#define ASCHFLUT_SCHADEN
// No coverage test on the body pass. Broken threads expose a separate
// depth-writing magic costume. Only its radiance is animated.
float4 _Brandspur, _Brandstatus, _FunkeL, _FunkeR, _FunkeV, _FunkeH;
float4 spurInnen(float3 p){
 return p.y>1.10?(p.x>0.?_FunkeL:_FunkeR):(p.z<0.?_FunkeH:_FunkeV);
}
float glimmen(float3 p){
 return p.y>1.10?(p.x>0.?_Feuer.x:_Feuer.y):(p.z<0.?_Feuer.w:_Feuer.z);
}
float Feder(float v,float breit){
 return exp2(-v*v/max(1e-8,breit*breit));
}
void Ascherand(float3 p,float2 uv,inout float3 c,inout float3 emission,inout float metall,inout float alpha){
 float4 brand=_Brandspur;
 float flamme=_Brandstatus.y;
 bool frei=_Brandstatus.x>1.5;
 if(_Art==21||_Art==23){
   brand=spurInnen(p);flamme=glimmen(p);
 }else if(_Brandstatus.x<.5)return;
 if(brand.w<=.00001)return;
 float2 q=frei?uv:float2(p.x+.373*p.z,p.y+.247*p.z);
 float2 gewebe=frei?q*float2(.354,.916):q;
 float ab=frei?length(q-brand.xy):length(p-brand.xyz);
 float faser=Faser(gewebe*53.+.58*Faser(gewebe*13.))-.5;
 float flusen=Faser(gewebe*201.)-.5;
 float zunder=Faser(gewebe*479.)-.5;
 float uneben=faser*.0053+flusen*.00182+zunder*.00086;
 float rand=(ab-brand.w)*(frei?.706:1.)+uneben;
 if(rand<0.)discard;
 float kantenlicht=1.-smoothstep(.0,.0041,rand);
 float glanz=1.-smoothstep(.0,.00173,rand);
 float rus=1.-smoothstep(.0012,.0113,rand);
 float flackern=.72+.21*sin(gewebe.x*177.+_Puls*16.+faser*4.2)+.18*flusen;
 c=lerp(c,float3(.019,.006,.003)*(.7+faser),rus);
 metall*=1.-rus;alpha=max(alpha,rus*.91);
 emission+=flamme*flackern*(float3(2.4,.267,.016)*(.073*rus+kantenlicht)+float3(3.21,1.37,.187)*glanz);
}
#endif
