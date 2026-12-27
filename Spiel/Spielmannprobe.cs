using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Spielmannprobe (K6): Takt und Schlag, Künste, drei Wege, Ausbilderin, Begleiter, Speichern und Laden, Gruppe, Bild und Ton.
// Lernweg, Talentbäume und Alltag allein prüft die Klassenprobe für jede Klasse. --spielmannprobe, in Teilen --nurregeln, --nurkampf, --nurbilder.
public partial class Ablauf {
 IEnumerator Spielmannprobe(){
  Bereit();const int K=Spielmannslehre.Klasse;var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  bool regeln=Flag("--nurregeln"),kampf=Flag("--nurkampf"),bilder=Flag("--nurbilder"),alles=!regeln&&!kampf&&!bilder;
  if(alles||regeln){SmTakt(m);yield return null;SmKuenste(m);yield return null;SmWege(m);yield return null;SmAusbilder(m);SmBegleiter(m);yield return null;SmLaden(m);yield return null;}
  if(alles||kampf){
   for(int w=1;w<=3;w++){int siege=0;string t="";for(int i=0;i<4;i++){var a=RpKampf(K,w,"voll",71+w*5+i);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}m.Fall(siege>=3,"Vollständige Gruppe gewinnt mindestens drei von vier Kämpfen mit "+Klassentafel.Name(K,w),siege+"/4 · "+t);}
   var o=RpKampf(K,3,"ohneHeiler",91);m.Fall(o.verloren,"Gegenprobe: ohne Heiler verliert die Gruppe",o.text);
  }
  if(alles||bilder)yield return SmBilder(m);
  Log("Spielmannprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt SmFrisch(int weg,out Kampfmessung n,float takt=0){n=KpFertig(Spielmannslehre.Klasse,weg);n.f.Takthoehe=takt;n.f.k.nachklaenge.Clear();return n.f;}
 static void SmBereit(Fahrt f,float takt){f.p.kunst=-1;f.p.danach=-1;Array.Clear(f.p.cd,0,7);Array.Clear(f.p.rollencd,0,4);f.p.fokus=f.fx.fokus;f.p.folge=0;f.p.stufe=0;f.Takthoehe=takt;f.k.gefahr=1;f.k.nachklaenge.Clear();}
 // Wartet, bis der nächste Schlag "vor" Sekunden entfernt liegt.
 static void SmWarte(Fahrt f,float vor,Action halt){for(int i=0;i<200;i++){float rest=Spielmannslehre.Schlag-Mathf.Repeat(f.k.zeit,Spielmannslehre.Schlag);if(Abs(rest-vor)<.012f)return;halt();f.Tick(Fahrt.Takt);f.ausgabe.Clear();f.spielzeichen.Clear();}}
 static void SmTakt(Kampfmessung m){
  var f=SmFrisch(1,out var n);var w=f.Werk;string t="";foreach(float x in new[]{0f,59,60,89,90,100}){f.Takthoehe=x;t+=w.Kraftlage(f)+" ";}
  m.Fall(t=="Auftakt Auftakt Refrain Refrain Tusch Tusch "&&w.Kraftmarken.Length==2&&w.EigeneKraft,"Anzeige nennt die Lage an den Grenzen richtig",t);
  m.Fall(Spielmannslehre.ImTakt(12)&&Spielmannslehre.ImTakt(12.19f)&&Spielmannslehre.ImTakt(11.81f)&&!Spielmannslehre.ImTakt(12.25f)&&!Spielmannslehre.ImTakt(12.6f),"Fenster liegt gleich weit vor und nach dem Schlag","0,2 s um jeden Schlag");
  var z=n.Gegner(2,1.6f,ruhig:true);void Halt(){z.hp=z.max=1e6f;z.starr=9;z.alarm=6;z.stoss=0;f.k.gefahr=1;f.p.hp=f.fx.hp;}
  float Hoch(float vor){SmBereit(f,0);SmWarte(f,vor,Halt);SmBereit(f,0);f.Wirke(2,z.ort,null,true,z.id);float hoch=0;for(int i=0;i<30;i++){Halt();f.Tick(Fahrt.Takt);hoch=Max(hoch,f.Takthoehe);f.ausgabe.Clear();f.spielzeichen.Clear();}return hoch;}
  float drauf=Hoch(.05f),frueh=Hoch(.17f),neben=Hoch(.6f);m.Fall(Abs(drauf-Spielmannslehre.TaktGetroffen)<.5f&&Abs(frueh-Spielmannslehre.TaktGetroffen)<.5f&&Abs(neben-Spielmannslehre.TaktKunst)<.5f,"Kunst auf den Schlag hebt den Takt mehr, daneben geht nichts verloren","drauf "+drauf.ToString("F0")+", knapp davor "+frueh.ToString("F0")+", daneben "+neben.ToString("F0"));
  int vorher=f.taktschlaege;SmBereit(f,59);for(int i=0;i<144;i++){Halt();f.Takthoehe=59;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}int unten=f.taktschlaege-vorher;vorher=f.taktschlaege;for(int i=0;i<432;i++){Halt();f.Takthoehe=75;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}int oben=f.taktschlaege-vorher;
  m.Fall(unten==0&&oben==6,"Schläge wirken erst ab dem Refrain, einer je 1,2 s","unter 60: "+unten+", darüber in 7,2 s: "+oben);
  // Nur zuschlagen reicht für den Auftakt, dauerndes Spielen hält den Refrain.
  float Spielen(bool kuenste){SmBereit(f,0);float summe=0;int nr=0;for(int i=0;i<1800;i++){Halt();f.p.fokus=f.fx.fokus;if(kuenste&&i%72==0){nr=nr%5+1;f.Wirke(nr,z.ort,null,false,z.id);}f.Tick(Fahrt.Takt,default,false,true,false,z.ort,z.id);if(i>=600&&f.Takthoehe>=Spielmannslehre.Refrain)summe++;f.ausgabe.Clear();f.spielzeichen.Clear();}return summe/1200;}
  float schlicht=Spielen(false),voll=Spielen(true);m.Fall(voll>.8f&&schlicht>.15f&&schlicht<.75f,"Wer Künste einstreut, hält den Refrain","nur Klinge "+(100*schlicht).ToString("F0")+" %, mit Künsten "+(100*voll).ToString("F0")+" % der Zeit");
  f.k.gegner.Clear();f.Takthoehe=100;f.k.gefahr=0;RpT(f,480,()=>f.k.gefahr=0);m.Fall(f.Takthoehe==0,"In Ruhe klingt der Takt aus","nach 8 s "+f.Takthoehe);
  var l=f.AktiveLehre;l.schritt=3;f.Takthoehe=0;f.TaktDazu(50);m.Fall(f.Takthoehe==0,"Vor der Einweisung trägt der Takt nicht","Takt "+f.Takthoehe);
 }
 static void SmKuenste(Kampfmessung m){
  string t="";bool gut=true;Fahrt f;Kampfmessung n;Wache z;
  foreach(int i in new[]{0,1,2,3,5}){
   f=SmFrisch(1,out n);z=n.Gegner(2,1.7f,ruhig:true);var ort=z.ort;f.AktiveLehre.schritt=3;float sum=0;f.s.seed=4711; // ohne Klassenkraft: reiner Wert der Kunst
   for(int j=0;j<16;j++){SmBereit(f,0);z.hp=z.max=1e6f;f.Wirke(i,z.ort,null,true,z.id);for(int q=0;q<120;q++){f.p.hp=f.fx.hp;z.ort=ort;z.starr=9;z.alarm=6;f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();f.spielzeichen.Clear();}sum+=1e6f-z.hp;}
   float kraft=sum/16/f.fx.kraft;gut&=kraft>.5f;t+=(t==""?"":", ")+f.Titel(i)+" "+kraft.ToString("F1");
  }
  m.Fall(gut,"Alle Angriffskünste treffen","Schlagkraft: "+t);
  f=SmFrisch(1,out n);f.Wirke(4);for(int i=0;i<40&&f.p.schild<=0;i++)f.Tick(Fahrt.Takt);m.Fall(f.p.schild>f.fx.hp*.38f&&f.p.huelle>3,"Schutzweise fängt Schaden ab","Schild "+f.p.schild+" von "+f.fx.hp+" Leben");
  foreach(int i in new[]{2,3}){f=SmFrisch(3,out n);z=n.Gegner(0,1.7f);z.hp=z.max=1e5f;z.alarm=6;z.gesang=z.ansage=1.5f;f.Wirke(i,z.ort,null,true,z.id);bool aus=false;for(int j=0;j<40;j++){f.Tick(Fahrt.Takt);aus|=f.ausgabe.Exists(a=>a.art=="bricht");f.ausgabe.Clear();}m.Fall(aus&&z.starr>0,f.Titel(i)+" unterbricht schwache Gegner","starr "+z.starr.ToString("F1")+" s");}
  f=SmFrisch(3,out n);z=n.Gegner(2,2.3f,ruhig:true);var hinten=n.Gegner(2,2.3f,ruhig:true,richtung:PI);f.Wirke(1,z.ort,null,true,z.id);RpT(f,40);m.Fall(z.verlangsamt>1&&z.hp<z.max&&hinten.hp==hinten.max&&f.p.schild>0,"Schriller Ton bremst nur, was vorn steht","gebremst "+z.verlangsamt.ToString("F1")+" s, Schild "+f.p.schild);
 }
 static void SmWege(Kampfmessung m){
  {
   var f=SmFrisch(1,out var n);RpGruppe(f,0,2,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,7,ruhig:true);string t="";bool gut=true;
   void Nah(){f.k.gefahr=1;z.starr=9;z.alarm=6;foreach(var c in f.s.gruppe)c.ort=f.p.ort+Fahrt.Richtung(c.platz*1.5f)*2;}
   foreach(var (takt,soll) in new[]{(30f,0f),(75f,Spielmannslehre.GeberMacht),(100f,Spielmannslehre.GeberTusch)}){f.p.staerkung=default;foreach(var c in f.s.gruppe)c.staerkung=default;RpT(f,100,()=>{Nah();f.Takthoehe=takt;});float ich=f.p.staerkung.machtzeit>0?f.p.staerkung.macht:0,er=f.s.gruppe[1].staerkung.machtzeit>0?f.s.gruppe[1].staerkung.macht:0;gut&=Abs(ich-soll)<.001f&&Abs(er-soll)<.001f;t+="bei "+takt+": "+(100*er).ToString("F0")+" % ";}
   RpT(f,120,()=>{Nah();f.Takthoehe=0;});gut&=f.s.gruppe[1].staerkung.machtzeit<=0;m.Fall(gut,"Taktgeber: Refrain und Tusch stärken die Gruppe, ohne Takt endet es",t);
   SmBereit(f,0);f.p.staerkung=default;bool ok=f.RolleWirken(1);RpT(f,40,Nah);float stark=f.p.staerkung.macht;RpT(f,90,()=>{Nah();f.Takthoehe=75;});m.Fall(ok&&Abs(stark-.09f)<.001f&&f.p.staerkung.macht==stark,"Taktgeber: Marschlied wird vom schwächeren Refrain nicht verdrängt","Stärkung "+(100*f.p.staerkung.macht).ToString("F0")+" %");
  }
  {
   var f=SmFrisch(2,out var n);RpGruppe(f,0,2,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,7,ruhig:true);void Nah(){f.k.gefahr=1;z.starr=9;z.alarm=6;foreach(var c in f.s.gruppe)c.ort=f.p.ort+Fahrt.Richtung(c.platz*1.5f)*2;}
   float Heil(float takt){Nah();foreach(var c in f.s.gruppe)c.hp=c.max*.4f;f.p.hp=f.fx.hp*.4f;SmBereit(f,takt);float v=f.s.gruppe[0].hp;RpT(f,288,()=>{Nah();f.Takthoehe=takt;});return f.s.gruppe[0].hp-v;}
   SmWarte(f,.6f,Nah);float still=Heil(30),refrain=Heil(75),tusch=Heil(100);m.Fall(refrain-still>=f.fx.hp*Spielmannslehre.TrostHeilung*3.8f&&tusch>refrain,"Trostlied: jeder Schlag im Refrain heilt die Gruppe","in 4,8 s ohne "+still.ToString("F1")+", Refrain "+refrain.ToString("F1")+", Tusch "+tusch.ToString("F1"));
   var a=f.s.gruppe[1];a.hp=a.max*.2f;SmBereit(f,0);f.Anvisieren(a.platz);float vor=a.hp;bool ok=f.RolleWirken(0);RpT(f,60,Nah);m.Fall(ok&&a.hp>vor+f.fx.hp*.15f&&f.Takthoehe>0,"Trostlied: Trostweise heilt und hebt den Takt","geheilt "+(a.hp-vor).ToString("F0")+", Takt "+f.Takthoehe.ToString("F0"));
  }
  {
   var f=SmFrisch(3,out var n);var l=new List<Wache>();for(int i=0;i<3;i++)l.Add(n.Gegner(2,1.9f,ruhig:true,richtung:i*2.1f));var fern=n.Gegner(2,6,ruhig:true);void Halt(){f.k.gefahr=1;f.p.hp=f.fx.hp;foreach(var q in f.k.gegner){q.starr=9;q.alarm=6;}}
   float Tanz(float takt){foreach(var q in f.k.gegner)q.hp=q.max=1e6f;SmBereit(f,takt);RpT(f,288,()=>{Halt();f.Takthoehe=takt;});return (1e6f-l[1].hp)/f.fx.kraft;}
   SmWarte(f,.6f,Halt);float still=Tanz(30),refrain=Tanz(75),tusch=Tanz(100);m.Fall(still<.01f&&refrain>1&&tusch>refrain*1.3f&&fern.hp==fern.max,"Klingentanz: jeder Schlag im Refrain trifft alle dicht um dich","in 4,8 s ohne "+still.ToString("F1")+", Refrain "+refrain.ToString("F1")+", Tusch "+tusch.ToString("F1")+" Schlagkraft");
   SmBereit(f,60);f.Wirke(5,l[0].ort,null,true,l[0].id);RpT(f,28,Halt);int offen=f.k.nachklaenge.Count;f.AlteWirkungenEntfernen();m.Fall(offen>0&&f.k.nachklaenge.Count==0,"Wechsel des Weges löscht offene Akkorde","vorher "+offen);
  }
 }
 static void SmAusbilder(Kampfmessung m){
  var f=SmFrisch(1,out _);KpHeim(f);var l=f.AktiveLehre;var o=f.AusbilderOrt(Spielmannslehre.Klasse,out var blick);bool gut=f.g.Frei(o,.35f,false);f.p.ort=o+blick*1.4f;float eng=99;
  for(int i=0;i<Klassentafel.Anzahl;i++)for(int j=0;j<i;j++)if(f.AusbilderDa(i)&&f.AusbilderDa(j))eng=Min(eng,Vector2.Distance(f.AusbilderOrt(j,out _),f.AusbilderOrt(i,out _)));
  for(int s=4;s<7;s++){l.schritt=s;l.gelehrt=false;f.k.zeit+=1;f.ausgabe.Clear();gut&=f.AusbilderText(out _)&&f.AusbilderTat()&&l.gelehrt&&f.ausgabe.Exists(a=>a.text!=null&&a.text.Contains(Spielmannslehre.Schritt[s]));}
  m.Fall(gut&&eng>1.2f,"Ausbilderin weist Spielleute ein und steht frei","kleinster Abstand zwischen zwei Ausbildern "+eng.ToString("F1")+" m");
 }
 static void SmBegleiter(Kampfmessung m){
  int jannis=Array.FindIndex(Anwaerter.Alle,a=>a.Name=="Jannis"),wiebke=Array.FindIndex(Anwaerter.Alle,a=>a.Name=="Wiebke");bool da=Anwaerter.Alle[jannis].Da&&Anwaerter.Alle[wiebke].Da&&Anwaerter.Alle[jannis].Weg.Rolle==Rolle.Stuetze&&Anwaerter.Alle[wiebke].Weg.Rolle==Rolle.Heiler;
  var n=KpFertig(0,2);var f=n.f;RpGruppe(f,0,wiebke,jannis,5);var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;int treibt=0,heilt=0;Gefaehrte J=f.s.gruppe.Find(c=>c.kennung==jannis),W=f.s.gruppe.Find(c=>c.kennung==wiebke);
  for(int i=0;i<2400;i++){f.k.gefahr=1;z.alarm=6;z.starr=9;f.p.hp=f.fx.hp;if(i%300==0)foreach(var c in f.s.gruppe)c.hp=c.max*.5f;float vj=J.klassenstand,vw=W.klassenstand;f.Tick(Fahrt.Takt);if(J.klassenstand<vj)treibt++;if(W.klassenstand<vw)heilt++;f.ausgabe.Clear();f.spielzeichen.Clear();}
  m.Fall(da&&treibt>=4&&heilt>=2,"Jannis und Wiebke spielen im Kampf ihre Lieder","in 40 s: antreiben "+treibt+" mal, trösten "+heilt+" mal");
 }
 static void SmLaden(Kampfmessung m){
  var f=SmFrisch(2,out var n);var z=n.Gegner(2,1.8f,ruhig:true);z.alarm=6;SmBereit(f,80);f.Wirke(5,z.ort,null,true,z.id);RpT(f,28,()=>f.k.gefahr=1);float takt=f.Takthoehe;int offen=f.k.nachklaenge.Count;
  var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s));Spielstand.Teste(s,0);var g=new Fahrt(0,0,2,6088227,s);
  m.Fall(offen>0&&takt>0&&Abs(g.Takthoehe-takt)<.01f&&g.k.nachklaenge.Count==offen&&g.Spielweise==2&&g.AktiveKampfklasse==Spielmannslehre.Klasse,"Takt, offene Akkorde, Klasse und Weg überstehen das Laden","Takt "+takt.ToString("F0")+", offen "+offen);
  f.p.klassenstand=float.NaN;m.Fall(f.Takthoehe==0,"Beschädigter Takt gilt als null","Takt "+f.Takthoehe);
 }
 // Jede Kunst im Bild und im Ton; die Bilder werden zusätzlich angesehen.
 IEnumerator SmBilder(Kampfmessung m){
  var f=KpFertig(Spielmannslehre.Klasse,3,9).f;Einschiffen(f);yield return null;for(int i=0;i<10;i++)Bildgang(Fahrt.Takt);var n=new Kampfmessung(f);n.Frisch(2);string t="";bool gut=true;
  foreach(int kunst in new[]{0,1,2,3,4,5}){
   f.k.gegner.Clear();f.k.nachklaenge.Clear();var z=n.Gegner(2,2,ruhig:true);z.hp=z.max=1e6f;SmBereit(f,100);for(int i=0;i<16;i++)Bildgang(Fahrt.Takt);SmBereit(f,100);int vor=SpielToene;bool traf=false;f.Wirke(kunst,z.ort,null,true,z.id);
   int bild=0;for(int i=0;i<110;i++){f.k.gefahr=1;z.starr=9;Bildgang(Fahrt.Takt);if(!traf&&z.hp<z.max){traf=true;if(kunst<4)Foto("Spielmanntreffer"+kunst,1440,900);}if(i%12==0)yield return null;if(f.p.gesendet&&bild<3&&(bild==0||i%8==0)&&++bild==2)Foto("Spielmann"+kunst,1440,900);}
   bool ton=SpielToene>vor;gut&=bild>1&&ton;t+=(kunst>0?", ":"")+f.Titel(kunst)+(bild>1?"":" OHNE BILD")+(ton?"":" STUMM");
  }
  foreach(var art in new[]{"klinge","schwer","schrill","kreis","stoss","weise","akkord","saite"}){float e=0,laut=0;var x=SpielWelle(art);foreach(float a in x){e+=a*a;laut=Max(laut,Abs(a));}e=Sqrt(e/x.Length);bool ok=e>.02f&&laut<=.81f;gut&=ok;t+=" · "+art+" "+e.ToString("F2");}
  m.Fall(gut,"Jede Kunst ist zu sehen und zu hören",t);
 }
}
}
