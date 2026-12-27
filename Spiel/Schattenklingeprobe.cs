using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Schattenklingeprobe (K5): Schattenfenster, Künste, drei Wege, Ausbilderin, Begleiter, Speichern und Laden, Gruppe. Lernweg und Alltag prüft die Klassenprobe.
// Aufruf --schattenklingeprobe, in Teilen mit --nurregeln, --nurkampf oder --nurbilder. Exit 0 = alle Fälle bestanden.
public partial class Ablauf {
 IEnumerator Schattenklingeprobe(){
  Bereit();const int K=Schattenlehre.Klasse;var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  bool regeln=Flag("--nurregeln"),kampf=Flag("--nurkampf"),bilder=Flag("--nurbilder"),alles=!regeln&&!kampf&&!bilder;
  if(alles||regeln){SkpNamen(m);SkpSchatten(m);yield return null;SkpKuenste(m);yield return null;SkpWege(m);yield return null;SkpHedda(m);SkpBegleiter(m);yield return null;SkpLaden(m);yield return null;KpLernweg(m,K);yield return null;}
  if(alles||kampf){
   for(int w=1;w<=3;w++){KpAlltag(m,K,w,true);yield return null;KpAlltag(m,K,w,false);yield return null;}
   for(int w=1;w<=3;w++){int siege=0;string t="";for(int i=0;i<3;i++){var a=RpKampf(K,w,"voll",71+w*5+i);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}m.Fall(siege>=2,"Vollständige Gruppe gewinnt meist mit "+Klassentafel.Name(K,w),"Siege "+siege+"/3 | "+t);}
   var o=RpKampf(K,1,"ohneHeiler",91);m.Fall(o.verloren,"Gegenprobe: ohne Heiler verliert die Gruppe",o.text);
  }
  if(alles||bilder)yield return SkpBilder(m);
  Log("Schattenklingeprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt SkpFrisch(int weg,out Kampfmessung n,float stand=0){n=KpFertig(Schattenlehre.Klasse,weg);SkpBereit(n.f,stand);return n.f;}
 static void SkpBereit(Fahrt f,float stand){f.SkEntfernen();f.p.kunst=-1;f.p.danach=-1;Array.Clear(f.p.cd,0,7);Array.Clear(f.p.rollencd,0,4);f.p.fokus=f.fx.fokus;f.p.folge=0;f.p.stufe=0;f.Schatten=stand;f.k.gefahr=1;}
 static void SkpNamen(Kampfmessung m){
  var namen=new HashSet<string>();for(int h=0;h<Klassentafel.Anzahl;h++)if(h!=Schattenlehre.Klasse&&Klassentafel.Alle[h].Fertig){var a=Klassentafel.Alle[h];foreach(var b in a.Baeume??new[]{a.Baum})foreach(var q in b)namen.Add(q.Name);}
  int fremd=namen.Count,neu=0;bool gut=true;foreach(var b in Schattenlehre.Baeume)foreach(var q in b){neu++;gut&=namen.Add(q.Name);}m.Fall(gut&&neu==24,"24 Talente mit eigenen Namen","fremde "+fremd+", neue "+(namen.Count-fremd));
 }
 // Schaden einer Kunst am stillen Ziel in Schlagkraft; gleiche Würfe je Reihe.
 static float SkpKunst(Fahrt f,Wache z,int kunst,float stand,int mal=16){
  f.s.seed=4711;float sum=0;var ort=z.ort;var hier=f.p.ort;for(int i=0;i<mal;i++){
   SkpBereit(f,stand);f.p.ort=hier;z.ort=ort;z.hp=z.max=1e6f;f.Wirke(kunst,z.ort,null,true,z.id);
   for(int t=0;t<130;t++){f.p.hp=f.fx.hp;z.ort=ort;z.starr=9;z.alarm=6;f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();f.schattenzeichen.Clear();}sum+=1e6f-z.hp;
  }
  f.p.ort=hier;z.hp=1e6f;return sum/mal/f.fx.kraft;
 }
 static void SkpSchatten(Kampfmessung m){
  var f=SkpFrisch(1,out var n);var w=f.Werk;string t="";foreach(float x in new[]{0f,34,35,69,70,99}){f.Schatten=x;t+=w.Kraftlage(f)+", ";}
  m.Fall(t=="Im Licht, Im Licht, Zwielicht, Zwielicht, Im Schatten, Im Schatten, "&&w.EigeneKraft&&w.Kraftmarken.Length==2,"Anzeige nennt die Lage an den Grenzen richtig",t);
  var z=n.Gegner(2,1.5f,ruhig:true);void Halt(){z.hp=z.max=1e6f;z.starr=9;z.alarm=6;f.k.gefahr=1;f.p.hp=f.fx.hp;}
  SkpBereit(f,0);f.Wirke(0,z.ort,null,true,z.id);RpT(f,22,Halt);float eins=f.Schatten;SkpBereit(f,95);int vor=f.skVerflogen;f.Wirke(0,z.ort,null,true,z.id);RpT(f,22,Halt);
  m.Fall(eins==Schattenlehre.Stich&&f.Schatten==Schattenlehre.Rest&&f.skVerflogen==vor+1,"Treffer sammeln Schatten, bei 100 fällt er zurück","Stich "+eins+", über 100 dann "+f.Schatten);
  t="";bool gut=true;foreach(int i in new[]{2,3,5}){float aus=SkpKunst(f,z,i,69),an=SkpKunst(f,z,i,70),soll=Schattenlehre.FensterHinterhalt/Schattenlehre.Ohne;gut&=Abs(an/aus-soll)<.12f;t+=f.Titel(i)+" ×"+(an/aus).ToString("F2")+" ";}
  m.Fall(gut,"Aus dem Schatten treffen die drei großen Künste härter",t);
  foreach(var (kunst,soll) in new[]{(2,40f),(3,40f),(5,40f)}){SkpBereit(f,80);f.Wirke(kunst,z.ort,null,true,z.id);RpT(f,30,Halt);gut&=Abs(f.Schatten-soll)<.1f;}m.Fall(gut,"Jede große Kunst verbraucht 40","danach "+f.Schatten);
  // Ausweichen: knapp vor dem Schlag öffnet es das Fenster, früh nur ein wenig, ohne Gefahr gar nicht.
  float Weg(float rest){SkpBereit(f,10);f.k.zeichen.Clear();f.p.schub=0;RpT(f,30,Halt);f.Schatten=10;if(rest>0)f.k.zeichen.Add(new Zeichen{wer=z.id,form="circle",art="slam",ort=f.p.ort,r=2,dauer=2,zeit=2-rest,schaden=1});f.Wirke(6,null,Vector2.right,true);f.Tick(Fahrt.Takt);f.ausgabe.Clear();float s=f.Schatten;f.k.zeichen.Clear();RpT(f,30,Halt);return s;}
  float knapp=Weg(.3f),frueh=Weg(1.2f),leer=Weg(0);m.Fall(Abs(knapp-70)<1&&Abs(frueh-30)<1&&Abs(leer-10)<1,"Knappes Ausweichen öffnet das Fenster","von 10: knapp "+knapp+", früh "+frueh+", ohne Gefahr "+leer);
  f.k.gegner.Clear();f.Schatten=90;RpT(f,600,()=>f.k.gefahr=0);bool ruhe=f.Schatten==0;f.AktiveLehre.schritt=3;f.SchattenDazu(50);m.Fall(ruhe&&f.Schatten==0,"In Ruhe verfliegt er, vor der Einweisung gibt es keinen","Schatten "+f.Schatten);
 }
 static void SkpKuenste(Kampfmessung m){
  var f=SkpFrisch(1,out var n);var z=n.Gegner(2,1.6f,ruhig:true);string t="";bool gut=true;foreach(int i in new[]{0,1,2,3,5}){float s=SkpKunst(f,z,i,0);gut&=s>.8f;t+=f.Titel(i)+" "+s.ToString("F1")+"  ";}m.Fall(gut,"Alle Angriffskünste treffen","Schlagkraft: "+t);
  f=SkpFrisch(1,out n);z=n.Gegner(2,6,ruhig:true);f.Wirke(3,z.ort,null,true,z.id);float seite=Vector2.Dot(z.ort-f.p.ort,z.ort-f.p.ort);var von=f.p.ort;RpT(f,24);bool hinten=Vector2.Dot(f.p.ort-z.ort,z.ort-von)>0;float ab=Vector2.Distance(f.p.ort,z.ort);
  m.Fall(hinten&&ab<z.r+1.2f&&z.hp<z.max&&f.g.Frei(f.p.ort,.3f,f.Offen),"Schattenstoß führt hinter das Ziel und trifft","Weg "+Sqrt(seite).ToString("F1")+" m, danach "+ab.ToString("F1")+" m dahinter");
  // Viele Stellen im Gebiet: nie in einem Hindernis, im Wasser oder jenseits einer Wand landen.
  int schlecht=0,spruenge=0;f=SkpFrisch(1,out n);var mitte=f.p.ort;for(int i=0;i<240;i++){
   var ort=f.g.Nahe(mitte+Fahrt.Richtung(i*2.399f)*(2+i*.11f),.35f,f.Offen,mitte);if(!f.g.Frei(ort,.35f,f.Offen)||Wasserreise.Tiefe(f.g,ort)>.1f)continue;f.k.gegner.Clear();f.p.ort=ort;SkpBereit(f,0);
   var zo=f.g.Nahe(ort+Fahrt.Richtung(i*1.7f)*(2+i%6),.4f,f.Offen,ort);if(!f.Sicht(ort,zo))continue;z=f.Stelle(2,zo,f.g.Bezirk(ort),false);z.warten=z.starr=1e6f;z.hp=z.max=1e6f;if(!f.Wirke(3,z.ort,null,true,z.id))continue;RpT(f,23,()=>{f.p.hp=f.fx.hp;z.ort=zo;});spruenge++;
   if(!f.g.Frei(f.p.ort,.28f,f.Offen)||Wasserreise.Tiefe(f.g,f.p.ort)>.4f||!f.Sicht(ort,f.p.ort))schlecht++;}
  m.Fall(spruenge>60&&schlecht==0,"Kein Sprung endet in Fels, Wand oder Wasser","Sprünge "+spruenge+", schlecht "+schlecht);
  foreach(int i in new[]{2,3}){f=SkpFrisch(1,out n);z=n.Gegner(0,1.7f);z.hp=z.max=1e5f;z.alarm=6;z.gesang=z.ansage=1.5f;f.Wirke(i,z.ort,null,true,z.id);bool aus=false;for(int j=0;j<40;j++){f.Tick(Fahrt.Takt);aus|=f.ausgabe.Exists(a=>a.art=="bricht");f.ausgabe.Clear();}m.Fall(aus,f.Titel(i)+" unterbricht schwache Gegner","unterbrochen "+aus);}
  f=SkpFrisch(3,out n);z=n.Gegner(2,2.5f,ruhig:true);f.Wirke(4);RpT(f,20);m.Fall(f.p.schild>f.fx.hp*.25f&&z.verlangsamt>1&&f.SkNebel>2,"Rauchhülle schützt, bremst und legt Nebel","Schild "+f.p.schild+" von "+f.fx.hp+", Nebel "+f.SkNebel.ToString("F1")+" s");
 }
 static void SkpWege(Kampfmessung m){
  {
   var f=SkpFrisch(2,out var n);var z=n.Gegner(2,1.6f,ruhig:true);void Halt(){z.hp=z.max=1e6f;z.starr=9;z.alarm=6;f.k.gefahr=1;f.p.hp=f.fx.hp;}
   string t="";bool gut=true;for(int i=1;i<=6;i++){Array.Clear(f.p.cd,0,7);f.p.kunst=-1;f.Wirke(0,z.ort,null,true,z.id);RpT(f,24,Halt);gut&=f.Giftstufen(z)==Min(i,5);t+=f.Giftstufen(z)+" ";}
   float Tropft(int takte){float s=0;for(int i=0;i<takte;i++){Halt();f.Tick(Fahrt.Takt);f.ausgabe.Clear();s+=1e6f-z.hp;}return s/f.fx.kraft;}
   float ruhig=Tropft(240);f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.p.fokus=f.fx.fokus;f.Schatten=80;f.Wirke(2,z.ort,null,true,z.id);RpT(f,24,Halt);float schub=Tropft(225);RpT(f,500,Halt);
   m.Fall(gut&&ruhig>1.8f&&schub>ruhig*1.5f&&f.Giftstufen(z)==0,"Gift: fünf Stufen, aus dem Schatten doppelt so schnell, läuft ab","Stufen "+t+", 4 s ruhig "+ruhig.ToString("F1")+", im Schub "+schub.ToString("F1"));
   z=n.Gegner(2,1.6f,ruhig:true);z.hp=z.max=60;f.p.kunst=-1;Array.Clear(f.p.cd,0,7);f.k.gegner.RemoveAll(q=>q!=z);z.hp=f.fx.kraft*1.2f;f.Wirke(0,z.ort,null,true,z.id);for(int i=0;i<500&&z.hp>0;i++){f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();}RpT(f,2);m.Fall(z.hp<=0&&f.Giftstufen(z)==0,"Gift kann töten und endet mit dem Gegner","Leben "+z.hp);
  }
  {
   float Rest(int weg,float nebel){var f=SkpFrisch(weg,out var n);var z=n.Gegner(2,1.6f,ruhig:true);float s=0;if(nebel>0){f.Wirke(4);RpT(f,14);}for(int i=0;i<20;i++){f.p.hp=f.fx.hp;f.p.schild=0;f.p.hueter=0;f.Leiden(20,z);s+=f.fx.hp-f.p.hp;}f.ausgabe.Clear();return s;}
   float voll=Rest(1,0),tanz=Rest(3,0),nebel=Rest(3,1);m.Fall(Abs(tanz/voll-.9f)<.06f&&Abs(nebel/voll-.75f)<.07f,"Nebeltanz: 1 von 10 Schlägen geht ins Leere, im Nebel 1 von 4","Schaden "+(100*tanz/voll).ToString("F0")+" %, im Nebel "+(100*nebel/voll).ToString("F0")+" %");
  }
  {
   var f=SkpFrisch(3,out var n);var z=n.Gegner(2,5,ruhig:true);z.alarm=6;bool a=f.RolleWirken(0,z.id);SkpBereit(f,0);bool b=f.RolleWirken(1);f=SkpFrisch(1,out n);z=n.Gegner(2,2.5f,ruhig:true);z.alarm=6;z.gesang=1;z.brechbar=true;bool c=f.RolleWirken(0,z.id);SkpBereit(f,0);bool d=f.RolleWirken(1,z.id);
   m.Fall(a&&b&&c&&d,"Rollenkünste wirken","Anlocken "+a+", Pfiff "+b+", Knaufschlag "+c+", Kniekehle "+d);
   SkpBereit(f,80);f.Wirke(5,z.ort,null,true,z.id);RpT(f,30);int offen=f.k.klingenschnitte.Count;f.AlteWirkungenEntfernen();m.Fall(offen>0&&f.k.klingenschnitte.Count==0&&f.Schatten==0,"Wechsel des Weges löscht offene Schnitte","vorher "+offen);
  }
 }
 static void SkpHedda(Kampfmessung m){
  const int K=Schattenlehre.Klasse;var f=KpFertig(K,1).f;KpHeim(f);var l=f.AktiveLehre;var o=f.AusbilderOrt(K,out var blick);float nah=99;for(int k=0;k<Klassentafel.Anzahl;k++)if(k!=K&&Klassentafel.Alle[k].Fertig&&Klassentafel.Alle[k].Ausbilder!=null)nah=Min(nah,Vector2.Distance(o,f.AusbilderOrt(k,out _)));bool gut=f.g.Frei(o,.35f,false)&&nah>1.2f;f.p.ort=o+blick*1.4f;
  for(int s=4;s<7;s++){l.schritt=s;l.gelehrt=false;f.k.zeit+=1;f.ausgabe.Clear();gut&=f.AusbilderTat()&&l.gelehrt&&f.ausgabe.Exists(a=>a.text!=null&&a.text.Contains(Schattenlehre.Schritt[s]));}
  m.Fall(gut,"Ausbilderin Hedda weist die Schritte 5 bis 7 ein","nächster Ausbilder "+nah.ToString("F1")+" m");
 }
 static void SkpBegleiter(Kampfmessung m){
  int sunna=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==Schattenlehre.Klasse&&a.Rolle==Rolle.Tank),falko=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==Schattenlehre.Klasse&&a.Rolle==Rolle.Nah);if(sunna<0||falko<0){m.Fall(false,"Schattenklingen als Begleiter","Einträge fehlen");return;}
  var n=KpFertig(0,1);var f=n.f;RpGruppe(f,sunna,5,falko);var z=n.Gegner(2,5,ruhig:true);z.hp=z.max=1e6f;bool nebel=false;int gift=0;
  for(int i=0;i<1500;i++){f.k.gefahr=1;z.alarm=6;z.starr=9;f.p.hp=f.fx.hp;foreach(var c in f.s.gruppe)if(i%300==0)c.hp=c.max*.5f;f.Tick(Fahrt.Takt);nebel|=f.Beschirmt(1);foreach(var q in f.schattenzeichen)if(q.art=="gift")gift++;f.schattenzeichen.Clear();f.ausgabe.Clear();}
  m.Fall(nebel&&gift>5,"Sunna geht in den Nebel, Falko vergiftet","Nebel "+nebel+", Gift "+gift+" mal in 25 s");
 }
 static void SkpLaden(Kampfmessung m){
  Fahrt Neu(Chronik s)=>new Fahrt(0,0,2,6088227,s);Chronik Kopie(Fahrt q){var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(q.s));Spielstand.Teste(s,0);return s;}
  var f=SkpFrisch(2,out var n,85);var z=n.Gegner(2,1.6f,ruhig:true);z.alarm=6;f.Wirke(5,z.ort,null,true,z.id);RpT(f,30,()=>f.k.gefahr=1);float stand=f.Schatten;int offen=f.k.klingenschnitte.Count;var g=Neu(Kopie(f));
  m.Fall(offen>0&&stand>0&&Abs(g.Schatten-stand)<.01f&&g.k.klingenschnitte.Count==offen&&g.Spielweise==2&&g.AktiveLehre.schritt==f.AktiveLehre.schritt,"Schatten, offene Schnitte, Weg und Lernstand überstehen das Laden","Schatten "+stand+", offen "+offen);
  f.p.klassenstand=float.NaN;f.k.klingenschnitte.Add(null);f.k.klingenschnitte.Add(new Klingenschnitt{ort=new Vector2(float.NaN,0),r=2,kraft=1,kunst=5});f.k.klingenschnitte.Add(new Klingenschnitt{r=2,kraft=1,kunst=9});f.k.SkBereinigen();m.Fall(f.Schatten==0&&f.k.klingenschnitte.Count==offen,"Beschädigte Werte werden bereinigt, nicht abgelehnt","offen "+f.k.klingenschnitte.Count);
  var alt=KpFertig(2,1).f;string text=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(alt.s),"\"(klassenstand|klingenschnitte)\":(\\[[^\\]]*\\]|[-0-9.eE]+),?","").Replace(",}","}");bool weg=!text.Contains("klassenstand")&&!text.Contains("klingenschnitte");
  var h=JsonUtility.FromJson<Chronik>(text);Spielstand.Teste(h,0);var q2=Neu(h);RpT(q2,60);m.Fall(weg&&q2.Schatten==0&&q2.k.klingenschnitte!=null&&q2.Spielweise==1&&q2.p.hp>0,"Alter Stand ohne die neuen Felder lädt","Felder fehlten "+weg+", Weg "+q2.Spielweise);
 }
 // Jede Kunst im Bild und im Ton; die Bilder werden zusätzlich angesehen.
 IEnumerator SkpBilder(Kampfmessung m){
  var f=KpFertig(Schattenlehre.Klasse,3,9).f;Einschiffen(f);yield return null;for(int i=0;i<10;i++)Bildgang(Fahrt.Takt);var n=new Kampfmessung(f);n.Frisch(2);string t="";bool gut=true;
  foreach(int kunst in new[]{0,1,2,3,4,5}){
   f.k.gegner.Clear();skSpuren.Clear();var z=n.Gegner(2,kunst==3?4.5f:1.9f,ruhig:true);z.hp=z.max=1e6f;SkpBereit(f,0);f.p.huelle=0;for(int i=0;i<16;i++)Bildgang(Fahrt.Takt);SkpBereit(f,80);int vor=SkToene,beste=0,seit=0;f.Wirke(kunst,z.ort,null,true,z.id);bool foto=false;
   for(int i=0;i<110;i++){f.k.gefahr=1;z.starr=9;Bildgang(Fahrt.Takt);if(i%12==0)yield return null;beste=Max(beste,SkDreiecke);if(f.p.gesendet)seit++;if(!foto&&seit==(kunst==4?22:kunst==5?20:6)){foto=true;Foto("Schatten"+kunst,1440,900);}}
   bool ton=SkToene>vor,bild=kunst<2||beste>0;gut&=foto&&ton&&bild;t+=f.Titel(kunst)+" "+beste+(foto?"":" OHNE BILD")+(ton?"":" STUMM")+"  ";
  }
  f.WeiseWaehlen(2);foreach(var art in SkTonarten){float e=0;var x=SkWelle(art);foreach(float a in x)e+=a*a;e=Sqrt(e/x.Length);bool ok=e>.02f&&!float.IsNaN(e);gut&=ok;if(!ok)t+=" Ton "+art+" "+e;}
  m.Fall(gut,"Jede Kunst ist zu sehen und zu hören","Dreiecke: "+t);float laut=0;foreach(var a in skQuellen)if(a)laut=Max(laut,a.volume);m.Fall(ton.stumm&&skQuellen[0]&&laut==0,"Stummgeschaltet bleibt jede Kunst lautlos","stumm "+ton.stumm+", lauteste Quelle "+laut);f.RolleWaehlen("krieger");for(int i=0;i<150;i++)Bildgang(Fahrt.Takt);m.Fall(SkDreiecke==0,"Nach dem Klassenwechsel ist der Schatten fort","Dreiecke "+SkDreiecke);
 }
}
}
