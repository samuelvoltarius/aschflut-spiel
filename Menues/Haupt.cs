using UnityEngine;
using System;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 enum Ort { Titel, Atelier, Wahl, Reise, Erstellung }
 Ort ort;
 Druck u;
 Klang ton;
 bool versteckt,hilfe,still,langsam,bild;
 bool Einzel;
 float uiZeit;
 int startNr=1,titelUntermenu;
 int tiefe;
 float tempo=>langsam?.25f:1;
 bool Gedrueckt(KeyCode k)=>!FokusSperrt(k)&&((Test?k!=KeyCode.None&&k==testTaste:(!pad.da||k<KeyCode.JoystickButton0)&&Input.GetKeyDown(k))||PadTaste(k));
 [NonSerialized] public KeyCode[] testHalt; // im Prüfmodus gehaltene Tasten
 bool Halt(KeyCode k)=>Test?testHalt!=null&&Array.IndexOf(testHalt,k)>=0:Input.GetKey(k);
 bool Linksklick=>!Test&&Input.GetMouseButtonDown(0);
 bool Rechtsklick=>!Test&&Input.GetMouseButtonDown(1);
 string meldung;float meldungBis;
 Action danach;
 void Melde(string m,float dauer=2.76f){meldung=m;meldungBis=uiZeit+dauer;}
 void Plan(Action next){danach=next;ton.Effekt("tap",.44f);}
 void Vollbild(){Screen.fullScreenMode=Screen.fullScreen?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;}
 void RTX(){
   if(!StrahlenWaehlbar){Melde("Hardware-Raytracing ist auf diesem Gerät nicht verfügbar.");return;}
   if(!Spiegel.Moeglich){StrahlenMerken(!strahlenWunsch);Melde(strahlenWunsch?"Raytracing gilt ab dem nächsten Start des Spiels. Es braucht viel Grafikspeicher.":"Raytracing bleibt aus",5);return;}
   strahlen=!strahlen;spiegel?.Schalte(strahlen);StrahlenMerken(strahlen);
   Melde(strahlen?"Hardware-Raytracing an":"Hardware-Raytracing aus");
 }
 partial void AbenteuerFreigegeben(ref bool verfuegbar);
 bool abenteuer;
 void Bereit(){
  AbenteuerFreigegeben(ref abenteuer);
  u=new Druck();film.druck=u;AnzeigeStart();ton=new Klang();ton.stumm=Flag("--stumm");
  if(!Test){
   ton.musik=PlayerPrefs.GetFloat("Musik",ton.musik);
   ton.stimme=PlayerPrefs.GetFloat("Stimme",ton.stimme);
   ton.geraeusch=PlayerPrefs.GetFloat("Effekte",ton.geraeusch);ton.dorf=PlayerPrefs.GetFloat("Dorfstimmen",ton.dorf);
  }
  if(!Test&&!Flag("--stumm"))ton.stumm=PlayerPrefs.GetInt("Stumm",0)>0;
  StrahlenStart();
  if(Flag("--atelier")){
    int n=int.TryParse(Arg("--figur","0"),out var who)?who:0;
    ZumAtelier(n);
  }else if(!Test&&!abenteuer)ZumAtelier(1);else ZumTitel();
  StartwegMeldung();
 }
 void Einstellen(){
  if(Pruefstart||Startweg!=null||ton==null)return;
  AnzeigeSichern();
  if(!Flag("--stumm"))PlayerPrefs.SetInt("Stumm",ton.stumm?1:0);
  PlayerPrefs.SetFloat("Musik",ton.musik);PlayerPrefs.SetFloat("Stimme",ton.stimme);PlayerPrefs.SetFloat("Effekte",ton.geraeusch);PlayerPrefs.SetFloat("Dorfstimmen",ton.dorf);PlayerPrefs.Save();
 }
 void ZumTitel(){
  if(ort==Ort.Atelier)AtelierSchluss();
  if(ort==Ort.Reise||ort==Ort.Erstellung)ReiseSchluss();
  film.atelier=false;versteckt=hilfe=still=langsam=false;
  cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
  cam.fieldOfView=29;cam.nearClipPlane=.058f;cam.farClipPlane=125;
  ort=Ort.Titel;titelUntermenu=0;titelGelesen=false;meldung=null; // Hinweise aus der Welt gehören nicht auf Titel, Auswahl und Gestalter
  bildSeite=kameraSeite=belSeite=lesbarkeitSeite=false;belFange=belMit=-1;ton.Ruhe();ton.Wechsel(0);Einstellen();
 }
 bool bruchDemo;
 void Taufe(bool test=false,bool demo=false){
   bruchDemo=demo;
   ort=Ort.Wahl;hilfe=eigeneListe=false;uebung=test;profile=null;
 }
 bool uebung;
 partial void Wahl(float dt);
 partial void Reise(float dt);
 partial void ReiseSchluss();
 void Rahmen(float dt,int w,int h){
   uiZeit+=dt;u.Anfang(w,h,Test);fensterUnten=fensterKurz=0;LesbarkeitAnwenden();
   if(Test){u.mx=klickOrt.x;u.my=klickOrt.y;u.klick=pruefKlick;u.rechts=pruefRechts;}
   FokusLauf();
   if(!(ort==Ort.Titel&&titelUntermenu==3&&netzTitelTippt)&&!BelFangen&&!gestaltOffen&&!FeldAktiv&&ort!=Ort.Erstellung){
   if(ort!=Ort.Titel&&!bildSeite&&Gedrueckt(KeyCode.F1))hilfe=!hilfe;
   }
   if(ladeTat!=null)LadeLauf();
   else if(ort==Ort.Titel)Titel();
   else if(ort==Ort.Atelier)Werkstatt(dt);
   else if(ort==Ort.Wahl){
    // Die alten Auswahlseiten haben feste Zeilen; über 130 % liefen sie ineinander. Die Figurenliste wächst voll mit.
    float schrift=u.textSkala;if(!eigeneListe)u.textSkala=Min(schrift,1.3f);Wahl(dt);u.textSkala=schrift;
   }
   else if(ort==Ort.Erstellung)Erstellung(dt);
   else Reise(dt);
   Meldungsband();u.FokusZeichnen();
   bool gespraech=ort==Ort.Reise&&(fenster=="gast"||fenster=="buch"||fenster=="ton"||fenster=="kompass"||fenster=="intro"||fenster=="szene"&&!szenenPause);
   ton.Tick(dt,hilfe||szene!=null&&szenenPause||still&&!gespraech,tempo);Einzel=false;
   if(danach!=null){var act=danach;danach=null;act();}
 }
 void Titel(){
   float w=u.w,h=u.h,f=uiZeit,x=w*.071f,c=h*.444f;
   if(titelUntermenu==3){NetzTitelSeite();return;}
   u.Motiv("vesper",-8,-9,w+18,h+18,.65f,.4f);
   u.Verlauf(0,0,w*.594f,h,0x03070b,.77f,0);
   u.Verlauf(0,h-261,w,261,0x05080a,0,.87f,true);
   if(titelUntermenu==1&&!belSeite&&lesbarkeitSeite){
      if(Gedrueckt(KeyCode.Escape))LesbarkeitZurueck();else LesbarkeitPlatte(false);
      return;
   }
   if(titelUntermenu==1&&!belSeite&&u.textSkala>1.001f){GrosseOptionen(true);return;}
   if(!bewegungAus)for(int i=1;i<76;i++){
    float age=Repeat(f*(.055f+.04f*Sin(i*82.65f))+i*.77304f,1);
    float sx=w*(.435f+.13f*Sin(i*1.41f)+.067f*age+.016f*Sin(f*.817f+i));
    float sy=h*(.572f+.46f*Cos(i*94.173f)-.469f*age);
    float a=Sin(age*PI)*(.55f+.4f*Cos(i*26.12f+f*3));
    u.Strich(sx,sy,sx+2.7f*age,sy-3*age,0xff884e,a,1.58f);
   }
   if(!(titelUntermenu==1&&belSeite)){
   u.Stern(x+24,c-236,26);
   u.Grund(x+68,c-236,69,1,Gold,.52f);
   u.Rubrik(Spielertitel?"Zwischen Asche und Flut":"Das Kloster der Gezeiten",x+157,c-236,Gold,0,3.21f);
   u.Wort("ASCHFLUT",x-3,c-138,86,Elfen,3,0,4.4f,1,w*.357f);
   u.Grund(x,c-66,31,1,Gold);u.Raute(x+40,c-66,3,Gold,1,true);u.Verlauf(x+49,c-66,393,1,Gold,.79f,0);}
   if(titelUntermenu==1&&belSeite){
     if(Gedrueckt(KeyCode.Escape))TastenZurueck();else TastenPlatte(false);
     return;
   }else if(titelUntermenu==1&&kameraSeite){
     u.Wort("Kamera und Sicht",x,c-9,28,Elfen,4);
     if(Gedrueckt(KeyCode.Escape))KameraZurueck();else Kamera(x,c+40,360,57);
   }else if(titelUntermenu==1&&bildSeite){
     u.Wort("Bild und Spielhilfen",x,c-9,28,Elfen,4);
     if(Gedrueckt(KeyCode.Escape))BildZurueck();else Darstellung(x,c+17,376);
   }else if(titelUntermenu==1){
     u.Wort("Klang und Darstellung",x,c-9,28,Elfen,4);
     ton.musik=u.Regler("musik","Musik",x,c+34,360,ton.musik*100,0,100," %")*.01f;
     ton.geraeusch=u.Regler("fx","Effekte",x,c+82,360,ton.geraeusch*100,0,100," %")*.01f;
     ton.stimme=u.Regler("stimme","Stimmen",x,c+130,360,ton.stimme*100,0,100," %")*.01f;ton.dorf=u.Regler("dorf","Dorfstimmen",x,c+178,360,ton.dorf*100,0,100," %")*.01f;
     if(u.Knopf(StrahlenText,x,c+227,171,38,strahlen,StrahlenWaehlbar))RTX();
     if(u.Knopf(Screen.fullScreen?"Fenster":"Vollbild",x+183,c+227,177,38))Vollbild();
     if(u.Knopf("Bild und Spielhilfen",x,c+272,171,41))Bildliste();
     if(u.Knopf("Kamera und Sicht",x+183,c+272,177,41))KameraOeffnen();
     if(u.Knopf("Tastenbelegung",x,c+319,360,42))TastenOeffnen();
     if(u.Knopf("Zurück",x,c+367,360,42,true)||Gedrueckt(KeyCode.Escape)){titelUntermenu=0;Einstellen();}
   }else if(titelUntermenu==2){
     u.Wort("Aschflut verlassen?",x,c,30,Elfen,4);
     if(u.Knopf("Zurück",x,c+46,162,43,true)||Gedrueckt(KeyCode.Escape))titelUntermenu=0;
     if(u.Knopf("Beenden",x+178,c+46,162,43)||Gedrueckt(KeyCode.Return)){Einstellen();Application.Quit();}
   }else if(Spielertitel)SpielerTitel(x,c);
   else{
    string[] punkte={abenteuer?"Spiel beginnen":"Seraphine · Vergleich","Figurenatelier",abenteuer?"Zollkai · Kampfprobe":"Profil · Vergleich","Einstellungen","Beenden"};
    if(abenteuer)punkte=new[]{"Glockenbruch · Demo","Spiel beginnen","Eigene Figuren","Figurenatelier","Zollkai · Kampfprobe","Einstellungen","Beenden"};
    if(Gedrueckt(KeyCode.UpArrow))startNr=(startNr+punkte.Length-1)%punkte.Length;
    if(Gedrueckt(KeyCode.DownArrow))startNr=(startNr+1)%punkte.Length;
    if(Gedrueckt(KeyCode.Escape))titelUntermenu=2;
    for(int i=0;i<punkte.Length;i++){
     float y=c-11+i*59;
     if(u.Bereich(x,y-26,372,56)&&!Test&&(u.fokusAn||Abs(Input.GetAxisRaw("Mouse X"))+Abs(Input.GetAxisRaw("Mouse Y"))>.02f||u.klick))startNr=i;
     bool sel=i==startNr;
     if(sel){u.Verlauf(x-12,y-27,397,54,0xbd7735,.205f,0);u.Verlauf(x-12,y+27,353,1,Gold,.671f,0);}
     u.Raute(x+9,y,sel?7:4,Gold,sel?1:.6f);
     if(sel)u.Raute(x+9,y,3,Gold,1,true);
     u.Wort(punkte[i],x+34,y,sel?31:29,sel?Elfen:Text,4);
     if(u.Taste(x-12,y-28,394,56)||sel&&Gedrueckt(KeyCode.Return)){
       if(!abenteuer&&(i==0||i==2)){int nr=i==0?0:5;Plan(()=>{ZumAtelier(1);Ausschnitt(nr,true);Referenz(true);});}
       else if(abenteuer&&i==0)Plan(()=>Taufe(false,true));
       else if(abenteuer&&i==2)Plan(EigeneOeffnen);
       else{
          int n=i-(abenteuer?i>2?2:1:0);
          if(n==0)Plan(()=>Taufe());
          else if(n==1)Plan(()=>ZumAtelier(0));
          else if(n==2)Plan(()=>Taufe(true));
          else titelUntermenu=n-2;
       }
     }
    }
   }
   if(!Spielertitel&&NetzTitelFreigegeben()&&u.Knopf("Gemeinsame Welt",w-380,h-150,320,48))NetzTitelOeffnen();
   string marke=abenteuer?"Palais Voltarius":"Atelier";
   u.Rubrik(marke,x,h-59,0xb7aca1);
   u.Wort("·   "+Application.version,x+Max(174,u.Breite(marke.ToUpperInvariant(),12,1,2.3f)+20),h-59,13,0x9d9695);
   float tonBreite=123*u.textSkala;
   if(u.Knopf(ton.stumm?"Ton aus":"Ton an",w-65-tonBreite,h-80,tonBreite,36))ton.stumm=!ton.stumm;
 }
}
}
