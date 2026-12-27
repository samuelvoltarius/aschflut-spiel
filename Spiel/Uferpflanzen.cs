using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Procedural plant models and the finer second placement pass of the pond.
// Meshes are shared by all plants of a form; every form merges many blades into
// one bush with sub-meshes (leaf, panicle/flower, dark base, autumn leaf).
public sealed partial class Uferleben {
 sealed class Bau {
   public readonly List<Vector3> v=new List<Vector3>();public readonly List<int>[] t;public Vector3 Spitze,Ende;
   public Bau(int subs){t=new List<int>[subs];for(int i=0;i<subs;i++)t[i]=new List<int>();}
   // Double-sided grid: the back copy owns its vertices so normals face the viewer on both sides.
   public void Flaeche(int sub,Vector3[,] g){
     int n=g.GetLength(0),m=g.GetLength(1);
     for(int pass=0;pass<2;pass++){
       int b=v.Count;for(int i=0;i<n;i++)for(int j=0;j<m;j++)v.Add(g[i,j]);
       for(int i=0;i<n-1;i++)for(int j=0;j<m-1;j++){
         int a=b+i*m+j,c=a+m,d=a+1,e=c+1;
         if(pass==0){t[sub].Add(a);t[sub].Add(c);t[sub].Add(d);t[sub].Add(d);t[sub].Add(c);t[sub].Add(e);}
         else{t[sub].Add(a);t[sub].Add(d);t[sub].Add(c);t[sub].Add(d);t[sub].Add(e);t[sub].Add(c);}
       }
     }
   }
   // Tapered, bent blade with a raised midrib (V profile). Optional path output for side shoots.
   public void Band(int sub,Vector3 fuss,Vector3 dir,float laenge,float breite,int seg,float biegung,float rippe,float drall,float spitz,Vector3 zug,List<Vector3> pfad=null,List<Vector3> rich=null){
     dir.Normalize();var s=Vector3.Cross(dir,Vector3.up);if(s.sqrMagnitude<.0004f)s=Vector3.right;s.Normalize();s=Quaternion.AngleAxis(drall,dir)*s;
     var g=new Vector3[seg+1,3];var p=fuss;
     for(int i=0;i<=seg;i++){
       float u=(float)i/seg;float w=breite*Mathf.Pow(Mathf.Max(0,1-u),spitz)*Mathf.Min(1,.55f+u*4f);
       var nrm=Vector3.Cross(dir,s).normalized;
       g[i,0]=p-s*w;g[i,1]=p+nrm*rippe;g[i,2]=p+s*w;
       if(pfad!=null){pfad.Add(p);rich.Add(dir);}
       Spitze=p;Ende=dir;
       if(i==seg)break;
       p+=dir*(laenge/seg);dir=(dir+zug*(biegung/seg)).normalized;
       s=Quaternion.AngleAxis(drall/seg,dir)*s;s=s-dir*Vector3.Dot(s,dir);s=s.sqrMagnitude<1e-6f?Vector3.right:s.normalized;
     }
     Flaeche(sub,g);
   }
   public void Kegel(int sub,Vector3 fuss,float r,float h,int n,float oben){
     var g=new Vector3[2,n+1];
     for(int j=0;j<=n;j++){float a=j*6.2831853f/n;g[0,j]=fuss+new Vector3(Mathf.Cos(a)*r,-.02f,Mathf.Sin(a)*r);g[1,j]=fuss+new Vector3(Mathf.Cos(a)*r*oben,h,Mathf.Sin(a)*r*oben);}
     Flaeche(sub,g);
   }
   public Mesh Fertig(string name,List<Mesh> liste){
     var m=new Mesh{name=name};m.SetVertices(v);m.subMeshCount=t.Length;for(int i=0;i<t.Length;i++)m.SetTriangles(t[i],i);
     m.RecalculateNormals();m.RecalculateBounds();liste.Add(m);return m;
   }
 }
 // Small self-test (no scene needed): a blade is double-sided, has a midrib, finite vertices and the tip is above the foot.
 public static bool BauSelbsttest(out string fehler){
   fehler=null;var b=new Bau(2);b.Band(0,Vector3.zero,Vector3.up,1f,.06f,6,1f,.014f,10,.8f,Vector3.down);
   if(b.v.Count!=2*7*3||b.t[0].Count!=2*6*2*2*3){fehler="Blattraster";return false;}
   foreach(var p in b.v)if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z)){fehler="Eckpunkt nicht endlich";return false;}
   if(b.Spitze.y<=.5f||b.t[1].Count!=0){fehler="Spitze oder Untermesh";return false;}
   return true;
 }
 static float Zf(System.Random r,float a,float b)=>a+(float)r.NextDouble()*(b-a);
 static Vector3 Neig(float tiltGrad,float a){float t=tiltGrad*Mathf.Deg2Rad;return new Vector3(Mathf.Sin(t)*Mathf.Cos(a),Mathf.Cos(t),Mathf.Sin(t)*Mathf.Sin(a));}
 Material PMat(Color c){var m=Mat(c);if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.08f);return m;}
 // Reed: arching segmented blades with midrib, stalks with dark golden panicles, dark sheath base.
 Mesh SchilfForm(int seed){
   var r=new System.Random(seed*7919+11);var b=new Bau(4);int nb=9+seed%3*2;
   for(int i=0;i<nb;i++){
     int sub=seed>=1&&r.NextDouble()<.2f*seed?3:0;
     b.Band(sub,new Vector3(Zf(r,-.14f,.14f),0,Zf(r,-.14f,.14f)),Neig(Zf(r,6,34),Zf(r,0,6.283f)),Zf(r,.95f,1.5f),Zf(r,.055f,.08f),6,Zf(r,.9f,1.7f),.014f,Zf(r,-25,25),.8f,Vector3.down);
   }
   int nh=3+seed%2;
   for(int h=0;h<nh;h++){
     b.Band(seed==3&&h==0?3:0,new Vector3(Zf(r,-.1f,.1f),0,Zf(r,-.1f,.1f)),Neig(Zf(r,2,9),Zf(r,0,6.283f)),Zf(r,1.6f,2.05f),.014f,6,.25f,.012f,0,.15f,Vector3.down);
     var spitze=b.Spitze;var ende=b.Ende;var q=Vector3.Cross(ende,Vector3.right);if(q.sqrMagnitude<.01f)q=Vector3.forward;q.Normalize();
     for(int k=0;k<6;k++){
       var d=Quaternion.AngleAxis(Zf(r,20,42),Quaternion.AngleAxis(k*60+Zf(r,-15,15),ende)*q)*ende;
       b.Band(1,spitze,d,Zf(r,.28f,.4f),.032f,4,Zf(r,.8f,1.4f),.01f,0,.6f,Vector3.down);
     }
     b.Band(1,spitze,ende,Zf(r,.26f,.34f),.03f,4,.5f,.01f,0,.6f,Vector3.down);
   }
   b.Kegel(2,Vector3.zero,.17f,.13f,8,.55f);
   return b.Fertig("Schilfbusch "+seed,meshe);
 }
 // Sedge: dense low tuft of narrow arching blades, a few brown-gold seed spikes.
 Mesh SeggenForm(int seed){
   var r=new System.Random(seed*104729+5);var b=new Bau(4);int nb=13+seed*3;
   for(int i=0;i<nb;i++){
     int sub=seed>=1&&r.NextDouble()<.25f*seed?3:0;
     b.Band(sub,new Vector3(Zf(r,-.08f,.08f),0,Zf(r,-.08f,.08f)),Neig(Zf(r,12,55),Zf(r,0,6.283f)),Zf(r,.5f,.9f),Zf(r,.024f,.036f),5,Zf(r,1.3f,2.2f),.01f,Zf(r,-40,40),1f,Vector3.down);
   }
   for(int h=0;h<2+seed;h++){
     b.Band(0,new Vector3(Zf(r,-.05f,.05f),0,Zf(r,-.05f,.05f)),Neig(Zf(r,3,14),Zf(r,0,6.283f)),Zf(r,.8f,1.05f),.009f,4,.5f,.008f,0,.2f,Vector3.down);
     var s=b.Spitze;var e=b.Ende;
     b.Band(1,s,e,.12f,.022f,2,0,.02f,0,.5f,Vector3.down);
     for(int k=0;k<2;k++)b.Band(1,s-e*.03f,Quaternion.AngleAxis(Zf(r,25,45),Vector3.Cross(e,Vector3.right+Vector3.forward*k))*e,.08f,.018f,2,.3f,.015f,0,.5f,Vector3.down);
   }
   b.Kegel(2,Vector3.zero,.13f,.09f,8,.6f);
   return b.Fertig("Seggenhorst "+seed,meshe);
 }
 // Floating leaf: notched disc, cupped, wavy rim, raised radial veins; optional cream flower with yellow centre.
 Mesh SchwimmForm(int seed,bool bluete){
   var r=new System.Random(seed*65537+3);var b=new Bau(3);float rad=Zf(r,.26f,.34f),schlitz=Zf(r,.35f,.55f);int na=24,nr=5,adern=9+seed%3;
   var g=new Vector3[nr+1,na+1];float ph=Zf(r,0,6.283f);
   for(int i=0;i<=nr;i++)for(int j=0;j<=na;j++){
     float u=(float)i/nr,a=schlitz*.5f+j*(6.2831853f-schlitz)/na;float rr=rad*u*(1+.05f*Mathf.Sin(a*7+ph)*u);
     float f=Mathf.Repeat(a*adern/6.2831853f,1);f=Mathf.Min(f,1-f);float ader=Mathf.Clamp01(1-f*9)*.008f*u;
     g[i,j]=new Vector3(Mathf.Cos(a)*rr,.02f*u*u+ader+.004f*Mathf.Sin(a*3+ph)*u,Mathf.Sin(a)*rr);
   }
   b.Flaeche(0,g);
   if(bluete){
     var c=new Vector3(-rad*1.15f,.012f,rad*.2f);
     for(int k=0;k<8;k++)b.Band(1,c,Neig(Zf(r,55,70),k*.785f+Zf(r,-.1f,.1f)),.1f,.024f,3,.7f,.01f,0,.7f,Vector3.down);
     for(int k=0;k<5;k++)b.Band(1,c+Vector3.up*.006f,Neig(Zf(r,25,35),k*1.257f+.3f),.075f,.02f,3,.4f,.01f,0,.7f,Vector3.down);
     b.Kegel(2,c,.022f,.03f,6,.5f);
   }
   return b.Fertig("Schwimmblatt "+seed+(bluete?" mit Blüte":""),meshe);
 }
 // Hornwort: forked shoots with whorls of fine needles.
 Mesh HornForm(int seed){
   var r=new System.Random(seed*15485863+7);var b=new Bau(1);
   for(int s=0;s<3;s++)Horn(b,r,Vector3.zero+new Vector3(Zf(r,-.05f,.05f),0,Zf(r,-.05f,.05f)),Neig(Zf(r,5,22),Zf(r,0,6.283f)),.3f,2);
   return b.Fertig("Hornblatt "+seed,meshe);
 }
 void Horn(Bau b,System.Random r,Vector3 fuss,Vector3 dir,float laenge,int tiefe){
   var pfad=new List<Vector3>();var rich=new List<Vector3>();
   b.Band(0,fuss,dir,laenge,.008f,4,Zf(r,-.2f,.2f),.004f,0,.1f,Vector3.up,pfad,rich);
   var s=b.Spitze;var e=b.Ende;
   for(int i=1;i<pfad.Count;i++){
     var ax=Vector3.Cross(rich[i],Vector3.right);if(ax.sqrMagnitude<.01f)ax=Vector3.forward;ax.Normalize();
     for(int k=0;k<3;k++)b.Band(0,pfad[i],Quaternion.AngleAxis(k*120+i*40,rich[i])*(Quaternion.AngleAxis(55,ax)*rich[i]),Zf(r,.09f,.12f),.007f,2,.3f,.003f,0,.7f,Vector3.down);
   }
   if(tiefe<=0)return;
   var q=Vector3.Cross(e,Vector3.right);if(q.sqrMagnitude<.01f)q=Vector3.forward;q.Normalize();
   float turn=Zf(r,0,360);
   for(int k=0;k<2;k++)Horn(b,r,s,Quaternion.AngleAxis(k==0?32:-32,Quaternion.AngleAxis(turn,e)*q)*e,laenge*.8f,tiefe-1);
 }
 // Same validity rules as the original grid scan, shared by both placement passes.
 bool Uferprobe(Vector2 q,Hain hain,out float tiefe,out LebensraumWert v,out float neigung){
   neigung=0;v=default;tiefe=Wasserreise.Tiefe(f.g,q);
   float ufer=f.g.GrundHoehe(q)-Wasserreise.Stand(f.g,q);
   if(tiefe<=.025f&&(Wasserreise.Rand(q)<-.5f||ufer<0||ufer>.25f))return false;
   v=f.Biotop.Ort(q);float dx=(f.g.GrundHoehe(q+Vector2.right*.35f)-f.g.GrundHoehe(q-Vector2.right*.35f))/.7f;
   float dz=(f.g.GrundHoehe(q+Vector2.up*.35f)-f.g.GrundHoehe(q-Vector2.up*.35f))/.7f;neigung=Mathf.Sqrt(dx*dx+dz*dz);
   return !(v.Fels>.52f||neigung>.48f||hain!=null&&hain.FelsNahe(q,.22f)||!f.g.Frei(q,.16f,f.Offen,true));
 }
 bool Abstand(Vector2 q,float r){float r2=r*r;foreach(var s in Standorte)if((s.Ort-q).sqrMagnitude<r2)return false;return true;}
 // Second pass: finer jittered cells, clump noise leaves breathing gaps; west bank gets more attempts.
 void Zweitlauf(Hain hain,Mesh[] schilf,Mesh[] segge,Mesh[] blatt,Mesh[] horn,Material[] mS,Material[] mG,Material[] mB,Material[] mH){
   for(int iz=0;iz<60;iz++)for(int ix=0;ix<60;ix++){
     int hash=unchecked((ix*83492791)^(iz*19349663)^(ix*iz*668265263));
     var rnd=new System.Random(hash);
     var q=new Vector2(58+(ix+(float)rnd.NextDouble())*.58f,47+(iz+(float)rnd.NextDouble())*.58f);
     bool west=q.x>=62&&q.x<=71&&q.y>=59&&q.y<=73;
     float n1=Mathf.PerlinNoise(q.x*.31f+7.3f,q.y*.31f+3.1f),n2=Mathf.PerlinNoise(q.x*.27f+41f,q.y*.27f+19f),n3=Mathf.PerlinNoise(q.x*.35f+83f,q.y*.35f+5f);
     float tiefe0=Wasserreise.Tiefe(f.g,q);
     bool wSchilf=tiefe0<=.48f&&n1>(west?.42f:.5f)&&Schilf<90,wSegge=tiefe0<=.35f&&n2>(west?.44f:.52f)&&Seggen<60;
     bool wBlatt=tiefe0>=.35f&&tiefe0<=1.15f&&n3>.55f&&Blaetter<36,wHorn=tiefe0>=.45f&&tiefe0<=1.5f&&n3<.45f&&Unterwasser<45;
     if(!(wSchilf||wSegge||wBlatt||wHorn))continue;
     if(!Uferprobe(q,hain,out float tiefe,out var v,out float neigung))continue;
     float j=(float)rnd.NextDouble(),gr=(float)rnd.NextDouble();int form=rnd.Next(1000);
     Vector3 pos=new Vector3(q.x,f.g.GrundHoehe(q)-.015f,-q.y);
     if(wSchilf&&j<.62f&&Abstand(q,.36f)){Setze(schilf[form%schilf.Length],mS,pos,q,0,"pflanze.phragmites_australis",tiefe,v,neigung,gr,.85f+.5f*gr);Schilf++;}
     else if(wSegge&&j>=.62f&&j<.9f&&Abstand(q,.3f)){Setze(segge[form%segge.Length],mG,pos,q,1,"pflanze.carex",tiefe,v,neigung,gr,.9f+.45f*gr);Seggen++;}
     else if(wBlatt&&Abstand(q,.6f)&&v.Licht>.35f&&f.Wasser.StromAmOrt(q).magnitude<.3f){
       int fv=form%blatt.Length;Setze(blatt[fv],mB,new Vector3(q.x,Wasserreise.Stand(f.g,q)+.014f,-q.y),q,2,null,tiefe,v,neigung,gr,.9f+.4f*gr);Blaetter++;
     }
     else if(wHorn&&Abstand(q,.45f)){
       Setze(horn[form%horn.Length],mH,pos,q,3,null,tiefe,v,neigung,gr,Mathf.Clamp(tiefe*.9f/.7f,.7f,1.5f));Unterwasser++;
     }
   }
 }
}
}
