using System;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {public partial class Ablauf {
 [Serializable] sealed class NetzPlatz{public int held,stufe;public NetzHausstil stil;public int id,winkel;public string bau;public float x,z,boden;}
 [Serializable] sealed class NetzKammer{public string ware,name;public int menge;}
 [Serializable] sealed class NetzSiedlung{public int fell;public string mangel;public NetzKammer[] kammer;public bool lager;public int spieler,abSpieler,einwohner,freiePlaetze,neueLeitungTage;public float weite;public string wunsch,sucht,neueLeitung;public string[] gestoppt,offeneBerufe;public NetzMitglied[] mitglieder;public NetzBauplan[] bauplan;public string typ,name,arbeit,hinweis,rang,naechsterRang,wohnHinweis;public string[] rangFehlt;public int rangFortschritt,wohnSuchende,freieBetten;[NonSerialized]public bool rangFortschrittGemeldet,wohnDatenGemeldet;public string grad;public int ort,stufe,leitung,bewohner,betten,holz,stein,korn,gold,prozent;public float x,z;public string[] bauten;public int[] auslage;public NetzPlatz baustelle;public float hub;public int wasser;public NetzPlatz[] plaetze;}
 [Serializable] sealed class NetzEinladung{public string typ,name;public int ort,von;}
 [Serializable] sealed class NetzForderung{public string typ,name;public int von;}
 [Serializable] sealed class NetzDuellEnde{public string typ;public int gegen;}
 [Serializable] sealed class NetzMarktAngebot{public int angebot,von,menge,preis;public string ware;}
 [Serializable] sealed class NetzMarkt{public string typ;public int ort;public NetzMarktAngebot[] angebote;}
 [Serializable] sealed class NetzNameBefehl{public string typ="gruenden",name;}
 readonly System.Collections.Generic.Dictionary<int,NetzSiedlung> netzOrte=new System.Collections.Generic.Dictionary<int,NetzSiedlung>();
 NetzSiedlung netzSiedlung;NetzEinladung netzEinladung;NetzForderung netzForderung;NetzMarkt netzMarkt;int netzRegister,netzBau,netzLagerArt,netzMarktArt,netzLagerMenge=1,netzPreis=1,netzMarktId;string netzOrtName="Neuhain";bool netzNameEingabe;
 const int NetzMarktHoechstpreis=10000;
 static readonly string[] NetzLagerWaren={"holz","stein","korn","gold","fell"};
 static readonly string[] NetzBauIds={"haus","brunnen","markt","werkstatt","hof"};
 static readonly string[] NetzBauNamen={"Haus · 2 Holz / 10 Gold","Brunnen · 1 Holz / 2 Stein / 6 Gold","Markt · 2 Holz / 6 Gold","Werkstatt · 3 Holz / 1 Stein / 6 Gold","Hof · 2 Holz / 4 Gold"};
 void NetzWeltLoeschen(){AushangLoeschen();GeschichteLoeschen();NetzDorfLeeren();NetzBautenLoeschen();netzRatsbuch.Leeren();netzVerlauf=null;netzVerlaufOrt=0;netzKunstBis=netzWachtBis=0;netzOrte.Clear();netzSiedlung=null;netzEinladung=null;netzForderung=null;netzMarkt=null;netzRegister=0;netzBau=netzLagerArt=netzMarktArt=netzMarktId=0;netzLagerMenge=netzPreis=1;netzNameEingabe=false;}
 bool NetzWeltMeldung(string typ,string json){
  if(NetzKunstMeldung(typ,json)||NetzDorfMeldung(typ,json)||NetzAushangMeldung(typ,json)||NetzGeschichteMeldung(typ,json))return true;
  if(typ=="siedlung"){var o=JsonUtility.FromJson<NetzSiedlung>(json);if(o!=null&&o.ort>0&&NetzKoordinate(o.x)&&NetzKoordinate(o.z)){o.rangFortschrittGemeldet=json.IndexOf("\"rangFortschritt\"",StringComparison.Ordinal)>=0;o.wohnDatenGemeldet=json.IndexOf("\"wohnSuchende\"",StringComparison.Ordinal)>=0&&json.IndexOf("\"freieBetten\"",StringComparison.Ordinal)>=0;if(!netzOrte.ContainsKey(o.ort)&&netzOrte.Count>=256){int entfernt=0;float weit=-1;foreach(var e in netzOrte){if(netzStand!=null&&e.Key==netzStand.ort)continue;float d=(fahrt.p.ort-new Vector2(e.Value.x,e.Value.z)).sqrMagnitude;if(d>weit){weit=d;entfernt=e.Key;}}if(entfernt!=0)netzOrte.Remove(entfernt);}netzRatsbuch.Beobachten(o);if(netzVerlaufOrt==o.ort)netzVerlauf=null;netzOrte[o.ort]=o;NetzBautenMarkieren();NetzEigenerOrt();}return true;}
  if(typ=="einladung"){netzEinladung=JsonUtility.FromJson<NetzEinladung>(json);netzHinweis="Einladung zur Siedlung erhalten.";return true;}
  if(typ=="forderung"){netzForderung=JsonUtility.FromJson<NetzForderung>(json);netzForderungBis=Time.unscaledTime+20;NetzToast("Duellanfrage erhalten · E ansehen.");return true;}
  if(typ=="duellende"){var d=JsonUtility.FromJson<NetzDuellEnde>(json);if(d!=null){if(netzForderung?.von==d.gegen)netzForderung=null;if(netzDuellZiel==d.gegen)netzDuellZiel=0;}return true;}
  if(typ=="markt"){netzMarkt=JsonUtility.FromJson<NetzMarkt>(json);
   if(netzMarkt!=null&&netzMarkt.ort>0&&netzOrte.TryGetValue(netzMarkt.ort,out var zielort)){
    zielort.auslage=Marktmengen(netzMarkt.angebote);
    NetzBautenMarkieren();
   }
   return true;}
  if(typ=="warnung"){NetzSchlagAnlauf(json);return true;}
  if(typ=="meldung"){var a=JsonUtility.FromJson<NetzArt>(json);NetzToast(a==null?"Mitteilung erhalten.":a.text);return true;}
  return false;
 }
 bool NetzWeltBefehl(string typ,string json){return netzTausch==null&&NetzSende(typ,json);}
 NetzFigur NetzZielFigur(int ziel){if(weltprobeLeitung!=null)foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.id==ziel&&n.id!=weltprobeLeitung.Selbst)return n;return null;}
 bool NetzZielBefehl(string typ,int ziel){var n=NetzZielFigur(ziel);if(n==null)return false;if((typ=="duell"||typ=="einladen")&&n.art!="held")return false;if((typ=="duell"||typ=="schlag"||typ=="kunst")&&NetzIstGruppe(ziel))return false;if((typ=="schlag"||typ=="kunst")&&n.art!="gegner"&&(n.art!="held"||netzStand==null||netzStand.duell==0))return false;return NetzWeltBefehl(typ,"{\"typ\":\""+typ+"\",\"ziel\":"+ziel+"}");}
 bool NetzLeerBefehl(string typ)=>NetzWeltBefehl(typ,"{\"typ\":\""+typ+"\"}");
 bool NetzGruenden(){if(string.IsNullOrWhiteSpace(netzOrtName)||netzOrtName.Length>23)return false;return NetzWeltBefehl("gruenden",JsonUtility.ToJson(new NetzNameBefehl{name=netzOrtName}));}
 bool NetzBeitreten(int ort){return ort>0&&NetzWeltBefehl("beitreten","{\"typ\":\"beitreten\",\"ort\":"+ort+"}");}
 bool NetzLagern(){if(netzLagerArt<0||netzLagerArt>=NetzLagerWaren.Length)return false;string ware=NetzLagerWaren[netzLagerArt];int menge=Mathf.Clamp(netzLagerMenge,1,72);return NetzWeltBefehl("lagern","{\"typ\":\"lagern\",\"ware\":\""+ware+"\",\"menge\":"+menge+"}");}
 static string NetzArbeit(string bau){int i=Array.IndexOf(NetzBauIds,bau);return i<0?"keine":NetzBauNamen[i].Split('·')[0].Trim();}
 bool NetzBauen(){string art=NetzBauIds[Mathf.Clamp(netzBau,0,4)];return NetzWeltBefehl("bauen","{\"typ\":\"bauen\",\"bau\":\""+art+"\"}");}
 bool NetzVerkaufen(){if(netzMarktArt<0||netzMarktArt>=NetzWaren.Length)return false;string ware=NetzWaren[netzMarktArt];return NetzWeltBefehl("verkaufen","{\"typ\":\"verkaufen\",\"ware\":\""+ware+"\",\"menge\":"+Mathf.Clamp(netzLagerMenge,1,72)+",\"preis\":"+Mathf.Clamp(netzPreis,1,NetzMarktHoechstpreis)+"}");}
 bool NetzMarktBefehl(string typ,int id){if(id<=0)return false;return NetzWeltBefehl(typ,"{\"typ\":\""+typ+"\",\"angebot\":"+id+(typ=="kaufen"?",\"menge\":"+Mathf.Clamp(netzLagerMenge,1,72):"")+"}");}
 void NetzEditName(){if(!netzNameEingabe||Test||!Application.isFocused)return;foreach(char c in Input.inputString){if(c=='\b'){if(netzOrtName.Length>0)netzOrtName=netzOrtName.Substring(0,netzOrtName.Length-1);}else if(c=='\n'||c=='\r')netzNameEingabe=false;else if(netzOrtName.Length<23&&(char.IsLetterOrDigit(c)||c==' '||c=='-'))netzOrtName+=c;}}
 static bool NetzKoordinate(float a)=>!float.IsNaN(a)&&!float.IsInfinity(a)&&a>=-10000&&a<=10000;
 void NetzEigenerOrt(){netzSiedlung=null;if(netzStand!=null&&netzStand.ort>0)netzOrte.TryGetValue(netzStand.ort,out netzSiedlung);}
 void NetzMengenZeile(float x,float y,string[] waren,ref int auswahl){
  auswahl=Mathf.Clamp(auswahl,0,waren.Length-1);
  string ware=waren[auswahl];
  u.Wort(char.ToUpperInvariant(ware[0])+ware.Substring(1)+" · Menge "+netzLagerMenge,x+38,y+12,15,Text,0,0,0,1,172);Warenbild(ware,x,y+2,30);
  if(u.Knopf("Ware",x+215,y,90,35))auswahl=(auswahl+1)%waren.Length;
  if(u.Knopf("−",x+315,y,36,35))netzLagerMenge=Mathf.Max(1,netzLagerMenge-1);
  if(u.Knopf("+",x+355,y,36,35))netzLagerMenge=Mathf.Min(72,netzLagerMenge+1);
 }
 void NetzWeltSeite(float x,float y,int register){
  var l=weltprobeLeitung;if(l==null||!l.Bereit)return;bool frei=netzAusstehend==""&&netzTausch==null;
  if(register==1){
   NetzEditName();bool leitung=netzSiedlung!=null&&netzSiedlung.leitung==l.Selbst;
   if(netzSiedlung==null){var nah=NetzNaechsterOrt();if(nah!=null)NetzOrtEntwicklung(nah,x+630,y+110);u.Wort("Noch keine bestätigte Siedlung.",x+30,y+110,15,Text);u.Wort("Name: "+NetzText(netzOrtName)+(netzNameEingabe?" _":""),x+30,y+150,17,Gold);if(u.Knopf("Namen ändern",x+30,y+175,160,40))netzNameEingabe=!netzNameEingabe;string urteil=NamePruefen(netzOrtName,"ort");if(u.Knopf("Hier gründen",x+205,y+175,170,40,false,frei&&string.IsNullOrEmpty(urteil)))NetzGruenden();float ey;if(!string.IsNullOrEmpty(urteil))ey=u.Absatz(urteil,x+30,y+228,560,14,Stil.Schlecht,1,1.3f);else ey=u.Absatz((urteil==""?"Der Name ist frei. ":"")+"4 Münzen. Zum Altar mindestens 32 m, zu anderen Orten mindestens 38 m. Allein ist es ein Lager, ab 3 Spielern eine Siedlung.",x+30,y+228,560,14,Grau);if(netzEinladung!=null){ey=Mathf.Max(y+275,ey+14);u.Wort("Einladung: "+NetzText(netzEinladung.name),x+30,ey,15,Gold);if(u.Knopf("Beitreten",x+30,ey+25,160,40,false,frei))NetzBeitreten(netzEinladung.ort);}}
   else if(netzSiedlung.bauplan!=null&&netzSiedlung.mitglieder!=null)NetzDorfSeite(netzSiedlung,x,y,frei);
   else{var o=netzSiedlung;NetzOrtEntwicklung(o,x+630,y+110);u.Wort(NetzText(o.name)+" · "+(NetzOrtRang(o.rang)??NetzText(o.grad))+" · Bewohner "+o.bewohner+" / "+o.betten,x+30,y+112,19,Elfen);u.Wort("Lager: Holz "+o.holz+" · Stein "+o.stein+" · Korn "+o.korn+" · Gold "+o.gold,x+30,y+145,15,Text);u.Wort("Arbeit: "+NetzArbeit(o.arbeit)+" · "+o.prozent+" %",x+30,y+176,15,Gold);NetzMengenZeile(x+30,y+205,NetzLagerWaren,ref netzLagerArt);if(u.Knopf("Ins Lager geben",x+440,y+205,170,35,false,frei))NetzLagern();if(u.Knopf("Bauart wechseln",x+30,y+265,170,38))netzBau=(netzBau+1)%NetzBauIds.Length;u.Wort(NetzBauNamen[netzBau],x+215,y+276,14,Text);if(u.Knopf("Bau beauftragen",x+30,y+315,180,40,false,frei&&leitung))NetzBauen();if(u.Knopf("Bau stoppen",x+220,y+315,150,40,false,frei&&leitung))NetzLeerBefehl("baustopp");if(u.Knopf("Gewählte Person einladen",x+30,y+375,230,40,false,frei&&leitung&&netzZiel>0))NetzZielBefehl("einladen",netzZiel);u.Wort(leitung?"Du leitest diese Siedlung.":"Bau und Einladungen durch die Leitung.",x+30,y+435,14,Grau);u.Wort("Edda baut Wohnhäuser bei Arbeit, Wasser, Korn und freien Parzellen.",x+30,y+470,14,Grau);string gebaut="";if(o.bauten!=null)foreach(var bau in o.bauten)if(!string.IsNullOrEmpty(bau))gebaut+=NetzText(bau)+" · ";u.Wort(gebaut==""?"Noch keine Gebäude":gebaut,x+30,y+505,14,Text);}
  }else if(register==2){
   u.Wort("Markt · verbindliche Bestände vom Server",x+30,y+112,16,Gold);if(netzStand!=null)u.Wort("Weltmünzen: "+netzStand.gold,x+30,y+145,15,Text);NetzMengenZeile(x+30,y+180,NetzWaren,ref netzMarktArt);
   u.Wort("Stückpreis "+netzPreis,x+30,y+235,15,Text);if(u.Knopf("−",x+190,y+220,36,35))netzPreis=Mathf.Max(1,netzPreis-1);if(u.Knopf("+",x+235,y+220,36,35))netzPreis=Mathf.Min(NetzMarktHoechstpreis,netzPreis+1);
   if(u.Knopf("Ware anbieten",x+30,y+270,180,40,false,frei&&netzMarktArt>=0&&netzMarktArt<NetzWaren.Length))NetzVerkaufen();int zeile=0;if(netzMarkt?.angebote!=null)foreach(var a in netzMarkt.angebote){if(a==null||zeile>=5)continue;float yy=y+325+zeile++*45;u.Wort(Klartext.Ware(NetzText(a.ware))+" × "+a.menge+" · "+a.preis+" je Stück",x+68,yy+11,15,Text,0,0,0,1,334);Warenbild(a.ware,x+30,yy+2,30);if(u.Knopf("Kaufen",x+410,yy,125,36,false,frei))NetzMarktBefehl("kaufen",a.angebot);if(u.Knopf("Zurücknehmen",x+545,yy,160,36,false,frei&&a.von==l.Selbst))NetzMarktBefehl("zurueck",a.angebot);}
  }else if(register==3){
   u.Wort("Kampf · Angriff nur auf sichtbare Ziele",x+30,y+112,16,Gold);int nr=0;foreach(var n in l.Figuren){if(n==null||n.id==l.Selbst||nr>=6)continue;float dist=Vector2.Distance(fahrt.p.ort,new Vector2(n.x,n.z));float yy=y+145+nr++*45;u.Wort(NetzText(n.name)+" · "+(n.art=="held"?"Person":"Gegner")+" · "+Mathf.RoundToInt(dist)+" m · "+n.hp+" / "+n.maxhp,x+30,yy+12,15,Text);u.Grund(x+300,yy+29,150,4,0x38252a);u.Grund(x+300,yy+29,150*(n.maxhp>0?Mathf.Clamp01((float)n.hp/n.maxhp):0),4,0x9d4652);if(u.Knopf("Ziel",x+480,yy,105,35,netzZiel==n.id))netzZiel=n.id;}
   if(netzForderung!=null)u.Wort("Duell-Anfrage von "+NetzText(netzForderung.name)+" · Ziel wählen und annehmen",x+30,y+430,14,Gold);
   if(u.Knopf("Duell anfragen / annehmen",x+30,y+465,230,40,false,frei&&netzZiel>0&&!NetzIstGruppe(netzZiel)))NetzDuellStart(netzZiel);var kampfZiel=NetzZielFigur(netzZiel);bool darfSchlagen=kampfZiel!=null&&!NetzIstGruppe(netzZiel)&&(kampfZiel.art=="gegner"||kampfZiel.art=="held"&&netzStand!=null&&netzStand.duell!=0);if(u.Knopf("Schlag",x+270,y+465,125,40,false,frei&&darfSchlagen)){if(!NetzAngriff(netzZiel))NetzToast("Keine freie Sicht oder außerhalb der Reichweite.");}if(u.Knopf("Heilen",x+405,y+465,125,40,false,frei))NetzLeerBefehl("heilen");if(u.Knopf("Aufgeben",x+540,y+465,145,40,false,frei&&netzStand!=null&&netzStand.duell!=0))NetzLeerBefehl("aufgeben");if(u.Knopf(ZauberTaste(1)+" · "+NetzKunstName(),x+694,y+465,210,40,false,frei&&darfSchlagen&&netzKunstBis<=Time.unscaledTime))NetzKunstEinsatz();u.Wort(NetzKunstHilfe(),x+30,y+528,14,Text);u.Wort("Duelle erfordern beider Zustimmung. Am Altar gilt ein Schutzkreis von 24 m.",x+30,y+555,14,Grau);
  }else if(register==4)NetzKarte(x,y);
  if(netzHinweis!="")u.Wort(netzHinweis,x+30,y+594,14,Gold);u.Wort("F7 / Esc · schließen",x+30,y+627,13,Grau);
 }
}}
