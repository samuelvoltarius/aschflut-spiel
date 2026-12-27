using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aschflut {
public sealed partial class Fischerboot {
 static void Muss(bool ok,string was){
  if(!ok)throw new InvalidOperationException("Fischerboot: "+was);
 }

 sealed class PruefSee {
  public const float RX=30f,RZ=23f;
  public Vector2 Anlegestelle;
  public FischerbootWetter wetter;
  readonly Dictionary<int,int> bestand=new Dictionary<int,int>();
  public int abgegeben,abgeber=-1,entnahmen;
  public PruefSee(Vector2 anlegestelle){
   Anlegestelle=anlegestelle;
   wetter=new FischerbootWetter{regen=0f,sturm=0f,temperatur=14f,wind=Vector2.zero};
   bestand[1]=5;bestand[2]=12;
  }
  public float Tiefe(Vector2 p){
   float r2=(p.x/RX)*(p.x/RX)+(p.y/RZ)*(p.y/RZ);
   if(r2>=1f)return 0f;
   return .48f+2.6f*(1f-r2);
  }
  public bool IstLand(Vector2 p){
   float r2=(p.x/RX)*(p.x/RX)+(p.y/RZ)*(p.y/RZ);
   return r2>=1f;
  }
  public FischerbootGewaesser Gewaesser(Vector2 p){
   float r2=(p.x/RX)*(p.x/RX)+(p.y/RZ)*(p.y/RZ);
   bool land=r2>=1f;
   float t=land?0f:.48f+2.6f*(1f-r2);
   return new FischerbootGewaesser{stand=.21f,tiefe=t,land=land,stroemung=new Vector2(.02f,.012f),wellen=.15f};
  }
  public FischerbootWetter Wetter(Vector2 p){return wetter;}
  public int Bestand(int id){int n;return bestand.TryGetValue(id,out n)?n:0;}
  public int Entnehmen(int id,int menge){
   int n=Bestand(id);if(n<=0||menge<=0)return 0;
   int m=Mathf.Min(n,menge);bestand[id]=n-m;entnahmen+=m;return m;
  }
  public int Abnahme(int akteur,int menge){
   if(menge<=0)return 0;
   abgegeben+=menge;abgeber=akteur;return menge;
  }
 }

 // Reproduzierbare Vollfahrt ohne Szene, Datei oder Zeitquelle ausser dt.
 public static string Pruefen(){
  const int Spieler=1,Npc=2;
  var see=new PruefSee(new Vector2(0f,-20f));
  var b=new Fischerboot(see.Gewaesser,see.Wetter,see.Bestand,see.Entnehmen,see.Abnahme,see.Anlegestelle);
  Muss(b.FangstelleAnlegen(1,"Seemitte",new Vector2(8f,-2f),3f,4f),"Fangstelle 1");
  Muss(b.FangstelleAnlegen(2,"Bucht",new Vector2(-12f,4f),3f,5f),"Fangstelle 2");
  Muss(b.Schwimmt&&b.Ort==see.Anlegestelle,"Start am Anleger");

  void Fahre(Fischerboot boot,Func<bool> ok,float dt,float max,string was){
   float t=0f;
   while(!ok()&&t<max){boot.Tick(dt,false);t+=dt;}
   Muss(ok(),was+" nach "+t.ToString("F1")+" s");
  }

  // Einsteigen, Reservierung und Wechsel sind akteurneutral und pruefen die reale Position.
  var start=b.Ort;
  Muss(!b.Ablegen(Spieler),"Ablegen ohne Einsteigen");
  Muss(!b.Einsteigen(Spieler,start+new Vector2(9f,0f)),"Einsteigen aus der Ferne");
  Muss(b.Einsteigen(Spieler,start+new Vector2(0f,1f)),"Einsteigen am Anleger");
  Muss(b.ReserviertVon==Spieler&&b.AktiverAkteur==Spieler,"Reservierung Spieler");
  Muss(b.Ort==start,"Einsteigen teleportiert nicht");
  Muss(!b.Einsteigen(Npc,start),"Doppelte Reservierung");
  Muss(!b.Wechseln(Npc,b.Ort+new Vector2(20f,0f)),"Wechsel aus der Ferne");
  Muss(!b.Auslaufen(Spieler,1)&&b.Ort==start,"Auslaufen ohne Ablegen");
  Muss(b.Ablegen(Spieler)&&b.Ort==start,"Ablegen ohne Teleport");
  Muss(!b.Anlanden(Spieler)&&b.Fracht==0,"Anlanden ohne Fang");
  Muss(!b.Einholen(Spieler)&&b.Korb==0&&b.Fracht==0&&b.NetzFang==0,"Kein Gratis-Fang ohne Netz");
  Muss(b.Wechseln(Npc,b.Ort+new Vector2(.3f,0f)),"Wechsel auf NPC");
  Muss(b.AktiverAkteur==Npc&&b.ReserviertVon==Npc&&b.Ort==start,"Wechsel auf demselben Boot");
  Muss(!b.Ablegen(Spieler)&&!b.Rudern(Spieler,.1f,0f,1f),"Alter Akteur ohne Rechte");

  Muss(b.Auslaufen(Npc,1),"Auslaufen zur Fangstelle");
  Vector2 vor=b.Ort;
  b.Tick(.1f,true);
  Muss(b.Ort==vor&&b.Zeit==0f,"Pause und dt=0 halten an");
  b.Tick(.1f,false);
  Muss(b.Zeit>.09f&&Vector2.Distance(b.Ort,vor)<.5f&&b.Ort!=vor,"Auslaufen ohne Teleport");
  Fahre(b,()=>!b.Autofahrt,.1f,80f,"Fangstelle erreicht");
  Muss(Vector2.Distance(b.Ort,new Vector2(8f,-2f))<=3.3f,"Boot liegt an der Fangstelle");
  Muss(see.Bestand(1)==5,"Bestand vor dem Netz");
  Muss(b.NetzeAusbringen(Npc),"Netze ausbringen");
  Muss(!b.NetzeAusbringen(Npc)&&b.KorbKapazitaet==16,"Netz nur einmal");
  int fang0=b.NetzFang;
  Muss(b.Abwarten(Npc)&&b.NetzFang==fang0,"Abwarten ohne dt faengt nichts");
  b.Abwarten(Npc);
  Muss(b.NetzFang==fang0,"Wiederholter Klick faengt nichts");
  b.Tick(2f,false);
  Muss(b.NetzFang==0,"Kein Fang vor dem Netzintervall");
  Fahre(b,()=>b.NetzFang>=5,.25f,40f,"Netz fuellt sich");
  b.Tick(20f,false);
  Muss(b.NetzFang==5&&see.Bestand(1)==0,"Fangmenge durch vorhandenen Bestand begrenzt");
  Muss(b.Korb==0&&b.Fracht==0,"Noch keine Fracht vor dem Einholen");

  // Unterbrechung mitten im Netz: Laden veraendert weder Fang noch Bestand.
  string json=b.Speichern();
  Muss(json.Contains("\"fracht\"")&&json.Contains("\"fangplatz\"")&&json.Contains("\"ausruestung\"")&&json.Contains("\"netz\""),"Json enthaelt Boot, Fracht, Ausruestung, Fangplatz und Netz");
  var b2=Fischerboot.AusJson(json,see.Gewaesser,see.Wetter,see.Bestand,see.Entnehmen,see.Abnahme);
  Muss(b2!=null&&Vector2.Distance(b2.Ort,b.Ort)<.0001f&&Mathf.Abs(b2.Zeit-b.Zeit)<.0001f&&b2.NetzImWasser&&b2.Fangplatz==1&&b2.NetzFang==5,"Laden mitten im Netz konsistent");
  Muss(b2.FangstelleAnlegen(1,"Seemitte",new Vector2(8f,-2f),3f,4f)&&b2.FangstelleAnlegen(2,"Bucht",new Vector2(-12f,4f),3f,5f),"Fangstellen nach Laden");
  b2.Tick(12f,false);
  Muss(b2.NetzFang==5&&see.Bestand(1)==0,"Kein Gratis-Fang nach Laden");
  Muss(b2.Einholen(Npc),"Einholen");
  Muss(b2.Korb==5&&b2.Fracht==0&&!b2.NetzImWasser&&b2.Fangplatz<0,"Fang liegt im Korb");
  Muss(!b2.Einholen(Npc)&&b2.Korb==5&&b2.Fracht==0,"Einholen nicht doppelt");

  // Wetter stuerzt ein: Rueckkehr, Ermuedung, Sichern, Anlanden genau einmal, Entladen genau einmal.
  see.wetter=new FischerbootWetter{regen=.8f,sturm=.9f,temperatur=10f,wind=new Vector2(1.2f,.5f)};
  Muss(b2.RueckkehrNoetig,"Sturm verlangt Rueckkehr");
  Muss(!b2.Auslaufen(Npc,2),"Auslaufen bei Sturm gesperrt");
  float e0=b2.Ermuedung;
  Muss(b2.Zurueckkehren(Npc),"Rueckkehr starten");
  vor=b2.Ort;
  b2.Tick(.1f,false);
  Muss(Vector2.Distance(b2.Ort,vor)<.5f&&b2.Ort!=vor,"Rueckkehr ohne Teleport");
  Fahre(b2,()=>!b2.Autofahrt,.1f,150f,"Anleger erreicht");
  Muss(Vector2.Distance(b2.Ort,see.Anlegestelle)<=.75f,"Boot am Anleger");
  Muss(b2.Ermuedung>e0,"Ermuedung durch Rudern und Sturm");
  Muss(b2.Anlegen(Npc),"Anlegen");
  Muss(b2.Sichern(Npc),"Sichern");
  var ges=b2.Ort;
  b2.Tick(10f,false);
  Muss(b2.Ort==ges&&b2.Gesichert,"Gesichertes Boot treibt nicht");
  Muss(b2.Anlanden(Npc)&&b2.Fracht==5&&b2.Korb==0,"Anlanden bucht Fracht");
  Muss(!b2.Anlanden(Npc)&&b2.Fracht==5,"Anlanden aendert Fracht genau einmal");
  var b3=Fischerboot.AusJson(b2.Speichern(),see.Gewaesser,see.Wetter,see.Bestand,see.Entnehmen,see.Abnahme);
  Muss(b3!=null&&b3.Fracht==5&&b3.Gesichert,"Laden nach Anlanden");
  Muss(!b3.Anlanden(Npc)&&b3.Fracht==5,"Anlanden nach Laden nicht doppelt");
  see.abgegeben=0;see.abgeber=-1;
  Muss(b3.Entladen(Npc),"Entladen");
  Muss(b3.Fracht==0&&see.abgegeben==5&&see.abgeber==Npc,"Entladen gibt einmal an den externen Abnehmer");
  Muss(!b3.Entladen(Npc)&&see.abgegeben==5,"Entladen nicht doppelt");
  Muss(b3.Aussteigen(Npc)&&b3.AktiverAkteur<0&&b3.ReserviertVon<0,"Aussteigen loest Reservierung");
  Muss(!b3.Ablegen(Npc),"Ohne Akteur kein Ablegen");

  // Zweiter Bestand: Netz kapazitaet 10 begrenzt 12 vorhandene Fische; Stroemung driftet.
  see.wetter=new FischerbootWetter{regen=0f,sturm=0f,temperatur=14f,wind=Vector2.zero};
  var b5=new Fischerboot(see.Gewaesser,see.Wetter,see.Bestand,see.Entnehmen,see.Abnahme,see.Anlegestelle);
  Muss(b5.FangstelleAnlegen(1,"Seemitte",new Vector2(8f,-2f),3f,4f)&&b5.FangstelleAnlegen(2,"Bucht",new Vector2(-12f,4f),3f,5f),"Fangstellen frische Fahrt");
  Muss(b5.Einsteigen(3,see.Anlegestelle)&&b5.Ablegen(3),"Frische Fahrt beginnt");
  var drift0=b5.Ort;
  b5.Tick(2f,false);
  Muss(b5.Ort!=drift0&&b5.Zeit>=2f,"Stroemung driftet das Boot");
  Muss(b5.Auslaufen(3,2),"Auslaufen zur Bucht");
  Fahre(b5,()=>!b5.Autofahrt,.1f,120f,"Bucht erreicht");
  Muss(b5.NetzeAusbringen(3),"Netz in der Bucht");
  b5.Tick(70f,false);
  Muss(b5.NetzFang==10&&see.Bestand(2)==2,"Netzkapazitaet 10 begrenzt 12 Fische");
  Muss(b5.Einholen(3)&&b5.Korb==10,"Korb nimmt den Netzfang auf");

  // Zu geringe Tiefe: nicht auslaufen, nicht bewegen.
  var flach=new Fischerboot(p=>new FischerbootGewaesser{stand=.21f,tiefe=.18f,land=false,stroemung=Vector2.zero,wellen=0f},
    null,null,null,null,new Vector2(0f,0f));
  Muss(!flach.Schwimmt,"Zu flaches Wasser traegt das Boot nicht");
  Muss(flach.Einsteigen(1,new Vector2(0f,.5f)),"Einsteigen im flachen Wasser");
  Muss(!flach.Ablegen(1)&&!flach.Auslaufen(1,1),"Zu geringe Tiefe verhindert das Auslaufen");
  flach.Tick(10f,false);
  Muss(flach.Ort==Vector2.zero&&!flach.Schwimmt,"Flaches Boot bewegt sich nicht");

  // Uferkollision: Rudern Richtung Land stoppt vor dem Ufer, nie durch Land.
  var nord=new PruefSee(new Vector2(0f,20f));
  var b7=new Fischerboot(nord.Gewaesser,nord.Wetter,nord.Bestand,nord.Entnehmen,nord.Abnahme,nord.Anlegestelle);
  Muss(b7.Einsteigen(4,nord.Anlegestelle)&&b7.Ablegen(4),"Fahrt zur Uferprobe");
  var uferStart=b7.Ort;
  for(int i=0;i<120;i++){
   Muss(b7.Rudern(4,.1f,0f,1f),"Rudern zur Uferprobe");
   Muss(!nord.IstLand(b7.Ort)&&nord.Tiefe(b7.Ort)>0f,"Nie durch Land fahren");
  }
  Muss(Vector2.Distance(b7.Ort,uferStart)>.5f,"Boot faehrt bis an die Untiefe");
  Muss(nord.Tiefe(b7.Ort)>=b7.Mindesttiefe-.0001f,"Uferkollision stoppt vor zu geringer Tiefe");

  // Darstellung: prozedurales Boot, Ruderdrehung um die Dolle, Netz sichtbar, sauberes Dispose.
  var bV=new Fischerboot(see.Gewaesser,see.Wetter,see.Bestand,see.Entnehmen,see.Abnahme,see.Anlegestelle);
  var darst=new FischerbootDarstellung(bV);
  var bN=new Fischerboot(see.Gewaesser,see.Wetter,see.Bestand,see.Entnehmen,see.Abnahme,see.Anlegestelle);
  FischerbootDarstellung darstN=null;
  try{
   Muss(darst.Wurzel!=null&&darst.Wurzel.activeSelf,"Boot sichtbar im Wasser");
   Muss(darst.SpantAnzahl>=5&&darst.KlinkerplankenAnzahl>=4&&darst.BaenkeAnzahl>=3,"Spanten, Klinkerplanken und Baenke");
   Muss(darst.RuderAnzahl==2&&darst.KorbSichtbar&&darst.SitzAnker!=null&&darst.HandAnkerLinks!=null&&darst.HandAnkerRechts!=null,"Ruder, Korb und Anker");
   float rd0=darst.RuderDrehung;
   Muss(bV.Einsteigen(1,see.Anlegestelle)&&bV.Ablegen(1),"Ruderprobe startet");
   for(int i=0;i<8;i++)Muss(bV.Rudern(1,.12f,0f,1f),"Ruderprobe");
   darst.Aktualisieren();
   Muss(darst.Wurzel.activeSelf&&Mathf.Abs(darst.RuderDrehung-rd0)>.01f,"Ruderdrehung um die Dolle");
   Muss(darst.GerolltesNetzSichtbar&&!darst.NetzSichtbar,"Netz gerollt an Bord");
   Muss(bN.FangstelleAnlegen(9,"Probe",see.Anlegestelle,2.2f,4f),"Netzprobe Stelle");
   Muss(bN.Einsteigen(1,see.Anlegestelle)&&bN.Ablegen(1)&&bN.NetzeAusbringen(1),"Netzprobe ausbringen");
   darstN=new FischerbootDarstellung(bN);
   Muss(darstN.NetzSichtbar&&!darstN.GerolltesNetzSichtbar,"Netz im Wasser sichtbar");
  }finally{
   darst.Dispose();darst.Dispose();
   if(darstN!=null){darstN.Dispose();darstN.Dispose();}
  }
  return "Fischerboot OK · Vollfahrt Spieler/NPC · Bestand 5/5 und Netzkapazitaet 10/12 begrenzt · Anlanden und Entladen je genau einmal · Laden, Sturm, Tiefe, Uferkollision, Ruderdrehung und Dispose geprueft";
 }
}
}
