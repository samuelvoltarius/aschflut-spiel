using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
internal sealed partial class Jagdform {
 // Longitudinal section covering the *outer* satin ribs in bind space.
 // Horizontally the breastplate is a single vaulted, fluted cuirass.
 static readonly float[][] vorn={
    new float[]{150,156,163,180,215,225,230,230,223,204,174,144,122,107,96,88},
    new float[]{149,155,163,190,224,233,235,234,225,201,170,141,118,104,94,86},
    new float[]{149,156,164,176,195,211,219,222,221,202,176,147,127,110,98,90}
 };
 static float Profil(float[] v,float t){
    t=Clamp(t,0,v.Length-1);int i=Min((int)t,v.Length-2);float u=t-i;
    float a=v[Max(0,i-1)],b=v[i],c=v[i+1],d=v[Min(v.Length-1,i+2)];
    return b+.5f*u*(c-a+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a)));
 }
 V Brust(bool vorne,float u,float t,float ab=0){
    float f=Abs(u),q=f*f;
    float unten=(vorne?-38:-80)+f*(vorne?59:89);
    float oben=(vorne?195:206)+58*W(.06f,.76f,f)-67*W(.76f,1,f);
    float y=LerpUnclamped(unten,oben,t);
    float br=148+((figur==2?17:29)*W(0,77,y))-36*W(122,198,y);
    // The upper outer satin panels are wider than the former bind-space
    // outline. Preserve a small body-specific clearance toward the armhole.
    if(vorne)br+=(figur==2?10:6)*W(110,165,y)*(1-W(225,270,y));
    float x=u*(vorne?br:145-8*W(120,186,y));
    float z;
    if(vorne){
       z=Profil(vorn[figur],(y+40)/20);
       float k=W(12,86,y)*(1-W(118,179,y));
       z=30+(z-30)*(1-(.34f-.14f*k)*q*q-.25f*Pow(f,14)) + 5*(1-W(0,.27f,f));
       // Upper vault follows the real outer garment rather than cutting
       // through it; fade smoothly into the waist and the collar opening.
       float passform=W(90,150,y)*(1-W(225,270,y));
       float seitlich=figur==2?48:figur==1?38:34;
       z+=(19+seitlich*W(.2f,.8f,f))*passform;
    }else{
       z=-(62+46*W(12,161,y)-6*W(205,274,y)+8*W(-12,-79,y))*(1-.18f*q*q);
       // The loose fall and the braid need a smooth channel. Keep the
       // upper ridge below them, leaving the lateral fans at full height.
       if(lang){
          float kanal=(1-W(12,104,Abs(x)))*W(35,149,y);
          z+=20*kanal;
          ab*=1-.68f*kanal;
       }
    }
    return P(x,y,z+(vorne?ab:-ab));
 }
 internal void Harnisch(){
    PlatteBauen(false);PlatteBauen(true);
    if(familie==2)Pfeilkoecher();
    for(int s=-1;s<=1;s+=2){
       // Wide leather gussets under the arms, with two load-bearing straps.
       V Seite(float t,float v){
          var a=Brust(false,s,.033f+.371f*v,-4);
          var b=Brust(true,s,.018f+.385f*v,-4);
          return B(a,P(s*(154-11*v),Lerp(a.y,b.y,.5f),24),b,t);
       }
       Feld(Leder,12,8,Seite);
       for(int j=0;j<2;j++){
          V Riemen(float t,float v)=>Seite(t,.07f+j*.52f+v*.296f)+V.right*s*2;
          Feld(Eisen,12,1,Riemen);
          Draht(Rand,t=>Riemen(t,0),1.6f);Draht(Rand,t=>Riemen(t,1),1.6f);
          for(int k=0;k<3;k++)Niete(Riemen(.27f*k+.234f,.5f),3.7f);
       }
       // The strap climbs from the flared collar, over the shoulder and
       // into the upper corner of the backplate, underneath the sliding cap.
       V Trager(float v,float t){
          float u=s*(.61f+.33f*v);
          var a=Brust(true,u,1);var b=Brust(false,u,1);
          return B(a,P(u*168,370-37*v,2),b,t);
       }
       Feld(Eisen,6,16,Trager);
       Draht(Rand,t=>Trager(0,t),3);Draht(Rand,t=>Trager(1,t),3);
       Draht(Email,t=>Trager(.5f,t),4);
    }
 }
 void PlatteBauen(bool vorne){
    if(familie!=0){Wams(vorne);return;}
    V n=vorne?V.forward:V.back;
    bool tiefSitz=!vorne&&lang;
    V Punkt(float u,float t,float ab=0)=>Brust(vorne,u,t,ab);
    Feld(Eisen,36,26,(u,t)=>Punkt(2*u-1,t));
    for(int j=0;j<=1;j++){
       Feld(Rand,40,1,(u,t)=>Punkt(u*2-1,j,-6*t));
       Draht(Gold,t=>Punkt(2*t-1,j),2.65f,-1,48);
       Draht(Rand,t=>Punkt(2*t-1,j==0?.032f:.969f),1.23f,-1,40);
    }
    for(int s=-1;s<=1;s+=2){
       Draht(Rand,t=>Punkt(s,t),2.9f,-1,26);
       for(int k=0;k<5;k++)Niete(Punkt(.938f*s,.11f+.181f*k),3.45f);
       if(familie==0){
          // Canted rows roll into a central ridge, exposing the incandescent lip.
          for(int k=0;k<4;k++){
             V Schuppe(float u,float v){
                float tief=.045f+k*.20f+.056f*u+.063f*u*u;
                float hoch=.33f+k*.197f+.073f*u-.087f*u*u;
                float ab=4+9*Sin(u*PI)-5*v+6*(1-v);
                return Punkt(s*(.055f+.844f*u),Lerp(tief,hoch,v),ab);
             }
             Feld(k%2==0?Platte:Eisen,12,6,Schuppe,gravur:5);
             Feld(Email,12,1,(u,v)=>Schuppe(u,0)-n*(v*8));
             Draht(Spalt,u=>Schuppe(u,0)-n*2.7f,2.4f,1.4f);
             Draht(Rand,u=>Schuppe(u,0),2.2f,.91f);
             Draht(Rand,u=>Schuppe(u,.13f),.88f,.38f);
             Niete(Schuppe(.867f,.22f),3.55f);
          }
       }else{
          // Separate feather vanes or pointed leaves following the dome.
          for(int k=0;k<5;k++){
             V Feder(float w,float t){
                float u=.074f+.813f*t-.024f*k;
                float breite=Sin(PI*t);
                float y=.051f+.129f*k+.212f*t+.104f*t*t;
                if(familie==2)y+=.045f*Sin(PI*t)-.066f*t;
                return Punkt(s*u,y+w*(.088f*breite+.014f*(1-t)+.001f),
                              7+breite*(12-8*Abs(w))-.4f*k);
             }
             Feld((k%2==1)?Email:Platte,6,12,(u,t)=>Feder(2*u-1,t));
             Draht(Rand,t=>Feder(-1,t),2.5f,.5f);
             Draht(familie==1?Gold:Rand,t=>Feder(1,t),1.6f,.63f);
             Draht(k%2==1?Spalt:Gold,t=>Feder(0,t),1.84f,.42f);
             if(familie==1)for(int j=0;j<4;j++){
                float h=.16f+.126f*j;
                Draht(Rand,t=>Feder(-t,h+t*.132f),1.22f,.33f,4,4);
             }
          }
          if(familie==2){
             Draht(Gold,t=>Punkt(s*(.04f+.819f*t),.05f+.802f*t,16),4.7f,1.1f,19);
             for(int j=0;j<4;j++)
                Niete(Punkt(s*(.244f+.15f*j),.25f+.147f*j,18),4f,Spalt);
          }
       }
    }
    // A row of overlapping vertebrae ends at the sternum / scapular clasp.
    Feld(Eisen,6,16,(u,t)=>Punkt(.135f*(u*2-1),.072f+t*(tiefSitz?.265f:.515f),23-15*Abs(u*2-1)));
    for(int k=0;k<(tiefSitz?1:3);k++){
       float t=k*.137f;
       Blatt(Punkt(0,t+.21f,19),Punkt(0,t+.105f,28),Punkt(0,t+.027f,22),
             n,21+k*5,12,k%2==1?Eisen:Platte,familie==0?Spalt:Rand);
    }
    float sitzt=tiefSitz?.358f:.654f;
    V mitte=Punkt(0,sitzt,tiefSitz?22:31);
    V y=Normal(Punkt(0,sitzt+.09f)-Punkt(0,sitzt-.05f));
    n=Normal(V.ProjectOnPlane(n,y));
    V x=V.right;
    V Schale(float u,float t){
       float a=2*PI*u;
       float r=1-.33f*t;
       return mitte+r*(x*47*Sin(a)+y*(tiefSitz?46:60)*Cos(a))-n*(35-36*t);
    }
    Feld(Email,32,4,Schale,true);
    Feld(Eisen,32,1,(u,t)=>Schale(u,1)-n*t*5-(Schale(u,1)-mitte)*t*.65f,true);
    Draht(Rand,u=>Schale(u,.78f),2.16f,-1,32);
    for(int k=0;k<12;k++)Niete(Schale(k/12f,.58f),2.8f);
    if(familie==0){
       for(int s=-1;s<=1;s+=2){
          Blatt(mitte-s*x*2-y*35-n*3,mitte+x*s*63+y*8,mitte+x*s*51+y*75-n*23,
                n,15,7,Email,Gold,1);
          Blatt(mitte+s*x*8+y*9,mitte+s*x*31+y*50,mitte+s*x*13+y*78-n*33,
                n,11,7,Rand,Spalt,1);
       }
    }else if(familie==1){
       // Open crescent, its inner edge inlaid with blue glass.
       V Sichel(float t,float f){
          float a=Lerp(-2.51f,2.51f,t);
          float d=44+f*(3+11*Sin(PI*t));
          return mitte+x*(d*Sin(a))-y*(d*Cos(a))+n*(6-4*Abs(f));
       }
       Feld(Rand,36,6,(u,v)=>Sichel(u,2*v-1));
       Draht(Spalt,t=>Sichel(t,-1),2.74f,-1,32);
       Draht(Gold,t=>Sichel(t,.56f),1.72f,-1,32);
       Blatt(mitte-y*49,mitte-y*58+n*4,mitte-y*84,n,12,5,Platte,Spalt,2);
    }else{
       for(int s=-1;s<=1;s+=2){
          Krone(mitte-y*24+s*x*4,s*x,y,.736f);
          Blatt(mitte-y*42,mitte+s*x*31-y*29,mitte+s*x*51-y*7,n,12,6,Email,Gold,2);
       }
    }
    Juwel(mitte-n*2,n,y,20,32);
    for(int k=0;k<rang;k++){
       float t=tiefSitz?.047f:.37f-k*.117f;
       float u=tiefSitz?((rang-1)*.5f-k)*.097f:0;
       Draht(Rand,a=>Punkt(u,t,Lerp(15,42,a)),6,5,2);
       Niete(Punkt(u,t,42),4.55f,Licht);
    }
 }
 internal void Schulter(){
    if(familie!=0){Nahtkappe(false);return;}
    // The overlap is largest on the outside and thins towards both hinges.
    V Ort(float u,float v){
       float a=(u-.5f)*4.387f;
       float r=Cos(Max(0,v-.548f)*3.405f);
       float seite=Cos(a),z=Sin(a);
       float y=Lerp(-52-55*seite,91,v)+19*Sin(v*PI)+8*z*z;
       return P(13+18*(1-v)+r*86*seite,y,94*r*z-6);
    }
    Feld(Leder,32,14,Ort);
    Draht(Rand,u=>Ort(u,0),3.1f,-1,32);
    V Segment(int j,float u,float v){
       float a=(u-.5f)*4.38f;
       float b=.052f+.17f*j+.035f*Abs(Sin(a*2));
       float t=Lerp(b,j==2?.985f:b+.264f,v);
       return Ort(u,t)+P(Cos(a),.31f*j,Sin(a))*((1-v)*12+j*4);
    }
    for(int j=0;j<3;j++){
       V Lamelle(float u,float v)=>Segment(j,u,v);
       Feld(j==1?Eisen:Platte,32,8,Lamelle,gravur:14);
       Draht(Rand,u=>Lamelle(u,0),3.6f,-1,36);
       Draht(familie==0?Spalt:Gold,u=>Lamelle(u,.13f),1.62f,-1,36);
       for(int k=0;k<7;k++)Niete(Lamelle(.05f+.15f*k,.32f),3.43f);
    }
    // Close the inward arc as well as the pole. This is most visible from
    // the chase camera, looking down between the hair and the far pauldron.
    V Dach(float u,float t){
       V a=Segment(2,0,t),b=Segment(2,1,t);
       return V.Lerp(a,b,u)+P(-44+37*t,14-11*t,0)*Sin(PI*u);
    }
    Feld(Platte,20,10,Dach);
    Feld(Platte,24,3,(u,v)=>V.Lerp(Segment(2,u,1),Dach(u,1),Lerp(.002f,.998f,v))
                               +V.up*(4*Sin(PI*u)*Sin(PI*v)));
    Draht(Gold,t=>Dach(t,0),3.25f,-1,24);
    Draht(Rand,t=>Dach(t,.18f),1.87f,-1,24);
    for(int j=0;j<6;j++)Niete(Dach((j+.5f)/6,.096f),3.18f);
    for(int j=0;j<7;j++){
       float u=.055f+.148f*j;
       Draht(Rand,t=>Segment(2,u,.22f+t*.756f),1.18f,.31f,8,5);
    }
    Niete(P(13,97,-6),12.8f,Rand);
    // Cover the crown and place a hinge medallion on both faces.
    for(int s=-1;s<=1;s+=2){
       var normal=Normal(P(.46f,.19f,s));
       var anker=P(53,9,s*91-6);
       Blatt(anker+P(-36,46,-s*18),anker+P(-24,0,s*21),anker+P(7,-66,-s*8),
             normal,27,6,Email,Gold,0);
       Juwel(anker+normal*10,normal,V.up,14,22);
    }
    for(int k=0;k<rang;k++)Niete(P(117,21-18*k,-6),6,Licht);
 }
 internal void Aufsatz(){
    if(familie!=0){Nahtkappe(true);return;}
    // The saddle moves with the crest and joins the roots of the quills.
    // Its pivot rides on the side of the cap throughout the stroke.
    Niete(P(65,35,-6),19,Eisen);
    Bogen(Rand,P(50,40,-68),P(81,28,-6),P(50,40,56),10,10,14);
    Bogen(Email,P(52,44,-66),P(84,39,-6),P(52,44,54),4,4,14);
    for(int s=-1;s<=1;s+=2){
       var normal=Normal(P(.46f,.19f,s));
       if(familie==0){
          for(int j=0;j<3;j++){
             var a=P(30+j*16,65-j*19,s*(29+j*17)-6);
             var c=P(79+j*25,155-33*j,s*(69+18*j)-20);
             Blatt(a,V.Lerp(a,c,.63f)+P(13,0,3*s),c,Normal(P(.3f,.23f,s)),22-2*j,12,
                   j%2==0?Eisen:Email,Spalt,1);
          }
       }else if(familie==1){
          for(int j=0;j<4;j++){
             var a=P(35+8*j,40-j*18,s*(48+8*j)-8);
             var b=P(107+13*j,70-j*35+10*Max(0,j-1),s*(76+7*j)-18);
             var c=P(131+13*j,179-j*47,s*(56+8*j)-51);
             Blatt(a,b,c,Normal(P(.16f,.14f,s)),20-j,9,j%2==0?Platte:Email,j%2==0?Spalt:Gold,1);
          }
       }else{
          for(int j=0;j<3;j++){
             var a=P(37+17*j,27-27*j,s*72-6);
             Blatt(a,a+P(36,28,12*s),a+P(61,62,7*s),normal,18,8,j==1?Rand:Email,Gold,2);
          }
       }
    }
    if(familie==0){
       Blatt(P(38,72,-6),P(100,109,-39),P(108,186,-82),V.right,39,19,Eisen,Spalt,1);
       Blatt(P(77,42,-5),P(123,79,-20),P(164,117,-44),V.right,26,12,Platte,Gold,1);
    }else if(familie==1){
       Blatt(P(61,43,4),P(117,121,-46),P(80,202,-108),Normal(P(1,.17f,-.2f)),31,17,Rand,Spalt,1);
    }else{
       Krone(P(44,55,-24),Normal(P(1,0,-.31f)),Normal(P(-.08f,1,-.38f)),1.28f);
       Zinke(P(67,63,-29),P(93,118,37),P(90,168,18),10);
       Juwel(P(79,67,-16),V.right,V.up,16,23);
    }
 }
}
}
