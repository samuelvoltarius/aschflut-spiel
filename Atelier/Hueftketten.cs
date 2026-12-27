using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// A pair of weighted chains. Each section carries four interlocked links.
// The two anchors follow the garment pattern. Only transforms change while
// playing. In particular DXR always sees the same mesh and triangle indices.
public sealed class Hueftketten : IDisposable {
 const int N=24,M=N/2,Detail=4;
 const float Schritt=.027f;
 readonly Spielerin h;
 readonly Kette[] seiten;
 Quaternion drehung;
 Vector3 vorher;
 float schritt;
 public float Masse=>(seiten[0].netz.enabled?.029f:0)+(seiten[1].netz.enabled?.029f:0);
 public Hueftketten(Spielerin fig){
    h=fig;seiten=new[]{new Kette(fig,-1),new Kette(fig,1)};
    Tick(0);
 }
 static Mesh Form(int vorzeichen){
    const int U=12,V=5;
    var mesh=new Mesh{name="Hüftkette · Glieder"};
    var punkte=new List<Vector3>();var norm=new List<Vector3>();
    var anfang=new List<Vector3>();var binde=new List<BoneWeight>();
    var metall=new List<int>();var stein=new List<int>();
    void Punkt(int i,Vector3 q,Vector3 n){
        punkte.Add(q);norm.Add(n);
        anfang.Add(new Vector3(-vorzeichen*.2f,.96f,.09f));
        binde.Add(new BoneWeight{boneIndex0=i,weight0=1});
    }
    for(int i=0;i<N;i++)for(int j=0;j<Detail;j++){
        var y=j%2==0?Vector3.right:Vector3.up;
        var z=Vector3.Cross(Vector3.forward,y);
        int start=punkte.Count;
        for(int u=0;u<U;u++){
           float a=2*PI*u/U;
           Vector3 mitte=Vector3.forward*((j+.5f)*Schritt/Detail+.00432f*Cos(a))+y*(.00165f*Sin(a));
           Vector3 radial=(Vector3.forward*(.00165f*Cos(a))+y*(.00432f*Sin(a))).normalized;
           for(int v=0;v<V;v++){
              float b=2*PI*v/V;
              var n=radial*Cos(b)+z*Sin(b);
              Punkt(i,mitte+.000376f*n,n);
              int k=start+u*V,l=start+(u+1)%U*V,w=(v+1)%V;
              metall.Add(k+v);metall.Add(l+v);metall.Add(k+w);
              metall.Add(k+w);metall.Add(l+v);metall.Add(l+w);
           }
        }
    }
    void Facette(Vector3 a,Vector3 b,Vector3 c,List<int> ziel){
        var n=Vector3.Cross(b-a,c-a).normalized;
        ziel.Add(punkte.Count);Punkt(N,a,n);ziel.Add(punkte.Count);Punkt(N,b,n);ziel.Add(punkte.Count);Punkt(N,c,n);
    }
    void Tropfen(float r,float hoehe,float z,List<int> ziel){
       Vector3 m=Vector3.forward*z;
       Vector3 Ort(int n)=>m+new Vector3(Cos(PI*n*.25f)*r,0,Sin(PI*n*.25f)*r);
       for(int i=0;i<8;i++){
          Facette(Ort(i+1),Ort(i),m+Vector3.up*hoehe,ziel);
          Facette(Ort(i),Ort(i+1),m-Vector3.up*hoehe,ziel);
       }
    }
    Tropfen(.0067f,.014f,0,metall);Tropfen(.0054f,.0106f,.0025f,stein);
    mesh.SetVertices(punkte);mesh.SetNormals(norm);mesh.SetUVs(1,anfang);
    mesh.subMeshCount=2;mesh.SetTriangles(metall,0);mesh.SetTriangles(stein,1);
    var bind=new Matrix4x4[N+1];for(int i=0;i<=N;i++)bind[i]=Matrix4x4.identity;
    mesh.bindposes=bind;mesh.boneWeights=binde.ToArray();
    mesh.bounds=new Bounds(new Vector3(0,.92f,0),new Vector3(2f,2.7f,2f));
    return mesh;
 }
 sealed class Kette {
    public readonly SkinnedMeshRenderer netz;
    public readonly Mesh form;
    readonly Transform[] knoten=new Transform[N+1];
    readonly Schnittmuster.Naht naht;
    readonly Spielerin h;
    readonly int seite;
    readonly Vector3[] p=new Vector3[N+1],alt=new Vector3[N+1];
    Vector3 a,b;
    public bool aktiv;
    public Kette(Spielerin h,int seite){
        this.h=h;this.seite=seite;
        naht=h.gewebe.muster[seite<0?"chainl":"chainr"];
        netz=(SkinnedMeshRenderer)h.typ[seite<0?"Hüftkette.L":"Hüftkette.R"];
        for(int i=0;i<=N;i++)knoten[i]=Daten.Gruppe(netz.name+"."+i,h.ort).transform;
        form=Form(seite);netz.sharedMesh=form;netz.rootBone=h.ort;netz.bones=knoten;
        netz.sharedMaterials=new[]{h.MaterialFuer("gold"),h.MaterialFuer("bootgem")};
        netz.localBounds=netz.sharedMesh.bounds;
    }
    Vector3 Ort(int pin)=>naht.Ort(pin,h.rig)+Vector3.up*h.rig.hoehe;
    static float Gewicht(int i)=>i==0||i==N?0:i==M?.241f:1;
    void Laenge(int i,int j,float l,float k){
        Vector3 d=p[i]-p[j];float r=d.magnitude;if(r<1e-7f)return;
        float w=Gewicht(i),v=Gewicht(j);
        d*=(1-l/r)*k/(w+v);
        p[i]-=w*d;p[j]+=v*d;
    }
    // Linearise all sections around the current arc at once. Each row
    // touches only its two neighbours. Both end masses are fixed.
    readonly Vector3[] d=new Vector3[N];
    readonly float[] lambda=new float[N],diag=new float[N],unter=new float[N];
    float Spannung(){
        float fehler=0;
        for(int i=0;i<N;i++){
           Vector3 v=p[i+1]-p[i];float l=v.magnitude;
           d[i]=l<1e-6f?Vector3.down:v/l;
           float w=Gewicht(i),rechts=Gewicht(i+1);
           diag[i]=w+rechts+.00001f;lambda[i]=l-Schritt;
           fehler=Max(fehler,Abs(lambda[i]));
           if(i==0)continue;
           float u=unter[i]=-w*Vector3.Dot(d[i-1],d[i]);
           float f=u/diag[i-1];
           diag[i]-=f*u;lambda[i]-=f*lambda[i-1];
        }
        if(fehler<.000003f)return fehler;
        lambda[N-1]/=diag[N-1];
        for(int i=N-2;i>=0;i--)lambda[i]=(lambda[i]-unter[i+1]*lambda[i+1])/diag[i];
        for(int i=1;i<N;i++){
           var v=Gewicht(i)*(lambda[i]*d[i]-lambda[i-1]*d[i-1]);
           p[i]+=Vector3.ClampMagnitude(v,.022f);
        }
        return fehler;
    }
    void Bogen(float dt,float daempfen,bool ende){
        for(int i=1;i<N;i++){
           Vector3 v=Vector3.ClampMagnitude((p[i]-alt[i])*daempfen,5.25f*dt);
           alt[i]=p[i];p[i]+=v;p[i].y-=9.81f*dt*dt;
        }
        for(int it=0;it<7;it++){
           if(it<3)for(int j=0;j<N-1;j++)if(j+1!=M)Laenge(j,j+2,1.979f*Schritt,.066f);
           for(int j=1;j<N;j++){
              int n=Min(j,N-j);
              // The broad capsules need to yield to the more precise skin
              // surface. Neither cuff nor thigh can push a sewn pin away.
              if(n>2&&it<4){
                 var q=p[j];h.gewebe.Abstand(ref q);
                 var diff=q-p[j];
                 if(diff.sqrMagnitude>.000025f)p[j]+=Vector3.ClampMagnitude(diff*(1-.005f/diff.magnitude),.021f);
              }
              if(ende&&(it==1||it==3||it>4))
                 h.gewebe.kontakt.Beruehre(ref p[j],j==M?.011f:.0048f);
           }
           Spannung();
        }
        for(int i=0;i<5;i++)if(Spannung()<.000026f)break;
    }
    void Ausgabe(Vector3 flank){
       // Transport the first transverse axis along the arc to avoid a flip
       // every time a link passes through the vertical.
       var y=flank;
       for(int i=0;i<N;i++){
          Vector3 d=p[i+1]-p[i];float l=Max(.0001f,d.magnitude);
          var z=d.sqrMagnitude>1e-8f?d/l:Vector3.down;
          y=Vector3.ProjectOnPlane(y,z);
          if(y.sqrMagnitude<.00001f)y=Vector3.Cross(Abs(z.y)<.8f?Vector3.up:Vector3.forward,z);
          y.Normalize();
          knoten[i].SetLocalPositionAndRotation(p[i],Quaternion.LookRotation(z,y));
          knoten[i].localScale=new Vector3(1,1,l/Schritt);
       }
       var up=((p[M-1]+p[M+1])*.5f-p[M]).normalized;
       if(up.sqrMagnitude<.5f||Vector3.Dot(up,Vector3.up)<.1f)up=Vector3.up;
       var fn=Vector3.ProjectOnPlane(flank,up);
       knoten[N].SetLocalPositionAndRotation(p[M],Quaternion.LookRotation(fn.sqrMagnitude>.0001f?fn:Vector3.forward,up));
    }
    public void Rechnen(float dt,float vorSchritt,Quaternion q,Vector3 v,bool neu){
       if(!netz.enabled){aktiv=false;return;}
       neu|=!aktiv;aktiv=true;
       var links=Ort(0);var rechts=Ort(1);
       Vector3 flank=h.rig.drehung[h.rig.becken]*new Vector3(seite,0,.19f).normalized;
       if(neu){
          for(int i=0;i<=N;i++){
             float f=i/(float)N;
             p[i]=Vector3.Lerp(links,rechts,f)+flank*(.051f*Sin(PI*f))-Vector3.up*(Schritt*.925f*Min(i,N-i));
             alt[i]=p[i];
          }
          for(int j=0;j<34;j++)Bogen(1/120f,.95544f,j==33);
          Array.Copy(p,alt,N+1);
       }else{
          if(dt<=0)return;
          for(int i=0;i<=N;i++){
             p[i]=q*p[i]+v;alt[i]=q*alt[i]+v;
          }
          a=p[0];b=p[N];
          int n=Zahl(dt);
          float t=Takt(dt);
          float last=h.klima.teile[5*Klima.Breite+(seite<0?1:10)].stoff.voll;
          float k=Exp(-t*(5.47f+last*1.14f));
          for(int j=1;j<=n;j++){
             p[0]=Vector3.Lerp(a,links,j/(float)n);p[N]=Vector3.Lerp(b,rechts,j/(float)n);
             Bogen(t,j==1&&vorSchritt>0?k*Clamp(t/vorSchritt,.13f,1.44f):k,j==n);
          }
       }
       Ausgabe(flank);
    }
    public Vector4 Messung(){
       float gross=0,sum=0;
       for(int j=1;j<=N;j++){
          float r=Vector3.Distance(p[j-1],p[j]);
          sum+=r;gross=Max(gross,Abs(r-Schritt));
       }
       return new Vector4(sum,gross,Max(Vector3.Distance(p[0],Ort(0)),Vector3.Distance(p[N],Ort(1))),.5f*(p[0].y+p[N].y)-p[M].y);
    }
 }
 public void Tick(float dt){
    var r=h.ort;
    Quaternion inv=Quaternion.Inverse(r.rotation);
    var q=inv*drehung;var v=inv*(vorher-r.position)/Max(.12f,r.lossyScale.x);
    bool neu=schritt<=0||dt>.183f||v.sqrMagnitude>1.3f;
    foreach(var k in seiten)k.Rechnen(dt,schritt,q,v,neu);
    if(dt>0||neu){
       schritt=neu?1/120f:Takt(dt);
       vorher=r.position;drehung=r.rotation;
    }
 }
 static int Zahl(float dt)=>Clamp(CeilToInt(dt*120f-.0001f),1,Teilschritt.Hoechst(120,22));
 static float Takt(float dt)=>Teilschritt.alle?dt/Zahl(dt):Min(dt/Zahl(dt),1/120f);
 public Vector4 Messung(int i)=>seiten[i].Messung();
 public void Dispose(){foreach(var k in seiten)Daten.Entferne(k.form);}
}
}
