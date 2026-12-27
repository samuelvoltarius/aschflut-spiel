using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ein gemeinsames Abdeckungssystem für Oberkörper und Becken.
// Innen: genau ein blickdichtes, am Körper verankertes Teil (Oberteil und kurze Hose). Es hängt an
// denselben Gelenken und Korrekturformen wie die Haut, ist geglättet und wird NIE ausgeblendet.
// Außen: je Stelle höchstens eine Seidenbahn. Als Gewandseide, wo das Gewand offen geschnitten ist,
// als leuchtender Schleier, wo Stoff abgelegt oder beschädigt ist. Form und Bewegung sind dieselben.
// Liegt Rüstung oder Berufskleidung darüber, entfallen die Bahnen ganz.
public sealed class Abdeckung:IDisposable {
 public const int Links=0,Rechts=1,Vorn=2,Hinten=3;
 sealed class Vorlage{public Mesh netz;public int[] kanaele;public Vector3[] ruhe;}
 static readonly Vorlage[] cache=new Vorlage[3];
 readonly Spielerin h;readonly Vorlage vorlage;
 public readonly SkinnedMeshRenderer innen;
 public readonly Seidenbahn[] bahnen;
 // Schleieranteil und Entfaltung je Stelle, 0..1. Beide laufen über Zeit, nie über Bilder.
 public readonly float[] magie=new float[4],auf=new float[4];
 // Nur für Prüfungen: Bahnen weglassen, damit der Innenteil allein gemessen wird.
 public bool nurInnen;
 bool erst=true;Material[] haeute;
 // Kontur des Innenteils in Schneiderkoordinaten; gespiegelt in Abdeckung.cginc (InnenForm).
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 public static float Oben(float a,float z)=>Lerp(1.287f,1.388f+.034f*S(.02f,.09f,a)-.077f*S(.137f,.195f,a),S(-.05f,.055f,z));
 public static float Unten(float a,float z)=>Lerp(1.244f,1.232f,S(-.05f,.055f,z));
 public static float Bund(float a,float z)=>Lerp(1.060f,1.027f,S(-.069f,.06f,z))+.022f*S(.03f,.17f,a);
 public static float Bein(float a)=>.838f+.052f*S(.075f,.185f,a);
 public static float Form(Vector3 p){
   float a=Abs(p.x);
   if(p.y>1.13f)return Min(Min(Oben(a,p.z)-p.y,p.y-Unten(a,p.z)),.232f-a);
   return Min(Min(Bund(a,p.z)-p.y,p.y-Bein(a)),.232f-a);
 }
 // Erst die fertige Datei, sonst rechnen.
 static Vorlage Baue(Skelett rig,int nr){
   var q=rig.haut.sharedMesh;ulong k=Innenteildatei.Kennung(q,1/rig.haut.transform.localToWorldMatrix.MultiplyVector(Vector3.up).magnitude);
   var m=Innenteildatei.Lies(nr,k,q.bindposes,out var kan,out var ruhe);if(m)return new Vorlage{netz=m,kanaele=kan,ruhe=ruhe};
   var v=Rechne(rig);if(Innenteildatei.Schreiben)Innenteildatei.Schreibe(nr,k,v.netz,v.kanaele);return v;
 }
 static Vorlage Rechne(Skelett rig){
   var uhr=System.Diagnostics.Stopwatch.StartNew();
   var q=rig.haut.sharedMesh;var pos=q.vertices;var nor=q.normals;var w=q.boneWeights;var tri=q.triangles;
   var feld=new List<Vector3>();q.GetUVs(1,feld);var start=new List<Vector3>();q.GetUVs(4,start);
   var arm=new bool[rig.haut.bones.Length];
   for(int i=0;i<arm.Length;i++){string s=rig.haut.bones[i]?rig.haut.bones[i].name:"";arm[i]=s.StartsWith("upperarm")||s.StartsWith("lowerarm")||s.StartsWith("arm_")||s.StartsWith("fore_")||s.StartsWith("hand");}
   var nr=new int[pos.Length];var ids=new List<int>();
   for(int i=0;i<pos.Length;i++){bool ja=Form(feld[i])>-.030f&&!arm[w[i].boneIndex0];nr[i]=ja?ids.Count:-1;if(ja)ids.Add(i);}
   var f=new List<int>();
   for(int i=0;i<tri.Length;i+=3){int a=nr[tri[i]],b=nr[tri[i+1]],c=nr[tri[i+2]];if(a>=0&&b>=0&&c>=0){f.Add(a);f.Add(b);f.Add(c);}}
   int n=ids.Count;
   // Punkte an Farbnähten zusammenführen, sonst risse die Glättung dort auf.
   var schw=new int[n];var kopf=new Dictionary<Vector3Int,int>();int z=0;
   for(int i=0;i<n;i++){var k=Vector3Int.RoundToInt(feld[ids[i]]*50000f);if(!kopf.TryGetValue(k,out int g))kopf[k]=g=z++;schw[i]=g;}
   var nb=new HashSet<int>[z];for(int i=0;i<z;i++)nb[i]=new HashSet<int>();
   for(int i=0;i<f.Count;i+=3)for(int k=0;k<3;k++){int a=schw[f[i+k]],b=schw[f[i+(k+1)%3]];if(a!=b){nb[a].Add(b);nb[b].Add(a);}}
   var nach=Array.ConvertAll(nb,s=>{var a=new int[s.Count];s.CopyTo(a);return a;});
   var mat=rig.haut.transform.localToWorldMatrix;float mass=1/mat.MultiplyVector(Vector3.up).magnitude;
   var o=new Vector3[z];var on=new Vector3[z];
   for(int i=0;i<n;i++){o[schw[i]]=pos[ids[i]];on[schw[i]]+=nor[ids[i]];}
   for(int i=0;i<z;i++)on[i].Normalize();
   void Glatt(Vector3[] v,int mal){var t=new Vector3[z];for(int r=0;r<mal;r++){for(int i=0;i<z;i++){var l=nach[i];if(l.Length==0){t[i]=v[i];continue;}var s=Vector3.zero;foreach(int k in l)s+=v[k];t[i]=Vector3.Lerp(v[i],s/l.Length,.5f);}Array.Copy(t,v,z);}}
   Vector3[] Normalen(Vector3[] v){var t=new Vector3[z];for(int i=0;i<f.Count;i+=3){int a=schw[f[i]],b=schw[f[i+1]],c=schw[f[i+2]];var k=Vector3.Cross(v[b]-v[a],v[c]-v[a]);t[a]+=k;t[b]+=k;t[c]+=k;}
     // Breit gemittelt: In Hautfalten kippen einzelne Dreiecke um, ihre Richtung darf nichts bewegen.
     Glatt(t,24);double seite=0;for(int i=0;i<z;i++){t[i].Normalize();seite+=Vector3.Dot(t[i],on[i]);}
     if(seite<0)for(int i=0;i<z;i++)t[i]=-t[i];return t;}
   // Fairung über echte Millimeter statt über Netzkanten: Wo die Haut fein unterteilt ist, wird
   // genauso weit geglättet wie auf glatten Flächen. Drei implizite Schritte, je mit CG gelöst.
   var kante=new float[z][];var diag=new float[z];
   // Das Oberteil wird breiter geglättet als das Becken: Es soll wie gespannter Stoff wirken.
   var brust=new bool[z];for(int i=0;i<n;i++)if(feld[ids[i]].y>1.13f)brust[schw[i]]=true;
   float klein=.0004f*mass;
   for(int i=0;i<z;i++){var l=nach[i];var g=kante[i]=new float[l.Length];float weite=(brust[i]?.030f:.025f)*mass,zeit=weite*weite/6,s=0;for(int k=0;k<l.Length;k++){g[k]=zeit/Max((o[l[k]]-o[i]).sqrMagnitude,klein*klein);s+=g[k];}diag[i]=s+Max(1,l.Length)*.25f;}
   void Fairen(Vector3[] v){
     var b=new Vector3[z];var r=new Vector3[z];var d=new Vector3[z];var q0=new Vector3[z];
     for(int i=0;i<z;i++)b[i]=v[i]*(Max(1,nach[i].Length)*.25f);
     void A(Vector3[] x,Vector3[] y)=>System.Threading.Tasks.Parallel.For(0,8,t=>{for(int i=z*t/8;i<z*(t+1)/8;i++){float g=diag[i],sx=g*x[i].x,sy=g*x[i].y,sz=g*x[i].z;var l=nach[i];var k0=kante[i];for(int k=0;k<l.Length;k++){ref var e=ref x[l[k]];float f=k0[k];sx-=f*e.x;sy-=f*e.y;sz-=f*e.z;}y[i]=new Vector3(sx,sy,sz);}});
     A(v,r);double rz=0,r0=0;for(int i=0;i<z;i++){r[i]=b[i]-r[i];d[i]=r[i]/diag[i];rz+=Vector3.Dot(r[i],d[i]);}r0=rz;
     for(int it=0;it<160&&rz>r0*1e-7;it++){
       A(d,q0);double dq=0;for(int i=0;i<z;i++)dq+=Vector3.Dot(d[i],q0[i]);if(dq<=0)break;float al=(float)(rz/dq);double neu=0;
       for(int i=0;i<z;i++){v[i]+=d[i]*al;r[i]-=q0[i]*al;neu+=r[i].sqrMagnitude/diag[i];}
       float be=(float)(neu/rz);rz=neu;for(int i=0;i<z;i++)d[i]=r[i]/diag[i]+d[i]*be;
     }
   }
   var g0=(Vector3[])o.Clone();for(int i=0;i<3;i++)Fairen(g0);var gn=Normalen(g0);
   // Hülle: Vor jedem Tuchpunkt darf im Umkreis von 6 mm keine Hautstelle weiter außen liegen.
   // Der nötige Hub wirkt als breites, weiches Feld, so überspannt das Tuch Vertiefungen und Kanten.
   float luft=.0042f*mass,zelle=.006f*mass;var haeufig=new Dictionary<Vector3Int,List<int>>();var schon=new HashSet<Vector3Int>();
   for(int i=0;i<z;i++){if(!schon.Add(Vector3Int.FloorToInt(o[i]/(.0012f*mass))))continue;var k=Vector3Int.FloorToInt(o[i]/zelle);if(!haeufig.TryGetValue(k,out var l))haeufig[k]=l=new List<int>();l.Add(i);}
   // Nur die eigene Umgebung zählt, sonst wüchse die Hülle an der Leiste dem Schenkel entgegen.
   var not=new float[z];var traeger=new int[z];float nahe=.024f*mass;
   // Steg im Schritt: hier verschieben Hocke und weiter Schritt die Haut am stärksten, darum mehr Luft.
   var mehr=new float[z];for(int i=0;i<n;i++){var f0=feld[ids[i]];mehr[schw[i]]=1+2.6f*(1-S(.022f,.050f,Abs(f0.x)))*(1-S(.945f,.968f,f0.y))*S(-.085f,-.055f,f0.z)*(1-S(.035f,.07f,f0.z))
     // Vorn an der Leiste schiebt sich die Hautfalte beim Beugen nach außen.
     +.9f*(1-S(.09f,.11f,Abs(f0.x)))*S(.93f,.95f,f0.y)*(1-S(.995f,1.015f,f0.y))*S(.055f,.075f,f0.z);}
   void Huelle(float grund,float luft0)=>System.Threading.Tasks.Parallel.For(0,z,i=>{float frei=luft0*mehr[i];
       var nn=gn[i];int oben=i;float hub=Max(grund,Vector3.Dot(o[i]-g0[i],nn)+frei);var c=Vector3Int.FloorToInt(o[i]/zelle);
       for(int x=-5;x<=5;x++)for(int y=-5;y<=5;y++)for(int w0=-5;w0<=5;w0++){
         if(x*x+y*y+w0*w0>30||!haeufig.TryGetValue(c+new Vector3Int(x,y,w0),out var l))continue;
         foreach(int k in l){if((o[k]-o[i]).sqrMagnitude>nahe*nahe||Vector3.Dot(on[k],nn)<-.1f)continue;var q1=o[k]-g0[i];float h1=Vector3.Dot(q1,nn);if((q1-nn*h1).sqrMagnitude<zelle*zelle&&h1+frei>hub){hub=h1+frei;oben=k;}}
       }
       not[i]=hub;traeger[i]=oben;});
   // Der Hub wirkt über echte Zentimeter: erst das Höchste im Umkreis, dann weich gemittelt.
   // So hebt eine einzelne Erhebung die ganze Fläche, statt sich im Tuch abzuzeichnen.
   // Auch die Richtung wird so gemittelt; über Netzkanten knüllte das Tuch an fein unterteilten Stellen.
   var nachbar=new int[z][];var gewicht=new float[z][];{
     float gross=.020f*mass;var g=new Dictionary<Vector3Int,List<int>>();
     for(int i=0;i<z;i++){var k=Vector3Int.FloorToInt(o[i]/gross);if(!g.TryGetValue(k,out var l))g[k]=l=new List<int>();l.Add(i);}
     System.Threading.Tasks.Parallel.For(0,z,i=>{float weit=(brust[i]?.020f:.015f)*mass;var a=new List<int>();var c=Vector3Int.FloorToInt(o[i]/gross);
       for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int w0=-1;w0<=1;w0++)if(g.TryGetValue(c+new Vector3Int(x,y,w0),out var l))foreach(int k in l)if((o[k]-o[i]).sqrMagnitude<weit*weit&&(k==i||Vector3.Dot(gn[k],gn[i])>.2f))a.Add(k);
       nachbar[i]=a.ToArray();});
     // Flächengewicht: fein unterteilte Stellen zählen nicht mehr als glatte.
     System.Threading.Tasks.Parallel.For(0,z,i=>{float weit=(brust[i]?.020f:.015f)*mass;var a=nachbar[i];var f0=gewicht[i]=new float[a.Length];float s=0;for(int j=0;j<a.Length;j++){float q1=1-(o[a[j]]-o[i]).sqrMagnitude/(weit*weit);s+=f0[j]=q1*q1/nachbar[a[j]].Length;}for(int j=0;j<a.Length;j++)f0[j]/=s;});
   }
   // Im Steg und an der Leiste zählt die Reserve für tiefe Hocke und Sprung, dort bleibt der enge Hub
   // entlang der Netzkanten. Vorn mittig, wo er knüllte, und oben gilt der breite.
   var vorn=new float[z];for(int i=0;i<n;i++){var f0=feld[ids[i]];vorn[schw[i]]=f0.y>1.13f?1:S(.050f,.080f,f0.z)*(1-S(.050f,.070f,Abs(f0.x)));}
   void Breit(){
     var kurz=(float[])not.Clone();
     for(int d=0;d<3;d++){var t=(float[])kurz.Clone();for(int i=0;i<z;i++)foreach(int k in nach[i])t[i]=Max(t[i],kurz[k]);kurz=t;}
     for(int d=0;d<4;d++){var t=new float[z];for(int i=0;i<z;i++){float s=kurz[i];foreach(int k in nach[i])s+=kurz[k];t[i]=s/(1+nach[i].Length);}kurz=t;}
     var hoch=(float[])not.Clone();var mild=new float[z];
     System.Threading.Tasks.Parallel.For(0,z,i=>{foreach(int k in nachbar[i])hoch[i]=Max(hoch[i],not[k]);});
     System.Threading.Tasks.Parallel.For(0,z,i=>{var a=nachbar[i];var f0=gewicht[i];float s=0;for(int j=0;j<a.Length;j++)s+=hoch[a[j]]*f0[j];mild[i]=Lerp(kurz[i],s,vorn[i]);});
     not=mild;
   }
   Vector3[] Richtung(Vector3[] v){
     var t=Normalen(v);var r=new Vector3[z];
     System.Threading.Tasks.Parallel.For(0,z,i=>{if(!brust[i]){r[i]=t[i];return;}var a=nachbar[i];var f0=gewicht[i];var s=Vector3.zero;for(int j=0;j<a.Length;j++)s+=t[a[j]]*f0[j];r[i]=s.normalized;});return r;
   }
   for(int r=0;r<4;r++){
     Huelle(0,luft);Breit();
     for(int i=0;i<z;i++)g0[i]+=gn[i]*not[i];
     if(r<2)Glatt(g0,6);
     gn=Richtung(g0);
   }
   // Rest anheben, danach den Spielraum zur höchsten Hautstelle im Umkreis merken (ao.x).
   Huelle(0,luft*.85f);var rest=not;Breit();for(int i=0;i<z;i++)not[i]=Lerp(rest[i],not[i],vorn[i]);for(int i=0;i<z;i++)g0[i]+=gn[i]*not[i];gn=Richtung(g0);Huelle(-.02f*mass,0);
   // Jeder Tuchpunkt folgt der Hautstelle, die er gerade überdeckt, nicht der verborgenen darunter.
   // Weich gemittelte Gewichte halten ihn auch in tiefer Hocke und bei weitem Schritt außen.
   int kn=rig.haut.bones.Length;var last=new float[z*kn];var erste=new int[z];for(int i=n-1;i>=0;i--)erste[schw[i]]=ids[i];
   for(int i=0;i<z;i++){var b=w[erste[traeger[i]]];int q0=i*kn;last[q0+b.boneIndex0]+=b.weight0;last[q0+b.boneIndex1]+=b.weight1;last[q0+b.boneIndex2]+=b.weight2;last[q0+b.boneIndex3]+=b.weight3;}
   for(int r=0;r<6;r++){var t=new float[last.Length];System.Threading.Tasks.Parallel.For(0,z,i=>{var l=nach[i];float f=.5f/Max(1,l.Length);int q0=i*kn;for(int j=0;j<kn;j++)t[q0+j]=.5f*last[q0+j];foreach(int k in l){int q1=k*kn;for(int j=0;j<kn;j++)t[q0+j]+=f*last[q1+j];}});last=t;}
   var gw=new BoneWeight[z];
   System.Threading.Tasks.Parallel.For(0,z,i=>{int q0=i*kn;var b=new int[4];var g=new float[4];float s=0;for(int m0=0;m0<4;m0++){int best=0;float bw=-1;for(int j=0;j<kn;j++)if(last[q0+j]>bw){bw=last[q0+j];best=j;}b[m0]=best;g[m0]=Max(0,bw);s+=g[m0];last[q0+best]=-1;}
     gw[i]=new BoneWeight{boneIndex0=b[0],boneIndex1=b[1],boneIndex2=b[2],boneIndex3=b[3],weight0=g[0]/s,weight1=g[1]/s,weight2=g[2]/s,weight3=g[3]/s};});
   var v2=new Vector3[n];var n2=new Vector3[n];var ab=new Vector2[n];var u1=new Vector3[n];var u4=new Vector3[n];var w2=new BoneWeight[n];
   for(int i=0;i<n;i++){int g=schw[i],k=ids[i];v2[i]=g0[g];n2[i]=gn[g];ab[i]=new Vector2(Max(0,-not[g]/mass),0);u1[i]=feld[k];u4[i]=start[k];w2[i]=gw[g];}
   var m=new Mesh{name="Abdeckung · Innenteil",indexFormat=n<65535?IndexFormat.UInt16:IndexFormat.UInt32};
   m.vertices=v2;m.normals=n2;m.boneWeights=w2;m.bindposes=q.bindposes;m.uv3=ab;m.uv4=new Vector2[n];m.uv=new Vector2[n];
   m.SetUVs(1,u1);m.SetUVs(4,u4);m.SetTriangles(f,0,true);
   var dp=new Vector3[pos.Length];var kan=new List<int>();var dz=new Vector3[z];var aus=new Vector3[n];
   for(int s=0;s<q.blendShapeCount;s++){
     q.GetBlendShapeFrameVertices(s,0,dp,null,null);bool an=false;
     for(int i=0;i<z;i++){dz[i]=dp[erste[traeger[i]]];if(dz[i].sqrMagnitude>1e-14f)an=true;}
     if(!an)continue;
     Glatt(dz,3);for(int i=0;i<n;i++)aus[i]=dz[schw[i]];
     kan.Add(s);m.AddBlendShapeFrame(q.GetBlendShapeName(s),q.GetBlendShapeFrameWeight(s,0),aus,null,null);
   }
   if(Ablauf.Test)Ablauf.Log($"Innenteil {n} Punkte, {f.Count/3} Dreiecke, {kan.Count} Formen, {uhr.ElapsedMilliseconds} ms");
   return new Vorlage{netz=m,kanaele=kan.ToArray(),ruhe=u1};
 }
 // Riemen und Halter liegen auf dem Innenteil statt auf der Haut, sonst stächen sie nur stückweise
 // hindurch. Hub je Netzpunkt in Metern; das Netz selbst wird nur einmal je Figur angehoben.
 static readonly Dictionary<Mesh,float[]> gehoben=new Dictionary<Mesh,float[]>();
 public static float[] Hub(Mesh m)=>gehoben.TryGetValue(m,out var h)?h:null;
 static readonly string[] obenauf={"Oberer Riemen","Unterer Riemen","Vorderer Halter","Seitlicher Halter","Satinbahn"};
 static void Heben(bool anlegen,SkinnedMeshRenderer band,SkinnedMeshRenderer haut,Mesh netz){
   var m=band.sharedMesh;if(gehoben.ContainsKey(m))return;
   // Riemen liegen sicher obenauf. Tuch schmiegt sich genau an: Wo es einsinkt, zeigt sich nur die
   // glatte Fläche des Innenteils in derselben Farbe.
   float Radius=anlegen?.003f:.007f,Luft=anlegen?.0003f:.0015f,Zuschlag=anlegen?0:.0035f;
   var weg=haut.transform.worldToLocalMatrix*band.transform.localToWorldMatrix;var zurueck=weg.inverse;
   float mass=1/haut.transform.localToWorldMatrix.MultiplyVector(Vector3.up).magnitude,rad=Radius*mass,weit=.014f*mass;
   var v=m.vertices;var feld=new List<Vector3>();m.GetUVs(1,feld);var p=netz.vertices;var n=netz.normals;int z=v.Length;
   var gitter=new Dictionary<Vector3Int,List<int>>();
   for(int i=0;i<p.Length;i++){var k=Vector3Int.FloorToInt(p[i]/weit);if(!gitter.TryGetValue(k,out var l))gitter[k]=l=new List<int>();l.Add(i);}
   var q=new Vector3[z];var hoch=new float[z];var gilt=new float[z];var richtung=new Vector3[z];
   for(int i=0;i<z;i++){
     q[i]=weg.MultiplyPoint3x4(v[i]);var c=Vector3Int.FloorToInt(q[i]/weit);float best=0,sum=0,ge=0;Vector3 r=default;
     for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int w=-1;w<=1;w++)if(gitter.TryGetValue(c+new Vector3Int(x,y,w),out var l))foreach(int k in l){
       var d=p[k]-q[i];float t=Vector3.Dot(d,n[k]);float seit=(d-n[k]*t).sqrMagnitude;
       if(Abs(t)>.03f*mass||seit>weit*weit)continue;
       float g0=1/(1e-6f*mass*mass+seit);best=Max(best,t+Luft*mass);sum+=(t+Luft*mass)*g0;ge+=g0;r+=n[k]*g0;
     }
     // Anlegen: Die Lage übernimmt die glatte Fläche des Innenteils in beide Richtungen; nur nahe am Körper.
     if(ge>0)gilt[i]=anlegen?1-S(.012f,.022f,Abs(sum/ge)/mass):1;
     hoch[i]=anlegen?(ge>0?sum/ge*gilt[i]:0):best;richtung[i]=r.normalized;
   }
   // Alle Punkte eines Bandquerschnitts gleich weit heben, damit das Band seine Dicke behält.
   var eng=new Dictionary<Vector3Int,List<int>>();
   for(int i=0;i<z;i++){var k=Vector3Int.FloorToInt(q[i]/rad);if(!eng.TryGetValue(k,out var l))eng[k]=l=new List<int>();l.Add(i);}
   float[] Feld(float[] e,bool hoechster){var t=new float[z];System.Threading.Tasks.Parallel.For(0,z,i=>{var c=Vector3Int.FloorToInt(q[i]/rad);float s=0,g=0;
     for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int w=-1;w<=1;w++)if(eng.TryGetValue(c+new Vector3Int(x,y,w),out var l))foreach(int k in l){float d=(q[k]-q[i]).sqrMagnitude;if(d>rad*rad)continue;if(hoechster)s=Max(s,e[k]);else{float f=1-d/(rad*rad);s+=e[k]*f;g+=f;}}
     t[i]=hoechster?s:s/Max(1e-9f,g);});return t;}
   hoch=anlegen?Feld(hoch,false):Feld(Feld(Feld(hoch,true),false),false);gilt=Feld(gilt,false);
   var aus=new float[z];float hoechst=0;
   for(int i=0;i<z;i++){
     // Am Saum läuft das Innenteil flach aus (Figur.shader), dort liegt das Band wieder auf der Haut.
     // Getragen steht das Innenteil bis 3 mm weiter vor als in Schneiderpose (gemessen), daher der feste Zuschlag.
     float h=(hoch[i]+Zuschlag*mass*gilt[i])*S(-.012f,.012f,Form(feld[i]));aus[i]=h/mass;hoechst=Max(hoechst,aus[i]);
     v[i]=zurueck.MultiplyPoint3x4(q[i]+richtung[i]*h);
   }
   m.vertices=v;gehoben.Add(m,aus);
   if(Ablauf.Test)Ablauf.Log($"Riemen {band.name} auf dem Innenteil, höchster Hub {hoechst*1000:F1} mm");
 }
 public Abdeckung(Spielerin h,bool mitBahnen){
   this.h=h;var haut=h.rig.haut;vorlage=cache[h.id]??=Baue(h.rig,h.id);
   foreach(var name in obenauf)foreach(var seite in new[]{".l",".r"})if(h.typ.TryGetValue(name+seite,out var r)&&r is SkinnedMeshRenderer band)Heben(name=="Satinbahn",band,haut,vorlage.netz);
   var o=Daten.Gruppe("Innenteil");o.transform.SetParent(haut.transform,false);
   innen=o.AddComponent<SkinnedMeshRenderer>();innen.sharedMesh=vorlage.netz;innen.bones=haut.bones;innen.rootBone=haut.rootBone;
   innen.quality=SkinQuality.Bone4;innen.updateWhenOffscreen=true;innen.localBounds=haut.localBounds;
   innen.shadowCastingMode=ShadowCastingMode.Off;innen.lightProbeUsage=LightProbeUsage.Off;innen.reflectionProbeUsage=ReflectionProbeUsage.Off;
   innen.sharedMaterial=h.MaterialFuer("innen");
   // Das frühere Futter endet am Innenteil: nie zwei Lagen an derselben Stelle.
   if(h.typ.TryGetValue("Innenfutter",out var futter)){var b=new MaterialPropertyBlock();futter.GetPropertyBlock(b);b.SetFloat("_Unterlage",1);futter.SetPropertyBlock(b);}
   bahnen=mitBahnen?new[]{new Seidenbahn(h,vorlage.netz,vorlage.ruhe,0),new Seidenbahn(h,vorlage.netz,vorlage.ruhe,1),new Seidenbahn(h,vorlage.netz,vorlage.ruhe,2),new Seidenbahn(h,vorlage.netz,vorlage.ruhe,3)}:Array.Empty<Seidenbahn>();
   h.rig.nachform=Folgen;Folgen();
 }
 // Direkt nach der Haut, in jedem Pfad: Innenteil und Haut haben nie verschiedene Formen.
 void Folgen(){
   if(!innen)return;var haut=h.rig.haut;
   for(int j=0;j<vorlage.kanaele.Length;j++)innen.SetBlendShapeWeight(j,haut.GetBlendShapeWeight(vorlage.kanaele[j]));
   innen.enabled=haut.enabled;
 }
 // Unter Rüstung etwas flacher, aber nie bis auf die Haut.
 public const float Eng=.42f;
 public Mesh Netz=>vorlage.netz;
 public bool Bedeckt=>h.gewebe!=null&&h.gewebe.bahnen[0].ausgabe.forceRenderingOff;
 public bool Schadhaft(int s){
   if(s<2){
     if(!h.lagen[0]||h.licht[s]>0)return true;
     if(h.schaden!=null&&h.schaden.teile[s].Grad>.04f)return true;
     return h.pflege!=null&&(s==0?h.pflege.sitz.spur.z:h.pflege.sitz.spur.w)>0;
   }
   if(h.licht[s]>0)return true;
   if(h.gewebe==null)return false;
   if(s==Vorn)return !h.lagen[1]||h.gewebe.bahnen[0].verbrannt>.42f;
   return !h.lagen[2]||h.gewebe.bahnen[1].verbrannt>.42f||h.gewebe.bahnen[2].verbrannt>.42f;
 }
 // Welche Erscheinung an dieser Stelle gerade gilt. Der Innenteil liegt in jedem Fall darunter.
 public enum Lage{Gewand,Seide,Schleier}
 public Lage Zustand(int s)=>Bedeckt?Lage.Gewand:Schadhaft(s)?Lage.Schleier:s<2?Lage.Seide:Lage.Gewand;
 public void Tick(float dt){
   bool zu=Bedeckt,noch=false;
   for(int s=0;s<4;s++){
     var z=Zustand(s);bool m=z==Lage.Schleier;
     // Vorn und hinten ist die Gewandbahn selbst die Seide; dort kommt nur der Schleier hinzu.
     bool da=bahnen.Length>0&&!nurInnen&&z!=Lage.Gewand;
     if(erst){magie[s]=m?1:0;auf[s]=da?1:0;}
     else{
       magie[s]=MoveTowards(magie[s],m?1:0,Min(dt,.1f)/1.3f);
       auf[s]=zu?0:MoveTowards(auf[s],da?1:0,Min(dt,.1f)/1.1f);
     }
     if(s<bahnen.Length)noch|=bahnen[s].Stelle(auf[s],magie[s],h.rig.haut.enabled);
   }
   erst=false;Noetig=noch;
   var mat=innen.sharedMaterial;
   mat.SetVector("_Deck",new Vector4(magie[0],magie[1],magie[2],magie[3]));
   mat.SetFloat("_Eng",zu?Eng:0);
   // Die Haut darunter trägt dieselbe Seide: Selbst ein Durchstich zeigt nur Stoff.
   haeute??=Array.FindAll(new[]{h.MaterialFuer("skin"),h.MaterialFuer("lining"),h.MaterialFuer("legs")},m=>m);
   foreach(var m in haeute)m.SetVector("_Deck",new Vector4(magie[0],magie[1],magie[2],magie[3]));
   mat.SetVector("_Lagen",new Vector4(h.lagen[0]?0:1,h.lagen[1]?0:1,h.schnitt,0));
 }
 // Der gemeinsame Hautkontakt muss auch laufen, wenn nur diese Bahnen hängen.
 public bool Noetig{get;private set;}
 public void Bewegen(Quaternion q,Vector3 v){foreach(var b in bahnen)b.Bewegen(q,v);}
 public void Hefte(bool start){foreach(var b in bahnen)b.Hefte(start);}
 internal int Zahl=>bahnen.Length;
 internal void Schritt(int i,Gewebe g,float dt,float f,float zeit,Vector3 luft)=>bahnen[i].Schritt(g,dt,f,zeit,luft);
 internal void Feinform(int i,Gewebe g)=>bahnen[i].Feinform(g);
 internal void Auftragen(){foreach(var b in bahnen)b.Auftragen();}
 public void Dispose(){h.rig.nachform=null;foreach(var b in bahnen)b.Dispose();if(innen)Daten.Entferne(innen.gameObject);}
}
}
