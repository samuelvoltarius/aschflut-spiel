using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// A chart on the two deformed thigh surfaces. Coordinates are the angle
// around a single leg and the height on the unposed body, both continuous
// across the boundary between the two imported skin meshes.
public sealed partial class BeinAtlas {
 const int C=64,H=52;
 const float Step=.012f;
 public static float U(Vector3 p)=>Atan2(Abs(p.x)-(.129f-.12f*(p.y-.8f)),p.z-.045f)/(2*PI)+.5f;
 static int Tag(int i,int j,int k)=>(i+C)%C+C*(j+H*k);
 public static float Kurz(float v)=>v-Round(v);
 static int Reihe(float y)=>FloorToInt((y-.552f)/Step);
 static Vector3Int Raster(Vector3 p)=>Vector3Int.RoundToInt(p*500f);
 public struct Dreieck {
    public int i,j,k;
    public float u,y,dx,dy,sx,sy;
    public bool Suche(float phi,float h,out float a,out float b){
       float f=Kurz(phi-u),g=h-y;
       a=f*sy-g*sx;b=g*dx-f*dy;
       return a>=-.00014f&&b>=-.00014f&&a+b<=1.00014f;
    }
 }
 struct Anteil {
    public int i;public Vector3 v,n;
 }
 struct Form {public int nr;public Anteil[] anteile;}
 struct Teil {
    public Transform[] knochen;
    public Matrix4x4[] bind,pose;
    public int anfang,ende;
    public Form[] formen;
    public float[] gewichte; // zuletzt eingerechnete Anteile
 }
 readonly Teil[] teile=new Teil[2];
 readonly Spielerin person;
 readonly Dictionary<Vector3Int,int> ids=new Dictionary<Vector3Int,int>(33000);
 readonly int[] nachbar,knie;
 public readonly int[][] patella=new int[2][];
 readonly Vector3[] ober;
 readonly List<Dreieck>[] tafel=new List<Dreieck>[2*C*H];
 readonly Vector3[] roh,norm,dp;
 readonly Vector3[] ruhP,ruhN; // Grundform samt aller Formen; dp ist nur Ablage für Spann
 readonly BoneWeight[] gewicht;
 readonly StoffKern.B[] binde;
 public readonly int[] keys;
 public readonly Dreieck[] netz;
 public readonly Vector3[] ort,normal;
 public readonly Vector3[] rest;
 // Pose-space correction is shared by the stocking surface and visible skin.
 // Work across the bisecting plane, keeping the kneecap outside the crease.
 // Return the offset through the inverse weighted skin transform so Unity's
 // animation, ray tracing and BakeMesh see the same surface.
 readonly Mesh quelle,form;
 readonly int[] imBein;
 readonly Vector3[] anfang,aktuell,glatt,anorm;
 bool gebeugt;
 static float S(float a,float b,float z)=>SmoothStep(0,1,InverseLerp(a,b,z));
 static Vector3 Achse(Matrix4x4[] m,BoneWeight w,Vector3 dir){
   var s=m[w.boneIndex0].MultiplyVector(dir)*w.weight0;
   if(w.weight1>0)s+=m[w.boneIndex1].MultiplyVector(dir)*w.weight1;
   if(w.weight2>0)s+=m[w.boneIndex2].MultiplyVector(dir)*w.weight2;
   if(w.weight3>0)s+=m[w.boneIndex3].MultiplyVector(dir)*w.weight3;
   return s;
 }
 internal struct Gelenk {
    public Vector3 k,axis,innen;public float stufe,mitte;
    public Gelenk(Skelett rig,string end){
      var a=rig.Lokal(end=="l"?"thigh_l":"thigh_r");
      int i=rig.mass.nr[end=="l"?"calf_l":"calf_r"];
      mitte=rig.mass.rest[3*i+1];
      k=rig.stelle[i];
      Vector3 b=rig.Lokal(end=="l"?"foot_l":"foot_r");
      Vector3 u=(a-k).normalized,v=(b-k).normalized;
      innen=(u+v).normalized;axis=(u-v).normalized;stufe=S(-.85f,-.21f,Vector3.Dot(u,v));
      k+=Vector3.up*rig.hoehe;
    }
 }
 void Beugen(Gelenk l,Gelenk r){
   stauchung=gelenk.Druck(ort,rest);
   bool tief=l.stufe>0||r.stufe>0||stauchung.sqrMagnitude>1e-10f;
   if(!tief&&!gebeugt)return;
   Array.Copy(anfang,aktuell,anfang.Length);Array.Copy(anorm,glatt,anorm.Length);
   gebeugt=tief;
   if(!tief){form.SetVertices(aktuell);form.SetNormals(glatt);return;}
   int n=teile[0].ende;var m=teile[0].pose;
   Fussgelenk(m);
   if(StoffKern.an){
      StoffKern.Beuge(l,r,false,m,binde,imBein,this,ruhN,norm,aktuell);
      form.SetVertices(aktuell);return;
   }
   for(int i=0;i<n;i++){
      var v=rest[i];
      if(v.y<.45f||v.y>.74f||v.z>.094f)continue;
      var g=v.x>0?l:r;
      float y=v.y-g.mitte,t=Abs(y);
      float blend=g.stufe*S(.141f,.103f,t)*S(.094f,.079f,v.z)*S(-.02f,.025f,Vector3.Dot(ort[i]-g.k,g.innen));
      if(blend<1e-6f)continue;
      float d=Vector3.Dot(ort[i]-g.k,g.axis);
      // Restrict compressive folds more than the lengthening outer surface.
      float c=y*.205f+.00235f*(float)Math.Tanh(y*61);
      float f=(d-c)*Sign(y);
      float b=c+S(.027f,.098f,t)*Sign(y)*.5f*(f+Sqrt(f*f+.000009f));
      var off=g.axis*((b-d)*blend);
      var w=gewicht[i];
      var ax=Achse(m,w,Vector3.right);var ay=Achse(m,w,Vector3.up);var az=Achse(m,w,Vector3.forward);
      var yz=Vector3.Cross(ay,az);
      float det=Vector3.Dot(ax,yz);
      if(Abs(det)<1e-14f)continue;
      aktuell[imBein[i]]+=new Vector3(Vector3.Dot(yz,off),Vector3.Dot(Vector3.Cross(az,ax),off),Vector3.Dot(Vector3.Cross(ax,ay),off))/det;
      ort[i]+=off;
   }
   form.SetVertices(aktuell);
 }
 // Multiple UV panels meet at the ankle. Share their surface normals
 // before solving the offset, including on the managed reference path.
 readonly int[] spannIndex,spannDreiecke,spannPaar;
 bool flach;
 void Spann(){
    if(StoffKern.an){
      StoffKern.Spann(spannIndex,spannDreiecke,spannPaar,rest,ort,normal,ober,dp);return;
    }
    var tmp=ober;var ziel=dp;var t=spannDreiecke;
    foreach(int i in spannIndex)tmp[i]=Vector3.zero;
    for(int j=0;j<t.Length;j+=3){
      int a=t[j],b=t[j+1],c=t[j+2];
      var d=Vector3.Cross(ort[b]-ort[a],ort[c]-ort[a]);
      if(d.sqrMagnitude<=1e-19f)continue;
      d/=Sqrt(d.sqrMagnitude);tmp[a]+=d;tmp[b]+=d;tmp[c]+=d;
    }
    for(int pass=0;pass<2;pass++){
      foreach(int i in spannIndex){ziel[i]=Vector3.zero;tmp[i]=tmp[i].normalized;}
      for(int j=0;j<t.Length;j+=3){
        int a=t[j],b=t[j+1],c=t[j+2];var d=tmp[a]+tmp[b]+tmp[c];
        ziel[a]+=d;ziel[b]+=d;ziel[c]+=d;
      }
      var temp=tmp;tmp=ziel;ziel=temp;
    }
    foreach(int i in spannIndex){
       var v=rest[i];float f=.807f*S(-.035f,-.004f,v.y)*S(.212f,.156f,v.y)*S(.106f,.067f,v.z);
       if(f>0&&tmp[i].sqrMagnitude>1e-12f)normal[i]=Vector3.Lerp(normal[i],tmp[i].normalized,f).normalized;
    }
    for(int k=0;k<spannPaar.Length;k+=2)normal[spannPaar[k]]=normal[spannPaar[k+1]];
 }
 void Knielicht(Gelenk l,Gelenk r){
   bool jetzt=!person.lagen[5]||stauchung.sqrMagnitude>1e-10f;
   if(!gebeugt&&!jetzt&&!flach)return;
   if(!gebeugt)Array.Copy(anorm,glatt,anorm.Length);
   flach=jetzt;if(jetzt)Spann();
   var m=teile[0].pose;
   if(StoffKern.an){
      StoffKern.Beuge(l,r,true,m,binde,imBein,this,ruhN,norm,glatt,jetzt);
      form.SetNormals(glatt);return;
   }
   for(int i=0;i<teile[0].ende;i++){
     var v=rest[i];
     bool knoechel=jetzt&&v.y<.216f&&v.y>-.047f&&v.z<.114f;
     if(!knoechel&&(v.y<.439f||v.y>.751f||v.z>.11f))continue;
     var g=v.x>0?l:r;
     float f=knoechel?S(-.047f,-.018f,v.y)*S(.216f,.162f,v.y)*S(.114f,.081f,v.z):g.stufe*S(.155f,.126f,Abs(v.y-g.mitte))*S(.108f,.067f,v.z)*S(-.037f,.014f,Vector3.Dot(ort[i]-g.k,g.innen));
     if(f<1e-5f)continue;
     var w=gewicht[i];var ax=Achse(m,w,Vector3.right);var ay=Achse(m,w,Vector3.up);var az=Achse(m,w,Vector3.forward);
     var yz=Vector3.Cross(ay,az);float det=Vector3.Dot(ax,yz);
     if(Abs(det)<1e-14f)continue;
     var a=normal[i];
     var q=new Vector3(Vector3.Dot(yz,a),Vector3.Dot(Vector3.Cross(az,ax),a),Vector3.Dot(Vector3.Cross(ax,ay),a))*Sign(det);
     q=q.normalized;
     if(knoechel&&q.sqrMagnitude>.12f){glatt[imBein[i]]=Vector3.Lerp(glatt[imBein[i]],q-ruhN[i]+norm[i],f);continue;}
     if(q.sqrMagnitude>.12f)glatt[imBein[i]]=Vector3.Lerp(glatt[imBein[i]],q-ruhN[i]+norm[i],f).normalized;
   }
   form.SetNormals(glatt);
 }
 public void Dispose(){
   if(person.rig.beine&&person.rig.beine.sharedMesh==form)person.rig.beine.sharedMesh=quelle;
   if(form)Daten.Entferne(form);
 }
 public BeinAtlas(Spielerin h){
   person=h;formen=Formen;haut=Haut;
   var naechster=new List<int>();var ringe=new List<int>();var pos=new List<Vector3>();var ns=new List<Vector3>();var bw=new List<BoneWeight>();var basis=new List<Vector3>();
   for(int teil=0;teil<2;teil++){
     var r=teil==0?h.rig.beine:h.rig.haut;var m=r.sharedMesh;
     var v=m.vertices;var no=m.normals;var w=m.boneWeights;var b=m.bindposes;
     var feld=new List<Vector3>();m.GetUVs(4,feld);
     int start=pos.Count;
     var ind=new List<int>();var index=new int[v.Length];
     for(int j=0;j<v.Length;j++){
       var p=feld[j];index[j]=-1;
       if((teil!=0&&p.y<.021f)||p.y>1.147f||Abs(p.x)>.254f)continue;
       naechster.Add(ids.TryGetValue(Raster(p),out var vor)?vor:-1);
       ids[Raster(p)]=pos.Count;
       index[j]=pos.Count;pos.Add(v[j]);ns.Add(no[j]);bw.Add(w[j]);basis.Add(p);ind.Add(j);
     }
     if(teil==0){
       imBein=ind.ToArray();quelle=m;form=UnityEngine.Object.Instantiate(m);
       form.name=m.name+" · Beugekorrektur";form.MarkDynamic();
       anfang=v;aktuell=new Vector3[v.Length];anorm=no;glatt=new Vector3[no.Length];r.sharedMesh=form;
     }
     var ar=new List<Form>();
     var q=new Vector3[v.Length];var z=new Vector3[v.Length];
     for(int j=0;j<m.blendShapeCount;j++){
       m.GetBlendShapeFrameVertices(j,0,q,z,null);
       var delta=new List<Anteil>();
       foreach(var id in ind){
         if(q[id].sqrMagnitude<1e-16f&&z[id].sqrMagnitude<1e-12f)continue;
         delta.Add(new Anteil{i=index[id],v=q[id],n=z[id]});
       }
       if(delta.Count>0)ar.Add(new Form{nr=teil==0&&j>=h.rig.mass.legs.Length?-1:(teil==0?h.rig.mass.legs:h.rig.mass.skin)[j],anteile=delta.ToArray()});
     }
     teile[teil]=new Teil{knochen=r.bones,bind=b,pose=new Matrix4x4[b.Length],anfang=start,ende=pos.Count,formen=ar.ToArray(),gewichte=new float[ar.Count]};
     var t=m.triangles;
     for(int j=0;j<t.Length;j+=3){
       int i0=index[t[j]],i1=index[t[j+1]],i2=index[t[j+2]];
       if(i0<0||i1<0||i2<0)continue;
       var a=basis[i0];var e=basis[i1];var l=basis[i2];
       if(a.y>.399f&&a.y<.782f){ringe.Add(i0);ringe.Add(i1);ringe.Add(i2);}
       if(a.y<.566f||e.x*a.x<0||l.x*a.x<0)continue;
       var u=U(a);float dx=Kurz(U(e)-u),dy=e.y-a.y,sx=Kurz(U(l)-u),sy=l.y-a.y;
       float det=dx*sy-sx*dy;
       if(Abs(det)<1e-10f||Abs(dx)>.16f||Abs(sx)>.16f)continue;
       var d=new Dreieck{i=i0,j=i1,k=i2,u=u,y=a.y,dx=dx/det,dy=dy/det,sx=sx/det,sy=sy/det};
       int x0=FloorToInt(C*(u+Min(0,Min(dx,sx)))),x1=FloorToInt(C*(u+Max(0,Max(dx,sx))));
       int y0=Reihe(Min(a.y,Min(e.y,l.y))),y1=Reihe(Max(a.y,Max(e.y,l.y)));
       for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
         int g=Tag(x,y,a.x>0?0:1);(tafel[g]??=new List<Dreieck>()).Add(d);
       }
     }
   }
   gelenk=Sprunggelenk.Hole(h.id,imBein.Length);
   nachbar=naechster.ToArray();knie=ringe.ToArray();ober=new Vector3[pos.Count];
   rest=basis.ToArray();roh=pos.ToArray();norm=ns.ToArray();gewicht=bw.ToArray();
   var schon=new Dictionary<Vector3,int>();var doppelt=new List<int>();var zellen=new List<int>();var sp=new List<int>();
   var map=new int[quelle.vertexCount];Array.Fill(map,-1);
   for(int i=0;i<imBein.Length;i++){
     int j=imBein[i];var v=rest[i];
     if(v.y>.236f||v.y<-.062f||v.z>.125f)continue;
     if(schon.TryGetValue(v,out var other)){doppelt.Add(i);doppelt.Add(other);map[j]=other;}
     else{map[j]=i;sp.Add(i);schon.Add(v,i);}
   }
   var tf=quelle.triangles;
   for(int j=0;j<tf.Length;j+=3){
      int a=map[tf[j]],b=map[tf[j+1]],c=map[tf[j+2]];
      if(a<0||b<0||c<0)continue;
      zellen.Add(a);zellen.Add(b);zellen.Add(c);
   }
   spannIndex=sp.ToArray();spannDreiecke=zellen.ToArray();spannPaar=doppelt.ToArray();
   var kn=new[]{new List<int>(),new List<int>()};
   for(int a=0;a<knie.Length;a+=3){
     int i=knie[a];int seite=rest[i].x>0?0:1;
     kn[seite].Add(i);kn[seite].Add(knie[a+1]);kn[seite].Add(knie[a+2]);
   }
   for(int i=0;i<2;i++)patella[i]=kn[i].ToArray();
   binde=Array.ConvertAll(gewicht,wt=>new StoffKern.B(wt));
   var liste=new List<Dreieck>();keys=new int[tafel.Length+1];
   for(int i=0;i<tafel.Length;i++){
      if(tafel[i]!=null)liste.AddRange(tafel[i]);
      keys[i+1]=liste.Count;
   }
   netz=liste.ToArray();
   ruhP=(Vector3[])roh.Clone();ruhN=(Vector3[])norm.Clone();dp=new Vector3[roh.Length];ort=new Vector3[roh.Length];normal=new Vector3[roh.Length];
 }
 public int Nah(Vector3 p){
   var k=Raster(p);int j=-1;float min=.00086f*.00086f;
   for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++){
     if(!ids.TryGetValue(k+new Vector3Int(x,y,z),out int id))continue;
     for(int m=id;m>=0;m=nachbar[m]){
       float f=(rest[m]-p).sqrMagnitude;
       if(f<min){j=m;min=f;}
     }
   }
   return j;
 }
 // Fertige Summe aller Formen in ruhP/ruhN. Je Bild kommt nur dazu, was sich an einer Form geändert hat.
 // Änderungen unter einem halben Tausendstel bleiben liegen, bis sie größer sind (unter 0,1 mm). Alle 600 Bilder wird neu summiert, damit sich nichts aufschaukelt.
 const float Klein=.0005f;const int Neu=600;
 readonly Action<int> formen,haut;
 const int Stuecke=4;
 void Formen(int nr){
   var t=teile[nr];int len=t.ende-t.anfang;bool neu=Mehrkern.aus||++laufe[nr]>=Neu;
   if(neu){laufe[nr]=0;Array.Copy(roh,t.anfang,ruhP,t.anfang,len);Array.Copy(norm,t.anfang,ruhN,t.anfang,len);}
   for(int k=0;k<t.formen.Length;k++){
     float w=Anteil_(t.formen[k].nr);
     if(neu)Dazu(t.formen[k].anteile,t.gewichte[k]=w,ruhP,ruhN);
     else{float d=w-t.gewichte[k];if(d==0||Abs(d)<Klein&&w!=0)continue;Dazu(t.formen[k].anteile,d,ruhP,ruhN);t.gewichte[k]=w;}
   }
 }
 readonly int[] laufe=new int[2];
 float Anteil_(int nr)=>nr<0?(person.lagen[5]?0:1):person.rig.formen[nr];
 static void Dazu(Anteil[] an,float w,Vector3[] p,Vector3[] n){
   if(Abs(w)<1e-7f)return;
   for(int i=0;i<an.Length;i++){
     ref var a=ref an[i];ref var x=ref p[a.i];ref var y=ref n[a.i];
     x.x+=a.v.x*w;x.y+=a.v.y*w;x.z+=a.v.z*w;y.x+=a.n.x*w;y.y+=a.n.y*w;y.z+=a.n.z*w;
   }
 }
 void Haut(int nr){
   var t=teile[nr/Stuecke];int j=nr%Stuecke,len=t.ende-t.anfang;
   if(StoffKern.AschForme(t.anfang+len*j/Stuecke,t.anfang+len*(j+1)/Stuecke,t.pose.Length,t.pose,binde,ruhP,ruhN,ort,normal)!=0)
     throw new InvalidOperationException("Bindung außerhalb des Skeletts");
 }
 // Messprobe: größter Unterschied zwischen fertig summierter und jedes Mal neu gerechneter Form.
 internal float Formprobe(){
   for(int i=0;i<teile.Length;i++)Formen(i);
   var p=(Vector3[])roh.Clone();var n=(Vector3[])norm.Clone();float max=0;
   foreach(var t in teile)foreach(var f in t.formen)Dazu(f.anteile,Anteil_(f.nr),p,n);
   for(int i=0;i<p.Length;i++)max=Max(max,Max((p[i]-ruhP[i]).magnitude,(n[i]-ruhN[i]).magnitude*.01f));
   return max;
 }
 public void Tick(bool stoff=true){
   var links=new Gelenk(person.rig,"l");var rechts=new Gelenk(person.rig,"r");
   if(!stoff&&!gebeugt&&person.lagen[5]&&!flach&&links.stufe==0&&rechts.stufe==0)return;
   long z=Figurzeit.Los();Mehrkern.Jeder(teile.Length,formen);z=Figurzeit.Bis("F Atlas Formen",z);
   var inv=person.ort.worldToLocalMatrix;
   foreach(var t in teile){
     var m=t.pose;
     for(int k=0;k<m.Length;k++)m[k]=inv*t.knochen[k].localToWorldMatrix*t.bind[k];
     if(StoffKern.an)continue;
     for(int i=t.anfang;i<t.ende;i++){
       var b=gewicht[i];var v=ruhP[i];var n=ruhN[i];
       ref var b0=ref m[b.boneIndex0];
       var x=b0.MultiplyPoint3x4(v)*b.weight0;
       var y=b0.MultiplyVector(n)*b.weight0;
       if(b.weight1>0){
         ref var b1=ref m[b.boneIndex1];
         x+=b1.MultiplyPoint3x4(v)*b.weight1;y+=b1.MultiplyVector(n)*b.weight1;
         if(b.weight2>0){
           ref var b2=ref m[b.boneIndex2];
           x+=b2.MultiplyPoint3x4(v)*b.weight2;y+=b2.MultiplyVector(n)*b.weight2;
           if(b.weight3>0){
             ref var b3=ref m[b.boneIndex3];
             x+=b3.MultiplyPoint3x4(v)*b.weight3;y+=b3.MultiplyVector(n)*b.weight3;
           }
         }
       }
       ort[i]=x;normal[i]=y.normalized;
     }
   }
   if(StoffKern.an)Mehrkern.Jeder(teile.Length*Stuecke,haut);
   z=Figurzeit.Bis("F Atlas Knochen",z);Beugen(links,rechts);z=Figurzeit.Bis("F Atlas Beugen",z);
   // The smooth skinned normal remains useful for shading. When the fold
   // compresses we need the actual normal of the displaced triangles instead.
   if(StoffKern.an){
     StoffKern.AschNormale(ort.Length,knie.Length,knie,rest,ort,normal,ober);z=Figurzeit.Bis("F Atlas Normalen",z);
     Knielicht(links,rechts);Figurzeit.Bis("F Atlas Knielicht",z);
     return;
   }
   Array.Clear(ober,0,ober.Length);
   for(int k=0;k<knie.Length;k+=3){
     int i=knie[k],j=knie[k+1],l=knie[k+2];
     Vector3 s=Vector3.Cross(ort[j]-ort[i],ort[l]-ort[i]);
     float m=s.sqrMagnitude;
     if(m<1e-19f)continue;
     s*=1/Sqrt(m);
     ober[i]+=s;ober[j]+=s;ober[l]+=s;
   }
   for(int k=0;k<ort.Length;k++){
     float y=rest[k].y;
     if(y<.424f||y>.758f||ober[k].sqrMagnitude<1e-12f)continue;
     float f=Min(1,Min((y-.424f)*32,(.758f-y)*32));
     Vector3 a=ober[k];a*=1/Sqrt(a.sqrMagnitude);
     normal[k]=(normal[k]+f*(a-normal[k])).normalized;
   }
   Knielicht(links,rechts);
 }
 public bool Suche(int id,float u,float y,out Vector3 p,out Vector3 n){
    p=n=default;int row=Reihe(y);
    if(row<0||row>=H)return false;
    var list=tafel[Tag(FloorToInt(u*C),row,id)];
    if(list==null)return false;
    float d=-.024f;Dreieck tri=default;float a=0,b=0;
    for(int i=0;i<list.Count;i++){
      var v=list[i];
      bool innen=v.Suche(u,y,out float g,out float h);
      float r=Min(1-g-h,Min(g,h));
      if(r<=d)continue;
      tri=v;a=g;b=h;d=r;if(innen)break;
    }
    if(d<=-.024f)return false;
    var x=ort[tri.i];var q=normal[tri.i];
    p=x+(ort[tri.j]-x)*a+(ort[tri.k]-x)*b;
    n=(q+(normal[tri.j]-q)*a+(normal[tri.k]-q)*b).normalized;
    return true;
 }
}
}
