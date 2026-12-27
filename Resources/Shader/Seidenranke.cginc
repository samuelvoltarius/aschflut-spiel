#ifndef SEIDENRANKE_CGINC
#define SEIDENRANKE_CGINC
// Seidenranke: örtliche Mikrostickerei im Ruheraum (Meter). Feine Rankenblätter,
// kleine Satinstiche und schmale Leiterstiche; nur der Faden selbst hebt Deckung
// und Ton, weich über wenige Millimeter auslaufend. Keine Flächenfüllung, keine
// Schleier über Tüll, nur Alpha-Erhöhung, nie Verringerung.

// Weicher Strich: d = Abstand zur Mittellinie, w = halbe Breite, aa = Kantenbreite.
float srStrich(float d,float w,float aa){return 1.-smoothstep(w-aa,w+aa,d);}

// Eine Rankenreihe entlang a (Periode L). Blätter wechseln die Seite und sind
// in Laufrichtung gefegt. stamm = Ranke, glanz = erhabener Satinwert, ader = Mittelrippe.
float srRanke(float a,float b,float L,float amp,float lang,float breit,float fege,
              float aa,float var,out float stamm,out float glanz,out float ader){
 float i=floor(a/L);
 float f=a/L-i-.5;
 float vb=b-amp*sin(a*(6.2831853/(L*2.5))+var);
 stamm=srStrich(abs(vb),L*.034,aa);
 float seite=frac(i*.5)<.25?1.:-1.;
 float l=L*lang*(.8+.4*frac(i*.618+var));
 float cx=vb*seite;
 float x=cx/l-.5;
 float h=saturate(1.-4.*x*x);
 float cy=(f+.25)*L+fege*cx;
 float w=L*breit*h;
 float blatt=(1.-smoothstep(-aa,aa,abs(cy)-w))*saturate(h*8.);
 ader=srStrich(abs(cy),L*.011,aa)*blatt;
 float stich=1.-.2*saturate(1.-aa*700.)*(.5+.5*sin(cx*1900.));
 glanz=blatt*(.55+.45*saturate(1.-abs(cy)/(w+aa)))*stich;
 return max(blatt,stamm);
}

// Feine Leiterstiche: zwei dünne Schnüre mit kurzen Querstichen, weich im Takt.
float srLeiter(float a,float b,float sp,float amp,float period,float var,float aa){
 float phase=a*(6.2831853/(period*5.))+var;
 float b0=b-amp*sin(phase);
 float w=.00034;
 float schiene=max(srStrich(abs(b0),w,aa),srStrich(abs(b0-sp),w,aa));
 float f=frac(a/period+var*.37)-.5;
 float quer=srStrich(abs(f)*period,w*1.06,aa)*srStrich(abs(b0-sp*.5),sp*.5,aa);
 return max(schiene,quer);
}

void Seidenranke(float3 p,float2 q,float schnitt,float3 farbe,float nass,float deckung,float bereich,
                 inout float3 ton,inout float alpha,inout float rau){
 float s=floor(schnitt+.5);
 float oben=step(1.13,p.y);
 // Pixelgröße in Metern: Kanten weich, feine Fadenstruktur erst bei Auflösung.
 float2 fw=fwidth(q);
 float aa=clamp((fw.x+fw.y)*.72,.00022,.006);
 float huelle=saturate(bereich);
 huelle=huelle*huelle*(3.-2.*huelle);
 if(huelle<.002)return;
 float w=.44+.31*s+oben*.29;
 float ca=cos(w),sa=sin(w);
 float sk=1.+.10*sin(s*2.3);
 float a=dot(q,float2(ca,sa))+s*.0713;
 float b=dot(q,float2(-sa,ca))+s*.0337;
 b+=.006*sin(a*24.+s*1.7);
 a+=(1.-oben)*.16*q.x;
 // Zwei feine Rankenreihen: kurze, schmale Blätter mit dünnem Stiel.
 float st1,gl1,ad1,st2,gl2,ad2;
 float l1=srRanke(a,b,.0175*sk,.0031*sk,.84,.095,.52,aa,s*.9,st1,gl1,ad1);
 float l2=srRanke(a+.009,-b+.006,.0105*sk,.0019*sk,.80,.082,.5,aa,s*1.3+2.,st2,gl2,ad2);
 float blatt=max(l1,l2*.9);
 // Schmale Leiterstiche als fortlaufende Spitzenkante, kein breites Band.
 float le1=srLeiter(a+.004,b+.0072,.0023*sk,.0015*sk,.0088*sk,s*.7+.4,aa);
 float le2=srLeiter(a-.006,b+.0105,.0020*sk,.0013*sk,.0071*sk,s*1.1+1.9,aa);
 float faden=saturate(max(blatt,max(le1*.92,le2*.86))*huelle);
 float glanz=max(gl1,max(gl2*.9,max(le1,le2)*.62));
 float ader=max(ad1,ad2);
 if(faden>.0005){
  // Feine Stichriffel nur solange sie auflösbar ist; keine dunklen Füllflächen.
  float fein=saturate(1.-aa*620.);
  float riffel=.5+.5*sin(a*2100.+b*430.+s*1.3);
  float lich=saturate(glanz*(.76+.24*fein*riffel)*(1.-.22*ader));
  float lum=dot(farbe,float3(.299,.587,.114));
  float hell=saturate(lum*2.6);
  float3 fadenTon=ton*lerp(1.06+.50*lich,1.+.14*lich,hell)+farbe*lerp(.08+.10*lich,.02+.03*lich,hell);
  fadenTon*=1.-.16*nass;
  ton=lerp(ton,fadenTon,faden);
  // Faden trägt nur örtlich Deckung; der Stoff außerhalb bleibt unberührt.
  alpha=max(alpha,alpha+(1.-alpha)*faden*.58);
  float rauFaden=lerp(.72,.34,lich)*(1.-.35*nass);
  rau=lerp(rau,rauFaden,faden);
 }
}
#endif
