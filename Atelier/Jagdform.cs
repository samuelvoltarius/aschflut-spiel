using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Forge dimensions in millimetres. Each moving assembly is cast as one
// mesh with a single material, even for the wire, bezels and cut stones.
internal sealed partial class Jagdform {
 readonly List<V> punkte;
 readonly List<int> dreiecke;
 readonly List<Color32> farben;
 readonly List<Vector4> schliff;
 readonly int familie,rang,figur;
 readonly bool lang;
 internal bool arbeit;
 const int Leder=0,Eisen=1,Platte=2,Email=3,Rand=4,Gold=5,Spalt=6,Stein=7,Licht=8;
 static readonly int[,] farbe={
    {0x25191f,0x252631,0x404550,0x802a1e,0xb45c28,0xffb75c,0xff4610,0xf33b11,0xff9a41},
    {0x171c32,0x24314a,0x25445b,0x23575d,0xaa8956,0xcab992,0x397d83,0x187883,0x63b5b4},
    {0x33231e,0x482d20,0x6a3e26,0x2a4639,0x916538,0xb7935b,0x8e532e,0x367b61,0xb5b771}
 };
 static readonly Vector2[] oberflaeche={
    new Vector2(.08f,0),new Vector2(.64f,0),new Vector2(.78f,0),
    new Vector2(.37f,0),new Vector2(.86f,0),new Vector2(.97f,0),
    new Vector2(.56f,1.52f),new Vector2(.94f,.74f),new Vector2(.9f,2.1f)
 };
 readonly Color32[] palette=new Color32[9];
 internal Jagdform(int serie,int stufe,int person,int frisur=-1,int geschaetzt=2048){
    punkte=new List<V>(geschaetzt);dreiecke=new List<int>(geschaetzt*6);
    farben=new List<Color32>(geschaetzt);schliff=new List<Vector4>(geschaetzt);
    familie=serie;rang=stufe;figur=person;
    lang=(frisur<0?person:frisur)!=1;
    for(int i=0;i<palette.Length;i++)palette[i]=Daten.Farbe(farbe[serie,i]);
 }
 internal Mesh Giessen(string name,bool links){
    // Both sides use one template. Mirror the vertices and triangle winding,
    // never the Transform, to keep shadow and ray normals consistent.
    var positionen=new V[punkte.Count];
    for(int j=0;j<punkte.Count;j++){
       V p=punkte[j]*.001f;if(links)p.x=-p.x;
       positionen[j]=p;
    }
    var m=new Mesh{name=name};
    if(punkte.Count>65534)m.indexFormat=IndexFormat.UInt32;
    m.SetVertices(positionen);m.SetColors(farben);m.SetUVs(0,schliff);m.SetUVs(1,positionen);
    if(links){
       var ix=dreiecke.ToArray();
       for(int j=0;j<ix.Length;j+=3){
          int b=ix[j+1];ix[j+1]=ix[j+2];ix[j+2]=b;
       }
       m.SetTriangles(ix,0,true);
    }else m.SetTriangles(dreiecke,0,true);
    m.RecalculateNormals();
    return m;
 }
 static V P(float x,float y,float z)=>new V(x,y,z);
 static V B(V a,V b,V c,float u)=>a*((1-u)*(1-u))+b*(2*u*(1-u))+c*(u*u);
 static float W(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 static V Normal(V n)=>n.sqrMagnitude<.0000001f?V.forward:n.normalized;
 int Punkt(V p,int stoff,float u=0,float v=-1){
    int i=punkte.Count;punkte.Add(p);farben.Add(palette[stoff]);
    var m=oberflaeche[stoff];if(familie!=0){if(stoff<=Email)m.x=stoff==Email?.106f:stoff==Leder?.085f:.062f;else if(stoff==Rand||stoff==Gold)m.x=.61f;else m.y*=.18f;}schliff.Add(new Vector4(m.x,m.y,u,v));return i;
 }
 void Dreieck(int a,int b,int c){
    // At a folded pole two adjacent rims can have the same end point.
    if(V.Cross(punkte[b]-punkte[a],punkte[c]-punkte[a]).sqrMagnitude<1e-7f)return;
    dreiecke.Add(a);dreiecke.Add(b);dreiecke.Add(c);
 }
 void Viereck(int a,int b,int c,int d){Dreieck(a,b,c);Dreieck(c,d,a);}
 void Feld(int stoff,int quer,int lang,Func<float,float,V> ort,bool ring=false,int gravur=0){
    int start=punkte.Count,n=ring?quer:quer+1;
    for(int j=0;j<=lang;j++)for(int i=0;i<n;i++){
       float u=i/(float)quer,v=j/(float)lang;
       Punkt(ort(u,v),stoff,gravur*u,gravur==0?-1:v);
    }
    for(int j=0;j<lang;j++)for(int i=0;i<quer;i++){
       int a=start+j*n+i,b=ring&&i+1==quer?a+1-quer:a+1;
       Viereck(a,b,b+n,a+n);
    }
 }
 // Parallel transport keeps a wire continuous even on a steep bend.
 void Draht(int stoff,Func<float,V> weg,float r,float ende=-1,int schritte=12,int seiten=6){
    if(ende<0)ende=r;
    V x=V.zero,y=V.zero,mitte=V.zero;
    Feld(stoff,seiten,schritte,(a,t)=>{
       if(a==0){
          mitte=weg(t);
          V z=Normal(weg(Min(1,t+.002f))-weg(Max(0,t-.002f)));
          if(t==0||Abs(V.Dot(x,z))>.989f)x=Abs(z.y)>.94f?V.right:V.up;
          x=Normal(V.ProjectOnPlane(x,z));y=V.Cross(z,x);
       }
       float phi=a*2*PI;
       return mitte+(x*Cos(phi)+y*Sin(phi))*Lerp(r,ende,t);
    },true);
 }
 void Bogen(int stoff,V a,V b,V c,float r,float spitze=-1,int n=9){
    Draht(stoff,t=>B(a,b,c,t),r,spitze,n);
 }
 void Niete(V p,float r,int stoff=Gold){
    Feld(stoff,7,4,(a,b)=>{
       float u=a*2*PI,v=(b-.5f)*3.028f;
       return p+P(Sin(u)*Cos(v),Sin(v),Cos(u)*Cos(v))*r;
    },true);
 }
 // Cabochon mount with two steps, a shadow gap, facets cut to separate
 // planes and an octagonal table. The height is measured along the plate.
 void Juwel(V p,V n,V hoch,float breite,float laenge){
    n=Normal(n);V y=Normal(V.ProjectOnPlane(hoch,n)),x=V.Cross(y,n);
    V Ort(float t,float b,float tiefe){
       float a=2*PI*t;
       return p+(x*(Sin(a)*breite)+y*(Cos(a)*laenge))*b+n*tiefe*breite;
    }
    Feld(Eisen,12,1,(u,v)=>Ort(u,Lerp(1.3f,1.24f,v),Lerp(-.59f,.14f,v)),true);
    Feld(Rand,12,1,(u,v)=>Ort(u,Lerp(1.24f,1.00f,v),Lerp(.14f,.22f,v)),true);
    Draht(Gold,t=>Ort(t,1.12f,.195f),breite*.076f,-1,16,5);
    for(int j=0;j<8;j++){
       float a=j*.125f,b=a+.125f;
       V e=Ort(a,1,.18f),f=Ort(b,1,.18f),g=Ort(b+.047f,.55f,.80f),h=Ort(a+.047f,.55f,.80f);
       Dreieck(Punkt(e,Stein),Punkt(f,Stein),Punkt(g,j%3==0?Licht:Stein));
       Dreieck(Punkt(e,Stein),Punkt(g,Stein),Punkt(h,j%3==0?Stein:Licht));
       Dreieck(Punkt(h,Stein),Punkt(g,Stein),Punkt(p+n*(.86f*breite),Licht));
    }
    for(int j=0;j<4;j++)Niete(Ort((j+.5f)*.25f,1,.31f),breite*.119f);
 }
 // A forged scale, quill or leaf has a curved body, a distinct keel, a
 // return below its rim and a second slender piece of metal as inlay.
 void Blatt(V a,V b,V c,V n,float breite,float tiefe,int stoff,int ader,
            int typ=0,bool rand=true){
    n=Normal(n);
    V Ort(float u,float t){
       V quer=Normal(V.Cross(n,V.Lerp(b-a,c-b,t)));
       float bogen=Sin(t*PI);
       float mass=typ==0?(.57f+.43f*W(0,.27f,t))*(1-.98f*Pow(t,2.75f)):
                  typ==1?.035f+.59f*(1-t)+.54f*bogen:.035f+.29f*(1-t)+.79f*bogen;
       float r=Abs(u);
       float ruecken=(1f-.76f*r-.24f*r*r)*tiefe*(.23f+.77f*bogen);
       return B(a,b,c,t)+quer*(u*breite*mass)+n*ruecken;
    }
    int schritte=typ==0?7:10;
    Feld(stoff,6,schritte,(u,t)=>Ort(2*u-1,t));
    Feld(Eisen,2,schritte,(u,t)=>Ort(1-2*u,t)-n*1.35f);
    for(int s=-1;s<=1;s+=2){
       int seite=s;
       Feld(Rand,1,schritte,(u,t)=>Ort(seite,t)-n*1.35f*u);
       if(rand)Draht(s<0?Rand:Gold,t=>Ort(seite,t),Clamp(breite*.074f,.67f,1.78f),.31f,schritte,4);
    }
    Feld(Rand,6,1,(u,t)=>Ort(u*2-1,0)-n*1.35f*t);
    if(ader>=0)Draht(ader,t=>Ort(0,t),Clamp(breite*.11f,1.05f,2.5f),.46f,schritte,5);
 }
 // Branches are grown along the same curve as the parent tine. Two
 // chased ribs taper out before the horn becomes a polished gold tip.
 void Zinke(V a,V b,V c,float r,int stoff=Eisen){
    V Ort(float t)=>B(a,b,c,t);
    Draht(stoff,t=>Ort(t*.80f),r,r*.33f,9,9);
    Draht(Gold,t=>Ort(.80f+.2f*t),r*.34f,.24f,4);
    Draht(Rand,t=>Ort(t)+V.forward*(r*(1-.86f*t)*.95f),r*.14f,.18f,9,4);
    Draht(Rand,t=>Ort(t)-V.forward*(r*(1-.86f*t)*.95f),r*.14f,.18f,9,4);
 }
 void Krone(V a,V x,V y,float k){
    V Ort(float u,float v)=>a+(x*u+y*v)*k;
    V mitte=Ort(61,14),ende=Ort(74,114);
    Zinke(a,mitte,ende,14*k);
    Zinke(B(a,mitte,ende,.38f),Ort(19,46),Ort(26,79),9.2f*k);
    Zinke(B(a,mitte,ende,.57f),Ort(94,57),Ort(109,79),8.36f*k);
    Zinke(B(a,mitte,ende,.72f),Ort(42,91),Ort(48,121),5*k);
    Niete(B(a,mitte,ende,.56f),8*k,Rand);
 }
}
}
