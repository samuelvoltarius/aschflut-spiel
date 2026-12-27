using System;
using System.Collections;
using UnityEngine;
using Z=Aschflut.Haltbarkeitszahlen;
namespace Aschflut {
// --haltbarkeitsprobe: Regeln der Haltbarkeit (O139) ohne Bild. Jeder Fall schreibt eine Zeile, am Ende steht das Ergebnis.
public partial class Ablauf {
 IEnumerator Haltbarkeitsprobe(){
  int n=0,fehler=0;
  void Fall(bool ok,string was,string wert=""){n++;if(!ok)fehler++;Log("Haltbarkeitsprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+was+(wert==""?"":" | "+wert));}
  Fahrt Neu(int stil,bool duell=false){var x=new Fahrt(0,0,2,6088227,duell:duell);x.s.stil=stil;x.k.gegner.Clear();x.k.gefahr=0;x.Werte(true);x.p.hp=x.fx.hp;x.ausgabe.Clear();return x;}
  Fund Gib(Fahrt x,int slot,int rang,int stufe){var a=x.Wuerfle(slot,rang,-1,-1,stufe);a.rollenMaske=0;x.s.besitz.Add(a);x.Trage(a);return a;}
  void Hieb(Fahrt x,float anteil,float hoehe){x.p.hueter=0;x.p.schub=0;x.p.schild=0;x.p.hp=x.fx.hp;x.Leiden(x.fx.hp*anteil,null,"probe",null,hoehe);x.ausgabe.Clear();}
  float Summe(Fahrt x){float v=0;for(int i=0;i<3;i++)v+=x.s.Getragen(i)?.verschleiss??0;return v;}

  // 1 Rüstung
  var f=Neu(0);var s=f.s;s.level=10;for(int i=0;i<3;i++)Gib(f,i,3,10);f.Werte(true);
  Fall(s.Getragen(0).Tausendstel==1000&&f.Waffe!=null&&f.Waffe.Tausendstel==1000&&f.WaffenFaktor==1,"Neue Stücke und Waffe sind heil");
  for(int i=0;i<8;i++)Hieb(f,.2f,1.2f);
  Fall(s.Getragen(0).verschleiss>0&&s.Getragen(1).verschleiss>0&&s.Getragen(2).verschleiss>0&&s.Getragen(0).verschleiss>2*s.Getragen(1).verschleiss,"Treffer nutzen alle drei Stücke ab, das Gewand am meisten","Verlust "+(1000*Summe(f)).ToString("F2")+" Tausendstel");
  float vor=s.Getragen(2).verschleiss;Hieb(f,.2f,.2f);Hieb(f,.2f,.2f);Fall(s.Getragen(2).verschleiss>vor+1.25f*.2f*Z.JeLeben/1000f,"Tiefe Treffer nutzen die Stiefel ab");
  vor=Summe(f);f.p.hueter=0;f.p.hp=f.fx.hp;f.p.schild=99999;f.Leiden(20,null);Fall(Summe(f)==vor,"Ein ganz abgefangener Schlag schont die Rüstung");f.p.schild=0;
  vor=Summe(f);for(int i=0;i<600;i++){f.k.gefahr=0;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}Fall(Summe(f)==vor,"Zeit allein kostet nichts");
  var a=s.Getragen(0);int voll=f.fx.hp,ereignis=0;f.ZustandEreignis=e=>{if(e.stueck==a&&e.waffe==null&&e.was==a)ereignis++;};
  f.Abnutzen(a,a.Zustand-.35f,"treffer");Fall(f.fx.hp==voll&&a.Zustandsanteil==1&&ereignis==1,"Bis 0,3 volle Werte, ein Ereignis je Änderung","Zustand "+a.Zustand.ToString("F3"));
  f.Abnutzen(a,.2f,"treffer");int halb=0,ganz=0;for(int i=0;i<a.basis.Length;i++){halb+=a.WertJetzt(i);ganz+=a.Wert(i);}Fall(halb<ganz&&halb>0,"Darunter fallen die Werte",halb+" von "+ganz);
  f.Abnutzen(a,1,"treffer");int null0=0;for(int i=0;i<a.basis.Length;i++)null0+=a.WertJetzt(i);
  Fall(a.Unbrauchbar&&null0==0&&s.Getragen(0)==a&&s.Finde(a.id)==a,"Bei 0 zählt nichts, das Stück bleibt getragen");
  Fall(f.BehelfMoeglich(a)&&f.BehelfFlicken(a)&&a.Tausendstel==200&&!f.BehelfMoeglich(a),"Notbehelf umsonst bis 0,2","Zustand "+a.Tausendstel);
  f.k.gefahr=3;a.verschleiss=1;Fall(!f.BehelfMoeglich(a),"Kein Notbehelf im Kampf");f.k.gefahr=0;
  var preis=f.FlickpreisVon(a);Fall(preis.lohn>0&&preis.menge>0&&preis.beruf!=null&&preis.ware!=null,"Preis eines zerschlissenen Stücks",preis.lohn+" Münzen, "+preis.menge+" "+preis.ware+", "+preis.beruf);
  int naht=a.flicken;Fall(f.Flicken(a,.5f)&&a.Tausendstel==500&&f.Flicken(a,1)&&a.Tausendstel==1000&&a.flicken==naht+2&&!f.Flicken(a,1),"Flicken nach Güte, Nähte gezählt, Heiles nicht");
  Fall(!f.Flicken(new Fund{slot=0,verschleiss=.5f,arten=new int[0],basis=new int[0]},1),"Fremdes Stück wird nicht geflickt");
  vor=Summe(f);float wv=f.Waffe.verschleiss;f.p.hueter=0;f.p.hp=1;f.Leiden(9999,null);for(int i=0;i<1800&&s.tode==0;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();}
  Fall(Mathf.Abs(Summe(f)-vor-3*Z.JeNiederlage/1000f)<(Z.JeLeben+1)/1000f&&f.Waffe.verschleiss==wv,"Niederlage kostet je Stück "+Z.JeNiederlage+" Tausendstel, die Waffe nichts","Verlust "+(1000*(Summe(f)-vor)).ToString("F1")+", Tode "+s.tode);

  double Fuenf(int weg,out Rolle rolle){var x=KpFertig(2,weg).f;for(int i=0;i<3;i++)Gib(x,i,0,1);x.Werte(true);rolle=x.Lehrweg.Rolle;double v=Haltbarkeit.Bilanz[0];for(int i=0;i<5;i++)Hieb(x,.2f,1.2f);return Haltbarkeit.Bilanz[0]-v;}
  double tank=0,sonst=0;for(int i=1;i<=3;i++){double v=Fuenf(i,out var rolle);if(rolle==Rolle.Tank)tank=v;else sonst=v;}
  Fall(tank>0&&Math.Abs(sonst/tank-2)<.15,"Tank verliert je gleich schwerem Treffer die Hälfte",tank.ToString("F2")+" gegen "+sonst.ToString("F2"));

  // 2 Waffen: gleich viel je Kampfminute, egal wie schnell oder wie breit
  float Minute(int stil,float takt,int ziele){var x=Neu(stil);var g=new Wache[ziele];for(int i=0;i<ziele;i++){g[i]=x.Stelle(9,x.p.ort+new Vector2(2+i,0),0);g[i].hp=g[i].max=1e9f;}
   for(float t=0;t<60;t+=takt){x.s.spielzeit+=takt;foreach(var m in g)x.Treffer(m,1,0);x.ausgabe.Clear();}return 1000*x.Waffe.verschleiss;}
  float schnell=Minute(2,.35f,1),mittel=Minute(1,.8f,1),langsam=Minute(0,1.6f,1),breit=Minute(0,1.6f,4);
  Fall(Mathf.Abs(schnell-4)<.3f&&Mathf.Abs(mittel-4)<.3f&&Mathf.Abs(langsam-4)<.3f&&Mathf.Abs(breit-langsam)<.001f,"Eine Kampfminute kostet jede Waffe etwa 4 Tausendstel",schnell.ToString("F2")+" / "+mittel.ToString("F2")+" / "+langsam.ToString("F2")+", Fläche "+breit.ToString("F2"));
  var w=Neu(2);w.s.spielzeit+=60;w.p.hueter=0;w.p.schild=99999;w.Leiden(20,null);Fall(w.Waffe.verschleiss>0,"Ein abgewehrter Schlag kostet Waffe und Schild");
  var ziel=w.Stelle(9,w.p.ort+new Vector2(2,0),0);double Schnitt(){double v=0;for(int i=0;i<400;i++){ziel.hp=ziel.max=1e6f;w.Treffer(ziel,1,0);v+=1e6f-ziel.hp;w.ausgabe.Clear();}return v/400;}
  w.Waffe.verschleiss=0;double heil=Schnitt();w.Waffe.verschleiss=1;double leer=Schnitt();Fall(Math.Abs(leer/heil-.7)<.05,"Zerschlissene Waffe macht etwa 70 % Schaden",(100*leer/heil).ToString("F0")+" %");
  Fall(f.Waffe.Machart==Machart.Holz&&w.Waffe.Machart==Machart.Metall&&w.FlickpreisVon(w.Waffe).beruf=="schmied","Machart: Stab Holz, Schwert Metall, beides beim Schmied");
  f.Waffe.verschleiss=1;var holz=f.FlickpreisVon(f.Waffe);Fall(holz.ware=="holz"&&holz.menge==1&&holz.zweitware=="sehne"&&holz.zweitmenge==1&&w.FlickpreisVon(w.Waffe).zweitware==null,"Holzwaffe braucht Holz und Sehne, Metall nur Eisen");
  Fall(w.Flicken(w.Waffe,1)&&w.WaffenFaktor==1,"Waffe flicken");

  // 3 Duell
  var d=Neu(2,true);d.s.spielzeit+=60;float dv=Summe(d);var dz=d.Stelle(9,d.p.ort+new Vector2(2,0),0);d.Treffer(dz,1,0);Hieb(d,.2f,1.2f);Fall(Summe(d)==dv&&d.Waffe.verschleiss==0,"Im Duell nutzt nichts ab");

  // 4 Speichern: Zustand bleibt, alte Stände ohne die Felder sind heil, Unsinn verwirft nur den Eintrag
  w.s.Getragen(0).verschleiss=.4f;w.s.Getragen(0).flicken=2;w.Waffe.verschleiss=.6f;string json=JsonUtility.ToJson(w.s);
  var kopie=JsonUtility.FromJson<Chronik>(json);Spielstand.Teste(kopie,0);
  Fall(kopie.Getragen(0).verschleiss==.4f&&kopie.Getragen(0).flicken==2&&kopie.waffen.Count==1&&kopie.waffen[0].verschleiss==.6f,"Zustand steht im Spielstand");
  string altjson=System.Text.RegularExpressions.Regex.Replace(json,",\"(verschleiss|flicken)\":[-0-9.eE]+|,?\"waffen\":\\[[^\\]]*\\]","");
  bool weg=!altjson.Contains("verschleiss")&&!altjson.Contains("waffen\":[");var alt=JsonUtility.FromJson<Chronik>(altjson);Spielstand.Teste(alt,0);
  Fall(weg&&alt.besitz.TrueForAll(x=>x.Tausendstel==1000)&&alt.waffen!=null&&alt.waffen.Count==0,"Alter Stand ohne Zustand lädt und ist heil");
  kopie.waffen.Add(new Waffenstand{kennung="gibtsnicht"});kopie.waffen.Add(null);kopie.waffen[0].verschleiss=float.NaN;Fahrt.WaffenPruefen(kopie);
  Fall(kopie.waffen.Count==1&&kopie.waffen[0].verschleiss==0,"Kaputte Waffeneinträge kosten nie den Spielstand");
  Log("Haltbarkeitsprobe | Ergebnis | "+(n-fehler)+"/"+n);yield return null;Application.Quit(fehler==0?0:2);
 }
}
}
