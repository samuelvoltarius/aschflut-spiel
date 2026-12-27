using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 IEnumerator Sprechprobe(){
   Bereit();if(ort!=Ort.Atelier)ZumAtelier(1);
   versteckt=true;
   Check(Laut.Anzahl>=53,"Aufnahmen fehlen");
   var netz=new Mesh();
   var v=new List<Vector3>(15000);
   foreach(int q in Flag("--alle")?new[]{1,0,2}:new[]{1}){
     if(rolle!=q)Modell(q);
     var h=held;h.brille=false;h.Anziehen();
     for(int i=0;i<8;i++)Rahmen(.032f,1440,900);
     var r=h.rig;
     yield return null;
     Check(r.zunge&&r.zunge.sharedMesh.blendShapeCount==5,"Zunge fehlt");
     r.neigung=.075f;r.schau=.115f;
     film.druck=null;
     using(var t=new Proben(386,233,3,3)){
       float dmax=0,spmax=0,ruhen=0,klein=10;
       float[] zeit=h.id==1?
        new[]{.114f,.236f,.42f,.52f,.751f,1.505f,1.694f,.348f,1.509f}:
        new[]{.08f,.262f,.409f,.52f,1.157f,1.232f,1.302f,.348f,1.509f};
       int w=0;
       var unten=h.typ["Zähne unten"] as SkinnedMeshRenderer;var oben=h.typ["Zähne oben"] as SkinnedMeshRenderer;
       Check(unten&&oben,"Gebiss fehlt");
       var bogen=new float[84];var z=r.zunge;
       for(int i=0;i<2;i++){
          string key=i==0?"reden":"lachen";r.tonzeit=-1;
          for(int k=0;k<155;k++){
            float s=k/60f;
            float a=s*Laut.Tonhoehe(h.id,i==1);
            r.Probe(key,s,1f/60,false,0);r.Anwenden();
            spmax=Max(spmax,r.zunge.GetBlendShapeWeight(0));dmax=Max(dmax,r.zunge.GetBlendShapeWeight(2));
            if(s>2.42f)ruhen=Max(ruhen,r.zunge.GetBlendShapeWeight(0));
            if(k%2==0){
              for(int j=0;j<bogen.Length;j++)bogen[j]=10;
              var qinv=Quaternion.Inverse(r.KopfQ);
              void Messe(SkinnedMeshRenderer mesh,bool innen){
                 mesh.BakeMesh(netz,false);netz.GetVertices(v);
                 var mat=mesh.transform.localToWorldMatrix;
                 foreach(var vert in v){
                    var p=qinv*(mat.MultiplyPoint3x4(vert)-r.Kopf);
                    int ix=RoundToInt(1000*p.x)+42;
                    if(ix<=1||ix>=bogen.Length-2)continue;
                    if(innen){klein=Min(klein,Min(bogen[ix],Min(bogen[ix-1],bogen[ix+1]))-p.z);}
                    else bogen[ix]=Min(bogen[ix],p.z);
                 }
              }
              Messe(unten,false);Messe(oben,false);Messe(z,true);
            }
            if(k%20==0)yield return null;
            if(w>=zeit.Length||w>=7&&i==0||a<zeit[w])continue;
            h.Pose(key,s,1f/60,false,0);spiegel.Tick();yield return null;
            var mitte=r.Kopf+r.KopfQ*(new Vector3(0,1.647f,.133f)-Daten.V(r.mass.rest,r.kopf*3))*r.KopfMass;
            PortraetBlick(mitte,-.025f,.115f,.0317f);t.Bild(cam,w);
            Log($"Sprechen {h.id} · {key} {a:F3} · Spitze {z.GetBlendShapeWeight(0):F1} · Blatt {z.GetBlendShapeWeight(1):F1} · Rücken {z.GetBlendShapeWeight(2):F1} · Öffnung {r.formen[7]:F2} · Mundschluss {r.formen[13]:F2} · Spalt {(h.zahnlicht.randwerte[3].y-h.zahnlicht.randwerte[3].w)*1000:F2} mm");
            w++;
          }
       }
       t.Sichern("Silben"+h.id);
       Log($"Lautprobe {Daten.Namen[h.id]} · 310 Posen · kleinster Abstand im Zahnbogen {klein*1000:F3} mm · Spitze {spmax:F2} · Rücken {dmax:F2} · Ruhe {ruhen:F3}");
       Check(w==9&&ruhen<.01f&&spmax>75&&dmax>61,"Artikulationskurve fehlt");
       Check(klein>0,"Zunge vor innerem Zahnbogen");
     }
     film.druck=u;
   }
   Daten.Entferne(netz);ZumTitel();Log("Sprechprobe OK");Application.Quit(0);
 }
}
}