using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// --oberflaechenprobe --teil flicken: Zustand an Tasche und Figur, Warnung, Fenster zum Flicken allein und in der gemeinsamen Welt (O143).
public partial class Ablauf {
 IEnumerator Flickseiten(Func<string,Action,Action,IEnumerator> Seite,Action<bool,string> Soll){
  var r=fahrt;var s=r.s;void Ruhe(){r.k.gegner.Clear();r.k.gefahr=0;r.p.hp=r.fx.hp;r.p.fokus=r.fx.fokus;}
  Fenster("");s.level=12;r.Markt.muenzen=350;r.Werte(true);Ruhe();r.p.ort=r.MarktPosition(0);Soll(r.WirtschaftAktivieren()||r.Wirtschaft!=null,"Dorfwirtschaft läuft");
  void Schritt(float dt){Ruhe();r.p.hueter=1;r.Tick(dt);}
  for(int i=0;i<16000&&r.SchneiderFach==null;i++){Schritt(.1f);if(i%200==0)yield return null;}
  var fach=r.SchneiderFach;Soll(fach!=null,"Schneider im Dorf");if(fach==null)yield break;
  // Getragen: Stoff, Metall, Leder und die Waffe, alles heil
  var stuecke=new List<Fund>();for(int i=0;i<3;i++){var o=r.Wuerfle(i,2+i%2,1,-1,12);o.rollenMaske=0;s.besitz.Add(o);s.aktiv[i]=o.id;stuecke.Add(o);}
  r.Werte(true);flickAn=true;flickFahrt=null;FlickAnmelden();
  var waffe=r.Waffe;Soll(waffe!=null,"Waffe: "+(waffe==null?"keine":Fahrt.FlickName(waffe)));if(waffe==null)yield break;
  void Setze(float a,float b,float c,float w){stuecke[0].verschleiss=1-a;stuecke[1].verschleiss=1-b;stuecke[2].verschleiss=1-c;waffe.verschleiss=1-w;r.Werte();Ruhe();}
  void Weit(){Ruhe();r.p.ort=r.g.altar.P;}
  void Nah(){r.SchneiderLage(out _,out var ab);for(int i=0;i<20000&&r.DorfNahe()!=Fahrt.SchneiderPerson;i++){r.p.ort=fach.Ort+ab*.9f;if(r.DorfNahe()!=Fahrt.SchneiderPerson)Schritt(.1f);}Ruhe();}
  // Die Figur folgt sonst erst über mehrere Bilder an den neuen Platz und fehlt im Inventar
  Setze(1,1,1,1);InsBild(0,true);
  yield return Seite("flick_tasche_heil",()=>{Fenster("");Fenster("sack");ausgewaehlt=stuecke[0].id;},null);Soll(!FlickDran&&u.Steht("100 %"),"heil: nichts tritt hervor");
  Setze(.62f,.38f,.21f,.0f);
  yield return Seite("flick_tasche_bald",()=>{ausgewaehlt=stuecke[1].id;},null);Soll(FlickDran&&u.Steht("Bald flicken"),"unter 40 %: Hinweis am Stück");
  yield return Seite("flick_tasche_schwach",()=>{ausgewaehlt=stuecke[2].id;},null);
  Setze(0,.38f,.21f,0);yield return Seite("flick_tasche_durch",()=>{ausgewaehlt=stuecke[0].id;},null);Soll(u.Steht("Zählt nicht, bis es geflickt ist"),"zerschlissen: Satz am Stück");
  // Warnung: nicht im Kampf, danach je Stück einmal
  Fenster("");nachLage=false;meldungBis=0;Setze(.41f,1,1,.41f);flickWarten.Clear();flickSaetze.Clear();
  r.Abnutzen(stuecke[0],.02f,"treffer");r.Abnutzen(waffe,.02f,"schlag");r.k.gefahr=5;FlickWache();Soll(flickWarten.Count==2&&uiZeit>=meldungBis,"im Kampf schweigt die Warnung");
  Ruhe();FlickWache();Soll(uiZeit<meldungBis&&meldung.StartsWith("Bald flicken: ")&&meldung.Contains("39 %"),"nach dem Kampf einmal: "+meldung);
  string satz=meldung;Melde("Andere Meldung");FlickWache();Soll(meldung=="Andere Meldung","eine andere Meldung wird nicht verdrängt");meldungBis=0;FlickWache();Soll(meldung==satz&&uiZeit<meldungBis,"verdrängte Warnung kommt wieder");flickGezeigt=null;
  yield return Seite("flick_warnung",()=>{Ruhe();Melde(satz,9);},()=>meldungBis=0);
  flickGezeigt=null;flickSaetze.Clear();meldungBis=0;r.Abnutzen(stuecke[0],.02f,"treffer");Ruhe();FlickWache();Soll(uiZeit>=meldungBis,"weiter unten keine zweite Meldung");
  Setze(.01f,1,1,.01f);r.Abnutzen(stuecke[0],.05f,"treffer");r.Abnutzen(waffe,.05f,"schlag");Ruhe();FlickWache();string eins=meldung;meldungBis=0;FlickWache();
  Soll(eins.StartsWith("Zerschlissen: Gewand")&&meldung.Contains("Trifft schwächer, ist aber nicht verloren"),"ganz unten: "+eins+" / "+meldung);
  string stumpf=meldung;flickGezeigt=null;yield return Seite("flick_warnung_waffe",()=>{Ruhe();Melde(stumpf,9);},()=>meldungBis=0);
  // Fenster: weit weg, beim Schneider, ohne Geld, in Auftrag, fertig
  Setze(.12f,.38f,.55f,.0f);Weit();
  yield return Seite("flicken_weit",()=>{Fenster("");FlickFenster("schneider");},null);Soll(fenster=="flicken"&&flickBeruf==0,"Fenster offen");
  yield return Seite("flicken_schmied",()=>{Fenster("");FlickFenster("schmied");},null);Soll(u.Steht("Trifft schwächer, ist aber nicht verloren"),"ganz abgenutzte Waffe steht beim Schmied");
  Fenster("");Nah();Soll(r.DorfNahe()==Fahrt.SchneiderPerson,"steht beim Schneider");
  Soll(r.DorfAnsprechen()&&(fenster=="flicken"||r.DorfAnsprechen()&&fenster=="flicken")&&flickBeruf==0,"Ansprechen öffnet das Fenster: "+r.DorfRedeText);
  yield return Seite("flicken_schneider",null,null);
  var rechnung=r.FlickRechnen(r.FlickStuecke("schneider"));int preis=r.FlickEndpreis(rechnung);Soll(rechnung.was.Count==2&&preis>0,"zwei Stücke, zusammen "+preis+" Münzen");
  yield return Seite("flicken_arm",()=>{r.Markt.muenzen=Math.Max(0,preis-3);},null);Soll(u.Steht("Für alles fehlen dir 3 Münzen."),"fehlende Münzen stehen da");ProbeKlick("Alles flicken");Soll(!r.Schneider.kunde.da,"ohne Geld kein Auftrag");
  r.Markt.muenzen=350;flickMeldung="";Bildgang(.016f);Soll(ProbeKlick("Alles flicken")&&r.Schneider.kunde.da&&r.Markt.muenzen==350-preis,"Auftrag gegeben, "+(350-r.Markt.muenzen)+" Münzen bezahlt: "+flickMeldung);
  yield return Seite("flicken_auftrag",null,null);flickMeldung="";yield return Seite("flicken_wartet",null,null);Soll(!ProbeKlick("Alles flicken")||r.Markt.muenzen==350-preis,"kein zweites Mal bezahlt");
  Fenster("");for(int i=0;i<90000&&!r.Schneider.kunde.fertig;i++){Schritt(.1f);if(i%200==0)yield return null;}
  Soll(r.Schneider.kunde.fertig,"Schneider ist fertig"+(r.Schneider.kunde.behelf?", nur geheftet":""));bool halb=r.Schneider.kunde.behelf;Nah();FlickFenster("schneider");
  yield return Seite("flicken_fertig",null,null);Soll(ProbeKlick("Abholen")&&(halb||stuecke[0].Tausendstel==1000&&stuecke[2].Tausendstel==1000),"abgeholt: "+stuecke[0].Tausendstel+", "+stuecke[2].Tausendstel+" · "+flickMeldung);
  yield return Seite("flicken_heil",null,null);
  // Selbst flicken als Schmied der Stufe 2: fern vom Amboss, am Amboss mit Grenze, an der Grenze
  int Lehre(){foreach(var q in s.berufskenntnisse)if(q.akteur=="held"&&q.berufId=="schmied")return q.xp;return 0;}
  r.BerufLernen("held","schmied",Math.Max(0,20-Lehre()));foreach(var ware in new[]{"eisen","holz","sehne"})r.Wirtschaft.buch.Mitbringen(Fahrt.FischSpieler,ware,5);
  waffe.verschleiss=.7f;Weit();Fenster("");FlickFenster("schmied");void Waehle()=>flickWahl=FlickListe().FindAll(a=>r.FlickpreisVon(a).beruf=="schmied").IndexOf(waffe);Waehle();
  yield return Seite("flicken_selbst_fern",null,null);Soll(!r.FlickSelbstGeht(waffe,out var satzSelbst)&&satzSelbst.Contains("Amboss")&&ProbeKlick("Selbst flicken")&&waffe.Tausendstel==300,"nicht am Amboss: "+satzSelbst);
  var amboss=r.Dorfkette.Platz(4);r.p.ort=r.g.Nahe(amboss,.38f,true,amboss);Ruhe();Waehle();
  yield return Seite("flicken_selbst_grenze",null,null);Soll(r.FlickSelbstGeht(waffe,out satzSelbst)&&satzSelbst.EndsWith("Du schaffst 70 %."),"Grenze steht vorher da: "+satzSelbst);
  Soll(ProbeKlick("Selbst flicken")&&waffe.Tausendstel==700&&flickMeldung.EndsWith("Zustand 70 %."),"bis zur Grenze: "+waffe.Tausendstel+" · "+flickMeldung);yield return Seite("flicken_selbst_geflickt",null,null);
  flickMeldung="";Waehle();yield return Seite("flicken_selbst_besser_nicht",null,null);Soll(!r.FlickSelbstGeht(waffe,out satzSelbst)&&satzSelbst==Fahrt.FlickBesserNicht&&ProbeKlick("Selbst flicken")&&waffe.Tausendstel==700,"Grenze erreicht: "+satzSelbst);
  // Notbehelf an der Waffe, ohne Handwerker
  waffe.verschleiss=.95f;Weit();Fenster("");FlickFenster("schmied");flickWahl=FlickListe().FindAll(a=>r.FlickpreisVon(a).beruf=="schmied").IndexOf(waffe);
  yield return Seite("flicken_behelf",null,null);Soll(ProbeKlick("Notbehelf")&&waffe.Tausendstel==200,"Notbehelf bringt die Waffe auf "+waffe.Tausendstel);
  // Jede Klassenwaffe hat je Stufe ihr eigenes Bild aus dem Modell
  int bilder=0;foreach(var k in WaffenBilder)for(int i=1;i<=3;i++)if(u.Bild("Gegenstaende/waffe_"+k+"_"+i))bilder++;Soll(bilder==15,"eigene Waffenbilder: "+bilder+" von 15");
  string alteRolle=r.s.ausruestungsRolle;var gewand=r.s.Getragen(0);int rangVor=gewand.rank;
  for(int k=0;k<WaffenBilder.Length;k++){
   r.RolleWaehlen(WaffenBilder[k]);gewand.rank=2+k%3;r.Waffe.verschleiss=.7f;Fenster("");
   yield return Seite("flicken_waffe_"+WaffenBilder[k],()=>FlickFenster("schmied"),()=>r.Waffe.verschleiss=0);
   yield return Seite("flick_tasche_"+WaffenBilder[k],()=>{InsBild(0,true);Fenster("sack");},null);
   int fremd=0;foreach(var o in r.NetzKoerper())foreach(var q in o.GetComponentsInChildren<Renderer>())if((cam.cullingMask&(1<<q.gameObject.layer))!=0)fremd++;
   Soll(fremd==0,"im Inventar nur die eigene Figur, fremde Teile im Bild: "+fremd);Fenster("");Bildgang(.016f);Soll(stilleEbenen.Count==0,"danach sind alle wieder sichtbar");
  }
  gewand.rank=rangVor;r.RolleWaehlen(alteRolle);
  flickMeldung="";Fenster("");Setze(.9f,.9f,.9f,.9f);r.FlickOeffnen=null;r.ZustandEreignis=null;flickAn=false;flickFahrt=null;
  // Gemeinsame Welt mit nachgestellten Meldungen
  weltprobeTemporaer=true;weltprobeName="Fenna";weltprobeRolle="krieger";var netz=weltprobeLeitung=new Weltleitung();aushangFrage=float.MaxValue;netz.Pruefstand(7);var ich=new NetzFigur{id=7,name="Fenna",art="held",rolle="krieger",form="w",hp=84,maxhp=110,herkunft=1,aktion="ruhe",x=r.p.ort.x,z=r.p.ort.y};netz.Pruefbild(ich);
  string Aus(){string t="",x;hilfeTakt=0;HilfeTick();while(netz.Pruefausgang(out x))t+=x;return System.Text.RegularExpressions.Regex.Replace(t,"\"nr\":\\d+","\"nr\":#");}
  void Ok(string t){NetzMeldung("{\"typ\":\"ok\",\"nr\":"+hilfeNr+",\"text\":\""+t+"\"}");}
  string Stand(int gold,int erz,string z)=>"{\"typ\":\"stand\",\"id\":7,\"ort\":0,\"gold\":"+gold+",\"stufe\":9,\"waffe\":\"schwert\",\"satz\":[\"a\",\"a\",\"a\"],\"bestand\":[{\"ware\":\"erz\",\"menge\":"+erz+"}],\"zustand\":["+z+"]}";
  string Teil(int platz,int stueck,string name,int t,string beruf,int lohn,string ware,int menge)=>"{\"platz\":"+platz+",\"stueck\":"+stueck+",\"name\":\""+name+"\",\"tausendstel\":"+t+",\"zustand\":"+(t/10)+",\"beruf\":\""+beruf+"\",\"lohn\":"+lohn+",\"ware\":\""+ware+"\",\"menge\":"+menge+",\"behelf\":"+(t<200?"true":"false")+"}";
  string Teile(int w)=>"{\"typ\":\"flickstand\",\"warnung\":40,\"teile\":["+string.Join(",",Teil(0,0,"Glutpanzer, Gewand",380,"",0,"",0),Teil(1,0,"Glutpanzer, Armteile",1000,"",0,"",0),Teil(2,0,"Glutpanzer, Stiefel",120,"",0,"",0),Teil(3,0,"Schwert und Schild",w,w<1000?"schmied":"schmied",w<1000?7:0,w<500?"erz":"",w<500?1:0),Teil(-1,41,"Schmiedegold",460,"schmied",5,"erz",1),Teil(-1,42,"Nachtseide",700,"schneider",3,"",0))+"]}";
  hilfeAus.Clear();hilfeOffen=null;netzKraftGefragt=netzKuensteGefragt=true;netzHinweis="";NetzMeldung(Stand(40,3,"62,80,50,41"));NetzMeldung(Stand(40,3,"39,80,50,0"));Soll(netzFlickWarten.Count==2,"zwei Stücke unterschreiten die Schwelle");
  meldungBis=0;NetzFlickWache();Soll(uiZeit>=meldungBis,"kurz nach dem Treffer schweigt die Warnung");netzZustandZeit-=9;NetzFlickWache();Soll(meldung.Contains("Waffe. Trifft schwächer, ist aber nicht verloren"),"Netz: "+meldung);string netzSatz=meldung;
  yield return Seite("netzflick_warnung",()=>Melde(netzSatz,9),()=>{meldungBis=0;flickSaetze.Clear();});
  netzRegister=6;yield return Seite("netzflick_ausruestung",()=>Fenster("netz"),null);Aus();ProbeKlick("Zum Flicken");string t0=Aus();Soll(fenster=="netzflicken"&&t0.Contains("{\"typ\":\"flickstand\",\"nr\":#}"),"Zustand holen: "+t0);
  yield return Seite("netzflick_laden",null,null);Ok("Zustand gelesen.");NetzMeldung(Teile(0));
  yield return Seite("netzflick_schneider",()=>{hilfeMeldung="";flickBeruf=0;},null);yield return Seite("netzflick_schmied",()=>{flickBeruf=1;flickWahl=0;},null);
  ProbeKlick("Alles flicken");string a0=Aus();Ok("Schwert und Schild ist wieder heil. 7 Münzen und 1 Erz.");string a1=Aus();
  Soll(a0=="{\"typ\":\"flicken\",\"platz\":3,\"lohn\":7,\"nr\":#}"&&a1=="{\"typ\":\"flicken\",\"stueck\":41,\"lohn\":5,\"nr\":#}","Alles flicken bucht Stück für Stück: "+a0+a1);Ok("Schmiedegold ist wieder heil.");NetzMeldung(Teile(1000));
  yield return Seite("netzflick_geflickt",null,null);
  hilfeMeldung="";NetzMeldung(Teile(0));NetzMeldung(Stand(4,0,"39,80,50,0"));flickWahl=0;yield return Seite("netzflick_arm",null,null);Soll(u.Steht("Für alles fehlen dir 8 Münzen und 2 Erz."),"Netz: Fehlendes steht da");
  Aus();ProbeKlick("Alles flicken");Soll(Aus()=="","ohne Münzen geht nichts hinaus");ProbeKlick("Notbehelf");t0=Aus();Soll(t0=="{\"typ\":\"flicken\",\"platz\":3,\"behelf\":true,\"nr\":#}","Notbehelf: "+t0);
  NetzMeldung("{\"typ\":\"fehler\",\"nr\":"+hilfeNr+",\"text\":\"Fenna ist gerade im Kampf. Gleich noch einmal versuchen.\"}");t0=Aus();Soll(t0.Contains("flickstand"),"nach einer Ablehnung neu holen: "+t0);yield return Seite("netzflick_abgelehnt",()=>Ok("Zustand gelesen."),null);Soll(hilfeSchlecht&&hilfeMeldung!="","Ablehnung bleibt stehen");
  Fenster("");netzRegister=0;netzStand=null;NetzFlickLoeschen();hilfeMeldung="";hilfeAus.Clear();hilfeOffen=null;weltprobeLeitung=null;NetzZustandLoeschen();weltprobeTemporaer=false;netz.Dispose();aushangFrage=0;
 }
}
}
