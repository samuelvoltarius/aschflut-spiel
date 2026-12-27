using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Sammelt gezimmerte, gedrechselte und genähte Teile in einem Netz je Baugruppe. So kostet der
// ganze Wagen nur einen Zeichenaufruf je Stoff. uv.x läuft in der Faser, uv.y quer dazu
// (1,6 m und 0,6 m je Einheit), jedes Teil beginnt an einer anderen Stelle im Holz.
internal sealed class Karrennetz {
 readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();
 readonly List<int>[] ix;readonly System.Random los;
 public Matrix4x4 Lage=Matrix4x4.identity;
 public Karrennetz(int stoffe,int saat){ix=new List<int>[stoffe];for(int i=0;i<stoffe;i++)ix[i]=new List<int>();los=new System.Random(saat);}
 public float Los(float a,float b)=>a+(b-a)*(float)los.NextDouble();
 int Punkt(Vector3 p,Vector3 nn,Vector2 t){v.Add(Lage.MultiplyPoint3x4(p));n.Add(Lage.MultiplyVector(nn).normalized);uv.Add(t);return v.Count-1;}
 // Reihenfolge der Ecken nach der Normalen richten, damit auch der Schatten stimmt.
 void Dreieck(int a,int b,int c,int stoff){
  if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),n[a]+n[b]+n[c])<0){int x=b;b=c;c=x;}
  ix[stoff].Add(a);ix[stoff].Add(b);ix[stoff].Add(c);
 }
 void Viereck(int a,int b,int c,int d,int stoff){Dreieck(a,b,c,stoff);Dreieck(a,c,d,stoff);}
 // Balken, Bohle, Seil oder Band entlang einer Mittellinie. fase<0: runder Querschnitt mit weichen Normalen.
 public void Zug(Vector3[] m,Vector3 quer,Func<float,Vector2> mass,float fase,int stoff,int stirn=-1){
  bool rund=fase<0;int k=rund?8:fase==0?4:8,l=m.Length;if(stirn<0)stirn=stoff;
  float lang=0,uo=Los(0,9),vo=Los(0,9);var ringe=new Vector3[l,k];var norm=new Vector3[l,k];var strecke=new float[l];var umfang=new float[k+1];
  for(int i=1;i<l;i++)strecke[i]=lang+=Vector3.Distance(m[i],m[i-1]);
  for(int i=0;i<l;i++){
   var t=(m[Mathf.Min(l-1,i+1)]-m[Mathf.Max(0,i-1)]).normalized;var s=Vector3.ProjectOnPlane(quer,t).normalized;var h=Vector3.Cross(t,s);var g=mass(lang>0?strecke[i]/lang:0)*.5f;
   for(int j=0;j<k;j++){
    Vector2 e;if(rund){float a=(j+.5f)*2*Mathf.PI/k;e=new Vector2(Mathf.Cos(a)*g.x,Mathf.Sin(a)*g.y);}
    else if(k==4)e=new Vector2(j==0||j==3?g.x:-g.x,j<2?g.y:-g.y);
    else{float f=Mathf.Min(fase,Mathf.Min(g.x,g.y)*.8f);int q=j/2;float sx=q==0||q==3?1:-1,sy=q<2?1:-1;bool seitlich=(j%2==0)==(q%2==0);e=new Vector2(sx*(seitlich?g.x:g.x-f),sy*(seitlich?g.y-f:g.y));}
    ringe[i,j]=m[i]+s*e.x+h*e.y;norm[i,j]=rund?(s*(e.x/Mathf.Max(1e-5f,g.x*g.x))+h*(e.y/Mathf.Max(1e-5f,g.y*g.y))).normalized:Vector3.zero;
    if(i==0&&j>0)umfang[j]=umfang[j-1]+Vector3.Distance(ringe[0,j],ringe[0,j-1]);
   }
   if(i==0)umfang[k]=umfang[k-1]+Vector3.Distance(ringe[0,0],ringe[0,k-1]);
  }
  Vector2 T(int i,float u)=>new Vector2(uo+strecke[i]/1.6f,vo+u/.6f);
  for(int j=0;j<k;j++){
   int j1=(j+1)%k,alt=0;
   for(int i=0;i<l;i++){
    var a=ringe[i,j];var b=ringe[i,j1];Vector3 na,nb;
    if(rund){na=norm[i,j];nb=norm[i,j1];}
    else{var laengs=m[Mathf.Min(l-1,i+1)]-m[Mathf.Max(0,i-1)];na=Vector3.Cross(b-a,laengs).normalized;if(Vector3.Dot(na,(a+b)*.5f-m[i])<0)na=-na;nb=na;}
    int neu=Punkt(a,na,T(i,umfang[j]));Punkt(b,nb,T(i,umfang[j+1]));
    if(i>0)Viereck(alt,alt+1,neu+1,neu,stoff);alt=neu;
   }
  }
  // Hirnholz: die Ringe laufen quer über die Stirn.
  for(int e=0;e<2;e++){
   int i=e==0?0:l-1;var aus=(e==0?m[0]-m[1]:m[l-1]-m[l-2]).normalized;int z=Punkt(m[i],aus,new Vector2(uo,vo));
   for(int j=0;j<k;j++){var d=ringe[i,j]-m[i];Punkt(ringe[i,j],aus,new Vector2(uo+.02f*(j%2),vo+Vector3.Dot(d,quer)*1.7f+d.magnitude*.6f));}
   for(int j=0;j<k;j++)Dreieck(z,z+1+j,z+1+(j+1)%k,stirn);
  }
 }
 // Gerade Bohle mit Fase; leicht verzogen und nicht ganz auf Maß, wie von Hand gesägt.
 public void Bohle(Vector3 a,Vector3 b,Vector3 quer,float breit,float dick,int stoff,float fase=.006f,float unruhe=1,int stirn=-1){
  const int l=5;var m=new Vector3[l];var hoch=Vector3.Cross((b-a).normalized,quer).normalized;float bogen=Los(-.004f,.004f)*unruhe,schief=Los(-.003f,.003f)*unruhe;
  for(int i=0;i<l;i++){float t=i/(l-1f);m[i]=Vector3.Lerp(a,b,t)+hoch*(bogen*4*t*(1-t))+quer*(schief*(2*t-1)+Los(-.001f,.001f)*unruhe);}
  float w1=Los(.97f,1.01f),w2=Los(.97f,1.01f),d=Los(.95f,1.03f);Zug(m,quer,t=>new Vector2(breit*(unruhe>0?Mathf.Lerp(w1,w2,t):1),dick*(unruhe>0?d:1)),fase,stoff,stirn);
 }
 public void Linie(Vector3 a,Vector3 b,Vector3 quer,float breit,float dick,int stoff,float fase=0)=>Bohle(a,b,quer,breit,dick,stoff,fase,0);
 // Rundes Teil von der Drehbank. profil: x Halbmesser, y Lage auf der Achse. Kanten bleiben hart, wenn weich falsch ist.
 public void Dreh(Vector3 mitte,Quaternion lage,Vector2[] profil,int seg,int stoff,bool weich=false,bool umlaufend=false,Func<Vector3,Vector3> form=null){
  float uo=Los(0,9),vo=Los(0,9),weg=0;int l=profil.Length;
  Vector2 Kante(int i){var d=profil[i+1]-profil[i];return new Vector2(d.y,-d.x).normalized;}
  for(int i=0;i<l-1;i++){
   var a=profil[i];var b=profil[i+1];float s=Vector2.Distance(a,b);if(s<1e-6f)continue;var na=Kante(i);var nb=na;
   if(weich){if(i>0)na=(na+Kante(i-1)).normalized;if(i<l-2)nb=(nb+Kante(i+1)).normalized;}
   int start=v.Count;float r=Mathf.Max(a.x,b.x);
   for(int j=0;j<=seg;j++){
    float w=j*2*Mathf.PI/seg,c=Mathf.Cos(w),z=Mathf.Sin(w);
    for(int e=0;e<2;e++){
     var q=e==0?a:b;var nq=e==0?na:nb;var p=new Vector3(c*q.x,q.y,z*q.x);if(form!=null)p=form(p);float um=w*r,laengs=weg+(e==0?0:s);
     Punkt(mitte+lage*p,lage*new Vector3(c*nq.x,nq.y,z*nq.x),umlaufend?new Vector2(uo+um/1.6f,vo+laengs/.6f):new Vector2(uo+laengs/1.6f,vo+um/.6f));
    }
   }
   for(int j=0;j<seg;j++){int k=start+j*2;Viereck(k,k+1,k+3,k+2,stoff);}weg+=s;
  }
 }
 public void Nagel(Vector3 p,Vector3 aus,int stoff,float r=.009f)=>Dreh(p,Quaternion.FromToRotation(Vector3.up,aus),new[]{new Vector2(r,-.001f),new Vector2(r*.8f,r*.45f),new Vector2(0,r*.6f)},6,stoff);
 // Tuch oder Sack als Gitter; die Normalen folgen den Falten und zeigen von mitte weg.
 public void Gitter(Vector3[,] p,int stoff,Func<int,int,Vector3> aus,float uvx=1,float uvy=1){
  int a=p.GetLength(0),b=p.GetLength(1),start=v.Count;float uo=Los(0,9),vo=Los(0,9);bool zu=(p[0,b/3]-p[a-1,b/3]).sqrMagnitude<1e-8f;
  for(int i=0;i<a;i++)for(int j=0;j<b;j++){
   var du=p[i<a-1?i+1:zu?1:i,j]-p[i>0?i-1:zu?a-2:i,j];var dv=p[i,Mathf.Min(b-1,j+1)]-p[i,Mathf.Max(0,j-1)];var nn=Vector3.Cross(du,dv);var soll=aus(i,j);
   if(nn.sqrMagnitude<1e-12f)nn=soll;else if(Vector3.Dot(nn,soll)<0)nn=-nn;Punkt(p[i,j],nn.normalized,new Vector2(uo+uvx*i/(a-1f),vo+uvy*j/(b-1f)));
  }
  for(int i=0;i<a-1;i++)for(int j=0;j<b-1;j++){int k=start+i*b+j;Viereck(k,k+1,k+b+1,k+b,stoff);}
 }
 // Gefüllter Leinensack, unten breit sitzend und oben abgebunden.
 public void Sack(Vector3 fuss,float dreh,float breit,float tief,float hoch,int stoff,int schnur){
  const int u=18,w=11;var p=new Vector3[u+1,w];float ph=Los(0,6),kipp=Los(-.02f,.02f);
  float[] r={.55f,.90f,1.0f,1.02f,.98f,.88f,.70f,.40f,.20f,.27f,.33f},y={0,.02f,.12f,.30f,.50f,.68f,.80f,.86f,.89f,.95f,1.0f};
  for(int i=0;i<=u;i++)for(int j=0;j<w;j++){
   float a=(i%u)*2*Mathf.PI/u,eck=1+.10f*Mathf.Cos(4*a)*Mathf.Clamp01(1-y[j]*1.2f),falte=j>5?1+.10f*Mathf.Sin(7*a+ph):1+.035f*Mathf.Sin(3*a+ph+y[j]*5);
   p[i,j]=fuss+Quaternion.Euler(0,dreh,0)*new Vector3(Mathf.Cos(a)*breit*.5f*r[j]*eck*falte+kipp*y[j],y[j]*hoch,Mathf.Sin(a)*tief*.5f*r[j]*eck*falte);
  }
  Gitter(p,stoff,(i,j)=>p[i,j]-(fuss+Vector3.up*hoch*(j<3?.25f:Mathf.Min(.7f,y[j]))),.9f,.8f);
  Reif(fuss+Vector3.up*hoch*.89f+Quaternion.Euler(0,dreh,0)*new Vector3(kipp*.9f,0,0),Vector3.up,breit*.115f,.010f,schnur,10);
 }
 public void Reif(Vector3 m,Vector3 achse,float r,float dick,int stoff,int seg=24){
  var pro=new Vector2[7];for(int i=0;i<7;i++){float a=i*Mathf.PI/3;pro[i]=new Vector2(r+Mathf.Cos(a)*dick*.5f,-Mathf.Sin(a)*dick*.5f);}
  Dreh(m,Quaternion.FromToRotation(Vector3.up,achse),pro,seg,stoff,true,true);
 }
 public void Fass(Vector3 fuss,float r,float hoch,int holz,int eisen,int deckel){
  var pro=new List<Vector2>{new Vector2(r*.80f,0)};for(int i=0;i<=8;i++){float t=i/8f;pro.Add(new Vector2(r*(.84f+.16f*4*t*(1-t)),t*hoch));}
  pro.Add(new Vector2(r*.76f,hoch));pro.Add(new Vector2(r*.76f,hoch-.018f));
  // Dauben: die Mantelfläche springt an jeder Fuge ein wenig.
  Dreh(fuss,Quaternion.Euler(0,Los(0,360),0),pro.ToArray(),20,holz,false,false,p=>{float a=Mathf.Atan2(p.z,p.x)*10/Mathf.PI;float s=1-.012f*(Mathf.RoundToInt(a)&1);return new Vector3(p.x*s,p.y,p.z*s);});
  Dreh(fuss,Quaternion.identity,new[]{new Vector2(r*.77f,hoch-.018f),new Vector2(0,hoch-.018f)},16,deckel);
  foreach(float t in new[]{.09f,.28f,.72f,.91f}){float q=r*(.84f+.16f*4*t*(1-t))+.0025f;Dreh(fuss+Vector3.up*t*hoch,Quaternion.identity,new[]{new Vector2(q-.004f,-.012f),new Vector2(q+.001f,-.012f),new Vector2(q+.002f,.012f),new Vector2(q-.004f,.012f)},20,eisen,false,true);}
 }
 // Weidenkorb: waagrecht umlaufende Ruten zwischen senkrechten Staken.
 public void Korb(Vector3 fuss,float r,float hoch,int rute,int dunkel){
  const int u=32,w=13;var p=new Vector3[u+1,w];
  for(int i=0;i<=u;i++)for(int j=0;j<w;j++){float a=(i%u)*2*Mathf.PI/u,t=j/(w-1f);float q=r*(.80f+.20f*t)+.006f*((i/2+j)%2==0?1:-1);p[i,j]=fuss+new Vector3(Mathf.Cos(a)*q,t*hoch,Mathf.Sin(a)*q);}
  Gitter(p,rute,(i,j)=>new Vector3(p[i,j].x-fuss.x,0,p[i,j].z-fuss.z),1.2f,.5f);
  Reif(fuss+Vector3.up*hoch,Vector3.up,r+.002f,.024f,dunkel);Reif(fuss+Vector3.up*.01f,Vector3.up,r*.80f,.02f,dunkel);
 }
 public void Kiste(Vector3 fuss,float dreh,Vector3 g,int holz,int dunkel,int eisen,bool offen){
  var alt=Lage;Lage=alt*Matrix4x4.TRS(fuss,Quaternion.Euler(0,dreh,0),Vector3.one);float x=g.x*.5f,z=g.z*.5f;const float d=.016f;
  for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++){float y=g.y*(i+.5f)/3;
   Bohle(new Vector3(-x,y,s*(z-d*.5f)),new Vector3(x,y,s*(z-d*.5f)),Vector3.up,g.y/3-.006f,d,i==1?dunkel:holz,.003f,.5f);
   Bohle(new Vector3(s*(x-d*.5f),y,-z+d),new Vector3(s*(x-d*.5f),y,z-d),Vector3.up,g.y/3-.006f,d,i==1?holz:dunkel,.003f,.5f);
  }
  for(int s=-1;s<=1;s+=2)for(int q=-1;q<=1;q+=2){Linie(new Vector3(q*(x-.022f),.004f,s*(z+.006f)),new Vector3(q*(x-.022f),g.y-.004f,s*(z+.006f)),Vector3.right,.036f,.012f,dunkel,.003f);
   for(int i=0;i<3;i++)Nagel(new Vector3(q*(x-.022f),g.y*(i+.5f)/3,s*(z+.012f)),Vector3.forward*s,eisen,.006f);}
  if(offen)Linie(new Vector3(-x+d,g.y*.62f,0),new Vector3(x-d,g.y*.62f,0),Vector3.forward,g.z-2*d,.01f,dunkel);
  else for(int i=0;i<3;i++){float q=-z+g.z*(i+.5f)/3;Bohle(new Vector3(-x-.004f,g.y+.007f,q),new Vector3(x+.004f,g.y+.007f,q),Vector3.forward,g.z/3-.005f,.014f,holz,.003f,.6f);}
  Lage=alt;
 }
 public Mesh Fertig(string name,Mesh in_=null){
  var m=in_?in_:new Mesh();m.Clear();m.name=name;m.indexFormat=v.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
  m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.subMeshCount=ix.Length;for(int i=0;i<ix.Length;i++)m.SetTriangles(ix[i],i,false);m.RecalculateBounds();return m;
 }
}
}
