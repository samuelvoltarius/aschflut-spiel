using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Inhalt des Vorspanns „Die Gerufenen“ (Doku/Geschichte/Handlungsbogen.md). Zwei Hälften:
// vor der Charaktererstellung Flutnacht und Erwachen, ohne die eigene Figur, danach Rückblick, Auftritt und Ruf.
// Fertige Vorlagen wählen Volk und Klasse vorher und sehen beide Hälften hintereinander, ebenso beim Wiederansehen.
public partial class Ablauf {
 bool VorspannVorhanden=>fahrt!=null&&!fahrt.probe&&fahrt.g.Bruch&&!weltprobeTemporaer&&Herkunft.ArtGewaehlt(fahrt.s.art)&&fahrt.s.herkunft>=0;
 bool VorspannMoeglich=>VorspannVorhanden&&fahrt.k.gefahr<=0&&fahrt.p.hp>0&&!fahrt.Reitet&&!fahrt.FischSpielerImBoot&&!fahrt.Wasser.Schwimmt&&!fahrt.Sprung.InLuft;
 // Im Probenbetrieb nur mit eigenem Schalter, damit andere Proben sofort in der Welt oder der Erstellung stehen.
 static bool VorspannErlaubt=>!Test||Flag("--vorspannprobe");
 // Neue Reise mit fertiger Vorlage
 void VorspannZurReise(){if(VorspannMoeglich&&VorspannErlaubt)SzeneBeginnen(Vorspann());}
 // Neue eigene Figur: davor in der schon geladenen Bühnenwelt, danach in der echten Reise. Ohne Szene geht es sofort weiter.
 void VorspannVorErstellung(Action danach){
   if(!VorspannErlaubt||fahrt==null||!fahrt.g.Bruch){danach();return;}
   var s=new Szene{id="vorspann",name="Vorspann"};SzenenFlutnacht(s);SzeneBeginnen(s,danach);if(szene==null)danach();
 }
 void VorspannNachErstellung(Action danach){
   if(!VorspannMoeglich||!VorspannErlaubt){danach();return;}
   var s=new Szene{id="vorspann",name="Vorspann"};SzenenErinnerung(s);SzeneBeginnen(s,danach);if(szene==null)danach();
 }
 void VorspannAnsehen(){
   if(!VorspannMoeglich){Melde("Der Vorspann läuft nur in Ruhe und mit festem Boden unter den Füßen.");return;}
   SzeneBeginnen(Vorspann());
 }
 Szene Vorspann(){var s=new Szene{id="vorspann",name="Vorspann"};SzenenFlutnacht(s);SzenenErinnerung(s);return s;}
 Rahmenlage Punktlage(Vector2 ort,Vector2 nach,float hoehe=0)=>new Rahmenlage(fahrt.g.Szene(ort,hoehe),Quaternion.Euler(0,180-Fahrt.Winkel(nach-ort)*Rad2Deg,0));
 Vector3 Figurpunkt(float hoehe)=>held.ort.TransformPoint(new Vector3(0,hoehe*ErHoehe,0));
 Vector3 Kopfpunkt()=>held.form?.Punkt(held.rig.Kopf)??held.rig.Kopf;
 // Rahmen am Kopf der eigenen Figur, aber mit ruhiger Körperrichtung: Die Kamera wackelt nicht mit.
 Rahmenlage Kopflage()=>new Rahmenlage(Figurpunkt(1.62f),Quaternion.Euler(0,held.ort.eulerAngles.y,0));
 Vector3 Gastkopfpunkt(Gestalt g)=>g.kopf!=null?g.kopf.hof.figur.TransformPoint(new Vector3(0,1.62f,0)):g.ort.position+Vector3.up*1.7f;
 Rahmenlage Gastlage(Gestalt g){var v=-g.ort.forward;return new Rahmenlage(Gastkopfpunkt(g),Quaternion.LookRotation(new Vector3(v.x,0,v.z)));}
 // Uferstelle am Teich mit freiem, flachem Zugang. dir zeigt vom Wasser weg.
 Vector2 Uferplatz(Vector2 mitte,Vector2 meide,out Vector2 dir){
   var g=fahrt.g;dir=Vector2.up;var best=mitte;float wert=1e9f;
   for(int a=0;a<36;a++){
     var d=Fahrt.Richtung(a*PI/18);float r=1;while(r<26&&Wasserreise.Tiefe(g,mitte+d*r)>.02f)r+=.25f;if(r>=26||r<3)continue;
     var s=mitte+d*r;if((s-meide).sqrMagnitude<110)continue;float h=g.Hoehe(s),summe=0;
     for(float x=1;x<13;x+=1)for(int seite=-1;seite<2;seite++){var q=s+d*x+new Vector2(d.y,-d.x)*(seite*1.5f);summe+=Abs(g.Hoehe(q)-h)*.7f+(g.Frei(q,.4f,true)?0:x<9?3:1);}
     if(summe<wert){wert=summe;best=s;dir=d;}
   }
   return best;
 }
 Wache Szenentier(int k,Vector2 ort,float winkel){
   var d=fahrt.g.monsters[k];return new Wache{id=-1,k=k,name=d.name,r=d.radius,hoch=d.top,farbe=d.c,hp=1,max=1,ort=ort,heim=ort,winkel=winkel,tempo=d.speed};
 }
 static Vector2 Karte(Vector3 p)=>new Vector2(p.x,-p.z);
 // Erste Hälfte, für alle gleich: Die eigene Figur ist nie zu sehen, weil sie noch nicht feststeht.
 void SzenenFlutnacht(Szene s){
   var g=fahrt.g;var fern=new Vector2(106,135);var mitte=new Vector2(0,-54);var schmiede=g.zones[0].P;var glocke=g.shrines[7].P;
   s.teil="Flutnacht";
   var e=s.Neu("tal",8);e.buehne=fern;e.ohneFigur=true;e.anker=()=>Punktlage(fern,mitte,17);
   e.von=new Kamerastand(new Vector3(-5,1.5f,-4),new Vector3(-3,-4.2f,40),46);e.bis=new Kamerastand(new Vector3(4,-2,6),new Vector3(3,-6f,56),42);
   e.lichtVon=.655f;e.lichtBis=.67f;e.blendeEin=3;e.wolken=.25f;e.belichtungVon=e.belichtungBis=1.35f;e.dauer=5;
   e.Ton(1.2f,"effekt","dark",.7f,.6f).Text(2f,2.8f,"Sie kommt nachts.");

   // Dicht über dem Wasser, das die Straße zum Dorf heraufkommt
   var strasse=new Vector2(1.5f,43);float grund=g.Hoehe(strasse);
   e=s.Neu("flut",7);e.buehne=strasse;e.ohneFigur=true;e.leer=true;e.ueberblenden=1.4f;e.anker=()=>new Rahmenlage(new Vector3(strasse.x,grund,-strasse.y),Quaternion.Euler(0,180-Fahrt.Winkel(schmiede-strasse)*Rad2Deg,0));
   e.von=new Kamerastand(new Vector3(.9f,.7f,.9f),new Vector3(-.1f,.35f,9),42,.08f);e.bis=new Kamerastand(new Vector3(.4f,.95f,2.6f),new Vector3(-.3f,.45f,11),42,.08f);
   e.lichtVon=.665f;e.lichtBis=.67f;e.wolken=.25f;e.belichtungVon=e.belichtungBis=1.35f;e.flutVon=grund+.12f;e.flutBis=grund+.34f;e.asche=.75f;
   e.Text(.8f,5.4f,"Schwarzes Wasser, und obenauf treibt die Asche.");

   float dorf=g.Hoehe(schmiede);var davor=new Vector2(1.5f,38);
   e=s.Neu("dorf",9.5f);e.buehne=schmiede;e.ohneFigur=true;e.ueberblenden=1.4f;e.anker=()=>new Rahmenlage(new Vector3(davor.x,dorf,-davor.y),Quaternion.Euler(0,180-Fahrt.Winkel(schmiede-davor)*Rad2Deg,0));
   e.von=new Kamerastand(new Vector3(-.5f,1.9f,2.4f),new Vector3(0,1.3f,14),46);e.bis=new Kamerastand(new Vector3(.5f,1.45f,4.6f),new Vector3(-.3f,1.35f,16),44);
   e.lichtVon=.67f;e.lichtBis=.68f;e.wolken=.25f;e.belichtungVon=1.3f;e.belichtungBis=1.15f;e.flutVon=dorf-.15f;e.flutBis=dorf+.75f;e.ortslichtBis=.75f;e.leer=true;
   for(int i=0;i<3;i++){float q=new[]{-1.9f,1.3f,.2f}[i];var ab=new Vector2(davor.x+q,davor.y+7.5f+i*1.7f);e.statisten.Add(new Statist{von=ab,nach=ab+(schmiede-davor).normalized*17+new Vector2(q*1.6f,0),tempo=1.45f+i*.12f,pose="idle",tracht=new[]{0,5,2}[i],versatz=i*1.9f});}
   e.Text(1f,7.6f,"Sie nimmt Häuser, Tiere und Menschen. Und danach fragt niemand mehr nach ihnen.");

   e=s.Neu("glocke",8.5f);e.buehne=glocke+(schmiede-glocke).normalized*3;e.ohneFigur=true;e.anker=()=>Punktlage(glocke,schmiede);
   e.von=new Kamerastand(new Vector3(1.5f,1.0f,2.5f),new Vector3(0,1.45f,0),34,.45f);e.bis=new Kamerastand(new Vector3(.55f,1.15f,2.3f),new Vector3(0,1.5f,0),32,.55f);
   e.lichtVon=.70f;e.lichtBis=.72f;e.ueberblenden=1.4f;e.belichtungVon=e.belichtungBis=1.15f;e.flutVon=dorf+.3f;e.flutBis=dorf+.42f;e.ortslichtVon=e.ortslichtBis=.7f;e.leer=true;
   e.Ton(.9f,"bruch","Glocke",.9f,.82f).Text(1.3f,6.8f,"Nur die Glocken vergessen nicht. Wen eine beim Namen ruft, den gibt das Wasser zurück.");

   e=s.Neu("titel",5f);e.buehne=fern;e.ohneFigur=true;e.anker=()=>Punktlage(fern,mitte,17);e.ueberblenden=1.4f;
   e.von=new Kamerastand(new Vector3(4,-1,6),new Vector3(-6,-3,60),46);e.bis=new Kamerastand(new Vector3(2,2.2f,2),new Vector3(-9,1.5f,60),48);
   e.lichtVon=.985f;e.lichtBis=1.03f;e.flutVon=3.4f;e.flutBis=2.6f;e.titel="ASCHFLUT";e.untertitelTitel="Die Gerufenen";e.titelAb=.5f;e.blendeAus=.7f;e.Ton(.4f,"bruch","Glocke",.7f,1);

   // Erwachen: Blick aus den eigenen Augen, liegend, dann sitzend. Andere Gerufene kommen aus dem Wasser.
   s.teil="Erwachen";var ufer=Ufer(out var land);var quer=new Vector2(land.y,-land.x);var liegt=ufer+land*3.4f;
   e=s.Neu("erwachen",13);e.buehne=liegt;e.ohneFigur=true;e.anker=()=>Punktlage(liegt,liegt-land);e.blendeEin=3.2f;e.blendeAus=1.4f;
   e.von=new Kamerastand(new Vector3(0,.32f,0),new Vector3(-.5f,.75f,6),44,.5f);e.bis=new Kamerastand(new Vector3(0,1.05f,.2f),new Vector3(.3f,.95f,8),46,.08f);e.rollVon=34;
   e.lichtVon=.0f;e.lichtBis=.035f;e.wolken=.2f;e.belichtungVon=1.35f;e.belichtungBis=1.2f;e.flutVon=Wasserreise.Pegel+.10f;e.flutBis=Wasserreise.Pegel+.03f;
   Gerufene(e,ufer,land,quer);
   e.Ton(1.2f,"effekt","drop",.6f,.7f).Text(2.6f,3.5f,"Kaltes Wasser. Fremde Stimmen.").Text(6.2f,2.95f,"Du lebst. Andere auch.").Text(9.2f,2.9f,"Aber wer bist du?");
 }
 Vector2 Ufer(out Vector2 land){var teich=new Vector2(76,64);var steg=Uferplatz(teich,new Vector2(999,999),out _);return Uferplatz(teich,steg,out land);}
 // Vier andere Gerufene waten ans Ufer und bleiben dort stehen.
 void Gerufene(Einstellung e,Vector2 ufer,Vector2 land,Vector2 quer){
   int[] tracht={4,0,5,2};float[] seite={-1.7f,.9f,4.6f,-3.4f},weit={-4.2f,-5.4f,-3.6f,-6.2f};
   for(int i=0;i<4;i++)e.statisten.Add(new Statist{von=ufer+land*weit[i]+quer*seite[i],nach=ufer+land*(-.2f-i%2*.9f)+quer*(seite[i]*.9f),tempo=.42f+.05f*i,pose="idle",tracht=tracht[i],versatz=i*1.7f});
 }
 // Zweite Hälfte: wer die Figur war, was sie in der Flutnacht tat, und der Ruf.
 void SzenenErinnerung(Szene s){
   var f=fahrt;var g=f.g;float jetzt=Weltzeit.Lichtphase(f.k.zeit);
   s.teil="Rückblick";SzenenRueckblick(s,f.s.art,f.s.herkunft);
   s.teil="Auftritt";SzenenAuftritt(s,f.s.stil,f.AktiveKampfklasse);

   s.teil="Der Ruf";var ufer=Ufer(out var land);var quer=new Vector2(land.y,-land.x);var platz=ufer+land*2.6f;
   var e=s.Neu("ruf",9.4f);e.buehne=platz;e.winkel=Fahrt.Winkel(land);e.clip="ruhe";e.waffe=3;e.anker=Kopflage;e.blendeEin=1.6f;
   e.von=new Kamerastand(new Vector3(-.62f,-.02f,1.35f),new Vector3(0,-.01f,0),30,.4f);e.bis=new Kamerastand(new Vector3(-.40f,.02f,1.0f),new Vector3(0,.01f,0),27,.55f);
   e.schaerfe=()=>Kopfpunkt()+held.ort.forward*.08f;e.lichtVon=.02f;e.lichtBis=.05f;e.belichtungVon=e.belichtungBis=1.15f;e.nickVon=12;e.nickBis=0;e.gesteAb=1.6f;e.gesteDauer=1.3f;
   e.flutVon=Wasserreise.Pegel+.06f;e.flutBis=Wasserreise.Pegel;Gerufene(e,ufer,land,quer);
   var nach=Vorspanndaten.Ruf(f.s.art,f.s.herkunft);
   e.Ton(1.2f,"bruch","Glocke",1,.74f).Text(1.7f,2.9f,"„"+f.FigurenName+".“","Die Glocke").Text(5f,4.2f,nach);

   var hier=f.p.ort;float blick=f.p.winkel;
   e=s.Neu("aufstehen",6);e.buehne=hier;e.winkel=blick;e.zurReise=true;e.ueberblenden=1.4f;e.clip="sprung";e.clipVon=Lastpfad.An+.12f;e.clipTempo=.20f;e.clipBis=held.rig.Clip("sprung").Laenge-.02f;
   e.von=new Kamerastand(new Vector3(-2.3f,1.0f,1.0f),new Vector3(.1f,.72f,.15f),40,.15f);e.bis=e.von;e.lichtVon=e.lichtBis=jetzt;
   e.Text(.6f,4.2f,"Du stehst auf. Und du bist nicht allein.");
 }
 // Rückblick und Auftritt kommen aus Vorspanndaten.cs; ohne Eintrag entfällt der Teil.
 void SzenenRueckblick(Szene s,int volk,int herkunft){if(Vorspanndaten.Rueckblick.TryGetValue((volk,herkunft),out var b))Datenbilder(s,b);}
 void SzenenAuftritt(Szene s,int stil,int klasse){var b=Klassengeschichten.AuftrittFuer(stil,klasse);if(b!=null)Datenbilder(s,b);}
 void Datenbilder(Szene s,Vorspannbild[] bilder){
   var g=fahrt.g;
   foreach(var b in bilder){
     Vector2 Punkt(Vorspannort o){if(!o.ufer)return o.In(g);var u=Ufer(out var land);return u+land*o.punkt.x;}
     var ziel=Punkt(b.ort);var hin=(Punkt(b.hin)-ziel).normalized;var platz=g.Nahe(ziel+hin*b.vor,b.frei,true,ziel);float boden=g.Hoehe(platz);
     var e=s.Neu(b.name,b.dauer);e.buehne=platz;e.winkel=Fahrt.Winkel(b.blickHin?hin:ziel-platz)+b.drehung*Deg2Rad;
     e.clip=b.clip;e.clipVon=b.clipVon;e.clipTempo=b.clipTempo;e.clipBis=b.clipBis;if(b.waffe>=0)e.waffe=b.waffe;if(b.geht>0){e.gehtNach=platz+Fahrt.Richtung(e.winkel)*b.geht;e.tempo=b.tempo;}
     e.von=b.von;e.bis=b.bis;if(b.kopf){e.anker=Kopflage;e.schaerfe=()=>Kopfpunkt()+held.ort.forward*.08f;}else e.schaerfe=Kopfpunkt;
     e.lichtVon=b.licht.x;e.lichtBis=b.licht.y;e.belichtungVon=b.belichtung.x;e.belichtungBis=b.belichtung.y;e.ortslichtVon=b.ortslicht.x;e.ortslichtBis=b.ortslicht.y;
     e.nickVon=b.nick.x;e.nickBis=b.nick.y;e.gesteAb=b.geste.x;e.gesteDauer=b.geste.y;if(b.wolken>=0)e.wolken=b.wolken;if(b.regen>=0)e.regen=b.regen;
     if(!float.IsNaN(b.flut.x)){e.flutVon=boden+b.flut.x;e.flutBis=boden+b.flut.y*(b.flutMitFigur?ErHoehe:1);}
     e.leer=b.leer;e.ohneFigur=b.ohneFigur;e.blendeEin=b.blendeEin;e.blendeAus=b.blendeAus;
     var quer=new Vector2(hin.y,-hin.x);int[] tracht={4,0,5,2};
     for(int i=0;i<b.fliehende;i++){float q=(i%2==0?1.5f:-1.6f)+i*.12f;e.statisten.Add(new Statist{von=platz+hin*(2.4f-i*1.5f)+quer*q,nach=platz-hin*(14+i)+quer*(q*.6f),tempo=1.5f+i*.07f,pose="idle",tracht=tracht[i%4],versatz=i*1.3f});}
     // Leute, Tier und Lichter stehen im Rahmen der Figur: x rechts, y oben, z nach vorn
     var rahmen=new Rahmenlage(g.Szene(platz),Quaternion.Euler(0,180-e.winkel*Rad2Deg,0));if(b.ohneFigur)e.anker=()=>rahmen;
     Vector2 Dort(Vector2 p)=>Karte(rahmen.Welt(new Vector3(p.x,0,p.y)));
     for(int i=0;i<b.leute.Length;i++){var l=b.leute[i];e.statisten.Add(new Statist{von=Dort(l.von),nach=Dort(l.nach),tempo=l.tempo,pose=l.pose,tracht=tracht[i%4],versatz=i*1.7f});}
     if(b.tier>=0){var steht=Dort(b.tierOrt);float dreh=Fahrt.Winkel(Dort(b.tierBlick)-steht);int art=b.tier;var wild=Szenentier(art,steht,dreh);
       var lauf=(Dort(b.tierBlick)-steht).normalized*b.tierTempo;e.tier=t=>{if(b.tierTempo>0){wild.ort=steht+lauf*t;wild.bewegt=true;wild.schritt=1;wild.spur=t;}return wild;};}
     foreach(var l in b.lichter)e.lichter.Add(new Szenenlicht{von=rahmen.Welt(l.von),nach=rahmen.Welt(l.nach),amGriff=l.amGriff,bogen=l.bogen,ab=l.ab,dauer=l.dauer,ein=l.ein,aus=l.aus,farbe=l.farbe,gross=l.gross,kraft=l.kraft,weit=l.weit,schweif=l.schweif});
     foreach(var x in b.boote){e.lichter.Add(new Szenenlicht{boot=e.boote.Count,ein=.01f,farbe=0xff9a3c,gross=.30f,kraft=4,weit=5});e.boote.Add(new Szenenboot{von=Dort(x.von),nach=Dort(x.nach),ab=x.ab});}
     if(b.ton!=null){e.Ton(b.tonwerte.x,b.tonart,b.ton,b.tonwerte.y,b.tonwerte.z);foreach(float n in b.nachhall)e.Ton(n,b.tonart,b.ton,b.tonwerte.y,b.tonwerte.z);}
     for(int i=0;i<b.texte.Length;i++)e.Text(b.zeiten[i].x,b.zeiten[i].y,b.texte[i]);
   }
 }
}
}
