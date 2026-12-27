using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Aschflut {
// The static granite and its camera colliders live in Welt2. Only water, spray
// and close/far sound sources belong to this short-lived chapter object.
public sealed class Kaskade : IDisposable {
 const int Kachel=384;
 static readonly int Strom=Shader.PropertyToID("_Strom"),Luft=Shader.PropertyToID("_Fallwind");
 readonly Mesh[] netze=new Mesh[4];
 readonly Quelle[] quellen=new Quelle[4];
 static readonly int Abfluss=Shader.PropertyToID("_Abfluss");
 readonly Material[] stoff=new Material[2];
 // Per fall: Wehrfall, Sturmfall. Each has its own travel time and flow state.
 readonly Renderer[] bilder=new Renderer[4];
 readonly float[] fPegel=new float[2],fTempo=new float[2],fBreite=new float[2],fGischt=new float[2];
 readonly double[] fLauf=new double[2];
 readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 GameObject wurzel;
 Texture2D wirbel;
 double lauf;
 float zustrom,frost;
 bool aktiv,beendet;
 // Normalized discharge, relative speed and width (1 = dry original) of the strongest fall.
 internal float Pegel{get;private set;}
 internal float Tempo{get;private set;}=1;
 internal float Breite{get;private set;}=1;

 sealed class Quelle {
    readonly Vector3 ort;
    public Vector3 Ort=>ort;
    readonly AudioSource ton;
    readonly AudioLowPassFilter luft;
    readonly bool nah,hoch;
    bool spielt,wartet;
    float pegel;
    public Quelle(Transform parent,AudioClip clip,Vector3 position,bool nah,bool hoch){
       this.ort=position;this.nah=nah;this.hoch=hoch;
       var obj=Daten.Gruppe(nah?"Gischt am Ufer":"Rauschen an der Stufe",parent);
       obj.transform.position=position;
       ton=obj.AddComponent<AudioSource>();ton.playOnAwake=false;
       ton.loop=true;ton.dopplerLevel=0;ton.volume=0;
       // The same shoulder camera controls azimuth, muffling and attenuation.
       // Avoid a second distance curve from a listener at the world origin.
       ton.spatialBlend=0;ton.priority=nah?186:176;
       ton.pitch=hoch?(nah?.946f:.889f):(nah?1.062f:1.021f);
       ton.clip=clip;
       luft=obj.AddComponent<AudioLowPassFilter>();
       luft.lowpassResonanceQ=1;
    }
    public void Tick(Camera cam,float dt,float laut,float nass,float kalt){
       if(!cam||laut<=0||dt<=0){
          if(spielt&&!wartet){ton.Pause();wartet=true;}
          // Pausing keeps the level for a seamless return; muting fades in again.
          if(laut<=0)pegel=0;
          ton.volume=0;
          return;
       }
       var blick=cam.transform;
       var r=ort-blick.position;
       float d=r.magnitude;
       float breite=nah?(hoch?7.3f:5.7f):(hoch?18f:11.4f);
       float a=d/breite;
       float fern=1-SmoothStep(0,1,InverseLerp(2.48f,3.54f,a));
       if(fern==0&&pegel<.0004f){
          if(spielt){ton.Stop();spielt=wartet=false;}
          return;
       }
       float hinten=Clamp01(-Vector3.Dot(r,blick.forward)/Max(1,d));
       float max=nah?.258f:hoch?.247f:.215f;
       float ziel=max*fern*(1+.19f*nass-.19f*kalt)*(1-.18f*hinten)/(1+a*a);
       pegel=Lerp(pegel,ziel,1-Exp(-dt*5.2f));
       float glanz=(1-.31f*hinten)*(1-.33f*kalt)/(1+.57f*a*a);
       float pan=(nah?.81f:.638f)*Vector3.Dot(r,blick.right)/Max(d,nah?2.45f:4.7f);
       float e=spielt&&!wartet?1-Exp(-dt*13):1;
       luft.cutoffFrequency=Lerp(luft.cutoffFrequency,549+(nah?11900:7510)*glanz,e);
       ton.panStereo=Lerp(ton.panStereo,pan,e);
       ton.volume=pegel*laut;
       if(wartet){ton.UnPause();wartet=false;}
       if(!spielt&&ton.clip.loadState==AudioDataLoadState.Loaded){
          ton.timeSamples=FloorToInt(ton.clip.samples*(hoch?.53f:.12f));
          ton.Play();spielt=true;
       }
    }
    public void Ende(){if(ton)ton.Stop();}
 }

 static AudioClip Laden(string name){
    var clip=Resources.Load<AudioClip>("Audio/Kaskade"+name);
    if(!clip)throw new InvalidDataException("Wasserklang fehlt · "+name);
    if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
    return clip;
 }
 public Kaskade(Fahrt f,Transform parent){
    if(f==null||f.g==null||!f.g.Bruch)return;
    try{
       var daten=Resources.Load<TextAsset>("Shader/KaskadeFluss");
       if(!daten)throw new InvalidDataException("KaskadeFluss fehlt");
       using var reader=new BinaryReader(new MemoryStream(daten.bytes,false));
       if(reader.ReadUInt32()!=0x32524657)throw new InvalidDataException("Format der Wasserläufe");
       wirbel=new Texture2D(Kachel,Kachel,TextureFormat.RGBA32,true,true){
          name="Strömung und Blasensäume",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
       wirbel.SetPixelData(reader.ReadBytes(Kachel*Kachel*4),0);
       wirbel.Apply(true,true);
       for(int i=0;i<2;i++){
          stoff[i]=new Material(Daten.Effekt(i==0?"Kaskade":"KaskadeSpruehen"));
          stoff[i].SetTexture("_Wirbel",wirbel);
       }
       wurzel=Daten.Gruppe("Zuflüsse des Sturmweihers",parent);
       var fern=Laden("Tosend");var nah=Laden("Kiesel");
       Vector3 Ort()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
       for(int i=0;i<2;i++){
          var o=Daten.Gruppe(i==0?"Wehrfall":"Sturmfall",wurzel.transform);
          quellen[2*i]=new Quelle(o.transform,fern,Ort(),false,i>0);
          quellen[2*i+1]=new Quelle(o.transform,nah,Ort(),true,i>0);
          for(int k=0;k<2;k++)Netz(reader,o.transform,2*i+k,k);
       }
       if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Länge der Wasserläufe");
    }catch{Dispose();throw;}
 }
 void Netz(BinaryReader reader,Transform parent,int slot,int art){
    int n=reader.ReadInt32(),m=reader.ReadInt32();
    if(n<4||n>65534||m<6||m>500000||m%3!=0)throw new InvalidDataException("Wassergeometrie");
    var name=art==0?"Stromschnellen":"Sprühnebel";
    var mesh=netze[slot]=new Mesh{name=name};
    mesh.SetVertexBufferParams(n,new VertexAttributeDescriptor(VertexAttribute.Position),
       new VertexAttributeDescriptor(VertexAttribute.Normal),
       new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
       new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
    mesh.SetVertexBufferData(reader.ReadBytes(n*56),0,0,n*56,0,MeshUpdateFlags.DontRecalculateBounds);
    var indices=new ushort[m];
    Buffer.BlockCopy(reader.ReadBytes(m*2),0,indices,0,m*2);
    mesh.SetIndices(indices,MeshTopology.Triangles,0,true);
    var bounds=mesh.bounds;
    // Includes the widest/thickest flow (Breite 1.75, Pegel 1) and faster spray.
    bounds.Expand(art==0?3.4f:24f);
    mesh.bounds=bounds;
    mesh.UploadMeshData(true);
    var o=Daten.Gruppe(name,parent);o.layer=27;
    o.AddComponent<MeshFilter>().sharedMesh=mesh;
    var bild=o.AddComponent<MeshRenderer>();bild.sharedMaterial=stoff[art];
    bilder[slot]=bild;
    bild.shadowCastingMode=ShadowCastingMode.Off;
    bild.receiveShadows=art==0;
    bild.lightProbeUsage=LightProbeUsage.Off;bild.reflectionProbeUsage=ReflectionProbeUsage.Off;
 }
 public void Tick(Camera cam,float dt,float zeit,float lautstaerke,float regen,float schnee){
    if(beendet||!wurzel)return;
    dt=Clamp(dt,0,.2f);
    if(!aktiv||dt>0){
       float eintrag=Clamp01(regen),kalt=Clamp01(schnee);
       if(!aktiv){
          lauf=Repeat(zeit,2048f);zustrom=eintrag;frost=kalt;aktiv=true;
          for(int i=0;i<2;i++){
             fLauf[i]=lauf;
             Ziel(i,out fPegel[i],out fTempo[i],out fBreite[i],out fGischt[i]);
          }
       }else{
          // Rain builds up in the feeder before the foam intensifies. Integrate
          // velocity so a change in discharge never jumps the texture forward.
          zustrom=Lerp(zustrom,eintrag,1-Exp(-dt*(eintrag>zustrom?.316f:.108f)));
          frost=Lerp(frost,kalt,1-Exp(-dt*.213f));
          lauf+=dt*(1+.185*zustrom-.091*frost);
          for(int i=0;i<2;i++){
             Ziel(i,out float p,out float t,out float b,out float g);
             // Flow rises quickly with new runoff, recedes slowly; frost chokes
             // the rise and drains the channel faster.
             float auf=1-.6f*frost,ab=1+2f*frost;
             fPegel[i]=Folge(fPegel[i],p,dt,.42f*auf,.045f*ab);
             fTempo[i]=Folge(fTempo[i],t,dt,.6f*auf,.12f*ab);
             fBreite[i]=Folge(fBreite[i],b,dt,.3f*auf,.06f*ab);
             fGischt[i]=Folge(fGischt[i],g,dt,.5f*auf,.2f*ab);
             fLauf[i]=(fLauf[i]+dt*fTempo[i]*(1-.091*frost))%2048.0;
          }
       }
       var stand=new Vector4((float)lauf,zustrom,frost,eintrag);
       var wind=Shader.GetGlobalVector("_Talwind");
       foreach(var m in stoff){m.SetVector(Strom,stand);m.SetVector(Luft,wind);}
       float pm=0,tm=1,bm=1;
       for(int i=0;i<2;i++){
          block.Clear();
          block.SetVector(Strom,new Vector4((float)fLauf[i],zustrom,frost,eintrag));
          block.SetVector(Abfluss,new Vector4(fPegel[i],fTempo[i],fBreite[i],fGischt[i]));
          for(int k=0;k<2;k++)if(bilder[2*i+k])bilder[2*i+k].SetPropertyBlock(block);
          if(fPegel[i]>=pm){pm=fPegel[i];tm=fTempo[i];bm=fBreite[i];}
       }
       Pegel=pm;Tempo=tm;Breite=bm;
    }
    float laut=Clamp01(lautstaerke);
    for(int i=0;i<quellen.Length;i++){
       if(quellen[i]==null)continue;
       float f=fPegel[i/2];
       // Heavier discharge roars louder; the dry original keeps nass = zustrom.
       quellen[i].Tick(cam,dt,laut,zustrom+.9f*f,frost);
    }
 }
 static float Folge(float ist,float ziel,float dt,float auf,float ab)=>
    Lerp(ist,ziel,1-Exp(-dt*(ziel>ist?auf:ab)));
 // Local measure from the ground water field at both sources of one fall.
 void Ziel(int fall,out float pegel,out float tempo,out float breite,out float gischt){
    float tiefe=0,fahrt=0,w=0;
    for(int k=0;k<2;k++){
       var q=quellen[2*fall+k];
       if(q==null)continue;
       var s=Bodenwetter.AbflussAmOrt(q.Ort);
       float v=Sqrt(s.y*s.y+s.z*s.z);
       // Discharge per metre width: depth (m) times velocity, floor for ponds.
       if(s.x*(v+.2f)>tiefe*(fahrt+.2f)){tiefe=s.x;fahrt=v;}
       w=Max(w,s.w);
    }
    float q2=tiefe*.001f*(fahrt+.2f);
    float abfluss=tiefe>0?1-Exp(-q2*8):0;
    pegel=Clamp01(abfluss+.45f*zustrom*(1-abfluss));
    pegel*=1-.4f*frost;
    tempo=1+(.3f*pegel+.2f*Clamp01(fahrt*.5f)*(abfluss>0?1:0))*(1-.3f*frost);
    breite=1+.55f*pegel+.2f*Clamp01(tiefe/150f);
    gischt=Clamp01(w*(.4f+.6f*pegel)+.25f*pegel*pegel);
 }
 public void Dispose(){
    if(beendet)return;
    beendet=true;
    foreach(var q in quellen)q?.Ende();
    Daten.Entferne(wurzel);
    foreach(var m in netze)Daten.Entferne(m);
    foreach(var m in stoff)Daten.Entferne(m);
    Daten.Entferne(wirbel);
 }
}
}
