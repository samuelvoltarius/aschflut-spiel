#ifndef ASCHFLUT_DACHSCHNEE
#define ASCHFLUT_DACHSCHNEE
// Schnee auf Dächern, Kisten, Tafeln und Karren. Das Bodenfeld kennt nur das Gelände und meldet unter
// Dächern „überdacht“; hier zählt die gemeinsame Schneehöhe im Freien und die Dachkarte (nur die
// oberste Fläche an einer Stelle bekommt Schnee). Braucht Bodenwetter.cginc davor.
sampler2D _Regendach;float4 _Regendach_TexelSize,_KarteDach;
float _BruchDachSchnee;   // 0..1 aus Bodenwetter.cs, 0 außerhalb des Glockenbruchs
float DachFrei(float3 P,float rand){
   if(_KarteDach.z<=0.)return 1.;
   float2 k=(P.xz-_KarteDach.xy)*_KarteDach.zw+.5*_Regendach_TexelSize.xy;
   if(any(k<0.)||any(k>1.))return 1.;
   float oben=tex2Dlod(_Regendach,float4(k,0.,0.)).r*65.535-32.768;
   return 1.-smoothstep(rand,rand+.30,oben-P.y);
}
// Gibt die Deckung 0..1 zurück und legt sie über Farbe, Normale und Rauheit.
float DachSchnee(float3 P,float3 N,inout float3 base,inout float3 n,inout float rau,inout float metall){
   [branch] if(_BruchDachSchnee<.004||N.y<.2)return 0.;
   float pix=length(float2(length(ddx(P.xz)),length(ddy(P.xz))));
   float fein=1.-smoothstep(.013,.079,pix);
   float grob=BruchPulver(P.xz*3.1+7.3)-.5,flocke=(BruchPulver(P.xz*21.+grob)-.5)*fein;
   float menge=_BruchDachSchnee*smoothstep(.30,.86,N.y)*DachFrei(P,.22);
   // Fugen und Kanten der Schindeln schauen bei wenig Schnee zuerst wieder heraus.
   float form=.62*grob+.40*flocke-.55*saturate(1.-dot(n,N));
   float weiss=smoothstep(.037,.90,menge*1.33+form*.51)*smoothstep(.002,.14,menge);
   base=lerp(base,float3(.636,.711,.806)*(.975+.13*grob+.12*flocke),weiss);
   n=normalize(lerp(n,normalize(N+float3(flocke,0.,grob)*.06),weiss*.86));
   rau=lerp(rau,.82,weiss);metall*=1.-weiss;
   return weiss;
}
#endif
