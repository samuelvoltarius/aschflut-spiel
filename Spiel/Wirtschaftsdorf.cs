using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Ein einziges Wirtschaftsbuch je Profil; das alte Marktregister behaelt
// seine Jagdwaren und ist die einzige Geldboerse der Reisenden.
[Serializable] public sealed class WirtschaftsDorf {
 public string id;public int feld;public float[] x,z;
 public Ortswirtschaft buch;public bool sichel,schaufel,brotschieber;public Fachperson[] fachleute;
 public Weidewirtschaft weide;public Ortsbild ortsbild;public AgrarErnteMangel ernteMangel;public int ernteMeldungBis;public WeideWasserVorfall wasserVorfall;public int weideNpcWasserVorgang;
 public string weideEigentuemer;public bool weideMelkeimer;public int weideSpielerWasser,weideNpcWasser,weideWasserGeschoepft,weideWasserVerbraucht,weideWasserVerloren,weideWasserTag,weideWasserHeute;public Erschoepfung.Zustand weideSpielerKraft,weideNpcKraft;
 public int feldkraftLohnId,personBuchfolge;public List<int> feldkraftOffeneLoehne;public List<PersonenBuchung> personenBuch;
 public bool npcBereit,npcSichel;public float npcX,npcZ;public Vector2 NpcOrt=>new Vector2(npcX,npcZ);
 public Vector2 Platz(int i)=>new Vector2(x[i],z[i]);
}
public partial class Fahrt {
 const string Hof="dorf.hof",Muehle="dorf.muehle",Baecker="dorf.baecker",Spieler="spieler";
 public WirtschaftsDorf Wirtschaft=>s.wirtschaftDorf;
 public bool WirtschaftAktivieren(){
   if(!g.Bruch||probe||Wirtschaft!=null||!MarktOrt(0))return false;
   Vector2 mittel=MarktPosition(0);var stellen=new List<Vector2>();
   for(int ring=0;ring<5&&stellen.Count<3;ring++)for(int j=0;j<20&&stellen.Count<3;j++){
     float a=2*Mathf.PI*j/20;float radius=7+ring*3;
     Vector2 q=mittel+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
     if(!g.Frei(q,1.4f,Offen,true)||Wasserreise.Tiefe(g,q)>.02f||!Siedlungen.WirtschaftPlatzFrei(this,q,1.4f))continue;
     bool anAnker=false;foreach(var schrein in g.shrines)if(schrein!=null&&(schrein.P-q).sqrMagnitude<9){anAnker=true;break;}if(anAnker)continue;
     bool nah=false;foreach(var t in stellen)if((t-q).sqrMagnitude<25)nah=true;if(nah)continue;
     var weg=new List<Vector2>();if(!g.suche.FindeBreit(mittel,q,Offen,.36f,weg)||weg.Count<2)continue;
     stellen.Add(q);
   }
   if(stellen.Count!=3)return false;
   var w=new Ortswirtschaft();int o=w.OrtAnlegen(MarktName(0),100);
   if(o!=0||!w.Akteur(Hof,1,o,3,"","dorf")||!w.Akteur(Muehle,2,o,1,"handmuehle","dorf")||!w.Akteur(Baecker,3,o,1,"","dorf")||!w.Akteur(Spieler,0,o,1,"",Spieler)||!w.Akteur("dorf.haushalt",0,o,2,"","dorf.haushalt")||!w.Akteur("dorf.handwerker",2,o,1,"werkstatt","dorf.handwerker"))return false;
   w.Akt(Spieler).Spieler=true;
   if(!w.WareEinbringen(Hof,"saatgut",1)||!w.WareEinbringen(Baecker,"holz",10)||!w.WareEinbringen(Muehle,"holz",2)||!w.GeldEinlegen(Muehle,10)||!w.GeldEinlegen(Baecker,40)||!w.GeldEinlegen("dorf.haushalt",30)||!w.Eroeffnen())return false;
   int feld=w.Saeen(Hof,1);if(feld==0)return false;
   // Das bestehende Dorf beginnt mit einem schon vor Reisebeginn bestellten Feld.
   w.Felder[0].Tag=-Ortswirtschaft.ReifeTage;
   s.wirtschaftDorf=new WirtschaftsDorf{id="glockenbruch.dorfwirtschaft",feld=feld,buch=w,sichel=true,schaufel=true,brotschieber=true,x=new float[3],z=new float[3]};
   for(int i=0;i<3;i++){s.wirtschaftDorf.x[i]=stellen[i].x;s.wirtschaftDorf.z[i]=stellen[i].y;}
   if(!WirtschaftNpcVorbereiten()){s.wirtschaftDorf=null;return false;}
   WirtschaftVerbinden();geaendert=true;return true;
 }
 public bool WirtschaftNpcVorbereiten(){
   var d=Wirtschaft;if(d==null||!g.Bruch||!PersonenkontoBereit())return false;if(d.npcBereit)return true;
   var feld=d.Platz(0);for(int i=0;i<16;i++){
     float a=2*Mathf.PI*i/16;Vector2 q=feld+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*1.35f;
     if((q-p.ort).sqrMagnitude<1||!g.Frei(q,.34f,Offen,true)||Wasserreise.Tiefe(g,q)>.02f||!g.Direkt(q,feld,.34f,Offen))continue;
     d.npcX=q.x;d.npcZ=q.y;d.npcBereit=true;d.npcSichel=true;geaendert=true;return true;
   }
   return false;
 }
 bool WirtschaftNpcSicher(){if(Wirtschaft==null||!Wirtschaft.npcBereit)return false;foreach(var gegner in k.gegner)if(gegner!=null&&gegner.hp>0&&(gegner.ort-Wirtschaft.NpcOrt).sqrMagnitude<36)return false;return true;}
 public bool WirtschaftNpcStart(){var d=Wirtschaft;if(SiedlungsEinzugBeschaeftigt()||PersonenGangAktiv)return false;if(AktuelleBaustelle!=null&&(AktuelleBaustelle.status==1||AktuelleBaustelle.status==2||AktuelleBaustelle.status==5))return false;if(d==null||!g.Bruch||!d.npcBereit||k.gefahr>0||(Bote!=null&&Bote.akteur=="dorf.feldkraft"&&Bote.phase!=3)||(p.ort-d.Platz(0)).sqrMagnitude>16)return false;
   if(!d.buch.KannErnten(Hof,d.feld))return false;
   return BerufsaktionStart("dorf.feldkraft",d.id,"ackerbauer","ernten","sichel",d.Platz(0),6);}
 public void WirtschaftVerbinden(){
   if(Wirtschaft==null||Wirtschaft.buch==null||string.IsNullOrEmpty(Wirtschaft.id))return;
   PersonenkontoBereit();PersonenAlteErntePruefen();WirtschaftFachVorbereiten();SchenkeNpcKonto=id=>id=="dorf.feldkraft"?"dorf.feldkraft":null;
   Wirtschaft.buch.BerufsFreigabe=(akteur,beruf,stufe)=>BerufKann(akteur,beruf,stufe,out _);
   BerufsPruefung=BerufKann;
   Wirtschaft.buch.PreisZuschlag=(ort,ware)=>AgrarPreisZuschlag(ort,ware);
   WirtschaftNebenbetriebeVerbinden();
   BerufsAkteurPosition=akteur=>akteur=="dorf.feldkraft"&&g.Bruch&&Wirtschaft.npcBereit?(Vector2?)Wirtschaft.NpcOrt:WirtschaftFachPosition(akteur);
   NpcOrt=akteur=>akteur=="dorf.feldkraft"&&g.Bruch&&Wirtschaft!=null&&Wirtschaft.npcBereit?(Vector2?)Wirtschaft.NpcOrt:WirtschaftFachPosition(akteur);
   BerufsWerkzeug=(akteur,werkzeug)=>WeideWerkzeug(akteur,werkzeug)||WirtschaftFachWerkzeug(akteur,werkzeug)|| (akteur=="dorf.feldkraft"?werkzeug=="sichel"&&Wirtschaft.npcSichel&&WirtschaftNpcSicher()&&!PersonenGangAktiv&&PersonenLohnPlatz&&(Bote==null||Bote.akteur!="dorf.feldkraft"||Bote.phase==3):akteur==Spieler&&(werkzeug=="sichel"&&Wirtschaft.sichel||werkzeug=="mehlschaufel"&&Wirtschaft.schaufel||werkzeug=="brotschieber"&&Wirtschaft.brotschieber));
   BerufsArbeitsplatz=v=>WeideArbeitsplatz(v)||g.Bruch&&v.ortId==Wirtschaft.id&&Wirtschaft.x!=null&&Wirtschaft.z!=null&&Wirtschaft.x.Length==3&&Wirtschaft.z.Length==3&&
     (v.aktion=="ernten"&&v.rolle=="ackerbauer"&&v.werkzeug=="sichel"&&v.Anker==Wirtschaft.Platz(0)||v.aktion=="mahlen"&&v.rolle=="mueller"&&v.werkzeug=="mehlschaufel"&&v.Anker==Wirtschaft.Platz(1)||v.aktion=="backen"&&v.rolle=="baecker"&&v.werkzeug=="brotschieber"&&v.Anker==Wirtschaft.Platz(2));
   BerufsBuchen=v=>{if(v.aktion=="melken"||v.aktion=="fuettern"||v.aktion=="traenken"||v.aktion=="maehen"||v.aktion=="wasserholen")return WeideBuchen(v);if(WirtschaftFachIst(v.akteur))return WirtschaftFachBuchen(v);var w=Wirtschaft.buch;return v.aktion=="ernten"?w.Ernten(Hof,Wirtschaft.feld)>=0:v.aktion=="mahlen"?w.Produzieren(Muehle,"mahlen",1,v.akteur):v.aktion=="backen"&&w.Produzieren(Baecker,"backen",1,v.akteur);};
 }
 public bool WirtschaftArbeit(int stelle){
   var d=Wirtschaft;if(d==null||stelle<0||stelle>2)return false;
   string[] r={"ackerbauer","mueller","baecker"},a={"ernten","mahlen","backen"},werk={"sichel","mehlschaufel","brotschieber"};
   if(!(stelle==0?d.buch.KannErnten(Hof,d.feld):stelle==1?d.buch.KannProduzieren(Muehle,"mahlen",1,"held"):d.buch.KannProduzieren(Baecker,"backen",1,"held")))return false;
   float dauer=(stelle==0?6:8)*Mathf.Max(.5f,1f-.025f*(Berufsstufe("held",r[stelle])-1));
   return BerufsaktionStart(Spieler,d.id,r[stelle],a[stelle],werk[stelle],d.Platz(stelle),dauer);
 }
 public bool WirtschaftTragen(int stelle,bool nehmen){
   var d=Wirtschaft;if(d==null||stelle<0||stelle>1||!g.Bruch||k.gefahr>0||(p.ort-d.Platz(stelle)).sqrMagnitude>4)return false;
   string[] akteure={Hof,Muehle,Baecker},waren={"getreide","mehl","brot"};int[] mengen={3,2,1};
   string von=nehmen?akteure[stelle]:Spieler,an=nehmen?Spieler:akteure[stelle];
   bool ok=d.buch.Uebertragen(von,an,waren[stelle],mengen[stelle],0);if(ok)geaendert=true;return ok;
 }
 // Mehl wird am Backhaus eingelagert, Getreide an der Muehle.
 public bool WirtschaftAbgeben(int stelle){
   var d=Wirtschaft;if(d==null||stelle<1||stelle>2||!g.Bruch||k.gefahr>0||(p.ort-d.Platz(stelle)).sqrMagnitude>4)return false;
   bool ok=d.buch.Uebertragen(Spieler,stelle==1?Muehle:Baecker,stelle==1?"getreide":"mehl",stelle==1?3:2,0);if(ok)geaendert=true;return ok;
 }
 public bool WirtschaftSaeen(){
   var d=Wirtschaft;if(d==null||!g.Bruch||k.gefahr>0||(p.ort-d.Platz(0)).sqrMagnitude>4)return false;
   var w=d.buch;foreach(var feld in w.Felder)if(feld.Id==d.feld&&feld.Zustand==0)return false;
   bool braucht=w.Frei(Hof,"saatgut")<1;
   if(w.OrtDaten(0).Frost||w.ArbeitFrei(Hof)<(braucht?3:2)||braucht&&w.Frei(Hof,"getreide")<1)return false;
   if(braucht&&!w.Produzieren(Hof,"saatgut",1,"held"))return false;
   int feldNeu=w.Saeen(Hof,1);if(feldNeu<=0)return false;d.feld=feldNeu;geaendert=true;return true;
 }
 public bool WirtschaftReparieren(){var d=Wirtschaft;if(d==null||!g.Bruch||k.gefahr>0||(p.ort-d.Platz(1)).sqrMagnitude>4)return false;
   if(s.berufsfolge<=0||s.berufsfolge==int.MaxValue)return false;
   bool ok=d.buch.Reparieren(Muehle,"dorf.handwerker");if(ok){int id=s.berufsfolge++;BerufLernenEinmal("dorf.handwerker","schmied",10,id);geaendert=true;}return ok;}
 public bool WirtschaftBrotKaufen(){var d=Wirtschaft;if(d==null||!g.Bruch||k.gefahr>0||(p.ort-d.Platz(2)).sqrMagnitude>4)return false;
   bool ok=d.buch.SpielKauf(Spieler,Baecker,"brot",1,ref Markt.muenzen);if(ok)geaendert=true;return ok;}
 public bool WirtschaftBrotMarkt(bool kaufen){var d=Wirtschaft;if(d==null||!MarktOrt(0)||k.gefahr>0||(p.ort-MarktPosition(0)).sqrMagnitude>64)return false;
   bool ok=kaufen?d.buch.SpielKauf(Spieler,Baecker,"brot",1,ref Markt.muenzen):d.buch.SpielVerkauf(Spieler,Baecker,"brot",1,ref Markt.muenzen);if(ok)geaendert=true;return ok;}
 void WirtschaftTick(float dt){if(Wirtschaft?.buch==null)return;WeideRuhe(dt);
   if(Wirtschaft.weide!=null&&!string.IsNullOrEmpty(Wirtschaft.weide.Name)){
     if(Wirtschaft.weide.Pausiert)return;
     if(Wirtschaft.weide.Takt!=Wirtschaft.buch.Takt){Wirtschaft.weide.Grund="taktabweichung";return;}
   }
   if(g.Bruch&&WagenBoden!=null&&WagenTemperatur!=null){var boden=WagenBoden(Wirtschaft.Platz(0));int nass=Mathf.RoundToInt(Mathf.Clamp01(boden.y)*100);bool frost=WagenTemperatur(Wirtschaft.Platz(0))<0;
     var ort=Wirtschaft.buch.OrtDaten(0);if(ort!=null&&(ort.Naesse!=nass||ort.Frost!=frost))Wirtschaft.buch.Wetter(0,ort.Wasser,nass,frost);}
   Wirtschaft.buch.Voranschreiten(dt*(24f*3600f/TalfaunaTal.TagLaenge));AgrarErnteMangelTick();geaendert=true;}
}
}
