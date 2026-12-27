using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Was man vom Händler bei einer Panne sieht (O150): Er geht ans gebrochene Rad und kniet davor. Kommt jemand näher, steht er auf und winkt.
// Nur Anzeige, die Regeln stehen in Wagenstoerung.cs. Maße für Knien und Winken von menschen (Austausch-menschen/haendler-radbruch).
internal sealed class Pannenhaltung {
 const float Gehen=1.25f,Knien=1.3f,Nah=12,Weit=14;
 // weg 0 am Gespann, 1 am Rad. knie und wink 0 bis 1.
 float weg,knie,wink,takt,blick;bool nah,platz,blickBekannt;Handelsroute route;Vector2 rad;float arbeitAlt=-1,arbeitTempo;
 bool schafft;float zeit;
 public bool Unterwegs{get;private set;}
 public bool Aktiv=>weg>0||knie>0||wink>0||blickBekannt;
 public bool AmGespann=>weg<=0;
 public float Kniet=>knie;public float Winkt=>wink;

 static float Zu(float a,float b,float schritt)=>MoveTowards(a,b,schritt);
 public void Schritt(Fahrt f,Handelsroute r,Vector2 wagen,Vector2 vor,bool tier,float greift,ref Vector2 ort,ref float richtung,bool erst,float dt){
  Unterwegs=false;zeit+=dt;if(r==null||!ReferenceEquals(route,r)){route=r;weg=knie=wink=0;nah=platz=blickBekannt=false;arbeitAlt=-1;}
  if(r==null)return;
  bool panne=r.Panne>0&&r.UeberfallPhase!=2;if(!panne&&!Aktiv)return;
  var rechts=new Vector2(vor.y,-vor.x);Stoerung x=null;if(panne)foreach(var q in f.Stoerungen.liste)if(q.stand==1&&(q.art==Fahrt.StoerungRad||q.art==Fahrt.StoerungZugtier)&&q.gegenstand==r.HandelsNr.ToString())x=q;
  schafft=panne&&(f.HaendlerTut.StartsWith("Flickt")||f.HaendlerTut.StartsWith("Versorgt"));
  // Kurz bevor das Rad fertig ist, geht er zurück ans Gespann: Der Wagen soll nicht ohne ihn anrollen.
  bool fertig=false;if(x!=null){if(arbeitAlt>=0&&dt>0)arbeitTempo=Lerp(arbeitTempo,Max(0,x.geleistet-arbeitAlt)/dt,.1f);arbeitAlt=x.geleistet;fertig=arbeitTempo>.01f&&(x.arbeit-x.geleistet)/arbeitTempo<(tier?2.6f:4.4f);}
  bool amRad=r.Panne==1&&panne&&!fertig;
  if(amRad&&!platz&&weg<=0){platz=Platz(f,wagen,vor,rechts,out rad);}if(!amRad&&weg<=0)platz=false;amRad&=platz;
  // Wer kommt? Die Spielfigur oder jemand aus dem Dorf, der helfen will.
  Vector2 gast=default;float d=float.MaxValue;void Kommt(Vector2 q){float e=(q-wagen).magnitude;if(e<d){d=e;gast=q;}}
  if(panne){if(f.p.hp>0)Kommt(f.p.ort);if(f.Dorf!=null&&x!=null)foreach(var a in f.Dorf.leute)if(a.zweck==Dorfzweck.Richten&&a.partner==x.id&&f.DorfOrt(a.id) is Vector2 o)Kommt(o);}
  nah=d<(nah?Weit:Nah);bool gruss=panne&&nah&&!schafft&&!fertig;
  // Drei Sekunden winken, dann den Arm sinken lassen und nach einer Weile wieder.
  takt=gruss?takt+dt:0;bool winkt=gruss&&knie<=0&&!Unterwegs&&Repeat(takt,8)<4.6f;
  Vector2 von=ort;var linie=new List<Vector2>{von};if(!tier){linie.Add(wagen+vor*2.15f+rechts*.85f);linie.Add(wagen+vor*1.15f+rechts*1.5f);}
  Vector2 Am(Vector2 q)=>wagen+vor*q.x+rechts*q.y;linie.Add(Am(rad));float lang=0;for(int i=1;i<linie.Count;i++)lang+=(linie[i]-linie[i-1]).magnitude;lang=Max(.1f,lang);
  float schritt=erst?9:dt*Gehen/lang;float wegAlt=weg;
  if(amRad){if(wink<=0&&(greift<.05f||tier||erst))weg=Zu(weg,1,schritt);}else if(knie<=0&&wink<=0)weg=Zu(weg,0,schritt);
  Vector2 lauf=vor;if(weg>0){float s=weg*lang;for(int i=1;i<linie.Count;i++){float l=(linie[i]-linie[i-1]).magnitude;if(s<=l||i==linie.Count-1){ort=Vector2.Lerp(linie[i-1],linie[i],l<.001f?1:s/l);lauf=(linie[i]-linie[i-1])*(weg>=wegAlt?1:-1);break;}s-=l;}}
  Unterwegs=!erst&&Abs(weg-wegAlt)>1e-5f;bool da=weg>=1;
  float soll=Unterwegs&&lauf.sqrMagnitude>1e-4f?Fahrt.Winkel(lauf):gruss&&(da||!amRad)&&(gast-ort).sqrMagnitude>.04f?Fahrt.Winkel(gast-ort):da?Fahrt.Winkel(wagen+vor*rad.x-ort):richtung;
  if(!blickBekannt||erst){blick=erst?soll:richtung;blickBekannt=true;}
  float fehl=DeltaAngle(blick*Rad2Deg,soll*Rad2Deg);
  if(knie<=0&&(wink<=.6f||gruss)){blick+=Clamp(fehl,-190*dt,190*dt)*Deg2Rad;fehl=DeltaAngle(blick*Rad2Deg,soll*Rad2Deg);}
  bool darfKnien=da&&!Unterwegs&&amRad&&!gruss&&wink<=0&&(knie>0||Abs(fehl)<4);knie=erst?(darfKnien?1:0):Zu(knie,darfKnien?1:0,dt/Knien);
  wink=Zu(wink,winkt&&Abs(fehl)<35&&!Unterwegs?1:0,erst?1:dt/.55f);
  if(weg<=0&&knie<=0&&wink<=0&&!gruss&&Abs(DeltaAngle(blick*Rad2Deg,richtung*Rad2Deg))<2)blickBekannt=false;else richtung=blick;
 }
 // Freier Platz außen am gebrochenen linken Rad (rechts gilt in Spielkoordinaten, im Bild ist es links), notfalls etwas vor oder hinter der Nabe. In Metern vor und rechts der Achse.
 static bool Platz(Fahrt f,Vector2 wagen,Vector2 vor,Vector2 rechts,out Vector2 rad){
  foreach(float seit in new[]{1.66f,1.78f})foreach(float laengs in new[]{0f,.18f,-.18f,.34f,-.34f}){rad=new Vector2(laengs,seit);var q=wagen+vor*laengs+rechts*seit;if(!f.g.Frei(q,.3f,f.Offen)||!f.g.Frei(q+rechts*.35f,.2f,f.Offen)||(f.p.ort-q).sqrMagnitude<.5f)continue;
   bool besetzt=false;if(f.Dorf!=null)foreach(var a in f.Dorf.leute)if(f.DorfOrt(a.id) is Vector2 o&&(o-q).sqrMagnitude<.5f)besetzt=true;if(!besetzt)return true;}
  rad=default;return false;
 }

 public void Pose(Skelett sk){
  if(knie>0)Knie(sk,SmoothStep(0,1,knie));if(wink>0)Winken(sk,SmoothStep(0,1,wink));
 }
 static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
 void Knie(Skelett sk,float w){
  var nr=sk.mass.nr;Vector3 Ruhe(int j)=>Daten.V(sk.mass.rest,3*j);int[] fuss={nr["foot_l"],nr["foot_r"]},ballen={nr["ball_l"],nr["ball_r"]};
  var stand=new[]{sk.stelle[fuss[0]],sk.stelle[fuss[1]]};var dreh=new[]{sk.drehung[fuss[0]],sk.drehung[fuss[1]]};var zeh=new[]{sk.drehung[ballen[0]],sk.drehung[ballen[1]]};
  int oben=nr["thigh_r"],knieR=nr["calf_r"];float lo=(Ruhe(knieR)-Ruhe(oben)).magnitude,lu=(Ruhe(fuss[1])-Ruhe(knieR)).magnitude,boden=Min(stand[0].y-Ruhe(fuss[0]).y,stand[1].y-Ruhe(fuss[1]).y);
  float vorn=S(0,.4f,w),hinten=S(.2f,.7f,w),tief=S(.12f,1,w);var b=sk.stelle[sk.becken];
  // Das Knie liegt nicht tiefer als 8,8 cm, sonst sinkt der Stoff in den Boden.
  var schub=new Vector3(0,boden+.088f+lo*.985f-sk.stelle[oben].y,0)*tief;for(int i=0;i<sk.stelle.Length;i++)sk.stelle[i]+=schub;
  sk.DreheUm(sk.becken,Quaternion.Euler(4*tief,0,0));
  Vector3[] ziel={new Vector3(b.x-.12f,boden+Ruhe(fuss[0]).y,b.z+lo*.95f),new Vector3(b.x+.11f,boden+.10f,b.z-lu*.96f)};float[] anteil={vorn,hinten};
  for(int i=0;i<2;i++){string e=i==0?"_l":"_r";int s=i==0?-1:1;float a=anteil[i];var p=Vector3.Lerp(stand[i],ziel[i],a)+Vector3.up*(.07f*Sin(PI*a)*(1-tief*.5f));int k=nr["calf"+e];
   sk.Kette(nr["thigh"+e],k,fuss[i],p,(sk.stelle[nr["thigh"+e]]+p)*.5f+new Vector3(i==0?-.05f:.01f,0,.6f),1);
   sk.DreheUm(fuss[i],Quaternion.Euler(i==0?0:70*a,s*4*a,0)*dreh[i]*Quaternion.Inverse(sk.drehung[fuss[i]]));sk.DreheUm(ballen[i],zeh[i]*Quaternion.Inverse(sk.drehung[ballen[i]]));}
  float nick=(20+(schafft?5*Sin(zeit*5.2f):2*Sin(zeit*.7f)))*tief;
  sk.DreheUm(nr["spine_01"],Quaternion.Euler(nick*.35f,0,0));sk.DreheUm(nr["spine_02"],Quaternion.Euler(nick*.35f,0,0));sk.DreheUm(nr["spine_03"],Quaternion.Euler(nick*.3f,0,0));
  sk.DreheUm(nr["neck_01"],Quaternion.Euler(4*tief,3*Sin(zeit*.53f)*tief,0));sk.DreheUm(sk.kopf,Quaternion.Euler(5*tief,4*Sin(zeit*.53f)*tief,0));
  for(int i=0;i<2;i++){int v=i==0?-1:1;string e=i==0?"_l":"_r";var c=sk.stelle[nr["upperarm"+e]];float reg=schafft&&v>0?.075f*Sin(zeit*5.2f):.018f*Sin(zeit*(v>0?.9f:.7f));
   Arm(sk,v,tief,c+new Vector3(-v*.03f,(v>0?-.20f:-.27f)+reg,.40f-Abs(reg)*.3f),c+new Vector3(v*.3f,-.6f,-.1f),new Vector3(-v*.2f,.1f,1),new Vector3(-v*.8f,-.6f,0));}
 }
 void Winken(Skelett sk,float w){
  var nr=sk.mass.nr;sk.DreheUm(nr["clavicle_r"],Quaternion.Euler(0,0,10*w));int o=nr["upperarm_r"],u=nr["lowerarm_r"],h=nr["hand_r"];var c=sk.stelle[o];
  float lo=(sk.stelle[u]-c).magnitude,lu=(sk.stelle[h]-sk.stelle[u]).magnitude,g=104*Deg2Rad;var ellbogen=c+new Vector3(Sin(g)*.86f,-Cos(g),Sin(g)*.42f).normalized*lo;
  float hin=Sin(zeit*7.4f);var unter=new Vector3(.20f+.44f*hin,1,.16f).normalized;
  Arm(sk,1,w,ellbogen+unter*lu,ellbogen,new Vector3(unter.x+.12f*hin,unter.y,unter.z),Vector3.forward);
  sk.DreheUm(nr["spine_03"],Quaternion.Euler(0,0,-2.5f*w));sk.DreheUm(sk.kopf,Quaternion.Euler(-3*w,0,2*w));
 }
 // Der Löser setzt die Beugeebene schon bei kleinem Gewicht ganz um, deshalb wandert sie hier mit.
 static void Arm(Skelett sk,int seite,float w,Vector3 ziel,Vector3 pol,Vector3 finger,Vector3 flach){
  var nr=sk.mass.nr;string e=seite>0?"_r":"_l";int o=nr["upperarm"+e],u=nr["lowerarm"+e],h=nr["hand"+e];Vector3 Ruhe(int j)=>Daten.V(sk.mass.rest,3*j);
  var p=sk.stelle[o];var hand0=sk.drehung[h];var hin=Vector3.Lerp(sk.stelle[h],ziel,w);var achse=(hin-p).normalized;var alt=Vector3.ProjectOnPlane(sk.stelle[u]-p,achse);var neu=Vector3.ProjectOnPlane(pol-p,achse);
  var ebene=alt.sqrMagnitude>1e-7f&&neu.sqrMagnitude>1e-7f?Vector3.Slerp(alt.normalized,neu.normalized,w):neu;sk.Kette(o,u,h,hin,p+ebene,1);
  var f0=(Ruhe(nr["middle_01"+e])-Ruhe(h)).normalized;var n0=Vector3.Cross(f0,Ruhe(nr["index_01"+e])-Ruhe(nr["pinky_01"+e])).normalized*seite; // Handfläche nach innen
  var hand=Quaternion.Slerp(hand0,Quaternion.LookRotation(finger,flach)*Quaternion.Inverse(Quaternion.LookRotation(f0,n0)),w);
  var a=(sk.stelle[h]-sk.stelle[u]).normalized;var d=hand*Quaternion.Inverse(sk.drehung[u]);float twist=2*Atan2(Vector3.Dot(new Vector3(d.x,d.y,d.z),a),d.w)*Rad2Deg;
  sk.DreheUm(nr["fore_twist"+e],Quaternion.AngleAxis(.56f*w*DeltaAngle(0,twist),a));sk.DreheUm(h,hand*Quaternion.Inverse(sk.drehung[h]));
 }
}
public partial class Ablauf {
 readonly Pannenhaltung pannenhaltung=new Pannenhaltung();
}
}
