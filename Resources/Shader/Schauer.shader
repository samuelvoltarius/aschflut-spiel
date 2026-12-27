Shader "Aschflut/Schauer"{
SubShader {
 Tags{"Queue"="Transparent+41" "DisableBatching"="True" "RenderType"="Transparent"}
 Pass {
   Blend One OneMinusSrcAlpha Cull Off ZWrite Off
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   struct Eingabe { float4 v:POSITION;float4 uv:TEXCOORD0;float4 c:COLOR; };
   struct Wert {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float4 c:TEXCOORD1;};
   Wert vs(Eingabe i){Wert o;o.pos=UnityObjectToClipPos(i.v);o.uv=i.uv;o.c=i.c;return o;}
   float R(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
   float N(float2 p){
     float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(R(a),R(a+float2(1,0)),f.x),lerp(R(a+float2(0,1)),R(a+1),f.x),f.y);
   }
   float4 ps(Wert o):SV_Target{
      float2 p=o.uv.xy;float k=o.uv.z,d=o.uv.w;
      float r=dot(p,p);float3 c=o.c.rgb;float a=o.c.a;
      if(k<.5){
        float w=exp2(-4.1*p.x*p.x);
        a*=w*(1.-p.y*p.y);
        float t=frac(d*21.);
        c=lerp(c,float3(1.,.794,.49),t*t*.69);
        c*=.77+1.94*exp2(-27*(p.y-d+.53)*(p.y-d+.53));
      }else if(k>1.5&&k<2.5){
        float z=sqrt(r);
        float width=clamp(fwidth(z)*.716,.029,.21);
        a*=.398*(1.-smoothstep(.0,width,abs(z-.759)))+.052*saturate(1-r);
      }else if(k>2.5&&k<3.5){
        float q=N(p*3.+d*4.3);
        float n=N(p*6.4+q-float2(d*4,d*7));
        a*=pow(saturate(1.-r),1.87)*(.22+.85*q)*(.25+.89*n);
      }else if(k>3.5&&k<4.5){
        float2 offset=float2(sin(d*51.),cos(d*84.));
        float n=N(p*3.61+offset*7.);
        a*=saturate(1.-r)*(.67+.492*exp2(-6.*r))*smoothstep(.046,.467,.867+n*.47-r);
      }else{
        float2 h=p+float2(.21,.32);
        float rim=saturate(1.-5.*abs(r-.522));
        float w=exp2(-17.*dot(h,h));
        c=c*(.194+.95*rim+.684*exp2(-5*r))+w*float3(3.21,3.54,4.22);
        a*=(1.-smoothstep(.44,1.,r))*(.36+.55*rim+.62*w);
      }
      a=saturate(a);return float4(c*a,.57*a);
   }
   ENDCG
 }
}
}