using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// Kombiniert alle starren Teile eines Tieres zu einem Mesh mit wenigen Untermeshes.
// Nur Flügel und Beingruppen bleiben eigene kleine Meshes, weil sich allein diese bewegen.
static class UferinsektenForm {
 sealed class Netz {
  readonly List<Vector3>[] ecken;
  readonly List<int>[] dreiecke;
  public Netz(int teile){
   ecken=new List<Vector3>[teile];dreiecke=new List<int>[teile];
   for(int i=0;i<teile;i++){ecken[i]=new List<Vector3>();dreiecke[i]=new List<int>();}
  }
  void Dreieck(int teil,int a,int b,int c){var t=dreiecke[teil];t.Add(a);t.Add(b);t.Add(c);}
  public void Ellipsoid(int teil,Vector3 mitte,Vector3 rad,int seg,int ring){
   var v=ecken[teil];int start=v.Count;
   for(int i=0;i<=ring;i++){
    float phi=-PI*.5f+PI*i/ring;float y=Sin(phi),q=Cos(phi);
    for(int j=0;j<seg;j++){float th=2*PI*j/seg;v.Add(mitte+new Vector3(Cos(th)*q*rad.x,y*rad.y,Sin(th)*q*rad.z));}
   }
   for(int i=0;i<ring;i++)for(int j=0;j<seg;j++){
    int a=start+i*seg+j,b=start+i*seg+(j+1)%seg,c=start+(i+1)*seg+j,d=start+(i+1)*seg+(j+1)%seg;
    if(i>0)Dreieck(teil,a,c,b);
    if(i<ring-1)Dreieck(teil,b,c,d);
   }
  }
  public void Rohr(int teil,Vector3 a,Vector3 b,float ra,float rb,int seg,bool kappeA=true,bool kappeB=true){
   Vector3 w=b-a;float l=w.magnitude;if(l<.00001f)return;w/=l;
   Vector3 u=Abs(w.y)<.92f?Vector3.Cross(w,Vector3.up):Vector3.Cross(w,Vector3.right);
   u=u.normalized;Vector3 v=Vector3.Cross(u,w);
   var punkte=ecken[teil];int start=punkte.Count;
   for(int i=0;i<seg;i++){float th=2*PI*i/seg;Vector3 d=Cos(th)*u+Sin(th)*v;punkte.Add(a+d*ra);}
   for(int i=0;i<seg;i++){float th=2*PI*i/seg;Vector3 d=Cos(th)*u+Sin(th)*v;punkte.Add(b+d*rb);}
   for(int j=0;j<seg;j++){
    int j2=(j+1)%seg;int a0=start+j,a1=start+j2,b0=start+seg+j,b1=start+seg+j2;
    Dreieck(teil,a0,b0,a1);Dreieck(teil,a1,b0,b1);
   }
   if(kappeA){
    int c=punkte.Count;punkte.Add(a);
    for(int j=0;j<seg;j++)Dreieck(teil,c,start+j,start+(j+1)%seg);
   }
   if(kappeB){
    int c=punkte.Count;punkte.Add(b);
    for(int j=0;j<seg;j++)Dreieck(teil,c,start+seg+(j+1)%seg,start+seg+j);
   }
  }
  public void Fluegel(int teil,float seite,float laenge,float[] halb,float dicke){
   var punkte=ecken[teil];int n=halb.Length;
   for(int schale=0;schale<2;schale++){
    bool oben=schale==0;float y=oben?dicke:-dicke;int start=punkte.Count;
    for(int i=0;i<n;i++){
     float u=i/(float)(n-1);float x=seite*laenge*u;float zc=-.0009f*u*u*laenge/.023f;float w=halb[i];
     punkte.Add(new Vector3(x,y,zc+w));punkte.Add(new Vector3(x,y,zc-w));
    }
    for(int i=0;i<n-1;i++){
     int le0=start+i*2,te0=le0+1,le1=start+(i+1)*2,te1=le1+1;
     if(seite>0f){
      if(oben){Dreieck(teil,te0,le0,te1);Dreieck(teil,le0,le1,te1);}
      else{Dreieck(teil,te0,te1,le0);Dreieck(teil,le0,te1,le1);}
     }else{
      if(oben){Dreieck(teil,te0,te1,le0);Dreieck(teil,le0,te1,le1);}
      else{Dreieck(teil,te0,le0,te1);Dreieck(teil,le0,le1,te1);}
     }
    }
   }
  }
  public void Ring(int teil,int seg,float innen,float aussen){
   var punkte=ecken[teil];
   for(int schale=0;schale<2;schale++){
    bool oben=schale==0;int start=punkte.Count;
    for(int j=0;j<seg;j++){float th=2*PI*j/seg;float cx=Cos(th),sz=Sin(th);punkte.Add(new Vector3(cx*innen,0,sz*innen));punkte.Add(new Vector3(cx*aussen,0,sz*aussen));}
    for(int j=0;j<seg;j++){
     int j2=(j+1)%seg;int i0=start+j*2,o0=i0+1,i1=start+j2*2,o1=i1+1;
     if(oben){Dreieck(teil,i0,i1,o0);Dreieck(teil,o0,i1,o1);}
     else{Dreieck(teil,i0,o0,i1);Dreieck(teil,o0,o1,i1);}
    }
   }
  }
  public Mesh Bau(string name){
   var m=new Mesh{name=name};var alle=new List<Vector3>();int teile=ecken.Length;int[] versatz=new int[teile];
   for(int i=0;i<teile;i++){versatz[i]=alle.Count;alle.AddRange(ecken[i]);}
   m.SetVertices(alle);m.subMeshCount=teile;
   for(int i=0;i<teile;i++){
    var t=dreiecke[i];var idx=new int[t.Count];
    for(int k=0;k<t.Count;k++)idx[k]=t[k]+versatz[i];
    m.SetTriangles(idx,i);
   }
   m.RecalculateNormals();m.RecalculateBounds();return m;
  }
 }
 // 0 Chitin, 1 Iris A, 2 Iris B, 3 Auge. Das Modell ist etwa 4,7 cm lang und wird
 // am Objekt auf 0,86 skaliert; damit bleibt es eine kleine, plausible Kleinlibelle.
 public static Mesh LibellenKoerper(){
  var n=new Netz(4);
  n.Ellipsoid(0,new Vector3(0,.0002f,.0175f),new Vector3(.0028f,.0029f,.0030f),8,4);
  n.Ellipsoid(3,new Vector3(-.0025f,.0010f,.0182f),new Vector3(.00195f,.00225f,.00205f),7,4);
  n.Ellipsoid(3,new Vector3(.0025f,.0010f,.0182f),new Vector3(.00195f,.00225f,.00205f),7,4);
  n.Ellipsoid(1,new Vector3(0,-.0018f,.0195f),new Vector3(.00135f,.00110f,.00105f),6,3);
  n.Ellipsoid(0,new Vector3(0,.0004f,.0105f),new Vector3(.00265f,.00265f,.0050f),8,4);
  n.Ellipsoid(1,new Vector3(-.00175f,.00125f,.0108f),new Vector3(.00115f,.00155f,.0037f),6,4);
  n.Ellipsoid(1,new Vector3(.00175f,.00125f,.0108f),new Vector3(.00115f,.00155f,.0037f),6,4);
  n.Ellipsoid(2,new Vector3(0,.00235f,.0105f),new Vector3(.00105f,.0010f,.0034f),6,4);
  for(int i=0;i<9;i++){
   float z0=.0057f-i*.00295f;float z1=z0-.00248f;
   float r0=Lerp(.00188f,.00102f,i/8f),r1=Lerp(.00180f,.00094f,i/8f);
   n.Rohr(i%2==0?1:2,new Vector3(0,0,z0),new Vector3(0,0,z1),r0,r1,7,true,true);
   n.Rohr(0,new Vector3(0,0,z1+.00012f),new Vector3(0,0,z1-.00028f),r1+.00010f,r1+.00005f,7,true,true);
  }
  n.Rohr(0,new Vector3(0,0,-.0208f),new Vector3(0,0,-.0238f),.00085f,.00035f,6,true,true);
  n.Rohr(0,new Vector3(-.00045f,.00015f,-.0228f),new Vector3(-.00105f,.00035f,-.0262f),.00030f,.00012f,5,true,true);
  n.Rohr(0,new Vector3(.00045f,.00015f,-.0228f),new Vector3(.00105f,.00035f,-.0262f),.00030f,.00012f,5,true,true);
  for(int s=-1;s<=1;s+=2){
   float sx=s;
   n.Rohr(0,new Vector3(sx*.0016f,-.0018f,.0130f),new Vector3(sx*.0048f,-.0045f,.0152f),.00026f,.00020f,4,false,false);
   n.Rohr(0,new Vector3(sx*.0048f,-.0045f,.0152f),new Vector3(sx*.0036f,-.0062f,.0192f),.00020f,.00010f,4,false,false);
   n.Rohr(0,new Vector3(sx*.0019f,-.0020f,.0110f),new Vector3(sx*.0058f,-.0048f,.0100f),.00026f,.00020f,4,false,false);
   n.Rohr(0,new Vector3(sx*.0058f,-.0048f,.0100f),new Vector3(sx*.0043f,-.0063f,.0080f),.00020f,.00010f,4,false,false);
   n.Rohr(0,new Vector3(sx*.0018f,-.0018f,.0085f),new Vector3(sx*.0053f,-.0046f,.0040f),.00026f,.00020f,4,false,false);
   n.Rohr(0,new Vector3(sx*.0053f,-.0046f,.0040f),new Vector3(sx*.0039f,-.0063f,-.0010f),.00020f,.00010f,4,false,false);
  }
  return n.Bau("Kleinlibelle · Körper");
 }
 public static Mesh LibellenFluegel(bool rechts,bool vorder){
  var n=new Netz(1);float seite=rechts?1f:-1f;
  float laenge=vorder?.0245f:.0225f;
  float[] halb=vorder?new float[]{.00045f,.0019f,.0027f,.0027f,.00225f,.00145f,.0002f}:
                     new float[]{.00055f,.0022f,.0031f,.00325f,.00275f,.00175f,.00025f};
  n.Fluegel(0,seite,laenge,halb,.00013f);
  return n.Bau("Kleinlibelle · "+(vorder?"Vorderflügel":"Hinterflügel")+(rechts?" rechts":" links"));
 }
 // 0 Chitin, 1 Bernstein, 2 Auge. Körperlänge rund 1,7 cm, Beinspannweite rund 4,8 cm.
 public static Mesh WasserlaeuferKoerper(){
  var n=new Netz(3);
  n.Ellipsoid(0,new Vector3(0,.0062f,.0012f),new Vector3(.00215f,.00185f,.0038f),8,4);
  n.Ellipsoid(1,new Vector3(0,.00685f,.0014f),new Vector3(.00105f,.00085f,.0032f),7,4);
  n.Ellipsoid(0,new Vector3(0,.0061f,.0060f),new Vector3(.00165f,.00145f,.00195f),8,4);
  n.Ellipsoid(2,new Vector3(-.00135f,.0067f,.0068f),new Vector3(.00078f,.00088f,.00080f),6,3);
  n.Ellipsoid(2,new Vector3(.00135f,.0067f,.0068f),new Vector3(.00078f,.00088f,.00080f),6,3);
  n.Rohr(0,new Vector3(0,.0054f,.0076f),new Vector3(0,.0043f,.0098f),.00046f,.00020f,5,true,true);
  n.Rohr(0,new Vector3(-.0008f,.0068f,.0076f),new Vector3(-.0022f,.0072f,.0105f),.00018f,.00008f,4,false,false);
  n.Rohr(0,new Vector3(.0008f,.0068f,.0076f),new Vector3(.0022f,.0072f,.0105f),.00018f,.00008f,4,false,false);
  for(int i=0;i<5;i++){
   float z0=-.0020f-i*.00118f,z1=z0-.00102f;
   float r0=Lerp(.00155f,.00072f,i/4f),r1=Lerp(.00150f,.00062f,i/4f);
   n.Rohr(i%2==0?0:1,new Vector3(0,.00615f-i*.00012f,z0),new Vector3(0,.00610f-i*.00012f,z1),r0,r1,7,true,true);
  }
  n.Rohr(0,new Vector3(-.0003f,.0060f,-.0076f),new Vector3(-.0007f,.0060f,-.0094f),.00020f,.00008f,4,false,false);
  n.Rohr(0,new Vector3(.0003f,.0060f,-.0076f),new Vector3(.0007f,.0060f,-.0094f),.00020f,.00008f,4,false,false);
  return n.Bau("Wasserläufer · Körper");
 }
 public static Mesh WasserlaeuferBeine(bool rechts){
  var n=new Netz(1);float s=rechts?1f:-1f;
  n.Rohr(0,new Vector3(s*.0016f,.0060f,.0042f),new Vector3(s*.0046f,.0068f,.0094f),.00042f,.00032f,4,true,false);
  n.Rohr(0,new Vector3(s*.0046f,.0068f,.0094f),new Vector3(s*.0054f,.00045f,.0132f),.00030f,.00010f,4,false,false);
  n.Rohr(0,new Vector3(s*.0019f,.0060f,.0022f),new Vector3(s*.0084f,.0071f,.0028f),.00046f,.00034f,5,true,false);
  n.Rohr(0,new Vector3(s*.0084f,.0071f,.0028f),new Vector3(s*.0195f,.0069f,.0012f),.00032f,.00022f,5,false,false);
  n.Rohr(0,new Vector3(s*.0195f,.0069f,.0012f),new Vector3(s*.0240f,.00040f,-.0010f),.00022f,.00008f,4,false,false);
  n.Rohr(0,new Vector3(s*.0018f,.0060f,.0000f),new Vector3(s*.0065f,.0068f,-.0026f),.00044f,.00033f,5,true,false);
  n.Rohr(0,new Vector3(s*.0065f,.0068f,-.0026f),new Vector3(s*.0165f,.0066f,-.0095f),.00031f,.00021f,5,false,false);
  n.Rohr(0,new Vector3(s*.0165f,.0066f,-.0095f),new Vector3(s*.0195f,.00040f,-.0215f),.00021f,.00008f,4,false,false);
  return n.Bau("Wasserläufer · Beine "+(rechts?"rechts":"links"));
 }
 public static Mesh Ringwelle(){
  var n=new Netz(1);n.Ring(0,24,.84f,1f);return n.Bau("Ringwelle");
 }
}
}
