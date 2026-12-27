Shader "Aschflut/Uferglas" {
 Properties {
  _MainTex("Pigment",2D)="white"{} _Bump("Relief",2D)="bump"{} _Mask("AO",2D)="white"{}
  _Tal("Hang",Float)=0
  _Dye("Glasur",Vector)=(1,1,1,1) _Fire("Glut",Vector)=(0,0,0,0)
  _Param("Metall",Vector)=(0,.7,0,1) _Maps("Karten",Vector)=(0,0,0,0)
  _Cloth("Kacheln",Vector)=(1,1,0,0) _Marine("Wasser",Float)=1 _Halle("Salon",Float)=0
  [PerRendererData] _Flare("Treffer",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags { "Queue"="Transparent-220" "RenderType"="Transparent" "DisableBatching"="True" }
 // Ein Farbpuffer pro Kamera und Bild. Brechung und Reflexion greifen auf
 // dieselbe undurchsichtige Szene zu. Kein Schattenwerfer für das Wasser.
 GrabPass { "_UferKopie" }
 Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off ZTest LEqual ZWrite On Blend Off
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   #include "Brise.cginc"
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   sampler2D _UferKopie;
   float3 _TopLight,_FogWater;
   float _Clock;
   float4 _Schauer, _Schwimmlinie, _Schwimmkurs;
   struct App{float4 vertex:POSITION;};
   struct VS{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 s:TEXCOORD1;SHADOW_COORDS(2)};
   VS vs(App v){
     VS o;
     o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.s=ComputeScreenPos(o.pos);
     TRANSFER_SHADOW(o);
     return o;
   }
   float2 xform(float2 uv){
     #if UNITY_UV_STARTS_AT_TOP
       uv.y=(.5-uv.y)*_ProjectionParams.x+.5;
     #else
       uv.y=(uv.y-.5)*_ProjectionParams.x+.5;
     #endif
     return uv;
   }
   float sicht(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));}
   float3 lese(float2 uv){return tex2Dlod(_UferKopie,float4(xform(uv),0,0)).rgb;}
   float rnd(float2 p){float3 s=frac(p.xyx*float3(.1031,.1030,.0973));s+=dot(s,s.yxz+33.33);return frac((s.x+s.y)*s.z);}
   // Stetiger Gradient eines Höhenfeldes ergibt lokale Oberflächennormalen.
   float2 schub(float2 p){
     float2 h=floor(p),f=frac(p);
     float a=rnd(h),b=rnd(h+float2(1.,0.)),c=rnd(h+float2(0.,1.)),d=rnd(h+1.);
     float2 q=f*f*f*(10.+f*(6.*f-15.));
     return 30.*f*f*(f-1.)*(f-1.)*float2(lerp(b-a,d-c,q.y),lerp(c-a,d-b,q.x));
   }
   float2 kraeuseln(float2 p, float t,float breit){
      const float2x2 dreh=float2x2(.7986,-.6018,.6018,.7986);
      float wind=min(2.,abs(_Talwind.z));
      float2 w=normalize(_Talwind.xy+float2(.37,.13));
      float2 l=float2(-w.y,w.x);
      float2 u=float2(dot(w,p),dot(l,p));
      float2 b=schub(u*float2(1.76,.92)-float2(.52,.18)*t);
      float2 k=schub(mul(dreh,u*float2(4.2,2.7))-float2(.88,-.25)*t);
      float2 f=schub(float2(10.3,6.8)*mul(u,dreh)-float2(1.78,.53)*t);
      float2 n=b*float2(.038,.023)+mul(k,dreh)*.022*(1.-smoothstep(.07,.34,breit))+mul(dreh,f)*.011*(1.-smoothstep(.025,.16,breit));
      n+=.015*float2(sin(3.21*u.x+1.25*b.y-t*2.7),sin(dot(u,float2(2.1,4.7))+k.x+t*2.1));
      return (w*n.x+l*n.y)*(.74+.34*wind);
   }
   float3 spiegel(float3 welt,float3 strahl,float3 himmel,float dist){
     float3 p=mul(UNITY_MATRIX_V,float4(welt,1.)).xyz;
     float3 v=mul((float3x3)UNITY_MATRIX_V,strahl);
     float2 uv=0.;
     float d=.065,vor=.04;
     float sicher=0;
     [loop] for(int k=0;k<15;k++){
       float3 q=p+d*v;
       if(q.z>=-.05)break;
       float4 clipPos=ComputeScreenPos(mul(UNITY_MATRIX_P,float4(q,1.)));
       uv=clipPos.xy/clipPos.w;
       if(any(abs(uv-.5)>.499))break;
       float diff=-q.z-sicht(uv);
       if(diff>=0.&&diff<.19+d*.31){
          float lo=vor,hi=d;
          [unroll] for(int j=0;j<3;j++){
             float mid=(lo+hi)*.5;
             float3 m=p+mid*v;
             float4 proj=ComputeScreenPos(mul(UNITY_MATRIX_P,float4(m,1.)));
             uv=proj.xy/proj.w;
             if(-m.z>sicht(uv))hi=mid;else lo=mid;
          }
          float2 rand=saturate(15.*(.5-abs(uv-.5)));
          sicher=min(rand.x,rand.y)*smoothstep(.03,.24,d)*(1.-smoothstep(20.,50.,d));
          break;
       }
       vor=d;d=d*1.35+.10;
     }
     return lerp(himmel,min(lese(saturate(uv)),3.5),sicher*(1.-smoothstep(44.,90.,dist)));
   }
   float4 ps(VS i):SV_Target{
     float2 uv=i.s.xy/i.s.w;
     float3 V=normalize(_WorldSpaceCameraPos-i.w);
     float dist=length(_WorldSpaceCameraPos-i.w);
     float2 p=i.w.xz;
     float breit=max(length(ddx(p)),length(ddy(p)));
     float optik=min(13.,max(0.,sicht(uv)-i.s.w)*dist/i.s.w);
     float t=_Clock;
     float2 hang=kraeuseln(p,t,breit);
     float2 nah=p-_Schwimmlinie.xy;
     float2 kurs=_Schwimmkurs.xy;
     float spur=max(0.,-dot(nah,kurs));
     float seit=dot(nah,float2(-kurs.y,kurs.x));
     float radius=length(nah);
     float nass=_Schwimmlinie.w*(1.-smoothstep(.44,3.8,radius));
     float vspur=abs(seit)-.38-spur*.28;
     // Schwimmspur in Bewegungsrichtung. Im Stand stammen nur kurze
     // Wellen von den seitlich versetzt schaufelnden Händen.
     float tempo=saturate(_Schwimmkurs.w);
     float winkel=_Schwimmkurs.z*6.2831853;
     float wirbel=nass*tempo*exp(-3.1*abs(vspur))*smoothstep(.05,.46,spur);
     float2 rechts=float2(-kurs.y,kurs.x);
     float2 unruhe=schub(p*1.87-t*.21);
     float2 r1=nah-rechts*(.39+.079*sin(winkel))-kurs*(.16+.135*cos(winkel));
     float2 r2=nah+rechts*(.38+.068*cos(winkel))-kurs*(.18-.146*cos(winkel));
     float len1=length(r1),len2=length(r2);
     float2 hand1=r1/(len1+.04)*sin(len1*30.-t*8.+unruhe.x)*exp(-2.51*len1);
     float2 hand2=r2/(len2+.04)*sin(len2*26.-t*7.7+unruhe.y)*exp(-2.33*len2);
     hang+=(hand1+hand2)*(.049+.03*tempo)*nass*(1.-smoothstep(.045,.15,breit));
     hang+=rechts*sign(seit)*(.047*wirbel*sin(vspur*23.+spur*6.-t*5.+unruhe.y));
     float regen=saturate(_Schauer.y);
     if(regen>.01){
        float2 r=frac(p*3.)-.5;
        float g=length(r);
        float zuf=rnd(floor(p*3.));
        float alter=frac(t*1.47+zuf);
        hang+=regen*.13*r/(g+.025)*sin((g-alter*.41)*65.)*exp(-24.*abs(g-alter*.41))*(1.-alter)*step(zuf,regen);
     }
     float seite=V.y<0.?-1.:1.;
     float3 N=normalize(float3(-hang.x,1.,-hang.y))*seite;
     float nv=saturate(dot(V,N));
     float2 offset=mul((float3x3)UNITY_MATRIX_V,float3(hang.x,0.,hang.y)).xy;
     offset.y*=_ProjectionParams.x;
     float2 durch=saturate(uv+offset*min(.146,optik*.182)/max(1.,i.s.w*.5));
     float tiefe=sicht(durch)-i.s.w;
     durch=lerp(uv,durch,smoothstep(.02,.14,tiefe));
     float3 grund=lese(durch);
     float3 daemm=exp(-optik*float3(.91,.42,.33)*(1.+regen*.34));
     float3 tief=float3(.012,.065,.067)*(.42+_TopLight.g*1.16);
     float schatten=SHADOW_ATTENUATION(i);
     tief*=.61+.39*schatten;
     float3 durchsicht=grund*daemm+tief*(1.-daemm);
     float3 R=reflect(-V,N);
     float3 himmel=lerp(_FogWater,_TopLight,saturate(R.y*1.6))*.386;
     float3 bild=himmel;
     float fres=.0204+.9796*pow(1.-nv,5.);
     if(seite>0.){
       if(dist<91.)bild=spiegel(i.w,normalize(float3(R.x,max(.024,R.y),R.z)),himmel,dist);
     }else{
       fres=lerp(.96,.025,smoothstep(.62,.705,nv));
       bild=tief;durchsicht=lerp(grund,tief,1.-exp(-dist*.16));
     }
     // Fresnel und Schaum sind an Wassertiefe und Bewegung gebunden.
     float glanz=pow(saturate(dot(R,normalize(_WorldSpaceLightPos0.xyz))),320.)*schatten;
     float3 col=lerp(durchsicht,bild,fres);
     float saum=(1.-smoothstep(.006,.078,optik))*.14;
     float flocke=saturate((abs(hang.x)+abs(hang.y))*7.5-.55);
     float gischt=(saum+wirbel*.27+nass*.12)*flocke;
     col=lerp(col,(_TopLight*.63+.13)*(.5+.5*schatten),gischt);
     col+=glanz*_LightColor0.rgb*.59*smoothstep(.02,.25,optik);
     return float4(max(0.,col),.9375);
   }
   ENDCG
 }
 }
 Fallback Off
}