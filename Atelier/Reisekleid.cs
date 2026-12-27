using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Aschflut {
// Rumpf, Ärmel und Hosen gemeinsam im ursprünglichen Achsenraum des Modells.
// Die Netze werden nur beim Anlegen erzeugt. Alle Einheiten des Schnitts sind mm.
internal sealed partial class Reisekleid : IDisposable {
   readonly Skelett rig;
   readonly int typ,figur;
   readonly string beruf;
   List<V> punkte=new List<V>(12000);
   List<Color32> farben=new List<Color32>(12000);
   List<BoneWeight> gewichte=new List<BoneWeight>(12000);
   List<Vector4> schliff=new List<Vector4>(12000);
   List<int> index=new List<int>(66000);
   Mesh mesh;readonly Koerperfeld feld;readonly int familie;
   public SkinnedMeshRenderer netz;
   readonly int samt,rand,stoff,hautnaht,hell,leder,schatten;
   readonly int huefte,lende,oben;
   readonly int links,rechts,kniel,knier;
   static float W(float a,float b,float x)=>SmoothStep(0f,1f,InverseLerp(a,b,x));
   static V P(float x,float y,float z)=>new V(x,y,z);
   static float S(float x,float n)=>Sign(x)*Pow(Abs(x),n);
   static float F(float t,params float[] xs){
      t=Clamp01(t)*(xs.Length-1);int i=Min(xs.Length-2,(int)t);float u=t-i;
      float a=xs[Max(i-1,0)],b=xs[i],c=xs[i+1],d=xs[Min(i+2,xs.Length-1)];
      return b+.5f*u*(c-a+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a)));
   }
   V Punkt(int id)=>Daten.V(rig.mass.rest,3*id)*1000;
   int I(string s)=>rig.mass.nr[s];
   struct Stich {
      public V ort;
      public BoneWeight b;
      public Stich(V v,BoneWeight w){ort=v;b=w;}
   }
   static BoneWeight Band(int a,int b,float t){
      t=Clamp01(t);
      return t<=.5f?new BoneWeight{boneIndex0=a,weight0=1-t,boneIndex1=b,weight1=t}:
              new BoneWeight{boneIndex0=b,weight0=t,boneIndex1=a,weight1=1-t};
   }
   void Feld(int farbe,int quer,int reihen,Func<float,float,Stich> ort,float metall=.036f,bool ring=false,bool flip=false,float gravur=0){
      int basis=punkte.Count,spalten=ring?quer:quer+1;
      Color32 ton=Daten.Farbe(farbe);
      for(int j=0;j<=reihen;j++){
         float t=j/(float)reihen;
         for(int i=0;i<spalten;i++){
            float u=i/(float)quer;
            var a=ort(u,t);punkte.Add(.001f*a.ort);gewichte.Add(a.b);farben.Add(ton);
            schliff.Add(new Vector4(metall,0f,u*gravur,gravur>0?t:-1f));
            if(j==0||(!ring&&i==quer))continue;
            int k=basis+(j-1)*spalten+i,h=i+1<spalten?k+1:k+1-spalten;
            int p=flip?h:k,q=flip?k:h;
            index.Add(p);index.Add(q);index.Add(q+spalten);
            index.Add(q+spalten);index.Add(p+spalten);index.Add(p);
         }
      }
   }
   // Zuschneiden rechnet nur und darf neben dem Hauptfaden laufen (karte dann vorher holen), Naehen legt das Netz an.
   internal Reisekleid(Spielerin person,int familie,string aufgabe,Koerperfeld karte){
      beruf=aufgabe;feld=karte;this.familie=familie;
      rig=person.rig;figur=person.id;typ=familie;
      if(familie==0){
         samt=0x5c2124;rand=0xa97f46;stoff=0x41343a;hautnaht=0xa06339;
         hell=0xccaa72;leder=0x402323;schatten=0x231d24;
      }else if(familie==1){
         samt=0x20485c;rand=0xb09967;stoff=0x28334d;hautnaht=0x458488;
         hell=0xc4be9e;leder=0x49302d;schatten=0x181d32;
      }else{
         samt=0x355943;rand=0xac8353;stoff=0x424237;hautnaht=0x997044;
         hell=0xd4a15b;leder=0x6a3921;schatten=0x25231f;
      }
      huefte=I("pelvis");lende=I("spine_02");oben=I("spine_03");
      links=I("thigh_l");rechts=I("thigh_r");kniel=I("calf_l");knier=I("calf_r");
      for(int s=-1;s<2;s+=2){int a=punkte.Count;Hose(s);int b=punkte.Count;Aermel(s);if(beruf==null){Anpassen(a,b,true);Anpassen(b,punkte.Count,false);}}
      Schurz();
   }
   internal void Naehen(Transform wurzel,Material material){
      var bind=new Matrix4x4[rig.gelenke.Length];
      for(int i=0;i<bind.Length;i++)bind[i]=Matrix4x4.TRS(.001f*Punkt(i),rig.achsen[i],V.one).inverse;
      mesh=new Mesh{name="Wandergewand · "+familie};
      if(punkte.Count>65000)mesh.indexFormat=IndexFormat.UInt32;
      mesh.SetVertices(punkte);mesh.SetColors(farben);mesh.SetUVs(0,schliff);mesh.SetUVs(1,punkte);
      mesh.SetTriangles(index,0,true);mesh.bindposes=bind;mesh.boneWeights=gewichte.ToArray();mesh.RecalculateNormals();
      var g=Daten.Gruppe("Schneiderei",wurzel);g.layer=rig.haut.gameObject.layer;
      netz=g.AddComponent<SkinnedMeshRenderer>();netz.sharedMesh=mesh;
      netz.bones=rig.gelenke;netz.rootBone=rig.pivot;
      netz.localBounds=new Bounds(new V(0,1,0),new V(3.2f,3.8f,3.2f));
      netz.sharedMaterial=material;netz.shadowCastingMode=ShadowCastingMode.TwoSided;
      netz.lightProbeUsage=LightProbeUsage.Off;netz.reflectionProbeUsage=ReflectionProbeUsage.Off;
      netz.quality=SkinQuality.Bone4;netz.updateWhenOffscreen=false;
      punkte=null;farben=null;gewichte=null;schliff=null;index=null;
   }
   public void Dispose(){Daten.Entferne(mesh);}
   void Hose(int s){
      int h=s>0?rechts:links,k=s>0?knier:kniel,b=I(s>0?"foot_r":"foot_l");
      V a=Punkt(h),kn=Punkt(k),f=Punkt(b);float st=figur==0?0:figur==1?3:12.5f;
      float[] lauf0={104+st,106+st,104+st,92+st*.7f,79+st*.3f,69,65};
      float[] lauf1={-12,-1,23,33,26,12,4};
      float[] lauf2={131+st,127+st,117+st,113+st,97,81,75};
      float[] lauf3={st*.7f,st*.70f,st*.64f,st*.6f,-3,-9,-8};
      float[] lauf4={65,66,67,61,51,43,38};
      float[] lauf5={4,-21,-28,-26,-20,-9,4};
      float[] lauf6={75,71,70,63,54,46,46};
      float[] lauf7={-8,3,9,10,9,9,7};
      Stich Ort(float theta,float d,float ab){
         float q=Clamp01(d/432),l=Clamp01((d-432)/520);
         float ue=W(358,486,d);
         var pos=d<432?V.LerpUnclamped(a,kn,d/432):V.LerpUnclamped(kn,f,(d-432)/520);
         float r=F(q,lauf0);
         float z=F(q,lauf1),m=F(q,lauf2);
         float cx=F(q,lauf3);
         if(d>432){
            r=F(l,lauf4);
            z=F(l,lauf5);
            m=F(l,lauf6);
            cx=F(l,lauf7);
         }
         float tiefe=Cos(theta);
         if(beruf!=null)ab+=8*W(760,850,d)-12*W(882,902,d); // bis zum Schuhrand weit genug über der Ferse, im Schaft (ab 897) schmaler als dieser
         float bund=W(-45,64,d),knie=W(249,326,d)*(1-W(448,541,d));
         float weite=1-W(107,305,d);
         r+=(12*weite+12*knie)*bund-32*(1-bund);
         m+=(16*weite+7.5f*knie)*bund-35*(1-bund);
         cx-=9*(1-bund);
         float falte=(.3f+W(276,365,d)*(1-W(438,535,d)))*
                  (2.1f*Sin(.096f*d+1.6f*Sin(theta))+.84f*Sin(.158f*d+theta*3));
         pos+=P(s*cx+(r+ab+falte)*Sin(theta),0,z+(m+ab+falte)*tiefe);
         var w=d<190?Band(huefte,h,W(-5,145,d)):Band(h,k,ue);
         if(d>868)w=Band(k,b,W(868,1010,d));
         return new Stich(pos,w);
      }
      Feld(schatten,32,55,(u,t)=>Ort(2*PI*u,Lerp(-56,beruf!=null?948:925,t),0),.055f,true,true);
      // Schräg geschnittene Kniebesätze und schmale Paspel.
      Feld(leder,24,7,(u,t)=>Ort(s*(u-.42f)*2.46f,361+122*t-26*Sin(u*PI),2),.12f,false,s>0);
      Feld(hautnaht,24,1,(u,t)=>Ort(s*(u-.42f)*2.46f,362+4*t-26*Sin(u*PI),3.7f),.21f,false,s>0);
      Feld(stoff,4,43,(u,t)=>Ort(s*(1.412f+.27f*u+.04f*Sin(t*7)),163+549*t,1.65f),.08f,false,s>0);
   }
   void Aermel(int s){
      bool magie=typ==1;string s0=s>0?"_r":"_l";
      int h=I("upperarm"+s0),e=I("lowerarm"+s0),f=I("hand"+s0);
      V a=Punkt(h),ell=Punkt(e),hand=Punkt(f);
      float laenge=V.Distance(a,ell);V ax=(a-ell).normalized;
      Quaternion rot=Quaternion.LookRotation(V.ProjectOnPlane(V.forward,ax),ax);
      var achse=(ell-hand).normalized;
      var unten=Quaternion.LookRotation(V.ProjectOnPlane(V.forward,achse),achse);
      float[] lauf8={55,77,78,75,67,59,46,46};
      float[] lauf9={46,49,45,38,33};
      Stich Arm(float phi,float d,float zusatz=0){
         float q=Clamp01((d+51)/(laenge+51)),mix=W(laenge-46,laenge+55,d);
         V mitte=d<laenge?V.LerpUnclamped(a,ell,d/laenge):V.LerpUnclamped(ell,hand,(d-laenge)/(ell-hand).magnitude);
         Quaternion p=Quaternion.Slerp(rot,unten,mix);
         float f1=d<laenge?F(q,lauf8):F((d-laenge)/238,lauf9);
         // Mehrweite direkt am Ellbogen für die gebogene Zughand und den Schildarm.
         float auszug=W(-73,-24,d-laenge)*(1-W(41,84,d-laenge));
         float schulter=typ==2?7.5f*W(-19,15,d)*(1-W(29,77,d)):0;
         float stoffweite=auszug*(typ==2?7f:13.6f)+schulter+(magie?9:typ==0?4:5)*W(-34,69,d)*(1-W(158,239,d));
         float falte=3.1f*Cos(13*phi+.013f*d)+1.4f*Sin(d*.088f+phi*2);
         float b=f1+stoffweite+falte+zusatz;
         mitte+=p*P(b*Sin(phi),0,b*1.04f*Cos(phi));
         BoneWeight w=d<125?Band(oben,h,typ==2?W(-62,2,d):W(-59,56,d)):Band(h,e,mix);
         return new Stich(mitte,w);
      }
      Feld(typ==1?samt:stoff,34,41,(u,t)=>Arm(2*PI*u,Lerp(-58,laenge+102,t)),.04f,true,true);
      for(int j=0;j<2;j++){
         float pos=j==0?93:206;
         Feld(leder,42,3,(u,t)=>Arm(2*PI*u,pos+t*(j==0?27:18),3),.15f,true,true);
         for(int a1=0;a1<2;a1++){
            float sa =pos+(j==0?25:16)*a1;
            Feld(a1==0?rand:hautnaht,42,1,(u,t)=>Arm(2*PI*u,sa+2*t,5),.40f,true,true);
         }
      }
   }
}
}
