using System;
using UnityEngine;
namespace Aschflut {
// A single saved action for a player or an actual NPC. A running action has no
// effect on any inventory until the registered economy adapter commits it.
[Serializable] public sealed class Berufsvorgang {
 public int id,phase,zielTier,zielBau; // 1 running, 2 interrupted, 3 completed
 public string akteur,ortId,rolle,aktion,werkzeug,grund;
 public float x,z,dauer,fortschritt;public bool gebucht;
 public Vector2 Anker=>new Vector2(x,z);
}
public partial class Fahrt {
 // Adapters must resolve actual world actor, owned tool, workplace and atomic
 // inventory operation. Missing adapters stop work rather than creating resources.
 public Func<string,Vector2?> BerufsAkteurPosition;
 public Func<string,string,bool> BerufsWerkzeug;
 public Func<Berufsvorgang,bool> BerufsArbeitsplatz;
 public Func<Berufsvorgang,bool> BerufsBuchen;
 public Action<Berufsvorgang> BerufsEreignis;
 public Berufsvorgang AktuelleBerufsaktion=>s.berufsvorgang;
 Vector2? BerufsPosition(string akteur)=>akteur=="spieler"?(Vector2?)p.ort:BerufsAkteurPosition?.Invoke(akteur);
 bool BerufsGueltig(Berufsvorgang v){
   if(v==null||p.hp<=0||BerufsWerkzeug==null||BerufsArbeitsplatz==null||BerufsBuchen==null)return false;
   Vector2? position=BerufsPosition(v.akteur);
   return position.HasValue&&(position.Value-v.Anker).sqrMagnitude<=4&&BerufsWerkzeug(v.akteur,v.werkzeug)&&BerufsArbeitsplatz(v)&&
      (v.akteur!="spieler"||k.gefahr<=0);
 }
 public bool BerufsaktionStart(string akteur,string ortId,string rolle,string aktion,string werkzeug,Vector2 anker,float dauer,int zielTier=0,int zielBau=0){
   if(string.IsNullOrEmpty(akteur)||string.IsNullOrEmpty(ortId)||string.IsNullOrEmpty(rolle)||string.IsNullOrEmpty(aktion)||string.IsNullOrEmpty(werkzeug)||
      float.IsNaN(dauer)||float.IsInfinity(dauer)||dauer<=0||dauer>3600||float.IsNaN(anker.x)||float.IsNaN(anker.y)||float.IsInfinity(anker.x)||float.IsInfinity(anker.y)||
      Mathf.Abs(anker.x)>=10000||Mathf.Abs(anker.y)>=10000||s.berufsvorgang!=null&&s.berufsvorgang.phase==1)return false;
   int id=s.berufsfolge<=0?1:s.berufsfolge;if(id==int.MaxValue)return false;
   var v=new Berufsvorgang{id=id,phase=1,akteur=akteur,ortId=ortId,rolle=rolle,aktion=aktion,werkzeug=werkzeug,zielTier=zielTier,zielBau=zielBau,x=anker.x,z=anker.y,dauer=dauer};
   if(!BerufsGueltig(v))return false;s.berufsfolge=id+1;s.berufsvorgang=v;geaendert=true;return true;
 }
 public bool BerufsaktionAbbrechen(string grund){
   var v=s.berufsvorgang;if(v==null||v.phase!=1)return false;v.phase=2;v.grund=grund??"unterbrochen";geaendert=true;return true;
 }
 public bool BerufsaktionFortsetzen(){
   var v=s.berufsvorgang;if(v==null||v.phase!=2||v.gebucht||!BerufsGueltig(v))return false;
   v.phase=1;v.grund="";geaendert=true;return true;
 }
 void BerufsaktionTick(float dt){
   var v=s.berufsvorgang;if(v==null||v.phase!=1||dt<=0)return;if(WeideStartTickUeberspringen(v))return;
   if(!BerufsGueltig(v)){BerufsaktionAbbrechen("Arbeitsplatz, Werkzeug oder Sicherheit nicht mehr gegeben");return;}
   if(v.aktion=="melken"||v.aktion=="fuettern"||v.aktion=="traenken"||v.aktion=="maehen"||v.aktion=="wasserholen")WeideBelasten(v,Mathf.Min(dt,v.dauer-v.fortschritt));
   v.fortschritt=Mathf.Min(v.dauer,v.fortschritt+dt);geaendert=true;if(v.fortschritt<v.dauer)return;
   // The adapter commits the single real transaction and must return false without side effects on failure.
   if(!BerufsBuchen(v)){v.phase=2;v.grund="Arbeit nicht buchbar";return;}
   v.gebucht=true;v.phase=3;v.grund="";PersonenLohnVormerken(v);
   string kenntnisAkteur=v.akteur=="spieler"?"held":v.akteur;
   if(BerufLernenEinmal(kenntnisAkteur,v.rolle,10,v.id)&&v.akteur=="spieler")Anstoss("info",p.ort,text:"+10 Berufserfahrung · "+Berufsname(v.rolle)+" · Stufe "+Berufsstufe("held",v.rolle));
   BerufsEreignis?.Invoke(v);
 }
}
}
