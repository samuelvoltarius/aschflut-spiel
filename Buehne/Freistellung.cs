using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Grundrisse benutzter Netzhäuser in Kartenkoordinaten (x, z). Rechteck samt
// Türweg, gedreht um den vom Server gelieferten Winkel (Unity-Y, im Uhrzeigersinn,
// Vorderseite = lokal -Z). Die Vegetation bleibt unverändert und wird nur ausgeblendet.
public sealed class Freistellung {
 public const float TuerHalb=1.2f,TuerVor=2.1f,Umkreisrand=4f;
 sealed class Flaeche {public Vector2 mitte,halb;public int winkel;public bool tuer;public float c,s,radius;}
 readonly Dictionary<string,Flaeche> flaechen=new Dictionary<string,Flaeche>();
 public int Anzahl=>flaechen.Count;
 static Vector2 Lokal(Flaeche f,Vector2 p){float dx=p.x-f.mitte.x,dz=-(p.y-f.mitte.y);return new Vector2(dx*f.c-dz*f.s,dx*f.s+dz*f.c);}
 static Vector2 Karte(Flaeche f,Vector2 l){return new Vector2(f.mitte.x+l.x*f.c+l.y*f.s,f.mitte.y-(-l.x*f.s+l.y*f.c));}
 // true, wenn sich Lage oder Maße geändert haben; ein identischer Aufruf bleibt wirkungslos.
 public bool Setze(string key,Vector2 punkt,int winkel,Vector2 mass,bool tuer){
  var halb=mass*.5f;
  if(flaechen.TryGetValue(key,out var alt)&&alt.mitte==punkt&&alt.winkel==winkel&&alt.halb==halb&&alt.tuer==tuer)return false;
  float r=winkel*Mathf.Deg2Rad,c=Mathf.Cos(r),s=Mathf.Sin(r);if(Mathf.Abs(c)<1e-5f)c=0;if(Mathf.Abs(s)<1e-5f)s=0;
  flaechen[key]=new Flaeche{mitte=punkt,halb=halb,winkel=winkel,tuer=tuer,c=c,s=s,radius=Mathf.Sqrt(halb.x*halb.x+Mathf.Pow(halb.y+(tuer?TuerVor:0),2))};
  return true;
 }
 public bool Entferne(string key)=>flaechen.Remove(key);
 public void Schluessel(string praefix,List<string> ziel){foreach(var k in flaechen.Keys)if(k.StartsWith(praefix,StringComparison.Ordinal))ziel.Add(k);}
 // Kartenrechteck um Haus und Türweg samt größtem Pflanzenrand.
 public bool Umkreis(string key,out Vector2 min,out Vector2 max){
  min=max=Vector2.zero;if(!flaechen.TryGetValue(key,out var f))return false;
  float tz=f.tuer?-f.halb.y-TuerVor:-f.halb.y,tx=f.tuer?Mathf.Max(f.halb.x,TuerHalb):f.halb.x;
  min=new Vector2(float.MaxValue,float.MaxValue);max=new Vector2(float.MinValue,float.MinValue);
  foreach(var l in new[]{new Vector2(-f.halb.x,-f.halb.y),new Vector2(f.halb.x,-f.halb.y),new Vector2(-f.halb.x,f.halb.y),new Vector2(f.halb.x,f.halb.y),new Vector2(-tx,tz),new Vector2(tx,tz)}){var k=Karte(f,l);min=Vector2.Min(min,k);max=Vector2.Max(max,k);}
  min-=Vector2.one*Umkreisrand;max+=Vector2.one*Umkreisrand;return true;
 }
 // rand = Ausdehnung der jeweiligen Pflanze über den Grundriss hinaus.
 public bool Frei(Vector2 p,float rand){
  foreach(var f in flaechen.Values){
   float reich=f.radius+rand;if((p-f.mitte).sqrMagnitude>reich*reich)continue;
   var l=Lokal(f,p);
   if(Mathf.Abs(l.x)<=f.halb.x+rand&&Mathf.Abs(l.y)<=f.halb.y+rand)return true;
   if(f.tuer&&Mathf.Abs(l.x)<=TuerHalb+rand&&l.y>=-f.halb.y-TuerVor-rand&&l.y<=-f.halb.y+rand)return true;
  }
  return false;
 }
 // Rechnerische Prüfung ohne Szene: Innenraum, Rampenweg, Außenbereich, Wiederholung und Entfernen bei 0/90/180/270 Grad. Leer = bestanden.
 public static string Pruefe(){
  var f=new Freistellung();var punkt=new Vector2(32.42f,39.49f);var mass=new Vector2(4.2f,4.4f);float hx=2.1f,hz=2.2f;
  foreach(int w in new[]{0,90,180,270}){
   var q=Quaternion.Euler(0,w,0);
   Vector2 Pkt(float x,float z){var d=q*new Vector3(x,0,z);return punkt+new Vector2(d.x,-d.z);}
   f.Setze("pruefung",punkt,w,mass,true);
   if(!f.Frei(Pkt(0,0),.15f))return "Innenraum "+w;
   if(!f.Frei(Pkt(-1.5f,1.5f),.15f)||!f.Frei(Pkt(1.5f,1.5f),.15f)||!f.Frei(Pkt(1.5f,-1.5f),.15f))return "Zimmerecken "+w;
   if(!f.Frei(Pkt(0,-hz-1f),.15f)||!f.Frei(Pkt(0,-hz-TuerVor+.2f),.15f))return "Rampenweg "+w;
   if(f.Frei(Pkt(hx+1f,0),.15f)||f.Frei(Pkt(0,hz+1f),.15f)||f.Frei(Pkt(2f,-hz-1f),.15f)||f.Frei(Pkt(0,-hz-TuerVor-1f),.15f))return "Außenbereich "+w;
   if(f.Setze("pruefung",punkt,w,mass,true)||f.Anzahl!=1)return "Wiederholung "+w;
   if(!f.Entferne("pruefung")||f.Anzahl!=0||f.Frei(Pkt(0,0),.15f)||f.Entferne("pruefung"))return "Entfernen "+w;
  }
  return "";
 }
}
}
