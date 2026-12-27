using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// C10: Bedürfnisse, Beziehungen und Erinnerungen der vorhandenen Dorfbewohner.
// Es entsteht keine zweite Person: Ort, Beruf, Bett und Konto bleiben bei Fachperson,
// SchmiedPerson, WirtPerson, WirtschaftsDorf und Vorortkraft. Hier liegt nur, was bisher fehlte.
// Der Stand wird als eigener Text im Spielstand geführt; ältere Stände haben ihn nicht und beginnen leer.
[Serializable] public sealed class DorfPerson {
 public string id,grund,partner;
 public float hunger=20,durst=15,muede=10,kaelte,warte,rede;
 // Geführter Gang: zweck siehe Dorfzweck, stufe 0 frei, 1 hin, 2 dort, 3 zurück.
 public int zweck,stufe,index,versuche;
 public float zielX,zielZ,heimX,heimZ,bis,stillstand,blickX,blickZ;
 public bool arbeitOffen;
 public float tuch;public int flicken;public bool tuchNeu; // Berufskleidung, siehe Berufsstand.cs
 public List<Vector2> weg=new List<Vector2>();
 public Vector2 Ziel=>new Vector2(zielX,zielZ);public Vector2 Heim=>new Vector2(heimX,heimZ);public Vector2 Blick=>new Vector2(blickX,blickZ);
}
[Serializable] public sealed class DorfBindung {public string a,b;public int wert,gespraeche;public float zuletzt;}
[Serializable] public sealed class DorfErinnerung {
 public string wer,ueber,was,quelle,schluessel; // quelle leer = selbst erlebt, sonst wer davon erzählt hat
 public int wert;public float zeit;
}
[Serializable] public sealed class DorfStand {
 public int version=1;public float takt;public int naechster;
 public List<DorfPerson> leute=new List<DorfPerson>();
 public List<DorfBindung> bindungen=new List<DorfBindung>();
 public List<DorfErinnerung> erinnerungen=new List<DorfErinnerung>();
 // Zuletzt gesehener Zustand der Häuser und Betriebe, damit nur eine neue Beschädigung auffällt.
 public float[] hausLast=new float[0];public bool muehleDefekt;
}
public static class Dorfzweck {
 public const int Essen=1,Trinken=2,Pause=3,Schutz=4,Waerme=5,Flucht=6,Hilfe=7,Gespraech=8,Beistand=9,Suche=10,Ausweichen=11,Nachtruhe=12,Nachsehen=13,Abwehr=14,Loeschen=15,Richten=16,Nachfragen=17;
 static readonly string[] namen={"frei","isst","trinkt","macht Pause","sucht Schutz vor dem Wetter","wärmt sich am Feuer","flieht","holt Hilfe","unterhält sich","steht einem Verletzten bei","sucht eine vermisste Person","macht Platz","ruht über Nacht","sieht nach dem Schaden","stellt sich dem Angreifer","löscht den Brand","behebt einen Schaden","fragt nach und bittet um Hilfe"};
 public static string Name(int z)=>z>=0&&z<namen.Length?namen[z]:"";
 // Diese Gründe dürfen Arbeit und laufende Wege unterbrechen.
 public static bool Dringend(int z)=>z==Flucht||z==Hilfe||z==Abwehr||z==Beistand;
}
public sealed partial class Chronik {public string dorfleben;}
public partial class Fahrt {
 public const string VesperPerson="glockenbruch.vesper";
 public DorfStand Dorf{get;private set;}
 public bool DorfSpeicherOk{get;private set;}=true;
 // Von der Szene geliefert; ohne Anschluss gilt trockenes, mildes Wetter und freier Himmel.
 public Func<Vector4> DorfWetter; // Regen, Temperatur, Bewölkung, Wind
 public Func<Vector2,float> DorfHimmel; // 1 offen, 0 überdacht
 public Func<Vector2,float> DorfHitze; // Hitze brennender Stoffe

 void DorfLaden(){
  DorfSpeicherOk=true;Dorf=new DorfStand();if(s==null||string.IsNullOrEmpty(s.dorfleben))return;
  DorfStand d=null;try{d=JsonUtility.FromJson<DorfStand>(s.dorfleben);}catch(Exception){}
  if(!DorfGueltig(d)){DorfSpeicherOk=false;Ablauf.Log("Dorfleben nicht lesbar; der gespeicherte Text bleibt erhalten.");return;}
  Dorf=d;
 }
 public void DorfSichern(){if(DorfSpeicherOk&&Dorf!=null&&Dorf.leute.Count>0)s.dorfleben=JsonUtility.ToJson(Dorf);}
 static bool DorfZahl(float a,float min,float max)=>!float.IsNaN(a)&&!float.IsInfinity(a)&&a>=min&&a<=max;
 public static bool DorfGueltig(DorfStand d){
  if(d==null||d.version!=1||d.leute==null||d.bindungen==null||d.erinnerungen==null||d.leute.Count>16||d.bindungen.Count>128||d.erinnerungen.Count>512)return false;
  var ids=new HashSet<string>();
  foreach(var a in d.leute){
   if(a==null||!DorfBekannt(a.id)||!ids.Add(a.id)||a.weg==null||a.weg.Count>4096||a.index<0||a.index>a.weg.Count||a.zweck<0||a.zweck>Dorfzweck.Nachfragen||a.stufe<0||a.stufe>3||(a.zweck==0)!=(a.stufe==0))return false;
   if(!DorfZahl(a.hunger,0,100)||!DorfZahl(a.durst,0,100)||!DorfZahl(a.muede,0,100)||!DorfZahl(a.kaelte,0,100)||!DorfZahl(a.bis,0,1e9f)||!DorfZahl(a.warte,0,1e6f)||!DorfZahl(a.rede,0,1e9f)||!DorfZahl(a.stillstand,0,1e6f)||!ZunftGueltig(a))return false;
   foreach(var q in a.weg)if(!SiedlungsPunktGueltig(q))return false;if(!SiedlungsPunktGueltig(a.Ziel)||!SiedlungsPunktGueltig(a.Heim)||!SiedlungsPunktGueltig(a.Blick))return false;
  }
  foreach(var b in d.bindungen)if(b==null||string.IsNullOrEmpty(b.a)||string.IsNullOrEmpty(b.b)||b.wert<-100||b.wert>100)return false;
  foreach(var e in d.erinnerungen)if(e==null||string.IsNullOrEmpty(e.wer)||string.IsNullOrEmpty(e.was)||!DorfZahl(e.zeit,0,1e9f))return false;
  if(d.hausLast==null)d.hausLast=new float[0];return true;
 }

 // ------------------------------------------------ Wer lebt hier
 static readonly string[] dorfIds={MuellerPerson,BaeckerPerson,FeldPerson,SchmiedPerson.Id,WirtPerson.Id,Vorortkraft.Id,VesperPerson,WegmacherPerson,BrueckenbauerPerson,SchneiderPerson};
 public static bool DorfBekannt(string id)=>Array.IndexOf(dorfIds,id)>=0;
 public static string DorfName(string id)=>id==MuellerPerson?"Müller":id==BaeckerPerson?"Bäcker":id==FeldPerson?"Feldkraft":id==SchmiedPerson.Id?"Schmied":id==WirtPerson.Id?"Wirt":id==Vorortkraft.Id?"Lagermeister":id==VesperPerson?"Vesper":id==WegmacherPerson?"Wegmacher":id==BrueckenbauerPerson?"Brückenbauer":id==SchneiderPerson?"Schneider":id=="spieler"?"du":Klartext.Person(id);
 public Vector2? DorfOrt(string id){
  if(!g.Bruch)return null;
  if(id==VesperPerson)return g.shrines!=null&&g.shrines.Length>8?(Vector2?)g.shrines[8].P:null;
  if(id=="spieler")return p.ort;
  if(Bote!=null&&Bote.akteur==id&&Bote.phase!=3)return Bote.ort;
  if(id==FeldPerson)return Wirtschaft!=null&&Wirtschaft.npcBereit?(Vector2?)Wirtschaft.NpcOrt:null;
  if(id==SchmiedPerson.Id)return Schmied==null?null:(Vector2?)Schmied.Ort;
  if(id==WirtPerson.Id)return Wirt==null||Wirt.gebiet!=g.id?null:(Vector2?)Wirt.Ort;
  if(id==Vorortkraft.Id)return VorortPerson==null||VorortPerson.hp<=0?null:(Vector2?)VorortPerson.Ort;
  if(WegfachVon(id) is Wegfach weg)return weg.Ort;
  var f=WirtschaftFach(id);return f==null?null:(Vector2?)f.Ort;
 }
 public Vector2? DorfArbeitsort(string id){
  if(id==FeldPerson){var e=SiedlungsEinzugFeldkraft();return e!=null?(Vector2?)e.Heim:Wirtschaft!=null&&Wirtschaft.npcBereit?(Vector2?)Wirtschaft.NpcOrt:null;}
  if(id==SchmiedPerson.Id)return Schmied?.Arbeitsort;if(id==WirtPerson.Id)return Wirt==null?null:Wirt.haus!=0?(Vector2?)Wirt.Arbeitsort:Wirt.Ort;
  if(id==Vorortkraft.Id)return VorortPerson?.Arbeitsort;if(id==VesperPerson)return DorfOrt(id);if(WegfachVon(id) is Wegfach weg)return weg.Arbeitsort;return WirtschaftFach(id)?.Arbeitsort;
 }
 public Siedlungsbau DorfHaus(string id){
  if(id==FeldPerson){var e=SiedlungsEinzugFeldkraft();return e==null?null:SiedlungsHaus(Siedlungen.FuerGebiet(s,g.id),e.haus);}
  if(id==SchmiedPerson.Id)return Schmied==null||Schmied.haus==0?null:SiedlungsHaus(SiedlungId(Schmied.siedlung),Schmied.haus);
  if(id==WirtPerson.Id)return Wirt==null||Wirt.haus==0?null:SiedlungsHaus(SiedlungId(Wirt.siedlung),Wirt.haus);
  var f=WirtschaftFach(id);return f==null||f.haus==0?null:SiedlungsHaus(SiedlungId(f.siedlung),f.haus);
 }
 public bool DorfSchlaeft(string id){
  if(id==FeldPerson){var e=SiedlungsEinzugFeldkraft();return e!=null&&e.status==2;}
  if(id==SchmiedPerson.Id)return Schmied!=null&&Schmied.status==2;if(id==WirtPerson.Id)return Wirt!=null&&Wirt.status==2;
  var f=WirtschaftFach(id);return f!=null&&f.phase==4;
 }
 // Darf das Dorfleben die Person jetzt übernehmen? Wege des Auftraggebers und Botengänge haben Vorrang.
 bool DorfUebernehmbar(string id,bool dringend){
  if(id==VesperPerson||Bote!=null&&Bote.akteur==id&&Bote.phase!=3||fachBotenRueck==id||DorfSchlaeft(id))return false;
  var v=AktuelleBerufsaktion;if(!dringend&&v!=null&&v.akteur==id&&v.phase==1)return false;
  if(id==FeldPerson){
   var bau=AktuelleBaustelle;if(Wirtschaft==null||!Wirtschaft.npcBereit||PersonenGangAktiv||SiedlungsEinzugBeschaeftigt())return false;
   return dringend||bau==null||bau.status!=1&&bau.status!=2&&bau.status!=5;
  }
  if(id==SchmiedPerson.Id)return Schmied!=null&&(Schmied.status==0||Schmied.status==4);
  if(id==WirtPerson.Id)return Wirt!=null&&(Wirt.status==0||Wirt.status==4);
  if(id==Vorortkraft.Id)return VorortPerson!=null&&VorortPerson.hp>0;if(WegfachVon(id)!=null)return true;
  var f=WirtschaftFach(id);return f!=null&&f.hp>0&&(f.phase==0||dringend&&(f.phase==1||f.phase==2));
 }
 internal void DorfSetze(string id,Vector2 q){
  if(id==FeldPerson){Wirtschaft.npcX=q.x;Wirtschaft.npcZ=q.y;}
  else if(id==SchmiedPerson.Id){Schmied.x=q.x;Schmied.z=q.y;}
  else if(id==WirtPerson.Id){Wirt.x=q.x;Wirt.z=q.y;}
  else if(id==Vorortkraft.Id){VorortPerson.x=q.x;VorortPerson.z=q.y;}
  else if(WegfachVon(id) is Wegfach weg){weg.x=q.x;weg.z=q.y;}
  else{var f=WirtschaftFach(id);if(f==null)return;f.x=q.x;f.z=q.y;}
  geaendert=true;
 }
 public DorfPerson DorfPersonVon(string id){if(Dorf!=null)foreach(var a in Dorf.leute)if(a.id==id)return a;return null;}
 // Während eines geführten Gangs pausieren die älteren Einzelabläufe der Person.
 public bool DorfFuehrt(string id){var a=DorfPersonVon(id);return a!=null&&a.stufe>0;}
 public bool DorfGeht(string id,out Vector2 blick){
  blick=default;var a=DorfPersonVon(id);if(a==null||a.stufe==0)return false;var ort=DorfOrt(id);if(!ort.HasValue)return false;
  bool geht=(a.stufe==1||a.stufe==3)&&a.index<a.weg.Count&&a.stillstand<.25f;
  blick=geht?a.weg[a.index]-ort.Value:DorfZueinander(a,ort.Value,a.Blick-ort.Value);return geht;
 }

 // ------------------------------------------------ Uhr
 // Bis zur gemeinsamen Uhr gilt die vorhandene Tierzeit: 300 s je Tag, Nacht zwischen Phase .65 und .95.
 public float DorfStunde=>Mathf.Repeat((k.zeit/TalfaunaTal.TagLaenge+.5f)*24f,24f);
 public bool DorfNacht{get{float x=Mathf.Repeat(k.zeit/TalfaunaTal.TagLaenge+.25f,1f);return x>=.65f&&x<.95f;}}
 public bool DorfFeierabend{get{float h=DorfStunde;return h>=19.2f&&!DorfNacht;}}
 // Versetzte Pausen: Mühle und Backstube stehen nicht gleichzeitig still.
 static float DorfPausenzeit(string id){int i=Array.IndexOf(dorfIds,id);return 14f+.55f*Mathf.Max(0,i);}
 public bool DorfPausiert(string id){float h=DorfStunde,a=DorfPausenzeit(id);return h>=a&&h<a+.9f;}
 public bool DorfArbeitszeit(string id)=>!DorfNacht&&!DorfFeierabend&&!DorfPausiert(id);

 // ------------------------------------------------ Bedürfnisse
 public float DorfHunger(string id){var f=WirtschaftFach(id);if(f!=null)return f.hunger;var a=DorfPersonVon(id);return a?.hunger??0;}
 void DorfBeduerfnisse(DorfPerson a,Vector2 ort,float dt,Vector4 wetter,float himmel){
  float tag=dt/TalfaunaTal.TagLaenge;bool schlaeft=DorfSchlaeft(a.id)||a.zweck==Dorfzweck.Nachtruhe&&a.stufe==2;
  if(WirtschaftFach(a.id)==null&&a.id!=VesperPerson)a.hunger=Mathf.Clamp(a.hunger+45*tag*(schlaeft?.4f:1),0,100);
  a.durst=Mathf.Clamp(a.durst+75*tag*(schlaeft?.4f:1),0,100);
  bool ruht=a.stufe==2&&(a.zweck==Dorfzweck.Pause||a.zweck==Dorfzweck.Essen||a.zweck==Dorfzweck.Waerme);
  var v=AktuelleBerufsaktion;bool arbeitet=v!=null&&v.akteur==a.id&&v.phase==1;
  a.muede=Mathf.Clamp(a.muede+tag*(schlaeft?-330:ruht?-160:arbeitet?110:62),0,100);
  ZunftTick(a,dt,arbeitet,schlaeft,wetter.x*himmel);
  // Gefühlte Kälte: Regen auf freiem Himmel und Wind kühlen, ein nahes Feuer wärmt.
  float gefuehlt=wetter.y-6*Mathf.Clamp01(wetter.x)*himmel-.5f*Mathf.Max(0,wetter.w-3)*himmel;
  float ziel=DorfAmFeuer(ort,3.2f)?0:Mathf.Clamp((9-gefuehlt)*8,0,100);
  a.kaelte=Mathf.Clamp(Mathf.MoveTowards(a.kaelte,ziel,dt*(ziel<a.kaelte?6:1.6f)),0,100);
 }
 bool DorfAmFeuer(Vector2 q,float weite){var o=g.Feuerstellen;if(o!=null)foreach(var f in o)if((f-q).sqrMagnitude<weite*weite)return true;return false;}
 bool DorfMahlMoeglich(DorfPerson a){var w=Wirtschaft?.buch;return w!=null&&(w.Akt(a.id)!=null&&w.Frei(a.id,"brot")>0||w.Frei("dorf.haushalt","brot")>0||w.Frei("dorf.baecker","brot")>0);}
 // Eine Mahlzeit kostet immer echtes Brot aus einem vorhandenen Bestand.
 bool DorfMahl(DorfPerson a){
  var w=Wirtschaft?.buch;if(w==null)return false;var fach=WirtschaftFach(a.id);if(fach!=null)return FachMahl(fach);
  string konto=null;bool eigen=w.Akt(a.id)!=null;
  if(eigen&&w.Frei(a.id,"brot")>0)konto=a.id;
  else if(eigen&&a.id!=WirtPerson.Id&&w.Geld(a.id)>=w.Preis(0,"brot")&&w.Kaufen(a.id,"dorf.baecker","brot",1))konto=a.id;
  else if(w.Frei("dorf.haushalt","brot")>0||w.Kaufen("dorf.haushalt","dorf.baecker","brot",1))konto="dorf.haushalt";
  if(konto==null||!w.Verbrauchen(konto,"brot",1)){a.grund="Kein Brot und keine Münzen dafür";return false;}
  if(konto==FeldPerson&&PersonenBuchbar)PersonenNotiere("mahlzeit",0,0,"brot",-1);
  a.hunger=Mathf.Max(0,a.hunger-60);a.grund=konto==a.id?"Eigenes Brot gegessen":"Brot aus dem Dorfhaushalt gegessen";geaendert=true;return true;
 }

 // ------------------------------------------------ Beziehungen und Erinnerungen
 public DorfBindung DorfBindungVon(string a,string b,bool anlegen=false){
  if(string.IsNullOrEmpty(a)||string.IsNullOrEmpty(b)||a==b||Dorf==null)return null;if(string.CompareOrdinal(a,b)>0){var t=a;a=b;b=t;}
  foreach(var x in Dorf.bindungen)if(x.a==a&&x.b==b)return x;if(!anlegen)return null;
  // Wer beruflich voneinander abhängt, kennt sich schon.
  bool Paar(string p,string q)=>a==p&&b==q||a==q&&b==p;
  int start=a=="spieler"||b=="spieler"?0:Paar(MuellerPerson,BaeckerPerson)?30:Paar(FeldPerson,MuellerPerson)?20:Paar(SchmiedPerson.Id,VesperPerson)?25:Paar(WirtPerson.Id,BaeckerPerson)?15:8;
  var n=new DorfBindung{a=a,b=b,wert=start};Dorf.bindungen.Add(n);return n;
 }
 public int DorfVerhaeltnis(string a,string b)=>DorfBindungVon(a,b)?.wert??0;
 void DorfBinden(string a,string b,int wert){var x=DorfBindungVon(a,b,true);if(x==null||wert==0)return;x.wert=Mathf.Clamp(x.wert+wert,-100,100);geaendert=true;}
 public bool DorfErinnere(string wer,string ueber,string was,int wert,string schluessel,string quelle=""){
  if(Dorf==null||!DorfBekannt(wer)||string.IsNullOrEmpty(was)||string.IsNullOrEmpty(schluessel))return false;
  foreach(var e in Dorf.erinnerungen)if(e.wer==wer&&e.schluessel==schluessel)return false;
  Dorf.erinnerungen.Add(new DorfErinnerung{wer=wer,ueber=ueber??"",was=was,wert=wert,zeit=FolgenZeit,schluessel=schluessel,quelle=quelle??""});
  // Je Person bleiben 24 Erinnerungen; die schwächste ältere geht zuerst.
  int zahl=0,weg=-1;for(int i=0;i<Dorf.erinnerungen.Count;i++){var e=Dorf.erinnerungen[i];if(e.wer!=wer)continue;zahl++;if(i<Dorf.erinnerungen.Count-1&&(weg<0||Mathf.Abs(e.wert)<Mathf.Abs(Dorf.erinnerungen[weg].wert)))weg=i;}
  if(zahl>24&&weg>=0)Dorf.erinnerungen.RemoveAt(weg);
  // Gehörtes wiegt halb so viel wie selbst Erlebtes.
  if(!string.IsNullOrEmpty(ueber)&&wert!=0)DorfBinden(wer,ueber,string.IsNullOrEmpty(quelle)?wert:wert/2);geaendert=true;return true;
 }
 public List<DorfErinnerung> DorfErinnerungenVon(string wer,string ueber=null){var r=new List<DorfErinnerung>();if(Dorf!=null)foreach(var e in Dorf.erinnerungen)if(e.wer==wer&&(ueber==null||e.ueber==ueber))r.Add(e);return r;}
}
}
