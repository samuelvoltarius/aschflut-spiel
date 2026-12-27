using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Versunkene Mühle in der gemeinsamen Welt: Müller Odo, Erinnerungsstücke und die Tafel am Stauwerk (O84). Nur Anzeige,
// Nachrichten in Doku/Wo-ist-was/muehle-server.md.
// Alle Sätze stehen in dieser einen Klasse. Sobald Spiel/Muehlentexte.cs von „geschichte“ da ist: Rümpfe hier durch dessen gleichnamige Angaben ersetzen.
public static class Muehlenwort {
 public const string Name="Müller Odo";
 public const string Vermisst="Müller Odo ist seit der Flutnacht nicht zurück.";
 public const string Kunde="Müller Odo ist zurück. Eine Gruppe hat ihn aus der Versunkenen Mühle geholt.";
 public static string Rede(int siege,bool beuteFrei,int satz)=>siege<=0?"Mich haben sie schon herausgeholt. Geh nicht allein hinein.":beuteFrei?"Unten steht das Wasser schon wieder. Ich höre es am Rad.":"Für heute gibt die Mühle nichts mehr her. Danke, dass du unten warst.";
 // Nach dem Sieg; null = nichts Neues zu sagen
 public static string Sieg(int siegeVorher,bool odoZurueck)=>odoZurueck?null:"Hinter dem Mahlwerk ruft jemand: Müller Odo lebt. Er wartet oben am Eingang.";
 public static string Fund(int grad)=>grad<0||grad>=Fahrt.Erinnerungstext.Length?null:"Du erinnerst dich: "+Fahrt.Erinnerungstext[grad];
 public const string Regeln="Allein oder mit deiner Gruppe, höchstens fünf. Allein ist der Wächter kaum zu schaffen: Gefährten kommen nicht mit, Tier und Wagen bleiben draußen.";
 public const string Verfaellt="Der angefangene Lauf geht dabei verloren.",Kampf="Drinnen wird gekämpft. Danach öffnet sich der Eingang wieder.";
 public static string Drinnen(string grad,int leute)=>"Deine Gruppe ist im Grad "+grad+" unterwegs, "+(leute==1?"eine Person ist":leute+" Personen sind")+" drinnen.";
 public static string Steht(string grad)=>"Euer Lauf im Grad "+grad+" steht noch. Leer bleibt er fünf Minuten stehen.";
 public static string Nachlesen(int grad,int siege)=>siege>0&&grad>=0&&grad<Fahrt.Erinnerungstext.Length?Fahrt.Erinnerungstext[grad]:"Deine Erinnerung liegt noch in der Mühlentruhe.";
 // Im Raum (Netzmuehle.cs)
 public const string AufstehenSpaeter="E · Nach dem Kampf am Eingang aufstehen";
 public const string Aufstehen="E · Am Eingang aufstehen";
 public const string RadBesetzt="Das Wehrrad hält schon jemand";
 public const string Rad="E · Wehrrad halten";
 public const string HebelBesetzt="Den Stauhebel hält schon jemand";
 public const string Hebel="E · Stauhebel drücken";
 public const string Truhe="E · Mühlentruhe";
 public const string HinausSpaeter="Hinaus geht es erst nach dem Kampf";
 public const string Hinaus="E · Zurück ans Stauwerk";
 public const string Lohn="Dein Lohn ist schon verbucht. Was nicht in die Tasche passte, bringt die Post.";
 public const string LaeuftKopf="Die Mühle läuft";
 public const string Laeuft="Der Stollenausgang führt zurück ins Tal.";
 public const string Geflutet="Das Wasser schützt den Wächter. Jemand muss den Stauhebel drücken.";
 public const string Waechter="Unterbrecht das Urteil und achtet auf das Wasser.";
 public const string Umweg="Hochwasser im Hauptstollen. Der Seitenstollen im Westen ist frei.";
 public const string Vorposten="Unterbrecht die Hornbläserin, bevor sie Verstärkung ruft.";
 public const string KeilHaelt="Der Keil hält das Rad. Wehrt ab, was aus dem Wasser kommt.";
 public const string RadGehalten="Schützt, wer das Rad hält.";
 public const string RadFrei="Einer hält das Wehrrad, die anderen schützen ihn.";
 public const string Gefallen="Du bist gefallen.";
 public static string Aufhelfen(string name)=>"E · "+name+" aufhelfen";
 public static string Keil(int holz,int erz)=>"E · Keil setzen, "+holz+" Holz und "+erz+" Erz";
 public static string KeilFehlt(int holz,int erz)=>"Für den Keil "+(holz+erz==1?"fehlt":"fehlen")+" noch "+(holz>0?holz+" Holz":"")+(holz>0&&erz>0?" und ":"")+(erz>0?erz+" Erz":"")+".";
}
public partial class Ablauf {
 [Serializable] sealed class MuehleErinnerung{public bool mueller,kunde;public bool[] stuecke;public int neu=-1;}
 [Serializable] sealed class MuehleGrad{public int grad,siege;public float best;public string name;}
 [Serializable] sealed class MuehleTafelStand{public bool hochwasser,mueller,beuteFrei;public int volleEp;public MuehleGrad[] grade;public MuehleLaufStand lauf;}
 [Serializable] sealed class MuehleLaufStand{public int grad,drin;public bool gewonnen,kampf;}
 [Serializable] sealed class MuehleSiegStand{public int grad,siegeVorher,siegeVorherImGrad;public bool beteiligt,odoZurueck;}
 const int OdoId=2000000090;const float MuehleFragen=3,MuehleNah=4.5f,OdoSicht=45;
 bool odoDa,odoGehoert;MuehleTafelStand muehleTafel;int muehleSatz,muehleWahl=-1;bool muehleSicher;float muehleFrage;readonly Queue<string> muehleSaetze=new Queue<string>();NetzFigur[] figurenMitOdo;NetzFigur odoFigur;
 void NetzMuehleLoeschen(){odoDa=odoGehoert=false;muehleTafel=null;muehleSaetze.Clear();figurenMitOdo=null;}
 bool NetzMuehleMeldung(string typ,string json){
  switch(typ){
   case "muehleErinnerung":{
    var m=JsonUtility.FromJson<MuehleErinnerung>(json);if(m==null)return true;odoDa=m.mueller;
    if(Muehlenwort.Fund(m.neu) is string fund)muehleSaetze.Enqueue(fund);
    if(m.kunde&&!odoGehoert)muehleSaetze.Enqueue(Muehlenwort.Kunde); // die Gruppe im Raum hat ihn schon selbst gehört
    odoGehoert=false;return true;}
   case "muehleSieg":{
    var m=JsonUtility.FromJson<MuehleSiegStand>(json);if(m==null||!m.beteiligt)return true;
    if(Muehlenwort.Sieg(m.siegeVorher,m.odoZurueck) is string satz){muehleSaetze.Enqueue(satz);odoGehoert=!m.odoZurueck;}
    return true;}
   case "muehleTafel":{
    var t=JsonUtility.FromJson<MuehleTafelStand>(json);if(t?.grade==null||t.grade.Length>8)return true;
    foreach(var g in t.grade)if(g==null||g.siege<0||float.IsNaN(g.best))return true;
    // JsonUtility macht aus „lauf“: null ein leeres Objekt
    if(!System.Text.RegularExpressions.Regex.IsMatch(json,"\"lauf\"\\s*:\\s*\\{")||t.lauf==null||t.lauf.grad<0||t.lauf.grad>=t.grade.Length||t.lauf.gewonnen&&t.lauf.drin==0)t.lauf=null;
    muehleTafel=t;odoDa=t.mueller;if(muehleWahl<0||t.lauf?.drin>0)muehleWahl=t.lauf?.grad??0;return true;}
  }
  return false;
 }
 // Sätze nacheinander und nur in freier Sicht, jeder so lange, wie man zum Lesen braucht
 void NetzMuehleTick(){
  if(muehleSaetze.Count==0||fenster!=""||durchsage!=null||uiZeit<meldungBis)return;
  var t=muehleSaetze.Dequeue();Melde(t,Mathf.Clamp(t.Length/13f,5,12));
 }
 bool MuehleHier=>fahrt!=null&&fahrt.g!=null&&fahrt.g.Bruch&&fahrt.g.zones.Length>26;
 bool NetzMuehleNah{get{if(!MuehleHier)return false;var o=fahrt.MuehlenEingang(out var blick);return Vector2.Distance(fahrt.p.ort,o+blick*2.2f)<MuehleNah;}}
 // Wer eine Person angeklickt hat, meint sie; sonst geht am Eingang die Tafel vor.
 bool NetzMuehleDran=>NetzMuehleNah&&NetzZielFigur(netzZiel)?.art!="held";
 string NetzMuehleHinweis()=>odoDa?"E · Mit Müller Odo sprechen":"E · Tafel am Stauwerk lesen";
 // Odo ist keine Figur des Servers: Er steht nur im Bild und lässt sich weder wählen noch angreifen.
 NetzFigur[] NetzMitOdo(NetzFigur[] alle){
  if(!odoDa||!MuehleHier)return alle;var o=fahrt.MuellerOrt(out var blick);if(Vector2.Distance(fahrt.p.ort,o)>OdoSicht)return alle;
  odoFigur??=new NetzFigur{id=OdoId,name=Muehlenwort.Name,form="m",art="bewohner",beruf="feld",hp=100,maxhp=100,aktion="ruhe"};
  odoFigur.x=o.x;odoFigur.z=o.y;odoFigur.blick=Fahrt.Bewohnerblick(blick);
  if(figurenMitOdo==null||figurenMitOdo.Length!=alle.Length+1)figurenMitOdo=new NetzFigur[alle.Length+1];
  Array.Copy(alle,figurenMitOdo,alle.Length);figurenMitOdo[alle.Length]=odoFigur;return figurenMitOdo;
 }
 void NetzMuehleOeffnen(){Fenster("muehlenkunde");hilfeMeldung="";muehleSatz++;muehleTafel=null;muehleWahl=-1;muehleSicher=false;muehleFrage=Time.unscaledTime+MuehleFragen;HilfeSende("muehleTafel",NetzJson("muehleTafel"));}
 static string MuehleZeit(float s){int n=Mathf.RoundToInt(s);return n/60+":"+(n%60).ToString("00")+" min";}
 void NetzMuehleSeite(){
  const float b=1000,h=640;NetzZeitTick();float x=Platte("Am Stauwerk","Versunkene Mühle",b,h,out float y,false);
  if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)){Fenster("");return;}
  float lx=x+32,lb=b-64,ly=y+118;var t=muehleTafel;
  if(u.Knopf("Schließen",x+b-212,y+h-68,180,42)){Fenster("");return;}
  if(t==null){u.Absatz(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung:"Die Tafel wird gelesen …",lx,ly+16,lb,16,Text);return;}
  // Wer noch drinnen ist und ob gekämpft wird, ändert sich, während man liest.
  if(Time.unscaledTime>=muehleFrage&&HilfeFrei){muehleFrage=Time.unscaledTime+MuehleFragen;HilfeSende("muehleTafel",NetzJson("muehleTafel"));}
  int siege=0;foreach(var g in t.grade)siege+=g.siege;
  u.Mulde(lx,ly,lb,74);
  if(t.mueller)u.Wort(Muehlenwort.Name,lx+18,ly+20,15,Gold,1);
  u.Absatz(t.mueller?Muehlenwort.Rede(siege,t.beuteFrei,muehleSatz):Muehlenwort.Vermisst,lx+18,ly+(t.mueller?46:37),lb-36,17,Elfen,4,1.25f);
  u.Wort("Grad wählen   ·   Deine Erinnerungen",lx,ly+100,14,Gold,1);
  float kb=(lb-2*14)/3,ky=ly+118,kh=196;
  for(int i=0;i<t.grade.Length&&i<3;i++){
   var g=t.grade[i];float kx=lx+i*(kb+14);bool da=g.siege>0,an=muehleWahl==g.grad;
   u.Mulde(kx,ky,kb,kh);u.Grund(kx,ky,kb,2,da?Gold:Linie,da?.9f:.5f);u.Rahmen(kx,ky,kb,kh,an?Gold:Linie,an?.95f:u.Bereich(kx,ky,kb,kh)?.7f:.25f,an?2:1);
   if(u.Taste(kx,ky,kb,kh)&&!(t.lauf?.drin>0)){muehleWahl=g.grad;muehleSicher=false;}
   u.Wort(NetzText(g.name),kx+16,ky+24,18,da?Elfen:Text,3,0,0,1,kb-32);
   u.Wort(!da?"Noch nicht bezwungen":(g.siege==1?"1 Sieg":g.siege+" Siege")+(g.best>0?"   ·   Bestzeit "+MuehleZeit(g.best):""),kx+16,ky+48,13,da?Gold:Grau,0,0,0,1,kb-32);
   string satz=Muehlenwort.Nachlesen(g.grad,g.siege);int gr=15;while(gr>10&&u.Zeilen(satz,kb-32,gr)*gr*1.4f*u.textSkala>kh-76)gr--;
   u.Absatz(satz,kx+16,ky+78,kb-32,gr,da?Text:Grau,0,1.4f);
  }
  float zy=ky+kh+22;
  u.Absatz(Muehlenwort.Regeln+" "+(t.beuteFrei?"Heute liegt unten noch volle Beute.":"Volle Beute gibt es morgen wieder.")+(t.hochwasser?" Der Hauptstollen steht unter Hochwasser, der Seitenstollen im Westen ist frei.":""),lx,zy,lb,14,Text,0,1.3f);
  var l=t.lauf;bool drinnen=l!=null&&l.drin>0,weiter=l!=null&&!l.gewonnen&&l.grad==muehleWahl,verliert=l!=null&&!l.gewonnen&&!drinnen,frei=netzAusstehend==""&&!(drinnen&&l.kampf);
  string lage=netzHinweis!=""&&Time.unscaledTime<netzHinweisBis?netzHinweis:muehleSicher?Muehlenwort.Verfaellt:l==null?"":drinnen?l.kampf?Muehlenwort.Kampf:Muehlenwort.Drinnen(NetzText(t.grade[l.grad].name),l.drin):Muehlenwort.Steht(NetzText(t.grade[l.grad].name));
  if(lage!="")u.Wort(lage,lx,y+h-88,15,Gold,0,0,0,1,lb);
  void Hinein(bool neu){muehleSicher=false;NetzSende("muehleBetreten","{\"typ\":\"muehleBetreten\",\"grad\":"+muehleWahl+",\"neu\":"+(neu?"true":"false")+"}");}
  if(muehleSicher){
   if(u.Knopf("Doch nicht",lx,y+h-68,180,42,true))muehleSicher=false;
   if(u.Knopf("Ja, neu beginnen",lx+192,y+h-68,230,42,false,frei))Hinein(true);
  }else{
   if(u.Knopf(weiter?"Lauf fortsetzen":"Eintreten",lx,y+h-68,220,42,true,frei)){if(verliert&&!weiter)muehleSicher=true;else Hinein(false);}
   if(weiter&&!drinnen&&u.Knopf("Neu beginnen",lx+232,y+h-68,180,42,false,frei))muehleSicher=true;
  }
 }
}
}
