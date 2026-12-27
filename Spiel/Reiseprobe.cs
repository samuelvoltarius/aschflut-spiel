using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 // "--reiseprobe": Mitfahren auf dem Handelswagen und Reittier holen lassen; Gebühr, Zeit, Unterbrechung, Laden, genau einmal.
 IEnumerator Reiseprobe(){
  int fehler=0,geprueft=0;var c=CultureInfo.InvariantCulture;void Info(string t)=>Log("REISE | "+t);void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | REISE | "+t);}}
  Bereit();ton.stumm=true;string text;const string Feld="dorf.feldkraft";
  Fahrt Neu(Chronik stand=null,int wer=0){var x=new Fahrt(wer,0,2,stand:stand);x.k.gegner.Clear();x.k.gefahr=0;if(stand==null){x.p.ort=x.MarktPosition(0);Check(x.WirtschaftAktivieren(),"Dorfwirtschaft");x.p.ort=x.g.altar.P;}
   Einschiffen(x);InsBild(.016f,true);Mitspieler(.016f);x.DorfWetter=()=>new Vector4(0,16,0,1);if(stand==null){for(int i=0;i<4;i++)x.Tick(.05f);x.DorfProbeUhr(8);x.DorfProbeRuhe();x.Markt.muenzen=100;}return x;}
  Fahrt Geladen(Fahrt x){x.FolgenSichern();x.DorfSichern();x.AuftragsbuchSichern();x.StoerungSichern();x.WegleuteSichern();x.PostSichern();x.MitreiseSichern();var ort=x.p.ort;var y=Neu(JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(x.s)));y.p.ort=ort;return y;}
  void Schritt(Fahrt x,bool friedlich=true){if(!x.DorfArbeitszeit(Feld))x.DorfProbeUhr(8);if(friedlich){x.k.gegner.Clear();x.k.gefahr=0;}x.p.hueter=1;if(x.p.hp<1)x.p.hp=1;x.Reisetick(.05f,default,false,false,false,null,0);x.ausgabe.Clear();}
  bool Lauf(Fahrt x,float sek,Func<bool> bis=null){for(float t=0;t<sek;t+=.05f){Schritt(x);if(bis!=null&&bis())return true;}return bis==null;}
  bool Fahrend(Fahrt x)=>Lauf(x,400,()=>x.Markt.routen.Count==1&&x.Markt.routen[0].Tempo>.3f&&x.Markt.routen[0].Fortschritt>.05f&&x.Markt.routen[0].Fortschritt<.5f);
  void Neben(Fahrt x){var r=x.Markt.routen[0];x.KarrenStellung(r,out var achse,out var pos);x.p.ort=x.g.Nahe(achse-(pos-achse).normalized*2,.36f,x.Offen,x.g.altar.P);x.k.gefahr=0;}

  // Aufsteigen, Fahrzeit, Laden, Ankunft
  var f=Neu();Soll(Fahrend(f),"Wagen fährt");Soll(f.MitfahrSperre()!=null&&!f.MitfahrtBeginnen(out text)&&f.Markt.muenzen==100,"Aus der Ferne steigt niemand auf");Neben(f);var r0=f.Markt.routen[0];int geld=f.Fahrgeld(r0);f.Markt.muenzen=geld-1;Soll(!f.MitfahrtBeginnen(out text)&&f.Markt.muenzen==geld-1&&!f.FaehrtMit,"Ohne Geld keine Fahrt: "+text);f.Markt.muenzen=100;
  Soll(f.MitfahrtBeginnen(out text)&&f.Markt.muenzen==100-geld&&f.FaehrtMit&&!f.MitfahrtBeginnen(out _)&&f.Markt.muenzen==100-geld,"Aufgestiegen, einmal bezahlt: "+text);Soll(f.HeimSperre()!=null,"Keine Heimkehr vom Wagen aus");
  float weit=f.HandelswegLaenge(r0)*(1-r0.Fortschritt),max=0;int ziel=r0.Ziel;var vor=f.p.ort;float zeit=0,abstand=0;bool halb=Lauf(f,300,()=>{zeit+=.05f;max=Mathf.Max(max,(f.p.ort-vor).magnitude);vor=f.p.ort;abstand=Mathf.Max(abstand,(f.p.ort-f.Handelsposition(r0)).magnitude);return r0.Fortschritt>.6f;});
  Soll(halb&&max<.35f&&abstand<4,"Sitzt durchgehend auf dem Wagen, größter Schritt "+max.ToString("F2",c)+" m, Abstand "+abstand.ToString("F1",c)+" m");
  f=Geladen(f);Soll(f.FaehrtMit&&f.Markt.muenzen==100-geld,"Laden auf dem Wagen");bool da=Lauf(f,400,()=>{zeit+=.05f;return !f.FaehrtMit;});Soll(da&&f.Markt.routen.Count==0&&(f.p.ort-f.MarktPosition(ziel)).magnitude<9&&f.Markt.muenzen==100-geld,"Angekommen in "+f.MarktName(ziel)+": "+weit.ToString("F0",c)+" m in "+zeit.ToString("F0",c)+" s, "+(f.p.ort-f.MarktPosition(ziel)).magnitude.ToString("F1",c)+" m vom Markt");
  Soll(f.g.Frei(f.p.ort,.34f,f.Offen),"Steht nach dem Absteigen frei");var ab=f.p.ort;for(int i=0;i<20;i++)f.Reisetick(.05f,new Vector2(0,1),false,false,false,null,0);for(int i=0;i<20;i++)f.Reisetick(.05f,new Vector2(1,0),false,false,false,null,0);Soll((f.p.ort-ab).magnitude>.5f,"Läuft danach wieder selbst");

  // Absteigen unterwegs ohne Grund, dann Panne mit Teilerstattung
  Soll(Fahrend(f),"Nächste Fahrt");Neben(f);r0=f.Markt.routen[0];int m0=f.Markt.muenzen;geld=f.Fahrgeld(r0);Soll(f.MitfahrtBeginnen(out _),"Aufgestiegen");Lauf(f,4);Soll(f.MitfahrtBeenden()&&!f.FaehrtMit&&!f.MitfahrtBeenden()&&f.Markt.muenzen==m0-geld,"Freiwillig abgestiegen: kein Geld zurück");
  Neben(f);m0=f.Markt.muenzen;geld=f.Fahrgeld(r0);if(f.MitfahrtBeginnen(out text)){Lauf(f,3);Soll(f.WagenPanne(1),"Rad bricht");Lauf(f,2);Soll(f.FaehrtMit,"Bei einer Panne bleibt man sitzen, bis man will");f.MitfahrtBeenden();int kosten=m0-f.Markt.muenzen;Soll(kosten>=0&&kosten<geld,"Panne: "+(geld-kosten)+" von "+geld+" Münzen zurück");}else Soll(false,"Zweite Mitfahrt: "+text);
  // Überfall
  f=Neu();Fahrend(f);Neben(f);r0=f.Markt.routen[0];if(f.MitfahrtBeginnen(out text)){r0.UeberfallPhase=2;Schritt(f);Soll(!f.FaehrtMit&&f.p.hp>0,"Überfall: springt ab");r0.UeberfallPhase=3;}else Soll(false,"Dritte Mitfahrt: "+text);

  // Reittier holen
  f=Neu();f.k.gefahr=0;Soll(f.k.reittierBekannt,"Reittier vorhanden");f.p.ort=f.MarktPosition(0);var stall=f.k.reittierOrt;Info("Reittier "+stall+" Markt 0 "+f.MarktPosition(0)+" Markt 1 "+f.MarktPosition(1));int markt=(stall-f.MarktPosition(0)).magnitude>25?0:1;f.p.ort=f.MarktPosition(markt);
  f.Markt.muenzen=Fahrt.PferdGebuehr-1;Soll(!f.PferdHolen(out text)&&f.Markt.muenzen==Fahrt.PferdGebuehr-1,"Ohne Geld kein Bote: "+text);f.Markt.muenzen=50;bool holt=f.PferdHolen(out text);Soll(holt&&f.Markt.muenzen==50-Fahrt.PferdGebuehr&&!f.PferdHolen(out _),"Wird geholt, einmal bezahlt: "+text);
  if(holt){float luft=(stall-f.p.ort).magnitude,t=0,sprung=0;var q=f.k.reittierOrt;Func<bool> Folge=()=>{t+=.05f;sprung=Mathf.Max(sprung,(f.k.reittierOrt-q).magnitude);q=f.k.reittierOrt;return !f.PferdKommt;};Lauf(f,8,()=>{Folge();return false;});Soll((f.k.reittierOrt-stall).magnitude>3,"Läuft los");var pf=f.k.reittierOrt;f=Geladen(f);f.p.ort=f.MarktPosition(markt);Soll(f.PferdKommt&&(f.k.reittierOrt-pf).magnitude<6,"Laden unterwegs: "+(f.k.reittierOrt-pf).magnitude.ToString("F1",c)+" m daneben");q=f.k.reittierOrt;
   bool an=Lauf(f,400,Folge);Soll(an&&(f.k.reittierOrt-f.MarktPosition(markt)).magnitude<12&&sprung<.3f&&t>=luft/3f,"Reittier da nach "+t.ToString("F0",c)+" s für "+luft.ToString("F0",c)+" m Luftlinie, größter Schritt "+sprung.ToString("F2",c)+" m, "+(f.k.reittierOrt-f.MarktPosition(markt)).magnitude.ToString("F1",c)+" m vom Markt");Soll(f.Markt.muenzen==50-Fahrt.PferdGebuehr,"Nichts doppelt gebucht");}
  var alt=Neu(new Chronik());Soll(!alt.FaehrtMit&&alt.MitreiseSpeicherOk&&!alt.PferdKommt,"Alter Stand ohne Mitreise lädt");f.FolgenSichern();f.DorfSichern();f.s.mitreise="{kaputt";var kap=Neu(JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(f.s)));Lauf(kap,1);kap.MitreiseSichern();Soll(!kap.FaehrtMit&&!kap.MitreiseSpeicherOk&&kap.s.mitreise=="{kaputt","Unlesbarer Text bleibt erhalten");

  // Bilder: beide Figuren auf dem Wagen, ganze Szene
  foreach(int wer in new[]{0,1}){var b=Neu(null,wer);if(!Fahrend(b))continue;Neben(b);b.MitfahrtBeginnen(out _);for(int i=0;i<60;i++){Schritt(b);InsBild(.05f,i==0);Mitspieler(.05f);if(i%10==0)yield return null;}Info("Figur "+wer+" Hand am Holz "+MitfahrtGriff.ToString("F3",c)+" m, Sitz "+(handelskarren!=null&&handelskarren.Sichtbar)+" fährt mit "+b.FaehrtMit);
   var o=b.g.Szene(b.p.ort)+Vector3.up*.9f;float blick=handelskarren!=null?handelskarren.SitzRichtung.eulerAngles.y*Mathf.Deg2Rad:0;foreach(int n in new[]{0,1,2,3}){Blick(o,.22f,blick+n*1.57f+.4f,5.5f);Mitspieler(.01f);yield return null;Foto("Mitfahrt_"+wer+"_"+n,1280,800);}}
  Info("Ergebnis: "+geprueft+" geprüft, "+fehler+" Abweichungen");Log("PRÜFUNG reiseprobe beendet");Application.Quit(fehler>0?1:0);
 }
}
}
