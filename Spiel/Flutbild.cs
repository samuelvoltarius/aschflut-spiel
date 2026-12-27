using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sichtbares und hörbares Wasser des Flutrufers: ein gemeinsames Netz aus dunklem, glattem Wasser, je Bild neu aufgebaut.
// Aufruf je Bild über Flutwerk.Bild. Die Töne werden beim ersten Gebrauch berechnet, es gibt keine Dateien.
public partial class Fahrt {
 public struct Flutzeichen {public string art;public Vector2 ort;public float r;public int kunst;}
 [NonSerialized] public readonly List<Flutzeichen> flutzeichen=new List<Flutzeichen>();
 // Meldet eine Wasserwirkung an Bild und Ton; der helle Rand läuft über das vorhandene Lichtbild "wave".
 void FlutMelden(string art,Vector2 ort,float r,int kunst=0){
  if(flutzeichen.Count<32)flutzeichen.Add(new Flutzeichen{art=art,ort=ort,r=r,kunst=kunst});
  if(art!="sprung")Anstoss("wave",ort,art=="flutTief"?Flutlehre.Farbe:Flutlehre.Schaum,kunst,r:r);
 }
}
public partial class Ablauf {
 sealed class Flutspur {public string art;public Vector2 ort;public float r,zeit,dauer,saat;}
 readonly List<Flutspur> flutspuren=new List<Flutspur>();
 readonly List<Vector3> flutPunkte=new List<Vector3>();readonly List<int> flutFlaechen=new List<int>();
 GameObject flutKoerper;Mesh flutNetz;Material flutStoff;float flutUhr;Fahrt flutFahrt;int flutSignal;
 public int FlutDreiecke=>flutKoerper&&flutKoerper.activeSelf?flutFlaechen.Count/3:0;
 internal void FlutBild(float dt){
  var f=fahrt;if(f==null)return;
  if(flutFahrt!=f){flutFahrt=f;flutspuren.Clear();flutSignal=f.p.signal;}
  flutUhr+=dt;
  foreach(var z in f.flutzeichen){
   FlutTon(z,f);
   if(z.art=="woge"||z.art=="strudel")flutspuren.Add(new Flutspur{art=z.art,ort=z.ort,r=z.r,dauer=z.art=="strudel"?.85f:.8f,saat=z.ort.x*3.1f+z.ort.y*1.7f+flutspuren.Count});
  }
  f.flutzeichen.Clear();
  bool eigen=f.AktiveKampfklasse==Flutlehre.Klasse;
  if(flutspuren.Count==0&&!eigen){if(flutKoerper)flutKoerper.SetActive(false);return;}
  flutPunkte.Clear();flutFlaechen.Clear();
  for(int i=flutspuren.Count-1;i>=0;i--){var s=flutspuren[i];s.zeit+=dt;if(s.zeit>=s.dauer){flutspuren.RemoveAt(i);continue;}if(s.art=="strudel")FlutStrudel(s);else FlutWoge(s);}
  if(eigen){
   foreach(var b in f.k.quellbecken)FlutBecken(b);
   foreach(var q in f.k.strahlen)if(!q.feind&&q.c==Flutlehre.Farbe)FlutTropfen(q);
   if(f.p.huelle>0&&f.p.schild>0)FlutMantel(f.p.ort,Min(1,f.p.huelle*2));
  }
  if(flutPunkte.Count==0){if(flutKoerper)flutKoerper.SetActive(false);return;}
  if(!flutKoerper){
   flutKoerper=new GameObject("Flutwasser"){layer=28};flutNetz=new Mesh{name="Flutwasser",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};flutNetz.MarkDynamic();
   flutKoerper.AddComponent<MeshFilter>().sharedMesh=flutNetz;var r=flutKoerper.AddComponent<MeshRenderer>();
   flutStoff=new Material(Shader.Find("Standard")??Shader.Find("Unlit/Color")){name="Flutwasser",color=new Color(.006f,.012f,.015f)};
   if(flutStoff.HasProperty("_Glossiness"))flutStoff.SetFloat("_Glossiness",.88f);if(flutStoff.HasProperty("_Metallic"))flutStoff.SetFloat("_Metallic",0);
   r.sharedMaterial=flutStoff;
  }
  flutKoerper.SetActive(true);flutNetz.Clear(false);flutNetz.SetVertices(flutPunkte);flutNetz.SetTriangles(flutFlaechen,0);flutNetz.RecalculateNormals();flutNetz.RecalculateBounds();
 }
 static float FlutKraus(float a,float saat,float t)=>.5f*Sin(3*a+saat)+.3f*Sin(7*a-saat*1.7f+t*4)+.2f*Sin(13*a+saat*2.3f-t*7);
 // Kleine Wellen in Weltmaß: Sie brechen die Spiegelung des Himmels, sonst wirkt die Fläche wie Lack.
 static float FlutKraeusel(Vector2 o,float t)=>.45f*Sin(o.x*9.1f+o.y*4.3f+t*7.1f)+.35f*Sin(o.x*-5.7f+o.y*11.3f-t*8.7f)+.2f*Sin(o.x*14.9f-o.y*8.1f+t*12.3f);
 // Ring aus "kreis" mal "stufen" Punkten; oben liegt, was hoch(k,winkel) über dem Boden angibt. Oberseite zeigt nach oben.
 void FlutRing(Vector2 mitte,int kreis,int stufen,Func<int,float,float> weit,Func<int,float,float> hoch){
  int n=flutPunkte.Count;var g=fahrt.g;
  for(int i=0;i<=kreis;i++){float a=i==kreis?0:i*2*PI/kreis;for(int k=0;k<stufen;k++){var o=mitte+Fahrt.Richtung(a)*Max(0,weit(k,a));flutPunkte.Add(g.Szene(o,hoch(k,a)+(k==stufen-1?0:.016f*FlutKraeusel(o,flutUhr))));}}
  for(int i=0;i<kreis;i++)for(int k=0;k<stufen-1;k++){
   int p=n+i*stufen+k,q=p+stufen;flutFlaechen.Add(p);flutFlaechen.Add(q);flutFlaechen.Add(p+1);flutFlaechen.Add(p+1);flutFlaechen.Add(q);flutFlaechen.Add(q+1);
  }
 }
 // Brechende Welle: ein Kamm läuft nach außen, steigt schnell und fällt am Rand des Wirkkreises zusammen.
 void FlutWoge(Flutspur s){
  float f=s.zeit/s.dauer,lauf=1-Pow(1-f,2.4f),hoehe=Min(1.05f,.34f+.16f*s.r)*Sin(PI*Pow(f,.55f)),breit=(.30f+.13f*s.r)*(1-.35f*f);
  float[] quer={-1.6f,-.8f,-.25f,0,.18f,.42f,.7f},profil={-.05f,.18f,.72f,1,.86f,.34f,-.05f};
  FlutRing(s.ort,72,7,(k,a)=>s.r*lauf*(1+.05f*FlutKraus(a,s.saat,s.zeit))+breit*quer[k],(k,a)=>k==0||k==6?-.06f:.02f+hoehe*profil[k]*(.78f+.34f*FlutKraus(a,s.saat+2,s.zeit)));
  // Spritzer über dem Kamm.
  for(int i=0;i<26;i++){
   float a=i*2.399f+s.saat,v=.6f+.4f*Sin(i*7.3f),h=hoehe*.8f+f*(1.5f+v)*1.1f-f*f*2.7f;if(h<=.03f)continue;
   FlutPerle(fahrt.g.Szene(s.ort+Fahrt.Richtung(a)*(s.r*lauf*(.92f+.16f*v)),h),(.028f+.03f*v)*(1-f));
  }
 }
 // Strudel: vier Arme drehen sich nach innen, die Mitte liegt tief.
 void FlutStrudel(Flutspur s){
  float f=s.zeit/s.dauer,auf=Min(1,f*6)*Clamp01((1-f)*3.2f),zug=1-.45f*f;
  FlutRing(s.ort,96,17,(k,a)=>s.r*zug*k/16f*(1+(k>12?.05f*FlutKraus(a,s.saat,s.zeit):0)),(k,a)=>{
   float u=k/16f,arm=.5f+.5f*Sin(4*a+u*7+s.zeit*15);
   return k==16?-.06f:auf*(.03f+.30f*u*(1-u)*2+.24f*arm*arm*u*(1.1f-u)*2)-(1-auf)*.06f;});
 }
 // Quellbecken: flache Lache mit unruhigem Rand und laufenden Ringen; versiegt am Ende.
 void FlutBecken(Quellbecken b){
  float auf=Clamp01((Flutlehre.Beckendauer-b.rest)*3)*Clamp01(b.rest*1.2f),saat=b.ort.x+b.ort.y;
  FlutRing(b.ort,72,20,(k,a)=>b.r*auf*k/19f*(1+(k>14?.07f*FlutKraus(a,saat,flutUhr*.2f):0)),(k,a)=>k==19?-.05f:.05f+.007f*Sin(k*1.4f-flutUhr*6)+.004f*FlutKraus(a,saat,flutUhr));
 }
 // Geschosse: die Unterströmung läuft als flacher Rücken am Boden, Schwarzwasser fliegt als gestreckter Schwall.
 void FlutTropfen(Funke q){
  if(q.durch){
   var quer=new Vector2(q.richtung.y,-q.richtung.x);int n=flutPunkte.Count;const int laenge=12,breite=7;
   for(int i=0;i<laenge;i++)for(int k=0;k<breite;k++){
    float u=i/(laenge-1f),v=k/(breite-1f)*2-1,rumpf=Sin(PI*Pow(u,.7f));var o=q.ort-q.richtung*(2.3f*(1-u)-.3f)+quer*(v*(.16f+.40f*rumpf)+.09f*Sin(u*9+flutUhr*14));
    flutPunkte.Add(fahrt.g.Szene(o,k==0||k==breite-1||i==0||i==laenge-1?-.05f:.03f+.34f*rumpf*(1-v*v)*(.8f+.3f*Sin(u*17-flutUhr*20))));}
   for(int i=0;i<laenge-1;i++)for(int k=0;k<breite-1;k++){int p=n+i*breite+k,r=p+breite;flutFlaechen.Add(p);flutFlaechen.Add(r);flutFlaechen.Add(p+1);flutFlaechen.Add(p+1);flutFlaechen.Add(r);flutFlaechen.Add(r+1);}
   return;
  }
  var kopf=new Vector3(q.ort.x,q.hoehe+fahrt.g.Hoehe(q.quelle),-q.ort.y);var weg=new Vector3(q.richtung.x,0,-q.richtung.y);
  // Höhe wie im Regelwerk von der Stabspitze zum Ziel.
  float strecke=Clamp01(Vector2.Distance(q.quelle,q.ort)/Max(.4f,q.flug));kopf.y=Lerp(q.anfang,fahrt.g.Hoehe(q.ort)+q.ziel,strecke);
  for(int i=0;i<10;i++){float u=i/9f;FlutPerle(kopf-weg*(u*.9f)+new Vector3(Sin(i*2.1f+flutUhr*23),Cos(i*1.7f+flutUhr*19),Sin(i*2.9f-flutUhr*21))*(.035f*(.4f+u)),Lerp(.17f,.04f,u));}
 }
 // Wassermantel: drei schmale Wasserbänder umlaufen die Figur, sie bleibt dahinter sichtbar.
 void FlutMantel(Vector2 ort,float kraft){
  var m=fahrt.g.Szene(ort);
  for(int b=0;b<3;b++){
   int n=flutPunkte.Count;const int teile=40,rand=5;float start=b*2.094f+flutUhr*(2.6f+.3f*b),mitte=.45f+.5f*b;
   for(int i=0;i<=teile;i++){
    float u=i/(float)teile,a=start+u*4.2f,dick=.055f*Sin(PI*u)*kraft+.002f,y=mitte+.22f*Sin(a*1.5f+b);var aussen=new Vector3(Sin(a),0,Cos(a));var c=m+aussen*(.66f+.04f*Sin(a*5))+Vector3.up*y;
    for(int k=0;k<rand;k++){float w=k*2*PI/rand;flutPunkte.Add(c+aussen*(Cos(w)*dick*.6f)+Vector3.up*(Sin(w)*dick*1.6f));}}
   for(int i=0;i<teile;i++)for(int k=0;k<rand;k++){int p=n+i*rand+k,q=n+i*rand+(k+1)%rand;flutFlaechen.Add(p);flutFlaechen.Add(q);flutFlaechen.Add(p+rand);flutFlaechen.Add(q);flutFlaechen.Add(q+rand);flutFlaechen.Add(p+rand);}
  }
 }
 static readonly Vector3[] perlenEcken={Vector3.up,Vector3.right,Vector3.forward,Vector3.left,Vector3.back,Vector3.down};
 static readonly int[] perlenFlaechen={0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};
 void FlutPerle(Vector3 ort,float r){int n=flutPunkte.Count;foreach(var e in perlenEcken)flutPunkte.Add(ort+new Vector3(e.x*.6f,e.y*1.5f,e.z*.6f)*r);foreach(int i in perlenFlaechen)flutFlaechen.Add(n+i);}

 // Töne: gefiltertes Rauschen und aufsteigende Blasen, einmal berechnet.
 static readonly Dictionary<string,AudioClip> flutKlang=new Dictionary<string,AudioClip>();
 readonly AudioSource[] flutQuellen=new AudioSource[4];int flutStimme;public int FlutToene{get;private set;} // kein öffentliches Feld: Unity speichert es in der Szene mit, ein DLL-Tausch stürzt dann ab
 void FlutTon(Fahrt.Flutzeichen z,Fahrt f){
  var d=z.ort-f.p.ort;float laut=(z.art=="woge"?.62f:z.art=="strudel"?.5f:z.art=="sprung"?.3f:.34f)/(1+.08f*d.magnitude);
  if(ton==null||ton.geraeusch<=0||ton.Pausiert)return;
  if(!flutQuellen[0])for(int i=0;i<flutQuellen.Length;i++){var o=new GameObject("Flutton");o.transform.SetParent(transform,false);var a=flutQuellen[i]=o.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;}
  var q=flutQuellen[flutStimme++%flutQuellen.Length];q.Stop();q.clip=FlutKlang(z.art);q.volume=ton.stumm?0:Clamp01(laut*ton.geraeusch);q.pitch=1+.07f*Sin(65.81f*f.k.Bild+z.kunst);
  q.panStereo=Clamp((Cos(spielWinkel)*d.x-Sin(spielWinkel)*d.y)*.091f,-.86f,.86f);q.Play();FlutToene++;
 }
 public static AudioClip FlutKlang(string art){
  if(flutKlang.TryGetValue(art,out var da)&&da)return da;
  var x=FlutWelle(art);var c=AudioClip.Create("Flut."+art,x.Length,1,44100,false);c.SetData(x,0);flutKlang[art]=c;return c;
 }
 public static float[] FlutWelle(string art){
  const int rate=44100;float dauer=art=="woge"?1.25f:art=="strudel"?.95f:art=="sprung"?.32f:.5f;var x=new float[(int)(rate*dauer)];uint w=2166136261;foreach(char c in art)w=(w^c)*16777619;
  float Los(){w^=w<<13;w^=w>>17;w^=w<<5;return w/2147483648f-1;}
  float tief=0,band=0,spitze=0;
  for(int i=0;i<x.Length;i++){
   float t=i/(float)rate,u=t/dauer,grenze,huelle;
   if(art=="woge"){grenze=Lerp(1900,320,Sqrt(u));huelle=Min(1,t*22)*Exp(-3.6f*u)*(1+.25f*Sin(t*47));}
   else if(art=="strudel"){grenze=520+260*Sin(t*24);huelle=Min(1,t*9)*Pow(1-u,1.2f)*(.7f+.3f*Sin(t*24));}
   else if(art=="sprung"){grenze=Lerp(1500,600,u);huelle=Min(1,t*60)*Exp(-6*u);}
   else {grenze=art=="flutHoch"?Lerp(300,1300,u):Lerp(1100,240,u);huelle=Sin(PI*u)*.8f;}
   // Zustandsfilter: tiefer Anteil trägt das Wasser, ein Rest Band das Zischen.
   float k=2*Sin(PI*grenze/rate);tief+=k*band;float hoch=Los()-tief-.9f*band;band+=k*hoch;x[i]=(tief*.8f+band*.55f)*huelle;
  }
  int blasen=art=="woge"?16:art=="strudel"?14:art=="sprung"?4:7;
  for(int b=0;b<blasen;b++){
   float s=(.5f+.5f*Los())*dauer*.7f,ton0=380+420*(.5f+.5f*Los()),lang=.03f+.03f*(.5f+.5f*Los()),phase=0;int ab=(int)(s*rate),n=(int)(lang*rate*2);
   for(int i=0;i<n&&ab+i<x.Length;i++){float t=i/(float)rate;phase+=2*PI*ton0*(1+(art=="flutTief"?-3:5)*t)/rate;x[ab+i]+=.16f*Sin(phase)*Exp(-t/lang*3)*Min(1,t*900);}
  }
  foreach(float a in x)spitze=Max(spitze,Abs(a));for(int i=0;i<x.Length;i++)x[i]*=.8f/spitze*Min(1,(x.Length-i)/900f);return x;
 }
}
}
