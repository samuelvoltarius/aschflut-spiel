using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// O57: Die Wege im Dorf werden in Stücken gerechnet, damit kein Bild auf eine ganze Suche wartet.
// Das Kontingent zählt Rechenschritte und keine Millisekunden: gleicher Ablauf, gleiches Ergebnis, auf jedem Rechner.
public partial class Fahrt {
 const int DorfKontingent=900; // geprüfte Punkte je Schritt
 sealed class Dorfauftrag {
  public Vector2 von,ziel;public bool fisch,eilig,fertig,gut;public float gefragt,seit;public IEnumerator<int> lauf;public readonly List<Vector2> weg=new List<Vector2>();
 }
 readonly List<Dorfauftrag> dorfAuftraege=new List<Dorfauftrag>();Dorfauftrag dorfAktiv;Wege dorfWege;Gebiet dorfWegeGebiet;int dorfWegeStand,dorfRest;bool dorfEilig;
 readonly Wege.Fussnetz dorfNetz=new Wege.Fussnetz();int dorfNetzStand;float dorfNetzZeit;
 public static bool DorfSucheAmStueck; // nur für Proben: rechnet wie früher jede Suche in einem Bild fertig
 // Dorfleute entscheiden je Bild neu. dorfRechnet heißt: Der Weg wird noch gesucht, bis dahin geschieht nichts Endgültiges.
 bool dorfRechnet;string dorfTaktLetzt;readonly List<(float bis,Action tu)> dorfSpaeter=new List<(float,Action)>();

 void DorfSuchenTakt(){
  dorfRest=DorfKontingent;if(dorfAuftraege.Count==0)return;DorfWegePruefen();
  for(int i=dorfAuftraege.Count-1;i>=0;i--){var a=dorfAuftraege[i];if(k.zeit<a.gefragt||k.zeit-a.gefragt>2||a.fertig&&k.zeit-a.seit>20){dorfAuftraege.RemoveAt(i);if(a==dorfAktiv)dorfAktiv=null;}}
  DorfSuchenRechnen(null);
 }
 // Etwas gebaut, geräumt oder umgestürzt: gemerkte Ergebnisse gelten nicht mehr, laufende Suchen beginnen neu.
 void DorfWegePruefen(){
  dorfNetz.frei??=q=>!PersonFest(q);if(KarrenKoerper!=null)KarrenRaumPruefen();int stand=g.suche.stand*31+karrenStand*3+(KarrenKoerper!=null?2:0)+(Offen?1:0);
  if(dorfNetzStand!=stand||dorfWegeGebiet!=g||Mathf.Abs(k.zeit-dorfNetzZeit)>TalfaunaTal.TagLaenge){dorfNetzStand=stand;dorfNetzZeit=k.zeit;dorfNetz.Leeren();}
  if(dorfWege==null||dorfWegeGebiet!=g){dorfWege=new Wege(g,g.suche);dorfWegeGebiet=g;dorfWegeStand=g.suche.stand;dorfAuftraege.Clear();dorfAktiv=null;}
  else if(dorfWegeStand!=g.suche.stand){dorfWegeStand=g.suche.stand;dorfAuftraege.RemoveAll(a=>a.fertig);dorfAktiv=null;}
 }
 void DorfSuchenRechnen(Dorfauftrag sofort){
  while(sofort!=null?!sofort.fertig:dorfRest>0){
   var a=sofort??dorfAktiv;
   if(sofort==null&&(a==null||!a.eilig))foreach(var b in dorfAuftraege)if(!b.fertig&&b.eilig){a=b;break;}
   if(a==null)foreach(var b in dorfAuftraege)if(!b.fertig){a=b;break;}
   if(a==null)return;
   // Alle Aufträge teilen sich ein Suchraster: wer unterbrochen wurde, fängt neu an.
   if(a!=dorfAktiv||a.lauf==null){dorfAktiv=a;a.weg.Clear();a.gut=false;a.lauf=(a.fisch?KetteFischwegTeile(a):DorfPfadTeile(a.von,a.ziel,a)).GetEnumerator();}
   int vorher=dorfWege.kosten;bool weiter=a.lauf.MoveNext();dorfRest-=1+dorfWege.kosten-vorher;if(!weiter){a.fertig=true;a.lauf=null;a.seit=k.zeit;dorfAktiv=null;}
  }
 }
 // 1 gefunden, 0 kein Weg, -1 wird noch gesucht. Wer dieselbe Frage im nächsten Bild wieder stellt, bekommt bald die Antwort.
 // spiel: So weit darf das Ziel inzwischen gewandert sein.
 int DorfPfadStand(Vector2 von,Vector2 ziel,List<Vector2> weg,float spiel=0,bool verbaut=false){
  weg.Clear();if((von-ziel).sqrMagnitude<.01f){weg.Add(ziel);return 1;}
  DorfWegePruefen();var a=DorfAuftragSuchen(von,ziel,spiel,false);
  if(a==null){if(!verbaut&&DorfGerade(von,ziel)){weg.Add(ziel);return 1;}a=new Dorfauftrag{von=von,ziel=ziel,eilig=dorfEilig};dorfAuftraege.Add(a);}
  int r=DorfAntwort(a);if(r<=0)return r;
  if(a.von!=von&&!BotDirekt(von,a.weg[0]))weg.Add(a.von);weg.AddRange(a.weg);var ende=weg[weg.Count-1];if(a.ziel!=ziel&&BotDirekt(ende,ziel))weg.Add(ziel);return 1;
 }
 // Die Prüfung der Luftlinie geht vom selben Kontingent ab.
 bool DorfGerade(Vector2 von,Vector2 ziel){dorfRest-=Mathf.CeilToInt((von-ziel).magnitude/.15f);return BotDirekt(von,ziel);}
 Dorfauftrag DorfAuftragSuchen(Vector2 von,Vector2 ziel,float spiel,bool fisch){
  foreach(var a in dorfAuftraege)if(a.fisch==fisch&&a.von==von&&a.ziel==ziel)return a;
  if(spiel>0)foreach(var a in dorfAuftraege)if(a.fisch==fisch&&(a.von-von).sqrMagnitude<.36f&&(a.ziel-ziel).sqrMagnitude<spiel*spiel)return a;
  return null;
 }
 int DorfAntwort(Dorfauftrag a){a.gefragt=k.zeit;if(!a.fertig)DorfSuchenRechnen(DorfSucheAmStueck?a:null);return a.fertig?a.gut?1:0:-1;}

 IEnumerable<int> DorfPfadTeile(Vector2 von,Vector2 ziel,Dorfauftrag auftrag){
  var weg=auftrag.weg;var suche=dorfWege;
  // Das vorhandene Raster ist viel schneller; die breite Suche bleibt für Wege, die es nicht sicher findet.
  // Kurze Wege (Dach, Feuer, Wasser) gehen gleich in die begrenzte Suche: ein unerreichbares Ziel kostet dort nichts.
  if((von-ziel).sqrMagnitude>625){
   foreach(int x in suche.FindeTeile(von,ziel,Offen,weg))yield return x;
   // Über 40 m bleibt ein enges Stück im Weg stehen: dort hilft der Fußschritt, und wer hängt, sucht von dort neu.
   bool weit=(von-ziel).sqrMagnitude>1600;
   if(suche.gefunden&&weg.Count>0&&(weg[weg.Count-1]-ziel).sqrMagnitude<.25f){
    // Nur die Stücke, die für die Schulterbreite zu eng sind, werden einzeln breiter gesucht.
    var fertig=new List<Vector2>();var teil=new List<Vector2>();var vor=von;bool passt=true;
    foreach(var q in weg){suche.kosten+=Mathf.CeilToInt((q-vor).magnitude/.15f);yield return 0;if(BotDirekt(vor,q)){fertig.Add(q);vor=q;continue;}
     Vector2 a0=vor,strecke=q-vor;float l2=Mathf.Max(.01f,strecke.sqrMagnitude);bool gut=false;
     if(l2<=400){foreach(int x in suche.FindeBreitTeile(a0,q,Offen,.34f,teil,y=>(y-a0-strecke*Mathf.Clamp01(Vector2.Dot(y-a0,strecke)/l2)).sqrMagnitude<16,dorfNetz))yield return x;gut=suche.gefunden&&teil.Count>0&&(teil[teil.Count-1]-q).sqrMagnitude<=.25f;}
     if(gut)fertig.AddRange(teil);else if(weit)fertig.Add(q);else{passt=false;break;}vor=q;}
    if(passt){weg.Clear();weg.AddRange(fertig);auftrag.gut=true;yield break;}}
   else if(weit)yield break;
  }
  // Ohne Grenze prüft sie bei einem unerreichbaren Ziel die ganze Karte (gemessen: 9 Sekunden Stillstand).
  // Deshalb gilt nur ein Streifen von 7 m um die Luftlinie. Wer weiter ausholen müsste, geht nicht.
  Vector2 luft=ziel-von;float lang=Mathf.Max(.01f,luft.sqrMagnitude);bool Nah(Vector2 q)=>(q-von-luft*Mathf.Clamp01(Vector2.Dot(q-von,luft)/lang)).sqrMagnitude<49;
  // Durch ein Hindernis darf der Weg nur, wenn Start oder Ziel selbst darin liegt. Sonst plant er, was der Schritt verbietet.
  bool ab=PersonFest(von),an=PersonFest(ziel);weg.Clear();
  if(!ab&&!an)foreach(int x in suche.FindeBreitTeile(von,ziel,Offen,.34f,weg,Nah,dorfNetz))yield return x;
  else foreach(int x in suche.FindeBreitTeile(von,ziel,Offen,.34f,weg,q=>Nah(q)&&(!PersonFest(q)||ab&&(q-von).sqrMagnitude<.5f||an&&(q-ziel).sqrMagnitude<.5f)))yield return x;
  auftrag.gut=suche.gefunden&&weg.Count>0&&(weg[weg.Count-1]-ziel).sqrMagnitude<.5f;
 }

 // ------------------------------------------------ Fragen der Dorfleute
 bool DorfPfad(Vector2 von,Vector2 ziel,List<Vector2> weg,float spiel=.25f){
  weg.Clear();if(dorfRechnet){DorfTaktZurueck();return false;}
  if((von-ziel).sqrMagnitude<.01f||DorfAuftragSuchen(von,ziel,0,false)==null&&DorfGerade(von,ziel)){weg.Add(ziel);return true;}
  // Höchstens drei Wegsuchen je Bild, damit eine Fluchtwelle nicht ruckelt.
  if(++dorfSuchen>3)return false;
  int r=DorfPfadStand(von,ziel,weg,spiel,true);if(r<0){dorfRechnet=true;DorfTaktZurueck();}return r>0;
 }
 // Die Sperrzeit, die diesen Gang freigab, gilt erst, wenn über den Weg entschieden ist.
 void DorfTaktZurueck(){if(dorfTaktLetzt!=null)dorfTakt.Remove(dorfTaktLetzt);dorfTaktLetzt=null;}
 // Einmalige Anlässe (Hilfe geholt, Haus beschädigt) fragen weiter, bis der Weg feststeht.
 void DorfSpaeter(Action tu){dorfRechnet=false;dorfTaktLetzt=null;tu();if(dorfRechnet)dorfSpaeter.Add((k.zeit+3,tu));dorfRechnet=false;}
 void DorfNachholen(){for(int i=dorfSpaeter.Count-1;i>=0;i--){var x=dorfSpaeter[i];dorfRechnet=false;dorfTaktLetzt=null;x.tu();if(!dorfRechnet||k.zeit>x.bis||k.zeit<x.bis-4)dorfSpaeter.RemoveAt(i);}dorfRechnet=false;}
}
}
