using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class SiedlungsEinzug {
 public string akteur;public int haus,status,wegIndex; // 1 zum Bett, 2 am Bett, 3 zur Arbeit, 4 am Arbeitsplatz
 public float heimX,heimZ,bettX,bettZ,ruhe,stillstand;public List<Vector2> weg;
 public Vector2 Heim=>new Vector2(heimX,heimZ);public Vector2 Bett=>new Vector2(bettX,bettZ);
}
[Serializable] public sealed class SiedlungsBewohnerExtern {public string akteur,arbeit;public int haus;}
public sealed class SiedlungsArbeitsplatz {public string id;public Vector2 ort;}
[Serializable] public sealed class SiedlungsProfil {
 public int id,gebiet,gruppe,hungertage;public int wasserLager,wasserEin,wasserAus,wasserMangelTage;public bool selbstbau;public string lager;
 public SiedlungsEntwicklungsstand grad=new SiedlungsEntwicklungsstand();public SiedlungsVorgaben vorgaben=new SiedlungsVorgaben();public SiedlungsEinzug einzug;public List<SiedlungsBewohnerExtern> externe=new List<SiedlungsBewohnerExtern>();
}
public partial class Fahrt {
 // Group rights are supplied by the eventual shared-world authority. Without
 // an adapter a group-owned settlement is not writable; 0 is the local owner.
 public Func<int,string,string,bool> SiedlungsRechte;
 // Provider must resolve an actual existing actor and an actual work assignment,
 // including when off-screen. Missing data remains unknown, never a resident.
 public Func<string,Vector2?> SiedlungsAkteurOrt;
 public Func<string,SiedlungsArbeitsplatz> SiedlungsArbeitsort;
 static bool SiedlungsPunktGueltig(Vector2 q)=>!float.IsNaN(q.x)&&!float.IsNaN(q.y)&&!float.IsInfinity(q.x)&&!float.IsInfinity(q.y)&&Mathf.Abs(q.x)<10000&&Mathf.Abs(q.y)<10000;
 Siedlung SiedlungId(int id){if(s.siedlungen!=null)foreach(var x in s.siedlungen)if(x!=null&&x.id==id&&x.gebiet==g.id)return x;return null;}
 public SiedlungsProfil SiedlungsProfilFinden(int id){if(s.siedlungsZukunft?.orte!=null)foreach(var x in s.siedlungsZukunft.orte)if(x!=null&&x.id==id&&x.gebiet==g.id)return x;return null;}
 SiedlungsProfil SiedlungsProfilAnlegen(int id){
  var x=SiedlungsProfilFinden(id);if(x!=null)return x;if(SiedlungId(id)==null)return null;
  if(s.siedlungsZukunft==null)s.siedlungsZukunft=new SiedlungsZukunft();if(s.siedlungsZukunft.orte==null)s.siedlungsZukunft.orte=new List<SiedlungsProfil>();
  x=new SiedlungsProfil{id=id,gebiet=g.id,lager="siedlung."+g.id+"."+id};s.siedlungsZukunft.orte.Add(x);geaendert=true;return x;
 }
 public bool SiedlungDarf(int id,string akteur,string aktion){var x=SiedlungsProfilFinden(id);int gruppe=x==null?0:x.gruppe;return gruppe==0?akteur=="held":SiedlungsRechte!=null&&SiedlungsRechte(gruppe,akteur,aktion);}
 public bool SiedlungGruppeSetzen(int id,int gruppe,string akteur){
  if(gruppe<0||SiedlungId(id)==null||!SiedlungDarf(id,akteur,"eigentum")||gruppe>0&&(SiedlungsRechte==null||!SiedlungsRechte(gruppe,akteur,"uebernehmen")))return false;
  var profil=SiedlungsProfilAnlegen(id);profil.gruppe=gruppe;geaendert=true;return true;
 }
 public SiedlungsEinzug SiedlungsEinzugFeldkraft(){if(s.siedlungsZukunft?.orte!=null)foreach(var x in s.siedlungsZukunft.orte)if(x?.einzug!=null&&x.einzug.akteur=="dorf.feldkraft")return x.einzug;return null;}
 bool SiedlungsAntragReserviert(int id,int haus,string akteur){var b=AktuelleBaustelle;return b!=null&&b.siedlung==id&&b.hausErgebnis==haus&&haus>0&&!string.IsNullOrEmpty(b.bewerber)&&b.bewerber!=akteur&&b.status!=4;}
 void SiedlungsAntragErledigt(int id,int haus,string akteur){var b=AktuelleBaustelle;if(b!=null&&b.siedlung==id&&b.hausErgebnis==haus&&b.bewerber==akteur)b.bewerber=null;}
 public bool SiedlungsEinzugBeschaeftigt(){var e=SiedlungsEinzugFeldkraft();return DorfFuehrt(FeldPerson)||e!=null&&(e.status==1||e.status==2||e.status==3);}
 // Rest pose is visual only: the authoritative actor remains at the assigned bed.
 public bool SiedlungsLiegepose(string akteur,out Vector3 position,out Quaternion drehung){
  position=default;drehung=Quaternion.identity;Siedlungsbau haus=null;
  if(akteur=="dorf.feldkraft"){var e=SiedlungsEinzugFeldkraft();if(e==null||e.status!=2)return false;haus=SiedlungsHaus(Siedlungen.FuerGebiet(s,g.id),e.haus);}
  else if(akteur==SchmiedPerson.Id){var m=Schmied;if(m==null||m.status!=2)return false;haus=SiedlungsHaus(SiedlungId(m.siedlung),m.haus);}
  else if(akteur==WirtPerson.Id){var w=Wirt;if(w==null||w.status!=2)return false;haus=SiedlungsHaus(SiedlungId(w.siedlung),w.haus);}
  else if(WirtschaftFachIst(akteur)){var a=WirtschaftFach(akteur);if(a==null||a.phase!=4)return false;haus=SiedlungsHaus(SiedlungId(a.siedlung),a.haus);}
  if(haus==null||haus.art!=7)return false;
  position=g.Szene(Siedlungen.Bett(haus)+Vector2.up*.75f)+Vector3.up*.68f;drehung=Quaternion.Euler(90,0,0);return true;
 }
 public bool SiedlungsBrotLiefern(int id,int menge,out string grund){
  grund="";var sied=SiedlungId(id);var w=Wirtschaft?.buch;if(sied==null||w==null||menge<=0||k.gefahr>0||p.hp<=0||!SiedlungDarf(id,"held","einlagern")){grund="Siedlung oder Recht fehlt.";return false;}
  var speicher=Siedlungen.NaheBau(this,2);if(speicher==null){grund="Zum Speicher der Siedlung gehen.";return false;}
  if(w.Frei("spieler","brot")<menge){grund="Nicht genug Brot im eigenen Beutel.";return false;}
  var profil=SiedlungsProfilAnlegen(id);if(w.Akt(profil.lager)==null&&!w.Akteur(profil.lager,2,0,1,"siedlungslager",profil.lager)){grund="Siedlungslager fehlt.";return false;}
  if(!w.Uebertragen("spieler",profil.lager,"brot",menge,0)){grund="Brot konnte nicht eingelagert werden.";return false;}
  geaendert=true;grund=menge+" Brot im Siedlungsspeicher.";return true;
 }
 public bool SiedlungsHolzLiefern(int id,int menge,out string grund){
  grund="";var sied=SiedlungId(id);var w=Wirtschaft?.buch;if(sied==null||w==null||menge<=0||k.gefahr>0||p.hp<=0||!SiedlungDarf(id,"held","einlagern")){grund="Siedlung oder Recht fehlt.";return false;}
  if(Siedlungen.NaheBau(this,2)==null){grund="Zum Speicher der Siedlung gehen.";return false;}
  var profil=SiedlungsProfilAnlegen(id);if(w.Akt(profil.lager)==null&&!w.Akteur(profil.lager,2,0,1,"siedlungslager",profil.lager)){grund="Siedlungslager fehlt.";return false;}
  if(!w.Uebertragen("spieler",profil.lager,"holz",menge,0)){grund="Nicht genug Holz im eigenen Beutel.";return false;}
  geaendert=true;grund=menge+" Holz im Siedlungsspeicher.";return true;
 }
 public bool SiedlungsAutoBauSetzen(int id,bool aktiv){var profil=SiedlungsProfilFinden(id);if(profil==null||!SiedlungDarf(id,"held","bauen"))return false;profil.selbstbau=aktiv;geaendert=true;return true;}
 bool SiedlungsSicher(Siedlung sied){foreach(var m in k.gegner)if(m!=null&&m.hp>0&&(m.ort-sied.P).sqrMagnitude<225)return false;return true;}
 Siedlungsbau SiedlungsHaus(Siedlung s,int id){if(s?.bauten!=null)foreach(var b in s.bauten)if(b!=null&&b.id==id&&Siedlungen.IstWohnung(b.art))return b;return null;}
 bool SiedlungsFussweg(Vector2 von,Vector2 ziel,Siedlungsbau haus,out List<Vector2> weg){
  weg=new List<Vector2>();if(g.suche.Finde(von,ziel,Offen,weg)&&weg.Count>0&&(weg[weg.Count-1]-ziel).sqrMagnitude<.25f)return true;
  if(haus==null||haus.art!=7&&haus.art!=0)return false;bool gross=haus.art==7;var draussen=haus.P+Vector2.up*(gross?4.9f:1.4f);
  bool Innen(Vector2 q)=>Mathf.Abs(q.x-haus.x)<(gross?2.05f:.55f)&&Mathf.Abs(q.y-haus.z)<(gross?2.15f:.55f);
  bool a=Innen(von),b=Innen(ziel);if(a==b||!g.Frei(draussen,.34f,Offen,true))return false;
  var teil=new List<Vector2>();weg.Clear();Vector2 innen=haus.P+Vector2.up*(gross?1.3f:0f);
  if(b){if(!g.suche.Finde(von,draussen,Offen,teil)||teil.Count==0||(teil[teil.Count-1]-draussen).sqrMagnitude>=.25f||!g.Direkt(teil[teil.Count-1],draussen,.34f,Offen)||!g.Direkt(draussen,innen,.34f,Offen)||!g.Direkt(innen,ziel,.34f,Offen))return false;weg.AddRange(teil);weg.Add(draussen);weg.Add(innen);weg.Add(ziel);}
  else{if(!g.Direkt(von,innen,.34f,Offen)||!g.Direkt(innen,draussen,.34f,Offen)||!g.suche.Finde(draussen,ziel,Offen,teil)||teil.Count==0||(teil[teil.Count-1]-ziel).sqrMagnitude>=.25f||!g.Direkt(draussen,teil[0],.34f,Offen))return false;weg.Add(innen);weg.Add(draussen);weg.AddRange(teil);}
  return true;
 }
 int SiedlungsFreieGrundstuecke(Siedlung sied){
  if(sied==null)return 0;int frei=0;var bau=AktuelleBaustelle;
  if(sied.plaetze!=null)foreach(var q in sied.plaetze){if(q==null)continue;if(bau!=null&&(bau.status==1||bau.status==2)&&(q.P-bau.Platz).sqrMagnitude<.04f)continue;
    if(Siedlungen.GrundstueckPruefen(this,sied.id,q.P))frei++;}
  var profil=SiedlungsProfilFinden(sied.id);
  if(frei==0&&profil?.grad!=null&&profil.grad.grad>=2&&Siedlungen.SucheBauplatz(this,sied.id,0,sied.P,out var kandidat,out _,true)){
    if(bau==null||bau.status!=1&&bau.status!=2||(kandidat-bau.Platz).sqrMagnitude>=.04f)frei=1;
  }
  return frei;
 }
 public SiedlungsLage SiedlungsLageErmitteln(int id){
  var sied=SiedlungId(id);var d=Wirtschaft;if(sied==null||d?.buch==null)return null;var profil=SiedlungsProfilFinden(id);var e=profil?.einzug;
  int anzahl=e!=null&&e.status>=2?1:0,belegt=e!=null?1:0,arbeit=0;bool offen=false;int brot=profil==null?0:d.buch.Frei(profil.lager,"brot");
  var arbeitsIds=new HashSet<string>();
  if(e!=null){var h=SiedlungsHaus(sied,e.haus);if(h!=null){if(SiedlungsFussweg(Siedlungen.Bett(h),e.Heim,h,out var weg)){arbeit++;arbeitsIds.Add("wirtschaft.feldkraft");}}}
  if(profil?.externe!=null)foreach(var x in profil.externe){
    belegt++;var h=SiedlungsHaus(sied,x.haus);bool istSchmied=x.akteur==SchmiedPerson.Id,istWirt=x.akteur==WirtPerson.Id;var sm=istSchmied?Schmied:null;var wi=istWirt?Wirt:null;var fach=WirtschaftFach(x.akteur);
    var pos=istSchmied?(sm==null?(Vector2?)null:sm.Ort):istWirt?(wi==null?(Vector2?)null:wi.Ort):fach!=null?(Vector2?)fach.Ort:SiedlungsAkteurOrt?.Invoke(x.akteur);var job=istSchmied?(sm==null?null:new SiedlungsArbeitsplatz{id=SchmiedPerson.ArbeitsId,ort=sm.Arbeitsort}):istWirt?(wi==null?null:new SiedlungsArbeitsplatz{id=WirtPerson.ArbeitsId,ort=wi.Arbeitsort}):fach!=null?new SiedlungsArbeitsplatz{id="wirtschaft."+fach.beruf,ort=fach.Arbeitsort}:SiedlungsArbeitsort?.Invoke(x.akteur);
    if(h==null||!pos.HasValue||!SiedlungsPunktGueltig(pos.Value)||job==null||!SiedlungsPunktGueltig(job.ort)||job.id!=x.arbeit){offen=true;continue;}
    if(!(istWirt?WirtFussweg(wi,Siedlungen.Bett(h),job.ort,h,out var weg):SiedlungsFussweg(Siedlungen.Bett(h),job.ort,h,out weg))){offen=true;continue;}
    if(istSchmied&&sm.status==1||istWirt&&wi.status==1||fach!=null&&fach.phase==3)continue;anzahl++;arbeit++;arbeitsIds.Add(job.id);
  }
  bool wege=!offen&&arbeit>=anzahl;
  return new SiedlungsLage{bewohner=anzahl,belegteBetten=belegt,betten=Siedlungen.Wohnbetten(sied),nahrung=brot,verbrauchProTag=1,
   arbeitsplaetze=arbeitsIds.Count,erreichbareArbeit=arbeit,freieGrundstuecke=SiedlungsFreieGrundstuecke(sied),
   wasser=!g.Bruch?Siedlungen.AnzahlBauten(sied,1)>0:profil!=null&&profil.wasserLager>=Mathf.Max(1,anzahl),wasserVorratPruefen=g.Bruch,wasserVorrat=profil?.wasserLager??0,sicher=SiedlungsSicher(sied),wege=wege,markt=Siedlungen.AnzahlBauten(sied,4)>0,pruefungOffen=offen};
 }
 // An external resident may only be registered after the authoritative NPC
 // system places that actual actor at the real, unoccupied bed.
 public bool SiedlungsBewohnerBestaetigen(int id,int hausId,string akteur,out string grund){
  grund="";var sied=SiedlungId(id);var d=Wirtschaft;var haus=SiedlungsHaus(sied,hausId);var profil=SiedlungsProfilFinden(id);
  if(sied==null||d?.buch==null||haus==null||profil==null||!SiedlungDarf(id,"held","einzug")||!BerufAkteurGueltig(akteur)||akteur=="held"||akteur=="dorf.feldkraft"){grund="Ort, Akteur oder Recht fehlt.";return false;}
  if(SiedlungsAntragReserviert(id,hausId,akteur)||profil.einzug!=null&&profil.einzug.haus==hausId){grund="Bett bereits belegt oder beantragt.";return false;}
  if(s.siedlungsZukunft?.orte!=null)foreach(var ort in s.siedlungsZukunft.orte)if(ort?.externe!=null)foreach(var x in ort.externe)if(x.akteur==akteur||ort==profil&&x.haus==hausId){grund="Akteur oder Bett bereits belegt.";return false;}
  var pos=SiedlungsAkteurOrt?.Invoke(akteur);var job=SiedlungsArbeitsort?.Invoke(akteur);
  if(!pos.HasValue||!SiedlungsPunktGueltig(pos.Value)||(pos.Value-Siedlungen.Bett(haus)).sqrMagnitude>.25f||(p.ort-pos.Value).sqrMagnitude>16||k.gefahr>0||job==null||!SiedlungsPunktGueltig(job.ort)||!BerufAkteurGueltig(job.id)){grund="Bewohner am Bett oder Arbeitsnachweis fehlt.";return false;}
  if(job.id=="wirtschaft.feldkraft"){grund="Arbeitsplatz bereits vergeben.";return false;}
  if(profil.externe!=null)foreach(var x in profil.externe)if(x.arbeit==job.id){grund="Arbeitsplatz bereits vergeben.";return false;}
  bool erreicht=SiedlungsFussweg(Siedlungen.Bett(haus),job.ort,haus,out var weg);
  var lage=SiedlungsLageErmitteln(id);if(lage==null){grund="Siedlungslage fehlt.";return false;}lage.wege=lage.wege&&erreicht;lage.erreichbareArbeit+=erreicht?1:0;
  if(!Siedlungsregeln.Einzug(lage,out grund,profil.vorgaben))return false;
  if(profil.externe==null)profil.externe=new List<SiedlungsBewohnerExtern>();profil.externe.Add(new SiedlungsBewohnerExtern{akteur=akteur,arbeit=job.id,haus=hausId});geaendert=true;return true;
 }
 public bool SiedlungsEinzugStart(int id,int hausId,out string grund)=>SiedlungsEinzugStartIntern(id,hausId,true,out grund);
 bool SiedlungsEinzugStartIntern(int id,int hausId,bool ansprechen,out string grund){
  grund="";var sied=SiedlungId(id);var d=Wirtschaft;var haus=SiedlungsHaus(sied,hausId);if(sied==null||d?.buch==null||!d.npcBereit||haus==null||!SiedlungDarf(id,"held","einzug")){grund="Siedlung, Haus oder Recht fehlt.";return false;}
  if((ansprechen&&(p.ort-d.NpcOrt).sqrMagnitude>16)||k.gefahr>0){grund="Die Feldkraft an einem sicheren Ort ansprechen.";return false;}
  if(FeldkraftBoteBeschaeftigt||PersonenGangAktiv||SiedlungsEinzugFeldkraft()!=null||AktuelleBaustelle!=null&&(AktuelleBaustelle.status==1||AktuelleBaustelle.status==2||AktuelleBaustelle.status==5)||AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur=="dorf.feldkraft"&&AktuelleBerufsaktion.phase!=3){grund="Die Feldkraft ist schon gebunden.";return false;}
  var profil=SiedlungsProfilFinden(id);if(SiedlungsAntragReserviert(id,hausId,"dorf.feldkraft")){grund="Bett ist für einen Wohnantrag reserviert.";return false;}if(profil?.externe!=null)foreach(var x in profil.externe)if(x!=null&&x.haus==hausId){grund="Bett bereits belegt.";return false;}int brot=profil==null?0:d.buch.Frei(profil.lager,"brot");var bett=Siedlungen.Bett(haus);List<Vector2> hin=null,zurueck=null;
  bool weg=g.Frei(bett,.34f,Offen,true)&&SiedlungsFussweg(d.NpcOrt,bett,haus,out hin)&&SiedlungsFussweg(bett,d.NpcOrt,haus,out zurueck);
  var lage=SiedlungsLageErmitteln(id);if(lage==null){grund="Siedlungslage fehlt.";return false;}
  lage.erreichbareArbeit+=weg?1:0;lage.arbeitsplaetze++;lage.wege=lage.wege&&weg;
  if(!Siedlungsregeln.Einzug(lage,out grund,profil?.vorgaben))return false;
  profil=profil??SiedlungsProfilAnlegen(id);profil.einzug=new SiedlungsEinzug{akteur="dorf.feldkraft",haus=hausId,status=1,heimX=d.npcX,heimZ=d.npcZ,bettX=bett.x,bettZ=bett.y,weg=hin};SiedlungsAntragErledigt(id,hausId,"dorf.feldkraft");geaendert=true;grund="Die Feldkraft geht zum reservierten Bett.";return true;
 }
 bool SiedlungsEinzugsWeg(SiedlungsEinzug e,Vector2 ziel,int status,out string grund){
  grund="";var d=Wirtschaft;if(e==null||d==null){grund="Feldkraft fehlt.";return false;}
  var haus=SiedlungsHaus(Siedlungen.FuerGebiet(s,g.id),e.haus);if(!SiedlungsFussweg(d.NpcOrt,ziel,haus,out var weg)){grund="Der Weg ist blockiert.";return false;}
  e.weg=weg;e.wegIndex=0;e.status=status;e.ruhe=0;geaendert=true;return true;
 }
 public bool SiedlungsWegZurArbeit(out string grund){
  grund="";var e=SiedlungsEinzugFeldkraft();var d=Wirtschaft;if(e==null||e.status!=2||d==null||FeldkraftBoteBeschaeftigt||PersonenGangAktiv||k.gefahr>0||(p.ort-d.NpcOrt).sqrMagnitude>16){grund="Die Feldkraft sicher am Bett ansprechen.";return false;}
  return SiedlungsEinzugsWeg(e,e.Heim,3,out grund);
 }
 public bool SiedlungsWegNachHause(out string grund){
  grund="";var e=SiedlungsEinzugFeldkraft();var d=Wirtschaft;if(e==null||e.status!=4||d==null||FeldkraftBoteBeschaeftigt||PersonenGangAktiv||k.gefahr>0||(p.ort-d.NpcOrt).sqrMagnitude>16){grund="Die Feldkraft am Arbeitsplatz ansprechen.";return false;}
  if(AktuelleBaustelle!=null&&(AktuelleBaustelle.status==1||AktuelleBaustelle.status==2||AktuelleBaustelle.status==5)||AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur==e.akteur&&AktuelleBerufsaktion.phase!=3){grund="Die Feldkraft ist beschäftigt.";return false;}
  return SiedlungsEinzugsWeg(e,e.Bett,1,out grund);
 }
 void SiedlungsEinzugTick(float dt){
  var e=SiedlungsEinzugFeldkraft();var d=Wirtschaft;if(e==null||d==null||dt<=0||!g.Bruch||FeldkraftBoteBeschaeftigt||PersonenGangAktiv||DorfFuehrt(FeldPerson))return;
  float phase=Mathf.Repeat(k.zeit/TalfaunaTal.TagLaenge+.25f,1f);bool nacht=phase>=.65f&&phase<.95f;
  if(e.status==2){e.ruhe=Mathf.Min(300,e.ruhe+dt);if(!nacht&&e.ruhe>=20&&!SiedlungsBauGefahr(d.NpcOrt))SiedlungsEinzugsWeg(e,e.Heim,3,out _);return;}
  if(e.status==4){bool baut=AktuelleBaustelle!=null&&(AktuelleBaustelle.status==1||AktuelleBaustelle.status==2||AktuelleBaustelle.status==5);bool arbeitet=AktuelleBerufsaktion!=null&&AktuelleBerufsaktion.akteur==e.akteur&&AktuelleBerufsaktion.phase!=3;
    if(nacht&&!baut&&!arbeitet&&!SiedlungsBauGefahr(d.NpcOrt))SiedlungsEinzugsWeg(e,e.Bett,1,out _);return;}
  if(e.status!=1&&e.status!=3)return;
  if(SiedlungsBauGefahr(d.NpcOrt))return;
  while(e.wegIndex<e.weg.Count&&(d.NpcOrt-e.weg[e.wegIndex]).sqrMagnitude<.04f)e.wegIndex++;
  if(e.wegIndex>=e.weg.Count){e.status=e.status==1?2:4;e.ruhe=0;geaendert=true;return;}
  var vor=d.NpcOrt;var delta=e.weg[e.wegIndex]-vor;var neu=DorfSchritt(FeldPerson,vor,delta,1.3f*dt);
  d.npcX=neu.x;d.npcZ=neu.y;if((neu-vor).sqrMagnitude<.000001f){e.stillstand+=dt;if(e.stillstand>=3){var ziel=e.status==1?e.Bett:e.Heim;var haus=SiedlungsHaus(Siedlungen.FuerGebiet(s,g.id),e.haus);if(SiedlungsFussweg(vor,ziel,haus,out var route)){e.weg=route;e.wegIndex=0;}e.stillstand=0;}}else e.stillstand=0;geaendert=true;
 }
 void SiedlungsTag(){
  if(s.siedlungsZukunft?.orte==null||Wirtschaft?.buch==null)return;var w=Wirtschaft.buch;
  foreach(var profil in s.siedlungsZukunft.orte){if(profil==null||profil.gebiet!=g.id)continue;var lage=SiedlungsLageErmitteln(profil.id);if(lage==null)continue;
   if(lage.pruefungOffen)continue;
   if(lage.bewohner>0){int versorgt=Math.Min(lage.bewohner,w.Frei(profil.lager,"brot"));if(versorgt>0)w.Verbrauchen(profil.lager,"brot",versorgt);if(versorgt<lage.bewohner)profil.hungertage++;else profil.hungertage=0;lage.nahrung=w.Frei(profil.lager,"brot");}
   if(g.Bruch&&lage.bewohner>0){int getrunken=Math.Min(lage.bewohner,profil.wasserLager);profil.wasserLager-=getrunken;profil.wasserAus+=getrunken;if(getrunken<lage.bewohner)profil.wasserMangelTage=Math.Min(100000,profil.wasserMangelTage+1);else profil.wasserMangelTage=0;lage.wasser=profil.wasserMangelTage==0;}if(profil.hungertage>0)lage.sicher=false;Siedlungsregeln.Tag(profil.grad,lage,profil.vorgaben);if(profil.selbstbau)SiedlungsAutoBauPlanen(profil.id,out _);geaendert=true;
  }
 }
}
}
