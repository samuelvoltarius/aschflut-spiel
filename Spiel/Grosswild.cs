using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public enum Wildtat {Ruht,Zieht,Frisst,Schaut,Flieht,Droht,Greift,Koeder,Probe,Folgt}
// Ein großes Tier in der Welt: wild oder als Begleiter. Rechnet in Fahrt.Tick, also auch ungesehen.
public sealed class Grosstier {
 public Tierart art;public string kennung;public int saat;public Tierling zu;
 public Vector2 ort,heim,ziel,quelle;public float winkel,mass=1,ton=.5f,tempo,lauf,zeit;
 public Wildtat tat=Wildtat.Ruht;public float tatzeit,zutrauen,gewoehnt,pruef,stau,planAb,bedraengt;
 // Weiche Haltungen 0..1 für das Bild.
 public float liegen,fressen,heben,drohen,hinken;public bool blickWeg;
 // Kampf des Gefährten: Restzeit und Länge von Biss oder Prankenhieb und von Heulen oder Brüllen; hiebe wechselt die Pranke.
 public float bissZeit,bissDauer=1,rufZeit,rufDauer=1;public int hiebe;
 public readonly List<Vector2> route=new List<Vector2>();public Vector2 routenziel;
 public uint los;
 public int seite; // zuletzt gewählte Seite beim Ausweichen, damit das Tier nicht pendelt
 public float Los(){los=unchecked(1664525u*los+1013904223u);return (los>>8)*(1f/16777216);}
 public Tierwerte Werte=>Tierarten.Von(art);
 public static void Eigenart(int saat,out float mass,out float ton){uint z=unchecked((uint)saat*2654435761u);mass=.88f+.25f*((z>>8&0xffff)/65535f);ton=(z>>3&0x3ff)/1023f;}
}
// Wölfe, Bären und Hirsche leben abseits von Wegen, Lager und Orten. Kein Tier greift ungereizt an:
// der Bär warnt erst, der Wolf weicht. Bestand und Rückkehr stehen in Tiergefaehrten.cs.
public partial class Fahrt {
 [NonSerialized]readonly List<Grosstier> grosswild=new List<Grosstier>();[NonSerialized]Gebiet grosswildGebiet;
 public IReadOnlyList<Grosstier> Grosswild=>grosswild;
 // Fehlt die Modelldatei, setzt das Bild dies auf falsch: Was niemand sehen kann, soll auch nicht angreifen.
 [NonSerialized]public bool RaubwildBild=true;
 [NonSerialized]Vector2 tierVorOrt;[NonSerialized]float tierTempo;
 static uint TierSaat(string kennung,int folge){uint h=2166136261;foreach(char c in kennung)h=unchecked((h^c)*16777619);return unchecked((h^(uint)(folge*7919))*16777619)&0x7fffffff;}
 // Wie oft welcher Grund einen Platz ausgeschlossen hat (Prüfausgabe).
 [NonSerialized]public readonly int[] WildplatzGrund=new int[8];
 bool WildPlatz(Vector2 q,float r,float streng){
  bool Nein(int i){WildplatzGrund[i]++;return false;}
  if((q-g.altar.P).magnitude<60*streng)return Nein(0);
  foreach(var e in g.shrines)if((q-e.P).magnitude<14*streng)return Nein(1);
  foreach(var m in k.gegner)if((m.heim-q).magnitude<10*streng)return Nein(2);
  for(int i=0;i<5;i++)if(MarktOrt(i)&&(MarktPosition(i)-q).magnitude<40*streng)return Nein(3);
  if(!g.Frei(q,r+.3f,true))return Nein(4);if(Wasserreise.Tiefe(g,q)>.02f)return Nein(5);
  foreach(var w in g.roads)if(w.Breite(q)>-6*streng)return Nein(6);
  return Abs(g.Hoehe(q+Vector2.right)-g.Hoehe(q-Vector2.right))<.9f&&Abs(g.Hoehe(q+Vector2.up)-g.Hoehe(q-Vector2.up))<.9f||Nein(7);
 }
 void GrosswildAnlegen(){
  grosswild.Clear();grosswildGebiet=g;beiMir=null;versuch=null;lagerTiere.Clear();lagerPlaetze=null;
  if(!g.Bruch||probe||g.zones.Length<Gebietswechsel.ZonenNeu)return;
  uint los=77003;float Zufall(){los=unchecked(los*1664525u+1013904223u);return (los>>8)*(1f/16777216);}
  var mitten=new List<Vector2>();
  void Rudel(Tierart art,int nr,int zahl){
   var w=Tierarten.Von(art);
   for(int v=0;v<6000;v++){
    float streng=v<2000?1:v<3500?.75f:v<5000?.55f:.4f;var z=g.zones[1+(int)(Zufall()*(g.zones.Length-1.001f))];
    var q=z.P+Richtung(Zufall()*2*PI)*(z.r*(.1f+1.5f*Sqrt(Zufall())));
    if(mitten.Exists(m=>(m-q).magnitude<45*streng)||!WildPlatz(q,w.r,streng))continue;
    mitten.Add(q);
    for(int i=0;i<zahl;i++){
     var o=q;for(int j=0;i>0&&j<16;j++){var x=q+Richtung(i*2.1f+j*.7f)*(2.6f+.25f*j);if(g.Frei(x,w.r+.1f,true)&&g.Direkt(q,x,w.r,true)&&!grosswild.Exists(a=>(a.heim-x).magnitude<1.6f)){o=x;break;}}
     if(i>0&&o==q)continue;
     var t=new Grosstier{art=art,kennung="g"+(int)art+"-"+(nr+i),heim=o,ort=o,ziel=o};WildNeu(t);grosswild.Add(t);
    }
    return;
   }
  }
  Rudel(Tierart.Wolf,0,3);Rudel(Tierart.Wolf,3,1);Rudel(Tierart.Baer,0,1);Rudel(Tierart.Baer,1,1);Rudel(Tierart.Hirsch,0,2);Rudel(Tierart.Hirsch,2,1);
 }
 void WildNeu(Grosstier t){
  t.saat=(int)TierSaat(t.kennung,Lueckenfolge(t.kennung));t.los=(uint)t.saat;Grosstier.Eigenart(t.saat,out t.mass,out t.ton);
  t.ort=t.ziel=t.heim;t.winkel=t.Los()*2*PI;t.zeit=t.Los()*20;t.tat=Wildtat.Ruht;t.tatzeit=2+8*t.Los();t.zutrauen=0;t.route.Clear();
 }
 // Breite Tiere suchen ihren Weg in Stücken (O57): je Schritt ein festes Kontingent an Punkten, damit jeder Rechner
 // dasselbe Ergebnis hat. Es sucht immer nur ein Tier, es bleibt dabei stehen; die anderen warten. Wer flieht, läuft derweil geradeaus.
 public static int TierSucheStuecke=2;
 [NonSerialized]Wege tierWege;[NonSerialized]Gebiet tierSucheGebiet;[NonSerialized]Grosstier tierSucher;[NonSerialized]IEnumerator<int> tierSucheLauf;[NonSerialized]float tierSucheWarten;[NonSerialized]Vector2 tierSucheStart;
 void TierSucheFrei(){if(tierSucher!=null){tierSucher.route.Clear();tierSucher.planAb=0;}tierSucher=null;tierSucheLauf=null;}
 bool TierSucheBeginnen(Grosstier t,Vector2 ziel,float r,float dt){
  if(tierSucheGebiet!=g){TierSucheFrei();tierWege=new Wege(g);tierSucheGebiet=g;}
  // Bricht ein Tier seine Suche ab (Kampf, Schlaf, verschwunden), wird der Platz nach einer Sekunde frei.
  if(tierSucher!=null&&(tierSucheWarten+=dt)<1){t.planAb=0;return false;}
  TierSucheFrei();
  tierSucher=t;tierSucheStart=t.ort;tierSucheWarten=0;tierSucheLauf=tierWege.FindeBreitTeile(t.ort,ziel,Offen,r,t.route).GetEnumerator();t.planAb=1000;return true;
 }
 bool TierSucheWeiter(Grosstier t){
  if(tierSucheGebiet!=g||(t.ort-tierSucheStart).sqrMagnitude>16){TierSucheFrei();return false;}
  tierSucheWarten=0;for(int i=0;i<TierSucheStuecke;i++)if(!tierSucheLauf.MoveNext()){
   tierSucher=null;tierSucheLauf=null;if(tierWege.gefunden){t.planAb=2.5f;while(t.route.Count>1&&g.Direkt(t.ort,t.route[1],t.Werte.r,Offen))t.route.RemoveAt(0);}else{t.route.Clear();t.planAb=6;}return true;
  }
  return false;
 }
 // Ein Schritt auf das Ziel zu, mit Wegsuche um Hindernisse. Falsch, wenn angekommen oder festgefahren.
 bool TierGehe(Grosstier t,Vector2 ziel,float tempo,float dt,float nah=.35f){
  float r=t.zu!=null?Min(.36f,t.Werte.r):t.Werte.r;var rest=ziel-t.ort;
  if(rest.magnitude<nah){t.tempo=MoveTowards(t.tempo,0,dt*9);return false;}
  if(t.liegen>.3f){t.tempo=0;return true;}
  t.planAb-=dt;bool sucht=false;
  if(t.planAb<=0||(ziel-t.routenziel).sqrMagnitude>6){
   t.routenziel=ziel;t.route.Clear();t.planAb=.7f;
   if(tierSucher==t)tierSucher=null;
   if(!g.Direkt(t.ort,ziel,r,Offen)){
    if(g.suche!=null&&r>.37f){if(!TierSucheBeginnen(t,ziel,r,dt))sucht=true;}
    else{t.planAb=2.5f;if(g.suche==null||!g.suche.Finde(t.ort,ziel,Offen,t.route)){t.route.Clear();t.planAb=6;}}
   }
  }
  if(tierSucher==t&&!TierSucheWeiter(t))sucht=true;
  if(sucht&&tempo<=3){t.tempo=MoveTowards(t.tempo,0,dt*9);return true;}
  if(!sucht)while(t.route.Count>0&&(t.route[0]-t.ort).magnitude<.5f)t.route.RemoveAt(0);
  var punkt=!sucht&&t.route.Count>0?t.route[0]:ziel;if(t.zu!=null)punkt=TierUmgehen(t,punkt);float w=Winkel(punkt-t.ort),dreh=Abstand(t.winkel,w);
  t.winkel+=Clamp(dreh,-dt*5,dt*5);
  t.tempo=MoveTowards(t.tempo,Min(tempo*Clamp(Cos(dreh),.2f,1),rest.magnitude*3+.3f),dt*(tempo>3?14:5));
  float l=t.tempo*dt;var alt=t.ort;var neu=g.Gehe(alt,(punkt-alt).normalized*l,r,Offen);
  if(Wasserreise.Tiefe(g,neu)>.35f&&Wasserreise.Tiefe(g,neu)>Wasserreise.Tiefe(g,alt))neu=alt;
  if(t.zu!=null&&neu!=alt)neu=TierLeib(alt,neu);
  float weit=(neu-alt).magnitude;t.ort=neu;t.lauf+=weit;
  t.stau=weit<l*.35f&&!sucht?t.stau+dt:0;if(t.stau>1.2f){t.stau=0;t.planAb=0;t.tempo=0;return false;}
  return true;
 }
 void TierHaltung(Grosstier t,float dt,bool liegt,bool frisst,bool hebt,bool droht){
  t.liegen=MoveTowards(t.liegen,liegt&&t.tempo<.05f?1:0,dt*(liegt?.55f:1.3f));t.fressen=MoveTowards(t.fressen,frisst&&t.liegen<.3f?1:0,dt*(frisst?1.6f:3.2f));
  t.heben=MoveTowards(t.heben,hebt?1:0,dt*3);t.drohen=MoveTowards(t.drohen,droht?1:0,dt*3);
  t.bissZeit=Max(0,t.bissZeit-dt);t.rufZeit=Max(0,t.rufZeit-dt);t.hinken=MoveTowards(t.hinken,t.zu!=null&&t.zu.leben<.3f&&!liegt?1:0,dt*1.5f);
 }
 void TierDrehen(Grosstier t,Vector2 zu,float dt){var d=zu-t.ort;if(d.sqrMagnitude>.01f&&t.liegen<.5f)t.winkel+=Clamp(Abstand(t.winkel,Winkel(d)),-dt*2.4f,dt*2.4f);}
 bool WildRuhezeit(Grosstier t){
  float hell=Weltzeit.Helligkeit(k.zeit);
  if(t.art==Tierart.Baer)return Weltzeit.Zeit(k.zeit)==Jahreszeit.Winter||hell<.15f;
  return t.art==Tierart.Wolf?hell>.75f&&witterung<.4f:hell<.1f;
 }
 void WildTat(Grosstier t){
  var w=t.Werte;t.bedraengt=0;bool ruhe=WildRuhezeit(t);float los=t.Los();
  if(ruhe?los<.7f:los<.14f){
   if((t.ort-t.heim).magnitude>5){t.tat=Wildtat.Zieht;t.ziel=t.heim;t.tatzeit=25;}
   else{t.tat=Wildtat.Ruht;t.tatzeit=20+30*t.Los();}
  }else if(los<(ruhe?.85f:.52f)){t.tat=Wildtat.Frisst;t.tatzeit=6+9*t.Los();}
  else{
   t.tat=Wildtat.Zieht;t.tatzeit=22;t.ziel=t.ort;
   for(int i=0;i<8;i++){var q=t.heim+Richtung(t.Los()*2*PI)*(16*Sqrt(t.Los()));if((q-t.ort).magnitude>3&&g.Frei(q,w.r+.1f,Offen)&&g.Direkt(t.ort,q,w.r,Offen)&&Wasserreise.Tiefe(g,q)<.05f){t.ziel=q;return;}}
   t.tat=Wildtat.Frisst;t.tatzeit=5;
  }
 }
 void WildFliehe(Grosstier t,Vector2 vor){
  var weg=t.ort-vor;if(weg.sqrMagnitude<.01f)weg=Richtung(t.winkel);float a=Winkel(weg);float beste=-1;var ziel=t.ort;
  for(int i=0;i<15;i++){
   var q=t.ort+Richtung(a+(i%2==0?1:-1)*((i+1)/2)*.36f)*(i<9?17:9);float wert=(q-vor).magnitude-.35f*Max(0,(q-t.heim).magnitude-30);
   if(wert>beste&&g.Frei(q,t.Werte.r+.1f,Offen)&&g.Direkt(t.ort,q,t.Werte.r,Offen)&&Wasserreise.Tiefe(g,q)<.05f){beste=wert;ziel=q;}
  }
  t.tat=Wildtat.Flieht;t.ziel=ziel==t.ort?t.heim:ziel;t.tatzeit=6;t.quelle=vor;t.zutrauen=0;t.planAb=0;t.route.Clear();
 }
 void WildPruefen(Grosstier t){
  if(t.tat==Wildtat.Flieht||t.tat==Wildtat.Greift)return;
  var w=t.Werte;
  foreach(var m in k.gegner)if(m.hp>0&&(m.ort-t.ort).sqrMagnitude<36){WildFliehe(t,m.ort);return;}
  float d=(p.ort-t.ort).magnitude;if(p.hp<=0||d>40)return;
  if(p.kunst>=0&&d<13){WildFliehe(t,p.ort);return;}
  if(Gefuehrt(t))return;
  float laut=Clamp((tierTempo-3)*1.6f,0,6),scheu=w.scheu*(1-.9f*t.zutrauen)+laut*.6f;
  if(t.tat==Wildtat.Ruht&&d>3.5f&&laut<=0)scheu*=.7f;
  if(d<scheu&&(d<2||Sicht(t.ort,p.ort)||laut>3)){
   if(t.art==Tierart.Baer&&d<9){
    // Der Bär richtet sich auf und warnt. Wer trotzdem bleibt, bekommt einen Hieb.
    if(t.tat!=Wildtat.Droht){t.tat=Wildtat.Droht;t.tatzeit=3.2f;t.bedraengt=0;Sage("Der Bär warnt dich. Geh langsam zurück.");}
    return;
   }
   WildFliehe(t,p.ort);return;
  }
  if(d<w.sicht+laut&&t.gewoehnt<=0&&t.tat!=Wildtat.Droht&&Sicht(t.ort,p.ort)){t.tat=Wildtat.Schaut;t.tatzeit=1.6f+1.6f*t.Los();t.gewoehnt=7+6*t.Los();}
 }
 // Nach einem gescheiterten Versuch oder missachteter Warnung: ein Ansturm, ein Hieb, dann Rückzug. Er tötet nie.
 void WildAngreifen(Grosstier t){t.tat=Wildtat.Greift;t.tatzeit=5;t.planAb=0;t.route.Clear();}
 void WildAngriff(Grosstier t,float dt){
  float d=(p.ort-t.ort).magnitude,weite=t.Werte.r*2+.95f;
  if(p.hp<=0||t.tatzeit<=0||d>22){WildFliehe(t,p.ort);return;}
  if(d<weite){
   if(p.schub<=0&&p.hp>2)Leiden(Min(fx.hp*t.Werte.angriff,p.hp*.6f),null,"swing",t.ort,.9f);
   WildFliehe(t,p.ort);return;
  }
  TierGehe(t,p.ort,t.Werte.lauf*.92f,dt,.2f);
 }
 void WildSchritt(Grosstier t,float dt){
  t.zeit+=dt;t.tatzeit-=dt;t.gewoehnt-=dt;t.pruef-=dt;
  if(t.pruef<=0){t.pruef=.14f+.1f*t.Los();WildPruefen(t);}
  var w=t.Werte;bool geht=false;
  switch(t.tat){
   case Wildtat.Greift:WildAngriff(t,dt);geht=true;break;
   case Wildtat.Flieht:geht=TierGehe(t,t.ziel,w.lauf,dt,.6f);if(!geht||t.tatzeit<=0){t.tat=Wildtat.Schaut;t.tatzeit=3;}break;
   case Wildtat.Zieht:geht=TierGehe(t,t.ziel,w.geh,dt);if(!geht)t.tatzeit=0;break;
   case Wildtat.Koeder:geht=TierGehe(t,t.ziel,w.geh*1.1f,dt,w.r+.55f);break;
   case Wildtat.Schaut:TierDrehen(t,p.ort,dt);break;
   case Wildtat.Droht:
    TierDrehen(t,p.ort,dt);float d=(p.ort-t.ort).magnitude;if(d<w.scheu*.75f)t.bedraengt+=dt;
    if(t.bedraengt>2.6f&&d<w.scheu*.75f&&Sicht(t.ort,p.ort)){WildAngreifen(t);geht=true;}
    break;
  }
  if(!geht)t.tempo=MoveTowards(t.tempo,0,dt*9);
  if(t.tatzeit<=0&&!Gefuehrt(t))WildTat(t);
  bool probeFrisst=t.tat==Wildtat.Probe&&t.blickWeg;
  TierHaltung(t,dt,t.tat==Wildtat.Ruht,t.tat==Wildtat.Frisst||probeFrisst||t.tat==Wildtat.Koeder&&!geht,t.tat==Wildtat.Schaut||t.tat==Wildtat.Droht||t.tat==Wildtat.Probe&&!t.blickWeg,t.tat==Wildtat.Droht||t.tat==Wildtat.Greift);
  if(t.tat==Wildtat.Probe)TierDrehen(t,p.ort,dt*.5f);
 }
 // Haken in Fahrt.Tick, nach dem Leben im Jagdgebiet.
 void TierweltTick(float dt){
  if(probe||dt<=0)return;
  if(grosswildGebiet!=g){GrosswildAnlegen();tierVorOrt=p.ort;}
  float v=(p.ort-tierVorOrt).magnitude/dt;tierVorOrt=p.ort;if(v>14)v=0;tierTempo=Lerp(tierTempo,v,1-Exp(-dt*9));
  // Außerhalb des Glockenbruchs gibt es weder Wild noch Lager; dorthin folgt nur der Gefährte des Wildhüters.
  if(!g.Bruch){if(IstWildhueter&&BegleiterRolle!=Tierrolle.Keine){PflegeTick(dt);BegleiterTick(dt);}else beiMir=null;return;}
  for(int i=0;i<grosswild.Count;i++){
   var t=grosswild[i];if(t.art!=Tierart.Hirsch&&!RaubwildBild||TierFort(t.kennung))continue;WildSchritt(t,dt);
  }
  VersuchTick(dt);PflegeTick(dt);BegleiterTick(dt);
 }
}
}
