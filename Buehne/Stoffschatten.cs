using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A DXR BLAS refit permits positions to change but never the topology.
// Allocate one independent, fixed slot for each original triangle. Collapse
// the unused slots to one vertex when the sewing or damage solver removes
// faces. Satin receives the current Figur.shader displacement in world space
// before repacking. This renderer is only submitted to the manual ray tracing scene.
sealed class Stoffschatten:IDisposable {
 public readonly Renderer quelle;
 public readonly MeshRenderer ausgabe;
 readonly Mesh puffer,pose;
 readonly SkinnedMeshRenderer haut;
 readonly MeshFilter filter;
 readonly List<Vector3> punkte=new List<Vector3>(),normalen=new List<Vector3>(),bindungen=new List<Vector3>();
 readonly List<int> flaeche=new List<int>();
 readonly Vector3[] stream;
 readonly Spielerin person;
 Mesh bindquelle;
 int letzte;bool ersterTakt=true;
 public int Verwendet=>letzte/3;
 public int Groesse=>stream.Length/3;
 public Stoffschatten(Renderer quelle,Spielerin person=null){
    this.quelle=quelle;this.person=person;
    haut=quelle as SkinnedMeshRenderer;
    filter=quelle.GetComponent<MeshFilter>();
    var m=haut?haut.sharedMesh:filter.sharedMesh;
    int n=0;for(int j=0;j<m.subMeshCount;j++)n+=(int)m.GetIndexCount(j);
    // Capacity also covers an actor first registered with a damaged mesh.
    if(!Ablauf.Flag("--strahlen-ohne-reserve"))n=Math.Max(n,m.vertexCount*6);
    stream=new Vector3[n];var ids=new int[n];
    for(int j=0;j<n;j++)ids[j]=j;
    var o=Daten.Gruppe("Strahlen · "+quelle.name,quelle.transform);
    o.layer=quelle.gameObject.layer;
    puffer=new Mesh{name=o.name,indexFormat=n>65534?IndexFormat.UInt32:IndexFormat.UInt16};puffer.MarkDynamic();
    puffer.vertices=stream;puffer.SetIndices(ids,MeshTopology.Triangles,0,false);
    pose=new Mesh();pose.MarkDynamic();
    o.AddComponent<MeshFilter>().sharedMesh=puffer;
    ausgabe=o.AddComponent<MeshRenderer>();ausgabe.sharedMaterial=quelle.sharedMaterial;
    ausgabe.forceRenderingOff=true;ausgabe.shadowCastingMode=ShadowCastingMode.Off;
    ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
    Tick();
 }
 static float S(float a,float b,float x)=>SmoothStep(0f,1f,InverseLerp(a,b,x));
 void LeseBindungen(){
    var q=haut.sharedMesh;
    if(q==bindquelle)return;
    bindquelle=q;bindungen.Clear();
    if(q)q.GetUVs(1,bindungen);
 }
 public void Tick(){
    if(!quelle){ausgabe.enabled=false;return;}
    ausgabe.enabled=quelle.enabled;ausgabe.gameObject.layer=quelle.gameObject.layer;
    Material mat=quelle.sharedMaterial;
    bool satin=person!=null&&quelle.name.StartsWith("Satinbahn.")&&mat&&mat.GetInt("_Art")==14;
    Mesh m;
    if(haut){
       if(satin){
          LeseBindungen();
          haut.BakeMesh(pose,true);m=pose;
          m.GetVertices(punkte);m.GetNormals(normalen);
          if(normalen.Count==punkte.Count&&bindungen.Count==punkte.Count)VerschiebeSatin(mat);
       }else{
          haut.BakeMesh(pose,false);m=pose;m.GetVertices(punkte);
       }
    }else{
       m=filter.sharedMesh;m.GetVertices(punkte);
    }
    Bounds grenzen=m.bounds;
    if(satin&&punkte.Count>0){
       grenzen=new Bounds(punkte[0],Vector3.zero);
       for(int i=1;i<punkte.Count;i++)grenzen.Encapsulate(punkte[i]);
    }
    int n=0;
    for(int j=0;j<m.subMeshCount;j++){
       m.GetTriangles(flaeche,j);
       int anzahl=flaeche.Count;
       if(n+anzahl>stream.Length)throw new InvalidOperationException("Strahlennetz zu klein · "+quelle.name);
       for(int a=0;a<anzahl;a++)stream[n++]=punkte[flaeche[a]];
    }
    if(n<letzte)Array.Clear(stream,n,letzte-n);
    letzte=n;if(ersterTakt&&Ablauf.Startweg!=null){ersterTakt=false;Ablauf.Log("Strahlennetz "+quelle.name+" · genutzt "+n/3+" von "+Groesse+" Dreiecken");}
    puffer.SetVertices(stream,0,stream.Length,MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices);
    puffer.bounds=grenzen;
 }
 // Mirrors the satin branch of Figur.shader in world space. The material is
 // read once per frame so Sitz and Bandreaktion are not simulated a second time.
 void VerschiebeSatin(Material mat){
    int art=mat.GetInt("_Art");
    float eigener=mat.GetFloat("_EigenerHalt"),greift=mat.GetFloat("_Greift");
    Vector4 zugL=mat.GetVector("_ZugL"),zugR=mat.GetVector("_ZugR"),quer=mat.GetVector("_Querachse"),rutsch=mat.GetVector("_Rutsch");
    Vector4[] kontakt=greift>.5f?mat.GetVectorArray("_Kontakt"):null;
    Vector4[] achse=kontakt!=null?mat.GetVectorArray("_KontaktN"):null;
    bool daelle=greift>.5f&&kontakt!=null&&kontakt.Length>=12&&achse!=null&&achse.Length>=2;
    bool sitzAktiv=Max(rutsch.x,rutsch.y)>=.00001f;
    Texture2D fallnetz=sitzAktiv?mat.GetTexture("_Fallnetz") as Texture2D:null;
    Texture2D fallkontakt=sitzAktiv?mat.GetTexture("_Fallkontakt") as Texture2D:null;
    Matrix4x4 sitzraum=sitzAktiv?mat.GetMatrix("_Sitzraum"):Matrix4x4.identity;
    Matrix4x4 sitzwelt=sitzAktiv?mat.GetMatrix("_SitzWelt"):Matrix4x4.identity;
    var welt=ausgabe.transform.localToWorldMatrix;
    var normalWelt=welt.inverse.transpose;
    var lokal=ausgabe.transform.worldToLocalMatrix;
    int anzahl=punkte.Count;
    for(int i=0;i<anzahl;i++){
       Vector3 P=welt.MultiplyPoint3x4(punkte[i]);
       Vector3 N=normalWelt.MultiplyVector(normalen[i]).normalized;
       Vector3 bind=bindungen[i];
       if(daelle&&Abs(bind.x)<.282f&&bind.y>.60f&&bind.y<1.285f){
          Vector3 weg=Vector3.zero,stoss=Vector3.zero;
          for(int j=0;j<12;j++){
             Vector4 k=kontakt[j];
             if(k.w==0f)continue;
             Vector3 n=(Vector3)achse[j/6];
             Vector3 d=P-(Vector3)k;
             Vector3 tangent=d-n*Vector3.Dot(n,d);
             float inv=j%6==0?45f:78f;
             float s=Vector3.Dot(d,d)*inv*inv;
             float a=Exp(-s)*k.w;
             weg+=a*(-n+.54f*tangent*inv);
             stoss-=2f*a*tangent*inv*inv;
          }
          N=(N+stoss).normalized;P+=weg;
       }
       if(eigener<.5f&&bind.y>1.210f&&bind.y<1.547f&&bind.z>.023f&&Abs(bind.x)<.209f){
          Vector4 zug=bind.x>0f?zugL:zugR;
          Vector3 zv=(Vector3)zug;
          float mx=Abs(bind.x);
          float soft=S(.011f,.043f,mx)*(1f-S(.143f,.207f,mx));
          float force=soft*S(.026f,.085f,bind.z);
          float belly=S(1.217f,1.296f,bind.y)*(1f-S(1.381f,1.519f,bind.y));
          float fold=S(1.29f,1.43f,bind.y)*(1f-S(1.466f,1.516f,bind.y));
          float support=force*belly*.587f;
          float difference=fold*soft;
          float pressure=Clamp01(zv.magnitude*38f);
          float ripple=Sin(187f*mx+bind.y*41f+.81f*Cos(bind.z*87f+bind.y*81f));
          Vector3 shift=zv*(support+difference*(1f-support));
          Vector3 normal=N;
          float outwards=Max(0f,-Vector3.Dot(normal,shift-zv*support));
          float corr=pressure*S(1.276f,1.381f,bind.y)*(1f-S(1.441f,1.505f,bind.y))*soft;
          shift+=normal*(outwards+corr*.00264f+difference*pressure*(.0011f+.0016f*ripple*(.84f+.56f*Abs(zug.w))));
          if(Abs(zug.w)>.5f&&bind.y>1.396f&&bind.z>.096f){
             float f=S(1.397f,1.437f,bind.y);
             float theta=Abs(bind.x)-.073f;
             float width=Exp(-theta*theta*1178f);
             float sign=bind.x>0f?1f:bind.x<0f?-1f:0f;
             shift+=(Vector3)quer*sign*theta*.604f*f+normal*(.0036f*f*Sin(theta*413f+.37f)+.0074f*f*width);
          }
          P+=shift;
       }
       if(sitzAktiv&&art==14){
          float w=S(1.165f,1.232f,bind.y)*(1f-S(1.422f,1.503f,bind.y));
          if(w>=.001f){
             Vector2 uv=new Vector2(Clamp01((bind.x+.19f)/.38f),Clamp01((bind.y-1.20f)/.26f));
             uv=new Vector2((uv.x*40f+.5f)/41f,(uv.y*22f+.5f)/23f);
             Color c=fallnetz?fallnetz.GetPixelBilinear(uv.x,uv.y):Color.black;
             Vector3 delta=new Vector3(c.r,c.g,c.b);
             Vector3 b=sitzraum.MultiplyPoint3x4(P);
             float f=S(0f,.106f,bind.z);
             Vector3 v=b+w*Vector3.Scale(delta,new Vector3(f,1f,f));
             Vector2 pos=new Vector2((v.x*448f+120.5f)/241f,(v.y*448f+162.5f)/289f);
             float innen=pos.x>=0f&&pos.y>=0f&&pos.x<=1f&&pos.y<=1f?1f:0f;
             float t=innen>.5f&&fallkontakt?fallkontakt.GetPixelBilinear(pos.x,pos.y).r:0f;
             float d=v.z-t;
             float halt=f*innen*S(-.037f,.001f,t)*(1f-S(.161f,.227f,v.z-t));
             float ein=S(.016f,.123f,-delta.y)*.86f;
             float k=art==14 ? .0069f : .0046f;
             v.z+=halt*(Max(0f,k-d)-ein*Max(0f,d-k));
             P=sitzwelt.MultiplyPoint3x4(v);
          }
       }
       punkte[i]=lokal.MultiplyPoint3x4(P);
    }
 }
 public void Dispose(){
    if(ausgabe)Daten.Entferne(ausgabe.gameObject);
    Daten.Entferne(puffer);Daten.Entferne(pose);
 }
}
}
