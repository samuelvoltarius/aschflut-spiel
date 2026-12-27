using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Gemeinsame Störungsstelle: Jeder Betrieb, Weg oder Wagen meldet hier, was nicht mehr geht. Die Stelle besitzt
// weder Ware noch Gegenstand. Sie kennt Ursache, Ort, nötige Fähigkeit, Werkzeug und Material, führt Wissen über
// Weltfolgen, schickt vorhandene Personen los und teilt genau einen Lohn unter allen, die gearbeitet haben.
// Ob etwas wirklich behoben ist, sagt immer die Regel der Art am echten Gegenstand, nie der Arbeitsbalken allein.
[Serializable] public sealed class StoerungsAnteil {public string wer;public float sekunden;public int lohn;public bool bezahlt;}
[Serializable] public sealed class Stoerung {
 // Vom Melder zu setzen: id (eindeutig je Vorfall), art, Ort, arbeit in Sekunden. Der Rest ist freiwillig.
 public string id="",art="",betrieb="",ursache="",ware="",gegenstand="",beruf="",werkzeug="",material="";
 public int materialMenge,marktort=-1,lohn=12;public float x,z,arbeit=12;
 // Von der Stelle geführt. stand: 1 offen, 2 behoben, 3 abgeschlossen (alle Löhne gezahlt)
 public string geber="",helfer="",grund="";public int stand=1,vorgang;
 public float geleistet,seit,bekanntSeit=-1,behobenSeit;public bool materialDa,angenommen,spielerErfuhr;
 public List<StoerungsAnteil> anteile=new List<StoerungsAnteil>();
 public Vector2 Ort=>new Vector2(x,z);
}
[Serializable] public sealed class StoerungsStand {public int version=1;public float sturmZuletzt=-1;public List<Stoerung> liste=new List<Stoerung>();}
// Verhalten einer Art. Nur titel ist nötig; ohne die übrigen gilt: arbeit Sekunden vor Ort beheben die Störung.
public sealed class StoerungsRegel {
 public string art,titel,hinweis;public float reichweite=2.2f;public bool abwarten; // abwarten: niemand kann es beheben, nur die Zeit
 public Func<Stoerung,string> beschreibung;       // Satz einer Person, die es weiß
 public Func<Stoerung,Vector2> ort;               // bewegliche Gegenstände; sonst x,z
 public Func<Stoerung,Vector2,float> abstand;     // langgestreckte Gegenstände; sonst Entfernung zum Ort
 public Func<Stoerung,string,float,bool> arbeiten;// eigene Arbeit am Gegenstand; bucht den Anteil über StoerungAnteil selbst
 public Func<Stoerung,bool> geloest;              // Prüfung am echten Gegenstand
 public Action<Stoerung> behoben;                 // einmal nach der bestätigten Lösung
}
// Eine vorhandene Person, die nicht zu den Dorfbewohnern in Dorfleben.cs gehört. hin wird wiederholt gerufen, bis sie da ist.
public sealed class StoerungsHelfer {
 public string id,name;public string[] berufe,werkzeuge;
 public Func<Vector2?> ort;public Func<bool> frei;public Func<Stoerung,Vector2,bool> hin;public Action<string> heim;
}
public sealed partial class Chronik {public string stoerungen;}
public partial class Fahrt {
 public const string HaendlerPerson="haendler";
 const float StoerungBedenkzeit=45,StoerungVorrang=300; // so lange lassen Bewohner der Spielfigur den Vortritt
 StoerungsStand stoerungen;public bool StoerungSpeicherOk{get;private set;}=true;float stoerungTakt,stoerungLohnTakt;
 readonly Dictionary<string,StoerungsRegel> stoerungsRegeln=new Dictionary<string,StoerungsRegel>();
 readonly List<StoerungsHelfer> stoerungsHelfer=new List<StoerungsHelfer>();
 public StoerungsStand Stoerungen{get{if(stoerungen==null)StoerungLaden();return stoerungen;}}

 // ------------------------------------------------ Speichern
 void StoerungLaden(){
  StoerungSpeicherOk=true;stoerungen=new StoerungsStand();StoerungWegRegeln();StoerungWagenRegeln();StoerungGeleitRegeln();StoerungWegleuteRegeln();if(s==null||string.IsNullOrEmpty(s.stoerungen))return;
  StoerungsStand d=null;try{d=JsonUtility.FromJson<StoerungsStand>(s.stoerungen);}catch(Exception){}
  if(!StoerungGueltig(d)){StoerungSpeicherOk=false;Ablauf.Log("Störungen nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}stoerungen=d;
 }
 public void StoerungSichern(){if(StoerungSpeicherOk&&stoerungen!=null&&(stoerungen.liste.Count>0||stoerungen.sturmZuletzt>=0))s.stoerungen=JsonUtility.ToJson(stoerungen);}
 public static bool StoerungGueltig(StoerungsStand d){
  if(d==null||d.version!=1||d.liste==null||d.liste.Count>96||!DorfZahl(d.sturmZuletzt,-1,1e9f))return false;var ids=new HashSet<string>();
  foreach(var x in d.liste){
   if(x==null||string.IsNullOrEmpty(x.id)||!ids.Add(x.id)||string.IsNullOrEmpty(x.art)||x.stand<1||x.stand>3||x.lohn<0||x.lohn>1000||x.materialMenge<0||x.anteile==null||!SiedlungsPunktGueltig(x.Ort))return false;
   if(!DorfZahl(x.arbeit,0,1e6f)||!DorfZahl(x.geleistet,0,1e6f)||!DorfZahl(x.seit,0,1e9f)||!DorfZahl(x.bekanntSeit,-1,1e9f)||!DorfZahl(x.behobenSeit,0,1e9f))return false;
   foreach(var a in x.anteile)if(a==null||string.IsNullOrEmpty(a.wer)||!DorfZahl(a.sekunden,0,1e6f)||a.lohn<0||a.lohn>x.lohn)return false;
  }
  return true;
 }

 // ------------------------------------------------ Schnittstelle für Betriebe
 public void StoerungsRegelEintragen(StoerungsRegel r){var d=Stoerungen;if(r!=null&&!string.IsNullOrEmpty(r.art))stoerungsRegeln[r.art]=r;}
 public void StoerungHelferEintragen(StoerungsHelfer h){if(h==null||string.IsNullOrEmpty(h.id)||h.ort==null)return;stoerungsHelfer.RemoveAll(x=>x.id==h.id);stoerungsHelfer.Add(h);}
 public Stoerung StoerungVon(string id){foreach(var x in Stoerungen.liste)if(x.id==id)return x;return null;}
 public bool StoerungOffen(string id){var x=StoerungVon(id);return x!=null&&x.stand==1;}
 public bool StoerungAbwarten(Stoerung x)=>StoerungRegel(x)?.abwarten??false;
 StoerungsRegel StoerungRegel(Stoerung x)=>stoerungsRegeln.TryGetValue(x.art,out var r)?r:null;
 public Vector2 StoerungOrt(Stoerung x)=>StoerungRegel(x)?.ort?.Invoke(x)??x.Ort;
 public string StoerungTitel(Stoerung x)=>StoerungRegel(x)?.titel??"Etwas ist kaputt";
 public string StoerungText(Stoerung x)=>StoerungRegel(x)?.beschreibung?.Invoke(x)??(string.IsNullOrEmpty(x.ursache)?StoerungTitel(x)+".":x.ursache);
 // Meldet einen echten Vorfall. Dieselbe id liefert den vorhandenen Eintrag; niemand erfährt dadurch schon davon.
 public Stoerung StoerungMelden(Stoerung x){
  if(x==null||Folgen==null||!StoerungSpeicherOk||string.IsNullOrEmpty(x.id)||string.IsNullOrEmpty(x.art)||!SiedlungsPunktGueltig(x.Ort)||x.arbeit<0||x.lohn<0)return null;
  var alt=StoerungVon(x.id);if(alt!=null)return alt;
  var l=stoerungen.liste;if(l.Count>=64){int weg=l.FindIndex(q=>q.stand==3);if(weg<0)return null;l.RemoveAt(weg);}
  if(x.vorgang<=0){
   if(Folgen.Regel("stoerung.offen")==null){var r=new WeltfolgenRegel{name="stoerung.offen",eigenschaft="stoerung",objektMuster="*",neuerWert="offen",wirkung="betrieb",zielWert="behoben",hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=1,reichweite=30};r.handlungen.Add(new WeltfolgenHandlung{name="stoerung.beheben",art="selbsthilfe",dauer=0,fortschritt=1});Folgen.RegelEintragen(r);}
   x.vorgang=FolgenMeldeExterne("stoerung."+x.id,string.IsNullOrEmpty(x.betrieb)?"welt":x.betrieb,x.Ort,"stoerung."+x.id,"stoerung","heil","offen","stoerung."+x.id);if(x.vorgang<=0)return null;
  }
  x.stand=1;x.seit=FolgenZeit;x.bekanntSeit=-1;l.Add(x);geaendert=true;return x;
 }
 // Wer im Betrieb arbeitet und den Schaden selbst bemerkt, weiß davon. Der Ruf nach Hilfe geht dann von dieser Person aus.
 public bool StoerungBemerkt(string id,string wer){var x=StoerungVon(id);if(x==null||x.stand!=1||string.IsNullOrEmpty(wer)||Folgen==null)return false;Folgen.Beobachte(x.vorgang,wer,FolgenZeit,"vor ort");if(x.geber==""&&wer!="spieler"&&wer!=HaendlerPerson)StoerungGeber(x,wer);geaendert=true;return true;}
 // Grund für einen hohen Preis an diesem Ort, sonst leer.
 public string StoerungPreisgrund(int ort,string ware){foreach(var x in Stoerungen.liste)if(x.stand==1&&x.marktort==ort&&x.ware==ware)return StoerungTitel(x);return "";}
 // Zettel am Wegweiser: nur gemeldete Sperren in der Nähe, also solche, von denen im Dorf jemand weiß.
 public string StoerungAushang(Vector2 tafel){string t="";foreach(var x in Stoerungen.liste)if(x.stand==1&&x.geber!=""&&(x.art==StoerungWegstamm||x.art==StoerungWasser||x.art==StoerungSchlamm||x.art==StoerungBruecke)&&(x.Ort-tafel).sqrMagnitude<14400)t+="\nAushang: "+StoerungTitel(x)+", "+Mathf.RoundToInt(Vector2.Distance(x.Ort,tafel)/5)*5+" m von hier";return t;}
 public bool StoerungWeiss(string wer,Stoerung x)=>x!=null&&Folgen!=null&&Folgen.Weiss(wer,x.vorgang);

 // ------------------------------------------------ Arbeiten: gleiche Bedingungen für Spielfigur und Bewohner
 static readonly Dictionary<string,(string[] berufe,string[] werkzeuge)> stoerungDorfkoennen=new Dictionary<string,(string[],string[])>{
  {FeldPerson,(new[]{"holzfaeller","knecht","stallknecht"},new[]{"axt","schaufel","seil"})},
  {SchmiedPerson.Id,(new[]{"schmied","stellmacher","holzfaeller"},new[]{"axt","hammer","zange"})},
  {WirtPerson.Id,(new[]{"wirt","stallknecht"},new[]{"seil","eimer"})},
  {MuellerPerson,(new[]{"mueller","knecht"},new[]{"schaufel","seil"})},
  {WegmacherPerson,(new[]{"wegmacher","holzfaeller","knecht"},new[]{"axt","schaufel","seil","brechstange"})},
  {BrueckenbauerPerson,(new[]{"brueckenbauer","stellmacher"},new[]{"axt","hammer","seil"})},
  {Vorortkraft.Id,(new[]{"lagermeister","knecht","holzfaeller"},new[]{"axt","seil","schaufel"})}};
 StoerungsHelfer StoerungHelfer(string id){foreach(var h in stoerungsHelfer)if(h.id==id)return h;return null;}
 bool StoerungKann(string wer,Stoerung x){
  if(StoerungAbwarten(x))return false;
  if(x.art==StoerungGeleit&&wer==Vorortkraft.Id)return false; // nimmt die Ware am Ziel an und kann nicht zugleich mitgehen
  if(wer=="spieler"||wer==HaendlerPerson)return true;string[] b,w;var h=StoerungHelfer(wer);
  if(h!=null){b=h.berufe;w=h.werkzeuge;}else if(stoerungDorfkoennen.TryGetValue(wer,out var d)){b=d.berufe;w=d.werkzeuge;}else return false;
  return (x.beruf==""||b!=null&&Array.IndexOf(b,x.beruf)>=0)&&(x.werkzeug==""||w!=null&&Array.IndexOf(w,x.werkzeug)>=0);
 }
 public string StoerungName(string wer)=>wer=="spieler"?"du":wer==HaendlerPerson?"Händler":StoerungHelfer(wer)?.name??DorfName(wer);
 Vector2? StoerungPersonOrt(string wer)=>wer=="spieler"?p.ort:wer==HaendlerPerson?(Markt.routen.Count>0?Handelsposition(Markt.routen[0]):HaendlerStandort()):StoerungHelfer(wer)?.ort()??DorfOrt(wer);
 float StoerungAbstand(Stoerung x,Vector2 q)=>StoerungRegel(x)?.abstand?.Invoke(x,q)??Vector2.Distance(q,StoerungOrt(x));
 // Das Material kommt aus der Tasche des Helfenden, dem Betrieb oder dem Dorfhaushalt und wird genau einmal verbraucht.
 bool StoerungMaterial(Stoerung x,string wer){
  if(x.materialDa||x.material==""||x.materialMenge<=0)return true;if(wer==HaendlerPerson){x.materialDa=true;return true;} // ein Brett vom eigenen Wagen
  var w=Wirtschaft?.buch;if(w==null)return false;
  foreach(var konto in new[]{wer,x.betrieb,"dorf.haushalt"})if(!string.IsNullOrEmpty(konto)&&(wer!="spieler"||konto==wer||konto==x.betrieb)&&w.Akt(konto)!=null&&w.Frei(konto,x.material)>=x.materialMenge&&w.Verbrauchen(konto,x.material,x.materialMenge)){x.materialDa=true;geaendert=true;return true;}
  // Hat der Haushalt nichts, kauft er es bei einem Betrieb im Ort: Ware gegen Münzen, nichts entsteht neu.
  if(wer!="spieler"&&w.Akt("dorf.haushalt")!=null)foreach(var v in w.Akteure){
   if(v.Ort!=0||v.Spieler||v.Id=="dorf.haushalt"||v.Betrieb=="personenkonto"||w.Frei(v.Id,x.material)<x.materialMenge)continue;int preis=w.Preis(0,x.material)*x.materialMenge;if(w.Geld("dorf.haushalt")<preis)break;
   if(!w.Uebertragen(v.Id,"dorf.haushalt",x.material,x.materialMenge,0))continue;if(preis>0)w.Uebertragen("dorf.haushalt",v.Id,"",0,preis);if(w.Verbrauchen("dorf.haushalt",x.material,x.materialMenge)){x.materialDa=true;geaendert=true;return true;}break;}
  x.grund="Es fehlt: "+x.materialMenge+" × "+x.material;return false;
 }
 public bool StoerungArbeiten(string id,string wer,float dt){
  var x=StoerungVon(id);if(x==null||x.stand!=1||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt)||!StoerungKann(wer,x))return false;
  if(wer=="spieler"&&(p.hp<=0||k.gefahr>0))return false;var r=StoerungRegel(x);var o=StoerungPersonOrt(wer);if(!o.HasValue||StoerungAbstand(x,o.Value)>(r?.reichweite??2.2f))return false;
  if(!StoerungMaterial(x,wer))return false;Folgen.Beobachte(x.vorgang,wer,FolgenZeit,"arbeit vor ort");
  if(r?.arbeiten!=null){if(!r.arbeiten(x,wer,dt))return false;}else{float d=Mathf.Min(Mathf.Min(dt,2),Mathf.Max(0,x.arbeit-x.geleistet));x.geleistet+=d;StoerungAnteil(x,wer,d);}
  StoerungPruefen(x,wer);geaendert=true;return true;
 }
 public void StoerungAnteil(Stoerung x,string wer,float sekunden){if(x==null||sekunden<=0)return;var a=x.anteile.Find(q=>q.wer==wer);if(a==null)x.anteile.Add(a=new StoerungsAnteil{wer=wer});a.sekunden+=sekunden;if(wer=="spieler")x.angenommen=true;}
 // Schließt nur ab, was am echten Gegenstand behoben ist.
 bool StoerungPruefen(Stoerung x,string wer=""){
  if(x.stand!=1)return true;var r=StoerungRegel(x);if(!(r?.geloest!=null?r.geloest(x):x.arbeit>0&&x.geleistet>=x.arbeit-.001f))return false;
  x.stand=2;x.behobenSeit=FolgenZeit;x.grund="";var v=Folgen.Vorgang(x.vorgang);
  if(v!=null&&!v.verifiziert&&v.regel=="stoerung.offen"){int h=Folgen.HandlungId(x.vorgang,"stoerung.beheben");if(h>0)Folgen.Ausfuehren(h,string.IsNullOrEmpty(wer)?"welt":wer,new WeltfolgenKoennen{ort=x.Ort,personal=1,verfuegbareZeit=-1},FolgenZeit,"fertig");Folgen.BehebungBestaetigen(x.vorgang,"behoben",FolgenZeit,"system.stoerung");}
  // Ein Lohn für alle zusammen, nach geleisteter Zeit. Der Händler und der Betrieb selbst arbeiten für sich;
  // einen öffentlichen Weg bezahlt der Dorfhaushalt auch dem, der ihn gemeldet hat.
  float summe=0;var bezahlt=x.anteile.FindAll(a=>a.wer!=HaendlerPerson&&(a.wer!=x.geber||x.betrieb=="")&&a.sekunden>0);foreach(var a in bezahlt)summe+=a.sekunden;
  bezahlt.Sort((a,b)=>b.sekunden.CompareTo(a.sekunden));int rest=x.lohn;foreach(var a in bezahlt){a.lohn=Mathf.FloorToInt(x.lohn*a.sekunden/summe);rest-=a.lohn;}
  for(int i=0;i<bezahlt.Count&&rest>0;i=(i+1)%bezahlt.Count){bezahlt[i].lohn++;rest--;}
  if(x.anteile.Exists(a=>a.wer=="spieler"))x.spielerErfuhr=true;
  foreach(var a in x.anteile)if(a.wer!=HaendlerPerson)foreach(var id in dorfIds){var o=DorfOrt(id);if(id!=a.wer&&o.HasValue&&!DorfSchlaeft(id)&&BedarfSichtbar(o.Value,x.Ort))DorfErinnere(id,a.wer,a.wer=="spieler"?"hast mit angepackt: "+StoerungTitel(x):"hat mit angepackt: "+StoerungTitel(x),6,"stoerung."+x.id+"."+a.wer);}
  r?.behoben?.Invoke(x);geaendert=true;return true;
 }

 // ------------------------------------------------ Lohn: immer aus der Kasse des Auftraggebers, je Anteil einmal
 bool StoerungZahle(Stoerung x,StoerungsAnteil a){
  if(a.bezahlt)return true;if(a.lohn<=0){a.bezahlt=true;return true;}var w=Wirtschaft?.buch;if(w==null||x.geber=="")return false;
  if(a.wer==x.geber){if(w.Akt(a.wer)==null&&!w.Akteur(a.wer,0,0,1,"personenkonto",a.wer)||!w.Uebertragen("dorf.haushalt",a.wer,"",0,a.lohn))return false;a.bezahlt=true;geaendert=true;return true;}
  if(!AuftragKasse(x.geber,a.lohn)||w.Geld(x.geber)<a.lohn)return false;
  if(a.wer=="spieler"){if(!w.SpielAuszahlung(x.geber,a.lohn,ref Markt.muenzen))return false;AuftragEP();}
  else{if(w.Akt(a.wer)==null&&!w.Akteur(a.wer,0,0,1,"personenkonto",a.wer))return false;if(!w.Uebertragen(x.geber,a.wer,"",0,a.lohn))return false;}
  a.bezahlt=true;geaendert=true;return true;
 }
 void StoerungLoehne(){
  foreach(var x in stoerungen.liste){if(x.stand!=2)continue;bool alle=true;
   foreach(var a in x.anteile){if(a.bezahlt)continue;var d=DorfPersonVon(a.wer);if(a.wer=="spieler"&&a.lohn>0||a.wer!="spieler"&&d!=null&&d.stufe>0||!StoerungZahle(x,a))alle=false;}
   if(alle){x.stand=3;geaendert=true;}}
 }

 // ------------------------------------------------ Wissen: nur Sicht und Gespräch
 void StoerungGeber(Stoerung x,string wer){x.geber=wer;x.bekanntSeit=FolgenZeit;DorfErinnere(wer,"","weiß: "+StoerungTitel(x),0,"stoerung."+x.id);geaendert=true;}
 void StoerungTick(float dt){
  if(!g.Bruch||probe||dt<=0||Folgen==null)return;var d=Stoerungen;if(!StoerungSpeicherOk)return;StoerungSpielerTick(dt);GeleitSpielerSchritt(dt);StoerungWegTick(dt);StoerungHelferTick(dt);
  stoerungTakt-=dt;if(stoerungTakt>0)return;stoerungTakt=1;
  bool haendlerDa=Markt.routen.Count==0;var stand=haendlerDa?HaendlerStandort():Handelsposition(Markt.routen[0]);bool haendlerWeiss=false;
  foreach(var x in d.liste){
   if(x.stand==2&&!x.spielerErfuhr&&StoerungWeiss("spieler",x)&&BedarfSichtbar(p.ort,StoerungOrt(x))){x.spielerErfuhr=true;geaendert=true;}
   if(x.stand!=1||StoerungPruefen(x))continue;var ort=StoerungOrt(x);
   if(p.hp>0&&!StoerungWeiss("spieler",x)&&BedarfSichtbar(p.ort,ort))Folgen.Beobachte(x.vorgang,"spieler",FolgenZeit,"sicht vor ort");
   foreach(var id in dorfIds){var o=DorfOrt(id);if(id==VesperPerson||id==StoerungProbeVerhindert||!o.HasValue||DorfSchlaeft(id))continue;if(!StoerungWeiss(id,x)&&BedarfSichtbar(o.Value,ort))Folgen.Beobachte(x.vorgang,id,FolgenZeit,"sicht vor ort");if(x.geber==""&&StoerungWeiss(id,x))StoerungGeber(x,id);}
   foreach(var h in stoerungsHelfer){var o=h.ort();if(o.HasValue&&!StoerungWeiss(h.id,x)&&BedarfSichtbar(o.Value,ort))Folgen.Beobachte(x.vorgang,h.id,FolgenZeit,"sicht vor ort");}
   haendlerWeiss|=StoerungWeiss(HaendlerPerson,x);
  }
  // Der Händler erzählt, was ihn aufgehalten hat, aber nur Leuten, die wirklich bei ihm stehen.
  if(haendlerWeiss){if(p.hp>0&&BedarfKontakt(p.ort,stand,4))Folgen.Begegnung(HaendlerPerson,"spieler",FolgenZeit);foreach(var id in dorfIds){var o=DorfOrt(id);if(id!=VesperPerson&&o.HasValue&&!DorfSchlaeft(id)&&BedarfKontakt(o.Value,stand,haendlerDa?6:4))Folgen.Begegnung(HaendlerPerson,id,FolgenZeit);}}
  foreach(var h in stoerungsHelfer){var o=h.ort();if(!o.HasValue)continue;foreach(var id in dorfIds){var q=DorfOrt(id);if(id!=VesperPerson&&q.HasValue&&!DorfSchlaeft(id)&&BedarfKontakt(o.Value,q.Value,3.5f))Folgen.Begegnung(id,h.id,FolgenZeit);}}
  if((stoerungLohnTakt-=1)<=0){stoerungLohnTakt=5;StoerungLoehne();}
 }

 // ------------------------------------------------ Bewohner: hingehen, um Hilfe bitten, nachfragen
 bool StoerungBesetzt(Stoerung x){foreach(var a in Dorf.leute)if(a.zweck==Dorfzweck.Richten&&a.partner==x.id&&a.stufe<3)return true;return StoerungHelfer(x.helfer)!=null;}
 bool StoerungReif(Stoerung x)=>x.bekanntSeit>=0&&FolgenZeit-x.bekanntSeit>=(x.angenommen?StoerungVorrang:StoerungBedenkzeit);
 public string StoerungProbeVerhindert=""; // nur für Proben: diese Person sieht den Schaden nicht selbst und kann nicht kommen
 bool StoerungEntscheide(DorfPerson a,Vector2 ort){
  if(a.id==StoerungProbeVerhindert)return false;
  if(stoerungen==null||!StoerungSpeicherOk||stoerungen.liste.Count==0||!DorfTaktFrei(a.id+".stoerung",3))return false;
  foreach(var x in stoerungen.liste){
   if(x.stand!=1||!StoerungWeiss(a.id,x)||x.art==StoerungGeleit&&Markt.routen.Count!=0)continue;bool kann=StoerungKann(a.id,x);
   if(kann&&StoerungReif(x)&&!StoerungBesetzt(x)&&!StoerungFachmannFrei(x)&&DorfTaktFrei(a.id+".richten."+x.id,20)){
    // Werkzeug und Material nimmt die Person beim Losgehen mit.
    if(!StoerungMaterial(x,a.id))continue;
    if(DorfZiel(a,ort,StoerungOrt(x),1.1f,Dorfzweck.Richten,x.id,StoerungTitel(x))){x.helfer="";x.grund="";DorfSage(a.id,"Ich kümmere mich darum.");return true;}if(StoerungRechnet(a))return false;x.grund=DorfName(a.id)+" findet keinen Weg dorthin";}
   // Wer es selbst nicht kann, sucht eine Fachkraft auf und erzählt ihr davon.
   if(!kann&&!StoerungAbwarten(x)&&x.geber==a.id&&DorfAnzahl(Dorfzweck.Nachfragen)==0&&DorfTaktFrei(a.id+".bitte."+x.id,25)){
    string wer=null;float nah=8100;foreach(var id in dorfIds){var o=DorfOrt(id);if(id==a.id||!o.HasValue||!StoerungKann(id,x)||StoerungWeiss(id,x)||DorfSchlaeft(id)||(o.Value-ort).sqrMagnitude>=nah)continue;nah=(o.Value-ort).sqrMagnitude;wer=id;}
    foreach(var h in stoerungsHelfer){var o=h.ort();if(o.HasValue&&StoerungKann(h.id,x)&&!StoerungWeiss(h.id,x)&&(o.Value-ort).sqrMagnitude<nah){nah=(o.Value-ort).sqrMagnitude;wer=h.id;}}
    if(wer!=null&&DorfZiel(a,ort,StoerungPersonOrt(wer).Value,1.4f,Dorfzweck.Nachfragen,wer,"Bittet um Hilfe: "+StoerungTitel(x)))return true;if(StoerungRechnet(a))return false;
   }
  }
  // Der Wagen steht beladen wieder am Markt: das fällt auf, und jemand fragt nach.
  if(Markt.routen.Count==0&&DorfAnzahl(Dorfzweck.Nachfragen)==0){var h=HaendlerStandort();if((h-ort).sqrMagnitude<8100)foreach(var x in stoerungen.liste)if(x.stand==1&&x.geber==""&&StoerungWeiss(HaendlerPerson,x)&&DorfTaktFrei(a.id+".frage",20)&&DorfZiel(a,ort,h,1.6f,Dorfzweck.Nachfragen,HaendlerPerson,"Fragt, warum die Lieferung ausbleibt"))return true;}
  StoerungRechnet(a);return false;
 }
 // Der Weg wird noch gesucht: im nächsten Bild dieselbe Frage, nicht erst nach der Sperrzeit.
 bool StoerungRechnet(DorfPerson a){if(dorfRechnet)dorfTakt.Remove(a.id+".stoerung");return dorfRechnet;}
 bool StoerungFachmannFrei(Stoerung x){if(x.bekanntSeit>=0&&FolgenZeit-x.bekanntSeit>StoerungVorrang)return false;foreach(var h in stoerungsHelfer)if(StoerungKann(h.id,x)&&StoerungWeiss(h.id,x)&&(h.frei==null||h.frei()))return true;return false;}
 // Vor dem Wagenkasten oder einer anderen Person ist Schluss: wer in Arbeits- oder Sprechweite steht, ist angekommen.
 bool StoerungNahGenug(DorfPerson a,Vector2 ort){
  if(a.zweck==Dorfzweck.Richten){var x=StoerungVon(a.partner);return x!=null&&StoerungAbstand(x,ort)<=Mathf.Min(1.8f,(StoerungRegel(x)?.reichweite??2.2f)-.3f);}
  if(a.zweck!=Dorfzweck.Nachfragen)return false;var o=StoerungPersonOrt(a.partner);return o.HasValue&&(o.Value-ort).sqrMagnitude<4&&BedarfKontakt(ort,o.Value,2);}
 void StoerungNachgefragt(DorfPerson a,Vector2 ort){
  var o=StoerungPersonOrt(a.partner);if(!o.HasValue||!BedarfKontakt(ort,o.Value,4))return;Folgen?.Begegnung(a.id,a.partner,FolgenZeit);
  DorfSage(a.id,a.partner==HaendlerPerson?"Warum bist du zurück? Wir warten auf die Ware!":"Wir brauchen dich. Kannst du helfen?");
 }
 bool StoerungRichten(DorfPerson a,float dt){if(GeleitPflicht(a))return GeleitSchritt(a,dt);if(DorfNacht)return false;if(!StoerungArbeiten(a.partner,a.id,dt))return false;a.bis=k.zeit+2;return StoerungOffen(a.partner);}
 // Personen anderer Betriebe laufen selbst; die Stelle sagt nur wohin und wann Schluss ist.
 void StoerungHelferTick(float dt){
  foreach(var h in stoerungsHelfer){
   Stoerung eigen=null;foreach(var x in stoerungen.liste)if(x.helfer==h.id){if(x.stand==1)eigen=x;else{x.helfer="";h.heim?.Invoke("Erledigt: "+StoerungTitel(x));}}
   if(eigen!=null){if(StoerungArbeiten(eigen.id,h.id,dt))continue;if(h.hin==null||!h.hin(eigen,StoerungOrt(eigen))){eigen.helfer="";h.heim?.Invoke("Weg versperrt oder verhindert");dorfTakt[h.id+".richten"]=k.zeit+30;}continue;}
   if(h.hin==null||h.frei!=null&&!h.frei()||dorfTakt.TryGetValue(h.id+".richten",out var ab)&&k.zeit<ab&&ab-k.zeit<=30)continue;
   foreach(var x in stoerungen.liste)if(x.stand==1&&x.geber!=""&&StoerungReif(x)&&StoerungKann(h.id,x)&&StoerungWeiss(h.id,x)&&!StoerungBesetzt(x)){if(h.hin(x,StoerungOrt(x))){x.helfer=h.id;geaendert=true;}else dorfTakt[h.id+".richten"]=k.zeit+30;break;}
  }
 }

 // ------------------------------------------------ Spielfigur
 string stoerungArbeit="";
 public Stoerung StoerungHier(){Stoerung best=null;float nah=1e9f;foreach(var x in Stoerungen.liste){if(x.stand!=1||x.art==StoerungWegstamm||x.art==StoerungGeleit||StoerungAbwarten(x)&&!StoerungWeiss("spieler",x))continue;float d=StoerungAbstand(x,p.ort);if(d<=(StoerungRegel(x)?.reichweite??2.2f)&&d<nah){nah=d;best=x;}}return best;}
 public bool StoerungArbeitStart(string id){var x=StoerungVon(id);if(x==null||x.stand!=1||p.hp<=0||k.gefahr>0)return false;stoerungArbeit=id;return true;}
 void StoerungSpielerTick(float dt){if(stoerungArbeit!=""&&!StoerungArbeiten(stoerungArbeit,"spieler",dt))stoerungArbeit="";}
 bool StoerungsGespraech(string id,out string rede){
  rede=null;if(Folgen==null||Stoerungen==null||!StoerungSpeicherOk||Stoerungen.liste.Count==0)return false;
  foreach(var x in stoerungen.liste){
   var a=x.anteile.Find(q=>q.wer=="spieler");
   if(x.stand==2&&a!=null&&!a.bezahlt&&(x.geber==id||x.geber==""||!AuftragErreichbar(x.geber))){
    if(x.geber=="")StoerungGeber(x,id);Folgen.Begegnung("spieler",id,FolgenZeit);if(!StoerungZahle(x,a)){if(!DorfTaktFrei(id+".schuld",30))continue;rede="Du hast geholfen, das weiß ich. "+a.lohn+" Münzen schulde ich dir, sobald Geld in der Kasse ist.";return true;}
    DorfErinnere(id,"spieler","hast angepackt: "+StoerungTitel(x),8,"stoerung."+x.id+".dank");rede="Das ist wieder in Ordnung, dank dir. Hier sind "+a.lohn+" Münzen"+(x.anteile.FindAll(q=>q.lohn>0).Count>1?", dein Anteil.":".");return true;}
   if(!StoerungWeiss("spieler",x)&&!StoerungWeiss(id,x))continue;
   if(x.stand>=2){if(x.spielerErfuhr||!StoerungWeiss("spieler",x)||x.geber!=id&&!x.anteile.Exists(q=>q.wer==id))continue;x.spielerErfuhr=true;string wer=x.anteile.Count>0?StoerungName(x.anteile[0].wer):"Jemand";AuftragPost("stoerung."+x.id,"Es ist erledigt. Geholfen hat: "+wer+".",DorfName(id));rede=(x.anteile.Count>0&&x.anteile[0].wer==id?"Das habe ich schon erledigt.":"Das hat sich erledigt. Geholfen hat: "+wer+".");return true;}
   bool neuFuerId=!StoerungWeiss(id,x);if(!neuFuerId&&x.angenommen||!Angeboten(id,x.id)&&!DorfTaktFrei(id+".erzaehlt."+x.id,60))continue;
   Folgen.Begegnung(id,"spieler",FolgenZeit);if(x.geber=="")StoerungGeber(x,id);AuftragPost("stoerung."+x.id,StoerungText(x),DorfName(id));
   if(StoerungAbwarten(x)){rede=(neuFuerId?"Das wusste ich noch nicht. ":"")+StoerungText(x);return true;}
   if(x.angenommen){rede="Gut, dass du es sagst.";return true;}
   if(Zusage(id,x.id)){x.angenommen=true;AuftragPost("stoerung."+x.id,"Du hast zugesagt.",DorfName(id));rede="Danke. "+(x.lohn>0?x.lohn+" Münzen teilen sich alle, die mit anpacken.":"Das hilft uns allen.");geaendert=true;return true;}
   rede=(neuFuerId?"Das wusste ich noch nicht. ":"")+StoerungText(x)+" Hilfst du? Noch einmal "+TasteAnsprechen+" für Ja.";return true;
  }
  return false;
 }
 void StoerungZeilen(List<AuftragsZeile> l){
  if(Folgen==null||Stoerungen==null)return;
  foreach(var x in stoerungen.liste){
   if(!StoerungWeiss("spieler",x)&&!x.angenommen)continue;var a=x.anteile.Find(q=>q.wer=="spieler");bool geloest=x.stand>=2&&x.spielerErfuhr;
   int stand=geloest?a!=null?3:5:x.angenommen?1:0;string geber=x.geber==""||!StoerungWeiss(x.geber,x)?"Eigene Beobachtung":StoerungName(x.geber);string gemeinsam="";foreach(var q in x.anteile)if(q.wer!="spieler")gemeinsam+=(gemeinsam==""?"":", ")+StoerungName(q.wer);
   l.Add(Zeile(new AuftragsZeile{id="stoerung."+x.id,art=Auftragsart.Wiederholbar,titel=StoerungTitel(x),geber=geber,voraussetzung=StoerungText(x),stand=stand,ort=StoerungOrt(x),pausierbar=stand==1,
     naechstes=geloest?a!=null&&!a.bezahlt?"Hol deinen Lohn ab bei: "+(x.geber==""?"einem Bewohner":geber)+".":"Nichts mehr zu tun.":StoerungAbwarten(x)?"Abwarten oder einen anderen Weg nehmen.":x.material!=""&&!x.materialDa?"Bring "+x.materialMenge+" × "+x.material+" mit und pack an.":StoerungRegel(x)?.hinweis??"Geh hin und pack an, oder sag einer Fachkraft Bescheid.",
     lohn=a!=null&&x.stand>=2?a.lohn+" Münzen für deinen Anteil":x.lohn>0?x.lohn+" Münzen, geteilt nach Arbeit":"Dank und Vertrauen",empfaenger=a==null?"Wer mit anpackt":a.bezahlt?"Du hast ihn erhalten":x.stand>=2?"Steht dir zu":"Du und wer mithilft",
     alternativen=StoerungAbwarten(x)?"Beheben kann das niemand, es vergeht von selbst.":"Bewohner mit passendem Werkzeug kümmern sich auch selbst darum.",welt=geloest?gemeinsam==""?"Erledigt.":"Erledigt. Geholfen hat auch: "+gemeinsam+".":"Noch nicht behoben."},
    new[]{"Davon erfahren","Schaden beheben"},new[]{true,geloest},null,""));
  }
 }
}
}
