using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// C40: numerische Pruefung der Bergmann-Erfahrung im bestehenden Berufsbuch. Spieler (held) und Hauer arbeiten
// ueber Bergdienst mit echtem Arbeitsvorgang; gebucht wird ueber BerufVorgangReservieren/BerufLernenEinmal.
// Aufruf: yield return BergschichtProbe(); aus einer Ablauf-Coroutine (kein Dispatch, kein Boot).
public partial class Fahrt {
 public string BergschichtSelbstpruefung(){
  void Muss(bool ok,string was){if(!ok)throw new InvalidOperationException("Bergschicht: "+was);}
  var mu=new Vector2(100f,50f);var ow=Bergdienst.TestBuch(12,2);var gb=Bergdienst.TestGrube(mu);
  var st=new BergStand{version=Bergdienst.Version,saat=7,leih=Bergdienst.LeihStart,gidFolge=100,ex=mu.x,ez=mu.y,hoehe=12f,rx=1f,rz=0f,npcBereit=true,grube=JsonUtility.ToJson(gb.Speichern())};
  var d=new Bergdienst(st,gb,ow);
  var pos=new System.Collections.Generic.Dictionary<string,Vector2>();pos["spieler"]=d.Stand;pos[Bergdienst.Hauer]=d.Stand;
  d.Ort=a=>pos.ContainsKey(a)?(Vector2?)pos[a]:null;d.Gefahr=q=>false;
  d.Kann=(a,b,sf)=>BerufKann(a,b,sf,out _);d.Vorgang=()=>BerufVorgangReservieren();d.Xp=(a,b,x,v)=>BerufLernenEinmal(a,b,x,v);
  Func<string,int> xp=a=>{var e=BerufEintrag(a,Bergdienst.Beruf);return e==null?0:e.xp;};
  Muss(xp("held")==0&&xp(Bergdienst.Hauer)==0,"Start ohne Erfahrung");
  // Stufe 1 genuegt fuer das erste Werkzeug: Vortrieb 2 m mit einer Leihhacke
  Muss(d.Beauftragen("spieler",1,2,0,0,2,0,1)=="","Spieler Vortrieb 2 m auf Stufe 1");
  // Abbruch nach angefangener, aber ungestuetzter Arbeit: nur belegte Einheiten zaehlen, hier keine
  var a0=d.Aktiv("spieler");d.Tick(1f);Muss(xp("held")==0,"nichts gebucht, solange Arbeit laeuft");
  Bergdienst.Lauf(d,"spieler",900);Muss(a0.phase==3&&a0.abgerechnet&&a0.xp,"Spieler-Auftrag fertig "+a0.halt);
  Muss(xp("held")==10,"2 m gestuetzt = 10 XP, war "+xp("held"));
  Muss(d.Abholen()==""&&d.Abholen()!="","Abholen genau einmal");
  d.Tick(60f);Muss(xp("held")==10,"Weitertakten bucht nicht doppelt");
  // Hauer: 1 m ergibt weniger als 2 m, eigenes Konto
  Muss(d.Beauftragen(Bergdienst.Hauer,1,1,0,0,1,0,1)=="","Hauer Vortrieb 1 m");
  var ah=d.Aktiv(Bergdienst.Hauer);Bergdienst.Lauf(d,Bergdienst.Hauer,900);
  Muss(ah.phase==3&&ah.xp&&xp(Bergdienst.Hauer)==7&&xp("held")==10,"Hauer 1 m = 7 XP, eigenes Konto, war "+xp(Bergdienst.Hauer));
  Muss(d.Abholen()=="","Hauer abholen");
  // Abbruch ohne Arbeit: keine XP, Holz und Leihhacke kommen zurueck
  Muss(d.Beauftragen("spieler",1,3,0,0,3,0,1)=="","Spieler Vortrieb 3 m");
  var ab=d.Aktiv("spieler");Muss(d.Abbrechen("spieler")=="","Abbrechen");
  Muss(ab.phase==3&&!ab.xp&&xp("held")==10&&st.leihDraussen==0,"Abbruch ohne Arbeit bucht nichts");
  Muss(d.Abholen()=="","Abbruch abholen");
  // Unterbrechung: mitten im 3-m-Auftrag speichern und laden
  Muss(d.Beauftragen("spieler",1,3,0,0,3,0,1)=="","Spieler Vortrieb 3 m (zweiter)");
  var job=d.Aktiv("spieler");d.Tick(20f);Muss(job.phase==1&&!job.xp,"laeuft ohne Buchung");
  st.grube=JsonUtility.ToJson(gb.Speichern());string stJson=JsonUtility.ToJson(st),owJson=ow.Speichern();
  var st2=JsonUtility.FromJson<BergStand>(stJson);var ow2=Ortswirtschaft.Laden(owJson);var gb2=new Grubenbau();
  Muss(gb2.Laden(JsonUtility.FromJson<GrubenSave>(st2.grube))&&ow2.Bilanz()==null&&Bergdienst.Fehler(st2,s.berufsfolge)==null,"Laden mitten im Auftrag");
  gb2.Gelaende=gb.Gelaende;
  var d2=new Bergdienst(st2,gb2,ow2);d2.Ort=d.Ort;d2.Gefahr=d.Gefahr;d2.Kann=d.Kann;d2.Vorgang=d.Vorgang;d2.Xp=d.Xp;
  var job2=d2.Aktiv("spieler");Muss(job2!=null&&job2.vorgang==job.vorgang&&job2.gid==job.gid,"gleiche Identitaet nach Laden");
  Bergdienst.Lauf(d,"spieler",900);Muss(job.phase==3&&job.xp&&xp("held")==23,"3 m = 13 XP, zusammen 23, war "+xp("held"));
  Bergdienst.Lauf(d2,"spieler",900);Muss(job2.phase==3&&!job2.xp&&xp("held")==23,"geladene Kopie bucht denselben Vorgang nicht erneut");
  Muss(Berufsstufe("held",Bergdienst.Beruf)==2,"Stufe 2 nach 23 XP");
  // Speicherstand mit Berufsbuch und Bergdienst: Laden erhaelt Erfahrung und Buchungsnummern
  st.grube=JsonUtility.ToJson(gb.Speichern());s.berg=st;
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));Spielstand.Teste(kopie,0);
  Func<string,Berufseintrag> ke=a=>{foreach(var e in kopie.berufskenntnisse)if(e.akteur==a&&e.berufId==Bergdienst.Beruf)return e;return null;};
  Muss(ke("held")!=null&&ke("held").xp==23&&ke("held").buchungen.Contains(job.vorgang)&&ke(Bergdienst.Hauer).xp==7,"Laden erhaelt Bergmann-Erfahrung");
  Muss(!BerufLernenEinmal("held",Bergdienst.Beruf,13,job.vorgang)&&xp("held")==23,"Wiederholte Buchung gleicher Vorgang");
  Muss(d.Abholen()==""&&d.Abholen()!=""&&ow.Bilanz()==null&&gb.BilanzFehler()=="","Bilanz und Abholen");
  // Zwei Akteure an derselben Front: ein fremd aufgefahrener Meter bringt dem abgebrochenen Auftrag keine XP
  Muss(d.Beauftragen("spieler",1,3,0,0,3,0,1)=="","Spieler Vortrieb 3 m (dritter)");
  var ja=d.Aktiv("spieler");d.Tick(15f);d.Pausiere("spieler","Pause");
  int xpH=xp(Bergdienst.Hauer),xpS=xp("held");
  Muss(d.Beauftragen(Bergdienst.Hauer,1,1,0,0,1,0,1)=="","Hauer parallel 1 m");
  var jh=d.Aktiv(Bergdienst.Hauer);Bergdienst.Lauf(d,Bergdienst.Hauer,900);
  Muss(d.Abbrechen("spieler")=="","Spieler Abbruch nach Pause");
  Muss(xp("held")-xpS<=3*ja.getan&&ja.getan<=3,"fremde Meter ergeben keine Spieler-XP, getan "+ja.getan);
  Muss(!jh.xp||xp(Bergdienst.Hauer)-xpH<=7,"Hauer nur eigene Meter, war "+(xp(Bergdienst.Hauer)-xpH));
  return "Bergschicht OK · Spieler "+xp("held")+" XP (2 m, 3 m), Hauer "+xp(Bergdienst.Hauer)+" XP (1 m) · Abbruch ohne Arbeit 0 XP · Laden ohne Doppelbuchung";
 }
}
public partial class Ablauf {
 IEnumerator BergschichtProbe(){
  yield return null;
  var f=new Fahrt(0,0,2);
  string bericht=f.BergschichtSelbstpruefung();
  Log(bericht);
  yield return null;
 }
}
}
