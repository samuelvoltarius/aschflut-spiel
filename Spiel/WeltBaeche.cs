using System;using System.Collections.Generic;
namespace Aschflut {
public struct WeltBachWert {public double Stand,DX,DZ,Gefaelle;public string Id;}
// Ein sichtbares Teilstück pro See, aus einem absteigenden Einzugsgebiet
// abgeleitet. Der Bach stellt denselben Niederschlagsnachlauf wie der See dar;
// er ist kein zusätzlicher Zufluss und keine behauptete Dauerquelle.
public sealed class WeltBaeche {
 struct Punkt {public double x,z,h;public Punkt(double x,double z,double h){this.x=x;this.z=z;this.h=h;}}
 struct Segment {public Punkt a,b;public string ziel,id;}
 readonly Dictionary<long,List<int>> raster=new Dictionary<long,List<int>>();readonly List<Segment> segmente=new List<Segment>();readonly WeltSeen seen;
 const double Gitter=128;
 static long Key(int x,int z)=>((long)x<<32)|(uint)z;
 public int Anzahl{get;private set;}
 public int Segmentzahl=>segmente.Count;
 public void MessAbschnitt(int i,out double x0,out double z0,out double x1,out double z1){var s=segmente[i];x0=s.a.x;z0=s.a.z;x1=s.b.x;z1=s.b.z;}
 public void Messpunkt(int i,out double x,out double z,out string id){var s=segmente[i];x=(s.a.x+s.b.x)*.5;z=(s.a.z+s.b.z)*.5;id=s.id;}
 public WeltBaeche(Weltmodell w,WeltSeen seen){this.seen=seen??throw new ArgumentNullException(nameof(seen));var net=new WeltEinzuege(w,50);var besten=new Dictionary<string,List<Punkt>>();var laengen=new Dictionary<string,double>();
  for(double x=-9500;x<9500;x+=250)for(double z=-9500;z<8500;z+=250){if(Math.Max(Math.Abs(x),Math.Abs(z))<1000||net.Einzugsflaeche(x,z)<.5)continue;string ziel=net.Einzug(x,z);if(ziel==null||!ziel.StartsWith("see.gebirge."))continue;
   var p=new List<Punkt>();double a=x,b=z,len=0;int guard=0;bool ok=true;
   while(net.Naechster(a,b,out double c,out double d)&&guard++<500){var h=w.GrundOrt(a,b);var n=w.GrundOrt(c,d);double dx=c-a,dz=d-b,dist=Math.Sqrt(dx*dx+dz*dz);if(!h.Gueltig||!n.Gueltig||h.Wasser||dist<.01||!w.BachErlaubt(c,d)||h.Hoehe<=n.Hoehe){ok=false;break;}p.Add(new Punkt(a,b,h.Hoehe));len+=dist;a=c;b=d;}
   var ende=w.GrundOrt(a,b);if(!ok||guard>=500||len<500||!ende.Wasser||ende.GewaesserId!=ziel)continue;p.Add(new Punkt(a,b,ende.Hoehe));
   // Extend to the actual basin bottom, not just the original shoreline:
   // after a drought the same bed must still reach a smaller lake.
   if(!seen.Zentrum(ziel,out double zielX,out double zielZ))continue;double ex=zielX-a,ez=zielZ-b;int extra=(int)Math.Ceiling(Math.Sqrt(ex*ex+ez*ez)/10);for(int i=1;i<=extra;i++){double t=(double)i/extra,xx=a+ex*t,zzb=b+ez*t;var q=w.GrundOrt(xx,zzb);if(!q.Gueltig||!w.BachErlaubt(xx,zzb)||q.Hoehe>=p[p.Count-1].h){ok=false;break;}p.Add(new Punkt(xx,zzb,q.Hoehe));}if(!ok)continue;
   // Halbecken abrunden; danach sämtliche Zwischenpunkte erneut vermessen.
   var glatt=new List<Punkt>{p[0]};for(int i=1;i<p.Count-1;i++){double xx=.25*p[i-1].x+.5*p[i].x+.25*p[i+1].x,zz=.25*p[i-1].z+.5*p[i].z+.25*p[i+1].z;var q=w.GrundOrt(xx,zz);glatt.Add(new Punkt(xx,zz,q.Hoehe));}glatt.Add(p[p.Count-1]);
   for(int i=0;i<glatt.Count-1&&ok;i++){var u=glatt[i];var v=glatt[i+1];double dx=v.x-u.x,dz=v.z-u.z,l=Math.Sqrt(dx*dx+dz*dz);if(l<1||u.h<=v.h||(u.h-v.h)/l>.3){ok=false;break;}for(int k=1;k<10;k++){double t=k/10d;var q=w.GrundOrt(u.x+dx*t,u.z+dz*t);if((q.Wasser&&q.GewaesserId!=ziel)||!w.BachErlaubt(u.x+dx*t,u.z+dz*t)||Math.Abs(q.Hoehe-(u.h+(v.h-u.h)*t))>.75){ok=false;break;}}}
   if(ok&&(!laengen.TryGetValue(ziel,out double alt)||len>alt)){besten[ziel]=glatt;laengen[ziel]=len;}
  }
  foreach(string ziel in new[]{"see.gebirge.1","see.gebirge.2"})if(besten.TryGetValue(ziel,out var p)){Anzahl++;for(int i=0;i<p.Count-1;i++){var s=new Segment{a=p[i],b=p[i+1],ziel=ziel,id="bach.gebirge."+(ziel.EndsWith("1")?"1":"2")};int ix=segmente.Count;segmente.Add(s);int x0=(int)Math.Floor((Math.Min(s.a.x,s.b.x)-8)/Gitter),x1=(int)Math.Floor((Math.Max(s.a.x,s.b.x)+8)/Gitter),z0=(int)Math.Floor((Math.Min(s.a.z,s.b.z)-8)/Gitter),z1=(int)Math.Floor((Math.Max(s.a.z,s.b.z)+8)/Gitter);for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){long key=Key(x,z);if(!raster.TryGetValue(key,out var l)){l=new List<int>();raster.Add(key,l);}l.Add(ix);}}}
 }
 bool Suche(double x,double z,out Segment s,out double t,out double dist){s=default;t=0;dist=double.PositiveInfinity;if(!raster.TryGetValue(Key((int)Math.Floor(x/Gitter),(int)Math.Floor(z/Gitter)),out var l))return false;foreach(int i in l){var q=segmente[i];double dx=q.b.x-q.a.x,dz=q.b.z-q.a.z,tt=Math.Max(0,Math.Min(1,((x-q.a.x)*dx+(z-q.a.z)*dz)/(dx*dx+dz*dz)));double ex=x-q.a.x-tt*dx,ez=z-q.a.z-tt*dz,d=Math.Sqrt(ex*ex+ez*ez);if(d<dist){dist=d;t=tt;s=q;}}return true;}
 public bool Nahe(double x,double z){int ix=(int)Math.Floor(x/Gitter),iz=(int)Math.Floor(z/Gitter);for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)if(raster.ContainsKey(Key(ix+dx,iz+dz)))return true;return false;}
 public double Hoehe(double x,double z,double h){if(!Suche(x,z,out var s,out double t,out double d)||d>=7)return h;double lin=s.a.h+(s.b.h-s.a.h)*t-.6,u=Math.Max(0,Math.Min(1,(d-2)/5));u=u*u*(3-2*u);return Math.Min(h,lin+(h-lin)*u);}
 public bool Wasser(double x,double z,out WeltBachWert wert){wert=default;if(!Suche(x,z,out var s,out double t,out double d)||d>2||!seen.ZuflussAktiv(s.ziel))return false;double dx=s.b.x-s.a.x,dz=s.b.z-s.a.z,len=Math.Sqrt(dx*dx+dz*dz),h=s.a.h+(s.b.h-s.a.h)*t-.15;double lake=seen.Pegel(s.ziel);bool rueckstau=lake>=h;wert=new WeltBachWert{Id=s.id,Stand=Math.Max(h,lake),DX=rueckstau?0:dx/len,DZ=rueckstau?0:dz/len,Gefaelle=rueckstau?0:(s.a.h-s.b.h)/len};return true;}
}
}
