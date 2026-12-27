using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Flicken bei der Schmiedin (O141): Metall und alle Waffen. Ablauf und Sätze wie beim Schneider (Flickkunde.cs), das Fenster ist dasselbe.
// Sie arbeitet mit dem Lager des Schmiedehofs. Fehlt Eisen, Holz oder Sehne, wartet das Stück, bis die Dorfkette liefert.
// Das Stück bleibt beim Spieler, in der Schmiede liegt ein Gegenstück. Das Geld liegt bis zum Ende auf dem Treuhandkonto.
[Serializable] public sealed class SchmiedKunde {
 public int version=1,seit,takt=-1,lohn,material,eisen,holz,sehne,geflickt,behelfe;public bool da,fertig,behelf;public float stunden;
 public List<int> funde=new List<int>();public List<string> waffen=new List<string>();
}
public sealed partial class Chronik {public string schmiedkunde;}
public static class SchmiedFlickRegel {
 public const string Beruf="schmied",Rezept="flicken";public const int Notfrist=72; // Buchstunden, wie beim Schneider
 // Höchster Zustand, den die eigene Arbeit erreicht: Stufe 2 bis 70 %, ab Stufe 5 heil. Eine Obergrenze, kein Anteil: Sonst brächte
 // mehrfaches Flicken das Stück umsonst doch ganz in Ordnung und gäbe jedes Mal Erfahrung (wirtschaft). Gilt auch für den Schneider.
 public static float Guete(int stufe)=>Mathf.Clamp(.5f+.1f*stufe,.5f,1);
}
public partial class Fahrt {
 SchmiedKunde schmiedKunde;string schmiedKundeText;bool schmiedKundeOk=true;
 // Gelesen wird je Spielstand einmal. Unlesbares bleibt unverändert im Stand, die Schmiedin nimmt dann nichts an.
 public SchmiedKunde SchmiedAuftrag{get{
  if(schmiedKunde!=null&&ReferenceEquals(schmiedKundeText,s.schmiedkunde))return schmiedKunde;
  schmiedKundeText=s.schmiedkunde;schmiedKundeOk=true;schmiedKunde=new SchmiedKunde();if(string.IsNullOrEmpty(schmiedKundeText))return schmiedKunde;
  SchmiedKunde d=null;try{d=JsonUtility.FromJson<SchmiedKunde>(schmiedKundeText);}catch(Exception){}
  if(SchmiedKundeGueltig(d))schmiedKunde=d;else{schmiedKundeOk=false;Ablauf.Log("Flickauftrag der Schmiedin nicht lesbar; der gespeicherte Text bleibt erhalten.");}
  return schmiedKunde;}}
 void SchmiedKundeMerken(){if(!schmiedKundeOk)return;s.schmiedkunde=schmiedKundeText=JsonUtility.ToJson(schmiedKunde);geaendert=true;}
 public static bool SchmiedKundeGueltig(SchmiedKunde x){
  if(x==null||x.version!=1||x.funde==null||x.waffen==null||x.geflickt<0||x.behelfe<0)return false;if(!x.da)return true;
  int n=x.funde.Count+x.waffen.Count;foreach(var q in x.waffen)if(Ausruestungsprofile.Klasse(q)<0)return false;
  return n>0&&n<=Haltbarkeit.Plaetze+1&&x.lohn>=0&&x.lohn<100000&&x.material>=0&&x.material<100000&&x.eisen>=0&&x.eisen<100&&x.holz>=0&&x.holz<100&&x.sehne>=0&&x.sehne<100&&DorfZahl(x.stunden,0,100);
 }
 public bool SchmiedFlicktDa{get{var _=SchmiedAuftrag;return schmiedKundeOk&&Schmied!=null&&Dorfkette!=null&&!KetteFehlt(4)&&KBuch?.Akt(KettenRegel.Schmiedehof)!=null;}}
 bool SchmiedKundeWartet=>SchmiedAuftrag.da&&!schmiedKunde.fertig;
 // Arbeitet sie gerade sichtbar an den Sachen des Spielers? Für das Gegenstück auf dem Amboss.
 public bool SchmiedFlickt=>SchmiedKundeWartet&&dkette!=null&&dkette.leute[4].tat==KettenTat.Werken&&dkette.leute[4].rezept==SchmiedFlickRegel.Rezept;
 // Was sie dabei in der Zange hält: 0 eigene Ware, 1 Klinge, 2 Rüstblech oder Beschlag. Bei beidem kommt erst das Blech, dann die Klinge.
 // Bogen, Stab und Laute sind Holz, dafür gibt es am Amboss kein Stück; sie arbeitet dann sichtbar wie sonst.
 public int SchmiedWerkArt{get{
  if(!SchmiedFlickt)return 0;var x=schmiedKunde;bool klinge=false,blech=x.funde.Count>0;foreach(var q in x.waffen){klinge|=q=="krieger"||q=="schattenklinge"||q=="spielmann";blech|=q=="glockenhueter";}
  return klinge&&(!blech||dkette.leute[4].fortschritt>dkette.leute[4].dauer*.5f)?1:blech?2:0;}}
 // Bei ihr oder an der Schmiede. So nimmt sie auch nachts an: Das Stück liegt dann bis zum Morgen bereit.
 public bool SchmiedErreichbar=>SchmiedFlicktDa&&p.hp>0&&k.gefahr<=0&&(KetteNahePlatz()==4||Dorf!=null&&DorfNahe()==SchmiedPerson.Id);
 string SchmiedFehlt(int eisen,int holz,int sehne){var w=KBuch;const string h=KettenRegel.Schmiedehof;return w.Frei(h,"eisen")<eisen?"eisen":w.Frei(h,"holz")<holz?"holz":w.Frei(h,"sehne")<sehne?"sehne":null;}
 string SchmiedFehlt(SchmiedKunde x)=>SchmiedFehlt(x.eisen,x.holz,x.sehne);
 static int FlickMenge(FlickRechnung r,string ware)=>r.ware.TryGetValue(ware,out int n)?n:0;
 bool SchmiedSchlaeft=>!KetteOhne&&(DorfSchlaeft(SchmiedPerson.Id)||!DorfArbeitszeit(SchmiedPerson.Id));

 // ------------------------------------------------ Selbst flicken (Aufruf in Flickkunde.FlickenSelbst)
 // Ort und Güte hat die Koordination festgelegt (24.12.), die Staffel kommt von wirtschaft. Keine Vorgabe.
 public const string FlickBesserNicht="Besser bekommst du es noch nicht hin.";
 public bool SchmiedAmbossNah=>KetteNahePlatz()==4;
 public float FlickSelbstZiel(string beruf)=>SchmiedFlickRegel.Guete(Berufsstufe("held",beruf));
 // Metall und Waffen nur am Amboss. Stoff und Leder gehen überall.
 public bool FlickSelbstOrt(string beruf,out string grund){bool ok=beruf!=SchmiedFlickRegel.Beruf||SchmiedAmbossNah;grund=ok?"":"Dafür musst du am Amboss der Schmiede stehen.";return ok;}

 // ------------------------------------------------ Annehmen und abholen
 bool SchmiedAnnehmen(List<IHaltbar> was,out string rede){
  if(!SchmiedFlicktDa||!SchmiedErreichbar){rede="Die Schmiedin ist nicht in der Nähe.";return false;}if(SchmiedAuftrag.da){rede="Die Schmiedin hat schon einen Auftrag von dir.";return false;}
  var gilt=FlickStuecke(SchmiedFlickRegel.Beruf);var einmal=new HashSet<IHaltbar>();
  if(was==null||was.Count==0||!was.TrueForAll(a=>gilt.Contains(a)&&einmal.Add(a))||!KetteTreuhand()){rede="Das nimmt die Schmiedin gerade nicht an.";return false;}
  var r=FlickRechnen(was);foreach(var q in r.ware)if(q.Key!="eisen"&&q.Key!="holz"&&q.Key!="sehne"){rede="Damit arbeitet die Schmiedin nicht.";return false;}
  int material=FlickMaterialpreis(r),preis=r.lohn+material;if(Markt.muenzen<preis){rede="So viel hast du nicht bei dir.";return false;}
  if(preis>0&&!KBuch.SpielLohn(Treuhand,preis,ref Markt.muenzen)){rede="Das Geld lässt sich gerade nicht verbuchen.";return false;}
  var alt=schmiedKunde;var x=schmiedKunde=new SchmiedKunde{da=true,seit=KBuch.Takt,lohn=r.lohn,material=material,eisen=FlickMenge(r,"eisen"),holz=FlickMenge(r,"holz"),sehne=FlickMenge(r,"sehne"),stunden=r.stunden,geflickt=alt.geflickt,behelfe=alt.behelfe};
  foreach(var a in was)if(a is Fund f)x.funde.Add(f.id);else if(a is Waffenstand v)x.waffen.Add(v.kennung);
  SchmiedKundeMerken();rede=SchmiedZusage(x);return true;
 }
 string SchmiedZusage(SchmiedKunde x){
  string fehlt=SchmiedFehlt(x);if(fehlt!=null)return "Ich nehme es an, aber mir fehlt "+KetteWort(fehlt)+". Das kann bis zu drei Tage dauern. Nimm solange das Ersatzstück.";
  var a=dkette.leute[4];bool belegt=a.tat==KettenTat.Werken;
  return (SchmiedSchlaeft?"Leg es hin, morgen früh bin ich dran.":belegt?"Leg es zur Seite, erst mache ich das hier fertig.":"Gut, ich fange gleich an.")+" Nimm solange das Ersatzstück.";
 }
 string SchmiedAbholen(){
  var x=SchmiedAuftrag;int zurueck=x.lohn+x.material;if(zurueck>0&&!KBuch.SpielAuszahlung(Treuhand,zurueck,ref Markt.muenzen))return "Ich komme gerade nicht an dein Geld. Versuch es gleich noch einmal.";
  int n=0;float guete=x.behelf?.5f:1;foreach(int id in x.funde){var a=s.Finde(id);if(a!=null&&Flicken(a,guete))n++;}
  foreach(var q in x.waffen){var a=s.waffen?.Find(v=>v.kennung==q);if(a!=null&&Flicken(a,guete))n++;}
  bool behelf=x.behelf;schmiedKunde=new SchmiedKunde{geflickt=x.geflickt,behelfe=x.behelfe};SchmiedKundeMerken();
  if(n==0)return "Hier ist nichts mehr zu flicken. Deine Sachen sind heil oder nicht mehr da.";
  return behelf?"Mir hat Material gefehlt. Ich habe es gerichtet, so gut es ging."+(zurueck>0?" "+zurueck+" Münzen bekommst du zurück.":""):"Sauber gerichtet. Das hält wieder.";
 }
 // Einhängepunkt im Gespräch, neben SchneiderGespraech.
 bool SchmiedGespraech(string id,out string rede){
  rede=null;if(id!=SchmiedPerson.Id||!SchmiedErreichbar)return false;var x=SchmiedAuftrag;
  if(x.da){rede=x.fertig?SchmiedAbholen():SchmiedStand(x);return true;}
  var was=FlickStuecke(SchmiedFlickRegel.Beruf);if(was.Count==0||!KetteTreuhand())return false;
  if(FlickOeffnen?.Invoke(SchmiedFlickRegel.Beruf)==true){rede="Zeig her.";return true;}
  var r=FlickRechnen(was);int preis=r.lohn+FlickMaterialpreis(r);string satz=FlickSatz(r,preis);
  if(Markt.muenzen<preis){rede=satz+" So viel hast du nicht bei dir.";return true;}
  if(!Zusage(id,"flicken")){rede=satz+" Noch einmal "+TasteAnsprechen+", dann fange ich an.";return true;}
  SchmiedAnnehmen(was,out rede);return true;
 }
 string SchmiedStand(SchmiedKunde x){
  string fehlt=SchmiedFehlt(x);if(SchmiedFlickt)return "Ich sitze gerade an deinen Sachen.";
  return fehlt!=null?"Mir fehlt noch "+KetteWort(fehlt)+" für deine Sachen. Bekomme ich in drei Tagen nichts, richte ich sie nur notdürftig.":"Deine Sachen sind als Nächstes dran.";
 }

 // ------------------------------------------------ Arbeit am Amboss
 // Einhängepunkt am Anfang von KetteSchmied, nach der Prüfung, ob sie am Amboss steht. true: Diese Stunde gehört dem Auftrag des Spielers.
 bool SchmiedKundeArbeit(KettenPerson a,float h){
  bool dran=a.tat==KettenTat.Werken&&a.rezept==SchmiedFlickRegel.Rezept;
  if(!SchmiedKundeWartet){if(dran)SchmiedFrei(a);return false;}
  if(a.tat==KettenTat.Werken&&!dran)return false; // Angefangenes wird erst fertig
  var x=schmiedKunde;var w=KBuch;string hof=a.betrieb,fehlt=SchmiedFehlt(x);int stunden=Mathf.Max(1,Mathf.CeilToInt(x.stunden));
  if(fehlt!=null){if(dran)SchmiedFrei(a);
   // Solange Eisen für den Spieler fehlt, verbraucht sie keines für anderes. Fehlt nur Holz oder Sehne, geht ihr Tagwerk weiter.
   if(fehlt=="eisen"||w.Frei(hof,"eisen")<=x.eisen&&x.eisen>0){a.grund="Wartet auf "+KetteWort(fehlt)+" für einen Kunden";return true;}return false;}
  if(!dran){
   if(w.ArbeitFrei(hof)<stunden){a.grund="Tagwerk geschafft";return true;}
   a.tat=KettenTat.Werken;a.stufe=2;a.rezept=SchmiedFlickRegel.Rezept;a.fortschritt=0;a.dauer=Mathf.Max(.1f,x.stunden);a.grund="Bessert deine Sachen aus";
  }
  a.fortschritt+=h*KetteTempo(a);if(a.fortschritt<a.dauer)return true;
  SchmiedFrei(a);if(!w.Arbeiten(hof,stunden))return true;
  if(x.eisen>0)w.Verbrauchen(hof,"eisen",x.eisen);if(x.holz>0)w.Verbrauchen(hof,"holz",x.holz);if(x.sehne>0)w.Verbrauchen(hof,"sehne",x.sehne);
  if(x.lohn+x.material>0&&w.Uebertragen(Treuhand,hof,"",0,x.lohn+x.material))x.lohn=x.material=0;
  x.fertig=true;x.geflickt++;BerufLernen(a.id,a.beruf,1);SchmiedKundeMerken();KetteMelde("Die Schmiedin ist mit deinen Sachen fertig.");return true;
 }
 static void SchmiedFrei(KettenPerson a){a.tat=0;a.stufe=0;a.rezept="";a.fortschritt=a.dauer=0;}
 // Einhängepunkt je Kettentakt, neben SchneiderTick: einmal je Buchstunde einkaufen und die Notfrist prüfen, auch wenn sie nicht am Amboss steht.
 void SchmiedKundeTick(){
  if(!SchmiedFlicktDa||!SchmiedKundeWartet)return;var x=schmiedKunde;var w=KBuch;if(x.takt==w.Takt)return;x.takt=w.Takt;const string hof=KettenRegel.Schmiedehof;
  void Kauf(string von,string ware,int soll){int fehlt=soll-w.Frei(hof,ware),n=Mathf.Min(fehlt,Mathf.Min(w.Frei(von,ware),w.Geld(hof)/Mathf.Max(1,w.Werkpreis(ware))));if(n>0)w.Direktkauf(hof,von,ware,n,w.Werkpreis(ware));}
  if(x.sehne>0)Kauf(KettenRegel.Forst,"sehne",x.sehne); // Holz und Eisen bringt die Kette ohnehin
  if(w.Takt-x.seit>=SchmiedFlickRegel.Notfrist&&SchmiedFehlt(x)!=null){
   // Kein Material bekommen: halb gerichtet, halber Lohn, das Material zahlt niemand. Der Rest geht beim Abholen zurück.
   int halb=x.lohn/2;if(halb>0&&w.Uebertragen(Treuhand,hof,"",0,halb))x.lohn-=halb;x.fertig=x.behelf=true;x.behelfe++;KetteMelde("Der Schmiedin fehlt Material. Deine Sachen sind nur notdürftig gerichtet.");}
  SchmiedKundeMerken();
 }

 // ------------------------------------------------ Andockstelle für das Fenster
 IFlickstelle schmiedStelle;partial void SchmiedStelle(ref IFlickstelle r)=>r=schmiedStelle??=new SchmiedinStelle(this);
 sealed class SchmiedinStelle:IFlickstelle {
  readonly Fahrt f;public SchmiedinStelle(Fahrt x){f=x;}SchmiedKunde K=>f.SchmiedAuftrag;
  public string Beruf=>SchmiedFlickRegel.Beruf;public string Name=>"die Schmiedin";public bool Da=>f.SchmiedErreichbar;
  public bool Laeuft=>f.SchmiedFlicktDa&&K.da;public bool Fertig=>Laeuft&&K.fertig;
  public string Stand{get{
   if(!Laeuft)return null;if(K.fertig)return K.behelf?"Der Schmiedin hat Material gefehlt. Deine Sachen sind nur notdürftig gerichtet.":"Die Schmiedin ist fertig. Hol dir deine Sachen ab.";
   if(f.SchmiedFlickt)return "Die Schmiedin arbeitet gerade an deinen Sachen.";string q=f.SchmiedFehlt(K);
   return q!=null?"Der Schmiedin fehlt noch "+KetteWort(q)+". Kommt in drei Tagen nichts, richtet sie es nur notdürftig.":f.SchmiedSchlaeft?"Deine Sachen liegen bereit. Morgen früh sind sie dran.":"Deine Sachen sind als Nächstes dran.";}}
  public bool Hat(IHaltbar a)=>Laeuft&&(a is Fund x&&K.funde.Contains(x.id)||a is Waffenstand v&&K.waffen.Contains(v.kennung));
  public string Fehlt(FlickRechnung r){if(!f.SchmiedFlicktDa)return null;string q=f.SchmiedFehlt(FlickMenge(r,"eisen"),FlickMenge(r,"holz"),FlickMenge(r,"sehne"));return q==null?null:"Der Schmiedin fehlt gerade "+KetteWort(q)+". Es kann bis zu drei Tage dauern.";}
  public bool Beauftragen(List<IHaltbar> was,out string rede)=>f.SchmiedAnnehmen(was,out rede);
  public bool Abholen(out string rede){if(!Da){rede="Die Schmiedin ist nicht in der Nähe.";return false;}if(!Fertig){rede=Stand;return false;}rede=f.SchmiedAbholen();return !Laeuft;}
 }
}
}
