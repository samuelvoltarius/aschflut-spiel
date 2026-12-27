using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gameplay coordinates use the printed map. North is negative z.
// Convert to a Unity position only at the renderer boundary.
[Serializable] public sealed partial class Gebiet {
 [Serializable] public class Punkt {
   public float x,z;
   public Vector2 P=>new Vector2(x,z);
 }
 [Serializable] public sealed class Ort:Punkt {
   public float r,h,rx,rz;
   public int id,c;
   public string name,detail;
   public float Rand(Vector2 p){
     float a=Max(0,Abs(x-p.x)-rx),b=Max(0,Abs(z-p.y)-rz);
     return Sqrt(a*a+b*b)-r;
   }
 }
 [Serializable] public sealed class Weg {
   public int from,to;public float r;
   [NonSerialized]public Vector2 beginn,delta;
   [NonSerialized]public float nenner;
   public void Aufbau(Ort[] orte){
     beginn=orte[from].P;delta=orte[to].P-beginn;nenner=1/Max(.0001f,delta.sqrMagnitude);
   }
   public float Breite(Vector2 p){
     Vector2 d=p-beginn;
     float f=Clamp01(Vector2.Dot(d,delta)*nenner);
     d-=f*delta;return r-d.magnitude;
   }
 }
 [Serializable] public sealed class Sperre:Punkt { public float r; public int type,j; }
 [Serializable] public sealed class Stelle:Punkt { public int id; public string name,action; }
 [Serializable] public sealed class Boss { public int id,zone,c; public string name,title,lore; }
 [Serializable] public sealed class Start:Punkt { public int k,zone;public bool elite; }
 [Serializable] public sealed class Gegner {
    public string name;public int c,k;public float hp,damage,speed,radius,top;
 }
 public Ort[] zones;
 public Weg[] roads;
 public Sperre[] obstacles;
 public Stelle[] shrines;
 public Boss[] bosses;
 public Gegner[] monsters;
 public Start[] spawn;
 public Punkt altar;
 public string[] elites;
 [NonSerialized]public int id;
 [NonSerialized]public Vector2 min,max;
 [NonSerialized]public Wege suche;
 public bool Meer=>id==1;
 public bool Bruch=>id==2;
 public bool Muehle=>id==Muehlenwelt.Id;
 [NonSerialized]public bool hochwasser; // Versunkene Mühle: Hauptstollen überflutet, nur der Seitenstollen ist offen
 [NonSerialized]public Hang gelaende;
 [NonSerialized]public Weltmodell weltmodell;
 [NonSerialized]public List<Wegstamm> wegstaemme;
 [NonSerialized]public List<Baumbruch> baumbrueche;
 [NonSerialized]public List<Hausbau> hausbau;
 [NonSerialized]public Strassenbau strasse;
 [NonSerialized]public Func<Vector2,float,bool> WagenGeometrie;
 [NonSerialized]public Freiraum feld;
 [NonSerialized]public List<Siedlungsbau> siedlungsbauten;
 public void SetzeSiedlungsbauten(List<Siedlungsbau> bauten){
    siedlungsbauten=bauten!=null&&bauten.Count>0?bauten:null;
    suche?.Erneuern();
 }
 [NonSerialized]Vector2[] feuerOrte;
 [NonSerialized]float[] feuerWeiten;
 public static float Pegel(float t)=>-.72f+1.393f*(.5f-.5f*Cos(2*PI*t/44));
 public static Gebiet Lade(int id){
    var a=Daten.Lese<Gebiet>("Weg"+id);
    a.id=id;
    if(a.Bruch)a.gelaende=new Hang();
    var extras=Daten.Lese<Gebiet>("Anbau"+id).obstacles;
    if(extras!=null&&extras.Length>0){
       int n=a.obstacles.Length;Array.Resize(ref a.obstacles,n+extras.Length);
       Array.Copy(extras,0,a.obstacles,n,extras.Length);
    }
    foreach(var w in a.roads)w.Aufbau(a.zones);
    a.min=a.max=a.altar.P;
    foreach(var z in a.zones){
       var e=new Vector2(z.rx+z.r,z.rz+z.r);
       a.min=Vector2.Min(a.min,z.P-e);a.max=Vector2.Max(a.max,z.P+e);
    }
    a.feld=new Freiraum(id);if(id==2){a.feld.MarktresteRaeumen();a.FeuerringSetzen();}
    // Lebensraum: Ein Glutmolch gehört nicht ans nasse Stauwerk. Spielstände mit bereits gesetzten Tieren bleiben unverändert.
    if(a.Bruch)foreach(var s in a.spawn)if(s.zone==26&&s.k==0)s.k=3;
    foreach(var s in a.spawn){
       float r=Max(.37f,a.monsters[s.k].radius*(s.elite?1.19f:1));
       var q=a.Nahe(s.P,r+.01f,true,a.zones[s.zone].P);
       s.x=q.x;s.z=q.y;
    }
    a.suche=new Wege(a);return a;
 }
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 public float SoloHausBoden(Siedlungsbau b){
   if(b==null)return 0;float max=float.NegativeInfinity;
   for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++)max=Max(max,GrundHoehe(b.P+new Vector2(x*1.05f,z*1.10f)));
   return max+.08f;
 }
 public float SoloHausStufe(Siedlungsbau b,int stufe){
   float boden=SoloHausBoden(b);if(stufe<=0)return boden;int i=Clamp(stufe,0,8);float ende=float.NegativeInfinity;
   foreach(float x in new[]{-.54f,0f,.54f})ende=Max(ende,GrundHoehe(b.P+new Vector2(x,4.42f)));
   float z=2.18f+2.24f*i/8f,erde=float.NegativeInfinity;foreach(float x in new[]{-.54f,0f,.54f})erde=Max(erde,GrundHoehe(b.P+new Vector2(x,z))+.025f);
   return Max(Lerp(boden,ende+.04f,i/8f),erde);
 }
 bool SoloHausHoehe(Vector2 p,out float h){
   h=0;if(!Bruch||siedlungsbauten==null)return false;
   foreach(var b in siedlungsbauten){if(b==null||(b.art!=6&&b.art!=7))continue;float x=p.x-b.x,z=p.y-b.z;
     if(Abs(x)>2.1f||z< -2.2f||z>(b.art==7?4.42f:3.4f))continue;float boden=SoloHausBoden(b);
     if(Abs(x)<2.02f&&Abs(z)<2.12f){h=boden;return true;}
     if(b.art==7&&Abs(x)<.48f&&z>=2.12f&&z<=4.42f){int i=Clamp(FloorToInt((z-2.18f)/2.24f*8),0,7);h=Max(GrundHoehe(p),SoloHausStufe(b,i));return true;}
     if(b.art==6&&Abs(x)<.48f&&z>=2.12f&&z<=3.40f){float ende=GrundHoehe(b.P+new Vector2(0,3.40f));float t=Clamp01((z-2.12f)/1.28f);h=Max(GrundHoehe(p),Lerp(boden,ende,t));return true;}
   }return false;
 }
 [NonSerialized]public Karstzugang karst;
 // Oberflaechenhoehe fuer Laub, Haus, Wetter, Tier und Pflanze: bleibt vom Karstgang unberuehrt.
 public float Hoehe(Vector2 p){if(!Figurzeit.An)return HoeheRoh(p);long z=Figurzeit.Los();float h=HoeheRoh(p);Figurzeit.Bodenfrage(z);return h;}
 // Nur fuer Spielfigur, Kamera und Regen: im Karstgang gilt der Gangboden, sonst das Gelaende.
 public float HoeheSpieler(Vector2 p){
   if(karst!=null&&karst.Boden(p,out float k))return k;
   return Hoehe(p);
 }
 public Vector3 SzeneSpieler(Vector2 p,float h=0)=>new Vector3(p.x,HoeheSpieler(p)+h,-p.y);
 public float HoeheRoh(Vector2 p){
   if(SoloHausHoehe(p,out var innen))return innen;
   return bruecke==null?HoeheGelaende(p):bruecke.Hoehe(p,HoeheGelaende(p));
 }
 float HoeheGelaende(Vector2 p){
   if(Bruch&&weltmodell!=null&&(strasse!=null&&strasse.Nahe(p)||p.x< -208||p.x>208||p.y< -240||p.y>176)){
     if(weltmodell.Hoehe(p.x,p.y,out double q))return (float)q;
   }
   return GrundHoehe(p);
 }
 public float GrundHoehe(Vector2 p){
   if(Bruch)return gelaende.Hoehe(p);
   if(Meer||id>1){
      float h=0,sum=0;
      foreach(var q in zones){
        float d=q.Rand(p)+.82f;
        if(d<=0)return q.h;
        if(d<14){float inv=(1-d/14)/d,w=inv*inv;h+=q.h*w;sum+=w;}
      }
      return sum>0?h/sum:0;
   }
   float x=p.x,z=p.y,a=Abs(x);
   if(a<=5||a<=13.8f&&z<4){
     return Lerp(zones[0].h,zones[5].h,S(9.9f,.05f,z))+S(-10.8f,-19.2f,z)*(zones[6].h-zones[5].h);
   }
   int i=x>0?3:1;
   float y=Lerp(.86f,zones[i].h,S(7.43f,13.4f,a));
   y=Lerp(y,zones[i+1].h,S(6.6f,1.3f,z));
   return Lerp(y,zones[x>0?8:7].h,S(24.67f,30,a)*S(8.7f,12.85f,z));
 }
 public Vector3 Szene(Vector2 p,float h=0)=>new Vector3(p.x,Hoehe(p)+h,-p.y);
 // Klick- und Zielhoehe: nur wer im Karstgang steht, trifft den Gangboden; von aussen gilt der Hang ueber der Hoehle.
 public float HoeheZiel(Vector2 p,Vector2 spieler)=>karst!=null&&karst.Drin(spieler)?HoeheSpieler(p):HoeheRoh(p);
 public Vector2 Boden(Ray ray,Vector2 spieler){
   float d=Max(.003f,-ray.direction.y);
   if(ray.direction.y>=-.003f)return altar.P;
   float guess=zones[0].h;Vector2 p=default;
   for(int i=0;i<5;i++){
      var v=ray.GetPoint(Max(0,(ray.origin.y-guess)/d));
      p=new Vector2(v.x,-v.z);guess=HoeheZiel(p,spieler);
   }
   return p;
 }
 public int Bezirk(Vector2 p){
   int id=0;float best=float.PositiveInfinity;
   foreach(var q in zones){float d=q.Rand(p);if(d<best){best=d;id=q.id;}}
   return id;
 }
 public float Breite(Vector2 p,bool wasser=false){
   if(Muehle)return feld.Luft(p)+.2f;
   float a=-1000;
   foreach(var q in zones)a=Max(a,-q.Rand(p));
   foreach(var w in roads)a=Max(a,w.Breite(p));
   if(karst!=null)a=Max(a,karst.Breite(p));
   // Kleiner zugänglicher Abschnitt des bestehenden Wehrbeckens.
   if(Bruch&&wasser)a=Max(a,Wasserreise.Rand(p));
   return a;
 }
 // Gleich Breite(p,wasser)>=soll, hört aber bei der ersten passenden Fläche auf und fragt nur die, deren Umriss den Punkt enthält.
 // Bei soll>0 liegt ein passender Punkt immer innerhalb dieses Umrisses; andere Fragen gehen den alten Weg.
 [NonSerialized]Dictionary<long,int[]> flaechen;[NonSerialized]Ort[] flaechenVon;[NonSerialized]object flaechenWege;
 void FlaechenOrdnen(){
   var l=new Dictionary<long,List<int>>();
   void Dazu(int nr,Vector2 a,Vector2 b,float w){
     w+=.02f;int x1=FloorToInt((Max(a.x,b.x)+w)/8),z1=FloorToInt((Max(a.y,b.y)+w)/8);
     for(int x=FloorToInt((Min(a.x,b.x)-w)/8);x<=x1;x++)for(int z=FloorToInt((Min(a.y,b.y)-w)/8);z<=z1;z++){long k=HindernisFeld(x,z);if(!l.TryGetValue(k,out var v))l[k]=v=new List<int>();v.Add(nr);}
   }
   for(int i=0;i<zones.Length;i++){var q=zones[i];var e=new Vector2(Abs(q.rx),Abs(q.rz));Dazu(i,q.P-e,q.P+e,q.r);}
   for(int i=0;i<roads.Length;i++){var q=roads[i];Dazu(zones.Length+i,q.beginn,q.beginn+q.delta,q.r);}
   var neu=new Dictionary<long,int[]>(l.Count);foreach(var x in l)neu[x.Key]=x.Value.ToArray();flaechen=neu;flaechenVon=zones;flaechenWege=roads;
 }
 bool BreiteReicht(Vector2 p,bool wasser,float soll){
   if(Muehle||soll<=0)return Breite(p,wasser)>=soll;
   if(flaechenVon!=zones||flaechenWege!=(object)roads)FlaechenOrdnen();
   if(flaechen.TryGetValue(HindernisFeld(FloorToInt(p.x/8),FloorToInt(p.y/8)),out var liste)){
     int z=zones.Length;foreach(int i in liste)if((i<z?-zones[i].Rand(p):roads[i-z].Breite(p))>=soll)return true;
   }
   return karst!=null&&karst.Breite(p)>=soll||Bruch&&wasser&&Wasserreise.Rand(p)>=soll;
 }
 // Feste Hindernisse, nach Feldern von 4 m geordnet. Jedes steht in allen Feldern, die es mit bis zu 1,2 m Körperradius erreicht.
 const float HindernisWeit=1.2f;[NonSerialized]Dictionary<long,Sperre[]> hindernisse;[NonSerialized]Sperre[] hindernisseVon;
 static long HindernisFeld(int x,int z)=>((long)x<<32)^(uint)z;
 void HindernisseOrdnen(){
   var l=new Dictionary<long,List<Sperre>>();
   foreach(var s in obstacles){
     float w=s.r+HindernisWeit+.01f;int x1=FloorToInt((s.x+w)/4),z1=FloorToInt((s.z+w)/4);
     for(int x=FloorToInt((s.x-w)/4);x<=x1;x++)for(int z=FloorToInt((s.z-w)/4);z<=z1;z++){long k=HindernisFeld(x,z);if(!l.TryGetValue(k,out var v))l[k]=v=new List<Sperre>();v.Add(s);}
   }
   var neu=new Dictionary<long,Sperre[]>(l.Count);foreach(var x in l)neu[x.Key]=x.Value.ToArray();hindernisse=neu;hindernisseVon=obstacles;
 }
 bool Hindernis(Vector2 p,float r){
   Sperre[] liste;if(r>HindernisWeit)liste=obstacles;
   else{if(hindernisseVon!=obstacles)HindernisseOrdnen();if(!hindernisse.TryGetValue(HindernisFeld(FloorToInt(p.x/4),FloorToInt(p.y/4)),out liste))return false;}
   foreach(var s in liste){float x=p.x-s.x,y=p.y-s.z,t=r+s.r;if(x*x+y*y<t*t)return true;}
   return false;
 }
 public bool Zu(int i)=>Muehle?i>3:i==6||!Meer&&i==5||Bruch&&(i==18||i==19||i>=27);
 public bool Tor(Vector2 p,float r)=>Bruch?Abs(p.x)<9+r&&p.y<-22+r&&p.y>-25-r:Muehle?Abs(p.x)<2.3f+r&&p.y<-30.3f+r&&p.y>-30.7f-r:Meer
   ?Abs(p.x-19.8f)<5.34f&&p.y<-14.5f+r&&p.y>-16.48f
   :Abs(p.x)<5.35f&&p.y<8+r&&p.y>5.95f;
 [NonSerialized]int freieNetze;
 public void Fangnetze(bool[] offen){
    if(!Meer)return;
    int mask=(offen[10]?1:0)+(offen[11]?2:0)+(offen[12]?4:0);
    if(mask==freieNetze)return;
    freieNetze=mask;suche?.Erneuern();
 }
 // Offene Feuerstellen am Boden werden als begehbare Fläche geführt. Der
  // Steinring bleibt sichtbar, blockiert aber den Weg durch die Flamme nicht.
  public void SetzeFeuer(Satz.Feuer[] quellen){
     var orte=new List<Vector2>();var weiten=new List<float>();
     if(quellen!=null)foreach(var e in quellen){
        if(e==null||e.size<.25f||e.size>.95f)continue;
        if(e.c!=null&&e.c.Length>2&&e.c[2]>e.c[0])continue;
        var p=new Vector2(e.x,e.z);
        float hoch=e.Ort.y-Hoehe(p);
        if(hoch> .62f||hoch<-.25f||Breite(p)<.45f)continue;
        orte.Add(p);weiten.Add(e.size*1.15f);
     }
     feuerOrte=orte.ToArray();feuerWeiten=weiten.ToArray();suche?.Erneuern();
  }
  // Nur lesend: Bodenfeuer, an denen sich Bewohner wärmen.
  public Vector2[] Feuerstellen=>feuerOrte;
  public bool Feuerfrei(Vector2 p,float r){
     if(feuerOrte==null)return false;
     for(int i=0;i<feuerOrte.Length;i++){
        var d=p-feuerOrte[i];float t=r+feuerWeiten[i]+.1f;
        if(d.sqrMagnitude<t*t)return true;
     }
     return false;
  }
 // Erweiterung ausschließlich für die Spielerbewegung (wasser=true).
 // Aus dem Bestandsgebiet führt vorerst nur der Ostkorridor hinaus.
 static readonly Vector2[] OstAusgang={new Vector2(128,92),new Vector2(136,100),new Vector2(142.5f,104.5f),new Vector2(147.5f,108.5f),new Vector2(148.5f,108.5f),new Vector2(149.5f,109.5f),new Vector2(168.5f,109),new Vector2(187.5f,105),new Vector2(191.5f,101),new Vector2(195.5f,96),new Vector2(203,95),new Vector2(205,93),new Vector2(209,93)};
 internal static bool AmOstAusgang(Vector2 p,float radius){
   for(int i=1;i<OstAusgang.Length;i++){
     var a=OstAusgang[i-1];var d=OstAusgang[i]-a;
     float t=Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
     if((p-(a+d*t)).sqrMagnitude<radius*radius)return true;
   }
   return false;
 }
 bool SiedlungFrei(Vector2 p,float r){
   if(Bruch&&!StauVorort.Baufrei(p,r))return false;
   if(siedlungsbauten!=null)foreach(var b in siedlungsbauten){
     float x=p.x-b.x,y=p.y-b.z;
     if(b.art==5){float t=r+.22f;if((x-1.10f)*(x-1.10f)+y*y<t*t||(x+1.10f)*(x+1.10f)+y*y<t*t)return false;continue;}
     if(b.art==0&&r<=.45f){
       // A pedestrian can pass through the real front opening; wider wagons
       // retain the established conservative circular clearance below.
       bool Wand(float ax,float ay,float bx,float by){Vector2 a=new Vector2(ax,ay),d=new Vector2(bx-ax,by-ay),q=new Vector2(x,y)-a;float l=d.sqrMagnitude,t=l>0?Mathf.Clamp01(Vector2.Dot(q,d)/l):0;return (q-d*t).sqrMagnitude<(r+.055f)*(r+.055f);}
       if(Wand(-.65f,-.60f,-.65f,.60f)||Wand(.65f,-.60f,.65f,.60f)||Wand(-.65f,-.60f,.65f,-.60f)||Wand(-.65f,.60f,-.46f,.60f)||Wand(.46f,.60f,.65f,.60f))return false;
       continue;
     }
     if((b.art==6||b.art==7)&&r<=.45f){
       bool Wand(float ax,float ay,float bx,float by){Vector2 a=new Vector2(ax,ay),d=new Vector2(bx-ax,by-ay),q=new Vector2(x,y)-a;float l=d.sqrMagnitude,t=l>0?Mathf.Clamp01(Vector2.Dot(q,d)/l):0;return (q-d*t).sqrMagnitude<(r+.055f)*(r+.055f);}
       float wx=b.art==7?2f:2.1f,wz=b.art==7?2.1f:2.2f;
       if(Wand(-wx,-wz,-wx,wz)||Wand(wx,-wz,wx,wz)||Wand(-wx,-wz,wx,-wz)||Wand(-wx,wz,-.5f,wz)||Wand(.5f,wz,wx,wz))return false;
       if(b.art==7){float dx=Max(0,Abs(x-2.33f)-.21f),dz=Max(0,Abs(y+.65f)-.68f);if(dx*dx+dz*dz<r*r)return false;
         if(y>=2.18f-r&&y<=4.42f+r&&(Abs(x-.59f)<r+.06f||Abs(x+.59f)<r+.06f))return false;
       }
       continue;
     }
     float grenze=r+Siedlungen.BauRadius(b.art);if(x*x+y*y<grenze*grenze)return false;
   }
   return true;
 }
 // Nur für das Übersteigen: Boden ohne liegende Stämme und Schutt beurteilen.
 [NonSerialized]internal bool ohneStamm;
 bool StammFrei(Vector2 p,float r){if(ohneStamm)return true;if(wegstaemme!=null)foreach(var x in wegstaemme)if(x!=null&&x.aktiv&&Fahrt.StammSperrt(x,p,r))return false;
   if(baumbrueche!=null)foreach(var x in baumbrueche)if(x!=null&&x.sperrt&&x.gebiet==id&&(p-x.ort).sqrMagnitude<64&&Fahrt.StammAbstand(p,x.ort,x.spitze)<.16f+r)return false;
   if(hausbau!=null&&Bruch)foreach(var h in hausbau)if((p-Fahrt.HausOrt[h.haus]).sqrMagnitude<49)for(int t=0;t<4;t++)if(h.sperrt[t]){Fahrt.Schuttlinie(h.haus,t,out var a,out var b);if(Fahrt.StammAbstand(p,a,b)<.42f+r)return false;}
   return true;}
 bool WeltFrei(Vector2 p,float r,bool offen){
   if(weltmodell==null||!Bruch||!StammFrei(p,r))return false;
   bool aussen=p.x>208||p.x< -208||p.y>176||p.y< -240;
   if(!aussen&&!(AmOstAusgang(p,3.5f-r)||strasse!=null&&strasse.Fahrbahn(p,r)))return false;
   // Das Geländemodell ist teuer und kommt erst dran, wenn der Punkt überhaupt draußen liegen kann.
   if(!weltmodell.Ort(p.x,p.y).Gueltig)return false;
   if(!offen&&Tor(p,r)||!SiedlungFrei(p,r))return false;
   // Innerhalb des belegten Freiraumrasters bleiben dessen echten Hindernisse wirksam.
   if(feld.Enthaelt(p)&&feld.Luft(p)<r+.011f)return false;
   if(Hindernis(p,r))return false;
   return true;
 }
 // Nur ein explizit geprüftes Stück der gebauten Trasse; dies ist keine
 // allgemeine NPC-Freigabe und sagt nichts über Tragfähigkeit oder Wasser.
 public bool WagenStrassenGeometrie(Vector2 p,float r,bool offen){
   if(!StammFrei(p,r)||!Bruch||strasse==null||!strasse.Fahrbahn(p,r)||!offen&&Tor(p,r)||!SiedlungFrei(p,r))return false;
   if(feld.Enthaelt(p)&&feld.Luft(p)<r+.011f)return false;
   if(Hindernis(p,r))return false;
   return WagenGeometrie!=null&&WagenGeometrie(p,r);
 }
 // Im tiefen Wehrbecken entfällt nur die zusätzliche Wegreserve. Körperradius
 // und Freiraum bleiben erhalten. Am Übergang zum flachen Ufer die Reserve
 // stetig ändern, damit ein kleiner Seitenschritt die Figur nicht versetzt.
 float BewegungsBreite(Vector2 p,float r,bool wasser){
   float b=Breite(p,wasser);
   if(!Bruch||!wasser||r>.36f)return b;
   float rand=Wasserreise.Rand(p);
   if(rand<=0f)return b;
   float zugabe=Clamp(Wasserreise.Tiefe(this,p)-1.08f,0f,.135f-.011f);
   return Max(b,rand+zugabe);
 }
 // Dieselbe Regel als Ja/Nein-Frage: BewegungsBreite(p,r,wasser)>=soll.
 bool BewegungReicht(Vector2 p,float r,bool wasser,float soll){
   if(BreiteReicht(p,wasser,soll))return true;
   if(!Bruch||!wasser||r>.36f)return false;
   float rand=Wasserreise.Rand(p);
   if(rand<=0f)return false;
   float zugabe=Clamp(Wasserreise.Tiefe(this,p)-1.08f,0f,.135f-.011f);
   return rand+zugabe>=soll;
 }
 public bool Frei(Vector2 p,float r,bool offen,bool wasser=false,bool wege=false){
   if(karst!=null&&karst.Drin(p))return karst.Frei(p,r);
   if(!StammFrei(p,r))return false;
   if(hochwasser&&Abs(p.x)<2.7f&&p.y>12.5f-r&&p.y<21.7f+r)return false;
   if(wasser&&WeltFrei(p,r,offen))return true;
   if(id==0)for(int j=10;j<13;j++){
      var d=shrines[j].P-p;float grenze=.507f+r;
      if(d.sqrMagnitude<grenze*grenze)return false;
   }
   if(Meer&&freieNetze<7)for(int j=0;j<3;j++){
      if((freieNetze&(1<<j))!=0)continue;
      var a=shrines[10+j];
      float x=Max(0,Abs(a.x-p.x)-.506f),z=Max(0,Abs(a.z-p.y)-.456f);
      if(x*x+z*z<r*r)return false;
   }
   bool feuer=FeuerBegehbar(p,r);
   if(!offen&&Tor(p,r)||!feuer&&feld.Luft(p)<r+.011f||!BewegungReicht(p,r,wasser,r+.135f)&&!(wasser&&!wege&&InselOffen(p,r))||!SiedlungFrei(p,r))return false;
   return feuer||!Hindernis(p,r);
 }
 public Vector2 Nahe(Vector2 p,float r,bool offen,Vector2 von,int zahl=18,bool wasser=false){
   if(Frei(p,r,offen,wasser))return p;
   float a=Atan2(von.x-p.x,von.y-p.y);
   for(int i=1;i<=zahl;i++)for(int j=0;j<20;j++){
     float b=a+j*.3141593f;var q=p+new Vector2(Sin(b),Cos(b))*(.245f*i);
     if(Frei(q,r,offen,wasser))return q;
   }
   return p;
 }
 public Vector2 Gehe(Vector2 p,Vector2 schritt,float r,bool offen,bool wasser=false,bool wege=false){
   if(karst!=null&&(karst.Drin(p)||karst.Drin(p+schritt)))return karst.Gehe(this,p,schritt,r,offen,wasser);
   if(wasser&&Bruch&&weltmodell!=null&&(WeltFrei(p,r,offen)||WeltFrei(p+schritt,r,offen))){
     float laenge=schritt.magnitude;if(laenge<.000005f)return p;
     int teile=CeilToInt(laenge/.154f);var teil=schritt/teile;
     for(int j=0;j<teile;j++){
       var q=p+teil;float dh=Abs(Hoehe(q)-Hoehe(p));
       bool kollidiert=false;
       if(!feld.Enthaelt(q)){
         var origin=new Vector3(p.x,Hoehe(p)+Max(.55f,Wasserreise.Tiefe(this,p)-.3f),-p.y);var richtung=new Vector3(teil.x,0,-teil.y);
         kollidiert=Physics.SphereCast(origin,.20f,richtung.normalized,out _,teil.magnitude+.12f,1<<27,QueryTriggerInteraction.Ignore);
       }
       bool schwimmt=Wasserreise.Tiefe(this,p)>.78f&&Wasserreise.Tiefe(this,q)>.78f;
       if(!kollidiert&&(schwimmt||dh<=teil.magnitude*.9f+.015f)&&Frei(q,r,offen,true))p=q;
     }
     return p;
   }
   float d=schritt.magnitude;if(d<.000005f)return p;
   int n=CeilToInt(d/.154f);schritt/=n;
   for(int i=0;i<n;i++){
     var q=p+schritt;
     if(!offen&&Tor(q,r))q.y=Bruch&&p.y< -23.5f?-25-r-.001f:(Bruch?-22:Meer?-14.5f:8)+r+.001f;
     bool feuer=FeuerBegehbar(q,r);
     if(!feuer)foreach(var s in obstacles){
       float x=q.x-s.x,t=r+s.r+.001f;if(Abs(x)>t)continue;
       float y=q.y-s.z,u=x*x+y*y;if(u>=t*t)continue;
       q=s.P+(u<.000001f?Vector2.right:new Vector2(x,y)/Sqrt(u))*t;
     }
     if(!feuer)q=feld.Streife(q,r+.012f);
     float rest=BewegungsBreite(q,r,wasser)-r-.137f;
     if(rest<0&&!(wasser&&!wege&&InselOffen(q,r-.001f))){
       Vector2 dx=Vector2.right*.02f,dy=Vector2.up*.02f;
       var normal=new Vector2(BewegungsBreite(q+dx,r,wasser)-BewegungsBreite(q-dx,r,wasser),
                              BewegungsBreite(q+dy,r,wasser)-BewegungsBreite(q-dy,r,wasser));
       q-=normal.normalized*rest;
     }
     if(Frei(q,r-.001f,offen,wasser,wege))p=q;
     else if(Frei(new Vector2(q.x,p.y),r,offen,wasser,wege))p.x=q.x;
     else if(Frei(new Vector2(p.x,q.y),r,offen,wasser,wege))p.y=q.y;
   }
   return p;
 }
 public bool Direkt(Vector2 a,Vector2 b,float r,bool offen){
   Vector2 k=b-a;int n=Max(1,CeilToInt(k.magnitude/.146f));
   for(int i=1;i<=n;i++)if(!Frei(a+k*(i/(float)n),r,offen))return false;
   return true;
 }
}
// The same walkable set is used for map routes, steering around
// pillars and manual movement. One scratch heap per loaded world.
public sealed class Wege {
 const float Raster=.441f;
 readonly Gebiet g;
 readonly int nx,ny;
 readonly float[] abstand;
 readonly int[] gesehen,erledigt,vorher;
 readonly byte[] frei;
 public int stand; // zählt mit, sobald sich der Freiraum ändert
 public void Erneuern(){stand++;Array.Clear(frei,0,frei.Length);}
 int serie;
 struct Feld {public int nr;public float f;}
 readonly List<Feld> heap=new List<Feld>(256);
 readonly List<Vector2> pfad=new List<Vector2>(120);
 // Zweites Suchraster für Aufträge über mehrere Bilder; die geprüften Rasterpunkte bleiben gemeinsam.
 public Wege(Gebiet g,Wege teil):this(g){if(teil!=null&&teil.frei.Length==frei.Length)frei=teil.frei;}
 public Wege(Gebiet g){
   this.g=g;
   nx=CeilToInt((g.max.x-g.min.x)/Raster)+3;
   ny=CeilToInt((g.max.y-g.min.y)/Raster)+3;
   int n=nx*ny;
   gesehen=new int[n];erledigt=new int[n];vorher=new int[n];
   abstand=new float[n];frei=new byte[n];
 }
 int Ix(Vector2 a)=>Clamp(RoundToInt((a.y-g.min.y)/Raster)+1,0,ny-1)*nx+Clamp(RoundToInt((a.x-g.min.x)/Raster)+1,0,nx-1);
 Vector2 P(int i)=>g.min+new Vector2(i%nx-1,i/nx-1)*Raster;
 void Ein(int k,int vor,float weg,float f){
   if(erledigt[k]==serie||gesehen[k]==serie&&abstand[k]<=weg)return;
   abstand[k]=weg;vorher[k]=vor;gesehen[k]=serie;
   int i=heap.Count;heap.Add(default);
   while(i>0){
     int q=(i-1)/2;
     if(heap[q].f<=f)break;
     heap[i]=heap[q];i=q;
   }
   heap[i]=new Feld{nr=k,f=f};
 }
 int Aus(){
   int i=heap[0].nr,n=heap.Count-1;
   var e=heap[n];heap.RemoveAt(n);
   if(n==0)return i;
   int pos=0;
   while(pos*2+1<n){
      int a=pos*2+1;
      if(a+1<n&&heap[a+1].f<heap[a].f)a++;
      if(heap[a].f>=e.f)break;
      heap[pos]=heap[a];pos=a;
   }
   heap[pos]=e;
   return i;
 }
 bool Geht(int i,bool offen){
   if(frei[i]==0){
     kosten++;
     var p=P(i);
     frei[i]=(byte)(!g.Frei(p,.389f,true)?1:g.Tor(p,.389f)?2:3);
   }
   return frei[i]>=(offen?2:3);
 }
 // Route for a cart-sized body. Uses its own clearance cache and does not
 // reuse the narrower pedestrian cache.
 public bool FindeBreit(Vector2 a,Vector2 ziel,bool offen,float radius,List<Vector2> route,Func<Vector2,bool> zusatz=null,Fussnetz netz=null){
   gefunden=false;foreach(int _ in FindeBreitTeile(a,ziel,offen,radius,route,zusatz,netz)){}return gefunden;
 }
 // Dieselbe Suche in Stücken; gefunden gilt nach dem letzten Stück. Wer sie über mehrere Bilder zieht,
 // braucht eine eigene Wegsuche, weil sich alle Aufrufe derselben Instanz den Arbeitsspeicher teilen.
 public bool gefunden;
 // Rechenaufwand, gezählt in geprüften Punkten: hängt nur vom Weg ab, nicht vom Rechner.
 public int kosten;
 // Gemerkte Rasterpunkte und Kanten für Fußwege: Im selben Dorf werden immer wieder dieselben Stellen gefragt.
 // Wer es benutzt, gibt in zusatz nur noch einen gewölbten Bereich an (Streifen um die Luftlinie); frei sind Hindernisse, die nicht wandern.
 public sealed class Fussnetz {
  public byte[] punkt,bekannt,kante;public Func<Vector2,bool> frei;public bool ungewiss; // ungewiss: gerade nicht geladen, nicht merken
  public void Leeren(){if(punkt==null)return;Array.Clear(punkt,0,punkt.Length);Array.Clear(bekannt,0,bekannt.Length);Array.Clear(kante,0,kante.Length);}
 }
 public IEnumerable<int> FindeBreitTeile(Vector2 a,Vector2 ziel,bool offen,float radius,List<Vector2> route,Func<Vector2,bool> zusatz=null,Fussnetz netz=null){
   gefunden=false;int stueck=0;route.Clear();heap.Clear();pfad.Clear();serie++;byte[] cache=null;
   if(netz==null)cache=new byte[frei.Length];else if(netz.punkt==null||netz.punkt.Length!=frei.Length){netz.punkt=new byte[frei.Length];netz.bekannt=new byte[frei.Length];netz.kante=new byte[frei.Length];}
   bool GehtBreit(int i){
     if(netz!=null){
       var p=P(i);if(zusatz!=null&&!zusatz(p))return false;byte b=netz.punkt[i];
       if(b==0){kosten+=2;netz.ungewiss=false;b=(byte)(!g.Frei(p,radius,true)||!netz.frei(p)?1:g.Tor(p,radius)?2:3);if(!netz.ungewiss)netz.punkt[i]=b;}
       return b>=(offen?2:3);
     }
     if(cache[i]==0){var q=P(i);cache[i]=(byte)(!g.Frei(q,radius,true)||(zusatz!=null&&!zusatz(q))?1:g.Tor(q,radius)?2:3);}
     return cache[i]>=(offen?2:3);
   }
   bool DirektBreit(Vector2 x,Vector2 y){
     Vector2 weit=y-x;int n=Max(1,CeilToInt(weit.magnitude/.146f));for(int i=1;i<=n;i++){kosten++;if(!g.Frei(x+weit*(i/(float)n),radius,offen))return false;}
     if(zusatz==null&&netz==null)return true;n=Max(1,CeilToInt(Vector2.Distance(x,y)/.15f));
     for(int i=0;i<=n;i++){kosten++;var p=Vector2.Lerp(x,y,i/(float)n);if(zusatz!=null&&!zusatz(p)||netz!=null&&!netz.frei(p))return false;}
     return true;
   }
   // Kante zwischen zwei Nachbarn; beide liegen im erlaubten Bereich, also auch alles dazwischen.
   bool KanteFrei(int i,Vector2 q,Vector2 v,int x,int y){
     if(netz==null)return DirektBreit(q,v);int r=(y+1)*3+x+1;byte bit=(byte)(1<<(r>4?r-1:r));if((netz.bekannt[i]&bit)!=0)return (netz.kante[i]&bit)!=0;
     var streifen=zusatz;zusatz=null;netz.ungewiss=false;bool ok=DirektBreit(q,v);zusatz=streifen;if(!netz.ungewiss){netz.bekannt[i]|=bit;if(ok)netz.kante[i]|=bit;}return ok;
   }
   if(!g.Frei(a,radius,offen)||!g.Frei(ziel,radius,offen)||(zusatz!=null&&(!zusatz(a)||!zusatz(ziel))))yield break;
   if(DirektBreit(a,ziel)){route.Add(ziel);gefunden=true;yield break;}
   int start=Ix(a),sx=start%nx,sy=start/nx;
   for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++){
     int xx=sx+x,yy=sy+y;if(xx<0||yy<0||xx>=nx||yy>=ny)continue;
     int i=yy*nx+xx;if(!GehtBreit(i))continue;
     var q=P(i);float d=Vector2.Distance(q,a);
     if(!DirektBreit(a,q))continue;Ein(i,-1,d,d+Vector2.Distance(q,ziel));
   }
   while(heap.Count>0){
     int i=Aus();if(erledigt[i]==serie)continue;erledigt[i]=serie;var q=P(i);kosten++;if((++stueck&3)==0)yield return stueck;
     if((q-ziel).sqrMagnitude<2.1f&&DirektBreit(q,ziel)){
       pfad.Add(ziel);for(int k=i;k>=0;k=vorher[k])pfad.Add(P(k));
       Vector2 von=a;for(int k=pfad.Count-1;k>=0;){
         int j=0,seit=kosten;while(j<k&&!DirektBreit(von,pfad[j])){j++;if(kosten-seit>150){seit=kosten;yield return stueck;}}
         von=pfad[j];route.Add(von);k=j-1;
       }
       gefunden=true;yield break;
     }
     int cx=i%nx,cy=i/nx;
     for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
       if(x==0&&y==0)continue;int xx=cx+x,yy=cy+y;
       if(xx<0||yy<0||xx>=nx||yy>=ny)continue;
       int k=yy*nx+xx;if(erledigt[k]==serie||!GehtBreit(k))continue;
       if(x*y!=0&&(!GehtBreit(i+x)||!GehtBreit(i+y*nx)))continue;
       // Erst der billige Vergleich, dann die teure Prüfung der Strecke: gleiches Ergebnis, ein Bruchteil der Zeit.
       var v=P(k);float d=abstand[i]+((x*y)!=0?1.414214f:1)*Raster;
       if(gesehen[k]==serie&&abstand[k]<=d||!KanteFrei(i,q,v,x,y))continue;Ein(k,i,d,d+Vector2.Distance(v,ziel));
     }
   }
 }
 public bool Finde(Vector2 a,Vector2 ziel,bool offen,List<Vector2> route){
   gefunden=false;foreach(int _ in FindeTeile(a,ziel,offen,route)){}return gefunden;
 }
 public IEnumerable<int> FindeTeile(Vector2 a,Vector2 ziel,bool offen,List<Vector2> route){
   gefunden=false;int stueck=0;route.Clear();heap.Clear();pfad.Clear();serie++;
   // Wie g.Direkt, zählt aber die geprüften Punkte.
   bool Gerade(Vector2 x,Vector2 y,float r){Vector2 w=y-x;int n=Max(1,CeilToInt(w.magnitude/.146f));for(int i=1;i<=n;i++){kosten++;if(!g.Frei(x+w*(i/(float)n),r,offen))return false;}return true;}
   var wunsch=ziel;ziel=g.Nahe(ziel,.377f,offen,a,22);kosten+=1+Min(440,20*CeilToInt((ziel-wunsch).magnitude/.245f));
   if(!g.Frei(ziel,.353f,offen))yield break;
   if(Gerade(a,ziel,.353f)){route.Add(ziel);gefunden=true;yield break;}
   int start=Ix(a);
   for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){
     int i=start+y*nx+x;
     if(i<0||i>=frei.Length||!Geht(i,offen))continue;
     var p=P(i);var d=Vector2.Distance(p,a);
     if(!Gerade(a,p,.345f))continue;
     Ein(i,-1,d,d+Vector2.Distance(p,ziel));
   }
   while(heap.Count>0){
     int i=Aus();
     if(erledigt[i]==serie)continue;
     erledigt[i]=serie;kosten++;if((++stueck&7)==0)yield return stueck;
     var p=P(i);
     if((p-ziel).sqrMagnitude<2.1f&&Gerade(p,ziel,.353f)){
       pfad.Add(ziel);
       for(int k=i;k>=0;k=vorher[k])pfad.Add(P(k));
       Vector2 q=a;
       for(int k=pfad.Count-1;k>=0;){
         int j=0,seit=kosten;
         while(j<k&&!Gerade(q,pfad[j],.358f)){j++;if(kosten-seit>150){seit=kosten;yield return stueck;}}
         q=pfad[j];route.Add(q);k=j-1;yield return stueck;
       }
       gefunden=true;yield break;
     }
     for(int y=-1;y<2;y++)for(int x=-1;x<2;x++){
       if(x==0&&y==0)continue;
       int k=i+x+y*nx;
       if(k<0||k>=frei.Length||erledigt[k]==serie||!Geht(k,offen))continue;
       float d=abstand[i]+((x*y)!=0?1.414214f:1)*Raster;
       if(gesehen[k]==serie&&abstand[k]<=d)continue;
       if(x*y!=0&&!Geht(i+x,offen)&&!Geht(i+y*nx,offen))continue;
       Ein(k,i,d,d+Vector2.Distance(P(k),ziel));
     }
   }
 }
}
}
