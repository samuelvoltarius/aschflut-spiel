Shader "Aschflut/Kaskade" {
 Properties {
    _Wirbel("Strömung",2D)="gray"{}
    _Strom("Zufluss",Vector)=(0,0,0,0)
    _Fallwind("Höhenwind",Vector)=(0,0,0,0)
    _Abfluss("Abfluss",Vector)=(0,1,1,0)
 }
 SubShader {
 Tags {"Queue"="Transparent-28" "RenderType"="Transparent" "DisableBatching"="True"}
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Blend One OneMinusSrcAlpha
 Cull Off ZWrite Off ZTest LEqual
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "Kaskade.cginc"
 #include "AutoLight.cginc"

 struct Bild {
    float4 pos:SV_POSITION;
    float3 P:TEXCOORD0;
    float3 N:TEXCOORD1;
    float4 uv:TEXCOORD2;
    float4 q:TEXCOORD3;
    SHADOW_COORDS(4)
 };

 Bild vs(Zulauf v){
    Bild o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.N=UnityObjectToWorldNormal(v.normal);
    o.uv=v.uv;o.q=v.q;
    if(v.q.x<.5){
       float a=v.uv.y-_Strom.x*.643;
       float seed=v.uv.w*12.44;
       float x=v.uv.z;
       float s=sin(9.49*a+5.73*x+seed)+.5*sin(26.77*a-12.31*x+seed*.5);
       float t=v.q.y*min(1.,max(0.,p.y-.2)*2.1);
       float edge=pow(abs(v.uv.x),5.);
       p+=o.N*((.011+.023*t+.018*t*edge)*s+.041*_Strom.y-.013*_Strom.z);
       // Volume: thicker sheet and wider banks with discharge, weighted by t so the
       // foot and the bank rim stay on the original surface (no clipping, no seams).
       float3 quer=cross(float3(0,1,0),o.N);
       quer/=max(.001,length(quer));
       p+=o.N*(.07*_Abfluss.x*t*(1.-.5*edge)*(.8+.2*s));
       p+=quer*(v.uv.x*v.uv.z*.3*(_Abfluss.z-1.)*t*(1.-edge));
       p.xz+=_Fallwind.xy*min(6.,_Fallwind.z)*t*.009*(.84+.52*s);
    }else if(v.q.x<1.5){
       float wave=sin(16.*length(v.uv.xy)-_Strom.x*4.+v.uv.y);
       p.y+=.0075*wave*(1.+.8*_Abfluss.x)+.004*_Strom.y+.008*_Abfluss.x;
    }
    o.P=p;
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    TRANSFER_SHADOW(o);
    return o;
 }

 // The reflection lies on the same flat lake as the terrain renderer. Cast the
 // reflected ray against the sloping drop, then break it with the moving surface.
 float4 Abbild(Bild i,float3 V,float3 N,float licht){
    if(V.y<=.003)return 0;
    float2 w=i.P.xz;
    float t=_Strom.x;
    float4 a=tex2D(_Wirbel,w*float2(.213,.746)+t*float2(-.021,.067));
    float4 b=tex2D(_Wirbel,w*float2(.461,.29)+t*float2(-.031,-.052));
    float2 kr=sin(float2(dot(w,float2(4.,2.5))+t*1.8,w.y*5.31+sin(2.4*w.x)+t+1.57));
    float3 spiegel=normalize(float3(.031*kr.x+.074*(a.g-.5),1.,.026*kr.y+.065*(b.r-.5)));
    float3 ray=reflect(-V,spiegel);
    float3 mitte=i.q.yzw;
    float3 wand=N+float3(0,.39,0);
    float gegen=-dot(wand,ray);
    float tiefe=dot(i.P-mitte,wand)/max(.15,gegen);
    float3 punkt=i.P+ray*tiefe-mitte;
    float x=dot(punkt.xz,float2(-N.z,N.x));
    float f=punkt.y/i.uv.w;
    float breit=i.uv.z*(1.05-.54*f+.23*cos(10.*f));
    float band=1.-smoothstep(.49,1.09,abs(x)/(max(.46,breit))+.53*(a.r-.5));
    float ende=smoothstep(-.02,.049,f)*(1.-smoothstep(.89,1.06,f));
    float feuchte=smoothstep(.22,.616,a.r*.51+b.g*.49);
    float alpha=band*ende*feuchte*smoothstep(.14,.41,gegen)*smoothstep(.2,1.6,tiefe);
    alpha*=1.-smoothstep(.8,1.,max(abs(i.uv.x),abs(i.uv.y)));
    float3 c=Felslicht(.62,licht)*float3(.586,.804,.888);
    return ImDunst(c,alpha*(.28+.154*b.g),i.P,V);
 }

 float4 Schwall(Bild i,float3 V,float licht){
    float2 p=i.uv.xy;
    float seed=i.q.w;
    float t=_Strom.x;
    float2 q=p*i.uv.zw;
    float r=length(q);
    float see=i.q.z;
    float k=i.q.y;
    float4 a=tex2D(_Wirbel,q*.258+float2(seed-.053*t,-.113*t));
    float2 o=(a.gr-.5)*.136;
    float4 b=tex2D(_Wirbel,q*float2(.471,.311)+o+float2(.052*t,-.184*t));
    float4 c=tex2D(_Wirbel,q*.674+(b.rg-.5)*.107+float2(seed+.137*t,-.097*t));
    float2 ziel=p+o;
    ziel.x+=.037*sin(p.y*8.-t*.717+seed*3.1);
    // A broad white core feeds the downstream tongues. Radial wakes break up into bubbles.
    float verlust=length(ziel*float2(.77,1.285-.476*ziel.y));
    float energie=saturate(.93-verlust+.206*(k-1.)+.38*(a.r-.5)+.22*(c.r-.5)+.083*_Strom.y+.22*_Abfluss.x+.15*_Abfluss.w);
    float rand=1.-smoothstep(.674,1.,length(p)+.071*(a.g-.5));
    float wellen=sin(16.81*r-4.9*t+2.7*b.r+3.4*a.g);
    float brandung=smoothstep(.413,.903,wellen)*smoothstep(.437,.79,a.r+.34*(c.g-.5));
    float zellen=smoothstep(.18,.67,.91*c.b+.491*b.b+.217*b.r);
    float schaum=smoothstep(.176,.812,energie+.164*zellen+.35*(b.g-.5)+.39*(a.g-.5));
    float helle=saturate(.218+1.08*schaum+.376*zellen+.237*brandung);
    float3 wasser=lerp(float3(.041,.183,.208),float3(.341,.55,.548),a.r);
    float3 weisse=Felslicht(.798,licht)*float3(.909,.963,1.)*(.83+.296*c.g+.154*b.a);
    float3 farbe=lerp(wasser,weisse,helle);
    float tau=smoothstep(.693,.86,c.a+.12*(b.r-.5))*_Strom.w;
    farbe+=_LightColor0.rgb*(.129*brandung+.235*tau)*licht;
    float alpha=rand*(.152+.416*energie+.531*schaum+.116*zellen+.193*brandung*see)*(1.+.25*_Abfluss.x);
    return ImDunst(farbe,alpha,i.P,V);
 }

 float4 Vorhang(Bild i,float3 V,float3 N,float licht){
    float t=_Strom.x;
    float fall=i.q.y;
    float gischt=i.q.z;
    float x=i.uv.z;
    float a=i.uv.y;
    float seed=i.uv.w;
    // a is time of flight, not height. Features stretch as a jet accelerates.
    float2 u=float2(x*.296+seed,(a-.642*t)*.366);
    float4 grob=tex2D(_Wirbel,u);
    float2 wirbel=(grob.rg-.5)*float2(.038,.041);
    float4 fein=tex2D(_Wirbel,u*float2(2.28,1.9)+wirbel+float2(seed,t*.046));
    float4 strom=tex2D(_Wirbel,float2(.418*x+.011*a+seed,.028*(a-t*.386)+seed)+.59*wirbel);
    float2 feld=u*float2(2.79,3.546)+.498*wirbel+(fein.rg-.5)*.019;
    float4 perlen=tex2D(_Wirbel,feld+float2(-seed,-t*.032));
    float4 seide=tex2D(_Wirbel,float2(x*.683+seed+wirbel.x,.076*(a-.556*t)));
    float faden=.398*strom.r+.246*strom.g+.235*seide.g+.121*seide.r;
    float schicht=.459*grob.r+.244*grob.g+.297*fein.r;
    float adr=.372*fein.g+.451*perlen.r+.177*perlen.g;
    float flocken=smoothstep(.24,.718,perlen.b*.89+.431*fein.b+.125*perlen.g);
    float zaeh=saturate(.29+.61*fall);
    float bahn=lerp(schicht,faden,zaeh*.65);
    float seite=(abs(i.uv.x)+(schicht-.5)*.39+(adr-.5)*.211)/(1.+.45*(_Abfluss.z-1.));
    float kante=1.-smoothstep(.663+.059*_Strom.y,1.,seite);
    float poren=smoothstep(.19,.421,bahn+.17*(adr-.5)+.069*_Strom.y);
    float wasser=saturate(kante*(.503+.461*fall+.139*gischt)*i.q.w);
    float luft=.092+.471*gischt+1.16*(bahn-.364)+.547*(adr-.5)+.139*flocken;
    luft=saturate(luft+.07*_Strom.y-.051*_Strom.z+.16*_Abfluss.w+.08*_Abfluss.x);
    float schaum=smoothstep(.146,.916,luft);
    float3 n=normalize(N+float3((fein.r-.5)*.562,(grob.g-.5)*.41,(perlen.g-.5)*.39));
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float schimmer=pow(1.-saturate(abs(dot(V,n))),3.);
    float steil=saturate(.27+.67*abs(dot(n,L)));
    float glanz=pow(saturate(dot(reflect(-V,n),L)),32.);
    float3 grund=lerp(float3(.024,.107,.118),float3(.135,.352,.397),saturate(.97*schicht+.286*schimmer));
    grund+=_TopLight*(.391*schimmer+.118*gischt);
    float3 weiss=Felslicht(steil,licht)*float3(.881,.941,1.);
    float3 farbe=lerp(grund,weiss,schaum)*(.782+.298*adr+.125*seide.a);
    float blitz=smoothstep(.654,.84,perlen.a+.159*(fein.r-.5))*.276;
    farbe+=_LightColor0.rgb*licht*(glanz*.53+blitz*flocken);
    farbe=lerp(farbe,farbe*float3(.84,.966,1.09),_Strom.z);
    float alpha=saturate(wasser*(.783+.39*schaum)*lerp(1.,poren,.935*fall));
    return ImDunst(farbe,alpha,i.P,V);
 }

 float4 ps(Bild i):SV_Target {
    float3 V=normalize(_WorldSpaceCameraPos-i.P);
    float3 N=normalize(i.N);
    float licht=.221+.779*SHADOW_ATTENUATION(i);
    if(i.q.x>1.5)return Abbild(i,V,N,licht);
    if(i.q.x>.5)return Schwall(i,V,licht);
    return Vorhang(i,V,N,licht);
 }
 ENDCG
 }
 }
}
