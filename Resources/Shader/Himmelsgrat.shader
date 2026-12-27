Shader "Aschflut/Himmelsgrat" {
 Properties { [NoScaleOffset] _Bild("Abendwind",2D)="gray"{} }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _Bild;
 float _Clock,_Gewitter;
 float3 _FogWater;
 float4 _HimmelRichtung; // xyz Sonne oder Mond, w Nacht 0..1
 float3 _HimmelTon,_HimmelSchein;
 float rnd(float3 p){p=frac(p*float3(.1031,.1030,.0973));p+=dot(p,p.yxz+33.33);return frac((p.x+p.y)*p.z);}
 // Sterne in Würfelzellen auf der Richtung; je Zelle höchstens einer, Größe in Bildpunkten begrenzt.
 float3 sterne(float3 d){
    float3 q=d*92.,z=floor(q);
    float a=rnd(z);
    if(a<.952)return 0.;
    float3 m=z+.5+.5*(float3(rnd(z+3.1),rnd(z+7.7),rnd(z+13.3))-.5);
    float r=length(cross(normalize(m),d))*92.;
    float px=max(.05,length(fwidth(d))*92.);
    float hell=pow((a-.952)/.048,3.)*1.5+.10;
    float funkeln=.82+.18*sin(_Clock*(1.3+3.*rnd(z+5.))+a*911.);
    return lerp(float3(.72,.83,1.),float3(1.,.86,.70),rnd(z+21.))*hell*funkeln*saturate(1.2-r/px)*min(1.,.11/px);
 }
 struct Out {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 Out vs(float4 p:POSITION){
    Out o;o.pos=UnityObjectToClipPos(p);o.ray=p.xyz;return o;
 }
 float4 ps(Out i):SV_Target {
    float3 d=normalize(i.ray);
    float2 uv=float2(frac(.7093+atan2(d.x,d.z)*.15915494),.513+asin(clamp(d.y,-1.,1.))*.31830989);
    float w=sin(_Clock*.007)*.002+_Clock*.000137;
    float3 src=tex2D(_Bild,float2(frac(uv.x+w),max(.515,uv.y))).rgb;
    float3 rock=normalize(_HimmelRichtung.xyz);
    float nacht=_HimmelRichtung.w;
    float a=saturate(dot(d,rock));
    float l=dot(src,float3(.273,.639,.088));
    float3 col=lerp(src,l.xxx,.31)*float3(.229,.261,.328);
    float edge=pow(a,7.)*(1.-_Gewitter*.96);
    col*=_HimmelTon;
    col=lerp(col,col*lerp(float3(2.24,1.53,.843),float3(1.5,1.6,1.7),nacht),edge)+_HimmelSchein*edge;
    // Unter dem Himmelslicht hinter Wolken bleibt der Nachthimmel dunkel, freie Stellen zeigen Sterne.
    col+=sterne(d)*nacht*(1.-_Gewitter)*smoothstep(.03,.25,d.y)*smoothstep(.10,.34,1.-min(src.r,min(src.g,src.b))/max(.001,max(src.r,max(src.g,src.b))));
    col=lerp(col,float3(.18,.22,.268)*pow(l,.68)*_HimmelTon,_Gewitter*.86);
    float3 nearSky=_FogWater*(.9+.35*edge)+_HimmelSchein*.9*edge;
    col=lerp(nearSky,col,smoothstep(.021,.233,d.y));
    float3 sonne=float3(1.,.72,.41)*(pow(a,240.)*.84+pow(a,2700.)*2.+4.*smoothstep(.99992,.99998,a));
    // Mond: Scheibe von gut einem Grad mit Flecken und kleinem Hof.
    float3 quer=normalize(cross(rock,float3(0.,1.,0.)));float3 hoch=cross(quer,rock);
    float2 m=float2(dot(d,quer),dot(d,hoch))/.0135;
    float flecken=.78+.22*sin(m.x*3.1+1.7*sin(m.y*2.3))*cos(m.y*2.7-m.x);
    float3 mond=float3(.80,.90,1.)*(1.5*flecken*(1.-smoothstep(.90,1.04,length(m)))+.10*pow(a,900.)+.035*pow(a,120.));
    col+=lerp(sonne,mond,smoothstep(.45,.6,nacht))*edge*step(0.,a);
    return float4(col,1.);
 }
 ENDCG
 }
 }
}
