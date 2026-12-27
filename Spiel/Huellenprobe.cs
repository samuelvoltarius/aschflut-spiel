using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Kennen die Netze aus Buehne/Dinge.cs ihre Hülle (O165)?  --huellenprobe [--takte 240]
// 1. zählt Netze mit einer Hülle nahe 0, 2. misst ein Haus am Bildrand, dessen Ursprung knapp aus dem Bild ist, 3. Bildzeit am Markt und mit zwölf Häusern.
// Bei 2 und 3 wechselt die Hülle im selben Lauf zwischen "wie geladen" und 0, damit fremde Last beide Seiten gleich trifft.
public partial class Ablauf {
 IEnumerator Huellenprobe(){
  Bereit();ZumTitel();Rahmen(.01f,1440,900);yield return null;var de=CultureInfo.InvariantCulture;int fehler=0,takte=int.TryParse(Arg("--takte","240"),out int zahl)?Clamp(zahl,16,2000):240;Dinge.sofort=true;
  void Fall(bool gut,string was,string wert){if(!gut)fehler++;Log("HUELLE | "+(gut?"ok":"ABWEICHUNG")+" | "+was+" | "+wert);}
  // ---- 1. Alle Dinge einmal aufstellen und zählen
  var ids=new List<string>{"glockenhueter-halter","spielmann-halter","kornsack","rubintrank","schmiedegold","schwert-krieger","siegelring-glut-legendaer","siegelring-glut-magisch","wohnhaus"};
  foreach(var x in new[]{"glockenhueter-glocke-","glockenhueter-hammer-","spielmann-klinge-","spielmann-laute-"})for(int i=1;i<4;i++)ids.Add(x+i);for(int i=1;i<6;i++)ids.Add("hafenhaus-"+i);
  foreach(var x in ids.ToArray())if(Dinge.Da(x+Dinge.Mann))ids.Add(x+Dinge.Mann);
  int netze=0,leer=0,dinge=0;var ort=new GameObject("Hüllenprobe").transform;ort.position=new Vector3(0,-500,0);
  foreach(var id in ids){
   var d=Dinge.Setze(id,ort);if(!d){Fall(false,id+" fehlt","");continue;}int n=0,l=0;float gross=0;
   foreach(var m in d.GetComponentsInChildren<MeshFilter>(true)){n++;float g=m.sharedMesh.bounds.size.magnitude;gross=Max(gross,g);if(g<.001f)l++;}
   netze+=n;leer+=l;if(l>0)dinge++;Log("HUELLE | "+id+" | Netze "+n+", ohne Hülle "+l+", größte "+gross.ToString("F2",de)+" m, Modellkopf "+d.Mass.size.magnitude.ToString("F2",de)+" m");Destroy(d.gameObject);
  }
  Fall(leer==0,"Netze ohne Hülle",leer+" von "+netze+", in "+dinge+" von "+ids.Count+" Dingen");yield return null;
  // ---- Gelände wie in der Dingprobe: ebenster freier Platz am zweiten Markt
  var f=new Fahrt(0,0,2,6088227);f.s.modus=0;f.s.stil=2;Einschiffen(f);versteckt=true;yield return null;
  f.k.gegner.Clear();f.k.gefahr=0;f.s.uebersicht=false;WetterZuruecksetzen();wetterModus=1;for(int i=0;i<=26;i++){f.k.zeit=604+i;VorDemSchritt();}
  var mitte=f.MarktPosition(1);Vector2 platz=mitte;float best=1e9f;
  for(int r=8;r<60;r+=4)for(int w=0;w<24;w++){
   var q=mitte+new Vector2(Cos(w*PI/12),Sin(w*PI/12))*r;float lo=1e9f,hi=-1e9f;bool frei=true;
   for(int ix=-3;ix<=3;ix++)for(int iz=-5;iz<=2;iz++){var o=q+new Vector2(ix,-iz)*1.6f;float hoch=f.g.Hoehe(o);lo=Min(lo,hoch);hi=Max(hi,hoch);if((f.g.Nahe(o,.35f,true,o)-o).sqrMagnitude>.04f)frei=false;}
   float note=(hi-lo)*8+r*.03f+(frei?0:40);if(note<best){best=note;platz=q;}
  }
  f.p.ort=platz+new Vector2(0,7);f.Stopp();f.k.anker=f.g.Bezirk(f.p.ort);f.p.winkel=PI;StartKamera();
  IEnumerator Ruhe(int n){for(int i=0;i<n;i++){f.k.zeit=630+i/30f;VorDemSchritt();InsBild(1/30f,i==0);Effekte(1/30f);yield return null;}}
  yield return Ruhe(12);var haus=NetzGebaeude(0,platz,0,0,bau.ort,true);yield return Ruhe(4);var fuss=haus.transform.position;
  var ziel=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=2};var bild=new Texture2D(1440,900,TextureFormat.RGB24,false);var punkt=new Texture2D(1,1,TextureFormat.RGB24,false);
  Dictionary<Mesh,Bounds> echt=null;
  void Merken(){echt=Resources.FindObjectsOfTypeAll<Mesh>().Where(m=>m.name.StartsWith("Ding ")).ToDictionary(m=>m,m=>m.bounds);}
  void Huelle(bool an){foreach(var x in echt)if(x.Key)x.Key.bounds=an?x.Value:default;}
  void Blick(Vector3 von,Vector3 nach,float fov){cam.transform.position=von;cam.transform.LookAt(nach);cam.fieldOfView=fov;Effekte(.0001f);Dinge.Tick(cam);u.Anfang(1440,900,true);}
  Color32[] Bild(){var alt=cam.targetTexture;var aktiv=RenderTexture.active;cam.targetTexture=ziel;cam.Render();RenderTexture.active=ziel;bild.ReadPixels(new Rect(0,0,1440,900),0,0);cam.targetTexture=alt;RenderTexture.active=aktiv;return bild.GetPixels32();}
  // Anteil der Bildpunkte, die das Ding selbst füllt: mit und ohne seine Netze.
  float Anteil(Ding d){var a=Bild();foreach(var r in d.bilder)r.forceRenderingOff=true;var b=Bild();foreach(var r in d.bilder)r.forceRenderingOff=false;int n=0;for(int i=0;i<a.Length;i++)if(Abs(a[i].r-b[i].r)+Abs(a[i].g-b[i].g)+Abs(a[i].b-b[i].b)>18)n++;return n*100f/a.Length;}
  // ---- 2. Haus am Bildrand: Der Blick dreht sich vom Haus weg, bis der Ursprung aus dem Bild ist
  var ding=haus.GetComponentInChildren<Ding>();Fall(ding,"das Haus ist ein Ding","");
  if(ding){
   Merken();var von=fuss+new Vector3(-.62f,0,-1).normalized*9+Vector3.up*2.2f;von.y=Max(von.y,f.g.Hoehe(new Vector2(von.x,-von.z))+1.6f);
   var hin=ding.transform.position+Vector3.up*1.6f-von;float halb=Atan(Tan(25*Deg2Rad)*1.6f)*Rad2Deg;
   float ganz=0; // Bildanteil mit dem Haus in der Mitte; am Rand muss davon mehr als die Hälfte bleiben. Ohne Hülle waren es 20 % (S155), mit Hülle 92 % (S156).
   foreach(var (name,grad) in new[]{("mitte",0f),("innen",halb-3),("aussen",halb+2)}){
    Blick(von,von+Quaternion.Euler(0,grad,0)*hin,50);Huelle(true);yield return null;float mit=Anteil(ding);Foto("Haus-"+name+"-geladen",1440,900);
    Huelle(false);yield return null;float ohne=Anteil(ding);Foto("Haus-"+name+"-null",1440,900);Huelle(true);
    string wert="Haus füllt "+mit.ToString("F1",de)+" % des Bilds mit der Hülle wie geladen, "+ohne.ToString("F1",de)+" % mit Hülle 0";
    if(name=="mitte")ganz=mit;Fall(mit>Max(5,ganz*.6f),"Haus bleibt im Bild ("+name+")",wert);
   }
  }
  // ---- Alle anderen Netze der Welt, wie sie gerade gezeichnet werden: Darsteller mit Ecken, aber ohne Hülle
  void Andere(string wo){
   int n=0;var schlecht=new SortedDictionary<string,int>();
   foreach(var r in Resources.FindObjectsOfTypeAll<Renderer>()){
    if(!r.gameObject.scene.IsValid())continue;var haut=r as SkinnedMeshRenderer;var m=haut?haut.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(!m||m.vertexCount<3||m.name.StartsWith("Ding "))continue;n++;
    if((haut?haut.localBounds:m.bounds).size.magnitude>.001f)continue;string k=(r.enabled&&r.gameObject.activeInHierarchy?"":"(aus) ")+(r.transform.parent?r.transform.parent.name+"/":"")+r.name+" · "+m.name+" · "+m.vertexCount+" Ecken";schlecht.TryGetValue(k,out int z);schlecht[k]=z+1;}
   Log("HUELLE | andere Netze ohne Hülle ("+wo+") | "+schlecht.Values.Sum()+" von "+n+" Darstellern");foreach(var x in schlecht.Take(60))Log("HUELLE |   "+x.Value+"x "+x.Key);
  }
  Andere("Markt");
  // ---- 3. Bildzeit, blockweise abwechselnd
  IEnumerator Zeit(string name){
   Merken();Huelle(true);hain?.Sicht(cam);var t=new[]{new List<double>(),new List<double>()};var uhr=new System.Diagnostics.Stopwatch();
   for(int i=0;i<takte*2;i++){int a=i/12%2;if(i%12==0){Huelle(a==0);yield return null;}var alt=cam.targetTexture;var aktiv=RenderTexture.active;cam.targetTexture=ziel;uhr.Restart();cam.Render();RenderTexture.active=ziel;punkt.ReadPixels(new Rect(0,0,1,1),0,0);uhr.Stop();cam.targetTexture=alt;RenderTexture.active=aktiv;if(i%12>2)t[a].Add(uhr.Elapsed.TotalMilliseconds);}
   Huelle(true);t[0].Sort();t[1].Sort();string M(List<double> l)=>l[l.Count/4].ToString("F2",de)+" / "+l[l.Count/2].ToString("F2",de);
   Foto("Zeit-"+name,1440,900);Log("HUELLE | Bildzeit "+name+" | unteres Viertel / Mitte in ms: Hülle wie geladen "+M(t[0])+", Hülle 0 "+M(t[1])+", je "+t[0].Count+" Bilder, Netze "+echt.Count);
  }
  var markt=new Vector3(mitte.x,f.g.Hoehe(mitte),-mitte.y);
  for(int k=0;k<4;k++){var weg=Quaternion.Euler(0,k*90+30,0)*Vector3.forward;var von=markt-weg*9;von.y=f.g.Hoehe(new Vector2(von.x,-von.z))+2.2f;Blick(von,markt+Vector3.up*1.4f,54);yield return Zeit("Markt-"+k);}
  var dorf=new List<GameObject>();for(int i=0;i<12;i++)dorf.Add(NetzGebaeude(0,platz+new Vector2(-14+(i%4)*9,-12-(i/4)*11),i*90%360,0,bau.ort,true));yield return Ruhe(2);
  Blick(fuss+new Vector3(-9,6,-11),fuss+new Vector3(2,1,12),54);yield return Zeit("Dorf-12");Blick(fuss+new Vector3(2,2.2f,9),fuss+new Vector3(4,1.6f,30),54);yield return Zeit("Dorf-mitten-drin");
  Dinge.sofort=false;Log("HUELLE | Ergebnis | Abweichungen "+fehler);Application.Quit(fehler==0?0:2);
 }
}
}
