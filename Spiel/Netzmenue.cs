using System;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {
public partial class Ablauf {
 [Serializable] sealed class NetzArt {public string typ,text;public int nr;}
 [Serializable] sealed class NetzWare {public string ware;public int menge;}
 [Serializable] sealed class NetzBegleitung {public string art,gebiet;public int id;public long rest;}
 [Serializable] sealed class NetzStand {
  public string typ,belegtext,gebiet,wetter,wassergebiet;
  public long weltzeit;
  public NetzBegleitung[] begleitung;
  public int id,gold,ort,stufe,xp,duell,last,kapazitaet,herkunft;
  public string waffe;public string[] satz;public NetzWare[] bestand;
  public int[] zustand; // Prozent: Gewand, Armteile, Stiefel, Waffe (O140)
 }
 // Nur Anzeige. Weder Chronik noch lokale Tasche oder Weltuhr werden beschrieben.
 static NetzStand NetzStandLesen(string json,int selbst){
  if(selbst<=0)return null;
  var s=JsonUtility.FromJson<NetzStand>(json);
  if(s==null||s.typ!="stand"||s.id!=selbst||s.weltzeit<0)return null;
  if(s.begleitung!=null)foreach(var b in s.begleitung){
   if(b==null||b.id<=0||b.rest<0||b.gebiet!=s.gebiet||
      (b.art!="auftrag"&&b.art!="tier"&&b.art!="wagen"))return null;
  }
  return s;
 }
 const long NetzTagMikrosekunden=180000000L;
 static string NetzZeitstand(NetzStand s){
  long tag=s.weltzeit/NetzTagMikrosekunden,minute=s.weltzeit%NetzTagMikrosekunden*1440/NetzTagMikrosekunden;
  return $"Weltzeit beim letzten Stand · Tag {tag+1} · {minute/60:00}:{minute%60:00} · {NetzText(s.wetter)}";
 }
 void NetzReiseStand(float x,float y){
  var s=netzStand;
  if(s==null||string.IsNullOrEmpty(s.gebiet))return;
  u.Wort("Gebiet "+NetzText(s.gebiet)+" · Wassergebiet "+NetzText(s.wassergebiet),x,y,14,Gold,0,0,0,1,438);
  u.Wort(NetzZeitstand(s),x,y+22,13,Text,0,0,0,1,438);
  if(s.begleitung==null||s.begleitung.Length==0){u.Wort("Keine Begleitung",x,y+44,13,Grau);return;}
  for(int i=0;i<Math.Min(3,s.begleitung.Length);i++){
   var b=s.begleitung[i];
   string art=b.art=="auftrag"?"Auftrag":b.art=="tier"?"Tier":"Wagen";
   string rest=b.rest>0?" · "+(1+(b.rest-1)/1000000)+" s verbleibend":"";
   u.Wort(art+" "+b.id+" · "+NetzText(b.gebiet)+rest,x,y+44+i*22,13,Text,0,0,0,1,438);
  }
 }
 [Serializable] sealed class NetzGebotWert {public int von,menge,gold;public string ware;public bool bereit;}
 [Serializable] sealed class NetzTausch {public string typ;public int handel,revision,partner;public NetzGebotWert[] angebote;}
 [Serializable] sealed class NetzEnde {public string typ,text;public int handel;}
 static readonly string[] NetzWaren={"holz","stein","korn","erz","trank","fell","honig","wachs","leder"};
 static readonly string[] NetzWarenName={"Holz","Stein","Korn","Erz","Trank","Fell","Honig","Wachs","Leder"};
 NetzStand netzStand;NetzTausch netzTausch;string netzHinweis="",netzAusstehend="";float netzFrist;bool netzKontoLoeschen;int netzWarteNr,netzWarteHandel,netzWarteRevision,netzZiel,netzWare,netzMenge,netzGold;
 void NetzZustandLoeschen(){HilfeLoeschen();ChatLoeschen();NetzZielwarnungLoeschen();NetzPostLoeschen();NetzFreundeLoeschen();NetzGildeLoeschen();NetzHubLoeschen();NetzGruppeLoeschen();NetzSucheLoeschen();NetzMiteinanderLoeschen();NetzWeltLoeschen();NetzMuehleLoeschen();NetzraumLoeschen();NetzKuensteLoeschen();NetzKraftLoeschen();NetzTierLoeschen();netzSpaetNr=0;netzKontoLoeschen=false;netzStand=null;netzTausch=null;netzHinweis="";netzAusstehend="";netzWarteNr=netzWarteHandel=netzWarteRevision=netzZiel=netzWare=netzMenge=netzGold=0;}
 static string NetzText(string s)=>NetzText(s,24); static string NetzText(string s,int laenge){if(string.IsNullOrEmpty(s))return "?";var b=new System.Text.StringBuilder();foreach(char c in s){if(b.Length>=laenge)break;if(!char.IsControl(c)&&c!='<'&&c!='>')b.Append(c);}return b.ToString();}
 static string NetzMeldungsText(string s){if(string.IsNullOrEmpty(s))return "?";var b=new System.Text.StringBuilder();foreach(char c in s){if(b.Length>=100)break;if(!char.IsControl(c)&&c!='<'&&c!='>')b.Append(c);}return b.ToString();}
 void NetzMeldung(string json){
  try{var art=JsonUtility.FromJson<NetzArt>(json);if(art==null)return;NetzKuensteMeldung(art.typ,json);if(NetzChatMeldung(art.typ,art.nr,art.text,json)||NetzHilfeMeldung(art.typ,art.nr,art.text,json)||NetzSpaeteAntwort(art.typ,art.nr,art.text)||NetzraumMeldung(art.typ,json)||NetzMuehleMeldung(art.typ,json)||NetzTierMeldung(art.typ,json)||NetzKraftMeldung(art.typ,json)||NetzZielwarnungMeldung(art.typ,json)||NetzGruppeMeldung(art.typ,json)||NetzSucheMeldung(art.typ,json)||NetzMiteinanderMeldung(art.typ,json)||NetzPostMeldung(art.typ,json)||NetzWeltMeldung(art.typ,json))return;
   if(art.typ=="stand"){
    // Beim Wiedereintritt empfängt schon die Titelleitung den ersten Stand.
    var leitung=weltprobeLeitung??netzTitelLeitung;
    if(leitung==null||!leitung.Bereit)return;
    var stand=NetzStandLesen(json,leitung.Selbst);
    if(stand==null)return;
    netzStand=stand;NetzZustandPruefen();
    if(netzStand.duell!=0){netzForderung=null;netzDuellZiel=0;}
    NetzEigenerOrt();return;
   }
   if(art.typ=="tausch"){var t=JsonUtility.FromJson<NetzTausch>(json);if(t==null||t.handel<=0||t.revision<0)return;if(netzTausch!=null&&netzTausch.handel==t.handel&&t.revision<netzTausch.revision)return;bool neu=netzTausch==null;netzTausch=t;if(neu)NetzToast("Handel offen · E ansehen.");if(netzAusstehend=="anbieten"&&t.handel>0||netzAusstehend=="gebot"&&t.handel==netzWarteHandel&&t.revision>netzWarteRevision||netzAusstehend=="bestaetigen"&&t.handel==netzWarteHandel&&NetzBereit(weltprobeLeitung.Selbst))netzAusstehend="";if(!neu)NetzToast("Handelsangebot aktualisiert.");return;}
   if(art.typ=="tauschende"){var e=JsonUtility.FromJson<NetzEnde>(json);if(e!=null&&(netzTausch==null||netzTausch.handel==e.handel)){netzTausch=null;netzAusstehend="";NetzToast(e!=null&&!string.IsNullOrEmpty(e.text)?e.text:"Handel beendet.");}return;}
   if(art.typ=="fehler"){if(art.nr==netzWarteNr){if(netzAusstehend=="duell")netzDuellZiel=0;netzAusstehend="";}NetzToast(NetzAbsagetext(art.text??""));return;}
   if(art.typ=="ok"&&art.nr==netzWarteNr&&netzAusstehend!=""&&netzAusstehend!="anbieten"&&netzAusstehend!="gebot"&&netzAusstehend!="bestaetigen"&&netzAusstehend!="abbrechen"){netzAusstehend="";NetzToast(string.IsNullOrEmpty(art.text)?"Aktion angenommen.":art.text);return;}
  }catch(ArgumentException){netzHinweis="Unlesbare Serverantwort.";}
 }
 // Von einer Absage des Servers wird nur der Grund angezeigt: ein kurzer Satz ohne Punkt, mehrere Sätze unverändert.
 static string NetzAbsagetext(string t){t=t.Trim();return t.IndexOf(". ",System.StringComparison.Ordinal)<0&&t.EndsWith(".")&&!t.EndsWith("..")?t.Substring(0,t.Length-1):t;}
 bool NetzSende(string art,string json){if(weltprobeLeitung==null||!weltprobeLeitung.Bereit||netzAusstehend!="")return false;if(!weltprobeLeitung.Senden(json)){netzHinweis="Aktion konnte nicht gesendet werden.";return false;}netzAusstehend=art;netzWarteNr=weltprobeLeitung.LetzteNummer;netzWarteHandel=netzTausch?.handel??0;netzWarteRevision=netzTausch?.revision??0;NetzWarteBeginn(art);return true;}
 bool NetzAnbieten(int ziel){if(netzTausch!=null||ziel<=0||weltprobeLeitung==null)return false;foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.id==ziel&&n.art=="held"&&n.id!=weltprobeLeitung.Selbst&&Vector2.Distance(fahrt.p.ort,new Vector2(n.x,n.z))<=5)return NetzSende("anbieten","{\"typ\":\"anbieten\",\"ziel\":"+ziel+"}");return false;}
 bool NetzGebot(){var t=netzTausch;if(t==null)return false;int i=Mathf.Clamp(netzWare,0,NetzWaren.Length-1),menge=Mathf.Clamp(netzMenge,0,72),gold=Mathf.Clamp(netzGold,0,100000);return NetzSende("gebot","{\"typ\":\"gebot\",\"handel\":"+t.handel+",\"revision\":"+t.revision+",\"ware\":\""+NetzWaren[i]+"\",\"menge\":"+menge+",\"gold\":"+gold+"}");}
 bool NetzBestaetige(){var t=netzTausch;if(t==null||weltprobeLeitung==null||!NetzHatAngebot(weltprobeLeitung.Selbst)||!NetzHatAngebot(t.partner)||NetzBereit(weltprobeLeitung.Selbst))return false;return NetzSende("bestaetigen","{\"typ\":\"bestaetigen\",\"handel\":"+t.handel+",\"revision\":"+t.revision+"}");}
 bool NetzAbbruch(){var t=netzTausch;return t!=null&&NetzSende("abbrechen","{\"typ\":\"abbrechen\",\"handel\":"+t.handel+"}");}
 bool NetzHatAngebot(int id){if(netzTausch?.angebote==null)return false;foreach(var a in netzTausch.angebote)if(a!=null&&a.von==id)return true;return false;}
 bool NetzBereit(int id){if(netzTausch?.angebote==null)return false;foreach(var a in netzTausch.angebote)if(a!=null&&a.von==id&&a.bereit)return true;return false;}
 string NetzAngebot(int id){if(netzTausch?.angebote!=null)foreach(var a in netzTausch.angebote)if(a!=null&&a.von==id)return Klartext.Ware(NetzText(a.ware))+" × "+a.menge+" · "+a.gold+" Münzen · "+(a.bereit?"bereit":"offen");return "Noch kein Angebot";}
 // Zwei Zeilen unten links auf dunkler Fläche. Der Fehlerbeleg (BelegHotkey) steht nicht in der Spieleranzeige, die Taste gilt weiter.
 void NetzHinweis(string griff){
  string welt="F7 · Gemeinsame Welt"+(netzGruppe==null?"":" · "+netzGruppe.online+" online");float b=Mathf.Max(u.Breite(griff,14),u.Breite(welt,14))+24,hoch=griff==""?32:54,y=u.h-14-hoch; // ohne Griff (am Boden) nur eine Zeile
  u.Grund(14,y,b,hoch,Dunkel,.84f);u.Grund(14,y,2,hoch,Gold,.9f);u.Belegt(14,y,b,hoch);if(griff!="")u.Wort(griff,26,y+16,14,Gold);u.Wort(welt,26,y+hoch-16,14,Gold);
 }
 void NetzSeite(){
  Fenstermass(960,700);
  var netz=weltprobeLeitung;float b=960,h=700,x=(u.w-b)*.5f,y=(u.h-h)*.5f;u.Tafel(x,y,b,h,.995f);u.Rubrik("Gemeinsame Welt",x+30,y+30);
  if(u.Knopf("×",x+b-64,y+12,40,38,false,true,0,25)){Fenster("");return;}
  if(netzBeuteBild){NetzGruppeSeite(x,y+40);return;}
  if(netz==null||!netz.Bereit){u.Wort(netz==null?"Verbindung beendet · Einzelspiel":"Anmeldung läuft …",x+30,y+70,20,Text);return;}
  NetzHilfeKnoepfe(x+b-76,y+15);
  string[] register={"Personen","Siedlung","Markt","Kampf","Karte","Gruppe","Ausrüstung","Chronik","Post"+(netzPostNeu>0?" · "+netzPostNeu:"")};netzRegister=u.Reiter(register,netzRegister,x+30,y+54,900,34,14);
  y+=40;
  NetzWarteTick();
  if(netzRegister==8){NetzPostOeffnen();return;}
  if(netzRegister==7){NetzRatsseite(x,y);return;}
  if(netzRegister==5){NetzGruppeSeite(x,y);return;}
  if(netzRegister==6){NetzAusrSeite(x,y);return;}
  if(netzRegister!=0){NetzWeltSeite(x,y,netzRegister);return;}
  u.Wort("Verbunden · "+NetzText(weltprobeName)+" · "+Klartext.Klasse(weltprobeRolle)+(netzGruppe==null?"":" · "+netzGruppe.online+" online"),x+30,y+74,14,Elfen,0,0,0,1,890);
  if(netzStand!=null){u.Wort("Weltbeutel: "+netzStand.gold+" Münzen · Stufe "+netzStand.stufe+" · Last "+netzStand.last+" / "+netzStand.kapazitaet,x+30,y+103,16,Text);string waren="";if(netzStand.bestand!=null)foreach(var w in netzStand.bestand)if(w!=null&&w.menge>0)waren+=Klartext.Ware(NetzText(w.ware))+" "+w.menge+"   ";u.Wort(waren==""?"Keine Waren":waren,x+30,y+132,14,Grau,0,0,0,1,630);}
  if(wegtafel!=null&&u.Knopf(NetzMeinWeg!=null?"Weg: "+NetzMeinWeg.name:NetzWegOffen?"Klassenweg wählen":"Klassenwege",x+680,y+92,250,36,NetzWegOffen)){NetzWegeOeffnen(false);return;}
  if(NetzFuehrtTier&&u.Knopf(NetzMeinTier is Netztier tier?"Dein Tier: "+tier.name:"Tier rufen",x+680,y+132,250,36)){NetzTierOeffnen();return;}
  u.Wort("Anwesende · Handel bis 5 m",x+30,y+170,15,Gold);int zeile=0;foreach(var n in netz.Figuren){if(n==null||n.id==netz.Selbst||n.art!="held")continue;float ab=Vector2.Distance(fahrt.p.ort,new Vector2(n.x,n.z));if(zeile>=5)break;float yy=y+192+zeile++*42;u.Wort(NetzText(n.name)+" · "+Klartext.Klasse(n.rolle),x+30,yy+7,13,Text,0,0,0,1,290);u.Wort(NetzHerkunft(n.herkunft)+" · "+Mathf.RoundToInt(ab)+" m · "+n.hp+" / "+n.maxhp,x+30,yy+26,13,Text,0,0,0,1,290);if(u.Knopf("Auswählen",x+330,yy,130,33,netzZiel==n.id)){netzZiel=n.id;} }
  NetzReiseStand(x+30,y+408);
  if(netzTausch==null){if(u.Knopf("Handel anbieten",x+490,y+192,195,40,false,netzZiel>0&&netzAusstehend=="")&&!NetzAnbieten(netzZiel))netzHinweis="Person muss sichtbar und höchstens 5 m entfernt sein.";}
  else{var t=netzTausch;int selbst=netz.Selbst;u.Wort("Handel · Version "+t.revision,x+490,y+192,17,Gold);u.Wort("Du: "+NetzAngebot(selbst),x+490,y+225,14,Text);u.Wort("Gegenüber: "+NetzAngebot(t.partner),x+490,y+251,14,Text);
   u.Wort("Ware: "+NetzWarenName[netzWare]+" × "+netzMenge+" · Münzen "+netzGold,x+490,y+292,15,Elfen);
   if(u.Knopf("Ware wechseln",x+490,y+315,150,38))netzWare=(netzWare+1)%NetzWaren.Length;
   if(u.Knopf("−",x+650,y+315,40,38))netzMenge=Mathf.Max(0,netzMenge-1);if(u.Knopf("+",x+695,y+315,40,38))netzMenge=Mathf.Min(72,netzMenge+1);
   if(u.Knopf("− Münzen",x+490,y+360,110,38))netzGold=Mathf.Max(0,netzGold-1);if(u.Knopf("+ Münzen",x+610,y+360,110,38))netzGold=Mathf.Min(100000,netzGold+1);
   if(u.Knopf("Angebot setzen",x+490,y+410,195,40,false,netzAusstehend==""))NetzGebot();
   if(u.Knopf("Bestätigen",x+490,y+460,195,40,false,netzAusstehend==""&&NetzHatAngebot(selbst)&&NetzHatAngebot(t.partner)&&!NetzBereit(selbst)))NetzBestaetige();
   if(u.Knopf("Abbrechen",x+700,y+460,170,40,false,netzAusstehend==""))NetzAbbruch();
   u.Wort("Beide Angebote nötig; Änderungen setzen Zustimmungen zurück.",x+490,y+520,13,Grau);
  }
  if(u.Knopf("Konto auf Gerät merken",x+30,y+535,220,38))WeltkontoSichern();
  if(u.Knopf(netzKontoLoeschen?"Endgültig verwerfen":"Sitzung verwerfen",x+260,y+535,210,38)){if(netzKontoLoeschen){WeltkontoWegwerfen();return;}netzKontoLoeschen=true;}
  if(u.Knopf("Zum Titel",x+480,y+535,160,38)){Plan(ZumTitel);return;}
  if(u.Knopf("Mit der Website verbinden",x+650,y+535,250,38)){WebcodeOeffnen();return;}
  if(netzHinweis!="")u.Wort(netzHinweis,x+30,y+594,14,Gold);u.Wort("F7 / Esc · schließen",x+30,y+627,13,Grau);
  if(!string.IsNullOrEmpty(netzStand?.belegtext))u.Wort(NetzMeldungsText(netzStand.belegtext),x+206,y+627,13,Elfen,0,0,0,1,724);
 }
}
}
