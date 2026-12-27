Shader "Aschflut/Kartendruck" {
 Properties {_MainTex("Relief",2D)="black"{}}
 SubShader {
 Cull Off ZTest Always ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment druck
 #pragma target 4.5
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Meer;
 float4 _MainTex_TexelSize;
 float korn(float2 s){return frac(52.982*frac(dot(floor(s),float2(.06711056,.00583715))));}
 float4 druck(v2f_img i):SV_Target {
    float2 u=i.uv;
    float2 px=abs(_MainTex_TexelSize.xy);
    float4 a=tex2D(_MainTex,u);
    float2 p=u/px;
    float g=korn(p),g2=korn(p*.45+.22);
    float4 hi=a,lo=a;
    float d=0;
    [unroll]for(int j=0;j<8;j++){
       float t=j*.785398;float2 v=float2(cos(t),sin(t));
       float4 b=tex2D(_MainTex,u+px*v*1.6);
       hi=max(hi,b);lo=min(lo,b);
       float4 c=tex2D(_MainTex,u+px*v*9.);
       d+=saturate((c.z-a.z)*.73)*c.w;
    }
    float oc=1.-.094*d;
    float edge=saturate((hi.z-lo.z)*.66+dot(hi.xy-lo.xy,float2(.67,.67))+(hi.w-lo.w)*.71);
    float sun=saturate(dot(a.xy-.5,float2(-1.36,1.26))+.57);
    float ink=.12+.34*sun+.475*smoothstep(-1.,5.,a.z);
    float hatch=saturate(1.59*sin(.73*p.x+.47*p.y+.45*g));
    float3 ochre=lerp(float3(.41,.241,.096),float3(.416,.35,.177),_Meer);
    float3 deep=lerp(float3(.024,.012,.017),float3(.005,.026,.037),_Meer);
    float3 pigment=lerp(deep,ochre,ink*ink*oc*oc*(a.w+.023)*(.889+.136*hatch));
    pigment=lerp(pigment,ochre*(.074+sun*.4)*oc,edge*.76);
    pigment+=ochre*(.28*edge*edge*smoothstep(.03,1.,a.z));
    float wave=sin(p.y*.322+sin(p.x*.037)*1.78+sin(p.y*.071+p.x*.027));
    float water=saturate(.37+.72*wave)*smoothstep(.387,.981,sin(.023*p.x)*sin(.017*p.y+.44));
    float3 empty=deep*(.52+.49*water*_Meer);
    float alpha=a.w<.01?.29:.92;
    float3 c=a.w<.01?empty:pigment;
    c*=(.88+.20*g+.092*g2);
    return float4(c,alpha);
 }
 ENDCG
 }
 }
 Fallback Off
}