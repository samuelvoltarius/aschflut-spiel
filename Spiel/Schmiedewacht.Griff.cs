using UnityEngine;
using static UnityEngine.Mathf;

namespace Aschflut {
public sealed partial class Schmiedewacht {
 // Die Faust darf sich um den runden Stiel drehen, ohne Hammer oder Zange zu
 // bewegen. Diese Drehung und die Lage des Ellbogens entlasten das Handgelenk.
 // Beide laufen fest nach der Arbeitszeit, eine Wahl je Bild ließe die Faust springen.
 const float badGier=22f,badAb=.7f;
 static readonly Vector3 badBogen=new Vector3(-.12f,.08f,.20f);
 static readonly Vector4 badZeit=new Vector4(.10f,.45f,.70f,1f);
 // Abschnitt, Sekunde darin (negativ: vor dessen Ende), Drehung um den Griff,
 // Ellbogen 0 = hängt, 90 = zeigt nach außen. Dazwischen weich überblendet.
 static readonly float[] linksPlan={
  0,.02f,86,69, 0,.5f,16,60, 0,4.4f,15,60, 0,4.95f,84,68,
  1,.6f,94,62, 1,-1f,72,66, 1,-.5f,-23,62,
  2,0,-71,0, 2,.25f,-92,0, 2,.5f,-117,0, 2,.75f,-67,0,
  3,0,-51,0, 3,9.2f,-51,0,
  4,.8f,32,67, 4,1.1f,100,79, 4,1.35f,169,55, 4,1.65f,103,64, 4,3f,82,62,
  5,.05f,74,61, 5,.28f,23,87, 5,.62f,-100,33, 5,.9f,-96,0, 5,1.4f,-76,0, 5,1.9f,-59,0,
  5,2.6f,-62,0, 5,3f,-73,0, 5,3.5f,-77,0, 5,3.88f,-126,0, 5,4.28f,-57,0, 5,4.5f,48,62,
  6,.8f,92,59, 6,1.5f,80,58};
 static readonly float[] rechtsPlan={
  0,.02f,35,42, 0,.7f,60,3, 0,4.2f,56,3, 0,4.9f,37,41,
  1,1.2f,31,64,
  2,0,38,51, 2,.45f,25,86, 2,.8f,16,89,
  3,0,10,66, 3,9.2f,10,66,
  4,.25f,-29,72, 4,.6f,-49,27, 4,1.2f,-24,39, 4,1.7f,-10,13, 4,2.9f,20,12, 4,3.3f,32,36,
  5,.1f,34,42, 5,.6f,18,67, 5,3.9f,26,55, 5,4.4f,38,51,
  6,1.2f,38,36};
 float[] linksZeit,rechtsZeit;
 float[] Planzeiten(float[] plan){
  var t=new float[plan.Length/4];
  for(int i=0;i<t.Length;i++){
   int z=(int)plan[4*i];float u=plan[4*i+1];
   // Der Gehweg ist je Ort verschieden lang. Auf kurzen Wegen rücken die Stellen zusammen.
   t[i]=Clamp(u<0?dauer[z]+u:u,0,dauer[z]);
   for(int j=0;j<z;j++)t[i]+=dauer[j];
   if(i>0)t[i]=Max(t[i],t[i-1]);
  }
  return t;
 }
 void Griffplan(float[] plan,float[] zeiten,int z,float u,out float rolle,out float lage){
  // Ohne freie Ambossbahn bleiben beide Hände in der Tragehaltung.
  if(!bahnFrei&&z>=2&&z<=4){z=6;u=0;}
  float t=u;for(int j=0;j<z;j++)t+=dauer[j];
  int n=zeiten.Length,b=0;
  while(b<n&&zeiten[b]<=t)b++;
  int a=(b+n-1)%n;b%=n;
  float von=zeiten[a],bis=zeiten[b];
  if(von>t)von-=zyklus;
  if(bis<=t)bis+=zyklus;
  float w=SmoothStep(0,1,(t-von)/Max(.001f,bis-von));
  rolle=Lerp(plan[4*a+2],plan[4*b+2],w);lage=Lerp(plan[4*a+3],plan[4*b+3],w);
 }
 static Vector3 Ellbogen(float seite,float lage)=>new Vector3(seite*Sin(lage*Deg2Rad),-Cos(lage*Deg2Rad),-.2f);
}
}
