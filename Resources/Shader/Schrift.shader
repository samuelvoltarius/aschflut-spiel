Shader "Aschflut/Schrift" {
 Properties { _MainTex("Atlas",2D)="white"{} _Font("Schrift",Float)=0 }
 SubShader {
  Pass {
   ZWrite Off ZTest Always Cull Off Fog { Mode Off }
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Font;float4 _Extra;
   struct V {float4 p:POSITION;float4 c:COLOR;float2 u:TEXCOORD0;};
   struct O {float4 p:SV_POSITION;float4 c:COLOR;float2 u:TEXCOORD0;};
   O vs(V v){O o;o.p=UnityObjectToClipPos(v.p);o.u=v.u;o.c=v.c;o.c.rgb=GammaToLinearSpace(o.c.rgb);return o;}
   float4 ps(O i):SV_Target {
     float4 t=tex2D(_MainTex,i.u);
     if(_Font<1.5)return i.c*float4(lerp(t.rgb,1.,_Font),t.a);
     float2 q=i.u*2-1;
     float rr=dot(q,q),h=sqrt(saturate(1-rr));
     float edge=saturate((1-rr)/max(.002,fwidth(rr))+.5);
     if(_Font>2.5)return float4(tex2D(_MainTex,_Extra.xy+i.u*_Extra.zw).rgb,edge);
     float a=_Extra.y;
     float amp=.035*saturate(_Extra.x*9)*saturate((1-_Extra.x)*9);
     float sep=2*_Extra.x-1-q.y+amp*(sin(q.x*6+a*2.7)+.4*sin(q.x*11-a*4.2));
     float3 n=float3(q,h);
     float band=exp2(-abs(sep)*96)*saturate(amp*100);
     float swirl=.038*sin(q.x*14.+sin(7.*q.y+1.6*a)+h*9-a)*sin(q.y*13.+a);
     float light=dot(n,normalize(float3(-.2,-.53,.84)));
     float3 fluid=i.c.rgb*(.074+.89*pow(saturate(light),1.6)+swirl+.68*band);
     float3 col=lerp(float3(.003,.004,.009)*(1+2*h),fluid,smoothstep(-.02,.022,sep));
     float3 ref=normalize(float3(-.42,.61,.77));
     float sun=pow(saturate(dot(n,ref)),54);
     float rim=pow(1-h,3);
     col+=float3(.98,.85,.67)*(rim*.39+.48*sun+.17*pow(saturate(dot(n,ref)),11));
     col+=float3(1,.82,.59)*.21*exp2(-105*abs(q.y-.63+.61*q.x*q.x))*saturate(-1.5*q.x);
     col+=i.c.rgb*.78*exp2(-37*abs(length(q)-.81))*saturate(-1.36*q.y);
     return float4(col,edge);
   }
   ENDCG
  }
 }
 Fallback Off
}
