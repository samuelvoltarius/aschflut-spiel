using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Wegmacher und Brückenbauer: zwei Dorfbewohner mit vollem Tagesablauf (Dorfleben.cs). Der Wegmacher geht den Fahrweg ab
// und legt Knüppel in Schlammlöcher, in denen der Wagen stecken blieb. Der Brückenbauer überspannt die nasse Senke am
// Handelsweg und richtet die Brücke nach Sturm und Abnutzung. Aufträge, Lohn und Wissen laufen über Stoerungen.cs.
[Serializable] public sealed class Wegfach {public string id="";public float x,z,ax,az;public int gang;public Vector2 Ort=>new Vector2(x,z);public Vector2 Arbeitsort=>new Vector2(ax,az);}
[Serializable] public sealed class Wegflick {public float x,z,dx=1,dz,seit;public Vector2 Ort=>new Vector2(x,z);}
// stand: 0 keine Brücke, 1 im Bau, 2 steht, 3 beschädigt. a und b sind die beiden Enden der Fahrbahn.
[Serializable] public sealed class Wegbruecke {
 public int stand,nr;public float ax,az,bx,bz,zustand=1;public const float Halb=1.6f,Boeschung=.8f;
 public Vector2 A=>new Vector2(ax,az);public Vector2 B=>new Vector2(bx,bz);public Vector2 Mitte=>(A+B)*.5f;public bool Bekannt=>(B-A).sqrMagnitude>9;
 [NonSerialized]public float ha,hb;[NonSerialized]public bool gemessen;[NonSerialized]public int bohlen;
 // t entlang 0…1, v quer in Metern.
 public bool Lage(Vector2 p,out float t,out float v){var d=B-A;float l=d.sqrMagnitude;var w=p-A;t=Vector2.Dot(w,d)/l;v=(w.x*d.y-w.y*d.x)/Mathf.Sqrt(l);return t>=0&&t<=1&&Mathf.Abs(v)<=Halb+Boeschung;}
 public float Deckhoehe(float t){float l=Vector2.Distance(A,B);return Mathf.Lerp(ha,hb,t)+.12f*Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*l/.9f);}
 // Bodenhöhe mit Brücke: Deck in der Mitte, seitlich eine Steinböschung bis zum Gelände. Dadurch gibt es keine Kante.
 public float Hoehe(Vector2 p,float boden){
  if(stand<1||stand==1&&bohlen<=0||!gemessen||Mathf.Abs(p.x-(ax+bx)*.5f)>9||Mathf.Abs(p.y-(az+bz)*.5f)>9||!Lage(p,out float t,out float v))return boden;
  // Im Bau reicht das Deck so weit wie die gelegten Zwölftel; dahinter geht es auf 60 cm zum Boden hinunter.
  float ende=stand==1&&bohlen<12?Mathf.Clamp01((t-bohlen/12f)*Vector2.Distance(A,B)/.6f):0;
  return Mathf.Max(boden,Mathf.Lerp(Deckhoehe(t),boden,Mathf.Max(ende,Mathf.Clamp01((Mathf.Abs(v)-Halb)/Boeschung))));}
 public bool Traegt(Vector2 p)=>stand==2&&gemessen&&Bekannt&&Lage(p,out _,out float v)&&Mathf.Abs(v)<=Halb;
}
[Serializable] public sealed class WegleuteStand {public int version=1;public List<Wegfach> leute=new List<Wegfach>();public List<Wegflick> flicken=new List<Wegflick>();public Wegbruecke bruecke=new Wegbruecke();public int schlammNr;}
public sealed partial class Chronik {public string wegleute;}
public partial class Gebiet {[NonSerialized]public Wegbruecke bruecke;}
public partial class Fahrt {
 public const string WegmacherPerson="person.dorf.wegmacher",BrueckenbauerPerson="person.dorf.brueckenbauer";
 public const string StoerungSchlamm="schlammloch",StoerungBrueckenbau="brueckenbau",StoerungBruecke="bruecke";
 const float FlickWeite=2.6f,FlickTage=12;
 WegleuteStand wegleute;public bool WegleuteSpeicherOk{get;private set;}=true;float wegleuteTakt,wegleuteSuche;
 public WegleuteStand Wegleute{get{if(wegleute==null)WegleuteLaden();return wegleute;}}

 // ------------------------------------------------ Speichern
 void WegleuteLaden(){
  WegleuteSpeicherOk=true;wegleute=new WegleuteStand();g.bruecke=null;if(s==null||string.IsNullOrEmpty(s.wegleute))return;
  WegleuteStand d=null;try{d=JsonUtility.FromJson<WegleuteStand>(s.wegleute);}catch(Exception){}
  if(!WegleuteGueltig(d)){WegleuteSpeicherOk=false;Ablauf.Log("Wegleute nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}
  wegleute=d;BrueckeMessen();
 }
 public void WegleuteSichern(){if(WegleuteSpeicherOk&&wegleute!=null&&wegleute.leute.Count>0)s.wegleute=JsonUtility.ToJson(wegleute);}
 public static bool WegleuteGueltig(WegleuteStand d){
  if(d==null||d.version!=1||d.leute==null||d.flicken==null||d.bruecke==null||d.leute.Count>2||d.flicken.Count>48||d.schlammNr<0)return false;var ids=new HashSet<string>();
  foreach(var a in d.leute)if(a==null||a.id!=WegmacherPerson&&a.id!=BrueckenbauerPerson||!ids.Add(a.id)||a.gang<0||!SiedlungsPunktGueltig(a.Ort)||!SiedlungsPunktGueltig(a.Arbeitsort))return false;
  foreach(var q in d.flicken)if(q==null||!SiedlungsPunktGueltig(q.Ort)||!DorfZahl(q.dx,-1.01f,1.01f)||!DorfZahl(q.dz,-1.01f,1.01f)||!DorfZahl(q.seit,0,1e9f))return false;
  var b=d.bruecke;return b.stand>=0&&b.stand<=3&&b.nr>=0&&SiedlungsPunktGueltig(b.A)&&SiedlungsPunktGueltig(b.B)&&DorfZahl(b.zustand,0,1)&&(b.stand==0||b.Bekannt&&(b.B-b.A).sqrMagnitude<225);
 }
 public Wegfach WegfachVon(string id){if(id==SchneiderPerson)return SchneiderFach;if(id!=WegmacherPerson&&id!=BrueckenbauerPerson||!g.Bruch)return null;foreach(var a in Wegleute.leute)if(a.id==id)return a;return null;}

 // ------------------------------------------------ Regeln der drei Schäden
 void StoerungWegleuteRegeln(){
  stoerungsRegeln[StoerungSchlamm]=new StoerungsRegel{art=StoerungSchlamm,titel="Ein Schlammloch im Fahrweg",reichweite=2.8f,
   beschreibung=x=>"Der Wagen ist im Schlamm stecken geblieben. Dort müssen Knüppel in den Weg.",behoben=FlickLegen};
  stoerungsRegeln[StoerungBrueckenbau]=new StoerungsRegel{art=StoerungBrueckenbau,titel="In der nassen Senke fehlt eine Brücke",reichweite=3.2f,
   beschreibung=x=>"Nach jedem Regen steht die Senke am Fahrweg voll. Eine Bohlenbrücke würde den Wagen trocken hinüberbringen.",behoben=x=>BrueckeFertig(),abstand=(x,q)=>BrueckeAbstand(q)};
  stoerungsRegeln[StoerungBruecke]=new StoerungsRegel{art=StoerungBruecke,titel="Die Bohlenbrücke ist beschädigt",reichweite=3.2f,
   beschreibung=x=>"Auf der Brücke fehlen Bohlen. Der Wagen muss durch die nasse Senke.",behoben=x=>BrueckeFertig(),abstand=(x,q)=>BrueckeAbstand(q)};
 }
 float BrueckeAbstand(Vector2 q){var b=Wegleute.bruecke;return b.Bekannt?StammAbstand(q,b.A,b.B):1e9f;}
 // Der Wagen sitzt im weichen Boden fest: die Stelle wird gemeldet und bleibt schlecht, auch wenn er freikommt.
 void SchlammPruefen(Handelsroute r){
  if(!r.Festgefahren||r.PannenGrund!=1&&r.PannenGrund!=3||r.Festzeit<6||!WegleuteSpeicherOk||!StoerungSpeicherOk||WegfachVon(WegmacherPerson)==null)return;
  var o=Handelsposition(r);if(WegFlick(o))return;foreach(var q in stoerungen.liste)if(q.stand==1&&(q.art==StoerungSchlamm&&(q.Ort-o).sqrMagnitude<9||q.art==StoerungBrueckenbau&&BrueckeAbstand(o)<3))return;
  if(wegleute.bruecke.stand==0&&BrueckeAbstand(o)<3){BrueckeMelden(StoerungBrueckenbau,"Wagen in der Senke stecken geblieben");return;}
  var x=StoerungMelden(new Stoerung{id="schlamm."+wegleute.schlammNr,art=StoerungSchlamm,x=o.x,z=o.y,beruf="wegmacher",werkzeug="schaufel",material="holz",materialMenge=1,arbeit=20,lohn=12,marktort=r.Ziel,
   ware=r.AgrarFracht>0?Wirtschaft?.buch?.FrachtDaten(r.AgrarFracht)?.Ware??"":Jagdstoffe[r.Art],ursache="Aufgeweichter Weg"});
  if(x==null)return;wegleute.schlammNr++;StoerungBemerkt(x.id,HaendlerPerson);geaendert=true;
 }
 void FlickLegen(Stoerung x){
  var l=Wegleute.flicken;if(l.Count>=48)l.RemoveAt(0);var d=Vector2.right;float nah=36;
  if(Markt.routen.Count>0&&Markt.routen[0].Weg is List<Vector2> w)for(int i=1;i<w.Count;i++){float e=StammAbstand(x.Ort,w[i-1],w[i]);if(e<nah&&(w[i]-w[i-1]).sqrMagnitude>.0001f){nah=e;d=(w[i]-w[i-1]).normalized;}}
  l.Add(new Wegflick{x=x.x,z=x.z,dx=d.x,dz=d.y,seit=FolgenZeit});geaendert=true;
 }
 public bool WegFlick(Vector2 q){if(wegleute==null)return false;foreach(var x in wegleute.flicken)if((x.Ort-q).sqrMagnitude<FlickWeite*FlickWeite)return true;return false;}
 public bool WegBefestigt(Vector2 q)=>wegleute!=null&&(WegFlick(q)||wegleute.bruecke.Traegt(q));
 public bool BrueckeTraegt(Vector2 q)=>wegleute!=null&&wegleute.bruecke.Traegt(q);
 // Über die Lücke fährt niemand.
 bool BrueckeSperrt(Vector2 q){var b=wegleute?.bruecke;return b!=null&&b.stand==3&&b.Lage(q,out float t,out float v)&&Mathf.Abs(v)<Wegbruecke.Halb+.4f&&Mathf.Abs(t-.5f)*Vector2.Distance(b.A,b.B)<.9f;}

 // ------------------------------------------------ Brücke
 void BrueckeMessen(){var b=wegleute.bruecke;if(!b.Bekannt||!g.Bruch){g.bruecke=null;return;}g.bruecke=null;b.ha=g.Hoehe(b.A);b.hb=g.Hoehe(b.B);b.gemessen=true;g.bruecke=b;}
 // Sucht auf der wirklich gefahrenen Strecke die tiefste gerade Senke in Dorfnähe. Der grobe Gang in Meterschritten sagt nur,
 // wo der Boden durchhängt; Anfang und Länge werden dort fein bestimmt. Vorher entschied ein halber Zentimeter, ob es die Brücke gab.
 bool BrueckeSuchen(Handelsroute r){
  if(r?.Weg==null||r.Weg.Count<2||WagenTiefe==null)return false;float lang=HandelswegLaenge(r),best=.32f;if(lang<16)return false;var dorf=MarktPosition(0);Vector2 von=default,bis=default;
  var mulden=new List<(float tief,float d)>();
  for(float d=6;d<lang-14;d+=1){Vector2 a=HandelspositionBei(r,d/lang);if((a-dorf).sqrMagnitude>2500)continue;float tief=0;
   foreach(float l in new[]{7f,9f,11f}){var e=HandelspositionBei(r,(d+l)/lang);if((e-a).magnitude<l*.95f)continue;float ha=g.Hoehe(a),he=g.Hoehe(e);for(int n=2;n<12;n+=2)tief=Mathf.Max(tief,Mathf.Lerp(ha,he,n/12f)-g.Hoehe(Vector2.Lerp(a,e,n/12f)));}
   if(tief>.2f)mulden.Add((tief,d));}
  mulden.Sort((a,b)=>a.tief!=b.tief?b.tief.CompareTo(a.tief):a.d.CompareTo(b.d));if(mulden.Count>12)mulden.RemoveRange(12,mulden.Count-12);
  foreach(var m in mulden)for(int s=-2;s<2;s++){float d=m.d+s*.25f;Vector2 a=HandelspositionBei(r,d/lang);
   for(float l=7;l<=11;l+=1){var e=HandelspositionBei(r,(d+l)/lang);if((e-a).magnitude<l*.95f)continue;float ha=g.Hoehe(a),he=g.Hoehe(e),sag=0,uber=0,neben=0;
    for(int n=1;n<12;n++){float t=n/12f;var q=Vector2.Lerp(a,e,t);float x=Mathf.Lerp(ha,he,t)-g.Hoehe(q);sag=Mathf.Max(sag,x);uber=Mathf.Max(uber,-x);neben=Mathf.Max(neben,StammAbstand(HandelspositionBei(r,(d+l*t)/lang),a,e));}
    if(uber>.10f||neben>.5f||sag<=best||!BrueckePlatz(a,e)||!WagenRollt(a,e))continue;best=sag;von=a;bis=e;}}
  if(best<=.32f)return false;var b=wegleute.bruecke;b.ax=von.x;b.az=von.y;b.bx=bis.x;b.bz=bis.y;BrueckeMessen();geaendert=true;return true;
 }
 // Werkplätze, Höfe und Standplätze bleiben frei von Deck und Böschung.
 bool BrueckePlatz(Vector2 a,Vector2 b){
  const float rand=Wegbruecke.Halb+Wegbruecke.Boeschung;
  if(Dorfkette!=null)for(int i=0;i<KettenRegel.Anzahl;i++)if(StammAbstand(Dorfkette.Platz(i),a,b)<KettenRegel.Radius[i]+rand||StammAbstand(Dorfkette.Stand(i),a,b)<rand+.4f)return false;
  if(Wirtschaft!=null)for(int i=0;i<3;i++)if(StammAbstand(Wirtschaft.Platz(i),a,b)<rand+1.6f)return false;
  foreach(var id in dorfIds){var o=DorfArbeitsort(id);if(o.HasValue&&StammAbstand(o.Value,a,b)<rand+.4f)return false;}return true;
 }
 Stoerung BrueckeMelden(string art,string ursache){
  var b=wegleute.bruecke;if(!b.Bekannt)return null;bool neu=art==StoerungBrueckenbau;
  var x=StoerungMelden(new Stoerung{id="bruecke."+b.nr,art=art,x=b.Mitte.x,z=b.Mitte.y,beruf="brueckenbauer",werkzeug="axt",material="holz",materialMenge=neu?4:1,arbeit=neu?60:25,lohn=neu?30:15,ursache=ursache});
  if(x==null)return null;b.nr++;if(neu)b.stand=1;geaendert=true;return x;
 }
 void BrueckeFertig(){var b=wegleute.bruecke;b.stand=2;b.zustand=1;BrueckeMessen();geaendert=true;}
 public bool BrueckeSchaden(string ursache){
  var b=Wegleute.bruecke;if(b.stand!=2)return false;foreach(var r in Markt.routen)if(b.Lage(Handelsposition(r),out _,out _))return false;
  b.stand=3;if(BrueckeMelden(StoerungBruecke,ursache)!=null)return true;b.stand=2;return false;
 }
 public Stoerung BrueckenAuftrag{get{foreach(var x in Stoerungen.liste)if(x.stand==1&&(x.art==StoerungBrueckenbau||x.art==StoerungBruecke))return x;return null;}}

 // ------------------------------------------------ Tagwerk
 void WegleuteTick(float dt){
  if(!g.Bruch||probe||dt<=0||Dorf==null||Folgen==null||Wirtschaft?.buch==null||Wirtschaft.x?.Length!=3||Wirtschaft.z?.Length!=3)return;var d=Wegleute;if(!WegleuteSpeicherOk||(wegleuteTakt-=dt)>0)return;wegleuteTakt=1;
  if(d.leute.Count<2&&(wegleuteSuche-=1)<=0)WegleuteAnsiedeln();
  float tag=TalfaunaTal.TagLaenge;d.flicken.RemoveAll(q=>FolgenZeit-q.seit>FlickTage*tag);var b=d.bruecke;var r=Markt.routen.Count==1?Markt.routen[0]:null;
  if(!b.Bekannt){if(r!=null&&r.Weg!=null&&(r.Start==0&&r.Ziel==1||r.Start==1&&r.Ziel==0)&&r.HandelsNr!=brueckeGesucht){brueckeGesucht=r.HandelsNr;BrueckeSuchen(r);}return;}
  {var bau=b.stand==1?BrueckenAuftrag:null;b.bohlen=bau==null||bau.arbeit<=0?0:Mathf.FloorToInt(12*bau.geleistet/bau.arbeit);}
  if(b.stand==1&&BrueckenAuftrag==null)b.stand=0;if(b.stand==3&&BrueckenAuftrag==null)BrueckeFertig();
  if(b.stand==0&&WagenBoden!=null){var o=WagenBoden(b.Mitte);if(o.y>.55f||o.z>.2f||WagenTiefe!=null&&WagenTiefe(b.Mitte)>25)BrueckeMelden(StoerungBrueckenbau,"Nasse Senke am Fahrweg");}
  if(b.stand!=2)return;bool drauf=r!=null&&b.Traegt(Handelsposition(r));b.zustand=Mathf.Max(0,b.zustand-1/(25*tag)-(drauf?.004f:0));if(b.zustand<.35f)BrueckeSchaden("Morsche Bohlen");
 }
 int brueckeGesucht=-1;
 void BrueckeSturm(){var b=Wegleute.bruecke;if(b.stand==2)b.zustand=Mathf.Max(0,b.zustand-.3f);}
 // Je Sekunde eine Person und höchstens eine lange Wegsuche: die Liste der Plätze ist nach Eignung sortiert.
 readonly List<Vector2> wegleutePlaetze=new List<Vector2>();string wegleuteFuer="";
 void WegleuteAnsiedeln(){
  string id=wegleute.leute.Exists(a=>a.id==WegmacherPerson)?BrueckenbauerPerson:WegmacherPerson;Vector2? anker=null;foreach(var x in new[]{FeldPerson,SchmiedPerson.Id,WirtPerson.Id,MuellerPerson})if(!anker.HasValue)anker=DorfOrt(x);if(!anker.HasValue)return;
  if(wegleuteFuer!=id){wegleuteFuer=id;wegleutePlaetze.Clear();var m=MarktPosition(0);for(float r=4;r<=17;r+=1)for(int i=0;i<24;i++)wegleutePlaetze.Add(m+Richtung(i*Mathf.PI/12)*r);
   float Wert(Vector2 q)=>Mathf.Abs(Vector2.Distance(q,m)-8)+.12f*Vector2.Distance(q,anker.Value);wegleutePlaetze.Sort((a,b)=>Wert(a).CompareTo(Wert(b)));}
  while(wegleutePlaetze.Count>0){var q=wegleutePlaetze[0];wegleutePlaetze.RemoveAt(0);if(!WegleutePlatz(q))continue;
   dorfSuchen=0;dorfRechnet=false;dorfTaktLetzt=null;bool da=DorfPfad(anker.Value,q,new List<Vector2>());if(dorfRechnet){dorfRechnet=false;wegleutePlaetze.Insert(0,q);}if(!da)return;wegleute.leute.Add(new Wegfach{id=id,x=q.x,z=q.y,ax=q.x,az=q.y});geaendert=true;return;}
  Ablauf.Log("Wegleute: kein freier Standplatz für "+DorfName(id));wegleuteFuer="";wegleuteSuche=60;
 }
 bool WegleutePlatz(Vector2 q){
  if(!BotPunkt(q)||!g.Frei(q,.7f,Offen)||g.strasse!=null&&g.strasse.Fahrbahn(q,1.5f)||StoerungRouteNahe(q,1.7f)||(q-HaendlerStandort()).sqrMagnitude<16)return false;
  if(Wirtschaft!=null)for(int i=0;i<3;i++)if((Wirtschaft.Platz(i)-q).sqrMagnitude<9)return false;
  if(Dorfkette!=null)for(int i=0;i<KettenRegel.Anzahl;i++)if((Dorfkette.Platz(i)-q).sqrMagnitude<(KettenRegel.Radius[i]+1.2f)*(KettenRegel.Radius[i]+1.2f)||(Dorfkette.Stand(i)-q).sqrMagnitude<4)return false;
  foreach(var id in dorfIds){foreach(var o in new[]{DorfOrt(id),DorfArbeitsort(id)})if(o.HasValue&&(o.Value-q).sqrMagnitude<6.25f)return false;}return true;
 }
 // Kontrollgang: abwechselnd Fahrweg, Flickstellen und Senke. Was unterwegs auffällt, sehen sie selbst (StoerungTick).
 bool WegleuteGang(DorfPerson a,Vector2 ort){
  var f=WegfachVon(a.id);if(f==null||a.id==SchneiderPerson||!DorfArbeitszeit(a.id)||!DorfTaktFrei(a.id+".gang",a.id==WegmacherPerson?45:90))return false;var ziele=new List<Vector2>();var b=wegleute.bruecke;
  if(b.Bekannt)ziele.Add(b.A);if(a.id==WegmacherPerson){foreach(var q in wegleute.flicken)ziele.Add(q.Ort);if(g.strasse!=null){Vector2 alt=default;bool erst=true;for(int i=0;i<g.strasse.Punkte;i++){var q=g.strasse.Punkt(i);if((q-f.Arbeitsort).sqrMagnitude<2500&&(erst||(q-alt).sqrMagnitude>196)){ziele.Add(q);alt=q;erst=false;}}}}
  if(ziele.Count==0)return false;var ziel=ziele[f.gang%ziele.Count];bool los=DorfZiel(a,ort,ziel,1.9f,Dorfzweck.Nachsehen,"weg",a.id==WegmacherPerson?"Geht den Fahrweg ab":"Prüft die Senke am Fahrweg");if(!dorfRechnet)f.gang=(f.gang+1)%100000;return los;
 }
 string WegleuteBefund(string id){foreach(var x in Stoerungen.liste)if(x.stand==1&&(x.art==StoerungWegstamm||x.art==StoerungSchlamm||x.art==StoerungBrueckenbau||x.art==StoerungBruecke)&&StoerungWeiss(id,x))return StoerungTitel(x)+". Das muss gerichtet werden.";return "Hier kommt der Wagen gut durch.";}
}
}
