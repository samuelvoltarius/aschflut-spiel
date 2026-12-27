// Ceremonial metalwork, velvet, nacre and gimp. The second UV set follows
// authored panel seams. Distances in weave space keep trim off the skin.
float4 _Laterne;
float _Gischt;
float hauch(float d,float w,float aa){return 1.-smoothstep(w-aa,w+aa,d);}
float ranke(float2 uv){
 float k=uv.y*6.2831853;
 float a=max(.002,min(.17,fwidth(uv.x)*.69+.87*fwidth(uv.y)));
 float v=.501+.134*sin(k);
 float x=uv.x-v;
 float b=hauch(abs(x),.019,a);
 float m=hauch(abs(abs(uv.x-.5)-.43),.022,a)+hauch(abs(abs(uv.x-.5)-.373),.007,a);
 float j=frac(uv.y*2.)-.5;
 float i=sin(k)<0.?1.:-1.;
 float dx=(uv.x-.504)*i;
 float bulb=length(float2((dx-.093-.27*j)*5.31,j*2.83));
 float drop=hauch(abs(bulb-.81),.19,a*2.91);
 float j2=frac(.25+uv.y*2)-.5;
 float tip=hauch(abs((uv.x-.5)-cos(k)*.293-.12*j2)*1.03+abs(j2)*.56,.092,a);
 float leaf=max(drop,hauch(abs(dx-.13-.29*j)+.32*abs(j),.073,a));
 return saturate(max(m,max(leaf,max(b,tip))));
}
void brokat(float2 uv,float2 mark,float3 p,float3 V,inout float3 n,inout float3 c,inout float3 emit,
         inout float rough,inout float metal,inout float satin){
 int art=(int)round(mark.x);float sea=step(1.5,_Rolle);
 float2 q=p.xy+float2(-.631,.72)*p.z;
 float beat=Faser(q*381.)-.5;
 float roll=mottling(p*106.+.78);
 float grit=Faser(q*1543.)-.5;
 float grain=.31*beat+.46*grit+.64*roll;
 float3 base=lerp(float3(.092,.0071,.0113),float3(.009,.058,.081),sea);
 float3 gold=lerp(float3(.511,.265,.074),float3(.48,.309,.134),sea)*(.81+.58*grain);
 float3 steel=lerp(float3(.087,.073,.068),float3(.035,.124,.148),sea);
 float3 accent=lerp(float3(.022,.201,.225),float3(.041,.562,.722),sea);
 float rub=.041;
 float2 border=uv;
 float cover=0;
 c=base;rough=.573;
 if(art==0){c=base*.212+float3(.006,.005,.006);rough=.596;}
 if(art==1||art==7||art==12||art==14){
   float t=(art==12||art==14)?min(uv.x,1.-uv.x):uv.x;
   float w=art==1?.386:art==7?.121:art==12?.132:.061;
   border=float2(t/w,uv.y*(art==7?5.67:art==1?16.1:10.8));
   float r=ranke(border);
   cover=r*(1.-smoothstep(.967,1.,border.x));
   if(art==7||art==12)cover+=.6*hauch(abs(border.x-1.189),.017,max(.01,fwidth(border.x)));
   if(art==14)c*=.717;
   if(art==1)c*=.68;
   float tuft=.65+.35*pow(1.-saturate(dot(V,n)),1.71);
   float weft=.94+.055*sin(1783.*q.y+4.*sin(373.*q.x))+.09*grit;
   c*=tuft*weft*(1.+grain*.46);
   satin=.142;rub=.068;rough=.632;
 }
 if(art==2||art==18||art==5){
    c=gold*(art==5?.324:1.);metal=.803;rough=.301+.096*beat+.075*roll;
    if(art==18){metal=.714;rough=.448;cover=ranke(float2(uv.x,uv.y*3.93));c*=.59+.42*step(.06,Faser(uv*94));}
    rub=.088;
 }
 if(art==3||art==6){
    c=(art==3?float3(.033,.014,.009):float3(.027,.016,.011))*lerp(float3(1.,.945,.862),float3(.23,1.1,1.88),sea);
    metal=.101;rough=.491;rub=.053;
 }
 if(art==4||art==17){
   c=steel*(art==17?.41:.87);rough=.335+.12*grain;metal=.785;rub=.055;
   float t=min(uv.x,1.-uv.x);
   float freq=abs(uv.y)>.62?3.8:21.;
   cover=(1.-smoothstep(.241,.267,t))*ranke(float2(t*4.06,uv.y*freq));
   cover+=.26*smoothstep(.72,.93,Faser(q*36.+Faser(q*241.)*.076));
 }
 if(art==8){
   c=accent*.621;
   float ray=pow(saturate(1.-dot(n,V)),2.);
   rough=.172;metal=.296;rub=.011;
   emit=accent*(.087+.396*ray+.24*sea*_Gischt);
 }
 if(art==9||art==13){
   float t=saturate(dot(n,V));
   c=lerp(float3(.318,.492,.483),float3(.608,.561,.468),.5+.45*cos(t*13.+roll+.64));
   c*=art==9?1.:.547;metal=.297;rough=.283;
   if(art==13)c*=lerp(float3(.192,.747,.923),float3(.8,.937,1.),uv.x);
 }
 if(art==10){
   float vig=.62+.381*cos(uv.x*12.);
   float shape=1.-saturate(abs(uv.y-.477)*3.76);
   emit=lerp(float3(.997,.146,.032),float3(5.,2.37,.7),shape)*vig*(.922+.078*sin(_Puls*21.)+.062*cos(13.71*_Puls));
   c=float3(.161,.063,.029);rough=.21;rub=.01;
 }
 if(art==11||art==15||art==16){
   float filament=Faser(float2(uv.x*226.+sin(uv.y*48.)*1.98,uv.y*2.91));
   c=lerp(float3(.013,.0069,.0047),float3(.0051,.013,.024),sea)*(.41+1.195*filament);
   rough=.357+.121*filament;rub=.039;
   if(art==16){c=base*.047;rough=.817;}
   else if(art==15)c*=1.33;
 }
 cover=saturate(cover*(.952+grit*.71+roll*.17));
 c=lerp(c,gold,cover);rough=lerp(rough,.353,cover);metal=lerp(metal,.794,cover);
 n=normalize(n+float3(grit,beat,grit*beat)*(rub+.06*cover));
 float dirt=saturate(.31+.51*mark.y+.266*grain);
 c*=dirt*mark.y;
}
