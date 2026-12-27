Shader "Aschflut/Ding" {
 // Eigene Modelle aus Modelle/: Farbe, Relief und Werk (R Verdeckung, G Rauheit, B Metall, A Glut) je Ding und Stufe.
 // _Fein: Maserung, Korn und Schindelfasern aus der Nähe. uv1 = Lage im Bauteil in Metern (x längs der Faser), Stoffart 1 Holz 2 Stein 3 Putz 4 Dach.
 Properties { _Farbe("Farbe",2D)="grey"{} _Relief("Relief",2D)="bump"{} _Werk("Werk",2D)="white"{} _Fein("Feinheit",Float)=0 _Draussen("Wetter",Float)=1 _Glutfarbe("Glut",Vector)=(1.6,1.6,1.6,0) _Metallton("Metallton",Vector)=(1,1,1,1) _Metallwerte("Metall: Rauheit dazu, Umgebung, Sonne, Relief",Vector)=(0,1,1,1) }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma target 4.5
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   #include "Weltlicht.cginc"
   #include "Bodenwetter.cginc"
   #include "Dachschnee.cginc"
   #include "Abnutzung.cginc"
   sampler2D _Farbe,_Relief,_Werk;float _Fein,_Draussen;float4 _Glutfarbe;float4 _Metallton,_Metallwerte;float4 _DingWerte;   // Spiegelung, Glut, Feinheit, Innenlicht (setzt Dinge.cs)
   // Was blankes Metall ringsum sieht: Himmel, heller warmer Horizont, dunkler Boden, Schein um die Sonne.
   float3 Umgebung(float3 r,float rau){
     float h=r.y/lerp(.16,.5,rau);
     float3 e=lerp(_BottomLight*.8,_TopLight*1.35,smoothstep(-.35,.55,r.y))+(_TopLight*.55+_LightColor0.rgb*float3(.20,.155,.10))*exp(-h*h);
     return e+_LightColor0.rgb*.30*pow(saturate(.5+.5*dot(r,normalize(_WorldSpaceLightPos0.xyz))),lerp(24.,5.,rau));
   }
   struct V {float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float3 lage:TEXCOORD1;};
   struct O {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float4 T:TEXCOORD2;float2 uv:TEXCOORD3;float3 lage:TEXCOORD4;float3 q:TEXCOORD6;SHADOW_COORDS(5)};
   O vs(V v){
     O o;o.pos=UnityObjectToClipPos(v.vertex);o.P=mul(unity_ObjectToWorld,v.vertex).xyz;o.N=UnityObjectToWorldNormal(v.normal);
     o.T=float4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);o.uv=v.uv;o.lage=v.lage;o.q=v.vertex.xyz;
     TRANSFER_SHADOW(o);return o;
   }
   float4 ps(O i):SV_Target {
     UNITY_APPLY_DITHER_CROSSFADE(i.pos.xy);
     float3 V=normalize(_WorldSpaceCameraPos-i.P),N=normalize(i.N),T=normalize(i.T.xyz-N*dot(i.T.xyz,N)),B=cross(N,T)*i.T.w;
     float4 w=tex2D(_Werk,i.uv);float3 r=UnpackNormal(tex2D(_Relief,i.uv));r.xy*=lerp(1.,_Metallwerte.w,w.b);
     float3 n=normalize(T*r.x+B*r.y+N*r.z),base=tex2D(_Farbe,i.uv).rgb*lerp(1.,_Metallton.rgb,w.b);
     float ao=w.r,rau=min(1.,max(.07,w.g)+_Metallwerte.x*w.b),metal=w.b,d=length(_WorldSpaceCameraPos-i.P);
     float nah=_Fein*(1.-smoothstep(3.5,11.,d));
     float3 p1=ddx(i.P),p2=ddy(i.P);float2 q=i.lage.xy;float pix=max(length(fwidth(q)),1e-6);
     [branch] if(nah>.01&&i.lage.z>.5){
        float h,k;
        if(i.lage.z<1.5||i.lage.z>3.5){   // Fasern, einzelne dunkle Risse
           float a=WeltRausch(q*float2(7.,210.)),b=WeltRausch(q*float2(21.,560.)+3.7),c=WeltRausch(q*float2(2.6,64.)+9.1);
           float riss=smoothstep(.30,.20,c);k=.55*a+.3*b*saturate(1.-pix*300.)+.15-.55*riss;h=k*.0016;
        }else if(i.lage.z<2.5){float a=WeltRausch(q*52.+i.lage.z),b=WeltRausch(q*151.),c=WeltRausch(q*17.);k=.4*a+.25*b*saturate(1.-pix*90.)+.35*c;h=k*.0042;}
        else {float a=WeltRausch(q*float2(38.,55.)),b=WeltRausch(q*190.),c=WeltRausch(q*float2(6.,11.));k=.35*a+.3*b*saturate(1.-pix*110.)+.35*c;h=k*.0020;}
        nah*=saturate(1.-pix*45.);
        base*=lerp(1.,lerp(1.,.62+.76*k,_DingWerte.z),nah);rau=saturate(rau+(.5-k)*.18*nah);
        float3 a=cross(p2,N),b=cross(N,p1);float det=dot(p1,a);
        n=normalize(n-clamp((a*ddx(h)+b*ddy(h))*sign(det)/max(1e-9,abs(det)),-.5,.5)*nah*_DingWerte.z);
     }
     Abnutzung(i.P,N,n,base,rau,metal);
     float nass=_Draussen*saturate(_Schauer.x)*smoothstep(-.2,.7,N.y);
     [branch] if(nass>.01)nass*=DachFrei(i.P,.30);
     base*=1.-.34*nass*(1.-metal);rau=lerp(rau,min(rau,.32),nass*.75);
     if(_Draussen>.5)DachSchnee(i.P,N,base,n,rau,metal);
     // Im Haus kommt der Himmel nur durch Tür und Fenster.
     float3 innen=smoothstep(float3(2.02,2.80,2.12),float3(1.94,2.60,2.04),abs(i.q));
     float offen=1.-_Fein*(1.-_DingWerte.w)*innen.x*innen.y*innen.z,schatten=SHADOW_ATTENUATION(i);
     float3 col=WeltLicht(base,i.P,N,n,V,rau,metal,ao,schatten,offen);
     [branch] if(_Metallwerte.z<1.)col-=metal*(1.-_Metallwerte.z)*WeltBrdf(V,n,normalize(_WorldSpaceLightPos0.xyz),base,metal,rau)*_LightColor0.rgb*lerp(.06,1.,schatten)*lerp(.6,1.,ao);
     col+=metal*base*Umgebung(reflect(-V,n),rau)*(1.-.45*rau)*lerp(.35,1.,ao)*lerp(.6,1.,schatten)*offen*_DingWerte.x*_Metallwerte.y;
     col+=tex2D(_Farbe,i.uv).rgb*w.a*_Glutfarbe.rgb*_DingWerte.y;
     return float4(max(0.,WeltDunst(col,i.P,V,1.)),1);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma target 4.5
   #pragma multi_compile_shadowcaster
   #pragma multi_compile _ LOD_FADE_CROSSFADE
   #include "UnityCG.cginc"
   struct O {V2F_SHADOW_CASTER;};
   O vs(appdata_base v){O o;TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;}
   float4 ps(O i):SV_Target {
    #ifdef LOD_FADE_CROSSFADE
    UNITY_APPLY_DITHER_CROSSFADE(i.pos.xy);
    #endif
    SHADOW_CASTER_FRAGMENT(i)
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}
