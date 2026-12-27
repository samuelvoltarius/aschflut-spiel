using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Eigenstaendige Fachlogik fuer gemeinsame Jagd/Geleit (D37). Keine UI, keine Netzverbindungen.
// Quelle als Hinweis: FFXIV Gruppenaufgaben, https://na.finalfantasyxiv.com/game_manual/pp/ ordnen
// Schutz, Schaden und Unterstuetzung einer gemeinsamen Unternehmung zu. Zahlenwerte sind frei gesetzte Spielparameter.
[Serializable] public sealed class GruppenAkteur {
 public int id;
 public bool aktiv;
 public float abstand;
 public bool warMitglied;
}
[Serializable] public sealed class GruppenEinladung {
 public int akteur;
 public int zustand;
}
[Serializable] public sealed class GruppenBeitrag {
 public int akteur;
 public int wert;
}
[Serializable] public sealed class GruppenZuteilung {
 public int akteur;
 public int menge;
}
[Serializable] public sealed class GruppenEreignis {
 public string id;
 public List<GruppenBeitrag> beitraege=new List<GruppenBeitrag>();
 public bool verteilt;
 public int beute;
 public List<GruppenZuteilung> zuteilung=new List<GruppenZuteilung>();
}
[Serializable] public sealed class Gruppenreise {
 public const int MaxAkteure=32,MaxEreignisse=24,Mindestbeitrag=3,MaxWert=1000000,MaxIdLaenge=64;
 public const float MaxDistanz=12f;
 public const int EinladungOffen=0,EinladungAbgelehnt=1;
 public enum Art { Heilung=1,Abfangen=2,Aufklaerung=3 }
 public int leiter;
 public bool pausiert;
 public List<GruppenAkteur> akteure=new List<GruppenAkteur>();
 public List<GruppenEinladung> einladungen=new List<GruppenEinladung>();
 public List<int> mitglieder=new List<int>();
 public List<GruppenEreignis> ereignisse=new List<GruppenEreignis>();

 static string Schluessel(string id){
  if(string.IsNullOrWhiteSpace(id))return null;
  string s=id.Trim();
  return s.Length>MaxIdLaenge?null:s;
 }
 public GruppenAkteur Akteur(int id){
  if(id<=0)return null;
  foreach(var a in akteure)if(a!=null&&a.id==id)return a;
  return null;
 }
 public bool IstMitglied(int akteurId)=>mitglieder.Contains(akteurId);
 GruppenEinladung Einladung(int akteurId){
  foreach(var e in einladungen)if(e!=null&&e.akteur==akteurId)return e;
  return null;
 }
 GruppenEreignis Ereignis(string schluessel){
  foreach(var e in ereignisse)if(e!=null&&e.id==schluessel)return e;
  return null;
 }
 // Listen bleiben begrenzt; unvollstaendige Staende werden ohne erfundene Werte geordnet.
 public void Sicher(){
  if(akteure==null)akteure=new List<GruppenAkteur>();
  if(einladungen==null)einladungen=new List<GruppenEinladung>();
  if(mitglieder==null)mitglieder=new List<int>();
  if(ereignisse==null)ereignisse=new List<GruppenEreignis>();
  var gueltig=new HashSet<int>();var ak=new List<GruppenAkteur>();
  foreach(var a in akteure){
   if(a==null||a.id<=0||ak.Count>=MaxAkteure||!gueltig.Add(a.id))continue;
   if(float.IsNaN(a.abstand)||float.IsInfinity(a.abstand)||a.abstand<0f){a.aktiv=false;a.abstand=MaxDistanz+1f;}
   ak.Add(a);
  }
  akteure=ak;
  var mit=new List<int>();
  foreach(int id in mitglieder)if(gueltig.Contains(id)&&!mit.Contains(id)&&mit.Count<MaxAkteure)mit.Add(id);
  mitglieder=mit;
  if(leiter!=0&&!mitglieder.Contains(leiter))leiter=mitglieder.Count>0?mitglieder[0]:0;
  if(leiter==0&&mitglieder.Count>0)leiter=mitglieder[0];
  var ein=new List<GruppenEinladung>();var einIds=new HashSet<int>();
  foreach(var e in einladungen){
   if(e==null||!gueltig.Contains(e.akteur)||mitglieder.Contains(e.akteur)||!einIds.Add(e.akteur)||ein.Count>=MaxAkteure)continue;
   if(e.zustand!=EinladungOffen&&e.zustand!=EinladungAbgelehnt)e.zustand=EinladungAbgelehnt;
   ein.Add(e);
  }
  einladungen=ein;
  var evs=new List<GruppenEreignis>();var evIds=new HashSet<string>();
  foreach(var e in ereignisse){
   if(e==null)continue;
   string id=Schluessel(e.id);
   if(id==null||!evIds.Add(id)||evs.Count>=MaxEreignisse)continue;
   e.id=id;
   var bs=new List<GruppenBeitrag>();var bIds=new HashSet<int>();
   if(e.beitraege!=null)foreach(var b in e.beitraege){
    if(b==null||!gueltig.Contains(b.akteur)||b.wert<=0||!bIds.Add(b.akteur))continue;
    if(b.wert>MaxWert)b.wert=MaxWert;
    bs.Add(b);
   }
   e.beitraege=bs;
   var zs=new List<GruppenZuteilung>();var zIds=new HashSet<int>();
   if(e.zuteilung!=null)foreach(var z in e.zuteilung){
    if(z==null||!gueltig.Contains(z.akteur)||z.menge<=0||!zIds.Add(z.akteur))continue;
    zs.Add(z);
   }
   e.zuteilung=zs;
   if(e.verteilt){
    long summe=0;foreach(var z in zs)summe+=z.menge;
    if(e.beute<=0||summe!=e.beute){e.verteilt=false;e.beute=0;e.zuteilung.Clear();}
   }else{e.beute=0;e.zuteilung.Clear();}
   evs.Add(e);
  }
  ereignisse=evs;
 }

 // Stabile Akteur-IDs: Anlegen oder Aktivitaet/Abstand aktualisieren.
 public bool AkteurMelden(int id,bool aktiv=true,float abstand=0f){
  if(id<=0||float.IsNaN(abstand)||float.IsInfinity(abstand)||abstand<0f)return false;
  var a=Akteur(id);
  if(a==null){
   if(akteure.Count>=MaxAkteure)return false;
   a=new GruppenAkteur{id=id};akteure.Add(a);
  }
  a.aktiv=aktiv;a.abstand=abstand;return true;
 }
 public bool Gruenden(int anfuehrerId){
  if(leiter!=0)return false;
  var a=Akteur(anfuehrerId);
  if(a==null||!a.aktiv)return false;
  leiter=anfuehrerId;pausiert=false;
  if(!mitglieder.Contains(anfuehrerId))mitglieder.Add(anfuehrerId);
  a.warMitglied=true;return true;
 }
 // Einladung und Beitritt sind getrennt; erst Annahme macht Mitglied, nie doppelt.
 public bool Einladen(int leiterId,int akteurId){
  if(leiter==0||leiter!=leiterId)return false;
  if(Akteur(akteurId)==null||mitglieder.Contains(akteurId))return false;
  var e=Einladung(akteurId);
  if(e!=null){e.zustand=EinladungOffen;return true;}
  if(einladungen.Count>=MaxAkteure)return false;
  einladungen.Add(new GruppenEinladung{akteur=akteurId,zustand=EinladungOffen});return true;
 }
 public bool Ablehnen(int akteurId){
  var e=Einladung(akteurId);
  if(e==null||e.zustand!=EinladungOffen)return false;
  e.zustand=EinladungAbgelehnt;return true;
 }
 public bool Annehmen(int akteurId){
  var e=Einladung(akteurId);var a=Akteur(akteurId);
  if(e==null||e.zustand!=EinladungOffen||a==null||mitglieder.Contains(akteurId)||mitglieder.Count>=MaxAkteure)return false;
  bool wieder=a.warMitglied;
  mitglieder.Add(akteurId);einladungen.Remove(e);a.warMitglied=true;
  if(leiter==0)leiter=akteurId;
  if(wieder)pausiert=true;
  return true;
 }
 // Leitung geht deterministisch an das aelteste verbliebene Mitglied; Wiederbeitritt pausiert.
 public bool Verlassen(int akteurId){
  if(!mitglieder.Contains(akteurId))return false;
  var a=Akteur(akteurId);if(a!=null)a.warMitglied=true;
  mitglieder.Remove(akteurId);
  if(mitglieder.Count==0){leiter=0;pausiert=false;}
  else if(leiter==akteurId)leiter=mitglieder[0];
  return true;
 }
 public bool Fortsetzen(int leiterId){
  if(leiter==0||leiter!=leiterId||!mitglieder.Contains(leiterId))return false;
  pausiert=false;return true;
 }
 // Unterstuetzung zaehlt ohne letzten Treffer; nur nahe, aktive Mitglieder in nicht pausierter Gruppe.
 public bool Unterstuetzen(string ereignisId,int akteurId,Art art,int wert){
  if(pausiert||wert<=0||wert>MaxWert)return false;
  if(art!=Art.Heilung&&art!=Art.Abfangen&&art!=Art.Aufklaerung)return false;
  string id=Schluessel(ereignisId);
  if(id==null||!mitglieder.Contains(akteurId))return false;
  var a=Akteur(akteurId);
  if(a==null||!a.aktiv||a.abstand<0f||a.abstand>MaxDistanz)return false;
  var e=Ereignis(id);
  if(e==null){
   if(ereignisse.Count>=MaxEreignisse)return false;
   e=new GruppenEreignis{id=id};ereignisse.Add(e);
  }
  if(e.verteilt)return false;
  foreach(var b in e.beitraege)if(b.akteur==akteurId){b.wert=Math.Min(MaxWert,b.wert+wert);return true;}
  if(e.beitraege.Count>=MaxAkteure)return false;
  e.beitraege.Add(new GruppenBeitrag{akteur=akteurId,wert=wert});return true;
 }
 // Beute wird je langlebiger Ereignis-ID genau einmal deterministisch nach Beitrag geteilt.
 // Massgeblich sind Mitgliedschaft, Aktivitaet, Naehe bei Aufnahme und Mindestbeitrag.
 public bool BeuteAufnehmen(string ereignisId,int beute){
  if(pausiert||beute<=0)return false;
  string id=Schluessel(ereignisId);
  if(id==null)return false;
  var e=Ereignis(id);
  if(e==null||e.verteilt)return false;
  var kandidaten=new List<GruppenBeitrag>();long summe=0;
  foreach(var b in e.beitraege){
   if(b.wert<Mindestbeitrag||!mitglieder.Contains(b.akteur))continue;
   var a=Akteur(b.akteur);
   if(a==null||!a.aktiv||a.abstand<0f||a.abstand>MaxDistanz)continue;
   kandidaten.Add(b);summe+=b.wert;
  }
  if(kandidaten.Count==0||summe<=0)return false;
  var posten=new List<long[]>();long verteilt=0;
  foreach(var b in kandidaten){
   long produkt=(long)beute*b.wert;
   long basis=produkt/summe,rest=produkt%summe;
   posten.Add(new long[]{b.akteur,basis,rest,b.wert});verteilt+=basis;
  }
  int offen=beute-(int)verteilt;
  posten.Sort((x,y)=>{
   int c=y[2].CompareTo(x[2]);if(c!=0)return c;
   c=y[3].CompareTo(x[3]);if(c!=0)return c;
   return x[0].CompareTo(y[0]);
  });
  for(int i=0;i<offen;i++)posten[i][1]++;
  e.verteilt=true;e.beute=beute;
  foreach(var p in posten)if(p[1]>0)e.zuteilung.Add(new GruppenZuteilung{akteur=(int)p[0],menge=(int)p[1]});
  return true;
 }
 public int BeuteFuer(string ereignisId,int akteurId){
  string id=Schluessel(ereignisId);var e=id==null?null:Ereignis(id);
  if(e==null)return 0;
  foreach(var z in e.zuteilung)if(z.akteur==akteurId)return z.menge;
  return 0;
 }
 public bool IstVerteilt(string ereignisId){
  string id=Schluessel(ereignisId);var e=id==null?null:Ereignis(id);
  return e!=null&&e.verteilt;
 }

 public string Speichern(){Sicher();return JsonUtility.ToJson(this);}
 public static Gruppenreise Laden(string json){
  if(string.IsNullOrWhiteSpace(json))return null;
  string text=json.Trim();
  if(text[0]!='{')return null;
  try{
   var g=JsonUtility.FromJson<Gruppenreise>(text);
   if(g==null)return null;
   g.Sicher();return g;
  }catch(Exception){return null;}
 }
 static void Muss(bool ok,string was){if(!ok)throw new InvalidOperationException("Gruppenreise: "+was);}
 // Fuehrt echte JSON-Speicher-/Ladefaelle und die Auftragsfälle aus; wirft bei Abweichung.
 public static string Pruefen(){
  var g=new Gruppenreise();
  for(int id=1;id<=5;id++)Muss(g.AkteurMelden(id,true,id==4?20f:1f),"Akteur "+id);
  Muss(!g.Annehmen(2),"Beitritt ohne Einladung");
  Muss(g.Gruenden(1)&&!g.Gruenden(2),"Gruendung");
  Muss(!g.Einladen(2,3),"Nur Leitung laedt ein");
  Muss(g.Einladen(1,2)&&g.Einladen(1,2)&&g.mitglieder.Count==1,"Einladung offen");
  var einladung=Gruppenreise.Laden(g.Speichern());
  Muss(einladung!=null&&einladung.Annehmen(2)&&einladung.mitglieder.Count==2,"Einladung ueber Laden");
  Muss(g.Ablehnen(2)&&!g.Annehmen(2)&&g.mitglieder.Count==1,"Ablehnung");
  Muss(g.Einladen(1,2)&&g.Annehmen(2)&&g.mitglieder.Count==2,"Einwilligung");
  Muss(!g.Einladen(1,2)&&!g.Annehmen(2),"Keine Doppelgruppe");
  Muss(g.Einladen(1,3)&&g.Annehmen(3)&&g.Einladen(1,4)&&g.Annehmen(4),"Weitere Mitglieder");
  Muss(g.Einladen(1,5)&&g.Ablehnen(5)&&!g.IstMitglied(5)&&!g.Annehmen(5),"Abgelehnte Einladung bleibt zu");
  Muss(g.Unterstuetzen("jagd-1",1,Gruppenreise.Art.Heilung,2),"Beitrag 1");
  Muss(!g.BeuteAufnehmen("jagd-1",10)&&!g.IstVerteilt("jagd-1"),"Mindestbeitrag allein reicht nicht");
  Muss(g.Unterstuetzen("jagd-1",2,Gruppenreise.Art.Abfangen,4),"Beitrag 2");
  Muss(g.Unterstuetzen("jagd-1",3,Gruppenreise.Art.Aufklaerung,3),"Beitrag 3");
  Muss(!g.Unterstuetzen("jagd-1",4,Gruppenreise.Art.Abfangen,9),"Fern wirkt nicht");
  Muss(!g.Unterstuetzen("jagd-1",5,Gruppenreise.Art.Heilung,9),"Nichtmitglied wirkt nicht");
  Muss(g.AkteurMelden(3,false,1f),"Akteur 3 inaktiv");
  Muss(g.BeuteAufnehmen("jagd-1",10),"Beute jagd-1");
  Muss(g.BeuteFuer("jagd-1",2)==10&&g.BeuteFuer("jagd-1",1)==0&&g.BeuteFuer("jagd-1",3)==0&&g.BeuteFuer("jagd-1",4)==0,"Zuteilung nach Mindestbeitrag");
  Muss(!g.BeuteAufnehmen("jagd-1",10)&&g.BeuteFuer("jagd-1",2)==10,"Kein Duplikat");
  Muss(!g.Unterstuetzen("jagd-1",2,Gruppenreise.Art.Heilung,5),"Kein Beitrag nach Abschluss");
  var n=Gruppenreise.Laden(g.Speichern());
  Muss(n!=null&&n.BeuteFuer("jagd-1",2)==10&&n.BeuteFuer("jagd-1",1)==0&&n.BeuteFuer("jagd-1",3)==0,"Laden nach Beute");
  Muss(n.mitglieder.Count==4&&n.leiter==1&&!n.BeuteAufnehmen("jagd-1",10),"Duplikat ueber Laden");
  Muss(n.Verlassen(1)&&n.leiter==2&&!n.IstMitglied(1),"Leitung bei Abgang");
  Muss(!n.Einladen(1,3)&&!n.Fortsetzen(1),"Abgang ohne Leitung");
  Muss(n.Einladen(2,1)&&n.Annehmen(1)&&n.pausiert&&n.leiter==2,"Pause bei Wiederbeitritt");
  Muss(!n.Unterstuetzen("jagd-2",2,Gruppenreise.Art.Heilung,6),"Pause blockiert Beitrag");
  var p=Gruppenreise.Laden(n.Speichern());
  Muss(p!=null&&p.pausiert&&!p.Unterstuetzen("jagd-2",2,Gruppenreise.Art.Heilung,6),"Pause ueber Laden");
  Muss(!p.Fortsetzen(1)&&p.Fortsetzen(2)&&!p.pausiert,"Fortsetzen nur Leitung");
  Muss(!p.Unterstuetzen("jagd-2",4,Gruppenreise.Art.Heilung,6),"Fern bleibt draussen");
  Muss(!p.Unterstuetzen("jagd-2",3,Gruppenreise.Art.Aufklaerung,3),"Inaktiv wirkt nicht");
  Muss(p.Unterstuetzen("jagd-2",1,Gruppenreise.Art.Heilung,3),"Unterstuetzung nach Wiederbeitritt");
  Muss(p.Unterstuetzen("jagd-2",2,Gruppenreise.Art.Abfangen,3),"Zweiter Beitrag");
  Muss(p.BeuteAufnehmen("jagd-2",7),"Beute nach Wiederbeitritt");
  Muss(p.BeuteFuer("jagd-2",1)==4&&p.BeuteFuer("jagd-2",2)==3&&p.BeuteFuer("jagd-2",3)==0&&p.BeuteFuer("jagd-2",4)==0,"Deterministische Zuteilung");
  var q=Gruppenreise.Laden(p.Speichern());
  Muss(q!=null&&q.BeuteFuer("jagd-2",1)==4&&q.BeuteFuer("jagd-2",2)==3&&q.BeuteFuer("jagd-2",3)==0,"Laden nach Wiederbeitritt");
  Muss(!q.BeuteAufnehmen("jagd-2",7)&&!q.BeuteAufnehmen("jagd-2",7),"Wiederbeitritt genau einmal");
  Muss(q.AkteurMelden(4,true,1f)&&q.Unterstuetzen("geleit-3",4,Gruppenreise.Art.Abfangen,3)&&q.Unterstuetzen("geleit-3",2,Gruppenreise.Art.Heilung,3),"Geleitbeitraege");
  Muss(q.AkteurMelden(4,true,20f)&&q.BeuteAufnehmen("geleit-3",5),"Geleitbeute");
  Muss(q.BeuteFuer("geleit-3",4)==0&&q.BeuteFuer("geleit-3",2)==5,"Fern bei Aufnahme ausgeschlossen");
  var grenze=new Gruppenreise();
  for(int i=1;i<=Gruppenreise.MaxAkteure;i++)Muss(grenze.AkteurMelden(i,true,0f),"Akteur "+i);
  Muss(!grenze.AkteurMelden(Gruppenreise.MaxAkteure+1,true,0f)&&grenze.Gruenden(1),"Akteurgrenze");
  for(int i=0;i<Gruppenreise.MaxEreignisse;i++)Muss(grenze.Unterstuetzen("e"+i,1,Gruppenreise.Art.Heilung,1),"Ereignis "+i);
  Muss(!grenze.Unterstuetzen("e-zu-viel",1,Gruppenreise.Art.Heilung,1),"Ereignisgrenze");
  Muss(Gruppenreise.Laden("")==null&&Gruppenreise.Laden("kein json")==null,"Ungueltiges Laden");
  return "Gruppenreise ok: Einladung/Ablehnung/Annahme, Leitung, Pause, Unterstuetzung, Distanz, Mindestbeitrag, Beute genau einmal und Laden geprueft";
 }
}
}
