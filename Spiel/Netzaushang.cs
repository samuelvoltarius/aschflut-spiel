using System;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {
// Aushang der Dorfkette in der gemeinsamen Welt: Schäden, Gesuche und Betriebe. Regeln, Preise und Wege entscheidet der Server (Doku/Wo-ist-was/lieferketten-server.md).
public partial class Ablauf {
 [Serializable] sealed class NetzSchaden{public int id,menge,geliefert,arbeit,geleistet,ohneMaterial,rest,helfer;public string art,titel,ursache,folge,ware;public float x,z;public bool dorfRichtet;}
 [Serializable] sealed class NetzGesuch{public int id,menge,geliefert,preis,rest,helfer;public string betrieb,titel,ware,grund;public float x,z;public bool nurDorf;}
 [Serializable] sealed class NetzNebenware{public string ware,name;public int preis,ueblich,abzugeben;}
 [Serializable] sealed class NetzBetrieb{public string id,titel,ware,name,stand,grund;public float x,z;public int preis,ueblich,abzugeben;public NetzWare[] bestand;public NetzNebenware[] dazu;}
 [Serializable] sealed class NetzAushang{public NetzSchaden[] stoerungen;public NetzGesuch[] auftraege;public NetzBetrieb[] betriebe;}
 const float AushangNahe=8,AushangFrisch=8,WeltstundeSekunden=7.5f; // 8 m wie NAHE im Server
 NetzAushang netzAushang;float aushangFrage,aushangGriff;int aushangSeite,aushangMenge=5;
 void AushangLoeschen(){AushangBaumWeg();netzAushang=null;aushangFrage=aushangGriff=0;aushangSeite=0;aushangMenge=5;}
 static bool AushangGilt(string titel,float x,float z)=>!string.IsNullOrEmpty(titel)&&NetzKoordinate(x)&&NetzKoordinate(z);
 bool NetzAushangMeldung(string typ,string json){
  if(typ!="kettenlage"&&typ!="ketten")return false;
  var n=JsonUtility.FromJson<NetzAushang>(json);if(n==null)return true;
  n.stoerungen=Array.FindAll(n.stoerungen??new NetzSchaden[0],s=>s!=null&&s.id>0&&AushangGilt(s.titel,s.x,s.z));
  n.auftraege=Array.FindAll(n.auftraege??new NetzGesuch[0],a=>a!=null&&a.id>0&&AushangGilt(a.titel,a.x,a.z));
  n.betriebe=typ=="ketten"?Array.FindAll(n.betriebe??new NetzBetrieb[0],b=>b!=null&&!string.IsNullOrEmpty(b.id)&&AushangGilt(b.titel,b.x,b.z)):netzAushang?.betriebe;
  // Beim Beitritt bleibt es still, danach meldet sich nur ein neuer Schaden.
  if(netzAushang!=null)foreach(var s in n.stoerungen)if(!Array.Exists(netzAushang.stoerungen,a=>a.id==s.id)){NetzToast("Aushang: "+s.titel+".",6);break;}
  netzAushang=n;return true;
 }
 void AushangHolen(){aushangFrage=Time.unscaledTime+AushangFrisch;HilfeSende("ketten",NetzJson("ketten"));}
 // Einmal nach dem Beitritt, damit auch die Betriebe bekannt sind
 void AushangTick(){if(netzAushang?.betriebe==null&&HilfeFrei&&Time.unscaledTime>=aushangFrage){AushangHolen();aushangFrage=Time.unscaledTime+30;}}
 float AushangWeit(float x,float z)=>fahrt==null?float.PositiveInfinity:Vector2.Distance(fahrt.p.ort,new Vector2(x,z));
 bool AushangHier(float x,float z)=>AushangWeit(x,z)<=AushangNahe;
 static bool AushangVerkauft(NetzBetrieb b)=>b.abzugeben>0||b.dazu!=null&&Array.Exists(b.dazu,w=>w!=null&&w.abzugeben>0);
 // Hinweis für die Stelle, an der man steht, sonst null. Der Schaden geht vor.
 string AushangHinweis(){
  if(netzAushang==null||fahrt==null||ImNetzraum||NetzZielFigur(netzZiel)?.art=="held")return null;
  string text=null;float weit=AushangNahe;
  foreach(var s in netzAushang.stoerungen)if(AushangWeit(s.x,s.z)<=weit){weit=AushangWeit(s.x,s.z);text="E · Helfen: "+NetzMeldungsText(s.titel);}
  if(text==null)foreach(var a in netzAushang.auftraege)if(!a.nurDorf&&AushangWeit(a.x,a.z)<=weit){weit=AushangWeit(a.x,a.z);text="E · Gesucht: "+Klartext.Ware(NetzText(a.ware))+" für "+NetzMeldungsText(a.titel);}
  if(text==null&&netzAushang.betriebe!=null)foreach(var b in netzAushang.betriebe)if(AushangVerkauft(b)&&AushangWeit(b.x,b.z)<=weit){weit=AushangWeit(b.x,b.z);text="E · Kaufen: "+NetzMeldungsText(b.titel);}
  if(text==null)return null;
  // Steht jemand näher, ist die Person gemeint. Die Schmiede liegt gleich neben dem Altar.
  if(weltprobeLeitung!=null)foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.art=="held"&&n.id!=weltprobeLeitung.Selbst&&NetzDistanz(n)<weit)return null;
  return text;
 }
 void AushangOeffnen(){
  Fenster("netzaushang");hilfeMeldung="";u.RolleZurueck("aushang");
  bool gesucht=netzAushang!=null&&(Array.Exists(netzAushang.stoerungen,s=>AushangHier(s.x,s.z))||Array.Exists(netzAushang.auftraege,a=>!a.nurDorf&&AushangHier(a.x,a.z)));
  aushangSeite=!gesucht&&netzAushang?.betriebe!=null&&Array.Exists(netzAushang.betriebe,b=>AushangVerkauft(b)&&AushangHier(b.x,b.z))?1:0;
  AushangHolen();
 }
 int AushangZahl=>netzAushang==null?0:netzAushang.stoerungen.Length+netzAushang.auftraege.Length;
 // Fünf Sekunden Pause zwischen zwei Handgriffen zählt der Server; unter Last läuft seine Uhr etwas nach.
 void AushangTu(string typ,params object[] felder){
  bool griff=typ=="kettenHelfen"&&felder.Length==2;
  HilfeSende(typ,NetzJson(typ,felder),s=>{HilfeSage(s);if(griff)aushangGriff=Time.unscaledTime+5.5f;AushangHolen();},()=>{if(griff)aushangGriff=Time.unscaledTime+1.5f;AushangHolen();});
 }
 string AushangWo(float x,float z){
  if(fahrt==null)return "";if(AushangHier(x,z))return "hier";
  return Mathf.RoundToInt(AushangWeit(x,z))+" m nach "+Fahrt.Himmelsrichtung(new Vector2(x,z)-fahrt.p.ort);
 }
 static string AushangZeit(int stunden)=>Mathf.Max(1,Mathf.CeilToInt(stunden*WeltstundeSekunden/60))+" min";
 void NetzAushangSeite(){
  const float b=1000,h=690;NetzZeitTick();float x=Platte("Zuflucht","Aushang",b,h,out float y,false);
  if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)||u.Knopf("Schließen",x+b-212,y+h-62,180,42)){Fenster("");return;}
  if(weltprobeLeitung==null||!weltprobeLeitung.Bereit){u.Wort("Verbindung beendet.",x+32,y+150,16,Text);return;}
  if(Time.unscaledTime>=aushangFrage&&HilfeFrei)AushangHolen();
  string[] seiten={"Hilfe gesucht","Betriebe"};
  for(int i=0;i<2;i++)if(u.Knopf(seiten[i],x+32+i*190,y+118,180,36,aushangSeite==i)){aushangSeite=i;u.RolleZurueck("aushang");}
  string habe="";for(int i=0;i<NetzWaren.Length;i++){int n=NetzBestand(NetzWaren[i]);if(n>0||i<3)habe+=n+" "+NetzWarenName[i]+" · ";}
  u.Wort("Du hast "+habe+(netzStand?.gold??0)+" Münzen",x+b-32,y+136,15,Gold,0,2,0,1,560);
  float lx=x+32,ly=y+168,lb=b-76,lh=h-246;bool laden=netzAushang==null||aushangSeite==1&&netzAushang.betriebe==null;
  if(laden)u.Absatz(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung:"Der Aushang wird gelesen …",lx,ly+16,lb,16,Text);
  else{
   RolleMitStick("aushang");float zy=u.Rolle("aushang",lx,ly,lb,lh);
   zy=aushangSeite==0?AushangGesuche(lx,zy,lb):AushangBetriebe(lx,zy,lb);u.RollEnde(zy);
  }
  if(!laden)HilfeFuss(lx,y+h-46,b-270);
 }
 // Kopf einer Karte: Titel, Entfernung, zwei Zeilen Text
 void AushangKarte(float x,float y,float b,float h,bool eilig,string titel,string wo,string text){
  u.Mulde(x,y,b,h);u.Grund(x,y,3,h,eilig?Stil.Schlecht:Gold,.9f);
  u.Wort(NetzMeldungsText(titel),x+18,y+21,18,Elfen,3,0,0,1,430);u.Wort(wo,x+b-236,y+21,14,wo=="hier"?Stil.Gut:Gold,0,2,0,1,240);
  u.Absatz(NetzMeldungsText(text),x+18,y+46,b-254,14,Text,0,1.3f);
 }
 float AushangGesuche(float x,float y,float b){
  if(AushangZahl==0){u.Absatz("Alles läuft. Zurzeit braucht niemand Hilfe.",x+4,y+18,b,16,Text);return y+40;}
  const float h=112;bool frei=HilfeFrei;
  foreach(var s in netzAushang.stoerungen){
   bool hier=AushangHier(s.x,s.z),da=s.geliefert>=s.menge;int gibt=Mathf.Min(s.menge-s.geliefert,NetzBestand(s.ware));string ware=Klartext.Ware(NetzText(s.ware));
   AushangKarte(x,y,b,h,true,s.titel,AushangWo(s.x,s.z),s.ursache+" "+s.folge);
   u.Wort(ware+" "+s.geliefert+" von "+s.menge+"   ·   Handgriffe "+s.geleistet+" von "+(da?s.arbeit:s.ohneMaterial)+(da?"":", mit Material nur "+s.arbeit)+(s.dorfRichtet?"   ·   Das Dorf packt mit an":""),x+18,y+92,14,Gold,0,0,0,1,b-254);
   if(u.Knopf(da?"Material ist da":gibt>0?gibt+" "+ware+" geben":"Kein "+ware+" dabei",x+b-216,y+14,200,38,false,hier&&frei&&gibt>0,1,14))AushangTu("kettenHelfen","stoerung",s.id,"menge",gibt);
   float pause=aushangGriff-Time.unscaledTime;
   if(u.Knopf(pause>0?"Kurz durchatmen":"Mit anpacken",x+b-216,y+60,200,38,hier&&da,hier&&frei&&pause<=0,1,14))AushangTu("kettenHelfen","stoerung",s.id);
   y+=h+8;
  }
  foreach(var a in netzAushang.auftraege){
   string ware=Klartext.Ware(NetzText(a.ware));int fehlt=a.menge-a.geliefert,gibt=Mathf.Min(fehlt,NetzBestand(a.ware));
   AushangKarte(x,y,b,h,false,a.titel,AushangWo(a.x,a.z),"Gesucht: "+a.menge+" "+ware+(string.IsNullOrEmpty(a.grund)?".":". "+a.grund+"."));
   u.Wort("Geliefert "+a.geliefert+" von "+a.menge+"   ·   noch "+AushangZeit(a.rest)+(a.nurDorf?"":"   ·   "+a.preis+(a.preis==1?" Münze":" Münzen")+" je Stück"),x+18,y+92,14,Gold,0,0,0,1,b-254);
   if(a.nurDorf)u.Absatz("Das tragen die Leute aus dem Dorf selbst.",x+b-216,y+42,200,14,Grau,0,1.3f);
   else if(u.Knopf(gibt>0?gibt+" "+ware+" abgeben":"Kein "+ware+" dabei",x+b-216,y+37,200,38,AushangHier(a.x,a.z)&&gibt>0,AushangHier(a.x,a.z)&&frei&&gibt>0,1,14))AushangTu("kettenLiefern","auftrag",a.id,"menge",gibt);
   y+=h+8;
  }
  return y;
 }
 float AushangBetriebe(float x,float y,float b){
  bool frei=HilfeFrei;
  // Wo du gerade stehst, steht zuoberst.
  for(int runde=0;runde<2;runde++)foreach(var o in netzAushang.betriebe){
   if(AushangHier(o.x,o.z)!=(runde==0))continue;
   bool steht=o.stand=="steht",roh=Array.IndexOf(NetzWaren,o.ware)>=0,hier=AushangHier(o.x,o.z);
   var dazu=o.dazu==null?new NetzNebenware[0]:Array.FindAll(o.dazu,w=>w!=null&&Array.IndexOf(NetzWaren,w.ware)>=0);float h=76+dazu.Length*66;
   u.Mulde(x,y,b,h);u.Grund(x,y,3,h,steht?Stil.Schlecht:Stil.Gut,.9f);
   u.Wort(NetzMeldungsText(o.titel),x+18,y+18,17,Elfen,3,0,0,1,330);u.Wort(AushangWo(o.x,o.z),x+360,y+18,14,hier?Stil.Gut:Gold,0,0,0,1,200);
   u.Wort(steht?"Steht: "+NetzMeldungsText(o.grund):o.stand=="ruht"?(string.IsNullOrEmpty(o.grund)?"Ruht, das Lager ist voll":"Ruht: "+NetzMeldungsText(o.grund)):"Arbeitet",x+18,y+39,14,steht?Stil.Schlecht:Text,0,0,0,1,540);
   string lager="";if(o.bestand!=null)foreach(var w in o.bestand)if(w!=null&&w.menge>0)lager+=(lager==""?"":" · ")+Klartext.Ware(NetzText(w.ware))+" "+w.menge;
   u.Wort(lager==""?"Lager leer":lager,x+18,y+59,14,Grau,0,0,0,1,540);
   if(roh)AushangKauf(o.id,o.ware,o.name,o.preis,o.ueblich,o.abzugeben,x+b-346,y,hier,frei);
   else{u.Wort(AushangPreis(o.preis,o.name),x+b-346,y+18,14,o.preis>o.ueblich?Stil.Schlecht:Gold,0,0,0,1,330);u.Wort("Kein Verkauf",x+b-346,y+52,14,Grau);}
   for(int i=0;i<dazu.Length;i++){var w=dazu[i];AushangKauf(o.id,w.ware,w.name,w.preis,w.ueblich,w.abzugeben,x+b-346,y+(i+1)*66,hier,frei);}
   y+=h+8;
  }
  return y;
 }
 static string AushangPreis(int preis,string name)=>preis+(preis==1?" Münze":" Münzen")+" je "+NetzText(name);
 void AushangKauf(string betrieb,string ware,string name,int preis,int ueblich,int abzugeben,float x,float y,bool hier,bool frei){
  u.Wort(AushangPreis(preis,name),x,y+18,14,preis>ueblich?Stil.Schlecht:Gold,0,0,0,1,330);
  int n=Mathf.Min(aushangMenge,abzugeben);
  if(u.Knopf("−",x,y+34,36,34))aushangMenge=Mathf.Max(1,aushangMenge-1);
  if(u.Knopf("+",x+42,y+34,36,34))aushangMenge=Mathf.Min(20,aushangMenge+1);
  if(u.Knopf(n<=0?"Nichts übrig":n+" "+NetzText(name)+" kaufen · "+n*preis+" Münzen",x+86,y+34,244,34,hier&&n>0,hier&&frei&&n>0&&(netzStand?.gold??0)>=n*preis,1,14))AushangTu("dorfKaufen","betrieb",betrieb,"ware",ware,"menge",n,"preis",preis);
 }
 // Der gemeldete Baum liegt quer über dem Westweg. Er ist nur Bild und steht nicht in Fahrt.wegstaemme:
 // Dort würde er im Spiel sperren, der Server aber ließe durch.
 GameObject aushangBaum;Mesh aushangBaumNetz;
 void AushangBaumWeg(){if(aushangBaum)Daten.Entferne(aushangBaum);aushangBaum=null;if(aushangBaumNetz)Daten.Entferne(aushangBaumNetz);aushangBaumNetz=null;}
 void AushangWelt(){
  var s=netzAushang==null?null:Array.Find(netzAushang.stoerungen,a=>a.art=="baum");
  if(s==null){if(aushangBaum||aushangBaumNetz)AushangBaumWeg();return;}
  if(aushangBaum||weltnarbenbild==null||bau==null)return;AushangBaumWeg();var o=new Vector2(s.x,s.z);
  aushangBaumNetz=weltnarbenbild.Wegbaum(new Wegstamm{id="aushang",a=o+new Vector2(.4f,-2.2f),b=o+new Vector2(-.4f,2.4f),radius=.16f,krone=.7f});
  aushangBaum=new GameObject("Aushang · Baum auf dem Weg"){layer=27};aushangBaum.transform.SetParent(bau.ort,false);
  aushangBaum.AddComponent<MeshFilter>().sharedMesh=aushangBaumNetz;aushangBaum.AddComponent<MeshRenderer>().sharedMaterial=weltnarbenbild.Holz;
 }
 // Zeichen auf der Netzkarte
 void AushangKarte(Func<float,float,Vector2> ort,float bx,float by,float w,float h){
  if(netzAushang==null)return;
  var zeilen=new System.Collections.Generic.List<Vector2>();
  void Zeichen(float x,float z,string text,int farbe){var q=ort(x,z);if(q.x<bx+8||q.x>bx+w-8||q.y<by+8||q.y>by+h-8)return;u.Raute(q.x,q.y,7,farbe,1,true);bool links=zeilen.Exists(v=>Mathf.Abs(v.y-q.y)<16&&Mathf.Abs(v.x-q.x)<200);zeilen.Add(q);{float b=u.Breite(NetzMeldungsText(text),13);netzkarteBelegt.Add(new Rect(links?q.x-11-b:q.x-9,q.y-9,b+20,18));}u.Wort(NetzMeldungsText(text),q.x+(links?-11:11),q.y,13,farbe,0,links?2:0,0,1,Mathf.Max(40,links?q.x-bx-14:bx+w-q.x-14));}
  foreach(var a in netzAushang.auftraege)if(!a.nurDorf)Zeichen(a.x,a.z,Klartext.Ware(NetzText(a.ware))+" gesucht",Gold);
  foreach(var s in netzAushang.stoerungen)Zeichen(s.x,s.z,s.titel,Stil.Schlecht);
 }
}
}
