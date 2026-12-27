using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --netzkoerperprobe [--takte 60]: Was kostet ein voller Körper im Netzspiel? Zwanzig gedachte Mitspieler am Platz, ohne Server,
// davon 4, 12 und 20 mit vollem Körper. Jede Messung ist ein echtes Bild, weil Unity Körper nur einmal je Bild verformt.
public partial class Ablauf {
 bool netzkoerperAn; // Die Ausbilder am Markt nutzen dieselbe Anzeige und würden die gedachten Gäste jedes Bild wieder entfernen.
 static NetzFigur Netzgast(int i,Vector2 ort,Vector2 zu){
  string[] serie={"glut","nebel","hirsch"};bool mann=i%2==0;string s=serie[i/2%3];
  var g=new Eigenfigur{version=Eigenfigur.Version,volk=i%3==2?1:0,haut=i%4+1,haar=(i*2)%6,tracht=i%6,bart=0};g.Setze((int)Figurform.F.Statur,-.6f+.3f*(i%5));
  return new NetzFigur{id=700+i,name="Gast "+(i+1),form=mann?"m":"w",art="held",figurenId=mann?3+i/2%3:i/2%3,rolle=i%3==0?"krieger":i%3==1?"bogen":"magie",waffe=i%3==0?"klinge":i%3==1?"bogen":"stab",klasse=-1,hp=100,maxhp=100,
   satz=new[]{s+".0",s+".1",s+".2"},gestalt=i%4==3?null:g,aktion=i%5==4?"lauf":"ruhe",x=ort.x,z=ort.y,blick=-Fahrt.Winkel(zu-ort)*Rad2Deg};
 }
 IEnumerator Netzkoerperprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;int takte=int.Parse(Arg("--takte","60"),de);
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);versteckt=true;yield return null;WetterZuruecksetzen();wetterModus=1;f.k.zeit=630;
  // Blickrichtung mit dem meisten freien Platz, dann zwanzig Plätze zwischen 2,8 und 11,8 m.
  var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();List<Vector2> best=null;float bw=0;
  for(int r=0;r<24;r++){float w=r*PI/12;var l=new List<Vector2>();for(float d=2.8f;d<11.9f;d+=.45f)for(int a=-6;a<=6;a++){var q=hier+Fahrt.Richtung(w+a*.075f)*d;if(!f.BedarfPunktFrei(q,.34f))continue;bool nah=false;for(float s=.6f;s<d;s+=.4f)if(!f.BedarfPunktFrei(hier+Fahrt.Richtung(w+a*.075f)*s,.1f)){nah=true;break;}if(nah)continue;foreach(var x in l)if((x-q).sqrMagnitude<1.1f){nah=true;break;}if(!nah)l.Add(q);}if(best==null||l.Count>best.Count){best=l;bw=w;}yield return null;}
  Check(best.Count>=20,"Platz für zwanzig, frei "+best.Count);var orte=new List<Vector2>();for(int i=0;i<20;i++)orte.Add(best[i*best.Count/20]);
  var gaeste=new NetzFigur[20];for(int i=0;i<20;i++)gaeste[i]=Netzgast(i,orte[i],hier);
  if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;f.NetzAuge=cam;f.NetzbildVorbereiten();
  var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2};var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);
  void Auge(){var blick=Fahrt.Richtung(bw);var a=f.g.Szene(hier+blick*.5f)+Vector3.up*2.1f;cam.fieldOfView=48;cam.transform.position=a;cam.transform.LookAt(f.g.Szene(hier+blick*6)+Vector3.up*.9f);}
  float langBild=0,summe=0;
  void Schritt(float dt){f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=hier;Bildgang(dt);var u=Stopwatch.StartNew();f.NetzbildAktualisieren(gaeste,int.MinValue,dt);float ms=(float)u.Elapsed.TotalMilliseconds;langBild=Max(langBild,ms);summe+=ms;versteckt=true;meldung=null;}
  static double Oben(List<double> l,double q){l.Sort();return l[(int)(q*(l.Count-1))];}
  static long Speicher()=>UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()>>20;
  IEnumerator Ruhe(float sekunden){float ab=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-ab<sekunden){Schritt(1/30f);yield return null;}}
  var zeilen=new List<string>{"was,wert"};void Zeile(string z){zeilen.Add(z);Log("NETZKOERPER | "+z);}
  // Aufbau: Bild und Speicher je Stufe, dazu der längste Ruck.
  foreach(int n in new[]{4,12,20}){
   long vor=Speicher();int alt=f.NetzbildEchte;Fahrt.NetzVoll=n;langBild=0;for(int i=0;i<60||f.NetzbildEchte<n&&i<400;i++){Schritt(1/30f);yield return null;}yield return Ruhe(3);
   Zeile(string.Format(de,"Aufbau {0} auf {1}: laengster Ruck {2:F0} ms, Speicher {3} MB mehr",alt,f.NetzbildEchte,langBild,Speicher()-vor));
   Check(f.NetzbildEchte==n&&f.NetzbildAnzahl==20,$"{f.NetzbildEchte} volle Körper statt {n}, {f.NetzbildAnzahl} Figuren");Auge();spiegel.Tick();Foto("netz-"+n+"-voll",1440,900);yield return null;}
  // Bildzeit: alle zwanzig stehen, je Bild ist eine andere Auswahl sichtbar. So trifft fremde Last jede Auswahl gleich oft.
  var figuren=f.NetzProbeKoerper(gaeste);var teile=new List<Renderer[]>();foreach(var o in figuren)teile.Add(o.GetComponentsInChildren<Renderer>(false));
  {var nachStoff=new SortedDictionary<string,long>(StringComparer.Ordinal);for(int i=0;i<20;i++)foreach(var x in teile[i])if(x.enabled&&x is SkinnedMeshRenderer s&&s.sharedMesh){string k=(i%2==0?"Mann ":"Frau ")+(s.sharedMaterial?s.sharedMaterial.shader.name:"-");nachStoff.TryGetValue(k,out var v);nachStoff[k]=v+s.sharedMesh.vertexCount;}foreach(var q in nachStoff)Zeile("Ecken "+q.Key+" "+q.Value/10000+"k je Person");}
  var auswahl=new List<(string was,Func<int,bool> da,Action an,Action ab)>();void A(string was,Func<int,bool> da,Action an=null,Action ab=null)=>auswahl.Add((was,da,an,ab));
  void Schatten(bool an){foreach(var g in teile)foreach(var x in g)if(x)x.shadowCastingMode=an?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;}
  A("0",i=>false);A("4",i=>i<4);A("8",i=>i<8);A("12",i=>i<12);A("20",i=>true);A("10 Maenner",i=>i%2==0);A("10 Frauen",i=>i%2==1);
  A("20 ohne Schatten",i=>true,()=>Schatten(false),()=>Schatten(true));A("20 mindestens Stufe 2",i=>true,()=>Figurstufen.mindestens=2,()=>Figurstufen.mindestens=0);A("20 volle Netze",i=>true,()=>Figurstufen.aus=true,()=>Figurstufen.aus=false);
  var ms=new List<double>[auswahl.Count];for(int i=0;i<ms.Length;i++)ms[i]=new List<double>();var haltung=new List<double>();var wuerfel=new System.Random(5);var reihe=new List<int>();
  for(int runde=0;runde<takte;runde++){reihe.Clear();for(int i=0;i<auswahl.Count;i++)reihe.Insert(wuerfel.Next(reihe.Count+1),i);
   foreach(int w in reihe){var x=auswahl[w];f.k.zeit+=1/60f;double a=Time.realtimeSinceStartupAsDouble;f.NetzbildAktualisieren(gaeste,int.MinValue,1/60f);haltung.Add((Time.realtimeSinceStartupAsDouble-a)*1000);
    for(int i=0;i<20;i++)foreach(var q in teile[i])if(q)q.forceRenderingOff=!x.da(i);x.an?.Invoke();Auge();
    var alt=cam.targetTexture;var akt=RenderTexture.active;cam.targetTexture=ziel;double b=Time.realtimeSinceStartupAsDouble;cam.Render();RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);double c=Time.realtimeSinceStartupAsDouble;cam.targetTexture=alt;RenderTexture.active=akt;x.ab?.Invoke();
    if(runde>1)ms[w].Add((c-b)*1000);yield return null;}}
  for(int i=0;i<20;i++)foreach(var q in teile[i])if(q)q.forceRenderingOff=false;
  for(int i=0;i<ms.Length;i++)Zeile(string.Format(de,"Bild {0}: bestes {1:F1} ms, Viertel {2:F1} ms, Mitte {3:F1} ms",auswahl[i].was,Oben(ms[i],0),Oben(ms[i],.25),Oben(ms[i],.5)));
  {long tris=0,ren=0,mats=0;foreach(var g in teile)foreach(var x in g)if(x.enabled){ren++;mats+=x.sharedMaterials.Length;}Zeile($"Teile je Person {ren/20}, Stoffe je Person {mats/20}, Lichter mit Schatten {System.Linq.Enumerable.Count(FindObjectsByType<Light>(FindObjectsInactive.Exclude),l=>l.enabled&&l.shadows!=LightShadows.None)}");}
  // Zweite Runde mit Kurznetzen: dieselbe Aufnahme, verglichen wieder mit dem leeren Platz.
  {long vor=Speicher();var kurz=new List<Kurzkoerper>();foreach(var o in figuren)kurz.Add(new Kurzkoerper(o));int schritte=0;bool offen=true;while(offen&&schritte<400){offen=false;for(int i=0;i<20;i++){if(!kurz[i].Bereiten(Figurstufen.KurzStufe(Vector2.Distance(orte[i],hier),0))){offen=true;break;}}schritte++;yield return null;}
   for(int i=0;i<20;i++)kurz[i].Setze(Figurstufen.KurzStufe(Vector2.Distance(orte[i],hier),0));for(int i=0;i<6;i++){Schritt(1/30f);yield return null;}
   Zeile($"Kurznetze {Figurstufen.Kurznetze}, laengster Bau {Figurstufen.KurzMs:0} ms, Speicher {Speicher()-vor} MB mehr");Auge();spiegel.Tick();Foto("netz-20-kurz",1440,900);yield return null;
   string[] wer={"0","4","12","20","20 ohne Schatten"};var zeit=new List<double>[5];var cpu=new List<double>[5];for(int i=0;i<5;i++){zeit[i]=new List<double>();cpu[i]=new List<double>();}
   for(int runde=0;runde<takte;runde++)for(int v=0;v<5;v++){int w=(v*2+runde)%5;f.k.zeit+=1/60f;f.NetzbildAktualisieren(gaeste,int.MinValue,1/60f);int bis=w==0?0:w==1?4:w==2?12:20;for(int i=0;i<20;i++)foreach(var q in teile[i])if(q)q.forceRenderingOff=i>=bis;if(w==4)Schatten(false);Auge();
    var alt=cam.targetTexture;var akt=RenderTexture.active;cam.targetTexture=ziel;double b=Time.realtimeSinceStartupAsDouble;cam.Render();double m=Time.realtimeSinceStartupAsDouble;RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);double c=Time.realtimeSinceStartupAsDouble;cam.targetTexture=alt;RenderTexture.active=akt;if(w==4)Schatten(true);if(runde>1){zeit[w].Add((c-b)*1000);cpu[w].Add((m-b)*1000);}yield return null;}
   for(int i=0;i<5;i++)Zeile(string.Format(de,"Kurz {0}: bestes {1:F1} ms, Viertel {2:F1} ms, Mitte {3:F1} ms, davon Prozessor {4:F1} ms",wer[i],Oben(zeit[i],0),Oben(zeit[i],.25),Oben(zeit[i],.5),Oben(cpu[i],.25)));
   foreach(var x in kurz)x.Setze(0);for(int i=0;i<20;i++)foreach(var q in teile[i])if(q)q.forceRenderingOff=false;}
  Zeile(string.Format(de,"Haltung fuer 20: Viertel {0:F2} ms, Mitte {1:F2} ms",Oben(haltung,.25),Oben(haltung,.5)));
  File.WriteAllLines(Path.Combine(report,"Netzkoerper.csv"),zeilen);Fahrt.NetzVoll=Fahrt.NetzEchteMax;netzkoerperAn=false;
  Destroy(ziel);Destroy(punkt);f.NetzbildLoeschen();versteckt=false;ZumTitel();yield return null;Log("Netzkoerperprobe OK");Application.Quit(0);
 }
}
public partial class Fahrt {
 internal static int NetzVoll=NetzEchteMax; // Proben: wie viele volle Körper höchstens
 internal List<GameObject> NetzProbeKoerper(NetzFigur[] von){var l=new List<GameObject>();foreach(var n in von)l.Add(netzBilder[n.id].inhalt);return l;}
}
}
