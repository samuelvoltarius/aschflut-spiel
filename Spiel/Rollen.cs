using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Gruppenrollen der Spielfigur (Z61, Z62): Tank, Heiler und Schaden aus der Nähe, aus der Ferne oder mit Magie.
// Die Rolle folgt aus Klasse und Spielweise; jede Rolle hat vier eigene Künste auf den Tasten 5 bis 8.
public enum Rolle { Tank,Heiler,Nah,Fern,Magie,Stuetze }
public sealed class Rollenkunst {
 public readonly string Name,Text;public readonly float Fokus,Pause,Weite;public readonly bool Freund;
 // Unterstützung: Blöße = Gegner erleidet mehr, Schwäche = er trifft schwächer, Macht = Gruppe trifft härter, Beistand = weniger Schaden, Fokus2 = geschenkter Fokus.
 public float Bloesse,Schwaeche,Macht,Beistand,Fokus2,Dauer;
 public Rollenkunst(string name,string text,float fokus,float pause,float weite,bool freund=false){Name=name;Text=text;Fokus=fokus;Pause=pause;Weite=weite;Freund=freund;}
}
public static class Rollenlehre {
 // Lichtbild einer Rollenwirkung: vorhandene Formen aus Lichtschrift.cs.
 public static string Licht(string art)=>art=="heilung"?"petal":art=="schutzlicht"||art=="fessel"||art=="bloesse"||art=="beistand"?"guard":art=="deckung"?"chain":art=="erweckt"?"level":art=="herausgefordert"||art=="ansporn"?"wave":art=="gereinigt"?"well":art=="rettung"?"channel":art;
 public static readonly string[] Name={"Tank","Heiler","Schaden · Nah","Schaden · Fern","Schaden · Magie","Unterstützung"},Kurz={"Tank","Heiler","Schaden","Schaden","Schaden","Stütze"};
 public static readonly int[] Farbe={0x7fb4ff,0x8befb2,0xffa07a,0xffd27a,0xd0a2ff,0x7fe0d8};
 // Rollenplatz in der Fünfergruppe: 0 Tank, 1 Heiler, 2 Schaden. Unterstützung belegt einen Schadensplatz.
 public static int Platz(Rolle r)=>r==Rolle.Tank?0:r==Rolle.Heiler?1:2;
 public static readonly string[] PlatzName={"Tank","Heiler","Schaden"};
 public static readonly int[] Soll={1,1,3};
 const string hilf="Hilft außerhalb des Kampfes einem gefallenen Gefährten auf. Bleib dabei stehen.",
  ruhig="Senkt deine Bedrohung bei allen Gegnern um 60 %.";
 public static readonly Rollenkunst[,] Kunst={
  {new Rollenkunst("Herausforderung","Der Gegner greift 4 s lang nur dich an. Ein ahnungsloser Gegner kommt allein zu dir.",0,8,14),
   new Rollenkunst("Bannruf","Alle Gegner im Umkreis von 8 m greifen dich 4 s lang an.",18,18,8),
   new Rollenkunst("Deckung","Du nimmst 6 s lang die Hälfte des Schadens auf dich, den der gewählte Gefährte erleidet.",14,14,14,true),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)},
  {new Rollenkunst("Lichtstrom","Heilt dich oder den gewählten Gefährten.",20,1.8f,16,true),
   new Rollenkunst("Schutzlicht","Ein Schild fängt 8 s lang Schaden für das gewählte Ziel ab.",22,8,16,true),
   new Rollenkunst("Reinigung","Entfernt Glutmal, Schlammgift und Bannfluch.",12,5,16,true),
   new Rollenkunst("Wiederbelebung","Holt einen Gefallenen auch mitten im Kampf mit 45 % Leben zurück. Bleib dabei stehen.",35,40,12,true)},
  {new Rollenkunst("Kehlstoß","Unterbricht den angesagten Angriff eines nahen Gegners.",8,11,3.2f),
   new Rollenkunst("Beinhieb","Der Gegner läuft 5 s lang nur halb so schnell und steht kurz still.",12,14,3.2f),
   new Rollenkunst("Zurücknehmen",ruhig,0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)},
  {new Rollenkunst("Störschuss","Unterbricht den angesagten Angriff eines Gegners.",10,12,14),
   new Rollenkunst("Bannpfeil","Hält einen Gegner 2,5 s fest. Bosse werden nur langsamer.",15,16,14),
   new Rollenkunst("Zurücknehmen",ruhig,0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)},
  {new Rollenkunst("Gegenzauber","Unterbricht den angesagten Angriff eines Gegners.",12,11,12),
   new Rollenkunst("Sternfessel","Fesselt einen Gegner 6 s lang. Jeder Treffer löst die Fessel. Wirkt nicht auf Bosse.",18,18,12),
   new Rollenkunst("Zurücknehmen",ruhig,0,20,99),
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)},
  {new Rollenkunst("Wunder Punkt","Der Gegner erleidet 8 s lang 8 % mehr Schaden und trifft selbst 12 % schwächer.",12,14,10){Bloesse=.08f,Schwaeche=.12f,Dauer=8},
   new Rollenkunst("Bannerruf","Du und Gefährten im Umkreis von 12 m treffen 8 s lang 10 % härter.",20,24,12){Macht=.1f,Dauer=8},
   new Rollenkunst("Zuspruch","Du oder der gewählte Gefährte erleidet 5 s lang 20 % weniger Schaden und erhält 25 Fokus.",12,12,14,true){Beistand=.2f,Fokus2=25,Dauer=5},
   new Rollenkunst("Aufhelfen",hilf,0,1,2.6f,true)}};
}
public partial class Fahrt {
 public const float RettungHeiler=2.5f,RettungHand=4f;
 public Rolle MeineRolle{get{
  int c=AktiveKampfklasse;
  if(c<0)return s.stil==2?Rolle.Nah:s.stil==1?Rolle.Fern:Rolle.Magie;
  return Klassentafel.Weg(c,Spielweise)?.Rolle??Klassentafel.Alle[c].Grundrolle;
 }}
 public Rolle RolleVon(int wer)=>wer==0?MeineRolle:(Rolle)(Mitglied(wer)?.rolle??2);
 // Ohne gewählte Klasse (alte Spielstände) gibt es keine Rollenkünste.
 public bool RollenkuensteFrei=>!probe&&AktiveKampfklasse>=0;
 public Rollenkunst Kunstvon(int i)=>Lehrweg.Kuenste!=null&&i<Lehrweg.Kuenste.Length?Lehrweg.Kuenste[i]:Rollenlehre.Kunst[(int)MeineRolle,i];
 float[] RollenPausen{get{if(p.rollencd==null||p.rollencd.Length!=4)p.rollencd=new float[4];return p.rollencd;}}
 public float RollenPause(int i)=>RollenPausen[i];
 public int Schuetzling=>p.schuetzling>0&&Mitglied(p.schuetzling)!=null?p.schuetzling:0;
 public void Anvisieren(int wer){if(wer==0||Mitglied(wer)!=null)p.schuetzling=wer;}
 public void NaechsterSchuetzling(){
  for(int i=1;i<=Gruppenplaetze;i++){int wer=(Schuetzling+i)%Gruppenplaetze;if(wer==0||Mitglied(wer)!=null){p.schuetzling=wer;return;}}
 }
 bool RollenGrund(string text,bool still){if(!still)Sage(text);return false;}
 // Führt eine Rollenkunst aus. "gegner" ist die Nummer des markierten Gegners oder 0.
 public bool RolleWirken(int i,int gegner=0,bool still=false){
  if(!RollenkuensteFrei||i<0||i>3||p.hp<=0||k.sturzAktiv||Reitet||Wasser.Schwimmt||p.schub>.086f)return false;
  var kunst=Kunstvon(i);var rolle=MeineRolle;
  if(RollenPausen[i]>.002f)return false;
  if(p.kunst>=0&&(!p.gesendet||p.aktion<p.bereit)||p.rettet>=0)return false;
  if(kunst.Fokus>p.fokus)return RollenGrund("Zu wenig Fokus",still);
  if(kunst.Freund){
   int wer=Schuetzling;
   if(i==3){
    // Ohne gefallenes Ziel in der Auswahl den nächsten Gefallenen nehmen.
    if(wer==0||Lebt(wer)){wer=0;float nah=99;if(s.gruppe!=null)foreach(var c in s.gruppe)if(c.hp<=0&&Vector2.Distance(c.ort,p.ort)<nah){nah=Vector2.Distance(c.ort,p.ort);wer=c.platz;}}
    if(wer==0)return RollenGrund("Niemand braucht Hilfe beim Aufstehen",still);
    if(rolle!=Rolle.Heiler&&k.gefahr>0)return RollenGrund("Im Kampf kann nur ein Heiler wiederbeleben",still);
   }else if(rolle==Rolle.Tank&&wer==0)return RollenGrund("Wähle zuerst einen Gefährten (Taste 9)",still);
   else if(!Lebt(wer))return RollenGrund(Namevon(wer)+" ist gefallen",still);
   if(Vector2.Distance(p.ort,Ortvon(wer))>kunst.Weite)return RollenGrund(Namevon(wer)+" ist zu weit weg",still);
   if(wer!=0&&!Sicht(p.ort,Ortvon(wer)))return RollenGrund(Namevon(wer)+" ist verdeckt",still);
   if(i==3){p.rettet=wer;p.rettzeit=0;Stopp();Anstoss("rettung",Ortvon(wer),0xfff0b8,wer);return true;}
   if(Werk.Rolle(this,i,wer,null)){}
   else if(rolle==Rolle.Stuetze)Beistehen(kunst,wer,0);
   else if(rolle==Rolle.Tank){p.deckt=wer;p.decktzeit=6;Anstoss("deckung",p.ort,0xffcd86,0,ziel:Ortvon(wer));HeilHassDazu(0,fx.hp*.1f);}
   else if(i==0){
    if(Lebenvon(wer)>.995f)return RollenGrund(wer==0?"Du bist unverletzt":Namevon(wer)+" ist unverletzt",still);
    HeileAn(wer,fx.hp*.2f+fx.kraft*1.1f,0);
   }else if(i==1)SchildAn(wer,fx.hp*.16f+fx.kraft*.7f,0);
   else if(!Reinigen(wer,0))return RollenGrund("Es gibt nichts zu reinigen",still);
   return RollenFertig(i,kunst,Ortvon(wer));
  }
  if(Werk.Rolle(this,i,-1,null))return RollenFertig(i,kunst,p.ort);
  if(rolle==Rolle.Tank&&i==1){
   int n=0;foreach(var q in k.gegner)if(q.hp>0&&q.alarm>0&&Vector2.Distance(q.ort,p.ort)<kunst.Weite+q.r&&Sicht(p.ort,q.ort)){Herausfordern(q,0);n++;}
   if(n==0)return RollenGrund("Kein kämpfender Gegner in der Nähe",still);
   Anstoss("wave",p.ort,0xffc46a,r:kunst.Weite);return RollenFertig(i,kunst,p.ort);
  }
  if(rolle==Rolle.Stuetze&&i==1){Anspornen(kunst,0);return RollenFertig(i,kunst,p.ort);}
  if(i==2){
   if(!GruppeDa)return RollenGrund("Allein greift dich ohnehin jeder Gegner an",still);
   foreach(var q in k.gegner)if(q.hass!=null)q.hass[0]*=.4f;
   Anstoss("step",p.ort,0xc9c4e8,r:1.2f);return RollenFertig(i,kunst,p.ort);
  }
  var m=gegner!=0?k.Wacht(gegner):null;
  if(m==null||m.hp<=0||m.ergeben||m.verschont)m=RollenZiel(kunst.Weite,rolle!=Rolle.Tank&&rolle!=Rolle.Stuetze&&i==0);
  if(m==null)return RollenGrund("Kein Gegner in Reichweite",still);
  if(Vector2.Distance(p.ort,m.ort)>kunst.Weite+m.r||!Sicht(p.ort,m.ort))return RollenGrund(m.name+" ist außer Reichweite",still);
  if(Werk.Rolle(this,i,0,m)){}
  else if(rolle==Rolle.Tank)Herausfordern(m,0);
  else if(rolle==Rolle.Stuetze)Entbloessen(m,kunst,0);
  else if(i==0){
   string warum=Brechen(m,0);if(warum!=null)return RollenGrund(warum,still);Bericht.unterbrochen[0]++;
  }else if(!Festhalten(m,rolle,0))return RollenGrund("Auf "+m.name+" wirkt das nicht",still);
  p.winkel=Winkel(m.ort-p.ort);p.blick=.4f;
  return RollenFertig(i,kunst,m.ort);
 }
 bool RollenFertig(int i,Rollenkunst kunst,Vector2 ziel){
  p.fokus-=kunst.Fokus;RollenPausen[i]=kunst.Pause;k.heimkehr=0;geaendert=true;
  // Sichtbare Handbewegung ohne zweite Wirkung: Der Schlag gilt schon als gesendet.
  if(p.kunst<0||p.gesendet){p.kunst=4;p.gesendet=true;p.aktion=0;p.frei=freiC[2];p.ausklang=endeC[2];p.bereit=freiC[2]+.118f;p.signal++;}
  Geraeusch(p.ort,7);return true;
 }
 Wache RollenZiel(float weite,bool zaubert){
  Wache best=null;float nah=99;
  foreach(var m in k.gegner){
   if(m.hp<=0||m.ergeben||m.verschont)continue;float d=Vector2.Distance(m.ort,p.ort)-m.r+Abs(Abstand(p.winkel,Winkel(m.ort-p.ort)))*2-(zaubert&&m.gesang>0?20:0);
   if(d<nah&&Vector2.Distance(m.ort,p.ort)<=weite+m.r&&Sicht(p.ort,m.ort)){nah=d;best=m;}
  }
  return best;
 }
 // Unterbricht einen angesagten Angriff; sonst kommt der Grund zurück, warum es nicht ging.
 int handelt; // Gruppenplatz, der gerade unterbricht: Nur die Spielfigur übt dabei ihren Lernschritt.
 string Brechen(Wache m,int wer){
  if(m.gesang<=.02f)return m.name+" holt gerade nicht aus";
  if(m.Boss>=0&&!m.brechbar)return "Diesen Angriff kann niemand unterbrechen";
  handelt=wer;Unterbrich(m);handelt=0;m.brechbar=false;m.starr=Max(m.starr,m.Boss>=0?1.2f:.8f);HassDazu(m,wer,fx.kraft);unterbrochen++;return null;
 }
 bool Festhalten(Wache m,Rolle rolle,int wer){
  if(rolle==Rolle.Magie){
   if(m.Boss>=0)return false;
   m.fessel=6;m.starr=Max(m.starr,.1f);m.brechbar=false;m.ritt=m.gesang=0;k.zeichen.RemoveAll(z=>z.wer==m.id);
  }else{
   m.verlangsamt=Max(m.verlangsamt,5);
   if(m.Boss<0){m.starr=Max(m.starr,rolle==Rolle.Fern?m.elite?1.5f:2.5f:.8f);m.ritt=0;if(m.gesang>0){handelt=wer;Unterbrich(m);handelt=0;}}
  }
  m.alarm=Max(m.alarm,5.8f);HassDazu(m,wer,fx.kraft*.5f);Anstoss("fessel",m.ort,rolle==Rolle.Magie?0xd0a2ff:0xffd27a,m.id,r:m.r+.6f);return true;
 }
 // ---- Aufhelfen und Wiederbeleben (Z63.1) ----
 // Gemeinsamer letzter Schritt aller Rettungen: Wer schon steht, wird nicht noch einmal erweckt und niemand zahlt doppelt.
 bool Erwecken(int wer,float anteil,int von){
  if(Lebt(wer))return false;
  if(wer==0){
   if(p.angebot>0)return false;
   p.angebot=anteil;p.angebotvon=von;p.angebotzeit=25;Anstoss("angebot",p.ort,0xfff0b8,von,Namevon(von)+" will dir aufhelfen.");return true;
  }
  var c=Mitglied(wer);c.hp=Round(c.max*anteil);c.hueter=1.5f;c.schild=0;c.kunst=-1;c.fokus=Max(c.fokus,30);erweckt++;
  Anstoss("erweckt",c.ort,0xfff0b8,wer,r:1.6f,ziel:Ortvon(von));HeilHassDazu(von,c.hp);geaendert=true;return true;
 }
 public bool RettungAnnehmen(){
  if(p.hp>0||p.angebot<=0)return false;
  p.hp=Round(fx.hp*p.angebot);p.hueter=2;p.angebot=0;p.fokus=Max(p.fokus,fx.fokus*.3f);p.leid?.Clear();erweckt++;
  Anstoss("erweckt",p.ort,0xfff0b8,0,r:1.6f,ziel:Ortvon(p.angebotvon));HeilHassDazu(p.angebotvon,p.hp);geaendert=true;return true;
 }
 // Die Spielfigur liegt, aber mindestens ein Gefährte steht noch: Der Kampf geht weiter.
 public bool Liegend=>p.hp<=0&&GruppeDa&&!p.aufgegeben&&s.gruppe.Exists(c=>c.hp>0);
 public void Aufgeben(){
  if(p.hp>0||p.aufgegeben)return;Endgueltig();
 }
 void Umfallen(string grund){
  p.unterwegs=false;p.schub=0;p.kunst=p.danach=-1;p.angebot=0;p.aufgegeben=false;p.rettet=-1;p.decktzeit=0;p.sturz=grund;Stopp();
  Bericht.gefallen[0]++;if(Liegend){Anstoss("gefallen",p.ort,0xff8a70,0,"Du bist gefallen. Deine Gefährten kämpfen weiter.");geaendert=true;return;}
  Endgueltig();
 }
 void Endgueltig(){
  Bericht.ende="Verloren durch "+(string.IsNullOrEmpty(p.sturz)?"die Flut":p.sturz);LetzterKampf=Bericht;kampfruhe=99;p.aufgegeben=true;
  s.tode++;HaltbarkeitNiederlage();GeleitTod();Anstoss("death",p.ort,text:string.IsNullOrEmpty(p.sturz)?"Die Flut":p.sturz);geaendert=true;
 }
 void LiegeTick(float dt){
  k.Vor(dt);s.Vor(dt);SplitterlichtTick(dt);
  if(p.angebot>0&&(p.angebotzeit-=dt)<=0)p.angebot=0;
  Magie(dt);Verfolge(dt);Gefahren(dt);GefaehrtenTick(dt);MuehleTick(dt);
  if(p.hp<=0&&!Liegend&&!p.aufgegeben)Endgueltig();
 }
 void RollenTick(float dt){
  var cd=RollenPausen;for(int i=0;i<4;i++)cd[i]=Max(0,cd[i]-dt);
  p.decktzeit=Max(0,p.decktzeit-dt);p.staerkung.Tick(dt);LeidTick(0,dt);RueckkehrTick(dt);
  if(p.hp<=0||p.rettet<0)return;
  int wer=p.rettet;bool heiler=MeineRolle==Rolle.Heiler;var kunst=Kunstvon(3);
  if(wer==0||Lebt(wer)||Mitglied(wer)==null||p.unterwegs||p.schub>0||p.kunst>=0&&!p.gesendet||Vector2.Distance(p.ort,Ortvon(wer))>kunst.Weite+.6f||!heiler&&k.gefahr>0){
   p.rettet=-1;if(wer>0&&!Lebt(wer))Sage("Aufhelfen abgebrochen");return;
  }
  p.winkel=Winkel(Ortvon(wer)-p.ort);p.blick=.2f;p.rettzeit+=dt;
  if(p.rettzeit<(heiler?RettungHeiler:RettungHand))return;
  p.rettet=-1;if(p.fokus>=kunst.Fokus&&Erwecken(wer,heiler?.45f:.3f,0))RollenFertig(3,kunst,Ortvon(wer));
 }
 public float Rettungsstand=>p.rettet<=0?0:Clamp01(p.rettzeit/(MeineRolle==Rolle.Heiler?RettungHeiler:RettungHand));
}
}
