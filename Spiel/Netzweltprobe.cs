using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// --oberflaechenprobe --teil netzwelt: Klassenwahl, Warteanzeige, Versunkene Mühle, Klassenkraft und Zahlen über Schildern (O84, O89, O93, O96, O109, O111).
// --hilfeprobe --nurwelt: dasselbe gegen den Prüfserver, mit einer Flutruferin und einer künstlich langsamen Platte.
public partial class Ablauf {
 IEnumerator Netzweltseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll){
  var r=fahrt;
  // Zahlen steigen über das Schild
  var stelle=new Vector2(640,400);hudAlt.Clear();schilder.Clear();schilder.Add(new Rect(560,370,160,24));schilder.Add(new Rect(560,342,160,24));
  foreach(var hoehe in new[]{440f,400f,382f,360f,330f}){
   var a=new Anzeige{text="+150 EP"};var v=new Vector2(640,hoehe);ZahlAusweichen(a,ref v);
   var bahn=Rect.MinMaxRect(v.x-40,v.y-63-13,v.x+40,v.y+13);bool frei=true;foreach(var q in schilder)frei&=!q.Overlaps(bahn);Soll(frei,"Zahl ab "+hoehe+" bleibt neben den Schildern: "+v.y.ToString("0"));
  }
  {var v=new Vector2(900,400);ZahlAusweichen(new Anzeige{text="12"},ref v);Soll(v==new Vector2(900,400),"ohne Schild bleibt die Zahl, wo sie war");}
  yield return Seite("zahl_ueber_schild",()=>{Fenster("");r.k.beute.Clear();r.k.gegner.Clear();r.k.gefahr=0;r.Fall(r.p.ort+new Vector2(1.2f,1.2f),2,2,3);Bildgang(.016f);var o=r.k.beute[0].ort;zahlen.Clear();zahlen.Add(new Anzeige{ort=r.g.Szene(o,.5f),ton=0xc3bbff,text="+150 EP",ende=r.k.zeit+.8f});},()=>{zahlen.Clear();r.k.beute.Clear();});
  // Warteanzeige
  Fenster("");weltprobeTemporaer=true;weltprobeName="Runa";weltprobeRolle="flutrufer";var netz=weltprobeLeitung=new Weltleitung();netz.Pruefstand(7);
  var ich=new NetzFigur{id=7,name="Runa",art="held",rolle="flutrufer",form="w",hp=84,maxhp=110,herkunft=2,aktion="ruhe"};
  void Hin(Vector2 o){r.p.ort=o;ich.x=o.x;ich.z=o.y;netz.Pruefbild(ich);}
  Hin(r.p.ort);int Ausgang(){int n=0;while(netz.Pruefausgang(out _))n++;return n;}
  void Antwort(string typ,int nr,string text)=>NetzMeldung("{\"typ\":\""+typ+"\",\"nr\":"+nr+",\"text\":\""+text+"\"}");
  string stand="{\"typ\":\"stand\",\"id\":7,\"ort\":0,\"gold\":40}";NetzMeldung(stand);
  hilfeAus.Clear();hilfeOffen=null;netzKraftGefragt=true;Ausgang();
  bool Bucht()=>NetzSende("gruenden","{\"typ\":\"gruenden\",\"name\":\"Birkenau\"}");
  Soll(Bucht()&&netzHinweis==NetzSpeichert,"Buchung zeigt sofort „"+netzHinweis+"“");int nr=netzWarteNr;
  Soll(!Bucht()&&Ausgang()==1,"solange sie offen ist, geht keine zweite hinaus");
  void Vor(float s){netzSeit-=s;netzFrist-=s;NetzWarteTick();}
  Vor(6);Soll(netzAusstehend!=""&&netzHinweis==NetzSpeichert,"nach 6 s kein Fehler: "+netzHinweis);
  Vor(14);Soll(netzAusstehend!=""&&netzHinweis==NetzSpeichertNoch,"nach 20 s: "+netzHinweis);
  yield return Seite("speichert_noch",()=>{Fenster("");Fenster("netz");netzRegister=1;netzOrtName="Birkenau";nameText="Birkenau";nameFrage="ortBirkenau";nameAntwort=new NameAntwort{name="Birkenau",frei=true};},null);
  Antwort("ok",nr,"Birkenau gegründet.");Soll(netzAusstehend==""&&netzHinweis=="Birkenau gegründet.","späte Antwort wird normal gemeldet: "+netzHinweis);
  Bucht();nr=netzWarteNr;Vor(61);Soll(netzAusstehend==""&&netzHinweis==NetzUngewiss,"nach einer Minute: "+netzHinweis);Ausgang();
  yield return Seite("speichert_ungewiss",null,null);
  Antwort("ok",nr,"Birkenau gegründet.");Soll(netzHinweis=="Doch noch gebucht: Birkenau gegründet."&&Ausgang()==0,"sehr späte Antwort: "+netzHinweis);
  Bucht();nr=netzWarteNr;Vor(61);Bucht();int zwei=netzWarteNr;Antwort("fehler",nr,"Der Platz ist belegt.");Soll(netzAusstehend!=""&&netzHinweis.StartsWith("Nicht gebucht"),"späte Absage gibt den neuen Auftrag nicht frei: "+netzHinweis);Antwort("ok",zwei,"Fertig.");
  NetzSende("schlag","{\"typ\":\"schlag\",\"ziel\":9}");Vor(5.5f);Soll(netzAusstehend==""&&netzHinweis!=NetzUngewiss,"Schlag gibt nach 5 s wieder frei: "+netzHinweis);
  hilfeTakt=0;hilfeMeldung="";HilfeSende("ticketNeu",NetzJson("ticketNeu"));HilfeTick();int hnr=hilfeNr;hilfeSeit-=20;HilfeTick();Soll(hilfeOffen!=null&&!hilfeSchlecht&&hilfeMeldung==NetzSpeichertNoch,"Ticket wartet: "+hilfeMeldung);
  hilfeFrist=0;HilfeTick();Soll(hilfeOffen==null&&hilfeSchlecht,"Ticket ohne Antwort: "+hilfeMeldung);Antwort("ok",hnr,"Ticket angelegt.");Soll(!hilfeSchlecht,"Ticket kam doch an, der Fehler verschwindet");
  NetzOffenMerken();Soll(!NetzWiederDa().Contains("offen"),"Rückkehr ohne offenen Auftrag");Bucht();NetzOffenMerken();var da=NetzWiederDa();Soll(da.Contains("nach"),"Rückkehr mit offenem Auftrag: "+da);netzAusstehend="";
  // Ort gründen mit Einladung: unzulässiger, vergebener und freier Name
  NetzMeldung("{\"typ\":\"einladung\",\"ort\":4,\"name\":\"Neuhain\",\"von\":2}");
  void Name(string n,string grund){Fenster("");Fenster("netz");netzRegister=1;netzOrtName=nameText=n;nameFrage="ort"+n;nameAntwort=new NameAntwort{name=n,frei=grund=="",grund=grund};netzHinweis="";}
  yield return Seite("gruenden_unzulaessig",()=>Name("Admin","Dieser Name ist nicht erlaubt. Er könnte mit der Spielleitung verwechselt werden."),null);
  yield return Seite("gruenden_vergeben",()=>Name("Schmiedewacht","Ein Ort mit diesem oder einem sehr ähnlichen Namen besteht schon."),null);
  yield return Seite("gruenden_frei",()=>Name("Birkenau",""),null);
  // Mühle
  string Tafel(bool odo,bool beute,int s0,int s1,int s2)=>"{\"typ\":\"muehleTafel\",\"hochwasser\":"+(odo?"true":"false")+",\"mueller\":"+(odo?"true":"false")+",\"beuteFrei\":"+(beute?"true":"false")+",\"volleEp\":3,\"grade\":["+string.Join(",",Array.ConvertAll(new[]{(0,"Normal",s0),(1,"Schwer",s1),(2,"Flutnacht",s2)},g=>"{\"grad\":"+g.Item1+",\"name\":\""+g.Item2+"\",\"siege\":"+g.Item3+",\"best\":"+(g.Item3>0?742-g.Item1*31:0)+"}"))+"],\"lauf\":null,\"keil\":0}";
  Fenster("");hilfeAus.Clear();hilfeOffen=null;hilfeMeldung="";var tor=r.MuehlenEingang(out var blick);Hin(tor+blick*4);Ausgang();
  Soll(NetzMuehleNah,"am Eingang meldet sich die Tafel");
  yield return Seite("hud_tafel",()=>{for(int i=0;i<20;i++)Bildgang(.016f);},null);
  Prueftaste(KeyCode.E);Soll(fenster=="muehlenkunde","E öffnet die Tafel");
  yield return Seite("muehle_laden",null,null);
  yield return Seite("muehle_vermisst",()=>NetzMeldung(Tafel(false,true,0,0,0)),null);
  Prueftaste(KeyCode.Escape);Soll(fenster=="","Esc schließt die Tafel");
  NetzMeldung("{\"typ\":\"muehleSieg\",\"grad\":1,\"dauer\":700,\"beteiligt\":true,\"odoZurueck\":false,\"siegeVorher\":0,\"siegeVorherImGrad\":0}");
  NetzMeldung("{\"typ\":\"muehleErinnerung\",\"mueller\":true,\"stuecke\":[false,true,false],\"neu\":1,\"kunde\":true}");
  Soll(muehleSaetze.Count==2&&odoDa,"Sieg: Odo und Fund, die Kunde nicht doppelt: "+muehleSaetze.Count);
  yield return Seite("hud_odo",()=>{for(int i=0;i<40;i++){r.p.ort=tor+blick*4;Bildgang(.016f);}},null);
  Soll(muehleSaetze.Count==1,"Sätze kommen nacheinander");meldungBis=0;
  yield return Seite("hud_erinnerung",null,null);meldungBis=0;muehleSaetze.Clear();
  NetzMeldung("{\"typ\":\"muehleErinnerung\",\"mueller\":true,\"stuecke\":[false,true,false],\"neu\":-1,\"kunde\":false}");Soll(muehleSaetze.Count==0,"beim Anmelden bleibt es still");
  NetzMeldung("{\"typ\":\"muehleErinnerung\",\"mueller\":true,\"stuecke\":[false,false,false],\"neu\":-1,\"kunde\":true}");Soll(muehleSaetze.Count==1,"Unbeteiligte erfahren von Odo");muehleSaetze.Clear();
  yield return Seite("muehle_odo",()=>{Fenster("");NetzMuehleOeffnen();NetzMeldung(Tafel(true,false,2,1,0));},()=>Fenster(""));
  // Offener Lauf und Rückfrage: immer nur ein hervorgehobener Knopf
  string Lauf(string l)=>Tafel(false,true,2,1,0).Replace("\"lauf\":null","\"lauf\":"+l);
  yield return Seite("muehle_lauf",()=>{Fenster("");NetzMuehleOeffnen();NetzMeldung(Lauf("{\"grad\":1,\"drin\":0,\"kampf\":false,\"gewonnen\":false}"));},null);
  Ausgang();Soll(ProbeKlick("Neu beginnen")&&muehleSicher&&Ausgang()==0,"„Neu beginnen“ fragt erst nach");
  yield return Seite("muehle_rueckfrage",null,null);
  Soll(ProbeKlick("Doch nicht")&&!muehleSicher&&Ausgang()==0,"„Doch nicht“ lässt den Lauf stehen");Fenster("");
  foreach(var z in Netzraumseiten(Seite,Soll,ich,netz,Hin))yield return z;
  foreach(var z in Netzsucheseiten(Seite,Soll,netz))yield return z;
  foreach(var z in Miteinanderseiten(Seite,Soll,netz))yield return z;
  foreach(var z in Netzwegseiten(Seite,Soll,ich,netz,Hin))yield return z;
  foreach(var z in Netztierseiten(Seite,Soll,ich,netz,Hin))yield return z;
  foreach(var z in Netzschildseiten(Seite,Soll,ich,netz,Hin))yield return z;
  // Klassenkraft
  hilfeAus.Clear();hilfeOffen=null;Hin(tor+blick*30);
  foreach(var (rolle,name,l0,l1,l2,tief,hoch,ruhe,wert) in new[]{("flutrufer","Flutstand","Ebbe","Mitte","Flut",30f,70f,50f,82f),("glockenhueter","Klang","still","klingt","voll",30f,70f,0f,45f)}){
   weltprobeRolle=ich.rolle=rolle;NetzKraftLoeschen();netzKraftGefragt=true;
   NetzMeldung("{\"typ\":\"wege\",\"klasse\":\""+rolle+"\",\"kraft\":{\"name\":\""+name+"\",\"text\":\"\",\"lagen\":[\""+l0+"\",\""+l1+"\",\""+l2+"\"],\"marken\":["+tief+","+hoch+"],\"ruhe\":"+ruhe+",\"ruecklauf\":8}}");
   NetzMeldung("{\"typ\":\"wegstand\",\"stand\":"+wert+",\"ruhend\":false}");Soll(netzKraft!=null&&netzKraftStand==wert,"Stand gelesen: "+name);
   yield return Seite("hud_"+rolle,()=>{for(int i=0;i<10;i++)Bildgang(.016f);},null);
  }
  // Takt mit Schlagzeichen, Schatten mit Nebel und Gift
  foreach(var (rolle,kraft,lage,ansicht) in new[]{
   ("spielmann","\"name\":\"Takt\",\"text\":\"\",\"lagen\":[\"Auftakt\",\"Refrain\",\"Tusch\"],\"marken\":[60,90],\"ruhe\":0,\"ruecklauf\":14,\"schlag\":1.2,\"fenster\":0.2,\"sinken\":[5,14]","\"stand\":72,\"ruhend\":false,\"schlag\":0.6","hud_spielmann"),
   ("schattenklinge","\"name\":\"Schatten\",\"text\":\"\",\"lagen\":[\"Im Licht\",\"Zwielicht\",\"Im Schatten\"],\"marken\":[35,70],\"ruhe\":0,\"ruecklauf\":10,\"verbrauch\":40,\"rest\":30","\"stand\":76,\"ruhend\":false,\"nebel\":4","hud_schattenklinge")}){
   weltprobeRolle=ich.rolle=rolle;NetzKraftLoeschen();netzKraftGefragt=true;netzWegProben=NetzWegProben;
   NetzMeldung("{\"typ\":\"wege\",\"klasse\":\""+rolle+"\",\"kraft\":{"+kraft+"}}");NetzMeldung("{\"typ\":\"wegstand\","+lage+"}");
   if(rolle=="spielmann"){Soll(Mathf.Abs(NetzSchlagPhase()-.5f)<.03f,"Schlag in 0,6 s: Phase "+NetzSchlagPhase());float v=netzKraftStand;NetzKraftTick(.5f);Soll(Mathf.Abs(v-netzKraftStand-7)<.01f,"Takt sinkt über der Marke um 14 je Sekunde");NetzMeldung("{\"typ\":\"wegstand\","+lage+"}");}
   yield return Seite(ansicht,()=>{for(int i=0;i<6;i++)Bildgang(.016f);},null);
  }
  NetzMeldung("{\"typ\":\"gegnerlage\",\"quelle\":901,\"gift\":3,\"giftRest\":8,\"rein\":2,\"reinRest\":6,\"langsam\":2}");Soll(NetzLageText(901)=="Vergiftet 3  ·  Geläutert 2  ·  Verlangsamt","Lage des Gegners: "+NetzLageText(901));Soll(NetzLageText(902)=="","ohne Meldung kein Zeichen");
  weltprobeRolle=ich.rolle="glockenhueter";NetzMeldung("{\"typ\":\"wegstand\",\"stand\":40}");
  NetzMeldung("{\"typ\":\"wegstand\",\"bann\":1}");Soll(netzKraftStand>0,"Stand ohne Zahl ändert nichts");
  // Klassenwahl; fehlende Klassen prüft zusätzlich Seite() auf jeder Ansicht
  weltprobeLeitung=null;NetzZustandLoeschen();weltprobeTemporaer=false;Fenster("");
  var kennungen=new HashSet<string>();foreach(var k in Netzklassen.Alle){kennungen.Add(k.Kennung);Soll(k.Art.Fertig&&Netzklassen.Stil(k.Kennung)>=0&&k.Weite>0&&k.Pause>0,"Klasse vollständig: "+k.Name);}
  Soll(kennungen.Count==8&&!Netzklassen.Gilt("")&&!Netzklassen.Gilt(null),"genau die acht freigegebenen Klassen: "+string.Join(", ",kennungen));
  ZumTitel();netzTitelSchau=true;titelUntermenu=3;netzTitelTab=0;netzTitelName="Mirane";netzTitelInfo="";Bildgang(.016f);Bildgang(.016f);
  for(int i=0;i<Netzklassen.Alle.Length;i++){int j=i;yield return Seite("wahl_"+Netzklassen.Alle[i].Kennung,()=>{Soll(ProbeKlick(Netzklassen.Alle[j].Name)&&netzTitelRolle==j,"Klick wählt "+Netzklassen.Alle[j].Name);},null);}
  netzTitelKonten=Array.ConvertAll(Netzklassen.Alle,k=>new Netzkonto.Eintrag{name="Figur "+k.Name,rolle=k.Kennung,form="w",figur=1});
  yield return Seite("wahl_gespeichert",()=>{netzTitelTab=1;netzTitelWahl=3;},null);
  netzTitelSchau=false;netzTitelRolle=0;netzTitelKonten=new Netzkonto.Eintrag[0];titelUntermenu=0;
 }
 // Prüfserver: Runa (Flutrufer) steht am Stauwerk und hat zwei Siege; die Datei „bremse“ macht dessen Platte langsam.
 IEnumerator NetzweltEcht(Func<string,string,string,IEnumerator> Rein,Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll){
  string bremse=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Arg("--hilfekarte")),"bremse");
  yield return Rein("Runa","flutrufer","w");
  yield return Warte(()=>netzKraft!=null&&hilfeOffen==null,15);Soll(netzKraft!=null&&netzKraft.name!="","Klassenkraft vom Server: "+netzKraft?.name+", "+(netzKraft==null?"":string.Join("/",netzKraft.lagen)));
  var steh=fahrt.MuehlenEingang(out var blick)+blick*3.2f;Log("Eingang der Mühle: davor "+steh);Soll(odoDa,"Odo ist zurück (Meldung beim Beitritt)");Soll(NetzMuehleNah,"steht am Stauwerk, "+fahrt.p.ort);
  for(int i=0;i<90;i++){Bildgang(.016f);yield return null;}yield return Beleg("echt_odo");
  Prueftaste(KeyCode.E);yield return Warte(()=>muehleTafel!=null&&hilfeOffen==null,15);Soll(fenster=="muehlenkunde"&&muehleTafel!=null&&muehleTafel.grade.Length==3&&muehleTafel.grade[0].siege==2,"Tafel vom Server: "+(muehleTafel==null?"nichts":string.Join(", ",Array.ConvertAll(muehleTafel.grade,g=>g.name+" "+g.siege+" in "+g.best+" s"))));
  yield return Beleg("echt_muehle");Fenster("");
  // Ort gründen: Urteil des Servers beim Tippen
  foreach(var (name,frei) in new[]{("Admin",false),("Birkenau",false),("Quellgrund",true)}){
   Fenster("");Fenster("netz");netzRegister=1;netzOrtName=name;netzHinweis="";yield return Warte(()=>nameAntwort!=null&&nameAntwort.name==name,15);
   Soll(nameAntwort!=null&&nameAntwort.name==name&&nameAntwort.frei==frei,"Ortsname „"+name+"“: "+(nameAntwort==null?"keine Antwort":nameAntwort.frei?"frei":nameAntwort.grund));yield return Beleg("echt_ort_"+name);
  }
  // Gründen auf langsamer Platte
  yield return Warte(()=>netzStand!=null&&netzSiedlung==null,15);int gold=netzStand.gold;
  System.IO.File.WriteAllText(bremse,"12");yield return new WaitForSecondsRealtime(2);netzHinweis="";Bildgang(.016f);
  float t0=Time.realtimeSinceStartup;Soll(ProbeKlick("Hier gründen")&&netzAusstehend!="","Gründung ist unterwegs: "+netzHinweis);int nr=netzWarteNr;
  bool fehler=false;string bei6="",bei10="";
  while(netzAusstehend!=""&&Time.realtimeSinceStartup-t0<90){
   Bildgang(.016f);float t=Time.realtimeSinceStartup-t0;fehler|=netzHinweis.Contains("Keine Antwort");
   if(bei6==""&&t>6){bei6=netzHinweis;yield return Beleg("echt_speichert");}
   if(bei10==""&&t>10){bei10=netzHinweis;ProbeKlick("Hier gründen");}
   yield return null;
  }
  float dauer=Time.realtimeSinceStartup-t0;System.IO.File.WriteAllText(bremse,"0");
  Soll(!fehler&&bei6==NetzSpeichert&&bei10==NetzSpeichertNoch,"nach 6 s „"+bei6+"“, nach 10 s „"+bei10+"“");
  Soll(dauer>5&&netzAusstehend=="","nach "+dauer.ToString("0.0")+" s bestätigt: "+netzHinweis);
  yield return Warte(()=>netzSiedlung!=null&&netzStand.gold!=gold,20);Soll(netzSiedlung!=null&&netzStand.gold==gold-4,"genau einmal bezahlt: "+gold+" → "+netzStand.gold+" Münzen, Auftrag "+nr);yield return Beleg("echt_gegruendet");
  Fenster("");
  // Klassen mit eigener Kraft am echten Server: anmelden, einen Gegner treffen, die Kraft muss steigen.
  foreach(var (wer,rolle,kraft) in new[]{("Gero","glockenhueter","Klang"),("Lutz","spielmann","Takt"),("Silke","schattenklinge","Schatten")}){
   yield return Rein(wer,rolle,"w");yield return Warte(()=>netzKraft!=null&&netzKraftStand>=0&&hilfeOffen==null,15);
   Soll(weltprobeRolle==rolle&&netzKraft?.name==kraft,wer+" spielt "+Netzklassen.Name(rolle)+", Kraft vom Server: "+netzKraft?.name);
   NetzFigur feind=null;yield return Warte(()=>{feind=null;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="gegner"&&n.hp>0&&(feind==null||NetzDistanz(n)<NetzDistanz(feind)))feind=n;return feind!=null;},15);
   Soll(feind!=null&&NetzDistanz(feind)<8,"Gegner in der Nähe: "+(feind==null?"keiner":feind.name+" "+NetzDistanz(feind)));if(feind==null)continue;
   int id=feind.id,hp0=feind.hp;float anfang=netzKraftStand,hoch=anfang,bis=Time.realtimeSinceStartup+25,naechster=0;bool bild=false;netzZiel=id;string lage="";
   while(Time.realtimeSinceStartup<bis&&!(bild&&Time.realtimeSinceStartup>bis-15)){
    if(Time.realtimeSinceStartup>=naechster&&netzAusstehend==""){NetzZielBefehl(netzKunstBis<Time.unscaledTime?"kunst":"schlag",id);naechster=Time.realtimeSinceStartup+.45f;}
    Bildgang(.016f);yield return null;hoch=Mathf.Max(hoch,netzKraftStand);if(NetzLageText(id)!="")lage=NetzLageText(id);
    if(!bild&&hoch>anfang+20){bild=true;yield return Beleg("echt_"+rolle);}
   }
   Soll(hoch>anfang+5,kraft+" steigt durch Treffer: "+anfang+" → "+hoch+", Hinweis "+netzHinweis);Log(wer+": Laufzeit der Leitung "+netzWeg.ToString("0.000")+" s, Gegnerlage „"+lage+"“");
  }
  // Flicken am echten Server (O143): Fenna hat ein zerschlissenes Gewand und eine stumpfe Waffe, Münzen und ein Erz.
  yield return Rein("Fenna","krieger","w");yield return Warte(()=>netzStand?.zustand!=null&&hilfeOffen==null,15);
  Soll(netzStand?.zustand!=null&&netzStand.zustand.Length==4&&netzStand.zustand[3]==10,"Zustand vom Server: "+(netzStand?.zustand==null?"nichts":string.Join("/",netzStand.zustand)));if(netzStand?.zustand==null)yield break;
  Fenster("");Fenster("netz");netzRegister=6;yield return Beleg("echt_ausruestung");ProbeKlick("Zum Flicken");yield return Warte(()=>netzFlick!=null&&hilfeOffen==null,15);flickBeruf=1;yield return Beleg("echt_flicken");
  NetzFlickTeil Teil(int p)=>netzFlick==null?null:Array.Find(netzFlick.teile,q=>q.platz==p);
  int geld=netzStand.gold,erz=NetzBestand("erz");var wa=Teil(3);Soll(wa!=null&&wa.lohn>0&&wa.beruf=="schmied","Waffe beim Schmied: "+wa?.name+", "+wa?.lohn+" Münzen, "+wa?.menge+" "+wa?.ware);if(wa==null)yield break;
  int lohn=wa.lohn,menge=wa.menge;Soll(ProbeKlick("Alles flicken"),"Alles flicken");yield return Warte(()=>Teil(3).tausendstel==1000&&netzStand.zustand[3]==100&&netzStand.gold!=geld,20);
  Soll(Teil(3).tausendstel==1000&&netzStand.gold==geld-lohn&&NetzBestand("erz")==erz-menge,"Waffe heil, "+geld+" → "+netzStand.gold+" Münzen, Erz "+erz+" → "+NetzBestand("erz")+": "+hilfeMeldung);yield return Beleg("echt_geflickt");
  flickBeruf=0;hilfeMeldung="";Bildgang(.016f);geld=netzStand.gold;Soll(ProbeKlick("Alles flicken"),"Gewand beim Schneider");yield return Warte(()=>Teil(0).tausendstel==1000&&Teil(2).tausendstel==1000&&netzStand.zustand[0]==100,20);
  Soll(Teil(0).tausendstel==1000&&Teil(2).tausendstel==1000&&netzStand.gold==geld,"zwei Startstücke nacheinander geflickt, umsonst: "+hilfeMeldung);Fenster("");
 }
}
}
