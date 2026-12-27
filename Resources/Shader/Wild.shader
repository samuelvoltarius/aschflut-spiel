Shader "Aschflut/Wild" {
 Properties {
  [PerRendererData] _Wildruf("Angriff, Treffer, Alarm, Leben",Vector)=(0,0,0,1)
  [PerRendererData] _Wildhaut("Art, Elite, Leittier, Rolle",Vector)=(0,0,0,0)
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
 float4 _Wildruf,_Wildhaut,_Schauer;
 float4 _Point[24],_Power[24];int _Amount;
 float _Clock;
 float3 _BottomLight,_TopLight,_FogWater;
 #include "Strahlen.cginc"

 struct InputWild {
    float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;
    float2 uv:TEXCOORD0;float4 material:TEXCOORD1;
 };
 struct Bild {
    float4 pos:SV_POSITION;float3 P:TEXCOORD0;float3 N:TEXCOORD1;
    float2 uv:TEXCOORD2;float4 color:TEXCOORD3;float4 material:TEXCOORD5;
    SHADOW_COORDS(4)
 };
 Bild vs(InputWild v){
    Bild o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.P=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.N=UnityObjectToWorldNormal(v.normal);
    o.color=v.color;o.uv=v.uv;o.material=v.material;
    TRANSFER_SHADOW(o);
    return o;
 }
 float zahl(float2 x){
    float3 h=frac(float3(x.x,x.y,x.x)*float3(.1031,.103,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
 }
 float rauschen(float2 x){
    float2 p=floor(x),u=frac(x);
    u=u*u*(3.-2.*u);
    return lerp(lerp(zahl(p),zahl(p+float2(1,0)),u.x),
                lerp(zahl(p+float2(0,1)),zahl(p+1.),u.x),u.y);
 }
 float3 licht(float3 V,float3 N,float3 L,float3 base,float metall,float rau){
    float nv=max(.028,dot(N,V)),nl=saturate(dot(N,L));
    float3 H=normalize(V+L);
    float nh=saturate(dot(N,H)),vh=saturate(dot(V,H));
    float3 f0=lerp(float3(.039,.042,.047),base,metall);
    float3 F=f0+(1.-f0)*pow(1.-vh,5.);
    float a=rau*rau,k=a*.5;
    float d=nh*nh*(a*a-1.)+1.;
    float D=(a*a)/(3.14159265*d*d+.000018);
    float G=.25/((nv*(1.-k)+k)*(nl*(1.-k)+k)+.0001);
    return (base*(1.-.91*metall)*.31831+min(4.2,F*D*G))*nl;
 }
 float4 ps(Bild i):SV_Target{
    float3 P=i.P,V=normalize(_WorldSpaceCameraPos-P);
    float3 N=normalize(i.N);
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float3 farbe=i.color.rgb*i.color.rgb;
    float metall=i.material.y,rau=i.material.z,ao=i.material.w;
    float art=i.material.x;
    float haut=1.-step(.5,art),panzer=1.-step(.5,abs(art-1.));
    float feder=1.-step(.5,abs(art-2.)),fell=1.-step(.5,abs(art-3.));
    float horn=1.-step(.5,abs(art-4.)),kristall=1.-step(.5,abs(art-5.));
    float auge=1.-step(.5,abs(art-6.)),moos=step(6.5,art);
    float unruhe=_Wildruf.x,treffer=_Wildruf.y,alarm=_Wildruf.z;
    float elite=_Wildhaut.y,boss=_Wildhaut.z;
    float vogel=1.-step(.5,abs(_Wildhaut.x-1.));
    float hirsch=step(1.5,_Wildhaut.x);
    float3 akzent=lerp(float3(1.,.206,.026),float3(.083,.672,1.),vogel);
    akzent=lerp(akzent,float3(1.,.461,.084),hirsch);

    // Die Koordinaten liegen quer und längs auf jedem gezogenen Volumen.
    // Ausblendung nach der projizierten Faserbreite schützt vor Moiré.
    float2 uv=i.uv;
    float2 dx=ddx(uv),dy=ddy(uv);
    float px=max(length(dx),length(dy));
    float fein=saturate(1.4-102.*px),mittel=saturate(1.39-39.*px);
    float grund=rauschen(uv*16.8);
    float2 xy=uv*float2(173.,23.)+float2(2.1*grund,0);
    float strich=rauschen(xy);
    float rauch=rauschen(uv*87.+grund*2.7);
    float faser=rauschen(xy*float2(2.6,.8));
    float kiel=1.-smoothstep(.001,.006+px,abs(uv.x));
    float bart=sin(453.*(uv.y-.81*abs(uv.x))+grund*6.28);
    float ring=sin(268.*uv.y+2.7*grund+.84*strich);
    float2 feld=uv*float2(20.3,25.9);
    feld.x+=floor(feld.y)*.5;
    float2 schuppe=frac(feld)-.5;
    float hautgrat=smoothstep(.34,.52,length(schuppe)+.12*schuppe.y);
    float maserung=mittel*(.38*(grund-.5)+.182*(rauch-.5));
    float federung=feder*(.184*kiel+.123*fein*bart+.116*mittel*(strich-.5));
    float pelz=fell*(.44*mittel*(strich-.5)+.371*fein*(faser-.5));
    float riefen=horn*(.081*fein*ring+.15*mittel*(strich-.5));
    float narbe=(haut+panzer)*mittel*(.18*(rauch-.5)-.147*hautgrat);
    float tiefe=maserung+federung+pelz+riefen+narbe+moos*.481*(rauch-.5)*mittel;
    farbe*=1.+tiefe*(1.-auge);
    farbe*=1.+.054*(1.-boss)*(_Wildhaut.w-1.)*(1.-auge);
    farbe=lerp(farbe,farbe*float3(1.18,1.023,.804),elite*metall);
    // Relief aus dem ortsfesten Materialfeld.
    float3 a=cross(ddy(P),N),b=cross(N,ddx(P));
    float det=dot(ddx(P),a);
    float3 spur=(a*ddx(tiefe)+b*ddy(tiefe))*sign(det)/max(1.e-9,abs(det));
    float3 n=normalize(N-clamp(spur*.0022,-.12,.12)*(1.-auge));
    float regen=saturate(_Schauer.x)*smoothstep(-.31,.84,N.y);
    farbe*=1.-regen*(.198+.174*fell);
    rau=clamp(rau+.211*maserung-.216*regen,.173,.916);
    float f=saturate(.51+.49*n.y);
    float nv=saturate(dot(n,V));
    float rand=pow(1.-nv,3.);
    float3 amb=lerp(_BottomLight,_TopLight,f);
    float3 mond=lerp(float3(.119,.095,.086),float3(.18,.231,.32),f);
    float3 col=farbe*ao*(amb*(1.-.236*metall)+mond);
    float schatten=SHADOW_ATTENUATION(i);
    float3 start=P+N*.017;
    #ifdef ASCH_DXR
      if(dot(n,L)>.01)schatten=min(schatten,.038+.962*frei(start,L,49.));
    #endif
    col+=licht(V,n,L,farbe,metall,rau)*_LightColor0.rgb*lerp(.08,1.,schatten)*lerp(.56,1.,ao);
    [loop] for(int k=0;k<_Amount;k++){
       float3 l=_Point[k].xyz-P;
       float d2=dot(l,l),cut=saturate(1.-d2*_Point[k].w);
       if(cut>0.){
          float3 dir=l*rsqrt(max(d2,.00001));
          float vis=cut*cut/(.45+d2);
          #ifdef ASCH_DXR
             if(k>0&&k<6&&vis>.044&&dot(n,dir)>.061)
                vis*=lerp(.16,1.,frei(start,dir,max(.031,sqrt(d2)-.102)));
          #endif
          col+=_Power[k].rgb*vis*licht(V,n,dir,farbe,metall,rau)*lerp(.37,1.,ao);
       }
    }
    float3 spiegel=reflect(-V,n);
    float3 umfeld=lerp(_BottomLight,_TopLight,saturate(.5+.5*spiegel.y));
    #ifdef ASCH_DXR
       if(rau<.46&&metall>.26){
          float4 e=spiegelBild(start,spiegel,L);
          umfeld=lerp(umfeld,min(e.rgb,1.44),.62);
       }
    #endif
    float3 reflex=lerp(float3(.039,.042,.049),farbe,metall);
    col+=umfeld*ao*(reflex+rand*(1.-reflex))*(1.17-.81*rau);
    col+=rand*ao*(.023+.047*fell+.067*feder)*lerp(float3(.74,.816,1.),akzent,.318+.204*unruhe);
    col+=feder*ao*farbe*float3(.028,.052,.11)*(1.-nv);
    float leben=_Wildruf.w;
    float schimmer=(1.34+.342*alarm+.404*elite+.14*boss+2.21*unruhe)*leben;
    float glimmen=i.color.a*schimmer*(.917+.112*grund+.072*sin(_Clock*4.73+uv.y*8.15));
    col+=glimmen*farbe*lerp(.69,1.,ao);
    col+=akzent*(.028+.032*alarm+.094*unruhe)*leben*(panzer+horn*.61+kristall*.41)*(.13+.87*rand);
    col+=akzent*(.081+.058*elite)*unruhe*(.19+rand)*ao;
    col+=float3(.512,.235,.198)*treffer*(.256+rand+.32*f);
    float d=max(0.,length(P-_WorldSpaceCameraPos)-19.4);
    col=lerp(col,_FogWater,1.-exp2(-d*d*.00068));
    return float4(max(0.,col),1.);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
