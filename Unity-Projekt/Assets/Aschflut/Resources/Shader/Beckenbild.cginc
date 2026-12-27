#ifndef ASCHFLUT_BECKENBILD
#define ASCHFLUT_BECKENBILD
// Becken: Vulva (vorn) und Anus (hinten) als eigenständiges Hautdetail.
// Liegt bewusst in einer eigenen Datei. Alle Angaben in Restkoordinaten
// der Haut (Meter): q.x seitlich, q.y Höhe, q.z vorn. Werte je Figur
// (_Id 0 Seraphine, 1 Lyra, 2 Aurelia).
//
// Das Grundnetz ist an dieser Stelle glatt; Form und Farbe entstehen als
// Relief (Höhenfeld + Oberflächengradient) und Pigmentierung relativ zum
// individuellen Hautton. Die Oberfläche bleibt dabei die des Grundnetzes.
float BeckenGauss(float x,float s){float t=x/s;return exp(-t*t);}
float BeckenEll(float px,float py,float cx,float cy,float rx,float ry){
 float dx=(px-cx)/rx,dy=(py-cy)/ry;return sqrt(dx*dx+dy*dy);
}
float BeckenHoehe(float3 q){
 float vy0=_Id==0?.9410:_Id==1?.9420:.9426;
 float vs=_Id==0?.97:_Id==1?1.0:1.04;
 float anY=_Id==0?.9455:_Id==1?.9460:.9462;
 float as_=_Id==0?1.0:_Id==1?1.04:1.08;
 float x=q.x/vs,y=((q.y-vy0)*1.25)/vs;
 float vorne=smoothstep(.012,.040,q.z),back=smoothstep(.016,.030,-q.z);
 float h=0.;
 if(vorne>.001){
  float mx=(abs(x)-.0140)/.0110,my=(y-.0120)/.0270;
  float hh=.0006*exp(-(mx*mx+my*my));                       // äußere Schamlippen
  float e=BeckenEll(x,y,0.,.0145,.0085,.0235);
  float al=1.-smoothstep(.78,1.08,e);
  hh+=.0018*BeckenGauss(abs(x)-.0038,.0023)*al;              // innere Schamlippen
  hh-=.0014*BeckenGauss(x,.0009)*al;                         // Mittellinie
  hh-=.0026*(1.-smoothstep(.60,1.05,BeckenEll(x,y,0.,.0050,.0042,.0080)))*al; // Scheideneingang
  hh+=.0022*(1.-smoothstep(.55,1.05,BeckenEll(x,y,0.,.0358,.0056,.0052)));    // Klitorisvorhaut
  hh+=.0010*(1.-smoothstep(.35,1.05,BeckenEll(x,y,0.,.0368,.0021,.0025)));    // Eichel
  h+=hh*vorne;
 }
 if(back>.001){
  float au=q.x/as_,av=(q.y-anY)*2.08;
  float r=sqrt(au*au+av*av)/as_;
  float ang=atan2(av,au);
  float rn=r/.0150;
  float anal=1.-smoothstep(.30,1.02,rn);
  float radial=cos(ang*10.+0.7*sin(2.*ang+0.5))*(1.-smoothstep(.20,1.0,rn))*(1.-smoothstep(.10,.24,rn));
  float pore=1.-smoothstep(.55,1.05,r/.0044);
  h+=(.0010*anal+.00065*radial-.0024*pore)*back;
 }
 return h;
}
void Beckenbild(float3 q,float oral,float3 positionWS,
                inout float3 normal,inout float3 albedo,inout float rau){
 if(oral>.05)return;
 if(abs(q.x)>.05||q.y<.915||q.y>.995||q.z<-.08||q.z>.125)return;
 float3 qx=ddx(q),qy=ddy(q);
 float3 px=ddx(positionWS),py=ddy(positionWS);
 float flaeche=max(length(fwidth(q.xy)),.000002);
 float feinheit=1.-smoothstep(.0008,.0022,flaeche);
 float reliefNah=1.-smoothstep(.0035,.011,flaeche);
 float vy0=_Id==0?.9410:_Id==1?.9420:.9426;
 float vs=_Id==0?.97:_Id==1?1.0:1.04;
 float anY=_Id==0?.9455:_Id==1?.9460:.9462;
 float as_=_Id==0?1.0:_Id==1?1.04:1.08;
 float vorne=smoothstep(.012,.040,q.z),back=smoothstep(.016,.030,-q.z);
 float x=q.x/vs,y=((q.y-vy0)*1.25)/vs;
 float e=BeckenEll(x,y,0.,.0145,.0085,.0235);
 float al=(1.-smoothstep(.78,1.08,e))*vorne;
 float mx=(abs(x)-.0140)/.0110,my=(y-.0120)/.0270;
 float majora=exp(-(mx*mx+my*my))*vorne;
 float ridge=BeckenGauss(abs(x)-.0038,.0023)*al;
 float spalt=BeckenGauss(x,.0009)*al;
 float ein=(1.-smoothstep(.60,1.05,BeckenEll(x,y,0.,.0050,.0042,.0080)))*vorne;
 float hd=(1.-smoothstep(.55,1.05,BeckenEll(x,y,0.,.0358,.0056,.0052)))*vorne;
 float gl=(1.-smoothstep(.35,1.05,BeckenEll(x,y,0.,.0368,.0021,.0025)))*vorne;
 float flock=lerp(1.,.93+.22*(mottling(q*430.+float3(1.3,2.7,5.1))-.5),feinheit);
 float3 c_base=albedo;
 albedo=lerp(albedo,c_base*float3(.905,.775,.755),majora*.62);
 float3 c_min=c_base*float3(.76,.50,.53)+float3(.026,.005,.007);
 float3 c_hof=c_base*float3(.80,.54,.56)+float3(.030,.0065,.008);
 float3 c_gl=c_base*float3(.86,.64,.66)+float3(.042,.012,.014);
 float3 c_ein=c_base*float3(.38,.17,.19)+float3(.008,.0012,.0012);
 albedo=lerp(albedo,c_min*flock,al*(.62+.30*ridge));
 albedo*=(1.-.34*spalt);
 albedo=lerp(albedo,c_hof,hd*.92);
 albedo=lerp(albedo,c_gl,gl*.94);
 albedo=lerp(albedo,c_ein,ein*.90);
 // Dammnaht auf der Unterseite zwischen Vulva und Anus
 float raphe=BeckenGauss(q.x,.0016)*smoothstep(-.036,-.026,q.z)*(1.-smoothstep(.020,.032,q.z))*(1.-smoothstep(.938,.945,q.y))*smoothstep(.925,.932,q.y);
 albedo=lerp(albedo,albedo*float3(.85,.70,.68),raphe*.6);
 // Anus
 float au=q.x/as_,av=(q.y-anY)*2.08;
 float ar=sqrt(au*au+av*av)/as_;
 float anal=(1.-smoothstep(.30,1.02,ar/.0150))*back;
 float pore=(1.-smoothstep(.55,1.05,ar/.0044))*back;
 float3 c_an=c_base*float3(.58,.40,.38)+float3(.016,.003,.002);
 float3 c_po=c_base*float3(.30,.15,.15)+float3(.008,.0015,.0015);
 albedo=lerp(albedo,c_an*flock,anal*.88);
 albedo=lerp(albedo,c_po,pore*.88);
 rau=lerp(rau,rau-.045,al);
 rau=lerp(rau,rau-.03,hd);
 rau=lerp(rau,rau-.06,ein);
 rau=lerp(rau,rau-.03,anal);
 rau=clamp(rau,.248,.775);
 // Relief: Gradient des Höhenfelds in Restkoordinaten (zentrale Differenzen),
 // dann dasselbe Verfahren wie bei den Wassertropfen in Figur.shader.
 float eps=.00045;
 float3 grad=float3(BeckenHoehe(q+float3(eps,0,0))-BeckenHoehe(q-float3(eps,0,0)),
                   BeckenHoehe(q+float3(0,eps,0))-BeckenHoehe(q-float3(0,eps,0)),0.)/(2.*eps);
 grad*=reliefNah;
 float3 crossX=cross(py,normal),crossY=cross(normal,px);
 float jac=dot(px,crossX);
 float3 slope=sign(jac)*(crossX*dot(grad,qx)+crossY*dot(grad,qy))/(1.e-10+abs(jac));
 normal=normalize(normal-slope*rsqrt(1.+1.7*dot(slope,slope)));
}
#endif
