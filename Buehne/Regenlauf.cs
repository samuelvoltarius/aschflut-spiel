using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Feld=Aschflut.BodenwetterFeld;

namespace Aschflut {
// Draws the runoff of the ground-water field near the camera: ribbons for
// new streams, spray at steep cascades and flat sheets for standing lakes.
// The mesh is rebuilt only for a new complete snapshot or a moved camera.
internal sealed class Regenlauf : IDisposable {
 static readonly int Uhr=Shader.PropertyToID("_RegenZeit");
 const int Radius=48,Seite=2*Radius+1,MaxQuads=12000,MaxGischt=1200;
 const float MinMm=2,MinBach=5,SeeMm=12,SeeTempo=.3f,FallStaerke=.35f,MaxSteil=3.5f;
 [StructLayout(LayoutKind.Sequential)]
 struct Ecke {
    internal Vector3 p;
    internal Vector4 a,b;
 }
 readonly Func<float,float,float> hoehe;
 readonly Feld feld;
 readonly Ecke[] ecken=new Ecke[MaxQuads*4];
 readonly Vector4[] strom=new Vector4[Seite*Seite];
 readonly byte[] art=new byte[Seite*Seite];
 readonly float[] pegel=new float[Seite*Seite];
 readonly Mesh netz;
 readonly Material stoff;
 readonly GameObject obj;
 int quads,gischt,mitteI=int.MinValue,mitteJ=int.MinValue;
 float zeit,letzte=-9;
 Vector3 blick;
 bool offen;
 internal int Bach {get;private set;}
 internal int See {get;private set;}
 internal int Fall {get;private set;}
 internal Vector3 BachOrt {get;private set;}
 internal Vector3 SeeOrt {get;private set;}
 internal Vector3 FallOrt {get;private set;}
 internal int Vierecke=>quads;
 internal Regenlauf(Feld f,Func<float,float,float> boden,Transform parent=null){
    feld=f;hoehe=boden;
    stoff=new Material(Daten.Effekt("Regenlauf")){name="Glockenbruch · Regenlauf"};
    netz=new Mesh{name="Glockenbruch · Abfluss"};
    netz.MarkDynamic();
    netz.SetVertexBufferParams(ecken.Length,new VertexAttributeDescriptor(VertexAttribute.Position),
       new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
       new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
    var idx=new ushort[MaxQuads*6];
    for(int q=0;q<MaxQuads;q++){
       int v=q*4,i=q*6;
       idx[i]=(ushort)v;idx[i+1]=(ushort)(v+1);idx[i+2]=(ushort)(v+2);
       idx[i+3]=(ushort)v;idx[i+4]=(ushort)(v+2);idx[i+5]=(ushort)(v+3);
    }
    netz.SetIndexBufferParams(idx.Length,IndexFormat.UInt16);
    netz.SetIndexBufferData(idx,0,0,idx.Length,MeshUpdateFlags.DontRecalculateBounds);
    netz.SetSubMesh(0,new SubMeshDescriptor(0,0),MeshUpdateFlags.DontRecalculateBounds);
    obj=Daten.Gruppe("Regenlauf",parent);obj.layer=27;
    obj.AddComponent<MeshFilter>().sharedMesh=netz;
    var r=obj.AddComponent<MeshRenderer>();
    r.sharedMaterial=stoff;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    obj.SetActive(false);
 }
 // neu: a complete field step arrived. Called with game-time dt; pause means dt==0 upstream.
 internal void Aktualisieren(Camera cam,float dt,bool neu){
    if(!cam||stoff==null)return;
    zeit+=dt;stoff.SetFloat(Uhr,zeit);
    var p=cam.transform.position;var fw=cam.transform.forward;
    int ci=RoundToInt((p.x-Feld.X)/Feld.D),cj=RoundToInt((p.z-Feld.Z)/Feld.D);
    bool bewegt=Abs(ci-mitteI)>=6||Abs(cj-mitteJ)>=6||Vector3.Dot(fw,blick)<.94f;
    if(!neu&&!(bewegt&&Time.unscaledTime-letzte>.2f))return;
    letzte=Time.unscaledTime;
    mitteI=ci;mitteJ=cj;blick=fw;
    Bauen(cam,ci,cj);
 }
 void Bauen(Camera cam,int ci,int cj){
    quads=0;gischt=0;Bach=See=Fall=0;
    BachOrt=SeeOrt=FallOrt=Vector3.zero;
    float bB=0,bS=0,bF=0;
    int i0=ci-Radius,j0=cj-Radius;
    for(int j=0;j<Seite;j++)for(int i=0;i<Seite;i++){
       int n=j*Seite+i,gi=i0+i,gj=j0+j;
       art[n]=0;
       if(gi<0||gj<0||gi>=Feld.N||gj>=Feld.N)continue;
       var s=feld.Strom(gj*Feld.N+gi);
       if(!(s.x>=MinMm)||float.IsNaN(s.y)||float.IsNaN(s.z))continue;
       strom[n]=s;
       float v2=s.y*s.y+s.z*s.z;
       if(s.w>=FallStaerke)art[n]=3;
       else if(v2<SeeTempo*SeeTempo&&s.x>=SeeMm)art[n]=2;
       else if(v2>.0025f)art[n]=1;
       if(art[n]==2)pegel[n]=hoehe(Feld.X+gi*Feld.D,Feld.Z+gj*Feld.D)+s.x*.001f+.02f;
    }
    // Only rivulets that connect to a neighbour along the flow and carry enough water survive.
    for(int j=0;j<Seite;j++)for(int i=0;i<Seite;i++){
       int n=j*Seite+i;
       if(art[n]!=1)continue;
       var s=strom[n];
       if(s.x<MinBach){art[n]=5;continue;}
       float t=Sqrt(s.y*s.y+s.z*s.z);
       int di=RoundToInt(s.y/t),dj=RoundToInt(s.z/t);
       if(di==0&&dj==0){art[n]=5;continue;}
       bool ok=false;
       for(int k=-1;k<=1&&!ok;k+=2){
          int a=i+di*k,b=j+dj*k;
          if(a<0||b<0||a>=Seite||b>=Seite)continue;
          int m=art[b*Seite+a];
          ok=m==1||m==3||m==2;
       }
       if(!ok)art[n]=5;
    }
    for(int n=0;n<art.Length;n++)if(art[n]==5)art[n]=0;
    // Pass 1: standing water. Cells next to a pond get a quad too; the corner coverage
    // (share of wet cells, weighted by depth) is interpolated and thresholded in the shader,
    // so the outline is a smooth contour instead of grid edges.
    for(int j=0;j<Seite;j++)for(int i=0;i<Seite;i++){
       int n=j*Seite+i;
       if(quads>=MaxQuads-MaxGischt)continue;
       bool nah=false;
       for(int u=-1;u<=1&&!nah;u++)for(int w=-1;w<=1;w++){
          int a=i+u,b=j+w;
          if(a<0||b<0||a>=Seite||b>=Seite)continue;
          if(art[b*Seite+a]==2){nah=true;break;}
       }
       if(!nah)continue;
       float x=Feld.X+(i0+i)*Feld.D,z=Feld.Z+(j0+j)*Feld.D;
       int e=quads*4;
       float mm=0;
       for(int c=0;c<4;c++){
          int dx=(c==1||c==2)?1:0,dz=c>=2?1:0;
          float sum=0,deck=0,tief=0;int zahl=0;
          for(int u=dx-1;u<=dx;u++)for(int w=dz-1;w<=dz;w++){
             int a=i+u,b=j+w;
             if(a<0||b<0||a>=Seite||b>=Seite)continue;
             int m=b*Seite+a;
             if(art[m]!=2)continue;
             float wt=.55f+.45f*Clamp01(strom[m].x/60f);
             sum+=pegel[m];deck+=wt;tief+=strom[m].x;zahl++;
          }
          float px=x+(dx-.5f)*Feld.D,pz=z+(dz-.5f)*Feld.D;
          float py=zahl>0?sum/zahl:hoehe(px,pz)+.02f;
          mm=Max(mm,zahl>0?tief/zahl:0);
          ecken[e+c]=new Ecke{
             p=new Vector3(px,py,pz),
             a=new Vector4(dx*2-1,dz*2-1,1,deck*.25f),
             b=new Vector4(0,0,Clamp01((zahl>0?tief/zahl:0)/150f),0)};
       }
       quads++;
       if(art[n]!=2)continue;
       See++;
       if(mm>bS&&Sichtbar(cam,ecken[e].p)){bS=mm;SeeOrt=new Vector3(x,pegel[n],z);}
    }
    // Pass 2: ribbons and cascades.
    var rechts=cam.transform.right;rechts.y=0;
    rechts=rechts.sqrMagnitude<1e-4f?Vector3.right:rechts.normalized;
    for(int j=0;j<Seite;j++)for(int i=0;i<Seite;i++){
       int n=j*Seite+i;
       if(art[n]==0||art[n]==2)continue;
       var s=strom[n];
       float x=Feld.X+(i0+i)*Feld.D,z=Feld.Z+(j0+j)*Feld.D;
       float tempo=Sqrt(s.y*s.y+s.z*s.z);
       Vector2 d=tempo>.02f?new Vector2(s.y,s.z)/tempo:new Vector2(0,-1);
       bool fall=art[n]==3;
       if(quads<MaxQuads-MaxGischt){
          float hb=Min(.8f,.16f+.035f*Sqrt(s.x)+(fall?.12f*s.w:0));
          float h0=hb*.72f,h1=hb;
          var q=new Vector2(-d.y,d.x);
          float lift=.05f+Min(s.x,60)*.0005f;
          var vb=new Vector4(s.y,s.z,Clamp01(s.x/150f),s.w);
          var s0=new Vector2(x,z)-d*.75f;var s1=new Vector2(x,z)+d*.75f;
          var c0=s0-q*h0;var c1=s0+q*h0;var c2=s1+q*h1;var c3=s1-q*h1;
          int e=quads*4;
          Setze(e,c0,lift,-1,0,vb);Setze(e+1,c1,lift,1,0,vb);
          Setze(e+2,c2,lift,1,1,vb);Setze(e+3,c3,lift,-1,1,vb);
          float lo=Min(Min(ecken[e].p.y,ecken[e+1].p.y),Min(ecken[e+2].p.y,ecken[e+3].p.y));
          float hi=Max(Max(ecken[e].p.y,ecken[e+1].p.y),Max(ecken[e+2].p.y,ecken[e+3].p.y));
          if(hi-lo>MaxSteil)continue;
          quads++;
          var mitte=new Vector3(x,(lo+hi)*.5f,z);
          if(fall){
             Fall++;
             float st=s.w*(1+s.x*.01f);
             if(st>bF&&Sichtbar(cam,mitte)){bF=st;FallOrt=mitte;}
          }else{
             Bach++;
             float st=s.x*(tempo+.1f);
             if(st>bB&&Sichtbar(cam,mitte)){bB=st;BachOrt=mitte;}
          }
          if(fall&&s.w>=.5f&&gischt<MaxGischt&&quads<MaxQuads){
             float br=(.5f+.9f*s.w)*.5f,hh=.7f+1.6f*s.w;
             float y=mitte.y+.1f;
             var u=rechts*br;
             int g=quads*4;
             var gb=new Vector4(s.y,s.z,Clamp01(s.x/150f),s.w);
             ecken[g]=new Ecke{p=new Vector3(x,y,z)-u,a=new Vector4(-1,0,2,1),b=gb};
             ecken[g+1]=new Ecke{p=new Vector3(x,y,z)+u,a=new Vector4(1,0,2,1),b=gb};
             ecken[g+2]=new Ecke{p=new Vector3(x,y+hh,z)+u,a=new Vector4(1,1,2,1),b=gb};
             ecken[g+3]=new Ecke{p=new Vector3(x,y+hh,z)-u,a=new Vector4(-1,1,2,1),b=gb};
             quads++;gischt++;
          }
       }
    }
    int nv=quads*4;
    if(nv>0)netz.SetVertexBufferData(ecken,0,0,nv,0,MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers);
    netz.SetSubMesh(0,new SubMeshDescriptor(0,quads*6),MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices);
    float cx=Feld.X+ci*Feld.D,cz=Feld.Z+cj*Feld.D;
    netz.bounds=new Bounds(new Vector3(cx,60,cz),new Vector3(2*Radius+8,400,2*Radius+8));
    if(offen!=(quads>0)){offen=quads>0;obj.SetActive(offen);}
 }
 void Setze(int e,Vector2 xz,float lift,float u,float v,Vector4 vb){
    ecken[e]=new Ecke{p=new Vector3(xz.x,hoehe(xz.x,xz.y)+lift,xz.y),a=new Vector4(u,v,0,1),b=vb};
 }
 static bool Sichtbar(Camera cam,Vector3 p){
    var v=cam.WorldToViewportPoint(p);
    return v.z>0&&v.x>-.05f&&v.x<1.05f&&v.y>-.05f&&v.y<1.05f;
 }
 public void Dispose(){
    Daten.Entferne(obj);Daten.Entferne(netz);Daten.Entferne(stoff);
 }
}
}
