using UnityEngine;
using System;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Skelett {
 // Nur die sichtbare Gestalt folgt dem Ziel. Zielpunkt und Freigabe bleiben bei Fahrt.
 // Zwei Darstellungsbilder desselben Reisetakts dürfen den Bogen nur einmal durchlaufen.
 int drehSignal=-1;
 float drehRest=1;
 internal float Kunstwinkel(Wanderin p,float alt,float ziel,float dt){
   if(dt<=0)return alt;
   if(p.gesendet){
     if(p.blick>0)return ziel;
     // Nach der Blickbindung darf der Laufkurs wieder führen. Bei Gegenkurs
     // höchstens eine halbe Drehung in 1/6 s, in Zielnähe wie im normalen Gang.
     float schritt=DeltaAngle(alt,ziel)*(1-Exp(-dt*19));
     return alt+Clamp(schritt,-1080f*dt,1080f*dt);
   }
   if(p.frei<=0||p.aktion>=p.frei)return ziel;
   float t=Clamp01((p.frei-p.aktion)/p.frei);
   float rest=t*t*(3-2*t);
   float vor=drehSignal==p.signal&&drehRest>=rest?drehRest:1;
   drehSignal=p.signal;drehRest=rest;
   // Auf die noch offene Winkeldifferenz beziehen. So bleibt der kurze Weg
   // auch über 0/360 Grad und bei einem geänderten Ziel eindeutig.
   return LerpAngle(alt,ziel,vor>0?1-rest/vor:1);
 }
 public float laufZeit,laufAnteil;
 // Kopfvorlauf in Grad um die Hochachse: Der Kopf steht bereits im Zielkurs, solange der Rumpf noch nachzieht.
 public float kopfVorlauf;
 // Abfangnicken des Oberkörpers in Grad um die Querachse (ab spine_01 samt Armen, nie Becken oder Beine).
 public float oberkoerperNick;
 public string gang;
 bool[] unten,bein;
 void Laufspur(){
    if(laufAnteil<=.0001f||gang==null)return;
    if(unten==null){
      unten=new bool[gelenke.Length];bein=new bool[unten.Length];
      foreach(int id in mass.folge){
        int p=mass.parent[id];string n=mass.names[id];
        bein[id]=n=="thigh_r"||n=="thigh_l"||p>=0&&bein[p];
        unten[id]=p<0||id==becken||bein[id];
      }
    }
    var c=Clip(gang);
    var d=mass.daten;float step=c.Zeit(laufZeit,true)*(c.count-1)/c.duration;
    int a=Min(c.count-2,(int)step);float f=step-a;
    a=a*c.length+c.offset;
    for(int id=0;id<unten.Length;id++){
      if(!unten[id])continue;
      int k=a+id*7,b=k+c.length;
      float w=laufAnteil*(bein[id]?1:.81f);
      var p=Vector3.LerpUnclamped(Daten.V(d,k),Daten.V(d,b),f);
      var q=Quaternion.SlerpUnclamped(Daten.Q(d,k+3),Daten.Q(d,b+3),f);
      stelle[id]=Vector3.LerpUnclamped(stelle[id],p,w);
      drehung[id]=Quaternion.SlerpUnclamped(drehung[id],q,w);
    }
 }
}
public partial class Ablauf {
 float groesse=>fahrt?.g.id==2?1f:1.326f;

 int letzteKunst=-1,zeichenNr=-1;
 float austritt,ruhestand,kopfGlatt;
 const float KopfRateMax=360f;
 static float KopfFuehren(float alt,float dt,float ziel,float rest,bool begrenzen){
   if(dt<=0)return alt;
   float v=MoveTowards(alt,Lerp(alt,ziel,1-Exp(-dt*14)),KopfRateMax*dt);
   // Bei einem neuen Kurs kann der Restwinkel abrupt kleiner werden. Auch das
   // Abfangen darf den Kopf pro Bild höchstens um KopfRateMax * dt zurückdrehen.
   if(begrenzen&&v*rest>0&&Abs(v)>Abs(rest))v=MoveTowards(alt,rest,KopfRateMax*dt);
   return v;
 }
 Vector3 HandQuelle(Wanderin p){
   // Emit exactly once, synchronously with a crossed key even at a slow render rate.
   float ablage=held.zeichen.arbeitVerwahrt;ZeigHeldin(0,true);held.zeichen.arbeitVerwahrt=ablage;
   return held.zeichen.punkt;
 }
 static int Akt(Wanderin p,int stil){
    if(p.kunst<0)return -1;
    if(p.kunst==0)return stil==3?(p.seite>0?1:0):(p.stufe+2)%3;
    return p.kunst+2;
 }
 Berufsbild spielArbeitsbild;
 void ZeigHeldin(float dt,bool marke=false){
    if(!marke&&szene!=null&&SzenenPose(dt))return;
    var f=fahrt;var p=f.p;
    var beruf=f.AktuelleBerufsaktion;
    bool arbeit=!marke&&!f.Reitet&&!Springt(f)&&f.Wasser.Mischung<.1f&&beruf!=null&&beruf.akteur=="spieler"&&Berufsbild.Auswahl(beruf,out _,out _,out _)&&Berufsbild.Gewicht(beruf)>.001f;
    bool gelöst=RuheFuehren(dt,marke,arbeit),leereHand=szene!=null&&Szenenbild?.waffe==3; // leereHand: Szenen, in denen die Figur ohne Waffe geht
    held.zeichen.arbeitVerwahrt=MoveTowards(held.zeichen.arbeitVerwahrt,arbeit||leereHand||gelöst&&!stabInHand?1f:0f,Max(0,dt)*4f);
    if(!arbeit)spielArbeitsbild?.Verstecke();
    var rig=held.rig;
    // Ohne Kopfführung (Kunst, Sprung, Reiten, Sturz, lange Bilder) blendet der Kopfvorlauf mit derselben Ratengrenze aus, statt auf 0 zu schnappen.
    float kopfAlt=kopfGlatt;
    if(!marke)kopfGlatt=KopfFuehren(kopfAlt,dt,0,0,false);
    rig.kopfVorlauf=marke?0:kopfGlatt;rig.oberkoerperNick=0;
    if(f.FaehrtMit&&MitfahrtPose(dt,marke))return;
    if(f.FischSpielerImBoot&&FischPose(dt,marke))return;
    if(!arbeit&&!leereHand&&(!gelöst||stabInHand))held.zeichen.arbeitVerwahrt=MoveTowards(held.zeichen.arbeitVerwahrt,0f,marke?1f:Max(dt,0)*5f);
    if(f.Reitet&&ReitPose(dt,marke))return;
    if(f.SturzSichtbar){ZeigSturz(dt,marke);return;}
    if(Springt(f)){ZeigSprung(dt,marke);return;}
    float t=f.k.Bild;
    // Der fruehere Wasser-Hub ist hier durch die Beckenstuetzung ersetzt;
    // die Kamera nutzt den Hub weiter, die Figur haengt am Beckengelenk.
    var position=f.g.SzeneSpieler(p.ort,(marke?stufenRest:StufenAusgleich(dt))-Auftritt.Grund*groesse);
    float ziel=180-p.winkel*Rad2Deg;
    float alt=held.ort.eulerAngles.y;
    float winkel=marke||dt>=.23f?ziel:p.kunst>=0?rig.Kunstwinkel(p,alt,ziel,dt):LerpAngle(alt,ziel,1-Exp(-dt*19));
    if(!marke&&p.kunst<0&&dt<.23f&&dt>0){
       // Zielvorlauf mit realem dt nachgeführt und je Sekunde begrenzt: bei Rechts/Links-Umkehr springt der Kopf nie in einem Bild.
       float rest=DeltaAngle(winkel,ziel);
       float kopfZiel=Clamp(rest,-40f,40f)*.8f*(1-Clamp01(f.Wasser.Mischung));
       // Der Rumpf holt schneller auf als der Kopf folgt: auf den Restwinkel begrenzt, kein Überschwingen über den Zielkurs.
       kopfGlatt=KopfFuehren(kopfAlt,dt,kopfZiel,rest,true);
       rig.kopfVorlauf=kopfGlatt;
    }
    if(!marke){
       KippFuehren(dt,winkel,p.langsam?p.tempo*.4f:p.tempo,p.kunst>=0);
       float trocken=1-Clamp01(f.Wasser.Mischung);
       HaltungFuehren(dt,p.kunst>=0?0:trocken*HaltungZiel(f.KraftHang(p.ort,Fahrt.Richtung(p.winkel)),p.tempo,f.KraftMuede));
       rig.oberkoerperNick=Abfangen+Hanghaltung;
    }
    var bodenAusrichtung=marke?Quaternion.Euler(0,winkel,0):Kippung(winkel);
    var ausrichtung=bodenAusrichtung;
    if(f.Wasser.Mischung>.001f){
       rig.schwimmWasserstand=Wasserreise.Stand(f.g,p.ort);rig.schwimmTauchtiefe=f.Wasser.Tauchtiefe;rig.schwimmBoden=f.g.GrundHoehe;
       // Die Clippose ist nicht achsenparallel. Körperachse aus den echten
       // riglokalen Punkten ermitteln, nicht aus einem vermuteten Vorzeichen.
       Vector3 achse=rig.stelle[rig.kopf]-rig.stelle[rig.becken];
       if(achse.sqrMagnitude>.0001f){
          achse.Normalize();var gesicht=Vector3.ProjectOnPlane(rig.drehung[rig.kopf]*Vector3.forward,achse);
          if(gesicht.sqrMagnitude<.0001f)gesicht=Vector3.ProjectOnPlane(Vector3.right,achse);
          var kurs=Fahrt.Richtung(p.winkel);var richtung=new Vector3(kurs.x,0,-kurs.y).normalized;
          float fahrt=SmoothStep(0,1,InverseLerp(.05f,.45f,rig.schwimmTempo));
          float tauch=SmoothStep(0,1,InverseLerp(.03f,.25f,f.Wasser.Tauchtiefe));
          float lage=Max(fahrt,tauch);
          float atem=Clamp01(f.Wasser.Atemdrehung)*fahrt*(1-tauch);
          // Rest: slightly reclined upright tread. Travel/dive: long horizontal
          // line. Construct the orthogonal face direction analytically so the
          // upright crossing never flips by 180 degrees.
          float horizontal=Lerp(-.30f,1f,lage),hoch=Lerp(.954f,.18f,lage)+.22f*atem;
          var vor=(richtung*horizontal+Vector3.up*hoch).normalized;
          var gesichtWelt=(richtung*vor.y-Vector3.up*Vector3.Dot(vor,richtung)).normalized;
          var schwimm=Quaternion.LookRotation(gesichtWelt,vor)*Quaternion.Inverse(Quaternion.LookRotation(gesicht.normalized,achse));
          schwimm=Quaternion.AngleAxis(58f*atem,vor)*schwimm;
          ausrichtung=Quaternion.Slerp(bodenAusrichtung,schwimm,f.Wasser.Mischung);
       }
    }
    // Nach der Landung klingt der Schwerpunktversatz des Sprungs mit der Pose ab (sonst springt die Figur zurück).
    held.ort.SetPositionAndRotation(position-ausrichtung*(hubAusgleich*groesse),ausrichtung);
    int form=f.s.stil;
    string key=Fahrt.Stellungen[form];
    var c=rig.Clip(key);
    rig.laufZeit=p.schritt*(held.form?.Takt??1);
    rig.gang=p.langsam?"gehen":"laufen";
    rig.laufAnteil=gelöst?laufSanft:p.tempo;
    rig.schwimmAnteil=f.Wasser.Mischung;rig.schwimmPhase=f.Wasser.Phase;
    rig.schwimmGleiten=f.Wasser.Gleiten;rig.schwimmAtem=f.Wasser.Atemdrehung;
    held.stil=form;
    int n=Akt(p,form);
    float genau=0;
    if(n>=0){
       var m=c.marks[n];
       // The release sample is the old motion captured on the beat. Its
       // timestamp can be later than the nominal beat by up to one sample.
       float at=c.sample[n].at;
       genau=marke?at:p.aktion<p.frei?Lerp(m.t,at,p.aktion/p.frei):
                 Lerp(at,m.t+m.end,(p.aktion-p.frei)/(p.ausklang-p.frei));
       letzteKunst=n;zeichenNr=p.signal;austritt=t;
    }else{
       ruhestand=Repeat(ruhestand+AtemSchritt(dt,p.tempo,f.KraftMuede),.84f);
       genau=.234f+.211f*Sin(7.48f*ruhestand);
       if(zeichenNr==p.signal&&letzteKunst>=0&&t>=austritt&&t-austritt<.16f){
         var m=c.marks[letzteKunst];
         genau=m.t+m.end+Min(.146f,t-austritt);
       }
    }
    bool schleife=false;float weich=.128f;
    if(gelöst&&n<0){schleife=true;weich=.38f;key=laufSanft>.3f?rig.gang:"ruhe";genau=key=="ruhe"?rig.leben.Ruhezeit:rig.laufZeit;}
    if(n>=0)Zauberspur.Clip(p.signal,n,genau);
    if(marke){
       KlassenbewegungFuehren(p,0,true);rig.Probe(key,genau,0,false,0);
       if(rig.schwimmAnteil>.001f)Schwimmstuetze.Ausrichten(rig,held.ort,rig.schwimmWasserstand,rig.schwimmTauchtiefe,rig.schwimmAtem,rig.schwimmAnteil);
       rig.Anwenden();held.zeichen.Tick(key,genau,form,p.seite);
       return;
    }
    VorDemSchritt();saumkontakt?.Beginn(dt);
    if(szene!=null)SzenenGeste();
    KlassenbewegungFuehren(p,dt,false);AufstiegFuehren(dt);
    held.Pose(key,genau,dt,schleife,f.Sprung.nachlauf>0?.26f:weich,p.schub>0?1:n>=0?.82f:p.tempo*(p.langsam?.42f:.97f));
    if(arbeit){
       if(spielArbeitsbild==null)spielArbeitsbild=new Berufsbild();
       if(beruf.aktion=="melken"){if(WeideEuterZiele(beruf,out var el,out var er))spielArbeitsbild.Zeige(rig,beruf,"spieler",f.g.Szene(beruf.Anker),el,er);else spielArbeitsbild.Verstecke();}else spielArbeitsbild.Zeige(rig,beruf,"spieler",f.g.Szene(beruf.Anker));rig.Anwenden();
    }
    // Am Euter bleiben die Hände am Ziel; freies Gerät wandert mit den Händen einer kleinen oder großen Figur.
    if(held.form!=null){held.form.werk=arbeit&&beruf.aktion=="melken"?Berufsbild.Gewicht(beruf):0;held.form.geraet=arbeit&&beruf.aktion!="melken"?spielArbeitsbild.Geraet:null;}
    saumkontakt?.Ende(dt);
    NachSprung(dt);
 }
}
}
