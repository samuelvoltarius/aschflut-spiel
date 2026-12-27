using System;
using System.Collections.Generic;
namespace Aschflut {
public sealed partial class Ortswirtschaft {
 // Der Materialbeutel der Reisenden liegt fuer diese neuen Lebensmittel im
 // Wirtschaftslager. Ihre einzigen Muenzen bleiben im bestehenden Marktstand.
 // GeldEingelegt erfasst Zu- und Abfluss ueber diese Grenze fuer die Bilanz.
 public bool SpielKauf(string spieler,string haendler,string ware,int menge,ref int muenzen,int preisfaktor=1){var k=Akt(spieler);return SpielKaufAmOrt(spieler,haendler,ware,menge,k==null?-1:k.Ort,ref muenzen,preisfaktor);}
 public bool SpielKaufAmOrt(string spieler,string haendler,string ware,int menge,int ort,ref int muenzen,int preisfaktor=1){
   var k=Akt(spieler);var v=Akt(haendler);
   if(k==null||v==null||k==v||v.Ort!=ort||(!k.Spieler||k.Geld!=0))return Fehl("akteur");
   if(v.Betrieb=="baustelle"||v.Betrieb=="weidelager"||v.Betrieb=="siedlungslager")return Fehl("reserviert");
   if(!Bekannt(ware)||menge<=0||menge>MaxMenge||preisfaktor<1||preisfaktor>2)return Fehl("menge");
   if(FreiMenge(v,ware)<menge){Nachfragen(v.Ort,ware,menge-FreiMenge(v,ware));return Fehl("bestand");}
   long preis=(long)Preis(v.Ort,ware)*menge*preisfaktor;
   if(muenzen<preis||preis>MaxGeld||(long)v.Geld+preis>MaxGeld||(long)GeldEingelegt+preis>int.MaxValue)return Fehl("geld");
   if((long)Summe(k,ware)+menge>MaxMenge)return Fehl("lager_voll");
   var l=new List<OwPosten>();Nehmen(v.Lager,ware,menge,l);
   foreach(var p in l)Fuegen(k.Lager,p.Ware,p.Herkunft,p.Tag,p.Menge);
   muenzen-=(int)preis;v.Geld+=(int)preis;GeldEingelegt+=(int)preis;
   if(k.Eigentuemer!=v.Eigentuemer)Umsatzbuchen(Orte[v.Ort],preis);return true;
 }
 // Explicit investment into an existing local business; no second player wallet.
 public bool SpielEinzahlung(string betrieb,int betrag,ref int muenzen){
   var a=Akt(betrieb);if(a==null||a.Spieler||a.Betrieb=="personenkonto"||a.Betrieb=="weidelager"||a.Betrieb=="baustelle"||a.Betrieb=="siedlungslager"||betrag<=0||muenzen<betrag||(long)a.Geld+betrag>MaxGeld||(long)GeldEingelegt+betrag>int.MaxValue)return Fehl("einlage");
   muenzen-=betrag;a.Geld+=betrag;GeldEingelegt+=betrag;return true;
 }
 // One existing person pays the player from its own finite local account.
 // GeldEingelegt tracks the money crossing the one economic-book boundary.
 public bool SpielAuszahlung(string auftraggeber,int betrag,ref int muenzen){
   var a=Akt(auftraggeber);if(a==null||a.Betrieb!="personenkonto"&&a.Betrieb!="bedarfsmarkt"||betrag<=0||a.Geld<betrag||GeldEingelegt<betrag||(long)muenzen+betrag>int.MaxValue)return Fehl("auftraggeberkasse");
   a.Geld-=betrag;GeldEingelegt-=betrag;muenzen+=betrag;return true;
 }
 // The caller has physically verified the local recipient. Move existing
 // player inventory across regions without changing the saved player account location.
 public bool SpielAbgabeAmOrt(string spieler,string empfaenger,string ware,int menge,int ort){
   var v=Akt(spieler);var k=Akt(empfaenger);if(v==null||k==null||!v.Spieler||v.Geld!=0||k.Ort!=ort||!Bekannt(ware)||menge<=0||FreiMenge(v,ware)<menge||(long)Summe(k,ware)+menge>MaxMenge)return Fehl("abgabe");
   var posten=new List<OwPosten>();Nehmen(v.Lager,ware,menge,posten);foreach(var p in posten)Fuegen(k.Lager,p.Ware,p.Herkunft,p.Tag,p.Menge);return true;
 }
 // Animal resale: transfer only existing farm cash back across the player's single wallet boundary.
 internal bool SpielWeideZahlung(int preis,ref int muenzen){var a=Akt("dorf.hof");if(a==null||preis<=0||muenzen<preis||(long)a.Geld+preis>MaxGeld||(long)GeldEingelegt+preis>int.MaxValue)return Fehl("geld");muenzen-=preis;a.Geld+=preis;GeldEingelegt+=preis;Umsatzbuchen(Orte[a.Ort],preis);return true;}
 internal bool SpielWeideRueckkauf(int preis,ref int muenzen){var a=Akt("dorf.hof");if(a==null||preis<=0||a.Geld<preis||GeldEingelegt<preis||(long)muenzen+preis>int.MaxValue)return Fehl("geld");a.Geld-=preis;GeldEingelegt-=preis;muenzen+=preis;Umsatzbuchen(Orte[a.Ort],preis);return true;}
 // Finite wage for the person who actually delivered rescued water.
 internal bool SpielWeideHelferlohn(int betrag,ref int muenzen){var a=Akt("dorf.hof");if(a==null||betrag<=0||a.Geld<betrag||GeldEingelegt<betrag||(long)muenzen+betrag>int.MaxValue)return Fehl("lohn");a.Geld-=betrag;GeldEingelegt-=betrag;muenzen+=betrag;return true;}
 internal void WeideUmsatz(int preis){var o=OrtDaten(0);if(o!=null&&preis>0)Umsatzbuchen(o,preis);}
 // The same half-market resale rule as the player's sale, from actual personal stock.
 internal bool WeideNpcMilchVerkaufen(out int preis){preis=0;var v=Akt("dorf.feldkraft");var k=Akt("dorf.hof");if(v==null||k==null||v.Ort!=k.Ort||FreiMenge(v,"milch")<1||Summe(k,"milch")>=MaxMenge)return false;int p=Math.Max(1,Preis(k.Ort,"milch")/2);if(k.Geld<p||(long)v.Geld+p>MaxGeld)return false;var posten=new List<OwPosten>();Nehmen(v.Lager,"milch",1,posten);foreach(var x in posten)Fuegen(k.Lager,x.Ware,x.Herkunft,x.Tag,x.Menge);k.Geld-=p;v.Geld+=p;Umsatzbuchen(Orte[k.Ort],p);preis=p;return true;}
 // Explicit payment from the one player purse into an existing person account.
 public bool SpielLohn(string empfaenger,int betrag,ref int muenzen){
   var a=Akt(empfaenger);if(a==null||a.Betrieb!="personenkonto"&&a.Betrieb!="bedarfsmarkt"||betrag<=0||muenzen<betrag||(long)a.Geld+betrag>MaxGeld||(long)GeldEingelegt+betrag>int.MaxValue)return Fehl("lohn");
   muenzen-=betrag;a.Geld+=betrag;GeldEingelegt+=betrag;return true;
 }
 public bool SpielVerkauf(string spieler,string haendler,string ware,int menge,ref int muenzen){
   var v=Akt(spieler);var k=Akt(haendler);
   if(k==null||v==null||k==v||k.Ort!=v.Ort||(!v.Spieler||v.Geld!=0))return Fehl("akteur");
   if(!Bekannt(ware)||menge<=0||menge>MaxMenge)return Fehl("menge");
   if(FreiMenge(v,ware)<menge)return Fehl("bestand");
   long preis=(long)Math.Max(1,Preis(k.Ort,ware)/2)*menge;
   if(k.Geld<preis||(long)muenzen+preis>int.MaxValue||GeldEingelegt<preis)return Fehl("geld");
   if((long)Summe(k,ware)+menge>MaxMenge)return Fehl("lager_voll");
   var l=new List<OwPosten>();Nehmen(v.Lager,ware,menge,l);
   foreach(var p in l)Fuegen(k.Lager,p.Ware,p.Herkunft,p.Tag,p.Menge);
   muenzen+=(int)preis;k.Geld-=(int)preis;GeldEingelegt-=(int)preis;
   if(k.Eigentuemer!=v.Eigentuemer)Umsatzbuchen(Orte[k.Ort],preis);return true;
 }
}
}
