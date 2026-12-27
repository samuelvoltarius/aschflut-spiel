using System;
using System.Collections.Generic;
namespace Aschflut {
// Buchungen der Dorfkette. Jede läuft über Waagebuch und Geldsumme, Bilanz() prüft sie mit.
public sealed partial class Ortswirtschaft {
 // Ein Handwerker zieht zu und bringt seine Ersparnisse mit. Das geht je Betrieb genau einmal.
 public bool Zuziehen(string betrieb,string betriebsart,string person,int geld,int werkzeug,int art=2){
  if(!Eroeffnet||Akt(betrieb)!=null||geld<0||werkzeug<0||(long)GeldEingelegt+geld>MaxGeld)return Fehl("akteur");
  var a=Akt(person);if(a!=null&&(a.Betrieb!="personenkonto"||a.Ort!=0))return Fehl("akteur");
  if(a==null&&!Akteur(person,0,0,1,"personenkonto",person)||!Akteur(betrieb,art,0,1,betriebsart,person))return false;
  a=Akt(betrieb);a.Geld+=geld;GeldEingelegt+=geld;
  if(werkzeug>0){Fuegen(a.Lager,"werkzeug",Quelle(a),Tag,werkzeug);B("werkzeug").Zugang+=werkzeug;}
  Meld(0,"zuzug",betrieb,"",geld,"Neuer Betrieb mit eigenen Ersparnissen.");return true;
 }
 // Eingelagertes, das ein Zuziehender mitbringt. Nur im selben Zug wie der Zuzug.
 public bool Mitbringen(string betrieb,string ware,int menge){
  var a=Akt(betrieb);if(a==null||!Bekannt(ware)||menge<=0||menge>100)return Fehl("ware");Fuegen(a.Lager,ware,Quelle(a),Tag,menge);B(ware).Zugang+=menge;return true;
 }
 // Ware mit einer Ursache außerhalb der Rezepte: seltener Fund, Beute, Fang vom Boot. Kostet hier keine Arbeitszeit.
 public bool Fund(string akteur,string ware,int menge,string text){
  var a=Akt(akteur);if(a==null||!Bekannt(ware)||menge<=0||menge>50||(long)Summe(a,ware)+menge>MaxMenge)return Fehl("ware");Fuegen(a.Lager,ware,Quelle(a),Tag,menge);B(ware).Zugang+=menge;Meld(a.Ort,"fund",akteur,ware,menge,text);return true;
 }
 // Schon vor dem Zuzug bestellter Streifen (wie das erste Feld des Dorfes): Saat wird verbucht, das Alter gesetzt.
 public int Altfeld(string hof,int saat,int alter){
  var a=Akt(hof);if(a==null||a.Art!=1||saat<1||FreiMenge(a,"saatgut")<saat){Grund="saatgut";return 0;}
  Nehmen(a.Lager,"saatgut",saat,null);B("saatgut").Verbraucht+=saat;Felder.Add(new OwFeld{Id=++Folge,Hof=hof,Ort=a.Ort,Saat=saat,Tag=Tag-alter});return Folge;
 }
 public OwFeld Feld(int id){foreach(var f in Felder)if(f.Id==id)return f;return null;}
 // Ware, die durch ein Unglück verloren geht. Sie bleibt im Waagebuch als Verlust sichtbar.
 public int Verlieren(string akteur,string ware,int menge,string text){
  var a=Akt(akteur);if(a==null||!Bekannt(ware)||menge<=0)return 0;
  int n=Math.Min(menge,FreiMenge(a,ware));if(n<=0)return 0;
  Nehmen(a.Lager,ware,n,null);B(ware).Verloren+=n;Meld(a.Ort,"verlust",akteur,ware,n,text);return n;
 }
 // Der Träger hat die Ware des Verkäufers bei sich. Erst die Übergabe ist der Verkauf: Ware und Geld
 // wechseln zusammen. Kann der Käufer nicht zahlen, bleibt alles beim Träger.
 public bool Uebergabe(string traeger,string verkaeufer,string kaeufer,string ware,int menge,int preis){
  if(menge<=0||Frei(traeger,ware)<menge)return Fehl("bestand");
  if(preis<0||(long)Geld(kaeufer)<(long)preis*menge)return Fehl("geld");
  if(!Uebertragen(traeger,verkaeufer,ware,menge,0))return false;
  // Der Preis gilt so, wie er unterwegs war. Die kurze Rückbuchung darf ihn nicht drücken.
  if(Uebertragen(verkaeufer,kaeufer,ware,menge,0)&&(preis==0||Uebertragen(kaeufer,verkaeufer,"",0,preis*menge))){Umsatzbuchen(Orte[0],preis*menge);return true;}
  Uebertragen(verkaeufer,traeger,ware,menge,0);return false;
 }
 // Untereinander zahlen die Betriebe den einen Ortspreis. Er steigt höchstens auf 130 %:
 // sonst könnte im Mangel niemand den ersten Rohstoff bezahlen.
 // Wie viel freie Ware mindestens so viele Tage alt ist.
 public int Alt(string akteur,string ware,int tage){var a=Akt(akteur);if(a==null)return 0;int n=0;foreach(var p in a.Lager)if(p.Ware==ware&&Tag-p.Tag>=tage)n+=p.Menge;return Math.Min(n,FreiMenge(a,ware));}
 public int Werkpreis(string ware)=>Preis(0,ware); // früher ein eigener, engerer Preis neben dem der Tafel
 public bool Direktkauf(string kaeufer,string verkaeufer,string ware,int menge,int preis){
  if(menge<=0||preis<0||Frei(verkaeufer,ware)<menge)return Fehl("bestand");if((long)Geld(kaeufer)<(long)preis*menge)return Fehl("geld");
  if(!Uebertragen(verkaeufer,kaeufer,ware,menge,0))return false;if(preis==0||Uebertragen(kaeufer,verkaeufer,"",0,preis*menge)){Umsatzbuchen(Orte[0],preis*menge);return true;}
  Uebertragen(kaeufer,verkaeufer,ware,menge,0);return false;
 }
 // Eigene Hände des Spielers in einer fremden Werkstatt: seine Stunden kommen dazu, der Meister verliert keine.
 public bool GastArbeit(string betrieb,int stunden){
  var a=Akt(betrieb);if(a==null||stunden<=0||stunden>24)return Fehl("arbeit");a.Geliehen+=stunden;return true;
 }
 public static int RezeptStunden(string rezept){var r=FindeRezept(rezept);return r==null?0:r.Std;}
 public static string RezeptWare(string rezept)=>FindeRezept(rezept)?.Aus;
 public static int RezeptMenge(string rezept){var r=FindeRezept(rezept);return r==null?0:r.NA;}
 public static void RezeptBedarf(string rezept,out string a,out int n,out string b,out int m){var r=FindeRezept(rezept);a=r?.In1;n=r==null?0:r.N1;b=r?.In2;m=r==null?0:r.N2;}
 public static int Grundpreis(string ware)=>Basis(ware);
 public int Zugang(string ware){foreach(var z in Waagebuch)if(z.Ware==ware)return z.Zugang;return 0;}
 public int Verbraucht(string ware){foreach(var z in Waagebuch)if(z.Ware==ware)return z.Verbraucht;return 0;}
}
}
