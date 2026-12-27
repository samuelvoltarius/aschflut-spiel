using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Standortwahl der Talfauna (Kolkrabe, Feldhase, Hochlandfalter): Tageszeit, Deckung,
// Nähe von Wasser und Wetter bestimmen, welche Stelle rund um den vertrauten Futterplatz
// als Ziel dient. Es ändert sich nur t.heim (Ziel), nie t.ort: Die Tiere gehen den Weg
// über die vorhandene Heim-Logik, mit Kollision, Flucht und Pausen unverändert.
// Wetteranschluss: TalfaunaTal.SetzeWetter(regen,wind,temperatur,sonne) mit den
// Werten der Spielwelt (Schauer.draussen); ohne Aufruf gilt neutrales Wetter.
sealed partial class TalfaunaTal {
 const float StandortRadius=9f;
 const float DeckRadius=7f;
 const float NaheSperre=14f;
 const int StandortBudget=2;
 float wetterRegen,wetterWind=1f,wetterTemp=12f,wetterSonne;
 float glattRegen,glattWind=1f,glattTemp=12f;
 readonly float[] ungunst=new float[3];
 readonly Vector2[] kand=new Vector2[40];
 readonly float[] wert=new float[40];
 int bewertet;
 // Öffentlicher Anschlussweg: einmal je Bild oder bei Wetterwechsel aufrufen (billig).
 public void SetzeWetter(float regen,float wind,float temperatur,float sonne){
    wetterRegen=Clamp01(regen);wetterWind=Max(0,wind);wetterTemp=temperatur;wetterSonne=Clamp01(sonne);
    // Erster Wert nach Erzeugen oder Laden: Glättung startet am echten Wetter, nicht am neutralen.
    // Sonst fiele jede Wetterstufe nach dem Laden auf 0 zurück und stiege wieder an.
    if(!wetterBekannt){wetterBekannt=true;glattRegen=wetterRegen;glattWind=wetterWind;glattTemp=wetterTemp;}
 }
 bool wetterBekannt;
 // Niederschlag der nächsten rund 45 s (0..1). Tiere spüren ihn voraus: Hasen suchen Deckung, Falter
 // setzen sich, bevor der erste Tropfen fällt.
 public float Vorzeichen;
 // Für Tests: Wettermaß je Art (0 Kolkrabe, 1 Feldhase, 2 Falter), 0 günstig bis 1 ungünstig.
 public float WetterUngunst(int art)=>ungunst[Clamp(art,0,2)];
 // Für Tests: Anzahl Tiere einer Art, deren Ziel mehr als d Meter vom Futterplatz abweicht.
 public int StandortAbweichend(int art,float d){
    int n=0;
    foreach(var t in tiere)if(t.art==art&&t.hatPlatz&&(t.heim-t.futter).sqrMagnitude>d*d)n++;
    return n;
 }
 // Nachlauf von rund 20 s, damit Böen und Schauer keine Standortwechsel auslösen.
 void WetterGlaetten(float dt){
    float k=1-Exp(-dt/20f);
    glattRegen+=(Max(wetterRegen,.8f*Clamp01(Vorzeichen))-glattRegen)*k;
    glattWind+=(wetterWind-glattWind)*k;
    glattTemp+=(wetterTemp-glattTemp)*k;
    float kalt=Clamp01((6f-glattTemp)/10f);
    // Rabe: wetterfest. Hase: nasse Sasse meiden. Falter: Regen, Wind und Kälte dämpfen stark.
    ungunst[0]=Clamp01(.45f*glattRegen+.12f*Max(0,glattWind-2.5f));
    ungunst[1]=Clamp01(.9f*glattRegen+.15f*Max(0,glattWind-2f)+.3f*kalt);
    ungunst[2]=Clamp01(glattRegen+.25f*Max(0,glattWind-1.5f)+.8f*kalt);
 }
 // 0 Dämmerung, 1 Tag, 2 Nacht; dieselbe Streuung je Tier wie in Wunschlage.
 public static int Zeitstufe(float phase,float ton){
    float p=phase+(ton-.5f)*.06f;
    p-=Floor(p);
    if(p>.64f||p<.02f)return 2;
    return p<.14f||p>.5f?0:1;
 }
 // Eine Stufe je Aufruf, mit Hysterese: kein Flackern an der Schwelle.
 static int Stufe(int alt,float u){
    if(alt<2&&u>(alt==0?.3f:.65f))return alt+1;
    if(alt>0&&u<(alt==2?.55f:.22f))return alt-1;
    return alt;
 }
 float Deckung(Vector2 p){
    if(g.obstacles==null)return 0;
    float s=0;
    foreach(var o in g.obstacles){
       float x=p.x-o.x;
       if(Abs(x)>DeckRadius+o.r)continue;
       float y=p.y-o.z;
       float d=Sqrt(x*x+y*y)-o.r;
       if(d<DeckRadius)s+=(1-Max(0,d)/DeckRadius)*Min(o.r,1.5f);
    }
    return Clamp01(s/2.5f);
 }
 bool Brauchbar(TalfaunaTier t,Fahrt f,Vector2 p,float r,float pegel,int bezirk){
    if((p-f.p.ort).sqrMagnitude<8*8||NahLager(p,LagerRadius,f))return false;
    // Nie im oder am Wasser: trockener Boden deutlich über dem aktuellen Pegel.
    if(g.Hoehe(p)<pegel+(t.art==1?.9f:.6f))return false;
    if(!g.Frei(p,r,true)||!Tragbar(p)||g.Tor(p,3f))return false;
    foreach(var w in g.roads)if(w.Breite(p)>-2.5f)return false;
    if(g.spawn!=null)foreach(var s in g.spawn)if((p-s.P).sqrMagnitude<3*3)return false;
    return g.Bezirk(p)==bezirk&&g.Direkt(t.futter,p,r,true);
 }
 // Höher ist besser. Rabe: offenes Gelände und Ufer (Aas, Eier), im Unwetter Windschatten.
 // Hase: trockene, übersichtliche Sasse mit Deckung in der Nähe, in der Dämmerung offene Äsung.
 float Bewerte(Fahrt f,TalfaunaTier t,Vector2 p,int zeit,int wetter,float pegel){
    var ort=f.Biotop.Ort(p);
    // Bei Tagesaktivität hat der Futter- und Deckungswert Vorrang. Frische
    // Störungen meiden beide Arten. Art 0 = Kolkrabe, 1 = Feldhase.
    float wertOrt=t.art==0?.48f*ort.Insekten+.41f*ort.Beere+.16f*ort.Totholz:
                         .81f*ort.Kraut+.24f*ort.Deckung-.36f*ort.Feuchte;
    wertOrt-=.91f*ort.Tritt;
    float deck=Deckung(p);
    float d=(p-t.futter).magnitude/StandortRadius;
    float ufer=t.hatWasser?1-Clamp01((p-t.wasser).magnitude/18f):0;
    float trocken=Clamp01((g.Hoehe(p)-pegel-.6f)/1.5f);
    if(t.art==0){
       float w=zeit==2?deck-d:.8f*(1-deck)+.6f*ufer-d;
       return wertOrt+w+wetter*.7f*deck;
    }
    float sasse=Max(0,1-Abs(deck-.45f)*2);
    float h=zeit==1?.9f*sasse-d:zeit==0?.6f*(1-deck)+.3f*sasse-.6f*d:.5f*(1-deck)-.8f*d;
    return wertOrt+h+.6f*trocken*(1+wetter)+wetter*.6f*deck;
 }
 // Liefert das Ziel für die Futterlage. Cache je (Zeitstufe, Wetterstufe): gleiche Lage,
 // gleicher Platz. Nahe an der Heldin und bei ausgeschöpftem Budget bleibt das alte Ziel.
 Vector2 Standort(TalfaunaTier t,Fahrt f,Vector2 basis){
    if(t.art==2)return basis;
    if(NahLager(t.futter,LagerRadius,f))return EigenerPlatz(t,basis);
    Vector2 alt=t.hatPlatz?t.platz:basis;
    int wetter=Stufe(t.wetterstufe,ungunst[t.art]);
    int zeit=Zeitstufe(tag,t.ton);
    int key=zeit*3+wetter;
    // Neu gewählt wird auch, wenn ein anderes Tier denselben Platz beansprucht (z. B. aus einem älteren Spielstand).
    if(t.hatPlatz&&key==t.standortKey&&!PlatzBelegt(t,alt,true))return alt;
    if((t.ort-f.p.ort).sqrMagnitude<NaheSperre*NaheSperre||bewertet>=StandortBudget){
       t.lagepruefung=t.Bereich(.3f,.8f);
       return alt;
    }
    bewertet++;
    t.wetterstufe=wetter;t.standortKey=key;
    t.platz=Waehle(t,f,zeit,wetter);t.hatPlatz=true;
    return t.platz;
 }
 // Tränke und Schlafplatz sind je ein Platz mit Körperabstand (Summe der Platzradien).
 // Belegt ist er durch Ziel oder Standort eines anderen Tieres, über Artgrenzen hinweg.
 static float PlatzRadius(int art)=>art==0?.918f:art==1?.525f:1.04f;
 // nurZiel: vorbeilaufende Tiere zählen nicht, nur beanspruchte Plätze.
 bool PlatzBelegt(TalfaunaTier t,Vector2 p,bool nurZiel=false){
    foreach(var a in tiere){
       if(a==t||a.art==2)continue;
       float d=PlatzRadius(t.art)+PlatzRadius(a.art);
       if((a.heim-p).sqrMagnitude<d*d||!nurZiel&&(a.ort-p).sqrMagnitude<d*d)return true;
    }
    return false;
 }
 // Größte waagrechte Reichweite des stehenden Körpers mit Schwanz und Schnabel, an den Netzen gemessen.
 // Der Platzradius ist größer: Er hält Raum zum Auffliegen und Drehen frei.
 static float Koerper(TalfaunaTier t)=>.32f*t.mass;
 // Freier Platz mit vollem Abstand möglichst nahe am Futterplatz. Hängt nur vom Gelände und den Zielen der
 // anderen Tiere ab, nie von Heldin, Uhr oder Zufall. Straßen, Tore und Lager nicht näher als der Futterplatz selbst.
 bool Freiplatz(TalfaunaTier t,out Vector2 ziel){
    float r=PlatzRadius(t.art),lager=Min(LagerKern*LagerKern,(t.futter-g.altar.P).sqrMagnitude);
    int bezirk=g.Bezirk(t.futter);
    bool Gut(Vector2 p){
       if(PlatzBelegt(t,p,true)||!g.Frei(p,r,true)||!Tragbar(p)||g.Bezirk(p)!=bezirk||(p-g.altar.P).sqrMagnitude<lager)return false;
       if(g.Tor(p,3f)&&!g.Tor(t.futter,3f))return false;
       foreach(var w in g.roads)if(w.Breite(p)>Max(-2.5f,w.Breite(t.futter)))return false;
       return g.Direkt(t.futter,p,Koerper(t),true);
    }
    for(int ring=1;ring<=14;ring++)for(int i=0;i<16;i++){
       ziel=t.futter+Dir(i*.3927f+ring*.2f)*(ring*.3f);
       if(Gut(ziel))return true;
    }
    ziel=t.futter;
    return false;
 }
 // Der Platz selbst, solange ihn kein anderes Tier beansprucht, sonst der eigene Platz daneben.
 Vector2 EigenerPlatz(TalfaunaTier t,Vector2 platz)=>
    !PlatzBelegt(t,platz,true)?platz:t.hatPlatz&&!PlatzBelegt(t,t.platz,true)?t.platz:Freiplatz(t,out var daneben)?daneben:platz;
 // Einige vertraute Futterplätze liegen enger beieinander als zwei Platzradien. Der Futterplatz bleibt, weil an ihm
 // Kennung und Spielstand hängen. Das spätere Tier bekommt daneben einen eigenen Platz mit vollem Abstand.
 void Entzerren(){
    for(int i=1;i<tiere.Count;i++){
       var t=tiere[i];
       if(t.art==2)continue;
       bool eng=false;
       for(int j=0;j<i&&!eng;j++){
          var a=tiere[j];
          if(a.art==2)continue;
          float d=PlatzRadius(t.art)+PlatzRadius(a.art);
          eng=(a.heim-t.heim).sqrMagnitude<d*d;
       }
       if(!eng||!Freiplatz(t,out var ziel))continue;
       t.ort=t.start=t.ziel=t.heim=t.platz=ziel;t.hatPlatz=true;
    }
 }
 // Für Tests: kleinster Abstand minus Radiensumme zwischen reservierten Tränken und Schlafplätzen (negativ = Überlappung).
 public float PlatzUeberlappung(){
    float m=1e9f;
    for(int i=0;i<tiere.Count;i++){
       var a=tiere[i];
       if(a.art==2||a.lage==0||a.lage>3)continue;
       for(int j=i+1;j<tiere.Count;j++){
          var b=tiere[j];
          if(b.art==2||b.lage==0||b.lage>3)continue;
          m=Min(m,(a.heim-b.heim).magnitude-PlatzRadius(a.art)-PlatzRadius(b.art));
       }
    }
    return m;
 }
 // Gibt platz zurück, wenn er frei ist. Sonst bleibt ein schon gewählter Ausweichplatz, sonst der
 // nächste freie Ring um den Platz: Wasser trocken am Ufer, Schlaf und Rast mit Deckung. Ohne Zufall.
 bool Ausweichplatz(TalfaunaTier t,Fahrt f,Vector2 platz,int lage,int lageAlt,out Vector2 ziel){
    ziel=platz;
    if(!PlatzBelegt(t,platz))return true;
    float r=PlatzRadius(t.art),pegel=Gebiet.Pegel(f.k.zeit),deck=Deckung(platz);
    int bezirk=g.Bezirk(t.futter);
    bool Geeignet(Vector2 p){
       if((p-f.p.ort).sqrMagnitude<4*4||NahLager(p,LagerRadius*.6f,f))return false;
       if(!g.Frei(p,r,true)||!Tragbar(p)||g.Tor(p,3f)||g.Bezirk(p)!=bezirk)return false;
       foreach(var w in g.roads)if(w.Breite(p)>-2.5f)return false;
       if(lage==1){float h=g.Hoehe(p);if(h<pegel+.05f||h>pegel+.9f)return false;}
       else if(Deckung(p)<Min(.25f,deck*.5f))return false;
       return !PlatzBelegt(t,p)&&g.Direkt(platz,p,r,true);
    }
    // Hysterese: ein tragfähiger Ausweichplatz wird nicht ohne Not gewechselt.
    if(lageAlt==lage&&(t.heim-platz).sqrMagnitude<64&&Geeignet(t.heim)){ziel=t.heim;return true;}
    float start=Winkel(platz-t.futter);
    for(int ring=1;ring<=4;ring++)for(int i=0;i<12;i++){
       var p=platz+Dir(start+i*.5236f)*(ring*(2*r+.3f));
       if(Geeignet(p)){ziel=p;return true;}
    }
    return false;
 }
 Vector2 Waehle(TalfaunaTier t,Fahrt f,int zeit,int wetter){
    float pegel=Gebiet.Pegel(f.k.zeit);
    float r=t.art==0?.93f:.611f;
    int bezirk=g.Bezirk(t.futter);
    int n=0;
    // Der vertraute Platz ist immer Kandidat, mit kleinem Trägheitsbonus (Rückkehr).
    kand[n]=t.futter;wert[n++]=Bewerte(f,t,t.futter,zeit,wetter,pegel)+.15f;
    for(int ring=1;ring<=3;ring++)for(int i=0;i<12;i++){
       var p=t.futter+Dir(i*.5236f+t.ton*6f+ring*.4f)*(ring*StandortRadius/3f);
       if(!Brauchbar(t,f,p,r,pegel,bezirk))continue;
       kand[n]=p;wert[n++]=Bewerte(f,t,p,zeit,wetter,pegel);
    }
    for(int versuch=0;versuch<8;versuch++){
       int b=0;
       for(int i=1;i<n;i++)if(wert[i]>wert[b])b=i;
       if(!PlatzBelegt(t,kand[b],b==0))return kand[b];
       wert[b]=-1e9f;
    }
    return Freiplatz(t,out var frei)?frei:t.futter;
 }
}
}
