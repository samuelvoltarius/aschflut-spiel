using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
internal sealed partial class Jagdform {
   // Gebundene Textilbahn auf demselben geprüften Profil wie die Grundplatte.
   void Wams(bool vorne){
     bool robe=familie==1;
     V n=vorne?V.forward:V.back;
     V Stoff(float u,float t,float ab=0){
        float falte=Sin(21*u+1.5f*t)*1.48f+Sin(35*u-t*2)*.82f;
        return Brust(vorne,u,t,ab+3.1f+falte);
     }
     Feld(robe?Eisen:Leder,48,30,(u,t)=>Stoff(u*2-1,t));
     // Schnittkante und Taillenpaspel laufen ohne sichtbaren Spalt um die Fassung.
     for(int s=-1;s<2;s+=2){
        Feld(robe?Platte:Email,6,26,(u,t)=>Stoff(s*(.55f+u*.44f+.045f*Sin(t*2*PI)),t,3.8f));
        Draht(Rand,t=>Stoff(s*(.55f+.045f*Sin(t*2*PI)),t,5),1.25f,1.1f,32);
        Draht(Leder,t=>Stoff(s,t,.2f),3,3,26);
        for(int j=0;j<2;j++){
          float q=j;
          Feld(robe?Platte:Eisen,28,2,(u,v)=>Stoff(s*u,j==0?v*.078f:1-v*.099f,3.8f));
          Draht(Rand,u=>Stoff(s*u,q,5),2,1.8f,23);
          Draht(Gold,u=>Stoff(s*u,q==0?.069f:.913f,5.5f),.86f,.86f,26);
        }
     }
     if(arbeit){
       if(vorne){
        // Kleine angenähte Knöpfe mit seitlichem Verschluss.
        for(int j=0;j<5;j++)Niete(Stoff(.102f,.19f+.15f*j,5f),3.7f,Leder);
        Draht(Platte,v=>Stoff(.026f,v,4f),1.9f,1.45f,37);
       }
       return;
     }
     if(!vorne&&lang)return;
     if(robe){
        for(int s=-1;s<2;s+=2){
           float Kante(float t)=>.035f+.07f*Sin(PI*t)+.18f*Pow(t,5);
           Feld(Email,6,32,(u,t)=>Stoff(s*(Kante(t)+u*.18f),t,5.7f));
           Draht(Rand,t=>Stoff(s*Kante(t),t,7.2f),1.71f,1.26f,32);
           Draht(Gold,t=>Stoff(s*(Kante(t)+.181f),t,6.8f),1.05f,.77f,32);
           for(int i=1;i<7;i++){
              float z=i*.124f+.036f;
              Draht(Rand,t=>Stoff(s*(Kante(z+t*.10f)+.034f+.105f*Sin(PI*t)),z+.10f*t,8),1.3f,.6f,12);
              if(i%2==0)Niete(Stoff(s*(Kante(z)+.055f),z,8),2.7f,Gold);
           }
        }
        var p=Stoff(0,.71f,14);
        Juwel(p,n,V.up,10,19);
        Draht(Rand,v=>Stoff(0,.76f+.24f*v,7),1.44f,2.1f,17);
        for(int i=0;i<rang;i++)Niete(Stoff(0,.5f-.072f*i,7),3.7f,Stein);
     }else{
        // Querliegender Köcherriemen mit Schnallensteg und kleinen Einstichen.
        float R(float t)=>Lerp(-.73f,.742f,t)+.052f*Sin(PI*t);
        Feld(Platte,9,38,(u,t)=>Stoff(R(t)+(u-.5f)*.225f,t,10.4f));
        for(int s=-1;s<2;s+=2){
           Draht(Leder,t=>Stoff(R(t)+s*.115f,t,9.4f),2.75f,2.24f,35);
           for(int j=1;j<=24;j++){
              float t=j/26f;
              Bogen(Rand,Stoff(R(t)+s*.081f,t,11),Stoff(R(t+.008f)+s*.082f,t+.008f,12.4f),
                             Stoff(R(t+.016f)+s*.081f,t+.016f,11),.65f,.7f,3);
           }
           Draht(Gold,t=>Stoff(R(t)+s*.122f,t,13),1.05f,.57f,33);
        }
        for(int j=0;j<2;j++){
           float y=.555f+.115f*j;
           Draht(Rand,u=>Stoff(R(y)+(u-.5f)*.28f,y,15),3.9f,3.8f);
        }
        Niete(Stoff(R(.624f),.624f,14),4.4f,Gold);
        for(int i=0;i<rang;i++)Niete(Stoff(R(.42f-i*.068f),.42f-i*.068f,12.8f),3.3f,Gold);
     }
   }
   void Pfeilkoecher(){
      // Zwei Lederstege tragen die Hülse. Die Öffnung weist zur Zughand.
      V a=P(-131,-140,-176),b=P(127,243,-182);
      V achse=(b-a).normalized;
      V x=V.Cross(achse,V.forward).normalized,z=V.Cross(x,achse).normalized;
      V Ecke(float u,float t,float ab=0){
         float f=2*PI*u;
         return V.LerpUnclamped(a,b,t)+(x*Sin(f)+z*Cos(f)*.84f)*(39+17*t+ab);
      }
      Feld(Platte,28,12,(u,t)=>Ecke(u,t),true,11);
      Feld(Leder,28,5,(u,t)=>Ecke(1-u,t,-5),true);
      Feld(Eisen,28,1,(u,t)=>Ecke(u,1,-5*t),true);
      Feld(Leder,28,1,(u,t)=>V.Lerp(Ecke(1-u,0),a-achse*7,t),true);
      foreach(float f in new[]{.02f,.22f,.782f,.927f}){
         Feld(Leder,26,2,(u,t)=>Ecke(u,f+t*.059f,2),true);
         for(int j=0;j<2;j++)Draht(Rand,u=>Ecke(u,f+.057f*j,3),1.83f,1.8f,28);
      }
      for(int j=0;j<2;j++){
         float s=j==0?.228f:.811f;
         V fest=Brust(false,j==0?-.63f:.57f,j==0?.06f:.71f,9f);
         V band=Ecke(0,s);
         Bogen(Leder,fest,(band+fest)*.5f+V.down*11f,band,13,12);
         Niete(Ecke(.5f,s,3),5,Rand);
      }
      for(int j=0;j<7;j++){
         float f=PI*j/3;V lage=j==6?V.zero:x*Sin(f)*32+z*Cos(f)*27;
         V basis=b+lage-111*achse;
         V ende=b+lage*1.77f+achse*(151+18*Sin(j*2.35f)+5*j);
         Draht(Leder,t=>V.Lerp(basis,ende,t),4.3f,3.8f,6,7);
         V schaft=(ende-basis).normalized;
         for(int l=0;l<3;l++){
            float winkel=l*2*PI/3+f*.42f;
            V flanke=x*Cos(winkel)+z*Sin(winkel);
            V kiel=V.Cross(schaft,flanke).normalized;
            for(int r=-1;r<=1;r+=2)
              Feld(l==1?Rand:Email,2,8,(u,t)=>{
                 float g=r>0?t:1-t;
                 return ende-schaft*(12+91*g+13*u)+flanke*(2+u*(8+5*Sin(PI*g)-6*g))+kiel*(.8f*r+g*3);
              });
         }
         Draht(Gold,t=>ende-schaft*(111+4*t),4.85f,4.85f,2);
         Draht(Rand,t=>ende-schaft*(4+7*t),4.7f,4.7f,2);
      }
   }
   void Nahtkappe(bool schmuck){
      bool robe=familie==1;
      V Klappe(float u,float t,float ab=0){
         float a=(u-.5f)*(robe?3.92f:4.2f),ca=Cos(a),sa=Sin(a);
         float q=t*1.52f,rad=Cos(q),rap=robe?104:106;
         float r=(rap+ab)*rad*(1+.032f*Sin(9*a+2*t));
         return P(13+r*ca,Lerp(-30-(robe?39:59)*ca,91,t)+29*Sin(t*PI),-3+r*sa);
      }
      if(!schmuck){
        Feld(robe?Eisen:Platte,36,13,(u,t)=>Klappe(u,t));
        Draht(robe?Platte:Leder,u=>Klappe(u,0,1),3.4f,3.4f,36);
        Draht(Rand,u=>Klappe(u,.08f,2.6f),1.36f,.84f,36);
        for(int j=0;j<7;j++){
           float z=.11f+j*.13f;
           Draht(robe?Email:Leder,t=>Klappe(z,t*.81f,2),1.65f,.36f,12);
        }
        return;
      }
      // Schmale Schnur folgt der oberen Rundung. Das Scharnier bleibt am Arm.
      Draht(robe?Platte:Eisen,u=>Klappe(.08f+u*.84f,.42f+.18f*Sin(PI*u),4),4,3.5f,28);
      Draht(Rand,u=>Klappe(.08f+u*.84f,.42f+.18f*Sin(PI*u),7),1.4f,1.24f,28);
      for(int j=0;j<3;j++){
          float a=.27f+j*.23f;
          Niete(Klappe(a,.58f,7),3.8f,Gold);
      }
   }
}
}
