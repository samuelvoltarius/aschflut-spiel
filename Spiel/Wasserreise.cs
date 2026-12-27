using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Die Wasserfläche in Welt2 liegt bei y=.21. Niederschlagsabfluss wird in
// Millimetern geführt und ist keine weitere Wasseroberfläche.
public sealed class Wasserreise {
 public const float Pegel=.21f;
 public static readonly Vector2 Becken=new Vector2(76,64);
 // Innerhalb dieses Radius ist der Ausstiegspunkt noch frei und außerhalb
 // beginnt regular begehbarer Boden (Zone oder Weg).
 public const float AusstiegsRadius=13.5f-.36f-.135f-.02f;
 // Gameplay-Werte zur Luft sind fiktional und werden nur mit dem Tick-dt
 // fortgeschrieben; es gibt keine zweite Simulationsuhr.
 public float Luftdauer=12f;
 public float Warnschwelle=.30f;
 public float KritischeSchwelle=.12f;
 public float Erholungsschwelle=.35f;
 public float Stromanteil=.12f;
 public float StromMax=.18f;
 public float AusstiegHilfeTempo=1.4f;
 public static float Rand(Vector2 p)=>13.5f-Vector2.Distance(p,Becken);
 public static float Stand(Gebiet g,Vector2 p){
   if(g!=null&&g.Bruch&&g.weltmodell!=null&&(p.x< -208||p.x>208||p.y< -240||p.y>176)){
      var ort=g.weltmodell.Ort(p.x,p.y);if(ort.Wasser)return (float)ort.Wasserstand;
   }
   return Pegel;
 }
 public static float Tiefe(Gebiet g,Vector2 p){
   if(g==null||!g.Bruch)return 0;
   if(g.weltmodell!=null&&(p.x< -208||p.x>208||p.y< -240||p.y>176)){
      var ort=g.weltmodell.Ort(p.x,p.y);return ort.Wasser?(float)ort.Wassertiefe:0;
   }
   return Rand(p)>=0?Max(0,Pegel-g.GrundHoehe(p)):0;
 }
 public bool Schwimmt{get;private set;}
 public float TiefeAktuell{get;private set;}
 public float Hub{get;private set;}
 public float Mischung{get;private set;}
 public float Tauchtiefe{get;private set;}
 public float Phase{get;private set;}
 public float Gleiten{get;private set;}
 // Normierter Luftvorrat 0..1. Verbrauch und Erholung laufen über Tick-dt.
 public float Luft{get;private set;}=1f;
 public float Luftvorrat=>Luft;
 public float Atem=>Luft;
 public float Atemluft=>Luft;
 public float LuftAnteil=>Clamp01(Luft);
 public float Luftzeit=>Clamp01(Luft)*Luftdauer;
 public bool Warnung{get;private set;}
 public bool LuftWarnung=>Warnung;
 public bool Kritisch=>Luft<=KritischeSchwelle;
 public bool Erschoepft{get;private set;}
 public bool Erzwungen=>Erschoepft;
 public bool AuftauchenErzwungen=>Erschoepft;
 public bool Atemnot=>Erschoepft||Luft<=0f;
 public bool UnterWasser{get;private set;}
 // Optionale, nullsichere Umweltzugänge aus der Reisenden-Schicht.
 public Func<Vector2,Vector2> Stromquelle;
 public Func<Vector2,float,bool> Freiraum;
 public Func<Vector2,Vector2,Vector2> Fortbewegen;
 // Strom am tatsächlichen Ort (Kartenrichtung, m/s) und wirksamer Anteil.
 public Vector2 Stromfeld{get;private set;}
 public Vector2 Stroemung{get;private set;}
 public Vector2 Strom=>Stroemung;
 public Vector2 ZugSchritt{get;private set;}
 public Vector2 LetzterZug{get;private set;}
 // Erreichbare Ausstiegsrichtung im steilen Uferbereich.
 public Vector2 AusstiegRichtung{get;private set;}
 public Vector2 AusstiegsRichtung=>AusstiegRichtung;
 public Vector2 AusstiegsZiel{get;private set;}
 public Vector2 AusstiegZiel=>AusstiegsZiel;
 public Vector2 Ausstieg=>AusstiegRichtung;
 public bool AusstiegsHilfe{get;private set;}
 public bool SteilesUfer{get;private set;}
 bool losgelassen;
 Vector2 basisOrt;
 bool basisGueltig;
 bool vorherBewegt;
 public float Atemdrehung=>Schwimmt?Pow(Max(0,Sin(Phase*.5f)),4)*(1-Clamp01(Tauchtiefe/.25f)):0;
 public void Tick(Gebiet g,Vector2 p,float dt,bool tauchen,bool bewegt){
   // Pause, angehaltene Zeit und ungültige Schritte verändern weder Luft noch Ort.
   if(!(dt>0f)||!float.IsFinite(dt))return;
   Vector2 eigen=p-basisOrt;
   bool steckt=basisGueltig&&vorherBewegt&&Rand(p)<2.6f&&eigen.magnitude<Max(.003f,.30f*1.65f*dt);
   float tiefe=Tiefe(g,p);TiefeAktuell=tiefe;
   bool vorher=Schwimmt;
   Schwimmt=Schwimmt?tiefe>.78f:tiefe>1.08f;
   if(Schwimmt&&!vorher)Gleiten=.32f;
   Gleiten=Max(0,Gleiten-Max(0,dt));
   float mix=Schwimmt?1:0;Mischung=MoveTowards(Mischung,mix,Max(0,dt)*2.5f);
   float maxTauchen=Max(0,tiefe-.55f);
   bool willTauchen=Schwimmt&&tauchen&&!Erschoepft;
   float tauchRate=Erschoepft?1.8f:.65f;
   Tauchtiefe=MoveTowards(Tauchtiefe,willTauchen?Min(.8f,maxTauchen):0f,Max(0,dt)*tauchRate);
   bool unter=Schwimmt&&Tauchtiefe>.25f;
   bool neuErschoepft=false;
   if(!Schwimmt){
      if(!tauchen)losgelassen=true;
      Luft=MoveTowards(Luft,1f,Max(0,dt)*1.5f);
      if(Luft>=1f){Erschoepft=false;Luft=1f;}
   }else if(unter){
      Luft-=Max(0,dt)/Max(.01f,Luftdauer);
      if(Luft<=0f){
         Luft=0f;
         if(!Erschoepft){Erschoepft=true;losgelassen=false;neuErschoepft=true;}
      }
   }else{
      if(!tauchen)losgelassen=true;
      Luft=MoveTowards(Luft,1f,Max(0,dt)*(Erschoepft?.30f:.45f));
      if(Erschoepft&&losgelassen&&Luft>=Erholungsschwelle)Erschoepft=false;
   }
   // Erzwungenes Auftauchen beginnt sofort und vor jeder weiteren Konsequenz.
   if(neuErschoepft||Erschoepft)Tauchtiefe=MoveTowards(Tauchtiefe,0f,Max(0,dt)*(neuErschoepft?1.8f:0f));
   if(Luft>1f)Luft=1f;if(Luft<0f)Luft=0f;
   if(Warnung){if(Luft>=Warnschwelle+.08f)Warnung=false;}
   else if(Luft<=Warnschwelle)Warnung=true;
   if(Luft>=1f&&!Schwimmt)Warnung=false;
   UnterWasser=Schwimmt&&Tauchtiefe>.25f;
   float ziel=Schwimmt?Max(0,tiefe-.20f-Tauchtiefe):0;
   Hub=MoveTowards(Hub,ziel,Max(0,dt)*2.2f);
   if(Schwimmt)Phase+=Max(0,dt)*(bewegt?4f:1.4f);
   // Örtliche Strömung aus dem tatsächlichen, vorzeichenbehafteten Abflussfeld.
   Vector2 roh=Vector2.zero;
   if(Schwimmt&&tiefe>.35f&&Stromquelle!=null){
      roh=Stromquelle(p);
      if(!float.IsFinite(roh.x)||!float.IsFinite(roh.y))roh=Vector2.zero;
   }
   Stromfeld=roh;
   Vector2 drift=Vector2.zero;
   if(Schwimmt&&tiefe>.35f){
      drift=Vector2.ClampMagnitude(roh*Max(0f,Stromanteil),Max(0f,StromMax));
   }
   Stroemung=drift;
   // Im steilen Uferbereich die nächste regulär erreichbare Ausstiegsstelle suchen.
   Vector2 zielOrt=Vector2.zero,richtung=Vector2.zero;
   bool hilfe=false,steil=false;
   if(Schwimmt&&g!=null&&g.Bruch&&g.gelaende!=null&&(Freiraum!=null||g.feld!=null)&&Rand(p)<2.6f){
      steil=FindeAusstieg(g,p,out zielOrt,out richtung,out hilfe);
   }
   AusstiegsZiel=zielOrt;AusstiegRichtung=richtung;AusstiegsHilfe=hilfe;SteilesUfer=steil;
   Vector2 schritt=drift*Max(0,dt);
   if(steckt&&hilfe&&richtung.sqrMagnitude>.000001f){
      schritt+=richtung*Max(0f,AusstiegHilfeTempo)*Max(0,dt);
   }
   ZugSchritt=schritt;
   Vector2 neu=p;
   if(Fortbewegen!=null&&schritt.sqrMagnitude>.0000000001f){
      var versuch=Fortbewegen(p,schritt);
      if(float.IsFinite(versuch.x)&&float.IsFinite(versuch.y))neu=versuch;
   }
   LetzterZug=neu-p;
   basisOrt=neu;basisGueltig=true;vorherBewegt=bewegt;
 }
 // Verknüpft die Wasserreise nullsicher mit der Reisenden-Schicht. Der
 // Umweltzugang (Abflussfeld) und die Bewegung nutzen ausschließlich
 // vorhandene, kollisionsgeprüfte Zugänge (Gebiet.Gehe mit wasser=true).
 public void Anbinden(Fahrt f){
   if(f==null)return;
   Stromquelle=q=>{
      if(f.g==null)return Vector2.zero;
      var s=Bodenwetter.AbflussAmOrt(f.g.Szene(q,Pegel));
      return new Vector2(s.y,-s.z);
   };
   Freiraum=(q,r)=>f.g!=null&&f.g.Frei(q,r,f.Offen,true);
   Fortbewegen=(von,schritt)=>{
      if(f.g==null)return von;
      Vector2 neu=f.g.Gehe(f.p.ort,schritt,.341f,f.Offen,true);
      f.p.ort=neu;return neu;
   };
 }
 public void Abbinden(){Stromquelle=null;Freiraum=null;Fortbewegen=null;}
 bool FreiFuerAusstieg(Gebiet g,Vector2 q,float r){
   if(g==null)return false;
   if(Freiraum!=null)return Freiraum(q,r);
   return g.Frei(q,r,true,true);
 }
 bool LinieFrei(Gebiet g,Vector2 a,Vector2 b,float r){
   Vector2 d=b-a;float l=d.magnitude;int n=Max(1,CeilToInt(l/.45f));
   for(int i=1;i<=n;i++){
      if(!FreiFuerAusstieg(g,a+d*(i/(float)n),r))return false;
   }
   return true;
 }
 bool StelleFrei(Gebiet g,float winkel){
   Vector2 dir=new Vector2(Cos(winkel),Sin(winkel));
   Vector2 q=Becken+dir*AusstiegsRadius;
   if(Tiefe(g,q)>.78f)return false;
   if(!FreiFuerAusstieg(g,q,.36f))return false;
   Vector2 aussen=Becken+dir*(AusstiegsRadius+.85f);
   return FreiFuerAusstieg(g,aussen,.36f);
 }
 bool FindeAusstieg(Gebiet g,Vector2 p,out Vector2 ziel,out Vector2 richtung,out bool hilfe){
   ziel=default;richtung=default;hilfe=false;
   Vector2 d=p-Becken;
   float winkel=d.sqrMagnitude>1e-6f?Atan2(d.y,d.x):0f;
   Vector2 radial=new Vector2(Cos(winkel),Sin(winkel));
   // Der direkte Weg zur eigenen Uferstelle ist frei: kein steiler Uferbereich.
   if(StelleFrei(g,winkel)){
      Vector2 q=Becken+radial*AusstiegsRadius;
      Vector2 r=q-p;
      ziel=q;richtung=r.sqrMagnitude>1e-6f?r.normalized:radial;
      return false;
   }
   // Sonst entlang des Ufers die nächste erreichbare Stelle suchen.
   const int Schritte=120;
   float best=-1;Vector2 bestZ=default;
   for(int i=1;i<=Schritte;i++){
      for(int s=-1;s<=1;s+=2){
         float w=winkel+s*i*(2f*PI/Schritte);
         if(!StelleFrei(g,w))continue;
         Vector2 q=Becken+new Vector2(Cos(w),Sin(w))*AusstiegsRadius;
         if(!LinieFrei(g,p,q,.345f))continue;
         float abstand=Vector2.Distance(p,q);
         if(best<0||abstand<best){best=abstand;bestZ=q;}
      }
      if(best>=0)break;
   }
   if(best<0)return true;
   Vector2 weg=bestZ-p;
   ziel=bestZ;richtung=weg.sqrMagnitude>1e-6f?weg.normalized:radial;hilfe=true;
   return true;
 }
 public Vector2 StromAmOrt(Vector2 p){
   if(Stromquelle==null)return Vector2.zero;
   Vector2 roh=Stromquelle(p);
   return float.IsFinite(roh.x)&&float.IsFinite(roh.y)?roh:Vector2.zero;
 }
 public void InKapitel(Kapitel k){
   if(k==null)return;
   // 0 bleibt Altstand/voll; 1..1001 trägt den Anteil 0..1 verlustarm.
   k.wasserluft=1+RoundToInt(Clamp01(Luft)*1000f);
   k.wassererschoepft=Erschoepft;
 }
 public void AusKapitel(Kapitel k){
   int wert=k==null?0:k.wasserluft;
   if(wert<=0||wert>1001){Luft=1f;Erschoepft=false;}
   else{Luft=Clamp01((wert-1)/1000f);Erschoepft=k.wassererschoepft;}
   losgelassen=false;Warnung=Luft<=Warnschwelle;
   UnterWasser=false;Stromfeld=Stroemung=ZugSchritt=LetzterZug=Vector2.zero;
   AusstiegRichtung=AusstiegsZiel=Vector2.zero;AusstiegsHilfe=SteilesUfer=false;
   basisOrt=default;basisGueltig=false;vorherBewegt=false;
 }
 public void Reset(){Schwimmt=false;TiefeAktuell=Hub=Mischung=Tauchtiefe=Phase=Gleiten=0;
   Luft=1f;Warnung=false;Erschoepft=false;losgelassen=false;UnterWasser=false;
   Stromfeld=Stroemung=ZugSchritt=LetzterZug=Vector2.zero;
   AusstiegRichtung=AusstiegsZiel=Vector2.zero;AusstiegsHilfe=SteilesUfer=false;
   basisOrt=default;basisGueltig=false;vorherBewegt=false;}
}
public partial class Fahrt {
 public readonly Wasserreise Wasser=new Wasserreise();
 public bool TauchEingabe;
}
}
