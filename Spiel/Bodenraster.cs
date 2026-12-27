using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Bodenhöhe für Sohlen, Hufe und Säume: Hunderte Fragen je Bild auf engem Raum. Jede Rasterstelle fragt das Gelände nur einmal
// und merkt sie sich etwa eine Sekunde, dazwischen wird gemittelt. An Kanten (Schwelle, Treppe, Mauer) gilt immer die echte Höhe.
// Nur für die Darstellung, nicht für Bewegung, Kollision oder Netz.
public sealed class Bodenraster {
 const float Zelle=.06f,Kante=.035f;const int Hoechstens=6000;
 public static bool aus; // nur für Messproben
 readonly Gebiet g;readonly Dictionary<long,Vector2> werte=new Dictionary<long,Vector2>(1024);
 public Bodenraster(Gebiet g){this.g=g;}
 float Ecke(int x,int y,float jetzt){
  long k=((long)x<<32)^(uint)y;if(werte.TryGetValue(k,out var v)&&jetzt<v.y)return v.x;
  if(werte.Count>Hoechstens)werte.Clear();
  // Das Verfallen streuen, sonst fragt eine stehende Figur alles im selben Bild neu.
  float h=g.Hoehe(new Vector2(x*Zelle,y*Zelle));werte[k]=new Vector2(h,jetzt+.8f+.1f*(((x*7+y*13)%8+8)%8));return h;
 }
 public float Hoehe(Vector2 p){
  if(aus||!(Abs(p.x)<1e6f&&Abs(p.y)<1e6f))return g.Hoehe(p);
  float fx=p.x/Zelle,fy=p.y/Zelle;int x=FloorToInt(fx),y=FloorToInt(fy);fx-=x;fy-=y;float t=Time.unscaledTime;
  float a=Ecke(x,y,t),b=Ecke(x+1,y,t),c=Ecke(x,y+1,t),d=Ecke(x+1,y+1,t);
  if(Max(Max(a,b),Max(c,d))-Min(Min(a,b),Min(c,d))>Kante)return g.Hoehe(p);
  return Lerp(Lerp(a,b,fx),Lerp(c,d,fx),fy);
 }
}
}
