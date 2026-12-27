using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Wolf und Bär: Netze aus Raubwild.bin (tools/raubwild/raubwild.py), je drei Stufen, dazu weiches Ausblenden in der Ferne.
sealed class Raubwildnetz {
 public int art,stufe;public Mesh mesh;public Vector3[] bind,ort;public Color32[] farbe;public string[] namen;public readonly Dictionary<string,int> nr=new Dictionary<string,int>();
 static byte[] Lies(BinaryReader f,int n){var b=f.ReadBytes(n);if(b.Length!=n)throw new EndOfStreamException("Raubwild");return b;}
 Raubwildnetz(BinaryReader f){
  art=f.ReadInt32();stufe=f.ReadInt32();int gelenke=f.ReadInt32(),n=f.ReadInt32(),ind=f.ReadInt32();
  if(art<0||art>1||stufe<0||stufe>2||gelenke<=0||gelenke>40||n<=0||n>65000||ind<=0||ind>600000||ind%3!=0)throw new InvalidDataException("Raubwild · Kopf");
  bind=new Vector3[gelenke];namen=new string[gelenke];var inverse=new Matrix4x4[gelenke];
  for(int i=0;i<gelenke;i++){namen[i]=f.ReadString();nr.Add(namen[i],i);bind[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());inverse[i]=Matrix4x4.Translate(-bind[i]);}
  var p=new float[3*n];Buffer.BlockCopy(Lies(f,12*n),0,p,0,12*n);var no=new short[3*n];Buffer.BlockCopy(Lies(f,6*n),0,no,0,6*n);var fa=Lies(f,4*n);
  var u=new float[2*n];Buffer.BlockCopy(Lies(f,8*n),0,u,0,8*n);var st=Lies(f,4*n);var ge=Lies(f,3*n);var ix=new ushort[ind];Buffer.BlockCopy(Lies(f,2*ind),0,ix,0,2*ind);
  ort=new Vector3[n];farbe=new Color32[n];var normal=new Vector3[n];var uv=new Vector2[n];var stoff=new Vector4[n];var gew=new BoneWeight[n];
  for(int i=0;i<n;i++){
   ort[i]=new Vector3(p[3*i],p[3*i+1],p[3*i+2]);normal[i]=new Vector3(no[3*i],no[3*i+1],no[3*i+2])*(1f/32767);uv[i]=new Vector2(u[2*i],u[2*i+1]);
   farbe[i]=new Color32(fa[4*i],fa[4*i+1],fa[4*i+2],fa[4*i+3]);stoff[i]=new Vector4(st[4*i],st[4*i+1]/255f,st[4*i+2]/255f,st[4*i+3]/255f);
   int a=ge[3*i],b=ge[3*i+1];float w=ge[3*i+2]/255f;if(a>=gelenke||b>=gelenke)throw new InvalidDataException("Raubwild · Gelenk");gew[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};
  }
  foreach(int i in ix)if(i>=n)throw new InvalidDataException("Raubwild · Fläche");
  mesh=new Mesh{name=(art==0?"Wolf":"Braunbär")+" · "+stufe};mesh.vertices=ort;mesh.normals=normal;mesh.colors32=farbe;mesh.uv=uv;mesh.SetUVs(1,stoff);mesh.bindposes=inverse;mesh.boneWeights=gew;
  mesh.SetIndices(ix,MeshTopology.Triangles,0,false);mesh.bounds=art==0?new Bounds(new Vector3(0,.55f,-.1f),new Vector3(1.4f,1.9f,2.8f)):new Bounds(new Vector3(0,.6f,-.15f),new Vector3(1.9f,2.3f,3.4f));
 }
 public static Raubwildnetz[] Lade(){
  var pfad=Daten.Pfad("Raubwild.bin");if(!File.Exists(pfad))return null;
  using var f=new BinaryReader(new MemoryStream(File.ReadAllBytes(pfad)));if(f.ReadInt32()!=0x31575241||f.ReadInt32()!=6)throw new InvalidDataException("Raubwild · Format");
  var satz=new Raubwildnetz[6];for(int i=0;i<6;i++){satz[i]=new Raubwildnetz(f);if(satz[i].art*3+satz[i].stufe!=i||satz[i].bind.Length!=satz[i-i%3].bind.Length)throw new InvalidDataException("Raubwild · Reihenfolge");}
  if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Raubwild · Dateiende");return satz;
 }
 // Eigene Zeichnung je Tier: Grundton, Sattel, Socken, Brustfleck und Narben aus der Saat des Tieres.
 public Mesh Eigen(int saat){
  uint z=(uint)saat|1;float Los(){z=unchecked(z*1664525u+1013904223u);return (z>>8)*(1f/16777216);}
  float hell=.8f+.36f*Los(),warm=Los()*.16f-.08f,sattel=.62f+.38f*Los(),socke=Los(),sockeHoch=(art==0?.14f:.12f)+.1f*Los();bool brust=Los()<.45f;int narben=Los()<.35f?2:Los()<.55f?1:0;
  var a=new Vector3[2];var b=new Vector3[2];
  for(int i=0;i<2;i++){
   float seite=Los()<.5f?-1:1;if(Los()<.4f){float y=nr.ContainsKey("kopf")?bind[nr["kopf"]].y:.86f;a[i]=new Vector3(seite*.05f,y+.02f,bind[nr["kopf"]].z-.12f);b[i]=a[i]+new Vector3(seite*.03f,-.055f,.05f+.03f*Los());}
   else{float g=art==0?.12f:.25f;a[i]=new Vector3(seite*g,bind[0].y+.03f+.08f*Los(),-.2f+.5f*Los());b[i]=a[i]+new Vector3(0,-.07f-.05f*Los(),.06f+.07f*Los());}
  }
  var neu=UnityEngine.Object.Instantiate(mesh);neu.name=mesh.name+" · eigen";var c=new Color32[farbe.Length];float rueck=bind[0].y+(art==0?.04f:.1f),vorn=bind[nr["brust"]].z;
  for(int i=0;i<c.Length;i++){
   var q=ort[i];var f=new Vector3(farbe[i].r,farbe[i].g,farbe[i].b);
   bool dunkel=f.x+f.y+f.z<120;if(!dunkel){
    f*=hell;f.x*=1+warm;f.z*=1-warm;f*=Lerp(1,sattel,SmoothStep(0,1,(q.y-rueck)*7)*SmoothStep(0,1,(q.z-vorn+.25f)*4));
    if(q.y<sockeHoch&&(socke<.25f||socke>.7f)){float t=SmoothStep(0,1,(sockeHoch-q.y)*16);f=Vector3.Lerp(f,socke<.25f?new Vector3(222,210,190):f*.42f,t*.85f);}
    if(brust){var d=q-new Vector3(0,rueck-.14f,vorn-.17f);float t=Clamp01(1.25f-d.magnitude/(art==0?.1f:.16f));f=Vector3.Lerp(f,new Vector3(226,212,188),t*.8f);}
    for(int j=0;j<narben;j++){var s=b[j]-a[j];float u=Clamp01(Vector3.Dot(q-a[j],s)/s.sqrMagnitude);var d=q-a[j]-u*s;d.x*=.25f;float t=Clamp01(1.6f-d.magnitude/(.009f+.004f*stufe));if(t>0)f=Vector3.Lerp(f,new Vector3(186,138,124),t);}
   }
   c[i]=new Color32((byte)Clamp(f.x,0,255),(byte)Clamp(f.y,0,255),(byte)Clamp(f.z,0,255),farbe[i].a);
  }
  neu.colors32=c;return neu;
 }
}
// Haltung aus den weichen Werten des Tieres. Gelenknamen wie in der Datei, Nase in −Z.
sealed class Raubwildpose {
 public readonly Vector3[] p;public readonly Quaternion[] q;public Quaternion dreh;readonly Vector3[] bind;readonly int rumpf,brust,hals,kopf,kiefer,rute0,rute1;readonly int[] ohr,bein;readonly bool baer;Gebiet g;Grosstier t;float y0;
 public Raubwildpose(Raubwildnetz n){
  bind=n.bind;baer=n.art==1;p=new Vector3[bind.Length];q=new Quaternion[bind.Length];int N(string s)=>n.nr[s];rumpf=N("rumpf");brust=N("brust");hals=N("hals");kopf=N("kopf");kiefer=N("kiefer");rute0=N("rute0");rute1=N("rute1");
  ohr=new[]{N("ohrL"),N("ohrR")};bein=new[]{N("vorL0"),N("vorR0"),N("hinterL0"),N("hinterR0")};
 }
 static Quaternion D(float x,float y,float z)=>Quaternion.Euler(x,y,z);
 Vector3 Punkt(int i,Vector3 v)=>p[i]+q[i]*(v-bind[i]);
 void Gelenk(int kind,int vater,Quaternion d){p[kind]=Punkt(vater,bind[kind]);q[kind]=q[vater]*d;}
 float Boden(Vector3 l){var o=dreh*(l*t.mass);return (g.Hoehe(t.ort+new Vector2(o.x,-o.z))-y0)/t.mass;}
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 // Schrittweite wächst mit dem Tempo; ab Trab laufen die Diagonalen, im Galopp Vorder- und Hinterläufe paarweise.
 public static float Schrittweite(float v,bool baer)=>(baer?1.05f:.86f)*Lerp(1,2.5f,S(1.2f,6.5f,v));
 [NonSerialized]float phase,vorLauf=-1;
 public void Stelle(Grosstier tier,Gebiet gebiet,float dt){
  t=tier;g=gebiet;y0=g.Hoehe(t.ort);dreh=D(0,-t.winkel*Rad2Deg,0);float z=t.zeit,v=t.tempo/t.mass,L=S(0,1,t.liegen),F=S(0,1,t.fressen),H=S(0,1,t.heben),W=S(0,1,t.drohen),geh=Clamp01(v/.35f)*(1-L);
  if(vorLauf<0||t.lauf<vorLauf)vorLauf=t.lauf;float weite=Schrittweite(v,baer);phase+=(t.lauf-vorLauf)/t.mass/weite;phase-=Floor(phase);vorLauf=t.lauf;
  float trab=S(1.7f,2.6f,v),galopp=S(4f,5.4f,v),anteil=Lerp(Lerp(.64f,.5f,trab),.32f,galopp);
  // Biss und Hieb: ausholen (A), zuschlagen (K, Treffer bei u = .44), zurück. Ruf (R): Kopf hoch, Fang auf.
  float u0=t.bissZeit>0?1-t.bissZeit/t.bissDauer:0,A=t.bissZeit>0?S(0,.2f,u0)*(1-S(.24f,.42f,u0)):0,K=t.bissZeit>0?S(.24f,.44f,u0)*(1-S(.55f,1,u0)):0;
  float u1=t.rufZeit>0?1-t.rufZeit/t.rufDauer:0,R=t.rufZeit>0?S(0,.16f,u1)*(1-S(.8f,1,u1))*(1-L):0,hink=t.hinken*geh;
  float atem=Sin(z*(L>.5f?1.3f:2.1f)),wippe=Sin(phase*4*PI)*.012f*geh*(1+trab),bogen=Sin(phase*2*PI)*galopp*geh;
  float hv=Boden(Vector3.back*.3f),hh=Boden(Vector3.forward*.3f),hr=Boden(Vector3.right*.16f),hl=Boden(Vector3.left*.16f);
  float nick=Clamp(Atan((hv-hh)/.6f)*Rad2Deg,-26,26),roll=Clamp(Atan((hr-hl)/.32f)*Rad2Deg,-18,18)*(baer?.6f:.7f);
  float tief=baer?.33f:.41f;
  p[rumpf]=bind[rumpf]+new Vector3(0,(hv+hh)*.5f-tief*L-.05f*F+wippe+.003f*atem+.03f*bogen-.015f*trab*geh+(baer?.07f:.0f)*A-.02f*K-.025f*hink*Max(0,Sin(phase*2*PI)),(baer?.05f:.07f)*A-(baer?.14f:.2f)*K);
  // Positiv um X hebt die Nase.
  q[rumpf]=D(nick-7f*F+6*bogen+(baer?5f*W+13*A+3*K+6*R:-2*W-4*A+3*K+3*R),0,roll+5*L*(baer?.6f:1)+(baer?3.2f:1.2f)*geh*(1-galopp)*Sin(phase*2*PI));
  Gelenk(brust,rumpf,D(-8*F-7*bogen+.6f*atem,(baer?3:1.6f)*geh*Sin(phase*2*PI+1),0));
  float schau=(1-F)*(1-geh)*(9*Sin(z*.43f)+7*Sin(z*.91f+1.3f))*(1-.8f*Max(H,W));
  Gelenk(hals,brust,D(-(baer?44:58)*F+16*H-12*W*(baer?-.5f:1)-(baer?3:8)*geh-14*galopp*geh+20*L*(1-H)*.4f-6*bogen+(baer?6*A-10*K+8*R:15*A-13*K+30*R)-7*hink*Max(0,Sin(phase*2*PI)),schau*.5f,0));
  Gelenk(kopf,hals,D(-(baer?18:16)*F-9*H+7*W+8*geh+10*galopp*geh+3*F*Sin(z*5.3f)+(baer?4*A+8*R:9*A-4*K+27*R),schau*(1-R)+(baer?9*R*Sin(z*5.5f):0),schau*.12f+(baer?0:K*14*(t.hiebe%2==0?1:-1))));
  float kau=F*Max(0,Sin(z*9.2f))*7;Gelenk(kiefer,kopf,D(-kau-(baer?19:11)*W*(1-.3f*Sin(z*7))*(1-K)*(1-R)-6*galopp*geh-(baer?14:30)*A-(baer?24:13)*R,0,0));
  for(int i=0;i<2;i++){float s=i==0?-1:1,zuck=Pow(Max(0,Sin(z*.77f+i*2.1f)),40)*18;Gelenk(ohr[i],kopf,D((baer?14:34)*W+7*galopp*geh-6*H+zuck,s*(9*H-14*W),s*(-10*W-zuck*.5f)));}
  float freut=t.zu!=null?t.zu.vertrauen*(1-geh)*(1-L)*H:0,wedel=Sin(z*(6+5*freut))*(baer?2:5+26*freut)+4*Sin(z*.8f);
  Gelenk(rute0,rumpf,D((baer?3:30)*galopp*geh+(baer?0:26)*W+14*freut+4*trab*geh+22*L*(baer?0:1),wedel,0));Gelenk(rute1,rute0,D((baer?0:16)*galopp*geh+(baer?0:12)*W+10*L*(baer?0:1),wedel*.8f+22*L*(baer?0:1),0));
  float hub=(baer?.08f:.07f)*(1+trab+.9f*galopp),halb=Min(weite*anteil*.5f,baer?.36f:.32f);
  for(int i=0;i<4;i++){
   bool vor=i<2;bool rechts=i%2==1;int a=bein[i];float ph=vor?rechts?.75f:.25f:rechts?.5f:0;ph=Lerp(ph,vor==rechts?.5f:0,trab);ph=Lerp(ph,vor?rechts?.62f:.52f:rechts?.1f:0,galopp);
   float u=Repeat(phase+ph,1);float vz,luft=0;if(u<anteil)vz=Lerp(-halb,halb,u/anteil);else{float s=(u-anteil)/(1-anteil);vz=Lerp(halb,-halb,s*s*(3-2*s));luft=Sin(PI*s);}
   var ziel=bind[a+3]+new Vector3(0,luft*hub*geh,vz*geh);
   if(L>0)ziel+=new Vector3((vor?.01f:baer?.07f:.05f)*(rechts?1:-1),0,vor?(baer?-.16f:-.13f):(baer?-.2f:-.17f))*L;
   if(baer&&i==(t.hiebe&1))ziel+=new Vector3((rechts?-.1f:.1f)*K,.34f*A+.3f*K,.04f*A-.34f*K);
   if(hink>0&&i==0)ziel+=new Vector3(0,.045f*hink,.35f*(bind[a+3].z-ziel.z)*hink);
   ziel.y+=Clamp(Boden(ziel),-.35f,.35f);float kipp=(vor?-1:1)*0+(-42*luft*geh*(1+.4f*trab));
   q[a+3]=D(nick*(1-luft*geh)*.8f+kipp*-1,0,0);p[a+3]=ziel;
   q[a+2]=D((vor?34f:22f)*luft*geh+(vor?20:52)*L+nick*.3f,0,0);p[a+2]=p[a+3]+q[a+2]*(bind[a+2]-bind[a+3]);
   Beuge(a,vor?brust:rumpf);
  }
 }
 void Beuge(int a,int vater){
  int b=a+1;var start=p[a]=Punkt(vater,bind[a]);var ziel=p[a+2];var achse=ziel-start;float lang=Max(.001f,achse.magnitude);achse/=lang;
  var oben=bind[b]-bind[a];var unten=bind[b+1]-bind[b];var pol=Vector3.Cross(achse,Vector3.Cross(oben,unten)).normalized;float l=oben.magnitude,r=unten.magnitude,reich=Clamp(lang,Abs(l-r)+.004f,l+r-.001f);
  float x=(l*l-r*r+reich*reich)/(2*reich);var mitte=p[b]=start+achse*(x+(lang-reich)*.5f)+pol*Sqrt(Max(0,l*l-x*x));
  q[a]=Quaternion.FromToRotation(oben,mitte-start);q[b]=Quaternion.FromToRotation(unten,ziel-mitte);
 }
}
// Zeichnet Wölfe und Bären, Hirsche mit dem vorhandenen Jagdtier und eigene Hasen und Raben mit den Talfauna-Netzen.
public sealed partial class Talfauna {
 sealed class Grossbild {
  public Grosstier t;public Transform ort;public Transform[] gelenke;public Raubwildpose pose;public readonly SkinnedMeshRenderer[] stufe=new SkinnedMeshRenderer[3];public readonly Mesh[] eigen=new Mesh[3];public MaterialPropertyBlock block;
  public Jagdtier hirsch;public Wache figur;public Bild klein;public TalfaunaTier kleinTier;public bool genutzt;public int saat;
 }
 readonly List<Grossbild> grossbilder=new List<Grossbild>();Raubwildnetz[] raubnetze;
 static readonly float[] grossWeit={10,33,120};static readonly float[] grossBand={3,8,28};
 void GrossAnlegen(Fahrt f){
  try{raubnetze=Raubwildnetz.Lade();}catch(Exception e){raubnetze=null;Ablauf.Log("Raubwild.bin nicht lesbar · "+e.Message);}
  f.RaubwildBild=raubnetze!=null;if(raubnetze==null)Ablauf.Log("Raubwild.bin fehlt: Wölfe und Bären bleiben aus.");
 }
 void GrossSchatten(){foreach(var b in grossbilder){if(b.hirsch!=null)b.hirsch.Schatten(spiegel);if(spiegel!=null)for(int i=0;i<3;i++)if(b.stufe[i])spiegel.Objekt(b.stufe[i],GrossFarbe(b.t.art),true);}}
 static Color GrossFarbe(Tierart a)=>Daten.Farbe(a==Tierart.Wolf?0x8d7f70:0x694b33).linear;
 Grossbild GrossErstelle(Grosstier t){
  var b=new Grossbild{t=t,saat=t.saat,block=new MaterialPropertyBlock()};
  if(t.art==Tierart.Hirsch){
   b.figur=new Wache{k=11,hp=1,max=1,hoch=2.8f,tempo=4,name="Aschhirsch"};b.hirsch=new Jagdtier(b.figur,Zahm.Hirsch){boden=platzGebiet.Hoehe,Bodensohle=true};b.hirsch.ort.SetParent(wurzel,true);if(spiegel!=null)b.hirsch.Schatten(spiegel);b.ort=b.hirsch.ort;b.ort.localScale*=t.mass;
  }else if(!t.Werte.Gross){
   b.kleinTier=new TalfaunaTier{art=t.art==Tierart.Rabe?0:1,nr=t.saat%97,mass=t.mass,ton=t.ton,saat=(uint)t.saat};b.klein=Erstelle(b.kleinTier,false);b.ort=b.klein.ort;
  }else{
   int a=t.art==Tierart.Wolf?0:3;var n=raubnetze[a];b.pose=new Raubwildpose(n);b.block.SetVector(artID,new Vector4(1,t.ton,0,t.mass));b.ort=Daten.Gruppe(t.Werte.name,wurzel).transform;b.ort.localScale=Vector3.one*t.mass;b.gelenke=new Transform[n.bind.Length];
   for(int i=0;i<n.bind.Length;i++){b.gelenke[i]=Daten.Gruppe(n.namen[i],b.ort).transform;b.gelenke[i].localPosition=n.bind[i];}
  }
  return b;
 }
 void GrossStufe(Grossbild b,int i,bool an,float teil,float misch){
  var r=b.stufe[i];if(!an){if(r&&r.enabled)r.enabled=false;return;}
  if(!r){
   var n=raubnetze[(b.t.art==Tierart.Wolf?0:3)+i];b.eigen[i]=n.Eigen(b.t.saat);var o=Daten.Gruppe("Stufe "+i,b.ort);o.layer=28;r=b.stufe[i]=o.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=b.eigen[i];r.sharedMaterial=stoff;r.rootBone=b.ort;r.bones=b.gelenke;
   r.quality=SkinQuality.Bone2;r.localBounds=n.mesh.bounds;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;r.updateWhenOffscreen=false;r.skinnedMotionVectors=false;if(spiegel!=null)spiegel.Objekt(r,GrossFarbe(b.t.art),true);
  }
  if(!r.enabled)r.enabled=true;b.block.SetFloat(stufeID,teil);b.block.SetFloat(mischID,misch);r.SetPropertyBlock(b.block);
 }
 void GrossEine(Fahrt f,Grosstier t,Vector3 auge,float dt){
  var b=grossbilder.Find(x=>x.t==t);if(b!=null&&b.saat!=t.saat){GrossWeg(b);b=null;}
  var ort=f.g.Szene(t.ort);float d=(ort-auge).magnitude;bool gross=t.art==Tierart.Wolf||t.art==Tierart.Baer;float ende=gross?grossWeit[2]+grossBand[2]:t.art==Tierart.Hirsch?110:36;
  if(gross&&raubnetze==null)return;
  if(d>ende){if(b!=null){b.genutzt=true;if(b.ort.gameObject.activeSelf)b.ort.gameObject.SetActive(false);}return;}
  if(b==null){b=GrossErstelle(t);grossbilder.Add(b);}b.genutzt=true;if(!b.ort.gameObject.activeSelf)b.ort.gameObject.SetActive(true);
  if(t.art==Tierart.Hirsch){
   b.figur.ort=t.ort;b.figur.winkel=t.winkel;b.figur.bewegt=t.tempo>.1f;b.figur.tempo=t.tempo;b.figur.spur=t.lauf;b.figur.tat=t.liegen>.05f||t.tat==Wildtat.Ruht?Tat.Ruhen:t.tat==Wildtat.Frisst||t.fressen>.3f?Tat.Fressen:Tat.Wachen;b.ort.SetPositionAndRotation(ort,Quaternion.Euler(0,-t.winkel*Rad2Deg,0));b.hirsch.Tick(f.k.Bild,dt,false);return;
  }
  if(b.klein!=null){
   var k=b.kleinTier;float hupf=t.art==Tierart.Rabe?.42f:.66f,ph=t.lauf/hupf;ph-=Floor(ph);bool geht=t.tempo>.15f;float sprung=geht?Clamp01((ph-.097f)/.812f):0;
   k.zeit=t.zeit;k.ort=t.ort;k.winkel=t.winkel;k.unterwegs=geht;k.schritt=geht?ph:0;k.hoch=4*sprung*(1-sprung)*(t.art==Tierart.Rabe?.1f:.15f)*t.mass;k.folgend=t.fressen*(.6f+.4f*Sin(t.zeit*5));k.heben=t.heben;k.blick=.5f*Sin(t.zeit*.6f);k.ausbreiten=t.art==Tierart.Rabe&&t.tempo>2.4f?.5f*Sin(PI*sprung):0;
   var w=f.g.Szene(t.ort,k.hoch);b.klein.pose.Stelle(k,f.g);b.ort.SetPositionAndRotation(w,b.klein.pose.dreh);for(int j=0;j<b.klein.gelenke.Length;j++)b.klein.gelenke[j].SetLocalPositionAndRotation(b.klein.pose.p[j],b.klein.pose.q[j]);
   float m=SmoothStep(0,1,InverseLerp(11,15,d));b.klein.nah.enabled=m<.999f;b.klein.fern.enabled=m>.001f;var bl=b.klein.block;bl.SetFloat(mischID,m);bl.SetFloat(stufeID,0);b.klein.nah.SetPropertyBlock(bl);bl.SetFloat(stufeID,1);b.klein.fern.SetPropertyBlock(bl);
   if(t.art==Tierart.Rabe){b.klein.nah.SetBlendShapeWeight(0,b.klein.pose.offen*100);b.klein.fern.SetBlendShapeWeight(0,b.klein.pose.offen*100);}return;
  }
  b.pose.Stelle(t,f.g,dt);b.ort.SetPositionAndRotation(ort,b.pose.dreh);for(int i=0;i<b.gelenke.Length;i++)b.gelenke[i].SetLocalPositionAndRotation(b.pose.p[i],b.pose.q[i]);
  int s=d<grossWeit[0]+grossBand[0]?0:d<grossWeit[1]+grossBand[1]?1:2;float mi=SmoothStep(0,1,InverseLerp(grossWeit[s],grossWeit[s]+grossBand[s],d));
  for(int i=0;i<3;i++)if(i==s)GrossStufe(b,i,true,0,mi);else if(i==s+1&&mi>.0001f)GrossStufe(b,i,true,1,mi);else GrossStufe(b,i,false,0,0);
  if(dt>0&&t.tempo>.1f&&d<30)Spur?.Invoke(5400+(t.saat&255),ort,dt,4,t.mass*(t.art==Tierart.Baer?2.2f:1.4f));
 }
 void GrossTick(Fahrt f,Vector3 auge,float dt){
  foreach(var b in grossbilder)b.genutzt=false;
  if(tal!=null||!f.g.Bruch)foreach(var t in f.Grosswild)if(!f.TierFort(t.kennung))GrossEine(f,t,auge,dt);
  if(f.BegleiterKoerper!=null)GrossEine(f,f.BegleiterKoerper,auge,dt);foreach(var t in f.LagerTiere)GrossEine(f,t,auge,dt);foreach(var t in f.NetzTierbilder)GrossEine(f,t,auge,dt);
  for(int i=grossbilder.Count-1;i>=0;i--)if(!grossbilder[i].genutzt)GrossWeg(grossbilder[i]);
 }
 void GrossWeg(Grossbild b){
  grossbilder.Remove(b);if(b.hirsch!=null){b.hirsch.Dispose();return;}
  if(b.ort){spiegel?.Vergiss(b.ort);b.ort.gameObject.SetActive(false);Daten.Entferne(b.ort.gameObject);}foreach(var m in b.eigen)if(m)Daten.Entferne(m);
 }
 void GrossEnde(){while(grossbilder.Count>0)GrossWeg(grossbilder[grossbilder.Count-1]);if(raubnetze!=null)foreach(var n in raubnetze)Daten.Entferne(n.mesh);raubnetze=null;}
}
}
