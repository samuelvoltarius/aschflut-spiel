using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
internal sealed partial class Jagdform {
 // Sections in the spine_02 frame at 25 mm intervals. The lower edge
 // follows the rising train seam. The upper edge slides under the cuirass.
 static readonly float[][] tailleX={
    new float[]{201,196,190,181,165,148,133,130,134,141,148},
    new float[]{211,205,196,182,168,144,129,124,129,135,143},
    new float[]{230,221,210,194,174,151,131,126,129,135,143}
 };
 static readonly float[] tailleV={122,128,131,133,133,131,129,130,132,137,141};
 static readonly float[] tailleH={150,142,128,109,91,77,64,61,60,55,49};
 V Bund(float a,float t,float ab=0){
    float seite=Sin(a),front=Cos(a),f=Abs(seite);
    float unten=1076+77*f*f+19*Max(0,-front);
    float y=Lerp(unten,1257+44*f*f,t);
    float i=(y-1050)*.04f;
    float x=Profil(tailleX[figur],i);
    float v=Profil(tailleV,i);
    float h=Profil(tailleH,i)+W(1185,1090,y)*(figur==2?16:figur==1?7:0);
    float r=Min(1,Abs(front)*(1+.18f*f*f));
    float z=(v-h)*.5f+Sign(front)*r*((v+h)*.5f+ab);
    return P(seite*(x+ab),y-1171,z+27);
 }
 // Back of the skirt in pelvis space. The centre tongue lies under two
 // moving tassets. Clearance grows towards the start of the pleats.
 static readonly float[][] hueftX={
    new float[]{222,219,215,211,208,204,199,192,181,164,148},
    new float[]{229,226,223,222,219,214,207,197,183,167,145},
    new float[]{247,246,244,243,240,232,224,211,194,173,149}
 };
 static readonly float[] hueftH={202,191,180,167,159,148,136,117,96,79,61};
 V Huefte(float f,float y,float ab){
    float i=(y-925)*.04f;
    float x=Profil(hueftX[figur],i);
    float h=Profil(hueftH,i)+W(1150,1025,y)*(figur==2?25:figur==1?10:0);
    float ff=f*f;
    float z=-Sqrt(Max(0,1-ff*(.12f+.88f*ff)))*(h+ab);
    return P(f*(x+ab),y-1031.4f,z);
 }
 internal void Kreuz(){
    V Blech(float u,float v){
       float f=(2*u-1)*(.357f-.141f*v*v);
       return Huefte(f,1118-186*v+Abs(f)*110*v,3);
    }
    Feld(Eisen,12,10,Blech,gravur:5);
    Draht(Rand,u=>Blech(u,1),2);
    for(int s=0;s<2;s++)Draht(Rand,v=>Blech(s,v),2);
    Blatt(Blech(.5f,.14f),Blech(.5f,.58f)+V.back*13,Blech(.5f,1)+V.back*7,
          V.back,18,8,familie==0?Platte:Email,Gold,familie);
 }
 internal void Schoss(){
    V Ort(float u,float v,float ab){
       float f=Lerp(.257f-.031f*v,.873f-.087f*v,u);
       float oben=1114+36*f;
       float unten=949+67*W(.54f,1,u)+17*Abs(u-.37f);
       return Huefte(f,Lerp(oben,unten,v),ab);
    }
    Feld(Leder,20,10,(u,v)=>Ort(u,v,0));
    for(int j=0;j<2;j++){
       V Blech(float u,float v){
          float t=(j==0?.402f:0)+.588f*v+.074f*Sin(u*PI)*v;
          return Ort(u,t,4+(j==0?4:9)*v);
       }
       Feld(j==0?Eisen:Platte,20,6,Blech,gravur:8);
       Draht(Rand,u=>Blech(u,1),2.6f,-1,20);
       for(int s=0;s<2;s++)Draht(Rand,v=>Blech(s,v),2.1f,-1,7);
       for(int k=0;k<4;k++)Niete(Blech(.108f+.257f*k,.83f),3.1f);
    }
    V n=Normal(P(.30f,.27f,-1));
    for(int i=0;i<2;i++){
       V a=Ort(.20f,.28f+i*.32f,11);
       V b=Ort(.52f,.47f+i*.30f,26);
       V c=Ort(.79f,.25f+i*.32f,10);
       Blatt(a,b,c,n,12,6,familie==0?Eisen:Email,i==0?Gold:Rand,familie);
    }
 }
 internal void Bauch(){
    Feld(Leder,52,15,(u,v)=>Bund(u*2*PI,v),true);
    if(arbeit){
       Feld(Platte,72,5,(u,v)=>Bund(u*2*PI,.32f+v*.23f,4f),true);
       for(int j=0;j<2;j++)Draht(Leder,u=>Bund(u*2*PI,.32f+j*.23f,5.1f),2.3f,-1,64);
       return;
    }
    // Fitted leather under the scales. Paired vertical stays remain visible
    // between the last overlapping lame and the belt.
    for(int s=-1;s<=1;s+=2){
       for(int j=0;j<4;j++){
          float a=s*(.47f+.731f*j);
          Feld(Email,4,8,(u,v)=>Bund(a+(u-.5f)*.146f,v,2));
          Draht(Rand,v=>Bund(a-.071f,v,2),1.82f);
          Draht(Rand,v=>Bund(a+.071f,v,2),1.82f);
       }
    }
    for(int j=0;j<2;j++){
       V Lamelle(float u,float v){
          float a=2*PI*u;
          float y=.227f+.197f*j+.074f*Abs(Sin(a*2));
          return Bund(a,y+.284f*v,(1-v)*6+4);
       }
       Feld(j==0?Eisen:Platte,56,4,Lamelle,gravur:28);
       Draht(Rand,u=>Lamelle(u,0),2.02f,-1,56);
       for(int k=0;k<14;k++)Niete(Lamelle((k+.5f)/14,.18f),2.93f);
    }
    V Gurt(float t,float v)=>Bund(2*PI*t,.011f+.178f*v,7-1.6f*v);
    Feld(Eisen,56,3,Gurt,true);
    Draht(Rand,u=>Gurt(u,0),3.1f,-1,56);
    Draht(Gold,u=>Gurt(u,1),1.55f,-1,56);
    for(int k=0;k<16;k++){
       float u=(k+.5f)/16;
       Niete(Gurt(u,.5f),3.32f);
    }
    for(int j=0;j<2;j++){
       float a=j==0?0:PI;
       V n=j==0?V.forward:V.back;
       V mitte=Bund(a,.154f,17);
       for(int s=-1;s<=1;s+=2){
          V fuss=Bund(a+s*.105f,.113f,11);
          V spitze=Bund(a+s*.624f,.215f,9);
          V b=Bund(a+s*.365f,.065f,23);
          Blatt(fuss,b,spitze,n,12,5,familie==0?Platte:Email,Rand,familie);
          if(familie==1)Blatt(fuss,b+V.up*14,spitze+V.up*26,n,10,5,Platte,Gold,1);
          if(familie==2)Zinke(fuss,b+V.up*25,spitze+V.up*18,4.6f);
       }
       Blatt(mitte+V.up*40,mitte,mitte-V.up*33,n,20,6,Rand,Gold,0);
       Juwel(mitte+n*6,n,V.up,10,15);
    }
 }
}
}
