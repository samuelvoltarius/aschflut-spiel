using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
using Z=Aschflut.Haltbarkeitszahlen;
namespace Aschflut {
// O143 · Zustand der Ausrüstung: Anzeige am Stück, Warnung vor dem Wegfallen der Werte, Fenster zum Flicken.
// Regeln: Spiel/Haltbarkeit.cs, Geld und Material: Spiel/Flickkunde.cs, Handwerker: Spiel/Flickstelle.cs. In der gemeinsamen Welt: Menues/Netzflicken.cs
public partial class Ablauf {
 // Eine Zeile der Liste, für Alleinspiel und gemeinsame Welt gleich
 sealed class FlickPosten {
  public string name,preis,material,dauer;public int tausendstel;public bool waffe,inArbeit;public Action<float,float,float> bild;public IHaltbar was;public NetzFlickTeil teil;
 }
 static readonly string[] FlickBerufe={"schneider","schmied"},FlickReiter={"Schneider","Schmied"};
 int flickBeruf,flickWahl;string flickVon="",flickMeldung="";bool flickSchlecht;
 static int Prozent(int tausendstel)=>tausendstel<=0?0:Max(1,tausendstel/10); // wie am Server: 0 nur, wenn wirklich nichts mehr da ist
 static int ZustandFarbe(int t)=>t<Z.VollAb?Stil.Schlecht:t<=Z.Warnung?Gold:Wasser;
 // Ein kurzer Satz, was der Zustand gerade bedeutet
 static string ZustandSatz(int t,bool waffe)=>t>=Z.Voll?"Heil":
  t<=0?waffe?"Trifft schwächer, ist aber nicht verloren":"Zählt nicht, bis es geflickt ist":
  t<Z.VollAb?waffe?"Trifft nur noch mit "+Z.Waffenkraft(t)/10+" % Kraft":"Zählt nur noch zu "+Z.Zwanzigstel(t)*100/Z.Schritte+" %":
  t<=Z.Warnung?"Bald flicken":"Gut in Schuss";
 void Zustandsbalken(int t,float x,float y,float b,float h=6){u.Balken(x,y,b,h,t/(float)Z.Voll,ZustandFarbe(t));}

 // ------------------------------------------------ Tasche und Figur
 // Im Raster nur, wenn etwas zu tun ist
 void ZustandMarke(IHaltbar a,float x,float y,float b){
  int t=a.Tausendstel;if(t>Z.Warnung)return;
  u.Balken(x+6,y+b-9,b-12,4,Max(.06f,t/(float)Z.Voll),ZustandFarbe(t));
  if(t<=0)u.Symbol("warnung",x+b-12,y+b-20,7,Stil.Schlecht);
 }
 // In der Beschreibung immer, klein und ruhig
 float ZustandZeile(Fund a,float x,float y,float b){
  if(!Haltbarkeit.Betrifft(a))return y;int t=a.Tausendstel;
  u.Wort("Zustand",x,y,14,Text);u.Wort(Prozent(t)+" %",x+b,y,15,t<=Z.Warnung?ZustandFarbe(t):Elfen,1,2);
  float links=u.Breite("Zustand",14)+14,rechts=u.Breite("100 %",15,1)+12;Zustandsbalken(t,x+links,y-3,b-links-rechts);
  if(t>Z.Warnung)return y+18;
  float ab=22*(1+.5f*Clamp01(u.textSkala-1));u.Wort(ZustandSatz(t,false),x,y+ab,14,ZustandFarbe(t),1,0,0,1,b);return y+ab*2+8;
 }
 // Die Waffe ist kein Fund, deshalb steht sie als eigene Kachel an der Figur
 void WaffenKachel(float x,float y,float b){
  var a=fahrt.Waffe;if(a==null)return;int t=a.Tausendstel;const float h=44;
  u.NeunTeil("KnopfFlaeche",x,y,b,h,5,.25f,0x0e0b10,.95f,.95f,0x070609);
  WaffenBild(a.kennung,x+4,y+4,36,WaffenStufe);
  u.Wort(Fahrt.FlickName(a),x+48,y+12,13,Elfen,0,0,0,1,b-54);
  u.Wort(Prozent(t)+" %",x+b-8,y+33,13,t<=Z.Warnung?ZustandFarbe(t):Text,1,2);
  Zustandsbalken(t,x+48,y+31,b-62-u.Breite("100 %",13,1),4);
  u.NeunTeil("KnopfRahmen",x-1,y-1,b+2,h+2,6,.25f,t<=Z.Warnung?ZustandFarbe(t):Linie,.7f);
 }
 // Drei Modelle je Klasse, das Bild zeigt das getragene. Dieselbe Rechnung wie für die Figur in Reisende.cs
 static readonly string[] WaffenBilder={"glockenhueter","wildhueter","flutrufer","schattenklinge","spielmann"};
 int WaffenStufe=>Klassenwaffen.Stufe(fahrt.s.Getragen(0)?.rank??1);
 // Bild aus dem Modell: Gegenstaende/waffe_<Kennung>_<Stufe>.png, gerechnet und zugeschnitten mit tools/waffenbilder
 void WaffenBild(string kennung,float x,float y,float g,int stufe){
  if(EigenesBild("waffe_"+kennung+"_"+stufe,x,y,g))return;int i=Array.IndexOf(new[]{"magie","bogen","krieger"},kennung);
  if(i>=0&&EigenesBild("start_waffe_"+i,x,y,g))return;
  u.Grund(x,y,g,g,0x0e0b10,.8f);u.Rahmen(x,y,g,g,Linie,.6f);u.Symbol("amboss",x+g*.5f,y+g*.5f,g*.3f,Stil.Bronze);
 }
 // Etwas ist angeschlagen: Der Knopf im Inventar tritt hervor
 bool FlickDran{get{var f=fahrt;for(int i=0;i<Haltbarkeit.Plaetze;i++){var a=f.s.Getragen(i);if(a!=null&&a.Tausendstel<=Z.Warnung)return true;}var w=f.Waffe;return w!=null&&w.Tausendstel<=Z.Warnung;}}

 // ------------------------------------------------ Warnung
 // Nie im Kampf und je Stück nur beim Überschreiten der Schwelle, nicht dauernd.
 bool flickAn=!Test;Fahrt flickFahrt;readonly List<IHaltbar> flickWarten=new List<IHaltbar>();readonly Queue<string> flickSaetze=new Queue<string>();[System.NonSerialized] string flickGezeigt;[System.NonSerialized] float flickGezeigtAb;
 void FlickAnmelden(){
  if(!flickAn||flickFahrt==fahrt)return;flickFahrt=fahrt;flickWarten.Clear();flickSaetze.Clear();flickGezeigt=null;
  fahrt.ZustandEreignis-=FlickGemeldet;fahrt.ZustandEreignis+=FlickGemeldet;fahrt.FlickOeffnen=b=>{if(fenster!=""||fahrt.p.hp<=0)return false;FlickFenster(b);return true;};
 }
 static bool Unterschritten(int vor,int nach)=>vor>Z.Warnung&&nach<=Z.Warnung||vor>0&&nach<=0;
 void FlickGemeldet(Zustandswechsel w){
  if(w.grund=="geflickt"){flickWarten.Remove(w.was);return;}
  if(Unterschritten(RoundToInt(w.vorher*Z.Voll),w.was.Tausendstel)&&!flickWarten.Contains(w.was))flickWarten.Add(w.was);
 }
 static void FlickWarnung(List<(string name,int t,bool waffe)> was,Queue<string> saetze){
  string bald="",durch="",stumpf="";void Dazu(ref string s,string n)=>s+=(s==""?"":", ")+n;
  foreach(var a in was)if(a.t>0)Dazu(ref bald,a.name+" "+Prozent(a.t)+" %");else if(a.waffe)Dazu(ref stumpf,a.name);else Dazu(ref durch,a.name);
  if(durch!="")saetze.Enqueue("Zerschlissen: "+durch+". Zählt erst wieder, wenn es geflickt ist.");
  if(stumpf!="")saetze.Enqueue("Ganz abgenutzt: "+stumpf+". Trifft schwächer, ist aber nicht verloren.");
  if(bald!="")saetze.Enqueue("Bald flicken: "+bald+". Unter 30\u00a0% schwächer.");
 }
 // Verdrängt eine andere Meldung die Warnung in den ersten Sekunden, kommt sie danach noch einmal
 void FlickNachhalten(){
  if(flickGezeigt==null)return;bool kurz=uiZeit-flickGezeigtAb<3;if(kurz&&meldung==flickGezeigt)return;
  if(kurz)flickSaetze.Enqueue(flickGezeigt);flickGezeigt=null;
 }
 void FlickZeigen(){if(flickSaetze.Count==0||uiZeit<meldungBis)return;flickGezeigt=flickSaetze.Dequeue();flickGezeigtAb=uiZeit;Melde(flickGezeigt,6);}
 void FlickWache(){
  FlickAnmelden();FlickNachhalten();if(!flickAn||HudKampf||fahrt.probe||fahrt.p.hp<=0)return;
  if(flickWarten.Count>0){var l=new List<(string,int,bool)>();foreach(var a in flickWarten)if(a.Tausendstel<=Z.Warnung)l.Add((Fahrt.FlickName(a),a.Tausendstel,a is Waffenstand));flickWarten.Clear();FlickWarnung(l,flickSaetze);}
  FlickZeigen();
 }

 // ------------------------------------------------ Fenster
 void FlickFenster(string beruf=null){
  var f=fahrt;string von=fenster=="sack"||fenster=="schmiede"?fenster:"";flickMeldung="";flickSchlecht=false;flickWahl=0;
  if(beruf==null){ // öffnet dort, wo am meisten zu tun ist
   int best=Z.Voll;beruf=FlickBerufe[0];foreach(var a in FlickListe())if(a.Tausendstel<best){best=a.Tausendstel;beruf=f.FlickpreisVon(a).beruf;}}
  flickBeruf=Max(0,Array.IndexOf(FlickBerufe,beruf));Fenster("flicken");flickVon=von;
 }
 List<IHaltbar> FlickListe(){var l=new List<IHaltbar>();for(int i=0;i<Haltbarkeit.Plaetze;i++){var a=fahrt.s.Getragen(i);if(Haltbarkeit.Betrifft(a))l.Add(a);}if(fahrt.Waffe!=null)l.Add(fahrt.Waffe);return l;}
 static string FlickMuenzen(int n)=>n==1?"1 Münze":n+" Münzen";
 static string FlickStunden(float h){float r=Max(.5f,Round(h*2)/2);return r==.5f?"½ Stunde":r==1?"1 Stunde":r.ToString("0.#",System.Globalization.CultureInfo.GetCultureInfo("de-DE"))+" Stunden";}
 void FlickSage(string text,bool gut){flickMeldung=text;flickSchlecht=!gut;if(gut&&!Speichern())flickMeldung+=" Sicherung offen.";}
 void Flickseite(){
  var f=fahrt;var alle=FlickListe();var posten=new List<FlickPosten>();var stelle=f.FlickStelle(FlickBerufe[flickBeruf]);
  int[] offen=new int[2];
  foreach(var a in alle){
   var p=f.FlickpreisVon(a);int b=Max(0,Array.IndexOf(FlickBerufe,p.beruf));bool noetig=a.Tausendstel<Fahrt.FlickAb;if(noetig)offen[b]++;if(b!=flickBeruf)continue;
   var r=f.FlickRechnen(new List<IHaltbar>{a});int preis=f.FlickEndpreis(r);var fund=a as Fund;var waffe=a as Waffenstand;string ware=Fahrt.FlickWaren(r);
   posten.Add(new FlickPosten{was=a,waffe=waffe!=null,tausendstel=a.Tausendstel,name=fund!=null?fund.name:Fahrt.FlickName(a),inArbeit=stelle!=null&&stelle.Hat(a),
    preis=!noetig?"–":preis==0?"umsonst":FlickMuenzen(preis),material=!noetig?"–":ware==""?"keins":ware,dauer=!noetig?"–":FlickStunden(p.stunden),
    bild=(x0,y0,g)=>{if(fund!=null)Fundbild(fund,x0,y0,g);else WaffenBild(waffe.kennung,x0,y0,g,WaffenStufe);}});
  }
  if(!FlickRahmen("Zustand der Ausrüstung",false,posten,offen,FlickMuenzen(f.Markt.muenzen),out float x,out float y,out var w))return;
  // Links der Handwerker
  const float lb=596,ph=214;float py=y+458,rx=x+612,rb=404;
  string wer=flickBeruf==0?"Beim Schneider":"Beim Schmied";
  var was=new List<IHaltbar>();foreach(var a in posten)if(a.tausendstel<Fahrt.FlickAb)was.Add(a.was);
  var rechnung=f.FlickRechnen(was);int alles=f.FlickEndpreis(rechnung),geld=f.Markt.muenzen;bool da=stelle!=null&&stelle.Da,laeuft=stelle!=null&&stelle.Laeuft;
  string satz;int ton=Text;
  if(flickMeldung!=""){satz=flickMeldung;ton=flickSchlecht?Stil.Schlecht:Stil.Gut;}
  else if(laeuft){satz=stelle.Stand;ton=stelle.Fertig?Wasser:Gold;}
  else if(was.Count==0)satz=flickBeruf==0?"Hier hat der Schneider nichts zu tun.":"Hier hat der Schmied nichts zu tun.";
  else if(stelle==null){satz="Die Schmiedin nimmt noch keine Aufträge an. Der Notbehelf geht überall.";ton=Gold;}
  else if(!da){satz=flickBeruf==0?"Sprich den Schneider im Dorf an, dann nimmt er deine Sachen an.":"Sprich die Schmiedin im Dorf an, dann nimmt sie deine Sachen an.";ton=Gold;}
  else if(geld<alles){satz="Für alles fehlen dir "+FlickMuenzen(alles-geld)+".";ton=Stil.Schlecht;}
  else if(stelle.Fehlt(rechnung) is string mangel){satz="Alles zusammen kostet "+(alles==0?"nichts":FlickMuenzen(alles))+". "+mangel;ton=Gold;}
  else satz="Alles zusammen kostet "+(alles==0?"nichts":FlickMuenzen(alles))+". Material ist dabei, die Stücke behältst du an.";
  FlickTafel(wer,satz,ton,x,py,lb,ph);
  float ky=py+ph-58,kb=(lb-42)*.5f;
  if(laeuft){if(u.Knopf("Abholen",x+14,ky,kb,44,stelle.Fertig&&da,stelle.Fertig&&da)){bool ok=stelle.Abholen(out var rede);FlickSage(rede,ok);}}
  else{
   bool frei=da&&was.Count>0;int einzel=0;bool dran=w!=null&&w.tausendstel<Fahrt.FlickAb;if(dran)einzel=f.FlickEndpreis(f.FlickRechnen(new List<IHaltbar>{w.was}));
   if(u.Knopf("Alles flicken",x+14,ky,kb,44,frei&&geld>=alles,frei&&geld>=alles)){bool ok=stelle.Beauftragen(was,out var rede);FlickSage(rede,ok);return;}
   if(u.Knopf("Nur dieses Stück",x+28+kb,ky,kb,44,false,frei&&dran&&geld>=einzel)){bool ok=stelle.Beauftragen(new List<IHaltbar>{w.was},out var rede);FlickSage(rede,ok);return;}
  }
  // Rechts: selbst Hand anlegen
  bool belegt=w!=null&&w.inArbeit;string grund="";bool selbst=w!=null&&!belegt&&f.FlickSelbstGeht(w.was,out grund);bool behelf=w!=null&&!belegt&&f.BehelfMoeglich(w.was);
  if(belegt)grund="Dieses Stück ist schon in Auftrag.";
  if(behelf&&!selbst)grund="Der Notbehelf ist umsonst und bringt es auf 20\u00a0%.";
  FlickTafel("Selbst",grund,selbst||behelf?Wasser:Text,rx,py,rb,ph);
  float sb=(rb-42)*.5f;
  if(u.Knopf("Selbst flicken",rx+14,ky,sb,44,false,selbst,1,14)){bool ok=f.FlickenSelbst(w.was,out var g);int jetzt=w.was.Tausendstel;FlickSage(!ok?g:jetzt>=Z.Voll?w.name+" ist wieder heil.":w.name+" ist geflickt, Zustand "+Prozent(jetzt)+" %.",ok);}
  if(u.Knopf("Notbehelf",rx+28+sb,ky,sb,44,behelf&&!selbst&&!(da&&!laeuft&&was.Count>0&&geld>=alles),behelf,1,14)){bool ok=f.BehelfFlicken(w.was);FlickSage(ok?w.name+" hält notdürftig.":"Das geht gerade nicht.",ok);}
 }
 void FlickTafel(string titel,string satz,int ton,float x,float y,float b,float h){
  u.Mulde(x,y,b,h);float z=Clamp01(u.textSkala-1);u.Wort(titel,x+16,y+26+4*z,19,Elfen,4,0,0,1,b-32);
  if(!string.IsNullOrEmpty(satz))u.Absatz(satz,x+16,y+58+14*z,b-32,15,ton,0,1.32f);
 }
 // Kopf, Reiter und Liste. false: das Fenster wurde verlassen.
 bool FlickRahmen(string rubrik,bool netz,List<FlickPosten> l,int[] offen,string geld,out float x,out float y,out FlickPosten w){
  const float b=1080,h=700;x=Platte(rubrik,"Flicken",b,h,out y,false);w=null;
  if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){Fenster(flickVon);return false;}
  x+=32;
  string[] reiter={FlickReiter[0]+(offen[0]>0?"   ·   "+offen[0]:""),FlickReiter[1]+(offen[1]>0?"   ·   "+offen[1]:"")};
  int neu=u.Reiter(reiter,flickBeruf,x,y+118,420,40);if(neu!=flickBeruf){flickBeruf=neu;flickWahl=0;flickMeldung="";return false;}
  u.Wort("Du hast "+geld,x+1012,y+138,15,Gold,1,2,0,1,420);
  float ky=y+177;const float w0=1016,rh=250,zh=62;
  u.Wort("Zustand",x+392,ky,13,Gold,1);u.Wort("Preis",x+596,ky,13,Gold,1);u.Wort("Material",x+726,ky,13,Gold,1);u.Wort("Arbeit",x+894,ky,13,Gold,1);
  flickWahl=Clamp(flickWahl,0,Max(0,l.Count-1));float ly=y+192;
  RolleMitStick("flicken");float zy=u.Rolle("flicken",x,ly,w0,rh);
  for(int i=0;i<l.Count;i++,zy+=zh){
   if(zy<=ly-zh||zy>=ly+rh)continue;var a=l[i];int t=a.tausendstel;float z=Clamp01(u.textSkala-1);
   if(u.Zeile(x,zy,w0,zh-4,i==flickWahl)){if(i!=flickWahl)flickMeldung="";flickWahl=i;}
   a.bild(x+8,zy+6,46);float m=zy+29;
   u.Wort(a.name,x+66,zy+19-2*z,15,Elfen,1,0,0,1,314);
   u.Wort(a.inArbeit?"In Auftrag, du trägst es weiter":ZustandSatz(t,a.waffe),x+66,zy+41+3*z,13,a.inArbeit?Gold:t<=Z.Warnung?ZustandFarbe(t):Text,0,0,0,1,314);
   Zustandsbalken(t,x+392,m-4,166-u.Breite("100 %",15,1),8);u.Wort(Prozent(t)+" %",x+572,m,15,t<=Z.Warnung?ZustandFarbe(t):Elfen,1,2);
   u.Wort(a.preis,x+596,m,14,Elfen,0,0,0,1,114);u.Wort(a.material,x+726,m,14,Elfen,0,0,0,1,158);u.Wort(a.dauer,x+894,m,14,Elfen,0,0,0,1,114);
  }
  if(l.Count==0&&!(netz&&netzFlick==null))u.Wort("Du trägst nichts, was "+(flickBeruf==0?"der Schneider":"der Schmied")+" ausbessert.",x+w0*.5f,ly+rh*.4f,17,Text,4,1,0,1,w0-40);
  u.RollEnde(zy);w=l.Count>0?l[flickWahl]:null;return true;
 }
}
}
