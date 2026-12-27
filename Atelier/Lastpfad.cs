using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Segment data and inertial forces are kept in physical metres. A close-up,
// a portrait and a small figure in the game use the same underlying masses.
public sealed class Lastpfad {
 [Serializable]public sealed class Gruppe {public float kg;public Segment[] teile;}
 [Serializable]public sealed class Segment {
   public string name;
   public int id;
   public float kg;
   public float[] versatz,traegheit;
   [NonSerialized]public Vector3 punkt,vorher,v,a,zug,ort,anteil,omega;
   [NonSerialized]public Quaternion vorherQ;
   [NonSerialized]public float last;
   [NonSerialized]public int weich;
 }
 readonly Spielerin h;
 readonly Skelett r;
 public readonly Gruppe plan;
 readonly Segment[] teile;
 public readonly float[,] moment=new float[2,6];
 readonly int[] ast=new int[12];
 readonly List<int>[] unten=new List<int>[12];
 readonly int[] sitz=new int[15];
 public const float G=9.81f,Ab=.649f,V0=4.786f;
 const float Ursprung=4.106f;
 public static readonly float Flug=(V0+Sqrt(V0*V0+2*G*.309f))/G,An=Ab+Flug;
 public static readonly float Altflug=(Ursprung+Sqrt(Ursprung*Ursprung+2*G*.309f))/G,Kontakt=Ab+Altflug,Zugabe=Flug-Altflug;
 // The takeoff and landing clips keep their original pace. Slow down the
 // airborne phase around the apex, matching speed at both contacts.
 public static float Quellzeit(float t){
    if(t<=Ab)return t;
    if(t<An)return t-Zugabe*SmoothStep(0,1,(t-Ab)/Flug);
    float u=t-An;
    // At ground contact the authored crouch was slower than the end of
    // the flight. Carry the downward speed into the actual knee bend.
    float rest=Max(0,1-u/.237f);
    return Kontakt+u*(1+1.415f*rest*rest);
 }
 public static float Echtzeit(float t){
    if(t<=Ab)return t;if(t>=Kontakt+.237f)return t+Zugabe;
    float l=Ab,b=An+.238f;
    for(int j=0;j<20;j++){
       float m=(l+b)*.5f;
       if(Quellzeit(m)<t)l=m;else b=m;
    }
    return (l+b)*.5f;
 }
 public Vector3 mitte,roh,versatz,tempo;
 public readonly float[] textil=new float[4];
 public float gesamt,zubehoer,kraft,links,rechts,knie,hand,stoss,verhaeltnis=1,hub;
 public bool aktiv=true,sprung,frei,bereit;
 public float druckL, druckR;
 static readonly string[] reihe={"upperarm","lowerarm","hand","thigh","calf","foot"};
 static readonly string[] weich={"bust_l","bust_r","seat_l","seat_r"};
 static readonly string[] lasten={"head","neck_01","spine_03","pelvis","upperarm_l","upperarm_r","lowerarm_l","lowerarm_r","hand_l","hand_r","foot_l","foot_r","calf_l","calf_r","spine_01"};
 public Lastpfad(Spielerin fig){
    h=fig;r=h.rig;
    plan=JsonUtility.FromJson<Gruppe>(File.ReadAllText(Mass.Pfad("Last"+h.id+".json")));
    teile=plan.teile;
    float sum=0;
    for(int j=0;j<teile.Length;j++){
       var p=teile[j];p.ort=Daten.V(p.versatz,0);p.weich=Array.IndexOf(weich,p.name);
       if(p.kg<=0||p.id<0||p.id>=r.stelle.Length||p.weich<0&&r.mass.names[p.id]!=p.name)throw new InvalidDataException("Schwerpunkt "+p.name);
       sum+=p.kg;
    }
    if(Abs(sum-plan.kg)>.0001f)throw new InvalidDataException("Teilmassen "+sum);
    for(int k=0;k<lasten.Length;k++)sitz[k]=Array.FindIndex(teile,x=>x.name==lasten[k]);
    for(int k=0;k<12;k++){
       int z=ast[k]=r.mass.nr[reihe[k%6]+(k<6?"_l":"_r")];
       var set=unten[k]=new List<int>();
       for(int j=0;j<teile.Length;j++)for(int i=teile[j].id;i>=0;i=r.mass.parent[i]){
          if(i==z){set.Add(j);break;}
       }
    }
 }
 void Massen(){
    foreach(var p in teile)p.last=p.kg;
    zubehoer=0;
    void Stelle(int k,float kg){teile[sitz[k]].last+=kg;zubehoer+=kg;}
    void Paar(int k,float kg){Stelle(k,kg);Stelle(k+1,kg);}
    var l=h.lagen;
    // Costume estimates are separate from the body table. Only the free
    // panels use the current mass integral of the individual cloth vertices.
    if(h.hueftketten!=null)Stelle(3,h.hueftketten.Masse);
    if(h.ohrringe)Stelle(0,.015f);
    if(h.brille)Stelle(h.fassung.anteil>.8f?8:0,.033f);
    if(h.amulet)Stelle(1,.049f);
    if(h.armreif)Paar(6,.058f);
    if(h.ring)Paar(8,.0075f);
    if(l[5])Paar(10,.247f);
    Array.Clear(textil,0,textil.Length);
    var w=h.wetter;var k=h.klima;
    void Last(int lage,int teil,float kg){
       textil[lage]+=kg;Stelle(teil,kg);
    }
    float Anteil(int i){
       float n=h.schaden!=null?h.schaden.teile[i].Grad:0;
       return 1-n*n;
    }
    // A garment's loss decreases the load. A dropped panel retains mass
    // in the cloth solver but can no longer pull on the wearer.
    if(l[4])for(int j=0;j<2;j++){
       float nass=k.teile[5*Klima.Breite+(j==0?1:10)].stoff.voll;
       Last(3,12+j,.028f*(1+.67f*nass)*w.Strick.dicke*Anteil(6+j));
    }
    if(l[0])Last(0,2,.119f*w.Kleid.dicke*(1+k.stoff*.52f)*.5f*(Anteil(0)+Anteil(1)));
    else Last(2,2,.039f*w.Futter.dicke*(1+k.futter*.52f)*.5f*(Anteil(2)+Anteil(3)));
    // Die Schärpe trägt nur, solange ihr vorderes Tuch noch befestigt ist.
    bool schaerpe=h.gewebe!=null&&h.gewebe.bahnen.Length>0&&!h.gewebe.bahnen[0].ab&&h.gewebe.bahnen[0].verbrannt<1;
    if(l[1]){
      if(schaerpe)Last(0,3,.135f*w.Kleid.dicke*(1+k.stoff*.75f)*Anteil(10));
    }else Last(2,3,.026f*w.Futter.dicke*(1+k.futter*.75f)*.5f*(Anteil(4)+Anteil(5)));
    if(h.gewebe!=null){
      foreach(var bahn in h.gewebe.bahnen){
        if(!bahn.aktiv||bahn.ab||bahn.verbrannt>=1)continue;
        Last(bahn.arm?1:0,bahn.arm?(bahn.vorzeichen<0?4:5):3,bahn.gewicht);
      }
    }
    gesamt=plan.kg+zubehoer;
 }
 // Sample the two boundaries of the actual rig once. Retain the position
 // of each mass instead of baking one centre for all footwear and equipment.
 readonly Vector3[][] anker=new Vector3[4][];
 public void Eichung(){
    var vorher=h.lagen[5];
    try{
       for(int j=0;j<4;j++){
          h.tritt.Loesen();
          h.lagen[5]=j>=2;
          r.Probe("sprung",j%2==0?Ab:An,1,false,0);
          h.Landung();h.tritt.Stand("sprung",1);
          var a=anker[j]=new Vector3[teile.Length];
          for(int k=0;k<a.Length;k++){
             var p=teile[k];a[k]=r.stelle[p.id]+r.drehung[p.id]*p.ort+Vector3.up*r.hoehe;
          }
       }
    }finally{h.tritt.Loesen();h.lagen[5]=vorher;}
 }
 Vector3 Fusspunkt(int phase){
    var a=anker[(h.lagen[5]?2:0)+phase];var c=Vector3.zero;
    for(int k=0;k<teile.Length;k++)c+=a[k]*teile[k].last;
    return c/gesamt;
 }
 public Vector3 Zentrum(){
    var c=Vector3.zero;
    foreach(var p in teile){
       p.punkt=r.stelle[p.id]+r.drehung[p.id]*p.ort+Vector3.up*r.hoehe;
       c+=p.punkt*p.last;
    }
    return c/gesamt;
 }
 static float Impuls(float x,float a,float b){
    if(x<=a||x>=b)return 0;
    var u=(x-a)/(b-a);return 6*u*(1-u)/(b-a);
 }
 static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 public float anfang,ende;
 public float Scheitelzeit=>Ab+Flug*.5f+(Fusspunkt(1).y-Fusspunkt(0).y)/(G*Flug);
 public Vector3 Bahn(float zeit){
    float u=Clamp01((zeit-Ab)/Flug);
    var a=Fusspunkt(0);var b=Fusspunkt(1);
    var c=Vector3.Lerp(a,b,u);
    c.y+=.5f*G*Flug*Flug*u*(1-u);
    return c;
 }
 // Takeoff is a contact constraint. Set the required mass height first,
 // then close the legs over the existing ankle targets. The time integral
 // of the push impulse is the vertical velocity at lift-off.
 const float Antrieb=.137f;
 void Anlauf(){
    if(!aktiv||!sprung||r.t<=.154f||r.t>=Ab||!h.tritt.messen)return;
    var start=Fusspunkt(0);
    float tempo=(Fusspunkt(1).y-start.y)/Flug+G*Flug*.5f;
    float t=r.t;
    float u=Clamp01((t-(Ab-Antrieb))/Antrieb);
    float ziel=start.y-tempo*Antrieb*(.5f-u*u*u*(1-.5f*u));
    float ein=S(.154f,Ab-Antrieb,t);
    float mitte0=Zentrum().y;
    ziel=Lerp(mitte0,ziel,ein*r.Uebergang);
    float hinten=-.043f*ein*(1-S(.485f,Ab,t));
    h.tritt.Vorspannung(this,ziel,hinten);
 }
 void Ausgleich(){
    versatz=Vector3.zero;
    if(aktiv&&frei){
       var ziel=Bahn(r.t);
       versatz=ziel-roh;
       r.hoehe+=versatz.y;
       var lage=new Vector3(versatz.x,0,versatz.z);
       for(int i=0;i<r.stelle.Length;i++)r.stelle[i]+=lage;
       foreach(var p in teile)p.punkt+=versatz;
    }
    mitte=roh+versatz;
 }
 float skala;
 Vector3 vorher;
 public void Schritt(float dt){
    float alt=gesamt;Massen();
    sprung=r.name=="sprung";frei=sprung&&r.t>Ab&&r.t<An;
    Anlauf();roh=Zentrum();Ausgleich();
    var ort=h.ort;
    float l=Max(.001f,ort.lossyScale.y);
    bool init=!bereit||dt>.105f||Abs(skala-l)>l*.018f;
    if(!init&&dt<=.000001f){
       if(Abs(gesamt-alt)<.00001f)return;
       init=true;
    }
    float f=1-Exp(-Max(0,dt)*27),d=1-Exp(-Max(0,dt)*17);
    float live=0;
    var q=ort.rotation;var iq=Quaternion.Inverse(q);
    foreach(var p in teile){
       var a=ort.TransformPoint(p.punkt);
       var b=q*r.drehung[p.id];
       bool skip=init||(a-p.vorher).sqrMagnitude>Pow((.062f+dt*11)*l,2);
       if(skip){
          p.v=p.a=p.omega=p.anteil=Vector3.zero;
       }else{
          var v=(a-p.vorher)/(dt*l);
          var acc=Vector3.ClampMagnitude((v-p.v)*(f/dt),49);
          p.a=Vector3.Lerp(p.a,acc,d);p.v=Vector3.Lerp(p.v,v,f);
          var rot=b*Quaternion.Inverse(p.vorherQ);
          rot.ToAngleAxis(out var winkel,out var achse);
          if(winkel>180)winkel-=360;
          var w=Vector3.ClampMagnitude(achse*(winkel*Deg2Rad/dt),31);
          var spin=Vector3.ClampMagnitude((w-p.omega)*(f/dt),190);
          p.omega=Vector3.Lerp(p.omega,w,f);
          var il=Quaternion.Inverse(b);
          var j=Daten.V(p.traegheit,0);
          var torque=Vector3.Scale(j,il*spin)+Vector3.Cross(il*p.omega,Vector3.Scale(j,il*p.omega));
          p.anteil=Vector3.Lerp(p.anteil,b*torque,d);
       }
       p.vorher=a;p.vorherQ=b;
       p.zug=(p.a+Vector3.up*G)*p.last;
       live+=p.zug.y;
    }
    skala=l;bereit=true;
    tempo=init?Vector3.zero:(mitte-vorher)/dt;vorher=mitte;
    verhaeltnis=Clamp(live/(gesamt*G),0,3.8f);
    var aL=r.Lokal("foot_l");var aR=r.Lokal("foot_r");
    var footL=aL+r.drehung[ast[5]]*new Vector3(0,-.1f,.082f);
    var footR=aR+r.drehung[ast[11]]*new Vector3(0,-.1f,.136f);
    var knee=r.Lokal("calf_r");var palm=r.Lokal("middle_01_r");
    float l0=Clamp(InverseLerp(aR.x,aL.x,mitte.x),.08f,.92f);
    if(Abs(aL.x-aR.x)<.016f)l0=.5f;
    l0=Lerp(l0,aL.y<aR.y?1:0,S(.012f,.064f,Abs(aL.y-aR.y)));
    float rear=0,hands=0;hub=0;stoss=0;
    if(sprung){
       float t=r.t,u=t-An;
       anfang=(Fusspunkt(1).y-Fusspunkt(0).y)/Flug+G*Flug*.5f;
       ende=G*Flug-anfang;
       float dip=.951f*(Impuls(t,.145f,.331f)-Impuls(t,.331f,Ab-Antrieb));
       float drive=anfang*Impuls(t,Ab-Antrieb,Ab);
       // The first lobe is truncated at contact. Renormalise its remaining
       // integral so the impulse removes the incoming vertical momentum.
       const float cut=.026f/.139f, rest=1-cut*cut*(3-2*cut);
       float brake=ende*(.55f/rest*Impuls(u,-.026f,.113f)+.45f*Impuls(u,0,.198f));
       if(u<0)brake=0;
       float stand=.784f*(Impuls(u,.499f,.851f)-Impuls(u,.883f,1.219f));
       verhaeltnis=frei?0:Max(0,1+(drive+brake+stand-dip)/G);
       stoss=Clamp01((verhaeltnis-1)*.321f);
       hub=frei?anfang-G*(t-Ab):0;
       float quer=Clamp01((-mitte.x+.161f)/.439f),vor=Clamp01((mitte.z+.525f)/.998f);
       float anteil=S(-.152f,.061f,u)*(1-S(.962f,1.26f,u));
       l0=Lerp(Clamp(.489f-1.86f*mitte.x,.13f,.87f),Clamp(.283f*quer+.717f*vor,.237f,.878f),anteil);
       float gateHand=1-S(.0005f,.0015f,h.tritt.griffHoehe);
       float gateKnie=1-S(.0004f,.0015f,h.tritt.knieHoehe);
       u=r.Ablaufzeit-Kontakt;
       hands=S(.187f,.242f,u)*(1-S(.446f,.516f,u))*Clamp(.075f+.19f*(vor-quer),.04f,.168f)*gateHand;
       float lkontakt=1-S(.00019f,.00145f,h.tritt.Spielraum(0));
       float rkontakt=1-S(.00019f,.00145f,h.tritt.Spielraum(1));
       float lShare=l0*lkontakt,rShare=(1-l0)*rkontakt;
       if(lShare+rShare>.00001f)l0=lShare/(lShare+rShare);
       else if(!frei)l0=h.tritt.Spielraum(0)<h.tritt.Spielraum(1)?1:0;
       rear=S(.191f,.244f,u)*(1-S(.434f,.538f,u))*.892f*(1-l0)*(1-hands)*gateKnie;
    }
    kraft=gesamt*G*verhaeltnis;
    links=kraft*l0*(1-hands);hand=kraft*hands;knie=kraft*rear;
    rechts=Max(0,kraft-links-hand-knie);
    druckL=links/(gesamt*G);druckR=rechts/(gesamt*G);
    for(int k=0;k<12;k++){
       Vector3 pivot=r.stelle[ast[k]]+Vector3.up*r.hoehe;
       int s=k/6;int j=k%6;
       Vector3 tau=Vector3.zero;
       foreach(var id in unten[k]){
           var p=teile[id];
           tau+=Vector3.Cross(p.punkt-pivot,iq*p.zug)+iq*p.anteil;
       }
       float lager=0;
       float Hebel(Vector3 a,float last)=>last*Sqrt((a.x-pivot.x)*(a.x-pivot.x)+(a.z-pivot.z)*(a.z-pivot.z));
       if(j>=3)lager=Hebel(s==0?footL:footR,s==0?links:rechts)+(s==1&&j==3?Hebel(knee,knie):0);
       else if(s==1&&hand>0)lager=Hebel(palm,hand);
       moment[s,j]=Sqrt(tau.sqrMagnitude+lager*lager);
    }
 }
}
}
