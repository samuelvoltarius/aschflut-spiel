Shader "Aschflut/WegHolz" {
 // Karren, Wegtafeln, Boote, Säcke und Kisten. _Art: 0 Holz mit Maserung, 1 geschmiedetes Eisen, 2 Leinen und Leder, 3 Stein.
 Properties { _Dye("Holzfarbe",Vector)=(.65,.36,.15,1) _Art("Stoffart",Float)=0 _Kerbe("Kerbschrift, Tiefe",2D)="black"{} _Kerbtiefe("Kerbtiefe in Metern, 0 = keine Schrift",Float)=0 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
  Cull Off ZWrite On ZTest LEqual
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma target 4.5
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "Weltlicht.cginc"
   #include "Bodenwetter.cginc"
   #include "Dachschnee.cginc"
   float4 _Dye;float _Art;sampler2D _Kerbe;float4 _Kerbe_TexelSize;float _Kerbtiefe;
   struct V {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct O {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float3 q:TEXCOORD2;nointerpolation float4 art:TEXCOORD3;SHADOW_COORDS(4) float2 uv:TEXCOORD5;};
   O vs(V v){
     O o;o.uv=v.uv;o.pos=UnityObjectToClipPos(v.vertex);o.P=mul(unity_ObjectToWorld,v.vertex).xyz;o.N=UnityObjectToWorldNormal(v.normal);
     // Maß des Teils aus der Matrix: Maserung in Metern und immer entlang der längsten Seite,
     // statt je Fläche verzerrt. Eigene Netze (gleichmäßiges Maß) bringen ihre Faserrichtung in uv mit.
     float3 m=float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
     float gross=max(m.x,max(m.y,m.z)),klein=min(m.x,min(m.y,m.z));
     float3 p=v.vertex.xyz*m;
     if(gross<klein*1.05)o.q=float3(v.uv.x*1.6,v.uv.y*.6,0.);
     else if(m.x>=gross*.999)o.q=p;
     else if(m.y>=gross*.999)o.q=p.yzx;
     else o.q=p.zxy;
     // Jedes Brett bekommt eigene Jahresringe; bei fahrenden Karren zählt nur die Lage im Karren, daher aus dem Maß.
     float kern=frac(dot(m,float3(7.13,13.7,3.91)));
     o.art=float4(kern,gross<klein*1.05?1.:0.,0.,0.);
     TRANSFER_SHADOW(o);return o;
   }
   float maser(float3 q,float kern,out float ast){
     float2 quer=q.yz+float2(kern*3.7+.11,kern*1.9-.2);
     float lauf=q.x+kern*17.;
     float wog=WeltRausch(float2(lauf*1.3,quer.x*5.+kern*9.))-.5;
     float r=length(quer*float2(1.,.72)+wog*.03);
     float ring=.5+.5*sin(r*170.+wog*7.);
     float faser=WeltRausch(float2(lauf*9.,quer.x*230.+quer.y*170.))*.6+WeltRausch(float2(lauf*26.,quer.x*520.-quer.y*410.))*.4;
     ast=smoothstep(.83,.95,WeltRausch(float2(lauf*2.7,quer.x*7.+quer.y*5.)));
     return ring*ring*.55+faser*.45;
   }
   float4 ps(O i):SV_Target {
     float3 V=normalize(_WorldSpaceCameraPos-i.P),N=normalize(i.N);
     N*=dot(N,V)<0.?-1.:1.;
     float d=length(_WorldSpaceCameraPos-i.P);
     float fein=1.-smoothstep(5.,24.,d);
     float3 base=_Dye.rgb;float rau=.8,metal=0.,hoehe=0.,grube=0.;float2 kerbzug=0.;
     if(_Art<.5){
        float ast,k=maser(i.q,i.art.x,ast);
        float hell=lerp(.86,.52+.86*k,lerp(.35,1.,fein))*(1.-.5*ast*fein);
        // Verwitterung: graue, trockene Flecken auf der Wetterseite
        float grau=WeltRausch(i.q.xy*float2(2.1,9.)+i.art.x*31.)*saturate(.35+.65*N.y);
        base*=hell*1.9;
        base=lerp(base,dot(base,float3(.3,.59,.11))*float3(1.24,1.16,1.05),grau*.42);
        hoehe=k*.0011*fein;rau=.86-.14*k;
        [branch]if(_Kerbtiefe>0.){
          // Geschnitzte und ausgebrannte Schrift: Die Maserung läuft durch, Kanten sind abgewetzt, nichts liegt auf dem Holz.
          // Altes Brett: unregelmäßige Jahresringe, feine Fasern und Trockenrisse; jedes Brett an anderer Stelle geschnitten.
          float brett=frac(dot(unity_ObjectToWorld._m03_m13_m23,float3(.713,1.37,.391)))*23.;
          float2 h=float2(i.uv.x*2.05+brett,i.uv.y*.78+brett*.37);h.y+=(WeltRausch(float2(h.x*.9,h.y*3.))-.5)*.10;
          float ring=WeltRausch(float2(h.x*.55,h.y*31.))*.65+WeltRausch(float2(h.x*1.3,h.y*83.))*.35;
          float faden=lerp(.5,WeltRausch(float2(h.x*7.,h.y*300.))*.55+WeltRausch(float2(h.x*19.,h.y*640.))*.45,fein);
          float riss=smoothstep(.80,.90,WeltRausch(float2(h.x*1.6+5.,h.y*64.)))*smoothstep(.45,.65,WeltRausch(float2(h.x*2.3,h.y*5.+9.)));
          float wind=WeltRausch(float2(h.x*1.7,h.y*4.5+3.));
          base=_Dye.rgb*(.62+.62*smoothstep(.2,.8,ring))*(.72+.56*faden);
          base=lerp(base,dot(base,float3(.3,.59,.11))*float3(1.20,1.09,.96),.20+.42*wind)*(1.-.62*riss);
          hoehe=(faden*.0007+ring*.0005-riss*.0016)*fein;rau=.90;
          float2 dx=ddx(i.uv),dy=ddy(i.uv),e=max(_Kerbe_TexelSize.xy,.6*max(abs(dx),abs(dy)));
          float t=tex2D(_Kerbe,i.uv).r,weit=tex2Dbias(_Kerbe,float4(i.uv,0.,3.)).r;
          float2 g=float2(tex2D(_Kerbe,i.uv+float2(e.x,0.)).r-tex2D(_Kerbe,i.uv-float2(e.x,0.)).r,tex2D(_Kerbe,i.uv+float2(0.,e.y)).r-tex2D(_Kerbe,i.uv-float2(0.,e.y)).r)/(2.*e);
          float wetz=smoothstep(.30,.72,WeltRausch(i.q.xy*float2(13.,31.)+i.art.x*17.)*.6+WeltRausch(i.q.xy*float2(47.,120.))*.4);
          float russ=smoothstep(.03,.34,t)*(.80+.20*wetz);
          base*=1.-.22*saturate(weit*1.6)*(1.-russ);
          base=lerp(base,base*float3(.085,.07,.06),russ);
          grube=smoothstep(.1,1.,t);rau=lerp(rau,.95,russ);kerbzug=-_Kerbtiefe*float2(dot(g,dx),dot(g,dy));
        }
     }else if(_Art<1.5){
        float f=WeltRausch(i.q.xy*46.+i.q.z*31.)*.6+WeltRausch(i.q.xy*13.+i.q.zx*17.)*.4;
        float rost=smoothstep(.52,.80,f);
        base=lerp(base*1.7,float3(.17,.065,.026),rost*.62);metal=.82-.7*rost;rau=.46+.34*rost;hoehe=f*.0013*fein;
     }else if(_Art<2.5){
        float2 w=i.q.xy*620.+i.q.z*410.;
        float weich=1.-smoothstep(1.5,5.,d);
        float gewebe=.5+.25*(sin(w.x)+sin(w.y));
        float falten=WeltRausch(i.q.xy*float2(6.,17.)+i.q.z*11.);
        base*=1.2*(.72+.36*falten)*lerp(1.,.82+.36*gewebe,weich);hoehe=falten*.006*fein;rau=.93;
     }else{
        float f=WeltRausch(i.q.xy*38.+i.q.z*29.)*.5+WeltRausch(i.q.xy*9.+i.q.zx*7.)*.5;
        base*=.75+.6*f;hoehe=f*.003*fein;rau=.88;
     }
     float nass=saturate(_Schauer.x)*smoothstep(-.2,.7,N.y);
     base*=1.-.34*nass;rau=lerp(rau,.34,nass*.7);
     float3 p1=ddx(i.P),p2=ddy(i.P),a=cross(p2,N),b=cross(N,p1);float det=dot(p1,a);
     float3 spur=(a*(ddx(hoehe)+kerbzug.x)+b*(ddy(hoehe)+kerbzug.y))*sign(det)/max(1.e-9,abs(det));
     float3 n=normalize(N-clamp(spur,-.45-grube*.5,.45+grube*.5));
     DachSchnee(i.P,N,base,n,rau,metal);
     float schatten=SHADOW_ATTENUATION(i);
     float ao=(.72+.28*saturate(.5+.5*N.y))*(1.-.35*grube);
     float3 col=WeltLicht(base,i.P,N,n,V,rau,metal,ao,schatten,1.);
     return float4(max(0.,WeltDunst(col,i.P,V,1.)),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
