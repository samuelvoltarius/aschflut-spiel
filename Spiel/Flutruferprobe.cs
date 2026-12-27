using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Flutruferprobe (K4): Flutstand, Künste, drei Wege, Talentbäume, Lernweg, Speichern und Laden, Alltag allein und Gruppe.
// Aufruf --flutruferprobe, in Teilen mit --nurregeln, --nurkampf oder --nurbilder. Exit 0 = alle Fälle bestanden.
public partial class Ablauf {
 IEnumerator Flutruferprobe(){
  Bereit();const int K=Flutlehre.Klasse;var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  bool regeln=Flag("--nurregeln"),kampf=Flag("--nurkampf"),bilder=Flag("--nurbilder"),alles=!regeln&&!kampf&&!bilder;
  if(alles||regeln){FpBaeume(m);FpStand(m);yield return null;FpKuenste(m);yield return null;FpWege(m);yield return null;FpLernweg(m);FpMaren(m);FpBegleiter(m);yield return null;FpLaden(m);yield return null;}
  if(alles||kampf){
   for(int w=1;w<=3;w++){KpAlltag(m,K,w,true);yield return null;KpAlltag(m,K,w,false);yield return null;}
   // Quell mit acht Kämpfen: Drei Kämpfe zeigten nicht, dass die Gruppe dort öfter verlor.
   // Zwei von drei: Auch die vorhandenen Klassen verlieren einzelne Kämpfe (flutrufersimulation --teil gruppe).
   for(int w=1;w<=3;w++){int siege=0;string t="";int zahl=w==1?8:3;for(int i=0;i<zahl;i++){var a=RpKampf(K,w,"voll",w==1?61+i*7:71+w*5+i);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}m.Fall(siege>=zahl-1,"Vollständige Gruppe gewinnt meist mit "+Klassentafel.Name(K,w),"Siege "+siege+"/"+zahl+" | "+t);}
   var o=RpKampf(K,2,"ohneHeiler",91);m.Fall(o.verloren,"Gegenprobe: ohne Heiler verliert die Gruppe",o.text);
  }
  if(alles||bilder)yield return FpBilder(m);
  Log("Flutruferprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt FpFrisch(int weg,out Kampfmessung n,float stand=50){n=KpFertig(Flutlehre.Klasse,weg);n.f.Flutstand=stand;n.f.k.flutwellen.Clear();n.f.k.quellbecken.Clear();return n.f;}
 static void FpBaeume(Kampfmessung m){
  {var g=FpFrisch(1,out _);var w=Flutlehre.Art.Werk;string lagen="";foreach(float x in new[]{0f,30,50,80,100}){g.Flutstand=x;lagen+=w.Kraftlage(g)+" ";}
   m.Fall(lagen=="Ebbe Ebbe Stillwasser Flut Flut "&&w.Kraftmarken.Length==2&&w.Krafttext.Length>40,"Anzeige nennt die Lage an den Grenzen richtig",lagen);}
  var namen=new HashSet<string>();bool gut=Flutlehre.Baeume.Length==3;string text="";
  for(int h=0;h<Klassentafel.Anzahl;h++)if(h!=Flutlehre.Klasse&&Talentpfade.Vorhanden(h))foreach(var kn in Talentpfade.Baum(h))namen.Add(kn.Name);int fremd=namen.Count;
  foreach(var b in Flutlehre.Baeume){
   var art=new HashSet<int>();gut&=b.Length==Talentpfade.Knotenzahl;
   for(int i=0;i<b.Length;i++){var q=b[i];
    gut&=namen.Add(q.Name)&&q.Wirkungen.Length>0&&(i==0?q.Eltern<0:q.Eltern>=0&&q.Eltern<i&&q.ElternRang<=b[q.Eltern].MaxRang&&q.MinStufe>=b[q.Eltern].MinStufe);if(q.Aktion>=0)gut&=art.Add(q.Aktion)&&(i==3||i==5);}
   // Gleicher Aufbau je Platz: Vergebene Ränge bleiben beim Wechsel des Weges gültig.
   for(int i=0;i<b.Length;i++){var q=b[i];var g=Flutlehre.Baeume[0][i];gut&=q.Eltern==g.Eltern&&q.ElternRang==g.ElternRang&&q.MaxRang==g.MaxRang&&q.MinStufe==g.MinStufe;}
   gut&=art.Count==2;text+=b[0].Name+" ";
  }
  m.Fall(gut&&namen.Count==fremd+24,"Drei Talentbäume mit eigenen Namen und gültigem Aufbau",text+"· Namen "+(namen.Count-fremd));
 }
 // Jede Wasserwirkung im Bild und im Ton; die Bilder werden zusätzlich angesehen.
 IEnumerator FpBilder(Kampfmessung m){
  var f=KpFertig(Flutlehre.Klasse,1,9).f;Einschiffen(f);yield return null;for(int i=0;i<10;i++)Bildgang(Fahrt.Takt);var n=new Kampfmessung(f);n.Frisch(0);string t="";bool gut=true;
  foreach(int kunst in new[]{0,1,2,3,4,5}){
   f.k.gegner.Clear();f.k.flutwellen.Clear();f.k.strahlen.Clear();f.k.quellbecken.Clear();flutspuren.Clear();f.p.huelle=0;var z=n.Gegner(2,kunst==0?6.5f:3.6f,ruhig:true);z.hp=z.max=1e6f;f.p.fokus=f.fx.fokus;f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.k.gefahr=1;
   for(int i=0;i<16;i++)Bildgang(Fahrt.Takt);f.p.fokus=f.fx.fokus;f.k.gefahr=1;int vor=FlutToene,beste=0,still=FlutDreiecke;bool foto=false;f.Wirke(kunst,z.ort,null,true,z.id);
   for(int i=0;i<110;i++){Bildgang(Fahrt.Takt);if(i%12==0)yield return null;beste=Max(beste,FlutDreiecke);
    float reif=flutspuren.Count>0?flutspuren[0].zeit/flutspuren[0].dauer:0;
    bool jetzt=kunst<2?f.k.strahlen.Exists(q=>!q.feind&&Vector2.Distance(q.ort,q.quelle)>(kunst==0?1.8f:1.2f)):kunst==4?f.p.huelle>0&&f.p.huelle<3.6f:kunst==2?f.k.quellbecken.Count>0&&reif>.3f:reif>.35f;
    if(!foto&&jetzt){foto=true;Foto("Flut"+kunst,1440,900);}}
   if(kunst==2){Foto("Flut2Becken",1440,900);}
   bool ton=kunst==4||FlutToene>vor;gut&=foto&&beste>still&&ton;t+=(kunst>0?", ":"")+Flutlehre.Kunstname[kunst]+" "+beste+(foto?"":" OHNE BILD")+(ton?"":" STUMM");
  }
  foreach(var art in new[]{"woge","strudel","sprung","flutHoch","flutTief"}){float e=0;var x=FlutWelle(art);foreach(float a in x)e+=a*a;gut&=Sqrt(e/x.Length)>.03f&&!float.IsNaN(e);}
  m.Fall(gut,"Jede Kunst ist zu sehen und zu hören","Dreiecke: "+t);float laut=0;foreach(var a in flutQuellen)if(a)laut=Max(laut,a.volume);m.Fall(ton.stumm&&flutQuellen[0]&&laut==0,"Stummgeschaltet bleibt jede Kunst lautlos","stumm "+ton.stumm+", lauteste Quelle "+laut);f.RolleWaehlen("krieger");for(int i=0;i<80;i++)Bildgang(Fahrt.Takt);m.Fall(FlutDreiecke==0,"Nach dem Klassenwechsel ist das Wasser fort","Dreiecke "+FlutDreiecke);
 }
 // Schaden einer Kunst am stillen Ziel, Mittel aus mehreren Würfen.
 static float FpKunst(Fahrt f,Wache z,int kunst,float stand,int mal=24){
  f.s.seed=4711;float sum=0;var ort=z.ort;for(int i=0;i<mal;i++){ // gleiche Würfe je Reihe, sonst verdeckt der Zufall den Faktor
   z.hp=z.max=1e6f;z.ort=ort;z.starr=9;f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.p.fokus=f.fx.fokus;f.p.folge=0;f.p.stufe=0;f.k.flutwellen.Clear();f.k.strahlen.Clear();f.Flutstand=stand;
   f.Wirke(kunst,z.ort,null,true,z.id);for(int t=0;t<150;t++){f.p.hp=f.fx.hp;z.ort=ort;z.starr=9;f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}sum+=1e6f-z.hp;
  }
  z.hp=1e6f;return sum/mal/f.fx.kraft;
 }
 static void FpStand(Kampfmessung m){
  var f=FpFrisch(2,out var n);var z=n.Gegner(2,3.2f,ruhig:true);
  float tief=FpKunst(f,z,0,20),mitte=FpKunst(f,z,0,50),hoch=FpKunst(f,z,0,90);m.Fall(Abs(tief/mitte-Flutlehre.EbbeKraft)<.06f&&Abs(hoch/mitte-1)<.06f,"Ebbe stärkt Schwarzwasser, Flut nicht","Ebbe ×"+(tief/mitte).ToString("F2")+", Flut ×"+(hoch/mitte).ToString("F2"));
  tief=FpKunst(f,z,3,20);mitte=FpKunst(f,z,3,50);hoch=FpKunst(f,z,3,90);m.Fall(Abs(hoch/mitte-Flutlehre.FlutKraftSturz*Flutlehre.Brandung/Flutlehre.Trocken)<.1f&&Abs(tief/mitte-1)<.06f,"Flut stärkt die Sturzwelle, Ebbe nicht","Flut ×"+(hoch/mitte).ToString("F2")+", Ebbe ×"+(tief/mitte).ToString("F2"));
  float Nach(int kunst){f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.p.fokus=f.fx.fokus;f.Flutstand=50;f.k.gefahr=1;f.Wirke(kunst,z.ort,null,true,z.id);for(int i=0;i<40;i++){f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}return f.Flutstand;}
  string t="";bool gut=true;for(int i=0;i<6;i++){float s=Nach(i);gut&=Abs(s-(50+Flutlehre.Hub[i]))<2.5f;t+=(i>0?", ":"")+Flutlehre.Kunstname[i]+" "+s.ToString("F0");}m.Fall(gut,"Jede Kunst bewegt den Flutstand wie angegeben","von 50 auf: "+t);
  f.k.gegner.Clear();f.k.gefahr=0;f.Flutstand=100;for(int i=0;i<600;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();}m.Fall(Abs(f.Flutstand-50)<.5f,"In Ruhe kehrt das Wasser zur Mitte zurück","nach 10 s "+f.Flutstand.ToString("F0"));
 }
 static void FpKuenste(Kampfmessung m){
  var f=FpFrisch(2,out var n);var z=n.Gegner(2,3.2f,ruhig:true);string t="";bool gut=true;
  foreach(int i in new[]{0,1,2,3,5}){float s=FpKunst(f,z,i,50,10);gut&=s>1;t+=(t==""?"":", ")+f.Titel(i)+" "+s.ToString("F1");}m.Fall(gut,"Alle Angriffskünste treffen","Schlagkraft: "+t);
  f=FpFrisch(2,out n);f.Wirke(4);for(int i=0;i<40&&f.p.schild<=0;i++)f.Tick(Fahrt.Takt);m.Fall(f.p.schild>f.fx.hp*.3f&&f.p.huelle>3,"Wassermantel fängt Schaden ab","Schild "+f.p.schild+" von "+f.fx.hp+" Leben");
  f=FpFrisch(2,out n);z=n.Gegner(0,3);z.hp=z.max=1e5f;z.alarm=6;z.gesang=z.ansage=1.5f;float weit=Vector2.Distance(z.ort,f.p.ort);f.Wirke(2,z.ort,null,true,z.id);float nah=weit;bool aus=false;for(int i=0;i<50;i++){f.Tick(Fahrt.Takt);aus|=f.ausgabe.Exists(a=>a.art=="bricht");f.ausgabe.Clear();nah=Min(nah,Vector2.Distance(z.ort,f.p.ort));}
  m.Fall(aus&&nah<weit-.2f&&z.verlangsamt>1,"Strudel zieht heran, bremst und unterbricht","Abstand "+weit.ToString("F1")+" auf "+nah.ToString("F1")+" m, unterbrochen "+aus);
  f=FpFrisch(2,out n);var l=new List<Wache>();for(int i=0;i<3;i++)l.Add(n.Gegner(2,3+i*1.8f,ruhig:true));f.Wirke(1,l[2].ort,null,true,l[2].id);int brems=0;for(int i=0;i<70;i++){f.Tick(Fahrt.Takt);f.ausgabe.Clear();}foreach(var q in l)if(q.hp<q.max&&q.verlangsamt>0)brems++;m.Fall(brems==3,"Unterströmung läuft durch drei Gegner und bremst sie","getroffen und gebremst "+brems);
 }
 static void FpWege(Kampfmessung m){
  {
   var f=FpFrisch(1,out var n);RpGruppe(f,0,2,5,6);f.s.gruppeRuht=true;var a=f.s.gruppe[0];var b=f.s.gruppe[1];var z=n.Gegner(2,7,ruhig:true);z.alarm=6;void Nah(){foreach(var c in f.s.gruppe)c.ort=f.p.ort+Fahrt.Richtung(c.platz*1.5f)*2;}
   Nah();a.hp=a.max*.4f;b.hp=b.max*.5f;f.k.gefahr=1;f.Flutstand=50;f.Anvisieren(1);float v=a.hp,w=b.hp;bool ok=f.RolleWirken(0);float ruhe=a.hp-v,neben=b.hp-w;
   f.p.rollencd[0]=0;f.p.kunst=-1;f.p.fokus=f.fx.fokus;f.Flutstand=90;v=a.hp=a.max*.2f;w=b.hp;bool ok2=f.RolleWirken(0);float flut=a.hp-v;float ueber=b.hp-w;
   m.Fall(ok&&ok2&&neben==0&&Abs(flut/ruhe-Flutlehre.FlutKraft)<.05f&&Abs(ueber/flut-Flutlehre.Ueberlauf)<.05f&&f.Flutstand<90,"Quell: Flut stärkt die Heilung und lässt sie überlaufen","Heilung "+ruhe.ToString("F0")+", bei Flut "+flut.ToString("F0")+", Nachbar +"+ueber.ToString("F0"));
   f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.p.fokus=f.fx.fokus;f.Flutstand=50;a.hp=a.max*.3f;f.p.hp=f.fx.hp*.3f;f.Wirke(2);RpT(f,30,()=>{f.k.gefahr=1;Nah();});bool liegt=f.k.quellbecken.Count==1;v=a.hp;float ich=f.p.hp;RpT(f,480,()=>{f.k.gefahr=1;Nah();});
   m.Fall(liegt&&a.hp-v>f.fx.hp*.05f&&f.p.hp-ich>f.fx.hp*.05f&&f.k.quellbecken.Count==0,"Quell: Becken heilt die Gruppe und versiegt","Gefährte +"+(a.hp-v).ToString("F0")+", Figur +"+(f.p.hp-ich).ToString("F0"));
  }
  {
   var f=FpFrisch(2,out var n);var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;float ohne=RpMacht(f,z,0);f.p.kunst=-1;f.p.fokus=f.fx.fokus;f.Wirke(3,z.ort,null,true,z.id);RpT(f,90,()=>{z.starr=9;f.k.gefahr=1;});float mit=RpMacht(f,z,0)/ohne;RpT(f,400,()=>{z.starr=9;f.k.gefahr=1;});float aus=RpMacht(f,z,0)/ohne;
   m.Fall(Abs(mit-1.08f)<.04f&&Abs(aus-1)<.04f,"Sturzflut: Durchnässte erleiden 6 s lang mehr","nass ×"+mit.ToString("F3")+", trocken ×"+aus.ToString("F3"));
  }
  {
   var f=FpFrisch(3,out var n);RpGruppe(f,0,2,5);f.s.gruppeRuht=true;var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;z.alarm=6;float ohne=RpMacht(f,z,3);
   void Kunst(int i,float stand){f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.p.fokus=f.fx.fokus;f.Flutstand=stand;f.k.gefahr=1;f.Wirke(i,z.ort,null,true,z.id);RpT(f,30,()=>{z.alarm=6;f.k.gefahr=1;f.p.hp=f.fx.hp;});}
   Kunst(1,70);float macht=RpMacht(f,z,3)/ohne;bool alle=f.Gestaerkt(0)&&f.Gestaerkt(1)&&f.Gestaerkt(3);z.schwachzeit=0;z.schwaeche=0;Kunst(5,60);
   m.Fall(alle&&Abs(macht-1.05f)<.03f&&z.schwachzeit>0&&Abs(z.schwaeche-.08f)<.001f,"Gezeiten: Flut stärkt die Gruppe, Ebbe schwächt Gegner","Macht ×"+macht.ToString("F3")+", Schwäche "+(100*z.schwaeche).ToString("F0")+" %");
   f.p.kunst=-1;f.p.fokus=f.fx.fokus;bool a1=f.RolleWirken(1);f.p.kunst=-1;f.p.fokus=f.fx.fokus;bool a0=f.RolleWirken(0,z.id);f.p.kunst=-1;f.p.fokus=f.fx.fokus;f.Anvisieren(1);bool a2=f.RolleWirken(2);m.Fall(a0&&a1&&a2&&z.bloesszeit>0&&f.Beschirmt(1),"Gezeiten: drei Rollenkünste wirken",f.Kunstvon(0).Name+", "+f.Kunstvon(1).Name+", "+f.Kunstvon(2).Name);
  }
  {
   var f=FpFrisch(1,out var n);var z=n.Gegner(2,4,ruhig:true);z.alarm=6;f.Wirke(2);RpT(f,30);f.p.kunst=-1;FpWelle(f,z);bool vorher=f.k.flutwellen.Count>0&&f.k.quellbecken.Count>0;f.AlteWirkungenEntfernen();m.Fall(vorher&&f.k.flutwellen.Count==0&&f.k.quellbecken.Count==0&&f.Flutstand==50,"Wechsel lässt weder Wellen noch Becken zurück","vorher vorhanden "+vorher);
  }
 }
 // Sieben Schritte in echten Kämpfen, wie bei den anderen Klassen.
 static void FpLernweg(Kampfmessung m){
  var n=KpFertig(Flutlehre.Klasse,1);var f=n.f;var l=f.AktiveLehre;l.schritt=l.fortschritt=l.weise=0;l.gelehrt=false;f.s.AktiveTalentRaenge=new int[Talentpfade.Knotenzahl];string t="";bool gut=true;
  for(int schritt=0;schritt<7&&gut;schritt++){
   int start=0;if(schritt>=4){bool noetig=f.LehrerNoetig;KpHeim(f);gut=noetig&&f.Einweisen();}
   n.Frisch(f.s.stil);
   if(schritt==6){KpHeim(f);gut&=f.WeiseWaehlen(2)&&l.schritt==6;if(f.TalenteFrei>0)f.Talent(0,1);f.Tick(Fahrt.Takt);}
   else{Wache z=null;for(;start<18000&&l.schritt==schritt;start++){
    if(z==null||z.hp<=0||z.ergeben||z.flucht>0&&schritt!=5){f.k.gegner.Clear();f.k.zeichen.Clear();z=n.Gegner(schritt==5?0:2,schritt==1||schritt==3?1.9f:6.5f,schritt==5);if(schritt!=5)z.hp=z.max=1e5f;z.warten=.3f;}
    f.p.hp=f.fx.hp;f.p.fokus=f.fx.fokus;z.alarm=5;
    if(schritt==0||schritt==5)f.Wirke(0,z.ort,null,true,z.id);
    else if(schritt==1){var c=f.k.zeichen.Find(q=>q.Trifft(f.p.ort,.2f)&&q.dauer-q.zeit<.25f);if(c!=null)f.Wirke(6,null,Fahrt.Richtung(PI),true);else if(Vector2.Distance(z.ort,f.p.ort)>2.2f)f.p.ort=z.ort-Vector2.up*1.9f;}
    else if(schritt==2){if(z.gesang>.3f)f.Wirke(2,z.ort,null,true,z.id);if(Vector2.Distance(z.ort,f.p.ort)>3)z.ort=f.p.ort+Vector2.up*2.8f;}
    else if(schritt==3){f.Wirke(4,null,null,true);if(Vector2.Distance(z.ort,f.p.ort)>2.4f)z.ort=f.p.ort+Vector2.up*1.9f;}
    else if(f.Flutstand>=Flutlehre.Flut)f.Wirke(3,z.ort,null,true,z.id);else f.Wirke(0,z.ort,null,true,z.id);
    f.Tick(Fahrt.Takt);f.ausgabe.Clear();}}
   gut&=l.schritt==schritt+1;t+=(schritt>0?", ":"")+Klassenlehre.Titel[schritt]+" "+(start/60f).ToString("F0")+" s"+(gut?"":" HÄNGT bei "+l.schritt+"/"+l.fortschritt);
  }
  m.Fall(gut&&l.schritt==7,"Lernweg in sieben Schritten",t);
 }
 // Ausbilderin am Feuer: weist die Schritte 5 bis 7 ein, nur aus der Nähe und nur Flutrufer.
 static void FpMaren(Kampfmessung m){
  var f=KpFertig(Flutlehre.Klasse,1).f;KpHeim(f);var l=f.AktiveLehre;var o=f.AusbilderOrt(Flutlehre.Klasse,out var blick);float weit=Vector2.Distance(o,f.g.altar.P);bool gut=weit>3&&f.g.Frei(o,.35f,false);string t="Abstand zum Feuer "+weit.ToString("F1")+" m";
  l.schritt=4;l.gelehrt=false;f.p.ort=f.g.altar.P;f.AusbilderTat();gut&=!l.gelehrt;f.p.ort=o+blick*1.4f;
  for(int s=4;s<7;s++){l.schritt=s;l.gelehrt=false;f.k.zeit+=1;f.ausgabe.Clear();gut&=f.AusbilderText(out _)&&f.AusbilderTat()&&l.gelehrt&&f.ausgabe.Exists(a=>a.text!=null&&a.text.Contains(Flutausbilder.Schritt[s]));}
  l.schritt=7;f.k.zeit+=1;f.ausgabe.Clear();gut&=f.AusbilderTat()&&f.ausgabe.Exists(a=>a.text!=null&&a.text.StartsWith(Flutausbilder.Name));
  var h=KpFertig(2,1).f;KpHeim(h);h.AktiveLehre.schritt=4;h.AktiveLehre.gelehrt=false;h.p.ort=o+blick*1.4f;h.k.zeit+=1;gut&=h.AusbilderTat()&&!h.AktiveLehre.gelehrt;m.Fall(gut,"Ausbilderin weist Flutrufer ein, andere nicht",t);
 }
 // Begleiter: Levke fängt mehrere Verletzte auf, Tjark stärkt und schwächt im Wechsel.
 static void FpBegleiter(Kampfmessung m){
  int levke=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==Flutlehre.Klasse&&a.Rolle==Rolle.Heiler),tjark=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==Flutlehre.Klasse&&a.Rolle==Rolle.Stuetze);
  if(levke<0||tjark<0){m.Fall(false,"Flutrufer als Begleiter","Einträge in Anwaerter.Alle fehlen");return;}
  var n=KpFertig(2,2);var f=n.f;RpGruppe(f,0,levke,tjark,5);var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;bool macht=false,schwach=false;int heil=0;
  for(int i=0;i<1800;i++){f.k.gefahr=1;z.alarm=6;z.starr=9;f.p.hp=f.fx.hp;if(i%300==0)foreach(var c in f.s.gruppe)c.hp=c.max*.5f;f.Tick(Fahrt.Takt);macht|=f.Gestaerkt(0);schwach|=z.schwachzeit>0;foreach(var q in f.flutzeichen)if(q.art=="strudel")heil++;f.flutzeichen.Clear();f.ausgabe.Clear();}
  m.Fall(macht&&schwach&&heil>1,"Flutrufer als Begleiter wirken im Kampf","Gruppenheilung "+heil+" mal in 30 s, stärkt "+macht+", schwächt "+schwach);
 }
 // Sturzwelle bis zu dem Augenblick, in dem ihre Wellen unterwegs sind.
 static void FpWelle(Fahrt f,Wache z){f.p.fokus=f.fx.fokus;Array.Clear(f.p.cd,0,7);f.Wirke(3,z.ort,null,true,z.id);for(int i=0;i<60&&f.k.flutwellen.Count==0;i++){f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}}
 static void FpLaden(Kampfmessung m){
  Fahrt Neu(Chronik s)=>new Fahrt(0,0,2,6088227,s);Chronik Kopie(Fahrt q){var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(q.s));Spielstand.Teste(s,0);return s;}
  var f=FpFrisch(1,out var n);var z=n.Gegner(2,5,ruhig:true);z.alarm=6;f.Wirke(2);RpT(f,20,()=>f.k.gefahr=1);f.p.kunst=-1;FpWelle(f,z);float stand=f.Flutstand;int wellen=f.k.flutwellen.Count,becken=f.k.quellbecken.Count;
  var g=Neu(Kopie(f));m.Fall(wellen>0&&becken==1&&Abs(g.Flutstand-stand)<.01f&&g.k.flutwellen.Count==wellen&&g.k.quellbecken.Count==1&&g.Spielweise==1&&g.AktiveLehre.schritt==f.AktiveLehre.schritt,"Flutstand, Wellen, Becken, Weg und Lernstand überstehen das Laden","Stand "+g.Flutstand.ToString("F0")+", Wellen "+g.k.flutwellen.Count+", Becken "+g.k.quellbecken.Count);
  RpT(g,120);f.p.klassenstand=float.NaN;f.k.flutwellen.Add(null);f.k.flutwellen.Add(new Flutwelle{ort=new Vector2(float.NaN,0),r=2,kraft=1,kunst=3});f.k.quellbecken.Add(new Quellbecken{rest=1e9f,r=3,kraft=1});f.k.FlutBereinigen();
  m.Fall(f.Flutstand==50&&f.k.flutwellen.Count==wellen&&f.k.quellbecken.Count==1,"Beschädigte Werte werden bereinigt, nicht abgelehnt","Stand "+f.Flutstand+", Wellen "+f.k.flutwellen.Count);
  // Stand aus der Zeit vor dem Flutrufer: dieselbe Datei ohne die neuen Felder.
  var alt=new Fahrt(0,0,2,6088227);string text=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(alt.s),"\"(klassenstand|flutwellen|quellbecken)\":(\\[[^\\]]*\\]|[-0-9.eE]+),?","").Replace(",}","}");bool weg=!text.Contains("klassenstand");
  var h=JsonUtility.FromJson<Chronik>(text);Spielstand.Teste(h,0);var q2=Neu(h);RpT(q2,60);m.Fall(weg&&q2.Flutstand==50&&q2.k.flutwellen!=null&&q2.k.quellbecken!=null&&q2.p.hp>0,"Alter Stand ohne die neuen Felder lädt","Felder fehlten "+weg+", Stand "+q2.Flutstand);
 }
}
}
