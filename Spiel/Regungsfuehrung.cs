using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Was eine Person im Dorf gerade erlebt, übersetzt in Blick und Ausdruck (O118). Eine Quelle für alle Darstellungen, auch für O116 (Schubkarre).
public partial class Ablauf {
 sealed class Regungsstand{public float nah;public bool gegruesst;}
 readonly Dictionary<Leben,Regungsstand> regungen=new Dictionary<Leben,Regungsstand>();
 // hand: Weltort, an dem die Hände arbeiten; null = keine Arbeit. last 0..1. id nennt die Person aus dem Dorfleben, falls bekannt.
 void RegungFuehren(Leben l,string id,Vector2 ort,Vector3? hand,float last,float dt){
  if(l==null||fahrt==null)return;var f=fahrt;if(regungen.Count>64)regungen.Clear();if(!regungen.TryGetValue(l,out var st))regungen[l]=st=new Regungsstand();
  DorfPerson a=null;var leute=f.Dorf?.leute;if(id!=null&&leute!=null)foreach(var x in leute)if(x.id==id){a=x;break;}
  l.last=last;l.konzentration=hand.HasValue?.8f:0;l.muede=a!=null?Clamp01((a.muede-55)/40f):0;
  float d=Vector2.Distance(ort,f.p.ort);bool redet=a!=null&&a.rede>f.k.zeit;
  bool flieht=a!=null&&a.zweck==Dorfzweck.Flucht&&a.stufe>0;
  // Gefahr geht vor Gespräch, Gespräch vor Arbeit, Arbeit vor Neugier.
  if(flieht){if(!l.gefahr.HasValue)l.Erschrick(f.g.Szene(ort,1)+Vector3.right*4,.8f);l.partner=null;l.rede=0;return;}
  if(l.gefahr.HasValue&&a!=null)l.gefahr=null;
  if(redet){
   l.partner=f.g.Szene(a.Blick,1.5f);var b=string.IsNullOrEmpty(a.partner)?null:a.partner;
   // Zwei reden im Wechsel; mit der Spielfigur spricht nur die Person.
   l.rede=b==null?1:(FloorToInt(f.k.zeit/2.6f)+(string.CompareOrdinal(id,b)<0?1:0))%2==0?1:2;return;
  }
  l.rede=0;
  if(hand.HasValue){l.partner=hand;st.nah=0;return;}
  bool sieht=d<(l.partner.HasValue?6.5f:5.5f);l.partner=sieht?held.rig.Kopf:(Vector3?)null;
  if(d<3.6f){st.nah+=dt;if(st.nah>.35f&&!st.gegruesst){st.gegruesst=true;l.Gruesse();}}else if(d>9){st.nah=0;st.gegruesst=false;}
  if(d<3&&f.p.tempo<.2f)l.rede=2;
 }
}
}
