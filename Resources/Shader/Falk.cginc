#include "Tragefalten.cginc"
float _ReiseKopf,_Halsnaht;
#include "Zunfttuch.cginc"
// Local material response for the clothed traveller. Position in binding
// pose is baked into UV1/UV2 so seams do not float when an arm turns.
float Kordel(float d,float mitte,float breite){
    float px=max(1e-5,fwidth(d)*.62);
    return 1.-smoothstep(max(0.,breite-px),breite+px,abs(d-mitte));
}
float NahtFaden(float d,float frequenz){
    float a=abs(frac(d*frequenz)-.5);
    float px=saturate(fwidth(d)*frequenz);
    return lerp(1.-smoothstep(.225,.335+px*.45,a),.56,px);
}
float3 GewebeNormal(float3 welt,float3 N,float h){
    float3 dx=ddx(welt),dy=ddy(welt);
    float3 t=cross(dy,N),b=cross(N,dx);
    float det=dot(t,dx);
    float3 n=(ddx(h)*t+ddy(h)*b)*sign(det)/max(1e-9,abs(det));
    return normalize(N-n*min(1.,.28/max(.001,length(n))));
}
float3 Hautrelief(float3 N,float3 welt,float2 uv,float2 tex){
    float3 a=ddx(welt),b=ddy(welt);
    float2 s=ddx(uv),t=ddy(uv);
    float3 r=cross(b,N),u=cross(N,a);
    float3 T=r*s.x+u*t.x,B=r*s.y+u*t.y;
    float bez=max(dot(T,T),dot(B,B));
    float3 relief=(T*tex.x+B*tex.y)*rsqrt(max(1.e-19,bez));
    float grenze=1.-smoothstep(.018,.056,max(length(s),length(t)));
    return normalize(N+relief*(grenze*sign(dot(a,r))));
}
void Falke(float3 p,float2 uv,float3 welt,float3 V,inout float3 N,inout float3 c,
           inout float r,inout float metal,inout float skin,inout float3 emit){
    float breite=length(fwidth(p));
    float licht=saturate(dot(V,N));
    float3 basis=_Farbe.rgb;
    if(_Art==50){
        // Face and hands. Diffuse is imported as sRGB. Normal and gloss are
        // linear. Normal reorientation uses the actual UV chart, even at seams.
        float3 teint=tex2D(_Teint,uv).rgb;
        // Am Hals stoßen zwei Kartenteile mit verschiedener Helligkeit aneinander; eigene Figuren gleichen das an.
        float hals=_Halsnaht*smoothstep(1.44,1.49,p.y)*(1.-smoothstep(1.638,1.668,p.y+.95*max(0.,p.z-.03)));
        teint=lerp(teint,float3(.150,.054,.029)*(.86+.14*saturate(dot(teint,8.))),.97*hals);
        float2 relief=(tex2D(_Spitze,uv).rg*2.-1.)*(1.-.9*hals);
        float glanz=lerp(tex2D(_FalkGlanz,uv).r,.42,.9*hals);
        float kopf=smoothstep(1.515,1.63,p.y);
        float vorne=smoothstep(.058,.112,p.z);
        float2 auge=(float2(abs(p.x),p.y)-float2(.03625,1.69739))/float2(.027,.016);
        float tiefe=exp(-dot(auge,auge)) * vorne;
        float2 lippe=float2(p.x,p.y-1.626)/float2(.026,.010);
        float mund=exp(-dot(lippe,lippe))*vorne;
        float schatten=1.-.24*tiefe-.14*(1.-smoothstep(1.52,1.61,p.y))*smoothstep(1.45,1.51,p.y);
        c=lerp(teint,teint*float3(1.075,.926,.924),mund);
        c*=float3(.82,.80,.795)*schatten;
        c*=(_ReiseKopf>1.5)?float3(.875,.795,.772):(_ReiseKopf>.5)?float3(1.09,1.135,1.16):1.;
        N=Hautrelief(N,welt,uv,relief*lerp(.30,.48,kopf));
        r=clamp(.65-.225*glanz+.037*tiefe-.035*mund,.402,.762);
        // Eigener Hautton: die Karte liefert nur noch Zeichnung, den Farbton gibt dieselbe Reihe wie bei den Frauen.
        // Helle Töne brennen in der Sonne sonst aus; dunkle bleiben, wie sie sind.
        float hellton=smoothstep(.25,1.05,_Hautton.r);float3 grund=float3(.57,.325,.215)*lerp(1.,float3(.41,.375,.345),hellton);
        if(_Hautton.a>.5)c=grund*pow(max(.02,dot(teint,float3(.35,.45,.2))*12.2),lerp(.62,.80,hellton))*lerp(1.,float3(1.05,.84,.85),mund)*schatten;
        if(_Hautton.a>.5){float3 haarton=_Haar.rgb/max(.05,_Hautton.rgb);Kopfhaut(p,dot(teint,float3(.35,.45,.2)),grund,haarton,c);Bartansatz(p,haarton,c);}
        Eigenton(p,c,r);Altern(p,welt,N,c,r);
        skin=1.;
    }else if(_Art==51||_Art==52){
        float2 aug=float2(abs(p.x)-.036263,p.y-1.697392);
        float2 d=aug/.0058;
        float radius=length(d);
        float innen=1.-smoothstep(.002,.013,abs(aug.x));
        float3 weiss=lerp(float3(.168,.102,.089),float3(.261,.230,.202),innen);
        float w=atan2(d.y,d.x);
        float strahl=.795+(.13*sin(w*34.+radius*6.)+.095*sin(w*61.-radius*4.))*(1.-smoothstep(.15,.55,breite/.0058));
        float pupil=smoothstep(.421,.506,radius);
        float ring=1.-.84*smoothstep(.735,.972,radius);
        float3 iris=lerp(float3(.002,.0017,.0014),lerp(float3(.118,.052,.022),float3(.066,.031,.011),smoothstep(.43,.64,radius))*strahl*ring,pupil);
        float m=_Art==52?saturate(smoothstep(.4,.99,1.-radius)*.2+1.-smoothstep(.925,1.055,radius)):0.;
        iris=lerp(iris,dot(iris,float3(.35,.45,.2))*_Augenton.rgb*3.4,_Augenton.a);
        c=lerp(weiss,iris,m);
        c*=1.-.529*smoothstep(-.0008,.0055,aug.y);
        c*=.81+.19*smoothstep(.0,.004,.014-abs(aug.x));
        float2 punkt=float2(sign(p.x)*d.x,d.y);
        float glint=1.-smoothstep(.045,.174,length(punkt-float2(-.26,.36)));
        glint+=.4*(1.-smoothstep(.032,.122,length(punkt-float2(-.073,.30))));
        emit+=glint*m*float3(.47,.44,.395);
        r=lerp(.42,.302,m);
    }else if(_Art==53){
        Haarschnitt(p);
        float lokal=Faser(p.xy*93.+p.yz*113.);
        // Feine Strähnen verschwinden mit dem Abstand im Mittelwert, sonst flimmert vor allem weißes Haar.
        float grob=smoothstep(.0005,.0018,breite),weiss=smoothstep(.10,.45,dot(basis,float3(.35,.45,.2)));
        float haar=lerp(Faser(float2(79.*p.y,417.*p.x+184.*p.z)),.5,.75*grob);
        float nah=1.-smoothstep(.00035,.0016,breite);
        float adern=sin(7000.*p.x+4577.*p.z+38.*lokal);
        c=basis*(.68+.54*haar);
        if(_ReiseKopf>1.5)c+=float3(.055,.059,.059)*smoothstep(.52,.96,haar);
        c*=lerp(.65+.24*licht+.21*lokal+.109*adern*nah,.80+.06*lokal+.05*adern*nah,weiss);
        r=.698+.099*haar;
        N=GewebeNormal(welt,N,nah*.000054*adern);N=normalize(N+V*(.35+1.9*weiss)*lerp(.6,1.,grob));r=lerp(r,.93,weiss);
    }else{
        float2 f=float2(p.x+.511*p.z,p.y+.173*p.z);
        float makro=Faser(f*19.+.38);
        float masche=Faser(f*368.+.06)-.5;
        float knick=sin(273.*p.y+31.*p.x+11.*makro+20.*p.z);
        float narbe=(Faser(f*109.)-.5)*.81+masche*.19;
        float fein=1.-smoothstep(.00046,.0038,breite);
        float2 ton=sin(f*float2(3870.,3487.)+makro);
        float garn=fein*ton.x*ton.y;
        float naht=0.,saum=0.,stich=0.;
        float3 hell=float3(.40,.235,.085);
        float riemen=0.,schnalle=0.;
        if(_Art==54||_Art==55){
            // Flax and wool have wide lobes. Woven borders remain in the
            // neutral pose and shrink to a single thread at a distance.
            float arm=smoothstep(.153,.216,abs(p.x));
            float oeffnung=abs(p.x)-.013-(1.46-p.y)*.083;
            float blende = Kordel(oeffnung,0.,.009)*(1.-arm)*smoothstep(.08,.106,p.z)*(1.-smoothstep(1.34,1.38,p.y))*smoothstep(1.09,1.15,p.y);
            float abschluss=_Art==54?1.044:.35;
            float kante=Kordel(p.y,abschluss,.012);
            naht=blende+kante;
            stich=NahtFaden(p.x+p.z,104.)*Kordel(p.y,abschluss,.0019);
            stich+=NahtFaden(p.y,91.)*blende*Kordel(oeffnung,0.,.0018);
            float huegel=1.-smoothstep(.001,.006,breite);
            c=basis*(.805+.26*makro+.122*masche+.08*garn+.093*knick*huegel);
            c=lerp(c,basis*.4,saturate(naht));
            float wellen=sin(351.*(p.y+.12*p.x)+.98*sin(11.*p.y+22.*p.z));
            float kette=abs(cos(94.*(p.x+p.z)+.68*wellen));
            float rand=Kordel(p.y,1.545,.003)*smoothstep(1.4,1.51,p.y);
            float falt=sin(47.*p.y+8.*sin(4.4*p.y+7.*p.x)+12.*p.z+makro);
            float armzug=exp(-394.*abs(p.x*p.x-.0961))*smoothstep(.95,1.23,p.y);
            float streifen=Kordel(abs(p.x)-.048,.0,.0048)*smoothstep(.132,.157,p.z)*smoothstep(1.09,1.18,p.y)*(1.-smoothstep(1.324,1.345,p.y));
            c=lerp(c,c*.71+hell*.142,saturate(rand*.66+streifen*.38));
            c*=.87+.111*falt+.145*makro+.052*wellen*fein-.086*kette*fein;
            c*=1.-.086*armzug;
            
            float brokat=Kordel(abs(frac((p.x+p.z)*26.+.31*sin(92.*p.y))-.5),.30,.041);
            float zier=smoothstep(.48,.55,p.y)*(1.-smoothstep(.56,.64,p.y))*saturate(-.02+.72*fein);
            c=lerp(c,c*1.72+.012,zier*brokat);
            float schaft=smoothstep(.98,1.09,p.y)*(1.-smoothstep(1.345,1.385,p.y))*smoothstep(.195,.263,abs(p.x));
            c*=1.-.128*schaft*abs(sin(72.*p.y+23.*p.x+9.*p.z));
            stich+=.22*schaft*NahtFaden(p.y+.21*p.x,128.)*fein;
            naht+=.25*streifen+.7*rand;
            c=lerp(c,hell,saturate(stich)*.56);
            r=.832-.048*makro;
            if(_Art==54)Startstoff(p,c,r);
        }else if(_Art==58){
            // Age of the metal follows the forged surface in bind pose.
            float fleck=Faser(f*47.+1.78*makro)+.34*narbe;
            float lange=Faser(float2(8.*f.x+2.6*f.y,89.*f.y-.7*f.x)+.33*fleck);
            float schliff=sin(733.*f.y+52.*f.x+11.*fleck)*(.206+.794*fein);
            float innen=1.-smoothstep(.117,.353,abs(p.x));
            float haupt=smoothstep(1.11,1.17,p.y)*(1.-smoothstep(1.32,1.35,p.y))*smoothstep(.086,.145,p.z)*innen;
            float wappen=abs(p.y-1.249)+.31*abs(p.x);
            float kerbe=(Kordel(wappen,.075,.0013)+Kordel(wappen,.080,.00097))*haupt;
            float eisen=lerp(.72,.93,smoothstep(.15,.43,fleck));
            float anlauf=pow(1.-saturate(dot(V,N)),3.);
            c=basis*(.798+.295*makro+.215*narbe+.115*lange+.065*schliff);
            c*=lerp(float3(.82,.67,.53),float3(1.,1.,1.),smoothstep(.10,.398,fleck));
            c=lerp(c,c*.38,saturate(kerbe));
            c+=float3(.015,.016,.018)*anlauf;
            r=clamp(.431+.102*narbe+.087*lange-.114*makro+.048*schliff,.264,.685);metal=eisen;
            naht+=.31*kerbe-.25*schliff;
        }else{
            float mitte=abs(p.x);
            float brust = _Art==56?1.:0.;
            float vorn=smoothstep(.022,.071,p.z);
            float nieten=0.;
            if(brust>.5){
                float joch=1.36+min(.06,mitte*.405);
                float band=Kordel(p.y,joch,.012)+Kordel(p.y,1.129,.008);
                float seite=Kordel(mitte,.148,.014);
                float linie=Kordel(mitte,.012,.009);
                float spitze=abs(p.y-1.298)+mitte*1.333;
                float rauten=Kordel(spitze,.039,.0038)+Kordel(spitze,.059,.0024);
                riemen=saturate(band+seite+linie*(1.-smoothstep(1.193,1.23,p.y)));
                stich=saturate(rauten*vorn+NahtFaden(p.x,85.)*band*Kordel(p.y,joch,.0018)+
                   NahtFaden(p.y,93.)*Kordel(mitte,.145,.0015));
                nieten=Kordel(frac((p.y+.02)*14.),.5,.071)*Kordel(mitte,.147,.0046);
                schnalle=max(0.,vorn*Kordel(spitze,.011,.007));
                saum=Kordel(p.y,1.087,.012);
            }else{
                float hoehe=_Art==57?1.027:.276;
                riemen=Kordel(p.y,hoehe,.026);
                stich=NahtFaden(p.x+p.z,94.)*Kordel(abs(p.y-hoehe),.019,.0016);
                saum=Kordel(p.y,hoehe,.003);
            }
            float leder=saturate(nieten+schnalle);
            c=basis*(.842+.22*makro+.27*narbe+.028*knick*fein);
            c=lerp(c,basis*.52,saturate(.91*riemen+.63*saum));
            c=lerp(c,hell,saturate(stich)*.71);
            c=lerp(c,float3(.51,.253,.061),leder);
            metal=.79*leder;
            r=.611+.144*narbe-.23*leder;
        }
        float h=fein*(.00019*garn+.00043*narbe)+.00031*stich+.00088*riemen+.00055*naht+.0003*saum+.00077*schnalle;
        Zunfttuch(p,f,breite,c,r,metal,h);
        N=GewebeNormal(welt,N,h);
    }
}
