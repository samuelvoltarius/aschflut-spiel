Shader "Aschflut/Kellerwasser" {
 // Dunkles, stehendes Wasser der Versunkenen Mühle. Stellgrößen und Randkarte kommen aus Buehne/Kellerwasser.cs.
 // _Rand: Abstand zur nächsten Kante in Metern (r alles, g nur freistehende Teile), aus den gebauten Netzen geschnitten.
 // _Farbe: Schwebstoff (rgb), Trübung je Meter; _Spiel: Wellensteilheit, Breite und Stärke der Lichtbahnen, Spiegelung
 // _Saum: Breite des Schaums, Stärke, Höhe des nassen Saums, Stärke der Ringe
 Properties {
  _Rand("Randkarte",2D)="white"{} _RandLage("Lage",Vector)=(0,0,1,1) _Pegel("Pegel",Float)=0
  _Farbe("Schwebstoff",Vector)=(.016,.0165,.0115,3.4) _Spiel("Spiegel",Vector)=(.055,.075,.85,1) _Saum("Saum",Vector)=(.085,.55,.17,.05)
 }
 CGINCLUDE
 #pragma target 4.5
 #include "Weltlicht.cginc"
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 sampler2D _Rand,_KellerKopie;float4 _RandLage,_Farbe,_Spiel,_Saum;float _Pegel;
 float sicht(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));}
 float2 rand(float2 p){return tex2Dlod(_Rand,float4((p-_RandLage.xy)*_RandLage.zw,0,0)).rg;}
 struct Bild {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float4 s:TEXCOORD1;};
 ENDCG
 SubShader {
 Tags { "Queue"="Transparent-220" "RenderType"="Transparent" "DisableBatching"="True" }
 // Nasser Saum: Alles, was knapp über dem Pegel aus dem Wasser ragt, wird dunkel. Der Ort kommt aus der Tiefenkarte,
 // deshalb gilt er auch für Modelle, Säcke und Pfosten. Die Fläche liegt um die Saumhöhe über dem Wasser und fällt beim Zeichnen nicht auf.
 Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off ZTest Always ZWrite Off Blend DstColor Zero
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   Bild vs(float4 v:POSITION){Bild o;o.w=mul(unity_ObjectToWorld,v).xyz;o.w.y+=_Saum.z;o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1.));o.s=ComputeScreenPos(o.pos);return o;}
   float4 ps(Bild i):SV_Target{
     float z=sicht(i.s.xy/i.s.w);
     // Ort des Bildpunkts dahinter, auf dem gleichen Sehstrahl
     float3 P=_WorldSpaceCameraPos+(i.w-_WorldSpaceCameraPos)*z/i.s.w;float h=P.y-_Pegel;
     float zacke=WeltRausch(float2(P.x+P.z,P.x-P.z)*4.7)*.6+WeltRausch(float2(P.x-P.z,P.x+P.z)*13.1)*.4;
     float oben=_Saum.z*(.45+.55*zacke);
     float nass=(1.-smoothstep(oben*.55,oben,h))*smoothstep(-.03,0.,h);
     return float4(lerp(1.,float3(.40,.42,.44),nass),1.);
   }
   ENDCG
 }
 GrabPass { "_KellerKopie" }
 Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off ZTest LEqual ZWrite On Blend Off
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   Bild vs(float4 v:POSITION){Bild o;o.w=mul(unity_ObjectToWorld,v).xyz;o.pos=UnityObjectToClipPos(v);o.s=ComputeScreenPos(o.pos);return o;}
   float2 dreh(float2 uv){
     #if UNITY_UV_STARTS_AT_TOP
       uv.y=(.5-uv.y)*_ProjectionParams.x+.5;
     #else
       uv.y=(uv.y-.5)*_ProjectionParams.x+.5;
     #endif
     return uv;
   }
   float3 lese(float2 uv){return tex2Dlod(_KellerKopie,float4(dreh(uv),0,0)).rgb;}
   // Steigung eines stetigen Rauschens
   float2 hang(float2 p){
     float2 h=floor(p),f=frac(p);float a=WeltHash(h),b=WeltHash(h+float2(1.,0.)),c=WeltHash(h+float2(0.,1.)),d=WeltHash(h+1.);
     float2 q=f*f*f*(10.+f*(6.*f-15.));return 30.*f*f*(f-1.)*(f-1.)*float2(lerp(b-a,d-c,q.y),lerp(c-a,d-b,q.x));
   }
   // Raumtreue Spiegelung im Bild; was außerhalb liegt, bleibt dunkel wie der Keller.
   float3 spiegel(float3 welt,float3 strahl,float3 sonst){
     float3 p=mul(UNITY_MATRIX_V,float4(welt,1.)).xyz,v=mul((float3x3)UNITY_MATRIX_V,strahl);
     float2 uv=0.;float d=.08,vor=.03,sicher=0.;
     [loop] for(int k=0;k<13;k++){
       float3 q=p+d*v;if(q.z>=-.05)break;
       float4 c=ComputeScreenPos(mul(UNITY_MATRIX_P,float4(q,1.)));uv=c.xy/c.w;if(any(abs(uv-.5)>.499))break;
       float diff=-q.z-sicht(uv);
       if(diff>=0.&&diff<.2+d*.34){
         float lo=vor,hi=d;
         [unroll] for(int j=0;j<4;j++){float mid=(lo+hi)*.5;float3 m=p+mid*v;float4 e=ComputeScreenPos(mul(UNITY_MATRIX_P,float4(m,1.)));uv=e.xy/e.w;if(-m.z>sicht(uv))hi=mid;else lo=mid;}
         float2 r=saturate(12.*(.5-abs(uv-.5)));sicher=min(r.x,r.y);break;
       }
       vor=d;d=d*1.38+.08;
     }
     return lerp(sonst,min(lese(saturate(uv)),3.),sicher);
   }
   float4 ps(Bild i):SV_Target{
     float2 uv=i.s.xy/i.s.w,p=i.w.xz;float3 A=_WorldSpaceCameraPos-i.w;float dist=length(A);float3 V=A/dist;
     float t=_Clock,breit=max(length(ddx(p)),length(ddy(p)));
     // Drei langsame, gegeneinander gedrehte Wellenlagen; feine verschwinden, bevor sie flimmern.
     const float2x2 m1=float2x2(.80,-.60,.60,.80),m2=float2x2(.42,.91,-.91,.42);
     float2 g=hang(p*.85+t*float2(.11,.07))*.55+mul(hang(mul(m1,p)*2.3+t*float2(-.21,.16)),m1)*.40*(1.-smoothstep(.10,.45,breit))+mul(hang(mul(m2,p)*6.7+t*float2(.36,-.41)),m2)*.22*(1.-smoothstep(.03,.15,breit));
     g*=_Spiel.x;
     // Ringe laufen von Pfosten und Steinen weg und verebben nach gut einem halben Meter.
     float2 r=rand(p);const float e=.06;
     float2 weg=float2(rand(p+float2(e,0.)).g-rand(p-float2(e,0.)).g,rand(p+float2(0.,e)).g-rand(p-float2(0.,e)).g);weg/=max(.02,length(weg));
     float unruhe=.35+.65*WeltRausch(p*1.3+t*.23);
     g+=weg*sin(r.g*46.-t*3.1+2.*WeltRausch(p*2.1))*exp(-r.g*4.6)*_Saum.w*unruhe*(1.-smoothstep(.03,.12,breit));
     float3 n=normalize(float3(-g.x,1.,-g.y));
     // Blick in das Wasser: Weg bis zum Grund, leicht gebrochen
     float optik=max(0.,sicht(uv)-i.s.w)*dist/i.s.w;
     float2 schub=mul((float3x3)UNITY_MATRIX_V,float3(g.x,0.,g.y)).xy;schub.y*=_ProjectionParams.x;
     float2 durch=saturate(uv+schub*min(.10,optik*.25)/max(1.,i.s.w*.5));float weit=sicht(durch)-i.s.w;
     durch=weit>.01?durch:uv;float strecke=weit>.01?weit*dist/i.s.w:optik;
     float3 grund=lese(durch),daemm=exp(-strecke*_Farbe.w*float3(.78,1.,1.32));
     float3 R=reflect(-V,n);R.y=max(.02,R.y);R=normalize(R);
     float nv=saturate(dot(n,V)),f=.022+.978*pow(1.-nv,5.);
     // Fackeln: ihr Licht im Trüben und ihre Bahn auf den Wellen, die von selbst zum Auge zieht
     float3 schein=_TopLight*.10,bahn=0.;float b2=_Spiel.y*_Spiel.y*(1.+dist*.05);
     [loop] for(int j=0;j<_Amount;j++){
       float3 l=_Point[j].xyz-i.w;float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w*.45);if(cut<=0.||l.y<=0.)continue;
       float3 D=l*rsqrt(max(d2,.0001));schein+=_Power[j].rgb*(cut*cut/(.45+d2))*saturate(D.y);
       if(j==0)continue; // Das Mitlicht über der Figur hat keine Flamme, die sich spiegeln könnte.
       float3 H=normalize(V+D);float2 s=H.xz/max(H.y,.05)-n.xz/n.y;float fh=.022+.978*pow(1.-saturate(dot(H,V)),5.);
       bahn+=_Power[j].rgb*exp(-dot(s,s)/b2)*fh*cut/(1.+d2*.03);
     }
     float3 trueb=_Farbe.rgb*(.22+schein*1.5);
     float3 col=grund*daemm+trueb*(1.-daemm);
     col=lerp(col,spiegel(i.w,R,_TopLight*.035)*_Spiel.w,f);
     bahn*=_Spiel.z;col+=bahn/(1.+1.5*dot(bahn,float3(.3,.6,.1))); // weich begrenzt, sonst brennt die Laterne am Stab einen weißen Fleck ins Wasser
     // Dünner, zerrissener Schaum an jeder Kante, dazu einzelne Fetzen, die langsam vorbeitreiben
     float2 q=p+float2(WeltRausch(p*2.3+t*.05),WeltRausch(p*2.3+7.-t*.05))*.3;
     float korn=WeltRausch(q*17.)*.6+WeltRausch(q*41.)*.4,wolke=WeltRausch(p*3.1-t*.07);
     float saum=1.-smoothstep(0.,_Saum.x*(.35+1.3*wolke)+.012*sin(t*1.1+p.x*2.+p.y*3.),r.r);
     float fetzen=smoothstep(.70,.84,WeltRausch(q*float2(1.1,.8)+t*float2(.021,.013)))*.30*smoothstep(1.1,.3,r.r);
     float schaum=saturate(saum+fetzen)*smoothstep(.34,.66,korn)*_Saum.y;
     col=lerp(col,float3(.34,.31,.25)*(.05+schein*.55),schaum);
     // Weicher Rand: Die letzten Zentimeter gehen in den Stein über.
     col=lerp(lese(uv),col,smoothstep(0.,.045,optik));
     col=WeltDunst(max(0.,col),i.w,V,1.);
     return float4(col,.9375);
   }
   ENDCG
 }
 }
 Fallback Off
}
