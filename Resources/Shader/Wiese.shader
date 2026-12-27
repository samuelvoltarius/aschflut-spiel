Shader "Aschflut/Wiese" {
 SubShader {
 Tags { "Queue"="Geometry+53" "RenderType"="Opaque" "DisableBatching"="True" }
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Cull Off
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 5.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "Brise.cginc"
 #include "Dunst.cginc"
 #include "Bodenwetter.cginc"
 struct Wurzel {float4 ort;float4 merkmal;};
 StructuredBuffer<Wurzel> _Horste;StructuredBuffer<uint> _Felder;StructuredBuffer<float4> _Mitten;
 uint _Zahl,_Ecken;int _Stufe;
 float _WieseFov,_WieseNah,_WieseMittel,_WieseEnde,_WieseBand0,_WieseBand1,_WieseBand2;
 float4 _WieseSchrumpf;
 float3 _BottomLight,_TopLight,_FogWater;
 float _Gewitter;
 float4 _Point[24],_Power[24];int _Amount;
 StructuredBuffer<float4> _WaldrandGruppen;StructuredBuffer<uint> _WaldrandFelder;
 uint _DetailModus;float _WaldrandWeite,_WaldrandBand;
 struct Out {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 c:TEXCOORD1;float4 nv:TEXCOORD2;SHADOW_COORDS(3) float2 w:TEXCOORD4;};
 float3 WieseGewichte(float d){
    float t0=saturate((d-(_WieseNah-_WieseBand0))/max(2.*_WieseBand0,.0001));
    t0=t0*t0*(3.-2.*t0);
    float t1=saturate((d-(_WieseMittel-_WieseBand1))/max(2.*_WieseBand1,.0001));
    t1=t1*t1*(3.-2.*t1);
    float t2=saturate((d-(_WieseEnde-_WieseBand2))/max(_WieseBand2,.0001));
    t2=t2*t2*(3.-2.*t2);
    return float3(1.-t0,min(t0,1.-t1),min(t1,1.-t2));
 }
 float3 Lotterie(uint p){
    p ^= p >> 16;p *= 0x7feb352du;p ^= p >> 15;p *= 0x846ca68bu;p ^= p >> 16;
    return float3(p&1023u,(p>>10)&1023u,p>>20)/float3(1024,1024,4096);
 }
 struct WaldrandTeil {float3 P;float3 N;float3 c;float durch;};
 float3 WaldrandWuerfel(uint p){
    p^=p>>16;p*=0x7feb352du;p^=p>>15;p*=0x846ca68bu;p^=p>>16;
    return float3(p&1023u,(p>>10)&1023u,(p>>20)&2047u)/float3(1024.,1024.,2048.);
 }
 uint WaldrandStreu(uint p){
    p^=p>>16;p*=0x7feb352du;p^=p>>15;p*=0x846ca68bu;p^=p>>16;
    return p;
 }
 WaldrandTeil WaldrandBlatt(uint v,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk,float2 stoss){
    WaldrandTeil t;
    uint l=v/12u,q=v%12u;
    float3 a=WaldrandWuerfel(h+61u+l*137u);
    float winkel=(l==0u?0.:3.14159265)+(a.x-.5)*1.15;
    float cs=cos(winkel),sn=sin(winkel);
    float2 ld=dir*cs+seite*sn;
    float2 ls=float2(-ld.y,ld.x);
    float len=(.036+.048*a.z)*sk;
    float wid=(.010+.008*a.y)*sk;
    float w0=wid*.24,w1=wid,w2=wid*.07;
    float s;float w;
    if(q==0u){s=0.;w=-w0;}else if(q==1u){s=0.;w=w0;}
    else if(q==2u){s=.46;w=-w1;}else if(q==3u){s=0.;w=w0;}
    else if(q==4u){s=.46;w=w1;}else if(q==5u){s=.46;w=-w1;}
    else if(q==6u){s=.46;w=-w1;}else if(q==7u){s=.46;w=w1;}
    else if(q==8u){s=.96;w=-w2;}else if(q==9u){s=.46;w=w1;}
    else if(q==10u){s=.96;w=w2;}else{s=.96;w=-w2;}
    float hmid=(.010+.012*a.y)*sk,htip=(.004+.009*a.z)*sk;
    float hh=s<.05?.0015:(s<.9?hmid:htip);
    hh+=abs(w)/max(w1,.0001)*.0035*sk*step(.05,s);
    float2 o=ld*(s*len)+ls*w;
    float gy=dot(grad,o);
    float3 P=basis+float3(o.x,gy+hh,o.y);
    float s2=s*s;
    float flut=(BruchBoee(basis.xz)*(.004+.004*_Talwind.z)+.003*sin(_Talwind.w*4.3+a.x*9.+l*2.1))*saturate(_Talwind.z*.7+.35);
    P.xz+=_Talwind.xy*flut*s2+stoss*.014*s2;
    P.y+=flut*.55*s2*(.5+.5*sin(_Talwind.w*5.1+a.y*7.));
    float wq=w/max(w1,.0001);
    float3 N=normalize(float3(-grad.x+ls.x*.18*wq-ld.x*.14,1.,-grad.y+ls.y*.18*wq-ld.y*.14));
    float3 col=lerp(float3(.050,.062,.024),float3(.118,.080,.038),smoothstep(.18,.82,a.x));
    col=lerp(col,float3(.070,.094,.036),saturate(a.y*.65-.12));
    col=lerp(col,float3(.152,.116,.060),saturate((a.z-.68)*2.4));
    col*=.86+.20*s+.07*(1.-abs(wq));
    t.P=P;t.N=N;t.c=col;t.durch=.55;
    return t;
 }
 WaldrandTeil WaldrandKraut(uint v,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk,float2 stoss){
    WaldrandTeil t;
    uint b=v/6u,q=v%6u;
    float3 a=WaldrandWuerfel(h+211u+b*97u);
    float winkel=((float)b-1.5)*.78+(a.x-.5)*1.35;
    float cs=cos(winkel),sn=sin(winkel);
    float2 bd=dir*cs+seite*sn;float2 bs=float2(-bd.y,bd.x);
    float len=(.062+.103*a.y)*sk;
    float breit=(.0042+.0040*a.z)*sk;
    float spitz=(.0006+.0010*a.x)*sk;
    float lean=(.018+.060*a.z)*sk;
    float boe=BruchBoee(basis.xz);
    float bend=.055+.035*_Talwind.z;
    float2 wind=_Talwind.xy*(boe*bend+.028*sin(_Talwind.w*4.1+a.x*8.+b*1.9))+stoss*.070;
    float2 tipOff=bd*lean+wind*len;
    float2 baseOff=bs*((float)b-1.5)*.005*sk;
    bool tip=(q==2u||q==4u||q==5u);
    float quer;
    if(q==2u||q==5u)quer=-spitz;else if(q==4u)quer=spitz;else if(q==0u)quer=-breit;else quer=breit;
    float2 o=baseOff+bs*quer+(tip?tipOff:float2(0.,0.));
    float3 P=basis+float3(o.x,0.,o.y);
    P.y+=dot(grad,o)+(tip?len:.0015);
    float3 N=normalize(float3(-grad.x*.6+bs.x*.35+bd.x*(wind.x*.5+.10*(a.y-.5)),.82,-grad.y*.6+bs.y*.35+bd.y*(wind.y*.5+.10*(a.y-.5))));
    float3 unten=lerp(float3(.028,.056,.020),float3(.054,.082,.032),a.z);
    float3 oben=lerp(float3(.062,.104,.044),float3(.098,.132,.058),a.y);
    float3 trocken=lerp(float3(.100,.082,.042),float3(.138,.114,.062),a.x);
    float trock=step(.78,a.z);
    unten=lerp(unten,trocken*.74,trock*.70);
    oben=lerp(oben,trocken,trock*.88);
    float3 col=lerp(unten,oben,tip?1.:0.)*(.86+.22*a.x);
    t.P=P;t.N=N;t.c=col;t.durch=.68;
    return t;
 }
 WaldrandTeil WaldrandZweig(uint v,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk){
    WaldrandTeil t;
    float3 a=WaldrandWuerfel(h+331u);
    float L=(.080+.078*a.y)*sk;
    float W=(.0045+.0055*a.x)*sk;
    float Hh=(.006+.010*a.z)*sk;
    float kron=(a.x-.5)*.030*sk;
    uint qu=v/6u,s=qu/2u,side=qu&1u,w=v%6u;
    float tt;
    if(s==0u)tt=(w==0u||w==1u||w==3u)?0.:.5;
    else tt=(w==0u||w==1u||w==3u)?.5:1.;
    bool ridge=(w==1u||w==3u||w==4u);
    float tap=(tt<.25||tt>.75)?.42:1.;
    float ww=W*tap,hh=Hh*tap;
    float along=(tt-.5)*L;
    float quer=ridge?0.:(side==0u?-ww:ww);
    quer+=kron*sin(3.14159265*tt);
    float2 o=dir*along+seite*quer;
    float3 P=basis+float3(o.x,0.,o.y);
    P.y+=dot(grad,o)+(ridge?hh:-.0015);
    float3 N;
    if(side==0u)N=normalize(float3(-seite.x*Hh-grad.x*W,W,-seite.y*Hh-grad.y*W));
    else N=normalize(float3(seite.x*Hh-grad.x*W,W,seite.y*Hh-grad.y*W));
    float pale=smoothstep(.42,.68,a.z);
    float3 rinde=lerp(float3(.042,.035,.028),float3(.085,.068,.050),a.x);
    float3 splint=lerp(float3(.128,.102,.066),float3(.182,.148,.096),a.y);
    float3 col=lerp(rinde,splint,pale);
    col*=.80+.26*tt;
    if(ridge)col*=1.10;
    t.P=P;t.N=N;t.c=col;t.durch=.02;
    return t;
 }
 float3 WaldrandKapselPunkt(uint pod,uint idx,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk){
    float3 a=WaldrandWuerfel(h+431u+pod*83u);
    float rad=(.010+.013*a.z)*sk;
    float hoehe=(.032+.052*a.y)*sk;
    float2 tilt=dir*(a.x-.5)*.9+seite*(a.z-.5)*.9;
    float2 off=dir*((a.x-.5)*.05*sk)+seite*((a.z-.5)*.05*sk)+tilt*rad*.35;
    float3 N=normalize(float3(-grad.x,1.,-grad.y));
    float3 ax=normalize(N+float3(tilt.x,0.,tilt.y)*.55);
    float3 u=normalize(cross(ax,float3(dir.x,0.,dir.y)+float3(.001,0.,.002)));
    float3 wv=cross(ax,u);
    float3 mitte=basis+float3(off.x,0.,off.y);
    mitte.y+=dot(grad,off)+rad*.62;
    uint f=idx/3u,l=idx%3u;
    uint r;
    if(f==3u)r=l==0u?0u:(l==1u?2u:1u);
    else r=l<2u?(f+l)%3u:3u;
    if(r==3u)return mitte+ax*hoehe;
    float ang=(float)r*2.0943951+a.x*6.2831853+(float)pod*1.3;
    return mitte+(u*cos(ang)+wv*sin(ang))*rad;
 }
 WaldrandTeil WaldrandKapsel(uint v,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk){
    WaldrandTeil t;
    uint pod=v/12u,local=v%12u;
    uint f=local/3u;
    float3 p0=WaldrandKapselPunkt(pod,f*3u+0u,h,basis,grad,dir,seite,sk);
    float3 p1=WaldrandKapselPunkt(pod,f*3u+1u,h,basis,grad,dir,seite,sk);
    float3 p2=WaldrandKapselPunkt(pod,f*3u+2u,h,basis,grad,dir,seite,sk);
    float3 P=WaldrandKapselPunkt(pod,local,h,basis,grad,dir,seite,sk);
    float3 N=normalize(cross(p1-p0,p2-p0));
    if(N.y<0.)N=-N;
    float3 a=WaldrandWuerfel(h+431u+pod*83u);
    float3 col=lerp(float3(.074,.049,.030),float3(.126,.090,.046),a.x);
    col=lerp(col,float3(.148,.119,.064),smoothstep(.55,.9,a.z));
    col*=.88+.18*a.y;
    t.P=P;t.N=N;t.c=col;t.durch=.28;
    return t;
 }
 float3 WaldrandSteinPunkt(uint pod,uint ring,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk){
    float3 a=WaldrandWuerfel(h+541u+pod*97u);
    float rx=(.011+.014*a.x)*sk,rz=(.008+.010*a.y)*sk,hh=(.007+.015*a.z)*sk;
    float winkel=a.x*6.2831853;
    float2 ex=dir*cos(winkel)+seite*sin(winkel);float2 ez=float2(-ex.y,ex.x);
    float2 off=dir*((a.y-.5)*.07*sk)+seite*((a.z-.5)*.07*sk);
    if(ring==4u){
       float2 ap=off+ex*((a.z-.5)*rx*.4)+ez*((a.x-.5)*rz*.4);
       float3 P=basis+float3(ap.x,0.,ap.y);P.y+=dot(grad,ap)+hh;
       return P;
    }
    float kb=(float)ring*1.5707963+.3927;
    float2 o=off+ex*(cos(kb)*rx)+ez*(sin(kb)*rz);
    float3 P=basis+float3(o.x,0.,o.y);
    P.y+=dot(grad,o)-.0025*sk;
    return P;
 }
 WaldrandTeil WaldrandStein(uint v,uint h,float3 basis,float2 grad,float2 dir,float2 seite,float sk){
    WaldrandTeil t;
    uint pod=v/12u,local=v%12u;
    uint face=local/3u,li=local%3u;
    uint ring0=face,ring1=(face+1u)%4u;
    float3 p0=WaldrandSteinPunkt(pod,ring0,h,basis,grad,dir,seite,sk);
    float3 p1=WaldrandSteinPunkt(pod,ring1,h,basis,grad,dir,seite,sk);
    float3 p2=WaldrandSteinPunkt(pod,4u,h,basis,grad,dir,seite,sk);
    float3 N=normalize(cross(p1-p0,p2-p0));
    if(N.y<0.)N=-N;
    float3 P=WaldrandSteinPunkt(pod,li==0u?ring0:(li==1u?ring1:4u),h,basis,grad,dir,seite,sk);
    float3 a=WaldrandWuerfel(h+541u+pod*97u);
    float3 col=lerp(float3(.070,.068,.063),float3(.128,.120,.105),a.x);
    col=lerp(col,float3(.082,.088,.086),smoothstep(.45,.8,a.y));
    col*=.86+.20*a.z;
    t.P=P;t.N=N;t.c=col;t.durch=.0;
    return t;
 }
 Out WaldrandVs(uint ii,uint k){
    Out o=(Out)0;
    uint gruppe=_WaldrandFelder[ii];
    float4 ort=_WaldrandGruppen[gruppe*2u];
    float4 saat=_WaldrandGruppen[gruppe*2u+1u];
    uint platz=k/24u,v=k%24u;
    uint teile=(uint)(saat.w+.5);
    if(platz>=teile){o.pos=float4(2.,2.,2.,1.);o.w=float2(0.,0.);return o;}
    uint h=WaldrandStreu(gruppe*747796405u+platz*2891336453u+0x9E3779B9u);
    int typ=(int)(ort.w+.5);
    float wahl=(float)(WaldrandStreu(h+12345u)&0xFFFFFFu)/16777216.;
    int art;
    if(typ==0){if(wahl<.34)art=4;else if(wahl<.60)art=2;else if(wahl<.82)art=0;else if(wahl<.94)art=1;else art=3;}
    else if(typ==1){if(wahl<.38)art=0;else if(wahl<.64)art=2;else if(wahl<.80)art=3;else if(wahl<.92)art=1;else art=4;}
    else if(typ==2){if(wahl<.40)art=1;else if(wahl<.66)art=0;else if(wahl<.86)art=3;else if(wahl<.94)art=2;else art=4;}
    else{if(wahl<.36)art=1;else if(wahl<.60)art=3;else if(wahl<.82)art=0;else if(wahl<.94)art=4;else art=2;}
    float3 ra=WaldrandWuerfel(h+701u);
    float winkel=6.2831853*ra.x+(float)platz*1.37+saat.x*6.2831853;
    float radius=.035+.285*sqrt(ra.y);
    float2 off=float2(cos(winkel),sin(winkel))*radius;
    float2 grad=saat.yz;
    float sk=.80+.26*saat.x;
    float3 basis=ort.xyz+float3(off.x,0.,off.y);
    basis.y+=dot(grad,off)-(.004+.003*ra.z);
    float yaw=6.2831853*ra.z+saat.x*4.1+(float)platz*.9;
    float2 dir=float2(cos(yaw),sin(yaw));float2 seite=float2(-dir.y,dir.x);
    float d0=distance(basis,_WorldSpaceCameraPos);
    float2 touch=0.;
    if(d0<15.){
       [unroll] for(int a=0;a<12;a++)touch+=BruchStoss(basis.xz,_Talspur[a]);
       touch/=max(.81,length(touch));
    }
    WaldrandTeil t;
    if(art==0)t=WaldrandBlatt(v,h,basis,grad,dir,seite,sk,touch);
    else if(art==1)t=WaldrandKraut(v,h,basis,grad,dir,seite,sk,touch);
    else if(art==2)t=WaldrandZweig(v,h,basis,grad,dir,seite,sk);
    else if(art==3)t=WaldrandKapsel(v,h,basis,grad,dir,seite,sk);
    else t=WaldrandStein(v,h,basis,grad,dir,seite,sk);
    float2 wet=BruchNiederschlag(ort.xyz);
    float schnee=saturate(wet.x*(1.15+.55*t.N.y)-.32*saat.x-.10*ra.x);
    t.c*=1.-.26*wet.y;
    t.c=lerp(t.c,float3(.47,.53,.60),schnee*.80);
    t.P.y=basis.y+(t.P.y-basis.y)*lerp(1.,.80,saturate(wet.x*.7+wet.y*.3));
    float d=distance(ort.xyz,_WorldSpaceCameraPos);
    float sicht=saturate((_WaldrandWeite-d)/max(_WaldrandBand,.001));
    sicht=sicht*sicht*(3.-2.*sicht);
    sicht*=saturate((d-.55)/.65);
    o.w=float2(0.,sicht);
    o.P=t.P;o.c=t.c;o.nv=float4(normalize(t.N),t.durch);
    o.pos=mul(UNITY_MATRIX_VP,float4(t.P,1.));
    TRANSFER_SHADOW(o);
    return o;
 }
 Out vs(uint ii:SV_InstanceID,uint k:SV_VertexID){
    if(_DetailModus>0)return WaldrandVs(ii,k);
    Out o=(Out)0;
    uint feld=_Felder[ii];
    uint id=k/_Ecken;uint key=feld*32u+id/_Zahl;
    Wurzel root=_Horste[key];float3 base=root.ort.xyz;
    if(root.ort.w<.001){o.pos=float4(2.,2.,2.,1.);return o;}
    float dl=distance(_Mitten[feld].xyz,_WorldSpaceCameraPos.xyz)*_WieseFov;
    o.w=BruchSpanne(WieseGewichte(dl),(float)_Stufe);
    uint i=id%_Zahl;
    float3 r=Lotterie(77u+key*62u+i);
    bool aehre=(i==1u||i==6u)&&r.y<root.merkmal.z;
    float2 orientation;
    sincos(6.2831853*r.x,orientation.x,orientation.y);
    float2 rad=float2(-orientation.y,orientation.x);
    base.xz+=rad*(r.z*.089);
    float d=distance(base,_WorldSpaceCameraPos);
    float2 wet=BruchNiederschlag(base);
    float laenge=root.ort.w*(aehre?1.31+r.y*.32:.484+.52*r.y+.13*r.z);
    laenge*=1.-smoothstep(_WieseSchrumpf.x,_WieseSchrumpf.y,dl);
    laenge*=1.-.33*wet.y-.52*wet.x;
    uint j=k%_Ecken,seg=j/6u,t=j%6u;
    bool endcap=seg*6u+3u==_Ecken;
    float u=t==2u||t==3u||t==5u?1.:0.;
    float h=(float(seg)+u)/float((_Ecken+3u)/6u);
    float sid=t==1u||t==4u||t==5u?1.:-1.;
    if(endcap&&t==2u)sid=0.;
    float girth=aehre?.0027+.0081*smoothstep(.35,.754,h):(.0044+.006*r.z)*(1.-h*.561);
    girth*=(_Ecken==3u?2.36:(_Ecken==9u?1.45:1.));
    float3 delta=base-_WorldSpaceCameraPos;
    float2 tangent=delta.zx*float2(-1,1)*rsqrt(dot(delta.xz,delta.xz)+.001);
    float2 side=orientation*(dot(orientation,tangent)<0.?-1.:1.);
    side=normalize(lerp(side,tangent,.25+.75*smoothstep(3.,21.,d)));
    float2 touch=0.;
    if(d<15.){
       [unroll] for(int a=0;a<12;a++)touch+=BruchStoss(base.xz,_Talspur[a]);
       touch/=max(.81,length(touch));
    }
    float b=BruchBoee(base.xz);
    float bend=(aehre?.161:.265)+.059*_Talwind.z;
    float2 breeze=_Talwind.xy*(b*bend+.064*sin(_Talwind.w*4.9+base.x*2.7+base.z*4.9));
    float2 push=touch*1.14+(rad*(aehre?.134:.239+.524*r.z)+breeze)*(1.-.65*length(touch));
    float2 tip=push*min(.981,rsqrt(.87+dot(push,push)*.751));
    float3 P=base;
    P.xz+=h*h*tip*laenge+side*(girth*sid);
    P.y+=laenge*h*(1.-h*.56*saturate(dot(tip,tip))-.23*length(touch));
    float3 tint=lerp(float3(.038,.088,.012),float3(.194,.26,.043),.43+.46*r.z);
    float gold=saturate(root.merkmal.y-.141+.286*r.x);
    tint=lerp(tint,lerp(float3(.132,.12,.021),float3(.314,.252,.073),r.y),smoothstep(.24,.89,gold));
    if(aehre)tint=lerp(tint,float3(.389,.322,.151),.88*smoothstep(.28,.91,h));
    tint*=root.merkmal.x*(.161+.581*sqrt(h))*(1.-.42*wet.y);
    tint=lerp(tint,float3(.576,.648,.71),saturate(wet.x*(1.34+.63*h)-.38*r.z));
    o.c=tint;
    o.nv=float4(normalize(float3(-tip.x*.43+rad.x,.825,-tip.y*.43+rad.y)),h+(aehre?1.:0.));
    o.P=P;o.pos=mul(UNITY_MATRIX_VP,float4(P,1.));
    TRANSFER_SHADOW(o);return o;
 }
 float4 ps(Out i):SV_Target {
    clip(BruchDither(i.w,i.pos.xy));
    float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
    float d=distance(P,_WorldSpaceCameraPos);
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float3 n=normalize(i.nv.xyz);
    float s=SHADOW_ATTENUATION(i);
    float sun=saturate(dot(n,L));
    float rim=pow(saturate(-dot(L,V)),3.);
    float3 tint=(.181+.612*sun+.164*i.nv.w+(rim*.621)*i.nv.w*float3(1.,.839,.51))*_LightColor0.rgb*(s*.87+.13);
    float3 col=i.c*(lerp(_BottomLight,_TopLight,.74)+tint);
    col+=pow(saturate(dot(n,normalize(L+V+.00001))),25.)*.025*s*_LightColor0.rgb;
    if(d<12.){
        [loop] for(int j=0;j<min(12,_Amount);j++){
           float3 dir=_Point[j].xyz-P;
           float sq=dot(dir,dir);
           float v=saturate(1.-sq*_Point[j].w);
           col+=i.c*_Power[j].rgb*v*v/(.65+sq)*(.133+.68*abs(dot(n,dir*rsqrt(sq+.03))));
        }
    }
    float air=1.-exp2(-max(d-6.,0.)*(.0063+.0028*(_DunstSonne.w-1.)+.005*_Gewitter+.00003*d));
    float3 mist=BruchSchleier(_FogWater,L,V,d,_Gewitter);
    return float4(lerp(col,mist,air),1.);
 }
 ENDCG
 }
 }
}
