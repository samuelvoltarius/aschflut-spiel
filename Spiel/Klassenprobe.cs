using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Klassenprobe (Z61): Lernweg jeder Klasse in echten Kämpfen, beide Spielweisen, Talente auf Probe, Belegungen,
// Laden beschädigter und offener Angaben sowie der Gegenfall "Fertigkeit nach Umschulung ohne Voraussetzung".
public partial class Ablauf {
 // Klassennummer und Grundform der Waffe aus der Klassentafel; freigehaltene Plätze werden übersprungen.
 static readonly string[] KpRollen=Array.ConvertAll(Klassentafel.Alle,a=>a.Kennung);
 static int KpStil(int klasse)=>Klassentafel.Alle[klasse].Stil;
 IEnumerator Klassenprobe(){
  Bereit();var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  KpTafel(m);
  for(int k=0;k<Klassentafel.Anzahl;k++)if(Klassentafel.Alle[k].Fertig){KpLernweg(m,k);yield return null;}
  for(int k=0;k<Klassentafel.Anzahl;k++)for(int w=1;w<=Klassentafel.Wege(k);w++){KpAlltag(m,k,w,true);KpAlltag(m,k,w,false);yield return null;}
  KpWirkung(m);yield return null;
  KpVersuch(m);KpBelegung(m);KpGegenfall(m);KpLaden(m);yield return null;
  yield return KpBilder(m);
  ZumTitel();Log("Klassenprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Kampfmessung KpNeu(int klasse,int stufe=5){
  var f=new Fahrt(0,0,2,6088227);f.s.level=stufe;f.k.anfang=stufe-1;foreach(int id in f.s.aktiv){var a=f.s.Finde(id);if(a!=null)a.rollenMaske=0;}
  f.p.ort=f.g.altar.P;f.RolleWaehlen(KpRollen[klasse]);var n=new Kampfmessung(f);n.Frisch(KpStil(klasse));return n;
 }
 // Fertig ausgebildete Figur über die echten Wege, ohne die Schritte erneut zu kämpfen.
 static Kampfmessung KpFertig(int klasse,int weise,int stufe=5){
  var n=KpNeu(klasse,stufe);var f=n.f;var l=f.AktiveLehre;l.schritt=6;f.p.ort=f.g.altar.P;f.k.gefahr=0;f.Einweisen();f.WeiseWaehlen(weise);if(f.TalenteFrei>0)f.Talent(0,1);f.LehreTick(0);
  n.Frisch(KpStil(klasse));return n;
 }
 // Klassentafel vollständig, Talentbäume gültig, Stände von früher und mit einer hier unbekannten Klasse laden ohne Verlust.
 static void KpTafel(Kampfmessung m){
  string luecke=Klassentafel.Luecke(),talente="";try{talente=Talentpfade.Pruefen();}catch(Exception e){luecke=(luecke??"")+" "+e.Message;}
  int fertig=0;foreach(var a in Klassentafel.Alle)if(a.Fertig)fertig++;
  m.Fall(luecke==null&&fertig>=3,"Klassentafel und Talentbäume vollständig",luecke??fertig+" Klassen, "+talente);
  var f=KpFertig(2,1,9).f;f.Talent(1,1);string vorher=string.Join("",f.s.AktiveTalentRaenge);
  var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));s.talentKonten.RemoveAll(x=>Ausruestungsprofile.Klasse(x.klasse)>2);System.Array.Resize(ref s.waffenuebung,4);s.waffenuebung[2]=77;
  int leer=System.Array.FindLastIndex(Klassentafel.Alle,a=>!a.Fertig);if(leer>=0)s.talentKonten.Add(new TalentKonto{klasse=Klassentafel.Alle[leer].Kennung,raenge=new int[Talentpfade.Knotenzahl]});
  string text="";bool ok=false;
  try{s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));Spielstand.Teste(s,0);var g=new Fahrt(0,0,2,6088227,s);
   int da=0;foreach(var a in Klassentafel.Alle)if(a.Fertig&&s.talentKonten.Exists(x=>x.klasse==a.Kennung))da++;
   ok=da==fertig&&string.Join("",g.s.AktiveTalentRaenge)==vorher&&g.Spielweise==1&&g.s.waffenuebung[2]==77&&g.TalenteFrei==f.TalenteFrei&&!g.RolleWaehlen("koch")&&(leer<0||!g.RolleWaehlen(Klassentafel.Alle[leer].Kennung));text="Konten "+s.talentKonten.Count+", Ränge "+vorher+", Übung "+g.s.waffenuebung[2];}catch(Exception e){text=e.Message;}
  m.Fall(ok,"Stand von vor einer neuen Klasse behält Talente, Weg und Übung",text);
 }
 static void KpHeim(Fahrt f){f.k.gegner.Clear();f.k.zeichen.Clear();f.k.strahlen.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;f.Stopp();}
 static void KpLernweg(Kampfmessung m,int klasse){
  int stil=KpStil(klasse);var n=KpNeu(klasse);var f=n.f;var l=f.AktiveLehre;var zeit=new List<string>();bool gut=l!=null&&l.schritt==0;string fehlt="";
  for(int schritt=0;schritt<7&&gut;schritt++){
   if(schritt>=4){
    bool vorher=f.LehrerNoetig;KpHeim(f);f.p.ort+=new Vector2(14,0);bool fern=f.Einweisen();KpHeim(f);
    gut=vorher&&!fern&&f.Einweisen();if(!gut){fehlt="Einweisung Schritt "+schritt;break;}
   }
   n.Frisch(stil);int t=0;
   if(schritt==6){
    KpHeim(f);bool frueh=f.AktiveLehre.schritt==6;gut=frueh&&f.WeiseWaehlen(1)&&l.schritt==6&&f.Talent(0,1);f.Tick(Fahrt.Takt);
   }else{
    Wache z=null;
    for(;t<18000&&l.schritt==schritt;t++){
     if(z==null||z.hp<=0||z.ergeben||z.flucht>0){f.k.gegner.Clear();f.k.zeichen.Clear();z=n.Gegner(schritt==5?0:2,stil==2?1.8f:schritt==1||schritt==3?1.9f:6.5f,schritt==5);if(schritt!=5)z.hp=z.max=1e5f;z.alarm=5;z.warten=.3f;}
     f.p.hp=f.fx.hp;f.p.fokus=f.fx.fokus;z.alarm=5;
     if(schritt==0||schritt==5)f.Wirke(0,z.ort,null,true,z.id);
     else if(schritt==1){var c=f.k.zeichen.Find(q=>q.Trifft(f.p.ort,.2f)&&q.dauer-q.zeit<.25f);if(c!=null)f.Wirke(6,null,Fahrt.Richtung(PI),true);else if(Vector2.Distance(z.ort,f.p.ort)>2.2f)f.p.ort=z.ort-Vector2.up*1.9f;}
     else if(schritt==2){if(z.gesang>.35f)f.Wirke(3,z.ort,null,true,z.id);if(z.gesang>0&&stil!=1)f.Wirke(2,z.ort,null,true,z.id);if(Vector2.Distance(z.ort,f.p.ort)>3.2f)z.ort=f.p.ort+Vector2.up*3f;}
     else if(schritt==3){f.Wirke(4,null,null,true);if(Vector2.Distance(z.ort,f.p.ort)>2.4f)z.ort=f.p.ort+Vector2.up*1.9f;}
     else if(schritt==4){if(f.p.klassenkraft>=5||f.Werk.EigeneKraft&&f.p.cd[3]<=0)f.Wirke(3,z.ort,null,true,z.id);else f.Wirke(0,z.ort,null,true,z.id);if(stil==1&&Vector2.Distance(z.ort,f.p.ort)<6.5f)z.ort=f.p.ort+Vector2.up*7;}
     f.Tick(Fahrt.Takt);f.ausgabe.Clear();
    }
   }
   gut&=l.schritt==schritt+1;if(!gut)fehlt=Klassenlehre.Titel[schritt]+" bei "+l.schritt+"/"+l.fortschritt;
   zeit.Add(Klassenlehre.Titel[schritt]+" "+(t/60f).ToString("F0")+" s");
  }
  m.Fall(gut&&l.schritt==7,"Lernweg "+Klassentafel.Alle[klasse].Name,string.Join(", ",zeit)+(fehlt==""?"":" · hängt: "+fehlt));
 }
 // Alltag allein: Dreiergruppe, danach ein Elite-Gegner, Stufe 5 mit Startausrüstung und den üblichen drei Tränken.
 static void KpAlltag(Kampfmessung m,int klasse,int weise,bool weicht){
  int stil=KpStil(klasse);var n=KpFertig(klasse,weise);var f=n.f;string text="";bool gut=f.Spielweise==weise;
  for(int runde=0;runde<2&&gut;runde++){
   n.Frisch(stil);f.p.klassenkraft=0;f.p.traenke=3;
   if(runde==0){n.Gegner(0,7);n.Gegner(0,7.5f,richtung:.3f);n.Gegner(1,8,richtung:-.3f);}else n.Gegner(2,7,true);
   foreach(var q in f.k.gegner){q.alarm=5;q.kennt=true;q.reizort=f.p.ort;}
   int t=0;float min=f.p.hp;
   for(;t<10800&&f.p.hp>0;t++){
    Wache z=null;float d=99;foreach(var q in f.k.gegner)if(q.hp>0&&!q.ergeben&&!q.verschont){float l=Vector2.Distance(q.ort,f.p.ort);if(l<d){d=l;z=q;}}
    if(z==null)break;
    bool bald=f.k.zeichen.Exists(c=>c.Trifft(f.p.ort,.2f)&&c.dauer-c.zeit<.3f),sicht=f.Sicht(f.p.ort,z.ort);
    var zu=(z.ort-f.p.ort).normalized;var lauf=Vector2.zero;
    if(bald&&weicht)f.Wirke(6,null,stil==2?new Vector2(-zu.y,zu.x):-zu,true);
    if(f.p.hp<f.fx.hp*.45f)f.Trank();if(f.p.hp<f.fx.hp*.7f)f.Wirke(4,null,null,true);
    if(stil==2){if(d>z.r+1.6f)lauf=zu;}else if(d>10||!sicht)lauf=zu;else if(d<3.5f)lauf=-zu;
    if(sicht&&d<9)f.Wirke(3,z.ort,null,true,z.id);if(d<(stil==1?klasse==1&&weise==2?2.6f:8:3.4f))f.Wirke(2,z.ort,null,true,z.id);if(d<5)f.Wirke(5,z.ort,null,true,z.id);
    f.Tick(Fahrt.Takt,lauf,false,sicht&&d<(stil==2?z.r+2:11),false,z.ort,z.id);min=Min(min,f.p.hp);f.ausgabe.Clear();
   }
   gut&=f.p.hp>0&&t<10800;text+=(runde==0?"Gruppe ":", Elite ")+(t/60f).ToString("F0")+" s, tiefstes Leben "+(100*min/f.fx.hp).ToString("F0")+" %, Tränke "+(3-f.p.traenke);
  }
  m.Fall(gut,"Alltag allein"+(weicht?"":" ohne Ausweichen")+": "+Klassentafel.Alle[klasse].Name+" · "+Klassentafel.Name(klasse,weise),text);
 }
 static float KpMittel(Fahrt f,Wache z,int kunst,float abstand){
  // Mittlerer Schaden je Treffer aus 40 Wiederholungen derselben Kunst.
  float sum=0;int n=0;
  for(int i=0;i<40;i++){
   z.ort=f.p.ort+Vector2.up*abstand;z.hp=z.max=1e6f;z.starr=9;f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.p.fokus=f.fx.fokus;f.p.folge=0;f.p.klassenkraft=0;
   f.Wirke(kunst,z.ort,null,true,z.id);for(int t=0;t<60;t++){f.p.klassenkraft=0;z.ort=f.p.ort+Vector2.up*abstand;float vor=z.hp;f.Tick(Fahrt.Takt);f.ausgabe.Clear();if(z.hp<vor){sum+=vor-z.hp;n++;}}
  }
  return n==0?0:sum/n;
 }
 static void KpWirkung(Kampfmessung m){
  float[] a=new float[2];
  for(int w=1;w<=2;w++){var f=KpFertig(2,w).f;f.Wirke(4);for(int i=0;i<40&&f.p.schild<=0;i++)f.Tick(Fahrt.Takt);a[w-1]=f.p.schild;}
  m.Fall(Abs(a[0]/a[1]-1.3f/.8f)<.03f,"Schildschutz gegen Vorstoß","Schild "+a[0]+" gegen "+a[1]);
  {var n=KpFertig(2,2);var f=n.f;var z=n.Gegner(2,1.6f,ruhig:true);f.Wirke(6,null,Vector2.right*.01f+Vector2.up*.2f);for(int i=0;i<40;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();}m.Fall(z.hp<z.max,"Vorstoß trifft nach dem Ausweichen","Schaden "+(z.max-z.hp));}
  {var n=KpFertig(1,1);var z=n.Gegner(2,8,ruhig:true);float weit=KpMittel(n.f,z,0,9),nah=KpMittel(n.f,z,0,2.4f);m.Fall(weit>nah*1.2f,"Präzision belohnt Abstand","9 m "+weit.ToString("F0")+", 2,4 m "+nah.ToString("F0"));}
  {var n=KpFertig(1,2);var f=n.f;f.p.winkel=0;f.Wirke(2);for(int i=0;i<70;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();}int liegt=f.k.fallen.Count;
   var z=n.Gegner(0,5);z.hp=z.max=1e5f;z.alarm=5;z.kennt=true;z.reizort=f.p.ort;z.warten=9;float fest=0;for(int i=0;i<300;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();fest=Max(fest,z.starr);}
   m.Fall(liegt==1&&f.k.fallen.Count==0&&z.hp<z.max&&fest>1.4f,"Dornfalle hält den ersten Gegner","gelegt "+liegt+", übrig "+f.k.fallen.Count+", Schaden "+(z.max-z.hp)+", festgehalten "+fest.ToString("F1")+" s");
   f.k.gegner.Clear();for(int j=0;j<5;j++){f.p.cd[2]=0;f.p.kunst=-1;f.p.fokus=f.fx.fokus;f.Wirke(2);for(int i=0;i<40;i++)f.Tick(Fahrt.Takt);}m.Fall(f.k.fallen.Count==3,"Höchstens drei Fallen","nach fünf gelegten "+f.k.fallen.Count);}
  {var f=KpFertig(0,1).f;f.p.hp=f.fx.hp*.4f;float vor=f.p.hp;f.Wirke(4);for(int i=0;i<30;i++)f.Tick(Fahrt.Takt);m.Fall(f.p.hp-vor>f.fx.hp*.15f,"Heilung: Schutzhülle heilt","Leben "+vor.ToString("F0")+" auf "+f.p.hp.ToString("F0")+" von "+f.fx.hp);}
  for(int w=1;w<=2;w++){var n=KpFertig(0,w);var z=n.Gegner(0,2);z.hp=z.max=1e5f;n.f.Wirke(2);a[w-1]=0;for(int i=0;i<60;i++){n.f.Tick(Fahrt.Takt);a[w-1]=Max(a[w-1],z.starr);}}
  m.Fall(a[1]>a[0]*1.9f,"Kontrolle hält länger fest","Frostkreis "+a[0].ToString("F1")+" gegen "+a[1].ToString("F1")+" s");
  {var n=KpFertig(0,2);var f=n.f;var z=n.Gegner(2,3,ruhig:true);float[] s=new float[2];for(int j=0;j<2;j++)for(int i=0;i<30;i++){z.hp=z.max=1e6f;z.ort=f.p.ort+Vector2.up*2;Array.Clear(f.p.cd,0,7);f.p.kunst=-1;f.p.fokus=f.fx.fokus;f.p.klassenkraft=j*5;f.Wirke(2);for(int t=0;t<45;t++)f.Tick(Fahrt.Takt);s[j]+=z.max-z.hp;}
   m.Fall(Abs(s[1]/s[0]-1.25f)<.08f&&f.p.klassenkraft<5,"Volle Klassenkraft verstärkt eine Kunst","Verhältnis "+(s[1]/s[0]).ToString("F2")+", danach Kraft "+f.p.klassenkraft);}
 }
 static void KpVersuch(Kampfmessung m){
  var f=KpNeu(0,9).f;KpHeim(f);int frei=f.TalenteFrei;float vor=f.fx.kosten[4];
  bool an=f.VersuchStarten();f.Talent(0,1);f.Talent(2,1);bool wirkt=f.fx.kosten[4]<vor;bool rolle=f.RolleWaehlen(KpRollen[1]),bel=f.BelegungSpeichern(0,"x");
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(kopie,0);
  m.Fall(an&&wirkt&&!rolle&&!bel&&kopie.TalentPunkteFrei==frei&&(kopie.talentVersuch==null||kopie.talentVersuch.Count==0),"Talente auf Probe wirken, gelten nach dem Laden aber nicht","Fokus Zauber 4 "+vor+" auf "+f.fx.kosten[4]+", freie Punkte geladen "+kopie.TalentPunkteFrei+" von "+frei);
  f.VersuchVerwerfen();bool zurueck=f.TalenteFrei==frei&&f.fx.kosten[4]==vor;
  f.VersuchStarten();f.Talent(0,1);f.p.ort=f.g.altar.P+new Vector2(31,0);f.LehreTick(.01f);bool weg=!f.VersuchAktiv&&f.TalenteFrei==frei;
  KpHeim(f);f.VersuchStarten();f.Talent(0,1);bool ueb=f.VersuchUebernehmen()&&f.TalenteFrei==frei-1;f.TalentZuruecksetzen();
  m.Fall(zurueck&&weg&&ueb&&f.TalenteFrei==frei,"Verwerfen, Weggehen, Übernehmen, Zurücksetzen","verworfen "+zurueck+", beim Weggehen beendet "+weg+", übernommen "+ueb+", zurückgesetzt "+(f.TalenteFrei==frei));
 }
 static void KpBelegung(Kampfmessung m){
  var f=KpNeu(2,9).f;KpHeim(f);var l=f.AktiveLehre;l.schritt=6;f.Einweisen();f.WeiseWaehlen(1);
  var schwert=f.Wuerfle(0,3);schwert.rollenMaske=4;f.s.besitz.Add(schwert);f.Trage(schwert);f.Talent(0,1);f.Talent(1,1);f.LehreTick(0);
  string A(Fahrt q)=>q.s.ausruestungsRolle+"/"+q.s.stil+"/"+string.Join(",",q.s.aktiv)+"/"+string.Join("",q.s.AktiveTalentRaenge)+"/"+q.Spielweise+"/"+q.fx.kraft+"/"+q.fx.hp;
  string krieger=A(f);bool s1=f.BelegungSpeichern(0,"Schild");
  f.s.aktiv[0]=0;f.Werte();f.TalentZuruecksetzen();bool rolle=f.RolleWaehlen(KpRollen[0]);f.Talent(0,2>1?1:0);string magie=A(f);bool s2=f.BelegungSpeichern(1,"Stab");
  bool l1=f.BelegungLaden(0,out _);string k2=A(f);bool l2=f.BelegungLaden(1,out _);string m2=A(f);
  var kopie=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(kopie,0);var g=new Fahrt(0,0,2,6088227,kopie);g.k.gefahr=0;bool l3=g.BelegungLaden(0,out _);string k3=A(g);
  m.Fall(s1&&s2&&rolle&&l1&&l2&&l3&&k2==krieger&&m2==magie&&k3==krieger,"Zwei Belegungen wechseln samt Ausrüstung, auch nach dem Laden",krieger+" ↔ "+magie+(k2==krieger?"":" · falsch: "+k2)+(k3==krieger?"":" · geladen: "+k3));
  f.s.besitz.Remove(schwert);bool ok=f.BelegungLaden(0,out string text);
  m.Fall(ok&&f.s.aktiv[0]==0&&text.Contains("fehlt"),"Verkauftes Stück fehlt in der Belegung",text);
  f.k.gefahr=3;bool kampf=f.BelegungLaden(1,out string t2);m.Fall(!kampf,"Kein Wechsel im Kampf",t2);
 }
 static void KpGegenfall(Kampfmessung m){
  // Krieger mit Schild, Fesselwall-Welle und vorgemerkter Kunst schult um: nichts davon darf als Magier noch wirken.
  var n=KpFertig(2,2,9);var f=n.f;KpHeim(f);while(f.TalenteFrei>0&&(f.Talent(5,1)||f.Talent(2,1)||f.Talent(0,1))){}
  f.Wirke(4);for(int i=0;i<60;i++)f.Tick(Fahrt.Takt);f.Wirke(6,null,Vector2.up);f.p.danach=5;f.p.puffer=9;f.p.klassenkraft=5;int welle=f.p.talentSchildAnzahl,warten=f.k.warten.Count;float schild=f.p.schild;
  f.p.schub=0;bool um=f.RolleWaehlen(KpRollen[0]);bool leer=f.p.schild==0&&f.p.talentSchildAnzahl==0&&f.k.warten.Count==0&&f.p.danach<0&&f.p.klassenkraft==0&&f.Spielweise==0;
  bool weise=f.WeiseWaehlen(2);float vor=f.p.fokus;
  m.Fall(um&&leer&&!weise&&warten>0&&schild>0,"Umschulung löscht alte Wirkungen","vorher Schild "+schild+", Wellen "+welle+", offene Wirkungen "+warten+"; danach leer "+leer+", Spielweise ohne Ausbildung abgelehnt "+!weise);
  // Fallensteller legt eine Falle, wird Krieger und nutzt dieselbe Taste erneut.
  n=KpFertig(1,2,9);f=n.f;KpHeim(f);f.Wirke(2);for(int i=0;i<60;i++)f.Tick(Fahrt.Takt);int davor=f.k.fallen.Count;f.BelegungSpeichern(0,"Fallen");f.RolleWaehlen(KpRollen[2]);int danach=f.k.fallen.Count;
  f.p.cd[2]=0;f.p.fokus=f.fx.fokus;f.Wirke(2);for(int i=0;i<60;i++)f.Tick(Fahrt.Takt);
  m.Fall(davor==1&&danach==0&&f.k.fallen.Count==0&&f.KlassenBasisTitel(2)=="Rundhieb","Alte Taste nach Umschulung legt keine Falle","Fallen vorher "+davor+", nach Wechsel "+danach+", nach erneutem Einsatz "+f.k.fallen.Count+", Kunst heißt "+f.KlassenBasisTitel(2));
  // Belegung einer Spielweise, deren Ausbildung im Spielstand fehlt.
  f.Lehre(1).schritt=2;f.Lehre(1).weise=0;f.k.gefahr=0;f.p.kunst=-1;bool geladen=f.BelegungLaden(0,out _);
  m.Fall(geladen&&f.Spielweise==0&&f.KlassenBasisTitel(2)=="Fächerpfeile","Belegung schenkt keine fehlende Ausbildung","Spielweise "+f.Spielweise+", Kunst "+f.KlassenBasisTitel(2));
 }
 static void KpLaden(Kampfmessung m){
  var f=KpFertig(1,2,9).f;f.BelegungSpeichern(0,"A");var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));
  s.klassenlehre.Add(null);s.klassenlehre.Add(new KlassenStand{klasse="koch",schritt=3});s.klassenlehre[0].schritt=99;s.waffenuebung=new[]{-5,1,2};s.belegungen.Add(new Belegung{rolle="koch"});s.belegungen.Add(null);
  string text="";bool ok=false;try{s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(s));Spielstand.Teste(s,0);ok=s.klassenlehre.TrueForAll(e=>e.schritt<=7&&e.klasse!="koch")&&s.waffenuebung.Length==Klassentafel.Anzahl+1&&s.belegungen.Count==1;text="Klassen "+s.klassenlehre.Count+", Belegungen "+s.belegungen.Count;}catch(Exception e){text=e.Message;}
  m.Fall(ok,"Beschädigte Ausbildungsdaten werden bereinigt",text);
  var alt=new Fahrt(0,0,2,6088227);m.Fall(alt.AktiveLehre==null&&alt.Spielweise==0&&!alt.KlassenkraftFrei&&alt.KlassenBasisTitel(2)==alt.w.spells[2].title,"Stand ohne Klasse bleibt unverändert","Kunst "+alt.KlassenBasisTitel(2));
 }
 IEnumerator KpBilder(Kampfmessung m){
  var f=KpFertig(1,2,9).f;Einschiffen(f);yield return null;KpHeim(f);f.BelegungSpeichern(0,"Bogen · Fallen · Mondbogen");
  for(int i=0;i<10;i++)Bildgang(Fahrt.Takt);
  Fenster("sack");ausbildungAnsicht=true;for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("Ausbildung",1440,900);
  f.Lehre(1).schritt=4;f.Lehre(1).gelehrt=false;f.Lehre(1).weise=0;for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("AusbildungMitte",1440,900);
  f.Lehre(1).schritt=7;f.Lehre(1).weise=2;ausbildungAnsicht=false;talentAnsicht=true;f.VersuchStarten();f.Talent(1,1);for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("TalenteAufProbe",1440,900);f.VersuchVerwerfen();
  Fenster("sack");for(int i=0;i<4;i++){Bildgang();yield return null;}
  var n=new Kampfmessung(f);n.Frisch(1);f.p.klassenkraft=3;f.p.winkel=0;f.Wirke(2);for(int i=0;i<70;i++){Bildgang(Fahrt.Takt);if(i%10==0)yield return null;}
  f.p.klassenkraft=3;Bildgang(Fahrt.Takt);Foto("Dornfalle",1440,900);bool da=fallenBilder.Count>0&&fallenBilder[0].activeSelf&&f.k.fallen.Count==1;
  {
   var kam=new GameObject("Fallenkamera").AddComponent<Camera>();kam.CopyFrom(cam);kam.enabled=false;kam.fieldOfView=30;var rt=new RenderTexture(900,640,24);kam.targetTexture=rt;
   var q=f.g.Szene(f.k.fallen[0].ort);f.p.ort=f.k.fallen[0].ort-Vector2.up*9;Bildgang(Fahrt.Takt);kam.transform.position=q+new Vector3(1.8f,1.7f,2.4f);kam.transform.LookAt(q+Vector3.up*.1f);kam.Render();
   var b=new Texture2D(900,640,TextureFormat.RGB24,false);RenderTexture.active=rt;b.ReadPixels(new Rect(0,0,900,640),0,0);RenderTexture.active=null;b.Apply();System.IO.File.WriteAllBytes(System.IO.Path.Combine(report,"DornfalleNah.png"),b.EncodeToPNG());Destroy(kam.gameObject);rt.Release();
  }
  f.RolleWaehlen(KpRollen[2]);Bildgang(Fahrt.Takt);bool weg=!fallenBilder[0].activeSelf;
  m.Fall(da&&weg&&fenster=="","Falle ist sichtbar und verschwindet mit dem Klassenwechsel","sichtbar "+da+", danach weg "+weg);
 }
}
}
