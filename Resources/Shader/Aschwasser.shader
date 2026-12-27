Shader "Aschflut/Aschwasser" {
 // Die Aschflut selbst: schwarzes, undurchsichtiges Wasser mit treibender Asche und letzter Glut.
 // Nur in Szenen benutzt (Spiel/Szenenflut.cs). Licht und Dunst kommen aus Weltlicht.cginc.
 Properties { _Asche("Aschemenge",Range(0,1))=.5 _Glut("Glut",Range(0,2))=1 _Spiel("Spiegel",Vector)=(.20,.11,1.6,.26) _Decke("Asche",Vector)=(5,1,.32,1) }
 SubShader {
  // Undurchsichtig und in der Tiefenkarte: sonst zeichnet die Raumtiefe Umrisse von Dingen unter Wasser.
  Tags { "Queue"="AlphaTest+45" "RenderType"="Opaque" "DisableBatching"="True" }
  Cull Off ZWrite On
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #include "Weltlicht.cginc"
   float _Asche,_Glut;
   // Stellgrößen aus Spiel/Szenenflut.cs, damit Feinheiten keinen neuen Shaderbau brauchen.
   // _Spiel: Wellensteilheit, Breite der Lichtbahnen, Stärke der Lichtbahnen, Himmelsspiegelung
   // _Decke: Größe der Flocken je Meter, Helligkeit der Asche, Licht auf der Asche, Dunst
   float4 _Spiel,_Decke;
   // Einzelne Ascheflocken in einem Zellraster; dicht regelt, wie viele Zellen belegt sind.
   float flocken(float2 q,float dicht){
     float2 c=floor(q),r=frac(q);float w=WeltHash(c+17.3);
     float2 o=r-.5-(float2(WeltHash(c+2.7),WeltHash(c+5.9))-.5)*.5;o+=(WeltRausch(q*3.7)-.5)*.22;
     float gr=.13+.24*WeltHash(c+11.1);return step(w,dicht)*(1.-smoothstep(gr*.62,gr,length(o)));
   }
   struct O {float4 pos:SV_POSITION;float3 P:TEXCOORD0;};
   O vs(float4 v:POSITION){O o;o.pos=UnityObjectToClipPos(v);o.P=mul(unity_ObjectToWorld,v).xyz;return o;}
   float welle(float2 p){float t=_Clock;return WeltRausch(p*.31+t*float2(.11,.07))*1.+WeltRausch(p*.93+t*float2(-.17,.13))*.42+WeltRausch(p*2.9+t*float2(.23,-.31))*.13;}
   float4 ps(O i):SV_Target {
     float3 V=normalize(_WorldSpaceCameraPos-i.P);float dist=length(_WorldSpaceCameraPos-i.P);float2 p=i.P.xz;
     float e=.06+dist*.004,h=welle(p);
     float2 g=float2(welle(p+float2(e,0))-h,welle(p+float2(0,e))-h)/e*_Spiel.x/(1.+dist*.02);
     float3 n=normalize(float3(-g.x,1.,-g.y));
     float f=.025+.975*pow(1.-saturate(dot(n,V)),5.);
     float3 r=reflect(-V,n);r.y=abs(r.y);
     float3 col=float3(.0010,.0013,.0018)+f*lerp(_FogWater,_TopLight,saturate(r.y*1.7))*_Spiel.w;
     float3 L=normalize(_WorldSpaceLightPos0.xyz);
     col+=_LightColor0.rgb*pow(saturate(dot(r,L)),190.)*.8;
     // Asche treibt in Schlieren aus einzelnen Flocken, zerrissen von der Strömung. In der Ferne bleibt ihr Mittelwert.
     float2 zug=_Clock*float2(.05,.03),q=p*.42+float2(WeltRausch(p*.17+_Clock*.03),WeltRausch(p*.17+9.1-_Clock*.025))*2.6+zug;
     float schliere=WeltRausch(q)*.6+WeltRausch(q*2.3+4.)*.4;
     float dicht=smoothstep(.62-.30*_Asche,.86-.12*_Asche,schliere)*.85+.05*_Asche;
     float2 m=(p+(float2(WeltRausch(p*.9),WeltRausch(p*.9+5.))-.5)*.5+zug*2.)*_Decke.x;
     float fein=saturate(1.6-length(fwidth(m))*2.2);
     float asche=lerp(dicht*.32,saturate(flocken(m,dicht)+flocken(m*2.3+7.7,dicht*.9)*.8),fein);
     float3 grau=float3(.30,.285,.275)*_Decke.y*(.65+.7*WeltRausch(m*1.9));
     float3 schein=_TopLight*.8+_LightColor0.rgb*.12*saturate(L.y);
     float breit=_Spiel.y*_Spiel.y;
     [loop] for(int j=0;j<_Amount;j++){
        float3 l=_Point[j].xyz-i.P;float d2=dot(l,l),cut=saturate(1.-d2*_Point[j].w*.30);
        float3 D=l*rsqrt(max(d2,.0001));
        if(cut>0.){float a=cut*cut/(.45+d2);schein+=_Power[j].rgb*a*saturate(D.y)*_Decke.z;}
        // Lichtbahn: Verteilung der Wellenneigung um die Spiegelrichtung. Dadurch zieht sie sich von selbst zum Auge hin.
        if(D.y<=0.)continue;
        float3 H=normalize(V+D);float2 s=H.xz/max(H.y,.05)-n.xz/n.y;
        float fh=.03+.97*pow(1.-saturate(dot(H,V)),5.);
        col+=_Power[j].rgb*exp(-dot(s,s)/breit)*fh*_Spiel.z/(1.+d2*.03);
     }
     col=lerp(col,grau*schein,asche*.92);
     // Vereinzelte Glutstücke auf der Asche
     float2 z=p*1.6+_Clock*float2(.05,.03),c=floor(z);float w=WeltHash(c);
     float2 o=frac(z)-.5-(float2(WeltHash(c+3.1),WeltHash(c+7.7))-.5)*.7;
     float punkt=step(.86,w)*exp(-dot(o,o)*900.)*(.55+.45*sin(_Clock*(2.+3.*w)+w*40.));
     col+=float3(2.4,.62,.10)*punkt*_Glut*exp(-dist*.035);
     col=max(0.,col);col=lerp(col,WeltDunst(col,i.P,V,1.),_Decke.w);
     return float4(col,.9375);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   float4 vs(float4 v:POSITION):SV_POSITION{return UnityObjectToClipPos(v);}
   float4 ps():SV_Target{return 0;}
   ENDCG
  }
 }
 Fallback Off
}
