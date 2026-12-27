Shader "Aschflut/Flaum" {
 SubShader {
  Tags {"RenderType"="Transparent" "Queue"="Transparent"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZTest LEqual ZWrite Off ColorMask RGB
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   #include "Formfeld.cginc"
   float3 Geformt(float3 p){float3 n=0;Formfeld(p,n,0,false,false,2);return p;}
   StructuredBuffer<float3> _Fasern;
   float4x4 _Sitz;
   int _Knoten;
   float4 _Mimik[5];
   float _Deckung,_Anteil,_Diagnose,_Studie;
   struct Pix {
     float4 pos:SV_POSITION;
     float4 c:COLOR0;
     float rand:TEXCOORD0;
   };
   Pix vs(uint vert:SV_VertexID,uint id:SV_InstanceID){
     uint start=id*(21+_Knoten);
     uint v=vert%6;
     uint ix=(vert/6)*2+(v<3?v:(v==3?1:(v==4?3:2)));
     uint basis=start+1+_Knoten;
     float3 delta=0;
     [unroll]for(uint k=0;k<5;k++){
       float4 q=_Mimik[k];
       uint m=basis+4*k;
       delta+=_Fasern[m]*q.x+_Fasern[m+1]*q.y+_Fasern[m+2]*q.z+_Fasern[m+3]*q.w;
     }
     float3 a=_Fasern[start+1+ix]+delta;
     float3 b=_Fasern[start+1+(ix^1u)]+delta;
     float4 x=mul(UNITY_MATRIX_VP,float4(Geformt(mul(_Sitz,float4(a,1)).xyz),1));
     float4 y=mul(UNITY_MATRIX_VP,float4(Geformt(mul(_Sitz,float4(b,1)).xyz),1));
     float2 h=(x.xy/x.w-y.xy/y.w)*_ScreenParams.xy*.25;
     float span=length(h),radius=max(span,.477);
     x.xy+=h*(radius/max(.00001,span)-1.)*2*x.w/_ScreenParams.xy;
     Pix o;
     o.pos=x;
     o.c=float4(_Fasern[start],_Deckung*_Anteil*span/radius);
     o.rand=ix%2?1:-1;
     return o;
   }
   float4 ps(Pix i):SV_Target {
     if(_Diagnose>.5||_Studie>.5)discard;
     // Bei Härchen unter einem Bildpunkt Breite läuft rand mit Kantenglättung weit über 1 hinaus. Unbegrenzt wurde die
     // Deckung stark negativ und vervielfachte die Haut darunter: türkise und orange Lichtflecken im Gesicht.
     return float4(i.c.rgb,saturate(i.c.a*(1.15-.41*min(1.,i.rand*i.rand))));
   }
   ENDCG
  }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZTest LEqual ZWrite Off ColorMask RGB
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   #include "Formfeld.cginc"
   float3 Geformt(float3 p){float3 n=0;Formfeld(p,n,0,false,false,2);return p;}
   StructuredBuffer<float4> _Pfad;
   float4x4 _Sitz;
   int _Knoten;
   float4 _Lid;
   float _Diagnose,_Studie;
   struct Pix {
     float4 pos:SV_POSITION;
     float3 a:TEXCOORD0;
   };
   float4 kraft(uint k){
     float4 p=_Pfad[k];
     p.xyz+=_Pfad[k+1].xyz*_Lid.x+_Pfad[k+2].xyz*_Lid.y;
     return p;
   }
   Pix vs(uint vert:SV_VertexID,uint id:SV_InstanceID){
     uint v=vert%6;
     uint ix=(vert/6)*2+(v<3?v:(v==3?1:(v==4?3:2)));
     uint j=ix/2;
     uint k=3*(id*_Knoten+j);
     float4 src=kraft(k);
     float3 tangent=kraft(j+1u==(uint)_Knoten?k:k+3).xyz-kraft(j==0?k:k-3).xyz;
     float4 x=mul(UNITY_MATRIX_VP,float4(Geformt(mul(_Sitz,float4(src.xyz,1)).xyz),1));
     float4 t=mul(UNITY_MATRIX_VP,mul(_Sitz,float4(tangent,0)));
     float2 h=(t.xy-t.w*(x.xy/x.w))*_ScreenParams.xy;
     float2 side=float2(-h.y,h.x)*rsqrt(max(1.e-12,dot(h,h)));
     float span=src.w*abs(UNITY_MATRIX_P[1][1])*_ScreenParams.y*.5*_Lid.z/x.w;
     float radius=sqrt(span*span+.324);
     float edge=ix%2?1:-1;
     x.xy+=side*edge*radius*2*x.w/_ScreenParams.xy;
     Pix o;
     o.pos=x;
     o.a=float3(saturate(span/radius*1.277),edge,_Pfad[k+2].w);
     return o;
   }
   float4 ps(Pix i):SV_Target {
     if(_Diagnose>.5||_Studie>.5)discard;
     float weight=(1.-smoothstep(.59,1.08,abs(i.a.y)));
     return float4(float3(.011,.0056,.0056)*(.772+.291*i.a.z),saturate(weight*i.a.x));
   }
   ENDCG
  }
 }
}
