using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Eine Pose im maßstäblichen Binderaum. Die Schritte folgen der realen
// Wegstrecke der KI. Ein Zielwechsel löst keine unabhängig laufende Aktion aus.
sealed partial class Wildgang {
 public readonly Vector3[] p;
 public readonly Quaternion[] q;
 public Vector4 licht;
 public struct Sohlenprobe {public Vector3 punkt;public int a,b,c,d;public float wa,wb,wc,wd;}
 public Sohlenprobe[][] Sohlenpunkte; public bool SohlenAusgleich;
 public readonly bool[] SohlenStuetze=new bool[4];
 readonly Vector3[] basis;
 readonly Wache m;
 readonly bool vogel,hirsch;
 readonly int rumpf,brust,hals,kopf,kiefer;
 readonly int[] ohren,schweif,fluegel,kiel,grat;
 readonly float[] federlast;
 readonly Harz[] harz;
 readonly Bein[] beine;
 readonly float versatz,weite;
 float ruhe,frass,stemmen,flucht;
 float takt,bewegung,alarm,aufzug,starr,ansturm,umkehr,schrittweite;
 Vector3 vorher,richtung;
 bool bereit;
 float winkel,letzterSchlag;
 int kombination,hieb;
 struct Ausholen {
    public float hoehe,rueck,becken,brust,hals,kopf,kiefer,dreh,neigung,schweif;
    public float stampfen,flug,fluegel,spreizen,schraeg;
 }
 // Die fünf Angriffsmuster je Leittier werden von Fahrt.Muster gewählt.
 // Die Pose liest ihre Auslösung aus schlag und ritt, sie löst selbst nichts aus.
 Ausholen Muster(float vor,float los,float seite,float dauer){
    Ausholen pose=default;
    if(m.k<9){
       // Je Art ein eigener Angriff; die Auslösung kommt weiter aus Fahrt.Muster.
       switch(m.k){
         case 0: // Funkenmolch schnappt aus der Duckhaltung
           pose.hoehe=-.05f*vor+.03f*los;pose.rueck=.08f*vor-.16f*los;pose.kiefer=.3f*vor+.5f*los;pose.hals=6*vor-8*los;break;
         case 1: // Glutspeier wirft den Kopf auf und speit
           pose.hals=18*vor+7*los;pose.kopf=5*vor+5*los;pose.kiefer=.41f*vor;pose.schweif=-4*seite*vor;break;
         case 2: // Kammwache schwingt quer, der Schwanz hält dagegen
           pose.dreh=seite*(15*vor-20*los);pose.schweif=seite*(-7*vor+10*los);pose.brust=-3*vor;break;
         case 3: // Nebelgleiter schlägt mit einem Flügel
           pose.schraeg=seite*(15*vor-22*los);pose.neigung=seite*(6*vor-10*los);pose.spreizen=12*los;break;
         case 4: // Regenfalk bläht sich und schleudert Federn
           pose.hals=18*vor+7*los;pose.kopf=5*vor+5*los;pose.fluegel=14*vor-12*los;pose.spreizen=-14*vor+20*los;pose.kiefer=.41f*vor;break;
         case 5: // Wogenreiher sticht mit dem Schnabel nach unten
           pose.hals=24*vor-30*los;pose.kopf=12*vor-16*los;pose.brust=5*vor-9*los;pose.hoehe=.06f*vor-.05f*los;break;
         case 6: // Sichelbock hakt seitlich mit dem Horn
           pose.dreh=seite*(10*vor-16*los);pose.neigung=seite*(-8*vor+18*los);pose.hals=-9*vor;break;
         case 7: // Glanzhorn hebt das Geweih zum Licht
           pose.stampfen=.32f*vor*(1-los);pose.becken=7*pose.stampfen;pose.hals=24*vor+28*los;pose.kopf=11*vor+26*los;pose.kiefer=.41f*vor;break;
         default: // Gratwächter steigt an und rammt
           pose.stampfen=.6f*vor*(1-los);pose.becken=9*pose.stampfen;pose.hals=-14*vor;pose.kopf=-10*vor;pose.brust=-4*vor;break;
       }
       return pose;
    }
    int art=Max(0,m.combo-1)%5;
    if(hirsch){
       switch(art){
         case 0: // Krone nach vorn
           pose.hals=-7*vor;pose.kopf=-10*vor;
           pose.rueck=.094f*vor-.091f*los;
           break;
         case 1: // Beide Vorderhufe lösen sich vor dem Aufstampfen
           pose.stampfen=vor*(1-los);
           pose.becken=14*pose.stampfen;pose.brust=7*vor;
           pose.hals=9*vor+17*los;pose.kopf=7*vor+22*los;
           pose.hoehe=.118f*vor-.107f*los;pose.rueck=.088f*vor;
           break;
         case 2: // Tief vor dem Ansturm
           pose.brust=-5*vor;pose.hals=-16*vor;pose.kopf=-13*vor;
           pose.hoehe=-.091f*vor;pose.schweif=4*seite*vor;
           break;
         case 3: // Glockenruf
           pose.hals=32*vor+41*los;pose.kopf=27*vor+39*los;
           pose.brust=7*vor+7*los;pose.kiefer=.59f*vor;
           pose.hoehe=.177f*vor;pose.rueck=-.077f*vor;
           break;
         default: // Abwechselnde Hiebe folgen dem tatsächlichen Schlagzähler
           float s=(hieb%2==0?1:-1)*seite;
           pose.dreh=seite*12*vor+s*22*los;
           pose.neigung=-s*17*los-seite*8*vor;
           pose.kopf=8*vor+14*los;pose.hals=5*los;
           break;
       }
    }else if(vogel){
       switch(art){
         case 0: // Fächer nach vorn schleudern
           pose.spreizen=16*vor+22*los;pose.fluegel=-18*vor-6*los;
           pose.hals=-8*vor;pose.kiefer=.39f*vor;
           pose.rueck=.096f*vor-.091f*los;
           break;
         case 1: // Aufwind
           pose.fluegel=7*vor-17*los+16*Sin(9*dauer)*vor;
           pose.hoehe=-.113f*vor+.173f*los;pose.kopf=5*vor+11*los;
           pose.brust=-4*vor+7*los;
           break;
         case 2: // Die Füße werden erst mit dem echten Sprint angezogen
           pose.flug=ansturm;pose.hoehe=.342f*pose.flug;
           pose.brust=-11*vor-6*los;pose.kopf=-11*vor;
           pose.hals=-17*vor-6*los;pose.fluegel=-13*vor-4*los;
           pose.spreizen=-16*vor-27*los;pose.rueck=-.112f*los;
           break;
         case 3: // Einseitiger Flügelschlag
           pose.dreh=seite*(14*vor-15*los);pose.neigung=seite*(7*vor-9*los);
           pose.schraeg=seite*(13*vor-18*los);
           pose.spreizen=11*los;
           break;
         default: // Federregen
           pose.fluegel=19*vor+16*los;pose.spreizen=-19*vor+7*los;
           pose.hals=13*vor+14*los;pose.kopf=9*vor+24*los;
           pose.hoehe=.082f*vor;pose.kiefer=.25f*vor;
           pose.schweif=5*Sin(dauer*9)*vor;
           break;
       }
    }else{
       switch(art){
         case 0: // Kopfstoß
           pose.hals=-5*vor-6*los;pose.kiefer=-.21f*vor-.52f*los;
           pose.hoehe=-.052f*vor;pose.rueck=.099f*vor-.082f*los;
           break;
         case 1: // Breiter Seitenschlag und Gegenbewegung des Schwanzes
           pose.dreh=seite*(20*vor-23*los);pose.schweif=seite*(-7*vor+11*los);
           pose.neigung=seite*(-6*vor+7*los);
           break;
         case 2: // Feuerkegel
           pose.hals=13*vor-4*los;pose.kopf=7*vor-5*los;
           pose.kiefer=.61f*vor+.24f*los;pose.hoehe=.077f*vor;
           break;
         case 3: // Glutsteine im hohen Bogen
           pose.brust=6*vor;pose.hals=13*vor+21*los;
           pose.kopf=12*vor+19*los;pose.kiefer=.246f*vor;
           pose.rueck=-.113f*vor;
           break;
         default: // Wuchtiges Aufstampfen
           pose.stampfen=vor*(1-los);
           pose.becken=11*pose.stampfen;pose.brust=5*vor;
           pose.hoehe=.124f*vor-.083f*los;
           pose.hals=4*vor-7*los;pose.kiefer=-.42f*los;
           break;
       }
    }
    return pose;
 }
 sealed class Bein {
    public int oben,mitte,unten,fuss;
    public bool vorn,gesetzt;
    public int seite;
    public Vector3 punkt,abdruck,achse,weg;
    public float a,b;
 }
 sealed class Harz {
    public int i;
    public Vector3 vorher,zug,tempo;
 }
 public Wildgang(int art,Wache m,Dictionary<string,int> nr,Vector3[] basis){
    this.m=m;this.basis=basis;vogel=art==1;hirsch=art==2;
    p=new Vector3[basis.Length];q=new Quaternion[basis.Length];
    rumpf=nr["rumpf"];brust=nr["brust"];hals=nr["hals"];kopf=nr["kopf"];kiefer=nr["kiefer"];
    ohren=new[]{nr["ohrL"],nr["ohrR"]};
    schweif=new int[vogel||hirsch?2:5];
    for(int i=0;i<schweif.Length;i++)schweif[i]=nr["schweif"+i];
    if(vogel){
       fluegel=new[]{nr["fluegelL0"],nr["fluegelR0"]};
       if(nr.ContainsKey("kielL")){
          kiel=new[]{nr["kielL"],nr["kielR"]};
          federlast=new float[2];
       }
    }else if(hirsch&&nr.ContainsKey("harzL0")){
       harz=new Harz[6];
       for(int i=0;i<6;i++)harz[i]=new Harz{i=nr[(i<3?"harzL":"harzR")+(i%3)]};
    }else if(!hirsch&&nr.ContainsKey("grat0"))grat=new[]{nr["grat0"],nr["grat1"],nr["grat2"]};
    beine=new Bein[vogel?2:4];
    for(int i=0;i<beine.Length;i++){
       var l=beine[i]=new Bein{vorn=i>1,seite=i%2==0?-1:1};
       string n=(l.vorn?"vor":"hinter")+(l.seite<0?"L":"R");
       l.oben=nr[n+"0"];l.mitte=nr[n+"1"];l.unten=nr[n+"2"];l.fuss=nr[n+"3"];
       l.a=Vector3.Distance(basis[l.oben],basis[l.mitte]);
       l.b=Vector3.Distance(basis[l.mitte],basis[l.unten]);
    }
    versatz=(m.id*.618034f%1)*PI*2;
    weite=hirsch?1.83f:vogel?1.72f:1.518f;
 }
 static float S(float a,float b,float t){
    float u=Clamp01((t-a)/(b-a));
    return u*u*(3-2*u);
 }
 // Y-X-Z wie beim Szenenaufbau. Kein Rücklesen von Weltmatrizen pro Gelenk.
 static Quaternion Dreh(float x,float y,float z){
    const float h=PI/360;
    x*=h;y*=h;z*=h;
    float a=Sin(x),b=Cos(x),c=Sin(y),d=Cos(y),e=Sin(z),f=Cos(z);
    return new Quaternion(d*a*f+c*b*e,c*b*f-d*a*e,d*b*e-c*a*f,d*b*f+c*a*e);
 }
 static Quaternion Ausrichten(Vector3 a,Vector3 b){
    Vector3 v=Vector3.Cross(a,b);
    float s=Sqrt(a.sqrMagnitude*b.sqrMagnitude)+Vector3.Dot(a,b);
    float t=Sqrt(v.sqrMagnitude+s*s);
    if(t<.0000001f)return Quaternion.identity;
    return new Quaternion(v.x/t,v.y/t,v.z/t,s/t);
 }
 void Gelenk(int kind,int vater,Quaternion d){
    p[kind]=p[vater]+q[vater]*(basis[kind]-basis[vater]);
    q[kind]=q[vater]*d;
 }
 float Hoehe(Vector3 welt,Func<Vector2,float> boden,float y,float skala){
    if(boden==null||m.tot>.09f||skala<.11f)return 0;
    return Clamp((boden(new Vector2(welt.x,-welt.z))-y)/skala,-.42f,.42f);
 }
 public void Schritt(float zeit,float dt,bool neu,Vector3 ort,float skala,Func<Vector2,float> boden){
    Vector3 weg=ort-vorher;weg.y=0;
    float strecke=weg.magnitude/skala;
    neu|=!bereit||dt>.27f||strecke>3f;
    if(!neu&&dt<=0)return;
    bereit=true;
    dt=Clamp(dt,0,.25f);
    var vor=Dreh(0,-m.winkel*Rad2Deg,0);
    var rueck=new Quaternion(-vor.x,-vor.y,-vor.z,vor.w);
    float drehung=neu?0:Atan2(Sin(m.winkel-winkel),Cos(m.winkel-winkel));
    bool lebt=m.tot<=0&&m.hp>0, rennt=lebt&&m.ritt>0;
    bool laeuft=lebt&&(m.bewegt||rennt||Abs(drehung)>.396f*dt&&m.starr<=0);
    float phaseWeg=0;
    bool singt=lebt&&m.starr<=0&&m.gesang>0&&m.ansage>0;
    float u=singt?Clamp01(1-m.gesang/m.ansage):0;
    float h=neu?1:1-Exp(-dt*13);
    bewegung=Lerp(bewegung,laeuft?1:0,h);
    alarm=Lerp(alarm,lebt&&m.alarm>0?1:0,neu?1:1-Exp(-dt*7));
    starr=Lerp(starr,lebt&&m.starr>0?1:0,h);
    ansturm=Lerp(ansturm,rennt?1:0,neu?1:1-Exp(-dt*26));
    float ziel=singt?S(0,.35f,u)*(.733f+.267f*Sin(u*PI)):0;
    aufzug=Lerp(aufzug,ziel,neu?1:1-Exp(-dt*(singt?21:10)));
    if(neu){
       bewegung=laeuft?1:0;takt=(m.spur*m.tempo/(weite*skala)+versatz*.16f)%1;
       richtung=Vector3.back;umkehr=0;
       schrittweite=Max(weite,m.tempo/(4.47f*skala));
    }else{
       umkehr=Lerp(umkehr,Clamp(drehung/Max(.012f,dt)*.243f,-1,1),h);
       if(laeuft&&(strecke>.00001f||Abs(drehung)>.00001f)){
          if(strecke>.00001f){
             var richt=rueck*(weg.normalized);
             richtung=Vector3.Lerp(richtung,richt,Vector3.Dot(richtung,richt)<-.49f?1:h).normalized;
          }
          // Kleine Tiere verkürzen die Stützphase im Spurt. Die zusätzliche
          // Strecke zählt zur Schwungphase, damit die Pfoten nicht gleiten.
          float soll=Clamp(strecke/(Max(.001f,dt)*4.47f),weite,weite*1.63f);
          schrittweite=Lerp(schrittweite,soll,h);
          float bogen=Abs(drehung)*(vogel?.36f:hirsch?.77f:.992f);
          phaseWeg=Min((strecke+bogen)/schrittweite,dt*5.13f);
          takt=(takt+phaseWeg)%1;
       }else if(bewegung>.002f)takt=(takt+dt*bewegung*1.52f)%1;
    }
    vorher=ort;winkel=m.winkel;
    float t=zeit+versatz,t0=t;
    float fall=S(.042f,.722f,m.tot);
    float still=1-S(0,.46f,m.tot);
    float hit=S(0,.151f,m.treffer)*S(.198f,.163f,m.treffer)*still;
    float stosst=lebt&&m.starr<=0?S(0,.229f,m.schlag)*S(.332f,.258f,m.schlag):0;
    float wechsel=lebt?Sin(Clamp01(m.schwung/.743f)*PI):0;
    float stoss=Max(stosst,ansturm);
    float laden=aufzug*(1-stoss*.73f)*(1-starr)*still;
    if(neu||kombination!=m.combo){kombination=m.combo;hieb=0;letzterSchlag=0;}
    if(m.schlag>letzterSchlag+.011f)hieb++;
    letzterSchlag=m.schlag;
    float seite=m.combo%2==0?1:-1;
    var pose=Muster(laden,stoss,seite,Max(0,m.ansage-m.gesang));
    // Alltag und Abwehr aus dem Zustand der Fahrt: ruhen, fressen, gegen einen Hieb stemmen, flüchten.
    float weich=neu?1:1-Exp(-dt*4);bool alltag=lebt&&m.alarm<=0&&m.verdacht<=0;
    ruhe=Lerp(ruhe,alltag&&!m.bewegt&&(m.tat==Tat.Ruhen||m.ergeben)?1:0,weich);
    frass=Lerp(frass,alltag&&!m.bewegt&&m.tat==Tat.Fressen?1:0,weich);
    stemmen=Lerp(stemmen,lebt&&(m.abwehr>0||alltag&&m.droht>0)?1:0,neu?1:1-Exp(-dt*16));
    flucht=Lerp(flucht,lebt&&(m.flucht>0||m.scheu>0)?1:0,weich);
    pose.hoehe-=(hirsch?.62f:vogel?.3f:.27f)*ruhe+(vogel||hirsch?0:.06f)*frass+(hirsch?.16f:.08f)*stemmen;
    pose.hals+=(hirsch?-10:vogel?-6:-13)*ruhe+(hirsch?-68+4*Sin(2.7f*t0):vogel?-40+7*Sin(4.1f*t0):-27+5*Sin(3.3f*t0))*frass-(hirsch?17:9)*stemmen-9*flucht;
    pose.kopf+=(hirsch?-24:vogel?-20:-17)*frass-(hirsch?13:4)*stemmen-6*ruhe;
    pose.brust-=5*stemmen+(hirsch?8:vogel?0:5)*frass;pose.fluegel+=9*stemmen;pose.kiefer+=.22f*frass*Max(0,Sin(9*t0));pose.rueck+=.07f*stemmen;
    if(Lahm>0||lahm>0)LahmKopf(ref pose,dt,neu,t0);
    float atem=Sin(t*(hirsch?2.16f:vogel?2.97f:1.892f))*(1-bewegung*.68f)*still;
    float phase=takt*(2*PI);
    float ab=Sin(phase)*bewegung;
    float tritt=-Cos(phase*2-1.6f)*bewegung;
    float wach=alarm*(1-laden)*(1-starr);
    float dreh=umkehr*bewegung;
    float tempo=Min(1,bewegung+ansturm);
    float druck=laden*(.83f+.17f*Sin(11*t));
    float berg=0;
    if(boden!=null&&m.tot<=0&&skala>.11f){
       Vector3 vers=vor*(Vector3.back*(.7f*skala));
       float v=Hoehe(ort+vers,boden,ort.y,skala),r=Hoehe(ort-vers,boden,ort.y,skala);
       berg=Clamp(Atan((v-r)/1.4f)*Rad2Deg,-14,14);
    }
    float schritt=(hirsch?.058f:vogel?.069f:.04f)*tritt;
    float seitlich=(vogel?.091f:hirsch?.036f:.059f)*ab;
    float senke=(hirsch?.138f:.09f)*druck+.109f*starr+.081f*hit;
    float z=(hirsch?.143f:.115f)*laden-(hirsch?.182f:.136f)*stoss+.116f*hit+pose.rueck;
    float y=schritt+.011f*atem-senke+(vogel?.136f*stoss:.046f*wechsel)+pose.hoehe;
    y-=(hirsch?.947f:vogel?.626f:.453f)*fall;
    p[rumpf]=basis[rumpf]+new Vector3(seitlich+.179f*fall,y+berg*-.0081f,z);
    q[rumpf]=Dreh(berg+tritt*1.6f-stoss*2+fall*2+pose.becken,ab*3.2f-dreh*3.7f,ab*2.1f-dreh*5.2f+fall*14);
    float keil=hirsch?-4.46f:vogel?2.17f:-3.67f;
    Gelenk(brust,rumpf,Dreh(.74f*atem+.81f*tritt+keil*laden+hit*2.2f+wechsel*3.8f
           -(hirsch?5.7f:3.88f)*stoss-2.65f*starr-4*fall+pose.brust,
           -ab*4.3f+dreh*2.3f+pose.dreh*.49f,ab*-3.22f+pose.neigung*.38f));
    float frei=(1-alarm*.86f)*(1-tempo)*(1-starr)*still;
    float blick=(Sin(.911f*t)*6.8f+Sin(1.674f*t)*2.1f)*frei-dreh*9.3f;
    float neigung=-.52f*berg+.88f*atem-1.37f*tritt;
    float vorn=-2.71f*tempo+wach*2.1f-starr*13.8f+wechsel*6.4f+hit*8.3f;
    float halswinkel=hirsch?-12.1f*laden-30.21f*stoss-31*fall:
                     vogel?7.63f*laden-9.3f*stoss-21*fall:-5.68f*laden+4.1f*stoss-11*fall;
    float kopfwinkel=hirsch?-9.2f*laden-32.4f*stoss-19*fall:
                     vogel?9.61f*laden-7.27f*stoss-27*fall:4.95f*laden+1.6f*stoss-12*fall;
    Gelenk(hals,brust,Dreh(neigung+vorn+halswinkel+pose.hals,
            blick*.58f+seite*hit*8.2f+pose.dreh*.51f,seite*hit*4.32f+pose.neigung*.23f));
    Gelenk(kopf,hals,Dreh(kopfwinkel-atem*.66f-wach*2.1f+hit*6.07f+
        frei*(Sin(1.782f*t)*2.2f+Sin(.72f*t)*2.04f)+pose.kopf,
        blick*.53f+seite*(laden*4.44f-stoss*7.61f),
        seite*(hit*8.36f+starr*7.3f)+frei*(vogel?8:3.14f)*Sin(t*2.25f)-fall*17.4f+pose.neigung*.39f));
    float maul=Clamp01(.052f+.028f*atem+.377f*laden+.76f*stoss+.48f*wechsel+.25f*hit+pose.kiefer);
    Gelenk(kiefer,kopf,Dreh(-(hirsch?12.4f:vogel?25.6f:31.8f)*maul,0,0));
    for(int j=0;j<2;j++){
       float s=j==0?-1:1;
       float zucken=Pow(Max(0,Cos(2.89f*t+3.46f*j)),16)*Sin(16*t+j)*frei;
       Gelenk(ohren[j],kopf,Dreh(atem*2.32f+zucken*8,s*(wach*7.7f-laden*16+zucken*8.3f-stoss*7.2f),
               s*(Sin(2.609f*t+s)*2.68f+wechsel*14.8f-starr*14.2f+7*laden)));
    }
    for(int j=0;j<schweif.Length;j++){
       float schwung=Sin(2.37f*t-.73f*j);
       float a=Sin(phase-.598f*j)*bewegung;
       float faktor=vogel?.75f:hirsch?1.65f:1;
       Gelenk(schweif[j],j==0?rumpf:schweif[j-1],Dreh(
          (-.51f*berg*(j==0?1:0)+atem*.56f-1.05f*tritt-2.77f*laden+2.03f*stoss-.76f*schwung-1.72f*fall)*faktor,
          (4.38f*schwung+3.67f*a+3.7f*dreh+seite*3.71f*hit)*faktor+pose.schweif,1.56f*schwung));
    }
    if(vogel){
       float hub=Sin(phase+.31f)*bewegung;
       float offen=Clamp01(.25f*wach+.27f*bewegung+.82f*laden+.74f*stoss+.66f*wechsel);
       for(int j=0;j<2;j++){
          int i=fluegel[j];float s=j==0?-1:1;
          float rueckzug=(j==1&&(m.bruch&1)!=0)?.72f:1;
          float hoch=offen*rueckzug;
          float schlag=hub*8.32f+atem*2.3f+17.6f*laden-.88f*stoss+hit*9.1f+pose.fluegel+s*pose.schraeg;
          Gelenk(i,brust,Dreh(-schlag*.25f,
              -s*(11.7f-11*hoch+4*starr),s*(2.3f+schlag+12.6f*hoch+5.7f*fall)));
          Gelenk(i+1,i,Dreh(atem*1.32f+tritt*.91f,
              s*(2.3f+hoch*1.71f),s*(1.17f+4.72f*hoch-1.7f*schlag*.1f)));
          Gelenk(i+2,i+1,Dreh(-2.87f*atem-3.1f*hub-3.61f*laden,
              s*(-14.7f+21.2f*hoch-3.53f*hit+pose.spreizen),s*(3.92f+5.4f*Sin(phase-.89f)*bewegung-4.9f*stoss)));
          if(kiel!=null){
             // Die Handschwingen biegen sich erst hinter dem Handgelenk.
             float last=schlag+12.6f*hoch+5.7f*fall;
             federlast[j]=Lerp(federlast[j],last,neu?1:1-Exp(-dt*12.7f));
             float nach=Clamp((federlast[j]-last)*.681f,-12,12);
             Gelenk(kiel[j],i+2,Dreh(-nach*.38f,s*(nach*.423f+2.32f*atem),
                 s*(nach+1.86f*Sin(t*3.13f-.29f*j)*still-2.27f*starr)));
          }
       }
    }else if(harz!=null)Pendeln(ort,vor,rueck,skala,dt,neu);
    else if(grat!=null){
       for(int j=0;j<grat.Length;j++){
          int i=grat[j];float w=S(-.36f,.572f,basis[i].z-.005f);
          p[i]=Vector3.Lerp(p[brust]+q[brust]*(basis[i]-basis[brust]),
                            p[rumpf]+q[rumpf]*(basis[i]-basis[rumpf]),w);
          var a=q[brust];var b=q[rumpf];
          var d=new Quaternion(Lerp(a.x,b.x,w),Lerp(a.y,b.y,w),Lerp(a.z,b.z,w),Lerp(a.w,b.w,w));
          // Nackenplatten stellen sich beim Befüllen der Glutspalten auf.
          float an=Sin(2.31f*t-.71f*j)*1.76f*still-(13.4f+Sin(11*t-j)*2.34f)*laden;
          q[i]=d.normalized*Dreh(an+stoss*7.7f+fall*14.1f,0,-1.3f*ab);
       }
    }
    if(!hirsch)Freiheit(ort,vor,skala,boden);
    foreach(var l in beine)Fuss(l,neu,ort,vor,rueck,boden,skala,fall,stoss,laden,phaseWeg,pose);
    if(lahm>0)LahmBein(t0);
    if(SohlenAusgleich&&boden!=null&&Sohlenpunkte!=null&&fall<.01f)
       foreach(var l in beine)Sohlenkorrektur(l,ort,vor,skala,boden);
    licht=new Vector4(Clamp01(laden+.87f*stoss+.54f*wechsel),hit,Clamp01(.38f*alarm+.303f*m.phase),
                     (1-S(.015f,.86f,m.tot))*(.959f+.041f*atem));
 }


 // Die Anhänger hängen in Weltrichtung. Bei einem Richtungswechsel folgt
 // ihre Last der Bewegung ihres eigenen Ansatzes gedämpft und zeitversetzt.
 void Pendeln(Vector3 ort,Quaternion vor,Quaternion rueck,float skala,float dt,bool neu){
    int n=Max(1,CeilToInt(dt*120));
    float schritt=dt/n,reibe=Exp(-5.76f*schritt);
    for(int j=0;j<harz.Length;j++){
       var f=harz[j];int i=f.i;
       p[i]=p[kopf]+q[kopf]*(basis[i]-basis[kopf]);
       var anker=ort+vor*(p[i]*skala);
       if(neu)f.zug=f.tempo=Vector3.zero;
       else{
          var v=(anker-f.vorher)/Max(.0001f,skala*dt);
          v.y=0;
          var ziel=Vector3.ClampMagnitude(v*-.078f,.46f);
          float feder=48.2f+5.31f*(j%3);
          for(int k=0;k<n;k++){
             f.tempo=(f.tempo+(ziel-f.zug)*(feder*schritt))*reibe;
             f.zug=Vector3.ClampMagnitude(f.zug+f.tempo*schritt,.531f);
          }
       }
       f.vorher=anker;
       q[i]=Ausrichten(Vector3.down,Vector3.down+rueck*f.zug);
    }
 }

 // Untere Extrempunkte der konvexen Hüllen im Binderaum. Nach dem Mischen
 // der Pose wird der ganze betroffene Ast um seinen Ansatz angehoben.
 void Freiheit(Vector3 ort,Quaternion vor,float skala,Func<Vector2,float> boden){
    float Bedarf(int wurzel,int i,float x,float y,float z,float seite){
       var punkt=p[i]+q[i]*(new Vector3(x,y,z)-basis[i]);
       float grenze=.026f;
       if(boden!=null&&skala>.11f&&m.tot<.48f){
          var welt=ort+vor*(punkt*skala);
          grenze+=Clamp((boden(new Vector2(welt.x,-welt.z))-ort.y)/skala,-.49f,.883f);
       }
       float mangel=grenze-punkt.y;
       if(mangel<=0)return 0;
       float hebel=Max(.174f,(punkt.z-p[wurzel].z)*seite);
       return Min(23,Atan(mangel/hebel)*Rad2Deg*1.037f);
    }
    void Heben(int wurzel,int i,Quaternion d){
       p[i]=p[wurzel]+d*(p[i]-p[wurzel]);
       q[i]=d*q[i];
    }
    int a=schweif[0];
    float hinten=0;
    if(vogel){
       for(int j=0;j<2;j++){
          int i=fluegel[j];float s=j==0?-1:1;
          float an=Bedarf(i,i,.519f*s,.464f,1.282f,1);
          an=Max(an,Bedarf(i,i+1,.698f*s,.479f,1.399f,1));
          an=Max(an,Bedarf(i,i+1,1.31f*s,.533f,1.807f,1));
          if(j==0||(m.bruch&1)==0){
             int hand=kiel==null?i+2:kiel[j];
             an=Max(an,Bedarf(i,hand,1.403f*s,.564f,1.742f,1));
             an=Max(an,Bedarf(i,hand,1.626f*s,.589f,1.921f,1));
             an=Max(an,Bedarf(i,hand,2.07f*s,.791f,2.181f,1));
          }
          if(an>.001f){
             var d=Dreh(-an,0,0);
             Heben(i,i,d);Heben(i,i+1,d);Heben(i,i+2,d);
             if(kiel!=null)Heben(i,kiel[j],d);
          }
          hinten=Max(hinten,Bedarf(a,schweif[1],s*.383f,.698f,2.217f,1));
       }
       hinten=Max(hinten,Bedarf(a,schweif[1],0,.655f,2.35f,1));
    }else{
       float vorn=0;
       for(int j=0;j<2;j++){
          float s=j==0?-1:1;
          vorn=Max(vorn,Bedarf(hals,kiefer,s*.2f,.632f,-1.398f,-1));
          vorn=Max(vorn,Bedarf(hals,kiefer,s*.12f,.564f,-1.593f,-1));
       }
       if(vorn>.001f){
          var d=Dreh(vorn,0,0);
          Heben(hals,hals,d);Heben(hals,kopf,d);Heben(hals,kiefer,d);
          Heben(hals,ohren[0],d);Heben(hals,ohren[1],d);
       }
       hinten=Bedarf(a,schweif[1],-.01f,.624f,1.605f,1);
       hinten=Max(hinten,Bedarf(a,schweif[2],.022f,.547f,2.21f,1));
       hinten=Max(hinten,Bedarf(a,schweif[3],.056f,.589f,2.551f,1));
       hinten=Max(hinten,Bedarf(a,schweif[4],.153f,.729f,3.363f,1));
    }
    if(hinten>.001f){
       var d=Dreh(-hinten,0,0);
       foreach(int i in schweif)Heben(a,i,d);
    }
 }

 // Correct the deformed two-bone skin points, not a rigid foot proxy. Only
 // the mounted animal opts in; the bounded sample is prepared once per model.
 void Sohlenkorrektur(Bein l,Vector3 ort,Quaternion vor,float skala,Func<Vector2,float> boden){
   int h=(l.vorn?2:0)+(l.seite>0?1:0);var probes=Sohlenpunkte[h];
   if(probes==null||probes.Length==0)return;
   for(int iteration=0;iteration<2;iteration++){
     float hebung=0;
     foreach(var v in probes){
       var a=p[v.a]+q[v.a]*(v.punkt-basis[v.a]);
       var b=p[v.b]+q[v.b]*(v.punkt-basis[v.b]);
       var welt=ort+vor*((a*v.wa+b*v.wb)*skala);
       float druck=(v.a==l.fuss||v.a==l.unten?v.wa:0)+(v.b==l.fuss||v.b==l.unten?v.wb:0);
       if(druck<.1f)continue;
       float mangel=boden(new Vector2(welt.x,-welt.z))+.002f-welt.y;
       hebung=Max(hebung,mangel/(Max(.001f,skala)*druck));
     }
     hebung=Min(.10f,hebung);if(hebung<.0001f)break;
     p[l.fuss].y+=hebung;p[l.unten].y+=hebung;
     var start=p[l.oben];var ziel=p[l.unten];var achse=ziel-start;float laenge=Max(.001f,achse.magnitude);achse/=laenge;
     var ruhe=basis[l.mitte]-basis[l.oben];var grund=(basis[l.unten]-basis[l.oben]).normalized;
     var pol=ruhe-grund*Vector3.Dot(ruhe,grund);var knick=(pol-achse*Vector3.Dot(pol,achse)).normalized;
     float reich=Clamp(laenge,Abs(l.a-l.b)+.022f,l.a+l.b-.006f);
     float x=(l.a*l.a-l.b*l.b+reich*reich)/(2*reich);
     var mitte=start+achse*(x+(laenge-reich)*.5f)+knick*Sqrt(Max(.0001f,l.a*l.a-x*x));
     p[l.mitte]=mitte;q[l.oben]=Ausrichten(ruhe,mitte-start);q[l.mitte]=Ausrichten(basis[l.unten]-basis[l.mitte],ziel-mitte);
   }
 }
 void Fuss(Bein l,bool neu,Vector3 ort,Quaternion vor,Quaternion rueck,
           Func<Vector2,float> boden,float skala,float fall,float stoss,float laden,float phaseWeg,Ausholen pose){
    // Zweitakt im Trab. Beim Glutpanzer versetzen die Vorderbeine den Takt.
    float u=(takt+(l.seite==1?.5f:0)+(l.vorn?(hirsch?.5f:.389f):0))%1;
    float stand=Max(.418f,(vogel?.535f:hirsch?.559f:.592f)*weite/schrittweite);
    float schwingen=Clamp01((u-stand)/(1-stand));
    float heben=Sin(PI*schwingen);
    heben*=heben;
    float zug=bewegung*(1-fall)*(1-pose.flug);
    float schritt=.5f*stand-u+(u>=stand?1:0);
    var sohle=basis[l.fuss];sohle.y=0;
    var achseWelt=ort+vor*(sohle*skala);
    if(neu)l.weg=richtung*schrittweite;
    else if(phaseWeg>.00001f){
       var schub=rueck*((achseWelt-l.achse)/(skala*phaseWeg));schub.y=0;
       l.weg=Vector3.ClampMagnitude(schub,schrittweite*1.14f);
    }
    l.achse=achseWelt;
    sohle+=l.weg*(zug*schritt);
    // Die Stützphase merkt sich einen festen Punkt in Weltmetern. Bei Versetzen,
    // starker Drehung und Bleiben am Hindernis löst sich der Griff wieder.
    Vector3 gesetzt=ort+vor*(sohle*skala);
    bool pflanzen=u<stand&&zug>.06f&&fall<.01f;
    int fussNr=(l.vorn?2:0)+(l.seite>0?1:0);
    SohlenStuetze[fussNr]=fall<.01f&&(zug<=.06f||u<stand);
    if(u>=stand&&zug>.06f&&!neu){
       if(l.gesetzt)l.abdruck=l.punkt;
       float weg=S(.079f,.921f,schwingen);
       Vector3 delta=l.abdruck-gesetzt;delta.y=0;
       if(delta.sqrMagnitude<schrittweite*schrittweite*skala*skala*2.88f)
          gesetzt+=delta*(1-weg);
    }else if(pflanzen&&l.gesetzt&&!neu){
       var d=l.punkt-gesetzt;d.y=0;
       float weit=d.magnitude/skala;
       float los=S(.411f,.827f,weit);
       gesetzt+=d*(1-los);
    }
    if(neu||zug<=.06f)l.abdruck=gesetzt;
    l.gesetzt=pflanzen;l.punkt=gesetzt;
    sohle=rueck*(gesetzt-ort)/skala;
    sohle.x+=l.seite*heben*.051f*zug;
    sohle.y=Hoehe(gesetzt,boden,ort.y,skala);
    float neigung=0,rolle=0;
    if(boden!=null&&m.tot<=0&&skala>.11f){
       var laengs=vor*(Vector3.back*(.122f*skala));
       var quer=vor*(Vector3.right*(.113f*skala));
       float h=Hoehe(gesetzt+laengs,boden,ort.y,skala)-Hoehe(gesetzt-laengs,boden,ort.y,skala);
       float k=Hoehe(gesetzt+quer,boden,ort.y,skala)-Hoehe(gesetzt-quer,boden,ort.y,skala);
       neigung=Clamp(Atan(h/.244f)*Rad2Deg,-21,21);
       rolle=Clamp(Atan(k/.226f)*Rad2Deg,-19,19);
    }
    sohle.y+=heben*zug*(vogel?.268f:hirsch?.234f:.177f);
    sohle+=new Vector3(l.seite*(vogel?.121f:.226f)*fall,0,(l.vorn?-.254f:.155f)*fall);
    if(l.vorn&&pose.stampfen>.001f){
       sohle+=new Vector3(.031f*l.seite,hirsch?.608f:.398f,hirsch?.123f:.057f)*pose.stampfen;
    }else if(l.vorn&&hirsch&&l.seite==1){
       float scharren=.106f*laden*(1-stoss);
       sohle+=new Vector3(.026f,1.08f,1.34f)*scharren;
    }
    if(vogel)sohle+=new Vector3(0,.691f,.426f)*pose.flug;
    q[l.fuss]=Dreh(neigung-11.2f*zug*heben*Cos(schwingen*PI)-25*pose.flug-(l.vorn?16*pose.stampfen:0),0,rolle);
    p[l.fuss]=sohle+q[l.fuss]*(Vector3.up*basis[l.fuss].y);
    int stamm=l.vorn?brust:rumpf;
    var start=p[stamm]+q[stamm]*(basis[l.oben]-basis[stamm]);
    p[l.oben]=start;
    float mitnahme=(sohle.z-basis[l.fuss].z);
    float winkel=Clamp(-mitnahme*(vogel?33:hirsch?44:23),-24,24);
    winkel-=heben*zug*(vogel?21:8)+22*pose.flug+(l.vorn?22*pose.stampfen:0);
    winkel+=fall*(l.vorn?44:-35);
    // Vom Ballen zum Sprunggelenk, dann analytisch über den Ellbogen oder das Knie.
    q[l.unten]=Dreh(winkel,0,-l.seite*fall*8.6f);
    var ziel=p[l.fuss]+q[l.unten]*(basis[l.unten]-basis[l.fuss]);
    p[l.unten]=ziel;
    var achse=ziel-start;
    var laenge=Max(.001f,achse.magnitude);
    achse/=laenge;
    var ruhe=basis[l.mitte]-basis[l.oben];
    var grund=(basis[l.unten]-basis[l.oben]).normalized;
    var pol=ruhe-grund*Vector3.Dot(ruhe,grund);
    pol+=new Vector3(l.seite*fall*.285f,0,0);
    var knick=(pol-achse*Vector3.Dot(pol,achse)).normalized;
    float reich=Clamp(laenge,Abs(l.a-l.b)+.022f,l.a+l.b-.006f);
    float x=(l.a*l.a-l.b*l.b+reich*reich)/(2*reich);
    var gelenk=start+achse*(x+(laenge-reich)*.5f)+knick*Sqrt(Max(.0001f,l.a*l.a-x*x));
    p[l.mitte]=gelenk;
    q[l.oben]=Ausrichten(ruhe,gelenk-start);
    q[l.mitte]=Ausrichten(basis[l.unten]-basis[l.mitte],ziel-gelenk);
 }
}
}
