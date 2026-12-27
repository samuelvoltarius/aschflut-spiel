using System;using System.Collections.Generic;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {
// Eigenes Dorf in der gemeinsamen Welt (O41): Ort, Leute und eigenes Haus. Regeln und Rechte entscheidet der Server (Server/ortsregeln.py),
// hier wird nur gezeigt, was er meldet. Gestaltung des Fensters: Session oberflaeche.
public partial class Ablauf {
 [Serializable] sealed class NetzMitglied{public int id;public string name,rang;}
 [Serializable] sealed class NetzBauplan{public string bau,name;public int holz,stein,gold;public bool geht;}
 [Serializable] sealed class NetzHausstil{public int stil,dach,farbe;}
 [Serializable] sealed class NetzOrtWeg{public int ort;}
 static readonly string[] DorfRaenge={"bewohner","bau","verwalter","leitung"},DorfRangnamen={"Bewohner","Bauleute","Verwaltung","Leitung"};
 static readonly string[] HausStile={"Fachwerk","Stein","Holz"},HausDaecher={"Schindeln","Stroh","Ziegel"},HausFarben={"Kalkweiß","Ocker","Rost","Moos","Schiefer","Flieder"};
 static readonly Color[] HausTuch={new Color(.80f,.77f,.68f),new Color(.70f,.48f,.17f),new Color(.55f,.21f,.13f),new Color(.27f,.37f,.18f),new Color(.24f,.31f,.40f),new Color(.44f,.32f,.50f)};
 int dorfTeil,dorfBau,dorfSeite,dorfPerson,dorfBeruf=-1,hausStil,hausDach,hausFarbe;string dorfFrage="";
 void NetzDorfLeeren(){dorfTeil=dorfBau=dorfSeite=dorfPerson=hausStil=hausDach=hausFarbe=0;dorfBeruf=-1;dorfFrage="";}
 bool NetzDorfMeldung(string typ,string json){
  if(typ!="ortWeg")return false;
  var w=JsonUtility.FromJson<NetzOrtWeg>(json);if(w!=null&&netzOrte.Remove(w.ort)){NetzEigenerOrt();NetzBautenMarkieren();}
  return true;
 }
 static int DorfRang(NetzSiedlung o,int figur){
  if(o?.mitglieder!=null)foreach(var m in o.mitglieder)if(m!=null&&m.id==figur)return Array.IndexOf(DorfRaenge,m.rang);
  return -1;
 }
 static NetzPlatz EigenesHaus(NetzSiedlung o,int figur){
  if(o?.plaetze!=null)foreach(var p in o.plaetze)if(p!=null&&p.bau=="heim"&&p.held==figur)return p;
  return null;
 }
 static string Bauliste(string[] bauten){
  if(bauten==null||bauten.Length==0)return "Noch keine Gebäude";
  var reihe=new List<string>();var zahl=new Dictionary<string,int>();
  foreach(var b in bauten){if(string.IsNullOrEmpty(b))continue;if(zahl.TryGetValue(b,out int n))zahl[b]=n+1;else{zahl[b]=1;reihe.Add(b);}}
  string s="";foreach(var b in reihe)s+=(s==""?"":" · ")+NetzText(b)+(zahl[b]>1?" × "+zahl[b]:"");return s;
 }
 // Ein zweiter Klick bestätigt, was sich nicht zurücknehmen lässt.
 bool Nachfrage(string text,string sicher,float x,float y,float b,bool aktiv){
  bool offen=dorfFrage==text&&aktiv;
  if(!u.Knopf(offen?sicher:text,x,y,b,38,offen,aktiv))return false;
  dorfFrage=offen?"":text;return offen;
 }
 void NetzDorfSeite(NetzSiedlung o,float x,float y,bool frei){
  int ich=weltprobeLeitung.Selbst,rang=DorfRang(o,ich);string[] teile={"Ort","Leute","Mein Haus"};
  for(int i=0;i<3;i++)if(u.Knopf(teile[i],x+30+i*122,y+100,116,32,dorfTeil==i)){dorfTeil=i;dorfFrage="";}
  u.Wort(NetzText(o.name)+" · "+(NetzOrtRang(o.rang)??NetzText(o.grad))+" · Einwohner "+o.einwohner,x+30,y+149,17,Elfen,0,0,0,1,580);
  if(dorfTeil==1)DorfLeute(o,x,y,frei,ich,rang);
  else if(dorfTeil==2)DorfHaus(o,x,y,frei,ich);
  else DorfOrt(o,x,y,frei,rang);
 }
 void DorfOrt(NetzSiedlung o,float x,float y,bool frei,int rang){
  NetzOrtEntwicklung(o,x+630,y+110);
  u.Wort("Lager: Holz "+o.holz+" · Stein "+o.stein+" · Korn "+o.korn+" · Häute "+o.fell+" · Münzen "+o.gold,x+30,y+178,15,Text);
  NetzMengenZeile(x+30,y+203,NetzLagerWaren,ref netzLagerArt);if(u.Knopf("Ins Lager geben",x+440,y+203,170,35,false,frei))NetzLagern();
  u.Wort(string.IsNullOrEmpty(o.arbeit)?"Zurzeit wird nichts gebaut.":"Im Bau: "+NetzText(o.arbeit)+" · "+o.prozent+" %",x+30,y+256,15,Gold);
  dorfBau=Mathf.Clamp(dorfBau,0,Mathf.Max(0,o.bauplan.Length-1));
  if(o.bauplan.Length>0){
   var p=o.bauplan[dorfBau];bool darf=rang>=1;
   if(u.Knopf("Bauart wechseln",x+30,y+282,160,38))dorfBau=(dorfBau+1)%o.bauplan.Length;
   u.Wort(NetzText(p.name)+" · "+p.holz+" Holz, "+p.stein+" Stein, "+p.gold+" Münzen",x+205,y+293,15,p.geht?Text:Grau,0,0,0,1,400);
   if(u.Knopf("Bau beauftragen",x+30,y+328,160,38,false,frei&&darf&&p.geht&&string.IsNullOrEmpty(o.arbeit)))NetzWeltBefehl("bauen","{\"typ\":\"bauen\",\"bau\":\""+p.bau+"\"}");
   if(u.Knopf("Bau stoppen",x+200,y+328,140,38,false,frei&&rang>=0&&!string.IsNullOrEmpty(o.arbeit)))NetzLeerBefehl("baustopp");
   if(!darf)u.Wort("Bauen dürfen Leitung, Verwaltung und Bauleute.",x+352,y+340,13,Grau,0,0,0,1,262);
   else if(!p.geht)u.Wort(o.lager?"Geht erst als Siedlung.":"Geht hier noch nicht oder steht schon.",x+352,y+340,13,Grau,0,0,0,1,262);
  }
  float z=y+390;void Zeile(string s,int farbe){u.Wort(s,x+30,z,14,farbe,0,0,0,1,580);z+=24;}
  if(!string.IsNullOrEmpty(o.hinweis)&&(string.IsNullOrEmpty(o.wunsch)||!o.hinweis.StartsWith("Die Bewohner brauchen")))Zeile(NetzMeldungsText(o.hinweis),Text);
  if(o.lager)Zeile("Spieler im Lager: "+o.spieler+" von "+o.abSpieler,Gold);
  if(!string.IsNullOrEmpty(o.wunsch))Zeile("Die Bewohner brauchen: "+NetzText(o.wunsch)+". Baut es niemand, bauen sie es bald selbst.",Gold);
  if(o.gestoppt!=null&&o.gestoppt.Length>0)Zeile("Gestoppt, bis ihr es selbst beauftragt: "+string.Join(", ",Array.ConvertAll(o.gestoppt,NetzText)),Grau);
  if(!string.IsNullOrEmpty(o.neueLeitung))Zeile("Die Leitung war lange fort. In "+o.neueLeitungTage+" Tagen übernimmt "+NetzText(o.neueLeitung)+".",Rot);
  if(!string.IsNullOrEmpty(o.mangel))Zeile(NetzText(o.mangel,90),Gold);
  if(o.kammer!=null&&o.kammer.Length>0)Zeile("Eigene Arbeit: "+string.Join(" · ",Array.ConvertAll(o.kammer,k=>NetzText(k.name)+" "+k.menge)),Text);
  Zeile("Bauplätze frei: "+o.freiePlaetze+" · Betten "+o.bewohner+" von "+o.betten+" belegt",Text);
  u.Absatz(Bauliste(o.bauten),x+30,z,580,14,Grau);
 }
 void DorfLeute(NetzSiedlung o,float x,float y,bool frei,int ich,int rang){
  var l=o.mitglieder;int seiten=Mathf.Max(1,(l.Length+6)/7);dorfSeite=Mathf.Clamp(dorfSeite,0,seiten-1);
  u.Wort("Spieler im Ort: "+l.Length,x+30,y+182,15,Gold);
  if(seiten>1&&u.Knopf("Weitere",x+500,y+172,110,32))dorfSeite=(dorfSeite+1)%seiten;
  NetzMitglied wer=null;foreach(var m in l)if(m!=null&&m.id==dorfPerson)wer=m;
  for(int i=0;i<7&&dorfSeite*7+i<l.Length;i++){
   var m=l[dorfSeite*7+i];if(m==null)continue;float yy=y+210+i*40;int r=Array.IndexOf(DorfRaenge,m.rang);
   if(u.Knopf(NetzText(m.name),x+30,yy,250,35,m.id==dorfPerson)){dorfPerson=m.id;dorfFrage="";}
   u.Wort((r<0?"?":DorfRangnamen[r])+(m.id==ich?" · du":"")+(EigenesHaus(o,m.id)!=null?" · eigenes Haus":""),x+295,yy+10,14,r==3?Gold:Text,0,0,0,1,315);
  }
  float rx=x+640;u.Wort("RECHTE",rx,y+110,15,Gold);
  if(wer==null)u.Wort("Wähle links eine Person.",rx,y+140,14,Grau);
  else{
   int alt=Array.IndexOf(DorfRaenge,wer.rang);u.Wort(NetzText(wer.name),rx,y+138,16,Elfen,0,0,0,1,270);
   bool ueber=wer.id!=ich&&(rang==3||rang==2&&alt<2);
   for(int i=0;i<3;i++)if(u.Knopf(DorfRangnamen[i],rx,y+168+i*42,190,36,alt==i,frei&&ueber&&alt!=i&&(rang==3||i<2)))DorfRangGeben(wer.id,DorfRaenge[i]);
   if(Nachfrage("Leitung übergeben","Wirklich übergeben?",rx,y+306,190,frei&&rang==3&&wer.id!=ich))DorfRangGeben(wer.id,"leitung");
   if(Nachfrage("Entlassen","Wirklich entlassen?",rx,y+350,190,frei&&ueber))NetzWeltBefehl("ortEntlassen","{\"typ\":\"ortEntlassen\",\"figur\":"+wer.id+"}");
  }
  u.Wort("Häuser bleiben immer Eigentum.",rx,y+400,13,Grau,0,0,0,1,220);
  if(u.Knopf("Gewählte Person einladen",rx,y+430,230,38,false,frei&&rang>=2&&netzZiel>0))NetzZielBefehl("einladen",netzZiel);
  if(rang>=2&&netzZiel<=0)u.Wort("Wähle sie zuerst unter „Personen“.",rx,y+482,13,Grau,0,0,0,1,270);
  if(o.offeneBerufe!=null&&o.offeneBerufe.Length>0&&!o.lager){
   // Reihum durch die freien Stellen, dahinter „beliebig“.
   u.Wort("Als Nächstes gesucht: "+(string.IsNullOrEmpty(o.sucht)?"beliebig":NetzText(o.sucht)),x+30,y+512,14,Text,0,0,0,1,300);
   if(u.Knopf("Anderen Beruf suchen",x+345,y+500,200,38,false,frei&&rang>=2)){
    dorfBeruf=(Array.IndexOf(o.offeneBerufe,o.sucht)+1)%(o.offeneBerufe.Length+1);string b=dorfBeruf<o.offeneBerufe.Length?o.offeneBerufe[dorfBeruf]:"";
    NetzWeltBefehl("anwerben","{\"typ\":\"anwerben\",\"beruf\":\""+b+"\"}");}
  }
  bool abbruch=rang==3&&o.lager&&l.Length==1;
  if(Nachfrage(abbruch?"Lager abbrechen":"Ort verlassen",abbruch?"Wirklich abbrechen?":"Wirklich verlassen?",x+30,y+548,200,frei&&(rang<3||abbruch)))NetzLeerBefehl("ortVerlassen");
  u.Wort(abbruch?"Vorräte und Münzen kommen in deine Tasche zurück.":rang==3?"Übergib zuerst die Leitung.":"",x+245,y+560,13,Grau,0,0,0,1,370);
 }
 bool DorfRangGeben(int figur,string rang)=>NetzWeltBefehl("ortRang","{\"typ\":\"ortRang\",\"figur\":"+figur+",\"rang\":\""+rang+"\"}");
 void DorfHaus(NetzSiedlung o,float x,float y,bool frei,int ich){
  var h=EigenesHaus(o,ich);bool ruht=string.IsNullOrEmpty(o.arbeit);
  if(h==null){
   u.Wort("Du hast hier noch kein eigenes Haus.",x+30,y+185,16,Text);
   void Wahl(string was,string[] namen,ref int i,float yy){u.Wort(was+": "+namen[i],x+30,yy+10,15,Text);if(u.Knopf(was+" wechseln",x+230,yy,170,36))i=(i+1)%namen.Length;}
   Wahl("Stil",HausStile,ref hausStil,y+220);Wahl("Dach",HausDaecher,ref hausDach,y+264);Wahl("Farbe",HausFarben,ref hausFarbe,y+308);
   if(u.Knopf("Mein Haus bauen",x+30,y+366,200,40,false,frei&&ruht&&o.freiePlaetze>0))NetzWeltBefehl("heimbau","{\"typ\":\"heimbau\",\"stil\":"+hausStil+",\"dach\":"+hausDach+",\"farbe\":"+hausFarbe+"}");
   u.Wort("4 Holz, 2 Stein und 10 Münzen aus deiner Tasche",x+245,y+379,14,Gold,0,0,0,1,370);
  }else{
   var s=h.stil??new NetzHausstil();
   u.Wort("Dein Haus · Stufe "+h.stufe+" von 3",x+30,y+185,17,Gold);
   u.Wort(HausStile[Mathf.Clamp(s.stil,0,2)]+" · "+HausDaecher[Mathf.Clamp(s.dach,0,2)]+" · "+HausFarben[Mathf.Clamp(s.farbe,0,5)],x+30,y+216,15,Text);
   if(h.stufe<3){int n=h.stufe+1;if(u.Knopf("Haus ausbauen",x+30,y+250,200,40,false,frei&&ruht))NetzLeerBefehl("heimAusbau");u.Wort(4*n+" Holz, "+2*n+" Stein und "+10*n+" Münzen aus deiner Tasche",x+245,y+263,14,Gold,0,0,0,1,370);}
   else u.Wort("Größer wird es nicht.",x+30,y+255,15,Text);
  }
  if(!ruht)u.Wort("Edda baut gerade etwas anderes: "+NetzText(o.arbeit)+" · "+o.prozent+" %",x+30,y+430,14,Grau,0,0,0,1,580);
  u.Absatz("Das Haus gehört dir, auch wenn du den Ort verlässt. Am Tuch neben der Tür erkennst du Farbe und Stufe. Stil und Dach werden gespeichert und erscheinen mit den neuen Hausmodellen.",x+30,y+465,580,14,Grau);
 }

 // Zeichen neben der Tür: Brot, Krug, Schild, Kreuz oder das Tuch des Eigenheims. Vorne ist −Z.
 static string DorfMarke(NetzPlatz p){
  switch(p.bau){case "backhaus":case "gasthaus":case "wachhaus":case "heilhaus":case "imkerei":case "gerberei":return p.bau;
   case "heim":return "heim:"+Mathf.Clamp(p.stil==null?0:p.stil.farbe,0,5)+":"+Mathf.Clamp(p.stufe,1,3);default:return "";}
 }
 GameObject NetzDorfzeichen(GameObject bau,string marke,Vector2 punkt,int winkel,float boden){
  if(!bau||string.IsNullOrEmpty(marke))return null;
  var mass=NetzGebaeudeMass(0);var q=Quaternion.Euler(0,winkel,0);float max=float.NegativeInfinity;
  for(int ix=-2;ix<=2;ix++)for(int iz=-2;iz<=2;iz++){var d=q*new Vector3(ix*mass.x*.25f,0,iz*mass.y*.25f);max=Mathf.Max(max,fahrt.g.Hoehe(punkt+new Vector2(d.x,-d.z)));}
  float f=Mathf.Max(0,max-bau.transform.position.y+.05f);
  var root=Daten.Gruppe("Hauszeichen",bau.transform);root.transform.localPosition=new Vector3(.95f,f+2.30f,-mass.y*.5f);var bestand=root.AddComponent<NetzhausDetail>();
  var holz=new NetzHausNetz(.7f);var bild=new NetzHausNetz(.7f);Color ton;
  holz.Kasten(new Vector3(0,.30f,-.36f),new Vector3(.055f,.055f,.78f),NetzGrau(215));
  if(marke.StartsWith("heim")){
   var t=marke.Split(':');int farbe=int.Parse(t[1]),stufe=int.Parse(t[2]);ton=HausTuch[farbe]*.6f;ton.a=1;
   bild.Kasten(new Vector3(0,-.02f,-.40f),new Vector3(.018f,.58f,.46f),NetzGrau(235));
   for(int i=0;i<stufe;i++)holz.Kasten(new Vector3(0,-.20f+i*.10f,-.40f),new Vector3(.026f,.035f,.46f),NetzGrau(240));
  }else{
   holz.Kasten(new Vector3(0,0,-.40f),new Vector3(.045f,.50f,.56f),NetzGrau(190));
   foreach(float z in new[]{-.20f,-.60f})holz.Kasten(new Vector3(0,.265f,z),new Vector3(.02f,.05f,.02f),NetzGrau(120));
   void B(float z,float hoch,float breite,float hoehe)=>bild.Kasten(new Vector3(0,hoch,-.40f+z),new Vector3(.075f,hoehe,breite),NetzGrau(240));
   switch(marke){
    case "backhaus":ton=new Color(.72f,.45f,.18f);B(0,-.03f,.40f,.13f);B(0,.05f,.30f,.06f);B(0,-.10f,.34f,.03f);break;
    case "gasthaus":ton=new Color(.80f,.72f,.50f);B(-.03f,-.04f,.22f,.28f);B(-.03f,.125f,.26f,.06f);B(.13f,.05f,.10f,.035f);B(.13f,-.10f,.10f,.035f);B(.165f,-.025f,.035f,.18f);break;
    case "wachhaus":ton=new Color(.38f,.45f,.52f);B(0,.08f,.32f,.18f);B(0,-.05f,.26f,.10f);B(0,-.12f,.17f,.06f);B(0,-.165f,.08f,.04f);break;
    // Strohkorb mit Flugloch und eine aufgespannte Haut.
    case "imkerei":ton=new Color(.78f,.58f,.20f);B(0,-.13f,.34f,.09f);B(0,-.035f,.32f,.09f);B(0,.06f,.25f,.09f);B(0,.14f,.14f,.06f);B(.22f,.10f,.05f,.035f);B(-.22f,.02f,.05f,.035f);break;
    case "gerberei":ton=new Color(.55f,.34f,.18f);B(0,0,.20f,.30f);B(0,.13f,.38f,.07f);B(0,-.13f,.36f,.07f);B(0,.19f,.09f,.06f);B(0,-.19f,.04f,.06f);break;
    default:ton=new Color(.36f,.55f,.30f);B(0,0,.11f,.36f);B(0,.02f,.34f,.11f);break;
   }
  }
  NetzHausWurf(bestand,root.transform,"Hauszeichen · Holz",holz,NetzHausKopie(bestand,null,"Hauszeichen · Holz",new Color(.31f,.20f,.12f),rauh:.93f));
  NetzHausWurf(bestand,root.transform,"Hauszeichen · Bild",bild,NetzHausKopie(bestand,null,"Hauszeichen · Bild",ton,rauh:.95f));
  return root;
 }
}}
