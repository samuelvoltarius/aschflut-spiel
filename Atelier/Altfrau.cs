using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ältere Dorfbewohnerin (O44, Muster): eigener Kopf aus der Gastfigur mit Altersform, Kopftuch, Schultertuch und langes Kleid.
// Haltung, Blick und Mimik kommen aus Leben. Nur Darstellung, kein Spielzustand.
internal sealed partial class Altfrau:IDisposable {
 readonly Gastkopf gast;readonly Hofstaat hof;readonly Skelett sk;
 readonly List<UnityEngine.Object> eigen=new List<UnityEngine.Object>();
 public readonly Leben Regung=new Leben{selbst=false,schwere=1.45f,schulter=2,freundlich=.34f,stuetze=-.3f,rock=true};
 public float Wind=.35f;
 float t,gehen,neige;
 public Altfrau(Gestalt g){
  gast=g.kopf;hof=gast.hof;sk=hof.r;sk.leben=Regung;hof.figur.localScale=gast.person!=null?Vector3.one*gast.person.gestalt.Mass:new Vector3(.985f,.945f,.985f);
  if(gast.person==null)gast.Altern(1,eigen);Kleiden();gast.Berufspose=Pose;
 }
 partial void Kleiden();partial void Stoff(float dt);
 void Pose(string art,float zeit,float dt){
  t=zeit;bool geht=art=="move"||art=="run",rennt=false; // sie rennt nicht, sie eilt mit kurzen, schweren Schritten
  gehen=MoveTowards(gehen,geht||rennt?1:0,dt>.25f?1:dt/.3f);
  hof.figur.localPosition=Vector3.down*.013f;
  sk.Probe(rennt?"laufen":geht?"gehen":"ruhe",rennt?Regung.Laufzeit:geht?Regung.Gangzeit:Regung.Ruhezeit,dt,true,dt>.25f?0:.42f);
  Beugen(sk,1);
  float w=(1-gehen)*(1-Clamp01(Regung.Angst*1.6f));Handhaltung(sk,w*w*(3-2*w));Regung.Geste(sk,0);Regung.Flutarme(sk);
  Setzen();
  hof.Umhang(t,gehen,.15f+Wind);Stoff(dt);
 }
 void Setzen(){sk.Anwenden();var q=sk.drehung[sk.kopf];gast.hals.SetLocalPositionAndRotation(sk.stelle[sk.kopf]+Vector3.up*sk.hoehe-q*Daten.V(sk.mass.rest,3*sk.kopf),q);}
 // Runder oberer Rücken und vorgeschobener Hals.
 internal static void Beugen(Skelett sk,float w){
  sk.DreheUm(sk.mass.nr["spine_01"],Quaternion.Euler(3*w,0,0));sk.DreheUm(sk.mass.nr["spine_03"],Quaternion.Euler(8*w,0,0));
  sk.DreheUm(sk.mass.nr["neck_01"],Quaternion.Euler(5*w,0,0));sk.DreheUm(sk.kopf,Quaternion.Euler(-14*w,0,0));
 }
 // Gerade Haltung mit freien Armen für die Aufnahme der Sammelfigur.
 internal void Aufnahme(){sk.Probe("ruhe",0,1,true,0);Sammelnetz.Aufstellen(sk);Setzen();}
 // Im Stand ruht die rechte Hand am Tuch vor dem Leib, die linke hängt. Bei Schreck und Gang lösen sich beide.
 internal static void Handhaltung(Skelett sk,float w){
  var nr=sk.mass.nr;if(w<=.01f)return;
  int o=nr["upperarm_r"],u=nr["lowerarm_r"],h=nr["hand_r"];var b=sk.stelle[nr["spine_01"]];
  sk.Kette(o,u,h,Vector3.Lerp(sk.stelle[h],new Vector3(b.x+.050f,b.y+.015f,b.z+.222f),w),Vector3.Lerp(sk.stelle[u],new Vector3(b.x+.36f,b.y+.08f,b.z-.02f),w),1);
 }
 public void Dispose(){
  if(gast.Berufspose==Pose)gast.Berufspose=null;sk.leben=null;if(hof.mantel)hof.mantel.enabled=true;foreach(var o in eigen)if(o)UnityEngine.Object.Destroy(o);
 }
}
}
