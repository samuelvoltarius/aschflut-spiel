using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 const string AgrarKunde="person.bedarf.kohlenwald",AgrarTransport="haendler.agrar.glockenbruch";
 public bool AgrarWare(string ware)=>ware=="getreide"||ware=="mehl"||ware=="brot"||ware=="milch";
 public string AgrarName(string ware)=>ware=="getreide"?"Korn":ware=="mehl"?"Mehl":ware=="brot"?"Brot":ware=="milch"?"Milch":"";
 public int AgrarPreis(int ort,string ware){var w=Wirtschaft?.buch;return w==null||!AgrarWare(ware)||ort<0||ort>=w.Orte.Count?0:w.Preis(ort,ware);}
 public int AgrarPreisZuschlag(int ort,string ware){var b=s.markt?.bedarf;return b!=null&&b.Ziel==ort&&b.Ware==ware&&b.Status>=1&&b.Status<=3?Mathf.Min(3,b.Offen):0;}
 public bool AgrarMarktEinrichten(){
  var w=Wirtschaft?.buch;if(w==null||!MarktOrt(1)||p.hp<=0||k.gefahr>0||(p.ort-MarktPosition(1)).sqrMagnitude>64)return false;
  if(w.Orte.Count==1&&w.OrtAnlegen(MarktName(1),100)!=1)return false;if(w.Orte.Count!=2||w.Orte[1].Name!=MarktName(1))return false;
  var a=w.Akt(AgrarKunde);if(a==null){if(!w.Akteur(AgrarKunde,0,1,1,"bedarfsmarkt",AgrarKunde))return false;a=w.Akt(AgrarKunde);}if(a.Ort!=1||a.Betrieb!="bedarfsmarkt"||a.Eigentuemer!=AgrarKunde)return false;
  var t=w.Akt(AgrarTransport);if(t==null){if(!w.Akteur(AgrarTransport,5,0,1,"handel",AgrarTransport))return false;t=w.Akt(AgrarTransport);t.Karren=1;}if(t.Ort!=0||t.Art!=5||t.Karren!=1)return false;
  if(w.Strecke(0,1)==null&&!w.Verbinden(0,1,1))return false;geaendert=true;return true;
 }
 public int AgrarKasse()=>Wirtschaft?.buch?.Geld(AgrarKunde)??0;
 public bool AgrarKasseEinzahlen(int betrag){var w=Wirtschaft?.buch;if(w==null||betrag<=0||!MarktOrt(1)||p.hp<=0||k.gefahr>0||(p.ort-MarktPosition(1)).sqrMagnitude>64||w.Akt(AgrarKunde)==null)return false;if(!w.SpielLohn(AgrarKunde,betrag,ref Markt.muenzen))return false;geaendert=true;return true;}
 public bool AgrarEinlagern(string ware,int menge){var w=Wirtschaft?.buch;if(w==null||!AgrarWare(ware)||menge<=0||!MarktOrt(1)||p.hp<=0||k.gefahr>0||(p.ort-MarktPosition(1)).sqrMagnitude>64||w.Akt(AgrarKunde)==null)return false;if(!w.SpielAbgabeAmOrt("spieler",AgrarKunde,ware,menge,1))return false;geaendert=true;return true;}
 public bool AgrarKaufen(string ware){var w=Wirtschaft?.buch;if(w==null||!AgrarWare(ware)||!MarktOrt(1)||p.hp<=0||k.gefahr>0||(p.ort-MarktPosition(1)).sqrMagnitude>64||w.Akt(AgrarKunde)==null)return false;if(!w.SpielKaufAmOrt("spieler",AgrarKunde,ware,1,1,ref Markt.muenzen))return false;geaendert=true;return true;}
 public Handelsroute AgrarBestellen(string ware,int menge){
  var w=Wirtschaft?.buch;var m=Markt;var alt=m.bedarf;if(w==null||!AgrarWare(ware)||menge<=0||menge>Reisekapazitaet||!MarktOrt(0)||!MarktOrt(1)||p.hp<=0||k.gefahr>0||(p.ort-MarktPosition(1)).sqrMagnitude>64||w.Akt(AgrarKunde)==null||w.Strecke(0,1)==null||m.routen.Count!=0||m.zugtier&&280+35*menge>ZugMaxMasse||m.naechsteReise==int.MaxValue)return null;
  if(m.bote!=null&&(m.bote.phase!=3||m.bote.gefunden&&!m.bote.lohn)||alt!=null&&alt.Status!=5&&(alt.Status!=4||alt.Geholfen&&!alt.LohnGebucht))return null;
  var r=new Handelsroute{Start=0,Ziel=1,Art=0,Menge=menge,HaendlerSchaden=m.verletzung};if(!HandelsrouteVorbereiten(r))return null;
  int fracht=w.Lieferanfrage(AgrarKunde,0,ware,menge);if(fracht<=0)return null;if(!w.FrachtAbholen(fracht)){var miss=w.FrachtDaten(fracht);if(miss!=null&&miss.Zustand==0)w.FrachtStornieren(fracht,"Abholung nicht möglich");return null;}
  if(m.naechsteReise<=0)m.naechsteReise=1;r.HandelsNr=m.naechsteReise++;r.AgrarFracht=fracht;GeleitPlanen(r);m.routen.Add(r);PostVerladen(r);if(m.bote!=null&&m.bote.phase==3)m.bote=null;
  int reserve=w.Frei(AgrarKunde,ware);m.bedarf=new Marktbedarf{Ziel=1,Art=0,Ware=ware,Kaeufer=AgrarKunde,AgrarFracht=fracht,Soll=Mathf.Min(3,reserve+menge),Reise=r.HandelsNr,Frist=120f+HandelswegLaenge(r)/.55f,Sichtung=Handelsposition(r),SichtungZeit=k.zeit,WissensVersion=1};geaendert=true;return r;
 }
 public int HandelsFrachtArt(Handelsroute r){
  if(r==null)return 0;if(r.AgrarFracht<=0)return Mathf.Clamp(r.Art,0,5);var f=Wirtschaft?.buch?.FrachtDaten(r.AgrarFracht);
  return f?.Ware=="getreide"?6:f?.Ware=="mehl"?7:f?.Ware=="brot"?8:f?.Ware=="milch"?9:0;
 }
 public int HandelsFrachtMenge(Handelsroute r){if(r==null)return 0;if(r.AgrarFracht<=0)return Mathf.Max(0,r.Menge);var f=Wirtschaft?.buch?.FrachtDaten(r.AgrarFracht);return f!=null&&f.Zustand==1?Mathf.Max(0,Mathf.Min(r.Menge,f.Menge)):0;}
 public string HandelsWareName(Handelsroute r){if(r==null)return "";var w=Wirtschaft?.buch;var f=r.AgrarFracht>0?w?.FrachtDaten(r.AgrarFracht):null;return f!=null?AgrarName(f.Ware):r.Art>=0&&r.Art<Jagdstoffe.Length?Jagdstoffe[r.Art]:"";}
 public string BedarfWareName(Marktbedarf b)=>b==null?"":string.IsNullOrEmpty(b.Ware)?Jagdstoffe[b.Art]:AgrarName(b.Ware);
 public int BedarfLager(Marktbedarf b)=>b==null?0:string.IsNullOrEmpty(b.Ware)?Markt.bestand[b.Ziel*6+b.Art]:Wirtschaft?.buch?.Frei(b.Kaeufer,b.Ware)??0;
 void AgrarSynchronisiere(Handelsroute r){
  if(r==null||r.AgrarFracht<=0)return;var w=Wirtschaft?.buch;var f=w?.FrachtDaten(r.AgrarFracht);if(f==null)return;
  if(f.Zustand==1&&r.Menge<f.Menge)w.FrachtVerlust(f.Id,f.Menge-r.Menge);else if(r.Menge>f.Menge)r.Menge=f.Menge;
 }
 void AgrarSynchronisiere(){var m=s.markt;if(m?.routen!=null)foreach(var r in m.routen)AgrarSynchronisiere(r);}
 bool AgrarAnkunft(Handelsroute r){
  var w=Wirtschaft?.buch;var f=w?.FrachtDaten(r.AgrarFracht);if(f==null)return false;AgrarSynchronisiere(r);
  if(f.Zustand==1){if(!w.FrachtAnliefern(f.Id))return false;}else if(f.Zustand!=3)return false;
  var b=Markt.bedarf;if(b!=null&&b.AgrarFracht==f.Id&&b.Status>=1&&b.Status<=3&&b.Offen>0){int deckung=Mathf.Min(b.Offen,w.Frei(b.Kaeufer,b.Ware));if(deckung>0){if(!w.Verbrauchen(b.Kaeufer,b.Ware,deckung))throw new System.InvalidOperationException("Gelieferte Ware nach Prüfung nicht verfügbar");b.Offen-=deckung;if(b.Offen==0){b.Status=4;FolgenLieferung(b,"haendler."+r.HandelsNr);}}}
  r.Menge=0;return true;
 }
}}
