using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace Aschflut {
[Serializable] public sealed partial class Mass {
 [Serializable] public class Anker {public int stamp;public float at,x,y,z;public Vector3 P=>new Vector3(x,y,z);}
 [Serializable] public class Markierung{public int stamp,key;public float t,start,end;public string mark;}
 [Serializable] public class Clip{
  public string name;public int count,length,offset;public float duration,vorlauf,schluss;
  public Markierung[] marks;public Anker[] sample;
  public float Laenge=>name=="sprung"?duration+Lastpfad.Zugabe:duration;
  public float Zeit(float time,bool loop)=>loop?Mathf.Repeat(time,Laenge):Mathf.Clamp(time,0,Laenge);
 }
 [Serializable] public class Studie {public string name;public float[] flat,weights;}
 public string[] names,parents;
 public float[] refPose,rest;
 public int[] skin,legs;
 [Serializable]public class Ablaufdaten {public float[] pads;public Clip[] clips;}
 [NonSerialized]public float[] griff;
 void PflegeLaden(int id){
    var a=JsonUtility.FromJson<Ablaufdaten>(File.ReadAllText(Pfad("Pflege"+id+".json")));
    var b=Roh("Pflege"+id);
    int vor=daten.Length;
    foreach(var c in a.clips){
       if(c.offset<0||c.offset+c.count*c.length>b.Length||c.length!=787||c.count<2)
          throw new InvalidDataException(c.name);
       c.offset+=vor;
    }
    Array.Resize(ref daten,vor+b.Length);Array.Copy(b,0,daten,vor,b.Length);
    clips=clips.Concat(a.clips).ToArray();griff=a.pads;
 }
 public int fibres;
 public Clip[] clips;public Studie[] poses;
 [NonSerialized]public float[] daten,portraets;
 [NonSerialized]public Dictionary<string,Clip> nachName;
 [NonSerialized]public int[] folge,parent;
 [NonSerialized]public Dictionary<string,int> nr;
 public static string Pfad(string k)=>Path.Combine(Application.streamingAssetsPath,"Kleider",k);
 public static float[] Roh(string k){
    byte[] b=File.ReadAllBytes(Pfad(k+".bin"));var a=new float[b.Length/4];
    Buffer.BlockCopy(b,0,a,0,b.Length);return a;
 }
 static readonly Mass[] figuren=new Mass[3];
 public static Mass Lade(int id){
  if(figuren[id]!=null)return figuren[id];
  var m=JsonUtility.FromJson<Mass>(File.ReadAllText(Pfad("Person"+id+".json")));
  m.portraets=Roh("Portraet"+id);m.daten=Roh("Tanz"+id);m.PflegeLaden(id);m.FreiLaden(id);m.nachName=m.clips.ToDictionary(c=>c.name);
  m.nr=Enumerable.Range(0,m.names.Length).ToDictionary(i=>m.names[i]);
  int Tiefe(int i)=>string.IsNullOrEmpty(m.parents[i])?0:1+Tiefe(m.nr[m.parents[i]]);
  m.folge=m.nr.Values.OrderBy(Tiefe).ToArray();
  GelenkKurven.Binde(m);return figuren[id]=m;
 }
}
// Absolute positions and quaternions are measured in metres in the figure's
// local frame. The Blender edit-bone orientation is restored exactly once.
public sealed partial class Skelett {
 public readonly Mass mass;
 public readonly Transform[] gelenke;
 public readonly Quaternion[] drehung,achsen;
 public readonly Vector3[] stelle;
 // Läuft am Ende jedes Anwenden(), nachdem die Haut ihre Formen hat (Innenteil der Abdeckung).
 internal System.Action nachform;
 public readonly float[] formen=new float[64],werte=new float[9];
 public readonly Transform pivot;
 public readonly SkinnedMeshRenderer haut,beine,wimpern;
 public readonly SkinnedMeshRenderer[] kleid;
 readonly Vector3[] vorher;readonly Quaternion[] vorherQ;readonly float[] vorherF=new float[64];
 float blend,vorherY;
 public string name;
 public int kopf,becken;
 public float t,nachlauf,hoehe;
 public Skelett(Mass m,Transform ort,Renderer[] netze){
  mass=m;pivot=ort;int n=m.names.Length;
  kopf=m.nr["head"];becken=m.nr["pelvis"];
  gelenke=new Transform[n];drehung=new Quaternion[n];achsen=new Quaternion[n];stelle=new Vector3[n];
  vorher=new Vector3[n];vorherQ=new Quaternion[n];
  var nodes=ort.GetComponentsInChildren<Transform>(true);
  float error=0;
  for(int j=0;j<n;j++){
   var bone=gelenke[j]=nodes.First(a=>a.name==m.names[j]);
   var q=drehung[j]=Daten.Q(m.refPose,j*7+3);
   stelle[j]=Daten.V(m.refPose,j*7);
   achsen[j]=Quaternion.Inverse(q)*bone.rotation;
   error=Mathf.Max(error,(bone.position-stelle[j]).magnitude);
  }
  if(error>.001f)throw new InvalidDataException("Blender-Posen weichen um "+error+" m ab");
  var alle=netze.OfType<SkinnedMeshRenderer>().ToArray();
  haut=alle.First(r=>r.sharedMesh.blendShapeCount==m.skin.Length);
  // FBX includes the authored neck/head scale in the pose. Compare against
  // the mesh inverse binds before applying any residual scale. The hair is
  // authored separately in unposed coordinates, so it needs the full scale.
  var bind=haut.sharedMesh.bindposes;var b=haut.bones;
  foreach(int j in m.folge){
   int k=Array.IndexOf(b,gelenke[j]);if(k<0)continue;
   var current=gelenke[j].localToWorldMatrix*bind[k]*haut.transform.worldToLocalMatrix;
   float ratio=m.portraets[736+j]/current.MultiplyVector(Vector3.right).magnitude;
   if(Ablauf.Test&&(j==kopf||m.names[j]=="neck_01"))Ablauf.Log($"Maß {m.names[j]} importiert {current.lossyScale.x:F7}, Restfaktor {ratio:F7}");
   if(Mathf.Abs(ratio-1)>.00001f)gelenke[j].localScale*=ratio;
  }
  beine=alle.First(r=>r.name.Contains("Unterschenkel"));
  wimpern=alle.First(r=>r.name=="Wimpern");
  kleid=alle.Where(r=>r!=haut&&r!=beine&&r!=wimpern&&r.name!="Zunge"&&r.sharedMesh.blendShapeCount>0).ToArray();
  Array.Copy(m.poses[0].weights,formen,64);
  if(Ablauf.Test)Ablauf.Log($"Skelett · {n} Gelenke · Importfehler {error*1000:F4} mm");
 }
 public Transform Gelenk(string key)=>gelenke[mass.nr[key]];
 public Vector3 Lokal(string key)=>stelle[mass.nr[key]];
 public Vector3 Welt(string key)=>gelenke[mass.nr[key]].position;
 public Vector3 Kopf=>gelenke[kopf].position;
 public Quaternion KopfQ=>pivot.rotation*drehung[kopf];
 public Mass.Clip Clip(string key)=>mass.nachName.TryGetValue(key,out var c)?c:mass.nachName["ruhe"];
 public bool Wechsel(string k,float dauer){
  if(k==name)return false;
  name=k;nachlauf=dauer;blend=0;vorherY=hoehe;
  Array.Copy(stelle,vorher,stelle.Length);Array.Copy(drehung,vorherQ,drehung.Length);
  Array.Copy(formen,vorherF,formen.Length);GelenkKurven.Zerlege(mass,vorher,vorherQ);return true;
 }
 public void Probe(string key,float seconds,float dt,bool loop=true,float dauer=.215f){
  laut=default;sprechanteil=0;
  if(key=="atelier"){Atmen(seconds,dt,dauer);return;}
  var c=FreiClip(key)??Clip(key);var d=mass.daten;
  Wechsel(Dehnung.Ist(key)?key:c.name,dauer);blend+=dt;
  float mix=nachlauf<=0?1:Mathf.SmoothStep(0,1,blend/nachlauf);
  t=c.Zeit(freiGanz!=null?freiZeit:seconds,loop);
  float u=Mathf.Clamp01(Ablaufzeit/c.duration)*(c.count-1);
  int i=Mathf.Min((int)u,c.count-2);
  int a=c.offset+c.length*i,b=a+c.length;
  float f=u-i;
  int p=0;
  for(int j=0;j<gelenke.Length;j++,p+=7){
   Vector3 x=Vector3.LerpUnclamped(Daten.V(d,a+p),Daten.V(d,b+p),f);
   var q=Quaternion.SlerpUnclamped(Daten.Q(d,a+p+3),Daten.Q(d,b+p+3),f);
   stelle[j]=mix>=1?x:Vector3.LerpUnclamped(vorher[j],x,mix);
   drehung[j]=mix>=1?q:Quaternion.SlerpUnclamped(vorherQ[j],q,mix);
  }
  Laufspur();GelenkKurven.Verbinde(mass,stelle,drehung);
  if(Mathf.Abs(oberkoerperNick)>.002f&&mass.nr.TryGetValue("spine_01",out int rumpf))DreheUm(rumpf,Quaternion.AngleAxis(oberkoerperNick,Vector3.right));
  if(Mathf.Abs(kopfVorlauf)>.05f)DreheUm(kopf,Quaternion.AngleAxis(kopfVorlauf,Vector3.up));
  Haltung(key,mix);
  for(int j=0;j<formen.Length;j++,p++){
   float w=Mathf.LerpUnclamped(d[a+p],d[b+p],f);
   formen[j]=mix>=1?w:Mathf.LerpUnclamped(vorherF[j],w,mix);
  }
  for(int j=0;j<werte.Length;j++,p++)werte[j]=Mathf.LerpUnclamped(d[a+p],d[b+p],f);
  hoehe=Mathf.Lerp(vorherY,werte[0],mix);
  if(key=="lachen")Heiter(mix);
  if(key=="reden"||key=="lachen")FormenSprache(key=="lachen",mix);
  leben?.Nach(this,freiGanz??key,dt);
 }
 public float KopfMass=>mass.portraets[736+kopf];
 public void Original(int nr){
   laut=default;sprechanteil=0;
   int start=838*nr;var d=mass.portraets;
   for(int j=0;j<gelenke.Length;j++){
     stelle[j]=Daten.V(d,start+j*7);
     drehung[j]=Daten.Q(d,start+j*7+3);
   }
   Array.Copy(d,start+714,formen,0,20);
   werte[3]=d[start+734];werte[4]=d[start+735];hoehe=0;
 }
 public Hammerkampf schlag; // Kampfgriff mit beiden Händen, liegt über allen anderen Schichten (O70)
 public void Anwenden(){
  schlag?.Nach(this);
  var rot=pivot.rotation;Vector3 v=Vector3.up*hoehe;
  foreach(int i in mass.folge){
   gelenke[i].SetPositionAndRotation(pivot.TransformPoint(stelle[i]+v),rot*drehung[i]*achsen[i]);
  }
  if(!haut)return;
  for(int i=0;i<mass.skin.Length;i++)haut.SetBlendShapeWeight(i,100*formen[mass.skin[i]]);
  for(int i=0;i<mass.legs.Length;i++)beine.SetBlendShapeWeight(i,100*formen[mass.legs[i]]);
  Mundraum.Stellen(zunge,laut,formen[7],sprechanteil);
  wimpern.SetBlendShapeWeight(0,100*formen[0]);wimpern.SetBlendShapeWeight(1,100*formen[6]);
  nachform?.Invoke();
 }
 public void Passform(float blick,float freude,float schwung){
  float ruhe=Mathf.Clamp01(1-blick-freude-schwung);
  foreach(var r in kleid){
    int n=Nachlauf.Basis(r.sharedMesh);
    for(int i=0;i<n;i++){
     int key=4-n+i;
     r.SetBlendShapeWeight(i,100*(key==0?ruhe:key==1?blick:key==2?freude:schwung));
    }
  }
 }
}
}
