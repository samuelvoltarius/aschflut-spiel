using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Z86.1: kleiner lokaler Ringpuffer fuer die letzten Sekunden der Netzbewegung.
// Kein Netzaufruf, keine Datei, keine Konten- oder Zugangsdaten. Der Beleg wird
// erst nach Tastendruck als Vorschau eingefroren und nur auf Bestaetigung als
// exakt derselbe Text an die lokale Zwischenablage uebergeben.
public partial class Ablauf {
 internal const float BelegFensterSekunden=3f;
 internal const float BelegAbstandSekunden=.1f;
 internal const int BelegRingGroesse=32;
 internal const float BelegSchrittMeter=.45f;
 internal const float BelegKorrekturSprung=1.35f;
 internal const float BelegKorrekturMin=.06f;
 internal const float BelegWunschFrist=.35f;
 internal const float BelegKontaktRadius=.682f+.08f;
 internal const string BelegHotkey="Strg+Umschalt+F10";
 internal const string BelegMarkerKeiner="OK";
 internal const string BelegMarkerGelaende="GELAENDE:POSITION_BLOCKIERT";
 internal const string BelegMarkerFigurWeg="FIGUR:NETZPOSITION_FEHLT";
 internal const string BelegMarkerNetz="NETZ:POSITIONSABWEICHUNG";

 sealed class BelegProbe {
  public float zeit;public int bild;
  public float istX,istZ,netzX,netzZ;public bool netzDa;public int takt;
  public float wunschX,wunschZ,zielX,zielZ;
  public bool gesendet;public float gesX,gesZ;public int gesNr;
  public bool frei;public int kontakte;public float kontaktAbstand;public string kontaktArt="";
  public bool gelaende,figurWeg,abweichung;public string marke=BelegMarkerKeiner;
  public int korrNr;public float korrDelta;public string korrGrund="";
 }
 sealed class BelegKorrektur {public float zeit;public int nummer,takt;public float vonX,vonZ,nachX,nachZ,delta;public string grund="";}

 readonly BelegProbe[] belegRing=new BelegProbe[BelegRingGroesse];
 int belegKopf,belegAnzahl;
 readonly List<BelegKorrektur> belegKorrekturen=new List<BelegKorrektur>(16);
 int belegKorrekturFolge;
 bool belegHatNetz;float belegNetzX,belegNetzZ;int belegNetzTakt;
 float belegLetzteProbe=-1f,belegLetzteZeit=-1f;
 Vector2 belegWunsch;
 bool belegGesendetAktiv;Vector2 belegGesendet;int belegGesendetNr;float belegGesendetZeit;
 readonly Vector2[] belegLetzteWuensche=new Vector2[4];
 readonly float[] belegLetzteWunschZeit=new float[4];
 int belegWunschKopf;
 bool belegVorschauAktiv;string belegVorschau="";
 bool belegGetrennt;

 static bool BelegEndlich(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
 static string BelegF(float v)=>v.ToString("0.00",CultureInfo.InvariantCulture);
 static string BelegP(float x,float z)=>"("+BelegF(x)+","+BelegF(z)+")";

 internal static string BelegMarkerAus(bool gelaende,bool figurWeg,bool abweichung){
  string marke=figurWeg?BelegMarkerFigurWeg:"";
  if(gelaende)marke+=(marke.Length>0?"+":"")+BelegMarkerGelaende;
  if(abweichung)marke+=(marke.Length>0?"+":"")+BelegMarkerNetz;
  return marke.Length>0?marke:BelegMarkerKeiner;
 }

 void BelegLeeren(){
  belegKopf=belegAnzahl=0;Array.Clear(belegRing,0,belegRing.Length);
  belegKorrekturen.Clear();belegKorrekturFolge=0;
  belegHatNetz=false;belegNetzX=belegNetzZ=0f;belegNetzTakt=0;
  belegLetzteProbe=belegLetzteZeit=-1f;belegWunsch=default;
  belegGesendetAktiv=false;belegGesendet=default;belegGesendetNr=0;belegGesendetZeit=0f;
  Array.Clear(belegLetzteWuensche,0,belegLetzteWuensche.Length);
  Array.Clear(belegLetzteWunschZeit,0,belegLetzteWunschZeit.Length);
  belegWunschKopf=0;BelegVorschauZu();belegGetrennt=false;
 }

 void BelegGetrennt(){belegGetrennt=true;}

 void BelegGesendet(Vector2 lauf,float winkel,int nummer){
  belegGesendet=lauf;belegGesendetAktiv=true;belegGesendetNr=nummer;belegGesendetZeit=Time.unscaledTime;
  if(lauf.sqrMagnitude>.0025f){
   belegLetzteWuensche[belegWunschKopf]=lauf;
   belegLetzteWunschZeit[belegWunschKopf]=Time.unscaledTime;
   belegWunschKopf=(belegWunschKopf+1)%belegLetzteWuensche.Length;
  }
 }

 void BelegAufnehmen(Weltleitung netz,Fahrt f,Vector2? vorUebernahme=null){
  if(netz==null||f==null||!netz.Bereit)return;
  if(belegGetrennt)BelegLeeren();
  if(belegVorschauAktiv)return;
  float jetzt=Time.unscaledTime;
  if(belegLetzteProbe>=0f&&jetzt>=belegLetzteProbe&&jetzt-belegLetzteProbe<BelegAbstandSekunden-.002f)return;
  belegLetzteProbe=jetzt;belegLetzteZeit=jetzt;belegGetrennt=false;

  NetzFigur selbst=null;
  if(netz.Figuren!=null)foreach(var n in netz.Figuren)if(n!=null&&n.id==netz.Selbst){selbst=n;break;}
  bool netzDa=selbst!=null&&BelegEndlich(selbst.x)&&BelegEndlich(selbst.z);
  float nx=netzDa?selbst.x:0f,nz=netzDa?selbst.z:0f;

  bool korrektur=false;float korrDelta=0f;string korrGrund="";
  if(netzDa){
   if(belegHatNetz){
    float dx=nx-belegNetzX,dz=nz-belegNetzZ,dist=Sqrt(dx*dx+dz*dz);
    if(dist>1e-4f){
     bool wunschDa=false,einerPasst=false;
     if(belegWunsch.sqrMagnitude>.0025f){
      wunschDa=true;
      if((dx*belegWunsch.x+dz*belegWunsch.y)/dist>.05f)einerPasst=true;
     }
     for(int i=0;i<belegLetzteWuensche.Length;i++){
      var w=belegLetzteWuensche[i];float t=belegLetzteWunschZeit[i];
      if(t<=0f||jetzt-t>BelegWunschFrist||w.sqrMagnitude<=.0025f)continue;
      wunschDa=true;
      if((dx*w.x+dz*w.y)/dist>.05f)einerPasst=true;
     }
     bool sprung=dist>BelegKorrekturSprung;
     bool ohne=dist>BelegKorrekturMin&&!wunschDa;
     bool gegen=dist>BelegKorrekturMin&&wunschDa&&!einerPasst;
     if(sprung||ohne||gegen){
      korrektur=true;korrDelta=dist;korrGrund=sprung?"Sprung":ohne?"ohne Eingabe":"gegen Wunsch";
      int nummer=++belegKorrekturFolge;
      belegKorrekturen.Add(new BelegKorrektur{zeit=jetzt,nummer=nummer,takt=netz.Takt,
       vonX=belegNetzX,vonZ=belegNetzZ,nachX=nx,nachZ=nz,delta=dist,grund=korrGrund});
      if(belegKorrekturen.Count>128)belegKorrekturen.RemoveRange(0,64);
     }
    }
   }
   belegHatNetz=true;belegNetzX=nx;belegNetzZ=nz;belegNetzTakt=netz.Takt;
  }else belegHatNetz=false; // Nach einer Lücke zuerst wieder einen Bezugspunkt erfassen.
  var ist=vorUebernahme??f.p.ort;
  float istX=ist.x,istZ=ist.y;
  bool frei=f.g!=null&&f.g.Frei(f.p.ort,.34f,f.Offen,true);
  int kontakte=0;float naechster=float.PositiveInfinity;string kontaktArt="";
  if(netzDa&&netz.Figuren!=null)foreach(var n in netz.Figuren){
   if(n==null||n.id==netz.Selbst||!BelegEndlich(n.x)||!BelegEndlich(n.z))continue;
   float d=Sqrt((n.x-nx)*(n.x-nx)+(n.z-nz)*(n.z-nz));
   if(d>=BelegKontaktRadius)continue;
   kontakte++;
   if(d<naechster){naechster=d;kontaktArt=n.art=="held"||n.art=="bewohner"||n.art=="gegner"?n.art:"figur";}
  }
  bool gelaende=netzDa&&!frei,figurWeg=!netzDa;
  string marke=BelegMarkerAus(gelaende,figurWeg,korrektur);
  float wunschX=belegWunsch.x,wunschZ=belegWunsch.y;
  var e=new BelegProbe{zeit=jetzt,bild=Time.frameCount,istX=istX,istZ=istZ,
   netzX=nx,netzZ=nz,netzDa=netzDa,takt=netz.Takt,
   wunschX=wunschX,wunschZ=wunschZ,
   zielX=istX+wunschX*BelegSchrittMeter,zielZ=istZ+wunschZ*BelegSchrittMeter,
   gesendet=belegGesendetAktiv&&jetzt>=belegGesendetZeit&&jetzt-belegGesendetZeit<=BelegFensterSekunden,gesX=belegGesendet.x,gesZ=belegGesendet.y,gesNr=belegGesendetNr,
   frei=frei,kontakte=kontakte,kontaktAbstand=kontakte>0?naechster:0f,kontaktArt=kontaktArt,
   gelaende=gelaende,figurWeg=figurWeg,abweichung=korrektur,marke=marke,
   korrNr=korrektur?belegKorrekturFolge:0,korrDelta=korrDelta,korrGrund=korrGrund};
  BelegAblegen(e);
 }

 void BelegAblegen(BelegProbe e){
  if(belegAnzahl<BelegRingGroesse){
   belegRing[(belegKopf+belegAnzahl)%BelegRingGroesse]=e;belegAnzahl++;
  }else{
   belegRing[belegKopf]=e;belegKopf=(belegKopf+1)%BelegRingGroesse;
  }
 }

 void BelegOeffnen(){
  bool verbunden=weltprobeLeitung!=null&&weltprobeLeitung.Bereit;
  float anker=verbunden?Time.unscaledTime:(belegLetzteZeit>=0f?belegLetzteZeit:Time.unscaledTime);
  float von=anker-BelegFensterSekunden-1e-4f;
  var liste=new List<BelegProbe>(BelegRingGroesse);
  int start=belegKopf; // Ist auch bei nur teilweise gefülltem Ring der älteste Eintrag.
  for(int i=0;i<belegAnzahl;i++){
   var e=belegRing[(start+i)%BelegRingGroesse];
   if(e==null||e.zeit<von||e.zeit>anker+1e-4f)continue;
   liste.Add(e);
  }
  var korrekturen=new List<BelegKorrektur>();
  foreach(var k in belegKorrekturen)if(k.zeit>=von&&k.zeit<=anker+1e-4f)korrekturen.Add(k);
  int ok=0,mg=0,mfw=0,mnetz=0;
  foreach(var e in liste){
   if(e.gelaende)mg++;
   if(e.figurWeg)mfw++;
   if(e.abweichung)mnetz++;
   if(!e.gelaende&&!e.figurWeg&&!e.abweichung)ok++;
  }
  var sb=new StringBuilder(4096);
  sb.Append("BEWEGUNGSBELEG Z86.1 - lokale Vorschau, nichts gesendet\n");
  sb.Append("Fenster=").Append(BelegF(BelegFensterSekunden)).Append(" s · Takt=").Append(BelegF(BelegAbstandSekunden))
    .Append(" s · Ring=").Append(BelegRingGroesse).Append(" · Proben=").Append(liste.Count)
    .Append(" · Anker=t=").Append(BelegF(anker)).Append("s/Bild=").Append(Time.frameCount)
    .Append(" · Verbindung=").Append(verbunden?"aktiv":"getrennt");
  if(!verbunden&&belegLetzteZeit>=0f)sb.Append(" · letzter Wert t=").Append(BelegF(belegLetzteZeit)).Append("s");
  sb.Append('\n');
  sb.Append("Ist=Figur vor Übernahme · Netz=gemeldete Position(Takt) · Wunsch=Eingabe · Ziel=Wunschziel(Ist+Wunsch*0,45 m) · Ges=gesendete Richtung(#Nr)\n");
  sb.Append("Hindernis=örtliche Prüfung an der übernommenen Position · Kontakt=nahe Figur unter 0,762 m · Abweichung=>1,35 m je Probe oder >0,06 m ohne/gegen letzten Wunsch(0,35 s)\n");
  sb.Append("Marken (Beobachtungen, keine gesicherte Ursache): OK | ").Append(BelegMarkerGelaende).Append(" | ").Append(BelegMarkerFigurWeg).Append(" | ").Append(BelegMarkerNetz).Append('\n');
  sb.Append("--- letzte ").Append(BelegF(BelegFensterSekunden)).Append(" s ---\n");
  for(int i=0;i<liste.Count;i++){
   var e=liste[i];
   sb.Append('#').Append((i+1).ToString("00",CultureInfo.InvariantCulture));
   sb.Append(" t=").Append(BelegF(e.zeit)).Append("s B=").Append(e.bild.ToString(CultureInfo.InvariantCulture));
   sb.Append(" Ist=").Append(BelegP(e.istX,e.istZ));
   sb.Append(" Netz=").Append(e.netzDa?BelegP(e.netzX,e.netzZ)+"@"+e.takt.ToString(CultureInfo.InvariantCulture):"fehlt");
   sb.Append(" Wun=").Append(BelegP(e.wunschX,e.wunschZ));
   sb.Append(" Ziel=").Append(BelegP(e.zielX,e.zielZ));
   sb.Append(" Ges=").Append(e.gesendet?BelegP(e.gesX,e.gesZ)+"#"+e.gesNr.ToString(CultureInfo.InvariantCulture):"-");
   sb.Append(" Hind=").Append(e.frei?"frei":"blockiert");
   sb.Append(" Kont=").Append(e.kontakte==0?"keiner":e.kontakte.ToString(CultureInfo.InvariantCulture)+"("+BelegF(e.kontaktAbstand)+"m,"+e.kontaktArt+")");
   sb.Append(" Marke=").Append(e.marke);
   if(e.korrNr>0)sb.Append(" Abw=K").Append(e.korrNr.ToString(CultureInfo.InvariantCulture))
     .Append("(").Append(BelegF(e.korrDelta)).Append("m,").Append(e.korrGrund).Append(")");
   sb.Append('\n');
  }
  sb.Append("Marken im Fenster: ").Append(BelegMarkerKeiner).Append('=').Append(ok)
    .Append(' ').Append(BelegMarkerGelaende).Append('=').Append(mg)
    .Append(' ').Append(BelegMarkerFigurWeg).Append('=').Append(mfw)
    .Append(' ').Append(BelegMarkerNetz).Append('=').Append(mnetz).Append('\n');
  sb.Append("Positionsabweichungen im Fenster (Ursache unbekannt): ");
  if(korrekturen.Count==0)sb.Append("keine");
  else for(int i=0;i<korrekturen.Count;i++){
   if(i>0)sb.Append(", ");
   var k=korrekturen[i];
   sb.Append('K').Append(k.nummer.ToString(CultureInfo.InvariantCulture))
     .Append("(t=").Append(BelegF(k.zeit)).Append("s,takt=").Append(k.takt.ToString(CultureInfo.InvariantCulture))
     .Append(",von=").Append(BelegP(k.vonX,k.vonZ)).Append(",nach=").Append(BelegP(k.nachX,k.nachZ))
     .Append(",d=").Append(BelegF(k.delta)).Append("m,").Append(k.grund).Append(')');
  }
  belegVorschau=sb.ToString();belegVorschauAktiv=true;
  belegSeiten=null;belegOeffnungsBild=Time.frameCount;
 }

 // Die Teilstücke behalten auch Leerzeichen und Zeilenenden des eingefrorenen Texts.
 sealed class BelegSeiten {
  public readonly float breite,hoehe,skala,schrift,abstand;
  public readonly int spalten,jeSeite;
  public readonly List<string> zeilen=new List<string>();
  public int seite;
  public int Anzahl=>Max(1,(zeilen.Count+jeSeite-1)/jeSeite);
  public int Anfang=>seite*jeSeite;
  public int Ende=>Min(zeilen.Count,Anfang+jeSeite);
  public void Weiter(int delta){seite=Clamp(seite+delta,0,Anzahl-1);}
  public BelegSeiten(string text,float b,float h,float s){
   breite=b;hoehe=h;skala=s;
   // Druck.Wort verwendet selbst bei kleiner Auflösung mindestens neun Pixel.
   schrift=Max(14f,9f/Max(.01f,s));abstand=1.4f*schrift;
   spalten=Max(1,FloorToInt((b-56f)/(1.2f*schrift)));
   jeSeite=Max(1,FloorToInt((h-144f)/abstand));
   for(int pos=0;pos<text.Length;){
    int ende=Min(text.Length,pos+spalten);
    int umbruch=text.IndexOf('\n',pos,ende-pos);
    if(umbruch>=0)ende=umbruch+1;
    else if(ende<text.Length){
     int leer=text.LastIndexOf(' ',ende-1,ende-pos);
     if(leer>pos)ende=leer+1;
    }
    zeilen.Add(text.Substring(pos,ende-pos));pos=ende;
   }
  }
 }
 BelegSeiten belegSeiten;
 int belegOeffnungsBild=-1;
 bool BelegKopierKlick(bool klick,int bild)=>klick&&belegVorschauAktiv&&bild!=belegOeffnungsBild;
 void BelegVorschauZu(){belegVorschauAktiv=false;belegVorschau="";belegSeiten=null;belegOeffnungsBild=-1;}

 void BelegAbbrechen(){
  BelegVorschauZu();
  Melde("Fehlerbeleg verworfen · nichts gespeichert oder gesendet.",2.4f);
 }

 void BelegBestaetigen(){
  if(Test||!belegVorschauAktiv||Time.frameCount==belegOeffnungsBild)return;
  string exakt=belegVorschau;
  try{GUIUtility.systemCopyBuffer=exakt;}
  catch(Exception){Melde("Zwischenablage nicht verfügbar · nichts gesendet.",3f);return;}
  BelegVorschauZu();
  Melde("Fehlerbeleg lokal in die Zwischenablage kopiert · nichts versendet.",2.8f);
 }

 bool BelegHotkeyGedrueckt()=>Gedrueckt(KeyCode.F10)&&NetzFokus()&&
   (WeltTaste(KeyCode.LeftControl)||WeltTaste(KeyCode.RightControl))&&
   (WeltTaste(KeyCode.LeftShift)||WeltTaste(KeyCode.RightShift));

 bool BelegEingaenge(){
  if(belegVorschauAktiv){
   if(BelegHotkeyGedrueckt()||Gedrueckt(KeyCode.Escape)){BelegAbbrechen();return true;}
   return true;
  }
  if(!weltprobeTemporaer)return false;
  if(BelegHotkeyGedrueckt()){BelegOeffnen();return true;}
  return false;
 }

 bool BelegOberflaeche(){
  if(!belegVorschauAktiv){
   if(weltprobeTemporaer&&!WeltprobeAktiv&&u!=null)u.Wort(BelegHotkey+" · Fehlerbeleg (lokal)",u.w*.5f,u.h-30,13,Grau,0,1);
   return false;
  }
  if(u==null)return true;
  float b=Min(u.w-32f,1520f),h=Min(u.h-16f,884f),x=(u.w-b)*.5f,y=(u.h-h)*.5f;
  if(belegSeiten==null||belegSeiten.breite!=b||belegSeiten.hoehe!=h||belegSeiten.skala!=u.s)
   belegSeiten=new BelegSeiten(belegVorschau,b,h,u.s);
  var buch=belegSeiten;
  u.Tafel(x,y,b,h,.992f);
  u.Rubrik("Bewegungsbeleg Z86.1 · lokale Vorschau",x+24,y+20);
  u.Wort("Seite "+(buch.seite+1)+" von "+buch.Anzahl,x+b-24,y+20,15,Gold,1,2);
  u.Wort("Nichts gesendet. Der Kopierknopf übernimmt den vollständigen Beleg aller Seiten in die lokale Zwischenablage.",x+24,y+43,14,Gold,0,0,0,1,b-48);
  for(int i=buch.Anfang;i<buch.Ende;i++)
   u.Wort(buch.zeilen[i].TrimEnd('\n'),x+24,y+74+(i-buch.Anfang)*buch.abstand,buch.schrift,Elfen,0,0,0,1,b-48);
  float by=y+h-54;
  if(u.Knopf("Abbrechen (Esc)",x+24,by,240,38)){BelegAbbrechen();return true;}
  if(u.Knopf("Zurück",x+b*.5f-190,by,176,38,false,buch.seite>0))buch.Weiter(-1);
  if(u.Knopf("Weiter",x+b*.5f+14,by,176,38,false,buch.seite+1<buch.Anzahl))buch.Weiter(1);
  bool klick=u.Knopf("Alle Seiten lokal kopieren",x+b-344,by,320,38,true,Time.frameCount!=belegOeffnungsBild);
  if(BelegKopierKlick(klick,Time.frameCount))BelegBestaetigen();
  return true;
 }
}
}
