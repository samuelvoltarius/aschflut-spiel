using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Tagesleben der Talfauna: Futter, Wasser, Schlaf und Rast je Art, dazu
// Wegtiere entlang der Reise. Alles läuft über die vorhandene Heim-Logik
// (t.heim ist der aktuelle Platz, t.futter der vertraute Futterplatz).
sealed partial class TalfaunaTal {
 public const float TagLaenge=300f;
 public const int MaxTiere=150;
 const float LagerRadius=22f;
 const float LagerKern=12.5f;
 float tag;
 // Phase 0 Morgengrauen, .55 Abend, .65 Nacht; der Start liegt am Vormittag. Die Ränder wandern mit der
 // Jahreszeit, damit Tiere der sichtbaren Dämmerung folgen.
 public static float Tagphase(Fahrt f){
    return Weltzeit.Lichtphase(f.k.zeit);
 }
 public float Tag=>tag;
 public bool Nacht=>tag>.65f;
 float FalterAktiv()=>Max(S(.5f,.6f,tag)*S(1.02f,.95f,tag),S(.12f,.0f,tag))*(1-.85f*ungunst[2]);
 // Gewünschte Lage je Art und Tageszeit; jedes Tier hat eine kleine eigene Verschiebung.
 public static int Wunschlage(int art,float phase,float ton){
    float p=phase+(ton-.5f)*.06f;
    p-=Floor(p);
    if(art==0){
       if(p>.64f||p<.02f)return 2;
       if(p<.1f||p>.5f&&p<.58f)return 1;
       return 0;
    }
    if(art==1){
       if(p<.1f)return 1;
       if(p<.3f)return 0;
       if(p<.48f)return 3;
       if(p<.58f)return 1;
       if(p<.84f)return 0;
       return 3;
    }
    return 0;
 }
 bool NahLager(Vector2 p,float r,Fahrt f){
    if((p-g.altar.P).sqrMagnitude<r*r)return true;
    if(g.shrines!=null)foreach(var s in g.shrines)if((p-s.P).sqrMagnitude<(r*.3f)*(r*.3f))return true;
    return false;
 }
 // Zusätzliche Vögel und Hasen auf halbem Weg zwischen den Zonen, nie am Lager.
 void Wegtiere(){
    if(g.zones.Length<Gebietswechsel.ZonenNeu||g.altar==null)return;
    int extra=0;
    for(int z=0;z+1<g.zones.Length&&tiere.Count<MaxTiere&&extra<40;z++){
       var a=g.zones[z].P;var b=g.zones[z+1].P;
       if((a-b).sqrMagnitude>90*90)continue;
       for(int art=0;art<2;art++){
          var ort=Vector2.Lerp(a,b,.4f+.2f*art)+Dir(z*2.1f+art*1.3f)*(3+art*2);
          if(NahLager(ort,LagerRadius,null))continue;
          int vor=tiere.Count;
          Setze(art,ort.x,ort.y,z*.9f+art,art==0?1f:.97f+.03f*(z%3));
          if(tiere.Count==vor)continue;
          var t=tiere[vor];
          if(NahLager(t.heim,LagerRadius,null)){tiere.RemoveAt(vor);continue;}
          extra++;
       }
    }
 }
 const int MaxLagervoegel=3;
 // Zwei bis drei kleine Vögel am Rand des Lagers (7–11,5 m vom Altar): weit weg von
 // Heldin, Schreinen, Startpunkten, Toren und Wegen, damit nichts im Weg steht.
 void Lagervoegel(Fahrt f){
    if(g.altar==null||g.zones.Length<Gebietswechsel.ZonenNeu)return;
    int gesetzt=0;
    var gewaehlt=new Vector2[MaxLagervoegel];
    for(int runde=0;runde<MaxLagervoegel&&gesetzt<MaxLagervoegel;runde++){
       float beste=-1;Vector2 bestOrt=Vector2.zero;
       for(int r=0;r<5;r++)for(int i=0;i<16;i++){
          var p=g.altar.P+Dir(i*.3927f+r*.61f)*(7f+r*1.125f);
          if(!g.Frei(p,.93f,true)||!Tragbar(p)||g.Tor(p,3f))continue;
          bool schlecht=false;
          foreach(var w in g.roads)if(w.Breite(p)>-2.5f){schlecht=true;break;}
          if(schlecht)continue;
          // Unabhängig vom Eintrittspunkt: sonst änderten sich Kennung und Listenplatz je nach Beitritt.
          float d=1e9f;
          if(g.shrines!=null)foreach(var s in g.shrines)d=Min(d,(p-s.P).magnitude+1.5f);
          if(g.spawn!=null)foreach(var s in g.spawn)d=Min(d,(p-s.P).magnitude);
          for(int k=0;k<gesetzt;k++)d=Min(d,(p-gewaehlt[k]).magnitude*1.5f);
          if(d>=6&&d>beste){beste=d;bestOrt=p;}
       }
       if(beste<0)break;
       int vor=tiere.Count;
       Setze(0,bestOrt.x,bestOrt.y,runde*2.1f,.97f+.05f*runde,true);
       if(tiere.Count==vor){gewaehlt[gesetzt]=bestOrt;continue;}
       var ort=tiere[vor].ort;
       if((ort-g.altar.P).sqrMagnitude>12.5f*12.5f){tiere.RemoveAt(vor);gewaehlt[gesetzt]=bestOrt;continue;}
       gewaehlt[gesetzt++]=ort;
    }
 }
 // Wird aus dem ruhigen Zweig aufgerufen; ändert nur das Ziel, keine Position.
 void Lagewechsel(TalfaunaTier t,Fahrt f){
    t.lagepruefung=t.Bereich(2.5f,6);
    if(t.art==2)return;
    int soll=Wunschlage(t.art,tag,t.ton);
    if(!t.gesucht){t.gesucht=true;Suche(t,f);}
    if(soll==1&&!t.hatWasser)soll=0;
    if((soll==2||soll==3)&&!t.hatSchutz)soll=t.art==0?2:0;
    int lageAlt=t.lage;
    t.lage=soll;
    var ziel=soll==1?t.wasser:(soll==2||soll==3)&&t.hatSchutz?t.schutz:t.futter;
    // Ohne Unterschlupf schläft der Rabe am Futterplatz; ist der nicht tragfähig, gilt schon bei der Wahl ein tragfähiger Platz in Reichweite.
    if(t.art==0&&soll==2&&!t.hatSchutz)ziel=Tragbar(t.futter)||!Ersatzplatz(t,t.futter,.7f,out var nah)?t.futter:nah;
    // Tränke und Schlafplatz: belegt durch ein anderes Tier, dann Ausweichplatz gleicher Art, sonst zurück zum Futter.
    if(soll!=0&&ziel!=t.futter&&!Ausweichplatz(t,f,ziel,soll,lageAlt,out ziel)){
       soll=t.lage=0;ziel=t.futter;
    }
    // Schlaf am Futterplatz selbst: beansprucht ihn ein anderes Tier, daneben mit vollem Abstand. Die Lage bleibt.
    if(soll!=0&&ziel==t.futter)ziel=EigenerPlatz(t,ziel);
    // Futterlage: Standort nach Tageszeit, Deckung, Wasser und Wetter (nur das Ziel, nie die Position).
    if(soll==0)ziel=Standort(t,f,t.futter);
    t.heim=ziel;
 }
 void Suche(TalfaunaTier t,Fahrt f){
    float rt=t.art==0?.7f:.6f;
    // Ufer: trockener, tragfähiger Boden nahe der aktuellen Wasserlinie.
    float pegel=Gebiet.Pegel(f.k.zeit);
    float beste=1e9f;
    for(int r=5;r<=22;r+=3)for(int i=0;i<12;i++){
       var p=t.futter+Dir(i*.5236f+t.ton*6)*r;
       float h=g.Hoehe(p);
       if(h<pegel+.05f||h>pegel+.45f)continue;
       if(!g.Frei(p,rt,true)||!Tragbar(p)||NahLager(p,LagerRadius*.6f,f))continue;
       float d=r+Abs(h-pegel-.2f)*8;
       if(d<beste){beste=d;t.wasser=p;t.hatWasser=true;}
    }
    // Unterschlupf: Windschatten eines Hindernisses auf der Seite des Futterplatzes.
    float best=1e9f;
    if(g.obstacles==null)return;
    foreach(var o in g.obstacles){
       var m=o.P;float dd=(m-t.futter).magnitude;
       if(dd>26||dd<o.r)continue;
       var weg=(t.futter-m);
       var richt=weg.sqrMagnitude<.01f?Dir(t.winkel):weg.normalized;
       // Zwei Abstände zum Hindernis und mehr Winkel: enge Stellen (Frei/Luft) lassen oft nur einen Rand offen.
       bool gefunden=false;
       for(int abstand=0;abstand<2&&!gefunden;abstand++)for(int k=0;k<9&&!gefunden;k++){
          var p=m+Dir(Atan2(richt.x,richt.y)+(k==0?0:(k%2==0?1:-1)*((k+1)/2)*.6f))*(o.r+rt+.25f+abstand*.7f);
          // Lagervögel stehen absichtlich nahe am Altar; dort zählt nur der Schrein-Abstand.
          bool lagerRand=(t.futter-g.altar.P).sqrMagnitude<LagerKern*LagerKern;
          if(!g.Frei(p,rt,true)||!Tragbar(p))continue;
          if(!lagerRand&&NahLager(p,LagerRadius*.6f,f))continue;
          if(lagerRand&&(p-g.altar.P).sqrMagnitude>LagerKern*LagerKern)continue;
          if(dd<best){best=dd;t.schutz=p;t.hatSchutz=true;}
          gefunden=true;
       }
    }
 }
}
}
