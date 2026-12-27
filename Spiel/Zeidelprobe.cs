using System;using System.Collections;using System.Collections.Generic;using System.Globalization;using UnityEngine;
namespace Aschflut {
// --zeidelprobe: Imker und Gerber im Dorf (O41): Nachzug in einen Spielstand von vor O41, Arbeit, Handel, Aufträge, eigene Hände, Laden, Bilder.
public partial class Ablauf {
 IEnumerator Zeidelprobe(){
  int fehl=0,zahl=0;var de=CultureInfo.InvariantCulture;void Soll(bool ok,string t){zahl++;if(!ok)fehl++;Log((ok?"ok | ":"ABWEICHUNG | ")+"ZEIDEL | "+t);}
  const int I=KettenRegel.Imker,G=KettenRegel.Gerber;const string ich="spieler",imk=KettenRegel.Imkerei,ger=KettenRegel.Gerberei,forst=KettenRegel.Forst;
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
  var wetter=new Vector4(0,16,0,1);f.DorfWetter=()=>wetter;float spitze=0;
  void Schritt(float dt){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;var u0=System.Diagnostics.Stopwatch.StartNew();f.Tick(dt);spitze=Mathf.Max(spitze,(float)u0.Elapsed.TotalMilliseconds);}
  bool Lauf(float sek,Func<bool> bis){for(float t=0;t<sek;t+=.1f){Schritt(.1f);if(bis())return true;}return false;}
  if(!Lauf(150,()=>f.Dorfkette!=null)){Soll(false,"keine Kette");Application.Quit(2);yield break;}
  Soll(f.KetteFehlt(I)&&f.KetteFehlt(G)&&f.Dorfkette.leute.Count==KettenRegel.Anzahl,"Zuerst stehen die sieben alten Plätze");
  // Spielstand so umschreiben, wie ihn das Spiel vor O41 gesichert hat
  Soll(Spielstand.Speichere(f,out string fehlt),"Gesichert "+fehlt);var c=Spielstand.Lade(0,out fehlt,true);var alt=JsonUtility.FromJson<KettenStand>(c.kette);
  alt.leute.RemoveRange(7,alt.leute.Count-7);Array.Resize(ref alt.px,7);Array.Resize(ref alt.pz,7);Array.Resize(ref alt.sx,7);Array.Resize(ref alt.sz,7);Array.Resize(ref alt.geraete,4);Array.Resize(ref alt.geraetSeit,4);alt.geraete[1]=.42f;
  c.kette=JsonUtility.ToJson(alt).Replace("\"waben\":","\"unbekannt1\":").Replace("\"licht\":","\"unbekannt2\":").Replace("\"schuhTag\":","\"unbekannt3\":");
  var neu=new Fahrt(0,0,2,stand:c);Soll(neu.Dorfkette!=null&&neu.KetteSpeicherOk&&neu.Dorfkette.leute.Count==KettenRegel.Anzahl,"Ein Spielstand von vor O41 lädt");if(neu.Dorfkette==null){Application.Quit(2);yield break;}
  f=neu;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>wetter;var k=f.Dorfkette;var w=f.Wirtschaft.buch;int geld0=w.GeldEingelegt;spitze=0;
  bool da=Lauf(900,()=>!f.KetteNachzugOffen||f.KetteNachzugVersuche>2);Soll(da&&!f.KetteNachzugOffen,"Imker und Gerber ziehen nach "+f.k.zeit.ToString("F0",de)+" s zu, Spitze "+spitze.ToString("F0",de)+" ms");if(f.KetteNachzugOffen){Application.Quit(2);yield break;}
  Soll(k.geraete.Length==5&&Mathf.Abs(k.geraete[1]-.42f)<.05f,"Der Zustand der alten Geräte bleibt");Soll(w.GeldEingelegt==geld0+220&&w.Bilanz()==null,"Beide bringen 110 Münzen mit, die Bilanz stimmt");
  foreach(int i in new[]{I,G}){Log("ZEIDEL | "+KettenRegel.Ortsname[i]+" "+k.Platz(i).ToString("F1")+", "+Vector2.Distance(k.Platz(i),f.MarktPosition(0)).ToString("F0",de)+" m vom Markt");Soll(f.BotPunkt(k.Stand(i)),"Arbeitsstand ist begehbar: "+KettenRegel.Ortsname[i]);}
  // Arbeit der beiden, mit zwei Häuten beim Holzfäller
  w.Mitbringen(forst,"fell",3);w.Mitbringen(forst,"rinde",4);var bilder=new HashSet<string>();int daneben=0;float frist=f.k.zeit+700;bool trug=false;
  IEnumerator Bild(int i,string name){
   var a=k.leute[i];var mitte=Vector2.Lerp(kettenansicht.Werkmitte(i),a.Ort,.35f);f.p.ort=f.g.Nahe(a.Ort+(a.Ort-k.Platz(i)).normalized*5,.4f,true,a.Ort,20);for(int n=0;n<16;n++){Schritt(.03f);InsBild(.03f);Mitspieler(.03f);}
   var zu=k.Stand(i)-k.Platz(i);float vorn=Mathf.Atan2(zu.x,zu.y);bool versteckt0=versteckt;versteckt=true;
   foreach(var (n0,winkel) in new[]{("a",.7f),("b",-.8f),("c",2.3f)}){Blick(f.g.Szene(mitte)+Vector3.up*.8f,.30f,vorn+winkel,5.4f);Mitspieler(.01f);yield return null;Foto(name+"-"+n0,1280,800);}versteckt=versteckt0;
   Log("ZEIDEL | Bild "+name+" | Griff "+KettenGriffe[i].ToString("F3",de)+" m | "+a.grund);if(Kettenansicht.Schafft(a)&&KettenGriffe[i]>.06f){daneben++;}}
  while(f.k.zeit<frist&&(bilder.Count<2||w.Zugang("leder")==0||w.Zugang("wachs")==0)){Schritt(.1f);trug|=k.leute[G].menge>0&&(k.leute[G].ware=="fell"||k.leute[G].ware=="rinde");
   foreach(int i in new[]{I,G}){var a=k.leute[i];if(a.tat==KettenTat.Werken&&Kettenansicht.Schafft(a)&&a.fortschritt>a.dauer*.4f&&bilder.Add("werk"+i))yield return Bild(i,i==I?"imker":"gerber");}}
  Soll(bilder.Count==2&&daneben==0,"Beide bei der Arbeit, Hände am Werkzeug");Soll(trug,"Der Gerber trägt Häute und Rinde selbst heim");
  Soll(w.Zugang("honig")>=4&&w.Zugang("wachs")>=1,"Honig "+w.Zugang("honig")+", Wachs "+w.Zugang("wachs"));Soll(w.Zugang("leder")>=2&&w.Verbraucht("rinde")>=1,"Leder "+w.Zugang("leder")+", Rinde verbraucht "+w.Verbraucht("rinde"));Soll(w.Bilanz()==null,"Bilanz stimmt "+w.Bilanz());
  // Eigene Hände
  bool Tue(string was){if(!f.KetteSpielerStart(was)){Log("ZEIDEL | Spieler "+was+": "+f.KetteSpielerGrund);return false;}var o=f.p.ort;Lauf(200,()=>{f.p.ort=o;return f.KetteSpielerRezept=="";});return f.KetteSpielerGrund=="Fertig.";}
  Lauf(320,()=>f.DorfStunde>8&&f.DorfStunde<12);k.waben=20;f.p.ort=k.Stand(I);int h0=w.Bestand(ich,"honig");Soll(f.KetteNahePlatz()==I&&Tue("zeideln")&&w.Bestand(ich,"honig")==h0+2&&w.Bestand(ich,"wachs")>=1,"Du schneidest selbst Waben "+f.KetteSpielerGrund);
  k.waben=7;f.p.ort=k.Stand(I);Soll(!f.KetteSpielerStart("zeideln")&&f.KetteSpielerGrund.Contains("Winterfutter"),"Das Winterfutter bleibt: "+f.KetteSpielerGrund);k.waben=20;wetter=new Vector4(.6f,12,0,2);Schritt(.1f);f.p.ort=k.Stand(I);Soll(!f.KetteSpielerStart("zeideln")&&f.KettePreisgrund("honig")!="","Im Regen bleiben die Beuten zu: "+f.KetteSpielerGrund+" "+f.KettePreisgrund("honig"));wetter=new Vector4(0,16,0,1);Schritt(.1f);
  w.Mitbringen(ich,"fell",1);w.Mitbringen(ich,"rinde",1);f.p.ort=k.Stand(G);int l0=w.Bestand(ich,"leder");Soll(Tue("lohgerben")&&w.Bestand(ich,"leder")==l0+2,"Du gerbst selbst ein Fell "+f.KetteSpielerGrund);
  // Handel und Tafel
  f.Markt.muenzen=200;w.Mitbringen(imk,"honig",2);w.Mitbringen(imk,"wachs",1);f.p.ort=k.Stand(I);int m0=f.Markt.muenzen;Soll(f.KetteHandel(I,"honig",true)&&f.KetteHandel(I,"wachs",true)&&f.Markt.muenzen<m0,"Honig und Wachs gekauft für "+(m0-f.Markt.muenzen)+" Münzen");
  f.p.ort=k.Stand(G);w.Mitbringen(ich,"fell",1);Soll(f.KetteHandel(G,"fell",false),"Fell an den Gerber verkauft "+f.KetteSpielerGrund);
  foreach(var (i,name) in new[]{(I,"tafel-imkerei"),(G,"tafel-gerberei")}){for(int n=0;n<4;n++){f.k.gegner.Clear();f.p.ort=k.Stand(i);f.k.gefahr=0;f.p.hueter=1;versteckt=false;fenster="";Rahmen(.016f,1440,900);yield return null;}Foto(name,1440,900);}
  // Mangel: ohne Häute steht nach einem Tag ein Auftrag aus, mit hinterlegtem Lohn
  int Nimm(string konto,string ware){int n=w.Frei(konto,ware);if(n>0)w.Verlieren(konto,ware,n,"Probe");return n;}
  k.auftraege.Clear();w.Uebertragen(KettenRegel.Wache,ger,"",0,Mathf.Min(60,w.Geld(KettenRegel.Wache)));KettenAuftrag Auf(string geber,string ware)=>k.auftraege.Find(x=>x.geber==geber&&x.ware==ware&&x.stand==0);
  foreach(var x in k.auftraege.ToArray())k.auftraege.Remove(x);
  bool Not()=>Lauf(700,()=>{Nimm(forst,"fell");Nimm(ger,"fell");Nimm(ger,"leder");Nimm(ger,"fell");return Auf(ger,"fell")!=null;});bool not=Not();Soll(not,"Der Gerber sucht Häute: "+Auf(ger,"fell")?.menge+" für "+Auf(ger,"fell")?.lohn+" Münzen, "+f.KettePreisgrund("leder"));
  if(not){var a=Auf(ger,"fell");w.Mitbringen(ich,"fell",a.menge);f.p.ort=f.KetteAuftragZiel(a);int m1=f.Markt.muenzen;Soll(f.KetteAnnehmen(a.id)&&f.KetteAbliefernSpieler(a.id)&&f.Markt.muenzen==m1+a.lohn,"Auftrag erfüllt, Lohn "+a.lohn+" "+f.KetteSpielerGrund);}
  // Geborstene Beute: Der Imker holt Holz und richtet sie
  f.SchadenProbeSetze(Fahrt.GeraetBeute,0);k.geraetSeit[Fahrt.GeraetBeute]=w.Takt;if(w.Frei(forst,"holz")<4)w.Mitbringen(forst,"holz",4);Soll(f.KetteDefektAm(I)==Fahrt.GeraetBeute,"Beute geborsten");Soll(Lauf(600,()=>!f.KetteDefekt(Fahrt.GeraetBeute)),"Der Imker hat sie gerichtet: "+k.leute[I].grund);
  // Laden
  Soll(Spielstand.Speichere(f,out fehlt),"Gesichert "+fehlt);var g2=new Fahrt(0,0,2,stand:Spielstand.Lade(0,out fehlt,true));Soll(g2.KetteSpeicherOk&&g2.Dorfkette!=null&&!g2.KetteNachzugOffen&&Mathf.Abs(g2.Dorfkette.waben-k.waben)<.01f&&g2.Dorfkette.Platz(I)==k.Platz(I)&&KpBuch(g2.Wirtschaft.buch)==KpBuch(w)&&g2.Wirtschaft.buch.Bilanz()==null,"Nach dem Laden stehen beide am selben Ort, alle Mengen gleich");
  // Knappe Zeit: Ohne Essen im Dorf suchen beide für sich selbst, statt den anderen etwas wegzunehmen
  bool Leer(){foreach(var x in Fahrt.KetteSpeisen){Nimm(Fahrt.KetteSpeiseBei(x),x);foreach(int i in new[]{I,G})Nimm(k.leute[i].id,x);}return false;}
  k.leute[I].satt=k.leute[G].satt=0;KettenPerson wer=null;
  Lauf(900,()=>{Leer();foreach(int i in new[]{I,G}){var a=k.leute[i];if(a.tat==KettenTat.Ernten&&Kettenansicht.Schafft(a)&&a.fortschritt>a.dauer*.2f)wer=a;}return wer!=null;});Soll(wer!=null,"Sucht am Waldrand: "+(wer!=null?wer.id+", "+wer.grund+", "+Vector2.Distance(wer.Ort,k.Stand(wer.platz)).ToString("F0",de)+" m vom Arbeitsplatz":k.leute[I].grund+" / "+k.leute[G].grund));
  if(wer!=null){f.p.ort=f.g.Nahe(wer.Ort+new Vector2(4,2),.4f,true,wer.Ort,20);for(int n=0;n<16;n++){Schritt(.03f);InsBild(.03f);Mitspieler(.03f);}versteckt=true;fenster="";Rahmen(.016f,1280,800);yield return null;
   foreach(var (n0,winkel) in new[]{("a",.6f),("b",2.7f),("c",4.8f)}){Blick(f.g.Szene(wer.Ort)+Vector3.up*.8f,.30f,winkel,4.6f);Mitspieler(.01f);yield return null;Foto("sammeln-"+n0,1280,800);}
   Soll(KettenGriffe[wer.platz]<.06f,"Hände am Messer, "+KettenGriffe[wer.platz].ToString("F3",de)+" m");Soll(Lauf(200,()=>{Leer();return wer.satt==2;})&&wer.hungerTage==0&&w.Bilanz()==null,"Danach ist er satt, ohne etwas gekauft zu haben");}
  foreach(var m in k.meldungen)Log("ZEIDEL | Meldung | "+m.text);Log("ZEIDEL | Ende, geprüft "+zahl+", Abweichungen "+fehl);Application.Quit(fehl==0?0:1);
 }
}}
