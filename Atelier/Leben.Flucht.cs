using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Arme und Rumpf auf der Flucht und im Wasser, je Person verschieden (O49).
//   Grundform  gebeugte Arme schwingen gegen die Beine, Schultern drehen gegen das Becken
//   rock       beide Hände raffen den Rock, kurze schwere Schritte
//   hut        eine Hand hält den Hut fest
//   stab       der Stab liegt in der rechten Hand: im Stand senkrecht, im Lauf waagerecht an der Hüfte, im Wasser als Stütze
public sealed partial class Leben {
 public bool rock,hut;public float lehne=1;
 public Quaternion? stab;                       // Lage der Waffe zur Hand; null = keine in der Hand
 public float Raffung{get;private set;}          // 0..1: wie weit der Rock gehoben ist
 bool Traegt(int hand)=>hand==1&&stab.HasValue;
 bool Frei(int hand)=>(hand==0?linksFrei:rechtsFrei)||Traegt(hand);
 // Rechter Fuß vorn = 1, linker Fuß vorn = -1.
 float Schrittlage(Skelett r)=>Clamp((r.stelle[footR].z-r.stelle[footL].z)/.42f,-1,1);
 void FluchtRumpf(Skelett r,float w){
  float f=fliehen*w;if(f<.003f)return;float ph=Schrittlage(r),nass=Weich(tiefe/.5f);
  // Kleine Vorlage aus der ganzen Wirbelsäule (die Laufbewegung bringt selbst gut 10 Grad mit), Schultern gegen das Becken, Gewicht fällt auf jeden Schritt.
  float v=(rock?2:2.5f)*lehne*(1-.45f*nass);r.DreheUm(s1,Quaternion.Euler(v*.55f*f,5*ph*f,0));r.DreheUm(s2,Quaternion.Euler(v*.35f*f,(rock?4:8)*ph*f,(rock?3.5f:1.2f)*ph*f));r.DreheUm(s3,Quaternion.Euler((rock?5:1)*f,(rock?3:8)*ph*f,(rock?2.5f:0)*ph*f));
 }
 void FluchtArme(Skelett r,float w){
  float nass=Weich((tiefe-.22f)/.35f),f=fliehen*w;float ph=Schrittlage(r);var b=r.stelle[s3];var becken=r.stelle[r.becken];
  if(rock){
   float k=Max(f,Weich((tiefe-.05f)/.2f)*w*angst);Raffung=k;if(k<.004f)return;
   for(int h=0;h<2;h++){if(!Frei(h))continue;float z=h==0?-1:1,m=k*(h==0?1:1-.9f*nass); // im tiefen Wasser sucht die Rechte Halt
    Handziel(r,h,becken+new Vector3(z*.205f,-.085f+.018f*Abs(ph),.165f+.03f*z*ph),new Vector3(b.x+z*.40f,becken.y+.20f,b.z-.14f),m);Handlage(r,h,-15,18,m);Faust(r,h,m);}
   return;
  }
  f*=1-nass;if(f<.004f)return;
  for(int h=0;h<2;h++){
   if(!Frei(h))continue;float z=h==0?-1:1,vorn=h==0?ph:-ph;int o=h==0?oaL:oaR,u=h==0?uaL:uaR,ha=h==0?haL:haR;var s=r.stelle[o];
   if(Traegt(h))continue;
   if(hut&&h==0){
    var q=r.drehung[r.kopf];// Handfläche auf der Hutkrone, Finger über die Kante nach innen gekrümmt.
    Handziel(r,h,r.stelle[r.kopf]+q*new Vector3(-.163f,.188f,.02f),s+new Vector3(-.26f,.12f,.10f),f);Auflegen(r,h,q*new Vector3(.86f,.42f,.20f),q*new Vector3(.40f,-.90f,0),f);Faust(r,h,.38f*f);continue;}
   // Oberarm pendelt aus der Schulter, Unterarm bleibt gut rechtwinklig. Panik macht den Schwung ungleich.
   float lo=(r.stelle[u]-s).magnitude,lu=(r.stelle[ha]-r.stelle[u]).magnitude;float th=(-10+(43+7*Rausch(1.1f,70+h))*vorn)*Deg2Rad,un=th+(88+16*vorn)*Deg2Rad;
   var e=s+new Vector3(z*.30f,-Cos(th),Sin(th)).normalized*lo;var d=e+new Vector3(-z*(.10f+.24f*Max(0,vorn)),-Cos(un),Sin(un)).normalized*lu;
   Handziel(r,h,d,e,f);Handlage(r,h,8,4,f);Faust(r,h,.45f*f);
  }
 }
 // Stab in der rechten Hand. Zuerst der Ort der Hand, dann dreht das Handgelenk, bis der Schaft richtig steht.
 void Stabarm(Skelett r,float w){
  if(!stab.HasValue||w<.004f)return;float nass=Weich((tiefe-.18f)/.35f),ph=Schrittlage(r)*(1-Weich(stand)),lauf=Max(fliehen,1-Weich(stand))*(1-nass),k=Clamp01(schreck)*(1-fliehen);
  var s=r.stelle[oaR];Vector3 ruhe=s+new Vector3(.085f,-.40f,.225f),rennt=s+new Vector3(.085f,-.505f,.015f-.10f*ph),wasserOrt=s+new Vector3(.10f,-.20f+.02f*ph,.33f-.05f*ph),bang=s+new Vector3(-.03f,-.26f,.27f);
  var ort=Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(ruhe,bang,k),rennt,lauf),wasserOrt,nass);
  Handziel(r,1,ort,Vector3.Lerp(s+new Vector3(.17f,-.30f,-.13f),s+new Vector3(.12f,-.27f,-.20f),lauf),w);
  var schaft=Vector3.Slerp(Vector3.Slerp(new Vector3(.05f-.22f*k,1,.07f),new Vector3(.10f,.42f+.05f*ph,.90f),lauf),new Vector3(.07f,1,.20f+.07f*ph),nass).normalized;
  var ist=r.drehung[haR]*stab.Value*Vector3.up;r.DreheUm(haR,Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(ist,schaft),w));
  Griffhand(r,w);
 }
 int[] griffNr;Quaternion[] griffQ;
 // Finger und Daumen so, wie sie in der aufgenommenen Stabhaltung am Schaft liegen.
 void Griffhand(Skelett r,float w){
  if(griffNr==null){
   var l=new System.Collections.Generic.List<int>();var c=r.Clip(Fahrt.Stellungen[0]);var d=r.mass.daten;foreach(var f in new[]{"thumb","index","middle","ring","pinky"})for(int k=1;k<4;k++)if(r.mass.nr.TryGetValue(f+"_0"+k+"_r",out int n))l.Add(n);
   int a=c.offset+c.length*RoundToInt(Clamp01(.234f/c.duration)*(c.count-1));var hq=Daten.Q(d,a+haR*7+3);griffNr=l.ToArray();griffQ=new Quaternion[l.Count];for(int i=0;i<l.Count;i++)griffQ[i]=Quaternion.Inverse(hq)*Daten.Q(d,a+griffNr[i]*7+3);
  }
  for(int i=0;i<griffNr.Length;i++){int n=griffNr[i];var ziel=r.drehung[haR]*griffQ[i];r.DreheUm(n,Quaternion.Slerp(Quaternion.identity,ziel*Quaternion.Inverse(r.drehung[n]),w));}
 }
 // Schließt die vier Finger zur lockeren Faust.
 // Richtet die Hand aus: lang = Handgelenk zum Mittelfinger, innen = wohin die Handfläche zeigt.
 void Auflegen(Skelett r,int hand,Vector3 lang,Vector3 innen,float w){
  int h=hand==0?haL:haR;var l=r.stelle[fing[hand*12+3]]-r.stelle[h];var quer=r.stelle[fing[hand*12]]-r.stelle[fing[hand*12+9]];var i=Vector3.Cross(l,quer)*(hand==0?-1:1);
  r.DreheUm(h,Quaternion.Slerp(Quaternion.identity,Quaternion.LookRotation(lang,innen)*Quaternion.Inverse(Quaternion.LookRotation(l,i)),w));
 }
 void Faust(Skelett r,int hand,float w){
  if(w<.01f||Stufe>0)return;int h=hand==0?haL:haR,m=fing[hand*12+3];var lang=(r.stelle[m]-r.stelle[h]).normalized;var quer=r.stelle[fing[hand*12]]-r.stelle[fing[hand*12+9]];
  var innen=Vector3.Cross(lang,quer).normalized*(hand==0?-1:1);var achse=Vector3.Cross(lang,innen).normalized;for(int i=0;i<12;i++)r.DreheUm(fing[hand*12+i],Quaternion.AngleAxis((i%3==0?42:i%3==1?62:38)*w,achse));
 }
}
}
