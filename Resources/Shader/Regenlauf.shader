Shader "Aschflut/Regenlauf" {
 SubShader {
 Tags {"Queue"="Transparent-20" "RenderType"="Transparent" "DisableBatching"="True"}
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Blend One OneMinusSrcAlpha
 Cull Off ZWrite Off ZTest LEqual Offset -1,-1
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 float _RegenZeit;
 float3 _TopLight,_BottomLight,_FogWater;
 struct Zulauf {float4 v:POSITION;float4 a:TEXCOORD0;float4 b:TEXCOORD1;};
 struct Bild {float4 pos:SV_POSITION;float3 P:TEXCOORD0;float4 a:TEXCOORD1;float4 b:TEXCOORD2;};
 Bild vs(Zulauf i){
    Bild o;
    o.P=mul(unity_ObjectToWorld,i.v).xyz;
    o.pos=mul(UNITY_MATRIX_VP,float4(o.P,1));
    o.a=i.a;o.b=i.b;
    return o;
 }
 float R(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
 float N(float2 p){
    float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(R(a),R(a+float2(1,0)),f.x),lerp(R(a+float2(0,1)),R(a+1),f.x),f.y);
 }
 float3 Himmel(float3 r){
    // Dark autumn sky, never pure black or white.
    float h=saturate(r.y*1.4);
    return lerp(_BottomLight*.6+float3(.05,.058,.062),_TopLight*1.1+float3(.06,.075,.09),h);
 }
 float4 Dunst(float3 c,float a,float3 P){
    float d=distance(P,_WorldSpaceCameraPos);
    float k=1-exp2(-max(0,d-6)*.007);
    c=lerp(c,_FogWater+float3(.03,.04,.05),k*.7);
    return float4(c*a,a);
 }
 // Wave normal from two scrolling noises; xz is the world position.
 float3 Wellen(float2 w,float2 fluss,float rauh){
    float t=_RegenZeit;
    float2 q=w*float2(1.7,1.3)-fluss*t;
    float e=.07;
    float h0=N(q)+.5*N(q*2.3+7.1-fluss*t*.6);
    float hx=N(q+float2(e,0))+.5*N((q+float2(e,0))*2.3+7.1-fluss*t*.6);
    float hz=N(q+float2(0,e))+.5*N((q+float2(0,e))*2.3+7.1-fluss*t*.6);
    return normalize(float3(-(hx-h0)/e*rauh,1,-(hz-h0)/e*rauh));
 }
 float3 Licht(float3 n,float3 V,float3 grund,float3 spiegelFaktor,out float3 glanz){
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float f=.03+.97*pow(1-saturate(dot(n,V)),5);
    float3 r=reflect(-V,n);
    float3 c=lerp(grund,Himmel(r),saturate(f*spiegelFaktor.x+spiegelFaktor.y));
    glanz=_LightColor0.rgb*pow(saturate(dot(r,L)),90)*.8;
    return c;
 }
 float4 Bach(Bild i,float3 V){
    float u=i.a.x,v=i.a.y,tiefe=i.b.z,stark=i.b.w;
    float2 fv=i.b.xy;float tempo=length(fv);
    float2 dir=tempo>.02?fv/tempo:float2(0,-1);
    float t=_RegenZeit;
    float2 q=float2(dot(i.P.xz,dir),dot(i.P.xz,float2(-dir.y,dir.x)));
    // World-space meander and width noise: neighbouring cells join into one organic rivulet.
    float rand=N(float2(q.x*.7,q.y*.35)+3.7);
    float breit=.55+.9*N(float2(q.x*.45+9.1,5.3));
    float seite=abs(u)/breit+(rand-.5)*.5;
    float kante=1-smoothstep(.15,1.,seite);
    float lang=sin(3.14159*saturate(v));
    lang*=lang;
    float schub=1+tempo*1.3+stark*2;
    float2 fl=float2(schub,0);
    float3 n=Wellen(float2(q.x,q.y*1.4),fl,.65+stark*.7);
    float2 nw=dir*n.x+float2(-dir.y,dir.x)*n.z;
    n=normalize(float3(nw.x,n.y,nw.y));
    float3 gl;
    float3 grund=lerp(float3(.075,.12,.115),float3(.03,.055,.06),tiefe);
    float3 c=Licht(n,V,grund,float3(1,.04,0),gl);
    float streif=N(float2(q.x*1.9-t*schub*1.1,q.y*4.5));
    float schaum=smoothstep(.62,.95,streif*.5+stark*.6+smoothstep(.7,1,seite)*.3+N(q*3.1-float2(t*schub,0))*.3-.12)*.7;
    float3 weiss=(_TopLight*1.1+_BottomLight*.2+float3(.17,.19,.2)+_LightColor0.rgb*.15)*float3(.88,.92,.95);
    c=lerp(c,weiss,schaum*(.35+.5*stark))+gl;
    float alpha=kante*saturate(lang*1.6)*saturate(.38+.45*tiefe+schaum*.25);
    return Dunst(c,alpha,i.P);
 }
 float4 See(Bild i,float3 V){
    float tiefe=i.b.z;
    float t=_RegenZeit;
    float2 w=i.P.xz;
    float rn=N(w*.9+float2(3.1,t*.02))*.6+N(w*2.3-float2(t*.03,5.2))*.4;
    // Coverage varies slowly (wetting/drying); the contour is a threshold of the interpolated field.
    float deck=i.a.w+(rn-.5)*.55+tiefe*.35+(N(w*.25+t*.01)-.5)*.2;
    float wasser=smoothstep(.42,.58,deck);
    float nass=smoothstep(.12,.45,deck)*(1-wasser);
    float3 n=Wellen(w*.8,float2(.05,.03),.18+.1*tiefe);
    // Raindrop rings: one random drop per cell, expanding and fading.
    float2 zl=w*1.3;float2 zc=floor(zl);
    float ph=frac(t*.45+R(zc));
    float2 mz=zc+.2+.6*float2(R(zc+3.3),R(zc+7.7));
    float dr=distance(zl,mz);
    float ring=(1-smoothstep(0,.07,abs(dr-ph*.7)))*(1-ph)*(1-ph);
    n=normalize(n+float3(ring*.5*sign(dr-ph*.7),0,ring*.5)*.6);
    float3 gl;
    float3 grund=lerp(float3(.035,.05,.052),float3(.012,.022,.03),saturate(tiefe*1.4));
    float3 c=Licht(n,V,grund,float3(1.3,.08,0),gl);
    c=lerp(float3(.03,.035,.035),c,wasser)+gl*wasser;
    c+=ring*.05*wasser;
    float alpha=wasser*(.7+.25*saturate(1-dot(n,V)))+nass*.28;
    return Dunst(c,alpha,i.P);
 }
 float4 Gischt(Bild i){
    float u=i.a.x,v=i.a.y,stark=i.b.w;
    float t=_RegenZeit;
    // Droplets: thresholded fast noise inside a soft round plume, bluish instead of white.
    float m=N(float2(i.P.x*5.2+i.P.z*4.1,i.P.y*6.5-t*3.4));
    float m2=N(float2(i.P.z*7.1-i.P.x*2,i.P.y*8.4-t*4.6));
    float r2=u*u+(v-.35)*(v-.35)*1.6;
    float form=saturate(1-r2*1.3)*smoothstep(0,.2,v)*(1-smoothstep(.6,1,v));
    float tropf=smoothstep(.55,.7,m*.55+m2*.45);
    float a=form*tropf*(.2+.4*stark);
    float3 c=(_TopLight*.9+_BottomLight*.3+float3(.1,.13,.16)+_LightColor0.rgb*.08)*.85;
    return Dunst(c,a,i.P);
 }
 float4 ps(Bild i):SV_Target {
    float3 V=normalize(_WorldSpaceCameraPos-i.P);
    if(i.a.z>1.5)return Gischt(i);
    if(i.a.z>.5)return See(i,V);
    return Bach(i,V);
 }
 ENDCG
 }
 }
}
