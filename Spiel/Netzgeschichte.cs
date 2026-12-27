using System;using System.Collections.Generic;using UnityEngine;using static Aschflut.Druck;
namespace Aschflut {
// Hauptgeschichte und Herkunft in der gemeinsamen Welt. Schritte, Texte, Lohn und das stumme Tor entscheidet der Server (Doku/Wo-ist-was/geschichte-server.md).
public partial class Ablauf {
 [Serializable] sealed class NetzGeschichtsweg{public int weg,ziel,menge;public string art,text,name,ware;public float x,z;public bool Ort=>art=="ort";public bool Leittier=>ziel>0;}
 [Serializable] sealed class NetzGeschichtsschritt{public string id,strang,titel,stand,text;public int ep;public NetzGeschichtsweg[] wege;public bool Offen=>stand=="offen";}
 [Serializable] sealed class NetzGeschichte{public string neu;public bool tor;public NetzGeschichtsschritt[] schritte;}
 const float GeschichteNahe=5,TorNahe=6; // NAHE und TOR_NAHE im Server
 static readonly Vector2 TorSued=new Vector2(0,-20.5f),TorNord=new Vector2(0,-27);
 NetzGeschichte netzGeschichte;string geschichteFolge="";float geschichteFrage;
 void GeschichteLoeschen(){netzGeschichte=null;geschichteFolge="";geschichteFrage=0;}
 bool NetzGeschichteMeldung(string typ,string json){
  if(typ!="geschichte")return false;
  var n=JsonUtility.FromJson<NetzGeschichte>(json);if(n==null)return true;
  n.schritte=Array.FindAll(n.schritte??new NetzGeschichtsschritt[0],s=>s!=null&&!string.IsNullOrEmpty(s.id)&&!string.IsNullOrEmpty(s.titel));
  foreach(var s in n.schritte)s.wege=Array.FindAll(s.wege??new NetzGeschichtsweg[0],w=>w!=null&&NetzKoordinate(w.x)&&NetzKoordinate(w.z));
  netzGeschichte=n;return true;
 }
 void GeschichteHolen(){geschichteFrage=Time.unscaledTime+30;HilfeSende("geschichte",NetzJson("geschichte"));}
 // Dem Schritt, den man selbst gewählt hat, sonst dem ersten offenen der Hauptgeschichte
 NetzGeschichtsschritt GeschichteZiel(){
  if(netzGeschichte==null)return null;
  return Array.Find(netzGeschichte.schritte,s=>s.Offen&&s.id==geschichteFolge)??Array.Find(netzGeschichte.schritte,s=>s.Offen&&s.strang=="haupt")??Array.Find(netzGeschichte.schritte,s=>s.Offen);
 }
 // Der nächste Weg mit einem festen Platz. Für „irgendein Gegner“ gibt es keinen.
 NetzGeschichtsweg GeschichteWeg(NetzGeschichtsschritt s){
  NetzGeschichtsweg r=null;if(s?.wege!=null)foreach(var w in s.wege)if((w.Ort||w.Leittier)&&(r==null||AushangWeit(w.x,w.z)<AushangWeit(r.x,r.z)))r=w;return r;
 }
 bool GeschichteHier(NetzGeschichtsweg w)=>w.Ort&&AushangWeit(w.x,w.z)<=GeschichteNahe;
 bool GeschichteBereit=>netzGeschichte!=null&&fahrt!=null&&!ImNetzraum&&NetzSelbst()?.hp>0&&NetzZielFigur(netzZiel)?.art!="held";
 bool AmTor(out bool nord){nord=false;if(!GeschichteBereit)return false;float s=Vector2.Distance(fahrt.p.ort,TorSued),n=Vector2.Distance(fahrt.p.ort,TorNord);nord=n<s;return Mathf.Min(s,n)<=TorNahe;}
 bool GeschichteStelle(out NetzGeschichtsschritt schritt,out NetzGeschichtsweg weg){
  schritt=null;weg=null;if(!GeschichteBereit)return false;
  foreach(var s in netzGeschichte.schritte)if(s.Offen)foreach(var w in s.wege)if(GeschichteHier(w)&&(weg==null||w.weg<weg.weg)){schritt=s;weg=w;}
  return weg!=null;
 }
 // Hinweis und Taste E an Ort und Stelle. Wer etwas abgibt, entscheidet das im Fenster.
 string GeschichteHinweis()=>GeschichteStelle(out var s,out _)?"E · "+NetzMeldungsText(s.titel):AmTor(out bool nord)?nord||netzGeschichte.tor?"E · Durch das stumme Tor":"E · Das stumme Tor":null;
 bool GeschichteTaste(){
  if(GeschichteStelle(out var s,out var w)){if(s.wege.Length>1||!string.IsNullOrEmpty(w.ware))GeschichteOeffnen(s.id);else GeschichteTu(s,w);return true;}
  if(!AmTor(out _))return false;
  if(HilfeFrei)HilfeSende("geschichteTor",NetzJson("geschichteTor"),t=>{HilfeSage(t);Melde(t,6);},GeschichteAbsage);return true;
 }
 void GeschichteAbsage(){if(fenster!="netzgeschichte"&&hilfeMeldung!="")NetzToast(hilfeMeldung,6);}
 void GeschichteTu(NetzGeschichtsschritt s,NetzGeschichtsweg w){
  if(HilfeFrei)HilfeSende("geschichteTun",NetzJson("geschichteTun","schritt",s.id,"weg",w.weg),t=>{HilfeSage(t);if(fenster!="netzgeschichte")Melde(t,9);},GeschichteAbsage);
 }
 void GeschichteOeffnen(string folge=""){if(folge!="")geschichteFolge=folge;Fenster("netzgeschichte");hilfeMeldung="";u.RolleZurueck("netzgeschichte");GeschichteHolen();}
 // Eine Zeile unter der eigenen Tafel: wohin es geht. Im Kampf schweigt sie.
 void GeschichteHud(){
  var s=GeschichteZiel();if(s==null||ImNetzraum||NetzZielFigur(netzZiel)?.art=="gegner")return;
  var w=GeschichteWeg(s);float y=EigeneNetzklasse.Kraft||NetzFuehrtTier?190:126,h=w==null?32:50;
  u.Grund(20,y,247,h,Dunkel,.84f);u.Grund(20,y,2,h,Gold,.9f);u.Belegt(20,y,247,h);
  u.Wort(NetzMeldungsText(s.titel),36,y+16,14,Elfen,0,0,0,1,217);if(w!=null)u.Wort(GeschichteHier(w)?"hier":AushangWo(w.x,w.z),36,y+36,13,Gold,0,0,0,1,217);
 }
 void NetzGeschichteSeite(){
  const float b=1000,h=690;NetzZeitTick();float x=Platte("Gemeinsame Welt","Deine Geschichte",b,h,out float y,false);
  if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)||u.Knopf("Schließen",x+b-212,y+h-62,180,42)){Fenster("");return;}
  if(weltprobeLeitung==null||!weltprobeLeitung.Bereit){u.Wort("Verbindung beendet.",x+32,y+150,16,Text);return;}
  float lx=x+32,ly=y+122,lb=b-76,lh=h-200;
  if(netzGeschichte==null){if(Time.unscaledTime>=geschichteFrage&&HilfeFrei)GeschichteHolen();u.Absatz(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung:"Deine Geschichte wird gelesen …",lx,ly+16,lb,16,Text);return;}
  RolleMitStick("netzgeschichte");float zy=u.Rolle("netzgeschichte",lx,ly,lb,lh);var ziel=GeschichteZiel();bool offen=false;
  foreach(var s in netzGeschichte.schritte)if(s.Offen){offen=true;zy=GeschichteKarte(s,s==ziel,lx,zy,lb);}
  if(!offen)zy=u.Absatz("Zurzeit ist kein Schritt offen.",lx+4,zy+18,lb,16,Text)+12;
  bool kopf=false;
  for(int i=netzGeschichte.schritte.Length-1;i>=0;i--){
   var s=netzGeschichte.schritte[i];if(s.Offen)continue;
   if(!kopf){kopf=true;u.Wort("Geschafft",lx+4,zy+20,18,Gold,3);zy+=44;}
   u.Wort(NetzMeldungsText(s.titel),lx+18,zy+10,16,Elfen,3,0,0,1,lb-40);zy=u.Absatz(HilfeText(s.text,300),lx+18,zy+34,lb-40,14,Text,0,1.3f)+16;
  }
  u.RollEnde(zy);HilfeFuss(lx,y+h-46,b-270);
 }
 float GeschichteKarte(NetzGeschichtsschritt s,bool folgt,float x,float y,float b){
  const float zeile=54;float h=48+s.wege.Length*zeile;u.Mulde(x,y,b,h);u.Grund(x,y,3,h,s.strang=="haupt"?Gold:Wasser,.9f);
  u.Wort(NetzMeldungsText(s.titel),x+18,y+22,18,Elfen,3,0,0,1,470);
  u.Wort((s.strang=="haupt"?"Hauptgeschichte":"Deine Herkunft")+(s.ep>0?" · "+s.ep+" EP":""),x+b-236,y+22,14,Gold,0,2,0,1,250);
  if(u.Knopf(folgt?"Wird angezeigt":"Anzeigen",x+b-216,y+8,200,30,folgt,!folgt,1,14))geschichteFolge=s.id;
  float zy=y+46;
  foreach(var w in s.wege){
   bool hier=GeschichteHier(w),platz=w.Ort||w.Leittier;
   u.Absatz(HilfeText(w.text,200),x+18,zy+10,b-420,14,Text,0,1.3f);
   u.Wort(!platz?"überall":hier?"hier":AushangWo(w.x,w.z),x+b-236,zy+17,14,hier?Stil.Gut:Gold,0,2,0,1,150);
   if(w.Ort){
    bool ware=!string.IsNullOrEmpty(w.ware),genug=!ware||NetzBestand(w.ware)>=w.menge;string name=ware?Klartext.Ware(NetzText(w.ware)):"";
    if(u.Knopf(!ware?"Hier tun":genug?w.menge+" "+name+" geben":"Kein "+name+" dabei",x+b-216,zy,200,36,hier&&genug,hier&&genug&&HilfeFrei,1,14))GeschichteTu(s,w);
   }else u.Wort("Im Kampf",x+b-116,zy+17,14,Text,0,1,0,1,190);
   zy+=zeile;
  }
  return y+h+8;
 }
 // Zeichen auf der Netzkarte
 void GeschichteKartenzeichen(Func<float,float,Vector2> ort,float bx,float by,float w,float h){
  if(netzGeschichte==null)return;var ziel=GeschichteZiel();var belegt=netzkarteBelegt;var namen=new List<(NetzGeschichtsschritt s,Vector2 q)>();
  // Erst alle Zeichen, dann die Namen: Ein Name liegt weder auf einem anderen Namen noch auf einem fremden Zeichen.
  foreach(var s in netzGeschichte.schritte){
   var g=s.Offen?GeschichteWeg(s):null;if(g==null)continue;var q=ort(g.x,g.z);if(q.x<bx+8||q.x>bx+w-8||q.y<by+8||q.y>by+h-8)continue;
   u.Raute(q.x,q.y,s==ziel?9:6,s.strang=="haupt"?Elfen:Wasser,1,true);belegt.Add(new Rect(q.x-9,q.y-9,18,18));namen.Add((s,q));
  }
  foreach(var (s,q) in namen){
   // Steht dicht darüber ein Zeichen des Aushangs, kommt der Name lieber nach unten.
   bool Dran(float ax,float az){var o=ort(ax,az);return Mathf.Abs(o.x-q.x)<200&&o.y<q.y+4&&o.y>q.y-34;}
   bool unten=netzAushang!=null&&(Array.Exists(netzAushang.stoerungen,a=>Dran(a.x,a.z))||Array.Exists(netzAushang.auftraege,a=>!a.nurDorf&&Dran(a.x,a.z)));
   string name=NetzMeldungsText(s.titel);float breit=u.Breite(name,13),best=float.MaxValue;bool links=false,tief=false;Rect platz=default;
   for(int i=0;i<4;i++){
    bool l=(q.x>bx+w*.6f)!=(i>=2),t=unten!=(i%2==1);var r=new Rect(l?q.x-13-breit:q.x+13,q.y+(t?14:-14)-8,breit,16);float wert=i;
    foreach(var o in belegt)if(o.Overlaps(r))wert+=10;if(r.xMin<bx+4||r.xMax>bx+w-4||r.yMin<by+2||r.yMax>by+h-2)wert+=100;
    if(wert<best){best=wert;links=l;tief=t;platz=r;}
   }
   belegt.Add(platz);u.Wort(name,q.x+(links?-13:13),q.y+(tief?14:-14),13,s.strang=="haupt"?Elfen:Wasser,0,links?2:0,0,1,Mathf.Max(40,links?q.x-bx-16:bx+w-q.x-16));
  }
 }
}
}
