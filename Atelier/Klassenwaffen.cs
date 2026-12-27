using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace Aschflut {
// Waffen, Zweitstück und Halter der neuen Klassen (Modelle aus Modelle/klassen, Netze über Dinge.cs).
// Eine Klasse ohne Zeile in der Tafel behält die alten Waffen. Rechts hängt am Platz der Klinge, links am Platz des Schilds:
// Ziehen, Wegstecken und Wechseln rechnet weiter Insignien.cs, hier stehen nur Modell, Griffpunkte und Ablage.
public sealed class Klassenwaffen {
 public sealed class Zeile {
  public string rechts,links,halter,ablageRechts,ablageLinks,spitze;
  public bool linksRuht;               // das linke Stück bleibt auf dem Rücken (Laute im Kampf)
  public Vector2 stand,gang,linksKipp; // Neigung und Gier in Grad, außerhalb des Schlags; gemessen in klassen-modelle.md
 }
 public static readonly Dictionary<int,Zeile> Tafel=new Dictionary<int,Zeile>{
  {Glockenlehre.Klasse,new Zeile{rechts="glockenhueter-hammer",links="glockenhueter-glocke",halter="glockenhueter-halter",ablageRechts="ablage_hammer",ablageLinks="ablage_glocke",spitze="schlagflaeche",stand=new Vector2(16,20),gang=new Vector2(20,10),linksKipp=new Vector2(10,40)}},
  {Spielmannslehre.Klasse,new Zeile{rechts="spielmann-klinge",links="spielmann-laute",halter="spielmann-halter",ablageRechts="ablage_klinge",ablageLinks="ablage_laute",spitze="spitze",linksRuht=true,stand=new Vector2(20,10),gang=new Vector2(20,10)}},
 };
 // Drei Modelle je Klasse: schlicht, selten, legendär.
 public static int Stufe(int rang)=>rang>=4?3:rang==3?2:1;
 public static int StufeNachLevel(int level)=>level>=15?3:level>=8?2:1;

 readonly Spielerin h;readonly Gestalt klinge,schild;readonly GameObject alteKlinge;
 Zeile zeile;Ding rechts,links,halter;string gebaut="";
 readonly List<(Transform t,string teil)> halterTeile=new List<(Transform,string)>();
 readonly List<(Transform t,V dreh)> pendel=new List<(Transform,V)>();
 readonly Dictionary<string,Griff> punkte=new Dictionary<string,Griff>();
 Q pendelLage=Q.identity;float kipp=1,lauf,verstaut;
 internal Klassenwaffen(Spielerin h,Gestalt klinge,Gestalt schild,GameObject alteKlinge){this.h=h;this.klinge=klinge;this.schild=schild;this.alteKlinge=alteKlinge;}
 public bool An=>zeile!=null;
 public bool Eigen(int i)=>An&&(i==2&&rechts||i==3&&links);
 public bool Ruht(int i)=>i==3&&An&&zeile.linksRuht;
 internal Transform Zweitstueck=>links?schild.ort:null; // für eigene Haltungen, z. B. die gespielte Laute im Vorspann
 public string Bericht=>gebaut;
 // 1: Das Zweitstück hängt im Halter, weil beide Hände die rechte Waffe führen.
 public float Verstaut=>Eigen(3)&&!zeile.linksRuht?SmoothStep(0,1,verstaut):0;
 // Abstand des Zweitstücks von seiner Ablage in Metern.
 public float LinksAb=>Eigen(3)?(schild.ort.localPosition-linksSoll).magnitude:99;
 // So weit hat sich der Körper nach dem Setzen des Halters noch bewegt, in Metern.
 public float HalterAb{get{float ab=0;foreach(var (t,teil) in halterTeile){int j=Gelenk(teil=="becken"?"pelvis":null);ab=Max(ab,(t.localPosition-h.rig.stelle[j]-V.up*h.rig.hoehe).magnitude);}return ab;}}
 V linksSoll;

 // Jedes Bild erlaubt; baut nur bei einem Wechsel um. klasse -1 oder ohne Zeile: alte Waffen.
 public void Setze(int klasse,int stufe){
  Tafel.TryGetValue(klasse,out var z);if(z!=null&&(!Dinge.Da(z.rechts+"-"+stufe)||!Dinge.Da(z.halter)))z=null;
  string neu=z==null?"":z.rechts+"-"+stufe+(h.formMann?" mann":"");if(neu==gebaut)return;
  Weg();gebaut=neu;zeile=z;Alt(z==null);if(z==null)return;
  int ebene=klinge.netze[0].gameObject.layer;string halterName=z.halter+(h.formMann&&Dinge.Da(z.halter+Dinge.Mann)?Dinge.Mann:"");
  rechts=Dinge.Setze(z.rechts+"-"+stufe,klinge.ort,ebene);links=Dinge.Setze(z.links+"-"+stufe,schild.ort,ebene);halter=Dinge.Setze(halterName,h.ort,ebene);
  Lies(z.rechts+"-"+stufe,"");Lies(z.links+"-"+stufe,"links ");Lies(halterName,"");
  foreach(Transform t in halter.transform)halterTeile.Add((t,t.name.Split(' ')[0]));
  if(links)foreach(Transform t in links.transform)if(t.name.StartsWith("kloeppel"))pendel.Add((t,drehpunkt));
 }
 // Die alten Netze bleiben geladen, sie werden nur nicht gezeichnet.
 void Alt(bool an){
  if(alteKlinge){alteKlinge.SetActive(an);foreach(var r in klinge.netze)r.forceRenderingOff=true;}else foreach(var r in klinge.netze)r.forceRenderingOff=!an;
  foreach(var r in schild.netze)r.forceRenderingOff=!an;
 }
 void Weg(){
  foreach(var d in new[]{rechts,links,halter})if(d){d.gameObject.SetActive(false);UnityEngine.Object.Destroy(d.gameObject);}
  rechts=links=halter=null;zeile=null;halterTeile.Clear();pendel.Clear();punkte.Clear();pendelLage=Q.identity;verstaut=0;
 }
 // ---- Griffpunkte aus dem Netzkopf. Der Mann hat eigene Ablagen, deshalb zählt die Datei, die er trägt.
 [Serializable] sealed class Kopf {public Griff[] griffe;public Fuehrung[] fuehrung;}
 [Serializable] sealed class Griff {public string name,gelenk;public float[] ort,achse,quer;}
 [Serializable] sealed class Fuehrung {public string teil,art;public float[] drehpunkt;}
 static readonly Dictionary<string,Kopf> koepfe=new Dictionary<string,Kopf>();
 V drehpunkt;
 static V F(float[] w)=>w!=null&&w.Length==3?new V(w[0],w[1],w[2]):V.zero;
 void Lies(string id,string vor){
  if(!koepfe.TryGetValue(id,out var k)){
   var d=Resources.Load<TextAsset>(Dinge.Netzpfad(id));var b=d.bytes;Resources.UnloadAsset(d);
   koepfe[id]=k=JsonUtility.FromJson<Kopf>(System.Text.Encoding.UTF8.GetString(b,4,BitConverter.ToInt32(b,0)));
  }
  if(k.griffe!=null)foreach(var g in k.griffe)punkte[vor+g.name]=g;
  if(k.fuehrung!=null)foreach(var f in k.fuehrung)if(f.art=="pendel")drehpunkt=F(f.drehpunkt);
 }
 // Schlagpunkt der rechten Waffe für Lichter und Bahnen.
 public V Spitze=>punkte.TryGetValue(zeile.spitze,out var g)?F(g.ort):V.up*.9f;
 int Gelenk(string name)=>h.rig.mass.nr[string.IsNullOrEmpty(name)?"spine_03":name];
 // Ruhelage auf dem Halter im Raum der Figur.
 public bool Ablage(int i,out V x,out Q q){
  x=default;q=Q.identity;if(!Eigen(i)||!punkte.TryGetValue(i==2?zeile.ablageRechts:zeile.ablageLinks,out var g))return false;
  int j=Gelenk(g.gelenk);var rot=h.rig.drehung[j];V y=F(g.achse),r=F(g.quer);
  x=h.rig.stelle[j]+V.up*h.rig.hoehe+rot*F(g.ort);q=rot*Q.LookRotation(V.Cross(r,y),y);return true;
 }
 // Außerhalb des Schlags kippt die Waffe vom Körper weg, sonst steckt sie in Rock und Rumpf.
 public Q Haltung(int i,Q lage){
  if(!Eigen(i)||kipp<=0)return lage;var w=i==3?zeile.linksKipp:Vector2.Lerp(zeile.stand,zeile.gang,lauf);float v=i==2?1:-1;var b=h.rig.drehung[h.rig.becken];
  return Q.Slerp(Q.identity,Q.AngleAxis(w.y*v,b*V.up)*Q.AngleAxis(w.x*v,b*V.forward),kipp)*lage;
 }
 public void Tick(bool schlag,float dt,bool beidhaendig=false){
  if(!An)return;verstaut=dt>0?MoveTowards(verstaut,beidhaendig?1:0,dt/.16f):beidhaendig?1:0;if(Ablage(3,out var ls,out _))linksSoll=ls;float ziel=schlag?0:1,ziel2=Clamp01(h.rig.laufAnteil*2);
  kipp=dt>0?MoveTowards(kipp,ziel,dt/.14f):ziel;lauf=dt>0?MoveTowards(lauf,ziel2,dt/.25f):ziel2;
  foreach(var (t,teil) in halterTeile){int j=Gelenk(teil=="becken"?"pelvis":null);t.localPosition=h.rig.stelle[j]+V.up*h.rig.hoehe;t.localRotation=h.rig.drehung[j];}
  if(pendel.Count==0)return;
  // Der Klöppel hängt, höchstens 20 Grad aus der Mitte, und kommt träge nach.
  var unten=Q.Inverse(links.transform.rotation)*V.down;var soll=Q.RotateTowards(Q.identity,Q.FromToRotation(V.up,unten),20);
  pendelLage=dt>0?Q.Slerp(pendelLage,soll,1-Exp(-dt*11)):soll;foreach(var (t,o) in pendel){t.localRotation=pendelLage;t.localPosition=o-pendelLage*o;}
 }
 public void Schatten(bool an){foreach(var d in new[]{rechts,links,halter})if(d)d.Schatten(an);}
 public void Dispose()=>Weg();
}
}
