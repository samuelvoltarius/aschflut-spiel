Shader "Aschflut/Talfauna" {
 Properties {
  [PerRendererData] _Talart("Art, Färbung, Zeichnung, Maß",Vector)=(0,0,0,1)
 }
 SubShader {
 Tags {"Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True"}
 Cull Back
 Pass {
 Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.5
 #pragma multi_compile_local __ ASCH_DXR
 #pragma require inlineraytracing : ASCH_DXR
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 float4 _Talart,_Schauer;
 float _TalStufe,_TalMisch;
 float4 _Point[24],_Power[24];int _Amount;
 float _Clock;
 float3 _BottomLight,_TopLight,_FogWater;
 #include "Strahlen.cginc"

 struct Eingang {
    float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;
    float2 uv:TEXCOORD0;float4 material:TEXCOORD1;
 };
 struct Bild {
    float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;
    float2 uv:TEXCOORD2;float4 color:COLOR;float4 material:TEXCOORD5;
    SHADOW_COORDS(4)
 };
 Bild vs(Eingang v){
    Bild o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.P=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.N=UnityObjectToWorldNormal(v.normal);
    o.color=v.color;o.uv=v.uv;o.material=v.material;
    TRANSFER_SHADOW(o);
    return o;
 }
 float samen(float2 p){
    float3 h=frac(float3(p.x,p.y,p.x)*float3(.1031,.103,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
 }
 float rauschen(float2 p){
    float2 x=floor(p),u=frac(p);
    u=u*u*(3.-2.*u);
    return lerp(lerp(samen(x),samen(x+float2(1,0)),u.x),
                lerp(samen(x+float2(0,1)),samen(x+1.),u.x),u.y);
 }
 float3 licht(float3 V,float3 N,float3 L,float3 base,float rau,float3 f0,float weich){
    float nv=max(.028,dot(N,V)),nl=saturate(dot(N,L));
    float3 H=normalize(V+L);
    float nh=saturate(dot(N,H)),vh=saturate(dot(V,H));
    float3 F=f0+(1.-f0)*pow(1.-vh,5.);
    float a=rau*rau,k=a*.5;
    float d=nh*nh*(a*a-1.)+1.;
    float D=(a*a)/(3.14159265*d*d+.000018);
    float G=.25/((nv*(1.-k)+k)*(nl*(1.-k)+k)+.0001);
    float streu=saturate((dot(N,L)+weich)/(1.+weich));
    return base*.31831*streu+min(3.,F*D*G)*nl;
 }
 float3 Zeichnung(float3 ton,float2 uv,float hinten){
    float x=uv.x,y=uv.y;
    float linie=frac(y*(6.+hinten)+.286*x+.418*sin(2.42*x))- .5;
    float ader=1.-smoothstep(.007,.03+fwidth(linie),abs(linie));
    ton*=1.-.531*ader*smoothstep(.04,.44,x);
    float fleck=length(float2((x-.813)*9.1,linie*2.52));
    float rand=1.-smoothstep(.55,.741,fleck);
    ton=lerp(ton,float3(.033,.014,.006),rand);
    ton=lerp(ton,float3(.861,.628,.27),1.-smoothstep(.244,.396,fleck));
    ton=lerp(ton,float3(.027,.009,.005),1.-smoothstep(.063,.188,fleck));
    ton*=lerp(float3(1.,.844,.763),float3(1.03,1.083,1.03),_Talart.y);
    return ton*(.91+.18*rauschen(uv*218.));
 }
 float4 ps(Bild i):SV_Target{
    float raster=frac(52.9829189*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
    if(_TalStufe<.5)clip(_TalMisch>=.9999?-1.:raster-_TalMisch);
    else clip(_TalMisch<=.0001?-1.:_TalMisch-raster);
    float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
    float3 N=normalize(i.N),L=normalize(_WorldSpaceLightPos0.xyz);
    float3 base=i.color.rgb*i.color.rgb;
    float art=i.material.x;
    float feder=1.-step(.5,abs(art-2.)),fell=1.-step(.5,abs(art-3.));
    float aug=1.-step(.5,abs(art-6.)),fluegel=1.-step(.5,abs(art-5.));
    float rabe=1.-step(.5,_Talart.x);
    float2 uv=i.uv;
    float pixel=max(length(ddx(uv)),length(ddy(uv)));
    float fein=saturate(1.52-394.*pixel),mittel=saturate(1.31-69.*pixel);
    float grund=rauschen(uv*float2(46.,29.));
    float2 lauf=uv*float2(142.,38.)+float2(2.04*grund,0);
    float haar=rauschen(lauf);
    float kurz=rauschen(float2(lauf.x*4.2,lauf.y*2.1));
    float kiel=1.-smoothstep(.00024,.00121+pixel,abs(uv.x));
    float bart=sin(2334.*(uv.y-.89*abs(uv.x))+grund*6.28);
    float kies=mittel*(.92*(haar-.5)+.661*(grund-.5))+.689*(kurz-.5)*fein;
    float schicht=sin(349.*uv.y+sin(223.*uv.x+grund*.74)+2.91*haar);
    float relief=mittel*feder*(.19*kiel+.397*(haar-.5)+.086*schicht)+.192*fein*feder*bart;
    relief+=fell*kies;
    float3 federton=lerp(float3(.926,.949,1.014),float3(1.08,1.013,.893),_Talart.y);
    float3 fellton=lerp(float3(.684,.773,.82),float3(1.06,1.07,1.02),_Talart.y);
    float grau=dot(base,float3(.299,.587,.114));
    base=lerp(base,grau,.48*rabe*feder);
    base*=lerp(fellton,federton,rabe)*(1.+relief*.956);
    base=lerp(base,Zeichnung(base,uv,i.color.a),fluegel);
    float regen=saturate(_Schauer.x)*smoothstep(-.4,.84,N.y);
    base*=1.-regen*(.157+.143*fell);
    float3 a=cross(ddy(P),N),b=cross(N,ddx(P));
    float det=dot(ddx(P),a);
    float3 spur=(a*ddx(relief)+b*ddy(relief))*sign(det)/max(1.e-9,abs(det));
    float3 n=normalize(N-clamp(spur*.00054,-.136,.136));
    float nv=saturate(dot(n,V));
    float rand=pow(1.-nv,3.);
    float3 schimmer=lerp(float3(.038,.049,.056),float3(.038,.032,.039),smoothstep(.13,.81,nv));
    float3 f0=lerp(float3(.031,.032,.034),schimmer,feder);
    float rau=clamp(i.material.z+fell*.017+feder*.073-.154*regen+.124*relief,.173,.89);
    float ao=lerp(.24,1.,i.material.w);
    float f=saturate(.51+.49*n.y);
    float3 amb=lerp(_BottomLight,_TopLight,f);
    float3 mond=lerp(float3(.082,.068,.063),float3(.157,.188,.24),f);
    float3 col=base*ao*(amb+mond);
    float schatten=SHADOW_ATTENUATION(i);
    float3 start=P+N*.006;
    #ifdef ASCH_DXR
       if(dot(n,L)>.01)schatten=min(schatten,.038+.962*frei(start,L,42.));
    #endif
    float weich=.34*fell+.122*feder+.24*fluegel;
    col+=licht(V,n,L,base,rau,f0,weich)*_LightColor0.rgb*lerp(.063,1.,schatten)*lerp(.56,1.,ao);
    [loop] for(int k=0;k<_Amount;k++){
       float3 l=_Point[k].xyz-P;
       float d2=dot(l,l),cut=saturate(1.-d2*_Point[k].w);
       if(cut>0.){
          float3 dir=l*rsqrt(max(d2,.00001));
          float vis=cut*cut/(.45+d2);
          #ifdef ASCH_DXR
             if(k>0&&k<6&&vis>.046&&dot(n,dir)>.061)
                vis*=lerp(.16,1.,frei(start,dir,max(.031,sqrt(d2)-.102)));
          #endif
          col+=_Power[k].rgb*vis*licht(V,n,dir,base,rau,f0,weich)*lerp(.37,1.,ao);
       }
    }
    float3 reflex=reflect(-V,n);
    float3 umfeld=lerp(_BottomLight,_TopLight,saturate(.5+.5*reflex.y));
    col+=ao*umfeld*(f0+rand*(1.-f0))*(.718-.564*rau);
    col+=rand*ao*feder*schimmer*.647;
    col+=rand*fell*base*(.32+.35*saturate(dot(-L,V)))*ao;
    col+=aug*float3(.017,.021,.027)*saturate(reflex.y);
    float d=max(0.,length(P-_WorldSpaceCameraPos)-13.2);
    col=lerp(col,_FogWater,1.-exp2(-d*d*.00121));
    return float4(max(0.,col),1.);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
