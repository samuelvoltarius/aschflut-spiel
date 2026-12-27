using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Aschflut {
public static class Daten {
 public static string Pfad(string k)=>Path.Combine(Application.streamingAssetsPath,"Spielraum",k);
 // Gebiet 3 entsteht im Code (Spiel/Muehlenwelt.cs); alles andere liegt als Datei vor.
 public static Stream Oeffne(string datei)=>Muehlenwelt.Strom(datei)??File.OpenRead(Pfad(datei));
 public static T Lese<T>(string k)=>Muehlenwelt.Lies(k,out var x)?(T)x:JsonUtility.FromJson<T>(File.ReadAllText(Pfad(k+".json")));
 public static Color Farbe(int c)=>new Color(((c>>16)&255)/255f,((c>>8)&255)/255f,(c&255)/255f,1);
 public static Vector3 V(float[] a,int i=0)=>new Vector3(a[i],a[i+1],a[i+2]);
 public static Quaternion Q(float[] a,int i)=>new Quaternion(a[i],a[i+1],a[i+2],a[i+3]);
 public static Shader Effekt(string k){
  var s=Resources.Load<Shader>("Shader/"+k);
  if(!s||!s.isSupported)throw new InvalidOperationException("Shader fehlt oder wurde nicht kompiliert: "+k);
  return s;
 }
 public static string[] Namen={"Seraphine","Lyra","Aurelia"};
 public static GameObject Gruppe(string name,Transform father=null){
  var obj=new GameObject(name); if(father)obj.transform.SetParent(father,false);
  return obj;
 }
 public static void Binde(Transform tr,float[] a){
  tr.SetLocalPositionAndRotation(V(a),Q(a,3));tr.localScale=V(a,7);
 }
 public static void Entferne(Object o){if(!o)return;if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);}
}
[Serializable] public sealed class Rollen {public Figur[] catalogue;}
[Serializable] public sealed class Figur {
 public string name,role,category,npc,home;public bool elite,sea;public int k,hero;
 public int Basis(int id)=>!elite?id:(sea?21:6)+k;
}
[Serializable] public sealed class Satz {
 [Serializable] public sealed class Knoten{public string label;public int parent,mesh,mat,kind,key;public float[] v,cut;public bool casts;}
 [Serializable] public sealed class Flaeche{public int count,indices,offset;public bool alloy;}
 [Serializable] public sealed class Stoff{public string name,map,normal,mask;public int tag;public float[] c,e,tiling;public float rough,metal,opacity,ns;public bool flip;}
 [Serializable] public sealed class Folge{public string name;public int count,offset;public float duration;[NonSerialized]public float[] keys;}
 [Serializable] public sealed class Feuer{public int halter;public float x,y,z,radius,power,wave,size;public float[] c;public Vector3 Ort=>new Vector3(x,y,-z);}
 public Knoten[] objects;public Flaeche[] geos;public Stoff[] materials;public Folge[] clips;public Feuer[] lights,fires;
 public float height,width;public float[] center;
}
// Only authored meshes and sampled transforms are read by the player. There
// is no embedded web layer, script host, socket server or editor requirement.
public sealed class Raum:IDisposable {
 public readonly Satz satz;
 public readonly string name;
 public readonly Mesh[] meshes;
 public readonly Material[] stoff;
 public readonly bool gast;
 public readonly Color[] farbton;
 public readonly bool vogel;
 readonly bool patina;
 readonly HashSet<int> strassenNetze=new HashSet<int>();
 public bool StrassenNetz(int id)=>strassenNetze.Contains(id);
 readonly Dictionary<string,Satz.Folge> folgen=new Dictionary<string,Satz.Folge>();
 public Raum(string key){
  name=key;satz=Daten.Lese<Satz>(key);gast=satz.clips!=null&&satz.clips.Length>0;
  patina=gast&&File.Exists(Daten.Pfad(key+".patina.gz"));
  vogel=key=="Wappen4"||key=="Wappen5";
  stoff=Array.ConvertAll(satz.materials,BauStoff);
  meshes=new Mesh[satz.geos.Length];if(gast)farbton=new Color[meshes.Length];
  using var table=patina?new GZipStream(File.OpenRead(Daten.Pfad(key+".patina.gz")),CompressionMode.Decompress):null;
  using(var stream=Daten.Oeffne(key+".bin")){
   byte[] buffer=Array.Empty<byte>();
   void read(int offset,int size){
    if(buffer.Length<size)buffer=new byte[size];
    stream.Position=offset;
    for(int pos=0;pos<size;){int n=stream.Read(buffer,pos,size-pos);if(n==0)throw new EndOfStreamException(key);pos+=n;}
   }
   for(int i=0;i<meshes.Length;i++){
    var geo=satz.geos[i];
    read(geo.offset,geo.count*36);
    if(patina){
       var part=new byte[3*geo.count];
       for(int u=0;u<part.Length;){int n=table.Read(part,u,part.Length-u);if(n==0)throw new EndOfStreamException("Patina "+key);u+=n;}
       for(int j=0;j<geo.count;j++){
          int offset=36*j;buffer[offset+27]=part[3*j+2];
          BitConverter.TryWriteBytes(new Span<byte>(buffer,offset+28,4),part[3*j]/255f);
          BitConverter.TryWriteBytes(new Span<byte>(buffer,offset+32,4),part[3*j+1]/255f);
       }
    }
    if(gast){
       // RT reflections get the mean linear vertex colour of each mesh, not a white multiplier.
       double red=0,green=0,blue=0;
       for(int u=24;u<geo.count*36;u+=36){
          red+=buffer[u]*buffer[u];green+=buffer[u+1]*buffer[u+1];blue+=buffer[u+2]*buffer[u+2];
       }
       double k=1.0/(geo.count*65025d);
       farbton[i]=new Color((float)(k*red),(float)(k*green),(float)(k*blue));
    }
    Mesh m=meshes[i]=new Mesh{name=key+" · "+i};
    m.indexFormat=geo.count>65534?IndexFormat.UInt32:IndexFormat.UInt16;
    m.SetVertexBufferParams(geo.count,new VertexAttributeDescriptor(VertexAttribute.Position),new VertexAttributeDescriptor(VertexAttribute.Normal),
      new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
      new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
    m.SetVertexBufferData(buffer,0,0,geo.count*36,0,MeshUpdateFlags.DontRecalculateBounds);
    read(geo.offset+geo.count*36,geo.indices*4);
    var ix=new int[geo.indices];Buffer.BlockCopy(buffer,0,ix,0,ix.Length*4);
    m.SetIndices(ix,MeshTopology.Triangles,0,true);
    m.RecalculateBounds();
    if(!float.IsFinite(m.bounds.center.x)||m.bounds.extents.magnitude>300)
        throw new InvalidDataException(key+" Netz "+i+" ungültig");
    if(gast||!name.StartsWith("Welt"))m.UploadMeshData(true);
   }
   if(patina&&table.ReadByte()!=-1)throw new InvalidDataException("Patina-Länge "+key);
   foreach(var f in satz.clips??Array.Empty<Satz.Folge>()){
    var arr=new float[satz.objects.Length*10*f.count];read(f.offset,arr.Length*4);Buffer.BlockCopy(buffer,0,arr,0,arr.Length*4);f.keys=arr;folgen.Add(f.name,f);
   }
  }
 }
 Material BauStoff(Satz.Stoff t){
  bool hain=name=="Welt2"&&(t.name=="Blatt"||t.name=="RindeFern"||t.name=="KroneFern");
  var m=new Material(Daten.Effekt(hain?"Hain":name=="Welt2"&&t.name=="Nadeln"?"Wipfel":name=="Welt2"&&t.name=="Lache"?"Uferglas":"Kammer")){name=t.name};
  if(hain){
    m.SetFloat("_Ferne",t.name=="KroneFern"?1:0);
    m.SetFloat("_Rinde",t.name=="RindeFern"?1:0);
    if(t.name=="RindeFern"){Tex("_Borke","Material","bark_brown_02_diff_2k");Tex("_BorkeN","Linear","bark_brown_02_nor_gl_2k");}
    m.enableInstancing=true;
    return m;
  }
  // Das Rindenbild ist sehr dunkel; ohne Aufhellung stehen nahe Stämme schwarz neben den fernen.
  float hell=name=="Welt2"&&t.name=="Rinde"?1.7f:1;
  m.SetVector("_Dye",new Vector4(t.c[0]*hell,t.c[1]*hell,t.c[2]*hell,t.opacity));
  m.SetVector("_Fire",Daten.V(t.e));m.SetVector("_Param",new Vector4(t.metal,t.rough,t.tag,t.ns));
  m.SetVector("_Cloth",new Vector4(t.tiling[0],t.tiling[1],t.tiling[2],t.tiling[3]));
  m.SetFloat("_Marine",t.tag==7?1:0);
  m.SetVector("_Maps",new Vector4(t.flip?1:0,string.IsNullOrEmpty(t.normal)?0:1,string.IsNullOrEmpty(t.mask)?0:1,vogel?2:patina?1:gast?.75f:0));
  void Tex(string field,string dir,string path){
   if(string.IsNullOrEmpty(path))return;
   var k=dir+"/"+Path.GetFileNameWithoutExtension(path);
   var tex=Resources.Load<Texture2D>(k);if(!tex)throw new FileNotFoundException(k);m.SetTexture(field,tex);
  }
  if(name=="Welt2"){
    if(t.name=="Nadeln"){
      m.enableInstancing=true;
      Tex("_Nadel","Material","pine_tree_01_twig_diff_2k");
      Tex("_Cut","Linear","pine_tree_01_twig_alpha_2k");
      Tex("_NadelN","Linear","pine_tree_01_twig_nor_gl_2k");
      Tex("_NadelAO","Linear","pine_tree_01_twig_arm_2k");
    }
    bool tal=t.name=="Talgrund";
    bool fels=t.name=="Klippe"||t.name=="Gipfel";
    bool wind=t.name=="Farn"||t.name=="Nadeln"||t.name=="Saum"||t.name=="Getreide";
    m.SetFloat("_Tal",tal?1:fels?2:wind?3:t.name=="Fahne"?4:0);
    m.SetFloat("_Dachschnee",!tal&&!fels&&!wind&&t.name!="Fahne"&&t.tag!=3&&t.tag!=7?1:0);
    if(tal||fels){
      Tex("_Streu","Material","forest_floor_diff_2k");
      Tex("_StreuN","Linear","forest_floor_nor_gl_2k");
      Tex("_Stein","Material","rock_face_03_diff_2k");
      Tex("_SteinN","Linear","rock_face_03_nor_gl_2k");
    }
  }
  Tex("_MainTex","Material",t.map);Tex("_Bump","Linear",t.normal);Tex("_Mask","Linear",t.mask);
  return m;
 }
 // Den vorhandenen Talgrund tatsächlich an die gebaute Trasse anpassen,
 // bevor Gestalt die Netze an die GPU übergibt. Assetdateien bleiben lesend.
 public void StrasseAnpassen(Gebiet g){
  if(name!="Welt2"||g?.strasse==null)return;var besucht=new HashSet<int>();int geaendert=0;
  foreach(var node in satz.objects){
   if(node.mesh<0||satz.materials[node.mat].name!="Talgrund"||!besucht.Add(node.mesh))continue;
   var m=meshes[node.mesh];var b=m.bounds;
   if(b.max.x< -30||b.min.x>76||b.max.z< -268||b.min.z> -46)continue;
   var v=m.vertices;var normal=m.normals;var farbe=m.colors32;bool neu=false;
   for(int i=0;i<v.Length;i++){
    var p=new Vector2(v[i].x,-v[i].z);if(!g.strasse.Nahe(p))continue;
    float ab=g.strasse.Abstand(p,out _);if(ab>=18)continue;
    float h=g.HoeheRoh(p);v[i].y=h;float dx=(g.HoeheRoh(p+Vector2.right*.25f)-g.HoeheRoh(p-Vector2.right*.25f))*2;
    float dz=(g.HoeheRoh(p+Vector2.up*.25f)-g.HoeheRoh(p-Vector2.up*.25f))*2;
    normal[i]=new Vector3(-dx,1,dz).normalized;
    var c=farbe[i];c.a=(byte)Mathf.Max(c.a,Mathf.RoundToInt(g.strasse.Strassenmaske(p)*255));farbe[i]=c;
    neu=true;geaendert++;
   }
   if(neu){m.vertices=v;m.normals=normal;m.colors32=farbe;m.RecalculateBounds();strassenNetze.Add(node.mesh);}
  }
  Ablauf.Log($"Straßenbau · {geaendert} Talgrundpunkte angepasst");
 }
 public Satz.Folge Animation(string key)=>folgen.TryGetValue(key,out var f)?f:folgen["idle"];
 public Gestalt Setze(Transform parent=null)=>new Gestalt(this,parent);
 public void Dispose(){foreach(var m in meshes)Daten.Entferne(m);foreach(var x in stoff)Daten.Entferne(x);}
}
public sealed partial class Gestalt:IDisposable {
 public readonly Raum daten;
 public readonly Gastkopf kopf;
 public readonly Transform[] knoten;
 public readonly MeshRenderer[] netze;
 public readonly Transform wurzel;
 public readonly List<int> schnitte=new List<int>(),teile=new List<int>();
 public readonly Transform ort;
 public Glut glut;
 public Gestalt(Raum r,Transform parent){
  daten=r;
  ort=Daten.Gruppe(r.name,parent).transform;
  bool hof=r.name=="Gast3"||r.name=="Gast31";
  var nodes=r.satz.objects;knoten=new Transform[nodes.Length];var all=new List<MeshRenderer>();
  for(int i=0;i<nodes.Length;i++){
   var n=nodes[i];
   var o=Daten.Gruppe(!string.IsNullOrEmpty(n.label)?n.label:n.kind==1?"Fassade "+i:n.kind==2?"Tor":n.kind==3?"Truhe "+n.key:n.mesh>=0?r.stoff[n.mat].name:"Baugruppe",n.parent<0?ort:knoten[n.parent]);
   knoten[i]=o.transform;Daten.Binde(knoten[i],n.v);
   if(n.mesh>=0&&!hof){
    o.AddComponent<MeshFilter>().sharedMesh=r.meshes[n.mesh];
    // Never collide with floating hints, sparks, the water or foliage.
    int tag=r.satz.materials[n.mat].tag;
    if(r.name.StartsWith("Welt")&&(tag==0||tag==1||tag==5||tag==4&&(r.name!="Welt2"||r.StrassenNetz(n.mesh)))){
       o.layer=27;
       var netz=r.meshes[n.mesh];
       if(netz.isReadable&&netz.bounds.size.sqrMagnitude>.36f)
          o.AddComponent<MeshCollider>().sharedMesh=netz;
    }
    var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=r.stoff[n.mat];
    mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
    mr.shadowCastingMode=n.casts&&r.satz.materials[n.mat].tag!=7?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
    if(n.parent>=0&&nodes[n.parent].kind==10){
       var stil=new MaterialPropertyBlock();
       if(r.satz.materials[n.mat].tag==3)stil.SetVector("_Fire",new Vector4(1.05f,1.08f,1.08f,0));
       stil.SetVector("_Dye",new Vector4(.69f,.797f,.799f,1));mr.SetPropertyBlock(stil);
    }
    all.Add(mr);
   }
   if(n.kind==1)schnitte.Add(i);else if(n.kind>1)teile.Add(i);
  }
  if(r.name.StartsWith("Welt")){var fels=r.name=="Welt2"?Hain.FelsMeshIndizes():null;for(int i=0;i<r.meshes.Length;i++){var mesh=r.meshes[i];if(mesh.isReadable&&(fels==null||!fels.Contains(i)))mesh.UploadMeshData(true);}}
  // Keep the historical cue transforms for compatibility, never draw their proxy surfaces.
  if(hof)kopf=new Gastkopf(this,r.name=="Gast31");
  wurzel=knoten[0];netze=all.ToArray();if(r.vogel)sitz=new Vogelsitz(this);
 }
 Spiegel strahlen;
 public void Schatten(Spiegel welt){
   if(strahlen==welt)return;
   strahlen=welt;
   if(kopf!=null||welt==null||!daten.gast)return;
   int j=0;
   foreach(var o in daten.satz.objects)if(o.mesh>=0)welt.Gast(netze[j++],daten.farbton[o.mesh]);
 }
 public readonly Vogelsitz sitz;
 public float Fuss()=>sitz.Fuss();
 public void Zeige(bool on){if(ort&&ort.gameObject.activeSelf!=on)ort.gameObject.SetActive(on);}
 readonly float[] blumen={-1,-1,-1};
 float schlag=-1;
 public void Sicht(Vector3 p,Vector3 cam,bool hafen,Func<int,bool> open,bool gate,float dt,float time,int[] ringe=null,bool gewonnen=false,bool schulter=false){
  if(!hafen&&daten.name=="Welt0"){
    float schwingen=open(9)?.17f:.036f;
    schlag=schlag<0?schwingen:Mathf.Lerp(schlag,schwingen,1-Mathf.Exp(-2*dt));
    for(int j=0;j<3;j++){
       float ziel=open(10+j)?1:0;
       blumen[j]=blumen[j]<0?ziel:Mathf.Lerp(blumen[j],ziel,1-Mathf.Exp(-dt*3.23f));
    }
  }
  Vector3 dir=cam-p;dir.y=0;float len=Mathf.Max(.22f,dir.magnitude);dir/=len;
  var list=daten.satz.objects;
  foreach(int i in schnitte){
   var c=list[i].cut;float x=c[0]-p.x,z=-c[2]-p.z,a=x*dir.x+z*dir.z,b=Mathf.Abs(x*dir.z-z*dir.x);
   float r=c[4],cut=r*(hafen?1.09f:1.21f)+1.55f+Mathf.Min(1.48f,a*.132f);
   bool visible=schulter||b>cut||a<.2f||c[3]+c[1]+1.64f<p.y+(cam.y-p.y)*Mathf.Max(0,a-r*.7f)/len||a>len+r;
   if(knoten[i].gameObject.activeSelf!=visible)knoten[i].gameObject.SetActive(visible);
  }
  foreach(int i in teile){
   var n=list[i];var target=knoten[i];
   if(n.kind==2){
    var v=Daten.V(n.v);if(gate)v.y-=hafen?6.46f:4.7f;
    target.localPosition=Vector3.Lerp(target.localPosition,v,1-Mathf.Exp(-3*dt));
   }
   if(n.kind==3)target.localRotation=Quaternion.Slerp(target.localRotation,Daten.Q(n.v,3)*Quaternion.Euler(open(n.key)?98:0,0,0),1-Mathf.Exp(-6*dt));
   if(n.kind==6){
    var a=n.cut;float phase=1.39f*time+a[3];
    // XYZ rotation of the hull in source space. Convert south to Unity -Z.
    float pitch=-.031f*Mathf.Sin(phase*1.138f);
    float yaw=-(a[2]+.051f*Mathf.Sin(.443f*phase));
    float roll=.063f*Mathf.Cos(phase);
    var q=Quaternion.AngleAxis(pitch*Mathf.Rad2Deg,Vector3.right)
         *Quaternion.AngleAxis(yaw*Mathf.Rad2Deg,Vector3.up)
         *Quaternion.AngleAxis(roll*Mathf.Rad2Deg,Vector3.forward);
    var v=new Vector3(a[0]+.155f*Mathf.Cos(phase*.31f),
        Gebiet.Pegel(time)+.064f*Mathf.Sin(phase+.65f),-a[1]-.12f*Mathf.Sin(phase*.321f));
    target.SetLocalPositionAndRotation(v,q);
   }
   if(n.kind==8){
      if(target.gameObject.activeSelf==open(n.key))target.gameObject.SetActive(!open(n.key));
   }
   if(n.kind==9)target.localRotation=Quaternion.Euler(-Mathf.Sin(time*(1.857f+n.key*.311f)+n.key)*schlag*Mathf.Rad2Deg,0,0);
   if(n.kind==10){
      float a=blumen[n.key-10],s=.37f+.83f*a;
      target.localScale=new Vector3(s,1.47f-.47f*a,s);
      target.localRotation=Quaternion.Euler(0,-(a*1.7f+.091f*Mathf.Sin(time*1.11f+n.key))*Mathf.Rad2Deg,0);
      var quelle=target.parent.position;
      foreach(var l in daten.satz.lights)if(Mathf.Abs(l.x-quelle.x)<.003f&&Mathf.Abs(l.z+quelle.z)<.003f)
         l.power=.818f+1.013f*a+.144f*Mathf.Sin(time*3.71f+n.key);
   }
   if(n.kind==11)target.localPosition=Vector3.up*(-.12f+.128f*blumen[n.key-10]);
   if(n.kind==12)target.localRotation=Quaternion.Euler(0,90f*(ringe==null?0:ringe[n.key]),0);
   if(n.kind==13)target.SetLocalPositionAndRotation(Vector3.up*(1.61f+.083f*Mathf.Sin(2*time)),Quaternion.Euler(0,-54.258f*time,0));
   if(n.kind==14){
      target.localRotation=Quaternion.AngleAxis(-(n.key==6?time*.691f:.178f)*Mathf.Rad2Deg,Vector3.up)
         *Quaternion.AngleAxis(time*(n.key==6?-.432f:gewonnen?.541f:.07f)*Mathf.Rad2Deg,Vector3.forward);
   }
   if(n.kind==15){
      var a=n.cut;float k=Mathf.Repeat(time*1.976f+a[4],1),r=.379f+.272f*Mathf.Sqrt(k);
      target.localPosition=new Vector3(a[0]+Mathf.Sin(a[2])*r,a[3]+1.213f-.814f*k*k,-a[1]-Mathf.Cos(a[2])*r);
   }
   if(n.kind==16){
      var v=Daten.V(n.v);v.y=n.cut[0]+.16f*Mathf.Sin(time*2.6f+v.x);
      target.SetLocalPositionAndRotation(v,Quaternion.Euler(0,-56.437f*time,0));
   }
   if(n.kind==4)target.localRotation=Quaternion.Euler(0,-time*(open(13)?153:8),0);
  }
  glut?.Sicht();
 }
 string lastVerb="";float mix;
 public void Spiele(string verb,float time,float dt=1,bool loop=true){
  long uhr=Figurzeit.Los(),u=uhr;HaltungLoesen();sitz?.Roh();
  var clip=daten.Animation(verb);float f=(clip.count-1)*(loop?Mathf.Repeat(time,clip.duration):Mathf.Clamp(time,0,clip.duration))/clip.duration;
  int i=Mathf.Min(clip.count-2,(int)f),sz=knoten.Length*10;
  float t=f-i;var data=clip.keys;
  if(lastVerb!=verb){mix=0;lastVerb=verb;}
  mix+=dt;float smooth=mix>=.19f?1:1-Mathf.Exp(-Mathf.Max(21,101*mix)*dt);
  for(int j=0;j<knoten.Length;j++){
   var tr=knoten[j];int a=i*sz+j*10,b=a+sz;
   var p=Vector3.LerpUnclamped(Daten.V(data,a),Daten.V(data,b),t);
   var r=Quaternion.SlerpUnclamped(Daten.Q(data,a+3),Daten.Q(data,b+3),t);
   if(smooth<1){p=Vector3.Lerp(tr.localPosition,p,smooth);r=Quaternion.Slerp(tr.localRotation,r,smooth);}
   tr.SetLocalPositionAndRotation(p,r);tr.localScale=Vector3.LerpUnclamped(Daten.V(data,a+7),Daten.V(data,b+7),t);
  }
  sitz?.Lage(verb,time);Figurzeit.Bis("C altes Knotengeruest",u);kopf?.Spiele(verb,time,dt);Figurzeit.Figur(ort,uhr);
 }
 public void Dispose(){if(ort&&strahlen!=null)strahlen.Vergiss(ort);strahlen=null;kopf?.Dispose();if(ort)Daten.Entferne(ort.gameObject);}
}
}
