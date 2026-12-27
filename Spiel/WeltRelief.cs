using System;
namespace Aschflut {
// Reine Höhenberechnung: vom Seed abhängige Gebirgszüge, Vorberge, Pässe und Rinnen.
// Kein Gitter, keine Meshänderung. Alles ist ein Spielentwurf, keine Messdaten der Natur.
// Schutzmaske (jeweils C1, exakt 0 in der Schutzzone, daher dort numerisch unverändert):
//  - Mitte: Abstand zum Quadrat max(abs(x),abs(z))<=600 (0 im Quadrat, Anstieg über 1200 m)
//  - Flussachsen: 0 bis 340 m Achsabstand (Schutz 300 m + Kerbe), Anstieg über 900 m; je Fluss getrennt
//  - Westsee: 0 bis Ellipsenradius 1.3, Anstieg bis 2.5
//  - Küste/Mündung: 0 ab 450 m (senkrecht zur x-Achse gemessen) landeinwärts, Anstieg über 1100 m
// Der Beitrag ist >=0 und endlich; Wasserstände und Tiefen werden nicht berührt.
// Nicht geprüft (kein Unity-/Programmlauf): Kachelstetigkeit, Abflussverhalten, Laufzeit im Betrieb.
// Kosten je Abfrage: höchstens 8 Kammprüfungen (Abstandsformel), Rauschen nur im Kammbereich.
public sealed partial class Weltmodell {
 struct Kamm {public double ax,az,ux,uz,laenge,amp,breite,asym,passPos,passTief,passBreite,stufe,salz;public bool plateau;}
 Kamm[] kaemme;
 // ax,az,bx,bz, Höhe, Breite, Asymmetrie (Exposition), Passlage 0..1, Passtiefe, Passbreite, Stufung, Plateau
 static readonly double[][] KammEntwurf={
  new[]{4300,-8200,5000,1800,520,2300,.3,.55,.45,1100,0,0},
  new[]{2400,-7000,2900,-1200,190,1200,-.3,.4,.35,700,.6,0},
  new[]{1800,4800,7200,5600,330,2400,.2,.5,.3,1200,0,1},
  new[]{5000,-1500,2600,2500,240,1300,.4,.5,.25,700,.6,0},
  new[]{-1500,-9000,3200,-8500,380,1900,-.2,.5,.4,900,0,0},
  new[]{-8800,-1000,-8400,-8800,420,1800,-.3,.35,.4,1000,0,0},
  new[]{-8500,3000,-5500,6000,220,1300,.3,.5,.3,800,.6,0},
  new[]{-1800,2200,2500,3600,160,1000,.3,.5,.2,700,.6,0}};
 double Versatz(int i,int k)=>(Hash(i*17+k,4711)*2-1)*250;
 Kamm[] BaueKaemme(){
  var l=new Kamm[KammEntwurf.Length];
  for(int i=0;i<l.Length;i++){
   var e=KammEntwurf[i];double ax=e[0]+Versatz(i,0),az=e[1]+Versatz(i,1),bx=e[2]+Versatz(i,2),bz=e[3]+Versatz(i,3);
   double dx=bx-ax,dz=bz-az,len=Math.Sqrt(dx*dx+dz*dz);
   l[i]=new Kamm{ax=ax,az=az,ux=dx/len,uz=dz/len,laenge=len,amp=e[4],breite=e[5],asym=e[6],passPos=e[7],passTief=e[8],passBreite=e[9],stufe=e[10],plateau=e[11]>0,salz=i*7919.0};
  }
  return l;
 }
 double KammHoehe(Kamm k,double x,double z){
  double dx=x-k.ax,dz=z-k.az,s=dx*k.ux+dz*k.uz,q=-dx*k.uz+dz*k.ux;
  double ex=s-Clamp(s,0,k.laenge),d=Math.Sqrt(ex*ex+q*q);
  double w=k.breite*(1+k.asym*q/(Math.Abs(q)+400));
  double t=1-d/w;if(t<=0)return 0;
  // Glatt ist an Kamm und Fuß flach: kein Grat, keine Nadel, C1 zum Umland.
  double p0=Glatt(t),p=k.plateau?Glatt(p0*1.5):p0;
  if(k.stufe>0)p-=k.stufe*Math.Sin(6*Math.PI*p)/(6*Math.PI);
  double pass=1-Glatt(Math.Abs(s-k.passPos*k.laenge)/k.passBreite);
  double a=k.amp*(1-k.passTief*pass);
  // Rinnen laufen hangabwärts (schnell wechselnd entlang, langsam quer zum Kamm), nur an den Flanken.
  double rinne=Rausch(s*1.6+k.salz,q*.5,900),flanke=4*p0*(1-p0);
  return a*p*(1-.4*flanke*(.5+.5*rinne));
 }
 static double ReliefMaske(double x,double z,Fluss a,Fluss b,Fluss c){
  double ex=Math.Max(Math.Abs(x)-600,0),ez=Math.Max(Math.Abs(z)-600,0);
  double m=Glatt(Math.Sqrt(ex*ex+ez*ez)/1200);if(m<=0)return 0;
  m*=Glatt((Math.Abs(a.abstand)-340)/900)*Glatt((Math.Abs(b.abstand)-340)/900)*Glatt((Math.Abs(c.abstand)-340)/900);
  double r=Math.Sqrt((x+3000)*(x+3000)/(300*300)+(z+3400)*(z+3400)/(460*460));
  m*=Glatt((r-1.3)/1.2);
  return m*Glatt((-450-(z-Meerlinie(x)))/1100);
 }
 double Relief(double x,double z,Fluss a,Fluss b,Fluss c){
  double m=ReliefMaske(x,z,a,b,c);if(!(m>0))return 0;
  var l=kaemme??System.Threading.LazyInitializer.EnsureInitialized(ref kaemme,BaueKaemme);
  double h=0;for(int i=0;i<l.Length;i++)h+=KammHoehe(l[i],x,z);
  h*=m;return double.IsNaN(h)||double.IsInfinity(h)||h<0?0:h;
 }
}
}
