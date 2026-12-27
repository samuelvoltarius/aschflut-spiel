using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class Wegstamm {public string id="";public Vector2 a,b,pruefpunkt;public float radius=.12f,arbeit,krone;public bool aktiv=true,lohn,baumQuelle;public Vector2 baumOrt;public int vorgang;}
public partial class Fahrt {
 string stammArbeit="";
 void FolgenStammRegeln(){if(Folgen==null)return;if(Folgen.Regel("stamm.blockiert")==null){var r=new WeltfolgenRegel{name="stamm.blockiert",eigenschaft="stammzustand",objektMuster="*",neuerWert="blockiert",wirkung="wegkapazitaet",zielWert="frei",hilfeMoeglich=true,automatischeQuest=true,zielFortschritt=12,belohnung=20,budget=20,reichweite=30};r.handlungen.Add(new WeltfolgenHandlung{name="stamm.arbeiten",art="selbsthilfe",dauer=1,fortschritt=1});Folgen.RegelEintragen(r);}if(Folgen.Regel("stamm.frei")==null)Folgen.RegelEintragen(new WeltfolgenRegel{name="stamm.frei",eigenschaft="stammzustand",objektMuster="*",neuerWert="frei",wirkung="wegkapazitaet",positiv=true,hilfeMoeglich=false,behebtWirkung="wegkapazitaet",reichweite=30});}
 // Beim ganzen Baum sperren auch die Äste: das vordere Drittel ist um die Krone breiter.
 public static bool StammSperrt(Wegstamm n,Vector2 q,float r)=>StammAbstand(q,n.a,n.b)<n.radius+r||n.krone>0&&StammAbstand(q,Vector2.Lerp(n.a,n.b,KronenAnfang),n.b)<n.krone+r;
 public const float KronenAnfang=.65f;public static float KronenMass(float laenge)=>Mathf.Clamp(laenge*.17f,.2f,1.2f);
 public static float StammAbstand(Vector2 p,Vector2 a,Vector2 b){var d=b-a;float t=d.sqrMagnitude<.00001f?0:Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);return Vector2.Distance(p,a+d*t);}
 public Wegstamm Stamm(string id){if(s.wegstaemme!=null)foreach(var x in s.wegstaemme)if(x!=null&&x.id==id)return x;return null;}
 // Called by a real incident owner after selecting a currently free road.
 // It creates both the physical capsule and its event atomically.
 public bool StammSetzen(string id,Vector2 a,Vector2 b,string ursache){
  if(!g.Bruch||Folgen==null||string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(ursache)||Stamm(id)!=null||s.wegstaemme.Count>=32)return false;
  float laenge=Vector2.Distance(a,b);if(float.IsNaN(laenge)||float.IsInfinity(laenge)||laenge<.6f||laenge>8||Mathf.Abs(a.x)>=10000||Mathf.Abs(a.y)>=10000||Mathf.Abs(b.x)>=10000||Mathf.Abs(b.y)>=10000||Mathf.Abs(g.Hoehe(a)-g.Hoehe(b))>laenge*.35f||StammAbstand(p.ort,a,b)<1.1f)return false;
  if(g.obstacles!=null)foreach(var o in g.obstacles)if(o!=null&&StammAbstand(o.P,a,b)<o.r+.12f)return false;
  for(int i=0;i<HausAnzahl;i++)if(HausTrifft(i,a,b,out _,out _))return false;
  bool kreuzt=false;Vector2 mitte=default;float ha=g.Hoehe(a),hb=g.Hoehe(b);int probes=Mathf.Max(1,Mathf.CeilToInt(laenge/.15f));for(int i=0;i<=probes;i++){float t=(float)i/probes;var q=Vector2.Lerp(a,b,t);if(Mathf.Abs(g.Hoehe(q)-Mathf.Lerp(ha,hb,t))>.1f)return false;bool weg=g.strasse!=null&&g.strasse.Fahrbahn(q,0)||g.Breite(q)>=1.1f;if(!kreuzt&&weg&&g.Frei(q,.4f,Offen,true)){kreuzt=true;mitte=q;}}if(!kreuzt)return false;
  foreach(var w in k.gegner)if(w!=null&&w.hp>0&&StammAbstand(w.ort,a,b)<w.r+.6f)return false;
  if(Bote!=null&&Bote.phase!=3&&StammAbstand(Bote.ort,a,b)<.8f)return false;
  string objekt="stamm."+id;int v=FolgenMeldeExterne("stamm."+id+".fall",ursache,mitte,objekt,"stammzustand","frei","blockiert","stamm."+id+".fall");if(v<=0)return false;
  s.wegstaemme.Add(new Wegstamm{id=id,a=a,b=b,pruefpunkt=mitte,vorgang=v});g.suche?.Erneuern();geaendert=true;return true;
 }
 public bool StammArbeitStart(string id){var n=Stamm(id);if(n==null||!n.aktiv||p.hp<=0||k.gefahr>0||StammAbstand(p.ort,n.a,n.b)>2.2f)return false;stammArbeit=id;return true;}
 void StammSpielerTick(float dt){if(string.IsNullOrEmpty(stammArbeit)||dt<=0)return;var n=Stamm(stammArbeit);if(n==null||!n.aktiv||p.hp<=0||k.gefahr>0||StammAbstand(p.ort,n.a,n.b)>2.2f){stammArbeit="";return;}StammArbeiten(n.id,"spieler",dt);}
 public bool StammArbeiten(string id,string akteur,float dt){var n=Stamm(id);if(n==null||!n.aktiv||Folgen==null||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return false;
  Vector2 ort;if(akteur=="spieler"){if(p.hp<=0||k.gefahr>0)return false;ort=p.ort;}else{var bot=Bote;var stoerung=StoerungZuStamm(id);if(bot!=null&&BoteAkteur(bot)==akteur&&bot.phase<2){if(bot.angreifer!=0)return false;ort=bot.ort;}else{var q=stoerung!=null&&StoerungKann(akteur,stoerung)?StoerungPersonOrt(akteur):null;if(!q.HasValue)return false;ort=q.Value;}}
  if(StammAbstand(ort,n.a,n.b)>(akteur==HaendlerPerson?5.5f:2.2f))return false;float naechst=Mathf.Min(12,n.arbeit+Mathf.Min(dt,2));int vorher=Mathf.FloorToInt(n.arbeit),nachher=Mathf.FloorToInt(naechst);int h=Folgen.HandlungId(n.vorgang,"stamm.arbeiten");if(h<=0)return false;
  for(int i=vorher+1;i<=nachher;i++){Folgen.Beobachte(n.vorgang,akteur,FolgenZeit,"arbeit vor ort");var koennen=new WeltfolgenKoennen{ort=ort,personal=1,verfuegbareZeit=-1};var e=Folgen.Ausfuehren(h,akteur,koennen,FolgenZeit,"sekunde."+i);if(!e.ok)return false;}
  var fall=StoerungZuStamm(id);StoerungAnteil(fall,akteur,naechst-n.arbeit);if(fall!=null)fall.geleistet=naechst;n.arbeit=naechst;geaendert=true;if(n.arbeit<12)return true;
  // The actual collision is removed first; an independent freeroom query
  // verifies the world, not just the requested action or an event flag.
  n.aktiv=false;g.suche?.Erneuern();Vector2 mitte=n.pruefpunkt;if(!g.Frei(mitte,.3f,Offen,true)||!Folgen.BehebungBestaetigen(n.vorgang,"frei",FolgenZeit,"system.freiraum")){n.aktiv=true;g.suche?.Erneuern();return false;}
  FolgenMeldeExterne("stamm."+id+".frei",akteur,mitte,"stamm."+id,"stammzustand","blockiert","frei","stamm."+id+".frei");stammArbeit="";if(fall!=null)StoerungPruefen(fall,akteur);return true;
 }
 public bool StammLohnMoeglich(string id){var n=Stamm(id);if(n==null||n.aktiv||n.lohn||Folgen==null)return false;var v=Folgen.Vorgang(n.vorgang);return v!=null&&v.verifiziert&&v.beteiligte.Exists(x=>x!=null&&x.akteur=="spieler");}
 public bool StammLohn(string id){if(StoerungZuStamm(id)!=null)return false;var n=Stamm(id);if(n==null||n.aktiv||n.lohn||p.hp<=0||StammAbstand(p.ort,n.a,n.b)>2.2f||Markt.muenzen>int.MaxValue-20||Folgen==null)return false;if(!Folgen.LohnAuszaheln(n.vorgang,"spieler",FolgenZeit))return false;Markt.muenzen+=20;n.lohn=true;AuftragEP();geaendert=true;return true;}
}
}
