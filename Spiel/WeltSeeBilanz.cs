using System;
namespace Aschflut {
// Volumenmodell eines vermessenen, zusammenhängenden lokalen Beckens. Das
// Auslassniveau muss vorab aus dem Gelände ermittelt werden. Unbekannter
// Abfluss wird als Auslauf bilanziert, ohne ein Ziel jenseits zu behaupten.
public sealed class WeltSeeBilanz {
 readonly double[] grund,summen;readonly double zellflaeche,einzug,auslass,kapazitaet;
 public double Vorrat{get;private set;} public double Nachlauf{get;private set;} public double Eingang{get;private set;} public double Verdunstung{get;private set;} public double Auslauf{get;private set;}
 public double Pegel{get;private set;} public double Flaeche{get;private set;} public double Auslass=>auslass;public double Kapazitaet=>kapazitaet;
 public WeltSeeBilanz(double[] boeden,double zellflaeche,double einzugQuadratmeter,double auslasshoehe,double startpegel){
  if(boeden==null||boeden.Length==0||!Endlich(zellflaeche)||zellflaeche<=0||!Endlich(einzugQuadratmeter)||einzugQuadratmeter<0||!Endlich(auslasshoehe)||!Endlich(startpegel))throw new ArgumentException("Ungültiges Seebecken");
  grund=(double[])boeden.Clone();Array.Sort(grund);foreach(double h in grund)if(!Endlich(h)||h>=auslasshoehe)throw new ArgumentException("Ungültiger Beckenboden");
  if(startpegel<grund[0]||startpegel>auslasshoehe)throw new ArgumentException("Startpegel außerhalb Becken");
  summen=new double[grund.Length+1];for(int i=0;i<grund.Length;i++)summen[i+1]=summen[i]+grund[i];
  this.zellflaeche=zellflaeche;einzug=Math.Max(einzugQuadratmeter,grund.Length*zellflaeche);auslass=auslasshoehe;kapazitaet=Volumen(auslass);Vorrat=Volumen(startpegel);Aktualisiere();
 }
 static bool Endlich(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
 double Volumen(double h){int lo=0,hi=grund.Length;while(lo<hi){int m=(lo+hi)/2;if(grund[m]<h)lo=m+1;else hi=m;}return (h*lo-summen[lo])*zellflaeche;}
 void Aktualisiere(){if(Vorrat<=0){Pegel=grund[0];Flaeche=0;return;}int lo=1,hi=grund.Length;while(lo<hi){int m=(lo+hi)/2;double grenze=(grund[m]*m-summen[m])*zellflaeche;if(Vorrat>grenze)lo=m+1;else hi=m;}Pegel=Math.Min(auslass,(Vorrat/zellflaeche+summen[lo])/lo);Flaeche=lo*zellflaeche;}
 // Niederschlag und Verdunstung in mm/h; Abflussbeiwert 0..1. Pegeländerung
 // pro Schritt explizit, kein Abzug aus nicht vorhandenem Wasser.
 public void Tick(double sekunden,double regenMmH,double verdunstungMmH,double abflussanteil){
  if(!Endlich(sekunden)||!Endlich(regenMmH)||!Endlich(verdunstungMmH)||!Endlich(abflussanteil)||sekunden<0||regenMmH<0||verdunstungMmH<0||abflussanteil<0||abflussanteil>1)throw new ArgumentException("Ungültige Wasserbilanz");
  double oberflaeche=Math.Min(Flaeche,einzug), flussRate=regenMmH*.001/3600*(einzug-oberflaeche)*abflussanteil;
  double direkt=regenMmH*.001*sekunden/3600*oberflaeche, versickerung=flussRate*sekunden;
  // Linearer Einzugsgebietsspeicher: analytisch integrierter verzögerter
  // Zufluss, damit die Bilanz auch bei großen Zeitschritten erhalten bleibt.
  const double tau=4*3600;double exponent=1-Math.Exp(-sekunden/tau);
  double zulauf=Nachlauf*exponent+flussRate*(sekunden-tau*exponent);
  Nachlauf=Math.Max(0,Nachlauf+versickerung-zulauf);
  double evap=Math.Min(Vorrat+direkt+zulauf,verdunstungMmH*.001*sekunden/3600*Flaeche);
  Eingang+=direkt+versickerung;Verdunstung+=evap;Vorrat+=direkt+zulauf-evap;
  double outflow=Math.Max(0,Vorrat-kapazitaet);Vorrat-=outflow;Auslauf+=outflow;Aktualisiere();
 }
 public bool SetzeZustand(double wert,double nachlauf){if(!Endlich(wert)||wert<0||wert>kapazitaet||!Endlich(nachlauf)||nachlauf<0)return false;Vorrat=wert;Nachlauf=nachlauf;Aktualisiere();return true;}
}
}
