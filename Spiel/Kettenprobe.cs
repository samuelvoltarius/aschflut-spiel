using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
namespace Aschflut {
public partial class Ablauf {
 static readonly string[] KpWaren={"holz","holzkohle","eisenerz","eisen","werkzeug","waffe","getreide","mehl","brot","fisch","raeucherfisch","milch","honig","wachs","fell","rinde","leder"};
 static string KpBuch(Ortswirtschaft w){string t="";foreach(var x in KpWaren){int da=0;foreach(var a in w.Akteure)da+=w.Bestand(a.Id,x);t+=x+" "+da+" (+"+w.Zugang(x)+" −"+w.Verbraucht(x)+" verdorben "+w.Verdorben(x)+" verloren "+w.Verloren(x)+") · ";}return t;}
 // Wer steht im Umkreis von drei Metern? Nur für die Fehlermeldung.
 static string KpNah(Fahrt f,KettenPerson a){string t="Spielfigur "+Vector2.Distance(f.p.ort,a.Ort).ToString("F1")+" m, ";
  foreach(var id in new[]{Fahrt.MuellerPerson,Fahrt.BaeckerPerson,"dorf.feldkraft",SchmiedPerson.Id}){var o=f.DorfOrt(id);if(o.HasValue&&Vector2.Distance(o.Value,a.Ort)<3)t+=id+" "+Vector2.Distance(o.Value,a.Ort).ToString("F1")+" m, ";}
  foreach(var b in f.Dorfkette.leute)if(b!=a&&Vector2.Distance(b.Ort,a.Ort)<3)t+=b.id+" "+Vector2.Distance(b.Ort,a.Ort).ToString("F1")+" m, ";
  foreach(var y in f.Dorfkette.lehrlinge)if(Vector2.Distance(y.a.Ort,a.Ort)<3)t+=y.name+" "+Vector2.Distance(y.a.Ort,a.Ort).ToString("F1")+" m, ";
  return t+"Ziel "+a.Ziel+", Wegpunkt "+a.index+" von "+a.weg.Count;}
 static string KpGeld(Ortswirtschaft w){string t="";foreach(var a in w.Akteure)if(a.Geld>0)t+=a.Id+" "+a.Geld+" · ";return t+"gesamt eingelegt "+w.GeldEingelegt;}
 // --amstueck: jede Wegsuche in einem Bild wie vor O57, das Ergebnis muss dann gleich dem alten sein. --bildtakt: Schritte von 1/60 s wie im Spiel.
 float KpTakt(string kopf){
  Fahrt.DorfSucheAmStueck=Flag("--amstueck");if(Fahrt.DorfSucheAmStueck)Log(kopf+" | Gegenprobe: jede Wegsuche am Stück");
  if(!Flag("--bildtakt"))return .1f;Log(kopf+" | Schritte wie im Spiel, 1/60 s");return 1/60f;
 }
 // Ein ganzes Jahr nur mit den Wirtschaftsregeln, ohne Szene. Drei Wetterlagen aus demselben Anfang.
 IEnumerator Kettenjahr(){
  float takt=KpTakt("JAHR");
  int fehler=0;var de=CultureInfo.InvariantCulture;Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  for(int i=0;i<9000&&f.k.zeit<150&&f.Dorfkette==null;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(takt);}Log("JAHR | Niedergelassen nach "+f.k.zeit.ToString("F1",de)+" s");if(f.Dorfkette==null){Log("ABWEICHUNG | JAHR | keine Kette");Application.Quit(2);yield break;}
  for(int i=0;i<60000&&f.KetteNachzugOffen&&f.KetteNachzugVersuche<2;i++){f.k.gegner.Clear();f.k.gefahr=0;f.p.hueter=1;f.Tick(takt);}if(f.KetteNachzugOffen){fehler++;Log("ABWEICHUNG | JAHR | Imker oder Gerber hat keinen Platz gefunden");}else Log("JAHR | Imker und Gerber da nach "+f.k.zeit.ToString("F1",de)+" s");
  for(int i=0;i<KettenRegel.Anzahl;i++)Log("JAHR | Ort "+KettenRegel.Ortsname[i]+" "+(f.KetteFehlt(i)?"FEHLT":f.Dorfkette.Platz(i).ToString("F1")+" "+Vector2.Distance(f.Dorfkette.Platz(i),f.MarktPosition(0)).ToString("F0",de)+" m"));
  if(!Spielstand.Speichere(f,out string fehlt)){Log("ABWEICHUNG | JAHR | "+fehlt);Application.Quit(2);yield break;}
  string text=JsonUtility.ToJson(Spielstand.Lade(0,out fehlt,true));var summe=new Dictionary<string,int>[3];int versuche=Flag("--maeuse")?3:1;if(Flag("--jahresreihe")){yield return Jahresreihe(text);yield break;}if(Flag("--mausreihe")){yield return Mausreihe(text);Application.Quit(0);yield break;}for(int mv=0;mv<versuche;mv++)
  foreach(int art in new[]{0,1,2}){
   var x=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(text));x.KetteFern=true;x.MausVersuch=mv;var w=x.Wirtschaft.buch;string lage=new[]{"wechselhaft","trocken","nass"}[art]+new[]{""," ohne Mäuse"," ohne Katzen"}[mv];int aushang=0;float spitze=0;int hungrig=0,tage=0;var faul=new SortedDictionary<string,int>();var wer=new SortedDictionary<string,int[]>();var uhr=System.Diagnostics.Stopwatch.StartNew();
   // Gezählt wird am Ende des Buchtags: hungrig ist, wer den ganzen Tag nichts bekam.
   var vor=new Dictionary<string,int>();void Stand(){foreach(var a in x.Dorfkette.leute)vor[a.id]=a.hungerTage>0?w.Frei("dorf.baecker","brot")+w.Frei("dorf.baecker","fisch")+w.Frei("dorf.baecker","raeucherfisch")==0?1:w.Geld(a.id)+w.Geld(a.betrieb)<w.Preis(0,"fisch")?2:3:0;}
   void Zaehlen(){foreach(var a in x.Dorfkette.leute)if(a.platz!=4){tage++;int g=vor[a.id];if(g==0)continue;hungrig++;if(!wer.TryGetValue(a.id,out var z))wer[a.id]=z=new int[4];z[0]++;z[g]++;}}
   for(int tag=1;tag<=48;tag++){
    for(float t=0;t<TalfaunaTal.TagLaenge;t+=.5f){int buchtag=w.Tag;Stand();float z=x.k.zeit;Wetterlauf.Bei(z,out _,out float regen,out _,out _);float r=art==1?0:art==2?.55f:regen;x.KetteFernlauf(.5f,new Vector4(r,12+Weltzeit.Saisonwaerme(z)-2*r,r>.8f?.8f:0,art==1?6:2+10*r));if(w.Tag>buchtag){Zaehlen();foreach(var v in w.Vorfaelle)if(v.Art=="verderb"&&v.Ware=="fisch"&&v.Takt>=w.Tag*Ortswirtschaft.StundenTag){faul.TryGetValue(v.Akteur,out int n);faul[v.Akteur]=n+v.Menge;}}}
    for(int i=0;i<Fahrt.KatzenOrte;i++){if(x.MausAushang(i))aushang++;spitze=Mathf.Max(spitze,x.MausBefall(i));}string b=w.Bilanz();if(b!=null){fehler++;Log("ABWEICHUNG | JAHR | "+lage+" Tag "+tag+" "+b);break;}
    if(tag%6==0){Log("JAHR | "+lage+" Tag "+tag+" "+Weltzeit.Datum(x.k.zeit)+" | "+KpBuch(w).Replace("verdorben 0 verloren 0",""));Log("JAHR | "+lage+" Tag "+tag+" | Geld "+KpGeld(w));string l="";foreach(var a in x.Dorfkette.leute)l+=Fahrt.KetteName(a.id)+": "+a.grund+" H"+a.hungerTage+" · ";Log("JAHR | "+lage+" Tag "+tag+" | "+l+" Fische "+x.Dorfkette.fische+" Abgaben "+x.Dorfkette.abgaben+" Dienstlohn "+x.Dorfkette.dienstlohn+" Armentisch "+x.Dorfkette.armentisch+" Aufträge bisher "+x.Dorfkette.auftragFolge+" Müller: "+x.WirtschaftFach(Fahrt.MuellerPerson)?.grund+" Bäcker: "+x.WirtschaftFach(Fahrt.BaeckerPerson)?.grund);}
   }
   summe[art]=new Dictionary<string,int>();string erg="";foreach(var ware in KpWaren){summe[art][ware]=w.Zugang(ware);erg+=ware+" "+w.Zugang(ware)+" · ";}Log("JAHR | MÄUSE "+lage+" | gefressen "+x.Dorfkette.mausKorn+" Korn, "+x.Dorfkette.mausMehl+" Mehl, Ortstage mit Aushang "+aushang+", höchster Befall "+spitze.ToString("F2",de)+", Katzen bisher "+x.KatzeNummer(0)+"/"+x.KatzeNummer(1)+"/"+x.KatzeNummer(2)+", Brotpreis am Ende "+w.Preis(0,"brot"));
   {x.SchneiderSichern();var sn=x.Schneider;string t="";foreach(var q in new[]{"hanf","garn","fell","leder","sehne"})t+=q+" "+w.Zugang(q)+" · ";Log("JAHR | SCHNEIDER "+lage+" | geflickt "+sn.genaeht+" notdürftig "+sn.behelf+" offen "+sn.auftraege.Count+" | "+t+"Geld "+w.Geld(SchneiderRegel.Konto));if(!Fahrt.SchneiderGueltig(sn)||sn.genaeht<1){fehler++;Log("ABWEICHUNG | JAHR | Schneider steht");}}
   Log("JAHR | ERGEBNIS "+lage+" | "+erg+"Hungertage "+hungrig+" von "+tage+" | Rechenzeit "+uhr.ElapsedMilliseconds+" ms");{string f1="";foreach(var q in faul)f1+=q.Key+" "+q.Value+" · ";Log("JAHR | "+lage+" Fisch verdorben bei | "+f1);}foreach(var q in wer)Log("JAHR | "+lage+" Hunger | "+Fahrt.KetteName(q.Key)+": "+q.Value[0]+" Tage, davon Laden leer "+q.Value[1]+", ohne Geld "+q.Value[2]+", sonst "+q.Value[3]);foreach(var m in x.Dorfkette.meldungen)Log("JAHR | "+lage+" Meldung | "+m.text);yield return null;
  }
  foreach(var ware in new[]{"holzkohle","eisen","werkzeug","brot"})if(summe[0][ware]<=(ware=="eisen"?15:ware=="werkzeug"?8:3)){fehler++;Log("ABWEICHUNG | JAHR | Kette steht bei "+ware);}
  Log("JAHR | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // Welt ohne Zuschauer: zwei gleich gestartete Dörfer, eines in der Szene, eines entladen. Danach Ausfall des Müllers und zwei verlorene Ernten.
 IEnumerator Kettenfernprobe(){
  int fehler=0;void Soll(bool ok,string t){if(!ok)fehler++;Log((ok?"FERN | ok | ":"ABWEICHUNG | FERN | ")+t);}
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);var wetter=new Vector4(0,14,0,1);f.DorfWetter=()=>wetter;
  void Schritt(Fahrt x){x.k.gegner.Clear();x.k.gefahr=0;x.p.hueter=1;x.Tick(.1f);}
  for(int i=0;i<1500&&f.Dorfkette==null;i++)Schritt(f);if(f.Dorfkette==null){Log("ABWEICHUNG | FERN | keine Kette");Application.Quit(2);yield break;}
  Spielstand.Speichere(f,out _);string text=JsonUtility.ToJson(Spielstand.Lade(0,out _,true));
  Fahrt Entladen(){var x=new Fahrt(0,0,2,stand:JsonUtility.FromJson<Chronik>(text));x.KetteFern=true;return x;}
  void Fern(Fahrt x,float tage){for(float t=0;t<tage*TalfaunaTal.TagLaenge;t+=.5f)x.KetteFernlauf(.5f,wetter);}
  var b1=Entladen();var b2=Entladen();float tageDauer=2.5f;for(float t=0;t<tageDauer*TalfaunaTal.TagLaenge;t+=.1f){Schritt(f);if((int)(t*10)%1500==0)yield return null;}Fern(b1,tageDauer);Fern(b2,tageDauer);
  var w=f.Wirtschaft.buch;var v=b1.Wirtschaft.buch;Log("FERN | beobachtet | "+KpBuch(w));Log("FERN | entladen   | "+KpBuch(v));Log("FERN | Geld beobachtet "+KpGeld(w));Log("FERN | Geld entladen "+KpGeld(v));
  Soll(w.Bilanz()==null&&v.Bilanz()==null,"Beide Bücher stimmen");Soll(KpBuch(v)==KpBuch(b2.Wirtschaft.buch)&&KpGeld(v)==KpGeld(b2.Wirtschaft.buch),"Entladen gerechnet ist wiederholbar");Soll(w.Tag==v.Tag&&w.Takt==v.Takt&&w.GeldEingelegt==v.GeldEingelegt,"Gleicher Tag und gleiches Geld im Umlauf");
  foreach(var x in new[]{"holz","eisenerz","getreide"}){int a=w.Zugang(x),b=v.Zugang(x);Soll(Mathf.Abs(a-b)<=Mathf.Max(20,Mathf.Max(a,b)*.4f),x+" gewonnen: beobachtet "+a+", entladen "+b);}
  // Der einzige Müller fällt aus.
  var m=Entladen();m.WirtschaftFach(Fahrt.MuellerPerson).hp=0;Fern(m,6);var mb=m.Wirtschaft.buch;var n=Entladen();Fern(n,6);Soll(mb.Zugang("mehl")>4&&mb.Bilanz()==null,"Müller fällt aus, Vertretung mahlt: "+mb.Zugang("mehl")+" statt "+n.Wirtschaft.buch.Zugang("mehl")+" Mehl");
  // Zwei Ernten gehen verloren, danach muss noch Saat da sein. Beginn im Frühling, damit gesät werden darf.
  var e=Entladen();Fern(e,24);var eb=e.Wirtschaft.buch;for(int r=0;r<2;r++){Fern(e,5);foreach(int id in e.Dorfkette.acker)eb.FeldSchaden(id,100,"Probe: Missernte");Fern(e,5);}
  int saat=eb.Frei(KettenRegel.Ackerhof,"saatgut")+eb.Frei(KettenRegel.Ackerhof,"getreide"),steht=0;foreach(int id in e.Dorfkette.acker){var x=eb.Feld(id);if(x!=null&&x.Zustand==0)steht+=x.Saat;}int vor=eb.Zugang("getreide");Fern(e,40);
  Soll(eb.Zugang("getreide")>vor&&eb.Bilanz()==null,"Nach zwei Missernten "+saat+" Saatkorn im Lager und "+steht+" im Boden, danach "+(eb.Zugang("getreide")-vor)+" Korn geerntet, Brotpreis "+eb.Preis(0,"brot")+" "+e.KettePreisgrund("brot"));foreach(var x in e.Dorfkette.meldungen)if(x.text.Contains("Nachbarort"))Log("FERN | Meldung | "+x.text);
  Log("FERN | Ende, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
 // Das Fenster an jedem Platz, wie der Spieler es sieht, dazu Auftrag und Bestellung.
 IEnumerator Kettenfenster(){
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(.6f,14,0,2);
  void Schritt(float dt){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;f.Tick(dt);}
  for(int i=0;i<900&&f.Dorfkette==null;i++)Schritt(.1f);var k=f.Dorfkette;if(k==null){Log("ABWEICHUNG | FENSTER | keine Kette");Application.Quit(2);yield break;}
  for(int i=0;i<600;i++)Schritt(.1f);var w=f.Wirtschaft.buch;f.Markt.muenzen=300;w.Mitbringen("spieler","eisen",2);w.Mitbringen("spieler","holz",9);w.Mitbringen("spieler","werkzeug",1);
  k.auftraege.Add(new KettenAuftrag{id=++k.auftragFolge,geber=KettenRegel.Koehlerei,ware="holz",menge=8,lohn=0,frist=w.Tag+3});
  versteckt=false;fenster="";
  for(int i=0;i<=KettenRegel.Anzahl;i++){
   if(i<KettenRegel.Anzahl&&f.KetteFehlt(i))continue;f.p.ort=i<KettenRegel.Anzahl?k.Stand(i):k.baeume[1].P+new Vector2(1.3f,0);if(i==4)Log("FENSTER | Bestellung "+f.KetteBestellen("werkzeug")+" "+f.KetteSpielerGrund);
   for(int n=0;n<4;n++){k=f.Dorfkette;f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;Rahmen(.016f,1440,900);yield return null;}
   Foto("fenster-"+(i<KettenRegel.Anzahl?KettenRegel.Ortsname[i]:"Baum"),1440,900);}
  Log("FENSTER | fertig");Application.Quit(0);
 }
 // Nur Bilder: jede Station bei der Arbeit, dazu die Karre unterwegs.
 IEnumerator Kettenbilder(){
  Bereit();ton.stumm=true;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);f.DorfWetter=()=>new Vector4(0,16,0,1);
  void Schritt(float dt){f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;f.Tick(dt);}
  for(int i=0;i<900&&f.Dorfkette==null;i++)Schritt(.1f);var k=f.Dorfkette;if(k==null){Log("ABWEICHUNG | KETTENBILD | keine Kette");Application.Quit(2);yield break;}
  int daneben=0;float frist=f.k.zeit+1000;var fertig=new HashSet<string>();
  // Abstand der Bilder je Aufnahme: nah genug für Hände, weit genug für den ganzen Platz.
  var kaputt=new HashSet<int>();
  while(f.k.zeit<frist&&fertig.Count<19){
   Schritt(.1f);float std=Weltzeit.Stunde(f.k.zeit);if(std<8||std>16.5f)continue;
   // Nach dem Bild der normalen Arbeit bricht das Gerät, damit auch die Reparatur zu sehen ist.
   foreach(var (platz,tat,geraet) in new[]{(2,KettenTat.Graben,Fahrt.GeraetHaspel),(3,KettenTat.Werken,Fahrt.GeraetBalg),(6,KettenTat.Fischen,Fahrt.GeraetNetz)})if(fertig.Contains("kette-"+platz+"-"+tat)&&kaputt.Add(platz)){f.SchadenProbeSetze(geraet,0);k.geraetSeit[geraet]=f.Wirtschaft.buch.Takt;f.Wirtschaft.buch.Mitbringen(KettenRegel.Betriebe[platz],Fahrt.Geraete[geraet].material,Fahrt.Geraete[geraet].menge);}
   for(int i=0;i<KettenRegel.Anzahl;i++){if(i==4||f.KetteFehlt(i))continue;var a=k.leute[i];string name=null;
    if(Kettenansicht.Schafft(a)&&a.fortschritt>a.dauer*.4f)name="kette-"+i+"-"+a.tat;else if(a.tat==KettenTat.Liefern&&a.stufe==1&&a.menge>0&&a.index<a.weg.Count&&a.index>0)name="karre-"+a.ware;
    if(name==null||!fertig.Add(name))continue;
    var ziel=a.tat==KettenTat.Faellen||a.tat==KettenTat.Liefern?a.Ort:Vector2.Lerp(k.Platz(i),a.Ort,.55f);f.p.ort=f.g.Nahe(ziel+(ziel-k.Platz(4)).normalized*7,.4f,true,ziel,20);
    for(int n=0;n<14;n++){Schritt(.03f);InsBild(.03f);Mitspieler(.03f);}
    ziel=a.tat==KettenTat.Faellen||a.tat==KettenTat.Liefern?a.Ort:Vector2.Lerp(k.Platz(i),a.Ort,.55f);
    float zur=Mathf.Atan2((k.Platz(i)-a.Ort).x,(k.Platz(i)-a.Ort).y);var auge=f.g.Szene(ziel)+Vector3.up*1.1f;var frei=new List<KeyValuePair<float,float>>();for(int r=0;r<12;r++){float gr=r*Mathf.PI/6;float dist=name.StartsWith("karre")?4.4f:5.8f;Blick(f.g.Szene(ziel)+Vector3.up*.8f,.34f,gr,dist);var cam=Camera.main?Camera.main.transform.position:auge;float weg=1;var q0=new Vector2(cam.x,-cam.z);for(int n=1;n<=12;n++){var q=Vector2.Lerp(ziel,q0,n/12f);if(!f.g.Frei(q,.35f,true))weg-=1/12f;}frei.Add(new KeyValuePair<float,float>(weg+(Mathf.Abs(Mathf.DeltaAngle(gr*Mathf.Rad2Deg,(zur+Mathf.PI/2)*Mathf.Rad2Deg))<50?.05f:0),gr));}frei.Sort((x,y)=>y.Key.CompareTo(x.Key));float erst=frei[0].Value,zweit=frei.Find(x=>Mathf.Abs(Mathf.DeltaAngle(x.Value*Mathf.Rad2Deg,erst*Mathf.Rad2Deg))>55).Value;foreach(float gier in new[]{erst,zweit}){Blick(f.g.Szene(ziel)+Vector3.up*.8f,.34f,gier,name.StartsWith("karre")?4.4f:5.8f);Mitspieler(.01f);yield return null;Foto(name+"-"+(gier==erst?"a":"b"),1280,800);}
    if(name.StartsWith("karre")?KettenGriffe[a.platz]>.06f:Kettenansicht.Schafft(a)&&KettenGriffe[a.platz]>.35f){daneben++;Log("ABWEICHUNG | KETTENBILD | "+name+" greift daneben");}
    if(name.StartsWith("karre")){var kf=System.Array.Find(kettenFigur,y=>y!=null&&y.wer==a.id);if(kf!=null){var rw=kf.karre.transform.TransformPoint(0,.28f,.62f);var gez=new Vector2(rw.x,-rw.z);var bl=f.KarrenBlick(a).normalized;Vector2 quell=default;foreach(var s0 in f.g.shrines)if(s0!=null&&s0.name=="Quellstein")quell=s0.P;
     Log("KETTENBILD | Rad "+name+" | Mann "+a.Ort+", Rad gezeichnet "+gez+", Rad nach Weg "+(a.Ort+bl*Karrengang.Lang)+", Abweichung "+Vector2.Angle(gez-a.Ort,bl).ToString("F0",CultureInfo.InvariantCulture)+"°, Brunnen "+(gez-quell).magnitude.ToString("F2",CultureInfo.InvariantCulture)+" m, Weg "+a.index+"/"+a.weg.Count+", Gangzeit "+a.gangZeit.ToString("F1",CultureInfo.InvariantCulture));}}
    Log("KETTENBILD | "+name+" | Griff "+KettenGriffe[a.platz].ToString("F3",CultureInfo.InvariantCulture)+" m | "+a.grund);
   }
  }
  Log("KETTENBILD | fertig "+fertig.Count+", daneben "+daneben);Application.Quit(daneben==0?0:2);
 }
 // Kette vom Baum bis zum Werkzeug über mehrere Spieltage. nass: derselbe Lauf bei Dauerregen als Gegenprobe.
 IEnumerator Kettenprobe(bool nass,bool spieler=false){
  int fehler=0,geprueft=0;var de=CultureInfo.InvariantCulture;
  void Info(string t)=>Log("KETTE | "+t);
  void Soll(bool ok,string t){geprueft++;if(ok)Info("ok | "+t);else{fehler++;Log("ABWEICHUNG | KETTE | "+t);}}
  string berufe="";try{berufe=Berufsbuch.Pruefen();}catch(Exception e){berufe=e.Message;}Soll(berufe.StartsWith("Berufsbuch ok"),berufe);
  float takt=KpTakt("KETTE");
  Bereit();ton.stumm=true;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);
  Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);Mitspieler(.016f);
  var wetter=nass?new Vector4(.6f,12,.2f,4):new Vector4(0,16,0,1);f.DorfWetter=()=>wetter;
  if(Flag("--ohnezuzug"))f.KetteOhneNachzug(); // Gegenprobe: das Dorf ohne Imker und Gerber
  var uhr=new System.Diagnostics.Stopwatch();double ms=0,spitze=0;int schritte=0;float sprung=0;string sprungWer="",bilanz=null;var letzte=new Dictionary<string,Vector2>();
  var ankunft=new Dictionary<int,Vector2>();var angekommen=new HashSet<int>(); // Imker und Gerber ziehen später zu: Vorher gibt es sie nicht, danach zählt jeder Schritt
  var tat=new Dictionary<string,Dictionary<string,int>>();
  void Lauf(float sekunden,Func<bool> bis=null){
   for(float t=0;t<sekunden;t+=takt){
    f.k.gegner.Clear();f.p.hueter=1;f.k.gefahr=0;uhr.Restart();f.Tick(takt);uhr.Stop();double m=uhr.Elapsed.TotalMilliseconds;ms+=m;spitze=Math.Max(spitze,m);schritte++;
    if(f.Dorfkette!=null){foreach(var a in f.Dorfkette.leute){if(a.platz!=4&&!f.KetteFehlt(a.platz)){if(a.platz>=KettenRegel.Imker&&!ankunft.ContainsKey(a.platz))ankunft[a.platz]=a.Ort;if((a.Ort-f.Dorfkette.Stand(a.platz)).sqrMagnitude<1)angekommen.Add(a.platz);if(letzte.TryGetValue(a.id,out var v)&&Vector2.Distance(v,a.Ort)>sprung){sprung=Vector2.Distance(v,a.Ort);sprungWer=a.id+" "+KettenTat.Name(a.tat)+", von "+v.ToString("F2")+" nach "+a.Ort.ToString("F2")+", Tag "+f.Wirtschaft.buch.Tag;}letzte[a.id]=a.Ort;}
      if(!tat.TryGetValue(a.id,out var d))tat[a.id]=d=new Dictionary<string,int>();string was=a.tat==0?a.grund:KettenTat.Name(a.tat);if(was.StartsWith("Hütet"))was="hütet den Meiler";d.TryGetValue(was,out int n);d[was]=n+1;}
     if(schritte%20==0)bilanz??=f.Wirtschaft.buch.Bilanz();}
    if(bis!=null&&bis())return;
   }
  }
  void Tagwerk(string wann){foreach(var a in f.Dorfkette.leute){var l=new List<KeyValuePair<string,int>>(tat[a.id]);l.Sort((x,y)=>y.Value.CompareTo(x.Value));int ges=0;foreach(var x in l)ges+=x.Value;string t="";for(int i=0;i<Math.Min(7,l.Count);i++)t+=l[i].Key+" "+(100f*l[i].Value/ges).ToString("F0",de)+" % · ";Info(wann+" | "+Fahrt.KetteName(a.id)+" | "+t+"Hunger "+a.hungerTage);}tat.Clear();}
  Lauf(150,()=>f.Dorfkette!=null);Soll(f.Dorfkette!=null,"Die Handwerker lassen sich nieder nach "+f.k.zeit.ToString("F1",de)+" s, Spitze "+spitze.ToString("F0",de)+" ms, eigene Suche höchstens "+f.KetteSuchzeit.ToString("F0",de)+" ms");
  if(f.Dorfkette==null){Application.Quit(2);yield break;}
  var k=f.Dorfkette;var w=f.Wirtschaft.buch;
  for(int i=0;i<KettenRegel.Anzahl;i++)Info("Ort | "+KettenRegel.Ortsname[i]+" "+k.Platz(i).ToString("F1")+", "+Vector2.Distance(k.Platz(i),f.MarktPosition(0)).ToString("F0",de)+" m vom Markt");
  Info("Wald | "+k.baeume.Count+" Bäume");Soll(k.baeume.Count>=20,"Genug Bäume im Schlag");
  if(!spieler){
  Info("Beginn | "+KpBuch(w));spitze=0;ms=0;schritte=0;yield return null;
  for(int tag=1;tag<=4;tag++){
   Lauf(TalfaunaTal.TagLaenge);Info("Tag "+tag+" | "+KpBuch(w));Info("Tag "+tag+" | Geld "+KpGeld(w));Tagwerk("Tag "+tag);
   Info("Tag "+tag+" | Preise Holz "+w.Preis(0,"holz")+", Kohle "+w.Preis(0,"holzkohle")+", Erz "+w.Preis(0,"eisenerz")+", Eisen "+w.Preis(0,"eisen")+", Werkzeug "+w.Preis(0,"werkzeug")+" | Grube Wasser "+k.grubenWasser.ToString("F2",de)+", Erz übrig "+k.erz);
   yield return null;}
  string not="";foreach(var a in k.leute)not+=Fahrt.KetteName(a.id)+" "+a.platzNot+" · ";Info("Auf den freien Arbeitsplatz gewartet: "+not);
  foreach(var m in k.meldungen)Info("Meldung | "+m.text);
  Soll(bilanz==null&&w.Bilanz()==null,"Jede Ware und jede Münze ist genau einmal da "+(bilanz??w.Bilanz()));
  Soll(k.erz==KettenRegel.ErzStart-w.Zugang("eisenerz"),"Gefördertes Erz fehlt im Gang: "+(KettenRegel.ErzStart-k.erz)+" gefördert, "+w.Zugang("eisenerz")+" gebucht");
  int gefaellt=0,stamm=0;foreach(var b in k.baeume)if(b.gefaellt>0){gefaellt++;stamm+=Fahrt.KetteStammholz(b.hoehe);}
  Soll(stamm==w.Zugang("holz")-12,"Alles neue Holz stammt aus "+gefaellt+" gefällten Bäumen: "+stamm+" und "+(w.Zugang("holz")-12));
  if(!nass){float bis=f.k.zeit;for(int tag=5;tag<=8&&(w.Zugang("waffe")==0||w.Zugang("werkzeug")<=3);tag++){Lauf(TalfaunaTal.TagLaenge,()=>w.Zugang("waffe")>0&&w.Zugang("werkzeug")>3);Info("Tag "+tag+" | "+KpBuch(w));Info("Tag "+tag+" | Geld "+KpGeld(w));Tagwerk("Tag "+tag);}Soll(w.Zugang("holzkohle")>0,"Holzkohle gebrannt: "+w.Zugang("holzkohle"));Soll(w.Zugang("eisen")>0,"Eisen verhüttet: "+w.Zugang("eisen"));Soll(w.Zugang("werkzeug")>3,"Werkzeug geschmiedet: "+(w.Zugang("werkzeug")-3));Soll(w.Zugang("waffe")>0,"Waffe geschmiedet: "+w.Zugang("waffe")+", "+((f.k.zeit-bis)/TalfaunaTal.TagLaenge).ToString("F1",de)+" Tage nach Tag 4 beides fertig");}
  Info("ERGEBNIS "+(nass?"nass":"trocken")+" | Holz "+(w.Zugang("holz")-12)+", Kohle "+w.Zugang("holzkohle")+", Erz "+w.Zugang("eisenerz")+", Eisen "+w.Zugang("eisen")+", Werkzeug "+(w.Zugang("werkzeug")-3)+", Waffen "+w.Zugang("waffe"));
  Soll(sprung<=.27f,"Niemand wird versetzt, größter Schritt "+sprung.ToString("F2",de)+" m "+sprungWer);
  if(!Flag("--ohnezuzug"))foreach(int i in new[]{KettenRegel.Imker,KettenRegel.Gerber}){bool da=ankunft.TryGetValue(i,out var von);Soll(da&&(von-k.Stand(i)).magnitude>10&&angekommen.Contains(i),KettenRegel.Ortsname[i]+": kommt zu Fuß von "+von.ToString("F1")+" an den Platz "+k.Stand(i).ToString("F1"));}
  Info("Schrittkosten Mittel "+(ms/schritte).ToString("F2",de)+" ms, Spitze "+spitze.ToString("F0",de)+" ms; davon Dorfkette Mittel "+(f.KetteZeit/schritte).ToString("F2",de)+" ms, Spitze "+f.KetteZeitSpitze.ToString("F0",de)+" ms; reine Rechenzeit höchstens "+f.KetteRechenSpitze.ToString("F1",de)+" ms, über 16 ms "+f.KetteUeber16+" von "+schritte+" Schritten");
  if(!nass){
   // Laden mitten in der Kette: jemand trägt Ware, etwas ist in Arbeit.
   KettenPerson traeger=null;Lauf(300,()=>{foreach(var a in f.Dorfkette.leute)if(a.menge>0&&a.stufe==1&&a.weg.Count-a.index>1)traeger=a;return traeger!=null;});
   Soll(traeger!=null,"Ware ist unterwegs: "+traeger?.menge+" "+traeger?.ware+" bei "+traeger?.id);
   Soll(Spielstand.Speichere(f,out string fehlt),"Gesichert "+fehlt);var chronik=Spielstand.Lade(0,out fehlt,true);
   if(chronik!=null&&traeger!=null){string vorher=KpBuch(w),geld=KpGeld(w);var g2=new Fahrt(0,0,2,stand:chronik);var a2=g2.KettePerson(traeger.id);
    Soll(g2.KetteSpeicherOk&&a2!=null&&a2.menge==traeger.menge&&a2.ware==traeger.ware&&a2.tat==traeger.tat&&Vector2.Distance(a2.Ort,traeger.Ort)<.01f,"Nach dem Laden trägt dieselbe Person dieselbe Ware am selben Ort");
    Soll(KpBuch(g2.Wirtschaft.buch)==vorher&&KpGeld(g2.Wirtschaft.buch)==geld&&g2.Wirtschaft.buch.Bilanz()==null,"Alle Mengen und Kassen gleich");
    Soll(g2.Dorfkette.erz==k.erz&&g2.Dorfkette.meilerHolz==k.meilerHolz&&Mathf.Abs(g2.Dorfkette.meiler-k.meiler)<.01f,"Meiler und Erzgang gleich");
    Einschiffen(g2);InsBild(.016f,true);g2.DorfWetter=()=>wetter;f=g2;letzte.Clear();sprung=0;k=f.Dorfkette;w=f.Wirtschaft.buch;Lauf(150,()=>a2.menge==0||a2.tat!=traeger.tat||a2.stufe!=1);Soll(w.Bilanz()==null&&(a2.menge==0||a2.tat!=traeger.tat||a2.stufe!=1),"Die geladene Fuhre kommt an, "+KettenTat.Name(a2.tat)+(a2.menge>0&&a2.stufe==1?" · "+a2.menge+" "+a2.ware+" an "+a2.ziel+" · steht bei "+a2.Ort+" · "+a2.grund+" · Stunde "+f.DorfStunde.ToString("F1")+" · in der Nähe: "+KpNah(f,a2):""));
    var alt=JsonUtility.FromJson<Chronik>(JsonUtility.ToJson(chronik));alt.kette="{defekt";var g3=new Fahrt(0,0,2,stand:alt);Soll(g3.Dorfkette==null&&!g3.KetteSpeicherOk,"Unlesbarer Text legt nichts Neues an");g3.KetteSichern();Soll(g3.s.kette=="{defekt","Unlesbarer Text bleibt stehen");}
   yield return null;
  }
  }else{
   // Ein Betrieb gibt dem Schmied sein zweites Werkzeug zum Verkauf, sonst müsste die Probe Tage auf die erste Ware warten.
   w.Uebertragen(KettenRegel.Koehlerei,KettenRegel.Schmiedehof,"werkzeug",1,0);
   // Der Spieler geht dieselbe Kette mit eigenen Händen.
   var h=f.Wirtschaft.buch;f.Markt.muenzen=400;
   void Hin(int i){f.p.ort=k.Stand(i);}
   bool Tue(string was){float vor=f.k.zeit;if(!f.KetteSpielerStart(was)){Info("Spieler | "+was+" | "+f.KetteSpielerGrund);return false;}var ort=f.p.ort;Lauf(400,()=>{f.p.ort=ort;return f.KetteSpielerRezept=="";});Info("Spieler | "+was+" | "+f.KetteSpielerGrund+" | "+(f.k.zeit-vor).ToString("F0",de)+" s");return f.KetteSpielerGrund=="Fertig.";}
   Hin(4);if(h.Frei(KettenRegel.Schmiedehof,"werkzeug")==0)Lauf(600,()=>h.Frei(KettenRegel.Schmiedehof,"werkzeug")>0);Hin(4);Soll(f.KetteHandel(4,"werkzeug",true)&&h.Bestand("spieler","werkzeug")==1,"Spieler kauft Werkzeug beim Schmied, übrig "+f.Markt.muenzen+" Münzen "+f.KetteSpielerGrund);
   int holz0=h.Bestand("spieler","holz");foreach(var b in k.baeume)if(b.gefaellt==0){f.p.ort=b.P+new Vector2(1.2f,0);break;}Soll(Tue("faellen")&&h.Bestand("spieler","holz")>holz0,"Spieler fällt einen Baum: "+(h.Bestand("spieler","holz")-holz0)+" Holz");
   if(h.Bestand("spieler","holz")<9){Hin(0);while(h.Bestand("spieler","holz")<9&&f.KetteHandel(0,"holz",true)){}}
   Hin(1);bool kohle=Tue("holzkohle");Soll(kohle,"Spieler brennt Holzkohle: "+h.Bestand("spieler","holzkohle"));
   k.grubenWasser=.6f;Hin(2);Soll(!f.KetteSpielerStart("graben"),"Volle Grube lässt sich nicht abbauen: "+f.KetteSpielerGrund);Soll(Tue("schoepfen")&&k.grubenWasser<.35f,"Spieler schöpft die Grube aus");Soll(Tue("graben"),"Spieler bricht Erz: "+h.Bestand("spieler","eisenerz"));
   Hin(3);Soll(Tue("eisen"),"Spieler verhüttet Eisen: "+h.Bestand("spieler","eisen"));
   Hin(4);Soll(!f.KetteSpielerStart("werkzeug"),"Werkzeug verlangt Übung: "+f.KetteSpielerGrund);f.BerufLernen("held","schmied",20);int wz=h.Bestand("spieler","werkzeug");Soll(Tue("werkzeug")&&h.Bestand("spieler","werkzeug")==wz+1,"Spieler schmiedet ein Werkzeug");
   // Bestellung beim Schmied: Material und Lohn hinterlegen, abbrechen, erneut bestellen, abholen.
   while(h.Bestand("spieler","eisen")<1&&f.KetteHandel(4,"eisen",true)){}h.Uebertragen(KettenRegel.Forst,"spieler","holz",1,0);if(h.Bestand("spieler","eisen")<1)h.Uebertragen(KettenRegel.Huette,"spieler","eisen",1,0);if(h.Bestand("spieler","eisen")<1){h.Mitbringen("spieler","eisen",1);Info("Spieler | 1 Eisen für die Bestellung verbucht gestellt");}
   Hin(4);int geld0=f.Markt.muenzen,eisen0=h.Bestand("spieler","eisen");Soll(f.KetteBestellen("werkzeug"),"Bestellung hinterlegt "+f.KetteSpielerGrund);var best=f.KetteAuftraege.Find(q=>q.art==1);
   Soll(best!=null&&f.Markt.muenzen==geld0-best.lohn&&h.Bestand("spieler","eisen")==eisen0-1&&h.Bilanz()==null,"Material und Lohn liegen beim Treuhänder");
   Soll(best!=null&&f.KetteBestellungAbbrechen(best.id)&&f.Markt.muenzen==geld0&&h.Bestand("spieler","eisen")==eisen0,"Abbruch gibt alles zurück");
   Soll(f.KetteBestellen("werkzeug"),"Zweite Bestellung "+f.KetteSpielerGrund);best=f.KetteAuftraege.Find(q=>q.art==1&&q.stand==1);var amb=f.p.ort;if(best!=null)Lauf(700,()=>{f.p.ort=amb;return best.stand>=2;});int wz2=h.Bestand("spieler","werkzeug");Soll(best!=null&&best.stand==2&&f.KetteAbholen(best.id)&&h.Bestand("spieler","werkzeug")==wz2+1,"Schmied hat die Bestellung geliefert, Stand "+best?.stand);
   // Lieferauftrag aus echtem Mangel
   Lauf(400,()=>f.KetteAuftraege.Exists(q=>q.art==0&&q.stand==0));var ruf=f.KetteAuftraege.Find(q=>q.art==0&&q.stand==0);Info("Auftrag | "+(ruf==null?"keiner":ruf.menge+" "+ruf.ware+" für "+ruf.geber+", Lohn "+ruf.lohn));
   if(ruf!=null){f.p.ort=f.KetteAuftragZiel(ruf);Soll(f.KetteAnnehmen(ruf.id),"Auftrag angenommen "+f.KetteSpielerGrund);if(h.Bestand("spieler",ruf.ware)<ruf.menge){Soll(!f.KetteAbliefernSpieler(ruf.id),"Ohne Ware kein Lohn: "+f.KetteSpielerGrund);h.Mitbringen("spieler",ruf.ware,ruf.menge);}int g1=f.Markt.muenzen;Soll(f.KetteAbliefernSpieler(ruf.id)&&f.Markt.muenzen==g1+ruf.lohn&&!f.KetteAbliefernSpieler(ruf.id),"Ware übergeben, Lohn einmal ausgezahlt");}
   Soll(h.Bilanz()==null,"Bilanz nach der Arbeit des Spielers "+h.Bilanz());
  }
  Info("Ende "+geprueft+" Prüfungen, Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
