using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 Topografie auflage;
 readonly Wetter draussen=new Wetter();
 float freieLuft;
 int quelleId;
 // Pure automatic timeline (cloud, rain, cold, snow) for one cycle phase a.
 // Because it depends only on a, a clock jump neither replays nor skips a front.
 static void Automatikfenster(float a,bool pass,bool meer,out float wolke,out float regen,out float kaelte,out float fall){
   // Pass (Bruch): 1200 s cycle, cloud 24-82 s, rain from 84 s, closed deck
   // clearing 200-340 s. Non-pass: 900 s cycle, cloud 0-30 s on land and
   // 0-50 s at sea, rain from first, clearing 40-110 s after rain onset.
   float first=pass?84:meer?50:30;
   kaelte=0;fall=0;
   if(pass){
      // Warm front: high cirrus thickens into a closed deck before the rain;
      // it stays overcast through the following cold front and only clears
      // slowly while the snow thaws. The tail is zero at 340 s, before the wrap.
      wolke=SmoothStep(0,1,InverseLerp(24,82,a))*(1-SmoothStep(0,1,InverseLerp(200,340,a)));
      regen=SmoothStep(0,1,InverseLerp(first,first+11,a))*(1-SmoothStep(0,1,InverseLerp(first+22,first+36,a)));
      // Cold air arrives over game hours, snowfall follows, and thaw takes
      // minutes after the snow band has passed.
      kaelte=SmoothStep(0,1,InverseLerp(118,150,a))*(1-SmoothStep(0,1,InverseLerp(198,360,a)));
      fall=SmoothStep(0,1,InverseLerp(146,158,a))*(1-SmoothStep(0,1,InverseLerp(186,198,a)));
   }else{
      // Shower front outside the Bruch: from clear sky at phase 0 the deck
      // closes over 30 s (50 s at sea) before the first rain; it lingers for
      // 40 s after rain onset and clears until 110 s after it.
      wolke=SmoothStep(0,1,InverseLerp(0,first,a))*(1-SmoothStep(0,1,InverseLerp(first+40,first+110,a)));
      regen=SmoothStep(0,1,InverseLerp(first,first+11,a))*(1-SmoothStep(0,1,InverseLerp(first+22,first+36,a)));
   }
 }
 void Aussenlicht(){
   bool meer=fahrt.g.Meer;
   float t=fahrt.k.zeit;
   bool pass=fahrt.g.Bruch;
   // The weather cycle is independent of the wildlife day clock
   // (TalfaunaTal.TagLaenge = 300 s). It lasts 900 s outside the Bruch and
   // 1200 s inside, i.e. three or four of those days. Cloud cover builds
   // over tens of game seconds before rain; thaw and clearing take minutes
   // instead of flipping between states in seconds.
   // From the second Bruch cycle on, fronts follow the season (Wetterlauf).
   // Both opening scenes are dry. Approaching showers gradually lower the
   // sun; only regen reaches bodenRegen, so a closed deck never pre-wets.
   float wolke,regen,kaelte,fall,truebe;
   Automatikwetter(t,pass,meer,out wolke,out regen,out kaelte,out fall);
   truebe=wolke;
   if(fahrt.probe)regen=wolke=truebe=kaelte=fall=0;
   float tau=0;
   if(pass&&!fahrt.probe){WetterWaehlen(ref regen,ref wolke,ref truebe,ref kaelte,ref fall);tau=wTau;}
   if(szene!=null){SzenenWetter(ref regen,ref wolke,ref truebe,ref kaelte,ref fall);tau=0;}
   draussen.wind=(meer?2.16f:1.04f)+(.555f+.263f*Cos(t*.419f))*(.5f+.5f*Sin(t*.486f))+truebe*(3.28f+.837f*Cos(t*.988f));
   draussen.regen=regen*(meer?.744f:.891f)+fall*.66f;
   draussen.feuchte=Clamp01((meer?.683f:.61f)+regen*.263f+fall*.2f);
   draussen.sonne=(pass?.664f:meer?.827f:.124f)*(1-.823f*truebe);
   draussen.temperatur=(pass?16:meer?24:12)+draussen.sonne*3.2f-regen*2.7f-kaelte*22+tau*8;
   // Jahreszeit und Nachtkühle; beim Start (Herbst, Vormittag) ist beides null.
   if(pass&&!fahrt.probe)draussen.temperatur+=Saisonanteil(t)*(Weltzeit.Saisonwaerme(t)-5*(1-Weltzeit.Helligkeit(t)));
   licht.sonne.intensity=(pass?2.14f:meer?2.084f:.982f)*(1-(pass?.79f:.48f)*truebe);
   // Sky, fog and sun share the same cloud cover, also during snow and clearing.
   Shader.SetGlobalFloat("_Gewitter",pass?Clamp01(truebe):0);
   // Same continuous snow fraction as the particles: full snow at or below
   // -.67 °C, sleet in between, full rain from 1.3 °C. Rain and snow cross-fade
   // instead of swapping in one step at the old frost threshold.
   if(pass)Laternen.Tick(Weltzeit.Helligkeit(t),truebe);
   float schnee=1-SmoothStep(0,1,InverseLerp(-.67f,1.3f,draussen.temperatur));
   bodenSchnee=draussen.regen*schnee;
   bodenRegen=draussen.regen-bodenSchnee;
 }
 
  
  
    
  Bodenwetter bodenfeld;
 Kaskade kaskade;
 float bodenRegen,bodenSchnee;
 // Advances ground weather and waterfall with game time only. Menus, help,
 // photo mode and the duel (no Bruch) never advance it.
 void Bodentick(float dt){
   if(fahrt==null||fahrt.probe)return;
   if(bodenfeld!=null&&dt>0&&fenster==""&&!hilfe&&!standbild)
      bodenfeld.Sprung(fahrt.Sprung.InLuft||fahrt.Wasser.Schwimmt);
   if(bodenfeld!=null&&dt>0&&fenster==""&&!hilfe&&!standbild)
      bodenfeld.Tick(fahrt,cam,dt,bodenRegen,bodenSchnee,draussen.temperatur,draussen.wind,draussen.sonne);
   if(dt>0&&fenster==""&&!hilfe&&!standbild)
      fahrt.KraeuterWetter(dt,bodenRegen,draussen.sonne,draussen.temperatur,draussen.wind);
   KarstTick(dt);
   kaskade?.Tick(cam,dt,fahrt.k.Bild,ton.stumm?0:ton.geraeusch,Clamp01(bodenRegen),Clamp01((.5f-draussen.temperatur)/5));
 }
 // Hooks for neighbouring systems, all in Unity world coordinates. Track ids
 // must be positive: 0 is the heroine and negative ids belong to Wache.
 internal void Bodenspur(int id,Vector3 welt,float dt,int art,float skala){if(id>0)bodenfeld?.Spur(id,welt,dt,art,skala);}
 internal void Bodensprung(bool inLuft){bodenfeld?.Sprung(inLuft);}
 internal void Bodenwaerme(Vector3 ort,float leistung,float dt){bodenfeld?.Waerme(ort,leistung,dt);}
 internal Vector4 Bodenkontakt(Vector3 welt)=>bodenfeld==null?Vector4.zero:bodenfeld.Nasse(welt);
 float Aussenkontakt(Vector3 lokal){
    Vector3 p=held.ort.TransformPoint(lokal);
    float h=held.ort.position.y+groesse*Auftritt.Grund;
    float boden=auflage.Grund(p.x,p.z,h+.301f*groesse);
    return Clamp((boden-h)/groesse,-.019f,.298f);
 }
 bool FeuerWirksam(Satz.Feuer e)=>FeuerWirksam(e,bau);
 internal static bool FeuerWirksam(Satz.Feuer e,Gestalt bau){
    if(e==null||e.size<.21f||e.power<=0f)return false;
    if(e.c!=null&&e.c.Length>2&&e.c[2]>e.c[0])return false;
    int h=e.halter-1;
    if(h>=0&&bau!=null&&bau.knoten!=null&&h<bau.knoten.Length){
       var n=bau.daten.satz.objects;
       if((n==null||h>=n.Length||n[h].kind!=1)&&!bau.knoten[h].gameObject.activeInHierarchy)return false;
    }
    return true;
  }
  int Witterung(Transform wurzel,Vector3 oben,Wetter w){
    var offen=auflage.Offen(oben,.139f*wurzel.lossyScale.y);
    if(fahrt.g.karst!=null&&fahrt.g.karst.UnterDach(oben))offen=0;
    w.regen=draussen.regen*offen;
    w.wind=draussen.wind*Lerp(.16f,1,offen);
    w.sonne=draussen.sonne*offen;
    w.temperatur=draussen.temperatur;
    w.feuchte=draussen.feuchte;w.hitze=0;
    w.wasser=-100;
    if(fahrt.g.Meer){
       w.wasser=(fahrt.Pegel-wurzel.position.y)/wurzel.lossyScale.y;
    }
    else if(Wasserreise.Tiefe(fahrt.g,new Vector2(wurzel.position.x,-wurzel.position.z))>0)
       w.wasser=(Wasserreise.Stand(fahrt.g,new Vector2(wurzel.position.x,-wurzel.position.z))-wurzel.position.y)/wurzel.lossyScale.y;
    var fires=welt?.satz.fires;if(fires==null)return -1;
    float nah=27.04f;int id=-1;
    var at=wurzel.position+Vector3.up*wurzel.lossyScale.y;
    for(int i=0;i<fires.Length;i++){
       var e=fires[i];
       if(!FeuerWirksam(e))continue;
       var q=e.Ort-at;
       float l=q.x*q.x+q.z*q.z+.71f*q.y*q.y;
       if(l>nah)continue;
       nah=l;id=i;
    }
    if(id<0)return id;
    var f=fires[id];
    var p=wurzel.InverseTransformPoint(f.Ort+Vector3.up*(.35f*f.size));
    w.winkel=DeltaAngle(180,wurzel.eulerAngles.y)-Rad2Deg*Atan2(-p.x,p.z);
    w.abstand=Max(.05f,Sqrt(p.x*p.x+p.z*p.z));
    w.hoehe=p.y;
    float fern=1-SmoothStep(0,1,InverseLerp(12f,27.04f,nah));
    float quer=Max(0,Abs(1-p.y)-.9f);
    w.hitze=Clamp(2.82f*f.size,.38f,1.67f)*fern/(1+quer*quer*3)*(1f-.55f*Clamp01(w.regen));
    return id;
 }
 float LaubWaerme(Vector3 p){
   float hitze=brandstoff!=null?brandstoff.HitzeAm(new Vector2(p.x,-p.z)):0;
   var fires=welt?.satz.fires;
   if(fires!=null)foreach(var e in fires){
     if(!FeuerWirksam(e))continue;
     var d=e.Ort-p;float q=d.x*d.x+d.z*d.z+d.y*d.y;
     if(q<36)hitze=Max(hitze,Clamp01(e.size*2.2f/(1+q*.28f)));
   }
   return hitze;
 }
 void VorDemSchritt(){
   Aussenlicht();
   Hain.Wetterlage=new Vector4(Clamp01(bodenRegen),Clamp01(bodenSchnee),draussen.temperatur,Clamp01(draussen.feuchte));
   Hain.WetterSonne=Clamp01(draussen.sonne);
   var oben=fahrt.g.SzeneSpieler(fahrt.p.ort,1.894f*groesse);
   freieLuft=auflage.Offen(oben,.139f*groesse);
   quelleId=Witterung(held.ort,oben,held.wetter);
 }
 void Gastwetter(Gestalt g){
   var o=g?.kopf;
   if(o!=null)Witterung(o.hof.figur,o.hof.figur.TransformPoint(new Vector3(0,1.9f,0)),o.wetter);
 }
 void Wetterfeld(float dt){
   if(tropfen==null&&draussen.regen<=.001f&&held.klima.haut<.067f&&held.klima.haar<.04f&&held.klima.stoff<.11f)return;
   tropfen??=new Niederschlag();
   tropfen.Feld=auflage;
   var p=fahrt.g.SzeneSpieler(fahrt.p.ort);
   tropfen.Glutort=quelleId>=0?welt.satz.fires[quelleId].Ort:p+Vector3.up*15;
   tropfen.Beginn(cam,dt,p.y,draussen,p,fahrt.g,fahrt.Pegel);
   tropfen.Figur(dt,held,null);
   void Begleiter(Gestalt g){
      if(g?.kopf!=null&&g.ort.gameObject.activeSelf&&(p-g.ort.position).sqrMagnitude<114)
          tropfen.Figur(dt,null,g.kopf);
   }
   Begleiter(ratgeber);Begleiter(schmiedewacht?.SchmiedGestalt);foreach(var o in leute.Values)Begleiter(o);
   tropfen.Ende(dt);
 }
}
}
