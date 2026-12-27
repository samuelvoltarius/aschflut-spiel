using UnityEngine;
namespace Aschflut {
// Measured rest-rig dimensions in metres. They describe the rig, never the
// person's sex, origin, age or character class. The result alone is not a fit certificate.
public struct ProfilKoerpermass {
 public float schulterbreite,beckenbreite,rumpf,arm,bein;
}
// IDs describe equipment profiles, not origin, appearance, sex or body type.
public static class Ausruestungsprofile {
 public static bool MesseKoerper(Mass m,out ProfilKoerpermass masse){
  masse=default;if(m==null||m.nr==null||m.rest==null)return false;
  string[] name={"upperarm_l","upperarm_r","thigh_l","thigh_r","pelvis","head","lowerarm_l","hand_l","calf_l","foot_l"};
  int[] idx=new int[name.Length];for(int i=0;i<name.Length;i++)if(!m.nr.TryGetValue(name[i],out idx[i])||idx[i]<0||idx[i]*3+2>=m.rest.Length)return false;
  Vector3 P(int i)=>Daten.V(m.rest,idx[i]*3);
  masse.schulterbreite=Vector3.Distance(P(0),P(1));masse.beckenbreite=Vector3.Distance(P(2),P(3));masse.rumpf=Vector3.Distance(P(4),P(5));
  masse.arm=Vector3.Distance(P(0),P(6))+Vector3.Distance(P(6),P(7));masse.bein=Vector3.Distance(P(2),P(8))+Vector3.Distance(P(8),P(9));
  return masse.schulterbreite>0&&masse.beckenbreite>0&&masse.rumpf>0&&masse.arm>0&&masse.bein>0;
 }
 public const string Magie="magie",Bogen="bogen",Krieger="krieger";
 // Klassennummer in Klassentafel und Grundform der Waffe sind zwei verschiedene Zahlen; nur bei den ersten drei Klassen sind sie gleich.
 public static int Klasse(string id){if(!string.IsNullOrEmpty(id))for(int i=0;i<Klassentafel.Alle.Length;i++)if(Klassentafel.Alle[i].Kennung==id)return i;return -1;}
 public static int Maske(string id){int i=Klasse(id);return i<0?0:1<<i;}
 public static bool GueltigOderLeer(string id)=>string.IsNullOrEmpty(id)||Maske(id)!=0;
 public static bool Passt(int maske,string id)=>maske==0||maske>0&&maske<1<<Klassentafel.Anzahl&&(maske&Maske(id))!=0;
 public static string Namen(int maske,string eigene=null){string s="";foreach(var a in Klassentafel.Alle)if((maske&1<<a.Nr)!=0&&a.Fertig)s+=(s.Length>0?", ":"")+a.Name;return s==""?"andere":s;}
 public static int Serie(string id){int i=Klasse(id);return i<0||!Klassentafel.Alle[i].Fertig?-1:Klassentafel.Alle[i].Serie;}
 public static int Stil(string id){int i=Klasse(id);return i<0?-1:Klassentafel.Alle[i].Stil;}
}
public partial class Fahrt {
 public string AusruestungsRolle=>s.ausruestungsRolle;
 public bool Ablegen(int slot){
  if(slot<0||slot>=s.aktiv.Length||s.aktiv[slot]==0||p.hp<=0||k.gefahr>0||s.Tasche>=s.TaschenKapazitaet)return false;
  int id=s.aktiv[slot];s.aktiv[slot]=0;Werte();Anstoss("wear",p.ort,id:id);return true;
 }
 public bool NpcZuruecknehmen(string id,int slot){
  if(!NpcNah(id)||slot<0||slot>=3||s.Tasche>=s.TaschenKapazitaet)return false;
  var n=NpcKleidungVon(id);var a=n?.Stueck(slot);if(a==null||s.Finde(a.id)!=null)return false;
  if(!n.angelegt.Remove(a))return false;s.besitz.Add(a);geaendert=true;return true;
 }
 public bool RolleWaehlen(string rolle){
  int maske=Ausruestungsprofile.Maske(rolle);if(maske==0||!Klassentafel.Alle[Ausruestungsprofile.Klasse(rolle)].Fertig||p.hp<=0||k.gefahr>0||probe||p.kunst>=0)return false;
  if(VersuchAktiv)return Sage("Beende zuerst die Talente auf Probe.");
  foreach(int id in s.aktiv){var fund=s.Finde(id);if(fund!=null&&!Ausruestungsprofile.Passt(fund.rollenMaske,rolle))return Sage("Zuerst das unpassende Stück ablegen oder tauschen: "+fund.name);
  }
  bool neu=s.ausruestungsRolle!=rolle;s.TalentKontenAnlegen();s.ausruestungsRolle=rolle;if(neu)AlteWirkungenEntfernen();Stil(Ausruestungsprofile.Stil(rolle));Werte();geaendert=true;return true;
 }
 public bool NpcRolleWaehlen(string id,string rolle){
  if(!NpcNah(id)||Ausruestungsprofile.Maske(rolle)==0)return false;
  var n=NpcKleidungVon(id);if(n==null&&s.npcKleidung.Count>=32)return false;
  if(n!=null)foreach(var a in n.angelegt)if(a!=null&&!Ausruestungsprofile.Passt(a.rollenMaske,rolle))return Sage("Die Feldkraft trägt noch ein unpassendes Stück: "+a.name);
  if(n==null){n=new NpcKleidung{id=id};s.npcKleidung.Add(n);}n.ausruestungsRolle=rolle;geaendert=true;return true;
 }
 // Drop producers call this only after earning/placing a real loot event.
 // It uses the existing set assets and the same normal world-loot path.
 public Lose ProfilFund(Vector2 ort,string rolle,int slot,int fundStufe=-1){
  int maske=Ausruestungsprofile.Maske(rolle),serie=Ausruestungsprofile.Serie(rolle);
  if(maske==0||serie<0||slot<0||slot>=3)return null;
  var fund=Fall(ort,slot,1,JagdSet(serie),fundStufe:fundStufe);
  if(fund!=null&&fund.teil!=null){fund.teil.rollenMaske=maske;geaendert=true;}return fund;
 }
 // Uses the existing real hunt recipes, their material costs and the existing
 // three original armor families. No equipment is created on profile switch.
 public Fund ProfilRuestungFertigen(string rolle,int slot){
  int serie=Ausruestungsprofile.Serie(rolle),maske=Ausruestungsprofile.Maske(rolle);
  if(serie<0||slot<0||slot>=3)return null;
  var a=Jagdschmiede(serie*3+slot);if(a==null)return null;
  a.rollenMaske=maske;geaendert=true;return a;
 }
}
}
