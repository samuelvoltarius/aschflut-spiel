using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ausbilder einer Klasse am Feuer der Zuflucht. Die Klasse trägt nur Name, Aussehen und Sätze ein (Klassenart.Ausbilder);
// Platz, Ansprechen und Figur sind für alle gleich. Nach einem Entwurf der Session flutrufer.
public sealed class Klassenausbilder {
 public readonly string Name,Form,Beruf;                 // Form "w" oder "m"; Beruf wie bei den Bewohnern, vorläufige Kleidung
 public string[] Schritt,Danach,Fremde;                  // je offenem Lernschritt einer; nach der Lehre; für andere Klassen
 public Klassenausbilder(string name,string form,string beruf="feld"){Name=name;Form=form;Beruf=beruf;}
}
public partial class Fahrt {
 [NonSerialized] int lehrerSatz,lehrerGesagt=-1; // lehrerGesagt: Klasse*10+Schritt der zuletzt gehörten Einweisung
 [NonSerialized] Gebiet lehrerGebiet;
 [NonSerialized] readonly Vector2[] lehrerOrt=new Vector2[Klassentafel.Alle.Length];
 readonly List<int> lehrerListe=new List<int>();
 public bool AusbilderDa(int klasse){var a=Klassentafel.Alle[klasse];return g.Bruch&&!probe&&a.Fertig&&a.Ausbilder!=null;}
 // Fester, frei begehbarer Platz im Kreis des Feuers, mit Abstand zu Altären und zu den anderen Ausbildern.
 public Vector2 AusbilderOrt(int klasse,out Vector2 blick){
  if(lehrerGebiet!=g){
   lehrerGebiet=g;var belegt=new List<Vector2>();
   for(int n=0;n<lehrerOrt.Length;n++){
    lehrerOrt[n]=g.altar.P;if(!Klassentafel.Alle[n].Fertig||Klassentafel.Alle[n].Ausbilder==null)continue;
    float best=float.MinValue;
    // Reicht der Kreis nicht für alle, weicht der Lehrer auf einen weiteren oder engeren aus.
    foreach(float weit in new[]{6.2f,7.8f,4.6f,9.4f,10.8f}){if(weit!=6.2f&&best>float.MinValue&&belegt.TrueForAll(o=>Vector2.Distance(o,lehrerOrt[n])>=1.5f))break;
    for(int i=0;i<24;i++){
     var q=g.altar.P+Richtung(i*PI/12)*weit;if(!g.Frei(q,.6f,true)||FestGezeichnet(q)||AmWagenplatz(q)||AmArbeitsplatz(q)||!Sicht(g.altar.P,q)||Wasserreise.Tiefe(g,q)>0)continue;
     float nah=9;foreach(var s1 in g.shrines)nah=Min(nah,Vector2.Distance(s1.P,q));foreach(var b in belegt)nah=Min(nah,Vector2.Distance(b,q)*1.5f);
     if(Abs(g.GrundHoehe(q)-g.GrundHoehe(g.altar.P))>.8f)nah-=5;if(nah>best){best=nah;lehrerOrt[n]=q;}
    }}
    belegt.Add(lehrerOrt[n]);
   }
   karrenScheibenZahl++;KarrenRaumVergessen(); // Die Dorfleute gehen um die neuen Plätze herum.
  }
  blick=(g.altar.P-lehrerOrt[klasse]).normalized;return lehrerOrt[klasse];
 }
 // Wer gerade lehrt und wo; nachts die Vertretung (Dorfdienste.cs).
 public bool AusbilderStand(int klasse,out bool nacht,out Vector2 ort,out Vector2 blick,out bool geht){var o=AusbilderOrt(klasse,out var b);return Schicht(klasse,o,b,out nacht,out ort,out blick,out geht);}
 string AusbilderName(int i){AusbilderStand(i,out bool nacht,out _,out _,out _);return nacht?Dorfdienste.NachtName[i]:Klassentafel.Alle[i].Ausbilder.Name;}
 int AusbilderNah(){
  if(k==null||k.gefahr>0||p.hp<=0)return -1;int best=-1;float d=1.8f;
  for(int i=0;i<lehrerOrt.Length;i++)if(AusbilderDa(i)&&AusbilderStand(i,out _,out var o,out _,out _)){float e=Vector2.Distance(p.ort,o);if(e<d){d=e;best=i;}}
  return best;
 }
 public bool AusbilderText(out string text){int i=AusbilderNah();if(i<0)return SplitterlichtZuerst()&&SplitterlichtText(out text)||DienstText(out text)||SplitterlichtText(out text);text="Ansprechen   ·   "+AusbilderName(i);return true;}
 // Der eigene Ausbilder erteilt die fällige Einweisung; für alle anderen hat er einen Satz.
 public bool AusbilderTat(){
  int i=AusbilderNah();if(i<0)return SplitterlichtZuerst()&&SplitterlichtTat()||DienstTat()||SplitterlichtTat();
  Stopp();var a=Klassentafel.Alle[i].Ausbilder;var l=AktiveLehre;string satz;
  if(i!=AktiveKampfklasse||l==null)satz=a.Fremde[lehrerSatz++%a.Fremde.Length];
  // Wer nach der Einweisung noch einmal fragt, hört vom eigenen Lehrer etwas über die Flutnacht; die Nachtvertretung war nicht dabei.
  else if(lehrerGesagt==i*10+l.schritt&&!(LehrerNoetig&&!l.gelehrt)&&Klassengeschichten.Lehrersatz(i,l.schritt)is string flutnacht&&AusbilderStand(i,out bool nacht,out _,out _,out _)&&!nacht){satz=flutnacht;lehrerGesagt=-1;}
  else if(l.schritt<Klassenlehre.Schritte){lehrerGesagt=i*10+l.schritt;satz=a.Schritt[l.schritt];if(LehrerNoetig&&AmLehrplatz)l.gelehrt=geaendert=true;}
  else{lehrerGesagt=i*10+l.schritt;satz=a.Danach[lehrerSatz++%a.Danach.Length];}
  Sage(AusbilderName(i)+": "+satz);return true;
 }
 public List<int> AusbilderSichtbar(){
  lehrerListe.Clear();for(int i=0;i<lehrerOrt.Length;i++)if(AusbilderDa(i)&&AusbilderStand(i,out _,out var o,out _,out _)&&Vector2.Distance(p.ort,o)<45)lehrerListe.Add(i);
  if(DorfdienstDa)for(int i=0;i<Dorfdienste.Alle.Length;i++)if(DienstStand(i,out _,out var o,out _,out _)&&Vector2.Distance(p.ort,o)<45)lehrerListe.Add(Dorfdienste.Ab+i);
  return lehrerListe;
 }
 public void AusbilderFigur(NetzFigur n,int i){
  if(i>=Dorfdienste.Ab){DienstFigur(n,i-Dorfdienste.Ab);return;}
  var a=Klassentafel.Alle[i].Ausbilder;AusbilderStand(i,out bool nacht,out var o,out var blick,out bool geht);
  n.id=GefaehrtenId+(nacht?110:91)+i;n.name=nacht?Dorfdienste.NachtName[i]:a.Name;n.form=nacht?Dorfdienste.NachtForm[i]:a.Form;n.art="bewohner";n.beruf=a.Beruf;n.hp=n.maxhp=100;n.x=o.x;n.z=o.y;n.blick=Bewohnerblick(Zuwenden(o,blick,geht));n.aktion=geht?"lauf":"ruhe";
 }
}
}
