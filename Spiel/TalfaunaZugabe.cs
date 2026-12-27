using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Kleine Gäste ohne eigene Kennung und ohne Spielstand: Vögel, die bei Lärm aus einer Baumkrone auffliegen,
// und Nachtfalter an Laternen. Beide nutzen Netze, Material und Pose der Talfauna.
public sealed partial class Talfauna {
 sealed class Gast { public Bild bild;public TalfaunaTier tier;public Vector3 von,richtung;public float zeit,vor,tempo;public bool an; }
 readonly List<Gast> kronenvoegel=new List<Gast>(),nachtfalter=new List<Gast>();
 readonly List<Hain.Baumstelle> kronen=new List<Hain.Baumstelle>();
 readonly Dictionary<Vector2,float> kroneFrei=new Dictionary<Vector2,float>();
 readonly List<Vector3> lampen=new List<Vector3>();
 public Action<Vector2,float,List<Hain.Baumstelle>> Baeume;   // Bäume um einen Kartenpunkt
 public Action<Vector3,List<Vector3>> Lampen;                 // brennende Lichter nahe der Kamera
 float kronenRuhe=6,kronenBlick,lampenBlick,zugabeRegen,zugabeTemp=12;
 Vector2 zugabeOrt;bool zugabeStart;
 public int Auffluege{get;private set;}
 public int Kronenvoegel{get{int n=0;foreach(var a in kronenvoegel)if(a.an)n++;return n;}}
 public int Nachtfalter{get{int n=0;foreach(var a in nachtfalter)if(a.an)n++;return n;}}
 Gast NeuerGast(int art,int nr,float mass){
  var t=new TalfaunaTier{art=art,nr=nr,mass=mass,ton=Frei01(nr*7+art),saat=(uint)(771+nr*9973)};
  var a=new Gast{tier=t,bild=Erstelle(t,false)};a.bild.ort.gameObject.SetActive(false);return a;
 }
 static float Frei01(int n){unchecked{uint v=(uint)n*2654435761u;v^=v>>15;v*=2246822519u;v^=v>>13;return (v&0xffffff)/16777216f;}}
 void ZugabeStellen(Fahrt f,Gast a,Vector3 ort){
  a.tier.ort=new Vector2(ort.x,-ort.z);a.tier.hoch=Max(.3f,ort.y-f.g.Hoehe(a.tier.ort));
  var b=a.bild;b.pose.Stelle(a.tier,f.g);
  b.ort.SetPositionAndRotation(ort,b.pose.dreh);
  for(int j=0;j<b.gelenke.Length;j++)b.gelenke[j].SetLocalPositionAndRotation(b.pose.p[j],b.pose.q[j]);
  if(a.tier.art==0)b.nah.SetBlendShapeWeight(0,b.pose.offen*100);
 }
 void ZugabeAn(Gast a,bool an){if(a.an!=an){a.an=an;a.bild.ort.gameObject.SetActive(an);}}
 void ZugabeTick(Fahrt f,Camera cam,float dt){
  if(dt<=0)return;
  if(!zugabeStart){zugabeStart=true;zugabeOrt=f.p.ort;}
  float tempo=(f.p.ort-zugabeOrt).magnitude/Max(dt,.002f);zugabeOrt=f.p.ort;if(tempo>14)tempo=0;
  float hell=Weltzeit.Helligkeit(f.k.zeit);
  // Auffliegen: nur am hellen Tag und bei trockenem Wetter sitzen kleine Vögel in den Kronen.
  kronenRuhe-=dt;kronenBlick-=dt;
  if(kronenRuhe<=0&&kronenBlick<=0&&hell>.3f&&zugabeRegen<.25f&&Baeume!=null){
   kronenBlick=.45f;
   bool laut=tempo>4.6f||f.p.kunst>=0;var quelle=f.p.ort;
   if(!laut)foreach(var m in f.k.gegner)if(m.hp>0&&m.ritt>0&&(m.ort-f.p.ort).sqrMagnitude<30*30){laut=true;quelle=m.ort;break;}
   if(laut)Aufscheuchen(f,quelle);
  }
  foreach(var a in kronenvoegel){
   if(!a.an)continue;
   a.zeit+=dt;float u=a.zeit-a.vor;
   if(u<0){a.bild.nah.enabled=false;continue;}
   a.bild.nah.enabled=true;
   if(u>5.2f){ZugabeAn(a,false);continue;}
   var t=a.tier;float weg=a.tempo*(u-.45f*(1-Exp(-u/.45f)));
   float bogen=.35f*Sin(u*1.3f+a.vor*9);
   var seite=new Vector3(a.richtung.z,0,-a.richtung.x);
   var ort=a.von+a.richtung*weg+seite*(bogen*u)+Vector3.up*(1.2f*Sin(Min(u,1.2f)*1.31f)+.75f*u);
   t.fliegt=t.unterwegs=t.flieht=true;t.start=new Vector2(a.von.x,-a.von.z);t.strecke=30;t.planzeit=u;t.dauer=5.2f;
   t.ausbreiten=S01(0,.18f,u);t.gleiten=.35f*S01(2.2f,3.2f,u);
   t.fluegel+=(1-t.gleiten)*dt*2*PI*6.4f;t.flattern=Sin(t.fluegel);
   var zug=a.richtung+seite*(bogen*.12f);t.winkel=t.peilung=Atan2(zug.x,-zug.z);t.schritt=Clamp01(u/5.2f);
   ZugabeStellen(f,a,ort);
  }
  // Nachtfalter: warme, trockene Nächte, höchstens zwei Lichter
  bool nacht=hell<.4f&&zugabeRegen<.08f&&zugabeTemp>5&&Lampen!=null;
  lampenBlick-=dt;
  if(lampenBlick<=0){lampenBlick=.7f;lampen.Clear();if(nacht)Lampen(cam.transform.position+cam.transform.forward*3,lampen);}
  for(int i=0;i<Min(2,lampen.Count)*3;i++)if(nachtfalter.Count<=i)nachtfalter.Add(NeuerGast(2,40+nachtfalter.Count,.80f+.25f*Frei01(i+60)));
  for(int i=0;i<nachtfalter.Count;i++){
   var a=nachtfalter[i];int l=i/3;
   if(!nacht||l>=lampen.Count||l>=2){ZugabeAn(a,false);continue;}
   ZugabeAn(a,true);a.zeit+=dt;
   float w=a.zeit*(2.3f+.7f*a.tier.ton)+i*2.1f,r=.42f+.12f*Sin(a.zeit*1.9f+i)+.08f*Sin(a.zeit*4.7f+i*2);
   var ort=lampen[l]+new Vector3(Cos(w)*r,.06f+.17f*Sin(a.zeit*3.1f+i*1.7f),Sin(w*1.13f)*r);
   a.tier.winkel=Atan2(-Sin(w),-Cos(w));a.tier.fluegel+=dt*46;a.tier.flattern=Sin(a.tier.fluegel);
   ZugabeStellen(f,a,ort);
  }
 }
 static float S01(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 // Erschreckt die nächste noch nicht verlassene Krone im Umkreis von 9 m.
 bool Aufscheuchen(Fahrt f,Vector2 quelle){
  Baeume(quelle,9,kronen);
  foreach(var b in kronen){
   if(b.hoehe<4.5f||kroneFrei.TryGetValue(b.ort,out float ab)&&f.k.zeit<ab&&f.k.zeit>ab-300)continue;
   int saat=RoundToInt(b.ort.x*13)*31+RoundToInt(b.ort.y*17)+Weltzeit.Spieltag(f.k.zeit)*101;
   kroneFrei[b.ort]=f.k.zeit+240;
   if(Frei01(saat)>.45f)continue; // nicht in jedem Baum sitzt gerade ein Trupp
   int n=3+(int)(Frei01(saat+1)*3);
   while(kronenvoegel.Count<n)kronenvoegel.Add(NeuerGast(0,20+kronenvoegel.Count,.40f+.10f*Frei01(kronenvoegel.Count+9)));
   var fort=b.ort-quelle;if(fort.sqrMagnitude<.01f)fort=Vector2.up;float w0=Atan2(fort.x,-fort.y);
   float grund=f.g.Hoehe(b.ort);
   for(int i=0;i<n;i++){
    var a=kronenvoegel[i];float w=w0+(Frei01(saat+i*5+2)-.5f)*1.5f;
    a.richtung=new Vector3(Sin(w),0,Cos(w));a.zeit=0;a.vor=.09f+.21f*i*Frei01(saat+i*5+3);a.tempo=6.2f+1.8f*Frei01(saat+i*5+4);
    float r=.25f+.5f*Frei01(saat+i*5+5);
    a.von=new Vector3(b.ort.x+Cos(i*2.4f)*r,grund+b.hoehe*(.55f+.2f*Frei01(saat+i*5+6)),-b.ort.y+Sin(i*2.4f)*r);
    a.tier.fluegel=i*1.7f;ZugabeAn(a,true);a.bild.nah.enabled=false;
   }
   kronenRuhe=22+20*Frei01(saat+99);Auffluege++;Ruf?.Invoke(kronenvoegel[0].von);
   return true;
  }
  return false;
 }
}
// Laternen an Häusern brennen in Dämmerung, Nacht und bei dunklem Wetter; am hellen Tag glimmen sie nur.
static class Laternen {
 static readonly List<Light> licht=new List<Light>();static readonly List<float> kraft=new List<float>();
 public static float Anteil{get;private set;}=1;
 public static void Melde(Light l){if(l&&!licht.Contains(l)){licht.Add(l);kraft.Add(l.intensity);l.intensity*=Anteil;}}
 public static void Tick(float hell,float truebe){
  Anteil=Lerp(1,.12f,SmoothStep(0,1,InverseLerp(.25f,.8f,hell*(1-.55f*truebe))));
  for(int i=licht.Count-1;i>=0;i--){if(!licht[i]){licht.RemoveAt(i);kraft.RemoveAt(i);}else licht[i].intensity=kraft[i]*Anteil;}
 }
 public static void Nahe(Vector3 p,List<Vector3> ziel){
  foreach(var l in licht)if(l&&l.isActiveAndEnabled&&(l.transform.position-p).sqrMagnitude<14*14)ziel.Add(l.transform.position);
 }
}
}
