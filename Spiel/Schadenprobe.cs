using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 // Nur für --kettenschaden: Zustand setzen, der Bruch selbst läuft über den echten Verschleiß.
 internal void SchadenProbeSetze(int i,float wert){KetteGeraeteAnlegen();dkette.geraete[i]=wert;}
 internal void SchadenProbeErz(int n,string wer){if(Dorfkette!=null)KetteErzWeg(n,wer);}
 internal bool SchadenProbeFang(int n)=>FischAnsDorf(n);
}
public partial class Ablauf {
 // Schäden an Boot, Netz, Haspel und Blasebalg, Weltfolgen für Dungeons, alles ohne Szene, mit denselben Regeln.
 IEnumerator Kettenschaden(){
  int fehler=0,zahl=0;var de=CultureInfo.InvariantCulture;void Info(string t)=>Log("SCHADEN | "+t);void Soll(bool ok,string t){zahl++;if(!ok)fehler++;Log((ok?"SCHADEN | ok | ":"ABWEICHUNG | SCHADEN | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);var ruhig=new Vector4(0,16,0,1);f.DorfWetter=()=>ruhig;
  for(int i=0;i<1500&&f.Dorfkette==null;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(.1f);}if(f.Dorfkette==null){Log("ABWEICHUNG | SCHADEN | keine Kette");Application.Quit(2);yield break;}
  Spielstand.Speichere(f,out _);string text=JsonUtility.ToJson(Spielstand.Lade(0,out _,true));
  Fahrt Neu(){var x=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(text));x.KetteFern=true;return x;}
  void Fern(Fahrt x,float tage,Vector4 w,Func<bool> bis=null){for(float t=0;t<tage*TalfaunaTal.TagLaenge;t+=.5f){x.KetteFernlauf(.5f,w);if(bis!=null&&bis())return;}}
  string Meldungen(Fahrt x){string l="";foreach(var m in x.Dorfkette.meldungen)l+=m.text+" / ";return l;}
  yield return null;

  // Alter Stand ohne die neuen Felder.
  var alt=JsonUtility.FromJson<Chronik>(text);string roh=alt.kette;foreach(var feld in new[]{"geraete","geraetSeit","folgen","fachkraefte"}){int a=roh.IndexOf("\""+feld+"\":[");if(a<0)continue;int b=roh.IndexOf(']',a);int e=b+1<roh.Length&&roh[b+1]==','?b+2:b+1;roh=roh.Substring(0,a)+roh.Substring(e);}roh=roh.Replace(",}","}");
  Soll(!roh.Contains("geraet")&&!roh.Contains("folgen"),"Alter Stand hat die neuen Felder nicht");alt.kette=roh;var g0=new Fahrt(0,0,2,stand:alt);g0.KetteFern=true;Soll(g0.Dorfkette!=null&&g0.KetteSpeicherOk,"Alter Stand lädt");
  Fern(g0,1,ruhig);Soll(g0.Dorfkette.geraete.Length==Fahrt.Geraete.Length&&!g0.KetteDefekt(0)&&g0.Wirtschaft.buch.Bilanz()==null,"Alter Stand läuft weiter, alle Geräte heil "+g0.Wirtschaft.buch.Bilanz());

  // Jedes Gerät bricht durch Arbeit und wird wieder heil.
  string[] waren={"fisch","fisch","eisenerz","eisen"};
  for(int i=0;i<Fahrt.Geraete.Length;i++){
   var x=Neu();var w=x.Wirtschaft.buch;string ware=waren[i];Fern(x,1,ruhig);x.SchadenProbeSetze(i,.001f);Fern(x,8,ruhig,()=>x.KetteDefekt(i));bool brach=x.KetteDefekt(i);float ab=x.k.zeit;int vor=w.Zugang(ware),preis=w.Preis(0,ware);string grund=x.KettePreisgrund(ware);
   int mat=0;foreach(var a in w.Akteure)mat+=w.Bestand(a.Id,Fahrt.Geraete[i].material);Fern(x,6,ruhig,()=>!x.KetteDefekt(i));float tage=(x.k.zeit-ab)/TalfaunaTal.TagLaenge;int waehrend=w.Zugang(ware)-vor;Fern(x,3,ruhig);
   Soll(brach&&!string.IsNullOrEmpty(grund),Fahrt.Geraete[i].schaden+" durch Arbeit, Preisgrund: "+grund);
   Soll(!x.KetteDefekt(i)||brach&&tage<6,Fahrt.Geraete[i].name+" gerichtet nach "+tage.ToString("F2",de)+" Tagen, währenddessen "+waehrend+" "+ware+", drei Tage danach insgesamt "+(w.Zugang(ware)-vor)+", Zustand "+x.Dorfkette.geraete[i].ToString("F2",de));
   Soll(w.Bilanz()==null,"Bilanz "+w.Bilanz());Info("Meldungen | "+Meldungen(x));yield return null;}

  // Kein Material im ganzen Dorf: der Fischer angelt weiter und flickt nach drei Tagen notdürftig.
  {var x=Neu();var w=x.Wirtschaft.buch;Fern(x,1,ruhig);foreach(var a in new List<OwAkteur>(w.Akteure)){int n=w.Frei(a.Id,"hanf");if(n>0)w.Verbrauchen(a.Id,"hanf",n);}
   int voll=w.Frei(KettenRegel.Fischerei,"fisch");if(voll>0)w.Verbrauchen(KettenRegel.Fischerei,"fisch",voll); // sonst angelt er nicht, weil das Lager voll ist
   x.SchadenProbeSetze(1,0);x.Dorfkette.geraetSeit[1]=w.Takt;int vor=w.Zugang("fisch");float ab=x.k.zeit;var tut=new SortedDictionary<string,int>();Fern(x,8,ruhig,()=>{string t=x.Dorfkette.leute[6].grund??"";tut[t]=(tut.TryGetValue(t,out int q)?q:0)+1;return !x.KetteDefekt(1);});string was="";foreach(var t in tut)was+=t.Key+" "+t.Value+" · ";Info("Fischer | "+was);float tage=(x.k.zeit-ab)/TalfaunaTal.TagLaenge;
   Soll(!x.KetteDefekt(1),"Ohne Hanf bleibt niemand stecken: nach "+tage.ToString("F2",de)+" Tagen Zustand "+x.Dorfkette.geraete[1].ToString("F2",de));Soll(w.Zugang("fisch")>vor,"Solange mit der Rute gefangen: "+(w.Zugang("fisch")-vor));Info("Meldungen | "+Meldungen(x));}
  yield return null;

  // Sturm gegen Ruhe.
  {var a=Neu();var b=Neu();var sturm=new Vector4(.9f,12,1,16);a.SchadenProbeSetze(0,1);b.SchadenProbeSetze(0,1);for(float t=0;t<150;t+=.5f){a.KetteFernlauf(.5f,ruhig);b.KetteFernlauf(.5f,sturm);}
   Soll(b.Dorfkette.geraete[0]<a.Dorfkette.geraete[0]-.1f,"Ein halber Sturmtag schadet dem Boot: "+a.Dorfkette.geraete[0].ToString("F2",de)+" ruhig, "+b.Dorfkette.geraete[0].ToString("F2",de)+" im Sturm");}

  // Der Spieler repariert selbst.
  {var x=Neu();Fern(x,2,ruhig);x.KetteFern=false;var w=x.Wirtschaft.buch;x.DorfWetter=()=>ruhig;x.SchadenProbeSetze(2,0);x.Dorfkette.geraetSeit[2]=w.Takt;x.k.gefahr=0;x.p.ort=x.Dorfkette.Stand(2);foreach(var a in x.Dorfkette.leute)a.warte=1e6f;
   int hat=w.Frei(KettenRegel.Erzgrube,"holz");if(hat>0)w.Uebertragen(KettenRegel.Erzgrube,KettenRegel.Forst,"holz",hat,0);int eigen=w.Frei("spieler","holz");if(eigen>0)w.Uebertragen("spieler",KettenRegel.Forst,"holz",eigen,0);
   Soll(!x.KetteSpielerStart("richten"),"Ohne Holz keine Reparatur: "+x.KetteSpielerGrund);w.Mitbringen("spieler","holz",2);Soll(!x.KetteSpielerStart("graben"),"Gebrochene Haspel sperrt den Abbau: "+x.KetteSpielerGrund);
   int geld=x.Markt.muenzen;bool los=x.KetteSpielerStart("richten");var ort=x.p.ort;for(int i=0;i<4000&&x.KetteSpielerRezept!="";i++){x.k.gegner.Clear();x.k.gefahr=0;x.p.hueter=1;x.p.ort=ort;x.KetteFernlauf(.1f,ruhig);}
   Soll(los&&!x.KetteDefekt(2)&&x.Markt.muenzen>geld&&w.Bestand("spieler","holz")==0&&w.Bilanz()==null,"Spieler richtet die Haspel, Lohn "+(x.Markt.muenzen-geld)+" Münzen, "+x.KetteSpielerGrund+" "+w.Bilanz());}
  yield return null;

  // Weltfolgen: jede genau einmal, auch nach dem Laden.
  {var x=Neu();var w=x.Wirtschaft.buch;Fern(x,1,ruhig);
   Soll(x.WeltfolgeWare("probe.erz",KettenRegel.Schmiedehof,"glockenerz",3,"Beute aus dem Verlies")&&!x.WeltfolgeWare("probe.erz",KettenRegel.Schmiedehof,"glockenerz",3,"")&&w.Bestand(KettenRegel.Schmiedehof,"glockenerz")==3,"Beute kommt genau einmal an");
   Soll(!x.WeltfolgeWare("probe.falsch",KettenRegel.Schmiedehof,"gibtsnicht",1,"")&&!x.WeltfolgeErledigt("probe.falsch"),"Unbekannte Ware wird abgelehnt und nicht als erledigt vermerkt");
   var ohne=Neu();Fern(ohne,1,ruhig);Soll(x.WeltfolgeFachkraft("probe.meister","Meister Alrun","schmied",KettenRegel.Schmiedehof)&&x.WeltfolgeFachkraft("probe.mueller","Müller Odo","mueller","dorf.muehle")&&!x.WeltfolgeFachkraft("probe.meister","Meister Alrun","schmied",KettenRegel.Schmiedehof),"Zwei Fachkräfte zurück, keine doppelt");
   x.KetteSichern();var y=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(x.s)));y.KetteFern=true;Soll(y.KetteSpeicherOk&&y.WeltfolgeErledigt("probe.erz")&&y.KetteFachkraft("dorf.muehle")?.name=="Müller Odo"&&!y.WeltfolgeWare("probe.erz",KettenRegel.Schmiedehof,"glockenerz",3,""),"Nach dem Laden bleibt alles einmalig");
   Fern(x,8,ruhig);Fern(ohne,8,ruhig);var o=ohne.Wirtschaft.buch;string hunger="";foreach(var a in x.Dorfkette.fachkraefte)hunger+=a.name+" Hunger "+a.hunger+" Geld "+w.Geld(a.id)+" · ";
   Info("Acht Tage | mit Fachkräften Mehl "+w.Zugang("mehl")+" Brot "+w.Zugang("brot")+" Werkzeug "+w.Zugang("werkzeug")+" Waffen "+w.Zugang("waffe")+" | ohne "+o.Zugang("mehl")+" "+o.Zugang("brot")+" "+o.Zugang("werkzeug")+" "+o.Zugang("waffe")+" | "+hunger);
   Soll(w.Bilanz()==null&&o.Bilanz()==null,"Bilanz "+w.Bilanz());Soll(o.Zugang("brot")>0&&o.Zugang("werkzeug")>0,"Ohne Dungeon läuft die Grundversorgung: Brot "+o.Zugang("brot")+", Werkzeug "+o.Zugang("werkzeug"));}
  yield return null;

  // Meisterwaffe ganz ohne Dungeon: zwei Glockenerz aus der eigenen Grube, dann das echte Rezept.
  {var x=Neu();var w=x.Wirtschaft.buch;x.SchadenProbeErz(60,"spieler");x.SchadenProbeErz(60,"spieler");Soll(w.Bestand("spieler","glockenerz")==2,"Je 60 Erz ein Glockenerz: "+w.Bestand("spieler","glockenerz"));
   Ortswirtschaft.RezeptBedarf("meisterwaffe",out var a,out int n,out var b,out int m);Soll(a=="glockenerz"&&n==2&&b=="eisen"&&m==2,"Meisterwaffe braucht "+n+" "+a+" und "+m+" "+b);
   w.Uebertragen("spieler",KettenRegel.Schmiedehof,"glockenerz",2,0);w.Mitbringen(KettenRegel.Schmiedehof,"eisen",2);w.GastArbeit(KettenRegel.Schmiedehof,8);
   Soll(!w.Produzieren(KettenRegel.Schmiedehof,"meisterwaffe",1,"spieler")&&w.Grund=="erfahrung","Ungeübt geht es nicht: "+w.Grund+", Stufe Held "+x.Berufsstufe("held","schmied")+", Dorfschmied "+x.Berufsstufe(SchmiedPerson.Id,"schmied"));x.BerufLernen(SchmiedPerson.Id,"schmied",200);Soll(w.Produzieren(KettenRegel.Schmiedehof,"meisterwaffe",1,SchmiedPerson.Id)&&w.Bestand(KettenRegel.Schmiedehof,"meisterwaffe")==1&&w.Bilanz()==null,"Geübter Schmied fertigt die Meisterwaffe "+w.Grund+" "+w.Bilanz());
   int fisch=w.Bestand(KettenRegel.Fischerei,"fisch");Soll(x.SchadenProbeFang(3)&&w.Bestand(KettenRegel.Fischerei,"fisch")==fisch+3&&w.Bilanz()==null,"Fang des Bootsgesellen liegt in der Dorffischerei");}
  Log("SCHADEN | Ende "+zahl+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
