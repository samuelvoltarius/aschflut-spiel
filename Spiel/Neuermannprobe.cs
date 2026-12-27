using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// --neuermannprobe [--satz ORDNER]: heutiger Nachbar neben dem neuen Mann, der neue mit fünf Körpern der Dorfleute, danach Bildzeit mit 20 Menschen, alt gegen neu.
public partial class Ablauf {
 IEnumerator Neuermannprobe(){
  int wo=Array.IndexOf(args,"--satz");string satz=wo>=0&&wo+1<args.Length?args[wo+1]:Path.GetFullPath(Path.Combine(Application.dataPath,"../../Austausch-menschen/nachbar-neu"));Check(File.Exists(Path.Combine(satz,"stoffe.txt")),"Satz "+satz);
  Bereit();bQA=1600;hQA=1000;er=new Erstellentwurf{schritt=9,weit=9,mann=true,klasse=0};er.g.name="Mirane";ErSichern();ErBeginne();yield return ErWarte();EKlick("weiter");yield return ErWarte();var f=fahrt;Check(ort==Ort.Reise&&!f.probe,"Reise");
  versteckt=true;for(int i=0;i<40;i++){f.k.gegner.Clear();Bildgang(1/30f);if(i%6==5)yield return null;}
  Vector2 mitte=f.p.ort,quer=Vector2.right;float gut=1e9f;
  for(int i=1;i<1600;i++){var q=f.p.ort+Fahrt.Richtung(i*2.39996f)*(.7f*Sqrt(i)+4);for(int r=0;r<8;r++){var d=Fahrt.Richtung(r*PI/4);var v=new Vector2(-d.y,d.x);bool frei=true;float lo=1e9f,hi=-1e9f;
   for(int a=-4;a<=4&&frei;a++)for(int b=-4;b<=7&&frei;b++){var p=q+d*(a*.7f)+v*b;frei=f.BedarfPunktFrei(p,.34f);float h=f.g.Hoehe(p);lo=Min(lo,h);hi=Max(hi,h);}
   float w=(hi-lo)*30+(q-f.p.ort).magnitude;if(frei&&w<gut){gut=w;mitte=q;quer=d;}}if(i%100==99)yield return null;}
  Check(gut<1e9f,"Freier Platz");var vor=new Vector2(-quer.y,quer.x);var dreh=Quaternion.Euler(0,-Fahrt.Winkel(vor)*Rad2Deg,0);
  for(int a=-6;a<=6;a++)for(int b=-6;b<=8;b++)hain?.ArbeitsplatzFreistellen(mitte+quer*(a*.8f)+vor*b,1.1f);
  var hin=f.g.Szene(mitte+vor)-f.g.Szene(mitte);hin.y=0;hin.Normalize();
  var leute=new List<(Gestalt g,Berufstracht t)>();var neu=new List<NeuerMann>();var formen=new List<Dorfmann>();float zeit=0;
  void Dazu(Vector2 p,int beruf){var g=GastImSpiel(3);g.ort.name="Mensch "+leute.Count;var t=Berufstracht.Versuche(g,beruf);Check(t!=null,"Tracht");g.ort.SetPositionAndRotation(f.g.Szene(p),dreh);leute.Add((g,t));neu.Add(null);formen.Add(null);}
  void Schritt(string pose,float dt){zeit+=dt;for(int i=0;i<leute.Count;i++){var (g,t)=leute[i];Gastwetter(g);g.Spiele(pose,zeit+i*.37f,dt>.9f?1:dt);t.Nachpose(false,false);neu[i]?.Tick(zeit+i*.37f,Vector3.Distance(cam.transform.position,g.ort.position+Vector3.up*1.6f));}}
  IEnumerator Lauf(int n,string pose="idle",bool erst=false){for(int i=0;i<n;i++){f.k.gegner.Clear();Bildgang(1/30f);Schritt(pose,erst&&i==0?1:1/30f);if(i%4==3)yield return null;}}
  foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.enabled=false;held.ort.gameObject.SetActive(false);
  void Blick(Vector3 ziel,float weit,float fov,float hoch,float w){cam.fieldOfView=fov;cam.transform.position=ziel+Quaternion.Euler(0,w,0)*hin*weit+Vector3.up*hoch;cam.transform.LookAt(ziel);spiegel.Tick();}
  void Bild(string n,Vector3 ziel,float weit,float fov,float hoch=.1f,float w=0,int stufe=-1){Blick(ziel,weit,fov,hoch,w);for(int i=0;i<neu.Count;i++)if(neu[i]!=null){if(stufe>=0)neu[i].Zeige(stufe);else neu[i].Tick(zeit,Vector3.Distance(cam.transform.position,leute[i].g.ort.position+Vector3.up*1.6f));}versteckt=true;meldung=null;meldungBis=0;f.ausgabe.Clear();Foto(n,bQA,hQA);}
  Vector3 Kopf(int i)=>formen[i]?.Feld!=null?formen[i].Feld.Punkt(leute[i].g.kopf.hof.r.Kopf):leute[i].g.kopf.hof.r.Kopf;
  // 1. Muster: links heute, rechts neu
  Dazu(mitte-quer*.62f,Berufstracht.Nachbar);Dazu(mitte+quer*.62f,Berufstracht.Nachbar);yield return Lauf(12,erst:true);neu[1]=new NeuerMann(satz,leute[1].g.kopf.hof.figur,true);yield return Lauf(16);
  Bild("muster-ganz",f.g.Szene(mitte,.93f),4.6f,28);for(int i=0;i<2;i++)Bild(i==0?"kopf-heute":"kopf-neu",Kopf(i)+Vector3.up*.05f,1.35f,22,.03f,12);
  Bild("neu-halb",Kopf(1)-Vector3.up*.38f,2.2f,28,.1f,-25);Bild("neu-hinten",Kopf(1)-Vector3.up*.6f,3.2f,32,.1f,155);for(int s=1;s<=3;s++)Bild("neu-stufe"+s,f.g.Szene(mitte+quer*.62f,.93f),3.4f,34,.1f,20,s);
  for(int k=0;k<3;k++){yield return Lauf(k==0?22:5,"move");Bild("gehen"+k,f.g.Szene(mitte,.93f),4.6f,28,.1f,35);}yield return Lauf(24);
  foreach(var n in neu)n?.Dispose();foreach(var (g,t) in leute){t.Dispose();g.Zeige(false);}leute.Clear();neu.Clear();formen.Clear();
  // 2. Ein Grundkörper, fünf Personen: Körperform und Größe aus Dorfpersonen, ohne Hut und mit demselben Kopf
  var fuenf=new[]{Dorfpersonen.Von(WirtPerson.Id),Dorfpersonen.Von(Fahrt.BaeckerPerson),Dorfpersonen.Von(Vorortkraft.Id),Dorfpersonen.Von(Dorfpersonen.Nachbar),Dorfpersonen.Von(Dorfpersonen.Bote)};
  for(int i=0;i<5;i++)Dazu(mitte+quer*((i-2)*.95f),Berufstracht.Nachbar);yield return Lauf(10,erst:true);
  for(int i=0;i<5;i++){formen[i]=new Dorfmann(leute[i].g,leute[i].t,fuenf[i]);formen[i].Formen();Check(formen[i].Geformt,"Form "+fuenf[i].name);neu[i]=new NeuerMann(satz,leute[i].g.kopf.hof.figur,false);yield return null;} // höchstens eine neue Gestalt je Bild, wie im Spiel (Formplaetze)
  for(int i=0;i<30;i++){f.k.gegner.Clear();Bildgang(1/30f);}
  yield return Lauf(14);for(int i=1;i<5;i++)Check(Vector3.Distance(Kopf(i),Kopf(i-1))>.7f,"Köpfe stehen getrennt");Bild("fuenf-koerper",f.g.Szene(mitte,.93f),6.6f,30);for(int i=0;i<5;i++)Bild("koerper-kopf"+i,Kopf(i)+Vector3.up*.05f,1.35f,22,.03f,12);
  for(int i=0;i<5;i++){neu[i].Dispose();formen[i].Dispose();leute[i].t.Dispose();leute[i].g.Zeige(false);}leute.Clear();neu.Clear();formen.Clear();
  // 3. Bildzeit: 20 Menschen in vier Reihen, gleiche Ansicht, Bewegung und Zeichnen zusammen, warten bis die Grafikkarte fertig ist
  for(int b=0;b<4;b++)for(int a=0;a<5;a++)Dazu(mitte+quer*((a-2)*.95f+(b%2)*.4f)-vor*(b*1.25f-1.5f),Berufstracht.Nachbar);yield return Lauf(10,erst:true);
  var bild=RenderTexture.GetTemporary(1920,1080,24);var eins=new Texture2D(1,1);
  double rechnen=0;(float mitte,float best) Messe(){rechnen=0;var l=new List<float>();for(int i=0;i<90;i++){var u=Stopwatch.StartNew();Schritt("idle",1/60f);if(i>=10)rechnen+=u.Elapsed.TotalMilliseconds/80;cam.targetTexture=bild;cam.Render();RenderTexture.active=bild;eins.ReadPixels(new Rect(0,0,1,1),0,0);if(i>=10)l.Add((float)u.Elapsed.TotalMilliseconds);}cam.targetTexture=null;RenderTexture.active=null;l.Sort();return (l[l.Count/2],l[0]);}
  Blick(f.g.Szene(mitte,.93f),7.2f,38,.5f,8);Foto("zwanzig-heute",bQA,hQA);
  // Was eine Figur wirklich zeichnet: sichtbare Netze, Dreiecke, Durchgänge der Stoffe.
  string Last(int i){long d=0,schwer=0;int netze=0,stoffe=0;string wer="";foreach(var r in leute[i].g.ort.GetComponentsInChildren<Renderer>(false)){if(!r.enabled)continue;var m=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(!m)continue;long n=0;for(int k=0;k<m.subMeshCount;k++)n+=(long)m.GetIndexCount(k)/3;netze++;stoffe+=r.sharedMaterials.Length;d+=n;if(n>schwer){schwer=n;wer=r.name;}}return $"{netze} Netze, {stoffe} Stoffe, {d} Dreiecke, größtes {wer} {schwer}";}
  void Leute(bool an){foreach(var (g,t) in leute)g.ort.gameObject.SetActive(an);}
  var alt=new List<(float,float)>();var ns=new List<(float,float)>();var ohne=new List<(float,float)>();
  for(int d=0;d<3;d++){
   Blick(f.g.Szene(mitte,.93f),7.2f,38,.5f,8);alt.Add(Messe());Log($"Heutiger Mann: {Last(0)}; hintere Reihe: {Last(19)}; Rechnen für 20: {rechnen:0.0} ms");yield return null;
   for(int i=0;i<20;i++)neu[i]=new NeuerMann(satz,leute[i].g.kopf.hof.figur,true);if(d==0){Schritt("idle",1/60f);Foto("zwanzig-neu",bQA,hQA);Blick(f.g.Szene(mitte,.93f),7.2f,38,.5f,8);}ns.Add(Messe());Log($"Neuer Mann: {Last(0)}; hintere Reihe: {Last(19)}; Rechnen für 20: {rechnen:0.0} ms");yield return null;
   foreach(var n in neu)n.Dispose();for(int i=0;i<20;i++)neu[i]=null;yield return null;
   Leute(false);var weg=new List<(Gestalt,Berufstracht)>(leute);leute.Clear();ohne.Add(Messe());leute.AddRange(weg);Leute(true);yield return null;
  }
  for(int d=0;d<3;d++)Log($"Bildzeit 1920x1080, Durchgang {d+1}: ohne Menschen {ohne[d].Item1:0.0} ms (best {ohne[d].Item2:0.0}), 20 heutige {alt[d].Item1:0.0} ms (best {alt[d].Item2:0.0}), 20 neue {ns[d].Item1:0.0} ms (best {ns[d].Item2:0.0})");
  Log($"Neuer Mann Karten im Spiel {NeuerMann.Kartenspeicher/1048576f:0} MB, Grafikkarte {SystemInfo.graphicsDeviceName}");
  RenderTexture.ReleaseTemporary(bild);Daten.Entferne(eins);Log("Neuermannprobe OK");Application.Quit(0);
 }
}
}
