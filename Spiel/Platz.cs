using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
public partial class Fahrt {
 // Eine stehende Person ist ein Kreis, ein längeres Tier eine Kapsel entlang der Körperachse.
 // Die Liste ist nur für den aktuellen Fußschritt gültig und enthält keine Objektverweise.
 struct PlatzKoerper {
   public Vector2 mitte,achse;
   public float halb,radius,unten,oben;
   public bool lang=>halb>0;
   public Vector2 Begrenze(Vector2 von,Vector2 schritt,float fuss){
     if(fuss>=oben||fuss+1.80f<=unten)return schritt;
     var d=von-mitte;
     d-=achse*Clamp(Vector2.Dot(d,achse),-halb,halb);
     float l=d.magnitude;
     if(l<.00001f)return schritt; // Aus einer vorhandenen Überdeckung herauslaufen lassen.
     var normal=d/l;
     // Stützgerade am nächsten Körperpunkt. Nur die einwärts gerichtete Komponente kürzen.
     float zuViel=-Vector2.Dot(schritt,normal)-Max(0,l-radius);
     return zuViel>0?schritt+normal*zuViel:schritt;
   }
 }
 readonly List<PlatzKoerper> platzNah=new List<PlatzKoerper>(12);
 internal event Action<Fahrt> PlatzAnzeigen;
 float platzWeite;
 internal void PlatzMerken(Vector3 welt,float radius,float hoch,Vector2 achse=default,float halb=0){
   var mitte=new Vector2(welt.x,-welt.z);
   if(!((mitte-p.ort).sqrMagnitude<=platzWeite)||!(radius>0&&hoch>0)||float.IsNaN(welt.y))return;
   platzNah.Add(new PlatzKoerper{mitte=mitte,radius=radius+.341f,unten=welt.y,oben=welt.y+hoch,
     achse=halb>0?achse.normalized:Vector2.zero,halb=halb});
 }
 void PlatzReittier(Vector2 ort,float winkel,int art){
   if((ort-p.ort).sqrMagnitude>platzWeite)return;
   float r=art==0?.58f:.66f;
   PlatzMerken(g.Szene(ort),r,art==0?2.8f:2.55f,Richtung(winkel),1.15f-r);
 }
 // Körper im Umkreis der Figur für diesen Schritt neu erfassen.
 void PlatzSammeln(Vector2 von,float weit){
   platzNah.Clear();platzWeite=weit*weit;
   var wirt=Wirt;
   if(wirt!=null&&wirt.gebiet==g.id&&(wirt.Ort-von).sqrMagnitude<=platzWeite){
     if(SiedlungsLiegepose(WirtPerson.Id,out var liege,out _))PlatzMerken(liege,.28f,.42f,Vector2.up,.5f);
     else PlatzMerken(g.Szene(wirt.Ort),.34f,1.8f);
   }
   if(g.Bruch&&k.reittierBekannt){
     PlatzReittier(k.reittierOrt,k.reittierWinkel,k.reittierArt);
     if(k.reittierZweiBekannt)PlatzReittier(k.reittierOrt2,k.reittierWinkel2,1-k.reittierArt);
   }
   PlatzAnzeigen?.Invoke(this);
 }
 // Nur für Proben: Steht jetzt ein Körper auf der geraden Strecke ab der Figur?
 internal bool PlatzStreckeFrei(Vector2 ziel){
   var von=p.ort;var d=ziel-von;PlatzSammeln(von,d.magnitude+2.5f);
   int n=Max(1,CeilToInt(d.magnitude/.1f));var teil=d/n;
   for(int i=0;i<n;i++){
     var ort=von+teil*i;float fuss=g.HoeheSpieler(ort);
     foreach(var koerper in platzNah)if((koerper.Begrenze(ort,teil,fuss)-teil).sqrMagnitude>1e-10f)return false;
   }
   return true;
 }
 Vector2 PlatzSchritt(Vector2 von,Vector2 schritt){
   if(festZellen==null)return PlatzGang(von,schritt);
   // In kurzen Stücken, damit auch ein schneller Schritt nicht über ein schmales Gestell springt.
   int n=Max(1,CeilToInt(schritt.magnitude/.09f));for(int i=0;i<n;i++)von=FestSchritt(von,PlatzGang(von,schritt/n));return von;
 }
 Vector2 PlatzGang(Vector2 von,Vector2 schritt){
   if(probe||Reitet||FaehrtMit||k.sturzAktiv||Wasser.Schwimmt||FischSpielerImBoot)
     {platzNah.Clear();return g.Gehe(von,schritt,.341f,Offen,true);}
   PlatzSammeln(von,schritt.magnitude+2.5f);
   if(platzNah.Count==0)return g.Gehe(von,schritt,.341f,Offen,true);

   // Wie Gebiet.Gehe in kurze Teilstrecken zerlegen. Auch nach einer seitlichen
   // Korrektur müssen die Karte und alle anderen Körper denselben Schritt zulassen.
   int n=Max(1,CeilToInt(schritt.magnitude/.154f));var teil=schritt/n;
   for(int i=0;i<n;i++){
     var ziel=g.Gehe(von,teil,.341f,Offen,true);
     float fuss=g.HoeheSpieler(von)+Sprung.hub;
     var frei=ziel-von;
     foreach(var koerper in platzNah)frei=koerper.Begrenze(von,frei,fuss);
     if((frei-(ziel-von)).sqrMagnitude>1e-12f){
       ziel=g.Gehe(von,frei,.341f,Offen,true);
       var real=ziel-von;
       foreach(var koerper in platzNah)
         if((koerper.Begrenze(von,real,fuss)-real).sqrMagnitude>1e-9f){ziel=von;break;}
     }
     von=ziel;
   }
   return von;
 }
}

public partial class Ablauf {
 // In der lokalen Szene nur tatsächlich geladene und aktive Darstellungen berücksichtigen.
 void PlatzFiguren(Fahrt f){
   if(weltprobeTemporaer||f!=fahrt)return;
   void Person(Transform t){
     if(!t||!t.gameObject.activeInHierarchy)return;
     if(Abs(t.up.y)<.45f)f.PlatzMerken(t.position,.28f,.42f,new Vector2(t.up.x,-t.up.z),.5f);
     else f.PlatzMerken(t.position,.34f,1.8f);
   }
   Person(ratgeber?.ort);Person(schmiedewacht?.SchmiedFigur);
   Person(markthaendler?.ort);Person(bedarfBewohner?.ort);Person(botenGestalt?.ort);
   Person(vorortGestalt?.ort);Person(feldkraft?.ort);Person(feldkraftHero?.ort);
   for(int i=0;i<fachGestalt.Length;i++){Person(fachGestalt[i]?.ort);Person(fachHero[i]?.Person?.ort);}
   if(zugBild!=null&&zugBild.ort&&zugBild.ort.gameObject.activeInHierarchy&&zugWache!=null)
     f.PlatzMerken(zugBild.ort.position,.66f,1.65f,Fahrt.Richtung(zugWache.winkel),.49f);
   if(handelskarren!=null&&markthaendler!=null&&markthaendler.ort&&markthaendler.ort.gameObject.activeInHierarchy){
     var l=handelskarren.RadLinks;var r=handelskarren.RadRechts;
     var vor=new Vector2(r.z-l.z,r.x-l.x).normalized;
     f.PlatzMerken((l+r)*.5f-Vector3.up*.42f,.83f,1.4f,vor,.43f);
   }
   foreach(var x in kettenFigur)if(x!=null&&x.karre&&x.karre.activeInHierarchy){var t=x.karre.transform;f.PlatzMerken(t.position-t.forward*.06f,.32f,.8f,new Vector2(t.forward.x,-t.forward.z),.64f);}
   var herd=f.WirtschaftWeide;
   if(weiden==null||weiden.Entsorgt||herd?.Tiere==null)return;
   foreach(var tier in herd.Tiere){
     if(tier==null||!weiden.IstSichtbar(tier.Id)||!weiden.Position(tier.Id,out var pos,out _,out _))continue;
     // Der seitliche Melkstand liegt bei 0,70 m. Die Länge folgt der Körperachse.
     bool kuh=weiden.ArtVon(tier.Id)==Weideart.Kuh;
     f.PlatzMerken(f.g.Szene(pos),kuh?.35f:.28f,kuh?1.5f:.95f,Fahrt.Richtung(tier.posRichtung),kuh?.54f:.29f);
   }
 }
}
}
