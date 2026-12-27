using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --sammelprobe [--takte 40]: zwölf gedachte Mitspieler am Platz (O168). Bilder vorher (vier volle Körper, sonst Fernfigur) und nachher
// (Sammelfiguren), dieselben Leute aus der Nähe im Vergleich mit dem vollen Körper, dazu Bildzeit, Rucke und Speicher.
public partial class Ablauf {
 // Was im Speicher liegt, je Art und Name in Byte: So zeigt der Vergleich, woraus ein Zuwachs besteht.
 static Dictionary<string,long> Speicherbild(){
  var d=new Dictionary<string,long>();foreach(var t in new[]{typeof(Texture),typeof(Mesh),typeof(Material),typeof(Shader),typeof(GameObject)})foreach(var o in Resources.FindObjectsOfTypeAll(t)){long n=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o);string k=o.GetType().Name+" "+(t==typeof(GameObject)||t==typeof(Material)?"":o.name);d.TryGetValue(k,out long x);d[k]=x+n;d.TryGetValue("= "+t.Name,out x);d["= "+t.Name]=x+n;}
  d["= verwaltet"]=GC.GetTotalMemory(false);d["= reserviert"]=UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();d["= Grafik"]=UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver();return d;
 }
 static string Zuwachs(Dictionary<string,long> a,Dictionary<string,long> b,int n){
  var l=new List<(string k,long v)>();foreach(var x in b){a.TryGetValue(x.Key,out long v);l.Add((x.Key,x.Value-v));}l.Sort((x,y)=>((y.k[0]=='='?1L<<50:0)+y.v).CompareTo((x.k[0]=='='?1L<<50:0)+x.v));
  var s=new System.Text.StringBuilder();for(int i=0;i<n&&i<l.Count;i++)s.Append(l[i].k+" "+(l[i].v/1048576f).ToString("F1",CultureInfo.InvariantCulture)+" MB, ");return s.ToString();
 }
 IEnumerator Sammelprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;int takte=int.Parse(Arg("--takte","40"),de);const int Z=12;
  var f=new Fahrt(0,0,2,6088227);Einschiffen(f);versteckt=true;yield return null;WetterZuruecksetzen();wetterModus=1;f.k.zeit=630;
  var hier=f.MarktPosition(0);hier=f.g.Nahe(hier,.35f,true,hier);f.p.ort=hier;f.Stopp();List<Vector2> best=null;float bw=0;
  for(int r=0;r<24;r++){float w=r*PI/12;var l=new List<Vector2>();for(float d=2.8f;d<11.9f;d+=.45f)for(int a=-5;a<=5;a++){var q=hier+Fahrt.Richtung(w+a*.075f)*d;if(!f.BedarfPunktFrei(q,.34f))continue;bool nah=false;for(float s=.6f;s<d;s+=.4f)if(!f.BedarfPunktFrei(hier+Fahrt.Richtung(w+a*.075f)*s,.1f)){nah=true;break;}if(nah)continue;foreach(var x in l)if((x-q).sqrMagnitude<1.1f){nah=true;break;}if(!nah)l.Add(q);}if(best==null||l.Count>best.Count){best=l;bw=w;}yield return null;}
  Check(best.Count>=Z,"Platz für zwölf, frei "+best.Count);var gaeste=new NetzFigur[Z];for(int i=0;i<Z;i++)gaeste[i]=Netzgast(i,best[i*best.Count/Z],hier);
  if(gefaehrtenFiguren.Length>0)GefaehrtenBildEnde();netzkoerperAn=true;f.NetzAuge=cam;f.NetzbildVorbereiten();yield return null;var b0a=Speicherbild();long m0=Speicher();var ua=Stopwatch.StartNew();f.NetzbildVorbereiten(true);Log($"SAMMEL | Anprobekörper {Speicher()-m0} MB in {ua.ElapsedMilliseconds} ms: {Zuwachs(b0a,Speicherbild(),6)}");
  var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2};var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);
  void Auge(){var blick=Fahrt.Richtung(bw);cam.fieldOfView=48;cam.transform.position=f.g.Szene(hier+blick*.5f)+Vector3.up*2.1f;cam.transform.LookAt(f.g.Szene(hier+blick*6)+Vector3.up*.9f);}
  void Nah(int i){var o=gaeste[i];var p=f.g.Szene(new Vector2(o.x,o.z));var zu=(f.g.Szene(hier)-p);zu.y=0;zu.Normalize();cam.fieldOfView=34;cam.transform.position=p+Quaternion.Euler(0,24,0)*zu*3.4f+Vector3.up*1.45f;cam.transform.LookAt(p+Vector3.up*.98f);}
  float lang=0,summe=0;int bilder=0;
  void Schritt(float dt){f.k.zeit=630;f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=hier;Bildgang(dt);var u=Stopwatch.StartNew();f.NetzbildAktualisieren(gaeste,int.MinValue,dt);float ms=(float)u.Elapsed.TotalMilliseconds;lang=Max(lang,ms);summe+=ms;bilder++;versteckt=true;meldung=null;}
  IEnumerator Lauf(int n,Func<bool> bis=null){for(int i=0;i<n&&(bis==null||i<40||!bis());i++){Schritt(1/30f);yield return null;}}
  static long Speicher()=>UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()>>20;static double Oben(List<double> l,double q){l.Sort();return l[(int)(q*(l.Count-1))];}
  void Bild(string n,Action a){a();spiegel.Tick();Foto(n,1440,900);}void Zeile(string z)=>Log("SAMMEL | "+z);
  Fahrt.SammelAus=true;Fahrt.NetzVoll=4;yield return Lauf(400,()=>f.NetzbildEchte>=4&&f.NetzbildAnzahl==Z);Bild("zwoelf-vorher",Auge);yield return null;
  var vorBestand=Speicherbild();long vor=Speicher();lang=summe=0;bilder=0;Fahrt.SammelAus=true;Sammelnetz.Bildablage=report;var uhr=Stopwatch.StartNew();yield return Lauf(200);Zeile($"Vergleich, 200 Bilder ohne Vorlagen: Speicher {Speicher()-vor} MB mehr, laengster Ruck {lang:F0} ms");vor=Speicher();Fahrt.SammelAus=false;uhr.Restart();lang=0;bilder=0;yield return Lauf(3000,()=>f.SammelFertig>=Z);
  Zeile(string.Format(de,"{0} Vorlagen in {1} Bildern und {2:F1} s, laengster Ruck {3:F0} ms (Anziehen {4:F0}, Schritt {5:F0}, {6} {7:F0}), Speicher {8} MB mehr",f.SammelFertig,bilder,uhr.Elapsed.TotalSeconds,lang,Fahrt.SammelAnziehen,Fahrt.SammelRuck,Sammelnetz.bericht,Sammelnetz.langMs,Speicher()-vor));
  Zeile("laengster Schritt "+Fahrt.SammelRuckArt+"; Zuwachs: "+Zuwachs(vorBestand,Speicherbild(),28));
  {var t="";foreach(var x in f.sammelAnteil)t+=x.Key+" "+(x.Value>>20)+" MB, ";Zeile("Speicher je Schritt: "+t);}
  {var alle=new List<double>();foreach(var x in f.sammelZeiten){var d=x.Value.ConvertAll(y=>(double)y);alle.AddRange(d);Zeile(string.Format(de,"Schrittzeit {0}: {1} mal, Mitte {2:F1} ms, 95 % {3:F1} ms, laengster {4:F0} ms",x.Key,d.Count,Oben(d,.5),Oben(d,.95),Oben(d,1)));}
   int ueber=alle.FindAll(y=>y>12).Count;Zeile(string.Format(de,"Schrittzeit gesamt: {0} mal, Mitte {1:F1} ms, 95 % {2:F1} ms, ueber 12 ms {3}",alle.Count,Oben(alle,.5),Oben(alle,.95),ueber));}
  Sammelnetz.Bildablage=null;Check(f.SammelFertig>=Z,f.SammelFertig+" Vorlagen statt "+Z);yield return Lauf(30);Zeile($"{f.NetzbildEchte} volle Körper, {f.SammelFiguren} Sammelfiguren, Dreiecke {f.SammelDreiecke()}; {f.SammelSpeicher()}");
  Check(f.SammelFiguren==Z-4,f.SammelFiguren+" Sammelfiguren statt "+(Z-4));Bild("zwoelf-nachher",Auge);yield return null;
  Fahrt.NetzVoll=0;yield return Lauf(60);Bild("zwoelf-nur-sammel",Auge);yield return null;for(int i=0;i<6;i++){Bild("nah-"+i+"-sammel",()=>Nah(i));yield return null;}
  IEnumerator Bewegt(string art){
   for(int i=0;i<6;i++){var o=gaeste[i];float x=o.x,z=o.z,bl=o.blick;var weg=Quaternion.Euler(0,90,0)*new Vector3(hier.x-x,0,hier.y-z).normalized;o.aktion="lauf";o.blick=-Fahrt.Winkel(new Vector2(weg.x,weg.z))*Rad2Deg;
    for(int s=0;s<34;s++){o.x+=weg.x*1.4f/30;o.z+=weg.z*1.4f/30;Schritt(1/30f);if(s==20||s==33)Bild("lauf-"+i+(s==20?"a-":"b-")+art,()=>Nah(i));yield return null;}
    o.x=x;o.z=z;o.blick=bl;o.aktion="ruhe";yield return Lauf(25);o.aktion="schlag";for(int s=0;s<14;s++){Schritt(1/30f);if(s==6)Bild("schlag-"+i+"-"+art,()=>Nah(i));yield return null;}o.aktion="ruhe";yield return Lauf(12);}
  }
  yield return Bewegt("sammel");
  // Wechsel im Gehen: Wie weit springen Hände, Füße und Kopf in dem Bild, in dem der Körper getauscht wird?
  Sammelfigur.immer=true;{float normal=0,sprung=0;var weg=new List<double>();var wegW=new List<double>();int wechsel=0;var alt=new Dictionary<int,(bool voll,Vector3[] p)>();
   for(int s=0;s<260;s++){if(s%65==20)Fahrt.NetzVoll=Fahrt.NetzVoll==0?6:0;
    for(int i=0;i<6;i++){var o=gaeste[i];o.aktion="lauf";float w=(s/26%2==0?1:-1)*1.4f/30;var q=Fahrt.Richtung(bw+PI/2);o.x+=q.x*w;o.z+=q.y*w;}Auge();Schritt(1/30f);yield return null;
    for(int i=0;i<6;i++){var j=f.SammelGelenke(gaeste[i].id,out bool ganz);if(j==null)continue;if(alt.TryGetValue(i,out var a)){float d=0;for(int k=0;k<j.Length;k++)d=Max(d,(j[k]-a.p[k]).magnitude);if(ganz!=a.voll){wechsel++;sprung=Max(sprung,d);wegW.Add(d*100);}else if(s>4){normal=Max(normal,d);weg.Add(d*100);}}alt[i]=(ganz,j);}}
   Zeile(string.Format(de,"Gelenkweg je Bild: sonst Mitte {0:F1}, 95 % {1:F1} cm; beim Wechsel Mitte {2:F1}, 95 % {3:F1} cm",Oben(weg,.5),Oben(weg,.95),Oben(wegW,.5),Oben(wegW,.95)));
   Zeile(string.Format(de,"{0} Wechsel im Gehen: weitester Gelenkweg je Bild sonst {1:F1} cm, beim Wechsel {2:F1} cm",wechsel,normal*100,sprung*100));Check(wechsel>=6,"Wechsel gesehen: "+wechsel);
   // An der Grenze: zwei Leute gehen abwechselnd ein kleines Stück vor und zurück, nur einer kann den vollen Körper haben.
   Fahrt.NetzVoll=1;var x=gaeste[0];var y=gaeste[1];var ax=(x.x,x.z);var ay=(y.x,y.z);var ri=Fahrt.Richtung(bw);var se=Fahrt.Richtung(bw+PI/2);int flackern=-1;bool? war=null;
   for(int s=0;s<360;s++){float u=.7f*Sin(s*.16f);x.x=hier.x+ri.x*(3+u)+se.x*.6f;x.z=hier.y+ri.y*(3+u)+se.y*.6f;y.x=hier.x+ri.x*(3-u)-se.x*.6f;y.z=hier.y+ri.y*(3-u)-se.y*.6f;Schritt(1/30f);f.SammelGelenke(x.id,out bool v);if(war!=v){flackern++;war=v;}yield return null;}
   Zeile($"Grenze: {flackern} Wechsel in 360 Bildern, während zwei Leute um 1,4 m gegeneinander pendeln");Check(flackern<=2,"Flackern an der Grenze: "+flackern);
   (x.x,x.z)=ax;(y.x,y.z)=ay;foreach(var o in gaeste)o.aktion="ruhe";Fahrt.NetzVoll=0;yield return Lauf(60);}Sammelfigur.immer=false;
  // Rückseite: dieselben Leute von hinten
  for(int i=0;i<2;i++){Bild("hinten-"+i+"-sammel",()=>{Nah(i);var p=f.g.Szene(new Vector2(gaeste[i].x,gaeste[i].z));cam.transform.RotateAround(p,Vector3.up,155);cam.transform.LookAt(p+Vector3.up*.98f);});yield return null;}
  Fahrt.NetzVoll=Z;yield return Lauf(400,()=>f.NetzbildEchte>=Z);Bild("zwoelf-voll",Auge);yield return null;for(int i=0;i<6;i++){Bild("nah-"+i+"-voll",()=>Nah(i));yield return null;}
  for(int i=0;i<2;i++){Bild("hinten-"+i+"-voll",()=>{Nah(i);var p=f.g.Szene(new Vector2(gaeste[i].x,gaeste[i].z));cam.transform.RotateAround(p,Vector3.up,155);cam.transform.LookAt(p+Vector3.up*.98f);});yield return null;}
  yield return Bewegt("voll");
  // Bildzeit in Blöcken, dreimal reihum, damit fremde Last jede Fassung trifft
  string[] was={"ohne Leute","4 voll und 8 Sammel","12 Sammel","12 voll"};int[] voll={0,4,0,Z};var bz=new List<double>[4];var cz=new List<double>[4];for(int i=0;i<4;i++){bz[i]=new List<double>();cz[i]=new List<double>();}
  for(int runde=0;runde<3;runde++)for(int v=0;v<4;v++){Fahrt.NetzVoll=voll[v];yield return Lauf(120,()=>f.NetzbildEchte==voll[v]);
   for(int i=0;i<takte;i++){f.k.zeit=630+i/60f;double a=Time.realtimeSinceStartupAsDouble;f.NetzbildAktualisieren(gaeste,int.MinValue,1/60f);double b0=Time.realtimeSinceStartupAsDouble;Auge();
    var teile=new List<Renderer>();if(v==0)foreach(var o in f.NetzProbeKoerper(gaeste))foreach(var q in o.GetComponentsInChildren<Renderer>(false))if(!q.forceRenderingOff){teile.Add(q);q.forceRenderingOff=true;}
    var alt=cam.targetTexture;var akt=RenderTexture.active;cam.targetTexture=ziel;double b=Time.realtimeSinceStartupAsDouble;cam.Render();RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);double c=Time.realtimeSinceStartupAsDouble;cam.targetTexture=alt;RenderTexture.active=akt;foreach(var q in teile)q.forceRenderingOff=false;
    if(i>2){bz[v].Add((c-b)*1000);cz[v].Add((b0-a)*1000);}yield return null;}}
  for(int v=0;v<4;v++)Zeile(string.Format(de,"{0}: Bild Viertel {1:F1} ms, Mitte {2:F1} ms; Bewegung Viertel {3:F2} ms, Mitte {4:F2} ms",was[v],Oben(bz[v],.25),Oben(bz[v],.5),Oben(cz[v],.25),Oben(cz[v],.5)));
  yield return Lauf(200);Zeile($"nach dem Aufräumen {Speicher()-vor} MB mehr als vor den Vorlagen; "+Zuwachs(vorBestand,Speicherbild(),18));
  {long mit=Speicher();f.SammelProbeEnde();Fahrt.SammelAus=true;GC.Collect();yield return Resources.UnloadUnusedAssets();yield return Lauf(30);Zeile($"Vorlagen weggeworfen: {mit-Speicher()} MB frei geworden, das ist ihr echter Platz");Fahrt.SammelAus=false;}
  Fahrt.NetzVoll=Fahrt.NetzEchteMax;netzkoerperAn=false;Destroy(ziel);Destroy(punkt);f.NetzbildLoeschen();versteckt=false;ZumTitel();yield return null;Log("Sammelprobe OK");Application.Quit(0);
 }
}
public partial class Fahrt {
 internal void SammelProbeEnde()=>NetzSammelnEnde();
 internal string SammelSpeicher(){long n=0,b=0;int z=0;foreach(var e in sammlung.Values)if(e.netz!=null){z++;n+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(e.netz.netz);b+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(e.netz.bild);}return $"{z} Vorlagen belegen {n>>20} MB Netze und {b>>20} MB Bilder";}
 internal Vector3[] SammelGelenke(int id,out bool voll){voll=false;if(!netzBilder.TryGetValue(id,out var e))return null;voll=e.original;var r=e.spielfigur?.rig??e.sammel?.Rig;if(r==null)return null;var a=new List<Vector3>();foreach(string n in new[]{"head","hand_l","hand_r","foot_l","foot_r","pelvis"})a.Add(r.stelle[r.mass.nr[n]]+Vector3.up*r.hoehe);return a.ToArray();}
 internal string SammelDreiecke(){var l=new List<string>();foreach(var e in sammlung.Values)if(e.netz!=null)l.Add(e.netz.dreiecke/1000+"k");return string.Join(" ",l)+", gerechnet "+(SammelGroesse()>>20)+" MB";}
}
}
