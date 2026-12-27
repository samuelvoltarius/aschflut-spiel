using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using static UnityEngine.Mathf;
namespace Aschflut {
// A travelling attendant uses the same finger chains, joint interpolation and
// two-bone reach solver as the playable cast. The garment and head are
// independent skins, without mounting the inventory or the player's body.
public sealed partial class Skelett {
 public Skelett(Mass m,Transform ort){
  mass=m;pivot=ort;int n=m.names.Length;
  kopf=m.nr["head"];becken=m.nr["pelvis"];
  gelenke=new Transform[n];drehung=new Quaternion[n];achsen=new Quaternion[n];stelle=new Vector3[n];
  vorher=new Vector3[n];vorherQ=new Quaternion[n];
  for(int j=0;j<n;j++){
    var bone=gelenke[j]=Daten.Gruppe(m.names[j],ort).transform;
    stelle[j]=Daten.V(m.rest,j*3);
    bone.localPosition=stelle[j];achsen[j]=drehung[j]=Quaternion.identity;
  }
  kleid=Array.Empty<SkinnedMeshRenderer>();
 }
}
public sealed class Hofstaat:IDisposable {
 sealed class Fertig{
    public Mesh form;
    public Vector3[] sitz;
    // Select actual vertices before releasing the CPU arrays. The four
    // bone weights are evaluated at detachment. Nerissa carries no lamp.
    Vector3[] rand=new Vector3[3];
    BoneWeight[] halt=new BoneWeight[3];
    public Vector3 Rand(int j,Transform[] band){
       var w=halt[j];var p=rand[j];
       Vector3 Teil(int i,float t)=>t>0?t*band[i].TransformPoint(p-sitz[i]):Vector3.zero;
       return Teil(w.boneIndex0,w.weight0)+Teil(w.boneIndex1,w.weight1)+
              Teil(w.boneIndex2,w.weight2)+Teil(w.boneIndex3,w.weight3);
    }
    void Auslesen(int nr,Vector3[] p,BoneWeight[] w){
      float[] tief={999f,999f,999f};
      for(int i=0;i<p.Length;i++){
        int id=w[i].boneIndex0;var v=p[i];int j=-1;
        if(id==(nr==31?108:109))j=0;
        else if(id==106&&Abs(v.x)>.21f)j=v.x<0?1:2;
        if(j==-1)continue;
        float wert=v.y-(j>0?.77f*Abs(v.x):0);
        if(wert<tief[j]){tief[j]=wert;rand[j]=v;halt[j]=w[i];}
      }
      if(Array.Exists(tief,x=>x==999))throw new InvalidDataException("Ablaufrand "+nr);
    }
    public Fertig(int nr){
      using var b=new BinaryReader(File.OpenRead(Mass.Pfad($"Hof{nr}.bin")));
      if(b.ReadInt32()!=0x58485341||b.ReadInt32()!=2||b.ReadInt32()!=110)throw new InvalidDataException("Schnitt "+nr);
      Vector3 V()=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
      sitz=new Vector3[110];for(int j=0;j<sitz.Length;j++)sitz[j]=V();
      if(b.ReadInt32()!=1||b.ReadInt32()!=0)throw new InvalidDataException("Kostüm "+nr);
      int n=b.ReadInt32(),m=b.ReadInt32();
      if(n<1000||n>500000||m<3000||m>3000000)throw new InvalidDataException("Brokat "+nr);
      var p=new Vector3[n];var q=new Vector3[n];var uv=new Vector2[n];var mark=new Vector2[n];
      var w=new BoneWeight[n];
      for(int i=0;i<n;i++){
         p[i]=V();q[i]=V();uv[i]=new Vector2(b.ReadSingle(),b.ReadSingle());
         mark[i]=new Vector2(b.ReadSingle(),b.ReadSingle());
         w[i]=new BoneWeight{boneIndex0=b.ReadByte(),boneIndex1=b.ReadByte(),boneIndex2=b.ReadByte(),boneIndex3=b.ReadByte(),
           weight0=b.ReadByte()/255f,weight1=b.ReadByte()/255f,weight2=b.ReadByte()/255f,weight3=b.ReadByte()/255f};
      }
      Auslesen(nr,p,w);
      var ix=new int[m];var raw=b.ReadBytes(m*4);Buffer.BlockCopy(raw,0,ix,0,m*4);
      if(b.BaseStream.Position!=b.BaseStream.Length)throw new InvalidDataException("Überlauf Brokat");
      form=new Mesh{name="Hofstaat "+nr,indexFormat=IndexFormat.UInt32,vertices=p,normals=q,uv=uv,uv3=mark};
      form.SetUVs(1,Array.ConvertAll(p,x=>new Vector3(-x.x,x.y,x.z)));
      form.bindposes=Array.ConvertAll(sitz,x=>Matrix4x4.Translate(-x));form.boneWeights=w;
      form.SetTriangles(ix,0);form.bounds=new Bounds(new Vector3(0,1,0),new Vector3(2.6f,2.77f,2.64f));
    }
 }
 static readonly Fertig[] gewand=new Fertig[2];
 readonly Fertig schnitt;readonly Transform[] band;
 public readonly Skelett r;
 public bool NetzGang;
 // Eingriff dieser Instanz vor Hals, Mantel, Haar und Licht.
 internal Action Werkhaltung;
 public readonly bool meer;
 readonly Transform hals;
 public readonly SkinnedMeshRenderer mantel;
 public readonly Material mat;
 public readonly Transform figur;
 readonly Mass.Clip griff;
 readonly int[] finger;
 static readonly Vector3 Achse=new Vector3(-.36015f,.37583f,1).normalized;
 public static readonly Vector3 Punkt=new Vector3(.004257f,-.058662f,.065f)-.0121f*Achse;
 static readonly Quaternion Fassung=Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(Achse,-Punkt).normalized,-Vector3.ProjectOnPlane(Punkt,Achse).normalized));
 public Vector3 Mittelpunkt=>r.pivot.InverseTransformPoint(band[109].position);
 public Transform Laterne=>band[109];
 public Vector3 Rand(int id)=>schnitt.Rand(id,band);
 Vector3 alterPin,alteGeschw;
 float schwingung,geschw,yaw,hub,wink,zauber,treffer;
 bool bereit;
 public Hofstaat(Transform parent,Transform maske,bool sea){
    meer=sea;schnitt=gewand[sea?1:0]??=new Fertig(sea?31:3);
    figur=Daten.Gruppe(meer?"Die Stimme":"Die Hüterin",parent).transform;
    figur.localRotation=Quaternion.Euler(0,180,0);
    figur.localScale=Vector3.one*(meer?1.866f:1.215f);
    r=new Skelett(Mass.Lade(0),figur);
    band=new Transform[schnitt.sitz.Length];Array.Copy(r.gelenke,band,102);
    for(int j=0;j<102;j++)if((Daten.V(r.mass.rest,3*j)-schnitt.sitz[j]).sqrMagnitude>1e-8f)
       throw new InvalidDataException("Gelenk "+r.mass.names[j]+" · "+j);
    for(int k=102;k<band.Length;k++){
       band[k]=Daten.Gruppe(k==109?"Laterne":k==108?"Strahlenkranz":"Mantel "+k,figur).transform;
       band[k].localPosition=schnitt.sitz[k];
    }
    hals=maske;hals.SetParent(figur,false);
    griff=r.Clip("stab");
    bool Rechts(int i){
       int j=i;
       while(j>0&&j!=10)j=r.mass.parent[j];
       return j==10&&i!=j;
    }
    finger=r.mass.folge.Where(Rechts).ToArray();
    var g=Daten.Gruppe(meer?"Perlmutt":"Dochtwache",figur);
    mantel=g.AddComponent<SkinnedMeshRenderer>();
    mantel.sharedMesh=schnitt.form;mantel.rootBone=figur;mantel.bones=band;mantel.quality=SkinQuality.Bone4;
    mantel.localBounds=schnitt.form.bounds;mantel.updateWhenOffscreen=false;
    mantel.shadowCastingMode=ShadowCastingMode.TwoSided;mantel.lightProbeUsage=LightProbeUsage.Off;
    mantel.reflectionProbeUsage=ReflectionProbeUsage.Off;
    mat=new Material(Daten.Effekt("Figur")){name=g.name};mat.SetInt("_Art",32);mat.SetFloat("_Rolle",sea?2:1);
    mantel.sharedMaterial=mat;
 }
 public void Binde(Spiegel spiegel,bool studio){
    mat.SetFloat("_Rahmen",studio?1:0);if(!studio)mantel.gameObject.layer=28;
    spiegel.Objekt(mantel,meer?new Color(.017f,.068f,.099f):new Color(.122f,.013f,.009f),true);
 }
 public void Ray(bool aktiv){if(aktiv)mat.EnableKeyword("ASCH_DXR");else mat.DisableKeyword("ASCH_DXR");}
 void Lampe(float dt,float t){
    var d=r.mass.daten;
    foreach(int i in finger){
       int p=r.mass.parent[i],w=griff.offset+i*7;
       r.stelle[i]=r.stelle[p]+r.drehung[p]*Daten.V(d,w);
       r.drehung[i]=r.drehung[p]*Daten.Q(d,w+3);
    }
    var q=Quaternion.Euler(-51-24*hub,-39+6*Sin(.66f*t),0);
    r.DreheUm(10,q*Fassung*Quaternion.Inverse(r.drehung[10]));
    Vector3 pin=r.stelle[10]+r.drehung[10]*Punkt+Vector3.up*r.hoehe;
    if(!bereit||dt>.186f){alterPin=pin;alteGeschw=Vector3.zero;schwingung=geschw=0;}
    else if(dt>0){
       Vector3 v=(pin-alterPin)/dt;
       float a=Dot((v-alteGeschw)/dt,q*Vector3.forward);
       alteGeschw=Vector3.Lerp(alteGeschw,v,1-Exp(-23*dt));alterPin=pin;
       int sub=CeilToInt(dt*120);float h=dt/sub;
       for(int j=0;j<sub;j++){
        geschw+=h*(Clamp(-a,-4,4)-9.81f*Sin(schwingung)-.516f*geschw)/.293f;
        schwingung=Clamp(schwingung+h*geschw,-.319f,.319f);
       }
    }
    band[109].SetLocalPositionAndRotation(pin,Quaternion.Euler(-schwingung*Rad2Deg,q.eulerAngles.y,0));
    mat.SetVector("_Laterne",band[109].TransformPoint(Vector3.down*.283f));
 }
 static float Dot(Vector3 a,Vector3 b)=>Vector3.Dot(a,b);
 public void Pose(string verb,float t,float dt){
    float z=Repeat(t,meer?3.73f:4);
    float an=SmoothStep(0,1,InverseLerp(0,.697f,z))*(1-SmoothStep(0,1,InverseLerp(2.871f,3.717f,z)));
    float m=!bereit||dt>.196f?1:1-Exp(-12*Max(0,dt));
    hub=Lerp(hub,verb=="greet"||NetzGang&&verb=="action"?an:verb=="signal"?an*.6f:0,m);
    wink=Lerp(wink,verb=="signal"?an:0,m);
    zauber=Lerp(zauber,verb=="action"?an:0,m);
    treffer=Lerp(treffer,verb=="react"?SmoothStep(0,1,InverseLerp(.819f,0,t)):0,m);
    yaw=Lerp(yaw,(meer?6:-4.3f)*Sin(1.386f*t)+(meer?-7:23)*wink,m);
    float lauf=verb=="move"?1:0;
    float atem=.0081f*Sin(t*2.176f);
    figur.localPosition=Vector3.up*(meer?.169f+.053f*Sin(2.4f*t)+.079f*zauber+.039f*lauf*Cos(6*t):-.013f);
    r.Probe(NetzGang&&verb=="move"?"gehen":"ruhe",t,dt,true,0);
    r.DreheUm(42,Quaternion.Euler(-.367f-13*treffer-3*zauber+.39f*Sin(t*2.18f),-12*wink+3.1f*Sin(1.053f*t),.77f*Cos(t*1.58f)));
    r.DreheUm(26,Quaternion.Euler(meer?6+2.17f*Sin(t*2)-8*zauber:3+5*hub,yaw,-1.05f+1.6f*Sin(t*1.18f)));
    if(meer){
      for(int s=0;s<2;s++){
         int l=2*s-1;
         float k=zauber,ziel=Sin(t*3.271f+.86f*s);
         var pos=new Vector3(l*(.498f+.043f*ziel+.071f*k),1.207f+.381f*k+ziel*.071f-.128f*treffer,.164f+.105f*k-.095f*treffer+.068f*lauf*Sin(t*4.4f+s*PI));
         r.Kette(51+s,18+s,9+s,pos,new Vector3(l*.472f,1.128f,-.236f),1);
         var q=Quaternion.Euler(-29-32*k,-l*43,l*(36+8*ziel+27*k));
         r.DreheUm(9+s,q*Quaternion.Inverse(r.drehung[9+s]));
      }
    }else{
      r.Kette(52,19,10,new Vector3(.339f+.017f*Sin(.75f*t),1.141f+hub*.19f+atem,.26f+hub*.092f),new Vector3(.399f,1.142f,-.13f),1);
      Lampe(dt,t);
      Vector3 z0=new Vector3(-.266f+.004f*Sin(1.7f*t),1.023f+atem,.14f);
      var heb=Vector3.Lerp(z0,new Vector3(-.279f,1.36f+atem,.351f),hub);
      var pos=Vector3.Lerp(heb,new Vector3(-.547f,1.523f,.25f),wink);
      r.Kette(51,18,9,pos,new Vector3(-.398f,1.176f,-.127f),1);
      var q=Quaternion.Slerp(Quaternion.Euler(10,9,5)*r.drehung[9],Quaternion.Euler(-92,-36+17*Sin(t*6),-39),hub);
      q=Quaternion.Slerp(q,Quaternion.Euler(-75,-53,-9),wink);
      r.DreheUm(9,q*Quaternion.Inverse(r.drehung[9]));
    }
    Werkhaltung?.Invoke();
    r.Anwenden();
    var Q=r.drehung[r.kopf];
    hals.SetLocalPositionAndRotation(r.stelle[r.kopf]+Vector3.up*r.hoehe-Q*schnitt.sitz[r.kopf],Q);
    Umhang(t,lauf,wink);
    mat.SetFloat("_Puls",t);mat.SetFloat("_Gischt",zauber);
    bereit=true;
 }
 // Schleppe und Kragen folgen dem Rücken und schwingen nach. Auch für eigene Haltungen.
 internal void Umhang(float t,float lauf,float wink){
    for(int j=102;j<=108;j++){
      int i=j-102;
      int key=i==6?42:27;
      var q=r.drehung[key];
      Vector3 target=r.stelle[key]+q*(schnitt.sitz[j]-schnitt.sitz[key]);
      if(i!=6){
        float f=i/5f,phase=t*2.633f-1.819f*f;
        target=Vector3.Lerp(target,schnitt.sitz[j],.13f+.824f*f);
        target+=new Vector3((.012f*Sin(phase)+.035f*lauf+.017f*wink)*f,(.003f+.002f*Sin(phase))*f,(-.023f*zauber-.03f*lauf+.009f*Sin(phase+.82f))*f);
        q=Quaternion.Slerp(q,Quaternion.Euler(0,2.23f*Sin(phase),.5f*Cos(phase)),.18f+.772f*f);
        if(i==0){target=r.stelle[42]+r.drehung[42]*(schnitt.sitz[j]-schnitt.sitz[42]);q=r.drehung[42];}
      }
      band[j].SetLocalPositionAndRotation(target,q);
    }
 }
 public void Dispose(){Daten.Entferne(mat);}
}
}
