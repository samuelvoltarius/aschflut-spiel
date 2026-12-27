using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Gemeinsamer Wirtschaftskern fuer Bewohner und Spielende: ein Regelwerk, keine NPC-Sonderrechte.
// Alle Werte sind ganze Zahlen. Basispreise, Ertrag, Haltbarkeit, Steuer und Fahrtkosten sind
// FIKTIVE Modellkonstanten (Spielbalance, keine echten Marktdaten).
[Serializable] public sealed class OwPosten { public string Ware,Herkunft; public int Menge,Tag; }
[Serializable] public sealed class OwReserv { public int Id; public string Ware; public int Menge; }
[Serializable] public sealed class OwMenge { public string Ware; public int Menge; }
[Serializable] public sealed class OwSperre { public string Ware,Grund; public int Bis; }
[Serializable] public sealed class OwAkteur {
 // Art: 0 Haushalt, 1 Hof, 2 Handwerk/Muehle, 3 Baeckerei, 4 Gasthaus, 5 Transport, 6 Herrschaft
 public string Id,Eigentuemer,Betrieb;
 public int Art,Ort,Kopf,Geld,Genutzt,Geliehen,Hunger,Gegessen,Erfahrung,Verschleiss,Stufe,Karren,KarrenBelegt;
 public bool Defekt,Spieler;
 public List<OwPosten> Lager=new List<OwPosten>();
 public List<OwReserv> Reserv=new List<OwReserv>();
}
[Serializable] public sealed class OwOrt {
 public string Name,Herrschaft;
 public int Lage,Steuer,Wasser,Naesse,Umsatz,UmsatzTag,Investiert;
 public bool Frost;
 public List<OwMenge> Nachfrage=new List<OwMenge>();
 public List<OwSperre> Sperren=new List<OwSperre>();
}
[Serializable] public sealed class OwStrecke { public int A,B,Laenge; public bool Gesperrt; }
[Serializable] public sealed class OwFeld { public int Id,Ort,Saat,Tag,Schaden,Zustand; public string Hof; }
// Zustand: 0 bestellt/reserviert, 1 unterwegs, 2 angeliefert, 3 verloren, 4 storniert, 5 zurueck
[Serializable] public sealed class OwFracht {
 public int Id,Quelle,Ziel,Menge,Einzelpreis,Fahrt,Treuhand,Zustand,Takt;
 public string Verkaeufer,Kaeufer,Transport,Ware;
 public List<OwPosten> Posten=new List<OwPosten>();
}
[Serializable] public sealed class OwVorfall { public int Takt,Ort,Menge; public string Art,Akteur,Ware,Text; }
[Serializable] public sealed class OwBilanzzeile { public string Ware; public int Zugang,Verbraucht,Verdorben,Verloren; }

[Serializable] public sealed partial class Ortswirtschaft {
 public const float SchrittSek=3600f;
 public const int StundenTag=24,MaxAufholSchritte=72,MaxGeld=100000000,MaxMenge=100000,ReifeTage=8,Ertragsfaktor=4,
   WasserMin=25,WasserMax=85,FahrtProLaenge=2,VerschleissMax=20,MaxVorfaelle=256,TagesdeckelUmsatz=400;
 public static readonly string[] Waren=Warenbuch.Ids; // Tabelle: Warenbuch.cs

 public int Version=1,Takt,Folge,GeldEingelegt;
 public float Rest;
 public bool Pausiert,Eroeffnet;
 public List<OwOrt> Orte=new List<OwOrt>();
 public List<OwAkteur> Akteure=new List<OwAkteur>();
 public List<OwStrecke> Strecken=new List<OwStrecke>();
 public List<OwFeld> Felder=new List<OwFeld>();
 public List<OwFracht> Fracht=new List<OwFracht>();
 public List<OwVorfall> Vorfaelle=new List<OwVorfall>();
 public List<OwBilanzzeile> Waagebuch=new List<OwBilanzzeile>();
 // Grund der letzten abgelehnten Aktion (nicht gespeichert).
 [NonSerialized] public string Grund="";
 [NonSerialized] public Func<int,string,int> PreisZuschlag;

 public int Tag{get{return Takt/StundenTag;}}
 bool Fehl(string g){Grund=g;return false;}
 void Meld(int ort,string art,string akteur,string ware,int menge,string text){
   if(Vorfaelle.Count>=MaxVorfaelle)Vorfaelle.RemoveAt(0);
   Vorfaelle.Add(new OwVorfall{Takt=Takt,Ort=ort,Art=art,Akteur=akteur??"",Ware=ware??"",Menge=menge,Text=text});
 }
 // Rueckmeldungen fuer das externe System (Chronik, Anzeige); leert die Liste.
 public OwVorfall[] VorfaelleAbholen(){var r=Vorfaelle.ToArray();Vorfaelle.Clear();return r;}

 // ---- Nachschlagen ----
 public OwAkteur Akt(string id){for(int i=0;i<Akteure.Count;i++)if(Akteure[i].Id==id)return Akteure[i];return null;}
 public OwOrt OrtDaten(int i){return i>=0&&i<Orte.Count?Orte[i]:null;}
 public OwStrecke Strecke(int a,int b){
   for(int i=0;i<Strecken.Count;i++){var s=Strecken[i];if(s.A==a&&s.B==b||s.A==b&&s.B==a)return s;}
   return null;
 }
 public static bool Bekannt(string ware){return Warenbuch.Von(ware)!=null;}
 static int Basis(string w)=>Warenbuch.Von(w)?.preis??0;
 static int Haltbar(string w)=>Warenbuch.Von(w)?.haltbar??0;
 static int JeKopf(string w)=>Warenbuch.Von(w)?.jeKopf??1;
 OwBilanzzeile B(string ware){
   for(int i=0;i<Waagebuch.Count;i++)if(Waagebuch[i].Ware==ware)return Waagebuch[i];
   var b=new OwBilanzzeile{Ware=ware};Waagebuch.Add(b);return b;
 }

 // ---- Aufbau (Orte, Akteure, Anfangsbestand). Geld und Ware kommen nur vor Eroeffnen() hinein. ----
 public int OrtAnlegen(string name,int lage){
   if(string.IsNullOrEmpty(name)||lage<50||lage>200){Grund="ort";return -1;}
   Orte.Add(new OwOrt{Name=name,Lage=lage,Steuer=5,Wasser=50,Naesse=50});return Orte.Count-1;
 }
 public bool Verbinden(int a,int b,int laenge){
   if(a==b||OrtDaten(a)==null||OrtDaten(b)==null||laenge<=0||Strecke(a,b)!=null)return Fehl("strecke");
   Strecken.Add(new OwStrecke{A=a,B=b,Laenge=laenge});return true;
 }
 public bool Akteur(string id,int art,int ort,int kopf,string betrieb,string eigentuemer){
   if(string.IsNullOrEmpty(id)||Akt(id)!=null||art<0||art>6||OrtDaten(ort)==null||kopf<1||kopf>100)return Fehl("akteur");
   Akteure.Add(new OwAkteur{Id=id,Art=art,Ort=ort,Kopf=kopf,Betrieb=betrieb??"",Eigentuemer=string.IsNullOrEmpty(eigentuemer)?id:eigentuemer});
   return true;
 }
 public bool OrtHerrschaft(int ort,string akteur,int steuer){
   var o=OrtDaten(ort);var a=Akt(akteur);
   if(o==null||a==null||a.Art!=6||a.Ort!=ort||steuer<0||steuer>30)return Fehl("herrschaft");
   o.Herrschaft=akteur;o.Steuer=steuer;return true;
 }
 public bool GeldEinlegen(string akteur,int betrag){
   var a=Akt(akteur);
   if(Eroeffnet)return Fehl("eroeffnet");
   if(a==null||betrag<=0||(long)a.Geld+betrag>MaxGeld)return Fehl("geld");
   a.Geld+=betrag;GeldEingelegt+=betrag;return true;
 }
 public bool WareEinbringen(string akteur,string ware,int menge){
   var a=Akt(akteur);
   if(Eroeffnet)return Fehl("eroeffnet");
   if(a==null||!Bekannt(ware)||menge<=0||(long)Summe(a,ware)+menge>MaxMenge)return Fehl("ware");
   Fuegen(a.Lager,ware,Quelle(a),0,menge);B(ware).Zugang+=menge;return true;
 }
 public bool Eroeffnen(){
   string b=Bilanz();if(b!=null)return Fehl(b);
   Eroeffnet=true;return true;
 }

 // ---- Lager ----
 static void Fuegen(List<OwPosten> l,string ware,string herkunft,int tag,int n){
   for(int i=0;i<l.Count;i++){var p=l[i];if(p.Ware==ware&&p.Herkunft==herkunft&&p.Tag==tag){p.Menge+=n;return;}}
   l.Add(new OwPosten{Ware=ware,Herkunft=herkunft,Tag=tag,Menge=n});
 }
 // Aeltesten Posten zuerst; Aufrufer hat die Menge vorher geprueft.
 static void Nehmen(List<OwPosten> l,string ware,int n,List<OwPosten> aus){
   while(n>0){
     int b=-1;for(int i=0;i<l.Count;i++)if(l[i].Ware==ware&&(b<0||l[i].Tag<l[b].Tag))b=i;
     if(b<0)return;
     var p=l[b];int t=Math.Min(n,p.Menge);
     if(aus!=null)Fuegen(aus,p.Ware,p.Herkunft,p.Tag,t);
     p.Menge-=t;n-=t;if(p.Menge<=0)l.RemoveAt(b);
   }
 }
 static int Summe(OwAkteur a,string w){int s=0;for(int i=0;i<a.Lager.Count;i++)if(a.Lager[i].Ware==w)s+=a.Lager[i].Menge;return s;}
 static int Resv(OwAkteur a,string w){int s=0;for(int i=0;i<a.Reserv.Count;i++)if(a.Reserv[i].Ware==w)s+=a.Reserv[i].Menge;return s;}
 static int FreiMenge(OwAkteur a,string w){return Math.Max(0,Summe(a,w)-Resv(a,w));}
 public int Bestand(string akteur,string ware){var a=Akt(akteur);return a==null?0:Summe(a,ware);}
 public int Frei(string akteur,string ware){var a=Akt(akteur);return a==null?0:FreiMenge(a,ware);}
 public int Reserviert(string akteur,string ware){var a=Akt(akteur);return a==null?0:Resv(a,ware);}
 public int Geld(string akteur){var a=Akt(akteur);return a==null?0:a.Geld;}
 // Herkunftsangaben der Posten, z. B. "Buchenau/baeck_b:6".
 public string Herkunft(string akteur,string ware){
   var a=Akt(akteur);if(a==null)return "";
   string s="";
   for(int i=0;i<a.Lager.Count;i++)if(a.Lager[i].Ware==ware)s+=(s==""?"":", ")+a.Lager[i].Herkunft+":"+a.Lager[i].Menge;
   return s;
 }
 string Quelle(OwAkteur a){return Orte[a.Ort].Name+"/"+a.Id;}
 public int OrtFrei(int ort,string ware){
   int s=0;for(int i=0;i<Akteure.Count;i++)if(Akteure[i].Ort==ort&&!Akteure[i].Spieler&&Akteure[i].Betrieb!="baustelle"&&Akteure[i].Betrieb!="siedlungslager"&&Akteure[i].Betrieb!="personenkonto"&&Akteure[i].Betrieb!="weidelager")s+=FreiMenge(Akteure[i],ware);return s;
 }
 public int Kopfzahl(int ort){int s=0;for(int i=0;i<Akteure.Count;i++)if(Akteure[i].Ort==ort&&Akteure[i].Art==0&&!Akteure[i].Spieler)s+=Akteure[i].Kopf;return s;}
 public int Richt(int ort,string ware){return Math.Max(2,Kopfzahl(ort)*JeKopf(ware));}
 public int NachfrageMenge(int ort,string ware){
   var o=OrtDaten(ort);if(o==null)return 0;
   for(int i=0;i<o.Nachfrage.Count;i++)if(o.Nachfrage[i].Ware==ware)return o.Nachfrage[i].Menge;
   return 0;
 }
 // Unerfuellte Nachfrage fliesst gedeckelt und abklingend in den Preis ein.
 void Nachfragen(int ort,string ware,int menge){
   var o=OrtDaten(ort);if(o==null||menge<=0)return;
   int deckel=Richt(ort,ware)*2;
   for(int i=0;i<o.Nachfrage.Count;i++)if(o.Nachfrage[i].Ware==ware){o.Nachfrage[i].Menge=Math.Min(deckel,o.Nachfrage[i].Menge+menge);return;}
   o.Nachfrage.Add(new OwMenge{Ware=ware,Menge=Math.Min(deckel,menge)});
 }
 // Wie knapp eine Ware ist, 0..200 %, 100 = Bestand deckt den Bedarf. Der Preis zeigt davon nur 80 bis 130 %.
 public int Knappheit(int ort,string ware){int richt=Richt(ort,ware)+NachfrageMenge(ort,ware);long summe=(long)OrtFrei(ort,ware)+richt;return summe<=0?0:(int)(200L*richt/summe);}
 // Ortspreis: stetig aus freiem Ortsbestand gegen Sollbestand plus offene Nachfrage: 80..130 % des Basispreises. Höher kauft im Mangel niemand mehr ein, auch kein Essen.
 // Es ist der eine Preis der Ware am Ort; Tafel, Markt, Aufträge und die Dorfleute untereinander nehmen alle diesen.
 public int Preis(int ort,string ware){
   var o=OrtDaten(ort);int basis=Basis(ware);if(o==null||basis<=0)return 0;
   long k=Knappheit(ort,ware);if(k<80)k=80;if(k>130)k=130;
   int grund=(int)Math.Max(1L,((long)basis*o.Lage*k+5000)/10000);int zusatz=PreisZuschlag==null?0:Math.Max(0,PreisZuschlag(ort,ware));return (int)Math.Min(int.MaxValue,(long)grund+zusatz);
 }
 public int Wohlstand(int ort){var o=OrtDaten(ort);return o==null?0:o.Umsatz/50+o.Investiert/10;}
 void Umsatzbuchen(OwOrt o,long wert){o.UmsatzTag=(int)Math.Min(1000000L,o.UmsatzTag+wert);}

 // ---- Transaktionen: erst alles pruefen, dann auf beiden Seiten anwenden ----
 public bool Uebertragen(string von,string an,string ware,int menge,int geld){
   var v=Akt(von);var a=Akt(an);
   if(v==null||a==null||v==a||v.Ort!=a.Ort)return Fehl("akteur");
   if(menge<0||geld<0||menge==0&&geld==0)return Fehl("menge");
   if(menge>0&&(!Bekannt(ware)||FreiMenge(v,ware)<menge||(long)Summe(a,ware)+menge>MaxMenge))return Fehl("bestand");
   if(v.Geld<geld||(long)a.Geld+geld>MaxGeld)return Fehl("geld");
   if(menge>0){var l=new List<OwPosten>();Nehmen(v.Lager,ware,menge,l);for(int i=0;i<l.Count;i++)Fuegen(a.Lager,l[i].Ware,l[i].Herkunft,l[i].Tag,l[i].Menge);}
   v.Geld-=geld;a.Geld+=geld;return true;
 }
 public bool Kaufen(string kaeufer,string verkaeufer,string ware,int menge){
   var k=Akt(kaeufer);var v=Akt(verkaeufer);
   if(k==null||v==null)return Fehl("akteur");
   if(k==v)return Fehl("selbst");
   if(v.Betrieb=="baustelle"||v.Betrieb=="weidelager"||v.Betrieb=="siedlungslager"||v.Betrieb=="schankstube")return Fehl("reserviert");
   if(k.Ort!=v.Ort)return Fehl("ort");
   if(!Bekannt(ware))return Fehl("ware");
   if(menge<=0||menge>MaxMenge)return Fehl("menge");
   int frei=FreiMenge(v,ware);
   if(frei<menge){Nachfragen(k.Ort,ware,menge-frei);return Fehl("bestand");}
   long wert=(long)Preis(k.Ort,ware)*menge;
   if(wert>MaxGeld||k.Geld<wert)return Fehl("geld");
   if((long)Summe(k,ware)+menge>MaxMenge)return Fehl("lager_voll");
   var o=Orte[k.Ort];var h=Akt(o.Herrschaft);
   long steuer=h!=null&&h!=v?wert*o.Steuer/100:0;
   if((long)v.Geld+wert-steuer>MaxGeld||h!=null&&(long)h.Geld+steuer>MaxGeld&&h!=k)return Fehl("geld_voll");
   var l=new List<OwPosten>();Nehmen(v.Lager,ware,menge,l);
   for(int i=0;i<l.Count;i++)Fuegen(k.Lager,l[i].Ware,l[i].Herkunft,l[i].Tag,l[i].Menge);
   k.Geld-=(int)wert;v.Geld+=(int)(wert-steuer);if(steuer>0)h.Geld+=(int)steuer;
   if(k.Eigentuemer!=v.Eigentuemer)Umsatzbuchen(o,wert);
   return true;
 }
 public bool Verbrauchen(string akteur,string ware,int menge){
   var a=Akt(akteur);
   if(a==null||!Bekannt(ware)||menge<=0)return Fehl("menge");
   if(FreiMenge(a,ware)<menge)return Fehl("bestand");
   Nehmen(a.Lager,ware,menge,null);B(ware).Verbraucht+=menge;return true;
 }

 // ---- Bilanz: null = in Ordnung, sonst Beschreibung der Abweichung ----
 public string Bilanz(){
   long geld=0;var ware=new Dictionary<string,long>();
   for(int i=0;i<Akteure.Count;i++){
     var a=Akteure[i];if(a.Geld<0)return "negatives Geld "+a.Id;geld+=a.Geld;
     for(int j=0;j<a.Lager.Count;j++){
       var p=a.Lager[j];if(p.Menge<=0)return "Lagerposten <=0 "+a.Id;
       long alt;ware.TryGetValue(p.Ware,out alt);ware[p.Ware]=alt+p.Menge;
     }
     for(int j=0;j<a.Reserv.Count;j++)if(Resv(a,a.Reserv[j].Ware)>Summe(a,a.Reserv[j].Ware))return "Reservierung ueber Bestand "+a.Id;
   }
   for(int i=0;i<Fracht.Count;i++){
     var f=Fracht[i];if(f.Treuhand<0)return "negative Treuhand";geld+=f.Treuhand;
     for(int j=0;j<f.Posten.Count;j++){var p=f.Posten[j];long alt;ware.TryGetValue(p.Ware,out alt);ware[p.Ware]=alt+p.Menge;}
   }
   if(geld!=GeldEingelegt)return "Geld "+geld+" != eingelegt "+GeldEingelegt;
   foreach(var kv in ware){
     OwBilanzzeile z=null;for(int i=0;i<Waagebuch.Count;i++)if(Waagebuch[i].Ware==kv.Key)z=Waagebuch[i];
     if(z==null||kv.Value!=(long)z.Zugang-z.Verbraucht-z.Verdorben-z.Verloren)return "Ware "+kv.Key+" "+kv.Value+" passt nicht zum Waagebuch";
   }
   for(int i=0;i<Waagebuch.Count;i++){
     var z=Waagebuch[i];long soll=(long)z.Zugang-z.Verbraucht-z.Verdorben-z.Verloren;long ist;ware.TryGetValue(z.Ware,out ist);
     if(soll!=ist)return "Ware "+z.Ware+" Waagebuch "+soll+" != Lager "+ist;
   }
   return null;
 }
 public int Verdorben(string ware){for(int i=0;i<Waagebuch.Count;i++)if(Waagebuch[i].Ware==ware)return Waagebuch[i].Verdorben;return 0;}
 public int Verloren(string ware){for(int i=0;i<Waagebuch.Count;i++)if(Waagebuch[i].Ware==ware)return Waagebuch[i].Verloren;return 0;}

 // ---- Speichern/Laden: reiner Datenstand, unabhaengig von Szene und Sichtweite ----
 public string Speichern(){return JsonUtility.ToJson(this);}
 public static Ortswirtschaft Laden(string json){
   if(string.IsNullOrEmpty(json))return null;
   var w=JsonUtility.FromJson<Ortswirtschaft>(json);
   if(w==null)return null;
   w.Normalisieren();return w;
 }
 void Normalisieren(){
   if(Orte==null)Orte=new List<OwOrt>();if(Akteure==null)Akteure=new List<OwAkteur>();
   if(Strecken==null)Strecken=new List<OwStrecke>();if(Felder==null)Felder=new List<OwFeld>();
   if(Fracht==null)Fracht=new List<OwFracht>();if(Vorfaelle==null)Vorfaelle=new List<OwVorfall>();
   if(Waagebuch==null)Waagebuch=new List<OwBilanzzeile>();
   if(Takt<0)Takt=0;if(float.IsNaN(Rest)||Rest<0||Rest>=SchrittSek)Rest=0;
   for(int i=0;i<Orte.Count;i++){
     var o=Orte[i];if(o.Nachfrage==null)o.Nachfrage=new List<OwMenge>();if(o.Sperren==null)o.Sperren=new List<OwSperre>();
   }
   for(int i=0;i<Akteure.Count;i++){
     var a=Akteure[i];if(a.Lager==null)a.Lager=new List<OwPosten>();if(a.Reserv==null)a.Reserv=new List<OwReserv>();
     if(a.Betrieb==null)a.Betrieb="";if(a.Eigentuemer==null)a.Eigentuemer=a.Id;
     for(int j=a.Lager.Count-1;j>=0;j--)if(a.Lager[j].Menge<=0)a.Lager.RemoveAt(j);
     for(int j=a.Reserv.Count-1;j>=0;j--){
       var r=a.Reserv[j];int mx=Summe(a,r.Ware);
       if(r.Menge>mx)r.Menge=mx;if(r.Menge<=0)a.Reserv.RemoveAt(j);
     }
   }
   for(int i=0;i<Fracht.Count;i++)if(Fracht[i].Posten==null)Fracht[i].Posten=new List<OwPosten>();
 }
}
}
