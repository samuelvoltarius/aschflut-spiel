Shader "Aschflut/Kammer" {
 Properties {
  _MainTex("Pigment",2D)="white"{} _Bump("Relief",2D)="bump"{} _Mask("AO",2D)="white"{}
  _Tal("Hang",Float)=0 _Dachschnee("Schnee von oben",Float)=0
  _Streu("Waldboden",2D)="white"{} _StreuN("Waldrelief",2D)="gray"{}
  _Stein("Gestein",2D)="white"{} _SteinN("Struktur",2D)="gray"{}
  _Dye("Glasur",Vector)=(1,1,1,1) _Fire("Glut",Vector)=(0,0,0,0)
  _Param("Metall",Vector)=(0,.7,0,1) _Maps("Karten",Vector)=(0,0,0,0)
  _Cloth("Kacheln",Vector)=(1,1,0,0) _Marine("Wasser",Float)=0 _Halle("Salon",Float)=0
  [PerRendererData] _Flare("Treffer",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags{"Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True"}
 Cull Off
 Pass {
 Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #pragma multi_compile_local __ ASCH_DXR
 #pragma require inlineraytracing : ASCH_DXR
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "Brise.cginc"
 #include "Dunst.cginc"
 #include "Bodenwetter.cginc"
 #include "Abend.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 struct In {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct Out {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float2 uv:TEXCOORD2;float3 c:TEXCOORD3;float leuchten:TEXCOORD5;SHADOW_COORDS(4)};
 sampler2D _MainTex,_Bump,_Mask;
 sampler2D _Streu,_StreuN,_Stein,_SteinN;
 float _Bruch,_Tal,_Gewitter; sampler2D _SaumFeuchte; float4 _SaumOrt;
 float4 _Dye,_Param,_Fire,_Maps,_Cloth,_Flare;
 sampler2D _Abdruck;
 float _Auflage;
 float _Halle,_Marine,_Clock,_Port,_Sea,_Chamber;
 float4 _Kohlen,_Schauer;
 #include "Dachschnee.cginc"
 float _Dachschnee;
 float4 _Point[24],_Power[24];int _Amount;
 float3 _BottomLight,_TopLight,_FogWater;
 #include "Strahlen.cginc"
 #include "Abnutzung.cginc"
 Out vs(In v){
   Out o;
   float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
   if(_Marine>.5&&_Port>.5){
     p.y+=_Sea+.031*sin(p.x*1.72+p.z*1.17+_Clock*1.95)+.027*cos(p.z*2.35-p.x*.64-_Clock);
   }
   if(_Tal>2.5){
     float t=_Talwind.w*4.2;
     float2 move=BruchKrone(p,v.color.a);
     if(_Tal>3.5){
        float wave=sin(p.x*3.2+p.z*2.7-t)+.37*sin(5.47*p.x+3.1*p.z-t*1.67);
        p.xz+=1.46*move+v.color.a*float2(-_Talwind.y,_Talwind.x)*.098*wave;
        p.y+=v.color.a*.04*wave+.12*length(move);
     }else p.xz+=move;
   }
   o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.P=p;
   o.N=UnityObjectToWorldNormal(v.normal);
   o.uv=v.uv*_Cloth.xy+_Cloth.zw;
   o.uv.y=lerp(o.uv.y,1.-o.uv.y,_Maps.x);o.c=v.color.rgb*v.color.rgb;o.leuchten=v.color.a;
   TRANSFER_SHADOW(o);
   return o;
 }
 float3 mapped(float3 N,float3 P,float2 uv,float3 bump){
   float3 p1=ddx(P),p2=ddy(P);
   float2 x=ddx(uv),y=ddy(uv);
   float3 u=cross(p2,N),v=cross(N,p1);
   float3 T=u*x.x+v*y.x,B=u*x.y+v*y.y;
   float inv=rsqrt(max(1.e-14,max(dot(T,T),dot(B,B))));
   return normalize(N*bump.z+(T*bump.x+B*bump.y)*inv*_Param.w);
 }
 float3 brdf(float3 V,float3 N,float3 L,float3 base,float metal,float a){
   float3 H=normalize(V+L);
   float nv=max(.02,dot(V,N)),nl=saturate(dot(L,N)),nh=saturate(dot(H,N)),vh=saturate(dot(V,H));
   float3 f0=lerp(float3(.036,.038,.041),base,metal);
   float3 f=f0+(1.-f0)*pow(1.-vh,5.);
   float a2=a*a*a*a,b=(a2-1.)*nh*nh+1.;
   float D=a2/(3.14159265*b*b+.00001);
   float k=.5*a*a;
   float vis=.25/((nv*(1.-k)+k)*(nl*(1.-k)+k)+.0001);
   return (base*(1.-metal*.92)*.305+min(float3(5,5,5),f*vis*D))*nl;
 }
 float3 BodenZufall(float2 k){
   float3 q=frac(k.xyx*float3(.1031,.103,.0973));
   q+=dot(q,q.yzx+33.33);
   return frac((q.xxy+q.yzz)*q.zyx);
 }
 float GlutKorn(float3 p){
   float3 a=floor(p),f=frac(p);f=f*f*(3.-2.*f);
   float4 x;
   [unroll] for(int j=0;j<4;j++){
     float2 yz=float2(j&1,j>>1);
     x[j]=lerp(BodenZufall(a.xy+float2(0,yz.x)+(a.z+yz.y)*17.3).x,BodenZufall(a.xy+float2(1,yz.x)+(a.z+yz.y)*17.3).x,f.x);
   }
   return lerp(lerp(x.x,x.y,f.y),lerp(x.z,x.w,f.y),f.z);
 }
 float4 ps(Out i):SV_Target{
   float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
   float3 N=normalize(i.N);
   N*=dot(N,V)<-.015?-1.:1.;
   float4 d=tex2D(_MainTex,i.uv);
   clip(d.a-.19);
   // Banner haben keinen Körper für die Kamera. Dicht vor der Linse lösen sie sich im Raster auf, statt das Bild zuzudecken.
   if(_Tal>3.5)clip(smoothstep(.45,1.5,length(P-_WorldSpaceCameraPos))-.02-.96*frac(52.9829189*frac(dot(i.pos.xy,float2(.06711056,.00583715)))));
   float3 aMap=lerp(1,tex2D(_Mask,i.uv).rgb,_Maps.z);
   float3 bump=tex2D(_Bump,i.uv).xyz*2.-1.;
   float2 texcoord=i.uv;
   float2 kiesGrad=0.;float kiesH=0.;
   if(_Tal>.5&&_Tal<1.5){
      // Waldboden: zwei gegeneinander gedrehte Kacheln, grosse/mittlere/kleine
      // Flecken, Feuchte in Mulden, weicher Wegsaum. Alles ohne neue Uniforms.
      float dcam=length(P-_WorldSpaceCameraPos);
      float nah=1.-smoothstep(9.,30.,dcam);
      float amp=lerp(.35,1.,nah);
      float2 fuv=float2(P.x*.3531-P.z*.126,P.z*.3531+P.x*.126);
      float2 fuv2=float2(P.z*.2137+P.x*.0711,P.z*.0711-P.x*.2137)+float2(.37,.61);
      float gross=.5+.25*(sin(P.x*.083+1.9*sin(P.z*.061)+.6)+sin(P.z*.097-1.3*sin(P.x*.057)));
      float mittel=.5+.25*(sin(P.x*.52+1.6*sin(P.z*.37))+sin(P.z*.61-1.4*sin(P.x*.43)+2.));
      float klein=.5+.25*(sin(P.x*1.9+1.2*sin(P.z*1.4))+sin(P.z*2.3-1.1*sin(P.x*1.7)+1.));
      float kachel=smoothstep(.3,.7,gross+.22*(mittel-.5));
      float3 leaves=lerp(tex2D(_Streu,fuv).rgb,tex2D(_Streu,fuv2).rgb,kachel);
      float3 litter=lerp(tex2D(_StreuN,fuv).xyz,tex2D(_StreuN,fuv2).xyz,kachel)*2.-1.;
      float3 rocks=tex2D(_Stein,i.uv*.742).rgb;
      float3 relief=tex2D(_SteinN,i.uv*.742).xyz*2.-1.;
      float kern=1.-smoothstep(.75,1.,i.leuchten);
      float warp=((mittel-.5)*.34+(gross-.5)*.2)*kern;
      float path=smoothstep(.08,.84,i.leuchten+(litter.g-.46*relief.b)*.27+.11+warp);
      float flach=smoothstep(.55,.95,N.y);
      float outcrop=1.-smoothstep(.678,.935,N.y+.131*litter.x+.095*relief.y+.06*(mittel-.5));
      float saum=smoothstep(.06,.3,path)*(1.-smoothstep(.45,.9,path));
      // Feuchte sammelt sich in flachen Mulden, nie auf dem begangenen Kern.
      float feucht=smoothstep(.5,.82,1.-gross+.3*(mittel-.5))*flach*(1.-path)*(1.-outcrop);
      float insel=smoothstep(.6,.8,klein+.25*(gross-.5))*feucht;
      float lum=dot(leaves,float3(.3,.59,.11));
      float3 streu=lerp(leaves,lum*float3(1.55,1.1,.72),.45)*1.46;
      streu*=1.+amp*(.22*(mittel-.5)+.16*(klein-.5));
      streu*=lerp(1.,.6,amp*smoothstep(.64,.82,klein)*(1.-feucht));
      streu=lerp(streu,streu*float3(.66,.72,.62),feucht*.7);
      streu=lerp(streu,lum*float3(.78,1.28,.5)*1.3,insel*.5*amp);
      float3 weg=d.rgb*float3(1.43,1.29,1.212);
      weg=lerp(weg,dot(weg,float3(.3,.59,.11))*float3(1.22,1.,.78),.5);
      float3 rand=lerp(streu,weg*float3(.82,.72,.6)*(.85+.3*klein),saum*.55*amp+saum*.2);
      rand=lerp(rand,streu*1.15,saum*smoothstep(.55,.8,litter.x*.5+.5)*.35*amp);
      float3 fels=rocks*1.17*lerp(float3(.78,.72,.64),1.,smoothstep(.6,1.,outcrop));
      d.rgb=lerp(lerp(rand,weg,path),fels,outcrop);
      bump=lerp(lerp(litter,bump,path),relief,outcrop);
      bump.xy*=lerp(.4,1.,nah);
      aMap.r=lerp(.83,aMap.r,.72*path);
      aMap.g=lerp(aMap.g,max(aMap.g,.8),(1.-feucht)*(1.-path)*(1.-outcrop));
      aMap.g*=1.-.22*feucht;
      // Kleine Kiesel und Wurzelknoten im Saum: glatte Kuppen, lesbar im Licht,
      // mit Pixelgroesse und Distanz ausgeblendet, damit nichts flimmert.
      float2 kp=P.xz/.31;
      float2 kid=floor(kp);
      float3 kz=BodenZufall(kid);
      float2 kd=frac(kp)-.5-(kz.xy-.5)*.4;
      float kr=.1+.1*kz.z;
      float kk=saturate(1.-dot(kd,kd)/(kr*kr));
      float pix=length(float2(length(ddx(P.xz)),length(ddy(P.xz))));
      float kw=step(.45,kz.z)*saum*nah*(1.-smoothstep(.02,.05,pix))*(1.-outcrop);
      kiesH=kk*kk*kw;
      kiesGrad=4.*kk*kd/(kr*kr)*kw*.045;
      d.rgb=lerp(d.rgb,d.rgb*float3(1.2,1.12,1.02)+.02,saturate(kiesH*2.));
   }
   if(_Tal>1.5&&_Tal<2.5){
      float3 axis=abs(N);
      axis*=axis;axis*=axis;axis/=max(.001,axis.x+axis.y+axis.z);
      float2 a=P.zy*.24,b=P.xy*.24,c=P.xz*.24;
      float3 t=tex2D(_MainTex,a).rgb*axis.x+tex2D(_MainTex,c).rgb*axis.y+tex2D(_MainTex,b).rgb*axis.z;
      d.rgb=lerp(d.rgb,t,.82);
      texcoord=axis.x>max(axis.z,axis.y)?a:axis.z>axis.y?b:c;
      bump=tex2D(_Bump,texcoord).xyz*2.-1.;
      aMap=tex2D(_Mask,texcoord).xyz;
   }
   float3 n=lerp(N,mapped(N,P,texcoord,bump),_Maps.y);
   n=normalize(n+float3(kiesGrad.x,0.,kiesGrad.y));
   float3 base=d.rgb*_Dye.xyz*i.c;
   // Lokale, durchgehende Schichtung am Schilfhainer Fels: auf Hang und
   // Felsmaterial, ohne zusätzliche Flächen oder eine Änderung der Kollision.
   if(_Bruch>.5&&_Tal>.5&&_Tal<2.5){
      float ort=1.-smoothstep(24.,38.,length(P.xz-float2(131.,-78.)));
      float fels=(_Tal>1.5)?1.:saturate((.88-N.y)*2.1);
      float schicht=sin(P.y*2.7+sin(P.x*.41+P.z*.23)*.75+sin(P.z*.68)*.22);
      float bruch=sin(P.x*.79+P.z*.47+sin(P.y*.82))*sin(P.z*.91-P.y*.43);
      float schatten=smoothstep(.72,.96,schicht)*(.35+.65*smoothstep(-.4,.65,bruch));
      float kluft=smoothstep(.85,.98,abs(bruch))*smoothstep(-.2,.65,schicht);
      float faktor=ort*fels*smoothstep(1.7,3.8,P.y);
      base*=1.-faktor*(.18*schatten+.10*kluft);
      float moos=faktor*smoothstep(.28,.65,N.y)*smoothstep(.15,.65,bruch)*.32;
      base=lerp(base,base*float3(.58,.78,.45),moos);
   }
   float r=clamp(_Param.y*aMap.g,.17,1.),metal=_Param.x;
   // Schichtbänke im Glockenbruch. Terrain und Geröll nutzen dieselbe
   // räumliche Projektion. Vorsprünge bleiben lesbar, auch an steilen Flächen.
   if(_Bruch>.5 && _Tal>.5 && _Tal<2.5){
     float dUfer=length(P.xz-float2(76.,-64.));
     float ufer=1.-smoothstep(23.,39.,dUfer);
     float felsanteil=_Tal>1.5?1.:1.-smoothstep(.42,.85,N.y);
     float steil=max(felsanteil,ufer*(1.-smoothstep(.72,.955,N.y))*.68);
     float3 an=abs(N); an*=an;an*=an;an/=max(.001,dot(an,1.));
     float gang=P.y+.28*sin(.63*P.z+.2*P.x)+.37*sin(.32*P.x-.173*P.z)+.116*P.x;
     float3 q=P*.32;
     q.y=gang*.412;
     float3 graphit=tex2D(_Stein,q.zy).rgb*an.x+tex2D(_Stein,q.xz).rgb*an.y+tex2D(_Stein,q.xy).rgb*an.z;
     float3 xx=tex2D(_SteinN,q.zy).xyz*2.-1.;
     float3 yy=tex2D(_SteinN,q.xz).xyz*2.-1.;
     float3 zz=tex2D(_SteinN,q.xy).xyz*2.-1.;
     float3 relief=an.x*float3(0.,xx.y,xx.x)+an.y*float3(yy.x,0.,yy.y)+an.z*float3(zz.x,zz.y,0.);
     float3 makro=tex2D(_Stein,(P.xy+P.zy*float2(.45,-.19))*.084+float2(.15,.43)).rgb;
     float breite=length(fwidth(q));float detail=1.-smoothstep(.034,.32,breite);
     float rille=smoothstep(.71,.97,sin(gang*5.31+makro.g*5.45+graphit.g*3.1))*.27*detail;
     float hell=saturate(graphit.g*3.8+.04);
     float3 bank=graphit*float3(1.11,1.065,.975)*(.75+hell*.45)*(1.-rille);
     bank=lerp(bank,makro*.7,.21);
     float moss=steil*smoothstep(.08,.51,N.y+relief.y*.53)*smoothstep(.1,.24,makro.g+.091*xx.x);
     float3 gruen=tex2D(_Streu,P.xz*.7+P.xy*.146).rgb;
     bank=lerp(bank,gruen*float3(.54,.91,.35)+float3(.006,.013,.002),moss*.71);
     float feucht=ufer*(1.-smoothstep(.19,.62+makro.g*.94,P.y))*smoothstep(-2.,-.05,P.y);
     base=lerp(base,bank,steil*(.60+.25*ufer));
     base=lerp(base,base*float3(.56,.64,.59),feucht);
     n=normalize(lerp(n,normalize(N+relief*(.75+.39*detail)),steil*.85));
     r=lerp(r,.34,feucht*.76);
   }
        // Der Wasserstand stammt aus demselben Messgitter wie die Wurzeln.
     // Gewebe der Erdoberfläche bleibt intakt, auch bei flachem Blickwinkel.
     if(_Bruch>.5 && _Tal>.5 && _Tal<2.5 && _SaumOrt.w>.5){
        float2 karte=(float2(P.x,-P.z)-_SaumOrt.xy+.25)*_SaumOrt.z;
        float2 kante=saturate(min(karte,1.-karte)*14.);
        float4 zone=tex2D(_SaumFeuchte,saturate(karte));
        float w=zone.g*kante.x*kante.y;
        float3 a=abs(N); a*=a;a*=a;a/=max(.001,dot(a,1.));
        float3 q=P*.85;
        float3 t=tex2D(_Stein,q.zy).rgb*a.x+tex2D(_Stein,q.xz).rgb*a.y+tex2D(_Stein,q.xy).rgb*a.z;
        float3 ab=tex2D(_Streu,P.xz*.39+P.yy*float2(.33,-.77)).rgb;
        float orn=saturate(t.g*3.4+.12*ab.g);
        float nass=zone.r+(orn-.51)*.17;
        float falte=saturate((.79-N.y)*2.87+zone.b*.59+(_Tal>1.5?.7:0.));
        float tid=w*smoothstep(.22,.6,nass);
        float feucht=w*smoothstep(.02,.58,nass);
        float feinerde=tid*(1.-falte)*(.59+.41*orn);
        float ton=zone.a;
        float3 schlamm=float3(.103,.061,.034)*(.43+.83*orn)+base*float3(.28,.28,.21);
        base=lerp(base,schlamm,feinerde);
        float alge=feucht*falte*smoothstep(.22,.81,orn*.63+ton*.52+ab.g*.53);
        float3 aufwuchs=(t*float3(.33,.56,.16)+float3(.014,.019,.004))*(.5+.64*ton);
        base=lerp(base,aufwuchs,alge*.86);
        base*=1.-.25*feucht;
        r=lerp(r,.27+.17*orn,saturate(.88*tid+.12*feucht));
     }
     float gast=step(.51,_Maps.w);
   float vogel=step(1.51,_Maps.w);
   float abschattung=0.;
   if(_Maps.w>.9){
      abschattung=saturate(i.uv.x);
      metal=saturate(i.uv.y);
      r=lerp(r,lerp(.554,.343,metal),.47);
      aMap.r=1.-.536*abschattung;
   }
   if(gast>.5){
      float3 lp=mul(unity_WorldToObject,float4(P,1)).xyz;
      float holz=sin(dot(lp,float3(32.7,4.1,14.2))+sin(lp.y*17.))*sin(dot(lp,float3(17.11,9.21,29.3)));
      float schnitt=dot(lp,float3(121.71,80.8,61.83));
      float linie=sin(schnitt+3.1*holz);
      float fein=saturate(1.31-1.6*max(length(ddx(lp)),length(ddy(lp)))*88.);
      float patina=.54*holz+fein*(.27*linie+.19*sin(1.8*schnitt+linie));
      float weiss=vogel*smoothstep(.35,.76,min(base.g,base.r))*smoothstep(.21,.56,base.b);
      base*=lerp(float3(.79,.83,.88),float3(.97,.96,.93),vogel);
      base*=lerp(1.,.414+.047*n.y,weiss);
      base*=1.+patina*(.194-.12*weiss);
      r=clamp(r+.104*patina,.182,.91);
      float gefieder=weiss*fein*(1.-metal);
      float feder=sin(dot(lp,float3(345.,-124.,271.))+4.5*sin(37.*lp.x+52.*lp.y)+2.4*sin(84.*lp.z+66.*lp.x));
      base*=1.+gefieder*.026*feder;
      n=normalize(n+gefieder*.021*float3(linie,feder,-linie));
      float rand=min(1.,.32+.55*abschattung);
      base*=1.-abschattung*(.255+.17*metal);
      float schmuck=metal*fein*(1.-vogel);
      float oxyd=smoothstep(.43,.79,rand+.37*patina);
      base=lerp(base,base*.447+float3(.029,.073,.065),schmuck*oxyd*.48);
      r=lerp(r,.71,schmuck*oxyd*.618);
      n=normalize(n+schmuck*.079*float3(linie,holz,patina));
   }
   Abnutzung(P,N,n,base,r,metal);
   float floorMask=1.-step(.25,abs(_Param.z-4.));
   float relief=saturate(.6+dot(bump.xy,float2(.91,.67)));
   float wet=floorMask*lerp(lerp(.96,.27,_Port),.138,_Bruch)*saturate(.12+1.23*aMap.r-.54*aMap.g);
   float coverage=floorMask*smoothstep(.33,.9,N.y);
   if(_KarteDach.z>0&&coverage>.01&&_Schauer.x>0){
      float2 cible=(P.xz-_KarteDach.xy)*_KarteDach.zw+.5*_Regendach_TexelSize.xy;
      float oben=tex2Dlod(_Regendach,float4(cible,0.,0.)).r*65.535-32.768;
      coverage*=1.-smoothstep(.047,.418,oben-P.y);
   }
   // Gelände und Fels im Bruch lesen Schnee, Nässe, Pfützen und Spuren aus dem Bodenwetter;
   // die pauschale Nässe der Innenräume käme dort doppelt.
   bool boden=_Bruch>.5&&_Tal>.5&&_Tal<2.5&&_BruchBodenKarte.w>.5;
   float depot=boden?0.:coverage*_Schauer.x;
   float versatz=.5+.3*sin(P.x*5.7+sin(P.z*4.4))+.19*sin(P.z*9.5+cos(P.x*14.77))+.12*(relief-.5);
   float puddle=depot*smoothstep(.13,.619,versatz*depot);
   wet=lerp(wet,1.,depot);
   base*=lerp(float3(1.,1.,1.),float3(.61,.748,.836),wet);
   base*=lerp(1.,.716,_Port*floorMask);
   r=lerp(r,clamp(.24+.20*aMap.g+.23*(1.-aMap.r),.24,.58),wet);
   r=lerp(max(r,_Port*floorMask*.51),.112+.032*relief,puddle);
   base*=1.-depot*(.153+.319*puddle);
   float bodenAo=1.;
   if(boden){
      float nassB,lacheB;
      BruchBoden(P,N,base,n,r,bodenAo,nassB,lacheB);
      wet=max(wet,saturate(.42*nassB+.58*lacheB));puddle=lacheB;
   }else if(_Dachschnee>.5&&_Bruch>.5){
      // Gespanntes Tuch hängt durch und steht steiler als ein Dach, hält Schnee aber trotzdem. Die Unterseite bleibt frei.
      float3 oben=N;
      if(abs(_Param.z-1.)<.25){
         oben=N*(N.y<0.?-1.:1.);
         oben=dot(_WorldSpaceCameraPos-P,oben)>0.?normalize(oben+float3(0.,.95*smoothstep(.15,.45,oben.y),0.)):float3(0.,-1.,0.);
      }
      float weiss=DachSchnee(P,oben,base,n,r,metal);
      wet*=1.-weiss;puddle*=1.-weiss;aMap.r=lerp(aMap.r,.96,weiss);
   }
   // Kohlen im Glockenbruch: dunkle Kruste mit glühenden Rissen, langsam atmend.
   float brocken=1.;
   if(_Bruch>.5&&_Fire.r>_Fire.g*5.&&_Fire.r>1.){
     float3 k=P*17.;float korn=GlutKorn(k)*.62+GlutKorn(k*2.7+5.)*.38;
     float riss=smoothstep(.40,.68,korn+.05*sin(_Clock*1.7+P.x*9.+P.z*7.));
     brocken=lerp(.10,1.25,riss);base*=lerp(.12,.6,riss);
   }
   float3 lightDir=normalize(_WorldSpaceLightPos0.xyz);
   float shadow=SHADOW_ATTENUATION(i);
   if(_Halle>.5&&_Halle<1.5){
     float3 local=mul(unity_WorldToObject,float4(P,1)).xyz;
     float s=length(float3(abs(local.x)-.19,(local.y-1.865)*.497,local.z-.407));
     float b=length(float3(local.x,local.y-.41,local.z-.528));
     float light=.051/(.021+s*s)+.018/(.036+b*b);
     float3 salon=base*(float3(.091,.077,.081)+float3(1.,.488,.176)*light);
     salon+=_Fire.rgb*d.rgb*i.c*.411;
     salon+=brdf(V,n,normalize(float3(-.31,.84,-.51)),base,metal,r)*.414;
     return float4(salon*lerp(.318,1.,smoothstep(-.16,.52,P.y)),1);
   }
   float3 origin=P+N*.022;
   #ifdef ASCH_DXR
    shadow=min(shadow,.013+.987*frei(origin,lightDir,52.));
   #endif
   float3 dyn=0.;
   if(_Marine>.5){
    float2 w=P.xz;
    float t=_Clock;
    float u=.10*sin(w.x*4.+w.y*2.5+t*1.8)+.064*cos(w.y*6.-t*1.87)+.027*sin(w.x*15.3+w.y*16.+t*3.);
    float v=.112*cos(w.y*5.31+sin(2.4*w.x)+t)+.076*sin(w.x*6.6-2.*t)+.036*cos(w.y*18.-t*2.);
    n=normalize(float3(u,1,v));r=.18;
    float wave=.5+.5*cos(w.x*.6+sin(w.y*1.8+t*1.4)+w.y*.7+t*.74);
    float scattering=pow(1.-saturate(dot(n,V)),3.);
    base=lerp(base*.62,base*1.34,wave);
    dyn+=_TopLight*(.054+scattering*.87)+base*(.16+.1*sin(t+u*5.));
   }
   float f=saturate(.51+.49*n.y);
   float ao=lerp(.143,1,aMap.r*aMap.r)*bodenAo;
   float3 amb=lerp(_BottomLight,_TopLight,f);
   float facing=saturate(dot(n,V));
   float rim=pow(1.-facing,3.);
   float3 col=base*ao*amb*(1.-.33*metal);
   // Bei tiefer Sonne spiegelten blanke Leisten im Streiflicht wie Leuchtröhren; mittags bleibt der Glanz frei.
   float3 roh=brdf(V,n,lightDir,base,metal,r);
   if(_Bruch>.5)roh=min(roh,lerp(lerp(.75,.20,saturate(metal*1.4)),12.,smoothstep(.18,.48,lightDir.y)));
   float3 direct=roh*_LightColor0.rgb;
   col+=direct*lerp(.065,1.,shadow)*lerp(.64,1.,ao);
   // Metall spiegelt Himmel, hellen Horizont und dunklen Boden, je glatter desto schärfer.
   float3 blick=reflect(-V,n);
   float weich=.10+.55*r;
   float3 umwelt=lerp(_TopLight*.80+_FogWater*1.5,_TopLight*1.05,smoothstep(0.,.30+weich,blick.y));
   umwelt=lerp(umwelt,_BottomLight*.75,smoothstep(weich*.25,-weich,blick.y));
   col+=lerp(.036*amb,base*umwelt*1.9,metal)*(lerp(.18,.55,metal)+1.18*rim)*(1.12-.69*r);
   [loop] for(int j=0;j<_Amount;j++){
    float3 l=_Point[j].xyz-P;
    float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);
    if(cut>0.){
     float3 L=l*rsqrt(max(d2,.00001));
     float vis=cut*cut/(.45+d2);
     #ifdef ASCH_DXR
     if(j>0 && j<10 && vis>.014 && dot(L,N)>.03)
       vis*=lerp(.12,1.,frei(origin,L,max(.034,sqrt(d2)-.123)));
     #endif
     col+=_Power[j].rgb*vis*brdf(V,n,L,base,metal,r)*lerp(.44,1.,ao);
     if(wet>.015){
       float3 ray=reflect(-V,normalize(lerp(N,n,.77)));
       float range=saturate(dot(L,ray));
       float streak=pow(range,32.+131.*wet)*.32+.061*pow(range,14.);
       col+=_Power[j].rgb*wet*streak*ao*cut/(1.+.56*d2);
     }
    }
   }
   float depth=.49+.19*sin(P.x*1.48-P.z*.7)+.155*cos(P.z*1.36+P.x*.36)+.12*sin(P.x*3.1+P.z*1.13);
   float pool=smoothstep(.33,.56,depth);
   float strength=(_Marine>.5?.77:floorMask>.5?wet*(.061+.33*pool):metal*.255);
   if(gast>.5)strength*=1.-smoothstep(.336,.751,r);
   if(_Halle>1.5)strength=.276;
   strength=lerp(strength,.477,puddle);
   float3 glossN=normalize(lerp(n,N,floorMask*.899));
   float2 bruch=float2(sin(187.1*P.z+6.53*_Schauer.w+72.*P.x),cos(131.*P.x+3.1*_Schauer.w+21.41*P.z));
   glossN=normalize(glossN+float3(bruch.x,0,bruch.y)*(.0029*_Schauer.y*puddle));
   float3 bounce=reflect(-V,glossN);
   #ifdef ASCH_DXR
    if(strength>.023){
     float4 rt=spiegelBild(origin,bounce,lightDir);
     if(_Halle>1.5)rt.rgb=min(rt.rgb,.35)*.48;
     col=lerp(col,rt.rgb,strength*(.69+.302*rim));
     col*=1.-.33*exp(-rt.w*1.8);
    }
   #endif
   // Wet glint follows the same sun as shadow and direct light.
   float moon=dot(lightDir,reflect(-V,normalize(lerp(n,N,.33))));
   col+=(_Halle>1.5?0.:1.)*wet*ao*float3(.077,.101,.117)*pow(saturate(moon),18.)*shadow;
   float3 glut=_Fire.rgb*d.rgb*i.c*lerp(.458,.657,_Port)*brocken;
   col+=dyn+glut+_Flare.rgb;
   if(gast>.5){
      float w=lerp(1.,.47,vogel);
      col+=base*(.095+max(n.y,0.)*.061)*w+(.09+rim)*rim*float3(.17,.117,.082)*w;
      col*=lerp(.798,.986,saturate(.64+.62*n.y));
      if(_Maps.w>.9)col+=i.leuchten*base*(.64+.132*sin(_Clock*3.1+P.y*4.54));
   }
   if(_Halle>1.5){
     float d=length(P.xz);
     float vein=sin(P.x*5.7+P.z*1.1+sin(P.z*4.3-P.x*2.)*1.67);
     float surface=.627+.243*vein+.067*sin(P.x*39.+P.z*27.+vein);
     float inlay=1.-smoothstep(.002,.007,abs(d-1.328));
     col+=float3(.029,.022,.021)*surface+float3(.105,.066,.029)*inlay;
     col*=lerp(.58,1.,smoothstep(.04,.39,d));
     if(_Kohlen.w>.001){
        float dist=length(P.xz-_Kohlen.xy)/_Kohlen.z;
        col*=lerp(.11,1.,smoothstep(.119,.187,dist));
     }
     float2 tex=.5+P.xz/2.88;
     if(_Auflage>.5&&all(tex>.001)&&all(tex<.999)){
        float occl=.86*tex2Dlod(_Abdruck,float4(tex,0,1.52)).r;
        occl+=.72*tex2Dlod(_Abdruck,float4(tex,0,3.2)).g;
        occl+=.7*tex2Dlod(_Abdruck,float4(tex,0,4.84)).b;
        occl+=.65*tex2Dlod(_Abdruck,float4(tex,0,6.17)).a;
        float falloff=smoothstep(.002,.137,min(min(tex.x,1.-tex.x),min(tex.y,1.-tex.y)));
        col*=exp2(-1.28*occl*falloff);
     }
   }
   float distance=length(P-_WorldSpaceCameraPos);
   float haze=max(0.,distance-lerp(19.4,21.5,_Port));
   float fog=1.-exp2(-haze*haze*lerp(.00068,.00044,_Port));
   if(_Bruch>.5){
     // Backlight on the margins of the small leaves, thicker air near the tarn.
     if(_Tal>2.5)col+=base*_LightColor0.rgb*float3(.77,.80,.62)*(.045+.385*pow(saturate(dot(lightDir,-V)),3.)*shadow);
     float air=BruchLuft(distance,P.y,_Gewitter);
     float3 mist=BruchSchleier(_FogWater,lightDir,V,distance,_Gewitter);
     if(P.y>35)air*=1.-.281*smoothstep(35.,75.,P.y);
     col=lerp(col,mist,air);
   }else{
     // Der Dunst nimmt die Farbe des Himmels dahinter an; erleuchtete Fenster dringen weiter durch.
     fog*=lerp(1.,.93,_Port);
     col=lerp(col,AbendTon(-V,_FogWater,_Port),fog)+glut*fog*(glut.r>glut.b?float3(1.9,.92,.30):.45);
   }
   return float4(max(0.,col),1.);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
