using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// O180 und O181: Was sperrt, muss man sehen; was man sieht, muss sperren. Gemessen wird am gezeichneten Bild, nicht an Kollisionslisten:
// Eine kleine Kamera ohne Fluchtpunkt schaut quer durch genau den Raum, den ein Körper einnimmt. Jeder Bildpunkt, der nicht Hintergrund ist, ist ein sichtbares Ding.
public sealed class Koerperblick:IDisposable {
 public const int Breit=12,Hoch=32,Spalten=32,Zeilen=16,Plaetze=Spalten*Zeilen;
 public readonly Camera kamera;readonly RenderTexture ziel;readonly Texture2D bild;readonly List<Action<float[]>> warten=new List<Action<float[]>>();readonly float[] reihen=new float[Hoch];readonly ShadowQuality schatten;
 public int Bilder;
 public Koerperblick(int maske){
  var o=new GameObject("Körperblick");kamera=o.AddComponent<Camera>();kamera.enabled=false;kamera.cullingMask=maske;kamera.clearFlags=CameraClearFlags.SolidColor;kamera.backgroundColor=new Color(1,0,1,1);
  kamera.allowHDR=false;kamera.allowMSAA=false;kamera.renderingPath=RenderingPath.Forward;kamera.useOcclusionCulling=false;kamera.fieldOfView=60;
  ziel=new RenderTexture(Spalten*Breit,Zeilen*Hoch,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){antiAliasing=1,filterMode=FilterMode.Point};ziel.Create();bild=new Texture2D(ziel.width,ziel.height,TextureFormat.RGBA32,false,true);
  schatten=QualitySettings.shadows;QualitySettings.shadows=ShadowQuality.Disable;
 }
 // Lage, aus der Pflanzen und Dinge ihre nahe Stufe wählen. Danach zeichnen alle Schnitte dieses Bildes dieselbe Auswahl.
 public void Umschau(Vector3 mitte){kamera.orthographic=false;kamera.ResetProjectionMatrix();kamera.nearClipPlane=.05f;kamera.farClipPlane=60;kamera.transform.SetPositionAndRotation(mitte+Vector3.up*6,Quaternion.Euler(90,0,0));}
 // Bedeckung je Höhenreihe, unterste zuerst.
 public void Schnitt(Vector3 fuss,Vector3 richtung,float breite,float unten,float oben,float weit,Action<float[]> fertig){
  int n=warten.Count;var t=kamera.transform;t.SetPositionAndRotation(fuss+Vector3.up*((unten+oben)*.5f),Quaternion.LookRotation(richtung,Vector3.up));
  kamera.orthographic=true;kamera.orthographicSize=(oben-unten)*.5f;kamera.nearClipPlane=.001f;kamera.farClipPlane=weit;kamera.targetTexture=ziel;
  kamera.pixelRect=new Rect(n%Spalten*Breit,n/Spalten*Hoch,Breit,Hoch);kamera.aspect=breite/(oben-unten);kamera.Render();Bilder++;
  warten.Add(fertig);if(warten.Count==Plaetze)Lesen();
 }
 public void Lesen(){
  if(warten.Count==0)return;var alt=RenderTexture.active;RenderTexture.active=ziel;bild.ReadPixels(new Rect(0,0,ziel.width,ziel.height),0,0,false);RenderTexture.active=alt;var px=bild.GetPixelData<Color32>(0);
  for(int n=0;n<warten.Count;n++){int x0=n%Spalten*Breit,y0=n/Spalten*Hoch;for(int y=0;y<Hoch;y++){int z=0;for(int x=0;x<Breit;x++){var c=px[(y0+y)*ziel.width+x0+x];if(c.r<250||c.g>5||c.b<250)z++;}reihen[y]=z/(float)Breit;}warten[n](reihen);}
  warten.Clear();
 }
 public static float Mittel(float[] r,int von,int bis){float s=0;for(int i=von;i<bis;i++)s+=r[i];return s/Max(1,bis-von);}
 public void Dispose(){QualitySettings.shadows=schatten;kamera.targetTexture=null;UnityEngine.Object.Destroy(kamera.gameObject);ziel.Release();UnityEngine.Object.Destroy(ziel);UnityEngine.Object.Destroy(bild);}
}
public sealed partial class Gebiet {
 // Nur für Proben: jede Regel, die diesen Punkt sperrt.
 internal string Sperrursache(Vector2 p,float r){
  var t="";void Dazu(string x)=>t+=(t==""?"":"+")+x;
  if(karst!=null&&karst.Drin(p))return karst.Frei(p,r)?"":"Höhle";
  if(!StammFrei(p,r))Dazu("Stamm");
  if(Tor(p,r))Dazu("Tor");
  bool feuer=FeuerBegehbar(p,r);
  if(!feuer&&feld.Luft(p)<r+.011f)Dazu("Netz");
  if(!BewegungReicht(p,r,true,r+.135f)&&!InselOffen(p,r))Dazu(inseln!=null&&InselFenster.Contains(p)&&!InselStammFrei(p,r)?"Baum":"Rand");
  if(!SiedlungFrei(p,r))Dazu("Siedlung");
  if(!feuer&&Hindernis(p,r))Dazu("Hindernis");
  return t;
 }
}
public sealed partial class Hain {
 // Nur für Proben: gezeichnete Gewächse und Steine, deren Umriss den Punkt erreicht.
 internal string ProbeNahe(Vector2 q,float r){
  var t="";int n=0;foreach(var feld in felder)foreach(var b in feld.gruppe){if(b.gefaellt||b.frei)continue;float w=r+b.art.breite*b.faktor,dx=b.p.x-q.x,dz=-b.p.z-q.y;if(dx*dx+dz*dz<w*w&&n++<3)t+=" Hain"+b.art.typ+" ("+b.p.x.ToString("F1",CultureInfo.InvariantCulture)+" "+(-b.p.z).ToString("F1",CultureInfo.InvariantCulture)+")";}
  return t;
 }
}
public partial class Ablauf {
 const int FigurEbene=30;
 // Gezeichnete Dinge, deren Hülle den Raum berührt, kleinste zuerst.
 static string DingeAn(List<Renderer> alle,Bounds raum,int zahl=3){
  var l=new List<Renderer>();foreach(var r in alle)if(r&&r.enabled&&!r.forceRenderingOff&&r.gameObject.activeInHierarchy&&r.bounds.Intersects(raum))l.Add(r);
  l.Sort((a,b)=>a.bounds.size.sqrMagnitude.CompareTo(b.bounds.size.sqrMagnitude));var t="";
  for(int i=0;i<Min(zahl,l.Count);i++){var p=l[i].transform.parent;t+=(i>0?" | ":"")+(p&&p.name.StartsWith("Ding ")?p.name+"/":"")+l[i].name+" "+l[i].bounds.size.x.ToString("F1",CultureInfo.InvariantCulture)+"x"+l[i].bounds.size.y.ToString("F1",CultureInfo.InvariantCulture)+"x"+l[i].bounds.size.z.ToString("F1",CultureInfo.InvariantCulture);}
  return t.Replace(';',',');
 }
 // --sperrprobe: Rand der begehbaren Fläche gegen das Gezeichnete, dazu alles Gezeichnete mitten auf begehbarer Fläche.
 IEnumerator Sperrprobe(){
  var c=CultureInfo.InvariantCulture;string Z(float x)=>x.ToString("F2",c);
  Bereit();ton.stumm=true;Weltzeit.Szenenphase=.26f;const float R=.341f;
  var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);
  for(int i=0;i<40;i++){f.p.hueter=1;f.Tick(.05f);}InsBild(.016f,true);DorfAufbauen(f);yield return null;BodenkarteSchreiben(f);
  float umkreis=float.TryParse(Arg("--umkreis",""),NumberStyles.Float,c,out float um)?um:0;bool Nah(Vector2 p)=>umkreis<=0||(p-new Vector2(0,54)).sqrMagnitude<umkreis*umkreis;
  // 1. Von der Spielfigur aus erreichbare Fläche, alle Tore offen.
  const float S=.25f;int nx=(int)(416/S)+1,nz=(int)(416/S)+1;float x0=-208,z0=-240;var zustand=new byte[nx*nz];var schlange=new Queue<int>();
  Vector2 P(int i)=>new Vector2(x0+i%nx*S,z0+i/nx*S);
  bool Frei(int i){if(zustand[i]==0)zustand[i]=(byte)(f.g.Frei(P(i),R,true,true)&&!f.FestGezeichnet(P(i))?1:2);return zustand[i]!=2;}
  int start=RoundToInt((f.p.ort.y-z0)/S)*nx+RoundToInt((f.p.ort.x-x0)/S);schlange.Enqueue(start);zustand[start]=3;var flaeche=new List<int>();int zaehl=0;
  while(schlange.Count>0){int i=schlange.Dequeue();flaeche.Add(i);int x=i%nx,z=i/nx;if(x<1||z<1||x>nx-2||z>nz-2)continue;foreach(int j in new[]{i-1,i+1,i-nx,i+nx})if(zustand[j]!=3&&Frei(j)){zustand[j]=3;schlange.Enqueue(j);}if(++zaehl%20000==0)yield return null;}
  flaeche.RemoveAll(i=>!Nah(P(i)));Log("SPERRE | begehbar "+(flaeche.Count*S*S).ToString("F0",c)+" m²");
  // 2. Randstellen, eine je halbem Meter, mit der Richtung aus dem freien Raum hinaus.
  var kacheln=new Dictionary<long,List<(Vector2 p,Vector2 d,bool rand)>>();void Dazu(Vector2 p,Vector2 d,bool rand){long k=((long)FloorToInt(p.x/8)<<32)^(uint)FloorToInt(p.y/8);if(!kacheln.TryGetValue(k,out var l))kacheln[k]=l=new List<(Vector2,Vector2,bool)>();l.Add((p,d,rand));}
  var belegt=new HashSet<long>();int raender=0,koerper=0;
  foreach(int i in flaeche){int x=i%nx,z=i/nx;if(x<3||z<3||x>nx-4||z>nz-4)continue;var p=P(i);bool am=zustand[i-1]!=3||zustand[i+1]!=3||zustand[i-nx]!=3||zustand[i+nx]!=3;
   if(am&&belegt.Add(((long)FloorToInt(p.x/.5f)<<32)^(uint)FloorToInt(p.y/.5f))){Vector2 d=default;for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++)if(a*a+b*b<=5&&zustand[i+a+b*nx]!=3)d+=new Vector2(a,b).normalized;if(d.sqrMagnitude>.01f){Dazu(p,d.normalized,true);raender++;}}
   bool dorf=(p-new Vector2(0,52)).sqrMagnitude<42*42;if((dorf||(x&1)==0&&(z&1)==0)&&Wasserreise.Tiefe(f.g,p)<.7f){Dazu(p,default,false);koerper++;}}
  Log("SPERRE | Randstellen "+raender+", Körperstellen "+koerper+", Kacheln "+kacheln.Count);
  // 3. Bild gegen Regel. Heldin, Leute und Tiere gehören nicht zur Welt.
  var figuren=new Dictionary<Transform,string>();var karren=new Dictionary<Transform,string>();var werk=new List<Renderer>();KoerperOrdnen(figuren,karren,werk);
  if(held?.ort)held.ort.gameObject.SetActive(false);f.LeuteWeg();var ebenen=new SortedDictionary<int,int>();var alle=new List<Renderer>(FindObjectsByType<Renderer>(FindObjectsSortMode.None));foreach(var r in alle){ebenen.TryGetValue(r.gameObject.layer,out int n);ebenen[r.gameObject.layer]=n+1;}
  foreach(var e in ebenen)Log("SPERRE | Ebene "+e.Key+": "+e.Value+" Bilder");alle=werk;
  var rand1=new StringBuilder("x;z;dx;dz;ursache;unten;mitte;oben;abfall;wasser;ding\n");var innen=new StringBuilder("x;z;deckung;unten;oben;ding\n");int leer=0,drin=0,kn=0;var blick=new Koerperblick(~((1<<28)|(1<<FigurEbene)|(1<<KarrenEbene)|(1<<5)|(1<<2)));Wiese.Ausgeblendet=true;
  foreach(var kachel in kacheln.Values){
   var m=Vector2.zero;foreach(var e in kachel)m+=e.p;m/=kachel.Count;var mitte=f.g.Szene(m);bau.Sicht(mitte,mitte+new Vector3(0,3,-6),false,k=>false,false,3,zeit,null,false,true);
   blick.Umschau(mitte);hain.Sicht(blick.kamera);weltpflanzen?.Sicht(blick.kamera);umwuchs?.Tick(0,blick.kamera);uferleben?.Tick(0,blick.kamera);Dinge.Tick(blick.kamera);
   foreach(var e in kachel){
    var p=e.p;var fuss=f.g.SzeneSpieler(p);
    if(e.rand){
     var d=e.d;string ursache="";for(float w=.1f;w<.8f&&ursache=="";w+=.05f)ursache=f.FestGezeichnet(p+d*w)?"Geraet":f.g.Sperrursache(p+d*w,R);
     float ab=f.g.Hoehe(p+d*.9f)-f.g.Hoehe(p),wasser=Wasserreise.Tiefe(f.g,p+d*.7f);
     blick.Schnitt(fuss,new Vector3(d.x,0,-d.y),.6f,.12f,1.72f,.95f,r=>{float u=Koerperblick.Mittel(r,0,7),mi=Koerperblick.Mittel(r,7,18),o=Koerperblick.Mittel(r,18,32);bool nichts=Max(u,Max(mi,o))<.1f&&ab>-.5f&&wasser<.7f;if(nichts)leer++;
      rand1.Append(Z(p.x)+";"+Z(p.y)+";"+Z(d.x)+";"+Z(d.y)+";"+ursache+";"+Z(u)+";"+Z(mi)+";"+Z(o)+";"+Z(ab)+";"+Z(wasser)+";"+(nichts?"":DingeAn(alle,new Bounds(fuss+new Vector3(d.x*.6f,.9f,-d.y*.6f),new Vector3(.6f,1.4f,.6f))))+"\n");});
    }else{
     float best=0,bu=0,bo=0;int offen=4;foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})blick.Schnitt(fuss-d*.2f,d,.4f,.35f,1.7f,.4f,r=>{float g=Koerperblick.Mittel(r,0,32);if(g>best){best=g;bu=Koerperblick.Mittel(r,0,12);bo=Koerperblick.Mittel(r,12,32);}if(--offen==0&&best>.03f){drin++;innen.Append(Z(p.x)+";"+Z(p.y)+";"+Z(best)+";"+Z(bu)+";"+Z(bo)+";"+DingeAn(alle,new Bounds(fuss+Vector3.up*1.02f,new Vector3(.4f,1.3f,.4f)))+hain.ProbeNahe(p,.2f)+"\n");}});
    }
   }
   blick.Lesen();if(++kn%50==0)Log("SPERRE | Kachel "+kn+" von "+kacheln.Count);yield return null;
  }
  File.WriteAllText(Path.Combine(report,"rand.csv"),rand1.ToString());File.WriteAllText(Path.Combine(report,"innen.csv"),innen.ToString());int schnitte=blick.Bilder;blick.Dispose();Wiese.Ausgeblendet=false;
  Log("SPERRE | Ende, "+raender+" Randstellen, davon "+leer+" ohne sichtbares Hindernis; "+drin+" von "+koerper+" begehbaren Stellen mitten in etwas Sichtbarem; "+schnitte+" Schnitte");Application.Quit(0);
 }
}
}
namespace Aschflut {
public partial class Ablauf {
 // --sperrbilder LISTE: je Zeile name;x;z;dx;dz und danach die Randpunkte x,z x,z ... Zwei Bilder aus Spielersicht, eines davon mit roten Stäben auf der Sperre.
 IEnumerator Sperrbilder(){
  var c=CultureInfo.InvariantCulture;Bereit();ton.stumm=true;Weltzeit.Szenenphase=.26f;var f=new Fahrt(0,0,2);f.k.gegner.Clear();f.k.gefahr=0;f.p.ort=f.MarktPosition(0);Check(f.WirtschaftAktivieren(),"Dorfwirtschaft");f.p.ort=f.g.altar.P;Einschiffen(f);InsBild(.016f,true);
  for(int i=0;i<40;i++){f.p.hueter=1;f.Tick(.05f);}InsBild(.016f,true);FestnetzSofort(f);var rot=new Material(Shader.Find("Unlit/Color")??Shader.Find("Sprites/Default"));rot.color=new Color(1,.08f,.05f);var staebe=new List<GameObject>();int n=0;
  foreach(var zeile in File.ReadAllLines(Arg("--sperrbilder"))){
   var t=zeile.Split(';');if(t.Length<6)continue;float F(string s)=>float.Parse(s,c);var p=new Vector2(F(t[1]),F(t[2]));var d=new Vector2(F(t[3]),F(t[4]));f.p.ort=p;f.p.winkel=Fahrt.Winkel(d);f.k.gegner.Clear();
   for(int i=0;i<6;i++){f.p.hueter=1;f.Tick(.016f);f.p.ort=p;f.p.winkel=Fahrt.Winkel(d);InsBild(.016f,i==0);yield return null;}
   var fuss=f.g.SzeneSpieler(p);var vor=new Vector3(d.x,0,-d.y);var seit=new Vector3(-vor.z,0,vor.x);float fov=cam.fieldOfView;cam.fieldOfView=58;var auge=fuss-vor*3.4f+seit*.7f+Vector3.up*2.0f;if(Physics.SphereCast(fuss+Vector3.up*1.6f,.2f,auge-fuss-Vector3.up*1.6f,out var hit,(auge-fuss-Vector3.up*1.6f).magnitude,1<<27))auge=fuss+Vector3.up*1.6f+(auge-fuss-Vector3.up*1.6f).normalized*Max(.6f,hit.distance-.1f);
   var g=f.g.Hoehe(new Vector2(auge.x,-auge.z))+.4f;if(auge.y<g)auge.y=g;cam.transform.position=auge;cam.transform.LookAt(fuss+vor*2.5f+Vector3.up*.9f);yield return null;Foto(t[0]+"_a.jpg",960,600);
   foreach(var s in t[5].Split(' ')){var xy=s.Split(',');if(xy.Length<2)continue;var o=GameObject.CreatePrimitive(PrimitiveType.Cube);Daten.Entferne(o.GetComponent<Collider>());o.GetComponent<Renderer>().sharedMaterial=rot;o.transform.position=f.g.Szene(new Vector2(F(xy[0]),F(xy[1])))+Vector3.up*.6f;o.transform.localScale=new Vector3(.05f,1.2f,.05f);staebe.Add(o);}
   Foto(t[0]+"_b.jpg",960,600);foreach(var o in staebe)DestroyImmediate(o);staebe.Clear();cam.fieldOfView=fov;
   // Was steht hier wirklich, auch wenn es gerade nicht gezeichnet wird?
   var raum=new Bounds(fuss+vor*.55f+Vector3.up*.9f,new Vector3(.7f,1.5f,.7f));var an=new List<string>();foreach(var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(r.bounds.Intersects(raum)&&r.bounds.size.x<12)an.Add(r.name+(r.enabled&&!r.forceRenderingOff&&r.gameObject.activeInHierarchy?"":" (AUS)")+" E"+r.gameObject.layer+" "+r.bounds.size.ToString("F1"));
   Log("SPERRBILD | "+t[0]+" | "+f.g.Sperrursache(p+d*.35f,.341f)+" | "+string.Join(", ",an.GetRange(0,Min(8,an.Count)))+hain.ProbeNahe(p+d*.5f,.4f));n++;
  }
  Log("SPERRBILD | Ende, "+n);Application.Quit(0);
 }
}
}
