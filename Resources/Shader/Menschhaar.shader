Shader "Aschflut/Menschhaar" {
 // Haarkarten: erst der dichte Kern mit Tiefe, dann die weichen Ränder darüber. Der Ton je Strähne steht in uv1.x (0..1 = 0..1,12).
 Properties {_Karte("Farbe",2D)="white"{} [Normal]_Relief("Relief",2D)="bump"{} _Farbe("Tönung",Color)=(1,1,1,1)}
 SubShader {
  Tags{"Queue"="Geometry+40" "RenderType"="TransparentCutout" "DisableBatching"="True"} Cull Off
  CGINCLUDE
   #include "Mensch.cginc"
   #ifndef UNITY_PASS_SHADOWCASTER // im Schattendurchgang gibt es SHADOW_COORDS nicht
   #include "AutoLight.cginc"
   struct Pixel {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float3 uv:TEXCOORD2;SHADOW_COORDS(3)};
   Pixel vs(Punkt v){
    Pixel o;o.P=mul(unity_ObjectToWorld,v.vertex).xyz;o.N=UnityObjectToWorldNormal(v.normal);Formfeld(o.P,o.N,1,false,false,FORM_TEILE);
    o.uv=float3(v.uv,v.strang.x);o.pos=mul(UNITY_MATRIX_VP,float4(o.P,1));TRANSFER_SHADOW(o);return o;
   }
   float4 Haarfarbe(Pixel i,float a){
    float3 V=normalize(_WorldSpaceCameraPos-i.P),N=normalize(i.N);N*=dot(N,V)<-.01?-1:1;
    float3 c=tex2D(_Karte,i.uv.xy).rgb*_Farbe.rgb*(i.uv.z*1.12);float3 n=MRelief(N,i.P,i.uv.xy,tex2D(_Relief,i.uv.xy).rg*2.-1.);
    return float4(max(0.,MLicht(i.P,N,n,V,c,.62,0,.35,.9,SHADOW_ATTENUATION(i))),a);
   }
   #endif
  ENDCG
  Pass {
   Tags{"LightMode"="ForwardBase"} ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   float4 ps(Pixel i):SV_Target{float a=tex2D(_Karte,i.uv.xy).a;clip(a-.62);return Haarfarbe(i,1);}
   ENDCG
  }
  Pass {
   Tags{"LightMode"="ForwardBase"} ZWrite Off ZTest Less Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   float4 ps(Pixel i):SV_Target{float a=tex2D(_Karte,i.uv.xy).a;clip(a-.04);clip(.62-a);return Haarfarbe(i,a);}
   ENDCG
  }
  Pass {
   Tags{"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vsS
   #pragma fragment psS
   #pragma multi_compile_shadowcaster
   struct Schatten{V2F_SHADOW_CASTER;float2 uv:TEXCOORD1;};
   Schatten vsS(appdata_base v){Schatten o;o.uv=v.texcoord.xy;if(_Form>.5){float3 P=mul(unity_ObjectToWorld,v.vertex).xyz,N=UnityObjectToWorldNormal(v.normal);Formfeld(P,N,1,false,false,FORM_TEILE);v.vertex=mul(unity_WorldToObject,float4(P,1));}TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;}
   float4 psS(Schatten i):SV_Target{clip(tex2D(_Karte,i.uv).a-.5);SHADOW_CASTER_FRAGMENT(i)}
   ENDCG
  }
 }
 Fallback Off
}
