// Berufskleidung (O12, Z83): eigene Webart je Beruf, Abnutzung, Flicken, Arbeitsspuren und Rangborte.
// Hängt am Ende von Falke() und arbeitet nur in der Bindehaltung. Ohne gesetzten Beruf (_Zunft.x = 0) ändert sich nichts.
// Zahlen setzt Atelier/Zunfttuch.cs. Reihenfolge der Berufe: siehe Zunfttuch.Beruf.
float4 _Zunft;        // Beruf, Rang 0 bis 3, Abnutzung 0 bis 1, Saat der Person
float4 _ZunftFaden;   // Garnfarbe der Borte, w = Flicken 0 bis 3
float4 _ZunftSpur;    // Farbe der Arbeitsspuren, w = Stärke
float4 _ZunftEllbogen,_ZunftKnie,_ZunftHand; // Bindehaltung, rechte Seite als Betrag
float ZLinie(float d,float halb,float px){return 1.-smoothstep(halb,halb+px,abs(d));}
float ZStrecke(float2 p,float2 a,float2 b){float2 d=b-a;return length(p-a-d*saturate(dot(p-a,d)/dot(d,d)));}
// Periodische Muster laufen in der Ferne auf ihren Mittelwert aus.
float ZNah(float px,float periode){return 1.-smoothstep(.16,.46,px/periode);}
// Zunftzeichen als Abstand in Einheiten des Kreises. Klein gestickt, links auf der Brust.
float ZZeichen(float2 q,int b){
    float d=9.;
    if(b==1||b==7){ // Ähre, beim Müller mit Mühlkreuz
        if(b==7){float2 a=abs(q);d=min(abs(length(q)-.62)-.07,min(a.x,a.y)-.07);d=max(d,length(q)-.69);}
        else{d=ZStrecke(q,float2(0,-.7),float2(0,.62))-.05;[unroll]for(int i=0;i<4;i++){float2 k=float2(abs(q.x)-.17,q.y-.48+.27*i);k=float2(k.x*.8-k.y*.6,k.x*.6+k.y*.8);d=min(d,length(k*float2(1.,.55))-.095);}}
    }else if(b==2){ // Brezel
        float2 a=float2(abs(q.x),q.y);d=min(abs(length(a-float2(.31,.12))-.30),ZStrecke(a,float2(.12,-.12),float2(.42,-.5)))-.075;
    }else if(b==3){ // Schlüssel
        d=min(abs(length(q-float2(0,.42))-.2),ZStrecke(q,float2(0,.22),float2(0,-.68)))-.07;d=min(d,min(ZStrecke(q,float2(0,-.62),float2(.3,-.62)),ZStrecke(q,float2(0,-.38),float2(.22,-.38)))-.07);
    }else if(b==4){ // Krug
        float2 a=abs(q-float2(-.1,-.05))-float2(.3,.42);d=max(a.x,a.y);d=min(d,abs(length((q-float2(.33,-.02))*float2(1.,.8))-.2)-.06);
    }else if(b==5){ // Haus
        float2 a=abs(q-float2(0,-.25))-float2(.36,.3);d=min(abs(max(a.x,a.y)),ZStrecke(float2(abs(q.x),q.y),float2(0,.58),float2(.55,.06)))-.07;
    }else if(b==6){ // Botenhorn
        d=max(abs(length(q-float2(0,.2))-.5)-.05-.11*saturate(q.x+.5),q.y-.24);d=min(d,length(q-float2(.5,.3))-.17);
    }else{ // Waage
        float2 a=float2(abs(q.x),q.y);d=min(ZStrecke(q,float2(0,.6),float2(0,-.6)),ZStrecke(a,float2(0,.45),float2(.55,.45)))-.055;
        d=min(d,max(abs(length(a-float2(.5,.05))-.24)-.055,a.y-.06));d=min(d,ZStrecke(a,float2(0,-.6),float2(.28,-.6))-.055);
    }
    return d;
}
// Farbfaktor und Höhe der Webart. x = Farbe um 1, y = Relief um 0, z = Anteil der zweiten Garnfarbe.
float3 ZWebart(int b,float2 f,float px,bool hose){
    float2 g=hose?f*1.25:f;px*=hose?1.25:1.;float3 w=float3(1,0,0);
    if(b==1){ // grober Köper mit breiten Kettstreifen
        float k=sin(6.2832*(g.x+g.y)/.0052)*ZNah(px,.0052);
        float s=smoothstep(.36,.40,abs(frac(g.x/.038)-.5));w=float3(1.+.10*k,k,.42*s);
    }else if(b==2){ // Fischgrat
        float zick=abs(frac(g.x/.022)-.5)*.022,n=ZNah(px,.0044);
        float k=sin(6.2832*(g.y+zick*1.7)/.0044)*n;float grat=ZLinie(zick,.0006,px)*ZNah(px,.011);w=float3(1.+.085*k-.10*grat,k-.6*grat,0);
    }else if(b==3){ // gesteppte Rauten
        float2 q=float2(g.x+g.y,g.x-g.y)/.052;float2 a=abs(frac(q)-.5);float d=min(a.x,a.y)*.052;float n=ZNah(px,.03);
        float naht=ZLinie(d,.0011,px)*n,bauch=smoothstep(0.,.016,d)*n;w=float3(.90+.15*bauch-.24*naht,1.7*bauch-1.5*naht,0);
    }else if(b==4){ // Karo aus zwei Garnen
        float2 a=smoothstep(.22,.26,abs(frac(g/.030)-.5));float faden=sin(6.2832*(g.x-g.y)/.0036)*ZNah(px,.0036);
        w=float3(1.+.05*faden,.5*faden,.30*(a.x+a.y)*(.8+.2*faden)*ZNah(px,.05));
    }else if(b==5){ // melierte Wolle mit Noppen
        float n=ZNah(px,.006);float noppe=smoothstep(.70,.84,Faser(g*310.+3.));float wolk=Faser(g*float2(74.,160.))-.5;
        w=float3(1.+.26*wolk,.9*noppe*n+wolk*.5,.55*noppe*n);
    }else if(b==6){ // schmale Schrägstreifen
        float t=frac((g.x*.55+g.y)/.019);float s=(smoothstep(.0,.06,t)-smoothstep(.22,.28,t))*ZNah(px,.019);
        float k=sin(6.2832*(g.y-g.x)/.0034)*ZNah(px,.0034);w=float3(1.+.06*k,.6*k+.5*s,.5*s);
    }else if(b==7){ // Drillich mit Längsrippen
        float k=cos(6.2832*g.x/.0085)*ZNah(px,.0085);w=float3(1.+.10*k,1.2*k,0);
    }else{ // Damast: Rautenranke, matt auf glänzend
        float2 q=g/float2(.044,.062);q.x+=.5*fmod(floor(q.y)+64.,2.);q=frac(q)-.5;float d=abs(q.x)+abs(q.y);
        float n=ZNah(px,.03);float s=(ZLinie(d-.40,.028,px/.05)+ZLinie(d-.17,.05,px/.05)+ZLinie(length(q)-.05,.03,px/.05))*n;w=float3(1.+.05*s,.7*s,.34*saturate(s));
    }
    return w;
}
void Zunfttuch(float3 p,float2 f,float breite,inout float3 c,inout float r,inout float metal,inout float h){
    if(_Zunft.x<.5)return;
    int b=(int)(_Zunft.x+.5);float rang=_Zunft.y,ab=_Zunft.z,saat=_Zunft.w,px=max(1e-5,breite*.6);
    bool tuch=_Art==54||_Art==55;bool hose=_Art==55;
    float3 m=float3(abs(p.x),p.yz);float seite=p.x<0.?-1.:1.;
    float wolke=Faser(f*41.+saat*7.3),korn=Faser(f*230.+saat*3.1);
    float hell=dot(c,float3(.3,.59,.11));
    // ---- Webart ----
    if(tuch){
        float3 w=ZWebart(b,f+saat*.013,px,hose);
        c*=w.x;c=lerp(c,lerp(c*.42,_ZunftFaden.rgb*.55+c*.35,b==4||b==1?.35:.75),w.z);
        h+=.00024*w.y;r=saturate(r+(b==8?-.17*w.z:0.));
    }
    // ---- Abnutzung: Stellen, die sich am Tisch, am Sack und beim Knien reiben ----
    float arm=smoothstep(.17,.24,m.x);
    float3 de=(m-_ZunftEllbogen.xyz)/float3(.062,.066,.075),dk=(m-_ZunftKnie.xyz)/float3(.062,.085,.09);
    float ell=exp(-dot(de,de))*arm*smoothstep(.03,-.02,p.z-_ZunftEllbogen.z);
    float knie=exp(-dot(dk,dk))*(1.-arm)*smoothstep(-.03,.02,p.z-_ZunftKnie.z);
    float bund=1.-smoothstep(.0,.045,length(m-_ZunftHand.xyz)-.045);
    float saum=(_Art==54?ZLinie(p.y-1.044,.006,.03)*(1.-arm):0.)+bund*arm;
    float schulter=exp(-pow((p.y-1.49)/.035,2.))*smoothstep(.06,.10,m.x)*(1.-smoothstep(.17,.21,m.x));
    float stelle=saturate(1.15*ell+1.05*knie+.75*saum+.45*schulter);
    if(tuch){
        float duenn=saturate(1.7*ab*stelle+.55*(wolke-.5)*stelle-.12)*smoothstep(.05,.3,ab);
        float3 blass=lerp(hell.xxx,c,.45)*1.42+.018;
        c=lerp(c,blass,.72*duenn);
        // Ganze Fläche verschossen, Falten behalten Farbe.
        c=lerp(c,lerp(hell.xxx,c,.6)*(1.02+.16*wolke),.42*ab);
        float faden=sin(6.2832*f.y/.0021)*ZNah(px,.0021)*duenn;
        c*=1.+.13*faden;h+=.00016*faden-.00022*duenn;r=saturate(r+.05*ab);
        // Ausgefranster Rand: unregelmäßige helle Fadenenden
        c=lerp(c,blass*1.05,.7*ab*saturate(saum)*smoothstep(.52,.70,Faser(float2((p.x+p.z)*420.,p.y*60.)+saat)));
        // ---- Flicken: höchstens drei, mit umlaufendem Stich ----
        int anzahl=(int)(_ZunftFaden.w+.5);
        float3 naht=float3(.33,.27,.18);
        [unroll]for(int i=0;i<3;i++){
            if(i>=anzahl)break;
            float s=frac(saat*.37+i*.5)<.5?1.:-1.;
            // Erst ein Knie, dann ein Ellbogen, dann das andere Knie
            float3 o=i==1?_ZunftEllbogen.xyz:_ZunftKnie.xyz;o.y+=i==2?.035:.006;if(i==2)s=frac(saat*.37)<.5?-1.:1.;
            if(seite!=s||(i==1?p.z>o.z+.006:p.z<o.z-.006)||(i==1?m.x<.2:m.x>.24))continue;
            float dreh=.16*sin(saat*9.+i*2.1);float2 q=float2(m.x-o.x,p.y-o.y);q=float2(q.x*cos(dreh)-q.y*sin(dreh),q.x*sin(dreh)+q.y*cos(dreh));
            float2 a=abs(q)-float2(.034,.041)*(1.+.12*sin(saat*5.+i));float d=max(a.x,a.y)+.0016*sin(q.y*310.+q.x*270.);
            float auf=1.-smoothstep(-px,px,d);if(auf<=0.)continue;
            float gewebe=sin(6.2832*(q.x-q.y)/.0042)*ZNah(px,.0042);
            float3 fl=(i==0?c.gbr*.55+hell*.42:i==1?hell*float3(1.05,.86,.62):hell*float3(.70,.78,.86))*(.94+.09*gewebe+.16*(korn-.5));
            float lauf=a.x>a.y?q.y:q.x;float stich=ZLinie(d+.0048,.0008,px)*smoothstep(.18,.30,abs(frac(lauf/.0072)-.5))*ZNah(px,.012);
            c=lerp(c,fl,auf);c=lerp(c,naht,stich*.85);c*=1.-.35*ZLinie(d,.0007,px);
            h+=auf*.0005+.0004*stich+.00012*gewebe*auf;r=lerp(r,.86,auf);
        }
    }else if(_Art!=58){
        // Leder und Stiefel: Schrammen auf den Kanten, trockene Knickfalten, Schmutz von unten
        float stiefel=1.-smoothstep(.30,.36,p.y);
        float schramme=smoothstep(.66,.80,Faser(float2(f.x*90.+f.y*24.,f.y*310.)+saat*2.))*(.35+.65*wolke);
        c=lerp(c,lerp(hell.xxx,c,.6)*1.9+.012,saturate(ab*(.62*schramme+.25*stiefel*smoothstep(.55,.75,wolke))));
        float knick=ZLinie(frac(p.y/.031+.10*wolke)-.5,.05,px/.031)*stiefel*smoothstep(.09,.13,p.y)*(1.-smoothstep(.20,.26,p.y));
        c*=1.-.30*ab*knick;h-=.0004*ab*knick;r=saturate(r+.12*ab);
    }
    // ---- Spuren der Arbeit ----
    float vorn=smoothstep(.02,.09,p.z),ort=0.;
    float unten=1.-smoothstep(.05,.34,p.y+.10*(wolke-.5));
    float aermel=arm*(1.-smoothstep(.02,.20,length(m-_ZunftHand.xyz)-.03));
    float brust=vorn*smoothstep(.62,.95,p.y)*(1.-smoothstep(1.28,1.42,p.y))*(1.-arm);
    if(b==2||b==7)ort=.85*aermel+.72*brust+.35*knie+.25*schulter;             // Mehl
    else if(b==1)ort=1.0*unten+.95*knie+.30*aermel;                           // Erde
    else if(b==3)ort=.55*aermel+.50*brust+.30*schulter+.25*unten;             // Staub und Fett der Lasten
    else if(b==4)ort=.40*aermel+.62*brust*smoothstep(.50,.66,wolke);          // Bier und Soße
    else if(b==6)ort=1.05*unten+.40*knie+.18*schulter;                        // Straßenstaub
    else ort=.70*unten+.20*aermel;
    // Staub liegt als feiner Schleier und läuft weich aus, ohne Fleckenränder. Nur Bier und Soße beim Wirt (4) bleiben Flecken.
    float fleck=b==4?smoothstep(.34,.72,wolke*.72+korn*.28+.20*ort):saturate(.52+.16*(wolke-.5)+.42*(korn-.5));
    float spur=saturate(ort*fleck*(.45+.75*ab))*_ZunftSpur.w*(_Art==58?.3:1.);
    c=lerp(c,_ZunftSpur.rgb*(.80+.4*korn),spur);r=lerp(r,.93,.7*spur);metal*=1.-.8*spur;h+=.00006*spur*(korn-.5);
    // ---- Rang: Borte an Ärmel und Saum, Zunftzeichen auf der Brust. Am Halstuch folgt keine Höhe dem Rand, dort keine Borte ----
    if(rang<.5||!tuch)return;
    float matt=1.-.45*ab,band=0.,zier=0.,laengs=0.;
    if(!hose){
        float hd=length(m-_ZunftHand.xyz)-.062;
        float sa=p.y-1.066;
        bool amArm=arm>.5;float d=amArm?hd:sa;
        laengs=amArm?p.y+p.z:atan2(p.x,p.z+.02)*.13;
        float halb=rang<1.5?.0022:rang<2.5?.0085:.0125;
        band=ZLinie(d,halb,px);
        if(rang>1.5){
            float zick=abs(frac(laengs/.016)-.5)*2.;
            zier=rang<2.5?ZLinie(d-(zick-.5)*.009,.0012,px)*ZNah(px,.012):
                 saturate(ZLinie(abs(d)-.0098,.0011,px)+ZLinie(abs(d/.0075)+zick-.72,.13,px/.0075)*ZNah(px,.012)+ZLinie(length(float2((zick-1.)*.008,d)),.0017,px)*ZNah(px,.012));
        }
        // Links aus Sicht der Person, unterhalb des Schlüsselbeins
        float2 q=(float2(p.x,p.y)-float2(.088,1.352))/.021;q.x=-q.x;
        if(p.z>.04&&!amArm&&dot(q,q)<1.7){
            float kreis=length(q);float ring=rang>1.5?ZLinie(kreis-1.02,.07,px/.021):0.;
            float feld=1.-smoothstep(1.,1.+px/.021,kreis);float bild=(1.-smoothstep(0.,max(.03,px/.021),ZZeichen(q,b)));
            c=lerp(c,c*.45,feld*.8);float g=saturate(bild+ring);
            c=lerp(c,_ZunftFaden.rgb*matt,g);h+=.0004*g;r=lerp(r,rang>2.5?.40:.66,g);metal=lerp(metal,rang>2.5?.72*matt:0.,g);
        }
    }
    float3 grundband=rang<1.5?_ZunftFaden.rgb*matt:c*.40;
    float zwirn=.88+.24*sin(6.2832*(laengs*1.)/.0024)*ZNah(px,.0024);
    c=lerp(c,grundband*(rang<1.5?zwirn:1.),band);c=lerp(c,_ZunftFaden.rgb*matt*zwirn,zier);
    h+=.00035*band+.0004*zier;metal=lerp(metal,rang>2.5?.74*matt:0.,zier);r=lerp(r,rang>2.5?.38+.2*ab:.70,saturate(zier));
}
