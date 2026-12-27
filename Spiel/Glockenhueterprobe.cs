using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Glockenhueterprobe (K2): Klang und Nachhall, Künste, drei Wege, Ausbilder, Begleiter, Speichern und Laden, Gruppe, Bild und Ton.
// Lernweg, Talentbäume und Alltag allein prüft die Klassenprobe für jede Klasse. --glockenhueterprobe, in Teilen --nurregeln, --nurkampf, --nurbilder.
public partial class Ablauf {
 IEnumerator Glockenhueterprobe(){
  Bereit();const int K=Glockenlehre.Klasse;var m=new Kampfmessung(new Fahrt(0,0,2,6088227));
  bool regeln=Flag("--nurregeln"),kampf=Flag("--nurkampf"),bilder=Flag("--nurbilder"),alles=!regeln&&!kampf&&!bilder;
  if(alles||regeln){GkKlang(m);yield return null;GkKuenste(m);yield return null;GkWege(m);yield return null;GkAusbilder(m);GkBegleiter(m);yield return null;GkLaden(m);yield return null;}
  if(alles||kampf){
   for(int w=1;w<=3;w++){int siege=0;string t="";for(int i=0;i<4;i++){var a=RpKampf(K,w,"voll",71+w*5+i);if(a.sieg)siege++;t+=(i>0?" || ":"")+a.text;yield return null;}m.Fall(siege>=3,"Vollständige Gruppe gewinnt mindestens drei von vier Kämpfen mit "+Klassentafel.Name(K,w),siege+"/4 · "+t);}
   var o=RpKampf(K,3,"ohneHeiler",91);m.Fall(o.verloren,"Gegenprobe: ohne Heiler verliert die Gruppe",o.text);
  }
  if(alles||bilder)yield return GkBilder(m);
  Log("Glockenhueterprobe | Ergebnis | Fälle "+(m.faelle-m.fehler)+"/"+m.faelle);Application.Quit(m.fehler==0?0:2);
 }
 static Fahrt GkFrisch(int weg,out Kampfmessung n,float klang=0){n=KpFertig(Glockenlehre.Klasse,weg);n.f.Klang=klang;n.f.k.nachklaenge.Clear();return n.f;}
 static void GkBereit(Fahrt f,float klang){f.p.kunst=-1;f.p.danach=-1;Array.Clear(f.p.cd,0,7);Array.Clear(f.p.rollencd,0,4);f.p.fokus=f.fx.fokus;f.p.folge=0;f.p.stufe=0;f.Klang=klang;f.k.gefahr=1;f.k.nachklaenge.Clear();}
 // Mittlerer Schaden einer Kunst am stillen Ziel samt Nachhall, in Schlagkraft; gleiche Würfe je Reihe.
 static float GkKunst(Fahrt f,Wache z,int kunst,float klang,int mal=16){
  f.s.seed=4711;float sum=0;var ort=z.ort;for(int i=0;i<mal;i++){
   GkBereit(f,klang);f.GlockEntfernen();z.hp=z.max=1e6f;f.Wirke(kunst,z.ort,null,true,z.id);
   for(int t=0;t<240;t++){f.p.hp=f.fx.hp;z.ort=ort;z.starr=9;z.alarm=6;f.k.gefahr=1;f.Tick(Fahrt.Takt);f.ausgabe.Clear();f.glockzeichen.Clear();}sum+=1e6f-z.hp;
  }
  z.hp=1e6f;return sum/mal/f.fx.kraft;
 }
 static void GkKlang(Kampfmessung m){
  var f=GkFrisch(1,out var n);var w=f.Werk;string t="";foreach(float x in new[]{0f,39,40,79,80,100}){f.Klang=x;t+=w.Kraftlage(f)+" ";}
  m.Fall(t=="Stumm Stumm Anklang Anklang Vollklang Vollklang "&&w.Kraftmarken.Length==2&&w.EigeneKraft,"Anzeige nennt die Lage an den Grenzen richtig",t);
  var z=n.Gegner(2,1.6f,ruhig:true);GkBereit(f,0);f.Wirke(0,z.ort,null,true,z.id);RpT(f,40,()=>{z.starr=9;f.k.gefahr=1;});float eins=f.Klang;GkBereit(f,0);z.ort=f.p.ort+Vector2.up*9;f.Wirke(0,f.p.ort-Vector2.up*3,null,true);RpT(f,40,()=>f.k.gefahr=1);
  z.ort=f.p.ort+Vector2.up*1.6f;m.Fall(Abs(eins-Glockenlehre.KlangTreffer)<.1f&&f.Klang==0,"Nur Treffer sammeln Klang","Treffer "+eins.ToString("F0")+", daneben "+f.Klang.ToString("F0"));
  bool gut=true;t="";foreach(int i in new[]{2,3,4,5})foreach(var (klang,soll) in new[]{(39f,0),(40f,1),(100f,2)}){
   GkBereit(f,klang);int vor=f.nachhalle;f.Wirke(i,z.ort,null,true,z.id);RpT(f,240,()=>{z.hp=z.max=1e6f;z.starr=9;z.alarm=6;f.k.gefahr=1;f.p.hp=f.fx.hp;});int hall=f.nachhalle-vor;gut&=hall==soll;if(hall!=soll)t+=f.Titel(i)+" bei "+klang+": "+hall+" ";}
  m.Fall(gut,"Ab 40 Klang ein Nachhall, ab 80 zwei, bei jeder großen Kunst",t==""?"alle zwölf Fälle":t);
  f.k.gegner.Clear();f.Klang=100;f.k.gefahr=0;RpT(f,780,()=>f.k.gefahr=0);m.Fall(f.Klang==0,"In Ruhe verklingt die Glocke","nach 13 s "+f.Klang);
  var l=f.AktiveLehre;l.schritt=3;f.Klang=0;f.KlangDazu(50);m.Fall(f.Klang==0,"Vor der Einweisung schwingt die Glocke nicht","Klang "+f.Klang);
 }
 static void GkKuenste(Kampfmessung m){
  var f=GkFrisch(3,out var n);var z=n.Gegner(2,1.7f,ruhig:true);string t="";bool gut=true;
  foreach(int i in new[]{0,1,2,3,5}){float leer=GkKunst(f,z,i,0),voll=i>1?GkKunst(f,z,i,100):0;gut&=leer>.5f&&(i<2||voll>leer*1.35f);t+=(t==""?"":", ")+f.Titel(i)+" "+leer.ToString("F1")+(i>1?" (voll "+voll.ToString("F1")+")":"");}
  m.Fall(gut,"Alle Angriffskünste treffen, Vollklang verstärkt","Schlagkraft: "+t);
  f=GkFrisch(1,out n);f.Wirke(4);for(int i=0;i<40&&f.p.schild<=0;i++)f.Tick(Fahrt.Takt);float schild=f.p.schild;m.Fall(schild>f.fx.hp*.4f&&f.p.huelle>3,"Klangwand fängt Schaden ab","Schild "+schild+" von "+f.fx.hp+" Leben");
  foreach(int i in new[]{2,3}){f=GkFrisch(3,out n);z=n.Gegner(0,1.7f);z.hp=z.max=1e5f;z.alarm=6;z.gesang=z.ansage=1.5f;f.Wirke(i,z.ort,null,true,z.id);bool aus=false;for(int j=0;j<40;j++){f.Tick(Fahrt.Takt);aus|=f.ausgabe.Exists(a=>a.art=="bricht");f.ausgabe.Clear();}m.Fall(aus&&z.starr>0,f.Titel(i)+" unterbricht schwache Gegner","starr "+z.starr.ToString("F1")+" s");}
  f=GkFrisch(3,out n);z=n.Gegner(2,2.4f,ruhig:true);var hinten=n.Gegner(2,2.4f,ruhig:true,richtung:PI);f.Wirke(1,z.ort,null,true,z.id);RpT(f,40);m.Fall(z.verlangsamt>1&&z.hp<z.max&&hinten.hp==hinten.max&&f.p.schild>0,"Handglocke bremst nur, was vorn steht","gebremst "+z.verlangsamt.ToString("F1")+" s, Schild "+f.p.schild);
 }
 static void GkWege(Kampfmessung m){
  {
   var f=GkFrisch(1,out var n);var l=new List<Wache>();for(int i=0;i<3;i++)l.Add(n.Gegner(2,1.8f,ruhig:true,richtung:i*2.1f));void Halt(){f.k.gefahr=1;f.p.hp=f.fx.hp;foreach(var q in l){q.hp=q.max=1e6f;q.starr=9;q.alarm=6;}}
   GkBereit(f,0);f.p.schild=0;f.Wirke(2);RpT(f,100,Halt);float ohne=f.p.schild;GkBereit(f,40);f.p.schild=0;f.Wirke(2);RpT(f,80,Halt);float mit=f.p.schild;
   m.Fall(ohne==0&&mit>=f.fx.hp*Glockenlehre.BollwerkSchirm*3*.95f,"Bollwerk: Nachhall legt je getroffenem Gegner Schild nach","ohne Klang "+ohne+", drei Gegner "+mit+" von "+f.fx.hp+" Leben");
   GkBereit(f,0);f.p.schild=500;f.p.huelle=5;f.p.hueter=0;f.Leiden(10,l[0]);float block=f.Klang;m.Fall(Abs(block-Glockenlehre.KlangBlockBollwerk)<.1f,"Bollwerk: Blocks bringen Klang","je Block "+block);
  }
  {
   var f=GkFrisch(2,out var n);RpGruppe(f,0,2,5,6);f.s.gruppeRuht=true;var z=n.Gegner(2,7,ruhig:true);z.alarm=6;void Nah(){f.k.gefahr=1;z.starr=9;z.alarm=6;foreach(var c in f.s.gruppe)c.ort=f.p.ort+Fahrt.Richtung(c.platz*1.5f)*2;}
   Nah();foreach(var c in f.s.gruppe)c.hp=c.max*.4f;f.p.hp=f.fx.hp*.4f;GkBereit(f,40);float v=f.s.gruppe[0].hp,ich=f.p.hp;f.Wirke(2);RpT(f,80,Nah);float soll=f.fx.hp*Glockenlehre.SegenHeilung;bool alle=true;foreach(var c in f.s.gruppe)alle&=c.hp-c.max*.4f>=soll*.95f;
   m.Fall(alle&&f.p.hp-ich>=soll*.95f,"Segen: Nachhall heilt alle in der Nähe","je Kopf "+(f.s.gruppe[0].hp-v).ToString("F0")+", Figur "+(f.p.hp-ich).ToString("F0")+", erwartet "+soll.ToString("F0"));
   var a=f.s.gruppe[1];a.hp=a.max*.2f;GkBereit(f,0);f.Anvisieren(a.platz);v=a.hp;bool ok=f.RolleWirken(0);RpT(f,80,Nah);float leise=a.hp-v,klang=f.Klang;a.hp=a.max*.2f;GkBereit(f,40);v=a.hp;ok&=f.RolleWirken(0);RpT(f,80,Nah);float laut=a.hp-v;
   m.Fall(ok&&klang>0&&Abs(laut/leise-1-Glockenlehre.SegenNachheilung)<.06f&&f.Klang==0,"Segen: Heilklang sammelt Klang und hallt nach","leise "+leise.ToString("F0")+", mit Nachhall "+laut.ToString("F0")+", Klang je Heilung "+klang.ToString("F0"));
  }
  {
   var f=GkFrisch(3,out var n);var z=n.Gegner(2,1.7f,ruhig:true);void Halt(){f.k.gefahr=1;f.p.hp=f.fx.hp;z.starr=9;z.alarm=6;z.hp=z.max=1e6f;}
   Halt();float ohne=RpMacht(f,z,0);string t="";bool gut=true;for(int i=1;i<=4;i++){GkBereit(f,40);f.Wirke(3,z.ort,null,true,z.id);RpT(f,90,Halt);int stufe=f.Gelaeutert(z);gut&=stufe==Min(i,3);t+=stufe+" ";}
   float fak=RpMacht(f,z,0)/ohne;RpT(f,440,Halt);m.Fall(gut&&Abs(fak-(1+Glockenlehre.LaeuterungHoechst*Glockenlehre.LaeuterungStufe))<.05f&&f.Gelaeutert(z)==0,"Läuterung: bis zu drei Stufen, sie laufen ab","Stufen "+t+", Schaden ×"+fak.ToString("F2")+", nach 7 s "+f.Gelaeutert(z));
   GkBereit(f,80);f.Wirke(3,z.ort,null,true,z.id);RpT(f,30,Halt);f.p.kunst=-1;int offen=f.k.nachklaenge.Count;f.AlteWirkungenEntfernen();m.Fall(offen==2&&f.k.nachklaenge.Count==0,"Wechsel des Weges löscht offene Nachhalle","vorher "+offen);
  }
  {
   var f=GkFrisch(1,out var n);var z=n.Gegner(2,5,ruhig:true);z.alarm=6;GkBereit(f,0);bool a=f.RolleWirken(0,z.id);GkBereit(f,0);bool b=f.RolleWirken(1);f=GkFrisch(3,out n);z=n.Gegner(2,2.5f,ruhig:true);z.alarm=6;z.gesang=1;z.brechbar=true;GkBereit(f,0);bool c=f.RolleWirken(0,z.id);GkBereit(f,0);bool d=f.RolleWirken(1,z.id);
   m.Fall(a&&b&&c&&d&&z.verlangsamt>3,"Rollenkünste von Bollwerk und Läuterung wirken","Anläuten "+a+", Sturmglocke "+b+", Stielstoß "+c+", Dröhnen "+d);
  }
 }
 static void GkAusbilder(Kampfmessung m){
  var f=GkFrisch(1,out _);KpHeim(f);var l=f.AktiveLehre;var o=f.AusbilderOrt(Glockenlehre.Klasse,out var blick);bool gut=f.g.Frei(o,.35f,false);f.p.ort=o+blick*1.4f;
  for(int s=4;s<7;s++){l.schritt=s;l.gelehrt=false;f.k.zeit+=1;f.ausgabe.Clear();gut&=f.AusbilderText(out _)&&f.AusbilderTat()&&l.gelehrt&&f.ausgabe.Exists(a=>a.text!=null&&a.text.Contains(Glockenlehre.Schritt[s]));}
  var h=KpFertig(2,1).f;KpHeim(h);h.AktiveLehre.schritt=4;h.AktiveLehre.gelehrt=false;h.p.ort=o+blick*1.4f;h.k.zeit+=1;gut&=h.AusbilderTat()&&!h.AktiveLehre.gelehrt;m.Fall(gut,"Ausbilder weist Glockenhüter ein, andere nicht","Abstand zum Feuer "+Vector2.Distance(o,f.g.altar.P).ToString("F1")+" m");
 }
 static void GkBegleiter(Kampfmessung m){
  int almut=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==Glockenlehre.Klasse&&a.Rolle==Rolle.Tank),ruprecht=Array.FindIndex(Anwaerter.Alle,a=>a.Klasse==Glockenlehre.Klasse&&a.Rolle==Rolle.Heiler);
  var n=KpFertig(0,2);var f=n.f;RpGruppe(f,almut,ruprecht,4,5);var z=n.Gegner(2,6,ruhig:true);z.hp=z.max=1e6f;int tank=0,heil=0;var a=f.s.gruppe[0];var b=f.s.gruppe[1];
  for(int i=0;i<2400;i++){f.k.gefahr=1;z.alarm=6;z.starr=9;f.p.hp=f.fx.hp;if(i%300==0)foreach(var c in f.s.gruppe)c.hp=c.max*.5f;float va=a.klassenstand,vb=b.klassenstand;f.Tick(Fahrt.Takt);if(a.klassenstand<va)tank++;if(b.klassenstand<vb)heil++;f.ausgabe.Clear();f.glockzeichen.Clear();}
  {bool gut=Anwaerter.Alle.Length>=15;string t="";for(int i=0;i<Anwaerter.Alle.Length;i++){var q=Anwaerter.Alle[i];var g=KpFertig(2,1).f;bool geht=g.Einladen(i);gut&=q.Weg!=null&&geht==q.Da;if(i>=10)t+=i+" "+q.Name+(q.Da?"":" (Klasse fehlt noch)")+", ";}
   gut&=Anwaerter.Alle[12].Name=="Birk"&&Anwaerter.Alle[13].Name=="Levke"&&Anwaerter.Alle[14].Name=="Tjark"&&Anwaerter.Alle[15].Name=="Sunna"&&Anwaerter.Alle[16].Name=="Falko"&&Anwaerter.Alle[17].Name=="Jannis"&&Anwaerter.Alle[18].Name=="Wiebke";m.Fall(gut,"Feste Plätze der neuen Begleiter; ohne fertige Klasse nicht einladbar",t);}
  m.Fall(almut==10&&ruprecht==11&&tank>0&&heil>0,"Almut und Ruprecht nutzen ihre Glocke im Kampf","in 40 s: Schirm "+tank+" mal, Gruppenheilung "+heil+" mal");
 }
 static void GkLaden(Kampfmessung m){
  Fahrt Neu(Chronik s)=>new Fahrt(0,0,2,6088227,s);Chronik Kopie(Fahrt q){var s=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(q.s));Spielstand.Teste(s,0);return s;}
  var f=GkFrisch(2,out var n);var z=n.Gegner(2,1.8f,ruhig:true);z.alarm=6;GkBereit(f,100);f.Wirke(3,z.ort,null,true,z.id);RpT(f,30,()=>f.k.gefahr=1);float klang=f.Klang;int offen=f.k.nachklaenge.Count;
  var g=Neu(Kopie(f));m.Fall(offen==2&&klang>0&&Abs(g.Klang-klang)<.01f&&g.k.nachklaenge.Count==offen&&g.Spielweise==2&&g.AktiveLehre.schritt==f.AktiveLehre.schritt,"Klang, offene Nachhalle, Weg und Lernstand überstehen das Laden","Klang "+klang.ToString("F0")+", offen "+offen);
  f.p.klassenstand=float.NaN;f.k.nachklaenge.Add(null);f.k.nachklaenge.Add(new Nachklang{ort=new Vector2(float.NaN,0),r=2,kraft=1});f.k.nachklaenge.Add(new Nachklang{r=2,kraft=1,ziel=9});f.k.GlockBereinigen();m.Fall(f.Klang==0&&f.k.nachklaenge.Count==offen,"Beschädigte Werte werden bereinigt, nicht abgelehnt","offen "+f.k.nachklaenge.Count);
  var alt=KpFertig(2,1).f;string text=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(alt.s),"\"(klassenstand|nachklaenge)\":(\\[[^\\]]*\\]|[-0-9.eE]+),?","").Replace(",}","}");bool weg=!text.Contains("klassenstand")&&!text.Contains("nachklaenge");
  var h=JsonUtility.FromJson<Chronik>(text);Spielstand.Teste(h,0);var q2=Neu(h);RpT(q2,60);m.Fall(weg&&q2.Klang==0&&q2.k.nachklaenge!=null&&q2.Spielweise==1&&q2.p.hp>0,"Alter Stand ohne die neuen Felder lädt","Felder fehlten "+weg+", Weg "+q2.Spielweise);
 }
 // Jede Kunst im Bild und im Ton; die Bilder werden zusätzlich angesehen.
 IEnumerator GkBilder(Kampfmessung m){
  var f=KpFertig(Glockenlehre.Klasse,3,9).f;Einschiffen(f);yield return null;for(int i=0;i<10;i++)Bildgang(Fahrt.Takt);var n=new Kampfmessung(f);n.Frisch(2);string t="";bool gut=true;
  foreach(int kunst in new[]{0,1,2,3,4,5}){
   f.k.gegner.Clear();f.k.nachklaenge.Clear();var z=n.Gegner(2,2,ruhig:true);z.hp=z.max=1e6f;GkBereit(f,100);for(int i=0;i<16;i++)Bildgang(Fahrt.Takt);GkBereit(f,100);int vor=GlockToene;f.Wirke(kunst,z.ort,null,true,z.id);
   int bild=0;for(int i=0;i<110;i++){f.k.gefahr=1;z.starr=9;Bildgang(Fahrt.Takt);if(i%12==0)yield return null;if(f.p.gesendet&&bild<3&&(bild==0||i%8==0)&&++bild==2)Foto("Glocke"+kunst,1440,900);}
   bool ton=GlockToene>vor;gut&=bild>1&&ton;t+=(kunst>0?", ":"")+f.Titel(kunst)+(bild>1?"":" OHNE BILD")+(ton?"":" STUMM");
  }
  foreach(var art in new[]{"hammer","schwer","hell","glocke","fall","nachhall","wand","klang"}){float e=0,laut=0;var x=GlockWelle(art);foreach(float a in x){e+=a*a;laut=Max(laut,Abs(a));}e=Sqrt(e/x.Length);bool ok=e>.02f&&laut<=.81f;gut&=ok;if(!ok)t+=" · Ton "+art+" "+e.ToString("F3");}
  m.Fall(gut,"Jede Kunst ist zu sehen und zu hören",t);
 }
}
}
