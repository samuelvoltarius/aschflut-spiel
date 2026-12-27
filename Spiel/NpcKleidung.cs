using System;
using UnityEngine;
namespace Aschflut {
[Serializable] public sealed class NpcKleidung {
 public string id,ausruestungsRolle,koerper; // leer: bisherige weibliche Gestalt; Falk-ID: neue Gestalt
 // A given actual Fund occurs in exactly one ownership list.
 public System.Collections.Generic.List<Fund> angelegt=new System.Collections.Generic.List<Fund>();
 public Fund Stueck(int slot)=>angelegt?.Find(x=>x!=null&&x.slot==slot);
}
public partial class Fahrt {
 // Resolvers are supplied by the actual scene/actor system. A missing actor
 // fails closed. Combat equipment defaults to level 1 until a real character
 // progression source is connected; profession is never a combat level.
 public Func<string,Vector2?> NpcOrt;
 public Func<string,int> NpcKampfstufe;
 // Shared rule for an explicit work garment or ordinary combat equipment.
 public bool FundAnforderung(Fund a,string akteur,int charakterStufe,out string grund){
  if(a==null){grund="Kein Fundstück.";return false;}
  string rolle=akteur=="held"?s.ausruestungsRolle:NpcKleidungVon(akteur)?.ausruestungsRolle;
  if(!Ausruestungsprofile.Passt(a.rollenMaske,rolle)){grund="Fund erfordert Profil "+Ausruestungsprofile.Namen(a.rollenMaske)+".";return false;}
  if(!string.IsNullOrEmpty(a.arbeitsBeruf)){
    if(!a.IstArbeitskleidung()){grund="Kein gültiges Arbeitsgewand.";return false;}
    return BerufKann(akteur,a.arbeitsBeruf,a.mindestStufe,out grund);
  }
  if(!a.Tragbar(charakterStufe)){grund="Benötigt Figurenstufe "+a.mindestStufe+".";return false;}
  grund="";return true;
 }
 public NpcKleidung NpcKleidungVon(string id){
  if(s.npcKleidung==null)s.npcKleidung=new System.Collections.Generic.List<NpcKleidung>();
  return s.npcKleidung.Find(x=>x!=null&&x.id==id);
 }
 // Null means the person's stable initial appearance; empty explicitly selects
 // the original female form. Existing field-worker saves remain unchanged.
 public string NpcKoerperVon(string id){
  var k=NpcKleidungVon(id)?.koerper;
  return k??(id=="person.dorf.mueller"?VierteFigurRig.FigurenId:"");
 }
 public static string NpcKleidungsName(string id)=>id=="dorf.feldkraft"?"Feldkraft":id=="person.dorf.mueller"?"Müller":id=="person.dorf.baecker"?"Bäcker":"Bewohner";
 public string NaechsterKleidungsNpc(){
  string bester=null;float abstand=float.PositiveInfinity;
  foreach(string id in new[]{"dorf.feldkraft","person.dorf.mueller","person.dorf.baecker"})if(NpcNah(id)){
   var ort=NpcOrt(id);if(!ort.HasValue)continue;float d=(ort.Value-p.ort).sqrMagnitude;if(d<abstand){abstand=d;bester=id;}}
  return bester;
 }
 public bool NpcNah(string id){
  if(string.IsNullOrEmpty(id)||p.hp<=0||k.gefahr>0||probe||NpcOrt==null)return false;
  var q=NpcOrt(id);return q.HasValue&&(q.Value-p.ort).sqrMagnitude<=4;
 }
 public bool NpcKoerperWaehlen(string id,string koerper){
  if(!NpcNah(id)||!(string.IsNullOrEmpty(koerper)||koerper==VierteFigurRig.FigurenId))return false;
  if(koerper==VierteFigurRig.FigurenId&&!FalkBild.Verfuegbar(out string grund))return Sage(grund);
  var n=NpcKleidungVon(id);if(n==null&&s.npcKleidung.Count>=32)return false;
  if(n==null){n=new NpcKleidung{id=id};s.npcKleidung.Add(n);}
  n.koerper=koerper;geaendert=true;return true;
 }
 public bool NpcKleidungGeben(string id,Fund a){
  if(!NpcNah(id)||a==null||a.slot<0||a.slot>=3||a.fest||a.start>0||s.Finde(a.id)!=a||s.aktiv[a.slot]==a.id)return false;
  int stufe=NpcKampfstufe==null?1:Mathf.Clamp(NpcKampfstufe(id),1,20);
  if(!FundAnforderung(a,id,stufe,out string grund))return Sage(grund);
  var n=NpcKleidungVon(id);if(n==null&&s.npcKleidung.Count>=32)return false;
  if(n!=null&&(n.angelegt==null||n.angelegt.Count>3))return false;
  var alt=n?.Stueck(a.slot);
  if(!s.besitz.Remove(a))return false;
  if(n==null){n=new NpcKleidung{id=id};s.npcKleidung.Add(n);}
  if(alt!=null){n.angelegt.Remove(alt);s.besitz.Add(alt);}n.angelegt.Add(a);
  geaendert=true;Anstoss("item",p.ort,id:a.id,text:alt==null?"Geschenk übergeben":"Ausrüstung getauscht");return true;
 }
}
}
