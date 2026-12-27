using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Freunde und Gilden gegen den echten Server (--muehlennetzprobe --teil freunde, Server/muehlenprobe.py): Amelie fragt Bela und nimmt an, Cora nimmt an und geht nach der Datei „geh“.
// Nach der Datei „ruf“ gründet Amelie selbst eine Gilde und lädt Bela ein.
public partial class Ablauf {
 IEnumerator Netzmiteinanderlauf(Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll,Action<string> Datei){
  bool Ruhe()=>hilfeOffen==null&&hilfeAus.Count==0;int Id(string name){foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.name==name)return n.id;return 0;}
  NetzBekannter Freund(string name)=>Freundesliste==null?null:Array.Find(Freundesliste.freunde,f=>f.name==name);NetzBekannter Glied(string name)=>Gildenliste==null?null:Array.Find(Gildenliste.mitglieder,f=>f.name==name);
  string GildeVon(int id){foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.id==id)return n.gilde??"";return "?";}
  yield return Warte(()=>Freundesliste!=null&&Gildenliste!=null,30);Soll(Freundesliste!=null&&Gildenliste!=null&&!Gildenliste.Drin&&Gildenliste.raenge.Length==3,"beide Listen kommen von selbst");
  yield return Warte(()=>FreundeOffen>0,30);Soll(FreundeOffen==1&&Freundesliste.anfragen[0].name=="Amelie"&&Freundesliste.anfragen[0].stufe>0,"Amelie fragt an: "+netzHinweis);
  int amelie=Freundesliste.anfragen[0].id;FreundAntworten(amelie,true);yield return Warte(()=>Freund("Amelie")!=null&&Ruhe(),15);Soll(NetzIstFreund(amelie)&&Freund("Amelie").da&&FreundeOffen==0&&!hilfeSchlecht,"angenommen: "+hilfeMeldung);
  FreundAnfragen("Amelie");yield return Warte(()=>Ruhe()&&hilfeSchlecht,15);Soll(hilfeSchlecht,"zweimal geht nicht: "+hilfeMeldung);
  FreundAnfragen("  Cora ");yield return Warte(()=>Ruhe()&&Freundesliste.gefragt.Length+Freundesliste.freunde.Length>1,15);Soll(!hilfeSchlecht,"Cora gefragt: "+hilfeMeldung);
  yield return Warte(()=>Freund("Cora")!=null,20);Soll(Freund("Cora")?.da==true&&Freundesliste.gefragt.Length==0&&netzHinweis.Contains("Cora"),"Cora sagt zu: "+netzHinweis);
  Datei("geh");yield return Warte(()=>Freund("Cora")?.da==false,30);Soll(Freund("Cora")?.da==false&&Freundesliste.freunde[1].name=="Cora"&&FreundeDa==1,"Cora ist gegangen und steht unten");
  int cora=Freund("Cora").id;FreundBeenden(cora);yield return Warte(()=>Ruhe()&&Freund("Cora")==null,15);Soll(Freundesliste.freunde.Length==1,"Freundschaft beendet: "+hilfeMeldung);
  // Eigene Gilde
  GildeEinladen("Amelie");yield return Warte(()=>Ruhe()&&hilfeSchlecht,15);Soll(hilfeSchlecht,"ohne Gilde keine Einladung: "+hilfeMeldung);
  string frei=null;yield return Warte(()=>(frei=NamePruefen("Abendwacht","gilde"))!=null,15);Soll(frei=="","Name ist frei");
  GildeGruenden("Abendwacht");yield return Warte(()=>Ruhe()&&Gildenliste.Drin,15);Soll(Gildenliste.Leitet&&Gildenliste.name=="Abendwacht"&&Gildenliste.mitglieder.Length==1,"gegründet: "+hilfeMeldung);
  int selbst=weltprobeLeitung.Selbst;yield return Warte(()=>GildeVon(selbst)=="Abendwacht",10);Soll(GildeVon(selbst)=="Abendwacht","der Name steht an der eigenen Figur");
  GildeEinladen("Amelie");yield return Warte(()=>Ruhe()&&(Gildenliste.eingeladen.Length>0||Glied("Amelie")!=null),15);Soll(!hilfeSchlecht,"eingeladen: "+hilfeMeldung);
  yield return Warte(()=>Glied("Amelie")!=null,20);Soll(Glied("Amelie")?.rang=="mitglied"&&Glied("Amelie").da&&Gildenliste.DarfEntlassen(Glied("Amelie"))&&NetzInGilde(amelie),"Amelie ist dabei");
  GildeRang(amelie,"vertretung");yield return Warte(()=>Ruhe()&&Glied("Amelie")?.rang=="vertretung",15);Soll(Glied("Amelie")?.rang=="vertretung","befördert: "+hilfeMeldung);
  yield return Warte(()=>GildeVon(amelie)=="Abendwacht",10);Soll(GildeVon(amelie)=="Abendwacht","der Name steht auch an Amelie");
  GildeEntlassen(amelie);yield return Warte(()=>Ruhe()&&Glied("Amelie")==null,15);Soll(Glied("Amelie")==null&&Gildenliste.mitglieder.Length==1,"entlassen: "+hilfeMeldung);
  yield return Warte(()=>GildeVon(amelie)=="",10);Soll(GildeVon(amelie)=="","und ihr Schild ist weg");
  GildeAufloesen("abendwacht");yield return Warte(()=>Ruhe()&&hilfeSchlecht,15);Soll(hilfeSchlecht&&Gildenliste.Drin,"falsch geschrieben löst nichts auf: "+hilfeMeldung);
  GildeAufloesen("Abendwacht");yield return Warte(()=>Ruhe()&&!Gildenliste.Drin,15);Soll(!Gildenliste.Drin&&Gildenliste.name=="","aufgelöst: "+hilfeMeldung);
  // Eingeladen werden
  Datei("ruf");yield return Warte(()=>GildenOffen>0,30);Soll(GildenOffen==1&&Gildenliste.einladungen[0].vonName=="Amelie","Einladung: "+netzHinweis);
  GildeAntworten(Gildenliste.einladungen[0].gilde,true);yield return Warte(()=>Ruhe()&&Gildenliste.Drin,15);Soll(Gildenliste.rang=="mitglied"&&!Gildenliste.DarfEinladen&&Gildenliste.mitglieder.Length==2&&!Gildenliste.DarfEntlassen(Glied("Amelie")),"beigetreten: "+hilfeMeldung);
  GildeVerlassen();yield return Warte(()=>Ruhe()&&!Gildenliste.Drin,15);Soll(!Gildenliste.Drin,"verlassen: "+hilfeMeldung);
  Soll(Id("Amelie")==amelie,"dieselbe Figur in der Welt");
 }
}
}
