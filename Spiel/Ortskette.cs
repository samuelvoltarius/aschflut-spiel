using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Dorfkette: Holz -> Holzkohle, Erz + Kohle -> Eisen -> Werkzeug und Waffen.
// Fünf Handwerker mit eigenem Betrieb. Alle Mengen und alles Geld stehen nur im Wirtschaftsbuch
// (Ortswirtschaft); hier liegen Orte, Wege, Arbeitsfortschritt und Gründe. Ware auf dem Weg liegt
// im Buch auf dem Personenkonto des Trägers, sie ist also jederzeit genau einmal vorhanden.
// Gearbeitet wird in Spielstunden, die Regeln gelten für Bewohner und Spieler gleich.
[Serializable] public sealed class KettenBaum {public float x,z,hoehe;public int gefaellt;public bool geworfen;public Vector2 P=>new Vector2(x,z);} // gefaellt: 0 steht, sonst Buchtag+1, -1 unerreichbar
[Serializable] public sealed class KettenPerson {
 public string id,betrieb,beruf,rezept="",ware="",ziel="",grund="";
 public int platz,tat,stufe,index,menge,baum=-1,hungerTage,essenTag=-1,versuche,satt,platzNot,ueberTag=-1,schuhTag=-1;
 public float x,z,zielX,zielZ,fortschritt,dauer,stillstand,warte,nutzung;
 public List<Vector2> weg=new List<Vector2>();
 public bool karre; // schiebt die Schubkarre: hin mit Ware, zurück leer
 [NonSerialized] public Vector2 gangZiel; [NonSerialized] public float gangZeit,gangFrist; [NonSerialized] public List<Vector2> karrenWeg; [NonSerialized] public int karrenStelle; // wie lange der Gang schon dauert und höchstens dauern darf
 public Vector2 Ort=>new Vector2(x,z);public Vector2 Ziel=>new Vector2(zielX,zielZ);
}
[Serializable] public sealed class KettenMeldung {public float zeit;public string text;}
[Serializable] public sealed class KettenStand {
 public int version=1,erz=KettenRegel.ErzStart,meilerHolz,hofTag,wacheTag,fische=KettenRegel.FischStart,naturTag=-1,unglueckTakt=-1,abgaben,dienstlohn,armentisch,fischSchuld,naturTakt=-1;public float muehlenSchaden,boden=.5f,truebung;public List<KettenAuftrag> auftraege=new List<KettenAuftrag>();public int auftragFolge,saatNot,werkAuftrag,ueberstunden;public int[] notSeit=new int[0],geraetSeit=new int[0];public float[] geraete=new float[0];public List<string> folgen=new List<string>();public List<KettenLehrling> lehrlinge=new List<KettenLehrling>();public int lehrFolge,lehrTag=-1,meister;public List<KettenFachkraft> fachkraefte=new List<KettenFachkraft>();public int[] acker=new int[KettenRegel.Streifen];public float[] kornArbeit=new float[2];
 public float grubenWasser,meiler,meilerDauer,spielerNutzung; // meiler: verbrannte Stunden, meilerDauer>0 heißt: er brennt
 public float[] fwx=new float[0],fwz=new float[0]; // gefundener Weg des Fischers zum Becken
 public float[] px=new float[KettenRegel.Anzahl],pz=new float[KettenRegel.Anzahl],sx=new float[KettenRegel.Anzahl],sz=new float[KettenRegel.Anzahl];public float waben=ZeidelRegel.WabenStart,licht; // waben: Honig in den Beuten; licht: Brennstunden des Wachslichts
 public List<KettenPerson> leute=new List<KettenPerson>();
 public List<KettenBaum> baeume=new List<KettenBaum>();public List<MausStand> maeuse=new List<MausStand>();public int mausKorn,mausMehl;
 public List<KettenMeldung> meldungen=new List<KettenMeldung>();
 public Vector2 Platz(int i)=>new Vector2(px[i],pz[i]);public Vector2 Stand(int i)=>new Vector2(sx[i],sz[i]);
}
public static class KettenTat {
 public const int Frei=0,Werken=1,Faellen=2,Graben=3,Liefern=4,WerkzeugHolen=5,BrotHolen=6,Ruhe=7,Flucht=8,Schoepfen=9,Aufschichten=10,Rueck=11,Ernten=12,Saeen=13,Fischen=14,Richten=15,MaterialHolen=16,Helfen=17;
 static readonly string[] namen={"wartet","arbeitet","fällt einen Baum","bricht Erz","liefert","holt neues Werkzeug","holt Brot","ist in der Hütte","bringt sich in Sicherheit","schöpft Wasser aus der Grube","schichtet den Meiler auf","geht zurück","erntet Korn","bestellt den Acker","fischt","repariert","holt Material","hilft dem Meister"};
 public static string Name(int t)=>t>=0&&t<namen.Length?namen[t]:"";
}
public static class KettenRegel {
 public const int Holzplatz=0,Meiler=1,Grube=2,Ofen=3,Schmiede=4,Acker=5,Fischer=6,Imker=7,Gerber=8,Anzahl=9,Streifen=5,StreifenSaat=4,Saatreserve=20,FischStart=140,FischMax=160,ErzStart=2400,GlockenerzJe=60,MeilerMal=3,BaumJahr=Weltzeit.JahrTage;
 public const string Forst="dorf.forst",Koehlerei="dorf.koehlerei",Erzgrube="dorf.erzgrube",Huette="dorf.huette",Schmiedehof="dorf.schmiede",Wache="dorf.wache",Ackerhof="dorf.acker",Fischerei="dorf.fischerei",Haushalt="dorf.haushalt",Imkerei="dorf.imkerei",Gerberei="dorf.gerberei";
 public const string PForst="kette.holzfaeller",PKoehler="kette.koehler",PHauer="kette.hauer",PHuette="kette.schmelzer",PBauer="kette.bauer",PFischer="kette.fischer",PImker="kette.imker",PGerber="kette.gerber";
 public const float WerkzeugStunden=40,Tempo=1.3f;
 public static readonly string[] Betriebe={Forst,Koehlerei,Erzgrube,Huette,Schmiedehof,Ackerhof,Fischerei,Imkerei,Gerberei};
 public static readonly string[] Betriebsart={"forst","koehlerei","erzgrube","schmiede","schmiede","acker","fischerei","imkerei","gerberei"};
 public static readonly string[] Personen={PForst,PKoehler,PHauer,PHuette,SchmiedPerson.Id,PBauer,PFischer,PImker,PGerber};
 public static readonly string[] Berufe={"holzfaeller","koehler","bergmann","schmelzer","schmied","ackerbauer","fischer","imker","gerber"};
 public static readonly string[] Ortsname={"Holzplatz","Kohlenmeiler","Erzgrube","Schmelzofen","Schmiede","Acker","Fischplatz","Imkerei","Gerberei"};
 public static readonly string[] Waren={"holz","holzkohle","eisenerz","eisen","werkzeug","getreide","fisch","honig","leder"};
 public static readonly float[] Radius={1.5f,1.75f,2.1f,1.0f,.8f,2.7f,.5f,1.6f,1.6f};
 // Vorrat, ab dem ein Betrieb nicht weiter auf Halde arbeitet.
 public static readonly int[] Halde={24,10,18,6,3,60,12,12,8};
 // Lieferungen: Verkäufer, Ware, Käufer, Sollbestand beim Käufer, kleinste und größte Fuhre.
 public struct Fuhre{public int von;public string ware,an;public int soll,min,max;}
 public static readonly Fuhre[] Fuhren={
  new Fuhre{von=0,ware="holz",an="dorf.baecker",soll=8,min=2,max=8},
  new Fuhre{von=0,ware="holz",an=Schmiedehof,soll=4,min=2,max=4},
  new Fuhre{von=0,ware="holz",an=Koehlerei,soll=16,min=8,max=12},
  new Fuhre{von=1,ware="holzkohle",an=Schmiedehof,soll=3,min=1,max=3},
  new Fuhre{von=1,ware="holzkohle",an=Huette,soll=6,min=2,max=6},
  new Fuhre{von=2,ware="eisenerz",an=Huette,soll=9,min=3,max=9},
  new Fuhre{von=3,ware="eisen",an=Schmiedehof,soll=6,min=1,max=4},
  new Fuhre{von=0,ware="holz",an="dorf.muehle",soll=2,min=2,max=2},
  new Fuhre{von=5,ware="getreide",an="dorf.muehle",soll=9,min=3,max=9},
  new Fuhre{von=6,ware="fisch",an="dorf.baecker",soll=12,min=4,max=10},
  new Fuhre{von=7,ware="wachs",an=Erzgrube,soll=2,min=1,max=2},
  new Fuhre{von=7,ware="honig",an=Haushalt,soll=2,min=1,max=2}};
 public static bool Zahl(float a,float min,float max)=>!float.IsNaN(a)&&!float.IsInfinity(a)&&a>=min&&a<=max;
 public static bool Gueltig(KettenStand k){
  if(k==null||k.version!=1||k.auftraege==null||k.auftraege.Count>40||k.auftraege.Exists(x=>x==null||x.menge<1||x.menge>50||x.lohn<0||x.stand<0||x.stand>5||x.art<0||x.art>1)||!Zahl(k.truebung,0,1)||!Zahl(k.boden,0,1)||!Zahl(k.muehlenSchaden,0,1000)||k.erz<0||k.erz>ErzStart||k.meilerHolz<0||k.meilerHolz>80||k.leute==null||k.leute.Count!=Anzahl||k.acker==null||k.acker.Length!=Streifen||k.kornArbeit==null||k.kornArbeit.Length!=2||k.fische<0||k.fische>FischMax||k.fischSchuld<0||k.fischSchuld>1000||!Zahl(k.kornArbeit[0],0,100)||!Zahl(k.kornArbeit[1],0,100)||k.baeume==null||k.baeume.Count>160||k.meldungen==null||k.meldungen.Count>24)return false;
  if(!Zahl(k.waben,0,100)||!Zahl(k.licht,0,1000)||!Zahl(k.grubenWasser,0,1)||!Zahl(k.meiler,0,1000)||!Zahl(k.meilerDauer,0,1000)||!Zahl(k.spielerNutzung,0,1000))return false;
  foreach(var f in new[]{k.px,k.pz,k.sx,k.sz}){if(f==null||f.Length!=Anzahl)return false;foreach(float v in f)if(!Zahl(v,-10000,10000))return false;}
  if(k.geraete==null||k.geraete.Length>16||k.geraetSeit==null||k.geraetSeit.Length!=k.geraete.Length||k.folgen==null||k.folgen.Count>400||k.fachkraefte==null||k.fachkraefte.Count>24||k.fachkraefte.Exists(x=>x==null||string.IsNullOrEmpty(x.id)||x.hunger<0))return false;foreach(float v in k.geraete)if(!Zahl(v,0,1))return false;
  for(int i=0;i<Anzahl;i++){var a=k.leute[i];if(a==null||a.id!=Personen[i]||a.betrieb!=Betriebe[i]||a.platz!=i||a.tat<0||a.tat>16||a.stufe<0||a.stufe>3||a.menge<0||a.menge>50||a.weg==null||a.weg.Count>2048||a.index<0||a.baum<-1||a.baum>=k.baeume.Count||!Zahl(a.x,-10000,10000)||!Zahl(a.z,-10000,10000)||!Zahl(a.zielX,-10000,10000)||!Zahl(a.zielZ,-10000,10000)||!Zahl(a.fortschritt,0,1000)||!Zahl(a.dauer,0,1000)||!Zahl(a.warte,0,1000)||!Zahl(a.nutzung,0,1000)||!Zahl(a.stillstand,0,1000))return false;
   foreach(var q in a.weg)if(!Zahl(q.x,-10000,10000)||!Zahl(q.y,-10000,10000))return false;}
  if(!LehrRegel.Gueltig(k)||!MausRegel.Gueltig(k.maeuse))return false;
  foreach(var b in k.baeume)if(b==null||!Zahl(b.x,-10000,10000)||!Zahl(b.z,-10000,10000)||!Zahl(b.hoehe,0,100))return false;
  return true;
 }
}
public sealed partial class Chronik {public string kette;}
public partial class Fahrt {
 KettenStand dkette;bool ketteGelesen;
 public bool KetteSpeicherOk{get;private set;}=true;
 public KettenStand Dorfkette{get{
  if(!ketteGelesen&&s!=null){ketteGelesen=true;
   if(!string.IsNullOrEmpty(s.kette)){KettenStand x=null;try{x=JsonUtility.FromJson<KettenStand>(s.kette);}catch(Exception){}
    Kettennachzug.Auffuellen(x);if(KettenRegel.Gueltig(x))dkette=x;else{KetteSpeicherOk=false;Ablauf.Log("Dorfkette nicht lesbar; der gespeicherte Text bleibt erhalten.");}}}
  return dkette;}}
 public void KetteSichern(){if(KetteSpeicherOk&&dkette!=null)s.kette=JsonUtility.ToJson(dkette);}
 public KettenPerson KettePerson(string id){if(Dorfkette!=null)foreach(var a in dkette.leute)if(a.id==id)return a;return null;}
 Ortswirtschaft KBuch=>Wirtschaft?.buch;
 // Die Szene zeigt Personen und Hindernisse. Ohne sie laufen dieselben Regeln mit Luftlinien weiter.
 bool KetteSzene=>g.Bruch&&!probe&&!KetteFern;
 bool KetteOhne=>KetteFern||!g.Bruch;
 [NonSerialized] public bool KetteFern; // Wirtschaft läuft, während das Gebiet nicht gezeigt wird
 [NonSerialized] public Vector4 KetteWetter=new Vector4(0,14,0,1);
 public bool KetteFehlt(int i)=>dkette==null||dkette.px[i]==0&&dkette.pz[i]==0;
 void KetteMelde(string t){var l=dkette.meldungen;if(l.Count>0&&l[l.Count-1].text==t)return;while(l.Count>=16)l.RemoveAt(0);l.Add(new KettenMeldung{zeit=k.zeit,text=t});}

 // ------------------------------------------------ Einrichtung: höchstens ein Suchring je Bild
 int kettePlatz=-1,ketteRing,ketteLauf,ketteTeil;readonly int[] ketteNein=new int[10];KettenStand ketteNeu;Vector2 ketteStart;float ketteWarte;
 // 0 passt, sonst der Grund der Ablehnung (für das Protokoll).
 int KetteGelaende(int i,Vector2 q,bool streng){
  float r=KettenRegel.Radius[i];
  // Das Freiraumraster kennt nur Abstände bis rund 2 m: große Plätze aus kleineren Kreisen prüfen.
  if(!g.Frei(q,Mathf.Min(r,1.1f),Offen,true))return 1;if(r>1.1f)for(int w=0;w<12;w++)if(!g.Frei(q+Richtung(w*Mathf.PI/6)*(r-.55f),.55f,Offen,true)||r>2.2f&&!g.Frei(q+Richtung(w*Mathf.PI/6)*(r*.5f),.6f,Offen,true))return 1;if(Wasserreise.Tiefe(g,q)>.02f)return 2;if(!Siedlungen.WirtschaftPlatzFrei(this,q,r+.3f))return 3;
  if(g.strasse!=null&&g.strasse.Fahrbahn(q,r+.6f))return 4;
  foreach(var x in g.shrines)if(x!=null&&(x.P-q).sqrMagnitude<(r+3)*(r+3))return 5;
  for(int j=0;j<3;j++)if((Wirtschaft.Platz(j)-q).sqrMagnitude<(r+3)*(r+3))return 5;
  float haus=r+(i==KettenRegel.Meiler?9:6);for(int j=0;j<HausAnzahl;j++)if((HausOrt[j]-q).sqrMagnitude<haus*haus)return 6;
  var stand=ketteNeu??dkette;for(int j=0;j<KettenRegel.Anzahl;j++)if(j!=i&&(stand.px[j]!=0||stand.pz[j]!=0)){float d=r+KettenRegel.Radius[j]+(i==KettenRegel.Imker&&(j==KettenRegel.Meiler||j==KettenRegel.Ofen)?10:2.6f);if((stand.Platz(j)-q).sqrMagnitude<d*d)return 7;}
  float tief=1e9f,hoch=-1e9f;for(int w=0;w<8;w++){float h=g.Hoehe(q+Richtung(w*Mathf.PI/4)*r);tief=Mathf.Min(tief,h);hoch=Mathf.Max(hoch,h);}
  if(hoch-tief>(streng?.45f:.9f))return 8;
  if(i==KettenRegel.Holzplatz&&streng&&!KetteBaum(q,11).HasValue)return 9;
  return 0;
 }
 // Den ganzen Hain nur einmal durchgehen und dann in der Liste suchen, statt je Prüfpunkt den ganzen Hain.
 List<Vector3> ketteHain;public Func<Vector2,float,List<Vector3>> BaeumeSuchen;
 Vector3? KetteBaum(Vector2 q,float r){
  ketteHain??=BaeumeSuchen(ketteStart,170);Vector3? best=null;float d=r*r;foreach(var b in ketteHain){float x=b.x-q.x,z=b.y-q.y,l=x*x+z*z;if(l<=d&&(best==null||l<d)){d=l;best=b;}}return best;
 }
 public float KetteZeit,KetteZeitSpitze,KetteRechenSpitze;public int KetteUeber16; // Zeit der Kette in ms: Uhr und reine Rechenzeit
 public float KetteSuchzeit; // längster eigener Suchschritt in ms
 bool KetteStandplatz(int i,Vector2 q,out Vector2 stand){
  stand=default;float r=KettenRegel.Radius[i]+.55f;float zu=Winkel(ketteStart-q);
  for(int j=0;j<16;j++){stand=q+Richtung(zu+(j%2==0?1:-1)*((j+1)/2)*Mathf.PI/8)*r;if(BotPunkt(stand))return true;}return false;
 }
 // Liefert true, wenn alles steht. Alte Spielstände bekommen die Handwerker beim ersten Besuch genauso.
 bool KetteEinrichten(float dt){
  if(!KetteSzene||!KetteSpeicherOk||KBuch==null||!KBuch.Eroeffnet||Schmied==null||BaeumeSuchen==null||k.gefahr>0)return false;
  if((ketteWarte-=dt)>0)return false;
  if(kettePlatz<0){int fehl=0;ketteHain=null;ketteNeu=new KettenStand();ketteStart=g.Nahe(MarktPosition(0),.38f,Offen,MarktPosition(0),22);kettePlatz=0;ketteRing=ketteLauf=ketteTeil=0;
   var sm=Schmied.Arbeitsort;Vector2 lager=default;bool ok=false;
   for(float r=1.9f;r<5&&!ok;r+=.5f)for(int j=0;j<16&&!ok;j++){var q=sm+Richtung(j*Mathf.PI/8)*r;if(!g.Frei(q,.7f,Offen,true)||g.strasse!=null&&g.strasse.Fahrbahn(q,.9f))continue;bool frei=true;foreach(var x in g.shrines)if(x!=null&&(x.P-q).sqrMagnitude<2.6f)frei=false;if(!frei)continue;ketteNeu.px[4]=q.x;ketteNeu.pz[4]=q.y;if(!KetteStandplatz(4,q,out lager))continue;int da=fehl<3?DorfPfadStand(ketteStart,lager,new List<Vector2>()):BotDirekt(ketteStart,lager)?1:0;if(da<0){kettePlatz=-1;return false;}ok=da>0;if(!ok)fehl++;}
   if(!ok){kettePlatz=-1;ketteWarte=20;return false;}
   ketteNeu.sx[4]=lager.x;ketteNeu.sz[4]=lager.y;return false;}
  if(kettePlatz==5){KetteFischplatz();return false;}
  if(kettePlatz<5){
   int i=new[]{3,1,2,0,5}[kettePlatz];Vector2 mitte=i==3?ketteNeu.Platz(4):ketteStart;
   float von=i==3?7:i==1?20:i==2?22:i==5?12:16,bis=i==3?40:80;float radius=von+ketteRing*3;
   if(radius>bis){if(++ketteLauf>1){if(i==5){Ablauf.Log("Dorfkette: kein Platz für Acker, Ablehnungen "+string.Join("/",ketteNein));kettePlatz++;ketteRing=ketteLauf=ketteTeil=0;return false;}kettePlatz=-1;ketteWarte=60;Ablauf.Log("Dorfkette: kein Platz für "+KettenRegel.Ortsname[i]+", Ablehnungen "+string.Join("/",ketteNein));Array.Clear(ketteNein,0,10);}else ketteRing=0;ketteTeil=0;return false;}
   // Ein Wegtest je Bild; der Ring merkt sich, wo er stehen geblieben ist.
   int teile=Mathf.CeilToInt(radius*1.3f);
   for(int stueck=0;ketteTeil<teile;stueck++){if(stueck==12&&!DorfSucheAmStueck)return false;var q=mitte+Richtung((ketteTeil+++.37f*ketteRing)*2*Mathf.PI/teile)*radius;int nein=KetteGelaende(i,q,ketteLauf==0);if(nein>0){ketteNein[nein]++;continue;}
    int da=KetteStandplatz(i,q,out var stand)?DorfPfadStand(ketteStart,stand,new List<Vector2>()):0;if(da<0){ketteTeil--;return false;}if(da==0){ketteNein[0]++;return false;}
    ketteNeu.px[i]=q.x;ketteNeu.pz[i]=q.y;ketteNeu.sx[i]=stand.x;ketteNeu.sz[i]=stand.y;kettePlatz++;ketteRing=ketteLauf=ketteTeil=0;Array.Clear(ketteNein,0,10);return false;}
   ketteTeil=0;ketteRing++;return false;
  }
  if(kettePlatz<39){ // Waldstück rund um den Holzplatz, eine Reihe je Bild
   int z=kettePlatz-6;var m=ketteNeu.Platz(0);for(int ix=-16;ix<=16;ix++){var q=m+new Vector2(ix,z-16)*2.6f;var b=KetteBaum(q,1.9f);if(!b.HasValue||ketteNeu.baeume.Count>=150)continue;
    var o=new Vector2(b.Value.x,b.Value.y);if(b.Value.z<4||(o-m).sqrMagnitude<12)continue;bool weg=false;foreach(var x in ketteNeu.baeume)if((x.P-o).sqrMagnitude<.04f){weg=true;break;}
    for(int j=0;j<HausAnzahl&&!weg;j++)if((HausOrt[j]-o).sqrMagnitude<81)weg=true;if(!weg)ketteNeu.baeume.Add(new KettenBaum{x=o.x,z=o.y,hoehe=b.Value.z});}
   kettePlatz++;return false;
  }
  var w=KBuch;int[] geld={110,110,110,200,240,140,90};
  for(int i=0;i<7;i++){
   if(w.Akt(KettenRegel.Betriebe[i])==null&&!w.Zuziehen(KettenRegel.Betriebe[i],KettenRegel.Betriebsart[i],KettenRegel.Personen[i],geld[i],i==0||i==2||i==1?1:0,i==5?1:2)){Ablauf.Log("Dorfkette: "+KettenRegel.Betriebe[i]+" "+w.Grund);kettePlatz=-1;ketteWarte=120;return false;}
   ketteNeu.leute.Add(new KettenPerson{id=KettenRegel.Personen[i],betrieb=KettenRegel.Betriebe[i],beruf=KettenRegel.Berufe[i],platz=i,x=ketteNeu.sx[i],z=ketteNeu.sz[i],essenTag=w.Tag,warte=1+i});
  }
  if(w.Akt(KettenRegel.Wache)==null)w.Akteur(KettenRegel.Wache,2,0,1,"wachstube","dorf");
  // Der Schmied ist ein gelernter Meister: Waffen verlangen Stufe 3, Werkzeug Stufe 2.
  int fehlt=3*BerufXpProStufe-(Berufsstufe(SchmiedPerson.Id,"schmied")-1)*BerufXpProStufe;if(fehlt>0)BerufLernen(SchmiedPerson.Id,"schmied",fehlt);
  ketteNeu.baeume.Sort((a,b)=>(a.P-ketteNeu.Platz(0)).sqrMagnitude.CompareTo((b.P-ketteNeu.Platz(0)).sqrMagnitude));
  if(ketteNeu.px[5]!=0||ketteNeu.pz[5]!=0){
   // Die Bäuerin bringt Saatgut und Mundvorrat mit; ihre Streifen stehen unterschiedlich hoch.
   w.Mitbringen(KettenRegel.Ackerhof,"saatgut",KettenRegel.Streifen*KettenRegel.StreifenSaat);w.Mitbringen(KettenRegel.Ackerhof,"getreide",60);int[] alter={8,7,5,3,1};
   for(int i=0;i<KettenRegel.Streifen;i++)ketteNeu.acker[i]=w.Altfeld(KettenRegel.Ackerhof,KettenRegel.StreifenSaat,alter[i]);}
  for(int i=0;i<7;i++)w.Mitbringen(KettenRegel.Personen[i],"brot",1);for(int i=7;i<KettenRegel.Anzahl;i++)ketteNeu.leute.Add(Kettennachzug.Person(i));
  ketteNeu.hofTag=ketteNeu.wacheTag=w.Tag;dkette=ketteNeu;ketteNeu=null;ketteHain=null;kettePlatz=-1;KetteHindernisse();KarrenRaumVergessen();g.suche?.Erneuern();
  KetteMelde("Holzfäller, Köhler, Hauer, Schmelzer, Bäuerin und Fischer haben sich niedergelassen.");geaendert=true;return true;
 }
 // Meiler, Ofen, Stapel und Grube stehen Gespannen und Fußgängern im Weg.
 public void KetteHindernisse(){if(Dorfkette==null||!g.Bruch)return;for(int i=0;i<6;i++)if(i!=5&&!KetteFehlt(i))KarrenScheibeDazu(dkette.Platz(i),KettenRegel.Radius[i],false,true);for(int i=KettenRegel.Imker;i<KettenRegel.Anzahl;i++)if(!KetteFehlt(i))KetteHindernisseAn(i);}
 // Beim Aufbau der Szene: gefällte Bäume fehlen, nach einem Spieljahr ist der Bestand nachgewachsen.
 public void KetteWald(Action<Vector2> weg){if(Dorfkette==null||KBuch==null)return;foreach(var b in dkette.baeume){if(b.gefaellt>0&&KBuch.Tag-(b.gefaellt-1)>=KettenRegel.BaumJahr)b.gefaellt=0;if(b.gefaellt>0)weg(b.P);}}

 // ------------------------------------------------ Takt
 // Nur für die Messreihe: 1 = die Betriebe außerhalb des Dorfs stehen still, 2 = alle, 3 = alle, aber sie kaufen unterwegs Essen.
 // Gegessen wird sonst nur aus dem eigenen Vorrat.
 internal int KetteRuht{get;set;}
 void KetteTick(float dt){
  if(dt<=0||probe||KBuch==null||KBuch.Pausiert)return;
  double r0=Rechenzeit.Ms;var u=System.Diagnostics.Stopwatch.StartNew();if(Dorfkette==null){KetteEinrichten(dt);KetteSuchzeit=Mathf.Max(KetteSuchzeit,(float)u.Elapsed.TotalMilliseconds);KetteRechenMessen(r0);return;}
  float h=dt*24f/TalfaunaTal.TagLaenge;var wetter=!KetteFern&&DorfWetter!=null&&g.Bruch?DorfWetter():KetteFern?KetteWetter:KetteFernwetter(k.zeit);KetteWetter=wetter;
  if(!KetteSzene)dorfSuchen=0;KetteGeraeteAnlegen();KetteNachzug(dt);
  KetteOrte(h,wetter);KetteNatur(wetter);if(KetteRuht<2)KornTick(dt,h);
  for(int i=0;i<KettenRegel.Anzahl;i++)if(i!=4&&!KetteFehlt(i))KettePersonTick(dkette.leute[i],dt,h,wetter);if(KetteRuht==0)foreach(var x in dkette.lehrlinge)KetteLehrlingTick(x,dt,h,wetter);
  if(KetteRuht<2)KetteSchmied(dkette.leute[4],h);KetteSpielerTick(h);KetteDorfbedarf();if(KetteRuht<2){SchneiderTick(dt,h);SchmiedKundeTick();}geaendert=true;float ms=(float)u.Elapsed.TotalMilliseconds;KetteZeit+=ms;KetteZeitSpitze=Mathf.Max(KetteZeitSpitze,ms);KetteRechenMessen(r0);
 }
 void KetteRechenMessen(double r0){float ms=(float)(Rechenzeit.Ms-r0);KetteRechenSpitze=Mathf.Max(KetteRechenSpitze,ms);if(ms>16)KetteUeber16++;}
 void KetteOrte(float h,Vector4 w){
  float vor=dkette.grubenWasser;dkette.grubenWasser=Mathf.Clamp01(vor+h*(w.x>.05f?.09f*w.x:-.012f));
  if(vor<.35f&&dkette.grubenWasser>=.35f)KetteMelde("Der Regen hat die Erzgrube volllaufen lassen. Erst schöpfen, dann graben.");
  if(dkette.meilerDauer>0){
   // Nässe kühlt den Meiler, dadurch dauert die Verkohlung länger. Fertig wird er erst durch das Ziehen.
   float tempo=1-.55f*Mathf.Clamp01(w.x);dkette.meiler=Mathf.Min(dkette.meilerDauer,dkette.meiler+h*tempo);
   if(w.x>.4f)KetteMelde("Der Meiler schwelt im Regen langsamer.");
  }
 }
 // Der Hof braucht Sicheln und Spaten, die Wache Waffen. Beides verschleißt und wird aus der Dorfkasse ersetzt.
 void KetteDorfbedarf(){
  var w=KBuch;
  if(w.Tag-dkette.hofTag>=6&&w.Verbrauchen(Hof,"werkzeug",1))dkette.hofTag=w.Tag;
  if(w.Tag-dkette.wacheTag>=10&&w.Verbrauchen(KettenRegel.Wache,"waffe",1))dkette.wacheTag=w.Tag;
 }
 // Hat der Spieler Müller oder Bäcker unter Vertrag, bleibt deren nächster Lohn beim Wareneinkauf liegen.
 // Sonst ist die laufende Schicht am Ende nicht buchbar, und die Fachkraft steht für immer.
 int KetteLohnrest(string konto){var a=konto==Muehle?WirtschaftFach(MuellerPerson):konto==Baecker?WirtschaftFach(BaeckerPerson):null;return a!=null&&a.freigegeben?FachLohn:0;}
 bool KetteDorfZahlt(string konto,int betrag){
  var w=KBuch;int fehlt=betrag-w.Geld(konto);
  foreach(var q in new[]{Baecker,Muehle,Hof}){if(fehlt<=0)break;if(q==konto)continue;int n=Mathf.Min(fehlt,w.Geld(q)-20);if(n>0&&w.Uebertragen(q,konto,"",0,n))fehlt-=n;}
  return fehlt<=0;
 }
 // Abgeladen wird neben dem Arbeitsstand, damit Bringer und Handwerker nicht ineinander stehen.
 Vector2 KetteAblade(int i){
  var stand=dkette.Stand(i);if(!g.Bruch)return stand;var ab=stand-dkette.Platz(i);if(ab.sqrMagnitude<.01f)return stand;ab.Normalize();var quer=new Vector2(-ab.y,ab.x);
  foreach(float s in new[]{1f,-1f}){var q=stand+quer*(1.25f*s)+ab*.35f;if(BotPunkt(q)&&BotDirekt(stand,q))return q;}
  return stand;
 }
 Vector2 KetteLadeort(string konto){
  if(!g.Bruch&&Array.IndexOf(KettenRegel.Betriebe,konto)<0)return dkette.Stand(4); // Der Markt gehört zum entladenen Gebiet; er liegt neben der Schmiede.

  for(int i=0;i<KettenRegel.Anzahl;i++)if(KettenRegel.Betriebe[i]==konto)return KetteAblade(i);
  if(konto==SchneiderRegel.Konto)return SchneiderFach?.Ort??MarktPosition(0);
  return konto==Baecker?Wirtschaft.Platz(2):konto==Muehle?Wirtschaft.Platz(1):konto==KettenRegel.Haushalt?MarktPosition(0):konto==Hof?Wirtschaft.Platz(0):konto==KettenRegel.Wache?MarktPosition(0):dkette.Stand(0);
 }

 // ------------------------------------------------ Gehen
 bool KetteImWeg(string id,Vector2 vor,Vector2 neu){if(Dorfkette==null)return false;for(int i=KetteZahl-1;i>=0;i--){var a=KetteMann(i);if(a!=null&&a.id!=id&&!KetteDrinnen(a)&&DorfZuNah(a.Ort,vor,neu))return true;}return false;}
 // Zielwahl und Umgehen sehen dieselben Arbeiter wie der einzelne Schritt, sonst will jemand dort stehen, wo schon gearbeitet wird.
 bool KetteSteht(Vector2 q,float r,string ohne){if(Dorfkette==null)return false;for(int i=KetteZahl-1;i>=0;i--){var a=KetteMann(i);if(a!=null&&a.id!=ohne&&!KetteDrinnen(a)&&(a.Ort-q).sqrMagnitude<r*r)return true;}return false;}
 void KetteLeute(string ohne,Action<Vector2> tu){if(Dorfkette==null)return;for(int i=KetteZahl-1;i>=0;i--){var a=KetteMann(i);if(a!=null&&a.id!=ohne&&!KetteDrinnen(a))tu(a.Ort);}}
 public bool KetteDrinnen(KettenPerson a)=>a!=null&&(a.tat==KettenTat.Ruhe||a.tat==KettenTat.Flucht)&&a.stufe==2;
 bool KetteStart(KettenPerson a,int tat,Vector2 ziel,string grund){
  if(KetteSzene){
   // Am Gerät zählt der genaue Stand. Ist er besetzt, wartet man, statt daneben ins Leere zu greifen.
   if(KetteGenau(tat)&&(!BotPunkt(ziel)||DorfBesetzt(ziel,.6f,a.id))){a.platzNot++;a.warte=1.5f;a.grund="Wartet, bis der Arbeitsplatz frei ist";return false;}
   if(!BotPunkt(ziel)||DorfBesetzt(ziel,.6f,a.id)){bool ok=false;for(int j=0;j<20&&!ok;j++){var q=ziel+Richtung(j*Mathf.PI/5)*(j<10?1.3f:2.1f);if(BotPunkt(q)&&!DorfBesetzt(q,.6f,a.id)){ziel=q;ok=true;}}if(!ok)return false;}
   // Der Weg wird über mehrere Bilder gesucht; bis dahin ist er leer und die Person steht (KetteGeht).
   if(KetteWeitweg(tat)&&ketteZu.TryGetValue(a.id,out var zu)&&k.zeit<zu.bis&&zu.bis-k.zeit<=20&&zu.ziel==ziel)return false;
   dorfEilig=tat==KettenTat.Flucht;var weg=new List<Vector2>();int da=KettePfad(a.Ort,ziel,weg);dorfEilig=false;if(da==0)return false;if(da<0)weg.Clear();a.weg=weg;
  }else a.weg=new List<Vector2>{ziel};
  a.gangFrist=0;a.gangZeit=0;a.karre=tat==KettenTat.Liefern||tat==KettenTat.Rueck&&a.tat==KettenTat.Liefern;
  a.tat=tat;a.stufe=1;a.index=0;a.zielX=ziel.x;a.zielZ=ziel.y;a.grund=grund;a.stillstand=0;a.versuche=0;a.fortschritt=0;return true;
 }
 // Findet sich zu einem Käufer oder Laden kein Weg, versucht die Person 20 s lang etwas anderes.
 readonly Dictionary<string,(Vector2 ziel,float bis)> ketteZu=new Dictionary<string,(Vector2,float)>();static bool KetteWeitweg(int tat)=>tat==KettenTat.Liefern||tat==KettenTat.BrotHolen||tat==KettenTat.WerkzeugHolen||tat==KettenTat.MaterialHolen;
 static bool KetteGenau(int tat)=>tat==KettenTat.Werken||tat==KettenTat.Graben||tat==KettenTat.Schoepfen||tat==KettenTat.Aufschichten||tat==KettenTat.Fischen||tat==KettenTat.Richten;
 bool KetteGeht(KettenPerson a,float dt){
  if(a.weg.Count==0&&(a.Ort-a.Ziel).sqrMagnitude>.02f){
   if(!KetteSzene)a.weg.Add(a.Ziel);
   else{dorfEilig=a.tat==KettenTat.Flucht;int da=KettePfad(a.Ort,a.Ziel,a.weg);dorfEilig=false;if(da<=0)a.weg.Clear();if(da==0){a.versuche=5;ketteZu[a.id]=(a.Ziel,k.zeit+20);}if(da<=0)return false;a.index=0;}
  }
  while(a.index<a.weg.Count&&(a.Ort-a.weg[a.index]).sqrMagnitude<(a.index==a.weg.Count-1?.02f:.06f))a.index++;
  if(a.index>=a.weg.Count)return true;
  // Wer nur hin und her ausweicht, steht nie still und käme sonst nie an: nach dreifacher Laufzeit gilt der Weg als versperrt.
  if(KetteSzene){
   if(a.gangZiel!=a.Ziel||a.gangFrist<=0){a.gangZiel=a.Ziel;a.gangZeit=0;var q=a.Ort;float l=0;for(int i=a.index;i<a.weg.Count;i++){l+=(a.weg[i]-q).magnitude;q=a.weg[i];}a.gangFrist=20+3*l;a.karrenWeg=null;}
   if((a.gangZeit+=dt)>a.gangFrist){a.gangFrist=0;a.versuche=5;return false;}
   if(a.karre){KarrenAbstand(a);if(a.gangZeit<KarrenHalt(a))return false;if(KarreAmZiel(a))return true;}
  }
  var ort=a.Ort;float lauf=(a.tat==KettenTat.Flucht?2.4f:a.menge>0?1.1f:KettenRegel.Tempo)*dt*(1-(a.menge>0?.35f:.15f)*Mathf.Clamp01(KetteWetter.x*1.4f));
  if(!KetteSzene){while(lauf>0&&a.index<a.weg.Count){var d=a.weg[a.index]-ort;float l=d.magnitude;if(l<=lauf){ort=a.weg[a.index++];lauf-=l;}else{ort+=d/l*lauf;lauf=0;}}a.x=ort.x;a.z=ort.y;return a.index>=a.weg.Count;}
  KetteStauMerken(a);if(KetteRueckt(a,lauf))return false;
  if(DorfFest(a.id,a.weg,ref a.index,ort,dt)||a.index>=a.weg.Count)return true;
  var neu=DorfSchritt(a.id,ort,a.weg[a.index]-ort,lauf);
  if((neu-ort).sqrMagnitude<.0000005f){a.stillstand+=dt;if(a.stillstand>=2){var weg=new List<Vector2>();int da=KettePfad(ort,a.Ziel,weg);if(da>=0){a.stillstand=0;a.versuche++;}if(da>0){a.weg=weg;a.index=0;}}}else{a.stillstand=0;a.x=neu.x;a.z=neu.y;}
  return false;
 }
 public bool KetteLaeuft(KettenPerson a)=>a!=null&&(a.stufe==1||a.stufe==3)&&a.index<a.weg.Count&&a.stillstand<.3f;
 void KetteFrei(KettenPerson a,float warte,string grund){a.gangFrist=0;a.tat=KettenTat.Frei;a.stufe=0;a.fortschritt=a.dauer=0;a.warte=warte;a.grund=grund;a.weg.Clear();a.index=0;}
 void KetteZurueck(KettenPerson a,string grund){if(!KetteStart(a,KettenTat.Rueck,dkette.Stand(a.platz),grund))KetteFrei(a,4,"Weg versperrt");}

 // ------------------------------------------------ Eine Person
 void KettePersonTick(KettenPerson a,float dt,float h,Vector4 wetter){
  var w=KBuch;if(KetteRuht==3)KetteKauftOben(a);KetteEssen(a);if(KetteRuht>0)return;
  bool nacht=Weltzeit.IstNacht(k.zeit);bool sturm=wetter.x>.85f||wetter.z>.75f||wetter.w>13;
  if(a.tat!=KettenTat.Flucht&&KetteSzene&&DorfFeind(a.Ort,8.5f)!=null){if(KetteStart(a,KettenTat.Flucht,dkette.Stand(a.platz),"Ein Gegner ist in der Nähe")){DorfRufen(a.id,"gefahr");return;}}
  if(a.stufe==1){
   if(KetteGeht(a,dt)){if(KetteSzene&&KetteGenau(a.tat)&&(a.Ort-a.Ziel).sqrMagnitude>.09f){a.platzNot++;KetteFrei(a,1.5f,"Wartet, bis der Arbeitsplatz frei ist");return;}a.stufe=2;a.fortschritt=0;KetteAngekommen(a);}
   else if(a.versuche>=5){if(a.tat==KettenTat.Faellen&&a.baum>=0)dkette.baeume[a.baum].gefaellt=-1;KetteFrei(a,6,"Weg versperrt");}
   return;
  }
  if(a.stufe==2){
   if(a.tat==KettenTat.Ruhe){if(!nacht&&!sturm&&KetteTuerFrei(a))KetteFrei(a,.5f,"");return;}
   if(a.tat==KettenTat.Flucht){a.warte=Mathf.Max(0,a.warte-dt);if(a.warte<=0&&KetteTuerFrei(a))KetteFrei(a,1,"");return;}
   KetteArbeit(a,h,wetter,sturm);return;
  }
  if((a.warte-=dt)>0)return;a.warte=0;
  // Ware in den Händen geht vor: abliefern oder heimtragen.
  if(KetteTraegt(a)){KetteHeimtragen(a);return;}
  if(nacht||sturm){if(!KetteStart(a,KettenTat.Ruhe,dkette.Stand(a.platz),nacht?"Es ist Nacht":"Unwetter, die Arbeit ruht"))a.warte=5;return;}
  if(KetteSammelGang(a)||!KetteVerzichtet(a)&&KetteBrotGang(a))return;
  if(KetteWerkzeugGang(a))return;
  if(KetteFuhre(a)||KetteGerberGang(a))return;
  if(KetteSchadenGang(a))return;
  KetteWerk(a,wetter);
  // Kein Weg zum Platz, etwa durch einen gestürzten Baum: nicht in jedem Bild neu suchen, das kostet je 150 ms.
  if(a.stufe==0&&a.warte<=0){a.warte=6;a.grund="Kommt nicht zum Arbeitsplatz";}
 }
 bool KetteTraegt(KettenPerson a){foreach(var x in Ortswirtschaft.Waren)if(x!="brot"&&x!="milch"&&x!="raeucherfisch"&&(x!="fisch"||a.ware=="fisch")&&(x!="honig"||a.ware=="honig")&&KBuch.Bestand(a.id,x)>0){a.ware=x;a.menge=KBuch.Bestand(a.id,x);return true;}a.menge=0;a.ware="";return false;}
 void KetteHeimtragen(KettenPerson a){
  if((a.Ort-dkette.Stand(a.platz)).sqrMagnitude<9){string ware=a.ware;int n=a.menge;if(KBuch.Uebertragen(a.id,a.betrieb,ware,n,0)){a.menge=0;a.ware="";KetteFrei(a,.5f,"");}else a.warte=5;}
  else if(!KetteStart(a,KettenTat.Rueck,dkette.Stand(a.platz),"Trägt "+a.menge+" "+KetteWort(a.ware)+" heim"))a.warte=4;
 }
 // Ein Laib reicht zwei Tage, Fisch und Milch einen; bezahlt aus dem eigenen Betrieb. Wer drei Tage nichts bekommt, arbeitet langsamer.
 void KetteEssen(KettenPerson a){
  var w=KBuch;
  if(a.essenTag>=w.Tag){if(a.hungerTage>0){if(w.Verbrauchen(a.id,"brot",1)){a.satt=1;a.hungerTage=0;}else if(w.Verbrauchen(a.id,"fisch",1)||w.Verbrauchen(a.id,"raeucherfisch",1)||w.Verbrauchen(a.id,"milch",1))a.hungerTage=0;else if(w.Verbrauchen(a.id,"honig",1)){a.satt=1;a.hungerTage=0;}}return;} // wer hungrig einkauft, isst sofort
  int tage=w.Tag-a.essenTag;a.essenTag=w.Tag;
  for(int i=0;i<Mathf.Min(tage,8);i++){if(a.satt>0){a.satt--;a.hungerTage=0;}else if(w.Verbrauchen(a.id,"brot",1)){a.satt=1;a.hungerTage=0;}else if(w.Verbrauchen(a.id,"fisch",1)||w.Verbrauchen(a.id,"raeucherfisch",1)||w.Verbrauchen(a.id,"milch",1))a.hungerTage=0;else if(w.Verbrauchen(a.id,"honig",1)){a.satt=1;a.hungerTage=0;}else a.hungerTage=Mathf.Min(99,a.hungerTage+1);}
  if(a.hungerTage==3)KetteMelde(KetteName(a.id)+" hat seit drei Tagen nichts zu essen bekommen und arbeitet langsamer.");
 }
 bool KetteBrotGang(KettenPerson a){
  // Brot, sonst Fisch, sonst Räucherfisch, sonst Milch: gekauft wird, was da ist und was das Geld hergibt.
  var w=KBuch;foreach(var x in KetteSpeisen)if(w.Bestand(a.id,x)>0)return false;
  foreach(var x in KetteSpeisen){string bei=KetteSpeiseBei(x);if(a.betrieb==bei||x=="fisch"&&a.platz==6){bei=a.betrieb;if(w.Frei(bei,x)>0&&w.Uebertragen(bei,a.id,x,1,0))return false;continue;}
   if(w.Frei(bei,x)<1||w.Geld(a.id)+w.Geld(a.betrieb)<w.Preis(0,x))continue;if(KetteStart(a,KettenTat.BrotHolen,KetteLadeort(bei),x=="brot"?"Kein Brot mehr im Haus":x=="fisch"?"Kein Brot im Dorf, holt Fisch":x=="raeucherfisch"?"Kein Brot im Dorf, holt Räucherfisch":x=="honig"?"Kein Brot im Dorf, holt Honig":"Holt Milch vom Hof")){a.ziel=bei;a.rezept=x;return true;}}
  return false;
 }
 // Derselbe Einkauf ohne Weg: Was Bäcker, Hof und Fischer mit hinaufgenommen haben, verkaufen sie oben zum üblichen Preis.
 void KetteKauftOben(KettenPerson a){
  var w=KBuch;foreach(var x in KetteSpeisen)if(w.Bestand(a.id,x)>0)return;
  foreach(var x in KetteSpeisen)foreach(string bei in new[]{KetteSpeiseBei(x),KettenRegel.Betriebe[KettenRegel.Fischer]}){
   if(w.Frei(bei,x)<1)continue;if(a.betrieb==bei){if(w.Uebertragen(bei,a.id,x,1,0))return;continue;}
   int fehlt=w.Preis(0,x)-w.Geld(a.id);if(fehlt>0&&!w.Uebertragen(a.betrieb,a.id,"",0,fehlt))continue;if(w.Kaufen(a.id,bei,x,1))return;}
 }
 internal static readonly string[] KetteSpeisen={"brot","fisch","raeucherfisch","milch","honig"};internal static string KetteSpeiseBei(string x)=>x=="milch"?Hof:x=="honig"?KettenRegel.Imkerei:Baecker;
 bool KetteBrauchtWerkzeug(int platz)=>platz<3||platz==5;
 bool KetteWerkzeugGang(KettenPerson a){
  var w=KBuch;if(!KetteBrauchtWerkzeug(a.platz)||w.Bestand(a.betrieb,"werkzeug")>0)return false;
  if(w.Frei(KettenRegel.Schmiedehof,"werkzeug")<1||w.Geld(a.betrieb)<w.Werkpreis("werkzeug"))return false;
  return KetteStart(a,KettenTat.WerkzeugHolen,dkette.Stand(4),"Das alte Werkzeug ist verschlissen");
 }
 bool KetteFuhre(KettenPerson a){
  var w=KBuch;
  foreach(var f in KettenRegel.Fuhren){
   if(f.von!=a.platz||w.Akt(f.an)==null||f.ware=="honig"&&w.Geld(f.an)<60)continue;int hat=w.Frei(a.betrieb,f.ware);if(f.ware=="getreide")hat-=KetteSaatBedarf();if(f.ware=="holz"&&a.platz==1)hat-=dkette.meilerHolz;
   int preis=w.Werkpreis(f.ware);if(f.an==Baecker||f.an==Muehle)KetteDorfZahlt(f.an,preis*f.max+KetteLohnrest(f.an));
   int n=Mathf.Min(f.max,Mathf.Min(hat,f.soll+(f.ware=="fisch"?KetteRauchPlatz:0)-w.Bestand(f.an,f.ware)));if(preis>0)n=Mathf.Min(n,(w.Geld(f.an)-KetteLohnrest(f.an))/preis);if(n<f.min&&f.ware=="fisch")n=Mathf.Min(KetteAnschreiben(preis),Mathf.Min(f.max,Mathf.Min(hat,f.soll+KetteRauchPlatz-w.Bestand(f.an,f.ware))));if(n<f.min)continue;
   if(!KetteStart(a,KettenTat.Liefern,KetteLadeort(f.an),"Bringt "+n+" "+KetteWort(f.ware)+" zu "+KetteOrtsname(f.an)))continue;
   if(!w.Uebertragen(a.betrieb,a.id,f.ware,n,0)){KetteFrei(a,3,"");continue;}
   a.ware=f.ware;a.menge=n;a.ziel=f.an;return true;
  }
  return false;
 }
 float KetteStunden(string rezept,int mal)=>Ortswirtschaft.RezeptStunden(rezept)*mal;
 void KetteWerk(KettenPerson a,Vector4 wetter){
  var w=KBuch;int i=a.platz;var heim=dkette.Stand(i);
  if(i!=1&&i!=5&&w.Frei(a.betrieb,KettenRegel.Waren[i])>=KettenRegel.Halde[i]){a.grund="Das Lager ist voll, niemand kauft";a.warte=6;return;}
  if(i==0){
   int best=-1;for(int b=0;b<dkette.baeume.Count;b++)if(dkette.baeume[b].geworfen&&dkette.baeume[b].gefaellt==0){best=b;break;}
   if(best<0)for(int b=0;b<dkette.baeume.Count;b++)if(dkette.baeume[b].gefaellt==0){best=b;break;}
   if(best<0){a.grund="Kein schlagreifer Baum mehr in der Nähe";a.warte=20;return;}
   int n=KetteStammholz(dkette.baeume[best].hoehe);if(w.ArbeitFrei(a.betrieb)<(n+1)/2){a.grund="Tagwerk geschafft";a.warte=5;return;}
   var baum=dkette.baeume[best].P;var zu=(a.Ort-baum).normalized;if(!KetteStart(a,KettenTat.Faellen,baum+zu*1.05f,"Geht zum nächsten Baum")){if(KetteSzene&&dorfSuchen<=3)dkette.baeume[best].gefaellt=-1;a.warte=2;return;}
   a.baum=best;a.dauer=dkette.baeume[best].geworfen?(n+1)/3f:(n+1)/2;if(dkette.baeume[best].geworfen)a.grund="Räumt Sturmholz";return;
  }
  if(i==1){
   if(dkette.meilerDauer>0){
    if(dkette.meiler<dkette.meilerDauer-.001f){a.grund="Hütet den Meiler, "+Mathf.RoundToInt(100*dkette.meiler/dkette.meilerDauer)+" %";a.warte=2;return;}
    if(!w.KannProduzieren(a.betrieb,"holzkohle",dkette.meilerHolz/4,a.id)){a.grund=w.Grund=="arbeit"?"Tagwerk geschafft":"Kann den Meiler nicht ziehen: "+w.Grund;a.warte=5;return;}
    if(KetteStart(a,KettenTat.Werken,heim,"Zieht die Holzkohle")){a.rezept="holzkohle";a.menge=0;a.dauer=1.5f;}return;
   }
   if(w.Frei(a.betrieb,"holzkohle")>=KettenRegel.Halde[1]){a.grund="Das Lager ist voll, niemand kauft";a.warte=6;return;}
   int mal=Mathf.Min(KettenRegel.MeilerMal,w.Frei(a.betrieb,"holz")/4);if(mal<1){a.grund="Wartet auf Holz";a.warte=4;return;}
   if(wetter.x>.7f){a.grund="Wartet auf trockenes Wetter zum Aufschichten";a.warte=6;return;}
   if(KetteStart(a,KettenTat.Aufschichten,heim,"Schichtet "+mal*4+" Holz auf"))a.dauer=1.5f;return;
  }
  if(i==2){
   if(dkette.grubenWasser>=.35f){if(KetteStart(a,KettenTat.Schoepfen,heim,"Wasser steht in der Grube"))a.dauer=1.5f;return;}
   if(dkette.erz<=0){a.grund="Der Erzgang ist erschöpft";a.warte=30;return;}if(w.ArbeitFrei(a.betrieb)<2){a.grund="Tagwerk geschafft";a.warte=5;return;}
   if(KetteStart(a,KettenTat.Graben,heim,"Bricht Erz"))a.dauer=2;return;
  }
  if(i==5){KetteAcker(a);return;}
  if(i==6){KetteFischen(a,wetter);return;}if(i==KettenRegel.Imker){KetteImkern(a,wetter);return;}if(i==KettenRegel.Gerber){KetteGerben(a);return;}
  int m=0;for(int x=1;x<=2;x++)if(w.KannProduzieren(a.betrieb,"eisen",x,a.id))m=x;
  if(m<1){a.grund=w.Grund=="arbeit"?"Tagwerk geschafft":w.Frei(a.betrieb,"eisenerz")<3?"Wartet auf Erz":"Wartet auf Holzkohle";a.warte=4;return;}
  if(KetteStart(a,KettenTat.Werken,heim,"Verhüttet Erz")){a.rezept="eisen";a.dauer=KetteStunden("eisen",m);}
 }
 public static int KetteStammholz(float hoehe)=>Mathf.Clamp(Mathf.RoundToInt(hoehe*.8f),4,8);
 float KetteTempo(KettenPerson a){float t=1;if(KetteBrauchtWerkzeug(a.platz)&&KBuch.Bestand(a.betrieb,"werkzeug")==0)t*=.5f;if(a.hungerTage>=3)t*=.6f;if(a.tat==KettenTat.Graben&&KetteGrubenlicht)t*=1.1f;return t*KetteHilfe(a.betrieb)*(1+.02f*(Berufsstufe(a.id,a.beruf)-1));}
 void KetteAbnutzen(KettenPerson a,float stunden){a.nutzung+=stunden;if(a.nutzung<KettenRegel.WerkzeugStunden)return;if(KBuch.Verbrauchen(a.betrieb,"werkzeug",1))KetteMelde(KetteName(a.id)+" hat ein Werkzeug verschlissen.");a.nutzung=0;}
 void KetteAngekommen(KettenPerson a){
  var w=KBuch;
  switch(a.tat){
   case KettenTat.Flucht:a.warte=8;return;
   case KettenTat.Rueck:KetteFrei(a,a.karre&&KetteSzene?1.3f:.3f,"");return;
   case KettenTat.BrotHolen:{string x=a.rezept,bei=a.ziel;a.rezept="";int preis=w.Preis(0,x);int n=Mathf.Min(w.Frei(bei,x)<=5?1:2,w.Frei(bei,x));if(preis>0)n=Mathf.Min(n,(w.Geld(a.id)+w.Geld(a.betrieb))/preis);
     if(n>0){int fehlt=preis*n-w.Geld(a.id);if(fehlt>0)w.Uebertragen(a.betrieb,a.id,"",0,fehlt);w.Kaufen(a.id,bei,x,n);}KetteZurueck(a,n>0?"Hat "+n+" "+KetteWort(x)+" gekauft":KetteWort(x)+" war schon ausverkauft");return;}
   case KettenTat.MaterialHolen:if(a.platz==KettenRegel.Gerber)KetteGerberKauft(a);else KetteMaterialGeholt(a);return;
   case KettenTat.WerkzeugHolen:if(w.Direktkauf(a.betrieb,KettenRegel.Schmiedehof,"werkzeug",1,w.Werkpreis("werkzeug"))){a.nutzung=0;KetteMelde(KetteName(a.id)+" hat beim Schmied neues Werkzeug gekauft.");}KetteZurueck(a,"Geht zurück");return;
   case KettenTat.Liefern:KetteAbliefern(a);return;
  }
 }
 void KetteAbliefern(KettenPerson a){
  var w=KBuch;string ware=a.ware,an=a.ziel;int n=w.Bestand(a.id,ware);bool fremd=an==Hof||an==KettenRegel.Wache;string von=fremd?KettenRegel.Schmiedehof:a.betrieb;
  int preis=w.Werkpreis(ware),rest=KetteLohnrest(an);if(an==Baecker||an==Muehle||fremd)KetteDorfZahlt(an,preis*n+rest);int alles=n;
  while(n>0&&(w.Geld(an)-preis*n<rest||!w.Uebergabe(a.id,von,an,ware,n,preis)))n--;
  if(ware=="fisch"&&an==Baecker)n+=KetteAufBorg(a.id,von,alles-n,preis);
  if(n<=0){KetteZurueck(a,"Der Käufer kann nicht zahlen");return;}
  a.menge=w.Bestand(a.id,ware);if(a.menge==0)a.ware="";
  // Wer Eisen bringt, trägt fertige Ware ins Dorf mit. Der Schmied verlässt seinen Amboss nicht.
  if(an==KettenRegel.Schmiedehof&&a.platz==3&&a.menge==0){
   foreach(var x in new[]{(Hof,"werkzeug"),(KettenRegel.Wache,"waffe")})if(w.Bestand(x.Item1,x.Item2)==0&&w.Frei(KettenRegel.Schmiedehof,x.Item2)>0&&KetteDorfZahlt(x.Item1,w.Werkpreis(x.Item2))&&KetteStart(a,KettenTat.Liefern,KetteLadeort(x.Item1),"Bringt "+x.Item2+" ins Dorf")){
    if(w.Uebertragen(KettenRegel.Schmiedehof,a.id,x.Item2,1,0)){a.ware=x.Item2;a.menge=1;a.ziel=x.Item1;return;}KetteFrei(a,1,"");return;}
  }
  KetteZurueck(a,"Geht zurück");
 }
 void KetteArbeit(KettenPerson a,float h,Vector4 wetter,bool sturm){
  var w=KBuch;
  if(sturm&&a.tat!=KettenTat.Werken&&a.tat!=KettenTat.Richten){a.fortschritt=0;KetteFrei(a,.2f,"Unwetter");return;}
  float tempo=KetteTempo(a);if(a.tat==KettenTat.Graben||a.tat==KettenTat.Faellen||a.tat==KettenTat.Saeen||a.tat==KettenTat.Ernten)tempo*=1-.35f*Mathf.Clamp01(wetter.x);if(wetter.y<-3&&a.tat!=KettenTat.Werken)tempo*=.7f;
  a.fortschritt+=h*tempo;if(a.fortschritt<a.dauer)return;
  switch(a.tat){
   case KettenTat.Faellen:{var b=a.baum>=0&&a.baum<dkette.baeume.Count?dkette.baeume[a.baum]:null;if(b==null||b.gefaellt!=0){KetteFrei(a,1,"Der Baum ist fort");return;}
     int n=KetteStammholz(b.hoehe);if(!w.Gewinnen(a.betrieb,"holz",n)||!w.Uebertragen(a.betrieb,a.id,"holz",n,0)){KetteFrei(a,5,w.Grund);return;}
     b.gefaellt=w.Tag+1;KetteSturmholzWeg(b);a.baum=-1;a.ware="holz";a.menge=n;if(KetteSzene){BaumEntfernen?.Invoke(b.P);Anstoss("smash",b.P,0xb9ab8c,r:1.2f);}
     KetteRinde(a.betrieb);KetteAbnutzen(a,(n+1)/2);BerufLernen(a.id,a.beruf,1);KetteZurueck(a,"Bringt "+n+" Holz zum Holzplatz");return;}
   case KettenTat.Graben:{int n=Mathf.Min(4,dkette.erz);if(n<1||!w.Gewinnen(a.betrieb,"eisenerz",n)){KetteFrei(a,5,w.Grund);return;}KetteErzWeg(n,a.betrieb);KetteLichtBrennt(2);KetteAbnutzen(a,2);KetteVerschleiss(GeraetHaspel,Geraete[GeraetHaspel].arbeit);BerufLernen(a.id,a.beruf,1);KetteFrei(a,.5f,"");return;}
   case KettenTat.Ernten when a.platz>=KettenRegel.Imker:KetteGesammelt(a);return;
   case KettenTat.Ernten:case KettenTat.Saeen:KetteAckerFertig(a);return;
   case KettenTat.Fischen:KetteFangFertig(a);return;
   case KettenTat.Richten:KetteGerichtet(a);return;
   case KettenTat.Schoepfen:KetteAbwasser();KetteFrei(a,.3f,"");return;
   case KettenTat.Aufschichten:{int mal=Mathf.Min(KettenRegel.MeilerMal,w.Frei(a.betrieb,"holz")/4);if(mal<1){KetteFrei(a,2,"");return;}dkette.meilerHolz=mal*4;dkette.meiler=0;dkette.meilerDauer=KetteStunden("holzkohle",mal);KetteMelde("Der Meiler brennt mit "+mal*4+" Holz.");KetteFrei(a,1,"");return;}
   case KettenTat.Werken:
     if(a.rezept=="holzkohle"){if(!w.Produzieren(a.betrieb,"holzkohle",dkette.meilerHolz/4,a.id)){KetteFrei(a,5,w.Grund);return;}dkette.meilerHolz=0;dkette.meiler=dkette.meilerDauer=0;KetteAbnutzen(a,2);}
     else if(a.rezept=="zeideln"){if(!KetteWabenSchneiden(a.betrieb)){KetteFrei(a,5,w.Grund);return;}}
     else if(a.rezept=="lohgerben"){if(!w.Produzieren(a.betrieb,"lohgerben",1,a.id)){KetteFrei(a,5,w.Grund);return;}}
     else{int mal=Mathf.Max(1,Mathf.RoundToInt(a.dauer/KetteStunden("eisen",1)));if(!w.Produzieren(a.betrieb,"eisen",mal,a.id)){KetteFrei(a,5,w.Grund);return;}KetteVerschleiss(GeraetBalg,Geraete[GeraetBalg].arbeit*mal);}
     BerufLernen(a.id,a.beruf,1);KetteFrei(a,.5f,"");return;
   default:KetteFrei(a,1,"");return;
  }
 }
 // Der Schmied steht schon sichtbar am Amboss (Schmiedewacht). Hier wird daraus Ware, solange er wirklich dort arbeitet.
 void KetteSchmied(KettenPerson a,float h){
  var w=KBuch;var m=Schmied;if(m!=null){a.x=m.x;a.z=m.z;}
  if(a.essenTag<w.Tag){a.essenTag=w.Tag;int fehlt=30-w.Geld(a.id);if(fehlt>0&&w.Geld(a.betrieb)>=fehlt+40)w.Uebertragen(a.betrieb,a.id,"",0,fehlt);}
  if(KetteOhne?Weltzeit.IstNacht(k.zeit):m==null||m.status!=0&&m.status!=4||DorfFuehrt(SchmiedPerson.Id)||!DorfArbeitszeit(SchmiedPerson.Id)||k.gefahr>0){a.grund="Nicht am Amboss";return;}
  if(SchmiedKundeArbeit(a,h))return;
  if(a.tat!=KettenTat.Werken){
   a.rezept=KetteWerkauftrag(a);bool waffe=w.Bestand(KettenRegel.Wache,"waffe")==0&&w.Bestand(a.betrieb,"waffe")==0;
   if(a.rezept!=""){}
   else if(waffe&&w.KannProduzieren(a.betrieb,"waffe",1,a.id))a.rezept="waffe";
   else if(waffe&&w.Bestand(a.betrieb,"werkzeug")>0&&w.Frei(a.betrieb,"eisen")==1){a.grund="Spart Eisen für eine Waffe der Wache";return;}
   else if(w.Bestand(a.betrieb,"werkzeug")<KettenRegel.Halde[4]&&w.KannProduzieren(a.betrieb,"werkzeug",1,a.id))a.rezept="werkzeug";
   if(a.rezept==""){a.grund=w.Bestand(a.betrieb,"werkzeug")>=KettenRegel.Halde[4]?"Das Lager ist voll, niemand kauft":w.Grund=="arbeit"?"Tagwerk geschafft":w.Frei(a.betrieb,"eisen")<1?"Wartet auf Eisen":"Wartet auf Holz oder Kohle";return;}
   a.tat=KettenTat.Werken;a.stufe=2;a.fortschritt=0;a.dauer=KetteStunden(a.rezept,1);a.grund="Schmiedet "+(a.rezept=="waffe"?"eine Waffe":a.rezept=="meisterwaffe"?"eine Meisterwaffe":a.rezept=="ruestung"?"eine Rüstung":"ein Werkzeug");
  }
  a.fortschritt+=h*KetteTempo(a);if(a.fortschritt<a.dauer)return;
  bool fertig=w.Produzieren(a.betrieb,a.rezept,1,a.id);if(fertig)BerufLernen(a.id,a.beruf,1);if(dkette.werkAuftrag!=0)KetteWerkauftragFertig(a,fertig);a.tat=0;a.stufe=0;a.fortschritt=a.dauer=0;
 }
 public static string KetteName(string id){int i=Array.IndexOf(KettenRegel.Personen,id);return i<0?id!=null&&id.StartsWith(LehrRegel.Vorsatz,StringComparison.Ordinal)?"Der Lehrling":id:new[]{"Der Holzfäller","Der Köhler","Der Hauer","Der Schmelzer","Der Schmied","Die Bäuerin","Der Fischer","Der Imker","Der Gerber"}[i];}
 public static string KetteWort(string ware){switch(ware){case "holz":return "Holz";case "holzkohle":return "Kohle";case "eisenerz":return "Erz";case "eisen":return "Eisen";case "werkzeug":return "Werkzeug";case "waffe":return "Waffe";case "ruestung":return "Rüstung";case "getreide":return "Korn";case "saatgut":return "Saatgut";case "mehl":return "Mehl";case "brot":return "Brot";case "milch":return "Milch";case "fisch":return "Fisch";default:return Warenbuch.Name(ware);}}
 public static string KetteOrtsname(string konto){int i=Array.IndexOf(KettenRegel.Betriebe,konto);return i>=0?KettenRegel.Ortsname[i]:konto==SchneiderRegel.Konto?"Schneiderei":konto==Baecker?"Backhaus":konto==Hof?"Hof":konto==KettenRegel.Wache?"Wache":konto==Muehle?"Mühle":konto==KettenRegel.Haushalt?"Haushalt":konto;}

 // ------------------------------------------------ Der Spieler an denselben Plätzen
 [NonSerialized] public string KetteSpielerRezept="";[NonSerialized] public float KetteSpielerFortschritt,KetteSpielerDauer;[NonSerialized] public string KetteSpielerGrund="";
 int ketteSpielerPlatz=-1,ketteSpielerBaum=-1;Vector2 ketteSpielerOrt;
 public int KetteNahePlatz(){if(Dorfkette==null||!g.Bruch)return -1;for(int i=0;i<KettenRegel.Anzahl;i++)if(!KetteFehlt(i)&&((p.ort-dkette.Platz(i)).sqrMagnitude<(KettenRegel.Radius[i]+1.7f)*(KettenRegel.Radius[i]+1.7f)||i>=6&&(p.ort-dkette.Stand(i)).sqrMagnitude<4.8f))return i;return -1;}
 public int KetteNaherBaum(){if(Dorfkette==null||!g.Bruch)return -1;int best=-1;float d=4.4f;for(int i=0;i<dkette.baeume.Count;i++)if(dkette.baeume[i].gefaellt<=0){float x=(dkette.baeume[i].P-p.ort).sqrMagnitude;if(x<d){d=x;best=i;}}return best;}
 public bool KetteSpielerStart(string was){
  var w=KBuch;KetteSpielerGrund="";if(Dorfkette==null||KetteSpielerRezept!=""||k.gefahr>0||p.hp<=0||w==null)return KetteNein("Zurzeit nicht möglich.");
  int platz=KetteNahePlatz(),baum=KetteNaherBaum();float dauer;
  if(was=="faellen"||was=="graben"){
   if(w.Frei(Spieler,"werkzeug")<1)return KetteNein("Dafür brauchst du ein Werkzeug. Der Schmied verkauft welche.");
   int n=was=="graben"?4:baum>=0?KetteStammholz(dkette.baeume[baum].hoehe):0;if(was=="faellen"&&baum<0||was=="graben"&&platz!=2)return KetteNein("Hier geht das nicht.");
   if(was=="graben"&&KetteDefekt(GeraetHaspel))return KetteNein("Die Haspel ist gebrochen. Erst reparieren.");if(was=="graben"&&dkette.grubenWasser>=.35f)return KetteNein("Die Grube steht unter Wasser.");if(was=="graben"&&dkette.erz<n)return KetteNein("Der Erzgang ist erschöpft.");
   if(w.ArbeitFrei(Spieler)<(n+1)/2)return KetteNein("Für heute reicht deine Kraft nicht mehr.");dauer=(n+1)/2;
  }else if(was=="richten"){int i=KetteDefektAm(platz);if(i<0)return KetteNein("Hier ist nichts zu reparieren.");if(KetteRichtKonto(i)==null)return KetteNein("Du brauchst "+Geraete[i].menge+" "+KetteWort(Geraete[i].material)+".");dauer=GeraetStunden;
  }else if(was=="schoepfen"){if(platz!=2||dkette.grubenWasser<.05f)return KetteNein("Hier ist nichts zu schöpfen.");dauer=1.5f;}
  else if(was=="zeideln"){if(platz!=KettenRegel.Imker)return KetteNein("Hier geht das nicht.");if(KetteDefekt(GeraetBeute))return KetteNein("Eine Beute ist geborsten. Erst reparieren.");if(!KetteWabenReif)return KetteNein("Die Waben sind noch nicht voll. Das Winterfutter bleibt im Stock.");if(!ZeidelRegel.Flugwetter(KetteWetter)||Weltzeit.IstNacht(k.zeit))return KetteNein("Die Beuten öffnet man nur bei Tag und mildem, trockenem Wetter.");if(w.ArbeitFrei(Spieler)<ZeidelRegel.Zeideln)return KetteNein("Für heute reicht deine Kraft nicht mehr.");dauer=ZeidelRegel.Zeideln;}
  else{
   if(was=="eisen"&&KetteDefekt(GeraetBalg))return KetteNein("Der Blasebalg ist gerissen. Erst reparieren.");int soll=was=="holzkohle"?1:was=="eisen"?3:was=="lohgerben"?KettenRegel.Gerber:4;if(platz!=soll||Ortswirtschaft.RezeptStunden(was)==0)return KetteNein("Hier geht das nicht.");
   if(!BerufKann("held",Ortswirtschaft.RezeptBeruf(was),Ortswirtschaft.RezeptBerufsstufe(was),out string warum))return KetteNein(warum);
   Ortswirtschaft.RezeptBedarf(was,out var a1,out int n1,out var a2,out int n2);if(w.Frei(Spieler,a1)<n1||n2>0&&w.Frei(Spieler,a2)<n2)return KetteNein("Du brauchst "+n1+" "+KetteWort(a1)+(n2>0?" und "+n2+" "+KetteWort(a2):"")+".");
   dauer=KetteStunden(was,1);
  }
  KetteSpielerRezept=was;ketteSpielerPlatz=platz;ketteSpielerBaum=baum;ketteSpielerOrt=p.ort;KetteSpielerFortschritt=0;KetteSpielerDauer=dauer;return true;
 }
 // Seltenes Erz liegt auch in der eigenen Grube, etwa eines je 60 Erz. So bleibt die Meisterwaffe ohne Dungeon erreichbar.
 void KetteErzWeg(int n,string wer){int vor=dkette.erz/KettenRegel.GlockenerzJe;dkette.erz-=n;if(dkette.erz/KettenRegel.GlockenerzJe<vor&&KBuch.Fund(wer,"glockenerz",1,"Glockenerz im Erzgang"))KetteMelde(wer==Spieler?"Du hast ein Stück Glockenerz gefunden.":"Der Hauer hat ein Stück Glockenerz gefunden.");}
 bool KetteNein(string t){KetteSpielerGrund=t;return false;}
 public void KetteSpielerAbbruch(string grund){KetteSpielerRezept="";KetteSpielerFortschritt=0;KetteSpielerGrund=grund;}
 void KetteSpielerTick(float h){
  if(KetteSpielerRezept=="")return;if((p.ort-ketteSpielerOrt).sqrMagnitude>.6f||k.gefahr>0||p.hp<=0){KetteSpielerAbbruch("Arbeit abgebrochen, nichts verbraucht.");return;}
  string was=KetteSpielerRezept;int defekt=was=="richten"?KetteDefektAm(ketteSpielerPlatz):-1;if(was=="richten"&&defekt<0){KetteSpielerAbbruch("Das ist schon repariert.");return;}string beruf=defekt>=0?Geraete[defekt].beruf:was=="faellen"?"holzfaeller":was=="graben"||was=="schoepfen"?"bergmann":was=="zeideln"?"imker":Ortswirtschaft.RezeptBeruf(was);
  KetteSpielerFortschritt+=h*(1+.03f*(Berufsstufe("held",beruf)-1));if(KetteSpielerFortschritt<KetteSpielerDauer)return;
  var w=KBuch;bool ok=false;
  if(was=="faellen"){var b=dkette.baeume[ketteSpielerBaum];int n=KetteStammholz(b.hoehe);if(b.gefaellt<=0&&w.Gewinnen(Spieler,"holz",n)){b.gefaellt=w.Tag+1;KetteSturmholzWeg(b);BaumEntfernen?.Invoke(b.P);Anstoss("smash",b.P,0xb9ab8c,r:1.2f);ok=true;KetteRinde(Spieler);KetteSpielerNutzung((n+1)/2);}}
  else if(was=="graben"){if(dkette.erz>=4&&w.Gewinnen(Spieler,"eisenerz",4)){KetteErzWeg(4,Spieler);KetteVerschleiss(GeraetHaspel,Geraete[GeraetHaspel].arbeit);ok=true;KetteSpielerNutzung(2);}}
  else if(was=="schoepfen"){KetteAbwasser();ok=true;}
  else if(was=="zeideln")ok=KetteWabenSchneiden(Spieler);
  else if(was=="richten")ok=KetteSpielerRichtet(ketteSpielerPlatz);
  else ok=KetteSpielerWerk(was,KettenRegel.Betriebe[ketteSpielerPlatz]);
  if(ok)BerufLernenEinmal("held",beruf,5,BerufVorgangReservieren());KetteSpielerRezept="";KetteSpielerFortschritt=0;KetteSpielerGrund=ok?"Fertig.":"Nicht gelungen: "+w.Grund;geaendert=true;
 }
 void KetteSpielerNutzung(float h){dkette.spielerNutzung+=h;if(dkette.spielerNutzung>=KettenRegel.WerkzeugStunden){dkette.spielerNutzung=0;KBuch.Verbrauchen(Spieler,"werkzeug",1);Anstoss("info",p.ort,text:"Dein Werkzeug ist verschlissen");}}
 // Eigenes Material in die Werkstatt, dieselbe Rezeptbuchung, eigene Ware wieder heraus.
 bool KetteSpielerWerk(string rezept,string betrieb){
  var w=KBuch;Ortswirtschaft.RezeptBedarf(rezept,out var a1,out int n1,out var a2,out int n2);
  if(!w.Uebertragen(Spieler,betrieb,a1,n1,0))return false;if(n2>0&&!w.Uebertragen(Spieler,betrieb,a2,n2,0)){w.Uebertragen(betrieb,Spieler,a1,n1,0);return false;}
  w.GastArbeit(betrieb,Ortswirtschaft.RezeptStunden(rezept));
  if(!w.Produzieren(betrieb,rezept,1,Spieler)){string g0=w.Grund;w.Uebertragen(betrieb,Spieler,a1,n1,0);if(n2>0)w.Uebertragen(betrieb,Spieler,a2,n2,0);w.Grund=g0;return false;}
  return w.Uebertragen(betrieb,Spieler,Ortswirtschaft.RezeptWare(rezept),Ortswirtschaft.RezeptMenge(rezept),0);
 }
 public bool KetteHandel(int platz,string ware,bool kaufen){
  var w=KBuch;if(Dorfkette==null||KetteNahePlatz()!=platz||k.gefahr>0)return KetteNein("Hier geht das nicht.");string b=KettenRegel.Betriebe[platz];
  if(kaufen&&ware=="holz"&&platz==1&&w.Frei(b,"holz")<=dkette.meilerHolz)return KetteNein("Das Holz liegt im Meiler.");
  bool ok=kaufen?w.SpielKauf(Spieler,b,ware,1,ref Markt.muenzen):w.SpielVerkauf(Spieler,b,ware,1,ref Markt.muenzen);if(ok)geaendert=true;return ok||KetteNein(w.Grund=="bestand"?"Nicht auf Lager.":w.Grund=="geld"?"Das Geld reicht nicht.":"Handel nicht möglich: "+w.Grund);
 }
}
}
