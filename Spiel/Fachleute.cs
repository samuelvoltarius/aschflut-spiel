using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class Fachperson {
 public string id,beruf,werkzeug,betrieb,quelle,grund;public bool freigegeben,werkzeugVorhanden,hpGesetzt;
 public float x,z,arbeitsX,arbeitsZ,hunger,ruhe,warte,stillstand,hp;public int phase,wegIndex,lohnSumme,arbeitZuletzt,haus,siedlung;
 public List<Vector2> weg;public Vector2 Ort=>new Vector2(x,z);public Vector2 Arbeitsort=>new Vector2(arbeitsX,arbeitsZ);
}
public partial class Fahrt {
 string fachBotenRueck;
 public const string MuellerPerson="person.dorf.mueller",BaeckerPerson="person.dorf.baecker";public const int FachLohn=5;
 public Fachperson WirtschaftFach(string id){var d=Wirtschaft;if(d?.fachleute!=null)foreach(var a in d.fachleute)if(a!=null&&a.id==id)return a;return null;}
 public bool WirtschaftFachIst(string id)=>id==MuellerPerson||id==BaeckerPerson;
 void WirtschaftFachVorbereiten(){
  var d=Wirtschaft;var w=d?.buch;if(w==null||!g.Bruch||d.x==null||d.z==null||d.x.Length!=3||d.z.Length!=3)return;
  if(d.fachleute!=null&&d.fachleute.Length>0){foreach(var person in d.fachleute)if(person!=null&&!person.hpGesetzt){person.hp=100;person.hpGesetzt=true;geaendert=true;}return;}
  var personen=new List<Fachperson>();for(int i=1;i<=2;i++){
   string id=i==1?MuellerPerson:BaeckerPerson;var a=w.Akt(id);if(a==null){if(!w.Akteur(id,0,0,1,"personenkonto",id))return;a=w.Akt(id);}
   if(a.Betrieb!="personenkonto"||a.Eigentuemer!=id)return;
   var anker=d.Platz(i);Vector2 stand=anker;bool gefunden=false;
   for(int j=0;j<16&&!gefunden;j++){float winkel=j*Mathf.PI/8;var q=anker+new Vector2(Mathf.Sin(winkel),Mathf.Cos(winkel))*1.15f;if(g.Frei(q,.34f,Offen,true)&&g.Direkt(q,anker,.34f,Offen)){stand=q;gefunden=true;}}
   if(!gefunden)return;
   personen.Add(new Fachperson{id=id,beruf=i==1?"mueller":"baecker",werkzeug=i==1?"mehlschaufel":"brotschieber",betrieb=i==1?"dorf.muehle":"dorf.baecker",werkzeugVorhanden=true,hp=100,hpGesetzt=true,x=stand.x,z=stand.y,arbeitsX=stand.x,arbeitsZ=stand.y});
  }
  d.fachleute=personen.ToArray();geaendert=true;
 }
 public Vector2? WirtschaftFachPosition(string id){var a=WirtschaftFach(id);return a!=null&&g.Bruch?(Vector2?)a.Ort:null;}
 bool WirtschaftFachWerkzeug(string id,string werkzeug){var a=WirtschaftFach(id);return a!=null&&a.freigegeben&&a.phase==0&&!DorfFuehrt(id)&&a.werkzeugVorhanden&&a.werkzeug==werkzeug&&!SiedlungsBauGefahr(a.Ort)&&(Bote==null||Bote.akteur!=id||Bote.phase==3);}
 public bool WirtschaftFachFreigeben(string id,bool aktiv,out string grund){
  grund="Person sicher persönlich ansprechen.";var a=WirtschaftFach(id);if(a==null||p.hp<=0||k.gefahr>0||SiedlungsBauGefahr(a.Ort)||(p.ort-a.Ort).sqrMagnitude>16||!g.Direkt(p.ort,a.Ort,.1f,Offen))return false;
  if(Bote!=null&&Bote.akteur==id&&Bote.phase!=3){grund="Die Person ist als Bote unterwegs.";return false;}
  if(!aktiv&&(a.phase!=0||AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur==id&&AktuelleBerufsaktion.phase==1)){grund="Laufende Arbeit zuerst beenden oder unterbrechen.";return false;}
  a.freigegeben=aktiv;geaendert=true;grund=aktiv?"Arbeitsvertrag freigegeben.":"Arbeitsvertrag ruht.";return true;
 }
 // The resident eats the actual loaf just given from the player's existing bag.
 public bool WirtschaftFachBrotSchenken(string id,out string grund){grund="Person und eigenes Brot sicher persönlich erreichen.";var a=WirtschaftFach(id);var w=Wirtschaft?.buch;if(a==null||w==null||p.hp<=0||k.gefahr>0||a.hp<=0||a.hunger<=0||a.phase!=0||SiedlungsBauGefahr(a.Ort)||(p.ort-a.Ort).sqrMagnitude>16||!g.Direkt(p.ort,a.Ort,.1f,Offen)||(Bote!=null&&Bote.akteur==id&&Bote.phase!=3)||w.Frei("spieler","brot")<1)return false;if(!w.Uebertragen("spieler",id,"brot",1,0))return false;if(!w.Verbrauchen(id,"brot",1))throw new InvalidOperationException("Übergebenes Brot fehlt");a.hunger=Mathf.Max(0,a.hunger-60);a.grund="Ein echtes geschenktes Brot gegessen";DorfErinnere(id,"spieler","hast mir Brot geschenkt",12,"brot."+Mathf.FloorToInt(k.zeit/TalfaunaTal.TagLaenge));geaendert=true;grund="Ein eigenes Brot übergeben und gegessen.";return true;}
 public bool WirtschaftFachInvestieren(string id,int betrag,out string grund){
  grund="Person sicher persönlich ansprechen.";var a=WirtschaftFach(id);if(a==null||p.hp<=0||k.gefahr>0||SiedlungsBauGefahr(a.Ort)||(p.ort-a.Ort).sqrMagnitude>16||!g.Direkt(p.ort,a.Ort,.1f,Offen))return false;
  if(!Wirtschaft.buch.SpielEinzahlung(a.betrieb,betrag,ref Markt.muenzen)){grund="Einlage oder Geld nicht verfügbar.";return false;}geaendert=true;grund=betrag+" Münzen in den bestehenden Betrieb eingezahlt.";return true;
 }
 public bool SiedlungsFachEinzugStart(string id,int siedId,int hausId,out string grund){
  grund="Arbeitskraft sicher persönlich ansprechen.";var a=WirtschaftFach(id);var sied=SiedlungId(siedId);var haus=SiedlungsHaus(sied,hausId);var profil=SiedlungsProfilFinden(siedId);
  if(a==null||a.haus!=0||a.phase!=0||DorfFuehrt(id)||sied==null||haus==null||profil==null||!SiedlungDarf(siedId,"held","einzug")||p.hp<=0||k.gefahr>0||SiedlungsBauGefahr(a.Ort)||(p.ort-a.Ort).sqrMagnitude>16)return false;
  if(Bote!=null&&Bote.akteur==id&&Bote.phase!=3){grund="Die Person ist als Bote unterwegs.";return false;}
  if(AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur==id&&AktuelleBerufsaktion.phase!=3){grund="Die Person arbeitet gerade.";return false;}
  if(SiedlungsAntragReserviert(siedId,hausId,id)||profil.einzug!=null&&profil.einzug.haus==hausId){grund="Bett ist belegt oder beantragt.";return false;}if(profil.externe!=null)foreach(var e in profil.externe)if(e!=null&&(e.haus==hausId||e.akteur==id)){grund="Bett oder Person ist bereits reserviert.";return false;}
  var bett=Siedlungen.Bett(haus);bool wege=SiedlungsFussweg(a.Ort,bett,haus,out var hin)&&SiedlungsFussweg(bett,a.Arbeitsort,haus,out var rueck);var lage=SiedlungsLageErmitteln(siedId);if(lage==null){grund="Siedlungslage fehlt.";return false;}
  lage.wege=lage.wege&&wege;lage.erreichbareArbeit+=wege?1:0;lage.arbeitsplaetze++;if(!Siedlungsregeln.Einzug(lage,out grund,profil.vorgaben))return false;
  a.haus=hausId;a.siedlung=siedId;a.phase=3;a.weg=hin;a.wegIndex=0;a.ruhe=0;if(profil.externe==null)profil.externe=new List<SiedlungsBewohnerExtern>();profil.externe.Add(new SiedlungsBewohnerExtern{akteur=id,arbeit="wirtschaft."+a.beruf,haus=hausId});geaendert=true;grund="Die Person geht zum reservierten Bett.";return true;
 }
 public bool SiedlungsFachFreiesBett(string id,out string grund){
  grund="Kein freies Bett in der Siedlung.";var sied=Siedlungen.FuerGebiet(s,g.id);var profil=sied==null?null:SiedlungsProfilFinden(sied.id);if(sied?.bauten==null||profil==null)return false;
  foreach(var h in sied.bauten)if(h!=null&&Siedlungen.IstWohnung(h.art)){bool belegt=profil.einzug!=null&&profil.einzug.haus==h.id||SiedlungsAntragReserviert(sied.id,h.id,id);if(profil.externe!=null)foreach(var e in profil.externe)if(e!=null&&e.haus==h.id)belegt=true;if(!belegt)return SiedlungsFachEinzugStart(id,sied.id,h.id,out grund);}return false;
 }
 bool WirtschaftFachBuchen(Berufsvorgang v){
  var a=WirtschaftFach(v.akteur);var w=Wirtschaft?.buch;if(a==null||w==null||!a.freigegeben||a.aktionNichtPassend(v)||v.id<=a.arbeitZuletzt||w.Akt(a.id)?.Betrieb!="personenkonto"||w.Geld(a.betrieb)<FachLohn||w.Geld(a.id)>Ortswirtschaft.MaxGeld-FachLohn||w.Akt(a.betrieb)==null||w.Akt(a.betrieb).Ort!=w.Akt(a.id).Ort||w.ArbeitFrei(a.id)<1||a.lohnSumme>int.MaxValue-FachLohn)return false;
  if(!w.KannProduzieren(a.betrieb,v.aktion,1,a.id))return false;
  if(!w.Produzieren(a.betrieb,v.aktion,1,a.id))return false;
  if(!w.Helfen(a.betrieb,a.id,1,FachLohn))throw new InvalidOperationException("Lohn nach Prüfung nicht buchbar");
  a.arbeitZuletzt=v.id;a.lohnSumme+=FachLohn;geaendert=true;return true;
 }
 bool FachHausWeg(Fachperson a,Vector2 ziel,int phase){var haus=SiedlungsHaus(SiedlungId(a.siedlung),a.haus);if(haus==null||!SiedlungsFussweg(a.Ort,ziel,haus,out var weg))return false;a.weg=weg;a.wegIndex=0;a.phase=phase;a.stillstand=0;geaendert=true;return true;}
 bool FachMahl(Fachperson a){var w=Wirtschaft.buch;if(!w.Kaufen(a.id,"dorf.baecker","brot",1)){a.grund="Mahlzeit: "+w.Grund;return false;}if(!w.Verbrauchen(a.id,"brot",1))throw new InvalidOperationException("Gekauftes Brot fehlt");a.hunger=Mathf.Max(0,a.hunger-60);a.grund="Brot gekauft und gegessen";geaendert=true;return true;}
 void WirtschaftFachTick(float dt){
  var d=Wirtschaft;if(d?.fachleute==null||!g.Bruch||probe||dt<=0)return;foreach(var a in d.fachleute){
   if(a==null)continue;if(fachBotenRueck==a.id){fachBotenRueck=null;continue;}if(Bote!=null&&Bote.akteur==a.id&&Bote.phase!=3)continue;a.warte=Mathf.Max(0,a.warte-dt);a.hunger=Mathf.Min(100,a.hunger+dt*45f/TalfaunaTal.TagLaenge);if(DorfFuehrt(a.id))continue;
   float tag=Mathf.Repeat(k.zeit/TalfaunaTal.TagLaenge+.25f,1f);bool nacht=tag>=.65f&&tag<.95f;
   if(a.phase==4){a.ruhe=Mathf.Min(300,a.ruhe+dt);if(!nacht&&a.ruhe>=20&&!SiedlungsBauGefahr(a.Ort))FachHausWeg(a,a.Arbeitsort,5);continue;}
   if(a.phase==1||a.phase==2||a.phase==3||a.phase==5){
    if(SiedlungsBauGefahr(a.Ort))continue;
    if(a.weg==null||a.weg.Count==0){if(a.warte<=0){bool ok=a.phase==2?FachWeg(a,a.Arbeitsort,2):a.phase==5?FachHausWeg(a,a.Arbeitsort,5):false;if(!ok)a.warte=3;}continue;}
    while(a.wegIndex<a.weg.Count&&(a.Ort-a.weg[a.wegIndex]).sqrMagnitude<.04f)a.wegIndex++;
    if(a.wegIndex>=a.weg.Count){
     if(a.phase==3){a.phase=4;a.ruhe=0;geaendert=true;continue;}if(a.phase==2||a.phase==5){a.phase=0;a.warte=3;geaendert=true;continue;}
     if(a.quelle=="essen")FachMahl(a);else{var buch=d.buch;string ware=a.beruf=="mueller"?"getreide":"mehl";int bedarf=a.beruf=="mueller"?3:2;int stueck=Mathf.Max(0,bedarf-buch.Frei(a.betrieb,ware));var von=buch.Akt(a.quelle);var an=buch.Akt(a.betrieb);bool gemeinsam=von!=null&&an!=null&&!string.IsNullOrEmpty(von.Eigentuemer)&&von.Eigentuemer==an.Eigentuemer;bool ok=stueck==0||gemeinsam?stueck==0||buch.Uebertragen(a.quelle,a.betrieb,ware,stueck,0):buch.Kaufen(a.betrieb,a.quelle,ware,stueck);if(!ok)a.grund="Warenübergabe: "+buch.Grund;else a.grund=stueck==0?"Zulieferung inzwischen gedeckt":"Waren übernommen";}
     a.quelle=null;if(!FachWeg(a,a.Arbeitsort,2)){a.phase=2;a.weg=null;a.warte=3;a.grund="Rückweg blockiert";}continue;
    }
    // Steht jemand genau am Ziel, reicht der Platz daneben.
    if(DorfFest(a.id,a.weg,ref a.wegIndex,a.Ort,dt)&&(a.phase==1||a.phase==2&&(a.Ort-a.Arbeitsort).sqrMagnitude<.5f)){a.wegIndex=a.weg.Count;continue;}
    var delta=a.weg[a.wegIndex]-a.Ort;var vor=a.Ort;var neu=DorfSchritt(a.id,vor,delta,1.3f*dt);a.x=neu.x;a.z=neu.y;
    if((neu-vor).sqrMagnitude<.000001f){a.stillstand+=dt;if(a.stillstand>=3){var ziel=a.weg[a.weg.Count-1];if(a.phase==3||a.phase==5)FachHausWeg(a,ziel,a.phase);else FachWeg(a,ziel,a.phase);a.stillstand=0;}}else a.stillstand=0;geaendert=true;continue;
   }
   if(a.phase!=0||a.warte>0||SiedlungsBauGefahr(a.Ort))continue;var arbeit=AktuelleBerufsaktion;bool eigenerAuftrag=arbeit!=null&&arbeit.akteur==a.id&&(arbeit.phase==1||arbeit.phase==2);
   if(!eigenerAuftrag&&nacht){if(a.haus==0){a.grund="Kein zugeordnetes Bett";continue;}var haus=SiedlungsHaus(SiedlungId(a.siedlung),a.haus);if(haus!=null&&!FachHausWeg(a,Siedlungen.Bett(haus),3))a.grund="Heimweg blockiert";continue;}
   if(eigenerAuftrag||!a.freigegeben)continue;var w=d.buch;
   if(a.hunger>=60){if(w.Frei("dorf.baecker","brot")>0&&w.Geld(a.id)>=w.Preis(0,"brot")){if((a.Ort-d.Platz(2)).sqrMagnitude<=4)FachMahl(a);else if(FachWeg(a,d.Platz(2),1))a.quelle="essen";else a.grund="Weg zum Brot blockiert";}else a.grund="Brot oder persönliche Münzen fehlen";a.warte=3;if(a.hunger>=90)continue;}
   if(arbeit!=null&&(arbeit.phase==1||arbeit.phase==2)||a.phase!=0)continue;
   string rezept=a.beruf=="mueller"?"mahlen":"backen",roh=a.beruf=="mueller"?"getreide":"mehl",produkt=a.beruf=="mueller"?"mehl":"brot";int menge=a.beruf=="mueller"?3:2;
   if(w.Frei(a.betrieb,produkt)>=(a.beruf=="mueller"?2:3))continue;
   if(w.Frei(a.betrieb,roh)<menge){int fehlend=menge-w.Frei(a.betrieb,roh);string quelle=a.beruf=="mueller"?"dorf.hof":"dorf.muehle";if(w.Frei(quelle,roh)<fehlend){a.grund="Zulieferware fehlt";continue;}var lieferant=w.Akt(quelle);var betrieb=w.Akt(a.betrieb);bool gemeinsam=lieferant!=null&&betrieb!=null&&!string.IsNullOrEmpty(lieferant.Eigentuemer)&&lieferant.Eigentuemer==betrieb.Eigentuemer;if(!gemeinsam&&(long)w.Geld(a.betrieb)<(long)w.Preis(0,roh)*fehlend){a.grund="Betriebskasse reicht für Zulieferung nicht";continue;}var ziel=d.Platz(a.beruf=="mueller"?0:1);if(FachWeg(a,ziel,1))a.quelle=quelle;else a.grund="Zulieferweg blockiert";a.warte=3;continue;}
   if(w.Geld(a.betrieb)<FachLohn||w.ArbeitFrei(a.id)<1||!w.KannProduzieren(a.betrieb,rezept,1,a.id))continue;
   if(!BerufsaktionStart(a.id,d.id,a.beruf,rezept,a.werkzeug,d.Platz(a.beruf=="mueller"?1:2),8))a.warte=3;else a.grund="";
  }
 }
 bool FachWeg(Fachperson a,Vector2 ziel,int phase){
  // Mühle und Ofen stehen auf ihrem Platz: Ziel ist der nächste freie Stand daneben, nicht die Mitte des Geräts.
  if(PersonFest(ziel)){Vector2 stand=ziel;float nah=1e9f;for(int i=0;i<48;i++){var q=ziel+Richtung(i%16*Mathf.PI/8)*(1f+.25f*(i/16));float x=(q-a.Ort).sqrMagnitude;if(x<nah&&BotPunkt(q)&&!DorfBesetzt(q,.6f,a.id)){nah=x;stand=q;}}ziel=stand;}
  var weg=new List<Vector2>();var ab=a.Ort;bool drin=PersonFest(ab);DorfWegePruefen();if(!(drin?g.suche.FindeBreit(ab,ziel,Offen,.34f,weg,q=>!PersonFest(q)||(q-ab).sqrMagnitude<.5f):g.suche.FindeBreit(ab,ziel,Offen,.34f,weg,null,dorfNetz))||weg.Count==0||(weg[weg.Count-1]-ziel).sqrMagnitude>.25f)return false;
  a.weg=weg;a.wegIndex=0;a.phase=phase;a.stillstand=0;geaendert=true;return true;
 }
}
static class FachpersonPruefung { public static bool aktionNichtPassend(this Fachperson a,Berufsvorgang v)=>a.beruf=="mueller"?v.aktion!="mahlen"||v.rolle!="mueller":a.beruf!="baecker"||v.aktion!="backen"||v.rolle!="baecker"; }
}
