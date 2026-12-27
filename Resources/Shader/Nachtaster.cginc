// Converted from Aschflut's original seven patterns. Signed distances
// use the neutral anatomical coordinates in metres (not world position).
#ifndef ASCHFLUT_NACHT
#define ASCHFLUT_NACHT

// The fronts and back seat have a dyed microfibre lining. Only areas
// outside that separate pattern are rendered as translucent net.
float4 _Lagen,_Trennung,_Einsatz,_Passmass;
// 0 = Stickerei aus (verkohlt/brennend); wird vor dem Kleidungspass von Figur.shader gesetzt.
static float stickGate=1.;
float2 lageRelativ(float3 p){
 float2 mitte=p.x>0.?_Einsatz.xy:_Einsatz.zw;
 if(mitte.y<1.)mitte=float2(.114,1.335);
 return float2(abs(p.x),p.y)-mitte;
}
#include "Seidenranke.cginc"
// Gemeinsame Stickerei für Spitzen- und Hautpass: gleiche Eingänge, gleicher Ton.
// Koordinate läuft um Seitennaht und Gesäß (Bogenlänge), gespiegelt; Bund = Nullinie.
// Hebt nur Deckung an, ersetzt Farbe nur anteilig nach bereich (0 = unberührt).
void stickerei(float3 p,float3 farbe,float nass,float bereich,inout float3 c,inout float alpha,inout float r,inout float metal){
 bereich*=stickGate;
 if(bereich<.004)return;
 // Vertrag: oben vorzeichenbehaftet vom kalibrierten Sitz (lageRelativ, gespiegelt),
 // unten vordere Lokalkoordinate; hinten läuft das Motiv über das Gesäß weiter.
 float2 q=p.y>1.13?lageRelativ(p):float2(abs(p.x)+.5*max(-p.z,0.),p.y-.923);
 float3 ton=c;float rau=r;float a0=alpha;
 Seidenranke(p,q,_Lagen.z,farbe,nass,alpha,bereich,ton,alpha,rau);
 c=ton;r=rau;alpha=max(alpha,a0);metal*=1.-bereich;
}
float laceStrip(float x,float at,float halfWidth){return halfWidth-abs(x-at);}
float laceRange(float y,float lo,float hi){return min(y-lo,hi-y);}
float laceFront(float3 p){
 return smoothstep(.008,.102,p.z);
}
// The brief has one fitted pattern for both the inset and tulle. At the
// inseam use a rounded bridge, not the two leg contours from the FBX.
float4 slipPattern(float3 p){
 float x=abs(p.x),y=p.y,z=p.z;
 float cut=_Lagen.z;
 float f=smoothstep(-.069,.060,z);
 float along=atan2(x,z-.006)*.153;
 float side=smoothstep(.018,.19,x);
 bool thin=cut>.5&&cut<1.5;
 bool belt=cut>2.5&&cut<3.5;
 bool dotted=cut>4.5&&cut<5.5;
 bool lace=cut>3.5&&cut<4.5;
 float waist=lerp(1.015,.970,f)+lerp(.038,.083,f)*side;
 if(lace)waist-=.011;
 if(belt)waist+=.013*(1.-side);
 if(dotted)waist+=.007;
 float t=saturate((y-.866)/(.11+(.031*(1.-f))));
 float tuck=1.-smoothstep(.866,.939,y);
 float taper=smoothstep(.9,1.039,y);
 float scallop=(lace?.0034:.0016)*sin((y-.915)*303.)*taper;
 float front=.029+.053*t*t+.004*t+(cut<.5?.012:thin?-.005:.0)*t+scallop;
 float back=.012+.015*tuck+.021*pow(t,5.)+(lace?.009:dotted?.006:0.)*pow(t,4.);
 float radius=lerp(back,front,f);
 float inset=lerp(.0092+.013*tuck+.005*t*t,.025+.034*t*t,f);
 // Taper before the two leg charts diverge. A sewn, solid strip joins
 // the ends, so the outside net need never wrap onto either thigh.
 float bridge=.0126+.034*smoothstep(.031,.091,z)+.002*smoothstep(.042,.098,-z);
 radius=min(radius,bridge+.077*smoothstep(.918,.976,y));
 inset=min(inset,bridge-.0016+.069*smoothstep(.922,.976,y));
 float rise=y-.857-.54*x-.005*smoothstep(.013,.083,-z);

 float face=min(rise,waist-y);
 float net=min(face,radius-x);
 float solid=min(face-.0024,inset-x);
 // Vorderbahn: Das Futter füllt vorn das ganze Netzfeld bis unter das Band
 // (Rand 4 mm innen), nicht nur den schmalen Steg. Nur Deckung, nie weniger als
 // zuvor; seitlich läuft sie über z aus. Gespiegelt in Ablauf.Luecke (Lückenprobe).
 solid=max(solid,min(min(face-.0024,radius-.004-x),z-.045));
 float rim=laceStrip(y,waist,belt?.0057:thin?.0036:.0045);
 float welt=min(laceStrip(x,radius,.00255),face+.0021);
 float wire=max(rim,welt);
 // A split side band finishes at the hip without a dangling cut end.
 if(cut>1.5&&cut<3.5||cut>5.5){
    float under=laceStrip(y,waist-.027*smoothstep(.018,.087,x)*(1.-smoothstep(.091,.186,x)),.0023);
    wire=max(wire,min(under,x-radius));
 }
 if(belt){
   float beltLine=1.069+.006*side;
   wire=max(wire,laceStrip(y,beltLine,.0042));
   float v=1.09-.84*x;
   float diagonal=laceStrip(y,v,.0046);
   wire=max(wire,min(min(diagonal,laceRange(y,waist,beltLine)),z-.045));
   float hookX=.124-(y-.99)*.482;
   wire=max(wire,min(min(laceStrip(x,hookX,.0039),laceRange(y,waist,beltLine)),z-.06));
 }
 if(cut>1.5&&cut<2.5&&_Lagen.x*_Lagen.y>.5){
   float band=1.041+.042*smoothstep(.02,.171,x);
   wire=max(wire,laceStrip(y,band,.0037));
   float v=.013+.026*smoothstep(.0,.97,(1.10-y)/.118);
   net=max(net,min(min(v-x,z-.074),y-waist));
   wire=max(wire,min(min(laceStrip(x,v,.0038),z-.074),y-waist));
 }
 return float4(solid,net,along,wire);
}
float4 biasPattern(float3 a){
 float x=abs(a.x),y=a.y,z=a.z;
 float cut=_Lagen.z;
 bool crossBack=cut>1.5&&cut<2.5;
 bool belt=cut>2.5&&cut<3.5;
 bool bardot=cut>3.5&&cut<4.5;
 bool swiss=cut>4.5&&cut<5.5;
 bool crossed=cut>5.5;
 float front=laceFront(a);
 float angle=atan2(x,z-.025);
 float around=angle*.139;
 float join=_Lagen.x*_Lagen.y;
 float wire=-1.,windowEdge=-1.,opaque=-1.;
 if(x>.185&&y>=1.10&&!bardot)return float4(-1.,-1.,-1.,-1.);
 if(y>=1.10){
  // Wide curved mesh over independently bound cups. Mesh stops at the
  // armhole. Two narrow bands continue around the spine.
  float shoulder=smoothstep(.04,.142,x);
  float outer=smoothstep(.119,.176,x);
  float mitte=1.-smoothstep(.0,.076,x);
  float apex=1.392+.025*shoulder-.071*outer;
  float neck=apex-(crossBack?.002:belt?.004:bardot?.014:.036)*mitte;
  float upper=lerp(bardot?1.371:1.324,neck,front);
  float low=lerp(1.238,1.235-.012*shoulder,front);
  if(crossed){
   upper=lerp(upper,1.261+.141*smoothstep(.0,.109,x)-.109*outer,front);
   low+=.011*mitte;
  }
  float span=laceRange(y,low,upper);
  float rim=max(.0039-abs(y-upper),.005-abs(y-low));
  float arch=1.-smoothstep(.016,.052,x);
  if(!belt&&!bardot&&!crossBack&&!swiss){
   float steg=.054*(1.-smoothstep(.0,.052,x));
   float bogen=low+steg;
   span=min(span,y-bogen);
   rim=max(rim,min(.0026-abs(y-bogen),.052-x));
  }
  float2 uvLace=lageRelativ(a)*float2(.932,1.012);
  float theta=atan2(uvLace.y,uvLace.x);
  float petalRadius=max(.026,_Passmass.z)+(cut<1.5?0.:.0013*cos(theta*6.+.15)+.00069*cos(theta*12.));
  float lining=petalRadius-length(uvLace);
  // A scalloped opaque inset, sewn to a transparent floral ground. The
  // presentation and the underlying support do not rely on the same straps.
  opaque=min(lining,z-.09);
  windowEdge=min(span,bardot?.182-x:z-.017);
  wire=min(rim,bardot?.192-x:z+.006);
  if(!bardot){
   float straps=max(laceStrip(y,upper,.00395),laceStrip(y,low,.0044));
   if(!crossBack&&!crossed){
     float joinSide=1.-smoothstep(-.048,.035,z);
     straps=max(straps,min(laceStrip(y,low+.023*joinSide,.0027),.043-z));
   }
   wire=max(wire,min(straps,.059-z));
   if(crossBack){
    float v=.011+.053*smoothstep(1.395,1.539,y);
    float halter=min(laceStrip(x,v,.0046),z+.003);
    float loop=min(laceStrip(y,1.545,.0059),.012-z);
    wire=max(wire,min(max(halter,loop),laceRange(y,1.382,1.56)));
    if(join>.5){
     float t=clamp((y-1.101)/.182,0.,1.);
     // Side curves converge into the narrow front bridge.
     float archT=smoothstep(1.106,1.257,y);
     float bridge=.013+.028*archT;
     wire=max(wire,min(min(.00386-abs(x-bridge),low+.003-y),z-.08));
     windowEdge=max(windowEdge,min(min(.013+.028*archT-x,low+.003-y),z-.093));
    }
   }else{
    float adjust=smoothstep(1.27,1.515,y);
    float strapX=lerp(.077+.033*adjust,.116-.006*adjust,front);
    float start=upper-.0023;
    wire=max(wire,min(laceStrip(x,strapX,belt?.0049:.00392),laceRange(y,start,1.548)));
   }
  }
  if(belt){
   float t=(y-1.233)/.148;
   float petal=(.011+.129*pow(max(0.,1.-t),1.46));
   float contour=.009+.12*sqrt(max(.0,t));
   float gusset=max(laceStrip(x,petal,.0047),laceStrip(x,contour,.0028));
   wire=max(wire,min(min(gusset,z-.066),laceRange(y,low,upper)));
  }
  if(crossed){
   opaque=min(lining,z-.09);
   float binding=laceStrip(y,low,.0061);
   if(z>.074){
     float t=saturate((y-1.332)/.079);
     float bandX=.066+.044*t;
     float traceX=.106+.004*t+.008*sin(3.141593*t);
     float traeger=min(max(.0039-abs(x-bandX),.0028-abs(x-traceX)),laceRange(y,1.332,1.409));
     float strapX=.116-.006*smoothstep(1.27,1.515,y);
     float up=min(laceStrip(x,strapX,.00392),laceRange(y,1.402,1.548));
     wire=max(max(binding,traeger),up);
   }
   windowEdge=max(windowEdge,min(lining+.009,z-.066));
  }
  if(bardot){
   float arm=(x-.25)*.823-(y-1.382)*.568;
   // The short lace sleeve has its own slanted hem on the upper arm.
   if(x>.179&&y>1.278&&y<1.53){
    windowEdge=min(.022-abs(arm),.105-abs(z-.021));
    wire=min(max(laceStrip(arm,-.021,.003),laceStrip(arm,.021,.004)),.098-abs(z-.021));
    opaque=-1.;
   }
  }
 }else{
  float4 slip=slipPattern(a);
  opaque=slip.x;windowEdge=slip.y;around=slip.z;wire=slip.w;
 }
 if(swiss&&join>.5){
   // Swiss-dot bodice. A keyhole lies between the narrow clasp band
   // and the back of the waist. Its piping has a constant physical width.
   float upper=lerp(1.295,1.30,front);
   float mitte=.998+.056*smoothstep(.03,.188,x);
   float lower=lerp(mitte,.951+.096*smoothstep(.021,.175,x),front);
   float body=min(laceRange(y,lower,upper),.224-x);
   float t=(y-1.081)/.163;
   float hole=min(min(.079*sqrt(max(.0,t))*(1.12-.13*t*t)-x,1.244-y),-.012-z);
   if(y<1.081)hole=-.99;
   windowEdge=max(windowEdge,min(body,-hole));
   if(z<.0&&y<1.31&&y>1.085)wire=min(wire,-hole);
   wire=max(wire,min(max(.0046-abs(hole),min(laceStrip(y,1.281,.0059),-.005-z)),body+.0046));
   if(z<.016&&y>1.297)wire=min(wire,max(.0048-abs(x-(.087+.021*smoothstep(1.249,1.489,y))),1.301-y));
   if(z<.016)wire=max(wire,min(.0052-abs(x-(.087+.021*smoothstep(1.249,1.489,y))),laceRange(y,1.281,1.542)));
 }
 return float4(opaque,windowEdge,around,wire);
}

float4 classicPattern(float3 a){
 float x=abs(a.x),y=a.y,z=a.z;

  float side=smoothstep(.019,.132,z);
  float away=smoothstep(.105,.175,x);
  float bridge=smoothstep(.001,.071,x);
  float rise=1.301+.086*bridge+.021*smoothstep(.055,.108,x)-.109*away;
  float upper=lerp(1.293,rise,side);
  float lower=1.233-.013*side+.012*side*(1.-bridge);
  float neckline=upper-y,hem=y-lower;
  float cover=min(neckline,hem);
  float width=atan2(x,z-.025)*.134;
  // Twin satin straps continue over the shoulder and divide at the back.
  float rear=1.-smoothstep(-.037,.04,z);
  float open=smoothstep(1.286,1.525,y);
  float shoulder=lerp(lerp(.098,.109,open),lerp(.047,.109,open),rear);
  float fork=.013+.025*rear*(1.-open);
  float harness=max(.0053-abs(x-shoulder),.00275-abs(x-shoulder-fork));
  harness=min(harness,y-lerp(1.265,1.349,side));
  harness=min(harness,1.558-y);

  float inset=.181-x;
  float panel=min(inset,cover);
  float backCut=smoothstep(1.05,1.57,atan2(x,z-.025))*(1.-smoothstep(2.4,2.88,atan2(x,z-.025)));
  float cup=lerp(panel,min(panel,.015-abs(y-1.267)),backCut);
  return float4(max(cup,harness),cover,width,hem);
}

float satinEdge(float distance,float width){
 float aa=clamp(fwidth(distance)*.618,.00019,.0031);
 return smoothstep(-aa,aa,width-abs(distance));
}
// Deep opaque backings move with the actor. Net openness affects the outer
// lace only. The lining is shared by the low quality and the ray-lit paths.
bool Schutzbereich(float3 p){
 return (p.y>.787&&p.y<1.104&&abs(p.x)<.136)||(p.y>1.219&&p.y<1.44&&p.z>.025&&abs(p.x)<.163);
}
float unterseite(float3 p){
 float a=abs(p.x);
 if(p.y>1.13){
    float2 q=lageRelativ(p);
    float tiefe=p.x>0.?_Passmass.x:_Passmass.y;
    float d=length(float3(q.x,q.y,(p.z-tiefe)*.788));
    return max(d/max(.026,_Passmass.z),max((.155-p.z)*17.,(.026-a)*10.));
 }
 float dist=slipPattern(p).x;
 // The depth-writing joins under the two textile charts share the
 // character's rest coordinates, including when a seam is fully gone.
 float mitte=min(.0136+.014*smoothstep(.03,.092,p.z)-a,min(p.y-.806,.91-p.y));
 mitte=min(mitte,.126-abs(p.z+.006));
 return 1.-(max(dist,mitte)-.00128)*64.;
}
// Abstandsmaß der vereinigten Deckung: wo das Sichtschutz-Tuch (tuch>0) liegt,
// zählt es wie ein Punkt nahe der Futtermitte. Außerhalb bleibt protect unverändert,
// innerhalb der bisherigen Deckung ändert sich nichts. Nur für Farbe und Lichtfront;
// die Deckung selbst bildet Figur.shader per max(core,tuch).
float unterseiteVereint(float protect,float tuch){
 return tuch>.001?min(protect,lerp(1.6,1.,tuch)):protect;
}
float3 saumBewegung(float3 p,float3 N,float wet,float druck){
 float stretch=rsqrt(max(.21,_Schnitt.y));
 float a=abs(p.x);
 float wave=sin(p.x*168.+p.y*242.+1.72*cos(74.*p.z+62.*p.y));
 float zone=1.-smoothstep(.0,.034,min(abs(p.y-1.264),abs(p.y-.963)));
 float slack=(.5+.5*wave)*(.00024+zone*.00133)*stretch;
 float rise=max(.00152,.00168*_Schnitt.x+slack*(1.-wet*.76)-druck*.00072);
 return N*rise;
}
// The continuous opaque backing is dyed separately from the outer net.
// Vary yarn direction and sheen rather than outlining the patch.
float Linienzug(float t,float width,float aa){
 return 1.-smoothstep(max(.001,width-aa),width+aa,abs(t));
}
float3 Jacquard(float3 p,float zone,float core,float micro,float wet,float3 N,float3 V,inout float stoffanteil){
 bool oben=p.y>1.13;
 float2 q=oben?lageRelativ(p):float2(abs(p.x),p.y-.923);
 float2 f=float2(q.x+.34*q.y,q.y-.48*q.x-.0035*cos(q.x*51.-.8));
 float a=atan2(f.y,f.x+.00001);
 // Gemeinsame, runde Kontur: nur eine sanfte Ovalform, keine Lappen oder Zacken.
 float naht=zone-.012*cos(2.*a);
 float linie=oben?naht:zone;
 float2 uv=f*float2(77.,49.);
 float aa=max(.003,.58*max(fwidth(uv.x),fwidth(uv.y)));
 float daemm=1.-smoothstep(.049,.139,aa);
 // Slender, staggered laurel leaves. No metal or centre stud.
 float z=uv.x+.196*sin(3.141593*uv.y);
 float h=uv.y+.062*sin(6.283185*z);
 float t=frac(h+.165)-.5;
 float m=frac(z+.5*floor(h+.165))-.5;
 float b=.43*abs(t)+.031;
 float blatt=length(float2((abs(m)-b)*1.02,t*.527));
 float fil=Linienzug(blatt-.159,.018,aa);
 float rippe=Linienzug(abs(m)-b+.043*sin(8.7*t),.013,aa)*(1.-smoothstep(.174,.295,abs(t)));
 float ranken=Linienzug(abs(frac(z+.055*sin(3.14*uv.y))-.5)-.327,.011,aa);
 float schuss=(.56+.44*cos(1660.*f.x+1327.*f.y))*(1.-smoothstep(.018,.056,aa));
 // Lange, gekreuzte Rankenbänder (Satin) laufen quer über den ganzen Stoff bis zu den Nähten.
 // Zwei Scharen mit Schwung, Breite wechselt entlang der Ranke (verjüngt); keine Mitte, kein Kreis.
 float pa=f.y-.55*f.x-.014*sin(f.x*62.+f.y*9.);
 float pb=f.y+.7*f.x+.012*sin(f.x*55.+1.3-f.y*7.);
 float ga=pa*34.,gb=pb*29.;
 float ca=frac(ga)-.5,cb=frac(gb)-.5;
 float aaa=max(.02,.7*fwidth(ga)),aab=max(.02,.7*fwidth(gb));
 float wa=.1+.12*(.5+.5*sin(f.x*41.+f.y*17.+floor(ga)*2.1));
 float wb=.08+.11*(.5+.5*sin(f.x*37.-f.y*21.+floor(gb)*1.7+1.));
 float ra=1.-smoothstep(wa-aaa,wa+aaa,abs(ca));
 float rb=1.-smoothstep(wb-aab,wb+aab,abs(cb));
 // Dünne Gegenführung als Filigran neben jedem Band, Verschränkung durch wechselndes Darüber.
 float fa=1.-smoothstep(.02-.4*aaa,.02+aaa,abs(abs(ca)-wa-.13));
 float fb=1.-smoothstep(.02-.4*aab,.02+aab,abs(abs(cb)-wb-.13));
 float ueber=step(0.,sin(f.x*58.+f.y*44.));
 rb*=1.-.55*ra*ueber;
 ra*=1.-.55*rb*(1.-ueber);
 float band=max(ra,rb);
 float filig=max(fa,fb)*(1.-band)*.6;
 float wild=saturate(max(band,filig)*daemm+(1.-daemm)*.45);
 float flor=saturate(max(wild,(.55*fil+.35*rippe)*daemm));
 // Rand: weich über die Zone, die Ranken tragen die Deckung bis zu den Nähten hinaus.
 float e=1.-smoothstep(.868,oben?1.129:1.113,linie);
 float auslauf=saturate(e+max(band,filig)*daemm*.85*(1.-smoothstep(1.0,1.75,linie)));
 if(oben){
  // Oberes Netz: Das Ornament wächst vom bestätigten Sitz nach außen und läuft nach
  // wenigen Millimetern (Ruheeinheiten) hinter der geschützten Deckung zum Netz aus.
  // Keine Flächenanhebung: nur der Faden selbst trägt Deckung, unabhängig vom Netz-Regler.
  float dm=max(0.,zone-1.091)*max(.026,_Passmass.z);
  float abfall=1.-smoothstep(0.,.004,dm);
  abfall*=abfall;
  auslauf=max(band,filig)*daemm*abfall*(.5+.5*(1.-smoothstep(1.091,1.6,zone)));
 }
 stoffanteil=max(core,auslauf);
 float3 dunkel=_Farbe.rgb;
 float hell=smoothstep(.04,.65,dot(dunkel,float3(.25,.58,.17)));
 float3 schatten=lerp(dunkel*.36,float3(.058,.046,.039),hell);
 float3 garn=dunkel*.493+schatten;
 float glanz=.5+.5*dot(N,normalize(float3(-.69,.55,-.51)));
 float schuett=.5+.5*cos(f.y*423.+1.86*cos(f.x*167.)+.71*sin(387.*p.z));
 float lichtfaden=pow(saturate(.5+.5*cos(f.y*510.+1.68*sin(f.x*141.)+19.*dot(N,V))),3.);
 // Ein einziger gewebter Ton: Webung und Glanz nur leicht, keine hellen Ränder oder Flecken.
 float falte=.985+.05*schuett+.06*glanz+.03*micro+.03*schuss+.05*lichtfaden;
 float lauf=smoothstep(.442,1.323,linie);
 float3 grund=garn*falte+lerp(dunkel*.3,float3(.012,.004,.001),hell)*lauf;
 float3 faden=lerp(garn*1.07+dunkel*.1,garn*.86+float3(.02,.014,.013),hell);
 float3 unter=grund*(.8+.2*(1.-max(fa,fb)));
 float3 tuch=lerp(unter,faden,flor*(.3+.12*glanz)*(.6+.4*band))*(1.-.24*wet);
 // Dunkle Farbstoffe bleiben neutral schwarz, ohne Grau-Violett-Stich.
 float grau=dot(tuch,float3(.25,.58,.17));
 return lerp(lerp(float3(grau,grau,grau),tuch,.45),tuch,hell);
}
// Fine plain net over an independently depth-writing fitted lining.
// Bound edges and folded tape use millimetres. Average the yarn footprint
// beyond pixel resolution instead of collapsing the net to opaque satin.
void feintuell(float3 p,float4 stoff,inout float3 c,inout float alpha,inout float r,inout float metal,float wet){
 float x=abs(p.x),y=p.y;
 float rand=stoff.w;
 float aa=clamp(.62*fwidth(stoff.y),.00013,.00136);
 float innen=smoothstep(-aa,aa,stoff.y);
 float band=smoothstep(-.00048,.00051,rand);
 if(max(band,innen)<.0025)discard;
 float2 b=lageRelativ(p);
 float2 netUV=float2(atan2(x,p.z-.012)*.174,y+.029*p.z);
 netUV.y+=.0016*sin(x*91.+p.z*37.)+.0007*cos(x*41.+p.y*113.);
 netUV=mul(float2x2(.796,.606,-.606,.796),netUV)*float2(435.,522.);
 float2 breit=fwidth(netUV);
 float2 ersatz=1.-smoothstep(float2(.119,.119),float2(.719,.719),breit);
 float2 masche=pow(saturate(.5+.5*cos(6.283185*netUV)),4.8);
 masche=lerp(float2(.251,.251),masche,ersatz);
 float faser=masche.x+masche.y-masche.x*masche.y;
 float randnaht=1.-smoothstep(.00017,.00057+aa*.39,abs(rand-.00137));
 float linie=1.-smoothstep(.00017,.00047+aa*.29,abs(rand-.00287));
 float stich=smoothstep(.15,.55,cos((netUV.x+netUV.y)*2.1));
 float staerke=saturate(_Tuelligkeit);
 float draht=clamp(.019+.915*staerke+(faser-.438)*(.22+.566*staerke),.009,1.);
 float grund=saturate(max(.32,_Schnitt.z)*draht+wet*.042);
 alpha=max(band,innen*grund);
 float faltig=.5+.5*cos(287.*p.z+177.*p.y+2.01*sin(199.*x-81.*y));
 float3 tuch=_Farbe.rgb;
 float lichthof=smoothstep(.04,.45,dot(tuch,float3(.25,.58,.17)));
 float3 seide=tuch*(.89+.626*faser+.065*faltig)+lerp(tuch*.32,float3(.030,.021,.027),lichthof)*(.322+1.04*faser+.33*faltig);
 float kroese=saturate(1.-smoothstep(.0008,.011,abs(stoff.y)));
 alpha=saturate(alpha+(1.-alpha)*kroese*innen*(.072+.102*faltig));
 float3 einfassung=_Farbe.rgb*(.582+.361*randnaht+.33*linie*stich);
 c=lerp(seide,einfassung,band);
 // Vorderes Höschen (Hauch-Tüll): Das Netz füllt sich stetig mit einem
 // einzigen dunklen, feinen Futtergewebe. Nur Deckung und Farbe, nie
 // weniger als zuvor; der Rand läuft in z und x weich aus, ohne Streifen.
 float futter=(p.y<1.10?1.:0.)*smoothstep(.02,.075,p.z)*(1.-smoothstep(.06,.1,x))*innen;
 // Dieselbe Vorderbahn wie im Hautpass (stoff.x): Netz und Futter schließen lückenlos.
 float bahn=(p.y<1.10?1.:0.)*smoothstep(.02,.075,p.z)*smoothstep(-aa,aa,stoff.x);
 futter=max(futter,bahn);
 // Ruhiges, tonales Futter ohne körnige Dunkelflecken; Deckung bleibt unverändert.
 float3 dunkelFutter=_Farbe.rgb*(.76+.05*faltig+.03*faser)+float3(.004,.003,.003);
 c=lerp(c,dunkelFutter,futter*(1.-band));
 alpha=max(alpha,futter);
 r=.791-band*.143-.073*faser-.114*wet;metal=0.;
 float zierBereich=smoothstep(.004,.06,alpha)*(1.-band);
 if(p.y>1.13){
  // Oben nur Ornament nahe der geschützten Deckung: Abfall in Metern, nicht über die ganze Schale.
  float dm=max(0.,unterseite(p)-1.091)*max(.026,_Passmass.z);
  float abfall=1.-smoothstep(0.,.004,dm);
  zierBereich*=abfall*abfall;
 }else{
  // Unten nur auf dem blickdichten Futter, mit weichem Saum von wenigen Millimetern.
  zierBereich*=smoothstep(-.0028,.0014,stoff.x);
 }
 stickerei(p,_Farbe.rgb,wet,zierBereich,c,alpha,r,metal);
}
void spitze(float3 p,float3 welt,inout float3 n,inout float3 c,inout float alpha,inout float r,inout float metal,float wet){
  float4 design=float4(-1.,-1.,-1.,-1.);
  if(_Lagen.z>.5)design=biasPattern(p);
  else if(p.y>1.10)design=classicPattern(p);
  else design=slipPattern(p);
  if((p.x>0.?_Trennung.x:_Trennung.y)>.5&&p.y<(_Trennung.z>.5?1.592:1.52)&&p.z>.02){
    bool halter=_Lagen.z>1.5&&_Lagen.z<2.5;
    float x=abs(p.x);
    float mid=halter?.011+.053*smoothstep(1.395,1.539,p.y):_Lagen.z<.5?.098+.011*smoothstep(1.286,1.525,p.y):.116-.006*smoothstep(1.27,1.515,p.y);
    float ab=_Lagen.z<.5?1.405:halter?1.395:_Lagen.z>2.5&&_Lagen.z<3.5?1.418:1.415;
    if(halter&&_Trennung.z>.5&&p.y>ab&&x<.076)discard;
    if(p.y>ab&&abs(x-mid)<(_Lagen.z<.5?.018:.0075))discard;
  }
  float3 vNacre=p;
  if((p.y>1.1?_Lagen.x:_Lagen.y)<.5)discard;
  if(_Lagen.z>.5&&_Lagen.z<1.5){
    feintuell(p,design,c,alpha,r,metal,wet);return;
  }
  float solid=design.x,edge=design.y,along=design.z,distHem=design.w;
  float width=clamp(fwidth(edge)*.62,.00028,.00137);
  float x=abs(vNacre.x),y=vNacre.y;
  bool top=y>1.10;
  float wave=(along+.005)*169.81;
  float highEdge=step(edge+.00001,distHem);
  float festoon=.0148+.0039*cos(wave)+.00125*cos(2.*wave);
  float trim=edge+festoon;
  float net=smoothstep(-width,width,trim);
  if(top&&x>.185&&_Lagen.z<.5)net=0.;
  if(_Lagen.z>.5||!top)net=1.;
  float inner=smoothstep(-width*.8,width*.8,solid);
  if(_Lagen.z<.5&&max(net,inner)<.009)discard;

  float seamU=along+.021*sin((y-.69)*9.4);
  float2 weave=float2(seamU,(y+.35*(top?0.:1.)))+float2(.0,.015)*sin(20.*along);
  float3 flower=tex2D(_Spitze,weave*float2(11.9,12.7)).rgb;
  float thread=clamp(flower.g*1.41,0.,1.);
  float stars=clamp(flower.b*1.32,0.,1.);
  float openwork=clamp(.34+.99*flower.r+.86*flower.g+.91*stars,.0,1.);
  float rail=1.-smoothstep(.00083,.00097+width,abs(trim-.0012));
  float picot=1.-smoothstep(.00027,.00046+width,abs(trim-.0043+.00095*cos(wave*5.)));
  float cording=max(rail,picot)*net;
  float satin=1.-smoothstep(.0026,.00292+width,abs(solid-.0041));
  float catchlight=(1.-smoothstep(.00015,.0005+width,abs(solid-.0037)))*.57;
  float hemstitch=(1.-smoothstep(.00017,.00039+width,abs(solid-.0084)))*.77;
  float full=inner*(1.-net);
  float deep=max(0.,edge);
  float panel=top?1.-smoothstep(.045,.109,abs(along-.048)):smoothstep(.022,.102,along);
  float placement=lerp(.79,1.,panel);
  // Raised cord of a princess seam continues into the garter edge.
  float seamX=top?.093+.011*sin(31.*(y-1.31)):.046+.46*(y-.883);
  float seam=1.-smoothstep(.0006,.00116+width,abs(x-seamX));
  seam*=inner*smoothstep(.08,.15,vNacre.z)*smoothstep(.012,.029,edge);
  float needle=1.-smoothstep(.00019,.00055+width,abs(abs(x-seamX)-.0037));
  needle*=smoothstep(.10,.169,vNacre.z)*smoothstep(.011,.026,edge);
  metal=clamp(stars*net+.33*hemstitch+.26*needle+.62*picot*net+.24*seam,0.,1.);
  float pad=max(satin,max(seam,cording));
  float floral=clamp(max(thread*net*placement,cording),0.,1.);
  float covering=max(inner,net*max(openwork,cording));
  if(covering<.016)discard;
  float shine=smoothstep(.0002,.0095,solid);
  float3 ink=_Farbe.rgb;
  float3 dye=lerp(ink*.32,ink,shine);
  dye*=1.+.11*sin(along*418.+y*273.)*(1.-smoothstep(.002,.021,edge));
  float3 filament=lerp(ink*1.59,float3(.137,.091,.092),.49);
  dye=lerp(dye,filament,floral*.95);
  dye=lerp(dye,ink*1.83,pad*.92);
  dye+=float3(.031,.024,.021)*catchlight;
  dye=lerp(dye,float3(.672,.355,.141),metal*.84);
  float fuellung=0.;
  if(_Lagen.z>.5||!top){
   bool flowers=_Lagen.z>2.5&&_Lagen.z<3.5;
   bool dotted=_Lagen.z>4.5&&_Lagen.z<5.5;
   bool crossed=_Lagen.z>5.5;
   bool gathered=_Lagen.z>3.5&&_Lagen.z<4.5;
   float bound=design.w;
   float2 surface=float2(atan2(x,vNacre.z-.014)*.157,y+.046*vNacre.z);
   float2 netUV=mul(float2x2(.766,.643,-.643,.766),surface)*float2(623.,841.);
   float2 screen=fwidth(netUV);
   // Analytically average the very fine weave when its periods are subpixel.
   float2 gauze=cos(6.283185*netUV)*(1.-smoothstep(float2(.104,.104),float2(.875,.875),screen));
   float threads=.168+.084*(gauze.x+gauze.y)+.062*gauze.x*gauze.y;
   float bodyMesh=smoothstep(-width,width,edge);
   float biasTape=smoothstep(-.00058,.00067,bound);
   float2 dots=surface*float2(48.,58.);
   dots.x+=.5*fmod(floor(dots.y),2.);
   float pixelDot=min(.092,.53*fwidth(dots.y));
   float spot=1.-smoothstep(.068-pixelDot,.085+pixelDot,length(frac(dots)-.5));
   if(!dotted&&!gathered)spot=0.;
   float corner=length(float2(x-.113,(y-1.365)*1.03));
   float sideBloom=length(float2((x-.11)*.98,y-1.008));
   float appliq=flowers?min(.042-min(corner,sideBloom),vNacre.z-.048):-.11;
   float reliefLace=clamp(1.55*flower.g+.35*flower.r,0.,1.);
   float petal=flowers?reliefLace*smoothstep(-.017,.003,appliq):0.;
   if(flowers){
    float2 spur=top?float2(x-.105,(y-1.36)*1.18):float2(x-.114,(y-1.014)*.94);
    float3 petals=tex2D(_Spitze,spur/float2(.237,.232)*float2(1.,-1.)).rgb;
    float appliqueMask=1.-smoothstep(.043,.054,length(spur));
    petal=max(petal,clamp(1.52*petals.g+petals.b,0.,1.)*appliqueMask*smoothstep(.041,.086,vNacre.z));
   }
   float infill=bodyMesh*clamp(.086+threads*.535+.079*flower.r+.62*spot+(gathered?.37*reliefLace:0.),.1,.98);
   float backingMask=smoothstep(-.0021,.0011,solid);
   // Vorderes Höschen: Das Netz zwischen den Nähten füllt sich stetig mit
   // dem feinen dunklen Futtergewebe (nur Deckung und Farbe erhöhen, nie
   // senken). Breite wie der Zwickel (bis ca. 3 cm), weicher Auslauf nach
   // außen und oben, damit keine gerade Hell-Dunkel-Stufe bleibt.
   float hoeschen=top?0.:smoothstep(.02,.09,vNacre.z)*smoothstep(-.0012,.0045,edge)*(1.-smoothstep(.034,.074,x));
   float edgeFade=smoothstep(-.0017,.0004,bound);
   float laceEdge=0.;
   if(gathered){
    laceEdge=smoothstep(-width,width,.0085+.0033*cos(4.31*wave)+edge);
    laceEdge*=1.-smoothstep(.0008,.011,edge);
    laceEdge*=clamp(reliefLace*1.84+.16*spot+.12,0.,1.);
   }
   if(crossed){
    float2 rosette=top?float2(x-.081,(y-1.312)*1.03):float2(x-.028,(y-.927)*1.2);
    float3 petals=tex2D(_Spitze,rosette/(top?.25:.181)*float2(1.,-1.)).rgb;
    float lace=max(smoothstep(.074,.236,petals.g),smoothstep(.48,.83,flower.g)*.79);
    float collar=1.-smoothstep(.0,.018,-edge+.004*sin(along*305.));
    float spray=1.-smoothstep(.041,.094,length(rosette));
    float accents=clamp(spray*smoothstep(.136,.602,petals.g)*.62+collar*lace*.54,0.,.94);
    petal=max(petal,accents*smoothstep(.052,.109,vNacre.z));
    infill=bodyMesh*clamp(.068+threads*.606+.15*flower.r,.0,.98);
    if(top&&vNacre.z<.0&&y<1.327)infill=max(infill,.18*smoothstep(1.233,1.263,y)*(1.-smoothstep(1.296,1.324,y)));
   }
   // Metallic embroidery over an opaque satin inset and a second open
   // mesh fabric. The matte bias tape has a separate thread direction.
   float2 motif=top?float2(x-.112,y-1.339):float2(x-.039,y-.967);
   float3 floret=tex2D(_Spitze,motif*float2(6.57,-6.57)).rgb;
   float ring=1.-smoothstep(.00054,.00177+width,abs(solid-.0012));
   float overlap=1.-smoothstep(.0,top?.025:.014,-solid);
   float cord=clamp(1.48*floret.g+.45*floret.r,0.,1.)*overlap;
   float gilding=0.;
   float ground=clamp(.11+.19*flower.r+.13*threads+.04*flower.g,.0,.76);
   float3 underDye=ink*1.49;
   float3 lining=underDye*(.82+.137*(gauze.x+gauze.y)+.08*flower.g);
   float3 cotton=ink*.49;
   dye=lerp(cotton,lining,max(backingMask,hoeschen));
   dye=lerp(dye,cotton*.22,max(cord,ground*backingMask));
   dye=lerp(dye,cotton*.43,clamp(spot*.83+petal+laceEdge,0.,1.));
   dye=lerp(dye,float3(.423,.272,.128),gilding*.69);
   dye=lerp(dye,ink*.51,biasTape);
   float stitch=(1.-smoothstep(.0001,.00031+width,abs(bound-.0013)))*biasTape;
   dye+=float3(.008,.006,.007)*stitch;
   pad=max(ring,max(biasTape,petal));
   floral=max(cord,max(spot*bodyMesh,max(petal,laceEdge)));
   metal=gilding*.74;
   covering=max(biasTape,max(max(max(inner,infill),min(bodyMesh,backingMask)),max(petal,laceEdge)));
   covering=max(covering,max(min(cord,bodyMesh),ring));
   if(!top&&y<.93)covering*=smoothstep(-.0017,.00023,max(edge+.0036,bound));
   if(_Farbe.r>.44&&_Farbe.g>.32){
    dye=float3(.409,.321,.254)*(.85+.146*gauze.x);
    dye=lerp(dye,float3(.897,.766,.589),max(petal,biasTape));
   }
   covering=max(covering,hoeschen);
   if(covering<.025)discard;
   fuellung=hoeschen;
  }
  // Match the backing to the actual dyed fabric, including ivory.
  float3 matched=ink*(.776+.193*shine+.72*thread)+float3(.018,.012,.014)*floral;
  dye=lerp(dye,matched,inner*(1.-metal*.92)*.64);

  float front=smoothstep(.094,.13,p.z);
  float2 Mitte=lageRelativ(p);
  float deckung=(1.-smoothstep(.032,.067,length(Mitte)))*front;
  float rand=min(smoothstep(-.002,.004,edge),top?front:1.);
  // The heavy thread follows a rising stem across the panel. Offset the
  // repeat from the centre of the facing so the stud in the texture
  // reads as part of the embroidered branch, also in the ivory variant.
  float2 broche=top?float2(x-.112,y-1.339):float2(x-.039,y-.967);
  float curve=top?.46+.068*_Lagen.z:-.783+.041*_Lagen.z;
  float cs=cos(curve),sn=sin(curve);
  float2 loc=float2(broche.x*cs-broche.y*sn,broche.x*sn+broche.y*cs);
  float3 motifA=tex2D(_Spitze,loc*float2(6.57,-6.57)).rgb;
  float2 ext=top?float2(x-.062,y-1.287):float2(x+.007,y-.917);
  float3 motifB=tex2D(_Spitze,float2(.918*ext.x+.396*ext.y,.396*ext.x-.918*ext.y)*9.67).rgb;
  float flowerA=1.-smoothstep(.032,.077,length(broche));
  float flowerB=1.-smoothstep(.013,.029,length(ext));
  float border=top?smoothstep(.058,.133,vNacre.z):smoothstep(.031,.091,vNacre.z);
  float branches=max(motifA.g*flowerA,motifB.g*flowerB);
  float braid=max(motifA.b*flowerA,motifB.b*flowerB);
  float lace=saturate((1.28*branches+.43*braid))*border;
  float white=smoothstep(.28,.64,ink.r);
  float needlework=smoothstep(.00017,.0013,solid);
  float kante=(1.-smoothstep(.00008,.00068+width*.67,abs(solid-.0021)))*inner;
  float3 alloy=lerp(float3(.51,.28,.126),float3(.84,.563,.251),white);
  float3 facing=lerp(ink*1.04,ink*.57,saturate(.59*motifA.r+.36*motifB.r));
  float3 raisedThread=lerp(ink*1.46+float3(.119,.093,.083),float3(.982,.81,.61),white);
  facing=lerp(facing,raisedThread,lace*(.57+.16*white));
  float lustre=.14*kante;
  facing=lerp(facing,alloy,lustre*.81);
  float dec=step(.5,_Lagen.z)*border*(_Lagen.z<2.5?0.:1.);
  float corded=saturate(lace*dec*rand);
  float art=saturate(max(needlework,corded));
  dye=lerp(dye,facing,art*dec);
  metal=lerp(metal,lustre,dec*art);
  floral=max(floral,corded*.82);
  covering=max(covering,corded);
  float applique=top?1.-smoothstep(.037,.087,length(Mitte)):1.-smoothstep(.004,.028,-solid);
  float weich=top?(.126+.59*deckung)*rand:0.;
  float garn=smoothstep(.03,.44,floral)*applique*rand;
  float woven=saturate(.13+.46*applique+.423*garn);
  if(_Lagen.z>.5)covering=max(covering,woven*rand);
  c=dye;
  alpha=max(inner,min(1.,max(weich,covering)*max(.31,_Schnitt.z)+wet*.08*net));
  float veil=saturate(_Tuelligkeit);
  float support=max(inner,_Lagen.z>.5||!top?smoothstep(-.00048,.00052,distHem):cording);
  float raised=max(support,floral*lerp(.4,.91,veil));
  alpha=saturate(max(raised,alpha*lerp(.046,1.39,veil)));
  if(support>.986||solid>.0001)alpha=1.;
  alpha=max(alpha,fuellung*.97);
  c=dye;
  if(_Lagen.z>.5||!top){
     // The applique and its relief share the carrier's contour.
     if(max(max(edge,solid),distHem)<-.0011)discard;
     metal*=1.-inner;
  }
  r=clamp(.548-.10*pad-.127*metal+.045*floral-.158*wet,.197,.67);
  // Stickerei nur auf dem stets deckenden Kern, mit schmalem weichem Fadenrand.
  float stickRand=smoothstep(-.0028,.0014,solid);
  stickerei(p,_Farbe.rgb,wet,smoothstep(.004,.06,alpha)*stickRand,c,alpha,r,metal);
  float detail=.00036*pad+.00019*floral+.00011*metal+.00037*corded+.00015*lustre*dec*rand+.00034*exp(-abs(solid-.0026)*365.);
  float3 dx=ddx(welt),dy=ddy(welt);
  float3 a=cross(dy,n),b=cross(n,dx);
  float scale=dot(dx,a);
  n=normalize(n-.49*sign(scale)*(ddx(detail)*a+ddy(detail)*b)/(abs(scale)+1e-8));
}
#endif
