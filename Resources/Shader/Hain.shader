Shader "Aschflut/Hain" {
 Properties {
  [NoScaleOffset] _Kronen("Baumgrenze",2D)="white"{}
  _Ferne("Ferne",Float)=0
  _Rinde("Rinde",Float)=0
  [NoScaleOffset] _Borke("Borke",2D)="gray"{}
  [NoScaleOffset] _BorkeN("Borkenrelief",2D)="bump"{}
 }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True" }
 Cull Off
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Brise.cginc"
 #include "Dunst.cginc"
 float _ReitKameraFrei;
 #include "Herbstrand.cginc"
 #include "Bodenwetter.cginc"
 sampler2D _Kronen,_Borke,_BorkeN;
 float _Ferne,_Rinde,_Gewitter,_Findling;
 struct In {float4 vertex:POSITION;float3 normal:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 float3 HainPunkt(In v){
   float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
   if(_Ferne>.5){
     float3 center=unity_ObjectToWorld._m03_m13_m23;
     float2 right=normalize(_WorldSpaceCameraPos.zx-center.zx)*float2(-1,1);
     float s=length(unity_ObjectToWorld._m00_m10_m20);
     p.xz=center.xz+right*v.vertex.x*s;
     p.xz+=BruchKrone(center+float3(0,4,0),.43)*saturate(.52*v.vertex.y);
   }else if(v.c.a>0){
     p.xz+=BruchKrone(p,v.c.a);
     if(dot(p.xz-_WorldSpaceCameraPos.xz,p.xz-_WorldSpaceCameraPos.xz)<256.){
        float2 touch=BruchAst(p)*min(1.02,2.38*v.c.a);
        p.xz+=touch;p.y-=.271*length(touch);
     }
   }
   return p;
 }
 ENDCG
 Pass {
 Tags {"LightMode"="ForwardBase"}
 AlphaToMask On
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #pragma multi_compile_instancing
 #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 float3 _BottomLight,_TopLight,_FogWater;
 float4 _Point[24],_Power[24];int _Amount;
 struct Out {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;float2 uv:TEXCOORD2;float4 c:TEXCOORD3;SHADOW_COORDS(4) float2 lod:TEXCOORD5;};
 Out vs(In v){
   UNITY_SETUP_INSTANCE_ID(v);
   Out o;
   o.P=HainPunkt(v);
   o.pos=mul(UNITY_MATRIX_VP,float4(o.P,1));
   o.N=UnityObjectToWorldNormal(v.normal);
   o.uv=v.uv;o.c=float4(v.c.rgb*v.c.rgb,v.c.a);
   // Findlinge wurden bei der Erstellung bereits vor der gemeinsamen
   // Vertexkodierung wurzelkodiert. Einmal zusätzlich dekodieren.
   o.c.rgb=lerp(o.c.rgb,o.c.rgb*o.c.rgb*float3(.56,.53,.48),_Findling);
   float variation=frac(dot(unity_ObjectToWorld._m03_m23,float2(.45928,.81613)));
   o.c.rgb*=lerp(float3(.651,.819,.762),float3(1.21,1.016,.983),variation);
   o.lod=BruchSpanne(BruchGewichte(),_LodStufe);
   TRANSFER_SHADOW(o);return o;
 }
  float nadel(float3 p){
   p=frac(p*float3(.1031,.1030,.0973));
   p+=dot(p,p.yzx+33.33);
   return frac((p.x+p.y)*p.z);
 }
 float ader(float3 p){
   float3 a=floor(p),u=frac(p);
   u=u*u*(3.-2.*u);
   return lerp(lerp(lerp(nadel(a),nadel(a+float3(1,0,0)),u.x),lerp(nadel(a+float3(0,1,0)),nadel(a+float3(1,1,0)),u.x),u.y),
               lerp(lerp(nadel(a+float3(0,0,1)),nadel(a+float3(1,0,1)),u.x),lerp(nadel(a+float3(0,1,1)),nadel(a+float3(1,1,1)),u.x),u.y),u.z);
 }
float4 ps(Out i):SV_Target {
    clip(BruchDither(i.lod,i.pos.xy));
    // Fade geometry immediately around the riding lens only in the colour pass;
    // instanced trees still cast their ordinary shadows and remain solid.
    // Laub löst sich auch zu Fuß dicht vor der Linse auf: ein handgroßes Blatt in 30 cm Abstand
    // deckte sonst das halbe Bild ab.
    bool blatt=i.uv.x>=1.99&&_Rinde<.5&&_Ferne<.5;
    if(_ReitKameraFrei>.5||blatt){
       float sichtbar=blatt?smoothstep(1.5,3.0,distance(i.P,_WorldSpaceCameraPos)):smoothstep(.55,1.25,distance(i.P,_WorldSpaceCameraPos));
       float muster=frac(52.9829189*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
       clip(sichtbar-muster);
    }
    float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
    float d=distance(P,_WorldSpaceCameraPos);
    float3 n=normalize(i.N);
    if(_Findling>.5){
             // Gebrochene Schieferbänder in Weltkoordinaten, keine glatte Hülle.
      float grob=ader(P*2.15);
      float fein=ader(P*17.6);
      float korn=ader(P*97.);
      float frost=ader(P*float3(3.2,33.,4.7)+float3(0.,2.8*grob,0.));
      float a=abs(.467-frost);
      float riss=1.-smoothstep(.007,.039+min(.12,fwidth(a)),a);
      float struktur=lerp(.89+.15*frost-.31*riss,.945,smoothstep(12.,44.,d));
      float waerme=saturate(.34*grob+.56*fein+.10*korn);
      float3 schiefer=lerp(float3(.038,.046,.054),float3(.22,.186,.154),waerme);
      float3 felsfarbe=schiefer*(.43+.75*grob+.38*fein+.23*(korn-.5))*struktur;
      float feuchte=saturate(_Gewitter*.75+.38*(1.-n.y));
      float wachstum=smoothstep(.57,.775,.49*grob+.28*fein+.17*frost+.14*n.y+.055*korn+.06*feuchte);
      i.c.rgb=lerp(felsfarbe*min(float3(1.16,1.16,1.16),.78+i.c.rgb*1.6),float3(.093,.131,.035)*(.38+1.06*fein),wachstum);
      i.c.rgb*=1.-.24*feuchte;
      float dH=fein*.008+korn*.0024+frost*.0027;
      float3 du=ddx(P),dv=ddy(P);
      float3 U=cross(dv,n),Vg=cross(n,du);float D=dot(du,U);
      float3 gradient=(ddx(dH)*U+ddy(dH)*Vg)*sign(D);
      n=normalize(n-(.88-.76*smoothstep(4.,22.,d))*gradient/max(.0000001,abs(D)));
}
    float alpha=1.;
    if(i.uv.x>=1.99&&_Rinde<.5&&_Ferne<.5)i.c.rgb=Herbstrand(i.uv,i.c.rgb,d);
    // Stämme und Äste: die Netze tragen Rindenkoordinaten (u um den Ast, v entlang), dieselbe
    // Kachelung wie der Stammfuß aus Kammer. Die Eckfarbe bleibt der Grundton der Baumart.
    if(_Rinde>.5&&_Findling<.5){
       float nah=1.-smoothstep(16.,46.,d);
       float3 borke=tex2D(_Borke,i.uv).rgb;
       float hell=dot(borke,float3(.3,.59,.11));
       i.c.rgb*=lerp(1.,clamp(hell*7.4,.34,2.1),.35+.65*nah);
       i.c.rgb=lerp(i.c.rgb,i.c.rgb*float3(.74,.98,.62),nah*.55*smoothstep(.1,.75,n.y)*smoothstep(.05,.16,hell));
       float3 b=tex2D(_BorkeN,i.uv).xyz*2.-1.;
       float3 p1=ddx(P),p2=ddy(P);float2 x=ddx(i.uv),y=ddy(i.uv);
       float3 u=cross(p2,n),v=cross(n,p1);
       float3 T=u*x.x+v*y.x,B=u*x.y+v*y.y;
       float inv=rsqrt(max(1.e-14,max(dot(T,T),dot(B,B))));
       n=normalize(n*max(.2,b.z)+(T*b.x+B*b.y)*inv*1.15*nah);
    }
    if(_Ferne>.5){
       float4 atlas=tex2Dbias(_Kronen,float4(i.uv,0,-.27));
       clip(atlas.a-.273);
       i.c.rgb*=atlas.rgb*atlas.rgb;
       // Kronentafeln tragen keine Windgewichtung und verpassten deshalb die Abdunklung des Laubs:
       // ferne Tannen standen mintgrün hinter olivdunklen nahen. Dieselbe Regel, Grün zusätzlich gedämpft.
       float kl=dot(i.c.rgb,float3(.299,.587,.114));
       float gruen=saturate((i.c.g/max(.001,max(i.c.r,i.c.b))-1.04)*4.);
       i.c.rgb=lerp(i.c.rgb,kl.xxx,.11)*(.747-.281*smoothstep(.15,.43,kl))*lerp(1.,float3(.94,.74,.66),gruen);
       alpha=saturate((atlas.a-.24)*2.38);
       n=normalize(float3(V.x,.71,V.z));
    }
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float s=SHADOW_ATTENUATION(i);
    float leaf=(_Rinde<.5&&i.c.a>.001)?1.:0.;
    float3 halfD=normalize(L+V+.00001);
    float nl=dot(n,L);
    float diffuse=max(nl,-nl*(.21+.53*leaf));
    float glow=pow(saturate(dot(L,-V)),4.);
    float3 sun=_LightColor0.rgb*(s*.881+.119)*(.143+diffuse*.826+.137*leaf);
    float3 transmission=_LightColor0.rgb*leaf*s*(.18+.621*glow)*float3(1.21,.873,.413)*(.3+saturate(-nl));
    float3 amb=lerp(_BottomLight,_TopLight,saturate(.62+.38*n.y));
    float2 nass=BruchNiederschlag(P);
    float3 albedo=i.c.rgb*(1.-nass.y*.289);
    float lager=smoothstep(.037,.968,nass.x*1.33)*saturate(n.y*1.72-.11); // gleiche Schwelle wie BruchBoden
    albedo=lerp(albedo,float3(.494,.532,.641),lager*.78);
    float v=dot(albedo,float3(.299,.587,.114));
    albedo=lerp(albedo,v.xxx,.11*leaf);
    albedo*=lerp(1.,.747-.281*smoothstep(.15,.43,v),leaf);
    float3 col=albedo*(sun+amb+transmission);
    col+=pow(saturate(dot(n,halfD)),29.)*(.029+.081*nass.y)*s*_LightColor0.rgb;
    if(d<19.){
       [loop] for(int j=0;j<min(16,_Amount);j++){
         float3 dir=_Point[j].xyz-P;
         float sq=dot(dir,dir);
         float v=saturate(1.-sq*_Point[j].w);
         col+=albedo*_Power[j].rgb*v*v/(.65+sq)*(.167+.513*abs(dot(n,dir*rsqrt(sq+.03))));
       }
    }
    col=lerp(col,BruchSchleier(_FogWater,L,V,d,_Gewitter),BruchLuft(d,P.y,_Gewitter));
    return float4(col,alpha);
 }
 ENDCG
 }
 Pass {
 Tags{"LightMode"="ShadowCaster"}
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #pragma multi_compile_shadowcaster
 #pragma multi_compile_instancing
 #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
 struct shadowOut{ V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; float2 lod:TEXCOORD2; };
 shadowOut vs(In v){
    UNITY_SETUP_INSTANCE_ID(v);
    shadowOut o;
    float3 p=HainPunkt(v);
    v.vertex=mul(unity_WorldToObject,float4(p,1));
    o.uv=v.uv;o.lod=BruchSpanne(BruchGewichte(),_LodStufe);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 ps(shadowOut i):SV_Target {
    clip(BruchDither(i.lod,i.pos.xy));
    if(i.uv.x>=1.99&&_Rinde<.5&&_Ferne<.5)Herbstrand(i.uv,1.,1.);
    if(_Ferne>.5)clip(tex2D(_Kronen,i.uv).a-.384);
    SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 }
}
