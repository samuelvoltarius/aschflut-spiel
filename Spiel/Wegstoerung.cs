using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Störungen am Handelsweg: Sturm und Fällen werfen Bäume auf die Fahrbahn, der Händler steht davor, sucht einen
// Umweg, zerrt Dünnes selbst beiseite oder kehrt mit der Ware um und erzählt am Markt davon.
public partial class Fahrt {
 // Kam der Wagen nicht durch, geht die nächste Fuhre zuerst dorthin, sobald der Händler von keiner Sperre mehr weiß.
 bool FuhreSchuldig(int ort){
  var b=Markt.bedarf;if(b==null||!b.Umgekehrt||b.AgrarFracht>0||b.Ziel!=ort||b.Status>3)return false;
  foreach(var x in Stoerungen.liste)if(x.stand==1&&(x.art==StoerungWegstamm||x.art==StoerungWasser)&&StoerungWeiss(HaendlerPerson,x))return false;
  return true;
 }
 public const string StoerungWegstamm="wegstamm";
 const float StammAllein=2.4f,SperreUmweg=20,SperreGeduld=45,SperreHand=180;float sturmTakt=40;
 void StoerungWegRegeln(){
  stoerungsRegeln[StoerungWegstamm]=new StoerungsRegel{art=StoerungWegstamm,titel="Ein Baum versperrt den Weg",reichweite=2.2f,
   beschreibung=x=>"Auf dem Fahrweg"+(x.marktort>=0&&MarktOrt(x.marktort)?" nach "+MarktName(x.marktort):"")+" liegt ein Baum. Der Wagen kommt nicht durch.",
   abstand=(x,q)=>{var n=Stamm(x.gegenstand);return n==null?1e9f:StammAbstand(q,n.a,n.b);},
   arbeiten=(x,wer,dt)=>StammArbeiten(x.gegenstand,wer,dt),geloest=x=>{var n=Stamm(x.gegenstand);return n==null||!n.aktiv;}};
 }
 Stoerung StoerungZuStamm(string stamm)=>StoerungVon("weg."+stamm);
 // Ein fallender Baum wird zur Wegsperre, wenn er Fahrbahn oder laufende Wagenroute trifft.
 bool StammAusBaum(Vector2 fuss,Vector2 spitze,string ursache,bool nachbar=false){
  if(ursache=="sturm")foreach(var wer in dorfIds){var o=DorfOrt(wer);if(o.HasValue&&StammAbstand(o.Value,fuss,spitze)<1.2f)return false;}
  bool trifft=nachbar;for(int i=0;i<=12&&!trifft;i++){var q=Vector2.Lerp(fuss,spitze,i/12f);trifft=g.strasse!=null&&g.strasse.Fahrbahn(q,0)||StoerungRouteNahe(q,1);}if(!trifft)return false;
  if(Folgen==null||s.wegstaemme==null)return false;while(s.wegstaemme.Count>=24){int weg=s.wegstaemme.FindIndex(x=>x!=null&&!x.aktiv&&(StoerungZuStamm(x.id)?.stand??3)==3);if(weg<0)return false;s.wegstaemme.RemoveAt(weg);}
  var c=System.Globalization.CultureInfo.InvariantCulture;string id=ursache+"."+fuss.x.ToString("F2",c)+"."+fuss.y.ToString("F2",c);
  foreach(var t in new[]{new Vector2(0,1),new Vector2(.15f,1),new Vector2(.3f,1),new Vector2(.15f,.8f),new Vector2(.45f,1),new Vector2(.3f,.75f)})
   if(StammSetzen(id,Vector2.Lerp(fuss,spitze,t.x),Vector2.Lerp(fuss,spitze,t.y),ursache)){var n=Stamm(id);n.baumQuelle=true;n.baumOrt=fuss;if(!KroneTrifft(n.a,n.b)){n.krone=KronenMass(Vector2.Distance(n.a,n.b));g.suche?.Erneuern();}return true;}
  return false;
 }
 // Niemand wird in Ästen eingeschlossen: steht dort jemand oder der Wagen, bleibt es beim bloßen Stamm.
 bool KroneTrifft(Vector2 a,Vector2 b){float m=KronenMass(Vector2.Distance(a,b))+.8f;var k0=Vector2.Lerp(a,b,KronenAnfang);bool Nah(Vector2? q)=>q.HasValue&&StammAbstand(q.Value,k0,b)<m;
  if(Nah(p.ort))return true;foreach(var id in dorfIds)if(Nah(DorfOrt(id)))return true;foreach(var w in k.gegner)if(w!=null&&w.hp>0&&Nah(w.ort))return true;
  foreach(var r in Markt.routen)if(StammAbstand(Handelsposition(r),k0,b)<m+3)return true;return Markt.routen.Count==0&&StammAbstand(HaendlerStandort(),k0,b)<m+3;}
 bool StoerungRouteNahe(Vector2 q,float weit){if(s.markt?.routen==null)return false;foreach(var r in s.markt.routen)if(r?.Weg!=null)for(int i=1;i<r.Weg.Count;i++)if(StammAbstand(q,r.Weg[i-1],r.Weg[i])<weit)return true;return false;}
 void StoerungWegTick(float dt){
  // Jede aktive Wegsperre ist eine Störung, auch aus älteren Spielständen oder nach einem Brand.
  if(stoerungTakt<=dt&&s.wegstaemme!=null)foreach(var n in s.wegstaemme)if(n!=null&&n.aktiv&&StoerungZuStamm(n.id)==null)StoerungMelden(new Stoerung{id="weg."+n.id,art=StoerungWegstamm,gegenstand=n.id,x=n.pruefpunkt.x,z=n.pruefpunkt.y,beruf="holzfaeller",werkzeug="axt",arbeit=12,lohn=20,vorgang=n.vorgang,ursache="Umgestürzter Baum"});
  var w=DorfWetter!=null?DorfWetter():default;if(w.w<4.5f||w.x<.4f&&w.z<.6f){sturmTakt=Mathf.Max(sturmTakt,20);return;}
  if((sturmTakt-=dt)>0)return;sturmTakt=40;float z=FolgenZeit;if(stoerungen.sturmZuletzt>=0&&z-stoerungen.sturmZuletzt<TalfaunaTal.TagLaenge)return;
  if(Mathf.Repeat(Mathf.Sin(Mathf.Floor(z)*12.9898f+s.weltsaat%997)*43758.55f,1)<.4f&&SturmBaum(Mathf.FloorToInt(z)))BrueckeSturm();
 }
 // Wie weit der Wagen hier nach links und rechts ausweichen könnte. Einzelne Bäume und Steine beenden die Breite nicht,
 // erst drei Meter ohne Durchlass gelten als Rand.
 internal float WagenSpielraum(Vector2 q,Vector2 quer,float weit,out float links,out float rechts){
  float Seite(float s){float letzte=0;for(float x=.25f;x<=weit&&x-letzte<3;x+=.25f)if(WagenFreierPunkt(q+quer*(x*s)))letzte=x;return letzte;}links=Seite(1);rechts=Seite(-1);return links+rechts;}
 // Freie Breite, die an dieser Stelle neben einem Stamm für den Wagen bliebe. Schon liegende Stämme zählen mit.
 internal float WagenLuecke(Vector2 q,Vector2 quer,Vector2 a,Vector2 b){
  WagenSpielraum(q,quer,12,out float l,out float m);float frei=0;for(float x=-m;x<=l;x+=.25f){var o=q+quer*x;if(StammAbstand(o,a,b)>WagenRadius+.12f&&StammAbstand(o,Vector2.Lerp(a,b,KronenAnfang),b)>WagenRadius+KronenMass(Vector2.Distance(a,b))&&WagenFreierPunkt(o))frei+=.25f;}return frei;}
 // Der Sturm wirft einen wirklich stehenden Baum neben dem Handelsweg um, nie auf Spielfigur oder Wagen.
 // Von den erreichbaren Bäumen nimmt er den, der den Weg am weitesten zulegt: dort trifft der Wind die Schneise.
 public bool SturmBaum(int wurf){
  if(BaumSuchen==null||Folgen==null||Stoerungen==null)return false;var r=Markt.routen.Count==1?Markt.routen[0]:null;int punkte=g.strasse?.Punkte??0;
  var wahl=new List<(float frei,float rang,Vector2 fuss,Vector2 spitze,Vector2 q,Vector2 quer)>();
  for(int i=0;i<32;i++){
   float t=Mathf.Repeat(wurf*.618034f+i*.381966f,1);Vector2 q,vor;
   if(r!=null&&r.Weg!=null){float lang=HandelswegLaenge(r),von=r.Fortschritt+8/lang;if(von>=.95f)continue;float x=Mathf.Lerp(von,.95f,t);q=HandelspositionBei(r,x);vor=HandelspositionBei(r,x+.3f/lang)-q;}else if(punkte>1){int n=Mathf.Min(punkte-2,Mathf.FloorToInt(t*punkte));q=g.strasse.Punkt(n);vor=g.strasse.Punkt(n+1)-q;}else continue;
   if(vor.sqrMagnitude<.0001f)continue;vor.Normalize();var b=BaumSuchen(q,6);if(!b.HasValue)continue;var fuss=new Vector2(b.Value.x,b.Value.y);var weg=q-fuss;if(weg.sqrMagnitude<.04f)continue;float lang0=Mathf.Clamp(b.Value.z*.85f,1.6f,7.8f);var quer=new Vector2(-vor.y,vor.x);
   // Der Wind dreht den Fall etwas: es zählt die Richtung, die am meisten Weg zulegt.
   float frei=99;Vector2 spitze=default;foreach(float w in new[]{0f,.35f,-.35f,.7f,-.7f}){var n=weg.normalized;var z=fuss+new Vector2(n.x*Mathf.Cos(w)-n.y*Mathf.Sin(w),n.x*Mathf.Sin(w)+n.y*Mathf.Cos(w))*lang0;float f=WagenLuecke(q,quer,fuss,z);if(f<frei){frei=f;spitze=z;}}
   if(StammAbstand(p.ort,fuss,spitze)<4||r!=null&&StammAbstand(Handelsposition(r),fuss,spitze)<5||weg.magnitude>Vector2.Distance(fuss,spitze)+.3f)continue;
   wahl.Add((frei,frei+2*Mathf.Repeat(Mathf.Sin(wurf*7.13f+i*3.71f)*437.58f,1),fuss,spitze,q,quer));
  }
  SturmBericht=wahl.Count+" Bäume:";foreach(var w in wahl)SturmBericht+=" "+w.frei.ToString("F0")+"@"+w.q.ToString("F0");
  wahl.Sort((a,b)=>a.rang.CompareTo(b.rang));
  foreach(var w in wahl){if(!StammAusBaum(w.fuss,w.spitze,"sturm"))continue;SturmLuecke=w.frei;BaumEntfernen?.Invoke(w.fuss);SturmNachbarn(w.q,w.quer);Anstoss("smash",w.q,0xb9ab8c,r:1.4f);Geraeusch(w.fuss,22);stoerungen.sturmZuletzt=FolgenZeit;geaendert=true;return true;}
  return false;
 }
 internal string SturmBericht="";public float SturmLuecke{get;private set;}
 // Ein Windwurf reißt Nachbarn mit: höchstens zwei weitere Bäume, solange der Wagen noch vorbeikäme.
 void SturmNachbarn(Vector2 q,Vector2 quer){
  var r=Markt.routen.Count==1?Markt.routen[0]:null;var vor=new Vector2(quer.y,-quer.x);
  for(int n=0;n<3&&SturmLuecke>.1f;n++){
   var wahl=new List<(float frei,Vector2 fuss,Vector2 spitze)>();
   foreach(float u in new[]{0f,-3,3,-6,6,-9,9})foreach(float v in new[]{0f,-3,3}){
    var b=BaumSuchen(q+quer*u+vor*v,4);if(!b.HasValue)continue;var fuss=new Vector2(b.Value.x,b.Value.y);float lang=Mathf.Clamp(b.Value.z*.85f,1.6f,7.8f);
    foreach(float x in new[]{-6f,-4,-2,0,2,4,6}){var richt=(q+quer*x-fuss).normalized;if(richt.sqrMagnitude<.5f)continue;var spitze=fuss+richt*lang;if(StammAbstand(p.ort,fuss,spitze)<4||r!=null&&StammAbstand(Handelsposition(r),fuss,spitze)<5)continue;float frei=WagenLuecke(q,quer,fuss,spitze);if(frei<SturmLuecke-.2f)wahl.Add((frei,fuss,spitze));}
   }
   wahl.Sort((a,b)=>a.frei.CompareTo(b.frei));bool lag=false;foreach(var w in wahl)if(StammAusBaum(w.fuss,w.spitze,"sturm",true)){lag=true;SturmLuecke=w.frei;BaumEntfernen?.Invoke(w.fuss);break;}if(!lag)return;
  }
 }

 // ------------------------------------------------ Der Händler vor der Sperre
 Wegstamm StammVor(Vector2 q){Wegstamm best=null;float nah=5.5f;if(s.wegstaemme!=null)foreach(var n in s.wegstaemme)if(n!=null&&n.aktiv){float d=StammAbstand(q,n.a,n.b);if(d<nah){nah=d;best=n;}}return best;}
 public string HaendlerTut{get;private set;}="";
 // Ändert nur Ziel und Wartezeit des Wagens. Den neuen Weg sucht die vorhandene, über Bilder verteilte Umwegsuche.
 void HaendlerSperre(Handelsroute r,float dt){
  HaendlerTut="";var ort=Handelsposition(r);var n=StammVor(ort);var wasser=n==null&&Folgen!=null&&Stoerungen!=null&&StoerungSpeicherOk?WasserVor(r):null;
  if(n==null&&wasser==null){if(r.Umkehr==1){(r.Start,r.Ziel)=(r.Ziel,r.Start);r.Umkehr=0;geaendert=true;}r.SperreZeit=0;return;}
  // Die Wartezeit zählt weiter, solange die Sperre daneben liegt, auch wenn der Wagen zwischendurch ein Stück ruckt.
  if(!r.WegGesperrt||r.Angehalten||r.UeberfallPhase==2)return;
  var x=wasser??StoerungZuStamm(n.id);if(x==null)return;r.SperreZeit=Mathf.Min(86400,r.SperreZeit+dt);geaendert=true;Folgen?.Beobachte(x.vorgang,HaendlerPerson,FolgenZeit,"steht davor");
  if(r.Umkehr==0){x.marktort=r.Ziel;x.ware=r.AgrarFracht>0?Wirtschaft?.buch?.FrachtDaten(r.AgrarFracht)?.Ware??"":Jagdstoffe[r.Art];}
  if(r.SperreZeit<SperreUmweg){HaendlerTut=wasser!=null?"Sucht einen trockenen Weg":"Sucht einen Weg um den Baum";return;}
  // Hilft schon jemand, packt er mit an.
  bool hilfe=n!=null&&p.hp>0&&stammArbeit==n.id;foreach(var a in Dorf?.leute??new List<DorfPerson>())if(a.zweck==Dorfzweck.Richten&&a.partner==x.id&&a.stufe==2)hilfe=true;
  bool duenn=n!=null&&Vector2.Distance(n.a,n.b)<=StammAllein;
  if(n!=null&&(hilfe||duenn||r.SperreZeit>=SperreHand)){HaendlerTut="Zerrt den Baum beiseite";StammArbeiten(n.id,HaendlerPerson,dt*(duenn?.4f:hilfe?.5f:.1f));return;}
  bool unterwegs=(p.ort-ort).sqrMagnitude<100&&x.angenommen;foreach(var a in Dorf?.leute??new List<DorfPerson>())if(a.zweck==Dorfzweck.Richten&&a.partner==x.id&&a.stufe==1)unterwegs=true;
  if(r.SperreZeit>=SperreGeduld&&r.Umkehr==0&&r.AgrarFracht==0&&r.Menge>0&&!unterwegs){(r.Start,r.Ziel)=(r.Ziel,r.Start);r.Umkehr=1;r.UmwegWarte=5;var b=Markt.bedarf;if(b!=null&&b.Reise==r.HandelsNr)b.Umgekehrt=true;}
  HaendlerTut=r.Umkehr==1?"Wendet den Wagen":wasser!=null?"Wartet, bis das Wasser sinkt":"Wartet auf Hilfe";
 }
 // Zurück am Ausgangsort: nicht alle acht Sekunden denselben versperrten Weg planen, und von entfernten Märkten Richtung Dorf ziehen.
 void HaendlerFehlstart(){
  var m=Markt;foreach(var x in Stoerungen.liste)if(x.stand==1&&(x.art==StoerungWegstamm||x.art==StoerungWasser)&&StoerungWeiss(HaendlerPerson,x)){m.wartezeit=60;if(m.standort>=1&&m.standort<=2)m.richtung=-m.richtung;return;}
 }
}
}
