using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Mund- und Brauenformen für die vierte Figur. Das eingeführte Netz kennt nur Lid, Blick und Lächeln:
// Männer und Dorfleute konnten den Mund nicht öffnen und keine Braue heben. Die Formen entstehen beim
// Laden an einer Kopie des Netzes, das gemeinsame Vorbild bleibt unberührt. Gelenke und Datei ändern sich nicht.
public static class FalkMund {
 public static readonly string[] Namen={"Kiefer","Mundbreit","Mundrund","Lippenschluss","Brauenhoch","Sorge"};
 const float Winkel=10;                                 // Grad bei voller Kieferöffnung
 static readonly Vector3 Gelenk=new Vector3(0,1.662f,.052f);
 static Vector4[] tafel;
 static readonly Dictionary<Mesh,Mesh> fertig=new Dictionary<Mesh,Mesh>();
 static void Lade(){
  if(tafel!=null)return;var b=Convert.FromBase64String(Mundtafel.Daten);var t=new Vector4[b.Length/7];
  for(int i=0;i<t.Length;i++){int k=i*7;t[i]=new Vector4(BitConverter.ToInt16(b,k)*1e-5f,1.6f+BitConverter.ToInt16(b,k+2)*1e-5f,BitConverter.ToInt16(b,k+4)*1e-5f,b[k+6]/255f);}
  tafel=t;
 }
 // Vor der ersten Pose rufen: die Gelenke müssen in der Bindelage stehen.
 public static bool Erweitern(GameObject modell,Transform wurzel){
  bool gut=false;
  var alle=modell.GetComponentsInChildren<SkinnedMeshRenderer>(true);Array.Sort(alle,(a,b)=>(a.name=="Gesicht_und_Haende"?0:1)-(b.name=="Gesicht_und_Haende"?0:1));
  foreach(var r in alle){
   bool haut=r.name=="Gesicht_und_Haende";if(!haut&&r.name!="Brauen_Augenwinkel")continue;
   var n=Netz(r,wurzel,haut);if(!n)continue;r.sharedMesh=n;gut|=haut;
  }
  return gut;
 }
 static Mesh Netz(SkinnedMeshRenderer r,Transform wurzel,bool haut){
  var alt=r.sharedMesh;if(!alt)return null;if(fertig.TryGetValue(alt,out var da)&&da)return da;
  if(alt.GetBlendShapeIndex(Namen[haut?0:4])>=0)return alt; // bringt eigene Formen mit (figurenbau): nichts dazurechnen
  if(!alt.isReadable){if(Ablauf.Test)Ablauf.Log("Mundformen · "+r.name+" ist nicht lesbar");return null;}
  Lade();
  int kopf=Array.FindIndex(r.bones,b=>b&&b.name=="head");if(kopf<0)return null;
  var p=alt.vertices;
  // Die Gelenke stehen hier schon in der Bezugspose. Gesucht ist die Lage des Netzes in der Bindepose.
  var lage=wurzel.worldToLocalMatrix*r.transform.localToWorldMatrix;
  if(haut&&Abstand(p,Matrix4x4.identity)<Abstand(p,lage))lage=Matrix4x4.identity;else if(!haut&&kopfDa)lage=netzLage;
  if(haut){netzLage=lage;kopfNachRuhe=lage*alt.bindposes[kopf].inverse;kopfDa=true;}
  var rueck=lage.inverse;var nor=alt.normals;int n=p.Length;var d=new Vector3[6][];for(int i=0;i<6;i++)d[i]=new Vector3[n];var dn=new Vector3[n];
  var dreh=Quaternion.AngleAxis(Winkel,Vector3.right);int treffer=0;float fern=0;var lo=Vector3.one*9;var hi=-lo;float rand=0;int rz=0;
  for(int i=0;i<n;i++){
   var q=lage.MultiplyPoint3x4(p[i]);lo=Vector3.Min(lo,q);hi=Vector3.Max(hi,q);if(q.y<1.5f)continue;
   void Setze(int k,Vector3 v)=>d[k][i]=rueck.MultiplyVector(v);
   if(haut){
    float w=Anteil(q,out float nah);if(q.z>.13f&&Abs(q.y-1.63f)<.02f&&Abs(q.x)<.03f){rand+=nah;rz++;}if(nah<.0004f){treffer++;fern=Max(fern,nah);}else w=0;
    if(w>0){Setze(0,(Gelenk+dreh*(q-Gelenk)-q)*w);var a=lage.MultiplyVector(nor[i]);dn[i]=rueck.MultiplyVector(Quaternion.Slerp(Quaternion.identity,dreh,w)*a-a);}
    if(q.z>.09f&&q.y<1.675f&&q.y>1.575f){
     float sx=Sign(q.x),ax=Abs(q.x);
     float ecke=Glocke(ax-.027f,.013f)*Glocke(q.y-1.6235f,.012f),lippe=Glocke(ax,.021f)*Glocke(q.y-1.6225f,.012f)*Weich(InverseLerp(.135f,.158f,q.z));
     Setze(1,new Vector3(sx*.0042f,.0006f,-.0016f)*ecke+new Vector3(0,0,-.0009f)*lippe);
     Setze(2,new Vector3(-sx*.0062f,0,.0014f)*ecke+new Vector3(-q.x*.16f,(q.y>1.6231f?1:-1)*.0008f,.0046f)*lippe);
     Setze(3,new Vector3(0,(q.y>1.6231f?-1:1)*.0012f*Glocke(q.y-1.6231f,.007f),-.0014f)*lippe);
    }
   }
   if(q.z>.085f&&q.y>1.695f&&q.y<1.76f){
    float ax=Abs(q.x),hoch=Glocke(q.y-1.7165f,q.y<1.7165f?.0085f:.017f);
    Setze(4,new Vector3(0,.0052f,-.0006f)*hoch*Glocke(ax-.036f,.026f));
    Setze(5,new Vector3(-Sign(q.x)*.0024f*Weich(ax/.012f),-.0019f,.0008f)*hoch*Glocke(ax-.016f,.014f));
   }
  }
  var neu=UnityEngine.Object.Instantiate(alt);neu.name=alt.name+" · Mimik";neu.hideFlags=HideFlags.DontSave;
  for(int i=0;i<6;i++)if(haut||i>=4)neu.AddBlendShapeFrame(Namen[i],100,d[i],i==0?dn:null,null);
  fertig[alt]=neu;
  if(Ablauf.Test)Ablauf.Log("Mundformen · "+r.name+" · "+n+" Punkte, "+treffer+" am Kiefer, größter Abstand "+(fern*1000).ToString("F3")+" mm · Mund im Mittel "+(rand/Max(1,rz)*1000).ToString("F3")+" mm · Lage "+lo.ToString("F4")+" bis "+hi.ToString("F4"));
  return neu;
 }
 // Bindelage des Gesichtsnetzes in Kopfkoordinaten, gültig nach Erweitern.
 internal static Matrix4x4 Lage=>netzLage;
 static Matrix4x4 netzLage,kopfNachRuhe;static bool kopfDa;
 static float Abstand(Vector3[] p,Matrix4x4 m){float s=0;int n=0;for(int i=0;i<p.Length;i+=7){var q=m.MultiplyPoint3x4(p[i]);if(q.y<1.61f||q.y>1.64f||q.z<.14f||Abs(q.x)>.02f)continue;Anteil(q,out float nah);s+=nah;n++;}return n<5?9:s/n;}
 static float Glocke(float x,float s)=>Exp(-x*x/(2*s*s));
 static float Weich(float x){x=Clamp01(x);return x*x*(3-2*x);}
 static float Anteil(Vector3 q,out float nah){
  float best=1,w=0;for(int k=0;k<tafel.Length;k++){float x=tafel[k].x-q.x,y=tafel[k].y-q.y,z=tafel[k].z-q.z,s=x*x+y*y+z*z;if(s<best){best=s;w=tafel[k].w;}}
  nah=Sqrt(best);return w;
 }
 // Der gestutzte Bart hängt starr am Kopfgelenk. Hier folgt er dem Kiefer: gleiche Drehung, Anteil der nächsten Hautpunkte.
 public static SkinnedMeshRenderer Bart(GameObject bart,Transform wurzel){
  var filter=bart?bart.GetComponent<MeshFilter>():null;var bild=bart?bart.GetComponent<MeshRenderer>():null;if(!filter||!bild||!filter.sharedMesh||!filter.sharedMesh.isReadable)return null;
  Lade();if(!kopfDa)return null;var m=filter.sharedMesh;var lage=kopfNachRuhe;var rueck=lage.inverse;var p=m.vertices;var d=new Vector3[p.Length];var dreh=Quaternion.AngleAxis(Winkel,Vector3.right);
  for(int i=0;i<p.Length;i++){
   var q=lage.MultiplyPoint3x4(p[i]);float summe=0,wert=0;
   for(int k=0;k<tafel.Length;k++){float x=tafel[k].x-q.x,y=tafel[k].y-q.y,z=tafel[k].z-q.z,s=x*x+y*y+z*z;if(s>.0004f)continue;float g=1/(s*s+1e-11f);summe+=g;wert+=g*tafel[k].w;}
   if(summe>0)d[i]=rueck.MultiplyVector((Gelenk+dreh*(q-Gelenk)-q)*(wert/summe));
  }
  m.AddBlendShapeFrame(Namen[0],100,d,null,null);
  // Ein Gelenk mit vollem Gewicht: so folgt der Bart im selben Bild wie Haut und Haar.
  var gewicht=new BoneWeight[p.Length];for(int i=0;i<gewicht.Length;i++)gewicht[i]=new BoneWeight{boneIndex0=0,weight0=1};m.boneWeights=gewicht;m.bindposes=new[]{Matrix4x4.identity};
  var stoff=bild.sharedMaterials;var schatten=bild.shadowCastingMode;bool empf=bild.receiveShadows;UnityEngine.Object.DestroyImmediate(bild);UnityEngine.Object.DestroyImmediate(filter);
  var s2=bart.AddComponent<SkinnedMeshRenderer>();s2.sharedMesh=m;s2.sharedMaterials=stoff;s2.shadowCastingMode=schatten;s2.receiveShadows=empf;s2.bones=new[]{bart.transform};s2.rootBone=bart.transform;s2.localBounds=m.bounds;s2.quality=SkinQuality.Bone1;s2.updateWhenOffscreen=true;
  return s2;
 }
}
}
