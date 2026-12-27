Shader "Aschflut/Film"{
Properties{_MainTex("Scene",2D)="white"{}}
SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Halo,_Glare,_Smoke,_Air,_Strahlen;
 float4 _Strahl,_StrahlFarbe; // Bildort der Sonne, Stärke, Seitenverhältnis; Farbe
 float _Bruch;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _MainTex_TexelSize,_Film;
 float _Port,_Clock,_DepthWeight,_Vorab;
 float lum(float3 c){return dot(c,float3(.2126,.7152,.0722));}
 float3 roll(float3 c){return saturate(c*(2.25*c+.085)/(c*(2.32*c+.695)+.167));}
 float3 avg4(float2 p, float2 v){
   return .25*(tex2D(_MainTex,p+v).rgb+tex2D(_MainTex,p-v).rgb+
       tex2D(_MainTex,p+float2(-v.x,v.y)).rgb+tex2D(_MainTex,p+float2(v.x,-v.y)).rgb);
 }
 float4 pre(v2f_img i):SV_Target {
   float3 c=min(avg4(i.uv,_MainTex_TexelSize.xy*.48),26.);
   float Y=max(max(c.x,c.y),c.z);
   float emission=smoothstep(.22,1.63,Y);
   return float4(c*emission,1.);
 }
 float4 down(v2f_img i):SV_Target {
   return float4(.62*avg4(i.uv,_MainTex_TexelSize.xy*.685)+.38*avg4(i.uv,_MainTex_TexelSize.xy*1.52),1.);
 }
 float depth(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));}
 // Fester Mip, damit der frühe Ausstieg im Kontaktschatten erlaubt ist.
 float depthLod(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));}
 float2 depUV(float2 uv){
   #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0) uv.y=1.-uv.y;
   #endif
   return uv;
 }
 float occ(float d,float s){
    float delta=d-s;
    return saturate((delta-.013)*13.)*saturate(1.-abs(delta)*.64);
 }
 float shelter(float2 p,float z,float2 sz){
   // In der Ferne liegt der Dunst vor der Kante; dort zeichnete der Kontaktschatten nur schwarze Bruchlinien.
   float weit=smoothstep(45.,140.,z);
   if(weit>=1.)return 1.;
   float oc=0.;
   float2 dir=float2(.93,.367);
   [unroll]for(int k=0;k<8;k++){
     float2 h=sz*dir*(2.5+k*1.86);
     float a=depthLod(p-h),b=depthLod(p+h);
     float edge=saturate((2.*z-a-b-.008)*9.);
     oc+=(occ(z,a)+occ(z,b))*edge;
     dir=float2(-.738*dir.x-.675*dir.y,.675*dir.x-.738*dir.y);
   }
   return lerp(exp2(-oc*.195*_DepthWeight),1.,weit);
 }
 // The old portrait renderer separates diffuse skin transport from the
 // surface reflection. Preserve that distinction through the FP16 target.
 float4 _Objektiv;
 sampler2D _Horizontal;
 float3 gewicht(float d){
   float q=min(4.,d*d);
   return float3(.34,.612,.773)*exp(max(-25.,-q*11.35))
         +float3(.39,.31,.191)*exp(-q*1.94)+float3(.133,.036,.012)*exp(-q*.314);
 }
 float3 glanz(float4 v){
   float x=min(.99,v.a*2.);
   return min(v.rgb,x*x*float3(1.,.945,.902));
 }
 float pixel(float z){return z*_Objektiv.x;}
 float3 weich(sampler2D source,float4 center,float2 uv,float2 axis,float z){
    float3 light=glanz(center);
    float3 diff=max(0.,center.rgb-light);
    float3 w=gewicht(0.)*.63;
    float3 val=diff*w;
    float size=max(.494,.00109/max(.000001,pixel(z)));
    [unroll]for(int j=1;j<=5;j++){
      float r=.105*j*j+.1;
      float3 fact=gewicht(r)*(.247*j);
      [unroll]for(int s=-1;s<2;s+=2){
        float2 p=uv+axis*(size*r*s);
        float4 other=tex2Dlod(source,float4(p,0.,0.));
        float allow=(1.-smoothstep(.483,.634,other.a))*(1.-smoothstep(.0012,.0038+.0016*r,abs(z-depth(depUV(p)))));
        val+=lerp(diff,max(0.,other.rgb-glanz(other)),allow)*fact;
        w+=fact;
      }
    }
    return val/w+light;
 }
 float4 streuen(v2f_img i):SV_Target {
    float4 center=tex2D(_MainTex,i.uv);
    float z=depth(depUV(i.uv));
    if(center.a>.55||z>5.6||pixel(z)>.0022)return center;
    return float4(weich(_MainTex,center,i.uv,float2(abs(_MainTex_TexelSize.x),0.),z),center.a);
 }
 float abschattung(float2 du,float2 texel,float z,float2 slope,float pitch){
    float3 normal=normalize(float3(clamp(slope,-3.,3.),1.));
    float sum=0.;
    float2 dir=float2(.956,.292);
    [unroll]for(int k=0;k<16;k++){
      dir=float2(-.737369*dir.x-.67549*dir.y,.67549*dir.x-.737369*dir.y);
      float rad=.112+.057*k;
      float2 off=dir*(1.55+.021*rad*rad/pitch);
      float d=depth(du+off*texel);
      float3 ray=float3(off*pitch,z-d);
      float size=max(.00001,length(ray));
      sum+=max(0.,dot(normal,ray)/size-.121-.00015/size)*(1.-smoothstep(.003,.031,size));
    }
    return clamp(1.-sum*.078,.763,1.);
 }
 // Hill's ACES fit, the same film transform as the previous three.js
 // renderer. Source and license in Lizenzen/three-MIT.txt.
 float3 darstellung(float3 c){
    float3 a=mul(float3x3(.59719,.35458,.04823,.076,.90834,.01566,.0284,.13383,.83777),max(0.,c)*(_Film.y/.6));
    float3 r=(a*(a+.0245786)-.000090537)/(a*(.983729*a+.432951)+.238081);
    r=saturate(mul(float3x3(1.60475,-.53108,-.07367,-.10208,1.10813,-.00605,-.00327,-.07276,1.07602),r));
    return lerp(lum(r).xxx,r,.959);
 }
 float4 galerie(float2 uv,float2 du,float z,float2 texel,float3 base){
   float pitch=max(.000001,pixel(z));
   float2 slope=float2(ddx(z),-ddy(z))/pitch;
   if(z<5.6){
    float4 center=tex2D(_Horizontal,uv);
    float ao=abschattung(du,texel,z,slope,pitch);
    if(center.a<.55&&pitch<.0019){
     float3 dif=weich(_Horizontal,center,uv,float2(0.,texel.y),z);
     float scale=(1.-smoothstep(.00054,.0019,pitch))*(1.-smoothstep(.204,.345,center.a));
     base=lerp(base,dif,scale*float3(.646,.476,.32));
     base*=float3(pow(ao,.746),ao,pow(ao,1.08));
    }else base*=lerp(1.,ao,.471);
   }
   float2 v=uv-.5;
   base+=tex2D(_Halo,uv).rgb*.012+tex2D(_Glare,uv).rgb*.009+tex2D(_Smoke,uv).rgb*.007;
   float3 color=darstellung(base*(1.025-.34*dot(v,v)));
   float grain=frac(52.982*frac(dot(floor(uv*_ScreenParams.xy),float2(.06711056,.00583715))))-.5;
   return float4(saturate(color+grain*(.0007+.011*sqrt(lum(color)))),1.);
 }
 // Compute lens and ambient contact on the opaque world first.
 // Fine strands are drawn afterwards, so distant windows can no longer
 // project outlines or blur through the actor's hair.
 float4 wischer(float2 uv,float2 dir,bool erst){
   float4 c=tex2D(_MainTex,uv);
   float2 du=depUV(uv);
   float z=depth(du);
   if(erst&&abs(c.a-.9375)>.003)c.rgb*=shelter(du,z,abs(_MainTex_TexelSize.xy)*_ScreenParams.y/920.);
   float radius=abs(z-_Film.z)*_Film.w;
   if(radius<.034||_Film.w<=.001)return c;
   float blur=smoothstep(.033,1.1,radius);
   float span=blur*(2.96+min(9.,10.4*_Film.w))*clamp(_ScreenParams.y/910.,.72,2.);
   float3 sum=c.rgb;
   float weight=1.;
   [unroll] for(int k=1;k<=8;k++){
     float2 h=dir*(span*k*.157);
     [unroll] for(int j=-1;j<2;j+=2){
       float2 v=uv+h*j;
       float d=depth(depUV(v));
       float agree=saturate(6.*(abs(d-_Film.z)*_Film.w-.057));
       float overlap=saturate((d-z)*3.9);
       float w=(1.-k*k*.0131)*lerp(agree,1.,overlap);
       float3 q=tex2Dlod(_MainTex,float4(v,0.,0.)).rgb;
       sum+=q*w;weight+=w;
     }
   }
   return float4(sum/weight,c.a);
 }
 float4 fokusX(v2f_img i):SV_Target {return wischer(i.uv,float2(abs(_MainTex_TexelSize.x),0.),true);}
 float4 fokusY(v2f_img i):SV_Target {return wischer(i.uv,float2(0.,abs(_MainTex_TexelSize.y)),false);}
 // Lichtbahnen: vom Bildpunkt zur Sonne wird der freie Himmel gesammelt. Zweige, Dächer und Berge
 // werfen so Schattenfächer in den Dunst. Läuft in einem Viertel der Auflösung.
 float4 strahlen(v2f_img i):SV_Target {
   float2 sonne=depUV(_Strahl.xy);
   float2 schritt=(sonne-i.uv)*(.86/18.);
   float2 p=i.uv+schritt*frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
   float summe=0.,g=1.;
   [loop] for(int k=0;k<18;k++){
     if(all(abs(p-.5)<.499)){
        float frei=smoothstep(330.,520.,LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(depUV(p),0,0))));
        float2 ab=(p-sonne)*float2(_Strahl.w,1.);
        summe+=frei*g*exp(-dot(ab,ab)*5.2);
     }
     p+=schritt;g*=.955;
   }
   float2 v=(i.uv-sonne)*float2(_Strahl.w,1.);
   return float4(_StrahlFarbe.rgb*(summe/12.)*_Strahl.z*exp(-dot(v,v)*1.1),1.);
 }
 float4 grade(v2f_img i):SV_Target {
   float2 uv=i.uv;
   float2 du=depUV(uv);
   float z=depth(du);
   float2 px=abs(_MainTex_TexelSize.xy);
   float3 c=tex2D(_MainTex,uv).rgb;
   float3 a=tex2D(_Halo,uv).rgb, b=tex2D(_Glare,uv).rgb;
   float3 d=tex2D(_Smoke,uv).rgb, e=tex2D(_Air,uv).rgb;
   if(_Film.x>.5)return galerie(uv,du,z,px,c);
   if(_Vorab<.5&&abs(tex2D(_MainTex,uv).a-.9375)>.003)c*=shelter(du,z,px*_ScreenParams.y/920.);
   float edge=smoothstep(.176,.72,length((uv-.5)*float2(.994,1.17)));
   c+=((a*.155+b*.173)+(d*.246+e*.391)*float3(1.,.86,.75))*lerp(1.,.43,_Film.x);
   c+=tex2D(_Strahlen,uv).rgb;
   float Y=lum(c);
   c=lerp(Y.xxx,c,lerp(lerp(lerp(.842,.90,_Bruch),.86,_Port),.958,_Film.x));
   float3 cool=lerp(float3(.819,.942,1.089),float3(.74,.906,1.104),_Port);
   float3 temp=lerp(cool,float3(1.037,.98,.923),smoothstep(.004,.34,Y));
   c*=lerp(temp,float3(1.007,.99,.976),_Film.x);
   float3 outCol=roll(max(0.,c*_Film.y)*(1.-edge*lerp(.40,.30,_Film.x)));
   outCol+=lerp(float3(.0019,.0038,.0068),float3(.002,.0016,.002),_Film.x)*exp(-9.*Y);
   float grain=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))+.0017*floor(_Clock*20.)))-.5;
   return float4(saturate(outCol+grain*(.0024+.015*sqrt(max(0.,lum(outCol))))),1);
 }
 ENDCG
 Pass {
  CGPROGRAM
  #pragma target 4.5
  #pragma vertex vert_img
  #pragma fragment pre
  ENDCG
 }
 Pass {
  CGPROGRAM
  #pragma target 4.5
  #pragma vertex vert_img
  #pragma fragment down
  ENDCG
 }
 Pass {
  CGPROGRAM
  #pragma target 4.5
  #pragma vertex vert_img
  #pragma fragment grade
  ENDCG
 }
 Pass {
  CGPROGRAM
  #pragma target 4.5
  #pragma vertex vert_img
  #pragma fragment streuen
  ENDCG
 }
 Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment fokusX
   ENDCG
 }
 Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment fokusY
   ENDCG
 }
 Pass {
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vert_img
   #pragma fragment strahlen
   ENDCG
 }
}
Fallback Off
}