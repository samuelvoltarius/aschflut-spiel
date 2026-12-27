using System;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Aschflut {
public sealed partial class Auftritt {
   // Local surface envelope around the toe tips, including sandal straps.
   const int N=38;
   const float Abstand=.00365f;
   readonly float[] feld=new float[2*N*N];
   readonly Vector3[] zielFuss=new Vector3[2],fingerspitze=new Vector3[2],handPunkt=new Vector3[2];
   readonly float[] hda=new float[2],hmax=new float[2];
   int[][] fingerIds;
   void Bereich(SkinnedMeshRenderer netz){
      netz.BakeMesh(last,true);last.GetVertices(punkte);
      var mat=h.ort.worldToLocalMatrix*netz.transform.localToWorldMatrix;
      for(int j=0;j<punkte.Count;j++){
         var p=mat.MultiplyPoint3x4(punkte[j]);
         if(p.y>Grund+.127f)continue;
         int b=p.x<0?0:1;var diff=p-zielFuss[b];
         if(Abs(diff.z)>.072f||Abs(diff.x)>.072f)continue;
         int x=RoundToInt(diff.x/Abstand)+N/2,z=RoundToInt(diff.z/Abstand)+N/2;
         for(int s=Max(0,x-2);s<=Min(N-1,x+2);s++)
         for(int t=Max(0,z-2);t<=Min(N-1,z+2);t++){
            float u=(s-N/2)*Abstand-diff.x,v=(t-N/2)*Abstand-diff.z;
            int k=N*(b*N+t)+s;
            feld[k]=Max(feld[k],p.y-76*(u*u+v*v));
         }
         float kosten=diff.x*diff.x+diff.z*diff.z-.0062f*(p.y-Grund);
         if(kosten<hmax[b]){hmax[b]=kosten;handPunkt[b]=p;}
      }
   }
   void Handpunkte(){
      if(fingerIds==null){
         var bones=r.haut.bones;var w=r.haut.sharedMesh.boneWeights;
         fingerIds=new int[2][];
         for(int i=0;i<2;i++){
            var seite=i==0?"_l":"_r";
            var b=Array.ConvertAll(bones,t=>{
               string n=t.name;
               return n.EndsWith(seite)&&(n.StartsWith("middle")||n.StartsWith("index")||n.StartsWith("ring")||n.StartsWith("pinky")||n.StartsWith("thumb"));
            });
            var l=new System.Collections.Generic.List<int>();
            for(int j=0;j<w.Length;j++)if(b[w[j].boneIndex0])l.Add(j);
            fingerIds[i]=l.ToArray();
         }
      }
      r.Anwenden();var sk=r.haut;
      sk.BakeMesh(last,true);last.GetVertices(punkte);
      var m=h.ort.worldToLocalMatrix*sk.transform.localToWorldMatrix;
      for(int b=0;b<2;b++){
         float naechste=1;hda[b]=1;
         foreach(int j in fingerIds[b]){
            var p=m.MultiplyPoint3x4(punkte[j]);var d=p-zielFuss[b];
            int x=RoundToInt(d.x/Abstand)+N/2,z=RoundToInt(d.z/Abstand)+N/2;
            float y=Grund;
            if(x>=0&&x<N&&z>=0&&z<N)y=feld[(b*N+z)*N+x];
            hda[b]=Min(hda[b],p.y-y);
            float preis=p.y+13*(d.x*d.x+d.z*d.z);
            if(preis<naechste){naechste=preis;fingerspitze[b]=p;}
         }
      }
   }
   public void Zehenkontakt(float anteil,float[] messwert){
      if(anteil<.835f||!messen)return;
      r.Anwenden();Array.Fill(feld,Grund);Array.Fill(hmax,1f);
      for(int i=0;i<2;i++){
         var s=i==0?"_l":"_r";
         zielFuss[i]=Vector3.Lerp(r.Lokal("toe1_02"+s),r.Lokal("toe2_03"+s),.36f)+Vector3.up*r.hoehe;
         handPunkt[i]=zielFuss[i];
      }
      Bereich(r.beine);
      if(h.lagen[5]){Bereich(beine[0].schuh);Bereich(beine[1].schuh);}
      float f=S(.835f,.99f,anteil);
      float grip=S(.942f,1,anteil);
      for(int pass=0;pass<4;pass++){
         Handpunkte();bool aendern=false;
         for(int b=0;b<2;b++){
            float dn=hda[b];
            var d=handPunkt[b]-fingerspitze[b];
            messwert[b]=dn;
            if(pass==3||Abs(dn-.0012f)<.00025f&&pass>0)continue;
            var schub=pass==0?Vector3.ClampMagnitude(Vector3.ProjectOnPlane(d,Vector3.up),.037f)*f:Vector3.zero;
            schub.y=Clamp(.0012f-dn,-.027f,.035f)*(dn<.0012f?f:grip);
            if(schub.sqrMagnitude<1e-10f)continue;
            var s=b==0?"_l":"_r";var m=r.mass.nr;
            int a=m["upperarm"+s],e=m["lowerarm"+s],w=m["hand"+s];
            var rot=r.drehung[w];aendern=true;
            r.Kette(a,e,w,r.stelle[w]+schub,r.stelle[e],1);
            r.DreheUm(w,rot*Quaternion.Inverse(r.drehung[w]));
         }
         if(!aendern)break;
      }
   }
}
}
