using System;
using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
namespace Aschflut {
// --fortschrittprobe: Regeln der Ausrüstungsspirale ohne Bild. Jeder Fall schreibt eine Zeile, am Ende steht das Ergebnis.
public partial class Ablauf {
 IEnumerator Fortschrittprobe(){
  int n=0,fehler=0;
  void Fall(bool ok,string was,string wert=""){n++;if(!ok)fehler++;Log("Fortschrittprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+was+(wert==""?"":" | "+wert));}
  Fahrt Neu(int stufe){var x=new Fahrt(0,0,2,6088227);x.s.level=stufe;x.k.gegner.Clear();x.p.ort=x.g.altar.P;x.k.gefahr=0;x.Werte(true);x.ausgabe.Clear();return x;}
  Fund Gib(Fahrt x,int slot,int rang,int stufe){var a=x.Wuerfle(slot,rang,-1,-1,stufe);a.rollenMaske=0;x.s.besitz.Add(a);return a;}

  // 1 Bestand: ohne Heben bleiben Werte, Güte und Preise wie bisher
  var f=Neu(20);var s=f.s;var alt=Gib(f,0,3,12);bool gleich=true;
  for(int up=0;up<=3;up++){alt.up=up;for(int i=0;i<alt.basis.Length;i++)gleich&=alt.Wert(i)==Fund.Rund(alt.basis[i]*(1+.218*up));}
  alt.up=0;Fall(gleich&&alt.Preis==6&&alt.Splitter==7,"Alte Stücke behalten Werte, Preis und Splitter");
  bool steigt=true;for(int st=2;st<=26;st++){int lv=Math.Min(20,st),plus=st-lv;steigt&=new Fund{rank=3,level=lv,gehoben=plus}.Gegenstandsstufe>new Fund{rank=3,level=Math.Min(20,st-1),gehoben=st-1-Math.Min(20,st-1)}.Gegenstandsstufe;}
  Fall(steigt,"Gegenstandsstufe steigt mit jeder Stufe","Rang 0 Stufe 1: "+new Fund{level=1}.Gegenstandsstufe+", Rang 4 Stufe 20 +3: "+new Fund{level=20,rank=4,up=3}.Gegenstandsstufe+", Stufe 26 +3: "+new Fund{level=20,gehoben=6,rank=4,up=3}.Gegenstandsstufe);

  // 2 Heben: Kosten, Ablehnung, Werte
  f.Trage(alt);for(int i=0;i<6;i++)s.teilHoechst[i]=20;s.teilHoechst[0]=12;
  int[] Stand()=>new[]{s.schmiedestaub,s.flutstahl,s.glockenkern,s.splitter,alt.gehoben,f.Markt.muenzen};
  string T(int[] a)=>string.Join("/",a);
  s.schmiedestaub=s.flutstahl=s.glockenkern=0;string v=T(Stand());
  Fall(!f.Nachschmieden(alt)&&T(Stand())==v,"Ohne Staub geschieht nichts",f.HebeGrund(alt,out string g0)?"":g0);
  s.schmiedestaub=9999;f.k.gefahr=3;Fall(!f.Nachschmieden(alt),"In Gefahr geschieht nichts");f.k.gefahr=0;
  var heim=f.p.ort;f.p.ort=heim+new Vector2(400,0);Fall(!f.Nachschmieden(alt),"Fern der Schmiede geschieht nichts");f.p.ort=heim;
  int[] vorWert=new int[alt.basis.Length];for(int i=0;i<vorWert.Length;i++)vorWert[i]=alt.Wert(i);int kraft0=f.fx.hp;
  int schritte=0,soll=0;while(alt.Teilestufe<20&&f.HebeKosten(alt,out int st0,out _,out _)&&f.Nachschmieden(alt)){soll+=st0;schritte++;}
  bool mehr=true;for(int i=0;i<vorWert.Length;i++)mehr&=alt.Wert(i)>vorWert[i];
  Fall(schritte==8&&9999-s.schmiedestaub==soll&&s.flutstahl==0,"Von 12 auf 20 nur mit Staub",soll+" Staub");
  Fall(mehr&&f.fx.hp>kraft0,"Gehobenes Stück wirkt stärker","Leben "+kraft0+" auf "+f.fx.hp);
  Fall(!f.Nachschmieden(alt),"Über 20 nicht ohne Flutstahl");
  s.flutstahl=18;Fall(!Heb(5+1)&&alt.Teilestufe==25&&s.flutstahl==4,"Bis 25 mit Flutstahl, 26 nicht ohne Glockenkern","Stufe "+alt.Teilestufe+", Rest "+s.flutstahl);
  bool Heb(int mal){bool ok=true;for(int i=0;i<mal;i++)ok=f.Nachschmieden(alt);return ok;}
  s.glockenkern=1;Fall(Heb(1)&&alt.Teilestufe==26&&s.flutstahl==0&&s.glockenkern==0&&!f.Nachschmieden(alt)&&alt.Teilestufe==26,"Höchststufe 26 ist das Ende");
  var ersatz=Gib(f,0,4,20);f.Trage(ersatz);Fall(f.HebeKosten(ersatz,out int e1,out int e2,out int e3)&&e1==Spirale.StaubOben&&e2==0&&e3==0,"Neues Stück am selben Platz: nur Staub");
  var jung=Neu(9);var j=Gib(jung,1,2,9);jung.s.schmiedestaub=99;Fall(!jung.Nachschmieden(j)&&j.gehoben==0,"Nicht über die eigene Stufe");

  // 3 Zerlegen und Aufholen
  int vs=s.splitter,vd=s.schmiedestaub;var z=Gib(f,2,3,20);z.up=2;Fall(f.Zerlege(z)&&s.splitter-vs==9&&s.schmiedestaub-vd==2&&!f.Zerlege(z)&&s.splitter-vs==9,"Zerlegen gibt einmal Splitter und Staub, auf Stufe 20 den halben Grundwert");
  var vor20=Neu(19);var gering=new Fund{rank=0};Fall(vor20.SplitterAus(z)==13&&f.SplitterAus(gering)==1,"Vor Stufe 20 voller Wert, nie weniger als 1");
  var geschuetzt=Gib(f,2,3,20);geschuetzt.fest=true;Fall(!f.Zerlege(geschuetzt)&&!f.Zerlege(ersatz),"Geschütztes und Getragenes bleibt");
  var r=Neu(14);foreach(var a in r.s.besitz)a.level=5;for(int i=0;i<6;i++)r.s.teilHoechst[i]=5;var q=r.s.Getragen(0);r.s.schmiedestaub=50;
  Fall(r.ImRueckstand&&r.HebeKosten(q,out int k1,out _,out _)&&k1==1&&r.StaubAus(new Fund{rank=1})==1&&r.StaubAus(new Fund{rank=3})==4,"Rückstand: 1 Staub je Schritt, doppelter Staub");
  for(int i=0;i<6;i++)r.s.teilHoechst[i]=14;Fall(!r.ImRueckstand&&r.HebeKosten(q,out int k2,out _,out _)&&k2==2,"Aufgeholt: übliche Kosten");
  var ab=r.s.Getragen(0);r.Ablegen(0);r.Zerlege(ab);Fall(!r.ImRueckstand,"Ablegen und Zerlegen macht keinen neuen Rückstand");

  // 4 Werkstoffe aus Handwerk, Münzen im Wirtschaftsbuch
  bool dorf=f.WirtschaftAktivieren();var buch=f.Wirtschaft?.buch;Fall(dorf&&buch!=null,"Wirtschaftsbuch da");
  if(buch!=null){
   s.level=20;s.splitter=500;s.flutstahl=s.glockenkern=s.schmiedestaub=0;for(int i=0;i<6;i++)s.vorrat[i]=20;f.Markt.muenzen=300;f.k.gefahr=0;f.p.ort=heim;
   string bilanz0=buch.Bilanz();Fall(!f.Werkstoff(0)&&!f.Werkstoff(1)&&!f.Werkstoff(2)&&s.splitter==500&&f.Markt.muenzen==300,"Ohne Eisen und Stahl geschieht nichts",f.WerkGrund(1,out string gw)?"":gw);
   Fall(buch.Fund("spieler","eisen",40,"Probe")&&f.EigenesEisen==40,"40 Eisen auf dem Konto");
   Fall(f.Werkstoff(0)&&s.schmiedestaub==Spirale.StaubJeEisen&&f.EigenesEisen==39,"Eisen wird Staub");
   Fall(!f.Werkstoff(1)&&f.EigenesEisen==39&&f.Markt.muenzen==300&&s.splitter==500,"Ohne Schmied im Dorf bleibt alles liegen",f.WerkGrund(1,out string gs)?"":gs);
   Fall(buch.Zuziehen(KettenRegel.Schmiedehof,"schmiede",SchmiedPerson.Id,50,1,2),"Schmied zieht zu",buch.Grund);bilanz0=buch.Bilanz();
   long geld0=buch.GeldEingelegt;Fall(f.WerkLohn(1)==15&&f.Werkstoff(1)&&s.flutstahl==1&&f.Markt.muenzen==285&&buch.GeldEingelegt-geld0==15&&s.splitter==490&&f.EigenesEisen==38,"Schmied macht Flutstahl gegen Lohn");
   f.Markt.muenzen=5;Fall(!f.Werkstoff(1)&&s.flutstahl==1&&f.EigenesEisen==38,"Ohne Münzen kein Auftrag");
   for(int i=0;i<4;i++)f.BerufLernenEinmal("held","schmied",10,f.BerufVorgangReservieren());int sch=f.Berufsstufe("held","schmied");
   Fall(sch==3&&f.WerkLohn(1)==0&&f.Werkstoff(1)&&s.flutstahl==2&&f.Markt.muenzen==5,"Mit Schmied Stufe 3 ohne Lohn","Stufe "+sch);
   for(int i=0;i<30&&f.Berufsstufe("held","schmied")<8;i++)f.BerufLernenEinmal("held","schmied",10,f.BerufVorgangReservieren());
   Fall(f.Werkstoff(1)&&s.flutstahl==4,"Ab Schmied Stufe 8 zwei Stück je Gang");
   int[] vv=(int[])s.vorrat.Clone();Fall(f.WerkLohn(2)==0&&f.Werkstoff(2)&&s.glockenkern==1&&s.flutstahl==2&&vv[1]-s.vorrat[1]==1&&vv[3]-s.vorrat[3]==1&&vv[5]-s.vorrat[5]==1&&vv[0]==s.vorrat[0],"Glockenkern ohne Raid");
   Fall(buch.Bilanz()==bilanz0,"Wirtschaftsbuch ausgeglichen",buch.Bilanz()??"in Ordnung");
  }

  // 5 Bosse, Verlies, Raid
  int Boss(int stufe){var x=Neu(stufe);var m=x.Stelle(9,x.g.altar.P+new Vector2(2,0),0);x.Treffer(m,9999999,0xffd385);return m.hp<=0?x.s.flutstahl:-1;}
  int b20=Boss(20),b10=Boss(10);Fall(b20==1&&b10==0,"Weltboss gibt Flutstahl nur auf Höchststufe",b20+" und "+b10);
  var vl=Neu(20);var v1=vl.VerliesLohn(0);var v2=vl.VerliesLohn(2);var v3=vl.RaidLohn();
  Fall(v1.Teilestufe==21&&v2.Teilestufe==23&&v3.Teilestufe==24&&v3.mindestStufe==20&&vl.s.flutstahl==10&&vl.s.glockenkern==2,"Lohn für Verlies und Raid","Stahl "+vl.s.flutstahl+", Kern "+vl.s.glockenkern);
  var vj=Neu(8);Fall(vj.VerliesLohn(2).Teilestufe==8&&vj.s.flutstahl==0,"Vor Stufe 20 kein Vorsprung");

  // 6 Speichern, Laden, alter Stand, kaputte Werte
  string text=JsonUtility.ToJson(s);var kopie=JsonUtility.FromJson<Chronik>(text);bool lief=true;string fehlt="";
  try{Spielstand.Teste(kopie,0);}catch(Exception e){lief=false;fehlt=e.Message;}
  Fall(lief&&JsonUtility.ToJson(kopie.teilHoechst)==JsonUtility.ToJson(s.teilHoechst)&&kopie.flutstahl==s.flutstahl&&kopie.schmiedestaub==s.schmiedestaub&&kopie.glockenkern==s.glockenkern&&kopie.Finde(alt.id)?.Gegenstandsstufe==alt.Gegenstandsstufe,"Speichern und Laden erhält alles",fehlt);
  var vorher=Neu(12);string roh=Regex.Replace(JsonUtility.ToJson(vorher.s),"\"(gehoben|schmiedestaub|flutstahl|glockenkern)\":\\d+,?","");roh=Regex.Replace(roh,"\"teilHoechst\":\\[[^\\]]*\\],?","").Replace(",}","}");
  var geladen=JsonUtility.FromJson<Chronik>(roh);try{Spielstand.Teste(geladen,0);lief=true;fehlt="";}catch(Exception e){lief=false;fehlt=e.Message;}
  Fall(!roh.Contains("gehoben")&&!roh.Contains("teilHoechst")&&lief&&geladen.teilHoechst[0]==1&&geladen.Getragen(0).Gegenstandsstufe>0,"Alter Stand ohne die Felder lädt",fehlt+" Stufe "+(geladen.Getragen(0)?.Gegenstandsstufe??0));
  var kaputt=JsonUtility.FromJson<Chronik>(text);kaputt.besitz[0].gehoben=40;bool abgelehnt=false;try{Spielstand.Teste(kaputt,0);}catch{abgelehnt=true;}
  Fall(abgelehnt,"Unmögliche Stufe wird abgelehnt");
  yield return null;
  Log("Fortschrittprobe | Ergebnis | "+(n-fehler)+"/"+n);Application.Quit(fehler==0?0:2);
 }
}
}
