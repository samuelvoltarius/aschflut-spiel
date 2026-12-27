using System;
using System.Collections;
using UnityEngine;
namespace Aschflut {
// Genaue Spieluhr (O157). Ein float wird mit der Zeit zu grob für Takte von 1/60 s: Aus 100 s wurden ab 20 Stunden 94 s,
// ab 73 Stunden 188 s, ab 146 Stunden 0 s. Gezählt wird deshalb in double; zeit und spielzeit bleiben die gerundeten Werte
// für alle, die sie lesen. Wer zeit direkt setzt oder einen alten Stand lädt, stellt damit auch die genaue Uhr.
public static class Spieluhr {
 // Bilduhr: beginnt alle 11 Stunden neu. Vielfaches von Flut (44 s), Spieltag (300 s) und Spielmannstakt (1,2 s), dort springt also nichts.
 public const double BildRunde=39600;
 public static double Genau(double uhr,float zeit)=>(float)uhr==zeit?uhr:zeit;
}
public sealed partial class Kapitel {
 public double uhr; // fehlt in alten Ständen, dann gilt zeit
 [NonSerialized]double davor;
 public void Vor(float dt){davor=Spieluhr.Genau(uhr,zeit);uhr=davor+dt;zeit=(float)uhr;}
 // Fiel in den letzten Schritt ein Schlag dieser Länge? Jeder zählt genau einmal; mit gerundeten Werten fehlten welche oder kamen doppelt.
 public bool Schlag(double laenge)=>Math.Floor(uhr%Spieluhr.BildRunde/laenge)!=Math.Floor(davor%Spieluhr.BildRunde/laenge);
 // Für Bewegung, Klang, Shader und Takte unter einer Sekunde. Für Fristen und Kalender gilt weiter zeit.
 // Vergangene Sekunden seit einem mit zeit gemerkten Augenblick, fein genug für Bewegungen; vor einem künftigen negativ.
 public float Seit(float ab)=>(float)(Spieluhr.Genau(uhr,zeit)-ab);
 public float Bild=>(float)(Spieluhr.Genau(uhr,zeit)%Spieluhr.BildRunde);
}
public sealed partial class Chronik {
 public double spieluhr;
 public void Vor(float dt){spieluhr=Spieluhr.Genau(spieluhr,spielzeit)+dt;spielzeit=(float)spieluhr;}
}
public partial class Ablauf {
 // --uhrprobe: 100 s in Takten bei 1 bis 1000 Stunden, mit Gegenlauf der alten Zählung; Dorf, Kalender, Bilduhr, Takt und Spielstand.
 IEnumerator Uhrprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"UHR | ok | ":"ABWEICHUNG | UHR | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
  void Takt(){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(Fahrt.Takt);}
  int n=Mathf.RoundToInt(100/Fahrt.Takt);
  foreach(int h in new[]{1,20,72,80,150,1000}){
   float start=h*3600f,alt=start;f.k.zeit=start;f.s.spielzeit=start;Takt();
   float z0=f.k.zeit,s0=f.s.spielzeit,b0=f.k.Bild,ruck=0,bv=b0;int gleich=0,takte=0,schlaege=0;
   for(int i=0;i<n;i++){alt+=Fahrt.Takt;Takt();float b=f.k.Bild,d=b-bv;if(d<0)d+=(float)Spieluhr.BildRunde;ruck=Mathf.Max(ruck,Mathf.Abs(d-Fahrt.Takt));if(d==0)gleich++;
    if(f.k.Schlag(Spielmannslehre.Schlag))takte++;if(Mathf.FloorToInt(f.k.zeit/Spielmannslehre.Schlag)!=Mathf.FloorToInt((f.k.zeit-Fahrt.Takt)/Spielmannslehre.Schlag))schlaege++;bv=b;if(i%600==0)yield return null;}
   float dz=f.k.zeit-z0,ds=f.s.spielzeit-s0,da=alt-start;
   Log("UHR | "+h+" h: neu "+dz.ToString("F2")+" s, Spielzeit "+ds.ToString("F2")+" s, alte Zählung "+da.ToString("F2")+" s in 100 s; Bilduhr weicht höchstens "+(ruck*1000).ToString("F1")+" ms je Takt ab, Spielmannsschläge "+takte+" (mit grober Uhr "+schlaege+")");
   Soll(Mathf.Abs(dz-100)<.5f&&Mathf.Abs(ds-100)<.5f,h+" h: 100 s dauern 100 s");
   Soll(ruck<.005f&&gleich==0,h+" h: Bilduhr läuft gleichmäßig");Soll(takte>=82&&takte<=85,h+" h: ein Schlag je 1,2 s");
   if(h==150)Soll(da<1,"Gegenlauf: Die alte Zählung steht bei 150 h still");if(h==80)Soll(da>150,"Gegenlauf: Die alte Zählung läuft bei 80 h zu schnell");
  }
  // Ein ganzer Spieltag bei 150 h: Kalender und Buch müssen gleich weit kommen.
  f.k.zeit=150*3600f;f.p.ort=f.MarktPosition(0);bool dorf=f.WirtschaftAktivieren();f.p.ort=f.g.altar.P;Takt();int tag=Weltzeit.Spieltag(f.k.zeit),takt0=dorf?f.Wirtschaft.buch.Takt:0;
  for(int i=0;i<Mathf.RoundToInt(TalfaunaTal.TagLaenge/Fahrt.Takt);i++){Takt();if(i%300==0)yield return null;}
  Soll(Weltzeit.Spieltag(f.k.zeit)==tag+1,"150 h: Nach 300 s ist der nächste Tag");if(dorf)Log("UHR | Buchtakte am Tag "+(f.Wirtschaft.buch.Takt-takt0));Soll(dorf&&Mathf.Abs(f.Wirtschaft.buch.Takt-takt0-24)<=1,"150 h: Wirtschaft macht einen Tag");
  // Speichern: neue Stände behalten den Rest, alte laden mit ihrer großen Spielzeit und laufen danach richtig.
  f.k.Vor(.004f);var neu=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(neu,0);var nk=neu.Reise(f.g.id);
  Soll(Math.Abs(nk.uhr-f.k.uhr)<1e-6&&nk.zeit==f.k.zeit&&Math.Abs(neu.spieluhr-f.s.spieluhr)<1e-6,"Neuer Stand behält die genaue Uhr");
  string text=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(f.s),",\"(uhr|spieluhr)\":[^,}]*","");Soll(!text.Contains("\"uhr\"")&&!text.Contains("\"spieluhr\""),"Altstand ohne neue Felder nachgestellt");
  var alter=JsonUtility.FromJson<Chronik>(text);Spielstand.Teste(alter,0);var ak=alter.Reise(f.g.id);float az=ak.zeit,asp=alter.spielzeit;
  Soll(az==f.k.zeit&&asp==f.s.spielzeit,"Alter Stand mit "+(az/3600).ToString("F0")+" h lädt unverändert");
  for(int i=0;i<n;i++){ak.Vor(Fahrt.Takt);alter.Vor(Fahrt.Takt);}Soll(Mathf.Abs(ak.zeit-az-100)<.1f&&Mathf.Abs(alter.spielzeit-asp-100)<.1f,"Danach läuft er richtig weiter");
  ak.uhr=double.NaN;ak.Vor(1);Soll(Mathf.Abs(ak.zeit-az-101)<.1f,"Unbrauchbare genaue Uhr wird durch zeit ersetzt");
  Log("UHR | Ende, Abweichungen "+fehler);Application.Quit(fehler>0?2:0);
 }
}
}
