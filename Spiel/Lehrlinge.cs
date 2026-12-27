using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Lehrlinge und Gesellen an den Plätzen der Dorfkette (Z68). Jeder ist eine eigene Person mit Konto, Essen, Weg und Erfahrung.
// Gelernt wird nur, während der Meister wirklich arbeitet. Hilfe bringt nur, wer am Platz steht und in den letzten Tagen gegessen hat.
[Serializable] public sealed class KettenLehrling {
 public string name="";public int platz,seit,zuhause=-1;public float geuebt,heute,gesamt;public bool geselle;public KettenPerson a=new KettenPerson(); // zuhause: Buchtag der Heimkehr, -1 = im Betrieb
 [NonSerialized] public List<Vector2> versperrt; // Stellen, an denen jemand nicht vorbeikam; dort stellt sich der Lehrling nicht wieder hin
 [NonSerialized] public Vector2? stand; [NonSerialized] public int suche; // gefundener Stand; suche: nächste zu prüfende Stelle
}
public static class LehrRegel {
 public const int Hoechst=3,HoechstSpieler=5,Lehrgeld=20,GesellenStufe=2,MeisterStufe=5,Abstand=2,HungerHeim=4;public const float StundenJePunkt=2;
 public const string Vorsatz="kette.lehrling.";
 // Wo Hilfe am meisten fehlt, zuerst: Essen ist knapper als Holz und Eisen.
 public static readonly int[] Reihe={6,5,4,3,1,2,0,7,8};
 static readonly string[] namen={"Till","Ruben","Mathis","Veit","Jost","Anselm","Korbin","Lutz","Emmerich","Wendel","Kilian","Severin"};
 public static string Name(int n)=>namen[n%namen.Length];
 static readonly string[] hilft={"Stapelt Holz","Hält den Meiler dicht","Schlägt Erz klein","Schürt den Ofen","Richtet Eisen und Nägel","Lockert den Boden","Angelt neben dem Meister","Hält den Rauchtopf in Glut","Rührt die Lohe um"};
 public static string Hilft(int platz)=>hilft[platz];
 // Titel aus dem Berufsbuch: 0 Lehrling, 1 Geselle, 2 Meister.
 public static string Titel(string beruf,int rang){foreach(var z in Berufsbuch.Zeilen)if(z.StartsWith(beruf+"|",StringComparison.Ordinal)){var r=z.Split('|')[4].Split('→');return r[rang>=2?r.Length-1:Mathf.Min(rang,r.Length-1)];}return rang==0?"Lehrling":rang==1?"Geselle":"Meister";}
 public static bool Gueltig(KettenStand k){
  if(k.lehrlinge==null||k.lehrlinge.Count>KettenRegel.Anzahl||k.lehrFolge<0)return false;int belegt=0;
  foreach(var x in k.lehrlinge){var a=x?.a;if(a==null||x.platz<0||x.platz>=KettenRegel.Anzahl||(belegt&1<<x.platz)!=0||a.platz!=x.platz||a.betrieb!=KettenRegel.Betriebe[x.platz]||a.beruf!=KettenRegel.Berufe[x.platz]||a.id==null||!a.id.StartsWith(Vorsatz,StringComparison.Ordinal)||a.weg==null||a.weg.Count>2048||a.index<0||a.tat<0||a.tat>KettenTat.Helfen||a.stufe<0||a.stufe>2)return false;belegt|=1<<x.platz;
   foreach(float v in new[]{a.x,a.z,a.zielX,a.zielZ})if(!KettenRegel.Zahl(v,-10000,10000))return false;foreach(float v in new[]{x.geuebt,x.heute,x.gesamt,a.warte,a.stillstand,a.fortschritt,a.dauer})if(!KettenRegel.Zahl(v,0,100000))return false;foreach(var q in a.weg)if(!KettenRegel.Zahl(q.x,-10000,10000)||!KettenRegel.Zahl(q.y,-10000,10000))return false;}
  return true;
 }
}
public partial class Fahrt {
 [NonSerialized] public bool KetteOhneLehre; // nur für die Gegenprobe
 // Alle Personen der Kette außer dem Schmied, der zum Dorf zählt. null: nicht da.
 int KetteZahl=>KettenRegel.Anzahl+dkette.lehrlinge.Count;
 KettenPerson KetteMann(int i){if(i<KettenRegel.Anzahl)return i==KettenRegel.Schmiede||KetteFehlt(i)?null:dkette.leute[i];var x=dkette.lehrlinge[i-KettenRegel.Anzahl];return x.zuhause>=0?null:x.a;}
 public KettenLehrling KetteLehrling(int platz){if(Dorfkette!=null)foreach(var x in dkette.lehrlinge)if(x.platz==platz)return x;return null;}
 public string KetteLehrlingText(int platz){
  var x=KetteLehrling(platz);if(x==null)return "";string t=x.name+", "+LehrRegel.Titel(x.a.beruf,x.geselle?1:0);
  if(x.zuhause>=0)return t+": bei der Familie, hier gab es nichts zu essen";
  int soll=x.geselle?LehrRegel.MeisterStufe:LehrRegel.GesellenStufe,xp=BerufEintrag(x.a.id,x.a.beruf)?.xp??0;return t+": "+x.a.grund+" ("+Mathf.Min(99,100*xp/((soll-1)*BerufXpProStufe))+" % bis "+(x.geselle?"zur Meisterprüfung":"zum Gesellen")+")";
 }
 bool KetteLehrt(int platz){var m=dkette.leute[platz];return Kettenansicht.Schafft(m)&&(platz!=KettenRegel.Schmiede||m.grund!="Nicht am Amboss");}
 float KetteLehrhilfe(string betrieb){foreach(var x in dkette.lehrlinge)if(x.a.betrieb==betrieb&&x.zuhause<0&&Kettenansicht.Schafft(x.a))return x.a.hungerTage>=3?.05f:x.geselle?.25f:.1f;return 0;}
 // Eigener Stand rund um das Gerät, weder auf dem Platz des Meisters noch auf dem Abladeplatz.
 Vector2 KetteLehrstand(KettenLehrling x){
  int i=x.platz;var stand=dkette.Stand(i);if(!KetteSzene)return stand;var r=stand-dkette.Platz(i);var ab=KetteAblade(i);
  bool Gut(Vector2 q){if((q-stand).sqrMagnitude<=1.7f||(q-ab).sqrMagnitude<=1||!BotPunkt(q)||DorfBesetzt(q,.7f,x.a.id))return false;if(x.versperrt!=null)foreach(var v in x.versperrt)if((v-q).sqrMagnitude<1.2f)return false;return true;}
  if(x.stand.HasValue&&Gut(x.stand.Value))return x.stand.Value;x.stand=null;
  // Am Ufer liegt rund um den Platz Wasser: dort neben dem Meister, wohin man auch gehen kann.
  if(i==KettenRegel.Fischer)return Neben();if(x.suche>0)return Neben();
  foreach(float w in new[]{75f,-75f,105f,-105f,50f,-50f,140f,-140f,180f}){float b=w*Mathf.Deg2Rad,c=Mathf.Cos(b),s0=Mathf.Sin(b);var q=dkette.Platz(i)+new Vector2(r.x*c-r.y*s0,r.x*s0+r.y*c);if(Gut(q)){x.stand=q;return q;}}
  return Neben();
  // Höchstens vier Stellen je Schritt; solange suche über 0 steht, ist noch nichts entschieden.
  Vector2 Neben(){for(int n=0;n<4;n++){int j=x.suche;if(j>=64){x.suche=0;return stand;}x.suche=j+1;var q=stand+Richtung(j%16*Mathf.PI/8)*(1.45f+.5f*(j/16));if(Gut(q)&&BotDirekt(stand,q)){x.suche=0;x.stand=q;return q;}}return stand;}
 }
 // Kommt jemand am Lehrling nicht vorbei, sucht der sich einen anderen Platz und meidet die Stelle.
 void KetteLehrlingWeicht(Vector2 sperre,string wer){
  if(Dorfkette==null)return;foreach(var x in dkette.lehrlinge){var a=x.a;if(a.id==wer||x.zuhause>=0||a.tat!=KettenTat.Helfen||a.stufe!=2||(a.Ort-sperre).sqrMagnitude>.01f)continue;
   (x.versperrt??=new List<Vector2>()).Add(a.Ort);x.stand=null;if(x.versperrt.Count>6)x.versperrt.RemoveAt(0);KetteFrei(a,0,"Macht Platz");return;}
 }
 // Wer im Haus war, tritt erst heraus, wenn dort niemand steht.
 bool KetteTuerFrei(KettenPerson a)=>!KetteSzene||dkette.lehrlinge.Count==0||!KetteSteht(a.Ort,.72f,a.id);
 void KetteLehrlingTick(KettenLehrling x,float dt,float h,Vector4 wetter){
  if(x.zuhause>=0)return;var a=x.a;bool nacht=Weltzeit.IstNacht(k.zeit),sturm=wetter.x>.85f||wetter.z>.75f||wetter.w>13;
  if(a.tat!=KettenTat.Flucht&&KetteSzene&&DorfFeind(a.Ort,8.5f)!=null&&KetteStart(a,KettenTat.Flucht,KetteLehrstand(x),"Ein Gegner ist in der Nähe"))return;
  if(a.stufe==1){
   if(KetteGeht(a,dt)){a.stufe=2;a.dauer=0;if(a.tat==KettenTat.Flucht)a.warte=8;}
   else if(a.versuche>=5)KetteFrei(a,6,"Weg versperrt");
   return;
  }
  if(a.stufe==2){
   if(a.tat==KettenTat.Ruhe){if(!nacht&&!sturm&&KetteTuerFrei(a))KetteFrei(a,.5f,"");return;}
   if(a.tat==KettenTat.Flucht){a.warte=Mathf.Max(0,a.warte-dt);if(a.warte<=0&&KetteTuerFrei(a))KetteFrei(a,1,"");return;}
   if(nacht||sturm){KetteFrei(a,.2f,"");return;}
   bool lehrt=KetteLehrt(a.platz);a.dauer=lehrt?1:0;a.grund=lehrt?LehrRegel.Hilft(a.platz):"Wartet auf den Meister";if(!lehrt)return;
   x.heute+=h;x.gesamt+=h;x.geuebt+=h;while(x.geuebt>=LehrRegel.StundenJePunkt){x.geuebt-=LehrRegel.StundenJePunkt;BerufLernen(a.id,a.beruf,1);}
   return;
  }
  if((a.warte-=dt)>0)return;a.warte=0;var hin=KetteLehrstand(x);if(x.suche>0)return;
  if(nacht||sturm){if(!KetteStart(a,KettenTat.Ruhe,hin,nacht?"Es ist Nacht":"Unwetter, die Arbeit ruht"))a.warte=5;return;}
  if(!KetteStart(a,KettenTat.Helfen,hin,"Geht zur Arbeit"))a.warte=4;
 }
 bool KetteHungert(){foreach(var a in dkette.leute)if(a.hungerTage>0&&!KetteFehlt(a.platz))return true;return false;}
 // Einmal je Tag. Kost zahlt der Betrieb; ein Rest Essen bleibt immer für die anderen liegen, und solange ein Meister hungert, der ganze Vorrat.
 void KetteLehrtag(){
  if(KetteOhneLehre)return;var w=KBuch;if(dkette.lehrTag<0)dkette.lehrTag=w.Tag;
  for(int i=dkette.lehrlinge.Count-1;i>=0;i--){
   var x=dkette.lehrlinge[i];var a=x.a;
   if(x.zuhause>=0){if(w.Tag-x.zuhause>=3&&KetteLehreMoeglich(a.betrieb)){x.zuhause=-1;a.hungerTage=0;KetteLehrAnkunft(a);KetteMelde(x.name+" ist zurück in der Lehre: "+KettenRegel.Ortsname[x.platz]+".");}a.essenTag=w.Tag;continue;}
   int std=Mathf.FloorToInt(Mathf.Min(x.heute,12)/(x.geselle?2:4));x.heute=0;if(std>0)w.GastArbeit(a.betrieb,std);
   bool hat=a.satt>0;foreach(var e in KetteSpeisen)hat|=w.Bestand(a.id,e)>0;
   if(!hat&&!KetteHungert())foreach(var e in KetteSpeisen){string bei=KetteSpeiseBei(e);if(w.Frei(bei,e)<6)continue;int fehlt=w.Preis(0,e)-w.Geld(a.id);if(fehlt>0&&!w.Uebertragen(a.betrieb,a.id,"",0,fehlt))continue;if(w.Kaufen(a.id,bei,e,1))break;}
   KetteEssen(a);
   if(a.hungerTage>=LehrRegel.HungerHeim){x.zuhause=w.Tag;KetteFrei(a,0,"");KetteMelde(x.name+" bekam nichts mehr zu essen und ist zur Familie zurückgegangen.");continue;}
   int stufe=Berufsstufe(a.id,a.beruf);
   if(!x.geselle&&stufe>=LehrRegel.GesellenStufe){x.geselle=true;KetteMelde(x.name+" hat ausgelernt und ist jetzt "+LehrRegel.Titel(a.beruf,1)+": "+KettenRegel.Ortsname[x.platz]+".");}
   else if(x.geselle&&stufe>=LehrRegel.MeisterStufe){
    foreach(var e in Ortswirtschaft.Waren)if(w.Frei(a.id,e)>0)w.Uebertragen(a.id,a.betrieb,e,w.Frei(a.id,e),0);if(w.Geld(a.id)>0)w.Uebertragen(a.id,a.betrieb,"",0,w.Geld(a.id));
    KetteMelde(x.name+" hat die Meisterprüfung bestanden und zieht als "+LehrRegel.Titel(a.beruf,2)+" in den Nachbarort.");dkette.lehrlinge.RemoveAt(i);dkette.lehrTag=w.Tag;dkette.meister++;}
  }
  if(dkette.lehrlinge.Count>=LehrRegel.Hoechst||w.Tag-dkette.lehrTag<LehrRegel.Abstand)return;
  foreach(int i in LehrRegel.Reihe)if(KetteLehrling(i)==null&&!KetteFehlt(i)&&KetteLehreMoeglich(KettenRegel.Betriebe[i])&&KetteLehreBeginnt(i))return;
 }
 bool KetteLehreMoeglich(string betrieb)=>KBuch.Geld(betrieb)>=60&&KBuch.Frei(Baecker,"brot")+KBuch.Frei(Baecker,"fisch")>=4;
 void KetteLehrAnkunft(KettenPerson a){var q=KetteSzene?g.Nahe(MarktPosition(0),.4f,true,MarktPosition(0)):dkette.Stand(a.platz);a.x=q.x;a.z=q.y;KetteFrei(a,1,"Kommt aus dem Dorf");}
 bool KetteLehreBeginnt(int platz){
  var w=KBuch;string id=LehrRegel.Vorsatz+dkette.lehrFolge;if(w.Akt(id)==null&&!w.Akteur(id,0,0,1,"personenkonto",id))return false;
  var x=new KettenLehrling{name=LehrRegel.Name(dkette.lehrFolge),platz=platz,seit=w.Tag};var a=x.a;a.id=id;a.platz=platz;a.betrieb=KettenRegel.Betriebe[platz];a.beruf=KettenRegel.Berufe[platz];a.essenTag=w.Tag;a.satt=1;
  dkette.lehrFolge++;dkette.lehrTag=w.Tag;KetteLehrAnkunft(a);dkette.lehrlinge.Add(x);KetteMelde(x.name+" beginnt die Lehre: "+KettenRegel.Ortsname[platz]+".");geaendert=true;return true;
 }
 // Der Spieler zahlt das Lehrgeld an den Betrieb, dann kommt der Lehrling sofort.
 public bool KetteLehrlingVermitteln(int platz){
  var w=KBuch;if(Dorfkette==null||platz<0||platz!=KetteNahePlatz()||k.gefahr>0||KetteFehlt(platz))return KetteNein("Hier geht das nicht.");
  if(KetteLehrling(platz)!=null)return KetteNein("Hier lernt schon jemand.");if(dkette.lehrlinge.Count>=LehrRegel.HoechstSpieler)return KetteNein("Mehr junge Leute hat das Dorf nicht.");
  if(Markt.muenzen<LehrRegel.Lehrgeld)return KetteNein("Das Lehrgeld beträgt "+LehrRegel.Lehrgeld+" Münzen.");
  if(!KetteTreuhand()||!w.SpielLohn(Treuhand,LehrRegel.Lehrgeld,ref Markt.muenzen))return KetteNein("Das Lehrgeld konnte nicht übergeben werden.");
  if(!w.Uebertragen(Treuhand,KettenRegel.Betriebe[platz],"",0,LehrRegel.Lehrgeld)||!KetteLehreBeginnt(platz))throw new InvalidOperationException("Lehrgeld ohne Lehrling");
  return true;
 }
}
}
