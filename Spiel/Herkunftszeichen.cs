using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace Aschflut {
// Rückenzeichen der Herkunft (0 Aschenvolk, 1 Gezeitenvolk, 2 Glockenhirten), als Schmiedestück gebaut:
// matter Grund, erhabene helle Fasenkante, fein geritzte Mitte, Befestigung und rückseitiger Ledereinlass.
// Ein Mesh mit 4 Materialplätzen, ein Renderer. Lokaler Mittelpunkt 0, +Z Vorderseite, Oberkante +Y, Maße in Metern.
// Plätze: 0 Grund (matt), 1 helle Kanten und Gravur, 2 Stoff/Leder/Tau, 3 Befestigung (Nieten, Ösen).
public sealed class Herkunftszeichen:IDisposable {
 public const int Arten=3,Materialplaetze=4,MaxDreiecke=1550;
 public const float Breite=.115f,Hoehe=.088f,Reliefhoehe=.012f;
 const int N=36,Halb=18,MinDreiecke=600;
 const float Bm=115f,Hm=88f,BR=Bm/N,C=1.4f;
 const float ZH=-6f,ZP=-4f,ZF=1.5f,ZR=6f,ZC=ZR-C,ZB=ZF+2.5f;

 public static int Lebend{get;private set;}
 public int Code{get;private set;}
 public int Dreiecke{get;private set;}
 public Transform Wurzel{get{return wurzel==null?null:wurzel.transform;}}
 public Mesh Netz{get{return netz;}}
 public Renderer Zeichner{get{return rend;}}
 // Sichtbar schaltet nur den Renderer; forceRenderingOff anderer Systeme wird weder gesetzt noch gelöscht.
 public bool Sichtbar{get{return rend!=null&&rend.enabled;}set{if(rend!=null)rend.enabled=value;}}
 public bool Gezeichnet{get{return rend!=null&&rend.enabled&&!rend.forceRenderingOff&&wurzel.activeInHierarchy;}}

 GameObject wurzel;Mesh netz;MeshRenderer rend;bool entsorgt;

 public Herkunftszeichen(Transform eltern,int herkunft,Material metall,Material stoff){
   if(eltern==null)throw new ArgumentNullException("eltern");
   Gueltig(herkunft);
   if(metall==null)throw new ArgumentNullException("metall");
   if(stoff==null)throw new ArgumentNullException("stoff");
   Code=herkunft;
   netz=NeuesNetz(herkunft);Dreiecke=ZaehleIndizes(netz)/3;
   wurzel=new GameObject("Herkunftszeichen · "+Herkunft.Namen[herkunft]);wurzel.layer=eltern.gameObject.layer;
   var t=wurzel.transform;t.SetParent(eltern,false);t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;
   wurzel.AddComponent<MeshFilter>().sharedMesh=netz;
   rend=wurzel.AddComponent<MeshRenderer>();rend.sharedMaterials=new[]{metall,metall,stoff,metall};
   Lebend++;
 }
 public void Ebene(int ebene){if(wurzel!=null)wurzel.layer=ebene;}
 // Tauscht einen Materialplatz (z. B. mattes Grundmaterial auf Platz 0); es wird nie eine Kopie angelegt.
 public void SetzeMaterial(int platz,Material m){
   if(platz<0||platz>=Materialplaetze)throw new ArgumentOutOfRangeException("platz",platz,"Platz 0..3 erwartet");
   if(m==null)throw new ArgumentNullException("m");
   if(rend==null)throw new ObjectDisposedException("Herkunftszeichen");
   var a=rend.sharedMaterials;a[platz]=m;rend.sharedMaterials=a;
 }
 public void Dispose(){
   if(entsorgt)return;
   entsorgt=true;
   Weg(wurzel);Weg(netz);wurzel=null;netz=null;rend=null;Lebend--;
 }
 static void Weg(UnityEngine.Object o){
   if(o==null)return;
   if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);
 }
 static void Gueltig(int h){
   if(h<0||h>=Arten)throw new ArgumentOutOfRangeException("herkunft",h,"Herkunftscode 0..2 erwartet");
 }
 static int ZaehleIndizes(Mesh m){int n=0;for(int s=0;s<m.subMeshCount;s++)n+=m.GetTriangles(s).Length;return n;}

 // Eigenes Mesh für Menü, Kalender oder Ortszeichen; der Aufrufer zerstört es selbst.
 public static Mesh NeuesNetz(int herkunft){
   Gueltig(herkunft);
   return Erzeuge(Bauen(herkunft),herkunft);
 }
 static Mesh Erzeuge(Bau b,int h){
   int n=b.v.Count;var v=new Vector3[n];var uv=new Vector2[n];
   for(int i=0;i<n;i++){var p=b.v[i];v[i]=p*.001f;uv[i]=new Vector2(p.x/Bm+.5f,p.y/Hm+.5f);}
   var m=new Mesh();m.name="Herkunftszeichen "+Herkunft.Namen[h];
   m.vertices=v;m.normals=b.n.ToArray();m.uv=uv;m.subMeshCount=Materialplaetze;
   for(int s=0;s<Materialplaetze;s++)m.SetTriangles(b.t[s].ToArray(),s);
   m.RecalculateBounds();return m;
 }

 // ---- Geometrie (alle Maße in Millimetern) ----
 sealed class Bau{
   public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
   public readonly List<int>[] t={new List<int>(),new List<int>(),new List<int>(),new List<int>()};
   public float[] o,u;public int start;
   public int Dreiecke{get{int s=0;for(int i=0;i<t.Length;i++)s+=t[i].Count/3;return s;}}
   // Windung wird zur angegebenen Außenrichtung ausgerichtet; Flächen ohne Fläche werden nicht gezählt.
   public void Tri(int s,Vector3 a,Vector3 b,Vector3 c,Vector3 aussen){
     Vector3 q=Vector3.Cross(b-a,c-a);float m=q.magnitude;
     if(m<1e-4f)return;
     if(Vector3.Dot(q,aussen)<0){Vector3 x=b;b=c;c=x;q=-q;}
     q/=m;int i=v.Count;
     v.Add(a);v.Add(b);v.Add(c);n.Add(q);n.Add(q);n.Add(q);
     t[s].Add(i);t[s].Add(i+1);t[s].Add(i+2);
   }
   public void Quad(int s,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 aussen){Tri(s,a,b,c,aussen);Tri(s,a,c,d,aussen);}
 }
 static float X(int i){return Bm*(i/(float)N-.5f);}
 static Vector3 P(float x,float y,float z){return new Vector3(x,y,z);}
 static Vector3 P(Vector2 p,float z){return new Vector3(p.x,p.y,z);}

 // Oberkante o[i] und Unterkante u[i] je Spalte; die Form ist die Silhouette des Zeichens.
 static void Umriss(int h,float[] o,float[] u){
   for(int i=0;i<=N;i++){
     int k=i-Halb;float q=Mathf.Abs(k)/(float)Halb;
     if(h==0){
       // Aschenvolk: Flammenzacken über spitz zulaufendem Salzgrat
       float zack=1f-Mathf.Abs((i%4)-2)/2f,env=.45f+.55f*(1f-q*q);
       o[i]=20f+24f*env*zack;u[i]=-44f+26f*q;
     }else if(h==1){
       // Gezeitenvolk: gerippte Muschel über Wellenunterkante
       float r=Mathf.Sqrt(Mathf.Max(0f,1f-q*q)),s=1f-Mathf.Abs(Mathf.Cos(Mathf.PI*k/4f));
       o[i]=6f+38f*r*(1f-.08f*s);u[i]=-38f+6f*Mathf.Cos(2f*Mathf.PI*k/8f);
     }else{
       // Glockenhirten: Glocke mit Bügel, weit ausgestellte Lippe
       float g=Mathf.Pow(Mathf.Max(0f,Mathf.Cos(q*Mathf.PI/2f)),1.3f),w=1f-q*q;
       int d=Mathf.Abs(k);
       o[i]=-30f+66f*g+(d<=1?8f:d==2?4f:0f);u[i]=-44f+8f*w*w;
     }
   }
 }
 static Bau Bauen(int h){
   var o=new float[N+1];var u=new float[N+1];Umriss(h,o,u);
   var b=new Bau();b.o=o;b.u=u;
   Platte(b,o,u);Einlass(b,o,u);b.start=b.v.Count;Motiv(b,h,o,u);
   return b;
 }
 // Grundplatte mit Außenwand, Fase, erhabenem Rand und vertieftem Feld.
 static void Platte(Bau b,float[] o,float[] u){
   for(int i=0;i<N;i++){
     float x0=X(i),x1=X(i+1);
     b.Quad(0,P(x0,o[i],ZP),P(x1,o[i+1],ZP),P(x1,o[i+1],ZC),P(x0,o[i],ZC),Vector3.up);
     b.Quad(0,P(x0,u[i],ZP),P(x1,u[i+1],ZP),P(x1,u[i+1],ZC),P(x0,u[i],ZC),Vector3.down);
     b.Quad(0,P(x0,u[i],ZP),P(x1,u[i+1],ZP),P(x1,o[i+1],ZP),P(x0,o[i],ZP),Vector3.back);
     b.Quad(1,P(x0,o[i],ZC),P(x1,o[i+1],ZC),P(x1,o[i+1]-C,ZR),P(x0,o[i]-C,ZR),new Vector3(0,1,1));
     b.Quad(1,P(x0,u[i],ZC),P(x1,u[i+1],ZC),P(x1,u[i+1]+C,ZR),P(x0,u[i]+C,ZR),new Vector3(0,-1,1));
     b.Quad(1,P(x0,o[i]-C,ZR),P(x1,o[i+1]-C,ZR),P(x1,o[i+1]-BR,ZR),P(x0,o[i]-BR,ZR),Vector3.forward);
     b.Quad(1,P(x0,u[i]+C,ZR),P(x1,u[i+1]+C,ZR),P(x1,u[i+1]+BR,ZR),P(x0,u[i]+BR,ZR),Vector3.forward);
     if(i==0||i==N-1){
       b.Quad(1,P(x0,u[i]+BR,ZR),P(x1,u[i+1]+BR,ZR),P(x1,o[i+1]-BR,ZR),P(x0,o[i]-BR,ZR),Vector3.forward);
     }else{
       b.Quad(0,P(x0,o[i]-BR,ZF),P(x1,o[i+1]-BR,ZF),P(x1,o[i+1]-BR,ZR),P(x0,o[i]-BR,ZR),Vector3.down);
       b.Quad(0,P(x0,u[i]+BR,ZF),P(x1,u[i+1]+BR,ZF),P(x1,u[i+1]+BR,ZR),P(x0,u[i]+BR,ZR),Vector3.up);
       b.Quad(0,P(x0,u[i]+BR,ZF),P(x1,u[i+1]+BR,ZF),P(x1,o[i+1]-BR,ZF),P(x0,o[i]-BR,ZF),Vector3.forward);
     }
   }
   float xl=X(0),xr=X(N);
   b.Quad(0,P(xl,u[0],ZP),P(xl,o[0],ZP),P(xl,o[0],ZC),P(xl,u[0],ZC),Vector3.left);
   b.Quad(1,P(xl,u[0],ZC),P(xl,o[0],ZC),P(xl,o[0]-C,ZR),P(xl,u[0]+C,ZR),Vector3.left);
   b.Quad(0,P(xr,u[N],ZP),P(xr,o[N],ZP),P(xr,o[N],ZC),P(xr,u[N],ZC),Vector3.right);
   b.Quad(1,P(xr,u[N],ZC),P(xr,o[N],ZC),P(xr,o[N]-C,ZR),P(xr,u[N]+C,ZR),Vector3.right);
   float x1w=X(1),x2w=X(N-1);
   b.Quad(0,P(x1w,u[1]+BR,ZF),P(x1w,o[1]-BR,ZF),P(x1w,o[1]-BR,ZR),P(x1w,u[1]+BR,ZR),Vector3.right);
   b.Quad(0,P(x2w,u[N-1]+BR,ZF),P(x2w,o[N-1]-BR,ZF),P(x2w,o[N-1]-BR,ZR),P(x2w,u[N-1]+BR,ZR),Vector3.left);
 }
 // Rückseitiger Ledereinlass: kleiner als die Platte, liegt 2 mm hinter ihr.
 static void Einlass(Bau b,float[] o,float[] u){
   for(int i=4;i<32;i+=2){
     float x0=X(i),x1=X(i+2),a0=o[i]-6f,a1=o[i+2]-6f,c0=u[i]+6f,c1=u[i+2]+6f;
     b.Quad(2,P(x0,c0,ZH),P(x1,c1,ZH),P(x1,a1,ZH),P(x0,a0,ZH),Vector3.back);
     b.Quad(2,P(x0,a0,ZH),P(x1,a1,ZH),P(x1,a1,ZP),P(x0,a0,ZP),Vector3.up);
     b.Quad(2,P(x0,c0,ZH),P(x1,c1,ZH),P(x1,c1,ZP),P(x0,c0,ZP),Vector3.down);
   }
   float xa=X(4),xb=X(32);
   b.Quad(2,P(xa,u[4]+6f,ZH),P(xa,o[4]-6f,ZH),P(xa,o[4]-6f,ZP),P(xa,u[4]+6f,ZP),Vector3.left);
   b.Quad(2,P(xb,u[32]+6f,ZH),P(xb,o[32]-6f,ZH),P(xb,o[32]-6f,ZP),P(xb,u[32]+6f,ZP),Vector3.right);
 }
 // Erhabenes Teil aus Spalten zwischen Unterkante ub(x) und Oberkante ot(x).
 static void Saeule(Bau b,int s,float xa,float xb,int n,Func<float,float> ot,Func<float,float> ub,float z0,float z1){
   for(int i=0;i<n;i++){
     float x0=xa+(xb-xa)*i/n,x1=xa+(xb-xa)*(i+1)/n,o0=ot(x0),o1=ot(x1),u0=ub(x0),u1=ub(x1);
     b.Quad(s,P(x0,u0,z1),P(x1,u1,z1),P(x1,o1,z1),P(x0,o0,z1),Vector3.forward);
     b.Quad(s,P(x0,o0,z0),P(x1,o1,z0),P(x1,o1,z1),P(x0,o0,z1),Vector3.up);
     b.Quad(s,P(x0,u0,z0),P(x1,u1,z0),P(x1,u1,z1),P(x0,u0,z1),Vector3.down);
   }
   b.Quad(s,P(xa,ub(xa),z0),P(xa,ot(xa),z0),P(xa,ot(xa),z1),P(xa,ub(xa),z1),Vector3.left);
   b.Quad(s,P(xb,ub(xb),z0),P(xb,ot(xb),z0),P(xb,ot(xb),z1),P(xb,ub(xb),z1),Vector3.right);
 }
 // Gravurlinie als feines Firstband (V-Profil) entlang eines Linienzugs.
 static void Ritz(Bau b,Vector2[] p,float breite,float z,float hoch){
   int m=p.Length;if(m<2)return;
   var nn=new Vector2[m];
   for(int k=0;k<m;k++){
     Vector2 d0=k>0?(p[k]-p[k-1]).normalized:(p[1]-p[0]).normalized;
     Vector2 d1=k<m-1?(p[k+1]-p[k]).normalized:d0;
     Vector2 s=d0+d1;Vector2 d=s.sqrMagnitude<1e-6f?d1:s.normalized;
     Vector2 nr=new Vector2(-d.y,d.x),ns=new Vector2(-d1.y,d1.x);
     nn[k]=nr*(breite*.5f/Mathf.Max(.6f,Vector2.Dot(nr,ns)));
   }
   for(int k=0;k<m-1;k++){
     Vector3 l0=P(p[k]+nn[k],z),l1=P(p[k+1]+nn[k+1],z),r0=P(p[k]-nn[k],z),r1=P(p[k+1]-nn[k+1],z);
     Vector3 f0=P(p[k],z+hoch),f1=P(p[k+1],z+hoch);
     b.Quad(1,l0,l1,f1,f0,Vector3.forward);
     b.Quad(1,f0,f1,r1,r0,Vector3.forward);
   }
 }
 // Flacher Streifen (Lederriemen, Tau) mit Seitenwänden, liegt auf dem Feld.
 static void Strang(Bau b,int s,Vector2[] p,float hb,float z0,float z1){
   for(int k=0;k<p.Length-1;k++){
     Vector2 d=(p[k+1]-p[k]).normalized,q=new Vector2(-d.y,d.x)*hb;
     Vector2 l0=p[k]+q,l1=p[k+1]+q,r0=p[k]-q,r1=p[k+1]-q;
     b.Quad(s,P(l0,z1),P(l1,z1),P(r1,z1),P(r0,z1),Vector3.forward);
     b.Quad(s,P(l0,z0),P(l1,z0),P(l1,z1),P(l0,z1),new Vector3(q.x,q.y,0));
     b.Quad(s,P(r0,z0),P(r1,z0),P(r1,z1),P(r0,z1),new Vector3(-q.x,-q.y,0));
     if(k==0)b.Quad(s,P(l0,z0),P(r0,z0),P(r0,z1),P(l0,z1),new Vector3(-d.x,-d.y,0));
     if(k==p.Length-2)b.Quad(s,P(l1,z0),P(r1,z0),P(r1,z1),P(l1,z1),new Vector3(d.x,d.y,0));
   }
 }
 // Sechskant-Nietkopf mit abgeflachter Kuppe.
 static void Niete(Bau b,float x,float y,float z0,float r0,float r1,float hoch){
   for(int k=0;k<6;k++){
     float a0=k*Mathf.PI/3f,a1=(k+1)*Mathf.PI/3f,am=(a0+a1)*.5f;
     Vector3 p0=P(x+r0*Mathf.Cos(a0),y+r0*Mathf.Sin(a0),z0),p1=P(x+r0*Mathf.Cos(a1),y+r0*Mathf.Sin(a1),z0);
     Vector3 q0=P(x+r1*Mathf.Cos(a0),y+r1*Mathf.Sin(a0),z0+hoch),q1=P(x+r1*Mathf.Cos(a1),y+r1*Mathf.Sin(a1),z0+hoch);
     b.Quad(3,p0,p1,q1,q0,new Vector3(Mathf.Cos(am),Mathf.Sin(am),.5f));
     b.Tri(3,q0,q1,P(x,y,z0+hoch),Vector3.forward);
   }
 }
 // Achteckige Öse mit Bohrung.
 static void Oese(Bau b,float x,float y,float z0,float ra,float ri,float hoch){
   for(int k=0;k<8;k++){
     float a0=k*Mathf.PI/4f,a1=(k+1)*Mathf.PI/4f,am=(a0+a1)*.5f;
     Vector2 c0=new Vector2(Mathf.Cos(a0),Mathf.Sin(a0)),c1=new Vector2(Mathf.Cos(a1),Mathf.Sin(a1));
     Vector2 m=new Vector2(x,y);
     Vector2 oa0=m+c0*ra,oa1=m+c1*ra,ia0=m+c0*ri,ia1=m+c1*ri;
     Vector3 rad=new Vector3(Mathf.Cos(am),Mathf.Sin(am),0);
     b.Quad(3,P(ia0,z0+hoch),P(ia1,z0+hoch),P(oa1,z0+hoch),P(oa0,z0+hoch),Vector3.forward);
     b.Quad(3,P(oa0,z0),P(oa1,z0),P(oa1,z0+hoch),P(oa0,z0+hoch),rad);
     b.Quad(3,P(ia0,z0),P(ia1,z0),P(ia1,z0+hoch),P(ia0,z0+hoch),-rad);
   }
 }
 static Vector2[] Kontur(float[] y,int a,int e,float dy){
   var p=new Vector2[e-a+1];
   for(int i=a;i<=e;i++)p[i-a]=new Vector2(X(i),y[i]+dy);
   return p;
 }
 static Vector2[] Bogen(float cx,float cy,float r,float g0,float g1,int n){
   var p=new Vector2[n];
   for(int k=0;k<n;k++){float a=(g0+(g1-g0)*k/(n-1))*Mathf.Deg2Rad;p[k]=new Vector2(cx+r*Mathf.Cos(a),cy+r*Mathf.Sin(a));}
   return p;
 }
 static void Motiv(Bau b,int h,float[] o,float[] u){
   if(h==0){
     // Flammenzunge als Relief, Gratlinien, vier Sechskantnieten durch den Einlass
     Saeule(b,1,-11f,11f,11,x=>-8f+30f*Mathf.Pow(Mathf.Max(0f,1f-Mathf.Abs(x)/11f),1.3f),x=>-8f-14f*Mathf.Sqrt(Mathf.Max(0f,1f-x*x/121f)),ZF,ZB);
     Ritz(b,new[]{new Vector2(0,-16),new Vector2(1.2f,-3),new Vector2(0,14)},1.4f,ZB,.5f);
     Ritz(b,Kontur(o,3,33,-7.2f),1.4f,ZF,.5f);
     Ritz(b,new[]{new Vector2(X(3),u[3]+7.2f),new Vector2(0,u[Halb]+7.2f),new Vector2(X(33),u[33]+7.2f)},1.4f,ZF,.5f);
     for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)Niete(b,sx*46f,sy*8f,ZF,1.8f,1.1f,1.8f);
   }else if(h==1){
     // liegende Mondsichel, Sonnenstrahlen, Flutlinie, zwei Messingösen mit Tau
     Saeule(b,1,-22f,22f,16,x=>6f-10f*(1f-x*x/484f),x=>6f-24f*(1f-x*x/484f),ZF,ZB);
     for(int g=-60;g<=60;g+=20){
       Vector2 dir=new Vector2(Mathf.Sin(g*Mathf.Deg2Rad),Mathf.Cos(g*Mathf.Deg2Rad)),m=new Vector2(0,6);
       Ritz(b,new[]{m+dir*12f,m+dir*26f},1.4f,ZF,.5f);
     }
     var welle=new Vector2[21];
     for(int k=0;k<21;k++){float x=-40f+4f*k;welle[k]=new Vector2(x,-23.5f+2.2f*Mathf.Sin(2f*Mathf.PI*x/16f));}
     Ritz(b,welle,1.4f,ZF,.5f);
     Ritz(b,Kontur(o,3,33,-7.2f),1.4f,ZF,.5f);
     for(int sx=-1;sx<=1;sx+=2){
       Oese(b,sx*46f,4f,ZF,3.4f,1.7f,1.8f);
       Strang(b,2,new[]{new Vector2(sx*47.5f,15f),new Vector2(sx*46f,4f),new Vector2(sx*44.5f,-7f)},1.1f,ZF,ZF+3.4f);
     }
   }else{
     // Klöppel unter Schallbögen, Lippenlinie, zwei Lederriemen mit Nieten
     Saeule(b,1,-1.6f,1.6f,2,x=>-2f,x=>-15f,ZF,ZB);
     Saeule(b,1,-8f,8f,8,x=>-14f-2f*x*x/64f,x=>-27f+11f*x*x/64f,ZF,ZB);
     for(int r=0;r<3;r++){
       float rad=12f+8f*r;
       Ritz(b,Bogen(0,-6f,rad,20f,70f,6),1.4f,ZF,.5f);
       Ritz(b,Bogen(0,-6f,rad,110f,160f,6),1.4f,ZF,.5f);
     }
     Ritz(b,Kontur(u,3,33,5.2f),1.4f,ZF,.5f);
     for(int sx=-1;sx<=1;sx+=2){
       Strang(b,2,new[]{new Vector2(sx*41f,-33f),new Vector2(sx*41f,-19f)},2f,ZF,ZF+1.4f);
       Niete(b,sx*41f,-30f,ZF+1.4f,1.8f,1.1f,1.5f);
       Niete(b,sx*41f,-22f,ZF+1.4f,1.8f,1.1f,1.5f);
     }
   }
 }

 // ---- Prüfung ----
 static void Soll(bool ok,string was){if(!ok)throw new InvalidOperationException("Herkunftszeichen: "+was);}
 static bool Wirft<T>(Action a)where T:Exception{
   try{a();}catch(T){return true;}
   return false;
 }
 static void Spanne(float[] o,float[] u,float x,out float ob,out float un){
   float f=(x/Bm+.5f)*N;int i=Mathf.Clamp(Mathf.FloorToInt(f),0,N-1);float t=f-i;
   ob=Mathf.Lerp(o[i],o[i+1],t);un=Mathf.Lerp(u[i],u[i+1],t);
 }
 static int ZaehleNetze(){
   int n=0;
   foreach(var m in Resources.FindObjectsOfTypeAll<Mesh>())if(m!=null&&m.name.StartsWith("Herkunftszeichen "))n++;
   return n;
 }
 // Regelprüfung der Geometrie, der Maße und des Lebenslaufs; wirft InvalidOperationException beim ersten Verstoß.
 public static string Pruefen(){
   Soll(Herkunft.Anzahl==Arten,"Arten ("+Arten+") passt nicht zu Herkunft.Anzahl ("+Herkunft.Anzahl+")");
   var sb=new StringBuilder("Herkunftszeichen OK:");
   var os=new float[Arten][];var us=new float[Arten][];
   for(int h=0;h<Arten;h++){
     string nm=Herkunft.Namen[h];
     Bau b=Bauen(h),b2=Bauen(h);
     os[h]=b.o;us[h]=b.u;
     int tris=b.Dreiecke;
     Soll(tris==b2.Dreiecke&&b.v.Count==b2.v.Count,nm+": Aufbau nicht deterministisch");
     for(int i=0;i<b.v.Count;i++)Soll(b.v[i]==b2.v[i],nm+": Aufbau nicht deterministisch");
     Soll(tris>=MinDreiecke&&tris<=MaxDreiecke,nm+": "+tris+" Dreiecke außerhalb "+MinDreiecke+".."+MaxDreiecke);
     for(int s=0;s<Materialplaetze;s++){
       Soll(b.t[s].Count>0,nm+": Materialplatz "+s+" leer");
       Soll(b.t[s].Count%3==0,nm+": Indexzahl Platz "+s+" nicht durch 3 teilbar");
       foreach(int ix in b.t[s])Soll(ix>=0&&ix<b.v.Count,nm+": Index außerhalb");
     }
     // Profil: Rand und Feld müssen Platz haben, sonst kippt die Fase
     for(int i=0;i<=N;i++){
       Soll(!float.IsNaN(b.o[i])&&!float.IsNaN(b.u[i]),nm+": Profil enthält NaN");
       float mind=(i==0||i==N)?2f*C+2f:2f*BR+4f;
       Soll(b.o[i]-b.u[i]>=mind,nm+": Spalte "+i+" zu niedrig ("+(b.o[i]-b.u[i])+" mm)");
     }
     // Maße
     float x0=1e9f,x1=-1e9f,y0=1e9f,y1=-1e9f,z0=1e9f,z1=-1e9f,topX=0;
     for(int i=0;i<b.v.Count;i++){
       Vector3 p=b.v[i];
       Soll(!float.IsNaN(p.x+p.y+p.z)&&!float.IsInfinity(p.x+p.y+p.z),nm+": Eckpunkt nicht endlich");
       x0=Mathf.Min(x0,p.x);x1=Mathf.Max(x1,p.x);y0=Mathf.Min(y0,p.y);z0=Mathf.Min(z0,p.z);z1=Mathf.Max(z1,p.z);
       if(p.y>y1){y1=p.y;topX=p.x;}
     }
     Soll(Mathf.Abs((x1-x0)-Bm)<.05f,nm+": Breite "+(x1-x0)+" mm statt "+Bm);
     Soll(Mathf.Abs((y1-y0)-Hm)<.05f,nm+": Höhe "+(y1-y0)+" mm statt "+Hm);
     Soll(z1-z0<=Reliefhoehe*1000f+.001f&&z1-z0>=Reliefhoehe*1000f-.1f,nm+": Tiefe "+(z1-z0)+" mm");
     Soll(Mathf.Abs((x0+x1)*.5f)<.05f&&Mathf.Abs((y0+y1)*.5f)<.05f&&Mathf.Abs((z0+z1)*.5f)<.05f,nm+": Mittelpunkt nicht bei 0");
     Soll(Mathf.Abs(y1-Hm*.5f)<.05f&&Mathf.Abs(topX)<=8f,nm+": Oberkante liegt nicht oben mittig");
     // Windung, Normalen, Vorderseite +Z, Rückseite -Z
     int vorn=0,hinten=0;
     for(int s=0;s<Materialplaetze;s++)for(int k=0;k<b.t[s].Count;k+=3){
       int ia=b.t[s][k],ib=b.t[s][k+1],ic=b.t[s][k+2];
       Vector3 a=b.v[ia],bb=b.v[ib],c=b.v[ic],cr=Vector3.Cross(bb-a,c-a);
       Soll(cr.magnitude>=1e-4f,nm+": entartetes Dreieck");
       Soll(Mathf.Abs(b.n[ia].magnitude-1f)<.001f&&Vector3.Dot(cr.normalized,b.n[ia])>.999f,nm+": Normale passt nicht zur Windung");
       if(a.z>ZR-.001f&&bb.z>ZR-.001f&&c.z>ZR-.001f){vorn++;Soll(b.n[ia].z>.99f,nm+": Randfläche zeigt nicht nach +Z");}
       if(a.z<ZH+.001f&&bb.z<ZH+.001f&&c.z<ZH+.001f){hinten++;Soll(b.n[ia].z<-.99f,nm+": Einlass zeigt nicht nach -Z");}
     }
     Soll(vorn>0&&hinten>0,nm+": Vorderrand oder Ledereinlass fehlt");
     // Motiv, Gravur und Befestigung bleiben im Feld und stoßen nicht in den Rand
     for(int i=b.start;i<b.v.Count;i++){
       Vector3 p=b.v[i];if(p.z<ZF-.001f)continue;
       float ob,un;Spanne(b.o,b.u,p.x,out ob,out un);
       Soll(Mathf.Abs(p.x)<=Bm*.5f-BR+.001f&&p.y<=ob-BR+.001f&&p.y>=un+BR-.001f,nm+": Motivpunkt ("+p.x+"/"+p.y+") liegt im Rand");
       Soll(p.z<=ZR,nm+": Motiv höher als der Rand");
     }
     sb.Append(' ').Append(nm).Append(' ').Append(tris).Append(" Dreiecke,");
     // Mesh-Objekt
     Mesh m=NeuesNetz(h);
     try{
       Soll(m.subMeshCount==Materialplaetze,nm+": Materialplätze "+m.subMeshCount);
       Soll(ZaehleIndizes(m)/3==tris,nm+": Mesh-Dreiecke weichen vom Aufbau ab");
       Vector3 sz=m.bounds.size;
       Soll(Mathf.Abs(sz.x-Breite)<.0001f&&Mathf.Abs(sz.y-Hoehe)<.0001f&&sz.z<=Reliefhoehe+.00001f&&m.bounds.center.magnitude<.0001f,nm+": Mesh-Maße "+sz.x*1000f+"x"+sz.y*1000f+"x"+sz.z*1000f+" mm");
     }finally{Weg(m);}
   }
   // Silhouetten müssen sich deutlich unterscheiden
   float klein=1e9f;
   for(int p=0;p<Arten;p++)for(int q=p+1;q<Arten;q++){
     float sum=0;
     for(int i=0;i<=N;i++)sum+=Mathf.Abs(os[p][i]-os[q][i])+Mathf.Abs(us[p][i]-us[q][i]);
     float mw=sum/(N+1);klein=Mathf.Min(klein,mw);
     Soll(mw>=8f,"Silhouetten "+Herkunft.Namen[p]+"/"+Herkunft.Namen[q]+" zu ähnlich ("+mw+" mm Mittelabstand)");
   }
   sb.Append(" Silhouettenabstand min ").Append(klein.ToString("F1")).Append(" mm, Maß 115x88x12 mm.");
   PruefeObjekte(sb);
   return sb.ToString();
 }
 static Shader FindeShader(){
   string[] namen={"Standard","Sprites/Default","UI/Default","Hidden/InternalErrorShader"};
   foreach(var n in namen){var s=Shader.Find(n);if(s!=null)return s;}
   return null;
 }
 static void PruefeObjekte(StringBuilder sb){
   Shader sh=FindeShader();
   if(sh==null){sb.Append(" Objektlauf übersprungen (kein Shader auffindbar).");return;}
   var wurzel=new GameObject("Herkunftszeichen-Prüfung");
   var metall=new Material(sh){name="HZ Prüfmetall"};var stoff=new Material(sh){name="HZ Prüfstoff"};var fremd=new Material(sh){name="HZ Prüfwechsel"};
   var z=new Herkunftszeichen[Arten];
   try{
     int vor=Lebend;Transform tr=wurzel.transform;
     Soll(Wirft<ArgumentNullException>(()=>{new Herkunftszeichen(null,0,metall,stoff);}),"eltern null wird nicht abgelehnt");
     Soll(Wirft<ArgumentNullException>(()=>{new Herkunftszeichen(tr,0,null,stoff);}),"metall null wird nicht abgelehnt");
     Soll(Wirft<ArgumentNullException>(()=>{new Herkunftszeichen(tr,0,metall,null);}),"stoff null wird nicht abgelehnt");
     Soll(Wirft<ArgumentOutOfRangeException>(()=>{new Herkunftszeichen(tr,-1,metall,stoff);}),"Code -1 (ohne Herkunft) erzeugt ein Zeichen");
     Soll(Wirft<ArgumentOutOfRangeException>(()=>{new Herkunftszeichen(tr,Arten,metall,stoff);}),"Code "+Arten+" wird nicht abgelehnt");
     Soll(Lebend==vor&&tr.childCount==0,"abgelehnter Aufbau hinterlässt Objekte");
     int meshVor=ZaehleNetze();
     for(int h=0;h<Arten;h++)z[h]=new Herkunftszeichen(tr,h,metall,stoff);
     Soll(Lebend==vor+Arten&&tr.childCount==Arten,"Lebend-Zähler oder Kinderzahl falsch nach Aufbau");
     Soll(!ReferenceEquals(z[0].Netz,z[1].Netz),"Mesh wird zwischen Zeichen geteilt");
     for(int h=0;h<Arten;h++){
       var t=z[h].Wurzel;
       Soll(t.parent==tr&&t.localPosition==Vector3.zero&&t.localRotation==Quaternion.identity&&t.localScale==Vector3.one,"lokale Lage von Zeichen "+h);
       Soll(t.GetComponentsInChildren<Renderer>(true).Length==1&&t.GetComponentsInChildren<MeshFilter>(true).Length==1,"mehr als ein Renderer bei Zeichen "+h);
       Soll(z[h].Dreiecke>0&&z[h].Dreiecke<=MaxDreiecke&&z[h].Code==h,"Dreiecke/Code von Zeichen "+h);
       var ms=z[h].Zeichner.sharedMaterials;
       Soll(ms.Length==Materialplaetze&&ms[0]==metall&&ms[1]==metall&&ms[2]==stoff&&ms[3]==metall,"Materialplätze von Zeichen "+h);
       Soll(t.GetComponent<MeshFilter>().sharedMesh==z[h].Netz,"Mesh nicht zugewiesen bei Zeichen "+h);
     }
     // ForceRenderingOff fremder Systeme bleibt unangetastet
     var r=z[0].Zeichner;
     Soll(z[0].Sichtbar&&z[0].Gezeichnet,"neues Zeichen nicht sichtbar");
     r.forceRenderingOff=true;z[0].Sichtbar=true;
     Soll(r.forceRenderingOff&&z[0].Sichtbar&&!z[0].Gezeichnet,"Sichtbar überschreibt forceRenderingOff");
     z[0].Sichtbar=false;
     Soll(r.forceRenderingOff&&!z[0].Sichtbar,"Sichtbar=false verändert forceRenderingOff");
     r.forceRenderingOff=false;z[0].Sichtbar=true;
     Soll(z[0].Gezeichnet,"Zeichen wird nach Freigabe nicht gezeichnet");
     // Materialwechsel ohne Kopie
     z[1].SetzeMaterial(0,fremd);
     var m1=z[1].Zeichner.sharedMaterials;
     Soll(m1[0]==fremd&&m1[1]==metall&&m1[2]==stoff,"SetzeMaterial wirkt falsch");
     Soll(Wirft<ArgumentOutOfRangeException>(()=>z[1].SetzeMaterial(4,fremd)),"Platz 4 wird nicht abgelehnt");
     Soll(Wirft<ArgumentNullException>(()=>z[1].SetzeMaterial(0,null)),"Material null wird nicht abgelehnt");
     // Dispose: keine Reste, fremde Materialien bleiben erhalten
     for(int h=0;h<Arten;h++){z[h].Dispose();z[h].Dispose();}
     Soll(Lebend==vor,"Lebend-Zähler nach Dispose "+Lebend+" statt "+vor);
     Soll(z[0].Wurzel==null&&z[0].Netz==null&&!z[0].Sichtbar,"Zeichen hält nach Dispose noch Objekte");
     Soll(metall!=null&&stoff!=null&&fremd!=null,"Dispose zerstört übergebene Materialien");
     if(!Application.isPlaying){
       Soll(tr.childCount==0,"Kindobjekte nach Dispose");
       Soll(ZaehleNetze()==meshVor,"Mesh-Duplikate nach Dispose ("+ZaehleNetze()+" statt "+meshVor+")");
     }
     sb.Append(" Objektlauf: Argumente, Lebenslauf, Dispose, forceRenderingOff, Materialplätze geprüft"+(Application.isPlaying?" (Mesh-Zählung nur außerhalb Play-Modus).":"."));
   }finally{
     foreach(var e in z)if(e!=null)e.Dispose();
     Weg(wurzel);Weg(metall);Weg(stoff);Weg(fremd);
   }
 }
}
}
