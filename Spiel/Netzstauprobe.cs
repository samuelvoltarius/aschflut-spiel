using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Aschflut {
// Das Spiel steht, während der Server weiterläuft (O166). Durchlauf: --muehlennetzprobe --teil stau gegen Server/muehlenprobe.py.
// „bereit“: Der Kampf am Vorposten läuft. „stau“: Der Server lässt sofort einen Gegner fallen. „sicht“: wen Belas Spiel laut Server kennen muss.
public partial class Ablauf {
 static string NetzeingangPruefen(){
  string Takt(int n)=>"{\"typ\":\"takt\",\"takt\":"+n+",\"werte\":[]}";var e=new Netzeingang();var soll=new List<string>();
  for(int i=0;i<1000;i++){if(i%50==0){string w="{\"typ\":\"wechsel\",\"takt\":"+i+"}";soll.Add(w);if(!e.Dazu(w))return "voll bei "+i;}if(!e.Dazu(Takt(i)))return "voll bei "+i;}
  for(int i=1000-Netzeingang.MaxBewegung;i<1000;i++)soll.Add(Takt(i));
  if(e.Anzahl!=soll.Count)return e.Anzahl+" statt "+soll.Count+" Nachrichten";foreach(var s in soll)if(!e.Nimm(out var ist)||ist!=s)return "erwartet "+s+", bekommen "+ist;
  if(!e.Leer||e.Nimm(out _))return "nicht leer";
  // Nach dem Herausnehmen zählt wieder von vorn; an der Grenze verfällt alles und der Aufrufer erfährt es.
  int vor=Netzeingang.MaxNachrichten;Netzeingang.MaxNachrichten=5;try{for(int i=0;i<5;i++)if(!e.Dazu("m"+i))return "zu früh voll";return e.Dazu("m5")||!e.Leer?"Grenze greift nicht":"";}finally{Netzeingang.MaxNachrichten=vor;}
 }
 IEnumerator Netzstaulauf(Func<Func<bool>,float,IEnumerator> Warte,Action<bool,string> Soll,Action<string> Datei,string ordner,Func<IEnumerator> Kampf){
  string fehler=NetzeingangPruefen();Soll(fehler=="","Eingang: alte Bewegungen verfallen, der Rest bleibt in Reihenfolge "+fehler);
  string Sicht(){try{return File.ReadAllText(Path.Combine(ordner,"sicht"));}catch(IOException){return "";}}
  string Bild(){var l=new List<int>();foreach(var n in weltprobeLeitung.Figuren)if(n!=null)l.Add(n.id);l.Sort();return string.Join(",",l);}
  bool Gleich()=>weltprobeLeitung.Bereit&&Sicht() is string s&&s!=""&&s==Bild();
  yield return Kampf();Soll(File.Exists(Path.Combine(ordner,"bereit")),"Kampf am Vorposten läuft");yield return Warte(Gleich,10);Soll(Gleich(),"vorher: Spiel und Server sehen dieselben Figuren: "+Bild());
  string vorher=Bild();Datei("stau");System.Threading.Thread.Sleep(15000);yield return Warte(()=>Sicht()!=vorher&&Gleich(),12);
  Soll(File.Exists(Path.Combine(ordner,"gefallen")),"am Server ist währenddessen ein Gegner gefallen");Soll(Gleich(),"nach 15 s Stillstand dieselben Figuren: Spiel "+Bild()+", Server "+Sicht());Soll(weltprobeLeitung.Bereit&&ImNetzraum,"Verbindung hat gehalten");
  yield return Beleg("mn_stau");if(!Gleich())yield break;
  // Harte Grenze: neu verbinden und den ganzen Stand holen.
  int vor=Netzeingang.MaxNachrichten;Netzeingang.MaxNachrichten=40;System.Threading.Thread.Sleep(15000);bool weg=false;yield return Warte(()=>weg|=weltprobeLeitung.Unterbrochen,10);Netzeingang.MaxNachrichten=vor;Soll(weg,"an der Grenze trennt das Spiel");
  yield return Warte(()=>fahrt.g.Bruch&&NetzSelbst()!=null&&!netzWandert&&Gleich(),240);Soll(Gleich()&&fahrt.g.Bruch,"neu verbunden, ganzer Stand da: Spiel "+Bild()+", Server "+Sicht());yield return Warte(()=>false,1);yield return Beleg("mn_stau_neu");
 }
}
}
