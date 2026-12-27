Shader "Aschflut/Mensch" {
 Properties {
  _Karte("Farbe",2D)="white"{} [Normal]_Relief("Relief",2D)="bump"{} _Maske("Maske",2D)="white"{} _Fein("Fein",2D)="gray"{}
  _Farbe("Tönung",Color)=(1,1,1,1) _FeinKachel("Kachelung",Float)=0 _Haut("Haut",Float)=0 _Glatt("Glätte ohne Maske",Float)=-1 _Auge("Auge",Float)=0
 }
 SubShader {
  Tags{"Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True"} Cull Off
  Pass {
   Tags{"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_local __ ASCH_DXR
   #pragma require inlineraytracing : ASCH_DXR
   #include "Mensch.cginc"
   #include "AutoLight.cginc"
   struct Pixel {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float2 uv:TEXCOORD2;SHADOW_COORDS(3)};
   Pixel vs(Punkt v){
    Pixel o;o.P=mul(unity_ObjectToWorld,v.vertex).xyz;o.N=UnityObjectToWorldNormal(v.normal);Formfeld(o.P,o.N,0,true,_Auge>.5,FORM_TEILE);
    o.uv=v.uv;o.pos=mul(UNITY_MATRIX_VP,float4(o.P,1));TRANSFER_SHADOW(o);return o;
   }
   float4 ps(Pixel i):SV_Target {
    float3 V=normalize(_WorldSpaceCameraPos-i.P),N=normalize(i.N);N*=dot(N,V)<-.01?-1:1;
    float3 c=tex2D(_Karte,i.uv).rgb*_Farbe.rgb;float4 m=tex2D(_Maske,i.uv);float2 t=tex2D(_Relief,i.uv).rg*2.-1.;
    float r=1.-(_Glatt>=0.?_Glatt:m.a),metal=_Glatt>=0.?0.:m.r,ao=_Glatt>=0.?1.:m.g;
    if(_FeinKachel>.5){float4 f=tex2D(_Fein,i.uv*_FeinKachel);t+=(f.ag*2.-1.)*.9;c*=lerp(1.,f.r*2.,.55);r=saturate(r-(f.b-.5)*.35);}
    float3 n=MRelief(N,i.P,i.uv,t);
    return float4(max(0.,MLicht(i.P,N,n,V,c,clamp(r,.08,.98),metal,_Haut,ao,SHADOW_ATTENUATION(i))),1);
   }
   ENDCG
  }
  Pass {
   Tags{"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   #include "Formfeld.cginc"
   struct Schatten{V2F_SHADOW_CASTER;};
   Schatten vs(appdata_base v){Schatten o;if(_Form>.5){float3 P=mul(unity_ObjectToWorld,v.vertex).xyz,N=UnityObjectToWorldNormal(v.normal);Formfeld(P,N);v.vertex=mul(unity_WorldToObject,float4(P,1));}TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;}
   float4 ps(Schatten i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
   ENDCG
  }
 }
 Fallback Off
}
