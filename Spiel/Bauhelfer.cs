using UnityEngine;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
// Menü am beschädigten Haus, Holz aus gestürzten Bäumen und die sichtbare Hilfe mit dem Baukarren (D07).
public partial class Ablauf {
 Gestalt bauhelfer;Handelskarren baukarren;
 public bool HausHinweis(){
   var f=fahrt;if(f==null||!f.g.Bruch||f.probe||f.k.gefahr>0||f.p.hp<=0)return false;
   var baum=f.Baumnah();
   if(baum!=null){if(Handlung("Stamm zu 3 Bauholz zerlegen")&&f.BaumZerlegen(baum))Speichern();}
   int haus=-1;for(int i=0;i<Fahrt.HausAnzahl;i++)if(f.Baustelle(i)>=0&&f.HausRand(i)<=2.8f)haus=i;
   if(haus<0)return baum!=null;
   var h=f.Bau(haus);int t=f.Baustelle(haus);Fahrt.Bedarf(h,t,out int holz,out int stein);
   Ortstafel(344,136,out float x,out float y,(h.schutt[t]?"Schutt: ":"Reparatur: ")+Fahrt.Bauteilname[t],false);x+=6;y-=12;
   u.Wort(h.schutt[t]?"Räumen gibt 1 "+(t<4?"Stein":"Holz")+" zurück":h.bezahlt[t]?"Material eingebaut · "+RoundToInt(h.arbeit[t]*100)+" %":"Braucht "+(stein>0?stein+" Stein, ":"")+holz+" Holz",x+6,y+27,14,Text,0,0,0,1,320);
   u.Wort("Vorrat: "+(h.stein+f.s.baustein)+" Stein · "+(h.holz+f.s.bauholz)+" Holz"+(h.fracht.aktiv?h.fracht.wartet?" · Karren steht":" · Karren unterwegs":h.handwerker>0?" · Hilfe "+CeilToInt(h.handwerker)+" s":""),x+6,y+49,14,Gold,0,0,0,1,320);
   if(f.HausArbeit==haus){if(u.Knopf("Arbeit beenden",x+4,y+76,326,36))f.HausArbeitEnde();}
   else if(u.Knopf(h.schutt[t]?"Schutt räumen":"Bauen",x+4,y+76,326,36))f.HausArbeitStart(haus);
   if(u.Knopf("Material · "+Fahrt.LieferPreis+" Münzen",x+4,y+116,160,36,false,!h.fracht.aktiv)){if(f.MaterialBestellen(haus)){Speichern();Melde("Der Baukarren ist unterwegs.");}else Melde(f.Baugrund);}
   if(u.Knopf("Hilfe · "+Fahrt.HandwerkerPreis+" Münzen",x+170,y+116,160,36,false,h.handwerker<=0)){if(f.HandwerkerRufen(haus)){Speichern();Melde("Eine Hilfskraft arbeitet eine Minute mit.");}else Melde("Dafür fehlen Münzen oder die Hilfe ist an einem anderen Haus.");}
   u.Lupe(1);
   return true;
 }
 void Bauhelferbild(float dt){
   var f=fahrt;Hausbau h=null;if(f.g.Bruch&&!f.probe)foreach(var x in f.Hausbauten)if(x.fracht.aktiv||x.handwerker>0){h=x;break;}
   Vector2 ort=default,blick=default,karren=default;bool sicht=false;
   if(h!=null){
     var b=h.fracht;
     if(b.aktiv){ort=Fahrt.Frachtort(b,b.strecke,out _);karren=Fahrt.Frachtort(b,Max(0,b.strecke-1.35f),out _);blick=Fahrt.Frachtort(b,b.strecke+.3f,out _)-ort;if(blick.sqrMagnitude<.001f)blick=ort-karren;if((ort-karren).sqrMagnitude<.01f)karren=ort-(blick.sqrMagnitude>.001f?blick.normalized:Vector2.up)*1.35f;}
     else{int t=Max(0,f.Baustelle(h.haus));var mitte=Fahrt.Teilort(h.haus,t);var aus=(mitte-Fahrt.HausOrt[h.haus]).normalized;ort=mitte+aus*1.1f;for(float l=0;l<4&&!f.g.Frei(ort,.34f,f.Offen);l+=.4f)ort+=aus*.4f;blick=mitte-ort;}
     sicht=(ort-f.p.ort).sqrMagnitude<1600;
   }
   if(bauhelfer==null&&sicht){bauhelfer=GastImSpiel(3);baukarren=new Handelskarren();}
   if(bauhelfer==null)return;
   bool erst=!bauhelfer.ort.gameObject.activeSelf;bauhelfer.Zeige(sicht);baukarren.Zeige(sicht&&h.fracht.aktiv);if(!sicht||!h.fracht.aktiv)BaukarrenLesen(f,h,false,dt);if(!sicht)return;
   float w=Fahrt.Winkel(blick);var vor=Fahrt.Richtung(w);bauhelfer.ort.SetPositionAndRotation(f.g.Szene(ort+(h.fracht.aktiv?vor*.45f:Vector2.zero)),Quaternion.Euler(0,-w*Rad2Deg,0));
   Gastwetter(bauhelfer);bauhelfer.Spiele(h.fracht.aktiv?h.fracht.wartet?"idle":"move":h.schutt[Max(0,f.Baustelle(h.haus))]||f.Baustelle(h.haus)>=0?"action":"idle",f.k.Bild,erst?1:dt);
   if(!h.fracht.aktiv)return;
   var seite=new Vector2(vor.y,-vor.x)*.78f;float boden=f.g.Hoehe(karren);
   baukarren.Setze(f.g.Szene(karren),w,h.fracht.holz+h.fracht.stein,f.g.Hoehe(karren-seite)-boden,f.g.Hoehe(karren+seite)-boden,dt:erst?0:dt);BaukarrenLesen(f,h,true,erst?0:dt);
   var hof=bauhelfer.kopf?.hof;if(hof==null)return;var sk=hof.r;
   if(sk.mass.nr.TryGetValue("hand_r",out int hr)&&sk.mass.nr.TryGetValue("hand_l",out int hl))
     // Index 0 der Deichsel liegt an der rechten Hand (siehe Handelskarren.Ansatz).
     baukarren.Griffe(hof.figur.TransformPoint(sk.stelle[hr]+sk.drehung[hr]*Hofstaat.Punkt+Vector3.up*sk.hoehe),hof.figur.TransformPoint(sk.stelle[hl]+sk.drehung[hl]*Hofstaat.Punkt+Vector3.up*sk.hoehe));
 }
 void BauhelferEnde(){if(bauhelfer!=null){bauhelfer.Zeige(false);bauhelfer.Dispose();bauhelfer=null;}baukarren?.Dispose();baukarren=null;Baukarren.Aus();}
}
}
