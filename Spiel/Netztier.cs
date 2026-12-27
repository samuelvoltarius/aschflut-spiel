using System;
using System.Collections.Generic;
using UnityEngine;
using static Aschflut.Druck;
namespace Aschflut {
// Das Tier des Wildhüters in der gemeinsamen Welt (O66). Der Server führt es (Server/begleiter.py): Er allein kennt Leben, Ziel und Platz.
// Hier stehen Rufen und Fortschicken, die Karte unter der Lebensanzeige und das Bild; gezeichnet wird mit denselben Tieren wie im Einzelspiel.
public sealed class Netztier {
 public int id,von,raum,hp,maxhp,schild;public string name,lage="wach";public Vector2 ort;public float blick,rest,seit;
 public Grosstier koerper;public bool frisch=true,platzDa;public Vector2 platz,platzVon,platzTier,faelltNach;public int gegner;public float seite,faellt;public float eilt,still,bissAb,kampfBis;
 public bool Ohnmacht=>lage=="ohnmacht";public float Anteil=>maxhp>0?Mathf.Clamp01((float)hp/maxhp):0;
 public float RestJetzt=>Mathf.Max(0,rest-(Time.unscaledTime-seit));
}
public partial class Fahrt {
 [NonSerialized]public readonly Dictionary<int,Netztier> Netztiere=new Dictionary<int,Netztier>();
 [NonSerialized]readonly List<Grosstier> netzTierbilder=new List<Grosstier>();
 // Nur was im selben Raum steht wie die eigene Figur
 public IReadOnlyList<Grosstier> NetzTierbilder=>netzTierbilder;
 const float NetzTierSprung=9,NetzTierRuhe=14;
 // Neues vom Server. „frisch“: Das Tier war bisher nicht zu sehen.
 internal Netztier NetzTierStand(int id,int von,Tierart art,string name,Vector2 ort,int raum,float blick,string aktion,int hp,int maxhp,string lage,int schild,float rest){
  bool neu=!Netztiere.TryGetValue(id,out var n)||n.koerper.art!=art;if(neu)Netztiere[id]=n=new Netztier{id=id,von=von};
  if(neu){
   // Gestalt aus Besitzer und Art: Jeder sieht dasselbe Tier, und beim nächsten Rufen kommt es wieder.
   int saat=von*31+(int)art*7+5;Grosstier.Eigenart(saat,out float mass,out float ton);
   n.koerper=new Grosstier{art=art,kennung="netz-"+id,saat=saat,mass=mass,ton=ton,zu=new Tierling{art=(int)art,name=name,vertrauen=.8f},ort=ort,winkel=-blick*Mathf.Deg2Rad,zeit=id*3.1f,tat=Wildtat.Folgt};
  }
  var b=n.koerper;float weit=Vector2.Distance(b.ort,ort),t=Time.unscaledTime;string vor=n.lage;
  if(n.raum!=raum||weit>NetzTierSprung){n.frisch=true;b.ort=ort;b.tempo=0;weit=0;}
  n.name=name;n.raum=raum;n.ort=ort;n.blick=blick;n.hp=hp;n.maxhp=maxhp;n.lage=lage;n.schild=schild;n.rest=rest;n.seit=t;b.zu.leben=n.Anteil;b.zu.ohnmacht=n.Ohnmacht?1:0;
  n.eilt=Mathf.Clamp(weit/.22f,.6f,b.Werte.lauf*1.9f); // Bilder kommen alle .2 s
  if(aktion=="schlag"&&t>=n.bissAb){bool baer=art==Tierart.Baer;if(t>n.kampfBis)NetzTierruf(n,Tierruf.Knurren);n.bissAb=t+.6f;n.kampfBis=t+5;WhBiss(b,baer?.2f:.1f);NetzTierruf(n,Tierruf.Biss);}
  if(neu)NetzTierruf(n,Tierruf.Freude);else if(vor!=lage)NetzTierruf(n,lage=="wach"?Tierruf.Freude:Tierruf.Winseln);
  return n;
 }
 void NetzTierruf(Netztier n,Tierruf r){
  if(n.raum!=NetzRaum||Vector2.Distance(n.ort,p.ort)>26)return;if(Tierrufe.Count>=8)Tierrufe.RemoveAt(0);
  Tierrufe.Add(new Tierlaut{baer=n.koerper.art==Tierart.Baer,ruf=r,ort=n.ort,mass=n.koerper.mass,nr=++TierrufZahl});
 }
 // Nur das Bild: Der Server schickt das Tier auf dem kürzesten Weg, also oft auf denselben Punkt wie den Besitzer oder genau vor ihn. Trefferweite und Werte rechnet er mit seinem Ort.
 // Im Kampf geht es den Gegner von der Flanke an, 60 bis 90 Grad neben der Linie zum Besitzer. Verletzt oder ohnmächtig ist es neben dem Kampf, sonst neben dem Besitzer.
 internal struct NetzTiernachbar{public int id;public bool feind;public Vector2 ort;}
 internal readonly List<NetzTiernachbar> NetzTierumfeld=new List<NetzTiernachbar>();
 static readonly float[] NetzTierflanke={75,60,90};
 float NetzTierPlatzwert(Netztier n,Vector2 q,Vector2 ab){
  if(!g.Frei(q,.4f,Offen)||!g.Direkt(ab,q,.3f,Offen))return 99;float w=0;
  foreach(var a in NetzTierumfeld)if(a.id!=n.gegner){float d=(a.ort-q).sqrMagnitude;if(d<1.2f)w+=3;}
  foreach(var a in Netztiere.Values)if(a!=n&&a.raum==n.raum&&(a.koerper.ort-q).sqrMagnitude<1.4f)w+=2;
  return w;
 }
 // Beide Seiten der Linie „von“ → „nach“ um den Punkt „um“; die bisherige Seite bleibt, solange sie frei ist.
 bool NetzTierSeite(Netztier n,Vector2 um,Vector2 linie,float weit,float[] winkel,out Vector2 platz){
  platz=n.ort;float best=90,neu=0;float grund=Mathf.Atan2(linie.y,linie.x);float jetzt=linie.x*(n.koerper.ort-um).y-linie.y*(n.koerper.ort-um).x;
  for(int s=-1;s<=1;s+=2)for(int i=0;i<winkel.Length;i++){
   float w=grund+s*winkel[i]*Mathf.Deg2Rad;var q=um+new Vector2(Mathf.Cos(w),Mathf.Sin(w))*weit;
   float wert=NetzTierPlatzwert(n,q,um)+i*.3f+(n.seite!=0?(s==n.seite?0:1.5f):s*jetzt>0?0:.4f);if(wert<best){best=wert;platz=q;neu=s;}
  }
  if(neu==0)return false;n.seite=neu;return true;
 }
 static readonly float[] NetzTierdaneben={90,110,70};
 bool NetzTierGegner(Netztier n,out Vector2 ort){
  // Der Gegner, vor dem es am Server steht und zu dem es dort schaut; der bisherige bleibt, solange er nah ist.
  ort=default;float best=5;int wer=0;var blick=Richtung(-n.blick*Mathf.Deg2Rad);
  foreach(var a in NetzTierumfeld)if(a.feind){var d=a.ort-n.ort;float w=d.magnitude-Vector2.Dot(d.normalized,blick)-(a.id==n.gegner?.8f:0);if(w<best&&d.sqrMagnitude<36){best=w;wer=a.id;ort=a.ort;}}
  if(wer!=n.gegner)n.seite=0;n.gegner=wer;return wer!=0;
 }
 Vector2 NetzTierPlatz(Netztier n,Vector2? besitzer){
  if(!(besitzer is Vector2 o))return n.ort;var b=n.koerper;bool baer=b.art==Tierart.Baer;float weit=baer?1.55f:1.25f;
  if((Time.unscaledTime<n.kampfBis||n.lage!="wach")&&(n.ort-o).sqrMagnitude<64&&NetzTierGegner(n,out var z)&&(z-o).sqrMagnitude is float e&&e>.04f&&e<100){
   n.platzDa=false;var linie=(o-z).normalized;
   if(n.lage=="wach"){if(NetzTierSeite(n,z,linie,Mathf.Clamp((n.ort-z).magnitude,baer?1.8f:1.5f,3.2f),NetzTierflanke,out var q))return q;}
   else if(NetzTierSeite(n,n.Ohnmacht?Vector2.Lerp(o,z,.35f):o,linie,baer?2.2f:1.9f,NetzTierdaneben,out var q))return q;
  }else{n.gegner=0;n.seite=0;}
  if((n.ort-o).sqrMagnitude>=weit*weit)return n.ort;
  // Der gewählte Platz gilt, bis Tier oder Besitzer sich bewegen; sonst pendelte es zwischen zwei gleich guten.
  if(n.platzDa&&(n.platzVon-o).sqrMagnitude<.01f&&(n.platzTier-n.ort).sqrMagnitude<.01f)return n.platz;
  var bei=(b.ort-o).sqrMagnitude<.2f?o+Richtung((n.von==NetzEigeneId?p.winkel:b.winkel)+2.1f)*weit:b.ort;var best=n.ort;float wert=99;
  for(int i=0;i<12;i++){var q=o+Richtung(i*Mathf.PI/6)*weit;float w=Vector2.Distance(q,n.ort)+.6f*Vector2.Distance(q,bei)+NetzTierPlatzwert(n,q,o);if(w<wert&&w<90){wert=w;best=q;}}
  n.platzDa=true;n.platzVon=o;n.platzTier=n.ort;return n.platz=best;
 }
 // Gleitet zwischen zwei Bildern des Servers; Wege und Hindernisse hat er schon geprüft.
 internal void NetzTiereTick(float dt,Func<int,Vector2?> wo){
  netzTierbilder.Clear();foreach(var n in Netztiere.Values){
   if(n.raum!=NetzRaum)continue;var b=n.koerper;netzTierbilder.Add(b);b.zeit+=dt;
   // Ohnmächtig sinkt es neben dem Kampf nieder und bleibt dort liegen; bis dahin bleiben ihm höchstens 1,2 s.
   Vector2 ziel;if(!n.Ohnmacht){n.faellt=0;ziel=NetzTierPlatz(n,wo(n.von));}else{if(n.faellt<=0||n.frisch){n.faellt=1.2f;n.faelltNach=NetzTierPlatz(n,wo(n.von));}ziel=n.faelltNach;}
   var rest=ziel-b.ort;if(n.frisch){n.frisch=false;b.ort=ziel;rest=Vector2.zero;if(n.Ohnmacht)n.faellt=.001f;}
   float d=rest.magnitude;bool sinkt=n.Ohnmacht;if(sinkt&&n.faellt>.001f){n.faellt=Mathf.Max(.001f,n.faellt-dt);sinkt=n.faellt<=.001f||d<.1f;if(sinkt)n.faellt=.001f;}
   bool geht=d>.05f&&!sinkt&&b.liegen<.3f;float eile=Mathf.Max(n.eilt,Mathf.Min(d*3.5f,b.Werte.lauf));
   if(geht){
    b.tempo=Mathf.MoveTowards(b.tempo,eile,dt*30);float l=Mathf.Min(d,b.tempo*dt);b.ort+=rest/d*l;b.lauf+=l;
    if(d>.15f)b.winkel+=Mathf.Clamp(Abstand(b.winkel,Winkel(rest)),-dt*7,dt*7);
   }else{
    b.tempo=Mathf.MoveTowards(b.tempo,0,dt*14);
    if(b.liegen<.5f&&!n.Ohnmacht){
     float hin=-n.blick*Mathf.Deg2Rad;if(n.gegner!=0)foreach(var a in NetzTierumfeld)if(a.id==n.gegner)hin=Winkel(a.ort-b.ort); // es steht anders als am Server, also schaut es selbst hin
     b.winkel+=Mathf.Clamp(Abstand(b.winkel,hin),-dt*5,dt*5);
    }
   }
   bool kampf=Time.unscaledTime<n.kampfBis;n.still=geht||kampf?0:n.still+dt;
   TierHaltung(b,dt,sinkt||n.still>NetzTierRuhe,false,n.still>0&&n.still<4,kampf&&n.lage=="wach");
  }
 }
}
public partial class Ablauf {
 [Serializable] sealed class NetzTierbild{public int id,von,hp,maxhp,schild;public string art,name,aktion,lage;public float x,z,blick,rest;}
 [Serializable] sealed class NetzTierart{public string art,name;public int leben,biss;public float pause,lauf;}
 [Serializable] sealed class NetzTierarten{public NetzTierart[] tiere;}
 NetzTierart[] netzTierarten;
 // Aus der Nachricht „wege“: nur Klassen mit Tier haben Einträge.
 bool NetzFuehrtTier=>netzTierarten!=null&&netzTierarten.Length>0;
 Netztier NetzMeinTier{get{if(fahrt==null||weltprobeLeitung==null)return null;foreach(var n in fahrt.Netztiere.Values)if(n.von==weltprobeLeitung.Selbst)return n;return null;}}
 void NetzTierLoeschen(){netzTierarten=null;fahrt?.Netztiere.Clear();}
 static bool NetzTierkennung(string s,out Tierart a){a=s=="baer"?Tierart.Baer:Tierart.Wolf;return s=="wolf"||s=="baer";} // andere Arten kennt das Bild nicht
 void NetzTierartenLesen(string json){var t=JsonUtility.FromJson<NetzTierarten>(json)?.tiere;netzTierarten=t==null?null:Array.FindAll(t,a=>a!=null&&NetzTierkennung(a.art,out _)&&!string.IsNullOrEmpty(a.name));}
 bool NetzTierMeldung(string typ,string json){
  if(typ=="gefaehrteFort"){var w=JsonUtility.FromJson<NetzTierbild>(json);if(w!=null)fahrt?.Netztiere.Remove(w.id);return true;}
  if(typ!="gefaehrte")return false;
  var g=JsonUtility.FromJson<NetzTierbild>(json);if(fahrt==null||g==null||g.id<=0||g.von<=0||g.maxhp<=0||!NetzKoordinate(g.x)||!NetzKoordinate(g.z)||!NetzKoordinate(g.blick)||!NetzTierkennung(g.art,out var art))return true;
  int raum=Netzraum.Verlege(ref g.x,ref g.z);
  fahrt.NetzTierStand(g.id,g.von,art,NetzText(g.name),new Vector2(g.x,g.z),raum,g.blick,g.aktion,Mathf.Clamp(g.hp,0,g.maxhp),g.maxhp,g.lage??"wach",Mathf.Max(0,g.schild),Mathf.Clamp(g.rest,0,600));return true;
 }
 // Im Gebiet der gemeinsamen Welt gibt es keine Wildtiere, nur die Tiere der Wildhüter. Das Netz lädt erst, wenn eines da ist.
 void NetzTierbildAnlegen(Fahrt f){talfauna=new Talfauna(f,bau.ort,true);talfauna.Schatten(spiegel);talfauna.Spur=(id,welt,dt,art,skala)=>bodenfeld?.Spur(id,welt,dt,art,skala);}
 Vector2? NetzTierBesitzer(int id){if(id==weltprobeLeitung?.Selbst)return fahrt.p.ort;var n=NetzZielFigur(id);return n==null?(Vector2?)null:new Vector2(n.x,n.z);}
 void NetzTierBildTick(Fahrt f,float dt){
  var um=f.NetzTierumfeld;um.Clear();if(f.Netztiere.Count>0&&weltprobeLeitung!=null)foreach(var n in weltprobeLeitung.Figuren)if(n!=null&&n.raum==f.NetzRaum&&(n.hp>0||n.art=="held"))um.Add(new Fahrt.NetzTiernachbar{id=n.id,feind=n.art=="gegner",ort=n.id==weltprobeLeitung.Selbst?f.p.ort:new Vector2(n.x,n.z)});
  f.NetzTiereTick(dt,NetzTierBesitzer);WildhueterToene();}

 // ---- Rufen und Fortschicken
 string NetzTierTaste=>"0";
 bool NetzTierTasten(){if(!NetzFuehrtTier||!Gedrueckt(KeyCode.Alpha0))return false;NetzTierOeffnen();return true;}
 void NetzTierOeffnen(){Fenster("netztier");hilfeMeldung="";if(HilfeFrei)HilfeSende("wege",NetzJson("wege"));} // die Werte hängen am Klassenweg
 void NetzTierRufen(string art)=>HilfeSende("tierRufen",NetzJson("tierRufen","art",art),NetzTierFertig);
 void NetzTierFort()=>HilfeSende("tierGehen",NetzJson("tierGehen"),NetzTierFertig);
 void NetzTierFertig(string text){if(fenster=="netztier")Fenster("");NetzToast(text);}
 static string NetzTierZustand(Netztier n)=>n.Ohnmacht?"Ohnmächtig  ·  "+(n.RestJetzt>0?Mathf.CeilToInt(n.RestJetzt)+" s":"kommt zu sich"):n.lage=="zurueck"?"Verletzt, zieht sich zurück":Time.unscaledTime<n.kampfBis?"Kämpft mit dir":"Folgt dir";
 // Karte an der Stelle der Klassenkraft: Klassen mit Tier haben keine.
 void NetzTierHud(){
  if(!NetzFuehrtTier||EigeneNetzklasse.Kraft)return;var n=NetzMeinTier;float x=20,y=123,b=247,h=n==null?34:60;
  u.Grund(x,y,b,h,Dunkel,.84f);u.Grund(x,y,2,h,EigeneNetzklasse.Farbe,.95f);u.Belegt(x,y,b,h);
  if(n==null){u.Wort(NetzTierTaste+"  ·  Tier rufen",36,y+17,14,Gold,0,0,0,1,215);return;}
  u.Wort(n.name,36,y+15,15,Elfen,0,0,0,1,130);u.Wort(n.hp+" / "+n.maxhp,253,y+15,13,Elfen,0,2);
  u.Grund(34,y+28,219,4,0x38252a);u.Grund(34,y+28,219*n.Anteil,4,n.lage=="wach"?0x86a857:0xb64c52);if(n.schild>0)u.Grund(34,y+25,219*Mathf.Clamp01((float)n.schild/n.maxhp),2,Wasser);
  u.Wort(NetzTierZustand(n),34,y+46,13,n.lage=="wach"?Text:Gold,0,0,0,1,195);u.Wort(NetzTierTaste,253,y+46,13,Gold,0,2);
 }
 // Schild über dem Tier: das eigene mit Namen, fremde mit Besitzer. Weicht Namen und Tafeln aus.
 void NetzTierschilder(){
  var f=fahrt;if(f==null||!Frei)return;float grad=13*HudLupe/u.textSkala;
  foreach(var n in f.Netztiere.Values){
   if(n.raum!=f.NetzRaum||Vector2.Distance(n.koerper.ort,f.p.ort)>15)continue;bool mein=n.von==weltprobeLeitung?.Selbst;
   var welt=f.g.Szene(n.koerper.ort,n.koerper.art==Tierart.Baer?1.75f:1.35f);if(!WeltBeschriftungSichtbar(welt))continue;
   string wer=mein?null:NetzZielFigur(n.von)?.name,text=string.IsNullOrEmpty(wer)?n.name:n.name+" · "+NetzText(wer);Vector2 p=Kartenort(welt);
   float breite=Mathf.Clamp(u.Breite(text,grad)+22,60,300),hoch=Mathf.Round(grad*u.textSkala+9);var r=new Rect(Mathf.Round(p.x-breite*.5f),Mathf.Round(p.y-hoch-1),breite,hoch+1);
   if(r.xMin<14||r.xMax>u.w-14||r.yMin<88||r.yMax>u.h-100)continue;bool belegt=false;for(int i=0;i<netzNamenszahl;i++)belegt|=r.Overlaps(netzNamen[i]);foreach(var q in netzTafeln)belegt|=r.Overlaps(q);if(belegt)continue;
   u.Grund(r.x,r.y,r.width,hoch,Dunkel,.76f);u.Wort(text,r.center.x,r.y+hoch*.5f,grad,mein?0xb9d68c:Elfen,0,1,0,1,breite-9);
   if(n.hp<n.maxhp){u.Grund(r.x,r.y+hoch-1,breite,2,0x38252a);u.Grund(r.x,r.y+hoch-1,breite*n.Anteil,2,0x86a857);}
  }
 }
 void NetzTierSeite(){
  const float b=820,h=560,lb=b-64;NetzZeitTick();float x=Platte(EigeneNetzklasse.Name,"Dein Tier",b,h,out float y,false),lx=x+32,ly=y+118,unten=y+h-68;var n=NetzMeinTier;
  if(u.Knopf("×",x+b-66,y+24,39,39,false,true,0,25)||u.Knopf("Schließen",x+b-212,unten,180,42)){HilfeZurueck();return;}
  if(!NetzFuehrtTier){u.Absatz(hilfeSchlecht&&hilfeMeldung!=""?hilfeMeldung:"Die Tiere werden geholt …",lx,ly+16,lb,16,Text);return;}
  u.Absatz("Es greift an, was du triffst, und folgt dir sonst. Verletzt zieht es sich zurück. Es wird ohnmächtig, stirbt aber nie.",lx,ly+6,lb,15,Text,0,1.3f);
  int zahl=netzTierarten.Length;float f=u.textSkala,ky=ly+30+34*f,kb=(lb-(zahl-1)*14)/zahl,kh=unten-ky-44;
  for(int i=0;i<zahl;i++){
   var a=netzTierarten[i];float kx=lx+i*(kb+14),zy=ky+18+12*f;bool da=n!=null&&n.koerper.art==(a.art=="baer"?Tierart.Baer:Tierart.Wolf);
   u.Mulde(kx,ky,kb,kh,.6f,da?Gold:Stil.Bronze,da?.8f:.3f);u.Wort(a.name,kx+16,zy,20,Elfen,3,0,0,1,kb-50);if(da)u.Symbol("haken",kx+kb-22,zy,8,Gold);
   void Zeile(int nr,string was,string wert){float q=zy+8+nr*23*f;u.Wort(was,kx+16,q,15,Text);u.Wort(wert,kx+kb-16,q,15,Elfen,0,2);}
   Zeile(1,"Leben",da?n.hp+" / "+n.maxhp:a.leben.ToString());Zeile(2,"Biss",a.biss+" je "+a.pause.ToString("0.0#",System.Globalization.CultureInfo.GetCultureInfo("de-DE"))+" s");Zeile(3,"Tempo",a.lauf.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("de-DE"))+" m/s");
   if(da)u.Wort(NetzTierZustand(n),kx+16,zy+8+4*23*f,15,Gold,0,0,0,1,kb-32);
   if(u.Knopf(da?"Fortschicken":n==null?"Rufen":"Stattdessen rufen",kx+16,ky+kh-54,kb-32,42,!da&&n==null,HilfeFrei)){if(da)NetzTierFort();else NetzTierRufen(a.art);}
  }
  float fy=ky+kh+22;if(hilfeMeldung!=""||hilfeOffen!=null&&hilfeOffen.art!="wege")HilfeFuss(lx,fy,lb-190);
  else u.Absatz("Rufen und Fortschicken gehen nur außerhalb des Kampfes. Ein Wechsel heilt nicht.",lx,fy,lb-190,14,Text);
 }
}
}
