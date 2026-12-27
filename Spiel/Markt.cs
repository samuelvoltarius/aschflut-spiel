using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class Handelsroute {
 public int Start,Ziel,Menge,Art,AgrarFracht;
 public float Fortschritt;
 public bool Angehalten,Festgefahren,Bergung,WegGesperrt;
 public List<Vector2> Weg;
 public int GeleitStatus, UeberfallPhase, Angreifer, GeleitPlan,HandelsNr;
 public bool GeleitPlanFest;
 public float UeberfallZeit,HaendlerSchaden;
 public float PersonHalt,Wende; // Wende: Winkel, um den der Wagen vor der Abfahrt noch zu drehen ist
 public float Tempo,Radweg,Festzeit,Hilfe,Feuerschaden,UmwegWarte,RastZeit,RastSperre;
 public int Umkehr,Panne;public float SperreZeit,PanneZeit; // Umkehr: 1 sucht den Rückweg vor einer Sperre, 2 fährt zurück; Panne: 1 Rad, 2 Zugtier
 // Serializable cart state; simulation continues offscreen.
 public float KarrenNeigung,KippZeit,KarrenBergung,KippSeite,FrachtVersatz,FrachtTempo,KippSperre;
 public int FrachtVerloren;
 public int ZugWechsel,PannenGrund; public float ZugHalt,ZugNotzeit;
}
[Serializable] public sealed class Siedlungsmarkt {
 public int siedlungId;public string name;public float x,z;public Vector2 P=>new Vector2(x,z);
}
[Serializable] public sealed class Aussenmarkt {
 public string id,name;public float x,z;public bool freigegeben;
 public Vector2 P=>new Vector2(x,z);
}
[Serializable] public sealed class Marktstand {
 public int[] bestand=new int[18];
 public int muenzen=100;
 public List<Fund> funde=new List<Fund>();
 public int standort=0,richtung=1,naechsteReise=1;
 public Marktbedarf bedarf;
 public Botengang bote;
 public Siedlungsmarkt siedlungsmarkt;
 public Aussenmarkt aussenmarkt;
 public Erschoepfung.Zustand zieher,zugkraft;
 public bool vorortNaechst,direktVorortNaechst;public int vorortHeim;
 public float radWeg,zugWeg;public int pannenNr; // Strecke seit dem letzten Rad und Beschlag
 public bool zugtier,zugInit; public int zugFutter,zugWasser; public float zugHunger,zugDurst;
 public float verletzung;
 public Vector2 letzterOrt,letzterWagen;public bool ortGesetzt,wagenGesetzt;
 public float wartezeit=8;
 public List<Handelsroute> routen=new List<Handelsroute>();
 public Marktstand(){for(int i=0;i<bestand.Length;i++)bestand[i]=12;}
}
public partial class Fahrt {
 public Func<Vector2,Vector4> WagenBoden;
 public Func<Vector2,float> WagenHitze;
 public Func<Vector2,bool> WagenFestboden;
 public Func<Vector2,float> WagenTiefe;
 public Func<Vector2,float> WagenTemperatur;
 // Optional adapter for actual bridge/road closure; null means no external data.
 public Func<Vector2,bool> WagenWegOffen;
 public Marktstand Markt { get { if(s.markt==null)s.markt=new Marktstand(); return s.markt; } }
 public bool MarktOrt(int ort)=>g!=null&&g.Bruch&&ort>=0&&(ort<3&&ort<g.zones.Length||ort==3&&Markt.siedlungsmarkt!=null&&Markt.bestand.Length>=24||ort==4&&Markt.aussenmarkt!=null&&Markt.aussenmarkt.freigegeben&&Markt.bestand.Length==30);
 public Vector2 MarktPosition(int ort)=>ort==4?Markt.aussenmarkt.P:ort==3?Markt.siedlungsmarkt.P:g.zones[ort].P;
 public string MarktName(int ort)=>ort==4?Markt.aussenmarkt.name:ort==3?Markt.siedlungsmarkt.name:g.zones[ort].name;
 public bool SiedlungsmarktEinrichten(int id){
   if(!g.Bruch||s.siedlungen==null||Markt.siedlungsmarkt!=null)return false;
   foreach(var d in s.siedlungen)if(d!=null&&d.id==id&&d.gebiet==g.id&&Siedlungen.AnzahlBauten(d,4)>0){
     var m=Markt;if(m.bestand.Length<24)Array.Resize(ref m.bestand,24);m.siedlungsmarkt=new Siedlungsmarkt{siedlungId=d.id,name=d.name,x=d.x,z=d.z};geaendert=true;return true;
   }
   return false;
 }
 // The world team registers its own persistent identity, without creating an
 // operating market, road or stock until the physical site is certified.
 public bool AussenmarktVormerken(Vector2 vorlaeufig){
   if(!g.Bruch||Markt.aussenmarkt!=null||float.IsNaN(vorlaeufig.x)||float.IsNaN(vorlaeufig.y)||
      float.IsInfinity(vorlaeufig.x)||float.IsInfinity(vorlaeufig.y)||Mathf.Abs(vorlaeufig.x)>=10000||Mathf.Abs(vorlaeufig.y)>=10000)return false;
   var m=Markt;if(m.bestand.Length<30)Array.Resize(ref m.bestand,30);
   m.aussenmarkt=new Aussenmarkt{id="welt.glockenbruch.stauweg.vorort",name="Stauweg-Vorort",x=vorlaeufig.x,z=vorlaeufig.y,freigegeben=false};geaendert=true;return true;
 }
 float vorortPruefzeit;bool vorortSucht;
 // Am Stück stand das neue Spiel hier rund 0,9 s im ersten Schritt. Die Suche läuft mit derselben Stücksuche wie beim Aufbruch;
 // solange sie rechnet, bekommt der Händler in diesem Schritt keine zweite Portion.
 void VorortPruefen(float dt){
   karrenGerechnet=false;
   if(vorortSucht&&stauAuftrag!=null&&!stauAuftrag.fertig){KarrenWeiter(dt);karrenGerechnet=true;return;}
   vorortPruefzeit-=dt;if(vorortPruefzeit>0&&!vorortSucht)return;
   bool warte=karrenWartet;karrenGeteilt=true;karrenWartet=false;try{VorortMarktAktivieren();vorortSucht=karrenWartet;}finally{karrenGeteilt=false;karrenWartet=warte;}
   if(vorortSucht)return;vorortPruefzeit=15;if(MarktOrt(4))VorortKraftVorbereiten();
 }
 public bool VorortMarktAktivieren(){
   if(!g.Bruch||g.strasse==null||WagenTiefe==null)return false;
   if(Markt.aussenmarkt==null)AussenmarktVormerken(StauVorort.Markt);
   var a=Markt.aussenmarkt;if(a==null||a.id!=StauVorort.Id||Vector2.Distance(a.P,StauVorort.Markt)>.01f)return false;
   if(a.freigegeben)return true;
   if(!StauanschlussVon(0,out var weg)||!VorortWagenHalt(out var halt)||!WagenDirekt(weg[weg.Count-1],halt))return false;
   a.freigegeben=true;geaendert=true;return true;
 }
 public int MarktPreis(int ort,int art){
   if(!MarktOrt(ort)||art<0||art>=6)return 0;
   int preis=Mathf.Clamp(10+(12-MarktVerfuegbar(ort,art))/3,5,14);
   var b=Markt.bedarf;if(b!=null&&b.Status>=1&&b.Status<=3&&b.Offen>0&&b.AgrarFracht==0&&b.Ziel==ort&&b.Art==art)preis+=Mathf.Min(3,b.Offen);
   return preis;
 }
 public int MarktVerkaufspreis(int ort,int art)=>MarktPreis(ort,art)/2;
 public int MarktVerfuegbar(int ort,int art)=>!MarktOrt(ort)||art<0||art>=6?0:Mathf.Max(0,Markt.bestand[ort*6+art]-BedarfReserviert(ort,art));
 public bool MarktKauf(int ort,int art){
   if(!RufRecht("handel",ort,out _)||!MarktOrt(ort)||art<0||art>=6||probe||k.gefahr>0||ort==4&&!VorortKraftArbeitet()||Vector2.Distance(p.ort,MarktPosition(ort))>8)return false;
   var m=Markt;int i=ort*6+art,preis=MarktPreis(ort,art);
   if(MarktVerfuegbar(ort,art)<=0||m.muenzen<preis||s.vorrat[art]>=9999)return false;
   m.bestand[i]--;m.muenzen-=preis;s.vorrat[art]++;geaendert=true;return true;
 }
 public bool MarktVerkauf(int ort,int art){
   if(!MarktOrt(ort)||art<0||art>=6||probe||k.gefahr>0||ort==4&&!VorortKraftArbeitet()||Vector2.Distance(p.ort,MarktPosition(ort))>8)return false;
   var m=Markt;int i=ort*6+art,preis=MarktVerkaufspreis(ort,art);
   int bedarf=BedarfMarktNimmt(ort,art);
   if(s.vorrat[art]<=0||(bedarf==0&&m.bestand[i]>=9999)||m.muenzen>int.MaxValue-preis)return false;
   s.vorrat[art]--;if(bedarf>0)BedarfMarktLieferung();else m.bestand[i]++;
   m.muenzen+=preis;geaendert=true;return true;
 }
 public Handelsroute Handelsstart(int start,int ziel,int art,int menge){
   if(!MarktOrt(start)||!MarktOrt(ziel)||start==4&&!VorortKraftArbeitet()||!(Math.Abs(start-ziel)==1&&start<4&&ziel<4||start<3&&ziel==4||start==4&&ziel<3)||art<0||art>=6||menge<0||menge==0&&!handelsLeer||menge>Reisekapazitaet)return null;
   var m=Markt;int i=start*6+art;
   int reserviert=BedarfReserviert(start,art);
   if(m.routen.Count!=0||m.bestand[i]-reserviert<menge||m.zugtier&&280+35*menge>ZugMaxMasse)return null;
   var r=new Handelsroute{Start=start,Ziel=ziel,Art=art,Menge=menge,HaendlerSchaden=m.verletzung};
   if(!HandelsrouteVorbereiten(r))return null;
   if(m.naechsteReise<=0)m.naechsteReise=1;
   if(m.naechsteReise==int.MaxValue)return null;
   r.HandelsNr=m.naechsteReise++;GeleitPlanen(r);
   m.bestand[i]-=menge;m.routen.Add(r);PostVerladen(r);if(menge>0)BedarfStart(r);geaendert=true;return r;
 }

 Vector2Int karrenErsatz=new Vector2Int(-1,-1);
 bool HandelsrouteVorbereiten(Handelsroute r){
   if(r==null)return false;int start=r.Start,ziel=r.Ziel;var m=Markt;
   bool vorort=start==4||ziel==4;if(!KarrenBodenBereit(MarktPosition(start),MarktPosition(ziel)))return false;
   if(vorort){if(!BaueVorortweg(r))return false;}
   else {
     bool siedlungsweg=start==3||ziel==3;int mitte=(start==0||ziel==0)?15:9;
     if(m.ortGesetzt&&m.standort==start&&!WagenFreierPunkt(m.letzterOrt))return false;
     Vector2 zwischen=siedlungsweg?(MarktPosition(start)+MarktPosition(ziel))*.5f:g.zones[mitte].P;
     Vector2 a=m.ortGesetzt&&m.standort==start?m.letzterOrt:KarrenPlatz(MarktPosition(start),zwischen);if(KarrenHaelt)return false;
     Vector2 b=WagenNahe(zwischen,a),c=KarrenPlatz(MarktPosition(ziel),b);if(KarrenHaelt)return false;
     Vector2 richtung=((siedlungsweg?c:b)-a).normalized;
     Vector2 hinten=m.wagenGesetzt&&m.standort==start?m.letzterWagen:KarrenHinten(a,richtung);
     if(siedlungsweg?!BaueSiedlungsweg(r,hinten,a,c):!BaueWagenweg(r,hinten,a,b,c))return false;
   }
   return true;
 }

 const float WagenRadius=.85f;
 bool BaueVorortweg(Handelsroute r){
   int markt=r.Start==4?r.Ziel:r.Start;
   if(KarrenKoerper!=null&&!karrenNetzplan&&g.strasse!=null)return VorortwegGespann(r,markt);
   if(markt<0||markt>2||!StauanschlussVon(markt,out var weg)||!VorortWagenHalt(out var halt)||!WagenDirekt(weg[weg.Count-1],halt))return false;
   if(Vector2.Distance(weg[weg.Count-1],halt)>.01f)weg.Add(halt);
   if(r.Start==4)weg.Reverse();var m=Markt;
   Vector2 anfang=m.ortGesetzt&&m.standort==r.Start?m.letzterOrt:weg[0];
   if(!WagenFreierPunkt(anfang))return false;
   if(Vector2.Distance(anfang,weg[0])>.01f){
     // Der Halt kann einige Meter vor dem Markt liegen, wenn das Gespann nur dort wenden kann.
     if(!WagenDirekt(anfang,weg[0])){var hin=new List<Vector2>();if(KarrenKoerper==null||!KarrenWegGrob(anfang,weg[0],hin))return false;for(int i=hin.Count-1;i>=0;i--)if((hin[i]-weg[0]).sqrMagnitude>.0001f)weg.Insert(0,hin[i]);}
     if((weg[0]-anfang).sqrMagnitude>.0001f)weg.Insert(0,anfang);
   }
   Vector2 richtung=Vector2.zero;for(int i=1;i<weg.Count;i++)if((weg[i]-anfang).sqrMagnitude>.04f){richtung=(weg[i]-anfang).normalized;break;}
   if(richtung.sqrMagnitude<.01f)return false;
   Vector2 hinten=m.wagenGesetzt&&m.standort==r.Start?m.letzterWagen:KarrenHinten(anfang,richtung);
   if(!WagenFreierPunkt(hinten)||!WagenDirekt(hinten,anfang))return false;
   if(karrenNetzplan){karrenWende=0;weg.Insert(0,hinten);if(weg.Count>2048)return false;r.Weg=weg;KarrenAnfang(r);return true;}
   var neu=new List<Vector2>();Vector2 ende=r.Start==4?KarrenPlatz(MarktPosition(markt),weg[Mathf.Max(0,weg.Count-2)]):KarrenKoerper==null?halt:KarrenPlatz(StauVorort.Markt,halt,20);if(KarrenHaelt)return false;if(KarrenKoerper!=null&&!WagenFreierPunkt(ende))ende=halt;
   if(KarrenKoerper!=null&&KarrenWeg(hinten,anfang,ende,neu)&&KarrenStufe<3)weg=neu;else if(KarrenHaelt)return false;else{karrenWende=0;weg.Insert(0,hinten);}
   if(weg.Count>2048)return false;r.Weg=weg;KarrenAnfang(r);return true;
 }
 // Mit geladener Szene sucht das Gespann seinen Weg selbst, verteilt über mehrere Bilder. Der grobe Anschluss über die
 // Straße lieferte hier nur die Blickrichtung, hielt das Spiel dafür aber mehrere Sekunden an.
 bool VorortwegGespann(Handelsroute r,int markt){
   if(markt<0||markt>2||!VorortWagenHalt(out var halt))return false;var m=Markt;Vector2 eingang=g.strasse.Punkt(0),schluss=g.strasse.Punkt(g.strasse.Punkte-1);bool heim=r.Start==4;
   Vector2 anfang=m.ortGesetzt&&m.standort==r.Start?m.letzterOrt:heim?halt:KarrenPlatz(MarktPosition(markt),eingang);if(KarrenHaelt||!WagenFreierPunkt(anfang))return false;
   Vector2 richtung=((heim?schluss:eingang)-anfang).normalized;if(richtung.sqrMagnitude<.01f)richtung=Vector2.up;
   Vector2 hinten=m.wagenGesetzt&&m.standort==r.Start?m.letzterWagen:KarrenHinten(anfang,richtung);if(!WagenFreierPunkt(hinten)||!WagenDirekt(hinten,anfang))return false;
   Vector2 ende=heim?KarrenPlatz(MarktPosition(markt),eingang):KarrenPlatz(StauVorort.Markt,halt,20);if(KarrenHaelt)return false;if(!WagenFreierPunkt(ende))ende=halt;
   var weg=new List<Vector2>();if(!KarrenWeg(hinten,anfang,ende,weg)||KarrenStufe==3||weg.Count>2048)return false;r.Weg=weg;KarrenAnfang(r);return true;
 }
 bool BaueSiedlungsweg(Handelsroute r,Vector2 hinten,Vector2 anfang,Vector2 ende){
   if(!WagenFreierPunkt(hinten)||!WagenFreierPunkt(anfang)||!WagenFreierPunkt(ende)||!WagenDirekt(hinten,anfang))return false;
   var weg=new List<Vector2>();if(!KarrenWeg(hinten,anfang,ende,weg))return false;if(weg.Count<3||weg.Count>2048)return false;
   r.Weg=weg;KarrenAnfang(r);return true;
 }
 bool BaueWagenweg(Handelsroute r,Vector2 hinten,Vector2 anfang,Vector2 mitte,Vector2 ende){
   if(!WagenFreierPunkt(hinten)||!WagenFreierPunkt(anfang)||!WagenFreierPunkt(mitte)||!WagenFreierPunkt(ende)||!WagenDirekt(hinten,anfang))return false;
   var weg=new List<Vector2>();
   if(KarrenKoerper!=null&&KarrenWeg(hinten,anfang,ende,weg)&&KarrenStufe<3){r.Weg=weg;KarrenAnfang(r);return true;}
   if(KarrenHaelt)return false;
   weg.Clear();weg.Add(hinten);weg.Add(anfang);var teil=new List<Vector2>();
   if(!KarrenWegGrob(anfang,mitte,teil))return false;
   weg.AddRange(teil);teil.Clear();
   if(!KarrenWegGrob(mitte,ende,teil))return false;
   weg.AddRange(teil);if(weg.Count<2||weg.Count>2048)return false;
   r.Weg=weg;r.Fortschritt=Vector2.Distance(hinten,anfang)/HandelswegLaenge(r);return true;
 }
 void KarrenAnfang(Handelsroute r){r.Fortschritt=Vector2.Distance(r.Weg[0],r.Weg[1])/HandelswegLaenge(r);r.Wende=karrenWende;}
 public float HandelswegLaenge(Handelsroute r){
   if(r.Weg==null||r.Weg.Count<2){int z=(r.Start==0||r.Ziel==0)?15:9;return Vector2.Distance(MarktPosition(r.Start),g.zones[z].P)+Vector2.Distance(g.zones[z].P,MarktPosition(r.Ziel));}
   KarrenMessen(r.Weg);return Mathf.Max(.001f,karrenMass[r.Weg.Count-1]);
 }
 public Vector2 Handelsposition(Handelsroute r)=>HandelspositionBei(r,r.Fortschritt);
 public Vector2 HandelspositionBei(Handelsroute r,float fortschritt){
   if(r.Weg==null||r.Weg.Count<2){
     int z=(r.Start==0||r.Ziel==0)?15:9;Vector2 a=MarktPosition(r.Start),b=g.zones[z].P,c=MarktPosition(r.Ziel);
     float l1=Vector2.Distance(a,b),l2=Vector2.Distance(b,c),d=Mathf.Clamp01(fortschritt)*(l1+l2);
     return d<l1?Vector2.Lerp(a,b,d/Mathf.Max(.001f,l1)):Vector2.Lerp(b,c,(d-l1)/Mathf.Max(.001f,l2));
   }
   return KarrenBei(r.Weg,fortschritt);
 }
  bool WagenFreierPunkt(Vector2 q)=>WagenFreierPunkt(q,WagenRadius);
 // Geplant wird mit vollem Halbmesser in 15-cm-Schritten. Unterwegs liegen die geprüften Orte dazwischen:
 // an einer Kante fehlen dort wenige Millimeter, das darf den Wagen nicht für immer sperren.
 // Ebenso Löcher der Fahrbahnkarte, die schmaler sind als dieses Raster: sind zwei gegenüberliegende
 // Nachbarn frei, steht dort nichts. Tore, Stämme und Bauten sind breiter und sperren weiterhin.
 bool WagenRollt(Vector2 q){
   const float r=WagenRadius-.03f,n=.1f;if(WagenFreierPunkt(q,r))return true;
   if(WagenFreierPunkt(q+new Vector2(n,0),r)&&WagenFreierPunkt(q-new Vector2(n,0),r)||WagenFreierPunkt(q+new Vector2(0,n),r)&&WagenFreierPunkt(q-new Vector2(0,n),r))return true;
   // Breitere Lücken bis 25 cm nur dort, wo die sichtbare Szene nachweislich Platz lässt. Sonst hing es
   // von der Schrittweite ab, ob der Wagen darüber hinwegkam oder für immer stehen blieb.
   if(KarrenKoerper==null||!g.Bruch||KarrenLuft(q)<.85f)return false;
   for(int i=0;i<4;i++){var d=Richtung(i*Mathf.PI/4)*.25f;if(WagenFreierPunkt(q+d,r)&&WagenFreierPunkt(q-d,r))return true;}
   return false;
 }
 bool WagenRollt(Vector2 a,Vector2 b){int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));for(int i=0;i<=n;i++)if(!WagenRollt(Vector2.Lerp(a,b,i/(float)n)))return false;return true;}
 bool WagenFreierPunkt(Vector2 q,float radius){
   karrenArbeit+=KarrenDraussen(q)?20:3;bool alt=g.Frei(q,radius,Offen);if(!alt)karrenArbeit+=3;if(KarrenAmRand(q))karrenArbeit+=2; // Straßenprüfung und Wassertiefe jenseits der Karte sind gemessen die teuren Teile
   // Neue Trasse nur mit geladener, realer Geometrie und Wasserabfrage.
   bool strasse=!alt&&WagenTiefe!=null&&g.WagenStrassenGeometrie(q,radius,Offen);
   return (alt||strasse)&&Siedlungen.HandelsplatzFrei(this,q,radius)&&(WagenTiefe==null||WagenTiefe(q)<150f)&&(WagenWegOffen==null||WagenWegOffen(q))&&!BrueckeSperrt(q);
 }
 bool WagenDirekt(Vector2 a,Vector2 b){
   int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));
   for(int i=0;i<=n;i++)if(!WagenFreierPunkt(Vector2.Lerp(a,b,i/(float)n)))return false;
   return true;
 }
 public bool VorortWagenHalt(out Vector2 halt){
   halt=WagenNahe(StauVorort.Markt,StauVorort.Wagen);
   return Vector2.Distance(halt,StauVorort.Markt)<=5.5f&&WagenFreierPunkt(halt);
 }
 // Tatsächlicher, gegen Freiraum, Wasser und geladene Szenengeometrie
 // geprüfter Anschluss. Er bucht weder Fracht noch behauptet einen Markt.
 readonly List<Vector2>[] stauCache=new List<Vector2>[6];
 public bool StauanschlussVon(int markt,out List<Vector2> weg){
   weg=new List<Vector2>();if(!MarktOrt(markt)||markt>=3||g.strasse==null||WagenTiefe==null)return false;
   Vector2 start=WagenNahe(MarktPosition(markt),g.strasse.Punkt(0)),eingang=g.strasse.Punkt(0);
   int cacheId=markt*2+(Offen?1:0);var cache=stauCache[cacheId];
   if(KarrenKoerper!=null)KarrenRaumPruefen();
   if(cache!=null&&(cache.Count<2||(cache[0]-start).sqrMagnitude>=.0001f||(cache[cache.Count-1]-g.strasse.Punkt(g.strasse.Punkte-1)).sqrMagnitude>=.0001f))cache=null;
   // Eben geprüft und nichts gebaut oder umgestürzt: gilt so lange wie die gemerkten Rasterpunkte.
   var geprueft=stauGeprueft[cacheId];if(cache!=null&&KarrenKoerper!=null&&geprueft.stand==karrenStand&&Mathf.Abs(k.zeit-geprueft.zeit)<45){weg.AddRange(cache);return true;}
   if(!WagenFreierPunkt(start)||!WagenFreierPunkt(eingang))return false;
   var a=stauAuftrag;
   if(a==null||a.platz!=cacheId||a.start!=start||a.stand!=karrenStand){a=new StauAuftrag{platz=cacheId,start=start,stand=karrenStand,alt=cache};a.lauf=StauSuche(a,eingang).GetEnumerator();}
   // Beim Aufbruch des Händlers wartet der Wagen, bis die Suche in Stücken fertig ist.
   if(karrenGeteilt&&!a.fertig){stauAuftrag=a;karrenWartet=true;return false;}
   KarrenRechne(a,long.MaxValue);
   if(ReferenceEquals(a,stauAuftrag))stauAuftrag=null;
   if(!a.gut)return false;weg.AddRange(a.weg);stauCache[cacheId]=new List<Vector2>(weg);stauGeprueft[cacheId]=(karrenStand,k.zeit);return true;
 }
 // Anschluss eines Marktes an die Staustraße. Am Stück gerechnet stand das Spiel hier 4 bis 9 Sekunden.
 sealed class StauAuftrag:KarrenLauf {public int platz,stand;public Vector2 start;public bool gut;public List<Vector2> alt,weg=new List<Vector2>();}
 StauAuftrag stauAuftrag;readonly (int stand,float zeit)[] stauGeprueft=new (int,float)[6];
 IEnumerable<int> StauSuche(StauAuftrag auftrag,Vector2 eingang){
   var start=auftrag.start;var weg=auftrag.weg;var teil=new List<Vector2>();var cache=auftrag.alt;
   if(cache!=null){bool frei=true;for(int i=1;i<cache.Count&&frei;i++){foreach(int x in WagenDirektTeile(cache[i-1],cache[i]))yield return x;frei=karrenStreckeFrei;}if(frei){weg.AddRange(cache);auftrag.gut=true;yield break;}}
   var suche=auftrag.suche=new Wege(g);
   // Zuerst über die gemerkten Rasterpunkte suchen und nur das Ergebnis genau prüfen: sonst steht das Spiel hier Sekunden.
   bool schnell=false;if(KarrenKoerper!=null){foreach(int x in suche.FindeBreitTeile(start,eingang,Offen,WagenRadius,teil,KarrenFrei))yield return x;schnell=suche.gefunden;var a=start;foreach(var q in teil){if(!schnell)break;foreach(int x in WagenDirektTeile(a,q))yield return x;schnell=karrenStreckeFrei;a=q;}}
   if(!schnell){teil.Clear();foreach(int x in suche.FindeBreitTeile(start,eingang,Offen,WagenRadius,teil,WagenFreierPunkt))yield return x;if(!suche.gefunden)yield break;}
   weg.Add(start);weg.AddRange(teil);
   for(int i=1;i<g.strasse.Punkte;i++){
     var q=g.strasse.Punkt(i);foreach(int x in WagenDirektTeile(weg[weg.Count-1],q))yield return x;if(!karrenStreckeFrei){weg.Clear();yield break;}weg.Add(q);
   }
   foreach(int x in KarrenGelaende(StauVorort.Markt,9))yield return x;
   auftrag.gut=weg.Count>=2;
 }
 public Vector2 HaendlerStandort(){
   var m=Markt;if(m.ortGesetzt)return m.letzterOrt;
   bool stuecke=karrenGeteilt;karrenGeteilt=false;Vector2 q;try{q=KarrenPlatz(MarktPosition(m.standort),MarktPosition(m.standort));}finally{karrenGeteilt=stuecke;}
   if(WagenFreierPunkt(q)){m.letzterOrt=q;m.ortGesetzt=true;geaendert=true;}return q;
 }
 public Vector2 HaendlerWagenStandort(){
   var m=Markt;if(m.wagenGesetzt)return m.letzterWagen;
   Vector2 vorn=HaendlerStandort();int ziel=m.standort==0?1:m.standort==3||m.standort==4?2:m.standort==2&&m.siedlungsmarkt==null?1:m.standort+m.richtung;
   int mitte=(m.standort==0||ziel==0)?15:9;Vector2 q=WagenNahe(g.zones[mitte].P,vorn);
   Vector2 d=(q-vorn).normalized;if(d.sqrMagnitude<.001f)d=Vector2.up;
   Vector2 hinten=KarrenHinten(vorn,d);
   if(WagenFreierPunkt(hinten)&&WagenDirekt(hinten,vorn)){m.letzterWagen=hinten;m.wagenGesetzt=true;geaendert=true;}
   return hinten;
 }
 Vector2 WagenNahe(Vector2 p,Vector2 von){
   if(WagenFreierPunkt(p))return p;float a=Mathf.Atan2(von.x-p.x,von.y-p.y);
   for(int i=1;i<=22;i++)for(int j=0;j<20;j++){
     float w=a+j*.3141593f;var q=p+new Vector2(Mathf.Sin(w),Mathf.Cos(w))*(.245f*i);
     if(WagenFreierPunkt(q))return q;
   }
   return p;
 }
 bool WagenWegSichern(Handelsroute r){
   if(r.Weg!=null&&r.Weg.Count>=2)return true;
   // Legacy trip: keep its exact present position; never teleport a blocked save.
   Vector2 anfang=Handelsposition(r),naechster=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+.002f));
   Vector2 richtung=(naechster-anfang).normalized;if(richtung.sqrMagnitude<.001f)richtung=Vector2.up;
   Vector2 hinten=anfang-richtung*1.35f,ende=WagenNahe(MarktPosition(r.Ziel),anfang);
   var weg=new List<Vector2>{hinten,anfang};var teil=new List<Vector2>();
   if(!WagenFreierPunkt(hinten)||!WagenFreierPunkt(anfang)||!WagenFreierPunkt(ende)||!WagenDirekt(hinten,anfang)||!g.suche.FindeBreit(anfang,ende,Offen,WagenRadius,teil,WagenFreierPunkt))return false;
   weg.AddRange(teil);if(weg.Count<3||weg.Count>2048)return false;
   r.Weg=weg;r.Fortschritt=Vector2.Distance(hinten,anfang)/HandelswegLaenge(r);geaendert=true;return true;
 }
 bool WagenUmweg(Handelsroute r,Vector2? sperre=null){
   if(r.Weg==null||r.Weg.Count<2)return false;
   float laenge=HandelswegLaenge(r);Vector2 vorn=Handelsposition(r);
   Vector2 hinten=HandelspositionBei(r,Mathf.Max(0,r.Fortschritt-1.35f/laenge));
   Vector2 ende=r.Ziel==4?r.Weg[r.Umkehr==1?0:r.Weg.Count-1]:KarrenPlatz(MarktPosition(r.Ziel),vorn);
   if(KarrenHaelt||!WagenRollt(vorn)||!WagenRollt(hinten)||!WagenFreierPunkt(ende)||!WagenRollt(hinten,vorn))return false;
   // Um einen Menschen herum genügt ein kurzer Bogen, der nach einigen Metern in den alten Weg mündet.
   if(sperre.HasValue)foreach(float weit in new[]{7f,11f,16f}){
     float t=r.Fortschritt+weit/laenge;if(t>=1)break;Vector2 p1=HandelspositionBei(r,t),tangente=(HandelspositionBei(r,Mathf.Min(1,t+.3f/laenge))-p1).normalized;var bogen=new List<Vector2>();
     if(!KarrenWeg(hinten,vorn,p1,bogen,sperre,tangente)||bogen.Count<3){if(KarrenHaelt)return false;continue;}
     float d=0;bool los=false;for(int i=1;i<r.Weg.Count;i++){d+=Vector2.Distance(r.Weg[i-1],r.Weg[i]);if(d>t*laenge+.5f||los){bogen.Add(r.Weg[i]);los=true;}}
     if(bogen.Count>2048)return false;r.Weg=bogen;KarrenAnfang(r);r.WegGesperrt=false;geaendert=true;return true;
   }
   var neu=new List<Vector2>();if(!KarrenWeg(hinten,vorn,ende,neu,sperre)||sperre.HasValue&&KarrenStufe==3)return false;if(neu.Count<3||neu.Count>2048)return false;
   // Den groben Ersatzweg kann das Gespann vor einem Baum nicht fahren; es stünde gleich wieder.
   if(KarrenStufe==3&&KarrenKoerper!=null&&r.Umkehr==0&&StammVor(vorn)!=null)return false;
   r.Weg=neu;KarrenAnfang(r);r.WegGesperrt=false;if(r.Umkehr==1)r.Umkehr=2;geaendert=true;return true;
 }
 public void HandelTick(float dt){
   if(!g.Bruch||probe||dt<=0)return;
   // Split at the deadline: an arrival after it must not be credited early.
   var b=s.markt?.bedarf;
   float bis=b!=null&&b.Status==0?Mathf.Max(0,b.Frist-b.Zeit):dt;
   if(b!=null&&b.Status==0&&bis<dt){
     if(bis>0){HandelSchritt(bis);BedarfTick(bis);}else BedarfTick(.0001f);
     float rest=dt-bis;if(rest>0){HandelSchritt(rest);BedarfTick(rest);}
   }else{HandelSchritt(dt);BedarfTick(dt);}
   var boteVor=Bote;int phaseVor=boteVor==null?-1:boteVor.phase;
   Zeitmarke.M("Handel");BotenTick(dt);Zeitmarke.M("Boten");
   // A report completion has already consumed this interval; return to the
   // workplace starts with the next tick, never with the same elapsed time.
   if(boteVor==null||phaseVor==3||Bote!=boteVor||Bote.phase!=3)VorortKraftTick(dt);
 }
 void HandelSchritt(float dt){var r=s.markt?.routen!=null&&s.markt.routen.Count==1?s.markt.routen[0]:null;HandelSchrittKern(dt);AgrarSynchronisiere(r);}
 public string HandelsHalt{get;private set;}="";
 // Fehlt die übliche Ware zu lange, nimmt der Händler etwas anderes mit und fährt notfalls leer weiter. Sonst
 // bliebe er an einem ausverkauften Ort für immer stehen, und kein Markt bekäme mehr etwas.
 bool handelsLeer;float handelsOhneWare;
 void HandelsErsatzware(ref int art,ref int menge){
   var m=Markt;if(MarktVerfuegbar(m.standort,art)>=menge){handelsOhneWare=0;return;}
   if(handelsOhneWare<=0)handelsOhneWare=k.zeit;if(k.zeit-handelsOhneWare<30)return;
   int best=1;menge=0;for(int w=0;w<6;w++){int frei=MarktVerfuegbar(m.standort,w);if(frei>best){best=frei;art=w;menge=2;}}
 }
 void HandelSchrittKern(float dt){
   var m=Markt;Zeitmarke.M("vor dem Handel");
   VorortPruefen(dt);Zeitmarke.M("Vorort");
   if(m.zieher==null)m.zieher=new Erschoepfung.Zustand();
   if(m.routen.Count==0){
     float vor=m.zieher.kurz+m.zieher.lang+m.zieher.atem;
     Erschoepfung.Schritt(m.zieher,dt,0,0,0,0,18,false,false);
     if(vor!=m.zieher.kurz+m.zieher.lang+m.zieher.atem)geaendert=true;
     m.wartezeit=Mathf.Max(0,m.wartezeit-dt);
     if(m.wartezeit>0)KarrenVorabPlanen(dt);
     if(m.wartezeit<=0&&GeleitWartet())m.wartezeit=1;
     if(m.wartezeit<=0){
       int ziel;
       if(m.standort==0){m.richtung=1;ziel=MarktOrt(4)&&m.direktVorortNaechst&&!PostWartet(0,1)&&!FuhreSchuldig(1)?4:1;}
       else if(m.standort==4){m.richtung=-1;ziel=m.vorortHeim>=1&&m.vorortHeim<=3?m.vorortHeim-1:2;}
       else if(m.standort==3){m.richtung=-1;ziel=2;}
       else if(m.standort==2&&m.richtung>0){
         if(MarktOrt(4)&&(m.siedlungsmarkt==null||m.vorortNaechst))ziel=4;
         else if(MarktOrt(3))ziel=3;
         else{m.richtung=-1;ziel=1;}
       }else ziel=m.standort+m.richtung;
       // Solange die Wegsuche noch rechnet, wird nichts anderes neu geprüft; das Ergebnis prüft der Aufbruch selbst.
       // Auch der Ersatzweg wird über mehrere Bilder gerechnet; am Stück stand das Spiel dafür mehrere Sekunden.
       bool ersatz=karrenErsatz.x==m.standort&&karrenErsatz.y>=0;if(ersatz)ziel=karrenErsatz.y;
       int wer=1+m.standort*8+ziel;if(KarrenRechnetNoch(wer)){KarrenWeiter(dt);return;}
       karrenGeteilt=true;karrenWartet=false;Handelsroute gestartet;int ladeArt=0,ladung=ersatz?2:HandelsMenge(ziel);HandelsErsatzware(ref ladeArt,ref ladung);handelsLeer=ladung==0;try{gestartet=Handelsstart(m.standort,ziel,ladeArt,ladung);}finally{karrenGeteilt=false;handelsLeer=false;}
       if(karrenWartet){karrenWarteAuf=wer;KarrenWeiter(dt);return;}
       // A blocked new shortcut must not strand the established circuit.
       if(gestartet==null&&!ersatz&&(m.standort==0&&ziel==4||m.standort==4&&ziel!=2||m.standort==2&&ziel>2)){karrenErsatz=new Vector2Int(m.standort,m.standort==4?2:1);return;}
       if(gestartet!=null&&ersatz&&m.standort==2)m.richtung=-1;
       karrenErsatz=new Vector2Int(-1,-1);
       if(gestartet!=null&&m.standort==2&&(ziel==3||ziel==4))m.vorortNaechst=ziel==3;
       if(gestartet!=null&&m.standort==0)m.direktVorortNaechst=ziel!=4;
       m.wartezeit=8;if(gestartet!=null)handelsOhneWare=0;else{HandelsHalt=m.standort+"→"+ziel+" Bestand "+m.bestand[m.standort*6]+"/"+BedarfReserviert(m.standort,0)+" Lager "+(m.standort!=4||VorortKraftArbeitet())+" Weg "+KarrenStufe+KarrenBericht+" Platz "+WagenFreierPunkt(m.letzterOrt)+"/"+WagenFreierPunkt(m.letzterWagen);HaendlerFehlstart();}geaendert=true;
     }
     return;
   }
   var r=m.routen[0];
   if(r.KarrenBergung>0){
     // A live ambush keeps advancing while recovery waits; do not credit both
     // combat resolution and recovery during the same simulation interval.
     int vorPhase=r.UeberfallPhase;GeleitTick(r,dt);
     if(vorPhase!=2&&r.UeberfallPhase!=2&&!r.Angehalten)Karrenphysik.Bergen(r,dt,m.zieher);
     geaendert=true;return;
   }
   if(!WagenWegSichern(r)||!WagenRollt(Handelsposition(r))){r.WegGesperrt=true;r.Tempo=0;geaendert=true;return;}
   HaendlerSperre(r,dt);
   if(r.WegGesperrt&&!r.Angehalten){
     r.UmwegWarte+=dt;int wer=100+r.HandelsNr;if(KarrenRechnetNoch(wer)){r.UmwegWarte=5;KarrenWeiter(dt);}else if(r.UmwegWarte>=5){r.UmwegWarte=0;karrenGeteilt=true;karrenWartet=false;try{WagenUmweg(r);}finally{karrenGeteilt=false;}if(karrenWartet){karrenWarteAuf=wer;r.UmwegWarte=5;KarrenWeiter(dt);}}
   }else r.UmwegWarte=0;
   int phaseVor=r.UeberfallPhase;
   GeleitTick(r,dt);
   // A resolved attack consumes this simulation step; it is not also travel time.
   if(phaseVor!=3&&r.UeberfallPhase==3)return;
   if(PannenSchritt(r,dt))return;
   if(KarrenWendet(r,dt))return;
   Vector2 position=Handelsposition(r),weiter=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+.004f));
   float dist=Vector2.Distance(position,weiter);
   float steigung=dist>.01f?Mathf.Clamp((g.Hoehe(weiter)-g.Hoehe(position))/dist,-.4f,.4f):0;
   Vector4 boden=WagenBoden!=null?WagenBoden(position):Vector4.zero;
   float hitze=WagenHitze!=null?Mathf.Max(0,WagenHitze(position)):0;
   float temperatur=WagenTemperatur!=null?WagenTemperatur(position):18;
   float lang=HandelswegLaenge(r),dProbe=1.2f/Mathf.Max(.1f,lang);
   Vector2 vorher=HandelspositionBei(r,Mathf.Max(0,r.Fortschritt-dProbe));
   Vector2 nachher=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+dProbe));
   Vector2 vorn=(weiter-position).normalized;if(vorn.sqrMagnitude<.01f)vorn=(nachher-vorher).normalized;
   Vector2 seit=new Vector2(vorn.y,-vorn.x);
   float quer=(g.Hoehe(position+seit*.78f)-g.Hoehe(position-seit*.78f))/1.56f;
   Vector2 a=position-vorher,c=nachher-position;
   float krumm=a.sqrMagnitude>.01f&&c.sqrMagnitude>.01f?Vector2.SignedAngle(a,c)*Mathf.Deg2Rad/Mathf.Max(.1f,(a.magnitude+c.magnitude)*.5f):0;
   float haft=Mathf.Clamp(.65f-.22f*boden.x-.28f*boden.y-.18f*boden.z-.45f*boden.w,.12f,.8f);
   if(Karrenphysik.Schritt(r,dt,quer,krumm,haft,m.zieher)){geaendert=true;return;}
   bool zughalt=ZugSchritt(r,dt,hitze);if(KarrenBegegnung(r,dt))zughalt=true;
   if(m.zugtier)Erschoepfung.Schritt(m.zieher,dt,0,0,0,0,temperatur,false,false);
   WagenSchritt(r,dt,boden,steigung,hitze,WegBefestigt(position)||WagenFestboden!=null&&WagenFestboden(position),m.zugtier?m.zugkraft:m.zieher,temperatur,m.zugtier?1250f:520f,zughalt);
   float laenge=HandelswegLaenge(r),von=r.Fortschritt;
   float strecke=Mathf.Min(2f,r.Tempo*dt);int schritte=Mathf.Max(1,Mathf.CeilToInt(strecke/.15f));
   Vector2 alt=position;float sicher=von;bool blockiert=false;
   for(int i=1;i<=schritte;i++){
     float ziel=Mathf.Min(1,von+strecke*i/(schritte*laenge));
     Vector2 q=HandelspositionBei(r,ziel),hinten=HandelspositionBei(r,Mathf.Max(0,ziel-1.35f/laenge));
     if(!WagenRollt(q)||!WagenRollt(hinten)||!WagenRollt(alt,q)||m.zugtier&&!ZugWegFrei(r,sicher,ziel)){blockiert=true;KarrenHaltGrund="Sperre "+(!WagenRollt(q)?"vorn "+q.ToString("F2"):!WagenRollt(hinten)?"Achse "+hinten.ToString("F2"):!WagenRollt(alt,q)?"Schritt":"Zugtier")+(WagenTiefe!=null?" Wasser "+WagenTiefe(q).ToString("F0")+"/"+WagenTiefe(hinten).ToString("F0"):"");break;}
     sicher=ziel;alt=q;
   }
   r.Fortschritt=sicher;r.WegGesperrt=blockiert;if(blockiert)r.Tempo=0;geaendert=true;
   if(r.Fortschritt>=1)Handelsankunft(r);
 }
 // Boden: x Schnee, y Bodenfeuchte, z Oberflächenwasser, w Eis.
 public static void WagenSchritt(Handelsroute r,float dt,Vector4 boden,float steigung,float hitze,bool befestigt=false,Erschoepfung.Zustand zieher=null,float temperatur=18,float zugkraft=520f,bool zughalt=false){
   if(r==null||dt<=0)return;
   r.Feuerschaden=Mathf.Max(0,r.Feuerschaden+(hitze>.3f?(hitze-.3f)*dt:-.05f*dt));
   while(r.Feuerschaden>=8&&r.Menge>0){r.Menge--;r.Feuerschaden-=8;}
   if(r.Menge==0)r.Feuerschaden=0;
   bool gefahr=r.Angehalten&&r.UeberfallPhase==2;
   float masse=280+35*Mathf.Max(0,r.Menge),last=masse/500f;
   if(zieher!=null){
     if(r.Angehalten||zughalt){Erschoepfung.Schritt(zieher,dt,gefahr?.8f:0,last,steigung,boden.y,temperatur,false,gefahr);r.Tempo=Karrenphysik.Bremsen(r.Tempo,dt,masse,steigung,Mathf.Clamp(.65f-.28f*boden.y-.45f*boden.w,.12f,.8f));return;}
     r.RastSperre=Mathf.Max(0,r.RastSperre-dt);
     if(r.RastZeit<=0&&r.RastSperre<=0&&Erschoepfung.PauseEmpfohlen(zieher)){r.RastZeit=15;r.RastSperre=120;}
     if(r.RastZeit>0){r.RastZeit=Mathf.Max(0,r.RastZeit-dt);Erschoepfung.Schritt(zieher,dt,0,last,steigung,boden.y,temperatur,false,false);r.Tempo=Karrenphysik.Bremsen(r.Tempo,dt,masse,steigung,Mathf.Clamp(.65f-.28f*boden.y-.45f*boden.w,.12f,.8f));return;}
     float aktiv=r.Festgefahren?1.1f:r.Tempo>.05f?Mathf.Lerp(.7f,1.1f,Mathf.Clamp01(last)):0;
     Erschoepfung.Schritt(zieher,dt,aktiv,last,steigung,boden.y,temperatur,false,false);
   }
   if(r.Angehalten||zughalt){r.Tempo=Karrenphysik.Bremsen(r.Tempo,dt,masse,steigung,Mathf.Clamp(.65f-.28f*boden.y-.45f*boden.w,.12f,.8f));return;}
   // Druckmodell: zwei Aufstandsflächen à 0,14 × 0,10 m; lockerer nasser Boden gibt unter Achslast nach.
   float achsdruck=(masse*9.81f)/(.14f*.10f*2);
   float weich=befestigt?0:Mathf.Clamp01((boden.y*.7f+boden.z*.7f)*Mathf.Clamp(achsdruck/122625f,.6f,2.2f));
   float schnee=Mathf.Clamp01(boden.x);
   float haft=Mathf.Clamp(1-.55f*weich-.32f*schnee-.5f*Mathf.Clamp01(boden.w)-(befestigt?.12f*Mathf.Clamp01(boden.z):0),.15f,1);
   float roll=masse*9.81f*(.035f+.23f*weich+.12f*schnee);
   float helfer=r.Hilfe>0?(r.Bergung?2400:420):0;
   float haftwert=.24f*haft+(helfer>0?.6f:0);
   float norm=1f/Mathf.Sqrt(1+steigung*steigung);
   float griff=haftwert*masse*9.81f*norm;
   float zug=Mathf.Min(zugkraft*(zieher!=null?Erschoepfung.Tempo(zieher,false):1)+helfer,griff);
   // Rolling resistance opposes motion even when it exceeds available pull.
   float netto=zug-roll;
   float hang=masse*9.81f*steigung*norm;
   float kraft=Mathf.Max(0,netto), bremse=Mathf.Max(0,-netto);
   Vector2 ziel=netto>0?new Vector2(2.2f,0):Vector2.zero;
   var geschwindigkeit=Traktion.Schritt(new Vector2(r.Tempo,0),ziel,dt,280,35*Mathf.Max(0,r.Menge),haftwert,steigung,netto>0?kraft:bremse,bremse,Vector2.right);
   r.Tempo=Mathf.Clamp(geschwindigkeit.x,0,2.2f);
   if(r.Tempo<.05f&&zug-roll-hang<=0){
     r.Festzeit+=dt;if(r.Festzeit>=3){
       r.Festgefahren=true;float erholt=Mathf.Min(zugkraft+helfer,griff);
       r.PannenGrund=weich>.12f&&zieher!=null&&Erschoepfung.Tempo(zieher,false)<.95f&&erholt>roll+hang?3:
          weich>.12f?1:hang>0?2:4;
     }
   }else {r.Festzeit=0;r.Festgefahren=false;r.PannenGrund=0;}
   // Am Hang hilft kein Warten: der Händler legt sich nach kurzem Verschnaufen selbst ins Geschirr. Schlamm braucht länger.
   if(r.Festgefahren&&r.Festzeit>=(r.PannenGrund==2?9:60)&&r.Hilfe<=0){r.Hilfe=15;r.Bergung=true;} // Händler zieht wiederholt selbst an.
   r.Hilfe=Mathf.Max(0,r.Hilfe-dt);if(r.Hilfe<=0)r.Bergung=false;r.Radweg+=r.Tempo*dt;
 }
 public bool WagenAnschieben(){
   if(!g.Bruch||Markt.routen.Count==0)return false;
   var r=Markt.routen[0];if(!r.Festgefahren||r.Angehalten||(p.ort-Handelsposition(r)).sqrMagnitude>16)return false;
   r.Hilfe=8;r.Bergung=false;BedarfHilfe(r);geaendert=true;return true;
 }
 public bool Handelsankunft(Handelsroute r){
   if(r==null||!Markt.routen.Contains(r)||!MarktOrt(r.Ziel)||r.Ziel==4&&!VorortKraftArbeitet()||r.Art<0||r.Art>=6||r.Menge<0||r.Angehalten||r.Festgefahren||r.Fortschritt<1||float.IsNaN(r.Fortschritt))return false;
   int gesamt=r.Menge;
   if(r.AgrarFracht>0){if(!AgrarAnkunft(r))return false;}
   else{int i=r.Ziel*6+r.Art,bedarf=BedarfNimmt(r),lager=gesamt-bedarf;if(Markt.bestand[i]>9999-lager)return false;Markt.bestand[i]+=lager;r.Menge=0;BedarfLieferung(r,bedarf);BedarfAnkunft(r);}
   if(!GeleitAngekommen(r)&&r.GeleitStatus==1&&r.Umkehr==0&&r.UeberfallPhase!=2&&gesamt>0&&p.hp>0&&Mathf.Min((p.ort-MarktPosition(r.Ziel)).sqrMagnitude,(p.ort-Handelsposition(r)).sqrMagnitude)<=144){bool bezahlt=r.AgrarFracht>0?Wirtschaft?.buch!=null&&Wirtschaft.buch.SpielAuszahlung(BedarfAuftraggeberId(),25,ref Markt.muenzen):Markt.muenzen<=int.MaxValue-25;if(bezahlt){if(r.AgrarFracht==0)Markt.muenzen+=25;r.GeleitStatus=3;AuftragEP();Anstoss("geleit",p.ort,text:"Geleit erfüllt · 25 Münzen");}}
   Markt.verletzung=r.HaendlerSchaden;
   if(r.Ziel==4&&r.Start>=0&&r.Start<3)Markt.vorortHeim=r.Start+1;
   Markt.letzterOrt=Handelsposition(r);Markt.ortGesetzt=true;
   Markt.letzterWagen=HandelspositionBei(r,Mathf.Max(0,1-1.35f/HandelswegLaenge(r)));Markt.wagenGesetzt=true;
   PostAusladen(r);Markt.routen.Remove(r);Markt.standort=r.Ziel;Markt.wartezeit=8;geaendert=true;return true;
 }
}
}
