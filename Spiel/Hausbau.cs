using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Zustand der Pilgerhäuser je Bauteil (D07). Er liegt in der Chronik: Gebietswechsel, neue Fluten und Laden ändern ihn nicht.
// Bauteile: 0 rechte, 1 linke Traufwand, 2 vordere, 3 hintere Giebelwand, 4 rechte, 5 linke Dachhälfte.
[Serializable] public sealed class Hausbau {
 public int haus,holz,stein,verbrauchtHolz,verbrauchtStein;
 public float[] teil=new float[Fahrt.Bauteile],arbeit=new float[Fahrt.Bauteile];
 public bool[] bezahlt=new bool[Fahrt.Bauteile],schutt=new bool[Fahrt.Bauteile],sperrt=new bool[Fahrt.Bauteile];
 // Bauteil liegt am Boden, auch wenn sein Schutt schon geräumt ist.
 public bool[] gefallen=new bool[Fahrt.Bauteile];
 public float handwerker;public List<string> helfer=new List<string>();public Baufracht fracht=new Baufracht();
}
// Handkarren mit Baumaterial: läuft seinen festen Weg ab und wartet vor jedem Hindernis.
[Serializable] public sealed class Baufracht {public bool aktiv,wartet;public int holz,stein;public float strecke;public List<Vector2> weg=new List<Vector2>();}
public sealed partial class Chronik {public List<Hausbau> hausbau;public int bauholz,baustein;}
public partial class Fahrt {
 public const int Bauteile=6,LieferPreis=20,HandwerkerPreis=15;
 public const float RaeumDauer=3,BauDauer=7,FlickDauer=3.5f,Karrentempo=1.5f,Handwerkerzeit=60;
 public static readonly string[] Bauteilname={"rechte Wand","linke Wand","vordere Giebelwand","hintere Giebelwand","rechte Dachhälfte","linke Dachhälfte"};
 [NonSerialized] public string Baugrund="";
 [NonSerialized] int bauHaus=-1;
 public List<Hausbau> Hausbauten{get{
   var l=s.hausbau??(s.hausbau=new List<Hausbau>());
   if(l.Count!=HausAnzahl){
     l.Clear();
     for(int i=0;i<HausAnzahl;i++){
       var h=new Hausbau{haus=i};l.Add(h);
       // Alte Spielstände kennen nur eine Gesamtlast je Haus im Kapitel.
       float alt=g.Bruch&&k?.hausschaeden!=null&&i<k.hausschaeden.Length?k.hausschaeden[i]:0;
       if(float.IsNaN(alt)||alt<=0)continue;
       if(alt>=1)for(int t=0;t<Bauteile;t++){h.teil[t]=1;h.schutt[t]=h.gefallen[t]=true;}
       else if(alt>=.6f){h.teil[4]=h.teil[5]=1;h.schutt[4]=h.schutt[5]=h.gefallen[4]=h.gefallen[5]=true;for(int t=0;t<4;t++)h.teil[t]=Clamp01((alt-.6f)/.39f)*.99f;}
       else for(int t=0;t<4;t++)h.teil[t]=alt/.59f*(t==2?1:.6f);
     }
   }
   g.hausbau=l;return l;
 }}
 public Hausbau Bau(int i)=>i>=0&&i<HausAnzahl?Hausbauten[i]:null;
 // Eine Zahl für das ganze Haus: unter .6 steht das Dach, bei 1 steht nichts mehr.
 public static float Baulast(Hausbau h){
   int kaputt=0;float wand=0,summe=0,dach=0;
   for(int t=0;t<Bauteile;t++){if(h.teil[t]>=1)kaputt++;if(t<4){wand=Max(wand,h.teil[t]);summe+=h.teil[t]/4;}else dach=Max(dach,h.teil[t]);}
   return kaputt==Bauteile?1:dach>=1||wand>=1?.6f+.39f*Clamp01(summe):.59f*Max(wand,dach);
 }
 void LastSpiegeln(int i){Hausfeld()[i]=Baulast(Hausbauten[i]);geaendert=true;}
 public void HausHeilen(){s.hausbau=null;k.hausschaeden=new float[HausAnzahl];foreach(var h in Hausbauten)g.suche?.Erneuern();geaendert=true;}
 // Getroffene Wand: Seite des Einschlags. Steht sie nicht mehr, geht der Schlag durch bis zur Wand dahinter.
 int Trefferteil(Hausbau h,Vector2 punkt,Vector2 von,int ziel){
   var l=HausLokal(h.haus,punkt);
   if(ziel>0){int d=l.x>=0?4:5;if(h.teil[d]<1)return d;if(h.teil[9-d]<1)return 9-d;}
   int w=Abs(l.x)/HausHalbe.x>=Abs(l.y)/HausHalbe.y?l.x>=0?0:1:l.y>=0?2:3;
   if(h.teil[w]<1)return w;
   int gegen=w^1;if(h.teil[gegen]<1)return gegen;
   int best=-1;for(int t=0;t<Bauteile;t++)if(h.teil[t]<1&&(best<0||h.teil[t]>h.teil[best]))best=t;
   return best;
 }
 // Tragwerk: Traufwände tragen ihre Dachhälfte, die Giebel gemeinsam den First, das Dach steift die Wände aus.
 void Statik(int i,Vector2 punkt){
   var h=Hausbauten[i];bool weiter=true;
   while(weiter){
     weiter=false;
     for(int t=0;t<Bauteile;t++)if(h.teil[t]>=1&&!gemeldet(h,t)){
       Gefallen(h)[t]=h.schutt[t]=true;h.arbeit[t]=0;weiter=true;
       Anstoss("bauteil",Teilort(i,t),0x9a7c58,i,Bauteilname[t],r:t);Geraeusch(Teilort(i,t),20);
       if(t<2)h.teil[4+t]=1;
       else if(t<4){for(int d=4;d<6;d++)h.teil[d]=h.teil[5-t]>=1?1:Min(.95f,h.teil[d]+.45f);}
       else h.teil[t-4]=Min(1,h.teil[t-4]+.2f);
       SchuttSperre(h,t);
     }
     int wand=0;for(int t=0;t<4;t++)if(h.teil[t]>=1)wand++;
     if(h.teil[4]>=1&&h.teil[5]>=1&&wand>=2||wand>=3)for(int t=0;t<Bauteile;t++)if(h.teil[t]<1){h.teil[t]=1;weiter=true;}
   }
   static bool gemeldet(Hausbau h,int t)=>Gefallen(h)[t];
 }
 public static Vector2 Teilort(int i,int t){
   float x=t==0?1:t==1?-1:t==4?.5f:t==5?-.5f:0,y=t==2?1:t==3?-1:0;
   return HausOrt[i]+HausRechts(i)*(x*HausHalbe.x)+HausVorn(i)*(y*HausHalbe.y);
 }
 // Schuttkegel vor der gefallenen Wand.
 public static void Schuttlinie(int i,int t,out Vector2 a,out Vector2 b){
   var aus=t==0?HausRechts(i):t==1?-HausRechts(i):t==2?HausVorn(i):-HausVorn(i);
   var laengs=t<2?HausVorn(i)*(HausHalbe.y*.62f):HausRechts(i)*(HausHalbe.x*.62f);
   var m=Teilort(i,t)+aus*.45f;a=m-laengs;b=m+laengs;
 }
 // Gleiche Regel wie bei gestürzten Bäumen: Schutt sperrt nur, wenn er niemanden einschließt und ein kurzer Umweg bleibt.
 void SchuttSperre(Hausbau h,int t){
   h.sperrt[t]=false;if(t>=4)return;
   Schuttlinie(h.haus,t,out var a,out var b);
   if(StammAbstand(p.ort,a,b)<1.05f)return;
   foreach(var m in k.gegner)if(m.hp>0&&StammAbstand(m.ort,a,b)<m.r+.7f)return;
   foreach(var q in g.shrines)if(q!=null&&StammAbstand(q.P,a,b)<2.4f)return;
   if(g.strasse!=null)for(int j=0;j<=6;j++)if(g.strasse.Fahrbahn(Vector2.Lerp(a,b,j/6f),.5f))return;
   var laengs=(b-a).normalized*1f;var links=a-laengs;var rechts=b+laengs;
   bool offen=g.Frei(links,.34f,Offen)&&g.Frei(rechts,.34f,Offen);
   h.sperrt[t]=true;g.suche?.Erneuern();if(!offen||g.suche==null)return;
   var weg=new List<Vector2>();float lang=0;var q0=links;
   if(g.suche.Finde(links,rechts,Offen,weg)){foreach(var v in weg){lang+=Vector2.Distance(q0,v);q0=v;}if(lang<22)return;}
   h.sperrt[t]=false;g.suche.Erneuern();
 }
 bool BauteilSchaden(int i,Vector2 punkt,Vector2 von,float menge,int ziel){
   var h=Hausbauten[i];int t=Trefferteil(h,punkt,von,ziel);if(t<0)return false;
   h.teil[t]=Min(1,h.teil[t]+menge);if(h.teil[t]>.985f)h.teil[t]=1;
   // Neuer Schaden wirft die Arbeit zurück, das eingebaute Material bleibt bezahlt.
   h.arbeit[t]=h.schutt[t]?h.arbeit[t]:h.arbeit[t]*.5f;
   if(ziel==2)for(int w=0;w<4;w++)if(w==(t==4?0:1))h.teil[w]=Min(.95f,h.teil[w]+menge*.4f);
   Statik(i,punkt);LastSpiegeln(i);return true;
 }

 // Reparatur. Erst Schutt räumen, dann Wände, zuletzt die Dachhälften, deren Wände wieder stehen.
 public int Baustelle(int i){
   var h=Bau(i);if(h==null)return -1;
   for(int t=0;t<4;t++)if(h.teil[t]>0||h.schutt[t])return t;
   for(int t=4;t<Bauteile;t++)if(h.teil[t]>0||h.schutt[t])return t;
   return -1;
 }
 public static void Bedarf(Hausbau h,int t,out int holz,out int stein){
   bool neu=h.teil[t]>=1;holz=t<4?1:neu?3:1;stein=t<4?neu?2:1:0;
 }
 public float HausRand(int i){HausPunkt(i,p.ort,out float d);return d;}
 public bool HausArbeiten(int i,string akteur,float dt){
   Baugrund="";var h=Bau(i);if(h==null||!g.Bruch||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return false;
   int t=Baustelle(i);if(t<0){Baugrund="Das Haus ist heil.";return false;}
   if(k.gefahr>0){Baugrund="Erst muss Ruhe herrschen.";return false;}
   if(akteur=="spieler"){if(p.hp<=0||HausRand(i)>2.8f){Baugrund="Geh näher an das Haus.";return false;}}
   else if(h.handwerker<=0||h.fracht.aktiv)return false;
   float takt=Min(dt,2)*(akteur=="spieler"?1:.6f);
   if(h.schutt[t]){
     h.arbeit[t]+=takt/RaeumDauer;
     if(h.arbeit[t]>=1){
       // Aus dem Schutt lässt sich ein Teil wiederverwenden, einmal je Bauteil.
       h.arbeit[t]=0;h.schutt[t]=h.sperrt[t]=false;if(t<4)h.stein++;else h.holz++;
       g.suche?.Erneuern();Anstoss("bau",Teilort(i,t),0xd8c9a6,i,"Schutt geräumt");
     }
   }else{
     if(!h.bezahlt[t]){
       Bedarf(h,t,out int holz,out int stein);int fh=holz-h.holz-s.bauholz,fs=stein-h.stein-s.baustein;
       if(fh>0||fs>0){Baugrund="Es fehlen "+(fs>0?fs+" Stein":"")+(fs>0&&fh>0?" und ":"")+(fh>0?fh+" Holz":"")+".";return false;}
       int a=Min(h.holz,holz);h.holz-=a;s.bauholz-=holz-a;a=Min(h.stein,stein);h.stein-=a;s.baustein-=stein-a;
       h.verbrauchtHolz+=holz;h.verbrauchtStein+=stein;h.bezahlt[t]=true;
     }
     h.arbeit[t]+=takt/(h.teil[t]>=1?BauDauer:FlickDauer);
     if(h.arbeit[t]>=1){
       h.arbeit[t]=h.teil[t]=0;h.bezahlt[t]=false;Gefallen(h)[t]=false;
       Anstoss("bau",Teilort(i,t),0xffd385,i,Bauteilname[t]+" steht");
       if(Baustelle(i)<0){h.handwerker=0;Sage("Das Haus steht wieder.");}
     }
   }
   if(!h.helfer.Contains(akteur)&&h.helfer.Count<8)h.helfer.Add(akteur);
   LastSpiegeln(i);return true;
 }
 static bool[] Gefallen(Hausbau h)=>h.gefallen!=null&&h.gefallen.Length==Bauteile?h.gefallen:h.gefallen=new bool[Bauteile];
 public bool HausArbeitStart(int i){if(Baustelle(i)<0||k.gefahr>0||HausRand(i)>2.8f)return false;bauHaus=i;return true;}
 public void HausArbeitEnde()=>bauHaus=-1;
 public int HausArbeit=>bauHaus;
 public bool HandwerkerRufen(int i){
   var h=Bau(i);if(h==null||Baustelle(i)<0||h.handwerker>0||k.gefahr>0||Markt.muenzen<HandwerkerPreis)return false;
   foreach(var x in Hausbauten)if(x!=h&&(x.handwerker>0||x.fracht.aktiv))return false;
   Markt.muenzen-=HandwerkerPreis;h.handwerker=Handwerkerzeit;geaendert=true;return true;
 }
 // Karren mit vier Stein und vier Holz vom Markt des Dorfs.
 public bool MaterialBestellen(int i){
   Baugrund="";var h=Bau(i);if(h==null||!g.Bruch||h.fracht.aktiv||k.gefahr>0)return false;
   foreach(var x in Hausbauten)if(x.fracht.aktiv||x!=h&&x.handwerker>0){Baugrund="Der Karren ist noch unterwegs.";return false;}
   if(Markt.muenzen<LieferPreis){Baugrund="Dafür fehlen Münzen.";return false;}
   if(!Frachtweg(i,out var weg)){Baugrund="Kein freier Weg vom Markt.";return false;}
   Markt.muenzen-=LieferPreis;h.fracht=new Baufracht{aktiv=true,holz=4,stein=4,weg=weg};geaendert=true;return true;
 }
 public Vector2 Bauplatz(int i){
   for(float l=1.5f;l<6;l+=.6f)for(int w=0;w<16;w++){
     var r=Richtung(w*PI/8);var q=HausOrt[i]+r*(HausHalbe.magnitude+l);
     if(g.Frei(q,.45f,Offen))return q;
   }
   return HausOrt[i]+HausVorn(i)*(HausHalbe.y+3);
 }
 bool Frachtweg(int i,out List<Vector2> weg){
   weg=new List<Vector2>();var von=HaendlerStandort();var ziel=Bauplatz(i);
   if(!g.Frei(von,.36f,Offen))for(int w=0;w<16;w++){var q=von+Richtung(w*PI/8)*1.2f;if(g.Frei(q,.36f,Offen)){von=q;break;}}
   var l=new List<Vector2>();if(!g.suche.Finde(von,ziel,Offen,l)||l.Count==0)return false;
   weg.Add(von);weg.AddRange(l);return true;
 }
 public static Vector2 Frachtort(Baufracht f,float strecke,out bool ende){
   ende=false;for(int i=1;i<f.weg.Count;i++){float l=Vector2.Distance(f.weg[i-1],f.weg[i]);if(strecke<=l)return l<.0001f?f.weg[i]:Vector2.Lerp(f.weg[i-1],f.weg[i],strecke/l);strecke-=l;}
   ende=true;return f.weg.Count>0?f.weg[f.weg.Count-1]:default;
 }
 void HausbauTick(float dt){
   if(!g.Bruch||probe)return;
   if(bauHaus>=0&&(!HausArbeiten(bauHaus,"spieler",dt)||p.kunst>=0)){if(Baugrund.Length>0)Sage(Baugrund);bauHaus=-1;}
   foreach(var h in Hausbauten){
     var f=h.fracht;
     if(f.aktiv){
       float neu=f.strecke+dt*Karrentempo;var q=Frachtort(f,neu,out bool ende);
       bool feind=false;foreach(var m in k.gegner)if(m.hp>0&&m.alarm>0&&(m.ort-q).sqrMagnitude<64){feind=true;break;}
       bool zu=feind||!ende&&!g.Frei(Frachtort(f,neu+.7f,out _),.2f,Offen,true);
       if(zu&&!f.wartet)Sage(feind?"Der Baukarren wartet: Gefahr am Weg.":"Der Baukarren steht: Der Weg ist versperrt.");
       if(zu!=f.wartet){f.wartet=zu;geaendert=true;}
       if(zu)continue;
       f.strecke=neu;
       if(ende){h.holz+=f.holz;h.stein+=f.stein;h.fracht=new Baufracht();geaendert=true;Sage("Baumaterial ist am Haus angekommen.");}
     }else if(h.handwerker>0){
       string alt=Baugrund;if(HausArbeiten(h.haus,"dorf.handwerker",dt)){h.handwerker=Max(0,h.handwerker-dt);}
       Baugrund=alt;
     }
   }
 }
 // Gestürzte Bäume liefern Bauholz und geben dabei den Weg frei.
 public Baumbruch Baumnah(){Baumbruch best=null;float d=2.2f;foreach(var b in Baumbrueche)if(b.gebiet==g.id&&!b.zerlegt){float x=StammAbstand(p.ort,b.ort,b.spitze);if(x<d){d=x;best=b;}}return best;}
 public bool BaumZerlegen(Baumbruch b){
   if(b==null||b.zerlegt||k.gefahr>0||p.hp<=0||StammAbstand(p.ort,b.ort,b.spitze)>2.2f)return false;
   b.zerlegt=true;b.sperrt=false;s.bauholz=Min(999,s.bauholz+3);g.suche?.Erneuern();Anstoss("bau",Vector2.Lerp(b.ort,b.spitze,.5f),0xffd385,0,"3 Holz");geaendert=true;return true;
 }
 public static void HausbauPruefen(Chronik s){
   if(s.hausbau==null)s.hausbau=new List<Hausbau>();
   s.bauholz=Clamp(s.bauholz,0,999);s.baustein=Clamp(s.baustein,0,999);
   bool gut=s.hausbau.Count==HausAnzahl;
   for(int i=0;gut&&i<HausAnzahl;i++){
     var h=s.hausbau[i];
     if(h==null||h.haus!=i||h.teil?.Length!=Bauteile||h.arbeit?.Length!=Bauteile||h.bezahlt?.Length!=Bauteile||h.schutt?.Length!=Bauteile||h.sperrt?.Length!=Bauteile){gut=false;break;}
     for(int t=0;t<Bauteile;t++){h.teil[t]=Heil(h.teil[t]);h.arbeit[t]=Min(.999f,Heil(h.arbeit[t]));if(t>=4)h.sperrt[t]=false;h.sperrt[t]&=h.schutt[t];}
     if(h.gefallen?.Length!=Bauteile)h.gefallen=new bool[Bauteile];for(int t=0;t<Bauteile;t++)h.gefallen[t]=h.teil[t]>=1;
     h.holz=Clamp(h.holz,0,999);h.stein=Clamp(h.stein,0,999);h.handwerker=float.IsNaN(h.handwerker)?0:Clamp(h.handwerker,0,Handwerkerzeit);
     if(h.helfer==null)h.helfer=new List<string>();var f=h.fracht;
     bool weg=f!=null&&f.weg!=null&&f.weg.Count>1&&f.weg.Count<600&&!float.IsNaN(f.strecke)&&f.strecke>=0&&f.holz>=0&&f.holz<=4&&f.stein>=0&&f.stein<=4;
     if(weg)foreach(var q in f.weg)if(float.IsNaN(q.x)||float.IsNaN(q.y)||Abs(q.x)>10000||Abs(q.y)>10000)weg=false;
     if(!weg)h.fracht=new Baufracht();
   }
   if(!gut)s.hausbau.Clear();
   static float Heil(float x)=>float.IsNaN(x)?0:Clamp01(x);
 }
}
}
