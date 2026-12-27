using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Muehlenprobe (Z66): Zugang, Wege, Zwischenstand, die drei Lagen, ganze Läufe mit und ohne Tank und Heiler, Beute, Laden und Bilder.
public partial class Ablauf {
 IEnumerator Muehlenprobe(){
  Bereit();if(Flag("--quote")){yield return Muehlenquote();Application.Quit(0);yield break;}
  var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  if(!Flag("--nurbilder")){
   MpWege(m);yield return null;MpLauf(m);MpHorn(m);MpRad(m);MpWasser(m);MpBeute(m);MpFolgen(m);MpNiederlage(m);yield return null;
   if(Flag("--nurregeln")){Log("Muehlenprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);yield break;}
   yield return MqPruefung(m);
   int ohneTank=0,ohneHeiler=0,allein=0;string t1="",t2="",t3="";
   for(int i=0;i<3;i++){
    var a=MpKampf(0,2,"ohneTank",21+i);if(a.verloren)ohneTank++;t1+=" | "+a.text;yield return null;
    a=MpKampf(0,2,"ohneHeiler",31+i);if(a.verloren)ohneHeiler++;t2+=" | "+a.text;yield return null;
    a=MpKampf(0,2,"allein",41+i);if(a.verloren)allein++;t3+=" | "+a.text;yield return null;
   }
   m.Fall(ohneTank==3,"Gegenprobe: der Mühlwächter besiegt eine Gruppe ohne Tank",t1);m.Fall(ohneHeiler==3,"Gegenprobe: der Mühlwächter besiegt eine Gruppe ohne Heiler",t2);m.Fall(allein==3,"Gegenprobe: allein ist der Mühlwächter zu stark",t3);
   // Nur Auskunft: Die höheren Grade sind für bessere Ausrüstung gedacht als die der Probe.
   for(int i=1;i<3;i++){var a=MpKampf(0,1,"voll",60+i,i);Log("Muehlenprobe | Auskunft | "+Fahrt.MuehlenGrad[i]+", Spielfigur Heiler | "+a.text);yield return null;}
   {var a=MpKampf(0,2,"ohneSchaden",51);m.Fall(!a.sieg,"Gegenprobe: ohne Schadensrollen fällt der Mühlwächter nicht",a.text);}
  }
  yield return MpBilder(m);
  ZumTitel();Log("Muehlenprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt MpDrin(int klasse,int weise,string art="voll",int grad=0,int tag=0){
  var f=KpFertig(klasse,weise,mqStufe).f;MqZeug(f);f.s.gruppe.Clear();
  if(art=="ohneTank")RpGruppe(f,2,4,5,6);else if(art=="ohneHeiler")RpGruppe(f,0,4,5,6);else if(art=="ohneSchaden")RpGruppe(f,0,1,2,3);else if(art=="voll")f.GruppeFuellen();
  if(art=="ohneTank"||art=="ohneHeiler"){f.s.gruppe.RemoveAt(3);RpGruppe(f,7);}
  f.k.gegner.Clear();f.k.gefahr=0;f.k.zeit=tag*TalfaunaTal.TagLaenge;if(!f.MuehleBetreten(grad,true))throw new System.IO.InvalidDataException("Mühle nicht betreten");f.ausgabe.Clear();return f;
 }
 // Flutfüllung über den Freiraum, 25 cm Raster: unabhängig von der Wegsuche des Spiels.
 static HashSet<Vector2Int> MpErreichbar(Gebiet g,Vector2 von,bool offen){
  var da=new HashSet<Vector2Int>();var q=new Queue<Vector2Int>();var a=Vector2Int.RoundToInt(von*4);da.Add(a);q.Enqueue(a);
  while(q.Count>0){var c=q.Dequeue();foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right}){var n=c+d;if(da.Contains(n)||!g.Frei((Vector2)n/4,.35f,offen))continue;da.Add(n);q.Enqueue(n);}}
  return da;
 }
 static bool MpNah(HashSet<Vector2Int> da,Vector2 p,float r){foreach(var c in da)if(Vector2.Distance((Vector2)c/4,p)<r)return true;return false;}
 static void MpWege(Kampfmessung m){
  var f=KpFertig(0,1).f;KpHeim(f);var o=f.MuehlenEingang(out var blick);var steh=o+blick*2.2f;var weg=new List<Vector2>();
  bool frei=f.g.Frei(steh,.35f,false);f.p.ort=steh;bool text=f.MuehleEingangText(out string t);f.ausgabe.Clear();bool auf=f.Interaktion()&&f.ausgabe.Exists(a=>a.art=="menu"&&a.text=="muehle");f.p.ort=steh+blick*6;bool fern=!f.MuehleEingangText(out _);
  m.Fall(frei&&text&&auf&&fern,"Der Eingang im Glockenbruch ist begehbar und öffnet die Tafel","Portal "+o+", "+t+", weiter weg kein Hinweis "+fern);
  f=MpDrin(0,1);var g=f.g;var zu=MpErreichbar(g,g.altar.P,false);var offen=MpErreichbar(g,g.altar.P,true);string fehlt="";
  foreach(int i in new[]{0,1,2,4,6,7})if(!MpNah(zu,g.shrines[i].P,2.4f))fehlt+=g.shrines[i].name+" ";foreach(int i in new[]{3,5})if(!MpNah(offen,g.shrines[i].P,2.4f))fehlt+=g.shrines[i].name+" ";
  int tasche=0;for(int x=-80;x<=64;x++)for(int y=-268;y<=136;y++)if(g.Frei(new Vector2(x,y)/4,.35f,true)&&!offen.Contains(new Vector2Int(x,y)))tasche++;if(tasche>0)fehlt+=tasche+" eingeschlossene Punkte ";
  bool dicht=!MpNah(zu,g.zones[5].P,8),durch=MpNah(offen,g.zones[5].P,1);foreach(var q in f.k.gegner)if(!g.Frei(q.ort,q.r,true))fehlt+=q.name+" steht im Fels ";
  m.Fall(fehlt==""&&dicht&&durch,"Alle Stellen sind erreichbar, der Mahlsaal erst mit offenem Wehr","unerreichbar: "+(fehlt==""?"nichts":fehlt)+", Saal vorher zu "+dicht+", nachher offen "+durch+", Fläche "+zu.Count/16+"/"+offen.Count/16+" m²");
  // Jede freie Blicklinie zwischen Räumen muss auch gezeichnet werden; verdeckte Räume sollen wirklich entfallen.
  var punkte=new List<Vector2>();for(int x=-10;x<=8;x++)for(int y=-34;y<=17;y++){var q=new Vector2(x*2+.3f,y*2+.3f);if(g.Frei(q,.02f,true))punkte.Add(q);}
  int blicke=0,luecken=0,entfaellt=0,paare=0;string wo="";foreach(var a in punkte)foreach(var b in punkte){
   int ra=Muehlensicht.Raum(a.y),rb=Muehlensicht.Raum(b.y);if(Abs(ra-rb)<2)continue;paare++;bool da=Muehlensicht.Sichtbar(a,rb);if(!da)entfaellt++;if(!g.Direkt(a,b,.02f,true))continue;blicke++;if(!da){luecken++;if(wo=="")wo=a+" nach "+b;}}
  m.Fall(punkte.Count>100&&luecken==0&&entfaellt>paare/3,"Verdeckte Räume entfallen, keine freie Blicklinie geht verloren","Punkte "+punkte.Count+", freie Linien "+blicke+", Lücken "+luecken+" "+wo+", entfallen "+entfaellt+" von "+paare);
  var h=MpDrin(0,1,"voll",0,5);var flut=MpErreichbar(h.g,h.g.altar.P,false);bool stollen=!h.g.Frei(new Vector2(0,17),.35f,false),vor=MpNah(flut,h.g.zones[1].P,1);
  m.Fall(h.g.hochwasser&&!g.hochwasser&&stollen&&vor,"Bei Hochwasser ist der Hauptstollen zu und der Seitenstollen führt zum Vorposten","Hochwasser "+h.g.hochwasser+", Hauptstollen gesperrt "+stollen+", Vorposten erreichbar "+vor);
 }
 static void MpLauf(Kampfmessung m){
  var f=KpFertig(0,1).f;f.GruppeFuellen();f.k.gefahr=0;f.p.ort+=new Vector2(1.2f,.4f);f.p.ort=f.g.Nahe(f.p.ort,.35f,false,f.g.altar.P);var ort=f.p.ort;int wild=f.k.gegner.Count;f.k.gegner.Clear();float zeit=f.k.zeit;f.k.tot[0]=true;
  bool rein=f.MuehleBetreten(0,false);var lauf=f.k;int neun=f.k.gegner.Count;bool eigen=f.g.id==3&&!f.k.tot[0]&&f.s.reisen.Count>=2;f.k.gegner[0].hp=0;f.k.muehle.wehr=.4f;bool raus=f.MuehleVerlassen();bool zurueck=f.g.id==2&&Vector2.Distance(f.p.ort,ort)<.5f&&f.k.tot[0]&&Abs(f.k.zeit-zeit)<.1f;
  f.MuehleBetreten(0,false);bool weiter=f.k==lauf&&f.k.gegner[0].hp<=0&&f.k.muehle.wehr>.39f;f.MuehleVerlassen();f.MuehleBetreten(1,false);bool frisch=f.k!=lauf&&f.k.gegner[0].hp>0&&f.k.muehle.grad==1;
  m.Fall(rein&&eigen&&raus&&zurueck,"Die Mühle hat einen eigenen Zwischenstand, der Glockenbruch bleibt unberührt","Gegner "+neun+", zurück am selben Platz "+zurueck);
  m.Fall(weiter&&frisch,"Ein Lauf geht weiter, ein anderer Grad beginnt neu","fortgesetzt "+weiter+", neu "+frisch);
  float l0=lauf.gegner.Find(q=>q.k==11).max,w0=lauf.gegner.Find(q=>q.k==11).wucht;var b=f.k.gegner.Find(q=>q.k==11);f.MuehleVerlassen();f.MuehleBetreten(2,true);var c=f.k.gegner.Find(q=>q.k==11);
  m.Fall(b.max>l0*1.3f&&c.max>b.max*1.1f&&c.wucht>b.wucht&&b.wucht>w0,"Heroisch und Herausforderung sind messbar schwerer","Leben "+l0+" / "+b.max+" / "+c.max+", Wucht "+w0.ToString("F1")+" / "+b.wucht.ToString("F1")+" / "+c.wucht.ToString("F1"));
  f.k.muehle.keil=true;f.k.muehle.wasser=.5f;var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(s,0);var g=new Fahrt(0,0,3,6088227,s);RpT(g,30);
  m.Fall(g.g.Muehle&&g.k.muehle.keil&&g.k.muehle.grad==2&&g.k.gegner.Count==neun&&g.k.gegner.Exists(q=>q.horn),"Ein Stand in der Mühle lädt mit Grad, Keil und Gegnern","Gebiet "+g.g.id+", Grad "+g.k.muehle.grad+", Gegner "+g.k.gegner.Count);
 }
 static void MpHorn(Kampfmessung m){
  string text="";bool gut=true;foreach(bool stoert in new[]{true,false}){
   var f=MpDrin(0,2,"voll");f.p.ort=new Vector2(4,3);f.GruppeSammeln(true);int vor=f.k.gegner.Count;var h=f.k.gegner.Find(q=>q.horn);h.hp=h.max=1e6f;f.s.gruppeRuht=true;int bricht=0;
   for(int t=0;t<1500;t++){foreach(var q in f.k.gegner)if(q.hp>0&&q.zone==1&&!q.ruf){q.alarm=6;q.kennt=true;q.reizort=f.p.ort;}f.p.hp=f.fx.hp;foreach(var c in f.s.gruppe)c.hp=c.max;f.p.rollencd[0]=0;f.p.fokus=f.fx.fokus;if(stoert&&h.brechbar&&h.gesang<2.6f&&f.RolleWirken(0,h.id,true))bricht++;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}
   int dazu=f.k.gegner.FindAll(q=>q.ruf&&q.gruppe>0).Count;gut&=stoert?bricht>0&&!f.k.muehle.alarm&&dazu==0:f.k.muehle.alarm&&dazu==3;text+=(stoert?"unterbrochen "+bricht+"×: ":"; ungestört: ")+"Alarm "+f.k.muehle.alarm+", Verstärkung "+dazu;
  }
  m.Fall(gut,"Das Horn ruft genau einmal drei Helfer, eine Unterbrechung verhindert es",text);
 }
 static void MpRad(Kampfmessung m){
  var f=MpDrin(0,2);f.k.gegner.ForEach(q=>q.hp=0);f.p.ort=Muehlenwelt.Wehrrad+new Vector2(1.2f,0);f.GruppeSammeln(true);void Halt(int t,Action a=null)=>RpT(f,t,()=>{f.p.hp=f.fx.hp;foreach(var c in f.s.gruppe)c.hp=c.max;a?.Invoke();});
  bool hand=f.Interaktion(4);Halt(300);float gehalten=f.k.muehle.wehr;f.p.ort=Muehlenwelt.Wehrrad+new Vector2(5,0);Halt(300);float sinkt=f.k.muehle.wehr;
  f.p.ort=Muehlenwelt.Wehrrad+new Vector2(1.2f,0);f.Interaktion(4);f.Interaktion(4);int wer=f.radWer;f.p.ort+=new Vector2(4,0);Halt(1200);bool offen=f.k.muehle.offen;int wellen=f.k.gegner.FindAll(q=>q.ruf).Count;
  m.Fall(hand&&gehalten>.22f&&gehalten<.28f&&sinkt<gehalten-.05f,"Das Wehr steigt nur, solange jemand das Rad hält","nach 5 s "+gehalten.ToString("F2")+", 5 s losgelassen "+sinkt.ToString("F2"));
  m.Fall(wer>0&&offen&&wellen==6,"Ein Gefährte löst ab und hebt das Wehr, dabei kommen drei Wellen","Platz "+wer+", offen "+offen+", Angreifer "+wellen);
  f=MpDrin(0,2,"allein");var elite=f.k.gegner.Find(q=>q.elite&&q.zone==2);f.k.gegner.ForEach(q=>{if(q!=elite)q.hp=0;});f.p.ort=Muehlenwelt.Keilkiste+new Vector2(0,1.2f);f.s.splitter=20;f.k.gefahr=0;f.Interaktion(6);bool frueh=f.k.muehle.keil;elite.hp=0;f.s.splitter=3;f.Interaktion(6);bool arm=f.k.muehle.keil;f.s.splitter=20;f.Interaktion(6);
  for(int t=0;t<1260;t++){f.p.hp=f.fx.hp;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}
  m.Fall(!frueh&&!arm&&f.k.muehle.keil&&f.s.splitter==12&&f.k.muehle.offen,"Der Keil ersetzt das Halten und kostet 8 Splitter","mit Radwächter "+frueh+", ohne Splitter "+arm+", danach offen "+f.k.muehle.offen+", Rest "+f.s.splitter);
 }
 static void MpWasser(Kampfmessung m){
  var f=MpDrin(0,2);f.k.muehle.offen=true;var w=f.k.gegner.Find(q=>q.Boss==2);f.k.gegner.ForEach(q=>{if(q!=w)q.hp=0;});f.p.ort=new Vector2(10.4f,-51.4f);f.GruppeSammeln(true);f.s.gruppeRuht=true;
  void Halt(int t)=>RpT(f,t,()=>{f.p.hp=f.fx.hp;w.starr=w.warten=9;w.alarm=6;w.kennt=true;foreach(var c in f.s.gruppe)c.hp=c.max;});
  float Schlag(){float sum=0;for(int i=0;i<200;i++){float v=w.hp=w.max;f.Treffer(w,1,0);sum+=v-w.hp;}return sum/200;}
  Halt(60);float frei=Schlag();Halt(1750);bool hoch=f.k.muehle.geflutet;float nass=Schlag();float vor=0;f.s.gruppe[0].hueter=0;f.s.gruppe[0].hp=f.s.gruppe[0].max;for(int t=0;t<150;t++){w.starr=w.warten=9;w.alarm=6;f.p.hp=f.fx.hp;f.Tick(Fahrt.Takt);f.ausgabe.Clear();vor=Max(vor,f.s.gruppe[0].max-f.s.gruppe[0].hp);}
  bool hebel=f.radNr==1||f.Interaktion(5);Halt(300);bool tief=!f.k.muehle.geflutet;
  m.Fall(hoch&&nass<frei*.35f&&vor>0&&hebel&&tief,"Hochstehendes Wasser schützt den Wächter, der Stauhebel nimmt ihm den Schutz","Schaden "+frei.ToString("F0")+" gegen "+nass.ToString("F0")+", Flutschaden "+vor.ToString("F0")+", danach frei "+tief);
 }
 static void MpBeute(Kampfmessung m){
  var f=MpDrin(0,2);int Lauf(){return LaufIn(f);}int LaufIn(Fahrt f){f.k.muehle.offen=true;f.k.gegner.ForEach(q=>{if(q.Boss!=2)q.hp=0;});var w=f.k.gegner.Find(q=>q.Boss==2);f.p.ort=Muehlenwelt.Truhe+new Vector2(0,1.8f);bool zu=!f.Interaktion(3)||!f.k.muehle.truhe;w.hp=1;f.Treffer(w,1,0);f.k.gefahr=0;f.k.finale=0;int vor=f.k.beute.Count;f.Interaktion(3);int n=f.k.beute.Count-vor;f.Interaktion(3);return zu&&f.k.gewonnen&&f.k.beute.Count-vor==n?n:-9;}
  int perlen0=f.s.vorrat[3];int ep0=f.s.level*100000+f.s.xp;int eins=Lauf();int ep1=f.s.level*100000+f.s.xp;bool erste=f.MuehlenErinnerung(0)!=null&&f.MuehlenErinnerung(1)==null;bool heim=f.MuehleVerlassen();f.MuehleBetreten(0,false);bool neu=!f.k.gewonnen;int epv=f.s.level*100000+f.s.xp;int zwei=Lauf();int ep2=f.s.level*100000+f.s.xp-epv;f.MuehleVerlassen();f.k.zeit+=TalfaunaTal.TagLaenge;f.k.gefahr=0;f.MuehleBetreten(1,false);int drei=Lauf();int perlen=f.s.vorrat[3]-perlen0;var st=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));
  m.Fall(erste&&perlen==5&&f.s.muehlenErinnerungen==3&&st.muehlenErinnerungen==3,"Die Truhe gibt je Grad einmal eine Erinnerung und je Spieltag seltene Gischtperlen","Perlen "+perlen+", Erinnerungen "+f.s.muehlenErinnerungen+", nach dem Laden "+st.muehlenErinnerungen);
  var h=MpDrin(0,2);h.s.level=20;h.s.flutstahl=0;h.k.beute.Clear();int oben=LaufIn(h);var hoch=h.k.beute.FindAll(q=>q.teil.gehoben>0);
  m.Fall(ep1>ep0&&ep2>0&&hoch.Count==1&&oben==2&&h.s.flutstahl==Spirale.VerliesStahl[0],"Der Sieg gibt Erfahrung, auf Stufe 20 dazu Flutstahl und ein Stück mit Vorsprung","EP erster Sieg "+(ep1-ep0)+", zweiter "+ep2+", Stücke mit Vorsprung "+hoch.Count+" von "+oben+", Flutstahl "+h.s.flutstahl);
  m.Fall(eins==2&&zwei==0&&drei==3&&heim&&neu&&f.s.muehlenSiege[0]==2&&f.s.muehlenSiege[1]==1&&f.s.muellerDaheim,"Volle Beute gibt es einmal je Spieltag, heroisch mehr","Funde "+eins+", am selben Tag "+zwei+", nächster Tag heroisch "+drei);
 }
 // Fällt die ganze Gruppe, beginnt der Bosskampf neu; der Fortschritt bleibt, niemand landet im Wasser.
 void MpFolgen(Kampfmessung m){
  var f=new Fahrt(0,0,2,6088227);var ruhig=new Vector4(0,16,0,1);f.DorfWetter=()=>ruhig;f.s.muellerDaheim=true;f.s.muehlenErinnerungen=7;
  f.MuehlenfolgenTick(9);bool vorher=f.MuellerArbeitet;f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);bool markt=f.WirtschaftAktivieren();f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>ruhig;
  for(int i=0;i<1500&&f.Dorfkette==null;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(.1f);f.ausgabe.Clear();}if(f.Dorfkette==null){m.Fall(false,"Müller Odo arbeitet in der Dorfmühle","keine Dorfkette, Markt "+markt);return;}
  f.KetteFern=true;for(float t=0;t<TalfaunaTal.TagLaenge;t+=.5f)f.KetteFernlauf(.5f,ruhig);
  int Erz()=>f.Wirtschaft.buch.Bestand(KettenRegel.Schmiedehof,"glockenerz");for(int i=0;i<3;i++)f.MuehlenfolgenTick(9);int erz=Erz();bool odo=f.KetteFachkraft("dorf.muehle")?.name=="Müller Odo";
  f.KetteSichern();var y=new Fahrt(0,0,2,6088227,JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));y.KetteFern=true;int vor=y.Wirtschaft.buch.Bestand(KettenRegel.Schmiedehof,"glockenerz");y.MuehlenfolgenTick(9);bool einmal=y.MuellerArbeitet&&y.Wirtschaft.buch.Bestand(KettenRegel.Schmiedehof,"glockenerz")==vor;
  m.Fall(!vorher&&odo&&erz==5&&einmal,"Müller Odo arbeitet in der Dorfmühle, Glockenerz kommt je Grad einmal an","Odo angestellt "+odo+" (vor dem ersten Dorftag "+vorher+"), Glockenerz "+erz+", nach dem Laden nichts doppelt "+einmal+", "+f.Wirtschaft.buch.Bilanz());
 }
 static void MpNiederlage(Kampfmessung m){
  var f=MpDrin(0,2,"voll",0,5);f.k.muehle.offen=true;f.k.gegner.ForEach(q=>{if(q.Boss!=2)q.hp=0;});var w=f.k.gegner.Find(q=>q.Boss==2);f.p.ort=new Vector2(0,-50);f.GruppeSammeln(true);RpT(f,120);w.hp=w.max*.4f;f.k.muehle.wasser=1;RpT(f,30);bool hoch=f.k.muehle.geflutet;
  foreach(var c in f.s.gruppe)c.hp=0;f.p.hueter=0;f.p.schild=0;f.p.hp=1;f.Leiden(9e5f,w);bool tot=f.p.hp<=0&&!f.Liegend;int zahl=f.s.tode;f.Zurueck();bool vorn=Vector2.Distance(f.p.ort,f.g.altar.P)<4&&f.g.Frei(f.p.ort,.35f,f.Offen);RpT(f,1500);
  bool steht=f.p.hp>0&&f.s.gruppe.TrueForAll(c=>c.hp>0),neu=w.hp>=w.max*.99f&&!f.k.muehle.geflutet&&f.k.muehle.wasser<.01f,bleibt=f.k.muehle.offen&&!f.k.gegner.Exists(q=>q.hp>0&&q.Boss!=2&&!q.ruf);var weg=new List<Vector2>();f.g.suche.Finde(f.p.ort,new Vector2(0,-43),f.Offen,weg);bool hin=weg.Count>0&&Vector2.Distance(weg[weg.Count-1],new Vector2(0,-43))<1;
  m.Fall(hoch&&tot&&vorn&&steht&&neu&&bleibt&&hin,"Nach der Niederlage: Stollenmund, Besiegte bleiben besiegt, Wächter beginnt neu, Rückweg trotz Hochwasser frei","am Eingang "+vorn+", Gruppe steht "+steht+", Wächter "+RoundToInt(100*w.hp/w.max)+" %, Fortschritt "+bleibt+", Weg "+hin+", Niederlagen "+zahl);
 }
 // Ganzer Lauf: jede Lage wird zu Fuß erreicht, gekämpft wird wie in der Rollenkampfprobe.
 static RpErgebnis MpKampf(int klasse,int weise,string art,int saat,int grad=0){
  var f=MpDrin(klasse,weise,art,grad);foreach(var c in f.s.gruppe)c.los=(uint)(saat*7919+c.platz*131);foreach(var q in f.k.gegner)q.los=(uint)(saat*97+q.id);bool ganz=art=="voll";
  if(!ganz){f.k.muehle.offen=true;f.g.suche.Erneuern();f.k.gegner.ForEach(q=>{if(q.Boss!=2)q.hp=0;});f.p.ort=new Vector2(0,-43);f.GruppeSammeln(true);}
  mqBlick?.Invoke(f,false);bool amBoss=false;rpSpur="";f.p.traenke=3;int t=0;string lagen="";bool vor=false,rad=false;var weg=new List<Vector2>();int ziele=0,flut=0;float ruht=0;bool gibtauf=false;bool war=false;
  for(;t<54000;t++){
   var z=f.k.muehle;if(f.k.gewonnen||f.p.hp<=0&&!f.Liegend)break;
   // Zieht sich der Rest aus dem Saal zurück, steht der Wächter wieder bei voller Kraft: Der Versuch ist gescheitert.
   if(z.offen&&f.k.gefahr<=0&&f.s.gruppe.Exists(c=>c.hp<=0)&&(ruht+=Fahrt.Takt)>60){gibtauf=true;break;}
   if(!amBoss&&f.k.gegner.Exists(q=>q.Boss==2&&q.alarm>0)){amBoss=true;mqBlick?.Invoke(f,true);}
   if(z.geflutet&&!war)flut++;war=z.geflutet;
   if(!vor&&!f.k.gegner.Exists(q=>q.hp>0&&q.zone==1)){vor=true;lagen+="Vorposten "+t/60+" s, Alarm "+z.alarm+"; ";}
   if(!rad&&z.offen){rad=true;lagen+="Rad "+t/60+" s; ";}
   if(f.p.hp<=0){RpSpieler(f);continue;}
   // Zwischen den Kämpfen: ausruhen, dann zum nächsten Ziel gehen.
   bool ruhe=f.k.gefahr<=0,matt=f.p.hp<f.fx.hp*.8f||f.s.gruppe.Exists(c=>c.hp<c.max*.8f);
   if(ruhe){f.p.traenke=Max(f.p.traenke,2);f.p.hp=Min(f.fx.hp,f.p.hp+f.fx.hp*.03f*Fahrt.Takt);
    if(ganz&&f.s.gruppe.Exists(c=>c.hp<=0)&&f.p.rettet<0)f.RolleWirken(3);
    if(matt){f.Tick(Fahrt.Takt);RpMerken(f);continue;}
    // Ein Gegner auf dem Heimweg versperrt den Weg: angreifen, statt bis zum Ende der Probe gegeneinander zu schieben (Fund von flutrufer).
    if(f.radNr<0&&f.k.gegner.Exists(q=>q.hp>0&&q.zone<3&&!q.ergeben&&!q.verschont&&Vector2.Distance(q.ort,f.p.ort)<2&&f.Sicht(f.p.ort,q.ort))){RpSpieler(f);continue;}
    if(!z.offen&&!f.k.gegner.Exists(q=>q.hp>0&&q.zone<3&&!q.ruf)&&Vector2.Distance(f.p.ort,Muehlenwelt.Wehrrad)<1.8f&&f.radNr<0){f.Interaktion(4);f.Interaktion(4);}
    Vector2 ziel=f.k.gegner.Find(q=>q.hp>0&&q.zone==1)?.ort??f.k.gegner.Find(q=>q.hp>0&&q.zone==2&&!q.ruf)?.ort??(z.offen?new Vector2(0,-50):Muehlenwelt.Wehrrad+new Vector2(1.3f,0));
    if(f.radNr>=0||!MpGehe(f,ziel,weg,ref ziele)){f.Tick(Fahrt.Takt);RpMerken(f);}continue;}
   RpSpieler(f);
  }
  var b=f.p.hp<=0&&f.LetzterKampf!=null?f.LetzterKampf:f.Bericht;int ge=0;for(int i=0;i<5;i++)ge+=b.gefallen[i];var w=f.k.gegner.Find(q=>q.Boss==2);
  Log("Verlauf Mühle "+art+" "+saat+rpSpur);
  return new RpErgebnis{zeit=t/60f,rest=w.hp/w.max,sieg=f.k.gewonnen,verloren=gibtauf||f.p.hp<=0&&!f.Liegend,text=(f.k.gewonnen?"Sieg":f.p.hp<=0&&!f.Liegend?"Niederlage":gibtauf?"Rückzug mit Gefallenen":"kein Ende")+" nach "+t/60+" s, "+lagen+"Bosskampf "+RoundToInt(b.dauer)+" s, Fluten "+flut+", Gefallene "+ge+", Wächter "+RoundToInt(100*w.hp/w.max)+" %"+(f.k.gewonnen?"":", steht bei "+f.p.ort+", Gefahr "+f.k.gefahr.ToString("F1")+", Gegner "+f.k.gegner.FindAll(q=>q.hp>0&&q.alarm>0).Count)};
 }
 static bool MpGehe(Fahrt f,Vector2 ziel,List<Vector2> weg,ref int takt){
  if(takt--<=0||weg.Count==0){takt=60;f.g.suche.Finde(f.p.ort,ziel,f.Offen,weg);}
  while(weg.Count>0&&Vector2.Distance(weg[0],f.p.ort)<.5f)weg.RemoveAt(0);if(weg.Count==0)return false;
  f.Tick(Fahrt.Takt,(weg[0]-f.p.ort).normalized);RpMerken(f);return true;
 }
  long MpDreiecke(){long n=0;foreach(var (netze,_) in muehlenraum)foreach(var r in netze)if(r.enabled&&r.gameObject.activeInHierarchy&&r.TryGetComponent<MeshFilter>(out var q)&&q.sharedMesh!=null)n+=q.sharedMesh.GetIndexCount(0)/3;return n;}
 IEnumerator MpBilder(Kampfmessung m){
  var n=KpFertig(0,1,9);var f=n.f;Einschiffen(f);yield return null;KpHeim(f);f.GruppeFuellen();var o=f.MuehlenEingang(out var blick);f.p.ort=o+blick*3.4f;f.p.winkel=Fahrt.Winkel(-blick);f.GruppeSammeln(true);StartKamera();
  IEnumerator Lauf(int t){for(int i=0;i<t;i++){f.p.hp=Max(f.p.hp,f.fx.hp*.7f);foreach(var c in f.s.gruppe)c.hp=Max(c.hp,c.max*.7f);Bildgang(Fahrt.Takt);if(i%8==0)yield return null;}}
  yield return Lauf(40);Foto("EingangSpiel",1440,900);RpNah("Eingang",o+blick*1.5f,new Vector3(blick.x*7+blick.y*3,3,-blick.y*7+blick.x*3),1.4f);
  Fenster("muehle");for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("Tafel",1440,900);Fenster("");
  f.MuehleBetreten(0,true);Einschiffen(f);yield return null;yield return Lauf(40);Foto("Stollenmund",1440,900);RpNah("Ausgang",new Vector2(0,33),new Vector3(2.6f,1.7f,8.2f),1.2f);RpNah("AusgangSeite",new Vector2(.4f,32.4f),new Vector3(-4.4f,1.9f,3.4f),1.1f);
  Fenster("karte");for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("Karte",1440,900);Fenster("");
  IEnumerator Ort(string name,Vector2 p,float winkel,int t=30){f.k.gegner.ForEach(q=>{q.alarm=0;});f.p.ort=f.g.Nahe(p,.35f,true,p);f.p.winkel=winkel;f.GruppeSammeln(true);StartKamera();yield return Lauf(t);Foto(name,1440,900);Log("Mühlensicht "+name+": "+muehlenVerdeckt+" von "+muehlenraum.Count+" Bauteilen verdeckt, Dreiecke "+MpDreiecke());}
  yield return Ort("Hauptstollen",new Vector2(0,21),PI);yield return Ort("Seitenstollen",new Vector2(-16.5f,20),PI);yield return Ort("Vorposten",new Vector2(0,11.5f),PI,120);RpNah("WandVorposten",new Vector2(-12,-.5f),new Vector3(5,1.8f,-2.5f),1.3f);RpNah("Kistenplatz",new Vector2(-10.8f,-3.4f),new Vector3(2.6f,1.7f,-2.4f),.6f);
  f.k.gegner.ForEach(q=>{if(q.zone!=5)q.hp=0;});yield return Ort("Radkammer",new Vector2(3,-13),PI);f.p.ort=Muehlenwelt.Wehrrad+new Vector2(1.2f,.3f);f.Interaktion(4);yield return Lauf(260);Foto("RadHalten",1440,900);RpNah("RadNah",new Vector2(-9.5f,-20),new Vector3(6,3,5),1.4f);
  f.k.muehle.keil=true;yield return Lauf(200);f.k.muehle.offen=true;f.k.gegner.ForEach(q=>{if(q.zone!=5)q.hp=0;});yield return Ort("Wehrtor",new Vector2(0,-27),PI,90);
  yield return Ort("Mahlsaal",new Vector2(0,-42.5f),PI);var w=f.k.gegner.Find(q=>q.Boss==2);w.hp=w.max*=20;int bild=0;for(int i=0;i<1500;i++){f.p.hp=Max(f.p.hp,f.fx.hp*.6f);foreach(var c in f.s.gruppe)c.hp=Max(c.hp,c.max*.6f);w.alarm=6;w.kennt=true;f.k.muehle.wasser=Max(f.k.muehle.wasser,i>700?.99f:0);Bildgang(Fahrt.Takt);if(i%8==0)yield return null;if(i==200||i==640||i==900)Foto("Wächter"+ ++bild,1440,900);if(i==900)RpNah("WächterNah",w.ort,new Vector3(6,4,8),1.8f);}
  w.hp=1;f.Treffer(w,1,0);yield return Lauf(420);Foto("Sieg",1440,900);Fenster("");f.k.finale=0;yield return Ort("Truhe",Muehlenwelt.Truhe+new Vector2(.4f,2.3f),PI);RpNah("Mahlwerk",new Vector2(0,-64.6f),new Vector3(1.2f,2.4f,-4.6f),.7f);RpNah("TruheZu",Muehlenwelt.Truhe,new Vector3(1.1f,1.5f,-2.1f),.45f);RpNah("StauhebelNah",Muehlenwelt.Stauhebel,new Vector3(-2.6f,1.9f,-2.6f),.8f);RpNah("WandMahlsaal",new Vector2(-15,-50),new Vector3(6,1.9f,-3),1.4f);f.Interaktion(3);yield return Lauf(90);RpNah("TruheAuf",Muehlenwelt.Truhe,new Vector3(1.1f,1.7f,-2.1f),.5f);Foto("TruheOffen",1440,900);
  f.s.uebersicht=true;yield return Ort("Übersicht",new Vector2(0,4),PI,40);f.s.uebersicht=false;
  f.k.gefahr=0;f.MuehleVerlassen();Einschiffen(f);yield return null;f.p.ort=f.g.Nahe(f.MuehlenEingang(out blick)+blick*5,.35f,true,f.p.ort);f.p.winkel=Fahrt.Winkel(-blick);f.GruppeSammeln(true);StartKamera();yield return Lauf(60);int roh=Muehlenwelt.Rohdaten;m.Fall(roh==0&&muehlenraum.Count==0,"Nach dem Verlassen ist die Mühle freigegeben","Rohdaten "+roh+" Byte");Foto("Heimkehr",1440,900);RpNah("Müller",f.MuellerOrt(out _),new Vector3(blick.x*4,1.6f,-blick.y*4));
  f.k.zeit=5*TalfaunaTal.TagLaenge;f.MuehleBetreten(0,true);Einschiffen(f);yield return Ort("Hochwasser",new Vector2(0,25.5f),PI);
  m.Fall(f.g.hochwasser&&muehltor==null,"Bilder der Mühle erstellt","Hochwasser "+f.g.hochwasser);
 }
}
}
