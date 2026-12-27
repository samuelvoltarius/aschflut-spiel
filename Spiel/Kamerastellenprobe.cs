using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// O188: --kamerastellenprobe. Stellt die Spielfigur im Dorf an enge Stellen, dreht den Blick rundum und misst, wie nah die Kamera
// kommt und was vor der Linse hängt. Dazu ein Raster über das ganze Dorf; Bilder nur von den beiden gemeldeten Stellen und den engsten.
public partial class Ablauf {
 IEnumerator Kamerastellenprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;
  var f=new Fahrt(int.Parse(Arg("--person","0")),0,2);f.k.gegner.Clear();Einschiffen(f);versteckt=true;InsBild(.016f,true);yield return null;
  void Hin(Vector2 q,float yaw){f.p.ort=q;f.p.winkel=yaw+PI;StartKamera();spielWinkel=yaw;kamerastufe=Vector2.zero;InsBild(.016f,true);InsBild(.016f,true);}
  string Davor(){
   var c=cam.transform.position;string t="";var b=new Bounds(c,Vector3.one*.25f);
   foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(r.enabled&&!r.forceRenderingOff&&r.gameObject.activeInHierarchy&&r.bounds.Intersects(b)&&r.bounds.size.magnitude<12)t+=" "+(r.transform.IsChildOf(held.ort)?"HELD/":"")+r.name;
   return t;
  }
  var stellen=new[]{new Vector2(1.19f,48.70f),new Vector2(8.43f,59.75f)};int nah=0,zahl=0;
  for(int s=0;s<stellen.Length;s++)for(int i=0;i<16;i++){
   Hin(stellen[s],i*PI/8);float weit=(cam.transform.position-spielMitte).magnitude;
   Log("KAMERA | Stelle "+(s+1)+" Blick "+i*22.5f+" | Abstand "+weit.ToString("F2")+" m | verborgen "+NahVerborgen+" | davor"+Davor());Effekte(.016f);Rahmen(0,1440,900);Foto("stelle"+(s+1)+"-"+(i*45/2),1440,900);yield return null;}
  Hin(new Vector2(2.04f,49.55f),PI*.75f);Log("KAMERA | im Banner | davor"+Davor());Effekte(.016f);Rahmen(0,1440,900);Foto("banner",1440,900);yield return null;
  // Raster über das Dorf: Anteil der Blickrichtungen, bei denen die Kamera an der Figur klebt.
  var enge=new List<(float,Vector2,float)>();
  for(float x=-12;x<=18;x+=1.5f){for(float y=44;y<=64;y+=1.5f){var q=new Vector2(x,y);if(!f.g.Frei(q,.35f,true))continue;for(int i=0;i<8;i++){f.p.ort=q;StartKamera();spielWinkel=i*PI/4;kamerastufe=Vector2.zero;spielMitte=Vector3.zero;Jagdblick(0,true);float w=(cam.transform.position-spielMitte).magnitude;zahl++;if(w<NahWeite*groesse)nah++;enge.Add((w,q,i*PI/4));}}yield return null;}
  enge.Sort((a,b)=>a.Item1.CompareTo(b.Item1));float summe=0;foreach(var e in enge)summe+=e.Item1;
  Log("KAMERA | Raster "+zahl+" Blicke | im Mittel "+(summe/Max(1,zahl)).ToString("F2")+" m | näher als "+(NahWeite*groesse).ToString("F2")+" m: "+nah+" | enge Stellen "+string.Join(" ",enge.GetRange(0,Min(8,enge.Count)).ConvertAll(e=>e.Item2+"/"+(e.Item3*Rad2Deg).ToString("F0")+"="+e.Item1.ToString("F2"))));
  for(int n=0;n<4&&n*40<enge.Count;n++){var e=enge[n*40];Hin(e.Item2,e.Item3);Log("KAMERA | eng"+n+" "+e.Item2+" | verborgen "+NahVerborgen+" | davor"+Davor());Effekte(.016f);Rahmen(0,1440,900);Foto("eng"+n,1440,900);yield return null;}
  Log("KAMERA OK");Application.Quit(0);
 }
}
}
