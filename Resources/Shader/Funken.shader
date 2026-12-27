Shader "Aschflut/Funken"{
SubShader{
 Tags{"Queue"="Transparent+10" "DisableBatching"="True"}
 Pass {
 Blend One OneMinusSrcAlpha Cull Off ZWrite Off
 CGPROGRAM
 #pragma target 4.5
 #pragma vertex vs
 #pragma fragment ps
 #include "UnityCG.cginc"
 struct In {float4 vertex:POSITION;float4 uv:TEXCOORD0;float3 mode:TEXCOORD1;float4 c:COLOR;};
 struct Out {float4 clip:SV_POSITION;float4 uv:TEXCOORD0;float3 c:TEXCOORD1;float rauch:TEXCOORD2;};
 float _Clock;float4 _Dochte[32];float3 _TopLight;
 float hash(float2 p){float3 s=frac(p.xyx*.1031);s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
 float noise(float2 p){
   float2 x=floor(p),u=frac(p);u=u*u*(3.-2.*u);
   return lerp(lerp(hash(x),hash(x+float2(1,0)),u.x),lerp(hash(x+float2(0,1)),hash(x+1.),u.x),u.y);
 }
 Out vs(In v){
   Out o;o.rauch=0.;float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;float s=v.uv.z,d=v.uv.w;
   float t=_Clock,kind=v.mode.x;
   float2 xy=v.uv.xy-.5;float2 size=float2(2.84,3.54)*s;
   float power=1.;
   if(kind<.5) p.y+=s*.57;
   else if(kind<1.5){
     float f=frac(.387*d+(.51+.376*v.mode.y)*t);
     p.y+=s*(.22+f*2.52);
     p.xz+=s*float2(.26*sin(t*3.+d*27.)+.29*sin(f*8.+d)*f+.315*f*f,.37*cos(f*6.+d*13.));
     size=float2(.019,.059)*s*v.mode.y;
     power=smoothstep(.04,.31,f)*(1.-f)*3.11;
   } else if(kind<2.5)size=s*5.45;
   else if(kind>3.5){
     // Rauch: steigt über der Flamme auf, wird breiter und löst sich auf.
     float f=frac(d*.387+(.13+.05*v.mode.y)*t);
     p.y+=s*(1.5+f*4.2);
     p.xz+=s*float2(.35*sin(d*9.+f*3.1)+.9*f*f,.3*cos(d*5.+f*4.));
     size=s*(.8+2.3*f);power=smoothstep(0.,.22,f)*pow(1.-f,1.5);o.rauch=1.;
   }
   else {
    p.x+=.51*sin(d+t*.62);p.z+=.93*cos(d+t*.37);p.y+=.36*cos(t*1.6+d);
    power=pow(.5+.5*cos(d+1.6*t),2.)*.93;
    size=.039*s;
   }
   float3 look=normalize(_WorldSpaceCameraPos-p);
   float3 vup=UNITY_MATRIX_V[1].xyz;
   float3 up=kind<.5?normalize(vup+float3(0,.61,0)):vup;
   float3 vert=p+UNITY_MATRIX_V[0].xyz*xy.x*size.x+up*xy.y*size.y+look*s*(kind<.5?.22:.03);
   o.clip=mul(UNITY_MATRIX_VP,float4(vert,1));
   o.uv=float4(xy,kind,d);
   uint ix=(uint)max(0.,v.mode.z);
   if(v.mode.z>=0.)power*=_Dochte[ix/4][ix%4];
   o.c=v.c.rgb*power;
   if(o.rauch>.5){o.rauch=power;o.c=(_TopLight*.30+v.c.rgb*.045*saturate(1.6*power))*power;}
   return o;
 }
 float4 ps(Out i):SV_Target {
   float kind=i.uv.z;
   float2 p=i.uv.xy;
   if(kind>3.5){
     float2 w=p*2.6+float2(i.uv.w*7.3,-_Clock*.34);
     float n=noise(w*1.7)*.62+noise(w*3.9+4.7)*.38;
     float dicht=saturate(1.-dot(p,p)*4.2)*smoothstep(.26,.78,n)*.30;
     return float4(i.c*dicht,dicht*i.rauch);
   }
   if(kind>.5){
     float3 c=i.c*exp(-dot(p,p)*(kind>1.5&&kind<2.5?17.2:28.));
     if(kind>1.5&&kind<2.5)c*=.149+.019*sin(_Clock*11.7+i.uv.w);
     return float4(c,0);
   }
   // Drei Zungen aus einem Glutbett: breit und rot am Rand, hell nur im Kern.
   float t=_Clock*3.18+i.uv.w;
   float2 q=p*3.82;float y=q.y+.28;
   float b=noise(float2(q.x*3.1+i.uv.w,y*2.1-t));
   float a=noise(float2(q.x*7.3+.3+i.uv.w,y*4.4-t*1.73));
   float feld=0.;
   [unroll] for(int j=0;j<3;j++){
     float s=j-1.;
     float puls=noise(float2(t*.55+j*17.3,i.uv.w));
     float hoch=(j==1?1.62:1.05)*(.74+.46*puls);
     float v=saturate((y+.12)/hoch);
     float mitte=s*(.31-.17*v)+.13*sin(t*.61+j*2.3)*v+(b-.5)*.62*v+(a-.5)*.24*v;
     float breite=(j==1?.42:.29)*pow(1.-v,.72)*(.62+.38*smoothstep(0.,.22,v))+.0001;
     feld=max(feld,(1.-abs(q.x-mitte)/breite)*step(v,.999));
   }
   float auf=saturate(y/1.75);
   float reiss=saturate(feld-(.18+.75*auf)*(.55*a+.45*b)+.10);
   float k=smoothstep(0.,.20,reiss)*smoothstep(-.30,.02,y);
   float heiss=saturate(reiss*1.45-.42*auf);
   float hell=min(1.,max(i.c.r,i.c.b));
   float3 c=i.c*lerp(float3(1.15,.62,.40),float3(2.5,1.75,1.1),heiss)*k*(.75+.5*b)+
     float3(1.,.66,.24)*pow(heiss,2.6)*k*1.9*hell+i.c*exp(-dot(q,q)*1.7)*(.30+.12*b);
   return float4(c,0);
 }
 ENDCG
 }
}
}