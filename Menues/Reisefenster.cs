using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 Fahrt rueckreise;
 string letzteSeite="";
 int ausgewaehlt=-1,verarbeiten=-1,ablage,fach=-1;
 float doppel;
 string antwort="";
 int seiteBuch;
 void FrischerStart(){
   klassenAnsicht=rollenMenue=taschenVerwaltung=HebenOffen=false;klassenWahl=talentSicht=rollenFertigProfil=-1;taschenMeldung=null;
   zuletztGedrueckt=-1;markiert=0;kampfKlick=false;zahlen.Clear();ruckKraft=0;zeiger=false;neuBis=0;
   ausgewaehlt=verarbeiten=-1;ablage=0;fach=-1;seiteBuch=0;antwort="";
   letzteSeite="";gestorben="";filter=Test?0:Clamp(PlayerPrefs.GetInt("Fundfilter",0),0,5);
   zielOrt=fahrt.p.ort+Fahrt.Richtung(fahrt.p.winkel)*5;
 }
 void Fenster(string name){
    if(fahrt==null||fahrt.p.hp<=0&&name!="tod")return;
    if(fahrt.probe&&(name=="karte"||name=="buch"||name=="gast"||name=="runen"||name=="flut"||name=="siedlung"||name=="gruppe")){Melde("In der Kampfprobe ist nur das Inventar verfügbar.");return;}
    if(fahrt.g.Bruch&&name=="buch")name="karte";
    if(name=="siedlung"){siedlungsMeldung="";siedlungsBauArt=0;}
    if(name=="sack"&&fenster=="schmiede")name="schmiede";
    if(name==fenster&&name!="tod")name="";
    letzteSeite=name=="optionen"||name=="wechsel"?fenster:"";
    if(fenster=="gast"||fenster=="buch"||fenster=="intro"||fenster=="kompass"||fenster=="ton")ton.Ruhe();
    if(name=="karte"){kartenWahl=null;kartenFokus=-1;auftragsAnsicht=dienstAnsicht=false;}
    if(kameraSeite){kameraSeite=false;kamWahl=0;Einstellen();}
    if(belSeite){belSeite=false;belFange=belMit=-1;belWahl=0;Einstellen();}
    if(lesbarkeitSeite){lesbarkeitSeite=false;Einstellen();}
    vorOrt=false;meldungBis=0;fenster=name;FeldEnde();
    if(name!="sack"&&name!="schmiede"){klassenAnsicht=ausbildungAnsicht=talentAnsicht=rollenMenue=taschenVerwaltung=HebenOffen=false;taschenMeldung=ausbildungMeldung=klassenMeldung=null;talentSicht=-1;}
    hilfe=false;versteckt=false;kampfKlick=false;antwort="";verarbeiten=-1;
    if(name=="buch"||name=="gast"||name=="intro"){seiteBuch=fahrt.e.verfolge<0?3:Clamp(fahrt.e.verfolge,0,3);Gastbeginn();}
    if(name=="ton"||name=="kompass")Ratselbeginn();
    if(name=="sack"||name=="schmiede"){
       if(fahrt.s.Finde(ausgewaehlt)==null)ausgewaehlt=fahrt.s.aktiv[0];
       zuletztGedrueckt=-1;drehFoto=0;zoomFoto=1;
    }
    if(name=="pause"||name=="sieg"||name=="tod"||name=="")Speichern();
    if(name!="tod")ton.Effekt("tap",.36f);
 }
 int zuletztGedrueckt=-1;
 void ZurueckZurReise(){
    if(rueckreise==null){ZumTitel();return;}
    var alt=rueckreise;rueckreise=null;
    AtelierSchluss();Einschiffen(alt);fenster="pause";
 }
 void ReiseAtelier(){
    if(!Speichern())return;
    meldungBis=0;StoffMerken();rueckreise=fahrt;
    int n=fahrt.s.hero;ReiseSchluss();ZumAtelier(n<2?1-n:n);
 }
 void Heimseite(){if(Speichern())Plan(ZumTitel);}
 void Fortfahren(){
    if(fenster=="tod"){
       if(fahrt.probe){fahrt.Duell();StartKamera(true);}else fahrt.Erwachen();
       FrischerStart();held.gewebe.Versetzen();funkeln.Leeren();
    }
    Fenster("");
 }
 void Zuruecktaste(){
    if(hilfe){hilfe=false;return;}
    if(standbild){FotoEnde();return;}
    if(vorOrt){vorOrt=false;return;}
    if(fenster=="tod")return;
    if(belSeite){TastenZurueck();return;}
    if(kameraSeite){KameraZurueck();return;}
    if(lesbarkeitSeite){LesbarkeitZurueck();return;}
    if(bildSeite){BildZurueck();return;}
    if(fenster=="befreien"){Fenster("pause");return;}
    if(fenster=="optionen"||fenster=="wechsel"){if(fenster=="optionen")Einstellen();var vor=letzteSeite;Fenster(vor);return;}
    Fenster(fenster==""?"pause":"");
 }
 partial void Eingaenge(float dt){
    if(BelegEingaenge())return;
    if(belSeite&&fenster=="optionen"){if(Gedrueckt(KeyCode.Escape))Zuruecktaste();return;}
    if(HilfeEingaenge())return;
    if(TierTippen())return;
    if(weltprobeTemporaer&&!WeltprobeAktiv){if(NetzFokus()&&Gedrueckt(KeyCode.Escape))ZumTitel();return;}
    if(WeltprobeAktiv){if(!NetzFokus()||ChatTaste())return;if(Gedrueckt(KeyCode.Tab)){netzRegister=4;if(fenster!="netz")Fenster("netz");}else if(Gedrueckt(KeyCode.Escape)){if(fenster=="netzkontext")Fenster("");else if(fenster==""||fenster=="netz")Fenster("netz");}else if(Gedrueckt(KeyCode.F7)){if(fenster=="netzkontext"){Fenster("netz");}else if(fenster==""||fenster=="netz")Fenster("netz");}return;}
    if(Gedrueckt(KeyCode.Escape)){Zuruecktaste();return;}
    if(hilfe)return;
    if(Liegetasten())return;
    if(fahrt.p.hp<=0){
       if(fenster!="tod")Fenster("tod");
       if(Gedrueckt(KeyCode.Return)||BelDruck(Bel.Rueckkehr))Fortfahren();
       return;
    }
    if(standbild){
       if(Gedrueckt(KeyCode.P))FotoEnde();
       return;
    }
    if(VorOrtTaste())return;
    if(fenster==""&&Gedrueckt(KeyCode.H))versteckt=!versteckt;
    if(fenster==""&&Gedrueckt(KeyCode.P)){FotoBeginn();return;}
    if(fenster==""&&BelDruck(Bel.Beutefilter)){
       filter=(filter+1)%6;if(!Test)PlayerPrefs.SetInt("Fundfilter",filter);
       Melde("Beutenamen   ·   "+filterNamen[filter]);
    }
    WetterTaste();
    if(fenster=="optionen"||fenster=="wechsel")return;
    // Ansichtstaste nur während der freien Reise und auf der Karte.
    // Andere Menüs und die Netzansicht behalten ihre eigene Bedienung.
    if(!u.benutzt&&!u.klick&&!fahrt.probe&&(fenster==""||fenster=="karte")&&Gedrueckt(KeyCode.JoystickButton6)){
       u.benutzt=true;Fenster("karte");return;
    }
    if(BelDruck(Bel.Inventar))Fenster("sack");
    if(BelDruck(Bel.Runen))Fenster("runen");
    if(BelDruck(Bel.Buch))Fenster("buch");
    if(BelDruck(Bel.Karte))Fenster("karte");
    if(BelDruck(Bel.Siedlung))Fenster("siedlung");
    if(fenster==""&&BelDruck(Bel.Gruppe)||fenster=="gruppe"&&BelDruck(Bel.Gruppe))Fenster("gruppe");
 }
 partial void Gastbeginn();
 partial void Ratselbeginn();
 partial void Inventarseite();
 partial void Runenseite();
 partial void Landkarte();
 partial void Buchseite();
 partial void Tonspiel();
 partial void Kompassspiel();
 partial void FotoBeginn();
 partial void FotoEnde();
 partial void Reisesicht(float dt);
 partial void Oberflaeche(float dt){Oberflaechenbild(dt);u.Lupe(1,textGroesse);}
 void Oberflaechenbild(float dt){
   if(BelegOberflaeche())return;
    if(hilfe){Spielhilfe();return;}
   if(standbild){Reisesicht(dt);return;}
   if(fenster==""){if(weltprobeTemporaer){if(WeltprobeAktiv)NetzHubHud();return;}if(!versteckt)Anzeigen();return;}
   u.Schutz(0,0,u.w,u.h);if(!taschenBlick&&fenster!="chat")u.Grund(0,0,u.w,u.h,0x07070c,.57f);
   switch(fenster){
    case "netz":NetzSeite();break;
    case "netzkontext":NetzKontextSeite();break;
    case "tickets":TicketSeite();break;
    case "leitung":LeitungSeite();break;
    case "webcode":WebcodeSeite();break;
    case "nachschmieden":NetzSchmiedeSeite();break;
    case "flicken":Flickseite();break;
    case "netzflicken":NetzFlickSeite();break;
    case "muehlenkunde":NetzMuehleSeite();break;
    case "netzaushang":NetzAushangSeite();break;case "netzgeschichte":NetzGeschichteSeite();break;
    case "gruppensuche":NetzSucheSeite();break;
    case "klassenweg":NetzWegeSeite();break;case "netztier":NetzTierSeite();break;
    case "freunde":NetzFreundeSeite();break;
    case "gilde":NetzGildeSeite();break;
    case "netzpost":NetzPostSeite();break;
    case "chat":ChatSeite();break;
    case "pause":PauseReise();break;
    case "befreien":BefreienSeite();break;
    case "tod":case "sieg":case "flut":case "wechsel":EndeReise();break;
    case "optionen":Konfiguration();break;
    case "sack":case "schmiede":Inventarseite();break;
    case "gruppe":Gruppenseite();break;
    case "muehle":Muehlenseite();break;
    case "markt":Marktseite();break;
    case "post":Postseite();break;
    case "reisender":ReisenderSeite();break;
    case "siedlung":Siedlungsfenster();break;
    case "tiere":Tierfenster();break;
    case "runen":Runenseite();break;
    case "karte":Landkarte();break;
    case "intro":case "buch":case "gast":Buchseite();break;
    case "ton":Tonspiel();break;
    case "kompass":Kompassspiel();break;
   }
 }
 // Große Schrift vergrößert zuerst das ganze Fenster, so weit es passt; nur der Rest geht in den Text allein.
 bool ohneLupe;
 // Bildschirmfüllende, dicht gepackte Fenster haben für mehr als das Anderthalbfache keinen Platz.
 const float DichtGrenze=1.5f;
 bool DichtesFenster=>ort==Ort.Reise&&(fenster=="sack"||fenster=="schmiede"||fenster=="runen"||fenster=="siedlung"||fenster=="karte"||fenster=="buch"||fenster=="gast"||fenster=="intro"||fenster=="ton"||fenster=="kompass"||fenster=="tickets"||fenster=="muehlenkunde"||fenster=="gruppensuche"||fenster=="klassenweg"||fenster=="netzaushang"||fenster=="netzgeschichte"||fenster=="netztier"||fenster=="freunde"||fenster=="gilde"||fenster=="netzpost"||fenster=="leitung"||fenster=="gruppe"||fenster=="muehle"||fenster=="chat"||fenster=="nachschmieden");
 void Fenstermass(float b,float h,bool mitte=true){
   if(!ohneLupe&&!lesbarkeitSeite)Fensterlupe(b,h,DichtesFenster?DichtGrenze:9);
   if(mitte&&ort==Ort.Reise)Meldungsstreifen(h);
 }
 // Unter jedem Fenster bleibt ein Streifen für Meldungen frei. Ist es dafür zu hoch, wird es samt Inhalt etwas kleiner und rückt nach oben; die Aufteilung bleibt.
 [System.NonSerialized] float fensterUnten,fensterKurz; // Unterkante des Fensters und abgezogene Höhe, beides im Grundmaß
 float MeldungsLupe=>Min(HudLupe,1.15f);
 float Meldungshoehe=>39*MeldungsLupe+12;
 void HoeheZurueck(){u.h+=fensterKurz/u.lupe;fensterKurz=0;}
 void Meldungsstreifen(float h){
   HoeheZurueck();float hoch=u.h*u.lupe,streifen=Meldungshoehe,k=(hoch-streifen-6)/(h*u.lupe);
   if(k<1)u.Lupe(u.lupe*k,u.textSkala);
   float rand=(hoch-h*u.lupe)*.5f;if(rand<streifen){fensterKurz=2*(streifen-rand);u.h-=fensterKurz/u.lupe;}
   fensterUnten=(u.h+h)*.5f*u.lupe;
 }
 void Fensterlupe(float b,float h,float grenze){
   float ziel=Min(u.lupe*u.textSkala,grenze);if(ziel<=1.001f)return;
   float bw=u.w*u.lupe,bh=u.h*u.lupe,z=Clamp(Min(bw/(b+24),bh/(h+24)),1,ziel);
   u.Lupe(z,ziel/z);
 }
 float Platte(string rubrik,string titel,float b,float h,out float y,bool zu=true){
   Fenstermass(b,h);float x=(u.w-b)/2;y=(u.h-h)/2;
   u.Tafel(x,y,b,h,.987f);
   float z=Clamp01(u.textSkala-1);
   u.Wort(rubrik.ToUpperInvariant(),x+34,y+33-7*z,12,Gold,1,0,2.3f,1,b-130);
   // Der Titel und der Kopfstreifen teilen sich die vorhandenen 105 Einheiten.
   u.Wort(titel,x+32,y+70+z,32,Elfen,3,0,.4f,1,b-130);
   u.Trenner(x+32,y+105,b-64);
   if(zu&&u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25))Zuruecktaste();
   return x;
 }
 void PauseReise(){
   var f=fahrt;bool duell=f.probe;
   float x=Platte(duell?"Kampfprobe":reiseNamen[f.g.id]+"   ·   "+f.Modus.name,"Pause",446,578,out var y);
   x+=33;y+=122;
   if(u.Knopf("Weiter",x,y,380,46,true))Fortfahren();
   if(u.Knopf(duell?"Duell neu starten":"Reise speichern",x,y+56,380,46)){
      if(duell){f.Duell();FrischerStart();StartKamera(true);held.gewebe.Versetzen();funkeln.Leeren();Fortfahren();}
      else Speichern(true);
   }
   if(f.g.Bruch){
      if(u.Knopf("Jagdkarte",x,y+112,380,46))Fenster("karte");
   }else if(f.g.Muehle){
      if(u.Knopf("Mühle verlassen",x,y+112,380,46,false,f.k.gefahr<=0))Fenster("muehle");
   }else if(u.Knopf(duell?"Kampfstil wechseln":"Gebiet wechseln",x,y+112,380,46,false,duell||f.k.gefahr<=0)){
      if(duell){f.Stil((f.s.stil+1)%4);Fortfahren();}
      else Fenster("wechsel");
   }
   if(u.Knopf("Figurenatelier",x,y+168,186,46))Plan(ReiseAtelier);
   if(u.Knopf("Hilfe und Tickets",x+194,y+168,186,46))TicketsOeffnen();
   if(u.Knopf("Klang und Darstellung",x,y+224,380,46))Fenster("optionen");
   if(u.Knopf("Steuerung   ·   F1",x,y+280,186,46))hilfe=true;PauseBefreien(x+194,y+280,186);
   if(u.Knopf("Zum Hauptmenü",x,y+336,380,46))Heimseite();
   u.Wort(duell?"Übung ohne Spielstand":f.k.gefahr>0?"Gebietswechsel erst nach dem Kampf":"Eigener Spielstand für "+f.FigurenName,x+190,y+418,14,Grau,0,1);
 }
 void Konfiguration(){
   if(lesbarkeitSeite){LesbarkeitPlatte(true);return;}
   if(belSeite){TastenPlatte(true);return;}
   if(u.textSkala>1.001f){GrosseOptionen(false);return;}
   if(kameraSeite){
      float k=Platte("Einstellungen","Kamera und Sicht",542,470,out var q);
      if(kameraSeite)Kamera(k+36,q+136,470,64);return;
   }
   if(bildSeite){
      float a=Platte("Einstellungen","Bild und Spielhilfen",542,548,out var b,entscheidung<=0);
      if(bildSeite)Darstellung(a+36,b+130,470);return;
   }
   float x=Platte("Einstellungen","Klang und Darstellung",542,607,out var y);
   x+=36;y+=136;
   ton.musik=u.Regler("musik","Musik",x,y,470,ton.musik*100,0,100," %")*.01f;
   ton.geraeusch=u.Regler("fx","Effekte",x,y+64,470,ton.geraeusch*100,0,100," %")*.01f;
   ton.stimme=u.Regler("stimme","Stimmen",x,y+128,228,ton.stimme*100,0,100," %")*.01f;ton.dorf=u.Regler("dorf","Dorfstimmen",x+242,y+128,228,ton.dorf*100,0,100," %")*.01f;
   if(u.Knopf(StrahlenText,x,y+196,228,39,strahlen,StrahlenWaehlbar))RTX();
   if(u.Knopf(Screen.fullScreen?"Zum Fenster":"Vollbild",x+242,y+196,228))Vollbild();
   if(u.Knopf(ton.stumm?"Ton einschalten":"Ton stummschalten",x,y+247,470))ton.stumm=!ton.stumm;
   if(u.Knopf("Bild und Spielhilfen",x,y+298,228))Bildliste();
   if(u.Knopf("Kamera und Sicht",x+242,y+298,228))KameraOeffnen();
   if(u.Knopf("Tastenbelegung",x,y+352,470))TastenOeffnen();
   if(u.Knopf("Zurück",x,y+406,470,42,true))Zuruecktaste();
 }
 void EndeReise(){
   var f=fahrt;var k=f.k;
   bool tot=fenster=="tod",wechsel=fenster=="wechsel",neu=fenster=="flut";
   string name=wechsel?"Gebiet wechseln":tot?"Die Glocke ruft dich zurück":neu?"Eine neue Flut":f.g.Muehle?"Das Mühlrad dreht sich wieder":f.g.Bruch?"Die Jagd ist beendet":f.g.Meer?"Der Leuchtturm erwacht":"Die letzte Glocke";
   float x=Platte(reiseNamen[f.g.id]+"    ·    "+f.FigurenName,name,601,454,out var y,!tot);
   x+=34;y+=137;
   if(wechsel){
     u.Absatz("Die Reise in jedem Gebiet bleibt erhalten. Du nimmst alle Funde und Runen mit.",x,y,510,17,Text);
     for(int i=0;i<2;i++){
       var ziel=i;
       if(u.Knopf(reiseNamen[i]+(i==f.g.id?"    ·    Hier":""),x,y+72+60*i,533,48,i!=f.g.id,i!=f.g.id&&f.k.gefahr<=0)){
          Plan(()=>{if(!Speichern())return;f.Reise(ziel);Einschiffen(f);});
       }
     }
     if(u.Knopf("Zurück",x,y+231,533,46))Zuruecktaste();
   }else if(tot){
     u.Wort("Besiegt durch "+gestorben,x,y,23,Rot,4);
     u.Absatz(f.probe?"Die Goldschere wartet am Zollkai auf deinen nächsten Versuch.":"Deine Ausrüstung und alle gesicherten Siegel bleiben erhalten. Noch lebende Gegner sammeln sich wieder. Wer gerufen ist, kehrt zurück. Es kostet nichts.",x,y+44,501,17,Text);
     if(u.Knopf(f.ErwachenText,x,y+162,533,46,true))Fortfahren();
     if(u.Knopf("Zum Hauptmenü",x,y+221,533,46))Heimseite();
   }else if(neu){
     u.Absatz("Eine stärkere Flut setzt das Gebiet zurück. Die Gegner kehren wieder, die Truhen füllen sich. Du behältst Stufe, Ausrüstung und Runen.",x,y,501,17,Text);
     if(k.beute.Count>0)u.Wort("Am Boden liegen noch "+k.beute.Count+" Fundstücke.",x,y+110,16,Gold,1);
     if(u.Knopf("Flut "+(k.flut+2)+" beginnen",x,y+162,533,46,true)&&f.Naechste()){
       Plan(()=>{StoffMerken();Einschiffen(f);});
     }
     if(u.Knopf("In dieser Flut bleiben",x,y+221,533,46))Fortfahren();
   }else{
     u.Absatz(f.g.Muehle?"Der Mühlwächter ist gefallen, das Wasser läuft ab. Die Truhe steht neben dem Mahlwerk. Der Rückweg ist frei.":f.g.Bruch?"Der Kronenhirsch ist gefallen. Nimm die Beute auf. Die Flutglocke in der Wacht lässt dich die Jagd wiederholen.":f.g.Meer?"Das Licht wandert über die Dächer der Stadt. Am Kai schlagen die Taue wieder gegen die Masten.":"Im Kreuzgang verstummen die Echos. Am Quellkelch rührt sich zum ersten Mal seit Jahren das Wasser.",x,y,515,20,Text,4);
     u.Wort("Flut "+(k.flut+1)+"    ·    "+TimeSpan.FromSeconds(k.zeit).ToString(@"hh\:mm\:ss")+"    ·    Stufe "+f.s.level,x,y+109,15,Gold,1);
     if(u.Knopf("Beute einsammeln",x,y+162,533,46,true))Fortfahren();
     if(f.g.Muehle){if(u.Knopf("Mühle verlassen",x,y+221,533,46,false,k.gefahr<=0))Fenster("muehle");}
     else if(f.g.Bruch){if(u.Knopf("Zum Hauptmenü",x,y+221,533,46))Heimseite();}
     else if(u.Knopf("Gebiet wechseln",x,y+221,533,46,false,k.gefahr<=0))Fenster("wechsel");
   }
 }
 static readonly string[] hilfeReiter={"Tastatur und Maus","Controller"};int hilfeSeite=-1;
 void Spielhilfe(){
    u.Grund(0,0,u.w,u.h,0x040411,.55f);u.Schutz(0,0,u.w,u.h);
    const float b=1080,h=834;float x=Platte("Reise und Kampf","Steuerung",b,h,out var y)+32;if(!hilfe){hilfeSeite=-1;return;}
    if(hilfeSeite<0)hilfeSeite=padAnzeige?1:0;
    hilfeSeite=u.Reiter(hilfeReiter,hilfeSeite,x,y+116,b-64,38,16);
    bool duell=fahrt.probe,bruch=fahrt.g.Bruch;string Ta(Bel q)=>TastenName(belTaste[(int)q]);
    string[] a={"W A S D",Ta(Bel.Langsam),"Linksklick","Umschalt","Rechtsklick","1  2  3  4",Ta(Bel.Ausweichen),Ta(Bel.Springen),Ta(Bel.Ansprechen),Ta(Bel.Kampfstil),Ta(Bel.Auswahl),Ta(Bel.Rubintrank)+"  "+Ta(Bel.Fokustrank)+"  "+Ta(Bel.Krafttrank),"Mitte","Y halten",
      Ta(Bel.Inventar),Ta(Bel.Runen),Ta(Bel.Buch),Ta(Bel.Karte),Ta(Bel.Siedlung),Ta(Bel.Rueckkehr),Ta(Bel.Beutefilter),"5 bis 8",Ta(Bel.Gruppe)+"  9  0","Mausrad / Pos1","V / X","P / H","Pfeile, Eingabe","Esc"};
    string[] t={"Laufen","Langsam gehen",Schulter?"Angreifen":"Laufen oder angreifen","Am Platz zielen","Zweiter Angriff","Zauber wirken","Ausweichen","Springen","Ansprechen oder nehmen","Kampfstil wechseln","Tafeln vor Ort bedienen","Rubin-, Fokus-, Krafttrank",Schulter?"Ziel fixieren oder lösen":"Kamera drehen","Tauchen, loslassen steigt auf",
      "Inventar","Runen verteilen",bruch?"Jagdziele auf der Karte":"Buch und Aufgaben",bruch?"Karte, dort "+Ta(Bel.Auftraege)+" = Aufträge":"Karte mit Wegwahl","Siedlung",duell?"Neues Duell":"Rückkehr zur Zuflucht","Beutenamen filtern","Rollenkünste","Gruppe, Ziel, zurückrufen","Zoom, Kamera zurücksetzen",duell?"Duellkamera":"Perspektive, Schulterseite","Foto, Anzeige aus","In Fenstern wählen, bestätigen","Pause oder zurück"};
    if(hilfeSeite==1){
      a=new[]{"Linker Stick","Rechter Stick",PN(PB.Angriff)+" / "+PN(PB.Zweitangriff),PadZauber(),PN(PB.Ausweichen),PN(PB.Springen),PN(PB.Ansprechen),PN(PB.Kampfstil),PN(PB.Auswahl),PN(PB.Rubintrank),PN(PB.Fokustrank)+" / "+PN(PB.Krafttrank),PN(PB.Zielfest),PN(PB.Perspektive)+" / "+PN(PB.Schulterseite),PN(PB.Tauchen),
        PN(PB.Inventar),PN(PB.Runen),PN(PB.Buch),PN(PB.Karte),PN(PB.Siedlung),PN(PB.Rueckkehr),PN(PB.Beutefilter),PN(PB.Umschalt)+" + Kreuz",PN(PB.Umschalt)+" + RB",PN(PB.Gruppe),"Menü","Stick, Kreuz","A","B","LB / RB","X"};
      t=new[]{"Laufen, leicht gedrückt langsam","Umsehen","Angriff, zweiter Angriff","Zauber 1 bis 4","Ausweichen","Springen","Ansprechen oder nehmen","Kampfstil wechseln","Tafeln vor Ort bedienen","Rubintrank","Fokus-, Krafttrank","Ziel fixieren oder lösen","Perspektive, Schulterseite","Tauchen, loslassen steigt auf",
        "Inventar","Runen verteilen",bruch?"Jagdziele auf der Karte":"Buch und Aufgaben","Karte","Siedlung",duell?"Neues Duell":"Rückkehr zur Zuflucht","Beutenamen filtern","Rollenkünste (Gruppe, Kampf)","Gefährten wählen (Gruppe)","Reisegruppe","Pause","In Fenstern: wählen","In Fenstern: bestätigen","In Fenstern: zurück","Orte und Listen blättern","Fund anlegen, Marke setzen"};
    }
    int halb=(a.Length+1)/2;float sp=(b-64)/2+6,zy=y+168;
    for(int i=0;i<a.Length;i++){
      float tx=x+i/halb*sp,ty=zy+i%halb*33;
      if(i%halb%2==0)u.Grund(tx-6,ty,sp-10,33,0x000000,.22f);
      float kb=0;foreach(var kappe in a[i].Split(new[]{"  "},StringSplitOptions.RemoveEmptyEntries))kb+=u.Kappe(kappe,tx+2+kb,ty+17,13)+5;kb-=5;
      float links=Max(158,kb+14);u.Wort(t[i],tx+links,ty+17,15,Text,0,0,0,1,sp-links-20);
    }
    u.Wort((bruch&&!duell?"F6 stellt das Wetter ein. ":"")+"Tasten änderst du in den Einstellungen.",x,y+h-156,14,Grau,0,0,0,1,b-64);
    EinweisungAuswahl(x,y+h-138,b-64);
    if(u.Knopf("Zurück",x+b-64-190,y+h-76,190,44,true))hilfe=false;
 }
 void Wasseranzeige(Fahrt f){
    if(f==null||f.Wasser==null||f.g==null||!f.g.Bruch||f.probe)return;
    var w=f.Wasser;
    if(!w.Schwimmt&&!w.UnterWasser&&!w.Warnung&&!w.AusstiegsHilfe)return;
    float x=u.w*.5f,y=u.h-158,anteil=Clamp01(w.LuftAnteil);
    int farbe=w.Erschoepft||w.Kritisch?Rot:w.Warnung?0xffb14a:Wasser;
    string text=w.Erschoepft?"Atemnot   ·   auftauchen":w.Warnung?"Luft wird knapp":"Luftvorrat";
    Saum(x-167,y-29,334,50,.82f);
    u.Grund(x-146,y+3,292,9,0x120e15);
    u.Verlauf(x-146,y+4,292*anteil,7,farbe,.92f,1);
    u.Rahmen(x-148,y+1,296,13,Linie,.78f);
    Beschriftung(text,x-146,y-13,14,farbe,1,0);
    Beschriftung(CeilToInt(w.Luftzeit)+" s",x+146,y-13,14,Elfen,1,2);
    if(w.AusstiegsHilfe&&w.AusstiegRichtung.sqrMagnitude>.0001f){
       Vector2 vor=Fahrt.Richtung(spielWinkel),rechts=new Vector2(vor.y,-vor.x);
       float quer=Vector2.Dot(w.AusstiegRichtung,rechts);
       string seite=quer>.35f?"rechts":quer<-.35f?"links":"geradeaus";
       Beschriftung("Ausstiegshilfe   ·   "+seite,x,y+18,13,Gold,1,1);
    }
 }
}
}
