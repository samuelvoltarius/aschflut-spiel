using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// C10: Geführte Gänge der vorhandenen Dorfbewohner. Eine freie Person geht zu Fuß zu einem echten Ziel,
// tut dort etwas mit Wirkung und kehrt zurück. Kein Versetzen: Ist der Weg versperrt, wird neu gesucht.
public partial class Fahrt {
 const string DorfUnterbrechung="Dorfleben: ";
 const float DorfTempo=1.3f,DorfLauf=2.7f;
 // Kurzlebige Beobachtungen, bewusst nicht gespeichert.
 readonly Dictionary<string,float> dorfHimmel=new Dictionary<string,float>();
 readonly Dictionary<string,float> dorfTakt=new Dictionary<string,float>();
 float dorfBlick,dorfBeistandAb;int dorfSiege=-1,dorfSuchen;
 // Woher der letzte Stoß gegen ein Haus kam: "spieler" (Kunst oder Schuss) oder "brand".
 public string DorfStossquelle="spieler";
 public Func<Vector2,float,Vector2?> DorfBrandNahe;public Action<Vector2,float> DorfLoeschen;
 public string DorfRedeName{get;private set;}public string DorfRedeText{get;private set;}public float DorfRedeBis{get;private set;}
 void DorfSage(string id,string text,float dauer=5){var q=DorfOrt(id);if(!q.HasValue||(q.Value-p.ort).sqrMagnitude>196)return;DorfRedeName=DorfName(id);DorfRedeText=text;DorfRedeBis=k.zeit+dauer;}

 static partial void DorfMessen(bool an);
 void DorfTick(float dt){DorfMessen(true);DorfTakten(dt);DorfMessen(false);}
 void DorfTakten(float dt){
  if(!g.Bruch||probe||dt<=0)return;if(Dorf==null)DorfLaden();
  var wetter=DorfWetter!=null?DorfWetter():new Vector4(0,14,0,1);dorfSuchen=0;DorfSuchenTakt();DorfNachholen();
  dorfBlick-=dt;bool blick=dorfBlick<=0;if(blick){dorfBlick=1;DorfBeobachten();DorfGruessen();}
  foreach(var id in dorfIds){
   var o=DorfOrt(id);if(!o.HasValue)continue;var a=DorfPersonVon(id);
   if(a==null){a=new DorfPerson{id=id,warte=.3f*Array.IndexOf(dorfIds,id)};Dorf.leute.Add(a);}
   if(blick||!dorfHimmel.ContainsKey(id))dorfHimmel[id]=DorfHimmel!=null?Mathf.Clamp01(DorfHimmel(o.Value)):1;
   if(id==VesperPerson)continue;DorfBeduerfnisse(a,o.Value,dt,wetter,dorfHimmel[id]);
   dorfRechnet=false;dorfTaktLetzt=null; // solange ein Weg gerechnet wird, stellt dieselbe Person im nächsten Bild dieselbe Frage
   if(a.stufe>0){DorfFuehre(a,o.Value,dt,wetter);if(dorfRechnet)dorfTakt.Remove(a.id+".wache");}
   else{a.warte=Mathf.Max(0,a.warte-dt);if(a.warte<=0){a.warte=.6f;DorfEntscheide(a,o.Value,wetter);if(dorfRechnet)a.warte=0;else if(a.stufe==0)DorfArbeitAufnehmen(a);}}
   dorfRechnet=false;
  }
 }

 // ------------------------------------------------ Entscheiden: das Dringendste zuerst
 void DorfEntscheide(DorfPerson a,Vector2 ort,Vector4 w){
  if(DorfUebernehmbar(a.id,true)){
   var feind=DorfFeind(ort,8.5f);if(feind!=null&&DorfGefahr(a,ort,feind))return;
   if(DorfHitze!=null&&DorfHitze(ort)>.34f){var brand=DorfBrandNahe?.Invoke(ort,8);if(brand.HasValue&&DorfFliehe(a,ort,brand.Value,"Das Feuer ist zu nah")){DorfRufen(a.id,"gefahr");return;}}
   if(p.hp>0&&p.hp<fx.hp*.35f&&k.zeit>=dorfBeistandAb&&DorfVerhaeltnis(a.id,"spieler")>-15&&(p.ort-ort).sqrMagnitude<196&&BedarfKontakt(ort,p.ort,14)&&DorfFeind(p.ort,8)==null&&!DorfVergeben(Dorfzweck.Beistand,"spieler")){
    if(DorfZiel(a,ort,p.ort,1.1f,Dorfzweck.Beistand,"spieler","Die Spielfigur ist verletzt"))return;}
  }
  if(dorfRechnet)return;if(!DorfUebernehmbar(a.id,false))return;if(dorfSuchen>0){a.warte=.05f;return;}float himmel=dorfHimmel.TryGetValue(a.id,out var h)?h:1;
  var feuer=DorfBrandNahe?.Invoke(ort,26);if(feuer.HasValue&&DorfAnzahl(Dorfzweck.Loeschen)<2&&DorfTaktFrei(a.id+".loeschen",12)&&DorfQuelle(ort,45,out var eimer)&&DorfGehe(a,ort,eimer,Dorfzweck.Loeschen,"wasser","Holt Wasser gegen den Brand"))return;if(dorfRechnet)return;
  var bot=Bote;if(bot!=null&&bot.phase==2&&bot.gesucht&&bot.akteur!=a.id&&!DorfWeiss(a.id,"suche."+bot.id)&&DorfAnzahl(Dorfzweck.Suche)==0&&DorfBesterFreund(BoteAkteur(bot),a.id)&&(bot.sichtung-ort).sqrMagnitude<3600){
   if(DorfZiel(a,ort,bot.sichtung,1.5f,Dorfzweck.Suche,BoteAkteur(bot),DorfName(BoteAkteur(bot))+" ist nicht zurückgekehrt")){DorfErinnere(a.id,BoteAkteur(bot),"ist nicht zurückgekehrt",0,"suche."+bot.id);DorfSage(a.id,DorfName(BoteAkteur(bot))+" ist überfällig. Ich sehe nach.");return;}if(dorfRechnet)return;}
  // Wetter: nur wer im Freien steht, sucht ein Dach.
  if(w.x>.4f&&himmel>.6f&&DorfTaktFrei(a.id+".schutz",10)){if(DorfDach(a.id,ort,out var dach)&&DorfGehe(a,ort,dach,Dorfzweck.Schutz,"",w.z>.6f?"Gewitter zieht auf":"Es regnet"))return;if(dorfDachOffen){a.warte=.05f;return;}a.grund="Kein erreichbares Dach";DorfTaktFrei(a.id+".ohnedach",60);}
  if(a.kaelte>=55&&DorfTaktFrei(a.id+".waerme",15)&&DorfFeuer(ort,45,out var glut)&&DorfGehe(a,ort,glut,Dorfzweck.Waerme,"","Durchgefroren"))return;if(dorfRechnet)return;
  if(a.durst>=60&&DorfTaktFrei(a.id+".wasser",15)){if(DorfQuelle(ort,60,out var brunnen)&&DorfGehe(a,ort,brunnen,Dorfzweck.Trinken,"","Durstig"))return;if(dorfRechnet)return;if(a.id==Vorortkraft.Id){a.durst=20;a.grund="Aus dem Wasserfass am Stauweg getrunken";}else a.grund="Kein erreichbares Wasser";}
  // Müller und Bäcker holen ihr Brot weiter über den vorhandenen Ablauf.
  if(a.hunger>=60&&WirtschaftFach(a.id)==null&&a.id!=Vorortkraft.Id&&DorfMahlMoeglich(a)&&DorfTaktFrei(a.id+".essen",20)&&DorfZiel(a,ort,Wirtschaft.Platz(2),1.3f,Dorfzweck.Essen,"","Hungrig"))return;if(dorfRechnet)return;
  if(!DorfNacht&&StoerungEntscheide(a,ort))return;if(dorfRechnet)return;
  if(DorfNacht){if(DorfHaus(a.id)==null&&a.muede>15&&DorfTaktFrei(a.id+".nacht",25)){
    if(!SchneiderBleibtDaheim(a.id)&&(DorfFeuer(ort,40,out var lager)||DorfDach(a.id,ort,out lager)&&!DorfVersperrt(lager))){if(DorfGehe(a,ort,lager,Dorfzweck.Nachtruhe,"","Kein eigenes Bett, ruht am Feuer"))return;}if(dorfRechnet)return;
    if(DorfGehe(a,ort,ort,Dorfzweck.Nachtruhe,"","Ruht am Arbeitsplatz"))return;}return;}
  if((DorfPausiert(a.id)||DorfFeierabend||a.muede>=80)&&!(DorfFeierabend&&SchneiderBleibtDaheim(a.id))&&DorfTaktFrei(a.id+".pause",DorfFeierabend?30:60)){
   if(DorfTreffpunkt(a,ort,out var platz)&&DorfGehe(a,ort,platz,Dorfzweck.Pause,"",DorfFeierabend?"Feierabend":a.muede>=80?"Erschöpft":"Pause"))return;if(dorfRechnet)return;}
  if(!DorfNacht&&WegleuteGang(a,ort))return;if(dorfRechnet)return;
  if(DorfStehtImWeg(a,ort,out var frei))DorfGehe(a,ort,frei,Dorfzweck.Ausweichen,"","Macht den Weg frei");
 }
 bool DorfTaktFrei(string was,float abstand){if(dorfTakt.TryGetValue(was,out var z)&&k.zeit<z&&z-k.zeit<=abstand)return false;dorfTakt[was]=k.zeit+abstand;dorfTaktLetzt=was;return true;}
 int DorfAnzahl(int zweck){int n=0;foreach(var a in Dorf.leute)if(a.zweck==zweck)n++;return n;}
 bool DorfVergeben(int zweck,string partner){foreach(var a in Dorf.leute)if(a.zweck==zweck&&a.partner==partner)return true;return false;}
 bool DorfWeiss(string id,string schluessel){foreach(var e in Dorf.erinnerungen)if(e.wer==id&&e.schluessel==schluessel)return true;return false;}
 bool DorfBesterFreund(string wen,string id){int wert=DorfVerhaeltnis(id,wen);foreach(var a in Dorf.leute)if(a.id!=id&&a.id!=wen&&a.id!=VesperPerson&&a.stufe==0&&DorfUebernehmbar(a.id,false)&&DorfVerhaeltnis(a.id,wen)>wert)return false;return true;}
 Wache DorfFeind(Vector2 ort,float weite){Wache best=null;float d=weite*weite;foreach(var m in k.gegner)if(m!=null&&m.hp>0){float x=(m.ort-ort).sqrMagnitude;if(x<d){d=x;best=m;}}return best;}
 // Schmied und Wirt stellen sich einem einzelnen gewöhnlichen Gegner. Wer flieht, holt sie, wenn sie erreichbar sind.
 static bool DorfMutig(string id)=>id==SchmiedPerson.Id||id==WirtPerson.Id;
 // Wer gerade Pause macht, lässt sich zu Hilfe holen; unterwegs oder in Not nicht.
 bool DorfRufbar(string id){var a=DorfPersonVon(id);return a!=null&&(a.stufe==0||a.stufe==2&&a.zweck==Dorfzweck.Pause);}
 bool DorfSchlagbar(Wache m){if(m==null||m.Boss>=0||m.elite||IstGeleitAngreifer(m))return false;int n=0;foreach(var x in k.gegner)if(x!=null&&x.hp>0&&(x.ort-m.ort).sqrMagnitude<64)n++;return n==1;}
 bool DorfGefahr(DorfPerson a,Vector2 ort,Wache feind){
  if(!BedarfKontakt(ort,feind.ort,9)&&(feind.ort-ort).sqrMagnitude>16)return false;
  if(DorfMutig(a.id)&&DorfSchlagbar(feind)&&DorfZiel(a,ort,feind.ort,feind.r+1f,Dorfzweck.Abwehr,"gegner."+feind.id,"Stellt sich "+feind.name)){DorfRufen(a.id,"mut");DorfSage(a.id,"Weg von meinen Leuten!");return true;}
  if(!DorfMutig(a.id)&&DorfAnzahl(Dorfzweck.Hilfe)==0&&DorfAnzahl(Dorfzweck.Abwehr)==0&&DorfSchlagbar(feind)){
   string wer=null;float weit=1600;foreach(var id in dorfIds)if(DorfMutig(id)&&DorfUebernehmbar(id,true)&&DorfRufbar(id)){var q=DorfOrt(id);if(q.HasValue&&(q.Value-ort).sqrMagnitude<weit&&(q.Value-feind.ort).sqrMagnitude>16){weit=(q.Value-ort).sqrMagnitude;wer=id;}}
   if(wer!=null&&DorfZiel(a,ort,DorfOrt(wer).Value,1.4f,Dorfzweck.Hilfe,wer,"Holt Hilfe gegen "+feind.name)){DorfRufen(a.id,"hilfe");DorfSage(a.id,"Hilfe! "+feind.name+" ist im Dorf!");return true;}
  }
  if(!DorfFliehe(a,ort,feind.ort,"Flieht vor "+feind.name))return false;DorfRufen(a.id,"gefahr");return true;
 }
 bool DorfFliehe(DorfPerson a,Vector2 ort,Vector2 vor,string grund){
  if(!DorfTaktFrei(a.id+".flucht",2))return false;Vector2 best=default,zweit=default;float wert=-1,wertZwei=-1;
  for(int i=0;i<16;i++)for(int ring=0;ring<3;ring++){var q=ort+Richtung(i*Mathf.PI/8)*(9+4*ring);if(!BotPunkt(q))continue;float d=Vector2.Distance(q,vor);var m=DorfFeind(q,20);if(m!=null)d=Mathf.Min(d,Vector2.Distance(q,m.ort));if(d>wert){zweit=best;wertZwei=wert;best=q;wert=d;}else if(d>wertZwei){zweit=q;wertZwei=d;}}
  if(wert>8&&DorfGehe(a,ort,best,Dorfzweck.Flucht,"",grund))return true;return wertZwei>8&&DorfGehe(a,ort,zweit,Dorfzweck.Flucht,"",grund);
 }

 // ------------------------------------------------ Orte
 bool DorfFeuer(Vector2 ort,float weite,out Vector2 platz){
  platz=default;var o=g.Feuerstellen;if(o==null)return false;float best=weite*weite;
  foreach(var f in o){if((f-ort).sqrMagnitude>=best)continue;for(int i=0;i<12;i++){var q=f+Richtung(i*Mathf.PI/6)*2.1f;if(!BotPunkt(q)||DorfBesetzt(q,.8f,null)||DorfVersperrt(q))continue;best=(f-ort).sqrMagnitude;platz=q;break;}}
  return best<weite*weite;
 }
 bool DorfQuelle(Vector2 ort,float weite,out Vector2 platz){
  platz=default;float best=weite*weite;var orte=new List<Vector2>();
  if(g.shrines!=null)foreach(var t in g.shrines)if(t!=null&&t.name=="Quellstein")orte.Add(t.P);
  var sied=Siedlungen.FuerGebiet(s,g.id);if(sied?.bauten!=null)foreach(var b in sied.bauten)if(b!=null&&b.art==1&&b.stufe>0)orte.Add(b.P);
  foreach(var f in orte){if((f-ort).sqrMagnitude>=best)continue;for(int ring=0;ring<4&&(f-ort).sqrMagnitude<best;ring++)for(int i=0;i<12;i++){var q=f+Richtung(i*Mathf.PI/6)*(1.4f+.4f*ring);if(!BotPunkt(q)||DorfBesetzt(q,.8f,null))continue;best=(f-ort).sqrMagnitude;platz=q;break;}}
  return best<weite*weite;
 }
 // Jeder Punkt kostet Sichtstrahlen nach oben. Deshalb nur ein Ring je Bild und eine Person zugleich;
 // die Suche geht im nächsten Bild weiter, ein Fehlschlag gilt eine Minute.
 readonly Dictionary<string,int> dorfRing=new Dictionary<string,int>();bool dorfDachOffen;readonly List<Vector2> dachWeg=new List<Vector2>();
 bool DorfDach(string id,Vector2 ort,out Vector2 platz){
  platz=default;dorfDachOffen=false;if(DorfHimmel==null||dorfTakt.TryGetValue(id+".ohnedach",out var z)&&k.zeit<z&&z-k.zeit<=60)return false;
  dorfRing.TryGetValue(id,out int ring);if(dorfSuchen==0){dorfSuchen=1;ring++;
   int teile=Mathf.Max(16,ring*4); // außen dichter, sonst liegen acht Meter zwischen zwei Prüfpunkten
   for(int i=0;i<teile;i++){var q=ort+Richtung(i*2*Mathf.PI/teile+ring*.2f)*ring*1.4f;if(BotPunkt(q)&&!DorfBesetzt(q,.75f,null)&&DorfHimmel(q)<.35f&&DorfFeind(q,8)==null){
    // Eine umbaute Lücke zählt nicht als Dach: ohne Weg dorthin wird im nächsten Ring weitergesucht.
    if(!DorfPfad(ort,q,dachWeg)){if(!dorfRechnet)break;dorfDachOffen=true;dorfTakt.Remove(id+".schutz");dorfTakt.Remove(id+".nass");return false;}dorfRing.Remove(id);platz=q;return true;}}}
  if(ring>=18){dorfRing.Remove(id);DorfTaktFrei(id+".ohnedach",60);return false;}
  dorfRing[id]=ring;dorfDachOffen=true;dorfTakt.Remove(id+".schutz");dorfTakt.Remove(id+".nass");return false;
 }
 // Man trifft sich: zuerst bei jemandem, der schon Pause macht, sonst am Feuer oder am Wasser.
 bool DorfTreffpunkt(DorfPerson a,Vector2 ort,out Vector2 platz){
  foreach(var b in Dorf.leute)if(b!=a&&b.stufe==2&&(b.zweck==Dorfzweck.Pause||b.zweck==Dorfzweck.Waerme)){var o=DorfOrt(b.id);if(!o.HasValue||(o.Value-ort).sqrMagnitude>1600)continue;for(int i=0;i<12;i++){platz=o.Value+Richtung(i*Mathf.PI/6)*1.3f;if(BotPunkt(platz)&&!DorfBesetzt(platz,.8f,null)&&!DorfVersperrt(platz))return true;}}
  return DorfFeuer(ort,40,out platz)||DorfQuelle(ort,40,out platz);
 }
 bool DorfBesetzt(Vector2 q,float r,string ohne){if((p.ort-q).sqrMagnitude<r*r)return true;foreach(var id in dorfIds)if(id!=ohne){var o=DorfOrt(id);if(o.HasValue&&(o.Value-q).sqrMagnitude<r*r)return true;}if(Dorf!=null)foreach(var a in Dorf.leute)if(a.id!=ohne&&a.stufe==1&&(a.Ziel-q).sqrMagnitude<r*r)return true;return KetteSteht(q,r,ohne);}
 // Freie Personen geben den Weg frei, wenn jemand auf sie zugeht.
 bool DorfStehtImWeg(DorfPerson a,Vector2 ort,out Vector2 frei){
  frei=default;Vector2 richt=default;var ab=ort-p.ort;
  if(p.unterwegs&&ab.sqrMagnitude<1.1f&&Vector2.Dot(ab.normalized,Richtung(p.richtung))>.6f)richt=Richtung(p.richtung);
  else foreach(var b in Dorf.leute){if(b==a||b.stufe!=1&&b.stufe!=3||b.stillstand<.4f||b.index>=b.weg.Count)continue;var o=DorfOrt(b.id);if(!o.HasValue||(o.Value-ort).sqrMagnitude>1.1f)continue;var v=b.weg[b.index]-o.Value;if(v.sqrMagnitude>.001f&&Vector2.Dot((ort-o.Value).normalized,v.normalized)>.4f){richt=v.normalized;break;}}
  if(richt.sqrMagnitude<.1f)return false;var quer=new Vector2(-richt.y,richt.x);if(Vector2.Dot(quer,ab)<0)quer=-quer;
  for(int i=0;i<4;i++){frei=ort+quer*(i%2==0?1.2f:-1.2f)+(i>1?-richt*.5f:Vector2.zero);if(BotPunkt(frei)&&!DorfBesetzt(frei,.6f,a.id))return true;}return false;
 }

 // ------------------------------------------------ Gehen
 bool DorfZiel(DorfPerson a,Vector2 ort,Vector2 ziel,float abstand,int zweck,string partner,string grund){
  var hin=ort-ziel;float start=hin.sqrMagnitude>.01f?Winkel(hin):0;if(hin.sqrMagnitude<=(abstand+.35f)*(abstand+.35f))return DorfGehe(a,ort,ort,zweck,partner,grund,ziel);
  for(int i=0;i<12;i++){var q=ziel+Richtung(start+(i%2==0?1:-1)*((i+1)/2)*Mathf.PI/6)*abstand;if(BotPunkt(q)&&!DorfBesetzt(q,.6f,a.id)&&DorfGehe(a,ort,q,zweck,partner,grund,ziel))return true;if(dorfRechnet||dorfSuchen>2)break;}return false;
 }
 bool DorfGehe(DorfPerson a,Vector2 ort,Vector2 ziel,int zweck,string partner,string grund,Vector2? blick=null){
  bool dringend=Dorfzweck.Dringend(zweck);var weg=new List<Vector2>();dorfEilig=dringend;bool da=DorfPfad(ort,ziel,weg);dorfEilig=false;if(!da)return false;
  var v=AktuelleBerufsaktion;if(v!=null&&v.akteur==a.id&&v.phase==1){if(!dringend)return false;BerufsaktionAbbrechen(DorfUnterbrechung+grund);a.arbeitOffen=true;}
  if(a.stufe==0){
   var f=WirtschaftFach(a.id);Vector2 heim=ort;
   if(f!=null){heim=f.Arbeitsort;if(f.phase!=0){f.phase=0;f.weg=null;f.wegIndex=0;f.quelle=null;f.grund="Gang unterbrochen: "+grund;}}
   else if(a.id==SchmiedPerson.Id)heim=Schmied.Arbeitsort;else if(a.id==Vorortkraft.Id)heim=VorortPerson.Arbeitsort;else if(a.id==WirtPerson.Id&&Wirt.status==4)heim=Wirt.Arbeitsort;
   a.heimX=heim.x;a.heimZ=heim.y;
  }
  a.zweck=zweck;a.partner=partner??"";a.grund=grund;a.weg=weg;a.index=0;a.stufe=1;a.stillstand=0;a.versuche=0;a.bis=0;a.zielX=ziel.x;a.zielZ=ziel.y;var b=blick??ziel+(ziel-ort);a.blickX=b.x;a.blickZ=b.y;geaendert=true;return true;
 }
 // Zählt für den gespeicherten Ort und für den gezeichneten: am Amboss steht der Schmied neben seinem Arbeitsort.
 static bool DorfZuNah(Vector2? o,Vector2 vor,Vector2 neu){if(!o.HasValue)return false;float nah=(o.Value-neu).sqrMagnitude;return nah<.5f&&nah<(o.Value-vor).sqrMagnitude;}
 // Gemeinsamer Fußschritt: anderen Personen rechts ausweichen, niemanden durchqueren.
 Vector2 DorfSchritt(string id,Vector2 vor,Vector2 delta,float laenge){
  float d=Mathf.Min(delta.magnitude,laenge);if(d<.0001f)return vor;var richt=delta.normalized;
  // Schwenkt der Wagen auf jemanden zu, tritt er zuerst zur freien Seite heraus.
  float tief=KarrenTiefe(vor,.34f);if(tief>0){
   Vector2 aus=vor;float best=tief-.0001f;for(int i=0;i<16;i++){var neu=g.Gehe(vor,Richtung(i*Mathf.PI/8)*laenge,.34f,Offen,true,true);float x=KarrenTiefe(neu,.34f);if(x>=best||PersonFest(neu)&&!PersonFest(vor))continue;bool belegt=false;foreach(var y in dorfIds)if(y!=id&&DorfZuNah(y==VesperPerson?PersonSicht?.Invoke(y):DorfOrt(y),vor,neu)){belegt=true;break;}if(!belegt&&!KetteImWeg(id,vor,neu)){best=x;aus=neu;}}
   if((aus-vor).sqrMagnitude>.0000005f)return aus;
  }
  for(int i=0;i<5;i++){
   float w=i==0?0:i==1?-.9f:i==2?.9f:i==3?-1.5f:1.5f;var r=w==0?richt:new Vector2(richt.x*Mathf.Cos(w)-richt.y*Mathf.Sin(w),richt.x*Mathf.Sin(w)+richt.y*Mathf.Cos(w));
   var neu=g.Gehe(vor,r*d,.34f,Offen,true,true);if((neu-vor).sqrMagnitude<.000001f||PlatzVorFuss(vor,neu,.34f,1.8f)||KarrenVorFuss(vor,neu)||KarreVorFuss(id,vor,neu)||PersonFest(neu)&&!PersonFest(vor))continue;bool eng=false;
   foreach(var x in dorfIds){if(x==id)continue;if(x!=VesperPerson&&DorfZuNah(DorfOrt(x),vor,neu)||DorfZuNah(PersonSicht?.Invoke(x),vor,neu)){eng=true;break;}}if(!eng)eng=KetteImWeg(id,vor,neu);
   if(!eng)return neu;
  }
  return vor;
 }
 // Fortschritt zum nächsten Wegpunkt. Wer hin und her weicht, ohne näher zu kommen, geht außen um das Hindernis.
 // Liefert true, wenn das Ziel selbst von einer Person besetzt ist und der Gehende schon daneben steht.
 readonly Dictionary<string,Vector3> dorfFern=new Dictionary<string,Vector3>();
 // Wer beim Ausweichen die gerade Linie zum nächsten Wegpunkt verloren hat, schiebt sich sonst an der Wand hin und her.
 string dorfVerirrt;readonly HashSet<string> dorfNeuerWeg=new HashSet<string>();
 bool DorfFest(string wer,List<Vector2> weg,ref int index,Vector2 ort,float dt){
  if(index>=weg.Count)return false;float d=(weg[index]-ort).magnitude;if(!dorfFern.TryGetValue(wer,out var f)||(int)f.z!=index||d<f.x-.05f){dorfFern[wer]=new Vector3(d,0,index);return false;}
  f.y+=dt;dorfFern[wer]=f;if(f.y<1.2f)return false;dorfFern.Remove(wer);
  Vector2? sperre=null;float nah=2.6f;var hin=weg[index]-ort;void Pruefe(Vector2 q){float x=(q-ort).sqrMagnitude;if(x<nah&&Vector2.Dot(q-ort,hin)>0){nah=x;sperre=q;}}
  Pruefe(p.ort);foreach(var id in dorfIds)if(id!=wer){var o=DorfOrt(id);if(o.HasValue)Pruefe(o.Value);}KetteLeute(wer,Pruefe);
  // Niemand im Weg und trotzdem kein Fortschritt: ein einzelner Punkt langer Wege ist zu Fuß nicht genau erreichbar, der nächste zählt.
  if(!sperre.HasValue){if(weg.Count-index>4&&(weg[index+1]-ort).sqrMagnitude<20)index++;else if(!BotDirekt(ort,weg[index]))dorfVerirrt=wer;return false;}KetteLehrlingWeicht(sperre.Value,wer);
  var ende=weg[weg.Count-1];if((ende-sperre.Value).sqrMagnitude<.7f&&(ende-ort).sqrMagnitude<2.6f)return true;
  var v=(sperre.Value-ort).normalized;var quer=new Vector2(-v.y,v.x);
  for(int i=0;i<6;i++){float s=(i%2==0?1:-1)*(1.15f+.35f*(i/2));var neben=sperre.Value+quer*s;var hinter=neben+v*.9f;if(!BotPunkt(neben)||!BotDirekt(ort,neben)||DorfBesetzt(neben,.7f,wer))continue;
   weg.RemoveRange(0,index);index=0;weg.Insert(0,neben);if(BotPunkt(hinter)&&BotDirekt(neben,hinter)){weg.Insert(1,hinter);if(weg.Count>3&&(weg[2]-sperre.Value).sqrMagnitude<.8f)weg.RemoveAt(2);}return false;}
  if(DorfRueckeAuf(wer,ort,weg[index],sperre.Value))return false;
  if(!BotDirekt(ort,weg[index]))dorfVerirrt=wer; // auch wenn jemand nah steht, etwa hinter der Wand
  return false;
 }
 bool DorfLaufen(DorfPerson a,Vector2 ort,Vector2 ende,float dt){if(DorfEngpass(a,ort,dt))return false;DorfUmgehe(a,ort,ende);
  // Wer sich niederlässt und 14 cm vor dem Platz schon im Durchgang stünde, geht bis ganz hin.
  while(a.index<a.weg.Count&&(ort-a.weg[a.index]).sqrMagnitude<(a.index<a.weg.Count-1?.06f:a.stufe!=1||DorfRuhtFrei(a,ort)?.02f:.0004f))a.index++;if(a.index>=a.weg.Count)return true;dorfVerirrt=null;if(DorfFest(a.id,a.weg,ref a.index,ort,dt)&&a.stufe==1&&a.zweck!=Dorfzweck.Abwehr&&DorfRuhtFrei(a,ort))return true;
  if(dorfVerirrt==a.id)dorfNeuerWeg.Add(a.id);dorfVerirrt=null;
  if(dorfNeuerWeg.Contains(a.id)){var um=new List<Vector2>();bool da=DorfPfad(ort,ende,um);if(dorfRechnet)return false;dorfNeuerWeg.Remove(a.id);if(da){a.weg=um;a.index=0;a.stillstand=0;}else a.versuche++;}
  bool eilig=Dorfzweck.Dringend(a.zweck)&&a.stufe==1||a.zweck==Dorfzweck.Loeschen||a.zweck==Dorfzweck.Schutz&&a.stufe==1;var neu=DorfSchritt(a.id,ort,a.weg[a.index]-ort,(eilig?DorfLauf:DorfTempo)*dt);
  if((neu-ort).sqrMagnitude<.0000005f){a.stillstand+=dt;if(a.stillstand>=2){var weg=new List<Vector2>();bool da=DorfPfad(ort,ende,weg);if(!dorfRechnet){a.stillstand=0;a.versuche++;if(da){a.weg=weg;a.index=0;}}}}else{a.stillstand=0;DorfSetze(a.id,neu);}
  return false;
 }
 void DorfHeim(DorfPerson a,Vector2 ort,string grund=null){a.stufe=3;a.versuche=0;a.stillstand=0;a.index=0;if(grund!=null)a.grund=grund;var weg=new List<Vector2>();if(GeleitRueckweg(ort,a.Heim,weg)||DorfPfad(ort,a.Heim,weg)||dorfRechnet)a.weg=weg;else a.weg=new List<Vector2>{ort+(a.Heim-ort).normalized*.01f};a.blickX=a.heimX;a.blickZ=a.heimZ;geaendert=true;}
 void DorfFertig(DorfPerson a){a.stufe=0;a.zweck=0;a.partner="";a.weg.Clear();a.index=0;a.versuche=0;a.stillstand=0;a.warte=1.5f;if(a.id==SchmiedPerson.Id&&Schmied!=null)Schmied.arbeitszeit=0;geaendert=true;}

 // ------------------------------------------------ Der laufende Gang
 void DorfFuehre(DorfPerson a,Vector2 ort,float dt,Vector4 w){
  bool ruhig=!Dorfzweck.Dringend(a.zweck);
  // Auch unterwegs und auf dem Rückweg wird eine neue Gefahr bemerkt.
  if((ruhig&&!GeleitPflicht(a)||a.stufe==3)&&DorfTaktFrei(a.id+".wache",.5f)){var m=DorfFeind(ort,8.5f);if(m!=null&&DorfGefahr(a,ort,m))return;if(dorfRechnet)return;}
  if(a.stufe==3&&SchneiderBleibtDaheim(a.id))ruhig=false; // legt sich nicht unterwegs am Feuer schlafen
  // Ein Schauer beendet Pause oder Nachtruhe im Freien; ohne Dach bleibt der Plan bestehen.
  if(a.stufe<3&&w.x>.4f&&(a.zweck==Dorfzweck.Pause||a.zweck==Dorfzweck.Nachtruhe||a.zweck==Dorfzweck.Waerme&&a.kaelte<40)&&dorfHimmel.TryGetValue(a.id,out var frei)&&frei>.6f&&DorfTaktFrei(a.id+".schutz",10)&&DorfDach(a.id,ort,out var dach)&&DorfGehe(a,ort,dach,Dorfzweck.Schutz,"","Vom Regen überrascht"))return;if(dorfRechnet)return;
  if(a.stufe==1){
   if(a.zweck==Dorfzweck.Abwehr){var m=DorfGegner(a);if(m==null){DorfHeim(a,ort,"Gegner ist fort");return;}if((m.ort-ort).sqrMagnitude<=(m.r+1.25f)*(m.r+1.25f)){a.stufe=2;a.bis=k.zeit+.7f;return;}if((m.ort-a.Ziel).sqrMagnitude>2.2f&&DorfTaktFrei(a.id+".folgen",.8f)){if((m.ort-a.Heim).sqrMagnitude>400){DorfHeim(a,ort,"Gegner vertrieben");return;}var weg=new List<Vector2>();var ziel=m.ort+(ort-m.ort).normalized*(m.r+1);if(DorfPfad(ort,ziel,weg,2.5f)){a.weg=weg;a.index=0;a.zielX=ziel.x;a.zielZ=ziel.y;}}a.blickX=m.ort.x;a.blickZ=m.ort.y;}
   if(a.zweck==Dorfzweck.Richten&&!StoerungOffen(a.partner)){DorfHeim(a,ort,"Schon erledigt");return;}
   if(StoerungNahGenug(a,ort)||DorfLaufen(a,ort,a.Ziel,dt)){a.stufe=2;a.bis=0;DorfAngekommen(a,ort);geaendert=true;return;}
   if(a.versuche>=4)DorfHeim(a,ort,"Weg versperrt");return;
  }
  if(a.stufe==3){
   if((ort-a.Heim).sqrMagnitude<.04f){DorfFertig(a);return;}
   // Haben Schlafende den Heimweg zugestellt, bleibt man nach einer Weile selbst am Feuer, sofern der Platz allein niemanden aussperrt.
   bool kreist=DorfKreist(a.id,ort)>14;
   // Wer kein eigenes Bett hat und nachts schon am Feuer steht, bleibt dort. Der Weg zum Arbeitsplatz und zurück wäre sinnlos und oft von Schlafenden versperrt.
   if(DorfNacht&&ruhig&&a.muede>15&&w.x<.18f&&DorfHaus(a.id)==null&&g.Feuerstellen!=null&&Array.Exists(g.Feuerstellen,feuer=>(feuer-ort).sqrMagnitude<10)&&DorfTaktFrei(a.id+".ruht",.5f)&&(kreist?!DorfVersperrt(ort,DorfVorbei):!DorfVersperrtMitRuhenden(a.id,ort))){a.zweck=Dorfzweck.Nachtruhe;a.partner="";a.stufe=2;a.weg.Clear();a.index=0;a.grund="Kein eigenes Bett, ruht am Feuer";geaendert=true;return;}
   if(DorfLaufen(a,ort,a.Heim,dt)&&(ort-a.Heim).sqrMagnitude>=.04f){a.index=0;var weg=new List<Vector2>();if(DorfTaktFrei(a.id+".heim",2)&&(DorfPfad(ort,a.Heim,weg)||dorfRechnet))a.weg=weg;else a.weg=new List<Vector2>{ort+(a.Heim-ort).normalized*.01f};}
   return;
  }
  if(a.bis-k.zeit>300)a.bis=k.zeit;
  switch(a.zweck){
   case Dorfzweck.Schutz:if(w.x<.18f){DorfHeim(a,ort,"Der Regen lässt nach");return;}
    if(dorfHimmel.TryGetValue(a.id,out var nass)&&nass>.5f&&DorfTaktFrei(a.id+".nass",4)&&DorfDach(a.id,ort,out var besser))DorfGehe(a,ort,besser,Dorfzweck.Schutz,"","Hier tropft es noch");break;
   case Dorfzweck.Waerme:if(a.kaelte<8||k.zeit>=a.bis){DorfHeim(a,ort,"Aufgewärmt");return;}break;
   case Dorfzweck.Nachtruhe:if(!DorfNacht){DorfHeim(a,ort,"Der Tag beginnt");return;}break;
   case Dorfzweck.Flucht:case Dorfzweck.Hilfe:{var m=DorfFeind(ort,8);if(m!=null){if(a.zweck==Dorfzweck.Flucht)DorfFliehe(a,ort,m.ort,"Flieht weiter vor "+m.name);else{a.zweck=Dorfzweck.Flucht;}return;}if(k.zeit>=a.bis){if(DorfFeind(a.Heim,10)!=null||DorfHitze!=null&&DorfHitze(a.Heim)>.3f){a.bis=k.zeit+2;a.grund="Wartet, bis der Platz sicher ist";return;}DorfHeim(a,ort,"Die Gefahr ist vorbei");return;}break;}
   case Dorfzweck.Abwehr:{var m=DorfGegner(a);if(m==null){DorfHeim(a,ort,"Gegner besiegt");return;}a.blickX=m.ort.x;a.blickZ=m.ort.y;if((m.ort-ort).sqrMagnitude>(m.r+1.6f)*(m.r+1.6f)){a.stufe=1;return;}if(k.zeit>=a.bis){a.bis=k.zeit+1.5f;DorfSchlag(a,m);}break;}
   case Dorfzweck.Richten:if(!StoerungRichten(a,dt)){DorfHeim(a,ort,StoerungVon(a.partner)?.stand>1?"Schaden behoben":"Arbeit unterbrochen");return;}break;
   default:if(k.zeit>=a.bis){DorfAbschliessen(a,ort);return;}break;
  }
  DorfPlaudern(a,ort);
 }
 Wache DorfGegner(DorfPerson a){if(a.partner==null||!a.partner.StartsWith("gegner.",StringComparison.Ordinal)||!int.TryParse(a.partner.Substring(7),out int id))return null;var m=k.Wacht(id);return m!=null&&m.hp>0?m:null;}
 // Der Bewohner verteidigt sich, ohne der Spielfigur Beute oder Erfahrung zu buchen.
 void DorfSchlag(DorfPerson a,Wache m){
  float kraft=Mathf.Max(6,m.max*.12f);m.hp=Mathf.Max(0,m.hp-kraft);m.alarm=Mathf.Max(m.alarm,1);Anstoss("zahl",m.ort,0xE4D6B4,text:"−"+Mathf.RoundToInt(kraft),hoehe:m.hoch);geaendert=true;
  if(m.hp>0)return;k.zeichen.RemoveAll(z=>z.wer==m.id);Anstoss("kill",m.ort,m.farbe,m.id,r:m.r,hoehe:m.hoch*.611f);DorfRufen(a.id,"sieg");DorfSage(a.id,"Der tut niemandem mehr etwas.");
  foreach(var id in dorfIds){var o=DorfOrt(id);if(id!=a.id&&o.HasValue&&(o.Value-m.ort).sqrMagnitude<400)DorfErinnere(id,a.id,"hat "+m.name+" vertrieben",10,"abwehr."+m.id+"."+Mathf.FloorToInt(k.zeit));}
 }
 void DorfAngekommen(DorfPerson a,Vector2 ort){
  switch(a.zweck){
   case Dorfzweck.Essen:DorfMahl(a);a.bis=k.zeit+6;break;
   case Dorfzweck.Trinken:a.bis=k.zeit+5;break;
   case Dorfzweck.Pause:a.bis=k.zeit+14;break;
   case Dorfzweck.Waerme:a.bis=k.zeit+40;break;
   case Dorfzweck.Flucht:a.bis=k.zeit+4;break;
   case Dorfzweck.Hilfe:a.bis=k.zeit+4;DorfSpaeter(()=>{var b=DorfPersonVon(a.partner);var o=DorfOrt(a.partner);var m=DorfFeind(a.Heim,20);
     if(b!=null&&o.HasValue&&m!=null&&DorfRufbar(b.id)&&(o.Value-ort).sqrMagnitude<9&&DorfUebernehmbar(b.id,true)){if(DorfZiel(b,o.Value,m.ort,m.r+1,Dorfzweck.Abwehr,"gegner."+m.id,DorfName(a.id)+" hat Hilfe geholt")){DorfRufen(b.id,"mut");DorfSage(b.id,"Ich komme. Bleib hinter mir.");}if(!dorfRechnet)DorfBinden(a.id,b.id,3);}});break;
   case Dorfzweck.Loeschen:a.bis=k.zeit+(a.partner=="wasser"?3:1.5f);break;
   case Dorfzweck.Beistand:a.bis=k.zeit+3.5f;DorfRufen(a.id,"beistand");DorfSage(a.id,"Halt still, ich verbinde das.");break;
   case Dorfzweck.Suche:case Dorfzweck.Nachsehen:a.bis=k.zeit+5;break;
   case Dorfzweck.Nachfragen:a.bis=k.zeit+4;StoerungNachgefragt(a,ort);break;
   default:a.bis=k.zeit+3;break;
  }
 }
 void DorfAbschliessen(DorfPerson a,Vector2 ort){
  switch(a.zweck){
   case Dorfzweck.Trinken:a.durst=0;break;
   case Dorfzweck.Loeschen:
    if(a.partner=="wasser"){var brand=DorfBrandNahe?.Invoke(ort,45);if(brand.HasValue&&DorfZiel(a,ort,brand.Value,2.4f,Dorfzweck.Loeschen,"guss","Trägt Wasser zum Brand"))return;if(dorfRechnet)return;}
    else if(DorfBrandNahe?.Invoke(ort,4.5f) is Vector2 q){DorfLoeschen?.Invoke(q,1.6f);foreach(var id in dorfIds){var o=DorfOrt(id);if(id!=a.id&&o.HasValue&&(o.Value-ort).sqrMagnitude<225)DorfErinnere(id,a.id,"hat beim Löschen geholfen",5,"loeschen."+a.id+"."+Mathf.FloorToInt(k.zeit/TalfaunaTal.TagLaenge));}}break;
   case Dorfzweck.Beistand:if(p.hp>0&&(p.ort-ort).sqrMagnitude<9){Heile(fx.hp*.2f);dorfBeistandAb=k.zeit+150;DorfBinden(a.id,"spieler",2);DorfSage(a.id,"Besser. Schone dich ein wenig.");}break;
   case Dorfzweck.Suche:DorfSuchergebnis(a,ort);break;
   case Dorfzweck.Nachsehen:DorfRufen(a.id,"schaden");DorfSage(a.id,a.partner=="weg"?WegleuteBefund(a.id):a.partner=="spieler"?"Das warst du. Wer zahlt mir das?":"Das muss jemand richten, bevor es einstürzt.");break;
  }
  DorfHeim(a,ort);
 }
 void DorfSuchergebnis(DorfPerson a,Vector2 ort){
  var bot=Bote;if(bot==null||bot.phase!=2||BoteAkteur(bot)!=a.partner){DorfSage(a.id,"Keine Spur. Vielleicht ist alles gut gegangen.");return;}
  if(!BedarfKontakt(ort,bot.ort,14)){DorfSage(a.id,"Keine Spur von "+DorfName(a.partner)+".");DorfErinnere(a.id,a.partner,"bleibt verschwunden",0,"spur."+bot.id);return;}
  string wo="liegt verletzt am Weg";DorfErinnere(a.id,a.partner,wo,0,"fund."+bot.id);DorfSage(a.id,DorfName(a.partner)+" ist verletzt! Wir brauchen Hilfe.");
  if((p.ort-ort).sqrMagnitude<196){bot.spielerSichtung=bot.ort;bot.spielerZeit=k.zeit;bot.spielerHatSichtung=true;}geaendert=true;
 }
 // Unterbrochene eigene Arbeit geht nach Rückkehr weiter, auch nach dem Laden. Ein Abbruch durch den Spieler bleibt bestehen.
 void DorfArbeitAufnehmen(DorfPerson a){
  var v=AktuelleBerufsaktion;if(v==null||v.akteur!=a.id||v.phase!=2||v.gebucht){a.arbeitOffen=false;return;}
  bool eigen=v.grund!=null&&(v.grund.StartsWith(DorfUnterbrechung,StringComparison.Ordinal)||v.grund=="Arbeitsplatz, Werkzeug oder Sicherheit nicht mehr gegeben"||v.grund=="handlungsunfähig");
  if(!eigen||p.hp<=0||!DorfTaktFrei(a.id+".weiter",2))return;var o=DorfOrt(a.id);if(!o.HasValue||SiedlungsBauGefahr(o.Value))return;if(BerufsaktionFortsetzen()){a.arbeitOffen=false;a.grund="Arbeit wieder aufgenommen";}
 }

 // Haltung für die Darstellung; nur vorhandene Bewegungen.
 public string DorfPose(string id){
  if(DorfGeht(id,out _))return "move";var a=DorfPersonVon(id);if(a==null||a.stufe!=2)return "idle";
  if(a.zweck==Dorfzweck.Abwehr||a.zweck==Dorfzweck.Richten||a.zweck==Dorfzweck.Loeschen&&a.partner=="guss")return "action";
  return a.zweck==Dorfzweck.Trinken||a.zweck==Dorfzweck.Beistand||a.zweck==Dorfzweck.Loeschen?"react":"idle";
 }

 // ------------------------------------------------ Miteinander sprechen
 static bool DorfGesellig(DorfPerson a)=>a.stufe==2&&(a.zweck==Dorfzweck.Pause||a.zweck==Dorfzweck.Waerme||a.zweck==Dorfzweck.Schutz||a.zweck==Dorfzweck.Nachtruhe);
 // O189: Über das Feuer hinweg sieht und hört man sich. Der Steinkranz und die Bänke ringsum sind niedrig, sperren aber die Sichtprüfung,
 // die nur Hindernisse am Boden kennt. Wer am selben Feuer ruht, kann deshalb immer miteinander reden.
 bool DorfHoert(Vector2 a,Vector2 b){
  if(BedarfKontakt(a,b,5))return true;var feuer=g.Feuerstellen;if(feuer==null)return false;
  foreach(var q in feuer)if((q-a).sqrMagnitude<6.8f&&(q-b).sqrMagnitude<6.8f)return true;return false;
 }
 void DorfPlaudern(DorfPerson a,Vector2 ort){
  if(!DorfGesellig(a)||k.zeit<a.rede&&a.rede-k.zeit<60)return;
  foreach(var b in Dorf.leute){
   if(b==a||!DorfGesellig(b)&&b.id!=VesperPerson||b.id!=VesperPerson&&k.zeit<b.rede&&b.rede-k.zeit<60)continue;var o=DorfOrt(b.id);if(!o.HasValue||(o.Value-ort).sqrMagnitude>16||!DorfHoert(ort,o.Value))continue;
   var x=DorfBindungVon(a.id,b.id,true);if(x.gespraeche>0&&k.zeit-x.zuletzt<20&&k.zeit>=x.zuletzt)continue;
   x.gespraeche++;x.zuletzt=k.zeit;DorfBinden(a.id,b.id,x.wert<60?2:0);a.rede=k.zeit+7;b.rede=k.zeit+7;a.blickX=o.Value.x;a.blickZ=o.Value.y;b.blickX=ort.x;b.blickZ=ort.y;
   Folgen?.Begegnung(a.id,b.id,FolgenZeit);var neu=DorfErzaehle(a.id,b.id)??DorfErzaehle(b.id,a.id);
   if(neu!=null)DorfSage(neu.quelle==a.id?a.id:b.id,neu.ueber=="spieler"?"Hast du gehört? Unser Gast "+DorfDritte(neu.was)+".":DorfName(neu.ueber)+" "+neu.was+", sagt man.");
   else DorfSage(a.id,DorfThema(a,b));DorfRufen(neu==null||neu.quelle==a.id?a.id:b.id,"reden");geaendert=true;return;
  }
 }
 // Weitergegeben wird die stärkste Erinnerung, die das Gegenüber noch nicht kennt.
 DorfErinnerung DorfErzaehle(string von,string an){
  DorfErinnerung best=null;foreach(var e in Dorf.erinnerungen)if(e.wer==von&&e.wert!=0&&e.ueber!=an&&!DorfWeiss(an,e.schluessel)&&(best==null||Mathf.Abs(e.wert)>Mathf.Abs(best.wert)))best=e;
  if(best==null||!DorfErinnere(an,best.ueber,best.was,best.wert/2,best.schluessel,von))return null;foreach(var e in Dorf.erinnerungen)if(e.wer==an&&e.schluessel==best.schluessel)return e;return null;
 }
 // "hast ..." im Gespräch mit der Spielfigur, "hat ..." wenn über sie gesprochen wird.
 static string DorfDritte(string was)=>was!=null&&was.StartsWith("hast ",StringComparison.Ordinal)?"hat "+was.Substring(5):was;
 string DorfThema(DorfPerson a,DorfPerson b){
  if(a.zweck==Dorfzweck.Schutz)return "Hier bleiben wir trocken.";if(a.zweck==Dorfzweck.Waerme)return "Rück näher ans Feuer, "+DorfName(b.id)+".";if(a.hunger>55)return "Ich könnte ein ganzes Brot essen.";
  if(a.muede>65)return "Meine Arme sind schwer wie Blei.";int w=DorfVerhaeltnis(a.id,b.id);return w>=30?"Schön, dass du da bist.":w>=12?"Wie läuft die Arbeit bei dir?":"Lange nicht gesprochen.";
 }

 // ------------------------------------------------ Beobachten: Schäden, Siege, Rückkehr
 void DorfBeobachten(){
  if(Dorf.hausLast==null||Dorf.hausLast.Length!=HausAnzahl){var n=new float[HausAnzahl];for(int i=0;i<n.Length;i++)n[i]=Hauslast(i);Dorf.hausLast=n;}
  for(int i=0;i<HausAnzahl;i++){float last=Hauslast(i),alt=Dorf.hausLast[i];if(last<alt){Dorf.hausLast[i]=last;continue;}if(last-alt<.04f)continue;Dorf.hausLast[i]=last;DorfHausschaden(i,alt,last);}
  if(dorfSiege>=0&&s.siege>dorfSiege){Wache tot=null;float d=400;foreach(var m in k.gegner)if(m!=null&&m.hp<=0&&(m.ort-p.ort).sqrMagnitude<d){d=(m.ort-p.ort).sqrMagnitude;tot=m;}var sahen=new List<string>();
   foreach(var id in dorfIds){var o=DorfOrt(id);if(o.HasValue&&!DorfSchlaeft(id)&&(o.Value-p.ort).sqrMagnitude<196&&BedarfKontakt(o.Value,p.ort,14)){DorfErinnere(id,"spieler","hast "+(tot?.name??"einen Gegner")+" besiegt",tot!=null&&tot.Boss>=0?15:5,"sieg."+s.siege);sahen.Add(id);}}
   AuftragSieg(s.siege-dorfSiege,sahen);if(sahen.Count>0)TatMelden("abwehr."+Mathf.FloorToInt(k.zeit/TalfaunaTal.TagLaenge)+"."+k.flut,Tatart.Verteidigung,Tatabsicht.Absicht,TatOrt(p.ort),tot!=null&&tot.Boss>=0?3:1,"",(tot?.name??"Ein Gegner")+" vertrieben",sahen);}
  dorfSiege=s.siege;
  var bot=Bote;if(bot!=null&&bot.gefunden&&DorfBekannt(BoteAkteur(bot))){string wer=BoteAkteur(bot);DorfErinnere(wer,"spieler","hast mich verletzt gefunden und versorgt",20,"bote."+bot.id);TatMelden("bote."+bot.id,Tatart.Hilfe,Tatabsicht.Absicht,TatOrt(bot.start),2,wer,DorfName(wer)+" gefunden und versorgt",new List<string>{wer});
   if(bot.phase==3)foreach(var id in dorfIds){var o=DorfOrt(id);var q=DorfOrt(wer);if(id!=wer&&o.HasValue&&q.HasValue&&(o.Value-q.Value).sqrMagnitude<225)DorfErinnere(id,"spieler","hast "+DorfName(wer)+" nach Hause gebracht",8,"bote."+bot.id);}}
 }
 void DorfHausschaden(int haus,float vorher,float jetzt){
  var ort=HausOrt[haus];bool spieler=DorfStossquelle=="spieler"&&(p.ort-ort).sqrMagnitude<400;var gehen=new List<(float weit,DorfPerson a)>();var zeugen=new List<string>();
  foreach(var a in Dorf.leute){var o=DorfOrt(a.id);if(!o.HasValue||DorfSchlaeft(a.id)||(o.Value-ort).sqrMagnitude>900)continue;
   // Schuld wird nur dem zugeschrieben, den man selbst gesehen hat.
   bool gesehen=spieler&&(o.Value-p.ort).sqrMagnitude<256&&BedarfKontakt(o.Value,p.ort,16);
   if(gesehen)zeugen.Add(a.id);DorfErinnere(a.id,gesehen?"spieler":"",gesehen?"hast ein Haus beschädigt":jetzt>=1?"ein Haus ist eingestürzt":"ein Haus wurde beschädigt",gesehen?-12:0,"haus."+haus+"."+Mathf.FloorToInt(k.zeit/TalfaunaTal.TagLaenge)+(jetzt>=1?".sturz":""));
   if(a.id!=VesperPerson&&a.stufe==0&&DorfUebernehmbar(a.id,false))gehen.Add(((o.Value-ort).sqrMagnitude,a));}
  // Im laufenden Kampf gilt ein Treffer am Haus als Unfall; sonst als Absicht, gegen die Einspruch möglich ist.
  if(spieler)TatMelden("haus."+haus+"."+Mathf.FloorToInt(k.zeit),Tatart.Schaden,k.gefahr>0?Tatabsicht.Unfall:Tatabsicht.Absicht,TatOrt(ort),jetzt>=1?3:jetzt-vorher>.3f?2:1,"dorf.haushalt",jetzt>=1?"Ein Haus zum Einsturz gebracht":"Ein Haus beschädigt",zeugen,Mathf.CeilToInt((jetzt-vorher)*40));
  // Findet der Nächste dort keinen Stand oder Weg, geht der Nächstnähere.
  if(gehen.Count>0&&DorfTaktFrei("haus."+haus,40)){gehen.Sort((x,y)=>x.weit.CompareTo(y.weit));var d=HausHalbe.magnitude+1;DorfSpaeter(()=>{while(gehen.Count>0){var a=gehen[0].a;var o=DorfOrt(a.id);if(a.stufe!=0||!o.HasValue){gehen.RemoveAt(0);continue;}
   if(DorfZiel(a,o.Value,ort,d,Dorfzweck.Nachsehen,zeugen.Contains(a.id)?"spieler":"","Sieht nach dem beschädigten Haus"))return;if(dorfRechnet)return;gehen.RemoveAt(0);if(dorfSuchen>2&&gehen.Count>0){dorfRechnet=true;return;}}});}
  DorfStossquelle="spieler";
 }

 // ------------------------------------------------ Ansprechen
 public string DorfNahe(float weite=2.6f){string best=null;float d=weite*weite;foreach(var id in dorfIds){if(id==VesperPerson)continue;var o=DorfOrt(id);if(o.HasValue&&(o.Value-p.ort).sqrMagnitude<d&&!DorfSchlaeft(id)){d=(o.Value-p.ort).sqrMagnitude;best=id;}}return best;}
 public bool DorfAnsprechen(){
  if(!g.Bruch||probe||Dorf==null||p.hp<=0||k.gefahr>0)return false;string id=DorfNahe();var a=id==null?null:DorfPersonVon(id);if(a==null)return false;
  var x=DorfBindungVon(id,"spieler",true);bool neu=x.gespraeche==0;if(k.zeit-x.zuletzt>60||k.zeit<x.zuletzt||neu){x.gespraeche++;if(x.wert>-15&&x.wert<20)DorfBinden(id,"spieler",1);}x.zuletzt=k.zeit;
  if(a.stufe==0||a.stufe==2){a.blickX=p.ort.x;a.blickZ=p.ort.y;}DorfSage(id,!neu&&!Dorfzweck.Dringend(a.zweck)&&AuftragsGespraech(id,out var rede)?rede:DorfAntwort(a,x,neu),8);DorfAnrufen(id,Dorfzweck.Dringend(a.zweck));geaendert=true;return true;
 }
 string DorfAntwort(DorfPerson a,DorfBindung x,bool neu){
  if(Dorfzweck.Dringend(a.zweck))return a.zweck==Dorfzweck.Abwehr?"Nicht jetzt!":"Lauf, hier ist es nicht sicher!";
  DorfErinnerung e=null;foreach(var q in Dorf.erinnerungen)if(q.wer==a.id&&q.ueber=="spieler"&&(e==null||Mathf.Abs(q.wert)>=Mathf.Abs(e.wert)))e=q;
  // Beim ersten Gespräch und danach im Wechsel kommt die stärkste Erinnerung zur Sprache.
  if(e!=null&&x.gespraeche%2==1){string wer=string.IsNullOrEmpty(e.quelle)?"":DorfName(e.quelle)+" erzählt, ";string satz=wer.Length>0?wer+"du "+DorfVerbEnde(e.was)+".":"Du "+e.was+".";return satz+(e.wert<0?" Das habe ich nicht vergessen.":" Das vergesse ich dir nicht.");}
  var bot=Bote;if(bot!=null&&bot.phase==2&&DorfWeiss(a.id,"fund."+bot.id))return DorfName(BoteAkteur(bot))+" liegt verletzt am Weg. Bitte hilf!";
  if(bot!=null&&bot.phase==2&&DorfWeiss(a.id,"suche."+bot.id))return DorfName(BoteAkteur(bot))+" ist nicht zurückgekehrt. Hast du etwas gesehen?";
  if(x.wert<=-15)return "Mit dir rede ich nur, wenn es sein muss.";if(neu)return "Ich bin hier "+DorfName(a.id)+". Dich habe ich noch nicht gesehen.";
  if(DorfHunger(a.id)>=60)return "Mir knurrt der Magen. Brot ist gerade knapp.";if(a.stufe>0&&a.zweck!=0)return a.zweck==Dorfzweck.Schutz?"Bei dem Wetter bleibt man unter dem Dach.":a.zweck==Dorfzweck.Waerme?"Ich wärme mich nur kurz auf.":a.zweck==Dorfzweck.Pause?(DorfFeierabend?"Feierabend. Setz dich dazu.":"Ich mache gerade Pause."):a.zweck==Dorfzweck.Trinken?"Das Wasser hier ist gut und kalt.":"Ich bin gleich wieder an der Arbeit.";
  if(DorfNacht)return "Es ist spät. Morgen wird wieder gearbeitet.";return x.wert>=25?"Schön, dich zu sehen. Hier hast du Freunde.":"Die Arbeit macht sich nicht von allein.";
 }
 // Nebensatz: aus "hast X besiegt" wird "X besiegt hast".
 static string DorfVerbEnde(string was)=>was!=null&&was.StartsWith("hast ",StringComparison.Ordinal)?was.Substring(5)+" hast":was;
}
}
