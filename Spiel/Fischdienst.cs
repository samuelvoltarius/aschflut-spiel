using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// D34: Fischereidienst am Wehrbecken. Der vorhandene Fischerboot-Kern und
// die vorhandene Darstellung bleiben unveraendert; dieses Modul liefert
// Ufer, Wasser, Wetter, endlichen Fangbestand, Berufsanbindung,Posten und
// die Spieler-/Bewohnerfuehrung. Alle Mengen und Dauern sind Spielannahmen.
[Serializable] public sealed class FischdienstZustand {
 public int version=1;
 public bool bereit;
 public float seeX,seeZ,landX,landZ,npcX,npcZ,ankerX,ankerZ;
 public string[] fangName=new string[0];
 public float[] fangX=new float[0],fangZ=new float[0],fangR=new float[0],fangIntervall=new float[0];
 public int[] fangBestand=new int[0],fangAnfang=new int[0];
 public string boot;
 public Ortswirtschaft buch;
 public int geliefert,verkauft,verbraucht,npcFahrten,spielerFahrten,npcZiel,npcTour,spielerTour,bergung;
 public float npcPause,letzteAbnahme,letzterVerkauf;
 public bool spielerFrisch,spielerAbgelegt;
 public Vector2 See=>new Vector2(seeX,seeZ);
 public Vector2 Land=>new Vector2(landX,landZ);
 public Vector2 Npc=>new Vector2(npcX,npcZ);
 public Vector2 Anker=>new Vector2(ankerX,ankerZ);
 public int FangAnzahl=>fangX!=null?fangX.Length:0;
 public Vector2 FangPunkt(int i)=>new Vector2(fangX[i],fangZ[i]);
 public static bool Leer(FischdienstZustand d){
  if(d==null)return true;
  if(d.bereit||!string.IsNullOrEmpty(d.boot))return false;
  if(d.buch!=null){
   var w=d.buch;
   bool leerBuch=(w.Orte==null||w.Orte.Count==0)&&(w.Akteure==null||w.Akteure.Count==0)&&(w.Felder==null||w.Felder.Count==0)&&(w.Fracht==null||w.Fracht.Count==0)&&(w.Strecken==null||w.Strecken.Count==0)&&(w.Vorfaelle==null||w.Vorfaelle.Count==0)&&(w.Waagebuch==null||w.Waagebuch.Count==0)&&
     !w.Eroeffnet&&!w.Pausiert&&w.Takt==0&&w.Folge==0&&w.Rest==0f&&w.GeldEingelegt==0;
   if(!leerBuch)return false;
  }
  if(d.geliefert!=0||d.verkauft!=0||d.verbraucht!=0||d.npcFahrten!=0||d.spielerFahrten!=0||d.npcZiel!=0||d.npcTour!=0||d.spielerTour!=0||d.bergung!=0)return false;
  if(d.npcPause!=0f||d.letzteAbnahme!=0f||d.letzterVerkauf!=0f||d.spielerFrisch||d.spielerAbgelegt)return false;
  if(d.seeX!=0f||d.seeZ!=0f||d.landX!=0f||d.landZ!=0f||d.npcX!=0f||d.npcZ!=0f||d.ankerX!=0f||d.ankerZ!=0f)return false;
  if(d.fangName!=null&&d.fangName.Length>0)return false;
  if(d.fangX!=null&&d.fangX.Length>0)return false;
  if(d.fangZ!=null&&d.fangZ.Length>0)return false;
  if(d.fangR!=null&&d.fangR.Length>0)return false;
  if(d.fangIntervall!=null&&d.fangIntervall.Length>0)return false;
  if(d.fangBestand!=null&&d.fangBestand.Length>0)return false;
  if(d.fangAnfang!=null&&d.fangAnfang.Length>0)return false;
  return true;
 }
}
public partial class Fahrt {
 public const string FischPosten="weiher.fischerposten",FischAbnehmer="weiher.abnehmer",FischSpieler="spieler",FischNpc="fischer.gesell";
 // Spielannahmen: Reisetiefgang fuer hoechstens eine Netzfuhre (10 Fische),
 // Uferbedarf fuer den leeren Anlegeplatz, Suchradius um die Zone Wehrbecken.
 const float FischReiseBedarf=.59f,FischUferBedarf=.692f,FischSuchRadius=58f;
 const int FischMaxFang=3;
 public Func<Vector2,FischerbootWetter> FischWetterQuelle;
 Fischerboot fischBoot;
 float fischNaechsteSuche;
 Vector2 fischEingabe;
 public bool FischSpielerImBoot=>g!=null&&g.Bruch&&fischBoot!=null&&fischBoot.AktiverAkteur==0;
 public Fischerboot FischBootJetzt=>fischBoot;
 public FischdienstZustand FischZustand=>s.fischdienst;
 public float FischKurs=>fischBoot!=null?fischBoot.Kurs:0f;
 public static string FischPruefenZustand(FischdienstZustand d){
  if(d==null||d.version!=1||!d.bereit)return "Fischdienstzustand";
  float[] lage={d.seeX,d.seeZ,d.landX,d.landZ,d.npcX,d.npcZ,d.ankerX,d.ankerZ};
  foreach(float v in lage)if(float.IsNaN(v)||float.IsInfinity(v)||Abs(v)>100000f)return "Fischdienstlage";
  int n=d.FangAnzahl;
  if(n<1||n>FischMaxFang||d.fangName==null||d.fangName.Length!=n||d.fangX==null||d.fangX.Length!=n||d.fangZ==null||d.fangZ.Length!=n||d.fangR==null||d.fangR.Length!=n||
     d.fangIntervall==null||d.fangIntervall.Length!=n||d.fangBestand==null||d.fangBestand.Length!=n||d.fangAnfang==null||d.fangAnfang.Length!=n)return "Fischfangstellen";
  for(int i=0;i<n;i++){
   if(float.IsNaN(d.fangX[i])||float.IsInfinity(d.fangX[i])||float.IsNaN(d.fangZ[i])||float.IsInfinity(d.fangZ[i])||Abs(d.fangX[i])>100000f||Abs(d.fangZ[i])>100000f)return "Fischfangstelle";
   if(float.IsNaN(d.fangR[i])||float.IsInfinity(d.fangR[i])||d.fangR[i]<=0f||d.fangR[i]>12f||float.IsNaN(d.fangIntervall[i])||float.IsInfinity(d.fangIntervall[i])||d.fangIntervall[i]<=0f||d.fangIntervall[i]>120f)return "Fischradius";
   if(d.fangName[i]==null||d.fangName[i].Length==0||d.fangName[i].Length>40)return "Fischfangname";
   if(d.fangAnfang[i]<=0||d.fangAnfang[i]>999||d.fangBestand[i]<0||d.fangBestand[i]>d.fangAnfang[i])return "Fischbestand";
  }
  if(string.IsNullOrEmpty(d.boot)||d.boot.Length>200000)return "Fischbootdaten";
  if(d.buch==null||d.buch.Orte==null||d.buch.Akteure==null||d.buch.Waagebuch==null||d.buch.Fracht==null||d.buch.Bilanz()!=null||d.buch.Akt(FischPosten)==null||d.buch.Akt(FischSpieler)==null||d.buch.Akt(FischAbnehmer)==null)return "Fischposten";
  if(d.geliefert<0||d.verkauft<0||d.verbraucht<0||d.npcFahrten<0||d.spielerFahrten<0||d.npcTour<0||d.spielerTour<0||d.npcZiel<0||d.npcZiel>FischMaxFang)return "Fischzaehler";
  if(d.bergung<0||d.bergung>100000)return "Fischbergung";
  if(float.IsNaN(d.npcPause)||float.IsInfinity(d.npcPause)||d.npcPause<0f||d.npcPause>1000000f)return "Fischpause";
  if(float.IsNaN(d.letzteAbnahme)||float.IsInfinity(d.letzteAbnahme)||d.letzteAbnahme<0f||float.IsNaN(d.letzterVerkauf)||float.IsInfinity(d.letzterVerkauf)||d.letzterVerkauf<0f)return "Fischzeiten";
  return null;
 }
 public float FischWasserstand(Vector2 p){
  if(g==null||!g.Bruch)return 0f;
  return Wasserreise.Stand(g,p);
 }
 public float FischTiefe(Vector2 p){
  if(g==null||!g.Bruch||g.zones==null||g.zones.Length<=4)return 0f;
  if(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y))return 0f;
  // Wasserstand und Boden kommen aus derselben Abfrage wie beim Schwimmen.
  return Wasserreise.Tiefe(g,p);
 }
 FischerbootWetter FischWetterMethode(Vector2 p){
  if(FischWetterQuelle!=null)return FischWetterQuelle(p);
  float t=k!=null?k.zeit:0f;
  float w=1.04f+(.555f+.263f*Cos(t*.419f))*(.5f+.5f*Sin(t*.486f));
  return new FischerbootWetter{regen=0f,sturm=Clamp01((w-1.8f)/5f),temperatur=16f,wind=new Vector2(.62f,.78f)*(w*.6f)};
 }
 FischerbootGewaesser FischGewaesser(Vector2 p){
  float t=FischTiefe(p);float stand=FischWasserstand(p);var w=FischWetterMethode(p);
  float wellen=Clamp01(.08f+.34f*w.sturm+.12f*w.regen+w.wind.magnitude*.025f);
  return new FischerbootGewaesser{stand=stand,tiefe=t,land=t<=.0001f,stroemung=Vector2.zero,wellen=wellen};
 }
 int FischBestand(int id){
  var d=s.fischdienst;int i=id-1;
  return d!=null&&i>=0&&d.fangBestand!=null&&i<d.fangBestand.Length?d.fangBestand[i]:0;
 }
 int FischEntnehmen(int id,int menge){
  var d=s.fischdienst;int i=id-1;
  if(d==null||menge<=0||d.fangBestand==null||i<0||i>=d.fangBestand.Length)return 0;
  int n=Min(d.fangBestand[i],menge);if(n<=0)return 0;
  d.fangBestand[i]-=n;geaendert=true;return n;
 }
 int FischFrachtAbnahme(int akteur,int menge){
  var d=s.fischdienst;if(d==null||d.buch==null||menge<=0)return 0;
  int n=Clamp(menge,0,50);if(n<=0)return 0;
  KetteVerschleiss(GeraetBoot,.03f);KetteVerschleiss(GeraetNetz,.03f);
  if(akteur==1&&FischAnsDorf(n)){d.geliefert+=n;geaendert=true;return n;}
  // Erst den Platz im bestehenden Spielerlager pruefen: ein volles Lager
  // darf weder Ware im Posten anhaeufen noch Erfahrung oder eine Lieferung buchen.
  if((long)d.buch.Bestand(FischSpieler,"fisch")+n>Ortswirtschaft.MaxMenge)return 0;
  if(!d.buch.Gewinnen(FischPosten,"fisch",n))return 0;
  if(!d.buch.Uebertragen(FischPosten,FischSpieler,"fisch",n,0)){
   d.buch.Verbrauchen(FischPosten,"fisch",n);
   return 0;
  }
  d.geliefert+=n;
  if(akteur==0)d.spielerFahrten++;
  geaendert=true;return n;
 }
 bool FischWirtschaftAnlegen(FischdienstZustand d){
  var w=new Ortswirtschaft();int ort=w.OrtAnlegen("Wehrbecken",100);
  if(ort!=0||!w.Akteur(FischPosten,2,ort,12,"fischerei",FischPosten)||!w.Akteur(FischSpieler,0,ort,1,"",FischSpieler))return false;
  w.Akt(FischSpieler).Spieler=true;
  if(!w.Akteur(FischAbnehmer,4,ort,1,"raeucherei",FischAbnehmer)||!w.GeldEinlegen(FischAbnehmer,5000)||!w.Eroeffnen())return false;
  d.buch=w;return true;
 }
 bool FischLinieTief(Vector2 a,Vector2 b,float bedarf){
  float d=Vector2.Distance(a,b);if(float.IsNaN(d)||float.IsInfinity(d))return false;
  int n=Max(1,CeilToInt(d/.3f));
  for(int i=0;i<=n;i++)if(FischTiefe(Vector2.Lerp(a,b,i/(float)n))<bedarf)return false;
  return true;
 }
 struct FischOrt{public Vector2 p;public float t;}
 bool FischUferSuchen(Vector2 z0,Vector2 see,float ankerBedarf,float fangBedarf,float maxNah,out Vector2 land,out Vector2 anker,out Vector2 npc,out List<FischOrt> fangs){
  land=anker=npc=default;fangs=new List<FischOrt>();
  var kandidaten=new List<FischOrt>();
  for(float dx=-28f;dx<=28f;dx+=1.1f)for(float dz=-28f;dz<=28f;dz+=1.1f){
   Vector2 q=see+new Vector2(dx,dz);
   if((q-z0).sqrMagnitude>FischSuchRadius*FischSuchRadius)continue;
   float t=FischTiefe(q);
   if(t>=fangBedarf)kandidaten.Add(new FischOrt{p=q,t=t});
  }
  for(int i=0;i<kandidaten.Count;i++)for(int j=i+1;j<kandidaten.Count;j++)if(kandidaten[j].t>kandidaten[i].t){var h=kandidaten[i];kandidaten[i]=kandidaten[j];kandidaten[j]=h;}
  var vor=new List<FischOrt>();
  for(int i=0;i<kandidaten.Count&&vor.Count<28;i++){
   bool weit=true;foreach(var e in vor)if(Vector2.Distance(e.p,kandidaten[i].p)<2.4f){weit=false;break;}
   if(weit)vor.Add(kandidaten[i]);
  }
  if(vor.Count==0)return false;
  Vector2 von=g.altar.P;
  float best=float.MaxValue;Vector2 bL=default,bA=default,bN=default;var bF=new List<FischOrt>();
  for(int ai=0;ai<360;ai++){
   float a=ai*2f*PI/360f;Vector2 dir=Richtung(a);
   if(dir.x<.04f&&dir.y<.04f)continue;
   bool wasser=false;
   for(float r=1.5f;r<=FischSuchRadius;r+=.25f){
    Vector2 q=see+dir*r;if((q-z0).sqrMagnitude>FischSuchRadius*FischSuchRadius)break;
    float t=FischTiefe(q);
    if(t>=ankerBedarf)wasser=true;
    if(t>.005f)continue;
    if(!wasser)break;
    Vector2 lp=q;
    for(float o=0f;o<=4.2f;o+=.1f){var c=q+dir*o;if(FischTiefe(c)<=.001f&&g.Frei(c,.34f,Offen)&&Abs(g.Hoehe(c)-g.Hoehe(q))<1.2f){lp=c;break;}}
    if(FischTiefe(lp)>.001f||!g.Frei(lp,.34f,Offen))break;
    float steig=Abs(g.Hoehe(lp+dir*.9f)-g.Hoehe(lp-dir*.9f))/1.8f;
    if(steig>.75f||g.Hoehe(lp)-Wasserreise.Pegel>.9f)break;
    Vector2 an=default;bool hat=false;
    for(int si=0;si<=14&&!hat;si++){
     float ang=a+.134f*((si+1)/2)*(si%2==0?1:-1);
     Vector2 ein=Richtung(ang);
    for(float o=.25f;o<=maxNah;o+=.075f){var c=lp-ein*o;if(FischTiefe(c)>=ankerBedarf){an=c;hat=true;break;}}
    }
    if(!hat||Vector2.Distance(lp,an)>maxNah)break;
    if(Vector2.Distance(von,lp)>.5f&&!g.Direkt(von,lp,.34f,Offen)){
     var weg=new List<Vector2>();if(!g.suche.Finde(von,lp,Offen,weg))break;
    }
    var liste=new List<FischOrt>();
    foreach(var e in vor){
     float d=Vector2.Distance(an,e.p);if(d<4.5f||d>26f)continue;
     if(!FischLinieTief(an,e.p,FischReiseBedarf+.02f))continue;
     bool weit=true;foreach(var x in liste)if(Vector2.Distance(x.p,e.p)<5f){weit=false;break;}
     if(weit){liste.Add(e);if(liste.Count>=FischMaxFang)break;}
    }
    if(liste.Count==0)break;
    Vector2 np=lp;Vector2 zu=von-lp;
    if(zu.sqrMagnitude>.0001f)for(float o=0f;o<=1.5f;o+=.25f){var c=lp+zu.normalized*(.7f+o);if(FischTiefe(c)<=.001f&&g.Frei(c,.34f,Offen)&&Vector2.Distance(c,an)<=2.9f){np=c;break;}}
    float score=Vector2.Distance(lp,z0)+4f*steig+1.5f*Abs(FischTiefe(an)-.9f)+.05f*Vector2.Distance(lp,an);
    if(score<best){best=score;bL=lp;bA=an;bN=np;bF=liste;}
    break;
   }
  }
  if(best==float.MaxValue||bF.Count==0)return false;
  land=bL;anker=bA;npc=bN;fangs=bF;return true;
 }
 bool FischStationSuchen(FischdienstZustand d){
  Vector2 z0=Wasserreise.Becken;
  Vector2 sum=Vector2.zero;float wsum=0f;float maxT=0f;
  for(float dx=-FischSuchRadius;dx<=FischSuchRadius;dx+=1.5f)for(float dz=-FischSuchRadius;dz<=FischSuchRadius;dz+=1.5f){
   if(dx*dx+dz*dz>FischSuchRadius*FischSuchRadius)continue;
   Vector2 q=z0+new Vector2(dx,dz);float t=FischTiefe(q);
   if(t>=.12f){float w=Max(.2f,t);sum+=q*w;wsum+=w;if(t>maxT)maxT=t;}
  }
  if(wsum<=0f||maxT<FischReiseBedarf+.10f)return false;
  Vector2 see=sum/wsum;
  Vector2 land,anker,npc;var fangs=new List<FischOrt>();
  if(!FischUferSuchen(z0,see,FischUferBedarf,FischReiseBedarf+.10f,2.55f,out land,out anker,out npc,out fangs)&&
     !FischUferSuchen(z0,see,FischReiseBedarf+.02f,FischReiseBedarf+.06f,2.9f,out land,out anker,out npc,out fangs))return false;
  d.seeX=see.x;d.seeZ=see.y;d.landX=land.x;d.landZ=land.y;d.npcX=npc.x;d.npcZ=npc.y;d.ankerX=anker.x;d.ankerZ=anker.y;
  int n=fangs.Count;int[] start={10,12,8};
  d.fangName=new string[n];d.fangX=new float[n];d.fangZ=new float[n];d.fangR=new float[n];d.fangIntervall=new float[n];
  d.fangBestand=new int[n];d.fangAnfang=new int[n];
  for(int i=0;i<n;i++){
   d.fangName[i]=(i==0?"Weihergrund":i==1?"Schilfkante":"Tiefe Rinne")+" "+(i+1);
   d.fangX[i]=fangs[i].p.x;d.fangZ[i]=fangs[i].p.y;d.fangR[i]=3.1f;d.fangIntervall[i]=4.5f+i*.5f;
   d.fangAnfang[i]=start[i%start.Length];d.fangBestand[i]=d.fangAnfang[i];
  }
  d.bereit=true;d.npcPause=8f;return true;
 }
 public bool FischBereitstellen(){
  if(g==null||!g.Bruch||g.zones==null||g.zones.Length<=4)return false;
  if(s.fischdienst==null||!s.fischdienst.bereit){
   if(k.zeit<fischNaechsteSuche)return false;
   var neu=new FischdienstZustand();
   if(!FischStationSuchen(neu)){fischNaechsteSuche=k.zeit+2f;return false;}
   s.fischdienst=neu;geaendert=true;
  }
  var d=s.fischdienst;
  if(d.buch==null&&!FischWirtschaftAnlegen(d))return false;
  if(fischBoot==null){
   Fischerboot b=null;
   if(!string.IsNullOrEmpty(d.boot))b=Fischerboot.AusJson(d.boot,FischGewaesser,FischWetterMethode,FischBestand,FischEntnehmen,FischFrachtAbnahme);
   if(b==null)b=new Fischerboot(FischGewaesser,FischWetterMethode,FischBestand,FischEntnehmen,FischFrachtAbnahme,d.Anker);
   b.Anlegestelle=d.Anker;
   fischBoot=b;
   for(int i=0;i<d.FangAnzahl;i++)fischBoot.FangstelleAnlegen(i+1,d.fangName!=null&&i<d.fangName.Length?d.fangName[i]:"Fangstelle "+(i+1),d.FangPunkt(i),d.fangR[i],d.fangIntervall[i]);
   // D34 Nacharbeit: ein verwaistes Boot aus einem alten Stand wird einmalig
   // geordnet geborgen, bevor der naechste Tick es weiterverwendet.
   if(fischBoot.AktiverAkteur<0&&(!fischBoot.Angelegt||!fischBoot.Gesichert||fischBoot.Korb>0||fischBoot.Fracht>0||fischBoot.NetzImWasser||Vector2.Distance(fischBoot.Ort,fischBoot.Anlegestelle)>fischBoot.AnlegeRadius+.75f))FischBootBergen();
   d.boot=fischBoot.Speichern();
  }
  return true;
 }
 void FischNachReise(){
  if(g==null||!g.Bruch){fischBoot=null;return;}
  if(s.fischdienst==null||!s.fischdienst.bereit)return;
  if(!FischBereitstellen())return;
  if(fischBoot.AktiverAkteur==0){
   p.ort=fischBoot.Ort;p.winkel=fischBoot.Kurs;Stopp();k.heimkehr=0;p.schub=0;Wasser.Reset();Sprung.Beenden("Boot",true);
  }
 }
 public bool FischSichtVorbereiten(){
  if(g==null||!g.Bruch||g.zones==null||g.zones.Length<=4)return false;
  Vector2 z=Wasserreise.Becken;
  if(s.fischdienst==null||!s.fischdienst.bereit){if((p.ort-z).sqrMagnitude>46f*46f)return false;if(!FischBereitstellen())return false;}
  if(fischBoot==null)return false;
  return (p.ort-z).sqrMagnitude<=76f*76f;
 }
 public int FischLagerMenge(){
  var d=s.fischdienst;if(d==null||d.buch==null)return 0;
  return d.buch.Bestand(FischPosten,"fisch")+d.buch.Bestand(FischSpieler,"fisch")+d.buch.Bestand(FischAbnehmer,"fisch")+d.bergung;
 }
 public bool FischVerkaufen(int menge){
  if(menge<=0||!FischBereitstellen())return false;
  var d=s.fischdienst;if(d.buch==null)return false;
  int muenzen=Markt.muenzen;
  if(!d.buch.SpielVerkauf(FischSpieler,FischAbnehmer,"fisch",menge,ref muenzen))return false;
  Markt.muenzen=muenzen;d.verkauft+=menge;geaendert=true;return true;
 }
 bool FischAmSteg(){
  return fischBoot!=null&&Vector2.Distance(fischBoot.Ort,fischBoot.Anlegestelle)<=fischBoot.AnlegeRadius+.15f;
 }
 bool FischSpielerNah(FischdienstZustand d){
  return d!=null&&d.bereit&&fischBoot!=null&&!FischSpielerImBoot&&Vector2.Distance(p.ort,d.Land)<=3.2f&&Vector2.Distance(fischBoot.Ort,d.Anker)<=3.4f;
 }
 bool FischReiseFrei(FischdienstZustand d,int id,float bedarf){
  if(d==null||id<1||id>d.FangAnzahl)return false;
  Vector2 z=d.FangPunkt(id-1);
  if(FischTiefe(d.Anker)<bedarf||FischTiefe(z)<bedarf)return false;
  return FischLinieTief(d.Anker,z,bedarf);
 }
 int FischZielWaehlen(FischdienstZustand d,int start){
  int n=d!=null?d.FangAnzahl:0;if(n<=0)return 0;
  for(int k=0;k<n;k++){int i=(start+k)%n;if(d.fangBestand[i]>0&&FischReiseFrei(d,i+1,FischReiseBedarf))return i+1;}
  return 0;
 }
 FischerbootFangstelle FischFangstelleInReichweite(){
  FischerbootFangstelle best=null;float bd=float.MaxValue;var o=fischBoot.Ort;
  foreach(var f in fischBoot.Fangstellen){float d=Vector2.Distance(o,f.position);if(d<=f.radius&&d<bd){bd=d;best=f;}}
  return best;
 }
 string FischSpielerCode(FischdienstZustand d){
  if(fischBoot==null||d==null)return "";
  if(fischBoot.NetzImWasser)return "einholen";
  if(fischBoot.Autofahrt)return fischBoot.Zustand.heimfahrt?"heimfahrt_laeuft":"heimfahrt";
  bool steg=FischAmSteg();
  if(steg){
   if(fischBoot.Angelegt){
    if(fischBoot.Korb>0)return "anlanden";
    if(fischBoot.Fracht>0)return "entladen";
    if(d.spielerFrisch)return "ablegen";
    return "aussteigen";
   }
   if(d.spielerAbgelegt&&fischBoot.Korb==0&&fischBoot.Fracht==0){
    int z=FischZielWaehlen(d,0);
    return z>0&&FischReiseFrei(d,z,FischReiseBedarf)?"ausfahren":"anlegen";
   }
   if(fischBoot.Korb>0||fischBoot.Fracht>0||fischBoot.Zustand.heimfahrt||!d.spielerAbgelegt)return "anlegen";
   return "heimfahrt";
  }
  if(fischBoot.Korb==0&&fischBoot.Fracht==0&&FischFangstelleInReichweite()!=null)return "ausbringen";
  return "heimfahrt";
 }
 string FischCodeText(FischdienstZustand d,string code){
  if(code=="einholen"){
   var f=FischFangstelleInReichweite();string n=f!=null?f.name:"Netz";
   return "Netz einholen   ·   "+n;
  }
  if(code=="heimfahrt")return "Heimfahrt antreten   ·   Fischerboot";
  if(code=="heimfahrt_laeuft")return "Heimfahrt läuft   ·   Fischerboot";
  if(code=="ablegen")return "Ablegen   ·   Fischerboot";
  if(code=="ausfahren"){
   int z=FischZielWaehlen(d,0);string n=z>0?d.fangName[z-1]:"Fanggrund";
   return "Zum Fanggrund ausfahren   ·   "+n;
  }
  if(code=="ausbringen"){
   var f=FischFangstelleInReichweite();return "Netz ausbringen   ·   "+(f!=null?f.name:"Fangstelle");
  }
  if(code=="anlegen")return "Am Steg anlegen   ·   Fischerboot";
  if(code=="anlanden")return "Korb anlanden   ·   "+fischBoot.Korb+" Fische";
  if(code=="entladen")return "Fang an den Fischerposten entladen   ·   "+fischBoot.Fracht+" Fische";
  if(code=="aussteigen")return "Sichern und aussteigen   ·   Fischerboot";
  return "";
 }
 public bool FischAktionText(out string text){
  text="";
  if(g==null||!g.Bruch||fischBoot==null||s.fischdienst==null||!s.fischdienst.bereit)return false;
  var d=s.fischdienst;
  if(FischSpielerImBoot){string c=FischSpielerCode(d);if(c.Length==0)return false;text=FischCodeText(d,c);return text.Length>0;}
  if(fischBoot.AktiverAkteur>=0)return false;
  if(!FischSpielerNah(d))return false;
  text="Einsteigen   ·   Fischerboot am Wehrbecken";return true;
 }
 void FischSpielerXp(FischdienstZustand d){
  if(d.spielerTour<=0)return;
  int id=d.spielerTour;d.spielerTour=0;
  var vorher=BerufEintrag("held","fischer");int xpVor=vorher!=null?vorher.xp:0;
  if(BerufLernenEinmal("held","fischer",10,id)){
   var nachher=BerufEintrag("held","fischer");int xpNach=nachher!=null?nachher.xp:0;
   if(xpNach>xpVor)Anstoss("info",p.ort,text:"+10 Berufserfahrung · fischer · Stufe "+Berufsstufe("held","fischer"));
  }
 }
 bool FischSpielerAktion(FischdienstZustand d){
  string code=FischSpielerCode(d);
  if(code=="einholen"){
   if(fischBoot.Einholen(0)){d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Netz eingeholt · Korb "+fischBoot.Korb);return true;}
   Anstoss("info",p.ort,text:"Zum Netz rudern, Fahrt herausnehmen und langsam werden.");return true;
  }
  if(code=="heimfahrt_laeuft"){Anstoss("info",p.ort,text:"Heimfahrt läuft.");return true;}
  if(code=="heimfahrt"){
   if(fischBoot.Zurueckkehren(0)){d.spielerAbgelegt=false;d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Heimfahrt zum Steg.");}
   else Anstoss("info",p.ort,text:"Heimfahrt nicht möglich: Netz einholen oder Wasserstand prüfen.");
   return true;
  }
  if(code=="ablegen"){
   if(fischBoot.Ablegen(0)){d.spielerFrisch=false;d.spielerAbgelegt=true;d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Abgelegt · "+TasteAnsprechen+" fährt zum Fanggrund aus, WASD rudert.");}
   else Anstoss("info",p.ort,text:"Ablegen nicht möglich.");
   return true;
  }
  if(code=="ausfahren"){
   int z=FischZielWaehlen(d,0);
   if(z<=0){Anstoss("info",p.ort,text:"Kein Fanggrund mit Bestand erreichbar.");return true;}
   if(!FischReiseFrei(d,z,FischReiseBedarf)){Anstoss("info",p.ort,text:"Wasserstand für die Fahrt zu niedrig.");return true;}
   if(fischBoot.Auslaufen(0,z)){d.spielerAbgelegt=false;d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Ausgefahren · Ziel "+d.fangName[z-1]+" · WASD rudert selbst.");}
   else Anstoss("info",p.ort,text:"Ausfahren nicht möglich: Wetter, Tiefe oder Netz prüfen.");
   return true;
  }
  if(code=="ausbringen"){
   var f=FischFangstelleInReichweite();
   if(f!=null&&fischBoot.NetzeAusbringen(0)){d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Netz ausgebracht · "+f.name+" · "+TasteAnsprechen+" holt es wieder ein.");}
   else Anstoss("info",p.ort,text:"Boot beruhigen und an der Fangstelle bleiben.");
   return true;
  }
  if(code=="anlegen"){
   if(fischBoot.Anlegen(0)){d.spielerAbgelegt=false;d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Angelegt.");}
   else Anstoss("info",p.ort,text:"Zum Anlegen langsamer werden und näher an den Steg.");
   return true;
  }
  if(code=="anlanden"){
   if(fischBoot.Anlanden(0)){d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Korb angelandet · Fracht "+fischBoot.Fracht);}
   else Anstoss("info",p.ort,text:"Korb kann nicht angelandet werden.");
   return true;
  }
  if(code=="entladen"){
   if(fischBoot.Entladen(0)){FischSpielerXp(d);d.boot=fischBoot.Speichern();geaendert=true;Anstoss("info",p.ort,text:"Fang entladen · Lager "+FischLagerMenge());}
   else Anstoss("info",p.ort,text:"Der Fischerposten nimmt gerade nichts an.");
   return true;
  }
  if(code=="aussteigen"){
   fischBoot.Sichern(0);
   if(fischBoot.Aussteigen(0)){
    p.ort=d.Land;d.spielerFrisch=false;d.spielerAbgelegt=false;d.spielerTour=0;d.boot=fischBoot.Speichern();Wasser.Reset();Stopp();geaendert=true;Anstoss("info",p.ort,text:"Ausgestiegen.");
   }else{d.boot=fischBoot.Speichern();Anstoss("info",p.ort,text:"Aussteigen nicht möglich.");}
   return true;
  }
  return false;
 }
 public bool FischAktion(){
  if(g==null||!g.Bruch)return false;
  if(s.fischdienst==null||!s.fischdienst.bereit){Vector2 z=Wasserreise.Becken;if((p.ort-z).sqrMagnitude>46f*46f)return false;}
  if(!FischBereitstellen())return false;
  var d=s.fischdienst;
  if(FischSpielerImBoot)return FischSpielerAktion(d);
  if(!FischSpielerNah(d))return false;
  if(fischBoot.AktiverAkteur>=0){Anstoss("info",p.ort,text:"Der Fischer ist mit dem Boot auf dem Weiher.");return true;}
  string grund;
  if(!BerufKann("held","fischer",1,out grund)){Anstoss("info",p.ort,text:grund);return true;}
  if(k.gefahr>0){Anstoss("info",p.ort,text:"Erst den Kampf beenden.");return true;}
  if(!fischBoot.Schwimmt){Anstoss("info",p.ort,text:"Das Boot liegt bei diesem Wasserstand trocken.");return true;}
  if(KetteRute){Anstoss("info",p.ort,text:(KetteDefekt(GeraetBoot)?"Das Boot ist leck.":"Das Netz ist gerissen.")+" Am Fischplatz lässt es sich reparieren.");return true;}
  if(!fischBoot.Einsteigen(0,p.ort)){Anstoss("info",p.ort,text:"Das Boot ist nicht frei.");return true;}
  Stopp();p.unterwegs=false;k.heimkehr=0;p.schub=0;Wasser.Reset();TauchEingabe=false;Sprung.Beenden("Boot",true);
  d.spielerFrisch=true;d.spielerAbgelegt=false;d.spielerTour=BerufVorgangReservieren();d.boot=fischBoot.Speichern();geaendert=true;
  Anstoss("info",p.ort,text:"Eingestiegen · "+TasteAnsprechen+" legt ab und fährt aus · WASD rudert selbst");
  return true;
 }
 // D34 Nacharbeit: Bergungsgut, das nicht an Bord bleiben kann, wird genau
 // einmal gebucht: zuerst in den bestehenden Fischerposten, sonst als
 // endliches Bergungsgut im Zustand. Der Aufruf ist synchron und idempotent.
 void FischBergungsgut(int menge){
  var d=s.fischdienst;if(d==null||menge<=0)return;
  if(d.buch!=null&&d.buch.Gewinnen(FischPosten,"fisch",menge)){
   d.buch.Uebertragen(FischPosten,FischSpieler,"fisch",menge,0);
   d.geliefert+=menge;geaendert=true;return;
  }
  d.bergung+=menge;geaendert=true;
 }
 // Bergt ein ausgebrachtes Netz ohne Verlust. Zuerst der regulaere Kern
 // (Einholen), sonst Verteilung des Netzfangs in Korb und Fracht; der Rest
 // geht als Bergungsgut an den Posten. Das Netz ist danach wieder an Bord.
 bool FischNetzBergen(int akteur){
  if(fischBoot==null||!fischBoot.NetzImWasser)return true;
  if(akteur>=0&&fischBoot.Einholen(akteur))return true;
  var z=fischBoot.Zustand;var netz=z.netz;if(netz==null||!netz.imWasser)return true;
  int fang=Clamp(netz.fang,0,Fischerboot.NetzKapazitaet);
  int inKorb=Min(fang,Max(0,fischBoot.KorbKapazitaet-z.korb));
  int inFracht=Min(fang-inKorb,Max(0,Fischerboot.MaxFracht-z.fracht-z.korb-inKorb));
  z.korb+=inKorb;z.fracht+=inFracht;
  if(z.korb>0)z.anlandungOffen=true;
  int uebrig=fang-inKorb-inFracht;
  if(z.ausruestung!=null)z.ausruestung.netzeAnBord=Max(z.ausruestung.netzeAnBord,0)+1;
  netz.fang=0;netz.fortschritt=0f;netz.imWasser=false;netz.fangplatz=-1;
  netz.x=0f;netz.z=0f;netz.radius=0f;netz.ausgebrachtZeit=0f;
  z.fangplatz=-1;z.wartet=false;
  if(uebrig>0)FischBergungsgut(uebrig);
  geaendert=true;return true;
 }
 // D34 Nacharbeit: geordneter, persistenter Ausgang bei Tod im Boot und
 // Rettung eines verwaisten Bootes. Ablauf: Netz bergen, ueber Wasser
 // heimfahren, anlegen, sichern, Korb anlanden, Fracht ueber den Posten
 // entladen, erst dann Akteur loesen und sichern. Traegt der Kern die
 // Heimfahrt nicht (Trockenfallen, Ueberladung), wird das Boot ohne
 // Verlust der Beute an den Steg geborgen; gebucht wird genau einmal vor
 // dem Speichern, beim Laden wird nichts erneut gebucht.
 bool FischBootBergen(){
  if(fischBoot==null)return false;
  var z=fischBoot.Zustand;
  int akteur=z.aktiverAkteur;bool kern=akteur>=0&&z.reserviertVon==akteur;
  FischNetzBergen(kern?akteur:z.aktiverAkteur);
  if(kern&&!fischBoot.Angelegt&&!fischBoot.NetzImWasser&&fischBoot.Schwimmt){
   bool amSteg=Vector2.Distance(fischBoot.Ort,fischBoot.Anlegestelle)<=fischBoot.AnlegeRadius&&fischBoot.Geschwindigkeit<=.55f;
   if(!amSteg){
    if(!(fischBoot.Autofahrt&&z.heimfahrt))fischBoot.Zurueckkehren(akteur);
    for(int i=0;i<3600&&fischBoot.Autofahrt;i++)fischBoot.Tick(.1f,false);
   }
  }
  bool nah=Vector2.Distance(fischBoot.Ort,fischBoot.Anlegestelle)<=fischBoot.AnlegeRadius+.75f;
  if(!fischBoot.Angelegt&&kern&&!fischBoot.Autofahrt&&!fischBoot.NetzImWasser&&fischBoot.Schwimmt&&nah&&fischBoot.Geschwindigkeit<=.55f)
   fischBoot.Anlegen(akteur);
  bool kernAmSteg=kern&&fischBoot.Angelegt;
  if(!fischBoot.Angelegt){
   // Destruktionsfreie Bergung an den Steg: nur das Boot wird versetzt,
   // Fang, Korb und Netz bleiben unveraendert erhalten.
   z.x=fischBoot.Anlegestelle.x;z.z=fischBoot.Anlegestelle.y;z.geschwindigkeit=0f;
   z.angelegt=true;z.gesichert=true;
  }else if(kernAmSteg){
   if(!fischBoot.Sichern(akteur))z.gesichert=true;
  }else z.gesichert=true;
  z.autofahrt=false;z.heimfahrt=false;z.fahrtziel=-1;z.wartet=false;
  if(kernAmSteg&&z.korb>0)fischBoot.Anlanden(akteur);
  if(z.korb>0&&z.fracht+z.korb<=Fischerboot.MaxFracht){z.fracht+=z.korb;z.korb=0;z.anlandungOffen=false;z.landungen++;}
  if(kernAmSteg&&fischBoot.Fracht>0)fischBoot.Entladen(akteur);
  if(z.fracht>0){int menge=z.fracht;z.fracht=0;FischBergungsgut(menge);}
  int offen=z.aktiverAkteur;
  if(offen>=0){
   if(z.reserviertVon!=offen||!fischBoot.Aussteigen(offen)){
    z.aktiverAkteur=-1;z.reserviertVon=-1;z.wartet=false;z.autofahrt=false;z.heimfahrt=false;z.fahrtziel=-1;
   }
  }
  z.ermuedung=0f;
  var d=s.fischdienst;
  if(d!=null){d.spielerFrisch=false;d.spielerAbgelegt=false;d.spielerTour=0;d.npcTour=0;d.boot=fischBoot.Speichern();}
  Wasser.Reset();geaendert=true;return true;
 }
 // Echter Tod im Boot tritt im Tick ein (Leiden in Gefahren/Begegnung).
 // Weil Frei bei hp<=0 keinen Folgetakt liefert, wird direkt nach dem Tick
 // geborgen; der Kopfaufruf bleibt fuer direkte Aufrufer mit hp<=0.
 void FischTodImBoot(){
  if(fischBoot==null)return;
  if(fischBoot.AktiverAkteur==0)p.ort=fischBoot.Ort;
  FischBootBergen();
 }
 void FischSpielerTick(float dt,Vector2 lauf,bool langsam,bool haupt,bool zweit,Vector2? ziel,int nummer){
  if(dt<=0f||!FischSpielerImBoot)return;
  if(p.hp<=0){FischTodImBoot();return;}
  fischEingabe=lauf;Stopp();k.heimkehr=0;p.schub=0;p.unterwegs=false;
  Tick(dt,Vector2.zero,false,false,false,ziel,nummer);
  fischEingabe=Vector2.zero;
  if(fischBoot!=null&&fischBoot.AktiverAkteur==0&&p.hp<=0){FischTodImBoot();return;}
  if(fischBoot!=null&&fischBoot.AktiverAkteur==0){p.ort=fischBoot.Ort;p.winkel=fischBoot.Kurs;p.richtung=fischBoot.Kurs;p.unterwegs=false;p.tempo=0;k.heimkehr=0;}
 }
 void FischPostenTick(float dt,FischdienstZustand d){
  if(d.buch==null)return;
  d.buch.Voranschreiten(dt*(24f*3600f/TalfaunaTal.TagLaenge));
  if(d.bergung>0){
   int n=Min(d.bergung,50);
   if(d.buch.Gewinnen(FischPosten,"fisch",n)){
    d.buch.Uebertragen(FischPosten,FischSpieler,"fisch",n,0);
    d.bergung-=n;d.geliefert+=n;geaendert=true;
   }
  }
  if(d.buch.Bestand(FischSpieler,"fisch")>0&&k.zeit>=d.letzterVerkauf+2.5f&&(p.ort-d.Land).sqrMagnitude<=64f){
   int muenzen=Markt.muenzen;
   if(d.buch.SpielVerkauf(FischSpieler,FischAbnehmer,"fisch",1,ref muenzen)){Markt.muenzen=muenzen;d.verkauft++;geaendert=true;}
   d.letzterVerkauf=k.zeit;
  }
  if(d.buch.Bestand(FischAbnehmer,"fisch")>0&&k.zeit>=d.letzteAbnahme+3f){
   if(d.buch.Verbrauchen(FischAbnehmer,"fisch",1)){d.verbraucht++;d.letzteAbnahme=k.zeit;geaendert=true;}
  }
 }
 internal const float FischEinstieg=6.6f;
 void FischNpcAbschluss(float dt,FischdienstZustand d){
  const int npc=1;
  if(!fischBoot.Angelegt){fischBoot.Anlegen(npc);}
  if(fischBoot.Angelegt){
   if(fischBoot.Korb>0&&!fischBoot.Anlanden(npc)){fischBoot.Tick(dt,false);return;}
   if(fischBoot.Fracht>0){
    if(!fischBoot.Entladen(npc)){fischBoot.Tick(dt,false);return;}
    // Erfahrung erst unmittelbar nach erfolgreicher Uebergabe des Fangs.
    if(d.npcTour>0){BerufLernenEinmal(FischNpc,"fischer",10,d.npcTour);d.npcTour=0;geaendert=true;}
   }
   fischBoot.Sichern(npc);
   if(fischBoot.Aussteigen(npc)){
    d.npcTour=0;
    d.npcFahrten++;d.npcPause=24f;d.npcZiel=0;geaendert=true;
   }
  }
  fischBoot.Tick(dt,false);
 }
 void FischNpcTick(float dt,FischdienstZustand d){
  const int npc=1;
  if(fischBoot.AktiverAkteur<0){
   if(d.npcPause>0f){d.npcPause=Max(0f,d.npcPause-dt);fischBoot.Tick(dt,false);return;}
   if(KetteRute){fischBoot.Tick(dt,false);return;}
   if(k.gefahr>0||p.hp<=0||!fischBoot.Schwimmt||!fischBoot.Angelegt&&!fischBoot.Gesichert)return;
   string grund;if(!BerufKann(FischNpc,"fischer",1,out grund))return;
   if(fischBoot.RueckkehrNoetig)return;
   int ziel=FischZielWaehlen(d,d.npcFahrten%d.FangAnzahl);
   if(ziel<=0)return;
   if(!fischBoot.Einsteigen(npc,d.Npc))return;
   // Erst hinwaten, einsteigen und sich setzen, dann ablegen.
   d.npcZiel=ziel;d.npcTour=BerufVorgangReservieren();d.npcPause=FischEinstieg;geaendert=true;
   fischBoot.Tick(dt,false);return;
  }
  if(fischBoot.AktiverAkteur!=npc)return;
  // Arbeit im Boot braucht Zeit: Einsteigen am Steg oder das Netz an Bord holen.
  if(d.npcPause>0f){
   d.npcPause=Max(0f,d.npcPause-dt);fischBoot.Tick(dt,false);if(d.npcPause>0f)return;
   if(!fischBoot.Angelegt&&!fischBoot.Gesichert)fischBoot.Zurueckkehren(npc);
   else if(!fischBoot.Ablegen(npc)||!fischBoot.Auslaufen(npc,d.npcZiel)){fischBoot.Anlegen(npc);fischBoot.Aussteigen(npc);d.npcTour=0;d.npcPause=6f;}
   return;
  }
  if(fischBoot.Autofahrt){fischBoot.Tick(dt,false);return;}
  if(fischBoot.NetzImWasser){
   fischBoot.Tick(dt,false);
   bool leer=d.npcZiel>=1&&d.npcZiel<=d.FangAnzahl&&d.fangBestand[d.npcZiel-1]<=0;
   if(fischBoot.NetzFang>0||leer||fischBoot.RueckkehrNoetig){
    if(fischBoot.Einholen(npc))d.npcPause=FischerbootDarstellung.Holdauer+.4f;
   }
   return;
  }
  if(FischAmSteg()){
   if(fischBoot.Angelegt||fischBoot.Korb>0||fischBoot.Fracht>0||fischBoot.Zustand.heimfahrt||d.npcZiel<=0){FischNpcAbschluss(dt,d);return;}
   if(d.fangBestand[d.npcZiel-1]>0&&FischReiseFrei(d,d.npcZiel,FischReiseBedarf)&&fischBoot.Auslaufen(npc,d.npcZiel)){fischBoot.Tick(dt,false);return;}
   FischNpcAbschluss(dt,d);return;
  }
  if(fischBoot.RueckkehrNoetig){fischBoot.Zurueckkehren(npc);fischBoot.Tick(dt,false);return;}
  if(fischBoot.Korb>0||fischBoot.Fracht>0){fischBoot.Zurueckkehren(npc);fischBoot.Tick(dt,false);return;}
  int zi=d.npcZiel;
  if(zi>=1&&zi<=d.FangAnzahl&&d.fangBestand[zi-1]>0){
   var fs=fischBoot.Fangstelle(zi);
   if(fs!=null&&Vector2.Distance(fischBoot.Ort,fs.position)<=fs.radius&&fischBoot.NetzeAusbringen(npc)){fischBoot.Tick(dt,false);return;}
  }else{
   int neu=FischZielWaehlen(d,d.npcFahrten%d.FangAnzahl);
   if(neu>0&&fischBoot.Auslaufen(npc,neu)){d.npcZiel=neu;fischBoot.Tick(dt,false);return;}
  }
  fischBoot.Tick(dt,false);
 }
 void FischTick(float dt){
  if(dt<=0f||g==null||!g.Bruch||g.zones==null||g.zones.Length<=4)return;
  if(s.fischdienst==null||!s.fischdienst.bereit){
   Vector2 z=Wasserreise.Becken;
   if((p.ort-z).sqrMagnitude>50f*50f)return;
   if(!FischBereitstellen())return;
  }
  var d=s.fischdienst;if(d==null||!d.bereit||fischBoot==null)return;FischAusKette();
  if(fischBoot.AktiverAkteur==0&&p.hp<=0){FischTodImBoot();return;}
  if(fischBoot.AktiverAkteur==0){
   if(fischEingabe.sqrMagnitude>.01f){
    float zielKurs=Atan2(fischEingabe.x,fischEingabe.y);
    float fehler=Abstand(fischBoot.Kurs,zielKurs);
    float steuer=Clamp(fehler/.7f,-1f,1f);
    if(!fischBoot.Rudern(0,dt,steuer,Clamp01(fischEingabe.magnitude)))fischBoot.Tick(dt,false);
   }else fischBoot.Tick(dt,false);
   if(d.spielerAbgelegt&&Vector2.Distance(fischBoot.Ort,fischBoot.Anlegestelle)>4f)d.spielerAbgelegt=false;
   if(fischBoot.AktiverAkteur==0){p.ort=fischBoot.Ort;p.winkel=fischBoot.Kurs;}
  }else if(fischBoot.AktiverAkteur==1){FischNpcTick(dt,d);}
  else{fischBoot.Tick(dt,false);FischNpcTick(dt,d);}
  FischPostenTick(dt,d);
  d.boot=fischBoot.Speichern();
 }
}
}
