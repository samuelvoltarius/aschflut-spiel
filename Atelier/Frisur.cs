using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace Aschflut {
// Full groom rendered at up to 65 samples. Dynamics in BewegungsKamm.cs.
public sealed partial class Frisur:IDisposable {
 [Serializable] public sealed class Datenblatt {
  [Serializable]public sealed class Partie{public int n,samples,id;}
  public Partie[] layers;public int extent;
 }
 readonly Datenblatt schnitt;
 readonly GraphicsBuffer[] indizes=new GraphicsBuffer[4];
 readonly MaterialPropertyBlock[] teile=new MaterialPropertyBlock[4];
 readonly Texture3D tiefe;
 internal int pruefmaske=-1;
 public float dichte=1;
 readonly Spielerin person;
 readonly Gastkopf gast;
 Skelett Rig=>person?.rig??gast.hof.r;
 Transform Ort=>person?.ort??gast.hof.figur;
 bool Studio=>person?.studio??gast.atelier;
 bool RTX=>person?.rtx??gast.ray;
 Klima Feuchte=>person?.klima??gast.klima;
 Wetter Wetter=>person?.wetter??gast.wetter;
 float Massstab=>person!=null?Rig.KopfMass:1;
 
 readonly Camera cam;
 readonly Material mat;
 ComputeShader sim;
 readonly GraphicsBuffer punkte,reflexe;
 readonly CommandBuffer zeichne;
 Vector3 vorher;
 bool initial,nahLicht;
 public readonly int n,wahl;
 public int menge;
 public int stufe=1;
 float stepZeit;
 
 ComputeShader ray;
 public Frisur(Spielerin held,int index,Camera auge,Gastkopf gast=null){
  this.gast=gast;if(gast!=null&&!gast.meer)pruefmaske=7;
  wahl=index;person=held;cam=auge;
  mat=new Material(Daten.Effekt("Haar")){name="Haar · "+Daten.Namen[index]};
  schnitt=JsonUtility.FromJson<Datenblatt>(System.IO.File.ReadAllText(Mass.Pfad("Frisur"+index+".json")));
  byte[] pixels=System.IO.File.ReadAllBytes(Mass.Pfad("Volumen"+index+".bin"));
  int dim=schnitt.extent;
  tiefe=new Texture3D(dim,dim,dim,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  tiefe.SetPixelData(pixels,0);tiefe.Apply(false,true);
  mat.SetTexture("_Dichtefeld",tiefe);
  for(int m=0;m<indizes.Length;m++){
   int sz=64>>m;int[] list=new int[sz*6];
   for(int a=0;a<sz;a++){
    int j=2*a,b=a*6;
    list[b]=j;list[b+1]=j+1;list[b+2]=list[b+4]=j+3;list[b+3]=j;list[b+5]=j+2;
   }
   var ix=indizes[m]=new GraphicsBuffer(GraphicsBuffer.Target.Index,list.Length,4);ix.SetData(list);
   teile[m]=new MaterialPropertyBlock();
  }
  var raw=System.IO.File.ReadAllBytes(Mass.Pfad("Fasern"+index+".bin"));
  uint[] roh=new uint[raw.Length/4];Buffer.BlockCopy(raw,0,roh,0,raw.Length);
  n=roh.Length/135;
  if(n!=Mass.Lade(index).fibres)throw new InvalidOperationException("Groom unvollständig");
  if(Ablauf.Test)Ablauf.Log($"Frisur {index} / {n} × 65 / Lichtfeld {dim}³");
  punkte=new GraphicsBuffer(GraphicsBuffer.Target.Structured,roh.Length,4);
  punkte.SetData(roh);
  Kaemmen();Leitlinie(roh);AnsatzProbe(roh);
  reflexe=new GraphicsBuffer(GraphicsBuffer.Target.Structured,n,16);
  mat.SetBuffer("_Kurven",punkte);mat.SetBuffer("_Reflexe",reflexe);
  mat.SetVector("_Farbe",person!=null?person.Haarton:Spielerin.HaarFarbe(0));mat.SetInt("_Id",person?.id??(gast.meer?4:3));
  if(person?.gestalt!=null)Farbton(person.gestalt);
  mat.SetVector("_Wurzel",Daten.V(Mass.Lade(index).rest,Mass.Lade(index).nr["head"]*3));
  zeichne=new CommandBuffer{name="Einzelsträhnen · "+Daten.Namen[index]};
  cam.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,zeichne);
  Camera.onPreCull+=Sicht;
  Tick(0);
 }
 // Pigment so geeicht, dass die blonde Vorlage ihre eigene Farbangabe ergibt.
 public void Farbton(Eigenfigur g){var c=person.Haarton;mat.SetVector("_Farbe",c);mat.SetVector("_Eigenpigment",new Vector4(c.r*12.3f,c.g*23,c.b*34,g!=null&&g.haar>0?1:0));}
 // Eigene Haarfarbe eines Gasts. Ohne Kapuze (kapuze=false) legt sich der Knoten nicht flach an.
 // Die losen hellen Schläfenlocken (Lage 2) gehören zu Vesper und fallen hier weg.
 bool gesteckt;
 // Vespers Vorlage endet in einem Schwanz, ohne ihn bleibt am Hinterkopf ein offener Ansatz. Jede achte Faser wird hier
 // zum gewickelten Knoten, jede vierte des Oberkopfs schließt den Scheitel nach hinten. Der Knoten schwingt nicht (Anteil 0).
 void Hochstecken(){
  if(gesteckt||wahl!=0)return;gesteckt=true;int k=schnitt.layers[0].n+schnitt.layers[1].n,eins=schnitt.layers[0].n;var a=new uint[k*135];punkte.GetData(a,0,0,a.Length);
  System.Threading.Tasks.Parallel.For(0,k,i=>{
   int b=i*135+5;uint z=(uint)i*2654435761u;float Zufall(){z^=z<<13;z^=z>>17;z^=z<<5;return (z&0xffffff)/16777216f;}Zufall();
   Vector3 P(int j){uint u=a[b+2*j];return new Vector3(Mathf.HalfToFloat((ushort)u),Mathf.HalfToFloat((ushort)(u>>16)),Mathf.HalfToFloat((ushort)a[b+2*j+1]));}
   void Setze(int j,Vector3 v,bool fest){uint r=a[b+2*j+1];a[b+2*j]=Mathf.FloatToHalf(v.x)|(uint)Mathf.FloatToHalf(v.y)<<16;a[b+2*j+1]=Mathf.FloatToHalf(v.z)|(fest?0:r&0xffff0000);}
   if(i<eins&&i%8==0){
    float rad=Mathf.Pow(Zufall(),.38f),psi=Zufall()*6.283f,vers=Zufall()*.05f,wild=1+.10f*(Zufall()-.5f);
    for(int j=0;j<65;j++){float t=j/64f,h=Mathf.Clamp01(t+vers*(1-t)),w=1.15f+11.3f*h,R=Mathf.Lerp(24,5,Mathf.Pow(h,1.15f))*wild,d=Mathf.Lerp(14,11,h)*rad*Mathf.Lerp(.35f,1,Mathf.SmoothStep(0,1,t*9))*Mathf.Lerp(1,.4f,Mathf.SmoothStep(0,1,(t-.9f)*10)),q=psi+5.5f*h;
     var v=new Vector3(-5+(R+d*Mathf.Cos(q))*Mathf.Cos(w),2+(R+d*Mathf.Cos(q))*Mathf.Sin(w)*.93f,-103-9*h+d*Mathf.Sin(q));Setze(j,v,true);}
    return;
   }
   var m=P(26);bool oben=i<eins&&i%4==2&&Mathf.Abs(m.x)<36&&m.y>25&&m.z<92;float f=.6f*(Zufall()-.5f);
   for(int j=0;j<65;j++){var v=P(j);bool neu=false;
    if(oben){v.x*=Mathf.Lerp(f,1,Mathf.SmoothStep(0,1,(v.z-72)/34));neu=true;}
    if(v.y>137){v.y=137+(v.y-137)*.4f;neu=true;}
    if(neu)Setze(j,v,false);}
  });
  punkte.SetData(a,0,0,a.Length);
 }
 internal void Farbton(Color c,bool kapuze=true){Hochstecken();pruefmaske&=~4;mat.SetVector("_Farbe",c);mat.SetVector("_Eigenpigment",new Vector4(c.r*12.3f,c.g*23,c.b*34,1));mat.SetInt("_Id",kapuze?3:0);}
 public Matrix4x4 Rahmen=>Matrix4x4.TRS(Rig.Kopf,Rig.KopfQ,Ort.lossyScale*Massstab)*Matrix4x4.Translate(-Daten.V(Mass.Lade(wahl).rest,Mass.Lade(wahl).nr["head"]*3));
 public void Strahlen(RayTracingAccelerationStructure scene,Vector3 sun,CommandBuffer plan=null){
  if(!RTX||scene==null||!Ort.gameObject.activeInHierarchy)return;
  nahLicht=Studio||Vector3.Distance(cam.transform.position,Rig.Kopf)<10.7f;
  if(!nahLicht)return;
  if(!ray){
   var src=Resources.Load<ComputeShader>("Shader/StrandLicht");if(!src)return;
   ray=UnityEngine.Object.Instantiate(src);
   ray.SetBuffer(0,"_Kurven",punkte);ray.SetBuffer(0,"_Reflexe",reflexe);
   ray.SetInt("_Zahl",n);ray.SetInt("_Gebunden",fest);
  }
  ray.SetBuffer(0,"_Ketten",Anzeige);
  ray.SetRayTracingAccelerationStructure(0,"_Saal",scene);
  ray.SetMatrix("_Matrix",Rahmen);
  ray.SetVector("_Auge",cam.transform.position);ray.SetVector("_Sonne",sun);
  if(plan!=null)plan.DispatchCompute(ray,0,(n+63)/64,1,1);else ray.Dispatch(0,(n+63)/64,1,1);
 }
 internal void Form(float an)=>mat.SetFloat("_Form",an);
 void Sicht(Camera kamera){
  if(kamera!=cam)return;
  zeichne.Clear();menge=0;if(!Messstufen.An("haar"))return;
  if(gast!=null&&(!gast.haut||!gast.haut.enabled||(kamera.cullingMask&(1<<gast.haut.gameObject.layer))==0))return;
  if(!Ort||!Ort.gameObject.activeInHierarchy)return;
  if(!initial&&pruefmaske!=0)Tick(0); // gerade erst wieder im Bild
  float dist=Vector3.Distance(cam.transform.position,Rig.Kopf)/Mathf.Max(.12f,Ort.lossyScale.y);
  float span=2*dist*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
  float st(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,span));
  if(pruefmaske!=0){
    if(person!=null)person.flaum?.Zeichne(person,zeichne,span);
    else gast.flaum?.Zeichne(Rig,zeichne,span,1);
  }
  int slot=span<.959f?0:span<5.12f?1:span<10.72f?2:3;
  slot=Mathf.Clamp(slot+(stufe==0?1:0),0,3);
  float lod=1-.35f*st(.527f,.996f)-.307f*st(.996f,1.654f)-.168f*st(1.975f,3.319f)-.102f*st(3.319f,5.698f)-.037f*st(5.698f,9.163f);
  if(stufe==0)lod*=.516f;
  else if(stufe==2)lod=Mathf.Min(1,lod*1.534f);
  mat.SetInt("_Segmente",64>>slot);mat.SetMatrix("_Matrix",Rahmen);
  mat.SetVector("_Senge",person?.schaden?.Haarstand??Vector4.zero);
  mat.SetFloat("_Reif",Feuchte.eis);mat.SetTexture("_Niederschlag",Feuchte.film);
  mat.SetFloat("_Feucht",Feuchte.haar);mat.SetFloat("_Gross",Ort.lossyScale.y);
  mat.SetInt("_RTAn",ray&&RTX&&nahLicht?1:0);mat.SetFloat("_Atelier",Studio?1:0);
  for(int pass=0;pass<2;pass++){
   int offset=0;
   foreach(var layer in schnitt.layers){
    bool fein=layer.id==1||layer.id==2;
    if(fein==(pass==1)&&(pruefmaske&(1<<layer.id))!=0){
     var block=teile[layer.id];
     block.SetFloat("_Erster",offset);block.SetFloat("_Lage",layer.id);
     float teil=lod;
     if(fein){
      float boden=Mathf.Max(.32f,lod);
      teil=Studio?boden:Mathf.Lerp(boden,lod,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,3.12f,span)));
     }
     block.SetFloat("_Dichte",teil);
     int m=Mathf.Clamp(Mathf.CeilToInt(layer.n*dichte*teil),1,layer.n);
     zeichne.DrawProcedural(indizes[slot],Matrix4x4.identity,mat,pass,MeshTopology.Triangles,indizes[slot].count,m,block);
     menge+=m;
    }
    offset+=layer.n;
   }
  }
 }
 public void Dispose(){
  TrenneEnden();Camera.onPreCull-=Sicht;
  if(cam)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha,zeichne);
  foreach(var ix in indizes)ix.Dispose();Daten.Entferne(tiefe);
  zeichne.Release();punkte.Dispose();EntferneKamm();reflexe.Dispose();
  Daten.Entferne(mat);Daten.Entferne(sim);Daten.Entferne(ray);
 }
}
}
