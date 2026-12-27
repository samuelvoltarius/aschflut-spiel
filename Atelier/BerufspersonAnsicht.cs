using System;
using UnityEngine;
namespace Aschflut {
// Visual adapter for one already resolved resident. It owns no simulation,
// economy, position, clock or items. The caller supplies the real actor state.
public sealed class BerufspersonAnsicht:IDisposable {
 public readonly Spielerin Person;
 public readonly FalkBild Falk;
 public readonly Berufsbild Arbeit=new Berufsbild();
 readonly FalkSatz falkSatz;readonly FalkRangzeichen falkRang;
 readonly Jagdruestung panzer;
 Mesh kurzbart;bool bartFertig;
 readonly Spiegel spiegel;
 readonly int[] angelegt=new int[3];
 public bool IstFalk=>Falk!=null;
 public int FalkTeile=>falkSatz?.SichtbareTeile??0;
 public BerufspersonAnsicht(bool mann,Camera kamera,Spiegel spiegel,float groesse){
  this.spiegel=spiegel;Person=new Spielerin(0,false);Person.ort.name="Berufsperson · Arbeitsrig";
  Person.ort.localScale=Vector3.one*groesse;Person.gewebe.niveau=Auftritt.Grund;
  if(!mann)Person.Frisieren(kamera,0);else if(Person.flaum!=null)Person.flaum.aktiv=false;
  foreach(var renderer in Person.ort.GetComponentsInChildren<Renderer>(true))renderer.gameObject.layer=28;
  spiegel?.Person(Person);
  if(mann){Falk=new FalkBild(Person);falkSatz=new FalkSatz(Person,Falk);falkRang=new FalkRangzeichen(Person,Falk);}
  else{panzer=new Jagdruestung(Person,true);panzer.Schatten(spiegel);}
 }
 public void Sichtbar(bool sichtbar){Person.ort.gameObject.SetActive(sichtbar);if(!sichtbar)Arbeit.Verstecke();}
 public void Tick(string id,NpcKleidung kleid,Vector3 position,Quaternion drehung,bool unterwegs,Berufsvorgang vorgang,Vector3 anker,float zeit,float dt,Action<Skelett> botenpose=null){
  Person.ort.SetPositionAndRotation(position,drehung);Person.ort.gameObject.SetActive(true);
  // Das Kopfprofil steht erst nach dem Aufbau fest, die Ruhepose noch bis zum ersten Falk.Tick.
  if(!bartFertig){bartFertig=true;if(Falk!=null)foreach(var r in Falk.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.enabled&&r.name=="Haar_Kinnbart")kurzbart=Berufsbart.Stutzen(r,Falk.Darstellung.transform,Falk.Gelenk("head"));}
  bool neu=false;for(int slot=0;slot<3;slot++){var fund=kleid?.Stueck(slot);int idAlt=fund?.id??0;
   if(angelegt[slot]!=idAlt){angelegt[slot]=idAlt;if(fund!=null)Person.kombination[slot]=fund.set;neu=true;}}
  if(neu)Person.Anziehen();
  bool arbeitet=vorgang!=null&&vorgang.akteur==id&&vorgang.phase==1;
  Person.stil=Ausruestungsprofile.Stil(kleid?.ausruestungsRolle);
  Person.zeichen.arbeitVerwahrt=Mathf.MoveTowards(Person.zeichen.arbeitVerwahrt,arbeitet?1:0,Mathf.Max(0,dt)*4);
  Person.Pose(unterwegs?"gehen":"ruhe",zeit,dt,true,.15f,unterwegs?.39f:0);
  if(ruhend!=null){ // eigene Ruhehaltung im Stand
   steht=Mathf.MoveTowards(steht,unterwegs||arbeitet||botenpose!=null?0:1,Mathf.Max(0,dt)/.35f);float w=Mathf.SmoothStep(0,1,steht);
   if(w>0){Ruhehaltung.Beine(Person.rig,ruhend,w,zeit);Ruhehaltung.Arm(Person.rig,-1,ruhend.links,w,zeit,ruhend);Ruhehaltung.Arm(Person.rig,1,ruhend.rechts,w,zeit,ruhend);Person.rig.Anwenden();}
  }
  if(!arbeitet)botenpose?.Invoke(Person.rig);
  if(arbeitet){Arbeit.Zeige(Person.rig,vorgang,id,anker);Person.rig.Anwenden();}else Arbeit.Verstecke();
  if(Falk!=null){if(Zunfttuch.Stand(id,out var z))Falk.Zunft(z);Falk.Tick();falkSatz.Anlegen(kleid?.Stueck(0),kleid?.Stueck(1),kleid?.Stueck(2));falkRang.Anlegen(kleid?.Stueck(0));}
  else panzer.Anlegen(kleid?.Stueck(0),kleid?.Stueck(1),kleid?.Stueck(2));
 }
 // Körper- und Gesichtsform der Dorfperson. Erst nach dem ersten Tick, dann steht der gestutzte Bart.
 Dorfperson form,ruhend;bool gekleidet;Dorfkleid umriss;float steht=1;
 internal void Kleiden(Dorfperson p){
  if(gekleidet||Falk==null)return;gekleidet=true;foreach(var r in Falk.Darstellung.GetComponentsInChildren<SkinnedMeshRenderer>(true))foreach(var m in r.sharedMaterials)if(m&&m.HasProperty("_Farbe")&&!r.name.StartsWith("Dorfkleid"))Dorfmann.Faerben(m,p);
  umriss??=new Dorfkleid(Falk.Darstellung.transform,p);ruhend=p;
 }
 internal void Formen(Dorfperson p){
  if(form!=null||Falk==null||!bartFertig)return;form=p;Person.Gestalten(p.gestalt,null);
  if(Person.form!=null){Person.form.fuelle=p.fuelle;}
  Falk.Gestalten(p.gestalt);
  foreach(var r in Falk.Darstellung.GetComponentsInChildren<Renderer>(true)){
   if(r.name=="Haar_Kinnbart"&&!(r is SkinnedMeshRenderer))r.enabled=p.gestalt.bart==2;
   foreach(var m in r.sharedMaterials)if(m&&m.HasProperty("_Art")){int art=m.GetInt("_Art");if(art==50){m.SetFloat("_Alter",p.Alter);m.SetFloat("_Haarschnitt",p.schnitt);m.SetFloat("_Stoppeln",1);}else if(art==53)m.SetFloat("_Haarschnitt",p.schnitt);}
  }
  gekleidet=false;Kleiden(p);Dorfmann.Haarton(Falk.Darstellung.transform,p);
 }
 internal void Entformen(){if(form==null)return;form=null;Person.form?.Setze(null,true);}
 public void Dispose(){Arbeit.Dispose();umriss?.Dispose();falkRang?.Dispose();falkSatz?.Dispose();Falk?.Dispose();if(kurzbart)UnityEngine.Object.Destroy(kurzbart);panzer?.Dispose();spiegel?.Vergiss(Person);Person.Dispose();}
}
}
