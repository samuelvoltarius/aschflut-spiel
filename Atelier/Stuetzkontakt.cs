using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;
namespace Aschflut {
// A three point landing uses the metacarpals and five pads as well as
// the hind knee. The wrist goal is limited by the actual two-bone reach.
public sealed partial class Auftritt {
 [Serializable]sealed class Handplan {public int[] knochen;public float[] rot;public float hoehe;}
 Handplan hand;
 Quaternion[] winkelHand;
 byte[] haut,bein;
 public float griffHoehe=1,knieHoehe=1;
 public float[] kuppen=new float[6];
 int schulter,ellen,wr;
 void Handprofil(){
    hand=JsonUtility.FromJson<Handplan>(File.ReadAllText(Mass.Pfad("Landung"+h.id+".json")));
    schulter=r.mass.nr["upperarm_r"];ellen=r.mass.nr["lowerarm_r"];wr=r.mass.nr["hand_r"];
    if(hand.knochen[0]!=wr||hand.rot.Length!=4*hand.knochen.Length)throw new InvalidDataException("Stützhand");
    winkelHand=new Quaternion[hand.knochen.Length];
    byte[] Regionen(SkinnedMeshRenderer netz){
       var weights=netz.sharedMesh.boneWeights;var bones=netz.bones;
       var keys=Array.ConvertAll(bones,k=>{
         var n=k.name;
         if(!n.EndsWith("_r"))return (byte)0;
         if(n.StartsWith("thigh")||n.StartsWith("calf"))return (byte)1;
         if(n.StartsWith("hand")||n.StartsWith("meta"))return (byte)2;
         return (byte)(n.StartsWith("thumb")?3:n.StartsWith("index")?4:n.StartsWith("middle")?5:n.StartsWith("ring")?6:n.StartsWith("pinky")?7:0);
       });
       return Array.ConvertAll(weights,w=>keys[w.boneIndex0]);
    }
    haut=Regionen(r.haut);bein=Regionen(r.beine);
 }
 void Tiefen(SkinnedMeshRenderer t,byte[] id){
    t.BakeMesh(last,true);last.GetVertices(punkte);
    var m=h.ort.worldToLocalMatrix*t.transform.localToWorldMatrix;
    for(int j=0;j<punkte.Count;j++){
       int i=id[j];if(i==0)continue;
       Vector3 p=punkte[j];
       float gap=m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13-Grund;
       if(i==1)knieHoehe=Min(knieHoehe,gap);
       else{kuppen[i-2]=Min(kuppen[i-2],gap);griffHoehe=Min(griffHoehe,gap);}
    }
 }
 void Beugen(float dy){
    var f=beine[1];
    var a=r.stelle[f.a];var b=r.stelle[f.b];var c=r.stelle[f.c];
    Vector3 Laenge(Vector3 x,float y)=>Vector3.up*y+Vector3.ProjectOnPlane(x,Vector3.up).normalized*Sqrt(Max(0,x.sqrMagnitude-y*y));
    var pol=a+Laenge(b-a,b.y-a.y+dy);
    var ziel=pol+Laenge(c-b,c.y-pol.y);
    r.Kette(f.a,f.b,f.c,ziel,pol,1);
    r.DreheUm(f.c,f.rot*Quaternion.Inverse(r.drehung[f.c]));
 }
 void Aufstuetzen(){
    griffHoehe=knieHoehe=1;
    float t=r.Ablaufzeit;
    float halt=S(1.605f,1.763f,t)*(1-S(2.056f,2.25f,t));
    if(r.name!="sprung"||halt<=0||!h.lastpfad.aktiv)return;
    if(hand==null)Handprofil();
    var punkteHand=hand.knochen;
    var ziel=new Vector3(.255f,Grund+hand.hoehe-r.hoehe,.365f);
    var pos=r.stelle;
    var arm=pos[schulter];var winkelArm=pos[ellen]+new Vector3(.059f,.012f,-.027f)*halt;
    var laenge=Vector3.Distance(arm,pos[ellen])+Vector3.Distance(pos[ellen],pos[wr])-.0017f;
    var radius=Vector3.ProjectOnPlane(ziel-arm,Vector3.up).sqrMagnitude;
    ziel.y=Max(ziel.y,arm.y-Sqrt(Max(0,laenge*laenge-radius)));
    // Keep an absolute hand frame during contact. A parent transform must
    // not apply the interpolation a second time to its children.
    for(int i=0;i<punkteHand.Length;i++){
       var j=punkteHand[i];
       winkelHand[i]=Quaternion.Slerp(r.drehung[j],Daten.Q(hand.rot,4*i),halt);
    }
    r.Kette(schulter,ellen,wr,ziel,winkelArm,halt);
    for(int i=0;i<punkteHand.Length;i++){
       int k=punkteHand[i];r.DreheUm(k,winkelHand[i]*Quaternion.Inverse(r.drehung[k]));
    }
    if(t<1.677f||t>2.161f)return;
    Array.Fill(kuppen,1f);
    r.Anwenden();
    Tiefen(r.haut,haut);Tiefen(r.beine,bein);
    if(knieHoehe<.00006f){
        Beugen(.00008f-knieHoehe);
        knieHoehe=.00008f;
    }
    if(griffHoehe<.000192f){
       float delta=.000215f-griffHoehe;
       r.Kette(schulter,ellen,wr,pos[wr]+Vector3.up*delta,pos[ellen],1);
       r.DreheUm(wr,winkelHand[0]*Quaternion.Inverse(r.drehung[wr]));
       griffHoehe+=delta;
       for(int i=0;i<6;i++)kuppen[i]+=delta;
    }
 }
}
}
