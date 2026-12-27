using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
internal sealed partial class Reisekleid {
   static float Welle(float a)=>.64f*Cos(15*a+.24f*Sin(7*a))+.27f*Cos(27*a)+.14f*Sin(46*a);
   static readonly float[][] weite={
      new float[]{148,173,196,211,213,218,222,230,239,250},
      new float[]{154,181,201,216,220,224,230,239,245,251},
      new float[]{159,187,209,230,241,247,254,262,266,272}
   };
   static readonly float[] decke={112,119,124,134,144,157,166,172,174,177};
   static readonly float[] hinten={72,94,115,137,156,171,184,185,173,161};
   void Schurz(){
      int breit=typ==1?112:84;bool robe=typ==1,jaeger=typ==2;
      Stich Rock(float phi,float y,float zug,float layer){
         float q=(1170-y)/366f,u=Sin(phi),v=Cos(phi);
         float unter=W(914,308,y),schwung=W(1080,795,y);
         float well=Welle(phi+.018f*Sin(y*.023f))+Cos(4*phi+y*.008f)*.24f;
         float falte=well*(2.5f+schwung*(robe?13:7)+20*unter);
         float zuschlag=layer+falte;
         float luft=W(1148,954,y)*(1-W(789,530,y));
         float radius=F(q,weite[figur])+luft*20+unter*(robe?122:55)+zuschlag;
         float vz=F(q,decke)+unter*65+luft*(17+46*W(.11f,.48f,Abs(u)));
         float rz=F(q,hinten)+luft*28+W(1055,887,y)*(1-W(773,462,y))*38+W(1125,988,y)*(figur==2?25:figur==1?12:3)+unter*98;
         float seite=S(u,.90f);
         V punkt=P(radius*seite,y,(vz-rz)*.5f+S(v,.78f)*((vz+rz)*.5f+zuschlag));
         int h=u>0?rechts:links;
         int b=u>0?knier:kniel;
         float t=W(1084,790,y);
         float kn=W(697,348,y);
         BoneWeight gewicht;
         if(y>1060)gewicht=Band(huefte,lende,W(1050,1218,y));
         else{
            // Der Rücken bleibt länger zusammen. Die seitlichen Falten gehen ins
            // nächste Bein über, vorn öffnet sich die Bahn beim langen Schritt.
            float paar=(1-W(.02f,.43f,Abs(u)))*(.45f-.42f*zug);
            // Der Berufsrock ist rundum geschlossen: In der Mitte zählen beide Beine gleich, sonst klafft die hintere Naht.
            if(beruf!=null){paar=.5f*(1-W(0,.43f,Abs(u)));kn*=W(0,.3f,Abs(u));}
            float folge=t*(1-.28f*underBack(v));
            float a=folge*(1-paar)*(1-kn*.72f),c=folge*(1-paar)*kn*.72f;
            gewicht=new BoneWeight{boneIndex0=h,weight0=a,boneIndex1=huefte,weight1=1-folge,
                     boneIndex2=u>0?links:rechts,weight2=folge*paar,boneIndex3=b,weight3=c};
            if(gewicht.weight1>gewicht.weight0){
               int tmp=gewicht.boneIndex0;float fr=gewicht.weight0;gewicht.boneIndex0=huefte;
               gewicht.weight0=gewicht.weight1;gewicht.boneIndex1=tmp;gewicht.weight1=fr;
            }
         }
         return new Stich(punkt,gewicht);
      }
      // Berufsgewand. Der Schürzenteil ersetzt ein Schnittfeld derselben
      // gewichteten Rockbahn. So folgen die Seiten auch gebeugten Knien.
      if(beruf!=null){
        bool handel=beruf=="handel"||beruf=="schreiber";
        bool eisen=beruf=="schmied";
        bool feld=beruf=="feld"||beruf=="mueller"||beruf=="baecker";
        float phi0=handel?.44f:eisen?.77f:feld?.72f:.68f;
        float laenge=handel?307:feld?453:eisen?583:638;
        int mitte=handel?stoff:eisen?0x442d24:feld?0xb8a282:0x9b7856;
        int paspel=eisen?0x694331:handel?0x755338:0x735234;
        float tief(float phi)=>laenge+12*Cos(13*phi+.21f)+8*Sin(6*phi)+36*Abs(phi)/PI;
        RockluftMessen((a,y,plus)=>Rock(a,y,W(960,507,y),plus));
        Stich G(float a,float t,float plus=0f){
          float y=Lerp(1166,tief(a),t);
          return Rock(a,y,W(960,507,y),plus+Rockluft(a,y)+3.8f*Sin(t*PI)*Cos(a*13+t));
        }
        // Identische Eckpunkte und Knocheneinflüsse jeweils beidseits der Nähte.
        for(int k=0;k<3;k++){
          float von=k==0?-PI:k==1?-phi0:phi0,bis=k==0?-phi0:k==1?phi0:PI;
          int sp=k==1?40:56;
          Feld(k==1?mitte:samt,sp,40,(u,t)=>G(Lerp(von,bis,u),t),.049f,false,true);
          Feld(paspel,sp,2,(u,t)=>G(Lerp(von,bis,u),.956f+.032f*t,3f),.083f,false,true);
          Feld(k==1?mitte:stoff,sp,1,(u,t)=>G(Lerp(von,bis,u),.964f+.006f*t,5f),.05f,false,true);
        }
        for(int seite=-1;seite<=1;seite+=2){
          float randwinkel=seite*phi0;
          Feld(paspel,4,40,(u,t)=>G(randwinkel+(u-.5f)*.048f,.987f*t,3.8f),.065f,false,true);
        }
        if(!handel){
          // Verstärkte Tasche und ein abgestepptes Mundband.
          Stich Tasche(float u,float t,float extra){
            float phi=Lerp(-.60f,-.177f,u);
            float q=.266f-.028f*Sin(u*PI)+(.22f+.055f*Sin(u*PI))*t;
            return G(phi,q,6+7f*Sin(u*PI)*(1f-t)+extra);
          }
          Feld(eisen?0x583524:0x7d6040,18,14,(u,t)=>Tasche(u,t,0),.084f,false,true);
          Feld(paspel,18,2,(u,t)=>Tasche(u,t*.08f,1.9f),.09f,false,true);
        }
        Feld(0x483124,144,6,(u,t)=>G(2*PI*u-PI,.029f+t*.07f,4f),.097f,true,true);
        return;
      }
      float underBack(float v)=>W(-.15f,-1,v);
      float ende(float a){
         float v=Cos(a),r=Abs(Sin(a));float h=robe?704:jaeger?770:724;
         return h+(jaeger?42*r:11*r)+21*Cos(a*4+.3f)+19*Sin(a)-47*Max(-v,0);
      }
      // Durchgängige Kollerbahn. Der weiter herunterreichende Saum liegt außen.
      Feld((robe||jaeger)?samt:stoff,breit,23,(u,t)=>Rock(u*2*PI,Lerp(1166,ende(u*2*PI),t),0,0),.046f,true,true);
      Feld(leder,breit,2,(u,t)=>Rock(u*2*PI,ende(u*2*PI)+3+15*t,0,2.4f),.14f,true);
      Feld(rand,breit,1,(u,t)=>Rock(u*2*PI,ende(u*2*PI)+6+2*t,0,3.8f),.39f,true);
      for(int s=-1;s<2;s+=2){
        float Saum(float u){

           if(robe)return 303-71*Sin(u*PI)-84*u+63*Cos(u*4*PI)-43*Sin(u*2*PI);
           if(jaeger)return 774+88*Sin(u*1.67f*PI)+53*s*Cos(u*PI);
           return 718+57*Sin(u*2*PI)-40*Sin(u*5*PI);
        }
        Stich Bahn(float u,float t,float rand=0,float dy=0){
           float y=Lerp(1111,Saum(u),t)+dy;
           float teil=W(960f,507f,y),frei=robe?teil:W(1053,811,y);
           float x=Lerp((robe?.115f:jaeger?.235f:.083f)*frei,PI-.022f*frei,u);
           if(jaeger)x+=.033f*s*Sin(u*PI)*frei;
           return Rock(s*x,y,teil,rand+11.8f);
        }
        Feld(samt,60,robe?38:22,(u,t)=>Bahn(u,t),.045f,false,s>0);
        Feld(robe?stoff:leder,60,3,(u,t)=>Bahn(u,1,4.0f,5+39*t),.073f,false,s<0,10);
        Feld(rand,60,1,(u,t)=>Bahn(u,1,7.3f,4+4*t),.56f,false,s<0);
        Feld(hautnaht,60,1,(u,t)=>Bahn(u,1,7.4f,38+4*t),.30f,false,s<0);
        int laenge=robe?36:20;
        Feld(leder,4,laenge,(u,t)=>Bahn(.019f*u,t,4.8f),.12f,false,s>0);
        Feld(rand,1,laenge,(u,t)=>Bahn(.002f+.004f*u,t,7.3f),.49f,false,s>0);
        if(robe){
           // Wasserläufe mit paarigen Kelchen, ausgedünnt zum Saum.
           Feld(hautnaht,2,40,(u,t)=>Bahn(.038f+.012f*Sin(4*PI*t)+.0045f*u,t,5f),.18f,false,s>0);
           for(int i=1;i<=5;i++){
              float z=i*.147f+.092f;
              for(int l=-1;l<=1;l+=2){
                 Feld(i%2==0?hell:rand,3,7,(u,t)=>{
                    float width=.010f*Sin(PI*(.02f+.96f*t));
                    float x=.045f+.012f*Sin(4*PI*z)+l*(.003f+.027f*t)+(u-.5f)*width;
                    return Bahn(x,z-.054f*t,7.3f);
                 },.34f,false,s<0);
              }
           }
        }else if(!jaeger){
           for(int k=0;k<6;k++){
              float x=k*.158f+.022f;
              Feld(k%2==0?leder:stoff,10,9,(u,t)=>Bahn(x+u*.143f,.053f+t*(.755f+.07f*Sin(PI*u)),4),.20f,false,s>0);
              Feld(rand,10,1,(u,t)=>Bahn(x+u*.143f,.797f+t*.012f+.07f*Sin(PI*u),6.1f),.62f,false,s>0);
           }
        }
      }
      Feld(leder,72,5,(u,t)=>Rock(2*PI*u,1109+t*42+20*Sin(PI*u*2),0,8),.12f,true);
      for(int j=0;j<2;j++)Feld(rand,72,1,(u,t)=>Rock(2*PI*u,1112+2*t+34*j+20*Sin(PI*u*2),0,11),.47f,true);
   }
}
}
