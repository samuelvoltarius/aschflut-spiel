#ifndef ASCHFLUT_SICHTSCHUTZ
#define ASCHFLUT_SICHTSCHUTZ
// Sichtschutz als feines Tuch: ein dünnes, mattes Stoffstück liegt über den
// nötigsten Stellen (Warzenhof/Warze, Vulva, Anus). Feine Leinenstruktur,
// weiche Fältchen, schmaler Saum am Rand; kein Leuchten, nicht durchsichtig.
// Eigene Datei; Schalter _Sichtschutz (0 aus, 1 an).
float _Sichtschutz;
float SchutzEll(float px,float py,float cx,float cy,float rx,float ry){
 float dx=(px-cx)/rx,dy=(py-cy)/ry;return sqrt(dx*dx+dy*dy);
}
// Liefert Tuchrelief (Meter) an q; deckt dieselben Masken ab wie Sichtschutz().
float SchutzHoehe(float3 q){
 float ax=abs(q.x);
 float vorne=smoothstep(.012,.040,q.z),back=smoothstep(.016,.030,-q.z);
 float cover=0.,uu=0.,vv=0.,wv=0.;
 // Brust
 {
  float2 anker=_Id==0?float2(.1149,1.3699):_Id==1?float2(.1150,1.3650):float2(.1076,1.3733);
  float rA=_Id==0?.0270:_Id==1?.0285:.0255;
  float cdx=ax-anker.x,cdy=q.y-anker.y;float cr=length(float2(cdx,cdy));
  float bgate=smoothstep(.112,.158,q.z),re=cr/rA;
  // Ruhiger Rand genau am freigegebenen Radius: kein Rauschen, keine Keulen
  // und keine seitliche Verbreiterung über die Schutzradien hinaus.
  float kc=1.;
  float cb=(1.-smoothstep(kc,kc+.03,re))*bgate;
  if(cb>0.){cover=cb;uu=cdx/rA;vv=cdy/rA;wv=re/kc;}
 }
 // Vulva
 if(vorne>.001){
  float vy0=_Id==0?.9410:_Id==1?.9420:.9426;
  float vs=_Id==0?.97:_Id==1?1.0:1.04;
  float x=q.x/vs,y=((q.y-vy0)*1.25)/vs;
  float es=SchutzEll(x,y,0.,.0140,.0124,.0310);
  float wv2=mottling(q*610.+float3(7.3,3.9,1.1))-.5;
  float esw=es+.14*wv2+.035*sin(atan2(y-.0140,x)*5.+.4);
  float cv=(1.-smoothstep(.93,1.03,esw))*vorne;
  if(cv>cover){cover=cv;uu=x/.0124;vv=(y-.0140)/.0310;wv=esw;}
 }
 // Anus
 if(back>.001){
  float anY=_Id==0?.9455:_Id==1?.9460:.9462;
  float as_=_Id==0?1.0:_Id==1?1.04:1.08;
  float au=q.x/as_,av=(q.y-anY)*2.08;
  float ar=sqrt(au*au+av*av)/as_;
  float wa=mottling(q*640.+float3(1.9,5.5,.6))-.5;
  float ka=1.+.10*wa;
  float ca=(1.-smoothstep(.94*ka,1.06*ka,ar/.0170))*back;
  if(ca>cover){cover=ca;uu=au/.0170;vv=av/.0170;wv=ar/(.0170*ka);}
 }
 if(cover<=.001)return 0.;
 float winkel=atan2(vv,uu);
 float faltenN=mottling(q*180.+float3(2.2,8.1,4.4));
 float falte=sin(6.283*(uu*.85+vv*.30+.20*sin(vv*2.2+winkel*.6))+1.5*faltenN)
            +.55*sin(6.283*(uu*1.55-vv*.70+.15*sin(uu*2.7+winkel*.5))+.8+1.2*faltenN);
 float weft=sin(6.283*26.*uu+.7*sin(9.*vv))*sin(6.283*26.*vv+.7*sin(9.*uu));
 float saum=smoothstep(.80,.93,wv)*(1.-smoothstep(.955,.995,wv));
 float randabfall=1.-smoothstep(.70,1.0,wv);
 float relief=.00070*falte*randabfall*(1.-.6*saum)+.00038*saum+.00010*weft;
 return relief*cover;
}
// Nur die Deckung (0..1) desselben Tuchs, mit denselben Ankern und Randformen
// wie Sichtschutz() und SchutzHoehe(). Keine Farbe, kein Relief, kein Schalter:
// Figur.shader vereinigt sie per max() mit unterseite() und färbt einmal.
float SchutzDeckung(float3 q,float oral){
 if(oral>.05)return 0.;
 float ax=abs(q.x);
 bool brust=ax>.05&&ax<.18&&q.y>1.29&&q.y<1.45&&q.z>.10;
 bool becken=ax<.05&&q.y>.915&&q.y<.995&&q.z>-.08&&q.z<.125;
 if(!brust&&!becken)return 0.;
 float cover=0.;
 float vorne=smoothstep(.012,.040,q.z),back=smoothstep(.016,.030,-q.z);
 if(brust){
  float2 anker=_Id==0?float2(.1149,1.3699):_Id==1?float2(.1150,1.3650):float2(.1076,1.3733);
  float rA=_Id==0?.0270:_Id==1?.0285:.0255;
  float cdx=ax-anker.x,cdy=q.y-anker.y;float cr=length(float2(cdx,cdy));
  float bgate=smoothstep(.112,.158,q.z),re=cr/rA;
  // Ruhiger Rand genau am freigegebenen Radius: kein Rauschen, keine Keulen
  // und keine seitliche Verbreiterung über die Schutzradien hinaus.
  float kc=1.;
  cover=(1.-smoothstep(kc,kc+.03,re))*bgate;
 }
 if(vorne>.001){
  float vy0=_Id==0?.9410:_Id==1?.9420:.9426;
  float vs=_Id==0?.97:_Id==1?1.0:1.04;
  float x=q.x/vs,y=((q.y-vy0)*1.25)/vs;
  float es=SchutzEll(x,y,0.,.0140,.0124,.0310);
  float wv2=mottling(q*610.+float3(7.3,3.9,1.1))-.5;
  float esw=es+.14*wv2+.035*sin(atan2(y-.0140,x)*5.+.4);
  cover=max(cover,(1.-smoothstep(.93,1.03,esw))*vorne);
 }
 if(back>.001){
  float anY=_Id==0?.9455:_Id==1?.9460:.9462;
  float as_=_Id==0?1.0:_Id==1?1.04:1.08;
  float au=q.x/as_,av=(q.y-anY)*2.08;
  float ar=sqrt(au*au+av*av)/as_;
  float wa=mottling(q*640.+float3(1.9,5.5,.6))-.5;
  float ka=1.+.10*wa;
  cover=max(cover,(1.-smoothstep(.94*ka,1.06*ka,ar/.0170))*back);
 }
 return cover<=.001?0.:cover;
}
#endif
