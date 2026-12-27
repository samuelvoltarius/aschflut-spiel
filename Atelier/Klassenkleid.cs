using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Kleidung und Halter der neuen Klassen am neuen Mannskörper: Gewand, Stiefel, Armschienen, Halter (O120).
// Hängt an denselben Knochen und Bindelagen wie Kopf und Hände, sitzt also bei jeder Größe gleich. Nur der Rock rechnet je Bild (Rockfall).
// Alle Teile eines Dings mit festen Gewichten sind je Stufe ein Netz, der Rock ein zweites. Den Schatten wirft ein eigenes grobes Netz.
// Das Gewand ersetzt Hemd, Hose, Stiefel, Kragen, Gürtel und Hut; darunter liegt kein Körper.
public sealed class Klassenkleid:IDisposable {
 public struct Bindung {public Transform knochen;public Matrix4x4 bind;}
 // Das Netz des neuen Mannes liegt in Blenders Achsen und Hundertsteln (Höhe z, vorn -y), der Zuschnitt in Metern (Höhe y, vorn z).
 public static readonly Matrix4x4 Entwurf=new Matrix4x4(new Vector4(.01f,0,0,0),new Vector4(0,0,.01f,0),new Vector4(0,-.01f,0,0),new Vector4(0,0,0,1));
 // Anschluss für jeden Einbau des neuen Mannes: Knochen und Bindelagen aus seinen Netzen sammeln, dann new Klassenkleid(klasse, figur, Bindungen(netze)).
 // Wer es trägt, blendet Hemd, Hose, Stiefel, Kragen, Gürtel und Hut des Körpers aus und ruft nach jeder Haltung Tick.
 public static Dictionary<string,Bindung> Bindungen(IEnumerable<SkinnedMeshRenderer> netze){
  var d=new Dictionary<string,Bindung>();foreach(var r in netze){var k=r.bones;var b=r.sharedMesh.bindposes;for(int i=0;i<k.Length&&i<b.Length;i++)if(k[i]&&!d.ContainsKey(k[i].name))d.Add(k[i].name,new Bindung{knochen=k[i],bind=b[i]*Entwurf});}return d;
 }
 static readonly string[] Dingarten={"gewand","stiefel","armreif","halter"};
 // Umschaltung in Metern bei 48 Grad Bildwinkel; engere Bildwinkel zählen wie näheres Herangehen.
 public static readonly float[] Grenzen={4,12,30};
 public const int NurSchatten=2;          // ab dieser Stufe hängt der Rock an den Schenkeln statt am Rockfall
 sealed class Netz {public Mesh netz;public string[] knochen;public bool rock;}
 sealed class Schnitt {
  public string id;public readonly List<Netz>[] stufen={new List<Netz>(),new List<Netz>(),new List<Netz>(),new List<Netz>()};public readonly List<Netz> schattenNah=new List<Netz>(),schattenFern=new List<Netz>();
  public Klassenruestung.Fuehrung fall;public Klassenruestung.Griff[] griffe;public Material stoff;public readonly Texture2D[] bild=new Texture2D[3];public bool eigen,pendelt;public int nutzer;
  public readonly int[] dreiecke=new int[5];
 }
 static readonly Dictionary<string,Schnitt> schnitte=new Dictionary<string,Schnitt>();
 readonly List<Schnitt> meine=new List<Schnitt>();readonly GameObject wurzel;readonly Transform figur;readonly Dictionary<string,Bindung> gelenke;readonly Dictionary<string,Vector3> ruhe=new Dictionary<string,Vector3>();
 readonly List<Renderer>[] stufen={new List<Renderer>(),new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};readonly List<Renderer> nah=new List<Renderer>(),fern=new List<Renderer>();
 readonly Klassenruestung.Rockfall rock;readonly Pendel pendel;readonly Func<string,Klassenruestung.Gelenk> hole;readonly Dictionary<Mesh,Mesh> kopien=new Dictionary<Mesh,Mesh>();
 public int Stufe{get;private set;}=-1;public int Zwang=-1;public float Abweichung{get;private set;}public string Fehlt="";
 // quelle: leer = Resources/Dinge/mann-neu, sonst ein Ordner mit denselben Unterordnern (Prüfung ohne Unity-Bau).
 public Klassenkleid(string klasse,Transform figur,Dictionary<string,Bindung> gelenke,string quelle="",bool mitHalter=true){
  this.figur=figur;this.gelenke=gelenke;wurzel=new GameObject("Klassenkleid "+klasse){layer=figur.gameObject.layer};wurzel.transform.SetParent(figur,false);
  foreach(var g in gelenke)ruhe[g.Key]=g.Value.bind.inverse.GetColumn(3);
  // Der Maßstab der Person steckt in den Knochen; der Rockfall rechnet in Metern des Entwurfs.
  var becken=gelenke["pelvis"];var gross=(figur.worldToLocalMatrix*becken.knochen.localToWorldMatrix*becken.bind).lossyScale;wurzel.transform.localScale=gross;
  hole=Gelenk;Klassenruestung.Fuehrung fall=null;
  foreach(string art in Dingarten){
   if(art=="halter"&&!mitHalter)continue;var s=Hole(klasse+"-"+art,quelle);if(s==null){Fehlt+=klasse+"-"+art+" ";continue;}
   s.nutzer++;meine.Add(s);fall??=s.fall;
  }
  if(fall!=null)rock=new Klassenruestung.Rockfall(fall,wurzel.transform);
  foreach(var s in meine)if(s.pendelt)pendel=new Pendel(s.griffe,wurzel.transform,ruhe["pelvis"],rock?.knoten);
  foreach(var s in meine){
   for(int j=0;j<4;j++)foreach(var n in s.stufen[j])stufen[j].Add(Haenge(n,s.stoff,j==3?ShadowCastingMode.On:ShadowCastingMode.Off));
   foreach(var n in s.schattenNah)nah.Add(Haenge(n,s.stoff,ShadowCastingMode.ShadowsOnly));
   foreach(var n in s.schattenFern)fern.Add(Haenge(n,s.stoff,ShadowCastingMode.ShadowsOnly));
  }
  Shader.SetGlobalVector("_DingWerte",Dinge.Werte);Schalte(0);rock?.Stelle(hole,0);pendel?.Stelle(hole("pelvis"),0);
 }
 Klassenruestung.Gelenk Gelenk(string name){
  var g=gelenke[name];var m=wurzel.transform.worldToLocalMatrix*g.knochen.localToWorldMatrix*g.bind;var r=ruhe[name];
  return new Klassenruestung.Gelenk{ort=m.MultiplyPoint3x4(r),ruhe=r,dreh=m.rotation};
 }
 Renderer Haenge(Netz n,Material stoff,ShadowCastingMode schatten){
  var o=new GameObject(n.netz.name){layer=wurzel.layer};o.transform.SetParent(wurzel.transform,false);var r=o.AddComponent<SkinnedMeshRenderer>();r.quality=SkinQuality.Bone4;
  if(n.rock){r.sharedMesh=n.netz;r.bones=rock.knoten;r.rootBone=rock.knoten[0];r.localBounds=new Bounds(Vector3.down*.3f,Vector3.one*1.8f);}
  else{
   var k=new Transform[n.knochen.Length];var b=new Matrix4x4[k.Length];for(int i=0;i<k.Length;i++){if(n.knochen[i]==Pendel.Name){k[i]=pendel.knoten;b[i]=Matrix4x4.Translate(-pendel.mund);continue;}var g=gelenke[n.knochen[i]];k[i]=g.knochen;b[i]=g.bind;}
   r.sharedMesh=Gebunden(n.netz,b);r.bones=k;var w=gelenke["pelvis"];r.rootBone=w.knochen;
   // Hülle um den ganzen Körper im Raum des Beckenknochens: Arme und Beine bleiben immer darin.
   float f=w.bind.lossyScale.x;r.localBounds=new Bounds(w.bind.MultiplyPoint3x4(ruhe["pelvis"]),Vector3.one*(2.6f*f));
  }
  r.sharedMaterial=stoff;r.shadowCastingMode=schatten;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;return r;
 }
 // Die Bindelage gehört zum Netz. Der erste Träger setzt sie; hat ein anderer Körper andere Achsen, bekommt er eine Kopie.
 Mesh Gebunden(Mesh m,Matrix4x4[] b){
  var alt=m.bindposes;if(alt.Length==0){m.bindposes=b;return m;}
  bool gleich=alt.Length==b.Length;for(int i=0;gleich&&i<b.Length;i++)for(int k=0;k<16;k++)if(Abs(alt[i][k]-b[i][k])>1e-4f*Max(1,Abs(b[i][k]))){gleich=false;break;}
  if(gleich)return m;if(!kopien.TryGetValue(m,out var c)){c=UnityEngine.Object.Instantiate(m);c.name=m.name;c.bindposes=b;kopien[m]=c;}return c;
 }
 static Schnitt Hole(string id,string quelle){
  if(schnitte.TryGetValue(id,out var s))return s;
  Klassenruestung k,sch;string ort=quelle==""?"":Path.Combine(quelle,id);
  if(quelle==""){k=Klassenruestung.Lade("mann-neu/"+id,false);sch=Klassenruestung.LadeSchatten("mann-neu/"+id);}
  else{if(!File.Exists(Path.Combine(ort,"netz.bytes")))return null;k=Klassenruestung.Lies(File.ReadAllBytes(Path.Combine(ort,"netz.bytes")));string p=Path.Combine(ort,"schatten.bytes");sch=File.Exists(p)?Klassenruestung.Lies(File.ReadAllBytes(p)):null;}
  if(k==null)return null;
  s=new Schnitt{id=id,griffe=k.kopf.griffe,eigen=quelle!="",stoff=new Material(Daten.Effekt("Ding")){name="Klassenkleid "+id}};
  foreach(var f in k.kopf.fuehrung)if(Rockteil(f)){s.fall=f;break;}
  s.pendelt=Array.Exists(k.kopf.fuehrung,f=>f.teil==Pendel.Teil)&&Pendel.Griff(k.kopf.griffe)!=null;
  if(id=="glockenhueter-gewand"||id=="glockenhueter-stiefel"||id=="glockenhueter-armreif"||id=="glockenhueter-halter"){s.stoff.SetVector("_Metallton",Bronze);s.stoff.SetVector("_Metallwerte",Bronzewerte);}
  for(int j=0;j<Min(4,k.netze.Length);j++){Naehe(k,j,s.stufen[j],j<NurSchatten);foreach(var t in k.kopf.stufen[j].teile)s.dreiecke[j]+=t.dreiecke;}
  if(sch!=null){Naehe(sch,0,s.schattenNah,true,s.griffe);if(s.fall!=null)Naehe(sch,0,s.schattenFern,false,s.griffe);else s.schattenFern.AddRange(s.schattenNah);foreach(var t in sch.kopf.stufen[0].teile)s.dreiecke[4]+=t.dreiecke;sch.Weg();}
  k.Weg();string[] datei={"farbe","relief","werk"},feld={"_Farbe","_Relief","_Werk"};
  for(int i=0;i<3;i++){
   if(quelle=="")s.bild[i]=Resources.Load<Texture2D>("Dinge/mann-neu/"+id+"/"+datei[i]);
   else{var x=new Texture2D(2,2,TextureFormat.RGBA32,true,i>0){anisoLevel=8};x.LoadImage(File.ReadAllBytes(Path.Combine(ort,datei[i]+".png")),true);s.bild[i]=x;}
   s.stoff.SetTexture(feld[i],s.bild[i]);
  }
  return schnitte[id]=s;
 }
 // Bronze des Glockenhüters: Ton, dann Rauheit dazu, Spiegelung der Umgebung, Glanz der Sonne, Tiefe der Hammerschläge. Neutral ist (1,1,1) und (0,1,1,1).
 public static Vector4 Bronze=new Vector4(.70f,.50f,.30f,1),Bronzewerte=new Vector4(.06f,.70f,.20f,1.8f);
 // Degenscheide: hängt mit dem Mund am Gürtel, liegt steil am Bein an, schwingt bei Bewegung nach und bleibt außerhalb des Rocks.
 sealed class Pendel {
  public const string Teil="scheide",Name="#pendel";const float Lang=.92f,Zurueck=18,Takt=6.5f,Daempfung=3.6f,Luft=.026f;
  public readonly Transform knoten;public readonly Vector3 mund;public readonly Klassenruestung.Griff griff;readonly Transform wurzel;readonly Transform[] rock;readonly Vector3 becken,achse,ruhig;
  Vector3 d,v,alt,tempo;bool lief;public float ausschlag,abstand;
  static Vector3 F(float[] w)=>new Vector3(w[0],w[1],w[2]);
  public static Klassenruestung.Griff Griff(Klassenruestung.Griff[] g)=>g==null?null:Array.Find(g,x=>x.name=="ablage_klinge");
  // Die Scheide schwingt starr, die beiden Riemchen laufen stetig vom Gürtel zu ihr hin.
  public static float Anteil(Vector3 p,Klassenruestung.Griff g){var a=F(g.achse).normalized;p-=F(g.ort);return 1-Clamp01(((p-a*Vector3.Dot(p,a)).magnitude-.023f)/.045f);}
  public Pendel(Klassenruestung.Griff[] g,Transform wurzel,Vector3 becken,Transform[] rock){
   griff=Griff(g);this.wurzel=wurzel;this.becken=becken;this.rock=rock;achse=F(griff.achse).normalized;mund=becken+F(griff.ort);
   float w=Zurueck*Deg2Rad;ruhig=new Vector3(achse.x,-Cos(w),-Sin(w)).normalized;d=ruhig;knoten=new GameObject("Scheide").transform;knoten.SetParent(wurzel,false);
  }
  public void Stelle(Klassenruestung.Gelenk b,float dt){
   var ort=b.ort+b.dreh*(mund-becken);var ziel=(b.dreh*ruhig*.45f+ruhig*.55f).normalized;var welt=wurzel.TransformPoint(ort);
   if(!lief||dt<=0||(welt-alt).sqrMagnitude>1){d=ziel;v=tempo=Vector3.zero;}
   else{
    dt=Min(dt,.05f);var neu=(welt-alt)/dt;var schub=Vector3.ClampMagnitude(wurzel.InverseTransformVector((neu-tempo)/dt),22)/Lang*.7f;tempo=neu;int n=Max(1,CeilToInt(dt*120));float h=dt/n;
    for(int i=0;i<n;i++){v+=((ziel-d)*(Takt*Takt)-schub-v*Daempfung)*h;d=(d+v*h).normalized;v-=d*Vector3.Dot(v,d);}
    float ab=Vector3.Angle(ziel,d);if(ab>28){d=Vector3.Slerp(ziel,d,28/ab);v*=.5f;}
   }
   alt=welt;lief=true;
   // Aus dem Rock heraus: Jeder Stoffknoten schiebt die Scheide nach außen.
   if(rock!=null)for(int runde=0;runde<2;runde++)foreach(var k in rock){
    var c=k.localPosition;float s=Vector3.Dot(c-ort,d);if(s<.12f||s>Lang)continue;var a=c-b.ort;a.y=0;if(a.sqrMagnitude<1e-4f)continue;a.Normalize();
    var e=ort+d*s-c;float tief=Luft-Vector3.Dot(e,a);if(tief<=0||tief>.25f||(e-a*Vector3.Dot(e,a)).sqrMagnitude>.0049f)continue;d=(d+a*(tief/s)).normalized;v-=a*Min(0,Vector3.Dot(v,a));
   }
   ausschlag=Vector3.Angle(ziel,d);abstand=9;
   if(rock!=null)foreach(var k in rock){var c=k.localPosition;float s=Vector3.Dot(c-ort,d);var a=c-b.ort;a.y=0;if(s<.12f||s>Lang||a.sqrMagnitude<1e-4f)continue;a.Normalize();var e=ort+d*s-c;float t=Vector3.Dot(e,a);if((e-a*t).sqrMagnitude<.0049f&&t>-.25f)abstand=Min(abstand,t);}
   knoten.localPosition=ort;knoten.localRotation=Quaternion.FromToRotation(b.dreh*achse,d)*b.dreh;
  }
 }
 static bool Rockteil(Klassenruestung.Fuehrung f)=>f.gitter!=null&&f.gitter.Length>0;
 // Näht die Teile einer Stufe zusammen: ein Netz an den Gelenken, eines am Rockfall.
 static void Naehe(Klassenruestung k,int stufe,List<Netz> ziel,bool mitFall,Klassenruestung.Griff[] griffe=null){
  foreach(bool rock in new[]{false,true}){
   var p=new List<Vector3>();var n=new List<Vector3>();var g=new List<Vector4>();var u=new List<Vector2>();var ix=new List<int>();var w=new List<BoneWeight>();var namen=new List<string>();Klassenruestung.Fuehrung fall=null;
   var teile=k.kopf.stufen[stufe].teile;
   for(int t=0;t<teile.Length;t++){
    if(teile[t].dreiecke==0)continue;var f=Array.Find(k.kopf.fuehrung,x=>x.teil==teile[t].name);if(f==null)throw new InvalidDataException(k.kopf.name+": keine Führung für "+teile[t].name);
    if((mitFall&&Rockteil(f))!=rock)continue;var m=k.netze[stufe][t];int ab=p.Count;var ort=m.vertices;p.AddRange(ort);n.AddRange(m.normals);g.AddRange(m.tangents);u.AddRange(m.uv);foreach(int i in m.triangles)ix.Add(i+ab);
    if(rock){fall=f;w.AddRange(Klassenruestung.Rockfall.Gewichte(ort,f));continue;}
    if(teile[t].name==Pendel.Teil&&Pendel.Griff(k.kopf.griffe??griffe) is Klassenruestung.Griff mund){
     int z0=namen.IndexOf("pelvis"),z1=namen.IndexOf(Pendel.Name);if(z0<0){z0=namen.Count;namen.Add("pelvis");}if(z1<0){z1=namen.Count;namen.Add(Pendel.Name);}
     var pr=new Vector3(f.ruhe[0],f.ruhe[1],f.ruhe[2]);foreach(var q in ort){float x=Pendel.Anteil(q-pr,mund);w.Add(new BoneWeight{boneIndex0=z0,weight0=1-x,boneIndex1=z1,weight1=x});}
     continue;
    }
    var nr=new int[3];for(int i=0;i<f.knochen.Length;i++){int z=namen.IndexOf(f.knochen[i]);if(z<0){z=namen.Count;namen.Add(f.knochen[i]);}nr[i]=z;}
    var fr=new List<Vector3>();m.GetUVs(1,fr);bool drei=f.knochen.Length>2;
    foreach(var q in fr){float b=f.knochen.Length>1?Clamp01(q.x):0,c=drei?Clamp01(q.y):0;w.Add(new BoneWeight{boneIndex0=nr[0],weight0=Max(0,1-b-c),boneIndex1=nr[1],weight1=b,boneIndex2=nr[2],weight2=c});}
   }
   if(p.Count==0)continue;
   var o=new Mesh{name=k.kopf.name+(rock?" Rock ":" ")+stufe,indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
   o.SetVertices(p);o.SetNormals(n);o.SetTangents(g);o.SetUVs(0,u);o.SetTriangles(ix,0);o.boneWeights=w.ToArray();o.RecalculateBounds();if(rock)o.bindposes=Klassenruestung.Rockfall.Bindelage(fall);
   ziel.Add(new Netz{netz=o,knochen=namen.ToArray(),rock=rock});
  }
 }
 void Schalte(int soll){
  if(soll==Stufe)return;Stufe=soll;for(int j=0;j<4;j++)foreach(var r in stufen[j])r.enabled=j==soll;
  foreach(var r in nah)r.enabled=soll<NurSchatten;foreach(var r in fern)r.enabled=soll==NurSchatten;
 }
 public static float Abstand(Camera cam,Vector3 ort)=>cam?Vector3.Distance(cam.transform.position,ort)*Tan(cam.fieldOfView*.5f*Deg2Rad)/Tan(24*Deg2Rad):0;
 // Nach jeder Haltung rufen. dt 0 setzt den Rock ohne Trägheit.
 public void Tick(Camera cam,float dt){
  float d=Abstand(cam,gelenke["pelvis"].knochen.position);int soll=0;
  // Zurück zur feineren Stufe erst 8 Prozent näher, sonst springt sie an der Grenze hin und her.
  while(soll<3&&d>Grenzen[soll]*(Stufe>soll?.92f:1))soll++;
  if(Zwang>=0)soll=Zwang;bool neu=Stufe>=NurSchatten&&soll<NurSchatten;Schalte(soll);if(rock!=null&&soll<NurSchatten)rock.Stelle(hole,neu?0:dt);pendel?.Stelle(hole("pelvis"),dt);
 }
 // Prüfhilfe: Metallwerte aller Teile setzen; Ausschlag der Scheide in Grad und Abstand zum Rock in Metern.
 public void Metall(Vector4 ton,Vector4 werte){foreach(var s in meine){s.stoff.SetVector("_Metallton",ton);s.stoff.SetVector("_Metallwerte",werte);}}
 public bool Pendelt=>pendel!=null;public float Ausschlag=>pendel?.ausschlag??0;public float Rockabstand=>pendel?.abstand??9;
 public void Zeige(bool an)=>wurzel.SetActive(an);
 // Ablagepunkt des Halters im Raum der Welt, z. B. "ablage_speer".
 public bool Ablage(string punkt,out Vector3 ort,out Quaternion lage){
  ort=default;lage=Quaternion.identity;
  foreach(var s in meine)if(s.griffe!=null)foreach(var g in s.griffe)if(g.name==punkt){
   var b=gelenke[string.IsNullOrEmpty(g.gelenk)?"spine_03":g.gelenk];var m=b.knochen.localToWorldMatrix*b.bind;
   Vector3 F(float[] w)=>new Vector3(w[0],w[1],w[2]);Klassenruestung.Ablage(g,ruhe[string.IsNullOrEmpty(g.gelenk)?"spine_03":g.gelenk],Quaternion.identity,out var x,out var q);
   if(pendel!=null&&g==pendel.griff){ort=pendel.knoten.position;lage=pendel.knoten.rotation*q;return true;}
   ort=m.MultiplyPoint3x4(x);lage=m.rotation*q;return true;
  }
  return false;
 }
 // Größter Abstand zwischen der Ruhelage des Körpers und der des Zuschnitts, in Metern.
 public float Passung(Action<string,float> melde=null){
  float ab=0;var f=meine.Find(s=>s.fall!=null)?.fall;if(f==null)return 99;
  for(int i=0;i<f.knochen.Length;i++){float d=Vector3.Distance(ruhe[f.knochen[i]],new Vector3(f.ruhe[i*3],f.ruhe[i*3+1],f.ruhe[i*3+2]));melde?.Invoke(f.knochen[i],d);ab=Max(ab,d);}
  return Abweichung=ab;
 }
 public string Bericht(){var z=new int[5];foreach(var s in meine)for(int i=0;i<5;i++)z[i]+=s.dreiecke[i];return "Dreiecke "+z[0]+" / "+z[1]+" / "+z[2]+" / "+z[3]+", Schatten "+z[4]+(Fehlt==""?"":", fehlt "+Fehlt);}
 public void Dispose(){
  if(wurzel)UnityEngine.Object.Destroy(wurzel);foreach(var c in kopien.Values)UnityEngine.Object.Destroy(c);kopien.Clear();
  foreach(var s in meine)if(--s.nutzer==0){
   schnitte.Remove(s.id);foreach(var l in s.stufen)foreach(var n in l)UnityEngine.Object.Destroy(n.netz);foreach(var n in s.schattenNah)UnityEngine.Object.Destroy(n.netz);foreach(var n in s.schattenFern)UnityEngine.Object.Destroy(n.netz);
   UnityEngine.Object.Destroy(s.stoff);foreach(var b in s.bild)if(b){if(s.eigen)UnityEngine.Object.Destroy(b);else Resources.UnloadAsset(b);}
  }
  meine.Clear();
 }
}
}
