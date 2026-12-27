using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
 // Authoring data shares the FBX correspondence table. The original bind
 // coordinates, texture coordinates and bone order are never overwritten.
 internal static class Kopfform {
    static readonly float[][] kopf=new float[3][];
    public static float[] Datenfeld(int id)=>kopf[id]??=Mass.Roh("Wangen"+id);
    public static void Faserwurzeln(Vector3[] roh,int id,int anfang,int n,int k){
       var feld=Datenfeld(id);
       int basis=feld.Length-anfang*3;
       if(basis<0||anfang<n)throw new System.IO.InvalidDataException("Wurzeln und Kopf passen nicht zusammen");
       for(int a=0;a<n;a++){
         var d=Daten.V(feld,basis+3*a);
         int index=a*(k+21)+1;
         for(int j=0;j<k;j++)roh[index+j]+=d;
       }
    }
 }
 public sealed partial class Skelett {
    // Match cheek, lip and eyelid actions without copying a full squint
    // onto an already raised cheek. The recorded jaw still drives speech.
    void Heiter(float gewicht){
       float n=t, u=gewicht;
       float w=(formen[1]+formen[12])*.5f;
       float z=(formen[2]+formen[11])*.5f;
       float b=SmoothStep(0,1,InverseLerp(.08f,.51f,w));
       float k=Sin(n*7.7f-.42f);
       void Stell(int j,float v){formen[j]=Lerp(formen[j],Clamp01(v),u);}
       float mund=.743f*w+.015f*b;
       Stell(1,mund+b*(.024f+.014f*k));Stell(12,mund-b*(.021f+.009f*k));
       // Cheeks and lower lids trail the mouth corners; a pure function of
       // clip time, so pause, seek and reload give the same pose.
       float nach=SmoothStep(0,1,InverseLerp(.12f,.52f,n));
       formen[2]=Lerp(formen[2],Clamp01(.336f*z+.184f*w),u*nach);formen[11]=Lerp(formen[11],Clamp01(.325f*z+.162f*w),u*nach);
       Stell(9,formen[9]*.53f);Stell(14,formen[14]*.461f);
       Stell(17,formen[17]*.38f);
       Stell(5,.084f+Max(0,formen[5])*.841f+.103f*b);
       Stell(4,.052f+.052f*Sin(2.7f*n+.82f)+.067f*b);
       // The upper eyelid follows the iris, except during an actual blink.
       float interesse=verfolgen?1-SmoothStep(0,1,InverseLerp(.81f,1.36f,Abs(schau))):0;
       float blick=interesse*Clamp(neigung,-.32f,.664f)*Rad2Deg;
       float oeffnen=Max(blick,0)*.0032f;
       float warm=(.056f*b+.027f*z)*nach-oeffnen;
       Stell(0,formen[0]+warm*(1-formen[0]));Stell(6,formen[6]+.917f*warm*(1-formen[6]));
       formen[18]=formen[0]*formen[2];formen[19]=formen[6]*formen[11];
       // The original downward follow-through followed a torso nod
       // a second time. Return the gaze to the listener as the breath fades.
       float drehen=interesse*Clamp(schau,-.51f,.51f)*Rad2Deg;
       float auf=4.2f+5.4f*b-1.43f*Sin(5.5f*n)+blick*.483f;
       var q=Quaternion.Euler(-auf,-drehen*.54f+1.81f*Sin(2.54f*n),2.42f*Sin(n*2.35f+.143f));
       DreheUm(mass.nr["neck_01"],Quaternion.SlerpUnclamped(Quaternion.identity,q,u*.316f));
       DreheUm(kopf,Quaternion.SlerpUnclamped(Quaternion.identity,q,u*.684f));
       float ruhe=1-Max(formen[0],formen[6]);
       float gx=drehen*.000064f+.00014f*Sin(3.43f*n);
       float gy=blick*.000035f-.00034f*b+.00013f*Cos(3.71f*n);
       werte[3]=Clamp(Lerp(werte[3],gx,u*interesse*.83f),-.0046f,.0046f);
       werte[4]=Clamp(Lerp(werte[4],gy,u*interesse*(.74f+.22f*ruhe)),-.0021f,.00171f);
    }
 }
}
