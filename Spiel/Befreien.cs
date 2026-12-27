using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// „Ich stecke fest“ (O26): nach kurzem Stillstehen zurück zum letzten sicheren, erreichbaren Punkt.
// Kein Ausweg aus Kampf oder Duell, keine Abkürzung mit Handelsfracht, kein Verlust. Jeder Einsatz merkt sich die Stelle.
[Serializable] public sealed class Haengestelle {
 public int gebiet;
 public float x,z,hoehe,zielX,zielZ,spielzeit;
 public string angabe,grund,lage,version,datum; // angabe: Wahl des Spielers, grund: was das Spiel dort gefunden hat
 public bool gemeldet;                           // vom Server bestätigt (setzt der Serverteil)
}
public sealed partial class Chronik {
 public List<Haengestelle> haengestellen=new List<Haengestelle>();
 public float befreitBei; // Spielzeit des letzten Einsatzes; zählt nur, wenn haengestellen nicht leer ist
}
public partial class Fahrt {
 public const float BefreienDauer=10,BefreienPause=600,BefreienWeite=30,BefreienFrachtWeite=8;
 public const int HaengestellenMax=20;
 public static readonly string[] BefreienAngaben={"Ich komme nicht weg","Ich stecke in etwas","Ich falle oder schwebe"};
 public float BefreienRest {get;private set;}
 int befreienAngabe;Vector2 befreienOrt;
 readonly List<Vector2> sichereSpur=new List<Vector2>();Kapitel spurKapitel;
 readonly List<Vector2> befreienProbe=new List<Vector2>();
 public float BefreienWarten=>s.haengestellen==null||s.haengestellen.Count==0?0:Clamp(s.befreitBei+BefreienPause-s.spielzeit,0,BefreienPause);
 public string BefreienSperre(){
   if(probe)return "Im Duell geht das nicht.";
   if(p.hp<=0)return "Du bist besiegt.";
   if(k.gefahr>0||k.Boss!=null)return "Nicht im Kampf.";
   if(FischSpielerImBoot)return "Leg zuerst mit dem Boot an.";
   float w=BefreienWarten;
   return w>0?"Wieder möglich in "+(w>=60?CeilToInt(w/60)+" min":CeilToInt(w)+" s")+".":null;
 }
 public bool BefreienStart(int angabe){
   var sperre=BefreienSperre();if(sperre!=null)return Sage(sperre);
   befreienAngabe=Clamp(angabe,0,BefreienAngaben.Length-1);befreienOrt=p.ort;BefreienRest=BefreienDauer;
   Stopp();k.heimkehr=0;return true;
 }
 public void BefreienAbbruch(string warum){if(BefreienRest>0){BefreienRest=0;Sage(warum);}}
 // Sicher heißt: genug Platz, trocken, keine Hitze, kein Gegner nah, niemand steht dort.
 bool BefreienSicher(Vector2 q){
   if(!g.Frei(q,.5f,Offen)||Wasserreise.Tiefe(g,q)>.25f||ReitBoden!=null&&ReitBoden(q).w>.4f||!UmwegFrei(q,.1f))return false;
   foreach(var m in k.gegner)if(m.hp>0&&(m.ort-q).sqrMagnitude<64)return false;
   return true;
 }
 // Nur ein Punkt mit Weg zur Zuflucht kann niemanden erneut einsperren. Aus einer Tasche ist die Suche kurz.
 bool BefreienErreichbar(Vector2 q)=>g.karst!=null&&g.karst.Drin(q)||
   g.suche.Finde(q,g.altar.P,Offen,befreienProbe)&&befreienProbe.Count>0&&(befreienProbe[befreienProbe.Count-1]-g.altar.P).sqrMagnitude<4;
 void SpurTakt(){
   if(spurKapitel!=k){spurKapitel=k;sichereSpur.Clear();}
   if(probe||!p.unterwegs||p.schub>0||Sprung.Aktiv||k.sturzAktiv||Wasser.Schwimmt||Reitet||FischSpielerImBoot)return;
   if(sichereSpur.Count>0&&(sichereSpur[sichereSpur.Count-1]-p.ort).sqrMagnitude<2.25f)return;
   if(!g.Frei(p.ort,.5f,Offen)||Wasserreise.Tiefe(g,p.ort)>.25f)return;
   if(sichereSpur.Count>=24)sichereSpur.RemoveAt(0);
   sichereSpur.Add(p.ort);
 }
 public bool BefreienZiel(out Vector2 ziel){
   PlatzSammeln(p.ort,BefreienWeite+3);
   var r=s.markt!=null&&s.markt.routen!=null&&s.markt.routen.Count>0?s.markt.routen[0]:null;
   bool fracht=HeimSperre()!=null,hoehle=g.karst!=null&&g.karst.Drin(p.ort);
   float weit=fracht?BefreienFrachtWeite:BefreienWeite;
   var ende=fracht?MarktPosition(r.Ziel):default;float bisEnde=(p.ort-ende).magnitude;
   bool Geht(Vector2 q){
     float d=(q-p.ort).magnitude;
     return d>=1.2f&&d<=weit&&(!fracht||(q-ende).magnitude>=bisEnde-.5f)&&BefreienSicher(q)&&BefreienErreichbar(q);
   }
   // Die eigene Spur zuerst, vom jüngsten Punkt aus: So wird nie Strecke gewonnen.
   for(int i=sichereSpur.Count-1;i>=0;i--)if(Geht(sichereSpur[i])){ziel=sichereSpur[i];return true;}
   if(!hoehle){
     int suchen=0;
     for(float d=1.5f;d<=weit&&suchen<40;d+=d<8?.75f:2)for(int i=0;i<16&&suchen<40;i++){
       var q=p.ort+Richtung(i*PI/8)*d;if(!BefreienSicher(q))continue;
       suchen++;if(Geht(q)){ziel=q;return true;}
     }
   }
   ziel=g.altar.P;return !fracht;
 }
 string BefreienBefund(){
   var texte=new List<string>();
   void Dazu(string t){if(t!=null&&!texte.Contains(t))texte.Add(t);}
   Dazu(g.SperreAm(p.ort,.341f,Offen));
   for(int i=0;i<8;i++)Dazu(g.SperreAm(p.ort+Richtung(i*PI/4)*.35f,.341f,Offen));
   if(!UmwegFrei(p.ort,.3f))Dazu("Ein Körper steht zu nah.");
   return texte.Count>0?string.Join(" ",texte):"Kein Hindernis gefunden.";
 }
 void BefreienTick(float dt){
   SpurTakt();if(BefreienRest<=0)return;
   if(k.gefahr>0||k.Boss!=null||p.schmerz>.9f){BefreienAbbruch("Abgebrochen: Kampf.");return;}
   if(p.hp<=0){BefreienRest=0;return;}
   if((p.ort-befreienOrt).sqrMagnitude>.16f||p.schub>0||p.kunst>=0||Sprung.Aktiv){BefreienAbbruch("Abgebrochen: Bleib stehen.");return;}
   if((BefreienRest-=dt)>0)return;
   BefreienRest=0;
   if(!BefreienZiel(out var ziel)){Sage("Kein sicherer Punkt in der Nähe. Brich das Geleit ab, dann geht es zur Zuflucht.");return;}
   var stelle=new Haengestelle{gebiet=g.id,x=p.ort.x,z=p.ort.y,hoehe=k.sturzAktiv?k.sturzY:g.HoeheSpieler(p.ort),zielX=ziel.x,zielZ=ziel.y,spielzeit=s.spielzeit,
     angabe=BefreienAngaben[befreienAngabe],grund=BefreienBefund(),version=Application.version,datum=DateTime.UtcNow.ToString("s")+"Z",
     lage=k.sturzAktiv?"Sturz":Reitet?"Reittier":Wasser.Schwimmt?"Wasser":g.karst!=null&&g.karst.Drin(p.ort)?"Höhle":"Boden"};
   s.haengestellen??=new List<Haengestelle>();s.haengestellen.Add(stelle);
   if(s.haengestellen.Count>HaengestellenMax)s.haengestellen.RemoveAt(0);
   s.befreitBei=s.spielzeit;geaendert=true;
   Ablauf.Log("Hängestelle · "+JsonUtility.ToJson(stelle));
   if(Reitet){
     // Das Tier kommt mit, sonst stünde es weiter in der Falle.
     Reitet=false;k.reittierBesetzt=false;reitAbstieg=false;ReitBlend=0;ReitTempo=Vector2.zero;
     for(int i=0;i<12;i++){var q=ziel+Richtung(i*PI/6)*1.7f;if(g.Frei(q,.95f,Offen)){k.reittierOrt=q;break;}}
   }
   SturzAbbruch();Stopp();Sprung.Beenden("Warp",true);p.ort=ziel;p.unterwegs=false;
   Anstoss("warp",ziel);Anstoss("info",ziel,text:"Du bist frei. Die Stelle ist vermerkt.");
 }
 // Beim Laden: Unbrauchbares verwerfen, nie den Stand.
 internal static void HaengestellenPruefen(Chronik s){
   s.haengestellen??=new List<Haengestelle>();
   bool Z(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
   s.haengestellen.RemoveAll(q=>q==null||!Z(q.x)||!Z(q.z)||!Z(q.zielX)||!Z(q.zielZ));
   if(s.haengestellen.Count>HaengestellenMax)s.haengestellen.RemoveRange(0,s.haengestellen.Count-HaengestellenMax);
   if(!Z(s.befreitBei)||s.befreitBei<0||s.befreitBei>s.spielzeit)s.befreitBei=s.spielzeit;
 }
}
}
