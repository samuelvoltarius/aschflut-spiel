using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
// Gemeinsame, akteurneutrale Fischereimechanik fuer Spieler und NPC.
// Die Simulation arbeitet ausschliesslich in Kartenkoordinaten Vector2(x,z).
// Darstellung und Szenenanker liegen getrennt in FischerbootDarstellung.cs.
[Serializable] public sealed class FischerbootAusrueestung {
 public bool ruderLinks=true,ruderRechts=true,korbAnBord=true,handankerAnBord=true;
 public int netzeAnBord=1;
 public int korbKapazitaet=16;
 public float netzZustand=1f,bootZustand=1f;
}

[Serializable] public sealed class FischerbootNetz {
 public bool imWasser;
 public int fangplatz=-1;
 public float x,z,radius,intervall=4.5f;
 public float ausgebrachtZeit;
 public int fang;
 public float fortschritt;
}

[Serializable] public sealed class FischerbootZustand {
 public int version=1;
 public float x,z,kurs,geschwindigkeit,ruderPhase,ermuedung,zeit;
 public float anlegestelleX,anlegestelleZ;
 public int aktiverAkteur=-1,reserviertVon=-1,fahrtziel=-1,fangplatz=-1;
 public bool angelegt=true,gesichert=true,autofahrt,heimfahrt,wartet,blockiert;
 public int fracht,korb,landungen,entladenGesamt,wechsel;
 public bool anlandungOffen;
 public FischerbootAusrueestung ausruestung=new FischerbootAusrueestung();
 public FischerbootNetz netz=new FischerbootNetz();
}

public sealed class FischerbootFangstelle {
 public int id;
 public string name;
 public Vector2 position;
 public float radius=3.2f;
 public float fangintervall=4.5f;

 public FischerbootFangstelle(int id,string name,Vector2 position,float radius=3.2f,float fangintervall=4.5f){
  this.id=id;this.name=name;this.position=position;this.radius=radius;this.fangintervall=fangintervall;
 }
}

// Externer lokaler Callback: auf Spielseite Wasserreise.Stand/Tiefe, Ufer und Stroemung.
public struct FischerbootGewaesser {
 public float stand,tiefe;
 public Vector2 stroemung;
 public bool land;
 public float wellen;
}

// Externer lokaler Wetter-Callback; Sturm und Regen bremsen und ermueden.
public struct FischerbootWetter {
 public float regen,sturm,temperatur;
 public Vector2 wind;
 public float Gefahr=>Mathf.Clamp01(sturm*.8f+regen*.2f);
}

public sealed partial class Fischerboot {
 public const int NetzKapazitaet=10;
 public const int MaxFracht=36;

 readonly List<FischerbootFangstelle> fangstellen=new List<FischerbootFangstelle>();
 FischerbootZustand z;

 // Konfiguration (nicht Teil des Spielstands).
 public float AnlegeRadius=2.4f;
 public float EinsteigReichweite=3f;
 public float WechselReichweite=3.4f;
 public float LeerTiefgang=.28f;
 public float TiefgangJeFisch=.012f;
 public float Sicherheitsabstand=.15f;
 public float RuderTempo=2.1f;
 public float RuderBeschleunigung=2.8f;
 public float WendeTempo=1.1f;

 // Callbacks. Ohne sie bleibt das Boot sicher stehen und es wird kein Fisch entnommen.
 public Func<Vector2,FischerbootGewaesser> Gewaesser;
 public Func<Vector2,FischerbootWetter> Wetter;
 public Func<int,int> Fischbestand;
 public Func<int,int,int> FischEntnehmen;
 public Func<int,int,int> FrachtAbnahme;

 public Fischerboot(){
  z=new FischerbootZustand();
  Schwimmt=Schwimmfaehig();
 }

 public Fischerboot(Func<Vector2,FischerbootGewaesser> gewaesser,Func<Vector2,FischerbootWetter> wetter=null,
   Func<int,int> fischbestand=null,Func<int,int,int> fischentnehmen=null,Func<int,int,int> frachtabnahme=null,
   Vector2? anlegestelle=null):this(){
  Gewaesser=gewaesser;Wetter=wetter;Fischbestand=fischbestand;FischEntnehmen=fischentnehmen;FrachtAbnahme=frachtabnahme;
  var a=anlegestelle??Vector2.zero;
  z.anlegestelleX=a.x;z.anlegestelleZ=a.y;z.x=a.x;z.z=a.y;
  Schwimmt=Schwimmfaehig();
 }

 public FischerbootZustand Zustand=>z;
 public Vector2 Ort=>new Vector2(z.x,z.z);
 public float Kurs=>z.kurs;
 public float Zeit=>z.zeit;
 public float Geschwindigkeit=>z.geschwindigkeit;
 public float Ermuedung=>z.ermuedung;
 public float RuderPhase=>z.ruderPhase;
 public int AktiverAkteur=>z.aktiverAkteur;
 public int ReserviertVon=>z.reserviertVon;
 public int Fracht=>z.fracht;
 public int Korb=>z.korb;
 public int Fangplatz=>z.fangplatz;
 public bool NetzImWasser=>z.netz!=null&&z.netz.imWasser;
 public int NetzFang=>z.netz!=null?z.netz.fang:0;
 public bool Angelegt=>z.angelegt;
 public bool Gesichert=>z.gesichert;
 public bool Autofahrt=>z.autofahrt;
 public bool Schwimmt{get;private set;}
 public FischerbootFangstelle[] Fangstellen=>fangstellen.ToArray();

 public Vector2 Anlegestelle{
  get{return new Vector2(z.anlegestelleX,z.anlegestelleZ);}
  set{z.anlegestelleX=value.x;z.anlegestelleZ=value.y;}
 }
 public Vector2 NetzOrt=>z.netz!=null?new Vector2(z.netz.x,z.netz.z):Ort;
 public int KorbKapazitaet=>z.ausruestung!=null?Mathf.Max(0,z.ausruestung.korbKapazitaet):0;
 public float Tiefgang{
  get{
   var a=z.ausruestung;
   int ladung=Mathf.Max(0,z.fracht)+Mathf.Max(0,z.korb)+(z.netz!=null?Mathf.Max(0,z.netz.fang):0);
   float gewicht=ladung*TiefgangJeFisch;
   if(a!=null&&!a.ruderLinks&&!a.ruderRechts)gewicht+=.02f;
   return Mathf.Min(.72f,LeerTiefgang+gewicht);
  }
 }
 public float Mindesttiefe=>Tiefgang+Sicherheitsabstand;
 public float Wassertiefe=>LiesGewaesser(Ort).tiefe;
 public float Wasserstand=>LiesGewaesser(Ort).stand;
 public float Wellen=>LiesGewaesser(Ort).wellen;
 public FischerbootGewaesser GewaesserJetzt=>LiesGewaesser(Ort);
 public FischerbootGewaesser NetzGewaesser=>LiesGewaesser(NetzOrt);

 public bool RueckkehrNoetig{
  get{var w=LiesWetter(Ort);return w.Gefahr>=.7f||z.ermuedung>=.9f;}
 }

 static bool Endlich(float f){return !float.IsNaN(f)&&!float.IsInfinity(f);}
 static Vector2 Richtung(float a){return new Vector2(Mathf.Sin(a),Mathf.Cos(a));}
 static float NormWinkel(float a){return Mathf.Atan2(Mathf.Sin(a),Mathf.Cos(a));}
 static float DeltaWinkel(float a,float b){return Mathf.Atan2(Mathf.Sin(b-a),Mathf.Cos(b-a));}

 FischerbootGewaesser LiesGewaesser(Vector2 p){
  if(Gewaesser==null)return default(FischerbootGewaesser);
  var g=Gewaesser(p);
  if(!Endlich(g.stand))g.stand=0f;
  if(!Endlich(g.tiefe)||g.tiefe<0f)g.tiefe=0f;
  if(!Endlich(g.stroemung.x)||!Endlich(g.stroemung.y))g.stroemung=Vector2.zero;
  if(!Endlich(g.wellen))g.wellen=0f;
  g.wellen=Mathf.Clamp01(g.wellen);
  return g;
 }

 FischerbootWetter LiesWetter(Vector2 p){
  if(Wetter==null)return new FischerbootWetter{temperatur=14f};
  var w=Wetter(p);
  if(!Endlich(w.regen))w.regen=0f;
  if(!Endlich(w.sturm))w.sturm=0f;
  if(!Endlich(w.temperatur))w.temperatur=14f;
  if(!Endlich(w.wind.x)||!Endlich(w.wind.y))w.wind=Vector2.zero;
  w.regen=Mathf.Clamp01(w.regen);w.sturm=Mathf.Clamp01(w.sturm);
  if(w.wind.sqrMagnitude>900f)w.wind=w.wind.normalized*30f;
  return w;
 }

 bool Schwimmfaehig(){
  var g=LiesGewaesser(Ort);
  return !g.land&&g.tiefe>=Mindesttiefe;
 }

 bool Befahrbar(Vector2 p){
  if(!Endlich(p.x)||!Endlich(p.y))return false;
  var g=LiesGewaesser(p);
  return !g.land&&g.tiefe>=Mindesttiefe;
 }

 bool StreckeFrei(Vector2 a,Vector2 b){
  float d=Vector2.Distance(a,b);
  if(!Endlich(d))return false;
  int n=Mathf.Max(1,Mathf.CeilToInt(d/.08f));
  for(int i=1;i<=n;i++)if(!Befahrbar(Vector2.Lerp(a,b,(float)i/n)))return false;
  return true;
 }

 void SetzeOrt(Vector2 p){z.x=p.x;z.z=p.y;}

 public bool FangstelleAnlegen(int id,string name,Vector2 position,float radius=3.2f,float fangintervall=4.5f){
  if(id<0||!Endlich(position.x)||!Endlich(position.y)||!Endlich(radius)||!Endlich(fangintervall))return false;
  if(radius<=0f||fangintervall<=0f)return false;
  var vorhanden=Fangstelle(id);
  if(vorhanden!=null){vorhanden.name=name;vorhanden.position=position;vorhanden.radius=radius;vorhanden.fangintervall=fangintervall;return true;}
  fangstellen.Add(new FischerbootFangstelle(id,name,position,radius,fangintervall));
  return true;
 }

 public FischerbootFangstelle Fangstelle(int id){
  for(int i=0;i<fangstellen.Count;i++)if(fangstellen[i].id==id)return fangstellen[i];
  return null;
 }

 FischerbootFangstelle FangstelleInReichweite(){
  FischerbootFangstelle best=null;float bd=float.MaxValue;
  var o=Ort;
  for(int i=0;i<fangstellen.Count;i++){
   var f=fangstellen[i];if(f==null)continue;
   float d=Vector2.Distance(o,f.position);
   if(d<=f.radius&&d<bd){bd=d;best=f;}
  }
  return best;
 }

 bool IstAkteur(int akteur){return akteur>=0&&z.aktiverAkteur==akteur&&z.reserviertVon==akteur;}
 bool NahAnEinsteig(Vector2 akteurOrt){
  if(!Endlich(akteurOrt.x)||!Endlich(akteurOrt.y))return false;
  return Vector2.Distance(akteurOrt,Ort)<=EinsteigReichweite||Vector2.Distance(akteurOrt,Anlegestelle)<=EinsteigReichweite;
 }

 // Einsteigen reserviert das Boot fuer genau eine Akteurkennung. Die reale lokale Position wird geprueft.
 public bool Einsteigen(int akteur,Vector2 akteurOrt){
  if(akteur<0||z.aktiverAkteur>=0||z.reserviertVon>=0)return false;
  if(!(z.angelegt||z.gesichert))return false;
  if(!NahAnEinsteig(akteurOrt))return false;
  z.aktiverAkteur=akteur;z.reserviertVon=akteur;z.wartet=false;
  return true;
 }

 // Wechsel auf dasselbe Boot: nur die Akteurkennung und Reservierung wechseln, nie Ort oder Fahrtzustand.
 public bool Wechseln(int neuerAkteur,Vector2 neuerAkteurOrt){
  if(!IstAkteur(z.aktiverAkteur))return false;
  if(neuerAkteur<0||neuerAkteur==z.aktiverAkteur)return false;
  if(!Endlich(neuerAkteurOrt.x)||!Endlich(neuerAkteurOrt.y))return false;
  bool nah=Vector2.Distance(neuerAkteurOrt,Ort)<=WechselReichweite||Vector2.Distance(neuerAkteurOrt,Anlegestelle)<=WechselReichweite;
  if(!nah)return false;
  z.aktiverAkteur=neuerAkteur;z.reserviertVon=neuerAkteur;z.wechsel++;
  return true;
 }

 public bool Ablegen(int akteur){
  if(!IstAkteur(akteur))return false;
  if(!(z.angelegt||z.gesichert))return false;
  if(z.netz!=null&&z.netz.imWasser)return false;
  if(!Schwimmfaehig())return false;
  if(z.ausruestung==null||(!z.ausruestung.ruderLinks&&!z.ausruestung.ruderRechts))return false;
  z.angelegt=false;z.gesichert=false;z.autofahrt=false;z.heimfahrt=false;
  z.fahrtziel=-1;z.geschwindigkeit=0f;z.wartet=false;
  return true;
 }

 public bool Auslaufen(int akteur,int fangstelleId){
  if(!IstAkteur(akteur))return false;
  if(z.angelegt||z.gesichert)return false;
  if(z.netz!=null&&z.netz.imWasser)return false;
  if(Fangstelle(fangstelleId)==null)return false;
  if(!Schwimmfaehig())return false;
  if(RueckkehrNoetig)return false;
  z.fahrtziel=fangstelleId;z.heimfahrt=false;z.autofahrt=true;z.wartet=false;
  return true;
 }

 public bool Zurueckkehren(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.angelegt||z.gesichert)return false;
  if(z.netz!=null&&z.netz.imWasser)return false;
  if(!Schwimmfaehig())return false;
  z.fahrtziel=-1;z.heimfahrt=true;z.autofahrt=true;z.wartet=false;
  return true;
 }

 public bool Rudern(int akteur,float dt,float steuer,float kraft){
  if(!IstAkteur(akteur))return false;
  if(z.angelegt||z.gesichert)return false;
  if(z.netz!=null&&z.netz.imWasser)return false;
  if(!Endlich(dt)||dt<=0f)return false;
  if(!Schwimmfaehig())return false;
  if(z.ausruestung==null||(!z.ausruestung.ruderLinks&&!z.ausruestung.ruderRechts))return false;
  z.autofahrt=false;z.fahrtziel=-1;z.heimfahrt=false;z.wartet=false;
  Fortschritt(dt,true,Mathf.Clamp01(kraft),Mathf.Clamp(steuer,-1f,1f));
  return true;
 }

 public bool Rudern(int akteur,float dt,float kraft){return Rudern(akteur,dt,0f,kraft);}

 public bool NetzeAusbringen(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.netz==null||z.netz.imWasser)return false;
  if(z.ausruestung==null||z.ausruestung.netzeAnBord<=0||z.ausruestung.netzZustand<=.05f)return false;
  if(z.angelegt||z.gesichert||z.autofahrt)return false;
  if(z.geschwindigkeit>.4f)return false;
  if(!Schwimmfaehig())return false;
  var f=FangstelleInReichweite();
  if(f==null)return false;
  var g=LiesGewaesser(f.position);
  if(g.land||g.tiefe<.30f)return false;
  z.netz.imWasser=true;z.netz.fangplatz=f.id;
  z.netz.x=f.position.x;z.netz.z=f.position.y;z.netz.radius=f.radius;
  z.netz.intervall=Mathf.Max(.5f,f.fangintervall);
  z.netz.ausgebrachtZeit=z.zeit;z.netz.fang=0;z.netz.fortschritt=0f;
  z.fangplatz=f.id;z.ausruestung.netzeAnBord--;
  z.autofahrt=false;z.heimfahrt=false;z.fahrtziel=-1;z.wartet=false;
  return true;
 }

 public bool Abwarten(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.netz==null||!z.netz.imWasser)return false;
  if(!Schwimmfaehig())return false;
  z.wartet=true;
  return true;
 }

 // Nur dt laesst die Zeit laufen; ein wiederholter Klick ohne dt veraendert nichts.
 public bool Abwarten(int akteur,float dt){
  if(!Abwarten(akteur))return false;
  if(!Endlich(dt)||dt<0f)return false;
  if(dt>0f)Tick(dt,false);
  return true;
 }

 public bool Einholen(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.netz==null||!z.netz.imWasser)return false;
  if(z.autofahrt)return false;
  if(z.geschwindigkeit>.45f)return false;
  if(z.ausruestung==null||!z.ausruestung.korbAnBord)return false;
  if(!Schwimmfaehig())return false;
  var netzOrt=new Vector2(z.netz.x,z.netz.z);
  float reichweite=Mathf.Max(.75f,z.netz.radius)+.9f;
  if(Vector2.Distance(Ort,netzOrt)>reichweite)return false;
  if(z.korb+z.netz.fang>KorbKapazitaet)return false;
  if(z.fracht+z.korb+z.netz.fang>MaxFracht)return false;
  z.korb+=z.netz.fang;
  z.anlandungOffen=z.korb>0;
  z.netz.fang=0;z.netz.fortschritt=0f;z.netz.imWasser=false;
  z.netz.fangplatz=-1;z.netz.x=0f;z.netz.z=0f;z.netz.radius=0f;z.netz.ausgebrachtZeit=0f;
  z.fangplatz=-1;
  z.ausruestung.netzeAnBord=Mathf.Max(z.ausruestung.netzeAnBord,0)+1;
  z.wartet=false;
  return true;
 }

 public bool Anlegen(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.angelegt)return true;
  if(z.netz!=null&&z.netz.imWasser)return false;
  if(Vector2.Distance(Ort,Anlegestelle)>AnlegeRadius)return false;
  if(z.geschwindigkeit>.55f)return false;
  if(!Schwimmfaehig())return false;
  z.angelegt=true;z.autofahrt=false;z.heimfahrt=false;z.fahrtziel=-1;
  z.geschwindigkeit=0f;z.wartet=false;
  return true;
 }

 public bool Sichern(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.gesichert)return true;
  if(!z.angelegt)return false;
  if(z.geschwindigkeit>.35f)return false;
  z.gesichert=true;z.autofahrt=false;z.heimfahrt=false;z.fahrtziel=-1;
  z.geschwindigkeit=0f;z.wartet=false;
  return true;
 }

 // Anlanden bucht den Korbfang genau einmal in die Fracht. Wiederholung aendert nichts.
 public bool Anlanden(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.autofahrt)return false;
  if(!z.anlandungOffen||z.korb<=0)return false;
  if(Vector2.Distance(Ort,Anlegestelle)>AnlegeRadius+.35f)return false;
  if(z.geschwindigkeit>.5f)return false;
  if(z.fracht+z.korb>MaxFracht)return false;
  z.fracht+=z.korb;z.korb=0;z.anlandungOffen=false;z.landungen++;
  return true;
 }

 // Entladen gibt nur ueber den externen Callback ab; kein zweiter Markt, keine Datei.
 public bool Entladen(int akteur){
  if(!IstAkteur(akteur))return false;
  if(z.fracht<=0)return false;
  if(!(z.angelegt||z.gesichert))return false;
  if(Vector2.Distance(Ort,Anlegestelle)>AnlegeRadius+.5f)return false;
  if(FrachtAbnahme==null)return false;
  int menge=z.fracht;
  int angenommen=Mathf.Clamp(FrachtAbnahme(akteur,menge),0,menge);
  if(angenommen<=0)return false;
  z.fracht-=angenommen;z.entladenGesamt+=angenommen;
  return true;
 }

 public bool Aussteigen(int akteur){
  if(!IstAkteur(akteur))return false;
  if(!(z.angelegt||z.gesichert))return false;
  if(z.geschwindigkeit>.25f)return false;
  if(z.netz!=null&&z.netz.imWasser)return false;
  z.aktiverAkteur=-1;z.reserviertVon=-1;z.wartet=false;
  z.autofahrt=false;z.heimfahrt=false;z.fahrtziel=-1;
  return true;
 }

 public void Tick(float dt,bool pausiert=false){
  if(pausiert)return;
  if(!Endlich(dt)||dt<=0f)return;
  Fortschritt(dt,false,0f,0f);
 }

 double uhr; // genaue Bootszeit, siehe Spieluhr
 void Fortschritt(float dt,bool manuell,float kraft,float steuer){
  if(!Endlich(dt)||dt<=0f)return;
  uhr=Spieluhr.Genau(uhr,z.zeit)+dt;z.zeit=(float)uhr;
  var wetter=LiesWetter(Ort);
  float gas=0f,lenk=0f;
  bool fahre=false;
  if(manuell){
   gas=Mathf.Clamp01(kraft);lenk=Mathf.Clamp(steuer,-1f,1f);fahre=gas>0f;
  }else if(z.autofahrt&&IstAkteur(z.aktiverAkteur)&&!z.angelegt&&!z.gesichert&&
           Schwimmfaehig()&&!(z.netz!=null&&z.netz.imWasser)){
   Vector2 ziel=Ort;float ankunft=.6f;bool zielGueltig=false;
   if(z.heimfahrt){
    ziel=Anlegestelle;ankunft=Mathf.Min(.7f,Mathf.Max(.3f,AnlegeRadius*.35f));zielGueltig=true;
   }else{
    var fs=Fangstelle(z.fahrtziel);
    if(fs!=null){ziel=fs.position;ankunft=Mathf.Max(.45f,fs.radius*.35f);zielGueltig=true;}
    else{z.autofahrt=false;z.fahrtziel=-1;}
   }
   if(z.autofahrt&&zielGueltig){
    if(RueckkehrNoetig&&!z.heimfahrt){
     z.heimfahrt=true;ziel=Anlegestelle;ankunft=Mathf.Min(.7f,Mathf.Max(.3f,AnlegeRadius*.35f));
    }
    Vector2 d=ziel-Ort;float dist=d.magnitude;
    if(dist<=ankunft){z.autofahrt=false;z.geschwindigkeit=0f;z.wartet=false;}
    else{
     float zielKurs=Mathf.Atan2(d.x,d.y);
     float fehler=DeltaWinkel(z.kurs,zielKurs);
     lenk=Mathf.Clamp(fehler/.45f,-1f,1f);
     // Rechtzeitig Fahrt herausnehmen, damit das Boot den Zielkreis erreicht statt zu kreisen.
     float nahFaktor=Mathf.Clamp01(dist/5f);
     float wendeFaktor=Mathf.Clamp01(1.1f-Mathf.Abs(fehler)*.7f);
     gas=Mathf.Clamp(nahFaktor*wendeFaktor,.2f,1f);
     fahre=true;
     Vector2 vor=Richtung(z.kurs);
     float probe=Mathf.Clamp(z.geschwindigkeit*.8f+.7f,.7f,1.8f);
     var vg=LiesGewaesser(Ort+vor*probe);
     if(vg.land||vg.tiefe<Mindesttiefe+.03f)gas=Mathf.Min(gas,.35f);
    }
   }
  }

  var gew=LiesGewaesser(Ort);
  bool kannSchwimmen=!gew.land&&gew.tiefe>=Mindesttiefe;
  float sturm=Mathf.Clamp01(wetter.sturm),regen=Mathf.Clamp01(wetter.regen);
  float maxTempo=RuderTempo*(1f-.38f*z.ermuedung)*(1f-.30f*sturm);
  if(z.ausruestung!=null&&(!z.ausruestung.ruderLinks||!z.ausruestung.ruderRechts))maxTempo*=.72f;
  float tempoZiel=gas*maxTempo;
  bool fest=z.gesichert||z.angelegt;
  if(fest)tempoZiel=0f;
  float beschl=RuderBeschleunigung*(1f-.25f*sturm);
  z.geschwindigkeit=Mathf.MoveTowards(z.geschwindigkeit,tempoZiel,(tempoZiel>=z.geschwindigkeit?beschl:1.4f)*dt);
  if(fest)z.geschwindigkeit=0f;

  if(fahre){
   float dreh=lenk*WendeTempo*(.35f+.65f*Mathf.Clamp01(Mathf.Abs(z.geschwindigkeit)/RuderTempo))*dt;
   z.kurs=NormWinkel(z.kurs+dreh);
   z.ruderPhase=Mathf.Repeat(z.ruderPhase+dt*(1.5f+1.8f*Mathf.Clamp01(Mathf.Abs(z.geschwindigkeit)/RuderTempo))*(.35f+.65f*gas),Mathf.PI*2f);
  }

  if(kannSchwimmen&&!z.gesichert){
   Vector2 strom=gew.stroemung;
   Vector2 windDrift=wetter.wind*(.03f+.07f*sturm);
   float driftFaktor=z.angelegt?.15f:1f;
   Vector2 gesamt=Richtung(z.kurs)*z.geschwindigkeit+(strom+windDrift)*driftFaktor;
   if(gesamt.sqrMagnitude>.0000001f){
    int schritte=Mathf.Max(1,Mathf.CeilToInt(dt/.05f));
    float h=dt/schritte;
    for(int i=0;i<schritte;i++){
     Vector2 delta=gesamt*h;
     if(delta.sqrMagnitude<=.0000000001f)break;
     Vector2 neu=Ort+delta;
     if(Befahrbar(neu)&&StreckeFrei(Ort,neu)){SetzeOrt(neu);continue;}
     Vector2 nx=Ort+new Vector2(delta.x,0f);
     Vector2 nz=Ort+new Vector2(0f,delta.y);
     bool xok=Befahrbar(nx)&&StreckeFrei(Ort,nx);
     bool zok=Befahrbar(nz)&&StreckeFrei(Ort,nz);
     if(xok)SetzeOrt(nx);
     else if(zok)SetzeOrt(nz);
     else{z.geschwindigkeit=Mathf.Min(z.geschwindigkeit,.15f);break;}
    }
   }
  }

  if(kannSchwimmen&&!z.gesichert&&!z.angelegt&&fahre){
   z.ermuedung=Mathf.Clamp01(z.ermuedung+dt*(.010f*gas+.018f*sturm+.006f*regen));
  }else if(z.angelegt||z.gesichert){
   if(z.aktiverAkteur>=0)z.ermuedung=Mathf.MoveTowards(z.ermuedung,0f,dt*.012f);
  }else if(kannSchwimmen){
   z.ermuedung=Mathf.Clamp01(z.ermuedung+dt*.004f*sturm);
   if(!fahre&&z.geschwindigkeit<.05f)z.ermuedung=Mathf.MoveTowards(z.ermuedung,0f,dt*.003f);
  }

  if(z.netz!=null&&z.netz.imWasser)NetzFortschritt(dt,wetter);
  Schwimmt=Schwimmfaehig();
 }

 void NetzFortschritt(float dt,FischerbootWetter wetter){
  var netz=z.netz;
  if(netz==null||!netz.imWasser||z.ausruestung==null)return;
  float sturm=Mathf.Clamp01(wetter.sturm);
  z.ausruestung.netzZustand=Mathf.Clamp01(z.ausruestung.netzZustand-dt*.002f*sturm);
  if(z.ausruestung.netzZustand<=.05f)return;
  var g=LiesGewaesser(new Vector2(netz.x,netz.z));
  if(g.land||g.tiefe<.25f)return;
  float intervall=Mathf.Max(.5f,netz.intervall);
  int kapazitaet=NetzKapazitaet-netz.fang;
  if(kapazitaet<=0)return;
  float faktor=Mathf.Clamp(1f-.45f*sturm,.3f,1f);
  netz.fortschritt+=dt*faktor;
  int schleifen=0;
  while(netz.fortschritt>=intervall&&kapazitaet>0&&schleifen<64){
   schleifen++;
   netz.fortschritt-=intervall;
   if(Fischbestand!=null&&Fischbestand(netz.fangplatz)<=0){netz.fortschritt=Mathf.Min(netz.fortschritt,intervall*.5f);break;}
   int genommen=0;
   if(FischEntnehmen!=null)genommen=Mathf.Clamp(FischEntnehmen(netz.fangplatz,1),0,1);
   if(genommen>0){netz.fang+=genommen;kapazitaet--;}
   else{netz.fortschritt=Mathf.Min(netz.fortschritt,intervall*.5f);break;}
  }
  if(netz.fortschritt>intervall*4f)netz.fortschritt=intervall*4f;
 }

 public string Speichern(){return JsonUtility.ToJson(z);}
 public string Sichern(){return Speichern();}

 public bool Laden(string json){
  if(string.IsNullOrEmpty(json))return false;
  FischerbootZustand neu;
  try{neu=JsonUtility.FromJson<FischerbootZustand>(json);}
  catch(Exception){return false;}
  if(neu==null)return false;
  if(!Endlich(neu.x)||!Endlich(neu.z)||!Endlich(neu.kurs)||!Endlich(neu.geschwindigkeit)||
     !Endlich(neu.ermuedung)||!Endlich(neu.zeit)||!Endlich(neu.anlegestelleX)||!Endlich(neu.anlegestelleZ))return false;
  if(Mathf.Abs(neu.x)>1000000f||Mathf.Abs(neu.z)>1000000f)return false;
  if(neu.ausruestung==null)neu.ausruestung=new FischerbootAusrueestung();
  if(neu.netz==null)neu.netz=new FischerbootNetz();
  if(neu.korb<0||neu.fracht<0||neu.landungen<0||neu.entladenGesamt<0||neu.wechsel<0)return false;
  if(neu.netz.fang<0)return false;
  neu.ausruestung.korbKapazitaet=Mathf.Clamp(neu.ausruestung.korbKapazitaet,1,64);
  if(neu.korb>neu.ausruestung.korbKapazitaet)return false;
  if(neu.fracht+neu.korb>MaxFracht)return false;
  neu.ausruestung.netzZustand=Mathf.Clamp01(Endlich(neu.ausruestung.netzZustand)?neu.ausruestung.netzZustand:1f);
  neu.ausruestung.bootZustand=Mathf.Clamp01(Endlich(neu.ausruestung.bootZustand)?neu.ausruestung.bootZustand:1f);
  neu.version=1;
  neu.kurs=NormWinkel(neu.kurs);
  neu.ermuedung=Mathf.Clamp01(neu.ermuedung);
  neu.geschwindigkeit=Mathf.Clamp(neu.geschwindigkeit,-5f,5f);
  if(neu.netz.imWasser){
   if(neu.netz.fangplatz<0||neu.netz.fang>NetzKapazitaet)return false;
   neu.ausruestung.netzeAnBord=0;
  }else{
   neu.netz.fang=0;neu.netz.fortschritt=0f;neu.netz.fangplatz=-1;
   neu.netz.x=0f;neu.netz.z=0f;neu.netz.radius=0f;neu.netz.ausgebrachtZeit=0f;
   neu.ausruestung.netzeAnBord=1;
  }
  if(neu.aktiverAkteur<0)neu.reserviertVon=-1;
  else neu.reserviertVon=neu.aktiverAkteur;
  neu.anlandungOffen=neu.korb>0;
  if(!neu.autofahrt)neu.heimfahrt=false;
  z=neu;
  Schwimmt=Schwimmfaehig();
  return true;
 }

 public static Fischerboot AusJson(string json,Func<Vector2,FischerbootGewaesser> gewaesser=null,
   Func<Vector2,FischerbootWetter> wetter=null,Func<int,int> fischbestand=null,
   Func<int,int,int> fischentnehmen=null,Func<int,int,int> frachtabnahme=null){
  var b=new Fischerboot(gewaesser,wetter,fischbestand,fischentnehmen,frachtabnahme,null);
  if(!b.Laden(json))return null;
  return b;
 }
}
}
