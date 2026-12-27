using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Acker, Mühle, Backhaus und Fischplatz der Dorfkette, dazu Wetterfolgen. Mengen und Geld stehen im Wirtschaftsbuch.
public partial class Fahrt {
 // ------------------------------------------------ Acker
 int KetteStreifenOffen(){int n=0;foreach(int id in dkette.acker){var f=KBuch.Feld(id);if(f==null||f.Zustand!=0)n++;}return n;}
 // Korn, das für die nächste Aussaat liegen bleibt. Im Winter ist das die ganze Saatreserve.
 int KetteSaatBedarf()=>Mathf.Max(0,KettenRegel.Saatreserve-KBuch.Frei(KettenRegel.Ackerhof,"saatgut"));
 // Gesät wird nur, was vor dem Winter noch reif wird.
 bool KetteSaatzeit(){int tag=Weltzeit.TagImJahr(k.zeit);return tag<3*Weltzeit.ZeitTage-Ortswirtschaft.ReifeTage;}
 // Nach Missernten wird gesät, was noch da ist, notfalls ein halber Streifen: so erholt sich der Hof aus eigener Saat.
 int KetteSaatmenge()=>Mathf.Min(KettenRegel.StreifenSaat,KBuch.Frei(KettenRegel.Ackerhof,"saatgut")+KBuch.Frei(KettenRegel.Ackerhof,"getreide"));
 void KetteAcker(KettenPerson a){
  var w=KBuch;var heim=dkette.Stand(5);int saat=KetteSaatmenge();
  foreach(int id in dkette.acker){var f=w.Feld(id);if(f==null||f.Zustand!=0||w.Tag-f.Tag<Ortswirtschaft.ReifeTage)continue;
   if(!w.KannErnten(a.betrieb,id)){a.grund=w.Grund=="arbeit"?"Tagwerk geschafft":"Kann nicht ernten: "+w.Grund;a.warte=5;return;}
   if(KetteStart(a,KettenTat.Ernten,heim,"Schneidet reifes Korn"))a.dauer=f.Saat;return;}
  if(KetteStreifenOffen()==0){a.grund="Das Korn wächst";a.warte=6;return;}
  if(w.OrtDaten(0).Frost){a.grund="Der Boden ist gefroren";a.warte=10;return;}
  if(!KetteSaatzeit()){a.grund=Weltzeit.Zeit(k.zeit)==Jahreszeit.Winter?"Winterruhe auf dem Acker":"Zu spät im Jahr für neue Saat";a.warte=10;return;}
  int fehlt=saat-w.Frei(a.betrieb,"saatgut");if(saat<1){a.grund="Kein Saatgut mehr";a.warte=10;return;}
  // Fehlt Saatgut, wird erst Korn ausgelesen, danach gesät: zwei getrennte Arbeiten.
  int stunden=fehlt>0?fehlt:2*saat;if(w.ArbeitFrei(a.betrieb)<stunden){a.grund="Tagwerk geschafft";a.warte=5;return;}
  if(KetteStart(a,KettenTat.Saeen,heim,fehlt>0?"Liest Saatkorn aus":"Bestellt einen Streifen"))a.dauer=stunden;
 }
 void KetteAckerFertig(KettenPerson a){
  var w=KBuch;int saat=KetteSaatmenge();
  if(a.tat==KettenTat.Ernten){foreach(int id in dkette.acker){var f=w.Feld(id);if(f==null||f.Zustand!=0||w.Tag-f.Tag<Ortswirtschaft.ReifeTage)continue;int schaden=f.Schaden,n=w.Ernten(a.betrieb,id);
    if(n<0){KetteFrei(a,5,w.Grund);return;}if(w.Bestand(a.betrieb,"hanf")<8)w.Fund(a.betrieb,"hanf",2,"Hanf vom Feldrand");KetteAbnutzen(a,f.Saat);BerufLernen(a.id,a.beruf,1);KetteMelde("Ernte: "+n+" Korn von einem Streifen"+(schaden>0?", "+schaden+" % hat das Wetter genommen.":"."));break;}KetteFrei(a,.5f,"");return;}
  int fehlt=saat-w.Frei(a.betrieb,"saatgut");if(fehlt>0){if(w.Produzieren(a.betrieb,"saatgut",fehlt,a.id))KetteFrei(a,.5f,"");else KetteFrei(a,5,w.Grund);return;}
  for(int i=0;i<dkette.acker.Length;i++){var f=w.Feld(dkette.acker[i]);if(f!=null&&f.Zustand==0)continue;int neu=w.Saeen(a.betrieb,saat);if(neu>0){dkette.acker[i]=neu;KetteAbnutzen(a,2*saat);BerufLernen(a.id,a.beruf,1);}break;}
  KetteFrei(a,.5f,"");
 }

 // ------------------------------------------------ Fischplatz am Ufer, endlicher Bestand, der nachwächst
 void KetteFischplatz(){
  // Rund um das Wehrbecken, vom Dorf aus zuerst: trockener Stand, davor Wasser. Eine Richtung je Bild.
  var mitte=Wasserreise.Becken;var zum=ketteStart-mitte;int n=ketteTeil++,nein1=ketteNein[1],nein2=ketteNein[2];if(n>=64){Ablauf.Log("Dorfkette: kein Fischplatz am Ufer, Ablehnungen "+string.Join("/",ketteNein));kettePlatz++;ketteRing=ketteTeil=0;return;}
  var aus=Richtung(Mathf.Atan2(zum.x,zum.y)+(n%2==0?1:-1)*((n+1)/2)*Mathf.PI/32);if(Vector2.Dot(aus,zum)<=0&&n<8)aus=zum.normalized;
  for(float r=5;r<24;r+=.4f){var q=mitte+aus*r;if(Wasserreise.Tiefe(g,q)>.05f)continue;
   float d=0;Vector2 nass=q;for(float v=.8f;v<=3.4f;v+=.4f){float x=Wasserreise.Tiefe(g,q-aus*v);if(x>d){d=x;nass=q-aus*v;}}if(d<.15f){ketteNein[1]++;continue;}
   if(!g.Frei(q,.4f,Offen,true)||!g.Frei(q,.34f,Offen)||!BotPunkt(q)){ketteNein[2]++;continue;}
   int fund=KetteFischwegSuchen(ketteStart,q);if(fund<0){ketteTeil=n;ketteNein[1]=nein1;ketteNein[2]=nein2;return;}if(fund==0){if(++ketteNein[3]>=4)ketteTeil=64;return;}
   ketteNeu.px[6]=nass.x;ketteNeu.pz[6]=nass.y;ketteNeu.sx[6]=q.x;ketteNeu.sz[6]=q.y;kettePlatz++;ketteRing=ketteTeil=0;return;}
 }
 // Der Weg zum Wasser ist weit und macht einen Bogen. Er wird einmal breit gesucht und dann in beide Richtungen benutzt.
 List<Vector2> ketteFischweg;float ketteFischSperre;
 // Rückgabe wie DorfPfadStand: 1 gefunden, 0 kein Weg, -1 wird noch gesucht.
 int KetteFischwegSuchen(Vector2 von,Vector2 stand){
  DorfWegePruefen();var a=DorfAuftragSuchen(von,stand,0,true);if(a==null){a=new Dorfauftrag{von=von,ziel=stand,fisch=true};dorfAuftraege.Add(a);}
  int r=DorfAntwort(a);if(r<=0)return r;
  var weg=ketteFischweg=new List<Vector2>(a.weg);var st=dkette??ketteNeu;if(st!=null){st.fwx=new float[weg.Count];st.fwz=new float[weg.Count];for(int i=0;i<weg.Count;i++){st.fwx[i]=weg[i].x;st.fwz[i]=weg[i].y;}}return 1;
 }
 IEnumerable<int> KetteFischwegTeile(Dorfauftrag a){
  // Das schnelle Raster gibt die Richtung vor; nur Stücke, die zu Fuß nicht passen, werden im engen Streifen nachgebessert.
  var von=a.von;var stand=a.ziel;var weg=a.weg;var grob=new List<Vector2>();foreach(int x in dorfWege.FindeTeile(von,stand,Offen,grob))yield return x;bool ok=dorfWege.gefunden&&grob.Count>0;int stuecke=0;
  if(ok){if((grob[grob.Count-1]-stand).sqrMagnitude>.01f)grob.Add(stand);var vor=von;for(int i=0;i<grob.Count&&ok;i++){yield return i;if(!BotPunkt(grob[i])&&i<grob.Count-1)continue;
    dorfWege.kosten+=Mathf.CeilToInt((grob[i]-vor).magnitude/.15f);if(BotDirekt(vor,grob[i]))weg.Add(grob[i]);else{var teil=new Dorfauftrag();stuecke++;foreach(int x in DorfPfadTeile(vor,grob[i],teil))yield return x;ok=teil.gut;weg.AddRange(teil.weg);}vor=grob[i];}}
  Ablauf.Log("Dorfkette: Fischerweg "+(ok?weg.Count+" Punkte, "+stuecke+" Stücke nachgebessert":"nicht gefunden"));
  if(ok){weg.Insert(0,von);a.gut=true;}
 }
 int KettePfad(Vector2 von,Vector2 ziel,List<Vector2> weg){
  if(dkette==null||KetteFehlt(6)||(von-ziel).sqrMagnitude<400)return DorfPfadStand(von,ziel,weg);
  var ufer=dkette.Stand(6);bool hin=(ziel-ufer).sqrMagnitude<9,her=(von-ufer).sqrMagnitude<144;if(!hin&&!her)return DorfPfadStand(von,ziel,weg);
  if(ketteFischweg==null&&dkette.fwx!=null&&dkette.fwz!=null&&dkette.fwx.Length>1&&dkette.fwx.Length==dkette.fwz.Length&&dkette.fwx.Length<400){ketteFischweg=new List<Vector2>();for(int i=0;i<dkette.fwx.Length;i++)ketteFischweg.Add(new Vector2(dkette.fwx[i],dkette.fwz[i]));}
  if(ketteFischweg==null){if(k.zeit<ketteFischSperre)return 0;int fund=KetteFischwegSuchen(g.Nahe(MarktPosition(0),.38f,Offen,MarktPosition(0),22),ufer);if(fund==0)ketteFischSperre=k.zeit+30;if(fund<=0)return fund;}
  var w=ketteFischweg;int i1=0,i2=0;for(int i=0;i<w.Count;i++){if((w[i]-von).sqrMagnitude<(w[i1]-von).sqrMagnitude)i1=i;if((w[i]-ziel).sqrMagnitude<(w[i2]-ziel).sqrMagnitude)i2=i;}
  var a=new List<Vector2>();var b=new List<Vector2>();int ra=DorfPfadStand(von,w[i1],a),rb=ra==0?0:DorfPfadStand(w[i2],ziel,b);if(ra<=0||rb<=0)return ra==0||rb==0?0:-1;
  weg.Clear();weg.AddRange(a);for(int i=i1;i!=i2;)weg.Add(w[i+=i<i2?1:-1]);weg.AddRange(b);return 1;
 }
 void KetteFischen(KettenPerson a,Vector4 wetter){
  var w=KBuch;if(wetter.y<-2){a.grund="Eis auf dem Wasser";a.warte=8;return;}if(dkette.fische<20){a.grund="Kaum noch Fische, er schont den Bestand";a.warte=15;return;}
  if(w.ArbeitFrei(a.betrieb)<2){a.grund="Tagwerk geschafft";a.warte=5;return;}if(KetteStart(a,KettenTat.Fischen,dkette.Stand(6),KetteRute?"Angelt nur mit der Rute, "+(KetteDefekt(GeraetBoot)?"das Boot ist leck":"das Netz ist gerissen"):"Fischt am Ufer"))a.dauer=KetteRute?4:2;
 }
 bool KetteRute=>KetteDefekt(GeraetBoot)||KetteDefekt(GeraetNetz);
 void KetteFangFertig(KettenPerson a){
  bool rute=KetteRute;int n=rute?1:Mathf.Clamp(dkette.fische/40,1,3);if(!rute){KetteVerschleiss(GeraetBoot,Geraete[GeraetBoot].arbeit);KetteVerschleiss(GeraetNetz,Geraete[GeraetNetz].arbeit);}if(!KBuch.Gewinnen(a.betrieb,"fisch",n)){KetteFrei(a,5,KBuch.Grund);return;}dkette.fische-=n;BerufLernen(a.id,a.beruf,1);KetteFrei(a,.5f,"");
 }

 // ------------------------------------------------ Müller und Bäcker arbeiten selbständig, solange der Spieler sie nicht unter Vertrag hat
 readonly Berufsvorgang[] kornVorgang=new Berufsvorgang[2];
 public Berufsvorgang KornVorgang(string id){var v=kornVorgang[id==BaeckerPerson?1:0];return v!=null&&v.akteur==id&&v.phase==1?v:null;}
 void KornTick(float dt,float h){
  var d=Wirtschaft;var w=KBuch;if(d?.fachleute==null)return;bool nacht=Weltzeit.IstNacht(k.zeit);
  for(int i=0;i<2;i++){
   var a=WirtschaftFach(i==0?MuellerPerson:BaeckerPerson);kornVorgang[i]=null;if(a==null||a.freigegeben)continue;if(a.hp<=0){KetteVertretung(i,h,nacht);continue;}
   var v=AktuelleBerufsaktion;bool reist=Bote!=null&&Bote.akteur==a.id&&Bote.phase!=3;
   if(!KetteOhne&&(reist||a.phase!=0||a.warte>0||DorfFuehrt(a.id)||SiedlungsBauGefahr(a.Ort)||k.gefahr>0&&DorfFeind(a.Ort,8.5f)!=null))continue;if(nacht)continue;
   // Hunger steigt in WirtschaftFachTick; im Fernlauf zählt derselbe Wert hier.
   if(KetteOhne)a.hunger=Mathf.Min(100,a.hunger+dt*45f/TalfaunaTal.TagLaenge);
   if(a.hunger>=60&&w.Frei(Baecker,"brot")>0){int preis=w.Preis(0,"brot");if(w.Geld(a.id)<preis)w.Uebertragen(a.betrieb,a.id,"",0,Mathf.Min(preis-w.Geld(a.id),w.Geld(a.betrieb)));
    if(w.Geld(a.id)>=preis){if(KetteOhne||(a.Ort-d.Platz(2)).sqrMagnitude<=4)FachMahl(a);else if(FachWeg(a,d.Platz(2),1)){a.quelle="essen";continue;}else a.warte=3;}}
   string rezept=i==0?"mahlen":"backen",roh=i==0?"getreide":"mehl",aus=i==0?"mehl":"brot";int bedarf=i==0?3:2;
   if(w.Bestand(a.betrieb,aus)>=(i==0?8:5)&&dkette.kornArbeit[i]<=0){a.grund="Genug Vorrat";continue;}
   if(w.Frei(a.betrieb,roh)<bedarf){
    string quelle=i==0?Hof:Muehle;if(w.Frei(quelle,roh)<bedarf-w.Frei(a.betrieb,roh)){a.grund=i==0?"Wartet auf Korn":"Wartet auf Mehl";a.warte=3;continue;}
    if(KetteOhne)w.Uebertragen(quelle,a.betrieb,roh,bedarf-w.Frei(a.betrieb,roh),0);else{if(FachWeg(a,d.Platz(i==0?0:1),1))a.quelle=quelle;else a.warte=3;continue;}}
   if(i==0&&w.Akt(Muehle).Defekt){ // Bleibt der Schaden liegen, kommt nach acht Stunden der Handwerker des Dorfes.
    a.grund=w.Frei(Muehle,"holz")<2?"Die Mühle ist verschlissen, Holz für die Reparatur fehlt":"Die Mühle ist verschlissen, der Handwerker kommt";dkette.muehlenSchaden+=h;
    if(dkette.muehlenSchaden>=8){KetteDorfZahlt(Muehle,6);if(w.Reparieren(Muehle,"dorf.handwerker")){dkette.muehlenSchaden=0;KetteMelde("Der Handwerker hat die Mühle mit 2 Holz repariert.");}}continue;}
   if(i==0)dkette.muehlenSchaden=0;
   if(!w.KannProduzieren(a.betrieb,rezept,1,a.id)){a.grund=w.Grund=="arbeit"?"Tagwerk geschafft":i==1&&w.Frei(a.betrieb,"holz")<1?"Kein Holz für den Ofen":w.Grund;a.warte=3;continue;}
   float dauer=KetteStunden(rezept,1);
   // Feuchtes Korn mahlt sich schwer: bei nassem Wetter dauert es länger.
   dkette.kornArbeit[i]+=h*KetteHilfe(a.betrieb)*(i==0?1-.4f*Mathf.Clamp01(KetteWetter.x):1);
   // Nur ein Bild für die Ansicht, kein Berufsauftrag: der eine gemeinsame Arbeitsplatzvorgang bleibt für den Spieler frei.
   kornVorgang[i]=new Berufsvorgang{id=-100-i,akteur=a.id,rolle=i==0?"mueller":"baecker",aktion=rezept,werkzeug=a.werkzeug,phase=1,dauer=dauer*TalfaunaTal.TagLaenge/24,fortschritt=Mathf.Min(dkette.kornArbeit[i],dauer)*TalfaunaTal.TagLaenge/24,x=d.x[i+1],z=d.z[i+1]};
   if(dkette.kornArbeit[i]<dauer)continue;dkette.kornArbeit[i]=0;a.grund="";
   if(w.Produzieren(a.betrieb,rezept,1,a.id)){BerufLernen(a.id,a.beruf,1);if(w.Geld(a.betrieb)>=FachLohn*3)w.Uebertragen(a.betrieb,a.id,"",0,FachLohn);}
  }
 }

 // Fällt der Müller oder der Bäcker aus, übernimmt jemand aus dem Haushalt: halb so schnell, gegen Lohn.
 void KetteVertretung(int i,float h,bool nacht){
  var w=KBuch;string betrieb=i==0?Muehle:Baecker,rezept=i==0?"mahlen":"backen",roh=i==0?"getreide":"mehl",aus=i==0?"mehl":"brot",quelle=i==0?Hof:Muehle;int bedarf=i==0?3:2;if(nacht||w.Bestand(betrieb,aus)>=(i==0?8:5))return;
  int fehlt=bedarf-w.Frei(betrieb,roh);if(fehlt>0&&!w.Uebertragen(quelle,betrieb,roh,fehlt,0))return;if(!w.KannProduzieren(betrieb,rezept,1,KettenRegel.Haushalt))return;
  dkette.kornArbeit[i]+=h*.5f;if(dkette.kornArbeit[i]<KetteStunden(rezept,1))return;dkette.kornArbeit[i]=0;
  if(w.Produzieren(betrieb,rezept,1,KettenRegel.Haushalt)&&w.Geld(betrieb)>=FachLohn)w.Uebertragen(betrieb,KettenRegel.Haushalt,"",0,FachLohn);
  KetteMelde(i==0?"Der Müller fällt aus. Jemand aus dem Haushalt mahlt, aber langsamer.":"Der Bäcker fällt aus. Jemand aus dem Haushalt backt, aber langsamer.");
 }
 // Was aus der Grube geschöpft wird, läuft zum Becken und trübt es. Es klärt sich in etwa fünf Tagen.
 void KetteAbwasser(){dkette.grubenWasser=Mathf.Max(0,dkette.grubenWasser-.45f);dkette.truebung=Mathf.Min(1,dkette.truebung+.12f);if(dkette.truebung>.3f)KetteMelde("Das abgepumpte Grubenwasser trübt das Fischbecken.");}
 public static Vector4 KetteFernwetter(float z){Wetterlauf.Bei(z,out _,out float regen,out float kalt,out _);return new Vector4(regen,12+Weltzeit.Saisonwaerme(z)-2*regen-8*kalt,regen>1.2f?.8f:0,2+10*regen);}

 // ------------------------------------------------ Umlauf: Wer viel hat, gibt ab; wer wenig hat, verdient beim Dorfdienst
 // Einmal je Tag. Abgabe ein Drittel des Geldes über 130 an die Wache; sie bezahlt damit Dienststunden (Wege, Zäune, Wachgang)
 // von Leuten mit weniger als 90. Kein Geld entsteht, und die Stunden fehlen dem Helfer wirklich im eigenen Betrieb.
 void KetteUmlauf(){
  var w=KBuch;var konten=new List<string>(KettenRegel.Betriebe){Baecker,Muehle,Hof,KettenRegel.Haushalt,MuellerPerson,BaeckerPerson,"dorf.handwerker"};if(SchneiderDa)konten.Add(SchneiderRegel.Konto);
  foreach(var x in konten){int viel=w.Geld(x)-130;if(viel>=3&&w.Uebertragen(x,KettenRegel.Wache,"",0,viel/3))dkette.abgaben+=viel/3;}
  KetteArmentisch();
  // Zuerst kommt, wem das Geld für den nächsten Einkauf fehlt. Sonst bliebe ein Betrieb knapp unter dem Preis seines Rohstoffs für immer stehen.
  bool Knapp(string x)=>w.Geld(x)<KetteBetriebsmittel(x);
  konten.Sort((a,b)=>{bool ka=Knapp(a),kb=Knapp(b);if(ka!=kb)return ka?-1:1;int c=w.Geld(a).CompareTo(w.Geld(b));return c!=0?c:string.CompareOrdinal(a,b);});
  foreach(var x in konten){int kasse=w.Geld(KettenRegel.Wache)-20,fehlt=90-w.Geld(x);if(kasse<4)break;if(fehlt<=0||x==KettenRegel.Ackerhof)continue;int lohn=Mathf.Min(24,Mathf.Min(fehlt,kasse));if(w.Helfen(KettenRegel.Wache,x,Mathf.CeilToInt(lohn/12f),lohn))dkette.dienstlohn+=lohn;}
 }

 // Fisch verdirbt in drei Tagen. Hat der Bäcker gerade kein Geld, bringt der Fischer ihn trotzdem und lässt anschreiben, bis SchuldGrenze.
 // Sonst läge der Fang in der Fischerei, während das Dorf hungert. Der Bäcker zahlt jeden Tag ab, was er über 30 Münzen hat.
 const int SchuldGrenze=120;
 [System.NonSerialized] public int KetteVersuch; // nur Proben: 1 ohne Anschreiben, 2 ohne Schneider
 // Nicht mit einzelnen Fischen losschicken: Dann läuft er mehr als er fischt (177 statt 256 Fische im nassen Jahr, wirt-145).
 int KetteAnschreiben(int preis)=>(KetteVersuch&1)!=0?0:Mathf.Max(0,SchuldGrenze-dkette.fischSchuld)/Mathf.Max(1,preis);
 int KetteAufBorg(string traeger,string verkaeufer,int n,int preis){
  n=Mathf.Min(n,KetteAnschreiben(preis));if(n<=0||!KBuch.Uebergabe(traeger,verkaeufer,Baecker,"fisch",n,0))return 0;
  if(dkette.fischSchuld==0)KetteMelde("Der Bäcker hat gerade kein Geld. Der Fischer lässt anschreiben.");dkette.fischSchuld+=n*preis;return n;
 }
 void KetteSchuldTilgen(){
  var w=KBuch;int n=Mathf.Min(dkette.fischSchuld,w.Geld(Baecker)-KetteLohnrest(Baecker)-30);if(n<=0||!w.Uebertragen(Baecker,KettenRegel.Fischerei,"",0,n))return;
  dkette.fischSchuld-=n;if(dkette.fischSchuld==0)KetteMelde("Der Bäcker hat seine Schulden beim Fischer bezahlt.");
 }

 // Abends hängt der Bäcker den Fisch in den Rauch, der sonst über Nacht verdirbt. Das kostet Holz und Arbeitszeit wie beim Backen; zwei Holz bleiben für das Brot.
 const int RauchVorrat=24;
 int KetteRauchPlatz=>Mathf.Clamp(RauchVorrat-KBuch.Bestand(Baecker,"raeucherfisch"),0,12); // so viel mehr Fisch nimmt der Bäcker ab, solange Platz im Rauch ist
 void KetteRaeuchern(){
  var w=KBuch;if(w.Takt%Ortswirtschaft.StundenTag!=20)return;var b=WirtschaftFach(BaeckerPerson);string wer=b!=null&&b.hp>0&&!b.freigegeben?b.id:KettenRegel.Haushalt;
  int mal=Mathf.Min((w.Alt(Baecker,"fisch",2)+2)/3,Mathf.Min(w.Frei(Baecker,"holz")-2,(RauchVorrat-w.Bestand(Baecker,"raeucherfisch"))/3));
  while(mal>0&&!w.KannProduzieren(Baecker,"raeuchern",mal,wer))mal--;
  if(mal>0&&w.Produzieren(Baecker,"raeuchern",mal,wer)&&w.Bestand(Baecker,"raeucherfisch")==mal*3)KetteMelde("Im Backhaus hängt Fisch im Rauch. So hält er bis in den Winter.");
 }
 // Was die kleinsten Lieferungen an diesen Betrieb zusammen kosten.
 int KetteBetriebsmittel(string konto){
  if(konto==Baecker||konto==Muehle)return 0; // für sie legt das Dorf beim Einkauf zusammen
  int n=0;foreach(var f in KettenRegel.Fuhren)if(f.an==konto)n+=f.min*KBuch.Werkpreis(f.ware);return n;
 }
 // Wer sein Essen nicht bezahlen kann, bekommt den fehlenden Betrag aus der Dorfkasse, sonst vom Bäcker, der an allen verdient.
 void KetteArmentisch(){
  var w=KBuch;foreach(var a in dkette.leute){
   if(KetteFehlt(a.platz)||a.platz==KettenRegel.Schmiede&&Schmied==null)continue;bool hat=false;foreach(var e in KetteSpeisen)hat|=w.Bestand(a.id,e)>0;
   int preis=Mathf.Min(w.Preis(0,"fisch"),w.Preis(0,"brot"))+3; // bis zum Einkauf kann der Preis noch steigen
   int fehlt=preis-w.Geld(a.id)-w.Geld(a.betrieb);if(hat||fehlt<=0)continue;
   foreach(var q in new[]{KettenRegel.Wache,Baecker})if(w.Geld(q)>=fehlt&&w.Uebertragen(q,a.id,"",0,fehlt)){dkette.armentisch+=fehlt;break;}
  }
 }

 // ------------------------------------------------ Umwelt: einmal je Buchstunde, aus Buchzeit und Ort berechnet, also nach dem Laden gleich
 static float KetteLos(int takt,int salz){uint x=(uint)(takt*374761393+salz*668265263);x=(x^(x>>13))*1274126177u;return ((x^(x>>16))&0xffffff)/16777216f;}
 void KetteNatur(Vector4 wetter){
  var w=KBuch;
  if(KetteOhne){ // Ohne Szene trocknet und nässt der Boden nach derselben Uhr: Regen füllt ihn, Wärme trocknet ihn aus.
   if(dkette.naturTakt!=w.Takt){int st=dkette.naturTakt<0?1:Mathf.Clamp(w.Takt-dkette.naturTakt,1,24);dkette.naturTakt=w.Takt;dkette.boden=Mathf.Clamp01(dkette.boden+st*(wetter.x>.05f?.07f*wetter.x:-.004f*Mathf.Clamp(wetter.y/14f,.2f,2)));}
   int nass=Mathf.RoundToInt(dkette.boden*100);bool frost=wetter.y<0;var o=w.OrtDaten(0);if(o.Naesse!=nass||o.Frost!=frost)w.Wetter(0,o.Wasser,nass,frost);}
  if(dkette.naturTag<w.Tag){int tage=dkette.naturTag<0?0:Mathf.Min(48,w.Tag-dkette.naturTag);dkette.naturTag=w.Tag;
   for(int i=0;i<tage;i++){int f=dkette.fische;dkette.fische=Mathf.Min(KettenRegel.FischMax,f+Mathf.RoundToInt(.22f*(1-.8f*dkette.truebung)*f*(1-f/(float)KettenRegel.FischMax)));
    if(w.Frei(Baecker,"fisch")>2)w.Kaufen(KettenRegel.Haushalt,Baecker,"fisch",1);w.Verbrauchen(KettenRegel.Haushalt,"fisch",1);}
   if(tage>0){KetteSchuldTilgen();KetteUmlauf();KetteFachkraefte();KetteLehrtag();KetteLederUndHonig();FischNachwuchs();}
   // Der Haushalt hilft auf dem Acker und verdient dort sein Brotgeld.
   if(!KetteFehlt(5)&&(KetteSaatzeit()||KetteReif())&&w.Geld(KettenRegel.Ackerhof)>=30)w.Helfen(KettenRegel.Ackerhof,KettenRegel.Haushalt,8,14);}
  if(dkette.unglueckTakt==w.Takt)return;dkette.unglueckTakt=w.Takt;KetteAuftragTakt();KetteUeberstunden();KetteBienen(wetter);KetteGeraeteWetter(wetter);KetteMausTakt(wetter);KetteRaeuchern();dkette.truebung=Mathf.Max(0,dkette.truebung-.008f);
  if((wetter.w>13||wetter.z>.75f)&&KetteLos(w.Takt,3)<.14f){
   int n=dkette.baeume.Count,ab=(int)(KetteLos(w.Takt,5)*n);for(int i=0;i<n;i++){var b=dkette.baeume[(ab+i)%n];if(b.gefaellt!=0||b.geworfen||(b.P-p.ort).sqrMagnitude<25)continue;
    if(KetteSzene&&!BaumFaellt(b.P,b.hoehe,2*Mathf.PI*KetteLos(w.Takt,7),"sturm"))break;b.geworfen=true;KetteMelde("Der Sturm hat am Schlag einen Baum geworfen. Das Holz muss erst geräumt werden.");break;}}
  if(dkette.meilerDauer>0&&dkette.meiler<dkette.meilerDauer&&wetter.w>9&&wetter.x<.05f&&dkette.meilerHolz>4&&KetteLos(w.Takt,11)<.06f&&w.Verlieren(KettenRegel.Koehlerei,"holz",4,"Der Meiler ist durchgebrannt.")==4){
   dkette.meilerHolz-=4;dkette.meilerDauer=Mathf.Max(dkette.meiler,KetteStunden("holzkohle",dkette.meilerHolz/4));KetteMelde("Trockener Wind hat den Meiler durchbrennen lassen. 4 Holz sind verloren.");}
 }
 bool KetteReif(){foreach(int id in dkette.acker){var f=KBuch.Feld(id);if(f!=null&&f.Zustand==0&&KBuch.Tag-f.Tag>=Ortswirtschaft.ReifeTage)return true;}return false;}
 void KetteSturmholzWeg(KettenBaum b){if(!b.geworfen)return;b.geworfen=false;if(s.baumbrueche!=null)foreach(var x in s.baumbrueche)if(x!=null&&x.gebiet==g.id&&!x.zerlegt&&(x.ort-b.P).sqrMagnitude<.05f){x.zerlegt=true;x.sperrt=false;g.suche?.Erneuern();}}

 // Warum ist diese Ware gerade teuer oder billig? Nur wirkliche Ursachen aus dem Zustand.
 public string KettePreisgrund(string ware){
  if(Dorfkette==null)return "";var w=KBuch;var wt=KetteWetter;
  switch(ware){
   case "getreide":case "mehl":case "brot":{int schaden=0,steht=0;foreach(int id in dkette.acker){var f=w.Feld(id);if(f!=null&&f.Zustand==0){steht++;schaden=Mathf.Max(schaden,f.Schaden);}}
    if(ware!="getreide"&&w.Akt(Muehle).Defekt)return "Die Mühle ist beschädigt.";if(ware=="brot"&&w.Frei(Baecker,"holz")<1)return "Dem Backhaus fehlt Holz.";if(schaden>=20)return "Das Wetter hat bis zu "+schaden+" % eines Streifens vernichtet.";string maus=MausPreisgrund(ware);if(maus!="")return maus;if(Weltzeit.Zeit(k.zeit)==Jahreszeit.Winter)return "Im Winter wächst nichts, das Dorf lebt vom Vorrat.";
    if(ware!="getreide"&&wt.x>.3f)return "Feuchtes Korn mahlt sich langsam.";return steht==0?"Kein Korn auf dem Acker.":"";}
   case "fisch":return KetteDefekt(GeraetBoot)?"Das Boot ist leck, es kommt kaum Fisch.":KetteDefekt(GeraetNetz)?"Das Netz ist gerissen, es kommt kaum Fisch.":wt.y<-2?"Eis auf dem Wasser, niemand fischt.":dkette.truebung>.3f?"Abgepumptes Grubenwasser trübt das Becken, die Fische bleiben klein.":dkette.fische<40?"Das Ufer ist fast leer gefischt.":"";
   case "eisenerz":return KetteDefekt(GeraetHaspel)?"Die Haspel der Grube ist gebrochen.":dkette.erz<=0?"Der Erzgang ist erschöpft.":dkette.grubenWasser>=.35f?"Die Erzgrube steht unter Wasser.":wt.y<-3?"Im Frost bricht der Hauer langsamer.":"";
   case "holz":{int g0=0,frei=0;foreach(var b in dkette.baeume){if(b.geworfen)g0++;if(b.gefaellt==0)frei++;}return frei==0?"Der Schlag ist abgeholzt.":g0>0?"Sturmholz liegt bereit und muss geräumt werden.":wt.x>.4f?"Im Regen kommt das Holz langsamer ins Dorf.":"";}
   case "holzkohle":return dkette.meilerDauer>0?wt.x>.4f?"Der Meiler schwelt im Regen langsamer.":"":w.Frei(KettenRegel.Koehlerei,"holz")<4?"Dem Köhler fehlt Holz.":wt.x>.7f?"Der Köhler wartet auf trockenes Wetter.":"";
   case "eisen":return KetteDefekt(GeraetBalg)?"Der Blasebalg am Schmelzofen ist gerissen.":w.Frei(KettenRegel.Huette,"holzkohle")<2?"Der Hütte fehlt Holzkohle.":w.Frei(KettenRegel.Huette,"eisenerz")<3?"Der Hütte fehlt Erz.":"";
   case "werkzeug":case "waffe":return w.Frei(KettenRegel.Schmiedehof,"eisen")<1?"Dem Schmied fehlt Eisen.":"";
   default:return KetteNeuPreisgrund(ware);
  }return "";
 }
 // Fernlauf: dieselbe Wirtschaft ohne Szene. Zeit und Wetter gibt der Aufrufer vor.
 public void KetteFernlauf(float dt,Vector4 wetter){bool vorher=KetteFern;KetteFern=true;KetteWetter=wetter;k.Vor(dt);KBuch.Voranschreiten(dt*(24f*3600f/TalfaunaTal.TagLaenge));KetteTick(dt);KetteFern=vorher;}
}
}
