using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Aschflut {
// Jede Entscheidung hat den eigenen kleinen Zufallszustand des Tieres.
// Laden, Verlassen und erneutes Betreten erzeugen wieder dieselbe Population.
sealed class TalfaunaTier {
 public int nr,art;
 public float frassZeit;
 public readonly Erschoepfung.Zustand kraft=new Erschoepfung.Zustand();
 public uint saat;
 public Vector2 ort,heim,start,ziel,gefahr,weg;
 public float mass,ton,winkel,hoch,zeit,alter,ruhe,aufmerksam,flucht,mut,probe,ruf,heben;
 public float picke,folgend,blick,seite,flattern,ausbreiten,gleiten,knick,strecke,gewarnt;
 public float planzeit,dauer,schritt,naechster,peilung,davor,fluegel,aufsetzen;
 public int spruenge;
 // Tagesleben: 0 Futter, 1 Wasser, 2 Schlaf, 3 Rast (siehe TalfaunaLeben.cs).
 public int lage;
 public bool hatWasser,hatSchutz,gesucht;
 public Vector2 futter,wasser,schutz;
 public float lagepruefung;
 // Standortwahl (siehe TalfaunaStandort.cs): gewählter Platz und dessen Zeit-/Wetter-Schlüssel.
 public int wetterstufe,standortKey=-1;
 public bool hatPlatz;
 public Vector2 platz;
 public bool ruft,flieht,fliegt,unterwegs;
 // Fangen (TalfaunaFang.cs): gefangene Tiere fehlen, Zutrauen 0..1 verkleinert die Scheu vor der Figur.
 public bool fort;
 public float zutrauen;
 public Vector2 schreck; // Quelle der letzten Flucht, für die Prüfausgabe
 public float Los(){
    saat=unchecked(1664525u*saat+1013904223u);
    return (saat>>8)*(1f/16777216);
 }
 public float Bereich(float a,float b)=>Lerp(a,b,Los());
}

sealed partial class TalfaunaTal {
 public readonly List<TalfaunaTier> tiere=new List<TalfaunaTier>(40);
 readonly Func<Vector3,Vector3,float,bool> sperre;
 readonly Gebiet g;
 Vector2 vorher;
 float rufpause;
 public TalfaunaTal(Fahrt f,Func<Vector3,Vector3,float,bool> sperre){
    this.sperre=sperre;
    g=f.g;vorher=f.p.ort;rufpause=3.12f;
    // Zwischen Jägertasche und Ausfahrt liegen ruhige, gut einsehbare Futterplätze.
    Setze(0,.72f,55.37f,-1.23f,1.08f);
    Setze(0,1.39f,53.58f,1.87f,.966f);
    Setze(0,.244f,51.96f,-2.16f,1.03f);
    Setze(0,-12.1f,51.35f,-2.23f,1.069f);
    Setze(0,-13.7f,50.33f,1.56f,.977f);
    Setze(0,13.63f,52.85f,.294f,1.04f);
    Setze(0,14.18f,51.38f,-1.87f,1.1f);
    Setze(0,2.13f,24.49f,-.431f,.98f);
    Setze(0,1.41f,23.1f,-2.21f,1.047f);
    Setze(0,-1.92f,-16.31f,-.14f,1.048f);
    Setze(0,-3.11f,-15.86f,2.47f,.99f);
    Setze(0,2.63f,-60.26f,-1.89f,1.036f);
    Setze(1,3.49f,44.82f,-1.207f,1.087f);
    Setze(1,3.22f,43.53f,.619f,.943f);
    Setze(1,-4.37f,42.28f,2.54f,1.12f);
    Setze(1,-16.92f,48.73f,1.62f,1.058f);
    Setze(1,19.08f,48.18f,-1.44f,1.074f);
    Setze(1,-2.71f,33.8f,1.29f,1.129f);
    Setze(1,-2.95f,32.13f,1.84f,.907f);
    Setze(1,14.57f,29.52f,-1.58f,.978f);
    Setze(1,-15.18f,26.42f,2.26f,.931f);
    Setze(1,27.56f,19.64f,.91f,1.083f);
    Setze(1,-33.16f,18.16f,-2.12f,1.03f);
    Setze(1,-2.61f,-30.37f,.37f,1.09f);
    Setze(2,-.54f,50.23f,.59f,1.007f);
    Setze(2,2.526f,51.87f,-.44f,.851f);
    Setze(2,3.86f,43.35f,-.738f,1.113f);
    Setze(2,-3.64f,42.86f,-.76f,1.021f);
    Setze(2,-12.41f,53.61f,.434f,.926f);
    Setze(2,15.46f,51.35f,-1.063f,.961f);
    Setze(2,21.14f,46.6f,-.56f,1.091f);
    Setze(2,-23.55f,45.09f,.388f,1.013f);
    Setze(2,3.814f,28.27f,-.18f,1.08f);
    Setze(2,2.734f,27.33f,.863f,.957f);
    Setze(2,18.53f,28.31f,-.16f,1.08f);
    Setze(2,-17.78f,28.42f,.96f,1.053f);
    Setze(2,-26.91f,35.81f,-.592f,1.075f);
    Setze(2,28.23f,37.54f,-.17f,.86f);
    Setze(2,38.69f,17.74f,-2.43f,.971f);
    Besiedeln();
    Wegtiere();
    Lagervoegel(f);
    foreach(var t in tiere){t.futter=t.heim;t.lagepruefung=t.Bereich(.5f,4);}
    Entzerren();
    // Uhrzeit vor dem ersten Schritt schon die echte (sonst weicht die Erfassung beim Start ab).
    tag=Tagphase(f);
    // Gespeicherter Stand zuerst, danach prüft Einzug die Plätze gegen Heldin und Gegner.
    if(f.k!=null)Lade(f.k.talfauna,f);
    f.Kleintiere=this;Abgleich(f);
    Einzug(f);
 }
 // Das erweiterte Gelände (32 Zonen) bekommt je Zone Vögel, Hasen und Falter
 // an festen, wiederholbaren Plätzen. Zonen mit altem Besatz bleiben unberührt.
 void Besiedeln(){
    if(g.zones.Length<Gebietswechsel.ZonenNeu)return;
    for(int z=0;z<g.zones.Length;z++){
       var zone=g.zones[z];var mitte=zone.P;
       bool bestand=false;
       foreach(var a in tiere)if(a.art!=2&&g.Bezirk(a.heim)==z){bestand=true;break;}
       if(bestand)continue;
       for(int art=0;art<3;art++){
          for(int versuch=0;versuch<6;versuch++){
             int vor=tiere.Count;
             float richtung=z*1.7f+art*2.31f+versuch*.83f;
             float radius=zone.r*(.16f+.07f*(versuch%5));
             var ort=mitte+Dir(richtung)*radius;
             float mass=art==0?.95f+.14f*Frac(z*.37f+art*.21f):
                        art==1?.9f+.23f*Frac(z*.53f+art*.17f):.86f+.24f*Frac(z*.61f+art*.13f);
             Setze(art,ort.x,ort.y,richtung+.41f*Sin(z*1.3f+art),mass);
             if(tiere.Count>vor)break;
          }
       }
    }
 }
 static float Frac(float x)=>x-Floor(x);
 // Nach dem Laden können Heldin oder ein Jagdtier auf dem Futterplatz
 // stehen. Der vertraute Platz bleibt das spätere Rückkehrziel.
 void Einzug(Fahrt f){
    // Unter Tieren zählt für das Versetzen nur mögliche Berührung im Stand: Wer laut Spielstand gerade
    // vorbeiläuft oder überfliegt, bleibt auf seinem Weg. Der neue Platz hat dagegen vollen Abstand.
    bool Besetzt(TalfaunaTier tier,Vector2 punkt,bool neu){
       if((f.p.ort-punkt).sqrMagnitude<1.26f*1.26f)return true;
       foreach(var m in f.k.gegner)if(m.hp>0&&(m.ort-punkt).sqrMagnitude<(m.r+.59f)*(m.r+.59f))return true;
       foreach(var a in tiere){
          if(a==tier||a.art==2||!neu&&(tier.unterwegs||a.unterwegs))continue;
          float d=neu?PlatzRadius(tier.art)+PlatzRadius(a.art):Koerper(tier)+Koerper(a);
          if((a.ort-punkt).sqrMagnitude<d*d)return true;
       }
       return false;
    }
    foreach(var t in tiere){
       // Ein Vogel im Flug ist über Heldin und Jagdtieren, sein Landeplatz wurde beim Abflug geprüft.
       if(t.art==2||t.unterwegs&&t.fliegt||!Besetzt(t,t.ort,false))continue;
       for(int i=0;i<32;i++){
          var ersatz=t.heim+Dir(t.winkel+i*2.399963f)*(2.1f+.109f*i);
          if(!g.Frei(ersatz,t.art==0?.93f:.611f,f.Offen)||!Tragbar(ersatz)||Besetzt(t,ersatz,true))continue;
          t.start=t.ziel=t.ort=ersatz;t.unterwegs=t.fliegt=t.flieht=false;t.hoch=0;t.aufmerksam=1.13f;t.picke=t.folgend=0;
          break;
       }
    }
 }
 void Setze(int art,float x,float z,float winkel,float mass,bool lager=false){
    int i=tiere.Count;
    var ort=new Vector2(x,z);
    float r=art==0?.918f:art==1?.525f:1.04f;
    ort=g.Nahe(ort,r,true,g.zones[g.Bezirk(ort)].P,13);
    if(!g.Frei(ort,r,true))return;
    // Das Lager um den Altar bleibt ruhig: kein Besatz im Kernbereich (außer den wenigen Lagervögeln).
    if(!lager&&g.altar!=null&&(ort-g.altar.P).sqrMagnitude<LagerKern*LagerKern)return;
    foreach(var a in tiere)if(a.art==art&&(ort-a.heim).sqrMagnitude<.41f)return;
    var t=new TalfaunaTier{art=art,nr=i,ort=ort,heim=ort,start=ort,ziel=ort,mass=mass,winkel=winkel,peilung=winkel,
                           saat=(uint)(340939+i*17093)};
    t.zeit=t.Bereich(.34f,17);t.ton=t.Los();t.alter=t.Bereich(0,1.5f);
    t.ruhe=t.Bereich(8,21);t.naechster=i==1?.047f:t.Bereich(.537f,2.21f);
    t.mut=t.Bereich(.88f,1.133f);t.blick=t.Bereich(-.56f,.56f);t.seite=t.blick;
    t.fluegel=t.Bereich(0,2*PI);
    if(i==1){t.picke=.216f;t.folgend=.837f;t.naechster=.782f;}
    if(art==2)t.hoch=.42f+.18f*Sin(t.zeit);
    tiere.Add(t);
 }
 float dunkel;
 const float LauteSchritte=4.6f;
 static Vector2 Dir(float w)=>new Vector2(Sin(w),Cos(w));
 static float Winkel(Vector2 v)=>Atan2(v.x,v.y);
 static float Differenz(float a,float b)=>Atan2(Sin(b-a),Cos(b-a));
 static float S(float a,float b,float t){
    float u=Clamp01((t-a)/(b-a));return u*u*(3-2*u);
 }
 // Ein fahrender Karren ist für die Tiere hörbar, auch außerhalb der Kamera. Stand und Pause lösen keine Flucht aus.
 bool karrenFaehrt;
 Vector2 karrenVorn,karrenAchse;readonly Vector2[] karrenBahn=new Vector2[10];
 void KarrenSpur(Fahrt f){
    karrenFaehrt=f.KarrenTierImWeg=false;
    var m=f.s?.markt;var r=m?.routen!=null&&m.routen.Count==1?m.routen[0]:null;
    if(r==null||r.Weg==null||r.Weg.Count<2||r.WegGesperrt||r.KarrenBergung>0)return;
    f.KarrenStellung(r,out karrenAchse,out var p);var vor=(p-karrenAchse).normalized;
    karrenVorn=p+vor*(m.zugtier?2.3f:.7f);
    float lang=f.HandelswegLaenge(r);for(int i=0;i<karrenBahn.Length;i++)karrenBahn[i]=f.HandelspositionBei(r,Min(1,r.Fortschritt+(i*1.4f+.6f)/lang));
    // Wer am Boden zwischen den nächsten zwei Metern der Spur sitzt, hält den Wagen kurz auf.
    foreach(var t in tiere){if(t.art==2||t.hoch>.5f)continue;for(int i=0;i<(m.zugtier?4:2);i++)if((t.ort-karrenBahn[i]).sqrMagnitude<1.1f){f.KarrenTierImWeg=true;break;}}
    karrenFaehrt=r.Tempo>.05f||r.Wende!=0||f.KarrenTierImWeg;
 }
 bool KarrenBahnFrei(Vector2 q){if((q-karrenVorn).sqrMagnitude<5f||(q-karrenAchse).sqrMagnitude<4f)return false;foreach(var b in karrenBahn)if((q-b).sqrMagnitude<2.6f)return false;return true;}
 public void Schritt(Fahrt f,float dt){
    if(dt<=0)return;
    dt=Min(dt,.25f);KarrenSpur(f);
    float tempo=(f.p.ort-vorher).magnitude/Max(dt,.002f);
    vorher=f.p.ort;
    if(tempo>13)tempo=0;
    int n=Max(1,CeilToInt(dt*50));float h=dt/n;
    foreach(var t in tiere)t.ruft=false;
    float kraftNass=f.KraftNass,kraftTemp=f.KraftTemperaturAm(f.p.ort);
    tag=Tagphase(f);
    bewertet=0;WetterGlaetten(dt);dunkel=1-Weltzeit.Helligkeit(f.k.zeit);
    for(int j=0;j<n;j++){
       rufpause=Max(0,rufpause-h);
       foreach(var t in tiere){
          if(t.fort)continue;
          t.zeit+=h;t.alter+=h;t.ruf=Max(0,t.ruf-h);
          float akt=t.art==2?.7f:t.unterwegs?(t.flieht?1.4f:.85f):0;
          Erschoepfung.Schritt(t.kraft,h,akt,0,0,kraftNass,kraftTemp,false,t.unterwegs&&t.flieht);
          float kraft=Erschoepfung.Tempo(t.kraft,t.unterwegs&&t.flieht);
          if(t.art==2){Falter(t,f,h*kraft);continue;}
          if(t.unterwegs){Reise(f,t,h*kraft);continue;}
          t.probe-=h;t.ruhe-=h;t.lagepruefung-=h;
          t.flucht=Max(0,t.flucht-h);t.gewarnt=Max(0,t.gewarnt-h);t.aufmerksam=Max(0,t.aufmerksam-h);
          if(t.probe<=0){
             Pruefen(t,f,tempo);
             t.probe=t.Bereich(.064f,.122f);
             if(t.unterwegs)continue;
          }
          Ruhe(t,h,(t.ort-f.p.ort).sqrMagnitude);
          // Nur am erreichten Futterplatz, niemals bei Flucht oder am Schlafplatz.
          if(t.lage==0&&!t.unterwegs&&t.aufmerksam<=0&&t.flucht<=0&&(t.ort-t.heim).sqrMagnitude<2.25f){
            t.frassZeit+=h;
            if(t.frassZeit>=3f){
              t.frassZeit-=3f;
              f.Biotop.Entnimm(t.ort,t.art==1?.008f:0,t.art==0?.004f:0);
            }
          }else t.frassZeit=0;
       }
    }
 }

 void Rufen(TalfaunaTier t){
    if(t.art!=0||rufpause>0||t.ruf>0)return;
    t.ruft=true;t.ruf=.34f;rufpause=t.Bereich(6.7f,11.8f);
 }
 void Pruefen(TalfaunaTier t,Fahrt f,float tempo){
    bool vogel=t.art==0;
    float risiko=0;
    Vector2 ursache=t.gefahr;
    void Reiz(Vector2 quelle,float grenze){
       var d=t.ort-quelle;
       float a=d.sqrMagnitude;
       if(a>grenze*grenze*2.35f)return;
       float e=grenze/Max(.02f,Sqrt(a));
       if(e<risiko||a>1.55f&&!g.Direkt(quelle,t.ort,.04f,f.Offen))return;
       risiko=e;ursache=quelle;
    }
    // Ein aufgeschrecktes Nachbartier macht wachsamer: der Radius wächst für kurze Zeit.
    // Im Dunkeln sehen beide Arten schlechter; das Gehör unten bleibt gleich gut.
    float scheu=t.mut*(vogel?1.67f:3.47f)*(t.gewarnt>0?1.3f:1)*(1-.22f*dunkel);
    Reiz(f.p.ort,(scheu+Min(1.43f,tempo*.206f))*(1-.9f*t.zutrauen)+(f.p.aktion>0?.94f:0));
    if(f.k.frau!=null)Reiz(f.k.frau.ort,(scheu+.47f)*(1-.9f*t.zutrauen));
    if(karrenFaehrt){Reiz(karrenVorn,scheu+1.15f);Reiz(karrenAchse,scheu+.58f);}
    foreach(var m in f.k.gegner){
       if(m.hp<=0)continue;
       Reiz(m.ort,scheu+m.r+(m.ritt>0?2.54f:m.bewegt?.91f:.364f));
    }
    // Geräusche brauchen keine Sichtlinie: Rennen, Zauber und Schläge der Heldin, stürmende Gegner.
    // Weit weg heben Tiere nur den Kopf, nahe Geräusche vertreiben sie auch hinter Fels und Stamm.
    // Regen und Wind schlucken den Schall.
    void Laerm(Vector2 quelle,float weite){
       weite*=t.mut*(1-.4f*glattRegen);
       float d=(t.ort-quelle).magnitude;
       if(weite<=0||d>weite)return;
       float e=d<weite*.42f?1.04f:.7f;
       if(e<=risiko)return;
       risiko=e;ursache=quelle;
    }
    Laerm(f.p.ort,(f.p.kunst>=0?9.5f:0)+Clamp((tempo-LauteSchritte)*3.6f,0,8f));
    foreach(var m in f.k.gegner)if(m.hp>0&&m.ritt>0)Laerm(m.ort,8f);
    if(risiko>.677f){
       t.aufmerksam=Max(t.aufmerksam,.811f);
       t.gefahr=ursache;
       t.seite=Clamp(Differenz(t.winkel,Winkel(ursache-t.ort))*.763f,-1,1);
    }
    if(risiko>1&&t.flucht<=0){
       t.schreck=ursache;
       Vector2 weg=t.ort-ursache;
       if(weg.sqrMagnitude<.0004f)weg=t.heim-t.ort;
       if(weg.sqrMagnitude<.0004f)weg=Dir(t.winkel);
       if(Plane(t,f,weg.normalized,true)){
          Warnen(t,ursache);
          if((t.ort-f.p.ort).sqrMagnitude<18*18)Rufen(t);
       }else{
          t.flucht=.34f;t.aufmerksam=1.28f;
          t.peilung=Winkel(weg);
       }
       return;
    }
    if(t.ruhe<=0&&t.aufmerksam<=0){
       if(t.lagepruefung<=0)Lagewechsel(t,f);
       var heim=t.heim-t.ort;
       bool heimkehr=heim.sqrMagnitude>(vogel?4.7f:3.2f);
       // Nach Flucht oder Ausweichen zu dicht am Nachbarn: erst wieder Abstand nehmen.
       if(!heimkehr&&ZuNah(t,out var weg)){
          if(!Plane(t,f,weg,false))t.ruhe=t.Bereich(2.5f,6.8f);
          return;
       }
       // Wer schläft, rastet oder trinkt, bleibt an seinem Platz.
       if(!heimkehr&&t.lage!=0){t.ruhe=t.Bereich(6,16);return;}
       // Bei einer besetzten Futterstelle warten, bis der Auslöser fort ist.
       float ferne=(scheu+1.23f)*(1-.5f*t.zutrauen);
       if(heimkehr&&(f.p.ort-t.heim).sqrMagnitude<ferne*ferne){
          t.ruhe=t.Bereich(1.8f,3.8f);return;
       }
       var richtung=heimkehr?heim.normalized:Dir(t.winkel+t.Bereich(-1.7f,1.7f));
       if(!Plane(t,f,richtung,false))t.ruhe=t.Bereich(2.5f,6.8f);
    }
 }
 // Nachbarn in Hörweite werden wachsam und prüfen mit Abstandsverzögerung neu.
 // Wer schon flieht oder fliegt, bleibt unberührt; flucht verhindert Flackern.
 void Warnen(TalfaunaTier t,Vector2 ursache){
    foreach(var a in tiere){
       if(a==t||a.art==2||a.unterwegs||a.flucht>0)continue;
       float d=(a.ort-t.ort).magnitude;
       if(d>7.5f)continue;
       a.gewarnt=2.2f;a.gefahr=ursache;
       a.aufmerksam=Max(a.aufmerksam,.9f);
       a.probe=Min(a.probe,.12f+.05f*d);
    }
 }
 void Ruhe(TalfaunaTier t,float dt,float d2){
    bool vogel=t.art==0;
    t.naechster-=dt;
    if(t.naechster<=0){
       bool schaut=t.aufmerksam>0;
       if(!schaut&&t.lage>=2){
          t.seite=t.Bereich(-.3f,.3f);
       }else if(!schaut){
          t.seite=t.Bereich(-1,1);
          if(t.Los()<(vogel?.68f:.61f))t.picke=vogel?.377f:t.Bereich(1.04f,1.93f);
          else if(vogel&&d2<16*16&&t.Los()<.264f)Rufen(t);
       }
       t.naechster=schaut?.17f:t.Bereich(vogel?.58f:1.75f,vogel?2.51f:4.26f);
    }
    t.picke=Max(0,t.picke-dt);
    float ziel=vogel?S(.377f,.182f,t.picke)*S(0,.149f,t.picke):S(0,.341f,t.picke);
    if(t.aufmerksam>0||t.ruf>0)ziel=0;
    t.folgend=Lerp(t.folgend,ziel,1-Exp(-dt*(vogel?34:8.8f)));
    t.blick=Lerp(t.blick,t.seite,1-Exp(-dt*(vogel?19.81f:7.13f)));
    t.winkel+=Clamp(Differenz(t.winkel,t.peilung),-dt*4,dt*4);
    t.heben=Lerp(t.heben,t.aufmerksam>0?1:0,1-Exp(-dt*9.3f));
    t.ausbreiten=Max(0,t.ausbreiten-dt*4.46f);
    t.aufsetzen=Max(0,t.aufsetzen-dt);
 }
 float Hoehe(Vector2 punkt,float u,float meter){
    float h=Clamp(.41f+.227f*meter,.46f,2.38f);
    // Die Zierschnur zwischen den Torpfosten hängt über der Mitte der Durchfahrt.
    float bogen=S(4.52f,1.47f,Abs(punkt.x))*S(5.43f,2.52f,Abs(punkt.y-48.14f));
    h=Lerp(h,Min(h,1.13f),bogen);
    return h*Sin(PI*u);
 }
 bool Flugbahn(TalfaunaTier t,Vector2 ziel,float meter){
    if(sperre==null)return true;
    Vector2 entlang=(ziel-t.ort)/meter;
    var quer=new Vector3(entlang.y,0,entlang.x)*(.496f*t.mass);
    var a=g.Szene(t.ort,.273f*t.mass);
    int n=Max(4,CeilToInt(meter/.73f));
    for(int j=1;j<=n;j++){
       float u=j/(float)n;
       var q=Vector2.Lerp(t.ort,ziel,u);
       var b=g.Szene(q,.273f*t.mass+Hoehe(q,u,meter));
       if(sperre(a,b,.203f)||sperre(a+quer,b+quer,.216f)||sperre(a-quer,b-quer,.216f))return false;
       a=b;
    }
    return true;
 }
 // Steht ein ruhendes Tier innerhalb der Platzradien? weg zeigt vom nächsten fort.
 bool ZuNah(TalfaunaTier t,out Vector2 weg){
    float rest=0;weg=Vector2.zero;
    foreach(var a in tiere){
       if(a==t||a.art==2||a.unterwegs)continue;
       var d=t.ort-a.ort;
       float l=d.magnitude-PlatzRadius(t.art)-PlatzRadius(a.art);
       if(l<rest-.01f){rest=l;weg=d.sqrMagnitude>.0001f?d.normalized:Dir(t.winkel);}
    }
    return rest<0;
 }
 // Laufweg am Boden: nicht durch den Körper eines Nachbarn, weder an seinem Ort noch an seinem Landeplatz.
 // Wer schon näher steht, darf sich entfernen.
 bool WegFrei(TalfaunaTier t,Vector2 ziel){
    var s=ziel-t.ort;float q=Max(.0001f,s.sqrMagnitude);
    bool Frei(Vector2 p,float d){
       float jetzt=(p-t.ort).sqrMagnitude;
       float nah=(t.ort+s*Clamp01(Vector2.Dot(p-t.ort,s)/q)-p).sqrMagnitude;
       return nah>=Min(d*d,jetzt-.0001f);
    }
    foreach(var a in tiere){
       if(a==t||a.art==2)continue;
       float d=Koerper(t)+Koerper(a)+.06f;
       if(!Frei(a.ziel,d)||!(a.unterwegs&&a.fliegt)&&!Frei(a.ort,d))return false;
    }
    return true;
 }
 // Der Landeplatz hält die Platzradien ein. Nur auf der Flucht genügt notfalls der kleinere Abstand ohne Berührung.
 bool Plane(TalfaunaTier t,Fahrt f,Vector2 richtung,bool flucht){
    bool vogel=t.art==0;
    bool zurueck=!flucht&&(t.heim-t.ort).sqrMagnitude>3.2f;
    float start=Winkel(richtung),frei=vogel?.855f*t.mass:.549f*t.mass;
    float laenge=flucht?t.Bereich(vogel?7.03f:4.5f,vogel?10.86f:7.03f):
        zurueck?Min(10.2f,(t.heim-t.ort).magnitude):t.Bereich(.51f,vogel?1.13f:1.64f);
    float rechts=t.Los()<.5f?-1:1;
    float versatz=zurueck?0:t.Bereich(-.14f,.14f);
    for(int eng=0;eng<(flucht?2:1);eng++)for(int j=0;j<(flucht?26:14);j++){
       int i=j%9;
       float winkel=start+versatz+rechts*((i+1)/2)*(i%2==0?-.44f:.44f);
       float distanz=laenge*(j<9?1:j<18?.572f:.29f);
       Vector2 ziel=t.ort+Dir(winkel)*distanz;
       if(!g.Frei(ziel,frei,f.Offen)||!g.Direkt(t.ort,ziel,frei,f.Offen))continue;
       // Die Standfläche braucht auch quer zur Bewegungsrichtung Halt.
       if(!Tragbar(ziel)||!vogel&&!Sprungbahn(t,ziel,distanz))continue;
       if(!flucht&&(ziel-t.heim).sqrMagnitude>(t.ort-t.heim).sqrMagnitude+4.14f)continue;
       if((ziel-f.p.ort).sqrMagnitude<(vogel?4.94f:13.21f))continue;
       if(karrenFaehrt&&!KarrenBahnFrei(ziel))continue;
       bool belegt=false;
       foreach(var a in tiere){
          if(t==a||a.art==2)continue;
          float d=eng==1?(vogel&&a.art==0?1.263f:.916f):PlatzRadius(t.art)+PlatzRadius(a.art);
          float neu=(a.ziel-ziel).magnitude;
          // Aus einer engen Lage heraus zählt jeder Schritt, der den Abstand vergrößert.
          if(neu<d&&neu<(a.ziel-t.ort).magnitude+.2f){belegt=true;break;}
       }
       if(belegt||!(vogel&&distanz>1.44f)&&!WegFrei(t,ziel))continue;
       foreach(var m in f.k.gegner)if(m.hp>0){
          float r=m.r+(vogel?2.13f:3.04f);
          if((m.ort-ziel).sqrMagnitude<r*r){belegt=true;break;}
       }
       if(belegt)continue;
       if(vogel&&distanz>1.44f&&(!Abstand(t,ziel,distanz,j<9?1.29f:.959f)||!Flugbahn(t,ziel,distanz)))continue;
       t.start=t.ort;t.ziel=ziel;t.weg=ziel-t.ort;t.strecke=distanz;
       t.peilung=winkel;t.davor=t.winkel;t.flucht=0;t.fliegt=vogel&&distanz>1.44f;
       t.spruenge=Max(1,RoundToInt(distanz/(flucht?1.27f:.663f)));
       t.dauer=t.fliegt?Clamp(distanz/5.68f,1.02f,2.26f):t.spruenge*(flucht?.319f:vogel?.347f:.464f);
       t.unterwegs=true;t.flieht=flucht;t.planzeit=0;t.alter=0;
       t.aufmerksam=0;t.picke=0;t.aufsetzen=0;
       return true;
    }
    return false;
 }
 bool Sprungbahn(TalfaunaTier t,Vector2 ziel,float meter){
    int n=Max(1,CeilToInt(meter/.58f));
    var a=g.Szene(t.ort,.25f);
    for(int i=1;i<=n;i++){
       var p=Vector2.Lerp(t.ort,ziel,i/(float)n);
       if(!Tragbar(p))return false;
       var b=g.Szene(p,.25f);
       if(sperre!=null&&sperre(a,b,.188f))return false;
       a=b;
    }
    return true;
 }
 bool Abstand(TalfaunaTier t,Vector2 ziel,float meter,float grenze){
    // Bei zeitversetztem Abflug die schon reservierte Bahn des Nachbarn
    // nur dann aussparen, wenn die Vögel auch zeitgleich dort wären.
    float dauer=Clamp(meter/5.68f,1.02f,2.26f);
    Vector3 Punkt(Vector2 start,Vector2 ende,float u,float laenge){
       float weg=u-.51f*Sin(2*PI*u)/(2*PI);
       var p=Vector2.Lerp(start,ende,weg);
       return g.Szene(p,Hoehe(p,weg,laenge));
    }
    foreach(var a in tiere){
       if(a==t||a.art!=0||!a.fliegt||!a.unterwegs||(a.ort-t.ort).sqrMagnitude>15*15)continue;
       for(int j=0;j<=10;j++){
          float u=j*.1f,v=Clamp01((a.planzeit+dauer*u)/a.dauer);
          var d=Punkt(t.ort,ziel,u,meter)-Punkt(a.start,a.ziel,v,a.strecke);
          if(d.sqrMagnitude<grenze*grenze)return false;
       }
    }
    return true;
 }
 bool Tragbar(Vector2 p,float grenze=.174f){
    float x=g.Hoehe(p+Vector2.right*.22f)-g.Hoehe(p-Vector2.right*.22f);
    float y=g.Hoehe(p+Vector2.up*.22f)-g.Hoehe(p-Vector2.up*.22f);
    return x*x+y*y<grenze*grenze;
 }

 void Reise(Fahrt f,TalfaunaTier t,float dt){
    t.planzeit+=dt;
    float vorlauf=t.fliegt?.16f:t.flieht?.087f:.189f;
    float u=Clamp01((t.planzeit-vorlauf)/t.dauer);
    t.winkel=t.davor+Differenz(t.davor,t.peilung)*S(0,vorlauf+.071f,t.planzeit);
    t.folgend=Lerp(t.folgend,0,1-Exp(-dt*28));t.heben=Lerp(t.heben,0,1-Exp(-dt*17));
    t.blick=Lerp(t.blick,0,1-Exp(-dt*16));
    t.knick=S(0,vorlauf,t.planzeit)*S(.139f,0,u);
    if(t.fliegt){
       float weg=u-.51f*Sin(2*PI*u)/(2*PI);
       t.ort=Vector2.Lerp(t.start,t.ziel,weg);
       t.hoch=Hoehe(t.ort,weg,t.strecke);
       t.ausbreiten=S(.036f,.23f,t.planzeit)*S(1.09f,.89f,u);
       t.gleiten=S(.256f,.466f,u)*S(.847f,.666f,u);
       t.fluegel+=(1-t.gleiten*.87f)*dt*2*PI*(3.74f+.54f*(1-u));
       t.flattern=Sin(t.fluegel);
       t.schritt=u;
    }else{
       var vor=t.ort;
       float phase=u*t.spruenge;
       int schritt=Min(t.spruenge-1,(int)phase);
       float a=t.schritt=phase-schritt;
       float sprung=Clamp01((a-.097f)/.812f);
       float weg=(schritt+sprung)/t.spruenge;
       t.ort=Vector2.Lerp(t.start,t.ziel,weg);
       t.hoch=4*sprung*(1-sprung)*(t.art==0?.096f:t.flieht?.209f:.145f)*t.mass;
       if(t.art==0)t.ausbreiten=.294f*Sin(PI*sprung);
       if(t.art==1&&f.PlatzVorFuss(vor,t.ort,.20f*t.mass,.41f*t.mass,Dir(t.winkel),.10f*t.mass,t.hoch)){
          // Nur den laufenden Sprung am letzten freien Punkt ausführen. Die Landung
          // behält ihre Phase, danach entscheidet wieder die normale Fluchtplanung.
          t.start=t.ort=t.ziel=vor;t.weg=Vector2.zero;t.strecke=0;
          t.planzeit=vorlauf+t.dauer*((t.spruenge-1+a)/t.spruenge);
       }
    }
    if(u<1)return;
    t.ort=t.ziel;t.winkel=t.peilung;
    t.unterwegs=false;t.flucht=.21f;t.aufsetzen=t.fliegt?.194f:.138f;
    t.hoch=t.knick=t.gleiten=t.schritt=t.flattern=0;t.alter=0;
    t.aufmerksam=t.flieht?1.18f:.52f;t.probe=.051f;
    t.ruhe=t.flieht?t.Bereich(6.41f,12.76f):t.Bereich(5.53f,23.71f);
    t.naechster=t.aufmerksam+.063f;t.seite=t.Bereich(-.82f,.82f);
    if(ZuNah(t,out _))t.ruhe=Min(t.ruhe,2);
 }
 void Falter(TalfaunaTier t,Fahrt f,float dt){
    var d=t.heim-f.p.ort;
    float entfernt=d.sqrMagnitude;
    foreach(var m in f.k.gegner)if(m.hp>0){
       var delta=t.heim-m.ort;
       float abstand=delta.sqrMagnitude;
       if(abstand<entfernt&&abstand<12){d=delta;entfernt=abstand;}
    }
    var bluete=f.Biotop.Ort(t.heim);
    float akt=FalterAktiv()*Lerp(.36f,1f,Clamp01(.72f*bluete.Bluete+.38f*bluete.Licht-.35f*bluete.Tritt));
    // Bei Regen, Kälte und Wind sitzen Falter ruhig am Platz: kleinerer Flugkreis.
    float ruhig=ungunst[2];
    float nah=S(2.82f,.47f,d.magnitude);
    t.heben=Lerp(t.heben,nah,1-Exp(-dt*4.11f));
    float a=t.zeit*(.942f+.183f*t.ton);
    Vector2 kreis=new Vector2(.521f*Cos(a)+.11f*Sin(4.01f*a),.412f*Sin(1.312f*a));
    var ziel=t.heim+kreis*(1-.46f*t.heben)*Lerp(1,.4f,ruhig)+d.normalized*(.551f*t.heben);
    var weg=ziel-t.ort;
    t.winkel+=Clamp(Differenz(t.winkel,Winkel(weg)),-dt*5.42f,dt*5.42f);
    t.ort+=weg*(1-Exp(-dt*3.47f));
    // Tagsüber sitzen Falter tief im Gras, in der Dämmerung steigen sie auf.
    t.hoch=Lerp(t.hoch,(.52f+.174f*Sin(1.781f*a)+.074f*Sin(a*5.36f))*Lerp(.3f,1,akt)+.649f*t.heben,
                1-Exp(-dt*6.37f));
    t.fluegel+=dt*(26.17f+8.78f*t.heben+7.13f*Cos(3.2f*a))*Lerp(.35f,1,akt);
    if(t.fluegel>2*PI)t.fluegel-=2*PI;
    t.flattern=Sin(t.fluegel);
 }
}
}

