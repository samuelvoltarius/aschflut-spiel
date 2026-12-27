using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
using Z=Aschflut.Haltbarkeitszahlen;
namespace Aschflut {
// O143 · Flicken in der gemeinsamen Welt. Zustand, Preis, Material und Beruf kommen vom Server (Doku/Wo-ist-was/haltbarkeit-server.md); hier wird nur gezeigt und bestellt.
public partial class Ablauf {
 [Serializable] sealed class NetzFlickTeil{public int platz,stueck,zustand,tausendstel,lohn,menge;public string name,beruf,ware;public bool behelf;}
 [Serializable] sealed class NetzFlickStand{public int warnung;public NetzFlickTeil[] teile;}
 NetzFlickStand netzFlick;float netzFlickFrage;int[] netzZustandAlt;float netzZustandZeit;
 static readonly string[] NetzPlatzName={"Gewand","Armteile","Stiefel","Waffe"};
 void NetzFlickLoeschen(){netzFlick=null;netzZustandAlt=null;flickSaetze.Clear();flickGezeigt=null;netzFlickWarten.Clear();}
 void NetzFlickLesen(string json){
  var n=JsonUtility.FromJson<NetzFlickStand>(json);if(n?.teile==null||n.teile.Length>200)return;
  foreach(var q in n.teile)if(q==null||q.platz<-1||q.platz>3||q.platz<0&&q.stueck<=0||q.lohn<0||q.menge<0||q.tausendstel<0||q.tausendstel>Z.Voll)return;
  netzFlick=n;
 }
 void NetzFlickOeffnen(){Fenster("netzflicken");flickVon="netz";flickWahl=0;flickMeldung=hilfeMeldung="";NetzFlickHolen();}
 void NetzFlickHolen(){netzFlickFrage=Time.unscaledTime+8;HilfeSende("flickstand",NetzJson("flickstand"));}
 // Jedes Stück ist eine eigene Buchung. Der angezeigte Preis geht mit; weicht er ab, bucht der Server nichts.
 void NetzFlicken(NetzFlickTeil a,bool behelf){
  hilfeMeldung="";object nr=a.platz>=0?a.platz:a.stueck;string feld=a.platz>=0?"platz":"stueck";
  HilfeSende("flicken",behelf?NetzJson("flicken",feld,nr,"behelf",true):NetzJson("flicken",feld,nr,"lohn",a.lohn),s=>HilfeSage(s),NetzFlickHolen);
 }
 int NetzBestand(string ware){int n=0;if(netzStand?.bestand!=null)foreach(var w in netzStand.bestand)if(w!=null&&w.ware==ware)n+=w.menge;return n;}
 // Was für diese Stücke fehlt, sonst null
 string NetzFlickFehlt(List<NetzFlickTeil> l){
  int lohn=0;var ware=new SortedDictionary<string,int>(StringComparer.Ordinal);
  foreach(var a in l){lohn+=a.lohn;if(a.menge>0&&!string.IsNullOrEmpty(a.ware)){ware.TryGetValue(a.ware,out int n);ware[a.ware]=n+a.menge;}}
  string fehlt="";int gold=netzStand?.gold??0;if(gold<lohn)fehlt=FlickMuenzen(lohn-gold);
  foreach(var x in ware){int n=x.Value-NetzBestand(x.Key);if(n>0)fehlt+=(fehlt==""?"":" und ")+n+" "+Klartext.Ware(NetzText(x.Key));}
  return fehlt==""?null:fehlt;
 }
 int NetzFlickReiter(NetzFlickTeil a)=>a.beruf=="schmied"||a.platz==3?1:0; // Startkleidung hat keinen Beruf und steht beim Schneider
 void NetzFlickSeite(){
  bool frei=HilfeFrei;var posten=new List<FlickPosten>();int[] offen=new int[2];
  if(netzFlick==null&&frei&&Time.unscaledTime>netzFlickFrage)NetzFlickHolen();
  if(netzFlick!=null)foreach(var q in netzFlick.teile){
   int r=NetzFlickReiter(q);bool noetig=q.tausendstel<Z.Voll;if(noetig)offen[r]++;if(r!=flickBeruf)continue;var a=q;
   posten.Add(new FlickPosten{teil=a,waffe=a.platz==3,tausendstel=a.tausendstel,name=NetzMeldungsText(a.name),preis=!noetig?"–":a.lohn==0?"umsonst":FlickMuenzen(a.lohn),
    material=!noetig?"–":a.menge==0?"keins":a.menge+" "+Klartext.Ware(NetzText(a.ware)),dauer=!noetig?"–":"sofort",bild=(x0,y0,g)=>NetzFlickBild(a,x0,y0,g)});
  }
  if(!FlickRahmen("Gemeinsame Welt",true,posten,offen,FlickMuenzen(netzStand?.gold??0),out float x,out float y,out var w))return;
  if(netzFlick==null)u.Wort(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung.Replace('\n',' '):"Der Zustand wird geholt …",x+508,y+350,16,Text,0,1,0,1,900);
  const float lb=596,ph=214;float py=y+458,rx=x+612,rb=404,ky=py+ph-58,kb=(lb-42)*.5f;
  var was=new List<NetzFlickTeil>();int summe=0;foreach(var a in posten)if(a.tausendstel<Z.Voll){was.Add(a.teil);summe+=a.teil.lohn;}
  string fehlt=NetzFlickFehlt(was),satz;int ton=Text;
  if(hilfeMeldung!=""&&netzFlick!=null){satz=hilfeMeldung.Replace('\n',' ');ton=hilfeSchlecht?Stil.Schlecht:hilfeWartet?Gold:Stil.Gut;}
  else if(was.Count==0)satz=netzFlick==null?"":"Alles heil. Hier ist nichts zu tun.";
  else if(fehlt!=null){satz="Für alles fehlen dir "+fehlt+".";ton=Stil.Schlecht;}
  else satz="Alles zusammen kostet "+(summe==0?"nichts":FlickMuenzen(summe))+". Material kommt aus deiner Tasche.";
  FlickTafel(flickBeruf==0?"Beim Schneider":"Beim Schmied",satz,ton,x,py,lb,ph);
  bool dran=w!=null&&w.tausendstel<Z.Voll;string einzel=dran?NetzFlickFehlt(new List<NetzFlickTeil>{w.teil}):null;
  if(u.Knopf("Alles flicken",x+14,ky,kb,44,was.Count>0&&fehlt==null&&frei,was.Count>0&&fehlt==null&&frei)){foreach(var a in was)NetzFlicken(a,false);return;}
  if(u.Knopf("Nur dieses Stück",x+28+kb,ky,kb,44,false,dran&&einzel==null&&frei)){NetzFlicken(w.teil,false);return;}
  bool behelf=dran&&w.teil.behelf;
  FlickTafel("Selbst",w==null?"":!dran?"Dieses Stück ist heil.":behelf?"Der Notbehelf ist umsonst und bringt es auf 20\u00a0%.":"Der Notbehelf hilft erst unter 20\u00a0%.",behelf?Wasser:Text,rx,py,rb,ph);
  if(w!=null&&u.Knopf("Notbehelf",rx+14,ky,rb-28,44,behelf&&fehlt!=null,behelf&&frei))NetzFlicken(w.teil,true);
 }
 void NetzFlickBild(NetzFlickTeil a,float x,float y,float g){
  if(a.platz==3){WaffenBild(weltprobeRolle,x,y,g,1);return;}
  int k=Array.IndexOf(new[]{"magie","bogen","krieger"},weltprobeRolle);
  if(a.platz>=0&&k>=0&&EigenesBild("start_"+(k*3+a.platz),x,y,g))return;
  u.Grund(x,y,g,g,0x0e0b10,.8f);u.Rahmen(x,y,g,g,Linie,.6f);u.Symbol("person",x+g*.5f,y+g*.5f,g*.3f,Stil.Bronze);
 }
 // Warnung: Der Stand trägt vier Prozentzahlen. Gemeldet wird erst, wenn eine Weile nichts mehr abgenutzt hat.
 readonly HashSet<int> netzFlickWarten=new HashSet<int>();
 void NetzZustandPruefen(){
  var z=netzStand?.zustand;if(z==null||z.Length!=4)return;var alt=netzZustandAlt;netzZustandAlt=(int[])z.Clone();if(alt==null)return;
  for(int i=0;i<4;i++){if(z[i]<alt[i])netzZustandZeit=Time.unscaledTime;if(Unterschritten(alt[i]*10,z[i]*10))netzFlickWarten.Add(i);else if(z[i]>alt[i])netzFlickWarten.Remove(i);}
 }
 void NetzFlickWache(){
  if(netzFlickWarten.Count>0&&Time.unscaledTime-netzZustandZeit>NetzKampfRuhe&&netzStand?.zustand!=null){
   var l=new List<(string,int,bool)>();foreach(int i in netzFlickWarten)l.Add((NetzPlatzName[i],netzStand.zustand[i]*10,i==3));netzFlickWarten.Clear();FlickWarnung(l,flickSaetze);}
  FlickNachhalten();if(fenster==""&&durchsage==null)FlickZeigen();
 }
 // Kleine Zeile je Platz auf der Ausrüstungsseite
 void NetzZustandZeile(int i,float x,float y,float b){
  var z=netzStand?.zustand;if(z==null||z.Length!=4)return;int t=z[i]*10;Zustandsbalken(t,x,y-3,b-64);u.Wort(z[i]+" %",x+b,y,13,t<=Z.Warnung?ZustandFarbe(t):Text,1,2);
 }
}
}
