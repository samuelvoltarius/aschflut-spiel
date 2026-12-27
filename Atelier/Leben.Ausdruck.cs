using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Ausdruck nach der Lage (O118). Wer die Person führt, setzt nur die Größen; Gesicht, Atem und Kopf folgen von selbst.
//   last          0..1 Anstrengung beim Heben, Schieben, Graben: Lippen zu, Brauen zusammen, stoßweises Ausatmen
//   muede         0..1 schwere Lider, sinkender Kopf, langsamer Lidschlag, ab und zu ein Gähnen
//   Gruesse()     Brauen kurz hoch, Lächeln, ein Nicken
//   Lache(s)      lachen für s Sekunden
public sealed partial class Leben {
 public float last,muede;
 public float Lidschwere{get;private set;}
 float mueh,muehV,grussZeit=99,lachRest,lach,lachV,gaehn=99,gaehnRest=20,schub2;
 public void Gruesse(){if(grussZeit<2)return;grussZeit=0;nickZeit=0;nickRest=Spanne(3,6);}
 public void Lache(float s){lachRest=Max(lachRest,s);}
 // Nach der Mimik aus Rede und Angst; Angst geht immer vor.
 void AusdruckSchritt(float dt){
  float frei=1-Bang;Feder(ref mueh,ref muehV,last,4,dt);float m=Clamp01(mueh)*frei;grussZeit+=dt;
  if(muede>.45f&&rede==0&&m<.1f&&(gaehnRest-=dt)<=0){gaehn=0;gaehnRest=Spanne(18,45);}gaehn+=dt;
  float g=gaehn<3.2f?Weich(gaehn/.9f)*(1-Weich((gaehn-2.1f)/1.1f))*frei:0;
  Lidschwere=Clamp01(.75f*muede*frei+.9f*g);
  if(m>.003f){
   schub2+=dt/Lerp(1.9f,1.05f,m);float p=Repeat(schub2,1),stoss=p<.62f?0:Sin(PI*(p-.62f)/.38f); // halten, dann ausstoßen
   float still=1-Clamp01(Kiefer*4);
   Eng=Lerp(Eng,.62f,m*.8f);Sorge=Lerp(Sorge,.62f,m*.8f);Brauen=Lerp(Brauen,0,m);Laecheln*=1-.9f*m;
   Lippenschluss=Lerp(Lippenschluss,.9f*(1-stoss),m*still);Kiefer=Max(Kiefer,.24f*stoss*m);Rund=Max(Rund,.40f*stoss*m);
  }
  if(grussZeit<2.2f){float b=Weich(grussZeit/.12f)*(1-Weich((grussZeit-.30f)/.30f)),l=Weich(grussZeit/.35f)*(1-Weich((grussZeit-1.2f)/1f));Brauen=Max(Brauen,.75f*b*frei);Laecheln=Max(Laecheln,.80f*l*frei);}
  lachRest-=dt;Feder(ref lach,ref lachV,lachRest>0?1:0,6,dt);
  if(lach>.01f){float k=Clamp01(lach)*frei,takt=.5f+.5f*Sin(zeit*2*PI*4.3f);Laecheln=Lerp(Laecheln,1,k);Eng=Lerp(Eng,.7f,k);Kiefer=Max(Kiefer,k*(.22f+.22f*takt));schlagV+=7*dt*k*(takt-.5f)*60*.1f;}
  if(g>.003f){Kiefer=Max(Kiefer,.95f*g);Rund=Max(Rund,.35f*g);Lippenschluss*=1-g;Brauen=Max(Brauen,.55f*g);Eng=Max(Eng,.5f*g);}
 }
 // Müde sinkt der Kopf, beim Gähnen geht er zurück.
 float AusdruckNick=>7*muede*(1-Bang)-8*(gaehn<3.2f?Weich(gaehn/.9f)*(1-Weich((gaehn-2.1f)/1.1f)):0);
 // Ohne Arbeit hängen die Arme nicht gleich: eine Hand hakt den Daumen in den Gürtel, nach einer Weile wechselt es.
 // Nur für Männer mit Gürtel (hut); die ältere Frau hält ihr Tuch, die Spielfigur hat eigene Haltungen.
 float guertel,guertelV,guertelRest=1.5f;int guertelHand=1;bool guertelZiel;
 void Ruhearm(Skelett r,float w){
  if(!hut||selbst)return;float dt=augDt;
  if((guertelRest-=dt)<=0){if(guertel<.05f){guertelZiel=Zufall()<.75f;guertelHand=rechtsFrei&&Zufall()<.6f?1:0;guertelRest=guertelZiel?Spanne(9,22):Spanne(4,9);}else{guertelZiel=false;guertelRest=1.2f;}}
  bool darf=guertelZiel&&stand>.9f&&angst<.02f&&last<.05f&&tiefe<.1f&&r.schlag==null&&(guertelHand==0?linksFrei:rechtsFrei);
  Feder(ref guertel,ref guertelV,darf?1:0,4,Max(.001f,dt));float k=Weich(guertel)*w*Weich(stand)*(1-Clamp01(geste*1.4f*(guertelHand==0?1:zweite)));if(k<.004f)return;
  float z=guertelHand==0?-1:1;var b=r.stelle[r.becken];var q=r.drehung[r.becken]*Quaternion.Inverse(Daten.Q(r.mass.refPose,r.becken*7+3));
  Handziel(r,guertelHand,b+q*new Vector3(z*.185f,.075f,.105f),b+q*new Vector3(z*.42f,.26f,-.14f),k);
  Auflegen(r,guertelHand,q*new Vector3(-z*.30f,-.85f,.42f),q*new Vector3(-z*.72f,-.15f,-.68f),k);Faust(r,guertelHand,.42f*k);
 }
 internal float Schwerarbeit=>Clamp01(mueh);internal float Furcht=>Clamp01(Bang);
}
}
