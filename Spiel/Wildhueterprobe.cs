using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// K3: Prüfung des Wildhüters. Start: --wildhueterprobe (mit --nurregeln ohne Klassenvergleich).
// Regeln, Lernweg, Tier im Kampf, Rückzug, Klassenwechsel, Speichern. Danach alle Klassen im selben Kampf, Tier eingerechnet.
public partial class Ablauf {
 const int WhNr=4;
 static Tierling WhTier(Fahrt f,Tierart art,float vertrauen=1){
  f.Bestand.tiere.Clear();var t=new Tierling{id=f.Bestand.folge++,art=(int)art,saat=77,name=art==Tierart.Baer?"Brumm":"Grau",kennung="probe"+(int)art,vertrauen=vertrauen};
  f.Bestand.tiere.Add(t);f.Bestand.begleiter=t.id;return t;
 }
 static Kampfmessung WhNeu(int weg,Tierart? art){var n=KpFertig(WhNr,weg);if(art!=null)WhTier(n.f,art.Value);n.Lauf(.5f);return n;}
 IEnumerator Wildhueterprobe(){
  Bereit();var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  string talente;try{talente=Talentpfade.Pruefen();}catch(Exception e){talente="FEHLER "+e.Message;}
  string luecke=Klassentafel.Luecke();m.Fall(luecke==null&&!talente.StartsWith("FEHLER")&&Klassentafel.Alle[WhNr].Fertig,"Klasse vollständig eingetragen, Talentbaum gültig",(luecke??"keine Lücke")+", "+talente);
  KpLernweg(m,WhNr);yield return null;
  WhTierregeln(m);yield return null;WhKuenste(m);yield return null;WhWechsel(m);yield return null;WhBaeumeUndLehrer(m);yield return null;WhUnterwegs(m);yield return null;WhBirk(m);yield return null;WhStimmen(m);yield return null;
  if(!Flag("--nurregeln"))yield return WhVergleich(m);
  ZumTitel();Log("Wildhueterprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static void WhBirk(Kampfmessung m){
  int birk=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==WhNr);var ein=KpFertig(2,1).f;bool geht=ein.Einladen(birk);
  m.Fall(birk==12&&Anwaerter.Alle[birk].Name=="Birk"&&geht&&Anwaerter.Alle[birk].Weg==Klassentafel.Weg(WhNr,Wildhueterlehre.WegKraeuter),"Birk steht auf Platz 12 und lässt sich einladen","Platz "+birk+", eingeladen "+geht);
  int Lauf(float leben){
   var n=KpFertig(0,2);var f=n.f;RpGruppe(f,0,birk,4,5);var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;var b=f.s.gruppe[1];int mal=0;
   for(int i=0;i<2400;i++){f.k.gefahr=1;z.alarm=6;z.starr=9;f.p.hp=f.fx.hp;foreach(var c in f.s.gruppe)if(leben>=1)c.hp=c.max;else if(i%300==0)c.hp=c.max*leben;float v=b.klassenstand;f.Tick(Fahrt.Takt);if(b.klassenstand<v)mal++;f.ausgabe.Clear();}
   return mal;
  }
  int wund=Lauf(.5f),heil=Lauf(1);m.Fall(wund>=2&&wund<=3&&heil==0,"Birk legt Rinde um, wenn jemand schwer verletzt ist, sonst nicht","in 40 s: verletzt "+wund+" mal, unverletzt "+heil+" mal");
 }
 static void WhTierregeln(Kampfmessung m){
  {
   var n=KpFertig(2,1);WhTier(n.f,Tierart.Wolf);n.Lauf(.5f);var z=n.Gegner(2,3,ruhig:true);n.Lauf(5,()=>{z.alarm=5;return false;});
   m.Fall(!n.f.BegleiterKampfbereit&&z.hp==z.max,"Beim Krieger hält sich der Wolf aus dem Kampf heraus","Schaden "+(z.max-z.hp).ToString("F0"));
  }
  for(int i=0;i<2;i++){
   bool baer=i==0;var n=WhNeu(baer?1:3,baer?Tierart.Baer:Tierart.Wolf);var f=n.f;var t=f.Begleittier;var z=n.Gegner(2,6);z.hp=z.max=1e6f;z.alarm=5;
   float figur=0,tier=0,amTier=0;int takte=0;n.Lauf(20,()=>{z.alarm=5;figur+=f.fx.hp-f.p.hp;f.p.hp=f.fx.hp;tier+=(1-t.leben)*f.TierMaxLeben(t);t.leben=1;takte++;if(f.WildtierHaelt(z))amTier++;return false;});
   float kraft=(z.max-z.hp)/20/f.fx.kraft;
   m.Fall(kraft>.2f&&(baer?tier>figur&&amTier/takte>.7f:amTier==0),baer?"Der Bär hält den Gegner von der Figur fern":"Der Wolf trifft, hält den Gegner aber nicht",
    "Tierschaden "+kraft.ToString("F2")+" × Kraft je s, erlitten Figur "+figur.ToString("F0")+", Tier "+tier.ToString("F0")+", Gegner am Tier "+(100*amTier/takte).ToString("F0")+" %, Treffer an der Figur "+n.treffer+" (zuletzt "+n.letzter+")");
  }
  {
   var n=WhNeu(3,Tierart.Wolf);var f=n.f;var t=f.Begleittier;var z=n.Gegner(2,5,ruhig:true);n.Lauf(3,()=>{z.alarm=5;return false;});
   t.leben=.2f;n.Lauf(1.5f,()=>{z.alarm=5;return false;});bool weg=f.WildtierZurueckgezogen;float hp=z.hp,fern=Vector2.Distance(f.BegleiterKoerper.ort,z.ort);n.Lauf(4,()=>{z.alarm=5;return false;});bool ruht=z.hp==hp;
   float s=5.5f;for(;s<30&&f.WildtierZurueckgezogen;s+=.1f)n.Lauf(.1f,()=>{z.alarm=5;return false;});n.Lauf(3,()=>{z.alarm=5;return false;});
   m.Fall(weg&&ruht&&s<30&&z.hp<hp,"Verletzt zieht sich das Tier zurück und kommt erholt wieder","Abstand "+fern.ToString("F1")+" m, zurück nach "+s.ToString("F0")+" s mit "+(t.leben*100).ToString("F0")+" % Leben");
   int zahl=f.Tierliste.Count;float mit=f.WildhueterGrund;f.BegleiterVerletzen(1e6f);n.Lauf(.5f);m.Fall(t.ohnmacht>0&&f.Tierliste.Count==zahl&&!f.WildtierKaempft&&f.WildhueterGrund>mit,"Bei null Leben ist es bewusstlos, nicht verloren; die Figur kämpft allein härter","Ohnmacht "+t.ohnmacht.ToString("F0")+" s, Grundangriff mit Tier ×"+mit.ToString("F2")+", allein ×"+f.WildhueterGrund.ToString("F2"));
  }
  {
   var n=WhNeu(3,Tierart.Wolf);var f=n.f;var z=n.Gegner(2,4,ruhig:true);f.p.klassenkraft=0;n.Lauf(4,()=>{z.alarm=5;return false;});
   m.Fall(f.p.klassenkraft>0,"Treffer des Tieres sammeln Bindung",f.p.klassenkraft.ToString("F1")+" von "+Klassenlehre.Kraftvoll);
  }
 }
 // Schaden einer Kunst in vier Sekunden; der Eigenschaden des Tieres wird im gleichen Zeitraum ohne Kunst gemessen und abgezogen.
 static float WhKunstschaden(int kunst,Tierart? art,bool voll=false){
  float[] wert=new float[2];const int wieder=6;
  for(int l=0;l<wieder;l++)for(int i=0;i<2;i++){
   var n=WhNeu(3,art);var f=n.f;for(int j=0;j<l*37;j++)f.s.Wurf();var z=n.Gegner(2,2.4f,ruhig:true);z.alarm=5;n.Lauf(1.5f,()=>{z.alarm=5;return false;});f.p.fokus=f.fx.fokus;Array.Clear(f.p.cd,0,7);f.p.klassenkraft=voll?Klassenlehre.Kraftvoll:0;float vor=z.hp;
   if(i==0)f.Wirke(kunst,z.ort,null,true,z.id);n.Lauf(4,()=>{z.alarm=5;return false;});wert[i]+=(vor-z.hp)/f.fx.kraft/wieder;
  }
  return wert[0]-wert[1];
 }
 static void WhKuenste(Kampfmessung m){
  string text="";bool gut=true;
  foreach(int i in new[]{2,3,5}){float mit=WhKunstschaden(i,Tierart.Wolf),ohne=WhKunstschaden(i,null);gut&=mit>.8f&&ohne>.8f&&mit>ohne*.8f;text+=Wildhueterlehre.Kunstnamen[i-2]+" "+mit.ToString("F1")+" (ohne Tier "+ohne.ToString("F1")+"), ";}
  m.Fall(gut,"Alle Angriffskünste wirken mit und ohne Tier",text+"in Kraft");
  {
   var n=WhNeu(3,null);var f=n.f;var z=n.Gegner(2,2.2f);z.hp=z.max=1e6f;z.alarm=5;z.starr=0;z.gesang=z.ansage=2;f.k.zeichen.Add(new Zeichen{form="disc",wer=z.id,ort=f.p.ort,r=2,dauer=1.9f,schaden=50});
   f.Wirke(2,z.ort,null,true,z.id);n.Lauf(.7f);bool weg=!f.k.zeichen.Exists(q=>q.wer==z.id&&q.dauer==1.9f);m.Fall(weg&&z.verlangsamt>0,"Dornenranke unterbricht und verlangsamt","Angriff weg "+weg+", langsam "+z.verlangsamt.ToString("F1")+" s");
  }
  {
   var n=WhNeu(2,Tierart.Baer);var f=n.f;var t=f.Begleittier;t.leben=.5f;f.p.hp=f.fx.hp*.5f;float vor=f.p.hp;f.Wirke(4);n.Lauf(.7f);
   m.Fall(f.p.schild>0&&f.WildtierSchild>0&&f.p.hp>vor+f.fx.hp*.08f&&t.leben>.58f,"Rindenhaut schützt beide, der Weg Kräuter heilt beide","Schild "+f.p.schild+" und "+f.WildtierSchild+", Leben "+(100*f.p.hp/f.fx.hp).ToString("F0")+" % und "+(100*t.leben).ToString("F0")+" %");
  }
  {
   var n=WhNeu(3,Tierart.Wolf);var f=n.f;var z=n.Gegner(2,2.4f,ruhig:true);n.Lauf(1,()=>{z.alarm=5;return false;});z.alarm=5;f.p.klassenkraft=Klassenlehre.Kraftvoll;f.Wirke(3,z.ort,null,true,z.id);bool an=false;n.Lauf(1,()=>an|=f.WildtierEinklang);
   m.Fall(an&&f.p.klassenkraft<Klassenlehre.Kraftvoll,"Volle Bindung verstärkt Kunst und Tier","Einklang "+an);
  }
 }
 static void WhWechsel(Kampfmessung m){
  var n=WhNeu(3,Tierart.Wolf);var f=n.f;f.Talent(0,1);string raenge=string.Join("",f.s.AktiveTalentRaenge);var z=n.Gegner(2,4,ruhig:true);z.alarm=5;f.p.fokus=f.fx.fokus;f.Wirke(4);n.Lauf(1);f.TiereSichern();
  var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));string text="";bool ok=false;
  try{Spielstand.Teste(s,0);var g=new Fahrt(0,0,2,6088227,s);g.Tick(Fahrt.Takt);ok=g.Klasse?.Kennung==Wildhueterlehre.Kennung&&g.Spielweise==3&&string.Join("",g.s.AktiveTalentRaenge)==raenge&&g.Begleittier?.name=="Grau"&&g.WildtierKaempft;text="Klasse "+g.Klasse?.Name+", Weg "+g.Lehrweg.Name+", Ränge "+raenge+", Tier "+g.Begleittier?.name;}catch(Exception e){text=e.Message;}
  m.Fall(ok,"Speichern und Laden behält Klasse, Weg, Talente und Tier",text);
  KpHeim(f);f.p.kunst=-1;bool gewechselt=f.RolleWaehlen("krieger");n.Lauf(.2f);bool sauber=!f.WildtierKaempft&&f.WildtierSchild==0;f.p.ort=f.g.altar.P;f.k.gefahr=0;f.p.kunst=-1;bool zurueck=f.RolleWaehlen(Wildhueterlehre.Kennung);n.Lauf(.2f);
  m.Fall(gewechselt&&sauber&&zurueck&&f.Spielweise==3&&string.Join("",f.s.AktiveTalentRaenge)==raenge&&f.Tierliste.Count==1,"Klassenwechsel hinterlässt nichts und verliert nichts","gewechselt "+gewechselt+", sauber "+sauber+", Weg danach "+f.Spielweise);
 }

 static void WhBaeumeUndLehrer(Kampfmessung m){
  {
   var f=KpFertig(WhNr,1).f;string vor=string.Join("",f.s.AktiveTalentRaenge),namen=Talentpfade.Baumname(f.s.TalentBaum);bool ok=true;
   foreach(int weg in new[]{2,3}){KpHeim(f);f.p.kunst=-1;ok&=f.WeiseWaehlen(weg)&&string.Join("",f.s.AktiveTalentRaenge)==vor;namen+=", "+Talentpfade.Baumname(f.s.TalentBaum);}
   m.Fall(ok&&vor[0]!='0'&&namen==string.Join(", ",Wildhueterlehre.Baumnamen),"Jeder Weg hat seinen Talentbaum, die Ränge bleiben beim Wechsel",namen+", Ränge "+vor);
  }
  {
   var f=KpNeu(WhNr).f;KpHeim(f);var l=f.AktiveLehre;l.schritt=4;l.gelehrt=false;f.p.ort=f.AusbilderOrt(WhNr,out _);bool text=f.AusbilderText(out string rede),noetig=f.LehrerNoetig,tat=f.AusbilderTat();
   var g=KpNeu(2).f;KpHeim(g);g.p.ort=g.AusbilderOrt(WhNr,out _);var k=g.AktiveLehre;k.schritt=4;k.gelehrt=false;g.AusbilderTat();
   m.Fall(text&&noetig&&tat&&l.gelehrt&&!k.gelehrt,"Hadwig lehrt den Wildhüter, aber keinen Krieger",rede+", gelehrt "+l.gelehrt+", Krieger "+k.gelehrt);
  }
 }

 // Zehn Stimmen: alle verschieden, sauber an- und ausklingend, und im Kampf zur rechten Zeit gerufen.
 static void WhStimmen(Kampfmessung m){
  bool gut=true;string text="";
  foreach(bool baer in new[]{false,true})foreach(Tierruf r in Enum.GetValues(typeof(Tierruf))){
   var d=Tierstimmen.Rechne(baer,r);float spitze=0,summe=0;foreach(float x in d){gut&=float.IsFinite(x);spitze=Max(spitze,Abs(x));summe+=x*x;}
   gut&=Abs(spitze-.8f)<.01f&&Abs(d[0])<.01f&&Abs(d[d.Length-1])<.02f&&summe/d.Length>.0004f;text+=(baer?"Bär ":"Wolf ")+r+" "+Sqrt(summe/d.Length).ToString("F2")+", ";
   if(report!=null)TonSchreiben(System.IO.Path.Combine(report,"Ton_"+(baer?"Baer_":"Wolf_")+r+".wav"),d);
  }
  m.Fall(gut,"Zehn Tierstimmen klingen sauber an und aus",text.TrimEnd(',',' '));
  foreach(var art in new[]{Tierart.Wolf,Tierart.Baer}){
   var n=WhNeu(art==Tierart.Wolf?3:1,art);var f=n.f;var z=n.Gegner(2,3,ruhig:true);var da=new bool[5];bool biss=false;
   n.Lauf(5,()=>{z.alarm=5;foreach(var x in f.Tierrufe)da[(int)x.ruf]=true;f.Tierrufe.Clear();biss|=f.BegleiterKoerper.bissZeit>0;return false;});
   f.WildhueterKunst(5,z,z.ort);f.Begleittier.leben=.2f;n.Lauf(.3f,()=>{z.alarm=5;foreach(var x in f.Tierrufe)da[(int)x.ruf]=true;return false;});
   m.Fall(da[0]&&da[1]&&da[2]&&da[3]&&biss,"Der Gefährte knurrt, schlägt zu, ruft und winselt: "+art,string.Join(" ",da)+", Bewegung "+biss);
  }
 }

 // Karren und zwei Leute versperren den geraden Weg vom Tier zur Figur. Gegenprobe: ohne sie läuft es genau dort hindurch.
 static void WhUnterwegs(Kampfmessung m){
  float[] nah=new float[2],ende=new float[2];
  for(int i=0;i<2;i++){
   var n=WhNeu(3,Tierart.Wolf);var f=n.f;var b=f.BegleiterKoerper;var mitte=f.p.ort;var stellen=new[]{mitte+new Vector2(0,4),mitte+new Vector2(1.5f,4.3f),mitte+new Vector2(-1.4f,3.8f)};var radius=new[]{.83f,.34f,.34f};
   if(i==0)f.PlatzAnzeigen+=x=>{for(int j=0;j<3;j++)x.PlatzMerken(x.g.Szene(stellen[j]),radius[j],1.8f);};
   b.ort=mitte+new Vector2(0,8);b.route.Clear();b.planAb=0;nah[i]=99;n.Lauf(8,()=>{for(int j=0;j<3;j++)nah[i]=Min(nah[i],Vector2.Distance(b.ort,stellen[j])-radius[j]);return false;});ende[i]=Vector2.Distance(b.ort,f.p.ort);
  }
  m.Fall(nah[0]>.25f&&nah[1]<.25f&&ende[0]<4,"Das Tier läuft um Karren und Leute herum","kleinster Abstand "+nah[0].ToString("F2")+" m, ohne Hindernis "+nah[1].ToString("F2")+" m, am Ende "+ende[0].ToString("F1")+" m bei der Figur");
  {
   var n=WhNeu(3,Tierart.Baer);var f=n.f;var b=f.BegleiterKoerper;n.Lauf(3);var platz=b.ort;f.PlatzAnzeigen+=x=>x.PlatzMerken(x.g.Szene(platz),.34f,1.8f);n.Lauf(4);
   m.Fall(Vector2.Distance(b.ort,platz)>.6f,"Steht es jemandem im Weg, macht es Platz",Vector2.Distance(b.ort,platz).ToString("F2")+" m beiseite");
  }
  for(int gebiet=0;gebiet<2;gebiet++){
   var f=WhNeu(3,Tierart.Wolf).f;f.TiereSichern();var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));string text="";bool ok=false;
   try{
    var h=new Fahrt(0,0,gebiet,6088227,s);var n=new Kampfmessung(h);n.Frisch(2);n.Lauf(1);float dreh=0;for(int i=0;i<16;i++){float w=i*PI/8;var q=h.p.ort+Fahrt.Richtung(w)*3;if(h.g.Frei(q,.5f,h.Offen)&&h.g.Direkt(h.p.ort,q,.4f,h.Offen)){dreh=w;break;}}var z=n.Gegner(gebiet==1?3:2,3,ruhig:true);z.ort=z.heim=h.p.ort+Fahrt.Richtung(dreh)*3;int zone=z.zone;bool zu=!h.Offen&&h.g.Zu(zone);if(zu)z.zone=0;float vorher=h.WildtierGetan;n.Lauf(5,()=>{z.alarm=5;return false;});float schaden=z.max-z.hp;
    ok=h.g.id==gebiet&&h.BegleiterKoerper!=null&&schaden>0&&h.WildtierGetan>vorher;text="Tier da "+(h.BegleiterKoerper!=null)+", kampfbereit "+h.BegleiterKampfbereit+", Schaden "+schaden.ToString("F0")+", davon Tier "+(h.WildtierGetan-vorher).ToString("F0")+", Abschnitt "+zone+(zu?" verschlossen, Gegner zählt als Abschnitt 0":"")+", Abstand Tier zu Gegner "+(h.BegleiterKoerper==null?-1:Vector2.Distance(h.BegleiterKoerper.ort,z.ort)).ToString("F1")+" m, Sicht "+h.Sicht(h.p.ort,z.ort);
    h.s.ausruestungsRolle="krieger";h.Tick(Fahrt.Takt);ok&=h.BegleiterKoerper==null;text+=", beim Krieger dort "+(h.BegleiterKoerper!=null);
   }catch(Exception e){text=e.GetType().Name+" "+e.Message;}
   m.Fall(ok,"Der Gefährte kämpft auch in Gebiet "+gebiet,text);
  }
 }

 // ------------------------------------------------ Vergleich: gleicher Ablauf für jede Klasse, nur die Reichweite folgt der Grundform.
 // Fernkämpfer bleiben in der Leine des Gegners (13,3 m um sein Heim) und gehen zurück, wenn Ausweichen sie hinausträgt. Sonst heilt er.
 static bool WhFuehre(Kampfmessung n,bool gegenwehr){
  var f=n.f;int stil=KpStil(f.AktiveKampfklasse);bool nah=stil==2;Wache z=null;float d=99;
  foreach(var q in f.k.gegner)if(q.hp>0&&!q.ergeben&&!q.verschont){float l=Vector2.Distance(q.ort,f.p.ort);if(l<d){d=l;z=q;}}
  if(z==null)return false;
  bool sicht=f.Sicht(f.p.ort,z.ort);var zu=(z.ort-f.p.ort).normalized;var lauf=Vector2.zero;
  if(gegenwehr){
   if(f.k.zeichen.Exists(c=>c.Trifft(f.p.ort,.2f)&&c.dauer-c.zeit<.3f))f.Wirke(6,null,nah?new Vector2(-zu.y,zu.x):-zu,true);
   if(f.p.hp<f.fx.hp*.45f)f.Trank();if(f.p.hp<f.fx.hp*.7f)f.Wirke(4,null,null,true);
  }
  if(nah){if(d>z.r+1.6f)lauf=zu;}else if(d>8||!sicht||gegenwehr&&Vector2.Distance(f.p.ort,z.heim)>12)lauf=zu;else if(d<3.5f&&gegenwehr&&Vector2.Distance(f.p.ort-zu,z.heim)<11)lauf=-zu;
  if(sicht&&d<9)f.Wirke(3,z.ort,null,true,z.id);if(d<(stil==1?8:3.4f))f.Wirke(2,z.ort,null,true,z.id);if(d<5)f.Wirke(5,z.ort,null,true,z.id);
  f.Tick(Fahrt.Takt,lauf,false,sicht&&d<(nah?z.r+2:11),false,z.ort,z.id);f.ausgabe.Clear();return true;
 }
 struct WhWert {public float dps,tier,zeit,leben;public int tode,offen,traenke;public Rolle rolle;public string name,rest;}
 static WhWert WhMessen(int klasse,int weg,Tierart? art){
  var w=new WhWert{name=Klassentafel.Alle[klasse].Name+" "+Klassentafel.Name(klasse,weg)+(art==null?klasse==WhNr?" ohne Tier":"":" mit "+art)};
  Kampfmessung Neu(int lauf){var n=KpFertig(klasse,weg,10);if(art!=null)WhTier(n.f,art.Value,.8f);n.Frisch(KpStil(klasse));for(int i=0;i<lauf*37;i++)n.f.s.Wurf();n.f.p.klassenkraft=0;n.f.p.traenke=3;return n;}
  {
   var n=Neu(0);w.rolle=n.f.MeineRolle;bool nah=KpStil(klasse)==2;var z=n.Gegner(2,nah?2.2f:6,ruhig:true);var platz=z.ort;float summe=0;
   // Die Puppe bleibt stehen, sonst stoßen manche Klassen sie weg, bis sie heimkehrt und heilt.
   for(int t=0;t<3600;t++){z.alarm=5;z.starr=9;z.stoss=0;z.ort=platz;z.hp=z.max;WhFuehre(n,false);summe+=z.max-z.hp;}w.dps=summe/60/n.f.fx.kraft;w.tier=n.f.WildtierGetan/60/n.f.fx.kraft;
  }
  const int laeufe=6;
  for(int i=0;i<laeufe;i++){
   var n=Neu(i);var f=n.f;if(i%2==0){n.Gegner(0,7);n.Gegner(0,7.5f,richtung:.3f);n.Gegner(1,8,richtung:-.3f);}else n.Gegner(2,7,true);
   foreach(var q in f.k.gegner){q.hp=q.max*=5;q.kraft*=2;q.alarm=5;q.kennt=true;q.reizort=f.p.ort;}
   int t=0;float min=f.p.hp;for(;t<10800&&f.p.hp>0&&WhFuehre(n,true);t++)min=Min(min,f.p.hp);
   w.zeit+=t/60f/laeufe;w.leben+=Max(0,min)/f.fx.hp/laeufe;w.traenke+=3-f.p.traenke;if(f.p.hp<=0)w.tode++;else if(t>=10800){w.offen++;foreach(var q in f.k.gegner)if(q.hp>0)w.rest="Lauf "+i+" "+q.name+" "+(100*q.hp/q.max).ToString("F0")+" % Leben, "+Vector2.Distance(q.ort,f.p.ort).ToString("F0")+" m weg, heim "+Vector2.Distance(q.ort,q.heim).ToString("F0")+" m, Sicht "+f.Sicht(f.p.ort,q.ort)+", ergeben "+(q.ergeben||q.verschont);}
  }
  return w;
 }
 IEnumerator WhVergleich(Kampfmessung m){
  var fremd=new List<WhWert>();var eigen=new List<WhWert>();
  for(int k=0;k<Klassentafel.Anzahl;k++)if(Klassentafel.Alle[k].Fertig)for(int g=1;g<=3;g++){
   if(k==WhNr)foreach(var a in new Tierart?[]{Tierart.Baer,Tierart.Wolf,null})eigen.Add(WhMessen(k,g,a));else fremd.Add(WhMessen(k,g,null));yield return null;
  }
  foreach(var l in new[]{fremd,eigen})foreach(var w in l)Log("Wildhueterprobe | Vergleich | "+w.name+" ("+Rollenlehre.Name[(int)w.rolle]+") | "+w.dps.ToString("F2")+" × Kraft je s"+(w.tier>0?", davon Tier "+w.tier.ToString("F2"):"")+" | Kampf "+w.zeit.ToString("F0")+" s | tiefstes Leben "+(100*w.leben).ToString("F0")+" % | Tränke "+w.traenke+" | verloren "+w.tode+"/6, nach 3 min offen "+w.offen+(w.rest!=null?" ("+w.rest+")":""));
  float nah=0,tank=0;int nn=0,nt=0;foreach(var w in fremd){if(w.rolle==Rolle.Nah||w.rolle==Rolle.Fern||w.rolle==Rolle.Magie){nah+=w.dps;nn++;}if(w.rolle==Rolle.Tank){tank+=w.dps;nt++;}}nah/=nn;tank/=nt;
  WhWert baer=eigen[0],wolf=eigen[7],allein=eigen[8];
  m.Fall(wolf.dps>nah*.85f&&wolf.dps<nah*1.15f,"Wolf mit Tier liegt bei den anderen Schadensklassen",wolf.dps.ToString("F2")+" gegen Mittel "+nah.ToString("F2"));
  m.Fall(baer.dps>tank*.8f&&baer.dps<tank*1.2f,"Bär mit Tier liegt beim anderen Tank",baer.dps.ToString("F2")+" gegen "+tank.ToString("F2"));
  m.Fall(allein.dps<wolf.dps*.95f&&allein.dps>wolf.dps*.6f,"Ohne Tier schwächer, aber spielbar",allein.dps.ToString("F2")+" gegen "+wolf.dps.ToString("F2"));
  int tode=0,fremdtode=0;foreach(var w in eigen)tode+=w.tode+w.offen;foreach(var w in fremd)fremdtode+=w.tode+w.offen;m.Fall(tode<=1,"Der Wildhüter übersteht den Alltag allein","verloren oder offen "+tode+" von 54, andere Klassen "+fremdtode+" von "+6*fremd.Count);
 }
}
}
