using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// --muehlennetzprobe --weltport P --hilfekarte DATEI --teil ganz|abbruch|stau: Weg durch die Mühle gegen Server/muehlenprobe.py.
// Bela wird hier mit Tasten gespielt, die anderen spielt der Prüfserver über eigene Verbindungen.
public partial class Ablauf {
 IEnumerator Muehlennetzprobe(){
  Bereit();ton.stumm=true;u.merken=true;bQA=1600;hQA=900;WeltprobeFokus=()=>true;
  string karte=Arg("--hilfekarte"),ordner=System.IO.Path.GetDirectoryName(karte),ticket=null;int port=int.Parse(Arg("--weltport"));bool ganz=Arg("--teil")=="ganz",da=false;
  foreach(var z in System.IO.File.ReadAllLines(karte))if(z.StartsWith("Bela="))ticket=z.Substring(5);
  var tasten=new HashSet<KeyCode>();WeltprobeTaste=tasten.Contains;
  // Echte Bildzeit: Laufbefehle gehen im Takt der Spielzeit hinaus und verfallen am Server nach gut einer halben Sekunde.
  int bilder=0;void Bild(KeyCode k=KeyCode.None){bilder++;Bildgang(Mathf.Clamp(Time.unscaledDeltaTime,.005f,.1f),k);}
  void Datei(string name)=>System.IO.File.WriteAllText(System.IO.Path.Combine(ordner,name),"");
  // Abweichungen werden gesammelt. Nur was den Rest sinnlos macht, bricht ab (muss).
  int schlecht=0;void Soll(bool gut,string name,bool muss=false){Log((gut?"ok":"ABWEICHUNG")+" | "+name+(gut?"":" · Hinweis: "+netzHinweis+" · "+hilfeMeldung));if(!gut)schlecht++;if(muss)Check(gut,name);}
  IEnumerator Warte(Func<bool> f,float sek){float ende=Time.realtimeSinceStartup+sek;while(!(da=f())&&Time.realtimeSinceStartup<ende){Bild();yield return null;}Bild();}
  IEnumerator Eine(float sek)=>Warte(()=>false,sek);
  var gesehen=new HashSet<string>();IEnumerator Einmal(string name){if(gesehen.Add(name)){StartKamera();Bild();}else yield break;yield return Beleg("mn_"+(ganz?"":"ab_")+name);}
  var gehoert=new List<string>();void Hoeren(string j){if(j.Contains("\"typ\":\"meldung\"")||j.Contains("muehleSieg"))gehoert.Add(j);}

  // ---- Laufen mit W, A, S, D auf dem Weg der Wegsuche
  var weg=new List<Vector2>();float wegAb=0;Vector2 wegZiel=default,standOrt=default;float standAb=0,letzterSchritt=0,seitBis=0,seite=1; // Figuren sind fest: Wer nicht vorankommt, weicht schräg nach hinten aus (muehlenprobe.py, geh).
  void Halt(){tasten.Clear();}
  bool Geh(Vector2 ziel,float nah){
   Halt();var p=fahrt.p.ort;if(Vector2.Distance(p,ziel)<=nah)return true;float t=Time.realtimeSinceStartup;
   if(t>wegAb||(wegZiel-ziel).sqrMagnitude>4){wegAb=t+.7f;wegZiel=ziel;if(!fahrt.g.suche.Finde(p,ziel,muehleLage?.offen??false,weg))weg.Clear();}
   while(weg.Count>1&&Vector2.Distance(p,weg[0])<.45f)weg.RemoveAt(0);
   var d=((weg.Count>0?weg[0]:ziel)-p).normalized;
   if(t-letzterSchritt>.6f||Vector2.Distance(p,standOrt)>.35f){standOrt=p;standAb=t;}letzterSchritt=t;
   if(t-standAb>.9f){standAb=t+.7f;seitBis=t+.7f;seite=-seite;}if(t<seitBis){float w=1.9f*seite;d=new Vector2(d.x*Mathf.Cos(w)-d.y*Mathf.Sin(w),d.x*Mathf.Sin(w)+d.y*Mathf.Cos(w));}
   float c=Mathf.Cos(spielWinkel),s=Mathf.Sin(spielWinkel),x=c*d.x-s*d.y,y=s*d.x+c*d.y;
   if(x>.38f)tasten.Add(KeyCode.D);if(x<-.38f)tasten.Add(KeyCode.A);if(y>.38f)tasten.Add(KeyCode.S);if(y<-.38f)tasten.Add(KeyCode.W);return false;
  }
  // ---- Ein Schritt Spiel; liefert die Taste, die in diesem Bild gedrückt wird
  float drueckAb=0;int griffe=0,kuenste=0,unterbrochen=0;
  KeyCode Spielen(){
   Halt();var m=muehleLage;var s=NetzSelbst();float t=Time.realtimeSinceStartup;if(!ImNetzraum||s==null||netzAusstehend!="")return KeyCode.None;bool darf=t>drueckAb;
   KeyCode Druck(KeyCode k,float pause=.25f){if(!darf)return KeyCode.None;drueckAb=t+pause;if(k==KeyCode.E)griffe++;return k;}
   if(s.hp<=0)return m.kampf?KeyCode.None:Druck(KeyCode.E,2);
   if(m.rad==s.id||m.hebel==s.id)return KeyCode.None;
   var griff=NetzraumGriff(out _,out _);
   if(!m.kampf&&griff==MuehleGriff.Aufhelfen)return Druck(KeyCode.E,4.5f);
   if(m.offen&&m.geflutet&&m.hebel==0){if(griff==MuehleGriff.Stauhebel)return Druck(KeyCode.E,.6f);Geh(Muehlenwelt.Stauhebel,1.3f);return KeyCode.None;}
   if(m.kampf){
    foreach(var w in netzWarnungen)if(w!=null){var o=new Vector2(w.x,w.z);float d=Vector2.Distance(o,fahrt.p.ort);if(d<w.radius+.3f&&d>=w.innen){var raus=d<.1f?Vector2.up:(fahrt.p.ort-o)/d;var hin=fahrt.g.Nahe(o+raus*(w.radius+1),.4f,m.offen,fahrt.p.ort);Geh(hin,.2f);break;}}
    NetzFigur ziel=null;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="gegner"&&n.hp>0&&NetzDistanz(n)<18&&(ziel==null||n.stark<ziel.stark||n.stark==ziel.stark&&n.hp<ziel.hp))ziel=n;
    if(rufQuelle>0&&t<rufAbEcht()&&NetzKunstRest(4)<=0&&NetzZielFigur(rufQuelle) is NetzFigur rufer&&NetzDistanz(rufer)<16){netzZiel=rufer.id;if(darf)unterbrochen++;return Druck(KeyCode.Alpha5,.6f);}
    if(ziel==null){var c=Tank();if(c!=null)Geh(new Vector2(c.x,c.z),4);return KeyCode.None;}
    if(NetzDistanz(ziel)>EigeneNetzklasse.Weite-1.5f||!NetzZielSicht(ziel)){if(tasten.Count==0)Geh(new Vector2(ziel.x,ziel.z),2);return KeyCode.None;}
    netzZiel=ziel.id;if(!darf)return KeyCode.None;
    if(netzKuenste!=null){if(s.hp<60&&NetzKunstRest(2)<=0&&NetzFokusJetzt>=netzKuenste.klassenkuenste[2].fokus){kuenste++;return Druck(KeyCode.Alpha3,.6f);}
     foreach(int i in new[]{3,1,0})if(NetzKunstRest(i)<=0&&NetzFokusJetzt>=netzKuenste.klassenkuenste[i].fokus){kuenste++;return Druck((KeyCode)((int)KeyCode.Alpha1+i),.6f);}}
    if(netzKunstBis<Time.unscaledTime)return Druck(KeyCode.Mouse1,.6f);
    return Druck(KeyCode.Space,.45f);
   }
   bool vorne=false;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="gegner"&&n.hp>0&&n.wesen!=3&&n.wesen!=11)vorne=true;
   if(!vorne&&!m.offen){if(griff==MuehleGriff.Wehrrad)return Druck(KeyCode.E,1);Geh(Muehlenwelt.Wehrrad+new Vector2(1.2f,.6f),.4f);return KeyCode.None;}
   // Zu zweit gibt es niemanden, der vorangeht: Dann führt Bela zum nächsten Gegner.
   if(!ganz){NetzFigur nah=null;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="gegner"&&n.hp>0&&n.wesen!=3&&n.wesen!=11&&(nah==null||NetzDistanz(n)<NetzDistanz(nah)))nah=n;if(nah!=null)Geh(new Vector2(nah.x,nah.z),2);return KeyCode.None;}
   var tank=Tank();if(tank!=null)Geh(new Vector2(tank.x,tank.z),4);return KeyCode.None;
  }
  float rufAbEcht()=>Time.realtimeSinceStartup+(rufAb+rufDauer-Time.unscaledTime);
  NetzFigur Tank(){foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="held"&&n.name==(ganz?"Cora":"Amelie"))return n;return null;}
  IEnumerator Hinein(string knopf){
   Halt();if(fenster!="muehlenkunde"){netzZiel=0;Bild(KeyCode.E);}yield return Warte(()=>fenster=="muehlenkunde"&&muehleTafel!=null&&hilfeOffen==null,20);Soll(da,"E öffnet die Tafel");
   yield return Eine(.3f);yield return Beleg("mn_"+(ganz?"":"ab_")+(knopf=="Eintreten"?"tafel":"tafel_weiter"));Soll(ProbeKlick(knopf),"Knopf „"+knopf+"“",true);float t0=Time.realtimeSinceStartup;
   yield return Warte(()=>ImNetzraum&&NetzSelbst()?.raum>=0,240);Soll(da&&fenster==""&&weltprobeLeitung!=null&&weltprobeLeitung.Bereit&&weltprobeTemporaer,"in der Mühle, Verbindung steht, nach "+(Time.realtimeSinceStartup-t0).ToString("0.0")+" s",true);
   Soll(Vector2.Distance(fahrt.p.ort,new Vector2(0,27.6f))<3,"steht am Eingang "+fahrt.p.ort);
  }

  // ---- Anmelden und Gruppe
  ZumTitel();Bild();yield return null;int stand=System.IO.Directory.Exists(report)?Spielstaende():0;
  WeltprobeVerbinden(port,"Bela",Arg("--teil")=="tier"?"wildhueter":"bogen","w",ticket,0);weltprobeLeitung.Meldung+=Hoeren;
  yield return Warte(()=>weltprobeLeitung==null||weltprobeLeitung.Bereit&&weltprobeLeitung.Figuren.Length>0,120);Soll(weltprobeLeitung!=null&&weltprobeLeitung.Bereit,"Bela ist in der gemeinsamen Welt",true);
  if(Arg("--teil")=="suche"){yield return Netzsuchelauf(Warte,(gut,name)=>Soll(gut,name),Datei);Datei("stop");WeltprobeEnde();Check(schlecht==0,schlecht+" Abweichungen");Log("BESTANDEN muehlennetzprobe suche");Application.Quit(0);yield break;}
  if(Arg("--teil")=="weg"){yield return Netzweglauf(Warte,(gut,name)=>Soll(gut,name),Datei,o=>Geh(o,.5f),Halt);Datei("stop");WeltprobeEnde();Check(schlecht==0,schlecht+" Abweichungen");Log("BESTANDEN muehlennetzprobe weg");Application.Quit(0);yield break;}
  if(Arg("--teil")=="freunde"){yield return Flag("--klick")?Netzklicklauf(Warte,(gut,name)=>Soll(gut,name),Datei):Netzmiteinanderlauf(Warte,(gut,name)=>Soll(gut,name),Datei);Datei("stop");WeltprobeEnde();Check(schlecht==0,schlecht+" Abweichungen");Log("BESTANDEN muehlennetzprobe freunde");Application.Quit(0);yield break;}
  if(Arg("--teil")=="tier"){yield return Netztierlauf(Warte,(gut,name)=>Soll(gut,name),Datei,(o,nah)=>Geh(o,nah),Halt);Datei("stop");WeltprobeEnde();Check(schlecht==0,schlecht+" Abweichungen");Log("BESTANDEN muehlennetzprobe tier");Application.Quit(0);yield break;}
  int soll=ganz?5:2;yield return Warte(()=>netzGruppe!=null&&netzGruppe.einladung>0,60);Soll(da&&NetzGruppeAntwort(true),"Einladung angenommen");
  yield return Warte(()=>netzGruppe?.mitglieder?.Length==soll,60);Soll(da,"Gruppe zu "+soll,true);yield return Warte(()=>netzKuenste!=null&&netzFokus!=null,20);Soll(da,"Künste vom Server: "+(netzKuenste==null?"":netzKuenste.rollenkuenste[0].name));
  yield return Eine(3);yield return Beleg("mn_"+(ganz?"":"ab_")+"stauwerk");Soll(muehltor!=null,"Portal steht am Stauwerk");if(!NetzMuehleNah)yield return ZumTor();Soll(NetzMuehleNah,"am Eingang "+fahrt.p.ort,true);yield return Beleg("mn_"+(ganz?"":"ab_")+"tor");
  yield return Hinein("Eintreten");Soll(fahrt.g.hochwasser==!ganz,"Hochwasser wie am Server: "+fahrt.g.hochwasser);
  yield return Warte(()=>muehleLage?.leute?.Length==soll,60);Soll(da,"alle drinnen: "+muehleLage?.leute?.Length);yield return Eine(1.5f);yield return Einmal("eingang");
  foreach(var g in netzGruppe.mitglieder)Soll(g.id==weltprobeLeitung.Selbst||NetzWoMitglied(g).EndsWith(" m"),"Gruppenanzeige: "+g.name+" "+NetzWoMitglied(g));

  if(Arg("--teil")=="stau"){yield return Netzstaulauf(Warte,(gut,name)=>Soll(gut,name),Datei,ordner,()=>Kampf(()=>System.IO.File.Exists(System.IO.Path.Combine(ordner,"bereit")),240,true));Datei("stop");WeltprobeEnde();Check(schlecht==0,schlecht+" Abweichungen");Log("BESTANDEN muehlennetzprobe stau");Application.Quit(0);yield break;}
  if(!ganz){
   // ---- Verbindung reißt mitten im Kampf
   yield return Kampf(()=>muehleLage!=null&&muehleLage.kampf,120,true);Soll(muehleLage!=null&&muehleLage.kampf,"Kampf läuft");
   Halt();yield return Kampf(()=>false,3,true);Halt();Datei("trenne");yield return Warte(()=>!weltprobeLeitung.Bereit,20);Soll(da&&weltprobeLeitung.Unterbrochen,"Leitung ist weg");yield return Beleg("mn_ab_getrennt");
   yield return Warte(()=>weltprobeLeitung!=null&&weltprobeLeitung.Bereit&&fahrt.g.Bruch&&NetzSelbst()!=null&&!netzWandert,240);Soll(da,"wieder da, Glockenbruch geladen",true);
   Soll(NetzMuehleNah||Vector2.Distance(fahrt.p.ort,new Vector2(40,82))<14,"steht am Stauwerk "+fahrt.p.ort);yield return Eine(2);yield return Beleg("mn_ab_wieder_da");
   netzZiel=0;if(!NetzMuehleNah)yield return ZumTor();Bild(KeyCode.E);yield return Warte(()=>muehleTafel?.lauf!=null,20);Soll(da&&muehleTafel.lauf.drin==1,"Tafel kennt den offenen Lauf");
   if(muehleTafel?.lauf!=null&&muehleTafel.lauf.kampf){yield return Beleg("mn_ab_tafel_kampf");}
   yield return Warte(()=>muehleTafel?.lauf!=null&&!muehleTafel.lauf.kampf,180);Soll(da,"Eingang ist nach dem Kampf wieder frei");
   yield return Hinein("Lauf fortsetzen");Soll(muehleLage.leute.Length==2,"wieder zu zweit im selben Raum");yield return Warte(()=>netzGruppe?.mitglieder?.Length==2,20);Soll(da,"wieder in der Gruppe, ohne Einladung");yield return Eine(1);yield return Beleg("mn_ab_wieder_drin");
   // ---- Niederlage
   gehoert.Clear();yield return Kampf(()=>gehoert.Exists(j=>j.Contains("gefallen und steht am Eingang")),420,false);Halt();Soll(gehoert.Exists(j=>j.Contains("gefallen und steht am Eingang")),"Niederlage gemeldet");
   yield return Warte(()=>NetzSelbst()?.hp>0&&Vector2.Distance(fahrt.p.ort,new Vector2(0,27.6f))<4,15);Soll(da&&fahrt.g.Muehle,"steht am Eingang wieder auf "+fahrt.p.ort);yield return Beleg("mn_ab_niederlage");Datei("warte");
  }else{
   yield return Kampf(()=>muehleLage!=null&&muehleLage.gewonnen,1500,false);Halt();
   Soll(muehleLage!=null&&muehleLage.gewonnen,"Mühlwächter besiegt nach "+muehleLage?.dauer+" s Kampfzeit");Log("Griffe "+griffe+", Künste "+kuenste+", Unterbrechungen "+unterbrochen);
   yield return Warte(()=>gehoert.Exists(j=>j.Contains("muehleSieg")),10);Soll(da,"Siegmeldung");Soll(fahrt.k.offen[3],"Truhe steht offen");Soll(odoDa,"Müller Odo ist zurück");
   meldungBis=0;yield return Eine(2);yield return Beleg("mn_sieg");
   if(NetzSelbst()?.hp<=0){yield return Kampf(()=>NetzSelbst()?.hp>0,20,false);Halt();}
   float t1=Time.realtimeSinceStartup+20;while(!Geh(Muehlenwelt.Truhe,1.9f)&&Time.realtimeSinceStartup<t1){Bild();yield return null;}Halt();Bild();
   netzHinweis="";Bild(KeyCode.E);Bild();Soll(netzHinweis.Contains("verbucht"),"Truhe erklärt den Lohn: "+netzHinweis);yield return Beleg("mn_truhe");
  }
  // ---- Hinaus durch den Stollen
  float bis=Time.realtimeSinceStartup+90;var aus=new Vector2(fahrt.g.shrines[7].x,fahrt.g.shrines[7].z-1.6f);
  while(NetzraumGriff(out _,out _)!=MuehleGriff.Ausgang&&Time.realtimeSinceStartup<bis){Geh(aus,.6f);Bild();yield return null;}Halt();Bild();yield return Beleg("mn_"+(ganz?"":"ab_")+"ausgang");
  Bild(KeyCode.E);yield return Warte(()=>fahrt.g.Bruch&&NetzSelbst()?.raum==-1&&!netzWandert,240);Soll(da&&weltprobeLeitung.Bereit,"wieder am Stauwerk "+fahrt.p.ort);Soll(muehleLage==null,"Raumstand ist geräumt");
  if(ganz){yield return Eine(4);var o=fahrt.MuellerOrt(out _);Soll(odoDa&&Vector2.Distance(fahrt.p.ort,o)<20,"Odo steht am Eingang");meldungBis=0;yield return Beleg("mn_odo");
   netzZiel=0;if(!NetzMuehleNah)yield return ZumTor();Bild(KeyCode.E);yield return Warte(()=>muehleTafel!=null&&hilfeOffen==null,20);Soll(da&&muehleTafel.mueller&&muehleTafel.grade[0].siege==1,"Tafel zählt den Sieg");yield return Beleg("mn_tafel_sieg");}
  Soll(Spielstaende()==stand,"kein Einzelspielstand geschrieben");
  Datei("stop");WeltprobeEnde();Check(schlecht==0,schlecht+" Abweichungen");Log("BESTANDEN muehlennetzprobe "+(ganz?"ganz":"abbruch"));Application.Quit(0);yield break;

  int Spielstaende()=>System.IO.Directory.GetFiles(report,"*.json",System.IO.SearchOption.AllDirectories).Length;
  IEnumerator ZumTor(){var o=fahrt.MuehlenEingang(out var b)+b*2.6f;float ende=Time.realtimeSinceStartup+30;while(!Geh(o,1.2f)&&Time.realtimeSinceStartup<ende){Bild();yield return null;}Halt();Bild();}
  IEnumerator Kampf(Func<bool> fertig,float sek,bool still){
   float ende=Time.realtimeSinceStartup+sek,log=0,ab=Time.realtimeSinceStartup;int ab0=bilder;
   while(!fertig()&&Time.realtimeSinceStartup<ende){
    var k=Spielen();if(fenster!="")Fenster("");Bild(k);yield return null;var m=muehleLage;if(m==null||still)continue;var s=NetzSelbst();
    if(m.kampf&&m.leute.Length>0)yield return Einmal("kampf");
    if(rufQuelle>0&&rufAb+rufDauer-Time.unscaledTime>.4f)yield return Einmal("ansage");
    if(m.rad>0)yield return Einmal(m.rad==s?.id?"rad_selbst":"rad");if(m.wehr>40&&!m.offen)yield return Einmal("wehr");if(m.hebel>0)yield return Einmal(m.hebel==s?.id?"hebel_selbst":"hebel");
    {int zs=NetzZielstufeHoechste(out _);if(zs>0){if(!gesehen.Contains("achtung"+zs))Log("Zielwarnung vom Server: "+Zielwort(zs));yield return Einmal("achtung"+zs);}}
    if(m.geflutet)yield return Einmal("geflutet");if(s?.hp<=0)yield return Einmal("gefallen");
    if(m.offen&&m.kampf)foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.stark==2&&n.hp>0&&NetzDistanz(n)<14){yield return Einmal("waechter");break;}
    if(m.leute!=null&&Array.Exists(m.leute,g=>g.hp<=0&&g.id!=s?.id))yield return Einmal("andere_gefallen");
    if(Time.realtimeSinceStartup>log){log=Time.realtimeSinceStartup+20;Log("Stand: "+((bilder-ab0)/(Time.realtimeSinceStartup-ab+.01f)).ToString("0")+" Bilder/s, hp "+s?.hp+" Ort "+fahrt.p.ort+" Wehr "+m.wehr+" Wasser "+m.wasser+" offen "+m.offen+" Kampf "+m.kampf+" · "+string.Join(", ",Array.ConvertAll(m.leute,g=>g.name+" "+g.hp)));}
   }
   Halt();
  }
 }
}
}
