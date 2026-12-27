using System;
using System.Collections.Generic;
using UnityEngine;
using F=Aschflut.Figurform.F;
namespace Aschflut {
// Macht aus einer Dorfperson mit dem Körper VierteFigur einen eigenen Menschen: Statur, Größe, Gesicht, Alter, Haut, Augen, Haar, Bart.
// Aufruf nach der Berufstracht, also wenn das Modell schon unter hof.figur hängt; Dispose vor der Tracht. Anleitung: Doku/Wo-ist-was/charakter.md.
// Bewegung, Kleidung, Arbeit und Kontakte rechnen weiter an der Grundfigur.
public sealed class Dorfgestalt:IDisposable {
 public readonly Formfeld feld;public readonly Eigenfigur gestalt;public readonly float alter;
 readonly Hofstaat hof;readonly Vector3 mass;readonly int schnitt;readonly List<Renderer> geschaltet=new List<Renderer>();
 GameObject langbart;Mesh langbartNetz;
 // alter 0 jung bis 1 alt: Falten, Flecken und matte Haut. Die gebeugte Haltung gehört weiter zur Pose der Person.
 // schnitt: 0 Kurzhaar, 1 Geheimratsecken, 2 Haarkranz, 3 kahl.
 // fuelle: -1 hager bis 1 beleibt, zusätzlich zur Statur.
 // boden: Welthöhe, auf der die Füße stehen.
 public Dorfgestalt(Hofstaat hof,Eigenfigur g,float alter,float boden,int schnitt=0,float fuelle=0){
  this.hof=hof??throw new ArgumentNullException(nameof(hof));gestalt=g;this.alter=Mathf.Clamp01(alter);this.schnitt=schnitt;mass=hof.figur.localScale;
  var haut=Array.Find(hof.figur.GetComponentsInChildren<SkinnedMeshRenderer>(true),r=>r.name=="Gesicht_und_Haende");if(!haut)throw new InvalidOperationException("Dorfgestalt braucht den Körper VierteFigur");
  hof.figur.localScale=mass*g.Mass;
  foreach(var r in haut.transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true))foreach(var m in r.sharedMaterials){if(!m||!m.HasProperty("_Art"))continue;Toenen(m);}
  Bart(haut.transform.parent);
  feld=new Formfeld(hof.r,hof.figur,hof.figur.InverseTransformPoint(new Vector3(hof.figur.position.x,boden,hof.figur.position.z)).y);feld.fuelle=fuelle;feld.Setze(g,true);
 }
 void Toenen(Material m){
  int art=m.GetInt("_Art");
  if(art==50||art==52){gestalt.Toenen(m,default,true);if(art==50){m.SetFloat("_Halsnaht",1);m.SetFloat("_Alter",alter);m.SetFloat("_Haarschnitt",schnitt);m.SetFloat("_Stoppeln",gestalt.haar>0?1:0);m.SetFloat("_Bartansatz",gestalt.haar>0&&gestalt.bart>1?1:0);}}
  if(art==53)m.SetFloat("_Haarschnitt",schnitt);
  if(art==53&&gestalt.haar>0){var c=gestalt.Haarfarbe(default);float k=m.name.Contains("Haar_Licht")?1.7f:m.name.Contains("Haar_Schatten")?.38f:m.name.Contains("Braue")?.72f:1;m.SetColor("_Farbe",new Color(c.r*k,c.g*k,c.b*k,1));}
 }
 // Dorfleute tragen den gestutzten Bart als eigenes Netz am Kopf (Spiel/Berufsbart.cs), das importierte Netz ist dann aus. Beide können Skinned sein (FalkMund.Bart); der gestutzte hängt am Kopfgelenk.
 void Bart(Transform modell){
  if(gestalt.bart==0)return;SkinnedMeshRenderer quelle=null;Renderer kurz=null;
  foreach(var r in modell.GetComponentsInChildren<Renderer>(true))if(r.name=="Haar_Kinnbart"){if(r.transform.parent&&r.transform.parent.name=="head")kurz=r;else quelle=r as SkinnedMeshRenderer;}
  void Schalte(Renderer r,bool an){if(r&&r.enabled!=an){r.enabled=an;geschaltet.Add(r);}}
  if(kurz){Schalte(kurz,gestalt.bart==2);Schalte(quelle,false);}else Schalte(quelle,gestalt.bart==2);
  if(gestalt.bart!=3||!quelle)return;
  var kopf=kurz?kurz.transform.parent:Array.Find(quelle.bones,b=>b&&b.name=="head");if(!kopf)return;
  langbart=Langbart.Baue(quelle,Matrix4x4.TRS(hof.r.Kopf,hof.r.KopfQ,Vector3.one*hof.figur.lossyScale.y),kopf,out langbartNetz);
 }
 public void Dispose(){
  feld.Dispose();foreach(var r in geschaltet)if(r)r.enabled=!r.enabled;if(hof.figur)hof.figur.localScale=mass;
  if(langbart)UnityEngine.Object.Destroy(langbart);if(langbartNetz)UnityEngine.Object.Destroy(langbartNetz);
 }
 // Kurzschreibweise für Tabellen: Haut, Haar, Augen, Bart, Größe und die Regler, die von der Mitte abweichen.
 public static Eigenfigur Neu(int haut,int haar,int auge,int bart,float groesse,params (F f,float w)[] regler){
  var g=new Eigenfigur{version=Eigenfigur.Version,haut=haut,haar=haar,auge=auge,bart=bart,groesse=groesse};foreach(var (f,w) in regler)g.Setze((int)f,w);return g;
 }
}
}
