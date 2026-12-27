using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// This is an inspection/export view over the one existing economy, not a second market.
[Serializable] public sealed class HandelsnetzOrt {
 public string id,name,art;
 public double x,z,hoehe;
 public int zelleX,zelleZ,marktIndex=-1,siedlungId=-1,stufe;
 // The world core cannot yet establish all historic waters or flood safety.
 public bool wasserBekannt,hochwasserGeprueft;
}
[Serializable] public sealed class HandelsnetzPunkt {
 public float x,z; public int zelleX,zelleZ;
 public Vector2 P=>new Vector2(x,z);
 public HandelsnetzPunkt(Vector2 p){x=p.x;z=p.y;var k=WeltZelle.Aus(x,z);zelleX=k.X;zelleZ=k.Z;}
}
[Serializable] public sealed class HandelsnetzWeg {
 public string id,start,ziel;
 public float meter,gelaendeMeter,maxSteigung;
 public bool aktiv,befahrbarJetzt,imHandelsbetrieb;
 public List<HandelsnetzPunkt> punkte=new List<HandelsnetzPunkt>();
}
[Serializable] public sealed class HandelsnetzVorschlag {
 public string id,weg; public Vector2 ort; public double hoehe; public float hang;
 public bool wasserBekannt,hochwasserGeprueft,bauplatzGeprueft;
}
[Serializable] public sealed class HandelsnetzDaten {
 public string version="handel.netz.1";
 public List<HandelsnetzOrt> orte=new List<HandelsnetzOrt>();
 public List<HandelsnetzWeg> wege=new List<HandelsnetzWeg>();
 public List<HandelsnetzVorschlag> vorschlaege=new List<HandelsnetzVorschlag>();
}
// Elevation delegates to the existing terrain. Water remains explicitly unknown
// until the shared water adapter can represent all the actual existing waters.
public sealed class HandelsweltBestand:IWeltBestand {
 readonly Gebiet g;
 public HandelsweltBestand(Gebiet gebiet){g=gebiet??throw new ArgumentNullException(nameof(gebiet));}
 public double Hoehe(double x,double z)=>g.Hoehe(new Vector2((float)x,(float)z));
 public bool Wasser(double x,double z,out double stand){stand=0;return false;}
 public bool Biotop(double x,double z,out WeltBestandBiotop wert){wert=default;return false;}
}
public partial class Fahrt {
 Weltmodell handelswelt;
 public Weltmodell Handelswelt=>g!=null&&g.weltmodell!=null?g.weltmodell:handelswelt??(handelswelt=new Weltmodell(new HandelsweltBestand(g),s.weltsaat));
 public static string HandelsmarktId(int ort)=>"bestand.glockenbruch.markt."+ort;
 public static string HandelswegId(int start,int ziel)=>"bestand.glockenbruch.weg."+Math.Min(start,ziel)+"."+Math.Max(start,ziel);
 public string HandelsmarktknotenId(int ort)=>ort==4&&Markt.aussenmarkt!=null?Markt.aussenmarkt.id:ort==3&&Markt.siedlungsmarkt!=null?"bestand.siedlung."+g.id+"."+Markt.siedlungsmarkt.siedlungId:HandelsmarktId(ort);
 static List<HandelsnetzPunkt> NetzPunkte(List<Vector2> punkte){
   var liste=new List<HandelsnetzPunkt>();foreach(var p in punkte)liste.Add(new HandelsnetzPunkt(p));return liste;
 }
 HandelsnetzOrt NetzOrt(string id,string name,string art,Vector2 punkt,int markt,int siedlung,int stufe){
   var ort=Handelswelt.Ort(punkt.x,punkt.y);var z=WeltZelle.Aus(punkt.x,punkt.y);
   return new HandelsnetzOrt{id=id,name=name,art=art,x=punkt.x,z=punkt.y,hoehe=ort.Hoehe,
     zelleX=z.X,zelleZ=z.Z,marktIndex=markt,siedlungId=siedlung,stufe=stufe,
     wasserBekannt=false,hochwasserGeprueft=false};
 }
 // Uses the same pathfinder, radius, gates, settlements and water callback as departure.
 Handelsroute NetzPlan(int start,int ziel){
   if(KarrenKoerper==null)return NetzPlanen(start,ziel);
   KarrenRaumPruefen();var ort=MarktPosition(ziel);int stand=karrenStand*31+Mathf.RoundToInt(ort.x*10)+Mathf.RoundToInt(ort.y*10)*7;
   if(karrenNetz.TryGetValue(start*8+ziel,out var alt)&&alt.stand==stand){var r=new Handelsroute{Start=start,Ziel=ziel,Weg=new List<Vector2>(alt.weg)};KarrenAnfang(r);r.Wende=0;return r;}
   karrenNetzplan=true;Handelsroute neu;try{neu=NetzPlanen(start,ziel);}finally{karrenNetzplan=false;}
   if(neu!=null)karrenNetz[start*8+ziel]=(stand,new List<Vector2>(neu.Weg));return neu;
 }
 Handelsroute NetzPlanen(int start,int ziel){
   if(start==3||ziel==3){
     Vector2 anfang=KarrenPlatz(MarktPosition(start),MarktPosition(ziel)),ende=KarrenPlatz(MarktPosition(ziel),anfang);
     Vector2 hinten=KarrenHinten(anfang,ende-anfang);var neu=new Handelsroute{Start=start,Ziel=ziel};
     return BaueSiedlungsweg(neu,hinten,anfang,ende)?neu:null;
   }
   int mitte=(start==0||ziel==0)?15:9;
   Vector2 a=KarrenPlatz(g.zones[start].P,g.zones[mitte].P),b=WagenNahe(g.zones[mitte].P,a),c=KarrenPlatz(g.zones[ziel].P,b);
   Vector2 richtung=(b-a).normalized;var r=new Handelsroute{Start=start,Ziel=ziel};
   return BaueWagenweg(r,KarrenHinten(a,richtung),a,b,c)?r:null;
 }
 bool NetzVorort(Handelsroute r){
   if(KarrenKoerper==null)return BaueVorortweg(r);KarrenRaumPruefen();int k=r.Start*8+r.Ziel;
   if(karrenNetz.TryGetValue(k,out var alt)&&alt.stand==karrenStand){r.Weg=new List<Vector2>(alt.weg);return true;}
   karrenNetzplan=true;bool gut;try{gut=BaueVorortweg(r);}finally{karrenNetzplan=false;}if(gut)karrenNetz[k]=(karrenStand,new List<Vector2>(r.Weg));return gut;
 }
 bool NetzWegFrei(Handelsroute r){
   if(r==null||r.Weg==null||r.Weg.Count<2||r.WegGesperrt)return false;
   for(int i=1;i<r.Weg.Count;i++){
     // WagenDirekt samples the full segment at 0.15 m, including endpoints;
     // repeating a coarser 0.5 m pass adds no coverage.
     if(!WagenDirekt(r.Weg[i-1],r.Weg[i]))return false;
   }
   return true;
 }
 public string HandelsnetzJson()=>JsonUtility.ToJson(HandelsnetzErstellen(),true);
 public HandelsnetzDaten HandelsnetzErstellen(){
   var netz=new HandelsnetzDaten();if(g==null||!g.Bruch)return netz;
   for(int i=0;i<3&&i<g.zones.Length;i++)netz.orte.Add(NetzOrt(HandelsmarktId(i),g.zones[i].name,"Bestandsmarkt",g.zones[i].P,i,-1,0));
   if(s.siedlungen!=null)foreach(var d in s.siedlungen)if(d!=null&&d.gebiet==g.id)
     netz.orte.Add(NetzOrt("bestand.siedlung."+d.gebiet+"."+d.id,d.name,Siedlungen.StufeName(d.stufe),d.P,Markt.siedlungsmarkt!=null&&Markt.siedlungsmarkt.siedlungId==d.id?3:-1,d.id,d.stufe));
   if(Markt.aussenmarkt!=null){var a=Markt.aussenmarkt;netz.orte.Add(NetzOrt(a.id,a.name,a.freigegeben?"Vorort":"Außenort · ungeprüft",a.P,a.freigegeben?4:-1,-1,0));}
   for(int i=0;i<(Markt.siedlungsmarkt!=null?3:2);i++){
     Handelsroute r=Markt.routen.Count==1&&((Markt.routen[0].Start==i&&Markt.routen[0].Ziel==i+1)||(Markt.routen[0].Start==i+1&&Markt.routen[0].Ziel==i))?Markt.routen[0]:NetzPlan(i,i+1);
     if(r==null||r.Weg==null||r.Weg.Count<2)continue;
     bool aktiv=Markt.routen.Count==1&&ReferenceEquals(r,Markt.routen[0]);
     var weg=new HandelsnetzWeg{id=HandelswegId(r.Start,r.Ziel),start=HandelsmarktknotenId(r.Start),ziel=HandelsmarktknotenId(r.Ziel),
       meter=HandelswegLaenge(r),aktiv=aktiv,imHandelsbetrieb=true,befahrbarJetzt=NetzWegFrei(r),punkte=NetzPunkte(r.Weg)};
     for(int j=1;j<weg.punkte.Count;j++){
       var a=weg.punkte[j-1].P;var b=weg.punkte[j].P;float dist=Vector2.Distance(a,b);
       int samples=Mathf.Max(1,Mathf.CeilToInt(dist));float flach=dist/samples,alt=g.Hoehe(a);
       for(int t=1;t<=samples;t++){
         float hoehe=g.Hoehe(Vector2.Lerp(a,b,(float)t/samples)),hoch=Mathf.Abs(hoehe-alt);
         weg.gelaendeMeter+=Mathf.Sqrt(flach*flach+hoch*hoch);
         if(flach>.01f)weg.maxSteigung=Mathf.Max(weg.maxSteigung,hoch/flach);alt=hoehe;
       }
     }
     netz.wege.Add(weg);
     // Suggestions are beside existing traversable road, not established villages.
     for(int j=1;j<weg.punkte.Count&&netz.vorschlaege.Count<12;j++){
       var a=weg.punkte[j-1].P;var b=weg.punkte[j].P;var d=b-a;if(d.magnitude<5)continue;
       var q=(a+b)*.5f+new Vector2(-d.y,d.x).normalized*5;
       if(!g.Frei(q,2.8f,Offen)||!g.Direkt(q,(a+b)*.5f,.4f,Offen))continue;
       bool nahe=false;foreach(var v in netz.vorschlaege)if(Vector2.Distance(v.ort,q)<15){nahe=true;break;}if(nahe)continue;
       float h=g.Hoehe(q),hang=0;var achsen=new[]{Vector2.right,Vector2.up,-Vector2.right,-Vector2.up};
       foreach(var achse in achsen)hang=Mathf.Max(hang,Mathf.Abs(g.Hoehe(q+achse*2)-h)/2);
       if(hang>.25f)continue;
       netz.vorschlaege.Add(new HandelsnetzVorschlag{id="vorschlag.glockenbruch."+Mathf.RoundToInt(q.x*100)+"."+Mathf.RoundToInt(q.y*100),
         weg=weg.id,ort=q,hoehe=h,hang=hang,wasserBekannt=false,hochwasserGeprueft=false,bauplatzGeprueft=false});
     }
   }
   if(MarktOrt(4))for(int markt=0;markt<3;markt++){
     Handelsroute aktivRoute=Markt.routen.Count==1?Markt.routen[0]:null;
     // The existing inner network connects markets 1/2 via 0 to the Vorort.
     // Export their additional direct leg when an actual trader uses it;
     // avoid a multi-second unused path search on every network refresh.
     if(markt!=0&&(aktivRoute==null||!((aktivRoute.Start==markt&&aktivRoute.Ziel==4)||(aktivRoute.Start==4&&aktivRoute.Ziel==markt))))continue;
     Handelsroute r=aktivRoute!=null&&((aktivRoute.Start==4&&aktivRoute.Ziel==markt)||(aktivRoute.Ziel==4&&aktivRoute.Start==markt))?aktivRoute:new Handelsroute{Start=markt,Ziel=4};
     bool aktiv=Markt.routen.Count==1&&ReferenceEquals(r,Markt.routen[0]);
     if((aktiv||NetzVorort(r))&&r.Weg!=null){
       var weg=new HandelsnetzWeg{id=HandelswegId(markt,4),start=HandelsmarktknotenId(r.Start),ziel=HandelsmarktknotenId(r.Ziel),
         meter=HandelswegLaenge(r),aktiv=aktiv,imHandelsbetrieb=true,befahrbarJetzt=NetzWegFrei(r),punkte=NetzPunkte(r.Weg)};
       for(int j=1;j<weg.punkte.Count;j++){
         var a=weg.punkte[j-1].P;var z=weg.punkte[j].P;float dist=Vector2.Distance(a,z);int n=Mathf.Max(1,Mathf.CeilToInt(dist));float flach=dist/n,alt=g.Hoehe(a);
         for(int t=1;t<=n;t++){float h=g.Hoehe(Vector2.Lerp(a,z,(float)t/n)),hoch=Mathf.Abs(h-alt);weg.gelaendeMeter+=Mathf.Sqrt(flach*flach+hoch*hoch);if(flach>.01f)weg.maxSteigung=Mathf.Max(weg.maxSteigung,hoch/flach);alt=h;}
       }
       netz.wege.Add(weg);
     }
   }
   // Existing player-founded settlements can have an assessed physical connection.
   // It is not treated as an operating market or a new economy.
   if(s.siedlungen!=null)foreach(var d in s.siedlungen){
     if(d==null||d.gebiet!=g.id||Markt.siedlungsmarkt!=null&&Markt.siedlungsmarkt.siedlungId==d.id)continue;
     int bester=-1;float laenge=float.PositiveInfinity;Handelsroute best=null;
     for(int i=0;i<3&&i<g.zones.Length;i++){
       Vector2 a=WagenNahe(d.P,g.zones[i].P),b=WagenNahe(g.zones[i].P,a);
       if(!WagenFreierPunkt(a)||!WagenFreierPunkt(b))continue;
       var punkte=new List<Vector2>();if(!g.suche.FindeBreit(a,b,Offen,.85f,punkte,WagenFreierPunkt)||punkte.Count<2)continue;
       var probeWeg=new Handelsroute{Start=i,Ziel=i,Weg=punkte};float l=HandelswegLaenge(probeWeg);
       if(l<laenge){laenge=l;bester=i;best=probeWeg;}
     }
     if(best==null)continue;
     var anschluss=new HandelsnetzWeg{id="anschluss.siedlung."+d.gebiet+"."+d.id+".markt."+bester,
       start="bestand.siedlung."+d.gebiet+"."+d.id,ziel=HandelsmarktId(bester),meter=laenge,
       befahrbarJetzt=NetzWegFrei(best),imHandelsbetrieb=false,punkte=NetzPunkte(best.Weg)};
     for(int j=1;j<anschluss.punkte.Count;j++){
       var a=anschluss.punkte[j-1].P;var b=anschluss.punkte[j].P;float dist=Vector2.Distance(a,b);
       int samples=Mathf.Max(1,Mathf.CeilToInt(dist));float flach=dist/samples,alt=g.Hoehe(a);
       for(int t=1;t<=samples;t++){float h=g.Hoehe(Vector2.Lerp(a,b,(float)t/samples)),hoch=Mathf.Abs(h-alt);
         anschluss.gelaendeMeter+=Mathf.Sqrt(flach*flach+hoch*hoch);
         if(flach>.01f)anschluss.maxSteigung=Mathf.Max(anschluss.maxSteigung,hoch/flach);alt=h;}
     }
     netz.wege.Add(anschluss);
   }
   return netz;
 }
 // Read-only local check for a proposed connection. No route or stock is created.
 public bool WagenAnschlussPruefen(int markt,Vector2 ziel,out List<Vector2> weg){
   weg=new List<Vector2>();if(!MarktOrt(markt))return false;
   Vector2 start=WagenNahe(MarktPosition(markt),ziel),ende=WagenNahe(ziel,start);
   return WagenFreierPunkt(start)&&WagenFreierPunkt(ende)&&Vector2.Distance(ende,ziel)<=5.5f&&
     g.suche.FindeBreit(start,ende,Offen,.85f,weg,WagenFreierPunkt)&&weg.Count>=2&&weg.Count<=2048;
 }
 // Camera distance only selects presentation; HandelTick owns the sole simulation.
 public bool HandelsreiseNah(Handelsroute r,Vector2 kamera)=>r!=null&&(Handelsposition(r)-kamera).sqrMagnitude<40*40;
}
}
