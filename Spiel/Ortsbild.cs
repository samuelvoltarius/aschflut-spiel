using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Lokale Ausstattungsgrade aus der bestehenden Ortswirtschaft. Alle Werte sind reine
// Berechnungssignale: kein Geld, keine Ware, keine Buchung in der Ortswirtschaft.
// Gewichte, Fenster und Schwellen sind Spielannahmen (fiktive Balance), keine echten
// Markt- oder Ernaehrungsdaten; angelehnt an die Auftragsrecherche (Bestand und
// Verbrauch getrennt bilanzieren, lokale Versorgung statt Umsatz).
[Serializable] public sealed class Ortsbildmessung {
 public int Tag;
 public int RohEinwohner,RohWachausruestung,RohGebaeudezustand,RohWerkzeug,RohHaendlerware;
}
[Serializable] public sealed class Ortsbild {
 public const int BildVersion=1;
 public const int MaxGrad=100,MaxStufe=4,Verlaufstage=7;
 // Spielannahmen: Aufstieg ab 20/40/60/80, Abstieg erst unter 14/34/54/74.
 static readonly int[] Aufstiegsschwellen={20,40,60,80};
 static readonly int[] Abstiegsschwellen={14,34,54,74};
 // Spielannahmen: Gewichte der Grundversorgung (Summe 100), Stapel und Verbrauchsprobe.
 static readonly int[] Stapelgewicht={30,15,10,10,10,10,10,5};
 static readonly string[] Stapel={"brot","getreide","mehl","fisch","salz","milch","holz","heu"};
 public int Version=BildVersion;
 public int Ort=-1;
 public string Ortsname="";
 public int Takt,Tag;
 public int Kopfzahl,Investiert,Muenzen;
 public int RohEinwohner,RohWachausruestung,RohGebaeudezustand,RohWerkzeug,RohHaendlerware;
 public int GradEinwohner,GradWachausruestung,GradGebaeudezustand,GradWerkzeug,GradHaendlerware;
 public int StufeEinwohner,StufeWachausruestung,StufeGebaeudezustand,StufeWerkzeug,StufeHaendlerware;
 public string[] AuswahlHaendlerware=new string[0];
 public string[] Gruende=new string[0];
 public string[] Aufstiegsgruende=new string[0];
 public string[] Abstiegsgruende=new string[0];
 public int LetzterWechselTakt=-1;
 public List<Ortsbildmessung> Historie=new List<Ortsbildmessung>();

 sealed class Lage {
  public string Ortsname="";
  public int Kopf,Investiert,Muenzen;
  public int RohEin,RohWach,RohGeb,RohWerk,RohHaendler;
  public string KernEin="",KernWach="",KernGeb="",KernWerk="",KernHaendlerBasis="";
 }

 static int Begrenze(int v){if(v<0)return 0;if(v>MaxGrad)return MaxGrad;return v;}
 static int Anteil(long menge,long soll){
  if(soll<=0||menge<=0)return 0;
  long p=100L*menge/soll;
  if(p<0)return 0;if(p>100)return 100;return (int)p;
 }
 static int StufeAusGrad(int grad){
  int s=0;
  while(s<MaxStufe&&grad>=Aufstiegsschwellen[s])s++;
  return s;
 }
 static int StufeMitHysterese(int alt,int grad){
  int s=alt;
  if(s<0)s=0;if(s>MaxStufe)s=MaxStufe;
  while(s<MaxStufe&&grad>=Aufstiegsschwellen[s])s++;
  while(s>0&&grad<Abstiegsschwellen[s-1])s--;
  return s;
 }
 static string Stufenname(int stufe){
  switch(stufe){
   case 0:return "Notlage";
   case 1:return "Knapp";
   case 2:return "Solide";
   case 3:return "Gut";
   default:return "Voll";
  }
 }
 static int Mittel(long summe){return (int)((summe*2L+Verlaufstage)/(2L*Verlaufstage));}

 // Liest nur die vorhandenen Ortsdaten: Lager (OrtFrei), Einwohner (Kopfzahl/Hunger),
 // Muenzbestand (nur Anzeige), Pro-Kopf-Bedarf (Richt), Investiertes Kapital,
 // Gebaeudeverschleiss und tatsaechlich verfuegbare Waren. Umsatz bleibt aussen vor.
 static Lage Messen(Ortswirtschaft w,int ort){
  if(w==null)return null;
  OwOrt o=w.OrtDaten(ort);
  if(o==null)return null;
  Lage l=new Lage();
  l.Ortsname=o.Name??"";
  int k=w.Kopfzahl(ort);if(k<0)k=0;l.Kopf=k;
  int invest=o.Investiert;if(invest<0)invest=0;l.Investiert=invest;
  long muenzen=0;
  for(int i=0;i<w.Akteure.Count;i++){
   OwAkteur a=w.Akteure[i];
   if(a==null||a.Ort!=ort||a.Spieler||(a.Betrieb=="baustelle"||a.Betrieb=="siedlungslager"))continue;
   if(a.Geld>0)muenzen+=a.Geld;
  }
  l.Muenzen=(int)Math.Min((long)int.MaxValue,muenzen);

  // Einwohner: gewichtete Deckung der Grundversorgung je Kopf, abzueglich Hunger.
  long grundSum=0;
  for(int i=0;i<Stapel.Length;i++){
   long frei=w.OrtFrei(ort,Stapel[i]);if(frei<0)frei=0;
   long richt=w.Richt(ort,Stapel[i]);if(richt<1)richt=1;
   grundSum+=(long)Stapelgewicht[i]*Anteil(frei,richt);
  }
  int grund=(int)((grundSum+50L)/100L);
  int haushalte=0,hungrige=0;
  long hungrigeKopf=0,hungerSumme=0;
  for(int i=0;i<w.Akteure.Count;i++){
   OwAkteur a=w.Akteure[i];
   if(a==null||a.Ort!=ort||a.Spieler||a.Art!=0)continue;
   haushalte++;
   if(a.Hunger>0){
    hungrige++;
    long kopf=Math.Max(0,a.Kopf);
    hungrigeKopf+=kopf;
    hungerSumme+=(long)Math.Min(7,a.Hunger)*kopf;
   }
  }
  int strafe=0;
  if(k>0){
   int kopfAnteil=Anteil(hungrigeKopf,k);
   long tiefe=hungerSumme*100L/(7L*(long)k);
   if(tiefe>100L)tiefe=100L;
   strafe=Math.Min(40,(kopfAnteil*25+(int)tiefe*15)/100);
  }
  l.RohEin=k<=0?0:Begrenze(grund-strafe);
  int brotF=w.OrtFrei(ort,"brot"),brotR=Math.Max(1,w.Richt(ort,"brot"));
  int getrF=w.OrtFrei(ort,"getreide"),getrR=Math.Max(1,w.Richt(ort,"getreide"));
  int mehlF=w.OrtFrei(ort,"mehl"),mehlR=Math.Max(1,w.Richt(ort,"mehl"));
  int holzF=w.OrtFrei(ort,"holz"),holzR=Math.Max(1,w.Richt(ort,"holz"));
  l.KernEin="Brot "+brotF+"/"+brotR+", Getreide "+getrF+"/"+getrR+", Mehl "+mehlF+"/"+mehlR+", Holz "+holzF+"/"+holzR+
   "; Grundversorgung "+grund+" %, hungrige Haushalte "+hungrige+"/"+haushalte+" ("+hungrigeKopf+"/"+k+" Köpfe), Hungerabzug "+strafe+".";

  // Wachausruestung: eine Wache je zehn Einwohner, mindestens zwei; Ruestung, Werkzeug, Eisen.
  int wachSoll=Math.Max(2,(k+9)/10);
  long r=Math.Max(0,w.OrtFrei(ort,"ruestung"));
  long ww=Math.Max(0,w.OrtFrei(ort,"werkzeug"));
  long we=Math.Max(0,w.OrtFrei(ort,"eisen"));
  long eisenSoll=2L*wachSoll;
  int dr=Anteil(r,wachSoll),dw=Anteil(ww,wachSoll),de=Anteil(we,eisenSoll);
  l.RohWach=(dr*55+dw*30+de*15)/100;
  l.KernWach="Wachziel "+wachSoll+" Wachen; Rüstung "+r+"/"+wachSoll+", Werkzeug "+ww+"/"+wachSoll+", Eisen "+we+"/"+eisenSoll+".";

  // Gebäudezustand: Betriebe der Arten 1..4, ohne solche die Wohnhaushalte.
  // Verschleiß mindert den Zustand, Defekt setzt ihn auf 15; investiertes Kapital
  // gibt bis zu 15 Punkte Spielraum (Spielannahme 80 Kapital je Gebaeude).
  long sumZustand=0,verschleiss=0;
  int gebaeude=0,inOrdnung=0,defekt=0;
  for(int i=0;i<w.Akteure.Count;i++){
   OwAkteur a=w.Akteure[i];
   if(a==null||a.Ort!=ort||a.Spieler||(a.Betrieb=="baustelle"||a.Betrieb=="siedlungslager"))continue;
   if(a.Art<1||a.Art>4)continue;
   int zustand;
   if(a.Defekt){zustand=15;defekt++;}
   else{
    int grenze=Ortswirtschaft.VerschleissMax+10*Math.Max(0,a.Stufe);
    long v=a.Verschleiss;if(v<0)v=0;
    long m=100L-80L*v/Math.Max(1,grenze);
    if(m<20L)m=20L;if(m>100L)m=100L;
    zustand=(int)m;
    if(zustand>=60)inOrdnung++;
   }
   gebaeude++;sumZustand+=zustand;verschleiss+=Math.Max(0,a.Verschleiss);
  }
  if(gebaeude==0){
   for(int i=0;i<w.Akteure.Count;i++){
    OwAkteur a=w.Akteure[i];
    if(a==null||a.Ort!=ort||a.Spieler||a.Art!=0)continue;
    gebaeude++;sumZustand+=100;if(a.Hunger<=0)inOrdnung++;
   }
  }
  int avgZustand=gebaeude>0?(int)((sumZustand+gebaeude/2)/gebaeude):0;
  int investGrad=gebaeude>0?Anteil(invest,80L*gebaeude):0;
  int bonus=investGrad*15/100;
  l.RohGeb=gebaeude>0?Begrenze(avgZustand+bonus):0;
  l.KernGeb="Gebäude "+gebaeude+" ("+inOrdnung+" in Ordnung, "+defekt+" defekt), Verschleiß "+verschleiss+", investiert "+invest+" (Kapitalgrad "+investGrad+" %).";

  // Werkzeug: Werkzeugbestand gegen Pro-Kopf-Bedarf, Eisen/Holz als Rohstoff und aktive Werkstatt.
  int richtWerk=Math.Max(2,w.Richt(ort,"werkzeug"));
  long bestW=Math.Max(0,w.OrtFrei(ort,"werkzeug"));
  int deckW=Anteil(bestW,richtWerk);
  int richtEisen=Math.Max(1,w.Richt(ort,"eisen")),richtHolz=Math.Max(1,w.Richt(ort,"holz"));
  long bestE=Math.Max(0,w.OrtFrei(ort,"eisen")),bestH=Math.Max(0,w.OrtFrei(ort,"holz"));
  int deckE=Anteil(bestE,richtEisen),deckH=Anteil(bestH,richtHolz);
  int rohstoff=(deckE+deckH)/2;
  bool hatWerkstatt=false,aktiveWerkstatt=false;
  for(int i=0;i<w.Akteure.Count;i++){
   OwAkteur a=w.Akteure[i];
   if(a==null||a.Ort!=ort||a.Spieler||a.Art!=2)continue;
   string betrieb=a.Betrieb??"";
   if(betrieb=="werkstatt"||betrieb=="schmiede"){
    hatWerkstatt=true;if(!a.Defekt)aktiveWerkstatt=true;
   }
  }
  int werkstatt=aktiveWerkstatt?100:(hatWerkstatt?30:0);
  l.RohWerk=(deckW*65+rohstoff*25+werkstatt*10)/100;
  l.KernWerk="Werkzeug "+bestW+"/"+richtWerk+", Eisen "+bestE+"/"+richtEisen+", Holz "+bestH+"/"+richtHolz+", Werkstatt "+(aktiveWerkstatt?"aktiv":(hatWerkstatt?"defekt":"fehlt"))+".";

  // Händlerware: tatsächlich frei verfügbare Waren gegen ein Viertel des Pro-Kopf-Bedarfs,
  // volle Deckung zählt zusätzlich. Keine Ware wird erzeugt oder reserviert.
  int breite=0,gedeckt=0;
  int warenAnzahl=Warenbuch.Grundzahl;
  for(int i=0;i<warenAnzahl;i++){
   string ware=Ortswirtschaft.Waren[i];
   long frei=Math.Max(0,w.OrtFrei(ort,ware));
   long richt=Math.Max(1,w.Richt(ort,ware));
   long schwelle=richt/4L;if(schwelle<1L)schwelle=1L;
   if(frei>=schwelle)breite++;
   if(frei>=richt)gedeckt++;
  }
  l.RohHaendler=warenAnzahl>0?(breite*60+gedeckt*40)/warenAnzahl:0;
  l.KernHaendlerBasis=breite+" von "+warenAnzahl+" Waren verfügbar, davon "+gedeckt+" voll je Kopf gedeckt";
  return l;
 }

 // Auswahl der Haendlerware: nur Waren mit echtem freien Ortsbestand ab Schwelle.
 // Der Umfang folgt dem verzoegerten Haendlerware-Grad (0..17 Waren), Rang nach Deckung.
 static string[] Auswahl(Ortswirtschaft w,int ort,int grad){
  int anzahl=Warenbuch.Grundzahl;
  if(grad<=0||anzahl==0)return new string[0];
  int maxAnzahl=(grad*anzahl+50)/100;
  if(maxAnzahl<1)maxAnzahl=1;if(maxAnzahl>anzahl)maxAnzahl=anzahl;
  int[] kandidaten=new int[anzahl];
  long[] rang=new long[anzahl];
  int n=0;
  for(int i=0;i<anzahl;i++){
   string ware=Ortswirtschaft.Waren[i];
   long frei=Math.Max(0,w.OrtFrei(ort,ware));
   long richt=Math.Max(1,w.Richt(ort,ware));
   long schwelle=richt/4L;if(schwelle<1L)schwelle=1L;
   if(frei<schwelle)continue;
   long d=frei*10000L/richt;if(d>10000L)d=10000L;
   int pos=n;
   while(pos>0&&(rang[pos-1]<d||(rang[pos-1]==d&&kandidaten[pos-1]>i))){
    rang[pos]=rang[pos-1];kandidaten[pos]=kandidaten[pos-1];pos--;
   }
   rang[pos]=d;kandidaten[pos]=i;n++;
  }
  int m=Math.Min(n,maxAnzahl);
  bool[] gewaehlt=new bool[anzahl];
  for(int j=0;j<m;j++)gewaehlt[kandidaten[j]]=true;
  string[] aus=new string[m];int x=0;
  for(int i=0;i<anzahl;i++)if(gewaehlt[i])aus[x++]=Ortswirtschaft.Waren[i];
  return aus;
 }

 static string[] OhneNull(string[] a){
  if(a==null)return new string[0];
  int n=0;
  for(int i=0;i<a.Length;i++)if(a[i]!=null)n++;
  string[] r=new string[n];int x=0;
  for(int i=0;i<a.Length;i++)if(a[i]!=null)r[x++]=a[i];
  return r;
 }

 void Normalisiere(){
  Version=BildVersion;
  if(Ortsname==null)Ortsname="";
  if(Kopfzahl<0)Kopfzahl=0;if(Investiert<0)Investiert=0;if(Muenzen<0)Muenzen=0;
  if(Takt<0)Takt=0;if(Tag<0)Tag=0;
  RohEinwohner=Begrenze(RohEinwohner);RohWachausruestung=Begrenze(RohWachausruestung);
  RohGebaeudezustand=Begrenze(RohGebaeudezustand);RohWerkzeug=Begrenze(RohWerkzeug);RohHaendlerware=Begrenze(RohHaendlerware);
  GradEinwohner=Begrenze(GradEinwohner);GradWachausruestung=Begrenze(GradWachausruestung);
  GradGebaeudezustand=Begrenze(GradGebaeudezustand);GradWerkzeug=Begrenze(GradWerkzeug);GradHaendlerware=Begrenze(GradHaendlerware);
  if(StufeEinwohner<0)StufeEinwohner=0;if(StufeEinwohner>MaxStufe)StufeEinwohner=MaxStufe;
  if(StufeWachausruestung<0)StufeWachausruestung=0;if(StufeWachausruestung>MaxStufe)StufeWachausruestung=MaxStufe;
  if(StufeGebaeudezustand<0)StufeGebaeudezustand=0;if(StufeGebaeudezustand>MaxStufe)StufeGebaeudezustand=MaxStufe;
  if(StufeWerkzeug<0)StufeWerkzeug=0;if(StufeWerkzeug>MaxStufe)StufeWerkzeug=MaxStufe;
  if(StufeHaendlerware<0)StufeHaendlerware=0;if(StufeHaendlerware>MaxStufe)StufeHaendlerware=MaxStufe;
  AuswahlHaendlerware=OhneNull(AuswahlHaendlerware);
  Gruende=OhneNull(Gruende);
  Aufstiegsgruende=OhneNull(Aufstiegsgruende);
  Abstiegsgruende=OhneNull(Abstiegsgruende);
  if(Historie==null)Historie=new List<Ortsbildmessung>();
  for(int i=Historie.Count-1;i>=0;i--){
   Ortsbildmessung m=Historie[i];
   if(m==null){Historie.RemoveAt(i);continue;}
   if(m.Tag<0)m.Tag=0;
   m.RohEinwohner=Begrenze(m.RohEinwohner);m.RohWachausruestung=Begrenze(m.RohWachausruestung);
   m.RohGebaeudezustand=Begrenze(m.RohGebaeudezustand);m.RohWerkzeug=Begrenze(m.RohWerkzeug);m.RohHaendlerware=Begrenze(m.RohHaendlerware);
  }
  while(Historie.Count>Verlaufstage)Historie.RemoveAt(0);
 }

 static Ortsbildmessung MacheMessung(int tag,Lage l){
  Ortsbildmessung m=new Ortsbildmessung();
  m.Tag=tag;
  m.RohEinwohner=l.RohEin;m.RohWachausruestung=l.RohWach;m.RohGebaeudezustand=l.RohGeb;
  m.RohWerkzeug=l.RohWerk;m.RohHaendlerware=l.RohHaendler;
  return m;
 }

 static string[] BaueGruende(Ortsbild b,Lage l,bool frisch,int tage){
  string mittel=frisch?"frisch, 1 Tag":("Verlauf "+tage+" Tag(e)");
  List<string> g=new List<string>();
  g.Add("Einwohner: "+Stufenname(b.StufeEinwohner)+" (Stufe "+b.StufeEinwohner+", Grad "+b.GradEinwohner+", "+mittel+", roh "+b.RohEinwohner+"). "+l.KernEin);
  g.Add("Wachausrüstung: "+Stufenname(b.StufeWachausruestung)+" (Stufe "+b.StufeWachausruestung+", Grad "+b.GradWachausruestung+", "+mittel+", roh "+b.RohWachausruestung+"). "+l.KernWach);
  g.Add("Gebäudezustand: "+Stufenname(b.StufeGebaeudezustand)+" (Stufe "+b.StufeGebaeudezustand+", Grad "+b.GradGebaeudezustand+", "+mittel+", roh "+b.RohGebaeudezustand+"). "+l.KernGeb);
  g.Add("Werkzeug: "+Stufenname(b.StufeWerkzeug)+" (Stufe "+b.StufeWerkzeug+", Grad "+b.GradWerkzeug+", "+mittel+", roh "+b.RohWerkzeug+"). "+l.KernWerk);
  string auswahl=b.AuswahlHaendlerware.Length==0?"keine":string.Join(", ",b.AuswahlHaendlerware);
  g.Add("Händlerware: "+Stufenname(b.StufeHaendlerware)+" (Stufe "+b.StufeHaendlerware+", Grad "+b.GradHaendlerware+", "+mittel+", roh "+b.RohHaendlerware+"). "+l.KernHaendlerBasis+"; Auswahl ("+b.AuswahlHaendlerware.Length+"): "+auswahl+".");
  g.Add("Münzen am Ort: "+l.Muenzen+" (Bestandsnachweis; Umsatz und Geldumlauf heben den Grad nicht).");
  return g.ToArray();
 }

 static void PruefeWechsel(string bereich,int altStufe,int neuStufe,int altGrad,int neuGrad,int roh,string kern,List<string> auf,List<string> ab){
  if(neuStufe==altStufe)return;
  string text=bereich+": Stufe "+altStufe+" -> "+neuStufe+" ("+(neuStufe>altStufe?"Aufstieg":"Abstieg")+"), Grad "+altGrad+" -> "+neuGrad+", zuletzt roh "+roh+". "+kern;
  if(neuStufe>altStufe)auf.Add(text);else ab.Add(text);
 }

 // Frisches Bild ohne Vorgeschichte: ein Tag im Verlauf, Grad = Rohwert, Stufe aus Rohwert.
 public static Ortsbild Auswerten(Ortswirtschaft wirtschaft,int ort){
  return Fortschreiben(wirtschaft,ort,null);
 }

 // Schreibt den Verlauf fort (oder beginnt mit null neu). Der Verlauf haelt hoechstens
 // Verlaufstage Tagesproben; fehlende Tage eines Zeitsprungs werden mit dem aktuellen
 // Rohwert fortgeschrieben. Die Verzoegerung ist das gleitende 7-Tage-Mittel (vor der
 // ersten Probe mit dem ersten Rohwert aufgefuellt), die Stufe folgt mit Hysterese.
 public static Ortsbild Fortschreiben(Ortswirtschaft wirtschaft,int ort,Ortsbild verlauf){
  Lage l=Messen(wirtschaft,ort);
  if(l==null)return null;
  bool frisch=false;
  if(verlauf==null||verlauf.Ort!=ort||verlauf.Ortsname!=l.Ortsname){
   verlauf=new Ortsbild();
   verlauf.Ort=ort;verlauf.Ortsname=l.Ortsname;
   frisch=true;
  }
  verlauf.Normalisiere();
  int takt=wirtschaft.Takt;
  int tag=wirtschaft.Tag;
  if(verlauf.Historie.Count==0)frisch=true;
  if(verlauf.Historie.Count>0&&(takt<verlauf.Takt||tag<verlauf.Historie[verlauf.Historie.Count-1].Tag)){
   verlauf.Historie.Clear();
   verlauf.Aufstiegsgruende=new string[0];
   verlauf.Abstiegsgruende=new string[0];
   verlauf.LetzterWechselTakt=-1;
   frisch=true;
  }
  if(verlauf.Historie.Count==0){
   verlauf.Historie.Add(MacheMessung(tag,l));
   frisch=true;
  }else{
   int letzterTag=verlauf.Historie[verlauf.Historie.Count-1].Tag;
   if(tag==letzterTag){
    Ortsbildmessung m=verlauf.Historie[verlauf.Historie.Count-1];
    m.RohEinwohner=l.RohEin;m.RohWachausruestung=l.RohWach;m.RohGebaeudezustand=l.RohGeb;
    m.RohWerkzeug=l.RohWerk;m.RohHaendlerware=l.RohHaendler;
   }else{
    int fehlt=tag-letzterTag-1;
    if(fehlt>=Verlaufstage){
     verlauf.Historie.Clear();
     for(int d=tag-(Verlaufstage-1);d<tag;d++)verlauf.Historie.Add(MacheMessung(d,l));
    }else{
     for(int d=letzterTag+1;d<tag;d++)verlauf.Historie.Add(MacheMessung(d,l));
    }
    verlauf.Historie.Add(MacheMessung(tag,l));
    while(verlauf.Historie.Count>Verlaufstage)verlauf.Historie.RemoveAt(0);
   }
  }
  int n=verlauf.Historie.Count;
  long sE=0,sW=0,sG=0,sT=0,sH=0;
  for(int i=0;i<n;i++){
   Ortsbildmessung m=verlauf.Historie[i];
   sE+=m.RohEinwohner;sW+=m.RohWachausruestung;sG+=m.RohGebaeudezustand;sT+=m.RohWerkzeug;sH+=m.RohHaendlerware;
  }
  long vorlauf=(long)(Verlaufstage-n);
  if(vorlauf>0){
   Ortsbildmessung erst=verlauf.Historie[0];
   sE+=vorlauf*erst.RohEinwohner;sW+=vorlauf*erst.RohWachausruestung;sG+=vorlauf*erst.RohGebaeudezustand;
   sT+=vorlauf*erst.RohWerkzeug;sH+=vorlauf*erst.RohHaendlerware;
  }
  int gE=Mittel(sE),gW=Mittel(sW),gG=Mittel(sG),gT=Mittel(sT),gH=Mittel(sH);
  int altStE=verlauf.StufeEinwohner,altStW=verlauf.StufeWachausruestung,altStG=verlauf.StufeGebaeudezustand,altStT=verlauf.StufeWerkzeug,altStH=verlauf.StufeHaendlerware;
  int altGrE=verlauf.GradEinwohner,altGrW=verlauf.GradWachausruestung,altGrG=verlauf.GradGebaeudezustand,altGrT=verlauf.GradWerkzeug,altGrH=verlauf.GradHaendlerware;
  int neuStE=frisch?StufeAusGrad(gE):StufeMitHysterese(altStE,gE);
  int neuStW=frisch?StufeAusGrad(gW):StufeMitHysterese(altStW,gW);
  int neuStG=frisch?StufeAusGrad(gG):StufeMitHysterese(altStG,gG);
  int neuStT=frisch?StufeAusGrad(gT):StufeMitHysterese(altStT,gT);
  int neuStH=frisch?StufeAusGrad(gH):StufeMitHysterese(altStH,gH);
  verlauf.Version=BildVersion;verlauf.Ort=ort;verlauf.Ortsname=l.Ortsname;
  verlauf.Takt=takt;verlauf.Tag=tag;
  verlauf.Kopfzahl=l.Kopf;verlauf.Investiert=l.Investiert;verlauf.Muenzen=l.Muenzen;
  verlauf.RohEinwohner=l.RohEin;verlauf.RohWachausruestung=l.RohWach;verlauf.RohGebaeudezustand=l.RohGeb;
  verlauf.RohWerkzeug=l.RohWerk;verlauf.RohHaendlerware=l.RohHaendler;
  verlauf.GradEinwohner=gE;verlauf.GradWachausruestung=gW;verlauf.GradGebaeudezustand=gG;
  verlauf.GradWerkzeug=gT;verlauf.GradHaendlerware=gH;
  verlauf.StufeEinwohner=neuStE;verlauf.StufeWachausruestung=neuStW;verlauf.StufeGebaeudezustand=neuStG;
  verlauf.StufeWerkzeug=neuStT;verlauf.StufeHaendlerware=neuStH;
  verlauf.AuswahlHaendlerware=Auswahl(wirtschaft,ort,verlauf.GradHaendlerware);
  verlauf.Gruende=BaueGruende(verlauf,l,frisch,n);
  if(frisch){
   verlauf.Aufstiegsgruende=new string[0];
   verlauf.Abstiegsgruende=new string[0];
   verlauf.LetzterWechselTakt=-1;
  }else{
   List<string> auf=new List<string>(),ab=new List<string>();
   PruefeWechsel("Einwohner",altStE,neuStE,altGrE,gE,l.RohEin,l.KernEin,auf,ab);
   PruefeWechsel("Wachausrüstung",altStW,neuStW,altGrW,gW,l.RohWach,l.KernWach,auf,ab);
   PruefeWechsel("Gebäudezustand",altStG,neuStG,altGrG,gG,l.RohGeb,l.KernGeb,auf,ab);
   PruefeWechsel("Werkzeug",altStT,neuStT,altGrT,gT,l.RohWerk,l.KernWerk,auf,ab);
   PruefeWechsel("Händlerware",altStH,neuStH,altGrH,gH,l.RohHaendler,l.KernHaendlerBasis,auf,ab);
   if(auf.Count>0){verlauf.Aufstiegsgruende=auf.ToArray();verlauf.LetzterWechselTakt=takt;}
   if(ab.Count>0){verlauf.Abstiegsgruende=ab.ToArray();verlauf.LetzterWechselTakt=takt;}
  }
  return verlauf;
 }

 public string Speichern(){return JsonUtility.ToJson(this);}

 public static Ortsbild Laden(string json){
  if(string.IsNullOrEmpty(json))return null;
  try{
   Ortsbild b=JsonUtility.FromJson<Ortsbild>(json);
   if(b==null)return null;
   b.Normalisiere();
   return b;
  }catch(Exception){
   return null;
  }
 }

 // ---- Regelpruefung ohne Szene, ohne Editorabhaengigkeit und ohne veraenderte Ortswirtschaft ----
 static void Muss(bool bedingung,string meldung){
  if(!bedingung)throw new InvalidOperationException("Ortsbild: "+meldung);
 }
 static bool Enthaelt(string[] liste,string suche){
  if(liste==null||suche==null)return false;
  for(int i=0;i<liste.Length;i++)if(liste[i]==suche)return true;
  return false;
 }
 static void PruefeGrad(int v,string was){
  Muss(v>=0&&v<=MaxGrad,was+" ausserhalb 0..100: "+v);
 }
 static void PruefeStrings(string[] a,string was){
  Muss(a!=null,was+" fehlt");
  for(int i=0;i<a.Length;i++)Muss(!string.IsNullOrEmpty(a[i]),was+" enthaelt leeren Hinweis");
 }
 static void PruefeAuswahl(Ortsbild b,string name){
  Muss(b.AuswahlHaendlerware!=null,name+": Auswahl fehlt");
  for(int i=0;i<b.AuswahlHaendlerware.Length;i++){
   string s=b.AuswahlHaendlerware[i];
   Muss(!string.IsNullOrEmpty(s)&&Array.IndexOf(Ortswirtschaft.Waren,s)>=0,name+": unbekannte Haendlerware "+(s==null?"null":s));
   for(int j=0;j<i;j++)Muss(b.AuswahlHaendlerware[j]!=s,name+": doppelte Haendlerware "+s);
  }
 }
 static void PruefeBild(Ortsbild b,string name){
  Muss(b!=null,name+": Bild fehlt");
  Muss(b.Version==BildVersion,name+": Version");
  Muss(b.Ort>=0&&!string.IsNullOrEmpty(b.Ortsname),name+": Ort");
  int[] roh={b.RohEinwohner,b.RohWachausruestung,b.RohGebaeudezustand,b.RohWerkzeug,b.RohHaendlerware};
  int[] grad={b.GradEinwohner,b.GradWachausruestung,b.GradGebaeudezustand,b.GradWerkzeug,b.GradHaendlerware};
  int[] stufe={b.StufeEinwohner,b.StufeWachausruestung,b.StufeGebaeudezustand,b.StufeWerkzeug,b.StufeHaendlerware};
  for(int i=0;i<5;i++){
   PruefeGrad(roh[i],name+": Rohwert "+i);
   PruefeGrad(grad[i],name+": Grad "+i);
   Muss(stufe[i]>=0&&stufe[i]<=MaxStufe,name+": Stufe "+i+" ausserhalb 0.."+MaxStufe+": "+stufe[i]);
  }
  Muss(b.Historie!=null&&b.Historie.Count>=1&&b.Historie.Count<=Verlaufstage,name+": Historie 1.."+Verlaufstage);
  for(int i=0;i<b.Historie.Count;i++){
   Ortsbildmessung m=b.Historie[i];
   Muss(m!=null,name+": Messung fehlt");
   Muss(m.Tag>=0,name+": Tag negativ");
   if(i>0)Muss(m.Tag>b.Historie[i-1].Tag,name+": Tage nicht aufsteigend");
   PruefeGrad(m.RohEinwohner,name+": Messwert Einwohner");
   PruefeGrad(m.RohWachausruestung,name+": Messwert Wachausruestung");
   PruefeGrad(m.RohGebaeudezustand,name+": Messwert Gebaeudezustand");
   PruefeGrad(m.RohWerkzeug,name+": Messwert Werkzeug");
   PruefeGrad(m.RohHaendlerware,name+": Messwert Haendlerware");
  }
  PruefeAuswahl(b,name);
  PruefeStrings(b.Gruende,name+" Gruende");
  Muss(b.Gruende.Length>=6,name+": zu wenige Gruende");
  PruefeStrings(b.Aufstiegsgruende,name+" Aufstiegsgruende");
  PruefeStrings(b.Abstiegsgruende,name+" Abstiegsgruende");
 }

 static Ortswirtschaft BaueStadt(){
  Ortswirtschaft w=new Ortswirtschaft();
  int o=w.OrtAnlegen("Graustadt",100);
  for(int i=1;i<=6;i++)Muss(w.Akteur("stadt.haushalt"+i,0,o,20,"","stadt"),"Stadt Haushalt "+i);
  Muss(w.Akteur("stadt.hof",1,o,2,"","stadt"),"Stadt Hof");
  for(int i=1;i<=4;i++)Muss(w.Akteur("stadt.muehle"+i,2,o,1,"muehle","stadt"),"Stadt Muehle "+i);
  Muss(w.Akteur("stadt.baecker",3,o,1,"","stadt"),"Stadt Baecker");
  Muss(w.Akteur("stadt.werkstatt",2,o,1,"werkstatt","stadt"),"Stadt Werkstatt");
  Muss(w.WareEinbringen("stadt.baecker","brot",10),"Stadt Brot");
  Muss(w.WareEinbringen("stadt.hof","getreide",5),"Stadt Getreide");
  Muss(w.WareEinbringen("stadt.baecker","mehl",5),"Stadt Mehl");
  Muss(w.WareEinbringen("stadt.hof","holz",20),"Stadt Holz");
  Muss(w.WareEinbringen("stadt.werkstatt","werkzeug",2),"Stadt Werkzeug");
  Muss(w.WareEinbringen("stadt.werkstatt","eisen",2),"Stadt Eisen");
  Muss(w.GeldEinlegen("stadt.baecker",100),"Stadt Geld Baecker");
  for(int i=1;i<=6;i++)Muss(w.GeldEinlegen("stadt.haushalt"+i,30),"Stadt Geld Haushalt "+i);
  Muss(w.Eroeffnen(),"Stadt eroeffnen");
  for(int i=1;i<=4;i++)Muss(w.Stoerung("stadt.muehle"+i,true),"Stadt Muehle defekt "+i);
  return w;
 }

 static Ortswirtschaft BaueDorf(){
  Ortswirtschaft w=new Ortswirtschaft();
  int o=w.OrtAnlegen("Kleinbrunn",100);
  Muss(w.Akteur("dorf.haushalt1",0,o,4,"","dorf"),"Dorf Haushalt 1");
  Muss(w.Akteur("dorf.haushalt2",0,o,4,"","dorf"),"Dorf Haushalt 2");
  Muss(w.Akteur("dorf.hof",1,o,1,"","dorf"),"Dorf Hof");
  Muss(w.Akteur("dorf.muehle",2,o,1,"muehle","dorf"),"Dorf Muehle");
  Muss(w.Akteur("dorf.baecker",3,o,1,"","dorf"),"Dorf Baecker");
  Muss(w.Akteur("dorf.werkstatt",2,o,1,"werkstatt","dorf"),"Dorf Werkstatt");
  Muss(w.WareEinbringen("dorf.baecker","brot",24),"Dorf Brot");
  Muss(w.WareEinbringen("dorf.muehle","mehl",16),"Dorf Mehl");
  Muss(w.WareEinbringen("dorf.hof","getreide",16),"Dorf Getreide");
  Muss(w.WareEinbringen("dorf.hof","holz",24),"Dorf Holz");
  Muss(w.WareEinbringen("dorf.hof","fisch",8),"Dorf Fisch");
  Muss(w.WareEinbringen("dorf.hof","salz",8),"Dorf Salz");
  Muss(w.WareEinbringen("dorf.hof","milch",8),"Dorf Milch");
  Muss(w.WareEinbringen("dorf.hof","heu",8),"Dorf Heu");
  Muss(w.WareEinbringen("dorf.werkstatt","werkzeug",8),"Dorf Werkzeug");
  Muss(w.WareEinbringen("dorf.werkstatt","eisen",8),"Dorf Eisen");
  Muss(w.WareEinbringen("dorf.werkstatt","ruestung",8),"Dorf Ruestung");
  Muss(w.GeldEinlegen("dorf.baecker",50),"Dorf Geld Baecker");
  Muss(w.GeldEinlegen("dorf.haushalt1",30),"Dorf Geld Haushalt 1");
  Muss(w.GeldEinlegen("dorf.haushalt2",30),"Dorf Geld Haushalt 2");
  Muss(w.GeldEinlegen("dorf.werkstatt",20),"Dorf Geld Werkstatt");
  Muss(w.Eroeffnen(),"Dorf eroeffnen");
  return w;
 }

 static Ortswirtschaft BaueVorratsdorf(){
  Ortswirtschaft w=new Ortswirtschaft();
  int o=w.OrtAnlegen("Vorratsdorf",100);
  Muss(w.Akteur("dorf.haushalt1",0,o,4,"","dorf"),"Vorrat Haushalt 1");
  Muss(w.Akteur("dorf.haushalt2",0,o,4,"","dorf"),"Vorrat Haushalt 2");
  Muss(w.Akteur("spieler",0,o,1,"","spieler"),"Vorrat Spieler");
  w.Akt("spieler").Spieler=true;
  Muss(w.Akteur("dorf.hof",1,o,2,"","dorf"),"Vorrat Hof");
  Muss(w.Akteur("dorf.muehle",2,o,1,"muehle","dorf"),"Vorrat Muehle");
  Muss(w.Akteur("dorf.baecker",3,o,1,"","dorf"),"Vorrat Baecker");
  Muss(w.Akteur("dorf.werkstatt",2,o,1,"werkstatt","dorf"),"Vorrat Werkstatt");
  Muss(w.WareEinbringen("dorf.baecker","brot",200),"Vorrat Brot");
  Muss(w.WareEinbringen("dorf.muehle","mehl",200),"Vorrat Mehl");
  Muss(w.WareEinbringen("dorf.hof","getreide",200),"Vorrat Getreide");
  Muss(w.WareEinbringen("dorf.hof","holz",200),"Vorrat Holz");
  Muss(w.WareEinbringen("dorf.hof","fisch",100),"Vorrat Fisch");
  Muss(w.WareEinbringen("dorf.hof","salz",100),"Vorrat Salz");
  Muss(w.WareEinbringen("dorf.hof","milch",100),"Vorrat Milch");
  Muss(w.WareEinbringen("dorf.hof","heu",100),"Vorrat Heu");
  Muss(w.WareEinbringen("dorf.werkstatt","werkzeug",50),"Vorrat Werkzeug");
  Muss(w.WareEinbringen("dorf.werkstatt","eisen",50),"Vorrat Eisen");
  Muss(w.WareEinbringen("dorf.werkstatt","ruestung",50),"Vorrat Ruestung");
  Muss(w.GeldEinlegen("dorf.haushalt1",500),"Vorrat Geld Haushalt 1");
  Muss(w.GeldEinlegen("dorf.haushalt2",500),"Vorrat Geld Haushalt 2");
  Muss(w.GeldEinlegen("dorf.baecker",3000),"Vorrat Geld Baecker");
  Muss(w.GeldEinlegen("dorf.hof",100),"Vorrat Geld Hof");
  Muss(w.GeldEinlegen("dorf.muehle",100),"Vorrat Geld Muehle");
  Muss(w.GeldEinlegen("dorf.werkstatt",100),"Vorrat Geld Werkstatt");
  Muss(w.Eroeffnen(),"Vorrat eroeffnen");
  return w;
 }

 static Ortswirtschaft BaueBestand(){
  Ortswirtschaft w=new Ortswirtschaft();
  int o=w.OrtAnlegen("Bestandshof",100);
  Muss(w.Akteur("werkstatt",2,o,1,"werkstatt","bestand"),"Bestand Werkstatt");
  Muss(w.WareEinbringen("werkstatt","werkzeug",4),"Bestand Werkzeug");
  Muss(w.WareEinbringen("werkstatt","ruestung",4),"Bestand Ruestung");
  Muss(w.WareEinbringen("werkstatt","eisen",8),"Bestand Eisen");
  Muss(w.WareEinbringen("werkstatt","holz",8),"Bestand Holz");
  Muss(w.GeldEinlegen("werkstatt",100),"Bestand Geld");
  Muss(w.Eroeffnen(),"Bestand eroeffnen");
  return w;
 }

 static Ortswirtschaft BaueInvestprobe(bool mitKapital){
  Ortswirtschaft w=new Ortswirtschaft();
  int o=w.OrtAnlegen("Werkdorf",100);
  Muss(w.Akteur("muehle",2,o,1,"muehle","gemeinde"),"Invest Muehle");
  Muss(w.Akteur("werkstatt",2,o,2,"werkstatt","gemeinde"),"Invest Werkstatt");
  if(mitKapital){
   Muss(w.Akteur("fuhre1",5,o,1,"","gemeinde"),"Invest Fuhre 1");
   Muss(w.Akteur("fuhre2",5,o,1,"","gemeinde"),"Invest Fuhre 2");
   Muss(w.WareEinbringen("fuhre1","holz",4),"Invest Holz 1");
   Muss(w.WareEinbringen("fuhre1","eisen",1),"Invest Eisen 1");
   Muss(w.WareEinbringen("fuhre2","holz",4),"Invest Holz 2");
   Muss(w.WareEinbringen("fuhre2","eisen",1),"Invest Eisen 2");
   Muss(w.GeldEinlegen("fuhre1",30),"Invest Geld 1");
   Muss(w.GeldEinlegen("fuhre2",30),"Invest Geld 2");
  }
  Muss(w.Eroeffnen(),"Invest eroeffnen");
  Muss(w.Stoerung("muehle",true),"Invest Muehle defekt");
  if(mitKapital){
   Muss(w.Investieren("fuhre1","werkstatt","karren"),"Invest Karren 1");
   Muss(w.Investieren("fuhre2","werkstatt","karren"),"Invest Karren 2");
  }
  return w;
 }

 public static string Pruefen(){
  // 1. Grosse, schlecht versorgte Stadt und kleines, gut versorgtes Dorf.
  Ortswirtschaft stadt=BaueStadt();
  Ortswirtschaft dorf=BaueDorf();
  string stadtVor=stadt.Speichern(),dorfVor=dorf.Speichern();
  Ortsbild stadtBild=Auswerten(stadt,0);
  Ortsbild dorfBild=Auswerten(dorf,0);
  Muss(stadtBild!=null&&dorfBild!=null,"Auswerten liefert Bilder");
  Muss(stadt.Speichern()==stadtVor&&dorf.Speichern()==dorfVor,"Auswerten veraendert die Ortswirtschaft nicht");
  PruefeBild(stadtBild,"Stadt");
  PruefeBild(dorfBild,"Dorf");
  Muss(stadtBild.RohEinwohner<20&&dorfBild.RohEinwohner>90,"Einwohner roh: Stadt "+stadtBild.RohEinwohner+", Dorf "+dorfBild.RohEinwohner);
  Muss(dorfBild.GradEinwohner==dorfBild.RohEinwohner&&dorfBild.GradWachausruestung==dorfBild.RohWachausruestung&&
       dorfBild.GradGebaeudezustand==dorfBild.RohGebaeudezustand&&dorfBild.GradWerkzeug==dorfBild.RohWerkzeug&&
       dorfBild.GradHaendlerware==dorfBild.RohHaendlerware,"frisches Bild ohne Verzoegerung");
  Muss(dorfBild.GradEinwohner>stadtBild.GradEinwohner+30&&dorfBild.StufeEinwohner==4&&stadtBild.StufeEinwohner==0,"Einwohnergrad und -stufe unterscheiden Stadt und Dorf");
  Muss(dorfBild.GradWachausruestung>stadtBild.GradWachausruestung+30&&dorfBild.StufeWachausruestung==4&&stadtBild.StufeWachausruestung==0,"Wachausruestung unterscheidet Stadt und Dorf");
  Muss(dorfBild.GradGebaeudezustand>stadtBild.GradGebaeudezustand+20&&dorfBild.StufeGebaeudezustand>stadtBild.StufeGebaeudezustand,"Gebaeudezustand unterscheidet Stadt und Dorf");
  Muss(dorfBild.GradWerkzeug>stadtBild.GradWerkzeug+30&&dorfBild.StufeWerkzeug==4&&stadtBild.StufeWerkzeug==0,"Werkzeug unterscheidet Stadt und Dorf");
  Muss(dorfBild.GradHaendlerware>stadtBild.GradHaendlerware+20&&dorfBild.StufeHaendlerware>stadtBild.StufeHaendlerware,"Haendlerware unterscheidet Stadt und Dorf");
  Muss(dorfBild.AuswahlHaendlerware.Length==11&&dorfBild.AuswahlHaendlerware.Length>stadtBild.AuswahlHaendlerware.Length,"Auswahl waechst mit realer Versorgung");
  Muss(Enthaelt(dorfBild.AuswahlHaendlerware,"brot")&&Enthaelt(dorfBild.AuswahlHaendlerware,"werkzeug"),"Dorfauswahl enthaelt Brot und Werkzeug");
  Muss(dorfBild.Gruende.Length>=6&&dorfBild.Gruende[0].IndexOf("Brot 24/24",StringComparison.Ordinal)>=0,"Einwohnergrund nennt den Brotbestand");
  Muss(dorfBild.Muenzen>0&&dorfBild.Muenzen!=stadtBild.Muenzen,"Muenzbestand wird nur gelesen und ausgewiesen");
  string dorfJson=dorfBild.Speichern();
  Ortsbild dorfGeladen=Laden(dorfJson);
  Muss(dorfGeladen!=null&&dorfGeladen.Speichern()==dorfJson,"Ortsbild Speichern und Laden");
  Muss(Laden(null)==null&&Laden("")==null&&Laden("{")==null,"Laden weist ungueltige Daten ab");
  Muss(Auswerten(null,0)==null&&Auswerten(dorf,-1)==null&&Auswerten(dorf,99)==null,"Auswerten prueft die Eingaben");

  // 2. Investiertes Kapital wirkt auf den Gebaeudezustand, nicht der Umsatz.
  Ortswirtschaft investOhne=BaueInvestprobe(false);
  Ortswirtschaft investMit=BaueInvestprobe(true);
  Ortsbild bildOhne=Auswerten(investOhne,0);
  Ortsbild bildMit=Auswerten(investMit,0);
  PruefeBild(bildOhne,"Invest ohne");
  PruefeBild(bildMit,"Invest mit");
  Muss(investMit.OrtDaten(0).Investiert==120,"Investieren bucht 120 Kapital");
  Muss(bildOhne.RohGebaeudezustand==58&&bildMit.RohGebaeudezustand==69,"Gebaeuderochwert ohne/mit Kapital: "+bildOhne.RohGebaeudezustand+"/"+bildMit.RohGebaeudezustand);
  Muss(bildMit.GradGebaeudezustand>bildOhne.GradGebaeudezustand&&bildMit.StufeGebaeudezustand>bildOhne.StufeGebaeudezustand,"Kapital hebt Gebaeudezustand und -stufe");
  Muss(investMit.Bilanz()==null&&investOhne.Bilanz()==null,"Bilanz der Investproben ausgeglichen");

  // 3. Einzelner Handelsstopp bei voller Reserve senkt die Stufe nicht.
  Ortswirtschaft handel=BaueVorratsdorf();
  Ortsbild handelBild=Auswerten(handel,0);
  PruefeBild(handelBild,"Handel");
  Muss(handelBild.RohEinwohner==100&&handelBild.StufeEinwohner==4,"Vorratsdorf startet voll versorgt");
  int muenzen=1000000;
  Muss(handel.SpielKauf("spieler","dorf.baecker","brot",196,ref muenzen),"zeitweiliger Verkauf an den Reisenden");
  Muss(handel.OrtDaten(0).UmsatzTag>0,"Verkauf bucht Umsatz");
  Muss(handel.Voranschreiten(86400f)==24,"ein Tag vergeht");
  handelBild=Fortschreiben(handel,0,handelBild);
  PruefeBild(handelBild,"Handel Tag 1");
  Muss(handelBild.RohEinwohner<60,"einzelner Handelsstopp senkt den Rohwert deutlich: "+handelBild.RohEinwohner);
  Muss(handelBild.StufeEinwohner==4&&handelBild.Abstiegsgruende.Length==0,"einzelner Handelsstopp stuertzt die Stufe nicht: Grad "+handelBild.GradEinwohner);
  Muss(handelBild.GradEinwohner==94,"verzoegerter Grad am Stopptag 94: "+handelBild.GradEinwohner);
  Muss(handel.SpielVerkauf("spieler","dorf.baecker","brot",196,ref muenzen),"Rueckkauf der Reserve");
  Muss(handel.Voranschreiten(86400f)==24,"zweiter Tag vergeht");
  handelBild=Fortschreiben(handel,0,handelBild);
  PruefeBild(handelBild,"Handel Tag 2");
  Muss(handelBild.RohEinwohner==90&&handelBild.GradEinwohner==92,"Reserve erholt den Rohwert: "+handelBild.RohEinwohner+"/"+handelBild.GradEinwohner);
  Muss(handelBild.StufeEinwohner==4&&handelBild.Abstiegsgruende.Length==0,"erholte Reserve haelt die Stufe");
  Muss(handel.Bilanz()==null,"Buchung nach Handel und Rueckkauf ausgeglichen");

  // 4. Dauerhafte Knappheit senkt die tatsaechliche Stufe mit Verzoegerung.
  Ortswirtschaft knapp=BaueDorf();
  Ortsbild knappBild=Auswerten(knapp,0);
  Muss(knappBild.RohEinwohner==100&&knappBild.StufeEinwohner==4,"Dorf startet gut versorgt");
  int tag1Stufe=-1,tag1Grad=-1;
  for(int tag=1;tag<=7;tag++){
   for(int i=0;i<knapp.Akteure.Count;i++){
    OwAkteur a=knapp.Akteure[i];
    if(a.Ort!=0||a.Spieler)continue;
    for(int s=0;s<Stapel.Length;s++){
     int frei=knapp.Frei(a.Id,Stapel[s]);
     if(frei>0)Muss(knapp.Verbrauchen(a.Id,Stapel[s],frei),"Knappheit verbraucht "+Stapel[s]);
    }
   }
   Muss(knapp.Voranschreiten(86400f)==24,"Knappheitstag "+tag+" vergeht");
   knappBild=Fortschreiben(knapp,0,knappBild);
   PruefeBild(knappBild,"Knappheit Tag "+tag);
   if(tag==1){tag1Stufe=knappBild.StufeEinwohner;tag1Grad=knappBild.GradEinwohner;
    Muss(knappBild.RohEinwohner==0,"erster Knappheitstag roh 0: "+knappBild.RohEinwohner);}
  }
  Muss(tag1Stufe==4&&tag1Grad==86,"ein Tag Knappheit senkt Stufe und Mittel noch nicht: "+tag1Stufe+"/"+tag1Grad);
  Muss(knappBild.RohEinwohner==0&&knappBild.GradEinwohner==0&&knappBild.StufeEinwohner==0,"dauerhafte Knappheit senkt auf Stufe 0: "+knappBild.StufeEinwohner+"/"+knappBild.GradEinwohner);
  Muss(knappBild.Abstiegsgruende.Length>0&&knappBild.Abstiegsgruende[0].IndexOf("Einwohner",StringComparison.Ordinal)>=0&&
       knappBild.Abstiegsgruende[0].IndexOf("Stufe 1 -> 0",StringComparison.Ordinal)>=0,"letzter Abstieg nennt Einwohner und Stufe 1 -> 0");
  Muss(knappBild.LetzterWechselTakt==knapp.Takt,"Wechseltakt wird belegt");
  Muss(knapp.Bilanz()==null,"Bilanz nach Verbrauch ausgeglichen");

  // 5. Zeitschrittunabhaengigkeit: Stundenverlauf, Tagesverlauf und Zeitsprung.
  Ortswirtschaft zeitA=BaueBestand(),zeitB=BaueBestand();
  string bestandVor=zeitA.Speichern();
  Ortsbild zeitBildA=Auswerten(zeitA,0);
  Muss(zeitA.Speichern()==bestandVor,"Auswerten veraendert den Bestand nicht");
  Ortsbild zeitBildB=Auswerten(zeitB,0);
  PruefeBild(zeitBildA,"Bestand");
  for(int tag=1;tag<=8;tag++){
   for(int h=0;h<24;h++){
    Muss(zeitA.Voranschreiten(3600f)==1,"Stundenschritt");
    zeitBildA=Fortschreiben(zeitA,0,zeitBildA);
   }
   Muss(zeitB.Voranschreiten(86400f)==24,"Tagesschritt");
   zeitBildB=Fortschreiben(zeitB,0,zeitBildB);
  }
  Muss(zeitA.Takt==192&&zeitB.Takt==192,"gleicher Takt nach acht Tagen");
  Muss(zeitBildA.Historie.Count==Verlaufstage,"Historie auf sieben Tage begrenzt");
  Muss(zeitBildA.Speichern()==zeitBildB.Speichern(),"Stunden- und Tagesverlauf ergeben dasselbe Bild");
  Muss(zeitBildA.StufeWachausruestung==4&&zeitBildA.StufeGebaeudezustand==4&&zeitBildA.StufeWerkzeug==4,"Bestand haelt seine Ausstattungsstufen");
  Ortswirtschaft sprungA=BaueBestand(),sprungB=BaueBestand();
  Ortsbild sprungBildA=Auswerten(sprungA,0),sprungBildB=Auswerten(sprungB,0);
  Muss(sprungA.Voranschreiten(3f*86400f)==72,"Dreitagessprung");
  sprungBildA=Fortschreiben(sprungA,0,sprungBildA);
  for(int tag=1;tag<=3;tag++){
   Muss(sprungB.Voranschreiten(86400f)==24,"Vergleichstag "+tag);
   sprungBildB=Fortschreiben(sprungB,0,sprungBildB);
  }
  Muss(sprungBildA.Speichern()==sprungBildB.Speichern(),"Dreitagessprung fuellt fehlende Tage wie Tagesschritte");

  // 6. Speichern und Laden des Verlaufs laeuft identisch weiter.
  Ortswirtschaft fortA=BaueBestand(),fortB=BaueBestand();
  Ortsbild fortBildA=Auswerten(fortA,0),fortBildB=Auswerten(fortB,0);
  for(int tag=1;tag<=3;tag++){
   Muss(fortA.Voranschreiten(86400f)==24&&fortB.Voranschreiten(86400f)==24,"Fortschritt Tag "+tag);
   fortBildA=Fortschreiben(fortA,0,fortBildA);
   fortBildB=Fortschreiben(fortB,0,fortBildB);
  }
  string fortJson=fortBildA.Speichern();
  Ortsbild fortGeladen=Laden(fortJson);
  Muss(fortGeladen!=null&&fortGeladen.Historie.Count==fortBildA.Historie.Count&&fortGeladen.Speichern()==fortJson,"Verlauf bleibt beim Laden erhalten");
  for(int tag=4;tag<=6;tag++){
   Muss(fortA.Voranschreiten(86400f)==24&&fortB.Voranschreiten(86400f)==24,"Fortschritt Tag "+tag);
   fortBildA=Fortschreiben(fortA,0,fortBildA);
   fortGeladen=Fortschreiben(fortB,0,fortGeladen);
  }
  Muss(fortGeladen.Speichern()==fortBildA.Speichern(),"geladener Verlauf laeuft wie der urspruengliche weiter");
  Muss(fortBildA.Historie.Count==Verlaufstage&&fortBildA.Speichern()==fortBildB.Speichern(),"Verlauf nach sechs Tagen voll und identisch");

  // 7. Manipulative Kauf-/Verkaufsschleife erhoeht Umsatz und Muenzen, nicht den Grad.
  Ortswirtschaft schleife=BaueVorratsdorf(),kontrolle=BaueVorratsdorf();
  Ortsbild schleifeBild=Auswerten(schleife,0),kontrolleBild=Auswerten(kontrolle,0);
  Muss(schleifeBild.RohEinwohner==100&&schleifeBild.GradHaendlerware==64,"Schleifenprobe startet gut versorgt");
  int kassen=1000000;
  long geldVor=schleife.Geld("dorf.werkstatt");
  long umsatzVor=schleife.OrtDaten(0).UmsatzTag;
  for(int i=0;i<40;i++){
   Muss(schleife.SpielKauf("spieler","dorf.werkstatt","ruestung",1,ref kassen),"Kauf in der Schleife");
   Muss(schleife.SpielVerkauf("spieler","dorf.werkstatt","ruestung",1,ref kassen),"Verkauf in der Schleife");
  }
  Muss(schleife.Geld("dorf.werkstatt")>geldVor,"Schleife erhoeht das Haendlergeld");
  Muss(schleife.OrtDaten(0).UmsatzTag>umsatzVor,"Schleife erhoeht den gebuchten Umsatz");
  schleifeBild=Fortschreiben(schleife,0,schleifeBild);
  kontrolleBild=Fortschreiben(kontrolle,0,kontrolleBild);
  Muss(schleifeBild.RohEinwohner==kontrolleBild.RohEinwohner&&schleifeBild.RohHaendlerware==kontrolleBild.RohHaendlerware,"Schleife veraendert die Rohwerte nicht");
  Muss(schleifeBild.GradEinwohner==kontrolleBild.GradEinwohner&&schleifeBild.GradHaendlerware==kontrolleBild.GradHaendlerware,"Schleife hebt den Grad nicht");
  Muss(schleifeBild.Muenzen>kontrolleBild.Muenzen,"Muenzspiegel zeigt die Schleife ohne Gradwirkung");
  for(int tag=1;tag<=3;tag++){
   for(int i=0;i<20;i++){
    Muss(schleife.SpielKauf("spieler","dorf.werkstatt","ruestung",1,ref kassen),"Kauf in der Schleife Tag "+tag);
    Muss(schleife.SpielVerkauf("spieler","dorf.werkstatt","ruestung",1,ref kassen),"Verkauf in der Schleife Tag "+tag);
   }
   Muss(schleife.Voranschreiten(86400f)==24&&kontrolle.Voranschreiten(86400f)==24,"Schleifentag "+tag);
   schleifeBild=Fortschreiben(schleife,0,schleifeBild);
   kontrolleBild=Fortschreiben(kontrolle,0,kontrolleBild);
   PruefeBild(schleifeBild,"Schleife Tag "+tag);
   Muss(schleifeBild.RohEinwohner==kontrolleBild.RohEinwohner&&schleifeBild.RohWachausruestung==kontrolleBild.RohWachausruestung&&
        schleifeBild.RohGebaeudezustand==kontrolleBild.RohGebaeudezustand&&schleifeBild.RohWerkzeug==kontrolleBild.RohWerkzeug&&
        schleifeBild.RohHaendlerware==kontrolleBild.RohHaendlerware,"Schleife Tag "+tag+" ohne Rohwertgewinn");
   Muss(schleifeBild.GradEinwohner==kontrolleBild.GradEinwohner&&schleifeBild.GradWachausruestung==kontrolleBild.GradWachausruestung&&
        schleifeBild.GradGebaeudezustand==kontrolleBild.GradGebaeudezustand&&schleifeBild.GradWerkzeug==kontrolleBild.GradWerkzeug&&
        schleifeBild.GradHaendlerware==kontrolleBild.GradHaendlerware,"Schleife Tag "+tag+" ohne Gradgewinn");
   Muss(schleifeBild.StufeEinwohner==kontrolleBild.StufeEinwohner&&schleifeBild.StufeHaendlerware==kontrolleBild.StufeHaendlerware,"Schleife Tag "+tag+" ohne Stufengewinn");
   Muss(schleifeBild.AuswahlHaendlerware.Length==kontrolleBild.AuswahlHaendlerware.Length,"Schleife Tag "+tag+" ohne Auswahlgewinn");
  }
  Muss(schleife.Bilanz()==null&&kontrolle.Bilanz()==null,"Bilanz nach Schleife ausgeglichen");

  return "Ortsbild ok: 5 Ausstattungsgrade 0..100, Stufen 0..4, 7-Tage-Historie, Hysterese, 7 Regelgruppen bestanden";
 }
}
}
