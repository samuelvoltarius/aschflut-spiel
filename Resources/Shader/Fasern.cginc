#ifndef ASC_FIELD
#define ASC_FIELD
Texture2D<float4> _Bins;
float4 _Tracks[365],_Load[60];
float _GewaehlteFaser,_LeseFaser,_Anatomie;
float3 fieldAt(float3 p,float3 facing,out float trackId){
  trackId=0.;
  bool leftSide=p.x>0.;
  p.x=abs(p.x);if(!leftSide)facing.x=-facing.x;
  int3 cell=int3(clamp(floor((p+float3(0,160,192))/32.),float3(0,0,0),float3(21,69,17)));
  int2 offset=int2((cell.z*22+cell.x)*4,cell.y);
  float mask=0.,second=0.,t=0.,s=0.,f=0.,pen=0.,width=0.,bias=0.,effort=0.,pull=0.,lengthRatio=1.;
  bool cord=false;
  bool done=false;
  [loop] for(int h=0;h<4;h++){
   float4 block=_Bins.Load(int3(offset+int2(h,0),0));
   [loop] for(int k=0;k<4;k++){
    int j=(int)(block[k]*255.+.501)-1;
    if(j<0){done=true;break;}
    float4 a=_Tracks[j*5+0],b=_Tracks[j*5+1];
    float3 d=b.xyz-a.xyz,v=p-a.xyz;
    float u=dot(v,d)/dot(d,d);
    if(u<0.||u>1.)continue;
    float4 n=_Tracks[j*5+3];
    float cover=dot(n.xyz,facing);
    if(cover<.075)continue;
    float4 c=_Tracks[j*5+2];
    float arch=4.*u*(1.-u);
    float3 q=v-d*u-c.xyz*arch;
    float outside=abs(dot(q,n.xyz))/b.w;
    float side=dot(q,cross(n.xyz,normalize(d)))/a.w;
    if(outside>=1.47||abs(side)>1.57)continue;
    float belly=pow(arch,.64)*(1.+c.w*(1.-2.*u));
    float edge=side/(belly*.88+.14);
    float test=(1.-smoothstep(.72,1.08,abs(edge)))*smoothstep(.072,.68,cover)
      *(1.-smoothstep(.38,1.47,outside))*smoothstep(0.,.16,arch);
    test*=1.-.24*abs(edge);
    if(test>mask){
     second=mask;mask=test;t=u;s=edge;f=side;pen=n.w;width=a.w;bias=c.w;
     trackId=(float)(2*j)+(leftSide?1.:2.);
     float2 id=_Tracks[j*5+4].xy;
     int slot=(int)(leftSide?id.x:id.y);
     float3 motor=_Load[slot].xyz;
     effort=clamp(motor.x,0.,1.);pull=clamp(motor.y,0.,1.4);
     lengthRatio=clamp(motor.z,.6,1.35);cord=slot>=48;
     if(cord)mask+=.05;
    }else second=max(second,test);
   }
   if(done)break;
  }
  // Continuous textile-like hatching, filtered at pixel footprint. The
  // broad ivory ends represent tendons, amber signals recruitment.
  float arch=t*(1.-t)*4.;
  float lateral=lerp(f,s,.26)+pen*(t-.5)*(.64-.31*abs(s))/lengthRatio;
  float freq=clamp(width*.76,5.,34.);
  float phase=6.28318*(lateral*freq+.087*sin(t*12.+s*11.)+.022*sin(73.*t+5.*s));
  float coarse=phase*.264+sin(t*3.)*1.14;
  float fibers=cos(phase)*(1.-smoothstep(.68,4.,fwidth(phase)));
  float bands=cos(coarse)*(1.-smoothstep(1.2,5.1,fwidth(coarse)));
  float sep=1.-.24*smoothstep(-.14,.0,second-mask);
  float taper=(1.-.3*abs(s))*pow(arch,.76)*(1.+bias*(1.-t*2.));
  float tendon=cord?1.:1.-smoothstep(.17,.62,taper+fibers*.041+bands*.05);
  float3 clay=float3(.244,.179,.149);
  float3 core=lerp(float3(.202,.032,.014),float3(.92,.285,.062),effort);
  float3 col=lerp(core,lerp(float3(.54,.46,.34),float3(1.,.817,.428),min(pull,1.)),tendon);
  col*=(1.+.23*fibers+.139*bands)*sep*(1.-.2*abs(s));
  if(mask<.113)trackId=0.;
  if(_GewaehlteFaser>.5){
   if(trackId==_GewaehlteFaser)col+=float3(.17,.088,.007)+float3(.32,.23,.09)*(1.-smoothstep(.164,.41,mask));
   else col=lerp(col,clay,.32)*.7;
  }
  return lerp(clay,col,smoothstep(.04,.53,mask));
 }

#endif
