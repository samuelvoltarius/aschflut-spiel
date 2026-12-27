using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Flicken gegen Lohn (O141). Zustand und Preis kommen aus Haltbarkeit.cs, bezahlt wird hier.
// Das Stück bleibt immer beim Spieler: Der Handwerker nimmt Maß, richtet die Flicken in seiner Arbeitszeit her und setzt sie beim Abholen ein.
// So kann nichts verloren gehen, und niemand steht ohne Rüstung da. Das Geld liegt bis dahin auf dem Treuhandkonto im Wirtschaftsbuch.
// FlickStuecke, FlickRechnung und FlickSatz gelten für jeden Beruf, auch für den Schmied.
public sealed class FlickRechnung {
 public readonly List<IHaltbar> was=new List<IHaltbar>();public readonly SortedDictionary<string,int> ware=new SortedDictionary<string,int>(StringComparer.Ordinal);public int lohn;public float stunden;
}
[Serializable] public sealed class FlickKunde {
 public bool da,fertig,behelf;public int seit,lohn,material,garn,leder;public float stunden;public List<int> funde=new List<int>();
}
public partial class Fahrt {
 public const int FlickAb=950; // darüber lohnt der Weg nicht, in Tausendsteln
 // Getragene Stücke und die Waffe, soweit sie dieser Beruf ausbessert.
 public List<IHaltbar> FlickStuecke(string beruf){
  var l=new List<IHaltbar>();void Dazu(IHaltbar a){if(a!=null&&a.Tausendstel<FlickAb&&FlickpreisVon(a).beruf==beruf)l.Add(a);}
  for(int i=0;i<Haltbarkeit.Plaetze;i++)Dazu(s.Getragen(i));Dazu(Waffe);return l;
 }
 public FlickRechnung FlickRechnen(List<IHaltbar> was){
  var r=new FlickRechnung();foreach(var a in was){var p=FlickpreisVon(a);r.was.Add(a);r.lohn+=p.lohn;r.stunden+=p.stunden;
   void Dazu(string w,int n){if(string.IsNullOrEmpty(w)||n<=0)return;r.ware.TryGetValue(w,out int hat);r.ware[w]=hat+n;}Dazu(p.ware,p.menge);Dazu(p.zweitware,p.zweitmenge);}return r;
 }
 public int FlickMaterialpreis(FlickRechnung r){int n=0;foreach(var x in r.ware)n+=x.Value*KBuch.Werkpreis(x.Key);return n;}
 public static string FlickWaren(FlickRechnung r){string t="";foreach(var x in r.ware)t+=(t==""?"":" und ")+x.Value+" "+KetteWort(x.Key);return t;}
 static readonly Dictionary<string,string> flickWaffe=new Dictionary<string,string>{{"magie","Stab"},{"bogen","Bogen"},{"krieger","Schwert und Schild"},{"glockenhueter","Hammer und Glocke"},{"wildhueter","Speer"},{"flutrufer","Schöpfstab"},{"schattenklinge","Klingen"},{"spielmann","Klinge und Laute"}};
 public static string FlickName(IHaltbar a)=>a is Fund f?f.slot==0?"Gewand":f.slot==1?"Armreif":"Stiefel":a is Waffenstand w&&w.kennung!=null&&flickWaffe.TryGetValue(w.kennung,out var n)?n:"Waffe";
 // Ein Satz für alle Handwerker: was fehlt, was es kostet, wie man zusagt.
 public string FlickSatz(FlickRechnung r,int preis){
  string was="";for(int i=0;i<r.was.Count;i++)was+=(i==0?"":i==r.was.Count-1?" und ":", ")+FlickName(r.was[i])+" "+Mathf.RoundToInt(r.was[i].Zustand*100)+" %";
  string mit=FlickWaren(r);return "Zustand: "+was+". "+(preis==0?"Das mache ich dir umsonst.":"Das kostet "+preis+" Münzen"+(mit==""?".":", "+mit+(r.ware.Count==1&&mit.StartsWith("1 ",StringComparison.Ordinal)?" ist":" sind")+" dabei."));
 }
 // Wer den Beruf selbst kann (Stufe 2), flickt mit eigenem Material aus dem Warenlager. Kein Lohn, dafür Übung.
 public bool FlickenSelbst(IHaltbar a,out string grund){
  grund="";if(probe||a==null||a.Zustand>=1){grund="Hier ist nichts zu flicken.";return false;}if(k.gefahr>0||p.hp<=0){grund="Nicht im Kampf.";return false;}
  var w=KBuch;var x=FlickpreisVon(a);if(string.IsNullOrEmpty(x.beruf)){grund="Das lässt sich nicht flicken.";return false;}if(!BerufKann("held",x.beruf,2,out grund))return false;
  float ziel=FlickSelbstZiel(x.beruf);if(a.Zustand>=ziel-.001f){grund=FlickBesserNicht;return false;}if(!FlickSelbstOrt(x.beruf,out grund))return false;
  bool Hat(string ware,int n)=>n<=0||w!=null&&w.Akt(Spieler)!=null&&w.Frei(Spieler,ware)>=n;
  if(!Hat(x.ware,x.menge)||!Hat(x.zweitware,x.zweitmenge)){grund="Du brauchst "+x.menge+" "+KetteWort(x.ware)+(x.zweitmenge>0?" und "+x.zweitmenge+" "+KetteWort(x.zweitware):"")+".";return false;}
  int nr=BerufVorgangReservieren();if(nr==0){grund="Keine freie Vorgangsnummer.";return false;}
  if(!Flicken(a,(ziel-a.Zustand)/(1-a.Zustand))){grund="Das Stück gehört dir nicht.";return false;}
  if(x.menge>0)w.Verbrauchen(Spieler,x.ware,x.menge);if(x.zweitmenge>0)w.Verbrauchen(Spieler,x.zweitware,x.zweitmenge);BerufLernenEinmal("held",x.beruf,5,nr);geaendert=true;return true;
 }

 // ------------------------------------------------ Beim Schneider
 static bool FlickKundeGueltig(FlickKunde x)=>x==null||!x.da||x.funde!=null&&x.funde.Count>0&&x.funde.Count<=Haltbarkeit.Plaetze&&x.lohn>=0&&x.material>=0&&x.lohn<100000&&x.material<100000&&x.garn>=0&&x.garn<100&&x.leder>=0&&x.leder<100&&DorfZahl(x.stunden,0,100);
 bool KundeMaterialDa(FlickKunde x)=>KBuch.Frei(SchneiderRegel.Konto,"garn")>=x.garn&&KBuch.Frei(SchneiderRegel.Konto,"leder")>=x.leder;
 bool KundeWartet=>schneider.kunde!=null&&schneider.kunde.da&&!schneider.kunde.fertig;
 bool SchneiderGespraech(string id,out string rede){
  rede=null;if(id!=SchneiderPerson||!SchneiderDa)return false;var d=Schneider;var w=KBuch;var x=d.kunde;
  if(x!=null&&x.da){
   if(!x.fertig){rede=!KundeMaterialDa(x)?"Mir fehlt noch "+(w.Frei(SchneiderRegel.Konto,"garn")<x.garn?"Garn":"Leder")+" für deine Sachen. Bekomme ich in drei Tagen nichts, hefte ich sie dir.":d.werk=="kunde"?"Ich sitze gerade an deinen Sachen.":"Deine Sachen sind als Nächstes dran.";return true;}
   rede=KundeAbholen(x);return true;
  }
  var was=FlickStuecke(SchneiderRegel.Beruf);if(was.Count==0||!KetteTreuhand())return false;
  if(FlickOeffnen?.Invoke(SchneiderRegel.Beruf)==true){rede="Zeig her.";return true;}
  var r=FlickRechnen(was);int preis=r.lohn+FlickMaterialpreis(r);string satz=FlickSatz(r,preis);
  if(Markt.muenzen<preis){rede=satz+" So viel hast du nicht bei dir.";return true;}
  if(!Zusage(id,"flicken")){rede=satz+" Noch einmal "+TasteAnsprechen+", dann fange ich an.";return true;}
  SchneiderAnnehmen(was,out rede);return true;
 }
 // Die eine Stelle, die einen Auftrag des Spielers annimmt, für Gespräch und Fenster (Flickstelle.cs).
 bool SchneiderAnnehmen(List<IHaltbar> was,out string rede){
  if(!SchneiderDa||Schneider.kunde!=null&&Schneider.kunde.da){rede="Der Schneider hat schon einen Auftrag von dir.";return false;}
  var gilt=FlickStuecke(SchneiderRegel.Beruf);var einmal=new HashSet<IHaltbar>();if(was==null||was.Count==0||!was.TrueForAll(a=>gilt.Contains(a)&&einmal.Add(a))||!KetteTreuhand()){rede="Das nimmt der Schneider gerade nicht an.";return false;}
  var d=Schneider;var w=KBuch;var r=FlickRechnen(was);int material=FlickMaterialpreis(r),preis=r.lohn+material;
  if(Markt.muenzen<preis){rede="So viel hast du nicht bei dir.";return false;}
  if(preis>0&&!w.SpielLohn(Treuhand,preis,ref Markt.muenzen)){rede="Das Geld lässt sich gerade nicht verbuchen.";return false;}
  r.ware.TryGetValue("garn",out int garn);r.ware.TryGetValue("leder",out int leder);
  var x=d.kunde=new FlickKunde{da=true,seit=w.Takt,lohn=r.lohn,material=material,garn=garn,leder=leder,stunden=r.stunden};foreach(var a in was)if(a is Fund f)x.funde.Add(f.id);
  geaendert=true;if(string.IsNullOrEmpty(d.werk))SchneiderWaehlen();
  rede="Maß habe ich genommen, behalte es so lange an. "+(KundeMaterialDa(x)?"Komm in ein paar Stunden wieder.":"Mir fehlt noch Material, das kann dauern.");return true;
 }
 // Fertig genäht: Material ist verbraucht, der Lohn verdient.
 void KundeFertig(){
  var x=schneider.kunde;var w=KBuch;if(!KundeWartet||!KundeMaterialDa(x))return;
  if(x.garn>0&&!w.Verbrauchen(SchneiderRegel.Konto,"garn",x.garn))return;if(x.leder>0&&!w.Verbrauchen(SchneiderRegel.Konto,"leder",x.leder))return;
  if(x.lohn+x.material>0)w.Uebertragen(Treuhand,SchneiderRegel.Konto,"",0,x.lohn+x.material);x.fertig=true;x.lohn=x.material=0;schneider.genaeht++;KetteMelde("Der Schneider ist mit deinen Sachen fertig.");
 }
 // Kein Material bekommen: halb geheftet, halber Lohn, das Material zahlt niemand.
 void KundeBehelf(){
  var x=schneider.kunde;int halb=x.lohn/2;if(halb>0&&KBuch.Uebertragen(Treuhand,SchneiderRegel.Konto,"",0,halb))x.lohn-=halb;x.fertig=x.behelf=true;schneider.behelf++;
  if(schneider.werk=="kunde"){schneider.werk="";schneider.arbeit=0;}geaendert=true;KetteMelde("Dem Schneider fehlt Material. Deine Sachen sind nur geheftet.");
 }
 // Was noch auf dem Treuhandkonto liegt, geht beim Abholen zurück.
 string KundeAbholen(FlickKunde x){
  int zurueck=x.lohn+x.material;if(zurueck>0&&!KBuch.SpielAuszahlung(Treuhand,zurueck,ref Markt.muenzen))return "Ich komme gerade nicht an dein Geld. Versuch es gleich noch einmal.";
  int n=0;foreach(int id in x.funde){var a=s.Finde(id);if(a!=null&&Flicken(a,x.behelf?.5f:1))n++;}
  schneider.kunde=new FlickKunde();geaendert=true;
  if(n==0)return "Die Flicken liegen hier, aber die Stücke hast du nicht mehr.";
  return x.behelf?"Mir hat Material gefehlt. Ich habe es geheftet, das hält nur halb."+(zurueck>0?" "+zurueck+" Münzen bekommst du zurück.":""):"So, das hält wieder. Pass darauf auf.";
 }
}
}
