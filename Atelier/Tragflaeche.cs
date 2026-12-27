using UnityEngine;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Exact contact against the worn skin: only the triangles of the currently
// assigned mesh (after a cut the removed strip is gone) in the BakeMesh pose
// of Lese(). A coarse XY grid is built once per bake; a query visits only the
// cells around the point, never the whole mesh. A satin anchor (satin) uses the
// drawn position instead: Figur.shader moves the vertices after skinning.
public sealed partial class Stoffanker {
 internal bool satin;
 Vector3[] sicht=new Vector3[0];
 bool sichtOk;
 readonly Vector3[] zugV=new Vector3[2];
 readonly float[] zugW=new float[2];
 static float Glatt(float a,float b,float f){f=Clamp01((f-a)/(b-a));return f*f*(3-2*f);}
 // Share of the band pull that reaches a pattern point (support plus fold, Figur.shader vs).
 internal static float ZugAnteil(Vector3 bind){
    float mx=Abs(bind.x);
    float soft=Glatt(.011f,.043f,mx)*(1-Glatt(.143f,.207f,mx));
    float force=soft*Glatt(.026f,.085f,bind.z);
    float belly=Glatt(1.217f,1.296f,bind.y)*(1-Glatt(1.381f,1.519f,bind.y));
    float fold=Glatt(1.29f,1.43f,bind.y)*(1-Glatt(1.466f,1.516f,bind.y));
    float support=force*belly*.587f;
    return support+fold*soft*(1-support);
 }
 internal float Zuggewicht(Heft a){
    var m=Vorlage(a);
    return m.y>1.210f&&m.y<1.547f&&m.z>.023f&&Abs(m.x)<.209f?ZugAnteil(m):0f;
 }
 // The vertex shader of the satin (_Art 14) on the CPU, in the local space of the
 // figure: band pull, hook fold and the slip of StoffSitz. Distances the shader
 // gives in world metres are divided by the figure scale.
 Vector3 Getragen(Vector3 pos,Vector3 n,Vector3 bind){
    if(bind.y>1.210f&&bind.y<1.547f&&bind.z>.023f&&Abs(bind.x)<.209f){
       int s=bind.x>0?0:1;
       Vector3 zug=zugV[s];float zw=zugW[s];
       float sc=Max(.0001f,Abs(h.ort.lossyScale.y));
       float mx=Abs(bind.x);
       float soft=Glatt(.011f,.043f,mx)*(1-Glatt(.143f,.207f,mx));
       float force=soft*Glatt(.026f,.085f,bind.z);
       float belly=Glatt(1.217f,1.296f,bind.y)*(1-Glatt(1.381f,1.519f,bind.y));
       float fold=Glatt(1.29f,1.43f,bind.y)*(1-Glatt(1.466f,1.516f,bind.y));
       float support=force*belly*.587f;
       float difference=fold*soft;
       float pressure=Clamp01(zug.magnitude*sc*38f);
       float ripple=Sin(187f*mx+bind.y*41f+.81f*Cos(bind.z*87f+bind.y*81f));
       Vector3 shift=zug*(support+difference*(1-support));
       float outwards=Max(0f,-Vector3.Dot(n,shift-zug*support));
       float corr=pressure*Glatt(1.276f,1.381f,bind.y)*(1-Glatt(1.441f,1.505f,bind.y))*soft;
       shift+=n*(outwards+(corr*.00264f+difference*pressure*(.0011f+.0016f*ripple*(.84f+.56f*Abs(zw))))/sc);
       if(Abs(zw)>.5f&&bind.y>1.396f&&bind.z>.096f){
          float f=Glatt(1.397f,1.437f,bind.y);
          float theta=mx-.073f;
          float width=Exp(-theta*theta*1178f);
          shift+=Vector3.left*((bind.x>0?1f:bind.x<0?-1f:0f)*theta*.604f*f)+n*((.0036f*f*Sin(theta*413f+.37f)+.0074f*f*width)/sc);
       }
       pos+=shift;
    }
    return h.pflege.sitz.Naht(pos,bind);
 }
 void Sicht(){
    if(sichtOk)return;
    sichtOk=true;
    int nv=v.Count;
    if(sicht.Length<nv)sicht=new Vector3[nv];
    kopie.GetNormals(nrm);bool mitN=nrm.Count==nv;
    var pf=h.pflege;
    for(int s=0;s<2;s++){
       var b=pf.baender[s];
       bool da=b.Sichtbar&&b.schulter;
       zugV[s]=da?b.reaktion:Vector3.zero;
       zugW[s]=da?(b.Abgehaengt?-1:b.offen?(b.knoten?1:-1):0):0;
    }
    bool echt=satin&&referenz.Count==nv;
    for(int i=0;i<nv;i++){
       var p=mat.MultiplyPoint3x4(v[i]);
       sicht[i]=echt?Getragen(p,mitN?mat.MultiplyVector(nrm[i]).normalized:Vector3.zero,referenz[i]):p;
    }
 }
 // Position of one vertex as drawn (satin) or as baked (all other anchors).
 internal Vector3 Getragen(int i){Sicht();return sicht[i];}
 internal Vector3 OrtGetragen(Heft a){
    Sicht();
    var q=sicht[a.j];
    return q+(sicht[a.k]-q)*a.b+(sicht[a.l]-q)*a.c;
 }
 // The grid reaches down to the hip so a loose end that falls past the waist still meets the satin.
 const float GZ=.006f,GX0=-.34f,GY0=.82f,GX1=GX0+GB*GZ,GY1=GY0+GH*GZ;
 const int GB=114,GH=138;
 // Raster window in y; the default is the satin window above. The hip skin lowers it to .70 and ends it at 1.30.
 float gy0=GY0,gy1=GY1;int gh=GH;
 internal void Hueftraster(){gy0=.70f;gh=100;gy1=gy0+gh*GZ;gitterOk=false;}
 bool gitterOk;
 int nTri,stempel;
 Mesh dreiMesh;int[] dreiecke;
 Vector3[] lp=new Vector3[0],ln=new Vector3[0],tn=new Vector3[0],tlo=new Vector3[0],thi=new Vector3[0];
 int[] ta=new int[0],tb=new int[0],tc=new int[0],marke=new int[0],zListe=new int[0];
 readonly int[] zStart=new int[GB*GH+1],zFuell=new int[GB*GH];
 readonly List<Vector3> nrm=new List<Vector3>();
 void Gitter(){
    if(gitterOk)return;
    gitterOk=true;nTri=0;
    var m=quelle?quelle.sharedMesh:null;int nv=v.Count;
    if(!m||nv==0||m.vertexCount!=nv||!quelle.enabled||!quelle.gameObject.activeInHierarchy)return;
    if(m!=dreiMesh||dreiecke==null){dreiMesh=m;dreiecke=m.triangles;}
    if(lp.Length<nv){lp=new Vector3[nv];ln=new Vector3[nv];}
    kopie.GetNormals(nrm);bool mitN=nrm.Count==nv;
    if(satin)Sicht();
    for(int i=0;i<nv;i++){lp[i]=satin?sicht[i]:mat.MultiplyPoint3x4(v[i]);ln[i]=mitN?mat.MultiplyVector(nrm[i]):Vector3.zero;}
    int cap=dreiecke.Length/3;
    if(ta.Length<cap){
       ta=new int[cap];tb=new int[cap];tc=new int[cap];marke=new int[cap];
       tn=new Vector3[cap];tlo=new Vector3[cap];thi=new Vector3[cap];
    }
    Array.Clear(zStart,0,zStart.Length);Array.Clear(zFuell,0,zFuell.Length);
    for(int t=0;t<cap;t++){
       int a=dreiecke[t*3],b=dreiecke[t*3+1],c=dreiecke[t*3+2];
       if(a>=nv||b>=nv||c>=nv)continue;
       Vector3 pa=lp[a],pb=lp[b],pc=lp[c];
       var lo=Vector3.Min(pa,Vector3.Min(pb,pc));var hi=Vector3.Max(pa,Vector3.Max(pb,pc));
       if(hi.x<GX0||lo.x>GX1||hi.y<gy0||lo.y>gy1)continue;
       var fn=Vector3.Cross(pb-pa,pc-pa);float len=fn.magnitude;
       if(len<1e-9f)continue;
       fn/=len;
       if(mitN&&Vector3.Dot(fn,ln[a]+ln[b]+ln[c])<0)fn=-fn;
       int k=nTri++;
       ta[k]=a;tb[k]=b;tc[k]=c;tn[k]=fn;tlo[k]=lo;thi[k]=hi;
       ZellenBereich(lo,hi,out int x0,out int x1,out int y0,out int y1);
       for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)zStart[y*GB+x+1]++;
    }
    for(int i=0;i<GB*GH;i++)zStart[i+1]+=zStart[i];
    int summe=zStart[GB*GH];
    if(zListe.Length<summe)zListe=new int[summe];
    Array.Copy(zStart,zFuell,GB*GH);
    for(int k=0;k<nTri;k++){
       ZellenBereich(tlo[k],thi[k],out int x0,out int x1,out int y0,out int y1);
       for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)zListe[zFuell[y*GB+x]++]=k;
    }
 }
 void ZellenBereich(Vector3 lo,Vector3 hi,out int x0,out int x1,out int y0,out int y1){
    x0=Clamp(FloorToInt((lo.x-GX0)/GZ),0,GB-1);x1=Clamp(FloorToInt((hi.x-GX0)/GZ),0,GB-1);
    y0=Clamp(FloorToInt((lo.y-gy0)/GZ),0,gh-1);y1=Clamp(FloorToInt((hi.y-gy0)/GZ),0,gh-1);
 }
 internal static Vector3 Naechster(Vector3 p,Vector3 a,Vector3 b,Vector3 c){
    var ab=b-a;var ac=c-a;var ap=p-a;
    float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);
    if(d1<=0&&d2<=0)return a;
    var bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);
    if(d3>=0&&d4<=d3)return b;
    float vc=d1*d4-d3*d2;
    if(vc<=0&&d1>=0&&d3<=0)return a+ab*(d1/(d1-d3));
    var cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);
    if(d6>=0&&d5<=d6)return c;
    float vb=d5*d2-d1*d6;
    if(vb<=0&&d2>=0&&d6<=0)return a+ac*(d2/(d2-d6));
    float va=d3*d6-d5*d4;
    if(va<=0&&d4-d3>=0&&d5-d6>=0){
       float w=(d4-d3)/((d4-d3)+(d5-d6));
       return b+(c-b)*w;
    }
    float den=1f/(va+vb+vc);
    return a+ab*(vb*den)+ac*(vc*den);
 }
 // Nearest worn triangle inside reich. The normal faces the outer side.
 bool Naechste(Vector3 q,float reich,out Vector3 c,out Vector3 m){
    c=q;m=Vector3.forward;
    if(q.x+reich<GX0||q.x-reich>GX1||q.y+reich<gy0||q.y-reich>gy1)return false;
    Gitter();
    if(nTri==0)return false;
    ZellenBereich(q-new Vector3(reich,reich,0),q+new Vector3(reich,reich,0),out int x0,out int x1,out int y0,out int y1);
    float best=reich*reich;bool treffer=false;
    stempel++;
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
       int zelle=y*GB+x;
       for(int e=zStart[zelle];e<zStart[zelle+1];e++){
          int t=zListe[e];
          if(marke[t]==stempel)continue;
          marke[t]=stempel;
          var lo=tlo[t];var hi=thi[t];
          if(q.x<lo.x-reich||q.x>hi.x+reich||q.y<lo.y-reich||q.y>hi.y+reich||q.z<lo.z-reich||q.z>hi.z+reich)continue;
          var p=Naechster(q,lp[ta[t]],lp[tb[t]],lp[tc[t]]);
          float d2=(q-p).sqrMagnitude;
          if(d2<best){best=d2;c=p;m=tn[t];treffer=true;}
       }
    }
    return treffer;
 }
 // Offset that lifts a ribbon section (half width w along s, half thickness d
 // along n) clear of the worn skin, edges included. Zero if nothing is close.
 internal Vector3 Freiraum(Vector3 q,Vector3 s,Vector3 n,float w,float d,float luft){
    var q0=q;float reich=w+d+luft+.004f;
    for(int durchgang=0;durchgang<3;durchgang++){
       if(!Naechste(q,reich,out Vector3 c,out Vector3 m))break;
       var e=q-c;float l=e.magnitude;
       bool vorn=Vector3.Dot(e,m)>=0;
       Vector3 u=vorn&&l>1e-6f?e/l:m;
       float noetig=Abs(Vector3.Dot(u,s))*w+Abs(Vector3.Dot(u,n))*d+luft;
       if(vorn&&l>=noetig)break;
       q=c+u*noetig;
    }
    return q-q0;
 }
 // Whole cross-section: the centre first, then both edges with the centre shift already applied.
 // The result stays bounded so a deep start never throws the strip away from its seam.
 internal Vector3 Streifen(Vector3 q,Vector3 s,Vector3 n,float w,float d,float luft){
    var a=Freiraum(q,s,n,w,d,luft);
    for(int e=-1;e<=1;e+=2)a+=Freiraum(q+a+s*(e*w),s,n,0f,d,luft);
    return Vector3.ClampMagnitude(a,w+d+.012f);
 }
 // Vertex contact with a capped displacement (seam rings and free tips).
 internal void Weg(ref Vector3 q,float r,float reich,float max){
    var q0=q;
    Raus(ref q,r,reich);
    q=q0+Vector3.ClampMagnitude(q-q0,max);
 }
 // Point contact for simulation nodes. A node behind the skin is moved to the front.
 internal void Raus(ref Vector3 q,float r,float reich){
    for(int durchgang=0;durchgang<2;durchgang++){
       if(!Naechste(q,reich,out Vector3 c,out Vector3 m))return;
       var e=q-c;float l=e.magnitude;
       bool vorn=Vector3.Dot(e,m)>=0;
       if(vorn&&l>=r)return;
       q=c+(vorn&&l>1e-6f?e/l:m)*r;
    }
 }
}
}
