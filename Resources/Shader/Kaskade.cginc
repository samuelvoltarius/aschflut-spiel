#ifndef ASCHFLUT_KASKADE
#define ASCHFLUT_KASKADE
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "Dunst.cginc"

// _Strom = travel time, delayed runoff, snow cover and current rainfall.
// Noise channels are coarse eddies, choppy details, air cells, fine spray.
sampler2D _Wirbel;
// _Abfluss = local discharge 0..1, relative speed, relative width (1 = dry original), cascade foam.
float4 _Strom,_Fallwind,_Abfluss;
float3 _TopLight,_BottomLight,_FogWater;
float _Gewitter;
struct Zulauf {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float4 uv:TEXCOORD0;
    float4 q:TEXCOORD1;
};

float3 Felslicht(float n,float deckung){
    float3 himmel=_TopLight*(1.09+.18*n)+_BottomLight*.185;
    float3 sonne=_LightColor0.rgb*(.074+.303*n)*deckung;
    return himmel+sonne;
}

// Same rising haze, warm light and storm response as the solid granite.
float4 ImDunst(float3 farbe,float alpha,float3 P,float3 V){
    float d=distance(P,_WorldSpaceCameraPos);
    float h=(1.-smoothstep(1.,21.,P.y))*_DunstSonne.w;
    float low=.275*h+.23*_Gewitter;
    float farD=max(0.,d-6.);
    float air=1.-exp2(-farD*(.0051+.0102*low+.000046*farD));
    float3 mist=BruchSchleier(_FogWater,normalize(_WorldSpaceLightPos0.xyz),V,d,_Gewitter);
    alpha=saturate(alpha);
    return float4(lerp(farbe,mist,air)*alpha,alpha);
}
#endif
