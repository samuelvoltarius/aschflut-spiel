using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Tangentialebenen der echten Haut an Rumpf, Hüfte und Armen, als Ergänzung zu
// BeinKontakt. Die Kapseln in Gewebe treffen diese Formen nur grob: Schleier und
// Ärmelbänder liefen deshalb bis zu 4 cm durch Unterarm und Taille.
// Eine ausgedünnte Hautauswahl (~1 Punkt je 11 mm) wird einmal je Bild geformt.
public sealed partial class Rumpfkontakt {
 const int U=88,V=72,D=72;
 const float Zellen=40,Raster=.011f,Suche=.040f;
 readonly Skelett rig;
 readonly StoffKern.B[] binde;
 readonly Vector3[] basis,richtung,ort,normal;
 readonly Matrix4x4[] bind,pose;
 readonly Transform[] knochen;
 readonly bool[] arm;
 readonly int[] feld=new int[U*V*D],next,besetzt;
 int anzahl;
 float hoehe;
 public int Punkte=>ort.Length;
 public Rumpfkontakt(Spielerin h){
    rig=h.rig;var haut=rig.haut;var m=haut.sharedMesh;
    var v=m.vertices;var n=m.normals;var w=m.boneWeights;var tri=m.triangles;
    knochen=haut.bones;bind=m.bindposes;pose=new Matrix4x4[bind.Length];
    var frei=new bool[knochen.Length];
    for(int i=0;i<frei.Length;i++){
      string s=knochen[i]?knochen[i].name:"";
      frei[i]=s.StartsWith("spine")||s.StartsWith("clavicle")||s=="pelvis"||s.StartsWith("thigh")||s.StartsWith("upperarm")||s.StartsWith("lowerarm")||s.StartsWith("arm_twist")||s.StartsWith("fore_twist")||s.StartsWith("hand")||s.StartsWith("fold");
    }
    // Schneiderkoordinaten: Mundraum, Lider und andere Innenflächen liegen über 1.5 m und bleiben draußen.
    var rest=new List<Vector3>();m.GetUVs(1,rest);
    var benutzt=new HashSet<Vector3Int>();var wahl=new List<int>();
    var da=new bool[v.Length];foreach(int i in tri)da[i]=true;
    for(int i=0;i<v.Length;i++){
      if(!da[i]||rest[i].y<.70f||rest[i].y>1.53f)continue;
      var b=w[i];if(!frei[b.boneIndex0])continue;
      if(!benutzt.Add(Vector3Int.FloorToInt(rest[i]/Raster)))continue;
      // Über dem Innenteil der Abdeckung zählt dessen glatte Fläche, nicht die Haut darunter.
      if(Abdeckung.Form(rest[i])>.004f)continue;
      wahl.Add(i);
    }
    var netz=h.abdeckung.Netz;var iv=netz.vertices;var ni=netz.normals;var iw=netz.boneWeights;var ir=new List<Vector3>();netz.GetUVs(1,ir);
    int haut0=wahl.Count;benutzt.Clear();
    for(int i=0;i<iv.Length;i++)if(Abdeckung.Form(ir[i])>.004f&&benutzt.Add(Vector3Int.FloorToInt(ir[i]/Raster)))wahl.Add(i);
    int z=wahl.Count;
    arm=new bool[z];basis=new Vector3[z];richtung=new Vector3[z];ort=new Vector3[z];normal=new Vector3[z];binde=new StoffKern.B[z];next=new int[z];besetzt=new int[z];
    for(int i=0;i<z;i++){int k=wahl[i];bool a=i<haut0;arm[i]=a&&Arm(knochen[w[k].boneIndex0]);basis[i]=a?v[k]:iv[k];richtung[i]=a?n[k]:ni[k];binde[i]=new StoffKern.B(a?w[k]:iw[k]);}
 }
 static bool Arm(Transform t){string s=t?t.name:"";return !(s.StartsWith("spine")||s.StartsWith("clavicle")||s=="pelvis"||s.StartsWith("thigh")||s.StartsWith("fold"));}
 int Index(Vector3 q){
    int i=(int)(q.x*Zellen+44),j=(int)((q.y-hoehe-.55f)*Zellen),k=(int)(q.z*Zellen+36);
    if(i<1||i>=U-1||j<1||j>=V-1||k<1||k>=D-1)return -1;
    return (k*V+j)*U+i;
 }
 // Ohne laufende Bahnen gäbe es nur alte Punkte; dann lieber gar kein Kontakt.
 public void Leeren(){for(int i=0;i<anzahl;i++)feld[besetzt[i]]=0;anzahl=0;}
 // Knochenlage lesen; muss vor Tick auf dem Hauptfaden laufen, Tick selbst rechnet nur mit Feldern.
 public void Lage(){
    var inv=rig.pivot.worldToLocalMatrix;
    for(int k=0;k<pose.Length;k++)pose[k]=inv*knochen[k].localToWorldMatrix*bind[k];
 }
 public void Tick(){
    Leeren();hoehe=rig.hoehe;
    if(!StoffKern.an||StoffKern.AschForme(0,ort.Length,pose.Length,pose,binde,basis,richtung,ort,normal)!=0)
     for(int i=0;i<ort.Length;i++){
      var b=binde[i];var v=basis[i];var n=richtung[i];
      var x=pose[b.i].MultiplyPoint3x4(v)*b.a;var y=pose[b.i].MultiplyVector(n)*b.a;
      if(b.b>0){x+=pose[b.j].MultiplyPoint3x4(v)*b.b;y+=pose[b.j].MultiplyVector(n)*b.b;}
      if(b.c>0){x+=pose[b.k].MultiplyPoint3x4(v)*b.c;y+=pose[b.k].MultiplyVector(n)*b.c;}
      if(b.d>0){x+=pose[b.l].MultiplyPoint3x4(v)*b.d;y+=pose[b.l].MultiplyVector(n)*b.d;}
      ort[i]=x;normal[i]=y.normalized;
     }
    for(int i=0;i<ort.Length;i++){
      int k=Index(ort[i]);if(k<0)continue;
      if(feld[k]==0)besetzt[anzahl++]=k;
      next[i]=feld[k];feld[k]=1+i;
    }
 }
 // Hebt q bis abstand über die nächste Hautstelle, höchstens um hub je Aufruf.
 // nurRumpf: ohne Arme und Hände. Eine Hand vor der Brust gehört vor die Seide, nicht dahinter.
 public bool Beruehre(ref Vector3 q,float abstand,float hub,bool nurRumpf=false){
    int t=Index(q);if(t<0)return false;
    float best=Suche*Suche;int nah=-1;
    for(int a=-U*V;a<=U*V;a+=U*V)
     for(int b=-U;b<=U;b+=U)
      for(int c=t+a+b-1;c<=t+a+b+1;c++)
       for(int k=feld[c]-1;k>=0;k=next[k]-1){
         if(nurRumpf&&arm[k])continue;
         ref var p=ref ort[k];
         float x=p.x-q.x,y=p.y-q.y,z=p.z-q.z,d2=x*x+y*y+z*z;
         if(d2<best){best=d2;nah=k;}
       }
    if(nah<0)return false;
    var n=normal[nah];float luft=Vector3.Dot(n,q-ort[nah]);
    if(luft>=abstand)return false;
    q+=n*Min(hub,abstand-luft);return true;
 }
}
}
