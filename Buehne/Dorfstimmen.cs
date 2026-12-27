using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O11: Spielt die Rufe aus Fahrt.DorfRufe. Je Person höchstens ein Ruf zugleich, leiser mit der Entfernung.
// Fehlt eine Aufnahme, bleibt der Ruf stumm und der Text steht wie bisher.
public sealed class Dorfstimmen:IDisposable {
 const int Zugleich=4;
 sealed class Mund {public AudioSource ton;public string id;public Vector2 ort;public int rang;public float weite;}
 readonly GameObject wurzel;readonly Dictionary<string,Mund> leute=new Dictionary<string,Mund>();
 readonly Dictionary<string,AudioClip[]> satz=new Dictionary<string,AudioClip[]>();readonly Dictionary<string,int> zuletzt=new Dictionary<string,int>();
 readonly System.Random zufall=new System.Random();bool beendet;
 public int Gespielt{get;private set;}
 public Dorfstimmen(Transform eltern){wurzel=Daten.Gruppe("Dorfstimmen",eltern);}
 AudioClip[] Satz(string schluessel){
  if(satz.TryGetValue(schluessel,out var a))return a;var l=new List<AudioClip>();
  for(int i=0;i<8;i++){var c=Resources.Load<AudioClip>("Audio/Dorf/"+schluessel+"-"+i);if(!c)break;l.Add(c);}
  return satz[schluessel]=l.ToArray();
 }
 // Nie zweimal hintereinander dieselbe Fassung.
 AudioClip Auswahl(string schluessel){
  var a=Satz(schluessel);if(a.Length==0)return null;int alt=zuletzt.TryGetValue(schluessel,out int z)&&a.Length>1?z:-1,i=zufall.Next(a.Length-(alt<0?0:1));if(alt>=0&&i>=alt)i++;zuletzt[schluessel]=i;return a[i];
 }
 public static float Pegel(float d,float weite)=>(1-SmoothStep(0,1,InverseLerp(weite*.6f,weite,d)))/(1+Max(0,d-4)*Max(0,d-4)/90f);
 void Richte(Mund m,Fahrt f,Transform cam,float laut,float mix){
  var q=f.RufOrt(m.id);if(q.HasValue)m.ort=q.Value;var r=f.g.Szene(m.ort,1.6f)-cam.position;float d=Vector2.Distance(m.ort,f.p.ort),b=r.magnitude;
  m.ton.panStereo=Lerp(m.ton.panStereo,.7f*Vector3.Dot(r,cam.right)/Max(1.7f,b),mix);m.ton.volume=Lerp(m.ton.volume,laut*Pegel(d,m.weite),mix);
 }
 public void Tick(Fahrt f,Transform cam,float dt,float laut,bool erzaehlt){
  if(beendet||f==null||!cam)return;if(erzaehlt)laut*=.35f;int laufen=0;
  foreach(var m in leute.Values)if(m.ton.isPlaying){laufen++;Richte(m,f,cam,laut,1-Exp(-Max(dt,.004f)*12));}
  foreach(var r in f.DorfRufe){
   if(laut<=0)break;if(!leute.TryGetValue(r.stimme,out var m)){m=new Mund{ton=wurzel.AddComponent<AudioSource>()};m.ton.playOnAwake=false;m.ton.spatialBlend=0;m.ton.dopplerLevel=0;leute[r.stimme]=m;}
   bool spricht=m.ton.isPlaying;if(spricht&&r.rang<=m.rang||!spricht&&laufen>=(r.rang>=3?Zugleich:2))continue;
   var c=Auswahl(r.stimme+"-"+r.anlass);if(!c)continue;if(spricht)m.ton.Stop();else laufen++;
   m.id=r.id;m.ort=r.ort;m.rang=r.rang;m.weite=r.weite;m.ton.clip=c;m.ton.pitch=Lerp(.98f,1.02f,(float)zufall.NextDouble());Richte(m,f,cam,laut,1);m.ton.Play();Gespielt++;
  }
  f.DorfRufe.Clear();
 }
 public void Dispose(){if(beendet)return;beendet=true;Daten.Entferne(wurzel);leute.Clear();satz.Clear();}
}
}
