Shader "Aschflut/Jagdmetall" {
 Properties {
   _Jagdserie("Serie",Float)=0
   _Jagdrang("Veredelung",Float)=0
   _Jagdzeit("Zeit",Float)=0
   _Jagdregen("Regen",Float)=0
   [PerRendererData] _Marktware("Marktauslage",Float)=0
   [HideInInspector] _Stueck("Freies Werkstück",Float)=0
   [HideInInspector] _Dachschnee("Schnee von oben",Float)=0
   [HideInInspector] _Color("Grundton", Color)=(1,1,1,1)
   [HideInInspector] _EmissionColor("Glut",Color)=(0,0,0,1)
   [HideInInspector] _Glossiness("Glätte",Range(0,1))=.25
   [HideInInspector] _Metallic("Metall",Range(0,1))=.07
   [HideInInspector] _MainTex("Muster",2D)="white"{}
 }
 SubShader {
  Tags{"Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True"}
  Cull Off
  Pass {
   Tags{"LightMode"="ForwardBase"}
   ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_local __ ASCH_DXR
   #pragma require inlineraytracing : ASCH_DXR
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   float4 _Point[24],_Power[24];
   int _Amount;
   float3 _BottomLight,_TopLight;
   #include "Strahlen.cginc"
   #include "Formfeld.cginc"
   #include "Bodenwetter.cginc"
   #include "Dachschnee.cginc"
   float _Dachschnee;
   float _Stueck,_Metallic,_Glossiness,_Marktware;
   float4 _Color,_EmissionColor;
   float _Jagdzeit,_Jagdserie,_Jagdrang,_Jagdregen,_Katalog;
   UNITY_DECLARE_TEXCUBE(_Historisch);
   struct Vertex {
      float4 vertex:POSITION;
      float3 normal:NORMAL;
      float4 farbe:COLOR;
      float4 schnitt:TEXCOORD0;
      float3 ruhe:TEXCOORD1;
   };
   struct Pixel {
      float4 pos:SV_POSITION;
      float3 welt:TEXCOORD0;
      float3 normal:TEXCOORD1;
      float3 lokal:TEXCOORD2;
      float3 farbe:COLOR;
      float4 art:TEXCOORD3;
      SHADOW_COORDS(4)
      float4 tuch:TEXCOORD5;
   };
   Pixel vs(Vertex v){
      Pixel o;
      o.welt=mul(unity_ObjectToWorld,v.vertex).xyz;
      o.normal=UnityObjectToWorldNormal(v.normal);
      Formfeld(o.welt,o.normal,0,_Stueck<1.5,false,FORM_TEILE);
      o.pos=mul(UNITY_MATRIX_VP,float4(o.welt,1));
      o.lokal=v.ruhe;
      if(dot(o.lokal,o.lokal)<1.e-12)o.lokal=v.vertex.xyz;
      o.farbe=GammaToLinearSpace(v.farbe.rgb);
      o.art=v.schnitt;
      if(_Stueck>.5){
          o.farbe=_Color.rgb;
          o.art=float4(_Metallic,0.,0.,-1.);
          o.lokal=v.vertex.xyz;
      }
      // _Stueck 2: genähte Kopfbedeckung. xy Webmaß in Metern, z Gewebeart, w Faltenschatten.
      o.tuch=_Stueck>1.5?v.schnitt:float4(0,0,0,1);
      TRANSFER_SHADOW(o);
      return o;
   }
   float Korn(float2 p){
      float3 s=frac(p.xyx*float3(.1031,.103,.0973));
      s+=dot(s,s.yzx+33.33);
      return frac((s.x+s.y)*s.z);
   }
   float Hammer(float2 p){
      float2 a=floor(p),f=frac(p);
      f=f*f*(3.-2.*f);
      return lerp(lerp(Korn(a),Korn(a+float2(1,0)),f.x),
                  lerp(Korn(a+float2(0,1)),Korn(a+1.),f.x),f.y);
   }
   // Geflochtene Strohreihen, etwa 6 mm breit, von Hand vernäht: Lage und Breite schwanken.
   float Halmreihe(float2 m){return m.y*165.+.9*Hammer(float2(m.x*9.,m.y*23.))+.35*Hammer(float2(m.x*31.,m.y*60.));}
   // Fadenrelief der Kopfbedeckungen: 1 Leinen, 2 Strick, 3 Filz, 4 Strohgeflecht, 5 Leder. Höhe 0 bis 1.
   float Tuchfaden(float2 m,int art){
      if(art==1){
         m+=.0009*float2(Hammer(m*61.),Hammer(m*61.+7.));
         float2 q=m*590.,z=floor(q),f=frac(q)*2.-1.;
         float kette=step(.5,frac((z.x+z.y)*.5));
         float2 g=lerp(f,f.yx,kette);
         return (1.-g.x*g.x)*(1.-.42*g.y*g.y)*(.74+.26*Korn(lerp(float2(z.x,3.),float2(9.,z.y),kette)));
      }
      if(art==2){
         float x=frac(m.x*208.)-.5,y=frac(m.y*262.+abs(x)*1.5);
         float ab=abs(abs(x)-.25)*4.;
         return saturate(1.-ab*ab*.92)*(.42+.58*sin(y*3.141593))*(.86+.14*Korn(floor(float2(m.x*208.,m.y*262.+abs(x)*1.5))));
      }
      if(art==4){
         float r=Halmreihe(m),z=floor(r),b=frac(r);
         float zick=abs(frac(b*2.)*2.-1.);
         float halm=frac(m.x*250.+(.5+Korn(float2(z,2.)))+zick*.9);
         return saturate(b*5.)*saturate((1.-b)*9.)*(.48+.52*(1.-pow(abs(halm*2.-1.),2.2)));
      }
      if(art==5)return .35+.65*smoothstep(.22,.62,Hammer(m*430.)*.62+Hammer(m*910.)*.38);
      return .3+.7*Hammer(float2(m.x*260.+3.*Hammer(m*170.),m.y*310.));
   }
   // Incised border on individual lames. The channel coordinates run
   // along each actual curved rim, including the mirrored left pieces.
   float2 Schnitt(float2 uv){
      float x=abs(frac(uv.x)-.5)*2.;
      float y=uv.y;
      float spur=.355+.185*(1.-x);
      if(_Jagdserie>.5)spur=.384+.109*cos(6.283185*uv.x);
      if(_Jagdserie>1.5)spur=.313+.23*(1.-x*x);
      float d=y-spur;
      float w=max(.006,.74*fwidth(d));
      float klar=saturate(.104/w)*smoothstep(.0,.11,y);
      float schatten=1.-smoothstep(.004,.023+w,abs(d));
      float licht=1.-smoothstep(.003,.018+w,abs(d-.037));
      return float2(schatten,licht)*klar;
   }
   float3 Glanz(float3 n,float3 v,float3 l,float3 c,float metall,float rau){
      float3 h=normalize(v+l);
      float nl=saturate(dot(n,l)),nh=saturate(dot(n,h)),nv=saturate(dot(n,v));
      float a=rau*rau,a2=a*a,b=nh*nh*(a2-1.)+1.;
      float g=nl*sqrt(a2+(1.-a2)*nv*nv)+nv*sqrt(a2+(1.-a2)*nl*nl);
      float3 f0=lerp(.044,c,metall);
      float3 f=f0+(1.-f0)*pow(1.-saturate(dot(v,h)),5.);
      float lobe=a2*.159155/max(.000001,b*b*g);
      return nl*(c*(.325-.228*metall)+min(lobe*f,5.));
   }
   float4 ps(Pixel i):SV_Target {
      float3 v=normalize(_WorldSpaceCameraPos-i.welt);
      float3 n=normalize(i.normal);
      n=faceforward(n,-v,n);
      float metal=i.art.x,glut=i.art.y;
      int faden=(int)(i.tuch.z+.5);float fadenton=1.;
      if(faden>0){
         // Fädenweise nur so lange, wie sie größer als ein Bildpunkt sind; danach bleibt der Mittelwert.
         float eng=faden==1?590.:faden==2?235.:faden==4?250.:430.;
         float punkt=max(length(ddx(i.tuch.xy)),length(ddy(i.tuch.xy)))*eng;
         float da=1.-smoothstep(.28,.85,punkt);
         float h=.58;
         if(da>.001)h=lerp(.58,Tuchfaden(i.tuch.xy,faden),da);
         float hub=faden==1?.00042:faden==2?.0011:faden==4?.0009:.00030;
         float3 px=ddx(i.welt),py=ddy(i.welt);
         float3 r1=cross(py,n),r2=cross(n,px);float det=dot(px,r1);
         float2 dh=clamp(float2(ddx(h),ddy(h))*hub,-abs(det)/max(1e-9,length(r1)),abs(det)/max(1e-9,length(r1)));
         n=normalize(abs(det)*n-sign(det)*(dh.x*r1+dh.y*r2));
         float fleck=Hammer(i.lokal.xz*31.+i.lokal.y*17.)-.5;
         fadenton=(.56+.72*h)*(1.+.24*fleck);
         float weit=max(length(ddx(i.tuch.xy)),length(ddy(i.tuch.xy)));
         if(faden==1){
            // Handgesponnenes Leinen: einzelne dickere Fäden längs und quer bleiben auch auf Abstand sichtbar.
            float2 m=i.tuch.xy;
            float dick=.5*(Hammer(m*float2(310.,34.))+Hammer(m*float2(34.,310.)+19.))-.5;
            fadenton*=1.+.62*dick*(1.-smoothstep(.45,1.3,weit*310.));
         }
         if(faden==4){
            float z=Halmreihe(i.tuch.xy),nah=1.-smoothstep(.35,1.,fwidth(z));
            fadenton*=1.+nah*(.34*(Korn(float2(floor(z),5.))-.5)-.20*(1.-smoothstep(.0,.22,frac(z))));
         }
      }
      float2 p=float2(i.lokal.x+.651*i.lokal.z,i.lokal.y-.347*i.lokal.z);
      // Fade individual file marks into their average if they are smaller
      // than a pixel. The coarser hammer marks last to a greater distance.
      float2 pixel=fwidth(p);
      float spanne=max(pixel.x,pixel.y);
      float decke=lerp(Hammer(p*81.),.5,smoothstep(.55,1.52,spanne*81.));
      float eisen=lerp(Hammer(p*27.+decke*1.72),.5,smoothstep(.55,1.52,spanne*27.));
      float feile=lerp(Hammer(p*float2(124.,937.)+eisen*1.3),.5,
                       smoothstep(.47,1.47,max(pixel.x*124.,pixel.y*937.)));
      float rost=smoothstep(.684,.91,eisen)*smoothstep(.2,.72,metal)*(1.-saturate(glut*3.));
      float regen=saturate(_Jagdregen)*smoothstep(.15,.83,decke);
      float rau=clamp(.691-.425*metal+.115*(feile-.5)+.163*rost-.098*regen,.194,.78);
      float3 c=i.farbe*(.743+.28*eisen+.229*feile);
      if(faden>0)c=i.farbe*fadenton*pow(i.tuch.w,1.6);
      c=lerp(c,float3(.035,.112,.093),.53*rost);
      // Faserrichtung aus der unverschobenen Schnittlage. Kette und Schuss
      // mitteln sich in der Entfernung jeweils in ihrem eigenen Pixelbereich.
      float gewebe=(1.-smoothstep(.085,.29,metal))*(1.-saturate(glut*4.));
      float2 bindung=p*float2(920.,642.);
      float2 raster=fwidth(bindung);
      float2 aufloesung=1.-smoothstep(.27,.96,raster);
      float webung=dot(cos(6.283185*bindung)*aufloesung,float2(.074,.042));
      float wolke=Hammer(p*13.+.22*eisen)-.5;
      float meliert=Hammer(p*float2(21.,148.))-.5;
      float garn=1.+webung+.22*wolke+.126*meliert*(1.-smoothstep(.004,.012,spanne));
      float spritzer=(1.-smoothstep(.06,.387,i.lokal.y+.07*wolke+.024*decke))*step(.48,length(i.lokal));
      if(faden>0){garn=1.+.12*wolke;if(faden==5)gewebe*=.25;}
      c*=lerp(1.,garn*(1.-.24*regen),gewebe);
      c=lerp(c,float3(.085,.044,.026),gewebe*spritzer*(.163+.15*regen)*eisen);
      rau=lerp(rau,clamp(.809+.083*decke-.176*regen,.6,.92),gewebe);
      float2 kerbe=Schnitt(i.art.zw)*(1.-.89*gewebe);
      float3 einlage=abs(_Jagdserie-1.)<.5?float3(.56,.82,.96):float3(.82,.437,.145);
      c=lerp(c*(1.-.7*kerbe.x),einlage,.28*kerbe.y);
      rau=clamp(rau+.11*kerbe.x-.124*kerbe.y,.16,.84);
      if(_Stueck>.5)rau=clamp(.913-.58*_Glossiness+.121*(feile-.5),.27,.89);
      // Stoff, Stroh und getragenes Leder sind matt; die Reflexbänder unten gehören zu Metall.
      float matt=1.;
      if(faden>0&&metal<.3){matt=faden==5?.38:.22;rau=max(rau,faden==5?.79:.87);}
      // Lokal gebundene Materialien für Weidenruten, Korn, Bruchstein, Felle
      // und mundgeblasenes Glas. Nur die Marktstücke weisen einen Typ zu.
      float warenBreite=max(length(ddx(i.lokal)),length(ddy(i.lokal)));
      if(_Marktware>.5){
        int w=(int)floor(_Marktware+.5);
        float3 o=i.lokal;
        float2 gz=float2(o.x+.5*o.y-.47*o.z,o.y-.35*o.z);
        float rauheit=Hammer(gz*53.+decke*1.35);
        float detail=1.-smoothstep(.002f,.011f,warenBreite);
        c*=lerp(.71,1.,smoothstep(.00,.09,o.y))*(.87+.28*rauheit);
        if(w==6){
          float2 q=float2(o.x+.225,o.z);
          float theta=atan2(q.y,q.x+.00001)*8.59437; // 54 Staken
          float ring=o.y*65.;
          float vorn=cos((floor(ring)+floor(theta))*3.141593);
          float stak=pow(saturate(1.-abs(frac(theta)-.5)*2.),3.);
          float rut=pow(saturate(sin(frac(ring)*3.141593)),.37);
          float relief=lerp(rut,.5+.28*vorn,stak);
          c*=lerp(1.,.51+relief*.72+.16*Hammer(float2(theta*.5,floor(ring))),detail);
          n=normalize(n+detail*float3(.091*stak,.23*cos(ring*6.283),0.));
        }else if(w==7){
          float2 z=float2(o.x+.31*o.y+.43*o.z,o.z+.82*o.y)*float2(196.,342.);
          z.x+=Korn(float2(11.,floor(z.y)));float2 el=frac(z)*2.-1.;
          float m=saturate(1.16-dot(el,el));
          c*=lerp(1.,.54+.53*m+.31*Korn(floor(z)),1.-smoothstep(.0012,.0038,warenBreite));
        }else if(w==5||w==9){
          float u=Hammer(gz*12.+.73*eisen);
          float schicht=sin(o.y*353.+o.z*38.+u*14.);
          c*=.64+u*.44+.21*rauheit+detail*schicht*.088;
          c+=float3(.114,.077,.034)*smoothstep(.76,.87,rauheit);
          n=normalize(n+float3(u-.5,rauheit-.5,decke-.5)*.24);
        }else if(w==11){
          float rand=pow(saturate(1.-dot(v,n)),2.);
          c=lerp(c*float3(.29,.50,.53),float3(.094,.28,.211),rand);
          float randBand=1.-smoothstep(.007,.009+warenBreite,abs(o.y-.124));
          float rosette=smoothstep(.35,.68,cos(o.x*310.+sin(o.z*305.)));
          c=lerp(c,float3(.31,.14,.034)*(.72+.6*rosette),randBand);
          rau=.207+.048*rauheit;metal=.29;
        }else if(w==14){
          float pelz=Hammer(float2(gz.x+sin(gz.y*62.)*.002,gz.y)*float2(770.,48.));
          float schatt=smoothstep(.02,.075,abs(n.y));
          c*=lerp(.7+.47*eisen, .46+.88*pelz+.34*rauheit,detail)*(.79+.21*schatt);
          c+=.061*pow(saturate(1.-dot(v,n)),3.)*float3(1.,.78,.41);
        }else if(w==1||w==2||w==4||w==10||w==13){
          float2 faser=w==2?float2(o.x+.31*o.y,o.y*.90+o.z):float2(o.y+.44*o.z,o.x+.4*o.z);
          float grain=Hammer(float2(faser.x*381.+sin(faser.y*22.)*.61+rauheit*1.3,faser.y*8.));
          float ring=cos(length(o.yz*float2(1.,.68)+.01*rauheit)*731.+2.*grain);
          c*=lerp(1.,.61+.62*grain+.11*ring*abs(n.x),detail);
        }
      }
      [branch] if(_Dachschnee>.5){float w=DachSchnee(i.welt,normalize(i.normal),c,n,rau,metal);gewebe*=1.-w;}
      float3 nx=ddx(n),ny=ddy(n);
      rau=sqrt(rau*rau+min(.153,.18*(dot(nx,nx)+dot(ny,ny))));
      float3 r=reflect(-v,n);
      float fres=pow(1.-saturate(dot(n,v)),3.);
      float3 sonne=normalize(_WorldSpaceLightPos0.xyz);
      float licht=SHADOW_ATTENUATION(i);
      float3 ort=i.welt+n*.0024;
      float3 himmel=lerp(_BottomLight,_TopLight,.5+.49*n.y);
      float3 env=lerp(_BottomLight,_TopLight,saturate(.6*r.y+.41));
      env+=min(1.52,UNITY_SAMPLE_TEXCUBE_LOD(_Historisch,r,rau*(1.7-.7*rau)*6.).rgb*.134);
      #ifdef ASCH_DXR
        licht=min(licht,.153+.847*frei(ort,sonne,46.));
        if(metal>.36){
           float4 probe=spiegelBild(ort,r,sonne);
           env=lerp(env,probe.rgb,probe.w<35.?.596:.311);
        }
      #endif
      float3 col=c*(.152+.64*himmel);
      col+=Glanz(n,v,sonne,c,metal,rau)*_LightColor0.rgb*(.137+.863*licht);
      [loop]for(int j=0;j<_Amount;j++){
         float3 l=_Point[j].xyz-i.welt;
         float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);
         if(cut>.001&&dot(l,n)>0.){
            float3 L=normalize(l);
            float part=cut*cut/(.154+d2);
            #ifdef ASCH_DXR
              if(j<4)part*=.247+.753*frei(ort,L,max(.02,sqrt(d2)-.08));
            #endif
            col+=Glanz(n,v,L,c,metal,rau)*_Power[j].rgb*part;
         }
      }
      float3 key=normalize(mul(float3(-.562,.361,.744),(float3x3)UNITY_MATRIX_V));
      float3 rand=normalize(mul(float3(.82,.36,-.58),(float3x3)UNITY_MATRIX_V));
      col+=Glanz(n,v,key,c,metal,max(.34,rau))*float3(1.,.844,.763)*lerp(1.28,2.4,_Katalog);
      col+=Glanz(n,v,rand,c,metal,max(.28,rau))*float3(.49,.57,.772);
      float3 spiegel=mul((float3x3)UNITY_MATRIX_V,r);
      float band=exp(-abs(spiegel.y-.217+.46*spiegel.x)*18.);
      float3 f0=lerp(.046,c,metal);
      col+=(f0+(1.-f0)*fres*.33)*(env+.61*band)*(1.-.56*rau)*matt;
      col+=fres*(.038+.273*c)*metal;
      // Gerichteter, weicher Glanz an streifenden Winkeln ohne helle, starre Kontur.
      float faserlicht=pow(1.-saturate(dot(n,v)),2.35);
      float3 flaum=(.011+.108*sqrt(max(c,0.)))*(.37+.64*himmel+.34*max(0.,dot(n,sonne))*licht);
      col+=gewebe*faserlicht*(1.-.53*regen)*flaum;
      // Roll off the high-energy reflections of the clustered forge lamps
      // before adding the light emitted by the inlays themselves.
      col*=.9/(1.+.414*max(0.,max(col.r,max(col.g,col.b))-.43));
      // Facets and hot seams have different pulse depths. A high rank
      // changes the inlay's brightness without tinting neighbouring items.
      float puls=.94+.055*sin(2.6*_Jagdzeit+i.lokal.y*12.+_Jagdserie);
      float facette=pow(saturate(dot(spiegel,normalize(float3(.51,.68,.59)))),18.);
      col+=glut*c*(.61+.063*_Jagdrang)*puls*(.74+.39*decke);
      col+=glut*float3(1.03,1.,.956)*facette*.48;
      if(_Stueck>.5)col+=min(.75,_EmissionColor.rgb);
      return float4(max(0.,col),1.);
   }
   ENDCG
  }
  Pass {
   Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   #include "Formfeld.cginc"
   float _Stueck;
   struct Schatten{V2F_SHADOW_CASTER;};
   Schatten vs(appdata_base v){
      Schatten o;
      if(_Form>.5){
         float3 P=mul(unity_ObjectToWorld,v.vertex).xyz,N=UnityObjectToWorldNormal(v.normal);
         Formfeld(P,N,0,_Stueck<1.5,false,FORM_TEILE);v.vertex=mul(unity_WorldToObject,float4(P,1));
      }
      TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
      return o;
   }
   float4 ps(Schatten i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
   ENDCG
  }
 }
 Fallback "Diffuse"
}
