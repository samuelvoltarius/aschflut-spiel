using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.LowLevel;
using static UnityEngine.Mathf;
namespace Aschflut {
// Zeit je Abschnitt eines Bildes, wie Unity ihn abarbeitet: eine Marke hinter jeder Phase der Bildschleife, dazu jede Kamera.
// Nur Proben schalten das ein. Danach steht die alte Bildschleife wieder.
static class Bildphasen {
 public static readonly Dictionary<string,List<float>> Alle=new Dictionary<string,List<float>>(StringComparer.Ordinal);
 public static bool Sammeln;
 // Bei unsichtbarem Fenster zeichnet Unity keine Kamera. Dann zeichnet die Probe selbst, an derselben Stelle der Bildschleife.
 public static Action Zeichnen;public static Camera Haupt;static int gezeichnet;
 static void Selbst(){if(Zeichnen!=null&&gezeichnet==0){Zeichnen();Marke("Z Zeichnen");}gezeichnet=0;}
 static readonly Dictionary<string,double> jetzt=new Dictionary<string,double>(StringComparer.Ordinal);
 static long letzte,anfang,kamera;static PlayerLoopSystem alt;static bool an;
 static double Ms(long t)=>t*1000d/Stopwatch.Frequency;
 static void Dazu(string was,double ms){jetzt.TryGetValue(was,out double v);jetzt[was]=v+ms;}
 static void Marke(string was){long t=Stopwatch.GetTimestamp();Dazu(was,Ms(t-letzte));letzte=t;}
 static void Bildanfang(){
  long t=Stopwatch.GetTimestamp();if(anfang!=0&&Sammeln){Dazu("0 Bild gesamt",Ms(t-anfang));foreach(var x in jetzt){if(!Alle.TryGetValue(x.Key,out var l))Alle[x.Key]=l=new List<float>();l.Add((float)x.Value);}}
  jetzt.Clear();anfang=letzte=t;
 }
 static void Vor(Camera c){if(c==Haupt)gezeichnet++;kamera=Stopwatch.GetTimestamp();}
 static void Mitte(Camera c){long t=Stopwatch.GetTimestamp();Dazu("K "+c.name+": Auswahl der Netze",Ms(t-kamera));kamera=t;}
 static void Nach(Camera c){long t=Stopwatch.GetTimestamp();Dazu("K "+c.name+": Schatten und Zeichnen",Ms(t-kamera));kamera=t;}
 public static void Ein(){
  if(an)return;an=true;anfang=0;alt=PlayerLoop.GetCurrentPlayerLoop();var neu=alt;neu.subSystemList=(PlayerLoopSystem[])alt.subSystemList.Clone();
  for(int i=0;i<neu.subSystemList.Length;i++){
   var oben=neu.subSystemList[i];var l=new List<PlayerLoopSystem>();if(i==0)l.Add(new PlayerLoopSystem{type=typeof(Bildphasen),updateDelegate=Bildanfang});
   if(oben.subSystemList!=null)foreach(var s in oben.subSystemList){l.Add(s);string was="P "+(oben.type?.Name??"?")+"."+(s.type?.Name??"?");l.Add(new PlayerLoopSystem{type=typeof(Bildphasen),updateDelegate=()=>Marke(was)});if(was=="P PostLateUpdate.FinishFrameRendering")l.Add(new PlayerLoopSystem{type=typeof(Bildphasen),updateDelegate=Selbst});}
   oben.subSystemList=l.ToArray();neu.subSystemList[i]=oben;
  }
  PlayerLoop.SetPlayerLoop(neu);Camera.onPreCull+=Vor;Camera.onPreRender+=Mitte;Camera.onPostRender+=Nach;
 }
 public static void Aus(){if(!an)return;an=false;PlayerLoop.SetPlayerLoop(alt);Camera.onPreCull-=Vor;Camera.onPreRender-=Mitte;Camera.onPostRender-=Nach;}
}
// --bildzeitprobe [--bilder 30] [--runden 3]: Bildzeit am Markt aus dem Spiel selbst, ohne Bildaufnahme.
// "wie im Spiel" läuft über Update() wie bei einem Spieler, "Prüfmodus" über denselben Weg mit gesetztem Prüfschalter.
// Danach fällt je ein Posten weg. Alles abwechselnd im selben Lauf, damit fremde Last alle gleich trifft.
public partial class Ablauf {
 // Wer steht im Bild und was kostet er: Netze, Materialien (je eins ein eigener Zeichenaufruf, je Schattenstufe noch einmal), Dreiecke.
 void Bildinventar(){
  var ebenen=GeometryUtility.CalculateFrustumPlanes(cam);var je=new Dictionary<string,(int n,int mat,long tri,int schatten)>(StringComparer.Ordinal);
  string Wurzel(Transform t){string b=t.name;while(t.parent){t=t.parent;b=t.parent?b:t.name;if(t.parent&&!t.parent.parent)b=t.parent.name+"/"+t.name;}return b;}
  foreach(var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)){
   if(!r.enabled||r.forceRenderingOff||(cam.cullingMask&(1<<r.gameObject.layer))==0)continue;var m=r is SkinnedMeshRenderer s?s.sharedMesh:r.TryGetComponent<MeshFilter>(out var mf)?mf.sharedMesh:null;if(!m)continue;
   if((r.bounds.ClosestPoint(cam.transform.position)-cam.transform.position).magnitude>QualitySettings.shadowDistance&&!GeometryUtility.TestPlanesAABB(ebenen,r.bounds))continue;
   long tri=0;for(int i=0;i<m.subMeshCount;i++)tri+=(long)m.GetIndexCount(i)/3;string k=(r is SkinnedMeshRenderer?"Haut ":"Fest ")+"E"+r.gameObject.layer+" "+Wurzel(r.transform);
   je.TryGetValue(k,out var v);v.n++;v.mat+=r.sharedMaterials.Length;v.tri+=tri;if(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off){v.schatten++;}je[k]=v;
  }
  foreach(var art in new[]{"Haut","Fest"}){var l=je.Where(x=>x.Key.StartsWith(art)).ToList();foreach(var e in l.GroupBy(x=>x.Key.Split(' ')[1]))Log("BILDZEIT |   Ebene "+e.Key+" "+art+": "+e.Sum(x=>x.Value.n)+" Netze, "+e.Sum(x=>x.Value.mat)+" Materialien, "+e.Sum(x=>x.Value.schatten)+" werfen Schatten, "+e.Sum(x=>x.Value.tri)/1000+" Tsd. Dreiecke (Pflanzen ohne Renderer fehlen)");Log("BILDZEIT | Inventar "+art+": "+l.Sum(x=>x.Value.n)+" Netze, "+l.Sum(x=>x.Value.mat)+" Materialien, "+l.Sum(x=>x.Value.schatten)+" werfen Schatten, "+l.Sum(x=>x.Value.tri)/1000+" Tsd. Dreiecke");
   foreach(var x in l.OrderByDescending(x=>x.Value.tri).Take(25))Log("BILDZEIT |   I "+x.Key.PadRight(60)+" Netze "+x.Value.n+", Materialien "+x.Value.mat+", Schatten "+x.Value.schatten+", Tsd. Dreiecke "+x.Value.tri/1000);
   foreach(var x in l.OrderByDescending(x=>x.Value.mat).Take(12))Log("BILDZEIT |   M "+x.Key.PadRight(60)+" Materialien "+x.Value.mat+", Netze "+x.Value.n);}
 }
 IEnumerator Bildzeitprobe(){
  Bereit();ZumTitel();Bildgang(.01f);yield return null;var de=CultureInfo.InvariantCulture;int bilder=int.Parse(Arg("--bilder","30"),de),runden=int.Parse(Arg("--runden","3"),de);
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);versteckt=true;yield return null;WetterZuruecksetzen();wetterModus=1;f.k.zeit=654;
  var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();fenster="";
  void Halten(){f.k.gegner.Clear();f.k.gefahr=0;f.p.hp=Max(f.p.hp,100);f.p.ort=hier;fenster="";meldung=null;if(Abs(f.k.zeit-654)>25)f.k.zeit=654;}
  var ziel=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2,name="Bildzeit"};
  QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;cam.targetTexture=ziel;
  for(int i=0;i<200;i++){Halten();hain?.Sicht(cam);Bildgang(1/30f);yield return null;}
  versteckt=false;hain?.Sicht(cam);Bildgang(1/60f);yield return null;hain?.Sicht(cam);weltpflanzen?.Sicht(cam);cam.Render();
  {var alt=RenderTexture.active;RenderTexture.active=ziel;var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=alt;System.IO.File.WriteAllBytes(System.IO.Path.Combine(report,"markt.png"),t.EncodeToPNG());Destroy(t);}
  Log("BILDZEIT | Bild "+cam.pixelWidth+"x"+cam.pixelHeight+", Rechenkerne "+SystemInfo.processorCount+", Zeichenfaden "+SystemInfo.renderingThreadingMode+", Karte misst mit "+FrameTimingManager.IsFeatureEnabled()+", Schrittweises Aufraeumen "+UnityEngine.Scripting.GarbageCollector.isIncremental);
  Bildinventar();
  var haeute=new List<SkinnedMeshRenderer>();int maske=-1;Light[] lichter=null;LightShadows[] schatten=null;
  void Vor(Camera c){if(c==cam&&maske!=-1)c.cullingMask&=maske;}int volleMaske=0;void Merken(Camera c){if(c==cam)volleMaske=c.cullingMask;}void Zurueck(Camera c){if(c==cam)c.cullingMask=volleMaske;}
  void Haut(bool weg){if(weg){haeute.Clear();foreach(var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))if(!r.forceRenderingOff&&r.enabled){r.forceRenderingOff=true;haeute.Add(r);}}else foreach(var r in haeute)if(r)r.forceRenderingOff=false;}
  void Schatten(bool weg){if(weg){lichter=FindObjectsByType<Light>(FindObjectsInactive.Exclude);schatten=Array.ConvertAll(lichter,x=>x.shadows);foreach(var x in lichter)x.shadows=LightShadows.None;}else for(int i=0;i<lichter.Length;i++)if(lichter[i])lichter[i].shadows=schatten[i];}
  var klein=new RenderTexture(480,270,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2,name="Bildzeit klein"};var schattig=new List<SkinnedMeshRenderer>();
  void HautSchatten(bool weg){if(weg){schattig.Clear();foreach(var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))if(r.enabled&&r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.On){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;schattig.Add(r);}}else foreach(var r in schattig)if(r)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;}
  bool warten=false;var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);
  void Selbst(){cam.Render();if(warten){var alt=RenderTexture.active;RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=alt;}else GL.Flush();}
  var faelle=new (string name,Action<bool> tun)[]{
   ("Pruefmodus",null),("wie im Spiel",null),("ohne Oberflaeche",x=>versteckt=x),("ohne Schatten",Schatten),("ohne Haeute (Koerper, Kleidung, Tiere)",Haut),
   ("ohne Pflanzen, Boden, Felsen und feste Bauten (Ebene 27)",x=>maske=x?~(1<<27):-1),("Haeute ohne Schatten",HautSchatten),("kleines Bild 480x270",x=>cam.targetTexture=x?klein:ziel),("nichts zeichnen",x=>maske=x?0:-1),("alte Rechnung ohne Fadenverteilung",x=>Mehrkern.aus=Bodenraster.aus=Teilschritt.alle=x),("alle Teilschritte bei langsamem Bild",x=>Teilschritt.alle=x),("mit Warten auf die Karte",x=>warten=x),("nichts zeichnen, mit Warten auf die Karte",x=>{warten=x;maske=x?0:-1;}),("wie im Spiel mit Stoppuhren",x=>Figurzeit.An=x)};
  var werte=new Dictionary<string,List<float>>[faelle.Length];var zahlen=new List<(string,ProfilerRecorder)>();
  foreach(string n in new[]{"Draw Calls Count","SetPass Calls Count","Shadow Casters Count","Triangles Count","Vertices Count","Visible Skinned Meshes Count"})zahlen.Add((n,ProfilerRecorder.StartNew(ProfilerCategory.Render,n)));
  zahlen.Add(("GC Allocated In Frame",ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame")));
  var karte=new List<double>[faelle.Length];var zeitbild=new FrameTiming[1];var summen=new Dictionary<string,double>[faelle.Length];var aufgeraeumt=new int[faelle.Length];
  Camera.onPreCull+=Merken;Camera.onPreCull+=Vor;Camera.onPostRender+=Zurueck;Bildphasen.Haupt=cam;Bildphasen.Zeichnen=Selbst;Bildphasen.Ein();
  try{
   for(int runde=0;runde<runden;runde++)for(int nr=0;nr<faelle.Length;nr++){
    var fall=faelle[nr];Halten();fall.tun?.Invoke(true);if(nr==faelle.Length-1&&runde==0)Figurzeit.Leeren();
    Bildphasen.Alle.Clear();werte[nr]??=new Dictionary<string,List<float>>();karte[nr]??=new List<double>();summen[nr]??=new Dictionary<string,double>();int gc=0;
    alsSpiel=nr!=0;
    try{for(int i=-8;i<bilder;i++){
     Halten();if(i==0){Bildphasen.Sammeln=true;gc=GC.CollectionCount(0);}
     if(nr==0){hain?.Sicht(cam);Rahmen(Min(Time.unscaledDeltaTime,.095f),Screen.width,Screen.height);}
     FrameTimingManager.CaptureFrameTimings();if(i>=0&&FrameTimingManager.GetLatestTimings(1,zeitbild)>0)karte[nr].Add(zeitbild[0].gpuFrameTime);
     if(i>=0)foreach(var (n,r) in zahlen){summen[nr].TryGetValue(n,out double v);summen[nr][n]=v+(r.Valid?r.LastValue:0);}
     yield return null;}}
    finally{alsSpiel=false;Bildphasen.Sammeln=false;fall.tun?.Invoke(false);}
    aufgeraeumt[nr]+=GC.CollectionCount(0)-gc;foreach(var x in Bildphasen.Alle){if(!werte[nr].TryGetValue(x.Key,out var l))werte[nr][x.Key]=l=new List<float>();l.AddRange(x.Value);}
   }
  }finally{alsSpiel=false;Bildphasen.Zeichnen=null;Bildphasen.Aus();Camera.onPreCull-=Merken;Camera.onPreCull-=Vor;Camera.onPostRender-=Zurueck;}
  static float Teil(List<float> l,float q){if(l.Count==0)return 0;l.Sort();return l[(int)(q*(l.Count-1))];}
  int menge=bilder*runden;
  for(int nr=0;nr<faelle.Length;nr++){var w=werte[nr];var g=w["0 Bild gesamt"];karte[nr].Sort();
   Log(string.Format(de,"BILDZEIT | {0}: Bild Mitte {1:F1} ms, Viertel {2:F1}, 95 % {3:F1}, laengstes {4:F1}; Karte {5:F1} ms; aufgeraeumt {6} mal in {7} Bildern; {8}",faelle[nr].name,Teil(g,.5f),Teil(g,.25f),Teil(g,.95f),Teil(g,1),karte[nr].Count>0?karte[nr][karte[nr].Count/2]:-1,aufgeraeumt[nr],menge,string.Join(", ",summen[nr].Select(x=>x.Key+" "+(x.Value/menge).ToString("F0",de)))));
   foreach(var x in w.Where(x=>x.Key[0]!='0').OrderByDescending(x=>x.Value.Sum())){float mitte=Teil(x.Value,.5f),spitze=Teil(x.Value,.95f);if(x.Value.Sum()/menge>.25f)Log(string.Format(de,"BILDZEIT |   {0,-70} Mitte {1,7:F2} ms, 95 % {2,7:F2}",x.Key,mitte,spitze));}
  }
  foreach(var x in Figurzeit.Alle.OrderBy(x=>x.Key[0]).ThenByDescending(x=>x.Value.ticks)){double ms=x.Value.ticks*1000d/Stopwatch.Frequency/((bilder+8)*runden);if(ms>.15)Log(string.Format(de,"BILDZEIT |   Uhr {0,-34} {1,7:F2} ms je Bild",x.Key,ms));}
  foreach(var (_,r) in zahlen)r.Dispose();cam.targetTexture=null;Destroy(ziel);Log("Bildzeitprobe OK");Application.Quit(0);
 }
}
}
