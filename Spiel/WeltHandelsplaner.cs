using System;
using System.Collections.Generic;
namespace Aschflut {
// Candidate geography only. None of these candidates is a founded settlement,
// and none of these terrain-model paths is authorized for a cart.
[Serializable] public sealed class WeltSiedlungKandidat {
 public string id,wasserId;public WeltPunkt ort,wasser;
 public double hoehe,wasserDistanz,hoehenAbstand,hang,feuchte,fels,wert;
 public bool gegruendet,wasserzugangGeprueft,hochwasserGeprueft,produktionGeprueft;
}
[Serializable] public sealed class WeltHandelswegKandidat {
 public string id,start,ziel; public double meter;public WegPruefstatus status=WegPruefstatus.Ungeklaert;
 public List<WeltPunkt> punkte=new List<WeltPunkt>();public List<WegSegmentBefund> segmente=new List<WegSegmentBefund>();
}
[Serializable] public sealed class WeltHandelsvorschlaege {
 public string version="welt.handelsvorschlag.1";
 public List<WeltSiedlungKandidat> orte=new List<WeltSiedlungKandidat>();
 public List<WeltHandelswegKandidat> wege=new List<WeltHandelswegKandidat>();
}
public sealed class WeltSiedlungssuche {
 readonly Weltmodell welt;uint zufall;int versuche;public readonly List<WeltSiedlungKandidat> Kandidaten=new List<WeltSiedlungKandidat>();
 public int Versuche=>versuche;
 public WeltSiedlungssuche(Weltmodell welt,int seed){this.welt=welt??throw new ArgumentNullException(nameof(welt));zufall=unchecked((uint)seed)^0x91c3d5a7u;if(zufall==0)zufall=1;}
 double Zufall(){zufall^=zufall<<13;zufall^=zufall>>17;zufall^=zufall<<5;return zufall/4294967296.0;}
 // Work is budgeted in candidates, so the caller can yield between frames.
 public void Schritt(int budget){
  for(int n=0;n<budget;n++){
   versuche++;double x=-9500+19000*Zufall(),z=-9500+19000*Zufall();
   if(Math.Max(Math.Abs(x),Math.Abs(z))<700)continue;
   var o=welt.Ort(x,z);if(!o.Gueltig||o.Wasser)continue;
   double hang=0;double[] ax={12,-12,0,0},az={0,0,12,-12};bool ok=true;
   for(int j=0;j<4;j++){var h=welt.Ort(x+ax[j],z+az[j]);if(!h.Gueltig){ok=false;break;}hang=Math.Max(hang,Math.Abs(h.Hoehe-o.Hoehe)/12);}
   if(!ok||hang>.18)continue;
   double best=double.PositiveInfinity,wx=0,wz=0,pegel=0;string id=null;
   // Radial water search uses the world's actual draft water query, not synthetic rivers.
   for(int ring=1;ring<=6;ring++){
     double dist=ring*40;
     for(int d=0;d<16;d++){
       double w=d*Math.PI/8,xx=x+Math.Cos(w)*dist,zz=z+Math.Sin(w)*dist;
       var q=welt.Ort(xx,zz);if(q.Gueltig&&q.Wasser&&dist<best){best=dist;wx=xx;wz=zz;pegel=q.Wasserstand;id=q.GewaesserId;}
     }
     if(id!=null)break;
   }
   if(id==null||o.Hoehe-pegel<2)continue;
   Kandidaten.Add(new WeltSiedlungKandidat{id="vorschlag.welt."+((int)Math.Round(x))+"."+((int)Math.Round(z)),
     ort=new WeltPunkt(x,z),wasser=new WeltPunkt(wx,wz),wasserId=id,hoehe=o.Hoehe,wasserDistanz=best,
     hoehenAbstand=o.Hoehe-pegel,hang=hang,feuchte=o.Feuchte,fels=o.SubstratFels,
     wert=1/(1+best/100)+o.Feuchte*.25+o.SubstratFels*.15-hang});
  }
 }
 public List<WeltSiedlungKandidat> Auswahl(int max,double mindestabstand){
  var sortiert=new List<WeltSiedlungKandidat>(Kandidaten);
  sortiert.Sort((a,b)=>{int v=b.wert.CompareTo(a.wert);return v!=0?v:string.CompareOrdinal(a.id,b.id);});
  var ergebnis=new List<WeltSiedlungKandidat>();
  foreach(var k in sortiert){bool nahe=false;foreach(var a in ergebnis){double dx=k.ort.x-a.ort.x,dz=k.ort.z-a.ort.z;if(dx*dx+dz*dz<mindestabstand*mindestabstand){nahe=true;break;}}
   if(!nahe)ergebnis.Add(k);if(ergebnis.Count>=max)break;
  }
  return ergebnis;
 }
}
// Incremental A*: 250 m terrain grid is an exploratory routing tool, not a
// settlement distribution or proof of a constructed road. Every edge is sampled.
public sealed class WeltWegsuche {
 const double Raster=250;
 sealed class Knoten {public int x,z;public double g,f;public long eltern;public bool geschlossen;}
 readonly Weltmodell welt;readonly WegsegmentPruefer pruefer;readonly WeltSiedlungKandidat start,ziel;
 readonly Dictionary<long,Knoten> alle=new Dictionary<long,Knoten>();readonly List<Knoten> offen=new List<Knoten>();
 readonly int zx,zz;int arbeit;
 public bool Fertig{get;private set;} public WeltHandelswegKandidat Ergebnis{get;private set;} public int Arbeit=>arbeit;
 static long Key(int x,int z)=>((long)x<<32)|(uint)z;
 static WeltPunkt Punkt(int x,int z)=>new WeltPunkt(x*Raster,z*Raster);
 static double Dist(double ax,double az,double bx,double bz){double dx=ax-bx,dz=az-bz;return Math.Sqrt(dx*dx+dz*dz);}
 public WeltWegsuche(Weltmodell welt,WeltSiedlungKandidat start,WeltSiedlungKandidat ziel){
  this.welt=welt??throw new ArgumentNullException(nameof(welt));this.start=start??throw new ArgumentNullException(nameof(start));this.ziel=ziel??throw new ArgumentNullException(nameof(ziel));pruefer=new WegsegmentPruefer(welt);
  int x=(int)Math.Round(start.ort.x/Raster),z=(int)Math.Round(start.ort.z/Raster);zx=(int)Math.Round(ziel.ort.x/Raster);zz=(int)Math.Round(ziel.ort.z/Raster);
  var k=new Knoten{x=x,z=z,g=0,f=Dist(x,z,zx,zz)*Raster,eltern=long.MinValue};alle.Add(Key(x,z),k);offen.Add(k);
 }
 public void Schritt(int budget){
  while(!Fertig&&budget-->0){
   if(offen.Count==0||arbeit>=6000){Fertig=true;return;}arbeit++;
   int best=0;for(int i=1;i<offen.Count;i++)if(offen[i].f<offen[best].f)best=i;
   var a=offen[best];offen.RemoveAt(best);if(a.geschlossen)continue;a.geschlossen=true;
   if(a.x==zx&&a.z==zz){Erzeuge(a);Fertig=true;return;}
   for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
    if(dx==0&&dz==0)continue;int x=a.x+dx,z=a.z+dz;var p=Punkt(x,z);if(!welt.Ort(p.x,p.z).Gueltig)continue;
    var befund=pruefer.Pruefe(Punkt(a.x,a.z),p,.85);if(befund.Status==WegPruefstatus.Gesperrt)continue;
    double kosten=befund.Laenge*(1+4*befund.MaxSteigung)+ (befund.GewaesserId!=null?1600:0)+(befund.MaxSteigung>.35?1500:0);
    double neu=a.g+kosten;long key=Key(x,z);if(!alle.TryGetValue(key,out var b)){b=new Knoten{x=x,z=z,g=double.PositiveInfinity};alle.Add(key,b);}
    if(b.geschlossen||neu>=b.g)continue;b.g=neu;b.f=neu+Dist(x,z,zx,zz)*Raster;b.eltern=Key(a.x,a.z);offen.Remove(b);offen.Add(b);
   }
  }
 }
 void Erzeuge(Knoten ende){
  var liste=new List<WeltPunkt>();for(var k=ende;k!=null;){liste.Add(Punkt(k.x,k.z));if(k.eltern==long.MinValue)break;k=alle[k.eltern];}liste.Reverse();
  var w=new WeltHandelswegKandidat{id="vorschlag.weg."+start.id+"."+ziel.id,start=start.id,ziel=ziel.id};
  w.punkte.Add(start.ort);w.punkte.AddRange(liste);w.punkte.Add(ziel.ort);
  for(int i=1;i<w.punkte.Count;i++){var b=pruefer.Pruefe(w.punkte[i-1],w.punkte[i],.85);w.segmente.Add(b);w.meter+=b.Laenge;}
  Ergebnis=w;
 }
}
}
