Shader "Aschflut/Flut"{
 SubShader {
 Tags{"Queue"="Transparent+25" "DisableBatching"="True" "RenderType"="Transparent" }
 Pass {
   Blend One OneMinusSrcAlpha Cull Off ZWrite Off Offset -1,-1
   CGPROGRAM
   #pragma target 4.5
   #pragma vertex vs
   #pragma fragment ps
   #include "UnityCG.cginc"
   struct Eingabe { float4 v:POSITION;float4 uv:TEXCOORD0;float4 c:COLOR; };
   struct Wert {float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float4 c:TEXCOORD1;};
   float _Clock;
   Wert vs(Eingabe i){Wert o;o.pos=UnityObjectToClipPos(i.v);o.uv=i.uv;o.c=i.c;return o;}
   float R(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.0973));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
   float N(float2 p){
     float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(R(a),R(a+float2(1,0)),f.x),lerp(R(a+float2(0,1)),R(a+1),f.x),f.y);
   }
   float4 ps(Wert o):SV_Target{
      float2 uv=o.uv.xy;float k=o.uv.z,d=o.uv.w;
      float2 p=uv*2.-1.;float a=abs(p.x),b=abs(p.y),r=dot(p,p);
      float grund=0,stark=0,kern=0;
      if(k<.5){
        float falloff=saturate(1-r);
        stark=falloff*falloff*(.084+exp2(-17*r)+1.62*exp2(-79*r));
        kern=exp2(-128*r)*.612;
      }else if(k<1.5){
        float falloff=(1-b)*(1-b);
        stark=falloff*(.218+1.6*exp2(-13*b)+.115*sin(uv.x*66.-_Clock*7.84));
        kern=falloff*exp2(-14*b)*.39;
      }else if(k<2.5){
        float rand=saturate(1-abs(p.y));
        float w=N(float2(uv.x*55.-_Clock*.79,uv.y*5.31+_Clock*.461));
        stark=.046+d*.159+rand*(w+.46)*.066;
        grund=.153+.143*d;
      }else if(k<3.5){
        float hell=(1-a)*(1-a);
        float h=pow(max(0,1-uv.y),1.652);
        float w=N(float2(uv.x*9,uv.y*13.-_Clock*3.71));
        stark=hell*h*(.274+w*.214+2.35*exp2(-36*a));
        kern=hell*h*exp2(-84*a)*.891;
      }else if(k<4.5){
        float quer=(1-b)*(1-b)*saturate((1-a)*5);
        stark=quer*(.32+.54*exp2(-7*b));
        kern=exp2(-37*b)*quer*.32;
      }else if(k>10.5){
        // Glutboden eines Gegners: dünner, unregelmäßiger Rand genau am Trefferkreis, dahinter Glutadern; der Boden bleibt sichtbar.
        // d = Radius in Metern, uv.x läuft einmal um den Kreis, uv.y von der Mitte zum Rand.
        float w=uv.x*6.2831853;float2 q=float2(cos(w),sin(w))*uv.y*d;float tief=(1.-uv.y)*d;
        float weich=max(.012,fwidth(tief));
        float grob=N(q*2.1+3.7),fein=N(q*7.3+11.);
        // Der Rand franst nur nach innen aus; außerhalb des Kreises steht nie Glut.
        float saum=tief-.075*grob*fein;
        float linie=exp2(-saum*saum/(.0011+weich*weich*.5))*smoothstep(0.,weich,tief)*(.62+.6*grob);
        float ader=1.-abs(2.*N(q*3.1+fein*.55)-1.);ader=smoothstep(.86,.985,ader)*(.35+.65*fein);
        float atem=.72+.28*sin(_Clock*2.3+grob*9.);
        float nah=exp2(-tief*2.6);
        stark=linie*1.25+ader*atem*(.20+.55*nah)+nah*.075*(.5+fein);
        kern=linie*.10;grund=.10+.16*nah*(.6+.4*grob)+ader*.12;
      }else if(k>9.5){
        // Rauch und Staub: deckt ab, leuchtet kaum. d = Alter
        float2 w=p*1.35+float2(d*3.1,-d*1.7+_Clock*.2);
        float n=N(w*1.9)*.6+N(w*4.3+7.1)*.4;
        float dicht=saturate(1.-r)*smoothstep(.22+.4*d,.72+.2*d,n);
        stark=dicht;grund=dicht*.62;
      }else if(k>8.5){
        // Hiebbogen: heller Außenrand, die Spitze läuft vor, dahinter reißt die Fläche auf. d = Fortschritt
        float zug=d*1.75-uv.x;
        float schweif=smoothstep(0.,.05,zug)*pow(saturate(1.-zug/.85),1.6);
        float streif=.45+.9*N(float2(uv.y*23.,uv.x*4.-_Clock*2.));
        float rand=pow(saturate(uv.y),4.6)*(1.-smoothstep(.93,1.,uv.y));
        stark=schweif*rand*streif*1.35;
        kern=schweif*smoothstep(.80,.92,uv.y)*(1.-smoothstep(.93,1.,uv.y))*.75;
      }else if(k>7.5){
        // Druckwelle am Boden: Front läuft nach außen, dahinter strahlige Risse. d = Fortschritt
        float w=uv.x*6.2831853;float2 e=float2(cos(w),sin(w));float h=uv.y;
        float n=N(e*h*7.+3.7);
        float strahlig=N(float2(e.x*23.+h*1.3,e.y*23.-h*1.1))*N(e*47.+h*3.);
        float front=exp2(-900.*(h-d)*(h-d))*(.35+1.1*n);
        float innen=step(h,d)*saturate(1.-(d-h)*1.1);
        float risse=smoothstep(.30,.62,strahlig+.10*n)*innen*smoothstep(.10,.42,h);
        stark=(front*.95+risse*.26+innen*n*n*.12)*(1.-smoothstep(.94,1.,h));
        kern=front*n*.18;grund=innen*(.24+.22*n)*(1.-smoothstep(.8,1.,h));
      }else if(k>6.5){
        // Eiskristall: zwei Schliffflächen, helle Kante, spitz zulaufend. uv.x läuft vom Fuß zur Spitze
        float h=uv.x;float weit=saturate((1.-h)*2.6)*lerp(.72,1.,smoothstep(0.,.45,h));
        float x=p.y/max(.001,weit);float drin=1.-smoothstep(.90,1.,abs(x));
        float grat=.18*sin(d*13.);
        float flaeche=x<grat?.62:.26;
        flaeche*=.75+.5*N(float2(x*3.+d*9.,h*7.));
        float kante=exp2(-30.*abs(x-grat))+exp2(-22.*saturate(1.-abs(x)));
        stark=drin*(flaeche+.55*kante+.35*h);kern=drin*kante*.16;grund=drin*.58;
      }else if(k>5.5){
        float h=uv.y;float clock=_Clock*2.7;
        float z=N(float2(uv.x*2.11+d*4.3,h*3.48-clock));
        float wobble=N(float2(d*9.51+uv.x*3.7,h*5.09-1.42*clock));
        float x=p.x+(z-.5)*(.413+.63*h)+h*.19*sin(d*7.52+clock*1.7);
        float tail=saturate(1.-h+.109*wobble);
        float flicker=saturate(.38+z*.592+.34*wobble);
        float form=saturate(1.-abs(x)/(.15+.331*tail)+.388*wobble-.61*h);
        float fade=smoothstep(.0,.073+.30*p.x*p.x,h)*(1.-smoothstep(.497,.972,h+.067*wobble));
        stark=4.82*form*form*fade*flicker*tail;
        kern=stark*smoothstep(.413,.796,form)*(1.-smoothstep(.04,.44,h))*.349;
        grund=stark*.036;
      }else{
        float falloff=saturate(1-r);
        stark=falloff*falloff*(exp2(-a*27.-b*2.7)+exp2(-b*38.-a*2.3)+exp2(-r*22.));
        kern=exp2(-71*r)*.8;
      }
      return float4((o.c.rgb*stark+kern*lerp(1.,o.c.rgb,.21))*o.c.a,grund*o.c.a);
   }
   ENDCG
 }
 }
}
