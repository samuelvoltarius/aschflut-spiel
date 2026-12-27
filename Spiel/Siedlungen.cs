using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Eigene Siedlungen sind eine profilgebundene Schicht ueber der Basiskarte.
// Gruendung, Bau und Ausbau pruefen Anschluss, Abstand und Erreichbarkeit,
// bevor Splitter abgezogen werden. Die Kartendateien bleiben unveraendert.
// Schnittstelle fuer Folgesysteme (C15 Handel, D16 Bewohner): FuerGebiet,
// AnzahlBauten, Siedlungsradius und Bezeichnung lesen; Gruende, Baue und
// Ausbauen sind die einzigen schreibenden Wege und buchen atomar ab.
[Serializable] public sealed class Siedlungsbau {
 public int id,art,stufe=1,lager;
 public float x,z;
 public Vector2 P=>new Vector2(x,z);
}
[Serializable] public sealed class Siedlungsplatz { public float x,z; public Vector2 P=>new Vector2(x,z); }
[Serializable] public sealed class Siedlung {
 public int id,gebiet,stufe=1;
 public string name;
 public float x,z;
 public List<Siedlungsbau> bauten=new List<Siedlungsbau>();
 public List<Siedlungsplatz> plaetze;
 public Vector2 P=>new Vector2(x,z);
}
public static class Siedlungen {
 public const float GrundRadius=2.8f;
 public const int GruendungKosten=15,BauAnzahl=8;
 public static readonly string[] BauNamen={"Wohnhaus","Brunnen","Speicher","Werkstatt","Markt","Tor","Schankstube","Wohnhaus groß"};
 public static readonly int[] BauStufe={1,1,1,2,2,3,2,2};
 public static readonly int[] BauKosten={10,12,14,18,22,26,20,20};
 public static readonly float[] BauRadien={1.25f,.85f,1.35f,1.45f,1.55f,1.40f,3.10f,4.50f};
 public static readonly int[] AusbauKosten={0,30,60,0};
 public static readonly int[] AusbauBauten={0,3,6,0};
 public static readonly string[] Stufen={"","Weiler","Dorf","Stadt"};
 static bool Zahl(float v)=>!float.IsInfinity(v)&&!float.IsNaN(v);
 public static float BauRadius(int art)=>art>=0&&art<BauRadien.Length?BauRadien[art]:1.2f;
 public static int MaxBauten(int stufe)=>stufe<=1?4:stufe==2?7:10;
 public static string StufeName(int stufe)=>stufe>=1&&stufe<Stufen.Length?Stufen[stufe]:"Siedlung";
 public static bool IstWohnung(int art)=>art==0||art==7;
 public static int Wohnbetten(Siedlung s)=>AnzahlBauten(s,0)+AnzahlBauten(s,7);
 public static Vector2 Bett(Siedlungsbau b)=>b==null?default:b.art==7?b.P+new Vector2(-.76f,-1.07f):b.P;
 public static string BauName(int art)=>art>=0&&art<BauNamen.Length?BauNamen[art]:"Bauwerk";
 static int Stufe(Siedlung s)=>s==null?1:Clamp(s.stufe,1,3);
 public static float Siedlungsradius(Siedlung s)=>Stufe(s)==1?4.2f:Stufe(s)==2?18.2f:24.2f;
 public static int Anzahl(Siedlung s)=>s==null||s.bauten==null?0:s.bauten.Count;
 public static int AnzahlBauten(Siedlung s,int art){
   int n=0;if(s==null||s.bauten==null)return 0;
   foreach(var b in s.bauten)if(b!=null&&b.art==art)n++;return n;
 }
 public static string Bezeichnung(Siedlung s)=>s==null?"Siedlung":StufeName(s.stufe)+" "+s.name;
 public static Siedlung FuerGebiet(Chronik s,int gebiet){
   if(s==null||s.siedlungen==null)return null;
   foreach(var q in s.siedlungen)if(q!=null&&q.gebiet==gebiet)return q;
   return null;
 }
 static Siedlung FuerGebietId(Chronik s,int gebiet,int id){
   if(s==null||s.siedlungen==null)return null;
   foreach(var q in s.siedlungen)if(q!=null&&q.gebiet==gebiet&&q.id==id)return q;
   return null;
 }
 public static bool KannBauen(Siedlung s,int art){
   if(s==null||art<0||art>=BauAnzahl)return false;
   return s.stufe>=BauStufe[art]&&Anzahl(s)<MaxBauten(s.stufe)&&(art!=6||AnzahlBauten(s,6)==0);
 }
 public static bool KannAusbauen(Siedlung s,int splitter){
   if(s==null||s.stufe<1||s.stufe>=3)return false;
   if(Anzahl(s)<AusbauBauten[s.stufe])return false;
   return splitter>=AusbauKosten[s.stufe];
 }
 public static string AusbauHinweis(Siedlung s){
   if(s==null||s.stufe>=3)return "Vollausbau erreicht.";
   int n=Anzahl(s),bedarf=AusbauBauten[s.stufe];
   return "mindestens "+bedarf+" Gebäude ("+n+"/"+bedarf+")";
 }
 static List<Siedlungsbau> AlleBauten(Chronik s,int gebiet){
   var liste=new List<Siedlungsbau>();
   if(s==null||s.siedlungen==null)return liste;
   foreach(var sied in s.siedlungen){
     if(sied==null||sied.gebiet!=gebiet||sied.bauten==null)continue;
     foreach(var b in sied.bauten)if(b!=null)liste.Add(b);
   }
   return liste;
 }
 // Baut die profilgebundenen Hindernisse in das geladene Gebiet ein, ohne die Basiskarte zu aendern.
 public static void Anwenden(Fahrt f){
   if(f==null||f.g==null||f.s==null)return;
   f.g.SetzeSiedlungsbauten(AlleBauten(f.s,f.g.id));
   // Existing profiles may already contain a built market from before trade integration.
   if(f.g.Bruch&&f.s.siedlungen!=null)foreach(var d in f.s.siedlungen)
     if(d!=null&&d.gebiet==f.g.id&&AnzahlBauten(d,4)>0){f.SiedlungsmarktEinrichten(d.id);break;}
 }
 public static void Pruefe(List<Siedlung> liste){
   if(liste==null)return;
   var ids=new HashSet<int>();var gebiete=new HashSet<int>();
   foreach(var s in liste){
     if(s==null)throw new InvalidDataException("Siedlung fehlt");
     if(s.id<=0||!ids.Add(s.id))throw new InvalidDataException("Siedlungsnummer");
     if(s.gebiet<0||s.gebiet>2||!gebiete.Add(s.gebiet))throw new InvalidDataException("Siedlungsgebiet");
     if(s.stufe<1||s.stufe>3)throw new InvalidDataException("Siedlungsstufe");
     if(string.IsNullOrEmpty(s.name))throw new InvalidDataException("Siedlungsname");
     if(!Zahl(s.x)||!Zahl(s.z)||Abs(s.x)>2000f||Abs(s.z)>2000f)throw new InvalidDataException("Siedlungsort");
     if(s.plaetze!=null&&s.plaetze.Count>0){
       if(s.plaetze.Count!=3)throw new InvalidDataException("Bauplätze");
       foreach(var platz in s.plaetze)if(platz==null||!Zahl(platz.x)||!Zahl(platz.z)||Vector2.Distance(platz.P,s.P)>Siedlungsradius(s)+.01f)throw new InvalidDataException("Bauplatz");
     }
     if(s.bauten==null)continue;
     if(s.bauten.Count>MaxBauten(s.stufe))throw new InvalidDataException("Siedlungsgebäude");
     var bIds=new HashSet<int>();
     foreach(var b in s.bauten){
       if(b==null)throw new InvalidDataException("Gebäude fehlt");
       if(b.id<=0||!bIds.Add(b.id))throw new InvalidDataException("Gebäudenummer");
       if(b.art<0||b.art>=BauAnzahl)throw new InvalidDataException("Bauart");
       if(b.lager<0||b.lager>9999||(b.art!=2&&b.lager!=0))throw new InvalidDataException("Gebäudelager");
       if(b.stufe<1||s.stufe<BauStufe[b.art])throw new InvalidDataException("BauStufe");
       if(!Zahl(b.x)||!Zahl(b.z)||Abs(b.x)>2000f||Abs(b.z)>2000f)throw new InvalidDataException("Bauort");
       if(Vector2.Distance(b.P,s.P)>Siedlungsradius(s)+.5f)throw new InvalidDataException("Baufläche");
     }
   }
 }
 static bool Eben(Gebiet g,Vector2 p,float r,float grenze){
   float min=g.Hoehe(p),max=min;
   for(int i=0;i<8;i++){
     float a=i*PI/4f;
     float h=g.Hoehe(p+new Vector2(Cos(a),Sin(a))*r);
     if(h<min)min=h;if(h>max)max=h;
   }
   return max-min<=grenze;
 }
 static bool Erreichbar(Fahrt f,Vector2 ziel,bool offen){
   var g=f.g;var z=g.Nahe(ziel,.37f,offen,g.altar.P);
   if((z-ziel).magnitude>.75f)return false;
   var weg=new List<Vector2>();
   if(!g.suche.Finde(g.altar.P,z,offen,weg)||weg.Count==0)return false;
   return (weg[weg.Count-1]-z).magnitude<.6f;
 }
 static bool Umgehbar(Gebiet g,Vector2 pos,float r){
   // Local breadth-first search with the actual wider radius, rather than
   // rejecting a narrow-agent path when a wider alternative exists.
   const float raster=.5f,koerper=.8f;float ausdehnung=r+3f;
   int n=CeilToInt(ausdehnung/raster),seite=2*n+1;
   var ring=new List<Vector2>();
   for(int i=0;i<16;i++){
     float a=i*PI/8f;Vector2 q=pos+new Vector2(Cos(a),Sin(a))*(r+1.05f);
     if(g.Frei(q,koerper,true))ring.Add(q);
   }
   if(ring.Count<2)return false;
   int bi=0,bj=1;float best=-1;
   for(int i=0;i<ring.Count;i++)for(int j=i+1;j<ring.Count;j++){
     float d=(ring[i]-ring[j]).sqrMagnitude;if(d>best){best=d;bi=i;bj=j;}
   }
   var offen=new Queue<int>();var besucht=new bool[seite*seite];
   Vector2 Punkt(int i)=>pos+new Vector2(i%seite-n,i/seite-n)*raster;
   for(int j=0;j<seite;j++)for(int i=0;i<seite;i++){
     int nr=j*seite+i;Vector2 q=Punkt(nr);
     if((q-ring[bi]).sqrMagnitude>.8f*.8f||!g.Frei(q,koerper,true)||!g.Direkt(ring[bi],q,koerper,true))continue;
     besucht[nr]=true;offen.Enqueue(nr);
   }
   while(offen.Count>0){
     int nr=offen.Dequeue();Vector2 q=Punkt(nr);
     if((q-ring[bj]).sqrMagnitude<.8f*.8f&&g.Direkt(q,ring[bj],koerper,true))return true;
     int x=nr%seite,z=nr/seite;
     for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++){
       if(dx==0&&dz==0)continue;int xx=x+dx,zz=z+dz;
       if(xx<0||zz<0||xx>=seite||zz>=seite)continue;
       int next=zz*seite+xx;if(besucht[next])continue;
       Vector2 v=Punkt(next);
       if(!g.Frei(v,koerper,true)){besucht[next]=true;continue;}
       if(!g.Direkt(q,v,koerper,true))continue;
       besucht[next]=true;offen.Enqueue(next);
     }
   }
   return false;
 }
 // Distance field saturates at 2 m. Cover a larger footprint with overlapping
 // small clearance discs instead of querying an impossible radius from the field.
 static bool FlaecheFrei(Gebiet g,Vector2 mitte,float radius,bool offen){
   const float raster=.45f,probe=.34f;
   int n=CeilToInt((radius+.23f)/raster);
   for(int x=-n;x<=n;x++)for(int z=-n;z<=n;z++){
     Vector2 d=new Vector2(x*raster,z*raster);
     if(d.sqrMagnitude>(radius+.23f)*(radius+.23f))continue;
     if(!g.Frei(mitte+d,probe,offen))return false;
   }
   return true;
 }
 public static bool PruefeGruendung(Fahrt f,Vector2 p,out string grund)=>PruefeGrund(f,p,out grund);
 static bool PruefeGrund(Fahrt f,Vector2 p,out string grund,bool planPruefen=true){
   grund=null;
   if(f==null||f.g==null||f.s==null||f.k==null){grund="Keine Welt geladen.";return false;}
   if(f.probe){grund="In der Kampfprobe nicht verfügbar.";return false;}
   if(f.p.hp<=0){grund="Nicht mit gefallener Heldin.";return false;}
   if(f.k.gefahr>0){grund="Erst den Kampf beenden.";return false;}
   if(f.s.gebiet!=f.g.id){grund="Nur im geladenen Gebiet.";return false;}
   if(FuerGebiet(f.s,f.g.id)!=null){grund="In diesem Gebiet steht bereits eine Siedlung.";return false;}
   if(!Zahl(p.x)||!Zahl(p.y)){grund="Ungültiger Ort.";return false;}
   var g=f.g;
   if(g.Tor(p,GrundRadius)){grund="Nicht im Torbereich gründen.";return false;}
   if(!FlaecheFrei(g,p,GrundRadius,true)){grund="Der Platz liegt nicht frei am Wegenetz oder ist zu eng.";return false;}
   if(!FlaecheFrei(g,p,GrundRadius,f.Offen)){grund="Der Platz ist derzeit nicht zugänglich.";return false;}
   if(!Eben(g,p,GrundRadius*.8f,.95f)){grund="Das Gelände ist zu uneben.";return false;}
   if(Vector2.Distance(p,g.altar.P)<GrundRadius+2.2f){grund="Zu nah am Altar.";return false;}
   foreach(var q in g.shrines)if(Vector2.Distance(p,q.P)<GrundRadius+1.35f){grund="Zu nah an einem Leuchten.";return false;}
   if(f.s.siedlungen!=null)foreach(var q in f.s.siedlungen){
     if(q==null||q.gebiet!=g.id)continue;
     if(Vector2.Distance(p,q.P)<Siedlungsradius(q)+GrundRadius+1.5f){grund="Zu nah an einer anderen Siedlung.";return false;}
   }
   if(f.s.splitter<GruendungKosten){grund="Zu wenig Splitter ("+GruendungKosten+" nötig).";return false;}
   if(!Erreichbar(f,p,f.Offen)){grund="Der Platz ist nicht erreichbar.";return false;}
   if(planPruefen&&!DreiBauplaetze(f,p,out _)){grund="Hier fehlen drei sichere Bauplätze.";return false;}
   return true;
 }
 public static bool HandelsplatzFrei(Fahrt f,Vector2 p,float radius){
   var sied=FuerGebiet(f.s,f.g.id);if(sied?.plaetze==null||sied.bauten==null||sied.stufe!=1||Anzahl(sied)>=3)return true;
   foreach(var q in sied.plaetze){
     if(q==null)continue;bool belegt=false;
     foreach(var b in sied.bauten)if(b!=null&&(b.P-q.P).sqrMagnitude<.04f)belegt=true;
     if(!belegt&&(p-q.P).sqrMagnitude<(radius+BauRadius(2)+.2f)*(radius+BauRadius(2)+.2f))return false;
   }
   return true;
 }
 public static bool WirtschaftPlatzFrei(Fahrt f,Vector2 p,float radius)=>HandelsplatzFrei(f,p,radius)&&HandelswegFrei(f,p,radius);
 static bool HandelswegFrei(Fahrt f,Vector2 p,float radius){
   var g=f.g;if(!g.Bruch||g.zones.Length<=15)return true;
   int[] kette={0,15,1,9,2};
   for(int i=0;i<kette.Length-1;i++){
     Vector2 a=g.zones[kette[i]].P,b=g.zones[kette[i+1]].P,d=b-a;
     float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude));
     if((p-(a+d*t)).sqrMagnitude<(radius+1.45f)*(radius+1.45f))return false;
   }
   if(f.s.markt?.routen!=null)foreach(var reise in f.s.markt.routen){
     if(reise?.Weg==null)continue;
     for(int i=1;i<reise.Weg.Count;i++){
       Vector2 a=reise.Weg[i-1],d=reise.Weg[i]-a;
       float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude));
       if((p-(a+d*t)).sqrMagnitude<(radius+1.45f)*(radius+1.45f))return false;
     }
   }
   return true;
 }
 // Temporarily plan three maximum-size initial buildings using the real placement checks.
 // No persistent currency, profile or map change survives the probe.
 static Dictionary<string,int> planDiagnose;
 static bool planProbe;
 static void Zaehl(string grund){if(planDiagnose==null)return;grund=grund??"unbekannt";planDiagnose.TryGetValue(grund,out int n);planDiagnose[grund]=n+1;}
 static bool DreiBauplaetze(Fahrt f,Vector2 mitte,out List<Siedlungsplatz> ergebnis,int erster=0,int anzahl=36){
   ergebnis=null;var alt=f.s.siedlungen;int splitter=f.s.splitter;
   var liste=alt==null?new List<Siedlung>():new List<Siedlung>(alt);
   var probe=new Siedlung{id=int.MaxValue,gebiet=f.g.id,stufe=1,name="Plan",x=mitte.x,z=mitte.y};
   liste.Add(probe);f.s.siedlungen=liste;f.s.splitter=int.MaxValue;bool vorherProbe=planProbe;planProbe=true;
   try{
     for(int variante=erster;variante<Mathf.Min(36,erster+anzahl);variante++){
       int dreh=variante%12;float abstand=variante<12?3.35f:variante<24?2.85f:3.85f;
       probe.bauten.Clear();Anwenden(f);var gefunden=new List<Siedlungsplatz>();bool ok=true;
       for(int i=0;i<3;i++){
         float a=(dreh/12f+i/3f)*2*PI;Vector2 q=mitte+new Vector2(Cos(a),Sin(a))*abstand;
         if(!PruefeBau(f,probe,2,q,out string scheitert)){Zaehl("Bau: "+scheitert);ok=false;break;}
         gefunden.Add(new Siedlungsplatz{x=q.x,z=q.y});
         probe.bauten.Add(new Siedlungsbau{id=i+1,art=2,x=q.x,z=q.y});Anwenden(f);
       }
       if(ok&&Erreichbar(f,mitte,true)){ergebnis=gefunden;return true;}
       if(ok)Zaehl("Bau: Grundstein nach drei Bauten nicht erreichbar");
     }
     return false;
   }finally{planProbe=vorherProbe;f.s.siedlungen=alt;f.s.splitter=splitter;Anwenden(f);}
 }
 // The room is rectangular; overlapping pedestrian-clearance disks cover its
 // full footprint plus a margin, rather than demanding a 6.7 m empty circle.
 static bool SchankgrundFrei(Fahrt f,Vector2 p,int art,out bool eben){
   var g=f.g;float tief=float.PositiveInfinity,hoch=float.NegativeInfinity;eben=false;
   for(int ix=0;ix<=9;ix++)for(int iz=0;iz<=10;iz++){
     var q=p+new Vector2(-2.25f+ix*.5f,-2.35f+iz*.47f);
     if(!g.Frei(q,.37f,true)||!g.Frei(q,.37f,f.Offen)||Wasserreise.Tiefe(g,q)>.05f)return false;
     float h=g.Hoehe(q);tief=Min(tief,h);hoch=Max(hoch,h);
   }
   // Full-width entry ramp must also stay clear, not just the building body.
   for(int ix=0;ix<=2;ix++)for(int iz=0;iz<=(art==7?6:3);iz++){
     var q=p+new Vector2(-.5f+ix*.5f,2.2f+iz*.4f);
     if(!g.Frei(q,.37f,true)||!g.Frei(q,.37f,f.Offen)||Wasserreise.Tiefe(g,q)>.05f)return false;
   }
   eben=hoch-tief<=.95f;return true;
 }
 static bool PruefeBau(Fahrt f,Siedlung sied,int art,Vector2 p,out string grund,bool bezahlt=false){
   grund=null;
   if(f==null||f.g==null||f.s==null||f.k==null){grund="Keine Welt geladen.";return false;}
   if(f.probe){grund="In der Kampfprobe nicht verfügbar.";return false;}
   if(f.p.hp<=0){grund="Nicht mit gefallener Heldin.";return false;}
   if(f.k.gefahr>0){grund="Erst den Kampf beenden.";return false;}
   if(f.s.gebiet!=f.g.id){grund="Nur im geladenen Gebiet.";return false;}
   if(sied==null||sied.gebiet!=f.g.id||FuerGebiet(f.s,f.g.id)!=sied){grund="Keine Siedlung in diesem Gebiet.";return false;}
   if(art<0||art>=BauAnzahl){grund="Unbekannte Bauart.";return false;}
   if(art==6&&AnzahlBauten(sied,6)>0){grund="Diese Siedlung hat bereits eine Schankstube.";return false;}
   if(sied.stufe<BauStufe[art]){grund=BauName(art)+" braucht "+StufeName(BauStufe[art])+".";return false;}
   if(Anzahl(sied)>=MaxBauten(sied.stufe)){grund="Kein Platz für weitere Gebäude. Baue die Siedlung zuerst aus.";return false;}
   if(!Zahl(p.x)||!Zahl(p.y)){grund="Ungültiger Ort.";return false;}
   if(sied.stufe==1&&Anzahl(sied)<3&&sied.plaetze!=null&&sied.plaetze.Count==3){
     bool reserviert=false;foreach(var q in sied.plaetze)if(q!=null&&(p-q.P).sqrMagnitude<.04f)reserviert=true;
     if(!reserviert){grund="Nutze einen der drei gesicherten Bauplätze; die Suche wählt ihn automatisch.";return false;}
   }
   float r=BauRadius(art);var g=f.g;
   if(Vector2.Distance(p,sied.P)>Siedlungsradius(sied)+.01f){grund="Das Gebäude liegt außerhalb der Siedlungsfläche.";return false;}
   if(Vector2.Distance(p,sied.P)<r+.75f){grund="Zu nah am Grundstein.";return false;}
   if(g.Tor(p,r+.35f)){grund="Nicht im Torbereich bauen.";return false;}
   if(!HandelswegFrei(f,p,r)){grund="Der Handelsweg braucht Platz für Wagen und Reiter.";return false;}
   if(art==6||art==7){if(!SchankgrundFrei(f,p,art,out bool eben)){grund="Der Grundriss ist gesperrt, zu eng oder nass.";return false;}if(!eben){grund="Das Gelände ist zu uneben.";return false;}}
   else{if(!g.Frei(p,r+.25f,true)||!g.Frei(p,r+.25f,f.Offen)){grund="Der Bauplatz ist gesperrt oder zu eng am Weg.";return false;}
   if(!Eben(g,p,r*.85f,.95f)){grund="Das Gelände ist zu uneben.";return false;}}
   if(Vector2.Distance(p,g.altar.P)<r+2f){grund="Zu nah am Altar.";return false;}
   foreach(var q in g.shrines)if(Vector2.Distance(p,q.P)<r+1.1f){grund="Zu nah an einem Leuchten.";return false;}
   if(f.s.siedlungen!=null)foreach(var q in f.s.siedlungen){
     if(q==null||q==sied||q.gebiet!=g.id)continue;
     if(Vector2.Distance(p,q.P)<Siedlungsradius(q)+r+1f){grund="Zu nah an einer anderen Siedlung.";return false;}
   }
   if(sied.bauten!=null)foreach(var b in sied.bauten)if(b!=null){
     if(Vector2.Distance(p,b.P)<r+BauRadius(b.art)+.5f){grund="Zu nah an einem anderen Gebäude.";return false;}
   }
   if(!bezahlt&&f.s.splitter<BauKosten[art]){grund="Zu wenig Splitter ("+BauKosten[art]+" nötig).";return false;}
   var temp=AlleBauten(f.s,f.g.id);
   temp.Add(new Siedlungsbau{id=-1,art=art,stufe=1,x=p.x,z=p.y});
   string fehler=null;bool ok=false;
   g.SetzeSiedlungsbauten(temp);
   try{
     if(!Umgehbar(g,p,r))fehler="Das Gebäude würde den Weg versperren.";
     else if(!planProbe&&!Erreichbar(f,sied.P,true))fehler="Die Siedlung bliebe nicht erreichbar.";
     else ok=true;
   }finally{Anwenden(f);}
   if(!ok){grund=fehler??"Der Bauplatz ist nicht nutzbar.";return false;}
   return true;
 }
 public static bool Gruende(Fahrt f,Vector2 p,out string meldung){
   meldung=null;
   if(!PruefeGrund(f,p,out string grund,false)){meldung=grund;return false;}
   if(!DreiBauplaetze(f,p,out var plaetze)){meldung="Hier fehlen drei sichere Bauplätze.";return false;}
   return GruendeMitPlan(f,p,plaetze,out meldung);
 }
 static bool GruendeMitPlan(Fahrt f,Vector2 p,List<Siedlungsplatz> plaetze,out string meldung){
   meldung=null;if(!PruefeGrund(f,p,out string grund,false)){meldung=grund;return false;}
   if(plaetze==null||plaetze.Count!=3){meldung="Hier fehlen drei sichere Bauplätze.";return false;}
   if(f.s.siedlungen==null)f.s.siedlungen=new List<Siedlung>();
   int id=1;foreach(var q in f.s.siedlungen)if(q!=null&&q.id>=id)id=q.id+1;
   string zone=f.g.zones[f.g.Bezirk(p)].name;
   var sied=new Siedlung{id=id,gebiet=f.g.id,stufe=1,name=string.IsNullOrEmpty(zone)?"Eigenort "+id:"bei "+zone,x=p.x,z=p.y,bauten=new List<Siedlungsbau>(),plaetze=plaetze};
   f.s.siedlungen.Add(sied);
   f.s.splitter-=GruendungKosten;
   Anwenden(f);f.geaendert=true;
   meldung="Siedlung gegründet.";return true;
 }
 static bool SucheGrundplatz(Fahrt f,Vector2 von,float radius,out Vector2 platz,out string meldung){
   platz=default;meldung="Kein freier, angebundener und erreichbarer Bauplatz in der Nähe.";
   var g=f.g;int n=Max(1,CeilToInt(radius/.85f));
   if(Ablauf.Test)planDiagnose=new Dictionary<string,int>();
   try{
     for(int phase=0;phase<2;phase++){
       float breit=phase==0?7.6f:0;
       for(int ring=0;ring<=n;ring++)for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
         if(Max(Abs(i),Abs(j))!=ring)continue;
         var q=von+new Vector2(i,j)*.85f;
         if((q-von).sqrMagnitude>radius*radius)continue;
         if(breit>0&&g.Breite(q)<breit){Zaehl("Vorauswahl Breite");continue;}
         if(!PruefeGrund(f,q,out string fehler)){Zaehl("Grund: "+fehler);continue;}
         platz=q;meldung=null;Zaehl("Grund: angenommen");return true;
       }
     }
     return false;
   }finally{
     if(planDiagnose!=null){foreach(var q in planDiagnose)Ablauf.Log("Bauplatzdiagnose · "+q.Key+" · "+q.Value);planDiagnose=null;}
   }
 }
 // Player-facing search yields between batches; leaving the page cancels it.
 public static System.Collections.IEnumerator SucheUndGruendeAsync(Fahrt f,Vector2 von,float radius,Func<bool> aktiv,Action<bool,string> fertig){
   if(f==null||f.g==null||f.s==null||f.k==null){fertig(false,"Keine Welt geladen.");yield break;}
   if(f.probe||f.p.hp<=0||f.k.gefahr>0||f.s.gebiet!=f.g.id||FuerGebiet(f.s,f.g.id)!=null||f.s.splitter<GruendungKosten){fertig(false,"Gründung gerade nicht möglich.");yield break;}
   int n=Max(0,CeilToInt(radius/.85f));float frist=Time.realtimeSinceStartup+.004f;
   if(Ablauf.Test)planDiagnose=new Dictionary<string,int>();
   try{
     for(int phase=0;phase<2;phase++){
       float breit=phase==0&&radius>0?7.6f:0;
       for(int ring=0;ring<=n;ring++)for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
         if(aktiv!=null&&!aktiv()){fertig(false,"Suche abgebrochen.");yield break;}
         if(Max(Abs(i),Abs(j))!=ring)continue;
         var q=von+new Vector2(i,j)*.85f;if((q-von).sqrMagnitude>radius*radius)continue;
         if(breit>0&&f.g.Breite(q)<breit){Zaehl("Vorauswahl Breite");continue;}
         if(PruefeGrund(f,q,out string fehler,false)){
           for(int variante=0;variante<36;variante++){
             if(aktiv!=null&&!aktiv()){fertig(false,"Suche abgebrochen.");yield break;}
             if(DreiBauplaetze(f,q,out var plan,variante,1)){
               bool ok=GruendeMitPlan(f,q,plan,out string meldung);fertig(ok,meldung);yield break;
             }
             if(Time.realtimeSinceStartup>=frist){yield return null;frist=Time.realtimeSinceStartup+.004f;}
           }
           Zaehl("Grund: Hier fehlen drei sichere Bauplätze.");
         }else Zaehl("Grund: "+fehler);
         if(Time.realtimeSinceStartup>=frist){yield return null;frist=Time.realtimeSinceStartup+.004f;}
       }
       if(radius<=0)break;
     }
     fertig(false,"Kein freier, angebundener und erreichbarer Bauplatz in der Nähe.");
   }finally{
     if(planDiagnose!=null){foreach(var q in planDiagnose)Ablauf.Log("Bauplatzdiagnose · "+q.Key+" · "+q.Value);planDiagnose=null;}
   }
 }
 public static bool SucheUndGruende(Fahrt f,Vector2 von,float radius,out string meldung){
   meldung=null;
   if(f==null||f.g==null||f.s==null||f.k==null){meldung="Keine Welt geladen.";return false;}
   if(f.probe){meldung="In der Kampfprobe nicht verfügbar.";return false;}
   if(f.p.hp<=0){meldung="Nicht mit gefallener Heldin.";return false;}
   if(f.k.gefahr>0){meldung="Erst den Kampf beenden.";return false;}
   if(f.s.gebiet!=f.g.id){meldung="Nur im geladenen Gebiet.";return false;}
   if(FuerGebiet(f.s,f.g.id)!=null){meldung="In diesem Gebiet steht bereits eine Siedlung.";return false;}
   if(f.s.splitter<GruendungKosten){meldung="Zu wenig Splitter ("+GruendungKosten+" nötig).";return false;}
   if(!SucheGrundplatz(f,von,radius,out var platz,out meldung))return false;
   return Gruende(f,platz,out meldung);
 }
 public static Vector2 BauVorne(Fahrt f,int art)=>f.p.ort+Fahrt.Richtung(f.p.winkel)*(BauRadius(art)+.95f);
 public static bool BauPruefen(Fahrt f,int siedlungId,int art,Vector2 p,out string meldung){
   var sied=f?.g==null?null:FuerGebietId(f.s,f.g.id,siedlungId);return PruefeBau(f,sied,art,p,out meldung);
 }
 internal static bool GrundstueckPruefen(Fahrt f,int siedlungId,Vector2 p){
   var sied=f?.g==null?null:FuerGebietId(f.s,f.g.id,siedlungId);return PruefeBau(f,sied,0,p,out _,true);
 }
 public static bool Baue(Fahrt f,int siedlungId,int art,Vector2 p,out string meldung)=>BaueIntern(f,siedlungId,art,p,false,out meldung);
 internal static bool BaueVorausbezahlt(Fahrt f,int siedlungId,int art,Vector2 p,out string meldung)=>BaueIntern(f,siedlungId,art,p,true,out meldung);
 static bool BaueIntern(Fahrt f,int siedlungId,int art,Vector2 p,bool bezahlt,out string meldung){
   meldung=null;
   if(f==null||f.g==null||f.s==null||f.k==null){meldung="Keine Welt geladen.";return false;}
   var sied=FuerGebietId(f.s,f.g.id,siedlungId);
   if(sied==null){meldung="Keine Siedlung in diesem Gebiet.";return false;}
   if(!PruefeBau(f,sied,art,p,out string grund,bezahlt)){meldung=grund;return false;}
   if(sied.bauten==null)sied.bauten=new List<Siedlungsbau>();
   int id=1;foreach(var b in sied.bauten)if(b!=null&&b.id>=id)id=b.id+1;
   sied.bauten.Add(new Siedlungsbau{id=id,art=art,stufe=1,x=p.x,z=p.y});
   if(!bezahlt)f.s.splitter-=BauKosten[art];
   Anwenden(f);
   if(!f.g.Frei(f.p.ort,.34f,f.Offen)){
     var q=f.g.Nahe(f.p.ort,.342f,f.Offen,sied.P);
     if(!f.g.Frei(q,.34f,f.Offen))q=f.g.Nahe(sied.P,.342f,f.Offen,f.g.altar.P);
     if(f.g.Frei(q,.34f,f.Offen))f.p.ort=q;
     f.p.unterwegs=false;f.Stopp();
   }
   f.geaendert=true;meldung=BauName(art)+" errichtet.";return true;
 }
 public static bool SucheUndBaue(Fahrt f,int siedlungId,int art,Vector2 von,out string meldung){
   meldung=null;
   if(f==null||f.g==null||f.s==null||f.k==null){meldung="Keine Welt geladen.";return false;}
   var sied=FuerGebietId(f.s,f.g.id,siedlungId);
   if(sied==null){meldung="Keine Siedlung in diesem Gebiet.";return false;}
   if(f.probe){meldung="In der Kampfprobe nicht verfügbar.";return false;}
   if(f.p.hp<=0){meldung="Nicht mit gefallener Heldin.";return false;}
   if(f.k.gefahr>0){meldung="Erst den Kampf beenden.";return false;}
   if(f.s.gebiet!=f.g.id){meldung="Nur im geladenen Gebiet.";return false;}
   if(art<0||art>=BauAnzahl){meldung="Unbekannte Bauart.";return false;}
   if(sied.stufe<BauStufe[art]){meldung=BauName(art)+" braucht "+StufeName(BauStufe[art])+".";return false;}
   if(Anzahl(sied)>=MaxBauten(sied.stufe)){meldung="Kein Platz für weitere Gebäude. Baue die Siedlung zuerst aus.";return false;}
   if(f.s.splitter<BauKosten[art]){meldung="Zu wenig Splitter ("+BauKosten[art]+" nötig).";return false;}
   if(sied.stufe==1&&Anzahl(sied)<3&&sied.plaetze!=null&&sied.plaetze.Count==3){
     var plan=new List<Siedlungsplatz>(sied.plaetze);plan.Sort((a,b)=>(a.P-von).sqrMagnitude.CompareTo((b.P-von).sqrMagnitude));
     foreach(var q in plan)if(PruefeBau(f,sied,art,q.P,out _))return Baue(f,siedlungId,art,q.P,out meldung);
     meldung="Keiner der gesicherten Bauplätze ist derzeit frei.";return false;
   }
   float rad=Siedlungsradius(sied);var kandidaten=new List<Vector2>();
   for(float dx=-rad;dx<=rad+1e-4f;dx+=.65f)for(float dz=-rad;dz<=rad+1e-4f;dz+=.65f){
     var q=sied.P+new Vector2(dx,dz);
     if((q-sied.P).sqrMagnitude<=rad*rad)kandidaten.Add(q);
   }
   kandidaten.Sort((a,b)=>(a-von).sqrMagnitude.CompareTo((b-von).sqrMagnitude));
   string letzter=null;
   foreach(var q in kandidaten){
     if(!PruefeBau(f,sied,art,q,out var grund)){letzter=grund;continue;}
     return Baue(f,siedlungId,art,q,out meldung);
   }
   meldung=letzter??"Kein freier Bauplatz in der Siedlung.";return false;
 }
 public static bool SucheBauplatz(Fahrt f,int siedlungId,int art,Vector2 von,out Vector2 platz,out string meldung,bool bezahlt=false){
   meldung=null;platz=default;
   if(f==null||f.g==null||f.s==null||f.k==null){meldung="Keine Welt geladen.";return false;}
   var sied=FuerGebietId(f.s,f.g.id,siedlungId);
   if(sied==null){meldung="Keine Siedlung in diesem Gebiet.";return false;}
   if(f.probe){meldung="In der Kampfprobe nicht verfügbar.";return false;}
   if(f.p.hp<=0){meldung="Nicht mit gefallener Heldin.";return false;}
   if(f.k.gefahr>0){meldung="Erst den Kampf beenden.";return false;}
   if(f.s.gebiet!=f.g.id){meldung="Nur im geladenen Gebiet.";return false;}
   if(art<0||art>=BauAnzahl){meldung="Unbekannte Bauart.";return false;}
   if(sied.stufe<BauStufe[art]){meldung=BauName(art)+" braucht "+StufeName(BauStufe[art])+".";return false;}
   if(Anzahl(sied)>=MaxBauten(sied.stufe)){meldung="Kein Platz für weitere Gebäude. Baue die Siedlung zuerst aus.";return false;}
   if(!bezahlt&&f.s.splitter<BauKosten[art]){meldung="Zu wenig Splitter ("+BauKosten[art]+" nötig).";return false;}
   if(sied.stufe==1&&Anzahl(sied)<3&&sied.plaetze!=null&&sied.plaetze.Count==3){
     var plan=new List<Siedlungsplatz>(sied.plaetze);plan.Sort((a,b)=>(a.P-von).sqrMagnitude.CompareTo((b.P-von).sqrMagnitude));
     foreach(var q in plan)if(PruefeBau(f,sied,art,q.P,out _,bezahlt)){platz=q.P;return true;}
     meldung="Keiner der gesicherten Bauplätze ist derzeit frei.";return false;
   }
   float rad=Siedlungsradius(sied);var kandidaten=new List<Vector2>();
   for(float dx=-rad;dx<=rad+1e-4f;dx+=.65f)for(float dz=-rad;dz<=rad+1e-4f;dz+=.65f){
     var q=sied.P+new Vector2(dx,dz);
     if((q-sied.P).sqrMagnitude<=rad*rad)kandidaten.Add(q);
   }
   kandidaten.Sort((a,b)=>(a-von).sqrMagnitude.CompareTo((b-von).sqrMagnitude));
   string letzter=null;
   foreach(var q in kandidaten){
     if(!PruefeBau(f,sied,art,q,out var grund,bezahlt)){letzter=grund;continue;}
     platz=q;return true;
   }
   meldung=letzter??"Kein freier Bauplatz in der Siedlung.";return false;
 }
 public static Siedlungsbau NaheBau(Fahrt f,int art){
   if(f==null||f.g==null||f.s==null||f.k==null||art<0||art>=BauAnzahl)return null;
   var sied=FuerGebiet(f.s,f.g.id);if(sied?.bauten==null)return null;
   foreach(var b in sied.bauten)if(b!=null&&b.art==art&&(f.p.ort-b.P).sqrMagnitude<=(BauRadius(art)+1.6f)*(BauRadius(art)+1.6f))return b;
   return null;
 }
 public static bool WerkstattNah(Fahrt f)=>NaheBau(f,3)!=null;
 public static bool Nutze(Fahrt f,int art,bool entnehmen,out string meldung){
   meldung=null;
   if(f==null||f.g==null||f.k==null||f.s==null||f.probe||f.p.hp<=0||f.k.gefahr>0){meldung="Gerade nicht benutzbar.";return false;}
   var b=NaheBau(f,art);if(b==null){meldung="Gehe zum Gebäude.";return false;}
   if(art==0||art==7){if(f.p.hp>=f.fx.hp){meldung="Du bist bereits erholt.";return false;}f.p.hp=f.fx.hp;meldung="Im Wohnhaus erholt.";}
   else if(art==1){if(f.p.fokus>=f.fx.fokus){meldung="Dein Fokus ist bereits voll.";return false;}f.p.fokus=f.fx.fokus;meldung="Am Brunnen erfrischt.";}
   else if(art==2){
     if(f.s.vorrat==null||f.s.vorrat.Length<1){meldung="Kein Materialbeutel.";return false;}
     if(entnehmen){if(b.lager<=0||f.s.vorrat[0]>=9999){meldung="Nichts entnehmbar oder Tasche voll.";return false;}b.lager--;f.s.vorrat[0]++;meldung="Eine Glutschuppe entnommen.";}
     else {if(f.s.vorrat[0]<=0||b.lager>=9999){meldung="Keine Glutschuppe oder Speicher voll.";return false;}f.s.vorrat[0]--;b.lager++;meldung="Eine Glutschuppe eingelagert.";}
   }else{meldung="Dieses Gebäude wird anders genutzt.";return false;}
   f.geaendert=true;return true;
 }
 // Local delivery converts one carried hunting material into building funds once.
 public static bool Liefere(Fahrt f,int siedlungId,out string meldung){
   meldung=null;
   if(f==null||f.g==null||f.s==null||f.k==null||!f.g.Bruch||f.probe||f.p.hp<=0||f.k.gefahr>0){meldung="Lieferung derzeit nicht möglich.";return false;}
   var sied=FuerGebietId(f.s,f.g.id,siedlungId);
   if(sied==null||(f.p.ort-sied.P).sqrMagnitude>Siedlungsradius(sied)*Siedlungsradius(sied)){meldung="Bringe die Ware zur Siedlung.";return false;}
   if(f.s.vorrat==null||f.s.vorrat.Length<1||f.s.vorrat[0]<1){meldung="Keine Glutschuppe in der Tasche.";return false;}
   int wert=NaheBau(f,4)!=null?4:3;
   if(f.s.splitter>int.MaxValue-wert){meldung="Splittergrenze erreicht.";return false;}
   f.s.vorrat[0]--;f.s.splitter+=wert;f.geaendert=true;meldung="Eine Glutschuppe geliefert · "+wert+" Splitter für den Ausbau.";return true;
 }
 public static bool Ausbauen(Fahrt f,int siedlungId,out string meldung){
   meldung=null;
   if(f==null||f.g==null||f.s==null||f.k==null){meldung="Keine Welt geladen.";return false;}
   if(f.probe){meldung="In der Kampfprobe nicht verfügbar.";return false;}
   if(f.p.hp<=0){meldung="Nicht mit gefallener Heldin.";return false;}
   if(f.k.gefahr>0){meldung="Erst den Kampf beenden.";return false;}
   if(f.s.gebiet!=f.g.id){meldung="Nur im geladenen Gebiet.";return false;}
   var sied=FuerGebietId(f.s,f.g.id,siedlungId);
   if(sied==null){meldung="Keine Siedlung in diesem Gebiet.";return false;}
   if(sied.stufe>=3){meldung="Die Siedlung ist bereits eine Stadt.";return false;}
   if(Anzahl(sied)<AusbauBauten[sied.stufe]){meldung="Für den Ausbau fehlen Gebäude ("+Anzahl(sied)+"/"+AusbauBauten[sied.stufe]+").";return false;}
   if(f.s.splitter<AusbauKosten[sied.stufe]){meldung="Zu wenig Splitter ("+AusbauKosten[sied.stufe]+" nötig).";return false;}
   f.s.splitter-=AusbauKosten[sied.stufe];sied.stufe++;f.geaendert=true;
   meldung="Ausbau zu "+StufeName(sied.stufe)+" abgeschlossen.";return true;
 }
}
}
