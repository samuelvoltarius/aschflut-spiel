using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Z71: Volk, Herkunft, Gilde, Bekanntheit, Bürgerrecht und Interessengruppe bleiben getrennt.
// Ansehen gilt je Gruppe UND Ort. Eine Tat ändert es erst dort, wo ein Zeuge oder ein angekommener
// Bericht davon weiß. Kein Ansehen sperrt je die Haupthandlung, Quellen, Wege oder die Schmiede.
[Serializable] public sealed class AnsehenKunde {public int ort;public float zeit;public string quelle;public bool gewertet;}
[Serializable] public sealed class AnsehenTat {
 public string id,opfer,was;public int art,absicht,ort,schwere,status,schaden,bezahlt; // status 0 gültig, 1 gesühnt, 2 nach Einspruch neu bewertet
 public bool einspruch;public float zeit;public List<string> zeugen=new List<string>();public List<AnsehenKunde> kunde=new List<AnsehenKunde>();
}
[Serializable] public sealed class AnsehenWert {public string gruppe;public int ort,wert;}
[Serializable] public sealed class AnsehenTraeger {public int reise,von,nach;public float ab;} // ein Händler nimmt mit, was bei der Abfahrt bekannt war
[Serializable] public sealed class AnsehenStand {
 public int version=1,folge=1;public string gilde="";public List<AnsehenTat> taten=new List<AnsehenTat>();public List<AnsehenWert> werte=new List<AnsehenWert>();
 public List<AnsehenTraeger> traeger=new List<AnsehenTraeger>();public List<int> buerger=new List<int>();public List<string> gebucht=new List<string>();public float lehreAb;
}
public static class Tatart {public const int Hilfe=0,Diebstahl=1,Schaden=2,Verteidigung=3;public static readonly string[] Namen={"Hilfe","Diebstahl","Sachschaden","Verteidigung"};}
public static class Tatabsicht {public const int Absicht=0,Unfall=1,Auftrag=2,Bergung=3;public static readonly string[] Namen={"mit Absicht","Unfall","im Auftrag","berechtigte Bergung"};}
public sealed class Interessengruppe {public string id,name,ziel,aufgabe,lehre;public int[] schwere;public string[] titel;}
public sealed partial class Chronik {public string ansehen;}
public partial class Fahrt {
 public AnsehenStand Ruf{get;private set;}public bool RufSpeicherOk{get;private set;}=true;
 // Gewicht einer Tat je Gruppe: Hilfe, Diebstahl, Schaden, Verteidigung.
 public static readonly Interessengruppe[] Gruppen={
  new Interessengruppe{id="zunft",name="Schmiedezunft",ziel="Gutes Werkzeug, heile Häuser, ehrlicher Handel.",aufgabe="Schäden ersetzen, Werkstätten versorgen, Probestücke zeigen.",lehre="Lehrstunde beim Schmied",schwere=new[]{8,-14,-16,4},titel=new[]{"Unbekannt","Zuträger der Zunft","Geselle der Zunft","Freund der Esse"}},
  new Interessengruppe{id="faehre",name="Fährleute",ziel="Offene Wege, pünktliche Wagen, niemand bleibt zurück.",aufgabe="Vermisste suchen, steckende Wagen anschieben, Lieferungen ersetzen.",lehre="Wegkunde beim Lagermeister",schwere=new[]{12,-10,-6,6},titel=new[]{"Unbekannt","Weggefährte","Lotse","Stimme am Steg"}},
  new Interessengruppe{id="wache",name="Ortswache",ziel="Ruhige Nächte und Recht ohne Willkür.",aufgabe="Bewohner verteidigen, Vorfälle melden, Streit schlichten.",lehre="Schildwacht beim Schmied",schwere=new[]{5,-16,-12,12},titel=new[]{"Unbekannt","Helfer der Wache","Wächter","Schild des Ortes"}}};
 static readonly int[] titelAb={0,15,40,75};
 void RufLaden(){
  RufSpeicherOk=true;Ruf=new AnsehenStand();if(string.IsNullOrEmpty(s.ansehen))return;AnsehenStand d=null;try{d=JsonUtility.FromJson<AnsehenStand>(s.ansehen);}catch(Exception){}
  if(!RufGueltig(d)){RufSpeicherOk=false;Ablauf.Log("Ansehen nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}Ruf=d;
 }
 public void RufSichern(){if(RufSpeicherOk&&Ruf!=null&&(Ruf.taten.Count>0||Ruf.werte.Count>0||Ruf.buerger.Count>0||Ruf.gilde!=""||Ruf.traeger.Count>0))s.ansehen=JsonUtility.ToJson(Ruf);}
 public static bool RufGueltig(AnsehenStand d){
  if(d==null||d.version!=1||d.folge<1||d.taten==null||d.werte==null||d.traeger==null||d.buerger==null||d.gebucht==null||d.taten.Count>256||d.werte.Count>64||d.traeger.Count>64||d.gebucht.Count>1024)return false;var ids=new HashSet<string>();
  foreach(var t in d.taten){if(t==null||string.IsNullOrEmpty(t.id)||!ids.Add(t.id)||t.art<0||t.art>3||t.absicht<0||t.absicht>3||t.schwere<1||t.schwere>3||t.status<0||t.status>2||t.schaden<0||t.bezahlt<0||t.zeugen==null||t.kunde==null)return false;foreach(var x in t.kunde)if(x==null||x.ort<0||x.ort>4)return false;}
  foreach(var w in d.werte)if(w==null||GruppeVon(w.gruppe)==null||w.ort<0||w.ort>4||w.wert<-100||w.wert>100)return false;foreach(var x in d.traeger)if(x==null)return false;if(d.gilde==null)d.gilde="";return true;
 }
 public static Interessengruppe GruppeVon(string id){foreach(var x in Gruppen)if(x.id==id)return x;return null;}
 AnsehenStand RufDa(){if(Ruf==null)RufLaden();return Ruf;}
 public int RufWert(string gruppe,int ort){foreach(var w in RufDa().werte)if(w.gruppe==gruppe&&w.ort==ort)return w.wert;return 0;}
 void RufAendern(string gruppe,int ort,int um){if(um==0)return;foreach(var w in Ruf.werte)if(w.gruppe==gruppe&&w.ort==ort){w.wert=Mathf.Clamp(w.wert+um,-100,100);geaendert=true;return;}Ruf.werte.Add(new AnsehenWert{gruppe=gruppe,ort=ort,wert=Mathf.Clamp(um,-100,100)});geaendert=true;}
 public string RufTitel(string gruppe,int ort){var x=GruppeVon(gruppe);if(x==null)return "";int w=RufWert(gruppe,ort);if(w<=-40)return "Geächtet";if(w<0)return "Misstrauisch beäugt";int i=0;for(int j=0;j<titelAb.Length;j++)if(w>=titelAb[j])i=j;return x.titel[i];}
 // Wie viele Bewohner die Spielfigur kennen, unabhängig davon, was sie von ihr halten.
 public int RufBekanntheit(){int n=0;if(Dorf!=null)foreach(var b in Dorf.bindungen)if((b.a=="spieler"||b.b=="spieler")&&b.gespraeche>0)n++;if(Dorf!=null)foreach(var id in dorfIds)if(DorfErinnerungenVon(id,"spieler").Count>0&&(DorfBindungVon(id,"spieler")?.gespraeche??0)==0)n++;return n;}
 public string RufVolk=>s.art>=0?Herkunft.Arten[Mathf.Min(s.art,Herkunft.Arten.Length-1)]:"nicht gewählt";
 public string RufHerkunft=>s.herkunft>=0&&s.herkunft<Herkunft.Anzahl?Herkunft.Namen[s.herkunft]:"nicht gewählt";

 // ------------------------------------------------ Taten
 static int TatWert(AnsehenTat t,Interessengruppe g){
  int v=g.schwere[t.art]*t.schwere;if(v>=0)return v;if(t.absicht==Tatabsicht.Auftrag||t.absicht==Tatabsicht.Bergung)return 0;if(t.absicht==Tatabsicht.Unfall)v/=4;return t.status==1?v/4:v;
 }
 public AnsehenTat TatMelden(string id,int art,int absicht,int ort,int schwere,string opfer,string was,List<string> zeugen,int schaden=0){
  RufDa();if(!RufSpeicherOk||string.IsNullOrEmpty(id)||art<0||art>3||absicht<0||absicht>3||ort<0||ort>4||Ruf.gebucht.Contains(id))return null;
  var t=new AnsehenTat{id=id,art=art,absicht=absicht,ort=ort,schwere=Mathf.Clamp(schwere,1,3),opfer=opfer??"",was=was??"",schaden=Mathf.Max(0,schaden),zeit=FolgenZeit};if(zeugen!=null)t.zeugen.AddRange(zeugen);
  Ruf.gebucht.Add(id);if(Ruf.gebucht.Count>1024)Ruf.gebucht.RemoveAt(0);Ruf.taten.Add(t);
  if(Ruf.taten.Count>200){int weg=Ruf.taten.FindIndex(x=>x.schaden<=x.bezahlt||x.status==1);Ruf.taten.RemoveAt(Mathf.Max(0,weg));}
  if(t.zeugen.Count>0)TatBekannt(t,ort,DorfName(t.zeugen[0])+" war Zeuge");geaendert=true;return t;
 }
 public bool TatBekanntIn(AnsehenTat t,int ort){foreach(var x in t.kunde)if(x.ort==ort)return true;return false;}
 bool TatBekannt(AnsehenTat t,int ort,string quelle){
  if(t==null||ort<0||ort>4||TatBekanntIn(t,ort))return false;t.kunde.Add(new AnsehenKunde{ort=ort,zeit=FolgenZeit,quelle=quelle,gewertet=true});foreach(var x in Gruppen)RufAendern(x.id,ort,TatWert(t,x));geaendert=true;return true;
 }
 // Eine neue Bewertung wirkt überall, wo die Tat bekannt ist, und nur dort.
 void TatNeu(AnsehenTat t,Action aendern){foreach(var x in t.kunde)if(x.gewertet)foreach(var g in Gruppen)RufAendern(g.id,x.ort,-TatWert(t,g));aendern();foreach(var x in t.kunde)if(x.gewertet)foreach(var g in Gruppen)RufAendern(g.id,x.ort,TatWert(t,g));geaendert=true;}
 List<string> TatZeugen(Vector2 ort,float weite=16){var l=new List<string>();foreach(var id in dorfIds){var o=DorfOrt(id);if(o.HasValue&&!DorfSchlaeft(id)&&(o.Value-ort).sqrMagnitude<weite*weite&&BedarfKontakt(o.Value,ort,weite))l.Add(id);}return l;}
 int TatOrt(Vector2 q){int best=0;float d=1e12f;for(int i=0;i<5;i++)if(MarktOrt(i)){float x=(MarktPosition(i)-q).sqrMagnitude;if(x<d){d=x;best=i;}}return best;}
 // Selbst gemeldet, wenn kein Zeuge da war: Nur bei jemandem, der zuhört. Eine eigene Untat zu gestehen halbiert ihre Schwere.
 public bool TatBerichten(string id,string bei){
  RufDa();var o=DorfOrt(bei);if(!o.HasValue||(o.Value-p.ort).sqrMagnitude>16||k.gefahr>0||p.hp<=0)return false;var t=Ruf.taten.Find(x=>x.id==id);if(t==null)return false;int ort=TatOrt(o.Value);if(TatBekanntIn(t,ort))return false;
  if(t.schaden>0&&t.absicht==Tatabsicht.Absicht&&t.schwere>1)TatNeu(t,()=>t.schwere--);return TatBekannt(t,ort,"Du hast es "+DorfName(bei)+" selbst berichtet");
 }
 public int TatOffen(AnsehenTat t)=>t.absicht==Tatabsicht.Auftrag||t.absicht==Tatabsicht.Bergung?0:Mathf.Max(0,t.schaden-t.bezahlt);
 // Wiedergutmachung: Münzen gehen an die Kasse des Geschädigten. Ohne Kasse des Opfers nimmt der Dorfhaushalt sie an.
 public bool TatErsetzen(string id,out string text){
  RufDa();text="Kein offener Schaden.";var t=Ruf.taten.Find(x=>x.id==id);int offen=t==null?0:TatOffen(t);if(offen<=0)return false;
  if(p.hp<=0||k.gefahr>0||(p.ort-MarktPosition(t.ort)).sqrMagnitude>1600){text="Geh dafür nach "+MarktName(t.ort)+".";return false;}
  if(Markt.muenzen<offen){text="Es fehlen "+(offen-Markt.muenzen)+" Münzen.";return false;}
  var w=Wirtschaft?.buch;string kasse=w?.Akt(t.opfer)!=null?t.opfer:"dorf.haushalt";bool ok=w!=null&&(w.Akt(kasse)?.Betrieb=="personenkonto"?w.SpielLohn(kasse,offen,ref Markt.muenzen):w.SpielEinzahlung(kasse,offen,ref Markt.muenzen));
  if(!ok){text="Hier kann gerade niemand das Geld annehmen.";return false;}
  TatNeu(t,()=>{t.bezahlt+=offen;t.status=1;});foreach(var z in t.zeugen)DorfErinnere(z,"spieler","hast den Schaden ersetzt",8,"ersatz."+t.id);text=offen+" Münzen Ersatz an "+(kasse=="dorf.haushalt"?"den Dorfhaushalt":DorfName(kasse))+" gezahlt.";return true;
 }
 // Einspruch: einmal je Tat. Er hat nur Erfolg, wenn ein Zeuge oder die Lage die Darstellung stützt.
 public bool TatEinspruch(string id,int behauptet,out string text){
  RufDa();text="Dagegen ist kein Einspruch möglich.";var t=Ruf.taten.Find(x=>x.id==id);if(t==null||t.einspruch||t.art!=Tatart.Schaden&&t.art!=Tatart.Diebstahl||t.absicht!=Tatabsicht.Absicht||behauptet<1||behauptet>3)return false;
  string zeuge=null;foreach(var z in t.zeugen)if(DorfVerhaeltnis(z,"spieler")>=10)zeuge=z;bool auftrag=behauptet==Tatabsicht.Auftrag&&AuftragBelegt(t),bergung=behauptet==Tatabsicht.Bergung&&t.art==Tatart.Diebstahl&&t.opfer=="";
  t.einspruch=true;geaendert=true;if(behauptet==Tatabsicht.Unfall&&zeuge==null||behauptet==Tatabsicht.Auftrag&&!auftrag||behauptet==Tatabsicht.Bergung&&!bergung){text="Einspruch abgewiesen: Niemand kann das bestätigen. Ersatz bleibt möglich.";return false;}
  TatNeu(t,()=>{t.absicht=behauptet;t.status=2;});text="Einspruch angenommen: "+(zeuge!=null&&behauptet==Tatabsicht.Unfall?DorfName(zeuge)+" bestätigt den Unfall.":"Es war "+Tatabsicht.Namen[behauptet]+".");return true;
 }
 // Ein laufender Abriss- oder Reparaturauftrag am selben Haus belegt die Beauftragung.
 bool AuftragBelegt(AnsehenTat t){var b=AktuelleBaustelle;return b!=null&&b.status!=4&&t.opfer=="siedlung."+b.siedlung;}

 // ------------------------------------------------ Berichte reisen mit wirklichen Wagen
 float rufTakt;
 void RufTick(float dt){
  if(!g.Bruch||probe||dt<=0)return;RufDa();rufTakt-=dt;if(rufTakt>0)return;rufTakt=1;if(s.markt==null)return;
  foreach(var r in Markt.routen){if(r==null)continue;var x=Ruf.traeger.Find(y=>y.reise==r.HandelsNr);if(x==null){Ruf.traeger.Add(new AnsehenTraeger{reise=r.HandelsNr,von=r.Start,nach=r.Ziel,ab=FolgenZeit});if(Ruf.traeger.Count>32)Ruf.traeger.RemoveAt(0);geaendert=true;}
   else if(MarktOrt(x.nach)&&(Handelsposition(r)-MarktPosition(x.nach)).sqrMagnitude<196)RufAnkunft(x);}
 }
 // Bekannt wird am Ziel nur, was am Abfahrtsort schon bei der Abfahrt bekannt war.
 public int RufAnkunft(AnsehenTraeger x){int n=0;foreach(var t in Ruf.taten)foreach(var q in t.kunde)if(q.ort==x.von&&q.zeit<=x.ab){if(TatBekannt(t,x.nach,"Bericht des Händlers aus "+MarktName(x.von)))n++;break;}return n;}

 // ------------------------------------------------ Rechte
 public bool RufOffeneSchuld(int ort){foreach(var t in RufDa().taten)if(t.schwere>=2&&t.absicht==Tatabsicht.Absicht&&TatOffen(t)>0&&TatBekanntIn(t,ort))return true;return false;}
 public bool RufRecht(string recht,int ort,out string grund){
  grund="";RufDa();int bester=-100,wache=RufWert("wache",ort);foreach(var x in Gruppen)bester=Mathf.Max(bester,RufWert(x.id,ort));
  switch(recht){
   case "durchgang":case "quelle":case "haupthandlung":case "rast":return true;
   case "handel":if(wache>-40)return true;grund="Die Ortswache lässt dich hier nicht handeln. Ersatz oder Hilfe ändern das.";return false;
   case "buerger":if(Ruf.buerger.Contains(ort)&&!RufOffeneSchuld(ort)&&wache>=0)return true;grund=!Ruf.buerger.Contains(ort)?"Du bist hier noch nicht als Bürger eingetragen.":"Dein Bürgerrecht ruht, bis der Schaden ersetzt ist.";return false;
   case "lehre":if(bester>=15&&!RufOffeneSchuld(ort))return true;grund="Gelehrt wird hier nur, wer sich bei einer Gruppe verdient gemacht hat.";return false;
  }
  grund="Unbekanntes Recht.";return false;
 }
 public bool BuergerWerden(int ort,out string text){
  text="Dafür braucht es Ansehen 20 bei der Ortswache und keinen offenen Schaden.";if(!MarktOrt(ort)||RufDa().buerger.Contains(ort))return false;if((p.ort-MarktPosition(ort)).sqrMagnitude>1600){text="Geh dafür nach "+MarktName(ort)+".";return false;}
  if(RufWert("wache",ort)<20||RufOffeneSchuld(ort))return false;Ruf.buerger.Add(ort);geaendert=true;text="Du bist jetzt Bürger von "+MarktName(ort)+".";return true;
 }
 // Eine Gilde ist eine gewählte Mitgliedschaft; Ansehen bei den anderen Gruppen bleibt davon unberührt.
 public bool GildeWaehlen(string id,int ort,out string text){
  var x=GruppeVon(id);text="Unbekannte Gilde.";if(id==""){RufDa().gilde="";geaendert=true;text="Du gehörst keiner Gilde mehr an.";return true;}if(x==null)return false;
  if(RufWert(id,ort)<15||RufOffeneSchuld(ort)){text=x.name+" nimmt dich ab Ansehen 15 und ohne offene Schuld auf.";return false;}Ruf.gilde=id;geaendert=true;text="Du gehörst jetzt zur Gilde: "+x.name+".";return true;
 }
 public static string GruppeBeruf(string id)=>id=="zunft"?"schmied":id=="faehre"?"lagermeister":"wache";
 // Lehrzugang: höchstens eine Lehrstunde je Spieltag, über den vorhandenen Weg der Berufserfahrung.
 public bool GruppeLehre(string id,int ort,out string text){
  var x=GruppeVon(id);text="Unbekannte Gruppe.";if(x==null)return false;if(!RufRecht("lehre",ort,out text))return false;if(RufWert(id,ort)<15){text=x.name+" kennt dich hier noch nicht gut genug.";return false;}
  if((p.ort-MarktPosition(ort)).sqrMagnitude>1600){text="Geh dafür nach "+MarktName(ort)+".";return false;}if(FolgenZeit<Ruf.lehreAb){text="Die nächste Lehrstunde gibt es erst morgen.";return false;}
  string beruf=LehrBeruf(id);if(beruf==null||!BerufLernen("spieler",beruf,4)){text="Dafür gibt es noch kein Lehrbuch.";return false;}Ruf.lehreAb=FolgenZeit+TalfaunaTal.TagLaenge;geaendert=true;text=x.lehre+": 4 Erfahrung in "+Berufsname(beruf)+".";return true;
 }
 static string LehrBeruf(string gruppe){string[] suche=gruppe=="zunft"?new[]{"schmied"}:gruppe=="faehre"?new[]{"faehr","fuhrmann","haendler"}:new[]{"wachmann"};foreach(var w in suche)foreach(var z in Berufsbuch.Zeilen)if(z.Split('|')[0].Contains(w))return z.Split('|')[0];return null;}
 public static string Berufsname(string id){foreach(var z in Berufsbuch.Zeilen){var t=z.Split('|');if(t[0]==id)return t.Length>1?t[1]:id;}return id;}
}
}
