using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Entwurf der Charaktererstellung. Liegt als eine Datei neben den Spielständen, bis die Reise beginnt.
[Serializable]public sealed class Erstellentwurf {
 public int version=1,schritt,weit,kopf,herkunft,klasse,modus,licht=-1;public bool mann;
 public Eigenfigur g=new Eigenfigur{version=Eigenfigur.Version};
 public int Profil=>mann?3+kopf:kopf;
 public bool Gueltig(){
  if(version!=1||g==null||schritt<0||schritt>9||weit<0||weit>9||kopf<0||kopf>2||herkunft<0||herkunft>=Herkunft.Anzahl||Erstellwahl.Klasse(klasse)==null||modus<0||modus>2||licht<-1||licht>3)return false;
  var o=g.Kopie();o.name=null;return !o.Leer&&o.Fehler()==null; // ein halb getippter Name darf liegen bleiben
 }
}
// Ablauf „Neue Figur“: zehn Schritte in frei springbarer Reihenfolge, die Figur steht dabei in der Spielwelt.
public partial class Ablauf {
 public const int ErSchritte=10;
 static readonly string[] erNamen={"Volk","Herkunft","Klasse","Körper","Gesicht","Haare","Kleidung","Stimme","Name","Übersicht"},
  // Überschriften fragen, was die am Ufer erwachte Figur sich selbst fragt; die Leiste oben nennt die Sache.
  erTitel={"Wessen Hände sind das?","Wo war dein Zuhause?","Was hattest du in der Flutnacht in der Hand?","Wie stehst du da?","Wer sieht dich aus dem Wasser an?","Wie trägst du dein Haar?","Was hat dir die Flut gelassen?","Wie klingst du?","Wie haben sie dich gerufen?","Das bist du."};
 static readonly string[] erLichtNamen={"Klar","Tag","Abend","Nacht"},erGangNamen={"Ruhe","Stand","Gehen","Laufen","Sprung","Sprechen"},erGang={"ruhe","atelier","gehen","laufen","sprung","reden"};
 static readonly float[] erLichtZeit={610,640,684,765};
 Erstellentwurf er;FigurVerlauf erVerlauf;Eigenfigur erMerk;
 int erPlatz,erAnsicht=-1,erGangNr,erTab,erGesichtTab,erLadeBild;bool erVergleich,erRuestung,erRegler,erTippt,erFertig,erZieht;
 string erInfo;float erInfoBis,erZiehX;Action erLade;string erLadeText;
 readonly bool[] erFest=new bool[Figurform.Anzahl+18]; // hinter den Formreglern: Haut, Haar, Auge, Frisur, Sprossen, Größe, Bart, Narbe, Tracht, Stimme, Lage, Zeichen, Zeichenfarbe, Merkmal, Ohr, Stirn, Metall, Haltung
 System.Random erWuerfel=new System.Random();string[] erVorschlag;
 const int ErX=Figurform.Anzahl;
 string ErPfad=>Path.Combine(Spielstand.Ordner,"Neue-Figur.json");
 Erstellentwurf ErLesen(){
  try{if(!File.Exists(ErPfad))return null;var e=JsonUtility.FromJson<Erstellentwurf>(File.ReadAllText(ErPfad));return e!=null&&e.Gueltig()?ErNeueFassung(e):null;}catch(Exception e){Log("Neue Figur · "+e.Message);return null;}
 }
 // Entwürfe aus einer früheren Fassung bekommen beim Öffnen die neue Nummer; alle neuen Felder stehen dort auf 0.
 static Erstellentwurf ErNeueFassung(Erstellentwurf e){e.g.version=Eigenfigur.Version;return e;}
 void ErSichern(){
  try{Directory.CreateDirectory(Spielstand.Ordner);string p=ErPfad;File.WriteAllText(p+".neu",JsonUtility.ToJson(er));if(File.Exists(p))File.Delete(p);File.Move(p+".neu",p);}
  catch(Exception e){ErSage("Der Entwurf konnte nicht gesichert werden.");Log("Neue Figur · "+e.Message);}
 }
 void ErVerwerfen(){try{if(File.Exists(ErPfad))File.Delete(ErPfad);}catch(Exception e){Log("Neue Figur · "+e.Message);}}
 void ErSage(string t){erInfo=t;erInfoBis=uiZeit+5;}
 static int ErFreierPlatz(){for(int i=Spielstand.EigenAb;i<Spielstand.EigenAb+Spielstand.EigenAnzahl;i++)if(!File.Exists(Spielstand.Pfad(i))&&!File.Exists(Spielstand.Pfad(i)+".bak"))return i;return -1;}
 // Einstieg vom Titel oder aus der Figurenliste. Ein vorhandener Entwurf wird fortgesetzt.
 void ErBeginne(){
  erPlatz=ErFreierPlatz();if(erPlatz<0){Melde("Alle sechs Plätze für eigene Figuren sind belegt. Archiviere zuerst eine Figur.",5);return;}
  namenBelegt=null;er=ErLesen()??new Erstellentwurf();erVerlauf=new FigurVerlauf(er.g);erMerk=er.g.Kopie();Array.Clear(erFest,0,erFest.Length);
  erVergleich=erRuestung=erRegler=erTippt=erFertig=false;erTab=erGesichtTab=erKleidTab=erGangNr=0;erAnsicht=-1;erInfo=null;erVorschlag=null;eFokus="weiter";eTasten=false;erDrehung=0;
  bool neu=ErLesen()==null;string f=null;if(er.mann&&!FalkBild.Verfuegbar(out f)){er.mann=false;ErSage(f);}
  ErLaden("Das Wasser zieht sich zurück",()=>{ErWelt(2,er.Profil,er.g);if(neu)VorspannVorErstellung(ErErwacht);else ErErwacht();});
 }
 void ErErwacht(){ErZeigen();erSpringt=true;ErAnsicht(true);}
 // Das Laden blockiert; vorher muss ein Bild mit Hinweis stehen.
 void ErLaden(string text,Action a){erLade=a;erLadeText=text;erLadeBild=0;ort=Ort.Erstellung;}
 void ErLadeSeite(){
  u.Motiv("vesper",0,0,u.w,u.h,.5f,.45f,1,0x8a7468);u.Verlauf(0,0,u.w,u.h,0x0b0709,.35f,.92f,true);
  u.Stern(u.w*.5f,u.h*.5f-60,34);u.Wort(erLadeText+" …",u.w*.5f,u.h*.5f+14,30,Elfen,4,1);u.Wort("Einen Augenblick, die Welt wird geladen.",u.w*.5f,u.h*.5f+62,16,Text,0,1);
 }
 // Figur in der geladenen Bühne wechseln, ohne die Welt neu aufzubauen. Reihenfolge wie Einschiffen.
 void ErFigur(){
  var f=fahrt;falkRang?.Dispose();falkRang=null;falkSatz?.Dispose();falkSatz=null;falkBild?.Dispose();falkBild=null;jagdruestung?.Dispose();jagdruestung=null;
  gewand=null;schneiderei=null;saumkontakt=null;f.s.hero=er.mann?1:er.kopf;f.s.figurenId=Reisegesicht.Id(er.Profil);f.s.gestalt=er.g.Kopie();
  Besetze(f.s.hero,false);held.Gestalten(f.s.gestalt,cam);held.gewebe.niveau=Auftritt.Grund;held.gewebe.boden=Aussenkontakt;saumkontakt=new Begleitstoff(held,f);
  held.pflege.Weltboden=(x,z,decke)=>auflage.Grund(x,z,decke);jagdruestung=new Jagdruestung(held);jagdruestung.Schatten(spiegel);Einkleiden();
  if(er.mann){falkBild=new FalkBild(held);falkBild.Profil(er.Profil);falkSatz=new FalkSatz(held,falkBild);if(held.haar!=null)held.haar.pruefmaske=0;if(held.flaum!=null)held.flaum.aktiv=false;falkBild.Tick();}
  ErZeigen();erPoseZeit=0;
 }
 // Aussehen des Entwurfs (oder der Vergleichsfassung) auf die stehende Figur bringen.
 void ErZeigen(){
  if(held==null||fahrt==null)return;
  var g=erVergleich?erMerk:er.g;fahrt.s.gestalt=g.Kopie();
  held.Gestalten(g,cam);held.ort.localScale=Vector3.one*(groesse*g.Mass);falkBild?.Gestalten(g);falkSatz?.Tracht(g.tracht);
  held.farbe=g.tracht>0?g.tracht-1:held.id;ErStartstoff();
 }
 void ErGeaendert(){erVerlauf.Merke(er.g);erVergleich=false;ErSichern();ErZeigen();}
 void ErVerlauf(int d){int volk=er.g.volk;er.g=erVerlauf.Schritt(d);er.g.version=Eigenfigur.Version;erVergleich=false;ErSichern();ErZeigen();if(er.g.volk!=volk)ErBuehneWechsel();}
 void ErRuestung(){
  Fund F(int slot)=>new Fund{slot=slot,rank=2,schmuck=ErKlasseJetzt.ruestung*3+slot+1};
  bool an=erRuestung&&ErKlasseJetzt.ruestung>=0;Fund a=an?F(0):null,b=an?F(1):null,c=an?F(2):null;
  if(er.mann)falkSatz?.Anlegen(a,b,c);else jagdruestung?.Anlegen(a,b,c);ErStartstoff();
 }
 // Der Stoff trägt das Muster der Startkleidung, solange keine Klassenrüstung gezeigt wird.
 void ErStartstoff(){if(held==null)return;held.startmuster=erRuestung&&ErKlasseJetzt.ruestung>=0?0:er.klasse+1;held.Satzfarbe();}
 void ErBuehneWechsel(){erSpringt=true;erDrehung=0;}
 int erZiel=-1; // Schrittwechsel erst nach dem fertig gezeichneten Bild, sonst fehlen für ein Bild die unteren Knöpfe
 void ErGehe(int n){erZiel=Clamp(n,0,ErSchritte-1);}
 void ErWechsel(){
  int n=erZiel;erZiel=-1;if(n<0||n==er.schritt)return;
  NameFrageEnde();erTippt=false;er.schritt=n;er.weit=Max(er.weit,n);erAnsicht=-1;erDrehung=0;erGangNr=0;erPoseZeit=0;erRuestung=n==2&&ErKlasseJetzt.ruestung>=0;ErRuestung();
  erMerk=er.g.Kopie();eWunsch="weiter";erVergleich=false;ErZeigen();ErAnsicht(false);ErSichern();
 }
 // 0 ganze Figur, 1 Oberkörper, 2 Gesicht, 3 Profil. Ohne eigene Wahl folgt die Kamera dem Schritt.
 int ErAnsichtJetzt=>erAnsicht>=0?erAnsicht:er.schritt==4?2:er.schritt==5?2:er.schritt==6&&erKleidTab==1?2:er.schritt==7?1:er.schritt==8?1:0;
 float erZoom=1;
 // Höhe der geformten Figur gegenüber der Grundfigur; kleine Völker rücken etwas näher, bleiben aber sichtbar kleiner.
 float ErHoehe=>held?.form?.Hoehe??1;
 void ErAnsicht(bool sofort){
  int a=ErAnsichtJetzt;var b=Erstellwahl.Volk(er.g.volk);
  float gross=ErHoehe;erWeiteZiel=(a==0?1.16f*Lerp(1,gross,.7f):a==1?.56f*Lerp(1,gross,.6f):.25f)*erZoom;erNeigZiel=a==0?.03f:a==1?.02f:.0f;erWinkelZiel=b.blick;erSpringt|=sofort;
  // Freie Fläche zwischen Tafel und Werkzeugspalte mittig nutzen.
  float mitte=(ErTafelX+ErTafelB+(u.w-ErWerkB-ErRand))*.5f;erVersatz=-(mitte-u.w*.5f)/(u.h*.5f);
 }
 const float ErRand=36;float ErTafelX=>ErRand;float ErTafelB=>Min(u.w*.46f,430+230*(u.textSkala-1));float ErWerkB=>Min(270,152+118*(u.textSkala-1));
 void Erstellung(float dt){
  if(szene!=null){SzenenTakt(dt);return;}
  if(erLade!=null){ErLadeSeite();if(++erLadeBild>=3){var a=erLade;erLade=null;a();}return;}
  if(er==null||fahrt==null||held==null){Plan(ZumTitel);return;}
  EAnfang(erTippt);if(erTippt)ErTippen();
  var b=Erstellwahl.Volk(er.g.volk);ErAnsicht(false);
  if(erSpringt)held.ort.SetPositionAndRotation(fahrt.g.SzeneSpieler(b.ort,-Auftritt.Grund*held.ort.localScale.y),Quaternion.Euler(0,180-b.blick*Rad2Deg,0));
  int an=ErAnsichtJetzt;var koerper=held.ort.position;float mass=held.ort.localScale.y;
  Vector3 ziel=an==0?koerper+Vector3.up*(.93f*Lerp(1,ErHoehe,.75f)*mass):an==1?koerper+Vector3.up*(1.32f*ErHoehe*mass):(held.form?.Punkt(held.rig.Kopf)??held.rig.Kopf)+Vector3.up*(.055f*mass);
  if(erSpringt||an!=erBlickAn)erBlickAn=an;erBlick=erSpringt?ziel:Vector3.Lerp(erBlick,ziel,1-Exp(-dt*(an==2?9:6)));
  float seite=an==3?78:0;erSeite=erSpringt?seite:Lerp(erSeite,seite,1-Exp(-dt*6));
  if(er.schritt==2&&erGangNr==0)erPose=Fahrt.Stellungen[er.klasse];else erPose=erGang[erGangNr];
  float laenge=held.rig.Clip(erPose).Laenge;if((erPose=="sprung"||erPose=="reden")&&erPoseZeit>laenge){erGangNr=0;erPoseZeit=0;erPose="ruhe";}
  held.stil=er.schritt==2||er.schritt==9?er.klasse:-1;held.rig.tonzeit=erPose=="reden"?ton.Aufnahmezeit:-1;
  float lage=erLichtZeit[er.licht<0?Erstellwahl.Volk(er.g.volk).licht:er.licht];bool springt=erSpringt;
  float dreh=erDrehung;erDrehung+=erSeite;ErTick(hilfe?0:dt,lage,b.ort,b.blick);erDrehung=dreh;if(springt)held.gewebe.niveau=Auftritt.Grund;
  if(!versteckt)ErOberflaeche(dt);if(er!=null&&erLade==null)ErWechsel();
 }
 int erBlickAn;float erSeite;
 void ErOberflaeche(float dt){
  float t=u.textSkala,x=ErTafelX,bb=ErTafelB,kopf=78+16*(t-1),unten=u.h-84-8*(t-1),y=kopf+18;
  u.Verlauf(0,0,u.w,kopf+30,0x0b090c,.88f,0,true);u.Verlauf(0,u.h-150,u.w,150,0x0b090c,0,.88f,true);
  ErLeiste(kopf);if(ort!=Ort.Erstellung||danach!=null)return;
  u.Tafel(x,y,bb,unten-y-14,.86f);
  float ix=x+22,ib=bb-44,iy=y+30+6*t;
  u.Wort(erTitel[er.schritt],ix,iy,28,Elfen,4,0,0,1,ib);iy+=24+16*t;
  float ende=unten-30;
  eReglerMax=999;
  switch(er.schritt){case 0:ErVolk(ix,iy,ib,ende);break;case 1:ErHerkunft(ix,iy,ib,ende);break;case 2:ErKlasse(ix,iy,ib,ende);break;case 3:ErKoerper(ix,iy,ib,ende);break;case 4:ErGesicht(ix,iy,ib,ende);break;
   case 5:ErHaare(ix,iy,ib,ende);break;case 6:ErKleidung(ix,iy,ib,ende);break;case 7:ErStimme(ix,iy,ib,ende);break;case 8:ErName(ix,iy,ib,ende);break;default:ErUebersicht(ix,iy,ib,ende);break;}
  if(danach!=null||erLade!=null)return;
  // Ein Zug am Regler zählt als ein Schritt im Verlauf.
  if(erRegler&&eReglerZug==null&&eStell==0){erRegler=false;ErGeaendert();}
  ErWerkzeug(u.w-ErRand-ErWerkB,y,ErWerkB);
  float h=50+8*(t-1),fy=u.h-68-8*(t-1),kb=Min(230,170+60*(t-1));
  string z=uiZeit<erInfoBis?erInfo:null;
  if(EKnopf("zurueck",er.schritt==0?"Zum Titel":"Zurück",x,fy,kb,h)||eZurueck&&!erTippt){if(er.schritt==0){ErSichern();Plan(ZumTitel);return;}ErGehe(er.schritt-1);}
  eZurueck=false;
  bool letzte=er.schritt==ErSchritte-1;string grund=ErGrund();
  if(EKnopf("weiter",letzte?"Aufstehen":"Weiter",u.w-ErRand-(letzte?300:kb),fy,letzte?300:kb,h,letzte,!letzte||grund==null,letzte?21:16,letzte?4:1)){if(letzte)ErStarte();else ErGehe(er.schritt+1);}
  if(eRB&&!letzte)ErGehe(er.schritt+1);if(eLB&&er.schritt>0)ErGehe(er.schritt-1);
  float hx=x+kb+22,hb=u.w-ErRand-(letzte?300:kb)-hx-22;
  string hilfeText=z??(letzte&&grund!=null?grund:Pad.Verbunden?"A wählen   ·   B zurück   ·   LB / RB Schritt   ·   rechter Stick drehen":"Ziehen dreht die Figur   ·   Mausrad zoomt   ·   Pfeiltasten und Eingabe bedienen alles");
  u.Wort(hilfeText,hx+hb*.5f,fy+h*.5f,15,z!=null||letzte&&grund!=null?Gold:Text,0,1,0,1,hb);
  ErMaus(dt);
 }
 void ErLeiste(float kopf){
  float t=u.textSkala,x=ErRand,b=u.w-2*ErRand,s=b/ErSchritte;bool eng=t>1.25f;float luecke=eng?24:13*t+6;
  for(int i=0;i<ErSchritte;i++){
   float mx=x+(i+.5f)*s;bool an=i==er.schritt,frei=i<=er.weit||i<=er.schritt+1;string id="schritt"+i;
   bool f=EMelde(id,x+i*s+4,12,s-8,kopf-18),h=u.Bereich(x+i*s+4,12,s-8,kopf-18);
   if(i<ErSchritte-1)u.Grund(mx+luecke,30,s-2*luecke,1,i<er.weit?Gold:Linie,.7f);
   if(an||!eng)u.Raute(mx,30,an?11:13*t,an||h||f?Elfen:i<=er.weit?Gold:Linie,1,an); // Große Schrift: nur die Zahl, die Raute schnitte sonst hindurch
   if(!an)u.Wort((i+1).ToString(),mx,30,12,eng&&(h||f)?Elfen:i<=er.weit?Text:Grau,1,1);
   if(!eng||an)u.Wort(eng?(i+1)+" von 10  ·  "+erNamen[i]:erNamen[i],eng?Clamp(mx,x+150,x+b-150):mx,56+8*(t-1),an?15:14,an?Elfen:h||f?Gold:Text,1,1,0,1,eng?300:s-8);
   if(u.Taste(x+i*s+4,12,s-8,kopf-18)||f&&eEnter){eFokus=id;ErGehe(i);}
  }
 }
 void ErMaus(float dt){
  if(!Test){
   if(!u.gedrueckt)erZieht=false;
   else if(u.klick&&!u.blockiert&&!u.benutzt){erZieht=true;erZiehX=u.mx;}
   if(erZieht){erDrehung-=(u.mx-erZiehX)*.45f;erZiehX=u.mx;}
   if(!u.blockiert&&u.rad!=0)erZoom=Clamp(erZoom*(1-u.rad*.08f),.7f,1.25f);
   var s=Pad.Rechter;erDrehung-=s.x*dt*150;if(s.y!=0)erZoom=Clamp(erZoom*(1-s.y*dt*.9f),.7f,1.25f);
   if(!erTippt){
    bool strg=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
    if(strg&&Input.GetKeyDown(KeyCode.Z)&&erVerlauf.Zurueck)ErVerlauf(-1);if(strg&&Input.GetKeyDown(KeyCode.Y)&&erVerlauf.Vor)ErVerlauf(1);
   }
  }
 }
 void ErWerkzeug(float x,float y,float b){
  float t=u.textSkala,h=34+7*(t-1),g=(b-6)*.5f;
  // Bei großer Schrift rücken die Zeilen zusammen, damit „Weiter“ unten frei bleibt.
  bool entwurf=er.schritt>=3&&er.schritt<=7;int zeilen=entwurf?13:8,koepfe=entwurf?4:3;
  float d=Min(h+6,(u.h-68-8*(t-1)-10-y-26-koepfe*(20+4*t))/zeilen);h=d-Min(6,d*.12f);
  u.Verlauf(x-70,0,70,u.h,0x0b090c,0,.8f);u.Grund(x,0,u.w-x,u.h,0x0b090c,.8f);
  void Kopf(string n){u.Rubrik(n,x+b,y+8,Gold,2,1.4f);y+=20+4*t;}
  y+=2;Kopf("Ansicht");string[] sicht={"Figur","Oberkörper","Gesicht","Profil"};int jetzt=ErAnsichtJetzt;
  for(int i=0;i<4;i++){if(EKnopf("sicht"+i,sicht[i],x,y,b,h,jetzt==i,true,14)){erAnsicht=i;erZoom=1;erDrehung=0;}y+=d;}
  if(EKnopf("links","◄",x,y,g,h,false,true,14))erDrehung+=45;if(EKnopf("rechts","►",x+g+6,y,g,h,false,true,14))erDrehung-=45;y+=d+8;
  Kopf("Licht");int li=er.licht<0?Erstellwahl.Volk(er.g.volk).licht:er.licht;
  if(EKnopf("licht",erLichtNamen[li],x,y,b,h,false,true,14)){er.licht=(li+1)%4;}y+=d+8;
  Kopf("Bewegung");if(EKnopf("gang",er.schritt==2&&erGangNr==0?"Klassenpose":erGangNamen[erGangNr],x,y,b,h,false,true,14)){erGangNr=(erGangNr+1)%erGang.Length;erPoseZeit=0;if(erGang[erGangNr]=="reden")ErHoeren(false);}y+=d;
  if(ErKlasseJetzt.ruestung>=0&&EKnopf("ruestung",erRuestung?"Rüstung aus":"Rüstung an",x,y,b,h,erRuestung,true,14)){erRuestung=!erRuestung;ErRuestung();}if(ErKlasseJetzt.ruestung>=0)y+=d;y+=8;
  if(entwurf){
   Kopf("Entwurf");
   if(EKnopf("zufall","Zufall",x,y,b,h,false,true,14))ErZufall();y+=d;
   if(EKnopf("undo","Rückgängig",x,y,b,h,false,erVerlauf.Zurueck,14))ErVerlauf(-1);y+=d;if(EKnopf("redo","Wiederholen",x,y,b,h,false,erVerlauf.Vor,14))ErVerlauf(1);y+=d;
   if(EKnopf("vergleich",erVergleich?"Zeigt vorher":"Vergleichen",x,y,b,h,erVergleich,true,14)){erVergleich=!erVergleich;ErZeigen();}y+=d;
   if(EKnopf("leer","Zurücksetzen",x,y,b,h,false,true,14))ErLeeren();
  }
 }
 // Zufall und Zurücksetzen wirken nur auf den offenen Schritt und achten auf Schlösser.
 void ErZufall(){
  var g=er.g;var r=erWuerfel;bool F(int i)=>erFest[ErX+i];
  if(er.schritt==3){for(int i=0;i<Figurform.Koerper;i++)if(!erFest[i])g.Setze(i,Figurform.Wurf(r));if(!F(5))g.groesse=Figurform.Wurf(r);if(!F(17))g.haltung=r.Next(Merkmale.HaltungNamen.Length);}
  if(er.schritt==4){for(int i=Figurform.Koerper;i<Figurform.Anzahl;i++)if(!erFest[i])g.Setze(i,Figurform.Wurf(r));if(!F(0))g.haut=r.Next(Eigenfigur.HautNamen.Length);if(!F(2))g.auge=r.Next(Eigenfigur.AugenNamen.Length);if(!F(4))g.sprossen=r.Next(3)==0?(float)r.NextDouble():0;if(!F(7))g.narbe=r.Next(3)==0?r.Next(Eigenfigur.NarbenNamen.Length):0;}
  if(er.schritt==5){if(!F(1))g.haar=r.Next(Eigenfigur.HaarNamen.Length);if(!F(3))g.frisur=r.Next(Eigenfigur.FrisurNamen.Length);if(!F(6))g.bart=er.mann?r.Next(Eigenfigur.BartNamen.Length):0;}
  if(er.schritt==4)ErZufallZeichen(r);
  if(er.schritt==6){if(!F(8))g.tracht=r.Next(Eigenfigur.TrachtNamen.Length);ErZufallSchmuck(r);}
  if(er.schritt==7){if(!F(9))g.stimme=r.Next(Figurstimme.Anzahl);if(!F(10))g.stimmlage=Figurform.Wurf(r);}
  ErGeaendert();
 }
 void ErLeeren(){
  var g=er.g;
  if(er.schritt==3){for(int i=0;i<Figurform.Koerper;i++)g.Setze(i,0);g.groesse=0;g.haltung=0;}
  if(er.schritt==4){for(int i=Figurform.Koerper;i<Figurform.Anzahl;i++)g.Setze(i,0);g.haut=g.auge=g.narbe=g.zeichen=g.zeichenton=g.merkmal=0;g.sprossen=0;}
  if(er.schritt==5)g.haar=g.frisur=g.bart=0;if(er.schritt==6)g.tracht=g.ohr=g.stirn=g.metall=0;if(er.schritt==7){g.stimme=0;g.stimmlage=0;}
  ErGeaendert();
 }
 void ErHoeren(bool pose=true){ton.Spreche(Figurstimme.Klang(er.mann,er.g.stimme),Figurstimme.Text(er.mann,er.g.stimme),Figurstimme.Lage(er.mann,er.g));if(pose){erGangNr=5;erPoseZeit=0;}}
 string ErGrund(){
  string n=er.g.name;if(string.IsNullOrWhiteSpace(n))return "Gib deiner Figur zuerst einen Namen (Schritt 9).";
  return Eigenfigur.NameFehler(n)??ErBelegt(n);
 }
 string erBelegtName,erBelegtGrund;
 string ErBelegt(string n){if(erBelegtName!=n){erBelegtName=n;erBelegtGrund=ErNameBelegt(n);}return erBelegtGrund;}
 // Neue Reise im eigenen Platz. Der Entwurf verschwindet erst, wenn der Stand auf der Platte liegt.
 void ErStarte(){
  erBelegtName=null;string grund=ErGrund();if(grund!=null){ErSage(grund);ErGehe(8);return;}
  if(erFertig)return;erFertig=true;er.g.name=Eigenfigur.Ordne(er.g.name);ErSichern();
  ErLaden("Deine Reise beginnt",()=>{
   var e=er;int seed=(int)((DateTime.UtcNow.Ticks%2147483645)+1);
   var f=new Fahrt(e.mann?1:e.kopf,e.modus,2,seed);f.s.modus=e.modus;f.s.stil=e.klasse;f.s.platz=erPlatz;f.s.figurenId=Reisegesicht.Id(e.Profil);f.s.gestalt=e.g.Kopie();f.s.herkunft=e.herkunft;f.s.art=e.g.volk;
   var wahl=Erstellwahl.Klasse(e.klasse);if(wahl.Fest&&!f.RolleWaehlen(wahl.profil)){erFertig=false;ErSage("Das gewählte Profil konnte nicht angelegt werden.");return;}
   Startausruestung.Geben(f,e.klasse);f.Werte(true);bruchDemo=false;profile=null;Einschiffen(f);
   if(File.Exists(Spielstand.Pfad(erPlatz)))ErVerwerfen();er=null;erFertig=false;
   NeueReiseBegonnen(f);
  });
 }
 // Einhängepunkt für die Geschichte: läuft genau einmal, direkt nach „Reise beginnen“, mit fertig geladener Welt
 // und gesichertem Stand. Der Vorspann der Session „geschichte“ gehört hierher; bis dahin grüßt die Herkunft.
 void NeueReiseBegonnen(Fahrt f){VorspannNachErstellung(()=>f.Sage(Herkunft.Begruessung(f.s.herkunft)));}
}
}
