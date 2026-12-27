using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Aschflut {
// Cave hydrology (not yet wired into the demo): one cistern per graph node, passages as sills.
// Volumes come from the real void cells (floor/ceiling of Hoehlengang), sills from the floor between the lowest points of two
// nodes, widths from the wall distance. Rain in mm/h, time in s; fixed internal step plus a stored remainder, so the result
// does not depend on the frame rate and never on real time. Parameters are fictional.
// Inputs: open catchment at the mouths and shafts (fast), soil water above the rock (finite store, delayed).
// Exchange only over a sill with a real head difference (also backwater). Lower outlets (ponors) at local minima,
// surface exit at the mouths. Every volume ends in a store or a ledger entry.
//   var w=new Hoehlenwasser(gang); w.Voran(dt,regenMmH); float t=w.Tauchtiefe(pos); string s=w.Speichern(); w.Laden(s);
//   HoehlenWasserBefund b=Hoehlenwasser.Simulieren(); // static check, text in b.Text
public enum HoehlenWarnung{Keine,Nass,Steigend,Gefahr,Lebensgefahr}
public sealed class HoehlenWasserParameter{
 public float Zelle=1f,Takt=.25f,Abflussbeiwert=.6f,HinterlandMund=2000f,HinterlandSchacht=4000f;
 public float BodenSpeicher=.06f,BodenZeit=2400f,PonorFlaeche=.004f,PonorSockel=.05f,EinzugRadius=12f,Wirkungsgrad=.6f;
 public float NaesseZeit=1800f,MaxRegen=500f,RateWarn=3e-5f,Vorlauf=600f;
}
public struct HoehlenWasserBilanz{
 public double Regen,Einspeisung,InHoehle,InBoden,Austritt,BodenUeberlauf,Auslass,Fehler,Zeit;
 public bool Ok;
}
public struct HoehlenWasserKnoten{
 public Vector2 Lage;
 public float Flaeche,Boden,Decke,Kapazitaet,Volumen,Pegel,Tiefe,FreieLuft,Restsee,Marke,Bodenwasser;
 public bool Voll,Lufttasche,Muendung,Auslass;
}
public sealed partial class Hoehlenwasser{
 public const int Version=1;
 public const float Kein=-1e9f;
 const double G=9.81,Dichte=1000;
 public readonly Hoehlengang Gang;
 public readonly HoehlenWasserParameter P;
 public readonly int Knoten,Kanten;
 // fixed geometry
 Vector2[] np,lage,senke;float[] nr,zmin,zmax;bool[] nm;
 double[] flaeche,kap,soilArea,soilMax,fastArea,ponorH,spillH,spillB,sill,soffit,ebr,elen;
 double[][] th,tv;
 bool[] ponor;
 int[] ea,eb,zk;
 float gx0,gy0;int gnx,gny;
 uint geoHash;
 // state
 double[] V,S,marke,seit,dV,Q,kv,ponorQ,spillQ,v0;
 double zeit,rest,lRegen,lEin,lAustritt,lBoden,lAuslass;
 long schritte;

 public Hoehlenwasser(Hoehlengang gang,HoehlenWasserParameter p=null){
   if(gang==null)throw new ArgumentNullException("gang");
   Gang=gang;P=p??new HoehlenWasserParameter();
   if(!(P.Zelle>0)||!(P.Takt>0)||!(P.BodenZeit>0))throw new ArgumentException("Parameter ungueltig");
   Knoten=gang.Knotenzahl;Kanten=gang.Kantenzahl;
   Baue();
   V=new double[Knoten];S=new double[Knoten];marke=new double[Knoten];seit=new double[Knoten];dV=new double[Knoten];
   ponorQ=new double[Knoten];spillQ=new double[Knoten];v0=new double[Knoten];
   Q=new double[Kanten];kv=new double[Kanten];
   Zuruecksetzen();
 }
 public void Zuruecksetzen(){
   for(int i=0;i<Knoten;i++){V[i]=0;S[i]=0;marke[i]=Kein;seit[i]=1e9;dV[i]=0;ponorQ[i]=0;spillQ[i]=0;}
   for(int e=0;e<Kanten;e++){Q[e]=0;kv[e]=0;}
   zeit=0;rest=0;schritte=0;lRegen=0;lEin=0;lAustritt=0;lBoden=0;lAuslass=0;
 }

 // ---- geometry ----
 static double Glatt(double a,double b,double x){double t=Math.Min(1,Math.Max(0,(x-a)/(b-a)));return t*t*(3-2*t);}
 static uint Fnv(uint h,long v){
   unchecked{for(int k=0;k<8;k++){h^=(uint)((v>>(8*k))&0xFF);h*=16777619u;}return h;}
 }
 int Naechster(Vector2 q){
   int b=0;float bd=float.MaxValue;
   for(int i=0;i<Knoten;i++){float d=(q-np[i]).magnitude/Mathf.Max(nr[i],.1f);if(d<bd){bd=d;b=i;}}
   return b;
 }
 void Baue(){
   var g=Gang.Grenze;float z=P.Zelle,fl=z*z;
   gx0=g.xMin;gy0=g.yMin;gnx=Mathf.Max(1,Mathf.CeilToInt(g.width/z));gny=Mathf.Max(1,Mathf.CeilToInt(g.height/z));
   zk=new int[gnx*gny];
   np=new Vector2[Knoten];nr=new float[Knoten];nm=new bool[Knoten];
   for(int i=0;i<Knoten;i++)Gang.WKnoten(i,out np[i],out nr[i],out nm[i]);
   var cb=new List<float>[Knoten];var cd=new List<float>[Knoten];
   zmin=new float[Knoten];zmax=new float[Knoten];senke=new Vector2[Knoten];lage=new Vector2[Knoten];
   flaeche=new double[Knoten];soilArea=new double[Knoten];fastArea=new double[Knoten];
   var sxy=new Vector2[Knoten];var cnt=new int[Knoten];var offenMin=new float[Knoten];
   for(int i=0;i<Knoten;i++){
     cb[i]=new List<float>();cd[i]=new List<float>();zmin[i]=float.MaxValue;zmax[i]=float.MinValue;offenMin[i]=float.PositiveInfinity;
   }
   float lipMin=float.MaxValue;int lipN=0;
   for(int j=0;j<gny;j++)for(int i=0;i<gnx;i++){
     var q=new Vector2(gx0+(i+.5f)*z,gy0+(j+.5f)*z);
     zk[i+j*gnx]=-1;
     if(q.y<0){
       // open apron in front of the mouth drains into it
       if((q-np[0]).magnitude<=nr[0]+P.EinzugRadius)fastArea[0]+=fl;
       continue;
     }
     Gang.WZelle(q,out bool innen,out bool offen,out float bo,out float de,out _);
     int k=Naechster(q);
     double wf=0;int wm=-1;
     for(int m=1;m<Knoten;m++){
       if(!nm[m])continue;
       double wgt=1-Glatt(nr[m]+2,nr[m]+12,(q-np[m]).magnitude);
       if(wgt>wf){wf=wgt;wm=m;}
     }
     if(wm>=0)fastArea[wm]+=fl*wf;
     soilArea[k]+=fl*(1-wf);
     if(!innen)continue;
     if(de<bo+.001f)de=bo+.001f;
     zk[i+j*gnx]=k;
     cb[k].Add(bo);cd[k].Add(de);cnt[k]++;sxy[k]+=q;
     if(bo<zmin[k]){zmin[k]=bo;senke[k]=q;}
     if(de>zmax[k])zmax[k]=de;
     if(offen)offenMin[k]=Mathf.Min(offenMin[k],de);
     if(q.y<z){lipN++;lipMin=Mathf.Min(lipMin,bo);}
   }
   for(int i=0;i<Knoten;i++){
     if(cnt[i]==0){
       Gang.WZelle(np[i],out _,out _,out float bo,out float de,out _);
       if(de<bo+.5f)de=bo+.5f;
       cb[i].Add(bo);cd[i].Add(de);cnt[i]=1;sxy[i]=np[i];zmin[i]=bo;zmax[i]=de;senke[i]=np[i];
     }
     lage[i]=sxy[i]/cnt[i];flaeche[i]=cnt[i]*fl;
   }
   // passages: sill = highest floor on the line between the lowest points of both nodes, soffit = lowest ceiling there
   ea=new int[Kanten];eb=new int[Kanten];sill=new double[Kanten];soffit=new double[Kanten];ebr=new double[Kanten];elen=new double[Kanten];
   for(int e=0;e<Kanten;e++){
     Gang.WKante(e,out ea[e],out eb[e],out _);
     var A=senke[ea[e]];var B=senke[eb[e]];
     float len=(B-A).magnitude;int ns=Mathf.Max(2,Mathf.CeilToInt(len/.5f));
     double s=double.NegativeInfinity,so=double.PositiveInfinity,wmin=double.PositiveInfinity;
     for(int t=0;t<=ns;t++){
       Gang.WZelle(Vector2.Lerp(A,B,(float)t/ns),out bool innen,out _,out float bo,out float de,out float wand);
       s=Math.Max(s,bo);
       if(innen&&de>bo)so=Math.Min(so,de);
       wmin=Math.Min(wmin,Math.Max(wand,.3f));
     }
     sill[e]=s;soffit[e]=double.IsInfinity(so)?s+Hoehlengang.Kamera:Math.Max(so,s+.1);
     ebr[e]=Math.Min(12,Math.Max(.6,2*wmin));elen[e]=len;
   }
   // lower outlets at local floor minima; surface exit at mouth lip / shaft rim
   ponor=new bool[Knoten];ponorH=new double[Knoten];spillH=new double[Knoten];spillB=new double[Knoten];
   for(int i=0;i<Knoten;i++){
     bool lok=true;
     for(int e=0;e<Kanten;e++){
       if(ea[e]!=i&&eb[e]!=i)continue;
       int o=ea[e]==i?eb[e]:ea[e];
       if(zmin[o]<zmin[i]||(zmin[o]==zmin[i]&&o<i))lok=false;
     }
     ponor[i]=lok;ponorH[i]=zmin[i]+P.PonorSockel;
     spillH[i]=double.PositiveInfinity;spillB[i]=0;
     if(!nm[i])continue;
     if(i==0){spillH[i]=lipN>0?lipMin:zmax[i];spillB[i]=Math.Max(1,lipN*z);}
     else{spillH[i]=float.IsInfinity(offenMin[i])?zmax[i]:offenMin[i];spillB[i]=Math.Min(12,Math.Max(1,2*nr[i]));}
     fastArea[i]+=i==0?P.HinterlandMund:P.HinterlandSchacht;
   }
   // level-volume tables with exact values at all sills, outlets and the top
   th=new double[Knoten][];tv=new double[Knoten][];kap=new double[Knoten];soilMax=new double[Knoten];
   uint hs=2166136261u;
   for(int i=0;i<Knoten;i++){
     var L=new List<double>();const int nu=24;
     for(int u=0;u<=nu;u++)L.Add(zmin[i]+(double)(zmax[i]-zmin[i])*u/nu);
     for(int e=0;e<Kanten;e++)if(ea[e]==i||eb[e]==i)L.Add(sill[e]);
     L.Add(ponorH[i]);
     if(!double.IsInfinity(spillH[i]))L.Add(spillH[i]);
     L.Sort();
     var h=new List<double>();
     foreach(var x in L){
       double c=Math.Min(zmax[i],Math.Max(zmin[i],x));
       if(h.Count==0||c-h[h.Count-1]>1e-4)h.Add(c);
     }
     if(h.Count<2)h.Add(zmax[i]);else h[h.Count-1]=zmax[i];
     th[i]=h.ToArray();tv[i]=new double[h.Count];
     for(int k=0;k<h.Count;k++){
       double v=0;
       for(int c=0;c<cb[i].Count;c++){
         double d=h[k]-cb[i][c];
         if(d>0)v+=Math.Min(d,cd[i][c]-cb[i][c])*fl;
       }
       tv[i][k]=v;
     }
     kap[i]=tv[i][h.Count-1];soilMax[i]=soilArea[i]*P.BodenSpeicher;
     hs=Fnv(hs,(long)Math.Round(kap[i]));
   }
   hs=Fnv(hs,Knoten);hs=Fnv(hs,Kanten);
   geoHash=hs;
 }
 // level <-> volume (piecewise linear, monotone)
 double Hoehe(int i,double v){
   var h=th[i];var t=tv[i];int n=h.Length;
   if(v<=0)return h[0];
   if(v>=t[n-1])return h[n-1];
   int lo=0,hi=n-1;
   while(hi-lo>1){int m=(lo+hi)>>1;if(t[m]<=v)lo=m;else hi=m;}
   double d=t[hi]-t[lo];
   return d<=0?h[hi]:h[lo]+(h[hi]-h[lo])*(v-t[lo])/d;
 }
 double Vol(int i,double x){
   var h=th[i];var t=tv[i];int n=h.Length;
   if(x<=h[0])return 0;
   if(x>=h[n-1])return t[n-1];
   int lo=0,hi=n-1;
   while(hi-lo>1){int m=(lo+hi)>>1;if(h[m]<=x)lo=m;else hi=m;}
   return t[lo]+(t[hi]-t[lo])*(x-h[lo])/(h[hi]-h[lo]);
 }
 // water surface area at volume v (m2), for the rise rate
 double Spiegel(int i,double v){
   var h=th[i];var t=tv[i];int n=h.Length;
   int lo=0,hi=n-1;
   if(v>0&&v<t[n-1])while(hi-lo>1){int m=(lo+hi)>>1;if(t[m]<=v)lo=m;else hi=m;}
   else if(v>=t[n-1]){lo=n-2;hi=n-1;}
   else{lo=0;hi=1;}
   return Math.Max((t[hi]-t[lo])/(h[hi]-h[lo]),.5);
 }

 // ---- simulation ----
 // dt in s (<=0 or NaN = pause, state stays unchanged), rain in mm/h held constant over the call
 public void Voran(float dt,float regenMmH){
   if(!(dt>0)||float.IsInfinity(dt))return;
   double r=regenMmH;
   if(double.IsNaN(r)||r<0)r=0;
   r=Math.Min(r,P.MaxRegen);
   rest+=dt;
   double takt=P.Takt;int n=0;
   while(rest>=takt-1e-9&&n<40000){
     Schritt(takt,r/3.6e6);
     rest-=takt;zeit+=takt;schritte++;n++;
   }
   if(rest<0)rest=0;
 }
 void Schritt(double dt,double rm){
   for(int i=0;i<Knoten;i++){v0[i]=V[i];ponorQ[i]=0;spillQ[i]=0;}
   double kd=1-Math.Exp(-dt/P.BodenZeit);
   for(int i=0;i<Knoten;i++){
     if(fastArea[i]>0){
       double add=fastArea[i]*rm*dt,acc=Math.Max(0,Math.Min(add,kap[i]-V[i]));
       V[i]+=acc;lRegen+=add;lAustritt+=add-acc;
     }
     double a2=soilArea[i]*rm*dt,ac2=Math.Min(a2,Math.Max(0,soilMax[i]-S[i]));
     S[i]+=ac2;lRegen+=a2;lBoden+=a2-ac2;
     double dr=Math.Min(S[i]*kd,Math.Max(0,kap[i]-V[i]));
     S[i]-=dr;V[i]+=dr;
   }
   for(int e=0;e<Kanten;e++){
     Q[e]=0;
     int a=ea[e],b=eb[e];
     double ha=Hoehe(a,V[a]),hb=Hoehe(b,V[b]);
     double hu=Math.Max(ha,hb),hd=Math.Min(ha,hb);
     if(hu-hd<1e-6||hu<=sill[e]+1e-6)continue;
     int src=ha>hb?a:b,dst=ha>hb?b:a;
     double hdd=Math.Max(hd,sill[e]),H=hu-hdd;
     if(H<=1e-6)continue;
     double y=(hu+hdd)*.5-sill[e];
     double dv=P.Abflussbeiwert*ebr[e]*y*Math.Sqrt(2*G*H)*dt;
     double lg=Math.Max(sill[e],(hu+hd)*.5);
     dv=Math.Min(dv,V[src]-Vol(src,lg));
     dv=Math.Min(dv,Vol(dst,lg)-V[dst]);
     dv=Math.Min(dv,kap[dst]-V[dst]);
     if(dv<=0)continue;
     V[src]-=dv;V[dst]+=dv;kv[e]+=dv;Q[e]=(src==a?dv:-dv)/dt;
   }
   for(int i=0;i<Knoten;i++){
     if(ponor[i]){
       double d=Hoehe(i,V[i])-ponorH[i];
       if(d>1e-6){
         double o=Math.Min(P.Abflussbeiwert*P.PonorFlaeche*Math.Sqrt(2*G*d)*dt,V[i]-Vol(i,ponorH[i]));
         if(o>0){V[i]-=o;lAuslass+=o;ponorQ[i]=o/dt;}
       }
     }
     if(!double.IsInfinity(spillH[i])){
       double d=Hoehe(i,V[i])-spillH[i];
       if(d>1e-6){
         double o=Math.Min(2.0/3*P.Abflussbeiwert*spillB[i]*Math.Sqrt(2*G)*d*Math.Sqrt(d)*dt,V[i]-Vol(i,spillH[i]));
         if(o>0){V[i]-=o;lAustritt+=o;spillQ[i]=o/dt;}
       }
     }
     double h=Hoehe(i,V[i]);
     if(h-zmin[i]>.01){seit[i]=0;marke[i]=Math.Max(marke[i],h);}else seit[i]+=dt;
     dV[i]=(V[i]-v0[i])/dt;
   }
 }
 // direct feed (e.g. a broken pipe); only the accepted volume is booked
 public double Einspeisen(Vector2 welt,double m3){return Einspeisen(KnotenAn(welt),m3);}
 internal double Einspeisen(int i,double m3){
   if(i<0||i>=Knoten||!(m3>0)||double.IsInfinity(m3))return 0;
   double acc=Math.Min(m3,kap[i]-V[i]);
   if(acc<=0)return 0;
   V[i]+=acc;lEin+=acc;return acc;
 }

 // ---- local queries (world map coordinates) ----
 public double Zeit{get{return zeit;}}
 public double Zeitschrittrest{get{return rest;}}
 public long Schritte{get{return schritte;}}
 public int KnotenAn(Vector2 welt){
   var q=welt-Gang.Ursprung;
   int i=Mathf.FloorToInt((q.x-gx0)/P.Zelle),j=Mathf.FloorToInt((q.y-gy0)/P.Zelle);
   if(i>=0&&j>=0&&i<gnx&&j<gny&&zk[i+j*gnx]>=0)return zk[i+j*gnx];
   return Gang.Abfrage(welt).Innen?Naechster(q):-1;
 }
 // absolute water level of the node at this point, Kein (-1e9) outside the cave
 public float Pegel(Vector2 welt){int i=KnotenAn(welt);return i<0?Kein:(float)Hoehe(i,V[i]);}
 public float Pegel(int knoten){return(float)Hoehe(knoten,V[knoten]);}
 public float Tauchtiefe(Vector2 welt){
   int i=KnotenAn(welt);if(i<0)return 0;
   var o=Gang.Abfrage(welt);
   return(float)Math.Max(0,Math.Min(Hoehe(i,V[i])-o.Boden,o.Decke-o.Boden));
 }
 // clear air between water (or floor) and ceiling
 public float FreieLuft(Vector2 welt){
   var o=Gang.Abfrage(welt);int i=KnotenAn(welt);
   double lvl=i<0?o.Boden:Hoehe(i,V[i]);
   return(float)Math.Max(0,o.Decke-Math.Max(o.Boden,lvl));
 }
 // level rise in m/s of the node over the last step
 public float PegelRate(int i){return(float)(dV[i]/Spiegel(i,V[i]));}
 public HoehlenWarnung Warnung(Vector2 welt){
   int i=KnotenAn(welt);if(i<0)return HoehlenWarnung.Keine;
   var o=Gang.Abfrage(welt);
   double lvl=Hoehe(i,V[i]),tiefe=Math.Max(0,Math.Min(lvl-o.Boden,o.Decke-o.Boden)),luft=Math.Max(0,o.Decke-Math.Max(o.Boden,lvl));
   double rate=PegelRate(i);bool steigt=rate>P.RateWarn;
   if(tiefe>=Hoehlengang.Figur||(tiefe>.05&&luft<.5))return HoehlenWarnung.Lebensgefahr;
   if(tiefe>=.6||(tiefe>.2&&steigt))return HoehlenWarnung.Gefahr;
   if(steigt&&lvl+rate*P.Vorlauf>o.Boden)return HoehlenWarnung.Steigend;
   return tiefe>.02?HoehlenWarnung.Nass:HoehlenWarnung.Keine;
 }
 // wet marks: 1 under water, afterwards fading, only below the highest level the node has reached
 public float Naesse(Vector2 welt){
   int i=KnotenAn(welt);if(i<0)return 0;
   var o=Gang.Abfrage(welt);
   if(Hoehe(i,V[i])-o.Boden>.02)return 1;
   if(o.Boden>marke[i]+.02)return 0;
   return(float)Math.Exp(-seit[i]/P.NaesseZeit);
 }
 // air enclosed under the ceiling: node not full, every passage of it sealed by water at its own end
 public bool Lufttasche(int i){
   if(i<0||i>=Knoten||nm[i]||V[i]<=0||V[i]>=kap[i]-1e-6)return false;
   double h=Hoehe(i,V[i]);int n=0;
   for(int e=0;e<Kanten;e++){
     if(ea[e]!=i&&eb[e]!=i)continue;
     n++;if(h<soffit[e])return false;
   }
   return n>0;
 }
 public bool Lufttasche(Vector2 welt){return Lufttasche(KnotenAn(welt));}
 // water that cannot leave the node by itself (below its lowest sill, outlet or exit)
 public float RestseeKapazitaet(int i){
   double m=ponorH[i];
   if(!double.IsInfinity(spillH[i]))m=Math.Min(m,spillH[i]);
   for(int e=0;e<Kanten;e++)if(ea[e]==i||eb[e]==i)m=Math.Min(m,sill[e]);
   return(float)Vol(i,m);
 }
 public HoehlenWasserKnoten Knoteninfo(int i){
   double lvl=Hoehe(i,V[i]);
   return new HoehlenWasserKnoten{
     Lage=lage[i]+Gang.Ursprung,Flaeche=(float)flaeche[i],Boden=zmin[i],Decke=zmax[i],Kapazitaet=(float)kap[i],Volumen=(float)V[i],
     Pegel=(float)lvl,Tiefe=(float)(lvl-zmin[i]),FreieLuft=(float)(zmax[i]-lvl),Restsee=(float)Math.Min(V[i],RestseeKapazitaet(i)),
     Marke=(float)marke[i],Bodenwasser=(float)S[i],Voll=V[i]>=kap[i]-1e-6,Lufttasche=Lufttasche(i),Muendung=nm[i],Auslass=ponor[i]
   };
 }
 // flow through passage e in m3/s, positive from node a to b (KanteVonBis), and the sill height
 public float Abfluss(int e){return(float)Q[e];}
 public float Sattel(int e){return(float)sill[e];}
 public float AustrittOberflaeche(){double s=0;for(int i=0;i<Knoten;i++)s+=spillQ[i];return(float)s;}
 public float AuslassUnten(){double s=0;for(int i=0;i<Knoten;i++)s+=ponorQ[i];return(float)s;}
 // theoretical hydro power in W: rho g Q head efficiency
 public float WasserkraftKante(int e){
   double h=Math.Abs(Hoehe(ea[e],V[ea[e]])-Hoehe(eb[e],V[eb[e]]));
   return(float)(Dichte*G*Math.Abs(Q[e])*h*P.Wirkungsgrad);
 }
 public float Wasserkraft(){double s=0;for(int e=0;e<Kanten;e++)s+=WasserkraftKante(e);return(float)s;}
 public float Wasserkraft(Vector2 welt){
   int i=KnotenAn(welt);if(i<0)return 0;
   double s=0;
   for(int e=0;e<Kanten;e++)if(ea[e]==i||eb[e]==i)s+=WasserkraftKante(e);
   return(float)s;
 }
 public HoehlenWasserBilanz Bilanz(){
   double v=0,s=0;
   for(int i=0;i<Knoten;i++){v+=V[i];s+=S[i];}
   var b=new HoehlenWasserBilanz{Regen=lRegen,Einspeisung=lEin,InHoehle=v,InBoden=s,Austritt=lAustritt,BodenUeberlauf=lBoden,Auslass=lAuslass,Zeit=zeit};
   b.Fehler=(lRegen+lEin)-(v+s+lAustritt+lBoden+lAuslass);
   b.Ok=Math.Abs(b.Fehler)<=1e-9*Math.Max(1,lRegen+lEin);
   return b;
 }
 public bool Endlich(){
   foreach(var a in new[]{V,S,marke,seit,dV,Q,kv})foreach(var x in a)if(double.IsNaN(x)||double.IsInfinity(x))return false;
   return !(double.IsNaN(zeit)||double.IsNaN(rest)||double.IsNaN(lRegen)||double.IsNaN(lAustritt)||double.IsNaN(lBoden)||double.IsNaN(lAuslass));
 }

 // ---- saved state: versioned, tied to cave id, type, seed and geometry; includes the step remainder ----
 string Id(){return Gang.Kennung.Replace('|','_').Replace(';','_');}
 static uint Pruefsumme(string s){
   unchecked{uint h=2166136261u;foreach(char c in s){h^=c;h*=16777619u;}return h;}
 }
 static string Zahl(double v){return v.ToString("R",CultureInfo.InvariantCulture);}
 static string Liste(double[] a){
   var sb=new StringBuilder();
   for(int i=0;i<a.Length;i++){if(i>0)sb.Append(';');sb.Append(Zahl(a[i]));}
   return sb.ToString();
 }
 public string Speichern(){
   var sb=new StringBuilder();
   sb.Append("HW").Append(Version).Append('|').Append(Id()).Append('|').Append((int)Gang.Typ).Append('|').Append(Gang.Seed.ToString(CultureInfo.InvariantCulture)).Append('|')
     .Append(Knoten).Append('|').Append(Kanten).Append('|').Append(geoHash).Append('|');
   sb.Append(Zahl(zeit)).Append(';').Append(Zahl(rest)).Append(';').Append(schritte.ToString(CultureInfo.InvariantCulture)).Append(';')
     .Append(Zahl(lRegen)).Append(';').Append(Zahl(lEin)).Append(';').Append(Zahl(lAustritt)).Append(';').Append(Zahl(lBoden)).Append(';').Append(Zahl(lAuslass));
   foreach(var a in new[]{V,S,marke,seit,dV,Q,kv})sb.Append('|').Append(Liste(a));
   string body=sb.ToString();
   return body+"|#"+Pruefsumme(body).ToString("x8");
 }
 static bool Lies(string t,int n,out double[] d){
   d=new double[n];
   var f=t.Split(';');
   if(n==0)return t.Length==0;
   if(f.Length!=n)return false;
   for(int i=0;i<n;i++){
     if(!double.TryParse(f[i],NumberStyles.Float,CultureInfo.InvariantCulture,out d[i])||double.IsNaN(d[i])||double.IsInfinity(d[i]))return false;
   }
   return true;
 }
 // false and unchanged state on wrong version, other cave, damaged or implausible data
 public bool Laden(string s){
   if(string.IsNullOrEmpty(s))return false;
   int h=s.LastIndexOf("|#",StringComparison.Ordinal);
   if(h<0||s.Substring(h+2)!=Pruefsumme(s.Substring(0,h)).ToString("x8"))return false;
   var f=s.Substring(0,h).Split('|');
   if(f.Length!=15)return false;
   var c=CultureInfo.InvariantCulture;
   if(f[0]!="HW"+Version||f[1]!=Id()||f[2]!=((int)Gang.Typ).ToString(c)||f[3]!=Gang.Seed.ToString(c)
     ||f[4]!=Knoten.ToString(c)||f[5]!=Kanten.ToString(c)||f[6]!=geoHash.ToString(c))return false;
   var sk=f[7].Split(';');
   if(sk.Length!=8)return false;
   var sc=new double[8];
   for(int i=0;i<8;i++){
     if(!double.TryParse(sk[i],NumberStyles.Float,c,out sc[i])||double.IsNaN(sc[i])||double.IsInfinity(sc[i])||sc[i]<0)return false;
   }
   double[] nv,ns,nmk,nse,ndv,nq,nkv;
   if(!Lies(f[8],Knoten,out nv)||!Lies(f[9],Knoten,out ns)||!Lies(f[10],Knoten,out nmk)||!Lies(f[11],Knoten,out nse)
     ||!Lies(f[12],Knoten,out ndv)||!Lies(f[13],Kanten,out nq)||!Lies(f[14],Kanten,out nkv))return false;
   for(int i=0;i<Knoten;i++){
     if(nv[i]<0||nv[i]>kap[i]+1e-6||ns[i]<0||ns[i]>soilMax[i]+1e-6||nse[i]<0)return false;
   }
   zeit=sc[0];rest=sc[1];schritte=(long)sc[2];lRegen=sc[3];lEin=sc[4];lAustritt=sc[5];lBoden=sc[6];lAuslass=sc[7];
   Array.Copy(nv,V,Knoten);Array.Copy(ns,S,Knoten);Array.Copy(nmk,marke,Knoten);Array.Copy(nse,seit,Knoten);Array.Copy(ndv,dV,Knoten);
   Array.Copy(nq,Q,Kanten);Array.Copy(nkv,kv,Kanten);
   for(int i=0;i<Knoten;i++){ponorQ[i]=0;spillQ[i]=0;}
   return true;
 }
}
}
