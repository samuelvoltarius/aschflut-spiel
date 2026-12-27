using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Gruppensuche prüfen: Ansichten (Teil von --oberflaechenprobe --teil netzwelt) und Durchlauf (--muehlennetzprobe --teil suche, Gegenüber ist Server/muehlenprobe.py).
public partial class Ablauf {
 static string SuchProbe(int id,string name,string rolle,int stufe,string zweck,string klassen,int ab,int bis,int frei,bool passt,int grad=-1,string sucht="",int als=-1)=>"{\"id\":"+id+",\"name\":\""+name+"\",\"rolle\":\""+rolle+"\",\"stufe\":"+stufe+",\"zweck\":\""+zweck+"\",\"klassen\":["+klassen+"],\"ab\":"+ab+",\"bis\":"+bis+",\"mitglieder\":[\""+rolle+"\"],\"grad\":"+grad+",\"sucht\":["+sucht+"],\"als\":"+als+",\"frei\":"+frei+",\"rest\":1500,\"passt\":"+(passt?"true":"false")+"}";
 IEnumerable Netzsucheseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll,Weltleitung netz){
  string alle=string.Join(",",Array.ConvertAll(Netzklassen.Alle,k=>"\""+k.Kennung+"\""));
  string Lage(string meins,string bewerbungen,string beworben)=>"{\"typ\":\"sucheLage\",\"meins\":"+meins+",\"bewerbungen\":["+bewerbungen+"],\"beworben\":["+beworben+"],\"zwecke\":[\"Mühle\",\"Jagd\",\"Bauen\",\"Handel\",\"Reisen\",\"Kennenlernen\"],\"ziele\":[{\"zweck\":\"Mühle\",\"grade\":[\"Normal\",\"Heroisch\",\"Herausforderung\"]}],\"mitrolle\":[\"Mühle\",\"Jagd\"],\"rollen\":[\"Tank\",\"Heiler\",\"Schaden\"],\"offenerWeg\":false,\"platz\":1,\"klassen\":["+alle+"],\"stufen\":20}";
  int Raus(string soll){int n=0;while(netz.Pruefausgang(out var s))if(s.Contains(soll))n++;return n;}
  void Frei(){hilfeAus.Clear();hilfeOffen=null;hilfeTakt=0;hilfeMeldung="";suchFrage=Time.unscaledTime+99;}
  Fenster("");Frei();netzAusstehend="";netzHinweis="";NetzSucheLoeschen();NetzMeldung("{\"typ\":\"gruppe\",\"online\":14,\"leiter\":0,\"einladung\":0,\"von\":0,\"rest\":0,\"mitglieder\":[]}");
  yield return Seite("gruppe_register",()=>{Fenster("netz");netzRegister=5;},null);
  Raus("");Soll(ProbeKlick("Gruppensuche")&&fenster=="gruppensuche","Knopf im Register Gruppe öffnet die Suche");Soll(Raus("\"typ\":\"suche\"")==1,"Öffnen fragt den Server einmal");
  string liste=string.Join(",",SuchProbe(21,"Bertram","glockenhueter",9,"Mühle",alle,1,20,3,true,2,"1,2",1),SuchProbe(22,"Mirabella Schattenfels","spielmann",14,"Mühle","\"flutrufer\",\"glockenhueter\",\"wildhueter\",\"schattenklinge\"",4,18,1,true,1,"1",1),SuchProbe(23,"Odilie","magie",3,"Jagd","\"krieger\"",12,20,4,false,-1,"0"),SuchProbe(24,"Jorin","bogen",20,"Handel",alle,20,20,2,true));
  yield return Seite("suche_liste",()=>{Frei();NetzMeldung(Lage("null","","{\"id\":22,\"name\":\"Mirabella Schattenfels\",\"platz\":1,\"rest\":90}"));Bildgang(.016f);Frei();NetzMeldung("{\"typ\":\"suche\",\"gesamt\":34,\"ab\":0,\"gesuche\":["+liste+"]}");},null);
  Soll(suchLage!=null&&suchLage.meins==null&&suchSeite?.gesuche.Length==4,"Gesuche gelesen, eigenes fehlt");Log("Zeilen je Seite: "+suchJe);
  Raus("");Soll(ProbeKlick("Bewerben als Heiler")&&Raus("\"typ\":\"sucheBewerben\",\"gesuch\":21,\"rolle\":1")==1,"Bewerben als Heiler geht an das angeklickte Gesuch");Frei();
  if(suchJe>=4){bool ohne=ProbeKlick("Bewerben");string weg="";while(netz.Pruefausgang(out var q))if(q.Contains("sucheBewerben"))weg=q;Soll(ohne&&weg.Contains("\"gesuch\":24")&&!weg.Contains("rolle"),"beim Handel ohne Rolle: "+weg);Frei();}
  Soll(ProbeKlick("Zurückziehen · Heiler")&&Raus("\"typ\":\"sucheZurueck\",\"gesuch\":22")==1,"Zurückziehen ebenso");Frei();
  Soll(ProbeKlick("Weiter")&&Raus("\"ab\":"+suchJe+",\"je\":"+suchJe)==1,"Weiter holt genau die nächste Seite");Frei();suchAb=0;
  yield return Seite("suche_muehle",()=>{Frei();suchZweck=1;suchRolle=1;suchGrad=1;Bildgang(.016f);Frei();NetzMeldung("{\"typ\":\"suche\",\"gesamt\":1,\"ab\":0,\"gesuche\":["+SuchProbe(22,"Mirabella Schattenfels","spielmann",14,"Mühle",alle,4,18,1,true,1,"1",1)+"]}");},null);
  Raus("");Soll(ProbeKlick("Herausforderung")&&suchGrad==2&&Raus("\"zweck\":\"Mühle\"")==1,"Grad filtern fragt neu");Frei();Raus("");Soll(ProbeKlick("Handel")&&suchRolle==-1&&suchGrad==-1,"Handel kennt weder Rolle noch Grad");Frei();
  yield return Seite("suche_leer",()=>{Frei();suchZweck=0;Bildgang(.016f);Frei();NetzMeldung("{\"typ\":\"suche\",\"gesamt\":0,\"ab\":0,\"gesuche\":[]}");},null);
  Soll(ProbeKlick("Mein Gesuch")&&suchReiter==1,"Reiter „Mein Gesuch“");Soll(ProbeKlick("Spielmann")&&ProbeKlick("Krieger"),"Klassen abwählen");
  yield return Seite("suche_aushang",()=>{Frei();aushangAb=3;aushangBis=12;aushangGrad=1;},null);
  Raus("");Soll(ProbeKlick("Gesuch aushängen"),"aushängen");string los="";while(netz.Pruefausgang(out var s))if(s.Contains("sucheAushang"))los=s;Soll(los.Contains("\"zweck\":\"Mühle\"")&&los.Contains("\"grad\":1")&&los.Contains("\"rolle\":1,\"rollen\":[0,2]")&&los.Contains("\"ab\":3")&&los.Contains("\"bis\":12")&&los.Contains("\"klassen\":[\"")&&!los.Contains("spielmann"),"Gesuch wie gewählt: "+los);
  yield return Seite("suche_aushang_ohne_weg",()=>{Frei();NetzMeldung(Lage("null","","").Replace("\"offenerWeg\":false,\"platz\":1","\"offenerWeg\":true,\"platz\":2"));},null);NetzMeldung(Lage("null","",""));
  yield return Seite("suche_aushang_handel",()=>{Frei();aushangZweck=3;},null);Raus("");ProbeKlick("Gesuch aushängen");Soll(Raus("\"rolle\"")==0,"Handel ohne Rolle");Frei();
  string meins=SuchProbe(7,"Runa","flutrufer",5,"Mühle","\"magie\",\"glockenhueter\"",3,12,4,false,1,"0,2");
  yield return Seite("suche_ohne_bewerbung",()=>{Frei();NetzMeldung(Lage(meins,"",""));},null);
  yield return Seite("suche_bewerbungen",()=>{Frei();NetzMeldung(Lage(meins,"{\"id\":8,\"name\":\"Bertram\",\"rolle\":\"glockenhueter\",\"stufe\":9,\"platz\":0,\"rest\":110},{\"id\":9,\"name\":\"Mirabella Schattenfels\",\"rolle\":\"magie\",\"stufe\":12,\"platz\":2,\"rest\":45}",""));},null);
  // ProbeKlick nimmt bei gleichen Aufschriften die unterste
  Raus("");Soll(ProbeKlick("Absagen")&&Raus("\"figur\":9,\"ja\":false")==1,"Absagen trifft die richtige Person");Frei();Soll(ProbeKlick("Aufnehmen")&&Raus("\"figur\":9,\"ja\":true")==1,"Aufnehmen ebenso");Frei();
  Prueftaste(KeyCode.Escape);Soll(fenster=="netz","Esc führt zurück");Fenster("");
  NetzMeldung(Lage(meins,"",""));netzHinweis="";NetzMeldung(Lage(meins,"{\"id\":8,\"name\":\"Bertram\",\"rolle\":\"glockenhueter\",\"stufe\":9,\"platz\":0,\"rest\":110}",""));Soll(netzHinweis.Contains("Bertram möchte als Tank"),"neue Bewerbung wird gemeldet: "+netzHinweis);
  netzHinweis="";NetzMeldung(Lage(meins,"{\"id\":8,\"name\":\"Bertram\",\"rolle\":\"glockenhueter\",\"stufe\":9,\"rest\":100}",""));Soll(netzHinweis=="","aber nur einmal");
  NetzSucheLoeschen();NetzGruppeLoeschen();Frei();netzHinweis="";Raus("");
 }
 // Bela bewirbt sich bei Amelie, wird aufgenommen, verlässt die Gruppe, hängt selbst aus und nimmt Amelie auf.
 IEnumerator Netzsuchelauf(Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll,Action<string> Datei){
  bool Ruhe()=>hilfeOffen==null&&hilfeAus.Count==0;bool Zu(int n)=>(netzGruppe?.mitglieder?.Length??-1)==n;
  Fenster("");Fenster("netz");netzRegister=5;yield return Warte(()=>netzGruppe!=null,20);Soll(ProbeKlick("Gruppensuche"),"Suche geöffnet");
  yield return Warte(()=>suchSeite!=null&&suchSeite.gesuche.Length==1&&Ruhe(),30);Soll(suchSeite?.gesuche.Length==1&&suchSeite.gesuche[0].name=="Amelie"&&suchSeite.gesuche[0].passt&&suchSeite.gesuche[0].zweck=="Mühle"&&suchSeite.gesuche[0].grad==1,"Gesuch von Amelie kommt an: Mühle, Heroisch");yield return Beleg("ns_liste");
  suchRolle=1;NetzSucheFragen();yield return Warte(()=>Ruhe()&&suchSeite?.gesamt==0,10);Soll(suchSeite?.gesamt==0,"Filter Heiler: nichts, Amelie ist die Heilerin");suchRolle=-1;NetzSucheFragen();yield return Warte(()=>Ruhe()&&suchSeite?.gesamt==1,10);yield return Warte(()=>false,.3f);Soll(ProbeKlick("Bewerben als Schaden"),"als Schaden beworben");yield return Warte(()=>Zu(2),30);Soll(Zu(2)&&!SuchLeitet,"aufgenommen, Amelie leitet");yield return Warte(Ruhe,10);
  Soll(ProbeKlick("Mein Gesuch"),"eigener Reiter");yield return Warte(()=>false,.3f);yield return Beleg("ns_mitglied");
  Fenster("");Soll(NetzGruppeVerlassen(),"verlässt die Gruppe");yield return Warte(()=>Zu(0)&&netzAusstehend=="",20);Soll(Zu(0),"wieder allein");
  NetzSucheOeffnen();yield return Warte(()=>suchLage!=null&&Ruhe(),15);suchReiter=1;yield return Warte(()=>false,.3f);aushangGrad=2;Soll(ProbeKlick("Gesuch aushängen"),"hängt selbst aus");
  yield return Warte(()=>suchLage.meins!=null&&Ruhe(),15);Soll(suchLage.meins!=null&&suchLage.meins.klassen.Length==suchLage.klassen.Length,"Gesuch hängt: "+hilfeMeldung);Fenster("");netzHinweis="";Datei("bewirb");
  yield return Warte(()=>suchLage.bewerbungen.Length==1,40);Soll(suchLage.bewerbungen.Length==1&&netzHinweis.Contains("Amelie möchte als Heiler"),"Bewerbung gemeldet: "+netzHinweis);yield return Beleg("ns_meldung");
  NetzSucheOeffnen();yield return Warte(Ruhe,15);yield return Warte(()=>false,.3f);yield return Beleg("ns_bewerbung");Soll(ProbeKlick("Aufnehmen"),"aufnehmen");
  yield return Warte(()=>Zu(2),20);Soll(Zu(2)&&SuchLeitet&&NetzIstGruppe(Array.Find(netzGruppe.mitglieder,m=>m.name=="Amelie")?.id??0),"Gruppe unter eigener Leitung");
  yield return Warte(()=>suchLage.bewerbungen.Length==0&&Ruhe(),10);Soll(suchLage.bewerbungen.Length==0&&suchLage.meins?.frei==3&&suchLage.meins.grad==2&&suchLage.meins.sucht.Length==2&&Array.IndexOf(suchLage.meins.sucht,1)<0,"Bewerbung erledigt, noch Tank und Schaden gesucht");yield return Beleg("ns_gruppe");
  Soll(ProbeKlick("Gesuch abnehmen"),"abnehmen");yield return Warte(()=>suchLage.meins==null&&Ruhe(),15);Soll(suchLage.meins==null,"Gesuch ist weg");Fenster("");
 }
}
}
