using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Alter als Form des Gesichts (O44): gesunkene Wangen, Lider und Kinnlinie, dazu Falten mit echter Tiefe.
// Alles steckt in Punkten und Normalen, nicht im Shader. Damit gilt es in jeder Darstellung.
// Ein Feld für beide Köpfe: Das Männergesicht wird dafür auf die Maße des Frauenkopfs umgerechnet.
public static class Altersform {
 struct Rille {public Vector2[] p;public float tiefe,breite,wulst;public Rille(float t,float b,float w,params float[] v){tiefe=t;breite=b;wulst=w;p=new Vector2[v.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector2(v[2*i],v[2*i+1]);}}
 static readonly Rille[] rillen={
  new Rille(.0021f,.0023f,.0022f,.0150f,1.6800f,.0190f,1.6735f,.0245f,1.6640f,.0295f,1.6540f,.0320f,1.6440f,.0325f,1.6380f), // Nase zum Mundwinkel
  new Rille(.0008f,.0019f,.0005f,.0262f,1.6420f,.0288f,1.6340f,.0300f,1.6240f),                                               // Mundwinkel abwärts
  new Rille(.0013f,.0018f,-.0012f,.0145f,1.7030f,.0185f,1.6970f,.0270f,1.6928f,.0360f,1.6930f,.0435f,1.6975f),                // Tränensack
  new Rille(.0008f,.0020f,0,.0360f,1.6900f,.0440f,1.6800f,.0475f,1.6690f),                                                    // Wange
  new Rille(.0007f,.0009f,0,.0490f,1.7145f,.0600f,1.7215f),new Rille(.0008f,.0009f,0,.0495f,1.7110f,.0625f,1.7112f),new Rille(.0007f,.0009f,0,.0490f,1.7070f,.0605f,1.7005f),
  new Rille(.0010f,.0012f,.0003f,.0078f,1.7290f,.0088f,1.7430f),new Rille(.0007f,.0011f,0,0,1.7235f,.0085f,1.7222f),           // Zornesfalte, Nasenwurzel
  new Rille(.0015f,.0024f,0,0,1.6310f,.0165f,1.6296f)};                                                                       // über dem Kinn
 static float Weich(float x){x=Clamp01(x);return x*x*(3-2*x);}
 static float G(float x,float s){x/=s;return Exp(-x*x);}
 // Höhe längs der Normalen, Meter am Frauenkopf.
 static float Hoehe(Vector3 q){
  float s=q.x<0?-1:1,x=Abs(q.x),y=q.y,h=0;
  // Leicht unregelmäßig, links und rechts verschieden.
  float vx=x+.0007f*Sin(y*173+s*1.7f)+.0004f*Sin(y*411+s),vy=y+.0006f*Sin(x*221+s*2.1f)+.0004f*Sin(x*530+s*.7f);
  foreach(var r in rillen){
   float best=1,seite=1,lauf=0;int n=r.p.Length-1;
   for(int i=0;i<n;i++){
    Vector2 a=r.p[i],d=r.p[i+1]-a;float ex=vx-a.x,ey=vy-a.y,l=d.sqrMagnitude,t=Clamp01((ex*d.x+ey*d.y)/l),dx=ex-t*d.x,dy=ey-t*d.y,w=dx*dx+dy*dy;
    if(w<best){best=w;seite=d.x*ey-d.y*ex;lauf=(i+t)/n;}
   }
   best=Sqrt(best);if(best>.022f)continue;
   float mass=Lerp(.35f,1,Weich(lauf*4))*Lerp(.25f,1,Weich((1-lauf)*3.2f));
   h-=mass*r.tiefe*G(best,r.breite);
   if(r.wulst!=0&&seite*Sign(r.wulst)>0)h+=mass*Abs(r.wulst)*G(best-r.breite*2.6f,r.breite*2.1f);
  }
  // Stirnfalten, nach außen auslaufend und unterbrochen.
  if(y>1.735f&&y<1.778f)for(int k=0;k<4;k++){
   float mitte=1.7445f+.0076f*k+.0024f*Cos(x*(74+6*k)+k)+.0007f*Sin(q.x*160+k*2.3f);
   float da=Weich((.043f-x)/.018f)*(.62f+.38f*Sin(q.x*(95+17*k)+k*1.9f));float e=y-mitte;
   h+=(-.00095f*G(e,.0012f)+.00028f*G(e-.0032f,.0022f))*da;
  }
  if(y>1.6505f&&y<1.661f&&x<.022f)h-=.00026f*Pow(Abs(Sin(q.x*560+.4f*Sin(y*900))),6)*G(y-1.6555f,.0036f);
  if(y<1.61f)for(int k=0;k<3;k++)h-=.0011f*G(y-(1.590f-.0155f*k)-.0022f*Cos(x*52+k),.0017f);
  return h;
 }
 // Weiches Gewebe folgt der Schwere.
 static Vector3 Sinken(Vector3 q){
  float s=q.x<0?-1:1,x=Abs(q.x),y=q.y;Vector3 v=default;
  float M(float a,float b,float w,float k)=>G(x-a,w)*G(y-b,k);
  float hohl=M(.052f,1.6650f,.017f,.017f);v+=new Vector3(-.0024f*s,0,-.0032f)*hohl;
  float hamster=M(.040f,1.6235f,.014f,.011f);v+=new Vector3(.0030f*s,-.0030f,.0022f)*hamster;
  float wange=M(.034f,1.6780f,.014f,.013f);v+=new Vector3(.0006f*s,-.0026f,.0006f)*wange;
  float lid=M(.039f,1.7225f,.011f,.0050f);v+=new Vector3(0,-.0019f,.0013f)*lid;
  float schlaefe=M(.062f,1.7350f,.013f,.020f);v+=new Vector3(-.0034f*s,0,-.0010f)*schlaefe;
  float spitze=M(0,1.6790f,.013f,.010f);v+=new Vector3(q.x*.05f,-.0026f,.0004f)*spitze;
  float lippe=M(0,1.6470f,.022f,.0085f);v+=new Vector3(0,(1.6470f-y)*.16f,-.0004f)*lippe;
  float unterkinn=G(x,.036f)*G(y-1.6000f,.012f);v+=new Vector3(0,-.0045f,-.0008f)*unterkinn;
  return v;
 }
 // Der Frauenkopf hat hängende Mundwinkel und innen hochgezogene Brauen. Gealtert wirkt das gequält, deshalb beides in Ruhelage.
 static Vector3 Ruhig(Vector3 q){
  float s=q.x<0?-1:1,x=Abs(q.x),y=q.y;Vector3 v=default;float vorn=Weich((q.z-.040f)/.035f);
  v+=new Vector3(.0004f*s,.0027f,-.0002f)*(G(x-.0255f,.0095f)*G(y-1.6440f,.0085f));
  v+=new Vector3(0,-.0030f,.0004f)*(G(x-.0150f,.0120f)*G(y-1.7330f,.0100f));
  v+=new Vector3(0,.0012f,0)*(G(x-.0480f,.0110f)*G(y-1.7330f,.0090f));
  return q+v*vorn;
 }
 static Vector3 Neu(Vector3 q,Vector3 n,float a){
  float vorn=Weich((q.z-.040f)/.035f);if(vorn<=0||q.y<1.54f||q.y>1.80f)return q;
  return q+(Sinken(q)+n*(2.1f*Hoehe(q)))*(a*vorn*Weich((q.y-1.54f)/.02f));
 }
 // Männerkopf in Frauenmaße: Kinn, Mund, Nase, Auge, Braue, Haaransatz.
 static readonly float[] mannY={1.5000f,1.5830f,1.6231f,1.6560f,1.6974f,1.7165f,1.7700f,1.8300f},frauY={1.5280f,1.6110f,1.6465f,1.6790f,1.7115f,1.7300f,1.7790f,1.8390f};
 static Vector3 VomMann(Vector3 p){int i=0;while(i<6&&p.y>mannY[i+1])i++;float t=(p.y-mannY[i])/(mannY[i+1]-mannY[i]);return new Vector3(p.x*.888f,LerpUnclamped(frauY[i],frauY[i+1],t),(p.z-.03f)*.86f+.012f);}
 static Vector3 ZumMann(Vector3 q,float z){int i=0;while(i<6&&q.y>frauY[i+1])i++;float t=(q.y-frauY[i])/(frauY[i+1]-frauY[i]);return new Vector3(q.x/.888f,LerpUnclamped(mannY[i],mannY[i+1],t),(q.z-.012f)/.86f+.03f);}
 static void Punkt(ref Vector3 p,ref Vector3 n,float a,bool mann){
  if(p.y<1.49f)return;var p0=p;var n0=n;
  Vector3 F(Vector3 x)=>mann?ZumMann(Neu(VomMann(x),n0,a),0):Neu(Ruhig(x),n0,a);
  p=F(p0);var u=Vector3.Cross(n0,Abs(n0.y)<.9f?Vector3.up:Vector3.right).normalized;var v=Vector3.Cross(n0,u);const float e=.00045f;
  var m=Vector3.Cross(F(p0+u*e)-F(p0-u*e),F(p0+v*e)-F(p0-v*e)).normalized;if(Vector3.Dot(m,n0)<0)m=-m;if(m.sqrMagnitude>.5f)n=m;
 }
 // Eigene Kopie des Netzes mit Alter a (0..1). lage bringt Netzpunkte in Kopfkoordinaten der Bindepose.
 public static Mesh Altern(Mesh alt,Matrix4x4 lage,float a,bool mann,int stufen=0){
  var m=stufen>0?Verfeinern(alt,lage,stufen):UnityEngine.Object.Instantiate(alt);m.name=alt.name+" · Alter";m.hideFlags=HideFlags.DontSave;int tief=0;float weit=0;
  var p=m.vertices;var n=m.normals;var r=lage.inverse;var nl=r.transpose;var nr=lage.transpose;
  for(int i=0;i<p.Length;i++){var q=lage.MultiplyPoint3x4(p[i]);var k=nl.MultiplyVector(n[i]).normalized;var q0=q;Punkt(ref q,ref k,a,mann);float dq=(q-q0).magnitude;if(dq>.0015f)tief++;weit=Max(weit,dq);p[i]=r.MultiplyPoint3x4(q);n[i]=nr.MultiplyVector(k).normalized;}
  m.vertices=p;m.normals=n;m.RecalculateBounds();if(Ablauf.Test)Ablauf.Log("Altersform · "+m.name+" · "+p.Length+" Punkte, "+tief+" um mehr als 1,5 mm verschoben, höchstens "+(weit*1000).ToString("F1")+" mm");return m;
 }
 // Teilt nur die Dreiecke des Gesichts, je Stufe in vier. Formen, Gewichte und Karten werden mitgeführt.
 static Mesh Verfeinern(Mesh alt,Matrix4x4 lage,int stufen){
  var p=new List<Vector3>(alt.vertices);var n=new List<Vector3>(alt.normals);var w=new List<BoneWeight>(alt.boneWeights);
  var uv=new List<Vector4>[8];for(int c=0;c<8;c++){var l=new List<Vector4>();alt.GetUVs(c,l);uv[c]=l.Count==p.Count?l:null;}
  var tg=new List<Vector4>(alt.tangents);if(tg.Count!=p.Count)tg=null;
  int f=alt.blendShapeCount,n0=p.Count;var dp=new List<Vector3>[f];var dn=new List<Vector3>[f];var a1=new Vector3[n0];var a2=new Vector3[n0];
  for(int i=0;i<f;i++){alt.GetBlendShapeFrameVertices(i,alt.GetBlendShapeFrameCount(i)-1,a1,a2,null);dp[i]=new List<Vector3>(a1);dn[i]=new List<Vector3>(a2);}
  var tri=new List<int>[alt.subMeshCount];for(int s=0;s<tri.Length;s++)tri[s]=new List<int>(alt.GetTriangles(s));
  bool Drin(int i){var q=lage.MultiplyPoint3x4(p[i]);return q.z>.055f&&q.y>1.53f&&q.y<1.80f;}
  for(int stufe=0;stufe<stufen;stufe++){
   var kante=new Dictionary<long,int>();
   int Mitte(int i,int j){
    long k=i<j?((long)i<<32)|(uint)j:((long)j<<32)|(uint)i;if(kante.TryGetValue(k,out int z))return z;z=p.Count;kante[k]=z;
    var ni=n[i];var nj=n[j];var mp=(p[i]+p[j])*.5f;
    // Rundung zwischen den alten Punkten, damit die Wange nicht eckig bleibt.
    var x=((mp-Vector3.Dot(mp-p[i],ni)*ni)+(mp-Vector3.Dot(mp-p[j],nj)*nj))*.5f;p.Add(Drin(i)&&Drin(j)?Vector3.Lerp(mp,x,.55f):mp);
    n.Add((ni+nj).normalized);w.Add(w[i]);for(int c=0;c<8;c++)uv[c]?.Add((uv[c][i]+uv[c][j])*.5f);if(tg!=null){var t=(tg[i]+tg[j])*.5f;t.w=tg[i].w;tg.Add(t);}
    for(int b=0;b<f;b++){dp[b].Add((dp[b][i]+dp[b][j])*.5f);dn[b].Add((dn[b][i]+dn[b][j])*.5f);}
    return z;
   }
   // Nur lange Kanten im Gesicht werden geteilt. Weil die Kante selbst entscheidet, entstehen keine Lücken.
   bool Lang(int i,int j)=>Drin(i)&&Drin(j)&&lage.MultiplyVector(p[i]-p[j]).sqrMagnitude>1.15e-6f;bool etwas=false;
   for(int s=0;s<tri.Length;s++){
    var t=tri[s];var neu=new List<int>(t.Count*2);
    for(int i=0;i<t.Count;i+=3){int a=t[i],b=t[i+1],c=t[i+2];bool ab=Lang(a,b),bc=Lang(b,c),ca=Lang(c,a);int z=(ab?1:0)+(bc?1:0)+(ca?1:0);
     void T(int x,int y,int w0){neu.Add(x);neu.Add(y);neu.Add(w0);}
     if(z==0){T(a,b,c);continue;}etwas=true;
     if(z==3){int d=Mitte(a,b),e=Mitte(b,c),g=Mitte(c,a);T(a,d,g);T(d,b,e);T(g,e,c);T(d,e,g);continue;}
     // So drehen, dass die geteilten Kanten vorn liegen.
     if(z==1){while(!ab){int h=a;a=b;b=c;c=h;bool k=ab;ab=bc;bc=ca;ca=k;}int d=Mitte(a,b);T(a,d,c);T(d,b,c);}
     else{while(ca){int h=a;a=b;b=c;c=h;bool k=ab;ab=bc;bc=ca;ca=k;}int d=Mitte(a,b),e=Mitte(b,c);T(d,b,e);T(a,d,e);T(a,e,c);}
    }
    tri[s]=neu;
   }
   if(!etwas)break;
  }
  var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.SetVertices(p);m.SetNormals(n);if(tg!=null)m.SetTangents(tg);for(int c=0;c<8;c++)if(uv[c]!=null)m.SetUVs(c,uv[c]);
  m.boneWeights=w.ToArray();m.bindposes=alt.bindposes;m.subMeshCount=tri.Length;for(int s=0;s<tri.Length;s++)m.SetTriangles(tri[s],s,false);
  for(int i=0;i<f;i++)m.AddBlendShapeFrame(alt.GetBlendShapeName(i),100,dp[i].ToArray(),dn[i].ToArray(),null);
  if(Ablauf.Test)Ablauf.Log("Altersform · "+alt.name+" · "+n0+" auf "+p.Count+" Punkte");
  return m;
 }
}
}
