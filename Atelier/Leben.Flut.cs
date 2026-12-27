using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Erschrecken, Rufen, Fliehen und Waten über der Grundpose (O49).
// Das Verhalten entscheidet, wer wann wohin läuft. Diese Datei zeigt nur, wie ein Körper das tut.
//   Erschrick(ort)  zusammenfahren, hinschauen, einen Schritt zurückweichen (einmal rufen)
//   gefahr          Weltort der Gefahr, solange die Person Angst hat; null beruhigt sie langsam
//   flucht 0..1     Rennen in Panik: Vorlage, Blicke über die Schulter
//   wasser          Wassertiefe an der Figur in Metern
//   rede=3          rufen, der freie Arm winkt
public sealed partial class Leben {
 public Vector3? gefahr;
 public float flucht,wasser;
 // Anteil des trockenen Tempos, das in dieser Tiefe noch möglich ist, samt Rucken gegen den Widerstand.
 public float Wassertempo=>Lerp(1,.30f,Weich(tiefe/.65f))*(1+.32f*Weich(tiefe/.35f)*watRuck);
 public float Angst=>angst;
 // Ab hier darf losgelaufen werden: Schreck verarbeitet und die Person steht frei. Aus Arbeit, Sitz oder Trage führt erst das Verhalten heraus.
 public bool Laufbereit=>schreckZeit>.75f&&anteil>.9f;
 public bool Erschrocken=>schreckZeit<1.5f;
 float schreckZeit=99,schreckMass=1,schreck,schreckV,angst,ruf,rufV,tiefe,tiefeV,watRuck,zurueck,zurueckV,fliehen;
 int schrittbein;bool gewichen;float atemlos; // nach der Flucht: wieder normal stehen, aber außer Atem
 // Nur für die Formenschau der Menschenprobe: ein Gesichtskanal voll, alle anderen aus. -2 = aus.
 public static int Kanalprobe=-2;
 public void Erschrick(Vector3 ort,float staerke=1){
  gefahr=ort;gewichen=false;schreckZeit=0;schreckMass=staerke;schrittbein=seite>0?0:1; // das unbelastete Bein weicht zurück
  blickRest=.02f;Lider.In(.12f);mitGeste=0;phrase=0;pause=.55f;
 }
 // Gewicht jetzt auf das andere Bein, zum Beispiel wenn etwas die Aufmerksamkeit weckt.
 public void Verlagern(float dauer=3){seiteZiel=(seite>0?-1:1)*.95f;seiteRest=dauer;}
 void FlutSchritt(float dt){
  schreckZeit+=dt;angst=MoveTowards(angst,gefahr.HasValue?1:0,dt/(gefahr.HasValue?.22f:5));
  // Kurze Reaktionszeit, dann schnell hoch, langsam gelöst. Der Rest bleibt als Anspannung stehen.
  float t=schreckZeit,ziel=(t<.10f?0:t<.42f?1.12f:Lerp(1,.22f,Weich((t-.42f)/1.1f)))*schreckMass*(t<6||gefahr.HasValue?1:0);
  if(t>90)ziel=0;Feder(ref schreck,ref schreckV,Max(ziel,.2f*angst),t<.42f?21:7,dt);
  Feder(ref zurueck,ref zurueckV,gefahr.HasValue&&!gewichen&&t>.26f&&t<90?schreckMass:0,t<1.4f?9:3,dt);
  Feder(ref ruf,ref rufV,rede==3?1:0,7,dt);Feder(ref tiefe,ref tiefeV,Max(0,wasser),6,dt);
  fliehen=MoveTowards(fliehen,flucht,dt/.45f);if(fliehen>.6f)gewichen=true;atemlos=MoveTowards(atemlos,fliehen>.5f?1:0,dt/(fliehen>.5f?2.5f:11));
 }
 // Fuß des zurückweichenden Beins: heben, nach hinten setzen, stehen bleiben.
 Vector3 Ausweichen(int bein){
  if(bein!=schrittbein||zurueck<.002f)return default;float p=Clamp01(zurueck);
  return new Vector3((bein==0?-1:1)*.045f*p,(rock?.12f:.30f)*p*(1-p),(rock?-.20f:-.31f)*p);
 }
 Vector3 SchreckBecken=>new Vector3(0,-.052f*schreck,-.045f*schreck-(rock?.05f:.13f)*Clamp01(zurueck));
 void SchreckRumpf(Skelett r,float w){
  float k=schreck*w,f=fliehen*w;
  if(k>.003f){
   // Zusammenziehen: Bauch zurück, oberer Rücken rund, Schultern an die Ohren.
   r.DreheUm(s1,Quaternion.Euler(-5.5f*k,0,0));r.DreheUm(s2,Quaternion.Euler(5*k,0,0));r.DreheUm(s3,Quaternion.Euler(6.5f*k,0,0));
   r.DreheUm(clavL,Quaternion.Euler(0,0,-10*k));r.DreheUm(clavR,Quaternion.Euler(0,0,10*k));
  }
  // Außer Atem: vornübergebeugt, die Schultern heben sich mit jedem Zug.
  float a=Weich(atemlos)*(1-fliehen)*Weich(stand)*w;if(a>.003f){float zug=Atem;r.DreheUm(s1,Quaternion.Euler((rock?5:9)*a,0,0));r.DreheUm(s2,Quaternion.Euler((5-6*zug)*a,0,0));r.DreheUm(clavL,Quaternion.Euler(0,0,-6*zug*a));r.DreheUm(clavR,Quaternion.Euler(0,0,6*zug*a));}
  if(f>.003f){r.DreheUm(clavL,Quaternion.Euler(0,0,-4*f));r.DreheUm(clavR,Quaternion.Euler(0,0,4*f));}
 }
 void Handziel(Skelett r,int hand,Vector3 ziel,Vector3 ellbogen,float w){
  if(w<=.002f)return;int o=hand==0?oaL:oaR,u=hand==0?uaL:uaR,h=hand==0?haL:haR;
  // Der Weg führt außen am Körper vorbei, nicht quer durch die Brust.
  var ist=r.stelle[h];float z=hand==0?-1:1;var p=Vector3.Lerp(ist,ziel,w)+new Vector3(z*.07f,0,.05f)*(4*w*(1-w));
  r.Kette(o,u,h,p,Vector3.Lerp(r.stelle[u],ellbogen,w),1);
 }
 // Dreht die Handfläche um den Unterarm und knickt das Handgelenk.
 void Handlage(Skelett r,int hand,float roll,float knick,float w){
  int u=hand==0?uaL:uaR,h=hand==0?haL:haR;float z=hand==0?1:-1;var a=(r.stelle[h]-r.stelle[u]).normalized;
  r.DreheUm(h,Quaternion.AngleAxis(z*roll*w,a));
  var quer=(r.stelle[fing[hand*12]]-r.stelle[fing[hand*12+9]]).normalized;r.DreheUm(h,Quaternion.AngleAxis(-z*knick*w,quer));
 }
 void SchreckArme(Skelett r,float w){
  Vector3 brust=r.stelle[s3];float schulter=(r.stelle[oaL].y+r.stelle[oaR].y)*.5f;
  float k=Clamp01(schreck)*w*(1-Weich(ruf*1.2f)*.0f)*(1-.8f*fliehen);
  for(int h=0;h<2;h++){
   if(h==0?!linksFrei:!rechtsFrei)continue;float z=h==0?-1:1;
   float eigen=k*(h==0?1:.82f),winkt=h==0||!linksFrei?ruf*w:0;
   if(eigen>.01f&&winkt<.98f){
    float v=eigen*(1-winkt);
    Handziel(r,h,new Vector3(brust.x+z*(h==0?.155f:.20f),schulter-(h==0?.10f:.20f),brust.z+(h==0?.34f:.30f)),new Vector3(brust.x+z*.40f,schulter-.33f,brust.z+.03f),v);
    Handlage(r,h,-62,38,v);
   }
   if(winkt>.01f){
    // Rufen: Arm hoch, weit ausholend winken.
    float schwung=Sin(zeit*7.6f);
    Handziel(r,h,new Vector3(brust.x+z*(.36f+.10f*schwung),schulter+.40f+.03f*schwung,brust.z+.20f),new Vector3(brust.x+z*.46f,schulter+.10f,brust.z+.05f),winkt);
    Handlage(r,h,-48,12+16*schwung,winkt);
   }
  }
 }
 // ---- Waten
 float zAltL,zAltR,swL,swR;bool zDa;
 void Waten(Skelett r,float w){
  float k=Weich(tiefe/.55f)*w;var L=r.stelle[footL]-r.stelle[r.becken];var R=r.stelle[footR]-r.stelle[r.becken];
  float dt=Max(.004f,augDt);if(!zDa){zAltL=L.z;zAltR=R.z;zDa=true;}
  float vl=(L.z-zAltL)/dt,vr=(R.z-zAltR)/dt;zAltL=L.z;zAltR=R.z;float g=1-Exp(-dt*16);
  swL=Lerp(swL,Clamp01(vl/.9f),g);swR=Lerp(swR,Clamp01(vr/.9f),g);watRuck=Lerp(watRuck,Max(swL,swR)*2-1,g);
  if(k<=.002f)return;
  float ph=Clamp((R.z-L.z)/.42f,-1,1);
  Vector3 fl=r.stelle[footL],fr=r.stelle[footR];var ql=r.drehung[footL];var qr=r.drehung[footR];Vector3 kl=r.stelle[calfL],kr=r.stelle[calfR];
  // Das schwingende Bein muss aus dem Wasser oder drückt sich hindurch: Knie hoch, Fuß näher am Körper.
  float hub=Lerp(.03f,.10f,Weich(tiefe/.6f));
  void Hebe(ref Vector3 f,ref Quaternion q,ref Vector3 knie,float s,float x){f+=new Vector3(x*.035f,hub*s,.03f*s)*k;knie+=new Vector3(x*.05f,.02f*s,.07f*s)*k;q=Quaternion.Slerp(q,Quaternion.Euler(24*s,0,0),.45f*k*s);}
  Hebe(ref fl,ref ql,ref kl,swL,-1);Hebe(ref fr,ref qr,ref kr,swR,1);
  // Gewicht deutlich über das stehende Bein, Becken tiefer und gegen den Druck nach vorn.
  float s=swL-swR;var weg=new Vector3(.062f*s,-.022f-.012f*Abs(s),.028f)*k;for(int j=0;j<r.stelle.Length;j++)r.stelle[j]+=weg;
  r.DreheUm(r.becken,Quaternion.Euler(4*k,-12*ph*k,-6f*s*k));
  r.Kette(thighL,calfL,footL,fl,kl+Vector3.forward*.12f,1);r.Kette(thighR,calfR,footR,fr,kr+Vector3.forward*.12f,1);
  r.DreheUm(footL,ql*Quaternion.Inverse(r.drehung[footL]));r.DreheUm(footR,qr*Quaternion.Inverse(r.drehung[footR]));
  r.DreheUm(s1,Quaternion.Euler((6+5*Abs(s))*k,9*ph*k,-1.5f*s*k));r.DreheUm(s2,Quaternion.Euler(3*k,8*ph*k,-3f*s*k));r.DreheUm(s3,Quaternion.Euler(0,7*ph*k,-3f*s*k));
 }
 void WatArme(Skelett r,float w){
  float k=Weich((tiefe-.22f)/.35f)*w;if(k<.01f)return;float ph=Clamp((r.stelle[footR].z-r.stelle[footL].z)/.42f,-1,1);
  var b=r.stelle[s3];float schulter=(r.stelle[oaL].y+r.stelle[oaR].y)*.5f;
  for(int h=0;h<2;h++){
   if(h==0?!linksFrei||rock:!rechtsFrei)continue;float z=h==0?-1:1;
   // Die Seite, zu der der Körper kippt, geht mit dem Arm hoch und weiter hinaus.
   float kipp=z*(swL-swR);Handziel(r,h,new Vector3(b.x+z*(.43f+.05f*kipp+.04f*Rausch(.7f,60+h)),schulter-.27f-.11f*kipp+.03f*Rausch(.9f,62+h),b.z+.17f+.15f*z*ph),new Vector3(b.x+z*.42f,schulter-.26f,b.z-.12f),k*.85f*(h==0?1-ruf:1));
   Handlage(r,h,-55,14,k*.7f);
  }
 }
}
}
