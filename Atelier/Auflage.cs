using System;
using UnityEngine;
using System.IO;
using System.Linq;
using static UnityEngine.Mathf;
using static Aschflut.Druck;
namespace Aschflut {
public sealed partial class Skelett {
 public float Uebergang=>nachlauf<=0?1:SmoothStep(0,1,blend/nachlauf);
 int[][] kinder;
 public void DreheUm(int j,Quaternion differenz){
   if(kinder==null){
     kinder=new int[mass.names.Length][];
     for(int k=0;k<kinder.Length;k++){
       kinder[k]=mass.folge.Where(i=>{int l=i;while(l>=0&&l!=k)l=mass.parent[l];return l==k;}).ToArray();
     }
   }
   Vector3 p=stelle[j];
   foreach(int i in kinder[j]){
     stelle[i]=p+differenz*(stelle[i]-p);
     drehung[i]=differenz*drehung[i];
   }
 }
 // Unit orientations in actor space, no bone translation, no stretch.
 public float Kette(int a,int b,int c,Vector3 ziel,Vector3 pol,float gewicht){
   if(gewicht<=0)return Vector3.Distance(stelle[c],ziel);
   var p=stelle[a];
   Vector3 diff=Vector3.Lerp(stelle[c],ziel,gewicht)-p;
   float x=(stelle[b]-p).magnitude,y=(stelle[c]-stelle[b]).magnitude;
   float d=Clamp(diff.magnitude,Abs(x-y)+.0001f,x+y-.00002f);
   var n=diff.sqrMagnitude>1e-8f?diff.normalized:(stelle[c]-p).normalized;
   var e=Vector3.ProjectOnPlane(pol-p,n);
   if(e.sqrMagnitude<.000001f)e=Vector3.ProjectOnPlane(stelle[b]-p,n);
   if(e.sqrMagnitude<.000001f)e=Vector3.Cross(n,Abs(n.y)<.8f?Vector3.up:Vector3.forward);
   float t=(x*x+d*d-y*y)/(2*d);
   var mid=n*t+e.normalized*Sqrt(Max(0,x*x-t*t));
   DreheUm(a,Quaternion.FromToRotation(stelle[b]-p,mid));
   DreheUm(b,Quaternion.FromToRotation(stelle[c]-stelle[b],p+n*d-stelle[b]));
   return Vector3.Distance(ziel,stelle[c]);
 }
}
[Serializable]public sealed class Auflage {
 [Serializable]public sealed class Feld {
   public string side;
   public float[] offset,rotate,axes,flex,contact,normal,wrist,centroid,hip,angle,gaps;
 }
 public Feld[] pads;
 [NonSerialized]public bool aktiv=true;
 public readonly float[] kraft={.23f,.23f};
 readonly float[] druck=new float[2];
 readonly Vector4[] pun=new Vector4[12];
 readonly Vector4[] achse=new Vector4[2];
 readonly int[,] finger=new int[2,10];
 readonly int[] hand=new int[2],oben=new int[2],mitte=new int[2],bein=new int[2];
 public readonly float[] fehler=new float[2];
 float gewechselt=-1;
 public static Auflage Lade(Spielerin h){
   var s=JsonUtility.FromJson<Auflage>(File.ReadAllText(Mass.Pfad("Auflage"+h.id+".json")));
   var m=h.rig.mass.nr;
   string[] ids={"thumb","index","middle","ring","pinky"};
   for(int i=0;i<2;i++){
    string seite=i==0?"_r":"_l";
    s.hand[i]=m["hand"+seite];s.oben[i]=m["upperarm"+seite];s.mitte[i]=m["lowerarm"+seite];s.bein[i]=m["thigh"+seite];
    for(int f=0;f<10;f++)s.finger[i,f]=m[ids[f/2]+"_0"+(1+f%2)+seite];
   }
   return s;
 }
 // Mirrors the vertex displacement in Figur.shader in the same world frame
 // for the offline acceptance test and the cloth anchors.
 public Vector3 Kontaktort(Vector3 p){
   if(druck[0]+druck[1]<.0001f)return p;
   Vector3 weg=default;
   for(int j=0;j<12;j++){
     Vector3 d=p-(Vector3)pun[j];float r=d.sqrMagnitude;
     if(r>.0064f||pun[j].w<.000001f)continue;
     Vector3 n=achse[j/6];
     float inv=j%6==0?45:78;
     weg+=Exp(-r*inv*inv)*pun[j].w*(.54f*inv*(d-n*Vector3.Dot(d,n))-n);
   }
   return p+weg;
 }
 public void Gleiten(ref Vector3 q){
   if(druck[0]+druck[1]<=.001f)return;
   for(int j=0;j<12;j++){
     if(pun[j].w<=0)continue;
     Vector3 diff=q-(Vector3)pun[j];
     float l=diff.sqrMagnitude;
     if(l>.0025f)continue;
     Vector3 n=achse[j/6];float tief=Vector3.Dot(diff,n);
     if(tief<-.009f||tief>.009f)continue;
     float f=Exp(-l*(j%6==0?1420:2930));
     q-=f*(tief+.78f*pun[j].w)*.328f*n;
   }
 }
 float setzen=1;
 public void Tick(Spielerin h,float dt){
   Skelett r=h.rig;
   setzen=MoveTowards(setzen,aktiv?1:0,dt*2.84f);
   float mix=r.name=="atelier"?r.Uebergang*SmoothStep(0,1,setzen):0;
   mix*=1-(h.pflege?.sitz.griff??0);
   mix*=1-(h.schaden?.Reaktion??0);
   float wechseln=h.lagen[4]||h.lagen[1]?0:1;
   gewechselt=gewechselt<0?wechseln:MoveTowards(gewechselt,wechseln,dt*4);
   for(int i=0;i<2;i++){
     var a=pads[i];var b=pads[i+2];
     float last=kraft[i]*InverseLerp(.82f,1,mix);
     druck[i]=Lerp(druck[i],last,1-Exp(-dt*(last>druck[i]?26:12)));
     var rel=r.drehung[bein[i]]*Quaternion.Inverse(Daten.Q(a.hip,0));
     var p=r.stelle[bein[i]]-rel*Daten.V(a.centroid);
     var n=rel*Daten.V(a.normal);
     var welt=h.ort.rotation*n;
     achse[i]=new Vector4(welt.x,welt.y,welt.z,0);
     Vector3 zwischen(float[] x,float[] y,int k=0)=>Vector3.Lerp(Daten.V(x,k),Daten.V(y,k),gewechselt);
     var delta=zwischen(a.offset,b.offset);
     var q=Quaternion.Slerp(Daten.Q(a.rotate,0),Daten.Q(b.rotate,0),gewechselt);
     var punkt=p+rel*(Daten.V(a.wrist)+delta)-n*(.00036f+druck[i]*.0043f);
     fehler[i]=0;
     if(mix>.00001f){
       int j=hand[i];
       var pose=r.drehung[j];
       var target=Quaternion.Slerp(pose,rel*q*Daten.Q(a.angle,0),mix);
       fehler[i]=r.Kette(oben[i],mitte[i],j,punkt,r.stelle[mitte[i]],mix);
       r.DreheUm(j,target*Quaternion.Inverse(r.drehung[j]));
       for(int k=0;k<10;k++){
         var axis=rel*q*Daten.V(a.axes,3*(k/2));
         float winkel=Lerp(a.flex[k],b.flex[k],gewechselt);
         r.DreheUm(finger[i,k],Quaternion.AngleAxis(mix*Rad2Deg*winkel,axis));
       }
     }
     for(int k=0;k<6;k++){
       int j=i*6+k;
       if(mix>.82f){
         var pos=h.ort.TransformPoint(p+rel*zwischen(a.contact,b.contact,k*3)+Vector3.up*r.hoehe);
         float frei=Lerp(a.gaps[k],b.gaps[k],gewechselt)*.001f;
         float dr=Max(0,.00022f+.0043f*druck[i]-frei-fehler[i]);
         pun[j]=new Vector4(pos.x,pos.y,pos.z,dr*InverseLerp(.82f,1,mix));
       }else pun[j].w*=Exp(-dt*23);
     }
   }
   h.muskeln.lastRechts=druck[0];h.muskeln.lastLinks=druck[1];
   foreach(var m in h.stoff.Values){
     m.SetVectorArray("_Kontakt",pun);m.SetVectorArray("_KontaktN",achse);
     m.SetFloat("_Greift",druck[0]+druck[1]>.0001f?1:0);
   }
 }
}
public partial class Ablauf {
 partial void Handversuch(float x,float y,float a){
   var s=held.auflage;float b=(a-8)*.5f;
   if(u.Knopf("Auflegen",x,y-8,b,38,s.aktiv&&folge=="atelier")){
     s.aktiv=true;SpielerPose("atelier");Ausschnitt(3);
   }
   if(u.Knopf("Freigeben",x+b+8,y-8,b,38,!s.aktiv))s.aktiv=false;
   for(int i=0;i<2;i++){
     string seite=i==0?"Rechts":"Links";
     s.kraft[i]=.01f*u.Regler("Druck"+i,"Druck · "+seite,x,y+66+i*59,a,s.kraft[i]*100,0,100," %",0);
     if(u.Knopf(seite+" ansehen",x+i*(b+8),y+232,b,39,ansicht==i+6,true,1,13))Ausschnitt(i+6);
   }
   if(u.Knopf("Druckstellen anzeigen",x,y+166,a,41,held.stoffTest==7))held.stoffTest=held.stoffTest==7?0:7;
   u.Wort("Haltung",x,y+308,15);u.Wort(folge=="atelier"?(s.aktiv?"Aufgelegt":"Frei"):"In Bewegung",x+a,y+308,15,Gold,1,2);
   u.Wort("Die Regler wirken in der Haltung „Entspannt“.",x,y+351,13,Grau,0,0,0,1,a);
 }
}
}
