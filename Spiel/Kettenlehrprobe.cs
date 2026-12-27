using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 // Nur für die Proben: sofort jemanden in die Lehre geben, mit denselben Personen und Konten.
 internal bool KetteLehreProbe(int platz)=>Dorfkette!=null&&KetteLehrling(platz)==null&&!KetteFehlt(platz)&&KetteLehreBeginnt(platz);
}
public partial class Ablauf {
 // --kettenlehre: 48 Tage mit und ohne Lehrlinge aus demselben Anfang, dazu Laden, Hunger, Lehrgeld und Meisterprüfung.
 IEnumerator Kettenlehre(){
  int fehler=0,zahl=0;var de=CultureInfo.InvariantCulture;void Info(string t)=>Log("LEHRE | "+t);void Soll(bool ok,string t){zahl++;if(!ok)fehler++;Log((ok?"LEHRE | ok | ":"ABWEICHUNG | LEHRE | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  for(int i=0;i<1500&&f.Dorfkette==null;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(.1f);}if(f.Dorfkette==null){Log("ABWEICHUNG | LEHRE | keine Kette");Application.Quit(2);yield break;}
  Spielstand.Speichere(f,out _);string text=JsonUtility.ToJson(Spielstand.Lade(0,out _,true));
  Fahrt Neu(string t=null){var x=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(t??text));x.KetteFern=true;return x;}
  // Gezählt wird am Ende des Buchtags: hungrig ist, wer den ganzen Tag nichts bekam.
  int Hungrige(Fahrt x){int n=0;foreach(var a in x.Dorfkette.leute)if(a.platz!=4&&a.hungerTage>0)n++;return n;}int heute=0;
  void Tag(Fahrt x){for(float t=0;t<TalfaunaTal.TagLaenge;t+=.5f){int buchtag=x.Wirtschaft.buch.Tag,hungrig=Hungrige(x);float z=x.k.zeit;Wetterlauf.Bei(z,out _,out float r,out _,out _);x.KetteFernlauf(.5f,new Vector4(r,12+Weltzeit.Saisonwaerme(z)-2*r,r>.8f?.8f:0,2+10*r));if(x.Wirtschaft.buch.Tag>buchtag)heute=hungrig;}}
  string Zustand(Fahrt x){string l="";for(int i=0;i<KettenRegel.Anzahl;i++){var y=x.KetteLehrling(i);if(y!=null)l+=y.name+" "+KettenRegel.Ortsname[i]+(y.geselle?" Geselle":"")+(y.zuhause>=0?" daheim":"")+" "+y.gesamt.ToString("F0",de)+" h H"+y.a.hungerTage+" · ";}return l==""?"keine":l;}
  yield return null;
  // Alter Stand ohne Lehrlinge
  {var c=JsonUtility.FromJson<Chronik>(text);int von=c.kette.IndexOf(",\"lehrlinge\"",StringComparison.Ordinal),bis=c.kette.IndexOf(",\"grubenWasser\"",StringComparison.Ordinal);Soll(von>0&&bis>von,"Lehrlinge stehen im Spielstand");if(von>0&&bis>von)c.kette=c.kette.Remove(von,bis-von);var x=new Fahrt(0,0,2,stand:c);Soll(x.Dorfkette!=null&&x.KetteSpeicherOk&&x.Dorfkette.lehrlinge.Count==0,"Alter Stand ohne Lehrlinge lädt");}
  // Mit und ohne
  var hunger=new int[2];var menge=new Dictionary<string,int>[2];int meister=0,gesellen=0,hoechst=0;string mitte=null;Fahrt voll=null;
  for(int art=0;art<2;art++){
   var x=Neu();x.KetteOhneLehre=art==1;var w=x.Wirtschaft.buch;string b=null;
   for(int tag=1;tag<=48;tag++){Tag(x);b??=w.Bilanz();hunger[art]+=heute;if(art==0){int n=0;foreach(var y in x.Dorfkette.lehrlinge){if(y.zuhause<0)n++;if(y.geselle)gesellen=Mathf.Max(gesellen,1);}hoechst=Mathf.Max(hoechst,n);if(tag==10){x.KetteSichern();mitte=JsonUtility.ToJson(x.s);}if(tag%8==0)Info("Tag "+tag+" | "+Zustand(x));}}
   Soll(b==null,"48 Tage "+(art==0?"mit":"ohne")+" Lehrlinge, Bilanz stimmt "+b);menge[art]=new Dictionary<string,int>();string l="";foreach(var ware in KpWaren){menge[art][ware]=w.Zugang(ware);l+=ware+" "+w.Zugang(ware)+" · ";}Info((art==0?"mit":"ohne")+" | "+l+"Hungertage der Meister "+hunger[art]+" von 288");if(art==0){meister=x.Dorfkette.meister;voll=x;}yield return null;
  }
  foreach(var m in voll.Dorfkette.meldungen)Info("Meldung | "+m.text);
  Soll(hoechst>=2&&hoechst<=LehrRegel.Hoechst,"Von selbst kommen Lehrlinge, höchstens "+hoechst+" zugleich");Soll(gesellen>0||meister>0,"Jemand hat ausgelernt, Meisterprüfungen "+meister);
  Soll(hunger[0]<=hunger[1]*1.15f+6,"Die Meister hungern nicht mehr wegen der Lehrlinge: "+hunger[0]+" gegen "+hunger[1]);
  int plus=0;foreach(var ware in new[]{"holz","holzkohle","eisenerz","eisen","werkzeug","getreide"})if(menge[0][ware]>menge[1][ware])plus++;Soll(plus>=3,"Mehr Ware bei "+plus+" von 6 Waren");
  // Laden mitten in der Lehre
  {var x=Neu(mitte);string vor=Zustand(x);Soll(x.KetteSpeicherOk&&x.Dorfkette.lehrlinge.Count>0,"Nach dem Laden da: "+vor);float h=0;foreach(var y in x.Dorfkette.lehrlinge)h+=y.gesamt;for(int i=0;i<2;i++)Tag(x);float h2=0;foreach(var y in x.Dorfkette.lehrlinge)h2+=y.gesamt;Soll(h2>h&&x.Wirtschaft.buch.Bilanz()==null,"Lernt nach dem Laden weiter: "+h.ToString("F0",de)+" → "+h2.ToString("F0",de)+" Stunden");}
  yield return null;
  // Ohne Essen geht der Lehrling heim und kommt wieder, nichts bleibt stecken.
  {var x=Neu();var w=x.Wirtschaft.buch;Soll(x.KetteLehreProbe(0),"Lehrling am Holzplatz");var y=x.KetteLehrling(0);int heim=-1;for(int tag=1;tag<=9&&heim<0;tag++){for(float t=0;t<TalfaunaTal.TagLaenge;t+=.5f){foreach(var e in new[]{"brot","fisch"}){int n=w.Frei("dorf.baecker",e);if(n>0)w.Uebertragen("dorf.baecker","dorf.haushalt",e,n,0);}x.KetteFernlauf(.5f,new Vector4(0,16,0,1));}if(y.zuhause>=0)heim=tag;}
   Soll(heim>0&&w.Bilanz()==null,"Ohne Essen nach "+heim+" Tagen heimgegangen");int wieder=-1;for(int tag=1;tag<=14&&wieder<0;tag++){Tag(x);if(y.zuhause<0)wieder=tag;}Soll(wieder>0,"Kommt nach "+wieder+" Tagen mit Brot zurück");}
  yield return null;
  // Der Spieler vermittelt einen Lehrling
  {var x=Neu();var w=x.Wirtschaft.buch;x.KetteFern=false;x.k.gefahr=0;x.k.gegner.Clear();x.p.ort=x.Dorfkette.Stand(3);x.Markt.muenzen=10;Soll(!x.KetteLehrlingVermitteln(3),"Ohne Geld kein Lehrling: "+x.KetteSpielerGrund);x.Markt.muenzen=50;int kasse=w.Geld(KettenRegel.Huette);Soll(x.KetteLehrlingVermitteln(3)&&x.Markt.muenzen==30&&w.Geld(KettenRegel.Huette)==kasse+20&&w.Bilanz()==null,"20 Münzen Lehrgeld an den Schmelzer");Soll(!x.KetteLehrlingVermitteln(3)&&x.Markt.muenzen==30,"Kein zweiter am selben Platz: "+x.KetteSpielerGrund);}
  // Bis zur Meisterprüfung
  {var x=Neu();x.KetteLehreProbe(4);var y=x.KetteLehrling(4);x.BerufLernen(y.a.id,"schmied",(LehrRegel.GesellenStufe-1)*Fahrt.BerufXpProStufe);Tag(x);Tag(x);Soll(y.geselle,"Wird Geselle: "+x.KetteLehrlingText(4));x.BerufLernen(y.a.id,"schmied",(LehrRegel.MeisterStufe-LehrRegel.GesellenStufe)*Fahrt.BerufXpProStufe);Tag(x);Tag(x);Soll(x.Dorfkette.meister==1&&!x.Dorfkette.lehrlinge.Contains(y)&&x.Wirtschaft.buch.Geld(y.a.id)==0&&x.Wirtschaft.buch.Bilanz()==null,"Meisterprüfung, der Platz wird frei");}
  Log("LEHRE | Ende "+zahl+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // --kettenlehrbild: fünf Lehrlinge in der Szene, Wege und Griffe gemessen, je Platz ein Bild.
 IEnumerator Kettenlehrbild(){
  int fehler=0;var de=CultureInfo.InvariantCulture;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"LEHRBILD | ok | ":"ABWEICHUNG | LEHRBILD | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  var fertig=new HashSet<int>();var da=new HashSet<int>();var letzte=new Dictionary<string,Vector2>();float sprung=0,eng=9;string engWer="",sprungWer="";int engTakte=0;var gemeldet=new HashSet<string>();
  string Wo(KettenPerson a)=>a.id+" "+KettenTat.Name(a.tat)+"."+a.stufe+" bei "+a.Ort.ToString("F2");float ende=0;
  void Messen(){var k=f.Dorfkette;if(k==null)return;float std=Weltzeit.Stunde(f.k.zeit);
   foreach(var x in k.lehrlinge){var a=x.a;if(letzte.TryGetValue(a.id,out var v)){float s=Vector2.Distance(v,a.Ort);if(s>sprung){sprung=s;sprungWer=x.name+", "+Wo(a)+" von "+v.ToString("F2")+", Uhr "+std.ToString("F1",de);if(s>=.35f)Log("LEHRBILD | Sprung "+s.ToString("F2",de)+" m "+sprungWer);}}letzte[a.id]=a.Ort;if(f.KetteDrinnen(a))continue;foreach(var m in k.leute)if(m.platz!=4&&!f.KetteDrinnen(m)){float d=Vector2.Distance(m.Ort,a.Ort);if(d<eng){eng=d;engWer=x.name+" und "+Fahrt.KetteName(m.id);}if(d<.6f){engTakte++;if(gemeldet.Add(a.id+m.id))Log("LEHRBILD | Eng "+d.ToString("F2",de)+" m: "+x.name+", "+Wo(a)+" | "+Wo(m)+", Uhr "+std.ToString("F1",de));}}}}
  void Schritt(float dt){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;f.Tick(dt);Messen();}
  for(int i=0;i<900&&f.Dorfkette==null;i++)Schritt(.1f);var k=f.Dorfkette;if(k==null){Log("ABWEICHUNG | LEHRBILD | keine Kette");Application.Quit(2);yield break;}
  for(int i=0;i<KettenRegel.Anzahl;i++)if(!f.KetteFehlt(i))f.KetteLehreProbe(i);int soll=k.lehrlinge.Count;Log("LEHRBILD | "+soll+" Lehrlinge unterwegs");
  ende=f.k.zeit+1500; // fünf Tage: bis dahin haben Ofen und Schmiede Material
  while(f.k.zeit<ende&&fertig.Count<soll){
   Schritt(.1f);float std=Weltzeit.Stunde(f.k.zeit);
   foreach(var x in k.lehrlinge){
    int i=x.platz;var a=x.a;if(a.tat==KettenTat.Helfen&&a.stufe==2&&da.Add(i))Log("LEHRBILD | "+x.name+" am Platz "+KettenRegel.Ortsname[i]+" bei "+a.Ort.ToString("F1")+", Meister "+k.Stand(i).ToString("F1")+", Uhr "+std.ToString("F1",de));
    if(std<7.5f||std>17||!Kettenansicht.Schafft(a)||!fertig.Add(i))continue;
    var mitte=Vector2.Lerp(k.Platz(i),a.Ort,.7f);f.p.ort=f.g.Nahe(mitte+(mitte-k.Platz(4)).normalized*7,.4f,true,mitte,20);for(int n=0;n<16;n++){Schritt(.03f);InsBild(.03f);Mitspieler(.03f);}
    // Der freieste Blickwinkel, dazu einer von der Seite.
    float best=-9,gier=0,zweit=0,b2=-9;for(int r=0;r<12;r++){float gr=r*Mathf.PI/6;Blick(f.g.Szene(mitte)+Vector3.up*.8f,.34f,gr,5.4f);var cam=Camera.main?Camera.main.transform.position:f.g.Szene(mitte);float weg=1;var q0=new Vector2(cam.x,-cam.z);for(int n=1;n<=12;n++)if(!f.g.Frei(Vector2.Lerp(mitte,q0,n/12f),.35f,true))weg-=1/12f;weg-=Vector2.Distance(q0,a.Ort)*.01f;if(weg>best){b2=best;zweit=gier;best=weg;gier=gr;}else if(weg>b2){b2=weg;zweit=gr;}}
    foreach(float gr in new[]{gier,zweit}){Blick(f.g.Szene(mitte)+Vector3.up*.8f,.34f,gr,5.4f);Mitspieler(.01f);yield return null;Foto("lehre-"+i+"-"+KettenRegel.Ortsname[i]+(gr==gier?"-a":"-b"),1280,800);}
    if(Kettenansicht.Schafft(a))Soll(KettenGriffe[7+i]<.35f,KettenRegel.Ortsname[i]+", "+x.name+": "+a.grund+", Griff "+KettenGriffe[7+i].ToString("F3",de)+" m");
   }
  }
  Soll(fertig.Count==soll,"Bilder von "+fertig.Count+" von "+soll);foreach(var x in k.lehrlinge)if(!fertig.Contains(x.platz))Log("LEHRBILD | fehlt "+x.name+" "+KettenRegel.Ortsname[x.platz]+": "+x.a.grund+" tat "+x.a.tat+"."+x.a.stufe+" Meister "+k.leute[x.platz].grund);
  Soll(sprung<.35f,"Kein Versetzen, größter Schritt "+sprung.ToString("F2",de)+" m "+sprungWer);Soll(engTakte==0,"Niemand steht im anderen, kleinster Abstand "+eng.ToString("F2",de)+" m "+engWer);
  // Das Fenster am Platz
  versteckt=false;fenster="";f.p.ort=k.Stand(3);for(int n=0;n<4;n++){Schritt(.016f);f.p.ort=k.Stand(3);Rahmen(.016f,1440,900);yield return null;}Foto("lehre-fenster",1440,900);
  Log("LEHRBILD | Ende, Abweichungen "+fehler+", Rechenzeit der Kette höchstens "+f.KetteZeitSpitze.ToString("F0",de)+" ms je Schritt");Application.Quit(fehler==0?0:2);
 }
}
}
