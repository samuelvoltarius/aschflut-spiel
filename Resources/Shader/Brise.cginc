#ifndef ASCHFLUT_BRISE
#define ASCHFLUT_BRISE
// World-space, shared by canopy, meadow, standards and loose leaves.
// xy points downwind on the xz plane. z is wind speed, w is simulation time.
float4 _Talwind;
float _Talboden;
float4 _Talspur[12]; // Centre x,z, radius, strength. The last three are animals.
float4 _Talast[6];  // local impulse on touched stems, including damped rebound
float BruchBoee(float2 p) {
 float q=dot(p,_Talwind.xy);
 float n=dot(p,float2(-_Talwind.y,_Talwind.x));
 float t=_Talwind.w;
 float slow=sin(.217*q-.854*t+1.18*sin(.132*n+.473*t));
 float b=sin(.661*q-.253*n-2.67*t+1.11*slow)+.61*sin(.423*q+.575*n-1.837*t);
 return .27+.28*slow+.19*b+.72*pow(saturate(.51+.45*slow+.136*b),3.);
}
float2 BruchKrone(float3 p,float w) {
 float t=_Talwind.w;
 float b=BruchBoee(p.xz+p.y*.352);
 float flutter=sin(3.14*p.x+2.791*p.z+1.481*p.y-t*4.31);
 return w*(.151+.062*_Talwind.z)*(_Talwind.xy*(b+.123*flutter)+
 .069*float2(-_Talwind.y,_Talwind.x)*sin(2.33*t+p.z*2.7));
}
float2 BruchStoss(float2 p,float4 st) {
 float2 r=p-st.xy;
 float d2=dot(r,r);
 float k=saturate(1.-d2*st.z);
 return r*rsqrt(.012+d2)*(k*k*(2.5-1.5*k)*st.w);
}
float2 BruchAst(float3 p) {
 float2 d=0;
 [unroll] for(int i=0;i<6;i++)d+=BruchStoss(p.xz,_Talast[i]);
 return d*saturate(2.46-abs(p.y-_Talboden));
}
// Canopy LOD bands share the anchor and scale metric with Hain.Sicht.
float _LodNah,_LodMittel,_LodEnde,_LodBand0,_LodBand1,_LodBand2,_LodHoch,_LodFov,_LodStufe;
float3 _LodAuge;
float3 BruchAnker() {
 float s=length(unity_ObjectToWorld._m00_m10_m20);
 return unity_ObjectToWorld._m03_m13_m23+float3(0.,s*_LodHoch*.47,0.);
}
float3 BruchGewichte() {
 float s=length(unity_ObjectToWorld._m00_m10_m20);
 float3 d=BruchAnker()-_LodAuge;
 float e=sqrt(dot(d,d))*_LodFov/clamp(.57+.43*s,.811,1.18);
 float t0=saturate((e-(_LodNah-_LodBand0))/max(2.*_LodBand0,.0001));
 t0=t0*t0*(3.-2.*t0);
 float t1=saturate((e-(_LodMittel-_LodBand1))/max(2.*_LodBand1,.0001));
 t1=t1*t1*(3.-2.*t1);
 float t2=saturate((e-(_LodEnde-_LodBand2))/max(_LodBand2,.0001));
 t2=t2*t2*(3.-2.*t2);
 return float3(1.-t0,min(t0,1.-t1),min(t1,1.-t2));
}
float BruchRaster(float2 p) {
 return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715))));
}
float2 BruchSpanne(float3 w,float stufe) {
 float lo=stufe<.5?0.:(stufe<1.5?w.x:w.x+w.y);
 float hi=stufe<.5?w.x:(stufe<1.5?w.x+w.y:w.x+w.y+w.z);
 return float2(lo,min(hi,1.));
}
float BruchDither(float2 span,float2 p) {
 float r=BruchRaster(p);
 return r>=span.x&&r<span.y?1.:-1.;
}
#endif
