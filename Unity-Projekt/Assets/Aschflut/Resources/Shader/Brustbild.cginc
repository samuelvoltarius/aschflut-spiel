#ifndef ASCHFLUT_BRUSTBILD
#define ASCHFLUT_BRUSTBILD
// Brustwarze und Warzenhof als eigenständiges Hautdetail.
// Die Ankerpunkte sind der kleine Höcker im Grundnetz, den Futter.Sitz()
// als Passpunkt bestimmt. Alle Angaben stehen in den unveränderten
// Restkoordinaten der Haut (Meter): q.x seitlich, q.y Höhe, q.z vorn.
// Die Werte gelten je Figur (_Id 0 Seraphine, 1 Lyra, 2 Aurelia).
void Brustbild(float3 q,float oral,float3 positionWS,
               inout float3 normal,inout float3 albedo,inout float rau){
 if(oral>.05)return;
 float3 qx=ddx(q),qy=ddy(q);
 float3 px=ddx(positionWS),py=ddy(positionWS);
 float flaeche=max(length(fwidth(q.xy)),.000002);
 float feinheit=1.-smoothstep(.0008,.0022,flaeche); // feine Poren nur aus der Nähe
 float reliefNah=1.-smoothstep(.0035,.011,flaeche);   // Wölbung verblasst mit der Ferne

 float2 anker=_Id==0?float2(.1149,1.3699):_Id==1?float2(.1150,1.3650):float2(.1076,1.3733);
 float rHof=_Id==0?.0270:_Id==1?.0285:.0255;   // Warzenhof
 float rWarze=_Id==0?.0062:_Id==1?.0066:.0058; // Warze
 float hWarze=_Id==0?.0021:_Id==1?.0023:.0019; // zusätzliche Wölbung in Metern

 float a=abs(q.x);
 float2 d=float2(a-anker.x,q.y-anker.y);
 float r=length(d);
 if(r>rHof*1.9||a<.06||a>.17||abs(d.y)>.055)return;
 // Nur vorn am Brustkorb, nie auf Rücken oder Flanke.
 float vorne=smoothstep(.112,.158,q.z);
 if(vorne<.001)return;

 float aa=max(flaeche,.00035);
 float winkel=atan2(d.y,d.x);
 // Weicher, leicht unregelmäßiger Rand des Warzenhofs: der Rand wellt
 // sich leicht, die Pigmentierung läuft über einige Millimeter in die
 // Haut aus, statt als harte Kante abzubrechen.
 float wolke=(mottling(q*470.+float3(.17,2.3,5.1))-.5)*feinheit;
 float u=r/rHof;
 float kante=1.+.036*sin(3.*winkel+.7)+.026*sin(5.*winkel+2.1)+.30*wolke;
 float hof=(1.-smoothstep(kante*.86-aa/rHof,kante*1.07+aa/rHof,u))*vorne;

 // Warze: kleiner runder Hügel mit weichem Fuß.
 float t=r/rWarze;
 float s=saturate(1.-t*t);
 float kuppel=t<1.?s*sqrt(s):0.;
 float warze=(1.-smoothstep(rWarze*.82-aa,rWarze*.82+aa,r))*vorne;

 // Farbe relativ zum individuellen Hautton, damit alle drei Figuren
 // ihren eigenen Teint behalten. Der Hof ist innen tiefer und röter,
 // außen läuft er in die Haut aus; feine Pünktchen lockern das Bild.
 float innen=(1.-smoothstep(0.,1.,r/rHof))*hof;
 float fleck=mottling(q*930.+float3(2.7,1.1,6.3));
 float fein=Faser(q.xy*640.+q.z*317.);
 float3 hofFarbe=albedo*float3(.72,.435,.41)+float3(.025,.0045,.0035);
 hofFarbe*=(.92+.16*fleck)*lerp(1.,.88,innen);
 float druese=smoothstep(.68,.90,fein)*hof*(1.-warze)*feinheit;
 hofFarbe=lerp(hofFarbe,hofFarbe*1.12+float3(.006,.001,.001),druese*.55);
 float3 warzenFarbe=hofFarbe*float3(1.10,.90,.92)+float3(.012,.002,.002);
 float3 ziel=lerp(hofFarbe,warzenFarbe,warze);
 albedo=lerp(albedo,ziel,hof);

 // Der Hof ist etwas glatter als die umgebende Haut, die Warze ebenfalls.
 rau=lerp(rau,rau-.034,hof);
 rau=lerp(rau,rau-.022,warze);
 rau=clamp(rau,.248,.775);

 // Sanfte Wölbung des Hofs und runde Kuppe der Warze. Das Grundnetz
 // bringt den Höcker bereits mit; hier kommt nur der weiche Reliefanteil
 // für Licht und Glanz hinzu. Gradient in Restkoordinaten.
 float hugel=r<rHof?6.*u*(1.-u)/rHof:0.;
 float kd=t<1.?3.*t*sqrt(s)/rWarze:0.;
 float dhdr=-(.00034*hugel*vorne+hWarze*kd*vorne)*reliefNah;
 float3 grad=float3(d*(dhdr/max(r,.00001)),0.);
 float3 crossX=cross(py,normal),crossY=cross(normal,px);
 float jac=dot(px,crossX);
 float3 slope=sign(jac)*(crossX*dot(grad,qx)+crossY*dot(grad,qy))/(1.e-10+abs(jac));
 normal=normalize(normal-slope*rsqrt(1.+1.7*dot(slope,slope)));
}
#endif
