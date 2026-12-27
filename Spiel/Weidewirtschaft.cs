using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Weide- und Stalllogik fuer Schafe und Kuehe: eigener Standort, Bewuchs, Raufe (Heu aus dem Ortslager), Wasser,
// Wetter, Unterstand, Muedigkeit, Pflege, Tageszeit, Milch und Dung. Keine eigene Uhr: Voranschreiten(dt) wie
// Ortswirtschaft (Schritt = eine Spielstunde, Pause tut nichts); Takt wird nur gespiegelt (TaktAbgleichen).
// Milch ist eine Ware des Ortslagers und liegt hier nur bis zur Uebergabe (IWeideLager). Dung ist keine Ware, er
// bleibt als Haufen im Stall und geht ueber Misten auf die Weide zurueck. Alle Mengen sind ganze Zahlen in Teilen
// (24 Teile = 1 Futtereinheit = 1 Heu). Alle Werte sind FIKTIVE Spielannahmen (angelehnt an Bilanzdenken von FAO/OECD,
// keine Messdaten): Erhaltsbedarf, Hoechstaufnahme, Milch je Ueberschuss, Dung = 1/3 des Gefressenen.
public enum WdAktion { Fuettern=0, Traenken=1, Melken=2, Misten=3, Pflegen=4, Maehen=5 }
public enum WdUebergabe { Ok=0, Voll=1, Abgelehnt=2 }
// Uebergabevertrag zum Ortslager. Jede Buchung traegt eine eindeutige Kennung (tx); dieselbe Kennung darf nie
// ein zweites Mal buchen (idempotent). Gebucht(tx) liefert die wirklich gebuchte Menge (0 = unbekannt).
public interface IWeideKontoLager { WdUebergabe EinlagernAn(string tx,string eigentuemer,string ware,int menge); }
public interface IWeideLager {
 int Frei(string ware);
 bool Entnehmen(string tx,string ware,int menge);
 WdUebergabe Einlagern(string tx,string ware,int menge);
 int Gebucht(string tx);
}
// Gleiche Aktion fuer Hueter und Spieler: nur Rang, Werkzeug und Position zaehlen.
public sealed class WdAkteur { public int TierId; public string Id,Werkzeug; public int Rang; public float X,Z; }
[Serializable] public sealed class WdTier { public int Id,Art,Gesundheit,Muedigkeit,AufnahmeT,DurstT,MilchT,EuterE,MangelTage,AusfallTage,PflegeTag,WeideBis; public bool Ausgefallen,PositionGesetzt;public float posX,posZ,posRichtung;public string Besitzer; }
[Serializable] public sealed class WdPosten { public string Tx,Ware,Empfaenger; public int Menge,Tag,Versuche; }
[Serializable] public sealed class WdVorfall { public int Takt,Tier,Menge; public string Art,Text; }

// Anbindung an den echten Warenbestand von Ortswirtschaft. Entnahme ueber Verbrauchen (im Waagebuch verbucht),
// Einlagerung ueber Gewinnen (milch/heu sind dort Naturwaren; kostet Arbeitsstunden des Akteurs).
public sealed class WeideLagerOrtswirtschaft : IWeideLager,IWeideKontoLager {
 readonly Ortswirtschaft w;readonly string akteur;
 public WeideLagerOrtswirtschaft(Ortswirtschaft wirtschaft,string akteurId){w=wirtschaft;akteur=akteurId;}
 public int Frei(string ware)=>w==null?0:w.Frei(akteur,ware);
 public bool Entnehmen(string tx,string ware,int menge)=>w!=null&&w.WeideEntnehmen(tx,akteur,ware,menge);
 public WdUebergabe Einlagern(string tx,string ware,int menge){
   if(w==null)return WdUebergabe.Abgelehnt;
   if(w.WeideEinlagern(tx,akteur,ware,menge))return WdUebergabe.Ok;
   return w.Grund=="lager_voll"?WdUebergabe.Voll:WdUebergabe.Abgelehnt;
 }
 public WdUebergabe EinlagernAn(string tx,string eigentuemer,string ware,int menge){
   if(w==null)return WdUebergabe.Abgelehnt;string konto=Ortswirtschaft.WeideKonto(eigentuemer);if(konto==null)return WdUebergabe.Abgelehnt;
   if(w.WeideEinlagern(tx,konto,ware,menge))return WdUebergabe.Ok;return w.Grund=="lager_voll"?WdUebergabe.Voll:WdUebergabe.Abgelehnt;
 }
 public int Gebucht(string tx)=>w==null?0:w.WeideGebucht(tx);
}

[Serializable] public sealed class Weidewirtschaft {
 public const float SchrittSek=3600f,Reichweite=8f;
 public const int StundenTag=24,MaxAufholSchritte=72,TeilFutter=24,MaxTiere=60,MaxFlaeche=20,MaxVorfaelle=64,MaxPosten=50,MilchHaltbar=2,
   BewuchsJeFlaeche=1440,BodenJeFlaeche=120,WachsStunde=12,HaufenMax=960,DungDivisor=3,DungBedarfFlaeche=48,LastT=24,
   WasserMin=25,LichtVon=6,LichtBis=20;
 // Je Art (0 Schaf, 1 Kuh), Teile je Tag bzw. Stunde.
 static readonly int[] ErhaltT={36,120},MaxT={60,240},StdMaxT={4,10},WasserTag={2,8},MilchTeile={24,18},EuterMax={2,12};
 static readonly string[][] Geraete={new[]{"heugabel","stallgabel"},new[]{"eimer","melkeimer"},new[]{"melkeimer"},new[]{"stallgabel"},new[]{"huetestab","hütestab","hirtenstab","klauenmesser"},new[]{"sichel"}};

 public int Version=1,Takt,Folge,Flaeche=1,Narbe=100,Duengung,Naesse=50,Wasser=50,BewuchsT,BewuchsAnfangT,RaufeT,TrogT,HaufenT,DungRestT,Unterstand,UeberweidetStd,Verendet;
 public int WachsT,WeideGefressenT,HeuGeerntetT,HeuGeliefertE,HeuEntnommenT,HeuGefressenT,DungErzeugtT,DungAusgebrachtT,DungVerlorenT;
 public int MilchErzeugtE,MilchGemolkenE,MilchGeliefertE,MilchVerdorbenE,MilchVerworfenE,MilchVerlorenE;
 public float Rest,X,Z;
 public bool Pausiert,Frost,WasserNah;
 public string Name="";
 public List<WdTier> Tiere=new List<WdTier>();
 public List<WdPosten> Ausstehend=new List<WdPosten>();
 public List<WdVorfall> Vorfaelle=new List<WdVorfall>();
 // Grund der letzten abgelehnten Aktion bzw. Uebergabe und das Ortslager (beides nicht gespeichert).
 [NonSerialized] public string Grund="";
 [NonSerialized] public IWeideLager Lager;

 public int Tag{get{return Takt/StundenTag;}}
 public int Stunde24{get{return Takt%StundenTag;}}
 public int MaxBewuchs{get{return Flaeche*BewuchsJeFlaeche;}}
 public int RaufeMax{get{int s=0;for(int i=0;i<Tiere.Count;i++)s+=MaxT[Tiere[i].Art];return s;}}
 // Trog capacity includes replenishment after a prolonged deficit, not just
 // one day's maintenance; water is still added only by explicit tending.
 public int TrogMax{get{int s=0;for(int i=0;i<Tiere.Count;i++)s+=WasserTag[Tiere[i].Art]*TeilFutter*3;return s;}}
 public static bool Tageslicht(int stunde){return stunde>=LichtVon&&stunde<LichtBis;}
 bool Fehl(string g){Grund=g;return false;}
 void Meld(string art,int tier,int menge,string text){
   if(Vorfaelle.Count>=MaxVorfaelle)Vorfaelle.RemoveAt(0);
   Vorfaelle.Add(new WdVorfall{Takt=Takt,Art=art,Tier=tier,Menge=menge,Text=text});
 }
 public void WirtschaftsNotiz(string art,int tier,int menge,string text)=>Meld(art,tier,menge,text);
 public WdVorfall[] VorfaelleAbholen(){var r=Vorfaelle.ToArray();Vorfaelle.Clear();return r;}
 string NeueTx(string ware){return Name+"#"+(++Folge)+":"+ware;}

 // ---- Aufbau ----
 public static Weidewirtschaft Neu(string name,float x,float z,int flaeche,int schafe,int kuehe,int unterstand,bool wasserNah,int takt){
   if(string.IsNullOrEmpty(name)||float.IsNaN(x)||float.IsNaN(z)||flaeche<1||flaeche>MaxFlaeche||schafe<0||kuehe<0||schafe+kuehe<1||schafe+kuehe>MaxTiere||unterstand<0||unterstand>MaxTiere||takt<0)return null;
   var w=new Weidewirtschaft{Name=name,X=x,Z=z,Flaeche=flaeche,Unterstand=unterstand,WasserNah=wasserNah,Takt=takt};
   w.BewuchsT=w.MaxBewuchs*60/100;w.BewuchsAnfangT=w.BewuchsT;
   for(int i=0;i<schafe+kuehe;i++)w.Tiere.Add(new WdTier{Id=++w.Folge,Art=i<kuehe?1:0,Gesundheit=100,Muedigkeit=20});
   w.TrogT=w.TrogMax/6;return w;
 }
 // Spiegelt den Takt der Ortswirtschaft (keine zweite Zeitquelle).
 public void TaktAbgleichen(int takt){if(takt>=0)Takt=takt;}
 public bool Wetter(int wasser,int naesse,bool frost){
   Wasser=Math.Max(0,Math.Min(100,wasser));Naesse=Math.Max(0,Math.Min(100,naesse));Frost=frost;return true;
 }
 public bool Wetter(OwOrt ort){return ort!=null&&Wetter(ort.Wasser,ort.Naesse,ort.Frost);}

 // ---- Zeit: fester Schritt (eine Spielstunde); Pause, NaN, negative Werte tun nichts ----
 public int Voranschreiten(float sekunden){
   if(Pausiert||float.IsNaN(sekunden)||sekunden<=0)return 0;
   if(sekunden>MaxAufholSchritte*SchrittSek)sekunden=MaxAufholSchritte*SchrittSek;
   float summe=Rest+sekunden;int n=(int)(summe/SchrittSek);Rest=summe-n*SchrittSek;
   if(Rest<0||Rest>=SchrittSek)Rest=0;
   if(n>MaxAufholSchritte)n=MaxAufholSchritte;
   for(int i=0;i<n;i++)Schritt();
   return n;
 }
 void Schritt(){Stunde();Takt++;if(Takt%StundenTag==0)TagesEnde();Uebergeben();}

 void Stunde(){
   int h=Takt%StundenTag,mx=MaxBewuchs,geg=0;bool licht=Tageslicht(h),sturm=Naesse>=85,knapp=false;
   if(!Frost&&BewuchsT<mx){
     int wf=Naesse<=10?40:sturm?70:100;
     long g=(long)Flaeche*WachsStunde*Narbe*wf*(100+Duengung*40/100)*(mx-BewuchsT)/((long)mx*1000000L);
     if(g>mx-BewuchsT)g=mx-BewuchsT;
     BewuchsT+=(int)g;WachsT+=(int)g;
   }
   for(int i=0;i<Tiere.Count;i++){
     var t=Tiere[i];int a=t.Art;bool schutz=i<Unterstand;
     bool exp=(sturm||Frost&&!licht)&&!schutz;
     bool zugang=string.IsNullOrEmpty(t.Besitzer)||t.Besitzer=="dorf.hof"||Tag<=t.WeideBis;bool weidet=licht&&!t.Ausgefallen&&zugang&&!(sturm&&schutz);
     if(weidet)t.Muedigkeit+=exp?3:2;else t.Muedigkeit-=(exp||licht)?2:5;
     t.Muedigkeit=Math.Max(0,Math.Min(100,t.Muedigkeit));
     if(exp)t.Gesundheit=Math.Max(0,t.Gesundheit-1);
     int want=Math.Min(StdMaxT[a],MaxT[a]-t.AufnahmeT);
     if(t.Muedigkeit>=80)want/=2;
     if(t.Ausgefallen)want/=2;
     int e=0;
     if(weidet&&want>0){
       int n=Math.Min(want,Math.Max(0,BewuchsT-Flaeche*BodenJeFlaeche));
       BewuchsT-=n;WeideGefressenT+=n;e+=n;want-=n;if(want>0)knapp=true;
     }
     if(zugang&&want>0&&RaufeT>0){int n=Math.Min(want,RaufeT);RaufeT-=n;HeuGefressenT+=n;e+=n;}
     t.AufnahmeT+=e;geg+=e;
     t.DurstT=Math.Min(t.DurstT+WasserTag[a],WasserTag[a]*72);
     if(zugang&&licht&&WasserNah&&!Frost&&!t.Ausgefallen)t.DurstT-=Wasser>=WasserMin?t.DurstT:t.DurstT/2;
     int tr=zugang?Math.Min(t.DurstT,TrogT):0;TrogT-=tr;t.DurstT-=tr;
   }
   DungRestT+=geg;int d=DungRestT/DungDivisor;DungRestT%=DungDivisor;DungErzeugtT+=d;
   int platz=HaufenMax-HaufenT;if(d>platz){DungVerlorenT+=d-platz;d=platz;}
   HaufenT+=d;
   if(knapp)UeberweidetStd++;
 }

 void TagesEnde(){
   for(int i=Tiere.Count-1;i>=0;i--){
     var t=Tiere[i];int a=t.Art;
     bool futter=t.AufnahmeT*4<ErhaltT[a]*3,durst=t.DurstT>WasserTag[a]*8;
     if(futter||durst){t.MangelTage++;t.Gesundheit-=futter&&durst?18:12;}
     else{t.MangelTage=0;if(t.AufnahmeT>=ErhaltT[a])t.Gesundheit+=8;}
     if(t.Muedigkeit>=90)t.Gesundheit-=3;
     if(!t.Ausgefallen&&!futter&&!durst&&t.Gesundheit>=50&&t.AufnahmeT>ErhaltT[a]){
       // Milch nur aus dem Futter ueber Erhaltsbedarf, gemindert durch Muedigkeit; Reste bleiben als Teile erhalten.
       t.MilchT+=(t.AufnahmeT-ErhaltT[a])*(100-Math.Max(0,t.Muedigkeit-40))/100;
       int m=t.MilchT/MilchTeile[a];t.MilchT-=m*MilchTeile[a];
       int ein=Math.Min(m,EuterMax[a]-t.EuterE);t.EuterE+=ein;MilchErzeugtE+=ein;
       if(m>ein){MilchVerworfenE+=m-ein;t.Gesundheit-=3;Meld("milchstau",t.Id,m-ein,"Euter nicht gemolken.");}
     }
     if(t.Gesundheit>100)t.Gesundheit=100;
     if(t.Gesundheit<=0){MilchVerlorenE+=t.EuterE;Verendet++;Meld("verendet",t.Id,0,"Tier verendet.");Tiere.RemoveAt(i);continue;}
     if(!t.Ausgefallen&&t.Gesundheit<=30){t.Ausgefallen=true;t.AusfallTage=0;Meld("ausfall",t.Id,t.Gesundheit,"Tier faellt aus (Mangel).");}
     else if(t.Ausgefallen){t.AusfallTage++;if(t.Gesundheit>=60){t.Ausgefallen=false;Meld("erholt",t.Id,t.Gesundheit,"Tier erholt.");}}
     t.AufnahmeT=0;
   }
   if(UeberweidetStd>=4)Narbe=Math.Max(10,Narbe-Math.Min(10,UeberweidetStd/2));
   else if(BewuchsT*2>MaxBewuchs&&Narbe<100)Narbe=Math.Min(100,Narbe+2);
   UeberweidetStd=0;Duengung=Math.Max(0,Duengung-8);
   for(int j=Ausstehend.Count-1;j>=0;j--){
     var p=Ausstehend[j];
     if(p.Ware=="milch"&&Tag-p.Tag>=MilchHaltbar){MilchVerdorbenE+=p.Menge;Meld("verdorben",0,p.Menge,"Milch verdorben.");Ausstehend.RemoveAt(j);}
   }
 }

 // ---- Uebergabe ans Ortslager: ein Posten verlaesst die Liste erst nach bestaetigter Buchung ----
 // Ohne Lager, bei Voll oder Ablehnung bleibt er stehen; dieselbe Kennung bucht nie doppelt. Liefert die uebergebene Menge.
 public int Uebergeben(){
   if(Lager==null)return 0;
   int ges=0;
   for(int i=0;i<Ausstehend.Count;){
     var p=Ausstehend[i];
     var r=string.IsNullOrEmpty(p.Empfaenger)||p.Empfaenger=="dorf.hof"?Lager.Einlagern(p.Tx,p.Ware,p.Menge):Lager is IWeideKontoLager konto?konto.EinlagernAn(p.Tx,p.Empfaenger,p.Ware,p.Menge):WdUebergabe.Abgelehnt;
     if(r==WdUebergabe.Ok&&Lager.Gebucht(p.Tx)==p.Menge){
       if(p.Ware=="milch")MilchGeliefertE+=p.Menge;else if(p.Ware=="heu")HeuGeliefertE+=p.Menge;
       ges+=p.Menge;Ausstehend.RemoveAt(i);continue;
     }
     if(p.Versuche<1000000)p.Versuche++;
     Grund=r==WdUebergabe.Voll?"lager_voll":r==WdUebergabe.Ok?"lagervertrag":"abgelehnt";i++;
   }
   return ges;
 }

 // ---- Aktionen: dieselben Regeln fuer Hueter und Spieler ----
 static int MinRang(WdAktion a){return a==WdAktion.Pflegen?2:1;}
 static bool WerkzeugOk(WdAktion art,string w){
   if(string.IsNullOrEmpty(w))return false;
   return Array.IndexOf(Geraete[(int)art],w.Trim().ToLowerInvariant())>=0;
 }
 // Vorschlag fuer die Dauer der Handlung in Sekunden (Rang verkuerzt bis auf die Haelfte).
 public static float Dauer(WdAktion art,int rang){
   float[] basis={10f,8f,12f,14f,16f,20f};
   return basis[(int)art]*Mathf.Max(.5f,1f-.025f*(Math.Max(1,rang)-1));
 }
 public bool Aktion(WdAkteur a,WdAktion art,out int menge){
   menge=0;
   if(a==null||string.IsNullOrEmpty(a.Id)||a.Rang<1||(int)art<0||(int)art>5)return Fehl("akteur");
   if(Pausiert)return Fehl("pausiert");
   float dx=a.X-X,dz=a.Z-Z;
   if(float.IsNaN(dx)||float.IsNaN(dz)||dx*dx+dz*dz>Reichweite*Reichweite)return Fehl("abstand");
   if(!WerkzeugOk(art,a.Werkzeug))return Fehl("werkzeug");
   if(a.Rang<MinRang(art))return Fehl("rang");
   switch(art){
     case WdAktion.Fuettern:return Fuettern(a,out menge);
     case WdAktion.Traenken:{
       if(!WasserNah||Frost||Wasser<WasserMin)return Fehl("wasserquelle");
       int n=Math.Min((TrogMax-TrogT)/TeilFutter,4+2*(a.Rang-1));
       if(n<=0)return Fehl("voll");
       TrogT+=n*TeilFutter;menge=n;return true;
     }
     case WdAktion.Melken:return Melken(a,out menge);
     case WdAktion.Maehen:return Maehen(a,out menge);
     case WdAktion.Misten:{
       int n=Math.Min(HaufenT,LastT*(1+a.Rang));
       if(n<=0)return Fehl("kein_dung");
       HaufenT-=n;DungAusgebrachtT+=n;
       Duengung=Math.Min(100,Duengung+Math.Max(1,n*100/(Flaeche*DungBedarfFlaeche)));
       menge=n;return true;
     }
     default:{
       int max=a.Rang+1,n=0;
       while(n<max){
         int b=-1;
         for(int i=0;i<Tiere.Count;i++)if(Tiere[i].PflegeTag!=Tag+1&&(b<0||Tiere[i].Gesundheit<Tiere[b].Gesundheit))b=i;
         if(b<0)break;
         var t=Tiere[b];t.PflegeTag=Tag+1;t.Gesundheit=Math.Min(100,t.Gesundheit+5+a.Rang);t.Muedigkeit=Math.Max(0,t.Muedigkeit-15);n++;
       }
       if(n==0)return Fehl("nichts");
       menge=n;return true;
     }
   }
 }
 // The caller has physically carried this many existing water units to the pasture.
 public bool TraenkenAusEimer(WdAkteur a,int vorhanden,out int menge){menge=0;if(a==null||a.Rang<1||Pausiert||a.Werkzeug!="eimer"||vorhanden<=0)return Fehl("eimer");float dx=a.X-X,dz=a.Z-Z;if(float.IsNaN(dx)||float.IsNaN(dz)||dx*dx+dz*dz>Reichweite*Reichweite)return Fehl("abstand");int n=Math.Min(vorhanden,(TrogMax-TrogT)/TeilFutter);if(n<=0)return Fehl("voll");TrogT+=n*TeilFutter;menge=n;return true;}

 // Heu kommt nur ueber die Transaktion aus dem echten Ortslager; gutgeschrieben wird die bestaetigte Menge.
 bool Fuettern(WdAkteur a,out int menge){
   menge=0;
   int n=Math.Min((RaufeMax-RaufeT)/TeilFutter,4+2*(a.Rang-1));
   if(n<=0)return Fehl("voll");
   if(Lager==null)return Fehl("kein_lager");
   n=Math.Min(n,Lager.Frei("heu"));
   if(n<=0)return Fehl("kein_heu");
   string tx=NeueTx("heu");
   if(!Lager.Entnehmen(tx,"heu",n))return Fehl("lager_abgelehnt");
   int g=Lager.Gebucht(tx);
   if(g<=0||g>n)return Fehl("lagervertrag");
   RaufeT+=g*TeilFutter;HeuEntnommenT+=g*TeilFutter;menge=g;return true;
 }
 bool Melken(WdAkteur a,out int menge){
   menge=0;int max=8*a.Rang,summe=0;int belege=max/MaxPosten+4;if(Folge>int.MaxValue-belege||MilchGemolkenE>int.MaxValue-max)return Fehl("bilanzgrenze");var gruppen=new Dictionary<string,int>();
   for(int i=0;i<Tiere.Count&&summe<max;i++){
     var t=Tiere[i];if((a.TierId>0&&t.Id!=a.TierId)||t.Ausgefallen||t.EuterE<=0||t.Art==0&&a.Rang<2)continue;
     int n=Math.Min(t.EuterE,max-summe);string eigentuemer=string.IsNullOrEmpty(t.Besitzer)?"dorf.hof":t.Besitzer;
     t.EuterE-=n;summe+=n;gruppen.TryGetValue(eigentuemer,out int alt);gruppen[eigentuemer]=alt+n;
   }
   if(summe<=0)return Fehl("nichts");MilchGemolkenE+=summe;menge=summe;
   foreach(var gruppe in gruppen){int offen=gruppe.Value;while(offen>0){int n=Math.Min(offen,MaxPosten);Ausstehend.Add(new WdPosten{Tx=NeueTx("milch"),Ware="milch",Empfaenger=gruppe.Key,Menge=n,Tag=Tag});offen-=n;}}
   Uebergeben();return true;
 }

 // The source is actual standing biomass; retain the soil reserve plus one day of herd maintenance.
 public int HeuErnteMoeglich(int rang){
   if(Frost||Naesse>45||!Tageslicht(Stunde24)||rang<1)return 0;int reserve=Flaeche*BodenJeFlaeche;foreach(var t in Tiere)if(t!=null)reserve+=ErhaltT[t.Art];
   return Math.Max(0,Math.Min(Math.Min(MaxPosten,4+2*(Math.Min(rang,20)-1)),(BewuchsT-reserve)/TeilFutter));
 }
 bool Maehen(WdAkteur a,out int menge){
   menge=HeuErnteMoeglich(a.Rang);if(menge<=0)return Fehl("kein_trockenes_gras");if(Folge==int.MaxValue)return Fehl("belegfolge");
   int teile=menge*TeilFutter;if(HeuGeerntetT>int.MaxValue-teile)return Fehl("bilanzgrenze");BewuchsT-=teile;HeuGeerntetT+=teile;Ausstehend.Add(new WdPosten{Tx=NeueTx("heu"),Ware="heu",Menge=menge,Tag=Tag});Uebergeben();return true;
 }

 // ---- Abfragen ----
 public int Anzahl(int art){int s=0;for(int i=0;i<Tiere.Count;i++)if(Tiere[i].Art==art)s++;return s;}
 public int Ausgefallene(){int s=0;for(int i=0;i<Tiere.Count;i++)if(Tiere[i].Ausgefallen)s++;return s;}
 public int MilchImEuter(){int s=0;for(int i=0;i<Tiere.Count;i++)s+=Tiere[i].EuterE;return s;}
 public int MilchOffen(){int s=0;for(int i=0;i<Ausstehend.Count;i++)if(Ausstehend[i].Ware=="milch")s+=Ausstehend[i].Menge;return s;}

 // ---- Bilanz: null = in Ordnung, sonst Beschreibung der Abweichung ----
 public string Bilanz(){
   if(Flaeche<1||BewuchsT<0||BewuchsT>MaxBewuchs)return "Bewuchs ausserhalb";
   if((long)BewuchsAnfangT+WachsT-WeideGefressenT-HeuGeerntetT!=BewuchsT)return "Bewuchsbuch";
   if(HeuEntnommenT-HeuGefressenT!=RaufeT||RaufeT<0)return "Heubuch";
   if(DungErzeugtT*DungDivisor+DungRestT!=WeideGefressenT+HeuGefressenT)return "Dungbuch";
   if(DungErzeugtT!=HaufenT+DungAusgebrachtT+DungVerlorenT)return "Dunghaufen";
   int eu=0;var tierIds=new HashSet<int>();
   for(int i=0;i<Tiere.Count;i++){
     var t=Tiere[i];
     if(t==null||t.PositionGesetzt&&(float.IsNaN(t.posX)||float.IsNaN(t.posZ)||float.IsNaN(t.posRichtung)||float.IsInfinity(t.posX)||float.IsInfinity(t.posZ)||float.IsInfinity(t.posRichtung)||Math.Abs(t.posX)>=10000||Math.Abs(t.posZ)>=10000)||t.Id<=0||t.Id>Folge||!tierIds.Add(t.Id)||t.WeideBis<0||!string.IsNullOrEmpty(t.Besitzer)&&t.Besitzer!="dorf.hof"&&t.Besitzer!="spieler"&&t.Besitzer!="dorf.feldkraft"||t.Art<0||t.Art>1||t.Gesundheit<=0||t.Gesundheit>100||t.EuterE<0||t.EuterE>EuterMax[t.Art])return "Tier "+t.Id;
     eu+=t.EuterE;
   }
   if(MilchErzeugtE!=eu+MilchVerlorenE+MilchGemolkenE)return "Milch Euter";
   int pm=0,ph=0;
   for(int i=0;i<Ausstehend.Count;i++){var p=Ausstehend[i];if(p.Menge<=0||string.IsNullOrEmpty(p.Tx)||!string.IsNullOrEmpty(p.Empfaenger)&&p.Empfaenger!="dorf.hof"&&p.Empfaenger!="spieler"&&p.Empfaenger!="dorf.feldkraft")return "Posten ungueltig";if(p.Ware=="milch")pm+=p.Menge;else if(p.Ware=="heu")ph+=p.Menge;else return "Unbekannter Weideposten";}
   if(HeuGeerntetT<0||HeuGeerntetT%TeilFutter!=0||HeuGeliefertE<0||(long)HeuGeerntetT/TeilFutter!=(long)HeuGeliefertE+ph)return "Heuernte Uebergabe";
   if(MilchGemolkenE!=MilchGeliefertE+pm+MilchVerdorbenE)return "Milch Uebergabe";
   return null;
 }

 // ---- Speichern/Laden: reiner Datenstand; das Lager wird nach dem Laden neu angebunden ----
 public string Speichern(){return JsonUtility.ToJson(this);}
 public static Weidewirtschaft Laden(string json){
   if(string.IsNullOrEmpty(json))return null;
   var w=JsonUtility.FromJson<Weidewirtschaft>(json);
   if(w==null)return null;
   w.Normalisieren();return w;
 }
 void Normalisieren(){
   if(Tiere==null)Tiere=new List<WdTier>();if(Ausstehend==null)Ausstehend=new List<WdPosten>();if(Vorfaelle==null)Vorfaelle=new List<WdVorfall>();
   if(Name==null)Name="";if(Takt<0)Takt=0;if(float.IsNaN(Rest)||Rest<0||Rest>=SchrittSek)Rest=0;
   Flaeche=Math.Max(1,Math.Min(MaxFlaeche,Flaeche));Narbe=Math.Max(10,Math.Min(100,Narbe));Duengung=Math.Max(0,Math.Min(100,Duengung));
   Naesse=Math.Max(0,Math.Min(100,Naesse));Wasser=Math.Max(0,Math.Min(100,Wasser));Unterstand=Math.Max(0,Unterstand);
   BewuchsT=Math.Max(0,Math.Min(MaxBewuchs,BewuchsT));HaufenT=Math.Max(0,Math.Min(HaufenMax,HaufenT));
   for(int i=Tiere.Count-1;i>=0;i--){
     var t=Tiere[i];if(t==null){Tiere.RemoveAt(i);continue;}
     t.Art=Math.Max(0,Math.Min(1,t.Art));t.Gesundheit=Math.Max(1,Math.Min(100,t.Gesundheit));t.Muedigkeit=Math.Max(0,Math.Min(100,t.Muedigkeit));
     t.EuterE=Math.Max(0,Math.Min(EuterMax[t.Art],t.EuterE));t.AufnahmeT=Math.Max(0,t.AufnahmeT);t.DurstT=Math.Max(0,t.DurstT);t.MilchT=Math.Max(0,t.MilchT);
   }
   RaufeT=Math.Max(0,Math.Min(RaufeMax,RaufeT));TrogT=Math.Max(0,Math.Min(TrogMax,TrogT));
   for(int i=Ausstehend.Count-1;i>=0;i--){
     var p=Ausstehend[i];if(p==null||p.Menge<=0||string.IsNullOrEmpty(p.Ware)){Ausstehend.RemoveAt(i);continue;}
     if(string.IsNullOrEmpty(p.Tx))p.Tx=NeueTx(p.Ware);
   }
 }

 // ---- Eigenpruefung: echte Regeln, Ausnahme bei Fehler, knappe Ergebnisrueckgabe ----
 sealed class TestLager : IWeideLager {
   public Dictionary<string,int> Bestand=new Dictionary<string,int>(),Buch=new Dictionary<string,int>();
   public int MilchPlatz=1000,Aufrufe;
   public int Frei(string ware){int m;return Bestand.TryGetValue(ware,out m)?m:0;}
   public bool Entnehmen(string tx,string ware,int menge){
     int b;if(Buch.TryGetValue(tx,out b))return b==menge;
     if(menge<=0||Frei(ware)<menge)return false;
     Bestand[ware]-=menge;Buch[tx]=menge;return true;
   }
   public WdUebergabe Einlagern(string tx,string ware,int menge){
     Aufrufe++;int b;if(Buch.TryGetValue(tx,out b))return WdUebergabe.Ok;
     if(MilchPlatz<menge)return WdUebergabe.Voll;
     MilchPlatz-=menge;Bestand[ware]=Frei(ware)+menge;Buch[tx]=menge;return WdUebergabe.Ok;
   }
   public int Gebucht(string tx){int b;return Buch.TryGetValue(tx,out b)?b:0;}
 }
 static void Soll(bool ok,string was){if(!ok)throw new InvalidOperationException("Weidewirtschaft ungueltig: "+was);}
 static void Stunden(Weidewirtschaft w,int n){for(int i=0;i<n;i++)w.Voranschreiten(SchrittSek);}
 static WdAkteur Hut(int rang,string werkzeug){return new WdAkteur{Id="hirte",Rang=rang,Werkzeug=werkzeug};}
 static TestLager MitHeu(int heu){var l=new TestLager();l.Bestand["heu"]=heu;return l;}
 static int Gesundheit(Weidewirtschaft w){int s=0;for(int i=0;i<w.Tiere.Count;i++)s+=w.Tiere[i].Gesundheit;return s;}

 public static string Pruefen(){
   int m;
   // Aufbau und Eingaben
   Soll(Neu("",0,0,2,1,1,0,true,0)==null&&Neu("x",0,0,0,1,1,0,true,0)==null&&Neu("x",0,0,2,0,0,0,true,0)==null&&Neu("x",0,0,2,1,1,0,true,-1)==null,"Eingaben");
   // C31.01 Tag: Anfangsbestand, Futter, Wasser, Wachstum, Dung, kein freier Ertrag
   var w=Neu("T1",0,0,4,3,2,5,true,0);var lg=MitHeu(100);w.Lager=lg;
   Soll(w.Tiere.Count==5&&w.Anzahl(1)==2&&w.Anzahl(0)==3&&w.Bilanz()==null&&w.Ausstehend.Count==0,"Anfangsbestand");
   Stunden(w,24);
   Soll(w.Tag==1&&w.Takt==24&&w.Bilanz()==null,"Tageswechsel");
   Soll(w.WeideGefressenT>0&&w.WachsT>0&&w.DungErzeugtT>0&&w.HaufenT>0&&w.MilchErzeugtE>0,"Futter, Wuchs, Dung, Milch");
   int erhalt=0;for(int i=0;i<w.Tiere.Count;i++)erhalt+=ErhaltT[w.Tiere[i].Art];
   int gefressen=w.WeideGefressenT+w.HeuGefressenT;
   Soll(w.MilchErzeugtE*18<=Math.Max(0,gefressen-erhalt)&&w.DungErzeugtT*DungDivisor<=gefressen,"kein freier Ertrag");
   // C31.02 Melken, Lager voll, Laden mitten im Ablauf, einmalige Uebergabe
   lg.MilchPlatz=0;
   Soll(w.Aktion(Hut(1,"Melkeimer"),WdAktion.Melken,out m)&&m>0&&m==w.MilchGemolkenE&&w.Ausstehend.Count==1&&lg.Frei("milch")==0,"Melken bei vollem Lager");
   string tx=w.Ausstehend[0].Tx;
   Stunden(w,5);
   Soll(w.Ausstehend.Count==1&&w.Ausstehend[0].Tx==tx&&lg.Frei("milch")==0&&lg.Aufrufe>=2&&w.Grund=="lager_voll"&&w.Bilanz()==null,"Posten bleibt bei vollem Lager");
   var w2=Laden(w.Speichern());
   Soll(w2!=null&&w2.Lager==null&&w2.Ausstehend.Count==1&&w2.Ausstehend[0].Tx==tx&&w2.Takt==w.Takt&&w2.Bilanz()==null,"Laden mitten im Ablauf");
   int versuche=w2.Ausstehend[0].Versuche;
   Stunden(w2,3);
   Soll(w2.Ausstehend.Count==1&&w2.Ausstehend[0].Versuche==versuche,"ohne Lager keine Uebergabe");
   var l2=new TestLager();w2.Lager=l2;Stunden(w2,1);
   Soll(w2.Ausstehend.Count==0&&l2.Frei("milch")==m&&w2.MilchGeliefertE==m&&w2.Bilanz()==null,"Uebergabe nach Laden");
   Stunden(w2,48);
   Soll(l2.Frei("milch")==m&&l2.Buch.Count==1&&l2.Einlagern(tx,"milch",m)==WdUebergabe.Ok&&l2.Frei("milch")==m,"keine doppelten Waren");
   var w3=Laden(w2.Speichern());w3.Lager=l2;Stunden(w3,2);
   Soll(w3.Ausstehend.Count==0&&l2.Frei("milch")==m&&w3.Bilanz()==null,"Laden nach Uebergabe");
   lg.MilchPlatz=100;Stunden(w,1);
   Soll(w.Ausstehend.Count==0&&lg.Frei("milch")==m&&w.MilchGeliefertE==m,"Uebergabe genau einmal");
   Stunden(w,10);
   Soll(lg.Frei("milch")==m&&lg.Buch.Count==1&&w.Bilanz()==null,"nach Uebergabe nichts doppelt");
   // Milch verdirbt im Wartestand, Waagebuch bleibt stimmig
   var wv=Neu("T2",0,0,4,0,2,2,true,0);var lv=MitHeu(0);lv.MilchPlatz=0;wv.Lager=lv;Stunden(wv,24);
   Soll(wv.Aktion(Hut(1,"melkeimer"),WdAktion.Melken,out m)&&m>0,"Melken fuer Verderb");
   Stunden(wv,72);
   Soll(wv.MilchVerdorbenE>=m&&wv.MilchOffen()==0&&lv.Frei("milch")==0&&wv.Bilanz()==null,"Milch verdirbt");
   // Pause und Zeitgrenzen
   var wp=Neu("T3",0,0,2,1,1,0,true,0);wp.Pausiert=true;
   Soll(wp.Voranschreiten(7200f)==0&&wp.Voranschreiten(float.NaN)==0&&wp.Voranschreiten(-5f)==0&&wp.Takt==0&&!wp.Aktion(Hut(1,"heugabel"),WdAktion.Fuettern,out m)&&wp.Grund=="pausiert","Pause");
   wp.Pausiert=false;
   Soll(wp.Voranschreiten(1e9f)==MaxAufholSchritte&&wp.Takt==MaxAufholSchritte&&wp.Bilanz()==null,"Aufholdeckel");
   // Mangel, Ausfall und Erholung durch Pflege und Futter
   var wm=Neu("T4",0,0,1,0,10,10,true,0);var lm=MitHeu(5000);wm.Lager=lm;
   Stunden(wm,24*7);
   Soll(wm.Ausgefallene()>0&&wm.Verendet==0&&wm.DungErzeugtT>0&&wm.Bilanz()==null,"Ausfall bei Mangel");
   int krank=Gesundheit(wm);
   for(int tag=0;tag<8;tag++){
     while(wm.Aktion(Hut(2,"heugabel"),WdAktion.Fuettern,out m)){}
     while(wm.Aktion(Hut(2,"eimer"),WdAktion.Traenken,out m)){}
     while(wm.Aktion(Hut(2,"hirtenstab"),WdAktion.Pflegen,out m)){}
     Stunden(wm,24);
   }
   Soll(wm.Ausgefallene()==0&&wm.Verendet==0&&Gesundheit(wm)>krank&&wm.Bilanz()==null,"Erholung");
   Soll(lm.Frei("heu")==5000-wm.HeuEntnommenT/TeilFutter&&wm.HeuEntnommenT>0,"Heu nur aus dem Lager");
   // Wetter und Unterstand, Frost
   var ws0=Neu("S0",0,0,4,2,2,0,true,0);var ws1=Neu("S1",0,0,4,2,2,4,true,0);
   foreach(var s in new[]{ws0,ws1}){
     s.Lager=MitHeu(5000);s.Wetter(60,95,false);
     while(s.Aktion(Hut(2,"heugabel"),WdAktion.Fuettern,out m)){}
     Stunden(s,24);
   }
   Soll(Gesundheit(ws1)>Gesundheit(ws0)&&ws0.Bilanz()==null&&ws1.Bilanz()==null,"Unterstand schuetzt im Sturm");
   var wf=Neu("F",0,0,4,0,2,0,true,0);wf.Wetter(60,40,true);Stunden(wf,24);
   int durstig=0;for(int i=0;i<wf.Tiere.Count;i++)if(wf.Tiere[i].MangelTage>0)durstig++;
   Soll(wf.WachsT==0&&durstig>0&&wf.Bilanz()==null,"Frost stoppt Wuchs und Wasser");
   // Gleiche Aktion fuer Hueter und Spieler, Ablehnungen, Rueckkopplung Dung -> Wuchs
   var wa=Neu("P",5,5,3,2,2,2,true,0);wa.Lager=MitHeu(100);Stunden(wa,24);
   var wb=Laden(wa.Speichern());wb.Lager=MitHeu(100);
   var sp=new WdAkteur{Id="spieler",Rang=2,Werkzeug="melkeimer",X=6,Z=5};
   var hu=new WdAkteur{Id="hirte_3",Rang=2,Werkzeug="Melkeimer",X=5,Z=7};
   int m1,m2;
   Soll(wa.Aktion(sp,WdAktion.Melken,out m1)&&wb.Aktion(hu,WdAktion.Melken,out m2)&&m1==m2&&m1>0&&wa.MilchGemolkenE==wb.MilchGemolkenE,"gleiche Aktion Hueter/Spieler");
   hu.Werkzeug="";Soll(!wb.Aktion(hu,WdAktion.Melken,out m2)&&wb.Grund=="werkzeug","Werkzeug fehlt");
   hu.Werkzeug="hirtenstab";hu.Rang=1;Soll(!wb.Aktion(hu,WdAktion.Pflegen,out m2)&&wb.Grund=="rang","Rang fehlt");
   hu.Rang=2;hu.X=100;Soll(!wb.Aktion(hu,WdAktion.Pflegen,out m2)&&wb.Grund=="abstand","Abstand");
   hu.X=5;Soll(wb.Aktion(hu,WdAktion.Pflegen,out m2)&&m2==3&&wb.Aktion(hu,WdAktion.Pflegen,out m2)&&m2==1&&!wb.Aktion(hu,WdAktion.Pflegen,out m2)&&wb.Grund=="nichts","Pflege einmal je Tag");
   var le=MitHeu(2);wa.Lager=le;
   Soll(wa.Aktion(Hut(1,"heugabel"),WdAktion.Fuettern,out m)&&m==2&&le.Frei("heu")==0&&wa.HeuEntnommenT==2*TeilFutter&&!wa.Aktion(Hut(1,"heugabel"),WdAktion.Fuettern,out m)&&wa.Grund=="kein_heu","Heu-Transaktion");
   var wr=Laden(wa.Speichern());
   Soll(wa.HaufenT>0&&wa.Aktion(Hut(1,"stallgabel"),WdAktion.Misten,out m)&&m>0&&wa.Duengung>0&&wa.Bilanz()==null,"Misten");
   Stunden(wa,24);Stunden(wr,24);
   Soll(wa.WachsT>wr.WachsT&&wa.Bilanz()==null&&wr.Bilanz()==null,"Dung erhoeht Wuchs");
   // Anbindung an die echte Ortswirtschaft
   var ow=new Ortswirtschaft();int ort=ow.OrtAnlegen("Test",100);
   Soll(ort==0&&ow.Akteur("dorf.hof",1,ort,3,"","dorf")&&ow.WareEinbringen("dorf.hof","heu",10)&&ow.Eroeffnen(),"Ortswirtschaft Aufbau");
   var ad=new WeideLagerOrtswirtschaft(ow,"dorf.hof");var wo=Neu("T7",0,0,2,1,1,1,true,0);wo.Lager=ad;
   Soll(ad.Frei("heu")==10&&wo.Aktion(Hut(1,"heugabel"),WdAktion.Fuettern,out m)&&m==4&&ow.Bestand("dorf.hof","heu")==6&&ow.Bilanz()==null,"Ortslager Entnahme");
   Stunden(wo,24);
   Soll(wo.Aktion(Hut(2,"melkeimer"),WdAktion.Melken,out m)&&m>0&&wo.Ausstehend.Count==0&&ow.Bestand("dorf.hof","milch")==m&&ow.Bilanz()==null,"Ortslager Milch");
   return "Weidewirtschaft ok: Tag1 Milch "+w.MilchGemolkenE+", Ausfall nach 7 Tagen Mangel, Erholung ohne Verlust, Uebergabe genau einmal, Heu "+lm.Frei("heu");
 }
}
}
