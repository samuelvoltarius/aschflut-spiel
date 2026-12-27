using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Schultertuch als gelegter Stoff: In jede Richtung läuft es straff vom Hals über die höchsten Stellen und hängt dann.
// So überspannt es Achsel und Brust, statt wie eine zweite Haut am Kleid zu kleben. Entwurf und Prüfung: Pruefung/dorfblick.py.
internal sealed partial class Altfrau {
 const int TuchW=128,TuchR=34;
 // Die Puffschultern des Gastgewands werden auf eine natürliche Schulterlinie gedrückt.
 static Vector3 Flach(Vector3 q){
  float x=Abs(q.x);if(x<.10f)return q;
  float yc=(x<.14f?Lerp(1.56f,1.500f,(x-.10f)/.04f):x<.24f?Lerp(1.500f,1.462f,(x-.14f)/.10f):x<.30f?Lerp(1.462f,1.436f,(x-.24f)/.06f):Lerp(1.436f,1.392f,(x-.30f)/.08f))-.035f;
  float e=q.y-yc;if(e>0)q.y=yc+.035f*(1-Exp(-e/.035f));return q;
 }
 static float Tuchlaenge(float w){float c=Cos(w);return .245f+(c>0?.140f:.20f)*Pow(Abs(c),6);}
 // Liefert je Punkt des Kleids, ob er sicher unter dem Tuch liegt.
 bool[] Schultertuch(Vector3[] roh,Vector2[] marke,BoneWeight[] w,int[] tri,Matrix4x4[] bind){
  var dabei=new bool[roh.Length];for(int i=0;i<tri.Length;i+=3)if(RoundToInt(marke[tri[i]].x)==0&&w[tri[i]].boneIndex0<108)for(int j=0;j<3;j++)dabei[tri[i+j]]=true;
  var id=new List<int>();var k=new List<Vector3>();var pol=new List<Vector2>();var mitte=new Vector3(0,0,-.012f);
  for(int i=0;i<roh.Length;i++)if(dabei[i]&&roh[i].y>.95f){var q=Flach(roh[i]);id.Add(i);k.Add(q);var d=q-mitte;pol.Add(new Vector2(Sqrt(d.x*d.x+d.z*d.z),Atan2(d.x,d.z)));}
  int n=TuchW*TuchR;var v=new Vector3[n];var a=new List<Vector2>();var linie=new List<Vector2>();
  for(int j=0;j<TuchW;j++){
   float r=-PI+2*PI*j/TuchW;var hals=new Vector2(.074f+.006f*Cos(r),1.512f-.012f*Cos(r));a.Clear();linie.Clear();linie.Add(hals);
   for(int i=0;i<k.Count;i++){float dw=Abs(Repeat(pol[i].y-r+PI,2*PI)-PI);if(dw<.10f&&k[i].y<1.52f&&k[i].y>1&&pol[i].x>hals.x)a.Add(new Vector2(pol[i].x,k[i].y));}
   var ort=hals;float winkel=PI/2;
   for(int s=0;s<200;s++){int best=-1;float bw=-9;for(int i=0;i<a.Count;i++){var d=a[i]-ort;if(d.sqrMagnitude<1e-10f)continue;float t=Atan2(d.y,d.x);if(t<winkel+1e-5f&&t>bw){bw=t;best=i;}}if(best<0||bw<-PI/2+.03f)break;winkel=bw;ort=a[best];linie.Add(ort);}
   linie.Add(ort+Vector2.down*.6f);float lang=Tuchlaenge(r),weg=0;int stueck=0;
   for(int i=0;i<TuchR;i++){float s=lang*i/(TuchR-1);while(stueck<linie.Count-2&&weg+(linie[stueck+1]-linie[stueck]).magnitude<s){weg+=(linie[stueck+1]-linie[stueck]).magnitude;stueck++;}
    float l=(linie[stueck+1]-linie[stueck]).magnitude;var q=Vector2.Lerp(linie[stueck],linie[stueck+1],l>1e-6f?(s-weg)/l:0);v[i*TuchW+j]=mitte+new Vector3(q.x*Sin(r),q.y,q.x*Cos(r));}
  }
  int L(int i,int j)=>i*TuchW+((j+TuchW)%TuchW);
  for(int g=0;g<10;g++){var h=new Vector3[n];for(int i=0;i<TuchR;i++)for(int j=0;j<TuchW;j++){var s=v[L(i,j-1)]+v[L(i,j+1)];h[L(i,j)]=.5f*v[L(i,j)]+.5f*(i==0||i==TuchR-1?s/2:(s+v[L(i-1,j)]+v[L(i+1,j)])/4);}v=h;}
  var nn=new Vector3[n];for(int i=0;i<TuchR;i++)for(int j=0;j<TuchW;j++)nn[L(i,j)]=Vector3.Cross(v[L(Min(i+1,TuchR-1),j)]-v[L(Max(i-1,0),j)],v[L(i,j+1)]-v[L(i,j-1)]).normalized;
  for(int i=0;i<TuchR;i++)for(int j=0;j<TuchW;j++){float s=i/(TuchR-1f),r=-PI+2*PI*j/TuchW;
   float hub=.011f+.0055f*Sin(9*r+1.3f*Sin(3*r)+2.2f*s)*Clamp01(s*1.6f)+.003f*Sin(17*r-3*s+.8f)*s+.004f*Clamp01((s-.93f)/.05f);if(i==0)hub-=.006f;v[L(i,j)]+=nn[L(i,j)]*hub;if(i==0)v[L(i,j)]+=Vector3.down*.006f;}
  // Gelenke vom Kleid darunter, danach weich verteilt. Zugleich merkt sich jeder Kleidpunkt seinen nächsten Tuchring.
  int J=0;foreach(int i in id){var b=w[i];J=Max(J,Max(Max(b.boneIndex0,b.boneIndex1),Max(b.boneIndex2,b.boneIndex3))+1);}
  var m=new float[n*J];var ring=new int[k.Count];var nah=new float[k.Count];Array.Fill(nah,9);var bi=new int[12];var bd=new float[12];
  for(int p=0;p<n;p++){
   Array.Fill(bd,9);for(int i=0;i<k.Count;i++){float d=(k[i]-v[p]).sqrMagnitude;if(d<nah[i]){nah[i]=d;ring[i]=p/TuchW;}if(d>=bd[11])continue;int z=11;while(z>0&&bd[z-1]>d){bd[z]=bd[z-1];bi[z]=bi[z-1];z--;}bd[z]=d;bi[z]=i;}
   float su=0;for(int z=0;z<12;z++)su+=1/(bd[z]+1e-4f);
   for(int z=0;z<12;z++){float g=1/(bd[z]+1e-4f)/su;var b=w[id[bi[z]]];m[p*J+b.boneIndex0]+=g*b.weight0;m[p*J+b.boneIndex1]+=g*b.weight1;m[p*J+b.boneIndex2]+=g*b.weight2;m[p*J+b.boneIndex3]+=g*b.weight3;}
  }
  for(int g=0;g<18;g++){var h=new float[n*J];for(int i=0;i<TuchR;i++)for(int j=0;j<TuchW;j++){int o=L(i,j)*J,l=L(i,j-1)*J,r=L(i,j+1)*J,u=i>0?L(i-1,j)*J:o,d=i<TuchR-1?L(i+1,j)*J:o;for(int x=0;x<J;x++)h[o+x]=(m[l+x]+m[r+x]+m[u+x]+m[d+x])*.25f;}m=h;}
  var bg=new BoneWeight[n];for(int p=0;p<n;p++){
   Array.Fill(bd,0);Array.Fill(bi,0);for(int x=0;x<J;x++){float g=m[p*J+x];if(g<=bd[3])continue;int z=3;while(z>0&&bd[z-1]<g){bd[z]=bd[z-1];bi[z]=bi[z-1];z--;}bd[z]=g;bi[z]=x;}
   float s=bd[0]+bd[1]+bd[2]+bd[3];bg[p]=new BoneWeight{boneIndex0=bi[0],boneIndex1=bi[1],boneIndex2=bi[2],boneIndex3=bi[3],weight0=bd[0]/s,weight1=bd[1]/s,weight2=bd[2]/s,weight3=bd[3]/s};}
  var t3=new int[(TuchR-1)*TuchW*6];int c=0;for(int i=0;i<TuchR-1;i++)for(int j=0;j<TuchW;j++){int p=L(i,j),q=L(i,j+1),x=L(i+1,j),y=L(i+1,j+1);t3[c++]=p;t3[c++]=x;t3[c++]=q;t3[c++]=q;t3[c++]=x;t3[c++]=y;}
  var netz=new Mesh{name="Alte · Schultertuch",vertices=v};Faden(v,out var f1,out var f2);netz.uv=new Vector2[n];netz.uv2=f1;netz.uv3=f2;netz.boneWeights=bg;netz.bindposes=bind;netz.triangles=t3;netz.RecalculateNormals();netz.RecalculateBounds();
  var rr=Tuch(netz,0x5C352C,hof.mantel);wind.Dazu(rr,Matrix4x4.identity,q=>Abs(q.x)<.24f?.7f*Clamp01((1.32f-q.y)/.17f):0,.018f,5);
  var zu=new bool[roh.Length];int weg2=0;for(int i=0;i<k.Count;i++)if(ring[i]>=4&&ring[i]<=TuchR-5&&nah[i]<.0121f){zu[id[i]]=true;weg2++;}
  if(Ablauf.Test)Ablauf.Log("Tuch · Schultertuch gelegt · "+n+" Punkte, darunter "+weg2+" Kleidpunkte verdeckt");return zu;
 }
}
}
