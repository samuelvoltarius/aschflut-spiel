using UnityEngine;
namespace Aschflut {
// Niemand steht als glatte Puppe da: Solange für einen Menschen weder ein voller Körper noch eine Sammelfigur fertig ist, ist er nicht zu sehen.
// Ein voller Körper bleibt stehen, bis seine Sammelfigur fertig ist. Fertige erscheinen außer Sicht oder mit Abstand, vor den Augen des Spielers erst nach 3 s.
public partial class Fahrt {
 const float ErscheinenAb=12,ErscheinenSpaet=3,ErscheinenGleich=.4f;
 // Bilder, in denen ein Mensch als Puppe zu sehen war, und die längste Zeit, die jemand unsichtbar wartete. Proben werten beides aus.
 internal static int PuppenBilder;internal static float PuppenWarten;internal static string PuppenWer="";
 // Die einfache Figur bleibt nur, wo es nichts Besseres geben kann: Körper nicht ladbar, Vorlage gescheitert, Proben ohne Bild.
 bool NetzPuppe(NetzFigur n)=>SammelAus||!NetzAuge||!SammelArt(n)||netzFehler[NetzModell(n)]||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null||sammlung.TryGetValue(SammelName(n),out var e)&&e.fehl;
 bool NetzNochNicht(NetzBildEintrag e,NetzFigur n,bool original,Camera kamera){
  if(!SammelArt(n))return false;bool derselbe=e.inhalt!=null&&e.form==n.form&&e.art==n.art&&e.modell==NetzModell(n);
  // Noch keine Vorlage: Was schon gut aussieht, bleibt so lange stehen.
  if(!original&&!NetzPuppe(n)&&NetzSammelBereit(n)==null)return derselbe&&(e.original||e.sammel!=null);
  if(!e.wartet)return false;
  float t=Time.unscaledTime;if(e.bereitSeit<0)e.bereitSeit=t;PuppenWarten=Mathf.Max(PuppenWarten,t-e.wartetSeit);
  if(t-e.wartetSeit<ErscheinenGleich||t-e.bereitSeit>ErscheinenSpaet||!kamera)return false;
  var p=e.root.transform.position+Vector3.up;if((p-kamera.transform.position).sqrMagnitude>ErscheinenAb*ErscheinenAb)return false;
  var v=kamera.WorldToViewportPoint(p);return v.z>0&&v.x>-.08f&&v.x<1.08f&&v.y>-.3f&&v.y<1.3f;
 }
 // Je Bild nach der Darstellung: Puppen zählen.
 void NetzPuppenZaehlen(){foreach(var e in netzBilder.Values)if(e.fern!=null&&(e.art=="held"||e.art=="bewohner")&&e.modell>=0){PuppenBilder++;PuppenWer=e.labelName;}}
 internal int NetzWartende{get{int n=0;foreach(var e in netzBilder.Values)if(e.wartet||e.inhalt==null)n++;return n;}}
}
}
