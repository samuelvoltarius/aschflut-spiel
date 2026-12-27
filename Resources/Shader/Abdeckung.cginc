#ifndef ASCHFLUT_ABDECKUNG
#define ASCHFLUT_ABDECKUNG
// Ein Abdeckungssystem: _Art 34 = blickdichter Innenteil, _Art 35 = Seidenbahn davor.
// Kontur gespiegelt in Atelier/Abdeckung.cs. Die Deckung hängt an nichts außer der Kontur.
float _SeideNeu; // global: 1 mit --o55, sonst Stoffbild des Hauptstands
float4 _Deck;float _Eng,_Deckprobe,_Unterlage;
float InnenForm(float3 p){
 float a=abs(p.x);
 if(p.y>1.13){
  float v=smoothstep(-.05,.055,p.z);
  float oben=lerp(1.287,1.388+.034*smoothstep(.02,.09,a)-.077*smoothstep(.137,.195,a),v);
  return min(min(oben-p.y,p.y-lerp(1.244,1.232,v)),.232-a);
 }
 float bund=lerp(1.060,1.027,smoothstep(-.069,.06,p.z))+.022*smoothstep(.03,.17,a);
 return min(min(bund-p.y,p.y-(.838+.052*smoothstep(.075,.185,a))),.232-a);
}
// Seide und Schleier teilen Gewebe und Falten; nur Ton und Leuchten wechseln.
void Seidenton(float2 q,float t,float zug,float steil,inout float3 c,inout float3 emit,inout float r,inout float satin){
 float web=.94+.045*sin(q.x*2100.)*sin(q.y*2100.)+.05*sin(q.y*61.+2.3*sin(q.x*37.));
 c*=web;
 float w=sin(q.x*31.+1.7*sin(q.y*19.+.41*_Puls)-.53*_Puls);
 float fein=pow(saturate(.5+.5*sin(q.x*88.+6.*w+q.y*23.-.37*_Puls)),9.);
 // Mondseide: gedeckter Perlton mit Faltentiefe, kein Weiß. Das Leuchten sitzt in Saum und Schimmerfäden.
 float3 perle=lerp(float3(.215,.262,.352),float3(.330,.285,.262),.5+.5*w)*lerp(.46,1.,steil);
 c=lerp(c,perle*(.86+.14*web),t);
 emit+=t*(float3(.030,.040,.058)*(1.+.5*w)+float3(.20,.27,.38)*fein*.13+float3(.62,.47,.27)*zug*.34);
 r=lerp(r,.58,t);satin=lerp(satin,.42,t);
}
// Weiche Querfalten des Mieders in Stoffkoordinaten (Bahn 18 x 25 cm, q.x von der Mitte bis unter den Arm, q.y vom Heftrand zum Saum).
// Breite Falten (rund 5 cm) bleiben aus Spielentfernung sichtbar, die feinen blenden vorher aus. Am tiefsten in Taille und unter dem Arm.
float MiederOrt(float2 q){
 float taille=smoothstep(.34,.66,q.y)*(1.-.6*smoothstep(.90,1.,q.y)),arm=smoothstep(.55,.95,q.x)*smoothstep(.08,.30,q.y)*(1.-.6*smoothstep(.90,1.,q.y));
 return max(taille*(.80+.20*smoothstep(.2,.7,q.x)),arm);
}
float MiederBreit(float2 q){return sin(q.y*31.+2.2*sin(q.x*3.4+.5)+.9*sin(q.x*8.+q.y*5.))*(.72+.28*sin(q.x*6.+q.y*8.));}
float MiederFein(float2 q){return .00095*sin(q.y*58.+1.9*sin(q.x*4.3+.5)+.7*sin(q.x*11.))*(.6+.4*sin(q.x*7.+q.y*9.))+.00028*sin(q.y*97.+2.6*sin(q.x*3.1+2.)+.8*sin(q.x*17.));}
float MiederHoehe(float2 q,float nah,float fern){return MiederOrt(q)*(.0021*MiederBreit(q)*fern+MiederFein(q)*nah);}
// Steigung in Metern je uv. px: Größe des Bildpunkts in uv.
float2 Miederfalten(float2 q,float px){
 float nah=1.-smoothstep(.012,.035,px),fern=1.-smoothstep(.055,.10,px);if(fern<=0.)return 0.;
 const float e=.002;float h=MiederHoehe(q,nah,fern);
 return float2(MiederHoehe(q+float2(e,0.),nah,fern)-h,MiederHoehe(q+float2(0.,e),nah,fern)-h)/e;
}
// Faltental: etwas dunkler, damit die Falten auch im flachen Licht des Dorfs zu lesen sind.
float Miedertiefe(float2 q,float px){return .42*MiederOrt(q)*smoothstep(.05,.95,-MiederBreit(q))*(1.-smoothstep(.055,.10,px));}
// Faltenrücken auf dunklem Stoff: Schwarz lässt sich nicht weiter abdunkeln, dort fängt der Rücken etwas Licht.
float Miederruecken(float2 q,float px,float3 c){return 1.5*MiederOrt(q)*smoothstep(.25,.95,MiederBreit(q))*(1.-smoothstep(.04,.20,dot(c,float3(.3,.59,.11))))*(1.-smoothstep(.055,.10,px));}
// Helligkeit der matten Seide: dunkle Stoffe etwas heller, weiße gedämpft, sonst überstrahlen sie im Laternenlicht.
float Seidenhell(float3 c,float weiss){return lerp(1.10,weiss,smoothstep(.12,.55,dot(c,float3(.3,.59,.11))));}
// Weiße Seide im Laternenlicht: helle Lichter weich stauchen, damit die Falten lesbar bleiben. Dunkler Stoff bleibt unverändert.
float3 Seidenlicht(float3 col,float3 c){
 float w=smoothstep(.12,.45,dot(c,float3(.3,.59,.11))),l=dot(col,float3(.3,.59,.11)),u=max(0.,l-.34);
 return col*lerp(1.,(min(l,.34)+u/(1.+1.5*u))/max(l,.0001),w);
}
// Farbe des Innenteils; die Haut darunter ruft dieselbe Funktion (Rückfall bei Durchstich).
void Innenseide(float3 p,float rand,float nass,float steil,inout float3 c,inout float3 emit,inout float r,inout float metal,inout float satin){
 // Derselbe Stoff wie das Mieder (_Art 35): matte, dichte Seide. Von vorn ist der untere Teil als kurze Hose zu sehen.
 if(_SeideNeu>.5){satin=.34;r=.64;metal=.02;c=_Farbe.rgb*Seidenhell(_Farbe.rgb,.78);}else{satin=.72;r=.44;metal=.06;c=_Farbe.rgb;}
 float t=p.y>1.13?(p.x>0.?_Deck.x:_Deck.y):lerp(_Deck.w,_Deck.z,smoothstep(-.03,.03,p.z));
 // Eingearbeitetes Ornament statt aufgesetztem Fleck, nur wo die Wäsche gewählt sichtbar ist.
 if((p.y>1.13?_Lagen.x:_Lagen.y)>.5&&t<.99){float aS=0.,rS=r,mS=0.;stickerei(p,_Farbe.rgb,nass,.8*(1.-t)*smoothstep(.004,.02,rand),c,aS,rS,mS);}
 float lauf=smoothstep(0.,.3,t*1.3-.3*(.5+.5*sin(p.x*21.+p.y*33.)));
 float saum=1.-smoothstep(.0008,.0014,abs(rand-.0042));
 Seidenton(float2(p.x+.4*p.z,p.y),lauf,.35*saum,steil,c,emit,r,satin);
 c=lerp(c,float3(.51,.255,.075)*(1.-.5*lauf),saum*.72);metal=lerp(metal,.5,saum*(1.-lauf));
}
#endif
