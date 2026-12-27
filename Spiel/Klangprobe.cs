using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O71: --klangprobe [--klangteil rechnung|orte|flut|treffer|musik|vorspann]. Nimmt den echten Spielton mit AudioRenderer auf
// (bildgenau, der Lautsprecher bleibt den ganzen Lauf über abgetrennt) und schreibt WAV, Pegelspur und für Flut und Vorspann Filmbilder.
public partial class Ablauf {
 sealed class Tonband:IDisposable {
  readonly string pfad;readonly BinaryWriter w;long werte;public float Spitze,Quadrat;public int Zahl;public static readonly int Rate=AudioSettings.outputSampleRate;public float Zeit=>werte/2f/Rate;
  public Tonband(string pfad){this.pfad=pfad;w=new BinaryWriter(File.Create(pfad));w.Write(new byte[44]);}
  public void Nimm(){int n=AudioRenderer.GetSampleCountForCaptureFrame();if(n<=0)return;using var d=new NativeArray<float>(n*2,Allocator.Temp);AudioRenderer.Render(d);foreach(float x in d){Spitze=Max(Spitze,Abs(x));Quadrat+=x*x;Zahl++;w.Write((short)(Clamp(x,-1,1)*32000));}werte+=n*2;}
  public float Abschnitt(){float r=Zahl==0?0:Sqrt(Quadrat/Zahl);Quadrat=0;Zahl=0;return r;}
  public void Dispose(){void T(string s){foreach(char c in s)w.Write((byte)c);}w.Seek(0,SeekOrigin.Begin);T("RIFF");w.Write((int)(36+werte*2));T("WAVEfmt ");w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(Rate);w.Write(Rate*4);w.Write((short)4);w.Write((short)16);T("data");w.Write((int)(werte*2));w.Dispose();}
 }
 static float Db(float r)=>20*Log10(Max(1e-6f,r));
 IEnumerator Klangprobe(){
  string nur=Arg("--klangteil","");bool Teil(string n)=>nur==""||nur==n;bool gut=true;var de=CultureInfo.InvariantCulture;
  void Fall(bool ok,string was,string wert){gut&=ok;Log("Klangprobe | "+(ok?"ok":"ABWEICHUNG")+" | "+was+" | "+wert);}
  if(Teil("rechnung")){
   var uhr=System.Diagnostics.Stopwatch.StartNew();string schwach="";
   foreach(var l in new[]{Tonwerk.Schleifen,Tonwerk.Einzelne})foreach(string n in l){var s=Tonwerk.Rechne(n);float m=0,q=0;foreach(float x in s.d){if(float.IsNaN(x))schwach+=" "+n+" NaN";m=Max(m,Abs(x));q+=x*x;}if(m>.81f||m<.5f||Db(Sqrt(q/s.d.Length))<-32)schwach+=" "+n+" "+m.ToString("F2",de);}
   Fall(schwach=="","Klänge gerechnet, ausgesteuert, ohne Ausreißer",(schwach==""?Tonwerk.Schleifen.Length+" Schleifen, "+Tonwerk.Einzelne.Length+" Einzelklänge":schwach)+", "+uhr.ElapsedMilliseconds+" ms");
   // Reihenfolge bei jeder Vorlaufzeit: Grollen, Glocke, Stille, Wasser, und erst danach ist die Flut da.
   foreach(float v in new[]{12f,45f,Flutklang.Vorlauf}){
    float gr=-1,gl=-1,st=-1,wa=-1;for(float r=v+5;r>=0;r-=.02f){var l=Flutlage.Naht(r,v);if(gr<0&&Flutklang.Grollen(l)>.08f)gr=r;if(gl<0&&Flutklang.Glocke(l)>0)gl=r;if(st<0&&Flutklang.Leben(l)<.5f)st=r;if(wa<0&&Flutklang.Wasser(l)>.02f)wa=r;}
    Fall(gr>gl&&gl>st&&st>wa&&wa>v*.2f,"Reihenfolge bei "+v+" s Vorlauf",$"Grollen {gr.ToString("F1",de)} s, Glocke {gl.ToString("F1",de)} s, Stille {st.ToString("F1",de)} s, Wasser {wa.ToString("F1",de)} s vor der Ankunft");
   }
   Fall(Flutklang.Grollen(default)==0&&Flutklang.Wasser(default)==0&&Flutklang.Leben(default)==1&&Flutklang.Glocke(default)==0,"Ohne Flut kein falscher Alarm","alles aus");
  }
  if(nur=="rechnung"){Application.Quit(gut?0:2);yield break;}
  Bereit();
  // Jemand sitzt am PC: Die Umleitung läuft vom ersten bis zum letzten Bild, erst danach darf die Stummschaltung weg.
  if(!AudioRenderer.Start()){Log("Klangprobe | ABWEICHUNG | Tonumleitung nicht möglich, Lauf bleibt stumm");Application.Quit(2);yield break;}
  ton.stumm=false;const float D=.05f;Time.captureDeltaTime=D;var f=new Fahrt(0,0,2,6088227);f.s.einweisung=Einweisung.Entschieden;f.s.art=1;f.s.herkunft=2;f.s.stil=2;f.s.ausruestungsRolle=Ausruestungsprofile.Krieger;Einschiffen(f);yield return null;fenster="";
  var g=f.g;Tonband band=null;Texture2D bild=null;RenderTexture zg=null;string ordner=null;int nr=0;(Vector3 ort,Vector3 blick)? stativ=null;var spur=new List<string>();
  void Verwirf(){int n=AudioRenderer.GetSampleCountForCaptureFrame();if(n<=0)return;using var d=new NativeArray<float>(n*2,Allocator.Temp);AudioRenderer.Render(d);}
  void Ruhe(){f.Heile(f.fx.hp);f.k.gefahr=0;foreach(var m in f.k.gegner){m.alarm=0;m.reiz=false;}}
  void Filmbild(){if(ordner==null)return;zg??=new RenderTexture(1280,720,24);bild??=new Texture2D(1280,720,TextureFormat.RGB24,false);var lage=cam.transform.position;var dreh=cam.transform.rotation;float fov=cam.fieldOfView;if(stativ.HasValue){cam.transform.position=stativ.Value.ort;cam.transform.LookAt(stativ.Value.blick);cam.fieldOfView=46;}cam.targetTexture=zg;hain?.Sicht(cam);cam.Render();cam.transform.SetPositionAndRotation(lage,dreh);cam.fieldOfView=fov;RenderTexture.active=zg;bild.ReadPixels(new Rect(0,0,1280,720),0,0);RenderTexture.active=null;cam.targetTexture=null;File.WriteAllBytes(Path.Combine(ordner,(nr++).ToString("D5")+".jpg"),bild.EncodeToJPG(88));}
  void Film(string n){ordner=Path.Combine(report,n);Directory.CreateDirectory(ordner);nr=0;}
  // Ein Bild: Spiel, Aufnahme, Filmbild. ruhig hält Gegner fern.
  IEnumerator Laufe(float sek,bool ruhig=true,Action<float> je=null){for(float t=0;t<sek-1e-4f;t+=D){if(ruhig)Ruhe();je?.Invoke(t);Bildgang(D);if(band!=null)band.Nimm();else Verwirf();Filmbild();yield return null;}}
  void Stelle(Vector2 q,float stunde){f.Stopp();f.p.ort=g.Nahe(q,.4f,true,q);f.p.hueter=2;if(stunde>=0)f.DorfProbeUhr(stunde);umgebungBis=0;}
  float wart=Time.realtimeSinceStartup;while((!Tonlager.Fertiggerechnet||!klangwelt.Bereit)&&Time.realtimeSinceStartup-wart<240){Ruhe();Bildgang(D);Verwirf();yield return null;}
  Fall(klangwelt!=null&&klangwelt.Bereit,"Klänge im Spiel bereit",(Time.realtimeSinceStartup-wart).ToString("F1",de)+" s, "+Tonlager.Zahl+" Klänge, Ausgabe "+Tonband.Rate+" Hz");
  // Der dichteste Wald und das nächste Ufer, aus der Karte gesucht
  Vector2 wald=g.zones[0].P,ufer=new Vector2(76,64);int baum=0;var baeume=new List<Hain.Baumstelle>();for(int x=-120;x<=120;x+=12)for(int z=-150;z<=110;z+=12){var q=new Vector2(x,z);if(Vector2.Distance(q,g.zones[0].P)<60||!g.Frei(q,.4f,true))continue;hain.SammleBaeume(q,15,baeume,30);if(baeume.Count>baum){baum=baeume.Count;wald=q;}}
  for(float r=14;r<24;r+=.5f){var q=new Vector2(76-r,64);if(g.Frei(q,.4f,true)){ufer=q;break;}}
  if(Teil("orte")){
   f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");
   IEnumerator Bis(float sek,Func<bool> da){for(float t=0;t<sek&&!da();t+=.1f){Ruhe();f.Tick(.1f);f.ausgabe.Clear();if((int)(t*10)%20==0)yield return null;}}
   yield return Bis(150,()=>f.Dorfkette!=null);f.p.ort=g.zones[0].P;f.DorfProbeUhr(10);yield return Laufe(.5f);yield return Bis(300,()=>f.KornVorgang(Fahrt.MuellerPerson)!=null);
   Vector2 schmiede=schmiedewacht!=null&&schmiedewacht.SchmiedAktiv?Karte(schmiedewacht.SchmiedOrt.position):g.zones[0].P,muehle=f.Wirtschaft.Platz(1);
   var orte=new (string name,Vector2 ort,float stunde,string soll)[]{("Mühle",muehle+Vector2.up*1.5f,-1,"mahlstein"),("Dorf mittags",g.zones[0].P,12.5f,"dorf"),("Schmiede",schmiede+Vector2.up*2,10.5f,"glut"),("Wald morgens",wald,7,"wald"),("Ufer abends",ufer,20.2f,"ufer"),("Wald nachts",wald,1,"grillen"),("Dorf nachts",g.zones[0].P,1.5f,"grillen")};
   musikProbe=ton.musik;ton.musik=0;band=new Tonband(Path.Combine(report,"orte.wav"));float alt=-1,sprung=0;
   foreach(var o in orte){
    Stelle(o.ort,o.stunde);int tiere=klangwelt.Tiere;float groesst=0;yield return Laufe(4);band.Abschnitt();yield return Laufe(11,true,t=>{float p=o.soll=="ufer"?klanglaub.Uferpegel:klangwelt.Pegel(o.soll);if(alt>=0)sprung=Max(sprung,Abs(p-alt));alt=p;groesst=Max(groesst,p);if(o.name=="Mühle"){f.p.ort=g.Nahe(muehle+Vector2.up*1.5f,.4f,true,muehle);}});alt=-1;
    string b="";foreach(string n in new[]{"wald","grillen","dorf","glut","mahlstein","regen"})if(klangwelt.Pegel(n)>.01f)b+=" "+n+" "+klangwelt.Pegel(n).ToString("F2",de);
    bool still=o.soll=="grillen"&&Weltzeit.Zeit(f.k.zeit)==Jahreszeit.Winter; // Jeder Ort stellt die Uhr einen Tag vor; Winternächte sind ohne Grillen.
    Fall((still?klangwelt.Pegel("grillen")<.01f:groesst>.03f)&&(!o.name.StartsWith("Dorf")||klanglaub.Uferpegel<.01f),"Ort "+o.name,"ab "+(band.Zeit-15).ToString("F0",de)+" s | Pegel "+Db(band.Abschnitt()).ToString("F1",de)+" dB |"+b+" | Tierstimmen "+(klangwelt.Tiere-tiere)+(klangwelt.LetztesTier==""?"":", zuletzt "+klangwelt.LetztesTier)+" | Bäume "+klangBaeume.Count+" | Ufer "+klanglaub.Uferpegel.ToString("F2",de)+" | "+Weltzeit.Datum(f.k.zeit)+" "+draussen.temperatur.ToString("F1",de)+" °C | höchster Pegel "+groesst.ToString("F2",de));
   }
   Fall(sprung<.06f,"Weiche Übergänge","größter Sprung je Bild "+sprung.ToString("F3",de));band.Dispose();band=null;ton.musik=musikProbe;
   foreach(int gebiet in new[]{0,1,3}){
    var f2=new Fahrt(0,0,gebiet,6088227);if(gebiet==3)f2.MuehleBetreten(0,true);f=f2;g=f.g;Einschiffen(f);yield return null;fenster="";ton.musik=0;band=new Tonband(Path.Combine(report,"gebiet"+gebiet+".wav"));yield return Laufe(5);band.Abschnitt();yield return Laufe(9);
    string soll=gebiet==1?"brandung":"stollen";Fall(klangwelt.Pegel(soll)>.05f,"Gebiet "+gebiet,soll+" "+klangwelt.Pegel(soll).ToString("F2",de)+" | Pegel "+Db(band.Abschnitt()).ToString("F1",de)+" dB");band.Dispose();band=null;ton.musik=musikProbe;
   }
   f=new Fahrt(0,0,2,6088227);f.s.einweisung=Einweisung.Entschieden;f.s.stil=2;f.s.ausruestungsRolle=Ausruestungsprofile.Krieger;Einschiffen(f);g=f.g;yield return null;fenster="";
  }
  if(Teil("flut")){
   // Ein Ereignis, wie es die Welt später auslösen kann: Quelle setzen, der Rest folgt von selbst.
   const float vorlauf=45;float rest=vorlauf+8,stand=0;var davor=new Vector2(1.5f,38);var hin=(g.zones[0].P-davor).normalized;Stelle(davor+hin*7.5f,16.6f);
   var wasser=Szenenflut.Versuche();float boden=g.Hoehe(f.p.ort),sichtbarAb=-1;versteckt=true;var druckAlt=film.druck;film.druck=null;
   Vector2 tief=f.p.ort;for(int i=0;i<32;i++)for(float r=15;r<60;r+=5){var q=f.p.ort+Fahrt.Richtung(i*PI/16)*r;if(g.Hoehe(q)<g.Hoehe(tief))tief=q;}
   f.FlutQuelle=()=>Flutlage.Naht(rest,vorlauf,stand,1,tief);f.p.winkel=f.p.richtung=Fahrt.Winkel(hin);{var a=g.Szene(davor,1.9f);var b=new Vector3(hin.x,0,-hin.y);stativ=(a+b*1.2f,a+b*14+Vector3.down*.6f);}yield return Laufe(3);
   Film("flut");band=new Tonband(Path.Combine(report,"flut.wav"));int gl=klangwelt.Glocken;float ersteGlocke=-1,grollenAb=-1,stilleAb=-1,wasserAb=-1;float vorherDb=0,mitteDb=0,ankunftDb=0;spur.Clear();
   yield return Laufe(vorlauf+8+17,true,t=>{
    rest-=D;if(rest<0)stand=Min(1,stand+D/9);
    float h=boden-3.2f+SmoothStep(0,1,InverseLerp(5,-9,rest))*3.75f;if(rest<5){wasser?.Stellen(stativ.Value.ort,h,.7f,.6f);if(sichtbarAb<0)sichtbarAb=rest;}
    if(ersteGlocke<0&&klangwelt.Glocken>gl)ersteGlocke=rest;if(grollenAb<0&&klangwelt.Pegel("flutgrollen")>.08f)grollenAb=rest;if(stilleAb<0&&klangwelt.Leben<.5f)stilleAb=rest;if(wasserAb<0&&klangwelt.Pegel("flutwasser")>.02f)wasserAb=rest;
    if((int)(t/D)%20==19){float p=Db(band.Abschnitt());if(rest>vorlauf+.5f)vorherDb=p;if(rest<17&&rest>15.9f)mitteDb=p;if(rest<0&&rest>-3)ankunftDb=ankunftDb==0?p:Max(ankunftDb,p);spur.Add($"{rest.ToString("F1",de)};{p.ToString("F1",de)};{klangwelt.Pegel("flutgrollen").ToString("F3",de)};{klangwelt.Leben.ToString("F2",de)};{klangwelt.Pegel("flutwasser").ToString("F3",de)};{klangwelt.Glocken-gl};{ton.Schichtpegel(1).ToString("F3",de)}");}
   });
   File.WriteAllText(Path.Combine(report,"flut.csv"),"rest;dB;grollen;leben;wasser;glocken;musikflut\n"+string.Join("\n",spur));band.Dispose();band=null;ordner=null;stativ=null;
   Fall(grollenAb>ersteGlocke&&ersteGlocke>stilleAb&&stilleAb>wasserAb&&wasserAb>sichtbarAb,"Flut zuerst hören, dann sehen",$"Grollen {grollenAb.ToString("F1",de)} s, Glocke {ersteGlocke.ToString("F1",de)} s, Stille {stilleAb.ToString("F1",de)} s, Wasser hörbar {wasserAb.ToString("F1",de)} s, Wasser sichtbar {sichtbarAb.ToString("F1",de)} s vor der Ankunft");
   Fall(ankunftDb>vorherDb+6&&ankunftDb>mitteDb+2.5f,"Lauter bis zur Ankunft",$"vorher {vorherDb.ToString("F1",de)} dB, 16 s davor {mitteDb.ToString("F1",de)} dB, Ankunft {ankunftDb.ToString("F1",de)} dB, Glockenschläge {klangwelt.Glocken-gl}");
   f.FlutQuelle=null;wasser?.Dispose();yield return Laufe(20);Fall(klangwelt.Pegel("flutwasser")<.01f&&klangwelt.Leben>.9f,"Danach kehrt das Leben zurück","Leben "+klangwelt.Leben.ToString("F2",de));versteckt=false;film.druck=druckAlt;
  }
  if(Teil("treffer")){
   ton.musik=0;var m=new Kampfmessung(f);band=new Tonband(Path.Combine(report,"treffer.wav"));int alle=0;string text="";
   foreach(var (rolle,stil) in new[]{(Ausruestungsprofile.Krieger,2),(Ausruestungsprofile.Bogen,1),(Ausruestungsprofile.Magie,0),("glockenhueter",2),("flutrufer",0)}){
    f.s.ausruestungsRolle=rolle;var gehoert=new HashSet<AudioClip>();
    foreach(int k in new[]{4,2,8,0}){m.Frisch(stil);f.s.ausruestungsRolle=rolle;var z=m.Gegner(k,3,ruhig:true);z.hp=z.max=100000;yield return Laufe(.5f,false);
     for(int i=0;i<2;i++){int vor=ton.Treffertoene;f.Treffer(z,.2f,0xffffff);f.p.hueter=5;yield return Laufe(.6f,false);if(ton.Treffertoene==vor+1)alle++;}
     foreach(var q in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))if(q.clip&&q.clip.name.StartsWith("Ton.treffer"))gehoert.Add(q.clip);}
    text+=" "+rolle+" "+Treffertoene.Fuer(rolle,stil);
   }
   var paare=new HashSet<string>();for(int gebiet=0;gebiet<4;gebiet++)for(int k=0;k<12;k++)paare.Add(Treffertoene.Von(gebiet,k).ToString());
   Fall(alle==40&&paare.Count==6,"Treffertöne nach Waffe und Stoff",alle+" von 40 Treffern mit eigenem Ton |"+text+" | Stoffe "+string.Join(", ",paare));band.Dispose();band=null;ton.musik=musikProbe>0?musikProbe:.72f;
  }
  if(Teil("musik")){
   var m=new Kampfmessung(f);f.s.ausruestungsRolle=Ausruestungsprofile.Krieger;m.Frisch(2);band=new Tonband(Path.Combine(report,"musik.wav"));float ruhig=0,klein=0,gross=0;yield return Laufe(12);float ruhigDb=Db(band.Abschnitt());ruhig=ton.Schichtpegel(0);
   IEnumerator Kampf(int zahl){for(int i=0;i<zahl;i++){var z=m.Gegner(4+i%3,5+i,ruhig:true);z.hp=z.max=100000;}yield return Laufe(13,false,t=>{f.k.gefahr=2;f.Heile(f.fx.hp);foreach(var z in f.k.gegner){z.alarm=3;z.warten=5;}});}
   yield return Kampf(1);klein=ton.Schichtpegel(0);yield return Kampf(4);gross=ton.Schichtpegel(0);band.Abschnitt();yield return Laufe(6,false,t=>{f.k.gefahr=2;f.Heile(f.fx.hp);foreach(var z in f.k.gegner){z.alarm=3;z.warten=5;}});float kampfDb=Db(band.Abschnitt());f.k.gegner.Clear();yield return Laufe(14);
   Fall(ruhig==0&&klein>.01f&&gross>klein*1.3f&&kampfDb>ruhigDb+3&&ton.Schichtpegel(0)<.02f,"Musik wächst mit dem Kampf",$"wandern {ruhig.ToString("F3",de)}, ein Gegner {klein.ToString("F3",de)}, fünf {gross.ToString("F3",de)}, danach {ton.Schichtpegel(0).ToString("F3",de)} | gehört {ruhigDb.ToString("F1",de)} dB, im Kampf {kampfDb.ToString("F1",de)} dB");
   Fall(Klang.Wanderatem(10)==1&&Klang.Wanderatem(230)<.2f&&Klang.Wanderatem(275)==1,"Musik ruht beim Wandern","Lied 192 s, Ruhe 78 s");band.Dispose();band=null;
  }
  if(Teil("vorspann")){
   f=Szenenfigur();Einschiffen(f);yield return null;fenster="";for(int i=0;i<10;i++){Bildgang(D);yield return null;}
   SzeneBeginnen(Vorspann());Film("vorspann");band=new Tonband(Path.Combine(report,"vorspann.wav"));float vorBild=-1,t0=0;spur.Clear();int gl=klangwelt.Glocken;
   while(szene!=null&&t0<36){Bildgang(D);band.Nimm();Filmbild();t0+=D;var e=Szenenbild;if(vorBild<0&&klangwelt.Pegel("flutgrollen")>.05f)vorBild=t0;if(((int)(t0/D+.5f))%20==0)spur.Add($"{t0.ToString("F1",de)};{e?.name};{Db(band.Abschnitt()).ToString("F1",de)};{klangwelt.Pegel("flutgrollen").ToString("F3",de)};{klangwelt.Pegel("flutwasser").ToString("F3",de)};{klangwelt.Glocken-gl}");yield return null;}
   File.WriteAllText(Path.Combine(report,"vorspann.csv"),"zeit;bild;dB;grollen;wasser;glocken\n"+string.Join("\n",spur));band.Dispose();band=null;ordner=null;
   Fall(vorBild>0&&vorBild<4,"Vorspann: Grollen vor dem ersten Flutbild","ab "+vorBild.ToString("F1",de)+" s, Flutbild ab 5 s");
  }
  Time.captureDeltaTime=0;ZumTitel();Fall(klangwelt==null&&ton.Flut==0,"Beim Verlassen aufgeräumt","Titel");
  Log("Klangprobe | Ergebnis | "+(gut?"alles in Ordnung":"Abweichung"));ton.stumm=true;Application.Quit(gut?0:2);
 }
 float musikProbe;
}
}
