using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Der Schneider des Dorfs (O141): flickt Stoff und Leder. Alles, was er verbraucht, hat im Dorf wirklich jemand gewonnen:
// Hanf vom Feldrand wird zu Garn, Fell aus den Schlingen des Holzfällers mit Rinde zu Leder. Fehlt Material, wartet das Stück,
// ein Lieferauftrag entsteht, und nach drei Tagen flickt er notdürftig. Sein Konto ist dorf.schneider im Wirtschaftsbuch.
// Er gehört zum Dorfhaushalt und isst dort mit. Es entsteht also kein zusätzlicher Esser.
[Serializable] public sealed class SchneiderAuftrag {public string wer="";public int seit;}
[Serializable] public sealed class SchneiderStand {
 public int version=1,takt=-1,tag=-1,genaeht,behelf;
 public Wegfach person=new Wegfach();public bool wohnt; // Platz im Dorf, erst wenn das Gebiet geladen war
 public List<SchneiderAuftrag> auftraege=new List<SchneiderAuftrag>();
 public string werk="",fuer="";public float arbeit;public FlickKunde kunde=new FlickKunde(); // laufende Arbeit: naehen, kunde, spinnen oder gerben
}
public sealed partial class Chronik {public string schneider;}
public static class SchneiderRegel {
 public const string Konto="dorf.schneider",Beruf="schneider";
 public const int Startgeld=40,Lohn=4,NeuesGewand=3,NetzHanf=2,Notfrist=72,FellMax=3,SehneMax=6;
 public const float NaehStunden=2,SchlingenGlueck=.25f;
 public static float Stunden(string werk)=>werk=="naehen"?NaehStunden:Ortswirtschaft.RezeptStunden(werk);
}
public partial class Fahrt {
 public const string SchneiderPerson="person.dorf.schneider";
 SchneiderStand schneider;public bool SchneiderSpeicherOk{get;private set;}=true;
 public SchneiderStand Schneider{get{if(schneider==null)SchneiderLaden();return schneider;}}
 public bool SchneiderDa=>SchneiderSpeicherOk&&KBuch?.Akt(SchneiderRegel.Konto)!=null;
 public Wegfach SchneiderFach=>g.Bruch&&Schneider.wohnt?schneider.person:null;

 // ------------------------------------------------ Speichern
 void SchneiderLaden(){
  SchneiderSpeicherOk=true;schneider=new SchneiderStand();if(s==null||string.IsNullOrEmpty(s.schneider))return;
  SchneiderStand d=null;try{d=JsonUtility.FromJson<SchneiderStand>(s.schneider);}catch(Exception){}
  if(!SchneiderGueltig(d)){SchneiderSpeicherOk=false;Ablauf.Log("Schneider nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}
  schneider=d;
 }
 public void SchneiderSichern(){if(SchneiderSpeicherOk&&schneider!=null&&schneider.takt>=0)s.schneider=JsonUtility.ToJson(schneider);}
 public static bool SchneiderGueltig(SchneiderStand d){
  if(d==null||d.version!=1||d.person==null||d.auftraege==null||d.auftraege.Count>16||d.genaeht<0||d.behelf<0||!DorfZahl(d.arbeit,0,100))return false;
  if(d.wohnt&&(d.person.id!=SchneiderPerson||!SiedlungsPunktGueltig(d.person.Ort)||!SiedlungsPunktGueltig(d.person.Arbeitsort)))return false;
  if(!FlickKundeGueltig(d.kunde))return false;
  if(!string.IsNullOrEmpty(d.werk)&&d.werk!="naehen"&&d.werk!="kunde"&&d.werk!="spinnen"&&d.werk!="gerben")return false;
  var da=new HashSet<string>();foreach(var x in d.auftraege)if(x==null||!DorfBekannt(x.wer)||!da.Add(x.wer))return false;return true;
 }

 // ------------------------------------------------ Aufträge der Dorfleute
 // Wessen Berufskleidung durch ist, der bringt sie hin. Getragen wird sie weiter, bis der Schneider Zeit hat.
 bool SchneiderBestellen(string wer){
  if(!SchneiderDa)return false;foreach(var x in Schneider.auftraege)if(x.wer==wer)return true;if(schneider.auftraege.Count>=16)return false;
  schneider.auftraege.Add(new SchneiderAuftrag{wer=wer,seit=KBuch.Takt});geaendert=true;return true;
 }
 // Die Schmiedeschürze ist aus Leder, alles andere aus Stoff. Nach drei Flicken gibt es ein neues Gewand.
 (string ware,int menge) SchneiderBedarf(string wer){var a=DorfPersonVon(wer);bool neu=a!=null&&a.flicken>=TuchFlickenMax;return (wer==SchmiedPerson.Id?"leder":"garn",neu?SchneiderRegel.NeuesGewand:1);}
 // Es zahlt, wem das Stück gehört, sonst der Haushalt. Hat keiner Geld, näht der Schneider es für das Dorf umsonst.
 int SchneiderKassieren(string wer,int betrag){
  foreach(var q in new[]{wer,KettenRegel.Haushalt})if(KBuch.Akt(q)!=null&&KBuch.Geld(q)>=betrag&&KBuch.Uebertragen(q,SchneiderRegel.Konto,"",0,betrag))return betrag;return 0;
 }
 void SchneiderFertig(string wer){
  var w=KBuch;var a=DorfPersonVon(wer);var x=schneider.auftraege.Find(q=>q.wer==wer);if(x!=null)schneider.auftraege.Remove(x);if(a==null)return;
  var b=SchneiderBedarf(wer);int preis=SchneiderRegel.Lohn+b.menge*w.Werkpreis(b.ware);if(!w.Verbrauchen(SchneiderRegel.Konto,b.ware,b.menge))return;
  SchneiderKassieren(wer,preis);ZunftGeflickt(a);schneider.genaeht++;
 }

 // ------------------------------------------------ Platz: Nähtisch an einer Hauswand, nicht an der Tür
 // Der Durchgang bei (7, 57) ist nachts schon eng (O136), dort arbeitet niemand zusätzlich.
 float schneiderSuche;List<Vector2> schneiderPlaetze;
 public Vector2 SchneiderTisch{get{var a=Schneider.person;SchneiderWand(a.Arbeitsort,out var wand,out _);return wand;}}
 // Punkt auf der nächsten Hauswand und Richtung von der Wand weg.
 static void SchneiderWand(Vector2 q,out Vector2 wand,out Vector2 ab){wand=q;ab=Vector2.up;float nah=1e9f;for(int i=0;i<HausAnzahl;i++){var p=HausPunkt(i,q,out float d);if(d<nah){nah=d;wand=p;ab=d>.01f?(q-p)/d:ab;}}}
 // Auch die Leute aus Dorfdienste.cs haben feste Plätze, der Wirt steht neben der Tür des Gasthauses.
 float DienstAbstand(Vector2 q){float d=1e9f;if(DorfdienstDa)for(int i=0;i<dienstPlatz.Length;i++)d=Mathf.Min(d,Vector2.Distance(q,DienstPlatz(i)));for(int i=0;i<lehrerOrt.Length;i++)if(AusbilderDa(i))d=Mathf.Min(d,Vector2.Distance(q,AusbilderOrt(i,out _)));return d;}
 // Am Feuer bei der Engstelle ist es nachts schon eng (O136): Morgens stand er dort dem Brückenbauer gegenüber, und beide
 // kamen den ganzen Tag nicht mehr vorbei (wirt-167). Er verbringt Abend und Nacht unter seinem Schutzdach.
 bool SchneiderBleibtDaheim(string id)=>id==SchneiderPerson&&Schneider.wohnt;
 // Verschließt er dort einen Durchgang? DorfVersperrt sieht nur 2,4 m weit und lehnt damit jede Lücke zwischen Wand und Baum ab,
 // auch wenn dahinter nur eine Sackgasse liegt. Hier zählt der Umkreis von 6 m: Er sperrt, wenn beide Seiten bis an dessen Rand führen (Karte: wirt-187).
 internal bool SchneiderSperrt(Vector2 q){
  const float zelle=.2f;const int weite=30,n=weite*2+1;var frei=new bool[n*n];var teil=new int[n*n];var stapel=new Stack<int>();
  Vector2 Ort(int i)=>new Vector2(i%n-weite,i/n-weite)*zelle;
  for(int i=0;i<frei.Length;i++){var o=Ort(i);frei[i]=o.magnitude<=weite*zelle&&BotPunkt(q+o);}
  float Fluten(int start,int nr){ // Rückgabe: wie weit reicht dieses Stück von ihm weg?
   float fern=0;stapel.Push(start);teil[start]=nr;
   while(stapel.Count>0){int i=stapel.Pop(),x=i%n,y=i/n;fern=Mathf.Max(fern,Ort(i).magnitude);
    for(int r=0;r<4;r++){int u=x+(r==0?1:r==1?-1:0),v=y+(r==2?1:r==3?-1:0);if(u<0||v<0||u>=n||v>=n)continue;int j=v*n+u;if(!frei[j]||teil[j]==nr||nr>1&&(teil[j]!=1||Ort(j).sqrMagnitude<DorfVorbei*DorfVorbei))continue;teil[j]=nr;stapel.Push(j);}}
   return fern;
  }
  int mitte=frei.Length/2;if(!frei[mitte])return true;Fluten(mitte,1);int seiten=0;
  for(int i=0,nr=2;i<frei.Length;i++)if(teil[i]==1&&Ort(i).sqrMagnitude>=DorfVorbei*DorfVorbei&&Fluten(i,nr++)>weite*zelle-.4f&&++seiten>1)return true;
  return false;
 }
 void SchneiderAnsiedeln(float dt){
  if((schneiderSuche-=dt)>0)return;schneiderSuche=1;Vector2? anker=null;foreach(var x in new[]{WirtPerson.Id,FeldPerson,SchmiedPerson.Id,MuellerPerson})if(!anker.HasValue)anker=DorfOrt(x);if(!anker.HasValue)return;
  if(schneiderPlaetze==null){
   schneiderPlaetze=new List<Vector2>();var markt=MarktPosition(0);
   for(int i=0;i<HausAnzahl;i++){var u=HausRechts(i);var v=HausVorn(i);var tuer=HausTuer(i);
    foreach(var (n,h,quer,breit) in new[]{(u,HausHalbe.x,v,HausHalbe.y),(-u,HausHalbe.x,v,HausHalbe.y),(v,HausHalbe.y,u,HausHalbe.x),(-v,HausHalbe.y,u,HausHalbe.x)})for(float s=-breit+1.15f;s<=breit-1.15f+.01f;s+=.3f){
     var q=HausOrt[i]+n*(h+.95f)+quer*s;if((q-tuer).sqrMagnitude>4.4f&&(q-new Vector2(7,57)).sqrMagnitude>36&&DienstAbstand(q)>2.6f&&WegleutePlatz(q)&&BotPunkt(q+n*.9f))schneiderPlaetze.Add(q);}}
   schneiderPlaetze.Sort((a,b)=>(a-markt).sqrMagnitude.CompareTo((b-markt).sqrMagnitude));}
  while(schneiderPlaetze.Count>0){var q=schneiderPlaetze[0];if(SchneiderSperrt(q)){schneiderPlaetze.RemoveAt(0);continue;}
   dorfSuchen=0;dorfRechnet=false;dorfTaktLetzt=null;bool da=DorfPfad(anker.Value,q,new List<Vector2>());if(dorfRechnet){dorfRechnet=false;return;}schneiderPlaetze.RemoveAt(0);if(!da)return;
   schneider.person=new Wegfach{id=SchneiderPerson,x=q.x,z=q.y,ax=q.x,az=q.y};schneider.wohnt=true;schneiderPlaetze=null;geaendert=true;SchneiderHindernis();return;}
  Ablauf.Log("Schneider: keine freie Hauswand gefunden");schneiderPlaetze=null;schneiderSuche=60;
 }

 // ------------------------------------------------ Tagwerk
 bool SchneiderArbeitet{get{
  if(!DorfArbeitszeit(SchneiderPerson))return false;if(!KetteSzene||!schneider.wohnt)return true;
  return !DorfFuehrt(SchneiderPerson)&&(schneider.person.Ort-schneider.person.Arbeitsort).sqrMagnitude<1;}}
 public bool SchneiderNaeht=>SchneiderDa&&!string.IsNullOrEmpty(Schneider.werk)&&SchneiderArbeitet;
 void SchneiderTick(float dt,float h){
  var w=KBuch;var d=Schneider;if(!SchneiderSpeicherOk||(KetteVersuch&2)!=0)return;
  if(w.Akt(SchneiderRegel.Konto)==null){
   if(!w.Akteur(SchneiderRegel.Konto,2,0,1,"schneiderei",null)){Ablauf.Log("Schneider: "+w.Grund);SchneiderSpeicherOk=false;return;}
   foreach(var q in new[]{KettenRegel.Wache,KettenRegel.Haushalt,Hof}){int n=Mathf.Min(SchneiderRegel.Startgeld-w.Geld(SchneiderRegel.Konto),w.Geld(q)-40);if(n>0)w.Uebertragen(q,SchneiderRegel.Konto,"",0,n);}
  }
  if(KetteOhne){if(Dorf==null)DorfLaden();bool nacht=DorfNacht;foreach(var a in Dorf.leute)ZunftTick(a,dt,!nacht&&DorfArbeitszeit(a.id)&&DorfStunde>=8,nacht,Mathf.Clamp01(KetteWetter.x));}
  if(KetteSzene&&!d.wohnt)SchneiderAnsiedeln(dt);
  if(d.takt!=w.Takt){d.takt=w.Takt;SchneiderStunde();}
  if(string.IsNullOrEmpty(d.werk)||!SchneiderArbeitet)return;
  if(d.werk=="kunde"&&!KundeWartet){d.werk="";d.arbeit=0;return;}
  float dauer=d.werk=="kunde"?d.kunde.stunden:SchneiderRegel.Stunden(d.werk);if((d.arbeit+=h)<dauer)return;string werk=d.werk,fuer=d.fuer;d.werk=d.fuer="";d.arbeit=0;geaendert=true;
  if(werk=="naehen"){if(w.Arbeiten(SchneiderRegel.Konto,Mathf.CeilToInt(SchneiderRegel.NaehStunden)))SchneiderFertig(fuer);}
  else if(werk=="kunde"){if(w.Arbeiten(SchneiderRegel.Konto,Mathf.Max(1,Mathf.CeilToInt(dauer))))KundeFertig();}
  else if(w.Produzieren(SchneiderRegel.Konto,werk,1,SchneiderPerson))BerufLernen(SchneiderPerson,SchneiderRegel.Beruf,1);
  SchneiderWaehlen();
 }
 // Einmal je Buchstunde: Schlingen, Einkauf, Notflicken, nächste Arbeit.
 void SchneiderStunde(){
  var w=KBuch;var d=schneider;const string k0=SchneiderRegel.Konto;
  if(d.tag!=w.Tag){d.tag=w.Tag;
   if(!KetteFehlt(0)&&KetteLos(w.Tag,23)<(KetteFehlt(KettenRegel.Gerber)?SchneiderRegel.SchlingenGlueck:ZeidelRegel.Schlingen)&&w.Bestand(KettenRegel.Forst,"fell")<SchneiderRegel.FellMax&&w.Fund(KettenRegel.Forst,"fell",1,"Fell aus der Schlinge am Waldrand")){
    if(w.Bestand(KettenRegel.Forst,"sehne")<=SchneiderRegel.SehneMax-2)w.Fund(KettenRegel.Forst,"sehne",2,"Sehnen aus der Schlinge am Waldrand");}}
  void Kauf(string von,string ware,int soll,int rest){int n=Mathf.Min(soll-w.Bestand(k0,ware),w.Frei(von,ware)-rest);n=Mathf.Min(n,w.Geld(k0)/Mathf.Max(1,w.Werkpreis(ware)));if(n>0)w.Direktkauf(k0,von,ware,n,w.Werkpreis(ware));}
  // Zwei Hanf bleiben immer beim Hof: Ohne sie flickt niemand das Fischernetz, und dann fehlt Essen.
  if(DorfArbeitszeit(SchneiderPerson)){
   if(w.Bestand(k0,"garn")<4)Kauf(KettenRegel.Ackerhof,"hanf",2,SchneiderRegel.NetzHanf);
   if(!KetteFehlt(KettenRegel.Gerber)&&w.Bestand(k0,"leder")<2)Kauf(KettenRegel.Gerberei,"leder",2,0);else if(w.Bestand(k0,"leder")<2){Kauf(KettenRegel.Forst,"fell",1,0);if(w.Bestand(k0,"fell")>0)Kauf(KettenRegel.Forst,"holz",1,2);}}
  for(int i=d.auftraege.Count-1;i>=0;i--){var x=d.auftraege[i];if(w.Takt-x.seit<SchneiderRegel.Notfrist)continue;var b=SchneiderBedarf(x.wer);if(w.Frei(k0,b.ware)>=b.menge)continue;
   var a=DorfPersonVon(x.wer);if(d.werk=="naehen"&&d.fuer==x.wer){d.werk=d.fuer="";d.arbeit=0;}d.auftraege.RemoveAt(i);if(a!=null)ZunftBehelf(a);d.behelf++;geaendert=true;KetteMelde("Dem Schneider fehlt "+(b.ware=="leder"?"Leder":"Garn")+". Er hat nur notdürftig geheftet.");}
  if(KundeWartet&&w.Takt-d.kunde.seit>=SchneiderRegel.Notfrist&&!KundeMaterialDa(d.kunde))KundeBehelf();
  if(string.IsNullOrEmpty(d.werk))SchneiderWaehlen();
 }
 void SchneiderWaehlen(){
  var w=KBuch;var d=schneider;const string k0=SchneiderRegel.Konto;
  if(KundeWartet&&KundeMaterialDa(d.kunde)&&w.ArbeitFrei(k0)>=Mathf.Max(1,Mathf.CeilToInt(d.kunde.stunden))){d.werk="kunde";return;}
  foreach(var x in d.auftraege){var b=SchneiderBedarf(x.wer);if(w.Frei(k0,b.ware)<b.menge||w.ArbeitFrei(k0)<SchneiderRegel.NaehStunden)continue;d.werk="naehen";d.fuer=x.wer;return;}
  foreach(var r in new[]{"spinnen","gerben"})if(w.Bestand(k0,r=="spinnen"?"garn":"leder")<(r=="spinnen"?6:3)&&w.KannProduzieren(k0,r,1,SchneiderPerson)){d.werk=r;return;}
 }
 public string SchneiderGrund{get{
  if(!SchneiderDa)return "";var d=Schneider;if(d.werk=="naehen")return "Flickt die Kleidung: "+DorfName(d.fuer);if(d.werk=="kunde")return "Näht an deinen Sachen";if(d.werk=="spinnen")return "Dreht Hanf zu Garn";if(d.werk=="gerben")return "Gerbt ein Fell";
  if(d.auftraege.Count>0){var b=SchneiderBedarf(d.auftraege[0].wer);return KBuch.Frei(SchneiderRegel.Konto,b.ware)<b.menge?"Wartet auf "+(b.ware=="leder"?"Leder":"Garn"):"Tagwerk geschafft";}return "Nichts zu flicken";}}
}
}
