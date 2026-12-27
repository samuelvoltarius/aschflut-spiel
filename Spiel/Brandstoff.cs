using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Brenn- und Bruchwerte je Material. Laub ist der Zündstoff (trocken schnell, nass zäh),
// Holz und Dach tragen das Feuer weiter, Mauerwerk bricht nur langsam.
public enum Brandart { Laub, Holz, Dach, Mauer }
public struct Brandwert {
 public float Zuendung,Ausbreitung,Bruch,Tempo,Reichweite;
 public static Brandwert Fuer(Brandart art){
  switch(art){
   case Brandart.Laub: return new Brandwert{Zuendung=.8f,Ausbreitung=2.7f,Bruch=.3f,Tempo=1.05f,Reichweite=3.4f};
   case Brandart.Holz: return new Brandwert{Zuendung=2.3f,Ausbreitung=1.15f,Bruch=.88f,Tempo=.56f,Reichweite=4.8f};
   case Brandart.Dach: return new Brandwert{Zuendung=2.7f,Ausbreitung=1.35f,Bruch=.62f,Tempo=.62f,Reichweite=4.4f};
   default: return new Brandwert{Zuendung=5.5f,Ausbreitung=.42f,Bruch=.14f,Tempo=.34f,Reichweite=2.6f};
  }
 }
}
public sealed class Brandknoten {
 public Brandart Art;
 public Vector2 Ort;
 public float Feuchte,Hitze,Brand;
 public int Haus=-1;
 public bool Baum,Faellt,Gefallen;
 public float Fallzeit,FallReichweite,SchlagTakt;
 public bool Brennt=>Brand>0f;
}
// Ausbreitung über benachbarte Stoffe. Wind verschiebt die Ausbreitung nach Lee, Regen und
// Feuchte bremsen Zündung und löschen nasse Ware. Laub wird immer vor Holz, Dach und Mauer
// gerechnet (Priorität). Ohne Feuer und ohne Wetterwechsel bleibt der Tick praktisch leer.
public sealed class Brandstoff {
 public Action<Vector2,Vector2,float> HausSchaden;
 // Ziel des laufenden Hausschlags: 0 Wand, 1 Dach, 2 umstürzender Baum.
 public int Schlagziel{get;private set;}
 public Action<Vector2,Vector2> BaumGefallen;
 readonly Fahrt f;
 readonly Hain hain;
 readonly List<Brandknoten> knoten=new List<Brandknoten>();
 readonly System.Random zufall=new System.Random(8107);
 float wetterWind,wetterRegen,wetterFeuchte;
 public float WindX{get;private set;}
 public float WindY{get;private set;}
 public int Anzahl=>knoten.Count;
 public int Zuendungen{get;private set;}
 public int BaeumeGefallen{get;private set;}
 public int HausGetroffen{get;private set;}
 // Normalized, local heat from already burning nodes; read only, no ignition.
 public float HitzeAm(Vector2 ort){
  float hitze=0;
  foreach(var k in knoten)if(k.Brennt&&!k.Gefallen){
   float d=(k.Ort-ort).sqrMagnitude;
   if(d<36f)hitze=Max(hitze,Clamp01((.4f+k.Brand)/(1f+d*.28f)));
  }
  return hitze;
 }
 // Nächster brennender Stoff und ein Eimer Wasser darauf: nasser Stoff erlischt nach den vorhandenen Regeln.
 public Vector2? Naechster(Vector2 ort,float weite){
  Vector2? best=null;float d=weite*weite;
  foreach(var k in knoten)if(k.Brennt&&!k.Gefallen&&(k.Ort-ort).sqrMagnitude<d){d=(k.Ort-ort).sqrMagnitude;best=k.Ort;}
  return best;
 }
 public void Loesche(Vector2 ort,float r){foreach(var k in knoten)if((k.Ort-ort).sqrMagnitude<r*r)k.Feuchte=1f;}
 public int Brennend{get{int n=0;for(int i=0;i<knoten.Count;i++)if(knoten[i].Brennt)n++;return n;}}
 public Brandstoff(Fahrt fahrt=null,Hain bewuchs=null){
  f=fahrt;hain=bewuchs;
  if(f!=null&&f.g!=null&&f.g.Bruch)PflanzeWelt();
 }
 // Grundbestand im Glockenbruch: Dach- und Mauerteile je Haus, dazu Bäume und Laubnester aus dem Hain.
 void PflanzeWelt(){
  for(int i=0;i<Fahrt.HausAnzahl;i++){
   var mitte=Fahrt.HausOrt[i];
   var r=Fahrt.HausRechts(i);var v=Fahrt.HausVorn(i);
   float hx=Fahrt.HausHalbe.x*.68f,hz=Fahrt.HausHalbe.y*.68f;
   Pflanze(Brandart.Dach,mitte+r*hx+v*hz*.4f,.12f,i);
   Pflanze(Brandart.Dach,mitte-r*hx-v*hz*.4f,.12f,i);
   Pflanze(Brandart.Mauer,mitte+r*hx-v*hz,.12f,i);
   Pflanze(Brandart.Mauer,mitte-r*hx+v*hz,.12f,i);
   if(hain==null)continue;
   var orte=new List<Hain.Baumstelle>();
   hain.SammleBaeume(mitte,15f,orte,5);
   for(int j=0;j<orte.Count;j++){
    var b=orte[j];
    var baum=PflanzeBaum(b.ort,.2f,Max(2.8f,b.hoehe*.55f));
    float a=(float)zufall.NextDouble()*PI*2;
    Pflanze(Brandart.Laub,b.ort+new Vector2(Cos(a),Sin(a))*(.6f+.5f*(float)zufall.NextDouble()),.28f);
   }
  }
 }
 public Brandknoten Pflanze(Brandart art,Vector2 ort,float feuchte=.25f,int haus=-1){
  var k=new Brandknoten{Art=art,Ort=ort,Feuchte=Clamp01(feuchte),Haus=haus};
  knoten.Add(k);return k;
 }
 public Brandknoten PflanzeBaum(Vector2 ort,float feuchte,float reichweite){
  var k=new Brandknoten{Art=Brandart.Holz,Ort=ort,Feuchte=Clamp01(feuchte),Baum=true,FallReichweite=Max(.5f,reichweite)};
  knoten.Add(k);return k;
 }
 public static float Zuendschwelle(Brandknoten k)=>Brandwert.Fuer(k.Art).Zuendung*(1f+2.4f*k.Feuchte);
 // Wetterwechsel: Wind, Regen und Luftfeuchte. Ohne Richtung gilt der Talwind des Hains.
 public void SetzeWetter(float wind,float regen,float feuchte,float zeit=0f,Vector2? richtung=null){
  wetterWind=Max(0f,wind);wetterRegen=Clamp01(regen);wetterFeuchte=Clamp01(feuchte);
  Vector2 w;
  if(richtung.HasValue&&richtung.Value.sqrMagnitude>.0001f)w=richtung.Value.normalized;
  else{
   float az=.351f+.246f*Sin(zeit*.19f)+.186f*Sin(zeit*.082f);
   w=new Vector2(Cos(az),-Sin(az));
  }
  WindX=w.x;WindY=w.y;
 }
 public void Tick(float dt,float wind,float regen,float feuchte,float zeit){
  SetzeWetter(wind,regen,feuchte,zeit);
  Tick(dt);
 }
 // Hitze und leistung auf einen Punkt geben. Trockenes Laub zündet sofort, nasses nur wenn
 // die Hitze seine Feuchteschwelle übersteigt.
 public int Zuende(Vector2 ort,float radius,float leistung){
  int treffer=0;
  if(radius<=0f||leistung<=0f)return 0;
  for(int i=0;i<knoten.Count;i++){
   var k=knoten[i];
   float d=Vector2.Distance(k.Ort,ort);
   if(d>radius||k.Gefallen)continue;
   float abfall=Clamp01(1f-d/Max(radius,.01f));
   k.Hitze+=leistung*abfall*(k.Art==Brandart.Laub?1.6f:1f);
   if(!k.Brennt&&k.Hitze>=Zuendschwelle(k)){Entzuende(k);treffer++;}
  }
  return treffer;
 }
 void Entzuende(Brandknoten k){
  if(k.Brennt)return;
  k.Brand=.05f;k.Hitze=Max(k.Hitze,Zuendschwelle(k));Zuendungen++;
 }
 void WetterAnpassen(float dt){
  float ziel=Clamp01(wetterFeuchte+wetterRegen*.35f);
  for(int i=0;i<knoten.Count;i++){
   var k=knoten[i];
   if(k.Brennt||k.Gefallen)continue;
   float tempo=ziel>k.Feuchte?(wetterRegen>.01f?.5f:.12f):.06f;
   k.Feuchte=MoveTowards(k.Feuchte,ziel,dt*tempo);
  }
 }
 public void Tick(float dt){
  if(dt<=0f)return;
  WetterAnpassen(dt);
  // Priorität: Laub zuerst, dann Holz, Dach, Mauer.
  for(int pass=0;pass<4;pass++){
   Brandart art=pass==0?Brandart.Laub:pass==1?Brandart.Holz:pass==2?Brandart.Dach:Brandart.Mauer;
   for(int i=0;i<knoten.Count;i++){
    var k=knoten[i];
    if(k.Art!=art||k.Gefallen)continue;
    if(k.Brennt)Brenne(k,dt);
    else{
     if(k.Hitze>0f)k.Hitze=Max(0f,k.Hitze-dt*(.25f+.7f*k.Feuchte));
     if(k.Baum||k.Art==Brandart.Holz||k.Art==Brandart.Dach)k.SchlagTakt=Max(0f,k.SchlagTakt-dt);
     continue;
    }
    if(k.Baum&&k.Brand>=.999f&&!k.Faellt){k.Faellt=true;k.Fallzeit=.8f+.5f*(float)zufall.NextDouble();}
    if(k.Faellt){
     k.Fallzeit-=dt;
     if(k.Fallzeit<=0f)BaumFaellt(k);
    }
   }
  }
  Ausbreiten(dt);
 }
 void Brenne(Brandknoten k,float dt){
  var w=Brandwert.Fuer(k.Art);
  if(wetterRegen>0f)k.Feuchte=Clamp01(k.Feuchte+dt*wetterRegen*.6f);
  float trocken=Clamp01(1f-.85f*k.Feuchte);
  k.Brand+=dt*w.Tempo*(.35f+.65f*trocken)*(1f+.15f*Clamp01(wetterWind));
  if(k.Feuchte>.5f)k.Brand-=dt*(k.Feuchte-.5f)*2.4f;
  if(k.Brand<=0f){k.Brand=0f;k.Hitze=0f;k.Faellt=false;return;}
  if(k.Brand>1f)k.Brand=1f;
  k.Hitze=Max(k.Hitze,Zuendschwelle(k));
  if(k.Haus>=0&&(k.Art==Brandart.Dach||k.Art==Brandart.Mauer)&&k.Brand>=.999f){
   k.SchlagTakt-=dt;
   if(k.SchlagTakt<=0f){
    k.SchlagTakt=1.1f;
    var dir=new Vector2(WindX,WindY);
    if(dir.sqrMagnitude<.001f)dir=Vector2.up;
    SchlageHaus(k.Ort-dir*.8f,k.Ort+dir*.8f,k.Art==Brandart.Dach?1.9f:1.5f,k.Art==Brandart.Dach?1:0);
   }
  }
 }
 void Ausbreiten(float dt){
  float windCl=Clamp01(wetterWind);
  for(int i=0;i<knoten.Count;i++){
   var q=knoten[i];
   if(!q.Brennt||q.Brand<.08f)continue;
   var wq=Brandwert.Fuer(q.Art);
   float weite=wq.Reichweite*(1f+.35f*wetterWind);
   float leistung=wq.Ausbreitung*(.55f+.45f*q.Brand)*(1f+.5f*wetterWind);
   for(int j=0;j<knoten.Count;j++){
    if(i==j)continue;
    var z=knoten[j];
    if(z.Brennt||z.Gefallen)continue;
    var d=z.Ort-q.Ort;float l=d.magnitude;
    if(l>weite||l<.001f)continue;
    float naehe=1f-l/weite;
    float richtung=(d.x*WindX+d.y*WindY)/l;
    float windfaktor=1f+richtung*.9f*Clamp01(wetterWind*.5f);
    float artfaktor=z.Art==Brandart.Laub?1.5f:.8f;
    z.Hitze+=leistung*naehe*windfaktor*artfaktor*dt/(1f+2.2f*z.Feuchte);
    z.Feuchte=Max(0f,z.Feuchte-dt*leistung*naehe*.35f);
    if(z.Hitze>=Zuendschwelle(z)&&z.Feuchte<.38f)Entzuende(z);
   }
  }
 }
 void BaumFaellt(Brandknoten k){
  k.Faellt=false;k.Gefallen=true;k.Fallzeit=0f;BaeumeGefallen++;
  float basis=Atan2(WindY,WindX);
  float streu=(float)(zufall.NextDouble()-.5)*(wetterWind>.1f?.7f:2.2f);
  var dir=new Vector2(Cos(basis+streu),Sin(basis+streu));
  float weite=k.FallReichweite>0f?k.FallReichweite:3.6f;
  var ziel=k.Ort+dir*weite;
  BaumGefallen?.Invoke(k.Ort,ziel);
  for(int i=0;i<Fahrt.HausAnzahl;i++){
   float t;Vector2 q;
   if(Fahrt.HausTrifft(i,k.Ort,ziel,out t,out q)){
    SchlageHaus(k.Ort,ziel,2.6f*(.85f+.3f*Clamp01(k.Brand)),2);
    break;
   }
  }
  Zuende(ziel,2.2f,.85f);
 }
 void SchlageHaus(Vector2 a,Vector2 b,float kraft,int ziel){
  Schlagziel=ziel;
  for(int i=0;i<Fahrt.HausAnzahl;i++){
   float t;Vector2 q;
   if(Fahrt.HausTrifft(i,a,b,out t,out q)){HausGetroffen++;break;}
  }
  HausSchaden?.Invoke(a,b,kraft);
 }
}
}
