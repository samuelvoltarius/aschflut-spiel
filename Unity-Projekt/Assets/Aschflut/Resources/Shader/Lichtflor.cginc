#ifndef ASCHFLUT_LICHTFLOR
#define ASCHFLUT_LICHTFLOR
// The base owns coverage. This second, smaller surface carries the changing
// highlights and drifts above it. Its time comes from the same paused clock.
float _Spaltprobe;
float Wachlicht(float3 p){
 return p.x>0.?max(_Licht.x,_Rutsch.z):max(_Licht.y,_Rutsch.w);
}
float Dunkelflor(){
 return _Lagen.x*step(.5,_Lagen.z)*(1.-step(1.5,_Lagen.z));
}
float Hoehenzug(float3 p,float pulse){
 float2 q=lageRelativ(p)/max(.026,_Passmass.z);
 float phase=.89*_Puls+1.11*sign(p.x)+q.x*.87;
 float wind=.69*sin(phase+.82*q.y)+.31*sin(phase*1.711-1.6*q.y);
 return lerp(.0048+.00105*wind,.0088+.00182*wind,smoothstep(.02,.84,pulse));
}
float4 Lichtflor(float3 p,float3 n,float3 V,float abstand){
 if(_Anatomie>.5||_Diagnose>.5||_Studie>.5||_Nahtprobe>.5||_Schnitt.w>.5)discard;
 // Keine zweite Lichtlage über einem deckenden Oberteil (_Lagen.x=0 heißt Oberteil an).
 if(_Lagen.x<.5)discard;
 float t=Wachlicht(p);
 float dunkel=Dunkelflor();
 if(dunkel<.5&&t<=.0)discard;
 float2 q=lageRelativ(p)/max(.026,_Passmass.z);
 float d=unterseiteVereint(unterseite(p),SchutzDeckung(p,0.));
 clip(1.29-d);
 if(_FindeNaht>.5){
   if(_Spaltprobe<.5||d>.84)discard;
   return float4(172.,abstand,p.x,1.);
 }
 float phase=.92*_Puls+.8*sign(p.x);
 float roll=.5+.5*cos(q.x*2.7+.797*phase);
 float front=.636*d+.041*q.x-.037*q.y;
 float lauf=smoothstep(-.119,.174,t-front)*smoothstep(0.,.143,t);
 float z=q.y+.172*q.x*q.x+.184*sin(1.374*q.x+phase)+.083*sin(q.x*3.86-phase*.82);
 float w=max(.012,.67*fwidth(z));
 float band=0.,strahl=0.,weich=0.;
 [unroll]for(int j=0;j<4;j++){
    float a=phase*(.74+.03*j)+2.021*j;
    float dist=z-.31+.244*j+.108*sin(a+2.35*q.x)+.041*sin(a*.74-4.18*q.x)
                 +.39*(t-1.)*lauf;
    float k=.61+.34*sin(q.x*3.1+a*.61);
    weich+=k*Feder(dist,.217);
    band+=k*Feder(dist,.069+w*.42);
    strahl+=k*Feder(dist,.011+w)*.027/(w+.027);
 }
 float schmal=Feder(z+.12*sin(2.4*q.x-phase*.63),.023+w)*.057/(w+.045);
 float richtung=dot(n,V);
 float seite=smoothstep(-.311,.26,richtung);
 float luft=.94+.043*cos(3.82*q.y+phase)+.075*sin(3.17*q.x+phase);
 float maske=1.-smoothstep(.20,1.205,d*luft+.057*sin(5.*z+phase));
 float rand=1.-smoothstep(.578,1.243,d+.036*sin(q.x*4.+phase));
 float durchs=1.-smoothstep(.21,1.03,d);
 float feather=saturate(.121*weich+.276*band+.66*strahl+.213*schmal);
 // Dieselbe Schwelle wie die Farbfront der Grundlage (Figur.shader): Solange dort das
 // dunkle Tuch noch sichtbar ist (ein<1), bleibt das weiße Schutzlicht unsichtbar.
 float spur=.54*saturate(d)+.036*sin(p.y*203.+p.x*86.)*saturate(d);
 float ein=smoothstep(-.068,.107,t-spur)*smoothstep(0.,.064,t);
 float f=saturate(lauf*1.07)*ein;
 float alpha=lerp(dunkel*(.096*maske+.48*feather*rand),.228*maske+.859*feather*rand,f);
 float3 glanz=lerp(float3(.627,.809,1.),float3(1.,.871,.689),roll);
 float3 farbig=lerp(float3(.219,.168,.247),_Farbe.rgb*.68+.041,.70);
 float3 schatten=farbig*(.84+.42*roll)+float3(.128,.093,.149)*strahl;
 float3 mond=glanz*(.603+.296*band+.801*strahl+.441*schmal+.283*durchs);
 float3 ton=lerp(schatten,mond,f);
 return float4(ton,saturate(alpha)*seite);
}
#endif
