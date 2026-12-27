#ifndef ASCH_ABEND
#define ASCH_ABEND
// Himmel und Fernton für Kloster und Hafen. Der Dunst der Häuser endet genau in dieser Farbe.
float4 _HimmelRichtung;
float3 AbendTon(float3 d,float3 horizont,float hafen){
   float2 s=normalize(_HimmelRichtung.xz+float2(.0001,0.));
   float hin=saturate(.5+.5*dot(normalize(d.xz+float2(.0001,0.)),s));
   float tief=1.-smoothstep(-.02,.42,d.y);
   float3 oben=lerp(float3(.010,.018,.044),float3(.030,.072,.150),hafen);
   float3 schein=lerp(float3(.052,.026,.070),float3(.40,.185,.085),hafen)*pow(hin,3.)*pow(tief,2.2);
   return lerp(oben,horizont*lerp(1.12,1.18,hafen),pow(tief,1.35))+schein;
}
#endif
