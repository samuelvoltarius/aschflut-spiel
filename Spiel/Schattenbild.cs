using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sichtbares und Hörbares der Schattenklinge: helle Klingenbahnen, weiche dunkle Rauchschwaden, Gifttropfen. Ein Netz mit drei Stoffen, je Bild neu.
// Aufruf je Bild über Schattenwerk.Bild. Die Töne werden beim ersten Gebrauch berechnet, es gibt keine Dateien.
public partial class Fahrt {
 public struct Schattenzeichen {public string art;public Vector2 ort;public float r;public int kunst;}
 [NonSerialized] public readonly List<Schattenzeichen> schattenzeichen=new List<Schattenzeichen>();
 void SkMelden(string art,Vector2 ort,float r,int kunst=0){if(schattenzeichen.Count<48)schattenzeichen.Add(new Schattenzeichen{art=art,ort=ort,r=r,kunst=kunst});}
}
public partial class Ablauf {
 sealed class Schattenspur {public string art;public Vector2 ort;public float r,zeit,dauer,winkel;}
 readonly List<Schattenspur> skSpuren=new List<Schattenspur>();readonly List<Vector3> skPunkte=new List<Vector3>();readonly List<Color> skFarben=new List<Color>();readonly List<Vector2> skUv=new List<Vector2>();
 readonly List<int>[] skFlaechen={new List<int>(),new List<int>(),new List<int>()}; // 0 Klinge, 1 Rauch, 2 Gift
 GameObject skKoerper;Mesh skNetz;float skUhr;Fahrt skFahrt;int skFolge;
 public int SkDreiecke=>skKoerper&&skKoerper.activeSelf?(skFlaechen[0].Count+skFlaechen[1].Count+skFlaechen[2].Count)/3:0;
 internal void SkBild(float dt){
  var f=fahrt;if(f==null)return;if(skFahrt!=f){skFahrt=f;skSpuren.Clear();f.schattenzeichen.Clear();}
  skUhr+=dt;
  foreach(var z in f.schattenzeichen){
   SkTon(z,f);float d=z.art=="rund"?.3f:z.art=="rauch"?1.5f:z.art=="weg"||z.art=="nebel"?.8f:z.art=="stoss"||z.art=="schattenstoss"?.34f:z.art=="vorbei"?.45f:z.art=="gift"?.6f:0;
   if(d>0&&skSpuren.Count<40)skSpuren.Add(new Schattenspur{art=z.art,ort=z.ort,r=z.r,dauer=d,winkel=f.p.winkel+(skFolge++%2==0?0:PI)});
  }
  f.schattenzeichen.Clear();bool nebel=f.AktiveKampfklasse==Schattenlehre.Klasse&&f.SkNebel>0;
  if(skSpuren.Count==0&&!nebel){if(skKoerper)skKoerper.SetActive(false);return;}
  skPunkte.Clear();skFarben.Clear();skUv.Clear();foreach(var l in skFlaechen)l.Clear();
  for(int i=skSpuren.Count-1;i>=0;i--){
   var s=skSpuren[i];s.zeit+=dt;float u=s.zeit/s.dauer;if(u>=1){skSpuren.RemoveAt(i);continue;}
   if(s.art=="rund")SkBahn(s,u,5.6f,1.02f);
   else if(s.art=="stoss"||s.art=="schattenstoss"){SkStrich(s,u,.5f);SkStrich(s,u,-.5f);if(s.art=="schattenstoss")SkFaeden(s.ort,s.r*.6f,5,Sin(PI*u),1.5f,s.winkel);}
   else if(s.art=="gift")SkTropfen(s,u);
   else SkFaeden(s.ort,s.art=="rauch"?s.r*(.22f+.3f*Sqrt(u)):.5f+.5f*u,s.art=="rauch"?24:9,Sin(PI*Pow(u,.5f)),s.art=="rauch"?1.7f:1.9f,s.winkel);
  }
  if(nebel)SkFaeden(f.p.ort,.7f,7,Min(1,f.SkNebel*2),1.6f,skUhr*1.8f);
  if(skPunkte.Count==0){if(skKoerper)skKoerper.SetActive(false);return;}
  if(!skKoerper){
   skKoerper=new GameObject("Schattenbild"){layer=28};skNetz=new Mesh{name="Schattenbild",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,subMeshCount=3};skNetz.MarkDynamic();
   skKoerper.AddComponent<MeshFilter>().sharedMesh=skNetz;var r=skKoerper.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   Material Stoff(Color c,float glanz,float metall){var m=new Material(Shader.Find("Standard")??Shader.Find("Unlit/Color")){name="Schattenbild",color=c};if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",glanz);if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metall);return m;}
   r.sharedMaterials=new[]{Stoff(new Color(.72f,.70f,.82f),.55f,.2f),new Material(Shader.Find("Sprites/Default")){name="Schattenrauch",mainTexture=SkFleck()},Stoff(new Color(.16f,.30f,.05f),.8f,0)};
  }
  skKoerper.SetActive(true);skNetz.Clear(false);skNetz.subMeshCount=3;while(skFarben.Count<skPunkte.Count){skFarben.Add(Color.white);skUv.Add(Vector2.zero);}skNetz.SetVertices(skPunkte);skNetz.SetColors(skFarben);skNetz.SetUVs(0,skUv);for(int i=0;i<3;i++)skNetz.SetTriangles(skFlaechen[i],i);skNetz.RecalculateNormals();skNetz.RecalculateBounds();
 }
 // Band aus Punktpaaren, von beiden Seiten sichtbar.
 void SkBand(int stoff,int n,Func<int,(Vector3,Vector3)> paar){
  int a=skPunkte.Count;for(int i=0;i<n;i++){var (x,y)=paar(i);skPunkte.Add(x);skPunkte.Add(y);}
  int b=skPunkte.Count;for(int i=a;i<b;i++)skPunkte.Add(skPunkte[i]);var l=skFlaechen[stoff];
  for(int i=0;i<n-1;i++){int p=a+i*2,q=b+i*2;l.Add(p);l.Add(p+1);l.Add(p+2);l.Add(p+2);l.Add(p+1);l.Add(p+3);l.Add(q);l.Add(q+2);l.Add(q+1);l.Add(q+2);l.Add(q+3);l.Add(q+1);}
 }
 // Klingenbahn: schmale Sichel, die in kurzer Zeit herumläuft und hinten ausdünnt.
 void SkBahn(Schattenspur s,float u,float weite,float hoehe){
  float kopf=weite*(1-Pow(1-u,2)),lang=Min(kopf,2.3f)*(1-.5f*u);var g=fahrt.g;float boden=g.Hoehe(s.ort);
  for(int k=0;k<2;k++){float von=s.winkel+k*PI;SkBand(0,22,i=>{
   float v=i/21f,a=von+kopf-lang*(1-v),dick=.13f*Sin(PI*Pow(v,1.6f))*(1-u);var o=s.ort+Fahrt.Richtung(a)*s.r*.86f;var c=g.Szene(o);c.y=boden+hoehe+.12f*Sin(a*2+k*1.6f);var r=new Vector3(Fahrt.Richtung(a).x,0,-Fahrt.Richtung(a).y);
   return (c-r*dick,c+r*dick*.35f+Vector3.up*dick*.3f);});}
 }
 // Zwei gekreuzte Stichbahnen am Ziel.
 void SkStrich(Schattenspur s,float u,float schraeg){
  var g=fahrt.g;var m=g.Szene(s.ort);var quer=Fahrt.Richtung(s.winkel+PI*.5f);var q3=new Vector3(quer.x,0,-quer.y);float auf=Min(1,u*4),dick=.075f*(1-u);
  SkBand(0,12,i=>{float v=i/11f*2-1;v=-1+(v+1)*auf;var c=m+q3*(v*.75f)+Vector3.up*(1.15f+v*schraeg);float d=dick*(1-v*v);return (c-Vector3.up*d,c+Vector3.up*d);});
 }
 // Weiche Rauchschwaden steigen drehend auf; jede ist ein zur Kamera gedrehtes Viereck mit berechnetem Fleck.
 void SkFaeden(Vector2 ort,float r,int zahl,float kraft,float hoch,float dreh){
  var m=fahrt.g.Szene(ort);if(!cam)return;var rechts=cam.transform.right;var auf=cam.transform.up;var l=skFlaechen[1];zahl*=3;
  while(skFarben.Count<skPunkte.Count){skFarben.Add(Color.white);skUv.Add(Vector2.zero);}
  for(int j=0;j<zahl;j++){
   float v=SkFrac(j*.618f+skUhr*.45f),a=j*2.399f+dreh+v*1.6f,weit=r*(.45f+.55f*SkFrac(j*.377f)),d=(.26f+.36f*v)*(.75f+.5f*SkFrac(j*.731f)),w=j*1.7f+skUhr*(j%2==0?.6f:-.5f);
   var c=m+new Vector3(Sin(a),0,Cos(a))*weit+Vector3.up*(.1f+hoch*v*(.6f+.4f*SkFrac(j*.291f)));var x=(rechts*Cos(w)+auf*Sin(w))*d;var y=(auf*Cos(w)-rechts*Sin(w))*d;
   int n=skPunkte.Count;skPunkte.Add(c-x-y);skPunkte.Add(c+x-y);skPunkte.Add(c+x+y);skPunkte.Add(c-x+y);
   skUv.Add(new Vector2(0,0));skUv.Add(new Vector2(1,0));skUv.Add(new Vector2(1,1));skUv.Add(new Vector2(0,1));
   var f=SkRauchfarbe(j,Clamp01(.72f*kraft*Sin(PI*v)));for(int i=0;i<4;i++)skFarben.Add(f);
   l.Add(n);l.Add(n+2);l.Add(n+1);l.Add(n);l.Add(n+3);l.Add(n+2);
  }
 }
 static Color SkRauchfarbe(int j,float a){float h=.6f+.75f*SkFrac(j*.531f);return new Color(.17f*h,.155f*h,.215f*h,a);}
 static float SkFrac(float x)=>x-Floor(x);
 static Texture2D SkFleck(){
  const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Schattenfleck",wrapMode=TextureWrapMode.Clamp};var c=new Color[n*n];
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1,q=Clamp01(1-Sqrt(u*u+v*v));q*=q*(3-2*q);c[y*n+x]=new Color(1,1,1,q*Lerp(.45f,1,PerlinNoise(x*.09f+3,y*.09f+7)));}
  t.SetPixels(c);t.Apply(false,true);return t;
 }
 void SkTropfen(Schattenspur s,float u){
  var m=fahrt.g.Szene(s.ort);
  for(int j=0;j<7;j++){float a=j*2.399f+s.winkel,h=.95f+.35f*Sin(j*5.1f)+.5f*u-1.9f*u*u;if(h<.03f)continue;
   int n=skPunkte.Count;float d=.045f*(1-.6f*u);var c=m+new Vector3(Sin(a),0,Cos(a))*(s.r*.7f+.35f*u)+Vector3.up*h;foreach(var e in perlenEcken)skPunkte.Add(c+new Vector3(e.x*.7f,e.y*1.4f,e.z*.7f)*d);foreach(int i in perlenFlaechen)skFlaechen[2].Add(n+i);}
 }
 // Töne: Klinge durch Luft, Stahl, Rauch und Zischen; gefiltertes Rauschen mit kurzen Metalltönen.
 static readonly Dictionary<string,AudioClip> skKlang=new Dictionary<string,AudioClip>();
 readonly AudioSource[] skQuellen=new AudioSource[5];int skStimme;public int SkToene{get;private set;} // kein öffentliches Feld: Unity speichert es in der Szene mit
 public static readonly string[] SkTonarten={"stich","doppel","rund","stoss","rauch","vorbei","offen","gesehen","gift"};
 void SkTon(Fahrt.Schattenzeichen z,Fahrt f){
  string art=z.art=="schattenstoss"?"stoss":z.art=="nebel"?"rauch":z.art;if(Array.IndexOf(SkTonarten,art)<0||ton==null||ton.geraeusch<=0||ton.Pausiert)return;
  var d=z.ort-f.p.ort;float laut=(z.art=="schattenstoss"?.6f:art=="stoss"?.46f:art=="rund"?.42f:art=="rauch"?.4f:art=="gift"?.12f:art=="offen"||art=="gesehen"?.22f:.28f)/(1+.08f*d.magnitude);
  if(!skQuellen[0])for(int i=0;i<skQuellen.Length;i++){var o=new GameObject("Schattenton");o.transform.SetParent(transform,false);var a=skQuellen[i]=o.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;}
  var q=skQuellen[skStimme++%skQuellen.Length];q.Stop();q.clip=SkKlang(art);q.volume=ton.stumm?0:Clamp01(laut*ton.geraeusch);q.pitch=1+.06f*Sin(65.81f*f.k.Bild+z.kunst);
  q.panStereo=Clamp((Cos(spielWinkel)*d.x-Sin(spielWinkel)*d.y)*.091f,-.86f,.86f);q.Play();SkToene++;
 }
 public static AudioClip SkKlang(string art){
  if(skKlang.TryGetValue(art,out var da)&&da)return da;
  var x=SkWelle(art);var c=AudioClip.Create("Schatten."+art,x.Length,1,44100,false);c.SetData(x,0);skKlang[art]=c;return c;
 }
 public static float[] SkWelle(string art){
  const int rate=44100;float dauer=art=="rauch"?1.1f:art=="stoss"?.55f:art=="rund"?.42f:art=="offen"||art=="gesehen"?.5f:art=="gift"?.35f:.22f;var x=new float[(int)(rate*dauer)];uint w=2166136261;foreach(char c in art)w=(w^c)*16777619;
  float Los(){w^=w<<13;w^=w>>17;w^=w<<5;return w/2147483648f-1;}
  float tief=0,band=0,spitze=0,metall=art=="stoss"?.5f:art=="doppel"?.34f:art=="stich"?.2f:art=="rund"?.16f:0;
  for(int i=0;i<x.Length;i++){
   float t=i/(float)rate,u=t/dauer,grenze,huelle,y;
   if(art=="rauch"){grenze=Lerp(1500,260,Sqrt(u));huelle=Min(1,t*30)*Pow(1-u,1.6f);}
   else if(art=="gift"){grenze=Lerp(5200,2600,u);huelle=Min(1,t*40)*Pow(1-u,2);}
   else if(art=="offen"||art=="gesehen"){grenze=art=="offen"?Lerp(350,900,u):Lerp(900,300,u);huelle=Sin(PI*u)*.6f;}
   else {grenze=Lerp(1400,4300,Sin(PI*Min(1,u*1.3f)));huelle=Pow(Sin(PI*Pow(u,.6f)),2);}
   float k=2*Sin(PI*grenze/rate);tief+=k*band;float hoch=Los()-tief-.7f*band;band+=k*hoch;y=(band*.8f+tief*.25f)*huelle;
   if(metall>0){float s=t-(art=="stoss"?.09f:.05f);if(s>0)y+=metall*Exp(-s*22)*(Sin(2*PI*2310*s)+.6f*Sin(2*PI*3870*s)+.35f*Sin(2*PI*6120*s));if(art=="stoss"&&s>0)y+=.9f*Exp(-s*20)*Sin(2*PI*(75+60*Exp(-s*30))*s);}
   if(art=="offen"||art=="gesehen")y+=.35f*Sin(PI*u)*Sin(2*PI*(art=="offen"?Lerp(196,294,u):Lerp(262,175,u))*t);
   x[i]=y;
  }
  foreach(float a in x)spitze=Max(spitze,Abs(a));for(int i=0;i<x.Length;i++)x[i]*=.8f/spitze*Min(1,(x.Length-i)/700f);return x;
 }
}
}
