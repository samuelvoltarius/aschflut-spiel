using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // D45: Prueft den bisherigen Berufs-, Beute- und Rezeptweg samt Materialbeuteln und Taschen.
 // Aufruf durch den Pruefstand: Bereit();ZumTitel();yield return Lehrlingsprobe();Application.Quit(0).
 // Keine Titelmenues, keine Screenshots, keine Nutzerstaende; Sicherungen nur im Pruef-Report.
 public IEnumerator Lehrlingsprobe(){
  Check(Test&&!string.IsNullOrEmpty(report),"Lehrlingsprobe nur mit --pruefung");
  yield return null;
  int nr=0;if(!int.TryParse(Arg("--person","0"),out nr))nr=0;nr=Mathf.Clamp(nr,0,2);
  int nr2=(nr+1)%3,nr3=(nr+2)%3;
  string wurzel=Path.GetFullPath(report)+Path.DirectorySeparatorChar;
  string demo=Spielstand.Pfad(nr,true),haupt=Spielstand.Pfad(nr);
  string demo2=Spielstand.Pfad(nr2,true),haupt2=Spielstand.Pfad(nr2);
  Check(Path.GetFullPath(demo).StartsWith(wurzel,StringComparison.OrdinalIgnoreCase)&&Path.GetFullPath(demo2).StartsWith(wurzel,StringComparison.OrdinalIgnoreCase),"Testprofile im Prüfordner");
  string hauptVorher=File.Exists(haupt)?File.ReadAllText(haupt):null;
  string haupt2Vorher=File.Exists(haupt2)?File.ReadAllText(haupt2):null;

  int[] Beutel(Chronik c)=>(int[])c.vorrat.Clone();
  bool Gleich(int[] a,int[] b){
   if(a==null||b==null||a.Length!=b.Length)return false;
   for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
   return true;
  }
  int Xp(Chronik c,string akteur,string beruf){
   if(c.berufskenntnisse==null)return 0;
   foreach(var e in c.berufskenntnisse)if(e!=null&&e.akteur==akteur&&e.berufId==beruf)return e.xp;
   return 0;
  }

  // Auch ohne Wirtschaftsadapter muss die gemeinsame Berufsprüfung gelten.
  bool legacyLuecke=false;
  {
   var fl=new Fahrt(nr3,0,2,157721);
   fl.p.ort=fl.g.altar.P;fl.p.hp=fl.fx.hp;fl.k.gefahr=0;
   if(fl.BerufsPruefung==null){
    fl.s.splitter=10;fl.s.vorrat[1]=1;
    bool roh=fl.TrankBrauen(true);
    legacyLuecke=roh;Check(!roh&&fl.s.vorrat[1]==1&&fl.s.splitter==10&&fl.s.staerkeflaschen==0,"Ungebunden kein Krafttrank und kein Verbrauch");
   }
  }

  var f=new Fahrt(nr,0,2,157721);
  Check(f.g.Bruch&&f.g.shrines.Length>12,"Glockenbruch erwartet");
  var s=f.s;var k=f.k;var p=f.p;
  void Ruhig(){p.ort=f.g.altar.P;p.hp=f.fx.hp;k.gefahr=0;k.heimkehr=0;p.trankzeit=0f;p.traenke=3;}
  Ruhig();
  Check(f.Daheim&&p.hp>0&&k.gefahr==0,"Gültiger Ausgangskontext");

  // Beute-Pfad: echte Kills buchen Artstoffe in den Materialbeutel und hinterlassen Beute.
  void Toete(Wache m){
   m.hp=1f;
   Check(f.Treffer(m,100000f,0xffd385)==1&&m.hp<=0,"Beute-Treffer "+m.name);
   f.ausgabe.Clear();
  }
  for(int i=0;i<3;i++)Toete(f.Stelle(0,f.g.zones[0].P,0));
  for(int i=0;i<2;i++)Toete(f.Stelle(0,f.g.zones[0].P,0,true));
  Check(s.vorrat[0]==5&&s.vorrat[1]==2&&s.vorrat[2]==0&&s.vorrat[3]==0&&s.vorrat[4]==0&&s.vorrat[5]==0,"Materialbeutel aus Jagdbeute");
  Check(f.k.beute.Count>0,"Beutefund vorhanden");
  var lose=f.k.beute[0];
  var fuell=new List<Fund>();
  while(s.Tasche<Fahrt.Platz){var a=f.Wuerfle();s.besitz.Add(a);fuell.Add(a);}
  Check(s.TaschenKapazitaet==72&&s.Tasche==72,"Reisetasche 72 Plätze");
  p.ort=lose.ort;p.hp=f.fx.hp;k.gefahr=0;
  int bVor=s.besitz.Count;
  Check(!f.Nehme(lose)&&f.k.beute.Contains(lose)&&s.besitz.Count==bVor&&s.Tasche==72,"Volle Tasche 72 blockiert Aufnahme");
  var weg=fuell[0];Check(s.besitz.Remove(weg),"Platz 72 schaffen");fuell.RemoveAt(0);
  Check(f.Nehme(lose)&&!f.k.beute.Contains(lose)&&s.besitz.Contains(lose.teil)&&s.Tasche==72,"Aufnahme bei 72");
  foreach(var a in fuell)s.besitz.Remove(a);
  fuell.Clear();
  Ruhig();

  // Wirtschaft binden; erst damit gilt die gemeinsame Berufspruefung im Taschenwerk.
  p.ort=f.MarktPosition(0);p.hp=f.fx.hp;k.gefahr=0;
  Check(f.WirtschaftAktivieren(),"Dorfwirtschaft aktivieren");
  Check(f.Wirtschaft!=null&&f.Wirtschaft.buch!=null&&f.Wirtschaft.buch.Eroeffnet,"Dorfwirtschaft geöffnet");
  Check(f.BerufsPruefung!=null&&f.Wirtschaft.buch.BerufsFreigabe!=null,"Berufsprüfung gebunden");
  Ruhig();
  s.splitter=60;
  Check(f.Wirtschaft.buch.Bilanz()==null,"Wirtschaftsbilanz nach Aktivierung");

  // Heiler: fehlende Freigabe vor Stufe, Verbrauch, Wirkung und einmalige Buchung.
  Check(f.Berufsstufe("held","heiler")==1&&f.Berufsstufe("held","schneider")==1,"Startstufen");
  int vHeiler=f.BerufVorgangReservieren(),vSchneider=f.BerufVorgangReservieren();
  Check(vHeiler>0&&vSchneider>vHeiler,"Vorgangsnummern");
  int taschenRezepte=0,taschenGebunden=0;
  {
   int sp0=s.splitter;int[] v0=Beutel(s);int st0=s.staerkeflaschen;
   Check(!f.TrankBrauen(true),"Krafttrank vor Heilerstufe 2 gesperrt");
   Check(s.splitter==sp0&&Gleich(v0,s.vorrat)&&s.staerkeflaschen==st0,"Kein Abzug ohne Heilerfreigabe");
   p.ort=f.g.altar.P+new Vector2(30f,0f);p.hp=f.fx.hp;k.gefahr=0;
   int spA=s.splitter;int[] vA=Beutel(s);
   Check(!f.TrankBrauen(false)&&s.splitter==spA&&Gleich(vA,s.vorrat),"Brauen nur daheim");
   Ruhig();k.gefahr=1f;
   Check(!f.TrankBrauen(false)&&s.splitter==spA&&Gleich(vA,s.vorrat),"Brauen nicht in Gefahr");
   k.gefahr=0f;Ruhig();
   int glVor=s.vorrat[0],spF=s.splitter,foVor=s.fokusflaschen;
   Check(f.TrankBrauen(false),"Fokustrank ab Heilerstufe 1");
   Check(s.vorrat[0]==glVor-1&&s.splitter==spF-2&&s.fokusflaschen==foVor+1,"Fokustrank Verbrauch");
   taschenRezepte++;taschenGebunden++;
   p.fokus=f.fx.fokus*.2f;p.trankzeit=0f;float fokusVor=p.fokus;int foFl=s.fokusflaschen;
   Check(f.FokusTrank(),"Fokustrank wirken");
   Check(s.fokusflaschen==foFl-1&&p.fokus>fokusVor&&p.fokus<=f.fx.fokus+.001f&&p.trankzeit>0f,"Fokustrank Wirkung");
   Check(!f.FokusTrank()&&s.fokusflaschen==foFl-1,"Fokustrank nicht doppelt");
   p.trankzeit=0f;
   Check(f.BerufLernenEinmal("held","heiler",10,vHeiler)&&f.Berufsstufe("held","heiler")==2,"Heilerstufe 2");
   Check(!f.BerufLernenEinmal("held","heiler",10,vHeiler)&&Xp(s,"held","heiler")==20,"Heiler Vorgang einmalig");
   int schVor=s.vorrat[1],spK=s.splitter,stVor=s.staerkeflaschen;
   Check(f.TrankBrauen(true),"Krafttrank ab Heilerstufe 2");
   Check(s.vorrat[1]==schVor-1&&s.splitter==spK-2&&s.staerkeflaschen==stVor+1,"Krafttrank Verbrauch");
   taschenRezepte++;taschenGebunden++;
   p.hp=f.fx.hp;p.trankzeit=0f;s.staerkung=0f;int stFl=s.staerkeflaschen;
   Check(f.StaerkeTrank(),"Krafttrank wirken");
   Check(s.staerkeflaschen==stFl-1&&s.staerkung>0f&&s.staerkung<=30f&&p.trankzeit>0f,"Krafttrank Wirkung");
   Check(!f.StaerkeTrank()&&s.staerkeflaschen==0,"Krafttrank nicht doppelt");
  }

  // Schneider und Taschen: Stufe, Verbrauch, 80/96 Plätze, gueltige Kontexte.
  {
   Ruhig();
   int tbVor=s.taschenBesitz,spS=s.splitter;
   Check(!f.TascheErwerben(2,true)&&s.taschenBesitz==tbVor&&s.splitter==spS,"Handelstasche vor Schneiderstufe 2 gesperrt");
   int sp1=s.splitter;
   Check(f.TascheErwerben(1,true),"Wegtasche fertigen");
   Check(s.splitter==sp1-12&&f.TaschenBesitzt(1)&&s.taschenBesitz==(tbVor|2),"Wegtasche Verbrauch");
   taschenRezepte++;taschenGebunden++;
   Check(f.TascheWechseln(1)&&s.tascheAktiv==1&&s.TaschenKapazitaet==80,"Wegtasche 80 Plätze");
   Check(f.BerufLernenEinmal("held","schneider",20,vSchneider)&&f.Berufsstufe("held","schneider")==3,"Schneiderstufe 3");
   Check(!f.BerufLernenEinmal("held","schneider",20,vSchneider),"Schneider Vorgang einmalig");
   p.ort=f.g.altar.P+new Vector2(30f,0f);p.hp=f.fx.hp;k.gefahr=0;
   int spW=s.splitter,tbW=s.taschenBesitz;
   Check(!f.TascheErwerben(2,true)&&s.splitter==spW&&s.taschenBesitz==tbW,"Handelstasche nur daheim");
   Ruhig();
   int sp2=s.splitter;
   Check(f.TascheErwerben(2,true),"Handelstasche fertigen");
   Check(s.splitter==sp2-28&&f.TaschenBesitzt(2)&&s.taschenBesitz==(tbVor|2|4),"Handelstasche Verbrauch");
   taschenRezepte++;taschenGebunden++;
   Check(f.TascheWechseln(2)&&s.tascheAktiv==2&&s.TaschenKapazitaet==96,"Handelstasche 96 Plätze");
   p.ort=f.MarktPosition(0);p.hp=f.fx.hp;k.gefahr=0;
   Check(f.MarktNah(),"Marktkontext");
   int mu=f.Markt.muenzen,spM=s.splitter,tbM=s.taschenBesitz;
   Check(!f.TascheErwerben(1,false)&&f.Markt.muenzen==mu&&s.splitter==spM&&s.taschenBesitz==tbM,"Erneuter Kauf ohne Abzug");
   Ruhig();
  }
  // Gescheiterter Zweitkauf am Markt auf frischem Profil, ohne Abzug.
  {
   var fk=new Fahrt(nr,0,2,157722);
   fk.p.ort=fk.g.altar.P+new Vector2(1000f,1000f);fk.p.hp=fk.fx.hp;fk.k.gefahr=0;
   int m0=fk.Markt.muenzen;
   Check(!fk.MarktNah()&&!fk.TascheErwerben(1,false)&&fk.Markt.muenzen==m0&&!fk.TaschenBesitzt(1),"Kauf nur am Markt");
   fk.p.ort=fk.MarktPosition(0);
   Check(fk.MarktNah()&&fk.TascheErwerben(1,false)&&fk.Markt.muenzen==m0-35&&fk.TaschenBesitzt(1),"Erstkauf Tasche 35");
   int m1=fk.Markt.muenzen;
   Check(!fk.TascheErwerben(1,false)&&fk.Markt.muenzen==m1&&fk.TaschenBesitzt(1),"Zweitkauf gleiche Tasche ohne Abzug");
   int m2=fk.Markt.muenzen;
   Check(!fk.TascheErwerben(2,false)&&fk.Markt.muenzen==m2&&!fk.TaschenBesitzt(2),"Zweitkauf zu wenig Münzen ohne Abzug");
   // Simuliere einen authentischen Altstand ohne die neuen Serienfelder.
   Check(fk.TascheWechseln(1),"Gekaufte Tasche angelegt");
   string altJson=JsonUtility.ToJson(fk.s);Check(altJson.Contains("\"wegTaschenWare\":0,")&&altJson.Contains("\"wegTaschenMarkt\":0,"),"Neue Felder fuer Altstand entfernen");
   altJson=altJson.Replace("\"wegTaschenWare\":0,","").Replace("\"wegTaschenMarkt\":0,","");
   var alt=JsonUtility.FromJson<Chronik>(altJson);Spielstand.Teste(alt,nr);fk=new Fahrt(nr,0,2,stand:alt);
   Check(fk.TaschenBesitzt(1)&&fk.s.tascheAktiv==1&&fk.s.wegTaschenWare==0&&fk.s.wegTaschenMarkt==0,"Gekaufte Tasche im Altstand bleibt erhalten");fk.p.ort=fk.g.altar.P;fk.s.splitter=24;
   int xp0=Xp(fk.s,"held","schneider");Check(fk.WegtascheNaeharbeit()&&fk.WegtascheNaeharbeit(),"Zwei echte Näharbeiten trotz vorhandener Tasche");
   Check(fk.s.splitter==0&&fk.s.wegTaschenWare==2&&Xp(fk.s,"held","schneider")==xp0+40&&fk.s.tascheAktiv==1,"Näharbeit genau einmal bezahlt und gebucht");
   Check(!fk.WegtascheUebernehmen()&&fk.s.wegTaschenWare==2&&fk.s.tascheAktiv==1,"Übernahme verhindert doppelte eigene Tasche ohne Warenverlust");
   Check(!fk.WegtascheNaeharbeit()&&fk.s.wegTaschenWare==2&&Xp(fk.s,"held","schneider")==xp0+40,"Ohne Material keine Gratisware oder XP");
   fk.p.ort=fk.MarktPosition(0);int coins=fk.Markt.muenzen;
   Check(fk.WegtascheVerkaufen()&&fk.s.wegTaschenWare==1&&fk.s.wegTaschenMarkt==1&&fk.Markt.muenzen==coins+25,"Verkauf mit Bestand");
   Check(fk.WegtascheZurueckkaufen()&&fk.s.wegTaschenWare==2&&fk.s.wegTaschenMarkt==0&&fk.Markt.muenzen==coins&&Xp(fk.s,"held","schneider")==xp0+40,"Rückkauf ohne Geld- oder XP-Schleife");
   Check(!fk.WegtascheZurueckkaufen()&&fk.Markt.muenzen==coins,"Kein doppelter Rückkauf");
   Check(fk.WegtascheVerkaufen()&&Spielstand.Speichere(fk,out string naehFehler),"Verkaufsbestand speichern");
   var naehStand=Spielstand.Lade(nr,out naehFehler,true);Check(naehStand!=null,"Nähstand laden");var fl=new Fahrt(nr,0,2,stand:naehStand);
   Check(fl.TaschenBesitzt(1)&&fl.s.tascheAktiv==1&&fl.s.wegTaschenWare==1&&fl.s.wegTaschenMarkt==1&&Xp(fl.s,"held","schneider")==xp0+40,"Tasche, Waren und XP nach Laden");
   fl.p.ort=fl.MarktPosition(0);fl.k.gefahr=0;fl.p.hp=fl.fx.hp;Check(fl.WegtascheZurueckkaufen()&&fl.s.wegTaschenWare==2&&fl.s.wegTaschenMarkt==0,"Gespeicherte Ware ohne Verlust zurückkaufen");

  }

  // Die genähte Handelsware ist bei noch nicht vorhandenem Eigentum wirklich tragbar.
  {
   var fn=new Fahrt(nr3,0,2,157725);fn.p.ort=fn.g.altar.P;fn.p.hp=fn.fx.hp;fn.k.gefahr=0;fn.s.splitter=12;
   Check(fn.WegtascheNaeharbeit()&&fn.s.wegTaschenWare==1,"Wegtasche für Eigenbedarf nähen");
   Check(fn.WegtascheUebernehmen()&&fn.s.wegTaschenWare==0&&fn.TaschenBesitzt(1)&&fn.TascheWechseln(1)&&fn.s.TaschenKapazitaet==80,"Ware wird echte anlegbare Wegtasche");
   Check(!fn.WegtascheUebernehmen()&&fn.s.wegTaschenWare==0,"Keine doppelte Übernahme");
  }

  // Jagdwerkbank: neun Rezepte und echte berufliche Prüfung samt Materialverbrauch.
  int jagdRezepte=0;
  for(int r=0;r<9;r++){
   int bedarf=0;for(int art=0;art<6;art++)bedarf+=f.Jagdbedarf(r,art);
   Check(!string.IsNullOrEmpty(f.JagdName(r))&&f.JagdKosten(r).Contains("×")&&bedarf>0&&Fahrt.JagdBerufsstufe(r)==(r%3==2?2:1),"Jagdrezept mit Berufsstufe "+r);
   jagdRezepte++;
  }
  Check(jagdRezepte==9&&Fahrt.Jagdstoffe.Length==6,"Jagdrezepte gezählt");
  {
   var fj=new Fahrt(nr3,0,2,157724);fj.p.ort=fj.g.altar.P;fj.p.hp=fj.fx.hp;fj.k.gefahr=0;for(int i=0;i<6;i++)fj.s.vorrat[i]=99;
   int[] vorher=Beutel(fj.s);Check(!fj.JagdKann(2)&&fj.Jagdschmiede(2)==null&&Gleich(vorher,fj.s.vorrat),"Stiefel vor Schmied 2 ohne Verbrauch");
   for(int r=0;r<9;r++){int[] v=Beutel(fj.s);var teil=fj.Jagdschmiede(r);Check(teil!=null,"Echte Herstellung Jagd "+r);for(int i=0;i<6;i++)Check(v[i]-fj.s.vorrat[i]==fj.Jagdbedarf(r,i),"Jagdverbrauch "+r+" / "+i);}
  }
  Fund neuJagd=null;
  {
   Ruhig();
   int[] vorJagd=Beutel(s);int tascheVorJagd=s.Tasche;
   neuJagd=f.Jagdschmiede(0);
   Check(neuJagd!=null&&s.Finde(neuJagd.id)==neuJagd&&s.Tasche==tascheVorJagd+1,"Jagdschmiede fertigt");
   Check(vorJagd[0]-s.vorrat[0]==2&&vorJagd[1]-s.vorrat[1]==1&&vorJagd[2]==s.vorrat[2]&&vorJagd[3]==s.vorrat[3]&&vorJagd[4]==s.vorrat[4]&&vorJagd[5]==s.vorrat[5],"Jagdschmiede Verbrauch");
   Check(neuJagd.schmuck==1&&neuJagd.slot==0&&neuJagd.rank==4&&neuJagd.set==Fahrt.JagdSet(0)&&s.wunsch==0,"Jagdschmiede Eigenschaften");
   Check(f.Trage(neuJagd)&&s.aktiv[0]==neuJagd.id&&!f.Trage(neuJagd),"Jagdschmiede Wirkung");
   int[] vorM=Beutel(s);int tascheM=s.Tasche;
   Check(f.Jagdschmiede(8)==null&&Gleich(vorM,s.vorrat)&&s.Tasche==tascheM,"Jagdschmiede ohne Stoffe ohne Abzug");
  }

  // Ortswirtschaft: sieben Rezepte, davon zwei berufsgebunden; echter Rohstoffverbrauch und Abbruch vor Stufe.
  int owRezepte=0,owGebunden=0;
  {
   var ow=new Ortswirtschaft();
   int owOrt=ow.OrtAnlegen("Lehrlingsprobe",100);
   Check(owOrt==0,"Wirtschaftsort");
   Check(ow.Akteur("hof",1,owOrt,50,"","hof")&&ow.Akteur("muehle",2,owOrt,50,"handmuehle","muehle")&&ow.Akteur("baecker",3,owOrt,50,"","baecker")&&ow.Akteur("koehler",2,owOrt,50,"koehlerei","koehler")&&ow.Akteur("schmied",2,owOrt,50,"schmiede","schmied"),"Wirtschaftsakteure");
   Check(ow.WareEinbringen("hof","getreide",20)&&ow.WareEinbringen("muehle","getreide",20)&&ow.WareEinbringen("baecker","mehl",20)&&ow.WareEinbringen("baecker","holz",20)&&ow.WareEinbringen("koehler","holz",20)&&ow.WareEinbringen("schmied","eisenerz",20)&&ow.WareEinbringen("schmied","holzkohle",20)&&ow.WareEinbringen("schmied","holz",20),"Wirtschaftsrohstoffe");
   Check(ow.Eroeffnen(),"Wirtschaft eröffnen");
   ow.BerufsFreigabe=(akteur,beruf,stufe)=>f.BerufKann(akteur,beruf,stufe,out _);
   string[] owNamen={"saatgut","mahlen","backen","holzkohle","eisen","werkzeug","ruestung"};
   string[] owAkteure={"hof","muehle","baecker","koehler","schmied","schmied","schmied"};
   for(int owI=0;owI<owNamen.Length;owI++){
    owRezepte++;
    bool owKann=ow.KannProduzieren(owAkteure[owI],owNamen[owI],1);
    Check(Ortswirtschaft.RezeptBeruf(owNamen[owI])!=null&&Ortswirtschaft.RezeptBerufsstufe(owNamen[owI])>=1,"Berufsbindung "+owNamen[owI]);owGebunden++;
    Check(owI<5?owKann:(!owKann&&ow.Grund=="erfahrung"),"Berufsfreigabe Rezept "+owNamen[owI]);
   }
   Check(owRezepte==7&&owGebunden==7,"Rezeptzählung Ortswirtschaft");
   Check(!ow.Produzieren("schmied","werkzeug",1)&&ow.Grund=="erfahrung"&&ow.Bestand("schmied","eisen")==0&&ow.Bestand("schmied","holz")==20&&ow.Bestand("schmied","werkzeug")==0&&ow.ArbeitFrei("schmied")==400,"Werkzeug vor Stufe 2 ohne Abzug");
   Check(!ow.Produzieren("schmied","ruestung",1)&&ow.Grund=="erfahrung"&&ow.Bestand("schmied","eisenerz")==20&&ow.Bestand("schmied","holzkohle")==20&&ow.Bestand("schmied","eisen")==0&&ow.ArbeitFrei("schmied")==400,"Rüstung vor Stufe 6 ohne Abzug");
   Check(ow.Produzieren("hof","saatgut",1)&&ow.Bestand("hof","getreide")==19&&ow.Bestand("hof","saatgut")==1&&ow.ArbeitFrei("hof")==399,"Saatgut Verbrauch");
   Check(ow.Produzieren("muehle","mahlen",1)&&ow.Bestand("muehle","getreide")==17&&ow.Bestand("muehle","mehl")==2&&ow.ArbeitFrei("muehle")==399,"Mahlen Verbrauch");
   Check(ow.Produzieren("baecker","backen",1)&&ow.Bestand("baecker","mehl")==18&&ow.Bestand("baecker","holz")==19&&ow.Bestand("baecker","brot")==3&&ow.ArbeitFrei("baecker")==398,"Backen Verbrauch");
   Check(ow.Produzieren("koehler","holzkohle",1)&&ow.Bestand("koehler","holz")==16&&ow.Bestand("koehler","holzkohle")==2&&ow.ArbeitFrei("koehler")==398,"Holzkohle Verbrauch");
   Check(ow.Produzieren("schmied","eisen",1)&&ow.Bestand("schmied","eisenerz")==17&&ow.Bestand("schmied","holzkohle")==18&&ow.Bestand("schmied","eisen")==1&&ow.ArbeitFrei("schmied")==398,"Eisen Verbrauch");
   int vSchmied=f.BerufVorgangReservieren();
   Check(f.BerufLernenEinmal("schmied","schmied",20,vSchmied)&&f.Berufsstufe("schmied","schmied")==2,"Schmiedstufe 2");
   Check(ow.KannProduzieren("schmied","werkzeug",1)&&!ow.KannProduzieren("schmied","ruestung",1)&&ow.Grund=="erfahrung","Schmiedstufe 2 gibt Werkzeug frei");
   int owArbeit2=ow.ArbeitFrei("schmied");
   Check(ow.Produzieren("schmied","werkzeug",1)&&ow.Bestand("schmied","eisen")==0&&ow.Bestand("schmied","holz")==19&&ow.Bestand("schmied","werkzeug")==1&&ow.ArbeitFrei("schmied")==owArbeit2-2,"Werkzeug Verbrauch");
   Check(!ow.Produzieren("schmied","ruestung",1)&&ow.Grund=="erfahrung"&&ow.Bestand("schmied","eisenerz")==17&&ow.Bestand("schmied","holzkohle")==18&&ow.Bestand("schmied","eisen")==0&&ow.Bestand("schmied","holz")==19&&ow.ArbeitFrei("schmied")==396,"Rüstung vor Stufe 6 weiter gesperrt");
   int vSchmied2=f.BerufVorgangReservieren();
   Check(f.BerufLernenEinmal("schmied","schmied",80,vSchmied2)&&f.Berufsstufe("schmied","schmied")==6,"Schmiedstufe 6");
   Check(!f.BerufLernenEinmal("schmied","schmied",80,vSchmied)&&Xp(s,"schmied","schmied")==100,"Schmied Vorgang einmalig");
   Check(ow.Produzieren("schmied","eisen",3)&&ow.Bestand("schmied","eisenerz")==8&&ow.Bestand("schmied","holzkohle")==12&&ow.Bestand("schmied","eisen")==3&&ow.ArbeitFrei("schmied")==390,"Eisen mal drei");
   Check(ow.Produzieren("schmied","ruestung",1)&&ow.Bestand("schmied","eisen")==0&&ow.Bestand("schmied","holzkohle")==10&&ow.Bestand("schmied","ruestung")==1&&ow.ArbeitFrei("schmied")==384,"Rüstung Verbrauch");
   Check(ow.Bilanz()==null,"Wirtschaftsbilanz Rezepte");
   var owGeladen=Ortswirtschaft.Laden(ow.Speichern());
   Check(owGeladen!=null&&owGeladen.Bilanz()==null&&owGeladen.Bestand("schmied","werkzeug")==1&&owGeladen.Bestand("schmied","ruestung")==1,"Rezeptbestand nach Wirtschaftsladen");
   Check(!owGeladen.KannProduzieren("schmied","werkzeug",1)&&owGeladen.Grund=="erfahrung","Wirtschaftsladen ohne Berufsbindung sperrt");
   owGeladen.BerufsFreigabe=(akteur,beruf,stufe)=>f.BerufKann(akteur,beruf,stufe,out _);
   Check(owGeladen.Produzieren("schmied","eisen",1)&&owGeladen.KannProduzieren("schmied","werkzeug",1)&&owGeladen.Produzieren("schmied","werkzeug",1),"Berufsbindung nach Wirtschaftsladen");
   Check(owGeladen.Bilanz()==null,"Wirtschaftsbilanz nach Laden");
  }

  // Echte Sicherung und Wiederaufnahme aus dem Report.
  Ruhig();f.ausgabe.Clear();
  Check(Spielstand.Speichere(f,out string fehler),"Sicherung: "+fehler);
  Check(File.Exists(demo),"Sicherung im Prüfordner");
  var geladen=Spielstand.Lade(nr,out fehler,true);
  Check(geladen!=null&&fehler==null,"Laden: "+(fehler??""));
  var f2=new Fahrt(nr,0,2,stand:geladen);
  Check(f2.g.Bruch&&f2.Wirtschaft!=null&&f2.Wirtschaft.buch!=null&&f2.BerufsPruefung!=null&&f2.Wirtschaft.buch.BerufsFreigabe!=null,"Wirtschaft und Berufsbindung nach Laden");
  Check(f2.Berufsstufe("held","heiler")==2&&f2.Berufsstufe("held","schneider")==4&&f2.Berufsstufe("schmied","schmied")==6,"Berufsstufen nach Laden");
  Check(f2.TaschenBesitzt(1)&&f2.TaschenBesitzt(2)&&f2.s.taschenBesitz==6&&f2.s.tascheAktiv==2&&f2.s.TaschenKapazitaet==96,"Taschen nach Laden");
  Check(Gleich(Beutel(f2.s),Beutel(s))&&f2.s.splitter==s.splitter&&f2.s.fokusflaschen==s.fokusflaschen&&f2.s.staerkeflaschen==s.staerkeflaschen,"Beutel, Splitter und Tränke nach Laden");
  Check(Mathf.Abs(f2.s.staerkung-30f)<.01f,"Krafttrankwirkung nach Laden");
  Check(f2.s.Finde(neuJagd.id)!=null&&f2.s.aktiv[0]==neuJagd.id,"Ausrüstung nach Laden");
  Check(f2.Wirtschaft.buch.Bilanz()==null,"Bilanz nach Laden");
  int spN=f2.s.splitter,glN=f2.s.vorrat[0],foN=f2.s.fokusflaschen;
  f2.p.ort=f2.g.altar.P;f2.p.hp=f2.fx.hp;f2.k.gefahr=0;f2.p.trankzeit=0f;
  Check(f2.TrankBrauen(false),"Herstellung nach Laden");
  Check(f2.s.vorrat[0]==glN-1&&f2.s.splitter==spN-2&&f2.s.fokusflaschen==foN+1,"Verbrauch nach Laden");

  // Regelpfad der Berufsaktion: Abbruch, Sicherung, Fortsetzen und genau einmal buchen.
  {
   var fw=new Fahrt(nr2,0,2,157723);
   fw.p.ort=fw.MarktPosition(0);fw.p.hp=fw.fx.hp;fw.k.gefahr=0;
   Check(fw.WirtschaftAktivieren(),"Dorfwirtschaft für Regelpfad");
   var dW=fw.Wirtschaft;var wW=dW.buch;
   foreach(var m in fw.k.gegner){m.alarm=0;m.reiz=false;m.ort=new Vector2(400f,400f);m.heim=m.ort;}
   fw.p.ort=dW.Platz(0);fw.p.hp=fw.fx.hp;fw.k.gefahr=0;fw.k.heimkehr=0;
   Check(fw.WirtschaftArbeit(0),"Ernte starten");
   var job=fw.AktuelleBerufsaktion;
   Check(job!=null&&job.phase==1&&job.rolle=="ackerbauer"&&job.aktion=="ernten"&&!job.gebucht,"Ernteauftrag läuft");
   for(int i=0;i<60;i++)fw.Tick(Fahrt.Takt);
   Check(job.phase==1&&job.fortschritt>0f&&job.fortschritt<job.dauer,"Fortschritt ohne Buchung");
   Check(wW.Bestand("dorf.hof","getreide")==0&&Xp(fw.s,"held","ackerbauer")==0,"Vor Abbruch keine Buchung");
   Check(fw.BerufsaktionAbbrechen("Lehrlingsprobe Abbruch")&&job.phase==2&&job.grund=="Lehrlingsprobe Abbruch","Abbruch");
   for(int i=0;i<30;i++)fw.Tick(Fahrt.Takt);
   Check(job.phase==2&&wW.Bestand("dorf.hof","getreide")==0&&Xp(fw.s,"held","ackerbauer")==0,"Abbruch bucht nichts");
   Check(Spielstand.Speichere(fw,out string fehler2),"Sicherung Regelpfad: "+fehler2);
   Check(File.Exists(demo2),"Regelpfad-Sicherung im Prüfordner");
   var zw=Spielstand.Lade(nr2,out fehler2,true);
   Check(zw!=null&&fehler2==null,"Regelpfad laden: "+(fehler2??""));
   var fw2=new Fahrt(nr2,0,2,stand:zw);
   var job2=fw2.AktuelleBerufsaktion;
   Check(job2!=null&&job2.id==job.id&&job2.phase==2&&Mathf.Abs(job2.fortschritt-job.fortschritt)<.0001f,"Auftrag nach Laden");
   Check(fw2.BerufsPruefung!=null&&fw2.Wirtschaft!=null&&fw2.Wirtschaft.buch.Bilanz()==null,"Bindung und Bilanz nach Laden");
   fw2.p.ort=fw2.Wirtschaft.Platz(0);fw2.p.hp=fw2.fx.hp;fw2.k.gefahr=0;fw2.k.heimkehr=0;
   Check(fw2.BerufsaktionFortsetzen()&&job2.phase==1,"Fortsetzen nach Laden");
   int guard=0;while(job2.phase==1&&guard++<1000)fw2.Tick(Fahrt.Takt);
   Check(job2.phase==3&&job2.gebucht&&fw2.Wirtschaft.buch.Bestand("dorf.hof","getreide")==4,"Ernte abgeschlossen");
   var feldW=fw2.Wirtschaft.buch.Felder.Find(x=>x!=null&&x.Id==fw2.Wirtschaft.feld);
   Check(feldW!=null&&feldW.Zustand==1,"Feld abgeerntet");
   Check(Xp(fw2.s,"held","ackerbauer")==10&&fw2.Berufsstufe("held","ackerbauer")==1,"Ernte bucht 10 einmal");
   Check(fw2.Wirtschaft.buch.Bilanz()==null,"Bilanz nach Ernte");
   for(int i=0;i<40;i++)fw2.Tick(Fahrt.Takt);
   Check(fw2.Wirtschaft.buch.Bestand("dorf.hof","getreide")==4&&Xp(fw2.s,"held","ackerbauer")==10,"Keine Doppelbuchung");
  }

  Check(hauptVorher==(File.Exists(haupt)?File.ReadAllText(haupt):null),"Hauptprofil unverändert");
  Check(haupt2Vorher==(File.Exists(haupt2)?File.ReadAllText(haupt2):null),"Zweites Profil unverändert");
  int anforderungen=owGebunden+taschenGebunden+jagdRezepte;
  Check(!legacyLuecke&&anforderungen==20,"Alle 20 Grundrezepte berufsgebunden");
  Log("Lehrlingsprobe OK · 20 Grundrezepte, 20 Berufsanforderungen · 7 Ortswirtschaft / 4 Taschenwerk / 9 Jagdwerkbank · wiederholbare Wegtaschenarbeit zusätzlich");
  yield return null;
 }
}
}
