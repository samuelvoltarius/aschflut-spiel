using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Klassenweg in der gemeinsamen Welt prüfen (O66): Ansichten (Teil von --oberflaechenprobe --teil netzwelt) und Durchlauf (--muehlennetzprobe --teil weg gegen Server/muehlenprobe.py).
public partial class Ablauf {
 // Tafel wie vom Server, aus den Wegen des Einzelspiels; test_wege.py hält beide gleich bis auf die Rindenhaut des Wildhüters (O137).
 static string WegProbe(Netzklasse k,int weg){
  int klasse=k.Art.Nr;var teile=new string[Klassentafel.Wege(klasse)];
  for(int i=0;i<teile.Length;i++){var w=Klassentafel.Weg(klasse,i+1);int reihe=0;while(Klassentafel.AnStelle(klasse,reihe)!=i+1)reihe++;
   teile[i]=NetzJson("x","nr",i+1,"name",w.Name,"text",w.Text,"rolle",w.Rolle.ToString(),"rollenname",Rollenlehre.Name[(int)w.Rolle],"reihe",reihe);}
  return "{\"typ\":\"wege\",\"klasse\":\""+k.Kennung+"\",\"weg\":"+weg+",\"abStufe\":3,\"wege\":["+string.Join(",",teile)+"]}";
 }
 IEnumerable Netzwegseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll,NetzFigur ich,Weltleitung netz,Action<Vector2> Hin){
  string rolleVor=weltprobeRolle,standVor=JsonUtility.ToJson(netzStand);var ortVor=fahrt.p.ort;
  int Raus(string soll){int n=0;while(netz.Pruefausgang(out var s))if(s.Contains(soll))n++;return n;}
  void Frei(){hilfeAus.Clear();hilfeOffen=null;hilfeTakt=0;hilfeMeldung="";hilfeSchlecht=false;netzAusstehend="";}
  void Stufe(int n)=>NetzMeldung("{\"typ\":\"stand\",\"id\":7,\"ort\":0,\"gold\":40,\"stufe\":"+n+"}");
  void Klasse(int i,int weg){weltprobeRolle=ich.rolle=Netzklassen.Alle[i].Kennung;NetzWegeLoeschen();netzKuensteGefragt=netzKraftGefragt=true;NetzMeldung(WegProbe(Netzklassen.Alle[i],weg));}
  Vector2 Lehrer(){var o=fahrt.AusbilderOrt(EigeneNetzklasse.Art.Nr,out var blick);return o+blick*1.3f;}
  Fenster("");Frei();Stufe(2);Klasse(0,0);netzHinweis="";netzZiel=0;Hin(Lehrer());
  Soll(wegtafel!=null&&!NetzWegOffen,"unter Stufe 3 ist nichts offen");wegHinweisAb=Time.unscaledTime-1;NetzWegeTick();Soll(!wegHinweisDa,"und es kommt kein Hinweis");
  Stufe(3);meldungBis=0;NetzWegeTick();Soll(NetzWegOffen&&wegHinweisDa&&wegtafel.weg==0,"ab Stufe 3 ein Hinweis, kein Weg zugewiesen");
  yield return Seite("weg_hinweis",()=>{for(int i=0;i<20;i++){Hin(Lehrer());Bildgang(.016f);}},null);meldungBis=0;
  Soll(NetzLehrerDran,"der Ausbilder ist in Reichweite");Frei();Raus("");Prueftaste(KeyCode.E);Soll(fenster=="klassenweg"&&wegVomLehrer&&Raus("\"typ\":\"wege\"")==1,"E öffnet die Wege und fragt den Server");Frei();
  for(int i=0;i<Netzklassen.Alle.Length;i++){int j=i;yield return Seite("weg_"+Netzklassen.Alle[i].Kennung,()=>{Klasse(j,j%2==0?0:j%3+1);Hin(Lehrer());Fenster("");NetzWegeOeffnen(true);Frei();},null);}
  Klasse(0,0);Hin(Lehrer());Fenster("");NetzWegeOeffnen(true);Frei();Bildgang(.016f);Raus("");
  Soll(ProbeKlick("Diesen Weg gehen"),"Weg angeklickt");string los="";while(netz.Pruefausgang(out var s))if(s.Contains("wegWaehlen"))los=s;Soll(los.Contains("\"weg\":")&&wegtafel.weg==0,"Wahl geht an den Server, bis zur Antwort bleibt alles beim Alten: "+los);
  yield return Seite("weg_abgelehnt",()=>{Frei();Klasse(0,2);HilfeSage("Erst nach dem Kampf.",true);},null);
  yield return Seite("weg_fern",()=>{Frei();Klasse(0,0);Hin(Lehrer()+new Vector2(0,30));Fenster("");NetzWegeOeffnen(false);Frei();},null);
  Raus("");ProbeKlick("Diesen Weg gehen");Soll(Raus("wegWaehlen")==0,"fern vom Ausbilder lässt sich nichts wählen");
  yield return Seite("weg_stufe2",()=>{Stufe(2);Hin(Lehrer());Frei();},null);Raus("");ProbeKlick("Diesen Weg gehen");Soll(Raus("wegWaehlen")==0,"unter Stufe 3 auch nicht");
  Prueftaste(KeyCode.Escape);Soll(fenster=="netz","Esc führt ins Fenster der gemeinsamen Welt zurück");
  yield return Seite("weg_im_register",()=>{Stufe(3);Fenster("");Fenster("netz");netzRegister=0;},null);
  Soll(ProbeKlick("Klassenweg wählen")&&fenster=="klassenweg"&&!wegVomLehrer,"Knopf im Register Personen");Frei();
  yield return Seite("weg_laden",()=>{NetzWegeLoeschen();Frei();},null);
  Fenster("");NetzWegeLoeschen();Frei();Raus("");weltprobeRolle=ich.rolle=rolleVor;if(standVor!="{}")NetzMeldung(standVor.Replace("{\"","{\"typ\":\"stand\",\"").Replace("\"typ\":\"stand\",\"typ\":\"stand\"","\"typ\":\"stand\""));Hin(ortVor);meldungBis=0;
 }
 // Bela beginnt auf Stufe 2 ohne Weg am Feuer. Die Datei „stufe“ hebt ihn auf 3, „kampf“ versetzt ihn für 6 s in den Kampf.
 IEnumerator Netzweglauf(Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll,Action<string> Datei,Func<Vector2,bool> Geh,Action Halt){
  bool Ruhe()=>hilfeOffen==null&&hilfeAus.Count==0;
  yield return Warte(()=>wegtafel!=null&&netzStand!=null&&Ruhe(),30);Soll(wegtafel?.wege.Length==3&&wegtafel.weg==0&&NetzStufe==2,"drei Wege vom Server, keiner gewählt, Stufe "+NetzStufe);
  foreach(var w in wegtafel.wege){var e=Klassentafel.Weg(EigeneNetzklasse.Art.Nr,w.nr);Soll(e!=null&&e.Name==w.name&&e.Text.Replace(" %","\u00a0%")==w.text&&e.Rolle.ToString()==w.rolle,"wie im Einzelspiel: "+w.name);}
  Soll(Vector2.Distance(fahrt.p.ort,fahrt.g.altar.P)<12,"beginnt am Feuer "+fahrt.p.ort);yield return Warte(()=>false,WegHinweisWarten+1);Soll(!wegHinweisDa,"auf Stufe 2 kein Hinweis");
  var o=fahrt.AusbilderOrt(EigeneNetzklasse.Art.Nr,out var blick);yield return Warte(()=>Geh(o+blick*1.2f),40);Halt();Soll(NetzLehrerDran,"beim Ausbilder "+fahrt.p.ort);
  netzZiel=0;Prueftaste(KeyCode.E);yield return Warte(()=>fenster=="klassenweg"&&Ruhe(),15);Soll(fenster=="klassenweg","E öffnet die Wege");
  HilfeSende("wegWaehlen",NetzJson("wegWaehlen","weg",1),s=>HilfeSage(s));yield return Warte(Ruhe,15);Soll(hilfeSchlecht&&hilfeMeldung.Contains("ab Stufe 3")&&wegtafel.weg==0,"Server lehnt Stufe 2 ab: "+hilfeMeldung);yield return Beleg("nw_stufe2");
  Fenster("");Datei("stufe");yield return Warte(()=>wegHinweisDa,40);Soll(wegHinweisDa&&wegtafel.weg==0,"Hinweis ab Stufe 3, keine Zuweisung");yield return Warte(()=>false,.6f);Soll(uiZeit<meldungBis&&meldung.Contains("Klassenweg"),"Hinweis steht da: "+meldung);yield return Beleg("nw_hinweis");
  netzZiel=0;Prueftaste(KeyCode.E);yield return Warte(()=>fenster=="klassenweg"&&Ruhe(),15);yield return Warte(()=>false,.3f);yield return Beleg("nw_offen");
  Soll(ProbeKlick("Diesen Weg gehen"),"Weg gewählt");yield return Warte(()=>wegtafel.weg>0&&Ruhe(),15);int erster=wegtafel.weg;Soll(erster>0&&!hilfeSchlecht,"Server hat gebucht: "+hilfeMeldung);yield return Beleg("nw_gewaehlt");
  Datei("kampf");yield return Warte(()=>false,1);HilfeSende("wegWaehlen",NetzJson("wegWaehlen","weg",erster%3+1),s=>HilfeSage(s));yield return Warte(Ruhe,15);Soll(hilfeSchlecht&&hilfeMeldung.Contains("nach dem Kampf")&&wegtafel.weg==erster,"im Kampf kein Umlernen: "+hilfeMeldung);
  yield return Warte(()=>false,7);Soll(ProbeKlick("Umlernen"),"umlernen");yield return Warte(()=>wegtafel.weg!=erster&&Ruhe(),15);Soll(wegtafel.weg!=erster,"umgelernt: "+hilfeMeldung);yield return Beleg("nw_umgelernt");
  Fenster("");NetzSucheOeffnen();yield return Warte(()=>suchLage!=null&&Ruhe(),15);var mein=NetzMeinWeg;int soll=mein.rolle=="Tank"?0:mein.rolle=="Heiler"?1:2;Soll(suchLage.platz==soll&&!suchLage.offenerWeg,"Suche kennt die Rolle des Weges „"+mein.name+"“: "+suchLage.platz);
  suchReiter=1;yield return Warte(()=>false,.3f);yield return Beleg("nw_suche");
  Fenster("");var mitte=fahrt.g.altar.P;var hinaus=mitte;for(int i=0;i<16&&hinaus==mitte;i++){float w=i*Mathf.PI/8;var z=fahrt.g.Nahe(mitte+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*13,.4f,false,fahrt.p.ort);if(Vector2.Distance(z,mitte)>11.5f&&fahrt.g.suche.Finde(fahrt.p.ort,z,false,new System.Collections.Generic.List<Vector2>()))hinaus=z;}
  yield return Warte(()=>Geh(hinaus),40);Halt();yield return Warte(()=>false,1);Soll(!fahrt.Daheim,"steht außerhalb des Kreises, "+Vector2.Distance(fahrt.p.ort,mitte).ToString("0.0")+" m vom Feuer "+mitte);HilfeSende("wegWaehlen",NetzJson("wegWaehlen","weg",erster),s=>HilfeSage(s));yield return Warte(Ruhe,15);Soll(hilfeSchlecht&&hilfeMeldung.Contains("Ausbilder")&&wegtafel.weg!=erster,"außerhalb des Feuers lehnt der Server ab: "+hilfeMeldung);
 }
}
}
