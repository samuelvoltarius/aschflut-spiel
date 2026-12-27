using System.Collections;
using UnityEngine;
namespace Aschflut {
// --klassenfensterprobe: Klassen, Ausbildung, Talentbaum und Profile über echte Klicks, für jede offene Klasse.
public partial class Ablauf {
 IEnumerator Klassenfensterprobe(){
  Bereit();ton.stumm=true;u.merken=true;bQA=1600;hQA=900;Taufe(false,true);Bildgang();Waehle(0);Eintritt(false);Bildgang();yield return null;
  int zahl=0,gut=0;void Soll(bool ok,string was){zahl++;if(ok)gut++;Log((ok?"ok":"ABWEICHUNG")+" | KLASSENFENSTER | "+was);}
  var f=fahrt;var s=f.s;f.s.einweisung=Einweisung.Entschieden|Einweisung.Alle;f.Einweisung.Ablehnen(f);f.p.ort=f.g.Nahe(f.g.altar.P,.44f,f.Offen,f.g.altar.P);f.k.gefahr=0;f.k.gegner.Clear();
  s.level=12;for(int i=0;i<s.aktiv.Length;i++)s.aktiv[i]=0;f.Werte(true);string luecke=Klassentafel.Luecke();Soll(luecke==null,"Klassentafel ohne Lücke "+luecke);
  void Auf(){if(fenster!="")Fenster("");klassenAnsicht=ausbildungAnsicht=talentAnsicht=rollenMenue=false;Fenster("sack");}
  bool Klick(string t){Bildgang(.016f);return ProbeKlick(t);}
  var liste=Klassensicht.Liste();Soll(liste.Count>=3&&!liste.Exists(a=>!a.Fertig),liste.Count+" offene Klassen, keine unfertige");
  // Eine Runde über alle Klassen, zuletzt wieder die erste, damit jede einmal wirklich gewechselt wird
  var folge=new System.Collections.Generic.List<Klassenart>(liste);folge.Add(liste[0]);if(f.AktiveKampfklasse==liste[0].Nr){folge.RemoveAt(0);}
  foreach(var a in folge){
   Auf();KlassenOeffnen();Soll(Klick(a.Name)&&klassenWahl==a.Nr,a.Name+" in der Liste anwählbar");
   int alt=f.AktiveKampfklasse;Soll(Klick("Talentbaum")&&talentAnsicht&&TalentFremd(f)&&TalentGrundVergeben(f,0)!=null,a.Name+": fremder Baum nur zur Ansicht");
   int frei=f.TalenteFrei;Klick("Vergeben");Soll(f.TalenteFrei==frei&&f.AktiveKampfklasse==alt,a.Name+": Ansehen ändert nichts");
   Soll(Klick("Klassen")&&klassenAnsicht&&klassenWahl==a.Nr,a.Name+": zurück zur selben Klasse");
   f.k.gefahr=5;Klick("Als "+a.Wort+" spielen");Soll(f.AktiveKampfklasse==alt,a.Name+": im Kampf kein Wechsel");f.k.gefahr=0;
   Soll(Klick("Als "+a.Wort+" spielen")&&f.AktiveKampfklasse==a.Nr&&s.stil==a.Stil,a.Name+": gewechselt, Waffe passt");
   var l=f.AktiveLehre;l.schritt=Klassenlehre.Schritte;l.weise=0;l.gelehrt=false;Klick("Ausbildung");Soll(ausbildungAnsicht,a.Name+": Ausbildung öffnet");
   for(int i=0;i<Klassentafel.Wege(a.Nr);i++){int nr=Klassentafel.AnStelle(a.Nr,i);Soll(Klick(Klassentafel.Name(a.Nr,nr))&&l.weise==nr,a.Name+": Weg "+Klassentafel.Name(a.Nr,nr));}
   Soll(Klick("Talentbaum")&&talentAnsicht&&!TalentFremd(f),a.Name+": eigener Baum");frei=f.TalenteFrei;Klick("Vergeben");Soll(f.TalenteFrei==frei-1,a.Name+": Punkt vergeben");Klick("Zurücknehmen");Soll(f.TalenteFrei==frei,a.Name+": Punkt zurückgenommen");
   yield return null;
  }
  // Profile: jede Kachel wählt eine Klasse, der Knopf wechselt
  foreach(var a in liste){Auf();rollenMenue=true;if(a.Nr==f.AktiveKampfklasse)continue;Soll(Klick(a.Name)&&Klick("Profil wählen")&&f.AktiveKampfklasse==a.Nr,a.Name+": Profil gewechselt");}
  if(fenster!="")Fenster("");Log("Klassenfensterprobe | Ergebnis | Fälle "+gut+"/"+zahl);Application.Quit(gut==zahl?0:2);
 }
}
}
