Shader "Aschflut/Bronze"{
 SubShader {
 Tags{"Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   struct Eingabe { float4 v:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL; };
   struct Wert {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;float3 L:TEXCOORD2;float glanz:TEXCOORD3;};
   float4 _Kohlen;
   float4 _Point[24];
   float _Clock;
   Wert vs(Eingabe i){Wert o;o.pos=UnityObjectToClipPos(i.v);o.n=UnityObjectToWorldNormal(i.n);
    o.p=mul(unity_ObjectToWorld,i.v).xyz;o.glanz=i.uv.x;o.L=i.v.xyz;return o;}
   float R(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
   float N(float2 p){
     float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(R(a),R(a+float2(1,0)),f.x),lerp(R(a+float2(0,1)),R(a+1),f.x),f.y);
   }
   float4 ps(Wert o):SV_Target{
      float3 n=normalize(o.n),v=normalize(_WorldSpaceCameraPos-o.p);
      n=faceforward(n,-v,n);
      float3 x=o.L;
      float gold=saturate(o.glanz);
      float theta=atan2(x.z,x.x);
      float motif=1.-smoothstep(.0,.002,abs(x.y+.085+.007*cos(theta*24.)));
      gold=lerp(gold,1.,motif);
      float fleck=N(32.*x.xz+16.*x.y+N(168.*x.xz+33.*x.y));
      float fine=N(x.xy*535.+x.z*114.);
      float3 base=lerp(float3(.061,.039,.036),float3(.537,.243,.071),gold);
      base=lerp(base,float3(.042,.103,.079),smoothstep(.74,.9,fleck)*.68);
      float3 p=_Point[4].xyz-o.p;
      float3 d=reflect(-v,n);
      float3 env=lerp(float3(.085,.061,.075),float3(.428,.312,.176),n.y*.5+.5);
      float3 c=base*(env+pow(saturate(1.-dot(n,v)),4.)*.52)*(.69+fine*.21+fleck*.31);
      c+=base*float3(1.,.794,.49)*pow(saturate(dot(d,normalize(float3(-.741,.847,-.61)))),69.)*4.74;
      c+=base*(.027+.027*gold)*_Kohlen.w*(saturate(dot(n,normalize(p)))+pow(saturate(dot(d,normalize(p))),46.)*1.871)*float3(1.37,.717,.325)/(.011+dot(p,p));
      float heat=N(x.xz*74.+fleck*.91);
      float coal=smoothstep(.03,.33,1.-smoothstep(.03,.42,abs(heat-.46)*4.11));
      c=lerp(c,float3(1.,.175,.012)*(.032+_Kohlen.w*(.14+.371*heat+coal*2.7+.072*sin(fleck*15.+_Clock*7.))),smoothstep(1.1,1.98,o.glanz));
      return float4(c,1.);
   }
   ENDCG
 }
}
}