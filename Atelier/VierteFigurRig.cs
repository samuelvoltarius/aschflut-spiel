using System;
using System.Linq;
using UnityEngine;
namespace Aschflut {
// Prototype bridge for a separately imported, clothed fourth model.
// This does not register a playable character or alter the existing three.
public sealed class VierteFigurRig {
 public const string FigurenId="mensch.maennlich.01";
 readonly Mass mass;
 readonly Transform pivot;
 readonly Transform[] bones;
 readonly Quaternion[] axes;
 readonly Vector3[] stelle;
 readonly Quaternion[] drehung;
 public float MaxBindAbweichung {get; private set;}
 public VierteFigurRig(Transform ort, Mass bewegung) {
  if(ort==null||bewegung==null)throw new ArgumentNullException();
  pivot=ort;mass=bewegung;
  var all=ort.GetComponentsInChildren<Transform>(true);
  bones=new Transform[mass.names.Length];axes=new Quaternion[bones.Length];stelle=new Vector3[bones.Length];drehung=new Quaternion[bones.Length];
  for(int j=0;j<bones.Length;j++){
   var found=all.Where(a=>a.name==mass.names[j]).ToArray();
   if(found.Length!=1)throw new InvalidOperationException("Gelenk fehlt oder ist doppelt: "+mass.names[j]);
   bones[j]=found[0];var refQ=Daten.Q(mass.refPose,j*7+3);
   axes[j]=Quaternion.Inverse(refQ)*Quaternion.Inverse(pivot.rotation)*bones[j].rotation;
   MaxBindAbweichung=Mathf.Max(MaxBindAbweichung,Vector3.Distance(pivot.InverseTransformPoint(bones[j].position),Daten.V(mass.refPose,j*7)));
  }
  // Refuse to silently deform a differently bound imported model.
  if(MaxBindAbweichung>.001f)throw new InvalidOperationException("Rig-Referenzpose weicht ab: "+MaxBindAbweichung+" m");
 }
 public void Bewegung(string name,float sekunden,bool schleife=true){
  if(!mass.nachName.TryGetValue(name,out var c))throw new ArgumentException("Unbekannte Bewegung: "+name);
  float zeit=c.Zeit(sekunden,schleife), u=Mathf.Clamp01(zeit/c.duration)*(c.count-1);
  int i=Mathf.Min((int)u,c.count-2),a=c.offset+c.length*i,b=a+c.length;float f=u-i;
  for(int j=0;j<bones.Length;j++){
   int k=j*7;
   stelle[j]=Vector3.LerpUnclamped(Daten.V(mass.daten,a+k),Daten.V(mass.daten,b+k),f);
   drehung[j]=Quaternion.SlerpUnclamped(Daten.Q(mass.daten,a+k+3),Daten.Q(mass.daten,b+k+3),f);
  }
  // Mass.Lade calls GelenkKurven.Binde, so samples are parent-relative.
  // Compose the whole hierarchy before applying positions in world space.
  GelenkKurven.Verbinde(mass,stelle,drehung);
  foreach(int j in mass.folge)bones[j].SetPositionAndRotation(pivot.TransformPoint(stelle[j]),pivot.rotation*drehung[j]*axes[j]);
 }
 // The source rig remains responsible for all gameplay poses and IK.  Copy
 // its actual animated bones, including post-animation hand/foot corrections.
 public void Folge(Skelett quelle){
  if(quelle==null||quelle.mass.names.Length!=bones.Length)throw new ArgumentException("Inkompatibles Bewegungsrig");
  foreach(int j in mass.folge){
   if(quelle.mass.names[j]!=mass.names[j])throw new InvalidOperationException("Gelenkreihenfolge "+mass.names[j]);
   var src=quelle.gelenke[j];
   bones[j].SetPositionAndRotation(src.position,src.rotation*Quaternion.Inverse(quelle.achsen[j])*axes[j]);
  }
 }
 public Transform Gelenk(string name)=>bones[mass.nr[name]];
}
}
