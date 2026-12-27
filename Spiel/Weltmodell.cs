using System;
namespace Aschflut {
public struct WeltOrt {
 public bool Gueltig,ImBestand,Wasser;
 public double Hoehe,Wasserstand,Wassertiefe,StroemungX,StroemungZ,Gefaelle;
 public float Licht,Feuchte,SubstratFels,Stoerung,Hoehenlage,Wuchs,KrautRest,BeerenRest;
 public string GewaesserId;
}
public struct WeltBestandBiotop {public float Licht,Feuchte,Fels,Tritt;}
// Der Adapter liefert Bestandsdaten in Kartenmetern; er braucht keine Fahrt.
public interface IWeltBestand {
 double Hoehe(double x,double z);
 bool Wasser(double x,double z,out double stand);
 bool Biotop(double x,double z,out WeltBestandBiotop wert);
}
// Globales, deterministisches Abfragemodell; kein Terrain-/Collider-Streaming.
// Die großräumigen Gewässer sind geometrische Entwürfe, keine reale Hydrologie.
public sealed partial class Weltmodell {
 public const double Grenze=10000;
 readonly IWeltBestand bestand;readonly int seed;
 public WeltBiotop Dynamik {get;set;}
 public WeltSeen Seen {get;set;}
 public WeltBaeche Baeche {get;set;}
 public Func<double,double,double,double> TerrainAnpassung {get;set;}
 public Weltmodell(IWeltBestand bestand,int seed){this.bestand=bestand??throw new ArgumentNullException(nameof(bestand));this.seed=seed;}
 static double Clamp(double x,double a,double b)=>Math.Max(a,Math.Min(b,x));
 static double Mix(double a,double b,double t)=>a+(b-a)*t;
 static double Glatt(double t){t=Clamp(t,0,1);return t*t*(3-2*t);}
 double Hash(int x,int z){unchecked{uint v=(uint)(x*73856093)^(uint)(z*19349663)^(uint)seed;v^=v>>16;v*=0x7feb352d;v^=v>>15;return (v&65535)/65535.0;}}
 double Rausch(double x,double z,double skala){
  x/=skala;z/=skala;int ix=(int)Math.Floor(x),iz=(int)Math.Floor(z);double u=Glatt(x-ix),v=Glatt(z-iz);
  return Mix(Mix(Hash(ix,iz),Hash(ix+1,iz),u),Mix(Hash(ix,iz+1),Hash(ix+1,iz+1),u),v)*2-1;
 }
 struct Fluss {public string id;public double abstand,stand,dx,dz,gefaelle,breite,quer,kurve;}
 static double Meerlinie(double x)=>8500+Math.Sin(x/1400)*220;
 static Fluss Abschnitt(double x,double z,double ax,double az,double bx,double bz,string id,double breite){
  double dx=bx-ax,dz=bz-az,t=Clamp(((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz),0,1);
  double px=ax+t*dx,pz=az+t*dz,laenge=Math.Sqrt(dx*dx+dz*dz);
  double muendung=Meerlinie(-3000);
  double sp=Math.Max(0,(muendung-z)*.004);
  // Stausee nur als natürlicher See gedacht: Überlauf liegt am Südufer.
  if(z< -2940)sp=(Meerlinie(-3000)+2940)*.004+Math.Max(0,-3860-z)*.004;
  return new Fluss{id=id,abstand=Math.Sqrt((x-px)*(x-px)+(z-pz)*(z-pz)),stand=sp,dx=dx/laenge,dz=dz/laenge,gefaelle=z>=-3860&&z<=-2940?0:.004*dz/laenge,breite=breite,quer=((x-px)*(-dz)+(z-pz)*dx)/laenge};
 }
 struct Punkt {public double x,z;public Punkt(double x,double z){this.x=x;this.z=z;}}
 static readonly double[] HauptGrenzen={-8000,-4200,-3860,-2940,1000,Meerlinie(-3000)};
 static double HauptX(double z){
  double[] grenzen=HauptGrenzen;
  for(int i=0;i<grenzen.Length-1;i++)if(z<=grenzen[i+1]){
   double t=Clamp((z-grenzen[i])/(grenzen[i+1]-grenzen[i]),0,1);
   double amplitude=(i==1||i==2)?0:160;
   return -3000+amplitude*Math.Sin(2*Math.PI*t)*Math.Pow(Math.Sin(Math.PI*t),2);
  }
  return -3000;
 }
 static double BachX(double z,double ax,double az,double bx,double bz){
  double t=Clamp((z-az)/(bz-az),0,1);
  return Mix(ax,bx,t)+140*Math.Sin(2*Math.PI*t)*Math.Pow(Math.Sin(Math.PI*t),2);
 }
 static Punkt[] Linie(double[] grenzen,Func<double,double> x){
  var p=new System.Collections.Generic.List<Punkt>();
  for(int k=0;k<grenzen.Length-1;k++)for(int i=0;i<16;i++){
   double z=Mix(grenzen[k],grenzen[k+1],i/16.0);p.Add(new Punkt(x(z),z));
  }
  double ende=grenzen[grenzen.Length-1];p.Add(new Punkt(x(ende),ende));return p.ToArray();
 }
 static readonly Punkt[] haupt=Linie(HauptGrenzen,HauptX);
 static readonly Punkt[] west=Linie(new[]{-8000d,-4200d},z=>BachX(z,-6700,-8000,-3000,-4200));
 static readonly Punkt[] sued=Linie(new[]{-2500d,1000d},z=>BachX(z,-6500,-2500,-3000,1000));
 static Fluss LinieNahe(double x,double z,Punkt[] linie,string id,double breite,Func<double,double> kurve){
  int lo=0,hi=linie.Length-1;
  while(hi-lo>1){int m=(lo+hi)/2;if(linie[m].z<=z)lo=m;else hi=m;}
  Fluss best=default;best.abstand=double.PositiveInfinity;
  for(int i=Math.Max(0,lo-3);i<=Math.Min(linie.Length-2,lo+3);i++){
   var a=linie[i];var b=linie[i+1];var v=Abschnitt(x,z,a.x,a.z,b.x,b.z,id,breite);
   if(v.abstand<best.abstand)best=v;
  }
  // Positives Vorzeichen = Linkskurve, bei Vorwärtsrichtung nach Süden.
  if(best.abstand<300)best.kurve=Clamp(-(kurve(z+16)-2*kurve(z)+kurve(z-16))/256*600,-1,1);
  return best;
 }
 static void Fluesse(double x,double z,out Fluss a,out Fluss b,out Fluss c){
  a=LinieNahe(x,z,haupt,"fluss.hauptlauf",32,HauptX);
  b=LinieNahe(x,z,west,"fluss.westbach",15,v=>BachX(v,-6700,-8000,-3000,-4200));
  c=LinieNahe(x,z,sued,"fluss.suedbach",18,v=>BachX(v,-6500,-2500,-3000,1000));
 }
 // Bestandsgewässer, Kern und Küste dürfen durch neue Bachbetten nicht
 // verändert werden. Der Puffer übersteigt die 7 m breite Bettbeeinflussung.
 static bool BachErlaubt(double x,double z,Fluss a,Fluss b,Fluss c){
  if(Math.Max(Math.Abs(x),Math.Abs(z))<1010||a.abstand<350||b.abstand<350||c.abstand<350||z>Meerlinie(x)-450)return false;
  double rx=(x+3000)/300,rz=(z+3400)/460;return rx*rx+rz*rz>=1.3*1.3;
 }
 public bool BachErlaubt(double x,double z){Fluesse(x,z,out var a,out var b,out var c);return BachErlaubt(x,z,a,b,c);}
 static Fluss Naechster(Fluss a,Fluss b,Fluss c){
  if(b.abstand-b.breite<a.abstand-a.breite)a=b;
  if(c.abstand-c.breite<a.abstand-a.breite)a=c;
  return a;
 }
 static double Kerbe(double hoehe,Fluss f){
  double dist=f.abstand-f.breite;
  if(dist<=0)return Math.Min(hoehe,f.stand-.3-2.7*Glatt(1-f.abstand/f.breite));
  // Gleitufer zur Innenseite breiter, Prallufer an der Außenseite steiler.
  double hangbreite=200*(1+.35*Math.Sign(f.quer)*f.kurve);
  return dist<hangbreite?Math.Min(hoehe,Mix(f.stand-.3,hoehe,Glatt(dist/hangbreite))):hoehe;
 }
 double Terrain(double x,double z,Fluss a,Fluss b,Fluss c){
  // Großgefälle zum Meer, mit seitlich ansteigenden Bergketten. Kleine
  // strukturierte Abweichungen halten den Ablauf grundsätzlich hangabwärts.
  double hoehe=2+(Meerlinie(-3000)-z)*.004+Math.Max(0,Math.Abs(x+3000)-3500)*.05
    +Rausch(x,z,2300)*1.5+Rausch(x,z,620)*.2+Rausch(x,0,900)*4;
  hoehe+=Relief(x,z,a,b,c);
  // Jede Kerbe getrennt auswerten: der Wechsel der nächsten Gewässerachse
  // darf im Gelände keinen Sprung an der gedachten Voronoi-Grenze erzeugen.
  hoehe=Kerbe(hoehe,a);hoehe=Kerbe(hoehe,b);hoehe=Kerbe(hoehe,c);
  double r=Math.Sqrt((x+3000)*(x+3000)/(300*300)+(z+3400)*(z+3400)/(460*460));
  if(r<=1)hoehe=(Meerlinie(-3000)+2940)*.004-.3-4.7*Glatt(1-r);
  else if(r<1.3)hoehe=Mix((Meerlinie(-3000)+2940)*.004-.3,hoehe,Glatt((r-1)/.3));
  double kueste=Meerlinie(x);double meer=z-kueste;
  if(meer>-400)hoehe=Mix(hoehe,-3-Math.Max(0,meer)*.003,Glatt((meer+400)/400));
  double rand=Math.Max(Math.Abs(x),Math.Abs(z));
  if(rand<600){double h=bestand.Hoehe(x,z);hoehe=Mix(h,hoehe,Glatt((rand-250)/350));}
  return hoehe;
 }
 public WeltOrt GrundOrt(double x,double z){
  if(double.IsNaN(x)||double.IsNaN(z)||double.IsInfinity(x)||double.IsInfinity(z)||x< -Grenze||x>=Grenze||z< -Grenze||z>=Grenze)return default;
  Fluesse(x,z,out var a,out var b,out var c);var f=Naechster(a,b,c);double h=Terrain(x,z,a,b,c);if(TerrainAnpassung!=null)h=TerrainAnpassung(x,z,h);bool bachErlaubt=Baeche!=null&&BachErlaubt(x,z,a,b,c);if(bachErlaubt)h=Baeche.Hoehe(x,z,h);double kueste=Meerlinie(x);
  double r=Math.Sqrt((x+3000)*(x+3000)/(300*300)+(z+3400)*(z+3400)/(460*460));
  bool see=r<1;double stand=see?(Meerlinie(-3000)+2940)*.004:f.stand;string id=see?"see.westsee":f.id;
  bool wasser=see||f.abstand<=f.breite;
  if(Math.Max(Math.Abs(x),Math.Abs(z))<=250){wasser=bestand.Wasser(x,z,out double bestandPegel)&&h<bestandPegel;if(wasser){stand=bestandPegel;id="see.schilfhain";}}
  if(z>kueste){stand=0;wasser=true;id="meer.suedkueste";}
  if(!wasser&&Seen!=null&&Seen.Wasser(x,z,h,out double seeStand,out string seeId)){wasser=true;stand=seeStand;id=seeId;see=true;}
  WeltBachWert bach=default;bool bachwasser=!wasser&&bachErlaubt&&Baeche.Wasser(x,z,out bach)&&h<bach.Stand;if(bachwasser){wasser=true;stand=bach.Stand;id=bach.Id;}
  wasser=wasser&&h<stand;
  float feuchte=(float)Clamp(.48+.22*Rausch(x,z,1900)-Math.Max(0,h-80)*.0008+(wasser?.25:0),0,1);
  float fels=(float)Clamp((h-45)/180+.25*Rausch(x,z,700)+.2,0,1);
  var ergebnis=new WeltOrt{Gueltig=true,ImBestand=Math.Max(Math.Abs(x),Math.Abs(z))<=250,Hoehe=h,Wasser=wasser,Wasserstand=wasser?stand:0,Wassertiefe=wasser?stand-h:0,
    StroemungX=bachwasser?bach.DX:wasser&&!see&&id!="meer.suedkueste"&&id!="see.schilfhain"?f.dx:0,StroemungZ=bachwasser?bach.DZ:wasser&&!see&&id!="meer.suedkueste"&&id!="see.schilfhain"?f.dz:0,
    Gefaelle=bachwasser?bach.Gefaelle:wasser&&!see&&id!="meer.suedkueste"&&id!="see.schilfhain"?f.gefaelle:0,GewaesserId=wasser?id:null,
    Licht=(float)Clamp(.8-.2*feuchte,0,1),Feuchte=feuchte,SubstratFels=fels,Stoerung=0,Hoehenlage=(float)Clamp(h/300,0,1),Wuchs=1,KrautRest=1,BeerenRest=1};
  if(ergebnis.ImBestand&&bestand.Biotop(x,z,out var biotop)){ergebnis.Licht=biotop.Licht;ergebnis.Feuchte=biotop.Feuchte;ergebnis.SubstratFels=biotop.Fels;ergebnis.Stoerung=biotop.Tritt;}
  return ergebnis;
 }
 // Nur die Höhe, ohne Gewässer, Rauschen und Biotop. Bis 250 m Rand hat das Großgelände Gewicht 0 und Bäche sind verboten:
 // Dort ist das Ergebnis genau GrundOrt(x,z).Hoehe. Weiter draußen wird der volle Weg gerechnet.
 internal static bool hoeheAlt; // nur für Messproben
 public bool Hoehe(double x,double z,out double h){
  if(hoeheAlt||!(Math.Max(Math.Abs(x),Math.Abs(z))<=250)){var o=GrundOrt(x,z);h=o.Hoehe;return o.Gueltig;}
  h=bestand.Hoehe(x,z);if(TerrainAnpassung!=null)h=TerrainAnpassung(x,z,h);return true;
 }
 // Dynamische Werte werden nur für Außenorte zugemischt. GrundOrt bleibt
 // stabil, sodass Re-Streaming keine neuen Pflanzenstandorte auswürfelt.
 public WeltOrt Ort(double x,double z){
  var o=GrundOrt(x,z);if(!o.Gueltig||o.ImBestand||Dynamik==null)return o;
  var b=Dynamik.Ort(x,z);o.Feuchte=(float)Clamp(o.Feuchte+.38*b.Feuchte,0,1);o.Stoerung=Math.Max(o.Stoerung,b.Tritt);
  o.Wuchs=b.Wuchs;o.KrautRest=b.KrautRest;o.BeerenRest=b.BeerenRest;return o;
 }
}
}
