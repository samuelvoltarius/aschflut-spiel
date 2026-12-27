using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Eigene Modelle (Buehne/Dinge.cs) an der Figur und als Beute am Boden. Reine Darstellung.
public partial class Ablauf {
 Ding schieneR,schieneL,ringBild;string schieneArt,ringArt;Transform tragWurzel;
 readonly Dictionary<int,Transform> beuteBild=new Dictionary<int,Transform>();readonly List<int> beuteWeg=new List<int>();
 void DingeTick(){
  if(held!=null){if(!tragWurzel){tragWurzel=Daten.Gruppe("Getragene Dinge",held.ort).transform;schieneArt=ringArt=null;}
   var f=fahrt;var a=f.s.Getragen(1);string s=f.IstFalk?null:Dinge.Kennung(a);if(!Dinge.Da(s))s=null;
   int ebene=held.rig.haut.gameObject.layer;
   if(s!=schieneArt){schieneArt=s;Weg(ref schieneR);Weg(ref schieneL);if(s!=null){schieneR=Dinge.Setze(s,tragWurzel,ebene);schieneL=Dinge.Setze(s,tragWurzel,ebene);}}
   string r=Dinge.Kennung(f.s.Getragen(4));if(!Dinge.Da(r))r=null;
   if(r!=ringArt){ringArt=r;Weg(ref ringBild);if(r!=null)ringBild=Dinge.Setze(r,tragWurzel,ebene);}
   if(schieneR){Schiene(schieneR,"_r",1);Schiene(schieneL,"_l",-1);}
   if(ringBild)RingAmFinger();
  }
  BeuteBilder();Dinge.Tick(cam);
 }
 static void Weg(ref Ding d){if(d)Destroy(d.gameObject);d=null;}
 // Gleiche Unterarmachse wie Atelier/Jagdruestung.cs.
 void Schiene(Ding d,string s,int seite){
  var rig=held.rig;int k=rig.mass.nr["lowerarm"+s],e=rig.mass.nr["hand"+s];
  var oben=(Daten.V(rig.mass.rest,3*k)-Daten.V(rig.mass.rest,3*e)).normalized;
  var t=d.transform;t.localPosition=rig.stelle[k]+Vector3.up*rig.hoehe;
  t.localRotation=rig.drehung[k]*Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward,oben),oben);t.localScale=new Vector3(seite,1,1);
  if(d.gameObject.activeSelf!=held.armreif)d.gameObject.SetActive(held.armreif);
 }
 // Ringfinger der rechten Hand, Schauseite auf dem Handrücken.
 void RingAmFinger(){var (p,q)=RingLage();var t=ringBild.transform;t.localPosition=p;t.localRotation=q;t.localScale=Vector3.one*RingWeite;}
 (Vector3,Quaternion) RingLage(){
  var rig=held.rig;var nr=rig.mass.nr;int k=nr["ring_01_r"];
  Vector3 Ort(string n)=>Daten.V(rig.mass.rest,3*nr[n+"_r"]);
  Vector3 lang=(Ort("ring_02")-Ort("ring_01")),quer=Ort("index_01")-Ort("pinky_01"),handlang=Ort("middle_01")-Ort("hand");
  Vector3 innen=Vector3.Cross(handlang,quer).normalized;   // zur Handfläche, siehe Insignien.Hand
  var ruhe=Quaternion.LookRotation(Vector3.ProjectOnPlane(innen,lang),lang.normalized);
  return(rig.stelle[k]+Vector3.up*rig.hoehe+rig.drehung[k]*(lang*.52f),rig.drehung[k]*ruhe);
 }
 internal static float RingWeite=1f;
 // Beute zeigt das echte Stück. Kleinteile sind vergrößert, damit man sie im Gras erkennt.
 void BeuteBilder(){
  beuteWeg.Clear();foreach(var id in beuteBild.Keys)beuteWeg.Add(id);
  foreach(var q in fahrt.k.beute){
   string art=Dinge.Kennung(q.teil);if(!Dinge.Da(art)||Vector2.Distance(fahrt.p.ort,q.ort)>24)continue;
   beuteWeg.Remove(q.teil.id);
   if(!beuteBild.TryGetValue(q.teil.id,out var t)){t=Daten.Gruppe("Beute "+art,null).transform;Dinge.Setze(art,t,28);beuteBild[q.teil.id]=t;}
   var d=t.GetComponentInChildren<Ding>();float gross=d.Mass.size.magnitude,k=Max(1,.34f/gross);
   d.transform.localPosition=-d.Mass.center;t.localScale=Vector3.one*k;
   t.position=fahrt.g.Szene(q.ort,.78f+.03f*Sin(fahrt.k.Bild*1.7f+q.teil.id));t.rotation=Quaternion.Euler(0,fahrt.k.Bild*38+q.teil.id*70,0)*Quaternion.Euler(art=="schmiedegold"?-24:-52,0,0);
  }
  foreach(int id in beuteWeg){if(beuteBild[id])Destroy(beuteBild[id].gameObject);beuteBild.Remove(id);}
 }
 void DingeSchluss(){Weg(ref schieneR);Weg(ref schieneL);Weg(ref ringBild);schieneArt=ringArt=null;foreach(var t in beuteBild.Values)if(t)Destroy(t.gameObject);beuteBild.Clear();}
}
}
