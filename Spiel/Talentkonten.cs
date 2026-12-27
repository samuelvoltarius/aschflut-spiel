using System;
using System.Collections.Generic;
namespace Aschflut {
// Persisted by stable class ID. The old untagged array is only an import source.
[Serializable] public sealed class TalentKonto {
 public string klasse;
 public int[] raenge;
}
public sealed partial class Chronik {
 public int talentKontenVersion;
 public List<TalentKonto> talentKonten;
 static readonly string[] talentKlassen={Ausruestungsprofile.Magie,Ausruestungsprofile.Bogen,Ausruestungsprofile.Krieger};
 public int TalentBaum {get{int i=Ausruestungsprofile.Klasse(ausruestungsRolle);if(!Talentpfade.Vorhanden(i))return hero;return Klassentafel.Alle[i].Baeume==null?i:i+Talentpfade.Wegschritt*WegVon(i);}}
 public int TalentKlasse=>Talentpfade.Klasse(TalentBaum);
 int WegVon(int klasse){string id=Klassentafel.Alle[klasse].Kennung;if(klassenlehre!=null)foreach(var l in klassenlehre)if(l!=null&&l.klasse==id)return l.weise>=0&&l.weise<=3?l.weise:0;return 0;}
 // Legacy data was written against hero, even when the equipment role differed.
 public void TalentKontenAnlegen(){
  if(talentKontenVersion!=0){KontenErgaenzen();return;}
  var konten=new List<TalentKonto>(Talentpfade.Helden);
  for(int i=0;i<Talentpfade.Helden;i++)konten.Add(new TalentKonto{klasse=talentKlassen[i],raenge=i==hero?Talentpfade.Normalisiere(i,level,talentRaenge):new int[Talentpfade.Knotenzahl]});
  talentKonten=konten;talentKontenVersion=1;KontenErgaenzen();
 }
 // Stände von vor einer neuen Klasse bekommen deren leeres Konto dazu; vorhandene Konten bleiben unberührt.
 void KontenErgaenzen(){
  if(talentKontenVersion!=1||talentKonten==null)return;
  for(int i=Talentpfade.Helden;i<Klassentafel.Anzahl;i++){
   if(!Talentpfade.Vorhanden(i))continue;string id=Klassentafel.Alle[i].Kennung;bool da=false;foreach(var k in talentKonten)da|=k!=null&&k.klasse==id;
   if(!da)talentKonten.Add(new TalentKonto{klasse=id,raenge=new int[Talentpfade.Knotenzahl]});
  }
 }
 TalentKonto TalentKontoVon(int baum){
  TalentKontenAnlegen();
  if(talentKontenVersion==1&&talentKonten!=null&&Talentpfade.Vorhanden(baum))
   foreach(var k in talentKonten)if(k!=null&&k.klasse==Klassentafel.Alle[Talentpfade.Klasse(baum)].Kennung&&k.raenge!=null&&k.raenge.Length==Talentpfade.Knotenzahl)return k;
  throw new InvalidOperationException("Ungültiges Talentkonto");
 }
 public int[] AktiveTalentRaenge {get=>TalentKontoVon(TalentBaum).raenge;set=>TalentKontoVon(TalentBaum).raenge=value;}
 public int TalentPunkteFrei {get{
  TalentKontenAnlegen();int summe=0;
  foreach(var k in talentKonten)foreach(int rang in k.raenge)summe+=rang;
  return Talentpfade.Punkte(level)-summe;
 }}
 public void TalenteAlleZuruecksetzen(){
  TalentKontenAnlegen();foreach(var k in talentKonten)k.raenge=new int[Talentpfade.Knotenzahl];
 }
 // New-format damage must never be repaired by assigning ranks to another class.
 public bool TalentKontenPruefen(){
  if(hero<0||hero>=Talentpfade.Helden)return false;
  TalentKontenAnlegen();
  if(talentKontenVersion!=1||talentKonten==null||talentKonten.Count>Klassentafel.Anzahl)return false;
  for(int i=0;i<Talentpfade.Helden;i++)if(!talentKonten.Exists(k=>k!=null&&k.klasse==talentKlassen[i]))return false;
  int summe=0;var gesehen=new HashSet<string>();
  foreach(var k in talentKonten){
   if(k==null||!gesehen.Add(k.klasse)||Ausruestungsprofile.Klasse(k.klasse)<0||k.raenge==null||k.raenge.Length!=Talentpfade.Knotenzahl)return false;
   int baum=Ausruestungsprofile.Klasse(k.klasse);if(!Talentpfade.Vorhanden(baum)){foreach(int rang in k.raenge){if(rang<0)return false;summe+=rang;}continue;} // Klasse, die dieser Bau noch nicht kennt
   var norm=Talentpfade.Normalisiere(baum,level,k.raenge);
   for(int j=0;j<norm.Length;j++){if(norm[j]!=k.raenge[j])return false;summe+=k.raenge[j];}
  }
  return summe<=Talentpfade.Punkte(level);
 }
}
}
