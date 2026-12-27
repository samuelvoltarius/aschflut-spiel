using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using RTMode=UnityEngine.Experimental.Rendering.RayTracingMode;
using AS = UnityEngine.Rendering.RayTracingAccelerationStructure;
namespace Aschflut {
// A hit ID points to the first face in the packed colour/normal table.
// Doors and occluding roofs follow actual game visibility, even during pause.
public sealed class Spiegel:IDisposable {
 AS scene;GraphicsBuffer farben;
 readonly Gestalt welt;
 sealed class Bewegt{
  public Renderer r;public Stoffschatten zuschnitt;public bool sichtbar;public int handle;
  public Spielerin person;public Material mat;public int stand=-1,art;
 }
 readonly List<Bewegt> bewegt=new List<Bewegt>();
 readonly HashSet<Spielerin> personen=new HashSet<Spielerin>();
 static uint FarbID(Color c){
   uint kom(float f)=>(uint)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Sqrt(f))*127);
   return 0x800000u|(kom(c.r)<<14)|(kom(c.g)<<7)|kom(c.b);
 }
 // Ohne Raytracing meldet niemand etwas bei der Grafikkarte an (O178): Schon die Anmeldung vieler verformter Netze
 // hängte unter D3D12 die Karte auf. Die Figuren warten hier, bis Schalte(true) sie nachmeldet.
 sealed class Wartet{public Renderer r;public Spielerin person;public Color farbe;public bool form;}
 readonly List<Wartet> wartend=new List<Wartet>();
 void Nachmelden(){
  var alle=wartend.ToArray();wartend.Clear();
  foreach(var w in alle)if(w.person!=null){if(w.person.ort)Person(w.person);}else if(w.r)Objekt(w.r,w.farbe,w.form);
 }
 internal bool Registriert(Renderer r)=>bewegt.Exists(t=>t.r==r||t.zuschnitt?.quelle==r)||wartend.Exists(w=>w.r==r);
 bool beendet;
 bool Sichtbar(Renderer r)=>r.enabled&&!(r.shadowCastingMode==ShadowCastingMode.Off&&r.name.StartsWith("Seidenbahn"))&&r.gameObject.activeInHierarchy&&(!cam||(cam.cullingMask&(1<<r.gameObject.layer))!=0);
 // Messschalter für die Ursachensuche (O178), ohne sie ändert sich nichts.
 static int Zahl(string n,int sonst)=>int.TryParse(Ablauf.Arg(n),out int z)?z:sonst;
 static readonly int nurVon=Zahl("--strahlen-von",0),nurBis=Zahl("--strahlen-bis",int.MaxValue);
 static readonly bool ohneFiguren=Ablauf.Flag("--strahlen-ohne-figuren"),ohneHaar=Ablauf.Flag("--strahlen-ohne-haar"),nurAufbau=Ablauf.Flag("--strahlen-nur-aufbau");
 // Mit --figuren-liste steht jedes bewegliche Netz mit Nummer im Protokoll, --figuren-von und --figuren-bis (ausschließlich) wählen aus.
 static int lfd;static readonly bool liste=Ablauf.Flag("--figuren-liste");static readonly int figVon=Zahl("--figuren-von",0),figBis=Zahl("--figuren-bis",int.MaxValue);
 static bool Messe(Renderer r,bool form){
  int nr=lfd++;bool dabei=nr>=figVon&&nr<figBis;if(!liste)return dabei;
  var m=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;if(!m){Ablauf.Log("Netz "+nr+" · "+r.name+" · leer");return dabei;}
  string teile="";for(int j=0;j<m.subMeshCount;j++)teile+=m.GetTopology(j)+":"+m.GetIndexCount(j)+" ";
  Ablauf.Log("Netz "+nr+(dabei?" · dabei · ":" · weg · ")+r.name+" · "+r.GetType().Name+" · Form "+form+" · Ecken "+m.vertexCount+" · "+m.indexFormat+" · Teile "+teile+"· Formen "+m.blendShapeCount+" · Ziele "+m.vertexBufferTarget+"/"+m.indexBufferTarget+" · lesbar "+m.isReadable+" · Stoffe "+r.sharedMaterials.Length+" · an "+r.enabled);
  return dabei;
 }
 public void Objekt(Renderer r,Color farbe,bool form=false){
  if(beendet||!r||!Moeglich||ohneFiguren)return;
  if(!aktiv){wartend.Add(new Wartet{r=r,farbe=farbe,form=form});return;}
  if(!Messe(r,form))return;
  if(scene==null)Erstelle();
  r.rayTracingMode=form?RTMode.DynamicGeometry:RTMode.DynamicTransform;
  bool on=Sichtbar(r);
  int n=form&&r is SkinnedMeshRenderer sr?sr.sharedMesh.subMeshCount:1;
  var bits=n==1?flags:new RayTracingSubMeshFlags[n];
  if(n>1){var mats=r.sharedMaterials;
   for(int j=0;j<n;j++)bits[j]=j<mats.Length&&mats[j].name=="optics"?RayTracingSubMeshFlags.Disabled:flags[0];
  }
  int handle=scene.AddInstance(r,bits,false,false,on?255u:0u,FarbID(farbe));
  if(handle<0)return;
  bewegt.Add(new Bewegt{r=r,sichtbar=on,handle=handle});
 }
 void Textil(Renderer r,Color farbe,bool form,Spielerin person,int art){
    int vorher=bewegt.Count;
    bool wechsel=r.name.StartsWith("Satinbahn.")||r.name.StartsWith("Bewegter Stoff · ");
    var zuschnitt=wechsel?new Stoffschatten(r,person):null;
    Objekt(zuschnitt?.ausgabe??r,farbe,form);
    if(zuschnitt!=null){
      if(vorher==bewegt.Count)zuschnitt.Dispose();
      else bewegt[vorher].zuschnitt=zuschnitt;
    }
    if(vorher==bewegt.Count||art<10||art==12||art==20)return;
    var b=bewegt[vorher];b.person=person;b.art=art;b.mat=r.sharedMaterial;
 }
 public void Person(Spielerin person){
  if(beendet||person==null||personen.Contains(person)||!Moeglich)return;
  if(!aktiv){if(!wartend.Exists(w=>w.person==person))wartend.Add(new Wartet{person=person});return;}
  if(scene==null)Erstelle();
  personen.Add(person);
  int anzahl=bewegt.Count;
  foreach(var r in person.teile){
   if(Gewebe.Frei(r.name)||Gliederkette.Alt(r.name))continue;
   var a=Spielerin.Art(r.sharedMaterial.name); if(a>=3&&a<=8||a==13||a==16||a==17||a==18)continue;
   var c=a<=3?new Color(.44f,.212f,.134f):a==9||a==10?new Color(.421f,.198f,.045f):a==11?person.akzent:Spielerin.Farben[person.farbe].linear;
   if(r is SkinnedMeshRenderer sk&&person.strick.stoff.TryGetValue(sk,out var passform)){
     Textil(passform.ausgabe,c,true,person,a);continue;
   }
   Textil(r,c,r is SkinnedMeshRenderer,person,a);
  }
  if(person.gewebe!=null)foreach(var bahn in person.gewebe.bahnen)if(!bahn.arm)Textil(bahn.ausgabe,Spielerin.Farben[person.farbe].linear,true,person,15);
  if(person.abdeckung!=null)foreach(var bahn in person.abdeckung.bahnen)Textil(bahn.ausgabe,Spielerin.Farben[person.farbe].linear,true,person,15);
  person.futter.collier.Schatten(this);
  person.zeichen.Schatten(this);person.Ray(aktiv&&!nurAufbau);
  Ablauf.Log("DXR dynamisch "+person.ort.name+" / "+(bewegt.Count-anzahl)+" Netze");
 }
 readonly HashSet<Material> gaststoffe=new HashSet<Material>();
 public void Gast(Renderer r,Color color){
   if(beendet||!r||!Moeglich)return;
   Objekt(r,color);
   var m=r.sharedMaterial;
   if(gaststoffe.Add(m))Licht(m,aktiv);
 }
 static void Licht(Material m,bool an){
   if(!m)return;an&=!nurAufbau;
   if(an)m.EnableKeyword("ASCH_DXR");else m.DisableKeyword("ASCH_DXR");
 }
 public void Vergiss(Spielerin person){
  if(person==null)return;
  wartend.RemoveAll(w=>w.person==person);
  if(!personen.Remove(person)){if(person.ort)Vergiss(person.ort);return;}
  person.Ray(false);Vergiss(person.ort);
 }
 public void Vergiss(Transform ort){
  if(beendet||!ort)return;
  wartend.RemoveAll(w=>w.person==null&&(!w.r||w.r.transform.IsChildOf(ort)));
  for(int j=bewegt.Count-1;j>=0;j--){
   var b=bewegt[j];
   if(!b.r||b.r.transform.IsChildOf(ort)){scene.RemoveInstance(b.handle);b.zuschnitt?.Dispose();bewegt.RemoveAt(j);}
  }
 }

 readonly List<MeshRenderer> flaechen=new List<MeshRenderer>();
 readonly List<bool> masken=new List<bool>();
 public bool aktiv{get;private set;}
 public static bool Moeglich=>SystemInfo.supportsRayTracing&&SystemInfo.supportsInlineRayTracing;
 static readonly RayTracingSubMeshFlags[] flags={RayTracingSubMeshFlags.Enabled|RayTracingSubMeshFlags.ClosestHitOnly};
 readonly Camera cam;
 public Camera Kamera=>cam;
 readonly HashSet<Frisur> gaeste=new HashSet<Frisur>();
 public void Fasern(Frisur haar,bool ein){
    if(ein)gaeste.Add(haar);else gaeste.Remove(haar);
 }
 CommandBuffer vor;
 public Spiegel(Gestalt source,bool an,Camera kamera=null){
  cam=kamera;
  welt=source;
  if(an&&Moeglich)Schalte(true);
 }
 void Erstelle(){
  if(welt==null){
   farben=new GraphicsBuffer(GraphicsBuffer.Target.Structured,1,8);
   farben.SetData(new Vector2Int[1]);
   scene=new AS(new AS.Settings(AS.ManagementMode.Manual,AS.RayTracingModeMask.Everything,-1));
   return;
  }
  var daten=welt.daten;
  using var quelle=Daten.Oeffne(daten.name+".hit");var puffer=new MemoryStream();quelle.CopyTo(puffer);var b=puffer.ToArray();
  int count=b.Length/8;
  var fb=new Vector2Int[count];var words=new int[count*2];Buffer.BlockCopy(b,0,words,0,b.Length);
  for(int i=0;i<count;i++)fb[i]=new Vector2Int(words[2*i],words[2*i+1]);
  farben=new GraphicsBuffer(GraphicsBuffer.Target.Structured,count,8);
  farben.SetData(fb);
  var indices=new uint[daten.meshes.Length];uint baseId=0;
  for(int i=0;i<indices.Length;i++){indices[i]=baseId;baseId+=(uint)daten.satz.geos[i].indices/3;}
  if(baseId!=count||baseId>=0xfffffe)throw new IOException("Geometrie und Strahlentabelle stimmen nicht überein");
  scene=new AS(new AS.Settings(AS.ManagementMode.Manual,AS.RayTracingModeMask.Everything,-1));
  int k=0;
  foreach(var n in daten.satz.objects){
   if(n.mesh<0)continue;
   var r=welt.netze[k++];var mat=daten.satz.materials[n.mat];
   if(mat.tag==7||mat.tag==8)continue;
   bool visible=r.gameObject.activeInHierarchy;
   if(k<=nurVon||k>nurBis)continue; // Messschalter, sonst immer alle
   scene.AddInstance(r,flags,false,false,visible?255u:0u,indices[n.mesh]);
   flaechen.Add(r);masken.Add(visible);
   r.transform.hasChanged=false;
  }
  scene.Build(Vector3.zero);
  Ablauf.Log("DXR Szene "+daten.name+" / "+flaechen.Count+" Instanzen / "+count+" Dreiecksfarben");
 }
 void Binde(){
  Shader.SetGlobalBuffer("_Oberflaechen",farben);
  Shader.SetGlobalRayTracingAccelerationStructure("_Saal",scene);
 }
 public void Schalte(bool enabled){
  if(beendet||aktiv==enabled||!Moeglich)return;
  try{
   if(enabled){if(scene==null)Erstelle();Binde();}
   aktiv=enabled;
   if(!enabled)vor?.Clear();else Nachmelden();
   foreach(var held in personen)held.Ray(enabled&&!nurAufbau);
   foreach(var m in gaststoffe)Licht(m,enabled);
   if(welt!=null)foreach(var m in welt.daten.stoff)if(enabled&&!nurAufbau)m.EnableKeyword("ASCH_DXR");else m.DisableKeyword("ASCH_DXR");
  }catch(Exception e){
   Ablauf.Log("Raytracing deaktiviert. "+e.Message);Dispose();
  }
 }
 ulong groesseAlt;int formStand,formZahl;readonly List<Transform> formen=new List<Transform>();
 public void Tick(){
  if(Formfeld.Stand!=formStand||bewegt.Count!=formZahl){
   Formfeld.Traeger(formen);
   foreach(var form in formen){Spielerin geformt=null;foreach(var a in personen)if(a.ort==form)geformt=a;if(geformt!=null)Vergiss(geformt);Vergiss(form);}
   formStand=Formfeld.Stand;formZahl=bewegt.Count;
  }
  if(!aktiv)return;
  if(Ablauf.Startweg!=null&&scene!=null){ulong g=scene.GetSize();if(g!=groesseAlt){groesseAlt=g;Ablauf.Log("Strahlenstruktur "+(g/1048576f).ToString("0.0")+" MB · "+flaechen.Count+" Weltnetze · "+bewegt.Count+" bewegliche Netze · Bild "+Time.frameCount);}}
  bool dirty=false;
  for(int i=0;i<flaechen.Count;i++){
   var g=flaechen[i];bool on=g.gameObject.activeInHierarchy;
   if(on!=masken[i]){scene.UpdateInstanceMask(g,on?255u:0u);masken[i]=on;dirty=true;}
   if(g.transform.hasChanged){
    scene.UpdateInstanceTransform(g);g.transform.hasChanged=false;dirty=true;
   }
  }
  for(int j=bewegt.Count-1;j>=0;j--){
   var b=bewegt[j];
   if(!b.r){scene.RemoveInstance(b.handle);b.zuschnitt?.Dispose();bewegt.RemoveAt(j);dirty=true;continue;}
   if(b.person!=null&&b.mat&&b.stand!=b.person.farbstand){
      var c=b.mat.GetVector(b.art==11?"_Schmuck":"_Farbe");
      scene.UpdateInstanceID(b.handle,FarbID((Color)c));b.stand=b.person.farbstand;dirty=true;
   }
   if(b.zuschnitt!=null){
     if(!b.zuschnitt.quelle||!Sichtbar(b.zuschnitt.quelle))b.r.enabled=false;
     else b.zuschnitt.Tick();
   }
   bool sichtbar=Sichtbar(b.r);
   if(sichtbar!=b.sichtbar){scene.UpdateInstanceMask(b.handle,sichtbar?255u:0u);b.sichtbar=sichtbar;dirty=true;}
   if(sichtbar){scene.UpdateInstanceTransform(b.r);dirty=true;}
  }
  if(cam&&bewegt.Count>0){
    if(vor==null){
      vor=new CommandBuffer{name="Aschflut · Verformte Oberfläche vor der Beleuchtung"};
      cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,vor);
    }
    vor.Clear();vor.BuildRayTracingAccelerationStructure(scene,Vector3.zero);
    vor.SetGlobalRayTracingAccelerationStructure(Shader.PropertyToID("_Saal"),scene);
  }else{
    vor?.Clear();
    if(dirty||welt==null)scene.Build(Vector3.zero);
  }
  Binde();
  if(ohneHaar||nurAufbau)return;
  foreach(var haar in gaeste)haar.Strahlen(scene,-RenderSettings.sun.transform.forward,vor);
  foreach(var person in personen)person.haar?.Strahlen(scene,-RenderSettings.sun.transform.forward,vor);
 }
 public void Dispose(){
  if(aktiv)Schalte(false);beendet=true;
  if(vor!=null){if(cam)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,vor);vor.Release();vor=null;}
  farben?.Dispose();farben=null;scene?.Dispose();scene=null;
  foreach(var b in bewegt)b.zuschnitt?.Dispose();
  gaststoffe.Clear();gaeste.Clear();wartend.Clear();personen.Clear();bewegt.Clear();flaechen.Clear();masken.Clear();
 }
}
}
