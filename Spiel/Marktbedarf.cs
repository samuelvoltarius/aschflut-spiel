using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// One local, persisted demand. 0 waiting, 1 shortage, 2 accepted, 3 investigated,
// 4 fulfilled, 5 fulfilled on time. No duplicate reservation or cargo subtraction.
[Serializable] public sealed class Marktbedarf {
 public int Ziel,Art,Soll,Offen,Verbraucht,Reise,Status,Ursache,WeltfolgeId,AgrarFracht;public string Ware,Kaeufer;
 public float Zeit,Frist,SeitMangel,NachbestellMeter;
 public int NachbestellOrt,Nachbestellt;
 public Vector2 Sichtung,SpielerSichtung;
 public bool AufsuchAktiv;public Vector2 AufsuchOrt;public List<Vector2> AufsuchWeg;public int AufsuchIndex;
 public float SichtungZeit,SpielerSichtungZeit;
 public bool SpielerHatSichtung;public int WissensVersion;
 public bool Spur,Geholfen,LohnGebucht,Umgekehrt; // Umgekehrt: der Wagen kam nicht durch, die nächste Fuhre gilt
}
public partial class Fahrt {
 float bedarfZeugenZeit,bedarfFolgenWarte;
 // A conservative 2D sight test: real obstacles, gates and loaded outdoor
 // geometry remain blocking; it never consults an unseen cart's state.
 bool BedarfKontakt(Vector2 von,Vector2 nach,float weite){if((von-nach).sqrMagnitude>weite*weite)return false;int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(von,nach)/.25f));float a=g.Hoehe(von)+1.5f,b=g.Hoehe(nach)+1.2f;for(int i=1;i<n;i++){float t=(float)i/n;var q=Vector2.Lerp(von,nach,t);if(!g.Frei(q,.05f,Offen,true)||g.Hoehe(q)>Mathf.Lerp(a,b,t)-.1f)return false;}return true;}
 bool BedarfSichtbar(Vector2 von,Vector2 nach)=>BedarfKontakt(von,nach,12);
 void BedarfZeugen(float dt,Marktbedarf b){
   bedarfZeugenZeit-=dt;if(bedarfZeugenZeit>0)return;bedarfZeugenZeit=1;
   var r=Markt.routen.Count==1?Markt.routen[0]:null;if(r==null||r.HandelsNr!=b.Reise)return;
   Vector2 ort=Handelsposition(r);
   if(p.hp>0&&BedarfSichtbar(p.ort,ort)){b.SpielerSichtung=ort;b.SpielerSichtungZeit=k.zeit;b.SpielerHatSichtung=true;FolgenAngriffBeobachten(r,"spieler",p.ort);geaendert=true;}
   if(BedarfBewohnerVorhanden()&&BedarfSichtbar(BedarfBewohnerOrt(),ort)){b.Sichtung=ort;b.SichtungZeit=k.zeit;geaendert=true;}
 }
 public bool BedarfSichtungMelden(){var b=Markt.bedarf;if(b==null||!b.SpielerHatSichtung||b.SpielerSichtungZeit<=b.SichtungZeit||!BedarfNaheBewohner(b)||p.hp<=0)return false;b.Sichtung=b.SpielerSichtung;b.SichtungZeit=b.SpielerSichtungZeit;geaendert=true;Anstoss("geleit",p.ort,text:"Du berichtest von deiner letzten eigenen Sichtung.");return true;}
 void BedarfStart(Handelsroute r){
   var m=Markt;var alt=m.bedarf;
   if(m.bote!=null&&(m.bote.phase!=3||m.bote.gefunden&&!m.bote.lohn))return;
   if(m.bote!=null&&m.bote.phase==3)m.bote=null;
   if(alt!=null&&alt.Status!=5&&(alt.Status!=4||alt.Geholfen&&!alt.LohnGebucht))return;
   int bestand=m.bestand[r.Ziel*6+r.Art];
   int soll=Mathf.Min(3,bestand+r.Menge);if(soll<=0)return;
   m.bedarf=new Marktbedarf{Ziel=r.Ziel,Art=r.Art,Soll=soll,Reise=r.HandelsNr,
     Frist=120f+HandelswegLaenge(r)/.55f,Sichtung=Handelsposition(r),SichtungZeit=k.zeit,WissensVersion=1};
 }
 void BedarfTick(float dt){
   if(s.markt==null||s.markt.bedarf==null||dt<=0)return;
   var m=s.markt;var b=m.bedarf;
   if(b.WissensVersion==0){var reise=m.routen.Count==1?m.routen[0]:null;if(reise!=null&&reise.HandelsNr==b.Reise&&MarktOrt(reise.Start))b.Sichtung=MarktPosition(reise.Start);b.SichtungZeit=0;b.SpielerHatSichtung=false;b.WissensVersion=1;geaendert=true;}
   bedarfFolgenWarte=Mathf.Max(0,bedarfFolgenWarte-dt);if(b.Status>=1&&b.Status<=3&&b.WeltfolgeId==0&&bedarfFolgenWarte<=0){bedarfFolgenWarte=5;FolgenMangel(b);}
   BedarfZeugen(dt,b);
   if(b.Status>=1&&b.Status<=3){b.SeitMangel=Mathf.Min(86400,b.SeitMangel+dt);geaendert=true;return;}
   // Kommt der Wagen nicht, verbraucht der Ort weiter: der Vorrat sinkt, bis wirklich etwas fehlt.
   if(b.Status==5&&(b.Umgekehrt||m.routen.Count==1&&m.routen[0].HandelsNr==b.Reise)){b.Status=0;b.Zeit=Mathf.Max(0,b.Frist-60);}
   if(b.Status!=0)return;
   b.Zeit=Mathf.Min(b.Frist,b.Zeit+dt);geaendert=true;if(b.Zeit<b.Frist)return;
   if(b.AgrarFracht>0){var w=Wirtschaft?.buch;if(w==null||!AgrarWare(b.Ware)||w.Akt(b.Kaeufer)==null)return;int verbrauch=Mathf.Min(b.Soll,w.Frei(b.Kaeufer,b.Ware));if(verbrauch>0&&!w.Verbrauchen(b.Kaeufer,b.Ware,verbrauch))return;b.Verbraucht=verbrauch;}
   else{int i0=b.Ziel*6+b.Art;b.Verbraucht=Mathf.Min(b.Soll,m.bestand[i0]);m.bestand[i0]-=b.Verbraucht;}b.Offen=b.Soll-b.Verbraucht;
   b.Status=b.Offen>0?1:5;
   if(b.Status==1)FolgenMangel(b);
   if(b.Status==1&&(p.ort-MarktPosition(b.Ziel)).sqrMagnitude<100)Anstoss("geleit",p.ort,text:"Im Ort wird eine Lieferung vermisst.");
 }
 int BedarfReserviert(int ort,int art){
   var b=Markt.bedarf;if(b==null||b.AgrarFracht>0||b.Art!=art)return 0;
   int reserviert=b.Status==0&&b.Ziel==ort?Mathf.Min(b.Soll,Markt.bestand[ort*6+art]):0;
   if(b.Status>=1&&b.Status<=3&&b.NachbestellOrt==ort)reserviert+=b.Nachbestellt;
   return reserviert;
 }
 void BedarfReservierungAnpassen(Marktbedarf b){if(b!=null){b.Nachbestellt=Mathf.Min(b.Nachbestellt,b.Offen);if(b.Nachbestellt==0)b.NachbestellMeter=0;}}
 // The reserve is collected on foot; a closed road, deep water or a
 // dynamic obstacle is never turned into a claimed walkable connection.
 bool BedarfFussFrei(Vector2 q)=>g.Frei(q,.34f,Offen,true)&&Wasserreise.Tiefe(g,q)<.4f&&(WagenTiefe==null||WagenTiefe(q)<400f)&&(WagenWegOffen==null||WagenWegOffen(q));
 bool BedarfFussSegment(Vector2 a,Vector2 b){int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));for(int i=0;i<=n;i++)if(!BedarfFussFrei(Vector2.Lerp(a,b,(float)i/n)))return false;return true;}
 bool BedarfMarktZugang(int ort,Vector2 richtung,out Vector2 zugang){
   var mitte=MarktPosition(ort);var q=g.Nahe(mitte,.34f,Offen,richtung,8);if((q-mitte).sqrMagnitude<=64&&BedarfFussFrei(q)){zugang=q;return true;}
   for(int ring=1;ring<=7;ring++)for(int i=0;i<16;i++){float winkel=i*Mathf.PI/8;q=mitte+new Vector2(Mathf.Sin(winkel),Mathf.Cos(winkel))*ring;if(BedarfFussFrei(q)){zugang=q;return true;}}
   zugang=default;return false;
 }
 bool BedarfFussPfad(Vector2 start,Vector2 ende,out List<Vector2> weg){
   weg=new List<Vector2>();if(!BedarfFussFrei(start)||!BedarfFussFrei(ende))return false;
   bool passt=g.suche.Finde(start,ende,Offen,weg)&&weg.Count>0&&(weg[weg.Count-1]-ende).sqrMagnitude<=.25f;
   if(passt){var vor=start;foreach(var q in weg){if(!BedarfFussSegment(vor,q)){passt=false;break;}vor=q;}}
   if(passt)return true;weg.Clear();return g.suche.FindeBreit(start,ende,Offen,.34f,weg,BedarfFussFrei)&&weg.Count>0&&(weg[weg.Count-1]-ende).sqrMagnitude<=.25f;
 }
 public bool BedarfNachbestellWeg(int quelle,int ziel,out float meter){
   meter=0;if(!MarktOrt(quelle)||!MarktOrt(ziel)||quelle==ziel)return false;
   if(quelle==4||ziel==4){
     int innen=quelle==4?ziel:quelle;if(innen<0||innen>2||g.strasse==null||WagenTiefe==null)return false;
     var eingang=g.strasse.Punkt(0);if(!BedarfMarktZugang(innen,eingang,out var startInnen)||!BedarfFussPfad(startInnen,eingang,out var innenweg))return false;
     var vorInnen=startInnen;foreach(var q in innenweg){meter+=Vector2.Distance(vorInnen,q);vorInnen=q;}
     for(int i=1;i<g.strasse.Punkte;i++){var q=g.strasse.Punkt(i);if(!BedarfFussSegment(vorInnen,q))return false;meter+=Vector2.Distance(vorInnen,q);vorInnen=q;}
     if((vorInnen-MarktPosition(4)).sqrMagnitude>64)return false;return meter>0;
   }
   if(!BedarfMarktZugang(quelle,MarktPosition(ziel),out var start)||!BedarfMarktZugang(ziel,MarktPosition(quelle),out var ende)||!BedarfFussPfad(start,ende,out var weg))return false;
   var vor=start;foreach(var q in weg){meter+=Vector2.Distance(vor,q);vor=q;}return meter>0;
 }
 public bool BedarfNachbestellen(){
   var b=Markt.bedarf;if(b==null||b.AgrarFracht>0||(b.Status!=2&&b.Status!=3)||b.SeitMangel<20||b.Nachbestellt>0||p.hp<=0||k.gefahr>0||!BedarfNaheBewohner(b))return false;
   int quelle=-1;float dist=float.PositiveInfinity;var kandidaten=new List<int>();
   for(int i=0;i<5;i++)if(i!=b.Ziel&&MarktOrt(i)&&Markt.bestand[i*6+b.Art]-BedarfReserviert(i,b.Art)>0)kandidaten.Add(i);
   kandidaten.Sort((a,c)=>(MarktPosition(a)-MarktPosition(b.Ziel)).sqrMagnitude.CompareTo((MarktPosition(c)-MarktPosition(b.Ziel)).sqrMagnitude));
   foreach(int i in kandidaten){float mindest=Vector2.Distance(MarktPosition(i),MarktPosition(b.Ziel))-16;if(mindest>=dist)continue;if(!BedarfNachbestellWeg(i,b.Ziel,out float d))continue;if(d<dist){quelle=i;dist=d;}}
   if(quelle<0)return false;
   b.NachbestellOrt=quelle;b.Nachbestellt=Mathf.Min(b.Offen,Markt.bestand[quelle*6+b.Art]-BedarfReserviert(quelle,b.Art));b.NachbestellMeter=dist;geaendert=true;return b.Nachbestellt>0;
 }
 public bool BedarfNachbestellungAbholen(){
   var b=Markt.bedarf;if(b==null||(b.Status!=2&&b.Status!=3)||b.Nachbestellt<=0||!MarktOrt(b.NachbestellOrt)||p.hp<=0||k.gefahr>0||
      (p.ort-MarktPosition(b.NachbestellOrt)).sqrMagnitude>64||s.vorrat[b.Art]>=9999)return false;
   int i=b.NachbestellOrt*6+b.Art,preis=MarktPreis(b.NachbestellOrt,b.Art);if(Markt.bestand[i]<=0||Markt.muenzen<preis)return false;
   Markt.bestand[i]--;Markt.muenzen-=preis;s.vorrat[b.Art]++;b.Nachbestellt--;if(b.Nachbestellt==0)b.NachbestellMeter=0;geaendert=true;return true;
 }
 int BedarfMarktNimmt(int ort,int art){
   var b=Markt.bedarf;return b!=null&&b.AgrarFracht==0&&b.Status>=1&&b.Status<=3&&b.Ziel==ort&&b.Art==art&&b.Offen>0?1:0;
 }
 void BedarfMarktLieferung(){
   var b=Markt.bedarf;if(b==null||b.Offen<=0)return;
   b.Offen--;BedarfReservierungAnpassen(b);if(b.Status==3)b.Geholfen=true;if(b.Offen==0){b.Status=4;FolgenLieferung(b,"spieler");}geaendert=true;
 }
 int BedarfNimmt(Handelsroute r){
   var b=Markt.bedarf;
   return b!=null&&b.AgrarFracht==0&&b.Status>=1&&b.Status<=3&&(b.Umgekehrt||b.Reise==r.HandelsNr)&&b.Art==r.Art&&b.Ziel==r.Ziel?Mathf.Min(b.Offen,r.Menge):0;
 }
 void BedarfLieferung(Handelsroute r,int menge){
   var b=Markt.bedarf;if(b==null||menge<=0||!b.Umgekehrt&&b.Reise!=r.HandelsNr)return;
   b.Offen-=menge;BedarfReservierungAnpassen(b);if(b.Offen==0){b.Status=4;FolgenLieferung(b,"haendler."+r.HandelsNr);}geaendert=true;
 }
 void BedarfAnkunft(Handelsroute r){var b=Markt.bedarf;if(b!=null&&b.Umgekehrt&&b.AgrarFracht==0&&b.Ziel==r.Ziel&&b.Art==r.Art&&(b.Status==0||b.Status>=4)){b.Umgekehrt=false;if(b.Status==0)b.Status=5;geaendert=true;}}
 // Nach einer ausgefallenen Fuhre lädt der Händler so viel, wie am Ziel fehlt.
 int HandelsMenge(int ziel){var m=Markt;var b=m.bedarf;if(b==null||!b.Umgekehrt||b.Ziel!=ziel||b.Art!=0||b.AgrarFracht>0)return 2;int frei=m.bestand[m.standort*6]-BedarfReserviert(m.standort,0),max=Mathf.Min(6,Reisekapazitaet);if(m.zugtier)max=Mathf.Min(max,Mathf.FloorToInt((ZugMaxMasse-280)/35f));return Mathf.Max(2,Mathf.Min(frei,Mathf.Min(max,b.Offen+2)));}
 bool BedarfNaheBewohner(Marktbedarf b)=>b!=null&&(p.ort-BedarfBewohnerOrt()).sqrMagnitude<=16&&BedarfBewohnerSicher()&&BedarfDirekt(p.ort,BedarfBewohnerOrt(),.1f);
 public string BedarfAngebot(){
   var b=Markt.bedarf;if(b==null||b.Status!=1)return "";
   return "Uns fehlen "+b.Offen+" × "+BedarfWareName(b)+". Die Lieferung ist noch nicht angekommen. "+(b.SeitMangel>=15&&Bote==null?"Kein geeigneter Bewohner ist frei. ":"")+"Beginne am zuletzt bekannten Ausgangspunkt und frage unterwegs nach.";
 }
 // The local visible requester represents a named, saved person account.
 // Only the existing local household may fund it, once, from real money.
 public string BedarfAuftraggeberId()=>Markt.bedarf==null?"":Markt.bedarf.AgrarFracht>0?Markt.bedarf.Kaeufer:Markt.bedarf.Ziel==0?"person.bedarf.glockenbruch":"";
 public int BedarfKasse(){var id=BedarfAuftraggeberId();var w=Wirtschaft?.buch;return string.IsNullOrEmpty(id)||w==null?0:w.Geld(id);}
 bool BedarfKasseAnlegen(){
   var id=BedarfAuftraggeberId();var w=Wirtschaft?.buch;if(string.IsNullOrEmpty(id)||w==null)return false;
   var a=w.Akt(id);if(a!=null)return (a.Betrieb=="personenkonto"||Markt.bedarf.AgrarFracht>0&&a.Betrieb=="bedarfsmarkt")&&a.Eigentuemer==id;
   if(Markt.bedarf.AgrarFracht>0||!w.Akteur(id,0,0,1,"personenkonto",id))return false;
   int betrag=Mathf.Min(30,w.Geld("dorf.haushalt"));if(betrag>0&&!w.Uebertragen("dorf.haushalt",id,"",0,betrag))throw new InvalidOperationException("Auftraggeberkasse nach Prüfung nicht finanzierbar");geaendert=true;return true;
 }
 public bool BedarfKasseEinzahlen(int betrag){var w=Wirtschaft?.buch;string id=BedarfAuftraggeberId();if(betrag<=0||!BedarfNaheBewohner(Markt.bedarf)||p.hp<=0||k.gefahr>0||w==null||!BedarfKasseAnlegen()||!w.SpielLohn(id,betrag,ref Markt.muenzen))return false;geaendert=true;return true;}
 public bool BedarfAnnehmen(){
   var b=Markt.bedarf;if(b==null||b.Status!=1||p.hp<=0||k.gefahr>0||!BedarfNaheBewohner(b))return false;
   BedarfKasseAnlegen();b.Status=2;geaendert=true;Anstoss("geleit",p.ort,text:"Finde die letzte Sichtung der Lieferung.");return true;
 }
 public bool BedarfAbbrechen(){
   var b=Markt.bedarf;if(b==null||(b.Status!=2&&b.Status!=3))return false;
   b.Status=1;b.Spur=false;b.Ursache=0;b.Geholfen=false;b.Nachbestellt=0;b.NachbestellMeter=0;geaendert=true;return true;
 }
 public bool BedarfSpur(){
   var b=Markt.bedarf;if(b==null||b.Status!=2||b.Spur||(p.ort-b.Sichtung).sqrMagnitude>25)return false;
   b.Spur=true;geaendert=true;Anstoss("geleit",p.ort,text:"Die Spur führt entlang des Handelswegs.");return true;
 }
 public bool BedarfUntersuchen(){
   var b=Markt.bedarf;if(b==null||b.Status!=2||!b.Spur||p.hp<=0)return false;
   var r=Markt.routen.Count==1?Markt.routen[0]:null;
   Vector2 ort=r!=null&&r.HandelsNr==b.Reise?Handelsposition(r):b.Sichtung;
   if((p.ort-ort).sqrMagnitude>36||!BedarfSichtbar(p.ort,ort))return false;
   b.Ursache=r==null||r.HandelsNr!=b.Reise?5:r.UeberfallPhase==2?1:r.Festgefahren||r.Panne>0?2:r.WegGesperrt?3:r.RastZeit>0?6:4;
   b.Status=3;geaendert=true;Anstoss("geleit",p.ort,text:BedarfGrund());return true;
 }
 public string BedarfGrund(){
   var b=Markt.bedarf;if(b==null||b.Status!=3)return "";
   switch(b.Ursache){
     case 1:return "Der Händler wird angegriffen. Hilf ihm oder besorge Ersatz.";
     case 2:return "Der Wagen steckt fest. Hilf beim Anschieben oder besorge Ersatz.";
     case 3:return "Der Weg des Wagens ist blockiert. Besorge nötigenfalls Ersatz.";
     case 4:return "Der Händler ist noch unterwegs. Begleite ihn oder besorge Ersatz.";
     case 6:return "Der Händler macht eine Rast. Begleite ihn oder besorge Ersatz.";
     default:return "Die Fährte endet; besorge die fehlende Ware.";
   }
 }
 void BedarfHilfe(Handelsroute r){
   var b=Markt.bedarf;if(b!=null&&b.Status==3&&b.Reise==r.HandelsNr&&p.hp>0&&(p.ort-Handelsposition(r)).sqrMagnitude<=144){b.Geholfen=true;geaendert=true;}
 }
 public bool BedarfAbgeben(){
   var b=Markt.bedarf;if(b==null||b.Status!=3||b.Offen<=0||!BedarfNaheBewohner(b)||k.gefahr>0||p.hp<=0)return false;
   if(b.AgrarFracht>0){var w=Wirtschaft?.buch;if(w==null||!w.SpielAbgabeAmOrt("spieler",b.Kaeufer,b.Ware,1,b.Ziel))return false;if(!w.Verbrauchen(b.Kaeufer,b.Ware,1))throw new InvalidOperationException("Ersatzware nach Übergabe fehlt");}
   else{if(s.vorrat[b.Art]<=0)return false;s.vorrat[b.Art]--;}
   b.Offen--;BedarfReservierungAnpassen(b);b.Geholfen=true;if(b.Offen==0){b.Status=4;FolgenLieferung(b,"spieler");}geaendert=true;return true;
 }
 public bool BedarfLohn(){
   var b=Markt.bedarf;if(b==null||b.Status!=4||!b.Geholfen||b.LohnGebucht||p.hp<=0||!BedarfNaheBewohner(b)||Markt.muenzen>int.MaxValue-15)return false;
   var w=Wirtschaft?.buch;var id=BedarfAuftraggeberId();if(w==null||string.IsNullOrEmpty(id)||!w.SpielAuszahlung(id,15,ref Markt.muenzen))return false;b.LohnGebucht=true;AuftragEP();geaendert=true;return true;
 }
}
}
