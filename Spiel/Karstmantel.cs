using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace Aschflut {
// Rock shell for Hoehlengang (not yet wired into the demo). Same fields as the queries, but the outline is the
// real Feld=0 contour (marching squares, crossings refined with the true distance query) instead of a height field:
//   floor    : clipped to the contour, y within 2 cm of Boden
//   wall     : rings from the floor rim to the ceiling rim, bedding planes, broken joints, buttress ribs; rings only
//              move into the rock (never into the passage), no displacement within ~12 cm of the floor
//   ceiling  : rim at the wall top, rises to the full height inside, hanging ridges, omitted where the surface is open
// The mouth row y=0 and the open rim of a second opening are the only open edges. Vertices are shared per contour
// crossing, so floor/wall/ceiling and neighbouring cells have identical seams. One cache per Hoehlengang and cell size.
// Triangles: floor (BodenIndizes), wall, ceiling; all face into the void. Written for old C# (no out var, no local functions).
public struct MantelBefund{
 public bool Ok;
 public int Typen,Ecken,Dreiecke,MassFehler,Nullflaechen,FalschOrientiert,Nichtmannigfaltig,Randkanten,FremdeRandkanten,Zacken,Eingriffe,FreiraumVerletzt,Normalenfehler;
 public float MaxBodenAbweichung,FlaechenAbweichung;
 public string Text;
}
public sealed partial class Hoehlengang{
 sealed class MantelDaten{public HoehlenNetz Netz;public int WandIndizes;}
 sealed class MKante{public int va,vb,vor,rueck,tv,tr;}
 struct MPunkt{public Vector2 q;public float f,boden,hc,ober,w;}
 readonly Dictionary<int,MantelDaten> mantelCache=new Dictionary<int,MantelDaten>();

 // cached shell for the whole area (scene coordinates like Netz); the same object is returned on every call
 public HoehlenNetz Mantel(float zelle=.32f){return MantelHole(zelle).Netz;}
 MantelDaten MantelHole(float zelle){
   int key=Mathf.RoundToInt(Mathf.Clamp(zelle,.08f,2f)*1000f);
   MantelDaten d;
   if(mantelCache.TryGetValue(key,out d))return d;
   d=new MantelBauer(this,key/1000f).Bauen();
   mantelCache[key]=d;
   return d;
 }

 // ---- shell fields (local point q) ----
 MPunkt MessM(Vector2 q){
   q.y=Mathf.Max(q.y,0);
   var m=new MPunkt();m.q=q;m.f=FeldQ(q);
   float lweg,rb;int ast;
   m.boden=BodenQ(q,out m.hc,out lweg,out ast,out rb);
   m.ober=Oben(q,out m.w);
   return m;
 }
 float MBoden(MPunkt m){return m.boden+.02f*R(m.q.x*1.3f,m.q.y*1.3f,89);}
 // ceiling height for field value f (0 at the wall top): rim at ~78% of the full height, full height 1 m inside the wall
 float MDecke(MPunkt m,float f){
   float frei=Mathf.Max(m.ober-m.boden,Kamera+.2f);
   float hv=Mathf.Lerp(m.hc,frei,m.w)*(1+.12f*(1-m.w)*R(m.q.x*.5f,m.q.y*.5f,41));
   float hf=Mathf.Lerp(Mathf.Lerp(.78f,1f,m.w),1f,Glatt(0,1,-f));
   float rueck=(1-m.w)*.28f*Glatt(.3f,.9f,R(m.q.x*.35f,m.q.y*.35f,83)*.5f+.5f)*Glatt(0,.8f,-f);
   float h=Mathf.Max(hv*hf-rueck,Kamera+.15f);
   h=Mathf.Min(h,m.w<.999f?m.ober-m.boden-.01f:frei);
   return m.boden+Mathf.Max(h,.4f);
 }
 // wall recession into the rock (>=0, max .32 m): warped bedding planes, broken joints, buttress ribs keep the rock proud
 float Auswitterung(Vector2 q,float h,float t){
   float e=Glatt(.04f,.3f,t)*Glatt(1f,.82f,t);
   if(e<=0)return 0;
   float u=h*.9f+.5f*R(q.x*.23f,q.y*.23f,61);
   float schicht=Mathf.Clamp01(.5f+.35f*Mathf.Sin(u*6.2832f)+.15f*Mathf.Sin(u*17f+1f));
   float fuge=Glatt(.58f,.85f,R(q.x*1.9f+h*.35f,q.y*1.9f,67)*.5f+.5f);
   float wulst=Glatt(.55f,.85f,R(q.x*.5f,q.y*.5f,71)*.5f+.5f);
   return .32f*e*Mathf.Clamp01(schicht*.7f+fuge*.5f)*(1-.75f*wulst);
 }
 Vector2 LokalAusSzene(Vector3 v){return new Vector2(v.x-Ursprung.x,-v.z-Ursprung.y);}

 sealed class MKreuz{public Vector2 q,n;public MPunkt m;public float b,top;public int fl;public int[] ring;}

 sealed class MantelBauer{
   const int RingZahl=8;
   static readonly float[] RingT=new float[]{0f,.04f,.14f,.28f,.44f,.6f,.76f,.9f,1f};
   readonly Hoehlengang g;readonly float z;
   int nx,ny;float x0;
   float[] gf;bool[] gin,gmok;MPunkt[] gm;int[] fv,cv;
   readonly List<Vector3> ev=new List<Vector3>();
   readonly List<int> tf=new List<int>(),tw=new List<int>(),tc=new List<int>();
   readonly Dictionary<long,MKreuz> kr=new Dictionary<long,MKreuz>();
   readonly int[] pk=new int[8];readonly MKreuz[] pc=new MKreuz[8];readonly Vector2[] pp=new Vector2[8];
   public MantelBauer(Hoehlengang gang,float zelle){g=gang;z=zelle;}

   Vector2 GP(int k){return new Vector2(x0+(k%nx)*z,(k/nx)*z);}
   Vector3 Sz(Vector2 q,float h){return Szene(q+g.Ursprung,h);}
   int Add(Vector3 v){ev.Add(v);return ev.Count-1;}
   MPunkt Mp(int k){
     if(!gmok[k]){gm[k]=g.MessM(GP(k));gmok[k]=true;}
     return gm[k];
   }
   int FloorCorner(int k){
     if(fv[k]<0){MPunkt m=Mp(k);fv[k]=Add(Sz(m.q,g.MBoden(m)));}
     return fv[k];
   }
   int CeilCorner(int k){
     if(cv[k]<0){MPunkt m=Mp(k);cv[k]=Add(Sz(m.q,g.MDecke(m,gf[k])));}
     return cv[k];
   }
   int FloorV(MKreuz c){
     if(c.fl<0)c.fl=Add(Sz(c.m.q,c.b));
     return c.fl;
   }
   int RingV(MKreuz c,int k){
     if(c.ring[k]>=0)return c.ring[k];
     Vector3 v;
     if(k==0)v=Sz(c.m.q,c.b);
     else if(k==RingZahl)v=Sz(c.m.q,c.top);
     else{
       float t=RingT[k],h=c.b+(c.top-c.b)*t;
       v=Sz(c.m.q+c.n*g.Auswitterung(c.m.q,h,t),h);
     }
     c.ring[k]=Add(v);
     return c.ring[k];
   }
   float FeldC(Vector2 q){return g.FeldQ(new Vector2(q.x,Mathf.Max(q.y,0)));}
   // contour crossing on the edge between an inside and an outside grid corner (shared by key)
   MKreuz Kreuz(int kin,int kout){
     long key=(long)Math.Min(kin,kout)*2+(Math.Abs(kin-kout)==1?0:1);
     MKreuz c;
     if(kr.TryGetValue(key,out c))return c;
     Vector2 pa=GP(kin),pb=GP(kout);
     float lo=0,hi=1,flo=gf[kin],fhi=gf[kout],best=flo/(flo-fhi),bestAbs=1e9f;
     for(int it=0;it<4;it++){
       float t=lo+(hi-lo)*flo/(flo-fhi);
       float fq=g.FeldQ(Vector2.Lerp(pa,pb,t));
       if(Mathf.Abs(fq)<bestAbs){bestAbs=Mathf.Abs(fq);best=t;}
       if(fq<0){lo=t;flo=fq;}else{hi=t;fhi=fq;}
     }
     c=new MKreuz();
     c.q=Vector2.Lerp(pa,pb,Mathf.Clamp(best,.015f,.985f));
     c.m=g.MessM(c.q);
     const float e=.12f;
     var gr=new Vector2(FeldC(c.q+new Vector2(e,0))-FeldC(c.q-new Vector2(e,0)),FeldC(c.q+new Vector2(0,e))-FeldC(c.q-new Vector2(0,e)));
     c.n=gr.magnitude>1e-4f?gr.normalized:new Vector2(1,0);
     if(c.q.y<=1e-4f){
       // mouth row: wall rings may only slide along x so the open edge stays in the plane y=0
       c.n=Mathf.Abs(c.n.x)>1e-3f?new Vector2(Mathf.Sign(c.n.x),0):new Vector2(1,0);
     }
     c.b=g.MBoden(c.m);c.top=g.MDecke(c.m,0f);c.fl=-1;
     c.ring=new int[RingZahl+1];
     for(int i=0;i<c.ring.Length;i++)c.ring[i]=-1;
     kr[key]=c;
     return c;
   }
   // orient by the wanted facing (Unity: front face normal = cross(b-a,c-a))
   void Tri(List<int> L,int a,int b,int c,Vector3 wunsch){
     Vector3 n=Vector3.Cross(ev[b]-ev[a],ev[c]-ev[a]);
     if(Vector3.Dot(n,wunsch)<0){int t=b;b=c;c=t;}
     L.Add(a);L.Add(b);L.Add(c);
   }
   static bool InDreieck(Vector2 p,Vector2 a,Vector2 b,Vector2 c){
     float d1=(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
     float d2=(c.x-b.x)*(p.y-b.y)-(c.y-b.y)*(p.x-b.x);
     float d3=(a.x-c.x)*(p.y-c.y)-(a.y-c.y)*(p.x-c.x);
     return d1>1e-9f&&d2>1e-9f&&d3>1e-9f;
   }
   // ear clipping of a small counter-clockwise polygon (4 corners, or clipped cells up to the 6-gon of a saddle)
   static void Ohren(Vector2[] p,int n,List<int> aus){
     var idx=new List<int>();
     for(int s=0;s<n;s++)idx.Add(s);
     while(idx.Count>3){
       bool geschnitten=false;
       for(int a=0;a<idx.Count&&!geschnitten;a++){
         int ia=idx[(a+idx.Count-1)%idx.Count],ib=idx[a],ic=idx[(a+1)%idx.Count];
         Vector2 A=p[ia],B=p[ib],C=p[ic];
         if((B.x-A.x)*(C.y-A.y)-(B.y-A.y)*(C.x-A.x)<=1e-9f)continue;
         bool frei=true;
         for(int o=0;o<idx.Count&&frei;o++){
           int io=idx[o];
           if(io!=ia&&io!=ib&&io!=ic&&InDreieck(p[io],A,B,C))frei=false;
         }
         if(!frei)continue;
         aus.Add(ia);aus.Add(ib);aus.Add(ic);idx.RemoveAt(a);geschnitten=true;
       }
       if(!geschnitten){
         for(int a=1;a+1<idx.Count;a++){aus.Add(idx[0]);aus.Add(idx[a]);aus.Add(idx[a+1]);}
         return;
       }
     }
     aus.Add(idx[0]);aus.Add(idx[1]);aus.Add(idx[2]);
   }
   int FV(int p){return pk[p]>=0?FloorCorner(pk[p]):FloorV(pc[p]);}
   int CV(int p){return pk[p]>=0?CeilCorner(pk[p]):RingV(pc[p],RingZahl);}
   float PolyW(int p){return pk[p]>=0?Mp(pk[p]).w:pc[p].m.w;}
   void Wand(MKreuz A,MKreuz B){
     Vector2 nn=A.n+B.n;
     var wunsch=new Vector3(-nn.x,0,nn.y);
     for(int r=0;r<RingZahl;r++){
       int a0=RingV(A,r),b0=RingV(B,r),a1=RingV(A,r+1),b1=RingV(B,r+1);
       Tri(tw,a0,b0,b1,wunsch);Tri(tw,a0,b1,a1,wunsch);
     }
   }

   public MantelDaten Bauen(){
     Rect gr=g.Grenze;x0=gr.xMin;
     nx=Mathf.CeilToInt(gr.width/z)+1;ny=Mathf.CeilToInt(gr.yMax/z)+1;
     int nv=nx*ny;
     gf=new float[nv];gin=new bool[nv];gm=new MPunkt[nv];gmok=new bool[nv];fv=new int[nv];cv=new int[nv];
     for(int k=0;k<nv;k++){
       float v=g.FeldQ(GP(k));
       if(v>=-1e-5f&&v<=1e-5f)v=1e-5f;
       gf[k]=v;gin[k]=v<0;fv[k]=-1;cv[k]=-1;
     }
     var ck=new int[4];var ears=new List<int>();
     var up=new Vector3(0,1,0);var down=new Vector3(0,-1,0);
     for(int j=0;j<ny-1;j++)for(int i=0;i<nx-1;i++){
       int k0=i+j*nx;
       ck[0]=k0;ck[1]=k0+1;ck[2]=k0+nx+1;ck[3]=k0+nx;
       if(!(gin[ck[0]]||gin[ck[1]]||gin[ck[2]]||gin[ck[3]]))continue;
       int n=0;
       for(int s=0;s<4;s++){
         int ka=ck[s],kb=ck[(s+1)&3];
         if(gin[ka]){pk[n]=ka;pc[n]=null;pp[n]=GP(ka);n++;}
         if(gin[ka]!=gin[kb]){
           MKreuz c=gin[ka]?Kreuz(ka,kb):Kreuz(kb,ka);
           pk[n]=-1;pc[n]=c;pp[n]=c.q;n++;
         }
       }
       ears.Clear();Ohren(pp,n,ears);
       for(int e=0;e<ears.Count;e+=3)Tri(tf,FV(ears[e]),FV(ears[e+1]),FV(ears[e+2]),up);
       for(int p=0;p<n;p++){
         int q=(p+1)%n;
         if(pk[p]<0&&pk[q]<0)Wand(pc[p],pc[q]);
       }
       bool offen=true;
       for(int p=0;p<n&&offen;p++)if(PolyW(p)<.999f)offen=false;
       if(offen)continue;
       for(int e=0;e<ears.Count;e+=3)Tri(tc,CV(ears[e]),CV(ears[e+1]),CV(ears[e+2]),down);
     }
     var tri=new List<int>(tf);tri.AddRange(tw);tri.AddRange(tc);
     var nrm=new Vector3[ev.Count];
     for(int t=0;t<tri.Count;t+=3){
       int a=tri[t],b=tri[t+1],c=tri[t+2];
       Vector3 fn=Vector3.Cross(ev[b]-ev[a],ev[c]-ev[a]);
       nrm[a]+=fn;nrm[b]+=fn;nrm[c]+=fn;
     }
     for(int v=0;v<nrm.Length;v++)nrm[v]=nrm[v].sqrMagnitude>1e-14f?nrm[v].normalized:up;
     var d=new MantelDaten();
     d.Netz=new HoehlenNetz{Ecken=ev.ToArray(),Normalen=nrm,Dreiecke=tri.ToArray(),BodenIndizes=tf.Count};
     d.WandIndizes=tw.Count;
     return d;
   }
 }

 // ---- static self-check ----
 // All three cave types (fixed seeds): sizes, zero-area triangles, orientation, open edges, spikes, headroom,
 // floor within 3 cm of Boden, no wall inside the passage, normals, floor area against a sampled reference.
 public static MantelBefund MantelPruefen(float zelle=.32f){
   var typen=new HoehlenTyp[]{HoehlenTyp.Block,HoehlenTyp.Tief,HoehlenTyp.Tiefste};
   var s=new MantelBefund();s.Ok=true;
   var sb=new StringBuilder();
   for(int t=0;t<typen.Length;t++){
     var g=new Hoehlengang("mantel-pruefung-"+t,typen[t],31+t*17,12.5f,new Vector2(100,-50));
     MantelBefund b=MantelPruefen(g,zelle);
     s.Ok=s.Ok&&b.Ok;s.Typen+=b.Typen;s.Ecken+=b.Ecken;s.Dreiecke+=b.Dreiecke;s.MassFehler+=b.MassFehler;
     s.Nullflaechen+=b.Nullflaechen;s.FalschOrientiert+=b.FalschOrientiert;s.Nichtmannigfaltig+=b.Nichtmannigfaltig;
     s.Randkanten+=b.Randkanten;s.FremdeRandkanten+=b.FremdeRandkanten;s.Zacken+=b.Zacken;s.Eingriffe+=b.Eingriffe;
     s.FreiraumVerletzt+=b.FreiraumVerletzt;s.Normalenfehler+=b.Normalenfehler;
     s.MaxBodenAbweichung=Mathf.Max(s.MaxBodenAbweichung,b.MaxBodenAbweichung);
     s.FlaechenAbweichung=Mathf.Max(s.FlaechenAbweichung,b.FlaechenAbweichung);
     sb.AppendLine(b.Text);
   }
   s.Text=sb.ToString();
   return s;
 }
 public static MantelBefund MantelPruefen(Hoehlengang g,float zelle=.32f){
   var b=new MantelBefund();b.Typen=1;
   MantelDaten d=g.MantelHole(zelle);
   HoehlenNetz n=d.Netz;
   Vector3[] E=n.Ecken,N=n.Normalen;int[] T=n.Dreiecke;
   int nv=E.Length,nt=T.Length/3,bf=n.BodenIndizes/3,wf=d.WandIndizes/3;
   b.Ecken=nv;b.Dreiecke=nt;
   if(!object.ReferenceEquals(g.Mantel(zelle),n))b.MassFehler++;
   if(nv==0||N.Length!=nv||T.Length%3!=0||n.BodenIndizes%3!=0||d.WandIndizes%3!=0||bf<=0||wf<=0||bf+wf>=nt)b.MassFehler++;
   for(int i=0;i<T.Length&&b.MassFehler==0;i++)if(T[i]<0||T[i]>=nv)b.MassFehler++;
   for(int v=0;v<nv&&b.MassFehler==0;v++){
     if(float.IsNaN(E[v].x+E[v].y+E[v].z)||float.IsNaN(N[v].x+N[v].y+N[v].z))b.MassFehler++;
   }
   if(b.MassFehler>0){MantelText(g,ref b);return b;}

   var wid=new int[nv];var wd=new Dictionary<string,int>();
   for(int v=0;v<nv;v++){
     string key=Mathf.RoundToInt(E[v].x*1000f)+","+Mathf.RoundToInt(E[v].y*1000f)+","+Mathf.RoundToInt(E[v].z*1000f);
     int id;
     if(!wd.TryGetValue(key,out id)){id=wd.Count;wd[key]=id;}
     wid[v]=id;
   }
   long M=wd.Count;
   var kanten=new Dictionary<long,MKante>();
   var fn=new Vector3[nt];var kl=new int[nt];var vk=new byte[nv];
   double flaeche=0;
   for(int t=0;t<nt;t++){
     int a=T[3*t],bb=T[3*t+1],c=T[3*t+2];
     int kls=t<bf?0:(t<bf+wf?1:2);kl[t]=kls;
     vk[a]|=(byte)(1<<kls);vk[bb]|=(byte)(1<<kls);vk[c]|=(byte)(1<<kls);
     Vector3 cr=Vector3.Cross(E[bb]-E[a],E[c]-E[a]);
     float ar=cr.magnitude*.5f;
     if(ar<1e-9f||wid[a]==wid[bb]||wid[bb]==wid[c]||wid[a]==wid[c]){b.Nullflaechen++;continue;}
     fn[t]=cr/(2*ar);
     if(kls==0){
       if(fn[t].y<.5f)b.FalschOrientiert++;
       flaeche+=.5*Math.Abs((E[bb].x-E[a].x)*(E[a].z-E[c].z)-(E[a].z-E[bb].z)*(E[c].x-E[a].x));
     }else if(kls==2&&fn[t].y>-.1f)b.FalschOrientiert++;
     if(Vector3.Dot(N[a],fn[t])<=0||Vector3.Dot(N[bb],fn[t])<=0||Vector3.Dot(N[c],fn[t])<=0)b.Normalenfehler++;
     MantelKante(kanten,wid,M,a,bb,t);MantelKante(kanten,wid,M,bb,c,t);MantelKante(kanten,wid,M,c,a,t);
   }
   foreach(MKante k in kanten.Values){
     int sum=k.vor+k.rueck;
     if(sum>2)b.Nichtmannigfaltig++;
     else if(sum==2&&(k.vor==2||k.rueck==2))b.FalschOrientiert++;
     else if(sum==1){
       b.Randkanten++;
       if(!MantelRandOk(g,E[k.va],E[k.vb]))b.FremdeRandkanten++;
     }else if(sum==2&&kl[k.tv]==kl[k.tr]&&Vector3.Dot(fn[k.tv],fn[k.tr])<.1736f)b.Zacken++;
   }
   float tiefe=0;
   for(int v=0;v<nv;v++){
     if(vk[v]==0){b.MassFehler++;continue;}
     Vector2 q=g.LokalAusSzene(E[v]);
     tiefe=Mathf.Max(tiefe,q.y);
     if(q.y<-.01f)b.MassFehler++;
     float bq=g.BodenQ(q);
     if((vk[v]&1)!=0)b.MaxBodenAbweichung=Mathf.Max(b.MaxBodenAbweichung,Mathf.Abs(E[v].y-bq));
     float fq=g.FeldQ(q);
     if((vk[v]&2)!=0&&fq<-.02f)b.Eingriffe++;
     if(vk[v]==4&&fq<=-Koerper&&E[v].y<bq+Kamera)b.FreiraumVerletzt++;
     float len=N[v].magnitude;
     if(!(len>.99f&&len<1.01f))b.Normalenfehler++;
   }
   if(tiefe<.5f*g.Reichweite||tiefe>g.Grenze.yMax+.01f)b.MassFehler++;
   // holes: projected floor area against a point-sampled area of the void
   double soll=0;float st=.25f;Rect gr=g.Grenze;
   for(float y=st*.5f;y<gr.yMax;y+=st)for(float x=gr.xMin+st*.5f;x<gr.xMax;x+=st)if(g.FeldQ(new Vector2(x,y))<0)soll+=st*st;
   if(soll<=0)b.MassFehler++;
   else b.FlaechenAbweichung=(float)(Math.Abs(flaeche-soll)/soll);
   MantelText(g,ref b);
   return b;
 }
 static void MantelKante(Dictionary<long,MKante> d,int[] wid,long M,int va,int vb,int t){
   int wa=wid[va],wb=wid[vb];
   bool vor=wa<wb;
   long key=vor?wa*M+wb:wb*M+wa;
   MKante k;
   if(!d.TryGetValue(key,out k)){k=new MKante();k.va=va;k.vb=vb;d[key]=k;}
   if(vor){k.vor++;k.tv=t;}else{k.rueck++;k.tr=t;}
 }
 // open edges are legitimate only on the mouth row y=0 and on the rim of a second opening
 static bool MantelRandOk(Hoehlengang g,Vector3 v1,Vector3 v2){
   Vector2 q1=g.LokalAusSzene(v1),q2=g.LokalAusSzene(v2);
   if(q1.y<=.002f&&q2.y<=.002f)return true;
   float w1,w2;
   g.Oben(q1,out w1);g.Oben(q2,out w2);
   return w1>=.99f&&w2>=.99f;
 }
 static void MantelText(Hoehlengang g,ref MantelBefund b){
   b.Ok=b.MassFehler==0&&b.Nullflaechen==0&&b.FalschOrientiert==0&&b.Nichtmannigfaltig==0&&b.FremdeRandkanten==0
     &&b.Zacken==0&&b.Eingriffe==0&&b.FreiraumVerletzt==0&&b.Normalenfehler==0&&b.MaxBodenAbweichung<=.03f&&b.FlaechenAbweichung<=.03f;
   b.Text=g.Kennung+" "+g.Typ+" Mantel: Ecken "+b.Ecken+" Dreiecke "+b.Dreiecke+" Maßfehler "+b.MassFehler+" Nullflächen "+b.Nullflaechen
     +" falsch orientiert "+b.FalschOrientiert+" nicht mannigfaltig "+b.Nichtmannigfaltig+" Randkanten "+b.Randkanten+" davon fremd "+b.FremdeRandkanten
     +" Zacken "+b.Zacken+" Eingriffe "+b.Eingriffe+" Freiraum verletzt "+b.FreiraumVerletzt+" Normalenfehler "+b.Normalenfehler
     +" Boden max "+b.MaxBodenAbweichung.ToString("F3")+" m Fläche "+b.FlaechenAbweichung.ToString("P1")+" -> "+(b.Ok?"ok":"FEHLER");
 }
}
}
