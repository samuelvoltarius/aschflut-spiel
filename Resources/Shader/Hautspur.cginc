#ifndef ASCHFLUT_HAUTSPUR
#define ASCHFLUT_HAUTSPUR
// Work in the undeformed coordinates of the skin chart, never in screen
// coordinates. The dress and the opaque light surface are shaded afterwards.
float4 _Kreislauf;
int _Spurenzahl;
float4 _Spurort[12],_Spurart[12];
void Spurton(float3 p,float oral,inout float3 albedo,inout float rau){
 if(_Spurenzahl==0||oral>.65)return;
 float aa=min(.16,.29*length(fwidth(p))/.039);
 [loop]for(int j=0;j<min(12,_Spurenzahl);j++){
   float4 sitz=_Spurort[j],a=_Spurart[j];
   float3 delta=p-sitz.xyz;
   if(dot(delta,delta)>sitz.w*sitz.w*1.72)continue;
   float3 v=delta/max(.002,sitz.w);
   float seite=p.x<0.?-1.:1.;
   float3 vor=normalize(float3(seite*lerp(.17,.79,smoothstep(.103,.367,abs(p.x))),.174,p.z<0.?-1.:1.));
   float3 seit=normalize(cross(float3(0.,1.,0.),vor));
   float3 up=cross(vor,seit);
   float2 x=float2(dot(v,seit),dot(v,up));
   float si=sin(a.z),co=cos(a.z);
   float2 b=float2(co*x.x+si*x.y,co*x.y-si*x.x);
   float f=mottling(p*95.+a.x*28.)-.5;
   float g=mottling(p*212.)-.5;
   float d=length(v);
   float h=a.y*(1.-smoothstep(.24,1.,a.w))*(1.-smoothstep(.79,1.08,d))*(1.-oral);
   if(a.x<.5){
      float y=b.y+.064*sin(4.1*b.x+.56)+.055*g+.017*f;
      float ende=1.-smoothstep(.48,.97,abs(b.x));
      float rand=(1.-smoothstep(.031,.28+aa,abs(y)))*ende;
      float strich=(1.-smoothstep(.005,.046+aa,abs(y)))*ende*.83;
      albedo*=1.+float3(.136,-.361,-.278)*rand*h;
      float3 striemen=lerp(float3(.184,.029,.024),float3(.679,.324,.227),smoothstep(.25,.87,a.w));
      albedo=lerp(albedo,striemen,strich*h);
      rau=lerp(rau,.49,strich*h);
   }else if(a.x<1.5){
      float radius=length(float2(.97*b.x,1.33*b.y))+.27*f+.125*g;
      float saal=1.-smoothstep(.29,1.01,radius);
      float fleck=1.-smoothstep(.07,.73,radius-.16*f);
      float3 farbe=lerp(float3(.344,.259,.525),float3(.804,.658,.348),smoothstep(.15,.83,a.w));
      albedo*=lerp(1.,farbe,h*(.42*saal+.53*fleck));
      rau=lerp(rau,.62,saal*h*.34);
   }else{
      float r=length(float2(.956*b.x,1.12*b.y))+.322*f+.148*g;
      float aussen=1.-smoothstep(.32,1.084,r),innen=1.-smoothstep(.126,.72,r);
      float geneigt=saturate(aussen*.54+innen*.55-.19*g);
      albedo*=1.+float3(.22,-.588,-.55)*h*geneigt;
      albedo+=float3(.061,.007,.004)*innen*h;
      rau=lerp(rau,.398,innen*h*.66);
   }
 }
}
#endif
