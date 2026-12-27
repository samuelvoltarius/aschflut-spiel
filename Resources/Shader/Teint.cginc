#ifndef ASCHFLUT_TEINT
#define ASCHFLUT_TEINT
float zufall(float2 v){
 float3 p=frac(v.xyx*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);
}
float Faser(float2 p){
 float2 a=floor(p),u=frac(p);u*=u*(3.-2.*u);
 return lerp(lerp(zufall(a),zufall(a+float2(1,0)),u.x),lerp(zufall(a+float2(0,1)),zufall(a+1.),u.x),u.y);
}
float Fleck(float2 p,float2 c,float2 w){float2 v=(p-c)/w;return exp(-dot(v,v));}

 float mottling(float3 p){
  return .49*Faser(p.xy+float2(.497,-.274)*p.z)+
    .31*Faser(p.zy*1.267+float2(.876,.381)*p.x+19.23)+
    .20*Faser(p.xz*1.609+float2(-.508,.721)*p.y-34.72);
 }
 float band(float freq,float footprint){
  return 1.-smoothstep(.396,1.259,footprint*freq);
 }

#include "Hautspur.cginc"
#include "Brustbild.cginc"
#include "Beckenbild.cginc"
#include "Sichtschutz.cginc"
// Transfer the albedo, melanin, microrelief and lipid-film response from
// the authored skin shader. Only local rest coordinates enter the noise.
float3 Haut(float3 point0,float2 suitUV,float2 cavityAO,float3 positionWS,float moisture,float oralWall,inout float roughnessFactor,inout float3 normal,inout float3 emit){
    float3 hairTone=_Id==0?float3(.88,.51,.47):_Id==1?float3(1.,1.,1.):float3(5.19,4.92,3.37);
    float3 complexion=_Id==0?float3(.843,.722,.65):_Id==1?float3(1.,1.,1.):float3(1.118,1.116,1.147);
    float heiss=_Kreislauf.x,kalt=_Kreislauf.y;
    float3 skinWeather=float3(heiss,kalt,heiss),baseColor=0;
    float2 eyeState=_Blick.zw;
    float pressure=.037*max(.31,_Klima.x);
    float3 q=point0;

    float2 region=float2(abs(q.x),q.y);
    float temples=smoothstep(.069,.114,q.z)*smoothstep(1.602,1.636,q.y)
     *(1.-smoothstep(.036,.0635,abs(q.x)))*(1.-smoothstep(1.788,1.81,q.y));
    float3 base=float3(.449,.228,.179);
    float brow=Fleck(region,float2(.036,1.726),float2(.026,.013));
    float cheek=Fleck(region,float2(.047,1.681),float2(.021,.017));
    float lip=Fleck(region,float2(0.,1.6475),float2(.024,.012));
    float nose=Fleck(region,float2(.002,1.679),float2(.016,.017));
    float lid=Fleck(region,float2(.032,1.71),float2(.019,.007));
    float oil=(lip*.983+cheek*.413+nose*.674+Fleck(region,float2(.017,1.747),float2(.026,.029))*.38)*smoothstep(.065,.106,q.z);
    float3 photo=tex2D(_Teint,suitUV).rgb;
    float subderm=smoothstep(.047,.09,abs(q.x))*(1.-smoothstep(1.71,1.739,q.y))*smoothstep(1.58,1.662,q.y);
    base*=float3(1.,1.-subderm*.193,1.-subderm*.127);
    float earArea=smoothstep(.054,.065,region.x)*(1.-smoothstep(.078,.088,region.x));
    float meatus=earArea*Fleck(q.yz,float2(1.692,.029),float2(.0036,.00328));
    float helix=earArea*Fleck(q.yz,float2(1.697,.0248),float2(.0087,.0053));
    float capillary= .076*exp(-abs(q.y-.537)*28.)+.059*exp(-abs(q.y-1.26)*26.);
    base*=float3(1.,1.-capillary,1.-capillary*.841);
    // Relightable diffuse colour. Isolate small-scale variation from the
    // broader value changes baked into the neutral-light reference.
    
    float3 low=tex2Dlod(_Teint,float4(suitUV,0,3.8)).rgb;
    float lum=max(.004,dot(low,float3(.2126,.7152,.0722)));
    float coarse=dot(photo-low,float3(.2126,.7152,.0722));
    float chroma=clamp((photo.r-photo.g)/max(.08,photo.r),.0,.95);
    float3 detail=clamp((photo+.039)/(low+.039),.676,1.466);
    float footprint=max(length(ddx(q)),length(ddy(q)));
    float macro=mottling(q*71.);
    float blush=mottling(q*23.4+float3(3.,7.,13.))-.5;
    float hemoglobin=mottling(q*104.+float3(.26,18.,-7.))-.5;
    float mottled=(blush+.038)*.29+hemoglobin*.162;
    float upperArm=smoothstep(.143,.247,abs(q.x))*(1.-smoothstep(1.34,1.52,q.y));
    base*=float3(1.+mottled*.448,1.-mottled*.627,1.-mottled*.841);
    base*=lerp(1.0,float3(.986,.938,.909),upperArm*smoothstep(-.13,.043,q.z));
    float variation=Faser(q.xy*403.7+q.z*195.)-.51;
    float skinPatch=Faser(q.yz*187.+q.x*402.)-.52;
    float speckles=smoothstep(.768,.944,Faser(q.xy*859.12+q.z*493.22))*smoothstep(.39,.91,macro);
    base*=1.+variation*.046+skinPatch*.037+(macro-.5)*.103-.114*speckles;
    float structure=max(max(1.83*brow,2.1*lid),max(2.31*lip,1.26*nose));
    structure=max(structure,smoothstep(.061,.098,q.z)*smoothstep(1.754,1.783,q.y));
    float cosmetic=clamp(.113+.682*structure,0.,.926);
    float3 pigment=base*lerp(1.0,clamp(low/max(.063,lum)*float3(.65,1.17,1.46),.661,1.34),.432);
    pigment*=lerp(.91,1.076,smoothstep(.134,.527,lum));
    float3 treated=pow(max(photo,0.0001),.988)*float3(.882,.934,.984);
    photo=lerp(pigment*pow(detail,.887),treated,cosmetic);
    float shut=q.x<0.?eyeState.x:eyeState.y;
    float foldY=q.y-1.715-.078*(region.x-.032);
    float cover=(1.-smoothstep(.002,.0068,abs(foldY)))*(1.-smoothstep(.011,.017,abs(region.x-.032)))*shut;
    float3 foldShade=lerp(float3(.051,.017,.013),base*.67,smoothstep(-.00031,.0068,foldY));
    photo=lerp(photo,foldShade,cover*.88);
    // The beauty reference includes studio shadow in the orbital cavity.
    // Leave the lash line intact, return diffuse energy to the soft tissue.
    float valley=Fleck(region,float2(.032,1.719),float2(.023,.011));
    float innerEye=Fleck(region,float2(.016,1.706),float2(.014,.011));
    float browPad=Fleck(region,float2(.023,1.7286),float2(.022,.007));
    float lidOffset=abs(q.y-1.7157+.0022*pow(abs(region.x-.032)*70.,2.));
    float deepTone=1.-smoothstep(.056,.289,lum);
    float makeup=clamp(.626*valley+.429*innerEye+.079*browPad,0.,.701)*deepTone;
    photo=lerp(photo,base*float3(.856,.817,.843)*pow(detail,.77),makeup*smoothstep(.00062,.0036,lidOffset));
    float strength=temples*lerp(.783,1.,cosmetic);
    // Omit studio-light shadows at the alae. The cartilage and the
    // openings have their own physical form, and move with expression.
    float alar=smoothstep(1.653,1.661,q.y)*(1.-smoothstep(1.674,1.689,q.y))*
               (1.-smoothstep(.012,.024,region.x))*smoothstep(.081,.118,q.z);
    strength*=1.-alar;
    base*=lerp(1.0,float3(1.022,.941,.92)*(1.+variation*.038+skinPatch*.018),alar);
    baseColor=lerp(base,photo,strength);
    baseColor*=lerp(1.0,float3(1.034,.962,.987),cheek);
    baseColor*=lerp(1.0,float3(1.09,.92,.968),pressure*temples*(cheek+.27*nose));
    float smileLip=Fleck(region,float2(.009,1.646),float2(.019,.007))*smoothstep(.109,.13,q.z);
    baseColor=lerp(baseColor,baseColor*float3(1.086,1.083,1.166),smileLip);
    float lowerLid=Fleck(region,float2(.031,1.704),float2(.018,.0043))*smoothstep(.093,.113,q.z);
    baseColor+=float3(.019,.007,.006)*lowerLid;
    float underEye=Fleck(region,float2(.033,1.698),float2(.019,.004))*smoothstep(.071,.109,q.z);
    baseColor*=1.-.049*underEye;
    float dimple=Fleck(region,float2(.024,1.645),float2(.0027,.0024))*smoothstep(.068,.107,q.z);
    baseColor*=1.-.067*dimple;
    float cavity=(1.-smoothstep(.102,.12,q.z+.004*smoothstep(.011,.026,region.x)))*smoothstep(.083,.098,q.z)*Fleck(region,float2(.007,1.646),float2(.020,.0042));
    baseColor*=1.-min(.70,cavity*.46);
    float hairMargin=1.779+.005*sin(58.*(region.x-.005))-.025*pow(region.x/.071,2.);
    float hairline=smoothstep(hairMargin-.018,hairMargin+.012,q.y+.005*(macro-.5)+.003*variation);
    float hairBehind=smoothstep(.049,.086,q.z)*smoothstep(1.73,1.76,q.y);
    baseColor=lerp(baseColor,hairTone*float3(.014,.007,.005),max(hairline*hairBehind,smoothstep(.058,.075,region.x)*smoothstep(1.71,1.763,q.y)*smoothstep(.008,.066,q.z)));
    float hairBase=1.727+smoothstep(.046,.124,q.z)*.056-.056*(1.-smoothstep(-.044,.012,q.z));
    float buried=smoothstep(hairBase-.01,hairBase+.009,q.y+.005*(macro-.5));
    float scalpFibre=Faser(float2(471.*q.z+1636.*q.x-2800.*q.y,171.*q.z+122.*q.y));
    baseColor=lerp(baseColor,hairTone*(float3(.006,.003,.003)+float3(.015,.006,.003)*scalpFibre),buried);
    // Skin tint avoids the hairline, and freckles follow the bridge and high cheeks.
    float bridge=Fleck(region,float2(.014,1.686),float2(.041,.010));
    float spray=smoothstep(.72,.846,Faser(q.xy*434.9+q.z*168.74))*(.21+.79*macro);
    baseColor*=lerp(complexion,1.0,buried);
    baseColor*=1.-.097*cheek*speckles;
    baseColor*=1.-smoothstep(1.05,1.10,complexion.r)*max(cheek,bridge)*spray*float3(.269,.413,.48);
    float2 grainPlane=float2(q.x+.817*q.z,q.y+.192*q.x-.644*q.z);
    
    float bead=smoothstep(.72,.93,Faser(grainPlane*213.+q.y*26.));
    float chill=skinWeather.y*smoothstep(.132,.279,abs(q.x))*(1.-smoothstep(1.46,1.56,q.y));
    float raised=smoothstep(.63,.86,Faser(grainPlane*405.+15.7));
    float coveragePore=band(2134.,footprint);
    float cavityPore=mottling(q*1863.+float3(2.,11.,.4));
    float pore= .5+coveragePore*(.77*(cavityPore-.5)-.63*(1.-smoothstep(.257,.446,cavityPore)));
    float patches=mottling(q*371.+float3(0.,2.74,17.74))-.5;
    float sebum=(mottling(q*193.7+float3(.173,4.7,2.4))-.5)*.226;
    float infra=Fleck(region,float2(.033,1.701),float2(.024,.0058))*smoothstep(.074,.096,q.z);
    baseColor*=lerp(1.0,float3(1.016,.944,.979),infra);
    baseColor*=1.+(patches*.087+hemoglobin*.072)*band(333.,footprint);
    baseColor*=float3(1.+skinWeather.z*.032,.996-.018*skinWeather.z,1.+.069*skinWeather.y);
    float wange=Fleck(region,float2(.044+.002*sign(q.x),1.678+.003*sign(q.x)),float2(.031,.025));
    wange*=.93+.26*(mottling(q*51.7+float3(5.1,1.71,1.02))-.5);
    float ohr=Fleck(region,float2(.078,1.693),float2(.013,.029))*(1.-smoothstep(.074,.10,q.z));
    float spitze=Fleck(region,float2(.0,1.683),float2(.014,.012))*smoothstep(.107,.141,q.z);
    float hals=smoothstep(1.379,1.469,q.y)*(1.-smoothstep(1.54,1.637,q.y));
    float gesicht=smoothstep(.058,.093,q.z);
    float zirkulation=saturate(.176+.323*hals+.569*wange*gesicht+.549*ohr+.33*spitze);
    float warmth=heiss*zirkulation+.092*_Kreislauf.z*(.21+zirkulation);
    float kaltRand=kalt*(.143*wange*gesicht+.277*ohr+.396*spitze);
    float koel=kalt*(1.-saturate(2.34*kaltRand))*(1.-oralWall);
    baseColor=lerp(baseColor,dot(baseColor,float3(.261,.643,.096)).xxx,koel*.176);
    baseColor*=1.+float3(-.052,-.026,.028)*koel+float3(.19,-.36,-.24)*kaltRand;
    float flush=smoothstep(.058,.959,warmth*(.935+.287*mottling(q*62.)+.17*patches));
    baseColor*=1.+float3(.156,-.198,-.166)*flush*(1.-oralWall);
    baseColor+=float3(.027,.003,.001)*flush*flush;
    baseColor*=1.-moisture*(.076+.037*bead);

    pore+=.87*chill*raised;
    float micro=.5+band(4294.,footprint)*(Faser(grainPlane*4285.)-.5);
    float microheight=.163+.571*pore+.128*micro+variation*.104+patches*.419
      +clamp(coarse,-.049,.049)*2.21*temples;
    baseColor*=1.+(pore-.5)*.064;
    
    roughnessFactor=clamp(.54-oil*.146+(.5-microheight)*.167+sebum+brow*.114+lid*.072-.074*moisture-.018*moisture*bead,.248,.775);
    float3 V1=ddx(positionWS),V2=ddy(positionWS);
    float3 gradient=cross(V2,normal),perp=cross(normal,V1);
    float amp=dot(V1,gradient);
    float microSlope=(microheight-.5)*lerp(.000099,.000128,temples);
    float3 perturb=sign(amp)*(ddx(microSlope)*gradient+ddy(microSlope)*perp);
    normal=normalize(normal-perturb/max(.000000008,abs(amp)));
    Brustbild(q,oralWall,positionWS,normal,baseColor,roughnessFactor);
    Beckenbild(q,oralWall,positionWS,normal,baseColor,roughnessFactor);
    // Das Sichtschutz-Tuch wird nicht mehr hier in die Haut gemischt (elfenbeinfarben,
    // eigener Rand). Figur.shader vereinigt SchutzDeckung() mit unterseite() und färbt
    // das Futter genau einmal; sonst lagen zwei Ränder in zwei Farben übereinander.
    Spurton(q,oralWall,baseColor,roughnessFactor);
    return baseColor;
}
float3 DiffusionHaut(float3 q,float2 cavityAO,float3 baseColor,float3 outgoingLight,float3 normal,float3 viewSkin,float oralWall) {
    float2 region=float2(abs(q.x),q.y);
    float innerRange=smoothstep(.068,.109,q.z);
    float temples=innerRange*smoothstep(1.602,1.636,q.y)*(1.-smoothstep(.036,.0635,abs(q.x)))*(1.-smoothstep(1.788,1.81,q.y));
    float lid=Fleck(region,float2(.032,1.71),float2(.019,.007));
    float alar=smoothstep(1.653,1.661,q.y)*(1.-smoothstep(1.674,1.689,q.y))*(1.-smoothstep(.012,.024,region.x))*smoothstep(.081,.118,q.z);
    float oralLight=.23;
    float skinPatch=Faser(q.yz*187.+q.x*402.)-.52;
    float subderm=smoothstep(.047,.09,abs(q.x))*(1.-smoothstep(1.71,1.739,q.y))*smoothstep(1.58,1.662,q.y);

    float earArea=smoothstep(.054,.065,region.x)*(1.-smoothstep(.078,.088,region.x));
    float meatus=earArea*Fleck(q.yz,float2(1.692,.029),float2(.0036,.00328));
    float helix=earArea*Fleck(q.yz,float2(1.697,.0248),float2(.0087,.0053));
    float edgeSkin=1.-clamp(dot(viewSkin,normal),0.,1.);
    float scatter=pow(edgeSkin,3.8)*(.126+subderm*.31)*(.23+.77*smoothstep(1.604,1.644,q.y));
    float3 localAmbient=baseColor*float3(.038,.028,.023);
    outgoingLight=outgoingLight*.92+localAmbient*.87+baseColor*float3(.316,.108,.073)*scatter;
    float helixGlow=earArea*Fleck(q.yz,float2(1.69,.019),float2(.028,.021));
    outgoingLight+=float3(.049,.009,.002)*helixGlow*smoothstep(.12,.95,edgeSkin);
    outgoingLight+=float3(.021,.013,.008)*pow(edgeSkin,7.)*.6*(1.-lid)*temples*smoothstep(1.62,1.655,q.y);
    outgoingLight*=1.-.33*lid*smoothstep(.103,.331,dot(outgoingLight,float3(.27,.57,.16)));
    float oralLine=Fleck(region,float2(.007,1.6445),float2(.0201,.00283))*smoothstep(.067,.098,q.z)*(1.-smoothstep(.116,.127,q.z+.004*smoothstep(.011,.024,region.x)));
    outgoingLight*=lerp(1.0,float3(.157,.043,.039),clamp(oralLine*.78,0.,1.));
    float wetFold=Fleck(region,float2(.007,1.6445),float2(.024,.0058))*(1.-smoothstep(.010,.019,region.x))*smoothstep(.089,.108,q.z)*(1.-smoothstep(.12,.128,q.z+.004*smoothstep(.011,.026,region.x)));
    outgoingLight=lerp(outgoingLight,min(outgoingLight,float3(.144,.043,.027)),smoothstep(.028,.282,wetFold));
    // Internal wet lip contact receives occlusion under the projecting rim.
    float insideLip=smoothstep(.092,.119,q.z)*(1.-smoothstep(.024,.029,region.x))*(1.-smoothstep(.0012,.0053,abs(q.y-1.6438)));
    float lipSide=1.-smoothstep(.122,.1285,q.z+.005*smoothstep(.008,.025,region.x));
    float faceBlock=insideLip*lipSide*.271;
    outgoingLight=lerp(outgoingLight,min(outgoingLight,float3(.153,.043,.039)),faceBlock);
    outgoingLight*=float3(.978,1.064,1.123)*(1.-float3(.369,.54,.611)*helix)*(1.-.633*smoothstep(.237,.912,meatus));
    float orbital=Fleck(region,float2(.026,1.719),float2(.028,.016))*smoothstep(.064,.112,q.z);
    float buccal=Fleck(region,float2(.046,1.663),float2(.022,.023))*smoothstep(.046,.095,q.z);
    // Warm bounce reaches the eye socket even when the brow blocks the key.
    float3 returnLight=baseColor * float3(.203,.215,.22);
    outgoingLight+=returnLight*(orbital+.66*buccal);
    float jointAO=clamp(dot(cavityAO,float2(.241,.653)),.0,.925);
    float philtrum=Fleck(region,float2(.0022,1.6568),float2(.0056,.0054))*smoothstep(.114,.129,q.z);
    jointAO*=1.-.33*philtrum-.43*orbital;
    outgoingLight+=philtrum*baseColor*float3(.041,.032,.021);
    outgoingLight*=1.0-jointAO*float3( .718,.779,.835);
    float passage=alar*smoothstep(.302,.697,cavityAO.x+.28*cavityAO.y);
    outgoingLight=lerp(outgoingLight,outgoingLight*float3(.408,.312,.286)+float3(.018,.0047,.0034),passage);
    outgoingLight+=temples*(1.-passage)*baseColor*float3(.016,.017,.024)*(1.-smoothstep(.04,.31,dot(outgoingLight,float3(.28,.61,.11))));
    // The soft tissue inside sees diffuse bounce through the lip opening.
    // The direct key and the outer skin reflection cannot reach it.
    float pocket=(1.-smoothstep(.021,.033,region.x))*smoothstep(.026,.054,q.z)*(1.-smoothstep(.101,.122,q.z+14.2*q.x*q.x))*
                 (1.-smoothstep(.007,.017,abs(q.y-1.645)));
    float inside=max(smoothstep(.041,.736,oralWall),pocket);
    float3 bounce=float3(.0142,.0027,.0022)*(.214+.593*oralLight)*(.91+.14*skinPatch);
    outgoingLight=lerp(outgoingLight,bounce+min(outgoingLight,float3(.014,.0038,.003))*(.054+.325*oralLight),inside);
    float jaw=smoothstep(1.502,1.565,q.y)*(1.-smoothstep(1.594,1.641,q.y))*smoothstep(-.046,.028,q.z);
    outgoingLight*=1.-jaw*float3(.117,.109,.131);
    // Occlude the recessed nostril floors but not the rim or columella.
    float fold=Fleck(region,float2(.0091,1.6667),float2(.0046,.0039))*smoothstep(.122,.132,q.z);
    float narrow=(1.-smoothstep(.134,.1414,q.z+.0021*smoothstep(.010,.015,region.x)));
    outgoingLight=lerp(outgoingLight,outgoingLight*float3(.18,.087,.076),smoothstep(.025,.56,fold*narrow)*.93);
    return outgoingLight;
}

float4x4 _Kopf;
float3 Auge(float3 poseP,float3 V,float3 P,out float3 outgoingLight){
 float3 diffuseColor=0;
 float3 eyePos=_Id==0?float3(.03215394,1.7115483,.10150229):_Id==1?float3(.0321951,1.711464,.101809):float3(.0319996,1.711767,.100332);
 float2 gaze=_Blick.xy;float2 focalEye=_Blick.zw;
 float2 left=_Id==0?float2(456.,570.):_Id==1?float2(476.,540.):float2(445.,542.);
 float2 right=_Id==0?float2(830.,570.):_Id==1?float2(834.,544.):float2(847.,542.);
 float scaleIris=_Id==0?6010.:_Id==1?5620.:6260.;
 float aperture=.358;
 float3 seeEye=mul((float3x3)_Kopf,V);
 float3 rayEye=mul((float3x3)_Kopf,normalize(V+normalize(_WorldSpaceLightPos0.xyz)));
 float3 skyEye=mul((float3x3)_Kopf,normalize(V+normalize(float3(-.773,.38,.674))));
 float3 localEye=mul((float3x3)_Kopf,normalize(V+normalize(_Point[0].xyz-P)));
 float3 eyeFill=_Power[0].xyz*.039;
   float signSide=sign(poseP.x);
   float2 axis=poseP.xy-float2(signSide*(eyePos.x-.00052),eyePos.y-.00035);
   float lid=signSide<0.?focalEye.x:focalEye.y;
   float t=(abs(poseP.x)-eyePos.x)/.0156;
   float h=axis.y-.00162*t;
   if(abs(t)>1.091||abs(h)>.0092||poseP.z<eyePos.z)discard;
   float top=.00383-.00354*t*t-.0067*lid-.00052*t;
   float bottom=-.00474+.00348*t*t+.00098*lid-.00053*t;
   float high=top-h,low=h-bottom;
   float nearLine=min(high,low);
   float2 viewRay=normalize(seeEye).xy;
   float2 refracted=viewRay*float2(.547,.383);
   float sag=(1.-smoothstep(.002,.0076,length(axis-gaze)));
   float2 irisCoord=axis-gaze-refracted*(.00069+.00147*sag);
   float2 region=irisCoord*151.2;
   float r=length(region),angle=atan2(region.y,region.x);
   float2 iris=(poseP.x<0.?left:right)+float2(irisCoord.x,-irisCoord.y)*scaleIris;
   float3 photograph=tex2D(_Teint,float2(iris.x/1254.,1.-iris.y/1254.)).rgb;
   float detail=Faser(float2(angle*26.,r*3.13));
   float spokes=Faser(float2(angle*61.18,7.36*r+detail));
   float catchlight=smoothstep(.143,.296,max(max(photograph.r,photograph.g),photograph.b));
   // Hazel fibres fan out from a scalloped collarette. The thicker
   // pigmented strands absorb more light near the root and at the limbus.
   float ridge=aperture+.203+.099*(detail-.5)+.043*(spokes-.5);
   float thread=Faser(float2(angle*48.22+detail*.69,3.8*r+.047*spokes));
   float brown=1.-smoothstep(ridge-.105,ridge+.21,r+spokes*.061);
   float3 tissue=lerp(float3(.105,.092,.057),float3(.148,.077,.037),brown)*(.32+.75*detail+.35*spokes+.294*thread);
   tissue+=float3(.048,.028,.008)*(1.-smoothstep(.003,.084,abs(r-ridge)))*smoothstep(.34,.72,spokes);
   float3 irisCol=lerp(tissue,lerp(photograph,tissue,catchlight),.51);
   if(_Id==2)irisCol=lerp(irisCol,float3(.076,.124,.121)*(.523+.376*detail+.301*spokes+.386*thread),.811-.38*brown);
   if(_Id==0)irisCol*=float3(1.152,.993,.741);
   irisCol*=.616+.372*detail+.317*spokes;
   irisCol*=1.-.758*smoothstep(.691,.968,r);
   irisCol*=1.-.667*smoothstep(-.27,.684,region.y);
   irisCol=lerp(float3(.0021,.0013,.0013),irisCol,smoothstep(aperture-.016,aperture+.051,r));
   float corner=smoothstep(.0064,.016,abs(axis.x));
   float3 sclera=lerp(float3(.336,.31,.31),float3(.154,.065,.044),corner*(t<0.?.921:.568));
   float vein=1.-smoothstep(.005,.086,abs(sin(axis.x*610.+axis.y*214.+sin(1880.*axis.y)*.627)));
   sclera.gb*=1.-.14*corner*vein;
   float occl=smoothstep(-.00167,.0029,nearLine);
   float ao=lerp(.526,.914,occl)*(.293+.707*smoothstep(-.00049,.0053,high))*(1.-.468*smoothstep(.282,.926,abs(t)));
   diffuseColor.rgb=lerp(irisCol,sclera,smoothstep(.897,1.073,r))*ao;
   float caruncle=smoothstep(.652,.969,-t);
   diffuseColor.rgb=lerp(diffuseColor.rgb,float3(.198,.074,.061)*(.69+.31*vein),caruncle);
   float waterline=(1.-smoothstep(-.00008,.00068,low))*(1.-lid);
   diffuseColor.rgb=lerp(diffuseColor.rgb,float3(.171,.078,.059),.462*waterline);

   float2 shineCenter=rayEye.xy*.0059+float2(-.00019,.00042)+gaze*.541;
   float2 g=(axis-shineCenter)*1000.;
   float spot=length(g*float2(1.13,.934));
   float2 g2=g-float2(.883,-.206);
   float sp2=length(g2);
   float2 window=abs(mul(float2x2(.97,.23,-.23,.97),g));
   float block=1.-smoothstep(.59,1.45,length(window*float2(2.12,1.86)));
   float reflection=(1.197*block+.048*exp(-1.134*spot*spot)+.221*(1.-smoothstep(.045,.323,sp2)))*smoothstep(.06,.68,rayEye.z);
   // The sky opening and lamp are reflected independently. A backlit face
   // gets a broad, cooler return in the upper cornea, clipped by the lids.
   float2 sky=(axis-.00448*skyEye.xy-.607*gaze)*1000.;
   float2 bar=abs(mul(float2x2(.918,-.396,.396,.918),sky));
   float skylight=(.66*(1.-smoothstep(.23,.66,length(bar*float2(.749,1.31))))+
    .076*exp(-dot(sky,sky)*.38)+.218*(1.-smoothstep(.093,.354,length(sky+float2(.98,.067)))));
   skylight*=smoothstep(.225,.651,skyEye.z);
   float2 nearLamp=(axis-.00516*localEye.xy-.51*gaze)*1000.;
   float3 lampImage=(.322*exp(-dot(nearLamp,nearLamp)*.571)+
     2.8*(1.-smoothstep(.138,.537,length(nearLamp*float2(1.386,.893)))))*eyeFill*smoothstep(.22,.81,localEye.z);
   
   float2 world=(axis-gaze*.677-viewRay*.00168)*1000.;
   float span=1.-smoothstep(3.43,5.44,abs(world.x));
   float vault=span*exp(-abs(world.y+.042*world.x*world.x-1.54)*1.246);
   reflection+=vault*(.011+.028*Faser(float2(world.x*3.4,1.)))+.084*caruncle*pow(vein,3.);
   reflection*=smoothstep(-.0013,.0009,high);
   float tear=exp(-pow(abs(low-.00034)/.000146,2.))*smoothstep(-.001,.002,high);
   float wet=.176*tear*(.19+.81*Faser(axis*857.))*(1.-smoothstep(.5,.961,abs(t)));
   float water=.039*exp(-abs(irisCoord.y+.00296)*1510.)*(1.-smoothstep(.003,.0056,abs(irisCoord.x)));
   // The panel is already reflected at the measured light direction above.
   // A second pupil-relative glint remained fixed while turning the head.
   outgoingLight=.219*diffuseColor.rgb;
   float glisten=smoothstep(-.0027,.00047,high)*exp(-abs(world.y-1.023+.085*world.x*world.x)*1.12);
   outgoingLight+=float3(.009,.013,.017)*glisten*span;
   outgoingLight+=(float3(.811,.905,1.)*skylight+lampImage)*smoothstep(-.00046,.001,nearLine)*(.481+.519*occl);
   outgoingLight+=float3(1.,.951,.904)*(reflection*(.73+.27*occl)+wet+water*occl*.341);

  return diffuseColor;
}
// Sample a fixed three-dimensional microrelief in pattern space. Only the
// downhill wisps are time-dependent. Drop heights deform the shading normal,
// never the pigment and never the alpha of a material.
float kuppel(float3 p,float seed,float footprint,float heat,float scale,out float3 gradient){
 float3 v=p*scale+float3(3.084,-6.183,12.453)*seed;
 float3 q=floor(v);float2 c=q.xz+q.y*float2(7.23,31.764);
 float3 center=.251+.498*float3(zufall(c),zufall(c+13.452),zufall(c+1.33));
 float radius=.079+.103*zufall(c+4.03);
 float3 d=(frac(v)-center)*float3(1.,.923,1.);
 float a=length(d)/radius;
 float width=clamp(footprint*.57*scale/radius,.085,.88);
 float deckung=(1.-smoothstep(1.-width,1.+width,a))*smoothstep(.056,.427,zufall(c+1.13)+heat*.125);
 float3 g=d*float3(1.,.923,1.)/radius;
 gradient=-1.263*deckung*g * (1.-.327*width);
 return deckung*(1.-.795*saturate(a*a))*(radius/scale)*.59;
}
float rinne(float2 st,float age,float scale,out float2 gradient){
 float lane=floor(st.x*scale);
 float2 cell=float2(lane,3.54*scale);
 float phase=zufall(cell),seed=zufall(cell+.723);
 float glide=st.y*6.63+age*(.094+phase*.281)+seed*14.211;
 float y=frac(glide)-.153;
 float x=frac(st.x*scale)-(.205+.546*phase)+.045*sin(st.y*101.+lane)+.023*sin(st.y*197.+phase*32.);
 float neck=1.-smoothstep(.0,.225,y);
 float k=exp(-x*x*1042.)*smoothstep(-.013,.002,y)*neck;
 float2 tor=float2(x*16.,y*49.);
 float drop=saturate(1.-dot(tor,tor));
 float flow=smoothstep(.094,.329,seed)*smoothstep(.037,.55,zufall(float2(lane,floor(glide))));
 float2 g=-.00236*tor*float2(16.,49.)*drop;
 g+=float2(-.621*x*k,-.00436*k);
 float sway=4.545*cos(st.y*101.+lane)+4.531*cos(st.y*197.+phase*32.);
 gradient=flow*float2(g.x*scale,g.y*6.63+g.x*sway);
 return flow*(.00029*k+.001217*drop*drop);
}
float Tropfen(float3 p,float wet,float source,float heat,float age,float frost,float footprint,float3 norm,out float bead,out float3 gradient){
 float threshold=lerp(.413,.126,_Klima.w);
 float satin=1.-smoothstep(.075,.792,frost);
 float beading=max(smoothstep(threshold,threshold+.298,wet),source*smoothstep(.532,.658,heat)*smoothstep(.023,.213,wet))*satin;
 float stream=max(smoothstep(.644,.942,wet),source*smoothstep(.782,.865,heat)*smoothstep(.22,.62,wet))*satin;
 float area=lerp(.23,1.,smoothstep(.28,.612,Faser(p.xy*24.1+p.z*13.39)));
 float seal=lerp(.72,.19,source)*smoothstep(.031,.158,p.z);
 float3 dw,dk;float2 dl,ds;
 float h=kuppel(p,1.,footprint,heat,101.,dw)*.78+kuppel(p,2.,footprint,heat,198.,dk)*.61;
 float2 st=float2(p.x+.43*p.z,p.y+.13*p.z);
 float trail=rinne(st,age,32.,dl)+rinne(float2(st.x+.612,.819*st.y),age,43.,ds);
 float2 run=dl+float2(ds.x,.819*ds.y);
 gradient=area*(.78*dw+.61*dk)*beading*band(324.,footprint)+float3(run,.43*run.x+.13*run.y)*stream*(.42+.67*seal)*(1.-.88*norm.y*norm.y)*band(209.,footprint);
 h=area*h*beading*band(324.,footprint)+trail*stream*(.42+.67*seal)*(1.-.88*norm.y*norm.y)*band(209.,footprint);
 bead=saturate(h*1932.);
 return h;
}
#endif
