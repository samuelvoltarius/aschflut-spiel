using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Eigene Modelle aus Modelle/ (Blender): je Ding ein Netz mit allen Detailstufen, eigene Texturen und ein Taschenbild.
// Geladen wird erst, was gebraucht wird: Texturen je Stufe nach Abstand der Kamera, wieder frei, wenn niemand mehr nah ist.
public static class Dinge {
 [Serializable] sealed class Kopf {public string name,art,karten;public Lage[] stufen;public float[] min,max;public string[] texturen;}
 [Serializable] sealed class Lage {public Teil[] teile;}
 [Serializable] sealed class Teil {public string name,textur;public int ecken,dreiecke,versatz;}
 internal sealed class Blatt {
  public string pfad;public Material stoff;public readonly Texture2D[] bild=new Texture2D[3];ResourceRequest[] laden;public float gebraucht;
  public bool da,fest;   // fest: letzte Karte eines Satzes, der gerade steht
  static readonly string[] datei={"farbe","relief","werk"},feld={"_Farbe","_Relief","_Werk"};
  public void Hole(bool sofort){
   gebraucht=Time.realtimeSinceStartup;if(da)return;
   if(!sofort&&laden==null){laden=new ResourceRequest[3];for(int i=0;i<3;i++)laden[i]=Resources.LoadAsync<Texture2D>(pfad.Replace("*",datei[i]));return;}
   if(!sofort)foreach(var l in laden)if(!l.isDone)return;
   for(int i=0;i<3;i++){bild[i]=sofort?Resources.Load<Texture2D>(pfad.Replace("*",datei[i])):(Texture2D)laden[i].asset;stoff.SetTexture(feld[i],bild[i]);}
   laden=null;da=true;
  }
  public void Weg(){if(!da)return;da=false;for(int i=0;i<3;i++){stoff.SetTexture(feld[i],null);if(bild[i])Resources.UnloadAsset(bild[i]);bild[i]=null;}}
 }
 internal sealed class Satz {
  public string id;public bool haus;public Bounds mass;public Mesh[][] netze;public string[][] namen;public Blatt[] blatt;public int[] blattNr;
  public readonly List<Ding> gestellt=new List<Ding>();
 }
 static readonly Dictionary<string,Satz> saetze=new Dictionary<string,Satz>();
 // Kartensätze, die mehrere Dinge teilen (Kopf.karten nennt den Ordner), z. B. "dorfgeraet": ein Material, einmal geladen.
 static readonly Dictionary<string,Blatt> geteilt=new Dictionary<string,Blatt>();
 static readonly Dictionary<string,Texture2D> bilder=new Dictionary<string,Texture2D>();
 static readonly Dictionary<string,bool> da=new Dictionary<string,bool>();
 // Bildhöhe (Anteil), unter der die nächste, einfachere Stufe gilt; der letzte Wert blendet das Ding ganz aus.
 static readonly float[] hausGrenzen={.46f,.17f,.075f,.006f},kleinGrenzen={.20f,.075f,.028f,.006f};
 public static bool aus;      // nur für Vergleichsproben: Darstellung wie vorher
 public static bool sofort;   // Proben laden ohne Warten
 public static int Gestellt,Texturen;
 // Zweites Netz für den Körper des Mannes, gleiche Texturen: Kennung mit angehängtem Mann.
 public const string Mann="#mann";
 static string Ordner(string id)=>id.EndsWith(Mann)?id.Substring(0,id.Length-Mann.Length):id;
 public static string Netzpfad(string id)=>"Dinge/"+Ordner(id)+(id.EndsWith(Mann)?"/netz-mann":"/netz");
 public static bool Da(string id){
  if(aus||string.IsNullOrEmpty(id))return false;
  if(!da.TryGetValue(id,out bool ja))da[id]=ja=Resources.Load<TextAsset>(Netzpfad(id))!=null;
  return ja;
 }
 // Welcher Fund hat ein eigenes Modell? Satz und Platz benennen das Stück (Buch.json), der Rang das Modell.
 public static string Kennung(Fund a){
  if(a==null||a.sig>=0||a.schmuck!=0)return null;
  if(a.set==0&&a.slot==1)return "schmiedegold";
  if(a.set==0&&a.slot==4)return a.rank==1?"siegelring-glut-magisch":a.rank==4?"siegelring-glut-legendaer":null;
  return null;
 }
 public static Texture2D Bild(string id){
  if(!Da(id))return null;
  if(!bilder.TryGetValue(id,out var t))bilder[id]=t=Resources.Load<Texture2D>("Dinge/"+id+"/bild");
  return t;
 }
 // Alle stehenden Stücke einer Art mit ihrem Körpermaß, für die Sperre der Fußwege (Spiel/Festnetz.cs).
 internal static void Gestellte(string id,List<(Transform ort,Bounds mass)> ziel){if(!aus&&saetze.TryGetValue(id,out var s))foreach(var d in s.gestellt)if(d&&d.gameObject.activeInHierarchy)ziel.Add((d.transform,s.mass));}
 static Satz Hole(string id){
  if(saetze.TryGetValue(id,out var s))return s;
  var quelle=Resources.Load<TextAsset>(Netzpfad(id));var roh=quelle.bytes;Resources.UnloadAsset(quelle);
  int n=BitConverter.ToInt32(roh,0),start=4+n;var k=JsonUtility.FromJson<Kopf>(System.Text.Encoding.UTF8.GetString(roh,4,n));
  s=new Satz{id=id,haus=k.art=="haus",netze=new Mesh[k.stufen.Length][],namen=new string[k.stufen.Length][],blattNr=new int[k.stufen.Length],blatt=new Blatt[k.texturen.Length]};
  var a=new Vector3(k.min[0],k.min[1],k.min[2]);var b=new Vector3(k.max[0],k.max[1],k.max[2]);s.mass=new Bounds((a+b)/2,b-a);
  var shader=Daten.Effekt("Ding");
  for(int i=0;i<s.blatt.Length;i++){
   bool gemeinsam=!string.IsNullOrEmpty(k.karten);string ordner=gemeinsam?k.karten:Ordner(id),pfad="Dinge/"+ordner+"/*"+k.texturen[i];
   if(gemeinsam&&geteilt.TryGetValue(pfad,out s.blatt[i]))continue;
   var m=new Material(shader){name="Ding "+(gemeinsam?ordner:id)+k.texturen[i]};m.SetFloat("_Fein",s.haus&&i<2?1:0);
   s.blatt[i]=new Blatt{pfad=pfad,stoff=m};if(gemeinsam)geteilt[pfad]=s.blatt[i];
  }
  var form=new[]{new VertexAttributeDescriptor(VertexAttribute.Position),new VertexAttributeDescriptor(VertexAttribute.Normal),new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.Float32,4),
   new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,3)};
  for(int j=0;j<k.stufen.Length;j++){
   var teile=k.stufen[j].teile;s.netze[j]=new Mesh[teile.Length];s.namen[j]=new string[teile.Length];s.blattNr[j]=Mathf.Max(0,Array.IndexOf(k.texturen,teile[0].textur));
   for(int i=0;i<teile.Length;i++){
    var t=teile[i];var ecken=new float[t.ecken*15];var ind=new int[t.dreiecke*3];
    Buffer.BlockCopy(roh,start+t.versatz,ecken,0,ecken.Length*4);Buffer.BlockCopy(roh,start+t.versatz+ecken.Length*4,ind,0,ind.Length*4);
    var m=new Mesh{name="Ding "+id+" "+t.name+" "+j,indexFormat=t.ecken>65535?IndexFormat.UInt32:IndexFormat.UInt16};
    m.SetVertexBufferParams(t.ecken,form);m.SetVertexBufferData(ecken,0,0,ecken.Length);m.SetTriangles(ind,0,false);
    // Hülle selbst rechnen: aus dem rohen Puffer kam sie mit Größe 0 heraus, das Stück verschwand, sobald sein Ursprung (der Griff) aus dem Bild war.
    var lo=Vector3.positiveInfinity;var hi=Vector3.negativeInfinity;for(int e=0;e<ecken.Length;e+=15){var x=new Vector3(ecken[e],ecken[e+1],ecken[e+2]);lo=Vector3.Min(lo,x);hi=Vector3.Max(hi,x);}
    if(t.ecken>0){var huelle=new Bounds((lo+hi)*.5f,hi-lo);m.SetSubMesh(0,new SubMeshDescriptor(0,ind.Length){bounds=huelle,vertexCount=t.ecken},MeshUpdateFlags.DontRecalculateBounds);m.bounds=huelle;}m.UploadMeshData(true);
    s.netze[j][i]=m;s.namen[j][i]=t.name;
   }
  }
  return saetze[id]=s;
 }
 // Stellt ein Ding auf. mit: Bilder, die nur zusammen mit den Stufen 0 bis 2 zu sehen sind (Einrichtung hinter der Tür).
 public static Ding Setze(string id,Transform parent,int ebene=0,bool draussen=true,Renderer[] mit=null){
  if(!Da(id))return null;
  var s=Hole(id);var o=Daten.Gruppe("Ding "+id,parent);o.layer=ebene;
  var d=o.AddComponent<Ding>();d.satz=s;d.gruppe=o.AddComponent<LODGroup>();
  var g=s.haus?hausGrenzen:kleinGrenzen;var stufen=new LOD[s.netze.Length];float bias=Mathf.Max(.01f,QualitySettings.lodBias);
  for(int j=0;j<stufen.Length;j++){
   var liste=new List<Renderer>();
   for(int i=0;i<s.netze[j].Length;i++){
    var k=Daten.Gruppe(s.namen[j][i]+" "+j,o.transform);k.layer=ebene;k.AddComponent<MeshFilter>().sharedMesh=s.netze[j][i];
    var r=k.AddComponent<MeshRenderer>();r.sharedMaterial=s.blatt[s.blattNr[j]].stoff;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    r.shadowCastingMode=ShadowCastingMode.On;liste.Add(r);d.bilder.Add(r);
   }
   if(mit!=null&&j<3)foreach(var r in mit)if(r)liste.Add(r);
   // Die letzte Stufe reicht immer bis zur Ausblendgrenze, auch bei Dingen mit nur drei Stufen.
   stufen[j]=new LOD(Mathf.Min(.99f,g[j==stufen.Length-1?g.Length-1:j]*bias),liste.ToArray()){fadeTransitionWidth=.18f};
  }
  d.gruppe.fadeMode=LODFadeMode.CrossFade;d.gruppe.animateCrossFading=false;d.gruppe.SetLODs(stufen);
  d.gruppe.localReferencePoint=s.mass.center;d.gruppe.size=Mathf.Max(s.mass.size.x,s.mass.size.y,s.mass.size.z);
  s.gestellt.Add(d);Gestellt++;
  // Die Fernstufe ist immer da, damit nie etwas ohne Textur erscheint.
  s.blatt[s.blatt.Length-1].Hole(true);
  if(sofort)foreach(var b in s.blatt)b.Hole(true);
  d.Waehle(auge,winkel);
  return d;
 }
 public static Vector4 Werte=new Vector4(1.6f,2.2f,1.5f,.30f);   // Spiegelung, Glut, Feinheit, Innenlicht
 static Vector3 auge;static float winkel=1;static float naechste;
 static readonly HashSet<Blatt> gezaehlt=new HashSet<Blatt>();
 // Einmal je Bild; die Auswahl selbst läuft viermal je Sekunde.
 public static void Tick(Camera cam){
  if(!cam)return;Shader.SetGlobalVector("_DingWerte",Werte);auge=cam.transform.position;winkel=2*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
  float t=Time.realtimeSinceStartup;if(t<naechste&&!sofort)return;naechste=t+.25f;Texturen=0;
  // Erst alle Sätze fragen, dann freigeben: Ein geteiltes Blatt bleibt, solange irgendein Ding daraus steht.
  foreach(var s in saetze.Values)foreach(var b in s.blatt)b.fest=false;
  foreach(var s in saetze.Values){
   foreach(var d in s.gestellt)if(d&&d.gameObject.activeInHierarchy)d.Waehle(auge,winkel);
   if(s.gestellt.Count>0)s.blatt[s.blatt.Length-1].fest=true;
  }
  gezaehlt.Clear();
  foreach(var s in saetze.Values)foreach(var b in s.blatt)if(gezaehlt.Add(b)){if(b.da&&!b.fest&&t-b.gebraucht>12f)b.Weg();if(b.da)Texturen+=3;}
 }
 internal static float[] Grenzen(Satz s)=>s.haus?hausGrenzen:kleinGrenzen;
 internal static void Abmelden(Ding d){if(d.satz.gestellt.Remove(d))Gestellt--;}
 public static string Bericht(){
  var sb=new System.Text.StringBuilder();
  foreach(var s in saetze.Values){sb.Append(s.id).Append(": ").Append(s.gestellt.Count).Append(" aufgestellt, Texturstufen geladen");for(int i=0;i<s.blatt.Length;i++)if(s.blatt[i].da)sb.Append(' ').Append(i);sb.Append("; ");}
  return sb.ToString();
 }
}
public sealed class Ding:MonoBehaviour {
 internal Dinge.Satz satz;internal LODGroup gruppe;internal readonly List<Renderer> bilder=new List<Renderer>();
 int zwang=-1;
 public Bounds Mass=>satz.mass;
 internal void Waehle(Vector3 auge,float winkel){
  float gross=gruppe.size*Mathf.Abs(transform.lossyScale.y),d=Vector3.Distance(auge,transform.TransformPoint(gruppe.localReferencePoint));
  float hoehe=gross/Mathf.Max(.01f,d*winkel);var g=Dinge.Grenzen(satz);
  int feinste=-1;
  for(int j=0;j<satz.netze.Length;j++){
   var b=satz.blatt[satz.blattNr[j]];
   // Ab dem 1,4-fachen Abstand der Stufe wird vorausgeladen.
   if(hoehe*1.4f>g[j]||satz.blatt.Length==1&&hoehe*1.4f>g[g.Length-1]||j==satz.netze.Length-1)b.Hole(Dinge.sofort||satz.blatt.Length==1);
   if(b.da&&feinste<0)feinste=j;
  }
  int soll=0;while(soll<satz.netze.Length-1&&hoehe<g[soll])soll++;
  int neu=feinste>soll?feinste:-1;
  if(neu!=zwang){zwang=neu;gruppe.ForceLOD(neu);}
 }
 public void Schatten(bool an){foreach(var r in bilder)r.shadowCastingMode=an?ShadowCastingMode.On:ShadowCastingMode.Off;}
 void OnDestroy(){if(satz!=null)Dinge.Abmelden(this);}
}
}
