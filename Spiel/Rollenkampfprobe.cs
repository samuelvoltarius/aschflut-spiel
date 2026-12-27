using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Rollenkampfprobe (Z61, Z62, Z63.1, Z88.1): Bedrohung, Tank, Heiler, Schaden, Gefährten, Rollenwechsel und Laden.
// Gegenproben: dieselbe Begegnung mit vollständiger Gruppe, ohne Tank, ohne Heiler und allein.
public partial class Ablauf {
 IEnumerator Rollenkampfprobe(){
  Bereit();var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  RpZiel(m);RpTank(m);RpHeiler(m);RpSchaden(m);RpStuetze(m);yield return null;
  RpRettung(m);RpGefallen(m);RpWechsel(m);RpLaden(m);RpRueckkehr(m);yield return null;
  if(Flag("--nurregeln")){Log("Rollenkampfprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);yield break;}
  for(int i=0;i<3;i++){
   var a=RpKampf(i==0?2:0,i==2?2:1,"voll",11+i);m.Fall(a.sieg,"Vollständige Gruppe gewinnt, Spielfigur "+(i==0?"Tank":i==1?"Heiler":"Schaden"),a.text);yield return null;
  }
  // Unterstützung belegt einen Schadensplatz: gespielt als Bannerträger und Späher, dazu ein begleitender Bannerträger.
  for(int i=0;i<3;i++){
   var a=i==2?RpKampf(0,1,"stuetze",16):RpKampf(i==0?2:1,3,"voll",14+i);m.Fall(a.sieg,"Vollständige Gruppe mit Unterstützung gewinnt, "+(i==0?"Spielfigur Bannerträger":i==1?"Spielfigur Späher":"Thea als Gefährtin"),a.text);yield return null;
  }
  int ohneTank=0,ohneHeiler=0,allein=0;string t1="",t2="",t3="";
  for(int i=0;i<3;i++){
   var a=RpKampf(0,2,"ohneTank",21+i);if(a.verloren)ohneTank++;t1+=(i>0?" | ":"")+a.text;yield return null;
   a=RpKampf(0,2,"ohneHeiler",31+i);if(a.verloren)ohneHeiler++;t2+=(i>0?" | ":"")+a.text;yield return null;
   a=RpKampf(0,2,"allein",41+i);if(a.verloren)allein++;t3+=(i>0?" | ":"")+a.text;yield return null;
  }
  m.Fall(ohneTank==3,"Gegenprobe: ohne Tank verliert die Gruppe",t1);
  m.Fall(ohneHeiler==3,"Gegenprobe: ohne Heiler verliert die Gruppe",t2);
  m.Fall(allein==3,"Gegenprobe: allein ist der Gruppengegner zu stark",t3);
  yield return RpBilder(m);
  ZumTitel();Log("Rollenkampfprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static void RpT(Fahrt f,int n,Action je=null){for(int i=0;i<n;i++){je?.Invoke();f.Tick(Fahrt.Takt);f.ausgabe.Clear();}}
 // Gefährten auf feste Plätze; sie bleiben passiv, wenn nur eine Regel gemessen wird.
 static void RpGruppe(Fahrt f,params int[] wer){foreach(int i in wer)f.Einladen(i);f.ausgabe.Clear();}
 static void RpZiel(Kampfmessung m){
  {var n=KpFertig(0,2);var f=n.f;var z=n.Gegner(2,5);z.hp=z.max=1e6f;z.alarm=5;RpT(f,300,()=>f.p.hp=f.fx.hp);m.Fall(z.opfer==0&&z.hass==null,"Allein gibt es kein anderes Ziel","Ziel "+z.opfer+", Bedrohungsliste leer "+(z.hass==null));}
  {
   var n=KpFertig(0,2);var f=n.f;RpGruppe(f,0,2,5);f.s.gruppeRuht=true;var z=n.Gegner(2,6,ruhig:true);z.alarm=6;RpT(f,2,()=>z.alarm=6);bool erst=z.opfer==0;
   z.hass[3]=100;z.hass[0]=95;z.opfer=0;RpT(f,1);bool knapp=z.opfer==0;z.hass[3]=140;RpT(f,1);bool klar=z.opfer==3;
   var l=f.s.gruppe[2];l.hp=0;RpT(f,1);bool tot=z.opfer!=3;l.hp=l.max;
   m.Fall(erst&&knapp&&klar&&tot,"Ziel wechselt nur bei deutlich mehr Bedrohung und bei Gefallenen","knapp mehr: bleibt "+knapp+", klar mehr: wechselt "+klar+", Ziel gefallen: neues Ziel "+tot);
  }
  {
   var n=KpFertig(2,1);var f=n.f;RpGruppe(f,2,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,1.6f,ruhig:true);z.alarm=6;f.Tick(Fahrt.Takt);float h0=f.Hass(z,0),l0=z.hp;f.Treffer(z,1,0);float tank=(f.Hass(z,0)-h0)/(l0-z.hp);
   var n2=KpFertig(2,2);var f2=n2.f;RpGruppe(f2,2,5,6);f2.s.gruppeRuht=true;z=n2.Gegner(2,1.6f,ruhig:true);z.alarm=6;f2.Tick(Fahrt.Takt);h0=f2.Hass(z,0);l0=z.hp;f2.Treffer(z,1,0);float nah=(f2.Hass(z,0)-h0)/(l0-z.hp);
   m.Fall(Abs(tank-Fahrt.TankHass)<.1f&&Abs(nah-1)<.1f&&f.MeineRolle==Rolle.Tank&&f2.MeineRolle==Rolle.Nah,"Tank erzeugt mehr Bedrohung je Schaden","Schildschutz "+tank.ToString("F1")+", Vorstoß "+nah.ToString("F1"));
  }
  string rollen="";bool alle=true;Rolle[] soll={Rolle.Heiler,Rolle.Magie,Rolle.Magie,Rolle.Fern,Rolle.Fern,Rolle.Stuetze,Rolle.Tank,Rolle.Nah,Rolle.Stuetze};
  for(int i=0;i<9;i++){var r=KpFertig(i/3,i%3+1).f.MeineRolle;alle&=r==soll[i];rollen+=(i>0?", ":"")+Klassentafel.Name(i/3,i%3+1)+" = "+Rollenlehre.Name[(int)r];}
  m.Fall(alle,"Rolle folgt aus Klasse und Spielweise",rollen);
 }
 static void RpTank(Kampfmessung m){
  {
   var n=KpFertig(2,1);var f=n.f;RpGruppe(f,2,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,8,ruhig:true);z.alarm=6;RpT(f,2,()=>z.alarm=6);z.hass[2]=5000;RpT(f,2,()=>z.alarm=6);int vor=z.opfer;
   bool ok=f.RolleWirken(0,z.id);RpT(f,1);int nach=z.opfer;z.hass[2]=1e6f;RpT(f,200,()=>z.alarm=6);bool haelt=z.opfer==0;float vorn=z.hass[0]/z.hass[2];RpT(f,60,()=>z.alarm=6);bool bleibt=z.opfer==0;z.hass[2]=z.hass[0]*2;RpT(f,2,()=>z.alarm=6);int spaeter=z.opfer;
   m.Fall(vor==2&&ok&&nach==0&&haelt&&spaeter==2,"Herausforderung zwingt das Ziel etwa 4 Sekunden","vorher Platz "+vor+", danach "+nach+", nach 3,3 s gehalten "+haelt+", nach 4,3 s mit doppelter Bedrohung eines anderen Platz "+spaeter);
   m.Fall(vorn>1.09f&&vorn<1.11f&&bleibt,"Wer ruft, behält für diese Zeit 10 % Vorsprung und danach das Ziel","Bedrohung gegen den Nächsten "+(100*vorn).ToString("F0")+" %, nach dem Ende gehalten "+bleibt);
   // Ruft ein Gefährte und fällt, wirkt der Ruf nicht weiter.
   z.zwang=1;z.zwangzeit=Fahrt.ZwangDauer;z.hass[0]=500;z.hass[1]=1;z.hass[2]=900;RpT(f,1,()=>z.alarm=6);bool ruft=z.opfer==1&&z.hass[1]>980;f.Mitglied(1).hp=0;RpT(f,1,()=>z.alarm=6);bool aus=z.opfer==2&&z.hass[1]==0;f.Mitglied(1).hp=f.Mitglied(1).max;RpT(f,2,()=>z.alarm=6);
   m.Fall(ruft&&aus&&z.opfer==2&&z.zwangzeit<=0,"Der Vorsprung gilt auch für Gefährten und endet, wenn der Rufende fällt","gehalten "+ruft+", nach dem Fall frei "+aus+", nach dem Aufhelfen Platz "+z.opfer);
   bool pause=!f.RolleWirken(0,z.id);m.Fall(pause&&f.RollenPause(0)>0,"Herausforderung hat eine Abklingzeit",f.RollenPause(0).ToString("F1")+" s übrig");
  }
  {
   var n=KpFertig(2,1);var f=n.f;RpGruppe(f,2,5,6);f.s.gruppeRuht=true;var l=new List<Wache>();for(int i=0;i<4;i++){var q=n.Gegner(2,i<3?4:11,ruhig:true,richtung:i*1.5f);q.alarm=6;l.Add(q);}
   RpT(f,2,()=>l.ForEach(q=>q.alarm=6));l.ForEach(q=>{q.hass[2]=900;});RpT(f,2,()=>l.ForEach(q=>q.alarm=6));bool ok=f.RolleWirken(1);RpT(f,1);
   m.Fall(ok&&l[0].opfer==0&&l[1].opfer==0&&l[2].opfer==0&&l[3].opfer==2,"Bannruf holt alle Gegner in 8 m, keinen darüber hinaus","Ziele "+l[0].opfer+", "+l[1].opfer+", "+l[2].opfer+", fern "+l[3].opfer);
  }
  {
   // Einzeln herauslocken: drei ahnungslose Gegner stehen beieinander, nur der gerufene kommt.
   var n=KpFertig(2,1);var f=n.f;f.p.ort-=Vector2.up*3;var l=new List<Wache>();for(int i=0;i<3;i++){var q=n.Gegner(i==1?0:2,9,richtung:(i-1)*.25f);q.winkel=0;q.tat=Tat.Fressen;q.tatzeit=99;q.tatziel=q.ort;l.Add(q);}
   bool ok=f.RolleWirken(0,l[0].id);bool andere=false;RpT(f,150,()=>{andere|=l[1].alarm>0||l[2].alarm>0;});
   m.Fall(ok&&l[0].alarm>0&&!andere,"Ein Gegner lässt sich einzeln herauslocken","gerufen "+(l[0].alarm>0)+", übrige alarmiert "+andere+", Abstand "+Vector2.Distance(l[0].ort,f.p.ort).ToString("F1")+" m");
  }
  {
   var n=KpFertig(2,1);var f=n.f;RpGruppe(f,2,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,9,ruhig:true);float Verlust(bool deckung){
    float sum=0,eigen=0;var c=f.s.gruppe[1];for(int i=0;i<60;i++){c.hp=c.max;c.hueter=0;f.p.hp=f.fx.hp;f.p.schild=0;if(deckung){f.p.deckt=2;f.p.decktzeit=6;}else f.p.decktzeit=0;float vor=f.p.hp;f.k.gefahr=0;f.GruppeSchaden(2,c.max*.2f,z);sum+=c.max-c.hp;eigen+=vor-f.p.hp;}
    f.p.decktzeit=0;letzterEigen=eigen/60;return sum/60;}
   float ohne=Verlust(false),mit=Verlust(true);m.Fall(Abs(mit/ohne-.5f)<.05f&&letzterEigen>0&&letzterEigen<ohne*.45f,"Deckung halbiert den Schaden des Gefährten","ohne "+ohne.ToString("F0")+", mit "+mit.ToString("F0")+", der Tank trägt "+letzterEigen.ToString("F0"));
   f.Anvisieren(2);f.k.gefahr=0;f.p.fokus=f.fx.fokus;bool ok=f.RolleWirken(2);f.Anvisieren(0);m.Fall(ok&&f.p.decktzeit>5&&f.p.deckt==2,"Deckung gilt dem gewählten Gefährten","Platz "+f.p.deckt+", "+f.p.decktzeit+" s");
  }
 }
 static float letzterEigen;
 static void RpHeiler(Kampfmessung m){
  var n=KpFertig(0,1);var f=n.f;RpGruppe(f,0,5,4);f.s.gruppeRuht=true;var z=n.Gegner(2,9,ruhig:true);z.alarm=6;void Halt(int t){RpT(f,t,()=>{z.alarm=6;f.p.fokus=f.fx.fokus;});}Halt(2);
  f.Anvisieren(0);string kette="";for(int i=0;i<4;i++){f.NaechsterSchuetzling();kette+=f.Schuetzling+" ";}
  m.Fall(kette=="1 2 3 0 ","Verbündete lassen sich der Reihe nach anvisieren","Reihenfolge "+kette);
  var c=f.s.gruppe[1];f.Anvisieren(2);c.hp=c.max*.4f;float vor=c.hp,h0=f.Hass(z,0);bool ok=f.RolleWirken(0);float plus=c.hp-vor;
  m.Fall(ok&&plus>c.max*.15f&&f.Hass(z,0)-h0>plus*.4f,"Lichtstrom heilt den Gewählten und macht Gegner aufmerksam","Leben +"+plus.ToString("F0")+", Bedrohung +"+(f.Hass(z,0)-h0).ToString("F0"));
  Halt(130);c.hp=c.max;h0=f.Hass(z,0);ok=f.RolleWirken(0);m.Fall(!ok&&f.Hass(z,0)==h0,"Volle Leben: keine Heilung, keine Bedrohung, keine Abklingzeit","abgelehnt "+!ok+", Pause "+f.RollenPause(0).ToString("F1"));
  ok=f.RolleWirken(1);float schild=c.schild;c.hueter=0;f.GruppeSchaden(2,schild*.5f/Max(.1f,1-f.fx.schutz),z);m.Fall(ok&&schild>0&&c.hp==c.max&&c.schild<schild,"Schutzlicht fängt Schaden für andere ab","Schild "+schild+" auf "+c.schild+", Leben voll "+(c.hp==c.max));
  c.schild=0;f.LeidAn(2,1,8,f.fx.hp*.02f,z.id);float l0=c.hp;Halt(125);float gift=l0-c.hp;ok=f.RolleWirken(2);float l1=c.hp;Halt(125);
  m.Fall(gift>0&&ok&&c.leid.Count==0&&c.hp>=l1,"Reinigung beendet das Gift","Verlust in 2 s "+gift.ToString("F0")+", danach "+(l1-c.hp).ToString("F0"));
  Halt(400);c.hp=0;f.Anvisieren(2);c.ort=f.p.ort+Vector2.left*3;ok=f.RolleWirken(3);Halt(160);bool auf=c.hp>0;m.Fall(ok&&auf&&f.RollenPause(3)>30&&f.k.gefahr>0,"Heiler belebt mitten im Kampf wieder","Leben "+c.hp.ToString("F0")+" von "+c.max+", Pause "+f.RollenPause(3).ToString("F0")+" s");
  Halt(60);c.hp=0;bool nochmal=f.RolleWirken(3);m.Fall(!nochmal,"Zweite Wiederbelebung erst nach der Abklingzeit","abgelehnt "+!nochmal);
  f.p.rollencd[3]=0;f.RolleWirken(3);Halt(40);RpT(f,30,()=>{});f.Tick(Fahrt.Takt,Vector2.right);f.Tick(Fahrt.Takt,Vector2.right);f.ausgabe.Clear();m.Fall(f.p.rettet<0&&c.hp<=0&&f.RollenPause(3)==0,"Weggehen bricht die Wiederbelebung ohne Kosten ab","Fokus blieb, Pause "+f.RollenPause(3));
  var kr=KpFertig(2,2);var g=kr.f;RpGruppe(g,2,5,6);g.s.gruppeRuht=true;var y=kr.Gegner(2,6,ruhig:true);y.alarm=6;RpT(g,2,()=>y.alarm=6);g.s.gruppe[1].hp=0;g.Anvisieren(2);g.s.gruppe[1].ort=g.p.ort+Vector2.left;bool kampf=g.RolleWirken(3);
  y.hp=0;g.s.gruppe[0].hp=0;RpT(g,2);bool ruhe=g.RolleWirken(3);RpT(g,260);m.Fall(!kampf&&ruhe&&g.s.gruppe[1].hp>0,"Ohne Heiler: Aufhelfen nur nach dem Kampf","im Kampf "+kampf+", danach "+ruhe+", steht "+(g.s.gruppe[1].hp>0));
 }
 static void RpSchaden(Kampfmessung m){
  for(int w=0;w<3;w++){
   var n=KpFertig(w==0?0:w==1?1:2,w==1?1:2);var f=n.f;var z=n.Gegner(2,w==2?2.2f:7,true);z.hp=z.max=1e6f;z.alarm=6;f.Tick(Fahrt.Takt);z.gesang=z.ansage=1.5f;f.k.zeichen.Add(new Zeichen{form="disc",wer=z.id,ort=f.p.ort,r=2,dauer=1.4f,schaden=50});
   bool ok=f.RolleWirken(0,z.id),weg=z.gesang<=0&&f.k.zeichen.Count==0;for(int i=0;i<30;i++)f.Tick(Fahrt.Takt);f.p.fokus=f.fx.fokus;f.p.rollencd[0]=0;z.gesang=0;bool leer=f.RolleWirken(0,z.id);
   f.p.fokus=f.fx.fokus;bool fest=f.RolleWirken(1,z.id);float starr=Max(z.starr,z.fessel);
   m.Fall(ok&&weg&&!leer&&fest&&starr>.7f,Rollenlehre.Name[(int)f.MeineRolle]+": unterbricht und bindet",f.Kunstvon(0).Name+" "+weg+", ohne Angriff abgelehnt "+!leer+", "+f.Kunstvon(1).Name+" "+starr.ToString("F1")+" s, langsamer "+z.verlangsamt.ToString("F1")+" s");
  }
  {
   var n=KpFertig(0,2);var f=n.f;var z=n.Gegner(2,7);z.hp=z.max=1e6f;z.alarm=6;f.RolleWirken(1,z.id);var ort=z.ort;RpT(f,180);bool still=Vector2.Distance(ort,z.ort)<.4f&&z.fessel>2;f.Treffer(z,1,0);RpT(f,1);bool frei=z.fessel==0;
   var b=n.Gegner(9,8);b.alarm=6;f.p.rollencd[1]=0;f.p.fokus=f.fx.fokus;bool boss=f.RolleWirken(1,b.id);b.gesang=b.ansage=1;f.p.rollencd[0]=0;f.p.fokus=f.fx.fokus;bool nein=f.RolleWirken(0,b.id);b.brechbar=true;b.gesang=1;bool ja=f.RolleWirken(0,b.id);
   m.Fall(still&&frei&&!boss&&!nein&&ja,"Fessel hält bis zum ersten Treffer, Bosse nur an markierten Stellen","3 s gehalten "+still+", Treffer löst "+frei+", Boss gefesselt "+boss+", unterbrochen ohne Marke "+nein+", mit Marke "+ja);
  }
  {
   var n=KpFertig(0,2);var f=n.f;RpGruppe(f,0,2,5);f.s.gruppeRuht=true;var z=n.Gegner(2,7,ruhig:true);z.alarm=6;RpT(f,2,()=>z.alarm=6);z.hass[0]=1000;z.hass[1]=600;RpT(f,1);int vor=z.opfer;bool ok=f.RolleWirken(2);RpT(f,1);m.Fall(vor==0&&ok&&z.opfer==1,"Zurücknehmen gibt den Gegner an den Tank ab","Ziel "+vor+" auf "+z.opfer);
  }
 }
 // Unterstützung (K1): Zahlen je Wirkung, Ablauf, kein Stapeln, Rollenplatz und alte Spielstände.
 static float RpMacht(Fahrt f,Wache z,int wer){
  float sum=0;for(int i=0;i<240;i++){z.hp=1e6f;if(wer==0)f.Treffer(z,1,0);else f.ProbeTreffer(wer,z);sum+=1e6f-z.hp;z.starr=9;}z.hp=1e6f;f.ausgabe.Clear();return sum/240;
 }
 static void RpStuetze(Kampfmessung m){
  {
   var n=KpFertig(2,2);var f=n.f;RpGruppe(f,0,2,5);f.s.gruppeRuht=true;var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;float ohne=RpMacht(f,z,3);
   n=KpFertig(2,3);f=n.f;RpGruppe(f,0,2,5);f.s.gruppeRuht=true;z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;float aura=RpMacht(f,z,3)/ohne;
   f.s.gruppe[2].ort+=new Vector2(13,0);float weg=RpMacht(f,z,3)/ohne;f.s.gruppe[2].ort-=new Vector2(13,0);
   m.Fall(Abs(aura-1.05f)<.03f&&Abs(weg-1)<.03f,"Bannerträger stärkt Gefährten in 12 m","im Umkreis ×"+aura.ToString("F3")+", 13 m weiter ×"+weg.ToString("F3"));
   bool ruf=f.RolleWirken(1);bool wieder=f.RolleWirken(1,0,true);float an=RpMacht(f,z,3)/ohne;z.alarm=6;f.p.kunst=-1;bool wund=f.RolleWirken(0,z.id);float beide=RpMacht(f,z,3)/ohne;
   for(int i=0;i<500;i++){z.starr=9;z.hp=1e6f;f.p.hp=f.fx.hp;f.Tick(Fahrt.Takt);}f.ausgabe.Clear();float aus=RpMacht(f,z,3)/ohne;
   m.Fall(ruf&&!wieder&&wund&&Abs(an-1.05f*1.1f)<.04f&&Abs(beide-1.05f*1.1f*1.08f)<.05f&&Abs(aus-1.05f)<.03f,"Bannerruf und Wunder Punkt wirken und laufen nach 8 s ab","Ruf ×"+an.ToString("F3")+", beides ×"+beide.ToString("F3")+", nach 8,3 s ×"+aus.ToString("F3"));
  }
  {
   var n=KpFertig(1,3);var f=n.f;RpGruppe(f,0,2,5);f.s.gruppeRuht=true;var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;z.alarm=6;var c=f.s.gruppe[1];
   float Verlust(){float v=0;for(int i=0;i<200;i++){c.hp=c.max;c.hueter=0;c.schild=0;f.ProbeLeiden(2,c.max*.2f,z);v+=c.max-c.hp;c.leid.Clear();}c.hp=c.max;f.ausgabe.Clear();return v/200;}
   float vor=Verlust();f.p.kunst=-1;bool marke=f.RolleWirken(0,z.id);float schwach=Verlust()/vor;f.p.kunst=-1;f.Anvisieren(2);bool rauch=f.RolleWirken(2);float beides=Verlust()/vor;
   m.Fall(marke&&rauch&&Abs(schwach-.9f)<.04f&&Abs(beides-.9f*.67f)<.04f,"Späher: Zielmarke schwächt den Gegner, Rauchschleier schützt","mit Marke ×"+schwach.ToString("F3")+", mit Schleier ×"+beides.ToString("F3"));
  }
  {
   var n=KpFertig(2,3);var f=n.f;f.GruppeFuellen();bool voll=f.GruppenLuecke()==""&&f.Anzahl(2)==3;KpHeim(f);bool wechsel=f.WeiseWaehlen(2)&&!f.RolleGewechselt;bool tank=f.WeiseWaehlen(1)&&f.RolleGewechselt;
   m.Fall(voll&&wechsel&&tank,"Unterstützung belegt einen Schadensplatz","Gruppe vollständig "+voll+", Wechsel zu Schaden ohne Nachfrage "+wechsel+", zu Tank mit Nachfrage "+tank);
  }
  {
   // Alter Stand: Heilung war 1 und wird Licht, Kontrolle war 2 und wird Frost; Belegungen kannten höchstens Weg 2.
   var f=KpFertig(0,1).f;string a=f.Lehrweg.Name;KpHeim(f);f.WeiseWaehlen(2);string b=f.Lehrweg.Name;int punkte=0;foreach(int x in f.s.AktiveTalentRaenge)punkte+=x;f.BelegungSpeichern(0,"Alt");f.s.belegungen[0].weisen=new[]{1,2};f.Lehre(1).schritt=7;f.Lehre(1).weise=9;
   var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));s.LehreBereinigen();int danach=0;foreach(int x in s.AktiveTalentRaenge)danach+=x;var w=s.belegungen.Count==1?s.belegungen[0].weisen:new int[0];
   m.Fall(a=="Licht"&&b=="Frost"&&punkte==danach&&punkte>0&&w.Length==Klassentafel.Anzahl&&w[0]==1&&w[1]==2&&s.klassenlehre.Find(e=>e.klasse=="bogen").weise==3,"Alte Wahl bleibt: Heilung ist Licht, Kontrolle ist Frost","Weg 1 "+a+", Weg 2 "+b+", Talentpunkte "+punkte+" auf "+danach+", kürzere Belegung übernommen "+(w.Length==3));
  }
 }
 static void RpRettung(Kampfmessung m){
  // Zwei Retter erreichen denselben Gefallenen im selben Takt.
  var n=KpFertig(0,1);var f=n.f;RpGruppe(f,3,5,4);var c=f.s.gruppe[1];var h=f.s.gruppe[0];c.hp=0;c.ort=f.p.ort+Vector2.left*2;h.ort=f.p.ort+Vector2.left*3;f.Anvisieren(2);int e0=f.erweckt;
  f.RolleWirken(3);h.kunst=3;h.gussziel=2;h.guss=Fahrt.RettungHeiler;h.gussdauer=h.guss;float fokus=0;int auf=0;for(int i=0;i<200;i++){float vor=c.hp;f.p.fokus=f.fx.fokus;fokus=h.fokus;f.Tick(Fahrt.Takt);if(vor<=0&&c.hp>0)auf++;f.ausgabe.Clear();}
  m.Fall(auf==1&&f.erweckt-e0==1&&c.hp>0&&(f.RollenPause(3)>0)!=(h.cd[3]>0||false)|f.erweckt-e0==1,"Zwei gleichzeitige Rettungen: ein Zustand, eine Buchung","aufgestanden "+auf+", gebucht "+(f.erweckt-e0)+", Pause Spielfigur "+f.RollenPause(3).ToString("F0")+", Gefährte "+h.cd[3].ToString("F0"));
 }
 static void RpGefallen(Kampfmessung m){
  var n=KpFertig(0,2);var f=n.f;RpGruppe(f,0,2,5,4);var z=n.Gegner(2,6);z.hp=z.max=1e6f;z.kraft*=.4f;z.alarm=6;RpT(f,30);int tode=f.s.tode;f.p.hp=1;f.p.hueter=0;f.p.schub=0;f.p.schild=0;f.Leiden(500,z);bool liegt=f.Liegend&&f.s.tode==tode;float vor=z.hp;
  int t=0;for(;t<3600&&f.p.angebot<=0;t++){z.alarm=6;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}bool weiter=z.hp<vor,angebot=f.p.angebot>0;bool ja=f.RettungAnnehmen(),doppelt=f.RettungAnnehmen();
  m.Fall(liegt&&weiter&&angebot&&ja&&!doppelt&&f.p.hp>0&&f.s.tode==tode,"Gefallene Spielfigur: Gruppe kämpft weiter, Heiler bietet Hilfe an","Angebot nach "+(t/60f).ToString("F1")+" s, Leben "+f.p.hp.ToString("F0")+", keine Niederlage gezählt "+(f.s.tode==tode));
  f.p.hueter=0;f.p.schild=0;f.p.hp=1;f.Leiden(500,z);f.Aufgeben();bool ende=!f.Liegend&&f.s.tode==tode+1;f.Zurueck();bool alle=f.s.gruppe.TrueForAll(c=>c.hp==c.max&&Vector2.Distance(c.ort,f.p.ort)<5);
  m.Fall(ende&&alle&&f.p.hp==f.fx.hp,"Aufgeben: eine Niederlage, alle stehen gesund in der Zuflucht","gezählt "+(f.s.tode-tode)+", Gruppe versammelt "+alle);
  n=KpFertig(0,2);f=n.f;RpGruppe(f,0,2);z=n.Gegner(2,6);z.hp=z.max=1e6f;z.alarm=6;RpT(f,5);f.p.hueter=0;f.p.hp=1;f.Leiden(500,z);bool lag=f.Liegend;foreach(var c in f.s.gruppe)c.hp=0;bool tod=false;for(int i=0;i<5;i++){f.Tick(Fahrt.Takt);tod|=f.ausgabe.Exists(a=>a.art=="death");f.ausgabe.Clear();}
  m.Fall(lag&&tod&&!f.Liegend,"Fällt der Letzte, ist der Kampf verloren","lag "+lag+", Niederlage "+tod);
  n=KpFertig(0,2);f=n.f;z=n.Gegner(2,6);f.p.hueter=0;f.p.hp=1;f.Leiden(500,z);m.Fall(!f.Liegend&&f.ausgabe.Exists(a=>a.art=="death"),"Allein gilt die bisherige Niederlage","sofort "+!f.Liegend);
 }
 static void RpWechsel(Kampfmessung m){
  var n=KpFertig(0,1);var f=n.f;KpHeim(f);bool voll=f.GruppeFuellen();string vor=f.Anzahl(0)+"/"+f.Anzahl(1)+"/"+f.Anzahl(2);
  f.WeiseWaehlen(2);bool gemerkt=f.RolleGewechselt&&f.Anzahl(1)==0;f.ausgabe.Clear();f.Tick(Fahrt.Takt);bool frage=f.ausgabe.Exists(a=>a.art=="menu"&&a.text=="gruppe");f.ausgabe.Clear();f.Tick(Fahrt.Takt);bool einmal=!f.ausgabe.Exists(a=>a.art=="menu");
  bool zurueck=f.RolleZuruecknehmen()&&f.MeineRolle==Rolle.Heiler&&!f.RolleGewechselt;f.WeiseWaehlen(2);bool neu=f.RolleBestaetigen()&&!f.RolleGewechselt&&f.GruppenLuecke()=="";
  m.Fall(voll&&vor=="1/1/3"&&gemerkt&&frage&&einmal&&zurueck&&neu,"Rollenwechsel wird bemerkt, gefragt, zurückgenommen oder mit Ersatz bestätigt","Gruppe "+vor+", Heilung fehlt bemerkt "+gemerkt+", Frage "+frage+", zurück "+zurueck+", Ersatz "+neu);
  f.k.gefahr=1;bool kampf=f.Einladen(7)||f.Entlassen(1)||f.RolleBestaetigen();f.k.gefahr=0;m.Fall(!kampf,"Im Kampf bleibt die Gruppe, wie sie ist","Änderung möglich "+kampf);
 }
 static void RpLaden(Kampfmessung m){
  var f=KpFertig(0,1).f;KpHeim(f);f.GruppeFuellen();f.s.gruppe[0].hp*=.5f;f.s.gruppe[2].hp=0;f.p.rollencd[3]=33;var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(s,0);var g=new Fahrt(0,0,2,6088227,s);
  bool gleich=g.s.gruppe.Count==4&&g.s.gruppe[2].hp<=0&&Abs(g.s.gruppe[0].hp-f.s.gruppe[0].hp)<1&&g.p.rollencd[3]>30&&g.s.zugesagt==1;RpT(g,60);
  m.Fall(gleich,"Gruppe, Leben, Zusage und Abklingzeit überstehen das Laden","Gefährten "+g.s.gruppe.Count+", Pause "+g.p.rollencd[3].ToString("F0"));
  s.gruppe.Add(null);s.gruppe.Add(new Gefaehrte{kennung=99});s.gruppe[0].hp=float.NaN;s.gruppe[1].kennung=s.gruppe[0].kennung;s.zugesagt=7;Spielstand.Teste(s,0);bool rein=s.gruppe.Count==3&&s.gruppe.TrueForAll(c=>c.hp>=0)&&s.zugesagt==-1;
  s.gruppe=null;Spielstand.Teste(s,0);var alt=new Fahrt(0,0,2,6088227,s);RpT(alt,60);m.Fall(rein&&s.gruppe.Count==0&&!alt.GruppeDa,"Beschädigte und alte Stände laden ohne Gruppe weiter","bereinigt "+rein+", alter Stand ohne Gruppe "+!alt.GruppeDa);
 }
 // Rückkehr nach einer Niederlage: erst Zuflucht, nach dem ersten Besuch Gasthaus, bei Feinden dort wieder Zuflucht.
 static void RpRueckkehr(Kampfmessung m){
  var f=KpFertig(0,1).f;KpHeim(f);var g=f.g;var platz=g.Nahe(g.zones[3].P,.44f,f.Offen,g.zones[3].P);f.s.siedlungen??=new List<Siedlung>();f.s.siedlungen.Add(new Siedlung{id=1,gebiet=g.id,name="Probe",x=platz.x,z=platz.y});var haus=new Siedlungsbau{id=77,art=6,x=platz.x,z=platz.y};var bauten=f.s.siedlungen[f.s.siedlungen.Count-1].bauten;bauten.Add(haus);
  f.s.wirtperson=new WirtPerson{gebiet=g.id,siedlung=1,bau=77,x=platz.x,z=platz.y,arbeitsX=platz.x,arbeitsZ=platz.y,status=4};
  Vector2 Fallen(){f.p.ort=g.altar.P;f.p.hueter=0;f.p.schild=0;f.p.hp=1;f.Leiden(9e5f,null);f.Erwachen();return f.p.ort;}
  bool fremd=Vector2.Distance(Fallen(),g.altar.P)<.5f;f.p.ort=platz;RpT(f,90);int splitter=f.s.splitter,teile=f.s.besitz.Count;var da=Fallen();string text=f.ErwachenText;bool gast=Vector2.Distance(da,platz)<4.6f&&g.Frei(da,.35f,f.Offen);bool frei=f.s.splitter==splitter&&f.s.besitz.Count==teile&&f.p.hp>=f.fx.hp;
  f.k.gegner.Add(f.Stelle(2,platz+new Vector2(1,0),3,false));bool gefahr=Vector2.Distance(Fallen(),g.altar.P)<.5f;f.k.gegner.Clear();bauten.Remove(haus);bool ruine=Vector2.Distance(Fallen(),g.altar.P)<.5f;bauten.Add(haus);bool wieder=Vector2.Distance(Fallen(),platz)<4.6f;f.p.hp=0;f.p.aufgegeben=true;var g2=new Fahrt(0,0,2,6088227,JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));bool geladen=Vector2.Distance(g2.p.ort,platz)<4.6f&&g2.p.hp>=g2.fx.hp;f.Erwachen();f.s.wirtperson=null;bool weg=Vector2.Distance(Fallen(),g.altar.P)<.5f;
  m.Fall(fremd&&gast&&frei&&gefahr&&ruine&&wieder&&geladen&&weg,"Niederlage: Gasthaus nach dem ersten Besuch, sonst Zuflucht, ohne Kosten","unbekannt Zuflucht "+fremd+", bekannt "+text+" "+gast+", nichts verloren "+frei+", Feinde dort: Zuflucht "+gefahr+", Haus zerstört: Zuflucht "+ruine+", wieder aufgebaut "+wieder+", gefallen geladen: Gasthaus "+geladen+", kein Gasthaus: Zuflucht "+weg);
  // Laden im Liegen: der Kampf geht weiter; nach dem Aufgeben bleibt die Niederlage eine Niederlage.
  var n=KpFertig(0,2);f=n.f;RpGruppe(f,0,2,5,4);var z=n.Gegner(2,6);z.hp=z.max=1e6f;z.kraft*=.2f;z.alarm=6;RpT(f,20);f.p.hueter=0;f.p.schild=0;f.p.hp=1;f.Leiden(9e5f,z);bool liegt=f.Liegend;int tode=f.s.tode;
  Fahrt Laden(Fahrt a){var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(a.s));Spielstand.Teste(s,0);return new Fahrt(0,0,2,6088227,s);}
  var h=Laden(f);bool ruft=h.p.hp>=h.fx.hp&&!h.Liegend&&Vector2.Distance(h.p.ort,h.g.altar.P)<.5f&&h.s.tode==tode+1&&h.s.gruppe.Count==4&&h.s.gruppe.TrueForAll(c=>c.hp>0)&&h.k.gegner.TrueForAll(q=>q.hp<=0||q.alarm<=0&&q.hp>=q.max);
  h=Laden(h);bool einmal=h.s.tode==tode+1&&h.p.hp>0;f.Aufgeben();h=Laden(f);bool verloren=h.s.tode==tode+1&&h.p.hp>=h.fx.hp;
  m.Fall(liegt&&ruft&&einmal&&verloren,"Laden im Liegen: die Glocke ruft, die Niederlage zählt genau einmal","lag "+liegt+", steht in der Zuflucht "+ruft+", erneut geladen "+einmal+", nach dem Aufgeben geladen "+verloren);
 }
 struct RpErgebnis {public bool sieg,verloren;public float zeit,rest;public string text;}
 // Dieselbe Begegnung für jede Besetzung: ein starker Anführer mit zwei Helfern.
 static RpErgebnis RpKampf(int klasse,int weise,string art,int saat){
  var n=KpFertig(klasse,weise);var f=n.f;f.s.gruppe.Clear();
  if(art=="stuetze")RpGruppe(f,0,4,5,8);else if(art=="ohneTank")RpGruppe(f,2,4,5,6);else if(art=="ohneHeiler")RpGruppe(f,0,4,5,6);else if(art!="allein")f.GruppeFuellen();
  if(art=="ohneTank"||art=="ohneHeiler")f.s.gruppe.RemoveAt(3);
  if(art=="ohneTank")RpGruppe(f,7);else if(art=="ohneHeiler")RpGruppe(f,7);
  foreach(var c in f.s.gruppe)c.los=(uint)(saat*7919+c.platz*131);
  var boss=n.Gegner(5,8,true);boss.los=(uint)saat*97;f.Gruppengegner(boss,25,ProbeWucht,2);
  for(int i=0;i<2;i++){var h=n.Gegner(i==0?0:1,9,richtung:i==0?.5f:-.5f);f.Gruppengegner(h,6,ProbeWucht);}
  rpSpur="";f.p.traenke=3;int t=0;for(;t<18000;t++){
   if(!f.k.gegner.Exists(q=>q.hp>0&&!q.verschont)||f.p.hp<=0&&!f.Liegend)break;
   foreach(var q in f.k.gegner)if(q.hp>0&&t<5){q.alarm=6;q.kennt=true;q.reizort=f.p.ort;}
   RpSpieler(f);
  }
  bool sieg=!f.k.gegner.Exists(q=>q.hp>0&&!q.verschont);var b=f.p.hp<=0&&f.LetzterKampf!=null?f.LetzterKampf:f.Bericht;int ge=0;for(int i=0;i<5;i++)ge+=b.gefallen[i];
  Log("Verlauf "+art+" "+saat+rpSpur);float rest=0;foreach(var q in f.k.gegner)rest+=q.hp;float voll=0;foreach(var q in f.k.gegner)voll+=q.max;
  return new RpErgebnis{sieg=sieg,verloren=f.p.hp<=0&&!f.Liegend,text=(saat==11?"Kraft "+boss.kraft+", Leben "+f.fx.hp+", Schutz "+f.fx.schutz+", Schlagkraft "+f.fx.kraft+": ":"")+(sieg?"Sieg":"Niederlage")+" nach "+(t/60)+" s, Gefallene "+ge+", Gegnerleben "+RoundToInt(100*rest/voll)+" %, Schaden "+RpReihe(b.getan)+(t<18000?"":" STILLSTAND "+string.Join("; ",f.k.gegner.FindAll(q=>q.hp>0).ConvertAll(q=>q.name+" Alarm "+q.alarm.ToString("F1")+" Ziel "+q.opfer+" Abstand "+Vector2.Distance(q.ort,f.p.ort).ToString("F1")+" heim "+Vector2.Distance(q.ort,q.heim).ToString("F1")+" Sicht "+f.Sicht(f.p.ort,q.ort)+" ergeben "+q.ergeben+" Fessel "+q.fessel.ToString("F1")))+" Fokus "+f.p.fokus.ToString("F0"))+", Heilung "+RpReihe(b.geheilt)+", erlitten "+RpReihe(b.erlitten)};
 }
 const float ProbeWucht=7;
 static string RpReihe(float[] a){string t="";foreach(float x in a)t+=(t==""?"":"/")+RoundToInt(x);return t;}
 // Eine mäßig aufmerksame Spielfigur: läuft aus Warnflächen, nutzt die Künste ihrer Rolle und greift an.
 static void RpSpieler(Fahrt f){
  var p=f.p;if(p.hp<=0){if(p.angebot>0)f.RettungAnnehmen();f.Tick(Fahrt.Takt);RpMerken(f);return;}
  Wache z=null;float d=99;bool tank=f.MeineRolle==Rolle.Tank,nah=f.s.stil==2;
  foreach(var q in f.k.gegner)if(q.hp>0&&!q.ergeben&&!q.verschont&&q.fessel<=0){float l=Vector2.Distance(q.ort,p.ort)-(tank&&q.opfer!=0?6:0);if(l<d){d=l;z=q;}}
  if(z==null){f.Tick(Fahrt.Takt);RpMerken(f);return;}
  d=Vector2.Distance(z.ort,p.ort);bool Trifft(Vector2 o)=>f.k.zeichen.Exists(c=>c.Trifft(o,.35f)&&c.dauer-c.zeit<.8f&&!(tank&&c.form=="arc"))||f.k.reste.Exists(c=>c.Trifft(o,.3f));
  var zu=(z.ort-p.ort).normalized;var lauf=Vector2.zero;bool sicht=f.Sicht(p.ort,z.ort);
  if(Trifft(p.ort)){float best=99;for(int j=1;j<=3;j++)for(int i=0;i<12;i++){var v=Fahrt.Richtung(i*PI/6);var o=p.ort+v*(j*1.2f);if(!Trifft(o)&&f.g.Frei(o,.35f,f.Offen)&&j<best){best=j;lauf=v;}}if(f.k.zeichen.Exists(c=>c.Trifft(p.ort,.2f)&&c.dauer-c.zeit<.22f&&!(tank&&c.form=="arc")))f.Wirke(6,null,lauf.sqrMagnitude>0?lauf:-zu,true);}
  else if(nah){if(d>z.r+1.6f)lauf=zu;}else if(d>10||!sicht)lauf=zu;else if(d<4)lauf=-zu;
  if(p.hp<f.fx.hp*.4f)f.Trank();if(p.hp<f.fx.hp*.75f)f.Wirke(4,null,null,true);
  if(p.rettet<0)switch(f.MeineRolle){
   case Rolle.Tank:int los=f.k.gegner.FindAll(q=>q.hp>0&&q.alarm>0&&q.opfer!=0).Count;if(los>1&&f.RollenPause(1)<=0)f.RolleWirken(1,0,true);else if(los>0){var q=f.k.gegner.Find(x=>x.hp>0&&x.opfer!=0);f.RolleWirken(0,q.id,true);}break;
   case Rolle.Heiler:
    int arm=0;float l=1;for(int i=0;i<=f.s.gruppe.Count;i++){if(!f.Lebt(i)){if(f.RollenPause(3)<=0&&p.fokus>=35){f.Anvisieren(i);if(Vector2.Distance(p.ort,f.Ortvon(i))>10)lauf=(f.Ortvon(i)-p.ort).normalized;else f.RolleWirken(3,0,true);}}else if(f.Lebenvon(i)<l){l=f.Lebenvon(i);arm=i;}}
    if(p.rettet<0){for(int i=0;i<=f.s.gruppe.Count;i++)if(f.Zustaende(i)?.Count>0&&l>.4f){f.Anvisieren(i);f.RolleWirken(2,0,true);}if(l<.8f){f.Anvisieren(arm);if(l<.5f)f.RolleWirken(1,0,true);f.RolleWirken(0,0,true);}}
    break;
   case Rolle.Stuetze:f.RolleWirken(1,0,true);if(z.opfer!=0||!f.GruppeDa)f.RolleWirken(0,z.id,true);
    for(int i=0;i<=f.s.gruppe.Count;i++)if(f.Lebt(i)&&f.Lebenvon(i)<.55f&&f.RollenPause(2)<=0){f.Anvisieren(i);if(f.RolleWirken(2,0,true))break;}break;
   default:foreach(var q in f.k.gegner)if(q.hp>0&&q.gesang>.1f&&(q.elite||q.brechbar))f.RolleWirken(0,q.id,true);if(z.opfer==0&&f.GruppeDa)f.RolleWirken(2,0,true);break;
  }
  bool heilt=f.MeineRolle==Rolle.Heiler&&p.fokus<55,still=p.rettet>0;if(still)lauf=Vector2.zero;
  if(!heilt&&!still&&sicht&&d<9&&(nah?d<3.4f:true)){f.Wirke(3,z.ort,null,true,z.id);if(d<3.4f)f.Wirke(2,z.ort,null,true,z.id);if(d<5)f.Wirke(5,z.ort,null,true,z.id);}
  f.Tick(Fahrt.Takt,lauf,false,!still&&sicht&&d<(nah?z.r+2:11),false,z.ort,z.id);RpMerken(f);
 }
 // Ablauf eines Kampfes in Stichworten, damit ein Ausgang erklärbar ist.
 static string rpSpur="";
 static void RpMerken(Fahrt f){
  foreach(var a in f.ausgabe){
   string t=a.art=="gefaehrteFaellt"?f.Namevon(a.id)+" fällt":a.art=="gefallen"?"Spielfigur fällt":a.art=="erweckt"?"wieder auf: "+f.Namevon(a.id):a.art=="death"?"verloren":a.art=="bossCast"&&a.text!=null&&a.text.StartsWith("Urteil")?"Urteil":a.art=="wave"&&a.c==0xff7d5c?"Urteil trifft":null;
   if(t!=null)rpSpur+=" "+f.k.zeit.ToString("F0")+":"+t+"("+string.Join("/",System.Linq.Enumerable.Select(new[]{0,1,2,3,4},i=>f.Mitglied(i)==null&&i>0?"-":RoundToInt(100*f.Lebenvon(i))+""))+")";
  }
  f.ausgabe.Clear();
 }
 void RpNah(string name,Vector2 q,Vector3 von,float hoch=1){
  var kam=new GameObject("Rollenkamera").AddComponent<Camera>();kam.CopyFrom(cam);kam.enabled=false;kam.fieldOfView=34;var rt=new RenderTexture(1200,760,24);kam.targetTexture=rt;
  var ziel=fahrt.g.Szene(q);kam.transform.position=ziel+von;kam.transform.LookAt(ziel+Vector3.up*hoch);kam.Render();
  var b=new Texture2D(1200,760,TextureFormat.RGB24,false);RenderTexture.active=rt;b.ReadPixels(new Rect(0,0,1200,760),0,0);RenderTexture.active=null;b.Apply();System.IO.File.WriteAllBytes(System.IO.Path.Combine(report,name+".png"),b.EncodeToPNG());Destroy(b);Destroy(kam.gameObject);rt.Release();
 }
 IEnumerator RpBilder(Kampfmessung m){
  var n=KpFertig(0,1,9);var f=n.f;Einschiffen(f);yield return null;KpHeim(f);f.GruppeFuellen();
  for(int i=0;i<40;i++){Bildgang(Fahrt.Takt);if(i%5==0)yield return null;}
  Fenster("gruppe");for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("Gruppenfenster",1440,900);
  f.WeiseWaehlen(2);for(int i=0;i<4;i++){Bildgang();yield return null;}Foto("Rollenwechsel",1440,900);f.RolleZuruecknehmen();Fenster("");
  n=new Kampfmessung(f);n.Frisch(0);f.GruppeSammeln(true);for(int i=0;i<60;i++){Bildgang(Fahrt.Takt);if(i%6==0)yield return null;}
  RpNah("GruppeNah",f.p.ort,new Vector3(2.6f,2.1f,5.4f));RpNah("GruppeHinten",f.p.ort,new Vector3(-2.6f,2.1f,-6f));
  var boss=n.Gegner(5,8,true);f.Gruppengegner(boss,30,2.4f,2);for(int i=0;i<2;i++){var h=n.Gegner(i==0?0:1,9,richtung:i==0?.5f:-.5f);f.Gruppengegner(h,30,2.4f);}
  foreach(var q in f.k.gegner){q.alarm=6;q.kennt=true;q.reizort=f.p.ort;}int bild=0;
  for(int i=0;i<1100;i++){
   f.p.hp=Max(f.p.hp,f.fx.hp*.5f);Bildgang(Fahrt.Takt);if(i%8==0)yield return null;
   if(i==120||i==240||i==420||i==700){Foto("Gruppenkampf"+ ++bild,1440,900);RpNah("Gruppenkampf"+bild+"Nah",f.s.gruppe[0].ort,new Vector3(4.2f,2.6f,4.2f));}
  }
  var c=f.s.gruppe[3];c.hp=0;f.s.gruppe[0].hp=Max(1,f.s.gruppe[0].hp);for(int i=0;i<50;i++){Bildgang(Fahrt.Takt);if(i%8==0)yield return null;}
  RpNah("GefaehrteGefallen",c.ort,new Vector3(2.6f,2.4f,3f),.3f);
  f.p.hueter=0;f.p.schild=0;f.p.schub=0;f.p.hp=1;f.Leiden(900,boss);bool liegt=f.Liegend;for(int i=0;i<60;i++){Bildgang(Fahrt.Takt);if(i%8==0)yield return null;}
  Foto("Gefallen",1440,900);RpNah("SpielfigurLiegt",f.p.ort,new Vector3(2.6f,2.4f,3f),.3f);bool offen=fenster=="";
  f.p.angebot=.45f;f.p.angebotzeit=20;f.p.angebotvon=2;Bildgang();yield return null;Foto("Hilfsangebot",1440,900);bool auf=f.RettungAnnehmen();for(int i=0;i<90;i++){Bildgang(Fahrt.Takt);if(i%8==0)yield return null;}
  RpNah("WiederAufgestanden",f.p.ort,new Vector3(2.6f,2.1f,4f));
  m.Fall(liegt&&offen&&auf&&f.NetzbildAnzahl==4&&f.NetzbildEchte==4,"Vier Gefährten sind als ganze Figuren sichtbar","Figuren "+f.NetzbildAnzahl+", voll ausgestattet "+f.NetzbildEchte+", Kampf läuft liegend weiter "+offen);
 }
}
public partial class Fahrt {
 // Prüfzugang zum gemeinsamen Schadensweg eines Gruppenplatzes.
 internal void GruppeSchaden(int wer,float kraft,Wache m)=>LeidenAn(wer,kraft,m);
}
}
