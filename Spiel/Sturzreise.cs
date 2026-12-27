using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Fiktive Spielfolgen, keine medizinischen Grenzwerte. Flugzustand liegt im Kapitel,
// damit Pause und Speichern einen begonnenen Fall nicht in eine kostenlose Landung verwandeln.
public partial class Fahrt {
 const float SturzG=9.81f;
 float sturzErholung,sturzLetzterSchaden;
 public float SturzHub=>k!=null&&k.sturzAktiv?Max(0,k.sturzY-g.Hoehe(p.ort)):0;
 public bool SturzSichtbar=>k!=null&&(k.sturzAktiv||sturzErholung>0);
 public float SturzErholung=>sturzErholung;
 public float SturzLetzterSchaden=>sturzLetzterSchaden;
 public float SturzLetzteHoehe {get;private set;}
 public float SturzLetztesNormaltempo {get;private set;}
 public int SturzLandungen {get;private set;}
 public int SturzAbbruchVersion {get;private set;}
 public void SturzAbbruch(){if(k!=null)k.sturzAktiv=false;sturzErholung=0;SturzAbbruchVersion++;}
 public static bool SturzKantenwert(float vorher,float nachher,float weg){
   if(weg<.004f||weg>1f)return false;
   float abfall=vorher-nachher;
   return abfall>.004f&&abfall/weg>.9f;
 }
 public bool SturzGefaehrlicheKante(Vector2 vorher,Vector2 nachher)=>
   SturzKantenwert(g.Hoehe(vorher),g.Hoehe(nachher),Vector2.Distance(vorher,nachher));
 void SturzBeginne(Vector2 ort,float y,Vector2 tempo){
   k.sturzAktiv=true;k.sturzY=y;k.sturzStart=y;k.sturzV=0;k.sturzX=tempo.x;k.sturzZ=tempo.y;
   p.ort=ort;sturzErholung=0;sturzLetzterSchaden=0;Stopp();Sprung.Beenden("Sturz",true);p.schub=0;p.kunst=p.danach=-1;
   k.heimkehr=0;geaendert=true;Anstoss("info",ort,text:"Du verlierst den Boden unter den Füßen.");
 }
 public void SturzKante(Vector2 vorher,float altHoehe,float dt){
   if(k.sturzAktiv||dt<=0||p.hp<=0||Sprung.Aktiv||Reitet)return;
   var nachher=p.ort;var d=nachher-vorher;float strecke=d.magnitude;
   if(strecke>Min(1f,dt*22f+.2f)||!SturzKantenwert(altHoehe,g.Hoehe(nachher),strecke))return;
   SturzBeginne(nachher,altHoehe,d/dt);
 }
 // This is a relative gameplay score, not a medical model.
 public static float SturzWert(float normaltempo,float hoehe,float schnee,float nass,float tiefe,float last,float maxleben){
   if(hoehe<=1.05f||normaltempo<=4.6f||maxleben<=0)return 0;
   float belastung=Clamp(1+Max(0,last-85f)*.003f,1,1.35f);
   float untergrund=Lerp(1,.64f,Clamp01(schnee))*Lerp(1,.90f,Clamp01(nass));
   float wasser=1-SmoothStep(0,1,InverseLerp(.25f,1.05f,Max(0,tiefe)));
   float anteil=Clamp((normaltempo-4.6f)*.045f,0,.45f)*belastung*untergrund*wasser;
   return Min(maxleben*.45f,maxleben*anteil);
 }
 public static float SturzNormaltempo(float vertikal,Vector2 horizontal,Vector2 gradient){
   return Max(0,(-vertikal+Vector2.Dot(horizontal,gradient))/Sqrt(1+gradient.sqrMagnitude));
 }
 Vector2 SturzGradient(Vector2 ort){
   const float e=.2f;
   return new Vector2((g.Hoehe(ort+Vector2.right*e)-g.Hoehe(ort-Vector2.right*e))/(2*e),
                      (g.Hoehe(ort+Vector2.up*e)-g.Hoehe(ort-Vector2.up*e))/(2*e));
 }
 void SturzAufprall(float hoehe,float vertikal,Vector2 horizontal,float tiefe,bool sprang){
   // An open-water surface is horizontal; shallow landings use terrain normal.
   float normal=SturzNormaltempo(vertikal,horizontal,tiefe>.6f?Vector2.zero:SturzGradient(p.ort));
   var b=ReitBoden!=null?ReitBoden(p.ort):Vector4.zero;
   float schaden=SturzWert(normal,hoehe,b.y,b.x,tiefe,ReitLast,fx.hp);
   SturzLandungen++;SturzLetzteHoehe=hoehe;SturzLetztesNormaltempo=normal;sturzLetzterSchaden=schaden;
   if(!sprang)sturzErholung=tiefe>1.08f?0:Lerp(.28f,.8f,Clamp01(normal/12));
   Anstoss("info",p.ort,text:"Landung · Fall "+hoehe.ToString("F1")+" m · "+(schaden>0?"Aufprall":"sicher"));
   if(schaden<=0||p.hp<=0)return;
   int n=Max(1,RoundToInt(schaden));p.hp=Max(0,p.hp-n);p.schmerz=1;k.heimkehr=0;geaendert=true;
   Anstoss("zahl",p.ort,0xff563e,text:"−"+n,hoehe:2.43f);
   Anstoss("hurt",p.ort,0xf07152,n,"Sturz",hoehe:p.hp/fx.hp,trefflage:.4f);
   if(p.hp<=0){s.tode++;p.unterwegs=false;p.schub=0;p.kunst=p.danach=-1;Stopp();Anstoss("death",p.ort,text:"Sturz");}
 }
 public void SturzSprungLandung(float hoehe,Vector2 horizontal){
   if(hoehe<=1.05f||p.hp<=0)return;
   float tiefe=Wasserreise.Tiefe(g,p.ort);
   SturzAufprall(hoehe,-Sqrt(2*SturzG*hoehe),horizontal,tiefe,true);
 }
 public void SturzSchritt(float dt,Vector2 lenkung){
   if(!k.sturzAktiv||dt<=0)return;
   int n=Max(1,CeilToInt(dt*120f-.00001f));float h=dt/n;
   for(int i=0;i<n&&k.sturzAktiv;i++){
     var v=new Vector2(k.sturzX,k.sturzZ);
     if(lenkung.sqrMagnitude>.001f)v=Vector2.MoveTowards(v,lenkung.normalized*Min(3,v.magnitude),h*2);
     var vor=p.ort;var neu=g.Gehe(vor,v*h,.341f,Offen,true);
     v=(neu-vor)/h;p.ort=neu;k.sturzX=v.x;k.sturzZ=v.y;
     float tiefe=Wasserreise.Tiefe(g,neu),boden=g.Hoehe(neu);
     float ziel=tiefe>.6f?Wasserreise.Pegel:boden;
     float y0=k.sturzY,v0=k.sturzV;
     k.sturzY=y0+v0*h-.5f*SturzG*h*h;k.sturzV=v0-SturzG*h;
     if(k.sturzY<=ziel){
       float delta=Max(0,y0-ziel);
       float t=Clamp((v0+Sqrt(Max(0,v0*v0+2*SturzG*delta)))/SturzG,0,h);
       float aufprall=v0-SturzG*t,hoehe=Max(0,k.sturzStart-ziel);
       k.sturzAktiv=false;k.sturzY=ziel;k.sturzV=0;
       SturzAufprall(hoehe,aufprall,v,tiefe,false);
       Wasser.Tick(g,p.ort,h,false,false);break;
     }
   }
   geaendert=true;Tick(dt);
   if(p.hp<=0)SturzAbbruch();
 }
 public void SturzRuhe(float dt){if(!k.sturzAktiv)sturzErholung=Max(0,sturzErholung-Max(0,dt));}
 // The animal has no persistent health pool: it remains at the edge, recoils
 // and gains fatigue; only the rider receives the single impact calculation.
 void SturzAbwurf(Vector2 tierOrt,Vector2 reiterOrt,float altHoehe,Vector2 tempo){
   Reitet=false;k.reittierBesetzt=false;reitAbstieg=false;k.reittierOrt=tierOrt;ReitTempo=Vector2.zero;
   freiTempo1=tempo.sqrMagnitude>.01f?-tempo.normalized*.6f:Vector2.zero;freiSchreck1=0;
   ReitErschoepfung=Clamp01(ReitErschoepfung+.08f);
   SturzBeginne(reiterOrt,altHoehe,tempo);Anstoss("info",tierOrt,text:"Das Reittier weicht an der Kante zurück.");
 }
}
public partial class Ablauf {
 void ZeigSturz(float dt,bool marke){
   var f=fahrt;var p=f.p;var r=held.rig;
   float winkel=180-p.winkel*Rad2Deg;var q=Quaternion.Euler(0,winkel,0);
   float hub=f.SturzHub;
   held.ort.SetPositionAndRotation(f.g.Szene(p.ort,-Auftritt.Grund*groesse+hub),q);
   r.laufAnteil=0;r.schwimmAnteil=0;held.stil=f.s.stil;
   float zeit=f.k.sturzAktiv?Lastpfad.Ab+.1f:Lastpfad.An+Clamp(.8f-f.SturzErholung,0,.5f);
   if(marke){r.Probe("sprung",zeit,0,false,0);r.Anwenden();return;}
   VorDemSchritt();saumkontakt?.Beginn(dt);held.Pose("sprung",zeit,dt,false,.12f,1);saumkontakt?.Ende(dt);
   hubKamera=Lerp(hubKamera,bewegungAus?0f:hub*.5f,1-Exp(-Max(0,dt)*12));
 }
}
}
