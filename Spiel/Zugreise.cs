using UnityEngine;
namespace Aschflut {
public partial class Fahrt {
 public const float ZugMaxMasse=650f;
 public bool ZugtierWunsch(){
   if(!HaendlerErreichbar())return false;var r=Markt.routen[0];
   if(!Markt.zugtier&&280+35*r.Menge>ZugMaxMasse){Sage("Die Fracht ist für das Zugtier zu schwer.");return false;}
   if(!ZugSicher(r)){Sage("Hier ist kein sicherer Platz für das Tier.");return false;}
   r.ZugWechsel=Markt.zugtier?2:1;geaendert=true;return true;
 }
 bool ZugSicher(Handelsroute r){
   Vector2 p0=Handelsposition(r),p1=HandelspositionBei(r,Mathf.Min(1,r.Fortschritt+1.2f/HandelswegLaenge(r)));
   if(!WagenFreierPunkt(p1)||!ZugWegFrei(r,r.Fortschritt,Mathf.Min(1,r.Fortschritt+.55f/HandelswegLaenge(r)))||(WagenHitze!=null&&WagenHitze(p1)>.25f))return false;
   foreach(var m in k.gegner)if(m.hp>0&&(m.ort-p0).sqrMagnitude<64)return false;
   return true;
 }
 // The animal follows the same navigable route ahead of the cart. Check the
 // whole swept segment, water/closures and a continuous terrain height change.
 public bool ZugWegFrei(Handelsroute r,float von,float bis){
   if(r==null||r.Weg==null||r.Weg.Count<2)return false;
   float laenge=HandelswegLaenge(r);if(laenge<=.01f)return false;
   float offset=.65f/laenge;Vector2 a=HandelspositionBei(r,Mathf.Clamp01(von+offset)),b=HandelspositionBei(r,Mathf.Clamp01(bis+offset));
   float d=Vector2.Distance(a,b);
   return WagenRollt(a)&&WagenRollt(b)&&WagenRollt(a,b)&&
     Mathf.Abs(g.Hoehe(a)-g.Hoehe(b))<=.12f+1.0f*d;
 }
 public bool ZugProviant(){
   if(!HaendlerErreichbar()||!Markt.zugtier||Markt.muenzen<4||Markt.zugFutter>=9999||Markt.zugWasser>=9999)return false;
   Markt.muenzen-=4;Markt.zugFutter++;Markt.zugWasser++;geaendert=true;return true;
 }
 // A safe halt counts down only when the cart has physically stopped.
 bool ZugSchritt(Handelsroute r,float dt,float hitze){
   var m=Markt;if(r.ZugWechsel>0&&r.Tempo<.05f&&!r.Angehalten){
     if(!ZugSicher(r)){r.ZugWechsel=0;Sage("Der Wechselplatz ist nicht mehr sicher.");return false;}
     m.zugtier=r.ZugWechsel==1;r.ZugWechsel=0;
     if(m.zugtier&&!m.zugInit){m.zugInit=true;m.zugFutter=m.zugWasser=3;}
     if(m.zugtier&&m.zugkraft==null)m.zugkraft=new Erschoepfung.Zustand();
   }
   if(!m.zugtier)return r.ZugWechsel>0;
   if(m.zugkraft==null)m.zugkraft=new Erschoepfung.Zustand();
   if(hitze>.55f)r.ZugNotzeit=5;else r.ZugNotzeit=Mathf.Max(0,r.ZugNotzeit-dt);
   bool gefahr=r.Angehalten||r.UeberfallPhase==2;
   m.zugHunger=Mathf.Clamp01(m.zugHunger+dt*(r.Tempo>.05f?.0012f:.00025f));
   m.zugDurst=Mathf.Clamp01(m.zugDurst+dt*(r.Tempo>.05f?.002f:.0003f));
   if(!gefahr&&r.ZugNotzeit<=0&&r.ZugHalt<=0&&(m.zugHunger>=.65f||m.zugDurst>=.65f))r.ZugHalt=10;
   if(r.ZugHalt>0&&r.Tempo<.05f&&!gefahr&&r.ZugNotzeit<=0){
     r.ZugHalt=Mathf.Max(0,r.ZugHalt-dt);
     if(r.ZugHalt<=0){
       if(m.zugFutter>0){m.zugFutter--;m.zugHunger=Mathf.Max(0,m.zugHunger-.65f);}
       if(m.zugWasser>0){m.zugWasser--;m.zugDurst=Mathf.Max(0,m.zugDurst-.65f);}
       if(m.zugHunger>=.65f||m.zugDurst>=.65f)r.ZugHalt=10;
     }
   }
   return r.ZugWechsel>0||r.ZugNotzeit>0||(!gefahr&&r.ZugHalt>0)||280+35*r.Menge>ZugMaxMasse;
 }
}
}
