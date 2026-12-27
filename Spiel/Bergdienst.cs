using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Bergdienst: bedienbarer Arbeitsplatz am Stolleneingang. Spieler und Hauer arbeiten ueber dieselbe
// Auftragslogik an der vorhandenen Grubenbau-Instanz. Holz, Spitzhacken und Erz laufen ueber das
// Wirtschaftsbuch (Akteur berg.stollen); nur der Leihbestand ist ein eigener, endlicher Zaehler.
// Alle Mengen und Zeiten sind Spielannahmen. Kein Zufall ausser der Saat-Welt des Grubenbaus.
[Serializable] public sealed class BergArbeiter {
 public string akteur,kenntnis,halt="";
 public int gid,art,ziel,front,stoff,phase,vorgang,segs0,getan,schritte,idx,neueFront=-1;
 public int holzEin,eigeneEin,leihEin,rueckHolz,rueckEigen;
 public int[] ertrag=new int[6];
 public float zeit,ortszeit,rastzeit,gehen,zielX,zielZ;
 public bool rast,xp,abgerechnet;
 [NonSerialized] public bool gemeldet;
 [NonSerialized] public string gemeldetHalt="";
}
// phase: 1 laeuft, 2 pausiert, 3 fertig und abgerechnet (Ergebnis wartet), 4 abgeholt.
[Serializable] public sealed class BergStand {
 public int version,saat,leih,leihDraussen,gidFolge,abraumWeg,kupfer;
 public float ex,ez,hoehe,rx,rz,nx,nz,hx,hz;
 public bool npcBereit;
 public string grube="";
 public List<BergArbeiter> arbeiter=new List<BergArbeiter>();
}
public sealed class Bergdienst {
 public const string Stollen="berg.stollen",Hauer="dorf.hauer",Beruf="bergmann",Besitzer="spieler";
 public const int Version=1,LeihStart=6,LeihMax=2,HolzMax=8,HackenMax=3,TragMax=6,SinkId=999999;
 public const float Gehtempo=1.5f,AmOrt=3.5f,RastBis=.25f,UnwetterAb=.97f,GefahrRadius=10f;
 static readonly string[] Ware={null,"eisenerz","kupfererz","silbererz","quarz","bergkristall"};
 public static readonly string[] StoffName={"Abraum","Eisenerz","Kupfererz","Silbererz","Quarz","Bergkristall"};
 public readonly BergStand s;public readonly Grubenbau gb;public readonly Ortswirtschaft w;
 // Von aussen gesetzt. Fehlende Adapter stoppen die Arbeit, sie erfinden nichts.
 public Func<string,Vector2?> Ort=a=>null;
 public Func<Vector2,bool> Gefahr=q=>true;
 public Func<string,string,int,bool> Kann=(a,b,st)=>false;
 public Func<int> Vorgang=()=>0;
 public Func<string,string,int,int,bool> Xp=(a,b,x,v)=>false;
 public float Regen;
 public Bergdienst(BergStand st,Grubenbau g,Ortswirtschaft ow){s=st;gb=g;w=ow;}
 public Vector2 Eingang=>new Vector2(s.ex,s.ez);
 public Vector2 Richtung=>new Vector2(s.rx,s.rz);
 public Vector2 Stand=>Eingang-Richtung*1.8f;
 public Vector2 Heim=>new Vector2(s.hx,s.hz);
 public Vector2 NpcOrt=>new Vector2(s.nx,s.nz);
 static Vector2 XZ(Vector3 v)=>new Vector2(v.x,v.z);
 static bool Z(float a)=>!float.IsNaN(a)&&!float.IsInfinity(a);
 public bool Bereit=>w!=null&&w.Akt(Stollen)!=null;
 public static bool Anlegen(Ortswirtschaft ow){
  if(ow==null||!ow.Eroeffnet)return false;
  if(ow.Akt(Stollen)==null&&!ow.Akteur(Stollen,2,0,1,"",Besitzer))return false;
  ow.Akt(Stollen).Spieler=true;return true;
 }

 // ---------- Abfragen ----------
 public BergArbeiter Aktiv(string akteur){foreach(var a in s.arbeiter)if(a.akteur==akteur&&(a.phase==1||a.phase==2))return a;return null;}
 public int AbholbarAnzahl{get{int n=0;foreach(var a in s.arbeiter)if(a.phase==3&&a.abgerechnet)n++;return n;}}
 public string Status(BergArbeiter a){
  string art=a.art==1?"Vortrieb "+Math.Max(0,gb.PunktAnzahl(a.front)-1-a.segs0)+"/"+a.ziel+" m":a.art==2?StoffName[Mathf.Clamp(a.stoff,0,5)]+" "+a.getan+"/"+a.ziel:"Abzweig "+(a.getan>0?"fertig":"offen");
  string zu=a.phase==1?(a.rast?"Rast":a.gehen>0?"unterwegs im Stollen":"arbeitet"):a.phase==2?"Pause: "+a.halt:a.phase==3?"fertig":"erledigt";
  return art+" · "+Mathf.FloorToInt(a.zeit)+" s · "+zu;
 }
 public string Ergebnistext(BergArbeiter a){
  string t="";for(int st=1;st<6;st++)if(a.ertrag[st]>0)t+=(t==""?"":", ")+a.ertrag[st]+" "+StoffName[st];
  if(a.rueckHolz>0)t+=(t==""?"":", ")+a.rueckHolz+" Holz zurück";
  if(a.rueckEigen>0)t+=(t==""?"":", ")+a.rueckEigen+" Hacke zurück";
  return t==""?"nichts gefördert":t;
 }
 // Naechste Ader dieses Stoffs, die von einer Front aus erreichbar ist (gleiche Reichweite wie im Grubenbau).
 public bool FindeAder(int stoff,out int front,out int ader){
  front=-1;ader=-1;float best=1e9f;
  for(int i=0;i<gb.AderAnzahl;i++){
   var d=gb.Ader(i);if(d.stoff!=stoff||d.menge<=0)continue;
   for(int f=0;f<gb.FrontAnzahl;f++){
    int n=gb.PunktAnzahl(f);
    for(int j=Math.Max(0,n-3);j<n;j++){
     float dist=(gb.PunktWelt(f,j)-d.pos).magnitude;
     if(dist<=Grubenbau.Reichweite&&dist<best){best=dist;front=f;ader=i;}
    }
   }
  }
  return ader>=0;
 }

 // ---------- Auftrag ----------
 public string Beauftragen(string akteur,int art,int ziel,int front,int stoff,int holz,int eigene,int leih){
  if(akteur!=Besitzer&&akteur!=Hauer)return "Unbekannter Akteur.";
  if(akteur==Hauer&&!s.npcBereit)return "Kein Hauer verfügbar.";
  if(!Bereit)return "Stollenlager fehlt.";
  if(Aktiv(akteur)!=null)return "Es läuft schon ein Auftrag.";
  if(art<1||art>3)return "Unbekannter Auftrag.";
  if(front<0||front>=gb.FrontAnzahl)return "Unbekannte Front.";
  if(holz<0||holz>HolzMax||eigene<0||eigene>HackenMax||leih<0||leih>LeihMax)return "Menge außerhalb der Grenzen.";
  if(art==1&&(ziel<1||ziel>6))return "Vortrieb: 1 bis 6 Meter.";
  if(art==2&&(ziel<1||ziel>4||stoff<1||stoff>5))return "Erz: 1 bis 4 Einheiten.";
  if(art==3&&ziel!=1&&ziel!=-1)return "Abzweig nach links oder rechts.";
  string kenntnis=akteur==Besitzer?"held":akteur;
  int stufe=art==3?2:1;
  if(!Kann(kenntnis,Beruf,stufe))return "Benötigt Berufsstufe "+stufe+" Bergmann.";
  var po=Ort(Besitzer);
  if(!po.HasValue||(po.Value-Stand).magnitude>AmOrt)return "Aufträge nur am Stolleneingang.";
  if(eigene+leih<1)return "Ohne Spitzhacke geht nichts.";
  if(leih>s.leih)return "Der Leihbestand reicht nicht (noch "+s.leih+").";
  if(eigene>w.Frei(Besitzer,"werkzeug")||holz>w.Frei(Besitzer,"holz"))return "Holz oder Werkzeug fehlt in der Tasche.";
  if(art==1&&holz<ziel)return "Für "+ziel+" m braucht es "+ziel+" Stützhölzer.";
  if(art==2){int f,id;if(!FindeAder(stoff,out f,out id))return "Keine erreichbare Ader dieses Erzes. Erst Vortrieb beauftragen.";front=f;}
  int vorgang=Vorgang();if(vorgang<=0)return "Berufsbuch nicht bereit.";
  if(holz>0&&!w.Uebertragen(Besitzer,Stollen,"holz",holz,0))return "Holz konnte nicht eingelagert werden.";
  if(eigene>0&&!w.Uebertragen(Besitzer,Stollen,"werkzeug",eigene,0)){
   if(holz>0)w.Uebertragen(Stollen,Besitzer,"holz",holz,0);
   return "Werkzeug konnte nicht eingelagert werden.";
  }
  int gid=++s.gidFolge;
  gb.Registriere(gid,XZ(gb.MundlochWelt));gb.Gib(gid,holz,eigene+leih);
  s.leih-=leih;s.leihDraussen+=leih;
  var a=new BergArbeiter{akteur=akteur,kenntnis=kenntnis,gid=gid,art=art,ziel=ziel,front=front,stoff=stoff,phase=1,vorgang=vorgang,
   holzEin=holz,eigeneEin=eigene,leihEin=leih,segs0=gb.PunktAnzahl(front)-1};
  for(int i=s.arbeiter.Count-1;i>=0&&s.arbeiter.Count>12;i--)if(s.arbeiter[i].phase==4)s.arbeiter.RemoveAt(i);
  s.arbeiter.Add(a);
  return "";
 }
 // Weiteres Holz oder Werkzeug fuer einen laufenden oder pausierten Auftrag.
 public string Nachlegen(string akteur,int holz,int eigene,int leih){
  var a=Aktiv(akteur);if(a==null)return "Kein Auftrag.";
  if(holz<0||eigene<0||leih<0||a.holzEin+holz>2*HolzMax||a.eigeneEin+eigene>HackenMax||a.leihEin+leih>LeihMax||holz+eigene+leih==0)return "Menge außerhalb der Grenzen.";
  if(leih>s.leih)return "Der Leihbestand reicht nicht (noch "+s.leih+").";
  if(eigene>w.Frei(Besitzer,"werkzeug")||holz>w.Frei(Besitzer,"holz"))return "Holz oder Werkzeug fehlt in der Tasche.";
  var po=Ort(Besitzer);if(!po.HasValue||(po.Value-Stand).magnitude>AmOrt)return "Nur am Stolleneingang.";
  if(holz>0&&!w.Uebertragen(Besitzer,Stollen,"holz",holz,0))return "Holz konnte nicht eingelagert werden.";
  if(eigene>0&&!w.Uebertragen(Besitzer,Stollen,"werkzeug",eigene,0)){
   if(holz>0)w.Uebertragen(Stollen,Besitzer,"holz",holz,0);
   return "Werkzeug konnte nicht eingelagert werden.";
  }
  gb.Gib(a.gid,holz,eigene+leih);s.leih-=leih;s.leihDraussen+=leih;
  a.holzEin+=holz;a.eigeneEin+=eigene;a.leihEin+=leih;return "";
 }
 public void Pausiere(string akteur,string grund){var a=Aktiv(akteur);if(a!=null&&a.phase==1)Halte(a,grund);}
 void Halte(BergArbeiter a,string grund){a.phase=2;a.halt=string.IsNullOrEmpty(grund)?"Pause":grund;a.gehen=0f;a.rast=false;gb.Abbruch(a.gid);}
 public string Fortsetzen(string akteur){
  var a=Aktiv(akteur);if(a==null||a.phase!=2)return "Nichts fortzusetzen.";
  var pos=Ort(akteur);if(!pos.HasValue)return "Akteur nicht verfügbar.";
  if(Gefahr(pos.Value)||Gefahr(Eingang))return "Noch Gefahr am Eingang.";
  if(Regen>=UnwetterAb)return "Das Unwetter hält an.";
  if(akteur==Besitzer&&(pos.Value-Stand).magnitude>AmOrt)return "Zurück zum Eingang.";
  a.phase=1;a.halt="";return "";
 }
 public string Abbrechen(string akteur){
  var a=Aktiv(akteur);if(a==null)return "Kein Auftrag.";
  Abrechnen(a,false);return a.phase==3?"":"Abrechnung nicht möglich: "+a.halt;
 }

 // ---------- Zeit ----------
 public void Tick(float dt){
  if(!(dt>0f)||float.IsInfinity(dt))return;
  gb.SetzeRegen(Regen);gb.Tick(dt);
  for(int i=0;i<s.arbeiter.Count;i++){var a=s.arbeiter[i];if(a.phase==1)Laufen(a,dt);}
 }
 void Laufen(BergArbeiter a,float dt){
  var pos=Ort(a.akteur);
  if(!pos.HasValue){Halte(a,"Akteur nicht verfügbar.");return;}
  if(Gefahr(pos.Value)||Gefahr(Eingang)){Halte(a,"Gefahr am Eingang.");return;}
  if(Regen>=UnwetterAb){Halte(a,"Unwetter: Arbeit ruht.");return;}
  if((pos.Value-Stand).magnitude>AmOrt){
   if(a.akteur==Hauer)return; // noch auf dem Weg zum Eingang
   Halte(a,"Eingang verlassen.");return;
  }
  a.ortszeit+=dt;Arbeiten(a,dt);
 }

 struct Plan{public GrubenAuftrag au;public Vector2 ort;public string halt;public bool fertig,rast;}
 void Arbeiten(BergArbeiter a,float dt){
  float rest=dt;int guard=0;
  while(rest>1e-4f&&a.phase==1&&guard++<24){
   if(a.rast){
    float erm=gb.Ermuedung(a.gid);
    if(erm<=RastBis){a.rast=false;continue;}
    float t=Math.Min(rest,(erm-RastBis)/.02f);gb.Rast(a.gid,t);a.rastzeit+=t;rest-=t;
    if(gb.Ermuedung(a.gid)<=RastBis+1e-4f)a.rast=false;
    continue;
   }
   if(a.gehen>0f){
    float t=Math.Min(rest,a.gehen);a.gehen-=t;rest-=t;a.zeit+=t;
    if(a.gehen<=1e-4f){a.gehen=0f;gb.SetzePosition(a.gid,new Vector2(a.zielX,a.zielZ));}
    continue;
   }
   var p=Plane(a);
   if(p.halt!=null){Halte(a,p.halt);return;}
   if(p.fertig){Abrechnen(a,true);return;}
   if(p.rast){a.rast=true;continue;}
   float dist=(gb.Akteur(a.gid).pos-p.ort).magnitude;
   if(dist>.05f){a.gehen=dist/Gehtempo;a.zielX=p.ort.x;a.zielZ=p.ort.y;continue;}
   var e=gb.Arbeite(a.gid,p.au,rest);
   if(!e.ok&&e.grund!=GrubenGrund.Erschoepft){Halte(a,Klartext.Berg(e.grund,e.text));return;}
   float benutzt=Math.Max(0f,rest-e.rest);a.zeit+=benutzt;rest=e.rest;
   if(e.grund==GrubenGrund.Erschoepft){a.rast=true;continue;}
   if(e.fertig)Gebucht(a,p.au,e);
  }
 }
 void Gebucht(BergArbeiter a,GrubenAuftrag au,GrubenErgebnis e){
  a.schritte++;
  if(au.aktion==GrubenAktion.Abbauen&&e.stoff==a.stoff)a.getan++;
  else if(a.art==1&&au.aktion==GrubenAktion.Vortrieb)a.getan++; // Akteur-Nachweis: nur selbst aufgefahrene Meter
  else if(au.aktion==GrubenAktion.Abzweigen){a.getan=1;a.neueFront=e.id;}
 }
 static GrubenAuftrag Au(GrubenAktion x,int front,int ziel,float grad){return GrubenAuftrag.Neu(x,front,ziel,grad);}
 Plan Aufraeumen(BergArbeiter a){
  var p=new Plan();int last=gb.Traglast(a.gid);
  int halde=a.front>=0?gb.HaldeSumme(a.front):0;
  if(halde>0&&last<TragMax)return Versuche(a,Au(GrubenAktion.Aufnehmen,a.front,-1,0f),gb.FrontPosition(a.front),0);
  if(last>0)return Versuche(a,Au(GrubenAktion.Abtransportieren,-1,-1,0f),XZ(gb.MundlochWelt),0);
  p.fertig=true;return p;
 }
 Plan Plane(BergArbeiter a){
  Vector2 mu=XZ(gb.MundlochWelt);int last=gb.Traglast(a.gid);
  if(a.art==1){
   int f=a.front,segs=gb.PunktAnzahl(f)-1,gest=gb.Gestuetzt(f),getan=segs-a.segs0;
   Vector2 fo=gb.FrontPosition(f);
   if(getan>=a.ziel){if(segs>gest)return Versuche(a,Au(GrubenAktion.Stuetzen,f,-1,0f),fo,0);return Aufraeumen(a);}
   if(segs>gest&&segs-gest>=Grubenbau.MaxFrei)return Versuche(a,Au(GrubenAktion.Stuetzen,f,-1,0f),fo,0);
   if(last>=TragMax)return Versuche(a,Au(GrubenAktion.Abtransportieren,-1,-1,0f),mu,0);
   return Versuche(a,Au(GrubenAktion.Vortrieb,f,-1,0f),fo,0);
  }
  if(a.art==2){
   int f,id;
   if(a.getan>=a.ziel||!FindeAder(a.stoff,out f,out id))return Aufraeumen(a);
   if(f!=a.front){gb.Freigabe(a.gid);a.front=f;}
   var d=gb.Ader(id);Vector2 fo=gb.FrontPosition(f);
   if(last>=TragMax)return Versuche(a,Au(GrubenAktion.Abtransportieren,-1,-1,0f),mu,0);
   if(!d.erkundet)return Versuche(a,Au(GrubenAktion.Erkunden,f,-1,0f),fo,0);
   if(!d.freigelegt)return Versuche(a,Au(GrubenAktion.Freilegen,f,id,0f),fo,0);
   return Versuche(a,Au(GrubenAktion.Abbauen,f,id,0f),fo,0);
  }
  {
   if(a.getan>=1)return Aufraeumen(a);
   int f=a.front,segs=gb.PunktAnzahl(f)-1,gest=gb.Gestuetzt(f);float grad=90f*a.ziel;
   if(a.idx<=0){
    for(int i=Math.Min(gest,segs-1);i>=1;i--){
     var e=Probe(a,Au(GrubenAktion.Abzweigen,f,i,grad),XZ(gb.PunktWelt(f,i)));
     if(e.ok||e.grund==GrubenGrund.Naesse||e.grund==GrubenGrund.KeinWerkzeug||e.grund==GrubenGrund.Erschoepft||e.grund==GrubenGrund.Ueberlast){a.idx=i;break;}
    }
    if(a.idx<=0){var h=new Plan();h.halt="Kein freier, gestützter Abzweigpunkt: erst Vortrieb und Stützen.";return h;}
   }
   return Versuche(a,Au(GrubenAktion.Abzweigen,f,a.idx,grad),XZ(gb.PunktWelt(f,a.idx)),0);
  }
 }
 // Reine Vorpruefung an der Zielposition; die Position wird sofort wiederhergestellt.
 GrubenErgebnis Probe(BergArbeiter a,GrubenAuftrag au,Vector2 ort){
  Vector2 alt=gb.Akteur(a.gid).pos;gb.SetzePosition(a.gid,ort);
  var e=gb.Arbeite(a.gid,au,0f);gb.SetzePosition(a.gid,alt);return e;
 }
 // Prueft die Aktion und ersetzt sie bei bekannten Hindernissen durch die noetige Vorarbeit.
 Plan Versuche(BergArbeiter a,GrubenAuftrag au,Vector2 ort,int tiefe){
  var p=new Plan();p.au=au;p.ort=ort;
  var e=Probe(a,au,ort);if(e.ok)return p;
  Vector2 mu=XZ(gb.MundlochWelt);Vector2 fo=a.front>=0&&a.front<gb.FrontAnzahl?gb.FrontPosition(a.front):mu;
  if(tiefe<3)switch(e.grund){
   case GrubenGrund.HaldeVoll:
    return gb.Traglast(a.gid)<TragMax?Versuche(a,Au(GrubenAktion.Aufnehmen,a.front,-1,0f),fo,tiefe+1):Versuche(a,Au(GrubenAktion.Abtransportieren,-1,-1,0f),mu,tiefe+1);
   case GrubenGrund.Ueberlast:
    return Versuche(a,Au(GrubenAktion.Abtransportieren,-1,-1,0f),mu,tiefe+1);
   case GrubenGrund.Naesse:case GrubenGrund.Ueberflutet:
    if(au.aktion!=GrubenAktion.Pumpen)return Versuche(a,Au(GrubenAktion.Pumpen,a.front,-1,0f),fo,tiefe+1);
    break;
   case GrubenGrund.StuetzungFehlt:
    return Versuche(a,Au(GrubenAktion.Stuetzen,a.front,-1,0f),fo,tiefe+1);
   case GrubenGrund.KeineGenehmigung:case GrubenGrund.Planende:{
    int segs=gb.PunktAnzahl(a.front)-1;
    int meter=a.art==1?Math.Max(1,a.ziel-(segs-a.segs0)):1;
    Vector2 alt=gb.Akteur(a.gid).pos;gb.SetzePosition(a.gid,fo);
    var g=gb.Genehmige(a.gid,a.front,meter);gb.SetzePosition(a.gid,alt);
    if(!g.ok){p.halt=Klartext.Berg(g.grund,g.text);return p;}
    return Versuche(a,au,ort,tiefe+1);
   }
  }
  if(e.grund==GrubenGrund.Erschoepft){p.rast=true;return p;}
  p.halt=Klartext.Berg(e.grund,e.text);return p;
 }

 // Berufserfahrung nach tatsaechlich abgeschlossener Arbeit (Spielannahme): 3 je Einheit, dazu 4 fuer den
 // vollstaendig erfuellten Auftrag. Vortrieb zaehlt nur gestuetzte Meter, Erz nur ins Lager gelieferte Einheiten,
 // Abzweig zaehlt 3 Einheiten. Ein Abbruch ohne abgeschlossene Einheit bringt nichts.
 int XpWert(BergArbeiter a,bool normal){
  int einheiten=0;
  if(a.art==1){int segs=gb.PunktAnzahl(a.front)-1;einheiten=Math.Max(0,Math.Min(Math.Min(Math.Min(segs,gb.Gestuetzt(a.front))-a.segs0,a.getan),a.ziel));} // getan = eigene Meter, fremde Meter an derselben Front zaehlen nicht
  else if(a.art==2){int st=Mathf.Clamp(a.stoff,1,5);einheiten=Math.Min(a.getan,a.ertrag[st]);}
  else einheiten=a.getan>0?3:0;
  if(einheiten<=0)return 0;
  bool voll=normal&&(a.art==3||einheiten>=a.ziel);
  return 3*einheiten+(voll?4:0);
 }

 // ---------- Abrechnung ----------
 // Einmalig: Traglast abliefern, Front freigeben, Ertrag aus dem Grubenlager ins Wirtschaftsbuch,
 // Holz und Werkzeug abrechnen, Leihbestand zurueck, Berufserfahrung einmal buchen.
 void Abrechnen(BergArbeiter a,bool normal){
  if(a.abgerechnet)return;
  Vector2 mu=XZ(gb.MundlochWelt);gb.SetzePosition(a.gid,mu);
  if(gb.Traglast(a.gid)>0){
   gb.Rast(a.gid,120f);
   var ab=Au(GrubenAktion.Abtransportieren,-1,-1,0f);
   for(int i=0;i<12&&gb.Traglast(a.gid)>0;i++){var r=gb.Arbeite(a.gid,ab,3f);if(!r.ok)break;}
   if(gb.Traglast(a.gid)>0){a.phase=2;a.halt="Rückführung fehlgeschlagen";a.gehen=0f;return;}
  }
  var k=gb.Akteur(a.gid);
  int holzR=Math.Min(k.holz,a.holzEin),wR=k.werkzeug;
  int eigR=Math.Min(wR,a.eigeneEin),leihR=Math.Min(wR-eigR,a.leihEin);
  int verbrHolz=a.holzEin-holzR,verbrEigen=a.eigeneEin-eigR;
  if(w.Frei(Stollen,"holz")<verbrHolz||w.Frei(Stollen,"werkzeug")<verbrEigen){a.phase=2;a.halt="Lagerbuchung passt nicht";a.gehen=0f;return;}
  gb.Freigabe(a.gid);
  for(int st=0;st<6;st++){
   if(st==0){s.abraumWeg+=gb.NimmGeliefert(GrubenStoff.Abraum,int.MaxValue);continue;}
   int cap=Ware[st]==null?int.MaxValue:Math.Max(0,Ortswirtschaft.MaxMenge-w.Bestand(Stollen,Ware[st]));
   int n=gb.NimmGeliefert((GrubenStoff)st,cap);if(n<=0)continue;
   w.Foerdern(Stollen,Ware[st],n); // cap oben haelt das Lager unter MaxMenge, die Buchung kann nicht an der Menge scheitern
   a.ertrag[st]+=n;
  }
  if(verbrHolz>0)w.Verbrauchen(Stollen,"holz",verbrHolz);
  if(verbrEigen>0)w.Verbrauchen(Stollen,"werkzeug",verbrEigen);
  s.leih+=leihR;s.leihDraussen-=a.leihEin;
  a.rueckHolz=holzR;a.rueckEigen=eigR;
  gb.Registriere(SinkId,mu);gb.Uebergabe(a.gid,SinkId);
  int xpWert=a.xp?0:XpWert(a,normal);
  if(xpWert>0&&a.vorgang>0)a.xp=Xp(a.kenntnis,Beruf,xpWert,a.vorgang);
  a.abgerechnet=true;a.phase=3;a.halt=normal?"fertig":"abgebrochen";a.gehen=0f;a.rast=false;
 }
 // Ergebnisse (Erz, zurueckgegebenes Holz und Hacken) aus dem Stollenlager in die Tasche. Jede Buchung gilt einmal.
 public string Abholen(){
  int stuecke=0;var bedarf=new Dictionary<string,int>();
  foreach(var a in s.arbeiter){
   if(a.phase!=3||!a.abgerechnet)continue;
   for(int st=1;st<6;st++)if(Ware[st]!=null&&a.ertrag[st]>0)Plus(bedarf,Ware[st],a.ertrag[st]);
   if(a.rueckHolz>0)Plus(bedarf,"holz",a.rueckHolz);
   if(a.rueckEigen>0)Plus(bedarf,"werkzeug",a.rueckEigen);
  }
  foreach(var kv in bedarf)if(w.Frei(Stollen,kv.Key)<kv.Value||(long)w.Bestand(Besitzer,kv.Key)+kv.Value>Ortswirtschaft.MaxMenge)return "Abholen nicht möglich: "+kv.Key+".";
  foreach(var kv in bedarf)if(!w.Uebertragen(Stollen,Besitzer,kv.Key,kv.Value,0))return "Abholen fehlgeschlagen: "+kv.Key+".";
  foreach(var a in s.arbeiter)if(a.phase==3&&a.abgerechnet){a.phase=4;stuecke++;}
  return stuecke==0?"Nichts abzuholen.":"";
 }
 static void Plus(Dictionary<string,int> d,string k,int n){int v;d.TryGetValue(k,out v);d[k]=v+n;}

 // ---------- Speicherpruefung ----------
 public static string Fehler(BergStand b,int berufsfolge){
  if(b==null)return null;
  if(b.version!=Version)return "Version";
  if(!Z(b.ex)||!Z(b.ez)||!Z(b.hoehe)||!Z(b.rx)||!Z(b.rz)||!Z(b.nx)||!Z(b.nz)||!Z(b.hx)||!Z(b.hz))return "Lage";
  if(Math.Abs(b.ex)>=10000||Math.Abs(b.ez)>=10000||Math.Abs(b.nx)>=10000||Math.Abs(b.nz)>=10000||Math.Abs(b.hx)>=10000||Math.Abs(b.hz)>=10000)return "Lage";
  float rl=b.rx*b.rx+b.rz*b.rz;if(rl<.9f||rl>1.1f)return "Richtung";
  if(b.leih<0||b.leihDraussen<0||b.leih+b.leihDraussen>LeihStart||b.gidFolge<100||b.abraumWeg<0||b.kupfer<0||b.arbeiter==null)return "Zähler";
  if(string.IsNullOrEmpty(b.grube))return "Grube fehlt";
  var sv=JsonUtility.FromJson<GrubenSave>(b.grube);if(sv==null||sv.aeste==null||sv.aeste.Count==0)return "Grube unlesbar";
  var ids=new HashSet<int>();var aktiv=new HashSet<string>();int draussen=0;
  foreach(var a in b.arbeiter){
   if(a==null||a.gid<=100||a.gid>b.gidFolge||!ids.Add(a.gid)||(a.akteur!=Besitzer&&a.akteur!=Hauer)||string.IsNullOrEmpty(a.kenntnis))return "Auftrag";
   if(a.art<1||a.art>3||a.phase<1||a.phase>4||a.getan<0||a.schritte<0||a.holzEin<0||a.eigeneEin<0||a.leihEin<0||a.leihEin>2*LeihMax||a.rueckHolz<0||a.rueckEigen<0)return "Auftragswerte";
   if(a.ertrag==null||a.ertrag.Length!=6)return "Ertrag";
   foreach(int n in a.ertrag)if(n<0)return "Ertrag";
   if(!Z(a.zeit)||!Z(a.ortszeit)||!Z(a.rastzeit)||!Z(a.gehen)||a.zeit<0||a.ortszeit<0||a.rastzeit<0||a.gehen<0)return "Zeiten";
   if(a.vorgang<=0||a.vorgang>=berufsfolge)return "Vorgang";
   if(a.abgerechnet!=(a.phase>=3))return "Abrechnung";
   if(a.phase<=2){draussen+=a.leihEin;if(!aktiv.Add(a.akteur))return "Doppelter Auftrag";}
  }
  if(draussen!=b.leihDraussen)return "Leihbestand";
  return null;
 }

 // ---------- Integrierte Pruefung (laeuft ohne Szene, direkt aus der Unity-Pruefung aufrufbar) ----------
 static void Pf(bool ok,string was){if(!ok)throw new InvalidOperationException("Bergdienst.Pruefen: "+was);}
 internal static void Lauf(Bergdienst d,string akteur,int sekunden){
  for(int i=0;i<sekunden;i++){d.Tick(1f);var a=d.s.arbeiter.FindLast(x=>x.akteur==akteur);if(a==null||a.phase>=3)break;}
 }
 internal static Ortswirtschaft TestBuch(int holz,int werkzeug){
  var ow=new Ortswirtschaft();int o=ow.OrtAnlegen("Test",100);
  Pf(o==0&&ow.Akteur("spieler",0,o,1,"","spieler"),"Akteur");ow.Akt("spieler").Spieler=true;
  Pf(ow.Akteur("dorf.hof",1,o,1,"","dorf"),"Hof");
  Pf(ow.WareEinbringen("spieler","holz",holz)&&ow.WareEinbringen("spieler","werkzeug",werkzeug)&&ow.Eroeffnen(),"Anfangsbestand");
  Pf(Anlegen(ow)&&ow.Bilanz()==null,"Stollenlager");return ow;
 }
 internal static Grubenbau TestGrube(Vector2 mu){
  var g=new Grubenbau();g.Neu(7,mu,12f,new Vector2(1f,0f),null);
  g.Gelaende=q=>12f+Math.Max(0f,q.x-mu.x)*1.2f;return g;
 }
 public static string Pruefen(){
  int n=0;Vector2 mu=new Vector2(100f,50f);
  var ow=TestBuch(12,2);var gb=TestGrube(mu);
  var st=new BergStand{version=Version,saat=7,leih=LeihStart,gidFolge=100,ex=mu.x,ez=mu.y,hoehe=12f,rx=1f,rz=0f,grube=JsonUtility.ToJson(gb.Speichern())};
  var d=new Bergdienst(st,gb,ow);
  var pos=new Dictionary<string,Vector2>();pos["spieler"]=d.Stand;pos[Hauer]=d.Heim+new Vector2(40f,0f);st.npcBereit=true;
  bool gefahr=false;int stufe=1;var xp=new HashSet<int>();int folge=1;
  d.Ort=a=>pos.ContainsKey(a)?(Vector2?)pos[a]:null;
  d.Gefahr=q=>gefahr;d.Kann=(a,b,sf)=>sf<=stufe;d.Vorgang=()=>folge++;d.Xp=(a,b,x,v)=>xp.Add(v);
  // Auftrag: Grenzen, Ort, Beruf
  Pf(d.Beauftragen("spieler",1,2,0,0,1,0,1)!="","zu wenig Holz fuer 2 m");
  Pf(d.Beauftragen("spieler",3,1,0,0,2,0,1)!="","Abzweig ohne Stufe 2");
  Pf(d.Beauftragen("spieler",1,2,0,0,2,0,3)!="","Leihbestand ueberschritten");
  Pf(d.Beauftragen("spieler",1,2,0,0,2,0,0)!="","ohne Spitzhacke");
  pos["spieler"]=mu+new Vector2(30f,0f);Pf(d.Beauftragen("spieler",1,2,0,0,2,0,1)!="","Auftrag fern vom Eingang");pos["spieler"]=d.Stand;n++;
  // Vortrieb 2 m durch den Spieler: Holz und Hacke werden wirklich verbraucht
  Pf(d.Beauftragen("spieler",1,2,0,0,3,1,1)=="","Auftrag Vortrieb");
  Pf(ow.Frei("spieler","holz")==9&&ow.Frei("spieler","werkzeug")==1&&st.leih==LeihStart-1&&st.leihDraussen==1,"Einlagerung");
  Pf(d.Beauftragen("spieler",1,1,0,0,1,0,1)!="","zweiter Auftrag gleichzeitig");n++;
  gefahr=true;d.Tick(5f);var job=d.Aktiv("spieler");Pf(job!=null&&job.phase==2&&job.zeit==0f,"Gefahr haelt Arbeit an");
  Pf(d.Fortsetzen("spieler")!="","Fortsetzen trotz Gefahr");gefahr=false;
  pos["spieler"]=mu+new Vector2(-20f,0f);Pf(d.Fortsetzen("spieler")!="","Fortsetzen fern vom Eingang");pos["spieler"]=d.Stand;
  Pf(d.Fortsetzen("spieler")=="","Fortsetzen");n++;
  d.Tick(15f);float zeit15=job.zeit;Pf(zeit15>0f&&job.ortszeit>=zeit15&&gb.PunktAnzahl(0)-1<2,"Arbeitszeit am Ort");
  // Speichern mitten im Auftrag und Fortsetzen aus dem Stand
  st.grube=JsonUtility.ToJson(gb.Speichern());string stJson=JsonUtility.ToJson(st),owJson=ow.Speichern();
  var st2=JsonUtility.FromJson<BergStand>(stJson);var ow2=Ortswirtschaft.Laden(owJson);var gb2=new Grubenbau();
  Pf(gb2.Laden(JsonUtility.FromJson<GrubenSave>(st2.grube))&&ow2.Bilanz()==null&&Fehler(st2,folge)==null,"Laden");
  gb2.Gelaende=gb.Gelaende;
  var d2=new Bergdienst(st2,gb2,ow2);d2.Ort=d.Ort;d2.Gefahr=d.Gefahr;d2.Kann=d.Kann;d2.Vorgang=d.Vorgang;d2.Xp=d.Xp;
  Lauf(d,"spieler",600);Lauf(d2,"spieler",600);
  var j1=d.s.arbeiter[0];var j2=d2.s.arbeiter[0];
  Pf(j1.phase==3&&j2.phase==3&&j1.abgerechnet&&j2.abgerechnet,"Auftrag nicht fertig");
  Pf(d.gb.PunktAnzahl(0)==3&&d2.gb.PunktAnzahl(0)==3&&d.gb.Gestuetzt(0)==2&&d2.gb.Gestuetzt(0)==2,"Fortsetzen ergibt anderen Gang");n++;
  Pf(ow.Bilanz()==null&&ow2.Bilanz()==null&&d.gb.BilanzFehler()==""&&d2.gb.BilanzFehler()=="","Bilanz nach Auftrag");
  Pf(Math.Abs(j1.zeit-j2.zeit)<.01f,"Arbeitszeit beim Fortsetzen verfaelscht");
  Pf(j1.holzEin==3&&j1.rueckHolz==1&&ow.Bestand(Stollen,"holz")==1&&ow.Bestand("spieler","holz")==9,"Holzverbrauch 2 von 3");
  Pf(j1.eigeneEin==1&&ow.Bestand(Stollen,"werkzeug")==j1.rueckEigen&&ow.Bestand("spieler","werkzeug")==1,"Werkzeug");
  Pf(st.leihDraussen==0&&st.leih>=LeihStart-1&&st.leih<=LeihStart&&xp.Count==1&&d.s.abraumWeg>=4,"Leihbestand, XP oder Abraum");n++;
  // Abholen genau einmal, auch nach Neuladen
  string erstes=d.Abholen();Pf(erstes==""&&ow.Bestand("spieler","holz")==10&&d.Abholen()!="","Abholen einmal");
  Pf(d2.Abholen()==""&&d2.Abholen()!="","Abholen nach Neuladen einmal");
  Pf(ow.Bilanz()==null&&ow2.Bilanz()==null,"Bilanz nach Abholen");n++;
  // Erz: erst Gang bis zur Eisenader, dann einzeln abbauen, genau einmal ins Buch
  Pf(d.Beauftragen("spieler",1,6,0,0,6,1,1)=="","Vortrieb 6 m");Lauf(d,"spieler",1500);
  var jv=d.s.arbeiter[d.s.arbeiter.Count-1];Pf(jv.phase==3,"Vortrieb 6 m fertig "+jv.halt);Pf(d.Abholen()=="","Abholen Vortrieb");
  string fehlAder=d.Beauftragen("spieler",2,2,0,1,0,1,0);
  int eisenVor=ow.Bestand("spieler","eisenerz");int fr0,id0;
  if(d.FindeAder(1,out fr0,out id0)){
   Pf(fehlAder=="","Erzauftrag "+fehlAder);Lauf(d,"spieler",1500);
   var je=d.s.arbeiter[d.s.arbeiter.Count-1];Pf(je.phase==3&&je.getan>0&&je.getan<=2,"Erz fertig "+je.halt+" "+je.getan);
   Pf(ow.Bestand(Stollen,"eisenerz")==je.ertrag[1]&&je.ertrag[1]==je.getan,"Ertrag nicht einmalig im Buch");
   Pf(d.Abholen()==""&&ow.Bestand("spieler","eisenerz")==eisenVor+je.getan&&d.Abholen()!="","Erz genau einmal abgeholt");
   int rest=d.gb.Fortschritt().adernRest;d.Tick(5000f);Pf(d.gb.Fortschritt().adernRest==rest,"Ader fuellt sich auf");
   Pf(d.gb.BilanzFehler()==""&&ow.Bilanz()==null,"Bilanz nach Erz");n++;
  }
  // Hauer: geht erst zum Eingang, arbeitet nur dort, Gefahr unterbricht
  stufe=2;pos["spieler"]=d.Stand;
  Pf(d.Beauftragen(Hauer,1,1,0,0,2,0,1)=="","Auftrag an Hauer");
  d.Tick(20f);var jh=d.Aktiv(Hauer);Pf(jh!=null&&jh.zeit==0f&&jh.phase==1,"Hauer arbeitet ohne am Eingang zu sein");
  pos[Hauer]=d.Stand;gefahr=true;d.Tick(3f);Pf(jh.phase==2&&jh.zeit==0f,"Gefahr unterbricht Hauer");
  gefahr=false;Pf(d.Fortsetzen(Hauer)=="","Hauer fortsetzen");Lauf(d,Hauer,600);
  Pf(jh.phase==3&&jh.kenntnis==Hauer&&xp.Count>=3,"Hauer-Auftrag und XP");
  Pf(d.Abholen()=="","Abholen Hauer");n++;
  // Unwetter und Abbruch ohne Verlust
  d.Regen=1f;Pf(d.Beauftragen("spieler",1,1,0,0,2,0,1)=="","Auftrag bei Regen");d.Tick(2f);Pf(d.Aktiv("spieler").phase==2,"Unwetter pausiert");d.Regen=0f;
  int holzVor=ow.Bestand("spieler","holz");Pf(d.Abbrechen("spieler")=="","Abbrechen");
  var ja=d.s.arbeiter[d.s.arbeiter.Count-1];Pf(ja.phase==3&&ja.rueckHolz==2&&ja.schritte==0,"Abbruch ohne Arbeit gibt Holz zurueck");
  Pf(d.Abholen()=="","Abholen nach Abbruch");
  Pf(ow.Bestand("spieler","holz")==holzVor+2&&xp.Count>=3&&d.s.leihDraussen==0,"Abbruch bucht keine XP oder Doppelbuchung");n++;
  Pf(Fehler(d.s,folge)==null,"Speicherpruefung "+Fehler(d.s,folge));
  Pf(ow.Bilanz()==null&&d.gb.BilanzFehler()=="","Schlussbilanz");
  return "Bergdienst ok: "+n+" Pruefgruppen, Gang "+(d.gb.PunktAnzahl(0)-1)+" m, Leihbestand "+d.s.leih+"/"+LeihStart+", XP-Buchungen "+xp.Count;
 }
}

// Erz aus dem Grubenbau kommt nur ueber diese Zeile ins Buch; die Menge stammt aus Grubenbau.NimmGeliefert (einmalig).
public sealed partial class Ortswirtschaft {
 public bool Foerdern(string akteur,string ware,int menge){
  var a=Akt(akteur);
  if(a==null||!Eroeffnet||menge<=0||!Warenbuch.Natur(ware)||ware=="holz")return Fehl("ware");
  if((long)Summe(a,ware)+menge>MaxMenge)return Fehl("lager_voll");
  Fuegen(a.Lager,ware,Quelle(a),Tag,menge);B(ware).Zugang+=menge;return true;
 }
}

public partial class Fahrt {
 Bergdienst berg;bool bergFehler;
 readonly List<Vector2> bergWeg=new List<Vector2>();Vector2 bergWegZiel;float bergFest;
 public bool BergMoeglich=>g!=null&&g.Bruch&&!probe&&Wirtschaft?.buch!=null&&Wirtschaft.buch.Eroeffnet;
 public BergStand BergStandDaten=>s.berg!=null&&s.berg.version>0?s.berg:null;
 public Bergdienst Berg{get{
   if(berg!=null)return berg;
   var st=BergStandDaten;if(st==null||Wirtschaft?.buch==null||bergFehler)return null;
   var gb=new Grubenbau();var sv=JsonUtility.FromJson<GrubenSave>(st.grube);
   if(sv==null||!gb.Laden(sv)){bergFehler=true;Ablauf.Log("Bergdienst: Grubenstand nicht lesbar; gespeicherte Daten bleiben erhalten.");return null;}
   berg=BergBauen(st,gb);return berg;
 }}
 Bergdienst BergBauen(BergStand st,Grubenbau gb){
   gb.Gelaende=q=>g.Hoehe(q);
   gb.Sperrflaeche=(q,r)=>Wasserreise.Tiefe(g,q)>.02f||!Siedlungen.WirtschaftPlatzFrei(this,q,r);
   var d=new Bergdienst(st,gb,Wirtschaft.buch);
   d.Ort=akteur=>akteur==Spieler?(Vector2?)p.ort:akteur==Bergdienst.Hauer&&st.npcBereit?(Vector2?)d.NpcOrt:null;
   d.Gefahr=q=>BedarfFeindNahe(q,Bergdienst.GefahrRadius)||k.gefahr>0&&(q-p.ort).sqrMagnitude<25;
   d.Kann=(akteur,beruf,stufe)=>BerufKann(akteur,beruf,stufe,out _);
   d.Vorgang=()=>BerufVorgangReservieren();
   d.Xp=(akteur,beruf,xp,vorgang)=>BerufLernenEinmal(akteur,beruf,xp,vorgang);
   return d;
 }
 // Vor jedem Speichern: aktuellen Grubenstand in den Profilstand schreiben (ein Stand, keine zweite Quelle).
 public void BergSichern(){if(berg!=null&&s.berg!=null&&s.berg.version>0)s.berg.grube=JsonUtility.ToJson(berg.gb.Speichern());}
 float BergRegen(Bergdienst d){return WagenBoden!=null?Mathf.Clamp01(WagenBoden(d.Eingang).y):0f;}
 void BergTick(float dt){
   var d=berg!=null?berg:Berg;if(d==null||!g.Bruch||probe)return;
   d.Regen=BergRegen(d);d.Tick(dt);BergNpc(d,dt);
   bool aktiv=false;
   foreach(var a in d.s.arbeiter){
     if(a.phase==1||a.phase==2)aktiv=true;
     if(a.phase==3&&!a.gemeldet){a.gemeldet=true;Anstoss("info",p.ort,text:"Stollenauftrag "+(a.akteur==Spieler?"":"des Hauers ")+a.halt+" · am Eingang abholen");}
     if(a.phase==2&&a.gemeldetHalt!=a.halt){a.gemeldetHalt=a.halt;if(a.akteur==Spieler||(p.ort-d.Eingang).sqrMagnitude<900)Anstoss("info",p.ort,text:"Stollen: "+a.halt);}
     if(a.phase==1)a.gemeldetHalt="";
   }
   if(aktiv)geaendert=true;
 }
 // Der Hauer geht wirklich: Weg ueber die Wegsuche, Kollision ueber Gehe, bei Gefahr zurueck nach Hause.
 void BergNpc(Bergdienst d,float dt){
   var st=d.s;if(!st.npcBereit)return;
   var a=d.Aktiv(Bergdienst.Hauer);bool hin=a!=null&&a.phase==1;
   Vector2 ziel=hin?d.Stand:d.Heim,pos=d.NpcOrt;
   if((pos-ziel).magnitude<.4f||hin&&(pos-ziel).magnitude<Bergdienst.AmOrt-.8f){bergWeg.Clear();bergFest=0;return;}
   if(bergWeg.Count==0||(bergWegZiel-ziel).sqrMagnitude>.01f){
     bergWeg.Clear();bergWegZiel=ziel;
     if(!g.suche.Finde(pos,ziel,Offen,bergWeg)||bergWeg.Count==0){bergWeg.Clear();bergFest+=dt;if(hin&&bergFest>15){d.Pausiere(Bergdienst.Hauer,"Weg zum Eingang versperrt.");bergFest=0;}return;}
   }
   while(bergWeg.Count>0&&(bergWeg[0]-pos).sqrMagnitude<.09f)bergWeg.RemoveAt(0);
   if(bergWeg.Count==0)return;
   var neu=g.Gehe(pos,Vector2.ClampMagnitude(bergWeg[0]-pos,Mathf.Min(.18f,dt*Bergdienst.Gehtempo)),.38f,Offen,false);
   if((neu-pos).sqrMagnitude<1e-8f){bergFest+=dt;if(bergFest>15){bergWeg.Clear();if(hin)d.Pausiere(Bergdienst.Hauer,"Weg zum Eingang versperrt.");bergFest=0;}return;}
   bergFest=0;st.nx=neu.x;st.nz=neu.y;geaendert=true;
 }
 // Sucht am echten Gelaende einen Hang mit genug Ueberdeckung, freiem Vorplatz und erreichbarem Standplatz.
 bool BergHangFinden(Vector2 mittel,out Vector2 mund,out Vector2 dir,out float hoehe){
   mund=dir=Vector2.zero;hoehe=0;
   var kand=new List<KeyValuePair<float,Vector4>>();
   for(int ix=-40;ix<=40;ix++)for(int iz=-40;iz<=40;iz++){
     Vector2 q=mittel+new Vector2(ix,iz)*3f;float dist=(q-mittel).sqrMagnitude;if(dist<100)continue;
     float h0=g.Hoehe(q);
     for(int r=0;r<16;r++){
       float w=r*Mathf.PI/8;Vector2 d=new Vector2(Mathf.Sin(w),Mathf.Cos(w));
       bool passt=true;foreach(float m in new[]{4f,5f,6f,8f,10f})if(g.Hoehe(q+d*m)-(h0+Grubenbau.Hoehe)<2.3f){passt=false;break;}
       if(!passt||Mathf.Abs(g.Hoehe(q-d*1.8f)-h0)>1.2f)continue;
       kand.Add(new KeyValuePair<float,Vector4>(dist,new Vector4(q.x,q.y,d.x,d.y)));
     }
   }
   kand.Sort((a,b)=>a.Key.CompareTo(b.Key));
   var weg=new List<Vector2>();int versuche=0;
   foreach(var c in kand){
     if(versuche++>60)break;
     Vector2 q=new Vector2(c.Value.x,c.Value.y),d=new Vector2(c.Value.z,c.Value.w),stand=q-d*1.8f;
     if(!g.Frei(q-d*.8f,.6f,Offen,true)||!g.Frei(stand,.38f,Offen,true)||Wasserreise.Tiefe(g,stand)>.02f||Wasserreise.Tiefe(g,q)>.02f)continue;
     if(!Siedlungen.WirtschaftPlatzFrei(this,q,3f)||!Siedlungen.WirtschaftPlatzFrei(this,stand,1.4f))continue;
     bool anAnker=false;foreach(var schrein in g.shrines)if(schrein!=null&&(schrein.P-q).sqrMagnitude<16){anAnker=true;break;}if(anAnker)continue;
     weg.Clear();if(!g.suche.FindeBreit(mittel,stand,Offen,.36f,weg)||weg.Count<2||Vector2.Distance(weg[weg.Count-1],stand)>2.7f)continue;
     mund=q;dir=d;hoehe=g.Hoehe(q);return true;
   }
   return false;
 }
 public bool BergEinrichten(out string grund){
   grund="";
   if(!BergMoeglich){grund="Dorfwirtschaft zuerst beginnen.";return false;}
   if(BergStandDaten!=null){grund="Der Stollen besteht schon.";return false;}
   if(!MarktOrt(0)){grund="Kein Markt in der Nähe.";return false;}
   Vector2 mittel=MarktPosition(0);Vector2 mund,dir;float hoehe;
   if(!BergHangFinden(mittel,out mund,out dir,out hoehe)){grund="Kein passender, erreichbarer Hang gefunden.";return false;}
   var gb=new Grubenbau();gb.Neu(s.weltsaat>0?s.weltsaat:s.seed,mund,hoehe,dir,null);
   var st=new BergStand{version=Bergdienst.Version,saat=s.weltsaat,leih=Bergdienst.LeihStart,gidFolge=100,ex=mund.x,ez=mund.y,hoehe=hoehe,rx=dir.x,rz=dir.y};
   Vector2 heim=g.Nahe(mittel+new Vector2(3,3),.38f,Offen,mittel,22);var weg=new List<Vector2>();
   if(g.Frei(heim,.38f,Offen,true)&&g.suche.Finde(heim,mund-dir*1.8f,Offen,weg)&&weg.Count>0){st.hx=st.nx=heim.x;st.hz=st.nz=heim.y;st.npcBereit=true;}
   if(!Bergdienst.Anlegen(Wirtschaft.buch)){grund="Stollenlager nicht anlegbar.";return false;}
   st.grube=JsonUtility.ToJson(gb.Speichern());
   s.berg=st;berg=null;bergFehler=false;geaendert=true;return true;
 }
}

// Bedienung am Stolleneingang ueber das bestehende Hinweis-Menue (Aufruf aus WirtschaftHinweis).
public partial class Ablauf {
 float bergKlick;int bergArt=1,bergMenge=2,bergStoff=1,bergHolz=2,bergEigene=0,bergLeih=1,bergFront;
 bool BergKnopf(string text,float x,float y,float breite=315,float hoehe=32){
  if(!u.Knopf(text,x,y,breite,hoehe))return false;
  if(Time.unscaledTime<bergKlick)return false;
  bergKlick=Time.unscaledTime+.25f;return true;
 }
 // Höhe folgt dem Inhalt: Zustand der Arbeiter, abholbares Ergebnis und Auftragswahl
 float BergHoehe(BergArbeiter mein,BergArbeiter hauer,Bergdienst d){
  float h=52;
  if(mein!=null){h+=58;if(mein.halt.IndexOf("holz",StringComparison.OrdinalIgnoreCase)>=0||mein.halt.IndexOf("werkzeug",StringComparison.OrdinalIgnoreCase)>=0)h+=36;}
  if(hauer!=null)h+=58;
  if(d.AbholbarAnzahl>0){h+=44;foreach(var a in d.s.arbeiter)if(a.phase==3)h+=20;}
  if(mein==null||hauer==null&&d.s.npcBereit)h+=262;
  return h;
 }
 void BergHinweis(){
  var f=fahrt;if(f==null||!f.BergMoeglich)return;
  float x,y;
  if(f.BergStandDaten==null){
   if(f.MarktOrt(0)&&(f.p.ort-f.MarktPosition(0)).sqrMagnitude<64){
    if(Handlung("Stollen am Hang einrichten")){
     string grund;
     if(f.BergEinrichten(out grund)){Melde("Stolleneingang am Hang eingerichtet.");Speichern();}else Melde(grund);
    }
   }
   return;
  }
  var d=f.Berg;if(d==null||(f.p.ort-d.Stand).magnitude>Bergdienst.AmOrt+1.5f)return;
  var w=f.Wirtschaft.buch;var mein=d.Aktiv("spieler");var hauer=d.Aktiv(Bergdienst.Hauer);
  Ortstafel(340,BergHoehe(mein,hauer,d),out x,out y,"Stolleneingang");y-=24;
  u.Wort("Tasche: "+w.Frei("spieler","holz")+" Holz · "+w.Frei("spieler","werkzeug")+" Hacken · Leihhacken im Lager "+d.s.leih,x+13,y+38,13,Druck.Text,0,0,0,1,314);
  float yy=y+62;
  if(mein!=null){
   u.Wort("Du: "+d.Status(mein),x+13,yy,13,Druck.Gold);yy+=22;
   if(mein.phase==1){if(BergKnopf("Pause",x+12,yy,150)){d.Pausiere("spieler","Pause");Speichern();}}
   else if(BergKnopf("Fortsetzen",x+12,yy,150)){string m=d.Fortsetzen("spieler");if(m!="")Melde(m);else Speichern();}
   if(BergKnopf("Abbrechen",x+177,yy,150)){string m=d.Abbrechen("spieler");if(m!="")Melde(m);else Speichern();}
   yy+=36;
   if(mein.halt.IndexOf("holz",StringComparison.OrdinalIgnoreCase)>=0||mein.halt.IndexOf("werkzeug",StringComparison.OrdinalIgnoreCase)>=0){
    if(BergKnopf("2 Holz nachlegen",x+12,yy,150)){string m=d.Nachlegen("spieler",2,0,0);if(m!="")Melde(m);else Speichern();}
    if(BergKnopf("1 Leihhacke",x+177,yy,150)){string m=d.Nachlegen("spieler",0,0,1);if(m!="")Melde(m);else Speichern();}
    yy+=36;
   }
  }
  if(hauer!=null){
   u.Wort("Hauer: "+d.Status(hauer),x+13,yy,13,Druck.Gold);yy+=22;
   if(hauer.phase==2&&BergKnopf("Hauer weiterschicken",x+12,yy,150)){string m=d.Fortsetzen(Bergdienst.Hauer);if(m!="")Melde(m);else Speichern();}
   if(BergKnopf("Hauer abbrechen",x+177,yy,150)){string m=d.Abbrechen(Bergdienst.Hauer);if(m!="")Melde(m);else Speichern();}
   yy+=36;
  }
  if(d.AbholbarAnzahl>0){
   foreach(var a in d.s.arbeiter)if(a.phase==3){u.Wort((a.akteur=="spieler"?"Ergebnis: ":"Hauer: ")+d.Ergebnistext(a),x+13,yy,13,Druck.Text);yy+=20;}
   if(BergKnopf("Ergebnis abholen",x+12,yy,315,36)){string m=d.Abholen();if(m!="")Melde(m);else{Melde("Ergebnis in die Tasche gelegt.");Speichern();}}
   yy+=44;
  }
  if(mein!=null&&(hauer!=null||!d.s.npcBereit))return;
  string[] arten={"Vortrieb","Erz abbauen","Abzweig"};
  if(BergKnopf("Auftrag: "+arten[bergArt-1],x+12,yy)){bergArt=bergArt%3+1;bergMenge=bergArt==3?1:Mathf.Clamp(Mathf.Abs(bergMenge),1,bergArt==1?6:4);}
  yy+=36;
  if(bergArt==3){if(BergKnopf("Richtung: "+(bergMenge>0?"rechts":"links"),x+12,yy))bergMenge=-bergMenge;}
  else if(BergKnopf((bergArt==1?"Meter: ":"Einheiten: ")+bergMenge,x+12,yy))bergMenge=bergMenge%(bergArt==1?6:4)+1;
  yy+=36;
  if(bergArt==2){if(BergKnopf("Erz: "+Bergdienst.StoffName[bergStoff],x+12,yy))bergStoff=bergStoff%5+1;yy+=36;}
  else{if(BergKnopf("Front: "+bergFront,x+12,yy))bergFront=(bergFront+1)%Mathf.Max(1,d.gb.FrontAnzahl);yy+=36;}
  if(BergKnopf("Stützholz mitgeben: "+bergHolz,x+12,yy))bergHolz=(bergHolz+1)%(Bergdienst.HolzMax+1);
  yy+=36;
  if(BergKnopf("Eigene Spitzhacken: "+bergEigene,x+12,yy))bergEigene=(bergEigene+1)%(Mathf.Min(Bergdienst.HackenMax,w.Frei("spieler","werkzeug"))+1);
  yy+=36;
  if(BergKnopf("Leihhacken: "+bergLeih,x+12,yy))bergLeih=(bergLeih+1)%(Mathf.Min(Bergdienst.LeihMax,d.s.leih)+1);
  yy+=40;
  if(mein==null&&BergKnopf("Selbst arbeiten",x+12,yy,150,38)){
   string m=d.Beauftragen("spieler",bergArt,bergMenge,bergFront,bergStoff,bergHolz,bergEigene,bergLeih);if(m!="")Melde(m);else Speichern();
  }
  if(hauer==null&&d.s.npcBereit&&BergKnopf("Hauer beauftragen",x+177,yy,150,38)){
   string m=d.Beauftragen(Bergdienst.Hauer,bergArt,bergMenge,bergFront,bergStoff,bergHolz,bergEigene,bergLeih);if(m!="")Melde(m);else Speichern();
  }
 }
}
}
