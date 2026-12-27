using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Skelett {
 public float schwimmAnteil,schwimmPhase,schwimmGleiten,schwimmAtem;
 // Geglättetes tatsächliches Tempo (0 = Wassertreten in Ruhe, 1 = Zug in Fahrt).
 public float schwimmTempo;
 // Gemessenes Welttempo (0..1, normiert auf die Schwimmhöchstgeschwindigkeit), von Spielerin.Pose aus der Ortsänderung.
 public float schwimmIst;
 // A closed shoulder path with zero winding: the underwater pull and
 // above-water return have distinct lateral clearance, avoiding a 180-degree
 // shortest-path seam during blends with rest or streamline.
 public static float SchwimmArmWinkel(float c){
   c-=Floor(c);float u=c<.48f?c/.48f:(c-.48f)/.52f;
   u=u*u*(3-2*u);return c<.48f?Lerp(-165,-38,u):Lerp(-38,-165,u);
 }
 public static float SchwimmRueckholung(float c){
   c-=Floor(c);return c<.48f?0:Sin(PI*(c-.48f)/.52f);
 }
 // Kopftiefe unter der Wasserlinie (0 = Kopf frei, 1 = ganz getaucht), aus den Rigpunkten in Spielerin.Pose.
 public float schwimmTauch;
 // Eigene, lückenlos mit festen Frequenzen integrierte Phasen (Ruhe, Fahrt, Tauchzug) und geglättete Größen.
 float schwimmPR,schwimmPF,schwimmPD,schwimmStreck,schwimmKopf,schwimmDreh;
 const int SOA=0,SUA=2,SOB=4,SUB=6,SKopf=8,SHand=9,SFuss=11;
 static readonly string[] schwimmNamen={"upperarm_l","upperarm_r","lowerarm_l","lowerarm_r","thigh_l","thigh_r","calf_l","calf_r","head","hand_l","hand_r","foot_l","foot_r"};
 int[] schwimmWurzel;int[][] schwimmBaum;
 // Gliedbäume einmal aufbauen, damit pro Frame weder Strings noch Listen entstehen.
 void SchwimmBaumBauen(){
   schwimmWurzel=new int[schwimmNamen.Length];schwimmBaum=new int[schwimmNamen.Length][];
   for(int k=0;k<schwimmNamen.Length;k++){
      var liste=new List<int>();
      if(!mass.nr.TryGetValue(schwimmNamen[k],out int root)){schwimmWurzel[k]=-1;schwimmBaum[k]=liste.ToArray();continue;}
      schwimmWurzel[k]=root;
      foreach(int i in mass.folge){
         int p=i;while(p>=0&&p!=root)p=mass.parent[p];
         if(p==root)liste.Add(i);
      }
      schwimmBaum[k]=liste.ToArray();
   }
 }
 // Die Quelldaten sind absolute riglokale Posen. Rotationen samt allen
 // Nachkommen um die jeweilige Schulter/Hüfte führen statt nur das Gelenk.
 void Schwimmglied(int k,Quaternion q){
   int root=schwimmWurzel[k];if(root<0)return;
   Vector3 pivotP=stelle[root];
   var baum=schwimmBaum[k];
   for(int n=0;n<baum.Length;n++){
      int i=baum[n];
      stelle[i]=pivotP+q*(stelle[i]-pivotP);drehung[i]=q*drehung[i];
   }
 }
 public void Schwimmpose(float dt=0){
   float a=Clamp01(schwimmAnteil);
   float ist=Clamp01(schwimmIst);
   if(a<=.001f){
      // Wasser vollständig verlassen (auch Warp/Sturz-Reset): geglättete Größen und Phasen sauber zurücksetzen.
      schwimmTempo=ist;schwimmTauch=0;schwimmPR=schwimmPF=schwimmPD=0;
      schwimmStreck=schwimmKopf=schwimmDreh=0;
      return;
   }
   if(schwimmBaum==null)SchwimmBaumBauen();
   // Ruhe und Fahrt weich überblenden: kein Sprung beim Anhalten oder Anschwimmen.
   schwimmTempo=dt>0?MoveTowards(schwimmTempo,ist,dt*2.2f):schwimmTempo;
   float t=Clamp01(schwimmTempo),ruhe=1-t;
   // Feste Frequenzen: das Tempo mischt nur die Ausschläge, nie die Phase (kein Phasensprung).
   float dtp=Max(0,dt);
   const float voll=2*PI;
   schwimmPR=Repeat(schwimmPR+dtp*1.4f,voll);
   schwimmPF=Repeat(schwimmPF+dtp*4f,voll);
   // Tauchzug: Strecken und Ausgleiten wechseln mit einer Rückholphase (Zug, Beinschlag), gekoppelt an die Tauchtiefe.
   schwimmPD=Repeat(schwimmPD+dtp*1.3f,voll);
   float tauch=Clamp01(schwimmTauch);
   float kurve=Clamp01((Cos(schwimmPD)+.35f)/.8f);
   float streckZiel=tauch*kurve*kurve*(3-2*kurve);
   schwimmStreck=dt>0?MoveTowards(schwimmStreck,streckZiel,dt*2.5f):schwimmStreck;
   float gleit=schwimmStreck;
   // Blend scalar angles in one bounded interval, never by shortest-angle
   // selection. Both phase seams and speed/dive blends remain continuous.
   float kreisGewicht=t*t*(3-2*t);
   for(int s=0;s<2;s++){
      float gegen=s==0?1:-1,versatz=s==0?0:PI;
      float pr=schwimmPR+versatz,pf=schwimmPF+versatz;
      float arm=Sin(pf);
      // Vortrieb und seitlich angehobene Rückholung bilden eine geschlossene Bahn;
      // Ruhe rudert unten, unter Wasser strecken sich beide Arme nach vorn.
      float kreis=SchwimmArmWinkel(pf/voll);
      float ruheW=-100+14*Sin(pr);
      float zug=Lerp(Lerp(ruheW,kreis,kreisGewicht),-165,gleit);
      float spreiz=(Lerp(34,16,t)+52*kreisGewicht*SchwimmRueckholung(pf/voll))*(1-gleit*.85f);
      Schwimmglied(SOA+s,Quaternion.Euler(a*zug,0,a*gegen*spreiz));
      // Ellbogen beugt den Unterarm nach vorn (negativ um rig X); Zug mit hohem Ellbogen, Rückholung locker.
      float ellbogen=Lerp(48+18*Sin(pr+1.2f),25+45*Max(0,-arm),t)*(1-.85f*gleit);
      Schwimmglied(SUA+s,Quaternion.Euler(-a*ellbogen,0,0));
      // Handgelenk: locker mitschwingend, beim Strecken in der Verlängerung des Unterarms.
      float hand=Lerp(10+8*Sin(pr+2.1f),-14+22*Sin(pf+.8f),t)*(1-gleit);
      Schwimmglied(SHand+s,Quaternion.Euler(a*hand,0,0));
      // Fahrt: Beinschlag; Ruhe: gegenläufiges Treten mit gebeugtem Knie; Gleiten: gestreckt.
      float bein=Lerp(Sin(pr),Sin(schwimmPF*2f+versatz),t);
      float streck=1-.8f*gleit;
      // Gegenlaeufige Knie oeffnen und schliessen auch seitlich; im
      // Vortrieb und beim Gleiten klingt diese Tretbewegung weich ab.
      float seitlich=-gegen*(18+10*Sin(pr))*ruhe*(1-gleit);
      Schwimmglied(SOB+s,Quaternion.Euler(a*bein*Lerp(26,21,t)*streck,0,a*seitlich));
      Schwimmglied(SUB+s,Quaternion.Euler(a*(Lerp(34,8,t)+Lerp(24,10,t)*Max(0,-bein))*streck,0,0));
      // Fuß folgt dem Beinschlag, beim Gleiten Spitze gestreckt.
      Schwimmglied(SFuss+s,Quaternion.Euler(a*(Lerp(6,12,t)*bein+22*gleit),0,0));
   }
   // Kopf: in Ruhe zum Atmen aus dem Wasser heben (um die Querachse aus den echten
   // Rigpunkten, nicht aus einem vermuteten Vorzeichen), in Fahrt nur leicht.
   // Hebewinkel und Atemdrehung werden gleitend nachgeführt, damit der Kopf weder springt noch überdreht.
   float hebZiel=Lerp(-17,7,t)*(1-gleit);
   float drehZiel=Clamp(schwimmAtem,-1,1)*Lerp(.5f,1,t)*(1-gleit);
   if(dt>0){schwimmKopf=MoveTowards(schwimmKopf,hebZiel,dt*90f);schwimmDreh=MoveTowards(schwimmDreh,drehZiel,dt*4f);}
   Quaternion heben=Quaternion.identity;
   Vector3 achse=stelle[kopf]-stelle[becken];
   if(achse.sqrMagnitude>.0001f){
      achse.Normalize();
      Vector3 gesicht=Vector3.ProjectOnPlane(drehung[kopf]*Vector3.forward,achse);
      if(gesicht.sqrMagnitude>.0001f)
         heben=Quaternion.AngleAxis(a*schwimmKopf,Vector3.Cross(gesicht.normalized,achse));
   }
   // Kopf und Rumpf rollen gemeinsam zur Atemseite und zurück; unter Wasser
   // wird diese Seitendrehung ausgeblendet.
   Schwimmglied(SKopf,heben*Quaternion.Euler(0,a*schwimmDreh*19,0));
 }
}
}
