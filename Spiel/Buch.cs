using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Fahrt {
 // Gewählte Tasten für Hinweistexte; Ablauf.BelSpiegeln setzt sie, Voreinstellung = bisherige Tasten.
 bool vesperErzaehlt;
 public static string TasteAnsprechen="E",TasteRueckkehr="R",TasteInventar="I",TasteKarte="M",TasteLangsam="Alt links";
 public readonly struct Ziel {
   public readonly Vector2 p;
   public readonly string name,titel,hinweis;
   public Ziel(Gebiet.Punkt q,string titel,string hinweis,string name=null){
      p=q.P;this.titel=titel;this.hinweis=hinweis;this.name=name??(q is Gebiet.Ort o?o.name:q is Gebiet.Stelle t?t.name:titel);
   }
   public Ziel(Vector2 p,string titel,string hinweis,string name=null){
      this.p=p;this.titel=titel;this.hinweis=hinweis;this.name=name??titel;
   }
 }
 public Erinnerung e=>k.erinnerung;
 public int KartenZiel=>e.verfolge;
 public Gebiet.Stelle Spur(int nr){
   if(nr==3)return g.shrines[8];
   if(nr>=0&&nr<3&&g.Bruch)return e.geloest[nr]?null:g.shrines[9+nr];
   if(nr<0||nr>2||e.geloest[nr]||e.preis>=0)return null;
   if(nr==2&&!g.Meer&&!Offen)return null;
   if(nr==1){
     Gebiet.Stelle q=null;float d=float.PositiveInfinity;
     for(int i=10;i<=12;i++)if(!k.offen[i]){
       var t=g.shrines[i];float f=Vector2.Distance(p.ort,t.P);
       if(f<d){q=t;d=f;}
     }
     return q;
   }
   return g.shrines[nr==2?13:9];
 }
 string VesperWeg(){var z=Wegweiser(true);return z.hinweis+ErsterAbzweig(z.p);}
 public Ziel Wegweiser(bool haupt=false){
   var orte=g.zones;var stellen=g.shrines;
   float Dist(int i)=>Vector2.Distance(p.ort,orte[i].P);
   if(probe){
     if(k.tot[0])return new Ziel(k.beute.Count>0?k.beute[0].ort:orte[2].P,"Die Goldschere ist gefallen",
          k.beute.Count>0?TasteAnsprechen+"   Beute nehmen     "+TasteInventar+"   Inventar":TasteRueckkehr+"   Neues Duell    Esc   Hauptmenü","Zollkai");
     return new Ziel(k.gegner[0].ort,"Kampfprobe","Besiege die Goldschere. "+TasteRueckkehr+" setzt die Probe zurück.","Goldschere");
   }
   if(g.Muehle)return MuehleZiel();
   if(g.Bruch){
     if(k.gewonnen)return new Ziel(stellen[7],"Glockenbruch befriedet","Mit "+TasteRueckkehr+" zurück zur Wacht. Die Flutglocke startet die nächste Jagd.");
     if(!k.offen[5]&&Daheim)return new Ziel(stellen[5],"In der Schmiedewacht","Geh zur Jägertasche und drücke "+TasteAnsprechen+". Oder wähle "+TasteKarte+" und dann Hinlaufen.");
     if(!haupt&&e.verfolge>=0&&e.verfolge<3&&!e.geloest[e.verfolge])return AuftragZiel(e.verfolge);
     if(!haupt&&AuftragsbuchZiel() is Ziel eigen)return eigen;
     if(Offen)return new Ziel(orte[6],"Der Kronenhirsch","Folge dem Pilgerstieg im Norden bis zur Glockenwarte.");
     int boss=k.tot[0]?1:k.tot[1]?0:Dist(4)<Dist(2)?1:0;
     return new Ziel(orte[boss==0?2:4],"Jagd im Bruch    ·    "+k.Schluessel+" / 2",
       k.Schluessel==0?"Glutpanzer im Westen und Nebelflügel im Osten öffnen den Nordpass.":boss==0?"Besiege den Glutpanzer im roten Kessel.":"Besiege den Nebelflügel am Sturmweiher.",g.bosses[boss].name);
   }
   if(!haupt&&e.verfolge>=0&&e.preis<0){
     var q=Spur(e.verfolge);
     if(q!=null){
       if(e.verfolge==3)return new Ziel(q,g.Meer?"Alle an Bord":"Der Junge vor der Tür",g.Meer?"Sprich mit Pip am Fährhaus.":"Sprich mit Vesper und wähle ein Amulett.");
       var r=buch.records[e.verfolge];
       return new Ziel(q,r.name+(e.verfolge==1?"   ·   "+e.samen+" / 3":""),r.lead);
     }
   }
   if(!k.offen[5]&&Daheim)return new Ziel(stellen[5],g.Meer?"Am Kai gestrandet":"Ein altes Versprechen",
     g.Meer?"Öffne das Treibgut mit "+TasteAnsprechen+".":"Öffne das Vermächtnis mit "+TasteAnsprechen+".");
   if(g.Meer){
     if(k.gewonnen){
       if(k.Schluessel<2)return new Ziel(orte[k.tot[0]?4:2],"Licht über dem Hafen","Ein Hafenwächter lebt noch. Du kannst ihn herausfordern.");
       return new Ziel(stellen[7],"Licht über dem Hafen","Kehre mit "+TasteRueckkehr+" zum Gezeitenrad zurück.");
     }
     if(Offen){
       int nr=k.tot[0]?1:0;
       if(k.Schluessel==1&&Dist(g.bosses[nr].zone)<16)
          return new Ziel(orte[g.bosses[nr].zone],"Zweiter Schlüssel","Besiege auch "+(nr==1?"Nerissa":"die Goldschere")+" für die Schatzkammer.");
       bool nah=p.ort.x>10&&p.ort.y<=-10;
       return new Ziel(orte[nah?6:5],"Der gebrochene Strahl",nah?"Besiege den Wyrm im Prismendom.":"Durchquere die Schleuse in den Glasgärten.");
     }
     int n=Dist(4)<Dist(2)||k.blick==1?1:0;
     int idx=Daheim||Dist(n*2+1)<10&&Dist(n*2+2)>23?1:2;
     return new Ziel(orte[n*2+idx],"Ein Schlüssel genügt","Besiege die Goldschere oder Nerissa. Zwei Schlüssel öffnen den Tresor.");
   }
   if(k.gewonnen)return new Ziel(Daheim?stellen[7]:(Gebiet.Punkt)g.altar,"Die letzte Glocke","Kehre mit "+TasteRueckkehr+" zum Schrein der Flut zurück.","Neue Flut");
   if(Offen){
      bool tor=p.ort.y>7.93f&&Abs(p.ort.x)<10;
      return new Ziel(tor?stellen[2]:(Gebiet.Punkt)orte[6],"Das Herz der Finsternis",tor?"Durchquere das geöffnete Sternentor.":"Besiege den hohlen Abt in der Apsis.");
   }
   int j=k.Schluessel>0?(k.tot[0]?1:0):p.ort.x>5?1:p.ort.x<-5?0:k.blick;
   int t=2+2*j;
   var z=Dist(t-1)<8.88f||Dist(t)<16?orte[t]:p.ort.x*(j>0?1:-1)<-8?orte[0]:orte[t-1];
   return new Ziel(z,"Die beiden Siegel   ·   "+k.Schluessel+" / 2",(j==1?"Salzbraut im Osten":"Wandelnder Ofen im Westen")+(k.Schluessel==0?"   ·   Reihenfolge frei":""));
 }
 public bool Trank(){
   if(p.hp<=0||p.trankzeit>0)return false;
   if(p.traenke<=0)return Sage("Fläschchen leer. Kehre zum "+(g.Meer?"Brunnen":"Quellkelch")+" zurück.");
   if(p.hp>=fx.hp)return Sage("Dein Leben ist bereits voll.");
   p.trankzeit=1.58f;p.traenke--;Heile(fx.hp*.465f);Anstoss("potion",p.ort,0xed465a);geaendert=true;Herkunftsweg.BeiTrank(this);return true;
 }
 public void Heile(float n){
   if(p.hp<=0)return;
   n=Min(n,fx.hp-p.hp);p.hp+=n;
   if(n>5)Anstoss("zahl",p.ort,0x78edc6,text:"+"+RoundToInt(n),hoehe:2.41f);
 }
 public void Fokus(float n)=>p.fokus=Min(fx.fokus,p.fokus+n);
 public bool Heim(){
   if(probe){Duell();return true;}
   if(k.gefahr>0)return Sage("Löse dich vor der Rückkehr aus dem Kampf.");
   var sperre=HeimSperre();if(sperre!=null)return Sage(sperre);
   if(HerbergeAlsHeim?(p.ort-Heimziel()).sqrMagnitude<9:Daheim)return Sage("Du bist bereits in der Zuflucht.");
   if(k.heimkehr>0){k.heimkehr=0;return true;}
   Stopp();k.heimkehr=1.68f;Anstoss("channel",p.ort,0xe6b77b,r:1.42f);return true;
 }
 public const int ErstesTeil=1000;
 public int Nah(){
   float d=2.66f;int id=-1;
   if(!probe)foreach(var a in g.shrines){
     if(a.id==2&&Offen||k.offen[a.id])continue;
     float f=Vector2.Distance(p.ort,a.P);if(f<d){d=f;id=a.id;}
   }
   foreach(var q in k.beute){
     float f=Vector2.Distance(p.ort,q.ort);
     if(f<2.441f&&f-.33f<d){id=ErstesTeil+q.teil.id;d=f-.33f;}
   }
   return id;
 }
 public Lose Teil(int id){foreach(var q in k.beute)if(q.teil.id==id-ErstesTeil)return q;return null;}
 public bool Interaktion(int id=-1){
   if(p.hp<=0||k.sturzAktiv)return false;
   if(id<0&&TierAktion(true))return true;
   if(id<0)id=Nah();
   if(ErinnerungHandeln(id))return true;
   if(Herkunftsweg.Interagiere(this,id))return true;
   if(id>=ErstesTeil)return Nehme(Teil(id));
   if(id<0&&(MuehleEingangTat()||AusbilderTat()))return true;
   if(id<0&&FundortUntersuchen())return true;
   if(id<0&&TierVorrang&&TierAktion())return true;
   if(id<0&&(KraeuterErnte()||TierAktion()||DorfAnsprechen()||TierVersorgen()))return true;
   if(id<0||id>=g.shrines.Length||probe)return Sage("Geh näher an ein Leuchten heran.");
   var t=g.shrines[id];var q=t.P;
   if(Vector2.Distance(p.ort,q)>2.695f)return Sage("Geh näher heran.");
   if(k.offen[id])return false;
   if(g.Muehle&&id!=1)return MuehleTat(id);
   // The demo uses the existing map, inventory and upgrade currency.
   // Keep the monastery puzzles out of its field interactions.
   if(g.Bruch){
      if(id==8){
         VesperGespraeche++;
         if(AuftragVesper()||KraeuterVesper())return true;
         geselle.bis=k.zeit+5;geselle.sperre=geselle.bis;
         // Wegweiser und Herkunftsgeschichte wechseln sich ab: beide zusammen würden die Sprechblase unlesbar klein stauchen.
         string erzaehlung=Herkunft.Herkunftsgeschichte(s.herkunft);
         geselle.text=Herkunft.Ansprache(s.art,s.herkunft,s.stil)+(vesperErzaehlt&&erzaehlung.Length>0?erzaehlung:VesperWeg());
         vesperErzaehlt=!vesperErzaehlt;
         geselle.art="point";geselle.start=k.zeit;return true;
      }
      if(id==7&&!k.gewonnen)return Sage("Die Flutglocke erwacht nach dem Sieg über den Kronenhirsch.");
      if(id>=22)return Heim();
      if(id>=9&&id<=11)return Auftrag(id-9);
      if(id>=12&&id<=21){
         k.offen[id]=true;s.splitter+=3;Anstoss("scrap",q,id:3);geaendert=true;return true;
      }
   }
   if(g.Meer&&id==14){
     if(k.Schluessel<2)return Sage("Der Ratstresor braucht beide Schlüssel.");
     k.offen[14]=true;
     Fall(q,4,4,s.hero,radius:1.42f);Fall(q,0,4,s.hero,radius:1.93f);
     s.splitter+=25;AuftragEP();Anstoss("chest",q,id:id);
   }else if(id>=8){
     if(id>=10&&id<=12){
       k.offen[id]=true;g.Fangnetze(k.offen);e.samen++;Heile(fx.hp*.2f);Fokus(17);Frostkreis(q,1.66f,4.85f,false);
       Anstoss("petal",q,0x5ce6cc,id);
       if(e.samen==3)Erfuellt(1);else e.verfolge=1;
     }else{
       if(k.gefahr>0)return Sage("Hier lässt sich erst nach dem Kampf verweilen.");
       if(id==13&&!g.Meer&&!Offen)return false;
       if(id==8){e.besuche=Min(9999,e.besuche+1);e.erkannt=Bits();geselle.sperre=k.zeit+5;geselle.bis=0;}
       Stopp();p.unterwegs=false;k.heimkehr=0;Anstoss("menu",q,id:id,text:id==8?"gast":id==9?"ton":"kompass");
     }
   }else if(id>=3&&id<=5){
     if(id!=5)foreach(var m in k.gegner)
       if(m.zone==id+4&&m.elite&&m.hp>0)return Sage("Besiege zuerst den Wächter der Truhe.");
     k.offen[id]=true;
     if(id==5){Fall(p.ort,1,2,s.hero,radius:.849f);Fall(p.ort,3,1,s.hero,radius:1);s.splitter+=6;}
     else{Fall(q,id==3?0:4,4,id==3?0:2,radius:1.53f);Fall(q,rank:3,radius:1.57f);s.splitter+=11;Erfahrung(Stufentempo.Truhe);}
     Anstoss("chest",q,id:id);
   }else if(id==1){
     Werte(true);p.traenke=3;Array.Clear(p.cd,0,7);Anstoss("well",q);
   }else if(id==7&&!k.gewonnen)return Sage(g.Meer?"Das Rad dreht sich erst nach dem Fall des Glaswyrms.":"Der Schrein erwacht, wenn der Abt fällt.");
   else Anstoss("menu",q,id:id,text:id==0?"schmiede":id==2?"karte":id==6?"runen":"flut");
   geaendert=true;return true;
 }
 partial void Frostkreis(Vector2 punkt,float kraft,float r,bool heilen);
 void Erfuellt(int i){
    if(e.geloest[i])return;
    e.geloest[i]=true;k.offen[buch.records[i].id]=true;
    if(e.Anzahl==3)e.verfolge=3;else if(e.verfolge==i)e.verfolge=-1;
    Werte();s.splitter+=7;AuftragEP();Anstoss("memory",p.ort,i==0?0xf49c42:i==1?0x43fceb:0xa36eff,i);
 }
 bool AmOrt(int i)=>!probe&&k.gefahr<=0&&p.hp>0&&Vector2.Distance(p.ort,g.shrines[i].P)<=2.7f;
 public static readonly int[] gewicht={2,3,5};
 public int Last{get{int n=0;foreach(int i in e.folge)n+=gewicht[i];return n;}}
 public string Ton(int i){
    if(i<0||i>2||!AmOrt(9)||e.geloest[0])return "";
    geaendert=true;
    if(g.Meer){
       int n=e.runde+2,z=e.Melodie[0];
       if(e.folge.Count>=n)e.folge.Clear();
       e.folge.Add(i);
       if(Last>z||Last==z&&e.folge.Count<n||Last<z&&e.folge.Count==n)return "miss";
       if(Last!=z)return "tone";
    }else{
       if(e.Melodie[e.folge.Count]!=i){e.folge.Clear();return "miss";}
       e.folge.Add(i);if(e.folge.Count<e.Melodie.Length)return "tone";
    }
    e.runde++;e.folge.Clear();if(e.runde==2){Erfuellt(0);return "win";}
    return "again";
 }
 public static readonly Vector2Int[] spiegel={new Vector2Int(1,3),new Vector2Int(1,1),new Vector2Int(3,1)};
 public static bool Lichtweg(int[] winkel,List<Vector2> punkte=null){
    var p=new Vector2Int(-1,3);var d=Vector2Int.right;
    punkte?.Clear();punkte?.Add(new Vector2(-.55f,3));
    for(int i=0;i<23;i++){
       p+=d;int nr=Array.IndexOf(spiegel,p);
       if(nr>=0){
          int f=winkel[nr]==1?1:-1;
          d=new Vector2Int(d.y*f,d.x*f);
          punkte?.Add(p);
       }
       if(p.x==3&&p.y==4){punkte?.Add(p);return true;}
       if(p.x<0||p.x>4||p.y<0||p.y>4)break;
    }
    punkte?.Add((Vector2)p-(Vector2)d*.48f);return false;
 }
 public string Drehe(int i){
    if(i<0||i>2||!AmOrt(13)||!g.Meer&&!Offen||e.geloest[2])return "";
    geaendert=true;var a=e.ringe;
    if(g.Meer)a[i]=1-a[i];else for(int j=i;j<=Min(i+1,2);j++)a[j]=(a[j]+1)%4;
    if(g.Meer?Lichtweg(a):a[0]+a[1]+a[2]==0){Erfuellt(2);return "win";}
    return "turn";
 }
 public Fund Lohn(int i){
    if(i<0||i>2||!AmOrt(8)||e.preis>=0||e.Anzahl!=3)return null;
    var q=(g.Meer?w.maritime:w.charms)[i];var o=Wuerfle(3,4,q.set);
    o.gift=(g.Meer?7:4)+i;o.name=q.name;o.fest=true;e.preis=i;e.verfolge=-1;
    if(s.Tasche<s.TaschenKapazitaet){s.besitz.Add(o);s.gefunden[4]++;}
    else k.beute.Add(new Lose{teil=o,ort=p.ort,seit=k.zeit});
    AuftragEP();Anstoss("loot",p.ort,w.Farbe(o.rank),o.id);geaendert=true;return o;
 }
}
}