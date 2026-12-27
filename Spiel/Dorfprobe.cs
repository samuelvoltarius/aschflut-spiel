using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 internal static double DorfKosten,DorfRechen;static double dorfRechenAb;internal static int DorfUeber16;static readonly System.Diagnostics.Stopwatch dorfUhr=new System.Diagnostics.Stopwatch();
 static partial void DorfMessen(bool an){if(an){dorfUhr.Restart();dorfRechenAb=Rechenzeit.Ms;}else{dorfUhr.Stop();DorfKosten=dorfUhr.Elapsed.TotalMilliseconds;double r=Rechenzeit.Ms-dorfRechenAb;DorfRechen=Math.Max(DorfRechen,r);if(r>16)DorfUeber16++;}}
 // Nur für --dorfprobe: Bedürfnisse und Uhr setzen, ohne die Regeln zu umgehen.
 // Freier Platz mit Sicht neben einer Person, damit die Probe die Figur nicht in ein Hindernis stellt.
 internal Vector2 DorfProbePlatz(string id){var o=DorfOrt(id).Value;for(float r=1.1f;r<3;r+=.4f)for(int i=0;i<16;i++){float w=i*Mathf.PI/8;var q=o+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*r;if(g.Frei(q,.34f,Offen)&&BedarfKontakt(o,q,14))return q;}return o+new Vector2(1.1f,0);}
 // Wer ruht wo, wer sieht wen, wer weiß was über die Spielfigur: für die Frage, warum eine Neuigkeit nicht weiterwandert.
 internal string DorfProbeRunde(){
  var t="";foreach(var a in Dorf.leute){var o=DorfOrt(a.id);if(!o.HasValue)continue;t+=" | "+DorfName(a.id)+" "+Dorfzweck.Name(a.zweck)+a.stufe+" "+o.Value.ToString("F1")+(a.grund==""?"":" "+a.grund)+" weiß "+DorfErinnerungenVon(a.id,"spieler").Count;
   if(DorfGesellig(a))foreach(var b in Dorf.leute)if(b!=a&&DorfGesellig(b)){var q=DorfOrt(b.id);if(!q.HasValue)continue;float d=(q.Value-o.Value).magnitude;if(d<6)t+=" ["+DorfName(b.id)+" "+d.ToString("F1")+" m "+(BedarfKontakt(o.Value,q.Value,5)?"sieht":DorfHoert(o.Value,q.Value)?"am selben Feuer":"verdeckt")+"]";}}
  return t;
 }
 internal void DorfProbeUhr(float stunde){k.zeit=Mathf.Floor(k.zeit/TalfaunaTal.TagLaenge+1)*TalfaunaTal.TagLaenge+Mathf.Repeat(stunde/24f-.5f,1f)*TalfaunaTal.TagLaenge;dorfTakt.Clear();}
 internal void DorfProbeRuhe(){dorfTakt.Clear();foreach(var a in Dorf.leute){a.durst=a.hunger=a.muede=a.kaelte=5;a.warte=0;}if(Wirtschaft?.fachleute!=null)foreach(var a in Wirtschaft.fachleute)a.hunger=5;}
}
public partial class Ablauf {
 // C10: Tagesablauf, Wetter, Kälte, Gefahr, Brand, Erinnerung, Unterbrechung und Laden an den echten Personen.
 IEnumerator Dorfprobe(){
  int fehler=0,geprueft=0;var dichte=CultureInfo.InvariantCulture;
  void Info(string t)=>Log("DORF | "+t);
  void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | DORF | "+t);}}
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);
  Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
  var wetter=new Vector4(0,16,0,1);f.DorfWetter=()=>wetter;
  if(Flag("--ohnezuzug"))f.KetteOhneNachzug(); // Gegenprobe: das Dorf ohne Imker und Gerber
  string[] kern={Fahrt.MuellerPerson,Fahrt.BaeckerPerson,"dorf.feldkraft",SchmiedPerson.Id};
  var letzte=new Dictionary<string,Vector2>();float sprung=0,eng=9;int engZahl=0;double ms=0,dorfMs=0,dorfSpitze=0;int schritte=0,spitzen=0;string sprungWer="",engWer="";float spitze=0;var uhr=new System.Diagnostics.Stopwatch();
  void Lauf(float sekunden,Func<bool> bis=null){
   for(float t=0;t<sekunden;t+=.05f){
    f.p.hueter=1;if(f.p.hp<1)f.p.hp=1;uhr.Restart();f.Tick(.05f);uhr.Stop();dorfMs+=Fahrt.DorfKosten;dorfSpitze=Math.Max(dorfSpitze,Fahrt.DorfKosten);ms+=uhr.Elapsed.TotalMilliseconds;if(uhr.Elapsed.TotalMilliseconds>25){spitzen++;if(spitzen<=12){string wer="";foreach(var x in f.Dorf.leute)if(x.stufe>0)wer+=" "+Fahrt.DorfName(x.id)+" "+Dorfzweck.Name(x.zweck)+x.stufe;Info("Spitze "+uhr.Elapsed.TotalMilliseconds.ToString("F0")+" ms, davon Dorf "+Fahrt.DorfKosten.ToString("F1")+", bei Schritt "+schritte+wer);}}spitze=Mathf.Max(spitze,(float)uhr.Elapsed.TotalMilliseconds);schritte++;
    foreach(var id in kern){var o=f.DorfOrt(id);if(!o.HasValue)continue;if(letzte.TryGetValue(id,out var v)&&Vector2.Distance(v,o.Value)>sprung){sprung=Vector2.Distance(v,o.Value);var x=f.DorfPersonVon(id);sprungWer=Fahrt.DorfName(id)+" "+x?.grund+" "+x?.stufe+" bei Schritt "+schritte;}letzte[id]=o.Value;}
    for(int i=0;i<kern.Length;i++)for(int j=i+1;j<kern.Length;j++){var a=f.DorfOrt(kern[i]);var b=f.DorfOrt(kern[j]);if(!a.HasValue||!b.HasValue)continue;float d=Vector2.Distance(a.Value,b.Value);if(d<eng){eng=d;engWer=Fahrt.DorfName(kern[i])+" und "+Fahrt.DorfName(kern[j]);}if(d<.6f)engZahl++;}
    if(bis!=null&&bis())return;
   }
  }
  bool Zweck(string id,int z){var a=f.DorfPersonVon(id);return a!=null&&a.zweck==z;}
  bool Dort(string id,int z){var a=f.DorfPersonVon(id);return a!=null&&a.zweck==z&&a.stufe==2;}
  bool Alle(Func<string,bool> q){foreach(var id in kern)if(!q(id))return false;return true;}
  bool Einer(Func<string,bool> q){foreach(var id in kern)if(q(id))return true;return false;}
  bool Frei()=>Alle(id=>f.DorfPersonVon(id)?.stufe==0);
  void Stand(string wo){foreach(var a in f.Dorf.leute){var o=f.DorfOrt(a.id);Info(wo+" | "+Fahrt.DorfName(a.id)+" | "+Dorfzweck.Name(a.zweck)+" "+a.stufe+" | "+a.grund+" | Ort "+(o.HasValue?o.Value.ToString("F1"):"-")+" | Hunger "+f.DorfHunger(a.id).ToString("F0",dichte)+" Durst "+a.durst.ToString("F0",dichte)+" Müde "+a.muede.ToString("F0",dichte)+" Kalt "+a.kaelte.ToString("F0",dichte));}}
  IEnumerator Bild(string name,string id){
   var o=f.DorfOrt(id);if(!o.HasValue)yield break;f.p.ort=f.g.Nahe(o.Value+new Vector2(3.4f,2.2f),.4f,true,o.Value);
   for(int i=0;i<24;i++){f.Tick(.04f);InsBild(.04f,i==0);Mitspieler(.04f);if(i%6==0)yield return null;}
   foreach(var x in kern){var y=f.DorfOrt(x);if(y.HasValue)letzte[x]=y.Value;}
   o=f.DorfOrt(id);var q=f.g.Szene(o.Value)+Vector3.up*1.1f;float weite=0,gier=.45f;for(int i=0;i<24;i++){float y=i*Mathf.PI/12;Blick(q,.24f,y,5.6f);var ab=cam.transform.position-q;float d=Physics.SphereCast(q,.25f,ab.normalized,out var hit,ab.magnitude,~0,QueryTriggerInteraction.Ignore)?hit.distance:ab.magnitude;if(d>weite+.05f){weite=d;gier=y;}}Blick(q,.24f,gier,5.6f);Mitspieler(.01f);yield return null;Foto("Dorf_"+name,1280,800);
  }
  f.DorfProbeUhr(9);Lauf(2);Stand("Morgen");
  foreach(var id in kern)Soll(f.DorfPersonVon(id)!=null&&f.DorfOrt(id).HasValue&&f.DorfArbeitsort(id).HasValue,Fahrt.DorfName(id)+" hat Person, Ort und Arbeitsplatz");

  // Ein ganzer Tag: Pausen, Wasser, Essen, Feierabend, Nacht.
  var gesehen=new Dictionary<string,HashSet<int>>();foreach(var id in kern)gesehen[id]=new HashSet<int>();var zeitFrei=new Dictionary<string,int>();int takte=0;var anker=new Dictionary<string,Vector3>();float haengt=0;string haengtWer="",sperrt="";var zuletzt=new Dictionary<string,string>();
  Lauf(300,()=>{takte++;foreach(var a in f.Dorf.leute){string id=a.id;string plan=Dorfzweck.Name(a.zweck)+" "+a.stufe+" | "+a.grund+" | Nacht "+f.DorfNacht;if(!zuletzt.TryGetValue(id,out var alt)||alt!=plan){zuletzt[id]=plan;Info("Plan | "+(takte*.05f).ToString("F1",dichte)+" s | "+Fahrt.DorfName(id)+" | "+plan+" | Müde "+a.muede.ToString("F0",dichte));}
   var wo=f.DorfOrt(id);if(wo.HasValue){float jetzt=takte*.05f;if(a.stufe!=1&&a.stufe!=3||!anker.TryGetValue(id,out var an)||(new Vector2(an.x,an.y)-wo.Value).sqrMagnitude>1.5f)anker[id]=new Vector3(wo.Value.x,wo.Value.y,jetzt);else if(jetzt-an.z>haengt){haengt=jetzt-an.z;haengtWer=Fahrt.DorfName(id)+" "+wo.Value.ToString("F1");}
    if(takte%20==0&&a.stufe==2&&(a.zweck==Dorfzweck.Pause||a.zweck==Dorfzweck.Nachtruhe)&&a.grund!="Ruht am Arbeitsplatz"&&f.DorfVersperrt(wo.Value,Fahrt.DorfVorbei)&&!sperrt.Contains(Fahrt.DorfName(id)))sperrt+=" "+Fahrt.DorfName(id)+" "+wo.Value.ToString("F2");}
   // Wer unterwegs ist, meldet alle 5 s Ort, Ziel und wer nah steht: so zeigt sich, wer wen aufhält.
   if(takte%100==0&&(a.stufe==1||a.stufe==3)){string nah="";var ao=f.DorfOrt(id);foreach(var x in f.Dorf.leute){var xo=f.DorfOrt(x.id);if(x!=a&&ao.HasValue&&xo.HasValue&&(xo.Value-ao.Value).sqrMagnitude<2.6f)nah+=" "+Fahrt.DorfName(x.id)+" "+xo.Value.ToString("F2")+" "+Dorfzweck.Name(x.zweck)+x.stufe;}Info("Gang | "+(takte*.05f).ToString("F0",dichte)+" s | "+Fahrt.DorfName(id)+" | "+a.stufe+" | "+(ao.HasValue?ao.Value.ToString("F2"):"-")+" → "+(a.index<a.weg.Count?a.weg[a.index].ToString("F2"):"-")+" "+a.index+"/"+a.weg.Count+" Heim "+a.Heim.ToString("F1")+" | Versuche "+a.versuche+" | Wagen "+(ao.HasValue?f.KarrenTiefe(ao.Value,.34f):-9).ToString("F2",dichte)+" | Nah:"+nah);}if(a.stufe==2&&gesehen.TryGetValue(id,out var bei))bei.Add(a.zweck);if(a.stufe==0)zeitFrei[id]=(zeitFrei.TryGetValue(id,out int n)?n:0)+1;}return false;});
  foreach(var id in kern){var l=new List<string>();foreach(int z in gesehen[id])l.Add(Dorfzweck.Name(z));Info("Tag | "+Fahrt.DorfName(id)+" | "+string.Join(", ",l)+" | am Arbeitsplatz "+(100f*(zeitFrei.TryGetValue(id,out int n)?n:0)/Mathf.Max(1,takte)).ToString("F0",dichte)+" %");
   Soll(gesehen[id].Contains(Dorfzweck.Trinken),Fahrt.DorfName(id)+" hat getrunken");Soll(gesehen[id].Contains(Dorfzweck.Pause),Fahrt.DorfName(id)+" hat Pause gemacht");Soll(gesehen[id].Contains(Dorfzweck.Nachtruhe)||f.DorfHaus(id)!=null,Fahrt.DorfName(id)+" hat nachts geruht");}
  Soll(haengt<30,"Niemand hängt unterwegs fest, am längsten "+haengt.ToString("F0",dichte)+" s "+haengtWer);Soll(sperrt=="","Niemand ruht in einem Durchgang"+sperrt);
  int gespraeche=0;foreach(var b in f.Dorf.bindungen)gespraeche+=b.gespraeche;Soll(gespraeche>0,"Bewohner haben miteinander gesprochen, "+gespraeche+" Gespräche");
  Info("Tag | Dorf allein Mittel "+(dorfMs/schritte).ToString("F3",dichte)+" ms, Spitze "+dorfSpitze.ToString("F1",dichte)+" ms; reine Rechenzeit höchstens "+Fahrt.DorfRechen.ToString("F1",dichte)+" ms, über 16 ms "+Fahrt.DorfUeber16+" von "+schritte+" Schritten");Info("Tag | Schrittkosten Mittel "+(ms/schritte).ToString("F2",dichte)+" ms, Spitze "+spitze.ToString("F1",dichte)+" ms");Stand("Nach einem Tag");yield return null;

  // Pause im Bild
  f.DorfProbeUhr(13.9f);f.DorfProbeRuhe();foreach(var a in f.Dorf.leute)a.muede=85;Lauf(60,()=>Einer(id=>Dort(id,Dorfzweck.Pause)));foreach(var id in kern)if(Dort(id,Dorfzweck.Pause)){yield return Bild("Pause",id);break;}
  // Zwei stehen zusammen: Sie wenden sich einander zu, ohne ihren Platz zu verlassen. Danach gilt wieder der alte Stand.
  {string einer=null;foreach(var id in kern)if(Dort(id,Dorfzweck.Pause)){einer=id;break;}string zweiter=null;foreach(var id in kern)if(id!=einer&&!Dort(id,Dorfzweck.Pause)){zweiter=id;break;}
   if(einer==null||zweiter==null)Soll(false,"Zwei zum Zusammenstehen");else{
    var a=f.DorfPersonVon(einer);var b=f.DorfPersonVon(zweiter);var altB=JsonUtility.ToJson(b);var ortB=f.DorfOrt(zweiter).Value;float bisA=a.bis,blickX=a.blickX,blickZ=a.blickZ;
    var oa=f.DorfOrt(einer).Value;var ob=f.DorfProbePlatz(einer);f.DorfSetze(zweiter,ob);b.stufe=2;b.zweck=Dorfzweck.Pause;a.bis=b.bis=f.k.zeit+60;a.rede=b.rede=f.k.zeit+40;
    var hin=(ob-oa).normalized;var weg=new Vector2(-hin.y,hin.x);var qa=oa+weg*3;var qb=ob+weg*3;a.blickX=qa.x;a.blickZ=qa.y;b.blickX=qb.x;b.blickZ=qb.y;
    for(int i=0;i<50;i++){f.DorfGeht(einer,out _);f.DorfGeht(zweiter,out _);f.Tick(.04f);}
    f.DorfGeht(einer,out var va);f.DorfGeht(zweiter,out var vb);float wa=Vector2.Angle(va,hin),wb=Vector2.Angle(vb,-hin);
    Soll(a.stufe==2&&b.stufe==2&&wa<60&&wb<60,"Zusammen stehen "+Vector2.Distance(oa,ob).ToString("F1",dichte)+" m auseinander, Blick aneinander vorbei "+wa.ToString("F0",dichte)+" und "+wb.ToString("F0",dichte)+" Grad, vorher 90");
    yield return Bild("Zusammen",einer);JsonUtility.FromJsonOverwrite(altB,b);f.DorfSetze(zweiter,ortB);a.bis=bisA;a.blickX=blickX;a.blickZ=blickZ;letzte[zweiter]=ortB;}}

  // Regen und Gewitter: unter ein Dach, danach zurück.
  f.DorfProbeUhr(9);f.DorfProbeRuhe();Lauf(60,Frei);f.DorfProbeRuhe();wetter=new Vector4(.9f,12,1,5);float nass=0;Lauf(120,()=>{nass+=.05f;return Alle(id=>f.DorfHimmel(f.DorfOrt(id).Value)<.6f);});Info("Trocken nach "+nass.ToString("F0",dichte)+" s");Stand("Gewitter");
  int trocken=0;foreach(var id in kern)if(f.DorfHimmel(f.DorfOrt(id).Value)<.6f)trocken++;Soll(trocken==kern.Length,"Im Gewitter unter Dach: "+trocken+" von "+kern.Length);
  foreach(var id in kern)if(Dort(id,Dorfzweck.Schutz)){yield return Bild("Gewitter",id);break;}
  // Uhr zurück auf den Vormittag: sonst zählt die Mittagspause als "nicht zurückgekehrt".
  f.DorfProbeUhr(9);wetter=new Vector4(0,16,0,1);float regenEnde=f.k.zeit;
  // Wer zurück ist, darf gleich weiterarbeiten: Müller und Bäcker holen dann selbst Korn und Mehl. Gezählt wird, wer an seinem Platz ankam.
  var zurueck=new HashSet<string>();string gang="";Lauf(60,()=>{foreach(var id in kern){if((f.DorfOrt(id).Value-f.DorfArbeitsort(id).Value).sqrMagnitude<4&&f.DorfPersonVon(id)?.stufe==0&&zurueck.Add(id))gang+=" | "+Fahrt.DorfName(id)+" am Platz nach "+(f.k.zeit-regenEnde).ToString("F1",dichte)+" s";}return Frei();});
  bool Holt(string id){var x=f.WirtschaftFach(id);return x!=null&&(x.phase==1||x.phase==2);}foreach(var id in kern)if(Holt(id))gang+=" | "+Fahrt.DorfName(id)+" unterwegs, Phase "+f.WirtschaftFach(id).phase+", holt bei "+f.WirtschaftFach(id).quelle;Info("Rückkehr"+gang);Info("Rückkehr nach "+(f.k.zeit-regenEnde).ToString("F1",dichte)+" s");Soll(Alle(id=>zurueck.Contains(id)&&(Holt(id)||(f.DorfOrt(id).Value-f.DorfArbeitsort(id).Value).sqrMagnitude<4)),"Nach dem Regen wieder am Arbeitsplatz");Stand("Nach dem Regen");

  // Kälte: zum Feuer, Kälte sinkt.
  f.DorfProbeUhr(9);f.DorfProbeRuhe();wetter=new Vector4(0,-6,0,1);Lauf(90,()=>Einer(id=>Dort(id,Dorfzweck.Waerme)));string warm=null;foreach(var id in kern)if(Dort(id,Dorfzweck.Waerme))warm=id;if(warm==null)Stand("Frost");Soll(warm!=null,"Bei Frost am Feuer: "+Fahrt.DorfName(warm));
  if(warm!=null){float kalt=f.DorfPersonVon(warm).kaelte;yield return Bild("Kaelte",warm);Lauf(6);Soll(f.DorfPersonVon(warm).kaelte<kalt,"Am Feuer aufgewärmt von "+kalt.ToString("F0",dichte)+" auf "+f.DorfPersonVon(warm).kaelte.ToString("F0",dichte));}
  wetter=new Vector4(0,16,0,1);f.DorfProbeRuhe();Lauf(60,Frei);

  // Echte Ware: Das reife Feld wird von Hand geerntet, danach arbeitet die vorhandene Kette Mühle und Backstube.
  f.DorfProbeUhr(9);f.DorfProbeRuhe();Lauf(40,Frei);f.p.ort=f.Wirtschaft.Platz(0);f.k.gefahr=0;f.k.heimkehr=0;Soll(f.WirtschaftArbeit(0),"Ernte begonnen");Lauf(60,()=>f.AktuelleBerufsaktion?.phase==3);Info("Korn auf dem Hof "+f.Wirtschaft.buch.Bestand("dorf.hof","getreide"));
  // Angriff mitten in der Schicht: Arbeit unterbrochen, Flucht oder Hilfe, danach Fortsetzung und genau eine Buchung.
  f.DorfProbeUhr(9);f.DorfProbeRuhe();Lauf(40,Frei);var mueller=f.WirtschaftFach(Fahrt.MuellerPerson);var buch=f.Wirtschaft.buch;
  // Das Dorf mahlt seit der Dorfkette auch ohne Vertrag. Die Probe braucht eine leere Mehlkammer und Korn auf dem Hof, sonst nimmt der Müller den Vertrag nicht an.
  if(buch.Frei("dorf.muehle","mehl")>0)buch.Uebertragen("dorf.muehle","dorf.baecker","mehl",buch.Frei("dorf.muehle","mehl"),0);if(buch.Akt(KettenRegel.Ackerhof)!=null&&buch.Frei("dorf.hof","getreide")+buch.Frei("dorf.muehle","getreide")<3)buch.Uebertragen(KettenRegel.Ackerhof,"dorf.hof","getreide",3,0);
  // Ebenso Lohn in der Mühlenkasse: Mit leerer Kasse wartet der Müller zu Recht auf den nächsten Verkauf, und der Angriff fiele in den Abend.
  foreach(var geber in new[]{"dorf.hof","dorf.baecker"}){long mangel=20-(long)buch.Geld("dorf.muehle");if(mangel>0)buch.Uebertragen(geber,"dorf.muehle","",0,(int)Math.Min(mangel,(long)buch.Geld(geber)));}
  mueller.freigegeben=true;  f.DorfProbeUhr(7.5f);f.DorfProbeRuhe();int wegphase=-1;string warum="";Lauf(120,()=>{if(mueller.phase!=wegphase||mueller.grund!=warum){wegphase=mueller.phase;warum=mueller.grund;Info("Müller | Wegphase "+wegphase+" | "+warum+" | Stunde "+f.DorfStunde.ToString("F1",dichte)+" | Korn "+buch.Bestand("dorf.muehle","getreide")+" | Mehl "+buch.Frei("dorf.muehle","mehl")+" | Stunden frei "+buch.ArbeitFrei(Fahrt.MuellerPerson)+" | Kasse "+buch.Geld("dorf.muehle"));}return f.AktuelleBerufsaktion!=null&&f.AktuelleBerufsaktion.akteur==Fahrt.MuellerPerson&&f.AktuelleBerufsaktion.phase==1&&f.AktuelleBerufsaktion.fortschritt>2;});
  var v=f.AktuelleBerufsaktion;Soll(v!=null&&v.akteur==Fahrt.MuellerPerson&&v.phase==1,"Müller mahlt"+(v==null?"":" · "+v.fortschritt.ToString("F1",dichte)+" s"));
  int mehl=buch.Bestand("dorf.muehle","mehl");float stand=v?.fortschritt??0;
  f.p.ort=f.g.Nahe(mueller.Ort+new Vector2(11,3),.4f,true,mueller.Ort);
  var tier=f.Stelle(0,mueller.Ort+new Vector2(5.5f,0),0);tier.tempo=0;tier.alarm=0;Info("Gegner "+tier.name+" "+Vector2.Distance(tier.ort,mueller.Ort).ToString("F1",dichte)+" m");
  Lauf(6,()=>f.DorfFuehrt(Fahrt.MuellerPerson));var am=f.DorfPersonVon(Fahrt.MuellerPerson);Stand("Angriff");
  Soll(am.zweck==Dorfzweck.Flucht||am.zweck==Dorfzweck.Hilfe,"Müller reagiert: "+Dorfzweck.Name(am.zweck));Soll(v!=null&&v.phase==2,"Arbeit unterbrochen: "+v?.grund);
  yield return Bild("Gefahr",Fahrt.MuellerPerson);
  bool kampf=false;Lauf(60,()=>{kampf|=Dort(SchmiedPerson.Id,Dorfzweck.Abwehr);return kampf||tier.hp<=0;});Soll(kampf,"Der Schmied stellt sich dem Gegner");if(kampf)yield return Bild("Abwehr",SchmiedPerson.Id);
  // Speichern mitten in der Gefahr, laden, gleicher Stand.
  Soll(Spielstand.Speichere(f,out string fehlt),"Gesichert während der Gefahr "+fehlt);var chronik=Spielstand.Lade(0,out fehlt,true);Soll(chronik!=null&&!string.IsNullOrEmpty(chronik.dorfleben),"Spielstand gelesen "+fehlt);
  if(chronik!=null){var g2=new Fahrt(0,0,2,stand:chronik);g2.DorfWetter=()=>wetter;g2.Tick(.02f);var a2=g2.DorfPersonVon(Fahrt.MuellerPerson);Soll(g2.DorfSpeicherOk&&a2!=null&&a2.zweck==am.zweck&&a2.stufe>0,"Nach dem Laden weiter: "+Dorfzweck.Name(a2?.zweck??0));
   g2.k.gegner.Clear();for(int i=0;i<4000&&(g2.AktuelleBerufsaktion?.phase!=3||g2.DorfFuehrt(Fahrt.MuellerPerson));i++)g2.Tick(.05f);var v2=g2.AktuelleBerufsaktion;Info("Geladen | Arbeit "+v2?.id+" Phase "+v2?.phase+" | Mehl "+mehl+" → "+g2.Wirtschaft.buch.Bestand("dorf.muehle","mehl")+" | zuletzt "+g2.WirtschaftFach(Fahrt.MuellerPerson).arbeitZuletzt);
   Soll(v2!=null&&v!=null&&v2.id==v.id&&v2.phase==3&&v2.gebucht,"Schicht nach dem Laden beendet, einmal gebucht");}
  yield return null;
  Lauf(90,()=>tier.hp<=0&&v?.phase==3);Soll(tier.hp<=0,"Gegner vertrieben, Leben "+tier.hp.ToString("F0",dichte));Soll(v!=null&&v.phase==3&&v.gebucht&&v.fortschritt>=stand,"Unterbrochene Arbeit ohne Eingriff beendet");
  f.k.gegner.Clear();f.DorfProbeUhr(9);Lauf(90,()=>Frei()&&Alle(id=>f.WirtschaftFach(id)==null||f.WirtschaftFach(id).phase==0));Stand("Danach");Soll(Alle(id=>(f.DorfOrt(id).Value-f.DorfArbeitsort(id).Value).sqrMagnitude<4),"Nach der Gefahr alle zurück");
  // Ein Endgegner wird nicht angegriffen, alle in der Nähe fliehen.
  f.DorfProbeUhr(9);f.DorfProbeRuhe();Lauf(60,Frei);f.DorfProbeRuhe();var boss=f.Stelle(9,f.Schmied.Ort+new Vector2(6,1),0);boss.tempo=0;Lauf(6,()=>f.DorfFuehrt(SchmiedPerson.Id));Soll(Zweck(SchmiedPerson.Id,Dorfzweck.Flucht),"Vor "+boss.name+" flieht auch der Schmied");f.k.gegner.Clear();Lauf(60,Frei);

  // Verletzte Spielfigur
  f.DorfProbeRuhe();var helfer=f.DorfOrt(Fahrt.BaeckerPerson).Value;f.p.ort=f.g.Nahe(helfer+new Vector2(4,0),.4f,true,helfer);f.p.hp=f.fx.hp*.2f;float vor=f.p.hp;Lauf(25,()=>f.p.hp>vor+f.fx.hp*.15f);Soll(f.p.hp>vor+f.fx.hp*.15f,"Verletzte Spielfigur versorgt, Leben "+vor.ToString("F0",dichte)+" → "+f.p.hp.ToString("F0",dichte));f.p.hp=f.fx.hp;Lauf(40,Frei);

  // Brand: Wasser holen und löschen.
  f.DorfProbeRuhe();brandstoff.SetzeWetter(.2f,0,.1f,99);Vector2 feld=f.DorfOrt("dorf.feldkraft").Value;var knoten=brandstoff.Pflanze(Brandart.Holz,feld+new Vector2(9,0),.05f);brandstoff.Zuende(knoten.Ort,.5f,5);Soll(knoten.Brennt,"Holz brennt");
  Lauf(90,()=>{brandstoff.Tick(.05f);return !knoten.Brennt;});Soll(!knoten.Brennt,"Brand gelöscht, Feuchte "+knoten.Feuchte.ToString("F2",dichte));Stand("Brand");Lauf(60,Frei);

  // Erinnerung: Geschenk, Sieg, Schaden, Weitererzählen, Ansprechen.
  f.DorfProbeRuhe();var baecker=f.WirtschaftFach(Fahrt.BaeckerPerson);baecker.freigegeben=true;f.DorfProbeUhr(8);Lauf(100,()=>buch.Bestand("dorf.baecker","brot")>0);Soll(buch.Uebertragen("dorf.baecker","spieler","brot",1,0),"Brot aus der Kette: "+buch.Bestand("dorf.baecker","brot")+" übrig");Lauf(40,()=>baecker.phase==0&&!f.DorfFuehrt(baecker.id));baecker.hunger=50;f.p.ort=baecker.Ort+new Vector2(1.2f,0);f.k.gefahr=0;
  Soll(f.WirtschaftFachBrotSchenken(baecker.id,out string brot),"Brot geschenkt: "+brot);Soll(f.DorfErinnerungenVon(baecker.id,"spieler").Exists(e=>e.was.Contains("Brot")),"Bäcker erinnert sich an das Brot");
  Lauf(1.2f);f.p.ort=baecker.Ort+new Vector2(1.2f,0);f.s.siege++;Lauf(1.2f);Soll(f.DorfErinnerungenVon(baecker.id,"spieler").Exists(e=>e.was.Contains("besiegt")),"Bäcker sah den Sieg");
  Soll(f.Interaktion()&&f.DorfRedeName=="Bäcker","Ansprechen: "+f.DorfRedeText);
  // Zwei Leute am selben Feuer tauschen aus, was nur einer wusste.
  int gehoert=0,runde=0;f.DorfProbeUhr(19.4f);f.DorfProbeRuhe();Lauf(110,()=>{if(runde++%200==0)Info("Runde "+(runde/20)+" s"+f.DorfProbeRunde());gehoert=0;foreach(var id in kern)if(id!=baecker.id)foreach(var e in f.DorfErinnerungenVon(id,"spieler"))if(!string.IsNullOrEmpty(e.quelle))gehoert++;return gehoert>0;});Soll(gehoert>0,"Weitererzählt an andere: "+gehoert);
  int haus=-1;string zeuge=null;float weit=1e9f;for(int i=0;i<Fahrt.HausAnzahl;i++)foreach(var id in kern){float d=(f.DorfOrt(id).Value-Fahrt.HausOrt[i]).sqrMagnitude;if(d<weit){weit=d;haus=i;zeuge=id;}}
  f.DorfProbeUhr(9);f.DorfProbeRuhe();Lauf(40,Frei);f.p.ort=f.g.Nahe(f.DorfOrt(zeuge).Value+new Vector2(1.5f,0),.4f,true,f.DorfOrt(zeuge).Value);Lauf(1.2f);int vorher=f.DorfVerhaeltnis(zeuge,"spieler");f.DorfStossquelle="spieler";for(int n=0;n<40&&f.Hauslast(haus)<.3f;n++)f.Hausstoss(Fahrt.HausOrt[haus]+Fahrt.HausVorn(haus)*9,Fahrt.HausOrt[haus],2.4f,false);string nach="";Lauf(3,()=>{foreach(var a in f.Dorf.leute)if(nach==""&&a.partner!="weg"&&Zweck(a.id,Dorfzweck.Nachsehen))nach=Fahrt.DorfName(a.id);return false;});
  Info("Haus "+haus+" | "+Mathf.Sqrt(weit).ToString("F1",dichte)+" m zu "+Fahrt.DorfName(zeuge));Soll(f.DorfErinnerungenVon(zeuge).Exists(e=>e.was.Contains("Haus")),"Hausschaden bemerkt");Soll(nach!="","Jemand sieht nach dem Haus"+(nach==""?"":": "+nach));Info("Verhältnis "+vorher+" → "+f.DorfVerhaeltnis(zeuge,"spieler"));

  // Weg blockiert: Die Spielfigur steht im Weg, niemand läuft hindurch, das Ziel wird trotzdem erreicht.
  f.DorfProbeRuhe();Lauf(60,Frei);f.DorfProbeRuhe();var durst=f.DorfPersonVon(Fahrt.MuellerPerson);durst.durst=90;Lauf(20,()=>durst.stufe==1);if(durst.stufe!=1)Info("Müller geht nicht: Stufe "+durst.stufe+" "+durst.grund+" Warte "+durst.warte+" Durst "+durst.durst); // Wasser wird alle 15 s versucht
  float naechste=9;if(durst.stufe==1){Lauf(1);var o=f.DorfOrt(durst.id).Value;var ziel=durst.index<durst.weg.Count?durst.weg[durst.index]:durst.Ziel;f.p.ort=o+(ziel-o).normalized*1.6f;Lauf(60,()=>{naechste=Mathf.Min(naechste,Vector2.Distance(f.p.ort,f.DorfOrt(durst.id).Value));return durst.stufe==2;});}
  Stand("Weg");Soll(durst.stufe==2&&durst.zweck==Dorfzweck.Trinken,"Umgeht die stehende Spielfigur, kleinster Abstand "+naechste.ToString("F2",dichte)+" m");Soll(naechste>.6f,"Läuft nicht durch die Spielfigur");if(durst.stufe==2)yield return Bild("Trinken",durst.id);

  // Alte und beschädigte Stände
  Soll(Spielstand.Speichere(f,out fehlt),"Gesichert "+fehlt);chronik=Spielstand.Lade(0,out fehlt,true);
  if(chronik!=null){var g3=new Fahrt(0,0,2,stand:chronik);g3.Tick(.02f);Soll(g3.Dorf.erinnerungen.Count==f.Dorf.erinnerungen.Count&&g3.Dorf.bindungen.Count==f.Dorf.bindungen.Count,"Erinnerungen und Beziehungen geladen: "+g3.Dorf.erinnerungen.Count+"/"+g3.Dorf.bindungen.Count);
   chronik.dorfleben=null;var g4=new Fahrt(0,0,2,stand:chronik);g4.Tick(.02f);Soll(g4.DorfSpeicherOk&&g4.Dorf.erinnerungen.Count==0&&Spielstand.Speichere(g4,out fehlt),"Alter Stand ohne Dorfleben lädt und sichert "+fehlt);
   chronik.dorfleben="{defekt";var g5=new Fahrt(0,0,2,stand:chronik);g5.Tick(.02f);g5.DorfSichern();Soll(!g5.DorfSpeicherOk&&g5.s.dorfleben=="{defekt","Unlesbarer Text bleibt unangetastet, das Spiel läuft");}
  Soll(sprung<.15f+2.7f*.05f,"Kein Versetzen, größter Schritt "+sprung.ToString("F3",dichte)+" m, "+sprungWer);Soll(engZahl==0,"Niemand geht durch einen anderen, kleinster Abstand "+eng.ToString("F2",dichte)+" m "+engWer+", Takte unter 0,6 m: "+engZahl);
  Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
