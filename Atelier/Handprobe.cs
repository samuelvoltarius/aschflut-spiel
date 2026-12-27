using System;
using UnityEngine;
using System.IO;
using System.Linq;
using System.Collections;
using static UnityEngine.Mathf;
namespace Aschflut {
public partial class Ablauf {
 void MesseNetz(string name){
   var mesh=new Mesh();var rig=held.rig;
   using(var surf=new BinaryWriter(File.Create(Path.Combine(report,name+".geom"))))
   using(var outp=new BinaryWriter(File.Create(Path.Combine(report,name+".bin")))){
     for(int k=0;k<rig.stelle.Length;k++){
       var p=rig.stelle[k];var q=rig.drehung[k];
       surf.Write(p.x);surf.Write(p.y);surf.Write(p.z);surf.Write(q.x);surf.Write(q.y);surf.Write(q.z);surf.Write(q.w);
     }
     foreach(var netz in held.teile.OfType<SkinnedMeshRenderer>()){
       if(!netz.enabled)continue;
       netz.BakeMesh(mesh,true);
       var mat=held.ort.worldToLocalMatrix*netz.transform.localToWorldMatrix;
       var vs=held.strick.stoff.TryGetValue(netz,out var band)?band.form.vertices:mesh.vertices;
       var tri=(band==null?mesh:band.form).triangles;var face=new byte[tri.Length*4];
       Buffer.BlockCopy(tri,0,face,0,face.Length);
       surf.Write(tri.Length);surf.Write(face);
       var rest=new System.Collections.Generic.List<Vector3>();
       (band==null?netz.sharedMesh:band.form).GetUVs(netz==rig.haut||netz==rig.beine?4:1,rest);
       var bytes=System.Text.Encoding.UTF8.GetBytes(netz.name);
       outp.Write(bytes.Length);outp.Write(bytes);outp.Write(vs.Length);
       float y=0;
       var raw=new float[6*vs.Length];
       for(int i=0;i<vs.Length;i++){
         var p=mat.MultiplyPoint3x4(vs[i]);var r=rest[i];
         if(Mathf.Abs(r.x)<.282f&&r.y>.6f&&r.y<1.285f)
           p=held.ort.InverseTransformPoint(held.auflage.Kontaktort(held.ort.TransformPoint(p)));
         raw[6*i]=p.x;raw[6*i+1]=p.y;raw[6*i+2]=p.z;
         raw[6*i+3]=r.x;raw[6*i+4]=r.y;raw[6*i+5]=r.z;
         y=Max(p.y,y);
       }
       byte[] data=new byte[raw.Length*4];
       Buffer.BlockCopy(raw,0,data,0,data.Length);outp.Write(data);
       if(y>1.795f)Log($"Oberkante {name} {netz.name} {y:F5}");
     }
   }
   Destroy(mesh);
 }
 IEnumerator Handprobe(){
   Bereit();ZumAtelier(1);versteckt=true;
   foreach(int nr in new[]{1,0,2}){
     if(rolle!=nr)Modell(nr);
     held.auflage.aktiv=!Environment.GetCommandLineArgs().Contains("--roh");
     Ausschnitt(2,true);
     for(int j=0;j<4;j++)Rahmen(.017f,1440,900);
     yield return null;
     MesseNetz("Kontakt"+nr);
     using(var b=new Proben(342,375,2,2)){
      int i=0;
      foreach(var key in new[]{"hand_r","hand_l"}){
        var at=(held.rig.Welt(key)+held.rig.Welt(key=="hand_r"?"middle_02_r":"middle_02_l"))*.5f;
        foreach(float yaw in new[]{.22f,1.061f}){
         PortraetBlick(at,.033f,yaw*(key=="hand_r"?-1:1),.177f);
         b.Bild(cam,i++);
        }
      }
      b.Sichern("Finger"+nr);
     }
     Log("Reichweite "+nr+" · "+string.Join(" / ",held.auflage.fehler.Select(x=>(1000*x).ToString("F4"))));
     if(nr!=1)continue;
     versteckt=false;leiste=3;labor=5;held.stoffTest=7;Ausschnitt(7,true);
     held.auflage.kraft[1]=.93f;
     for(int i=0;i<17;i++)Rahmen(.017f,1440,900);
     yield return null;Foto("Auflage",1440,900);
     held.stoffTest=0;versteckt=true;
     leiste=5;Ausschnitt(1,true);SpielerPose("arm");held.muskeln.markiert=7;
     for(int i=0;i<38;i++)Rahmen(.033333f,1440,900);
     yield return null;
     var r=held.rig;
     PortraetBlick(r.Kopf+r.KopfQ*new Vector3(0,.099f,.017f),.088f,.29f,.117f);
     MesseNetz("Arm");
     using(var b=new Proben(490,400,2,2)){
       b.Bild(cam,0);held.haar.pruefmaske=99;b.Bild(cam,1);
       held.haar.pruefmaske=-1;held.muskeln.Anzeige(false);b.Bild(cam,2);held.haar.pruefmaske=99;b.Bild(cam,3);
       b.Sichern("Scheitel");
     }
     held.haar.pruefmaske=-1;leiste=0;
   }
   Log("Kontaktprobe OK");Application.Quit(0);
 }
}
}
