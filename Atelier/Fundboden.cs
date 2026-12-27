using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A detached ornament has its own mesh in world space. A strand is
// represented by a short set of distance-constrained links. A clasp is a
// single rotating rigid piece. Neither can inherit a later change of pose.
public sealed class Fundboden:IDisposable {
 readonly Spielerin h;
 readonly Dictionary<string,Abwurf> teile=new Dictionary<string,Abwurf>();
 readonly List<string> entfernen=new List<string>();
 public int Zahl=>teile.Count;
 public int Ruhend{get{int n=0;foreach(var e in teile.Values)if(e.amBoden)n++;return n;}}
 public Fundboden(Spielerin fig){h=fig;}
 public bool Liegt(string code)=>teile.ContainsKey(code);
 public bool Loese(string code,Renderer von,bool kette,Vector3 impuls=default){
    if(teile.ContainsKey(code)||!von||!von.gameObject.activeInHierarchy)return false;
    var e=new Abwurf(h,von,kette,impuls);
    teile.Add(code,e);return true;
 }
 public void Hole(string code){
    if(!teile.TryGetValue(code,out var e))return;
    e.Dispose();teile.Remove(code);
 }
 public Vector3 Ort(string code)=>teile.TryGetValue(code,out var e)?e.Mitte:Vector3.zero;
 public void Tick(float dt){
    if(dt<=0||teile.Count==0)return;
    entfernen.Clear();
    foreach(var kv in teile){
       if(!h.studio&&(kv.Value.Mitte-h.ort.position).sqrMagnitude>75*75)entfernen.Add(kv.Key);
       else kv.Value.Tick(dt);
    }
    foreach(string id in entfernen)Hole(id);
 }
 public void Dispose(){foreach(var e in teile.Values)e.Dispose();teile.Clear();}
 sealed class Abwurf:IDisposable {
    readonly Spielerin h;
    readonly Mesh form;
    readonly GameObject obj;
    readonly Material[] stoff;
    readonly Vector3[] p,alt,basis,versatz,netz;
    readonly Quaternion[] dreh;
    readonly float[] ab,rad;
    readonly int[] ord;
    readonly float sk;
    readonly bool glied;
    readonly Vector3 laengs;
    readonly Quaternion ziel;
    readonly Vector3 spin;
    float zeit,ruhe;
    public bool amBoden=>ruhe>.34f;
    public Vector3 Mitte=>p[p.Length/2];
    public Abwurf(Spielerin fig,Renderer r,bool faden,Vector3 impuls){
       h=fig;sk=h.ort.lossyScale.x;
       obj=Daten.Gruppe("Verloren · "+r.name);
       obj.layer=h.ort.gameObject.layer;
       if(r is SkinnedMeshRenderer smr){
          form=new Mesh();smr.BakeMesh(form,false);
       }else form=UnityEngine.Object.Instantiate(r.GetComponent<MeshFilter>().sharedMesh);
       form.MarkDynamic();form.name="Fundstück · "+r.name;
       obj.AddComponent<MeshFilter>().sharedMesh=form;
       var rd=obj.AddComponent<MeshRenderer>();
       stoff=Array.ConvertAll(r.sharedMaterials,m=>new Material(m));
       foreach(var m in stoff){m.SetFloat("_EigenerHalt",1);m.SetFloat("_Greift",0);m.SetFloat("_Nahtzahl",0);}
       rd.sharedMaterials=stoff;
       rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
       netz=form.vertices;versatz=new Vector3[netz.Length];ord=new int[netz.Length];
       var mat=r.transform.localToWorldMatrix;
       for(int i=0;i<netz.Length;i++)netz[i]=mat.MultiplyPoint3x4(netz[i]);
       var box=new Bounds(netz[0],Vector3.zero);
       foreach(var v in netz)box.Encapsulate(v);
       var mitte=box.center;
       Vector3 a=netz[0],b=a;
       for(int i=0;i<2;i++){
          float d=0;a=b;
          foreach(var v in netz)if((v-a).sqrMagnitude>d){d=(v-a).sqrMagnitude;b=v;}
       }
       float l=(b-a).magnitude;
       laengs=(b-a).normalized;
       glied=faden&&l>.021f*sk;
       int n=glied?Clamp(CeilToInt(l/(sk*.024f)),3,22):1;
       p=new Vector3[n];alt=new Vector3[n];basis=new Vector3[n];ab=new float[n];rad=new float[n];dreh=new Quaternion[n];
       int[] count=new int[n];
       for(int i=0;i<netz.Length;i++){
          int j=glied?Clamp(FloorToInt(Vector3.Dot(netz[i]-a,laengs)*n/l),0,n-1):0;
          ord[i]=j;basis[j]+=netz[i];count[j]++;
       }
       Vector3 raus=Vector3.ProjectOnPlane(mitte-h.ort.position,Vector3.up).normalized;
       if(raus.sqrMagnitude<.1f)raus=h.ort.forward;
       spin=Vector3.Cross(Vector3.up,raus);
       ziel=Quaternion.FromToRotation(raus,Vector3.up);
       for(int j=0;j<n;j++){
          basis[j]=count[j]>0?basis[j]/count[j]:Vector3.Lerp(a,b,(j+.5f)/n);
          p[j]=basis[j];dreh[j]=Quaternion.identity;
          if(j>0)ab[j]=Vector3.Distance(p[j-1],p[j]);
          rad[j]=.0026f*sk;
          Vector3 v=raus*(.264f+.043f*Cos(3*j))+spin*.016f*Sin(j)+impuls;
          alt[j]=p[j]-v*(sk/120);
       }
       for(int i=0;i<netz.Length;i++)versatz[i]=netz[i]-basis[ord[i]];
       Setze();
    }
    void Setze(){
       for(int i=0;i<netz.Length;i++){
          int j=ord[i];netz[i]=p[j]+dreh[j]*versatz[i];
       }
       form.vertices=netz;form.RecalculateNormals();form.RecalculateBounds();
    }
    float rest;
    public void Tick(float dt){
       bool da=h.ort.gameObject.activeInHierarchy;
       if(obj.activeSelf!=da)obj.SetActive(da);
       if(amBoden)return;
       const float ds=1f/120;
       rest+=Min(.2f,dt);
       int n=p.Length;
       while(rest+1e-7f>=ds){
          rest-=ds;zeit+=ds;
          for(int i=0;i<n;i++){
             var v=(p[i]-alt[i])*(glied?.9975f:.9986f);
             alt[i]=p[i];p[i]+=v+Vector3.down*(9.81f*sk*ds*ds);
          }
          if(!glied){
             dreh[0]=Quaternion.Slerp(Quaternion.AngleAxis(zeit*302,spin),ziel,SmoothStep(0,1,InverseLerp(.21f,.54f,zeit)));
          }else for(int j=0;j<n;j++){
             int u=Max(0,j-1),v=Min(n-1,j+1);
             var q=p[v]-p[u];
             if(q.sqrMagnitude>1e-10f)dreh[j]=Quaternion.FromToRotation(basis[v]-basis[u],q);
          }
          for(int i=0;i<n;i++)rad[i]=.0013f*sk;
          for(int i=0;i<ord.Length;i++){
             int j=ord[i];rad[j]=Max(rad[j],.00086f*sk-(dreh[j]*versatz[i]).y);
          }
          int unten=0;
          for(int k=0;k<(glied?5:1);k++){
             unten=0;
             for(int j=1;j<n;j++){
                var d=p[j]-p[j-1];float l=d.magnitude;if(l<1e-7f)continue;
                var e=d*(.5f*(1-ab[j]/l));p[j]-=e;p[j-1]+=e;
             }
             for(int j=0;j<n;j++){
                var q=h.ort.InverseTransformPoint(p[j]);
                if(q.y>h.gewebe.niveau+.038f&&zeit<.82f){
                   var vor=q;h.gewebe.Abstand(ref q);
                   var delta=Vector3.ClampMagnitude(q-vor,.016f);
                   p[j]+=h.ort.TransformVector(delta);alt[j]+=h.ort.TransformVector(delta*.87f);
                }
                float ground=h.gewebe.niveau;
                if(h.gewebe.boden!=null&&q.y<ground+.41f)ground+=h.gewebe.boden(q);
                float y=h.ort.position.y+ground*sk+rad[j];
                if(p[j].y<=y+.00002f){
                   unten++;
                   var v=p[j]-alt[j];p[j].y=y;
                   float bounce=v.y<-.006f*sk?-.177f*v.y:0;
                   alt[j]=p[j]-new Vector3(v.x*.77f,bounce,v.z*.77f);
                }
             }
          }
          ruhe=unten>=Max(1,n/2)&&zeit>.58f?ruhe+ds:0;
          if(zeit>4&&unten>0)ruhe=1;
       }
       Setze();
    }
    public void Dispose(){Daten.Entferne(obj);Daten.Entferne(form);foreach(var m in stoff)Daten.Entferne(m);}
 }
}
}
