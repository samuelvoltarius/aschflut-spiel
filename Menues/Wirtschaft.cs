using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 float wirtschaftKlick;
 void WirtschaftHinweis(){
  var f=fahrt;if(f==null||!f.g.Bruch||f.probe||f.k.gefahr>0)return;
  BergHinweis();
  float x,y;
  if(f.Wirtschaft==null){
   if(f.MarktOrt(0)&&(f.p.ort-f.MarktPosition(0)).sqrMagnitude<64&&Handlung("Dorfwirtschaft beginnen")){
    if(f.WirtschaftAktivieren()){wirtschaftsansicht=new Wirtschaftsansicht(f,bau.ort);Melde("Feld, Mühle und Backplatz sind eingerichtet.");Speichern();}
    else Melde("Keine erreichbaren Arbeitsplätze gefunden.");
   }
   return;
  }
  var d=f.Wirtschaft;var w=d.buch;if(w==null)return;
  MaeuseHinweis();var v=f.AktuelleBerufsaktion;
  if(v!=null&&(v.akteur=="spieler"||v.akteur=="dorf.feldkraft"||f.WirtschaftFachIst(v.akteur)&&(f.p.ort-v.Anker).sqrMagnitude<=16)&&v.phase==1){
   Ortstafel(340,66,out x,out y,(v.akteur=="spieler"?"Arbeit: ":v.akteur=="dorf.feldkraft"?"Feldkraft: ":v.rolle+": ")+v.aktion);y-=20;
   u.Wort(Mathf.FloorToInt(v.fortschritt)+" / "+Mathf.CeilToInt(v.dauer)+" s",x+14,y+42,14,Elfen,1);u.Balken(x+14,y+58,150,6,v.fortschritt/Mathf.Max(.01f,v.dauer),Gold);
   if(u.Knopf("Abbrechen",x+185,y+35,140,38)&&f.BerufsaktionAbbrechen("abgebrochen"))Speichern();return;
  }
  int stelle=-1;for(int i=0;i<3;i++)if((f.p.ort-d.Platz(i)).sqrMagnitude<=4){stelle=i;break;}
  if(stelle<0&&KettenHinweis())return;
  if(stelle<0){if(f.PersonenGangAktiv&&(f.p.ort-d.NpcOrt).sqrMagnitude<=16&&Handlung(f.FeldkraftGastgang.zweck!=0?"Weideweg abbrechen":"Gastweg abbrechen")){if(f.FeldkraftGastAbbrechen(out string text)){Speichern();Melde(text);}else Melde(text);}return;}
  string[] namen={"Feld","Handmühle","Backplatz"};
  Ortstafel(340,stelle==0?430:290,out x,out y,namen[stelle]);y-=26;
  u.Wort("Tasche: "+w.Bestand("spieler","getreide")+" Korn · "+w.Bestand("spieler","mehl")+" Mehl · "+w.Bestand("spieler","brot")+" Brot",x+13,y+42,16,Text,0,0,0,1,314);
  if(v!=null&&v.phase==2&&(v.akteur=="spieler"||v.akteur=="dorf.feldkraft"||f.WirtschaftFachIst(v.akteur))&&v.Anker==d.Platz(stelle)){
   if(u.Knopf(v.akteur=="spieler"?"Arbeit fortsetzen":v.akteur=="dorf.feldkraft"?"Feldkraft fortsetzen":"Fachkraft fortsetzen",x+12,y+70,315,38)&&f.BerufsaktionFortsetzen())Speichern();
  }else if(u.Knopf(stelle==0?"Getreide ernten":stelle==1?"3 Korn zu 2 Mehl mahlen":"2 Mehl und 1 Holz backen",x+12,y+70,315,38)){
   if(f.WirtschaftArbeit(stelle))Speichern();else Melde("Arbeit zurzeit nicht möglich.");
  }
  if(stelle==0&&u.Knopf("30 Münzen Erntelohn zahlen",x+12,y+254,315,38)){if(f.FeldkraftLohnZahlen(out string text)){Speichern();Melde(text);}else Melde(text);}
  if(stelle==0&&u.Knopf("Brot schenken",x+12,y+300,150,38)){if(f.FeldkraftBrotSchenken(out string text)){Speichern();Melde(text);}else Melde(text);}
  if(stelle==0&&u.Knopf("Brot kaufen · "+w.Preis(0,"brot"),x+177,y+300,150,38)){if(f.FeldkraftBrotKaufen(out string text)){Speichern();Melde(text);}else Melde(text);}
  if(stelle==0&&u.Knopf(f.PersonenGangAktiv?(f.FeldkraftGastgang.zweck!=0?"Weideweg abbrechen":"Gastweg abbrechen"):"Feldkraft zur Schankstube bitten",x+12,y+346,315,38)){bool ok=f.PersonenGangAktiv?f.FeldkraftGastAbbrechen(out string text):f.FeldkraftZurSchenke(out text);if(ok)Speichern();Melde(text);}
  if(stelle==0){
   u.Wort("Feldkraft: "+w.Geld("dorf.feldkraft")+" M · "+w.Bestand("dorf.feldkraft","brot")+" Brot · "+(d.feldkraftOffeneLoehne?.Count??0)+" Lohn offen",x+12,y+397,16,Gold,0,0,0,1,314);
   if(d.personenBuch!=null)for(int j=0;j<2&&j<d.personenBuch.Count;j++){var be=d.personenBuch[d.personenBuch.Count-1-j];string zeile=be.art=="weidegeld"?"Weidegeld "+be.muenzDelta+" M":be.art=="tierkauf"?"Tierkauf "+be.muenzDelta+" M":be.art=="tierverkauf"?"Tierverkauf +"+be.muenzDelta+" M":be.art=="weidelohn"?"Weidelohn +"+be.muenzDelta+" M":be.art=="lohn"?"Erntelohn +"+be.muenzDelta+" M":be.art=="gastmahl"?"Schankmahl "+be.muenzDelta+" M":be.art=="warenverkauf"?"Brotverkauf +"+be.muenzDelta+" M":"Geschenk +"+be.menge+" "+be.ware;u.Wort(zeile,x+12,y+418+j*18,15,Text,0,0,0,1,314);}
  }
  if(stelle>0){string id=stelle==1?Fahrt.MuellerPerson:Fahrt.BaeckerPerson;var person=f.WirtschaftFach(id);if(person!=null){if(u.Knopf(person.freigegeben?"Vertrag pausieren":"Vertrag freigeben",x+12,y+208,195,38,person.freigegeben)){if(f.WirtschaftFachFreigeben(id,!person.freigegeben,out string meldung))Speichern();Melde(meldung);}if(person.hunger>=60&&w.Frei("spieler","brot")>0){if(u.Knopf("Brot schenken",x+214,y+208,113,38)){if(f.WirtschaftFachBrotSchenken(id,out string meldung))Speichern();Melde(meldung);}}else if(u.Knopf("20 M Einlage",x+214,y+208,113,38)){if(f.WirtschaftFachInvestieren(id,20,out string meldung))Speichern();Melde(meldung);}if(u.Knopf("Freies Bett anbieten",x+12,y+254,195,38)){if(f.SiedlungsFachFreiesBett(id,out string meldung))Speichern();Melde(meldung);}u.Wort("Hunger "+Mathf.RoundToInt(person.hunger)+" · "+w.Geld(id)+" M",x+214,y+273,13,Gold,0,0,0,1,114);if(!string.IsNullOrEmpty(person.grund))u.Wort(person.grund,x+12,y+304,13,Text,0,0,0,1,314);}}
  if(stelle==0&&f.ErnteMangel!=null&&f.ErnteMangel.status==1){if(u.Knopf("Feldkraft: Kornmangel besprechen",x+12,y+208,315,38)){if(f.AgrarErnteAnnehmen(out string text))Speichern();Melde(text);}}
  else if(stelle==0&&u.Knopf("Feldkraft um Ernte bitten",x+12,y+208,315,38)){if(f.WirtschaftNpcStart())Speichern();else Melde("Feldkraft ist nicht bereit oder der Arbeitsplatz gefährlich.");}
  if(stelle==0&&u.Knopf("1 Korn zu Saat · neu säen",x+12,y+162,315,38)){if(f.WirtschaftSaeen())Speichern();else Melde("Feld, Saat oder Arbeitskraft fehlen.");}
  if(stelle==1&&w.Akt("dorf.muehle").Defekt&&u.Knopf("Reparatur aus Mühlenkasse",x+12,y+162,315,38)){if(f.WirtschaftReparieren())Speichern();else Melde("Reparatur braucht Holz und 6 Münzen der Mühle.");}
  if(stelle<2&&u.Knopf(stelle==0?"3 Korn aufnehmen":"2 Mehl aufnehmen",x+12,y+116,315,38)&&Time.unscaledTime>=wirtschaftKlick){
   wirtschaftKlick=Time.unscaledTime+.3f;if(f.WirtschaftTragen(stelle,true))Speichern();else Melde("Nicht genug freie Ware vorhanden.");
  }
  if(stelle==1&&f.ErnteMangel!=null&&f.ErnteMangel.status==2){if(u.Knopf("1 Korn verkaufen · noch "+f.ErnteMangel.offen,x+12,y+162,315,38)&&Time.unscaledTime>=wirtschaftKlick){wirtschaftKlick=Time.unscaledTime+.3f;if(f.AgrarErnteLiefern(out string text))Speichern();Melde(text);}}
  else if(stelle>0&&!(stelle==1&&w.Akt("dorf.muehle").Defekt)&&u.Knopf(stelle==1?"3 Korn abgeben":"2 Mehl abgeben",x+12,y+162,315,38)&&Time.unscaledTime>=wirtschaftKlick){
   wirtschaftKlick=Time.unscaledTime+.3f;if(f.WirtschaftAbgeben(stelle))Speichern();else Melde("Die nötige Ware fehlt in der Tasche.");
  }
  if(stelle==2&&u.Knopf("1 Brot kaufen · "+w.Preis(0,"brot")+" Münzen",x+12,y+116,315,38)&&Time.unscaledTime>=wirtschaftKlick){
   wirtschaftKlick=Time.unscaledTime+.3f;if(f.WirtschaftBrotKaufen())Speichern();else Melde("Brot oder Münzen fehlen.");
  }
 }
}
}
