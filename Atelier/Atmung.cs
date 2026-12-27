using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Skelett {
 void ArrayReset(){
  werte[0]=werte[1]=werte[2]=werte[5]=werte[6]=werte[7]=werte[8]=0;
  System.Array.Copy(mass.poses[0].weights,20,formen,20,44);
 }
 public int ausdruck;
 public float schau,neigung;
 public bool verfolgen=true;
 float drehen,heben,gazeX,gazeY;
 public void Atmen(float sek,float dt,float dauer){
   Wechsel("atelier",dauer);blend+=dt;t=sek;
   float f=nachlauf<=0?1:SmoothStep(0,1,blend/nachlauf);
   float ease(float x,float y,float a)=>SmoothStep(0,1,InverseLerp(x,y,a));
   float n=sek;
   Original(0);
   ArrayReset();
   GelenkKurven.Zerlege(mass,stelle,drehung);
   // The clips use different resting shoulders and hands. Keep the saved rest
   // stance and add respiratory motion in the space of the thorax.
   float u=1.493f*n+.157f*Sin(.577f*n);
   float brust=.87f*Sin(u)+.13f*Sin(u*2);
   float schulter=.7f*Sin(u-.35f)+.21f*Sin(.824f*n);
   float balance=Sin(.598f*n)*.69f+.31f*Sin(.973f*n);
   void Rotation(string k,float x,float y,float z){int i=mass.nr[k];drehung[i]*=Quaternion.Euler(x,y,z);}
   stelle[becken]+=new Vector3(balance*.0037f,brust*.00093f-.00127f*balance*balance,-.0021f*balance);
   Rotation("pelvis",balance*.26f,.49f*balance,-.26f*balance);
   Rotation("spine_01",-.44f*brust,.198f*balance,.42f*balance);
   Rotation("spine_02",-.28f*brust,.291f*schulter,.19f*balance);
   Rotation("spine_03",.199f*schulter,-.28f*balance,-.16f*balance);
   Rotation("clavicle_l",.23f*schulter,.39f*brust,-.28f*schulter);
   Rotation("clavicle_r",-.23f*schulter,-.41f*brust,.36f*schulter);
   float limit=verfolgen?1-ease(.84f,1.52f,Abs(schau)):0;
   float speed=dauer==0?1:1-Exp(-dt*4.86f);
   float q=Rad2Deg*Clamp(schau,-.51f,.51f)*limit,r=Rad2Deg*Clamp(neigung,-.38f,.38f)*limit;
   drehen=Lerp(drehen,-q*.653f,speed);
   heben=Lerp(heben,-r*.597f,speed);
   float turn=drehen+Sin(n*.701f)*2.12f+.569f*Sin(n*1.963f);
   float pitch=heben+.55f*brust+1.092f*Sin(n*1.16f);
   float roll=1.452f*Sin(n*.662f)+.538f*Sin(n*1.687f);
   Rotation("neck_01",.34f*pitch,.42f*turn,.31f*roll);
   Rotation("head",.66f*pitch,.58f*turn,.69f*roll);
   float blink(float moment,float len){
    float phase=Repeat(n,14.18f)-moment;
    return ease(0,.075f*len,phase)*(1-ease(.091f*len,.238f*len,phase));
   }
   float b=blink(2.736f,1)+blink(6.854f,.857f)+blink(7.167f,.762f)+blink(11.288f,1.23f);
   float ms=Repeat(n,9.382f);
   float aside=ease(2.766f,2.822f,ms)*(1-ease(3.683f,3.762f,ms))-.47f*ease(6.851f,6.926f,ms)*(1-ease(7.592f,7.672f,ms));
   float eyeSpeed=dauer==0?1:1-Exp(-dt*27);
   gazeX=Lerp(gazeX,Clamp((q+turn)*.000117f+.00112f*aside+.000082f*Sin(7.8f*n),-.0042f,.0042f),eyeSpeed);
   gazeY=Lerp(gazeY,Clamp((r+pitch)*.000124f-.000424f*Abs(aside)+.000058f*Sin(4.2f*n),-.003f,.003f),eyeSpeed);
   werte[3]=Clamp(werte[3]+gazeX,-.0052f,.0052f);werte[4]=Clamp(werte[4]+gazeY,-.0032f,.0032f);
   float good=ausdruck==1?.34f:ausdruck==2?-.054f:0;
   formen[0]=Lerp(Clamp01(formen[0]-gazeY*28+.027f*Sin(n*1.713f)),1,b);
   formen[6]=Lerp(Clamp01(formen[6]-gazeY*27+.026f*Sin(n*1.489f)),1,b);
   formen[1]=Clamp01(formen[1]+.05f*Sin(.815f*n)+good);
   formen[2]=Clamp01(formen[2]+.025f*Sin(.829f*n)+.693f*good);
   formen[3]=.451f+.409f*brust;
   formen[4]=Clamp01(.17f+.121f*Sin(.57f*n)+.064f*aside);
   formen[5]=.069f*Sin(n*1.419f);
   formen[7]=Clamp01(.01f+.039f*(.5f+.5f*brust)+.107f*good);
   formen[8]=ausdruck==2?.38f:0;
   formen[11]=formen[1]*.726f;formen[12]=formen[1]*(.864f+.126f*Sin(.94f*n+.68f));
   formen[18]=formen[0]*formen[2];formen[19]=formen[6]*formen[11];
   if(f<1){
    for(int q1=0;q1<stelle.Length;q1++){
      stelle[q1]=Vector3.LerpUnclamped(vorher[q1],stelle[q1],f);
      drehung[q1]=Quaternion.SlerpUnclamped(vorherQ[q1],drehung[q1],f);
    }
    for(int j=0;j<formen.Length;j++)formen[j]=Lerp(vorherF[j],formen[j],f);
   }
   Haltung("atelier",f);
   hoehe=Lerp(vorherY,0,f);
   GelenkKurven.Verbinde(mass,stelle,drehung);
 }
}
}