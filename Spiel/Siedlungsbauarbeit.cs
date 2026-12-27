using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class SiedlungsBauvorhaben {
 public int id,siedlung,gebiet,art,status,wegIndex,splitter,hausErgebnis; // 1 hin, 2 baut, 3 fertig, 4 abgebrochen, 5 Rückweg
 public float x,z,standX,standZ,heimX,heimZ,arbeit,dauer,stillstand;
 public string lager,arbeiter,grund,holzQuelle,bewerber;
 public List<Vector2> weg;
 public Vector2 Platz=>new Vector2(x,z);public Vector2 Stand=>new Vector2(standX,standZ);public Vector2 Heim=>new Vector2(heimX,heimZ);
}
[Serializable] public sealed class SiedlungsZukunft {public SiedlungsBauvorhaben bau;public List<SiedlungsProfil> orte=new List<SiedlungsProfil>();}
public partial class Fahrt {
 const int Bauholz=2;
 public SiedlungsBauvorhaben AktuelleBaustelle=>s.siedlungsZukunft?.bau;
 public bool SiedlungsBauStart(int siedlung,int art,Vector2 platz,out string grund)=>SiedlungsBauStartQuelle(siedlung,art,platz,"spieler",out grund);
 bool SiedlungsBauStartQuelle(int siedlung,int art,Vector2 platz,string quelle,out string grund){
  grund="";if(!g.Bruch||probe||p.hp<=0||k.gefahr>0){grund="Die Baustelle ist gerade nicht zugänglich.";return false;}
  if(SiedlungsEinzugBeschaeftigt()){grund="Die Feldkraft ist beim Einzug oder ruht im Bett.";return false;}
  if(FeldkraftBoteBeschaeftigt||PersonenGangAktiv){grund="Die Feldkraft ist als Bote oder Gast unterwegs.";return false;}
  if(!SiedlungDarf(siedlung,"held","bauen")){grund="Baurecht fehlt.";return false;}
  var d=Wirtschaft;if(d?.buch==null||!d.npcBereit){grund="Die Feldkraft und das Dorfwirtschaftslager fehlen.";return false;}
  var alt=AktuelleBaustelle;if(alt!=null&&(alt.status==1||alt.status==2||alt.status==5)){grund="Die Feldkraft arbeitet bereits an einer Baustelle.";return false;}
  if(alt!=null&&alt.status==3&&!string.IsNullOrEmpty(alt.bewerber)){grund="Der vorherige Wohnantrag wartet auf den Einzug.";return false;}
  var v=AktuelleBerufsaktion;if(v!=null&&v.akteur=="dorf.feldkraft"&&(v.phase==1||v.phase==2)){grund="Die Feldkraft ist bereits beschäftigt.";return false;}
  if(!Siedlungen.BauPruefen(this,siedlung,art,platz,out grund))return false;
  if(d.buch.Frei(quelle,"holz")<Bauholz){grund="Zwei Holz im angegebenen Lager fehlen.";return false;}
  var weg=new List<Vector2>();Vector2 stand=default;bool gefunden=false;float abstand=Siedlungen.BauRadius(art)+.65f;
  for(int i=0;i<16&&!gefunden;i++){
   float a=i*Mathf.PI/8;var q=platz+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*abstand;
   if(!g.Frei(q,.34f,Offen,true)||Wasserreise.Tiefe(g,q)>.05f)continue;
   weg.Clear();if(!g.suche.Finde(d.NpcOrt,q,Offen,weg)||weg.Count==0||(weg[weg.Count-1]-q).sqrMagnitude>.25f)continue;
   stand=q;gefunden=true;
  }
  if(!gefunden){grund="Kein erreichbarer Arbeitsstand für die Feldkraft.";return false;}
  string lager="baustelle."+siedlung;var w=d.buch;
  if(w.Akt(lager)==null&&!w.Akteur(lager,2,0,1,"baustelle","siedlung."+siedlung)){grund="Baulager nicht verfügbar.";return false;}
  if(w.Bestand(lager,"holz")!=0){grund="Ein früheres Baulager ist noch belegt.";return false;}
  int id=BerufVorgangReservieren();if(id==0){grund="Keine freie Vorgangsnummer.";return false;}
  if(!w.Uebertragen(quelle,lager,"holz",Bauholz,0)){grund="Bauholz konnte nicht reserviert werden.";return false;}
  s.splitter-=Siedlungen.BauKosten[art];if(s.siedlungsZukunft==null)s.siedlungsZukunft=new SiedlungsZukunft();
  s.siedlungsZukunft.bau=new SiedlungsBauvorhaben{id=id,siedlung=siedlung,gebiet=g.id,art=art,status=1,x=platz.x,z=platz.y,standX=stand.x,standZ=stand.y,heimX=d.npcX,heimZ=d.npcZ,dauer=20,splitter=Siedlungen.BauKosten[art],lager=lager,holzQuelle=quelle,arbeiter="dorf.feldkraft",weg=new List<Vector2>(weg)};
  geaendert=true;grund="Baustelle reserviert. Die Feldkraft geht zum Bauplatz.";return true;
 }
 public bool SiedlungsBauAbbrechen(out string grund){
  grund="Keine aktive Baustelle.";var b=AktuelleBaustelle;var w=Wirtschaft?.buch;if(b==null||b.status<1||b.status>2||w==null)return false;
  if(!SiedlungDarf(b.siedlung,"held","abbrechen")||g.id!=b.gebiet||(p.ort-b.Platz).sqrMagnitude>16||k.gefahr>0){grund="Zum sicheren Bauplatz gehen, um Material zurückzuholen.";return false;}
  if((long)s.splitter+b.splitter>int.MaxValue||!w.Uebertragen(b.lager,string.IsNullOrEmpty(b.holzQuelle)?"spieler":b.holzQuelle,"holz",Bauholz,0)){grund="Rückgabe in den Beutel derzeit nicht möglich.";return false;}
  s.splitter+=b.splitter;b.splitter=0;b.status=4;b.bewerber=null;b.grund="abgebrochen";geaendert=true;grund="Baustelle abgebrochen, Holz an sein Ursprungslager und Splitter zurückgegeben.";return true;
 }
 // The owner explicitly enables automatic work; only actual unallocated housing
 // demand, locally stored wood and the existing owner purse can trigger it.
 public bool SiedlungsAutoBauPlanen(int id,out string grund){
  grund="Kein freigegebener Wohnungsbedarf.";var sied=SiedlungId(id);var profil=SiedlungsProfilFinden(id);var d=Wirtschaft;
  if(sied==null||profil==null||!profil.selbstbau||!SiedlungDarf(id,"held","bauen")||d?.buch==null||!d.npcBereit)return false;
  bool feldBraucht=SiedlungsEinzugFeldkraft()==null;bool schmiedBraucht=Schmied!=null&&Schmied.haus==0;if(!feldBraucht&&!schmiedBraucht)return false;
  var lage=SiedlungsLageErmitteln(id);if(lage==null||lage.pruefungOffen){grund="Wohnungsbedarf noch nicht geklärt.";return false;}if(lage.betten>lage.belegteBetten){grund="Ein vorhandenes Bett ist bereits verfügbar.";return false;}
  if(d.buch.Frei(profil.lager,"holz")<Bauholz){grund="Im Siedlungslager fehlen zwei Holz.";return false;}
  if(!Siedlungen.SucheBauplatz(this,id,0,sied.P,out var platz,out grund))return false;
  return SiedlungsBauStartQuelle(id,0,platz,profil.lager,out grund);
 }
 // An actual homeless person requests a home in person; the available field worker builds it.
 public bool SiedlungsWohnantrag(int id,string akteur,out string grund){
  grund="Wohnantrag nicht verfügbar.";var sied=SiedlungId(id);var profil=SiedlungsProfilFinden(id);var d=Wirtschaft;
  if(sied==null||profil==null||d?.buch==null||!SiedlungDarf(id,"held","bauen")||!SiedlungDarf(id,"held","einzug"))return false;
  Vector2 ort;if(akteur=="dorf.feldkraft"){if(SiedlungsEinzugFeldkraft()!=null)return false;ort=d.NpcOrt;}
  else if(akteur==SchmiedPerson.Id){if(Schmied==null||Schmied.haus!=0||Schmied.status!=0)return false;ort=Schmied.Ort;}
  else if(akteur==WirtPerson.Id){if(Wirt==null||Wirt.haus!=0||Wirt.status!=0)return false;ort=Wirt.Ort;}
  else return false;
  if((p.ort-ort).sqrMagnitude>16||k.gefahr>0||SiedlungsBauGefahr(ort)){grund="Die wohnungsuchende Person sicher persönlich ansprechen.";return false;}
  var lage=SiedlungsLageErmitteln(id);if(lage==null||lage.pruefungOffen){grund="Wohnungsbedarf ist noch nicht geklärt.";return false;}
  if(lage.betten>lage.belegteBetten){grund="Ein freies Bett ist bereits vorhanden.";return false;}
  int art=sied.stufe>=2?7:0;
  if(!Siedlungen.SucheBauplatz(this,id,art,sied.P,out var platz,out grund)){
   if(art!=7)return false;art=0;if(!Siedlungen.SucheBauplatz(this,id,art,sied.P,out platz,out grund))return false;
  }
  if(!SiedlungsBauStartQuelle(id,art,platz,profil.lager,out grund))return false;
  AktuelleBaustelle.bewerber=akteur;geaendert=true;grund="Wohnantrag angenommen: "+Siedlungen.BauName(art)+". Die Feldkraft baut mit reserviertem Holz und Splittern.";return true;
 }
 public bool SiedlungsWohnantragFreigeben(out string grund){
  var b=AktuelleBaustelle;grund="Kein offener Wohnantrag.";if(b==null||b.status!=3||string.IsNullOrEmpty(b.bewerber))return false;
  if(k.gefahr>0||p.hp<=0||!SiedlungDarf(b.siedlung,"held","einzug")||(p.ort-b.Platz).sqrMagnitude>36){grund="Das fertige Haus sicher aufsuchen und Einzugsrecht nutzen.";return false;}
  b.bewerber=null;geaendert=true;grund="Der Wohnantrag ist aufgehoben; das gebaute Haus bleibt frei.";return true;
 }
 void SiedlungsWohnantragEinzug(SiedlungsBauvorhaben b){
  if(b==null||b.hausErgebnis==0||string.IsNullOrEmpty(b.bewerber))return;
  string grund;bool ok=b.bewerber=="dorf.feldkraft"?SiedlungsEinzugStartIntern(b.siedlung,b.hausErgebnis,false,out grund):b.bewerber==SchmiedPerson.Id?SiedlungsSchmiedEinzugStartIntern(b.siedlung,b.hausErgebnis,false,out grund):SiedlungsWirtEinzugStartIntern(b.siedlung,b.hausErgebnis,false,out grund);
  b.grund=ok?"Wohnantrag: Einzug begonnen":"Einzug offen: "+grund;if(ok)b.bewerber=null;geaendert=true;
 }
 bool SiedlungsBauGefahr(Vector2 ort){foreach(var m in k.gegner)if(m!=null&&m.hp>0&&(m.ort-ort).sqrMagnitude<36)return true;return false;}
 void SiedlungsBauTick(float dt){
  var b=AktuelleBaustelle;var d=Wirtschaft;if(b==null||(b.status!=1&&b.status!=2&&b.status!=5)||d==null||!d.npcBereit||dt<=0||g.id!=b.gebiet)return;
  if(SiedlungsBauGefahr(d.NpcOrt)){b.grund="Gefahr am Arbeitsort";return;}
  if(b.status==1||b.status==5){
   bool rueck=b.status==5;var ziel=rueck?b.Heim:b.Stand;
   while(b.wegIndex<b.weg.Count&&(d.NpcOrt-b.weg[b.wegIndex]).sqrMagnitude<.04f)b.wegIndex++;
   if(b.wegIndex<b.weg.Count){var vor=d.NpcOrt;Vector2 delta=b.weg[b.wegIndex]-vor;var neu=g.Gehe(vor,delta.normalized*Mathf.Min(delta.magnitude,1.3f*dt),.34f,Offen,true);
     d.npcX=neu.x;d.npcZ=neu.y;if((neu-vor).sqrMagnitude<.000001f){b.stillstand+=dt;b.grund="Weg blockiert";if(b.stillstand>=3){var neuWeg=new List<Vector2>();if(g.suche.Finde(vor,ziel,Offen,neuWeg)&&neuWeg.Count>0&&(neuWeg[neuWeg.Count-1]-ziel).sqrMagnitude<.25f){b.weg=neuWeg;b.wegIndex=0;b.grund="Neuer Weg";}b.stillstand=0;}}else{b.stillstand=0;b.grund="";}geaendert=true;return;}
   if((d.NpcOrt-ziel).sqrMagnitude>.5f){b.grund="Ziel nicht erreicht";return;}
   if(rueck){b.status=3;b.grund="";SiedlungsWohnantragEinzug(b);geaendert=true;return;}b.status=2;b.grund="";
  }
  if(b.status!=2)return;b.arbeit=Mathf.Min(b.dauer,b.arbeit+dt);geaendert=true;if(b.arbeit<b.dauer)return;
  var w=d.buch;if(w==null||w.Frei(b.lager,"holz")<Bauholz){b.grund="Reserviertes Bauholz fehlt";return;}
  if(!Siedlungen.BaueVorausbezahlt(this,b.siedlung,b.art,b.Platz,out string grund)){b.grund=grund;return;}
  var sied=SiedlungId(b.siedlung);if(sied?.bauten!=null)foreach(var haus in sied.bauten)if(haus!=null&&haus.art==b.art&&(haus.P-b.Platz).sqrMagnitude<.01f){b.hausErgebnis=haus.id;break;}
  if(!w.Verbrauchen(b.lager,"holz",Bauholz))throw new InvalidOperationException("Baulager nach Prüfung inkonsistent");
  b.splitter=0;BerufLernenEinmal(b.arbeiter,"maurer",10,b.id);
  var heimweg=new List<Vector2>();if(g.suche.Finde(d.NpcOrt,b.Heim,Offen,heimweg)&&heimweg.Count>0&&(heimweg[heimweg.Count-1]-b.Heim).sqrMagnitude<.25f){b.weg=heimweg;b.wegIndex=0;b.status=5;b.grund="Rückweg";}
  else{b.status=3;b.grund="Rückweg blockiert; die Feldkraft bleibt vor Ort.";}geaendert=true;
 }
}
}
