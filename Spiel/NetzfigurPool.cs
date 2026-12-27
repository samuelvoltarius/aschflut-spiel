using System;using System.Collections.Generic;using UnityEngine;
namespace Aschflut {public partial class Fahrt {
 sealed class NetzPaket {public bool anprobe;public int modell;public string arbeit;public Spielerin person;public Jagdruestung ruestung;public FalkBild falk;public FalkSatz falkSatz;public Dorfkleid umriss;}
 const int NetzPoolGrenze=8;readonly List<NetzPaket> netzPool=new List<NetzPaket>(NetzPoolGrenze);
 NetzPaket NetzPaketNeu(int id,string job=null){NetzPaket p=new NetzPaket{modell=id,arbeit=job};try{p.person=new Spielerin(id==3?1:id,false,true);if(id==3){p.falk=new FalkBild(p.person);p.falk.Tick();p.falkSatz=new FalkSatz(p.person,p.falk);}else p.ruestung=new Jagdruestung(p.person){beruf=job};if(job!=null&&id==3&&!job.StartsWith("#",StringComparison.Ordinal))Zunftstoff.Hemd(p.falk,job);p.person.ort.gameObject.SetActive(false);return p;}catch{NetzPaketWeg(p);throw;}}
 void NetzPaketWeg(NetzPaket p){if(p==null)return;p.umriss?.Dispose();p.ruestung?.Dispose();p.falkSatz?.Dispose();p.falk?.Dispose();p.person?.Dispose();}
 NetzPaket NetzPaketHolen(int modell,string job=null){if(sammelHolt&&anprobe[modell]!=null&&job?.StartsWith("#",StringComparison.Ordinal)!=true){var a=anprobe[modell];anprobe[modell]=null;SammelBeruf(a,job);return a;}for(int i=netzPool.Count-1;i>=0;i--)if(netzPool[i].modell==modell&&netzPool[i].arbeit==job){var p=netzPool[i];netzPool.RemoveAt(i);return p;}return NetzPaketNeu(modell,job);}
 void NetzPaketZurueck(NetzPaket p){if(p==null)return;
  if(!p.person.ort||!NetzAuge){NetzPaketWeg(p);return;} // Spiel wird beendet: Unity hat Figur oder Kamera schon entfernt, nur noch freigeben. Ohne Kamera ließe sich nicht neu frisieren.
  NetzGestaltAnlegen(p,null);if(!p.anprobe)p.falk?.LangbartWeg();p.person.ort.gameObject.SetActive(false);p.person.ort.SetParent(null,false);if(p.anprobe){anprobe[p.modell]=p;return;}if(netzPool.Count>=NetzPoolGrenze){var alt=netzPool[0];netzPool.RemoveAt(0);NetzPaketWeg(alt);}netzPool.Add(p);}
 void NetzPoolLeeren(){FeuerVorratLeeren();foreach(var p in netzPool)NetzPaketWeg(p);netzPool.Clear();for(int i=0;i<4;i++){NetzPaketWeg(anprobe[i]);anprobe[i]=null;}}
 void NetzPoolVorbereiten(){for(int i=0;i<4;i++){if(netzFehler[i]||netzPrefabs[i]==null)continue;try{netzPool.Add(NetzPaketNeu(i));}catch(Exception ex){netzFehler[i]=true;Ablauf.Log("Netzfigur "+i+" konnte nicht vorbereitet werden: "+ex.GetType().Name+" "+ex.Message);}}}
}}
