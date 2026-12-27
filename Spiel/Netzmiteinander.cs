using System;
using UnityEngine;
namespace Aschflut {
// Freunde und Gilden der gemeinsamen Welt (O66): Anbindung an Server/freunde.py und Server/gilden.py, ohne Fenster.
// Der Server schickt beide Listen nach dem Beitritt und bei jeder Änderung von selbst und entscheidet alles. Nachrichten und Regeln: Doku/Wo-ist-was/miteinander.md.
// Für das Fenster: Freundesliste, Gildenliste (null, bis der Server sie geschickt hat) und die Befehle weiter unten. Antwort oder Ablehnung steht danach in hilfeMeldung/hilfeSchlecht.
// Namen sind schon gesäubert. Knöpfe nur bei HilfeFrei freigeben; ein Fenster darf die Listen nicht festhalten, jede Nachricht legt neue an.
public partial class Ablauf {
 [Serializable] internal sealed class NetzBekannter{public int id,stufe;public string name,rolle,rang="";public bool da;public string Klasse=>Klartext.Klasse(rolle);}
 [Serializable] internal sealed class NetzFreundesliste{public int hoechstens;public NetzBekannter[] freunde,anfragen,gefragt;} // anfragen: an mich, gefragt: von mir (nur id und name)
 [Serializable] internal sealed class NetzGildenruf{public int gilde,von;public string name,vonName;}
 [Serializable] internal sealed class NetzGildenliste{
  public int id,hoechstens;public string name="",rang="";public NetzBekannter[] mitglieder,eingeladen;public NetzGildenruf[] einladungen;public string[] raenge;
  public bool Drin=>id>0;public bool Leitet=>rang=="leitung";public bool DarfEinladen=>rang=="leitung"||rang=="vertretung";
  // Der Server lässt nur Mitglieder mit niedrigerem Rang entlassen.
  public bool DarfEntlassen(NetzBekannter m)=>DarfEinladen&&Rang(m.rang)<Rang(rang);
  public static int Rang(string r)=>r=="leitung"?2:r=="vertretung"?1:0;
  public static string Rangname(string r)=>r=="leitung"?"Leitung":r=="vertretung"?"Vertretung":"Mitglied";
 }
 [Serializable] sealed class NetzKommtGeht{public int id;public string name;public bool da;}
 const int NetzListeHoechstens=400;
 internal NetzFreundesliste Freundesliste;internal NetzGildenliste Gildenliste;
 internal int FreundeDa{get{int n=0;if(Freundesliste!=null)foreach(var f in Freundesliste.freunde)if(f.da)n++;return n;}}
 // Was auf eine Antwort wartet, für Zahlen an Reitern und Knöpfen
 internal int FreundeOffen=>Freundesliste?.anfragen.Length??0;
 internal int GildenOffen=>Gildenliste==null||Gildenliste.Drin?0:Gildenliste.einladungen.Length;
 internal bool NetzIstFreund(int id)=>Freundesliste!=null&&Array.Exists(Freundesliste.freunde,f=>f.id==id);
 internal bool NetzFreundGefragt(int id)=>Freundesliste!=null&&Array.Exists(Freundesliste.gefragt,f=>f.id==id);
 internal bool NetzInGilde(int id)=>Gildenliste!=null&&Array.Exists(Gildenliste.mitglieder,f=>f.id==id);
 void NetzMiteinanderLoeschen(){Freundesliste=null;Gildenliste=null;}

 // ---- Befehle. Der Server prüft Name, Rang, Zahl und Häufigkeit.
 void NetzMiteinanderTun(string art,string json,Action gut)=>HilfeSende(art,json,s=>{HilfeSage(s);gut?.Invoke();});
 internal void FreundAnfragen(string name,Action gut=null)=>NetzMiteinanderTun("freundAnfragen",NetzJson("freundAnfragen","name",(name??"").Trim()),gut);
 internal void FreundAntworten(int figur,bool ja,Action gut=null)=>NetzMiteinanderTun("freundAntwort",NetzJson("freundAntwort","figur",figur,"ja",ja),gut);
 internal void FreundZurueckziehen(int figur,Action gut=null)=>NetzMiteinanderTun("freundZurueck",NetzJson("freundZurueck","figur",figur),gut);
 internal void FreundBeenden(int figur,Action gut=null)=>NetzMiteinanderTun("freundEnde",NetzJson("freundEnde","figur",figur),gut);
 internal void GildeGruenden(string name,Action gut=null)=>NetzMiteinanderTun("gildeGruenden",NetzJson("gildeGruenden","name",(name??"").Trim()),gut); // beim Tippen: NamePruefen(name,"gilde")
 internal void GildeEinladen(string name,Action gut=null)=>NetzMiteinanderTun("gildeEinladen",NetzJson("gildeEinladen","name",(name??"").Trim()),gut);
 internal void GildeAntworten(int gilde,bool ja,Action gut=null)=>NetzMiteinanderTun("gildeAntwort",NetzJson("gildeAntwort","gilde",gilde,"ja",ja),gut);
 internal void GildeVerlassen(Action gut=null)=>NetzMiteinanderTun("gildeVerlassen",NetzJson("gildeVerlassen"),gut);
 internal void GildeEntlassen(int figur,Action gut=null)=>NetzMiteinanderTun("gildeEntlassen",NetzJson("gildeEntlassen","figur",figur),gut);
 internal void GildeRang(int figur,string rang,Action gut=null)=>NetzMiteinanderTun("gildeRang",NetzJson("gildeRang","figur",figur,"rang",rang),gut); // „leitung“ gibt die eigene Leitung ab
 internal void GildeAufloesen(string name,Action gut=null)=>NetzMiteinanderTun("gildeAufloesen",NetzJson("gildeAufloesen","name",name??""),gut); // der Name genau geschrieben

 // ---- Nachrichten
 bool NetzMiteinanderMeldung(string typ,string json){
  switch(typ){
   case "freunde":{
    var l=JsonUtility.FromJson<NetzFreundesliste>(json);if(l==null||!NetzBekannteGut(ref l.freunde)||!NetzBekannteGut(ref l.anfragen)||!NetzBekannteGut(ref l.gefragt))return true;
    NetzBekannteOrdnen(l.freunde);var alt=Freundesliste;Freundesliste=l;
    foreach(var a in l.anfragen)if(alt==null||!Array.Exists(alt.anfragen,q=>q.id==a.id)){NetzToast(alt==null&&l.anfragen.Length>1?l.anfragen.Length+" Freundschaftsanfragen warten auf dich.":a.name+" möchte mit dir befreundet sein.",8);break;}
    if(alt!=null)foreach(var f in l.freunde)if(Array.Exists(alt.gefragt,q=>q.id==f.id)){NetzToast("Du und "+f.name+" seid jetzt befreundet.",6);break;}
    return true;}
   case "gilde":{
    var g=JsonUtility.FromJson<NetzGildenliste>(json);if(g==null||g.id<0||!NetzBekannteGut(ref g.mitglieder)||!NetzBekannteGut(ref g.eingeladen))return true;
    g.einladungen??=new NetzGildenruf[0];g.raenge??=new string[0];if(g.einladungen.Length>NetzListeHoechstens)return true;
    foreach(var r in g.einladungen){if(r==null||r.gilde<1)return true;r.name=NetzText(r.name);r.vonName=NetzText(r.vonName);}
    g.name=g.id>0?NetzText(g.name):"";g.rang??="";var alt=Gildenliste;Gildenliste=g;
    foreach(var r in g.einladungen)if(alt==null||!Array.Exists(alt.einladungen,q=>q.gilde==r.gilde)){NetzToast(r.vonName+" lädt dich in die Gilde "+r.name+" ein.",8);break;}
    return true;}
   case "freund":case "gildenmitglied":{
    var k=JsonUtility.FromJson<NetzKommtGeht>(json);if(k==null||k.id<1)return true;bool freund=typ=="freund";
    var liste=freund?Freundesliste?.freunde:Gildenliste?.mitglieder;var wer=liste==null?null:Array.Find(liste,f=>f.id==k.id);if(wer==null||wer.da==k.da)return true;
    wer.da=k.da;if(freund){NetzBekannteOrdnen(liste);if(k.da)NetzToast(wer.name+" ist jetzt da.",5);}
    return true;}
  }
  return false;
 }
 static bool NetzBekannteGut(ref NetzBekannter[] l){
  l??=new NetzBekannter[0];if(l.Length>NetzListeHoechstens)return false;
  foreach(var b in l){if(b==null||b.id<1)return false;b.name=NetzText(b.name);b.rolle??="";b.rang??="";}
  return true;
 }
 // Wer da ist, steht oben, sonst nach Namen. Mitglieder ordnet der Server nach Rang und Dienstalter.
 static void NetzBekannteOrdnen(NetzBekannter[] l)=>Array.Sort(l,(a,b)=>a.da!=b.da?a.da?-1:1:string.Compare(a.name,b.name,StringComparison.CurrentCultureIgnoreCase));
}
}
