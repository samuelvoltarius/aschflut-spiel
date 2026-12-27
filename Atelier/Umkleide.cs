using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// An- und Ausziehen als Handlung. Sichtbarkeit und Spielzustand wechseln sofort (Lagenflags bleiben
// die einzige Wahrheit); gezeigt wird darüber: Beim Anlegen läuft der Stoffrand über den Körper und
// beide Hände führen ihn, beim Ablegen halten die Hände das Stück, lassen es los und es fällt zu Boden.
public sealed class Umkleide:IDisposable {
 public const float Dauer=1.35f,Halt=.95f;
 static readonly int Rand=Shader.PropertyToID("_Anzug");
 readonly Spielerin h;readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
 readonly float[] lauf={-1,-1,-1,-1,-1,-1};
 readonly bool[] war=new bool[6];
 readonly List<Ablage>[] boden=new List<Ablage>[6];
 readonly List<string>[] schmuck=new List<string>[6];
 bool absicht;float halten;
 public Umkleide(Spielerin h){this.h=h;for(int i=0;i<6;i++){boden[i]=new List<Ablage>();schmuck[i]=new List<string>();war[i]=h.lagen[i];}}
 public bool Laeuft(int lage)=>lauf[lage]>=0;
 public int AmBoden(int lage)=>boden[lage].Count;
 public bool Ruht(int lage)=>boden[lage].TrueForAll(a=>a.Ruht);
 public IReadOnlyList<Ablage> Stuecke(int lage)=>boden[lage];
 // Nur eine bewusste Handlung wird gespielt, nie ein Ladevorgang, ein Figurenwechsel oder eine Reparatur.
 public void Wechsel(){absicht=true;h.Anziehen();absicht=false;}
 internal void Nach(){
   for(int l=0;l<6;l++){
     bool an=h.lagen[l];if(an==war[l])continue;war[l]=an;
     if(an){Aufheben(l);if(absicht){lauf[l]=0;Setze(l,0);}else if(lauf[l]>=0)Ende(l);}
     else{if(lauf[l]>=0)Ende(l);if(absicht&&h.ort.gameObject.activeInHierarchy)Ablegen(l);}
   }
 }
 static (float oben,float unten) Bereich(int l)=>l==0?(1.56f,1.04f):l==1?(1.12f,-.12f):l==2?(1.12f,-.26f):l==3?(1.50f,.10f):l==4?(.92f,-.02f):(.40f,-.03f);
 float Hoehe(int l){var (o,u)=Bereich(l);float t=SmoothStep(0,1,Clamp01(lauf[l]/Dauer));return l<4?Lerp(o,u,t):Lerp(u,o,t);}
 IEnumerable<Renderer> Teile(int l){
   foreach(var kv in h.gruppe)if(kv.Value==l&&kv.Key){
     if(kv.Key is SkinnedMeshRenderer s&&h.strick.stoff.TryGetValue(s,out var p)&&p.ausgabe)yield return p.ausgabe;
     yield return kv.Key;
   }
   foreach(var b in h.gewebe.bahnen)if(b.lage==l)yield return b.ausgabe;
 }
 void Setze(int l,float an=1){
   var v=new Vector4(Hoehe(l),l<4?1:-1,1,0);
   foreach(var r in Teile(l)){r.GetPropertyBlock(block);block.SetVector(Rand,v);r.SetPropertyBlock(block);}
 }
 void Ende(int l){
   lauf[l]=-1;
   foreach(var r in Teile(l))if(r.HasPropertyBlock()){r.GetPropertyBlock(block);block.SetVector(Rand,Vector4.zero);r.SetPropertyBlock(block);}
 }
 void Aufheben(int l){
   foreach(var a in boden[l])a.Dispose();boden[l].Clear();
   foreach(var c in schmuck[l])h.fall.Hole(c);schmuck[l].Clear();
 }
 void Ablegen(int l){
   Aufheben(l);bool haende=l<4&&Frei;
   foreach(var kv in h.gruppe){
     if(kv.Value!=l||!kv.Key)continue;var r=kv.Key;
     if(Gewebe.Frei(r.name)||Gliederkette.Alt(r.name))continue;
     // Tragen() fragt die Lage selbst ab; für das eben abgelegte Stück zählt der Stand davor.
     h.lagen[l]=true;bool getragen=h.Tragen(r,l);h.lagen[l]=false;if(!getragen)continue;
     var q=r;if(r is SkinnedMeshRenderer s&&h.strick.stoff.TryGetValue(s,out var p)&&p.ausgabe)q=p.ausgabe;
     int art=Spielerin.Art(r.sharedMaterial.name);
     if(l==4||art==14||art==17||art==18||art==19)boden[l].Add(new Ablage(h,q,haende));
     else{string c="Abgelegt · "+r.name;if(h.fall.Loese(c,q,q.bounds.size.magnitude>.09f))schmuck[l].Add(c);}
   }
   foreach(var b in h.gewebe.bahnen)if(b.lage==l&&b.verbrannt<1&&!b.ab)boden[l].Add(new Ablage(h,b.ausgabe,haende));
   if(haende)halten=Halt;
 }
 bool Frei=>h.pflege!=null&&!h.pflege.Beschaeftigt&&(!h.pflege.imFeld||h.pflege.freiImFeld)&&h.rig.schwimmAnteil<.1f;
 // Führt die Hände, bevor der Stoff rechnet; Körperhaltung und Beine bleiben beim Spiel.
 internal void Haende(float dt){
   halten=Max(0,halten-dt);if(!Frei)return;
   float w=0;Vector3 z=default;
   if(halten>0){float t=1-halten/Halt;w=SmoothStep(0,1,Min(t*2.9f,(1-t)*2.6f));z=new Vector3(.235f,Lerp(1.22f,1.03f,t),Lerp(.20f,.36f,t));}
   else for(int l=0;l<4;l++)if(lauf[l]>=0){
     float t=lauf[l]/Dauer;w=SmoothStep(0,1,Min(t*3.4f,(1-t)*3.2f));
     float y=Clamp(Hoehe(l),.84f,1.43f);z=new Vector3(y>1.3f?.17f:.205f,y,y>1.15f?.17f:.12f);break;
   }
   if(w<=.001f)return;
   for(int s=0;s<2;s++)h.pflege.Fuehre(s,new Vector3(s==0?-z.x:z.x,z.y+h.rig.Lokal("pelvis").y-Becken,z.z),w);
 }
 const float Becken=.985f;
 internal void Tick(float dt){
   for(int l=0;l<6;l++){
     if(lauf[l]>=0&&dt>0){lauf[l]+=dt;if(lauf[l]>=Dauer)Ende(l);else Setze(l);}
     for(int i=boden[l].Count-1;i>=0;i--){var a=boden[l][i];a.Tick(dt);if(!h.studio&&(a.Mitte-h.ort.position).sqrMagnitude>75*75){a.Dispose();boden[l].RemoveAt(i);}}
   }
 }
 public void Dispose(){for(int l=0;l<6;l++){foreach(var a in boden[l])a.Dispose();boden[l].Clear();}}
}
// Ein abgelegtes Stück: eigenes Netz in Weltkoordinaten, grobes Fadennetz, legt sich auf den echten Boden
// (auch über Steine und Stufen), faltet sich übereinander, kommt zur Ruhe und rechnet dann nicht mehr.
public sealed class Ablage:IDisposable {
 readonly Spielerin h;readonly GameObject obj;readonly Mesh netz;readonly Material[] stoff;
 readonly Vector3[] p,alt,v,rest;readonly float[] hoch;readonly int[] griff;readonly Vector3[] ab;
 const int K=8;readonly List<(int a,int b,float l)> biegung=new List<(int,int,float)>();
 readonly int[] k3;readonly float[] g3;readonly List<(int a,int b,float l)> faden=new List<(int,int,float)>();
 readonly float sk;float zeit,uhr,still;public bool Ruht{get;private set;}
 public Vector3 Mitte{get;private set;}
 public int Punkte=>p.Length;public Vector3 Punkt(int i)=>p[i];public float Zeit=>zeit;
 public Ablage(Spielerin h,Renderer r,bool haende){
   this.h=h;sk=h.ort.lossyScale.x;obj=Daten.Gruppe("Abgelegt · "+r.name);obj.layer=h.ort.gameObject.layer;
   if(r is SkinnedMeshRenderer s){netz=new Mesh();s.BakeMesh(netz,false);}else netz=UnityEngine.Object.Instantiate(r.GetComponent<MeshFilter>().sharedMesh);
   netz.MarkDynamic();netz.name="Abgelegt · "+r.name;obj.AddComponent<MeshFilter>().sharedMesh=netz;
   var o=obj.AddComponent<MeshRenderer>();stoff=Array.ConvertAll(r.sharedMaterials,m=>new Material(m));
   foreach(var m in stoff){m.SetFloat("_EigenerHalt",1);m.SetFloat("_Greift",0);m.SetVector("_Rutsch",Vector4.zero);}
   o.sharedMaterials=stoff;o.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
   // Risse und Kerben des Stücks bleiben am Boden sichtbar.
   if(r.HasPropertyBlock()){var b=new MaterialPropertyBlock();r.GetPropertyBlock(b);b.SetVector("_Anzug",Vector4.zero);o.SetPropertyBlock(b);}
   v=netz.vertices;var mat=r.transform.localToWorldMatrix;for(int i=0;i<v.Length;i++)v[i]=mat.MultiplyPoint3x4(v[i]);
   float zelle=.030f*sk;Dictionary<Vector3Int,int> kopf;int[] nr=new int[v.Length];List<Vector3> summe;List<int> zahl;
   while(true){
     kopf=new Dictionary<Vector3Int,int>();summe=new List<Vector3>();zahl=new List<int>();
     for(int i=0;i<v.Length;i++){var c=Vector3Int.FloorToInt(v[i]/zelle);if(!kopf.TryGetValue(c,out int n)){kopf[c]=n=summe.Count;summe.Add(default);zahl.Add(0);}nr[i]=n;summe[n]+=v[i];zahl[n]++;}
     if(summe.Count<=640)break;zelle*=1.25f;
   }
   int z=summe.Count;p=new Vector3[z];alt=new Vector3[z];hoch=new float[z];griff=new int[z];ab=new Vector3[z];
   float lo=float.MaxValue,hi=float.MinValue;for(int i=0;i<z;i++){p[i]=alt[i]=summe[i]/zahl[i];lo=Min(lo,p[i].y);hi=Max(hi,p[i].y);}
   var schon=new HashSet<long>();var nach=new List<int>[z];for(int i=0;i<z;i++)nach[i]=new List<int>();
   void F(int a,int b){if(a==b)return;if(a>b){int t=a;a=b;b=t;}if(schon.Add((long)a<<32|(uint)b)){faden.Add((a,b,Vector3.Distance(p[a],p[b])));nach[a].Add(b);nach[b].Add(a);}}
   for(int m=0;m<netz.subMeshCount;m++){var t=netz.GetTriangles(m);for(int i=0;i<t.Length;i+=3){int a=nr[t[i]],b=nr[t[i+1]],c=nr[t[i+2]];F(a,b);F(b,c);F(c,a);}}
   float top=hi-Max(.03f*sk,(hi-lo)*.12f);
   for(int i=0;i<z;i++){
     float f=PerlinNoise(p[i].x*5.5f/sk+p[i].y*4f/sk+31,p[i].z*5.5f/sk-p[i].y*3f/sk+57);hoch[i]=(.0022f+.021f*InverseLerp(lo,hi,p[i].y)*(.45f+.55f*f)+.004f*f)*sk;
     griff[i]=haende&&p[i].y>top?(h.ort.InverseTransformPoint(p[i]).x<0?1:2):0;
   }
   for(int s0=0;s0<2;s0++){var g=Hand(s0);for(int i=0;i<z;i++)if(griff[i]==s0+1)ab[i]=(p[i]-g)*.35f;}
   // Weiche Verteilung auf bis zu acht Fadenpunkte, die am Rand auf null ausläuft: keine Knicke an Zellgrenzen.
   k3=new int[v.Length*K];g3=new float[v.Length*K];rest=new Vector3[v.Length];float weite=2.1f*zelle;var nah=new List<(float d,int k)>();
   for(int i=0;i<v.Length;i++){
     int a=nr[i];nah.Clear();nah.Add(((p[a]-v[i]).magnitude,a));
     foreach(int k in nach[a]){float d=(p[k]-v[i]).magnitude;if(d<weite)nah.Add((d,k));}
     nah.Sort((x,y)=>x.d.CompareTo(y.d));float w=0;int n=Min(K,nah.Count);var sum=Vector3.zero;
     for(int j=0;j<K;j++){float g=0;int k=a;if(j<n){k=nah[j].k;float q=nah[j].d/weite;g=Pow(Max(.0001f,1-q*q),2);}k3[K*i+j]=k;g3[K*i+j]=g;w+=g;}
     for(int j=0;j<K;j++){g3[K*i+j]/=w;sum+=p[k3[K*i+j]]*g3[K*i+j];}
     rest[i]=v[i]-sum;
   }
   // Biegung: Punkte über eine Ecke halten Abstand, damit das Tuch rund fällt statt spitz zu knicken.
   var ecke=new HashSet<long>();for(int i=0;i<z;i++)foreach(int k in nach[i])foreach(int m in nach[k])if(m>i&&!nach[i].Contains(m)&&ecke.Add((long)i<<32|(uint)m)&&(m+i)%2==0)biegung.Add((i,m,.72f*Vector3.Distance(p[i],p[m])));
   if(!haende)for(int i=0;i<z;i++)alt[i]-=h.ort.forward*(.35f*sk/90);
   Setze();
 }
 Vector3 Hand(int s)=>h.ort.TransformPoint(h.pflege.Griff(s));
 void Setze(){
   float r=Exp(-5*zeit);var m=Vector3.zero;
   for(int i=0;i<v.Length;i++){var q=rest[i]*r;for(int j=0,e=K*i;j<K&&g3[e]>0;j++,e++)q+=p[k3[e]]*g3[e];v[i]=q;}
   foreach(var q in p)m+=q;Mitte=m/p.Length;
   netz.vertices=v;netz.RecalculateNormals();netz.RecalculateBounds();
 }
 public void Tick(float dt){
   bool da=h.ort.gameObject.activeInHierarchy;if(obj.activeSelf!=da)obj.SetActive(da);
   if(Ruht||dt<=0)return;const float ds=1f/90;uhr+=Min(dt,.12f);bool neu=false;
   while(uhr>=ds){
     uhr-=ds;zeit+=ds;neu=true;float weg=0;bool fest=zeit<Umkleide.Halt*.8f;
     var fall=Vector3.down*(9.81f*sk*ds*ds);var g0=fest?Hand(0):default;var g1=fest?Hand(1):default;
     // Luftwiderstand der offenen Fläche: das Tuch sinkt, statt wie ein Stein zu fallen.
     for(int i=0;i<p.Length;i++){var u=(p[i]-alt[i])*.965f;alt[i]=p[i];p[i]+=u+fall;}
     for(int n=0;n<5;n++){
       for(int j=0;j<faden.Count;j++){var (a,b,l)=faden[(n&1)==0?j:faden.Count-1-j];var d=p[b]-p[a];float c=d.magnitude;if(c<1e-7f)continue;
         // Druck gibt leicht nach, Zug nicht: so entstehen Falten.
         d*=(1-l/c)*(c>l?.5f:.14f);p[a]+=d;p[b]-=d;}
       if(n%2==0)foreach(var (a,b,l) in biegung){var d=p[b]-p[a];float c=d.magnitude;if(c>=l||c<1e-7f)continue;d*=(1-l/c)*.16f;p[a]+=d;p[b]-=d;}
       if(fest)for(int i=0;i<p.Length;i++)if(griff[i]>0)p[i]=alt[i]=Vector3.Lerp(p[i],(griff[i]==1?g0:g1)+ab[i],Min(1,zeit*4));
     }
     for(int i=0;i<p.Length;i++){
       var q=h.ort.InverseTransformPoint(p[i]);
       if(!fest&&zeit<2.2f&&q.y>h.gewebe.niveau+.05f&&q.x*q.x+q.z*q.z<.5f){var u=q;h.gewebe.Abstand(ref u);var d=h.ort.TransformVector(Vector3.ClampMagnitude(u-q,.012f));p[i]+=d;alt[i]+=d*.8f;q=u;}
       float grund=h.gewebe.niveau;if(h.gewebe.boden!=null&&q.y<grund+.41f)grund+=h.gewebe.boden(q);
       float y=h.ort.position.y+grund*sk+hoch[i];
       if(p[i].y<=y){var u=p[i]-alt[i];p[i].y=y;alt[i]=p[i]-new Vector3(u.x*.35f,0,u.z*.35f);}
       weg=Max(weg,(p[i]-alt[i]).sqrMagnitude);
     }
     still=weg<Pow(.0011f*sk,2)&&!fest?still+ds:0;
     if(still>.3f||zeit>6.5f){Ruht=true;break;}
   }
   if(neu)Setze();
 }
 public void Dispose(){Daten.Entferne(obj);Daten.Entferne(netz);foreach(var m in stoff)Daten.Entferne(m);}
}
}
