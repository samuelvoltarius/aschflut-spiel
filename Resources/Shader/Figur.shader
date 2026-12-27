Shader "Aschflut/Figur"{
 Properties{
  _Teint("Teint",2D)="white"{} _Spitze("Spitze",2D)="white"{}
  _FilmWasser("Nässe",2D)="black"{} _Quelle("Innen",2D)="black"{}
  _Art("Stoff",Int)=0 _Id("Figur",Int)=1
  _ZWrite("Tiefe",Float)=1 _Src("Von",Int)=1 _Dst("Zu",Int)=0
  _Farbe("Farbe",Vector)=(.017,.009,.023,1) _Schmuck("Stein",Vector)=(.04,.17,.56,1)
  _Haar("Groom",Vector)=(.024,.016,.009,1) _Rahmen("Atelier",Float)=0 _Schimmer("Gold",Float)=0
  _Schnitt("Schnitt",Vector)=(1,1,1,0) _Klima("Klima",Vector)=(0,0,0,0)
  _Blick("Augen",Vector)=(0,0,0,0) _Feuer("Brand",Vector)=(0,0,0,0) _Licht("Licht",Vector)=(0,0,0,0)
  _Nahtobjekt("Nahtobjekt",Float)=0
  _EigenerHalt("Eigener Halt",Float)=0
  _Rolle("Besetzung",Float)=0
  _Gewandfarbe("Ensemble",Float)=0
  _Tuelligkeit("Netz",Float)=.56
  _Sichtschutz("Sichtschutz",Float)=1
  _Puls("Zeit",Float)=0 _Probe("Probe",Float)=0
  _FalkGlanz("Hautglanz",2D)="white"{} _ReiseKopf("Reisekopf",Float)=0
 }
 SubShader{
  Tags{"Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True"}
  Cull Off
  CGINCLUDE
  #include "UnityCG.cginc"
  #include "Lighting.cginc"
  float4 _Point[24],_Power[24];int _Amount;
   float _Katalog,_Nahtprobe,_Bandglut;
   float3 _BottomLight,_TopLight,_FogWater,_Augenhoehe;
   float _Tuelligkeit,_Port,_Clock,_Diagnose,_Studie;
   #include "Strahlen.cginc"
   sampler2D _Teint,_Spitze,_FilmWasser,_Quelle,_Salon;
   samplerCUBE _Historisch;
   float4 _Fotometrie;
   float _Innenband,_Gewandfarbe,_Rolle,_EigenerHalt,_FindeNaht,_Nahtobjekt;
   float4 _Schmuck,_Farbe,_Haar,_Blick,_Klima,_Schnitt,_Feuer,_Licht;
   float _Rahmen,_Schimmer,_Puls,_Probe;
   int _Art,_Id;
   #include "Teint.cginc"
   #include "Zahnlicht.cginc"
   #include "Fasern.cginc"
   sampler2D _FalkGlanz;
   #include "Falk.cginc"
   #include "Nachtaster.cginc"
   #include "Schaden.cginc"
   #include "Schnitte.cginc"
   #include "Brokat.cginc"
   #include "Abdeckung.cginc"
   #include "Tragefalten.cginc"
   #include "Formfeld.cginc"
   float4 _Kontakt[12],_KontaktN[2];
   float _Greift;
   float4 _ZugL,_ZugR,_Bandwetter,_Querachse;
   float Daelle(inout float3 P,inout float3 N){
    float3 weg=0,stoss=0;
    float druck=0;
    [unroll] for(int j=0;j<12;j++){
     float4 k=_Kontakt[j];
     float3 n=_KontaktN[j/6].xyz;
     float3 d=P-k.xyz;
     float3 tangent=d-n*dot(n,d);
     float inv=j%6==0?45.:78.;
     float s=dot(d,d)*inv*inv;
     float a=exp(-s)*k.w;
     weg+=a*(-n+.54*tangent*inv);
     stoss-=2*a*tangent*inv*inv;
     druck+=a;
    }
    N=normalize(N+stoss);P+=weg;
    return saturate(druck*280.);
   }
   sampler2D _Fallnetz,_Fallkontakt;
   float4x4 _Sitzraum,_SitzWelt;
   float4 _Rutsch;
   float3 StoffSitz(float3 world,float3 bind){
     float w=smoothstep(1.165,1.232,bind.y)*(1.-smoothstep(1.422,1.503,bind.y));
     if(w<.001||max(_Rutsch.x,_Rutsch.y)<.00001)return world;
     float2 uv=saturate((bind.xy-float2(-.19,1.20))/float2(.38,.26));
     uv=(uv*float2(40.,22.)+.5)/float2(41.,23.);
     float3 delta=tex2Dlod(_Fallnetz,float4(uv,0,0)).xyz;
     float3 b=mul(_Sitzraum,float4(world,1)).xyz;
     float f=smoothstep(.0,.106,bind.z);
     float3 v=b+w*delta*float3(f,1.,f);
     float2 pos=(v.xy*448.+float2(120.5,162.5))/float2(241.,289.);
     float3 t=tex2Dlod(_Fallkontakt,float4(pos,0,0)).xxx;
     float d=v.z-t.x;
     float innen=step(.0,min(pos.x,pos.y))*step(max(pos.x,pos.y),1.);
     // Only pull towards a known surface. Empty cells around a moving arm
     // are not candidate contact points.
     float halt=f*innen*smoothstep(-.037,.001,t.x)*(1.-smoothstep(.161,.227,v.z-t.x));
     float ein=smoothstep(.016,.123,-delta.y)*.86;
     float k=(_Art==14?.0069:.0046);
     v.z+=halt*(max(0.,k-d)-ein*max(0.,d-k));
     return mul(_SitzWelt,float4(v,1)).xyz;
   }
   struct Input {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float3 bind:TEXCOORD1;float2 ao:TEXCOORD2;float2 oral:TEXCOORD3;float3 origin:TEXCOORD4;float3 startN:TEXCOORD5;};
   // Gemeinsame Weltposition für Forward- und Tiefen-/Schattenpass. Kein DXR
   // nötig; alle Quellen sind auch ohne ASCH_DXR deklariert.
   void FigurVerschiebung(inout float3 P,inout float3 N,in Input v,out float druck,out float oralWert){
    druck=0;oralWert=v.oral.x;
    if(_Art==35)return;
    float3 bind=_Art<3||_Art==34||_Art==21?v.origin:v.bind;
    if(_Greift>.5&&abs(bind.x)<.282&&bind.y>.60&&bind.y<1.285&&(_Art<3||_Art>=9))
      druck=Daelle(P,N);
    // Cloth, backing and the underlying silhouette share one displacement.
    // The upper free edge can roll outward, the collar stays pinned.
    if(_EigenerHalt<.5&&_Art!=22&&bind.y>1.210&&bind.y<1.547&&bind.z>.023&&abs(bind.x)<.209){
       float4 zug=bind.x>0.?_ZugL:_ZugR;
       float mx=abs(bind.x);
       float soft=smoothstep(.011,.043,mx)*(1.-smoothstep(.143,.207,mx));
       float force=soft*smoothstep(.026,.085,bind.z);
       float belly=smoothstep(1.217,1.296,bind.y)*(1.-smoothstep(1.381,1.519,bind.y));
       float fold=smoothstep(1.29,1.43,bind.y)*(1.-smoothstep(1.466,1.516,bind.y));
       float support=force*belly*.587;
       if(_Art==21||_Art==34||_Art<3)support*=smoothstep(1.249,1.298,v.bind.y);
       float linkage=(_Art==21)?smoothstep(1.365,1.452,v.bind.y):1.;
       float difference=_Art<3||_Art==34?0.:fold*soft*linkage;
       float pressure=saturate(length(zug.xyz)*38.);
       float ripple=sin(187.*mx+bind.y*41.+.81*cos(bind.z*87.+bind.y*81.));
       float3 shift=zug.xyz*(support+difference*(1.-support));
       float3 normal=N;
       // The hook can press into the cloth, but may not invert a fold.
       float outwards=(_Art==14||_Art==21)?max(0.,-dot(normal,shift-zug.xyz*support)):0.;
       float corr=pressure*linkage*smoothstep(1.276,1.381,bind.y)*(1.-smoothstep(1.441,1.505,bind.y))*soft;
       shift+=normal*(outwards+(_Art==14||_Art==21?corr*.00264:0.)+difference*pressure*(.0011+.0016*ripple*(.84+.56*abs(zug.w))));
       if(abs(zug.w)>.5&&_Art==14&&bind.y>1.396&&bind.z>.096){
          float f=smoothstep(1.397,1.437,bind.y);
          float theta=abs(bind.x)-.073;
          float width=exp(-theta*theta*1178.);
          shift+=_Querachse.xyz*sign(bind.x)*theta*.604*f+normal*(.0036*f*sin(theta*413.+.37)+.0074*f*width);
       }
       P+=shift;
    }
    // Unter Rüstung liegt der Innenteil eng an (Abstand zur Haut steckt in ao.x).
    // Zum Saum hin läuft er immer flach aus, sonst sähe man schräg unter die Kante.
    if(_Art==34)P-=N*max(0.,v.ao.x-.0011)*max(_Eng,1.-smoothstep(.002,.022,InnenForm(v.bind)));
    if(_Art==21||_Art==14)P=StoffSitz(P,v.bind);
    if(_Art==21){
       float2 ort=float2(atan2(v.bind.x,v.bind.z)*.159154943,v.bind.y/1.86);
       float innenNass=tex2Dlod(_FilmWasser,float4(ort,0,0)).y;
       P+=saumBewegung(v.bind,N,innenNass,druck);
    }
   }
  ENDCG
  Pass{
   Tags{"LightMode"="ForwardBase"} ZWrite [_ZWrite] Blend [_Src] [_Dst]
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_local __ ASCH_DXR
   #pragma require inlineraytracing : ASCH_DXR
   #include "AutoLight.cginc"
   struct Pixel {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float2 uv:TEXCOORD2;float3 rest:TEXCOORD3;float2 ao:TEXCOORD4; float oral:TEXCOORD6;float3 origin:TEXCOORD7;float3 startN:TEXCOORD8;float druck:TEXCOORD9; float3 rtBasis:TEXCOORD10; SHADOW_COORDS(5)};
   Pixel vs(Input v){
    Pixel o;o.uv=v.uv;o.rest=v.bind;o.ao=v.ao;
    if(_Art>=50){o.rest=float3(v.bind.xy,v.ao.x);o.ao=1.;}
    o.oral=v.oral.x;o.origin=v.origin;o.startN=v.startN;
    float3 P=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 N=UnityObjectToWorldNormal(v.normal);
    o.rtBasis=P;
    float druck,oralWert;
    FigurVerschiebung(P,N,v,druck,oralWert);
    Formfeld(P,N,0,true,_Art==3||_Art==4||_Art==51||_Art==52,FORM_TEILE);
    o.P=P;o.N=N;o.oral=oralWert;o.druck=druck;
    o.pos=mul(UNITY_MATRIX_VP,float4(o.P,1));
    TRANSFER_SHADOW(o);return o;
   }
   float3 env(float3 d,float r){
    float2 u=float2(.5+atan2(d.x,d.z)*.15915494,.5+asin(clamp(d.y,-1.,1.))*.31830989);
    float3 col=tex2Dlod(_Salon,float4(u,0,2.9+r*6.28)).rgb;
    col=col/(.76+col);
    return min(col*.813,1.53);
   }
   float3 soleil(float3 n,float3 V,float3 L,float3 base,float r,float metallic,float skin){
     float3 H=normalize(V+L);
     float nl=dot(n,L),nh=saturate(dot(n,H)),vh=saturate(dot(V,H)),nv=max(.066,dot(V,n));
     float a=max(.003,r*r),a2=a*a;
     float b=nh*nh*(a2-1.)+1.;
     float d=a2/(3.141593*b*b+.000001);
     float k=a*.5;
     float vis=.25/((nv*(1.-k)+k)*(saturate(nl)*(1.-k)+k)+.0001);
     float3 f0=lerp(lerp(.036,.0207,skin),base,metallic);
     float3 f=f0+(1.-f0)*pow(1.-vh,5.);
     float3 diff=lerp(saturate(nl).xxx,saturate((nl+float3(.234,.177,.153))/float3(1.234,1.177,1.153)),skin);
     return base*.312*(1.-metallic*.926)*diff+min(5.,d*vis*f)*saturate(nl);
   }
   float theor(float nv,float nl,float nh,float r){
     float a=max(.003,r*r),a2=a*a;
     float b=nh*nh*(a2-1.)+1.;
     float d=a2/(3.141593*b*b+.0000001);
     float view=nl*sqrt(a2+(1.-a2)*nv*nv);
     float light=nv*sqrt(a2+(1.-a2)*nl*nl);
     return d*(.5/max(.00001,view+light));
   }
   float3 studioDiffuse(float3 n){
    // Key and rim follow the previous atelier. The very broad lobe
    // receives the hall's ambient bounce instead of a local lamp.
    float3 hemi=lerp(float3(.407,.216,.175),float3(.776,.723,.731),saturate(n.y*.5+.5))*.062385;
    float3 diffuse=lerp(float3(.066,.051,.041),float3(.144,.143,.152),saturate(.6+.65*n.y));
    return hemi+diffuse;
   }
   float3 atelierBRDF(float3 n,float3 V,float3 L,float3 base,float r,float metallic,float skin,inout float3 highlights,float3 color) {
     float3 H=normalize(V+L);
     float cosine=dot(n,L),nh=saturate(dot(n,H)),vh=saturate(dot(V,H)),nv=max(.002,dot(n,V)),nl=saturate(cosine);
     float lobe;
     float3 wrap=float3(.183,.078,.042);
     float3 terminator=max(0.,cosine+wrap)/((1.+wrap)*(1.+wrap));
     float3 flux=lerp(nl,terminator,skin*.739);
     if(skin>.5){
       float top=theor(nv,nl,nh,clamp(r*.741,.218,.574));
       float inner=theor(nv,nl,nh,clamp(r*1.193+.036,.343,.882));
       lobe=lerp(inner,top,.198+.126*(1.-smoothstep(.278,.613,r)));
     } else lobe=theor(nv,nl,nh,r);
     float3 f0=lerp(lerp(.04,.01924,skin),base,metallic);
     float3 schlick=f0+(lerp(1.,.481,skin)-f0)*pow(1.-vh,5.);
     float3 spec=min(15.,lobe*schlick)*nl;
     highlights+=color*spec;
     return color*(base*.318309886*(1.-metallic)*flux*(1.-schlick)+spec);
   }
   float3 hall(float3 d,float r){
     float3 axis=float3(-.57876*d.x-.81550*d.z,d.y,-.81550*d.x+.57876*d.z);
     float index=r*(1.7-.7*r)*6.;
     float3 radiance=texCUBElod(_Historisch,float4(axis,index)).rgb;
     return clamp(radiance*.207,.0001,2.4);
   }
   float4 ps(Pixel i):SV_Target {
    float3 N=normalize(i.N),V=normalize(_WorldSpaceCameraPos-i.P);
    float innenRand=1.;
    // Die frühere Wäschefläche endet am Innenteil: nie zwei Lagen an derselben Stelle.
    if((_Art==21||_Art==23)&&InnenForm(i.rest)>0.)discard;
    if(_Art<50&&_Unterlage>.5&&InnenForm(i.rest)>.003)discard;
    if(_Art==34){
     innenRand=InnenForm(i.rest);clip(innenRand);
     if(_FindeNaht>.5)discard;
    }
    if(_Art==35){
     // Entfalten vom angehefteten Rand zum Saum; Webkante statt Durchsicht.
     float kette=_Deck.y*1.12-i.uv.y-.05*sin(i.uv.x*23.+3.*sin(i.uv.x*9.));
     if(_Deck.y<.999)clip(kette);
     if(_FindeNaht>.5)discard;
     innenRand=_Deck.y<.999?kette:1.;
    }
    if(_Anzug.z>.5&&_Art>=9&&_Art<50)Anzugrand(i.rest,innenRand);
    // Messung der Deckung: Haut an den Schutzstellen magenta, alles andere schwarz.
    if(_Deckprobe>.5){
     if(_Art>2||i.oral>.05)return float4(0,0,0,1);
     float alt=unterseite(i.rest);
     alt=i.rest.y>1.13?1.-smoothstep(.979,1.003,alt):1.-smoothstep(.981,1.091,alt);
     if(!Schutzbereich(i.rest))alt=0.;
     if(max(alt,SchutzDeckung(i.rest,i.oral))>.02)return float4(InnenForm(i.rest)>.001?1.:.8,(i.rest.y-.8)/.7,i.rest.z*2.5+.5,i.rest.x*2.5+.5);
     return float4(0,InnenForm(i.rest)>.004&&(i.rest.y<1.13||i.rest.z>.03)?1:0,0,1);
    }
    // Do not flip the lighting on an entire pixel at a smooth silhouette.
    // The geometric front side may end before the interpolated normal.
    if(_Art<=2)N=normalize(N+V*max(.016-dot(N,V),0.));
    else N*=dot(N,V)<-.01?-1:1;
    float3 p=i.rest;
    float hairBase=1.727+smoothstep(.046,.124,p.z)*.056-.056*(1.-smoothstep(-.044,.012,p.z));
    if(_Diagnose>6.5){
      float3 mark=_Art<=2?float3(.62,.27,.15):_Art==14?float3(.01,.3,.67):
        _Art==19?float3(.37,.03,.13):_Art==9?float3(1.,.82,.12):_Art==10?float3(.38,.93,.1):
        _Art==11?float3(.85,.04,.5):_Art==12?float3(.15,.43,.14):.15;
      return float4(mark,1);
    }
    if(_Anatomie>.5&&_Art<=2&&p.y<hairBase-.006){
      float id=0;
      float3 body=fieldAt(i.origin*1000.,normalize(i.startN),id);
      if(_LeseFaser>.5)return float4(id,43.,181.,255.)/255.;
      float3 L=normalize(float3(.45,.617,-.74));
      float relief=.35+.657*saturate(dot(L,N));
      if(_Art==1||Schutzbereich(p)||SchutzDeckung(p,i.oral)>0.){
        float a=abs(p.x);
        float mask=unterseite(p);
        // Same union as the shaded path: the cloth cover also hides anatomy here.
        body=lerp(float3(.062,.051,.082),body,smoothstep(.86,1.01,mask)*(1.-SchutzDeckung(p,i.oral)));
      }
      float rim=1.-saturate(dot(N,V));
      return float4(body*(relief+.31*pow(rim,2.1)),1.);
    }
    float2 field=float2(atan2(p.x,p.z)*.159154943,p.y/1.86);
    float4 w=tex2D(_FilmWasser,field),sw=tex2D(_Quelle,field);
    float wet=_Art<=8?w.x:(_Art==14||_Art==16||_Art==15||_Art==18||_Art==17)?w.z:max(w.z,.91*w.x);
    float source=saturate(sw.x/(w.x+.001));
    float2 grain=p.xy+float2(.719,-.581)*p.z;float micro=Faser(grain*1442.)-.5;
    float3 c=0,emit=0;
    float r=.527,metal=0.,skin=0.,alpha=1.,satin=0.,futterTon=0.;
    stickGate=_Brandstatus.x<.5?1.:0.;
    float3 gold=lerp(float3(.651,.376,.141),float3(.863,.624,.342),_Schimmer);
    if(_Art<=2){
     skin=1.;c=Haut(p,i.uv,i.ao,i.P,wet,i.oral,r,N,emit);
     if(_Rolle>1.5){
        float tide=mottling(p*115.+11.15);
        float3 deep=c*float3(.209,.728,1.31);
        float plume=smoothstep(.031,.077,abs(p.x))*(1.-smoothstep(1.692,1.73,p.y));
        c=lerp(deep,float3(.066,.243,.318)*(.65+.49*tide),.38+.34*plume);
        emit=c*float3(.016,.039,.065);r*=.83;
     }else if(_Rolle>.5){
        float2 side=float2(abs(p.x),p.y);
        float shade=Fleck(side,float2(.031,1.721),float2(.028,.017));
        c*=float3(.94,.878,.862)*(1.-shade*.26);
        r=saturate(r+.043);
     }
     Eigenton(p,c,r);
     float hinter=InnenForm(p);
     if(hinter>.001&&i.oral<.05){Innenseide(p,hinter,w.y,saturate(dot(N,V)),c,emit,r,metal,satin);skin=0.;wet=max(w.y,.6*w.z);}
    }else if(_Art==21){
     wet=w.y;spitze(p,i.P,N,c,alpha,r,metal,wet);satin=.36;
     if(_Lagen.z>.5&&_Lagen.z<1.5){futterTon=1.;satin=.067;}
    }else if(_Art==3){
     c=Auge(p,V,i.P,emit);Augenton(c,emit);r=.41;wet=0.;
     if(_Rolle>1.5){c*=float3(.56,1.43,2.24);emit+=.386*c*float3(.106,.719,1.58);}
     else if(_Rolle>.5)c*=float3(1.164,.95,.721);
    }else if(_Art==4){c=float3(.012,.006,.003);r=.55;}
    else if(_Art==5){c=float3(.026,.002,.003);wet=0.;}
    else if(_Art==6){c=float3(.267,.201,.172);r=.486;wet=0.;}
    else if(_Art==7){c=float3(.115,.021,.029);r=.383;wet=0.;}
    else if(_Art==8){c=float3(.233,.044,.052);r=.285;}
    else if(_Art==9||_Art==10){c=gold*(_Art==9?1.:.424);if(_Art==10&&_Gewandfarbe>.5)c=gold*.22+_Farbe.rgb*.84;metal=.912;r=_Art==9?.241:.343;}
    else if(_Art==20){
      c=float3(.497,.361,.194);metal=.61;r=.118;
      N=normalize(cross(ddy(i.P),ddx(i.P)));if(dot(N,V)<0.)N=-N;
    }
    else if(_Art==11){c=_Schmuck.rgb;metal=.616;r=.175;emit=c*.063;}
    else if(_Art==36){float4 t=tex2D(_Teint,i.uv);metal=_Gewandfarbe>.5?.912:0.;c=_Farbe.rgb*t.rgb*(metal>.5?1.25:1.5);r=lerp(.62,.20,t.a);} // Schmuck der eigenen Figur (Atelier/Zierde.cs)
    else if(_Art==12){c=float3(.043,.027,.039);r=.318;metal=.794;}
    else if(_Art==13){
     float3 loc=mul((float3x3)_Kopf,i.P-_Augenhoehe)/.96625;
     float pad=(1.-smoothstep(.013,.016,abs(loc.x)))*(1.-smoothstep(.111,.115,loc.z));
     c=lerp(float3(.14,.213,.246),float3(.593,.377,.238),pad);
     r=.18;alpha=.016+.061*pow(1.-saturate(dot(V,N)),3.)+pad*.164;
     emit+=float3(.024,.024,.021)*pad;
    }
    else if(_Art==17||_Art==18){
     c=float3(.012,.009,.013);
     float3 lace=tex2D(_Spitze,i.uv*float2(6.,1.)).rgb;
     float rimBand=1.-smoothstep(.012,.065,min(i.uv.y,1.-i.uv.y));
     float toe=(1.-smoothstep(.0,.032,p.y))*smoothstep(.099,.136,p.z);
     float viewPath=pow(1.-saturate(dot(V,N)),1.64);
     float yarn=.025*micro+.054*viewPath;
     alpha=_Art==17?.267+yarn+toe*(.195+.104*viewPath):saturate(.074+.83*lace.r+.287*rimBand);
     r=.574+toe*.063;
     if(_Art==17){
       float edge=exp(-abs(p.z-.175+abs(abs(p.x)-.178)*.54)*860.)*toe;
       c=lerp(c,float3(.026,.015,.022),toe);
       alpha+=edge*.096;
     }
     alpha=saturate(alpha*_Schnitt.z+.12*wet);
    }else if(_Art==23){
      float tube=smoothstep(.35,.47,abs(i.uv.x-.5));
      float silk=.79+.123*cos(i.uv.x*9.38)+.079*sin(117.*i.uv.y+3.*i.uv.x);
      c=_Farbe.rgb*lerp(silk, .61,tube);
      wet=w.y;r=.502+.052*tube-.13*wet;satin=.51;
    }else if(_Art==22){
      float roll=abs(cos(6.283185*i.uv.y));
      float ink=smoothstep(.79,.929,roll);
      ink=max(ink,.52*smoothstep(.953,.98,cos(163.36*i.uv.x))*(1.-smoothstep(.241,.46,roll)));
      c=lerp(_Farbe.rgb*.84,_Innenband>.5?_Farbe.rgb*1.63:float3(.713,.422,.137),ink);
      c*=1.-.44*_Bandwetter.x;
      c=lerp(c,float3(.491,.684,.87),saturate(_Bandwetter.y*.741));
      float kante=1.-smoothstep(.95,1.,i.uv.x);
      float asche=smoothstep(.0,.041,_Bandwetter.z);
      c=lerp(c,float3(.008,.003,.001),asche*(1.-smoothstep(.0,.187,1.-i.uv.x)));
      emit+=float3(3.86,.814,.083)*_Bandglut*asche*(1.-kante);
      wet=max(wet,_Bandwetter.x);
      r=.458-.245*ink+.16*_Bandwetter.y;metal=.79*ink*(1.-_Innenband);satin=1.-.61*_Innenband;r+=.158*_Innenband;
      if(_Innenband>.5){r=.736-.151*wet;metal=0.;satin=.062;futterTon=.84;}
    }else if(_Art==34){
     wet=max(w.y,.6*w.z);Innenseide(p,innenRand,w.y,saturate(dot(N,V)),c,emit,r,metal,satin);
    }else if(_Art==35){
     satin=.85;r=.40;metal=.09;c=_Farbe.rgb;
     float2 q=i.uv;
     // Das Mieder ist matte, dichte Seide mit lederartigem Griff, kein Lack. Rock und Schurz sind dieselbe Seide mit etwas mehr Schimmer.
     if(_SeideNeu>.5){if(_Deck.z<1.5){satin=.34;r=.64;metal=.02;c*=Seidenhell(c,.78);}else{satin=.46;r=.58;metal=.03;c*=Seidenhell(c,.64);}}float t=smoothstep(0.,.3,_Deck.x*1.3-.3*q.y);
     float rand=min(min(q.x,1.-q.x)*(_Deck.z<1.5?.18:.30),(1.-q.y)*(_Deck.z<1.5?.25:.42));
     float borte=1.-smoothstep(.0011,.0019,abs(rand-.0055));
     float zug=borte+(innenRand<1.?1.-smoothstep(0.,.05,innenRand):0.);
     Seidenton(p.xy+float2(.4*p.z,0.),t,zug,saturate(abs(dot(N,V))),c,emit,r,satin);
     c=lerp(c,float3(.51,.255,.075),borte*(1.-t)*.85);metal=lerp(metal,.5,borte*(1.-t));
     if(_SeideNeu>.5&&_Deck.z<1.5){float mpx=max(length(ddx(q)),length(ddy(q)));c*=1.+(Miederruecken(q,mpx,c)-Miedertiefe(q,mpx))*(1.-t);}
     if(_Deck.z<1.5&&t<.01&&borte<.01)Startseide(q,c,r,metal);
    }else if(_Art>=50){Falke(p,i.uv,i.P,V,N,c,r,metal,skin,emit);
    }else if(_Art==32){brokat(i.uv,i.ao,p,V,N,c,emit,r,metal,satin);
    }else if(_Art==19){c=lerp(float3(.011,.009,.014),_Farbe.rgb,_Gewandfarbe);r=.351;metal=.311;
     // Kurze Hose und Gurte an der Hüfte: matt wie das Mieder. Kragen, Handschuhe und Stiefel bleiben Leder.
     float huefte=_SeideNeu*smoothstep(.60,.66,p.y)*(1.-smoothstep(1.12,1.18,p.y))*(1.-smoothstep(.27,.31,abs(p.x)));
     r=lerp(r,.68,huefte);metal=lerp(metal,.02,huefte);if(huefte>0.)satin=.34*huefte;c*=lerp(1.,Seidenhell(c,.70),huefte);
     if(huefte>.01)c*=1.+huefte*(.045*sin(p.x*2100.+p.z*840.)*sin(p.y*2100.)*(1.-smoothstep(.0004,.0011,length(fwidth(p))))+.04*sin(p.y*61.+2.3*sin(p.x*37.)));
     Startstickerei(p,c,r,metal);}
    else{
     c=_Farbe.rgb;
     if(_Art==16)alpha=clamp(.431*_Schnitt.z+wet*.19,.14,.95);
     if(_Art==15||_Art==16){
       float2 q=i.uv;
       float edge=min(min(q.x,1.-q.x),1.-q.y);
       float hem=1.-smoothstep(.007,.012,edge);
       float braid=1.-smoothstep(.0012,.0038,abs(edge-.019));
       float stripe=sin(q.y*32.+.25*sin(q.y*63.)+q.x*9.);
       float sprig=(1.-smoothstep(.002,.005,abs(edge-.063-.027*stripe)))*smoothstep(.65,.97,sin(q.y*14.+2.78*q.x));
       float trim=saturate(.89*hem+.61*braid+.79*sprig);
       c=lerp(c,float3(.51,.255,.075),trim);alpha=lerp(alpha,.967,trim);
     }
     // Weiche, breite Lichter: satin unter .5 schaltet die harten Spiegelstreifen ab, der Schimmer kommt vom Rand.
     if(_SeideNeu>.5){satin=.46;metal=.03;r=.58;c*=Seidenhell(c,.64);}else{satin=1.;metal=.145;r=.406;}
     float2 weave=p.xy*float2(91.,178.)+p.z*123.;
     float fibre=sin(weave.x*37.+weave.y*6.6);
     c*=.948+.079*Faser(weave)+.074*micro+.048*fibre;
     if(_Art==14||_Art==15)Startstoff(p,c,r);
     if(_Art==14||_Art==15){
       float thin=1.-_Schnitt.z;
       c*=1.+thin*(.284+.065*sin(weave.y*6.));
       r-=.095*thin;
     }
    }
    if(_Art==21||_Art==23||_Brandstatus.x>.5)Ascherand(p,i.uv,c,emit,metal,alpha);
    if(_Nahtzahl>.5&&_Art>=9)Fadenbruch(p,c,r,metal,alpha);
    if(_FindeNaht>.5){
     // A zero object id occludes unreachable garments. Keep only the
     // visible fragments after the lace pattern and the burn front.
     if(_Nahtobjekt<.5||(_Nahtobjekt>72.5&&skin<.995))return float4(0.,0.,0.,1.);
     if(alpha<.009)discard;
     if(_Art==15||_Art==16||_Art==22)return float4(32.+_Nahtobjekt,i.uv,1.);
     // Centre the torso around zero in intermediate half precision.
     return float4(32.+_Nahtobjekt,p.x,p.y-1.25,p.z+.25);
    }
    if(_Studie>.5){
     float3 nL=normalize(float3(.417,.714,-.672));
     float l=.29+.75*max(dot(N,nL),0.);
     return float4(_Studie<1.5?float3(.453,.336,.226)*l:c,alpha);
    }
    if(_Diagnose>.5){
     float3 test=_Diagnose<1.5?c:_Diagnose<2.5?N*.5+.5:_Diagnose<3.5?float3(i.ao,0.):_Diagnose<4.5?tex2D(_Teint,i.uv).rgb:_Diagnose<5.5?float3(.434,.288,.24)*(.34+.68*saturate(dot(N,normalize(float3(.55,.65,-.42))))):float3(frac(i.uv*37.),.24);
     return float4(test,1.);
    }
    float3 n=N;
    float glint=0;
    float3 dPdx=ddx(i.P),dPdy=ddy(i.P);
    float footprint=max(length(ddx(p)),length(ddy(p)));
    float frost=saturate(w.w);
    float3 relief=0.;
    float3 geomDx=ddx(p),geomDy=ddy(p);
    if(wet>.006&&_Art!=3&&_Art!=5&&_Art!=6){
     float3 cell=Faser(float2(p.x+p.z*.663,p.y)*19.8)*.00057;
     float innen=skin>.5?source:(_Art==21||_Art==23||_Art<3?saturate(sw.y/(w.y+.0001)):saturate(sw.z/(w.z+.0001)));
     float glanz=skin>.5?1.:metal>.6?.97:satin>.25?.53:.29;
     float material=glanz*lerp(1.,.39,innen*(1.-skin));
     Tropfen(p+cell,wet,innen,_Klima.x,_Puls,frost,footprint,N,glint,relief);
     relief*=material;
     glint*=material;
     float liquid=wet*(1.-.89*frost);
     float rough=skin>.5?.285:.165;
     float lower=skin>.5?.258:.218;
     r=lerp(r,max(lower,r*lerp(.71,.52,glanz)),liquid*.891);
     r=lerp(r,rough*.63,glint);
     c*=lerp(1.,skin>.5?.931:metal>.62?.947:lerp(.492,.67,satin),wet);
    }
    // Falten aus Beugen, Neigen und Drehen des Rumpfs; Leder und Borte bilden weniger und breitere.
    if((_Art==14||_Art==19)&&_EigenerHalt<.5)relief+=Tragefalten(p,_Art==14?1.:.38)*(1.-.7*frost);
    // Surface gradient of the local meniscus. Resolves at any body angle
    // and stays attached to the rig during turns or camera motion.
    float3 crossX=cross(dPdy,n),crossY=cross(n,dPdx);
    float jac=dot(dPdx,crossX);
    float reliefX=dot(relief,geomDx),reliefY=dot(relief,geomDy);
    if(_SeideNeu>.5&&_Art==35&&_Deck.z<1.5){float2 qx=ddx(i.uv),qy=ddy(i.uv),s=Miederfalten(i.uv,max(length(qx),length(qy)));reliefX+=dot(s,qx);reliefY+=dot(s,qy);}
    float3 slope=sign(jac)*(crossX*reliefX+crossY*reliefY)/(1.e-10+abs(jac));
    n=normalize(n-slope*rsqrt(1.+2.193*dot(slope,slope)));
    if(skin>.5){
     n=normalize(n+float3(micro,Faser(grain*1347.+3.)-.5,0.)*.057*(1.-wet*.392));
     c*=lerp(1.,float3(1.04,.816,.749),sw.a);
    }
    // Ice belongs to surface water. Exclude optical and oral surfaces,
    // taper at warm exposed skin, retain grain and direction on clothing.
    float crystalline=0.;
    if(frost>.004&&(_Art<3||_Art>=8)&&_Art!=13){
     float exposure=.21+.79*smoothstep(-.48,.745,N.y);
     float crystals=mottling(p*156.)*.814+.29*micro+.24;
     float deposits=smoothstep(.367,.898,crystals+.076*exposure);
     float outer=frost*exposure*saturate(2.42*wet);
     float face=smoothstep(1.502,1.58,p.y);
     float edge=smoothstep(hairBase-.024,hairBase+.007,p.y);
     float warm=lerp(.044,.014,face)+.233*edge;
     float adhesion=lerp(metal>.51?.353:.59,warm,skin);
     crystalline=outer*deposits*adhesion;
     c=lerp(c,float3(.577,.726,.899),crystalline);
     r=lerp(r,.568,crystalline);
     c*=lerp(1.,float3(.994,.939,1.079),frost*skin);
    }
    float3 R=reflect(-V,n);
    float rim=pow(1.-saturate(dot(n,V)),3.);
    float3 main=normalize(_WorldSpaceLightPos0.xyz);
    float shadow=SHADOW_ATTENUATION(i);
    if(_Rahmen>.5&&(_Art==19||_Art>=9&&_Art<=12||_Art==20))shadow=1.;
    // Hardware rays hit the skinned mesh before vertex-only compression
    // and seam displacement. Start at its matching, interpolated point.
    float3 o=i.rtBasis+N*.0024;
    float3 reflectance=env(R,r);
    #ifdef ASCH_DXR
     if(skin>.5 && (_Rahmen>.5||distance(_WorldSpaceCameraPos,i.P)<11.)){
       float3 l=normalize(cross(main,float3(0.,1.,0.))),b=cross(l,main);
       float2 d=float2(.499,.867);float lit=0.;
       [unroll]for(int k=0;k<8;k++){
        lit+=frei(o,normalize(main+(l*d.x+b*d.y)*(.061+.029*k)),_Rahmen>.5?3.:46.);
        d=float2(-.738*d.x-.675*d.y,.675*d.x-.738*d.y);
       }
       float head=smoothstep(1.589,1.654,p.y);
       // Transmitted fill under the jaw. Keep contact shadows but avoid
       // a stepped edge with fewer than eight unoccluded light samples.
       float part=lit*.125;
       float rayShadow=smoothstep(-.06,1.07,part);
       shadow=lerp(shadow,rayShadow,lerp(.42,.85,head));
       shadow=lerp(.128,1.,shadow);
     }else if(_Rahmen<.5)shadow=min(shadow,.096+.904*frei(o,main,46.));
     if(wet>.069||metal>.36||_Art==3||_Art==13||satin>.5){
      float4 bounced=spiegelBild(o,R,main);
      if(bounced.w<35.)reflectance=lerp(reflectance,bounced.rgb,lerp(_Rahmen>.5?(_Art==19?.121:.448):.813,.413,skin));
      else if(_Rahmen<.5)reflectance=lerp(reflectance,bounced.rgb,.76);
     }
    #endif
    float3 amb=lerp(_BottomLight,_TopLight,saturate(n.y*.49+.51));
    float3 col=c*amb*(1.-.817*metal);
    if(_Rahmen>.5 && skin>.5){
     float lateral=saturate(dot(n,normalize(float3(-.91,.222,.76))));
     float translucency=saturate(1.-abs(dot(N,V)));
     col+=float3(1.,.665,.487)*c*(.024+lateral*(.247+translucency*.213));
    }
    col+=soleil(n,V,main,c,r,metal,skin)*_LightColor0.rgb*lerp(.127+.079*skin,1.,shadow);
    [loop] for(int j=0;j<_Amount;j++){
     float3 l=_Point[j].xyz-i.P;
     float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);
     if(cut>.001){
      float3 L=normalize(l);
      float vis=cut*cut/(.154+d2);
      #ifdef ASCH_DXR
       if(j<5&&dot(l,N)>.0&&_Rahmen<.5){
         float reach=max(.02,sqrt(d2)-.08);
         float cast=0.;
         if(skin>.5 && p.y>1.396 && distance(_WorldSpaceCameraPos,i.P)<11.){
            float3 basis=normalize(cross(L,abs(L.y)>.9?float3(1.,0.,0.):float3(0.,1.,0.)));
            float3 dy=cross(basis,L);
            float2 s=float2(.499,.867);
            [unroll]for(int k=0;k<6;k++){
              cast+=frei(o,normalize(L+(.067+.027*k)*(basis*s.x+dy*s.y)),reach);
              s=float2(-.738*s.x-.675*s.y,.675*s.x-.738*s.y);
            }
            cast=.149+.851*cast/6.;
         }else cast=frei(o,L,reach);
         vis*=lerp(.256+.267*skin,1.,cast);
       }
      #endif
      col+=_Power[j].rgb*vis*soleil(n,V,L,c,r,metal,skin);
     }
    }
    float3 f0=lerp(lerp(.023,.055,wet),c,metal);
    col+=reflectance*(f0+(1.-f0)*rim*.426)*(1.-.812*r)*lerp(.526,1.02,wet);
    // Front bounce from the violet sky and amber lanterns. Use a disk of
    // shadow directions nearby so thin rims have a penumbra over the face.
    if(_Rahmen<.5 && _Katalog<.5){
      float nah=1.-smoothstep(6.7,17.,distance(_WorldSpaceCameraPos,i.P));
      float3 wand=normalize(mul(float3(-.562,.361,.744),(float3x3)UNITY_MATRIX_V));
      float3 kante=normalize(mul(float3(.82,.36,-.58),(float3x3)UNITY_MATRIX_V));
      float3 fill=lerp(float3(1.,.823,.731),float3(1.02,.918,.811),_Port);
      float3 diffuse=soleil(n,V,wand,c,max(.347,r),metal,skin);
      col+=diffuse*fill*(.481+.772*nah);
      col+=soleil(n,V,kante,c,max(.271,r),metal,skin)*float3(.88,.7,.56)*(.12+.46*nah);
      col+=c*fill*(.034+.058*nah)*(1.-metal*.9);
    }
    if(_Katalog>.5){
     float3 key=normalize(mul(float3(-.514,.527,.68),(float3x3)UNITY_MATRIX_V));
     float3 contour=normalize(mul(float3(.82,.415,-.611),(float3x3)UNITY_MATRIX_V));
     col=.31*col+c*(.183+.087*n.y)*(1.-metal*.9);
     col+=soleil(n,V,key,c,r,metal,skin)*float3(3.08,2.68,2.4);
     col+=soleil(n,V,contour,c,r,metal,skin)*float3(1.81,1.4,.91);
     col+=reflectance*(f0+(1.-f0)*rim*.321)*(1.-.824*r)*.73;
    }
    if(_Rahmen>.5){
      float3 sumSpec=0;
      float3 L=normalize(float3(-1.078,.062,-1.478));
      float3 back=normalize(float3(-.773,.38,.674));
      float3 front=normalize(_Point[0].xyz-i.P);
      float3 amb=studioDiffuse(n)+float3(.031,.018,.011);
      col=c*amb*(1.-metal);
      col+=atelierBRDF(n,V,main,c,r,metal,skin,sumSpec,_LightColor0.rgb*lerp(.081,1.,shadow));
      col+=atelierBRDF(n,V,L,c,r,metal,skin,sumSpec,float3(.508881,.603827,.863157)*.319);
      col+=atelierBRDF(n,V,back,c,r,metal,skin,sumSpec,float3(1.,.665387,.376262)*3.463);
      float3 corner=float3(-.93,1.828,.366)-i.P;
      col+=atelierBRDF(n,V,normalize(corner),c,r,metal,skin,sumSpec,float3(1.,.346704,.099899)*(.151/max(.13,dot(corner,corner))));
      if(_Amount>4){
        float3 coal=_Point[4].xyz-i.P;
        float falloff=saturate(1.-dot(coal,coal)*_Point[4].w);
        float3 warm=_Power[4].rgb*(falloff*falloff/(.136+dot(coal,coal)));
        #ifdef ASCH_DXR
         if(falloff>.001&&dot(coal,N)>0)warm*=.179+.821*frei(o,normalize(coal),max(.01,length(coal)-.122));
        #endif
        col+=atelierBRDF(n,V,normalize(coal),c,r,metal,skin,sumSpec,warm);
      }
      float3 g=lerp(lerp(.04,.01924,skin),c,metal);
      float3 envTerm=hall(R,r);
      if(wet>.069||metal>.36||_Art==3||satin>.5)envTerm=lerp(envTerm,reflectance,.31+.29*wet);
      if(skin>.5)envTerm=lerp(min(envTerm,.124),envTerm,wet*.787);
      float3 spec=envTerm*(g+(1.-g)*rim*.293)*(1.-r*.533);
      float3 diff=col-sumSpec;
      if(_Fotometrie.w>0.){
        col=diff*_Fotometrie.x+sumSpec*_Fotometrie.y+spec*_Fotometrie.z;
      }else if(skin>.5){
        float3 matSpec=min(sumSpec,.148)*lerp(.42,1.,smoothstep(.007,.16,dot(N,V)));
        col=diff*float3(1.047,1.013,1.)+lerp(matSpec,min(sumSpec,.95),wet*.714)+spec;
      }else col+=spec;
      if(skin>.5)col+=c*float3(.023,.018,.015)*smoothstep(.032,.068,p.z);
      sumSpec+=spec;
      if(skin>.5)alpha=.5*sqrt(clamp(min(sumSpec.r,min(sumSpec.g,sumSpec.b))*.837,.0,.783));
    }
    col+=rim*(.004+.081*satin)*float3(1.08,.793,.57);
    if(metal>.30||satin>.5){
     float3 box=abs(R-float3(-.88,.18,-.34));
     float bar=(1.-smoothstep(.018,.117,box.x))*smoothstep(-.43,.31,R.y);
     float leiste=exp(-abs(R.y-.191+.26*R.x)*58.);
     float reflection=(bar+.598*leiste)*.67;
     col+=float3(1.,.832,.637)*(satin*.075+metal*c*.573)*reflection;
     if(_Art==9){
      float3 rv=mul((float3x3)UNITY_MATRIX_V,R);
      float brass=pow(abs(dot(rv,normalize(float3(.23,.71,.67)))),17.);
      col+=c*(.052+brass*.451+.043*sin(13.*rv.y));
     }
     if(_Art==20){col=col*.718+c*(.122+.51*pow(abs(dot(R,normalize(float3(.791,.13,.648)))),6.));}
     if(_Art==11){
      float facet=pow(saturate(dot(R,normalize(float3(.437,.111,-.843)))),6.);
      float offset=abs(sin(R.y*7.75+R.x*5.26));
      col=col*(.22+.61*offset)+.46*c*facet+float3(1.27,1.196,1.121)*pow(facet,7.);
     }
    }
    // Subtle transmitted colour at the lower edge. The bright side
    // receives the light and reflection of the real scene above.
    col*=1.-glint*.054;
    col+=glint*float3(.88,.947,1.)*(.018*rim+.061*pow(saturate(dot(reflect(-main,n),V)),29.))*shadow;
    if(_Art==3)col=min(col*.406,.158)+c*.227;
    if(_Art==6)col=Schmelz(p,i.uv,col,n,V);
    if(_Art==7)col=min(col,float3(.087,.025,.026))+float3(.012,.0026,.0019);
    if(_Art==4)col=float3(.009,.0056,.0056);
    if(_Art==32&&_Rolle<1.5){
      float3 lp=_Laterne.xyz-i.P;
      col+=float3(1.,.371,.078)*(.031/(.013+dot(lp,lp)))*soleil(n,V,normalize(lp),c,r,metal,0.);
    }
    if(futterTon>.001){
      float3 stofflicht=c*(.42+.429*saturate(dot(n,main))+.207*max(0.,n.y)+.11*rim);
      col=lerp(col,stofflicht,futterTon*(.795-.397*wet));
    }
    if(_SeideNeu>.5&&(_Art==34||_Art==35||_Art>=14&&_Art<=16||_Art==0&&skin<.5))col=Seidenlicht(col,c);
    col+=emit;
    if(_Schnitt.w>.5&&_Schnitt.w<6.5){
      float readout=_Schnitt.w<1.5?w.x:_Schnitt.w<2.5?w.y:_Schnitt.w<3.5?w.z:_Schnitt.w<4.5?sw.x:_Schnitt.w<5.5?sw.y:sw.z;
      col=lerp(col,lerp(float3(.021,.017,.024),float3(.026,.65,.735),sqrt(readout)),.84);
    }
    if(skin>.5&&_Art<50)col=DiffusionHaut(p,i.ao,c,col,n,V,i.oral);
    if(_Schnitt.w>6.5)col=lerp(col*.66,float3(1,.17,.028),saturate(2*i.druck));
    else if(skin>.5)col*=1.+float3(.075,.036,.034)*i.druck;
    if(_Nahtprobe>.5){
     if(_Art==23)col=float3(.006,.463,.417);
     else if(_Art==21)col=float3(.897,.445,.024);
     else if(_Art<=2)col=lerp(float3(.35,.03,.35),float3(.12,.17,.261),skin)*(.78+.18*dot(n,V));
    }
    return float4(max(0.,col),saturate(alpha));
   }
   ENDCG
  }
  Pass{
   Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_shadowcaster
   struct ShadowOut{ V2F_SHADOW_CASTER; float3 rest:TEXCOORD7; };
   ShadowOut vs(Input v){
    ShadowOut o;
    float3 P=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 N=UnityObjectToWorldNormal(v.normal);
    float druck,oralWert;
    FigurVerschiebung(P,N,v,druck,oralWert);
    Formfeld(P,N,0,true,_Art==3||_Art==4||_Art==51||_Art==52,FORM_TEILE);
    v.vertex=mul(unity_WorldToObject,float4(P,1));
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    o.rest=float3(v.bind.xy,v.ao.x);
    return o;
   }
   float4 ps(ShadowOut i):SV_Target{
    if(_Art==53)Haarschnitt(i.rest); // sonst bleibt das weggelassene Haar als Umriss in der Raumtiefe
    SHADOW_CASTER_FRAGMENT(i)
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}