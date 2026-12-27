using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// K3: Der Tiergefährte läuft um Leute, Vieh, Karren und Gefährten herum statt durch sie hindurch und macht Platz, wenn jemand kommt.
// Die Körper liefert Platz.cs, dieselbe Quelle wie für die Spielfigur. Wände und Bäume kennt weiter Gebiet.Gehe.
public partial class Fahrt {
 const float TierVoraus=1.7f;
 [NonSerialized]readonly List<PlatzKoerper> tierNah=new List<PlatzKoerper>(12);[NonSerialized]float tierNahZeit=-1;
 // Läuft nach dem Schritt der Spielfigur; deren Liste platzNah wird vor jedem ihrer Schritte neu gesammelt.
 void TierNahSammeln(Grosstier t){
  if(k.zeit>=tierNahZeit&&k.zeit<tierNahZeit+.12f)return;tierNahZeit=k.zeit;tierNah.Clear();
  float weit=Vector2.Distance(p.ort,t.ort)+4;if(weit>30)return;
  PlatzSammeln(p.ort,weit);foreach(var x in platzNah)if((x.mitte-t.ort).sqrMagnitude<16)tierNah.Add(x);platzNah.Clear();
  void Mensch(Vector2 q){float h=g.Hoehe(q);tierNah.Add(new PlatzKoerper{mitte=q,radius=.62f,unten=h,oben=h+1.8f});}
  if(GruppeDa)foreach(var c in s.gruppe)if(c.hp>0&&(c.ort-t.ort).sqrMagnitude<16)Mensch(c.ort);
 }
 bool TierLuft(Vector2 q,float extra){
  foreach(var x in tierNah){var d=q-x.mitte;d-=x.achse*Clamp(Vector2.Dot(d,x.achse),-x.halb,x.halb);float r=x.radius+extra;if(d.sqrMagnitude<r*r)return false;}
  return (q-p.ort).sqrMagnitude>.36f;
 }
 bool TierBahn(Vector2 von,Vector2 richtung,float weit){
  for(float l=.3f;l<weit+.01f;l+=.28f)if(!TierLuft(von+richtung*Min(l,weit),.05f))return false;return true;
 }
 // Richtet den nächsten Wegpunkt so, dass die kommenden anderthalb Meter frei sind; bevorzugt die zuletzt gewählte Seite.
 Vector2 TierUmgehen(Grosstier t,Vector2 punkt){
  TierNahSammeln(t);var d=punkt-t.ort;float weit=Min(TierVoraus,d.magnitude);if(weit<.05f)return punkt;d.Normalize();
  if(TierBahn(t.ort,d,weit)){t.seite=0;return punkt;}
  float w=Winkel(d);int erst=t.seite==0?1:t.seite;
  for(int i=1;i<=7;i++)for(int j=0;j<2;j++){
   int seite=j==0?erst:-erst;var r=Richtung(w+seite*i*.32f);
   if(!TierBahn(t.ort,r,1.2f)||!g.Direkt(t.ort,t.ort+r*1.2f,.36f,Offen))continue;t.seite=seite;return t.ort+r*1.2f;
  }
  return punkt;
 }
 // Letzte Sicherung: Ein Schritt in einen Körper hinein wird auf dessen Rand gekürzt.
 Vector2 TierLeib(Vector2 von,Vector2 nach){
  var schritt=nach-von;float fuss=g.Hoehe(von);foreach(var x in tierNah)schritt=x.Begrenze(von,schritt,fuss);
  if((schritt-(nach-von)).sqrMagnitude<1e-12f)return nach;
  foreach(var x in tierNah)if((x.Begrenze(von,schritt,fuss)-schritt).sqrMagnitude>1e-9f)return von;
  return g.Gehe(von,schritt,.36f,Offen);
 }
 // Steht das Tier jemandem im Weg, geht es ein Stück zur Seite.
 bool TierPlatzmachen(Grosstier b,float dt){
  TierNahSammeln(b);if(TierLuft(b.ort,.02f))return false;
  Vector2 best=b.ort;float wert=99;
  for(int j=1;j<=3;j++)for(int i=0;i<12;i++){
   var q=b.ort+Richtung(i*PI/6)*(j*.55f);if(!TierLuft(q,.2f)||!TierStand(q)||!g.Direkt(b.ort,q,.36f,Offen))continue;
   float w=j*.55f+Vector2.Distance(q,p.ort)*.15f;if(w<wert){wert=w;best=q;}
  }
  if(wert>=99)return false;
  b.liegen=Min(b.liegen,.29f);return TierGehe(b,best,b.Werte.geh*1.6f,dt,.12f);
 }
}
}
