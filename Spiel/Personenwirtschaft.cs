using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class PersonenBuchung {public int nr,arbeit,muenzDelta,menge;public string art,ware;}
public partial class Fahrt {
 public const string FeldPerson="dorf.feldkraft";public const int FeldLohn=30;
 public bool PersonenkontoBereit(){
  var w=Wirtschaft?.buch;if(w==null)return false;var a=w.Akt(FeldPerson);if(a==null){if(!w.Akteur(FeldPerson,0,0,1,"personenkonto",FeldPerson))return false;a=w.Akt(FeldPerson);geaendert=true;}
  return a!=null&&a.Ort==0&&a.Art==0&&a.Betrieb=="personenkonto"&&a.Eigentuemer==FeldPerson;
 }
 bool FeldkraftKontakt(){var d=Wirtschaft;return d!=null&&d.npcBereit&&g.Bruch&&p.hp>0&&k.gefahr<=0&&WirtschaftNpcSicher()&&(p.ort-d.NpcOrt).sqrMagnitude<=16&&g.Direkt(p.ort,d.NpcOrt,.1f,Offen);}
 public bool PersonenLohnPlatz=>Wirtschaft!=null&&(Wirtschaft.feldkraftOffeneLoehne==null||Wirtschaft.feldkraftOffeneLoehne.Count<256);
 public void PersonenLohnVormerken(Berufsvorgang v){
  var d=Wirtschaft;if(d==null||v==null||v.akteur!=FeldPerson||v.aktion!="ernten"||v.phase!=3||!v.gebucht||v.id<=d.feldkraftLohnId)return;
  if(d.feldkraftOffeneLoehne==null)d.feldkraftOffeneLoehne=new List<int>();if(!d.feldkraftOffeneLoehne.Contains(v.id)){d.feldkraftOffeneLoehne.Add(v.id);d.feldkraftOffeneLoehne.Sort();geaendert=true;}
 }
 void PersonenAlteErntePruefen(){PersonenLohnVormerken(AktuelleBerufsaktion);}
 public bool PersonenBuchbar=>Wirtschaft!=null&&Wirtschaft.personBuchfolge<int.MaxValue;
 public void PersonenNotiere(string art,int arbeit,int muenzen,string ware,int menge){
  var d=Wirtschaft;if(d==null)return;if(d.personenBuch==null)d.personenBuch=new List<PersonenBuchung>();if(d.personBuchfolge==int.MaxValue)return;
  d.personenBuch.Add(new PersonenBuchung{nr=++d.personBuchfolge,arbeit=arbeit,art=art,muenzDelta=muenzen,ware=ware??"",menge=menge});if(d.personenBuch.Count>128)d.personenBuch.RemoveAt(0);geaendert=true;
 }
 public bool FeldkraftLohnZahlen(out string grund){
  grund="";var d=Wirtschaft;if(!FeldkraftKontakt()||!PersonenkontoBereit()||!PersonenBuchbar||d.feldkraftOffeneLoehne==null||d.feldkraftOffeneLoehne.Count==0){grund="Keine abgeschlossene unbezahlte Ernte bei der Feldkraft.";return false;}
  int id=d.feldkraftOffeneLoehne[0];if(!d.buch.SpielLohn(FeldPerson,FeldLohn,ref Markt.muenzen)){grund="Nicht genug Münzen für den Lohn.";return false;}
  d.feldkraftOffeneLoehne.RemoveAt(0);d.feldkraftLohnId=id;PersonenNotiere("lohn",id,FeldLohn,"",0);grund="Feldkraft erhält "+FeldLohn+" Münzen für die abgeschlossene Ernte.";return true;
 }
 public bool FeldkraftBrotKaufen(out string grund){
  grund="";if(!FeldkraftKontakt()||!PersonenkontoBereit()||!PersonenBuchbar){grund="Feldkraft persönlich aufsuchen.";return false;}
  int preis=Wirtschaft.buch.Preis(0,"brot");if(!Wirtschaft.buch.SpielKauf("spieler",FeldPerson,"brot",1,ref Markt.muenzen)){grund="Brot oder Münzen fehlen.";return false;}
  PersonenNotiere("warenverkauf",0,preis,"brot",-1);grund="Brot von der Feldkraft gekauft.";return true;
 }
 public bool FeldkraftBrotSchenken(out string grund){
  grund="";if(!FeldkraftKontakt()||!PersonenkontoBereit()||!PersonenBuchbar){grund="Feldkraft persönlich aufsuchen.";return false;}
  if(!Wirtschaft.buch.Uebertragen("spieler",FeldPerson,"brot",1,0)){grund="Kein freies Brot im eigenen Beutel.";return false;}
  PersonenNotiere("geschenk",0,0,"brot",1);grund="Ein vorhandenes Brot an die Feldkraft gegeben.";return true;
 }
}
}
