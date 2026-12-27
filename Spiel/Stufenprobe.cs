using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
namespace Aschflut {
// --stufenprobe: Stufentempo (O60) ohne Bild. Tabelle, Quellen der Erfahrung, Umrechnung alter Stände, Wiederkehr der Gegner.
public partial class Ablauf {
 IEnumerator Stufenprobe(){
  int n=0,fehler=0;
  void Fall(bool ok,string was,string wert=""){n++;if(!ok)fehler++;Log("Stufenprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+was+(wert==""?"":" | "+wert));}
  Fahrt Neu(int stufe=1,bool leer=true){var x=new Fahrt(0,0,2,6088227);x.s.level=stufe;if(leer)x.k.gegner.Clear();x.p.ort=x.g.altar.P;x.k.gefahr=0;x.Werte(true);x.ausgabe.Clear();return x;}
  int Gesamt(Fahrt x){int e=x.s.xp;for(int i=1;i<x.s.level;i++)e+=Stufentempo.Grenze(i);return e;}
  int Zuwachs(Fahrt x,Action tat){int vor=Gesamt(x);tat();return Gesamt(x)-vor;}

  // 1 Tabelle
  int summe=0;bool steigt=true;for(int i=0;i<19;i++){summe+=Stufentempo.Bedarf[i];steigt&=i==0||Stufentempo.Bedarf[i]>Stufentempo.Bedarf[i-1];}
  Fall(Stufentempo.Bedarf.Length==19&&steigt&&summe==152800,"Tabelle: 19 steigende Werte",summe+" EP");
  var a=Neu();a.Punkte(summe-1);Fall(a.s.level==19,"Einen Punkt vor dem Ende noch Stufe 19");a.Punkte(1);Fall(a.s.level==20&&a.s.xp==0,"Mit der ganzen Summe Stufe 20");
  a.Erfahrung(500);Fall(a.s.xp==0&&a.s.level==20,"Auf Höchststufe kommt nichts mehr dazu");

  // 2 Jede Stufe bringt etwas: Leben, Kraft und ein Runenpunkt, dazu ab Stufe 3 jede zweite ein Talentpunkt
  bool spuerbar=true;for(int st=2;st<=20;st++){var v=Neu(st-1);var x=Neu(st);spuerbar&=x.fx.hp>v.fx.hp&&x.fx.kraft>v.fx.kraft&&x.s.Punkte==v.s.Punkte+1;}
  Fall(spuerbar,"Jeder Aufstieg gibt Leben, Kraft und einen Runenpunkt");

  // 3 Quellen
  int Sieg(int k,bool elite,int spieler,int gegner){var x=Neu(spieler);var m=x.Stelle(k,x.g.altar.P+new Vector2(2,0),0,elite);m.stufe=gegner;return Zuwachs(x,()=>x.Treffer(m,9999999,0xffd385));}
  Fall(Sieg(0,false,5,5)==32&&Sieg(2,false,5,5)==52&&Sieg(0,true,5,5)==102&&Sieg(9,false,5,5)==155,"Gegner gleicher Stufe: 32, 52, 102, 155");
  int tief=Sieg(0,false,15,1),hoch=Sieg(0,false,5,12);Fall(tief==6&&hoch==42,"Schwache lohnen kaum, Stärkere höchstens 30 % mehr",tief+" und "+hoch);
  var f=Neu();int id=f.BerufVorgangReservieren();f.s.spielzeit=100;
  int e1=Zuwachs(f,()=>f.BerufLernenEinmal("held","schmied",10,id)),e2=Zuwachs(f,()=>f.BerufLernenEinmal("held","schmied",10,id));
  Fall(e1==75&&e2==0,"Berufsarbeit 75, derselbe Vorgang nie zweimal",e1+" und "+e2);
  f.s.spielzeit+=12;int id2=f.BerufVorgangReservieren(),e3=Zuwachs(f,()=>f.BerufLernenEinmal("held","schmied",10,id2));
  int id3=f.BerufVorgangReservieren(),e4=Zuwachs(f,()=>f.BerufLernenEinmal("dorf.handwerker","schmied",10,id3));
  Fall(e3==15&&e4==0,"Kurze Handgriffe anteilig, Dorfleute bringen dir nichts",e3+" und "+e4);
  int h1=Zuwachs(f,()=>f.AuftragEP()),h2=Zuwachs(f,()=>f.AuftragEP(true)),h3=Zuwachs(f,()=>f.VerliesEP(true)),h4=Zuwachs(f,()=>f.VerliesEP(false));
  Fall(h1==550&&h2==1100&&h3==1100&&h4==150,"Auftrag, Hauptauftrag, Verlies",h1+"/"+h2+"/"+h3+"/"+h4);
  var fu=Neu();fu.k.gegner.Clear();fu.k.gefahr=0;int fo=-1;for(int i=0;i<Fundort.Liste.Length&&fo<0;i++){fu.p.ort=fu.FundortPlatz(i);if(fu.FundortNah()==i)fo=i;}
  int u1=Zuwachs(fu,()=>fu.FundortUntersuchen()),u2=Zuwachs(fu,()=>fu.FundortUntersuchen());
  Fall(fo>=0&&u1==Stufentempo.Fundort&&u2==0,"Fundort 75, nur beim ersten Mal",fo+": "+u1+" und "+u2);
  // Orte über den echten Takt: hingehen, wegfahren, neue Flut, wiederkommen
  var o=Neu();int zone=-1;for(int i=1;i<o.g.zones.Length&&zone<0;i++)if(!o.k.gesehen[i]&&o.g.Frei(o.g.zones[i].P,.4f,o.Offen)&&o.g.Bezirk(o.g.zones[i].P)==i)zone=i;
  int Hin(){return Zuwachs(o,()=>{o.p.ort=o.g.zones[zone].P;for(int i=0;i<3;i++)o.Tick(Fahrt.Takt);o.p.ort=o.g.altar.P;for(int i=0;i<3;i++)o.Tick(Fahrt.Takt);});}
  int o1=Hin();o.k.gesehen[zone]=false;int o2=Hin();Fall(zone>0&&o1==150&&o2==0,"Neuer Ort 150, je Ort nur einmal","Bezirk "+zone+": "+o1+" und "+o2);
  yield return null;

  // 4 Alte Stände: jede Stufe, leerer, halber und fast voller Balken
  bool stufeBleibt=true,anteil=true,einmal=true;string schlecht="";
  // Alle 60 Lagen über die Umrechnung selbst, drei davon über den ganzen Ladeweg; jede Fahrt baut die Welt neu auf.
  var alt=Neu();for(int st=1;st<=20;st++)foreach(int teil in new[]{0,50,99}){
   bool ganz=teil==50&&(st==1||st==11||st==20);Chronik Lade(string t){var c=JsonUtility.FromJson<Chronik>(t);if(ganz)c=new Fahrt(0,0,2,6088227,c).s;else Stufentempo.Anpassen(c);return c;}
   alt.s.level=st;alt.s.xp=st==20?0:Stufentempo.AltGrenze(st)*teil/100;int xpAlt=alt.s.xp;
   string roh=Regex.Replace(JsonUtility.ToJson(alt.s),"\"(stufenplan|arbeitZuletzt)\":[-0-9.eE]+,?","");roh=Regex.Replace(roh,"\"entdeckt\":\\[[^\\]]*\\],?","").Replace(",}","}");
   var g=Lade(roh);
   bool s1=!roh.Contains("stufenplan")&&g.level==st&&g.besitz.Count==alt.s.besitz.Count&&g.Punkte==alt.s.Punkte,s2=st==20?g.xp==0:Mathf.Abs(g.xp/(float)g.Grenze-xpAlt/(float)Stufentempo.AltGrenze(st))<.002f&&g.xp<g.Grenze;
   int xp=g.xp;var h=Lade(JsonUtility.ToJson(g));bool s3=h.xp==xp&&h.level==st;
   stufeBleibt&=s1;anteil&=s2;einmal&=s3;if(!(s1&&s2&&s3)&&schlecht=="")schlecht="Stufe "+st+", "+teil+" %: "+xpAlt+" wird "+xp;
  }
  Fall(stufeBleibt,"Alte Stände behalten Stufe, Punkte und Besitz",schlecht);Fall(anteil,"Der Balken behält seinen Anteil",schlecht);Fall(einmal,"Zweites Laden rechnet nicht noch einmal um",schlecht);
  yield return null;

  // 5 Wiederkehr über den echten Takt
  var w1=Neu(6,false);var gegner=w1.k.gegner.Find(m=>m.Boss<0&&!m.elite&&!m.ruf&&(m.heim-w1.g.altar.P).magnitude>60);var elite=w1.k.gegner.Find(m=>m.Boss<0&&m.elite&&(m.heim-w1.g.altar.P).magnitude>60);var boss=w1.k.gegner.Find(m=>m.Boss==0);
  var nah=w1.Stelle(0,w1.g.altar.P+new Vector2(6,0),0);nah.hp=0;float max=gegner.max;w1.p.hueter=9999;
  gegner.hp=elite.hp=boss.hp=0;gegner.gebucht=true;
  void Weiter(float zeit){foreach(var m in w1.k.gegner)if(m.hp<=0)m.tot+=zeit;for(int i=0;i<330;i++){w1.p.ort=w1.g.altar.P;w1.k.gefahr=0;w1.Tick(Fahrt.Takt);w1.ausgabe.Clear();}}
  Weiter(300);Fall(gegner.hp<=0,"Nach fünf Minuten bleibt der Gegner tot");
  Weiter(320);Fall(gegner.hp>0&&gegner.stufe==6&&Mathf.Abs(gegner.max/max-1.84f)<.02f&&!gegner.gebucht,"Nach zehn Minuten ist er auf Spielerstufe zurück","Stufe "+gegner.stufe+", Leben "+max+" zu "+gegner.max);
  Fall(nah.hp<=0&&elite.hp<=0,"In der Nähe kehrt niemand zurück, Eliten brauchen länger");
  Weiter(1300);Fall(elite.hp>0&&boss.hp<=0,"Elite nach einer halben Stunde, Boss nie");
  var ids=new HashSet<int>();bool eindeutig=true;foreach(var m in w1.k.gegner)eindeutig&=ids.Add(m.id);
  bool lief=true;string warum="";try{Spielstand.Teste(JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(w1.s)),0);}catch(Exception e){lief=false;warum=e.Message;}
  Fall(eindeutig&&lief,"Stand nach der Wiederkehr gültig",warum);
  yield return null;
  Log("Stufenprobe | Ergebnis | "+(n-fehler)+"/"+n);Application.Quit(fehler==0?0:2);
 }
}
}
