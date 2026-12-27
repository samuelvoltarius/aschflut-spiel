using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
// A separate support for the single rigid subassembly. Both rims, the
// bridge, the earpieces, optics and nose pads refer to this same transform.
public sealed class Fassung {
 readonly Skelett r;
 readonly int figur;
 readonly Transform halt;
 readonly int hand,index,daumen;
 readonly Vector3 rippe,obere,untere;
 readonly Quaternion griff;
 Vector3 oben,unten,vorherOben,vorherUnten;
 public float anteil,abstand,rest;
 public Vector3 punkt=>halt.position;
 public Quaternion richtung=>halt.rotation*Quaternion.Inverse(r.achsen[r.kopf]);
 public const float Ende=2.91f;
 public Fassung(Spielerin h){
   r=h.rig;figur=h.id;
   hand=r.mass.nr["hand_l"];index=r.mass.nr["index_03_l"];daumen=r.mass.nr["thumb_03_l"];
   var netz=(SkinnedMeshRenderer)h.typ["Brille"];
   var b=netz.bones;
   var k=r.gelenke[r.kopf];
   var id=Array.IndexOf(b,k);
   if(id<0)throw new InvalidOperationException("Bindung der Brillenfassung fehlt");
   halt=Daten.Gruppe("Steg").transform;halt.SetParent(k,false);
   b[id]=halt;netz.bones=b;
   // Contact pad offsets from the original fingertip rig, in metres.
   oben=h.id==0?new Vector3(.0029844f,-.0165149f,.0139206f):h.id==1?
    new Vector3(.0029812f,-.0165131f,.0139158f):new Vector3(.0029862f,-.0165257f,.0139419f);
   unten=h.id==0?new Vector3(.0047158f,-.0160985f,.0188063f):h.id==1?
    new Vector3(.004691f,-.0160956f,.0187994f):new Vector3(.0046289f,-.0161172f,.0188387f);
   var p=Daten.V(r.mass.rest,3*r.kopf);
   obere=(new Vector3(-.0487f,1.7239f,.1336f)-p)*r.KopfMass;
   untere=(new Vector3(-.0575f,1.696f,.1371f)-p)*r.KopfMass;
   rippe=(obere+untere)*.5f;
   // Determine orientation at the same closed grasp even if a long frame
   // skips the exact time of the handover, or a shot begins mid-gesture.
   var c=r.Clip("brille");
   int start=c.offset+RoundToInt(1.088f*(c.count-1)/c.duration)*c.length;
   Quaternion Drehe(int j){
    var q=Quaternion.identity;
    for(;j>=0;j=r.mass.parent[j])q=Daten.Q(r.mass.daten,start+j*7+3)*q;
    return q;
   }
   griff=Quaternion.Inverse(Drehe(hand))*Drehe(r.kopf);
 }
 public void Aufsetzen(){
   halt.localPosition=Vector3.zero;halt.localRotation=Quaternion.identity;
   anteil=abstand=rest=0;
 }
 public void Greifen(){
   if(r.name!="brille"||r.t<.832f)return;
   vorherOben=r.stelle[index]+r.drehung[index]*oben;
   vorherUnten=r.stelle[daumen]+r.drehung[daumen]*unten;
   var basis=r.drehung[hand]*griff;
   // At the grip markers the actual rim compressed the thumb and index
   // pads. Open both joints by a fraction of a degree around their own
   // centres. The thin wire can then rest on the pad, not inside it.
   var a=SmoothStep(0,1,InverseLerp(.832f,1.02f,r.t));
   void Biege(int j,Vector3 kontakt,Vector3 normal,float weg){
     int i=r.mass.parent[j];
     var p=r.stelle[j]+r.drehung[j]*kontakt-r.stelle[i];
     r.DreheUm(i,Quaternion.FromToRotation(p,p-basis*normal*(a*weg)));
   }
   Biege(index,oben,new Vector3(.064f,-.862f,.447f),figur==2?.000616f:.000666f);
   Biege(daumen,unten,new Vector3(.515f,.240f,-.722f),.001447f);
 }
 public void Aktualisiere(){
   if(r.name!="brille"||r.t<.832f){Aufsetzen();return;}
   var c=r.Clip("brille");
   anteil=SmoothStep(0,1,InverseLerp(1.064f,1.169f,r.t+c.duration/(c.count-1)));
   var p=vorherOben;
   var q=vorherUnten;
   var basis=r.drehung[hand]*griff;
   // Both pads determine the support line. Preserve wrist roll about it.
   var aus=Quaternion.FromToRotation(basis*(obere-untere),p-q)*basis;
   var ziel=(p+q)*.5f-aus*rippe;
   var orientierung=Quaternion.Slerp(r.drehung[r.kopf],aus,anteil);
   var sitz=Vector3.Lerp(r.stelle[r.kopf],ziel,anteil);
   rest=(sitz-r.stelle[r.kopf]).magnitude;
   abstand=Max((sitz+orientierung*obere-p).magnitude,(sitz+orientierung*untere-q).magnitude);
   if(anteil<=0){halt.localPosition=Vector3.zero;halt.localRotation=Quaternion.identity;}
   else halt.SetPositionAndRotation(r.pivot.TransformPoint(sitz+Vector3.up*r.hoehe),r.pivot.rotation*orientierung*r.achsen[r.kopf]);
 }
}

public sealed class Ohrpendel {
 readonly int j;
 Vector3 zuletzt,bewegung,arm,geschwindigkeit;
 bool initialisiert;
 public Ohrpendel(Skelett r,string name){j=r.mass.nr[name];}
 public void Bewege(Spielerin h,float dt){
   var r=h.rig;
   var ort=r.pivot.TransformPoint(r.stelle[j]+Vector3.up*r.hoehe);
   var q=r.pivot.rotation*r.drehung[r.kopf];
   var vor=q*Vector3.forward;
   // The centre of mass is near the stone, 24 mm below the post. Use
   // separate acceleration at each lobe, including the motion of the body.
   if(!initialisiert||dt>.15f||(ort-zuletzt).sqrMagnitude>.015f){
     zuletzt=ort;bewegung=geschwindigkeit=Vector3.zero;arm=Vector3.down;initialisiert=true;
   }
   if(dt>0&&dt<.151f){
     var v=(ort-zuletzt)/dt;
     var a=Vector3.ClampMagnitude((v-bewegung)/dt,33);
     bewegung=v;zuletzt=ort;
     int n=CeilToInt(dt*180);float t=dt/n;
     var kraft=Vector3.down*9.81f-a+Vector3.right*(.28f*h.wind*Sin(3.4f*h.zeit+j));
     for(int i=0;i<n;i++){
       var angular=(kraft-arm*Vector3.Dot(kraft,arm))/.024f;
       geschwindigkeit=(geschwindigkeit+angular*t)*Exp(-t*(5.8f+h.klima.haar*2));
       var probe=(arm+geschwindigkeit*t).normalized;
       var limit=Vector3.RotateTowards(Vector3.down,probe,.93f,0);
       if(Vector3.Dot(limit,probe)<.99999f)geschwindigkeit*=.44f;
       arm=limit.normalized;
       geschwindigkeit-=arm*Vector3.Dot(arm,geschwindigkeit);
     }
   }
   // The loop swivels. The stud still turns with the ear.
   var tangente=Vector3.ProjectOnPlane(vor,arm);
   if(tangente.sqrMagnitude>.00001f)r.drehung[j]=Quaternion.Inverse(r.pivot.rotation)*Quaternion.LookRotation(tangente,-arm);
 }
}
}
