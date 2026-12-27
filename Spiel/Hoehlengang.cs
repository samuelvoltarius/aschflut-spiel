using System;
using System.Collections.Generic;
using UnityEngine;
namespace Aschflut {
// Self-contained procedural cave passages (not yet wired into the demo).
// Local frame: (x,y) = map (east,south); daylight mouth at (0,0), interior toward +y; y<0 is the open apron.
// Scene position = (x,height,-y), the same mirroring as Gebiet.Szene. Every query takes world map
// coordinates (local + Ursprung) and every height is absolute.
// One field drives everything: the smooth distance field Feld (<0 = void), floor by weighted path
// heights, ceiling = floor + Hc*sqrt(-Feld/Wand), so walls close exactly where floor meets ceiling.
// Integration:
//   var h=new Hoehlengang("hohl-c24-tief",HoehlenTyp.Tief,seed,gelaende.Hoehe(eingang),eingang);
//   float y=h.Boden(p); bool ok=h.Begehbar(p); Vector2 neu=h.Begrenze(alt,ziel);
//   HoehlenOrt o=h.Abfrage(p); // Boden/Decke/Oberflaeche/Tiefe/Lichtweg/Licht/Seitengang/Kammer
//   Mesh m=h.Netz(spielerWelt,40f).ToMesh(); // Szene-Koordinaten, gleiche Gitterkanten je Ausschnitt
//   HoehlenBefund b=h.Pruefen(); // statische Gegenprobe, Text in b.Text
public enum HoehlenTyp{Block,Tief,Tiefste}
public struct HoehlenMund{public Vector2 Mitte;public float Radius,Boden;}
public struct HoehlenOrt{
 public bool Aussen,Innen,Offen,Kammer,Seitengang;
 public float Boden,Decke,Oberflaeche,Tiefe,Lichtraum,Wandabstand,Gefaelle,Lichtweg,Licht;
 public int Ast;
}
public sealed partial class Hoehlengang{
 public const float Figur=1.9f,Kamera=2.6f,Koerper=.45f;
 const float Blend=3.5f,Wand=.7f,Lichtlaenge=14f,KammerRadius=3.6f;
 struct Knoten{public Vector2 p;public float dz,r,hc;public int ast;public bool oeff;}
 struct Kante{public int a,b,ast;public float l;}
 readonly List<Knoten> kn=new List<Knoten>();
 readonly List<Kante> ka=new List<Kante>();
 float[] lw,ld;
 uint zs;
 public readonly string Kennung;
 public readonly HoehlenTyp Typ;
 public readonly int Seed;
 public readonly float Eingangshoehe,Fassade;
 public readonly Vector2 Ursprung;
 public Rect Grenze{get;private set;}
 public float Reichweite{get;private set;}
 public float MaxTiefe{get;private set;}
 public HoehlenMund[] Muender{get;private set;}
 public int Knotenzahl{get{return kn.Count;}}
 public int Kantenzahl{get{return ka.Count;}}
 public int Ringe{get{return ka.Count-kn.Count+1;}}
 public Hoehlengang(string kennung,HoehlenTyp typ,int seed,float eingangshoehe,Vector2 ursprung=default(Vector2)){
   if(string.IsNullOrEmpty(kennung))throw new ArgumentException("Höhlenkennung fehlt");
   Kennung=kennung;Typ=typ;Seed=seed;Eingangshoehe=eingangshoehe;Ursprung=ursprung;
   zs=unchecked((uint)seed*2654435761u^0x9E3779B9u);if(zs==0)zs=1;
   switch(typ){
     case HoehlenTyp.Block:Fassade=7f;BauBlock();break;
     case HoehlenTyp.Tief:Fassade=9f;BauTief();break;
     default:Fassade=10f;BauTiefste();break;
   }
   Fertig();
 }
 public static Vector3 Szene(Vector2 welt,float hoehe){return new Vector3(welt.x,hoehe,-welt.y);}
 public Vector2 Lokal(Vector2 welt){return welt-Ursprung;}
 public Vector2 Knotenpunkt(int i){return kn[i].p+Ursprung;}
 public void KanteVonBis(int i,out int a,out int b){a=ka[i].a;b=ka[i].b;}

 // ---- graph construction ----
 float F(){unchecked{zs^=zs<<13;zs^=zs>>17;zs^=zs<<5;}return(zs&0xFFFFFF)/16777216f;}
 int N(float x,float y,float dz,float r,float hc,int ast,bool oeff=false){
   float jx=0,jy=0,jz=0,jr=1;
   if(kn.Count>0){jx=(F()*2-1)*.9f;jy=(F()*2-1)*.9f;jz=(F()*2-1)*.25f;jr=.94f+.12f*F();}
   kn.Add(new Knoten{p=new Vector2(x+jx,y+jy),dz=dz+jz,r=r*jr,hc=hc,ast=ast,oeff=oeff});
   return kn.Count-1;
 }
 void K(int a,int b,int ast){ka.Add(new Kante{a=a,b=b,ast=ast,l=(kn[a].p-kn[b].p).magnitude});}
 // short block cave under wedged boulders: ~28 m, squeeze, two side chambers
 void BauBlock(){
   int a=N(0,0,0,3f,4.6f,0),b=N(1.5f,7,-1.2f,2.4f,4.2f,0),c=N(1,15,-2.6f,4f,4.8f,0),d=N(3.5f,21,-4.2f,1.9f,4f,0),e=N(2,27,-5f,4f,4.8f,0);
   int s1=N(-12,9,-2.4f,3.9f,4.6f,1),s2=N(10,18,-4.8f,3.4f,4.4f,2);
   K(a,b,0);K(b,c,0);K(c,d,0);K(d,e,0);K(b,s1,1);K(d,s2,2);
 }
 // ~100 m passage: two separate side chambers at different depths and a dead-end stub
 void BauTief(){
   int n0=N(0,0,0,3.4f,5f,0),n1=N(2,12,-2f,2.8f,4.6f,0),n2=N(-3,26,-5f,3.2f,5f,0),n3=N(-6,40,-8.5f,2.6f,4.4f,0),
     n4=N(2,52,-11.5f,3f,4.8f,0),n5=N(10,64,-14.5f,2.6f,4.4f,0),n6=N(8,78,-18f,3.4f,5.4f,0),n7=N(14,90,-21f,4.6f,6f,0);
   int s8=N(-20,44,-9.5f,2.4f,4.4f,1),s9=N(-30,50,-11f,4.2f,5.6f,1),s10=N(24,60,-15.5f,2.3f,4.2f,2),s11=N(34,68,-18f,4f,5.4f,2),s12=N(-11,62,-13f,2.2f,4.2f,3);
   K(n0,n1,0);K(n1,n2,0);K(n2,n3,0);K(n3,n4,0);K(n4,n5,0);K(n5,n6,0);K(n6,n7,0);
   K(n3,s8,1);K(s8,s9,1);K(n5,s10,2);K(s10,s11,2);K(n4,s12,3);
 }
 // >160 m: ring around an island, climbing side passage to a second opening, deep side chamber
 void BauTiefste(){
   int n0=N(0,0,0,3.5f,5.2f,0),n1=N(-3,14,-2.5f,3f,5f,0),n2=N(3,28,-6f,3.4f,5.4f,0),n3=N(-2,42,-10f,2.8f,4.8f,0);
   int w4=N(-14,52,-12.5f,2.4f,4.4f,1),w5=N(-16,66,-15.5f,2.6f,4.6f,1),w6=N(-6,78,-19f,2.4f,4.4f,1);
   int e7=N(10,50,-12f,2.5f,4.4f,2),e8=N(14,64,-14.5f,2.8f,4.8f,2),e9=N(8,76,-18.5f,2.4f,4.4f,2);
   int n10=N(0,90,-22f,3.2f,5.2f,0),n11=N(6,105,-25f,3f,5f,0),n12=N(-4,121,-28.5f,3.4f,5.4f,0),n13=N(4,137,-32f,3.4f,5.6f,0),
     n14=N(-2,153,-35f,3.2f,5.2f,0),n15=N(6,168,-38f,4.8f,6.4f,0);
   int k16=N(17,34,-2f,2.6f,4.4f,3),k17=N(28,44,2f,2.6f,4.4f,3),k18=N(30,58,5f,3f,4.6f,3,true),c19=N(-22,128,-30f,4f,5.4f,4);
   K(n0,n1,0);K(n1,n2,0);K(n2,n3,0);
   K(n3,w4,1);K(w4,w5,1);K(w5,w6,1);K(w6,n10,1);
   K(n3,e7,2);K(e7,e8,2);K(e8,e9,2);K(e9,n10,2);
   K(n10,n11,0);K(n11,n12,0);K(n12,n13,0);K(n13,n14,0);K(n14,n15,0);
   K(n2,k16,3);K(k16,k17,3);K(k17,k18,3);K(n12,c19,4);
 }
 float[] Distanzen(bool mitOeffnung){
   var d=new float[kn.Count];
   for(int i=0;i<d.Length;i++)d[i]=(i==0||(mitOeffnung&&kn[i].oeff))?0:1e9f;
   for(int k=0;k<kn.Count;k++)foreach(var e in ka){
     d[e.b]=Mathf.Min(d[e.b],d[e.a]+e.l);d[e.a]=Mathf.Min(d[e.a],d[e.b]+e.l);
   }
   return d;
 }
 // Node depths are relaxed so the weighted floor blend never mixes branches with very different heights:
 // graph neighbours may differ by at most .3 m per metre, other nearby nodes (overlapping blend zones) by .1 m per metre.
 void Glaetten(){
   int n=kn.Count;var nb=new bool[n,n];
   foreach(var e in ka){nb[e.a,e.b]=true;nb[e.b,e.a]=true;}
   for(int it=0;it<48;it++){
     bool geaendert=false;
     for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
       float D=(kn[i].p-kn[j].p).magnitude;
       if(!nb[i,j]&&D>kn[i].r+kn[j].r+2*Blend)continue;
       float dd=kn[i].dz-kn[j].dz,ex=Mathf.Abs(dd)-(nb[i,j]?.3f:.1f)*D;
       if(ex<=1e-4f)continue;
       float s=dd>0?1:-1,vi=i==0?0:(j==0?1:.5f),vj=j==0?0:(i==0?1:.5f);
       var a=kn[i];a.dz-=s*ex*vi;kn[i]=a;
       var b=kn[j];b.dz+=s*ex*vj;kn[j]=b;
       geaendert=true;
     }
     if(!geaendert)break;
   }
 }
 void Fertig(){
   Glaetten();
   lw=Distanzen(true);ld=Distanzen(false);
   float x0=1e9f,x1=-1e9f,y1=0,tief=0;
   var mu=new List<HoehlenMund>();
   for(int i=0;i<kn.Count;i++){
     var n=kn[i];
     x0=Mathf.Min(x0,n.p.x-n.r*1.3f-3);x1=Mathf.Max(x1,n.p.x+n.r*1.3f+3);y1=Mathf.Max(y1,n.p.y+n.r*1.3f+3);
     tief=Mathf.Min(tief,n.dz);Reichweite=Mathf.Max(Reichweite,ld[i]);
     if(i==0||n.oeff)mu.Add(new HoehlenMund{Mitte=n.p+Ursprung,Radius=n.r,Boden=Eingangshoehe+n.dz});
   }
   Grenze=new Rect(x0,-6,x1-x0,y1+6);MaxTiefe=-tief;Muender=mu.ToArray();
 }

 // ---- fields ----
 static float Glatt(float a,float b,float x){float t=Mathf.Clamp01((x-a)/(b-a));return t*t*(3-2*t);}
 static float Mix(float a,float b,float k){float h=Mathf.Max(k-Mathf.Abs(a-b),0)/k;return Mathf.Min(a,b)-h*h*k*.25f;}
 static float Hs(int x,int y,int s){
   unchecked{uint h=(uint)(x*374761393+y*668265263+s*1274126177);h=(h^(h>>13))*1274126177u;return((h^(h>>16))&0xFFFFFF)/16777216f;}
 }
 // smooth value noise in -1..1
 float R(float x,float y,int k){
   int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y),s=Seed+k;
   float fx=x-ix,fy=y-iy;fx*=fx*(3-2*fx);fy*=fy*(3-2*fy);
   return 2*Mathf.Lerp(Mathf.Lerp(Hs(ix,iy,s),Hs(ix+1,iy,s),fx),Mathf.Lerp(Hs(ix,iy+1,s),Hs(ix+1,iy+1,s),fx),fy)-1;
 }
 float Proj(int i,Vector2 q,out float d){
   var k=ka[i];Vector2 a=kn[k.a].p,ab=kn[k.b].p-a;
   float l=ab.sqrMagnitude,t=l<1e-6f?0:Mathf.Clamp01(Vector2.Dot(q-a,ab)/l);
   d=(q-(a+ab*t)).magnitude;return t;
 }
 // signed distance to rock, <0 inside the void; irregular silhouette from noise on the radii
 float FeldQ(Vector2 q){
   float m=1+.16f*R(q.x*.21f,q.y*.21f,11),a=.3f*R(q.x*.8f,q.y*.8f,23),f=0;
   for(int i=0;i<ka.Count;i++){
     float t=Proj(i,q,out float d),e=d-(Mathf.Lerp(kn[ka[i].a].r,kn[ka[i].b].r,t)*m+a);
     f=i==0?e:Mix(f,e,1f);
   }
   return f;
 }
 // path-weighted floor, ceiling height, light path; weights are continuous so junctions have no seams
 float Messe(Vector2 q,out float hc,out float lweg,out int ast,out float rb){
   float emin=1e6f,bt=0;int bi=0;
   for(int i=0;i<ka.Count;i++){
     float t=Proj(i,q,out float d),e=d-Mathf.Lerp(kn[ka[i].a].r,kn[ka[i].b].r,t);
     if(e<emin){emin=e;bi=i;bt=t;}
   }
   float sw=0,sz=0,sh=0,sl=0;
   for(int i=0;i<ka.Count;i++){
     var k=ka[i];Knoten na=kn[k.a],nb=kn[k.b];
     float t=Proj(i,q,out float d),r=Mathf.Lerp(na.r,nb.r,t),w=Mathf.Clamp01(1-(d-r-emin)/Blend);
     w*=w;if(w<=0)continue;
     float u=Mathf.Clamp01(d/r);
     sw+=w;sz+=w*(Mathf.Lerp(na.dz,nb.dz,t)+.2f*u*u);sh+=w*Mathf.Lerp(na.hc,nb.hc,t);
     sl+=w*(Mathf.Min(lw[k.a]+t*k.l,lw[k.b]+(1-t)*k.l)+d);
   }
   hc=sh/sw;lweg=sl/sw;ast=ka[bi].ast;
   rb=Mathf.Lerp(kn[ka[bi].a].r,kn[ka[bi].b].r,bt);
   return Eingangshoehe+sz/sw;
 }
 float BodenQ(Vector2 q,out float hc,out float lweg,out int ast,out float rb){
   q.y=Mathf.Max(q.y,0);
   float b=Messe(q,out hc,out lweg,out ast,out rb);
   return b+.15f*R(q.x*.15f,q.y*.15f,31)*Mathf.Clamp01(q.y/8f);
 }
 float BodenQ(Vector2 q){return BodenQ(q,out _,out _,out _,out _);}
 // surface above the cave: rock face at the mouth, hollows at second openings; w = opening weight
 float Oben(Vector2 q,out float w){
   float s=Eingangshoehe+Fassade+.04f*q.y+.35f*R(q.x*.12f,q.y*.12f,7);w=0;
   for(int i=0;i<kn.Count;i++){
     if(!kn[i].oeff)continue;
     float v=1-Glatt(kn[i].r+2,kn[i].r+12,(q-kn[i].p).magnitude);
     w=Mathf.Max(w,v);s=Mathf.Lerp(s,Eingangshoehe+kn[i].dz+3.6f,v);
   }
   return s;
 }
 float Himmel(Vector2 q,float boden,float feld,float hc,out float ober,out bool offen){
   ober=Oben(q,out float w);
   float s=Mathf.Clamp01(-feld/Wand);
   float h=Mathf.Lerp(hc,Mathf.Max(ober-boden,Kamera+.2f),w)*(1+.12f*(1-w)*R(q.x*.5f,q.y*.5f,41))*Mathf.Sqrt(s);
   // partial blend must never lift the ceiling through the surface (hc may exceed surface-floor near openings)
   h=Mathf.Min(h,w<.999f?ober-boden-.01f:Mathf.Max(ober-boden,Kamera+.2f));
   offen=w>=.999f&&s>=1;
   return boden+h;
 }
 // all field values at one local point (y already >=0)
 void Punkt(Vector2 q,out float feld,out float boden,out float decke,out bool offen){
   q.y=Mathf.Max(q.y,0);
   feld=FeldQ(q);boden=BodenQ(q,out float hc,out _,out _,out _);
   decke=Himmel(q,boden,feld,hc,out _,out offen);
 }
 float Steig(Vector2 q){
   const float e=.3f;
   float gx=(BodenQ(q+new Vector2(e,0))-BodenQ(q-new Vector2(e,0)))/(2*e),gy=(BodenQ(q+new Vector2(0,e))-BodenQ(q-new Vector2(0,e)))/(2*e);
   return Mathf.Sqrt(gx*gx+gy*gy);
 }
 HoehlenOrt Eval(Vector2 p){
   var o=new HoehlenOrt{Aussen=p.y<0};
   var q=new Vector2(p.x,Mathf.Max(p.y,0));
   float f=FeldQ(q),b=BodenQ(q,out float hc,out float lweg,out int ast,out float rb);
   o.Boden=b;o.Ast=ast;o.Seitengang=ast>0;o.Kammer=rb>=KammerRadius;o.Wandabstand=-f;o.Gefaelle=Steig(q);
   if(o.Aussen){
     o.Oberflaeche=Eingangshoehe;o.Decke=Eingangshoehe+2*Fassade;o.Offen=true;o.Lichtweg=0;o.Licht=1;
   }else{
     o.Decke=Himmel(q,b,f,hc,out o.Oberflaeche,out bool offen);o.Offen=offen;o.Innen=f<0;
     o.Lichtweg=lweg;o.Licht=Mathf.Exp(-lweg/Lichtlaenge);
   }
   o.Lichtraum=o.Decke-b;o.Tiefe=o.Oberflaeche-b;
   return o;
 }

 // ---- public queries (world map coordinates) ----
 public HoehlenOrt Abfrage(Vector2 welt){return Eval(welt-Ursprung);}
 public float Boden(Vector2 welt){return BodenQ(welt-Ursprung);}
 public float Decke(Vector2 welt){return Eval(welt-Ursprung).Decke;}
 public float Oberflaeche(Vector2 welt){return Eval(welt-Ursprung).Oberflaeche;}
 public float Tiefe(Vector2 welt){return Eval(welt-Ursprung).Tiefe;}
 public float Lichtweg(Vector2 welt){return Eval(welt-Ursprung).Lichtweg;}
 public float Licht(Vector2 welt){return Eval(welt-Ursprung).Licht;}
 public bool Seitengang(Vector2 welt){return Eval(welt-Ursprung).Seitengang;}
 public bool InGebiet(Vector2 welt){return Grenze.Contains(welt-Ursprung);}
 public Vector2 InsGebiet(Vector2 welt){
   var p=welt-Ursprung;
   return new Vector2(Mathf.Clamp(p.x,Grenze.xMin,Grenze.xMax),Mathf.Clamp(p.y,Grenze.yMin,Grenze.yMax))+Ursprung;
 }
 // standable: body circle fits the walls, figure plus shoulder camera fit under the ceiling, inside the area
 public bool Begehbar(Vector2 welt,float radius=Koerper){return BegehbarQ(welt-Ursprung,radius);}
 bool BegehbarQ(Vector2 p,float radius){
   if(!Grenze.Contains(p))return false;
   var o=Eval(p);
   return o.Wandabstand>=radius&&o.Lichtraum>=Kamera;
 }
 // collision step: full move, else slide along x or y, else stay
 public Vector2 Begrenze(Vector2 von,Vector2 nach,float radius=Koerper){
   if(Begehbar(nach,radius))return nach;
   var sx=new Vector2(nach.x,von.y);if(Begehbar(sx,radius))return sx;
   var sy=new Vector2(von.x,nach.y);if(Begehbar(sy,radius))return sy;
   return von;
 }
 // camera ray stays inside the void between floor and ceiling (0.25 m steps)
 public bool SichtFrei(Vector2 a,float ha,Vector2 b,float hb){
   int n=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude/.25f));
   for(int i=0;i<=n;i++){
     float t=(float)i/n,h=Mathf.Lerp(ha,hb,t);
     var o=Eval(Vector2.Lerp(a,b,t)-Ursprung);
     if(o.Aussen)continue;
     if(!o.Innen||h<o.Boden+.05f||h>o.Decke-.05f)return false;
   }
   return true;
 }
 // shortest graph route (also the way back: swap the arguments); polyline in world coordinates
 public List<Vector2> Weg(Vector2 von,Vector2 nach){
   int i=Naechster(von-Ursprung),j=Naechster(nach-Ursprung);
   var d=new float[kn.Count];var vor=new int[kn.Count];
   for(int k=0;k<d.Length;k++){d[k]=k==i?0:1e9f;vor[k]=-1;}
   for(int k=0;k<kn.Count;k++)foreach(var e in ka){
     if(d[e.a]+e.l<d[e.b]){d[e.b]=d[e.a]+e.l;vor[e.b]=e.a;}
     if(d[e.b]+e.l<d[e.a]){d[e.a]=d[e.b]+e.l;vor[e.a]=e.b;}
   }
   var r=new List<Vector2>();
   for(int k=j;k>=0;k=vor[k])r.Add(kn[k].p+Ursprung);
   r.Reverse();r.Insert(0,von);r.Add(nach);
   return r;
 }
 int Naechster(Vector2 p){
   int b=0;float bd=1e9f;
   for(int i=0;i<kn.Count;i++){float d=(kn[i].p-p).sqrMagnitude;if(d<bd){bd=d;b=i;}}
   return b;
 }
}
}
