Shader "Aschflut/Ausgangsblick" {
 // Blick aus der Versunkenen Mühle ins Freie (Buehne/Muehlenausgang.cs). Die Fläche sitzt vor der Wand, der Raum dahinter ist gerechnet:
 // zuerst die Laibung aus Stein, dahinter Büsche und Hügel im Dunst. Alles verschiebt sich mit dem Blick, deshalb wirkt es wie eine Öffnung.
 // _Tor: Mitte x, Boden y, Ebene z, halbe Breite; _Mass: Höhe, Tiefe der Laibung; _Licht: Tageslicht (rgb)
 Properties { _Tor("Tor",Vector)=(0,0,-33.05,1.3) _Mass("Maß",Vector)=(2.6,.7,0,0) _Licht("Licht",Vector)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
 Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #include "Weltlicht.cginc"
   float4 _Tor,_Mass,_Licht;
   struct Bild {float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
   Bild vs(float4 v:POSITION){Bild o;o.w=mul(unity_ObjectToWorld,v).xyz;o.pos=UnityObjectToClipPos(v);return o;}
   float wolke(float2 p){return WeltRausch(p)*.55+WeltRausch(p*2.3+5.)*.28+WeltRausch(p*5.1+9.)*.17;}
   float4 ps(Bild i):SV_Target{
     float3 d=normalize(i.w-_WorldSpaceCameraPos);float2 p=float2(i.w.x-_Tor.x,i.w.y-_Tor.y);float2 weg=d.xy/max(.02,-d.z);
     float3 dunst=float3(1.12,1.13,1.02),col;
     // Laibung: Seiten, Sturz und Schwelle, bis der Sehstrahl im Freien ist. Jede Steinlage springt etwas anders vor.
     float2 hin=p+weg*_Mass.y;
     float seite=_Tor.w-.10-.075*WeltHash(float2(floor(hin.y/.34),sign(hin.x)*3.+9.)),sturz=_Mass.x-.13-.06*WeltHash(float2(floor((hin.x+.13)/.46),7.));
     float innen=max(abs(hin.x)-seite,max(hin.y-sturz,-hin.y));
     if(innen>0.){
       // Wo der Strahl die Laibung trifft: Quader mit Fugen, je näher am Freien, desto heller
       float2 u=abs(weg)+1e-4;float ts=max((seite-p.x*sign(weg.x))/u.x,0.),th=max(weg.y>0.?(sturz-p.y)/u.y:p.y/u.y,0.);float t=saturate(min(ts,th)/_Mass.y);
       float3 q=float3(p+weg*t*_Mass.y,t*_Mass.y);bool wand=ts<th;float2 s=wand?q.zy:q.xz,k=wand?float2(.42,.34):float2(.46,.40);
       float reihe=floor(s.y/k.y);s.x+=wand?frac(reihe*.5)*k.x:.13;float2 z=float2(floor(s.x/k.x),reihe),f=abs(frac(s/k)-.5)*k;float fuge=smoothstep(.022,.006,min(k.x*.5-f.x,k.y*.5-f.y)+.007*(wolke(s*17.)-.5));
       float ton=.72+.5*WeltHash(z+(wand?3.:21.)),korn=wolke(s*9.+z*3.7)*.7+wolke(s*31.)*.3;
       col=lerp(float3(.040,.038,.034),float3(.56,.53,.44),t*t*.8+.2*t)*ton*(.55+.9*korn)*(1.-.62*fuge);
       if(!wand&&weg.y<=0.)col*=1.3;
     }else{
       // Himmel und zwei Schichten Landschaft, die im Dunst verschwinden
       float y=p.y+weg.y*60.-1.2;col=lerp(dunst,float3(.62,.86,1.14),smoothstep(3.,34.,y));col*=.90+.20*wolke(float2(p.x+weg.x*60.,y*2.2)*.05);
       float2 f=p+weg*38.;float grat=5.5+6.*wolke(float2(f.x*.06,2.))+.7*wolke(float2(f.x*.9,4.));col=lerp(col,lerp(dunst,float3(.20,.29,.22),.50),smoothstep(.4,-.4,f.y-grat));
       f=p+weg*13.;float blatt=wolke(f*2.6)*.6+wolke(f*7.3)*.4;grat=.9+3.1*wolke(float2(f.x*.42,11.))+1.1*(blatt-.5);
       col=lerp(col,lerp(dunst*.8,float3(.075,.125,.045),.80)*(.30+1.4*blatt)*lerp(.62,1.35,smoothstep(3.2,.0,grat-f.y))*lerp(float3(1.,1.,1.),float3(1.18,1.08,.80),smoothstep(1.4,0.,grat-f.y)),smoothstep(.10,-.10,f.y-grat));
       f=p+weg*6.;float boden=smoothstep(.06,-.20,p.y+weg.y*9.);float2 g=float2(p.x+weg.x*1.2/max(.05,-weg.y),1.2/max(.05,-weg.y));col=lerp(col,lerp(float3(.46,.39,.25),float3(.23,.29,.12),smoothstep(.35,1.1,abs(g.x)+.5*wolke(g*1.7)))*(.65+.7*wolke(g*3.1)),boden*.9);
       col*=1.10-.22*smoothstep(-.4,0.,innen);
     }
     return float4(col*_Licht.rgb,1.);
   }
   ENDCG
 }
 }
 Fallback Off
}
