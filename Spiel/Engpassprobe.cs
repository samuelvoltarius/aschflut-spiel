using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 // Nur für --engpassprobe. Ein Ziel nahe dem gewünschten, zu dem es von hier wirklich einen Weg gibt .
 internal Vector2? EngpassProbeZiel(Vector2 von,Vector2 ziel){for(int ring=0;ring<8;ring++)for(int i=0;i<(ring==0?1:12);i++){var q=ziel+Richtung(i*Mathf.PI/6)*ring*.6f;if(!BotPunkt(q)||DorfBesetzt(q,1.2f,null))continue;DorfSucheAmStueck=true;dorfSuchen=0;dorfRechnet=false;var w=new List<Vector2>();bool da=DorfPfad(von,q,w);DorfSucheAmStueck=false;dorfRechnet=false;if(da)return q;}return null;}
 // Lage aus wirt-200, Sekunde 180: Vier schlafen am Feuer, der Müller will nachts noch an seinen Platz dahinter.
 internal void EngpassProbeSchlaf(string id,Vector2 ort){var a=DorfPersonVon(id);DorfSetze(id,ort);a.zweck=Dorfzweck.Nachtruhe;a.stufe=2;a.muede=60;a.weg.Clear();a.index=0;a.bis=k.zeit+200;}
 internal bool EngpassProbeGang(string id,Vector2 ort,Vector2 ueber,Vector2 ziel){var a=DorfPersonVon(id);DorfSetze(id,ort);a.stufe=0;a.muede=60;DorfSucheAmStueck=true;dorfSuchen=0;dorfRechnet=false;bool da=DorfGehe(a,ort,ziel,Dorfzweck.Nachtruhe,"","Engpassprobe");if(da)a.weg=new List<Vector2>{ueber,ziel};DorfSucheAmStueck=false;dorfRechnet=false;return da;}
 internal string EngpassProbeAm(string wer,Vector2 q){foreach(var id in dorfIds)if(id!=wer&&DorfOrt(id) is Vector2 o&&(o-q).sqrMagnitude<1.5f)return " am Ziel steht "+DorfName(id);return "";}
 internal string EngpassProbeWeg(string id)=>EngpassText(DorfPersonVon(id).weg);
 internal void EngpassProbeStelle(string id,Vector2 ort,Vector2 heim,Vector2 von){var a=DorfPersonVon(id);DorfSetze(id,ort);a.zweck=Dorfzweck.Pause;a.heimX=heim.x;a.heimZ=heim.y;DorfSucheAmStueck=true;dorfSuchen=0;dorfRechnet=false;DorfHeim(a,von,"Engpassprobe");while(a.weg.Count>1&&(a.weg[0]-ort).sqrMagnitude<.3f)a.weg.RemoveAt(0);dorfRechnet=false;DorfSucheAmStueck=false;}
}
public partial class Ablauf {
 // Ein ganzer Dorftag je Startzeit (von wirtschaft, wirt-212): Schon Sekunden Unterschied führen andere Leute an der Engstelle zusammen.
 // Der Gegenlauf sucht zuerst einen Beginn, an dem es ohne die Regel wirklich länger als 30 s klemmt. Genau dieser Beginn läuft danach mit Regel.
 // Eine feste Uhrzeit reicht nicht: Jede Änderung am Tagesablauf verschiebt die Begegnung (9,00 klemmte bis Runde 33, danach nicht mehr).
 IEnumerator Engezeitenprobe(){Fahrt.EngeOhne=Arg("--engeohne")??"";
  int fehler=0;Bereit();ton.stumm=true;float haengt=0;string wer="";int lang=0;Fahrt f=null;
  IEnumerator Tag(float beginn,bool regel){
   Fahrt.EngpassRegel=regel;f=new Fahrt(0,0,2);if(Flag("--ohnezuzug"))f.KetteOhneNachzug();f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);f.WirtschaftAktivieren();f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);if(Flag("--engefest"))DorfAufbauen(f);
   var wetter=new Vector4(0,16,0,1);f.DorfWetter=()=>wetter;f.DorfProbeUhr(beginn);
   var anker=new Dictionary<string,Vector3>();haengt=0;wer="";lang=0;
   for(int i=0;i<6040;i++){f.p.hueter=1;if(f.p.hp<1)f.p.hp=1;f.Tick(.05f);float jetzt=i*.05f;
    foreach(var a in f.Dorf.leute){var wo=f.DorfOrt(a.id);if(!wo.HasValue)continue;if(a.stufe!=1&&a.stufe!=3||!anker.TryGetValue(a.id,out var an)||(new Vector2(an.x,an.y)-wo.Value).sqrMagnitude>1.5f)anker[a.id]=new Vector3(wo.Value.x,wo.Value.y,jetzt);
     else{float d=jetzt-an.z;if(d>=30&&d<30.05f)lang++;if(regel&&Flag("--engegrund")&&(d>=8&&d<8.05f||d>=25&&d<25.05f))Log("ENGE | Grund | "+beginn.ToString("F2")+" | "+jetzt.ToString("F0")+" s | "+f.EngeGrund(a.id));if(d>haengt){haengt=d;wer=Fahrt.DorfName(a.id)+" "+wo.Value.ToString("F1");}}}
    if(i%300==0)yield return null;}
  }
  void Zeile(string kopf,float beginn)=>Log(kopf+"Beginn "+beginn.ToString("F2")+" | längstes Hängen "+haengt.ToString("F0")+" s "+wer+" | über 30 s: "+lang+" | zurückgetreten "+f.EngpassZahl+", umgangen "+f.UmgehZahl);
  var beginne=new List<float>();for(int n=0;n<16;n++)beginne.Add(8.3f+n*.0637f);
  var suche=new List<float>{9};suche.AddRange(beginne);float stau=-1;
  if(Arg("--beginne")==null)foreach(float b in suche){yield return Tag(b,false);Zeile("ENGE | Gegenlauf ohne Regel | ",b);if(lang>0){stau=b;break;}}
  if(Arg("--beginne")!=null){beginne.Clear();foreach(var t in Arg("--beginne").Split(','))beginne.Add(8.3f+int.Parse(t)*.0637f);}else if(stau<0){fehler++;Log("ABWEICHUNG | ENGE | ohne Regel klemmt es an keinem Beginn, der Gegenlauf beweist nichts");}
  else{Log("ENGE | ok | ohne Regel | Beginn "+stau.ToString("F2")+" klemmt");if(!beginne.Contains(stau))beginne.Insert(0,stau);}
  if(!Flag("--nurgegenlauf"))foreach(float b in beginne){yield return Tag(b,true);bool ok=lang==0;if(!ok)fehler++;Zeile(ok?"ENGE | ok | ":"ABWEICHUNG | ENGE | ",b);}
  Fahrt.EngpassRegel=true;Log("ENGE | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // O149: Zwei und drei Leute stehen sich am Engpass bei (7, 56) gegenüber, einmal ohne und einmal mit der Regel.
 IEnumerator Engpassprobe(){
  int fehler=0;var c=CultureInfo.InvariantCulture;void Info(string t)=>Log("ENGPASS | "+t);void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"ENGPASS | ok | ":"ABWEICHUNG | ENGPASS | ")+t);}
  Bereit();ton.stumm=true;string W=Fahrt.WegmacherPerson,B=Fahrt.BrueckenbauerPerson,K=Fahrt.BaeckerPerson;
  // Das Ziel im Osten ist nicht (17.4, 58.6) wie im echten Fall: Dort steht der Schneider, und wer vor einem besetzten Platz hält, ist für das Spiel angekommen.
  var faelle=new (string name,(string id,Vector2 ort,Vector2 heim)[] leute)[]{
   ("zwei",new[]{(W,new Vector2(6.92f,55.99f),new Vector2(16f,55.2f)),(B,new Vector2(7.46f,56.46f),new Vector2(-6.8f,49.9f))}),
   ("getauscht",new[]{(B,new Vector2(6.92f,55.99f),new Vector2(16f,55.2f)),(W,new Vector2(7.46f,56.46f),new Vector2(-6.8f,49.9f))}),
   ("drei",new[]{(W,new Vector2(6.92f,55.99f),new Vector2(16f,55.2f)),(B,new Vector2(7.46f,56.46f),new Vector2(-6.8f,49.9f)),(K,new Vector2(6.26f,55.73f),new Vector2(13.8f,54.8f))})};
  // Von (6.92, 55.99) selbst findet die Wegsuche nichts. Dorthin kommt man aus dem Westen und behält den Weg von dort.
  Vector2 Von(Vector2 ort)=>ort.x==6.92f?new Vector2(6.26f,55.73f):ort;
  if(!Flag("--nurschlaf"))foreach(var fall in faelle)foreach(bool regel in new[]{false,true}){if(!regel&&Flag("--nurregel"))continue;
   string wo=fall.name+(regel?" mit Regel":" ohne Regel");Fahrt.EngpassRegel=regel;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
   var wetter=new Vector4(0,16,0,1);f.DorfWetter=()=>wetter;f.DorfProbeUhr(9);bool Alle(){foreach(var x in fall.leute)if(f.DorfPersonVon(x.id)==null)return false;return true;}for(int i=0;i<4000&&(i<40||!Alle());i++){f.p.hueter=1;if(i%400==0&&i>0)f.DorfProbeUhr(9);f.Tick(.05f);}if(!Alle()){Soll(false,wo+": nicht alle Leute im Dorf");continue;}
   var heim=new Dictionary<string,Vector2>();var letzte=new Dictionary<string,Vector2>();var da=new Dictionary<string,float>();
   foreach(var x in fall.leute){var z0=f.EngpassProbeZiel(Von(x.ort),x.heim);if(!z0.HasValue){Info(wo+" | kein Ziel für "+Fahrt.DorfName(x.id));continue;}var h=z0.Value;Info(wo+" | "+Fahrt.DorfName(x.id)+" von "+x.ort.ToString("F2")+" nach "+h.ToString("F1"));heim[x.id]=h;f.EngpassProbeStelle(x.id,x.ort,h,Von(x.ort));Info(wo+" | Weg"+f.EngpassProbeWeg(x.id));letzte[x.id]=x.ort;}if(heim.Count<fall.leute.Length){Soll(false,wo+": Ziele fehlen");continue;}
   int sagt=0;string zuvor="";Fahrt.EngpassSagt=q=>{if(q!=zuvor&&sagt++<14)Info("  "+wo+" | "+q);zuvor=q;};f.DorfProbeRuhe();float eng=9,sprung=0,spitze=0;int bild=0;string spur="";var uhr=new System.Diagnostics.Stopwatch();
   for(float t=0;t<90&&da.Count<fall.leute.Length;t+=.05f){
    f.p.hueter=1;if(f.p.hp<1)f.p.hp=1;f.k.gegner.Clear();uhr.Restart();f.Tick(.05f);uhr.Stop();if(t>1)spitze=Mathf.Max(spitze,(float)uhr.Elapsed.TotalMilliseconds);
    foreach(var x in fall.leute){var o=f.DorfOrt(x.id).Value;sprung=Mathf.Max(sprung,(o-letzte[x.id]).magnitude);letzte[x.id]=o;foreach(var y in fall.leute)if(y.id!=x.id&&t>0)eng=Mathf.Min(eng,(f.DorfOrt(y.id).Value-o).magnitude);if(!da.ContainsKey(x.id)&&(o-heim[x.id]).sqrMagnitude<.25f)da[x.id]=t;}
    if(Mathf.FloorToInt(t/2)!=Mathf.FloorToInt((t-.05f)/2)&&t<24){spur+=" | "+t.ToString("F0",c)+" s";foreach(var x in fall.leute)spur+=" "+Fahrt.DorfName(x.id)[0]+f.DorfOrt(x.id).Value.ToString("F2")+(f.DorfWeicht(x.id)?"*":"");}
    if(regel&&fall.name=="zwei"&&t>=bild*1.5f+2.5f&&bild<7){
     bild++;InsBild(.05f,true);Mitspieler(.05f);var q=f.g.Szene(new Vector2(7.2f,56.2f))+Vector3.up*.9f;float weit=0,gier=0;for(int i=0;i<24;i++){float y=i*Mathf.PI/12;Blick(q,.5f,y,6.5f);var ab=cam.transform.position-q;float d=Physics.SphereCast(q,.2f,ab.normalized,out var hit,ab.magnitude,~0,QueryTriggerInteraction.Ignore)?hit.distance:ab.magnitude;if(d>weit+.05f){weit=d;gier=y;}}
     Blick(q,.5f,gier,6.5f);Mitspieler(.01f);yield return null;Foto("Engpass_"+bild,1280,800);
    }
   }
   string an="";foreach(var x in fall.leute)an+=" "+Fahrt.DorfName(x.id)+" "+(da.TryGetValue(x.id,out float z)?z.ToString("F0",c)+" s":"nicht angekommen "+f.DorfOrt(x.id).Value.ToString("F2")+f.EngpassProbeAm(x.id,heim[x.id]));
   Fahrt.EngpassSagt=null;Info(wo+" |"+an+" | zurückgetreten "+f.EngpassZahl+" | kleinster Abstand "+eng.ToString("F2",c)+" m | größter Schritt "+(sprung*100).ToString("F1",c)+" cm | Schrittkosten höchstens "+spitze.ToString("F0",c)+" ms"+spur);
   if(regel){Soll(da.Count==fall.leute.Length,wo+": alle kommen an");Soll(f.EngpassZahl>0,wo+": jemand tritt zurück");Soll(eng>.6f,wo+": niemand geht durch den anderen, "+eng.ToString("F2",c)+" m");Soll(sprung<.2f,wo+": niemand wird versetzt, "+(sprung*100).ToString("F1",c)+" cm");}
   else Soll(da.Count<fall.leute.Length,wo+": die Lage hängt wirklich");
   yield return null;
  }
  foreach(bool regel in new[]{false,true}){if(!regel&&Flag("--nurregel"))continue;
   string wo="Schlafende"+(regel?" mit Regel":" ohne Regel");Fahrt.EngpassRegel=regel;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
   var wetter=new Vector4(0,16,0,1);f.DorfWetter=()=>wetter;f.DorfProbeUhr(9);string M=Fahrt.MuellerPerson,F=Fahrt.FeldPerson,S=SchmiedPerson.Id;bool Alle()=>f.DorfPersonVon(W)!=null&&f.DorfPersonVon(B)!=null&&f.DorfPersonVon(M)!=null&&f.DorfPersonVon(F)!=null&&f.DorfPersonVon(S)!=null;for(int i=0;i<4000&&(i<40||!Alle());i++){f.p.hueter=1;f.Tick(.05f);}if(!Alle()){Soll(false,wo+": nicht alle Leute im Dorf");continue;}
   f.DorfProbeUhr(22);f.DorfProbeRuhe();f.p.hueter=1;f.Tick(.05f);
   // Ob er freikommt, hängt an Zentimetern. Deshalb viele leicht versetzte Starts, gewertet wird der schlechteste.
   float lang=0,summe=0,eng=9,sprung=0;int hing=0;string zeiten="",spur="";const int Starts=16;
   for(int n=0;n<Starts;n++){
    f.DorfProbeUhr(22);f.EngpassProbeSchlaf(B,new Vector2(8.47f,57.77f));f.EngpassProbeSchlaf(W,new Vector2(7.39f,57.68f));f.EngpassProbeSchlaf(F,new Vector2(8.13f,58.77f));f.EngpassProbeSchlaf(S,new Vector2(7.15f,56.88f));
    var start=new Vector2(8.73f,57.08f)+new Vector2(Mathf.Sin(n*2.4f)*.1f,-Mathf.Abs(Mathf.Sin(n*1.7f))*.1f);var ziel=new Vector2(7.13f,58.85f);if(!f.EngpassProbeGang(M,start,new Vector2(8.52f,57.41f),ziel)){Soll(false,wo+": kein Weg für den Müller");break;}
    float an=60;var letzt=start;string weg="";for(float t=0;t<60;t+=.05f){f.p.hueter=1;if(f.p.hp<1)f.p.hp=1;f.k.gegner.Clear();f.Tick(.05f);var o=f.DorfOrt(M).Value;sprung=Mathf.Max(sprung,(o-letzt).magnitude);letzt=o;foreach(var x in new[]{W,B,F,S})eng=Mathf.Min(eng,(f.DorfOrt(x).Value-o).magnitude);
     if(Mathf.FloorToInt(t/2)!=Mathf.FloorToInt((t-.05f)/2)&&t<40)weg+=" "+o.ToString("F2");var a=f.DorfPersonVon(M);if(a.stufe==2&&a.zweck==Dorfzweck.Nachtruhe){an=t;break;}}
    zeiten+=" "+an.ToString("F0",c);summe+=an;if(an>=30)hing++;if(an>lang){lang=an;spur=weg;}
    if(n%4==3)yield return null;
   }
   Info(wo+" | Zeit bis zur Ruhe in s:"+zeiten+" | über 30 s: "+hing+" von "+Starts+" | Mittel "+(summe/Starts).ToString("F1",c)+" s | umgangen "+f.UmgehZahl+" | kleinster Abstand "+eng.ToString("F2",c)+" m | größter Schritt "+(sprung*100).ToString("F1",c)+" cm | längster Gang"+spur);
   if(regel){Soll(lang<30,wo+": Müller ruht jedes Mal binnen 30 s");Soll(f.UmgehZahl>0,wo+": er geht außen herum");Soll(eng>.6f,wo+": niemand geht durch einen Schlafenden");Soll(sprung<.2f,wo+": niemand wird versetzt");}else Soll(hing>0,wo+": die Lage hängt wirklich");
   yield return null;
  }
  Fahrt.EngpassRegel=true;Log("ENGPASS | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
