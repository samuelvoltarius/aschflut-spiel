using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Klassenkleidung am neuen Mann, Szene "kleid" der Menschenprobe:
//   --menschenprobe --wer nachbar --neukoerper ORDNER --kleid wildhueter [--kleidquelle ORDNER] --szenen kleid [--speer ORDNER | --stab ORDNER | --hammer ORDNER --glocke ORDNER]
// Bilder: Stand von vier Seiten und nah, Lauf von vier Seiten, Schläge, die vier Stufen. Dazu Passung und Bildzeit gegen die eigene Kleidung des Körpers.
public partial class Ablauf {
 Klassenkleid KleidAnziehen(Neukoerper neu,Gestalt g){
  string klasse=Arg("--kleid","");if(klasse=="")return null;var uhr=System.Diagnostics.Stopwatch.StartNew();
  var k=new Klassenkleid(klasse,g.ort,neu.bindung,Arg("--kleidquelle",""));uhr.Stop();neu.Kleid(false);
  Log("Kleidprobe | "+klasse+" | "+k.Bericht()+", Anziehen "+uhr.ElapsedMilliseconds+" ms");
  float ab=k.Passung();Log("Kleidprobe | "+(ab<.002f&&k.Fehlt==""?"ok":"ABWEICHUNG")+" | "+klasse+" passt auf die Gelenke des Körpers | größter Abstand "+(ab*1000).ToString("F2",CultureInfo.InvariantCulture)+" mm");
  return k;
 }
 IEnumerator Kleidszene(Klassenkleid kleid,Neukoerper neu,Gestalt g,Vector3 fuss,Vector3 zur,Vector2 quer,Vector2 mitte,float kurs,float hoch,float m,Action<float,string> person,Action<Vector2,float> stelle){
  var de=CultureInfo.InvariantCulture;string klasse=Arg("--kleid",""),art="idle";const float takt=1/60f;var seiten=new[]{("vorn",20f),("rechts",100f),("hinten",200f),("links",-80f)};
  void Auf(Vector3 ziel,float seite,float weite,float hub,float winkel){cam.fieldOfView=winkel;cam.nearClipPlane=.05f;cam.transform.position=ziel+Quaternion.Euler(0,seite,0)*zur*weite+Vector3.up*hub;cam.transform.LookAt(ziel);}
  // Die Person dreht sich, die Kamera bleibt an der freien Seite: So verdeckt nichts und das Licht ist überall gleich.
  IEnumerator Bild(string name,Vector3 ziel,float seite,float weite,float hub,float winkel,int breit=900,int hochpx=1200){
   Auf(ziel,20,weite,hub,winkel);stelle(mitte,kurs+(seite-20)*Deg2Rad);person(.0001f,art);kleid.Tick(cam,0);yield return null;Auf(ziel,20,weite,hub,winkel);Foto("Kleid-"+klasse+"-"+name,breit,hochpx);}
  IEnumerator Lauf(string verb,int n){art=verb;for(int i=0;i<n;i++){person(takt,verb);if(i%6==5)yield return null;}}
  var rumpf=fuss+Vector3.up*hoch*.54f;yield return Lauf("idle",90);
  foreach(var (s,w) in seiten)yield return Bild("stand-"+s,rumpf,w,5.4f*m,.15f*m,24);
  yield return Bild("nah-vorn",fuss+Vector3.up*hoch*.80f,15,2.2f*m,.05f*m,24);yield return Bild("nah-huefte",fuss+Vector3.up*hoch*.55f,-25,2.2f*m,.05f*m,24);yield return Bild("nah-hinten",fuss+Vector3.up*hoch*.78f,195,2.2f*m,.05f*m,24);yield return Bild("nah-stiefel",fuss+Vector3.up*hoch*.18f,30,2.0f*m,.35f*m,24);
  // Lauf auf der Stelle; vier Augenblicke des Schritts, jeder von vorn und einer Seite, dazu hinten.
  yield return Lauf("run",90);
  for(int k=0;k<4;k++){foreach(var (s,w) in seiten)if(k==0||s==(k%2==1?"rechts":"links")||s=="vorn")yield return Bild("lauf"+k+"-"+s,rumpf,w,5.8f*m,.15f*m,24);yield return Lauf("run",9);}
  yield return Lauf("move",60);foreach(var (s,w) in seiten)yield return Bild("gang-"+s,rumpf,w,5.6f*m,.15f*m,24);
  yield return Lauf("idle",60);
  // Bronze: Ton und Werte gegeneinander, zum Abgleich mit dem Bild aus Blender
  if(klasse=="glockenhueter"&&Flag("--bronze")){
   int nr=0;foreach(var (ton,werte) in new[]{(Vector4.one,new Vector4(0,1,1,1)),(Klassenkleid.Bronze,Klassenkleid.Bronzewerte),(new Vector4(.62f,.44f,.26f,1),new Vector4(.06f,.8f,.12f,1.8f))}){
    kleid.Metall(ton,werte);yield return Bild("bronze"+nr+"-nah",fuss+Vector3.up*hoch*.80f,15,2.2f*m,.05f*m,24);yield return Bild("bronze"+nr+++"-ganz",rumpf,20,5.4f*m,.15f*m,24);}
   kleid.Metall(Klassenkleid.Bronze,Klassenkleid.Bronzewerte);
  }
  // Die Scheide im echten Lauf: anlaufen, laufen, stehen bleiben, drehen. Gemessen werden Ausschlag und Abstand zum Rock.
  if(kleid.Pendelt){
   float aus=0,eng=9;var ort=mitte;float dreh=kurs;var weg=new Vector2(Cos(kurs),Sin(kurs));
   for(int i=0;i<200;i++){
    if(i<36)ort+=weg*(4.2f*takt);if(i>=130&&i<160)dreh+=PI/30;stelle(ort,dreh);art=i<36?"run":"idle";person(takt,art);
    if(i>2){aus=Max(aus,kleid.Ausschlag);eng=Min(eng,kleid.Rockabstand);}
    if(i==6||i==18||i==30||i==38||i==46||i==70||i==145||i==165){
     var p=neu.bindung["pelvis"].knochen.position;foreach(var (n,w) in new[]{("a",20f),("b",110f)}){Auf(p+Vector3.down*.1f*m,w,4.6f*m,.15f*m,24);Foto("Kleid-"+klasse+"-schwung"+i.ToString("D3")+n,900,1200);}yield return null;}
   }
   Log("Kleidprobe | "+(aus>3&&aus<=28.5f&&eng>.006f?"ok":"ABWEICHUNG")+" | Scheide schwingt und bleibt vor dem Rock | größter Ausschlag "+aus.ToString("F1",de)+" Grad, kleinster Abstand der Mitte zum Rock "+(eng*1000).ToString("F0",de)+" mm");
   stelle(mitte,kurs);yield return Lauf("idle",30);
  }
  // Schlag mit der eigenen Waffe
  string waffe=Arg("--speer","")!=""?"speer":Arg("--stab","")!=""?"stab":"hammer"; // ohne eigene Waffe im Aufruf: die weiten Schläge des Hammers mit leeren Händen
  if(waffe=="hammer"){
   var h=new Hammermuster(g.kopf.hof.r,Arg("--hammer",""),Arg("--glocke",""));
   for(int k=0;k<5;k++){float bis=Hammermuster.Bild(k,1);for(float t=Max(0,bis-.5f);t<=bis;t+=takt){h.Tick(t);person(takt,"idle");}yield return null;foreach(int s in new[]{k%4,(k+1)%4}){art="idle";yield return Bild("schlag"+k+"-"+seiten[s].Item1,rumpf,seiten[s].Item2,6.4f*m,.15f*m,24);}}
   h.Dispose();
  }else if(waffe!=""){
   var h=new Stangenmuster(g.kopf.hof.r,Arg("--"+waffe,""),waffe=="speer");
   for(int k=0;k<(waffe=="speer"?5:8);k++){float bis=h.Bild(k,1);for(float t=Max(0,bis-.5f);t<=bis;t+=takt){h.Tick(t);person(takt,"idle");}yield return null;foreach(int s in new[]{k%4,(k+1)%4}){art="idle";yield return Bild("schlag"+k+"-"+seiten[s].Item1,rumpf,seiten[s].Item2,6.4f*m,.15f*m,24);}}
   h.Dispose();
  }
  yield return Lauf("idle",60);
  // Umschaltung: richtige Stufe am richtigen Abstand, und jede Stufe aus der Nähe zum Vergleich
  bool gut=true;string folge="";cam.fieldOfView=48;foreach(var (d,soll) in new[]{(2f,0),(3.9f,0),(4.2f,1),(11.8f,1),(12.3f,2),(29.5f,2),(30.6f,3),(28f,3),(27f,2),(11.5f,2),(10.9f,1),(3.8f,1),(3.6f,0)}){
   var becken=neu.bindung["pelvis"].knochen.position;cam.transform.position=becken+zur*d;kleid.Tick(cam,0);folge+=d.ToString("F1",de)+":"+kleid.Stufe+" ";gut&=kleid.Stufe==soll;}
  Log("Kleidprobe | "+(gut?"ok":"ABWEICHUNG")+" | "+klasse+" schaltet die Stufen bei 4, 12 und 30 m und springt an der Grenze nicht | "+folge);
  for(int s=0;s<4;s++){kleid.Zwang=s;yield return Bild("stufe"+s,rumpf,20,5.4f*m,.15f*m,24,600,900);}
  // Der Wechsel selbst, so wie er im Spiel zu sehen ist: beide Stufen am Umschaltpunkt, Bildwinkel 48, Ausschnitt
  for(int s=0;s<1;s++)for(int k=0;k<2;k++){kleid.Zwang=s+k;yield return Bild("wechsel"+s+(k==0?"-vorher":"-nachher"),rumpf,20,Klassenkleid.Grenzen[s],.15f*m,48,1440,1440);}kleid.Zwang=-1;
  // Bildzeit: dieselbe Ansicht, reihum mit der Kleidung des Körpers und mit jeder Stufe. Der Median trifft fremde Last nicht nur auf einer Seite.
  var ziel=new RenderTexture(1920,1080,24);var eins=new Texture2D(1,1,TextureFormat.RGB24,false);string[] reihe={"eigene Kleidung","Stufe 0","Stufe 1","Stufe 2","Stufe 3","ohne Person"};
  foreach(float weit in new[]{2.5f,8f}){
   var zeiten=new List<double>[6];var pose=new List<double>[6];for(int i=0;i<6;i++){zeiten[i]=new List<double>();pose[i]=new List<double>();}var uhr=new System.Diagnostics.Stopwatch();
   for(int i=0;i<720;i++){
    int a=i/8%6;if(i%8==0){neu.Kleid(a==0);kleid.Zeige(a>0&&a<5);kleid.Zwang=a>0&&a<5?a-1:-1;g.Zeige(a<5);}
    Auf(rumpf,20,weit*m,.15f*m,48);uhr.Restart();if(a<5)person(takt,"run");double tp=uhr.Elapsed.TotalMilliseconds;cam.targetTexture=ziel;cam.Render();RenderTexture.active=ziel;eins.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;cam.targetTexture=null;uhr.Stop();
    if(i>=48&&i%8>2){zeiten[a].Add(uhr.Elapsed.TotalMilliseconds);pose[a].Add(tp);}if(i%8==7)yield return null;
   }
   string z="";for(int a=0;a<6;a++){zeiten[a].Sort();pose[a].Sort();z+=" | "+reihe[a]+" "+zeiten[a][zeiten[a].Count/2].ToString("F2",de)+" ms, davon Haltung "+pose[a][pose[a].Count/2].ToString("F2",de);}
   Log("Kleidprobe | Bildzeit "+klasse+" Full HD aus "+weit.ToString("F1",de)+" m"+z);
  }
  neu.Kleid(false);kleid.Zeige(true);kleid.Zwang=-1;g.Zeige(true);Destroy(ziel);Destroy(eins);stelle(mitte,kurs);yield return Lauf("idle",10);
  Log("Kleidprobe | "+klasse+" | fertig");
 }
}
}
