using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// Four damped, scalar deformation modes measured on the character rig.
// Never assign the sampled secondary-motion curve on top of the live one.
public sealed class Nachlauf {
 public struct Zustand {
    public float weg,speed,gewicht,anteil,signal,ziel,daempfung,zug;
 }
 public readonly Zustand[] last=new Zustand[4];
 readonly Spielerin h;
 readonly Lastpfad.Segment[] masse=new Lastpfad.Segment[4];
 public Nachlauf(Spielerin fig){
    h=fig;
    foreach(var p in h.lastpfad.plan.teile)if(p.weich>=0)masse[p.weich]=p;
    foreach(var p in masse)if(p==null)throw new InvalidOperationException("Teilmassen fehlen");
    Schliessen();
 }
 public void Schritt(float dt){
    var r=h.rig;var ort=h.ort.rotation;var k=h.klima;
    int n=Clamp(CeilToInt(dt*360),1,38);
    float d=Min(.105f,dt)/n;
    for(int i=0;i<4;i++){
       var p=masse[i];bool oben=i<2;int s=i&1;
       ref var w=ref last[i];
       float hub=oben?.00412f:.00378f;
       if(dt>0){
          float nass=oben&&!h.lagen[0]?k.futter:k.stoff;
          float trag=oben?(h.schaden?.Halt(s)??1):1;
          float stoff=oben?h.lagen[0]?.0595f*h.wetter.Kleid.dicke:.0195f*h.wetter.Futter.dicke:0;
          float zug=0;
          if(!oben&&h.gewebe!=null){
             var bahn=h.gewebe.bahnen[2-s];
             if(bahn.aktiv&&!bahn.ab){
                zug=Max(0,bahn.gewicht-bahn.trocken)*.245f;
                stoff=.061f*bahn.gewicht;
             }
          }
          if(oben)zug=.47f*stoff*trag*nass;
          float kg=p.kg+stoff*trag*.41f+zug;
          float druck=oben?0:Clamp01(s==0?h.muskeln.lastLinks:h.muskeln.lastRechts);
          float kraft=oben?Lerp(531,679,trag):1360+druck*158;
          var up=(ort*r.drehung[p.id])*Vector3.up;
          float a=-Vector3.Dot(p.a,up)+Lastpfad.G*(1-up.y);
          // The pull caused by a broken or shortened strap is already
          // transmitted by Borte. Only inertia and added load act here.
          float start=Clamp(a,-46,46)*(oben?Lerp(.289f,.236f,trag):.232f);
          float omega=Sqrt(kraft/kg);
          float damp=2*omega*((oben?Lerp(.48f,.57f,trag):.62f)+.106f*nass+.049f*druck);
          float ruhe=Clamp(-Lastpfad.G*zug*up.y/kraft,-.00142f,.00142f);
          w.gewicht=kg;w.daempfung=damp;w.ziel=ruhe;w.zug=zug;
          if(dt>.105f){
             w.weg=ruhe;w.speed=w.signal=0;
          }else{
             for(int j=0;j<n;j++){
                w.signal+=(start-w.signal)*(1-Exp(-58*d));
                w.speed=(w.speed+d*(w.signal-omega*omega*(w.weg-ruhe)))/(1+d*damp);
                w.weg+=w.speed*d;
                if(Abs(w.weg-ruhe)>hub*1.6f){
                   w.weg=ruhe+Sign(w.weg-ruhe)*hub*1.6f;
                   if((w.weg-ruhe)*w.speed>0)w.speed=0;
                }
             }
          }
          w.anteil=Clamp((ruhe+hub*(float)Math.Tanh((w.weg-ruhe)/hub))/(oben?.02832f:hub),-1,1);
       }
       r.formen[60+i]=w.anteil;
    }
 }
 // Transfer the same displacements to the fitted costume. A sparse
 // trilinear grid in the authored chart handles different triangulations
 // and mesh axes. Free sleeves and trains have their own cloth solver.
 sealed class Feld {
    const float d=68;
    struct Wert {public Vector3 v;public float w;}
    readonly Dictionary<Vector3Int,Wert> map=new Dictionary<Vector3Int,Wert>();
    public Vector3 WertAn(Vector3 p,bool set=false,Vector3 delta=default){
       p*=d;
       var q=Vector3Int.FloorToInt(p);Vector3 f=p-(Vector3)q;
       float w=0;Vector3 v=default;
       for(int j=0;j<8;j++){
          int x=j&1,y=(j>>1)&1,z=(j>>2)&1;
          var k=new Vector3Int(q.x+x,q.y+y,q.z+z);
          float t=(x==0?1-f.x:f.x)*(y==0?1-f.y:f.y)*(z==0?1-f.z:f.z);
          if(t<1e-5f)continue;
          map.TryGetValue(k,out var a);
          if(set){a.v+=delta*t;a.w+=t;map[k]=a;}
          else if(a.w>.0001f){v+=a.v*(t/a.w);w+=t;}
       }
       return v/Max(.32f,w);
    }
 }
 sealed class Bezug {
    public Mesh netz;
    public int n;
    public readonly int[] index={-1,-1,-1,-1};
 }
 static readonly Dictionary<Mesh,Bezug> kopien=new Dictionary<Mesh,Bezug>();
 static readonly Dictionary<Mesh,int> original=new Dictionary<Mesh,int>();
 public static int Basis(Mesh m)=>original.TryGetValue(m,out int n)?n:m.blendShapeCount;
 readonly List<(SkinnedMeshRenderer,Bezug)> stoff=new List<(SkinnedMeshRenderer,Bezug)>();
 void Schliessen(){
    var rig=h.rig;var haut=rig.haut;var quelle=haut.sharedMesh;
    var start=new List<Vector3>();Feld[] karte=null;
    void Berechne(){
       karte=new Feld[4];quelle.GetUVs(1,start);
       var delta=new Vector3[start.Count];
       for(int i=0;i<4;i++){
          var raster=karte[i]=new Feld();
          int j=Array.IndexOf(rig.mass.skin,i+60);
          quelle.GetBlendShapeFrameVertices(j,0,delta,null,null);
          float norm=100f/quelle.GetBlendShapeFrameWeight(j,0);var m=haut.transform.localToWorldMatrix;
          float maximum=0;Vector3 an=default;
          for(int k=0;k<start.Count;k++){
             var p=start[k];
             if(Abs(p.x)>.26f||p.y<.79f||p.y>1.536f)continue;
             var v=m.MultiplyVector(delta[k])*norm;
             raster.WertAn(p,true,v);
             if(v.sqrMagnitude>maximum){maximum=v.sqrMagnitude;an=p;}
          }
          if(Ablauf.Test)Ablauf.Log($"Nachlauf {h.id} Form {60+i} · Spitze {1000*Sqrt(maximum):F3} mm bei {an:F4}");
       }
    }
    foreach(var eintrag in h.typ){
       var name=eintrag.Key;
       if(!name.StartsWith("Satinbahn")&&!name.StartsWith("Brustgurt")&&!name.StartsWith("Zierkette")&&!name.StartsWith("Rippenkette")&&!name.StartsWith("Ziersteg")&&!name.StartsWith("Hüftgurt")&&!name.StartsWith("Seitenriemen"))continue;
       if(!(eintrag.Value is SkinnedMeshRenderer r))continue;
       var alt=r.sharedMesh;
       if(!kopien.TryGetValue(alt,out var bez)){
          if(karte==null)Berechne();
          bez=new Bezug{netz=alt,n=alt.blendShapeCount};
          var muster=new List<Vector3>();alt.GetUVs(1,muster);
          var delta=new Vector3[alt.vertexCount];var mat=r.transform.worldToLocalMatrix;
          for(int i=0;i<4;i++){
             float max=0;
             for(int j=0;j<muster.Count;j++){
                delta[j]=mat.MultiplyVector(karte[i].WertAn(muster[j]));
                max=Max(max,delta[j].sqrMagnitude);
             }
             if(max<1e-12f)continue;
             if(bez.netz==alt){
                bez.netz=UnityEngine.Object.Instantiate(alt);
                bez.netz.name=alt.name+" · Körperkontakt";original.Add(bez.netz,bez.n);
             }
             bez.index[i]=bez.netz.blendShapeCount;
             bez.netz.AddBlendShapeFrame("Begleitung"+i,100f,delta,null,null);
          }
          kopien.Add(alt,bez);
       }
       if(bez.netz==alt)continue;
       r.sharedMesh=bez.netz;stoff.Add((r,bez));
    }
 }
 public int Verbindungen=>stoff.Count;
 public void Kleider(){
    foreach(var pair in stoff){
       for(int i=0;i<4;i++){
          var index=pair.Item2.index[i];
          if(index>=0)pair.Item1.SetBlendShapeWeight(index,h.rig.formen[60+i]*100);
       }
    }
 }
}
}
