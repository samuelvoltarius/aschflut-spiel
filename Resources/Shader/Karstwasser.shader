Shader "Aschflut/Karstwasser" {
 // Stilles Wasser im Berg: dunkel und klar, mit feinen Ringen und dem Widerschein der Feuer.
 Properties { _Color("Wasser",Color)=(.1,.3,.35,.55) }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #pragma target 4.5
   #include "Weltlicht.cginc"
   float4 _Color;
   struct O {float4 pos:SV_POSITION;float3 P:TEXCOORD0;};
   O vs(float4 v:POSITION){O o;o.pos=UnityObjectToClipPos(v);o.P=mul(unity_ObjectToWorld,v).xyz;return o;}
   float2 ringe(float2 p){
     float2 s=0.;
     [unroll] for(int k=0;k<2;k++){
        float2 q=p*(.55+.37*k)+k*7.3,z=floor(q),f=frac(q)-.5;
        float t=frac(_Clock*.23+WeltHash(z)),r=length(f);
        s+=f/max(r,.02)*sin((r-t*.5)*46.)*exp(-abs(r-t*.5)*24.)*(1.-t)*smoothstep(.5,.4,r);
     }
     return s;
   }
   float4 ps(O i):SV_Target {
     float3 V=normalize(_WorldSpaceCameraPos-i.P);float2 p=i.P.xz;
     float e=.05;float2 q=p*2.3+_Clock*float2(.05,.035);
     float h=WeltRausch(q);
     float2 g=float2(WeltRausch(q+float2(e,0))-h,WeltRausch(q+float2(0,e))-h)/e;
     float3 n=normalize(float3(-g.x*.035+ringe(p).x*.10,1.,-g.y*.035+ringe(p).y*.10));
     float f=.03+.97*pow(1.-saturate(dot(n,V)),5.);
     float3 r=reflect(-V,n);
     float3 col=_Color.rgb*_Color.rgb*(_TopLight*.55+.02)+f*_TopLight*.45*saturate(.3+r.y);
     [loop] for(int j=0;j<_Amount;j++){
        float3 l=_Point[j].xyz-i.P;float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w);
        if(cut<=0.)continue;
        float3 L=l*rsqrt(max(d2,.0001));float a=cut*cut/(.45+d2);
        col+=_Power[j].rgb*a*(_Color.rgb*.05*saturate(L.y)+(.05+f)*pow(saturate(dot(r,L)),180.)*7.);
     }
     return float4(max(0.,col),saturate(_Color.a*.85+f));
   }
   ENDCG
  }
 }
 Fallback Off
}
