using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// O68 · Spielanzeige nach Lage: im Kampf nur Kampf, unterwegs fast nichts, am Ort Personen und Handel, am Anfang nur ein Hinweis zugleich.
// Hier steht allein, was wann zu sehen ist. Gezeichnet wird weiter in Anzeige.cs. Abschaltbar unter „Bild und Spielhilfen“.
public partial class Ablauf {
 bool nachLage=!Test; // Proben sehen alles, die Oberflächenprobe schaltet es ein
 enum Hudteil{Kopf,Aufgabe,Leiste,Ortskarte,Status,Karte}
 const int Hudteile=6;const float HudFrisch=9,HudNachklang=4,HudKampfpause=1.5f;
 readonly float[] hudSicht=new float[Hudteile],hudBis=new float[Hudteile];
 Fahrt hudFahrt;string hudZiel="",hudOrt="";int hudStufe,hudSplitter,hudPunkte;float hudUhr,hudGefechtBis;bool hudVorher,hudImGefecht;
 // Kurze Lücken zwischen zwei Gegnern gelten noch als Kampf, sonst flackert die Anzeige.
 bool HudGefahr=>fahrt.k.gefahr>0||fahrt.k.Boss!=null;
 bool HudKampf=>HudGefahr||nachLage&&hudFahrt==fahrt&&uiZeit<hudGefechtBis;
 // Die Einweisung hat Vorrang: Solange sie fragt oder zeigt, schweigen die übrigen Hinweise.
 bool HudEinweisung=>nachLage&&EinweisungMoeglich&&!HudKampf&&(fahrt.Einweisung.Laeuft||Einweisung.Angebot(fahrt.s));
 // Die erste Zeit einer neuen Reise: eine Tafel am Ort verdrängt Aufgabe und Statuszeilen.
 bool HudAnfang=>fahrt.s.level<3&&fahrt.s.spielzeit<900;
 bool HudSpricht=>fahrt.geselle!=null&&fahrt.geselle.bis>fahrt.k.zeit&&!string.IsNullOrEmpty(fahrt.geselle.text);
 // Das Angebot der Wache wartet, bis Ortsbanner und Begrüßung vorbei sind.
 bool HudAngebotWartet=>nachLage&&!fahrt.Einweisung.Laeuft&&(neuBis>fahrt.k.zeit||HudSpricht);
 // Die runde Karte bleibt nur, wenn der Spieler es so will oder einem selbst gesetzten Weg folgt.
 bool karteImmer;
 // Ein großes Banner (Ort, Stufe, Siegel) steht allein: Alles andere wartet, bis es weg ist, und verliert dabei keine Zeit.
 bool HudBanner=>nachLage&&ort==Ort.Reise&&fenster==""&&fahrt!=null&&!fahrt.probe&&neuBis>fahrt.k.zeit&&!string.IsNullOrEmpty(oben);
 // Hinweise am Rand (Beerenstelle, Tier in der Nähe) melden sich einmal kurz und dann lange nicht wieder.
 const float HudZeileDauer=6,HudZeileRuhe=90;
 readonly Dictionary<string,float> hudZeilen=new Dictionary<string,float>();
 bool HudZeile(string was){
  if(!nachLage)return true;
  if(HudBanner||hudSicht[(int)Hudteil.Aufgabe]>.02f)return false; // erst die Aufgabe, dann das Nebensächliche
  if(!hudZeilen.TryGetValue(was,out float seit)||uiZeit-seit>HudZeileRuhe){if(hudZeilen.Count>200)hudZeilen.Clear();hudZeilen[was]=seit=uiZeit;}
  return uiZeit-seit<HudZeileDauer;
 }
 // Beobachtungen der Tierwelt drängen sich nicht vor: Wichtiges wartet auf einen ruhigen Augenblick, der Rest entfällt.
 string hudWartet;
 bool HudRuhig=>!HudKampf&&!HudEinweisung&&!HudBanner&&uiZeit>=meldungBis&&!HudSpricht&&vorOrtZahl==0;
 void TierMeldung(string text,bool wichtig){
  if(!nachLage){Melde(text);return;}
  if(HudRuhig&&fahrt.Versuch==null)Melde(text,4);else if(wichtig)hudWartet=text;
 }
 void HudFrischen(Hudteil t,float sekunden){hudBis[(int)t]=Max(hudBis[(int)t],uiZeit+sekunden);}
 bool HudKraftGebraucht(){
  var f=fahrt;var p=f.p;
  if(HudKampf||p.hp<f.fx.hp*.9f||p.fokus<f.fx.fokus*.9f||p.schild>0||p.trankzeit>.05f||f.s.staerkung>0||p.rettet>0)return true;
  if(f.Einweisung.Laeuft&&f.Einweisung.lektion==3)return true;
  foreach(float c in p.cd)if(c>.05f)return true;
  if(f.RollenkuensteFrei)for(int i=0;i<4;i++)if(f.RollenPause(i)>.05f)return true;
  return !Schulter&&u.my>u.h-190&&u.my<=u.h; // In der Übersicht ist die Leiste mit der Maus bedienbar
 }
 void HudLage(){
  var f=fahrt;var s=f.s;float echt=Clamp(uiZeit-hudUhr,0,1),dt=Min(echt,.1f);hudUhr=uiZeit;bool neu=hudFahrt!=f;
  if(neu){hudFahrt=f;hudGefechtBis=0;hudZiel=hudOrt="";hudWartet=null;hudZeilen.Clear();for(int i=0;i<Hudteile;i++)hudSicht[i]=hudBis[i]=0;}
  if(!nachLage||f.probe){for(int i=0;i<Hudteile;i++)hudSicht[i]=1;hudVorher=false;return;}
  if(HudGefahr)hudGefechtBis=uiZeit+HudKampfpause;
  bool kampf=HudKampf,lehrt=HudEinweisung,ortstafel=vorOrtZahl>0;
  // Was sich ändert, zeigt sich kurz und geht wieder.
  var q=f.Wegweiser();string ziel=q.titel+"|"+q.hinweis,ort=f.g.zones[f.k.anker].name;int punkte=s.Punkte+f.TalenteFrei;
  if(ziel!=hudZiel){hudZiel=ziel;HudFrischen(Hudteil.Aufgabe,HudFrisch);}
  if(ort!=hudOrt){hudOrt=ort;HudFrischen(Hudteil.Ortskarte,HudFrisch);HudFrischen(Hudteil.Karte,HudFrisch+4);}
  if(neu||s.level!=hudStufe||s.splitter!=hudSplitter){hudStufe=s.level;hudSplitter=s.splitter;HudFrischen(Hudteil.Kopf,5);}
  if(neu||punkte>hudPunkte)HudFrischen(Hudteil.Status,14);hudPunkte=punkte;
  if(!hudVorher){HudFrischen(Hudteil.Aufgabe,HudFrisch);HudFrischen(Hudteil.Ortskarte,HudFrisch);HudFrischen(Hudteil.Karte,HudFrisch+4);hudVorher=true;}
  if(hudImGefecht&&!kampf)HudFrischen(Hudteil.Aufgabe,HudFrisch);hudImGefecht=kampf;
  if(HudKraftGebraucht())HudFrischen(Hudteil.Leiste,HudNachklang);
  bool maus=!Schulter||vorOrt;
  if(maus&&u.Bereich(0,0,360,230)){HudFrischen(Hudteil.Kopf,.3f);HudFrischen(Hudteil.Aufgabe,.3f);HudFrischen(Hudteil.Status,.3f);}
  if(maus&&u.Bereich(u.w-250*HudLupe,0,250*HudLupe,(hudSicht[(int)Hudteil.Ortskarte]>.5f?310:190)*HudLupe)){HudFrischen(Hudteil.Ortskarte,.3f);HudFrischen(Hudteil.Karte,.3f);}
  bool banner=HudBanner;
  if(banner){for(int i=0;i<Hudteile;i++)if(hudBis[i]>uiZeit)hudBis[i]+=echt;if(meldungBis>uiZeit)meldungBis+=echt;}
  else if(hudWartet!=null&&HudRuhig&&f.Versuch==null){Melde(hudWartet,5);hudWartet=null;}
  for(int i=0;i<Hudteile;i++){
   bool an=hudBis[i]>uiZeit;var t=(Hudteil)i;
   if(t==Hudteil.Karte&&f.route.Count>0)an=true;
   if(kampf&&t!=Hudteil.Leiste)an=false;
   if(banner&&(t==Hudteil.Aufgabe||t==Hudteil.Status||t==Hudteil.Kopf||t==Hudteil.Ortskarte))an=false;
   if(t==Hudteil.Karte&&karteImmer)an=true;
   if(lehrt&&(t==Hudteil.Aufgabe||t==Hudteil.Status||t==Hudteil.Kopf))an=false;
   if(ortstafel&&HudAnfang&&(t==Hudteil.Aufgabe||t==Hudteil.Status))an=false;
   hudSicht[i]=bewegungAus?an?1:0:MoveTowards(hudSicht[i],an?1:0,dt*(an?6:2.5f));
  }
 }
 // Zeichnet einen Teil mit seiner Sichtbarkeit; unsichtbar kostet er nichts und ist auch nicht anklickbar.
 bool HudTeil(Hudteil t,out int ab){ab=u.Marke;return hudSicht[(int)t]>.02f;}
 void HudTeilEnde(Hudteil t,int ab){float a=hudSicht[(int)t];if(a<.999f)u.Blende(ab,a);}
}
public sealed partial class Druck {
 // Alles seit der Marke Gezeichnete gemeinsam aus- oder einblenden.
 public int Marke=>liste.Count;
 public void Blende(int ab,float a){for(int i=ab;i<liste.Count;i++){var q=liste[i];q.c.a*=a;q.d.a*=a;q.e.a*=a;liste[i]=q;}}
}
}
