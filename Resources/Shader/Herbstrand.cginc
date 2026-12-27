#ifndef ASCHFLUT_BLATTMASKE
#define ASCHFLUT_BLATTMASKE
// UVs are deliberately outside [0,1] to distinguish leaves from berries,
// stones, bark and petals in the same mesh. Midrib and lateral veins are
// visible on an individual leaf, not repeated in screen coordinates.
float3 Herbstrand(float2 uv,float3 col,float d) {
 float x=(uv.x-2.)*2.-1.,y=saturate(uv.y);
 float u=abs(x);
 float rib=abs(frac(5.1*y-u*(.73+.411*y))-.45);
 float m=saturate(y/.485)*saturate((1.-y)/.515);
 float w=pow(max(.002,m),1.324)*(1.017-.179*cos(22.*y+x*.71)-.085*sin(57.*y+x*3.)+.057*sin(y*14.));
 float edge=saturate((w-u)*23.);
 clip(w-u);
 float vein=exp2(-abs(92.*x))+.328*exp2(-rib*21.)*saturate(1.-u);
 float tint=.94+.146*x+.231*edge+.12*sin(12.*(y+x));
 return col*lerp(1.,tint*.862+vein*(.412+.31*y),1.-smoothstep(2.,11.,d));
}
#endif
