using System;using System.Collections.Generic;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {public partial class Ablauf {
 static readonly string[] NetzTitelFiguren={"Seraphine","Lyra","Aurelia","Falk","Jorin","Bram"};
 readonly HashSet<string> netzTitelUngewiss=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 Weltleitung netzTitelLeitung;Netzkonto.Eintrag[] netzTitelKonten=new Netzkonto.Eintrag[0];int netzTitelVolk,netzTitelWarm=-1,netzTitelTab,netzTitelFigur,netzTitelRolle,netzTitelWahl=-1,netzTitelSeite;
 string netzTitelGrund,netzTitelName="",netzTitelInfo="",netzTitelAktivName,netzTitelAktivForm,netzTitelAktivRolle;int netzTitelAktivPort,netzTitelAktivFigur;bool netzTitelTippt,netzTitelMerken=true,netzTitelNeu,netzTitelSpeicherFehler,netzTitelAbgelehnt;
 bool netzTitelSchau; // nur Bildprobe: Seite ohne Server zeigen
 bool NetzTitelFreigegeben()=>netzTitelSchau||Flag("--weltstart")&&int.TryParse(Arg("--weltport"),out int p)&&p>=1&&p<=65535;
 void NetzTitelOeffnen(){if(!NetzTitelFreigegeben())return;titelUntermenu=3;netzTitelTab=0;netzTitelTippt=false;netzTitelInfo="";NetzTitelKontenLaden();}
 void NetzTitelKontenLaden(){try{netzTitelKonten=Netzkonto.Liste(WeltkontoRoot,int.Parse(Arg("--weltport")));}catch{netzTitelKonten=new Netzkonto.Eintrag[0];netzTitelInfo="Gespeicherte Konten konnten nicht gelesen werden.";}netzTitelWahl=-1;netzTitelSeite=0;}
 void NetzTitelZeichen(string text){if(string.IsNullOrEmpty(text))return;foreach(char c in text){if(c=='\b'){if(netzTitelName.Length>0)netzTitelName=netzTitelName.Substring(0,netzTitelName.Length-1);}else if(c=='\n'||c=='\r')netzTitelTippt=false;else if(netzTitelName.Length<23&&(char.IsLetterOrDigit(c)||c=='-'||c==' '||c=='\''))netzTitelName+=c;}}
 bool NetzTitelNameGueltig(string name){
  if(string.IsNullOrEmpty(name)||name.Length<2||name.Length>23||!char.IsLetter(name[0]))return false;
  bool zeichen=false;
  foreach(char c in name){
   if(char.IsLetterOrDigit(c)){zeichen=false;continue;}
   if(zeichen||c!='-'&&c!=' '&&c!='\'')return false;
   zeichen=true;
  }
  return !zeichen;
 }
 bool NetzTitelStart(){
  if(!NetzTitelFreigegeben()||netzTitelLeitung!=null)return false;int port=int.Parse(Arg("--weltport"));string name,form,rolle,ticket="";int figur;
  if(netzTitelTab==0){name=netzTitelName;if(!NetzTitelNameGueltig(name)||netzTitelUngewiss.Contains(name)){netzTitelInfo="Bitte einen anderen gültigen Namen wählen oder ein gespeichertes Konto öffnen.";return false;}figur=Mathf.Clamp(netzTitelFigur,0,5);form=figur>=3?"m":"w";rolle=Netzklassen.Alle[Mathf.Clamp(netzTitelRolle,0,Netzklassen.Alle.Length-1)].Kennung;netzTitelNeu=true;}
  else{if(netzTitelWahl<0||netzTitelWahl>=netzTitelKonten.Length){netzTitelInfo="Bitte ein gespeichertes Konto auswählen.";return false;}var a=netzTitelKonten[netzTitelWahl];name=a.name;form=a.form;rolle=a.rolle;figur=a.figur;try{ticket=Netzkonto.Laden(WeltkontoRoot,port,name);if(string.IsNullOrEmpty(ticket))throw new InvalidOperationException();}catch{netzTitelInfo="Das ausgewählte Konto konnte nicht geschützt geöffnet werden.";return false;}netzTitelNeu=false;}
  netzTitelAktivName=name;netzTitelAktivForm=form;netzTitelAktivRolle=rolle;netzTitelAktivPort=port;netzTitelAktivFigur=figur;netzTitelSpeicherFehler=netzTitelAbgelehnt=false;netzTitelInfo="Verbindung wird aufgebaut …";netzTitelTippt=false;
  NameFrageEnde();netzTitelGrund=null;netzTitelLeitung=new Weltleitung();netzTitelLeitung.Meldung+=NetzTitelAntwort;netzTitelWarm=-1;netzTitelLeitung.Start(port,name,rolle,form,ticket,figur,netzTitelNeu?1+Mathf.Clamp(netzTitelVolk,0,2):0,netzTitelNeu?NetzTitelGestalt():null);ticket=null;return true;
 }
 void NetzTitelAbbrechen(bool ungewiss){netzTitelWarm=-1;netzTitelTippt=false;var l=netzTitelLeitung;if(l==null)return;if(ungewiss&&netzTitelNeu&&!string.IsNullOrEmpty(netzTitelAktivName))netzTitelUngewiss.Add(netzTitelAktivName);l.TicketWegwerfen();l.Meldung-=NetzTitelAntwort;l.Dispose();netzTitelLeitung=null;NetzZustandLoeschen();netzTitelSpeicherFehler=false;}
 void NetzTitelAntwort(string json){try{var a=JsonUtility.FromJson<NetzArt>(json);if(a!=null&&a.typ=="fehler"&&netzTitelLeitung!=null&&!netzTitelLeitung.Bereit){netzTitelAbgelehnt=true;netzTitelGrund=a.text;return;}NetzMeldung(json);}catch(ArgumentException){netzTitelAbgelehnt=true;}}
 void NetzTitelTick(){
  var l=netzTitelLeitung;if(l==null)return;l.Ticken();if(netzTitelNeu&&netzTitelAbgelehnt&&!string.IsNullOrEmpty(netzTitelGrund)){NetzTitelAbbrechen(false);netzTitelInfo=netzTitelGrund.Length>160?netzTitelGrund.Substring(0,160):netzTitelGrund;netzTitelTippt=true;return;} // klare Absage: zurück zum Namen, die Auswahl bleibt
  if(l.Fehler!=null||netzTitelAbgelehnt){string warum=l.Auskunft;NetzTitelAbbrechen(true);netzTitelInfo=warum.Length>160?warum.Substring(0,160):warum;return;}
  if(!l.Bereit){netzTitelInfo=l.Auskunft;netzTitelWarm=-1;return;} // Die Leitung versucht es selbst weiter
  if(netzTitelSpeicherFehler)return;
  if(netzTitelWarm>=0){if(Time.frameCount>netzTitelWarm)NetzTitelUebernehmen();return;}
  if(netzTitelNeu&&netzTitelMerken){try{Netzkonto.Sichern(WeltkontoRoot,netzTitelAktivPort,netzTitelAktivName,l.Ticket,netzTitelAktivForm,netzTitelAktivRolle,netzTitelAktivFigur);}catch{netzTitelSpeicherFehler=true;netzTitelInfo="Konto konnte nicht geschützt gespeichert werden. Erneut versuchen oder ausdrücklich ohne Speicherung fortfahren.";return;}}
  NetzEinstiegZeigen();
 }
 void NetzEinstiegZeigen(){netzTitelWarm=Time.frameCount;netzTitelSpeicherFehler=false;netzTitelInfo="Glockenbruch wird vorbereitet …";}
 void NetzTitelUebernehmen(){netzTitelWarm=-1;var l=netzTitelLeitung;if(l==null||!l.Bereit)return;l.Meldung-=NetzTitelAntwort;l.Meldung+=NetzMeldung;netzTitelLeitung=null;weltprobeName=netzTitelAktivName;weltprobePort=netzTitelAktivPort;weltprobeForm=netzTitelAktivForm;weltprobeRolle=netzTitelAktivRolle;weltprobeFigur=netzTitelAktivFigur;weltprobeTemporaer=true;weltprobeBewegt=false;weltprobeSendezeit=0;weltprobeLeitung=l;var f=new Fahrt(weltprobeFigur>=3?0:weltprobeFigur,0,2,NetzWeltsaat);f.k.gegner.Clear();f.NetzAuge=cam;f.NetzbildVorbereiten(true);Einschiffen(f);if(held!=null)held.ort.gameObject.SetActive(false);Melde("Gemeinsame Welt verbunden · F7 für das Menü.",5);}
 void NetzTitelSeite(){
  if(!NetzTitelFreigegeben()){NetzTitelAbbrechen(true);titelUntermenu=0;return;}
  NetzTitelTick();if(ort!=Ort.Titel)return;
  // Dicht gefüllte Seite: Große Schrift vergrößert zuerst alles, soweit es passt; über 130 % liefen die Zeilen ineinander.
  float schrift=u.textSkala;Fensterlupe(1256,795,1.3f);NetzTitelInhalt();u.Lupe(1,schrift);
 }
 void NetzTitelInhalt(){
  float b=1256,h=795,x=(u.w-b)*.5f,y=(u.h-h)*.5f,rechts=x+817;
  u.Motiv("vesper",0,0,u.w,u.h,.48f,.5f,1,0x6a5058);
  u.Verlauf(0,0,u.w,u.h,0x0b0709,.52f,.95f,true);
  u.Stern(x+20,y+28,17);u.Rubrik("Glockenbruch     /     Gemeinsame Welt",x+56,y+28);
  u.Wort("Privater Zugang",x,y+90,47,Elfen,4);
  if(netzTitelWarm<0&&(Gedrueckt(KeyCode.Escape)||u.Knopf("Zurück",x+b-136,y+9,136,42))){NameFrageEnde();NetzTitelAbbrechen(true);titelUntermenu=0;return;}
  if(netzTitelLeitung!=null){
   u.Tafel(x,y+143,b,470,.92f);
   var m=x+b*.5f;
   u.Stern(m,y+240,32,Gold);
   u.Wort(netzTitelAktivName,m,y+322,40,Elfen,4,1);
   u.Wort(netzTitelInfo,m,y+382,18,Text,0,1,0,1,b-80);
   if(netzTitelWarm>=0){u.Wort("Gelände, Bewohner und Ausrüstung werden geladen.",m,y+454,17,Grau,0,1);}
   else if(netzTitelSpeicherFehler){
    if(u.Knopf("Erneut sichern",m-223,y+454,170,45))netzTitelSpeicherFehler=false;
    if(u.Knopf("Ohne Speicherung fortfahren",m-36,y+454,277,45))NetzEinstiegZeigen();
   }else if(u.Knopf("Verbindung abbrechen",m-130,y+455,260,45)){NetzTitelAbbrechen(true);netzTitelInfo="Verbindung abgebrochen. Bitte Zugang erneut wählen.";}
   return;
  }
  if(u.Knopf("Neue Figur",x,y+143,218,43,netzTitelTab==0)){netzTitelTab=0;netzTitelTippt=false;netzTitelInfo="";}
  if(u.Knopf("Gespeicherte Figuren",x+230,y+143,231,43,netzTitelTab==1)){netzTitelTab=1;netzTitelTippt=false;netzTitelInfo="";NetzTitelKontenLaden();}
  if(netzTitelTab==0){
   if(netzTitelTippt&&!Test&&Application.isFocused)NetzTitelZeichen(Input.inputString);
   u.Rubrik("Erscheinung",x,y+237);
   for(int i=0;i<6;i++)if(ReiseKarte(i,Netzklassen.Alle[netzTitelRolle].Stil,x+i%3*262,y+265+i/3*164,246,150,i==netzTitelFigur,NetzTitelFiguren[i],"",true)){netzTitelFigur=i;netzTitelEigen=-1;netzTitelTippt=false;}
   if(u.Knopf(NetzTitelGestalt()==null?"Aussehen einer eigenen Figur nehmen":"Aussehen: "+NetzText(NetzTitelGestalt().name)+"   ·   nächste",x+330,y+218,440,34,NetzTitelGestalt()!=null,true,1,15)){NetzTitelEigenWeiter();netzTitelTippt=false;}
   u.Rubrik("Herkunft",x,y+606);
   for(int i=0;i<3;i++)if(u.Knopf(Herkunft.Namen[i],x+i*262,y+635,246,43,netzTitelVolk==i)){netzTitelVolk=i;netzTitelTippt=false;}
   u.Wort("Die Herkunft bleibt gespeichert. Im privaten Test haben alle Völker dieselben Grundwerte.",x,y+713,15,Text,0,0,0,1,758);
   u.Tafel(rechts-20,y+143,459,556,.94f);
   u.Rubrik("Dein Name",rechts,y+171);
   if(u.Knopf((netzTitelName==""?"Name eingeben":netzTitelName)+(netzTitelTippt?" _":""),rechts,y+188,418,45,netzTitelTippt,true,1,18))netzTitelTippt=!netzTitelTippt;
   var frage=netzTitelSchau?null:NameFragen(NetzTitelNameGueltig(netzTitelName)?netzTitelName:null);bool fragt=frage!=null&&frage.stand!=Namensfrage.Stand.Still;string sperre=netzTitelName==""?null:Eigenfigur.NameFehler(netzTitelName);
   u.Absatz(fragt?NameAuskunft(frage):sperre??"2 bis 23 Zeichen. Mit einem Buchstaben beginnen.",rechts,y+252,410,14,sperre!=null||fragt&&frage.stand==Namensfrage.Stand.Belegt?Rot:fragt&&frage.stand==Namensfrage.Stand.Frei?0x9fdc8a:Grau);
   u.Rubrik("Klasse",rechts,y+306);
   int klasse=NetzKlassenwahl(netzTitelRolle,rechts,y+322,418,250);if(klasse!=netzTitelRolle){netzTitelRolle=klasse;netzTitelTippt=false;}
   u.Grund(rechts,y+577,418,1,Linie,.56f);
   if(u.Knopf(netzTitelMerken?"Zugang hier speichern   ·   Ja":"Zugang hier speichern   ·   Nein",rechts,y+589,418,40,netzTitelMerken)){netzTitelMerken=!netzTitelMerken;netzTitelTippt=false;}
   u.Absatz(netzTitelMerken?"Der Zugang liegt geschützt in diesem Windows-Profil. Nur damit spielst du weiter.":"Ohne Speicherung kannst du diese Figur nach dem Verlassen nicht wieder öffnen.",rechts,y+647,410,14,netzTitelMerken?Grau:Rot);
   if(u.Knopf("Welt betreten",rechts-20,y+731,459,55,true,NetzTitelNameGueltig(netzTitelName)&&!netzTitelUngewiss.Contains(netzTitelName),4,23))NetzTitelStart();
  }else{
   u.Rubrik("Auf diesem Windows-Profil",x,y+243);
   if(netzTitelKonten.Length==0)u.Wort("Hier sind noch keine Figuren für diese Welt gespeichert.",x,y+312,18,Text);
   int anfang=netzTitelSeite*5;
   for(int j=0;j<5&&anfang+j<netzTitelKonten.Length;j++){
    int i=anfang+j;var a=netzTitelKonten[i];
    if(u.Knopf(NetzText(a.name)+"     ·     "+Netzklassen.Name(a.rolle)+"     ·     "+NetzTitelFiguren[a.figur],x,y+270+j*70,734,60,netzTitelWahl==i,true,1,18))netzTitelWahl=i;
   }
   if(u.Knopf("Vorherige",x,y+633,175,40,false,netzTitelSeite>0)){netzTitelSeite--;netzTitelWahl=-1;}
   if(u.Knopf("Weitere",x+190,y+633,175,40,false,(netzTitelSeite+1)*5<netzTitelKonten.Length)){netzTitelSeite++;netzTitelWahl=-1;}
   if(netzTitelWahl>=0&&netzTitelWahl<netzTitelKonten.Length){
    var a=netzTitelKonten[netzTitelWahl];
    ReiseKarte(a.figur,Netzklassen.Stil(a.rolle),rechts+38,y+145,342,538,true,NetzText(a.name),Netzklassen.Name(a.rolle));
   }
   if(u.Knopf("Mit dieser Figur weiterspielen",rechts-20,y+731,459,55,true,netzTitelWahl>=0,4,22))NetzTitelStart();
  }
  if(netzTitelInfo!="")u.Wort(netzTitelInfo,x,y+760,15,Gold,0,0,0,1,770);
 }
}}
