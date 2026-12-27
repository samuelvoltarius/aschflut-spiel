using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wohin geht die Bildzeit? Gleicher Blick, je Durchgang ist genau ein Teil des Bildes abgeschaltet.
// Zwischen den Durchgängen steht jedes Mal ein volles Bild als Bezug, damit fremde Last auffällt.
//   --kostenprobe [--takte 40] [--licht 630]
public partial class Ablauf {
 IEnumerator Kostenprobe(){
   Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;
   var d=CultureInfo.InvariantCulture;int takte=int.TryParse(Arg("--takte","40"),out int zahl)?Clamp(zahl,8,400):40;
   float uhr=float.TryParse(Arg("--licht","630"),NumberStyles.Float,d,out float q0)?q0:630;
   var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2};
   var klein=new RenderTexture(720,450,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2};
   var eins=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=1};
   var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);var zeilen=new List<string>{"Durchgang,ms,CPU_ms,Ersparnis_ms"};
   (double ms,double cpu) Miss(RenderTexture rt){
     var bild=new List<double>();var cpu=new List<double>();var alt=cam.targetTexture;var aktiv=RenderTexture.active;cam.targetTexture=rt;hain?.Sicht(cam);
     for(int i=-4;i<takte;i++){double a=Time.realtimeSinceStartupAsDouble;cam.Render();double b=Time.realtimeSinceStartupAsDouble;RenderTexture.active=rt;punkt.ReadPixels(new Rect(0,0,1,1),0,0);if(i<0)continue;bild.Add((Time.realtimeSinceStartupAsDouble-a)*1000);cpu.Add((b-a)*1000);}
     cam.targetTexture=alt;RenderTexture.active=aktiv;bild.Sort();cpu.Sort();return(bild[takte/4],cpu[takte/4]);
   }
   double bezug=0;
   void Schreib(string name,(double ms,double cpu) m){string z=string.Format(d,"{0},{1:F2},{2:F2},{3:F2}",name,m.ms,m.cpu,bezug-m.ms);zeilen.Add(z);Log("Kosten "+z);}
   void Ohne(string name,Action aus,Action an,RenderTexture rt=null){bezug=Miss(ziel).ms;aus();(double,double) m;try{m=Miss(rt?rt:ziel);}finally{an();}Schreib(name,m);}
   var f=new Fahrt(0,0,2,6088227);f.s.modus=0;f.s.stil=0;Einschiffen(f);versteckt=true;yield return null;f.k.gegner.Clear();f.k.gefahr=0;
   var schmied=schmiedewacht.SchmiedGestalt.ort.position;var s=new Vector2(schmied.x,-schmied.z);var ort=s+new Vector2(3.4f,4.6f);
   WetterZuruecksetzen();wetterModus=1;f.k.zeit=uhr;
   f.p.ort=f.g.Nahe(ort,.35f,true,ort);f.Stopp();f.k.anker=f.g.Bezirk(f.p.ort);float yaw=Atan2(-(s-f.p.ort).x,-(s-f.p.ort).y);
   f.p.winkel=yaw+PI;StartKamera();spielWinkel=yaw;spielNeigung=.12f;spielZoom=4.2f;VorDemSchritt();InsBild(.27f,true);Effekte(.016f);
   for(int i=0;i<10;i++){f.k.zeit+=1/30f;VorDemSchritt();InsBild(1/30f);Effekte(1/30f);yield return null;}
   u.Anfang(1440,900,true);Foto("kosten-voll",1440,900);
   var renderer=FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r=>r.enabled&&!r.forceRenderingOff&&(cam.cullingMask&(1<<r.gameObject.layer))!=0).ToArray();
   bezug=Miss(ziel).ms;Schreib("voll",Miss(ziel));
   Log($"Figurstufen: {Figurstufen.Netze} Netze, {Figurstufen.Bilder} Teile vereinfacht");
   Ohne("volle Figurnetze",()=>Figurstufen.aus=true,()=>Figurstufen.aus=false);
   Figurstufen.aus=true;cam.Render();Foto("kosten-figuren-voll",1440,900);Figurstufen.aus=false;
   Ohne("halbe Auflösung",()=>{},()=>{},klein);Ohne("ohne Kantenglättung",()=>{},()=>{},eins);
   var film=cam.GetComponents<MonoBehaviour>().Where(m=>m.enabled).ToArray();
   foreach(var m in film)Ohne("ohne "+m.GetType().Name,()=>m.enabled=false,()=>m.enabled=true);
   int menge=Shader.GetGlobalInt("_Amount");foreach(int n in new[]{0,4,8})if(n<menge)Ohne("Lampen "+n+" statt "+menge,()=>Shader.SetGlobalInt("_Amount",n),()=>Shader.SetGlobalInt("_Amount",menge));
   foreach(var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))if(l.enabled){var art=l.shadows;if(art!=LightShadows.None)Ohne("ohne Schatten "+l.name,()=>l.shadows=LightShadows.None,()=>l.shadows=art);}
   int maske=cam.cullingMask;for(int e=0;e<32;e++){int bit=1<<e;if((maske&bit)!=0&&renderer.Any(r=>r.gameObject.layer==e))Ohne("ohne Ebene "+e,()=>cam.cullingMask=maske&~bit,()=>cam.cullingMask=maske);}
   // Nach Shader und nach Wurzelgruppe, die teuersten zuerst sichtbar gemacht.
   void Gruppen(string was,Func<Renderer,string> nach){foreach(var g in renderer.Where(r=>r&&r.isVisible).GroupBy(nach).OrderByDescending(g=>g.Count()).Take(28)){var teil=g.ToArray();long ecken=0;foreach(var r in teil){var mf=r.GetComponent<MeshFilter>();var netz=mf?mf.sharedMesh:(r as SkinnedMeshRenderer)?.sharedMesh;if(netz)for(int i=0;i<netz.subMeshCount;i++)ecken+=(long)netz.GetIndexCount(i)/3;}
     Ohne($"{was} {g.Key} ({teil.Length} Teile {ecken/1000}k Dreiecke)",()=>{foreach(var r in teil)r.forceRenderingOff=true;},()=>{foreach(var r in teil)r.forceRenderingOff=false;});}}
   if(Flag("--kurz")){File.WriteAllLines(Path.Combine(report,"Kosten.csv"),zeilen);Log("Kostenprobe OK");Application.Quit(0);yield break;}
   Gruppen("Shader",r=>r.sharedMaterial?r.sharedMaterial.shader.name:"-");yield return null;
   Gruppen("Wurzel",r=>{var t=r.transform;while(t.parent&&t.parent.parent)t=t.parent;return t.name.Replace(',',' ');});
   Gruppen("Stoff",r=>r.sharedMaterial?r.sharedMaterial.name.Replace(',',' '):"-");
   Ohne("ohne alle Renderer",()=>{foreach(var r in renderer)if(r)r.forceRenderingOff=true;},()=>{foreach(var r in renderer)if(r)r.forceRenderingOff=false;});
   Ohne("leeres Bild",()=>cam.cullingMask=0,()=>cam.cullingMask=maske);
   File.WriteAllLines(Path.Combine(report,"Kosten.csv"),zeilen);Destroy(ziel);Destroy(klein);Destroy(eins);Destroy(punkt);Log("Kostenprobe OK");Application.Quit(0);
 }
 // Legt die dichten Netze aller Figuren ab, damit der Editor daraus Fernstufen macht (Modelle/Figurstufen.cs.txt).
 IEnumerator Figurnetze(){
   Bereit();string ordner=Path.Combine(report,"Netze");int zahl=0;
   for(int i=0;i<6;i++){
     ZumTitel();Rahmen(.01f,1440,900);yield return null;zahl+=Figurstufen.Schreiben(ordner);
     var f=i<4?new Fahrt(i==3?1:i,0,2,6088227):new Fahrt(0,0,i-4);if(i==3)f.s.figurenId=Reisegesicht.Id(3);Einschiffen(f);yield return null;f.k.gegner.Clear();f.k.gefahr=0;
     for(int n=0;n<6;n++){f.k.zeit+=1/30f;VorDemSchritt();InsBild(1/30f);Effekte(1/30f);yield return null;}
     zahl+=Figurstufen.Schreiben(ordner);
   }
   Log("Figurnetze OK "+zahl);Application.Quit(0);
 }
}
}
