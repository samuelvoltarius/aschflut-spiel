using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Erzählende Orte abseits der Aufträge im Glockenbruch: Aussichten, verlassene Plätze und Verstecke.
// Beim ersten Untersuchen (E) gibt es eine Spur der Geschichte und einen kleinen Fund, später nur noch
// den Text. Gemerkt wird eine Bitmaske im Kapitel; in alten Spielständen fehlt sie und ist damit 0.
// Die Reihenfolge der Liste ist Teil des Spielstands: nur hinten ergänzen.
public sealed class Fundort {
 public readonly int zone;public readonly Vector2 versatz;public readonly bool aussicht;
 public readonly string name,text;public readonly int splitter;
 public Fundort(int zone,float x,float z,bool aussicht,int splitter,string name,string text){
  this.zone=zone;versatz=new Vector2(x,z);this.aussicht=aussicht;this.splitter=splitter;this.name=name;this.text=text;
 }
 public const float Reichweite=2.4f;
 public static readonly Fundort[] Liste={
  new Fundort(21,-1.5f,2.5f,true,3,"Aschenkanzel","Kerben im Fels, eine für jeden Morgen ohne Rauch. Die letzte ist frisch."),
  new Fundort(28,1.5f,-2f,true,4,"Nordwindkanzel","Jemand hat Steine gegen den Wind geschichtet und ist trotzdem nicht geblieben."),
  new Fundort(31,1f,-2f,true,4,"Fernblick","Von hier zählten die Glöckner die Lichter im Tal. Es waren einmal neunzehn."),
  new Fundort(22,2.5f,-3f,false,3,"Kohlenmeiler","Der Meiler wurde nie geöffnet. Darunter liegt ein Köhlerhandschuh, sauber gefaltet."),
  new Fundort(26,-3f,2f,false,3,"Stauwerk","Die Winde ist festgekeilt. Wer das tat, wollte das Tal retten und die Mühle opfern."),
  new Fundort(25,2f,3f,false,3,"Schilfhain","Im Schilf steckt ein Bootshaken mit neunzehn Namen. Einer ist ausgekratzt."),
  new Fundort(24,-3f,-2f,false,3,"Reiherinsel","Eine Feuerstelle, kaum größer als ein Teller. Hier wartete jemand allein auf Ebbe."),
  new Fundort(30,-2.5f,2.5f,false,4,"Spaltenbrücke","Am Rand der Spalte hängt ein halbes Seil. Der Knoten ist gelöst, nicht gerissen."),
  new Fundort(29,3f,2f,false,4,"Glutgrat","Geschmolzenes Glockenerz ist hier in eine Fußspur gelaufen und hat sie bewahrt."),
  new Fundort(14,-3.5f,-2.5f,false,3,"Moosstufen","Unter dem Moos sind Stufen, viel älter als der Pilgerweg. Sie führen zum Wasser."),
  new Fundort(13,3f,-3f,false,3,"Hundewacht","Drei Näpfe stehen in einer Reihe. Der kleinste ist noch mit Regenwasser gefüllt."),
  new Fundort(27,2.5f,-2.5f,false,4,"Mittlere Klamm","Ein Pilger hat seinen Stab in den Spalt geklemmt, damit andere den Tritt finden.")
 };
}
public partial class Fahrt {
 Gebiet fundGebiet;Vector2[] fundOrte;
 // Fester, begehbarer Platz je Fundort. Hängt nur vom Gelände ab.
 public Vector2 FundortPlatz(int i){
  if(fundGebiet!=g){
   fundGebiet=g;fundOrte=new Vector2[Fundort.Liste.Length];
   for(int j=0;j<fundOrte.Length;j++){
    var o=Fundort.Liste[j];
    fundOrte[j]=o.zone<g.zones.Length?g.Nahe(g.zones[o.zone].P+o.versatz,.7f,true,g.zones[o.zone].P,8):new Vector2(9999,9999);
   }
  }
  return fundOrte[i];
 }
 public bool FundorteAktiv=>g!=null&&g.Bruch&&!probe&&k!=null;
 public bool FundortBekannt(int i)=>(k.fundorte&1<<i)!=0;
 public bool FundortAktionText(out string text){
  int i=k==null||k.gefahr>0?-1:FundortNah();text=null;if(i<0)return false;
  var o=Fundort.Liste[i];text=(FundortBekannt(i)&&o.aussicht?"Ausschau halten":"Untersuchen")+"   ·   "+o.name;return true;
 }
 public int FundorteGefunden{get{int n=0;for(int i=0;i<Fundort.Liste.Length;i++)if(FundortBekannt(i))n++;return n;}}
 public int FundortNah(float weite=Fundort.Reichweite){
  if(!FundorteAktiv)return -1;
  int id=-1;float best=weite;
  for(int i=0;i<Fundort.Liste.Length;i++){float d=Vector2.Distance(p.ort,FundortPlatz(i));if(d<best){best=d;id=i;}}
  return id;
 }
 // Aussicht: Wer weit sieht, erkennt auch das kommende Wetter. Wird von Ablauf mit der Vorschau gefüllt.
 [NonSerialized]public Func<string> WetterBlick;
 string fundText="";float fundBis;Kapitel fundKapitel;Vector2 fundOrt;
 // Lesbar unten im Bild, bis 9 s Spielzeit vergangen sind oder die Heldin weitergeht.
 public string FundortText=>fundKapitel==k&&k!=null&&k.zeit<fundBis&&k.gefahr<=0&&(p.ort-fundOrt).sqrMagnitude<49?fundText:"";
 public bool FundortUntersuchen(){
  int i=FundortNah();if(i<0||k.gefahr>0)return false;
  var o=Fundort.Liste[i];bool neu=!FundortBekannt(i);
  Stopp();
  if(neu){
   k.fundorte|=1<<i;s.splitter+=o.splitter;Erfahrung(Stufentempo.Fundort);geaendert=true;
   Anstoss("scrap",p.ort,id:o.splitter);
  }
  string text=o.text;
  if(o.aussicht&&!neu&&WetterBlick!=null)text=WetterBlick();
  fundText=text;fundBis=k.zeit+9;fundKapitel=k;fundOrt=p.ort;
  if(neu)Anstoss("info",p.ort,text:"Fundort "+FundorteGefunden+" von "+Fundort.Liste.Length+" · "+o.name);
  return true;
 }
}
// Kleiner, ruhiger Lichtring am Fundort und die Einladung zum Untersuchen
sealed class Fundortlicht:IDisposable {
 Lichtschrift licht;bool versucht;
 public void Tick(Fahrt f,Camera cam){
  if(f==null||!f.FundorteAktiv||!cam)return;
  int nah=f.FundortNah(26);if(nah<0)return;
  if(!versucht){versucht=true;try{licht=new Lichtschrift();}catch(Exception e){Ablauf.Log("Fundortlicht fehlt: "+e.Message);}}
  if(licht==null)return;
  var ort=f.FundortPlatz(nah);bool alt=f.FundortBekannt(nah);
  float puls=.5f+.5f*Sin(f.k.Bild*1.7f);
  licht.Beginn(cam,f.g);
  licht.Ring(ort,.52f+.03f*puls,0xe6c98a,alt?.16f:.45f+.25f*puls,.05f,.05f);
  if(!alt)licht.Punkt(f.g.Szene(ort,.32f+.05f*puls),.05f,0xffdf9c,.5f+.3f*puls,0);
  licht.Ende();
 }
 public void Dispose(){licht?.Dispose();licht=null;}
}
public partial class Ablauf {
 Fundortlicht fundlicht;Erinnerungslicht erinnerungslicht;
 // Brennende, warme Lichter nahe der Kamera: Laternen der Häuser und gesetzte Lichter der Welt
 void Lichtorte(Vector3 p,System.Collections.Generic.List<Vector3> ziel){
  Laternen.Nahe(p,ziel);
  var l=welt?.satz?.lights;
  if(l!=null)foreach(var e in l)if(e.power>0&&e.c!=null&&e.c.Length>2&&e.c[0]>e.c[2]&&(e.Ort-p).sqrMagnitude<14*14&&e.Ort.y-fahrt.g.Hoehe(new Vector2(e.x,e.z))>1.3f)ziel.Add(e.Ort); // hängende Lampen, kein Herdfeuer
  ziel.Sort((a,b)=>(a-p).sqrMagnitude.CompareTo((b-p).sqrMagnitude));
 }
 string WetterAussicht(){
  float jetzt=draussen.regen,bald=Wettervorzeichen(45),spaeter=Wettervorzeichen(150);
  string tag=Weltzeit.Daemmerung(fahrt.k.zeit)?"Das Licht steht flach über dem Tal. ":"";
  bool kalt=draussen.temperatur<1.5f;
  if(jetzt>.1f)return tag+(spaeter<.1f?"Im Westen reißt es schon auf.":"Der Himmel bleibt geschlossen, so weit man sieht.");
  if(bald>.1f)return tag+(kalt?"Graue Schleier treiben heran. Gleich schneit es.":"Dunkle Wolken stehen schon über dem Grat. Gleich regnet es.");
  if(spaeter>.1f)return tag+"Weit draußen zieht es zu. Eine Weile hält das Wetter noch.";
  return tag+"Klare Sicht bis zum Rand des Bruchs. Das Wetter hält.";
 }
}
}
