using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Aschflut;

namespace Aschflut.Fernwege {
// D36: Natuerliche Siedlungsorte und passierbare FernwegDienst.
// Reines Geländemodell und Vorschlagsauswahl; keine Szene, kein Markt, keine
// Gruendung. WegPruefstatus bleibt Ungeklaert, weil das Modell weder Kollision
// noch Tragfaehigkeit noch sichtbare Abdeckung beweist. Die eigene Aussage
// "gelaendeKorridorGeprueft" gilt nur fuer die dokumentierten Spielannahmen.
// Alle Zahlen sind Meter, Grad, Sekunden oder Anteile; Kultur ist invariant.
[Serializable] public sealed class FernwegHindernis {
 public string id,art; public WeltPunkt ort; public double radius;
}
[Serializable] public sealed class FernwegOrt {
 public string id,name; public WeltPunkt ort; public double schutzradius=20.0; public bool sonderort;
}
[Serializable] public sealed class FernwegOptionen {
 public int maxStandorte=3;
 public double mindestStandortAbstand=1200.0;
 public int zufallsversuche=1200;
 public double wasserProbeRaster=150.0;
 public int maxGewaesserProben=24;
 public double gewaesserProbenAbstand=900.0;
 public double kandidatWasserAbstand=225.0;
 public double maxWasserDistanz=260.0;
 public double bauflaecheRadius=42.0;
 public double bauflaechenToleranz=2.0;
 public double bauflaecheProbenAbstand=12.0;
 public double bauflaecheMindestFlaeche=1800.0;
 public double hochwasserMindesthoehe=2.0;
 public double hochwasserMindestabstand=60.0;
 public int produktionsProben=32;
 public double produktionsRadius=150.0;
 public double produktionsMindestanteil=0.45;
 public double maxSteigung=0.30;
 public double kantenTakt=4.0;
 public double maxKantenKruemmung=0.55;
 public double maxKantenSprunghoehe=1.60;
 public double raster=250.0;
 public double suchRand=1000.0;
 public int basisBudget=400;
 public bool basisVerwenden=true;
 public int variantenBudget=1600;
 public int maxVarianten=5;
 public int maxZielversuche=3;
 public double steigungsGewicht=2.0;
 public double feuchteGewicht=0.4;
 public double felsGewicht=0.3;
 public double waldGewicht=6.0;
 public double pruefRadius=0.85;
 public double widerlagerMindesthoehe=0.5;
 public double uferSuchweite=200.0;
 public double sonderortSchutzabstand=25.0;
 public double vorortSchutzradius=28.0;
 public double vorortAnsatzAbstand=36.0;
 public double ansatzAbstand=12.0;
 public bool vorortGesetzt=false;
 public WeltPunkt vorort;
 public List<FernwegOrt> verifizierteOrte=new List<FernwegOrt>();
 public List<FernwegHindernis> hindernisse=new List<FernwegHindernis>();
 public List<WeltSiedlungKandidat> vorgaben=new List<WeltSiedlungKandidat>();
 public void Validieren(){
  if(maxStandorte<1)throw new ArgumentException("FernwegOptionen: maxStandorte");
  if(!FernwegDienst.Zahl(mindestStandortAbstand)||mindestStandortAbstand<0)throw new ArgumentException("FernwegOptionen: mindestStandortAbstand");
  if(zufallsversuche<0)throw new ArgumentException("FernwegOptionen: zufallsversuche");
  if(!FernwegDienst.Zahl(wasserProbeRaster)||wasserProbeRaster<=0)throw new ArgumentException("FernwegOptionen: wasserProbeRaster");
  if(maxGewaesserProben<0)throw new ArgumentException("FernwegOptionen: maxGewaesserProben");
  if(!FernwegDienst.Zahl(gewaesserProbenAbstand)||gewaesserProbenAbstand<0)throw new ArgumentException("FernwegOptionen: gewaesserProbenAbstand");
  if(!FernwegDienst.Zahl(kandidatWasserAbstand)||kandidatWasserAbstand<=0)throw new ArgumentException("FernwegOptionen: kandidatWasserAbstand");
  if(!FernwegDienst.Zahl(maxWasserDistanz)||maxWasserDistanz<=0)throw new ArgumentException("FernwegOptionen: maxWasserDistanz");
  if(!FernwegDienst.Zahl(bauflaecheRadius)||bauflaecheRadius<=0)throw new ArgumentException("FernwegOptionen: bauflaecheRadius");
  if(!FernwegDienst.Zahl(bauflaechenToleranz)||bauflaechenToleranz<=0)throw new ArgumentException("FernwegOptionen: bauflaechenToleranz");
  if(!FernwegDienst.Zahl(bauflaecheProbenAbstand)||bauflaecheProbenAbstand<=0)throw new ArgumentException("FernwegOptionen: bauflaecheProbenAbstand");
  if(!FernwegDienst.Zahl(bauflaecheMindestFlaeche)||bauflaecheMindestFlaeche<=0)throw new ArgumentException("FernwegOptionen: bauflaecheMindestFlaeche");
  if(!FernwegDienst.Zahl(hochwasserMindesthoehe)||hochwasserMindesthoehe<0)throw new ArgumentException("FernwegOptionen: hochwasserMindesthoehe");
  if(!FernwegDienst.Zahl(hochwasserMindestabstand)||hochwasserMindestabstand<0)throw new ArgumentException("FernwegOptionen: hochwasserMindestabstand");
  if(produktionsProben<1)throw new ArgumentException("FernwegOptionen: produktionsProben");
  if(!FernwegDienst.Zahl(produktionsRadius)||produktionsRadius<=0)throw new ArgumentException("FernwegOptionen: produktionsRadius");
  if(!FernwegDienst.Zahl(produktionsMindestanteil)||produktionsMindestanteil<=0||produktionsMindestanteil>1)throw new ArgumentException("FernwegOptionen: produktionsMindestanteil");
  if(!FernwegDienst.Zahl(maxSteigung)||maxSteigung<=0||maxSteigung>1)throw new ArgumentException("FernwegOptionen: maxSteigung");
  if(!FernwegDienst.Zahl(kantenTakt)||kantenTakt<=0)throw new ArgumentException("FernwegOptionen: kantenTakt");
  if(!FernwegDienst.Zahl(maxKantenKruemmung)||maxKantenKruemmung<=0)throw new ArgumentException("FernwegOptionen: maxKantenKruemmung");
  if(!FernwegDienst.Zahl(maxKantenSprunghoehe)||maxKantenSprunghoehe<=0)throw new ArgumentException("FernwegOptionen: maxKantenSprunghoehe");
  if(!FernwegDienst.Zahl(raster)||raster<=0)throw new ArgumentException("FernwegOptionen: raster");
  if(!FernwegDienst.Zahl(suchRand)||suchRand<0)throw new ArgumentException("FernwegOptionen: suchRand");
  if(basisBudget<0)throw new ArgumentException("FernwegOptionen: basisBudget");
  if(variantenBudget<1)throw new ArgumentException("FernwegOptionen: variantenBudget");
  if(maxVarianten<1)throw new ArgumentException("FernwegOptionen: maxVarianten");
  if(maxZielversuche<1)throw new ArgumentException("FernwegOptionen: maxZielversuche");
  if(!FernwegDienst.Zahl(pruefRadius)||pruefRadius<=0)throw new ArgumentException("FernwegOptionen: pruefRadius");
  if(!FernwegDienst.Zahl(widerlagerMindesthoehe)||widerlagerMindesthoehe<0)throw new ArgumentException("FernwegOptionen: widerlagerMindesthoehe");
  if(!FernwegDienst.Zahl(uferSuchweite)||uferSuchweite<0)throw new ArgumentException("FernwegOptionen: uferSuchweite");
  if(!FernwegDienst.Zahl(sonderortSchutzabstand)||sonderortSchutzabstand<0)throw new ArgumentException("FernwegOptionen: sonderortSchutzabstand");
  if(!FernwegDienst.Zahl(vorortSchutzradius)||vorortSchutzradius<=0)throw new ArgumentException("FernwegOptionen: vorortSchutzradius");
  if(!FernwegDienst.Zahl(vorortAnsatzAbstand)||vorortAnsatzAbstand<=vorortSchutzradius)throw new ArgumentException("FernwegOptionen: vorortAnsatzAbstand muss groesser als vorortSchutzradius sein");
  if(!FernwegDienst.Zahl(ansatzAbstand)||ansatzAbstand<=0)throw new ArgumentException("FernwegOptionen: ansatzAbstand");
  if(vorortGesetzt&&(!FernwegDienst.Zahl(vorort.x)||!FernwegDienst.Zahl(vorort.z)))throw new ArgumentException("FernwegOptionen: vorort");
 }
}
[Serializable] public sealed class FernwegBrueckenbedarf {
 public string quelle,startId,zielId,variante,gewaesserId;
 public WeltPunkt uferA,uferB;
 public double uferAbstand,wasserstand,uferHoeheA,uferHoeheB;
 public bool widerlagerAStandfest,widerlagerBStandfest;
 public string widerlagerGrundA="",widerlagerGrundB="";
 public string offeneHuerde="Bruecke, Widerlager, Tragfaehigkeit, Kollision und sichtbare Abdeckung ungeprueft; keine befahrbare Landverbindung";
}
[Serializable] public sealed class FernwegStandort {
 public WeltSiedlungKandidat kandidat=new WeltSiedlungKandidat();
 public bool standortGeprueft,ausgewaehlt,brueckeNoetig;
 public double freieFlaeche,bauflaechenRadius,wasserDistanz,wasserPegel,hochwasserAbstand,hochwasserUeberhoehe;
 public double produktionsAnteil,zugangDistanz;
 public int produktionsProben,produktionsGesamt;
 public WeltPunkt zugangPunkt;
 public string vorortRichtung="",zielId="";
 public List<string> auswahlGruende=new List<string>();
 public List<string> ablehnungsGruende=new List<string>();
 public FernwegBrueckenbedarf bruecke;
}
[Serializable] public sealed class FernwegKorridor {
 public string id,startId,zielId,zielArt,richtung,variante,pruefgrenze;
 public List<WeltPunkt> punkte=new List<WeltPunkt>();
 public WeltHandelswegKandidat kandidat=new WeltHandelswegKandidat();
 public double laengeMeter,luftlinieMeter,maxSteigung,maxKantenKruemmung,maxKantenSprunghoehe,waldMeter;
 public bool gelaendeKorridorGeprueft,wasserfrei,steigungsfrei,kantenklar,sonderorteFrei,hindernisseFrei,brueckeNoetig;
 public List<string> offeneHuerden=new List<string>();
 public FernwegBrueckenbedarf bruecke;
}
[Serializable] public sealed class FernwegSegmentPruefung {
 public WegSegmentBefund befund=new WegSegmentBefund();
 public bool gueltig,wasserfrei,steigungOk,kantenOk,sonderorteOk,hindernisseOk,befahrbar,brueckeNoetig;
 public double laenge,maxSteigung,maxKantenKruemmung,maxKantenSprunghoehe,wassertiefe,waldMeter;
 public string gewaesserId,grund="";
 public List<string> gruende=new List<string>();
 public FernwegBrueckenbedarf bruecke;
}
[Serializable] public sealed class FernwegErgebnis {
 public string version="aschflut.fernwege.1";
 public int saat,kandidatenVersuche,kandidatenGefunden,arbeit,schritte;
 public bool fertig;
 public string pruefgrenze="Gelaendemodell: Steigung, Kanten, Wasser, Sonderorte; Kollision, Tragfaehigkeit und sichtbare Abdeckung ungeprueft";
 public List<FernwegStandort> standorte=new List<FernwegStandort>();
 public List<FernwegKorridor> korridore=new List<FernwegKorridor>();
 public List<FernwegBrueckenbedarf> bruecken=new List<FernwegBrueckenbedarf>();
 public WeltHandelsvorschlaege handelsvorschlaege=new WeltHandelsvorschlaege();
 public string Protokoll(){return FernwegDienst.Protokoll(this);}
 public List<FernwegStandort> AusgewaehlteStandorte(){
  var liste=new List<FernwegStandort>();
  if(standorte!=null)foreach(var s in standorte)if(s!=null&&s.ausgewaehlt)liste.Add(s);
  return liste;
 }
}

// Parameterisiertes Test-Gelaende. Der Teich liegt nur in der inneren
// Bestandsbox und dient der echten Widerlager-Regelpruefung.
internal sealed class FernwegPruefBestand:IWeltBestand {
 public bool teich;
 readonly double hoehe,gefaelleX,gefaelleZ;
 public FernwegPruefBestand(double hoehe,double gefaelleX,double gefaelleZ,bool teich){
  this.hoehe=hoehe;this.gefaelleX=gefaelleX;this.gefaelleZ=gefaelleZ;this.teich=teich;
 }
 static double Glatt(double t){t=Math.Max(0.0,Math.Min(1.0,t));return t*t*(3.0-2.0*t);}
 public double Hoehe(double x,double z){
  if(teich){double r=Math.Sqrt(x*x+z*z);if(r<=50.0)return 30.0;if(r<150.0)return 30.0+12.0*Glatt((r-50.0)/100.0);return 42.0;}
  return hoehe+gefaelleX*x+gefaelleZ*z;
 }
 public bool Wasser(double x,double z,out double stand){
  if(teich&&x*x+z*z<50.0*50.0){stand=35.0;return true;}
  stand=0.0;return false;
 }
 public bool Biotop(double x,double z,out WeltBestandBiotop wert){wert=default(WeltBestandBiotop);return false;}
}

internal sealed class FernwegProfil {
 public string Name;
 public double OffsetX,OffsetZ,SteigungsGewicht,FeuchteGewicht,FelsGewicht,WaldGewicht,MaxSteigung;
}
internal sealed class FernwegKontext {
 public readonly FernwegOptionen o;
 public readonly WeltPunkt vorort;
 public readonly List<FernwegOrt> schutzorte=new List<FernwegOrt>();
 public readonly List<FernwegOrt> sperren=new List<FernwegOrt>();
 public readonly List<FernwegHindernis> waelder=new List<FernwegHindernis>();
 public FernwegKontext(FernwegOptionen optionen){
  o=optionen??throw new ArgumentNullException("optionen");
  vorort=FernwegDienst.VorortOrt(o);
  schutzorte.Add(new FernwegOrt{id=StauVorort.Id,name=StauVorort.Name,ort=vorort,schutzradius=o.vorortSchutzradius,sonderort=true});
  if(o.verifizierteOrte!=null)foreach(var q in o.verifizierteOrte){
   if(q==null)continue;if(q.id==StauVorort.Id)continue;
   schutzorte.Add(new FernwegOrt{id=q.id,name=q.name,ort=q.ort,schutzradius=Math.Max(q.schutzradius,12.0),sonderort=true});
  }
  if(o.hindernisse!=null)foreach(var h in o.hindernisse){
   if(h==null)continue;
   if(h.art=="wald"){waelder.Add(h);continue;}
   if(h.art=="sperre"){sperren.Add(new FernwegOrt{id=h.id,ort=h.ort,schutzradius=Math.Max(h.radius,1.0)});continue;}
   if(h.art=="sonderort"||string.IsNullOrEmpty(h.art)){
    var q=new FernwegOrt{id=h.id,ort=h.ort,schutzradius=Math.Max(h.radius,o.sonderortSchutzabstand),sonderort=true};
    schutzorte.Add(q);
   }
  }
 }
 public bool InSchutzort(double x,double z,double zusatz,out FernwegOrt treffer){
  treffer=null;
  foreach(var q in schutzorte){double dx=x-q.ort.x,dz=z-q.ort.z;double r=q.schutzradius+zusatz;if(dx*dx+dz*dz<r*r){treffer=q;return true;}}
  return false;
 }
 public bool InSperre(double x,double z,double zusatz,out FernwegOrt treffer){
  treffer=null;
  foreach(var q in sperren){double dx=x-q.ort.x,dz=z-q.ort.z;double r=q.schutzradius+zusatz;if(dx*dx+dz*dz<r*r){treffer=q;return true;}}
  return false;
 }
 public bool InWald(double x,double z){
  foreach(var q in waelder){double dx=x-q.ort.x,dz=z-q.ort.z;if(dx*dx+dz*dz<q.radius*q.radius)return true;}
  return false;
 }
}
internal sealed class FernwegKantenBefund {
 public bool Erlaubt,Gueltig,Wasserfrei,SteigungOk,KantenOk,SonderorteOk,HindernisseOk;
 public double Laenge,MaxSteigung,MaxKruemmung,MaxSprunghoehe,Wassertiefe,WaldMeter,FeuchteSumme,FelsSumme,Kosten;
 public int LandProben,WasserProben;
 public string GewaesserId=null,Grund="";
 public WegSegmentBefund Befund;
}

public static class FernwegDienst {
 public const string Version="aschflut.fernwege.1";
 internal static bool Zahl(double v){return !double.IsNaN(v)&&!double.IsInfinity(v);}
 internal static double Dist(WeltPunkt a,WeltPunkt b){double dx=a.x-b.x,dz=a.z-b.z;return Math.Sqrt(dx*dx+dz*dz);}
 internal static double DistKoord(double ax,double az,double bx,double bz){double dx=ax-bx,dz=az-bz;return Math.Sqrt(dx*dx+dz*dz);}
 public static WeltPunkt StandardVorort(){var m=StauVorort.Markt;return new WeltPunkt(m.x,m.y);}
 internal static WeltPunkt VorortOrt(FernwegOptionen o){return o!=null&&o.vorortGesetzt?o.vorort:StandardVorort();}
 internal static string Inv(string muster,params object[] werte){return string.Format(CultureInfo.InvariantCulture,muster,werte);}
 static void Grund(FernwegKantenBefund k,string text){if(string.IsNullOrEmpty(text))return;if(k.Grund.Length==0)k.Grund=text;else k.Grund+="; "+text;}
 static WeltSiedlungKandidat KloneKandidat(WeltSiedlungKandidat q){
  if(q==null)throw new ArgumentNullException("vorschlag");
  return new WeltSiedlungKandidat{id=q.id,wasserId=q.wasserId,ort=q.ort,wasser=q.wasser,hoehe=q.hoehe,
   wasserDistanz=q.wasserDistanz,hoehenAbstand=q.hoehenAbstand,hang=q.hang,feuchte=q.feuchte,fels=q.fels,wert=q.wert,
   gegruendet=false,wasserzugangGeprueft=false,hochwasserGeprueft=false,produktionGeprueft=false};
 }
 static void Ablehnen(FernwegStandort s,string grund){s.standortGeprueft=false;s.ausgewaehlt=false;s.ablehnungsGruende.Add(grund);}
 internal static bool FindeWasser(Weltmodell welt,WeltPunkt zentrum,double maxD,out WeltPunkt wasser,out double distanz,out string id,out double pegel){
  wasser=default(WeltPunkt);distanz=double.PositiveInfinity;id=null;pegel=0.0;
  const int dirs=16;const double takt=20.0;
  for(double ring=takt;ring<=maxD+1e-9;ring+=takt){
   double best=double.PositiveInfinity;int bestD=-1;
   for(int d=0;d<dirs;d++){
    double w=d*(2.0*Math.PI/dirs);double xx=zentrum.x+Math.Cos(w)*ring,zz=zentrum.z+Math.Sin(w)*ring;
    var q=welt.Ort(xx,zz);
    if(q.Gueltig&&q.Wasser&&ring<best){best=ring;bestD=d;}
   }
   if(bestD>=0){
    double w=bestD*(2.0*Math.PI/dirs),ux=Math.Cos(w),uz=Math.Sin(w);
    double start=Math.Max(0.0,best-takt);
    for(double rr=start;rr<=best+1e-9;rr+=2.0){
     var q=welt.Ort(zentrum.x+ux*rr,zentrum.z+uz*rr);
     if(q.Gueltig&&q.Wasser){
      wasser=new WeltPunkt(zentrum.x+ux*rr,zentrum.z+uz*rr);distanz=rr;id=q.GewaesserId;pegel=q.Wasserstand;
      return true;
     }
    }
    var q2=welt.Ort(zentrum.x+ux*best,zentrum.z+uz*best);
    wasser=new WeltPunkt(zentrum.x+ux*best,zentrum.z+uz*best);distanz=best;id=q2.GewaesserId;pegel=q2.Wasserstand;
    return true;
   }
  }
  return false;
 }
 static List<FernwegProfil> Profile(FernwegOptionen o){
  var l=new List<FernwegProfil>();
  l.Add(new FernwegProfil{Name="hoehen",OffsetX=0.0,OffsetZ=0.0,SteigungsGewicht=Math.Max(5.0,o.steigungsGewicht),FeuchteGewicht=o.feuchteGewicht,FelsGewicht=Math.Max(0.5,o.felsGewicht),WaldGewicht=o.waldGewicht*0.5,MaxSteigung=o.maxSteigung});
  l.Add(new FernwegProfil{Name="fluesse",OffsetX=o.raster*0.5,OffsetZ=0.0,SteigungsGewicht=o.steigungsGewicht,FeuchteGewicht=Math.Max(5.0,o.feuchteGewicht),FelsGewicht=o.felsGewicht,WaldGewicht=o.waldGewicht*0.3,MaxSteigung=o.maxSteigung});
  l.Add(new FernwegProfil{Name="waelder",OffsetX=0.0,OffsetZ=o.raster*0.5,SteigungsGewicht=o.steigungsGewicht,FeuchteGewicht=o.feuchteGewicht,FelsGewicht=o.felsGewicht,WaldGewicht=o.waldGewicht*4.0,MaxSteigung=o.maxSteigung});
  l.Add(new FernwegProfil{Name="sonstige",OffsetX=o.raster*0.5,OffsetZ=o.raster*0.5,SteigungsGewicht=Math.Max(3.0,o.steigungsGewicht),FeuchteGewicht=Math.Max(1.0,o.feuchteGewicht),FelsGewicht=Math.Max(2.0,o.felsGewicht),WaldGewicht=o.waldGewicht*1.5,MaxSteigung=o.maxSteigung});
  l.Add(new FernwegProfil{Name="allgemein",OffsetX=o.raster*0.5,OffsetZ=-o.raster*0.5,SteigungsGewicht=o.steigungsGewicht,FeuchteGewicht=o.feuchteGewicht,FelsGewicht=o.felsGewicht,WaldGewicht=o.waldGewicht,MaxSteigung=o.maxSteigung});
  return l;
 }
 internal static FernwegKantenBefund PruefeKante(Weltmodell welt,WegsegmentPruefer pruefer,FernwegKontext ktx,WeltPunkt a,WeltPunkt b,FernwegOptionen o,FernwegProfil profil,bool mitSonderorten,bool mitHindernissen,bool mitWald){
  var k=new FernwegKantenBefund();
  var befund=pruefer.Pruefe(a,b,o.pruefRadius);
  k.Befund=befund;k.Laenge=befund.Laenge;k.MaxSteigung=befund.MaxSteigung;k.Wassertiefe=befund.MaxWassertiefe;k.GewaesserId=befund.GewaesserId;
  k.Gueltig=true;k.Wasserfrei=true;k.SteigungOk=true;k.KantenOk=true;k.SonderorteOk=true;k.HindernisseOk=true;
  if(befund.Status==WegPruefstatus.Gesperrt){k.Gueltig=false;Grund(k,"Modell gesperrt: "+befund.Grund);}
  if(!Zahl(k.Laenge)||k.Laenge<0.01){k.Gueltig=false;k.Erlaubt=false;Grund(k,"Leeres Segment");return k;}
  int n=Math.Max(1,(int)Math.Ceiling(k.Laenge/o.kantenTakt));double dx=b.x-a.x,dz=b.z-a.z;
  double hVor2=0.0,hVor1=0.0;
  for(int i=0;i<=n;i++){
   double t=(double)i/n;double px=a.x+dx*t,pz=a.z+dz*t;
   var q=welt.Ort(px,pz);
   if(!q.Gueltig){k.Gueltig=false;k.Wasserfrei=false;Grund(k,"Ausserhalb der Welt");break;}
   if(q.Wasser){k.WasserProben++;if(k.GewaesserId==null)k.GewaesserId=q.GewaesserId;if(q.Wassertiefe>k.Wassertiefe)k.Wassertiefe=q.Wassertiefe;}
   else{k.LandProben++;k.FeuchteSumme+=q.Feuchte;k.FelsSumme+=q.SubstratFels;}
   if(i>0){double delta=Math.Abs(q.Hoehe-hVor1);if(delta>k.MaxSprunghoehe)k.MaxSprunghoehe=delta;}
   if(i>1){double kruemm=Math.Abs(hVor1-0.5*(hVor2+q.Hoehe));if(kruemm>k.MaxKruemmung)k.MaxKruemmung=kruemm;}
   hVor2=hVor1;hVor1=q.Hoehe;
   if(mitSonderorten){FernwegOrt treffer;if(ktx.InSchutzort(px,pz,o.pruefRadius,out treffer)){k.SonderorteOk=false;Grund(k,"Sonderort-Konflikt: "+treffer.id);}}
   if(mitHindernissen){FernwegOrt treffer;if(ktx.InSperre(px,pz,o.pruefRadius,out treffer)){k.HindernisseOk=false;Grund(k,"Hindernis: "+treffer.id);}}
   if(mitWald&&i>0&&ktx.InWald(px,pz))k.WaldMeter+=(k.Laenge/n);
  }
  k.Wasserfrei=k.Gueltig&&k.WasserProben==0&&befund.GewaesserId==null&&befund.MaxWassertiefe<=0.0;
  k.SteigungOk=befund.Status!=WegPruefstatus.Gesperrt&&befund.MaxSteigung<=profil.MaxSteigung+1e-9;
  double harteKante=Math.Max(o.maxKantenSprunghoehe,profil.MaxSteigung*o.kantenTakt*1.25+0.2);
  k.KantenOk=k.MaxKruemmung<=o.maxKantenKruemmung+1e-9&&k.MaxSprunghoehe<=harteKante+1e-9;
  if(!k.Wasserfrei)Grund(k,"Gewaesser"+(k.GewaesserId!=null?" "+k.GewaesserId:"")+" (Bruecke noetig)");
  if(!k.SteigungOk)Grund(k,"Steigung "+k.MaxSteigung.ToString("F2",CultureInfo.InvariantCulture)+" > "+profil.MaxSteigung.ToString("F2",CultureInfo.InvariantCulture));
  if(!k.KantenOk)Grund(k,"Gelaendekante Kruemmung "+k.MaxKruemmung.ToString("F2",CultureInfo.InvariantCulture)+" Sprung "+k.MaxSprunghoehe.ToString("F2",CultureInfo.InvariantCulture));
  k.Erlaubt=k.Gueltig&&k.Wasserfrei&&k.SteigungOk&&k.KantenOk&&k.SonderorteOk&&k.HindernisseOk;
  if(!k.Erlaubt&&k.Grund.Length==0)Grund(k,"Kollision, Tragfaehigkeit und Wasserlage ungeprueft");
  double avgF=k.LandProben>0?k.FeuchteSumme/k.LandProben:1.0;
  double avgR=k.LandProben>0?k.FelsSumme/k.LandProben:1.0;
  k.Kosten=k.Erlaubt?k.Laenge*(1.0+profil.SteigungsGewicht*k.MaxSteigung+profil.FeuchteGewicht*avgF+profil.FelsGewicht*avgR)+k.WaldMeter*profil.WaldGewicht:double.PositiveInfinity;
  return k;
 }
 internal static bool WiderlagerOk(Weltmodell welt,WeltPunkt p,double pegel,FernwegOptionen o,out string grund){
  grund="";
  var q=welt.Ort(p.x,p.z);
  if(!q.Gueltig){grund="Widerlager ausserhalb der Welt";return false;}
  if(q.Wasser){grund="Widerlager im Wasser";return false;}
  if(q.Hoehe<pegel+o.widerlagerMindesthoehe){grund="Widerlager nicht ueber Hochwassermass";return false;}
  double maxHang=0.0;
  for(int i=0;i<8;i++){
   double w=i*(Math.PI/4.0);var n=welt.Ort(p.x+Math.Cos(w)*12.0,p.z+Math.Sin(w)*12.0);
   if(!n.Gueltig){grund="Widerlagerrand ungueltig";return false;}
   double hang=Math.Abs(n.Hoehe-q.Hoehe)/12.0;if(hang>maxHang)maxHang=hang;
  }
  if(maxHang>o.maxSteigung){grund="Hang am Widerlager "+maxHang.ToString("F2",CultureInfo.InvariantCulture);return false;}
  return true;
 }
 internal static FernwegBrueckenbedarf BaueBrueckenbedarf(Weltmodell welt,WeltPunkt a,WeltPunkt b,FernwegOptionen o,string quelle,string startId,string zielId,string variante){
  double dx=b.x-a.x,dz=b.z-a.z;double l=Math.Sqrt(dx*dx+dz*dz);
  if(l<0.01)return null;
  double ux=dx/l,uz=dz/l;
  double extA=o.uferSuchweite,extB=o.uferSuchweite;
  double sx=a.x-ux*extA,sz=a.z-uz*extA,total=l+extA+extB;
  double takt=Math.Max(1.0,o.kantenTakt);int n=Math.Max(2,(int)Math.Ceiling(total/takt));
  var punkte=new List<WeltPunkt>();var wasser=new List<bool>();var hoehen=new List<double>();var pegelListe=new List<double>();var ids=new List<string>();
  for(int i=0;i<=n;i++){
   double t=(double)i/n;double px=sx+ux*total*t,pz=sz+uz*total*t;
   var q=welt.Ort(px,pz);
   punkte.Add(new WeltPunkt(px,pz));hoehen.Add(q.Gueltig?q.Hoehe:double.NaN);wasser.Add(q.Gueltig&&q.Wasser);pegelListe.Add(q.Gueltig&&q.Wasser?q.Wasserstand:0.0);ids.Add(q.GewaesserId);
  }
  double mitte=extA+l*0.5;int besterStart=-1,besterEnde=-1;double besterAbstand=double.PositiveInfinity;
  int i2=0;double schrittLaenge=total/n;
  while(i2<=n){
   if(!wasser[i2]){i2++;continue;}
   int start=i2;while(i2<=n&&wasser[i2])i2++;int ende=i2-1;
   double laufMitte=schrittLaenge*0.5*(start+ende);
   double md=Math.Abs(laufMitte-mitte);
   if(md<besterAbstand){besterAbstand=md;besterStart=start;besterEnde=ende;}
  }
  if(besterStart<0)return null;
  double pegel=0.0;string gid=null;
  for(int j=besterStart;j<=besterEnde;j++){if(pegelListe[j]>pegel)pegel=pegelListe[j];if(gid==null&&!string.IsNullOrEmpty(ids[j]))gid=ids[j];}
  WeltPunkt uferA=default(WeltPunkt),uferB=default(WeltPunkt);bool flagA=false,flagB=false;bool habA=false,habB=false;string grundA="kein Ufer gefunden",grundB="kein Ufer gefunden";double hA=0.0,hB=0.0;
  for(int j=besterStart-1;j>=0;j--){
   if(wasser[j])continue;
   if(!Zahl(hoehen[j]))continue;
   if(!habA){uferA=punkte[j];hA=hoehen[j];habA=true;grundA="Widerlager nicht geprueft";}
   if(hoehen[j]>=pegel+o.widerlagerMindesthoehe){uferA=punkte[j];hA=hoehen[j];habA=true;flagA=WiderlagerOk(welt,punkte[j],pegel,o,out grundA);break;}
  }
  for(int j=besterEnde+1;j<=n;j++){
   if(wasser[j])continue;
   if(!Zahl(hoehen[j]))continue;
   if(!habB){uferB=punkte[j];hB=hoehen[j];habB=true;grundB="Widerlager nicht geprueft";}
   if(hoehen[j]>=pegel+o.widerlagerMindesthoehe){uferB=punkte[j];hB=hoehen[j];habB=true;flagB=WiderlagerOk(welt,punkte[j],pegel,o,out grundB);break;}
  }
  // Fallback: naechster trockener Punkt am Gewaesserrand, damit die offene Huerde
  // mit darstellbaren Uferpunkten gemeldet wird.
  if(!habA){for(int j=besterStart-1;j>=0;j--)if(!wasser[j]){uferA=punkte[j];hA=hoehen[j];habA=true;break;}}
  if(!habB){for(int j=besterEnde+1;j<=n;j++)if(!wasser[j]){uferB=punkte[j];hB=hoehen[j];habB=true;break;}}
  var br=new FernwegBrueckenbedarf{quelle=quelle,startId=startId,zielId=zielId,variante=variante,gewaesserId=gid,uferA=uferA,uferB=uferB,wasserstand=pegel,
   uferHoeheA=hA,uferHoeheB=hB,widerlagerAStandfest=flagA,widerlagerBStandfest=flagB,widerlagerGrundA=grundA,widerlagerGrundB=grundB};
  br.uferAbstand=Dist(uferA,uferB);
  return br;
 }
 public static FernwegSegmentPruefung PruefeSegment(Weltmodell welt,WeltPunkt a,WeltPunkt b,FernwegOptionen optionen=null){
  if(welt==null)throw new ArgumentNullException("welt");
  if(optionen==null)optionen=new FernwegOptionen();optionen.Validieren();
  var ktx=new FernwegKontext(optionen);var pruefer=new WegsegmentPruefer(welt);
  var profil=new FernwegProfil{Name="standard",OffsetX=0.0,OffsetZ=0.0,SteigungsGewicht=optionen.steigungsGewicht,FeuchteGewicht=optionen.feuchteGewicht,FelsGewicht=optionen.felsGewicht,WaldGewicht=optionen.waldGewicht,MaxSteigung=optionen.maxSteigung};
  var k=PruefeKante(welt,pruefer,ktx,a,b,optionen,profil,true,true,true);
  var r=new FernwegSegmentPruefung{befund=k.Befund,gueltig=k.Gueltig,wasserfrei=k.Wasserfrei,steigungOk=k.SteigungOk,kantenOk=k.KantenOk,sonderorteOk=k.SonderorteOk,hindernisseOk=k.HindernisseOk,
   laenge=k.Laenge,maxSteigung=k.MaxSteigung,maxKantenKruemmung=k.MaxKruemmung,maxKantenSprunghoehe=k.MaxSprunghoehe,wassertiefe=k.Wassertiefe,waldMeter=k.WaldMeter,
   gewaesserId=k.GewaesserId,grund=k.Grund};
  if(!string.IsNullOrEmpty(k.Grund))r.gruende.Add(k.Grund);
  if(!k.Wasserfrei){
   r.brueckeNoetig=true;
   r.bruecke=BaueBrueckenbedarf(welt,a,b,optionen,"segment","","","standard");
   if(r.bruecke!=null)r.gruende.Add(r.bruecke.offeneHuerde);
  }
  r.befahrbar=k.Erlaubt&&k.Wasserfrei;
  return r;
 }
 internal static FernwegStandort PruefeStandortIntern(Weltmodell welt,WeltSiedlungKandidat vorschlag,FernwegOptionen o,FernwegKontext ktx,IList<FernwegStandort> bereits){
  var s=new FernwegStandort();var k=KloneKandidat(vorschlag);s.kandidat=k;
  if(!Zahl(k.ort.x)||!Zahl(k.ort.z)){Ablehnen(s,"Ungueltige Koordinaten");return s;}
  if(string.IsNullOrEmpty(k.id))k.id="vorschlag."+((long)Math.Round(k.ort.x)).ToString(CultureInfo.InvariantCulture)+"."+((long)Math.Round(k.ort.z)).ToString(CultureInfo.InvariantCulture);
  if(k.ort.x<-Weltmodell.Grenze||k.ort.x>=Weltmodell.Grenze||k.ort.z<-Weltmodell.Grenze||k.ort.z>=Weltmodell.Grenze){Ablehnen(s,"Ausserhalb der Welt");return s;}
  var zentrum=welt.Ort(k.ort.x,k.ort.z);
  if(!zentrum.Gueltig){Ablehnen(s,"Ort ungueltig");return s;}
  if(zentrum.Wasser){Ablehnen(s,"Standort im Wasser");return s;}
  foreach(var q in ktx.schutzorte){
   double d=Dist(k.ort,q.ort);
   if(d<q.schutzradius+o.sonderortSchutzabstand){Ablehnen(s,"Sonderort-Konflikt: "+q.id+" Abstand "+Inv("{0:F1}",d));return s;}
  }
  if(bereits!=null)foreach(var a in bereits){
   if(a==null||a.kandidat==null)continue;
   if(a.kandidat.id==k.id){Ablehnen(s,"Doppelstandort: gleiche Id "+k.id);return s;}
   double ab=Dist(k.ort,a.kandidat.ort);
   if(ab<o.mindestStandortAbstand){Ablehnen(s,"Doppelstandort: Abstand "+Inv("{0:F1}",ab)+" < "+Inv("{0:F1}",o.mindestStandortAbstand));return s;}
  }
  double hang=0.0;double[] ax={12.0,-12.0,0.0,0.0,8.5,8.5,-8.5,-8.5},az={0.0,0.0,12.0,-12.0,8.5,-8.5,8.5,-8.5};
  for(int j=0;j<ax.Length;j++){
   var h=welt.Ort(k.ort.x+ax[j],k.ort.z+az[j]);if(!h.Gueltig){Ablehnen(s,"Umgebung ausserhalb der Welt");return s;}
   double st=Math.Abs(h.Hoehe-zentrum.Hoehe)/12.0;if(st>hang)hang=st;
  }
  k.hoehe=zentrum.Hoehe;k.hang=hang;k.feuchte=zentrum.Feuchte;k.fels=zentrum.SubstratFels;
  if(hang>0.18){Ablehnen(s,"Gelaende zu steil am Standort: "+Inv("{0:F2}",hang));return s;}
  // Sichere freie Flaeche fuer Haeuser: konservatives Probenraster, nur trockene
  // und gegenueber dem Mittelpunkt hoehennahe Punkte zaehlen.
  double rasterA=o.bauflaecheProbenAbstand;int nr=(int)Math.Floor(o.bauflaecheRadius/rasterA);int trocken=0,gesamt=0;
  for(int dz=-nr;dz<=nr;dz++)for(int dx=-nr;dx<=nr;dx++){
   double px=dx*rasterA,pz=dz*rasterA;if(px*px+pz*pz>o.bauflaecheRadius*o.bauflaecheRadius+1e-9)continue;gesamt++;
   var q=welt.Ort(k.ort.x+px,k.ort.z+pz);
   if(q.Gueltig&&!q.Wasser&&Math.Abs(q.Hoehe-zentrum.Hoehe)<=o.bauflaechenToleranz+1e-9)trocken++;
  }
  s.freieFlaeche=trocken*rasterA*rasterA;s.bauflaechenRadius=o.bauflaecheRadius;
  if(s.freieFlaeche+1e-9<o.bauflaecheMindestFlaeche){Ablehnen(s,"Flaeche fuer Haeuser zu klein: "+Inv("{0:F0}",s.freieFlaeche)+" m2 < "+Inv("{0:F0}",o.bauflaecheMindestFlaeche)+" m2");return s;}
  WeltPunkt wp;double wd;string wid;double pegel;
  if(!FindeWasser(welt,k.ort,o.maxWasserDistanz,out wp,out wd,out wid,out pegel)){Ablehnen(s,"Kein Wasserzugang innerhalb "+Inv("{0:F0}",o.maxWasserDistanz)+" m");return s;}
  var wq=welt.Ort(wp.x,wp.z);
  if(!wq.Gueltig||!wq.Wasser||wq.GewaesserId!=wid){Ablehnen(s,"Wasserpunkt nicht verifiziert");return s;}
  k.wasser=wp;k.wasserId=wid;k.wasserDistanz=wd;k.hoehenAbstand=zentrum.Hoehe-pegel;
  s.wasserDistanz=wd;s.wasserPegel=pegel;s.hochwasserAbstand=wd;s.hochwasserUeberhoehe=zentrum.Hoehe-pegel;
  double mindAbstand=Math.Max(o.hochwasserMindestabstand,o.bauflaecheRadius+15.0);
  if(zentrum.Hoehe-pegel+1e-9<o.hochwasserMindesthoehe){Ablehnen(s,"Hochwasserabstand zu gering: Ueberhoehe "+Inv("{0:F2}",zentrum.Hoehe-pegel)+" m < "+Inv("{0:F2}",o.hochwasserMindesthoehe)+" m");return s;}
  if(wd+1e-9<mindAbstand){Ablehnen(s,"Hochwasserabstand zu gering: Wasserabstand "+Inv("{0:F1}",wd)+" m < "+Inv("{0:F1}",mindAbstand)+" m");return s;}
  // Wasserzugang: direkter, oberflaechennaher Landweg zum Ufer pruefen.
  bool zugang=false;WeltPunkt zugangPunkt=default(WeltPunkt);double zugangD=0.0;
  double startWinkel=Math.Atan2(wp.z-k.ort.z,wp.x-k.ort.x);
  for(int versuch=0;versuch<17&&!zugang;versuch++){
   double winkel=versuch==0?startWinkel:startWinkel+versuch*(2.0*Math.PI/16.0);
   double ux=Math.Cos(winkel),uz=Math.Sin(winkel);double treffer=-1.0;
   for(double rr=2.0;rr<=o.maxWasserDistanz+10.0;rr+=2.0){
    var q=welt.Ort(k.ort.x+ux*rr,k.ort.z+uz*rr);if(!q.Gueltig)break;if(q.Wasser){treffer=rr;break;}
   }
   if(treffer<0.0)continue;
   double sr=treffer-1.0;WeltPunkt shore=default(WeltPunkt);bool land=false;
   for(int schritt=0;schritt<8&&!land;schritt++){
    double rr=Math.Max(0.5,sr-schritt);var q=welt.Ort(k.ort.x+ux*rr,k.ort.z+uz*rr);
    if(q.Gueltig&&!q.Wasser){shore=new WeltPunkt(k.ort.x+ux*rr,k.ort.z+uz*rr);land=true;zugangD=rr;}
   }
   if(!land)continue;
   var pruef=new WegsegmentPruefer(welt);
   var kant=PruefeKante(welt,pruef,ktx,k.ort,shore,o,new FernwegProfil{Name="wasserzugang",OffsetX=0.0,OffsetZ=0.0,SteigungsGewicht=0.0,FeuchteGewicht=0.0,FelsGewicht=0.0,WaldGewicht=0.0,MaxSteigung=o.maxSteigung},false,false,false);
   if(kant.Erlaubt&&kant.Wasserfrei){zugang=true;zugangPunkt=shore;}
  }
  if(!zugang){Ablehnen(s,"Wasserzugang nicht begehbar");return s;}
  k.wasserzugangGeprueft=true;s.zugangPunkt=zugangPunkt;s.zugangDistanz=Dist(k.ort,zugangPunkt);
  // Lokale Produktion: Acker-/Weide-/Sammelflaeche im Umkreis, Wasser liefert Fischerei.
  int ringe=Math.Max(1,(o.produktionsProben+15)/16);int proben=0,produktiv=0;
  for(int ring=1;ring<=ringe;ring++){
   double rr=o.produktionsRadius*(0.4+0.6*ring/ringe);
   for(int d=0;d<16;d++){
    double w=d*(2.0*Math.PI/16.0);var q=welt.Ort(k.ort.x+Math.Cos(w)*rr,k.ort.z+Math.Sin(w)*rr);proben++;
    if(q.Gueltig&&!q.Wasser&&q.SubstratFels<=0.85f&&q.Feuchte>=0.10f&&q.Feuchte<=0.92f)produktiv++;
   }
  }
  s.produktionsProben=produktiv;s.produktionsGesamt=proben;s.produktionsAnteil=proben>0?(double)produktiv/proben:0.0;
  if(s.produktionsAnteil+1e-9<o.produktionsMindestanteil){Ablehnen(s,"Lokale Produktion zu gering: "+produktiv+"/"+proben+" Proben");return s;}
  k.produktionGeprueft=true;k.hochwasserGeprueft=true;k.gegruendet=false;
  s.standortGeprueft=true;
  s.auswahlGruende.Add("Flaeche: "+Inv("{0:F0}",s.freieFlaeche)+" m2 sicher frei im Radius "+Inv("{0:F0}",o.bauflaecheRadius)+" m");
  s.auswahlGruende.Add("Wasserzugang: "+wid+" in "+Inv("{0:F1}",wd)+" m, begehbar bis "+Inv("{0:F1}",s.zugangDistanz)+" m");
  s.auswahlGruende.Add("Hochwasser (Spielannahme): "+Inv("{0:F2}",s.hochwasserUeberhoehe)+" m ueber Pegel, "+Inv("{0:F1}",wd)+" m Abstand");
  s.auswahlGruende.Add("Lokale Produktion: "+produktiv+"/"+proben+" Proben ("+Inv("{0:P0}",s.produktionsAnteil)+")");
  return s;
 }
 public static FernwegStandort PruefeStandort(Weltmodell welt,WeltSiedlungKandidat vorschlag,FernwegOptionen optionen=null,IList<FernwegStandort> bereitsAusgewaehlt=null){
  if(welt==null)throw new ArgumentNullException("welt");
  if(vorschlag==null)throw new ArgumentNullException("vorschlag");
  if(optionen==null)optionen=new FernwegOptionen();optionen.Validieren();
  var ktx=new FernwegKontext(optionen);
  return PruefeStandortIntern(welt,vorschlag,optionen,ktx,bereitsAusgewaehlt);
 }
 // Oeffentliche Korridorsuche mit Varianten. Liefert nur einen vollstaendig
 // geprueften Gelaendekorridor oder null; Brueckenbedarf wird getrennt gemeldet.
 public static FernwegKorridor SucheKorridor(Weltmodell welt,WeltPunkt start,WeltPunkt ziel,FernwegOptionen optionen=null){
  if(welt==null)throw new ArgumentNullException("welt");
  if(optionen==null)optionen=new FernwegOptionen();optionen.Validieren();
  var ktx=new FernwegKontext(optionen);string grund=null;FernwegBrueckenbedarf br=null;
  return SucheKorridorIntern(welt,start,ziel,optionen,ktx,"start","ziel","ziel","",out grund,out br);
 }
 internal static FernwegKorridor SucheKorridorIntern(Weltmodell welt,WeltPunkt start,WeltPunkt ziel,FernwegOptionen o,FernwegKontext ktx,string startId,string zielId,string zielArt,string richtung,out string grund,out FernwegBrueckenbedarf bruecke){
  // Hinweis: Wird nur intern aus dem Planer und der oeffentlichen Suche gerufen.
  grund="";bruecke=null;
  if(!Zahl(start.x)||!Zahl(start.z)||!Zahl(ziel.x)||!Zahl(ziel.z)){grund="Ungueltige Endpunkte";return null;}
  if(start.x<-Weltmodell.Grenze||start.x>=Weltmodell.Grenze||start.z<-Weltmodell.Grenze||start.z>=Weltmodell.Grenze){grund="Start ausserhalb der Welt";return null;}
  if(ziel.x<-Weltmodell.Grenze||ziel.x>=Weltmodell.Grenze||ziel.z<-Weltmodell.Grenze||ziel.z>=Weltmodell.Grenze){grund="Ziel ausserhalb der Welt";return null;}
  var pruefer=new WegsegmentPruefer(welt);
  string letzterGrund="";
  if(o.basisVerwenden&&o.basisBudget>0){
   var sk=new WeltSiedlungKandidat{id=startId,ort=start};
   var zk=new WeltSiedlungKandidat{id=zielId,ort=ziel};
   var ws=new WeltWegsuche(welt,sk,zk);ws.Schritt(o.basisBudget);
   if(ws.Fertig&&ws.Ergebnis!=null&&ws.Ergebnis.punkte!=null){
    var profil=new FernwegProfil{Name="basis",OffsetX=0.0,OffsetZ=0.0,SteigungsGewicht=o.steigungsGewicht,FeuchteGewicht=o.feuchteGewicht,FelsGewicht=o.felsGewicht,WaldGewicht=o.waldGewicht,MaxSteigung=o.maxSteigung};
    var kor=PruefePfad(welt,pruefer,ktx,ws.Ergebnis.punkte,o,profil,"basis_handelsplaner",startId,zielId,zielArt,richtung,out letzterGrund);
    if(kor!=null){bruecke=null;return kor;}
    if(string.IsNullOrEmpty(letzterGrund))letzterGrund="Basisroute nicht befahrbar";
   } else letzterGrund="Basisroute nicht innerhalb des Budgets abgeschlossen";
  }
  var profile=Profile(o);int anzahl=Math.Min(o.maxVarianten,profile.Count);
  FernwegBrueckenbedarf besteBr=null;
  for(int vi=0;vi<anzahl;vi++){
   var astar=new FernwegAStar(welt,pruefer,ktx,start,ziel,o,profile[vi]);
   astar.Suche(o.variantenBudget);
   string g=letzterGrund;
   if(astar.ZielKnoten!=null){
    var info=BaueKorridor(astar,o,ktx,pruefer,startId,zielId,zielArt,richtung,profile[vi].Name);
    if(info!=null){bruecke=null;return info;}
    g="Korridor nicht vollstaendig geprueft";
   } else if(!astar.Fertig)g="Suchbudget in Variante "+profile[vi].Name+" erschoepft";
   else g="Kein Gelaendekorridor in Variante "+profile[vi].Name;
   if(!string.IsNullOrEmpty(astar.BesterGrund))g=g+": "+astar.BesterGrund;
   letzterGrund=g;
   if(astar.BesteWasserKante!=null){
    var br=BaueBrueckenbedarf(welt,astar.BesteWasserA,astar.BesteWasserB,o,"korridor",startId,zielId,profile[vi].Name);
    if(br!=null&&(besteBr==null||br.uferAbstand<besteBr.uferAbstand))besteBr=br;
   }
  }
  grund=string.IsNullOrEmpty(letzterGrund)?"Kein befahrbarer Korridor":letzterGrund;
  bruecke=besteBr;
  return null;
 }
 static FernwegKorridor PruefePfad(Weltmodell welt,WegsegmentPruefer pruefer,FernwegKontext ktx,IList<WeltPunkt> roh,FernwegOptionen o,FernwegProfil profil,string variante,string startId,string zielId,string zielArt,string richtung,out string grund){
  grund="";
  if(roh==null||roh.Count<2){grund="Pfad zu kurz";return null;}
  var punkte=new List<WeltPunkt>();
  foreach(var p in roh){if(!Zahl(p.x)||!Zahl(p.z)){grund="Ungueltiger Pfadpunkt";return null;}if(punkte.Count==0||Dist(punkte[punkte.Count-1],p)>0.01)punkte.Add(p);}
  if(punkte.Count<2){grund="Pfad nur ein Punkt";return null;}
  var segmente=new List<WegSegmentBefund>();double laenge=0.0,maxSt=0.0,maxKr=0.0,maxSp=0.0,wald=0.0;
  for(int i=1;i<punkte.Count;i++){
   var k=PruefeKante(welt,pruefer,ktx,punkte[i-1],punkte[i],o,profil,true,true,true);
   if(!k.Erlaubt){grund=k.Grund;return null;}
   laenge+=k.Laenge;if(k.MaxSteigung>maxSt)maxSt=k.MaxSteigung;if(k.MaxKruemmung>maxKr)maxKr=k.MaxKruemmung;if(k.MaxSprunghoehe>maxSp)maxSp=k.MaxSprunghoehe;wald+=k.WaldMeter;
   var b=k.Befund;b.Start=punkte[i-1];b.Ziel=punkte[i];b.Laenge=k.Laenge;segmente.Add(b);
  }
  var kor=new FernwegKorridor{id="fernweg."+startId+"."+zielId+"."+variante,startId=startId,zielId=zielId,zielArt=zielArt,richtung=richtung,variante=variante,
   punkte=punkte,laengeMeter=laenge,luftlinieMeter=Dist(punkte[0],punkte[punkte.Count-1]),maxSteigung=maxSt,maxKantenKruemmung=maxKr,maxKantenSprunghoehe=maxSp,waldMeter=wald,
   gelaendeKorridorGeprueft=true,wasserfrei=true,steigungsfrei=true,kantenklar=true,sonderorteFrei=true,hindernisseFrei=true,brueckeNoetig=false,
   pruefgrenze="Gelaendemodell: Steigung, Kanten, Wasser, Sonderorte; Kollision, Tragfaehigkeit und sichtbare Abdeckung ungeprueft"};
  kor.offeneHuerden.Add("Kollision, Tragfaehigkeit und sichtbare Abdeckung im Gelaendemodell ungeprueft");
  kor.kandidat=new WeltHandelswegKandidat{id=kor.id,start=startId,ziel=zielId,meter=laenge,status=WegPruefstatus.Ungeklaert,punkte=new List<WeltPunkt>(punkte),segmente=new List<WegSegmentBefund>(segmente)};
  return kor;
 }
 static FernwegKorridor BaueKorridor(FernwegAStar astar,FernwegOptionen o,FernwegKontext ktx,WegsegmentPruefer pruefer,string startId,string zielId,string zielArt,string richtung,string variante){
  var pfad=new List<FernwegKnoten>();var k=astar.ZielKnoten;
  while(k!=null){pfad.Add(k);if(k.istStart)break;FernwegKnoten vor;if(!astar.Knoten.TryGetValue(k.eltern,out vor))break;k=vor;}
  if(pfad.Count<2)return null;pfad.Reverse();
  var punkte=new List<WeltPunkt>();foreach(var n in pfad)punkte.Add(new WeltPunkt(n.x,n.z));
  var segmente=new List<WegSegmentBefund>();double laenge=0.0,maxSt=0.0,maxKr=0.0,maxSp=0.0,wald=0.0;
  for(int i=1;i<pfad.Count;i++){
   var a=pfad[i-1];var b=pfad[i];var info=astar.KanteFuer(a,b);
   if(info==null||!info.Erlaubt)return null;
   laenge+=info.Laenge;if(info.MaxSteigung>maxSt)maxSt=info.MaxSteigung;if(info.MaxKruemmung>maxKr)maxKr=info.MaxKruemmung;if(info.MaxSprunghoehe>maxSp)maxSp=info.MaxSprunghoehe;wald+=info.WaldMeter;
   var bf=info.Befund;bf.Start=new WeltPunkt(a.x,a.z);bf.Ziel=new WeltPunkt(b.x,b.z);bf.Laenge=info.Laenge;segmente.Add(bf);
  }
  var kor=new FernwegKorridor{id="fernweg."+startId+"."+zielId+"."+variante,startId=startId,zielId=zielId,zielArt=zielArt,richtung=richtung,variante=variante,
   punkte=punkte,laengeMeter=laenge,luftlinieMeter=Dist(punkte[0],punkte[punkte.Count-1]),maxSteigung=maxSt,maxKantenKruemmung=maxKr,maxKantenSprunghoehe=maxSp,waldMeter=wald,
   gelaendeKorridorGeprueft=true,wasserfrei=true,steigungsfrei=true,kantenklar=true,sonderorteFrei=true,hindernisseFrei=true,brueckeNoetig=false,
   pruefgrenze="Gelaendemodell: Steigung, Kanten, Wasser, Sonderorte; Kollision, Tragfaehigkeit und sichtbare Abdeckung ungeprueft"};
  kor.offeneHuerden.Add("Kollision, Tragfaehigkeit und sichtbare Abdeckung im Gelaendemodell ungeprueft");
  kor.kandidat=new WeltHandelswegKandidat{id=kor.id,start=startId,ziel=zielId,meter=laenge,status=WegPruefstatus.Ungeklaert,punkte=new List<WeltPunkt>(punkte),segmente=new List<WegSegmentBefund>(segmente)};
  return kor;
 }
 internal static List<FernwegOrt> ZielListe(FernwegOptionen o,FernwegKontext ktx,WeltPunkt start){
  var liste=new List<FernwegOrt>();liste.Add(new FernwegOrt{id=StauVorort.Id,name=StauVorort.Name,ort=ktx.vorort,schutzradius=o.vorortSchutzradius,sonderort=true});
  var weitere=new List<FernwegOrt>();
  if(o.verifizierteOrte!=null)foreach(var q in o.verifizierteOrte){if(q==null||q.id==StauVorort.Id)continue;weitere.Add(q);}
  weitere.Sort(delegate(FernwegOrt a,FernwegOrt b){double da=Dist(start,a.ort),db=Dist(start,b.ort);int c=da.CompareTo(db);if(c!=0)return c;return string.CompareOrdinal(a.id??"",b.id??"");});
  liste.AddRange(weitere);return liste;
 }
 internal static WeltPunkt VorortAnsatz(WeltPunkt vorort,WeltPunkt start,FernwegOptionen o,out string richtung){
  if(start.z<vorort.z){richtung="nord";return new WeltPunkt(vorort.x,vorort.z-o.vorortAnsatzAbstand);}
  richtung="sued";return new WeltPunkt(vorort.x,vorort.z+o.vorortAnsatzAbstand);
 }
 internal static WeltPunkt OrtAnsatz(FernwegOrt ort,WeltPunkt start,FernwegOptionen o,out string richtung){
  double dx=start.x-ort.ort.x,dz=start.z-ort.ort.z;double l=Math.Sqrt(dx*dx+dz*dz);
  if(l<0.01){dx=0.0;dz=1.0;l=1.0;}
  double r=Math.Max(ort.schutzradius,o.ansatzAbstand)+o.ansatzAbstand;
  richtung=start.z<ort.ort.z?"nord":"sued";
  return new WeltPunkt(ort.ort.x+dx/l*r,ort.ort.z+dz/l*r);
 }

 public static FernwegPlaner Starte(Weltmodell welt,int saat,FernwegOptionen optionen=null){return new FernwegPlaner(welt,saat,optionen);}
 public static FernwegErgebnis Plane(Weltmodell welt,int saat,FernwegOptionen optionen=null){
  var planer=Starte(welt,saat,optionen);int schutz=0;
  while(!planer.Fertig&&schutz<500000){planer.Schritt(64);schutz++;}
  if(!planer.Fertig)throw new InvalidOperationException("Fernwege: Planung nicht abgeschlossen");
  return planer.Ergebnis;
 }
 public static string Protokoll(FernwegErgebnis e){
  if(e==null)throw new ArgumentNullException("ergebnis");
  var b=new StringBuilder();
  // Schritte sind nur die Aufruf-Chunks und daher bewusst nicht Teil des Protokolls.
  b.Append("Fernwege ").Append(e.version).Append(" Saat ").Append(e.saat).Append(" Arbeit ").Append(e.arbeit).Append(" fertig ").Append(e.fertig?"ja":"nein").Append('\n');
  int aus=0,abg=0;if(e.standorte!=null)foreach(var s in e.standorte){if(s!=null&&s.ausgewaehlt)aus++;else abg++;}
  b.Append("Auswahl ").Append(aus).Append(" ausgewaehlt, ").Append(abg).Append(" abgelehnt, Kandidaten ").Append(e.kandidatenGefunden).Append('\n');
  if(e.standorte!=null)foreach(var s in e.standorte){
   if(s==null||s.kandidat==null)continue;
   b.Append(s.ausgewaehlt?"+ ":"- ").Append(s.kandidat.id).Append(" @").Append(Inv("{0:F1}",s.kandidat.ort.x)).Append(',').Append(Inv("{0:F1}",s.kandidat.ort.z));
   b.Append(s.ausgewaehlt?" gewaehlt":"abgelehnt").Append('\n');
   if(s.ausgewaehlt)foreach(var g in s.auswahlGruende)b.Append("    Grund: ").Append(g).Append('\n');
   else foreach(var g in s.ablehnungsGruende)b.Append("    Grund: ").Append(g).Append('\n');
  }
  if(e.korridore!=null)foreach(var k in e.korridore){
   if(k==null)continue;
   b.Append("Korridor ").Append(k.id).Append(" Variante ").Append(k.variante).Append(" Richtung ").Append(k.richtung).Append(" Punkte ").Append(k.punkte.Count);
   b.Append(" Laenge ").Append(Inv("{0:F0}",k.laengeMeter)).Append(" m maxSteigung ").Append(Inv("{0:F2}",k.maxSteigung)).Append(" geprueft ").Append(k.gelaendeKorridorGeprueft?"ja":"nein").Append('\n');
  }
  if(e.bruecken!=null)foreach(var br in e.bruecken){if(br!=null)b.Append("Bruecke noetig ").Append(br.startId).Append(" -> ").Append(br.zielId).Append(" Gewaesser ").Append(br.gewaesserId??"?").Append(" Widerlager ").Append(br.widerlagerAStandfest?"ok":"offen").Append('/').Append(br.widerlagerBStandfest?"ok":"offen").Append(" offen: ").Append(br.offeneHuerde).Append('\n');}
  return b.ToString();
 }

 public static string Pruefen(){return Pruefen(new FernwegPruefBestand(34.0,0.0,-0.004,true),36014);}
 static void Muss(bool ok,string was){if(!ok)throw new InvalidOperationException("Fernwege: "+was);}
 static bool GrundEnthaelt(FernwegStandort s,string teil){foreach(var g in s.ablehnungsGruende)if(g.IndexOf(teil,StringComparison.OrdinalIgnoreCase)>=0)return true;return false;}
 // Parametrisierte, echte Regelpruefung ohne Szene, Datei, Netz oder Zeitquelle.
 public static string Pruefen(IWeltBestand bestand,int saat){
  if(bestand==null)throw new ArgumentNullException("bestand");
  try{
   var welt=new Weltmodell(bestand,saat);
   var probePunkte=new WeltPunkt[]{new WeltPunkt(19.0,254.0),new WeltPunkt(500.0,500.0),new WeltPunkt(-2500.0,100.0)};
   var vorOrt=new WeltOrt[probePunkte.Length];for(int i=0;i<probePunkte.Length;i++)vorOrt[i]=welt.Ort(probePunkte[i].x,probePunkte[i].z);
   var opt=new FernwegOptionen();
   opt.maxStandorte=1;opt.mindestStandortAbstand=900.0;opt.zufallsversuche=60;
   opt.wasserProbeRaster=125.0;opt.maxGewaesserProben=8;opt.gewaesserProbenAbstand=600.0;opt.kandidatWasserAbstand=225.0;
   opt.basisBudget=120;opt.variantenBudget=1400;opt.maxVarianten=5;opt.suchRand=1000.0;
   opt.hochwasserMindesthoehe=2.0;
   // Kontrollierte Vorgabe in der parametrisierten Bestandsbox; sie wird
   // vollstaendig nachgeprueft und nicht als bereits geprueft uebernommen.
   opt.vorgaben.Add(new WeltSiedlungKandidat{id="test.vorgabe",ort=new WeltPunkt(-200.0,-200.0)});
   opt.Validieren();
   var planer=Starte(welt,saat,opt);int schutz=0;
   while(!planer.Fertig&&schutz<200000){
    int vor=planer.Arbeit;planer.Schritt(5);int delta=planer.Arbeit-vor;
    Muss(delta>=0&&delta<=5,"Schrittbudget ueberschritten: "+delta);schutz++;
   }
   Muss(planer.Fertig,"Planung nicht abgeschlossen");Muss(planer.Arbeit>0,"Planung ohne Arbeit");
   var e=planer.Ergebnis;string protokoll=Protokoll(e);
   var planer2=Starte(welt,saat,opt);schutz=0;
   while(!planer2.Fertig&&schutz<200000){planer2.Schritt(37);schutz++;}
   Muss(planer2.Fertig,"zweite Planung nicht abgeschlossen");
   Muss(protokoll==Protokoll(planer2.Ergebnis),"Planung nicht deterministisch bei gleichem Saat/Modell");
   Muss(e.fertig&&e.saat==saat&&e.version==Version,"Ergebnis unvollstaendig");
   int ausgewaehlt=0;var bereits=new List<FernwegStandort>();
   foreach(var st in e.standorte){
    Muss(st!=null&&st.kandidat!=null,"Standort oder Kandidat fehlt");
    var v=st.kandidat;Muss(!v.gegruendet,"Vorschlag als gegruendet markiert");
    if(st.ausgewaehlt){
     ausgewaehlt++;bereits.Add(st);
     Muss(st.standortGeprueft&&v.wasserzugangGeprueft&&v.hochwasserGeprueft&&v.produktionGeprueft,"ausgewaehlter Standort ohne echte Einzelpruefungen");
     Muss(st.auswahlGruende.Count>0,"Auswahl ohne Grund");
     Muss(st.freieFlaeche+1e-6>=opt.bauflaecheMindestFlaeche,"freie Flaeche zu klein");
     Muss(st.hochwasserUeberhoehe+1e-6>=opt.hochwasserMindesthoehe,"Hochwasser-Ueberhoehe zu klein");
     Muss(st.hochwasserAbstand+1e-6>=Math.Max(opt.hochwasserMindestabstand,opt.bauflaecheRadius+15.0),"Hochwasser-Abstand zu klein");
     Muss(st.wasserDistanz<=opt.maxWasserDistanz+1e-6,"Wasser zu weit");
     var oz=welt.Ort(v.ort.x,v.ort.z);Muss(oz.Gueltig&&!oz.Wasser,"Standort nicht trocken");
     var ow=welt.Ort(v.wasser.x,v.wasser.z);Muss(ow.Gueltig&&ow.Wasser&&ow.GewaesserId==v.wasserId,"Wasserpunkt ungeprueft");
     foreach(var a in bereits){if(object.ReferenceEquals(a,st))continue;Muss(a.kandidat.id!=v.id,"doppelte Standort-Id");Muss(Dist(a.kandidat.ort,v.ort)+1e-6>=opt.mindestStandortAbstand,"Doppelstandort");}
    } else {
     Muss(st.ablehnungsGruende.Count>0,"abgelehnter Standort ohne Grund");
     if(!st.standortGeprueft)Muss(!(v.wasserzugangGeprueft&&v.hochwasserGeprueft&&v.produktionGeprueft),"abgelehnter Standort mit allen Einzel-Flaggen");
    }
   }
   Muss(ausgewaehlt>=1,"kein Standort ausgewaehlt");Muss(ausgewaehlt<=opt.maxStandorte,"zu viele Standorte");
   Muss(e.handelsvorschlaege!=null&&e.handelsvorschlaege.orte.Count==ausgewaehlt,"Handelsvorschlaege orte");
   foreach(var o in e.handelsvorschlaege.orte)Muss(o!=null&&!o.gegruendet,"Handelsvorschlag gegruendet oder leer");
   Muss(e.handelsvorschlaege.wege.Count==e.korridore.Count,"Handelsvorschlaege wege");
   foreach(var w in e.handelsvorschlaege.wege)Muss(w!=null&&w.status==WegPruefstatus.Ungeklaert,"Wegstatus faelschlich als geprueft gesetzt");
   Muss(e.korridore.Count>=1,"kein gepruefter Korridor");
   foreach(var k in e.korridore){
    Muss(k!=null&&k.gelaendeKorridorGeprueft&&k.wasserfrei&&k.steigungsfrei&&k.kantenklar&&k.sonderorteFrei&&k.hindernisseFrei,"Korridorflags falsch");
    Muss(k.punkte!=null&&k.punkte.Count>=3,"Korridor ist nur ein Endpunktpaar (Luftlinie)");
    Muss(k.kandidat!=null&&k.kandidat.status==WegPruefstatus.Ungeklaert,"Korridorstatus faelschlich Frei");
    Muss(k.kandidat.punkte.Count==k.punkte.Count&&k.kandidat.segmente.Count==k.punkte.Count-1,"Korridorsegmente unvollstaendig");
    FernwegStandort zugehoerig=null;foreach(var st in bereits)if(st.kandidat.id==k.startId)zugehoerig=st;
    Muss(zugehoerig!=null,"Korridor ohne ausgewaehlten Standort");Muss(Dist(k.punkte[0],zugehoerig.kandidat.ort)<0.02,"Korridor startet nicht am Standort");
    double summe=0.0;
    for(int i=1;i<k.punkte.Count;i++){
     Muss(Dist(k.punkte[i-1],k.punkte[i])>0.01,"Korridor mit Doppelpunkt");
     summe+=Dist(k.punkte[i-1],k.punkte[i]);
     var seg=PruefeSegment(welt,k.punkte[i-1],k.punkte[i],opt);
     Muss(seg.befahrbar&&seg.wasserfrei&&seg.steigungOk&&seg.kantenOk&&seg.sonderorteOk&&seg.hindernisseOk,"Korridorsegment nicht befahrbar: "+seg.grund);
     Muss(seg.befund.Status!=WegPruefstatus.Frei,"Modellsegment faelschlich Frei");
    }
    Muss(Math.Abs(summe-k.laengeMeter)<0.05,"Korridorlaenge weicht ab");
    Muss(k.laengeMeter>=k.luftlinieMeter-1e-6,"Korridor kuerzer als Luftlinie");
    if(k.zielArt=="vorort"){
     WeltPunkt vp=ktxVorort(opt);WeltPunkt ende=k.punkte[k.punkte.Count-1];
     if(zugehoerig.kandidat.ort.z<vp.z)Muss(k.richtung=="nord"&&ende.z<vp.z,"Vorortansatz Nord falsch");
     else Muss(k.richtung=="sued"&&ende.z>vp.z,"Vorortansatz Sued falsch");
     Muss(Math.Abs(ende.x-vp.x)<0.05&&Math.Abs(Math.Abs(ende.z-vp.z)-opt.vorortAnsatzAbstand)<0.05,"Vorortansatz nicht an realer Koordinate");
    }
   }
   // Regel D36.01: Doppelstandort und Sonderort werden wirklich abgelehnt.
   var erster=bereits[0];
   var doppelt=KloneKandidat(erster.kandidat);doppelt.id="test.doppelt";doppelt.ort=erster.kandidat.ort;
   var dr=PruefeStandort(welt,doppelt,opt,bereits);
   Muss(!dr.standortGeprueft&&GrundEnthaelt(dr,"Doppelstandort"),"Doppelstandort nicht abgelehnt");
   var sonder=new WeltSiedlungKandidat{id="test.sonderort",ort=StandardVorort()};
   var sr=PruefeStandort(welt,sonder,opt,new List<FernwegStandort>());
   Muss(!sr.standortGeprueft&&GrundEnthaelt(sr,"Sonderort"),"Sonderort-Konflikt nicht abgelehnt");
   var trocken=new WeltSiedlungKandidat{id="test.ohne.wasser",ort=new WeltPunkt(300.0,300.0)};
   var wr=PruefeStandort(welt,trocken,opt,new List<FernwegStandort>());
   Muss(!wr.standortGeprueft&&(GrundEnthaelt(wr,"Wasserzugang")||GrundEnthaelt(wr,"Wasser")),"fehlender Wasserzugang nicht abgelehnt");
   // Regel D36.02: Wassersegment braucht Bruecke; Widerlager am kontrollierten Teich.
   var teichWelt=new Weltmodell(new FernwegPruefBestand(34.0,0.0,0.0,true),saat+7);
   var teichSeg=PruefeSegment(teichWelt,new WeltPunkt(-200.0,200.0),new WeltPunkt(200.0,200.0),opt);
   Muss(teichSeg.befahrbar&&teichSeg.wasserfrei,"trockene Kontrollstrecke am Teich nicht frei");
   var brSeg=PruefeSegment(teichWelt,new WeltPunkt(-200.0,0.0),new WeltPunkt(200.0,0.0),opt);
   Muss(!brSeg.befahrbar&&brSeg.brueckeNoetig&&brSeg.bruecke!=null,"Wassersegment nicht als Brueckenbedarf erkannt");
   Muss(brSeg.bruecke.widerlagerAStandfest&&brSeg.bruecke.widerlagerBStandfest,"Widerlager am Teich nicht sicher");
   var wA=teichWelt.Ort(brSeg.bruecke.uferA.x,brSeg.bruecke.uferA.z);var wB=teichWelt.Ort(brSeg.bruecke.uferB.x,brSeg.bruecke.uferB.z);
   Muss(wA.Gueltig&&!wA.Wasser&&wA.Hoehe>=brSeg.bruecke.wasserstand+opt.widerlagerMindesthoehe-1e-6,"Ufer A unsicher");
   Muss(wB.Gueltig&&!wB.Wasser&&wB.Hoehe>=brSeg.bruecke.wasserstand+opt.widerlagerMindesthoehe-1e-6,"Ufer B unsicher");
   Muss(brSeg.bruecke.uferAbstand>1.0&&brSeg.bruecke.offeneHuerde.Length>0,"Bruecke ohne offene Huerde");
   // Steigungsregel und Gelaendekantenregel getrennt pruefen.
   var steilWelt=new Weltmodell(bestand,saat+11);
   steilWelt.TerrainAnpassung=delegate(double x,double z,double h){return h+(x-1500.0)*0.5;};
   var steil=PruefeSegment(steilWelt,new WeltPunkt(1500.0,1000.0),new WeltPunkt(1600.0,1000.0),opt);
   Muss(!steil.befahrbar&&!steil.steigungOk,"zu steiles Segment nicht abgelehnt");
   var kantenWelt=new Weltmodell(bestand,saat+13);
   kantenWelt.TerrainAnpassung=delegate(double x,double z,double h){return h+((x>=1545.0&&x<=1555.0)?5.0:0.0);};
   var kante=PruefeSegment(kantenWelt,new WeltPunkt(1500.0,1000.0),new WeltPunkt(1600.0,1000.0),opt);
   Muss(!kante.befahrbar&&!kante.kantenOk,"Gelaendekante nicht erkannt");
   Muss(kante.steigungOk,"Pruefer-Steigung sollte die schmale Kante hier nicht sehen; Kantenpruefung muss tragen");
   // Varianten: harte Sperre auf der Luftlinie, Basis aus, Korridor muss aussen herum.
   var sperrOpt=new FernwegOptionen();sperrOpt.basisVerwenden=false;sperrOpt.variantenBudget=800;sperrOpt.maxVarianten=5;
   sperrOpt.hindernisse.Add(new FernwegHindernis{id="test.sperre",art="sperre",ort=new WeltPunkt(1500.0,1500.0),radius=200.0});
   var umweg=SucheKorridor(welt,new WeltPunkt(1500.0,1000.0),new WeltPunkt(1500.0,2000.0),sperrOpt);
   Muss(umweg!=null&&umweg.gelaendeKorridorGeprueft&&umweg.hindernisseFrei,"Variantensuche findet keinen Korridor um die Sperre");
   Muss(umweg.punkte.Count>=3&&umweg.laengeMeter>umweg.luftlinieMeter+1.0,"Variantenkorridor ist keine echte Umgehung");
   foreach(var p in umweg.punkte)Muss(DistKoord(p.x,p.z,1500.0,1500.0)>=200.0-1e-6,"Variantenkorridor durchquert die Sperre");
   // Wald bevorzugen: gleiche Sperre als Wald, hoehere Waldkosten; Korridor bleibt aussen.
   var waldOpt=new FernwegOptionen();waldOpt.basisVerwenden=false;waldOpt.variantenBudget=800;waldOpt.maxVarianten=5;
   waldOpt.hindernisse.Add(new FernwegHindernis{id="test.wald",art="wald",ort=new WeltPunkt(1500.0,1500.0),radius=180.0});
   var waldweg=SucheKorridor(welt,new WeltPunkt(1500.0,1000.0),new WeltPunkt(1500.0,2000.0),waldOpt);
   Muss(waldweg!=null&&waldweg.gelaendeKorridorGeprueft&&waldweg.laengeMeter>waldweg.luftlinieMeter+1.0,"Waldvariante weicht nicht aus");
   // Unveraenderte Weltabfragen und keine Ortsaenderung.
   for(int i=0;i<probePunkte.Length;i++){
    var nach=welt.Ort(probePunkte[i].x,probePunkte[i].z);
    Muss(vorOrt[i].Gueltig==nach.Gueltig&&vorOrt[i].Wasser==nach.Wasser&&Math.Abs(vorOrt[i].Hoehe-nach.Hoehe)<1e-9,"Weltmodell durch Planung veraendert");
   }
   Muss(protokoll.IndexOf("Auswahl",StringComparison.Ordinal)>=0&&protokoll.IndexOf("Korridor",StringComparison.Ordinal)>=0,"Protokoll unvollstaendig");
   return "Fernwege D36 OK: Saat "+saat.ToString(CultureInfo.InvariantCulture)+", ausgewaehlt "+ausgewaehlt.ToString(CultureInfo.InvariantCulture)+", Korridore "+e.korridore.Count.ToString(CultureInfo.InvariantCulture)+", Arbeit "+e.arbeit.ToString(CultureInfo.InvariantCulture);
  }catch(InvalidOperationException){throw;}
  catch(Exception ex){throw new InvalidOperationException("Fernwege: Pruefung fehlgeschlagen: "+ex.Message,ex);}
 }
 static WeltPunkt ktxVorort(FernwegOptionen o){return VorortOrt(o);}
}

internal sealed class FernwegKnoten {
 public long key,eltern;public int ix,iz;public double x,z,g=double.PositiveInfinity,f=double.PositiveInfinity,h=0.0;public bool geschlossen,offen,istStart,istZiel;
}
internal struct FernwegKantenKey:IEquatable<FernwegKantenKey> {
 public long a,b;
 public FernwegKantenKey(long x,long y){if(x<y){a=x;b=y;}else{a=y;b=x;}}
 public bool Equals(FernwegKantenKey o){return a==o.a&&b==o.b;}
 public override bool Equals(object o){return o is FernwegKantenKey&&Equals((FernwegKantenKey)o);}
 public override int GetHashCode(){unchecked{long h=a*397L^b;return (int)(h^(h>>32));}}
}
internal sealed class FernwegAStar {
 public const long StartKey=long.MaxValue;
 public const long ZielKey=long.MaxValue-1;
 public readonly Dictionary<long,FernwegKnoten> Knoten=new Dictionary<long,FernwegKnoten>();
 readonly Dictionary<FernwegKantenKey,FernwegKantenBefund> kanten=new Dictionary<FernwegKantenKey,FernwegKantenBefund>();
 readonly List<FernwegKnoten> offen=new List<FernwegKnoten>();
 readonly Weltmodell welt;readonly WegsegmentPruefer pruefer;readonly FernwegKontext ktx;readonly FernwegOptionen opt;readonly FernwegProfil profil;
 readonly WeltPunkt start,ziel;readonly double raster,anchorX,anchorZ;
 readonly int ixMin,ixMax,izMin,izMax,ixS0,izS0,ixZ0,izZ0;readonly bool startAusgerichtet,zielAusgerichtet;
 readonly bool gueltig=true;
 public bool Fertig;public FernwegKnoten ZielKnoten;public int Arbeit;public string BesterGrund="";public FernwegKantenBefund BesteWasserKante;
 public WeltPunkt BesteWasserA,BesteWasserB;double besteWasserKosten=double.PositiveInfinity;
 static long GitterKey(int ix,int iz){return ((long)(ix+100000)<<32)|(uint)(iz+100000);}
 public FernwegAStar(Weltmodell welt,WegsegmentPruefer pruefer,FernwegKontext ktx,WeltPunkt start,WeltPunkt ziel,FernwegOptionen opt,FernwegProfil profil){
  this.welt=welt;this.pruefer=pruefer;this.ktx=ktx;this.start=start;this.ziel=ziel;this.opt=opt;this.profil=profil;
  raster=opt.raster;anchorX=ziel.x+profil.OffsetX;anchorZ=ziel.z+profil.OffsetZ;
  double minX=Math.Min(start.x,ziel.x)-opt.suchRand,maxX=Math.Max(start.x,ziel.x)+opt.suchRand;
  double minZ=Math.Min(start.z,ziel.z)-opt.suchRand,maxZ=Math.Max(start.z,ziel.z)+opt.suchRand;
  ixMin=(int)Math.Floor((minX-anchorX)/raster);ixMax=(int)Math.Ceiling((maxX-anchorX)/raster);
  izMin=(int)Math.Floor((minZ-anchorZ)/raster);izMax=(int)Math.Ceiling((maxZ-anchorZ)/raster);
  long zellen=(long)(ixMax-ixMin+1)*(long)(izMax-izMin+1);
  if(zellen>30000){gueltig=false;Fertig=true;BesterGrund="Suchraster zu gross";return;}
  ixS0=(int)Math.Floor((start.x-anchorX)/raster);izS0=(int)Math.Floor((start.z-anchorZ)/raster);
  startAusgerichtet=Math.Abs(anchorX+ixS0*raster-start.x)<0.01&&Math.Abs(anchorZ+izS0*raster-start.z)<0.01;
  ixZ0=(int)Math.Floor((ziel.x-anchorX)/raster);izZ0=(int)Math.Floor((ziel.z-anchorZ)/raster);
  zielAusgerichtet=Math.Abs(anchorX+ixZ0*raster-ziel.x)<0.01&&Math.Abs(anchorZ+izZ0*raster-ziel.z)<0.01;
  var sk=new FernwegKnoten{key=StartKey,eltern=0,x=start.x,z=start.z,istStart=true,offen=true,g=0.0,h=FernwegDienst.Dist(start,ziel)};sk.f=sk.h;
  Knoten.Add(StartKey,sk);offen.Add(sk);
 }
 FernwegKnoten Hole(int ix,int iz){
  if(ix<ixMin||ix>ixMax||iz<izMin||iz>izMax)return null;
  long key=GitterKey(ix,iz);FernwegKnoten k;if(Knoten.TryGetValue(key,out k))return k;
  k=new FernwegKnoten{key=key,ix=ix,iz=iz,x=anchorX+ix*raster,z=anchorZ+iz*raster};Knoten.Add(key,k);return k;
 }
 FernwegKnoten HoleZiel(){
  FernwegKnoten k;if(Knoten.TryGetValue(ZielKey,out k))return k;
  k=new FernwegKnoten{key=ZielKey,eltern=0,x=ziel.x,z=ziel.z,istZiel=true};Knoten.Add(ZielKey,k);return k;
 }
 bool IstZielEcke(int ix,int iz){return (ix==ixZ0||ix==ixZ0+1)&&(iz==izZ0||iz==izZ0+1);}
 FernwegKantenBefund KanteHolen(FernwegKnoten a,FernwegKnoten b){
  var key=new FernwegKantenKey(a.key,b.key);FernwegKantenBefund info;
  if(kanten.TryGetValue(key,out info))return info;
  var wa=new WeltPunkt(a.x,a.z);var wb=new WeltPunkt(b.x,b.z);
  info=FernwegDienst.PruefeKante(welt,pruefer,ktx,wa,wb,opt,profil,true,true,true);
  kanten.Add(key,info);return info;
 }
 public FernwegKantenBefund KanteFuer(FernwegKnoten a,FernwegKnoten b){return KanteHolen(a,b);}
 void Biete(FernwegKnoten a,FernwegKnoten b){
  if(b==null)return;var info=KanteHolen(a,b);
  if(!info.Erlaubt){
   if(info.WasserProben>0||info.GewaesserId!=null||info.Wassertiefe>0.0){
    double kosten=a.g+info.Laenge;if(kosten<besteWasserKosten){besteWasserKosten=kosten;BesteWasserKante=info;BesteWasserA=new WeltPunkt(a.x,a.z);BesteWasserB=new WeltPunkt(b.x,b.z);}
   }
   if(string.IsNullOrEmpty(BesterGrund)&&!string.IsNullOrEmpty(info.Grund))BesterGrund=info.Grund;
   return;
  }
  if(b.geschlossen)return;
  double neu=a.g+info.Kosten;
  if(neu+1e-9<b.g){
   b.g=neu;b.eltern=a.key;b.h=FernwegDienst.Dist(new WeltPunkt(b.x,b.z),ziel);b.f=neu+b.h;
   if(!b.offen){b.offen=true;offen.Add(b);}
  }
 }
 public void Suche(int budget){
  if(!gueltig)return;
  int rest=budget;
  while(!Fertig&&rest-->0){
   if(offen.Count==0){Fertig=true;break;}
   int best=0;
   for(int i=1;i<offen.Count;i++){
    var kandidatKnoten=offen[i];var besterKnoten=offen[best];
    if(kandidatKnoten.f<besterKnoten.f-1e-9||(Math.Abs(kandidatKnoten.f-besterKnoten.f)<=1e-9&&kandidatKnoten.key<besterKnoten.key))best=i;
   }
   var a=offen[best];offen.RemoveAt(best);a.offen=false;if(a.geschlossen)continue;a.geschlossen=true;Arbeit++;
   if(a.istZiel||(!a.istStart&&FernwegDienst.Dist(new WeltPunkt(a.x,a.z),ziel)<0.01)){ZielKnoten=a;Fertig=true;break;}
   if(a.istStart){
    if(startAusgerichtet){
     for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){if(dx==0&&dz==0)continue;Biete(a,Hole(ixS0+dx,izS0+dz));}
    } else {
     Biete(a,Hole(ixS0,izS0));Biete(a,Hole(ixS0+1,izS0));Biete(a,Hole(ixS0,izS0+1));Biete(a,Hole(ixS0+1,izS0+1));
    }
    if(FernwegDienst.Dist(start,ziel)<=raster*1.5+1e-9){Biete(a,HoleZiel());}
    continue;
   }
   for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){if(dx==0&&dz==0)continue;Biete(a,Hole(a.ix+dx,a.iz+dz));}
   if(IstZielEcke(a.ix,a.iz)&&!zielAusgerichtet)Biete(a,HoleZiel());
  }
 }
}

public sealed class FernwegPlaner {
 readonly Weltmodell welt;readonly int saat;readonly FernwegOptionen opt;readonly FernwegKontext ktx;readonly WeltSiedlungssuche suche;
 readonly List<WeltPunkt> proben=new List<WeltPunkt>();readonly List<WeltSiedlungKandidat> eigene=new List<WeltSiedlungKandidat>();
 readonly List<WeltSiedlungKandidat> kandidaten=new List<WeltSiedlungKandidat>();readonly HashSet<string> erzeugt=new HashSet<string>();readonly HashSet<string> gesehen=new HashSet<string>();
 readonly List<FernwegStandort> ausgewaehlt=new List<FernwegStandort>();readonly FernwegErgebnis ergebnis=new FernwegErgebnis();
 readonly int scanNx,scanNy;int scanPos,phase,probeIndex,richtungIndex,abstandIndex,kandidatIndex,arbeit,schritte;bool fertig;
 public bool Fertig{get{return fertig;}}public int Arbeit{get{return arbeit;}}public int Schritte{get{return schritte;}}public FernwegErgebnis Ergebnis{get{return ergebnis;}}
 public FernwegPlaner(Weltmodell welt,int saat,FernwegOptionen optionen=null){
  if(welt==null)throw new ArgumentNullException("welt");
  if(optionen==null)optionen=new FernwegOptionen();optionen.Validieren();
  this.welt=welt;this.saat=saat;opt=optionen;ktx=new FernwegKontext(opt);suche=new WeltSiedlungssuche(welt,saat);
  scanNx=(int)Math.Floor((2.0*Weltmodell.Grenze-1e-6)/opt.wasserProbeRaster)+1;
  scanNy=(int)Math.Floor((2.0*Weltmodell.Grenze-1e-6)/opt.wasserProbeRaster)+1;
  if(scanNx<1)scanNx=1;if(scanNy<1)scanNy=1;
  ergebnis.saat=saat;ergebnis.version=FernwegDienst.Version;
 }
 void FertigSetzen(){fertig=true;ergebnis.fertig=true;ergebnis.arbeit=arbeit;ergebnis.schritte=schritte;ergebnis.kandidatenVersuche=suche.Versuche;}
 // Budget zaehlt Arbeitseinheiten: Suchversuch, Rasterprobe, Kandidatentest,
 // Standortpruefung oder Routenvariante. Jede Einheit ist intern begrenzt.
 public void Schritt(int budget){
  if(budget<=0||fertig)return;
  schritte++;int rest=budget;
  while(rest>0&&!fertig){
   if(phase==0){
    int uebrig=opt.zufallsversuche-suche.Versuche;
    if(uebrig<=0){phase=1;continue;}
    int n=Math.Min(rest,uebrig);int vor=suche.Versuche;suche.Schritt(n);int getan=suche.Versuche-vor;
    if(getan<=0){phase=1;continue;}
    rest-=getan;arbeit+=getan;
    if(suche.Versuche>=opt.zufallsversuche)phase=1;
   } else if(phase==1){
    if(opt.maxGewaesserProben<=0||opt.wasserProbeRaster<=0){phase=2;continue;}
    bool fertigScan=false;
    while(rest>0&&!fertigScan){
     if(proben.Count>=opt.maxGewaesserProben||scanPos>=scanNx*scanNy){fertigScan=true;break;}
     int ix=scanPos%scanNx,iz=scanPos/scanNx;scanPos++;rest--;arbeit++;
     double x=-Weltmodell.Grenze+ix*opt.wasserProbeRaster,z=-Weltmodell.Grenze+iz*opt.wasserProbeRaster;
     var q=welt.Ort(x,z);
     if(q.Gueltig&&q.Wasser){
      double neben=Math.Max(100.0,opt.wasserProbeRaster);bool ufernah=false;
      for(int d=0;d<4;d++){
       double w=d*(Math.PI/2.0);var n=welt.Ort(x+Math.Cos(w)*neben,z+Math.Sin(w)*neben);
       if(n.Gueltig&&!n.Wasser){ufernah=true;break;}
      }
      if(!ufernah)continue;
      bool weit=true;var p=new WeltPunkt(x,z);
      foreach(var alt in proben)if(FernwegDienst.Dist(alt,p)<opt.gewaesserProbenAbstand){weit=false;break;}
      if(weit)proben.Add(p);
     }
    }
    if(fertigScan){probeIndex=0;richtungIndex=0;abstandIndex=0;phase=2;}
   } else if(phase==2){
    if(proben.Count==0){phase=3;continue;}
    bool fertigErzeugung=false;
    while(rest>0&&!fertigErzeugung){
     if(probeIndex>=proben.Count){fertigErzeugung=true;break;}
     if(abstandIndex>=2){abstandIndex=0;richtungIndex++;}
     if(richtungIndex>=16){richtungIndex=0;abstandIndex=0;probeIndex++;continue;}
     var probe=proben[probeIndex];var pq=welt.Ort(probe.x,probe.z);
     if(!pq.Gueltig||!pq.Wasser){probeIndex++;richtungIndex=0;abstandIndex=0;continue;}
     double abstand=opt.kandidatWasserAbstand+(abstandIndex==0?0.0:15.0);
     double w=richtungIndex*(2.0*Math.PI/16.0);
     double x=probe.x+Math.Cos(w)*abstand,z=probe.z+Math.Sin(w)*abstand;
     abstandIndex++;rest--;arbeit++;
     if(!FernwegDienst.Zahl(x)||!FernwegDienst.Zahl(z))continue;
     if(Math.Max(Math.Abs(x),Math.Abs(z))<700.0)continue;
     if(x<-Weltmodell.Grenze||x>=Weltmodell.Grenze||z<-Weltmodell.Grenze||z>=Weltmodell.Grenze)continue;
     var o=welt.Ort(x,z);if(!o.Gueltig||o.Wasser)continue;
     double hang=0.0;bool ok=true;double[] ax={12.0,-12.0,0.0,0.0},az={0.0,0.0,12.0,-12.0};
     for(int j=0;j<4;j++){var h=welt.Ort(x+ax[j],z+az[j]);if(!h.Gueltig){ok=false;break;}double st=Math.Abs(h.Hoehe-o.Hoehe)/12.0;if(st>hang)hang=st;}
     if(!ok||hang>0.18)continue;
     if(o.Hoehe-pq.Wasserstand<2.0)continue;
     string id="vorschlag.fern."+((long)Math.Round(x)).ToString(CultureInfo.InvariantCulture)+"."+((long)Math.Round(z)).ToString(CultureInfo.InvariantCulture);
     if(!erzeugt.Add(id))continue;
     double wd=FernwegDienst.Dist(new WeltPunkt(x,z),probe);
     var k=new WeltSiedlungKandidat{id=id,wasserId=pq.GewaesserId,ort=new WeltPunkt(x,z),wasser=probe,hoehe=o.Hoehe,wasserDistanz=wd,hoehenAbstand=o.Hoehe-pq.Wasserstand,hang=hang,feuchte=o.Feuchte,fels=o.SubstratFels,wert=1.0/(1.0+wd/100.0)+o.Feuchte*.25+o.SubstratFels*.15-hang};
     eigene.Add(k);
    }
    if(fertigErzeugung)phase=3;
   } else if(phase==3){
    var alle=new List<WeltSiedlungKandidat>();
    if(suche.Kandidaten!=null)alle.AddRange(suche.Kandidaten);
    alle.AddRange(eigene);
    if(opt.vorgaben!=null)foreach(var v in opt.vorgaben)if(v!=null)alle.Add(v);
    var vor=ktx.vorort;
    alle.Sort(delegate(WeltSiedlungKandidat a,WeltSiedlungKandidat b){
     double da=(a!=null&&FernwegDienst.Zahl(a.ort.x)&&FernwegDienst.Zahl(a.ort.z))?FernwegDienst.Dist(a.ort,vor):double.PositiveInfinity;
     double db=(b!=null&&FernwegDienst.Zahl(b.ort.x)&&FernwegDienst.Zahl(b.ort.z))?FernwegDienst.Dist(b.ort,vor):double.PositiveInfinity;
     int c=da.CompareTo(db);if(c!=0)return c;
     double wa=a!=null?a.wert:0.0,wb=b!=null?b.wert:0.0;int d=wb.CompareTo(wa);if(d!=0)return d;
     return string.CompareOrdinal(a!=null&&a.id!=null?a.id:"",b!=null&&b.id!=null?b.id:"");
    });
    foreach(var k in alle){if(k==null)continue;string id=k.id;if(string.IsNullOrEmpty(id))id="vorschlag."+((long)Math.Round(k.ort.x)).ToString(CultureInfo.InvariantCulture)+"."+((long)Math.Round(k.ort.z)).ToString(CultureInfo.InvariantCulture);if(gesehen.Add(id))kandidaten.Add(k);}
    ergebnis.kandidatenGefunden=kandidaten.Count;kandidatIndex=0;phase=4;rest--;arbeit++;
   } else if(phase==4){
    if(kandidatIndex>=kandidaten.Count||ausgewaehlt.Count>=opt.maxStandorte){FertigSetzen();break;}
    var v=kandidaten[kandidatIndex++];rest--;arbeit++;
    var st=FernwegDienst.PruefeStandortIntern(welt,v,opt,ktx,ausgewaehlt);
    if(st.standortGeprueft){
     var ziele=FernwegDienst.ZielListe(opt,ktx,st.kandidat.ort);int versuche=0;bool geroutet=false;
     foreach(var z in ziele){
      if(versuche>=opt.maxZielversuche)break;versuche++;
      string richtung;WeltPunkt zielP;string zielArt;
      if(z.id==StauVorort.Id){zielP=FernwegDienst.VorortAnsatz(ktx.vorort,st.kandidat.ort,opt,out richtung);zielArt="vorort";}
      else {zielP=FernwegDienst.OrtAnsatz(z,st.kandidat.ort,opt,out richtung);zielArt="verifizierterOrt";}
      string grund=null;FernwegBrueckenbedarf br=null;
      var kor=FernwegDienst.SucheKorridorIntern(welt,st.kandidat.ort,zielP,opt,ktx,st.kandidat.id,z.id,zielArt,richtung,out grund,out br);
      if(kor!=null&&kor.gelaendeKorridorGeprueft){
       st.ausgewaehlt=true;st.zielId=z.id;st.vorortRichtung=richtung;
       st.auswahlGruende.Add("Verbindung: "+zielArt+" "+z.id+" ueber Variante "+kor.variante+", "+FernwegDienst.Inv("{0:F0}",kor.laengeMeter)+" m, maxSteigung "+FernwegDienst.Inv("{0:F2}",kor.maxSteigung));
       ausgewaehlt.Add(st);ergebnis.korridore.Add(kor);ergebnis.handelsvorschlaege.orte.Add(st.kandidat);ergebnis.handelsvorschlaege.wege.Add(kor.kandidat);
       geroutet=true;break;
      }
      st.ablehnungsGruende.Add("Kein befahrbarer Korridor zu "+z.id+": "+(grund!=null?grund:"unbekannt"));
      if(br!=null){st.brueckeNoetig=true;st.bruecke=br;ergebnis.bruecken.Add(br);}
     }
     if(!geroutet){st.ausgewaehlt=false;if(st.ablehnungsGruende.Count==0)st.ablehnungsGruende.Add("Kein befahrbarer Korridor");}
    }
    ergebnis.standorte.Add(st);
   }
  }
  ergebnis.arbeit=arbeit;ergebnis.schritte=schritte;ergebnis.kandidatenVersuche=suche.Versuche;ergebnis.fertig=fertig;
 }
}
}
