using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Anzeige der Sammelstelle, des Vorrats und des Farbsud-Auftrags (links, unter dem Wegweiser).
public partial class Ablauf {
 void KraeuterHud(){
   var f=fahrt;
   if(f==null||f.probe||!f.g.Bruch||f.k.heimkehr>0)return;
   f.KraeuterAnzeige(out var kopf,out var stoff,out var auftrag,out float fortschritt);
   bool ufer=(f.p.ort-Wasserreise.Becken).sqrMagnitude<20f*20f;
   if(kopf==null&&stoff==null&&auftrag==null&&!ufer)return;
   if(nachLage){
     // Die Stelle selbst ist die Neuigkeit, nicht jeder Meter; ernten lässt sie sich jederzeit
     int weit=kopf==null?-1:kopf.IndexOf(" in etwa ");if(weit>0&&(vorOrtZahl>0||!HudZeile("stelle "+kopf.Substring(0,weit))))kopf=null;
     if(stoff!=null&&!HudZeile("stoff "+stoff))stoff=null;
     if(auftrag!=null&&!HudZeile("sud "+auftrag))auftrag=null;
     if(ufer&&!HudZeile("ufer "+f.UferNachweise))ufer=false;
   }
   if(kopf!=null){
     float vorher=hudLinks;Statuszeile(null,kopf.Replace(" schonend ernten"," ernten"),f.KraeuterAktiv?Gold:Wasser,false);
     if(f.KraeuterAktiv&&hudLinks>vorher)u.Balken(30,hudLinks/u.lupe-13,302,3,fortschritt,Gold);
   }
   if(stoff!=null)Statuszeile(null,stoff,Gold,false);
   if(auftrag!=null)Statuszeile(null,auftrag,Gold,false);
   if(ufer)Statuszeile(null,"Weiherarten   "+f.UferNachweise+" / 3",Wasser,false);
 }
}
}
