using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // --erinnerungsprobe: jede eigene Geschichte wird über die echten Handgriffe zweimal durchgespielt, einmal je Entscheidung.
 IEnumerator Erinnerungsprobe(){
  int fehler=0,geprueft=0;void Info(string t)=>Log("ERINNERUNG | "+t);void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | ERINNERUNG | "+t);}}
  Bereit();ton.stumm=true;
  Fahrt Neu(int volk,int herkunft,Chronik stand=null){
   var x=new Fahrt(0,0,2,stand:stand);if(stand==null){x.s.art=volk;x.s.herkunft=herkunft;}x.k.gegner.Clear();x.k.gefahr=0;x.p.ort=x.MarktPosition(0);if(x.Wirtschaft==null)Check(x.WirtschaftAktivieren(),"Dorfwirtschaft");
   if(x.Schmied==null)x.SchmiedArbeitsortFestlegen(x.g.Nahe(x.g.altar.P+new Vector2(-6,3),.4f,true,x.g.altar.P));x.p.ort=x.g.altar.P;x.DorfWetter=()=>new Vector4(0,16,0,1);x.Tick(.02f);x.DorfProbeUhr(9);for(int i=0;i<40;i++)x.Tick(.05f);return x;}
  void Uhr(Fahrt x,bool nacht){for(int i=0;i<200&&Weltzeit.IstNacht(x.k.zeit)!=nacht;i++)x.k.zeit+=TalfaunaTal.TagLaenge/96;}
  AuftragsZeile Zeile(Fahrt x,int i)=>x.Auftragszeilen().Find(z=>z.id=="erinnerung."+i);
  // Rückgabe: angezeigter Text
  string Mache(Fahrt x,Erinnerungsschritt q){
   x.k.gegner.Clear();x.k.gefahr=0;x.k.beute.Clear();
   if(q.person==null){x.p.ort=x.ErinnerungPlatz(q);x.Interaktion();return x.FundortText;}
   Uhr(x,false);string wer=x.ErinnerungPerson(q);if(wer==Fahrt.VesperPerson){x.p.ort=x.g.shrines[8].P+new Vector2(0,1);if(x.VesperGespraeche<1){int st=x.s.erinnerung.auftrag*10+x.s.erinnerung.schritt;x.Interaktion(8);if(x.s.erinnerung.auftrag*10+x.s.erinnerung.schritt!=st)return "Begrüßung übersprungen";}x.Interaktion(8);return x.geselle.text;}
   var a=x.DorfPersonVon(wer);for(int i=0;i<3;i++){int vorher=x.s.erinnerung.auftrag*10+x.s.erinnerung.schritt;x.p.ort=x.DorfProbePlatz(wer);x.k.gefahr=0;x.DorfAnsprechen();if(x.s.erinnerung.auftrag*10+x.s.erinnerung.schritt!=vorher)break;}return x.DorfRedeText;}

  // 1. Daten: jede wählbare Verbindung, drei bis fünf Aufträge, Textregeln
  var namen=new HashSet<string>();string[] verboten={"Bruder","Schwester","Mutter","Vater","Sohn","Tochter","Ehemann","Ehefrau","gerettet","auserwählt","nur du kannst","Auftrag","Quest"};int texte=0;
  for(int v=0;v<Erstellwahl.Voelker.Length;v++)for(int h=0;h<Herkunft.Anzahl;h++){
   var q=Erinnerungsdaten.Fuer(v,h);if(q==null){Soll(false,"Geschichte fehlt für Volk "+v+", Herkunft "+h);continue;}string m="";
   if(!namen.Add(q.verloren))m+=" Name doppelt;";if(q.auftraege.Length<3||q.auftraege.Length>5)m+=" Anzahl "+q.auftraege.Length+";";if(!q.auftraege[q.auftraege.Length-1].wahl)m+=" keine Entscheidung am Ende;";
   foreach(var a in q.auftraege){if(a.wahl&&(a.schritte.Length!=2||a.schritte[0].person==null==(a.schritte[1].person==null)))m+=" Wahl unvollständig;";
    foreach(var x in a.schritte){texte++;if(string.IsNullOrEmpty(x.ziel)||string.IsNullOrEmpty(x.text)||x.text.Length>215||x.person==null&&(x.zone<0||string.IsNullOrEmpty(x.aktion))||x.person!=null&&!Erinnerungsdaten.Leute.ContainsKey(x.person))m+=" Schritt „"+x.ziel+"“ "+x.text?.Length+";";
     foreach(var w in verboten)if((x.text+a.anfang+a.titel).Contains(w))m+=" Wort "+w+";";}}
   Soll(m=="","Daten "+v+"/"+h+" "+q.verloren+m);}
  Info("Texte "+texte);yield return null;

  // 2. Orte: begehbar, vom Start erreichbar ohne das Tor, nichts anderes in Reichweite
  var f=Neu(0,0);var route=new List<Vector2>();
  foreach(var e in Erinnerungsdaten.Alle){var orte=new List<Vector2>();string m="";
   foreach(var a in e.Value.auftraege)foreach(var x in a.schritte)if(x.person==null){var o=f.ErinnerungPlatz(x);orte.Add(o);
    if(!f.g.Frei(o,.5f,false))m+=" nicht frei: "+x.ziel+";";route.Clear();if(!f.g.suche.Finde(f.g.altar.P,o,false,route))m+=" kein Weg: "+x.ziel+";";
    foreach(var t in f.g.shrines)if(Vector2.Distance(t.P,o)<3.2f)m+=" "+t.name+" zu nah an "+x.ziel+" ("+Vector2.Distance(t.P,o).ToString("F1")+");";
    for(int i=0;i<Fundort.Liste.Length;i++)if(Vector2.Distance(f.FundortPlatz(i),o)<3)m+=" Fundort "+Fundort.Liste[i].name+" zu nah;";
    foreach(int z in new[]{22,14,16})if(Vector2.Distance(f.g.zones[z].P,o)<4.6f)m+=" Herkunftsort zu nah: "+x.ziel+" ("+Vector2.Distance(f.g.zones[z].P,o).ToString("F1")+");";}
   Soll(m=="","Orte "+e.Key+m);yield return null;}

  // 3. Durchspielen, beide Entscheidungen
  foreach(var e in Erinnerungsdaten.Alle)for(int wahl=1;wahl<=2;wahl++){
   var x=Neu(e.Key.volk,e.Key.herkunft);x.s.splitter=20;x.s.level=1;x.s.xp=0;var q=e.Value;string m="";int ab=x.s.splitter,kosten=0,laenge=0;
   for(int i=0;i<q.auftraege.Length;i++){var a=q.auftraege[i];var zeile=Zeile(x,i);if(zeile==null||zeile.stand!=1||zeile.ziele.Count!=zeile.fertig.Count||string.IsNullOrEmpty(zeile.naechstes)||!zeile.ort.HasValue){m+=" Zeile "+i+";";break;}if(Zeile(x,i+1)!=null)m+=" verrät "+(i+1)+";";
    for(int n=a.wahl?wahl-1:0;n<(a.wahl?wahl:a.schritte.Length);n++){var y=a.schritte[n];
     if(y.nurNachts!=null){Uhr(x,false);int st=x.s.erinnerung.schritt;if(Mache(x,y)!=y.nurNachts||x.s.erinnerung.schritt!=st||x.s.erinnerung.auftrag!=i)m+=" Tag nicht abgewiesen;";Uhr(x,true);}
     if(y.stoff>=0){int hatte=x.s.splitter;x.s.splitter=0;x.s.vorrat[y.stoff]=0;if(!Mache(x,y).StartsWith("Dafür brauchst du")||x.s.erinnerung.auftrag!=i)m+=" ohne Gabe weiter;";x.s.splitter=hatte;x.s.vorrat[y.stoff]=wahl==1?y.menge:0;if(wahl==2)kosten+=y.splitter;}
     string text=Mache(x,y);laenge=Mathf.Max(laenge,text?.Length??0);if(text==null||!text.Contains(y.text))m+=" Schritt „"+y.ziel+"“ zeigt „"+text+"“;";}
    if(x.s.erinnerung.auftrag!=i+1){m+=" Auftrag "+i+" nicht fertig;";break;}}
   var letzte=Zeile(x,q.auftraege.Length-1);if(x.s.erinnerung.wahl!=wahl||letzte==null||letzte.stand!=3||!letzte.nachricht.text.Contains(q.auftraege[q.auftraege.Length-1].schritte[wahl-1].text))m+=" Ende falsch;";
   if(x.s.splitter!=ab-kosten+q.auftraege.Length*Fahrt.ErinnerungSplitter)m+=" Lohn "+(x.s.splitter-ab)+";";if(x.ErinnerungOffen().Length!=0)m+=" noch offen;";
   int s0=x.s.splitter;foreach(var a in q.auftraege)foreach(var y in a.schritte)if(y.person==null){x.p.ort=x.ErinnerungPlatz(y);if(x.ErinnerungAktionText(out _))m+=" Ort noch aktiv;";}if(x.s.splitter!=s0)m+=" doppelter Lohn;";
   Soll(m=="","Gespielt "+e.Key+" Weg "+wahl+", längster Text "+laenge+m);yield return null;}

  // 4. Zwei Spieler mit derselben Geschichte; ein Schritt ändert nur das eigene Profil
  var a1=Neu(1,2);var a2=Neu(1,2);var erst=a1.ErinnerungOffen()[0];a1.p.ort=a1.ErinnerungPlatz(erst);a1.k.beute.Clear();
  a1.AuftragsbuchSichern();a1.RufSichern();a1.DorfSichern();a1.KetteSichern();var davor=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(a1.s));a1.Interaktion();a1.AuftragsbuchSichern();a1.RufSichern();a1.DorfSichern();a1.KetteSichern();
  Soll(a1.s.erinnerung.schritt==1&&a2.s.erinnerung.schritt==0,"Fortschritt des einen lässt den anderen unberührt");davor.erinnerung=a1.s.erinnerung;Soll(JsonUtility.ToJson(davor)==JsonUtility.ToJson(a1.s),"Fundstück ändert nur den eigenen Fortschritt");

  // 5. Speichern, Laden, alter Stand, fremde Herkunft, Profil ohne Herkunft
  var c=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(a1.s));var l=new Fahrt(0,0,2,stand:c);l.Tick(.02f);Soll(l.s.erinnerung.schritt==1&&l.ErinnerungOffen()[0]==Erinnerungsdaten.Fuer(1,2).auftraege[0].schritte[1],"Geladen an derselben Stelle");
  a1.k.gegner.Clear();Soll(Spielstand.Speichere(a1,out string fehlt),"Echter Spielstand gesichert "+fehlt);var echt=Spielstand.Lade(0,out fehlt,true);Soll(echt!=null&&echt.erinnerung.schritt==1&&echt.erinnerung.volk==1,"Echter Spielstand geladen "+fehlt);
  string ohne=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(a1.s),"\"erinnerung\":\\{[^}]*\\},?","");var alt=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(ohne));alt.Tick(.02f);Soll(!ohne.Contains("\"erinnerung\"")&&alt.s.erinnerung!=null&&Zeile(alt,0)?.stand==1,"Alter Stand beginnt beim ersten Auftrag");
  a1.s.herkunft=0;Soll(a1.ErinnerungOffen().Length==1&&a1.s.erinnerung.schritt==0,"Andere Herkunft beginnt neu");a1.s.herkunft=-1;Soll(a1.ErinnerungOffen().Length==0&&Zeile(a1,0)==null,"Ohne Herkunft keine Geschichte");a1.s.herkunft=2;a1.s.art=77;Soll(Zeile(a1,0)==null&&!a1.ErinnerungAktionText(out _),"Volk ohne Eintrag bleibt still");

  // 6. Zurückstellen, Verfolgen, Ausfall einer Person, Kampf
  var b=Neu(0,2);var ruf=b.ErinnerungOffen()[0];Soll(b.AuftragsbuchPause("erinnerung.0")&&b.ErinnerungOffen().Length==0&&Zeile(b,0).stand==2,"Zurückgestellt ruht alles");Soll(b.AuftragsbuchWeiter("erinnerung.0",out string t6)&&b.ErinnerungOffen().Length==1,t6);
  b.AuftragsbuchVerfolgen("erinnerung.0");
  // Frisches Spiel ohne Schankstube, Backplatz und Schmied: Vesper richtet es aus.
  var n1=new Fahrt(0,0,2);n1.s.art=2;n1.s.herkunft=1;n1.Tick(.02f);var n1s=n1.ErinnerungOffen()[0];string wer1=n1.ErinnerungPerson(n1s),rede=Mache(n1,n1s);
  Soll(n1.Schmied==null&&wer1==Fahrt.VesperPerson&&rede.Contains("Der Schmied lässt dir ausrichten")&&n1.s.erinnerung.schritt==1,"Ohne Schmied: "+rede);
  // Ein neues Spiel, wie es wirklich beginnt: nichts gebaut, nur der Aufbau der Schmiedewacht durch das Spiel selbst.
  var n2=new Fahrt(0,0,2);n2.s.art=0;n2.s.herkunft=0;Einschiffen(n2);for(int i=0;i<40;i++){Bildgang(Fahrt.Takt);if(i%10==0)yield return null;}string da="";foreach(var id in Erinnerungsdaten.Leute.Keys)if(!n2.AuftragErreichbar(id))da+=" fehlt "+Fahrt.DorfName(id);
  Soll(n2.Wirtschaft==null&&n2.Wirt==null&&da=="","Neues Spiel: alle Gesprächspartner da"+da);
  Mache(b,ruf);var ort6=b.ErinnerungOffen()[0];b.p.ort=b.ErinnerungPlatz(ort6);b.k.gefahr=3;b.Interaktion();Soll(b.s.erinnerung.auftrag==0&&b.s.erinnerung.schritt==1,"Im Kampf geht es nicht weiter");b.k.gefahr=0;b.Interaktion();Soll(b.s.erinnerung.auftrag==1&&b.Auftragsbuch.verfolgt=="erinnerung.1","Verfolgen führt zum nächsten Auftrag");

  // 7. Bilder: Aufforderung, Text am Ort, Gespräch, Auftragsbuch
  var g=Neu(0,0);Einschiffen(g);InsBild(.016f,true);Mitspieler(.016f);IEnumerator Bild(string name){for(int i=0;i<30;i++){Bildgang(Fahrt.Takt);g.k.gegner.Clear();g.k.gefahr=0;if(i%10==0)yield return null;}Foto(name,1440,900);yield return null;}
  Mache(g,g.ErinnerungOffen()[0]);yield return Bild("Erinnerung_Gespraech");var o7=g.ErinnerungOffen()[0];Uhr(g,false);g.p.ort=g.ErinnerungPlatz(o7)+new Vector2(0,1.2f);g.k.beute.Clear();yield return Bild("Erinnerung_Ort");g.Interaktion();yield return Bild("Erinnerung_Fund");
  Fenster("karte");auftragsAnsicht=true;auftragsWahl="erinnerung.0";yield return Beleg("Erinnerung_Buch_fertig");auftragsWahl="erinnerung.1";yield return Beleg("Erinnerung_Buch_offen");
  g.s.erinnerung.auftrag=3;g.s.erinnerung.schritt=0;auftragsWahl="erinnerung.3";yield return Beleg("Erinnerung_Buch_Wahl");
  Info("Ergebnis | "+(geprueft-fehler)+"/"+geprueft);if(fehler==0)Log("Erinnerungsprobe OK");Application.Quit(fehler==0?0:2);
 }
}
}
