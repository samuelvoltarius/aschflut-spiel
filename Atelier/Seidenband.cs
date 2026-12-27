using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A bias cut, including rolled edges and two separate hanging ends.
// Parallel transport avoids the normal flipping at a vertical tangent.
public sealed class Seidenband:IDisposable {
 public const int Gerade=26,Rund=32,Frei=13,N=Gerade+Rund+Frei,K=12;
 internal readonly MeshRenderer zeichner;
 public readonly Mesh mesh;
 public readonly Vector3[] bahn=new Vector3[N+1];
 public readonly float[] bodenflach=new float[N+1];
 public bool bodenlage;
 public Vector3 bodennormale=Vector3.up;
 // Worn skin the drawn ribbon must not cut through; halt = rings faded in at a held seam.
 internal Stoffanker traeger;
 // Real skin of the hip (h.rig.haut, own raster); a loose piece must not cut through it either.
 internal Stoffanker haut;
 internal int halt;
 // Body contour (raster, hip sheets); radius = half extent of the ring section.
 internal delegate void Huelle(ref Vector3 q,float rad);
 internal Huelle koerper;
 float winkelStand;bool winkelDa;
 readonly Transform ort;
 readonly Vector3[] p=new Vector3[(N+1)*(K+1)];
 readonly Vector3[] bind=new Vector3[(N+1)*(K+1)];
 readonly Material stoff;
 public static float Dicke(float w)=>Min(w*.315f,.00138f);
 public bool An {get=>zeichner.enabled;set=>zeichner.enabled=value;}
 public Seidenband(Spielerin h,string name){
   ort=h.ort;
   var obj=Daten.Gruppe(name,h.ort);
   mesh=new Mesh{name=name};mesh.MarkDynamic();obj.AddComponent<MeshFilter>().sharedMesh=mesh;
   zeichner=obj.AddComponent<MeshRenderer>();zeichner.enabled=false;
   stoff=new Material(h.MaterialFuer("train")){name=name};
   stoff.SetInt("_Art",22);
   stoff.SetFloat("_Innenband",name.StartsWith("Dessousträger")?1:0);
   zeichner.sharedMaterial=stoff;zeichner.shadowCastingMode=ShadowCastingMode.TwoSided;
   zeichner.lightProbeUsage=LightProbeUsage.Off;zeichner.reflectionProbeUsage=ReflectionProbeUsage.Off;
   var tri=new int[N*K*6];var uv=new Vector2[p.Length];
   for(int i=0,t=0;i<=N;i++)for(int k=0;k<=K;k++){
     int j=(K+1)*i+k;uv[j]=new Vector2(i/(float)N,k/(float)K);
     if(i==N||k==K)continue;
     int b=j+K+1;
     tri[t++]=j;tri[t++]=j+1;tri[t++]=b;
     tri[t++]=b;tri[t++]=j+1;tri[t++]=b+1;
   }
   mesh.vertices=p;mesh.uv=uv;mesh.triangles=tri;
 }
 public void Zeichne(float radius,Vector3 nh,Color ton,float wasser,float eis,float brennen,float fase,bool frei,bool verknotet,float glut=0){
   Vector3 seitlich=Vector3.right;
   var oben=Vector3.up;
   Vector3 bodenN=bodennormale.sqrMagnitude>1e-8f?bodennormale.normalized:Vector3.up;
   bind[0]=new Vector3(nh.x,nh.y,nh.z);
   // Unwrap the ground-lay angle along the strip and over time: no jump by 2π near the opposite axis.
   float winkelRef=winkelStand,erster=0;bool refDa=winkelDa,ersterDa=false;
   for(int j=0;j<=N;j++){
     Vector3 t=(bahn[Min(j+1,N)]-bahn[Max(j-1,0)]).normalized;
     if(t.sqrMagnitude<.1f)t=oben;
     if(j==0){
       seitlich=Vector3.Cross(Vector3.forward,t);
       if(seitlich.sqrMagnitude<.002f)seitlich=Vector3.Cross(Vector3.up,t);
       seitlich.Normalize();
     }else seitlich=(Quaternion.FromToRotation(oben,t)*seitlich).normalized;
     oben=t;
     Vector3 n=Vector3.Cross(t,seitlich);
     if(bodenlage){
       float gw=Clamp01(bodenflach[j]);
       if(gw>1e-5f){
         Vector3 tw=ort.TransformDirection(t);
         if(tw.sqrMagnitude>1e-10f){
           tw.Normalize();
           float eben=1f-Abs(Vector3.Dot(tw,bodenN));
           float wg=gw*SmoothStep(0f,1f,InverseLerp(.06f,.32f,eben));
           Vector3 sw=Vector3.Cross(bodenN,tw);
           if(wg>1e-5f&&sw.sqrMagnitude>1e-8f){
             sw.Normalize();
             Vector3 s0=ort.TransformDirection(seitlich);
             if(s0.sqrMagnitude>1e-10f){
               s0.Normalize();
               Vector3 n0=Vector3.Cross(tw,s0);
               float sn=Vector3.Dot(Vector3.Cross(s0,sw),tw);
               float cs=Vector3.Dot(s0,sw);
               float roh=Atan2(sn,cs);
               if(refDa)roh+=2*PI*Round((winkelRef-roh)/(2*PI));
               winkelRef=roh;refDa=true;
               if(!ersterDa){erster=roh;ersterDa=true;}
               float winkel=roh*wg;
               float co=Cos(winkel),si=Sin(winkel);
               Vector3 sww=s0*co+n0*si;
               Vector3 lokal=ort.InverseTransformDirection(sww);
               if(lokal.sqrMagnitude>1e-10f){
                 seitlich=lokal.normalized;
                 n=Vector3.Cross(t,seitlich);
               }
             }
           }
         }
       }
     }
     float f=j/(float)N,w=radius;
     if(verknotet)w*=1-.31f*SmoothStep(0,1,InverseLerp(Gerade-13,Gerade,j));
     float d=Dicke(w);
     Vector3 mitte=bahn[j];
     // Seam rings keep a floor of the correction and a cap on the shift: the stitch stays sewn on.
     float anteil=1f,deckel=.012f;
     bool rand=j<=Max(halt,2)||j>=N-2;
     if(halt>0&&j<halt){
       float u=SmoothStep(0,1,j/(float)halt);
       anteil=Lerp(.6f,1f,u);deckel=Lerp(.0025f,w+d+.002f,u);
     }
     if(traeger!=null||koerper!=null){
       // Full width and both edges against the baked worn skin and the body contour.
       Vector3 schub=Vector3.zero;
       float ausdehnung=d+.08f*w;
       if(traeger!=null)schub=traeger.Streifen(mitte,seitlich,n,w,ausdehnung,.0004f);
       if(koerper!=null){
         Vector3 best=Vector3.zero;
         for(int e=-1;e<=1;e++){
           Vector3 a0=mitte+schub+seitlich*(e*w*.98f),a1=a0;
           koerper(ref a1,ausdehnung+.0004f);
           if((a1-a0).sqrMagnitude>best.sqrMagnitude)best=a1-a0;
         }
         schub+=best;
       }
       if(schub.sqrMagnitude>0)mitte+=Vector3.ClampMagnitude(schub*anteil,deckel);
     }
     // First ring at a held seam: the vertices behind the satin may rise by the node radius of Satinkontakt, so none stays through the front.
     float nahtHub=j==0&&halt>0?Max(deckel,.0045f):deckel;
     for(int k=0;k<=K;k++){
        int i=j*(K+1)+k;
        float a=k*(2*PI/K),cs=Cos(a),sn=Sin(a);
        float fray=frei?SmoothStep(0,1,InverseLerp(N-3,N,j))*(.0011f*Sin(k*7.23f+fase)+.00065f*Sin(k*14.37f-fase)):0;
        p[i]=mitte+(w*cs)*seitlich+(d*sn+.08f*w*cs*cs)*n+fray*t;
        // Every vertex of the seam and tip rings, fringe included, is lifted out of the satin on its own.
        // Skin first, the satin over it last: a vertex lifted out of the skin never ends inside the satin.
        if(haut!=null)haut.Weg(ref p[i],.0004f,w+d+.006f,rand?deckel:.012f);
        if(traeger!=null)traeger.Weg(ref p[i],.0004f,w+d+.006f,rand?nahtHub:.004f);
        bind[i]=nh;
     }
   }
   winkelStand=erster;winkelDa=ersterDa;
   mesh.vertices=p;mesh.SetUVs(1,bind);mesh.RecalculateNormals();mesh.RecalculateBounds();
   stoff.SetVector("_Farbe",ton.linear);
   stoff.SetFloat("_Bandglut",glut);
   stoff.SetVector("_Bandwetter",new Vector4(wasser,eis,brennen,fase));zeichner.enabled=true;
 }
 public void Dispose(){
   if(zeichner)Daten.Entferne(zeichner.gameObject);Daten.Entferne(mesh);Daten.Entferne(stoff);
 }
}
// A locator on an animated surface. Find the front triangle by its cloth
// coordinates only once, then interpolate the three posed vertices.
public sealed partial class Stoffanker:IDisposable {
 readonly SkinnedMeshRenderer quelle;
 readonly Spielerin h;
 readonly Mesh original;
 public readonly Mesh kopie;
 readonly List<Vector3> referenz=new List<Vector3>(),v=new List<Vector3>();
 internal IReadOnlyList<Vector3> Muster=>referenz;
 readonly int[] index;
 Mesh gekuerzt,ohneKragen;
 Matrix4x4 mat;
 public struct Heft {
   public int j,k,l;
   public float b,c;
 }
 public Stoffanker(Spielerin h,SkinnedMeshRenderer quelle){
   this.h=h;this.quelle=quelle;original=quelle.sharedMesh;kopie=new Mesh();kopie.MarkDynamic();
   original.GetUVs(1,referenz);
   index=original.triangles;
 }
 public void Trennen(bool getrennt,float unten,float oben){
   bool frei=oben>1.55f;
   var schnitt=frei?ohneKragen:gekuerzt;
   if(getrennt&&!schnitt){
     schnitt=UnityEngine.Object.Instantiate(original);Figurstufen.Einfach(schnitt);schnitt.name=original.name+" · Endstücke";if(frei)ohneKragen=schnitt;else gekuerzt=schnitt;
     for(int m=0;m<original.subMeshCount;m++){
       int[] f=original.GetTriangles(m);
       var neu=new List<int>(f.Length);
       for(int i=0;i<f.Length;i+=3){
         float y=(referenz[f[i]].y+referenz[f[i+1]].y+referenz[f[i+2]].y)/3;
         if(y>=unten&&y<oben)continue;
         neu.Add(f[i]);neu.Add(f[i+1]);neu.Add(f[i+2]);
       }
       schnitt.SetTriangles(neu,m,false);
     }
   }
   var m2=getrennt?schnitt:original;
   if(quelle.sharedMesh!=m2)quelle.sharedMesh=m2;
 }
 internal bool Gelesen=>v.Count>0;
 public void Lese(){
   quelle.BakeMesh(kopie,true);gitterOk=false;sichtOk=false;
   mat=h.ort.worldToLocalMatrix*quelle.transform.localToWorldMatrix;kopie.GetVertices(v);
 }
 public Vector3 Punkt(int i)=>mat.MultiplyPoint3x4(v[i]);
 public Vector3 Vorlage(Heft a){
   var p=referenz[a.j];
   return p+(referenz[a.k]-p)*a.b+(referenz[a.l]-p)*a.c;
 }
 public Vector3 Ort(Heft a){
   var q=v[a.j];return mat.MultiplyPoint3x4(q+(v[a.k]-q)*a.b+(v[a.l]-q)*a.c);
 }
 public Heft Suche(float x,float y,float z=.12f){
   int best=0;float ab=100;
   for(int i=0;i<referenz.Count;i++){
     var p=referenz[i];float f=(p.x-x)*(p.x-x)+(p.y-y)*(p.y-y)+.045f*(p.z-z)*(p.z-z);
     if(f<ab){best=i;ab=f;}
   }
   var res=new Heft{j=best,k=best,l=best};
   for(int i=0;i<index.Length;i+=3){
     int j=index[i],k=index[i+1],l=index[i+2];
     var q=referenz[j];if(Abs(q.x-x)>.044f||Abs(q.y-y)>.044f)continue;
     var u=referenz[k]-q;var w=referenz[l]-q;
     float det=u.x*w.y-u.y*w.x;if(Abs(det)<1e-11f)continue;
     float b=((x-q.x)*w.y-(y-q.y)*w.x)/det,c=((y-q.y)*u.x-(x-q.x)*u.y)/det;
     if(b<-.00001f||c<-.00001f||b+c>1.00001f)continue;
     float dz=q.z+b*u.z+c*w.z-z;
     float d=.024f*dz*dz;
     if(d<ab){res=new Heft{j=j,k=k,l=l,b=b,c=c};ab=d;}
   }
   return res;
 }
 public void Dispose(){
   if(quelle&&(quelle.sharedMesh==gekuerzt||quelle.sharedMesh==ohneKragen))quelle.sharedMesh=original;
   if(ohneKragen)Daten.Entferne(ohneKragen);
   if(gekuerzt)Daten.Entferne(gekuerzt);Daten.Entferne(kopie);
 }
}
}
