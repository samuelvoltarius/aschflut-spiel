using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// K3 Wildhüter im Kampf: Künste 2 bis 5 und der Tiergefährte. Das Tier ist kein sechster Gruppenplatz;
// sein Schaden und seine Bedrohung zählen für Platz 0. Seine Zufälle kommen aus der Tierfolge, s.Los und s.Wurf bleiben unberührt.
// Alles hier läuft ab und steht nicht im Spielstand. Dauerhaft sind Klasse und Lernweg (Klassenlehre.cs) und das Tier (Tierling).
public partial class Fahrt {
 // Startwerte, in der Simulation abgeglichen: je Weg Schaden des Tieres, Schaden am Tier und eigener Grundangriff.
 static readonly float[] WhTierkraft={.9f,.7f,.8f,1.35f},WhTierschutz={1,.55f,.85f,1},WhGrund={1,.75f,.75f,.72f};
 const float WhRueckzug=.22f,WhWiederDa=.55f,WhLeine=18,WhErholung=.03f,WhAlleinKraft=1.2f,WhAlleinSchutz=.85f;
 sealed class WhWelle {public float nach,r,kraft;public bool ruf,ranken;}
 [NonSerialized]readonly List<WhWelle> whWellen=new List<WhWelle>();
 [NonSerialized]readonly Dictionary<int,float> whAmTier=new Dictionary<int,float>(); // Gegner, die das Tier statt der Spielfigur angreifen
 [NonSerialized]readonly List<int> whWeg=new List<int>();
 [NonSerialized]float whPause,whHieb,whEinklang,whSchild,whSchildzeit,whHueter,whSprung,whGrollen,whKnurrt;[NonSerialized]int whZiel,whSprungziel;[NonSerialized]float whSprungkraft;[NonSerialized]bool whFlieht;
 [NonSerialized]public float WildtierGetan; // eigener Schaden des Tieres seit Beginn, nur zum Messen
 public bool IstWildhueter=>s.ausruestungsRolle==Wildhueterlehre.Kennung;
 int WhWeg=>IstWildhueter?Spielweise:0;
 // Das Tier steht im Kampf bereit und zieht sich nicht gerade zurück.
 public bool WildtierKaempft=>IstWildhueter&&BegleiterKampfbereit&&!whFlieht;
 public bool WildtierZurueckgezogen=>IstWildhueter&&whFlieht;
 public float WildtierSchild=>whSchild;public bool WildtierEinklang=>whEinklang>0;
 // Für die Anzeige: Tier des Wildhüters. Falsch: keine Wildhüterfigur oder kein Wolf oder Bär dabei.
 // leben 0 bis 1; schild 0 bis 1 vom höchsten Leben des Tieres; rest = Sekunden, bis es wieder mitkämpft (0 = nicht verletzt ausgefallen).
 public bool WildtierLage(out string name,out float leben,out float schild,out float rest,out bool bewusstlos){
  name="";leben=schild=rest=0;bewusstlos=false;var t=IstWildhueter?Begleittier:null;if(t==null||t.Werte.rolle==Tierrolle.Keine)return false;
  name=t.name;leben=t.leben;schild=Clamp01(whSchild/Max(1,TierMaxLeben(t)));bewusstlos=t.ohnmacht>0;
  rest=bewusstlos?t.ohnmacht:whFlieht?Max(.1f,(WhWiederDa-t.leben)/WhErholung):0;return true;
 }
 // Faktor auf den eigenen Grundangriff. Ohne kampfbereites Tier kämpft der Wildhüter selbst härter, damit er nie wehrlos ist.
 public float WildhueterGrund=>!IstWildhueter?1:WhGrund[WhWeg]*(WildtierKaempft?1:WhAlleinKraft);
 public float WildhueterSchutz=>IstWildhueter&&!WildtierKaempft?WhAlleinSchutz:1;

 // ------------------------------------------------ Ziel der Gegner
 // Wohin ein Gegner zielt, der es auf Platz 0 abgesehen hat: auf die Spielfigur oder auf ihr Tier.
 bool WhHaelt(Wache m)=>beiMir!=null&&m!=null&&m.opfer==0&&whAmTier.TryGetValue(m.id,out float t)&&t>0&&WildtierKaempft;
 public bool WildtierHaelt(Wache m)=>WhHaelt(m);
 internal Vector2 HauptOrt(Wache m)=>WhHaelt(m)?beiMir.ort:p.ort;
 // Bärenruf und Grollen: Die gemeinsame Rollenkunst zwingt den Gegner auf Platz 0, hier kommt der Bär dazu. Die Reichweite ist für i=0 schon geprüft.
 internal void WildhueterRuf(int i,int wer,Wache m){
  if(WhWeg!=Wildhueterlehre.WegBaer)return;
  if(i==0&&m!=null)WhBinden(m,ZwangDauer);
  else if(i==1&&wer<0&&m==null)foreach(var q in k.gegner)if(q.hp>0&&q.alarm>0&&Vector2.Distance(q.ort,p.ort)<8+q.r&&Sicht(p.ort,q.ort))WhBinden(q,ZwangDauer);
 }
 void WhBinden(Wache m,float dauer){whAmTier.TryGetValue(m.id,out float t);whAmTier[m.id]=Max(t,dauer);}

 // ------------------------------------------------ Künste. Wahr: Die Kunst ist gewirkt, die Standardwirkung entfällt.
 internal bool WildhueterKunst(int i,Wache m,Vector2 ziel){
  if(!IstWildhueter)return false;
  if(gewalt>1)whEinklang=6;
  if(i==2){
   float r=fx.radius*TR(2),kraft=1.6f*TK(2)*gewalt;WhRanken(p.ort,r,kraft);
   if(Ziele(p.ort,r)>0)for(int j=1;j<=TN(2);j++)whWellen.Add(new WhWelle{nach=.34f*j,r=r,kraft=kraft*.6f,ranken=true});
   return true;
  }
  if(i==3){
   float kraft=2.9f*TK(3)*gewalt;if(m==null)m=Naechster(ziel,3.2f,14);
   if(m==null){Hausrad(ziel,1.6f,kraft*.5f,false);return true;}
   if(WildtierKaempft&&Vector2.Distance(beiMir.ort,m.ort)<WhLeine&&Sicht(beiMir.ort,m.ort)){whSprung=1.6f;whSprungziel=whZiel=m.id;whSprungkraft=kraft;WhRufen(Tierruf.Knurren);}
   else{Anstoss("smash",m.ort,Wildhueterlehre.Farbe,r:1.4f);Treffer(m,kraft*.85f,Wildhueterlehre.Farbe,.2f);}
   return true;
  }
  if(i==4){
   p.huelle=4;p.schild=Round((fx.hp*.36f+fx.kraft*.32f)*TK(4)*SchutzFaktor);Anstoss("guard",p.ort,Wildhueterlehre.Farbe,r:1.39f*TR(4));
   p.talentSchildAnzahl=TN(4);p.talentSchildRadius=2.7f*TR(4);p.talentSchildKraft=.95f*TK(4);p.talentSchildArt=TalentRufArt("talentwelle");
   if(WildtierKaempft){whSchild=Round(p.schild*(WhWeg==Wildhueterlehre.WegBaer?.9f:.5f));whSchildzeit=6;Anstoss("guard",beiMir.ort,Wildhueterlehre.Farbe,r:1.2f);}
   if(WhWeg==Wildhueterlehre.WegKraeuter)WhHeilen(.1f,12*TR(4));
   return true;
  }
  if(i==5){
   for(int j=0;j<4+TN(5);j++)whWellen.Add(new WhWelle{nach=.06f+.42f*j,r=4.2f*TR(5),kraft=.9f*TK(5)*gewalt,ruf=true});
   if(WildtierKaempft)WhRufen(Tierruf.Ruf);
   if(WildtierKaempft&&WhWeg==Wildhueterlehre.WegBaer)foreach(var q in k.gegner)if(q.hp>0&&q.alarm>0&&Vector2.Distance(q.ort,beiMir.ort)<8+q.r)WhBinden(q,6);
   return true;
  }
  return false;
 }
 void WhRanken(Vector2 ort,float r,float kraft){
  Anstoss("wave",ort,Wildhueterlehre.Farbe,r:r);
  for(int i=k.gegner.Count-1;i>=0;i--){
   var m=k.gegner[i];if(m.hp<=0||Vector2.Distance(m.ort,ort)>r+.45f*m.r||!Sicht(ort,m.ort))continue;
   Treffer(m,kraft,Wildhueterlehre.Farbe,.1f,ort);if(m.hp<=0)continue;
   m.verlangsamt=Max(m.verlangsamt,3);
   if(m.Boss<0&&!m.elite){m.starr=Max(m.starr,1.1f);m.ritt=0;if(m.gesang>0)Unterbrich(m);k.zeichen.RemoveAll(z=>z.wer==m.id);}
  }
  Hausrad(ort,r,kraft,false);
 }
 // Heilt Spielfigur, Tier und Gefährten im Umkreis um einen Anteil ihres höchsten Lebens.
 void WhHeilen(float anteil,float weite){
  HeileAn(0,fx.hp*anteil,0);WildtierHeilen(anteil);
  if(GruppeDa)foreach(var c in s.gruppe)if(c.hp>0&&Vector2.Distance(c.ort,p.ort)<=weite)HeileAn(c.platz,c.max*anteil,0);
 }
 public void WildtierHeilen(float anteil){var t=Begleittier;if(t!=null&&t.ohnmacht<=0&&beiMir!=null&&t.leben<1){t.leben=Min(1,t.leben+anteil);Anstoss("heilung",beiMir.ort,0x9ff0c0,r:1);}}

 // ------------------------------------------------ Treffer des Tieres und am Tier
 // Vertrauen macht aus einem frisch gefangenen Tier mit der Zeit einen verlässlichen Gefährten: 85 bis 100 %.
 float WhKraft(Tierling t)=>fx.kraft*WhTierkraft[WhWeg]*(.85f+.15f*t.vertrauen)*(whEinklang>0?1.2f:1)*(t.Art==Tierart.Baer?1.25f:1);
 void WildtierTreffer(Wache m,float faktor){
  var t=Begleittier;if(t==null||m==null||m.hp<=0)return;
  int n=Max(1,RoundToInt(WhKraft(t)*faktor*(.9f+.2f*TierWuerfel())*AbwehrFaktor(m,beiMir.ort)*AbsetzFaktor(m)*MachtFaktor(0,m)));
  Bericht.getan[0]+=Min(n,m.hp);WildtierGetan+=n;HassDazu(m,0,n);m.fessel=0;m.hp=Max(0,m.hp-n);m.treffer=.186f;m.reiz=true;m.alarm=Max(m.alarm,5.8f);
  Anstoss("zahl",m.ort,0xcfe6b4,text:n.ToString(),hoehe:m.hoch+.2f);Anstoss("hit",m.ort,Wildhueterlehre.Farbe,m.id,hoehe:m.hoch*.45f);
  if(WhWeg==Wildhueterlehre.WegBaer)WhBinden(m,6);
  if(m.hp<=0)Besiegt(m);else GegnerGetroffen(m,faktor*.6f);
  Klassenkraft(.5f);
 }
 // Schaden am Tier. Rindenhaut fängt zuerst ab; bei null wird es bewusstlos, es stirbt nie.
 internal void WildtierLeiden(float kraft,Wache m){
  if(!WildtierKaempft||whHueter>0||k.finale>0)return;whHueter=.081f;
  float n=kraft*(1-fx.schutz)*(.9f+.2f*TierWuerfel())*WhTierschutz[WhWeg]*LeidensFaktor(0,m)*(whEinklang>0?.8f:1);
  if(whSchild>0){float b=Min(n,whSchild);whSchild-=b;n-=b;}
  Anstoss("zahl",beiMir.ort,n>0?0xffb48a:0x84e3fd,text:n>0?"−"+RoundToInt(n):"Block",hoehe:1.6f);
  if(n>0){BegleiterVerletzen(n);if(Begleittier.ohnmacht>0)WhRufen(Tierruf.Winseln);Bericht.erlitten[0]+=n;}
  if(WhWeg==Wildhueterlehre.WegBaer)Klassenkraft(.5f);
 }
 // Einhängepunkte: Warnflächen, Pfützen und Geschosse treffen das Tier genau wie jeden Gefährten.
 internal void WildtierFlaeche(Zeichen a,Wache m){
  if(!WildtierKaempft||!a.Trifft(beiMir.ort,.114f))return;
  if(!a.flut&&a.art!="pool"&&m!=null&&(a.form=="arc"||(a.ort-m.ort).sqrMagnitude<.04f)&&Verdeckt(a.ort,beiMir.ort))return;
  WildtierLeiden(a.schaden,m);
 }
 internal bool WildtierPfuetze(Zeichen a){if(!WildtierKaempft||!a.Trifft(beiMir.ort,.02f))return false;WildtierLeiden(a.schaden*.39f,k.Wacht(a.wer));return true;}
 internal bool WildtierFaengt(Vector2 von,Vector2 bis,float r,float kraft,Wache m){
  if(!WildtierKaempft)return false;var d=bis-von;float t=Clamp01(Vector2.Dot(beiMir.ort-von,d)/Max(1e-7f,d.sqrMagnitude));
  if((beiMir.ort-von-t*d).sqrMagnitude>(.42f+r)*(.42f+r))return false;WildtierLeiden(kraft,m);return true;
 }

 // ------------------------------------------------ Schritt je Takt, gerufen über Wildhueterwerk
 internal void WildhueterTick(float dt){
  if(WildhueterKaempft==null){WildhueterKaempft=t=>IstWildhueter;WildhueterFuehrt=WhFuehren;}
  whEinklang=Max(0,whEinklang-dt);whHueter=Max(0,whHueter-dt);whSchildzeit-=dt;if(whSchildzeit<=0)whSchild=0;
  // Sturmangriff: Steht das Tier zuerst im Weg, fängt es ihn ab. Sonst gilt die gemeinsame Regel.
  if(WildtierKaempft)foreach(var m in k.gegner)if(m.hp>0&&m.ritt>0&&!m.gestuermt&&Vector2.Distance(m.ort,beiMir.ort)<m.r+.4f+beiMir.Werte.r){m.gestuermt=true;WildtierLeiden(m.impuls,m);}
  whWeg.Clear();foreach(var x in whAmTier)whWeg.Add(x.Key);foreach(int id in whWeg){float t=whAmTier[id]-dt;if(t<=0)whAmTier.Remove(id);else whAmTier[id]=t;}
  for(int i=0;i<whWellen.Count;i++){
   var x=whWellen[i];x.nach-=dt;if(x.nach>0)continue;whWellen.RemoveAt(i--);if(p.hp<=0)continue;
   var ort=x.ruf&&WildtierKaempft?beiMir.ort:p.ort;letzteKunst=x.ruf?5:2;
   if(x.ranken){WhRanken(ort,x.r,x.kraft);continue;}
   Anstoss("wave",ort,Wildhueterlehre.Farbe,r:x.r);Welle(ort,x.r,x.kraft,Wildhueterlehre.Farbe,0); // kein Stoß, er risse den Gegner vom Tier weg
  if(WhWeg==Wildhueterlehre.WegKraeuter)WhHeilen(.03f,12);
  }
  // Ein verletztes Tier zieht sich zurück und kehrt erst erholt wieder in den Kampf.
  var tier=Begleittier;if(tier==null||tier.ohnmacht>0){whFlieht=false;return;}
  if(!whFlieht&&tier.leben<WhRueckzug&&k.gefahr>0){whFlieht=true;whSprung=0;whAmTier.Clear();WhRufen(Tierruf.Winseln);Sage(tier.name+" ist verletzt und zieht sich zurück.");}
  if(whFlieht){tier.leben=Min(1,tier.leben+dt*WhErholung);if(tier.leben>=WhWiederDa||k.gefahr<=0){whFlieht=false;if(k.gefahr>0){WhRufen(Tierruf.Freude);Sage(tier.name+" kämpft wieder mit.");}}}
 }
 // Begleiter mit Kräuterweg: Alle rund 15 s legt er dem am schwersten Verletzten Rinde um und lindert die Wunden der übrigen.
 internal void WildhueterGefaehrte(Gefaehrte c,float dt){
  if(c.Rolle!=Rolle.Heiler)return;
  c.klassenstand=Min(100,Max(0,c.klassenstand)+Wildhueterlehre.BegleiterLauf*dt);if(c.klassenstand<100)return;
  bool Nah(int i)=>(i==0||Mitglied(i)!=null)&&Lebt(i)&&Vector2.Distance(Ortvon(i),c.ort)<=Wildhueterlehre.BegleiterWeite;
  int arm=-1;float leben=.7f;for(int i=0;i<Gruppenplaetze;i++)if(Nah(i)&&Lebenvon(i)<leben){leben=Lebenvon(i);arm=i;}
  if(arm<0)return; // die Rinde bleibt bereit, bis sie gebraucht wird
  SchildAn(arm,fx.hp*Wildhueterlehre.BegleiterRinde,c.platz);
  for(int i=0;i<Gruppenplaetze;i++)if(Nah(i)&&Lebenvon(i)<.995f)HeileAn(i,fx.hp*Wildhueterlehre.BegleiterHeilung,c.platz);
  c.klassenstand=0;Anstoss("wave",c.ort,Wildhueterlehre.Farbe,r:3);
 }
 internal void WhLeeren(){whAmTier.Clear();whWellen.Clear();whFlieht=false;whSchild=whEinklang=whSprung=0;whZiel=0;}

 Wache WhKampfziel(Grosstier b){
  bool Gut(Wache m)=>m!=null&&m.hp>0&&!m.ergeben&&!m.verschont&&m.fessel<=0&&Vector2.Distance(m.ort,p.ort)<WhLeine;
  // Der Bär geht zuerst zu dem, der noch die Spielfigur bedrängt; der Wolf jagt, was sie angreift.
  if(WhWeg==Wildhueterlehre.WegBaer){
   Wache lose=null;float nah=99;foreach(var m in k.gegner)if(Gut(m)&&m.alarm>0&&m.opfer==0&&!whAmTier.ContainsKey(m.id)){float d=Vector2.Distance(m.ort,b.ort);if(d<nah){nah=d;lose=m;}}
   if(lose!=null){whZiel=lose.id;return lose;}
  }
  var mein=p.zielId>0&&p.kunst>=0?k.Wacht(p.zielId):null;if(Gut(mein)&&(mein.alarm>0||mein.hp<mein.max)){whZiel=mein.id;return mein;}
  var alt=k.Wacht(whZiel);if(Gut(alt)&&alt.alarm>0)return alt;
  Wache best=null;float weit=99;foreach(var m in k.gegner)if(Gut(m)&&m.alarm>0){float d=Vector2.Distance(m.ort,b.ort)+m.hp/m.max*3;if(d<weit){weit=d;best=m;}}
  whZiel=best?.id??0;return best;
 }
 bool WhDroht(Vector2 q,float vor){
  foreach(var a in k.reste)if(a.Trifft(q,.35f))return true;
  foreach(var a in k.zeichen)if(a.dauer-a.zeit<=vor&&a.Trifft(q,.4f)&&!(WhWeg==Wildhueterlehre.WegBaer&&a.form=="arc"))return true;return false;
 }
 // Stellt die Bewegung so, dass Pranke oder Fang nach der angegebenen Zeit treffen (Treffpunkt .44 in Raubwildpose).
 void WhBiss(Grosstier b,float bis){float l=b.art==Tierart.Baer?.73f:.455f;b.bissDauer=l;b.bissZeit=Min(l,l*.56f+bis);b.hiebe++;}
 // Haken WildhueterFuehrt: bewegt das Tier im Kampf. Falsch heißt, es folgt wie außerhalb des Kampfes.
 bool WhFuehren(Tierling t,Grosstier b,float dt){
  whPause=Max(0,whPause-dt);whGrollen=Max(0,whGrollen-dt);whKnurrt=Max(0,whKnurrt-dt);if(p.hp<=0)return false;
  float lauf=t.Werte.lauf;
  if(whFlieht){
   // Hinter die Spielfigur, weg von den Gegnern.
   Wache nah=null;float d=99;foreach(var q in k.gegner)if(q.hp>0&&q.alarm>0&&Vector2.Distance(q.ort,p.ort)<d){d=Vector2.Distance(q.ort,p.ort);nah=q;}
   if(nah==null)return false;var weg=(p.ort-nah.ort).normalized;var ort=p.ort;
   for(int i=0;i<7;i++){var q=p.ort+Richtung(Winkel(weg)+(i%2==0?1:-1)*((i+1)/2)*.45f)*5;if(TierStand(q)&&g.Direkt(p.ort,q,.36f,Offen)){ort=q;break;}}
   if(!BegleiterGehe(ort,lauf*.8f,dt,.8f))b.tempo=MoveTowards(b.tempo,0,dt*9);return true;
  }
  var m=whSprung>0?k.Wacht(whSprungziel):WhKampfziel(b);
  if(m==null||m.hp<=0){whSprung=0;whHieb=0;return false;}
  float weite=m.r+t.Werte.r+.55f,fern=Vector2.Distance(b.ort,m.ort);
  if(whSprung>0){
   whSprung-=dt;
   if(fern<=weite+.3f||whSprung<=0){
    bool da=fern<=weite+3;whSprung=0;whPause=.5f;if(da){WhBiss(b,.05f);WhRufen(Tierruf.Biss);Anstoss("smash",m.ort,Wildhueterlehre.Farbe,r:1.4f);letzteKunst=3;Treffer(m,whSprungkraft*(t.Art==Tierart.Wolf?1.05f:1),Wildhueterlehre.Farbe,.2f,b.ort);}
   }else BegleiterGehe(m.ort,lauf*1.7f,dt,weite);
   return true;
  }
  if(WhDroht(b.ort,WhWeg==Wildhueterlehre.WegBaer?.5f:.8f)){
   Vector2 best=b.ort;float wert=99;for(int j=1;j<=3&&wert>=99;j++)for(int i=0;i<12;i++){var q=b.ort+Richtung(i*PI/6)*(j*1.3f);if(WhDroht(q,9)||!TierStand(q)||!g.Direkt(b.ort,q,.36f,Offen))continue;float w=Vector2.Distance(q,m.ort);if(w<wert){wert=w;best=q;}}
   if(wert<99){whHieb=0;BegleiterGehe(best,lauf*1.1f,dt,.15f);return true;}
  }
  // Der Bär grollt und bindet, was die Spielfigur bedrängt.
  if(WhWeg==Wildhueterlehre.WegBaer&&whGrollen<=0){
   int n=0;foreach(var q in k.gegner)if(q.hp>0&&q.alarm>0&&q.opfer==0&&n<3&&Vector2.Distance(q.ort,b.ort)<7+q.r&&!whAmTier.ContainsKey(q.id)){WhBinden(q,5);n++;}
   if(n>0){whGrollen=5;WhRufen(Tierruf.Knurren);Anstoss("herausgefordert",b.ort,0xffc46a,r:3,hoehe:1.2f);}
  }
  if(whKnurrt<=0){whKnurrt=14;WhRufen(Tierruf.Knurren);}
  if(fern>weite){whHieb=0;BegleiterGehe(m.ort,lauf,dt,weite-.15f);return true;}
  b.tempo=MoveTowards(b.tempo,0,dt*14);TierDrehen(b,m.ort,dt*2.5f);
  if(whHieb>0){whHieb-=dt;if(whHieb<=0&&fern<=weite+.5f){WhRufen(Tierruf.Biss);WildtierTreffer(m,1);}return true;}
  if(whPause<=0){bool baer=t.Art==Tierart.Baer;whPause=baer?1.35f:.95f;whHieb=baer?.32f:.2f;WhBiss(b,whHieb);}
  return true;
 }
}
}
