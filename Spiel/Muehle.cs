using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Versunkene Mühle (Z66): Regeln des Verlieses für fünf. Raumplan in Muehlenwelt.cs, Bild in Muehlenbild.cs, Tafel in Menues/Muehlenfenster.cs.
// Drei Lagen: der Vorposten schlägt Alarm, das Wehrrad braucht jemanden, der es hält, der Wächter wird mit dem Wasser stärker.
[Serializable] public sealed class Muehlenstand {
 public int grad,wellen;public float wehr,wasser;public bool offen,keil,alarm,geflutet,truhe;public float dauer;
}
public sealed partial class Kapitel {public Muehlenstand muehle=new Muehlenstand();}
public sealed partial class Chronik {public int muehlenTag;public int[] muehlenSiege=new int[3];public float[] muehlenBest=new float[3];public bool muellerDaheim;public int muehlenErinnerungen;}
public partial class Fahrt {
 public static readonly string[] MuehlenGrad={"Normal","Heroisch","Herausforderung"};
 // Bis O60 stieg die Gruppe vor dem Wächter einmal auf. Seither bleibt sie auf Eingangsstufe, dafür hat er 8,7 % weniger Leben und 6,6 % weniger Wucht
 // (vorher .76 und 3.6; gemessen mit Spiel/Muehlenquote.cs, Zahlen in Doku/Wo-ist-was/kampf-schmiede.md).
 internal static float waechterLeben=.694f,waechterWucht=3.36f;
 static readonly float[] gradLeben={1,1.35f,1.6f},gradWucht={1,1.25f,1.45f};
 public const float RadDauer=20,FlutDauer=30,RadWeite=1.9f,MuehlenFrist=900;public const int KeilPreis=8;
 [NonSerialized]public int radNr=-1,radWer=-1;float flutTakt,radLeer;
 // Der Mühlentag richtet sich nach der Zeit im Glockenbruch: Hochwasser an zwei von sieben Tagen, volle Beute einmal je Tag.
 public int Muehlentag=>Weltzeit.Spieltag((s.Reise(2)??k)?.zeit??0)+1;
 public bool MuehleHochwasser=>Muehlentag%7>=5;
 public bool MuehleBeuteFrei=>s.muehlenTag!=Muehlentag;
 // ---- Eingang im Glockenbruch ----
 Gebiet eingangGebiet;Vector2 eingangOrt,eingangBlick;
 public Vector2 MuehlenEingang(out Vector2 blick){
  if(eingangGebiet!=g){
   eingangGebiet=g;var z=g.zones[Min(26,g.zones.Length-1)];float best=-99;eingangOrt=z.P;eingangBlick=Vector2.up;
   for(int i=0;i<32;i++){
    var d=Richtung(i*PI/16);var steh=z.P+d*(z.r-1.6f);
    if(!g.Frei(steh,.5f,true)||g.Breite(z.P+d*(z.r+1.6f))>-1||g.Breite(z.P+d*(z.r+4))>-1)continue;
    float steigt=g.GrundHoehe(z.P+d*(z.r+4))-g.GrundHoehe(steh);if(steigt>5||Wasserreise.Tiefe(g,steh)>0)continue;if(steigt>best){best=steigt;eingangOrt=z.P+d*(z.r+.9f);eingangBlick=-d;}
   }
  }
  blick=eingangBlick;return eingangOrt;
 }
  // Müller Odo steht nach dem ersten Sieg neben der Tafel.
 public Vector2 MuellerOrt(out Vector2 blick){var o=MuehlenEingang(out blick);return g.Nahe(o+blick*2.3f+new Vector2(blick.y,-blick.x)*-2.6f,.4f,true,o+blick*2.2f);}
 public bool MuellerNah=>s.muellerDaheim&&g.Bruch&&!probe&&g.zones.Length>26&&Vector2.Distance(p.ort,MuellerOrt(out _))<1.7f;
 public bool AmMuehlenEingang=>g.Bruch&&!probe&&g.zones.Length>26&&Vector2.Distance(p.ort,MuehlenEingang(out var b)+b*2.2f)<2.6f;
 public bool MuehleEingangText(out string text){text=null;if(k!=null&&k.gefahr<=0&&MuellerNah){text="Ansprechen   ·   Müller Odo";return true;}if(k==null||k.gefahr>0||!AmMuehlenEingang)return false;text="Tafel lesen   ·   Versunkene Mühle";return true;}
 bool MuehleEingangTat(){if(k.gefahr<=0&&MuellerNah){Stopp();return Sage(MuehleBeuteFrei?"Müller Odo: Oben ist heller Tag, und unten hört die Flutnacht nicht auf. Wer hineingeht, erlebt sie von vorn.":MuellerArbeitet?"Müller Odo: Ich mahle wieder im Dorf und sehe hier nach dem Rechten. Für heute gibt die alte Mühle nichts mehr her.":"Müller Odo: Für heute gibt die Mühle nichts mehr her. Danke, dass ihr mich herausgeholt habt.")||true;}if(k.gefahr>0||!AmMuehlenEingang)return false;Anstoss("menu",p.ort,text:"muehle");return true;}
 // Ein begonnener Lauf bleibt stehen, bis ein anderer Grad gewählt, neu begonnen oder die Mühle bezwungen und verlassen wird.
 public Kapitel MuehlenLauf=>s.Reise(Muehlenwelt.Id);
 public bool MuehleBetreten(int grad,bool neu){
  if(g.Muehle||k.gefahr>0||p.hp<=0||HeimSperre()!=null)return false;
  var alt=MuehlenLauf;if(alt!=null&&(neu||alt.gewonnen||alt.muehle.grad!=grad))s.reisen.Remove(alt);
  muehlenGrad=Clamp(grad,0,2);Reise(Muehlenwelt.Id);radNr=radWer=-1;geaendert=true;return true;
 }
 public bool MuehleVerlassen(){if(!g.Muehle||k.gefahr>0)return false;radNr=radWer=-1;Reise(2);geaendert=true;return true;}
 int muehlenGrad;
 void MuehleBesetzen(){
  k.muehle=new Muehlenstand{grad=muehlenGrad};for(int i=8;i<k.offen.Length;i++)k.offen[i]=true;
  foreach(var m in k.gegner){
   if(m.k==11)MuehlenGegner(m,waechterLeben,waechterWucht,2);else if(m.elite){MuehlenGegner(m,m.zone==1?9:8,5.5f,1);m.horn=m.zone==1;}
   else if(m.zone!=3)MuehlenGegner(m,4,5.5f,1);
  }
 }
 void MuehlenGegner(Wache m,float leben,float wucht,int art){int i=k.muehle.grad;Gruppengegner(m,leben*gradLeben[i],wucht*gradWucht[i],art);}
 // ---- Lage 1: Horn. Lage 2: Rad. Lage 3: Wasser. ----
 bool HornSchritt(Wache m,float dt){
  if(k.muehle==null||k.muehle.alarm)return false;
  if(m.urteil){
   if(!m.brechbar){m.urteil=false;m.urteilzeit=11;return false;}
   if(m.gesang<=0){
    m.urteil=m.brechbar=false;k.muehle.alarm=true;Anstoss("wave",Muehlenwelt.Horn,0xffc46a,m.id,r:14);Sage("Das Horn ruft Verstärkung aus der Tiefe.");
    for(int i=0;i<3;i++)Nachschub(i==1?1:2-i,new Vector2(-2+i*2,-2.6f),1,2.6f);
   }
   return true;
  }
  if(m.kampfzeit<=dt)m.urteilzeit=5;m.urteilzeit-=dt;
  if(m.urteilzeit>0||m.starr>0||m.gesang>0||m.ritt>0)return false;
  m.urteil=m.brechbar=true;m.gesang=m.ansage=3.2f;m.titel="Hornruf";m.warten=Max(m.warten,3.8f);Anstoss("bossCast",m.ort,0xffc46a,m.id,m.titel);return true;
 }
 void Nachschub(int art,Vector2 ort,int zone,float leben){
  var m=Stelle(art,ort,zone,false,true);MuehlenGegner(m,leben,4.5f,1);m.alarm=5.8f;m.kennt=true;m.reizort=radWer>=0?Ortvon(radWer):p.ort;Anstoss("summon",m.ort,m.farbe,r:2);
 }
 public Vector2 RadOrt(int nr)=>nr==0?Muehlenwelt.Wehrrad:Muehlenwelt.Stauhebel;
 Wache Waechter=>k.gegner.Find(m=>m.Boss==2);
 bool HebelGebraucht=>k.muehle.wasser>.02f&&!k.gewonnen;
 bool RadGebraucht(int nr)=>nr==0?!k.muehle.offen&&!k.muehle.keil:HebelGebraucht;
 float MuehlenPanzer(Wache m)=>g.Muehle&&m.Boss==2&&k.muehle.geflutet?.25f:1;
 bool MuehleTat(int id){
  var z=k.muehle;
  if(id==0||id==7){if(k.gefahr>0)return Sage("Erst nach dem Kampf.");Anstoss("menu",p.ort,text:"muehle");return true;}
  if(id==2)return Sage(z.offen?"Das Wehrtor ist offen.":"Das Wehrtor hängt am Wehrrad: "+RoundToInt(z.wehr*100)+" % gehoben.");
  if(id==3){
   if(!k.gewonnen)return Sage("Die Truhe öffnet sich erst, wenn der Mühlwächter gefallen ist.");
   MuehlenBeute();return true;
  }
  if(id==6){
   if(z.keil||z.offen)return Sage("Das Rad braucht keinen Keil mehr.");
   if(Waffenlos(2))return Sage("Zuerst muss der Radwächter fallen, sonst schlägt er den Keil heraus.");
   if(s.splitter<KeilPreis)return Sage("Für Beschlag und Keil brauchst du "+KeilPreis+" Splitter. Das Rad lässt sich auch von Hand halten.");
   s.splitter-=KeilPreis;z.keil=true;k.offen[6]=true;if(radNr==0)radNr=radWer=-1;Anstoss("chain",p.ort,0xe9bc77,ziel:Muehlenwelt.Wehrrad);geaendert=true;return Sage("Der Keil sitzt. Das Wehr hebt sich von allein, alle haben die Hände frei.")||true;
  }
  if(id!=4&&id!=5)return false;int nr=id-4;
  if(!RadGebraucht(nr))return Sage(nr==0?(z.offen?"Das Wehr ist oben.":"Der Keil hält das Rad."):"Das Wasser steht tief.");
  if(radNr==nr&&radWer==0){
   int wer=Radhelfer(nr);if(wer<0)return Sage("Niemand aus der Gruppe ist frei, um dich abzulösen.");
   radWer=wer;return Sage(Namevon(wer)+" übernimmt "+(nr==0?"das Rad.":"den Hebel."))||true;
  }
  radNr=nr;radWer=0;Stopp();p.unterwegs=false;Sage(nr==0?"Du hältst das Wehrrad. Noch einmal drücken: ein Gefährte löst dich ab.":"Du drückst den Stauhebel. Das Wasser sinkt.");return true;
 }
 bool Waffenlos(int zone)=>k.gegner.Exists(m=>m.hp>0&&m.zone==zone&&m.elite);
 int Radhelfer(int nr){
  int wer=-1;float nah=30;if(GruppeDa)foreach(var c in s.gruppe)if(c.hp>0&&Rollenlehre.Platz(c.Rolle)==2){float d=Vector2.Distance(c.ort,RadOrt(nr));if(d<nah){nah=d;wer=c.platz;}}
  return wer;
 }
 bool RadSchritt(Gefaehrte c,float dt){
  if(radWer!=c.platz||radNr<0)return false;var o=RadOrt(radNr);c.guss=0;c.kunst=-1;
  if(Vector2.Distance(c.ort,o)>1.3f)Laufe(c,o+(c.ort-o).normalized*1.1f,.12f,dt);else c.winkel+=Abstand(c.winkel,Winkel(o-c.ort))*Min(1,dt*9);
  return true;
 }
 public bool RadGehalten(int nr)=>netzRad==nr||radNr==nr&&radWer>=0&&Lebt(radWer)&&Vector2.Distance(Ortvon(radWer),RadOrt(nr))<RadWeite;
 void MuehleTick(float dt){
  if(!g.Muehle||k.muehle==null)return;var z=k.muehle;
  if(radNr>=0&&(!Lebt(radWer)||!RadGebraucht(radNr)||radWer==0&&Vector2.Distance(p.ort,RadOrt(radNr))>RadWeite))radNr=radWer=-1;
  if(!z.offen){
   bool halt=z.keil||RadGehalten(0);float vor=z.wehr;z.wehr=Clamp01(z.wehr+(halt?dt/RadDauer:-dt/(RadDauer*2.5f)));
   for(int i=z.wellen;i<3;i++)if(z.wehr>.04f+i*.32f&&halt){
    z.wellen=i+1;Sage(i==0?"Das Rad knarrt. Aus dem Wasser kommt Antwort.":"Noch mehr kommen aus dem Wasser.");
    Nachschub(0,new Vector2(10.5f,-26.5f),2,2.2f);Nachschub(i==1?1:3,new Vector2(-10.5f,-27.5f),2,2.2f);if(z.grad>1)Nachschub(0,new Vector2(10,-14),2,2.2f);
   }
   if(z.wehr>=1&&vor<1){z.offen=true;radNr=radWer=-1;k.offen[4]=k.offen[6]=true;g.suche?.Erneuern();Anstoss("quake",new Vector2(0,-30.5f),0x6fb8d8,r:4);Sage("Das Wehr ist oben. Der Weg zum Mahlsaal ist frei.");geaendert=true;}
  }
  var w=Waechter;bool kampf=w!=null&&w.hp>0&&w.alarm>0;
  if(k.gefahr>0&&!k.gewonnen)z.dauer+=dt;
  float ziel=RadGehalten(1)?-dt/4:kampf?dt/(FlutDauer*(z.grad>1?.8f:1)):-dt/12;z.wasser=Clamp01(z.wasser+ziel);
  if(!z.geflutet&&z.wasser>=.999f){z.geflutet=true;flutTakt=1;radLeer=0;Anstoss("wave",w.ort,0x6fb8d8,w.id,r:16);for(int i=0;i<z.grad;i++)Nachschub(3,new Vector2(i==0?-11:11,-61),5,2.2f);Sage("Das Wasser steht hoch und schützt den Wächter. Senkt es am Stauhebel.");}
  if(z.geflutet&&z.wasser<.3f){z.geflutet=false;if(kampf){w.starr=Max(w.starr,1.5f);Sage("Das Wasser fällt. Der Wächter liegt frei.");}}
  if(z.geflutet&&kampf){
   if((flutTakt-=dt)<=0){flutTakt=2;for(int i=0;i<Gruppenplaetze;i++)if(Lebt(i)&&(i==0||Mitglied(i)!=null))LeidenAn(i,w.kraft*w.wucht*.16f,w,"flut");}
   // Greift niemand zum Hebel, geht nach einer Weile ein Gefährte.
   if(radWer<0&&(radLeer+=dt)>4){int wer=Radhelfer(1);if(wer>0){radNr=1;radWer=wer;Sage(Namevon(wer)+" läuft zum Stauhebel.");}radLeer=0;}
  }
 }
 // ---- Abschluss ----
 void MuehleBesiegt(Wache m){
  var z=k.muehle;radNr=radWer=-1;z.geflutet=false;s.muehlenSiege[z.grad]++;if(s.muehlenBest[z.grad]<=0||z.dauer<s.muehlenBest[z.grad])s.muehlenBest[z.grad]=z.dauer;
  Anstoss("seal",m.ort,m.farbe,2,m.name);p.hueter=3;k.reste.Clear();foreach(var q in k.strahlen)if(q.feind)q.ende=0;
  foreach(var q in k.gegner)if(q.ruf&&q.hp>0){q.hp=0;Anstoss("kill",q.ort,q.farbe,q.id,r:q.r);}
  // Der Verschollene kommt genau einmal zurück, gleich wie oft die Mühle fällt.
  if(!s.muellerDaheim){s.muellerDaheim=true;Sage("Hinter dem Mahlwerk ruft jemand: Müller Odo lebt. Er wartet oben am Eingang.");}
  k.gewonnen=true;k.finale=3.21f;k.best=k.best<=0?k.zeit:Min(k.best,k.zeit);geaendert=true;
 }
 // Volle Beute einmal je Spieltag, danach nur Splitter: Wiederholen lohnt sich, ersetzt aber nicht das übrige Spiel.
 // Das zweite Stück ist der Lohn der Ausrüstungsspirale (O61); Erfahrung gibt jeder Sieg, am selben Tag weniger.
 void MuehlenBeute(){
  var z=k.muehle;if(z.truhe)return;z.truhe=true;k.offen[3]=true;var o=Muehlenwelt.Truhe+new Vector2(.6f,1.8f);bool voll=MuehleBeuteFrei;
  if(voll){
   s.muehlenTag=Muehlentag;Fall(o,rank:z.grad==0?3:4,radius:1.2f);Fall(o,rank:3,radius:1.5f,stueck:VerliesLohn(z.grad));if(z.grad>0)Fall(o,rank:3,radius:1.8f);
   if(z.grad==2&&z.dauer<=MuehlenFrist)Fall(o,rank:4,radius:2);
  }
  if(voll)JagdGabe(3,2+z.grad); // Gischtperlen, sonst nur von Anführern am Wasser; Stoff für Rüstung der Jagdwerkbank
  VerliesEP(voll,z.grad);
  bool erinnert=(s.muehlenErinnerungen>>z.grad&1)==0;s.muehlenErinnerungen|=1<<z.grad;
  s.splitter+=voll?14+6*z.grad:4;Anstoss("chest",Muehlenwelt.Truhe,id:3);if(erinnert)Sage("Du erinnerst dich: "+Erinnerungstext[z.grad]);else Sage(voll?"Die Truhe der Müllergilde ist offen.":"Die volle Beute gibt es einmal je Spieltag. Heute liegen hier noch 4 Splitter.");geaendert=true;
 }
 // Eigene Erinnerungen des Finders, eine je Grad. Sie sagen nichts über Volk oder Herkunft und passen zu jeder Figur.
 public static readonly string[] Erinnerungstext={
  "An diesem Rad hast du in einer früheren Flutnacht gestanden. Neben dir hielt noch jemand die Speichen. Das Gesicht fehlt dir.",
  "Durch das Horn rief jemand deinen Namen, nicht den Alarm. Du bist trotzdem geblieben.",
  "Das Wehr ist nicht gebrochen. Du hast geholfen, es zu öffnen, damit das Wasser an den Häusern vorbeizieht."};
 public string MuehlenErinnerung(int grad)=>(s.muehlenErinnerungen>>grad&1)!=0?Erinnerungstext[grad]:null;
 Ziel MuehleZiel(){
  var z=k.muehle;
  if(k.gewonnen)return z.truhe?new Ziel(g.shrines[7],"Die Mühle läuft","Der Stollenausgang führt zurück ins Tal."):new Ziel(g.shrines[3],"Die Mühle läuft","Öffne die Mühlentruhe neben dem Mahlwerk.");
  if(z.offen)return z.geflutet?new Ziel(g.shrines[5],"Das Wasser steht hoch","Jemand muss den Stauhebel drücken, bis das Wasser gefallen ist."):new Ziel(g.zones[5],"Der Mühlwächter","Unterbrecht das Urteil, haltet den Tank am Leben und achtet auf das Wasser.");
  if(k.gegner.Exists(m=>m.hp>0&&m.zone==1&&!m.ruf))return g.hochwasser&&p.ort.y>14?new Ziel(g.zones[3],"Hochwasser im Hauptstollen","Nimm den gesicherten Seitenstollen im Westen."):new Ziel(g.zones[1],"Der Vorposten","Unterbrecht die Hornbläserin, bevor sie Verstärkung ruft.");
  return new Ziel(g.shrines[4],"Das Wehrrad   ·   "+RoundToInt(z.wehr*100)+" %",z.keil?"Der Keil hält das Rad. Wehrt ab, was aus dem Wasser kommt.":"Einer hält das Rad, die anderen schützen ihn. Ein Keil aus der Kiste hält es allein.");
 }
}
}
