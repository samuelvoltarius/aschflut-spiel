using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 public bool Reitet {get; private set;}
 public Vector2 ReitTempo {get; private set;}
 public float ReitPhase {get; private set;}
 public bool ReitScheut=>reitSchreck>0;
 public float ReitBlend {get; private set;}
 bool reitAbstieg;
 public Erschoepfung.Zustand ReitAusdauer=>k.reitKraft??(k.reitKraft=new Erschoepfung.Zustand{lang=Clamp01(k.reittierErschoepfung)});
 public Erschoepfung.Zustand ReitAusdauer2=>k.reitKraft2??(k.reitKraft2=new Erschoepfung.Zustand{lang=Clamp01(k.reittierErschoepfung2)});
 public float ReitErschoepfung {get=>ReitAusdauer.lang;private set{ReitAusdauer.lang=Clamp01(value);k.reittierErschoepfung=ReitAusdauer.lang;}}
 public Func<Vector2,Vector2> ReitLuft;
 Vector2 freiTempo1,freiTempo2; float freiSchreck1,freiSchreck2;
 public Vector2 ReitFreiTempo1=>freiTempo1; public Vector2 ReitFreiTempo2=>freiTempo2;
 public Vector2 ReitEinstieg {get; private set;}
 public Func<Vector2,float> ReitWassertiefe;
 float reitSchreck, reitHinweisBis, reitSucheAb=-1;
 public string ReitPlatzDiagnose {get; private set;}
 // Two 0.95 m body radii plus margin: the two mounts never share or overlap a spot.
 const float ReitTierAbstand=2.3f;
 // True if a step from a to b would bring the mount nearer to the other one inside the minimum distance.
 static bool ReitZuNah(Vector2 a,Vector2 b,Vector2 andere){
   float neu=Vector2.Distance(b,andere);
   return neu<ReitTierAbstand&&neu<Vector2.Distance(a,andere)-.0001f;
 }
 // Local ground: x = wetness, y = snow, z = ice, w = heat, all normalized.
 public Func<Vector2,Vector4> ReitBoden;
 // Approximate kg per owned item and resource unit; Chronik has no mass metadata.
 static readonly float[] ReitSlotKg={8f,1.5f,1.8f,2.5f,1.2f,3.8f};
 static readonly float[] ReitStoffKg={.20f,.30f,.05f,.12f,.35f,.45f};
 public float ReitLast{get{float kg=70+6;foreach(var o in s.besitz)if(o!=null)kg+=ReitSlotKg[Clamp(o.slot,0,5)];if(s.vorrat!=null)for(int i=0;i<Min(6,s.vorrat.Length);i++)kg+=Max(0,s.vorrat[i])*ReitStoffKg[i];return kg;}}
 public float ReitMasse=>k.reittierArt==0?380f:520f;
 public float ReitTragkraft=>k.reittierArt==0?135f:240f;
 public float ReitKraft=>k.reittierArt==0?2100f:2700f;
 public float ReitBremse=>k.reittierArt==0?3200f:3550f;
 public string ReitGang=>ReitTempo.magnitude<.15f?"Stand":ReitTempo.magnitude<3?"Schritt":ReitTempo.magnitude<5.4f?"Trab":"Galopp";
 public void ReitOrtSichern(){
   if(!g.Bruch||probe||k.reittierBekannt&&k.reittierZweiBekannt)return;
   if(k.zeit<reitSucheAb)return;
   reitSucheAb=k.zeit+4; // failed searches are retried, not repeated each render frame
   int raum=0,waerme=0,wasser=0,gegner=0,zugang=0,paar=0;
   bool Sicher(Vector2 q,float radius,float abstand){
     if(!g.Frei(q,radius,Offen)){raum++;return false;}
     if(ReitBoden!=null&&ReitBoden(q).w>.10f){waerme++;return false;}
     if(ReitWassertiefe!=null&&ReitWassertiefe(q)>.25f){wasser++;return false;}
     foreach(var m in k.gegner)if(m.hp>0&&Vector2.Distance(m.ort,q)<abstand){gegner++;return false;}
     bool seitlich=false;
     for(int i=0;i<8;i++){
       var seit=q+Richtung(i*PI/4)*1.35f;
       if(g.Frei(seit,.36f,Offen)&&Abs(g.Hoehe(seit)-g.Hoehe(q))<=.5f&&g.Direkt(seit,q,.34f,Offen)&&
          (ReitWassertiefe==null||ReitWassertiefe(seit)<=.25f)){seitlich=true;break;}
     }
     if(!seitlich){zugang++;return false;}
     return true;
   }
   bool Zweiter(Vector2 q,out Vector2 ziel){
     foreach(float r in new[]{3.2f,4.4f,6f,8f})for(int i=0;i<8;i++){
       var test=q+Richtung(i*PI/4)*r;
       if(Vector2.Distance(test,q)>=ReitTierAbstand&&Sicher(test,1.1f,12)){ziel=test;return true;}
     }
     ziel=default;return false;
   }
   if(k.reittierBekannt){
     if(Zweiter(k.reittierOrt,out var zweiter)){k.reittierOrt2=zweiter;k.reittierWinkel2=0;k.reittierZweiBekannt=true;geaendert=true;}
   }else{
     Vector2 best=default,best2=default;float score=float.MaxValue;
     for(int i=0;i<12;i++)for(int j=-3;j<=3;j++){
       var q=Vector2.Lerp(g.zones[0].P,g.zones[16].P,.42f+i*.035f)+new Vector2(0,j*1.2f);
       float wert=Abs(j)*2+i*.2f;if(wert>=score)continue;
       // Clearance fields can be saturated at two metres; 1.5 m still exceeds the 0.95 m riding radius.
       if(!Sicher(q,1.5f,14))continue;
       if(!Zweiter(q,out var zweite)){paar++;continue;}
       score=wert;best=q;best2=zweite;
     }
     if(score<float.MaxValue){
       k.reittierOrt=best;k.reittierWinkel=0;k.reittierBekannt=true;
       k.reittierOrt2=best2;k.reittierWinkel2=0;k.reittierZweiBekannt=true;geaendert=true;
     }
   }
   ReitPlatzDiagnose="Startsuche · Raum="+raum+" Wärme="+waerme+" Wasser="+wasser+" Gegner="+gegner+" Zugang="+zugang+" Paar="+paar+
      " · gefunden="+k.reittierBekannt+"/"+k.reittierZweiBekannt+" · Orte="+k.reittierOrt+"/"+k.reittierOrt2;
   if(Ablauf.Test)Ablauf.Log(ReitPlatzDiagnose);
 }
 void ReitTierWechsel(){
   var p0=k.reittierOrt;k.reittierOrt=k.reittierOrt2;k.reittierOrt2=p0;
   float w=k.reittierWinkel;k.reittierWinkel=k.reittierWinkel2;k.reittierWinkel2=w;
   w=k.reittierNass;k.reittierNass=k.reittierNass2;k.reittierNass2=w;
   w=k.reittierErschoepfung;k.reittierErschoepfung=k.reittierErschoepfung2;k.reittierErschoepfung2=w;
   var kraft=k.reitKraft;k.reitKraft=k.reitKraft2;k.reitKraft2=kraft;
   var v=freiTempo1;freiTempo1=freiTempo2;freiTempo2=v;
   w=freiSchreck1;freiSchreck1=freiSchreck2;freiSchreck2=w;
   k.reittierArt=1-k.reittierArt;
 }
 public bool ReitInteraktion(){
   if(!g.Bruch||probe)return false;
   ReitOrtSichern();
   if(!k.reittierBekannt)return false;
   if(Reitet){
      if(ReitTempo.magnitude>.3f){Sage("Erst anhalten, dann absteigen.");return true;}
      if(reitAbstieg)return true;
      if(!ReitPlatz(out var ausstieg)){Sage("Hier ist kein sicherer Platz zum Absteigen.");return true;}
      ReitEinstieg=ausstieg-k.reittierOrt;reitAbstieg=true;return true;
   }
   float d1=Vector2.Distance(p.ort,k.reittierOrt),d2=k.reittierZweiBekannt?Vector2.Distance(p.ort,k.reittierOrt2):float.MaxValue;
   if(d1>2.1f&&d2>2.1f)return false;
   if(d2<d1)ReitTierWechsel();
   if(SturzSichtbar||k.gefahr>0||p.schub>0||Sprung.Aktiv||p.kunst>=0){Sage("Zum Aufsteigen erst zur Ruhe kommen.");return true;}
   if(Wasser.Schwimmt||ReitWassertiefe!=null&&(ReitWassertiefe(k.reittierOrt)>.25f||ReitWassertiefe(p.ort)>.25f)){
      Sage("Zum Aufsteigen ans Ufer gehen.");return true;
   }
   if(ReitLast>ReitTragkraft){Sage("Zu viel Last für dieses Tier: "+RoundToInt(ReitLast)+" / "+RoundToInt(ReitTragkraft)+" kg.");return true;}
   if(!g.Frei(k.reittierOrt,.95f,Offen)){Sage("Das Reittier braucht mehr Platz.");return true;}
   ReitEinstieg=p.ort-k.reittierOrt;
   if(ReitEinstieg.magnitude<.9f){Sage("Stell dich seitlich neben das Tier.");return true;}
   Wasser.Reset();TauchEingabe=false;
   Reitet=true;k.reittierBesetzt=true;ReitBlend=0;reitAbstieg=false;ReitTempo=Vector2.zero;p.winkel=k.reittierWinkel;Stopp();Sprung.Beenden("Aufsteigen",true);geaendert=true;
   Anstoss("info",p.ort,text:"Aufgesessen · WASD lenkt · "+TasteLangsam+" Schritt · "+TasteAnsprechen+" steigt im Stand ab");return true;
 }
 bool ReitPlatz(out Vector2 ziel){
   var seit=Richtung(k.reittierWinkel+PI*.5f);
   float seite=Vector2.Dot(ReitEinstieg,seit)<0?-1:1;
   foreach(float d in new[]{seite*1.35f,-seite*1.35f,seite*1.8f,-seite*1.8f}){
      var q=k.reittierOrt+seit*d;
      if(!g.Frei(q,.36f,Offen)||Abs(g.Hoehe(q)-g.Hoehe(k.reittierOrt))>.5f||ReitWassertiefe!=null&&ReitWassertiefe(q)>.25f)continue;
      ziel=q;return true;
   }
   ziel=default;return false;
 }
 public bool ReitAbsteigen(){
   if(!ReitPlatz(out var q))return false;
   p.ort=q;Reitet=false;k.reittierBesetzt=false;reitAbstieg=false;ReitBlend=0;ReitTempo=Vector2.zero;Sprung.Beenden("Absteigen",true);
   Sprung.kapitel=k;Sprung.frau=p;Sprung.ort=p.ort;Sprung.bekannt=true;
   geaendert=true;return true;
 }
 public static float ReitFeuchteSchritt(float alt,float bodenNass,float regen,float wind,float hitze,float dt){
   if(dt<=0)return Clamp01(alt);
   float wasser=Max(Clamp01(bodenNass),Clamp01(regen));
   return Clamp01(alt+dt*(wasser*.035f-(.004f+Min(12,Max(0,wind))*.0015f+Clamp01(hitze)*.014f)*(1-wasser)));
 }
 public void ReitKlima(float dt){
   if(!g.Bruch||!k.reittierBekannt||ReitBoden==null)return;
   if(!Reitet&&k.gefahr<=0&&k.zeit>=reitHinweisBis&&(Vector2.Distance(p.ort,k.reittierOrt)<2.1f||k.reittierZweiBekannt&&Vector2.Distance(p.ort,k.reittierOrt2)<2.1f)){
     reitHinweisBis=k.zeit+12;Anstoss("info",p.ort,text:TasteAnsprechen+" · Reittier aufsitzen");
   }
   float Nass(float alt,Vector2 ort){
     var w=ReitBoden(ort);var luft=ReitLuft!=null?ReitLuft(ort):Vector2.zero;
     return ReitFeuchteSchritt(alt,w.x,luft.y,luft.x,w.w,dt);
   }
   k.reittierNass=Nass(k.reittierNass,k.reittierOrt);
   if(k.reittierZweiBekannt)k.reittierNass2=Nass(k.reittierNass2,k.reittierOrt2);
   Erschoepfung.Schritt(ReitAusdauer2,dt,freiTempo2.sqrMagnitude>.04f?1.1f:0,0,0,k.reittierNass2,KraftTemperaturAm(k.reittierOrt2),false,freiSchreck2>0);
   k.reittierErschoepfung2=ReitAusdauer2.lang;
   if(!Reitet){
     Erschoepfung.Schritt(ReitAusdauer,dt,freiTempo1.sqrMagnitude>.04f?1.1f:0,0,0,k.reittierNass,KraftTemperaturAm(k.reittierOrt),false,freiSchreck1>0);
     k.reittierErschoepfung=ReitAusdauer.lang;
     if(!PferdKommt)ReitFrei(dt,ref k.reittierOrt,ref k.reittierWinkel,ref freiTempo1,ref freiSchreck1,k.reittierOrt2,k.reittierZweiBekannt,k.reittierArt);
   }
   if(k.reittierZweiBekannt)ReitFrei(dt,ref k.reittierOrt2,ref k.reittierWinkel2,ref freiTempo2,ref freiSchreck2,k.reittierOrt,true,1-k.reittierArt);
 }
 // Frightened unattended animals take short, collision-checked steps away from heat.
 // A mount closer than ReitTierAbstand to the other one (e.g. restored save) walks apart on free ground.
 void ReitFrei(float dt,ref Vector2 ort,ref float winkel,ref Vector2 tempo,ref float schreck,Vector2 andere,bool andereDa,int art){
   var w=ReitBoden(ort);if(w.w>.55f)schreck=Max(schreck,2f);schreck=Max(0,schreck-dt);
   Vector2 ziel=Vector2.zero;float beste=w.w;
   bool eng=andereDa&&Vector2.Distance(ort,andere)<ReitTierAbstand;
   if(schreck>0||eng)for(int i=0;i<8;i++){
     var richtung=Richtung(i*PI/4);var q=ort+richtung*1.2f;
     if(!g.Frei(q,1f,Offen)||!g.Direkt(ort,q,.95f,Offen)||Abs(g.Hoehe(q)-g.Hoehe(ort))>.5f||ReitWassertiefe!=null&&ReitWassertiefe(q)>.25f)continue;
     if(andereDa&&ReitZuNah(ort,q,andere))continue;
     bool gegner=false;foreach(var m in k.gegner)if(m.hp>0&&Vector2.Distance(m.ort,q)<6){gegner=true;break;}
     if(gegner)continue;float hitze=ReitBoden(q).w;
     if(eng&&schreck<=0){
       float abst=Vector2.Distance(q,andere);
       if(abst>Vector2.Distance(ort,andere)+.0001f&&(ziel==Vector2.zero||abst>Vector2.Distance(ort+ziel.normalized*1.2f,andere))){ziel=richtung*.8f;}
     }else if(hitze<beste-.02f){beste=hitze;ziel=richtung*1.5f;}
   }
   tempo=Vector2.MoveTowards(tempo,ziel,dt*2f);
   if(tempo.sqrMagnitude<.0001f){tempo=Vector2.zero;return;}
   var vor=ort;var qNeu=g.Gehe(vor,tempo*dt,.95f,Offen);
   if(ReitWassertiefe!=null&&ReitWassertiefe(qNeu)>.25f)qNeu=vor;
   if(andereDa&&ReitZuNah(vor,qNeu,andere))qNeu=vor;
   float r=art==0?.58f:.66f;
   if(PlatzVorFuss(vor,qNeu,r,art==0?2.8f:2.55f,Richtung(winkel),1.15f-r))qNeu=vor;
   ort=qNeu;tempo=(ort-vor)/dt;
   if(tempo.sqrMagnitude>.04f){float z=Winkel(tempo);winkel+=Abstand(winkel,z)*Min(1,dt*3);}
   if((ort-vor).sqrMagnitude>0)geaendert=true;
 }
 public void ReitSchritt(float dt,Vector2 lauf,bool langsam){
   if(!Reitet||dt<=0)return;
   // Same maximum integration step for 30/60/120 Hz callers.
   int n=Max(1,CeilToInt(dt*120f-.00001f));float teil=dt/n;
   for(int i=0;i<n&&Reitet;i++)ReitTeilschritt(teil,lauf,langsam);
   // The rest of the world advances once per outer tick, not once per physics substep.
   Tick(dt);
   if(Reitet&&ReitBlend>=1&&!reitAbstieg)p.ort=k.reittierOrt;
   if(Reitet&&(k.gefahr>0||p.hp<=0)){ReitTempo=Vector2.zero;ReitAbsteigen();}
 }
 void ReitTeilschritt(float dt,Vector2 lauf,bool langsam){
   if(!Reitet)return;
   float altBlend=ReitBlend;
   ReitBlend=MoveTowards(ReitBlend,reitAbstieg?0:1,dt/2.6f);
   if(ReitBlend<1||reitAbstieg){
     float quer=SmoothStep(0,1,InverseLerp(.43f,.84f,ReitBlend));
     var zielOrt=k.reittierOrt+ReitEinstieg*(1-quer);
     var vorher=p.ort;var neuOrt=g.Gehe(vorher,zielOrt-vorher,.34f,Offen);
     if(Vector2.Distance(neuOrt,zielOrt)>.08f){ReitBlend=altBlend;neuOrt=vorher;}
     p.ort=neuOrt;
     if(reitAbstieg&&ReitBlend<=0)ReitAbsteigen();
     return;
   }
   var vor=p.ort;Vector2 richt=lauf.sqrMagnitude>.001f?lauf.normalized:ReitTempo.sqrMagnitude>.01f?ReitTempo.normalized:Richtung(k.reittierWinkel);
   var wetter=ReitBoden!=null?ReitBoden(p.ort):Vector4.zero;
   float haft=Clamp(.85f-.24f*wetter.x-.18f*wetter.y-.55f*wetter.z-.04f*k.reittierNass,.18f,.85f);
   float hang=Clamp((g.Hoehe(p.ort+richt*.7f)-g.Hoehe(p.ort-richt*.7f))/1.4f,-1f,1f);
   float vmax=(langsam?(k.reittierArt==0?2.3f:1.9f):(k.reittierArt==0?7.2f:5.8f))*Erschoepfung.Tempo(ReitAusdauer,k.gefahr>0||reitSchreck>0)*(1-.45f*Clamp01(Abs(hang)))*(1-.18f*wetter.x-.10f*wetter.y);
   if(wetter.w>.55f)reitSchreck=Max(reitSchreck,2f);
   reitSchreck=Max(0,reitSchreck-dt);
   if(reitSchreck>0){
     // Search only reachable, less hot short steps; never warp or force a hazardous route.
     Vector2 sicher=Vector2.zero;float best=wetter.w;
     for(int i=0;i<8;i++){var r=Richtung(i*PI/4);var q=p.ort+r*1.2f;
       if(!g.Frei(q,1f,Offen)||!g.Direkt(p.ort,q,.95f,Offen)||Abs(g.Hoehe(q)-g.Hoehe(p.ort))>.5f||ReitWassertiefe!=null&&ReitWassertiefe(q)>.25f)continue;
       bool gegner=false;foreach(var m in k.gegner)if(m.hp>0&&Vector2.Distance(m.ort,q)<6){gegner=true;break;}
       if(gegner)continue;
       float hitze=ReitBoden!=null?ReitBoden(q).w:0;
       if(hitze<best-.02f){best=hitze;sicher=r;}
     }
     richt=sicher;vmax=Min(vmax,1.6f);
   }
   bool ueberlast=ReitLast>ReitTragkraft;
   if(ueberlast)Sage("Zu viel Last · das Tier bremst. Bei Stillstand absteigen und entlasten.");
   Vector2 ziel=ueberlast?Vector2.zero:(reitSchreck>0?richt:lauf.sqrMagnitude>.001f?richt:Vector2.zero)*vmax;
   ReitTempo=Traktion.Schritt(ReitTempo,ziel,dt,ReitMasse,ReitLast,haft,hang,ReitKraft,ReitBremse,richt);
   // Wet/snowy surface resists rolling motion in addition to limiting grip.
   ReitTempo=Vector2.MoveTowards(ReitTempo,Vector2.zero,dt*(.20f*wetter.x+.32f*wetter.y));
   var neu=g.Gehe(vor,ReitTempo*dt,.95f,Offen);
   // Water exclusion takes precedence; a blocked water step must not create an ejection.
   if(ReitWassertiefe!=null&&(ReitWassertiefe(neu)>.25f||ReitWassertiefe((vor+neu)*.5f)>.25f))neu=vor;
   // The ridden mount may not ride into its companion; sliding away from it stays allowed.
   if(k.reittierZweiBekannt&&ReitZuNah(vor,neu,k.reittierOrt2))neu=vor;
   if(SturzGefaehrlicheKante(vor,neu)){
     if(ReitTempo.magnitude>4f){SturzAbwurf(vor,neu,g.Hoehe(vor),ReitTempo);return;}
     neu=vor;ReitTempo=Vector2.zero;Sage("Die Kante ist zu steil zum Reiten.");
   }
   ReitTempo=(neu-vor)/dt;p.ort=neu;k.reittierOrt=neu;
   if(ReitTempo.sqrMagnitude>.04f){float z=Winkel(ReitTempo);k.reittierWinkel+=Abstand(k.reittierWinkel,z)*Min(1,dt*3);}
   p.winkel=p.richtung=k.reittierWinkel;p.unterwegs=ReitTempo.sqrMagnitude>.02f;p.tempo=Clamp01(ReitTempo.magnitude/7.2f);
   ReitPhase+=ReitTempo.magnitude*dt;
   float aktiv=ReitTempo.magnitude>5.4f?1.4f:ReitTempo.magnitude>2?.9f:ReitTempo.magnitude>.1f?.65f:0;
   Erschoepfung.Schritt(ReitAusdauer,dt,aktiv,ReitLast/Max(1,ReitTragkraft),hang,k.reittierNass,KraftTemperaturAm(p.ort),false,k.gefahr>0||reitSchreck>0);
   k.reittierErschoepfung=ReitAusdauer.lang;
   geaendert=true;
 }
}
}
