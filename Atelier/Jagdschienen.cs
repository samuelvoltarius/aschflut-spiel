using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
internal sealed partial class Jagdform {
 // Calf sections measured perpendicular to the knee / ankle line, from
 // 40 to 520 mm below the knee. X increases towards the outside.
 static readonly float[] WadeX={62,60,61,61,60,57,51,46,41,38,35,35,37};
 static readonly float[] WadeV={58,45,40,39,37,35,33,32,31,33,37,39,41};
 static readonly float[] WadeH={76,87,94,95,93,89,82,73,63,56,51,49,49};
 internal void Schiene(bool bein){
    // U = angle from the lateral ridge, V = distal to proximal.
    V Ort(float a,float v,float ab=0){
       float seite=Cos(a),z=Sin(a);
       float oben=bein?66-21*Max(z,0)-14*Max(seite,0):59-13*Max(seite,0);
       float d=Lerp(bein?489:208,oben,v);
       float x,radius,vor,hinter;
       if(bein){
          float t=d/40-1;
          x=9-6*W(114,34,d);
          radius=Profil(WadeX,t)+(figur==2?1.4f:0);
          vor=Profil(WadeV,t);hinter=Profil(WadeH,t)-(figur==0?0:4*W(280,161,d));
       }else{
          x=2;float k=W(209,57,d);
          radius=29+15*k+(figur==0?1:0);
          vor=27+13*k;hinter=31+13*k;
       }
       return P(x+seite*(radius+ab),-d,(vor-hinter)*.5f+z*((vor+hinter)*.5f+ab));
    }
    Feld(Leder,24,16,(a,v)=>Ort(2*PI*a,v),true);
    if(arbeit){
       for(int j=0;j<2;j++)Feld(Platte,32,3,(u,t)=>Ort(u*2*PI,.074f+.743f*j+.074f*t,3.8f),true);
       return;
    }
    for(int j=0;j<2;j++){
       float v=j==0?0:.91f;
       Feld(Eisen,32,3,(u,t)=>Ort(u*2*PI,v+t*.09f,4.2f),true);
       for(int k=0;k<2;k++){
          float h=v+k*.09f;
          Draht(k==j?Gold:Rand,t=>Ort(t*2*PI,h,4.1f),2.55f,-1,30);
          Feld(Rand,24,1,(u,t)=>Ort(u*2*PI,h,4-7*t),true);
       }
       for(int k=0;k<8;k++)Niete(Ort(k*PI/4,v+.046f,5),bein?3.5f:2.86f);
    }
    int anzahl=bein?4:3;
    for(int k=0;k<anzahl;k++){
       V Schuppe(float u,float t){
          float a=(u-.5f)*4.91f;
          float d=.854f/anzahl;
          float tief=.052f+k*d+(familie==0?.037f*(1-Abs(Cos(a*2))):.024f*Sin(a*3));
          return Ort(a,tief+t*(d+.043f),3+(1-t)*(bein?7:4)+k*.57f);
       }
       Feld(k%2==0?Platte:Eisen,32,6,Schuppe,gravur:bein?10:8);
       Draht(Rand,u=>Schuppe(u,0),2.16f,-1,32);
       if(familie==0)Draht(Spalt,u=>Schuppe(u,.098f),1.27f,-1,32);
    }
    float b=bein?1:.73f;
    for(int s=-1;s<=1;s+=2){
       Draht(Rand,t=>Ort(s*2.39f,t,5),1.86f,-1,14);
       var spange=Ort(s*1.49f,.665f,10);
       var n=Normal(P(.15f,.085f,s));
       if(bein){
          Blatt(Ort(1.47f*s,.91f,12),Ort(1.47f*s,.467f,24),Ort(1.47f*s,.04f,7),
                n,26,10,familie==2?Email:Eisen,Gold,0);
          Juwel(spange+n*16,n,V.up,10,21);
       }else{
          V d=Ort(1.47f*s,.563f,14);
          Blatt(Ort(1.49f*s,.829f,9),d,Ort(1.44f*s,.14f,10),
                n,13.7f,4,Email,Gold,0);
          Juwel(d+n*5,n,V.up,7.23f,12);
          Draht(Rand,t=>Ort(s*(.75f+1.41f*t),.423f+.257f*t,8),1.46f,.8f,9);
       }
       for(int k=0;k<(bein?3:2);k++){
          float h=.113f+k*(bein?.226f:.29f);
          V a=Ort(s*.512f,h,9);
          V end=Ort(s*.891f,h+(bein?.32f:.42f),familie==1?35:20);
          V mitte=Ort(s*.724f,h+.17f,29);
          Blatt(a,mitte,end,Normal(P(1,.13f,s)),16*b,6*b,k%2==1?Email:Platte,
                familie==0?Spalt:Gold,familie==0?0:familie==1?1:2);
       }
    }
    if(bein){
       V achter=Normal(P(1,.04f,-.5f));
       V a=Ort(-.56f,.743f,8);
       if(familie==0){
          Blatt(a,a+P(28,78,-22),a+P(18,122,-61),achter,26,12,Eisen,Spalt,1);
          Blatt(a-V.up*33,a+P(25,41,-32),a+P(32,61,-98),achter,22,10,Email,Gold,1);
       }else if(familie==1){
          for(int k=0;k<3;k++){
             Blatt(a-V.up*(19*k),a+P(33,62-30*k,-67),a+P(28,142-42*k,-59-25*k),
                   achter,19,10,k==1?Email:Rand,k==1?Gold:Spalt,1);
          }
       }else{
          Krone(a,Normal(P(.15f,.08f,-1)),V.up,.856f);
          Blatt(a,a+P(26,41,-14),a+P(31,93,-22),achter,19,9,Email,Gold,2);
       }
    }
    V schild=Ort(0,.64f,14);
    if(familie==0){
       for(int j=0;j<3;j++){
          V a=Ort(0,.49f+j*.14f,11);
          Blatt(a,a+P(21,27,-3)*b,a+P(34,63,-7)*b,V.right,20*b,9*b,Eisen,Spalt,1);
       }
    }else if(familie==1){
       for(int j=0;j<3;j++){
          V a=Ort(-j*.25f,.53f+j*.09f,11);
          Blatt(a,a+P(29,40,-23)*b,a+P(28,114-j*14,-27-j*9)*b,V.right,
                18*b,9*b,j==1?Email:Platte,j==1?Spalt:Gold,1);
       }
    }else Krone(schild-V.up*15,V.back,V.up,bein?.65f:.411f);
    // Outer bosses sit above the articulated layers, never inside the wrist.
    V gem=Ort(-.155f,.487f,17);
    Blatt(Ort(-.16f,.69f,16),gem+P(5,0,-1),Ort(-.16f,.126f,14),V.right,
          24*b,6*b,Email,Gold,0);
    Juwel(gem+V.right*10*b,Normal(P(1,-.05f,-.175f)),V.up,15*b,27*b);
    for(int j=0;j<rang;j++)Niete(Ort(-.29f,.314f-.063f*j,22),3.7f*b,Licht);
 }
 static readonly float[] RistY={22,-18,-56,-76,-88,-94,-99,-103,-108,-115,-128};
 static readonly float[] RistX={44,48,51,53,55,55,54,51,46,33,7};
 internal void Spann(){
    // Follow the foot independently below the flexible overlap at the ankle.
    V Knochel(float t,float v){
       float a=t*PI*2;
       // Keep the ankle ring just outside the fitted stocking through the turn.
       return P(11+Cos(a)*45,Lerp(-72-5*Sin(a),55,v),Sin(a)*(53+v*3));
    }
    Feld(Eisen,28,5,Knochel,true);
    Draht(Rand,u=>Knochel(u,.044f),2.35f,-1,28);
    Draht(Gold,u=>Knochel(u,.864f),1.8f,-1,28);
    V Blattort(float u,float v,float ab){
       float i=10*v;
       float w=Profil(RistX,i);
       float x=Lerp(11,-11,W(.34f,1,v))+Sin(u*1.61f)*(w+ab);
       float boden=Max(-133,-98-v*65);
       float y=Lerp(boden,Profil(RistY,i)+ab,Pow(Max(0,Cos(u*1.57f)),.75f));
       return P(x,y,45+144*v-u*u*35*(1-v));
    }
    Feld(Leder,24,16,(u,v)=>Blattort(u*2-1,v,0));
    for(int j=0;j<4;j++){
       V Deckel(float u,float v){
          float x=u*2-1;
          float t=j*.222f+v*(j==3?.334f:.325f);
          return Blattort(x,t,3+5*v);
       }
       Feld(j%2==0?Platte:Eisen,20,6,Deckel);
       Draht(Rand,u=>Deckel(u,.985f),1.88f,-1,20);
       Draht(j==2?Spalt:Gold,u=>Deckel(u,.832f),1.07f,-1,20);
    }
    V n=Normal(P(1,0,-.16f));
    Blatt(P(50,35,-6),P(62,-15,-6),P(48,-67,4),n,22,6,Email,Gold,2);
    Juwel(P(60,-16,-4),n,V.up,10,16);
 }
}
}
