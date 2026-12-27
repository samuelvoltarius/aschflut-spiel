using System;
using System.Collections.Generic;
namespace Aschflut {
// Profilgebunden, eigene Berufsfertigkeit je realem Akteur und Buch-ID.
// Die Schwellen sind fiktive Spielbalance, nicht das Kampflevel.
[Serializable] public sealed class Berufseintrag {public string akteur,berufId;public int xp,letzteBuchung,altBis;public List<int> buchungen;}
public partial class Fahrt {
 public const int BerufMaxStufe=20,BerufXpProStufe=20,BerufMaxXp=(BerufMaxStufe-1)*BerufXpProStufe;
 public static bool BerufIdBekannt(string id){if(string.IsNullOrEmpty(id))return false;foreach(var z in Berufsbuch.Zeilen)if(z.StartsWith(id+"|",StringComparison.Ordinal))return true;return false;}
 public static bool BerufAkteurGueltig(string id){if(string.IsNullOrEmpty(id)||id.Length>80)return false;foreach(char c in id)if(!((c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='.'||c=='_'||c=='-'))return false;return true;}
 Berufseintrag BerufEintrag(string akteur,string berufId){if(s.berufskenntnisse!=null)foreach(var e in s.berufskenntnisse)if(e!=null&&e.akteur==akteur&&e.berufId==berufId)return e;return null;}
 public int Berufsstufe(string akteur,string berufId){if(!BerufAkteurGueltig(akteur)||!BerufIdBekannt(berufId))return 0;var e=BerufEintrag(akteur,berufId);return 1+(e==null?0:e.xp/BerufXpProStufe);}
 public bool BerufKann(string akteur,string berufId,int stufe,out string grund){
  if(!BerufAkteurGueltig(akteur)){grund="Unbekannter Akteur.";return false;}
  if(!BerufIdBekannt(berufId)){grund="Unbekannter Beruf.";return false;}
  if(stufe<1||stufe>BerufMaxStufe){grund="Ungültige Berufsstufe.";return false;}
  int ist=Berufsstufe(akteur,berufId);if(ist<stufe){grund="Benötigt Berufsstufe "+stufe+" (vorhanden "+ist+").";return false;}
  grund="";return true;
 }
 // Dieser explizite Aufruf vergibt XP; für wiederholbare Ereignisse den
 // einmaligen Vorgangsaufruf verwenden. Es gibt keinen stillen Zeitzuwachs.
 public bool BerufLernen(string akteur,string berufId,int xp){
  if(!BerufAkteurGueltig(akteur)||!BerufIdBekannt(berufId)||xp<=0)return false;
  if(s.berufskenntnisse==null)s.berufskenntnisse=new List<Berufseintrag>();
  var e=BerufEintrag(akteur,berufId);if(e==null){e=new Berufseintrag{akteur=akteur,berufId=berufId};s.berufskenntnisse.Add(e);}
  e.xp=(int)Math.Min(BerufMaxXp,(long)e.xp+xp);geaendert=true;return true;
 }
 public int BerufVorgangReservieren(){if(s.berufsfolge<=0)s.berufsfolge=1;if(s.berufsfolge==int.MaxValue)return 0;geaendert=true;return s.berufsfolge++;}
 public bool BerufLernenEinmal(string akteur,string berufId,int xp,int vorgang){
  if(vorgang<=0||vorgang>=s.berufsfolge||!BerufAkteurGueltig(akteur)||!BerufIdBekannt(berufId)||xp<=0)return false;
  var e=BerufEintrag(akteur,berufId);
  if(e!=null){if(e.buchungen==null){e.altBis=e.letzteBuchung;e.buchungen=new List<int>();}if(vorgang<=e.altBis||e.buchungen.Contains(vorgang))return false;}
  if(!BerufLernen(akteur,berufId,xp))return false;
  e=BerufEintrag(akteur,berufId);if(e.buchungen==null)e.buchungen=new List<int>();e.buchungen.Add(vorgang);e.letzteBuchung=Math.Max(e.letzteBuchung,vorgang);ArbeitEP(akteur);return true;
 }
}
}
