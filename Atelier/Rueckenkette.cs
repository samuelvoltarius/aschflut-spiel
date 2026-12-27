using System;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
// A pair of eyelets on the moving bias tape. A separate mesh of interlocking
// links drapes between them. The centre charm has its own mass. All lengths
// are in metres in the unscaled actor, including in the adventure camera.
public sealed partial class Gliederkette:IDisposable {
 const int U=64,V=24,Stride=U+1;
 readonly float x0,y0,dx;
 const float dy=.0075f;
 const int N=24,M=N/2,Extra=2,Last=N+Extra;
 const int Glieder=2*N+2,G=14,Q=7,Z=G*Q;
 const int Oesen=3;
 const int Basis=(Glieder+Oesen)*Z,Diamant=12;
 const float Breit=.116f;
 const float Abstand=.00428f;
 public float Gramm=>hals?16.8f:8.7f;
 static readonly Stoffanker.Heft[][] vorlage=new Stoffanker.Heft[6][];
 readonly Spielerin h;
 readonly Stoffanker.Heft[] stich;
 readonly Vector3[] gitter=new Vector3[Stride*(V+1)];
 readonly MeshRenderer ausgabe;
 readonly Mesh form;
 readonly Vector3[] p=new Vector3[Last+1],vor=new Vector3[Last+1],start=new Vector3[Last+1],kontakt=new Vector3[Last+1],senkrecht=new Vector3[Last+1];
 readonly Vector2[] uv=new Vector2[Last+1];
 readonly Vector3[] v=new Vector3[Basis+Diamant*2+2],norm=new Vector3[Basis+Diamant*2+2],rest=new Vector3[Basis+Diamant*2+2];
 static readonly Vector2[] kreis=Kreis(G),draht=Kreis(Q),kanten=Kreis(Diamant);

 Vector3 altL,altR,mitteAlt;
 Quaternion drehAlt;
 float restLaenge,letzterTakt;
 int muster=-1;
 public float schwingen,dehnung;
 internal Renderer Bild=>ausgabe;
 public bool An=>ausgabe.enabled;
 internal Mesh Messung=>form;
 public Vector3 Punkt(int i)=>p[i];
 static Vector2[] Kreis(int n){
   var f=new Vector2[n];
   for(int j=0;j<n;j++){float a=j*(2*PI/n);f[j]=new Vector2(Cos(a),Sin(a));}
   return f;
 }
 // Resolve each surface lookup to a triangle once. Positions are then
 // sampled from the same deformed bake as the garment, without reading a
 // second copy of the complete character or assuming a symmetric pose.
 Stoffanker.Heft[] Abnahme(Mesh quelle){
    var r=new List<Vector3>();quelle.GetUVs(1,r);var t=quelle.triangles;
    var table=new Stoffanker.Heft[Stride*(V+1)];var maxZ=new float[table.Length];
    for(int f=0;f<t.Length;f+=3){
      int a=t[f],b=t[f+1],c=t[f+2];var q=r[a];var s=r[b];var z=r[c];
      if((hals?q.z<.008f:q.z>-.008f)||q.y<y0-.06f||q.y>y0+dy*V+.06f||Abs(q.x)>.204f)continue;
      int lo=Max(0,CeilToInt((Min(q.x,Min(s.x,z.x))-x0)/dx-.0001f));
      int hi=Min(U,FloorToInt((Max(q.x,Max(s.x,z.x))-x0)/dx+.0001f));
      int le=Max(0,CeilToInt((Min(q.y,Min(s.y,z.y))-y0)/dy-.0001f));
      int re=Min(V,FloorToInt((Max(q.y,Max(s.y,z.y))-y0)/dy+.0001f));
      Vector3 e=s-q,k=z-q;
      float det=e.x*k.y-e.y*k.x;if(Abs(det)<1e-12f)continue;
      for(int y=le;y<=re;y++)for(int x=lo;x<=hi;x++){
         int id=y*Stride+x;
         float px=x0+x*dx-q.x,py=y0+dy*y-q.y;
         float u=(px*k.y-py*k.x)/det,v=(py*e.x-px*e.y)/det;
         if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
         float d=(q.z+u*e.z+v*k.z)*(hals?-1:1);
         if(d>=maxZ[id])continue;
         table[id]=new Stoffanker.Heft{j=a,k=b,l=c,b=u,c=v};maxZ[id]=d;
      }
    }
    int geflickt=0;
    for(int y=0;y<=V;y++)for(int x=0;x<=U;x++){
       int i=y*Stride+x;if(maxZ[i]<0)continue;
       int best=0;float m=1e8f;
       for(int a=0;a<maxZ.Length;a++){
         if(maxZ[a]>=0)continue;
         float d=(a%Stride-x)*(a%Stride-x)+(a/Stride-y)*(a/Stride-y);
         if(d<m){best=a;m=d;}
       }
       if(m>6&&x>5&&x<U-5&&y>5&&y<V-2)throw new System.IO.InvalidDataException("Gliederkette · Oberfläche "+x+" / "+y);
       table[i]=table[best];geflickt++;
    }
    if(Ablauf.Test)Ablauf.Log($"Kettenauflage · {table.Length} Flächenpunkte · {geflickt} am Rand");
    return table;
 }
 public Gliederkette(Spielerin h,Mesh quelle,bool hals=false){
   this.h=h;this.hals=hals;
   x0=hals?-.096f:-.16f;y0=hals?1.378f:.91f;dx=hals?.003f:.005f;
   stich=vorlage[h.id+(hals?3:0)]??=Abnahme(quelle);
   var o=Daten.Gruppe(hals?"Collier · Feuerstern":"Rückenkette · Lichttau",h.ort);
   form=new Mesh{name="Lichttau"};form.MarkDynamic();
   o.AddComponent<MeshFilter>().sharedMesh=form;
   ausgabe=o.AddComponent<MeshRenderer>();ausgabe.enabled=false;
   ausgabe.lightProbeUsage=LightProbeUsage.Off;ausgabe.reflectionProbeUsage=ReflectionProbeUsage.Off;
   ausgabe.shadowCastingMode=ShadowCastingMode.TwoSided;
   if(hals){ausgabe.sharedMaterial=h.MaterialFuer("light");Fassung();}
   else ausgabe.sharedMaterials=new[]{h.MaterialFuer("light"),h.MaterialFuer("chain")};
   var gold=new List<int>();var stein=new List<int>();
   for(int i=0;i<Glieder+Oesen;i++)for(int j=0;j<G;j++)for(int u=0;u<Q;u++){
      int a=i*Z+j*Q,b=i*Z+(j+1)%G*Q,w=(u+1)%Q;
      gold.Add(a+u);gold.Add(b+u);gold.Add(a+w);gold.Add(a+w);gold.Add(b+u);gold.Add(b+w);
   }
   for(int j=0;j<Diamant;j++){
     int a=Basis+j,b=Basis+(j+1)%Diamant,c=a+Diamant,d=b+Diamant;
     stein.Add(a);stein.Add(b);stein.Add(c);stein.Add(b);stein.Add(d);stein.Add(c);
     stein.Add(a);stein.Add(Basis+2*Diamant);stein.Add(b);
     stein.Add(d);stein.Add(Basis+2*Diamant+1);stein.Add(c);
   }
   form.vertices=v;form.subMeshCount=hals?1:2;form.SetTriangles(gold,0,false);if(!hals)form.SetTriangles(stein,1,false);
   form.bounds=new Bounds(new Vector3(0,1,-.12f),new Vector3(.45f,.34f,.37f));
 }
 public void Sicht(){
    if(!Sichtbar){muster=-1;ausgabe.enabled=false;if(anhaenger)anhaenger.enabled=false;}
 }
 void Feld(Vector2 st,out Vector3 q,out Vector3 u,out Vector3 v){
    float x=Clamp((st.x-x0)/dx,0,U-.0001f),y=Clamp((st.y-y0)/dy,0,V-.0001f);
    int ix=(int)x,iy=(int)y,i=iy*Stride+ix;x-=ix;y-=iy;
    var a=gitter[i];var b=gitter[i+1];var c=gitter[i+Stride];var d=gitter[i+Stride+1];
    var l=a+(b-a)*x;var m=c+(d-c)*x;
    q=l+(m-l)*y;u=Vector3.LerpUnclamped(b-a,d-c,y)/dx;v=(m-l)/dy;
 }
 void Suche(int j){
    var st=uv[j];Vector3 q=default,u=default,v=default;
    for(int k=0;k<4;k++){
       Feld(st,out q,out u,out v);
       var next=p[j]-q;
       float a=Vector3.Dot(u,u),b=Vector3.Dot(u,v),c=Vector3.Dot(v,v),d=Max(a*c-b*b,.0004f);
       var r=Vector3.Dot(next,u);var s=Vector3.Dot(next,v);
       float x=(r*c-s*b)/d,y=(s*a-r*b)/d;
       if(x*x+y*y<.00000006f)break;
       float t=k==0?.93f:.486f;
       st.x=Clamp(st.x+Clamp(x,-.022f,.022f)*t,hals?-.09f:-.143f,hals?.09f:.143f);
       st.y=Clamp(st.y+Clamp(y,-.027f,.027f)*t,hals?1.388f:.932f,hals?1.55f:1.076f);
    }
    uv[j]=st;
    var n=Vector3.Cross(u,v).normalized*(hals?-1:1);
    if(n.sqrMagnitude<.39f)n=senkrecht[j];
    senkrecht[j]=n;kontakt[j]=q;
 }
 float Gewicht(int j)=>j==0||j==N?0:j==M?(hals?.051f:.143f):1;
 static int Von(int j)=>j==N?M:j;
 float Luft(int j)=>hals?(j==M?.0065f:.00379f):j==Last?.0114f:j==M?.0065f:j==0||j==N?.0048f:Abstand;
 void Grenze(int j){
    var n=senkrecht[j];float d=Vector3.Dot(n,p[j]-kontakt[j]);
    if(d<Luft(j))p[j]+=(Luft(j)-d)*n;
 }

 float Bund(float x){
    float t=SmoothStep(0,1,InverseLerp(.018f,.19f,Abs(x)));
    return 1.015f+.038f*t+(h.schnitt==4?-.011f:h.schnitt==3?.013f*(1-t):h.schnitt==5?.007f:0);
 }
 Vector3 Pin(int i,float x){
    if(hals){
       uv[i]=new Vector2(x<0?-.02143f:.02143f,1.534f);
       Feld(uv[i],out var pos,out var a,out var b);
       kontakt[i]=pos;senkrecht[i]=Vector3.Cross(b,a).normalized;
       return Aufhaengung(i==0?0:1)+.00092f*senkrecht[i];
    }
    uv[i]=new Vector2(x,Bund(x));
    Feld(uv[i],out var q,out var u,out var v);
    kontakt[i]=q;senkrecht[i]=Vector3.Cross(u,v).normalized;
    return q+senkrecht[i]*Luft(i);
 }
 float seit,seitenTempo,hebung,hebenTempo;
 // The bail and the faceted stone form a rigid pendulum. Fit a support
 // cone against both slopes of a concave surface, not just the triangle
 // under the centre. The whole stone must clear the moving surface.
 void Anhaenger(float step,Vector3 last,bool neu){
    var x=(p[M+3]-p[M-3]).normalized;
    var u=uv[M];u.x=Clamp(u.x,-.075f,.075f);
    Feld(u+new Vector2(.034f,0),out var a,out _,out var v1);
    Feld(u-new Vector2(.034f,0),out var b,out _,out var v2);
    var n=Vector3.Cross(a-b,v1+v2).normalized*(hals?-1:1);
    var down=Vector3.Cross(x,n).normalized;
    if(Vector3.Dot(down,v1+v2)>0)down=-down;
    var side=Vector3.Cross(down,n).normalized;
    var bereich=last/(step*step);
    if(neu)seit=hebung=seitenTempo=hebenTempo=0;
    float w=Vector3.Dot(down,bereich);
    float ziel=Clamp(Atan2(Vector3.Dot(side,bereich),Max(1.6f,w)),-1.03f,1.03f);
    seitenTempo+=(ziel-seit)*316*step;
    seitenTempo*=Exp(-step*7.9f);
    seit=Clamp(seit+step*seitenTempo,-1.08f,1.08f);
    var d=down*Cos(seit)+side*Sin(seit);
    var quer=Vector3.Cross(d,n);
    float grenze=-.126f;
    for(int k=0;k<gitter.Length;k++){
       Vector3 delta=gitter[k]-p[M];
       if(delta.sqrMagnitude>(hals?.00298f:.0017f))continue;
       float t=Vector3.Dot(d,delta);if(t<.0005f||t>(hals?.049f:.033f))continue;
       float r=hals?.0039f+.0054f*SmoothStep(0,1,InverseLerp(.006f,.024f,t)):.0044f+.00395f*SmoothStep(0,1,InverseLerp(.006f,.019f,t));
       float breite=hals?Lerp(.002f,.011f,SmoothStep(0,1,InverseLerp(.015f,.026f,t))):.0025f;
       float sa=Abs(Vector3.Dot(delta,quer));
       if(sa>r+breite)continue;
       float h=Vector3.Dot(n,delta);
       if(h<-.016f)continue;
       float l=Max(0,sa-breite);
       float reach=Sqrt(Max(0,r*r-l*l));
       float alpha=Atan2(h,t)+Asin(Clamp01(reach/Max(.0001f,Sqrt(t*t+h*h))));
       grenze=Max(grenze,Min(alpha,1.404f));
    }
    float target=Clamp(Atan2(Vector3.Dot(n,bereich),Max(2,w)),-.3f,.93f);
    hebenTempo+=(target-hebung)*411*step;
    hebenTempo*=Exp(-step*9.6f);
    hebung=Clamp(hebung+hebenTempo*step,-.32f,1.419f);
    if(hebung<grenze){hebung=grenze;hebenTempo=Max(0,-.076f*hebenTempo);}
    var achse=d*Cos(hebung)+n*Sin(hebung);
    for(int j=N+1;j<=Last;j++){
      senkrecht[j]=n;uv[j]=u-new Vector2(0,j==Last?.0172f:.0068f);
      p[j]=p[M]+achse*(j==N+1?.0068f:.0172f);
    }
 }
 void Anlegen(Vector3 l,Vector3 r){
    restLaenge=0;
    for(int j=0;j<=N;j++){
       float s=j*2f/N-1;
       uv[j]=hals?new Vector2(.02143f*s,1.534f-.044f*(1-Abs(s))):new Vector2(Breit*s,Bund(Breit)-.048f*(1-s*s));
       Feld(uv[j],out var q,out var u,out var v);
       kontakt[j]=q;senkrecht[j]=Vector3.Cross(u,v).normalized*(hals?-1:1);
       p[j]=q+senkrecht[j]*Luft(j);
    }
    // A chain under tension crosses a hollow. It does not wind its way
    // down every fold traced by the underlying garment.
    for(int i=0;i<12;i++)for(int j=1;j<N;j++){
       var lerp=(p[j-1]+p[j+1])*.5f;
       var step=Vector3.Dot(senkrecht[j],lerp-p[j]);
       if(step>0)p[j]+=.88f*step*senkrecht[j];
    }
    for(int j=1;j<=N;j++)restLaenge+=Vector3.Distance(p[j-1],p[j])/N;
    restLaenge=hals?(h.id==1?.00544f:h.id==0?.00559f:.0058f):.01196f;
    for(int i=N+1;i<=Last;i++){
       var index=Von(i-1);uv[i]=uv[index]-new Vector2(0,i==Last?.0104f:.0068f);
       p[i]=p[index]-new Vector3(0,i==Last?.0104f:.0068f,0);Suche(i);Grenze(i);
    }
    Array.Copy(p,vor,p.Length);
    altL=l;altR=r;muster=h.schnitt;mitteAlt=h.ort.position;drehAlt=h.ort.rotation;letzterTakt=1/144f;
 }
 readonly float[] diagonal=new float[N],rhs=new float[N],side=new float[N];
 readonly Vector3[] richtung=new Vector3[N];
 // Solve all length corrections together. Each joint touches just the
 // preceding and following distance rows, so the matrix is tridiagonal.
 void Kette(){
    const float compliance=.000007f;
    for(int j=0;j<N;j++){
       var d=p[j]-p[j+1];float l=Max(.000001f,d.magnitude);
       richtung[j]=d/l;
       float w=Gewicht(j);
       diagonal[j]=w+Gewicht(j+1)+compliance;
       rhs[j]=restLaenge-l;
       if(j==0)continue;
       side[j]=-w*Vector3.Dot(richtung[j-1],richtung[j]);
       float f=side[j]/diagonal[j-1];
       diagonal[j]-=f*side[j];rhs[j]-=f*rhs[j-1];
    }
    for(int j=N-1;j>=0;j--){
       if(j<N-1)rhs[j]-=side[j+1]*rhs[j+1];
       rhs[j]/=diagonal[j];
    }
    for(int j=1;j<N;j++){
       var correction=Gewicht(j)*(richtung[j]*rhs[j]-richtung[j-1]*rhs[j-1]);
       p[j]+=Vector3.ClampMagnitude(correction,.009f);
    }
 }
 Vector3 tempo,zentrum;
 Quaternion huefte;
 
 public void Tick(Stoffanker anker,float dt){
    Sicht();if(!Sichtbar)return;
    if(dt<=0&&muster==h.schnitt)return;
    for(int i=0;i<stich.Length;i++)gitter[i]=anker.Ort(stich[i]);
    if(hals)kragen.Lese();
    var l=Pin(0,-Breit);var r=Pin(N,Breit);
    bool init=muster!=h.schnitt||dt>.15f||Vector3.Distance(altL,l)>.127f||Vector3.Distance(altR,r)>.127f;
    // Work in the moving frame of the belt. Compute inertia from its
    // change of velocity, not by stretching the first link by one frame.
    Vector3 pivot=(l+r)*.5f;
    var rot=h.rig.drehung[h.rig.mass.nr[hals?"spine_03":"pelvis"]];
    if(init){Anlegen(l,r);tempo=Vector3.zero;zentrum=pivot;huefte=rot;}
    int n=init?68:Clamp(CeilToInt(dt*180f),1,Teilschritt.Hoechst(180,24));
    float step=init?1/180f:Clamp(dt/n,.0001f,Teilschritt.alle?.009f:1/180f);
    var delta=rot*Quaternion.Inverse(huefte);
    var versatz=h.studio?Vector3.zero:Quaternion.Inverse(h.ort.rotation)*(h.ort.position-mitteAlt)/Max(.001f,h.ort.lossyScale.y);
    var speed=Vector3.ClampMagnitude((pivot-zentrum+versatz)/Max(dt,.001f),5.75f);
    var inert=Vector3.ClampMagnitude((tempo-speed)/Max(.016f,dt),10.4f);
    var wind=h.wetter.wind;
    var g=(Quaternion.Inverse(h.ort.rotation)*Vector3.down*9.81f+inert*.74f+Vector3.right*((hals?.034f:.31f)*wind))*step*step;
    for(int j=1;j<N;j++){
       var q=delta*(p[j]-zentrum);
       var w=Vector3.ClampMagnitude((q-(p[j]-zentrum))*.36f/Max(.001f,dt),.113f);
       var v=delta*(p[j]-vor[j])-w*letzterTakt;
       p[j]=pivot+q;vor[j]=p[j]-v;
    }
    tempo=speed;zentrum=pivot;huefte=rot;mitteAlt=h.ort.position;drehAlt=h.ort.rotation;
    float dK=Exp(-(5.45f+h.klima.stoff*4.44f)*step);
    for(int k=0;k<n;k++){
       p[0]=l;p[N]=r;
       Array.Copy(p,start,p.Length);
       for(int j=1;j<N;j++){
          var v=Vector3.ClampMagnitude((p[j]-vor[j])*(dK*step/letzterTakt),.025f);
          p[j]+=v+g;
          Suche(j);
       }
       letzterTakt=step;
       for(int it=0;it<9;it++){
          Kette();
          for(int j=1;j<N;j++){
            if(it==3||it==8)Suche(j);
            Grenze(j);
          }
       }
       for(int j=1;j<N;j++){
          var v=p[j]-start[j];
          if(Vector3.Dot(p[j]-kontakt[j],senkrecht[j])<Luft(j)+.0001f){
             var d=Vector3.zero;
             var a=Vector3.ProjectOnPlane(d-v,senkrecht[j]);
             v+=Vector3.ClampMagnitude(a,(.053f+.155f*h.klima.stoff)*step);
          }
          vor[j]=p[j]-v;
       }
       Anhaenger(step,g,init&&k==0);
    }
    altL=l;altR=r;
    Zeichne();ausgabe.enabled=true;
 }
 void Ring(int i,Vector3 c,Vector3 t,Vector3 seite,Vector2 feld,float a,float b,float dicke){
    var k=Vector3.Cross(t,seite).normalized;
    Vector3 f=new Vector3(feld.x,feld.y,hals?.078f:-.122f);
    for(int g=0;g<G;g++){
       float co=kreis[g].x,si=kreis[g].y;
       var q=c+t*(a*co)+seite*(b*si);var n=(t*(b*co)+seite*(a*si)).normalized;
       for(int w=0;w<Q;w++){
          int j=(i*G+g)*Q+w;
          var m=n*draht[w].x+k*draht[w].y;
          norm[j]=m;v[j]=q+dicke*m;rest[j]=f;
       }
    }
 }
 Vector3 Front(int j){
    var a=senkrecht[j];
    if(j==M)a=(senkrecht[M-2]+senkrecht[M+2]).normalized;
    if(j>N)a=senkrecht[j];
    return a;
 }
 void Zeichne(){
    dehnung=0;schwingen=(p[Last]-p[M]).x;
    for(int j=0;j<Last;j++){
       int a=Von(j),b=j+1;
       var d=p[b]-p[a];var t=d.normalized;
       if(t.sqrMagnitude<.5f)t=Vector3.down;
       float l=d.magnitude;
       if(j<N)dehnung=Max(dehnung,l/restLaenge-1);
       else l=Min(l,.012f);
       var z=(Front(a)+Front(b)).normalized;
       var s=Vector3.Cross(z,t).normalized;
       if(s.sqrMagnitude<.1f)s=Vector3.Cross(Vector3.up,t).normalized;
       var k=Vector3.Cross(t,s).normalized;
       if(j<N){
          for(int u=0;u<2;u++){
            float q=.25f+.5f*u;
            var w=s*.7071068f+k*(u==0?.7071068f:-.7071068f);
            Ring(2*j+u,p[a]+q*d,t,w,Vector2.LerpUnclamped(uv[a],uv[b],q),.25f*restLaenge+(hals?.000739f:.00124f),hals?.00125f:.00205f,hals?.000381f:.000542f);
          }
       }else Ring(2*N+j-N,p[a]+.5f*d,t,s,uv[b],.5f*l+.00082f,.00246f,.000653f);
    }
    for(int i=0;i<3;i++){
       int j=i*M;var tang=(p[Min(N,j+1)]-p[Max(0,j-1)]).normalized;
       Ring(Glieder+i,p[j],tang,Vector3.Cross(Front(j),tang).normalized,uv[j],i==1?.00432f:.00301f,.00351f,.000846f);
    }
    var achse=(p[Last]-p[Last-1]).normalized;
    var x=Vector3.Cross(Front(Last),achse).normalized;var normal=Vector3.Cross(achse,x);
    if(hals){
       Stein(achse,Front(Last));
       for(int i=Basis;i<v.Length;i++){v[i]=p[Last];norm[i]=normal;rest[i]=rest[Basis-1];}
       form.vertices=v;form.normals=norm;form.SetUVs(1,rest);form.RecalculateBounds();
       return;
    }
    var mitte=p[Last]+achse*.005f;
    var bind=new Vector3(uv[Last].x,uv[Last].y,-.129f);
    for(int i=0;i<Diamant;i++){
       var a=kanten[i].x;var b=kanten[i].y;var rand=(achse*a+x*b).normalized;
       var d=achse*(a*.00741f)+x*(b*.00479f*(1-.37f*a));
       int j=Basis+i;
       v[j]=mitte+d;v[j+Diamant]=mitte+.64f*d+.0021f*normal;
       norm[j]=rand;norm[j+Diamant]=(.77f*normal+.66f*rand).normalized;
       rest[j]=rest[j+Diamant]=bind;
    }
    v[v.Length-2]=mitte-normal*.0027f;v[v.Length-1]=mitte+normal*.0028f;
    rest[v.Length-1]=rest[v.Length-2]=bind;norm[v.Length-2]=-normal;norm[v.Length-1]=normal;
    form.vertices=v;form.normals=norm;form.SetUVs(1,rest);form.RecalculateBounds();
 }
 public void Dispose(){
    kragen?.Dispose();
    if(anhaenger)Daten.Entferne(anhaenger.gameObject);
    if(medaillon)Daten.Entferne(medaillon);
    if(ausgabe)Daten.Entferne(ausgabe.gameObject);
    Daten.Entferne(form);
 }
}
}
