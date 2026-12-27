using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Schaden {
 // Sparse points along the moving contour. They are evaluated on the
 // rendered skinning result, not a billboard pinned to the character root.
 readonly Vector3[] funke=new Vector3[14];
 readonly int[] ordnung=new int[14];
 readonly float[] abstand=new float[14];
 public Vector4 Haarstand=>new Vector4(teile[8].Grad,teile[9].Grad,teile[8].glut,teile[9].glut);
 public void FrisurNeu(){
    teile[8]=teile[9]=default;
 }
 int Saum(int i){
    ref Brandstelle f=ref teile[i];
    float r=f.Radius(i);
    if(i<8){
      if(i>=6){
         var p=h.rig.Lokal("calf"+(i==6?"_l":"_r"));
         funke[0]=p+new Vector3(i==6?-.015f:.015f,-.004f,.064f)+Vector3.up*h.rig.hoehe;
         return 1;
      }
      var stoff=i<2?h.pflege.baender[i].Quelle:h.pflege.innenhaut;
      if(i<2)stoff.Lese();
      var grund=stoff.Muster;
      bool vorne=i==4;
      for(int n=0;n<funke.Length;n++){abstand[n]=1e6f;ordnung[n]=-1;}
      for(int j=0;j<grund.Count;j++){
         var a=grund[j];var v=a-f.ort;
         if(i>=2&&i<4&&(a.x*f.ort.x<0||a.y<1.225f||a.y>1.441f||Abs(a.x)>.153f||a.z<.083f))continue;
         if(i>=4&&(a.y>.99f||a.y<.876f||Abs(a.x)>(vorne?.046f:.011f)||a.z*f.ort.z<0))continue;
         float d=v.sqrMagnitude;
         if(d>(r+.018f)*(r+.018f)||d<Max(0,r-.008f)*Max(0,r-.008f))continue;
         int b=Clamp((int)((Atan2(v.y,v.x)+PI)*funke.Length/(2*PI)),0,funke.Length-1);
         float wert=Abs(Sqrt(d)-r);
         if(wert<abstand[b]){abstand[b]=wert;ordnung[b]=j;}
      }
      int z=0;
      var delta=h.pflege.baender[i<4?i:0].reaktion;
      for(int j=0;j<funke.Length;j++){
         if(ordnung[j]<0)continue;
         var p=stoff.Punkt(ordnung[j]);var a=grund[ordnung[j]];
         float fall=SmoothStep(0,1,InverseLerp(1.217f,1.296f,a.y))*(1-SmoothStep(0,1,InverseLerp(1.381f,1.519f,a.y)));
         funke[z++]=p+delta*(.59f*fall)+new Vector3(0,0,i==5?-.007f:.007f);
      }
      return z;
    }
    if(i<10){
       funke[0]=h.ort.InverseTransformPoint(h.rig.Kopf+h.rig.KopfQ*new Vector3(i==8?-.087f:.087f,.007f,-.062f)*h.ort.lossyScale.x);
       return 1;
    }
    if(i<15){
       var bahn=h.gewebe.bahnen[i-Bahn];int z=0;
       for(int j=0;j<funke.Length;j++){
          float a=j*2*PI/funke.Length;
          float x=f.uv.x+(r+.038f)*Cos(a),y=f.uv.y+(r+.021f)*Sin(a);
          if(x<0||y<0||x>1||y>1)continue;
          int l=Clamp(RoundToInt(x*bahn.nx),0,bahn.nx),s=Clamp(RoundToInt(y*bahn.ny),0,bahn.ny);
          funke[z++]=bahn.p[l+s*bahn.w];
       }
       return z;
    }
    if(i>=Besatz)return Besatzfunke(i);
    int k=0;
    foreach(var e in h.pflege.baender[i-Band].enden)if(e.An)funke[k++]=e.bahn[Seidenband.N];
    return k;
 }
 public void Funken(Lichtschrift bild){
    if(!Feuer)return;
    for(int i=0;i<Zahl;i++){
       var f=teile[i];
       if(f.glut<.011f||!Getragen(i)||f.Grad<=0||f.Grad>=1)continue;
       int z=Saum(i);float t=h.zeit;
       float e=f.glut*Min(1,.51f+f.welle*27);
       float sk=h.ort.lossyScale.x;
       for(int j=0;j<z;j++){
           float ph=i*.717f+j*.52131f;
           float a=.82f+.18f*Cos(15.1f*t+17.4f*ph);
           float g=(i>=15?.036f:i>=8?.069f:.048f)*a;
           Vector3 p=h.ort.TransformPoint(funke[j]);
           bild.Zuengeln(p,g*sk*(.608f+.392f*e),e,ph,h.wetter.wind);
           for(int m=0;m<2;m++){
              float k=Repeat(t*(1.71f+.624f*Cos(7.81f*ph))+ph+m*.374f,1);
              Vector3 versatz=new Vector3(.016f*Sin(9.07f*ph+4.1f*k)+.005f*h.wetter.wind*k,.117f*k,.022f*Cos(ph*13.9f+k*2.65f));
              bild.Punkt(p+versatz*sk,(.0032f+.004f*(1-k))*sk,0xff963c,e*Sin(PI*k)*1.8f);
           }
       }
    }
 }
}
}
