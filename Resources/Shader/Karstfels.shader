Shader "Aschflut/Karstfels" {
 // Höhlenfels: Gestein dreiseitig aufgelegt, Schichtbänder, Tropfnässe. uv.x = Tiefe hinter dem Mund in Metern.
 Properties {
  _Color("Gestein",Color)=(.4,.4,.4,1) _Glossiness("Glanz",Range(0,1))=.2
  _Feucht("Nasser Fels",Color)=(.2,.2,.2,1) _Salz("Salz",Color)=(.9,.9,.85,1) _Band("Salzhöhe, Breite, Nässe Wand, Nässe Boden",Vector)=(.3,.1,.1,.6) _Schichten("Schichten",Float)=0
  [NoScaleOffset] _Stein("Gestein",2D)="gray"{} [NoScaleOffset] _SteinN("Relief",2D)="bump"{}
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma target 4.5
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "Weltlicht.cginc"
   sampler2D _Stein,_SteinN;float4 _Color,_Feucht,_Salz,_Band;float _Glossiness,_Schichten;
   struct V {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float2 lage:TEXCOORD1;};
   struct O {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float3 tiefe:TEXCOORD2;SHADOW_COORDS(3)};
   O vs(V v){O o;o.pos=UnityObjectToClipPos(v.vertex);o.P=mul(unity_ObjectToWorld,v.vertex).xyz;o.N=UnityObjectToWorldNormal(v.normal);o.tiefe=float3(v.uv.x,v.lage);TRANSFER_SHADOW(o);return o;}
   float4 ps(O i):SV_Target {
     float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P),N=normalize(i.N);
     N*=dot(N,V)<0.?-1.:1.;
     float3 w=pow(abs(N),5.);w/=w.x+w.y+w.z;
     float s=.31;
     float2 X=P.zy*s,Y=P.xz*s,Z=P.xy*s;
     float3 stein=tex2D(_Stein,X).rgb*w.x+tex2D(_Stein,Y).rgb*w.y+tex2D(_Stein,Z).rgb*w.z;
     float3 grob=tex2D(_Stein,X*.23+.37).rgb*w.x+tex2D(_Stein,Y*.23+.37).rgb*w.y+tex2D(_Stein,Z*.23+.37).rgb*w.z;
     float3 bx=tex2D(_SteinN,X).xyz*2.-1.,by=tex2D(_SteinN,Y).xyz*2.-1.,bz=tex2D(_SteinN,Z).xyz*2.-1.;
     float3 n=normalize(N+1.25*(float3(0,bx.y,bx.x)*w.x+float3(by.x,0,by.y)*w.y+float3(bz.x,bz.y,0)*w.z));
     float hell=dot(stein,float3(.3,.59,.11)),grobHell=dot(grob,float3(.3,.59,.11));
     // Schichten im Kalk, leicht verworfen; auf dem Boden Schutt und Lehm
     float wand=1.-smoothstep(.45,.85,abs(N.y));
     float band=.5+.5*sin(P.y*7.3+2.2*WeltRausch(P.xz*.6)+1.3*sin(P.x*.7+P.z*.5));
     float3 farbe=_Color.rgb;float quell=0.;
     if(_Schichten>.5){
        float flicken=WeltRausch(P.xz*.9+P.y*.6)-.5,fein=WeltRausch(float2(P.x+P.z,P.y*1.7)*2.6)-.5;
        float boden=smoothstep(.55,.85,N.y);
        float hoch=i.tiefe.y+.10*flicken+.05*fein;
        float salz=(1.-boden)*smoothstep(1.,.45,abs(hoch-_Band.x)/max(.01,_Band.y))*smoothstep(.25,.6,.5+flicken+.6*fein+.5*(hell-.3));
        quell=lerp(smoothstep(1.5,.5,hoch/max(.01,_Band.z)),smoothstep(1.3,.4,(i.tiefe.z+.5*flicken+.2*fein)/max(.01,_Band.w)),boden);
        farbe=lerp(farbe,_Salz.rgb,salz*.62);
        farbe=lerp(farbe,_Feucht.rgb,quell*.8);
     }
     float3 ton=farbe*(.42+1.9*hell+.9*(grobHell-.2));
     ton*=lerp(1.,.72+.42*band,wand);
     float lehm=smoothstep(.55,.9,N.y)*smoothstep(.35,.7,WeltRausch(P.xz*1.4)+.3*(WeltRausch(P.xz*6.)-.5));
     ton=lerp(ton,ton*float3(.86,.70,.52),lehm*.7);
     float tropf=smoothstep(.56,.80,WeltRausch(float2(P.x*1.7+P.z*1.3,P.y*.35))+.24*(_Glossiness-.2));
     float nass=saturate(tropf*wand+quell+smoothstep(.35,.6,_Glossiness));
     ton*=1.-.38*nass;
     float rau=lerp(.9-.25*_Glossiness,.30,nass*.75);
     float ao=saturate(.34+1.5*hell)*(.55+.45*saturate(.6+.5*N.y));
     float offen=lerp(1.,.12,smoothstep(-1.,13.,i.tiefe.x));
     float3 col=WeltLicht(ton,P,N,n,V,rau,0.,ao,SHADOW_ATTENUATION(i),offen);
     return float4(max(0.,WeltDunst(col,P,V,offen)),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
