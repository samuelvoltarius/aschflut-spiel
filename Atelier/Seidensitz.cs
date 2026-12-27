using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
// Sitz der oberen Seide (Mieder) am Leib. Jeder Stützpunkt hat eine Stelle über der Haut oder dem Innenteil und folgt
// deren Gelenken. Von der Brust zur Taille spannt sich das Tuch, statt sich hineinzulegen; der Saum liegt an.
// Gemessen in echten Metern der jeweiligen Figur, nicht in Schneiderkoordinaten.
public sealed partial class Seidenbahn {
 Vector3[] ziel,zielVon,aus,sitzP,sitzN,ruheNeu,ruheAlt;BoneWeight[] sitzW;Faden[] fadenNeu,fadenAlt;float[] bogen;float laenge0;Matrix4x4[] haltung;bool[] benutzt;
 // Abstand der Seide vom Leib: über dem Innenteil genug für dessen Bewegung, am Saum anliegend.
 static float Luft(float t)=>Lerp(.0205f,.0066f,SmoothStep(0,1,(t-.50f)/.36f));
 void Fassung(){if(!oben||!angemessen)return;ruhe=ungehalten?ruheAlt:ruheNeu;faden=ungehalten?fadenAlt:fadenNeu;}
 void Anmessen(Spielerin h,Mesh netz,Vector3[] feld,float sg){
  sg=-sg; // Schneiderkoordinaten sind zur Figur gespiegelt
  int m=W*(ny+1);ruheAlt=ruhe;fadenAlt=faden;ziel=new Vector3[m];zielVon=new Vector3[m];aus=new Vector3[m];sitzP=new Vector3[m];sitzN=new Vector3[m];sitzW=new BoneWeight[m];ruheNeu=new Vector3[m];bogen=new float[m];
  var haut=rig.haut;var raum=rig.pivot.worldToLocalMatrix*haut.transform.localToWorldMatrix;var zurueck=raum.inverse;
  // Alle Hautstellen des Rumpfs und das Innenteil als Winkel, Höhe und Abstand um die Körperachse.
  var punkte=new List<(float w,float y,float r,int k,bool innen)>();const float achse=-.005f;
  var hv=haut.sharedMesh.vertices;var hw=haut.sharedMesh.boneWeights;var hf=new List<Vector3>();haut.sharedMesh.GetUVs(1,hf);var nv=netz.vertices;var nw=netz.boneWeights;
  var rumpf=System.Array.ConvertAll(knochen,t=>{string s=t?t.name:"";return s.StartsWith("spine")||s.StartsWith("pelvis")||s.StartsWith("fold")||s.StartsWith("thigh")||s.StartsWith("breast")||s.StartsWith("clavicle");});
  void Nimm(Vector3 v,int k,bool innen){var q=raum.MultiplyPoint3x4(v);q.x*=sg;if(q.x<-.05f)return;punkte.Add((Atan2(q.x,q.z-achse),q.y,new Vector2(q.x,q.z-achse).magnitude,k,innen));}
  for(int i=0;i<hv.Length;i++)if(hf[i].y>.98f&&hf[i].y<1.44f&&rumpf[hw[i].boneIndex0])Nimm(hv[i],i,false);
  for(int i=0;i<nv.Length;i++)if(feld[i].y>1.2f&&Abdeckung.Form(feld[i])>0)Nimm(nv[i],i,true);
  punkte.Sort((a,b)=>a.y.CompareTo(b.y));var hoch=new float[punkte.Count];for(int i=0;i<hoch.Length;i++)hoch[i]=punkte[i].y;
  var winkel=new float[m];var hoehe=new float[m];var weit=new float[m];
  for(int i=0;i<W;i++){
   float u=i/(float)NX;var o=raum.MultiplyPoint3x4(heftP[i])+raum.MultiplyVector(heftN[i]).normalized*.0035f;
   float w0=Atan2(o.x*sg,o.z-achse),w1=Lerp(-.10f,1.80f,u),tief=.258f+.045f*Sin(u*2.6f)+.005f*Sin(u*9f);
   for(int j=0;j<=ny;j++){
    int k=j*W+i;float t=j/(float)ny;winkel[k]=Lerp(w0,Max(w0,w1),SmoothStep(0,1,t*1.15f));hoehe[k]=o.y-tief*t;
    if(j==0){weit[k]=new Vector2(o.x,o.z-achse).magnitude;sitzW[k]=heftW[i];continue;}
    // Die äußerste Stelle in der Nähe zählt für den Abstand, die nächste für die Gelenke.
    int von=System.Array.BinarySearch(hoch,hoehe[k]-.03f);if(von<0)von=~von;float r=0,best=9;int nah=-1;
    for(int q=von;q<hoch.Length&&hoch[q]<hoehe[k]+.03f;q++){var a=punkte[q];float dw=(a.w-winkel[k])*.13f,dy=a.y-hoehe[k],d=dw*dw+dy*dy;if(a.r<.05f)continue;
     if(d<.009f*.009f)r=Max(r,a.r);d-=.0004f*Min(a.r,.2f);if(d<best){best=d;nah=q;}}
    if(nah<0){weit[k]=weit[k-W];sitzW[k]=sitzW[k-W];continue;}
    var p0=punkte[nah];weit[k]=(r>0?r:p0.r)+Luft(t);sitzW[k]=p0.innen?nw[p0.k]:hw[p0.k];
   }
  }
  // Spannung: Senkrecht überspannt das Tuch jede Einbuchtung zwischen Brust und Saum, quer jede Senke. Nie näher als der Leib.
  var grund=(float[])weit.Clone();
  for(int i=0;i<W;i++)for(int j=1;j<ny;j++){float huelle=weit[j*W+i];
   for(int a=0;a<j;a++)for(int b=j+1;b<=ny;b++){float x=(j-a)/(float)(b-a);huelle=Max(huelle,Lerp(grund[a*W+i],grund[b*W+i],x));}
   weit[j*W+i]=Lerp(grund[j*W+i],huelle,Lerp(.78f,.38f,SmoothStep(0,1,(i/(float)NX-.35f)/.4f)));}
  // Quer über die Brust ebenso: ein glatter, gerader Fall ohne Senke.
  for(int j=1;j<ny;j++){var z=new float[W];for(int i=0;i<W;i++){float hoechst=weit[j*W+i];for(int a=0;a<i;a++)for(int b=i+1;b<W;b++)hoechst=Max(hoechst,Lerp(weit[j*W+a],weit[j*W+b],(i-a)/(float)(b-a)));z[i]=hoechst;}
   // Die innere Kante trifft die andere Hälfte: dort zählt die höchste Stelle der ersten Spalten.
   for(int i=0;i<3;i++)z[i]=Max(z[i],Lerp(z[3],z[i],i/3f));float q=1-SmoothStep(0,1,(j/(float)ny-.45f)/.4f);for(int i=0;i<W;i++)weit[j*W+i]=Lerp(weit[j*W+i],z[i],q);}
  for(int mal=0;mal<10;mal++){var t=(float[])weit.Clone();for(int j=1;j<=ny;j++)for(int i=0;i<W;i++){int k=j*W+i,l=j*W+Max(0,i-1),r=j*W+Min(NX,i+1),u=j<ny?k+W:k;
   float quer=.5f*(t[l]+t[r]),mitte=j<ny?.5f*quer+.25f*(t[k-W]+t[u]):quer;weit[k]=Max(grund[k],Lerp(t[k],mitte,.5f));}}
  // Auch die Gelenkgewichte gleichmäßig verteilen, sonst zerrt jede Hautstelle ihr eigenes Stück Stoff.
  int kn=knochen.Length;var g=new float[m*kn];void Leg(float[] z,int k,BoneWeight w){z[k*kn+w.boneIndex0]+=w.weight0;z[k*kn+w.boneIndex1]+=w.weight1;z[k*kn+w.boneIndex2]+=w.weight2;z[k*kn+w.boneIndex3]+=w.weight3;}
  for(int k=0;k<m;k++)Leg(g,k,sitzW[k]);
  for(int mal=0;mal<3;mal++){var z=(float[])g.Clone();for(int j=1;j<=ny;j++)for(int i=0;i<W;i++){int k=j*W+i,l=j*W+Max(0,i-1),r=j*W+Min(NX,i+1),u=j<ny?k+W:k;for(int b=0;b<kn;b++)g[k*kn+b]=.4f*z[k*kn+b]+.15f*(z[l*kn+b]+z[r*kn+b]+z[(k-W)*kn+b]+z[u*kn+b]);}}
  for(int k=W;k<m;k++){var bi=new int[4];var bw=new float[4];float s=0;for(int q=0;q<4;q++){int best=0;for(int b=1;b<kn;b++)if(g[k*kn+b]>g[k*kn+best])best=b;bi[q]=best;s+=bw[q]=Max(0,g[k*kn+best]);g[k*kn+best]=-1;}
   sitzW[k]=new BoneWeight{boneIndex0=bi[0],boneIndex1=bi[1],boneIndex2=bi[2],boneIndex3=bi[3],weight0=bw[0]/s,weight1=bw[1]/s,weight2=bw[2]/s,weight3=bw[3]/s};}
  benutzt=new bool[kn];foreach(var w in sitzW){benutzt[w.boneIndex0]=true;benutzt[w.boneIndex1]=true;benutzt[w.boneIndex2]=true;benutzt[w.boneIndex3]=true;}haltung=new Matrix4x4[kn];
  for(int k=0;k<m;k++){
   var n=new Vector3(sg*Sin(winkel[k]),0,Cos(winkel[k]));
   // Die linke Hälfte liegt in der Mitte einen Hauch über der rechten, sonst flimmern beide ineinander.
   float vor=stelle==0&&k>=W?.0022f*(1-SmoothStep(0,1,(k%W)/2.5f)):0;
   ruheNeu[k]=new Vector3(0,hoehe[k],achse)+n*(weit[k]+vor);sitzP[k]=zurueck.MultiplyPoint3x4(ruheNeu[k]);sitzN[k]=zurueck.MultiplyVector(n);bogen[k]=winkel[k];
  }
  for(int j=1;j<=ny;j++)laenge0+=Vector3.Distance(ruheNeu[j*W+2],ruheNeu[(j-1)*W+2]);
  fadenNeu=new Faden[fadenAlt.Length];for(int n=0;n<fadenAlt.Length;n++){var e=fadenAlt[n];e.l=Vector3.Distance(ruheNeu[e.i],ruheNeu[e.j]);fadenNeu[n]=e;}
  Fassung();
 }
 void Ziele(Matrix4x4 m){
  System.Array.Copy(ziel,zielVon,ziel.Length);
  for(int b=0;b<haltung.Length;b++)if(benutzt[b])haltung[b]=m*knochen[b].localToWorldMatrix*bind[b];
  for(int k=0;k<ziel.Length;k++){
   var w=sitzW[k];var v=sitzP[k];var n=sitzN[k];
   var x=haltung[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0;var y=haltung[w.boneIndex0].MultiplyVector(n)*w.weight0;
   if(w.weight1>0){x+=haltung[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1;y+=haltung[w.boneIndex1].MultiplyVector(n)*w.weight1;}
   if(w.weight2>0){x+=haltung[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2;y+=haltung[w.boneIndex2].MultiplyVector(n)*w.weight2;}
   if(w.weight3>0){x+=haltung[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3;y+=haltung[w.boneIndex3].MultiplyVector(n)*w.weight3;}
   ziel[k]=x;aus[k]=y.normalized;
  }
 }
 // Spielraum um den Sitz: nach außen wenig, im Lauf etwas mehr; nach innen fast nichts, seitlich und nach oben nur Falten.
 Vector3 Klemme(Vector3 q,Vector3 soll,int k,float t,float halt,float regt){
  var n=aus[k];var ab=q-soll;float vorn=Vector3.Dot(ab,n);var rest=ab-n*vorn;
  float frei=(.0015f+.009f*regt)*Min(1,t*2);vorn=Clamp(vorn,-.002f,frei);rest=Vector3.ClampMagnitude(rest,.004f+.008f*t);if(rest.y>.004f)rest.y=.004f;
  return Vector3.Lerp(q,soll+n*vorn+rest,halt);
 }
 // Weiche Querfalten in der Taille: Sie laufen schräg um den Leib, tiefer, wenn sich der Rumpf staucht, flacher, wenn er sich streckt.
 void Querfalten(int b){
  float jetzt=0;for(int j=1;j<=ny;j++)jetzt+=Vector3.Distance(ziel[j*W+2],ziel[(j-1)*W+2]);
  float tief=.0088f*Clamp(1+(1-jetzt/laenge0)*9,.55f,1.7f);
  for(int y=SY;y<=ny*SY;y++)for(int x=0;x<b;x++){
   float t=y/(float)(ny*SY),band=SmoothStep(0,1,(t-.34f)/.25f)*(1-.93f*SmoothStep(0,1,(t-.84f)/.14f));if(band<.01f)continue;
   int k=Min(ny,(y+1)/SY)*W+x/SX;float w=bogen[k]+(x%SX==1&&x/SX<NX?.5f*(bogen[k+1]-bogen[k]):0)+(stelle==0?0:.9f),h=t*.26f;
   float zug=h*142f+1.25f*Sin(w*2.1f+.6f)+.55f*Sin(w*4.7f+stelle*1.7f),kraft=.62f+.38f*Sin(w*3.3f+h*31f+stelle*2.1f);
   float s=.5f+.5f*Sin(zug);fein[y*b+x]+=aus[k]*(tief*band*kraft*s*s);
  }
 }
}
}
